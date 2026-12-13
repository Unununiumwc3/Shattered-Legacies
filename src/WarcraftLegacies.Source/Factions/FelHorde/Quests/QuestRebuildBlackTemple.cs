using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using MacroTools.Utils;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.FactionBased;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.Factions.FelHorde.Quests;

/// <summary>
/// Construct various buildings near the Black Temple to gain resources
/// </summary>
public sealed class QuestRuinsofShadowmoon : QuestData
{
  private readonly List<unit> _rescueUnits;
  /// <summary>
  /// Initializes a new instance of the <see cref="QuestRuinsofShadowmoon"/> class.
  /// </summary>
  public QuestRuinsofShadowmoon(Rectangle rescueRect) : base("Ash and Smoke",
    "In the ashes of the battle of Black Temple, the Fel Horde will rebuild their bases of operation to support their new overlord",
    @"ReplaceableTextures\CommandButtons\BTNFelOrcAltarOfStorms.blp")
  {

    // [SL] 0.83.1 (maintainer): an allied unit in Shadowmoon Valley counts too
    AddObjective(new ObjectiveAnyUnitInRect(rescueRect, "Shadowmoon Valley", false) { AllowAllies = true });
    AddObjective(new ObjectiveControlPoint(UNIT_N02T_TEROKKAR_FOREST));
    AddObjective(new ObjectiveSelfExists());
    // [SL] 0.83.1 (maintainer): the Shadowmoon Valley CP can be attacked from the start -- not part of the rescued
    // base; it stands Neutral Hostile like every other CP
    _rescueUnits = rescueRect.PrepareUnitsForRescue(RescuePreparationMode.Invulnerable,
      u => u.UnitType != UNIT_N09V_SHADOWMOON_VALLEY);
    foreach (var cp in GlobalGroup.EnumUnitsInRect(rescueRect.Rect))
    {
      if (cp.UnitType == UNIT_N09V_SHADOWMOON_VALLEY && cp.Owner == player.NeutralPassive)
      {
        cp.SetOwner(player.NeutralAggressive);
        cp.IsInvulnerable = false;
      }
    }
  }

  /// <inheritdoc/>
  protected override void OnComplete(Faction whichFaction)
  {
    if (whichFaction.Player != null)
    {
      whichFaction.Player.RescueGroup(_rescueUnits);
    }
  }

  /// <inheritdoc/>
  protected override string RewardDescription => "Gain control of the base in Shadowmoon Valley";
}
