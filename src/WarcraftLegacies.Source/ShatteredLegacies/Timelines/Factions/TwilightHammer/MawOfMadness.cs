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
    private const float MawX = 20032f;
    private const float MawY = -448f;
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
    private static AiRepeat _task;
    private static unit[] _enemyUnits = new unit[64];
    private static float[] _enemyX = new float[64];
    private static float[] _enemyY = new float[64];

    internal static void Setup(player twilightPlayer)
    {
      if (_maw != null)
      {
        return;
      }

      _maw = CreateUnit(twilightPlayer, MawUnitId, MawX, MawY, 294.09f);
      // The former Maw doodad stands on blocked terrain. Anchor its living replacement there.
      SetUnitX(_maw, MawX);
      SetUnitY(_maw, MawY);
      _task = AiApi.Every("maw of madness", 1f, () => Tick(twilightPlayer));
    }

    private static void Tick(player owner)
    {
      if (_maw == null || GetUnitTypeId(_maw) == 0 || GetUnitState(_maw, UNIT_STATE_LIFE) <= 0.405f)
      {
        _task?.Stop();
        return;
      }

      if (_cd > 0f)
      {
        _cd -= 1f;
        return;
      }

      // Single GroupEnumUnitsInRange + arithmetic pairwise cluster check (eliminates O(N^2) nested range enums).
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, MawX, MawY, Range, null);
      var n = 0;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitHidden(u) || !IsUnitEnemy(u, owner))
        {
          continue;
        }

        if (n >= _enemyUnits.Length)
        {
          var cap = _enemyUnits.Length * 2;
          var nu = new unit[cap];
          var nx = new float[cap];
          var ny = new float[cap];
          for (var k = 0; k < n; k++)
          {
            nu[k] = _enemyUnits[k];
            nx[k] = _enemyX[k];
            ny[k] = _enemyY[k];
          }

          _enemyUnits = nu;
          _enemyX = nx;
          _enemyY = ny;
        }

        _enemyUnits[n] = u;
        _enemyX[n] = GetUnitX(u);
        _enemyY[n] = GetUnitY(u);
        n++;
      }

      DestroyGroup(g);
      if (n == 0)
      {
        return;
      }

      var bestIdx = 0;
      var bestCluster = 0;
      var r2 = ImpactRadius * ImpactRadius;
      var maxCheck = n < 24 ? n : 24;
      for (var i = 0; i < maxCheck; i++)
      {
        var xi = _enemyX[i];
        var yi = _enemyY[i];
        var c = 0;
        for (var j = 0; j < n; j++)
        {
          var dx = _enemyX[j] - xi;
          var dy = _enemyY[j] - yi;
          if (dx * dx + dy * dy <= r2)
          {
            c++;
          }
        }

        if (c > bestCluster)
        {
          bestCluster = c;
          bestIdx = i;
        }
      }

      _cd = Cooldown;
      LaunchTentacle(owner, _enemyX[bestIdx], _enemyY[bestIdx]);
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
