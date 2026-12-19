using System.Collections.Generic;
using MacroTools.Cinematics;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.OrcishHorde;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.0 / 0.88.1: Wailing Caverns void dungeon (entered from Durotar cave nZu2).
  // Starts sealed until Orcish Horde completes the small quest "The Deviate Blight" (secure Northern Barrens n01T +
  // clear the Druids of the Fang vanguard outside the Durotar cave), with an automatic safety valve at Turn 15 or if
  // Orcs fall. Inside: 3 spread-out CPs, Mutanus boss (drops Fang of the Dreamer), Naralex, and "Nightmare in the Caverns".
  internal static class WailingCavernsEvent
  {
    private const float MutanusX = -20480f;
    private const float MutanusY = 18560f;
    private const float NaralexX = -19840f;
    private const float NaralexY = 18560f;
    private const float CaveApproachX = -9536f;
    private const float CaveApproachY = -3200f;
    private const int SafetyOpenTurn = 15;

    internal static unit Mutanus;
    private static unit _naralex;
    private static readonly List<unit> _vanguard = new();
    private static bool _mutanusSlain;
    private static bool _caveOpened;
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

      // Small Druids of the Fang vanguard guarding the sealed Durotar cave mouth
      _vanguard.Clear();
      int[] guardTypes = { Objects0881.DruidOfTheFang, Objects0881.DruidOfTheFang, Objects0881.DeviateViper, Objects0881.DeviateViper };
      float[] gx = { -9440f, -9600f, -9420f, -9580f };
      float[] gy = { -3120f, -3290f, -3300f, -3140f };
      for (var i = 0; i < guardTypes.Length; i++)
      {
        var g = CreateUnit(hostile, guardTypes[i], gx[i], gy[i], 285f);
        CinematicMode.AddPausedUnit(g);
        _vanguard.Add(g);
      }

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
        orcs.AddQuest(new QuestOpenWailingCaverns());
        orcs.AddQuest(new QuestWailingCaverns());
      }

      // Safety valve: open automatically at Turn 15 or if Orcish Horde falls before opening the caverns
      GameTimeManager.RegisterOnTurn(SafetyOpenTurn, () => AiApi.Safe("wailing caverns safety turn", () =>
      {
        if (!_caveOpened)
        {
          OpenCave("|cff66ff99The Wailing Caverns unseal!|r The Deviate blight splits the stone beneath Durotar, opening the subterranean caverns to all armies.");
        }
      }), diagnosticName: "WailingCavernsEvent:SafetyTurn");

      AiRepeat watch = null;
      watch = AiApi.Every("wailing caverns safety", 10f, () =>
      {
        if (_caveOpened)
        {
          watch?.Stop();
          return;
        }

        if (!FactionManager.TryGetFactionByType<OrcishHordeFaction>(out var orcFac) || orcFac.Player == null)
        {
          OpenCave("|cff66ff99The Wailing Caverns unseal!|r With the Horde scattered, the druidic ward over the Durotar caverns collapses.");
          watch?.Stop();
        }
      });
    }

    internal static void OpenCave(string announcement)
    {
      if (_caveOpened)
      {
        return;
      }

      _caveOpened = true;
      VoidDungeons.Open(VoidDungeons.WailingCaverns);
      if (!string.IsNullOrEmpty(announcement))
      {
        RosterSwap.Announce(announcement);
      }

      AiApi.LogPin("Wailing Caverns opened");
    }

    private static bool VanguardCleared()
    {
      if (_vanguard.Count == 0)
      {
        return false;
      }

      for (var i = 0; i < _vanguard.Count; i++)
      {
        var u = _vanguard[i];
        if (u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          return false;
        }
      }

      return true;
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

      RosterSwap.Announce(
        "|cff66ff99Mutanus the Devourer is slain!|r Naralex stirs from the Emerald Nightmare as the |cffffcc00Fang of the Dreamer|r falls to the cavern floor.");
      AiApi.LogPin("Wailing Caverns: Mutanus slain, Fang of the Dreamer dropped");
    }

    private sealed class ObjectiveFangVanguardDead : Objective
    {
      internal ObjectiveFangVanguardDead()
      {
        SetDescription("Slay the Druids of the Fang vanguard outside the Durotar cave");
        AiApi.Every("wailing caverns vanguard", 2f, () =>
        {
          if (!ProgressLocked && Progress != QuestProgress.Complete && VanguardCleared())
          {
            Progress = QuestProgress.Complete;
          }
        });
      }
    }

    private sealed class QuestOpenWailingCaverns : QuestData
    {
      internal QuestOpenWailingCaverns() : base("The Deviate Blight",
        "Corrupted Druids of the Fang have emerged from a warded cavern in Durotar, poisoning the Barrens oases. "
        + "Secure the Northern Barrens and crush their vanguard at the cave mouth to shatter the seal into the Wailing Caverns.",
        @"ReplaceableTextures\CommandButtons\BTNDruidOfTheTalon.blp")
      {
        AddObjective(new ObjectiveControlPoint(UNIT_N01T_NORTHERN_BARRENS));
        AddObjective(new ObjectiveFangVanguardDead());
      }

      public override string RewardFlavour =>
        "With the Barrens oases secured and the Fang vanguard broken, the druidic seal shatters and the Wailing Caverns yawn open beneath Durotar.";

      protected override string RewardDescription =>
        "Open the Wailing Caverns entrance in Durotar and gain 150 gold";

      protected override void OnComplete(Faction completingFaction)
      {
        var p = completingFaction.Player;
        if (p != null)
        {
          SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 150);
        }

        OpenCave("|cff66ff99The Horde breaches the Wailing Caverns!|r The Druids of the Fang's seal shatters, opening the subterranean caverns beneath Durotar.");
      }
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
