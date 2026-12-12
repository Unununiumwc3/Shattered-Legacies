using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.QuestBased;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg
{
  /// <summary>
  /// 0.81.3 (maintainer): the Furbolgs' quests.
  /// - "Seeds of Vordrassil": a furbolg hero gathers a seed at three world trees (Vordrassil, Shaladrassil, Seradane);
  ///   the sapling of Vordrassil is planted in Timbermaw Hold -- it counts as a world tree of theirs (more and stronger
  ///   furbolgs every turn, FurbolgFallback.Trees).
  /// - "The Bear Gods Awaken": with the sapling, their side holding three world trees (the sapling counts) wakes Ursoc
  ///   and Ursol, the twin bear gods, at the Shrine of Ursoc.
  /// A bot's seed counts once its side holds the tree (its armies are busy).
  /// </summary>
  internal static class FurbolgQuests
  {
    private const float SaplingX = -22500f; // Timbermaw Hold, east of the shrine
    private const float SaplingY = 13900f;
    private static destructable _sapling;
    internal static bool Woken { get; private set; }

    internal static bool SaplingAlive => _sapling != null && GetDestructableLife(_sapling) > 0f;

    internal static void Add(Faction furbolgs)
    {
      var seeds = furbolgs.AddQuest(new QuestSeedsOfVordrassil());
      furbolgs.AddQuest(new QuestBearGodsAwaken(seeds));
      furbolgs.AddQuest(new QuestGrizzlemaw()); // 0.83.0 (N37): Northrend stump & Snow Furbolgs
    }

    internal static void PlantSapling()
    {
      if (_sapling != null)
      {
        return;
      }

      _sapling = CreateDestructable(FourCC("ATtc"), SaplingX, SaplingY, 270f, 1.5f, 0);
      SetDestructableInvulnerable(_sapling, true);
      DestroyEffect(AddSpecialEffect(@"Abilities\Spells\NightElf\Tranquility\TranquilityTarget.mdl", SaplingX, SaplingY));
    }

    internal static void WakeBearGods(player p)
    {
      Woken = true;
      var x = FurbolgFallback.ShrineX;
      var y = FurbolgFallback.ShrineY - 300f;
      var ursoc = CreateUnit(p, Objects0813.Ursoc, x - 200f, y, 270f);
      var ursol = CreateUnit(p, Objects0813.Ursol, x + 200f, y, 270f);
      DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\NightElf\Rejuvenation\RejuvenationTarget.mdl", ursoc, "origin"));
      DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\NightElf\Rejuvenation\RejuvenationTarget.mdl", ursol, "origin"));
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
          "|cffffcc00Ursoc and Ursol awaken!|r The twin bear gods rise in Timbermaw Hold at the call of the furbolg tribes.");
      }

      AiApi.LogPin("Furbolgs: Ursoc and Ursol awaken");
    }
  }

  internal sealed class QuestSeedsOfVordrassil : QuestData
  {
    internal QuestSeedsOfVordrassil() : base("Seeds of Vordrassil",
      "Vordrassil was cut down, but the world trees still hold its seeds. Gather one at each of the great trees and "
      + "plant a new sapling in Timbermaw Hold.",
      @"ReplaceableTextures\CommandButtons\BTNTreeOfEternity.blp")
    {
      AddObjective(new ObjectiveSeed("Vordrassil", () => AllLegends.Druids.Vordrassil.Unit));
      AddObjective(new ObjectiveSeed("Shaladrassil", () => AllLegends.Neutral.Shaladrassil.Unit));
      AddObjective(new ObjectiveSeed("the Great Tree of Seradane", () => AllLegends.Neutral.Seradane.Unit));
    }

    protected override string RewardDescription =>
      "A sapling of Vordrassil grows in Timbermaw Hold: it counts as a world tree of yours";

    protected override void OnComplete(Faction completingFaction) => FurbolgQuests.PlantSapling();

    private sealed class ObjectiveSeed : Objective
    {
      private const float Reach = 600f;
      private readonly string _name;
      private readonly System.Func<unit> _tree;

      internal ObjectiveSeed(string name, System.Func<unit> tree)
      {
        _name = name;
        _tree = tree;
        SetDescription("A furbolg hero gathers a seed at {tree}", ("{tree}", name));
        var u = tree();
        if (u != null)
        {
          TargetWidget = u;
          Position = new(GetUnitX(u), GetUnitY(u));
          DisplaysPosition = true;
        }
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat t = null;
        t = AiApi.Every("seed of " + _name, 1f, () =>
        {
          var p = faction.Player;
          if (Progress == QuestProgress.Complete || p == null)
          {
            t.Stop();
            return;
          }

          var u = _tree();
          if (u == null || GetUnitTypeId(u) == 0)
          {
            return;
          }

          if (HeroNear(p, GetUnitX(u), GetUnitY(u)) || (AiApi.IsBot(p) && Held(p, u)))
          {
            DestroyEffect(AddSpecialEffect(@"Abilities\Spells\NightElf\Rejuvenation\RejuvenationTarget.mdl",
              GetUnitX(u), GetUnitY(u)));
            Progress = QuestProgress.Complete;
            t.Stop();
          }
        });
      }

      private static bool Held(player p, unit tree)
      {
        if (GetUnitState(tree, UNIT_STATE_LIFE) <= 0.405f)
        {
          return false;
        }

        var owner = GetOwningPlayer(tree);
        return owner == p || (GetPlayerId(owner) < 24 && IsPlayerAlly(owner, p));
      }

      private static bool HeroNear(player p, float x, float y)
      {
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, x, y, Reach, null);
        var found = false;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (!found && GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitIllusion(u)
              && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
          {
            found = true;
          }
        }

        DestroyGroup(g);
        return found;
      }
    }
  }

  internal sealed class QuestBearGodsAwaken : QuestData
  {
    internal QuestBearGodsAwaken(QuestData seeds) : base("The Bear Gods Awaken",
      "Ursoc and Ursol sleep beneath the roots of the world. With Vordrassil's sapling growing and three world trees in "
      + "friendly hands, the tribes can call them back.",
      @"ReplaceableTextures\CommandButtons\BTNGrizzlyBear.blp")
    {
      AddObjective(new ObjectiveQuestComplete(seeds));
      AddObjective(new ObjectiveTrees());
    }

    protected override string RewardDescription => "Ursoc and Ursol, the twin bear gods, join you at the Shrine of Ursoc";

    protected override void OnComplete(Faction completingFaction) =>
      FurbolgQuests.WakeBearGods(completingFaction.Player);

    private sealed class ObjectiveTrees : Objective
    {
      internal ObjectiveTrees()
      {
        SetDescription("Your side holds three world trees (Vordrassil's sapling counts)");
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat t = null;
        t = AiApi.Every("bear gods", 3f, () =>
        {
          var p = faction.Player;
          if (p == null || FurbolgQuests.Woken)
          {
            t.Stop();
            return;
          }

          Progress = FurbolgFallback.Trees(p) >= 3 ? QuestProgress.Complete : QuestProgress.Incomplete;
        });
      }
    }
  }
}
