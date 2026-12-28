using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dragonmaw;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt
{
  // 0.89.0: Single Hunt director gated behind Features.BrannHunt.
  // Dispatches at most ONE hunt effect per death with 4-turn protection (G28).
  // Also handles Hourglass button (3,1) AZji "Rumours of the Dwarf" (30g, 3t cd) for hunter factions.
  internal static class HuntDirector
  {
    internal const int HunterNone = 0;
    internal const int HunterScourge = 1;
    internal const int HunterLegion = 2;
    internal const int HunterFelHorde = 3;
    internal const int HunterOldGods = 4;
    internal const int HunterIllidan = 5;

    internal const int ProtectionTurns = 4;
    internal const int RumoursGold = 30;
    internal const int RumoursCooldownTurns = 3;

    private static int _lastHunterDamagerSlot = -1;
    private static float _lastHunterDamageClock = -99f;
    private static int[] _rumoursReadyTurn = new int[24];
    private static trigger _rumoursTrig;

    internal static void Setup()
    {
      if (!Features.BrannHunt)
      {
        return;
      }

      OldGodsWhisper.Setup();
      IllidanThief.Setup();

      if (_rumoursTrig == null)
      {
        AdventurerConfig.EnsureIds();
        _rumoursTrig = CreateTrigger();
        for (var i = 0; i < 24; i++)
        {
          TriggerRegisterPlayerUnitEvent(_rumoursTrig, Player(i), EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        }

        TriggerAddAction(_rumoursTrig, () => AiApi.Safe("brann rumours", OnRumoursCast));
      }
    }

    internal static void Stop()
    {
      OldGodsWhisper.Stop();
      IllidanThief.Stop();
      LegionImpostor.Stop();
      ScourgeRaising.Stop();
    }

    internal static void NoteHeroDamagedBy(unit attacker)
    {
      if (!Features.BrannHunt || attacker == null)
      {
        return;
      }

      var owner = GetOwningPlayer(attacker);
      if (Diplomacy.Hunts(owner))
      {
        _lastHunterDamagerSlot = GetPlayerId(owner);
        _lastHunterDamageClock = AdventurerState.Clock;
      }
    }

    internal static int ClassifyFaction(string factionName)
    {
      if (string.IsNullOrEmpty(factionName))
      {
        return HunterNone;
      }

      if (factionName == "Scourge") return HunterScourge;
      if (factionName == "Legion" || factionName == SatyrConfig.Name) return HunterLegion;
      if (factionName == "Fel Horde") return HunterFelHorde;
      if (factionName == "Illidan" || factionName == "Sunfury") return HunterIllidan;
      if (factionName == "Ahn'qiraj" || factionName == "Black Empire"
          || factionName == TwilightHammerFaction.FactionName
          || factionName == DragonmawFaction.FactionName
          || factionName == NazjatarFaction.FactionName)
      {
        return HunterOldGods;
      }

      return HunterNone;
    }

    // Returns true if Scourge Butcher holds Brann's body instead of normal revival
    internal static bool OnBrannKilled(unit hero, unit killer)
    {
      if (!Features.BrannHunt || !AdventurerState.IsHuman || hero == null)
      {
        return false;
      }

      var turn = GameTimeManager.Turn;
      if (turn < AdventurerState.ProtectedUntilTurn)
      {
        return false; // G28: 4-turn protection after any death
      }

      player hunter = null;
      if (killer != null && GetUnitTypeId(killer) != 0)
      {
        var kp = GetOwningPlayer(killer);
        if (Diplomacy.Hunts(kp))
        {
          hunter = kp;
        }
      }

      if (hunter == null && _lastHunterDamagerSlot >= 0 && AdventurerState.Clock - _lastHunterDamageClock <= 10f)
      {
        var fallback = Player(_lastHunterDamagerSlot);
        if (Diplomacy.Hunts(fallback))
        {
          hunter = fallback;
        }
      }

      if (hunter == null)
      {
        return false;
      }

      var facName = hunter.GetPlayerData().Faction?.Name ?? "";
      var kind = ClassifyFaction(facName);
      if (kind == HunterNone)
      {
        return false;
      }

      AdventurerState.ProtectedUntilTurn = turn + ProtectionTurns;
      AiApi.LogPin("hunt triggered: kind=" + I2S(kind) + " hunter=" + facName + " turn=" + I2S(turn));

      if (kind == HunterFelHorde)
      {
        FelHordeDrain.OnKill(hero, hunter);
      }
      else if (kind == HunterOldGods)
      {
        OldGodsWhisper.OnKill(hunter);
      }
      else if (kind == HunterIllidan)
      {
        IllidanThief.OnKill(hero, hunter);
      }
      else if (kind == HunterLegion)
      {
        LegionImpostor.OnKill(hero, hunter);
      }
      else if (kind == HunterScourge)
      {
        return ScourgeRaising.OnKill(hero, hunter);
      }

      return false;
    }

    internal static void SyncHunterHourglass(player p)
    {
      if (!Features.BrannHunt || !AdventurerState.Active || !AdventurerState.IsHuman || p == null)
      {
        return;
      }

      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass == null)
      {
        return;
      }

      var isHunter = Diplomacy.Hunts(p);
      var has = GetUnitAbilityLevel(glass, AdventurerConfig.HourglassRumoursId) > 0;
      if (isHunter && !has)
      {
        UnitAddAbility(glass, AdventurerConfig.HourglassRumoursId);
      }
      else if (!isHunter && has)
      {
        UnitRemoveAbility(glass, AdventurerConfig.HourglassRumoursId);
      }
    }

    private static void OnRumoursCast()
    {
      if (GetSpellAbilityId() != AdventurerConfig.HourglassRumoursId)
      {
        return;
      }

      var caster = GetTriggerUnit();
      if (caster == null)
      {
        return;
      }

      var p = GetOwningPlayer(caster);
      var pid = GetPlayerId(p);
      var turn = GameTimeManager.Turn;
      if (turn < _rumoursReadyTurn[pid])
      {
        Tell.Note(p, "Rumours available again on turn " + I2S(_rumoursReadyTurn[pid]) + ".");
        return;
      }

      var gold = GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < RumoursGold)
      {
        Tell.Note(p, "Rumours cost " + I2S(RumoursGold) + " gold.");
        return;
      }

      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, gold - RumoursGold);
      _rumoursReadyTurn[pid] = turn + RumoursCooldownTurns;
      var region = EstimateBrannRegion();
      Tell.Note(p, "Rumours: Brann Bronzebeard was last seen in " + region + ".");
    }

    private static string EstimateBrannRegion()
    {
      var h = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(h))
      {
        return AdventurerState.LastWorkshopName;
      }

      var x = GetUnitX(h);
      var y = GetUnitY(h);
      if (y > 12000f) return "Northrend";
      if (x < -5000f && y > 0f) return "North Kalimdor";
      if (x < -5000f) return "South Kalimdor";
      if (y < -20000f && x < 4000f) return "Outland";
      return y > 0f ? "North Alliance" : "South Alliance";
    }
  }
}
