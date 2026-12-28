using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.0: Active gadgets & classic Cloak of Shadows (BRANN_PLAN.md 10.4, EV-4).
  // Cloak of Shadows (AZjc on IZja classic item AND IZ1r 3.0 trinket): adds Apiv for 45 s to up to 6 friendly
  // non-combat units within 400 (never Brann, never heroes; removed if they attack or cast).
  internal static class Gadgets
  {
    private const float CloakRadius = 400f;
    private const float CloakDuration = 45f;
    private const int CloakMaxUnits = 6;

    private static int _apivId;
    private static Dictionary<string, float> _cooldownUntil = new();
    private static Dictionary<unit, float> _cloakedUntil = new();
    private static AiRepeat _cloakTask;

    internal static void Setup()
    {
      if (_cloakTask != null)
      {
        return;
      }

      _apivId = FourCC("Apiv");
      _cloakTask = AiApi.Every("brann cloak", 1f, TickCloakedUnits);
    }

    internal static void Stop()
    {
      ClearAllCloaks();
      _cloakTask?.Stop();
      _cloakTask = null;
    }

    // Called from BrannSpells when AZjc (classic Cloak of Shadows) is cast, or via IZ1r gadget menu.
    internal static int CastCloakOfShadows(unit caster)
    {
      if (caster == null || !AdventurerUtil.IsAlive(caster))
      {
        return 0;
      }

      if (_apivId == 0)
      {
        _apivId = FourCC("Apiv");
      }

      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var hidden = 0;

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, CloakRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null && hidden < CloakMaxUnits)
      {
        GroupRemoveUnit(g, u);
        if (!IsCloakEligible(u))
        {
          continue;
        }

        if (!_cloakedUntil.ContainsKey(u))
        {
          UnitAddAbility(u, _apivId);
        }

        _cloakedUntil[u] = AdventurerState.Clock + CloakDuration;
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\MirrorImage\\MirrorImageCaster.mdl", GetUnitX(u), GetUnitY(u)));
        hidden++;
      }

      DestroyGroup(g);
      Tell.NoteBrann("Cloak of Shadows hid " + I2S(hidden) + " non-combat unit(s) for 45 s.");
      return hidden;
    }

    internal static bool IsCloakEligible(unit u)
    {
      if (u == null || !AdventurerUtil.IsAlive(u) || u == AdventurerState.Hero)
      {
        return false;
      }

      if (IsUnitType(u, UNIT_TYPE_HERO) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
      {
        return false;
      }

      var pid = GetPlayerId(GetOwningPlayer(u));
      if (pid < 0 || pid >= 24 || IsUnitEnemy(u, AdventurerState.Owner))
      {
        return false;
      }

      // Non-combat units: mules, workers, companions (no weapon attack or Peon-type)
      return IsUnitType(u, UNIT_TYPE_PEON) || !BlzGetUnitWeaponBooleanField(u, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0);
    }

    internal static void OpenGadgetMenu()
    {
      var owner = AdventurerState.Owner;
      if (owner == null || !AdventurerState.IsHuman)
      {
        return;
      }

      EquipCatalog.EnsureLoaded();
      var actives = new List<EquipCatalog.EquipDef>();
      for (var i = 0; i < Loadout.EquippedItemIds.Length; i++)
      {
        var d = EquipCatalog.Get(Loadout.EquippedItemIds[i]);
        if (d != null && d.HasActive)
        {
          actives.Add(d);
        }
      }

      if (actives.Count == 0)
      {
        Tell.NoteBrann("No active gadgets or trinkets equipped.");
        return;
      }

      var labels = new List<string>();
      for (var i = 0; i < actives.Count; i++)
      {
        var d = actives[i];
        var cd = RemainingCooldown(d.IdStr);
        labels.Add(d.Name + (cd > 0 ? " (CD " + I2S(cd) + "s)" : " (Ready)"));
      }

      MenuDialog.Show(owner, "Active Gadgets & Trinkets", labels, idx =>
      {
        if (idx >= 0 && idx < actives.Count)
        {
          ActivateGadget(actives[idx]);
        }
      });
    }

    private static int RemainingCooldown(string idStr)
    {
      if (_cooldownUntil.TryGetValue(idStr, out var until) && until > AdventurerState.Clock)
      {
        return R2I(until - AdventurerState.Clock) + 1;
      }

      return 0;
    }

    private static void ActivateGadget(EquipCatalog.EquipDef def)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || def == null)
      {
        return;
      }

      if (RemainingCooldown(def.IdStr) > 0)
      {
        Tell.NoteBrann(def.Name + " is on cooldown.");
        return;
      }

      _cooldownUntil[def.IdStr] = AdventurerState.Clock + def.CooldownSec;
      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);

      if (def.IdStr == "IZ1r")
      {
        CastCloakOfShadows(hero);
      }
      else if (def.IdStr == "IZ1p" || def.IdStr == "IZ1k")
      {
        // Titan Key / Claw of Ironaya: removes 1 Break Bar pip on nearest active boss within 700
        for (var i = 0; i < BossFrame.Active.Count; i++)
        {
          var b = BossFrame.Active[i];
          if (b.Alive && AdventurerUtil.DistSq(hx, hy, GetUnitX(b.Unit), GetUnitY(b.Unit)) <= 700f * 700f)
          {
            BossFrame.OnBreakPip(b.Unit, true);
            break;
          }
        }
      }
      else if (def.IdStr == "IZ1q")
      {
        // Signal Flare: reveals 1100 with true sight for 12 s
        var fm = CreateFogModifierRadius(AdventurerState.Owner, FOG_OF_WAR_VISIBLE, hx, hy, 1100f, true, false);
        FogModifierStart(fm);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Flare\\FlareCaster.mdl", hx, hy));
        AdventurerUtil.After(12f, "brann flare end", () =>
        {
          FogModifierStop(fm);
          DestroyFogModifier(fm);
        });
      }
      else if (def.IdStr == "IZ1o")
      {
        // Stoneform Charm: brief defensive shelter (3.5 s invulnerable, paused attack)
        SetUnitInvulnerable(hero, true);
        BlzSetUnitWeaponBooleanField(hero, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
        AdventurerUtil.After(3.5f, "brann stoneform end", () =>
        {
          if (AdventurerUtil.IsAlive(hero))
          {
            SetUnitInvulnerable(hero, false);
            BlzSetUnitWeaponBooleanField(hero, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
          }
        });
      }
      else if (def.IdStr == "IZ1v")
      {
        // Battering Boots: dash 350 forward along facing
        var ang = GetUnitFacing(hero) * 0.01745329f;
        SetUnitPosition(hero, hx + 350f * Cos(ang), hy + 350f * Sin(ang));
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\Shockwave\\ShockwaveMissile.mdl", hx, hy));
      }
      else if (def.IdStr == "IZ1u")
      {
        // Flail of the Deep: 180 damage to creeps within 250 (no Break Bar pip)
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, hx, hy, 250f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (AdventurerUtil.IsAlive(u) && GetPlayerId(GetOwningPlayer(u)) >= 24 && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
          {
            UnitDamageTarget(hero, u, 180f, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
          }
        }

        DestroyGroup(g);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Thunderclap\\ThunderClapCaster.mdl", hx, hy));
      }
      else if (def.IdStr == "IZ1w")
      {
        // Lantern of the Deep: heals Brann & Watcher 25% HP
        var max = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
        var next = GetUnitState(hero, UNIT_STATE_LIFE) + max * 0.25f;
        SetUnitState(hero, UNIT_STATE_LIFE, next < max ? next : max);
      }
      else
      {
        Tell.NoteBrann("Activated " + def.Name + ".");
      }
    }

    private static void TickCloakedUnits()
    {
      if (_cloakedUntil.Count == 0)
      {
        return;
      }

      var keys = new List<unit>(_cloakedUntil.Keys);
      for (var i = 0; i < keys.Count; i++)
      {
        var u = keys[i];
        var exp = _cloakedUntil[u];
        if (!AdventurerUtil.IsAlive(u) || AdventurerState.Clock >= exp)
        {
          if (AdventurerUtil.IsAlive(u))
          {
            UnitRemoveAbility(u, _apivId);
          }

          _cloakedUntil.Remove(u);
        }
      }
    }

    private static void ClearAllCloaks()
    {
      var keys = new List<unit>(_cloakedUntil.Keys);
      for (var i = 0; i < keys.Count; i++)
      {
        if (AdventurerUtil.IsAlive(keys[i]))
        {
          UnitRemoveAbility(keys[i], _apivId);
        }
      }

      _cloakedUntil.Clear();
    }
  }
}
