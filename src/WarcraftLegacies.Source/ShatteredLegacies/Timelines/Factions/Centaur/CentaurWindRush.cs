using System.Collections.Generic;
using MacroTools.Spells;
using WarcraftLegacies.Source.Ai;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Centaur
{
  // Gale Winds (AZl6, Channel-based) for the Centaur Shaman (nZl5): boosts nearby allied non-structure units'
  // movement speed by 30% for 10 seconds, stacking cleanly with Bloodlust (ACbl) and Endurance Aura (AZl0).
  internal sealed class CentaurWindRush : Spell
  {
    internal const int AbilityId = 1096444982; // AZl6

    private const float Radius = 600f;
    private const float Duration = 10f;
    private const float SpeedMultiplier = 1.30f;
    private const float TickEvery = 0.25f;
    private const string CastEffect = @"Abilities\Spells\NightElf\Cyclone\CycloneTarget.mdl";
    private const string BuffEffect = @"Abilities\Spells\Other\Tornado\TornadoElementalSmall.mdl";

    internal sealed class Entry
    {
      internal unit Unit;
      internal effect Effect;
      internal float Remaining;
    }

    internal static List<Entry> Active = new();
    private static timer _tickTimer;

    internal CentaurWindRush(int id) : base(id)
    {
    }

    public override void OnCast(unit caster, unit target, Point targetPoint)
    {
      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var owner = GetOwningPlayer(caster);
      DestroyEffect(AddSpecialEffect(CastEffect, cx, cy));

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, Radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        if (!(GetOwningPlayer(u) == owner || IsUnitAlly(u, owner)))
        {
          continue;
        }

        if (IsUnitType(u, UNIT_TYPE_STRUCTURE) || GetUnitDefaultMoveSpeed(u) <= 1f)
        {
          continue;
        }

        Apply(u);
      }

      DestroyGroup(g);
      EnsureTimer();
    }

    private static void Apply(unit u)
    {
      var boosted = GetUnitDefaultMoveSpeed(u) * SpeedMultiplier;
      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Unit == u)
        {
          Active[i].Remaining = Duration;
          SetUnitMoveSpeed(u, boosted);
          return;
        }
      }

      SetUnitMoveSpeed(u, boosted);
      var fx = AddSpecialEffectTarget(BuffEffect, u, "overhead");
      Active.Add(new Entry
      {
        Unit = u,
        Effect = fx,
        Remaining = Duration,
      });
    }

    private static void EnsureTimer()
    {
      if (_tickTimer != null)
      {
        return;
      }

      _tickTimer = CreateTimer();
      TimerStart(_tickTimer, TickEvery, true, () => AiApi.Safe("centaur gale winds", Tick));
    }

    private static void Tick()
    {
      for (var i = Active.Count - 1; i >= 0; i--)
      {
        var e = Active[i];
        e.Remaining -= TickEvery;
        var alive = e.Unit != null && GetUnitTypeId(e.Unit) != 0 && GetUnitState(e.Unit, UNIT_STATE_LIFE) > 0.405f;
        if (!alive || e.Remaining <= 0f)
        {
          if (e.Effect != null)
          {
            DestroyEffect(e.Effect);
          }

          if (e.Unit != null && GetUnitTypeId(e.Unit) != 0)
          {
            SetUnitMoveSpeed(e.Unit, GetUnitDefaultMoveSpeed(e.Unit));
          }

          Active.RemoveAt(i);
        }
      }
    }
  }
}
