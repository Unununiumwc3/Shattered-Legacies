using MacroTools.Legends;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Source.Objectives.LegendBased;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.89.5: Tauren Tribes quest -- bring Rexxar to the Borean Tundra in Northrend to tame the woolly mammoths
  // and unlock Mammoth Wranglers (h0CO, unused by any active faction) at the Wyvern Roost.
  internal sealed class QuestTameMammoths : QuestData
  {
    internal QuestTameMammoths(LegendaryHero rexxar) : base("Tame the Mammoths",
      "Rexxar's wanderlust has brought him into contact with all kinds of beasts. Yet far to the north in the Borean Tundra roam giant woolly mammoths untamed by any tribe. Bring Rexxar north to earn their trust.",
      @"ReplaceableTextures\CommandButtons\BTNVrykulWarMammoth.blp")
    {
      AddObjective(new ObjectiveLegendInRect(rexxar, Regions.Borean_Tundra, "Borean Tundra"));
      ResearchId = UPGRADE_R0AA_QUEST_COMPLETED_LONE_WANDERER;
    }

    public override string RewardFlavour =>
      "Rexxar journeys into the frostbound Borean Tundra and tames the mighty woolly mammoths, bringing them back to bolster the Tauren Tribes.";

    protected override string RewardDescription =>
      Loc.Format("Learn to train {unit}s from the {building}",
        ("{unit}", GetObjectName(UNIT_H0CO_MAMMOTH_WRANGLER_FROSTWOLF)),
        ("{building}", GetObjectName(UNIT_OTBE_WYVERN_ROOST_TAUREN_TRIBES)));
  }
}
