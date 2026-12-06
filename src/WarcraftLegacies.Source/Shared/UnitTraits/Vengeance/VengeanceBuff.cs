using WCSharp.Buffs;
using WCSharp.Events;

namespace WarcraftLegacies.Source.Shared.UnitTraits.Vengeance;

/// <summary>
/// The unit becomes a Spirit of Vengeance when this is applied, healing for an amount and gaining bonus damage.
/// If the unit attacks some number of times before the buff expires, it revives.
/// Otherwise, it dies.
/// </summary>
public sealed class VengeanceBuff : PassiveBuff
{
  /// <summary>
  /// Initializes a new instance of the <see cref="VengeanceBuff"/> class.
  /// </summary>
  public VengeanceBuff(unit caster, unit target) : base(caster, target)
  {
  }

  /// <summary>
  /// How much to heal the caster whey exit the vengeance form.
  /// </summary>
  public float Heal { private get; init; }

  /// <summary>
  /// How much extra damage the vengeance form has.
  /// </summary>
  public int BonusDamage { private get; init; }

  /// <summary>
  /// The effect when the vengeance form is exited ans the hero is revived.
  /// </summary>
  public string? ReviveEffect { private get; init; }

  /// <summary>
  /// How many hits the hero needs to make to revive out of the vengeance form.
  /// </summary>
  public int HitsReviveThreshold { private get; init; }

  /// <summary>
  /// The unit type ID of the vengeance form.
  /// </summary>
  public int AlternateFormId { private get; init; }

  /// <summary>
  ///   The unit type ID of the unit before it was transformed.
  /// </summary>
  private int OriginalFormId { get; set; }

  /// <summary>
  ///   How many times this unit has struck any other unit since gaining Vengeance.
  /// </summary>
  private int HitsDone { get; set; }

  private void OnInflictsDamage()
  {
    // [SL] Filter UnitTypeEvent to this buff's Target only.
    if (@event.DamageSource != Target)
    {
      return;
    }

    var isAttackerAlliedToVictim = @event.DamageSource.Owner.GetAlliance(@event.Unit.Owner, alliancetype.Passive);
    if (!@event.IsAttack || isAttackerAlliedToVictim)
    {
      return;
    }

    HitsDone++;
    if (HitsDone >= HitsReviveThreshold)
    {
      Active = false;
    }
  }

  /// <inheritdoc />
  public override void OnApply()
  {
    OriginalFormId = Target.UnitType;
    // [SL] Defer BlzSetUnitSkin out of synchronous EVENT_PLAYER_UNIT_DAMAGED (WC3 Reforged crash/deadlock vector).
    var target = Target;
    var altForm = AlternateFormId;
    timer.Create().Start(0f, false, () =>
    {
      if (Active && target != null && GetUnitTypeId(target) != 0 && target.Alive)
      {
        target.Skin = altForm;
      }

      @event.ExpiredTimer.Dispose();
    });
    if (!string.IsNullOrEmpty(ReviveEffect))
    {
      effect.Create(ReviveEffect, Target.X, Target.Y).Dispose();
    }
    Target.Life = Heal;
    Target.AttackBaseDamage1 = Target.AttackBaseDamage1 + BonusDamage;
    PlayerUnitEvents.Register(UnitTypeEvent.Damaging, OnInflictsDamage, OriginalFormId);
  }

  /// <inheritdoc />
  public override void OnDispose()
  {
    Target.AttackBaseDamage1 = Target.AttackBaseDamage1 - BonusDamage;
    PlayerUnitEvents.Unregister(UnitTypeEvent.Damaging, OnInflictsDamage, OriginalFormId);
    var caster = Caster;
    var origForm = OriginalFormId;
    var revived = HitsDone >= HitsReviveThreshold;
    var fx = ReviveEffect;
    // [SL] Defer skin restore / kill out of Buff.OnDispose and never call BlzSetUnitSkin on dead/removed units.
    timer.Create().Start(0f, false, () =>
    {
      if (caster != null && GetUnitTypeId(caster) != 0 && caster.Alive)
      {
        caster.Skin = origForm;
        if (revived)
        {
          if (!string.IsNullOrEmpty(fx))
          {
            effect.Create(fx, caster.X, caster.Y).Dispose();
          }
        }
        else
        {
          caster.Kill();
        }
      }

      @event.ExpiredTimer.Dispose();
    });
  }
}
