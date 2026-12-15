using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.FactionBased;

namespace WarcraftLegacies.Source.Factions.Skywall.Quests;

/// <summary>
/// Kill some creeps to gain an outpost and 1 forgotten one.
/// </summary>
public sealed class QuestEmissary : QuestData
{

  // [SL] 0.84.0 (N63): replaces "Emissary of the Firelands" (Firelands content moved to Old Gods invasion, N64)
  public QuestEmissary() : base("Emissary of Uldum",
    "Secure Un'Goro Crater to open the southern passes of Uldum and rally the tol'vir and genies to Skywall.",
    @"ReplaceableTextures\CommandButtons\BTNStormEarth&Fire.blp")
  {
    AddObjective(new ObjectiveControlPoint(UNIT_N025_UN_GORO_CRATER));
    AddObjective(new ObjectiveSelfExists());
    ResearchId = UPGRADE_RSW2_QUEST_COMPLETED_EMISSARY_OF_THE_FIRELANDS;
  }

  /// <inheritdoc />
  protected override string RewardDescription =>
    "Increase your Djinn and Efreet limits by 2 and gain 200 gold";

  /// <inheritdoc />
  protected override void OnComplete(MacroTools.Factions.Faction completingFaction)
  {
    completingFaction.ModObjectLimit(UNIT_U02P_DJINN_SKYWALL, 2);
    completingFaction.ModObjectLimit(UNIT_LS06_EFREET_SKYWALL, 2);
    if (completingFaction.Player != null)
    {
      SetPlayerState(completingFaction.Player, PLAYER_STATE_RESOURCE_GOLD,
        GetPlayerState(completingFaction.Player, PLAYER_STATE_RESOURCE_GOLD) + 200);
    }
  }

}
