using MacroTools.Cinematics;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.0: Wailing Caverns void dungeon (entered from Durotar cave nZu2) + Mutanus boss + Naralex + Orcish Horde quest
  // "Nightmare in the Caverns" (secure all 3 Wailing Caverns CPs and slay Mutanus the Devourer).
  internal static class WailingCavernsEvent
  {
    private const float MutanusX = -20352f;
    private const float MutanusY = 18176f;
    private const float NaralexX = -19776f;
    private const float NaralexY = 18176f;

    internal static unit Mutanus;
    private static unit _naralex;
    private static bool _mutanusSlain;
    private static bool _attached;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("wailing caverns setup", Init);
      });
    }

    private static void Init()
    {
      if (_attached)
      {
        return;
      }

      _attached = true;
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);

      Mutanus = CreateUnit(hostile, Objects0880.Mutanus, MutanusX, MutanusY, 180f);
      CinematicMode.AddPausedUnit(Mutanus);

      _naralex = CreateUnit(passive, Objects0880.Naralex, NaralexX, NaralexY, 180f);
      SetUnitInvulnerable(_naralex, true);
      CinematicMode.AddPausedUnit(_naralex);

      var deathTrig = CreateTrigger();
      TriggerRegisterUnitEvent(deathTrig, Mutanus, EVENT_UNIT_DEATH);
      TriggerAddAction(deathTrig, () => AiApi.Safe("mutanus death", OnMutanusDeath));

      if (FactionManager.TryGetFactionByName("Orcish Horde", out var orcs))
      {
        orcs.AddQuest(new QuestWailingCaverns());
      }
    }

    private static void OnMutanusDeath()
    {
      if (_mutanusSlain)
      {
        return;
      }

      _mutanusSlain = true;
      var mx = Mutanus != null ? GetUnitX(Mutanus) : MutanusX;
      var my = Mutanus != null ? GetUnitY(Mutanus) : MutanusY;
      CreateItem(Objects0880.FangOfTheDreamer, mx, my);

      if (_naralex != null && GetUnitTypeId(_naralex) != 0)
      {
        DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\NightElf\Tranquility\TranquilityTarget.mdl", _naralex, "origin"));
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cff66ff99Mutanus the Devourer is slain!|r Naralex stirs from the Emerald Nightmare as the |cffffcc00Fang of the Dreamer|r falls to the cavern floor.");
      }

      AiApi.LogPin("Wailing Caverns: Mutanus slain, Fang of the Dreamer dropped");
    }

    private sealed class ObjectiveMutanusDead : Objective
    {
      internal ObjectiveMutanusDead()
      {
        SetDescription("Slay Mutanus the Devourer inside Naralex's Sanctum");
        AiApi.Every("wailing caverns mutanus", 2f, () =>
        {
          if (!ProgressLocked && Progress != QuestProgress.Complete && _mutanusSlain)
          {
            Progress = QuestProgress.Complete;
          }
        });
      }
    }

    private sealed class QuestWailingCaverns : QuestData
    {
      internal QuestWailingCaverns() : base("Nightmare in the Caverns",
        "Beneath the Barrens, the Druids of the Fang have fallen to a twisted Emerald Nightmare. Enter the Wailing "
        + "Caverns through the Durotar cave, secure its chambers, and slay Mutanus the Devourer to awaken Naralex.",
        @"ReplaceableTextures\CommandButtons\BTNAmuletOftheWild.blp")
      {
        AddObjective(new ObjectiveControlPoint(DungeonObjects.CavernOfMists));
        AddObjective(new ObjectiveControlPoint(DungeonObjects.CragOfTheEverliving));
        AddObjective(new ObjectiveControlPoint(DungeonObjects.NaralexsSanctum));
        AddObjective(new ObjectiveMutanusDead());
      }

      public override string RewardFlavour =>
        "With Mutanus destroyed, Naralex awakens and blesses the Barrens oases, sharing ancient restorative wisdom with the Horde's shamans.";

      protected override string RewardDescription =>
        "Awaken Naralex, gain 400 gold, grant 2000 XP to Thrall, and advance Shaman training by 1 level";

      protected override void OnComplete(Faction completingFaction)
      {
        var p = completingFaction.Player;
        if (p == null)
        {
          return;
        }

        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 400);
        var thrall = AllLegends.Orc.Thrall.Unit;
        if (thrall != null && GetOwningPlayer(thrall) == p && GetUnitState(thrall, UNIT_STATE_LIFE) > 0.405f)
        {
          AddHeroXP(thrall, 2000, true);
        }

        var shamanLv = GetPlayerTechCount(p, UPGRADE_ROST_SHAMAN_ADEPT_TRAINING_ORCISH_HORDE, true);
        if (shamanLv < 2)
        {
          SetPlayerTechResearched(p, UPGRADE_ROST_SHAMAN_ADEPT_TRAINING_ORCISH_HORDE, shamanLv + 1);
        }

        AiApi.LogPin("Orcish Horde completed Nightmare in the Caverns (Wailing Caverns)");
      }
    }
  }
}
