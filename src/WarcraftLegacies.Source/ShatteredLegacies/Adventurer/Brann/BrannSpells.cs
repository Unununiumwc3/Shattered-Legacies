using System.Collections.Generic;
using MacroTools.DummyCasters;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.0: Q Concussive Blunderbuss, W Expedition Beacon (+ Recall & Light of the League), R Awaken Titan Watcher (+ Slam),
  // D Survey dispatch, F Saddle Up dispatch.
  internal static class BrannSpells
  {
    private static trigger _castTrig;
    private static Dictionary<unit, float> _lastHitAt = new();
    private static bool _recalling;
    private static float _recallEndAt;
    private static bool _recallShown;
    private static bool _slamShown;
    private static bool _swapInit;
    private static float _beaconHealAccum;

    internal static void Setup()
    {
      if (_castTrig != null || AdventurerState.Owner == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      _castTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_castTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      TriggerAddAction(_castTrig, () => AiApi.Safe("brann spell", OnSpellEffect));
      InitSwapButtons();
      AiApi.Every("brann beacon", 0.5f, TickAll);
    }

    internal static void InitSwapButtons()
    {
      var hero = AdventurerState.Hero;
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      _recallShown = false;
      _slamShown = false;
      _swapInit = true;
      BlzUnitDisableAbility(hero, AdventurerConfig.BrannRecallAbilId, true, true);
      BlzUnitDisableAbility(hero, AdventurerConfig.BrannSlamAbilId, true, true);
      BlzUnitHideAbility(hero, AdventurerConfig.BeaconAbilId, false);
      BlzUnitHideAbility(hero, AdventurerConfig.WatcherAbilId, false);
    }

    // Correction A: AZj1/AZj3 are on cooldown while Beacon burns / Watcher lives, so hide them and show separate instant
    // abilities (AZjk Recall [W], AZjl Titan Slam [R]) in the same command slot with the same hotkey (NO key events!).
    // When W's cooldown expires, AZj1 returns so W places a new Beacon; Recall stays on the Beacon too.
    internal static void SyncSwapButtons()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (!_swapInit)
      {
        InitSwapButtons();
      }

      var wantRecall = AdventurerUtil.IsAlive(AdventurerState.BeaconUnit)
                       && BlzGetUnitAbilityCooldownRemaining(hero, AdventurerConfig.BeaconAbilId) > 0.1f;
      if (wantRecall != _recallShown)
      {
        _recallShown = wantRecall;
        BlzUnitHideAbility(hero, AdventurerConfig.BeaconAbilId, wantRecall);
        BlzUnitDisableAbility(hero, AdventurerConfig.BrannRecallAbilId, !wantRecall, !wantRecall);
      }

      var wantSlam = AdventurerUtil.IsAlive(AdventurerState.WatcherUnit) && !AdventurerState.WatcherSlamUsed;
      if (wantSlam != _slamShown)
      {
        _slamShown = wantSlam;
        BlzUnitHideAbility(hero, AdventurerConfig.WatcherAbilId, wantSlam);
        BlzUnitDisableAbility(hero, AdventurerConfig.BrannSlamAbilId, !wantSlam, !wantSlam);
      }
    }

    private static void TickAll()
    {
      SyncSwapButtons();
      _beaconHealAccum += 0.5f;
      if (_beaconHealAccum >= 1.0f)
      {
        _beaconHealAccum = 0f;
        TickBeacon();
      }
    }

    internal static float LastHeroHit = -1f; // the clock of the last hit on him: it sets every channel back (MarkSet)

    // The last-hit times are only needed while a Beacon heals. 0.89.0 kept every unit of the map that was ever hit, for the
    // whole game, also with a bot in the slot.
    internal static bool WatchesHealing => AdventurerState.BeaconUnit != null;

    internal static void NoteUnitDamaged(unit u)
    {
      if (u != null)
      {
        if (WatchesHealing)
        {
          _lastHitAt[u] = AdventurerState.Clock;
        }

        if (u == AdventurerState.Hero)
        {
          LastHeroHit = AdventurerState.Clock;
          Loadout.NoteCombat();
          if (_recalling)
          {
            _recalling = false;
            BrannAnim.StopChannel("recall");
            if (AdventurerState.IsHuman)
            {
              DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 5, "|cffff6600Beacon Recall interrupted by damage.|r");
            }
          }
        }
      }
    }

    internal static bool IsInBeaconLight(float x, float y)
    {
      var b = AdventurerState.BeaconUnit;
      if (!AdventurerUtil.IsAlive(b) || AdventurerState.BeaconLevel <= 0)
      {
        return false;
      }

      var idx = AdventurerState.BeaconLevel - 1;
      if (idx >= AdventurerConfig.BeaconRadius.Length)
      {
        idx = AdventurerConfig.BeaconRadius.Length - 1;
      }

      var r = AdventurerConfig.BeaconRadius[idx];
      return AdventurerUtil.DistSq(x, y, GetUnitX(b), GetUnitY(b)) <= r * r;
    }

    private static void OnSpellEffect()
    {
      var abil = GetSpellAbilityId();
      var caster = GetTriggerUnit();
      if (caster == null)
      {
        return;
      }

      if (caster == AdventurerState.Hero && abil != AdventurerConfig.SaddleUpId && abil != AdventurerConfig.SurveyAbilId)
      {
        SaddleUp.Dismount();
      }

      if (abil == AdventurerConfig.BlunderbussId)
      {
        OnBlunderbuss(caster, GetSpellTargetUnit());
      }
      else if (abil == AdventurerConfig.BeaconAbilId)
      {
        OnPlaceBeacon(caster, GetSpellTargetX(), GetSpellTargetY());
      }
      else if (abil == AdventurerConfig.BeaconRecallId)
      {
        OnBeaconRecall(caster);
      }
      else if (abil == AdventurerConfig.BrannRecallAbilId)
      {
        OnBeaconRecall(AdventurerState.BeaconUnit);
      }
      else if (abil == AdventurerConfig.WatcherAbilId)
      {
        OnAwakenWatcher(caster, GetSpellTargetX(), GetSpellTargetY());
      }
      else if (abil == AdventurerConfig.WatcherSlamId)
      {
        OnWatcherSlam(caster);
      }
      else if (abil == AdventurerConfig.BrannSlamAbilId)
      {
        OnWatcherSlam(AdventurerState.WatcherUnit);
      }
      else if (abil == AdventurerConfig.SurveyAbilId)
      {
        Survey.Cast(caster);
      }
      else if (abil == AdventurerConfig.SaddleUpId)
      {
        SaddleUp.Cast(caster);
      }
      else if (abil == AdventurerConfig.LandGryphonId)
      {
        SaddleUp.TryLandGryphon(caster);
      }
      else if (abil == AdventurerConfig.CloakActiveId)
      {
        Gadgets.CastCloakOfShadows(caster);
      }
      else if (Gadgets.IsProxyAbility(abil))
      {
        Gadgets.OnProxyAbilityCast(caster, abil);
      }
    }

    private static void OnBlunderbuss(unit caster, unit target)
    {
      if (target == null || !AdventurerUtil.IsAlive(target))
      {
        return;
      }

      var lvl = GetUnitAbilityLevel(caster, AdventurerConfig.BlunderbussId);
      if (lvl < 1)
      {
        lvl = 1;
      }

      if (lvl > AdventurerConfig.BlunderbussDamage.Length)
      {
        lvl = AdventurerConfig.BlunderbussDamage.Length;
      }

      float dmg = AdventurerConfig.BlunderbussDamage[lvl - 1];
      UnitDamageTarget(caster, target, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      DestroyEffect(AddSpecialEffect("Abilities\\Weapons\\Rifle\\RifleImpact.mdl", GetUnitX(target), GetUnitY(target)));

      if (AdventurerUtil.IsAlive(target) && !IsUnitType(target, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(target))
      {
        var stunLvl = IsUnitType(target, UNIT_TYPE_HERO) ? 2 : 1;
        DummyCasterManager.GetGlobalDummyCaster().CastUnit(
          caster, AdventurerConfig.BlunderbussStunId, ORDER_CREEP_THUNDERBOLT, stunLvl, target, DummyCastOriginType.Target);
      }

      // Notify active dig site, Shoot contract targets, Sjonnir forges, & boss Break Bar / Weak Point
      Dig.OnBreakPip(target);
      var hitShoot = Contracts.MarkSet.OnBlunderbussHit(target) || BossesStop3.OnForgeHit(target);
      var hitBoss = BossFrame.OnBreakPip(target, true);

      // Section 5 & 7: during Shoot work, Sjonnir forges, or an open Break Bar, Q recharges in 2.5 s and costs no mana
      if (hitShoot || hitBoss || Contracts.MarkSet.HasActiveShootNear(caster)
          || BossesStop3.HasActiveForgeNear(caster) || BossFrame.HasOpenBarNear(caster))
      {
        BlzStartUnitAbilityCooldown(caster, AdventurerConfig.BlunderbussId, 2.5f);
        var mana = GetUnitState(caster, UNIT_STATE_MANA) + 50f;
        var maxMana = GetUnitState(caster, UNIT_STATE_MAX_MANA);
        SetUnitState(caster, UNIT_STATE_MANA, mana < maxMana ? mana : maxMana);
      }
    }

    private static void OnPlaceBeacon(unit caster, float x, float y)
    {
      var lvl = GetUnitAbilityLevel(caster, AdventurerConfig.BeaconAbilId);
      if (lvl < 1)
      {
        lvl = 1;
      }

      if (lvl > AdventurerConfig.BeaconDuration.Length)
      {
        lvl = AdventurerConfig.BeaconDuration.Length;
      }

      if (AdventurerUtil.IsAlive(AdventurerState.BeaconUnit))
      {
        RemoveUnit(AdventurerState.BeaconUnit);
      }

      var b = CreateUnit(AdventurerState.Owner, AdventurerConfig.BeaconUnitId, x, y, 270f);
      var dur = AdventurerConfig.BeaconDuration[lvl - 1];
      UnitApplyTimedLife(b, AdventurerConfig.TimedLifeBuffId, dur);
      AdventurerState.BeaconUnit = b;
      AdventurerState.BeaconLevel = lvl;
      AdventurerState.BeaconExpiresAt = AdventurerState.Clock + dur;
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Flare\\FlareCaster.mdl", x, y));
    }

    private static void OnBeaconRecall(unit beacon)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || !AdventurerUtil.IsAlive(beacon) || _recalling)
      {
        return;
      }

      var bx = GetUnitX(beacon);
      var by = GetUnitY(beacon);
      if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), bx, by) > AdventurerConfig.BeaconRecallRange * AdventurerConfig.BeaconRecallRange)
      {
        if (AdventurerState.IsHuman)
        {
          AdventurerUtil.FloatError(hero, "Too far (max 3000)");
        }

        return;
      }

      _recalling = true;
      _recallEndAt = AdventurerState.Clock + AdventurerConfig.BeaconRecallChannel;
      SaddleUp.Dismount();
      IssueImmediateOrder(hero, "stop");
      BrannAnim.StartChannel(hero, "recall");
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTarget.mdl", GetUnitX(hero), GetUnitY(hero)));
      if (AdventurerState.IsHuman)
      {
        DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 5, "|cff66ccffRecalling to Expedition Beacon (4 s)...|r");
      }

      AdventurerUtil.After(AdventurerConfig.BeaconRecallChannel, "brann beacon recall", () =>
      {
        BrannAnim.StopChannel("recall");
        if (!_recalling || !AdventurerUtil.IsAlive(hero) || !AdventurerUtil.IsAlive(beacon))
        {
          _recalling = false;
          return;
        }

        _recalling = false;
        SetUnitPosition(hero, GetUnitX(beacon), GetUnitY(beacon));
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\MassTeleport\\MassTeleportCaster.mdl", GetUnitX(beacon), GetUnitY(beacon)));
      });
    }

    private static void OnAwakenWatcher(unit caster, float x, float y)
    {
      var lvl = GetUnitAbilityLevel(caster, AdventurerConfig.WatcherAbilId);
      if (lvl < 1)
      {
        lvl = 1;
      }

      if (lvl > AdventurerConfig.WatcherHp.Length)
      {
        lvl = AdventurerConfig.WatcherHp.Length;
      }

      if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit))
      {
        RemoveUnit(AdventurerState.WatcherUnit);
      }

      var w = CreateUnit(AdventurerState.Owner, AdventurerConfig.WatcherUnitId, x, y, 270f);
      BlzSetUnitMaxHP(w, AdventurerConfig.WatcherHp[lvl - 1]);
      SetUnitState(w, UNIT_STATE_LIFE, AdventurerConfig.WatcherHp[lvl - 1]);
      BlzSetUnitBaseDamage(w, AdventurerConfig.WatcherDamage[lvl - 1], 0);
      var dur = AdventurerConfig.WatcherDuration + (Relics.IsComplete(3) ? 10f : 0f); // Vrykul collection: +10 s
      UnitApplyTimedLife(w, AdventurerConfig.TimedLifeBuffId, dur);
      AdventurerState.WatcherUnit = w;
      AdventurerState.WatcherSlamUsed = false;
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", x, y));
      SyncSwapButtons();
    }

    private static void OnWatcherSlam(unit watcher)
    {
      if (AdventurerState.WatcherSlamUsed || watcher != AdventurerState.WatcherUnit)
      {
        return;
      }

      AdventurerState.WatcherSlamUsed = true;
      SyncSwapButtons();
      BlzUnitDisableAbility(watcher, AdventurerConfig.WatcherSlamId, true, false);
      var wx = GetUnitX(watcher);
      var wy = GetUnitY(watcher);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", wx, wy));

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, wx, wy, 320f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || !IsUnitEnemy(u, AdventurerState.Owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        Dig.OnBreakPip(u);
        BossesStop3.OnForgeHit(u);
        var pips = Relics.WatcherSlamPips();
        for (var k = 0; k < pips; k++)
        {
          BossFrame.OnBreakPip(u, true);
        }
        if (GetPlayerId(GetOwningPlayer(u)) >= 24 && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE))
        {
          DummyCasterManager.GetGlobalDummyCaster().CastUnit(
            watcher, AdventurerConfig.WatcherStunId, ORDER_CREEP_THUNDERBOLT, 1, u, DummyCastOriginType.Target);
        }
      }

      DestroyGroup(g);
    }

    private static void TickBeacon()
    {
      var b = AdventurerState.BeaconUnit;
      if (!AdventurerUtil.IsAlive(b) || AdventurerState.BeaconLevel <= 0)
      {
        if (b != null)
        {
          AdventurerState.BeaconUnit = null;
          _lastHitAt.Clear();
        }

        return;
      }

      var idx = AdventurerState.BeaconLevel - 1;
      if (idx >= AdventurerConfig.BeaconRadius.Length)
      {
        idx = AdventurerConfig.BeaconRadius.Length - 1;
      }

      var r = AdventurerConfig.BeaconRadius[idx];
      var pct = AdventurerConfig.BeaconHealPct[idx];
      var bx = GetUnitX(b);
      var by = GetUnitY(b);
      var healedAllies = 0;

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, bx, by, r, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var isBrann = u == AdventurerState.Hero;
        var isTaxMule = GetUnitTypeId(u) == FourCC("nZg0");
        if (!isBrann && !isTaxMule)
        {
          if (healedAllies >= AdventurerConfig.BeaconMaxAllies || !IsUnitAlly(u, AdventurerState.Owner))
          {
            continue;
          }
        }

        if (!isTaxMule && _lastHitAt.TryGetValue(u, out var hitAt) && AdventurerState.Clock - hitAt < 3f)
        {
          continue;
        }

        var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
        var hp = GetUnitState(u, UNIT_STATE_LIFE);
        if (hp < maxHp)
        {
          // EV-4: Beacon heals Imperial Tax Mules by 5%/s (B 5.3)
          var healRate = isTaxMule ? 0.05f : pct;
          var next = hp + maxHp * healRate;
          SetUnitState(u, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
          if (!isBrann && !isTaxMule)
          {
            healedAllies++;
          }
        }
      }

      DestroyGroup(g);
    }
  }
}
