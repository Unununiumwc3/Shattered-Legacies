using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.89.5: Human-only Hourglass Autopilot Spellbook (AZr0) with 5 granular fair-resource toggles + Toggle All.
  // Bots never receive AZr0, lose it immediately on leaver takeover, and are rejected in the spell handler.
  // Per-player [ON]/[OFF] tooltips are updated strictly inside GetLocalPlayer() == owner (UI-only, desync-safe).
  internal static class HourglassAutopilot
  {
    private static int[] ToggleAbils =
    {
      HourglassData.AutopilotUnits,
      HourglassData.AutopilotSpells,
      HourglassData.AutopilotHourglass,
      HourglassData.AutopilotHeroes,
      HourglassData.AutopilotProduction,
    };

    private static int[] ToggleBits =
    {
      AiApi.AutoUnits,
      AiApi.AutoSpells,
      AiApi.AutoHourglass,
      AiApi.AutoHeroes,
      AiApi.AutoProduction,
    };

    private static string[] Titles =
    {
      "Autopilot: Units",
      "Autopilot: Spells & Abilities",
      "Autopilot: Hourglass Abilities",
      "Autopilot: Heroes",
      "Autopilot: Unit Production",
    };

    private static string[] Hotkeys = { "Q", "W", "E", "A", "S" };

    private static string[] Descs =
    {
      "AI moves, attacks, defends, and routes your regular army units via ferries and portals.",
      "AI casts combat spells and enables autocast in sustained fights. Works even when Units autopilot is off.",
      "AI triggers Hourglass fallbacks, elite choices, votes, accords, temptations, and Loa pacts (paying your own gold).",
      "AI moves heroes, learns skills, picks up nearby items, and trains/revives heroes at altars using your own gold.",
      "AI trains army units and workers and rebuilds basic structures using your own gold, lumber, and food (no free bonuses).",
    };

    private static trigger _castTrig;

    internal static void Setup()
    {
      if (_castTrig != null)
      {
        return;
      }

      _castTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_castTrig, Player(i), EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      }

      TriggerAddAction(_castTrig, () => AiApi.Safe("hourglass autopilot click", OnSpellEffect));
      AiApi.OnAutopilotChanged(OnFlagsChanged);
      var lp = GetLocalPlayer();
      if (lp != null && IsEligibleHuman(lp))
      {
        RefreshLocalTooltips(lp, AiApi.GetAutopilotFlags(lp));
      }
    }

    // Strict bot protection: only live human faction players (excluding Brann's individual adventurer slot).
    internal static bool IsEligibleHuman(player p)
    {
      if (p == null)
      {
        return false;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24 || pid == AdventurerConfig.BrannSlot)
      {
        return false;
      }

      return GetPlayerController(p) == MAP_CONTROL_USER
             && GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING
             && !AiApi.IsRealBot(p);
    }

    internal static void SyncHourglass(player p)
    {
      if (p == null)
      {
        return;
      }

      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass == null || GetUnitTypeId(glass) == 0)
      {
        return;
      }

      var want = IsEligibleHuman(p);
      var has = GetUnitAbilityLevel(glass, HourglassData.AutopilotBook) > 0;
      if (want && !has)
      {
        UnitAddAbility(glass, HourglassData.AutopilotBook);
        RefreshLocalTooltips(p, AiApi.GetAutopilotFlags(p));
      }
      else if (!want && has)
      {
        UnitRemoveAbility(glass, HourglassData.AutopilotBook);
      }
    }

    private static void OnFlagsChanged(AiAutopilotChange change)
    {
      if (change == null || change.Player == null)
      {
        return;
      }

      if (change.Flags < 0)
      {
        // Real-bot takeover of a leaver: strip the human-only Autopilot Spellbook immediately.
        SyncHourglass(change.Player);
        return;
      }

      var owner = change.Player;
      var flags = change.Flags;
      Defer("hourglass autopilot tips", () => RefreshLocalTooltips(owner, flags));
    }

    private static void Defer(string label, System.Action run)
    {
      var t = CreateTimer();
      TimerStart(t, 0f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe(label, run);
      });
    }

    private static void OnSpellEffect()
    {
      var abil = GetSpellAbilityId();
      var caster = GetTriggerUnit();
      if (caster == null)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      if (!IsEligibleHuman(owner))
      {
        return;
      }

      if (abil == HourglassData.AutopilotToggleAll)
      {
        AiApi.Checkpoint("autopilot toggle-all P" + I2S(GetPlayerId(owner)));
        Defer("hourglass autopilot all", () => AiApi.ToggleAllAutopilot(owner));
        return;
      }

      for (var i = 0; i < ToggleAbils.Length; i++)
      {
        if (abil == ToggleAbils[i])
        {
          var bit = ToggleBits[i];
          AiApi.Checkpoint("autopilot toggle bit=" + I2S(bit) + " P" + I2S(GetPlayerId(owner)));
          Defer("hourglass autopilot flag", () => AiApi.ToggleAutopilotFlag(owner, bit));
          return;
        }
      }
    }

    private static void RefreshLocalTooltips(player owner, int flags)
    {
      if (GetLocalPlayer() != owner)
      {
        return;
      }

      var activeCount = 0;
      for (var i = 0; i < ToggleAbils.Length; i++)
      {
        var on = (flags & ToggleBits[i]) != 0;
        if (on)
        {
          activeCount++;
        }

        var tag = on ? " |cff44ff88[ON]|r" : " |cffff5555[OFF]|r";
        var status = on
          ? "|cff44ff88Status: ON|r -- click to disable."
          : "|cffff5555Status: OFF|r -- click to enable.";
        BlzSetAbilityTooltip(ToggleAbils[i], Titles[i] + " [|cffffcc00" + Hotkeys[i] + "|r]" + tag, 0);
        BlzSetAbilityExtendedTooltip(ToggleAbils[i], status + "|n|n" + Descs[i], 0);
      }

      var allOn = flags == AiApi.AutoAll;
      BlzSetAbilityTooltip(HourglassData.AutopilotToggleAll,
        "Autopilot: " + (allOn ? "Turn All OFF" : "Turn All ON") + " [|cffffcc00D|r]", 0);
      BlzSetAbilityExtendedTooltip(HourglassData.AutopilotToggleAll,
        (allOn
          ? "|cff44ff88All 5 fair autopilot systems are ON.|r Click to turn everything OFF and resume manual control."
          : "|cffffcc00" + I2S(activeCount) + "/5 autopilot systems active.|r Click to turn all 5 fair autopilot systems ON.")
        + "|n|nFair mode: always spends your own gold, lumber, and food (no bot bonuses).", 0);

      var bookTag = activeCount > 0 ? " |cff44ff88(" + I2S(activeCount) + "/5 ON)|r" : " |cffaaaaaa(OFF)|r";
      BlzSetAbilityTooltip(HourglassData.AutopilotBook, "Autopilot Controls [|cffffcc00R|r]" + bookTag, 0);
    }
  }
}
