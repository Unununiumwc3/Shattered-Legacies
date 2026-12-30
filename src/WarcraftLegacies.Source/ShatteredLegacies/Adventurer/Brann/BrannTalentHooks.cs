using System.Collections.Generic;
using MacroTools.DummyCasters;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.2: Stateful runtime hooks for Brann's combat & pet talents.
  // Scales cleanly across 3 target tiers (Boss > Creep > Player) so no effect is boss-only while keeping PvP balanced.
  internal static class BrannTalentHooks
  {
    private const int TierCreep = 0;
    private const int TierPlayer = 1;
    private const int TierBoss = 2;

    internal static bool ApplyingTalentBonusHit;

    // Crack the Shell 4th-shot counter
    private static unit _crackTarget;
    private static int _crackHits;

    // Rhythmic Volley (Flow State) consecutive-target stacks
    private static unit _volleyTarget;
    private static int _volleyStacks;
    private static bool _volleyVsPlayer;
    private static float _volleyExpiresAt;

    // Weak Point Savant: Q & W mark targets Exposed for 4 s
    private static Dictionary<unit, float> _exposedUntil = new();

    // Flash Powder [W]: Bosses hit deal 25% less damage for 3 s
    private static Dictionary<unit, float> _bossFlashedUntil = new();

    // Explorer's Resilience: Second Wind HoT & ICD
    private static float _secondWindReadyAt = -99f;
    private static float _secondWindEndsAt;
    private static float _secondWindHealPerTick;

    // Heightened Reflexes: dodge -> empowered free Q window
    private static float _empoweredQUntil;

    // Ancient Vigil (Bronzebeard's Bond): Bear Provoke pulse timer
    private static float _nextProvokeAt;

    // Bear Stout Brew HoT & Row-4 specialist periodic timers
    private static float _bearHealEndsAt;
    private static float _bearHealPerTick;
    private static float _nextGlibbHealAt;
    private static int _glibbPulseCount;
    private static float _nextClockSlowAt;

    // Field Flask active channel (breaks on taking damage)
    private static float _flaskEndsAt;
    private static float _flaskHealPerTick;
    private static float _flaskManaPerTick;

    private static AiRepeat _tickTask;

    internal static void Setup()
    {
      if (_tickTask != null)
      {
        return;
      }

      _tickTask = AiApi.Every("brann talent hooks", 0.5f, Tick);
    }

    internal static void Stop()
    {
      _tickTask?.Stop();
      _tickTask = null;
      ResetRuntimeState();
    }

    internal static void ResetRuntimeState()
    {
      _crackTarget = null;
      _crackHits = 0;
      _volleyTarget = null;
      _volleyStacks = 0;
      _volleyVsPlayer = false;
      _volleyExpiresAt = 0f;
      _exposedUntil.Clear();
      _bossFlashedUntil.Clear();
      _secondWindReadyAt = -99f;
      _secondWindEndsAt = 0f;
      _empoweredQUntil = 0f;
      _nextProvokeAt = 0f;
      _bearHealEndsAt = 0f;
      _nextGlibbHealAt = 0f;
      _glibbPulseCount = 0;
      _nextClockSlowAt = 0f;
      _flaskEndsAt = 0f;
    }

    internal static float VolleyAttackSpeedBonus()
    {
      if (_volleyStacks <= 0 || !BrannTalents.Has(BrannTalentDefs.RhythmicVolley))
      {
        return 0f;
      }

      return _volleyStacks * (_volleyVsPlayer ? 0.04f : 0.08f);
    }

    internal static bool HasEmpoweredQ() =>
      BrannTalents.Has(BrannTalentDefs.HeightenedReflexes) && AdventurerState.Clock < _empoweredQUntil;

    internal static void ConsumeEmpoweredQ()
    {
      _empoweredQUntil = 0f;
    }

    internal static void MarkExposed(unit target)
    {
      if (target != null && BrannTalents.Has(BrannTalentDefs.WeakPointSavant))
      {
        _exposedUntil[target] = AdventurerState.Clock + 4.0f;
      }
    }

    internal static void MarkBossFlashed(unit boss)
    {
      if (boss != null)
      {
        _bossFlashedUntil[boss] = AdventurerState.Clock + 3.0f;
      }
    }

    internal static float BossFlashedFactor(unit src)
    {
      if (src == null || _bossFlashedUntil.Count == 0)
      {
        return 1.0f;
      }

      if (_bossFlashedUntil.TryGetValue(src, out var until) && AdventurerState.Clock < until)
      {
        return 0.75f;
      }

      return 1.0f;
    }

    internal static bool HasAnyExposed() => _exposedUntil.Count > 0;

    internal static float ExposedDamageMult(unit target, bool targetIsPlayer)
    {
      if (target == null || _exposedUntil.Count == 0)
      {
        return 1f;
      }

      if (_exposedUntil.TryGetValue(target, out var until) && AdventurerState.Clock < until)
      {
        return targetIsPlayer ? 1.08f : 1.15f;
      }

      return 1f;
    }

    internal static void StartFieldFlask(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      item flask = null;
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == AdventurerConfig.FieldFlaskItemId)
        {
          flask = it;
          break;
        }
      }

      if (flask != null)
      {
        var charges = GetItemCharges(flask);
        if (charges <= 0)
        {
          if (AdventurerState.IsHuman)
          {
            AdventurerUtil.FloatError(hero, "Field Flask empty (refill at workshop)");
          }

          return;
        }

        SetItemCharges(flask, charges - 1);
      }

      // 10 s over 20 half-second ticks
      _flaskEndsAt = AdventurerState.Clock + 10.0f;
      _flaskHealPerTick = BrannTalents.FieldFlaskHealTotal() / 20f;
      _flaskManaPerTick = BrannTalents.FieldFlaskManaTotal() / 20f;
      DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Items\\AIre\\AIreTarget.mdl", hero, "origin"));
    }

    internal static void InterruptFieldFlask()
    {
      if (_flaskEndsAt > AdventurerState.Clock)
      {
        _flaskEndsAt = 0f;
        if (AdventurerState.IsHuman && AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          AdventurerUtil.FloatText(GetUnitX(AdventurerState.Hero), GetUnitY(AdventurerState.Hero),
            "Flask interrupted", 255, 160, 80, 1.4f);
        }
      }
    }

    // Pure multiplier computation for headless tests & DamageRules
    internal static float ComputeOutgoingTalentMultPure(bool isBoss, bool isPlayer, bool isStructure,
      bool hasCrack, bool hasVolley, int volleyStacks, bool hasMarksman, bool critRoll, bool isExposed)
    {
      if (isStructure)
      {
        return 1f;
      }

      var mult = 1f;
      if (hasCrack)
      {
        mult *= isBoss ? 1.40f : (isPlayer ? 1.08f : 1.15f);
      }

      if (hasVolley && volleyStacks > 0)
      {
        var per = isBoss ? 0.10f : (isPlayer ? 0.02f : 0.04f);
        mult *= 1f + volleyStacks * per;
      }

      if (hasMarksman && critRoll)
      {
        mult *= isBoss ? 2.75f : (isPlayer ? 1.35f : 2.0f);
      }

      if (isExposed)
      {
        mult *= isPlayer ? 1.08f : 1.15f;
      }

      return mult;
    }

    // Called from DamageRules when Brann hits a non-structure target. Returns extra damage multiplier, flat shatter bonus, and applies procs.
    internal static float OnBrannOutgoingHit(unit hero, unit dst, float baseDmg, bool isBoss, bool isPlayer,
      bool isStructure, bool isAttack, out float flatBonus)
    {
      flatBonus = 0f;
      if (isStructure)
      {
        return 1f;
      }

      var tier = isBoss ? TierBoss : (isPlayer ? TierPlayer : TierCreep);

      // Rain of Lead: attacks shave Q cooldown
      if (isAttack && BrannTalents.Has(BrannTalentDefs.RainOfLead))
      {
        var rem = BlzGetUnitAbilityCooldownRemaining(hero, AdventurerConfig.BlunderbussId);
        if (rem > 0.1f)
        {
          var shave = isPlayer ? 0.50f : 0.75f;
          var next = rem - shave;
          if (next <= 0.05f) BlzEndUnitAbilityCooldown(hero, AdventurerConfig.BlunderbussId);
          else BlzStartUnitAbilityCooldown(hero, AdventurerConfig.BlunderbussId, next);
        }
      }

      // Rhythmic Volley: consecutive attacks on same target build up to 5 stacks
      if (isAttack && BrannTalents.Has(BrannTalentDefs.RhythmicVolley))
      {
        if (dst == _volleyTarget && AdventurerState.Clock < _volleyExpiresAt)
        {
          if (_volleyStacks < 5) _volleyStacks++;
        }
        else
        {
          _volleyTarget = dst;
          _volleyStacks = 1;
        }

        _volleyVsPlayer = isPlayer;
        _volleyExpiresAt = AdventurerState.Clock + 5.0f;
        EquipEffects.Reapply(hero);
      }

      // Marksmanship: 20% Vital Shot crit on attacks
      var crit = isAttack && BrannTalents.Has(BrannTalentDefs.Marksmanship) && GetRandomInt(1, 100) <= 20;
      if (crit && AdventurerState.IsHuman)
      {
        AdventurerUtil.FloatText(GetUnitX(dst), GetUnitY(dst), isBoss ? "VITAL SHOT!" : "Crit!", 255, 190, 50, 1.3f);
      }

      var exposed = ExposedDamageMult(dst, isPlayer) > 1.001f;
      var mult = ComputeOutgoingTalentMultPure(isBoss, isPlayer, false,
        BrannTalents.Has(BrannTalentDefs.CrackTheShell),
        BrannTalents.Has(BrannTalentDefs.RhythmicVolley), _volleyStacks,
        BrannTalents.Has(BrannTalentDefs.Marksmanship), crit, exposed);

      // Crack the Shell 4th-attack shatter proc (folded into flatBonus instead of nested UnitDamageTarget inside DAMAGING)
      if (isAttack && BrannTalents.Has(BrannTalentDefs.CrackTheShell))
      {
        if (dst == _crackTarget)
        {
          _crackHits++;
        }
        else
        {
          _crackTarget = dst;
          _crackHits = 1;
        }

        if (_crackHits >= 4)
        {
          _crackHits = 0;
          var bonus = tier == TierBoss ? GetUnitState(dst, UNIT_STATE_MAX_LIFE) * 0.03f
            : (tier == TierCreep ? 90f : 45f);
          if (tier == TierBoss && bonus > 900f) bonus = 900f;
          flatBonus = bonus;
          DestroyEffect(AddSpecialEffect("Abilities\\Weapons\\Rifle\\RifleImpact.mdl", GetUnitX(dst), GetUnitY(dst)));
          if (AdventurerState.IsHuman)
          {
            AdventurerUtil.FloatText(GetUnitX(dst), GetUnitY(dst), "Shatter +" + I2S(R2I(bonus)), 255, 130, 60, 1.4f);
          }
        }
      }

      // Explorer's Resilience: lifesteal (12% Boss, 10% creep, 4% player)
      if (BrannTalents.Has(BrannTalentDefs.ExplorersResilience))
      {
        var pct = tier == TierBoss ? 0.12f : (tier == TierCreep ? 0.10f : 0.04f);
        var heal = (baseDmg * mult + flatBonus) * pct;
        if (heal > 0.5f && AdventurerUtil.IsAlive(hero))
        {
          var maxHp = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
          var next = GetUnitState(hero, UNIT_STATE_LIFE) + heal;
          SetUnitState(hero, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
        }
      }

      return mult;
    }

    // Explorer's Banner: allies standing inside Beacon light deal bonus damage (25% Boss, 10% creep, 6% player)
    internal static float AllyBannerOutgoingMult(unit attacker, unit target)
    {
      if (!BrannTalents.Has(BrannTalentDefs.ExplorersBanner) || attacker == null || target == null)
      {
        return 1f;
      }

      if (attacker == AdventurerState.Hero || IsUnitType(target, UNIT_TYPE_STRUCTURE))
      {
        return 1f;
      }

      if (!IsUnitAlly(attacker, AdventurerState.Owner) || !BrannSpells.IsInBeaconLight(GetUnitX(attacker), GetUnitY(attacker)))
      {
        return 1f;
      }

      if (BrannTalents.IsBossArmored(target)) return 1.25f;
      var ownerId = GetPlayerId(GetOwningPlayer(target));
      return ownerId >= 0 && ownerId < 24 ? 1.06f : 1.10f;
    }

    // Heightened Reflexes: 18% physical evasion -> sets dmg to 0 and empowers next Q for 5 s
    internal static bool TryDodgeIncoming(unit hero, bool isAttack)
    {
      if (!isAttack || !BrannTalents.Has(BrannTalentDefs.HeightenedReflexes))
      {
        return false;
      }

      if (GetRandomInt(1, 100) > 18)
      {
        return false;
      }

      _empoweredQUntil = AdventurerState.Clock + 5.0f;
      if (AdventurerState.IsHuman)
      {
        AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Dodge!", 120, 230, 255, 1.2f);
      }

      return true;
    }

    // Incoming mitigation & redirect on Brann (Dwarven Grit, Aegis of the Keepers, Second Wind trigger)
    internal static float OnBrannIncomingDamage(unit hero, unit src, float dmg, bool attackerIsPlayer)
    {
      var cur = dmg;

      // Dwarven Grit: -10% creep, -5% player (boss telegraphs/beams already scaled via BossTelegraphTakenFactor)
      if (BrannTalents.Has(BrannTalentDefs.DwarvenGrit) && !BossFrame.ApplyingTelegraphDamage)
      {
        var isBossSrc = BrannTalents.IsBossArmored(src);
        cur *= isBossSrc ? 0.85f : (attackerIsPlayer ? 0.95f : 0.90f);
      }

      // Aegis of the Keepers: redirect 35% to nearest living Watcher within 650
      if (BrannTalents.Has(BrannTalentDefs.AegisOfTheKeepers) && cur > 1f)
      {
        var w = NearestWatcherWithin(hero, 650f);
        if (w != null)
        {
          var share = cur * 0.35f;
          cur -= share;
          var wHp = GetUnitState(w, UNIT_STATE_LIFE) - share;
          if (wHp < 1f) wHp = 1f;
          SetUnitState(w, UNIT_STATE_LIFE, wHp);
        }
      }

      // Explorer's Resilience: Second Wind trigger below 40% HP (only if hit is non-lethal)
      if (BrannTalents.Has(BrannTalentDefs.ExplorersResilience) && AdventurerState.Clock >= _secondWindReadyAt)
      {
        var maxHp = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
        var remaining = GetUnitState(hero, UNIT_STATE_LIFE) - cur;
        if (maxHp > 0f && remaining > 0.405f && remaining / maxHp <= 0.40f)
        {
          _secondWindReadyAt = AdventurerState.Clock + 65.0f;
          _secondWindEndsAt = AdventurerState.Clock + 6.0f;
          _secondWindHealPerTick = (maxHp * 0.28f) / 12f; // 12 half-second ticks
          UnitRemoveBuffs(hero, false, true);
          DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl", hero, "origin"));
          if (AdventurerState.IsHuman)
          {
            AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Second Wind!", 100, 255, 140, 2.0f);
          }
        }
      }

      return cur;
    }

    // Runed Carapace: Watcher reflects melee damage (35% bosses/creeps, 15% players)
    internal static void OnWatcherDamaged(unit watcher, unit attacker, float dmg, bool isAttack)
    {
      if (!isAttack || !BrannTalents.Has(BrannTalentDefs.RunedCarapace) || attacker == null || !AdventurerUtil.IsAlive(attacker))
      {
        return;
      }

      if (IsUnitType(attacker, UNIT_TYPE_STRUCTURE))
      {
        return;
      }

      var distSq = AdventurerUtil.DistSq(GetUnitX(watcher), GetUnitY(watcher), GetUnitX(attacker), GetUnitY(attacker));
      if (distSq > 260f * 260f)
      {
        return; // melee reflect only
      }

      var attOwner = GetPlayerId(GetOwningPlayer(attacker));
      var isPlayer = attOwner >= 0 && attOwner < 24;
      var refl = dmg * (isPlayer ? 0.15f : 0.35f);
      if (BossFrame.IsBarOpen(attacker))
      {
        refl *= 0.10f;
      }

      if (refl > 1f)
      {
        AdventurerUtil.Defer("brann carapace reflect", () =>
        {
          if (!AdventurerUtil.IsAlive(watcher) || !AdventurerUtil.IsAlive(attacker))
          {
            return;
          }

          ApplyingTalentBonusHit = true;
          try
          {
            UnitDamageTarget(watcher, attacker, refl, false, false, ATTACK_TYPE_NORMAL, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
          }
          finally
          {
            ApplyingTalentBonusHit = false;
          }
        });
      }
    }

    // Aegis of the Keepers: Titan Pulse 20% max HP heal to Brann & nearby allies when a Watcher falls/expires
    internal static void OnWatcherRemoved(float x, float y)
    {
      if (!BrannTalents.Has(BrannTalentDefs.AegisOfTheKeepers) || AdventurerState.Owner == null)
      {
        return;
      }

      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl", x, y));
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, 550f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        if (u != AdventurerState.Hero && !IsUnitAlly(u, AdventurerState.Owner))
        {
          continue;
        }

        var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
        var next = GetUnitState(u, UNIT_STATE_LIFE) + maxHp * 0.20f;
        SetUnitState(u, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
      }

      DestroyGroup(g);
    }

    internal static bool IsWatcher(unit u) =>
      u != null && (u == AdventurerState.WatcherUnit || u == AdventurerState.WatcherUnit2);

    private static unit NearestWatcherWithin(unit hero, float radius)
    {
      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var r2 = radius * radius;
      unit best = null;
      var bestD = r2;
      var w1 = AdventurerState.WatcherUnit;
      if (AdventurerUtil.IsAlive(w1))
      {
        var d1 = AdventurerUtil.DistSq(hx, hy, GetUnitX(w1), GetUnitY(w1));
        if (d1 <= bestD) { best = w1; bestD = d1; }
      }

      var w2 = AdventurerState.WatcherUnit2;
      if (AdventurerUtil.IsAlive(w2))
      {
        var d2 = AdventurerUtil.DistSq(hx, hy, GetUnitX(w2), GetUnitY(w2));
        if (d2 <= bestD) { best = w2; }
      }

      return best;
    }

    private static void Tick()
    {
      if (!AdventurerState.Active)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      var now = AdventurerState.Clock;

      // Rhythmic Volley decay
      if (_volleyStacks > 0 && now >= _volleyExpiresAt)
      {
        _volleyStacks = 0;
        _volleyTarget = null;
        if (AdventurerUtil.IsAlive(hero))
        {
          EquipEffects.Reapply(hero);
        }
      }

      // Second Wind HoT tick
      if (now < _secondWindEndsAt && AdventurerUtil.IsAlive(hero))
      {
        var maxHp = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
        var next = GetUnitState(hero, UNIT_STATE_LIFE) + _secondWindHealPerTick;
        SetUnitState(hero, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
      }

      // Field Flask HoT tick
      if (now < _flaskEndsAt && AdventurerUtil.IsAlive(hero))
      {
        var maxHp = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
        var nextHp = GetUnitState(hero, UNIT_STATE_LIFE) + _flaskHealPerTick;
        SetUnitState(hero, UNIT_STATE_LIFE, nextHp < maxHp ? nextHp : maxHp);
        var maxMn = GetUnitState(hero, UNIT_STATE_MAX_MANA);
        var nextMn = GetUnitState(hero, UNIT_STATE_MANA) + _flaskManaPerTick;
        SetUnitState(hero, UNIT_STATE_MANA, nextMn < maxMn ? nextMn : maxMn);
      }

      // Ancient Vigil: Bear Provoke pulse every 8 s
      if (BrannTalents.Has(BrannTalentDefs.AncientVigil) && now >= _nextProvokeAt)
      {
        var f1 = PulseProvoke(AdventurerState.WatcherUnit);
        var f2 = AdventurerUtil.IsAlive(AdventurerState.WatcherUnit2)
                 && GetUnitTypeId(AdventurerState.WatcherUnit2) == AdventurerConfig.ClockworkUnitId
                 && PulseProvoke(AdventurerState.WatcherUnit2);
        if (f1 || f2)
        {
          _nextProvokeAt = now + 8.0f;
        }
      }

      // Bear Stout Brew HoT tick (20% max HP over 6 s = 12 half-second ticks)
      var bear = AdventurerState.WatcherUnit;
      if (AdventurerUtil.IsAlive(bear))
      {
        if (now < _bearHealEndsAt)
        {
          var bMax = GetUnitState(bear, UNIT_STATE_MAX_LIFE);
          var bNext = GetUnitState(bear, UNIT_STATE_LIFE) + _bearHealPerTick;
          SetUnitState(bear, UNIT_STATE_LIFE, bNext < bMax ? bNext : bMax);
        }
        else if (GetUnitState(bear, UNIT_STATE_LIFE) < GetUnitState(bear, UNIT_STATE_MAX_LIFE) * 0.55f
                 && BlzGetUnitAbilityCooldownRemaining(bear, AdventurerConfig.BearHealAbilId) <= 0.1f)
        {
          IssueImmediateOrder(bear, "barkskin");
        }
      }

      // Row-4 Specialist periodic abilities (Glibb Banana Balm every 3 s; Clockwork Static Field every 6 s)
      var spec = AdventurerState.WatcherUnit2;
      if (AdventurerUtil.IsAlive(spec))
      {
        var sType = GetUnitTypeId(spec);
        if (sType == AdventurerConfig.GlibbUnitId && now >= _nextGlibbHealAt)
        {
          _nextGlibbHealAt = now + 3.0f;
          _glibbPulseCount++;
          PulseGlibbHeal(spec, _glibbPulseCount % 3 == 0);
        }
        else if (sType == AdventurerConfig.ClockworkUnitId && now >= _nextClockSlowAt)
        {
          _nextClockSlowAt = now + 6.0f;
          PulseClockworkSlow(spec);
        }
      }

      // Cleanup expired Exposed & Boss Flash entries
      if (_exposedUntil.Count > 0)
      {
        var keys = new List<unit>(_exposedUntil.Keys);
        for (var i = 0; i < keys.Count; i++)
        {
          if (!AdventurerUtil.IsAlive(keys[i]) || now >= _exposedUntil[keys[i]])
          {
            _exposedUntil.Remove(keys[i]);
          }
        }
      }

      if (_bossFlashedUntil.Count > 0)
      {
        var fkeys = new List<unit>(_bossFlashedUntil.Keys);
        for (var i = 0; i < fkeys.Count; i++)
        {
          if (!AdventurerUtil.IsAlive(fkeys[i]) || now >= _bossFlashedUntil[fkeys[i]])
          {
            _bossFlashedUntil.Remove(fkeys[i]);
          }
        }
      }
    }

    private static bool PulseProvoke(unit watcher)
    {
      if (!AdventurerUtil.IsAlive(watcher))
      {
        return false;
      }

      var wx = GetUnitX(watcher);
      var wy = GetUnitY(watcher);
      var hitAny = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, wx, wy, 500f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || !IsUnitEnemy(u, AdventurerState.Owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var pid = GetPlayerId(GetOwningPlayer(u));
        if (pid >= 24)
        {
          // Force neutral creeps / bosses to focus the Watcher
          IssueTargetOrder(u, "attack", watcher);
          hitAny = true;
        }
      }

      DestroyGroup(g);
      if (hitAny)
      {
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\Taunt\\TauntCaster.mdl", wx, wy));
      }

      return hitAny;
    }

    internal static void StartBearHeal(unit bear)
    {
      if (!AdventurerUtil.IsAlive(bear))
      {
        return;
      }

      _bearHealEndsAt = AdventurerState.Clock + 6.0f;
      _bearHealPerTick = (GetUnitState(bear, UNIT_STATE_MAX_LIFE) * 0.20f) / 12f;
      DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Orc\\FeralSpirit\\feralspirittarget.mdl", bear, "origin"));
    }

    // Devilsaur melee attacks inflict Savage Rend (+15% PvE / +8% PvP damage taken for 4 s via _exposedUntil).
    internal static void OnCompanionHit(unit companion, unit target)
    {
      if (companion == null || target == null || GetUnitTypeId(companion) != AdventurerConfig.DevilsaurUnitId)
      {
        return;
      }

      _exposedUntil[target] = AdventurerState.Clock + 4.0f;
    }

    // Row-4 Specialist bonus effect triggered when Bronzebeard's Bear casts Bear Stomp.
    internal static void OnSpecialistStompBonus(unit spec)
    {
      if (!AdventurerUtil.IsAlive(spec))
      {
        return;
      }

      var sType = GetUnitTypeId(spec);
      var sx = GetUnitX(spec);
      var sy = GetUnitY(spec);
      if (sType == AdventurerConfig.DevilsaurUnitId)
      {
        // Primal Bite: bonus physical AoE burst around Devilsaur
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", sx, sy));
        var burst = BlzGetUnitBaseDamage(spec, 0) * 2.0f;
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, sx, sy, 280f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (!AdventurerUtil.IsAlive(u) || !IsUnitEnemy(u, AdventurerState.Owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
          {
            continue;
          }

          var pid = GetPlayerId(GetOwningPlayer(u));
          var dmg = pid >= 0 && pid < 24 ? burst * 0.5f : burst;
          ApplyingTalentBonusHit = true;
          try
          {
            UnitDamageTarget(spec, u, dmg, false, false, ATTACK_TYPE_NORMAL, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
          }
          finally
          {
            ApplyingTalentBonusHit = false;
          }
        }

        DestroyGroup(g);
      }
      else if (sType == AdventurerConfig.GlibbUnitId)
      {
        // Wild Cheer: instant 10% max HP burst heal to Brann & allies within 500
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl", sx, sy));
        HealAlliesAround(sx, sy, 500f, 0.10f, true);
      }
      else if (sType == AdventurerConfig.ClockworkUnitId)
      {
        // EMP Shock: extra creep stun + drains 75 mana in 350 AoE
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl", sx, sy));
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, sx, sy, 350f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (!AdventurerUtil.IsAlive(u) || !IsUnitEnemy(u, AdventurerState.Owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
          {
            continue;
          }

          var mn = GetUnitState(u, UNIT_STATE_MANA);
          if (mn > 0f)
          {
            SetUnitState(u, UNIT_STATE_MANA, mn > 75f ? mn - 75f : 0f);
          }

          if (GetPlayerId(GetOwningPlayer(u)) >= 24 && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE))
          {
            DummyCasterManager.GetGlobalDummyCaster().CastUnit(
              spec, AdventurerConfig.WatcherStunId, ORDER_CREEP_THUNDERBOLT, 1, u, DummyCastOriginType.Target);
          }
        }

        DestroyGroup(g);
      }
    }

    private static void PulseGlibbHeal(unit glibb, bool cleanse)
    {
      var gx = GetUnitX(glibb);
      var gy = GetUnitY(glibb);
      if (HealAlliesAround(gx, gy, 500f, 0.04f, cleanse))
      {
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\Tranquility\\TranquilityTarget.mdl", gx, gy));
      }
    }

    private static bool HealAlliesAround(float x, float y, float radius, float pct, bool cleanse)
    {
      var any = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        if (u != AdventurerState.Hero && !IsUnitAlly(u, AdventurerState.Owner))
        {
          continue;
        }

        var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
        var curHp = GetUnitState(u, UNIT_STATE_LIFE);
        if (curHp < maxHp - 1f)
        {
          var next = curHp + maxHp * pct;
          SetUnitState(u, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
          any = true;
        }

        if (cleanse && (u == AdventurerState.Hero || IsWatcher(u)))
        {
          UnitRemoveBuffs(u, false, true);
        }
      }

      DestroyGroup(g);
      return any;
    }

    private static void PulseClockworkSlow(unit clockwork)
    {
      var cx = GetUnitX(clockwork);
      var cy = GetUnitY(clockwork);
      var hit = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, 400f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (hit >= 6 || !AdventurerUtil.IsAlive(u) || !IsUnitEnemy(u, AdventurerState.Owner)
            || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE)
            || BrannTalents.IsBossArmored(u))
        {
          continue;
        }

        DummyCasterManager.GetGlobalDummyCaster().CastUnit(
          clockwork, AdventurerConfig.CompanionSlowId, ORDER_SLOW, 1, u, DummyCastOriginType.Target);
        hit++;
      }

      DestroyGroup(g);
      if (hit > 0)
      {
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\ManaFlare\\ManaFlareBoltImpact.mdl", cx, cy));
      }
    }
  }
}
