using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise.Quests
{
  // 0.84.0 (N58): Bilgewater Cartel starts at Ratchet and wins Kezan through this quest.
  internal sealed class QuestClaimKezan : QuestData
  {
    internal QuestClaimKezan()
      : base("Reclaim Kezan",
        "The Bilgewater Cartel's homeland lies across the South Seas. Seize Kezan to reclaim its refineries, oil supply and trading centre.",
        @"ReplaceableTextures\CommandButtons\BTNOilStation.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N04Z_KEZAN));
    }

    public override string RewardFlavour =>
      "Kezan's docks and refineries roar back to life under the Bilgewater banner.";

    protected override string RewardDescription =>
      "Gain control of the Bilgewater structures on Kezan (Trading Center, Oil Supply and docks)";

    protected override void OnComplete(Faction completingFaction)
    {
      if (completingFaction.Player != null)
      {
        BilgewaterFallback.UnlockKezanBase(completingFaction.Player);
      }
    }
  }
}
