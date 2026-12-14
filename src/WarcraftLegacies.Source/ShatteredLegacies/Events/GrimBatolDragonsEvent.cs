using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N29, 2026-12-12 decision): Grim Batol's Red Dragons (nZd2, limit 4 for whoever holds Grim Batol) +
  /// chained Alexstrasza decor (nZd3 at 16832, -2688). Grim Batol stays non-capturable until Twilight's Hammer has
  /// held it at least once (via QuestCursedFortress); from then on any faction can capture Grim Batol and train up to
  /// 4 Red Dragons there. Informational quests added for Lordaeron and Quel'thalas.
  /// </summary>
  internal static class GrimBatolDragonsEvent
  {
    private const float AlexX = 16832f;
    private const float AlexY = -2688f;

    private static bool _twilightHeldOnce;
    private static QuestData _lordaeronQuest;
    private static QuestData _quelQuest;

    internal static void Setup()
    {
      // Grant Red Dragon (nZd2, limit 4) to every future registered faction (fallbacks / splits)
      FactionManager.FactionRegistered += GrantDragonLimit;

      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("grim batol dragons setup", Init);
      });
    }

    private static void GrantDragonLimit(Faction fac)
    {
      if (fac != null && fac.GetObjectLimit(Objects0840.GrimBatolRedDragon) < 4)
      {
        fac.SetObjectLimit(Objects0840.GrimBatolRedDragon, 4);
      }
    }

    private static void Init()
    {
      foreach (var fac in FactionManager.GetAllFactions())
      {
        GrantDragonLimit(fac);
      }

      // Chained Alexstrasza decor above Grim Batol
      var alex = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0840.AlexstraszaDecor, AlexX, AlexY, 270f);
      // 0.83.2: she flies, and her spot over the mountain is unflyable now (unflyable.py) -- CreateUnit moved her off
      SetUnitX(alex, AlexX);
      SetUnitY(alex, AlexY);
      SetUnitInvulnerable(alex, true);

      // 2026-12-12 decision: Grim Batol is capturable by others ONLY after Twilight's Hammer has held it once
      var gb = AllLegends.Neutral.GrimBatol;
      gb.Capturable = false;
      gb.ChangedOwner += OnGrimBatolOwnerChanged;

      if (FactionManager.TryGetFactionByName("Lordaeron", out var lord))
      {
        _lordaeronQuest = lord.AddQuest(new QuestRedDragonflight());
      }

      if (FactionManager.TryGetFactionByName("Quel'thalas", out var quel))
      {
        _quelQuest = quel.AddQuest(new QuestRedDragonflight());
      }
    }

    private static void OnGrimBatolOwnerChanged(LegendChangeOwnerEventArgs args)
    {
      var u = AllLegends.Neutral.GrimBatol.Unit;
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      var owner = GetOwningPlayer(u);
      var fac = owner.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      if (!_twilightHeldOnce && fac.Name == "Twillight")
      {
        _twilightHeldOnce = true;
        AllLegends.Neutral.GrimBatol.Capturable = true;
        AiApi.LogPin("Grim Batol: claimed by Twilight's Hammer -> now capturable by all factions (Red Dragons unlocked)");
        return;
      }

      if (_twilightHeldOnce)
      {
        if (fac.Name == "Lordaeron" && _lordaeronQuest != null && _lordaeronQuest.Progress == QuestProgress.Incomplete)
        {
          _lordaeronQuest.Progress = QuestProgress.Complete;
        }

        if (fac.Name == "Quel'thalas" && _quelQuest != null && _quelQuest.Progress == QuestProgress.Incomplete)
        {
          _quelQuest.Progress = QuestProgress.Complete;
        }
      }
    }

    private sealed class QuestRedDragonflight : QuestData
    {
      internal QuestRedDragonflight() : base("The Red Dragonflight of Grim Batol",
        "The Dragonqueen Alexstrasza lies bound above Grim Batol. Once Twilight's Hammer opens the cursed fortress, "
        + "seize Grim Batol to command up to four Red Dragons from its aerie.",
        @"ReplaceableTextures\CommandButtons\BTNRedDragon.blp")
      {
        AddObjective(new ObjectiveGrimBatolMarker());
      }

      protected override string RewardDescription =>
        "Grim Batol trains up to 4 Red Dragons for its holder";

      private sealed class ObjectiveGrimBatolMarker : Objective
      {
        internal ObjectiveGrimBatolMarker()
        {
          SetDescription("Capture Grim Batol after Twilight's Hammer has claimed it");
          Position = new Point(AlexX, AlexY);
          DisplaysPosition = true;
        }
      }
    }
  }
}
