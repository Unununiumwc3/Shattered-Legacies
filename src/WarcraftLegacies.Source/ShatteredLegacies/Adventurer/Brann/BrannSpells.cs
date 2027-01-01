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
    private static trigger _watcherDeathTrig;
    private static Dictionary<unit, float> _lastHitAt = new();
    private static Dictionary<unit, bool> _lastHitWasPvp = new();
    private static bool _recalling;
    private static float _recallEndAt;
    private static bool _recallShown;
    private static bool _slamShown;
    private static bool _swapInit;
    private static float _beaconHealAccum;
    private static effect _beaconGlowFx;
    private static float[] FlashPowderRadius = { 200f, 240f, 280f, 320f };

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

      _watcherDeathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_watcherDeathTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(_watcherDeathTrig, () => AiApi.Safe("brann watcher death", OnUnitDied));

      InitSwapButtons();
      BrannAirStrike.Setup();
      AiApi.Every("brann beacon", 0.5f, TickAll);
    }

    private static void OnUnitDied()
    {
      var u = GetTriggerUnit();
      if (u == null) return;
      if (u == AdventurerState.WatcherUnit)
      {
        AdventurerState.WatcherUnit = null;
        BrannTalentHooks.OnWatcherRemoved(GetUnitX(u), GetUnitY(u));
      }
      else if (u == AdventurerState.WatcherUnit2)
      {
        AdventurerState.WatcherUnit2 = null;
        BrannTalentHooks.OnWatcherRemoved(GetUnitX(u), GetUnitY(u));
      }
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

      var hasWatcher = AdventurerUtil.IsAlive(AdventurerState.WatcherUnit)
                       || AdventurerUtil.IsAlive(AdventurerState.WatcherUnit2);
      var wantSlam = hasWatcher && !AdventurerState.WatcherSlamUsed;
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

    internal static void NoteUnitDamaged(unit u, unit attacker = null)
    {
      if (u != null)
      {
        if (WatchesHealing)
        {
          _lastHitAt[u] = AdventurerState.Clock;
          var apid = attacker != null ? GetPlayerId(GetOwningPlayer(attacker)) : 24;
          _lastHitWasPvp[u] = apid >= 0 && apid < 24;
        }

        if (u == AdventurerState.Hero)
        {
          LastHeroHit = AdventurerState.Clock;
          Loadout.NoteCombat();
          BrannTalentHooks.InterruptFieldFlask();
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

      if (caster == AdventurerState.Hero && abil != AdventurerConfig.SaddleUpId
          && abil != AdventurerConfig.SurveyAbilId && abil != AdventurerConfig.DigHereAbilId
          && abil != AdventurerConfig.SwitchMountAbilId && abil != AdventurerConfig.FieldFlaskAbilId
          && abil != AdventurerConfig.KeepersMapAbilId)
      {
        SaddleUp.Dismount();
      }

      if (caster == AdventurerState.Hero && FeignDeath.Active && abil != AdventurerConfig.FeignDeathAbilId
          && abil != AdventurerConfig.KeepersMapAbilId)
      {
        FeignDeath.Wake(caster, false);
      }

      if (abil == AdventurerConfig.BlunderbussId)
      {
        OnBlunderbuss(caster, GetSpellTargetUnit());
      }
      else if (abil == AdventurerConfig.FlashPowderAbilId)
      {
        OnFlashPowder(caster, GetSpellTargetX(), GetSpellTargetY());
      }
      else if (abil == AdventurerConfig.SteelTrapAbilId)
      {
        BrannAirStrike.CastSteelTrap(caster, GetSpellTargetX(), GetSpellTargetY());
      }
      else if (abil == AdventurerConfig.AirStrikeAbilId)
      {
        BrannAirStrike.CastAirStrike(caster, GetSpellTargetX(), GetSpellTargetY());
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
        OnWatcherSlam(AdventurerUtil.IsAlive(AdventurerState.WatcherUnit)
          ? AdventurerState.WatcherUnit : AdventurerState.WatcherUnit2);
      }
      else if (abil == AdventurerConfig.BearHealAbilId)
      {
        BrannTalentHooks.StartBearHeal(caster);
      }
      else if (abil == AdventurerConfig.DevilsaurBiteAbilId
               || abil == AdventurerConfig.GlibbCheerAbilId
               || abil == AdventurerConfig.ClockworkEmpAbilId)
      {
        BrannTalentHooks.OnSpecialistStompBonus(caster);
      }
      else if (abil == AdventurerConfig.SurveyAbilId)
      {
        Survey.Cast(caster);
      }
      else if (abil == AdventurerConfig.DigHereAbilId)
      {
        Survey.TryDigHere(caster);
      }
      else if (abil == AdventurerConfig.SwitchMountAbilId)
      {
        if (AdventurerState.GryphonUnlocked)
        {
          Contracts.LeagueDesk.ToggleMount();
        }
        else if (AdventurerState.IsHuman)
        {
          AdventurerUtil.FloatText(GetUnitX(caster), GetUnitY(caster), "Gryphon unlocks via Wings of Alterac", 255, 210, 90, 2.0f);
        }
      }
      else if (abil == AdventurerConfig.KeepersMapAbilId)
      {
        EndGame.KeepersMapUi.OpenFor(AdventurerState.Owner);
      }
      else if (abil == AdventurerConfig.FeignDeathAbilId)
      {
        FeignDeath.Toggle(caster);
      }
      else if (abil == AdventurerConfig.FieldFlaskAbilId)
      {
        BrannTalentHooks.StartFieldFlask(caster);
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
      else if (Gadgets.IsCommandBarAbility(abil))
      {
        Gadgets.OnCommandBarCast(caster, abil);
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
      var isBoss = BrannTalents.IsBossArmored(target) || BossFrame.IsBarOpen(target);
      var dstPid = GetPlayerId(GetOwningPlayer(target));
      var isPlayer = dstPid >= 0 && dstPid < 24;

      // Rain of Lead: bonus Hero damage on Q (+300 Boss/Break Bar/Weak Point, +100 creep, +40 player)
      if (BrannTalents.Has(BrannTalentDefs.RainOfLead))
      {
        dmg += isBoss ? 300f : (isPlayer ? 40f : 100f);
      }

      // Heightened Reflexes: dodging empowers next Q (0 mana, +40% PvE / +15% player dmg, longer stun)
      var empowered = BrannTalentHooks.HasEmpoweredQ();
      if (empowered)
      {
        BrannTalentHooks.ConsumeEmpoweredQ();
        dmg *= isPlayer ? 1.15f : 1.40f;
        var mRefund = 20f + lvl * 5f;
        var curM = GetUnitState(caster, UNIT_STATE_MANA) + mRefund;
        var maxM = GetUnitState(caster, UNIT_STATE_MAX_MANA);
        SetUnitState(caster, UNIT_STATE_MANA, curM < maxM ? curM : maxM);
      }

      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var tx = GetUnitX(target);
      var ty = GetUnitY(target);
      var ang = Atan2(ty - cy, tx - cx);
      var mx = cx + 48f * Cos(ang);
      var my = cy + 48f * Sin(ang);

      // Enlarged muzzle flash burst at Brann's gun barrel
      var mfx1 = AddSpecialEffect("Abilities\\Weapons\\SteamTank\\SteamTankImpact.mdl", mx, my);
      BlzSetSpecialEffectScale(mfx1, 1.3f);
      BlzSetSpecialEffectZ(mfx1, BlzGetLocalSpecialEffectZ(mfx1) + 55f);
      DestroyEffect(mfx1);
      var mfx2 = AddSpecialEffect("war3mapImported\\Firebrand Shot Orange.mdx", mx, my);
      BlzSetSpecialEffectScale(mfx2, 1.2f);
      BlzSetSpecialEffectYaw(mfx2, ang);
      DestroyEffect(mfx2);

      // Visible fast buckshot projectile from muzzle to target (~1800 speed, 0.12..0.28 s)
      var dist = SquareRoot(AdventurerUtil.DistSq(mx, my, tx, ty));
      var travel = dist / 1800f;
      if (travel < 0.12f) travel = 0.12f;
      if (travel > 0.28f) travel = 0.28f;
      var steps = R2I(travel / 0.04f);
      if (steps < 3) steps = 3;
      var proj = AddSpecialEffect("war3mapImported\\TripleBullet.mdx", mx, my);
      BlzSetSpecialEffectScale(proj, 1.35f);
      BlzSetSpecialEffectYaw(proj, ang);
      var step = 0;
      var pt = CreateTimer();
      TimerStart(pt, 0.04f, true, () =>
      {
        step++;
        if (step >= steps)
        {
          PauseTimer(pt);
          DestroyTimer(pt);
          DestroyEffect(proj);
          AiApi.Safe("brann q impact", () => ApplyBlunderbussImpact(caster, target, lvl, dmg, empowered));
          return;
        }

        var frac = (float)step / steps;
        var ex = AdventurerUtil.IsAlive(target) ? GetUnitX(target) : tx;
        var ey = AdventurerUtil.IsAlive(target) ? GetUnitY(target) : ty;
        BlzSetSpecialEffectX(proj, mx + (ex - mx) * frac);
        BlzSetSpecialEffectY(proj, my + (ey - my) * frac);
      });
    }

    private static void ApplyBlunderbussImpact(unit caster, unit target, int lvl, float dmg, bool empowered)
    {
      if (!AdventurerUtil.IsAlive(caster) || target == null || !AdventurerUtil.IsAlive(target))
      {
        return;
      }

      var tx = GetUnitX(target);
      var ty = GetUnitY(target);

      // Primary target: 100% damage + scaled explosion VFX matching the exact 200 AoE splash radius
      UnitDamageTarget(caster, target, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      var blast = AddSpecialEffect("Objects\\Spawnmodels\\Other\\NeutralBuildingExplosion\\NeutralBuildingExplosion.mdl", tx, ty);
      BlzSetSpecialEffectScale(blast, 1.35f);
      DestroyEffect(blast);
      var sparks = AddSpecialEffect("war3mapImported\\Firebrand Shot Orange.mdx", tx, ty);
      BlzSetSpecialEffectScale(sparks, 1.35f);
      DestroyEffect(sparks);
      var rifleFx = AddSpecialEffect("Abilities\\Weapons\\Rifle\\RifleImpact.mdl", tx, ty);
      BlzSetSpecialEffectScale(rifleFx, 1.4f);
      DestroyEffect(rifleFx);
      BrannTalentHooks.MarkExposed(target);

      // 200-radius Buckshot AoE splash (50% splash damage to nearby non-structure enemies)
      var splashDmg = dmg * 0.50f;
      var sg = CreateGroup();
      GroupEnumUnitsInRange(sg, tx, ty, 200f, null);
      unit su;
      while ((su = FirstOfGroup(sg)) != null)
      {
        GroupRemoveUnit(sg, su);
        if (su == target || !AdventurerUtil.IsAlive(su) || IsUnitType(su, UNIT_TYPE_STRUCTURE)
            || BlzIsUnitInvulnerable(su) || !IsUnitEnemy(su, AdventurerState.Owner))
        {
          continue;
        }

        UnitDamageTarget(caster, su, splashDmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
        BrannTalentHooks.MarkExposed(su);
      }

      DestroyGroup(sg);

      if (AdventurerUtil.IsAlive(target) && !IsUnitType(target, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(target))
      {
        var isHeroTarget = IsUnitType(target, UNIT_TYPE_HERO);
        var stunLvl = isHeroTarget ? 2 : 1;
        DummyCasterManager.GetGlobalDummyCaster().CastUnit(
          caster, AdventurerConfig.BlunderbussStunId, ORDER_CREEP_THUNDERBOLT, stunLvl, target, DummyCastOriginType.Target);
        if (empowered)
        {
          if (!isHeroTarget)
          {
            // Extended stun on creeps via WatcherStun dummy (1.0 s total)
            DummyCasterManager.GetGlobalDummyCaster().CastUnit(
              caster, AdventurerConfig.WatcherStunId, ORDER_CREEP_THUNDERBOLT, 1, target, DummyCastOriginType.Target);
          }
          else
          {
            // Extended stun on heroes (+0.15 s -> 0.40 s total)
            var tCopy = target;
            AdventurerUtil.After(0.15f, "brann emp hero stun", () =>
            {
              if (AdventurerUtil.IsAlive(caster) && AdventurerUtil.IsAlive(tCopy)
                  && !IsUnitType(tCopy, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(tCopy))
              {
                DummyCasterManager.GetGlobalDummyCaster().CastUnit(
                  caster, AdventurerConfig.BlunderbussStunId, ORDER_CREEP_THUNDERBOLT, 2, tCopy, DummyCastOriginType.Target);
              }
            });
          }
        }
      }

      // Notify active dig site, Shoot contract targets, Sjonnir forges, & boss Break Bar / Weak Point
      Dig.OnBreakPip(target);
      var hitShoot = Contracts.MarkSet.OnBlunderbussHit(target) || BossesStop3.OnForgeHit(target);
      var hitBoss = BossFrame.OnBreakPip(target, true);

      // Section 5 & 7: during Shoot work, Sjonnir forges, or an open Break Bar, Q recharges in 2.5 s and costs no mana
      if (hitShoot || hitBoss || Contracts.MarkSet.HasActiveShootNear(caster)
          || BossesStop3.HasActiveForgeNear(caster) || BossFrame.HasOpenBarNear(caster))
      {
        AdventurerUtil.Defer("brann q cd", () =>
        {
          if (AdventurerUtil.IsAlive(caster))
          {
            BlzStartUnitAbilityCooldown(caster, AdventurerConfig.BlunderbussId, 2.5f);
          }
        });
        if (!empowered)
        {
          var manaCost = 20f + lvl * 5f;
          var mana = GetUnitState(caster, UNIT_STATE_MANA) + manaCost;
          var maxMana = GetUnitState(caster, UNIT_STATE_MAX_MANA);
          SetUnitState(caster, UNIT_STATE_MANA, mana < maxMana ? mana : maxMana);
        }
      }
    }

    private static void OnFlashPowder(unit caster, float tx, float ty)
    {
      var lvl = GetUnitAbilityLevel(caster, AdventurerConfig.FlashPowderAbilId);
      if (lvl < 1) lvl = 1;
      if (lvl > FlashPowderRadius.Length) lvl = FlashPowderRadius.Length;
      var rad = FlashPowderRadius[lvl - 1];
      DestroyEffect(AddSpecialEffect("war3mapImported\\WhiteChakraExplosion.mdx", tx, ty));

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, tx, ty, rad, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitHidden(u) || !IsUnitEnemy(u, AdventurerState.Owner)
            || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        BrannTalentHooks.MarkExposed(u);
        if (BossFrame.IsBarOpen(u))
        {
          BossFrame.OnBreakPip(u, true);
        }

        if (BrannTalents.IsBossArmored(u))
        {
          BrannTalentHooks.MarkBossFlashed(u);
          if (AdventurerState.IsHuman)
          {
            AdventurerUtil.FloatText(GetUnitX(u), GetUnitY(u), "Flashed (-25% dmg)!", 255, 240, 140, 1.8f);
          }
        }
      }

      DestroyGroup(g);
    }

    private static int BeaconTierForHero(unit caster)
    {
      var hLvl = caster != null && IsUnitType(caster, UNIT_TYPE_HERO) ? GetHeroLevel(caster) : 1;
      if (hLvl >= 15) return 4;
      if (hLvl >= 10) return 3;
      if (hLvl >= 5) return 2;
      return 1;
    }

    private static int BearTierForHero(unit caster)
    {
      var hLvl = caster != null && IsUnitType(caster, UNIT_TYPE_HERO) ? GetHeroLevel(caster) : 1;
      if (hLvl >= 18) return 4;
      if (hLvl >= 12) return 3;
      if (hLvl >= 6) return 2;
      return 1;
    }

    private static void OnPlaceBeacon(unit caster, float x, float y)
    {
      var lvl = BeaconTierForHero(caster);

      if (_beaconGlowFx != null)
      {
        DestroyEffect(_beaconGlowFx);
        _beaconGlowFx = null;
      }

      if (AdventurerUtil.IsAlive(AdventurerState.BeaconUnit))
      {
        var oldBeacon = AdventurerState.BeaconUnit;
        AdventurerState.BeaconUnit = null;
        AdventurerUtil.Defer("brann old beacon rm", () =>
        {
          if (oldBeacon != null && GetUnitTypeId(oldBeacon) != 0) RemoveUnit(oldBeacon);
        });
      }

      var b = CreateUnit(AdventurerState.Owner, AdventurerConfig.BeaconUnitId, x, y, 270f);
      var dur = AdventurerConfig.BeaconDuration[lvl - 1];
      UnitApplyTimedLife(b, AdventurerConfig.TimedLifeBuffId, dur);
      if (BrannTalents.Has(BrannTalentDefs.ExplorersBanner))
      {
        UnitAddAbility(b, AdventurerConfig.BannerAuraAbilId);
      }

      AdventurerState.BeaconUnit = b;
      AdventurerState.BeaconLevel = lvl;
      AdventurerState.BeaconExpiresAt = AdventurerState.Clock + dur;
      _beaconGlowFx = AddSpecialEffectTarget("Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl", b, "origin");
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl", x, y));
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

      var leaveNoDwarf = BrannTalents.Has(BrannTalentDefs.LeaveNoDwarfBehind);
      var channelSec = leaveNoDwarf ? 2.5f : AdventurerConfig.BeaconRecallChannel;
      _recalling = true;
      _recallEndAt = AdventurerState.Clock + channelSec;
      SaddleUp.Dismount();
      IssueImmediateOrder(hero, "stop");
      BrannAnim.StartChannel(hero, "recall");
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTarget.mdl", GetUnitX(hero), GetUnitY(hero)));
      if (AdventurerState.IsHuman)
      {
        DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 5,
          "|cff66ccffRecalling to Expedition Beacon (" + (leaveNoDwarf ? "2.5" : "4") + " s)...|r");
      }

      AdventurerUtil.After(channelSec, "brann beacon recall", () =>
      {
        BrannAnim.StopChannel("recall");
        if (!_recalling || !AdventurerUtil.IsAlive(hero) || !AdventurerUtil.IsAlive(beacon))
        {
          _recalling = false;
          return;
        }

        _recalling = false;
        var ox = GetUnitX(hero);
        var oy = GetUnitY(hero);
        var tx = GetUnitX(beacon);
        var ty = GetUnitY(beacon);

        if (leaveNoDwarf)
        {
          var brought = new List<unit>();
          var g = CreateGroup();
          GroupEnumUnitsInRange(g, ox, oy, 400f, null);
          unit u;
          while ((u = FirstOfGroup(g)) != null && brought.Count < 5)
          {
            GroupRemoveUnit(g, u);
            if (u == hero || !AdventurerUtil.IsAlive(u) || IsUnitHidden(u)
                || IsUnitType(u, UNIT_TYPE_STRUCTURE) || BrannTalents.IsBossArmored(u)
                || GetUnitMoveSpeed(u) <= 1f
                || (!IsUnitType(u, UNIT_TYPE_GROUND) && !IsUnitType(u, UNIT_TYPE_FLYING))
                || !IsUnitAlly(u, AdventurerState.Owner))
            {
              continue;
            }

            SetUnitPosition(u, tx, ty);
            brought.Add(u);
          }

          DestroyGroup(g);
          for (var i = 0; i < brought.Count; i++)
          {
            var ally = brought[i];
            var curSpd = GetUnitMoveSpeed(ally);
            var hasteBonus = curSpd * 0.20f;
            SetUnitMoveSpeed(ally, curSpd + hasteBonus);
            AdventurerUtil.After(2.0f, "brann recall haste", () =>
            {
              if (AdventurerUtil.IsAlive(ally))
              {
                var nowSpd = GetUnitMoveSpeed(ally) - hasteBonus;
                var floor = GetUnitDefaultMoveSpeed(ally);
                SetUnitMoveSpeed(ally, nowSpd > floor ? nowSpd : floor);
              }
            });
          }
        }

        SetUnitPosition(hero, tx, ty);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\MassTeleport\\MassTeleportCaster.mdl", tx, ty));
      });
    }

    private static void OnAwakenWatcher(unit caster, float x, float y)
    {
      if (World.Waystations.HasCooldownBonus && caster != null)
      {
        var cdHero = caster;
        AdventurerUtil.Defer("brann bear waystation cd", () =>
        {
          if (AdventurerUtil.IsAlive(cdHero))
          {
            var rem = BlzGetUnitAbilityCooldownRemaining(cdHero, AdventurerConfig.WatcherAbilId);
            if (rem > 1f)
            {
              BlzStartUnitAbilityCooldown(cdHero, AdventurerConfig.WatcherAbilId, rem * World.Waystations.CooldownFactor());
            }
          }
        });
      }

      var lvl = BearTierForHero(caster);

      if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit))
      {
        var oldW1 = AdventurerState.WatcherUnit;
        AdventurerState.WatcherUnit = null;
        AdventurerUtil.Defer("brann old w1 rm", () =>
        {
          if (oldW1 != null && GetUnitTypeId(oldW1) != 0) RemoveUnit(oldW1);
        });
      }

      if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit2))
      {
        var oldW2 = AdventurerState.WatcherUnit2;
        AdventurerState.WatcherUnit2 = null;
        AdventurerUtil.Defer("brann old w2 rm", () =>
        {
          if (oldW2 != null && GetUnitTypeId(oldW2) != 0) RemoveUnit(oldW2);
        });
      }

      var bearHp = R2I(AdventurerConfig.WatcherHp[lvl - 1] * BrannTalents.WatcherHpMult());
      var bearDmg = AdventurerConfig.WatcherDamage[lvl - 1];
      var dur = BrannTalents.WatcherDurationBase() + (Relics.IsComplete(3) ? 10f : 0f); // Vrykul collection: +10 s

      var hasSpecialist = BrannTalents.Has(BrannTalentDefs.RhythmicVolley)
                          || BrannTalents.Has(BrannTalentDefs.ExplorersResilience)
                          || BrannTalents.Has(BrannTalentDefs.TwinWatchers);
      var offset = hasSpecialist ? 65f : 0f;

      // Bronzebeard's Brown Bear ALWAYS fills the Tank role and grows stronger + larger with R level (1/2/3).
      var bear = SpawnBear(x - offset, y, lvl, bearHp, bearDmg, dur);
      AdventurerState.WatcherUnit = bear;
      AdventurerState.WatcherUnit2 = hasSpecialist ? SpawnSpecialist(x + offset, y, bearHp, bearDmg, dur) : null;
      AdventurerState.WatcherSlamUsed = false;
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", x, y));
      BrannTalents.SyncCompanionPresence(caster);
      SyncSwapButtons();
    }

    private static unit SpawnBear(float x, float y, int lvl, int hp, int dmg, float dur)
    {
      var w = CreateUnit(AdventurerState.Owner, AdventurerConfig.WatcherUnitId, x, y, 270f);
      BlzSetUnitMaxHP(w, hp);
      SetUnitState(w, UNIT_STATE_LIFE, hp);
      BlzSetUnitBaseDamage(w, dmg, 0);
      BlzSetUnitRealField(w, UNIT_RF_DEFENSE, AdventurerConfig.BearArmor[lvl - 1]);
      var sc = AdventurerConfig.BearScale[lvl - 1];
      SetUnitScale(w, sc, sc, sc);
      if (BrannTalents.Has(BrannTalentDefs.AncientVigil))
      {
        SetUnitMoveSpeed(w, GetUnitDefaultMoveSpeed(w) * 1.15f);
      }

      // Bear unlocks Thick Dwarven Hide at Hero Lv 6 (tier 2) and Earthshaker Slam at Hero Lv 12 (tier 3)
      BlzUnitDisableAbility(w, AdventurerConfig.BearHideAbilId, lvl < 2, lvl < 2);
      BlzUnitDisableAbility(w, AdventurerConfig.BearQuakeAbilId, lvl < 3, lvl < 3);
      UnitApplyTimedLife(w, AdventurerConfig.TimedLifeBuffId, dur);
      return w;
    }

    private static unit SpawnSpecialist(float x, float y, int bearHp, int bearDmg, float dur)
    {
      int unitId;
      int hp;
      int dmg;
      string fx;
      if (BrannTalents.Has(BrannTalentDefs.RhythmicVolley))
      {
        unitId = AdventurerConfig.DevilsaurUnitId;
        hp = R2I(bearHp * 0.55f);
        dmg = R2I(bearDmg * 1.15f);
        fx = "Abilities\\Spells\\Orc\\FeralSpirit\\feralspiritdone.mdl";
      }
      else if (BrannTalents.Has(BrannTalentDefs.ExplorersResilience))
      {
        unitId = AdventurerConfig.GlibbUnitId;
        hp = R2I(bearHp * 0.60f);
        dmg = R2I(bearDmg * 0.55f);
        fx = "Abilities\\Spells\\NightElf\\Tranquility\\TranquilityTarget.mdl";
      }
      else
      {
        unitId = AdventurerConfig.ClockworkUnitId;
        hp = R2I(bearHp * 0.75f);
        dmg = R2I(bearDmg * 0.65f);
        fx = "Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl";
      }

      var s = CreateUnit(AdventurerState.Owner, unitId, x, y, 270f);
      BlzSetUnitMaxHP(s, hp);
      SetUnitState(s, UNIT_STATE_LIFE, hp);
      BlzSetUnitBaseDamage(s, dmg, 0);
      if (BrannTalents.Has(BrannTalentDefs.AncientVigil))
      {
        SetUnitMoveSpeed(s, GetUnitDefaultMoveSpeed(s) * 1.15f);
      }

      UnitApplyTimedLife(s, AdventurerConfig.TimedLifeBuffId, dur);
      DestroyEffect(AddSpecialEffect(fx, x, y));
      return s;
    }

    private static void OnWatcherSlam(unit watcher)
    {
      if (AdventurerState.WatcherSlamUsed || !BrannTalentHooks.IsWatcher(watcher))
      {
        return;
      }

      AdventurerState.WatcherSlamUsed = true;
      SyncSwapButtons();
      var primary = AdventurerUtil.IsAlive(AdventurerState.WatcherUnit) ? AdventurerState.WatcherUnit : watcher;
      ExecuteWatcherSlam(primary, true);
      var spec = AdventurerState.WatcherUnit2;
      if (AdventurerUtil.IsAlive(spec))
      {
        BrannTalentHooks.OnSpecialistStompBonus(spec);
      }
    }

    private static void ExecuteWatcherSlam(unit watcher, bool stripBreakPips)
    {
      if (!AdventurerUtil.IsAlive(watcher))
      {
        return;
      }

      BlzUnitDisableAbility(watcher, AdventurerConfig.WatcherSlamId, true, false);
      var wx = GetUnitX(watcher);
      var wy = GetUnitY(watcher);
      var bondSlow = BrannTalents.Has(BrannTalentDefs.AncientVigil);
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

        if (stripBreakPips)
        {
          Dig.OnBreakPip(u);
          BossesStop3.OnForgeHit(u);
          var pips = Relics.WatcherSlamPips();
          for (var k = 0; k < pips; k++)
          {
            BossFrame.OnBreakPip(u, true);
          }
        }

        if (GetPlayerId(GetOwningPlayer(u)) >= 24 && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE))
        {
          DummyCasterManager.GetGlobalDummyCaster().CastUnit(
            watcher, AdventurerConfig.WatcherStunId, ORDER_CREEP_THUNDERBOLT, 1, u, DummyCastOriginType.Target);
        }

        if (bondSlow && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && !BrannTalents.IsBossArmored(u))
        {
          DummyCasterManager.GetGlobalDummyCaster().CastUnit(
            watcher, AdventurerConfig.CompanionSlowId, ORDER_SLOW, 1, u, DummyCastOriginType.Target);
        }
      }

      DestroyGroup(g);
    }

    private static void TickBeacon()
    {
      var b = AdventurerState.BeaconUnit;
      if (!AdventurerUtil.IsAlive(b) || AdventurerState.BeaconLevel <= 0)
      {
        if (_beaconGlowFx != null)
        {
          DestroyEffect(_beaconGlowFx);
          _beaconGlowFx = null;
        }

        if (b != null)
        {
          AdventurerState.BeaconUnit = null;
          _lastHitAt.Clear();
          _lastHitWasPvp.Clear();
        }

        return;
      }

      var idx = AdventurerState.BeaconLevel - 1;
      if (idx >= AdventurerConfig.BeaconRadius.Length)
      {
        idx = AdventurerConfig.BeaconRadius.Length - 1;
      }

      var r = AdventurerConfig.BeaconRadius[idx];
      var fieldHosp = BrannTalents.Has(BrannTalentDefs.FieldHospital);
      var pct = AdventurerConfig.BeaconHealPct[idx] * (fieldHosp ? 1.60f : 1.0f);
      var maxAllies = fieldHosp ? 16 : AdventurerConfig.BeaconMaxAllies;
      var bx = GetUnitX(b);
      var by = GetUnitY(b);
      var healedAllies = 0;

      // Ensure Banner aura matches talent state (e.g. if learned while Beacon is already up)
      var wantBanner = BrannTalents.Has(BrannTalentDefs.ExplorersBanner);
      if (wantBanner && GetUnitAbilityLevel(b, AdventurerConfig.BannerAuraAbilId) <= 0)
      {
        UnitAddAbility(b, AdventurerConfig.BannerAuraAbilId);
      }

      // League Quartermaster: resting beside an active Beacon refills Brann's Field Flask
      if (BrannTalents.Has(BrannTalentDefs.LeagueQuartermaster) && AdventurerUtil.IsAlive(AdventurerState.Hero)
          && AdventurerUtil.DistSq(GetUnitX(AdventurerState.Hero), GetUnitY(AdventurerState.Hero), bx, by) <= r * r)
      {
        Loadout.RefillFieldFlask(AdventurerState.Hero, true);
      }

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
          if (healedAllies >= maxAllies || !IsUnitAlly(u, AdventurerState.Owner))
          {
            continue;
          }
        }

        var combatScale = 1.0f;
        if (!isTaxMule && _lastHitAt.TryGetValue(u, out var hitAt) && AdventurerState.Clock - hitAt < 3f)
        {
          if (!fieldHosp)
          {
            continue;
          }

          var wasPvp = _lastHitWasPvp.TryGetValue(u, out var pHit) && pHit;
          combatScale = wasPvp ? 0.25f : 0.50f;
        }

        var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
        var hp = GetUnitState(u, UNIT_STATE_LIFE);
        if (hp < maxHp)
        {
          // EV-4: Beacon heals Imperial Tax Mules by 5%/s (B 5.3)
          var healRate = isTaxMule ? 0.05f : (pct * combatScale);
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
