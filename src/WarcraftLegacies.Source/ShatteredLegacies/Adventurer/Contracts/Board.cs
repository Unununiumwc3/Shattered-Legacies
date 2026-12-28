using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Contract Board UI (Hourglass button AZja at (3,1) for clients, Field Journal AZjb for Brann)
  // and BotClients auto-posting.
  internal static class Board
  {
    private static trigger _hourglassTrig;
    private static AiRepeat _botClientTask;
    private static int _lastBotCheckTurn = -1;
    private static int _lastIronforgeBoardTurn = -8;

    internal static void Setup()
    {
      if (_hourglassTrig != null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      _hourglassTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_hourglassTrig, Player(i), EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      }

      TriggerAddAction(_hourglassTrig, () => AiApi.Safe("brann board cast", OnAbilityCast));
      _botClientTask = AiApi.Every("brann bot clients", 15f, TickBotClients);
    }

    internal static void Stop()
    {
      _botClientTask?.Stop();
      _botClientTask = null;
    }

    internal static void SyncHourglassFor(player p)
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman || p == null)
      {
        return;
      }

      var pid = GetPlayerId(p);
      var glass = Hourglass.Get(pid);
      if (glass == null)
      {
        return;
      }

      var canPost = Diplomacy.MayHire(p);
      var has = GetUnitAbilityLevel(glass, AdventurerConfig.HourglassCommissionId) > 0;
      if (canPost && !has)
      {
        UnitAddAbility(glass, AdventurerConfig.HourglassCommissionId);
      }
      else if (!canPost && has)
      {
        UnitRemoveAbility(glass, AdventurerConfig.HourglassCommissionId);
      }
    }

    // Ensure every good faction has an Hourglass so it can post contracts (B 4.2)
    internal static void EnsureGoodHourglasses()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (Diplomacy.MayHire(p))
        {
          Hourglass.Give(p);
          SyncHourglassFor(p);
        }
      }
    }

    private static void OnAbilityCast()
    {
      var abil = GetSpellAbilityId();
      if (abil == AdventurerConfig.HourglassCommissionId)
      {
        var caster = GetTriggerUnit();
        if (caster != null)
        {
          OpenClientMenu(GetOwningPlayer(caster));
        }
      }
      else if (abil == AdventurerConfig.FieldJournalId)
      {
        var caster = GetTriggerUnit();
        if (caster == AdventurerState.Hero)
        {
          OpenBrannJournal();
        }
      }
    }

    internal static void OpenClientMenu(player client)
    {
      if (client == null || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var pid = GetPlayerId(client);
      if (!Diplomacy.MayHire(client))
      {
        Tell.Note(client, "The Explorers' League cannot accept commissions from your faction.");
        return;
      }

      if (ContractEngine.HasOpenPosting(pid))
      {
        Tell.Note(client, "You already have an open contract posting waiting for Brann.");
        return;
      }

      var turn = GameTimeManager.Turn;
      if (Locks.IsClientOnCooldown(pid, turn))
      {
        Tell.Note(client, "Client cooldown active until turn " + I2S(Locks.ClientUntilTurn[pid]) + ".");
        return;
      }

      var eligible = ContractCatalogue.EligibleFor(client, false);
      if (eligible.Count == 0)
      {
        Tell.Note(client, "No contracts are currently available for your faction.");
        return;
      }

      var labels = new List<string>();
      for (var i = 0; i < eligible.Count; i++)
      {
        var d = eligible[i];
        var fee = AidLedger.AdjustedFee(client, ContractSize.Fee(d.Size), out _);
        labels.Add(d.Code + " " + d.Title + " (" + I2S(fee) + "g)");
      }

      MenuDialog.Show(client, "Commission Explorers' League (Fee held in escrow)", labels, idx =>
      {
        if (idx >= 0 && idx < eligible.Count)
        {
          OpenSweetenerMenu(client, eligible[idx]);
        }
      });
    }

    private static void OpenSweetenerMenu(player client, ContractDef def)
    {
      var pid = GetPlayerId(client);
      var labels = new List<string> { "No Sweetener" };
      var canOpenDoors = Locks.CanUseSweetener(pid, "open_doors");
      if (canOpenDoors)
      {
        labels.Add("Open Doors (free routes on your land for 8 turns)");
      }

      MenuDialog.Show(client, "Choose Sweetener for " + def.Title, labels, idx =>
      {
        var sw = idx == 1 && canOpenDoors ? "open_doors" : "none";
        ContractEngine.Post(client, def.Code, sw, false);
      });
    }

    internal static void OpenBrannJournal()
    {
      var owner = AdventurerState.Owner;
      if (owner == null || !AdventurerState.IsHuman)
      {
        return;
      }

      var labels = new List<string>();
      var actions = new List<int>(); // >= 1000 accept id, <= -1000 abandon -id, 1 gadgets

      for (var i = 0; i < ContractEngine.Posted.Count && labels.Count < 4; i++)
      {
        var p = ContractEngine.Posted[i];
        var fac = Player(p.ClientSlot).GetPlayerData().Faction?.Name ?? ("P" + I2S(p.ClientSlot + 1));
        var tag = string.IsNullOrEmpty(p.Def.Tags) ? "" : " " + p.Def.Tags;
        labels.Add("Accept #" + I2S(p.Id) + ": " + p.Def.Code + " (" + fac + ", " + I2S(p.BaseFee) + "g)" + tag);
        actions.Add(1000 + p.Id);
      }

      for (var i = 0; i < ContractEngine.Active.Count; i++)
      {
        var a = ContractEngine.Active[i];
        labels.Add("Abandon #" + I2S(a.Id) + ": " + a.Def.Title + " (-2 Favor)");
        actions.Add(-1000 - a.Id);
      }

      labels.Add("Use Equipped Gadget / Trinket");
      actions.Add(1);
      if (Rules.Features.BrannEndGame)
      {
        labels.Add("Keeper's Map (Obelisks: " + I2S(ObelisksAndKey.ObelisksRead) + "/6" + (ObelisksAndKey.HasKey ? ", KEY" : "") + ")");
        actions.Add(2);
        if (TitanVoltron.Wreck != null)
        {
          labels.Add("Rebuild V0-L7R-0N (200g, 2 Favor)");
          actions.Add(3);
        }
      }

      MenuDialog.Show(owner, "Brann's Field Journal (Active: " + I2S(ContractEngine.Active.Count) + "/2)", labels, idx =>
      {
        if (idx < 0 || idx >= actions.Count)
        {
          return;
        }

        var act = actions[idx];
        if (act == 1)
        {
          Gadgets.OpenGadgetMenu();
        }
        else if (act == 2)
        {
          ObelisksAndKey.OpenMapBook();
        }
        else if (act == 3)
        {
          TitanVoltron.TryRebuildWreck();
        }
        else if (act >= 1000)
        {
          ContractEngine.Accept(act - 1000);
        }
        else if (act <= -1000)
        {
          ContractEngine.Abandon(-act - 1000);
        }
      });
    }

    // Good bot factions automatically post eligible contracts when gold >= 3x fee (B 5, 5.2, 5.3)
    private static void TickBotClients()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var turn = GameTimeManager.Turn;
      if (turn < 3 || turn == _lastBotCheckTurn)
      {
        return;
      }

      _lastBotCheckTurn = turn;
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!AiApi.IsBot(p) || !Diplomacy.MayHire(p))
        {
          continue;
        }

        if (ContractEngine.HasOpenPosting(i) || Locks.IsClientOnCooldown(i, turn))
        {
          continue;
        }

        var eligible = ContractCatalogue.EligibleFor(p, false);
        if (eligible.Count == 0)
        {
          continue;
        }

        var isIf = Diplomacy.IsIronforgeAlive(p);
        if (isIf && turn - _lastIronforgeBoardTurn < 8)
        {
          continue;
        }

        var pick = PickBotContract(p, eligible);
        if (pick == null)
        {
          continue;
        }

        var fee = AidLedger.AdjustedFee(p, ContractSize.Fee(pick.Size), out _);
        if (GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) < fee * 3)
        {
          continue;
        }

        var sw = Locks.CanUseSweetener(i, "open_doors") ? "open_doors" : "none";
        if (ContractEngine.Post(p, pick.Code, sw, false) != null && isIf)
        {
          _lastIronforgeBoardTurn = turn;
        }
      }
    }

    private static ContractDef PickBotContract(player p, List<ContractDef> eligible)
    {
      // Stormwind prioritizes EV-4 if the last window lost mules or was close (B 5.3)
      var fac = p.GetPlayerData().Faction?.Name ?? "";
      if (fac == "Stormwind" && GreatAllianceTaxation.IsActiveAndStanding
          && (GreatAllianceTaxation.LastWindowLost >= 2 || GreatAllianceTaxation.LastWindowArrived < 6))
      {
        for (var i = 0; i < eligible.Count; i++)
        {
          if (eligible[i].Code == "EV-4")
          {
            return eligible[i];
          }
        }
      }

      // Prefer Regional > Insurgency > Dwarven > OpenWork
      for (var i = 0; i < eligible.Count; i++)
      {
        if (eligible[i].Kind == ContractKind.Regional || eligible[i].Kind == ContractKind.Insurgency)
        {
          return eligible[i];
        }
      }

      return eligible[GetRandomInt(0, eligible.Count - 1)];
    }
  }
}
