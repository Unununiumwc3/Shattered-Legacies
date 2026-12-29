using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.0: Active gadgets & classic Cloak of Shadows.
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
    private static HashSet<BossEncounter> _clawUsedOnBoss = new();
    private static Dictionary<string, int> _proxyItemByEquip;
    private static Dictionary<string, int> _proxyAbilByEquip;
    private static Dictionary<int, string> _equipByProxyAbil;
    private static HashSet<int> _allProxyItems;
    private static AiRepeat _cloakTask;

    internal static void EnsureProxyMaps()
    {
      if (_proxyItemByEquip != null)
      {
        return;
      }

      _proxyItemByEquip = new Dictionary<string, int>();
      _proxyAbilByEquip = new Dictionary<string, int>();
      _equipByProxyAbil = new Dictionary<int, string>();
      _allProxyItems = new HashSet<int>();
      var eqs = new[] { "IZ1k", "IZ1m", "IZ1n", "IZ1o", "IZ1p", "IZ1q", "IZ1r", "IZ1s", "IZ1u", "IZ1v", "IZ1w", "IZ1x" };
      var suf = new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "a", "b" };
      for (var i = 0; i < eqs.Length; i++)
      {
        var iid = FourCC("IZ7" + suf[i]);
        var aid = FourCC("AZ7" + suf[i]);
        _proxyItemByEquip[eqs[i]] = iid;
        _proxyAbilByEquip[eqs[i]] = aid;
        _equipByProxyAbil[aid] = eqs[i];
        _allProxyItems.Add(iid);
      }
    }

    internal static bool IsProxyItem(int itemId)
    {
      EnsureProxyMaps();
      return _allProxyItems.Contains(itemId);
    }

    internal static bool IsProxyAbility(int abilId)
    {
      EnsureProxyMaps();
      return _equipByProxyAbil.ContainsKey(abilId);
    }

    internal static void OnProxyAbilityCast(unit hero, int abilId)
    {
      EnsureProxyMaps();
      if (_equipByProxyAbil.TryGetValue(abilId, out var eqStr))
      {
        ActivateGadget(EquipCatalog.GetByStr(eqStr));
      }
    }

    // Section 9 & User Decision #2: each worn active trinket/gear places a usable proxy item in Brann's classic bag
    internal static void SyncBagProxies(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero) || !HeroBag.IsPatch3)
      {
        return;
      }

      EnsureProxyMaps();
      EquipCatalog.EnsureLoaded();
      var wanted = new HashSet<int>();
      for (var i = 0; i < Loadout.EquippedItemIds.Length; i++)
      {
        var d = EquipCatalog.Get(Loadout.EquippedItemIds[i]);
        if (d != null && d.HasActive && _proxyItemByEquip.TryGetValue(d.IdStr, out var pid))
        {
          wanted.Add(pid);
        }
      }

      // Remove stale proxy items
      var present = new HashSet<int>();
      for (var s = 0; s < 6; s++)
      {
        var it = UnitItemInSlot(hero, s);
        if (it == null) continue;
        var tid = GetItemTypeId(it);
        if (!_allProxyItems.Contains(tid)) continue;
        if (!wanted.Contains(tid) || present.Contains(tid))
        {
          RemoveItem(it);
        }
        else
        {
          present.Add(tid);
        }
      }

      // Add missing proxy items for worn active equipment
      for (var i = 0; i < Loadout.EquippedItemIds.Length; i++)
      {
        var d = EquipCatalog.Get(Loadout.EquippedItemIds[i]);
        if (d != null && d.HasActive && _proxyItemByEquip.TryGetValue(d.IdStr, out var pid) && !present.Contains(pid))
        {
          var added = UnitAddItemById(hero, pid);
          if (added != null)
          {
            SetItemDroppable(added, false);
            SetItemPawnable(added, false);
            present.Add(pid);
          }
        }
      }
    }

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

    // 0.89.2: the two buttons of the League Office (at most two items with an active ability can be worn)
    private static EquipCatalog.EquipDef Worn(int n)
    {
      if (!HeroBag.IsPatch3)
      {
        return null;
      }

      EquipCatalog.EnsureLoaded();
      for (var i = 0; i < Loadout.EquippedItemIds.Length; i++)
      {
        var d = EquipCatalog.Get(Loadout.EquippedItemIds[i]);
        if (d != null && d.HasActive)
        {
          if (n == 0)
          {
            return d;
          }

          n--;
        }
      }

      return null;
    }

    internal static string NameOf(int n)
    {
      var d = Worn(n);
      return d == null ? "" : d.Name;
    }

    internal static string StateOf(int n)
    {
      var d = Worn(n);
      if (d == null)
      {
        return "";
      }

      var cd = RemainingCooldown(d.IdStr);
      return "Uses the item Brann wears.|n|n" + (cd > 0 ? "|cffff4040Ready in " + I2S(cd) + " s.|r" : "|cff80ff80Ready.|r");
    }

    internal static void Use(int n) => ActivateGadget(Worn(n));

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

      var remCd = RemainingCooldown(def.IdStr);
      if (remCd > 0)
      {
        AdventurerUtil.FloatError(hero, "Ready in " + I2S(remCd) + " s");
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
        // Titan Key / Claw of Ironaya: removes 1 Break Bar pip on nearest active boss within 700; no boss near = no cooldown!
        BossEncounter targetBoss = null;
        for (var i = 0; i < BossFrame.Active.Count; i++)
        {
          var b = BossFrame.Active[i];
          if (b.Alive && AdventurerUtil.DistSq(hx, hy, GetUnitX(b.Unit), GetUnitY(b.Unit)) <= 700f * 700f)
          {
            targetBoss = b;
            break;
          }
        }

        if (targetBoss == null || (def.IdStr == "IZ1k" && _clawUsedOnBoss.Contains(targetBoss)))
        {
          _cooldownUntil[def.IdStr] = 0f;
          EnsureProxyMaps();
          if (_proxyAbilByEquip.TryGetValue(def.IdStr, out var paid))
          {
            BlzEndUnitAbilityCooldown(hero, paid);
          }

          AdventurerUtil.FloatError(hero, targetBoss == null ? "No boss nearby" : "Already used on this boss");
          return;
        }

        if (def.IdStr == "IZ1k")
        {
          _clawUsedOnBoss.Add(targetBoss);
        }

        BossFrame.OnBreakPip(targetBoss.Unit, true);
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
        // Stoneform Charm: 3.5 s with half the damage (DamageRules) and no attack
        StoneformActive = true;
        BlzSetUnitWeaponBooleanField(hero, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
        AdventurerUtil.After(3.5f, "brann stoneform end", () =>
        {
          StoneformActive = false;
          if (GetUnitTypeId(hero) != 0) // also when he fell meanwhile: he comes back with this body
          {
            BlzSetUnitWeaponBooleanField(hero, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
          }
        });
      }
      else if (def.IdStr == "IZ1v")
      {
        // Battering Boots: dash 350 forward along facing
        var ang = GetUnitFacing(hero) * 0.01745329f;
        var reach = 0f; // as far as the ground carries him, never into a wall
        while (reach < 350f && !IsTerrainPathable(hx + (reach + 50f) * Cos(ang), hy + (reach + 50f) * Sin(ang), PATHING_TYPE_WALKABILITY))
        {
          reach += 50f;
        }

        SetUnitPosition(hero, hx + reach * Cos(ang), hy + reach * Sin(ang));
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
        var w = AdventurerState.WatcherUnit;
        if (AdventurerUtil.IsAlive(w))
        {
          var wMax = GetUnitState(w, UNIT_STATE_MAX_LIFE);
          var wNext = GetUnitState(w, UNIT_STATE_LIFE) + wMax * 0.25f;
          SetUnitState(w, UNIT_STATE_LIFE, wNext < wMax ? wNext : wMax);
        }
      }
      else if (def.IdStr == "IZ1m")
      {
        // Flash Powder: enemies within 250 cannot attack for 1.25 s
        Dazzle(Near(hx, hy, 250f), 1.25f);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Flare\\FlareCaster.mdl", hx, hy));
      }
      else if (def.IdStr == "IZ1n")
      {
        // Gnomish Net: the nearest enemy within 600 that is no hero stands still for 2.5 s
        var prey = Nearest(Near(hx, hy, 600f), hx, hy);
        if (prey == null)
        {
          _cooldownUntil[def.IdStr] = 0f;
          Tell.NoteBrann("No prey for the net within 600 (heroes tear it).");
          return;
        }

        SlowDown(prey, 0f, 2.5f);
        var net = AddSpecialEffectTarget("Abilities\\Spells\\Orc\\Ensnare\\ensnareTarget.mdl", prey, "origin");
        AdventurerUtil.After(2.5f, "brann net", () => DestroyEffect(net));
      }
      else if (def.IdStr == "IZ1s")
      {
        // Lucky Compass: the next Survey shows the exact spot
        CompassReady = true;
        Tell.NoteBrann("The needle is steady: your next Survey shows the exact spot.");
      }
      else if (def.IdStr == "IZ1x")
      {
        // Purging Torch: burns every harmful effect off him and off the Watcher
        UnitRemoveBuffs(hero, false, true);
        if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit))
        {
          UnitRemoveBuffsEx(AdventurerState.WatcherUnit, false, true, true, true, false, false, false); // not its timed life
        }

        DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Human\\InnerFire\\InnerFireTarget.mdl", hero, "origin"));
      }
    }

    internal static bool StoneformActive;
    internal static bool CompassReady; // read and used up by Survey

    // Frostbite Rounds (IZ1t, worn): his shots slow by 30% for 3 s
    internal static void OnBrannHit(unit target)
    {
      if (_frostId == 0)
      {
        _frostId = FourCC("IZ1t");
      }

      if (target == null || IsUnitType(target, UNIT_TYPE_STRUCTURE) || !HeroBag.IsPatch3)
      {
        return;
      }

      for (var i = 0; i < Loadout.EquippedItemIds.Length; i++)
      {
        if (Loadout.EquippedItemIds[i] == _frostId)
        {
          SlowDown(target, 0.7f, 3f);
          return;
        }
      }
    }

    private static int _frostId;
    private static HashSet<unit> _slowed = new();

    private static void SlowDown(unit u, float factor, float seconds)
    {
      if (!_slowed.Add(u))
      {
        return; // one at a time: the end gives back the normal speed
      }

      var root = factor <= 0f;
      if (root)
      {
        SetUnitPropWindow(u, 0f); // cannot turn or walk, can still fight
      }
      else
      {
        SetUnitMoveSpeed(u, GetUnitMoveSpeed(u) * factor);
      }

      AdventurerUtil.After(seconds, "brann slow", () =>
      {
        _slowed.Remove(u);
        if (AdventurerUtil.IsAlive(u))
        {
          if (root)
          {
            SetUnitPropWindow(u, GetUnitDefaultPropWindow(u));
          }
          else
          {
            SetUnitMoveSpeed(u, GetUnitDefaultMoveSpeed(u));
          }
        }
      });
    }

    private static void Dazzle(List<unit> targets, float seconds)
    {
      for (var i = 0; i < targets.Count; i++)
      {
        BlzSetUnitWeaponBooleanField(targets[i], UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
      }

      AdventurerUtil.After(seconds, "brann flash", () =>
      {
        for (var i = 0; i < targets.Count; i++)
        {
          if (GetUnitTypeId(targets[i]) != 0)
          {
            BlzSetUnitWeaponBooleanField(targets[i], UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
          }
        }
      });
    }

    // enemies around a point that carry a weapon (a unit without one must not get one afterwards)
    private static List<unit> Near(float x, float y, float radius)
    {
      var list = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && IsUnitEnemy(u, AdventurerState.Owner) && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
            && BlzGetUnitWeaponBooleanField(u, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0) && !BlzIsUnitInvulnerable(u))
        {
          list.Add(u);
        }
      }

      DestroyGroup(g);
      return list;
    }

    private static unit Nearest(List<unit> list, float x, float y)
    {
      unit best = null;
      var bestDist = 1e14f;
      for (var i = 0; i < list.Count; i++)
      {
        var d = AdventurerUtil.DistSq(x, y, GetUnitX(list[i]), GetUnitY(list[i]));
        if (!IsUnitType(list[i], UNIT_TYPE_HERO) && d < bestDist)
        {
          bestDist = d;
          best = list[i];
        }
      }

      return best;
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
