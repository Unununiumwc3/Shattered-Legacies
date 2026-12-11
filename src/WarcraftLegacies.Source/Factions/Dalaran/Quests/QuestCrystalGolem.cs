using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.LegendBased;

namespace WarcraftLegacies.Source.Factions.Dalaran.Quests;

public sealed class QuestCrystalGolem : QuestData
{
  private const int RewardResearchTypeId = UPGRADE_R045_HARD_CRYSTAL_CONSTRUCTS_DALARAN_QUEST;

  public QuestCrystalGolem(Capital draktharonKeep) : base("Crystalsong Forest",
    "The living crystal of the Crystalsong Forest suffers from its proximity to the Legion. Freed from that corruption, it could be used to empower Dalaran's constructs."
    , @"ReplaceableTextures\CommandButtons\BTNRockGolem.blp")
  {
    AddObjective(new ObjectiveControlPoint(UNIT_N02R_CRYSTALSONG_FOREST));
    AddObjective(new ObjectiveControlCapital(draktharonKeep, false));
  }

  /// <inheritdoc/>
  public override string RewardFlavour => "Dalaran's Earth Golems have been infused with living crystal.";

  /// <inheritdoc/>
  protected override string RewardDescription => "Transform your Earth Golems into Crystal Golems";

  /// <inheritdoc/>
  protected override void OnComplete(Faction completingFaction)
  {
    completingFaction.SetObjectLevel(RewardResearchTypeId, 1);
    completingFaction.Player?.DisplayResearchAcquired(RewardResearchTypeId, 1);
    completingFaction.ModObjectLimit(UNIT_N096_EARTH_GOLEM_DALARAN, -6);
    completingFaction.ModObjectLimit(UNIT_N0AD_CRYSTAL_GOLEM_DALARAN_HARD_CRYSTAL_CONSTRUCTS, 6);
    // [SL] 0.81.4 (C11, maintainer): the golems ARE transformed -- the Earth Golems already trained become Crystal
    // Golems, so Dalaran never fields more than 6 golems (before: 6 old Earth Golems + 6 new Crystal Golems).
    if (completingFaction.Player != null)
    {
      TransformGolems(completingFaction.Player);
    }
  }

  private static void TransformGolems(player p)
  {
    var g = CreateGroup();
    GroupEnumUnitsOfPlayer(g, p, null);
    unit u;
    while ((u = FirstOfGroup(g)) != null)
    {
      GroupRemoveUnit(g, u);
      if (GetUnitTypeId(u) != UNIT_N096_EARTH_GOLEM_DALARAN || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        continue;
      }

      var share = GetUnitState(u, UNIT_STATE_LIFE) / GetUnitState(u, UNIT_STATE_MAX_LIFE);
      var crystal = CreateUnit(p, UNIT_N0AD_CRYSTAL_GOLEM_DALARAN_HARD_CRYSTAL_CONSTRUCTS, GetUnitX(u), GetUnitY(u),
        GetUnitFacing(u));
      SetUnitState(crystal, UNIT_STATE_LIFE, GetUnitState(crystal, UNIT_STATE_MAX_LIFE) * share);
      DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\Human\Polymorph\PolyMorphDoneGround.mdl", crystal,
        "origin"));
      RemoveUnit(u);
    }

    DestroyGroup(g);
  }

  /// <inheritdoc/>
  protected override void OnAdd(Faction whichFaction) =>
    whichFaction.ModObjectLimit(RewardResearchTypeId, Faction.Unlimited);
}
