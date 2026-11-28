using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Harpy
{
  // 0.85.0 (maintainer): the Harpies of Stonetalon -- the Black Empire's fallback (HarpyFallback). With N'Zoth's psychic
  // tether severed the harpies fall into Magical Thralldom: they imprint on the banner of whoever shattered their old
  // master, and thereafter serve whoever holds their caged Broodmother.
  // Rework: autonomous flying scavengers collect corpses within 1500 range of the movable Broodmother wagon (3 corpses
  // = 1 Harpy Egg that hatches in 15s, up to 60 food); whoever holds the Broodmother controls the wagon; Flight is
  // researchable at Harpy Nests; spectral Harpy Spiritweavers join the roster; Sister Rathtalon (Northern Barrens) and
  // Fury Shelda (Teldrassil) unlock via quests and spawn at the Roost hut.
  public sealed class HarpyFaction : Faction
  {
    internal const string FactionName = "Harpies";

    public HarpyFaction()
      : base(FactionName, playercolor.Lavender, @"ReplaceableTextures\CommandButtons\BTNHarpyQueen.blp")
    {
      FoodMaximum = 60;
      ControlPointDefenderUnitTypeId = UNIT_N0DV_CONTROL_POINT_DEFENDER_NZOTH_TOWER; // the Black Empire's, left over
      Nicknames = new List<string> { "harpy", "harpies", "stonetalon", "broodmother" };
      IntroText = () => Loc.Format(
        "You are playing as {faction}.\n\nN'Zoth's whispers are gone, and the harpies follow the banner of whoever "
        + "holds the caged Broodmother wagon. Autonomous scavengers harvest corpses within 1500 range of her -- every "
        + "three deliveries lay a Harpy Egg that hatches in 15 seconds (up to 60 food). Research Flight at a Harpy Nest, "
        + "train your flocks and spectral Spiritweavers, and call Sister Rathtalon and Fury Shelda to the Roost hut. "
        + "Your nests cannot fall.",
        ("{faction}", $"{PrefixCol}{Loc.Get("the Harpies of Stonetalon")}|r"));
      ProcessObjectInfo(HarpyObjectInfo.GetAllObjectLimits());
    }

    public override void OnRegistered()
    {
      SharedFactionConfigSetup.AddSharedFactionConfig(this);
      StartingQuest = AddQuest(new QuestSisterRathtalon());
      AddQuest(new QuestFuryShelda());
    }
  }

  internal sealed class QuestSisterRathtalon : QuestData
  {
    internal QuestSisterRathtalon() : base("Matriarch of the Dry Hills",
      "Sister Rathtalon's flocks rule the Dry Hills of the Northern Barrens. Seize the Northern Barrens and she will "
      + "bring her huntresses to Stonetalon's Roost.",
      @"ReplaceableTextures\CommandButtons\BTNHarpy.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N01T_NORTHERN_BARRENS));
      ResearchId = HarpyObjects.QuestRathtalon;
    }

    protected override string RewardDescription =>
      "Sister Rathtalon joins at the Harpy Roost and can be revived there";

    public override string RewardFlavour =>
      "From the red canyons of the Dry Hills, Sister Rathtalon dives into Stonetalon to lead the hunt.";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p == null)
      {
        return;
      }

      HarpyFallback.SpawnAtHut(p, HarpyObjects.Rathtalon, 4);
      AiApi.LogPin("Harpies: Sister Rathtalon joins P" + I2S(GetPlayerId(p)));
    }
  }

  internal sealed class QuestFuryShelda : QuestData
  {
    internal QuestFuryShelda() : base("The Relics of Teldrassil",
      "Fury Shelda's brood long haunted the upper boughs of Teldrassil. Claim Teldrassil for the flocks and the "
      + "storm-calling matriarch will answer the Broodmother's call.",
      @"ReplaceableTextures\CommandButtons\BTNHarpyWitch.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N02Y_TELDRASSIL));
      ResearchId = HarpyObjects.QuestShelda;
    }

    protected override string RewardDescription =>
      "Fury Shelda joins at the Harpy Roost and can be revived there";

    public override string RewardFlavour =>
      "With Teldrassil's canopy conquered, Fury Shelda shrieks across the sea and descends upon the Harpy Roost.";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p == null)
      {
        return;
      }

      HarpyFallback.SpawnAtHut(p, HarpyObjects.Shelda, 6);
      AiApi.LogPin("Harpies: Fury Shelda joins P" + I2S(GetPlayerId(p)));
    }
  }
}
