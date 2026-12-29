using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: the clients' side: the Hourglass button AZja (3,1) for people, postings of the bots. Brann's side:
  // ContractBoard.cs (0.89.2, instead of the Field Journal window).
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
      for (var i = 0; i < 24; i++)
      {
        SyncHourglassFor(Player(i)); // nobody answers any more: the button goes away
        HuntDirector.SyncHunterHourglass(Player(i));
      }
    }

    internal static void SyncHourglassFor(player p)
    {
      if (p == null)
      {
        return;
      }

      var pid = GetPlayerId(p);
      var glass = Hourglass.Get(pid);
      if (glass == null)
      {
        return;
      }

      var canPost = AdventurerState.Active && AdventurerState.IsHuman && Diplomacy.MayHire(p);
      var has = GetUnitAbilityLevel(glass, AdventurerConfig.HourglassCommissionId) > 0;
      if (canPost && !has) // (and it goes away again when he swears himself to the other side)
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
          // Give syncs the button itself; the glass is given once (0.89.0 did this once at second 62, so whoever arrived
          // later or changed sides never saw the button)
          if (Hourglass.Get(i) == null)
          {
            Hourglass.Give(p);
          }
        }

        SyncHourglassFor(p);
        HuntDirector.SyncHunterHourglass(p);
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

      var eligible = ContractCatalogue.OfferFor(client);
      if (eligible.Count == 0)
      {
        Tell.Note(client, "No contracts are currently available for your faction.");
        return;
      }

      var gold = GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD);
      var labels = new List<string>();
      for (var i = 0; i < eligible.Count; i++)
      {
        var d = eligible[i];
        var fee = AidLedger.AdjustedFee(client, ContractSize.Fee(d.Size), out var blocksLarge);
        var label = d.Title + ", " + I2S(fee) + "g: " + LeagueDesk.ClientRewardNote(d);
        if (blocksLarge && d.Size == ContractSize.Large)
        {
          label += " [blocked by Aid Ledger]";
        }
        else if (gold < fee)
        {
          label += " [needs " + I2S(fee) + "g, you have " + I2S(gold) + "]";
        }

        labels.Add(label);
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
      var canOpenDoors = Locks.CanUseSweetener(pid, "open_doors");
      if (!canOpenDoors)
      {
        // A10: skip empty 1-option dialog and always show exact failure reason if Post returns null
        var posted = ContractEngine.Post(client, def.Code, "none", false, out var why);
        if (posted == null && !string.IsNullOrEmpty(why))
        {
          Cue.Play(Cue.Error, client);
          Tell.Note(client, why);
        }

        return;
      }

      var labels = new List<string>
      {
        "No Sweetener",
        "Open Doors (free routes on your land for 8 turns)"
      };

      MenuDialog.Show(client, "Choose Sweetener for " + def.Title, labels, idx =>
      {
        var sw = idx == 1 ? "open_doors" : "none";
        var posted = ContractEngine.Post(client, def.Code, sw, false, out var why);
        if (posted == null && !string.IsNullOrEmpty(why))
        {
          Cue.Play(Cue.Error, client);
          Tell.Note(client, why);
        }
      });
    }

    private static bool _starterPosted;

    // D13 / Correction H: one League-funded starter contract in turn 1 (0 gold taken from client),
    // then regular bot postings from turn 3 onward.
    private static void TickBotClients()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var turn = GameTimeManager.Turn;
      if (!_starterPosted && turn >= 1)
      {
        PostStarterContract();
      }

      if (turn < 3 || turn == _lastBotCheckTurn)
      {
        return;
      }

      _lastBotCheckTurn = turn;
      if (!BotRound(turn, true))
      {
        BotRound(turn, false);
      }
    }

    internal static bool PostStarterContract()
    {
      if (_starterPosted || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return false;
      }

      player client = null;
      var isIronforge = false;
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (Diplomacy.IsIronforgeAlive(p) && Diplomacy.MayHire(p))
        {
          client = p;
          isIronforge = true;
          break;
        }
      }

      if (client == null)
      {
        // Nearest eligible good faction if Ironforge is unavailable
        var bestDist = 1e14f;
        for (var i = 0; i < 24; i++)
        {
          var p = Player(i);
          if (!Diplomacy.MayHire(p))
          {
            continue;
          }

          var hasHome = ContractSites.HomeOf(p, out var hx, out var hy);
          var d = hasHome ? AdventurerUtil.DistSq(AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY, hx, hy) : 1e12f;
          if (d < bestDist)
          {
            bestDist = d;
            client = p;
          }
        }
      }

      if (client == null)
      {
        return false;
      }

      var code = isIronforge && AiApi.IsBot(client) ? "DW-6" : "OP-1";
      var inst = ContractEngine.Post(client, code, "none", false, out _, true);
      if (inst == null && code != "OP-1")
      {
        inst = ContractEngine.Post(client, "OP-1", "none", false, out _, true);
      }

      if (inst != null)
      {
        _starterPosted = true;
        return true;
      }

      return false;
    }

    private static int _nextBot;

    private static bool BotRound(int turn, bool onlyHelp)
    {
      for (var k = 0; k < 24; k++)
      {
        var i = (_nextBot + k) % 24;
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
        if (pick == null || (onlyHelp && pick.Kind != ContractKind.Regional))
        {
          continue;
        }

        var fee = AidLedger.AdjustedFee(p, ContractSize.Fee(pick.Size), out _);
        if (GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) < fee * 3)
        {
          continue;
        }

        var sw = Locks.CanUseSweetener(i, "open_doors") ? "open_doors" : "none";
        if (ContractEngine.Post(p, pick.Code, sw, false) == null)
        {
          continue;
        }

        if (isIf)
        {
          _lastIronforgeBoardTurn = turn;
        }

        _nextBot = i + 1;
        return true;
      }

      return false;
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
        if (eligible[i].Kind == ContractKind.Regional || eligible[i].Kind == ContractKind.Insurgency
            || (eligible[i].Kind == ContractKind.Event && eligible[i].Code != "EV-8")) // its window is short
        {
          return eligible[i];
        }
      }

      return eligible[GetRandomInt(0, eligible.Count - 1)];
    }
  }
}
