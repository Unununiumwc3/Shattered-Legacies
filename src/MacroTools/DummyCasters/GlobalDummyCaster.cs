using MacroTools.Extensions;
using WCSharp.Shared.Data;

namespace MacroTools.DummyCasters;

/// <summary>A dummy caster that can be used to cast any instant ability.</summary>
public sealed class GlobalDummyCaster
{
  private readonly unit _unit;
  private bool _inUse; // [SL] Re-entrancy guard prevents nested damage/spell callbacks from clobbering the shared dummy.
  private static bool _boundsReady;
  private static float _minX;
  private static float _maxX;
  private static float _minY;
  private static float _maxY;

  internal GlobalDummyCaster(unit unit) => _unit = unit;

  private static void EnsureBounds()
  {
    if (_boundsReady)
    {
      return;
    }

    _boundsReady = true;
    var r = GetWorldBounds();
    _minX = GetRectMinX(r) + 64f;
    _maxX = GetRectMaxX(r) - 64f;
    _minY = GetRectMinY(r) + 64f;
    _maxY = GetRectMaxY(r) - 64f;
    RemoveRect(r);
  }

  private static float ClampX(float x)
  {
    EnsureBounds();
    return x < _minX ? _minX : (x > _maxX ? _maxX : x);
  }

  private static float ClampY(float y)
  {
    EnsureBounds();
    return y < _minY ? _minY : (y > _maxY ? _maxY : y);
  }

  private unit AcquireDummy(player owner, float x, float y, out bool temp)
  {
    var cx = ClampX(x);
    var cy = ClampY(y);
    if (!_inUse)
    {
      _inUse = true;
      temp = false;
      _unit.SetOwner(owner);
      _unit.X = cx;
      _unit.Y = cy;
      return _unit;
    }

    temp = true;
    // [SL] 0.83.2: a flying dummy created over unflyable ground (cliffs, the sea) is moved off -- put it back
    var extra = unit.Create(owner, DummyCasterManager.UnitTypeId, cx, cy, 0);
    extra.X = cx;
    extra.Y = cy;
    return extra;
  }

  private void ReleaseDummy(unit dummy, int abilId, bool temp)
  {
    dummy.RemoveAbility(abilId);
    if (temp)
    {
      dummy.SafeDisposeDeferred();
    }
    else
    {
      _inUse = false;
    }
  }

  /// <summary>
  /// Casts specified ability from the specified object at the specified target.
  /// </summary>
  public void CastUnit(unit caster, int abilId, int orderId, int level, unit target, DummyCastOriginType originType)
  {
    var originPoint = originType == DummyCastOriginType.Caster ? caster.GetPosition() : target.GetPosition();
    var owningPlayer = caster.Owner;
    var dummy = AcquireDummy(owningPlayer, originPoint.X, originPoint.Y, out var temp);
    try
    {
      dummy.AddAbility(abilId);
      dummy.SetAbilityLevel(abilId, level);

      if (originType == DummyCastOriginType.Caster)
      {
        dummy.FacePosition(target.GetPosition());
      }

      dummy.IssueOrder(orderId, target);
    }
    finally
    {
      ReleaseDummy(dummy, abilId, temp);
    }
  }

  /// <summary>
  /// Casts the specified spell at the caster's position with no target.
  /// </summary>
  public void CastNoTarget(unit caster, int abilId, int orderId, int level)
  {
    var owningPlayer = caster.Owner;
    var dummy = AcquireDummy(owningPlayer, caster.X, caster.Y, out var temp);
    try
    {
      dummy.AddAbility(abilId);
      dummy.SetAbilityLevel(abilId, level);
      dummy.IssueOrder(orderId);
    }
    finally
    {
      ReleaseDummy(dummy, abilId, temp);
    }
  }

  /// <summary>
  /// Sets the facing angle of the internal dummy unit before casting a spell.
  /// Useful for directional abilities such as cone attacks, where the dummy's
  /// facing determines the direction of the effect.
  /// </summary>
  public void SetFacing(float angle)
  {
    _unit.SetFacing(angle);
  }

  /// <summary>
  /// Casts the specified spell from the specified point.
  /// </summary>
  public void CastPoint(player whichPlayer, int abilId, int orderId, int level, Point target)
  {
    var dummy = AcquireDummy(whichPlayer, target.X, target.Y, out var temp);
    try
    {
      dummy.AddAbility(abilId);
      dummy.SetAbilityLevel(abilId, level);
      dummy.IssueOrder(orderId, ClampX(target.X), ClampY(target.Y));
    }
    finally
    {
      ReleaseDummy(dummy, abilId, temp);
    }
  }

  public void CastPointFromCaster(unit caster, int abilId, int orderId, int level, float x, float y)
  {
    var whichPlayer = caster.Owner;
    var dummy = AcquireDummy(whichPlayer, caster.X, caster.Y, out var temp);
    try
    {
      dummy.AddAbility(abilId);
      dummy.SetAbilityLevel(abilId, level);
      var tx = ClampX(x);
      var ty = ClampY(y);
      dummy.FacePosition(new Point(tx, ty));
      dummy.IssueOrder(orderId, tx, ty);
    }
    finally
    {
      ReleaseDummy(dummy, abilId, temp);
    }
  }

}
