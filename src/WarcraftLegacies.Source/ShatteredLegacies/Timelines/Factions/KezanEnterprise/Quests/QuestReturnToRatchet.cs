using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise.Quests
{
  // 0.88.0: Replaces QuestClaimKezan. Bilgewater starts directly on Kezan and expands back to Kalimdor by seizing Ratchet.
  internal sealed class QuestReturnToRatchet : QuestData
  {
    internal QuestReturnToRatchet()
      : base("Return to Ratchet",
        "With Kezan's refineries humming, the Bilgewater Cartel eyes the mainland trade lanes. Capture Ratchet on the Kalimdor coast to build a trading post where Oil Tankers can sell oil directly for gold.",
        @"ReplaceableTextures\CommandButtons\BTNGoblinShipyard.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N0A6_RATCHET));
    }

    public override string RewardFlavour =>
      "Bilgewater banners fly over Ratchet's piers once more as tankers line up to sell crude straight to Kalimdor buyers.";

    protected override string RewardDescription =>
      "Construct the Ratchet Trading Post on the Kalimdor shore, letting Oil Tankers unload and sell oil there directly for gold";

    protected override void OnComplete(Faction completingFaction)
    {
      if (completingFaction.Player != null)
      {
        BilgewaterFallback.OpenRatchetTradingPost(completingFaction.Player);
      }
    }
  }
}
