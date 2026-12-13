using MacroTools.Legends;
using System.Linq;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using MacroTools.Utils;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.Objectives.UnitBased;

/// <summary>
/// Completed when an eligible player moves a unit into the specified <see cref="Rectangle"/>.
/// </summary>
public sealed class ObjectiveAnyUnitInRect : Objective, IHasCompletingUnit, IObjectiveVisit
{

  // [SL] (0.76.0): read by the bot's quest runner
  public rect VisitRect => _targetRect;
  public Legend? VisitLegend => null;
  public int VisitUnitType => _unitType;
  public int VisitMinLevel => 0;
  public bool VisitHeroOnly => _heroOnly;
  private readonly bool _heroOnly;
  private readonly rect _targetRect;
  private readonly int _unitType;

  /// <summary>
  /// Initializes a new instance of the <see cref="ObjectiveAnyUnitInRect"/> class.
  /// </summary>
  /// <param name="targetRect">Where the player has to move a unit.</param>
  /// <param name="rectName">A user-friendly name for the area.</param>
  /// <param name="heroOnly">If true, can only be completed with a hero.</param>
  /// <param name="unitType">Optional unit type required for this visit.</param>
  public ObjectiveAnyUnitInRect(Rectangle targetRect, string rectName, bool heroOnly, int unitType = 0)
  {
    _targetRect = targetRect.Rect;
    SetDescription(
      heroOnly ? "You have a hero at {rect}" : "You have a unit at {rect}",
      ("{rect}", Loc.Get(rectName)));
    _unitType = unitType;
    if (unitType != 0)
    {
      SetDescription("{unit} is at {rect}", ("{unit}", GetObjectName(unitType)), ("{rect}", Loc.Get(rectName)));
    }
    _heroOnly = heroOnly;
    DisplaysPosition = true;
    PingPath = "MinimapQuestTurnIn";

    var enterTrigger = trigger.Create();
    enterTrigger.RegisterEnterRegion(targetRect.Region);
    enterTrigger.AddAction(() =>
    {
      var triggerUnit = @event.Unit;
      if (!IsUnitValid(triggerUnit))
      {
        return;
      }

      CompletingUnit = triggerUnit;
      Progress = QuestProgress.Complete;
    });
    var leaveTrigger = trigger.Create();
    leaveTrigger.RegisterLeaveRegion(targetRect.Region);
    leaveTrigger.AddAction(() =>
    {
      if (!IsValidUnitInRect())
      {
        Progress = QuestProgress.Incomplete;
      }
    });
    Position = new(_targetRect.CenterX, _targetRect.CenterY);
  }

  /// <inheritdoc />
  public unit? CompletingUnit { get; private set; }

  /// <summary>
  /// [SL] 0.83.1: if true, a unit of a player on the same team as an eligible faction completes it too.
  /// </summary>
  public bool AllowAllies { get; init; }

  /// <inheritdoc />
  public string CompletingUnitName => CompletingUnit != null ? CompletingUnit.GetProperName() : Loc.Get("an unknown hero");

  private bool IsUnitValid(unit whichUnit) => (EligibleFactions.Contains(whichUnit.Owner)
                                               || AllowAllies && IsPlayerOnSameTeamAsAnyEligibleFaction(whichUnit.Owner)) && // [SL] 0.83.1
                                              whichUnit.Alive && (_unitType == 0 || whichUnit.UnitType == _unitType) &&
                                              (whichUnit.IsUnitType(unittype.Hero) || !_heroOnly) &&
                                              !whichUnit.IsControlPoint() && whichUnit.IsSelectable();

  private bool IsValidUnitInRect() => GlobalGroup.EnumUnitsInRect(_targetRect).Any(IsUnitValid);

  public override void OnAdd(Faction whichFaction)
  {
    Progress = IsValidUnitInRect() ? QuestProgress.Complete : QuestProgress.Incomplete;
  }
}
