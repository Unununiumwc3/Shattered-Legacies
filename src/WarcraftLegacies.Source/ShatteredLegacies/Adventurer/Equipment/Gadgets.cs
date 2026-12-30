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
    private static Dictionary<string, int> _barAbilByEquip;
    private static Dictionary<int, string> _equipByBarAbil;
    private static HashSet<string> _trinketEquips;
    private static int _shownEAbil;
    private static int _shownDAbil;
    internal static int LastEquippedGearId;
    private static AiRepeat _cloakTask;

    internal static void EnsureBarMaps()
    {
      if (_barAbilByEquip != null)
      {
        return;
      }

      _barAbilByEquip = new Dictionary<string, int>();
      _equipByBarAbil = new Dictionary<int, string>();
      _trinketEquips = new HashSet<string> { "IZ1m", "IZ1n", "IZ1o", "IZ1p", "IZ1q", "IZ1r", "IZ1s", "eslo", "efoa", "etbs" };
      var eqs = new[] { "IZ1k", "IZ1m", "IZ1n", "IZ1o", "IZ1p", "IZ1q", "IZ1r", "IZ1s", "IZ1u", "IZ1v", "IZ1w", "IZ1x", "eslo", "efoa", "etbs" };
      var suf = new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "a", "b", "d", "e", "f" };
      for (var i = 0; i < eqs.Length; i++)
      {
        var aid = FourCC("AZ7" + suf[i]);
        _barAbilByEquip[eqs[i]] = aid;
        _equipByBarAbil[aid] = eqs[i];
      }
    }

    internal static bool IsProxyItem(int itemId) => false;

    internal static bool IsCommandBarAbility(int abilId)
    {
      EnsureBarMaps();
      return _equipByBarAbil.ContainsKey(abilId);
    }

    internal static bool IsProxyAbility(int abilId) => IsCommandBarAbility(abilId);

    internal static void OnProxyAbilityCast(unit hero, int abilId) => OnCommandBarCast(hero, abilId);

    internal static void OnCommandBarCast(unit hero, int abilId)
    {
      EnsureBarMaps();
      if (_equipByBarAbil.TryGetValue(abilId, out var eqStr))
      {
        ActivateGadget(EquipCatalog.GetByStr(eqStr));
      }
    }

    internal static void NoteGearEquipped(int itemId)
    {
      var def = EquipCatalog.Get(itemId);
      if (def != null && def.HasActive)
      {
        LastEquippedGearId = itemId;
      }
    }

    internal static int CurrentEAbilityId() => _shownEAbil;
    internal static int CurrentDAbilityId() => _shownDAbil;

    // 0.89.5: All active 3.0 gear & trinkets share the single D (1, 1) command-bar slot (E is now Steel Trap).
    // If two active items are worn, the most recently equipped item holds D (both remain usable from League Office too).
    internal static void SyncCommandBar(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero) || !HeroBag.IsPatch3)
      {
        return;
      }

      EnsureBarMaps();
      EquipCatalog.EnsureLoaded();
      var wantD = 0;
      var firstActive = 0;

      for (var i = 0; i < Loadout.EquippedItemIds.Length; i++)
      {
        var id = Loadout.EquippedItemIds[i];
        var d = EquipCatalog.Get(id);
        if (d == null || !d.HasActive)
        {
          continue;
        }

        if (!_barAbilByEquip.TryGetValue(d.IdStr, out var aid))
        {
          continue;
        }

        if (firstActive == 0) firstActive = aid;
        if (id == LastEquippedGearId) wantD = aid;
      }

      if (wantD == 0)
      {
        wantD = firstActive;
      }

      foreach (var kv in _equipByBarAbil)
      {
        var aid = kv.Key;
        if (aid != wantD && GetUnitAbilityLevel(hero, aid) > 0)
        {
          UnitRemoveAbility(hero, aid);
        }
      }

      if (wantD != 0 && GetUnitAbilityLevel(hero, wantD) <= 0)
      {
        UnitAddAbility(hero, wantD);
      }

      _shownEAbil = 0;
      _shownDAbil = wantD;
    }

    internal static void SyncBagProxies(unit hero) => SyncCommandBar(hero);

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
      Tell.NoteBrann("Cloak of Shadows turned " + I2S(hidden) + " allied unit(s) invisible for 45 s.");
      return hidden;
    }

    // 0.89.5: Cloak of Shadows turns ALL other nearby allied units invisible (including heroes & soldiers), NEVER Brann, NEVER structures.
    internal static bool IsCloakEligible(unit u)
    {
      if (u == null || !AdventurerUtil.IsAlive(u) || u == AdventurerState.Hero)
      {
        return false;
      }

      if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
      {
        return false;
      }

      var pid = GetPlayerId(GetOwningPlayer(u));
      if (pid < 0 || pid >= 24 || IsUnitEnemy(u, AdventurerState.Owner))
      {
        return false;
      }

      return true;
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
          EnsureBarMaps();
          if (_barAbilByEquip.TryGetValue(def.IdStr, out var paid))
          {
            AdventurerUtil.Defer("brann gadget cd refund", () =>
            {
              if (AdventurerUtil.IsAlive(hero)) BlzEndUnitAbilityCooldown(hero, paid);
            });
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
        var det = CreateUnit(AdventurerState.Owner, AdventurerConfig.MarkerUnitId, hx, hy, 270f);
        if (det != null)
        {
          UnitAddAbility(det, FourCC("Aloc"));
          UnitAddAbility(det, FourCC("Adt1"));
          SetUnitScale(det, 0.01f, 0.01f, 0.01f);
          SetUnitVertexColor(det, 255, 255, 255, 0);
        }

        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Flare\\FlareCaster.mdl", hx, hy));
        AdventurerUtil.After(12f, "brann flare end", () =>
        {
          FogModifierStop(fm);
          DestroyFogModifier(fm);
          if (det != null && GetUnitTypeId(det) != 0)
          {
            RemoveUnit(det);
          }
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
        // Lantern of the Deep: heals Brann & Watcher(s) 25% HP
        var max = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
        var next = GetUnitState(hero, UNIT_STATE_LIFE) + max * 0.25f;
        SetUnitState(hero, UNIT_STATE_LIFE, next < max ? next : max);
        HealWatcherPct(AdventurerState.WatcherUnit, 0.25f);
        HealWatcherPct(AdventurerState.WatcherUnit2, 0.25f);
      }
      else if (def.IdStr == "IZ1m")
      {
        // Flash Powder trinket (1.25 s): enemies within 250 cannot attack
        Dazzle(Near(hx, hy, 250f), 1.25f);
        DestroyEffect(AddSpecialEffect("war3mapImported\\WhiteChakraExplosion.mdx", hx, hy));
      }
      else if (def.IdStr == "IZ1n")
      {
        // Gnomish Net: the nearest enemy within 600 that is no hero stands still for 2.5 s
        var prey = Nearest(Near(hx, hy, 600f), hx, hy);
        if (prey == null)
        {
          _cooldownUntil[def.IdStr] = 0f;
          EnsureBarMaps();
          if (_barAbilByEquip.TryGetValue(def.IdStr, out var netAid))
          {
            AdventurerUtil.Defer("brann net cd refund", () =>
            {
              if (AdventurerUtil.IsAlive(hero)) BlzEndUnitAbilityCooldown(hero, netAid);
            });
          }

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
        // Purging Torch: burns every harmful effect off him and off the Watcher(s)
        UnitRemoveBuffs(hero, false, true);
        CleanseWatcher(AdventurerState.WatcherUnit);
        CleanseWatcher(AdventurerState.WatcherUnit2);

        DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Human\\InnerFire\\InnerFireTarget.mdl", hero, "origin"));
      }
      else if (def.IdStr == "eslo")
      {
        // Lich Orb (Dalaran Direct Active): 320 AoE Frost Nova burst + 3 s chill
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\FrostNova\\FrostNovaTarget.mdl", hx, hy));
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, hx, hy, 320f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (AdventurerUtil.IsAlive(u) && IsUnitEnemy(u, AdventurerState.Owner) && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !BlzIsUnitInvulnerable(u))
          {
            UnitDamageTarget(hero, u, 160f, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
            SlowDown(u, 0.7f, 3.0f);
          }
        }

        DestroyGroup(g);
      }
      else if (def.IdStr == "efoa")
      {
        // Flame of Al'ar (Silvermoon Direct Active): 380 AoE phoenix fire wave burst
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl", hx, hy));
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, hx, hy, 380f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (AdventurerUtil.IsAlive(u) && IsUnitEnemy(u, AdventurerState.Owner) && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !BlzIsUnitInvulnerable(u))
          {
            UnitDamageTarget(hero, u, 200f, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_FIRE, WEAPON_TYPE_WHOKNOWS);
            DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Other\\BreathOfFire\\BreathOfFireDamage.mdl", u, "chest"));
          }
        }

        DestroyGroup(g);
      }
      else if (def.IdStr == "etbs")
      {
        // Bottled Storm (Area 52 Direct Active): Chain Lightning across up to 5 enemies within 500
        var hit = 0;
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, hx, hy, 500f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null && hit < 5)
        {
          GroupRemoveUnit(g, u);
          if (AdventurerUtil.IsAlive(u) && IsUnitEnemy(u, AdventurerState.Owner) && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !BlzIsUnitInvulnerable(u))
          {
            hit++;
            UnitDamageTarget(hero, u, 175f, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_LIGHTNING, WEAPON_TYPE_WHOKNOWS);
            var bolt = AddLightning("CLPB", true, hx, hy, GetUnitX(u), GetUnitY(u));
            DestroyEffect(AddSpecialEffectTarget("Abilities\\Weapons\\Bolt\\BoltImpact.mdl", u, "chest"));
            AdventurerUtil.After(0.45f, "brann storm bolt", () => DestroyLightning(bolt));
          }
        }

        DestroyGroup(g);
      }
    }

    private static void HealWatcherPct(unit w, float pct)
    {
      if (!AdventurerUtil.IsAlive(w)) return;
      var wMax = GetUnitState(w, UNIT_STATE_MAX_LIFE);
      var wNext = GetUnitState(w, UNIT_STATE_LIFE) + wMax * pct;
      SetUnitState(w, UNIT_STATE_LIFE, wNext < wMax ? wNext : wMax);
    }

    private static void CleanseWatcher(unit w)
    {
      if (AdventurerUtil.IsAlive(w))
      {
        UnitRemoveBuffsEx(w, false, true, true, true, false, false, false);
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
    private static HashSet<unit> _rooted = new();

    private static void SlowDown(unit u, float factor, float seconds)
    {
      if (u == AdventurerState.Hero && EquipEffects.SlowImmune())
      {
        return;
      }

      var root = factor <= 0f;
      if (root)
      {
        if (!_rooted.Add(u))
        {
          return;
        }

        SetUnitPropWindow(u, 0f); // cannot turn or walk, can still fight
        AdventurerUtil.After(seconds, "brann root", () =>
        {
          _rooted.Remove(u);
          if (AdventurerUtil.IsAlive(u))
          {
            SetUnitPropWindow(u, GetUnitDefaultPropWindow(u));
          }
        });
        return;
      }

      if (!_slowed.Add(u))
      {
        return;
      }

      var cur = GetUnitMoveSpeed(u);
      var delta = cur * (1f - factor);
      SetUnitMoveSpeed(u, cur - delta);

      AdventurerUtil.After(seconds, "brann slow", () =>
      {
        _slowed.Remove(u);
        if (AdventurerUtil.IsAlive(u))
        {
          SetUnitMoveSpeed(u, GetUnitMoveSpeed(u) + delta);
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
