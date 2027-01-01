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
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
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
      return Post(client, code, sweetener, forceTest, out _, false);
    }

    internal static ContractInstance Post(player client, string code, string sweetener, bool forceTest,
      out string reason, bool leaguePaid = false)
    {
      reason = "";
      ContractCatalogue.EnsureLoaded();
      if (client == null || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        reason = "Brann is not active in this game.";
        return null;
      }

      var def = ContractCatalogue.Get(code);
      if (def == null)
      {
        reason = "Unknown contract.";
        return null;
      }

      var pid = GetPlayerId(client);
      var turn = GameTimeManager.Turn;
      if (!forceTest)
      {
        if (!Diplomacy.MayHire(client))
        {
          reason = "The Explorers' League cannot work for your faction.";
          return null;
        }

        if (HasOpenPosting(pid))
        {
          reason = "You already have an open contract waiting for Brann.";
          return null;
        }

        if (Locks.IsClientOnCooldown(pid, turn))
        {
          reason = "Cooldown active until turn " + I2S(Locks.ClientUntilTurn[pid]) + ".";
          return null;
        }

        if (!Locks.CanUseSweetener(pid, sweetener))
        {
          sweetener = "none";
        }
      }

      var baseFee = ContractSize.Fee(def.Size);
      var blocksLarge = false;
      var clientFee = 0;
      if (!leaguePaid)
      {
        clientFee = AidLedger.AdjustedFee(client, baseFee, out blocksLarge);
      }

      if (!leaguePaid && !forceTest && blocksLarge && def.Size == ContractSize.Large)
      {
        reason = "Aid Ledger blocks Large contracts right now (too much recent League help).";
        return null;
      }

      var gold = GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD);
      if (!leaguePaid && gold < clientFee)
      {
        if (!forceTest)
        {
          reason = "Needs " + I2S(clientFee) + " gold, you have " + I2S(gold) + ".";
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
          reason = "No distressed region available for this contract.";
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
        Forced = forceTest,
        LeaguePaid = leaguePaid
      };

      // 0.89.1: first the places, then the money -- a contract that has no place now costs nothing
      if (!Prepare(inst, client))
      {
        reason = "\"" + def.Title + "\" is not possible right now.";
        Tell.Note(client, reason);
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
      // Section 5: 30% chance for a twist (Rush, Elite, or Night work between 18:00 and 06:00)
      if (!forceTest && !leaguePaid && GetRandomInt(1, 10) <= 3)
      {
        var tod = GetFloatGameState(GAME_STATE_TIME_OF_DAY);
        var isNight = tod >= 18f || tod < 6f;
        var roll = GetRandomInt(1, isNight ? 3 : 2);
        inst.Twist = roll;
        if (roll == ContractInstance.TwistRush)
        {
          inst.BaseFee = (baseFee * 3) / 2;
        }
      }

      if (clientFee > 0)
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, gold - clientFee);
      }

      Escrow.Deposit(id, pid, clientFee, inst.BaseFee);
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
      Cue.Play(Cue.OfferNew, AdventurerState.Owner);
      MapIcons.Refresh();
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
      inst.LongMode = Features.BrannLongContracts;
      var dur = ContractSize.Turns(inst.Def.Size);
      if (inst.Twist == ContractInstance.TwistRush)
      {
        dur = dur / 2;
        if (dur < 2) dur = 2;
      }

      inst.DeadlineTurn = turn + dur;
      Active.Add(inst);
      Cue.Play(Cue.ContractAccept, AdventurerState.Owner);
      Cue.Play(Cue.ContractAccept, Player(inst.ClientSlot));
      MapIcons.Refresh();

      // Regional aggressor becomes hostile to Brann
      if (isReg && inst.AggressorSlot >= 0 && inst.AggressorSlot < 24)
      {
        AdventurerState.HostileTo[inst.AggressorSlot] = true;
        _hostileUntilClock[inst.AggressorSlot] = 1e9f;
        Diplomacy.Refresh();
      }

      // Section 5: witness stands 250 beside the work and speaks once within 600 -- NO meeting required!
      var wx = inst.TargetX + 250f;
      var wy = inst.TargetY;
      AdventurerUtil.FindWalkable(ref wx, ref wy);
      inst.Witness = NpcManager.Spawn(
        "wit_" + I2S(inst.Id),
        "Witness: " + inst.Def.Title,
        AdventurerConfig.WitnessUnitId,
        wx,
        wy,
        inst.Def.WitnessLine,
        false,
        null,
        null);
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
          inst.Def.Title + inst.TwistSuffix(),
          inst.Def.Summary + (inst.Site != "" ? " Place: " + inst.Site + "." : ""),
          I2S(inst.BaseFee) + " gold, " + I2S(ContractSize.Favor(inst.Def.Size)) + " Favor, " + I2S(ContractSize.Xp(inst.Def.Size)) + " XP.",
          inst.Def.Summary,
          inst.TargetX,
          inst.TargetY,
          true);
        inst.BrannQuest = q;
        brannFac.AddQuest(q);
      }

      // Start immediately on accept (Correction B: enemies, wagons, waves & hold timers gate on arrival)
      StartContractWork(inst);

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
      !c.Arrived && AdventurerState.Clock - c.AcceptedClock <= FreeAbandonSec;

    // A12 / D8: where he has to go now -- asks the system that owns the work, never leaks hidden TH-4 boxes
    internal static void Where(ContractInstance c, out float x, out float y)
    {
      x = c.TargetX;
      y = c.TargetY;
      if (!c.WitnessReached)
      {
        return;
      }

      var code = c.Def.Code;
      var hero = AdventurerUtil.ActiveUnit();
      var hx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : x;
      var hy = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : y;

      // D8: TH-4 pings the threatened seat (never hidden strongboxes); after 2 boxes, nearest workshop
      if (code == "TH-4")
      {
        if (c.Marks != null && c.Marks.DoneCount >= 2)
        {
          if (Workshops.NearestOpen(hx, hy, out var wx, out var wy))
          {
            x = wx;
            y = wy;
          }

          return;
        }

        var seat = AiApi.SafeCp(c.TargetCpTypeId);
        if (seat?.Unit != null)
        {
          x = GetUnitX(seat.Unit);
          y = GetUnitY(seat.Unit);
        }

        return;
      }

      // A12: boss & insurgency contracts point to live boss / vault / Omen marks
      if (code == "DW-4")
      {
        var b1 = BossFrame.FindByCode("B1");
        if (b1 != null && AdventurerUtil.IsAlive(b1.Unit))
        {
          x = GetUnitX(b1.Unit);
          y = GetUnitY(b1.Unit);
          return;
        }

        if (JournalStop2.WhereStaffOrVault(hx, hy, out var sx, out var sy))
        {
          x = sx;
          y = sy;
          return;
        }
      }

      if (code == "DW-5")
      {
        var b3 = BossFrame.FindByCode("B3");
        if (b3 != null && AdventurerUtil.IsAlive(b3.Unit))
        {
          x = GetUnitX(b3.Unit);
          y = GetUnitY(b3.Unit);
          return;
        }
      }

      if (code == "DW-7")
      {
        x = JournalStop2.AlteracPerchX;
        y = JournalStop2.AlteracPerchY;
        return;
      }

      if (c.Def.Kind == ContractKind.Insurgency)
      {
        if (InsurgencyDirector.WhereWork(code, hx, hy, out var ix, out var iy))
        {
          x = ix;
          y = iy;
          return;
        }
      }

      if (code == "TH-1" && c.Marks != null && c.Marks.DoneCount >= 2)
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        if (cp?.Unit != null)
        {
          x = GetUnitX(cp.Unit);
          y = GetUnitY(cp.Unit);
          return;
        }
      }

      if (code == "TH-2")
      {
        var bestW = 1e14f;
        var foundW = false;
        for (var i = 0; i < c.Targets.Count; i++)
        {
          var t = c.Targets[i];
          if (AdventurerUtil.IsAlive(t))
          {
            var d = AdventurerUtil.DistSq(hx, hy, GetUnitX(t), GetUnitY(t));
            if (d < bestW)
            {
              bestW = d;
              x = GetUnitX(t);
              y = GetUnitY(t);
              foundW = true;
            }
          }
        }

        if (!foundW && (c.RoadAx != 0f || c.RoadAy != 0f))
        {
          x = c.RoadAx;
          y = c.RoadAy;
        }

        return;
      }

      if (code == "EV-4")
      {
        // Tax convoy road between Stormwind and Dalaran
        x = 9500f;
        y = -5000f;
        return;
      }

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
        x = Dig.SiteRevealed ? Dig.AnchorX : Dig.SearchX;
        y = Dig.SiteRevealed ? Dig.AnchorY : Dig.SearchY;
      }
    }

    internal static void Complete(ContractInstance c) => EndContract(c, ContractStatus.Complete);

    internal static void Fail(ContractInstance c, string reason)
    {
      if (reason != "" && AdventurerState.Owner != null)
      {
        Tell.NoteBrann(reason);
      }

      EndContract(c, ContractStatus.Failed);
    }

    internal static void VoidWithRefund(ContractInstance c, string reason)
    {
      if (reason != "" && AdventurerState.Owner != null)
      {
        Tell.NoteBrann(reason);
      }

      EndContract(c, ContractStatus.Void);
    }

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

        Favor.Add(ContractSize.Favor(c.Def.Size) + Brann.BrannTalents.ContractBonusFavor(), "Contract " + c.Def.Code);
        if (c.Twist == ContractInstance.TwistElite)
        {
          Relics.Award(GetRandomInt(0, Anchors.ThemeCount - 1));
        }
        if (AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          AddHeroXP(AdventurerState.Hero, ContractSize.Xp(c.Def.Size), true);
        }

        Loyalty.RecordContractComplete(c.ClientSlot, c.Def.Size);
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
        Cue.Play(Cue.ContractDone, AdventurerState.Owner);
        Cue.Play(Cue.ContractDone, client);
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

        Tell.PlayKey(client, "contract.fail");
        Tell.NoteBrann("\"" + c.Def.Title + "\" has failed.");
        Cue.Play(Cue.ContractFail, AdventurerState.Owner);
        Cue.Play(Cue.ContractFail, client);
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
        Cue.Play(Cue.ContractFail, client);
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
          Cue.Play(Cue.ContractFail, client);
        }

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

    private static void StartContractWork(ContractInstance c)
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
        JournalStop2.StartStaffHunt(c.LongMode);
        c.Step(c.LongMode
          ? "Find both halves of the staff, open Uldaman's vault and beat Ironaya"
          : "Touch Uldaman's vault door (17400, -9216) and beat Ironaya");
      }
      else if (code == "DW-5")
      {
        // Section 5: Thermaplugg wakes when Brann comes within 900
        c.Step("Approach Gnomeregan (within 900) and beat Mekgineer Thermaplugg");
      }
      else if (code == "DW-7")
      {
        // A1: single owner in JournalStop2 ("Wings of Alterac")
        if (AdventurerState.GryphonUnlocked)
        {
          EndContract(c, ContractStatus.Void);
          return;
        }

        JournalStop2.EnsureAlteracGryphonStarted();
        c.Step("Hold the Wildhammer aviary perch in Alterac Mountains (15 s vs 3 harpies)");
      }
      else if (c.Def.Kind == ContractKind.Insurgency)
      {
        c.Step(code == "IN-3" ? "Touch 3 ingredients (or beat Stitches)"
          : code == "IN-7" ? "Shoot 3 valves with [Q] (or beat Thermaplugg)" : "Shoot 3 idols with [Q] (or beat Sivara)");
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

      // Expire unaccepted postings after 5 turns (also withdraw DW-7 if Gryphon already unlocked)
      for (var i = Posted.Count - 1; i >= 0; i--)
      {
        var p = Posted[i];
        if (!Diplomacy.MayHire(Player(p.ClientSlot)) || (p.Def.Code == "DW-7" && AdventurerState.GryphonUnlocked))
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
          // B7: client recovered on its own -> full pay only if Brann started work, else full refund
          var startedWork = c.WitnessReached && (c.HasMadeProgress || c.WagonsKilled > 0 || c.Seconds > 0f
                                                 || (c.Marks != null && c.Marks.DoneCount > 0));
          Tell.NoteBrann(AdventurerUtil.FactionName(c.ClientSlot) + " has recovered.");
          EndContract(c, startedWork ? ContractStatus.Complete : ContractStatus.Void);
          continue;
        }

        if (turn >= c.DeadlineTurn && !c.GoalReached)
        {
          EndContract(c, ContractStatus.Failed);
          continue;
        }

        if (!c.TurnLeftWarned && !c.GoalReached && c.DeadlineTurn - turn == 1)
        {
          c.TurnLeftWarned = true;
          Cue.Play(Cue.TurnLeft, AdventurerState.Owner);
        }

        if (c.WitnessReached)
        {
          // Section 5: witness speaks once when Brann comes within 600
          if (!c.WitnessSpoke && c.Witness != null && AdventurerUtil.HeroWithin(c.Witness.X, c.Witness.Y, 600f))
          {
            c.WitnessSpoke = true;
            if (!string.IsNullOrEmpty(c.Def.WitnessLine))
            {
              Tell.PlayKey(AdventurerState.Owner, c.Def.WitnessLine);
            }
          }

          // TwistNight: wake sleeping guards once Brann comes within 400
          if (c.Twist == ContractInstance.TwistNight && c.Spawns.Count > 0)
          {
            var hero = AdventurerUtil.ActiveUnit();
            if (AdventurerUtil.IsAlive(hero))
            {
              var hx = GetUnitX(hero);
              var hy = GetUnitY(hero);
              for (var s = 0; s < c.Spawns.Count; s++)
              {
                var u = c.Spawns[s];
                if (AdventurerUtil.IsAlive(u) && AdventurerUtil.DistSq(hx, hy, GetUnitX(u), GetUnitY(u)) <= 400f * 400f)
                {
                  UnitWakeUp(u);
                }
              }
            }
          }

          // DW-5: Thermaplugg wakes when Brann comes within 900
          if (c.Def.Code == "DW-5" && !c.Arrived && AdventurerUtil.HeroWithin(c.Def.AnchorX, c.Def.AnchorY, 900f))
          {
            c.Arrived = true;
            BossesStop2.WakeThermaplugg();
            c.Step("Beat Mekgineer Thermaplugg outside Gnomeregan");
          }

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

      // D11: living guards/raiders flee for 5 s and fade; dead stay as corpses
      AdventurerUtil.SendAway(c.Spawns);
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
      c.Marks = null;
      if (c.Def.Code == "OP-8a" || c.Def.Code == "OP-8b")
      {
        BirdHuntContract.Cleanup(c);
      }
      else if (c.Def.Code == "OP-9")
      {
        RatInfestationContract.Cleanup(c);
      }
      else if (c.Def.Code == "OP-10")
      {
        AqTunnelSabotageContract.Cleanup(c);
      }
      else if (c.Def.Code == "TH-3")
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

      if (c.Def.Code == "OP-1" || c.Def.Code == "OP-2" || c.Def.Code == "DW-1"
          || c.Def.Code == "DW-2" || c.Def.Code == "DW-3" || c.Def.Code == "DW-6")
      {
        Dig.CancelContractDig();
      }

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
