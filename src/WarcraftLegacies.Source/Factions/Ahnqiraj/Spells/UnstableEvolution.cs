using System;
using MacroTools.Extensions;
using MacroTools.Spells;
using MacroTools.Utils;
using WarcraftLegacies.Source.Shared.Spells;
using WCSharp.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.Factions.Ahnqiraj.Spells;

public sealed class UnstableEvolution : Spell
{
  private readonly System.Collections.Generic.HashSet<unit> _empowered = new(); // [SL] Prevent repeated casts from shrinking AttackCooldown toward 0.

  public UnstableEvolution(int id) : base(id)
  {
  }

  public required float Radius { get; init; }
  public required float Duration { get; init; }
  public required string EffectTarget { get; init; }
  public required float EffectScaleTarget { get; init; }
  public required LeveledAbilityField<float> AttackDamageMultiplier { get; init; }
  public required LeveledAbilityField<float> AttackSpeedMultiplier { get; init; }
  public required LeveledAbilityField<float> MaxHealthMultiplier { get; init; }


  public override void OnCast(unit caster, unit target, Point targetPoint)
  {
    try
    {
      foreach (var unit in GlobalGroup.EnumUnitsInRange(targetPoint, Radius))
      {
        if (IsValidTarget(caster, unit))
        {
          EmpowerUnit(GetAbilityLevel(caster), unit);
        }
      }
    }
    catch (Exception ex)
    {
      Console.WriteLine($"Failed to cast {nameof(InspireMadness)}: {ex}");
    }
  }

  private bool IsValidTarget(unit caster, unit target)
  {
    return !target.IsUnitType(unittype.Structure) && !target.IsUnitType(unittype.Ancient) &&
           !target.IsUnitType(unittype.Mechanical) && !target.IsUnitType(unittype.Resistant) &&
           !target.IsUnitType(unittype.Hero) && target.Owner == caster.Owner && target.Alive
           && !target.IsInvulnerable &&
           !target.IsUnitType(unittype.Summoned) && !target.IsIllusion &&
           !_empowered.Contains(target);
  }

  private void EmpowerUnit(int level, unit target)
  {
    _empowered.Add(target);
    target.MultiplyBaseDamage(AttackDamageMultiplier.Base + AttackDamageMultiplier.PerLevel * level, 0);
    var cdMult = 1 / (AttackSpeedMultiplier.Base + AttackSpeedMultiplier.PerLevel * level);
    var nextCd = BlzGetUnitAttackCooldown(target, 0) * cdMult;
    BlzSetUnitAttackCooldown(target, nextCd < 0.25f ? 0.25f : nextCd, 0);

    target.MultiplyMaxHitpoints(MaxHealthMultiplier.Base + MaxHealthMultiplier.PerLevel * level);
    target.SetVertexColor(100, 255, 150);
    target.SetTimedLife(Duration);
    target.SetExploded(true);
    target.SetScale(1.1f, 1.1f, 1.1f);
    target.RemoveType(unittype.Summoned);

    if (target.UnitType == UNIT_U013_SUPER_MAJOR_CTHUN)
    {
      target.SetScale(0.6f, 0.6f, 0.6f);
    }

    effect effect = effect.Create(EffectTarget, target.X, target.Y);
    effect.Scale = EffectScaleTarget;
    effect.SetColor(0, 255, 0);
    EffectSystem.Add(effect);
  }

}
