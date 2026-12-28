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

    internal static List<ContractInstance> Posted = new();
    internal static List<ContractInstance> Active = new();
    internal static HashSet<string> CompletedCodes = new();
    internal static int[] OpenDoorsUntilTurn = new int[24]; // clientSlot -> free routes until turn
    internal static int NextContractNumber = 1;
    internal static int TotalCompleted;
    internal static int TotalFailed;
    internal static int TotalAbandoned;
    internal static int TotalVoided;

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
      Loyalty.Setup();
      AidLedger.Setup();
      Distress.Setup();
      Liberation.Setup();

      GreatAllianceTaxation.OnConvoyDispatched = OnTaxConvoyDispatched;
      GreatAllianceTaxation.OnConvoyEnded = OnTaxConvoyEnded;

      _tickTask = AiApi.Every("brann contracts", 1f, Tick);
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
      Liberation.Stop();
      Board.Stop();
      MenuDialog.CloseAll();
      GreatAllianceTaxation.OnConvoyDispatched = null;
      GreatAllianceTaxation.OnConvoyEnded = null;
    }

    internal static bool WasCompleted(string code) => CompletedCodes.Contains(code);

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
        if (!forceTest && (region <= 0 || aggSlot < 0))
        {
          return null;
        }

        if (region <= 0)
        {
          region = RegionsTable.SouthAlliance;
        }
      }

      var id = NextContractNumber++;
      SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, gold - clientFee);
      Escrow.Deposit(id, pid, clientFee, baseFee);

      var inst = new ContractInstance
      {
        Id = id,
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
        Required = def.RequiredSteps
      };

      ResolveCoordinates(inst);
      Posted.Add(inst);

      if (!_firstStoryAnnounced)
      {
        _firstStoryAnnounced = true;
        Tell.Story("Explorers' League", "The Explorers' League takes contracts at the Hourglass of Fate.");
      }

      var facName = client.GetPlayerData().Faction?.Name ?? ("P" + I2S(pid + 1));
      Tell.NoteBrann("New posting No. " + I2S(id) + " from " + facName + ": " + def.Title
                     + " (" + ContractSize.Tag(def.Size) + ", " + I2S(baseFee) + "g, "
                     + I2S(ContractSize.Favor(def.Size)) + " Favor). Open Field Journal to accept.");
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
        Tell.NoteBrann("Contract limit reached (max 2 active, max 1 Regional).");
        return false;
      }

      var turn = GameTimeManager.Turn;
      Posted.RemoveAt(idx);
      inst.Status = ContractStatus.Active;
      inst.AcceptedTurn = turn;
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
        "Contract Witness (" + inst.Def.Code + ")",
        AdventurerConfig.WitnessUnitId,
        inst.TargetX,
        inst.TargetY,
        inst.Def.WitnessLine,
        true,
        () => OnWitnessReached(captured),
        () => OnWitnessReached(captured));

      // Create light-blue F9 quest for Brann (P13)
      var brannFac = AdventurerState.Owner?.GetPlayerData().Faction;
      if (brannFac != null)
      {
        var q = new ContractQuest(
          inst.Id,
          inst.Def.Title,
          inst.Def.Summary + " Speak with the witness to begin.",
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

        ContractCatalogue.ApplyClientReward(c);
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
        Tell.NoteBrann("Contract No. " + I2S(c.Id) + " complete (+" + I2S(pay) + "g, +" + I2S(ContractSize.Favor(c.Def.Size)) + " Favor).");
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
        Tell.NoteBrann("Contract No. " + I2S(c.Id) + " failed.");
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

        Favor.SpendUpTo(2);
        Locks.LockAbandonedType(c.Def.Code, turn);
        Tell.Note(client, "Brann abandoned contract No. " + I2S(c.Id) + ". Full fee (" + I2S(refund) + "g) refunded.");
        Tell.NoteBrann("Abandoned contract No. " + I2S(c.Id) + " (-2 Favor, type locked for 10 turns).");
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

    // External completion hooks from Digs and Bosses
    internal static void NotifyDigCompleted(string siteName)
    {
      for (var i = Active.Count - 1; i >= 0; i--)
      {
        var c = Active[i];
        if (!c.WitnessReached)
        {
          continue;
        }

        var code = c.Def.Code;
        if (code == "OP-1"
            || (code == "DW-1" && (siteName == "Swamp of Sorrows" || siteName == "Zul'Gurub"))
            || (code == "DW-6" && (siteName == "Loch Modan" || siteName == "Wetlands" || siteName == "Searing Gorge")))
        {
          EndContract(c, ContractStatus.Complete);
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

    private static void OnWitnessReached(ContractInstance c)
    {
      if (c.Status != ContractStatus.Active || c.WitnessReached)
      {
        return;
      }

      c.WitnessReached = true;
      var code = c.Def.Code;
      if (code == "OP-1" || code == "DW-1" || code == "DW-6")
      {
        Dig.StartDigBySiteName(c.Def.TargetSite);
        c.BrannQuest?.UpdateStep("Complete the dig in " + c.Def.TargetSite);
      }
      else if (code == "OP-2")
      {
        SpawnOp2Camp(c);
        c.BrannQuest?.UpdateStep("Free the captives and lead them out of the camp");
      }
      else if (code == "OP-3")
      {
        SetupFourPoles(c);
        c.BrannQuest?.UpdateStep("Plant 4 survey poles (0 of 4)");
      }
      else if (code == "OP-6")
      {
        c.BrannQuest?.UpdateStep("Light your Expedition Beacon near the distressed ally");
      }
      else if (code == "TH-1")
      {
        SetupTh1Marks(c);
        c.BrannQuest?.UpdateStep("Complete 2 of 3 marks and reclaim the Control Point");
        if (AiApi.IsBot(Player(c.ClientSlot)) && c.TargetCpTypeId != 0)
        {
          AiApi.SetCpGoal(Player(c.ClientSlot), "brann_th1", c.TargetCpTypeId, AiApi.PriorityHigh, 180f, false);
        }
      }
      else if (code == "TH-2")
      {
        c.NextSpawnAt = AdventurerState.Clock + 5f;
        c.BrannQuest?.UpdateStep("Destroy 3 of 6 supply wagons (0 of 3)");
      }
      else if (code == "DW-4")
      {
        BossesStop2.WakeIronaya();
        c.BrannQuest?.UpdateStep("Defeat Ironaya in Uldaman");
      }
      else if (code == "DW-5" || code == "IN-7")
      {
        BossesStop2.WakeThermaplugg();
        c.BrannQuest?.UpdateStep("Defeat Mekgineer Thermaplugg outside Gnomeregan");
      }
      else if (code == "IN-3")
      {
        BossesStop2.WakeStitches(0);
        c.BrannQuest?.UpdateStep("Defeat Stitches before he destroys Darkshire");
      }
      else if (code == "IN-6")
      {
        BossesStop2.WakeSivara();
        c.BrannQuest?.UpdateStep("Defeat Commander Sivara and claim the Tidestone");
      }
      else if (code == "EV-4")
      {
        c.BrannQuest?.UpdateStep("Escort at least 4 of 5 tax mules safely to Dalaran");
      }
      else if (code == "DW-2" || code == "DW-3")
      {
        Dig.StartDigBySiteName(c.Def.TargetSite);
        c.BrannQuest?.UpdateStep("Complete the dig in " + c.Def.TargetSite);
      }
      else
      {
        // Channel 6 s at site for remaining Event / Open / Regional / Scourge contracts
        c.ChannelingSec = 0f;
        c.BrannQuest?.UpdateStep("Complete objective at the marked site");
      }
    }

    private static void Tick()
    {
      if (!AdventurerState.Active)
      {
        return;
      }

      var turn = GameTimeManager.Turn;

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
        var c = Active[i];
        var client = Player(c.ClientSlot);
        if (!Diplomacy.MayHire(client))
        {
          EndContract(c, ContractStatus.Void);
          continue;
        }

        if (c.Def.Kind == ContractKind.Regional && Distress.IsStabilised(c.ClientSlot))
        {
          Tell.NoteBrann("Client stabilised (Distress <= 15 for 2 turns). Contract No. " + I2S(c.Id) + " completed!");
          EndContract(c, ContractStatus.Complete);
          continue;
        }

        if (turn >= c.DeadlineTurn)
        {
          EndContract(c, ContractStatus.Failed);
          continue;
        }

        if (c.WitnessReached)
        {
          TickActiveMechanics(c);
        }
      }
    }

    private static void TickActiveMechanics(ContractInstance c)
    {
      var hero = AdventurerState.Hero;
      var heroAlive = AdventurerUtil.IsAlive(hero) && !IsUnitHidden(hero);
      var hx = heroAlive ? GetUnitX(hero) : 0f;
      var hy = heroAlive ? GetUnitY(hero) : 0f;
      var code = c.Def.Code;

      if (code == "OP-2")
      {
        // Alive patrol guards -> once all 4 guards fall or Brann reaches captives within 240, rescue succeeds
        var guardsAlive = 0;
        for (var i = 0; i < c.Spawns.Count; i++)
        {
          if (GetOwningPlayer(c.Spawns[i]) == Player(PLAYER_NEUTRAL_AGGRESSIVE) && AdventurerUtil.IsAlive(c.Spawns[i]))
          {
            guardsAlive++;
          }
        }

        if (guardsAlive == 0 || (heroAlive && AdventurerUtil.DistSq(hx, hy, c.TargetX + 260f, c.TargetY) <= 240f * 240f))
        {
          EndContract(c, ContractStatus.Complete);
        }
      }
      else if (code == "OP-3" && heroAlive)
      {
        for (var m = 0; m < 4; m++)
        {
          if (!c.MarkDone[m] && AdventurerUtil.DistSq(hx, hy, c.MarkX[m], c.MarkY[m]) <= 240f * 240f)
          {
            c.MarkDone[m] = true;
            c.Progress++;
            DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Flare\\FlareCaster.mdl", c.MarkX[m], c.MarkY[m]));
            c.BrannQuest?.UpdateStep("Plant 4 survey poles (" + I2S(c.Progress) + " of 4)");
            if (c.Progress >= 4)
            {
              EndContract(c, ContractStatus.Complete);
              return;
            }
          }
        }
      }
      else if (code == "OP-6")
      {
        if (BrannSpells.IsInBeaconLight(c.TargetX, c.TargetY))
        {
          EndContract(c, ContractStatus.Complete);
        }
      }
      else if (code == "TH-1")
      {
        TickTh1(c, heroAlive, hx, hy);
      }
      else if (code == "TH-2")
      {
        TickTh2(c);
      }
      else if (code != "OP-1" && code != "DW-1" && code != "DW-2" && code != "DW-3" && code != "DW-4"
               && code != "DW-5" && code != "DW-6" && code != "EV-4" && code != "IN-3" && code != "IN-6" && code != "IN-7")
      {
        if (heroAlive && AdventurerUtil.DistSq(hx, hy, c.TargetX, c.TargetY) <= 320f * 320f)
        {
          c.ChannelingSec += 1f;
          if (c.ChannelingSec >= 6f)
          {
            EndContract(c, ContractStatus.Complete);
          }
        }
      }
    }

    private static void TickTh1(ContractInstance c, bool heroAlive, float hx, float hy)
    {
      if (heroAlive && c.Progress < 2)
      {
        for (var m = 0; m < 3; m++)
        {
          if (c.MarkDone[m])
          {
            continue;
          }

          if (AdventurerUtil.DistSq(hx, hy, c.MarkX[m], c.MarkY[m]) <= 260f * 260f)
          {
            if (c.ChannelingMark != m)
            {
              c.ChannelingMark = m;
              c.ChannelingSec = 0f;
            }

            c.ChannelingSec += 1f;
            if (c.ChannelingSec >= 6f)
            {
              c.MarkDone[m] = true;
              c.ChannelingMark = -1;
              c.ChannelingSec = 0f;
              c.Progress++;
              ApplyTh1MarkEffect(c, m);
              if (!c.AlertedAggressor && c.AggressorSlot >= 0)
              {
                c.AlertedAggressor = true;
                Tell.Alarm(Player(c.AggressorSlot), "th1_warn",
                  "Brann Bronzebeard is sabotaging your positions!", true, c.MarkX[m], c.MarkY[m]);
              }

              c.BrannQuest?.UpdateStep("Marks complete: " + I2S(c.Progress) + " of 2. Reclaim the Control Point!");
            }

            break;
          }
        }
      }

      if (c.Progress >= 2 && c.TargetCpTypeId != 0)
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        if (cp?.Unit != null && cp.Owner == Player(c.ClientSlot))
        {
          EndContract(c, ContractStatus.Complete);
        }
      }
    }

    private static void ApplyTh1MarkEffect(ContractInstance c, int markIdx)
    {
      var cp = c.TargetCpTypeId != 0 ? AiApi.SafeCp(c.TargetCpTypeId) : null;
      if (markIdx == 0 && cp != null)
      {
        // Supply cache: CP loses 5 Control Levels (not below 0)
        cp.ControlLevel = cp.ControlLevel > 5f ? cp.ControlLevel - 5f : 0f;
        Tell.NoteBrann("Supply cache burned: Control Point lost 5 Control Levels.");
      }
      else if (markIdx == 1 && cp?.Defender != null)
      {
        // Signal fire: defender tower silenced for 90 s
        var def = cp.Defender;
        BlzSetUnitWeaponBooleanField(def, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
        Tell.NoteBrann("Signal fire lit: Control Point defender disabled for 90 s.");
        AdventurerUtil.After(90f, "brann th1 tower", () =>
        {
          if (AdventurerUtil.IsAlive(def))
          {
            BlzSetUnitWeaponBooleanField(def, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
          }
        });
      }
      else
      {
        // Muster horn: 8 timed militia for client
        var client = Player(c.ClientSlot);
        for (var i = 0; i < 8; i++)
        {
          var m = CreateUnit(client, AdventurerConfig.MilitiaUnitId, c.MarkX[markIdx], c.MarkY[markIdx], 270f);
          UnitApplyTimedLife(m, AdventurerConfig.TimedLifeBuffId, 180f);
        }

        Tell.NoteBrann("Muster horn blown: 8 militia rally to the client.");
      }
    }

    private static void TickTh2(ContractInstance c)
    {
      if (c.WagonsSpawned < 6 && AdventurerState.Clock >= c.NextSpawnAt)
      {
        c.WagonsSpawned++;
        c.NextSpawnAt = AdventurerState.Clock + 45f;
        var w = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.SupplyWagonId, c.TargetX - 600f, c.TargetY, 0f);
        UnitApplyTimedLife(w, AdventurerConfig.TimedLifeBuffId, 60f);
        IssuePointOrder(w, "move", c.TargetX + 900f, c.TargetY);
        c.Spawns.Add(w);
      }

      var killed = 0;
      for (var i = 0; i < c.Spawns.Count; i++)
      {
        if (!AdventurerUtil.IsAlive(c.Spawns[i]))
        {
          killed++;
        }
      }

      if (killed != c.WagonsKilled)
      {
        c.WagonsKilled = killed;
        c.BrannQuest?.UpdateStep("Destroy 3 of 6 supply wagons (" + I2S(killed) + " of 3)");
      }

      if (killed >= 3)
      {
        EndContract(c, ContractStatus.Complete);
      }
    }

    private static void OnTaxConvoyDispatched(float ax, float ay, int ambushIdx)
    {
      for (var i = 0; i < Active.Count; i++)
      {
        var c = Active[i];
        if (c.Def.Code == "EV-4")
        {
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
        if (c.Def.Code == "EV-4")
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

    private static void SpawnOp2Camp(ContractInstance c)
    {
      var nh = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      for (var i = 0; i < 4; i++)
      {
        var g = CreateUnit(nh, AdventurerConfig.InsurgentRaiderId, c.TargetX + 120f * i, c.TargetY + 140f, 270f);
        c.Spawns.Add(g);
      }

      var prisoner = CreateUnit(Player(c.ClientSlot), AdventurerConfig.MilitiaUnitId, c.TargetX + 260f, c.TargetY, 270f);
      SetUnitInvulnerable(prisoner, true);
      c.Spawns.Add(prisoner);
    }

    private static void SetupFourPoles(ContractInstance c)
    {
      for (var i = 0; i < 4; i++)
      {
        var angle = i * 1.570796f;
        c.MarkX[i] = c.TargetX + 650f * Cos(angle);
        c.MarkY[i] = c.TargetY + 650f * Sin(angle);
        c.MarkDone[i] = false;
        c.Effects.Add(AddSpecialEffect("Abilities\\Spells\\Human\\MagicSentry\\MagicSentryCaster.mdl", c.MarkX[i], c.MarkY[i]));
      }
    }

    private static void SetupTh1Marks(ContractInstance c)
    {
      for (var i = 0; i < 3; i++)
      {
        var angle = i * 2.094f;
        c.MarkX[i] = c.TargetX + 950f * Cos(angle);
        c.MarkY[i] = c.TargetY + 950f * Sin(angle);
        c.MarkDone[i] = false;
        c.Effects.Add(AddSpecialEffect("Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl", c.MarkX[i], c.MarkY[i]));
      }
    }

    private static void ResolveCoordinates(ContractInstance c)
    {
      if (c.TargetCpTypeId != 0)
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        if (cp?.Unit != null)
        {
          c.TargetX = GetUnitX(cp.Unit);
          c.TargetY = GetUnitY(cp.Unit);
          return;
        }
      }

      if (c.Def.Code == "OP-6")
      {
        var allySlot = ContractCatalogue.FindDistressedAlly(Player(c.ClientSlot));
        c.AllyTargetSlot = allySlot;
        var seat = allySlot >= 0 ? FactionSurvival.SeatCpOf(Player(allySlot)) : 0;
        var cp = seat != 0 ? AiApi.SafeCp(seat) : null;
        if (cp?.Unit != null)
        {
          c.TargetX = GetUnitX(cp.Unit);
          c.TargetY = GetUnitY(cp.Unit);
          return;
        }
      }

      c.TargetX = c.Def.AnchorX != 0f ? c.Def.AnchorX : AdventurerConfig.IronforgeX;
      c.TargetY = c.Def.AnchorY != 0f ? c.Def.AnchorY : AdventurerConfig.IronforgeY;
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
