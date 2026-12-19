using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Ahnqiraj.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.LegendBased;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N24): Halls of Ulduar race between Ironforge and Ahn'Qiraj (QuestFiendThousandFaces).
  /// Whoever completes first fails the other. Ironforge reward: Rune-Forged Wards (R03O lvl 3 + A0I8 lvl 3 = -15%
  /// magic damage on all living and newly trained Ironforge combat units).
  /// </summary>
  internal static class UlduarRaceEvent
  {
    private static bool _ironforgeWon;
    private static player _ironforgePlayer;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("ulduar race setup", Init);
      });
    }

    private static void Init()
    {
      if (!FactionManager.TryGetFactionByName("Ironforge", out var ironforge))
      {
        return;
      }

      var ulduar = ironforge.AddQuest(new QuestHallsOfUlduar());

      if (FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq))
      {
        var fiend = aq.GetAllQuests().Find(q => q is QuestFiendThousandFaces);
        if (fiend != null)
        {
          ironforge.QuestProgressChanged += args =>
          {
            if (args.Quest == ulduar && ulduar.Progress == QuestProgress.Complete && fiend.Progress == QuestProgress.Incomplete)
            {
              fiend.Progress = QuestProgress.Failed;
            }
          };

          aq.QuestProgressChanged += args =>
          {
            if (args.Quest == fiend && fiend.Progress == QuestProgress.Complete && ulduar.Progress == QuestProgress.Incomplete)
            {
              ulduar.Progress = QuestProgress.Failed;
            }
          };
        }
      }
    }

    internal static void GrantTitanWards(Faction ironforge)
    {
      var p = ironforge?.Player;
      if (p == null || _ironforgeWon)
      {
        return;
      }

      _ironforgeWon = true;
      _ironforgePlayer = p;
      SetPlayerTechResearched(p, UPGRADE_R03O_BLOOD_RUNES_FEL_HORDE, 3);

      // Apply A0I8 level 3 (-15% magic damage) to all living Ironforge combat units
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        ApplyWard(u);
      }

      DestroyGroup(g);

      // And to every newly trained / revived Ironforge unit
      var trig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(trig, p, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerRegisterPlayerUnitEvent(trig, p, EVENT_PLAYER_HERO_REVIVE_FINISH, null);
      TriggerAddAction(trig, () =>
      {
        var nu = GetTrainedUnit();
        if (nu == null) nu = GetRevivingUnit();
        if (nu != null && GetOwningPlayer(nu) == _ironforgePlayer)
        {
          ApplyWard(nu);
        }
      });

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cffffcc00Ironforge claims the Halls of Ulduar!|r Titan-forged wards shield all dwarven forces (-15% magic damage).");
      }

      AiApi.LogPin("Halls of Ulduar: Ironforge claimed Titan wards (R03O/A0I8 lvl 3)");
    }

    private static void ApplyWard(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0 || IsUnitType(u, UNIT_TYPE_STRUCTURE)
          || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      if (GetUnitAbilityLevel(u, ABILITY_A0I8_BLOOD_RUNE_FEL_HORDE) == 0)
      {
        UnitAddAbility(u, ABILITY_A0I8_BLOOD_RUNE_FEL_HORDE);
        UnitMakeAbilityPermanent(u, true, ABILITY_A0I8_BLOOD_RUNE_FEL_HORDE);
      }

      SetUnitAbilityLevel(u, ABILITY_A0I8_BLOOD_RUNE_FEL_HORDE, 3);
    }
  }

  internal sealed class QuestHallsOfUlduar : QuestData
  {
    internal QuestHallsOfUlduar() : base("The Halls of Ulduar",
      "Deep within the Storm Peaks lie the Titan vaults of Ulduar, coveted by the Old Gods of Ahn'Qiraj. Slay "
      + "Yogg-Saron and fortify the Storm Peaks to Control Level 20 before Ahn'Qiraj claims the Titan forge.",
      @"ReplaceableTextures\CommandButtons\BTNHeroMountainKing.blp")
    {
      Global = true;
      AddObjective(new ObjectiveControlLevel(UNIT_N02S_STORM_PEAKS, 20));
      AddObjective(new ObjectiveLegendDead(AllLegends.Neutral.YoggSaron));
    }

    protected override string RewardDescription =>
      "All Ironforge units and heroes gain Titan-Forged Wards (-15% spell and magic damage). Fails Ahn'Qiraj's Fiend of a Thousand Faces";

    protected override void OnComplete(Faction completingFaction)
    {
      UlduarRaceEvent.GrantTitanWards(completingFaction);
    }
  }
}
