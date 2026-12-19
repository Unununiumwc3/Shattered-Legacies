using System.Collections.Generic;
using MacroTools.DummyCasters;
using MacroTools.Extensions;
using MacroTools.Spells;
using WarcraftLegacies.Source.Ai;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg
{
  internal static class NafienSpells
  {
    internal static readonly int AncestralTotemId = FourCC("AZu0");
    internal static readonly int BearsChargeId = FourCC("AZu1");
    internal static readonly int AvatarOfUrsocId = FourCC("AZu2");
    internal static readonly int TotemUnitId = FourCC("oZu3");
    internal static readonly int HealingAuraId = FourCC("AZu3");
    internal static readonly int ArmorAuraId = FourCC("AZu4");
    internal static readonly int SpeedAuraId = FourCC("AZu5");
    internal static readonly int ChargeStunId = FourCC("AZu6");
    internal static readonly int UrsocCleaveId = FourCC("AZu7");

    private static bool _registered;

    internal static void Setup()
    {
      if (_registered)
      {
        return;
      }

      _registered = true;
      SpellRegistry.Register(new AncestralTotemSpell(AncestralTotemId));
      SpellRegistry.Register(new BearsChargeSpell(BearsChargeId));
      SpellRegistry.Register(new AvatarOfUrsocSpell(AvatarOfUrsocId));
      SpellRegistry.Register(new SpreadingRootsSpell(Events.Objects0813.NafienRoots)); // 0.81.3
    }
  }

  /// <summary>
  /// Places an Ancestral Totem that heals nearby allies and adds armor/attack speed at higher levels.
  /// Only one totem exists per caster; recasting relocates/replaces it.
  /// </summary>
  internal sealed class AncestralTotemSpell : Spell
  {
    private static readonly Dictionary<unit, unit> _activeTotem = new();

    public AncestralTotemSpell(int id) : base(id)
    {
    }

    public override void OnCast(unit caster, unit target, Point targetPoint)
    {
      if (_activeTotem.TryGetValue(caster, out var prev) && prev != null && GetUnitTypeId(prev) != 0)
      {
        RemoveUnit(prev);
      }

      var level = GetAbilityLevel(caster);
      var ward = CreateUnit(GetOwningPlayer(caster), NafienSpells.TotemUnitId, targetPoint.X, targetPoint.Y, 270f);
      SetUnitAbilityLevel(ward, NafienSpells.HealingAuraId, level);
      if (level >= 2)
      {
        SetUnitAbilityLevel(ward, NafienSpells.ArmorAuraId, level);
      }
      else
      {
        UnitRemoveAbility(ward, NafienSpells.ArmorAuraId);
      }

      if (level >= 3)
      {
        SetUnitAbilityLevel(ward, NafienSpells.SpeedAuraId, level);
      }
      else
      {
        UnitRemoveAbility(ward, NafienSpells.SpeedAuraId);
      }

      UnitApplyTimedLife(ward, FourCC("BTLF"), 45f);
      DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Orc\FeralSpirit\feralspiritdone.mdl", targetPoint.X, targetPoint.Y));
      _activeTotem[caster] = ward;
    }
  }

  /// <summary>
  /// 0.81.3 (maintainer): Nafien's Entangling Roots also roots up to 4 random enemies within 450 of the target (a dummy
  /// casts the same spell, without cost, at the same level).
  /// </summary>
  internal sealed class SpreadingRootsSpell : Spell
  {
    private const float Radius = 450f;
    private const int Extra = 4;

    public SpreadingRootsSpell(int id) : base(id)
    {
    }

    public override void OnCast(unit caster, unit target, Point targetPoint)
    {
      if (target == null)
      {
        return;
      }

      var level = GetAbilityLevel(caster);
      var owner = GetOwningPlayer(caster);
      var pool = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, GetUnitX(target), GetUnitY(target), Radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (u == target || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) || IsUnitType(u, UNIT_TYPE_FLYING) || !IsUnitEnemy(u, owner)
            || !IsUnitVisible(u, owner))
        {
          continue;
        }

        pool.Add(u);
      }

      DestroyGroup(g);
      var dummy = DummyCasterManager.GetGlobalDummyCaster();
      for (var n = 0; n < Extra && pool.Count > 0; n++)
      {
        var k = GetRandomInt(0, pool.Count - 1);
        var victim = pool[k];
        pool.RemoveAt(k);
        dummy.CastUnit(caster, Events.Objects0813.NafienRootsDummy, ORDER_ENTANGLING_ROOTS, level, victim,
          DummyCastOriginType.Target);
      }
    }
  }

  /// <summary>
  /// Rushes forward toward the target point (respecting terrain pathing), damaging and stunning enemies on impact.
  /// </summary>
  internal sealed class BearsChargeSpell : Spell
  {
    private const float MaxDist = 650f;
    private const float Step = 32f;
    private const float ImpactRadius = 250f;

    public BearsChargeSpell(int id) : base(id)
    {
    }

    public override void OnCast(unit caster, unit target, Point targetPoint)
    {
      var level = GetAbilityLevel(caster);
      var sx = GetUnitX(caster);
      var sy = GetUnitY(caster);
      var dx = targetPoint.X - sx;
      var dy = targetPoint.Y - sy;
      var dist = SquareRoot(dx * dx + dy * dy);
      if (dist > MaxDist)
      {
        dist = MaxDist;
      }

      var ex = sx;
      var ey = sy;
      var cliff = GetTerrainCliffLevel(sx, sy);
      if (dist > 1f)
      {
        var ux = dx / SquareRoot(dx * dx + dy * dy);
        var uy = dy / SquareRoot(dx * dx + dy * dy);
        for (var d = Step; d <= dist; d += Step)
        {
          var nx = sx + ux * d;
          var ny = sy + uy * d;
          // 0.91.0: walkable AND on the caster's cliff level -- a walkable spot on a hill left Nafien stranded there
          if (IsTerrainPathable(nx, ny, PATHING_TYPE_WALKABILITY) || GetTerrainCliffLevel(nx, ny) != cliff)
          {
            break;
          }
          ex = nx;
          ey = ny;
        }
      }

      SetUnitPosition(caster, ex, ey);
      DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Orc\WarStomp\WarStompCaster.mdl", ex, ey));

      var owner = GetOwningPlayer(caster);
      var dmg = 80f + (level - 1) * 50f;
      var dummy = DummyCasterManager.GetGlobalDummyCaster();
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, ex, ey, ImpactRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) || !IsUnitEnemy(u, owner))
        {
          continue;
        }

        UnitDamageTarget(caster, u, dmg, false, false, ATTACK_TYPE_NORMAL, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
        // 0.85.6: AZu6 is based on ACtb (order "creepthunderbolt"), not firebolt.
        dummy.CastUnit(caster, NafienSpells.ChargeStunId, ORDER_CREEP_THUNDERBOLT, level, u, DummyCastOriginType.Target);
      }

      DestroyGroup(g);
    }
  }

  /// <summary>
  /// Adds Ursoc's Cleaving Attack for the duration of Avatar of Ursoc (60s) and removes it cleanly afterward.
  /// </summary>
  internal sealed class AvatarOfUrsocSpell : Spell
  {
    private const float Duration = 60f;

    public AvatarOfUrsocSpell(int id) : base(id)
    {
    }

    public override void OnCast(unit caster, unit target, Point targetPoint)
    {
      var level = GetAbilityLevel(caster);
      UnitAddAbility(caster, NafienSpells.UrsocCleaveId);
      SetUnitAbilityLevel(caster, NafienSpells.UrsocCleaveId, level);
      var t = CreateTimer();
      TimerStart(t, Duration, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("ursoc cleave end", () =>
        {
          if (GetUnitTypeId(caster) != 0)
          {
            UnitRemoveAbility(caster, NafienSpells.UrsocCleaveId);
          }
        });
      });
    }
  }
}
