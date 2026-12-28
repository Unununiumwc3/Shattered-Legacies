using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Contract state machine.
  // States: Posted -> (5t) Expired | Active -> Complete / Failed / Abandoned / Void.
  // Escrow conservation is guaranteed in every transition; all timers & spawned entities stop cleanly on leave/end.
  internal static class ContractEngine
  {
    internal const int ExpiryTurns = 5;
    internal const float AggressorPostHostilitySec = 120f;
    internal const int OpenDoorsTurns = 8;
    internal const float FreeAbandonSec = 30f; // a click on the wrong button must not cost 2 Favor

    internal static List<ContractInstance> Posted = new();
    internal static List<ContractInstance> Active = new();
    internal static HashSet<string> CompletedCodes = new();
    internal static int[] OpenDoorsUntilTurn = new int[24]; // clientSlot -> free routes until turn
    internal static int NextContractNumber = 1;
    internal static int TotalCompleted;
    internal static int TotalFailed;
    internal static int TotalAbandoned;
    internal static int TotalVoided;

    private const float TickSeconds = 1f;
    private static int _lastTurn = -1;
    private static bool _firstStoryAnnounced;
    private static AiRepeat _tickTask;
    private static float[] _hostileUntilClock = new float[24];

    internal static void Setup()
    {
      if (_tickTask != null)
      {
        return;
      }

      ContractCatalogue.EnsureLoaded();
      Distress.Setup();

      GreatAllianceTaxation.OnConvoyDispatched = OnTaxConvoyDispatched;
      GreatAllianceTaxation.OnConvoyEnded = OnTaxConvoyEnded;

      _tickTask = AiApi.Every("brann contracts", TickSeconds, Tick);
    }

    internal static void StopAndVoidAll()
    {
      for (var i = Posted.Count - 1; i >= 0; i--)
      {
        EndContract(Posted[i], ContractStatus.Void);
      }

      for (var i = Active.Count - 1; i >= 0; i--)
      {
        EndContract(Active[i], ContractStatus.Void);
      }

      _tickTask?.Stop();
      _tickTask = null;
      Distress.Stop();
      Board.Stop();
      ContractBoard.Stop();
      LeagueOffice.Stop();
      MenuDialog.CloseAll();
      GreatAllianceTaxation.OnConvoyDispatched = null;
      GreatAllianceTaxation.OnConvoyEnded = null;
    }

    internal static bool WasCompleted(string code) => CompletedCodes.Contains(code);

    // the same contract twice at the same time makes no sense, whoever posted it (an event, an insurgency, one camp)
    internal static bool IsOpen(string code, int clientSlot)
    {
      for (var i = 0; i < Posted.Count; i++)
      {
        if (Posted[i].Def.Code == code && (Posted[i].Def.Kind != ContractKind.OpenWork || Posted[i].ClientSlot == clientSlot))
        {
          return true;
        }
      }

      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Def.Code == code)
        {
          return true;
        }
      }

      return false;
    }

    internal static bool IsRunning(string code)
    {
      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Def.Code == code)
        {
          return true;
        }
      }

      return false;
    }

    internal static bool HasOpenPosting(int clientSlot)
    {
      for (var i = 0; i < Posted.Count; i++)
      {
        if (Posted[i].ClientSlot == clientSlot)
        {
          return true;
        }
      }

      return false;
    }

    internal static int ActiveRegionalCount()
    {
      var n = 0;
      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Def.Kind == ContractKind.Regional)
        {
          n++;
        }
      }

      return n;
    }

    internal static int ActiveClientForRegion(int region)
    {
      if (region <= 0)
      {
        return -1;
      }

      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Region == region)
        {
          return Active[i].ClientSlot;
        }
      }

      return -1;
    }

    internal static bool HasOpenDoorsOn(int ownerSlot)
    {
      return ownerSlot >= 0 && ownerSlot < 24 && GameTimeManager.Turn < OpenDoorsUntilTurn[ownerSlot];
    }

    // Client posts a contract -> fee enters Escrow immediately.
    internal static ContractInstance Post(player client, string code, string sweetener, bool forceTest)
    {
      ContractCatalogue.EnsureLoaded();
      if (client == null || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return null;
      }

      var def = ContractCatalogue.Get(code);
      if (def == null)
      {
        return null;
      }

      var pid = GetPlayerId(client);
      var turn = GameTimeManager.Turn;
      if (!forceTest)
      {
        if (!Diplomacy.MayHire(client) || HasOpenPosting(pid) || Locks.IsClientOnCooldown(pid, turn))
        {
          return null;
        }

        if (!Locks.CanUseSweetener(pid, sweetener))
        {
          sweetener = "none";
        }
      }

      var baseFee = ContractSize.Fee(def.Size);
      var clientFee = AidLedger.AdjustedFee(client, baseFee, out var blocksLarge);
      if (!forceTest && blocksLarge && def.Size == ContractSize.Large)
      {
        return null;
      }

      var gold = GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < clientFee)
      {
        if (!forceTest)
        {
          return null;
        }

        clientFee = gold > 0 ? gold : 0;
      }

      var region = def.FixedRegion;
      var aggSlot = -1;
      var cpId = 0;
      if (def.Kind == ContractKind.Regional)
      {
        region = Distress.BestDistressRegion(pid, out aggSlot, out cpId);
        if (forceTest && aggSlot < 0) // -testkit post: the nearest enemy control point stands in for a real loss
        {
          var near = ContractSites.EnemyCpNear(client, false);
          if (near != null)
          {
            aggSlot = GetPlayerId(near.Owner);
            cpId = near.UnitType;
            region = RegionsTable.RegionOf(near);
          }
        }

        if (region <= 0 || aggSlot < 0)
        {
          return null;
        }
      }

      var inst = new ContractInstance
      {
        Def = def,
        ClientSlot = pid,
        AggressorSlot = aggSlot,
        TargetCpTypeId = cpId,
        Region = region,
        Status = ContractStatus.Posted,
        Sweetener = string.IsNullOrEmpty(sweetener) ? "none" : sweetener,
        BaseFee = baseFee,
        ClientPaid = clientFee,
        PostedTurn = turn,
        Forced = forceTest
      };

      // 0.89.1: first the places, then the money -- a contract that has no place now costs nothing
      if (!Prepare(inst, client))
      {
        Tell.Note(client, "\"" + def.Title + "\" is not possible right now.");
        return null;
      }

      if (def.Kind != ContractKind.Regional)
      {
        // a control point he frees near the work goes to this client (Liberation)
        var near = ContractSites.NearestCp(inst.TargetX, inst.TargetY, cp => true);
        inst.Region = near == null ? RegionsTable.OwnZone : RegionsTable.RegionOf(near);
      }

      var id = NextContractNumber++;
      inst.Id = id;
      SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, gold - clientFee);
      Escrow.Deposit(id, pid, clientFee, baseFee);
      Posted.Add(inst);

      if (!_firstStoryAnnounced)
      {
        _firstStoryAnnounced = true;
        Tell.Story("Explorers' League", "The Explorers' League takes contracts at the Hourglass of Fate.");
        Tell.NoteBrann("There is work on the Contract Board: open it with the button in the tracker (top right).");
      }

      // 0.89.2: the board and the tracker show the rest; a line of chat only for a cry for help or a person at the keyboard
      inst.PlaceName = ContractSites.PlaceName(inst);
      if (def.Kind == ContractKind.Regional)
      {
        Tell.NoteBrann(AdventurerUtil.FactionName(pid) + " calls for help: " + def.Title + " (Contract Board).");
      }
      else if (!AiApi.IsBot(client))
      {
        Tell.NoteBrann(AdventurerUtil.FactionName(pid) + " offers you a contract: " + def.Title + " (Contract Board).");
      }

      ContractBoard.Refresh();
      Tell.Note(client, "Posted contract No. " + I2S(id) + ": " + def.Title + " (" + I2S(clientFee) + "g held in escrow).");
      return inst;
    }

    internal static bool Accept(int contractId)
    {
      ContractInstance inst = null;
      var idx = -1;
      for (var i = 0; i < Posted.Count; i++)
      {
        if (Posted[i].Id == contractId)
        {
          inst = Posted[i];
          idx = i;
          break;
        }
      }

      if (inst == null)
      {
        return false;
      }

      var isReg = inst.Def.Kind == ContractKind.Regional;
      if (!Locks.CanAcceptNew(Active.Count, ActiveRegionalCount(), isReg))
      {
        Tell.NoteBrann(Active.Count >= Locks.MaxActiveContracts
          ? "You already have two jobs. Finish one, or give one up at the League Office."
          : "Only one cry for help at a time: finish the other one first.");
        return false;
      }

      var turn = GameTimeManager.Turn;
      Posted.RemoveAt(idx);
      inst.Status = ContractStatus.Active;
      inst.AcceptedTurn = turn;
      inst.AcceptedClock = AdventurerState.Clock;
      inst.DeadlineTurn = turn + ContractSize.Turns(inst.Def.Size);
      Active.Add(inst);

      // Regional aggressor becomes hostile to Brann
      if (isReg && inst.AggressorSlot >= 0 && inst.AggressorSlot < 24)
      {
        AdventurerState.HostileTo[inst.AggressorSlot] = true;
        _hostileUntilClock[inst.AggressorSlot] = 1e9f;
        Diplomacy.Refresh();
      }

      // Spawn contract witness N11 (spawns/timers only start after Brann reaches the witness!)
      var captured = inst;
      inst.Witness = NpcManager.Spawn(
        "wit_" + I2S(inst.Id),
        "Witness: " + inst.Def.Title,
        AdventurerConfig.WitnessUnitId,
        inst.TargetX,
        inst.TargetY,
        inst.Def.WitnessLine,
        true,
        () => OnWitnessReached(captured),
        () => OnWitnessReached(captured));
      if (inst.Witness != null)
      {
        inst.Witness.Hint = inst.Def.Summary;
      }

      // Create light-blue F9 quest for Brann (P13)
      var brannFac = AdventurerState.Owner?.GetPlayerData().Faction;
      if (brannFac != null)
      {
        var q = new ContractQuest(
          inst.Id,
          inst.Def.Title,
          inst.Def.Summary + (inst.Site != "" ? " Place: " + inst.Site + "." : "") + " Speak with the witness to begin.",
          I2S(inst.BaseFee) + " gold, " + I2S(ContractSize.Favor(inst.Def.Size)) + " Favor, " + I2S(ContractSize.Xp(inst.Def.Size)) + " XP.",
          "Meet the witness at the contract site",
          inst.TargetX,
          inst.TargetY,
          true);
        inst.BrannQuest = q;
        brannFac.AddQuest(q);
      }

      // EV-4 lends classic Cloak of Shadows immediately if Brann lacks one
      if (inst.Def.Code == "EV-4" && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        if (!HasItemOfType(AdventurerState.Hero, AdventurerConfig.CloakClassicItemId))
        {
          var cloak = UnitAddItemById(AdventurerState.Hero, AdventurerConfig.CloakClassicItemId);
          if (cloak != null)
          {
            SetItemDroppable(cloak, false);
            inst.LentCloak = true;
            Tell.NoteBrann("The client lent you a Cloak of Shadows for the convoy escort.");
          }
        }
      }

      Tell.Note(Player(inst.ClientSlot), "Brann Bronzebeard accepted contract No. " + I2S(inst.Id) + ": " + inst.Def.Title + ".");
      return true;
    }

    internal static void Abandon(int contractId)
    {
      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Id == contractId)
        {
          EndContract(Active[i], ContractStatus.Abandoned);
          return;
        }
      }
    }

    internal static bool AbandonIsFree(ContractInstance c) =>
      !c.WitnessReached && AdventurerState.Clock - c.AcceptedClock <= FreeAbandonSec;

    // where he has to go now: the witness, the nearest open place of the work, a living target, else the contract's place
    internal static void Where(ContractInstance c, out float x, out float y)
    {
      x = c.TargetX;
      y = c.TargetY;
      if (!c.WitnessReached)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      var hx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : x;
      var hy = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : y;
      var best = 1e14f;
      if (c.Marks != null)
      {
        for (var i = 0; i < c.Marks.X.Count; i++)
        {
          var d = AdventurerUtil.DistSq(hx, hy, c.Marks.X[i], c.Marks.Y[i]);
          if (!c.Marks.Done[i] && d < best)
          {
            best = d;
            x = c.Marks.X[i];
            y = c.Marks.Y[i];
          }
        }
      }

      for (var i = 0; i < c.Targets.Count && c.Marks == null; i++)
      {
        var t = c.Targets[i];
        if (AdventurerUtil.IsAlive(t) && AdventurerUtil.DistSq(hx, hy, GetUnitX(t), GetUnitY(t)) < best)
        {
          best = AdventurerUtil.DistSq(hx, hy, GetUnitX(t), GetUnitY(t));
          x = GetUnitX(t);
          y = GetUnitY(t);
        }
      }

      if (AdventurerUtil.IsAlive(c.Prey))
      {
        x = GetUnitX(c.Prey);
        y = GetUnitY(c.Prey);
      }

      if (c.DigStarted && Dig.HasActive)
      {
        x = Dig.SearchX;
        y = Dig.SearchY;
      }
    }

    internal static void Complete(ContractInstance c) => EndContract(c, ContractStatus.Complete);

    internal static void EndContract(ContractInstance c, int newStatus)
    {
      if (c == null || c.Status == ContractStatus.Complete || c.Status == ContractStatus.Failed
          || c.Status == ContractStatus.Abandoned || c.Status == ContractStatus.Void || c.Status == ContractStatus.Expired)
      {
        return;
      }

      var wasActive = c.Status == ContractStatus.Active;
      c.Status = newStatus;
      Posted.Remove(c);
      Active.Remove(c);
      if (newStatus == ContractStatus.Complete)
      {
        ContractCatalogue.ApplyClientReward(c); // before the cleanup: it needs the places of the contract
      }

      CleanupContractEntities(c);

      var client = Player(c.ClientSlot);
      var turn = GameTimeManager.Turn;

      if (newStatus == ContractStatus.Complete)
      {
        TotalCompleted++;
        CompletedCodes.Add(c.Def.Code);
        var pay = Escrow.SettleComplete(c.Id, out _);
        if (AdventurerState.Owner != null && pay > 0)
        {
          SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD,
            GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD) + pay);
        }

        Favor.Add(ContractSize.Favor(c.Def.Size), "Contract " + c.Def.Code);
        if (AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          AddHeroXP(AdventurerState.Hero, ContractSize.Xp(c.Def.Size), true);
        }

        Loyalty.RecordContractComplete(c.ClientSlot, c.Def.Size, c.Def.Kind == ContractKind.Dwarven);
        TombAndSide.LastCompletedClientSlot = c.ClientSlot;
        var clientFacName = client.GetPlayerData().Faction?.Name ?? ("P" + I2S(c.ClientSlot + 1));
        OldGodsWhisper.OnContractCompleted(clientFacName);
        Locks.LockClient(c.ClientSlot, turn);
        Locks.RecordSweetener(c.ClientSlot, c.Sweetener);

        if (c.Sweetener == "open_doors")
        {
          OpenDoorsUntilTurn[c.ClientSlot] = turn + OpenDoorsTurns;
          Tell.NoteBrann("Sweetener active: Open Doors (free routes on client land for 8 turns).");
        }

        if (c.Def.Kind == ContractKind.Regional)
        {
          Locks.LockRegion(c.Region, turn);
          if (c.AggressorSlot >= 0)
          {
            Locks.LockPair(c.ClientSlot, c.AggressorSlot, turn);
          }
        }

        Tell.PlayKey(client, c.Def.DoneLine);
        Tell.NoteBrann("\"" + c.Def.Title + "\" is done (+" + I2S(pay) + " gold, +" + I2S(ContractSize.Favor(c.Def.Size)) + " Favor).");
        c.BrannQuest?.Finish(true);
      }
      else if (newStatus == ContractStatus.Failed)
      {
        TotalFailed++;
        var refund = Escrow.SettleFailed(c.Id);
        if (refund > 0)
        {
          SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + refund);
        }

        if (AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          AddHeroXP(AdventurerState.Hero, ContractSize.Xp(c.Def.Size) / 4, true);
        }

        Tell.PlayKey(client, "c.fail");
        Tell.NoteBrann("\"" + c.Def.Title + "\" has failed.");
        c.BrannQuest?.Finish(false);
      }
      else if (newStatus == ContractStatus.Abandoned)
      {
        TotalAbandoned++;
        var refund = Escrow.SettleFullRefund(c.Id);
        if (refund > 0)
        {
          SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + refund);
        }

        var free = AbandonIsFree(c);
        if (!free)
        {
          Favor.SpendUpTo(2);
          Locks.LockAbandonedType(c.Def.Code, turn);
        }

        Tell.Note(client, "Brann abandoned contract No. " + I2S(c.Id) + ". Full fee (" + I2S(refund) + "g) refunded.");
        Tell.NoteBrann("You gave up \"" + c.Def.Title + "\"" + (free ? "." : " (-2 Favor)."));
        c.BrannQuest?.Finish(false);
      }
      else // Void or Expired
      {
        if (newStatus == ContractStatus.Void)
        {
          TotalVoided++;
        }

        var refund = Escrow.SettleFullRefund(c.Id);
        if (refund > 0)
        {
          SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + refund);
        }

        Tell.Note(client, "Contract No. " + I2S(c.Id) + " ended (" + (newStatus == ContractStatus.Expired ? "expired" : "void") + "). " + I2S(refund) + "g refunded.");
        c.BrannQuest?.Finish(false);
      }

      // Named aggressor stays hostile for 120 s after a Regional Contract ends (B 2.3, G18)
      if (wasActive && c.Def.Kind == ContractKind.Regional && c.AggressorSlot >= 0 && c.AggressorSlot < 24)
      {
        _hostileUntilClock[c.AggressorSlot] = AdventurerState.Clock + AggressorPostHostilitySec;
      }
    }

    // External completion hooks from Digs and Bosses: one dig counts for ONE contract (the one accepted first)
    internal static void NotifyDigCompleted(string siteName)
    {
      for (var i = 0; i < Active.Count; i++)
      {
        if (OpenWorkContracts.OnDig(Active[i], siteName))
        {
          return;
        }
      }
    }

    internal static void NotifyBossDefeated(string bossCode)
    {
      for (var i = Active.Count - 1; i >= 0; i--)
      {
        var c = Active[i];
        var code = c.Def.Code;
        if ((bossCode == "B1" && code == "DW-4")
            || (bossCode == "B2" && code == "IN-3")
            || (bossCode == "B11a" && code == "IN-6")
            || (bossCode == "B3" && (code == "DW-5" || code == "IN-7")))
        {
          EndContract(c, ContractStatus.Complete);
        }
      }
    }

    // 0.89.1: an insurgency is over without its boss. Beaten early = the contract is done; it left by itself = void.
    internal static void NotifyInsurgencyOver(string code, bool beaten)
    {
      for (var i = Posted.Count - 1; i >= 0; i--)
      {
        if (Posted[i].Def.Code == code)
        {
          EndContract(Posted[i], ContractStatus.Void);
        }
      }

      for (var i = Active.Count - 1; i >= 0; i--)
      {
        if (Active[i].Def.Code == code)
        {
          EndContract(Active[i], beaten ? ContractStatus.Complete : ContractStatus.Void);
        }
      }
    }

    // ---- what a contract consists of: Prepare (posted), Start (the witness is reached), TickActive ------------------------

    private static bool Prepare(ContractInstance c, player client)
    {
      if (c.Def.Kind == ContractKind.Regional || c.Def.Kind == ContractKind.Scourge)
      {
        return RegionalContracts.Prepare(c, client);
      }

      if (c.Def.Kind == ContractKind.Event)
      {
        return EventContracts.Prepare(c);
      }

      if (c.Def.Kind == ContractKind.OpenWork || c.Def.TargetSite != "")
      {
        return OpenWorkContracts.Prepare(c, client);
      }

      // the boss contracts (DW-4, DW-5, IN-*): their witness stands outside the arena
      c.TargetX = c.Def.AnchorX;
      c.TargetY = c.Def.AnchorY;
      return AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY);
    }

    private static void OnWitnessReached(ContractInstance c)
    {
      if (c.Status != ContractStatus.Active || c.WitnessReached)
      {
        return;
      }

      c.WitnessReached = true;
      var code = c.Def.Code;
      if (c.Def.Kind == ContractKind.Regional || c.Def.Kind == ContractKind.Scourge)
      {
        RegionalContracts.Start(c);
      }
      else if (c.Def.Kind == ContractKind.Event)
      {
        EventContracts.Start(c);
      }
      else if (code == "DW-4")
      {
        JournalStop2.StartStaffHunt();
        c.Step("Find both halves of the staff (Badlands and Loch Modan), open Uldaman's vault and beat Ironaya");
      }
      else if (code == "DW-5")
      {
        BossesStop2.WakeThermaplugg();
        c.Step("Beat Mekgineer Thermaplugg outside Gnomeregan");
      }
      else if (c.Def.Kind == ContractKind.Insurgency)
      {
        c.Step(code == "IN-3" ? "Find the hermit's three ingredients before he does"
          : code == "IN-7" ? "Shut the three valves of Gnomeregan" : "Break the three idols that call the tide");
        TickInsurgency(c);
      }
      else
      {
        OpenWorkContracts.Start(c);
      }
    }

    private static void Tick()
    {
      if (!AdventurerState.Active)
      {
        return;
      }

      var turn = GameTimeManager.Turn;
      if (turn != _lastTurn && turn >= 2) // the hourglasses themselves are built during turn 1
      {
        _lastTurn = turn;
        Board.EnsureGoodHourglasses(); // factions that arrived later, or changed sides
      }

      // Expire post-contract aggressor hostility (120 s)
      for (var i = 0; i < 24; i++)
      {
        if (AdventurerState.HostileTo[i] && _hostileUntilClock[i] > 0f && AdventurerState.Clock >= _hostileUntilClock[i])
        {
          AdventurerState.HostileTo[i] = false;
          _hostileUntilClock[i] = 0f;
          Diplomacy.Refresh();
        }
      }

      // Expire unaccepted postings after 5 turns
      for (var i = Posted.Count - 1; i >= 0; i--)
      {
        var p = Posted[i];
        if (!Diplomacy.MayHire(Player(p.ClientSlot)))
        {
          EndContract(p, ContractStatus.Void);
        }
        else if (turn - p.PostedTurn >= ExpiryTurns)
        {
          EndContract(p, ContractStatus.Expired);
        }
      }

      // Tick active contracts
      for (var i = Active.Count - 1; i >= 0; i--)
      {
        if (i >= Active.Count)
        {
          continue; // the one before ended this one, too
        }

        var c = Active[i];
        var client = Player(c.ClientSlot);
        if (!Diplomacy.MayHire(client))
        {
          EndContract(c, ContractStatus.Void);
          continue;
        }

        if (c.Def.Kind == ContractKind.Regional && !c.Forced && Distress.IsStabilised(c.ClientSlot))
        {
          Tell.NoteBrann(AdventurerUtil.FactionName(c.ClientSlot) + " has recovered.");
          EndContract(c, ContractStatus.Complete);
          continue;
        }

        if (turn >= c.DeadlineTurn && !c.GoalReached)
        {
          EndContract(c, ContractStatus.Failed);
          continue;
        }

        if (c.WitnessReached)
        {
          TickActive(c);
        }
      }
    }

    // In the Omen Brann ends it with three places; later only the boss counts, and he need not wait for the siege.
    private static void TickInsurgency(ContractInstance c)
    {
      var code = c.Def.Code;
      if (c.Stage != 0 || InsurgencyDirector.StageOf(code) == InsurgencyDirector.StageOmen)
      {
        return;
      }

      c.Stage = 1;
      InsurgencyDirector.WakeBoss(code);
      c.Step(code == "IN-3" ? "Beat Stitches on his way to Darkshire and Goldshire"
        : code == "IN-7" ? "Beat Mekgineer Thermaplugg outside Gnomeregan"
        : "Beat Commander Sivara on the coast of the Broken Isles and take the Tidestone");
    }

    private static void TickActive(ContractInstance c)
    {
      if (c.Def.Kind == ContractKind.Insurgency)
      {
        TickInsurgency(c);
        return;
      }

      if (c.Def.Kind == ContractKind.Regional || c.Def.Kind == ContractKind.Scourge)
      {
        RegionalContracts.Tick(c, TickSeconds);
      }
      else if (c.Def.Kind == ContractKind.Event)
      {
        EventContracts.Tick(c, TickSeconds);
      }
      else if (c.Def.Kind == ContractKind.OpenWork || c.Site != "")
      {
        OpenWorkContracts.Tick(c, TickSeconds);
      }
    }

    private static void OnTaxConvoyDispatched(float ax, float ay, int ambushIdx)
    {
      for (var i = 0; i < Active.Count; i++)
      {
        var c = Active[i];
        if (c.Def.Code == "EV-4")
        {
          c.ConvoySeen = true;
          Tell.Alarm(AdventurerState.Owner, "ev4_ambush",
            "Tax convoy departed! Ambush spotted ahead -- ping on minimap.", true, ax, ay);
        }
      }
    }

    private static void OnTaxConvoyEnded(float ratio, int arrived, int total)
    {
      for (var i = Active.Count - 1; i >= 0; i--)
      {
        var c = Active[i];
        if (c.Def.Code == "EV-4" && c.ConvoySeen) // not the convoy that was on the road before he took the job
        {
          if (arrived >= 4)
          {
            EndContract(c, ContractStatus.Complete);
          }
          else
          {
            EndContract(c, ContractStatus.Failed);
          }
        }
      }
    }

    private static void CleanupContractEntities(ContractInstance c)
    {
      if (c.Witness != null)
      {
        NpcManager.Remove(c.Witness);
        c.Witness = null;
      }

      for (var i = 0; i < c.Spawns.Count; i++)
      {
        var u = c.Spawns[i];
        if (u != null && GetUnitTypeId(u) != 0)
        {
          RemoveUnit(u);
        }
      }

      c.Spawns.Clear();
      for (var i = 0; i < c.Targets.Count; i++)
      {
        var t = c.Targets[i];
        if (t != null && GetUnitTypeId(t) != 0)
        {
          RemoveUnit(t);
        }
      }

      c.Targets.Clear();
      c.TargetUntil.Clear();
      c.Marks?.Remove();
      if (c.Def.Code == "TH-3")
      {
        ContractEffects.ShieldOwner = null;
      }

      for (var i = 0; i < c.Effects.Count; i++)
      {
        DestroyEffect(c.Effects[i]);
      }

      c.Effects.Clear();

      for (var i = 0; i < c.FogMods.Count; i++)
      {
        FogModifierStop(c.FogMods[i]);
        DestroyFogModifier(c.FogMods[i]);
      }

      c.FogMods.Clear();

      if (c.LentCloak && AdventurerState.Hero != null)
      {
        RemoveItemOfType(AdventurerState.Hero, AdventurerConfig.CloakClassicItemId);
        c.LentCloak = false;
      }
    }

    private static bool HasItemOfType(unit u, int itemId)
    {
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(u, i);
        if (it != null && GetItemTypeId(it) == itemId)
        {
          return true;
        }
      }

      return false;
    }

    private static void RemoveItemOfType(unit u, int itemId)
    {
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(u, i);
        if (it != null && GetItemTypeId(it) == itemId)
        {
          RemoveItem(it);
          return;
        }
      }
    }

    internal static void ResetForTest()
    {
      StopAndVoidAll();
      Posted.Clear();
      Active.Clear();
      CompletedCodes.Clear();
      NextContractNumber = 1;
      TotalCompleted = 0;
      TotalFailed = 0;
      TotalAbandoned = 0;
      TotalVoided = 0;
      _firstStoryAnnounced = false;
      for (var i = 0; i < 24; i++)
      {
        OpenDoorsUntilTurn[i] = 0;
        _hostileUntilClock[i] = 0f;
      }
    }
  }
}
