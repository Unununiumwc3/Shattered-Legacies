using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Shared.ShatteredLegacies;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade
{
  // 0.84.0 (N71): Early Ebon Blade for the Scourge. Completing "The Lich King's Knights" raises Acherus (uZe0) and
  // awakens Thassarian (UZe1) under Scourge control. When Scourge later falls into the Knights of the Ebon Blade,
  // EbonBladeFallback carries the existing Acherus and Thassarian straight across (keeping XP & items, no duplicates).
  internal static class ScourgeEbonBladeQuest
  {
    private const float ThassarianX = -1629f;
    private const float ThassarianY = 18419f;
    private static bool _attached;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("scourge ebon blade setup", Init);
      });
    }

    private static void Init()
    {
      if (_attached)
      {
        return;
      }

      if (FactionManager.TryGetFactionByName("Scourge", out var scourge))
      {
        _attached = true;
        scourge.AddQuest(new QuestLichKingsKnights());
      }
    }

    internal static void GrantEarlyEbonBlade(Faction scourge)
    {
      var p = scourge?.Player;
      if (p == null)
      {
        return;
      }

      scourge.ModObjectLimit(SlObjects.UNIT_UZE0_ACHERUS_EBON_BLADE, 1);
      scourge.ModObjectLimit(SlObjects.UNIT_UZE1_THASSARIAN_EBON_BLADE, 1);

      var hold = CreateUnit(p, EbonBladeFallback.Acherus, EbonBladeFallback.AcherusX, EbonBladeFallback.AcherusY, 270f);
      SetUnitInvulnerable(hold, true);

      var thass = CreateUnit(p, SlObjects.UNIT_UZE1_THASSARIAN_EBON_BLADE, ThassarianX, ThassarianY, 270f);
      SetHeroLevel(thass, 4, false);
      SetUnitVertexColor(thass, 145, 220, 255, 130);

      var rev = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(rev, p, EVENT_PLAYER_HERO_REVIVE_FINISH, null);
      TriggerAddAction(rev, () =>
      {
        var u = GetTriggerUnit();
        if (GetUnitTypeId(u) == SlObjects.UNIT_UZE1_THASSARIAN_EBON_BLADE)
        {
          SetUnitVertexColor(u, 145, 220, 255, 130);
        }
      });

      RosterSwap.Announce(
        "|cff66ccffAcherus: The Ebon Hold rises above Icecrown!|r Thassarian leads the Lich King's death knights into battle.");
      AiApi.LogPin("Scourge completed The Lich King's Knights -> early Acherus + Thassarian");
    }

    private sealed class QuestLichKingsKnights : QuestData
    {
      internal QuestLichKingsKnights() : base("The Lich King's Knights",
        "Raise the necropolis of Acherus above Icecrown and muster the first death knights of the Ebon Blade to serve the Scourge.",
        @"ReplaceableTextures\CommandButtons\BTNBlackCitadel.blp")
      {
        AddObjective(new ObjectiveControlPoint(UNIT_N04R_ICECROWN_CITADEL));
        AddObjective(new ObjectiveUpgrade(UNIT_UNP1_HALLS_OF_THE_DEAD_SCOURGE_T2, UNIT_UNPL_NECROPOLIS_SCOURGE_T1));
      }

      protected override string RewardDescription =>
        "Raise Acherus: The Ebon Hold beside Icecrown Citadel and awaken Thassarian (both carry over if the Scourge later becomes the Knights of the Ebon Blade)";

      protected override void OnComplete(Faction completingFaction) => ScourgeEbonBladeQuest.GrantEarlyEbonBlade(completingFaction);
    }
  }
}
