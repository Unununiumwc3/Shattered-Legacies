using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N29, 2026-12-12 decision): Grim Batol's Red Dragons (nZd2, limit 4 for whoever holds Grim Batol) +
  /// chained Alexstrasza decor (nZd3 at 16832, -2688). Grim Batol stays non-capturable until Twilight's Hammer has
  /// held it at least once (via QuestCursedFortress); from then on any faction can capture Grim Batol and train up to
  /// 4 Red Dragons there. Informational quests added for Lordaeron and Quel'thalas.
  /// 0.85.3 (maintainer): no Red Dragons to train any more. Grim Batol stands for Alexstrasza's enslavement:
  /// Twilight's Hammer's Dragonspawn (nZw2) are limited to 6, 10 while the cult holds Grim Batol ("The Cursed
  /// Fortress" names the bonus). Whoever takes Grim Batol from the cult frees Alexstrasza -- once in the game: 4 Red
  /// Dragons join that faction at her chains, the chained queen is gone.
  /// </summary>
  internal static class GrimBatolDragonsEvent
  {
    private const float AlexX = 16832f;
    private const float AlexY = -2688f;

    private static bool _twilightHeldOnce;
    private static QuestData _lordaeronQuest;
    private static QuestData _quelQuest;
    private static unit _alex;
    private static bool _alexFreed;
    internal const int DragonspawnBase = 6;
    internal const int DragonspawnWithGrimBatol = 10;
    private const int FreedDragons = 4;

    internal static void Setup()
    {
      // 0.85.3: the Dragonspawn limit of every Twilight's Hammer faction (also a later fallback / split)
      FactionManager.FactionRegistered += SetDragonspawnLimit;

      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("grim batol dragons setup", Init);
      });
    }

    // 6 Dragonspawn, 10 while the cult holds Grim Batol
    private static void SetDragonspawnLimit(Faction fac)
    {
      if (fac == null)
      {
        return;
      }

      fac.SetObjectLimit(Objects0840.GrimBatolRedDragon, 0); // nobody trains Red Dragons (0.85.3)
      if (fac.Name != TwilightHammerName)
      {
        return;
      }

      var gb = AllLegends.Neutral.GrimBatol.Unit;
      var holds = gb != null && GetUnitTypeId(gb) != 0 && fac.Player != null && GetOwningPlayer(gb) == fac.Player;
      fac.SetObjectLimit(DragonspawnType, holds ? DragonspawnWithGrimBatol : DragonspawnBase);
    }

    private const string TwilightHammerName = "Twillight";
    private static readonly int DragonspawnType = FourCC("nZw2");

    private static void Init()
    {
      foreach (var fac in FactionManager.GetAllFactions())
      {
        SetDragonspawnLimit(fac);
      }

      // Chained Alexstrasza decor above Grim Batol
      var alex = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0840.AlexstraszaDecor, AlexX, AlexY, 270f);
      // 0.83.2: she flies, and her spot over the mountain is unflyable now (unflyable.py) -- CreateUnit moved her off
      SetUnitX(alex, AlexX);
      SetUnitY(alex, AlexY);
      SetUnitInvulnerable(alex, true);
      _alex = alex;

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

      foreach (var f in FactionManager.GetAllFactions())
      {
        SetDragonspawnLimit(f);
      }

      var owner = GetOwningPlayer(u);
      var fac = owner.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      if (!_twilightHeldOnce && fac.Name == TwilightHammerName)
      {
        _twilightHeldOnce = true;
        AllLegends.Neutral.GrimBatol.Capturable = true;
        AiApi.LogPin("Grim Batol: claimed by Twilight's Hammer -> now capturable by all factions (Red Dragons unlocked)");
        return;
      }

      if (_twilightHeldOnce && fac.Name != TwilightHammerName && !_alexFreed && GetPlayerId(owner) < 24)
      {
        FreeAlexstrasza(owner, fac);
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

    // 0.85.3: the first faction that takes Grim Batol from the cult frees the Dragonqueen -- 4 Red Dragons, once
    private static void FreeAlexstrasza(player owner, Faction fac)
    {
      _alexFreed = true;
      if (_alex != null && GetUnitTypeId(_alex) != 0)
      {
        DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Other\Doom\DoomDeath.mdl", AlexX, AlexY));
        RemoveUnit(_alex);
        _alex = null;
      }

      for (var i = 0; i < FreedDragons; i++)
      {
        var d = CreateUnit(owner, Objects0840.GrimBatolRedDragon, AlexX + (i - 1.5f) * 160f, AlexY - 200f, 270f);
        if (d != null)
        {
          SetUnitX(d, AlexX + (i - 1.5f) * 160f); // flyers over the unflyable mountain (see Alexstrasza above)
          SetUnitY(d, AlexY - 200f);
        }
      }

      RosterSwap.Announce("|cffff4422Alexstrasza is free!|r " + fac.ColoredName + " broke the chains above Grim Batol "
                          + "-- four red dragons answer the Dragonqueen's call and fly with them.");
      AiApi.LogPin("Grim Batol: Alexstrasza freed by " + fac.Name + " -- 4 Red Dragons (once)");
    }

    private sealed class QuestRedDragonflight : QuestData
    {
      internal QuestRedDragonflight() : base("The Red Dragonflight of Grim Batol",
        "The Dragonqueen Alexstrasza lies bound above Grim Batol. Once Twilight's Hammer opens the cursed fortress, "
        + "take Grim Batol from the cult to free her -- four Red Dragons answer the first who does.",
        @"ReplaceableTextures\CommandButtons\BTNRedDragon.blp")
      {
        AddObjective(new ObjectiveGrimBatolMarker());
      }

      protected override string RewardDescription =>
        "The first faction to take Grim Batol from Twilight's Hammer frees Alexstrasza: 4 Red Dragons, once";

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
