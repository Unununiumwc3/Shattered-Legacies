using System.Collections.Generic;
using System.Linq;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Utils;
using WarcraftLegacies.Source.Objectives.FactionBased;
using WarcraftLegacies.Source.Objectives.LegendBased;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.Factions.Dalaran.Quests;

/// <summary>
/// Theramore starts neutral and must be discovered.
/// </summary>
public sealed class QuestTheramore : QuestData
{
  private readonly List<unit> _rescueUnits;
  private readonly Capital _violetCitadel;
  private bool _rescued; // [SL] (0.82.0, C11/I13): prevents double rescue between WL quest and DalaranFallback
  private const int RequiredResearchId = UPGRADE_R0A7_ESCAPE_TO_THERAMORE_DALARAN;

  /// <summary>
  /// Initializes a new instance of the <see cref="QuestTheramore"/> class.
  /// </summary>
  public QuestTheramore(LegendaryHero jaina, Capital violetCitadel, Rectangle theramoreRect) : base("Theramore",
    "The distant lands of Kalimdor remain untouched by human civilization. If the Third War proceeds poorly, it may become necessary to abandon Dalaran and establish a refuge there.",
    @"ReplaceableTextures\CommandButtons\BTNOldRock.blp")
  {
    _violetCitadel = violetCitadel;
    AddObjective(new ObjectiveControlLegend(jaina, false)
    {
      ResearchId = UPGRADE_R0A8_YOUR_TEAM_CONTROLS_JAINA_PROUDMOORE
    });
    AddObjective(new ObjectiveResearch(RequiredResearchId, UNIT_H002_THE_VIOLET_CITADEL_DALARAN_OTHER));
    AddObjective(new ObjectiveSelfExists());
    _rescueUnits = theramoreRect.PrepareUnitsForRescue(RescuePreparationMode.HideNonStructures);
  }

  /// <inheritdoc />
  public override string RewardFlavour =>
    "Jaina Proudmoore abandons the once mighty city of Dalaran and leads her people across the sea, arriving in the untamed lands of Kalimdor.";

  /// <inheritdoc />
  protected override string RewardDescription =>
    "Gain control of all units at Theramore. If the Violet Citadel still stands, teleport your remaining units in Dalaran to Theramore and abandon Dalaran's structures. Accessible from the Hourglass of Fate if the Citadel falls.";

  /// <inheritdoc />
  public override string PenaltyFlavour =>
    "Dalaran has fallen. Those who managed to survive its destruction travel west, to the distant lands of Kalimdor. They hope that this new world will treat them more kindly than the one they left behind.";

  /// <inheritdoc />
  protected override string PenaltyDescription =>
    "Gain control of all units at Theramore";

  // [SL] (0.82.0, C11/I13): rescues Theramore's prepared units when DalaranFallback runs after the Violet Citadel falls.
  internal void RescueForFallback(player rescuer)
  {
    if (_rescued)
    {
      return;
    }

    _rescued = true;
    rescuer.RescueGroup(_rescueUnits);
    ShatteredLegacies.Timelines.Core.Effects.StartCps.Force(rescuer, ShatteredLegacies.Dungeons.DungeonObjects.TheramoreIsle); // [SL] 0.88.2: fallback starting-CP rule
    Progress = QuestProgress.Complete;
  }

  /// <inheritdoc />
  protected override void OnComplete(Faction completingFaction)
  {
    if (_rescued)
    {
      return;
    }

    _rescued = true;
    if (completingFaction.Player != null)
    {
      completingFaction.Player.RescueGroup(_rescueUnits);
      ShatteredLegacies.Timelines.Core.Effects.StartCps.Force(completingFaction.Player, ShatteredLegacies.Dungeons.DungeonObjects.TheramoreIsle); // [SL] 0.88.2: fallback starting-CP rule
      ShatteredLegacies.Events.TheramoreJaina.RegisterNow(completingFaction.Player); // [SL] 0.88.1: synchronous seat registration
    }
    else
    {
      player.NeutralVictim.RescueGroup(_rescueUnits);
    }

    var citadelStanding = _violetCitadel.Unit != null
                          && _violetCitadel.Unit.Alive
                          && _violetCitadel.Unit.Owner == completingFaction.Player;
    if (!citadelStanding)
    {
      return;
    }

    var theramoreCenter = Regions.Theramore.Center;
    var theramoreCenterX = theramoreCenter.X;
    var theramoreCenterY = theramoreCenter.Y;

    foreach (var unit in GlobalGroup.EnumUnitsInRect(Regions.Dalaran).Where(x =>
               x.Owner == completingFaction.Player && !x.IsUnitType(unittype.Structure)).ToList())
    {
      unit.SetPosition(theramoreCenterX, theramoreCenterY);
    }

    foreach (var unit in GlobalGroup.EnumUnitsInRect(Regions.Dalaran).Where(x =>
               x.Owner == completingFaction.Player && x.IsUnitType(unittype.Structure)).ToList())
    {
      var whichPlayer = player.NeutralAggressive;
      unit.SetOwner(whichPlayer);
    }
  }

  /// <inheritdoc />
  protected override void OnFail(Faction completingFaction)
  {
    if (_rescued)
    {
      return;
    }

    _rescued = true;
    var rescuer = completingFaction.ScoreStatus == ScoreStatus.Defeated
      ? player.NeutralAggressive
      : completingFaction.Player;

    rescuer.RescueGroup(_rescueUnits);
  }

  /// <inheritdoc/>
  protected override void OnAdd(Faction whichFaction) => whichFaction.ModObjectLimit(RequiredResearchId, 1);
}
