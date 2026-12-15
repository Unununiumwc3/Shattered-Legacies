using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.GameLogic;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Harpy;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.84.0 (N60): the Harpy faction is removed; the Broodmother stays as a neutral quest reward in Stonetalon.
  // Kill the two harpy matriarchs guarding Stonetalon Peak to claim the movable Broodmother wagon (corpse-fed harpy
  // eggs using the holder's own food rules; capture-able thereafter via CaptureSeat).
  internal static class BroodmotherQuest
  {
    internal const float SpotX = -18300f;
    internal const float SpotY = 1200f;

    private static readonly List<unit> Guardians = new();
    private static ObjectiveAt _objective;
    private static QuestBroodOfStonetalon _quest;
    private static unit _brood;
    private static CaptureSeat _seat;
    private static bool _claimed;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 2f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("broodmother setup", SpawnSite);
      });
    }

    private static void SpawnSite()
    {
      _brood = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects088.Broodmother, SpotX, SpotY, 270f);
      SetUnitInvulnerable(_brood, true);
      PauseUnit(_brood, true);

      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var g1 = CreateUnit(hostile, FourCC("nhrq"), SpotX - 180f, SpotY - 120f, 270f); // Harpy Queen
      var g2 = CreateUnit(hostile, FourCC("nhrq"), SpotX + 180f, SpotY - 120f, 270f);
      Guardians.Add(g1);
      Guardians.Add(g2);

      _objective = new ObjectiveAt("Slay the harpy matriarchs guarding the Broodmother in Stonetalon", SpotX, SpotY);
      _quest = new QuestBroodOfStonetalon(_objective);
      SharedQuestRepository.RegisterQuest(_quest);

      var death = CreateTrigger();
      TriggerRegisterUnitEvent(death, g1, EVENT_UNIT_DEATH);
      TriggerRegisterUnitEvent(death, g2, EVENT_UNIT_DEATH);
      TriggerAddAction(death, () => AiApi.Safe("broodmother guard death", OnGuardianDied));
    }

    private static void OnGuardianDied()
    {
      if (_claimed)
      {
        return;
      }

      for (var i = 0; i < Guardians.Count; i++)
      {
        var g = Guardians[i];
        if (g != null && GetUnitTypeId(g) != 0 && GetUnitState(g, UNIT_STATE_LIFE) > 0.405f)
        {
          return;
        }
      }

      var killer = GetKillingUnit();
      var winner = killer != null ? GetOwningPlayer(killer) : null;
      if (winner == null || GetPlayerId(winner) >= 24)
      {
        return;
      }

      _claimed = true;
      _objective?.Complete();

      if (_brood != null && GetUnitTypeId(_brood) != 0)
      {
        PauseUnit(_brood, false);
        SetUnitInvulnerable(_brood, false);
        SetUnitOwner(_brood, winner, true);
        _seat = new CaptureSeat(_brood, winner,
          "|cffffcc00The Broodmother has been captured!|r Her scavengers now feed corpses for her new keeper.",
          true, winner);
        HarpyBroodmother.Start(winner, _brood);
      }

      var facName = winner.GetPlayerData().Faction?.Name ?? GetPlayerName(winner);
      RosterSwap.Announce("|cffffcc00" + facName + " has claimed the Broodmother of Stonetalon!|r "
        + "Her scavengers now gather battlefield corpses to hatch harpies for their cause.");
      AiApi.LogPin("Broodmother claimed by P" + I2S(GetPlayerId(winner)) + " (" + facName + ")");
    }

    private sealed class QuestBroodOfStonetalon : QuestData
    {
      internal QuestBroodOfStonetalon(ObjectiveAt objective)
        : base("The Brood of Stonetalon",
          "Two harpy matriarchs guard a caged Broodmother atop Stonetalon Peak. Slay them to claim her corpse-fed brood.",
          @"ReplaceableTextures\CommandButtons\BTNHarpyQueen.blp")
      {
        AddObjective(objective);
        IsFactionQuest = false;
      }

      protected override string RewardDescription =>
        "Gain control of the movable Broodmother wagon, which turns nearby battlefield corpses into harpies";
    }
  }
}
