using System.Collections.Generic;
using MacroTools.DummyCasters;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.5: Brann's E Steel Trap (mechanical bear trap + 6 s Bleed DoT + slow) and
  // R Gyrocopter Air Strike (5 s warning, 5 parallel gyrocopters, 3 s mortar carpet bomb,
  // Lv 2 Centerpiece Stun Bomb, Lv 3 8 s friendly-fire Burning Napalm).
  internal static class BrannAirStrike
  {
    internal sealed class TrapEntry
    {
      internal unit Unit;
      internal float X;
      internal float Y;
      internal int Level;
      internal float ArmedAt;
      internal float ExpiresAt;
    }

    private sealed class BleedEntry
    {
      internal unit Target;
      internal unit Caster;
      internal float DmgPerTick;
      internal int TicksLeft;
    }

    private static float[] TrapBurst = { 60f, 100f, 140f, 180f };
    private static float[] TrapDotPerTick = { 10f, 17.5f, 25f, 32.5f }; // 0.5 s ticks -> 20/35/50/65 per sec
    private static float[] CarpetWaveDmg = { 50f, 75f, 100f };         // 12 waves -> 600/900/1200 total
    private static float[] StunBombDmg = { 0f, 180f, 260f };
    private static float[] GyroLaneOffsets = { -280f, -140f, 0f, 140f, 280f };

    internal static List<TrapEntry> Traps = new();
    internal static float TemperedSpringsUntil;
    private static List<BleedEntry> _bleeds = new();
    private static List<effect> _activeEffects = new();
    private static AiRepeat _tickTask;

    internal static void Setup()
    {
      if (_tickTask != null)
      {
        return;
      }

      _tickTask = AiApi.Every("brann traps", 0.5f, TickTrapsAndBleeds);
    }

    internal static void Stop()
    {
      _tickTask?.Stop();
      _tickTask = null;
      ClearAll();
    }

    internal static void ResetForTest()
    {
      Stop();
    }

    private static void ClearAll()
    {
      for (var i = 0; i < Traps.Count; i++)
      {
        var u = Traps[i].Unit;
        if (u != null && GetUnitTypeId(u) != 0)
        {
          RemoveUnit(u);
        }
      }

      Traps.Clear();
      _bleeds.Clear();
      for (var i = 0; i < _activeEffects.Count; i++)
      {
        DestroyEffect(_activeEffects[i]);
      }

      _activeEffects.Clear();
    }

    internal static void CastSteelTrap(unit caster, float tx, float ty)
    {
      if (!AdventurerUtil.IsAlive(caster) || AdventurerState.Owner == null)
      {
        return;
      }

      Setup();
      AdventurerConfig.EnsureIds();
      var lvl = GetUnitAbilityLevel(caster, AdventurerConfig.SteelTrapAbilId);
      if (lvl < 1) lvl = 1;
      if (lvl > TrapBurst.Length) lvl = TrapBurst.Length;

      var maxTraps = BrannTalents.Has(BrannTalentDefs.CrackTheShell) ? 3 : 2;
      if (Contracts.AqTunnelSabotageContract.HasActiveNear(caster))
      {
        maxTraps = 4;
      }

      while (Traps.Count >= maxTraps)
      {
        var old = Traps[0];
        Traps.RemoveAt(0);
        if (old.Unit != null && GetUnitTypeId(old.Unit) != 0)
        {
          RemoveUnit(old.Unit);
        }
      }

      var trapUnit = CreateUnit(AdventurerState.Owner, AdventurerConfig.SteelTrapUnitId, tx, ty, 270f);
      SetUnitInvulnerable(trapUnit, true);
      UnitApplyTimedLife(trapUnit, AdventurerConfig.TimedLifeBuffId, 45f);
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", tx, ty));

      var armDelay = AdventurerState.Clock < TemperedSpringsUntil ? 0.40f : 0.75f;
      Traps.Add(new TrapEntry
      {
        Unit = trapUnit,
        X = tx,
        Y = ty,
        Level = lvl,
        ArmedAt = AdventurerState.Clock + armDelay,
        ExpiresAt = AdventurerState.Clock + 45f,
      });

      if (Contracts.AqTunnelSabotageContract.HasActiveNear(caster))
      {
        AdventurerUtil.Defer("brann trap mini cd", () =>
        {
          if (AdventurerUtil.IsAlive(caster))
          {
            BlzStartUnitAbilityCooldown(caster, AdventurerConfig.SteelTrapAbilId, 3.0f);
          }
        });
      }
    }

    private static void TickTrapsAndBleeds()
    {
      if (!AdventurerState.Active)
      {
        return;
      }

      var now = AdventurerState.Clock;
      var hero = AdventurerState.Hero;

      for (var i = Traps.Count - 1; i >= 0; i--)
      {
        var t = Traps[i];
        if (!AdventurerUtil.IsAlive(t.Unit) || now >= t.ExpiresAt)
        {
          if (t.Unit != null && GetUnitTypeId(t.Unit) != 0)
          {
            RemoveUnit(t.Unit);
          }

          Traps.RemoveAt(i);
          continue;
        }

        if (now < t.ArmedAt)
        {
          continue;
        }

        var victim = FindTrapVictim(t.X, t.Y, 120f);
        if (victim != null)
        {
          if (Contracts.AqTunnelSabotageContract.IsActiveBurrower(victim))
          {
            if (t.Unit != null && GetUnitTypeId(t.Unit) != 0) RemoveUnit(t.Unit);
            Traps.RemoveAt(i);
            Contracts.AqTunnelSabotageContract.OnTrapSnap(victim);
            continue;
          }

          TriggerTrap(t, hero, victim);
          Traps.RemoveAt(i);
        }
      }

      for (var i = _bleeds.Count - 1; i >= 0; i--)
      {
        var b = _bleeds[i];
        if (b.TicksLeft <= 0 || !AdventurerUtil.IsAlive(b.Target))
        {
          _bleeds.RemoveAt(i);
          continue;
        }

        b.TicksLeft--;
        var dmg = b.DmgPerTick;
        if (BossFrame.IsBarOpen(b.Target))
        {
          dmg *= 0.10f;
        }

        var src = AdventurerUtil.IsAlive(b.Caster) ? b.Caster : b.Target;
        DealScriptedDamage(src, b.Target, dmg);
        DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Human\\HumanBlood\\HumanBloodFootman.mdl",
          GetUnitX(b.Target), GetUnitY(b.Target)));
      }
    }

    private static unit FindTrapVictim(float x, float y, float radius)
    {
      unit best = null;
      var bestDist = radius * radius;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitHidden(u) || BlzIsUnitInvulnerable(u)
            || (!IsUnitEnemy(u, AdventurerState.Owner) && !Contracts.AqTunnelSabotageContract.IsActiveBurrower(u))
            || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_FLYING))
        {
          continue;
        }

        var d = AdventurerUtil.DistSq(x, y, GetUnitX(u), GetUnitY(u));
        if (d <= bestDist)
        {
          bestDist = d;
          best = u;
        }
      }

      DestroyGroup(g);
      return best;
    }

    private static void TriggerTrap(TrapEntry t, unit hero, unit victim)
    {
      if (t.Unit != null && GetUnitTypeId(t.Unit) != 0)
      {
        RemoveUnit(t.Unit);
      }

      var vx = GetUnitX(victim);
      var vy = GetUnitY(victim);
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Human\\HumanBlood\\HumanBloodRifleman.mdl", vx, vy));
      DestroyEffect(AddSpecialEffect("Abilities\\Weapons\\Rifle\\RifleImpact.mdl", vx, vy));
      if (AdventurerState.IsHuman)
      {
        AdventurerUtil.FloatText(vx, vy, "SNAP!", 255, 110, 70, 1.3f);
      }

      var serrated = BrannTalents.Has(BrannTalentDefs.CrackTheShell) ? 1.35f : 1.0f;
      var pid = GetPlayerId(GetOwningPlayer(victim));
      var pvpScale = pid >= 0 && pid < 24 ? 0.50f : 1.0f;
      var burst = TrapBurst[t.Level - 1] * serrated * World.Waystations.TrapDamageFactor() * pvpScale;
      if (BossFrame.IsBarOpen(victim))
      {
        burst *= 0.10f;
      }

      var src = AdventurerUtil.IsAlive(hero) ? hero : victim;
      DealScriptedDamage(src, victim, burst);
      BossFrame.OnBreakPip(victim, true);

      if (AdventurerUtil.IsAlive(victim) && !IsUnitType(victim, UNIT_TYPE_MAGIC_IMMUNE)
          && !BrannTalents.IsBossArmored(victim) && AdventurerUtil.IsAlive(hero))
      {
        DummyCasterManager.GetGlobalDummyCaster().CastUnit(
          hero, AdventurerConfig.CompanionSlowId, ORDER_SLOW, 1, victim, DummyCastOriginType.Target);
      }

      if (AdventurerUtil.IsAlive(victim))
      {
        _bleeds.Add(new BleedEntry
        {
          Target = victim,
          Caster = hero,
          DmgPerTick = TrapDotPerTick[t.Level - 1] * serrated * World.Waystations.TrapDamageFactor() * pvpScale,
          TicksLeft = 12,
        });
      }
    }

    internal static void CastAirStrike(unit caster, float tx, float ty)
    {
      if (!AdventurerUtil.IsAlive(caster) || AdventurerState.Owner == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      if (World.Waystations.HasCooldownBonus)
      {
        var cdHero = caster;
        AdventurerUtil.Defer("brann airstrike waystation cd", () =>
        {
          if (AdventurerUtil.IsAlive(cdHero))
          {
            var rem = BlzGetUnitAbilityCooldownRemaining(cdHero, AdventurerConfig.AirStrikeAbilId);
            if (rem > 1f)
            {
              BlzStartUnitAbilityCooldown(cdHero, AdventurerConfig.AirStrikeAbilId, rem * World.Waystations.CooldownFactor());
            }
          }
        });
      }

      var lvl = GetUnitAbilityLevel(caster, AdventurerConfig.AirStrikeAbilId);
      if (lvl < 1) lvl = 1;
      if (lvl > 3) lvl = 3;

      var salvo = BrannTalents.Has(BrannTalentDefs.ExplorersBanner);
      var delay = salvo ? 3.5f : 5.0f;
      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var flyRad = AdventurerUtil.DistSq(cx, cy, tx, ty) > 64f ? Atan2(ty - cy, tx - cx) : 0f;

      // Dodgeable telegraph ring (radius 420) + countdown
      Cue.PlayNear(Cue.BossWarn, tx, ty);
      var ring = new List<effect>();
      ring.Add(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl", tx, ty));
      for (var k = 0; k < 12; k++)
      {
        var a = k * 0.5235988f;
        ring.Add(AddSpecialEffect("Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl",
          tx + 420f * Cos(a), ty + 420f * Sin(a)));
      }

      for (var i = 0; i < ring.Count; i++)
      {
        _activeEffects.Add(ring[i]);
      }

      AdventurerUtil.FloatText(tx, ty, "AIR STRIKE INCOMING!", 255, 160, 40, 2.0f);
      var countSteps = salvo ? 3 : 5;
      for (var s = 0; s < countSteps; s++)
      {
        var secLeft = countSteps - s;
        var wait = delay - secLeft;
        if (wait < 0.05f) wait = 0.05f;
        var label = I2S(secLeft) + "...";
        AdventurerUtil.After(wait, "brann airstrike cd", () =>
          AdventurerUtil.FloatText(tx, ty, label, 255, 200, 60, 0.9f));
      }

      // 1.8 s before impact: 5 parallel Ironforge Gyrocopters fly across the target zone
      var flySpawnAt = delay - 1.8f;
      if (flySpawnAt < 0.2f) flySpawnAt = 0.2f;
      AdventurerUtil.After(flySpawnAt, "brann gyro flyover", () => SpawnGyroSquadron(tx, ty, flyRad));

      // At impact: clear warning ring and execute 3.0 s carpet bomb (12 waves x 0.25 s)
      AdventurerUtil.After(delay, "brann airstrike start", () =>
      {
        for (var i = 0; i < ring.Count; i++)
        {
          DestroyEffect(ring[i]);
          _activeEffects.Remove(ring[i]);
        }

        StartCarpetBomb(caster, tx, ty, lvl, salvo);
      });
    }

    private static void SpawnGyroSquadron(float tx, float ty, float flyRad)
    {
      if (AdventurerState.Owner == null)
      {
        return;
      }

      var dx = Cos(flyRad);
      var dy = Sin(flyRad);
      var px = -dy;
      var py = dx;
      var facing = flyRad * 57.29578f;

      for (var i = 0; i < GyroLaneOffsets.Length; i++)
      {
        var lat = GyroLaneOffsets[i];
        var sx = tx - dx * 1050f + px * lat;
        var sy = ty - dy * 1050f + py * lat;
        var ex = tx + dx * 1250f + px * lat;
        var ey = ty + dy * 1250f + py * lat;
        var g = CreateUnit(AdventurerState.Owner, AdventurerConfig.GyrocopterUnitId, sx, sy, facing);
        if (g != null)
        {
          SetUnitFlyHeight(g, 260f, 0f);
          UnitApplyTimedLife(g, AdventurerConfig.TimedLifeBuffId, 5.2f);
          IssuePointOrder(g, "move", ex, ey);
        }
      }
    }

    private static void StartCarpetBomb(unit caster, float tx, float ty, int lvl, bool salvo)
    {
      var waveDmg = CarpetWaveDmg[lvl - 1] * (salvo ? 1.25f : 1.0f);
      for (var w = 0; w < 12; w++)
      {
        var waveIdx = w;
        var tWait = waveIdx * 0.25f;
        if (waveIdx == 0)
        {
          RunCarpetWave(caster, tx, ty, waveDmg, true);
        }
        else
        {
          AdventurerUtil.After(tWait, "brann carpet wave", () => RunCarpetWave(caster, tx, ty, waveDmg, false));
        }
      }

      // Level 2+: Centerpiece Stun Bomb drops at 1.2 s into the carpet bomb
      if (lvl >= 2)
      {
        AdventurerUtil.After(0.85f, "brann stunbomb drop", () =>
        {
          var rocket = AddSpecialEffect("war3mapImported\\DwarfDreadNaughtRocket.MDX", tx, ty);
          _activeEffects.Add(rocket);
          AdventurerUtil.After(0.40f, "brann stunbomb boom", () =>
          {
            DestroyEffect(rocket);
            _activeEffects.Remove(rocket);
            DetonateStunBomb(caster, tx, ty, StunBombDmg[lvl - 1]);
          });
        });
      }

      // Level 3: 8 s Burning Napalm after the 3 s carpet bomb finishes (burns enemies AND allies!)
      if (lvl >= 3)
      {
        AdventurerUtil.After(3.0f, "brann napalm start", () => StartNapalm(caster, tx, ty));
      }
    }

    private static void RunCarpetWave(unit caster, float tx, float ty, float waveDmg, bool stripPip)
    {
      // 3 mortar shells scattered inside radius 420
      for (var s = 0; s < 3; s++)
      {
        var ang = GetRandomReal(0f, 6.2831853f);
        var rad = SquareRoot(GetRandomReal(0f, 1f)) * 390f;
        var bx = tx + rad * Cos(ang);
        var by = ty + rad * Sin(ang);
        DestroyEffect(AddSpecialEffect("Abilities\\Weapons\\Mortar\\MortarMissile.mdl", bx, by));
        if (s == 0)
        {
          DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Other\\NeutralBuildingExplosion\\NeutralBuildingExplosion.mdl", bx, by));
        }
      }

      var owner = AdventurerState.Owner;
      if (owner == null)
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, tx, ty, 420f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitHidden(u) || BlzIsUnitInvulnerable(u)
            || !IsUnitEnemy(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        if (stripPip)
        {
          Dig.OnBreakPip(u);
          BossesStop3.OnForgeHit(u);
          BossFrame.OnBreakPip(u, true);
        }

        var pid = GetPlayerId(GetOwningPlayer(u));
        var dmg = pid >= 0 && pid < 24 ? waveDmg * 0.50f : waveDmg;
        if (BossFrame.IsBarOpen(u))
        {
          dmg *= 0.10f;
        }

        var src = AdventurerUtil.IsAlive(caster) ? caster : u;
        DealScriptedDamage(src, u, dmg);
      }

      DestroyGroup(g);
    }

    private static void DetonateStunBomb(unit caster, float tx, float ty, float bonusDmg)
    {
      DestroyEffect(AddSpecialEffect("war3mapImported\\WhiteChakraExplosion.mdx", tx, ty));
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl", tx, ty));
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", tx, ty));
      AdventurerUtil.FloatText(tx, ty, "STUN BOMB!", 120, 220, 255, 1.8f);

      var owner = AdventurerState.Owner;
      if (owner == null)
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, tx, ty, 260f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitHidden(u) || BlzIsUnitInvulnerable(u)
            || !IsUnitEnemy(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        BossFrame.OnBreakPip(u, true);
        var pid = GetPlayerId(GetOwningPlayer(u));
        var dmg = pid >= 0 && pid < 24 ? bonusDmg * 0.50f : bonusDmg;
        if (BossFrame.IsBarOpen(u))
        {
          dmg *= 0.10f;
        }

        var src = AdventurerUtil.IsAlive(caster) ? caster : u;
        DealScriptedDamage(src, u, dmg);

        if (AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && AdventurerUtil.IsAlive(caster))
        {
          DummyCasterManager.GetGlobalDummyCaster().CastUnit(
            caster, AdventurerConfig.AirStrikeStunId, ORDER_CREEP_THUNDERBOLT, 1, u, DummyCastOriginType.Target);
        }
      }

      DestroyGroup(g);
    }

    private static void StartNapalm(unit caster, float tx, float ty)
    {
      var fires = new List<effect>();
      fires.Add(AddSpecialEffect("war3mapImported\\AuraFire.mdx", tx, ty));
      fires.Add(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeEmbers.mdl", tx, ty));
      for (var k = 0; k < 6; k++)
      {
        var a = k * 1.0471976f;
        fires.Add(AddSpecialEffect("Environment\\LargeBuildingFire\\LargeBuildingFire2.mdl",
          tx + 240f * Cos(a), ty + 240f * Sin(a)));
      }

      for (var i = 0; i < fires.Count; i++)
      {
        _activeEffects.Add(fires[i]);
      }

      AdventurerUtil.FloatText(tx, ty, "NAPALM (BURNS ALLIES TOO!)", 255, 90, 40, 2.0f);

      for (var t = 0; t < 16; t++)
      {
        var wait = t * 0.5f;
        if (t == 0)
        {
          TickNapalm(caster, tx, ty);
        }
        else
        {
          AdventurerUtil.After(wait, "brann napalm tick", () => TickNapalm(caster, tx, ty));
        }
      }

      AdventurerUtil.After(8.0f, "brann napalm end", () =>
      {
        for (var i = 0; i < fires.Count; i++)
        {
          DestroyEffect(fires[i]);
          _activeEffects.Remove(fires[i]);
        }
      });
    }

    private static void TickNapalm(unit caster, float tx, float ty)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, tx, ty, 400f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitHidden(u) || BlzIsUnitInvulnerable(u)
            || IsUnitType(u, UNIT_TYPE_STRUCTURE) || u == AdventurerState.BeaconUnit)
        {
          continue;
        }

        // Burns ALL non-structure units in the zone -- BOTH enemies AND allies!
        var pid = GetPlayerId(GetOwningPlayer(u));
        var dmg = pid >= 0 && pid < 24 ? 15f : 30f; // 30/s vs players/allies, 60/s vs creeps/bosses
        if (BossFrame.IsBarOpen(u))
        {
          dmg *= 0.10f;
        }

        var src = AdventurerUtil.IsAlive(caster) ? caster : u;
        DealScriptedDamage(src, u, dmg);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\BreathOfFire\\BreathOfFireDamage.mdl",
          GetUnitX(u), GetUnitY(u)));
      }

      DestroyGroup(g);
    }

    private static void DealScriptedDamage(unit src, unit dst, float dmg)
    {
      if (dmg <= 0f || !AdventurerUtil.IsAlive(dst))
      {
        return;
      }

      BrannTalentHooks.ApplyingTalentBonusHit = true;
      try
      {
        UnitDamageTarget(src, dst, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      }
      finally
      {
        BrannTalentHooks.ApplyingTalentBonusHit = false;
      }
    }
  }
}
