using System.Collections.Generic;
using MacroTools.ControlPoints; // [SL]
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.FactionBased;
using WarcraftLegacies.Source.Objectives.LegendBased;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.Factions.Kultiras.Quests;

/// <inheritdoc/>
public sealed class QuestHighBank : QuestData
{
  private readonly List<unit> _rescueUnits;
  private readonly LegendaryHero _katherine;

  /// <summary>
  /// Initializes a new instance of the <see cref="QuestHighBank"/> class.
  /// </summary>
  public QuestHighBank(Rectangle rescueRect, LegendaryHero katherine) : base("Claim High Bank", // [SL] 0.88.0 (Item F)
    "High Bank is a strategic island stronghold off the Twilight Highlands. Secure the High Bank control point with Kul Tiras or an ally to establish a fortified naval base there.", // [SL]
    @"ReplaceableTextures\CommandButtons\BTNHumanShipyard.blp") // [SL]
  {
    _katherine = katherine;
    AddObjective(new ObjectiveControlPoint(UNIT_N00M_HIGHBANK, 0)); // [SL] replaces Booty Bay + Katherine requirements
    AddObjective(new ObjectiveSelfExists());
    _rescueUnits = rescueRect.PrepareUnitsForRescue(RescuePreparationMode.HideNonStructures,
      u => u.UnitType != UNIT_N00M_HIGHBANK); // [SL] keep High Bank CP capturable from game start
    var highbank = ControlPointManager.Instance.GetFromUnitType(UNIT_N00M_HIGHBANK).Unit; // [SL]
    highbank.SetOwner(player.NeutralAggressive); // [SL]
    highbank.IsInvulnerable = false; // [SL]
    highbank.IsVisible = true; // [SL]
  }

  /// <inheritdoc/>
  public override string RewardFlavour =>
    "High Bank's harbour flies Kul Tiran colours, giving the fleet a fortified stronghold beside the Twilight Highlands."; // [SL]

  /// <inheritdoc/>
  protected override string RewardDescription =>
    Loc.Format("Gain control of the High Bank base, earn 225 gold, and {hero} gains 2000 experience", ("{hero}", _katherine.Name)); // [SL]

  protected override void OnFail(Faction completingFaction)
  {
    var rescuer = completingFaction.ScoreStatus == ScoreStatus.Defeated
      ? player.NeutralAggressive
      : completingFaction.Player;

    rescuer.RescueGroup(_rescueUnits);
  }

  /// <inheritdoc/>
  protected override void OnComplete(Faction completingFaction)
  {
    if (completingFaction.Player != null)
    {
      completingFaction.Player.Gold += 225;
    }
    completingFaction.Player.RescueGroup(_rescueUnits);
    if (_katherine.Unit != null)
    {
      AddHeroXP(_katherine.Unit, 2000, true);
    }
  }
}
