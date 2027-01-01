using System.Collections.Generic;
using MacroTools.DummyCasters;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.5: Free-aim variable-choke Concussive Blunderbuss [Q].
  // Click close -> wide short buckshot (420 range, +-30 deg, 115% front / 65% pierce).
  // Click mid   -> balanced cone (650 range, +-15 deg, 100% front / 55% pierce).
  // Click far   -> thin long precision slug (900 range, +-5.5 deg, 100% front / 45% pierce).
  // Deals magical damage (shreds anti-physical Curator once blocking Astral Flares are cleared) and ricochets off Void Vault walls.
  internal static class BlunderbussLine
  {
    internal const int ChokeClose = 0;
    internal const int ChokeMid = 1;
    internal const int ChokeLong = 2;

    internal static bool RicochetUnlocked;

    internal static int ClassifyChoke(float clickDist)
    {
      if (clickDist <= 320f) return ChokeClose;
      if (clickDist <= 620f) return ChokeMid;
      return ChokeLong;
    }

    internal static float ChokeRange(int choke) => choke == ChokeClose ? 420f : (choke == ChokeMid ? 650f : 900f);
    internal static float ChokeHalfAngleRad(int choke) => choke == ChokeClose ? 0.5236f : (choke == ChokeMid ? 0.2618f : 0.096f);
    internal static float ChokeFrontMult(int choke) => choke == ChokeClose ? 1.15f : 1.0f;
    internal static float ChokePierceMult(int choke) => choke == ChokeClose ? 0.65f : (choke == ChokeMid ? 0.55f : 0.45f);
    internal static int ChokePelletCount(int choke) => choke == ChokeClose ? 7 : (choke == ChokeMid ? 5 : 3);

    internal static float ComputePenetrationMultPure(int choke, float targetDistAlongRay, float firstHitDist)
    {
      if (firstHitDist < 0f || targetDistAlongRay <= firstHitDist + 100f)
      {
        return ChokeFrontMult(choke);
      }

      return ChokePierceMult(choke);
    }

    internal static void Fire(unit caster, float tx, float ty)
    {
      if (!AdventurerUtil.IsAlive(caster))
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      var lvl = GetUnitAbilityLevel(caster, AdventurerConfig.BlunderbussId);
      if (lvl < 1) lvl = 1;
      if (lvl > AdventurerConfig.BlunderbussDamage.Length) lvl = AdventurerConfig.BlunderbussDamage.Length;

      float baseDmg = AdventurerConfig.BlunderbussDamage[lvl - 1];
      var empowered = BrannTalentHooks.HasEmpoweredQ();
      if (empowered)
      {
        BrannTalentHooks.ConsumeEmpoweredQ();
        var mRefund = 20f + lvl * 5f;
        var curM = GetUnitState(caster, UNIT_STATE_MANA) + mRefund;
        var maxM = GetUnitState(caster, UNIT_STATE_MAX_MANA);
        SetUnitState(caster, UNIT_STATE_MANA, curM < maxM ? curM : maxM);
      }

      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var dx = tx - cx;
      var dy = ty - cy;
      var clickDist = SquareRoot(dx * dx + dy * dy);
      var ang = clickDist > 8f ? Atan2(dy, dx) : GetUnitFacing(caster) * 0.01745329f;
      SetUnitFacing(caster, ang * 57.29578f);

      var choke = ClassifyChoke(clickDist);
      var totalRange = ChokeRange(choke);
      var halfAng = ChokeHalfAngleRad(choke);
      var pellets = ChokePelletCount(choke);

      var mx = cx + 48f * Cos(ang);
      var my = cy + 48f * Sin(ang);

      PlayGunSound(choke, mx, my);

      // Clean barrel flash scaled to choke (avoid oversized Firebrand / Shockwave visuals)
      var mfx = AddSpecialEffect("Abilities\\Weapons\\SteamTank\\SteamTankImpact.mdl", mx, my);
      BlzSetSpecialEffectScale(mfx, choke == ChokeClose ? 1.05f : (choke == ChokeMid ? 0.85f : 0.65f));
      BlzSetSpecialEffectZ(mfx, BlzGetLocalSpecialEffectZ(mfx) + 50f);
      DestroyEffect(mfx);
      var rfx = AddSpecialEffect("Abilities\\Weapons\\Rifle\\RifleImpact.mdl", mx, my);
      BlzSetSpecialEffectScale(rfx, choke == ChokeLong ? 1.25f : 1.0f);
      DestroyEffect(rfx);

      // Spawn fanned pellet tracers along exact cone spread
      var fxList = new effect[pellets];
      var pAng = new float[pellets];
      var px = new float[pellets];
      var py = new float[pellets];
      var bouncesLeft = new int[pellets];
      var maxBounces = BrannArena.IsInside(mx, my) ? (RicochetUnlocked ? 2 : 1) : 0;

      for (var i = 0; i < pellets; i++)
      {
        var frac = pellets > 1 ? ((float)i / (pellets - 1) - 0.5f) * 2f : 0f;
        var a = ang + frac * halfAng;
        pAng[i] = a;
        px[i] = mx;
        py[i] = my;
        bouncesLeft[i] = maxBounces;
        var mdl = (choke == ChokeLong && i == pellets / 2)
          ? "war3mapImported\\TripleBullet.mdx"
          : "war3mapImported\\Bullet.mdx";
        var fx = AddSpecialEffect(mdl, mx, my);
        BlzSetSpecialEffectScale(fx, choke == ChokeLong ? 0.85f : 1.0f);
        BlzSetSpecialEffectYaw(fx, a);
        fxList[i] = fx;
      }

      var steps = choke == ChokeClose ? 6 : (choke == ChokeMid ? 8 : 10);
      var stepLen = totalRange / steps;
      var step = 0;
      var firstHitDist = -1f;
      var hitSet = new HashSet<unit>();
      var bossPipped = new HashSet<unit>();
      var blockedCurator = false;
      var hitSpecial = false;

      // Sub-0.25s projectile sweep timer (0.04 s, 0.24..0.40 s total lifespan, paused + destroyed cleanly on finish)
      var pt = CreateTimer();
      TimerStart(pt, 0.04f, true, () =>
      {
        step++;
        var distSoFar = step * stepLen;

        for (var i = 0; i < pellets; i++)
        {
          var nx = px[i] + stepLen * Cos(pAng[i]);
          var ny = py[i] + stepLen * Sin(pAng[i]);
          if (bouncesLeft[i] > 0 && BrannArena.TryReflect(px[i], py[i], ref nx, ref ny, ref pAng[i]))
          {
            bouncesLeft[i]--;
            BlzSetSpecialEffectYaw(fxList[i], pAng[i]);
            var spk = AddSpecialEffect("Abilities\\Spells\\Human\\Feedback\\SpellBreakerAttack.mdl", nx, ny);
            DestroyEffect(spk);
          }

          px[i] = nx;
          py[i] = ny;
          BlzSetSpecialEffectX(fxList[i], nx);
          BlzSetSpecialEffectY(fxList[i], ny);
        }

        // Subtle dust puffs every 2 ticks on wide/mid spread to show cone edges clearly
        if (step % 2 == 0 && choke != ChokeLong)
        {
          var midIdx = pellets / 2;
          var dust = AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", px[midIdx], py[midIdx]);
          BlzSetSpecialEffectScale(dust, choke == ChokeClose ? 0.65f : 0.45f);
          DestroyEffect(dust);
        }

        AiApi.Safe("brann q sweep", () =>
        {
          var sweepRad = choke == ChokeClose ? 105f : (choke == ChokeMid ? 85f : 72f);
          for (var i = 0; i < pellets; i++)
          {
            SweepPoint(caster, lvl, baseDmg, empowered, choke, distSoFar, px[i], py[i], sweepRad,
              hitSet, bossPipped, ref firstHitDist, ref blockedCurator, ref hitSpecial);
          }
        });

        if (step >= steps)
        {
          PauseTimer(pt);
          DestroyTimer(pt);
          for (var i = 0; i < pellets; i++)
          {
            DestroyEffect(fxList[i]);
          }

          AiApi.Safe("brann q cd finish", () => MaybeFastCooldown(caster, lvl, empowered, hitSpecial));
        }
      });
    }

    private static void SweepPoint(unit caster, int lvl, float baseDmg, bool empowered, int choke, float distAlong,
      float sx, float sy, float radius, HashSet<unit> hitSet, HashSet<unit> bossPipped,
      ref float firstHitDist, ref bool blockedCurator, ref bool hitSpecial)
    {
      if (!AdventurerUtil.IsAlive(caster))
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, sx, sy, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (hitSet.Contains(u) || !AdventurerUtil.IsAlive(u) || IsUnitHidden(u) || BlzIsUnitInvulnerable(u))
        {
          continue;
        }

        var ut = GetUnitTypeId(u);
        var isBird = BirdHuntContract.IsActiveBird(u);
        var isBurrower = AqTunnelSabotageContract.IsActiveBurrower(u);
        var isShootMark = ut == AdventurerConfig.MarkerUnitId;
        var isEnemy = IsUnitEnemy(u, AdventurerState.Owner);
        if (!isEnemy && !isBird && !isBurrower && !isShootMark)
        {
          continue;
        }

        if (IsUnitType(u, UNIT_TYPE_STRUCTURE) && ut != AdventurerConfig.RatNestId && !isShootMark)
        {
          continue;
        }

        hitSet.Add(u);

        // Astral Flare (nZ59) intercepts Blunderbuss pellets protecting The Curator behind it
        if (ut == AdventurerConfig.AstralFlareId)
        {
          blockedCurator = true;
          hitSpecial = true;
          if (AdventurerState.IsHuman)
          {
            AdventurerUtil.FloatText(GetUnitX(u), GetUnitY(u), "Blocked!", 140, 220, 255, 1.1f);
          }
        }
        else if (ut == AdventurerConfig.BossCuratorId && blockedCurator)
        {
          if (AdventurerState.IsHuman)
          {
            AdventurerUtil.FloatText(GetUnitX(u), GetUnitY(u), "Shielded by Flare!", 160, 210, 255, 1.3f);
          }

          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Feedback\\SpellBreakerAttack.mdl", GetUnitX(u), GetUnitY(u)));
          continue;
        }

        if (firstHitDist < 0f)
        {
          firstHitDist = distAlong;
        }

        var mult = ComputePenetrationMultPure(choke, distAlong, firstHitDist);
        var isFront = mult >= 0.99f;

        var dmg = baseDmg;
        var isBoss = BrannTalents.IsBossArmored(u) || BossFrame.IsBarOpen(u) || ut == AdventurerConfig.BossCuratorId;
        var dstPid = GetPlayerId(GetOwningPlayer(u));
        var isPlayer = dstPid >= 0 && dstPid < 24;

        if (BrannTalents.Has(BrannTalentDefs.RainOfLead))
        {
          dmg += isBoss ? 300f : (isPlayer ? 40f : 100f);
        }

        if (empowered)
        {
          dmg *= isPlayer ? 1.15f : 1.40f;
        }

        dmg *= mult;

        // Curator takes +40% bonus magical damage from clear Blunderbuss hits
        if (ut == AdventurerConfig.BossCuratorId)
        {
          dmg *= 1.40f;
          hitSpecial = true;
        }

        if (isBurrower)
        {
          hitSpecial = true;
          AqTunnelSabotageContract.OnBlunderbussHit(caster, u, dmg);
          continue;
        }

        if (isBird)
        {
          hitSpecial = true;
          BirdHuntContract.OnBlunderbussHit(caster, u, dmg);
          continue;
        }

        // Magic damage type bypasses physical immunity (The Curator) while honoring normal Hero rules
        UnitDamageTarget(caster, u, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
        BrannTalentHooks.MarkExposed(u);

        var ux = GetUnitX(u);
        var uy = GetUnitY(u);
        var hitFx = AddSpecialEffect(isFront ? "Abilities\\Weapons\\Rifle\\RifleImpact.mdl" : "Abilities\\Weapons\\FlakCannons\\FlakTarget.mdl", ux, uy);
        BlzSetSpecialEffectScale(hitFx, isFront ? 1.35f : 0.95f);
        DestroyEffect(hitFx);

        if (isFront && AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(u)
            && ut != AdventurerConfig.RatNestId && !isShootMark)
        {
          ApplyStun(caster, u, empowered);
        }

        Dig.OnBreakPip(u);
        if (MarkSet.OnBlunderbussHit(u) || BossesStop3.OnForgeHit(u))
        {
          hitSpecial = true;
        }

        if (!bossPipped.Contains(u) && BossFrame.OnBreakPip(u, true))
        {
          bossPipped.Add(u);
          hitSpecial = true;
        }
      }

      DestroyGroup(g);
    }

    private static void ApplyStun(unit caster, unit target, bool empowered)
    {
      var isHeroTarget = IsUnitType(target, UNIT_TYPE_HERO);
      var stunLvl = isHeroTarget ? 2 : 1;
      DummyCasterManager.GetGlobalDummyCaster().CastUnit(
        caster, AdventurerConfig.BlunderbussStunId, ORDER_CREEP_THUNDERBOLT, stunLvl, target, DummyCastOriginType.Target);
      if (!empowered)
      {
        return;
      }

      if (!isHeroTarget)
      {
        DummyCasterManager.GetGlobalDummyCaster().CastUnit(
          caster, AdventurerConfig.WatcherStunId, ORDER_CREEP_THUNDERBOLT, 1, target, DummyCastOriginType.Target);
      }
      else
      {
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

    private static void MaybeFastCooldown(unit caster, int lvl, bool empowered, bool hitSpecial)
    {
      if (!AdventurerUtil.IsAlive(caster))
      {
        return;
      }

      var inMini = BirdHuntContract.HasActiveNear(caster) || AqTunnelSabotageContract.HasActiveNear(caster)
                   || BossCurator.IsActive;
      var fast = hitSpecial || inMini || MarkSet.HasActiveShootNear(caster)
                 || BossesStop3.HasActiveForgeNear(caster) || BossFrame.HasOpenBarNear(caster);
      if (!fast)
      {
        return;
      }

      var cd = inMini ? 2.0f : 2.5f;
      BlzStartUnitAbilityCooldown(caster, AdventurerConfig.BlunderbussId, cd);
      if (!empowered)
      {
        var manaCost = 20f + lvl * 5f;
        var mana = GetUnitState(caster, UNIT_STATE_MANA) + manaCost;
        var maxMana = GetUnitState(caster, UNIT_STATE_MAX_MANA);
        SetUnitState(caster, UNIT_STATE_MANA, mana < maxMana ? mana : maxMana);
      }
    }

    private static void PlayGunSound(int choke, float x, float y)
    {
      var path = choke == ChokeClose
        ? "Abilities\\Weapons\\Mortar\\MortarMissileDeath1.wav"
        : (choke == ChokeMid
          ? "Abilities\\Weapons\\FlakCannons\\FlakCannonAttack1.wav"
          : "Abilities\\Weapons\\GyroCopter\\GyroCopterMissileHit1.wav");
      var s = CreateSound(path, false, true, true, 10, 10, "CombatSoundsEAX");
      SetSoundPosition(s, x, y, 50f);
      SetSoundVolume(s, 115);
      StartSound(s);
      KillSoundWhenDone(s);
    }
  }
}
