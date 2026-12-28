using System.Collections.Generic;
using System.Linq;
using MacroTools.UnitTraits;
using MacroTools.Utils;

namespace WarcraftLegacies.Source.Shared.UnitTraits;

/// <summary>
///   Prevents the unit from casting abilities that aren't within range of a player-controlled hero.
/// </summary>
public sealed class InfiniteInfluence : UnitTrait, IEffectOnSpellCast
{
  // [SL] (0.89.0): optional vessel units (e.g. corrupted Brann during a Whisper window) that count as Old God cast anchors
  public static List<unit> ExtraVessels = new();

  /// <summary>
  /// How near a player-controlled hero the caster has to be.
  /// </summary>
  public required float Radius { get; init; }

  public void OnSpellCast()
  {
    var triggerUnit = @event.Unit;
    if (!IsWithinRangeOfAnyHero(triggerUnit.Owner, @event.SpellTargetX, @event.SpellTargetY))
    {
      triggerUnit.IssueOrder(ORDER_STOP);
    }
  }

  private bool IsWithinRangeOfAnyHero(player caster, float x, float y)
  {
    if (GlobalGroup.EnumUnitsInRange(x, y, Radius).Any(u => IsAlliedHero(caster, u)))
    {
      return true;
    }

    for (var i = 0; i < ExtraVessels.Count; i++)
    {
      var v = ExtraVessels[i];
      if (v != null && GetUnitTypeId(v) != 0 && GetUnitState(v, UNIT_STATE_LIFE) > 0.405f)
      {
        var dx = GetUnitX(v) - x;
        var dy = GetUnitY(v) - y;
        if (dx * dx + dy * dy <= Radius * Radius)
        {
          return true;
        }
      }
    }

    return false;
  }

  private static bool IsAlliedHero(player caster, unit whichUnit)
  {
    return whichUnit.IsUnitType(unittype.Hero) && whichUnit.Owner == caster && whichUnit.Alive;
  }
}
