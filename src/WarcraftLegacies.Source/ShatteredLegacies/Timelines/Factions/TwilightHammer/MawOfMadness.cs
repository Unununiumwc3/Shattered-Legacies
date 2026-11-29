using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer
{
  /// <summary>
  /// §4.2 Twilight's Hammer — The Maw of Madness: living defensive structure beneath the Twilight Highlands
  /// threatening the approach to Grim Batol up to its pass gate with an autocast telegraphed tentacle eruption.
  /// </summary>
  internal static class MawOfMadness
  {
    private const float MawX = 18850f;
    private const float MawY = -1750f;
    private const float Range = 1400f;
    private const float Cooldown = 14f;
    private const float WarnDelay = 2.0f;
    private const float ImpactRadius = 180f;
    private const float ImpactDamage = 75f;
    private const float TentacleDuration = 18f;

    private static readonly int MawUnitId = FourCC("nZw9");
    private static readonly int TentacleUnitId = FourCC("n04E");
    private static readonly int TimedLifeBuff = FourCC("BTLF");

    private static unit _maw;
    private static float _cd;

    internal static void Setup(player twilightPlayer)
    {
      if (_maw != null)
      {
        return;
      }

      _maw = CreateUnit(twilightPlayer, MawUnitId, MawX, MawY, 225f);
      var t = CreateTimer();
      TimerStart(t, 1f, true, () => AiApi.Safe("maw of madness", () => Tick(twilightPlayer)));
    }

    private static void Tick(player owner)
    {
      if (_maw == null || GetUnitTypeId(_maw) == 0 || GetUnitState(_maw, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      if (_cd > 0f)
      {
        _cd -= 1f;
        return;
      }

      // Find an enemy combat unit within approach range (prefer clustered targets)
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, MawX, MawY, Range, null);
      unit best = null;
      var bestCluster = 0;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitHidden(u) || !IsUnitEnemy(u, owner))
        {
          continue;
        }

        var c = CountNearbyEnemies(GetUnitX(u), GetUnitY(u), owner);
        if (c > bestCluster)
        {
          bestCluster = c;
          best = u;
        }
      }

      DestroyGroup(g);
      if (best == null)
      {
        return;
      }

      _cd = Cooldown;
      var tx = GetUnitX(best);
      var ty = GetUnitY(best);
      LaunchTentacle(owner, tx, ty);
    }

    private static int CountNearbyEnemies(float x, float y, player owner)
    {
      var count = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, ImpactRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && IsUnitEnemy(u, owner))
        {
          count++;
        }
      }

      DestroyGroup(g);
      return count;
    }

    private static void LaunchTentacle(player owner, float tx, float ty)
    {
      // Visible dark launch + ground impact warning marker so attentive players can dodge
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\DeathCoil\\DeathCoilSpecialArt.mdl", MawX, MawY));
      var warn = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl", tx, ty);

      var delay = CreateTimer();
      TimerStart(delay, WarnDelay, false, () =>
      {
        DestroyTimer(delay);
        DestroyEffect(warn);
        AiApi.Safe("maw tentacle erupt", () =>
        {
          if (_maw == null || GetUnitState(_maw, UNIT_STATE_LIFE) <= 0.405f)
          {
            return;
          }

          DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", tx, ty));
          var g = CreateGroup();
          GroupEnumUnitsInRange(g, tx, ty, ImpactRadius, null);
          unit u;
          while ((u = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, u);
            if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
                && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && IsUnitEnemy(u, owner))
            {
              UnitDamageTarget(_maw, u, ImpactDamage, false, false, ATTACK_TYPE_MAGIC, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
            }
          }
          DestroyGroup(g);

          var tentacle = CreateUnit(owner, TentacleUnitId, tx, ty, 270f);
          UnitApplyTimedLife(tentacle, TimedLifeBuff, TentacleDuration);
        });
      });
    }
  }
}
