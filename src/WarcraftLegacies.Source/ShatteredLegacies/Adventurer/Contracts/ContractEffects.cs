using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.1: the effects contracts have on the map. Every one of them takes itself back after its time.
  internal static class ContractEffects
  {
    private const int MaxUnits = 80; // per effect: these are touches on a battle, not on a whole faction

    // TH-3: structures of this player near this point take 25% less damage (read by DamageRules)
    internal static player ShieldOwner;
    internal static float ShieldX;
    internal static float ShieldY;
    internal const float ShieldRadius = 1200f;
    internal const float ShieldFactor = 0.75f;

    private static HashSet<unit> _weak = new();
    private static HashSet<unit> _noRegen = new();
    private static HashSet<unit> _silenced = new();

    internal static bool IsShielded(unit u)
    {
      return ShieldOwner != null && IsUnitType(u, UNIT_TYPE_STRUCTURE) && GetOwningPlayer(u) == ShieldOwner
             && AdventurerUtil.DistSq(GetUnitX(u), GetUnitY(u), ShieldX, ShieldY) <= ShieldRadius * ShieldRadius;
    }

    internal static void Reveal(player p, float x, float y, float radius, float seconds)
    {
      var fm = CreateFogModifierRadius(p, FOG_OF_WAR_VISIBLE, x, y, radius, true, false);
      FogModifierStart(fm);
      AdventurerUtil.After(seconds, "contract vision", () =>
      {
        FogModifierStop(fm);
        DestroyFogModifier(fm);
      });
    }

    internal static void RevealHome(player viewer, player seen, float seconds)
    {
      if (ContractSites.HomeOf(seen, out var x, out var y))
      {
        Reveal(viewer, x, y, 1800f, seconds);
        if (GetLocalPlayer() == viewer)
        {
          PingMinimap(x, y, 6f);
        }
      }
    }

    internal static void GiveUnits(player p, int typeId, float x, float y, int count, float timedLife)
    {
      for (var i = 0; i < count; i++)
      {
        var a = i * 0.7853982f;
        var u = CreateUnit(p, typeId, x + 110f * Cos(a), y + 110f * Sin(a), 270f);
        if (timedLife > 0f)
        {
          UnitApplyTimedLife(u, AdventurerConfig.TimedLifeBuffId, timedLife);
        }
      }
    }

    internal static void LowerDamage(unit u, float factor, float seconds)
    {
      if (!AdventurerUtil.IsAlive(u) || !_weak.Add(u))
      {
        return;
      }

      var full = BlzGetUnitBaseDamage(u, 0);
      BlzSetUnitBaseDamage(u, R2I(full * factor), 0);
      AdventurerUtil.After(seconds, "contract weak", () =>
      {
        _weak.Remove(u);
        if (AdventurerUtil.IsAlive(u))
        {
          BlzSetUnitBaseDamage(u, full, 0);
        }
      });
    }

    // the fighters of `side` (by `wanted`) around a point neither heal by themselves nor -- with slow -- march at full speed
    internal static int StarveArmy(float x, float y, float radius, float seconds, bool slow, System.Func<player, bool> wanted)
    {
      var n = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (n < MaxUnits && AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
            && GetPlayerId(GetOwningPlayer(u)) < 24 && wanted(GetOwningPlayer(u)) && _noRegen.Add(u))
        {
          n++;
          Starve(u, seconds, slow);
        }
      }

      DestroyGroup(g);
      return n;
    }

    private static void Starve(unit u, float seconds, bool slow)
    {
      var regen = BlzGetUnitRealField(u, UNIT_RF_HIT_POINTS_REGENERATION_RATE);
      BlzSetUnitRealField(u, UNIT_RF_HIT_POINTS_REGENERATION_RATE, 0f);
      var speed = GetUnitMoveSpeed(u);
      var slowed = slow && speed > 60f;
      if (slowed)
      {
        SetUnitMoveSpeed(u, speed * 0.9f);
      }

      AdventurerUtil.After(seconds, "contract starve", () =>
      {
        _noRegen.Remove(u);
        if (AdventurerUtil.IsAlive(u))
        {
          BlzSetUnitRealField(u, UNIT_RF_HIT_POINTS_REGENERATION_RATE, regen);
          if (slowed)
          {
            SetUnitMoveSpeed(u, GetUnitDefaultMoveSpeed(u));
          }
        }
      });
    }

    // the tower of a control point holds its fire
    internal static bool SilenceTower(ControlPoint cp, float seconds)
    {
      var tower = cp?.Defender;
      if (!AdventurerUtil.IsAlive(tower) || !_silenced.Add(tower))
      {
        return false;
      }

      BlzSetUnitWeaponBooleanField(tower, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
      SetUnitVertexColor(tower, 120, 120, 120, 255);
      AdventurerUtil.After(seconds, "contract tower", () =>
      {
        _silenced.Remove(tower);
        if (AdventurerUtil.IsAlive(tower))
        {
          BlzSetUnitWeaponBooleanField(tower, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
          SetUnitVertexColor(tower, 255, 255, 255, 255);
        }
      });
      return true;
    }

    internal static void RaiseControl(player p, float perTurn, int turns)
    {
      var left = turns;
      AiRepeat rep = null;
      rep = AiApi.Every("brann ore survey", 60f, () =>
      {
        var cps = p.GetPlayerData().ControlPoints;
        for (var i = 0; i < cps.Count; i++)
        {
          if (cps[i].UseControlLevels)
          {
            cps[i].ControlLevel += perTurn;
          }
        }

        left--;
        if (left <= 0)
        {
          rep?.Stop();
        }
      });
    }

    internal static void ResetForTest()
    {
      ShieldOwner = null;
      _weak.Clear();
      _noRegen.Clear();
      _silenced.Clear();
    }
  }
}
