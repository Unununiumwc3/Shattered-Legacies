using System.Collections.Generic;
using MacroTools.Cinematics;
using MacroTools.TurnBasedHitPoints;
using MacroTools.UnitTraits;
using WCSharp.Events;

namespace WarcraftLegacies.Source.Shared.UnitTraits;

/// <summary>
/// Gates are buildings that can open and close.
/// </summary>
public sealed class Gate : UnitTrait, IEffectOnUpgrade, IEffectOnDeath, IEffectOnSpellFinish, IEffectOnCancelUpgrade, IEffectOnCreated
{
  /// <summary>Gates will gain this many hit points, as a percentage of their maximum, per turn.</summary>
  public const float HitPointPercentagePerTurn = 0.05f;

  // [SL] (0.82.0, I1): source-side animation re-sync delays (ANrg morph lasts 0.25s; rescue/unpause runs on owner change / cinematic end).
  private const float MorphAnimDelaySec = 0.35f;
  private const float OwnerSyncDelaySec = 0.10f;
  private static readonly List<unit> _cinematicOpenGates = new();
  private static readonly List<int> _cinematicOpenIds = new();
  private static readonly List<string> _cinematicOpenAnims = new();
  private static bool _cinematicHooked;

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
    // [SL] (0.82.0, I1): re-apply open animation after rescue/owner-change unpauses a preplaced open gate.
    PlayerUnitEvents.Register(UnitTypeEvent.ChangesOwner, OnOpenGateOwnerChanged, _openedId);
    if (!_cinematicHooked)
    {
      _cinematicHooked = true;
      CinematicMode.Ended += OnCinematicEnded;
    }
  }

  private static void OnCinematicEnded()
  {
    for (var i = 0; i < _cinematicOpenGates.Count; i++)
    {
      var g = _cinematicOpenGates[i];
      if (g != null && GetUnitTypeId(g) == _cinematicOpenIds[i] && GetUnitState(g, UNIT_STATE_LIFE) > 0.405f)
      {
        g.SetAnimation(_cinematicOpenAnims[i]);
      }
    }

    _cinematicOpenGates.Clear();
    _cinematicOpenIds.Clear();
    _cinematicOpenAnims.Clear();
  }

  private void OnOpenGateOwnerChanged()
  {
    var gate = @event.Unit;
    if (gate == null || GetUnitTypeId(gate) != _openedId)
    {
      return;
    }

    gate.SetAnimation(_openAnimation);
    ScheduleAnimationSync(gate, OwnerSyncDelaySec);
  }

  private void ScheduleAnimationSync(unit gate, float delay)
  {
    var syncTimer = CreateTimer();
    TimerStart(syncTimer, delay, false, () =>
    {
      PauseTimer(syncTimer);
      DestroyTimer(syncTimer);
      if (gate == null || GetUnitTypeId(gate) == 0 || GetUnitState(gate, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      if (gate.UnitType == _openedId)
      {
        gate.SetAnimation(_openAnimation);
      }
      else if (gate.UnitType != _deadId)
      {
        gate.SetAnimation("stand");
      }
    });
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

    // [SL] (0.82.0, I1): ANrg morph lasts 0.25s; re-sync after morph completes.
    ScheduleAnimationSync(triggerUnit, MorphAnimDelaySec);
  }

  /// <inheritdoc/>
  public void OnCreated(unit createdUnit)
  {
    if (createdUnit.UnitType == _openedId)
    {
      createdUnit.SetAnimation(_openAnimation);
      // [SL] (0.82.0, I1): preplaced open gates are paused during setup/cinematic; re-sync once unpaused.
      if (CinematicMode.State != CinematicState.Finished)
      {
        _cinematicOpenGates.Add(createdUnit);
        _cinematicOpenIds.Add(_openedId);
        _cinematicOpenAnims.Add(_openAnimation);
      }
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
