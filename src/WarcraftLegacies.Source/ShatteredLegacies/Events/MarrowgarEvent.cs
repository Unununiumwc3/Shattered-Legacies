using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.88.3: Scourge quest awarding Lord Marrowgar (UZaa) once Scourge slays 300 non-summoned enemy units
  /// (reusing WL's ObjectiveKillCount). Spawns Marrowgar at level 5 beside Icecrown Citadel and unlocks his
  /// revival at the Altar of Darkness (uaod).
  /// </summary>
  internal static class MarrowgarEvent
  {
    internal static int MarrowgarId = FourCC("UZaa");

    // Verified walkable Icecrown Citadel courtyard spawn (shared with ScourgeEbonBladeQuest)
    private const float SpawnX = -1629f;
    private const float SpawnY = 18419f;
    private const int UnlockLevel = 5;
    private const int RequiredKills = 300;

    private static bool _attached;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("marrowgar setup", Init);
      });
    }

    private static void Init()
    {
      if (_attached)
      {
        return;
      }

      if (!FactionManager.TryGetFactionByName("Scourge", out var scourge))
      {
        return;
      }

      _attached = true;
      scourge.SetObjectLimit(MarrowgarId, 0);
      scourge.AddQuest(new QuestLordMarrowgar());
    }

    private sealed class QuestLordMarrowgar : QuestData
    {
      internal QuestLordMarrowgar() : base(
        Loc.Get(SlText.MarrowgarQuestTitle),
        Loc.Get(SlText.MarrowgarQuestFlavour),
        @"ReplaceableTextures\CommandButtons\BTNLordMarrowgar.blp")
      {
        AddObjective(new ObjectiveKillCount(RequiredKills));
      }

      public override string RewardFlavour => Loc.Get(SlText.MarrowgarQuestRewardFlavour);

      protected override string RewardDescription => Loc.Get(SlText.MarrowgarQuestRewardDesc);

      protected override void OnComplete(Faction completingFaction)
      {
        var p = completingFaction.Player;
        if (p == null)
        {
          return;
        }

        completingFaction.SetObjectLimit(MarrowgarId, 1);
        var hero = CreateUnit(p, MarrowgarId, SpawnX, SpawnY, 270f);
        SetHeroLevel(hero, UnlockLevel, false);
        SetUnitState(hero, UNIT_STATE_MANA, GetUnitState(hero, UNIT_STATE_MAX_MANA));
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\Impale\\ImpaleHitTarget.mdl", SpawnX, SpawnY));
        PingMinimap(SpawnX, SpawnY, 5f);
        RosterSwap.Announce(Loc.Get(SlText.MarrowgarAnnounce));
        AiApi.LogPin("Lord Marrowgar (UZaa): awakened at level 5 for Scourge P" + I2S(GetPlayerId(p)));
      }
    }
  }
}
