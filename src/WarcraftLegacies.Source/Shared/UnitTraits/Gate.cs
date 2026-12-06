using MacroTools.TurnBasedHitPoints;
using MacroTools.UnitTraits;

namespace WarcraftLegacies.Source.Shared.UnitTraits;

/// <summary>
/// Gates are buildings that can open and close.
/// </summary>
public sealed class Gate : UnitTrait, IEffectOnUpgrade, IEffectOnDeath, IEffectOnSpellFinish, IEffectOnCancelUpgrade, IEffectOnCreated
{
  /// <summary>Gates will gain this many hit points, as a percentage of their maximum, per turn.</summary>
  public const float HitPointPercentagePerTurn = 0.05f;

  private readonly int _openedId;
  private readonly int _deadId;
  private readonly string _openAnimation;

  /// <summary>
  /// Constructs a new <see cref="Gate"/>.
  /// </summary>
  /// <param name="openedId">The unit type ID of the gate while open.</param>
  /// <param name="deadId">The unit type ID of the gate while dead.</param>
  public Gate(int openedId, int deadId, string openAnimation = "death alternate")
  {
    _openedId = openedId;
    _deadId = deadId;
    _openAnimation = openAnimation;
  }

  /// <inheritdoc/>
  public void OnDeath()
  {
    var dyingGate = @event.Unit;
    var dyingGateFacing = dyingGate.Facing;
    // [BOT] Save coordinates and owner before deferring Dispose() out of EVENT_PLAYER_UNIT_DEATH (prevents Reforged death-dispatch crash and 0,0 dead gate).
    var x = dyingGate.X;
    var y = dyingGate.Y;
    var owner = @event.KillingUnit != null ? @event.KillingUnit.Owner : dyingGate.Owner;
    TurnBasedHitpointsManager.UnRegister(dyingGate);
    ShowUnit(dyingGate, false);
    var t = CreateTimer();
    TimerStart(t, 0f, false, () =>
    {
      PauseTimer(t);
      DestroyTimer(t);
      if (GetUnitTypeId(dyingGate) != 0)
      {
        dyingGate.Dispose();
      }

      var deadGate = unit.Create(owner, _deadId, x, y, dyingGateFacing);
      deadGate.SetAnimation("death");
    });
  }

  /// <inheritdoc/>
  public void OnSpellFinish()
  {
    var triggerUnit = @event.Unit;
    if (triggerUnit.UnitType == _openedId)
    {
      triggerUnit.SetAnimation(_openAnimation);
    }
  }

  /// <inheritdoc/>
  public void OnCreated(unit createdUnit)
  {
    if (createdUnit.UnitType == _openedId)
    {
      createdUnit.SetAnimation(_openAnimation);
    }

    TurnBasedHitpointsManager.Register(createdUnit, HitPointPercentagePerTurn);
  }

  /// <inheritdoc />
  public void OnCancelUpgrade() =>
    @event.Unit.SetAnimation("death");

  /// <inheritdoc />
  public void OnUpgrade()
  {
    var triggerUnit = @event.Unit;
    TurnBasedHitpointsManager.UnRegister(triggerUnit);
    TurnBasedHitpointsManager.Register(triggerUnit, HitPointPercentagePerTurn);
  }
}
