using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.88.3: Scourge quest awarding Lord Marrowgar (UZaa). Three conditions (maintainer, 2026-12-28): 300 non-summoned
  /// enemy units slain (WL's ObjectiveKillCount), Arthas rules as the Lich King, and Dalaran, the Capital Palace and
  /// Silvermoon have fallen (destroyed, or their faction used its fallback). Spawns Marrowgar at level 5 beside Icecrown Citadel and unlocks his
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
    private static bool _quelthalasFell;
    private static AiRepeat? _watch;

    internal static void Setup()
    {
      TimelineSystem.FactionFell.Add(name =>
      {
        if (name == "Quel'thalas")
        {
          _quelthalasFell = true;
        }
      });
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
      var quest = new QuestLordMarrowgar();
      scourge.AddQuest(quest);
      _watch = AiApi.Every("marrowgar quest", 2f, () =>
      {
        if (quest.Progress != QuestProgress.Incomplete)
        {
          _watch?.Stop();
          return;
        }

        quest.Check();
      });
    }

    private sealed class QuestLordMarrowgar : QuestData
    {
      private readonly ObjectiveLichKingRules _lichKing;
      private readonly ObjectiveCapitalFallen _dalaran;
      private readonly ObjectiveCapitalFallen _lordaeron;
      private readonly ObjectiveCapitalFallen _silvermoon;

      internal QuestLordMarrowgar() : base(
        Loc.Get(SlText.MarrowgarQuestTitle),
        Loc.Get(SlText.MarrowgarQuestFlavour),
        @"ReplaceableTextures\CommandButtons\BTNLordMarrowgar.blp")
      {
        _lichKing = new ObjectiveLichKingRules(AllLegends.Scourge.Arthas);
        _dalaran = new ObjectiveCapitalFallen(AllLegends.Dalaran.Dalaran, ScourgeFlyingCitadels.DalaranUsedFallback);
        _lordaeron = new ObjectiveCapitalFallen(AllLegends.Lordaeron.CapitalPalace, ScourgeFlyingCitadels.LordaeronUsedFallback);
        _silvermoon = new ObjectiveCapitalFallen(AllLegends.Quel.Silvermoon, () => _quelthalasFell);
        AddObjective(new ObjectiveKillCount(RequiredKills));
        AddObjective(_lichKing);
        AddObjective(_dalaran);
        AddObjective(_lordaeron);
        AddObjective(_silvermoon);
      }

      // the Lich King last: the quest completes in the moment he is there and everything else is done
      internal void Check()
      {
        _dalaran.Check();
        _lordaeron.Check();
        _silvermoon.Check();
        _lichKing.Check();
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
