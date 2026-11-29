using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Draenei
{
  /// <summary>
  /// §4.7 Reconnection with Shattrath City: merged Survivors of Draenor into Shattrath capture.
  /// Capturing Shattrath's CP reunites the survivors and unlocks Vindicator Maraad once (Nobundo is available on arrival).
  /// </summary>
  internal sealed class QuestSurvivorsOfShattrath : QuestData
  {
    internal QuestSurvivorsOfShattrath() : base("Reconnection with Shattrath City",
      "The Draenei survivors of Draenor still rally behind Vindicator Maraad in Shattrath City. Capture Shattrath to reunite the remnants of our people.",
      @"ReplaceableTextures\CommandButtons\BTNMaraad.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N09X_SHATTRATH_CITY));
    }

    public override string RewardFlavour =>
      "Shattrath City stands united with the Exodar once more. Vindicator Maraad raises his crystalline hammer to lead the Draenei vanguard.";

    protected override string RewardDescription =>
      "Vindicator Maraad can be trained at the Altar of Light";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p != null)
      {
        SetPlayerTechResearched(p, UPGRADE_R082_QUEST_COMPLETED_THE_WAY_FORWARD, 1);
      }
    }
  }
}
