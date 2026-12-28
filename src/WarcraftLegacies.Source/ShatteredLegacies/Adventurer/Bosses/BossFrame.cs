using System;
using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses
{
  // 0.89.0: Shared boss encounter framework.
  // Handles Telegraphs (cap 12), Break Bar (1-3 pips, 20 s non-Brann stun ICD), Weak Point (4% max HP / +25% allies),
  // Phase Gates (66%/33%), Rotating Beam (0.1 s timer cleanly stopped/destroyed), Leash/Reset, Credit, Core drops.
  internal sealed class BossEncounter
  {
    internal string Code;
    internal string Name;
    internal int Tier;               // 0..3 -> Tier I..IV
    internal bool LocalMode;
    internal bool Marches;           // true for B2 Stitches (does not leash/reset)
    internal unit Unit;
    internal float HomeX;
    internal float HomeY;
    internal float ArenaHalf;
    internal int CoreItemId;
    internal string WakeLine;
    internal string BreakLine;
    internal string FallLine;

    // Runtime encounter state
    internal bool Alive;
    internal bool Phase1Done;
    internal bool Phase2Done;
    internal bool InPhaseGate;
    internal int ActiveTelegraphs;
    internal float IdleSeconds;
    internal float Clock;
    internal float NextAttack1At;
    internal float NextAttack2At;
    internal float NextCircleAt;

    // Break Bar state
    internal bool BarOpen;
    internal int BarMaxPips;
    internal int BarPipsLeft;
    internal float BarEndsAt;
    internal bool BarEverBroken;
    internal float LastNonBrannStunAt = -99f;
    internal float LastBrannPipAt = -99f;
    internal Action<float> BarOnFinish; // passes fraction remaining (0..1)

    // Weak Point state
    internal bool WeakPointOpen;
    internal float WeakPointEndsAt;
    internal bool WeakPointShotUsed;
    internal effect WeakPointFx;

    // Rotating Beam (0.1 s own WC3 timer, always paused + destroyed on StopBeam / Cleanup)
    internal timer BeamTimer;
    internal float BeamAngle;
    internal float BeamEndsAt;
    internal float BeamLength;
    internal effect[] BeamFx = new effect[4];
    internal Dictionary<unit, float> BeamLastHit = new();

    // Credit & helpers
    internal float TotalDamageTaken;
    internal float BrannDamageDealt;
    internal int BrannBarsBroken;
    internal Dictionary<int, int> HelperUnits = new(); // slot -> how many different units of his took part
    internal HashSet<unit> HelpersSeen = new();
    internal bool CollapsedByItself; // 0.89.1: B2 at the end of his march -- nobody beat him, nobody is paid
    internal List<unit> Adds = new();
    internal List<effect> TempFx = new();

    // Optional encounter-specific tick and death hooks
    internal Action<BossEncounter> CustomTick;
    internal Action<BossEncounter> OnDefeated;
  }

  internal static class BossFrame
  {
    internal static List<BossEncounter> Active = new();
    internal static HashSet<string> DefeatedCodes = new();
    internal static int BossesDefeatedCount;
    internal static int ActiveBeamTimers;

    private static AiRepeat _tickTask;
    private static trigger _deathTrig;
    private static trigger _dmgTrig;
    private static bool _bonusHit;   // the extra damage of a Weak Point must not count as another hit
    private static int _stunId;
    private static int _pauseStunId;

    internal static void Setup()
    {
      if (_tickTask != null)
      {
        return;
      }

      _tickTask = AiApi.Every("brann bosses", 0.5f, TickAll);
      if (_deathTrig != null)
      {
        return; // after StopAll only the clock starts again: a second pair of triggers would pay and count twice
      }

      _stunId = FourCC("BSTN");
      _pauseStunId = FourCC("BPSE");
      _deathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_deathTrig, Player(PLAYER_NEUTRAL_AGGRESSIVE), EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(_deathTrig, () =>
      {
        var dead = GetTriggerUnit();
        var enc = FindByUnit(dead);
        if (enc != null)
        {
          AdventurerUtil.Defer("brann boss died", () => HandleDefeated(enc));
        }
      });

      _dmgTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_dmgTrig, Player(PLAYER_NEUTRAL_AGGRESSIVE), EVENT_PLAYER_UNIT_DAMAGED, null);
      TriggerAddAction(_dmgTrig, () =>
      {
        if (Active.Count > 0 && !_bonusHit) // every hit on any creep of the map comes through here
        {
          AiApi.Safe("brann boss dmg", OnBossDamaged);
        }
      });
    }

    internal static void StopAll()
    {
      for (var i = Active.Count - 1; i >= 0; i--)
      {
        CleanupEncounter(Active[i], true);
      }

      Active.Clear();
      _tickTask?.Stop();
      _tickTask = null;
    }

    // Pure Break Bar pip calculation for headless testing (B 7.2 rule 3)
    internal static int ApplyBreakPipPure(int pipsLeft, bool fromBrann, float nowClock, ref float lastNonBrannStunAt, out bool broken)
    {
      broken = false;
      if (pipsLeft <= 0)
      {
        return 0;
      }

      if (!fromBrann)
      {
        if (nowClock - lastNonBrannStunAt < BossConfig.NonBrannStunIcdSec)
        {
          return pipsLeft;
        }

        lastNonBrannStunAt = nowClock;
      }

      pipsLeft--;
      if (pipsLeft <= 0)
      {
        pipsLeft = 0;
        broken = true;
      }

      return pipsLeft;
    }

    // Pure Weak Point damage helper for headless testing (B 7.2 rule 4)
    internal static float ComputeWeakPointDamage(float bossMaxHp, bool isBrannShot, float baseDamage)
    {
      return isBrannShot ? bossMaxHp * BossConfig.WeakPointBrannPct : baseDamage * BossConfig.WeakPointAllyBonus;
    }

    // Pure Credit helper for headless testing (B 7.2 rule 8)
    internal static bool HasFullCredit(float brannDamage, float totalDamage, int barsBroken)
    {
      if (barsBroken >= BossConfig.CreditBarsBroken)
      {
        return true;
      }

      return totalDamage > 0f && (brannDamage / totalDamage) >= BossConfig.CreditDamageShare;
    }

    internal static BossEncounter Spawn(string code, string name, int unitTypeId, int tier, bool localMode,
      bool marches, float x, float y, float arenaHalf, int coreItemId,
      string wakeLine, string breakLine, string fallLine,
      Action<BossEncounter> customTick, Action<BossEncounter> onDefeated)
    {
      Setup();
      var existing = FindByCode(code);
      if (existing != null && existing.Alive)
      {
        return existing;
      }

      var idx = tier < 0 ? 0 : (tier > 3 ? 3 : tier);
      var hp = (int)(BossConfig.TierHp[idx] * BossConfig.BossPower * (localMode ? BossConfig.LocalModeHpFactor : 1f));
      var atk = (int)(BossConfig.TierAttack[idx] * BossConfig.BossPower);

      var u = AdventurerUtil.SpawnRoamer(unitTypeId, x, y, 270f);
      BlzSetUnitMaxHP(u, hp);
      SetUnitState(u, UNIT_STATE_LIFE, hp);
      BlzSetUnitBaseDamage(u, atk, 0);

      var enc = new BossEncounter
      {
        Code = code,
        Name = name,
        Tier = idx,
        LocalMode = localMode,
        Marches = marches,
        Unit = u,
        HomeX = x,
        HomeY = y,
        ArenaHalf = arenaHalf,
        CoreItemId = coreItemId,
        WakeLine = wakeLine,
        BreakLine = breakLine,
        FallLine = fallLine,
        Alive = true,
        NextAttack1At = 6f,
        NextAttack2At = 12f,
        NextCircleAt = 8f,
        CustomTick = customTick,
        OnDefeated = onDefeated
      };

      Active.Add(enc);
      NotifyArena(enc, wakeLine, true);
      PingNearbyGood(x, y, name + " has awakened!");
      AiApi.LogPin("boss spawned: " + code + " " + name + " tier=" + I2S(idx + 1) + " hp=" + I2S(hp) + " local=" + (localMode ? "1" : "0"));
      return enc;
    }

    internal static BossEncounter FindByCode(string code)
    {
      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Code == code)
        {
          return Active[i];
        }
      }

      return null;
    }

    internal static BossEncounter FindByUnit(unit u)
    {
      if (u == null)
      {
        return null;
      }

      for (var i = 0; i < Active.Count; i++)
      {
        if (Active[i].Unit == u)
        {
          return Active[i];
        }
      }

      return null;
    }

    // 0.89.1: the boss leaves (his siege is over): no reward, no core
    internal static void Dismiss(string code)
    {
      var enc = FindByCode(code);
      if (enc != null)
      {
        CleanupEncounter(enc, true);
        Active.Remove(enc);
      }
    }

    internal static bool IsHeroInAnyBossArena()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        return false;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      for (var i = 0; i < Active.Count; i++)
      {
        var e = Active[i];
        if (e.Alive && AdventurerUtil.IsAlive(e.Unit))
        {
          var r = e.ArenaHalf + 450f;
          if (AdventurerUtil.DistSq(hx, hy, GetUnitX(e.Unit), GetUnitY(e.Unit)) <= r * r)
          {
            return true;
          }
        }
      }

      return false;
    }

    // Called from Revival.cs when Brann dies (B 2.5: active boss heals 50%)
    internal static void OnBrannDied()
    {
      for (var i = 0; i < Active.Count; i++)
      {
        var e = Active[i];
        if (!e.Alive || !AdventurerUtil.IsAlive(e.Unit))
        {
          continue;
        }

        var maxHp = GetUnitState(e.Unit, UNIT_STATE_MAX_LIFE);
        var next = GetUnitState(e.Unit, UNIT_STATE_LIFE) + maxHp * BossConfig.BrannDeathBossHealPct;
        SetUnitState(e.Unit, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
      }
    }

    // Called from BrannSpells (Blunderbuss / Watcher Slam) or Titan Key gadget
    internal static bool OnBreakPip(unit target, bool fromBrann)
    {
      var enc = FindByUnit(target);
      if (enc == null || !enc.Alive)
      {
        return false;
      }

      // If Weak Point is open and this is Brann's shot, trigger 4% max HP burst (B 7.2 rule 4)
      if (fromBrann && enc.WeakPointOpen && !enc.WeakPointShotUsed && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        enc.WeakPointShotUsed = true;
        var burst = ComputeWeakPointDamage(GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE), true, 0f);
        UnitDamageTarget(AdventurerState.Hero, enc.Unit, burst, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl", GetUnitX(enc.Unit), GetUnitY(enc.Unit)));
        Tell.Now("Weak Point hit! (" + I2S(R2I(burst)) + " damage)");
        return true;
      }

      if (!enc.BarOpen)
      {
        return false;
      }

      if (fromBrann)
      {
        enc.LastBrannPipAt = enc.Clock;
      }

      enc.BarPipsLeft = ApplyBreakPipPure(enc.BarPipsLeft, fromBrann, enc.Clock, ref enc.LastNonBrannStunAt, out var broken);
      if (broken)
      {
        enc.BarOpen = false;
        enc.InPhaseGate = false;
        SetUnitInvulnerable(enc.Unit, false);
        StopBeam(enc);
        if (fromBrann)
        {
          enc.BrannBarsBroken++;
        }

        if (!enc.BarEverBroken)
        {
          enc.BarEverBroken = true;
          NotifyArena(enc, enc.BreakLine, false);
        }

        OpenWeakPoint(enc);
        var cb = enc.BarOnFinish;
        enc.BarOnFinish = null;
        cb?.Invoke(0f);
      }
      else
      {
        NoteFight(enc, enc.Name + " Break Bar: " + I2S(enc.BarPipsLeft) + " left.");
      }

      return true;
    }

    internal static void StartBreakBar(BossEncounter enc, int pips, float durationSec, bool phaseGate, Action<float> onFinish)
    {
      if (enc == null || !enc.Alive || enc.BarOpen)
      {
        return;
      }

      enc.BarOpen = true;
      enc.BarMaxPips = pips < 1 ? 1 : pips;
      enc.BarPipsLeft = enc.BarMaxPips;
      enc.BarEndsAt = enc.Clock + durationSec;
      enc.BarOnFinish = onFinish;
      enc.InPhaseGate = phaseGate && !enc.LocalMode;
      if (enc.InPhaseGate)
      {
        SetUnitInvulnerable(enc.Unit, true);
      }

      NoteFight(enc, enc.Name + " casts! Interrupt with Blunderbuss [Q], " + I2S(enc.BarMaxPips) + (enc.BarMaxPips == 1 ? " hit." : " hits."));
    }

    // 0.89.2: only while Brann is at the fight -- Ironforge fought Ironaya and he read it on the other side of the world
    private static void NoteFight(BossEncounter enc, string text)
    {
      if (enc.Unit != null && AdventurerUtil.HeroWithin(GetUnitX(enc.Unit), GetUnitY(enc.Unit), 2000f))
      {
        Tell.Now(text);
      }
    }

    internal static void OpenWeakPoint(BossEncounter enc)
    {
      if (enc == null || !enc.Alive)
      {
        return;
      }

      enc.WeakPointOpen = true;
      enc.WeakPointShotUsed = false;
      enc.WeakPointEndsAt = enc.Clock + BossConfig.WeakPointDurationSec;
      if (enc.WeakPointFx != null)
      {
        DestroyEffect(enc.WeakPointFx);
      }

      enc.WeakPointFx = AddSpecialEffectTarget("Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl", enc.Unit, "overhead");
    }

    // Standard delayed telegraph circle (T2: 350 radius, 2.0 s, max 12 active per arena)
    internal static void TelegraphCircle(BossEncounter enc, float x, float y, float radius, float delay, float heroFlatDmg)
    {
      if (enc == null || !enc.Alive || enc.ActiveTelegraphs >= BossConfig.MaxTelegraphsPerArena)
      {
        return;
      }

      enc.ActiveTelegraphs++;
      var fx = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl", x, y);
      AdventurerUtil.After(delay, "brann boss circle", () =>
      {
        DestroyEffect(fx);
        enc.ActiveTelegraphs = enc.ActiveTelegraphs > 0 ? enc.ActiveTelegraphs - 1 : 0;
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
        {
          return;
        }

        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl", x, y));
        DealTelegraphDamage(enc, x, y, radius, heroFlatDmg);
      });
    }

    // Delayed telegraph cone (e.g. B1 Ironaya Arcing Smash: 120 deg, 1.2 s)
    internal static void TelegraphCone(BossEncounter enc, float dirRad, float range, float halfAngleRad, float delay,
      float heroFlatDmg, Action<int> onResult)
    {
      if (enc == null || !enc.Alive || enc.ActiveTelegraphs >= BossConfig.MaxTelegraphsPerArena)
      {
        return;
      }

      enc.ActiveTelegraphs++;
      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      var fx = AddSpecialEffect("Abilities\\Spells\\Orc\\Shockwave\\ShockwaveMissile.mdl",
        bx + Cos(dirRad) * 180f, by + Sin(dirRad) * 180f);
      AdventurerUtil.After(delay, "brann boss cone", () =>
      {
        DestroyEffect(fx);
        enc.ActiveTelegraphs = enc.ActiveTelegraphs > 0 ? enc.ActiveTelegraphs - 1 : 0;
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
        {
          return;
        }

        var hits = 0;
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, bx, by, range, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (!IsBossTarget(u))
          {
            continue;
          }

          var ang = Atan2(GetUnitY(u) - by, GetUnitX(u) - bx);
          var diff = AngleDiff(ang, dirRad);
          if (diff <= halfAngleRad)
          {
            hits++;
            ApplyTierHit(enc, u, heroFlatDmg);
          }
        }

        DestroyGroup(g);
        onResult?.Invoke(hits);
      });
    }

    // Rotating beam (B 7.2 rule 6: 2.0 s windup, 36 deg/s, 0.1 s own WC3 timer cleanly stopped/destroyed)
    internal static void StartRotatingBeam(BossEncounter enc)
    {
      if (enc == null || !enc.Alive)
      {
        return;
      }

      StopBeam(enc);
      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      var hero = AdventurerState.Hero;
      enc.BeamAngle = AdventurerUtil.IsAlive(hero) ? Atan2(GetUnitY(hero) - by, GetUnitX(hero) - bx) : 0f;
      enc.BeamLength = enc.ArenaHalf < 400f ? BossConfig.BeamShortLength : BossConfig.BeamLength;
      enc.BeamEndsAt = enc.Clock + BossConfig.BeamWindupSec + BossConfig.BeamDurationSec;
      enc.BeamLastHit.Clear();

      var windFx = AddSpecialEffect("Abilities\\Spells\\Human\\Flare\\FlareTarget.mdl",
        bx + Cos(enc.BeamAngle) * 260f, by + Sin(enc.BeamAngle) * 260f);

      AdventurerUtil.After(BossConfig.BeamWindupSec, "brann beam start", () =>
      {
        DestroyEffect(windFx);
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit) || !enc.BarOpen)
        {
          return;
        }

        for (var k = 0; k < 4; k++)
        {
          enc.BeamFx[k] = AddSpecialEffect("Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl", bx, by);
        }

        // Period 0.10 s (< 0.25 s scheduler quantum): uses its own WC3 timer (AGENTS rule 6), always stopped on end.
        var t = CreateTimer();
        enc.BeamTimer = t;
        ActiveBeamTimers++;
        TimerStart(t, BossConfig.BeamTickSec, true, () => AiApi.Safe("brann beam tick", () => TickBeam(enc)));
      });
    }

    internal static void StopBeam(BossEncounter enc)
    {
      if (enc == null)
      {
        return;
      }

      if (enc.BeamTimer != null)
      {
        PauseTimer(enc.BeamTimer);
        DestroyTimer(enc.BeamTimer);
        enc.BeamTimer = null;
        ActiveBeamTimers = ActiveBeamTimers > 0 ? ActiveBeamTimers - 1 : 0;
      }

      for (var k = 0; k < enc.BeamFx.Length; k++)
      {
        if (enc.BeamFx[k] != null)
        {
          DestroyEffect(enc.BeamFx[k]);
          enc.BeamFx[k] = null;
        }
      }
    }

    private static void TickBeam(BossEncounter enc)
    {
      if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit) || enc.Clock >= enc.BeamEndsAt)
      {
        StopBeam(enc);
        return;
      }

      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      enc.BeamAngle += (BossConfig.BeamDegPerSec * 0.01745329f) * BossConfig.BeamTickSec;
      var dx = Cos(enc.BeamAngle);
      var dy = Sin(enc.BeamAngle);

      for (var k = 0; k < 4; k++)
      {
        if (enc.BeamFx[k] != null)
        {
          var dist = enc.BeamLength * (k + 1) * 0.25f;
          BlzSetSpecialEffectPosition(enc.BeamFx[k], bx + dx * dist, by + dy * dist, 60f);
        }
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, bx, by, enc.BeamLength, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsBossTarget(u))
        {
          continue;
        }

        var vx = GetUnitX(u) - bx;
        var vy = GetUnitY(u) - by;
        var proj = vx * dx + vy * dy;
        if (proj < 0f || proj > enc.BeamLength)
        {
          continue;
        }

        var perp = vx * dy - vy * dx;
        if (perp < 0f) perp = -perp;
        if (perp > BossConfig.BeamWidth * 0.5f)
        {
          continue;
        }

        if (enc.BeamLastHit.TryGetValue(u, out var last) && enc.Clock - last < BossConfig.BeamHitCooldownSec)
        {
          continue;
        }

        enc.BeamLastHit[u] = enc.Clock;
        var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
        var dmg = IsUnitType(u, UNIT_TYPE_HERO)
          ? maxHp * BossConfig.BeamHeroDmgPct + BossConfig.BeamHeroFlatDmg
          : maxHp * BossConfig.BeamUnitDmgPct;
        if (enc.LocalMode)
        {
          dmg *= BossConfig.LocalModeAoeFactor;
        }

        UnitDamageTarget(enc.Unit, u, dmg, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      }

      DestroyGroup(g);
    }

    private static void TickAll()
    {
      for (var i = Active.Count - 1; i >= 0; i--)
      {
        if (i >= Active.Count)
        {
          continue; // a contract or an insurgency that ended with the boss before removed this one, too
        }

        var enc = Active[i];
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
        {
          if (enc.Alive && GetUnitTypeId(enc.Unit) != 0)
          {
            HandleDefeated(enc); // dead, but the death event has not been worked off yet: the reward must not get lost
            continue;
          }

          CleanupEncounter(enc, false);
          Active.Remove(enc);
          continue;
        }

        enc.Clock += 0.5f;
        PruneAdds(enc);

        // a stun of anybody else takes a pip as well (B 7.2 rule 3); Brann's own shots are counted when they hit
        if (enc.BarOpen && enc.Clock - enc.LastBrannPipAt > 3f
            && (GetUnitAbilityLevel(enc.Unit, _stunId) > 0 || GetUnitAbilityLevel(enc.Unit, _pauseStunId) > 0))
        {
          OnBreakPip(enc.Unit, false);
        }

        // Weak Point timeout
        if (enc.WeakPointOpen && enc.Clock >= enc.WeakPointEndsAt)
        {
          enc.WeakPointOpen = false;
          if (enc.WeakPointFx != null)
          {
            DestroyEffect(enc.WeakPointFx);
            enc.WeakPointFx = null;
          }
        }

        // Break Bar expiry (partial effect based on remaining pips)
        if (enc.BarOpen && enc.Clock >= enc.BarEndsAt)
        {
          enc.BarOpen = false;
          enc.InPhaseGate = false;
          SetUnitInvulnerable(enc.Unit, false);
          StopBeam(enc);
          var frac = enc.BarMaxPips > 0 ? enc.BarPipsLeft / (float)enc.BarMaxPips : 1f;
          var cb = enc.BarOnFinish;
          enc.BarOnFinish = null;
          cb?.Invoke(frac);
        }

        // Leash / reset if no enemies within 1000 for 12 s (unless boss marches like B2 Stitches)
        var bx = GetUnitX(enc.Unit);
        var by = GetUnitY(enc.Unit);
        var enemies = CountEnemiesAndFindCluster(bx, by, 1000f, out var cx, out var cy);
        if (!enc.Marches)
        {
          if (enemies == 0)
          {
            enc.IdleSeconds += 0.5f;
            if (enc.IdleSeconds >= BossConfig.LeashSeconds)
            {
              if (AdventurerUtil.DistSq(bx, by, enc.HomeX, enc.HomeY) > 200f * 200f)
              {
                IssuePointOrder(enc.Unit, "move", enc.HomeX, enc.HomeY);
              }

              var maxHp = GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
              var hp = GetUnitState(enc.Unit, UNIT_STATE_LIFE) + maxHp * BossConfig.LeashHealPerSec * 0.5f;
              SetUnitState(enc.Unit, UNIT_STATE_LIFE, hp < maxHp ? hp : maxHp);
            }
          }
          else
          {
            enc.IdleSeconds = 0f;
          }
        }

        // Standard anti-army circle every 10 s on largest unit cluster (B 7.2 rule 2)
        if (enemies > 0 && enc.Clock >= enc.NextCircleAt)
        {
          enc.NextCircleAt = enc.Clock + 10f;
          TelegraphCircle(enc, cx, cy, BossConfig.StandardCircleRadius, BossConfig.StandardCircleDelay, 0f);
        }

        enc.CustomTick?.Invoke(enc);
      }
    }

    private static void OnBossDamaged()
    {
      var dst = BlzGetEventDamageTarget();
      var enc = FindByUnit(dst);
      if (enc == null || !enc.Alive)
      {
        return;
      }

      var src = GetEventDamageSource();
      var dmg = GetEventDamage();
      if (dmg <= 0f)
      {
        return;
      }

      enc.TotalDamageTaken += dmg;
      if (src != null)
      {
        var pid = GetPlayerId(GetOwningPlayer(src));
        if (pid == AdventurerConfig.BrannSlot)
        {
          enc.BrannDamageDealt += dmg;
        }
        else if (pid >= 0 && pid < 24)
        {
          if (enc.HelpersSeen.Add(src))
          {
            enc.HelperUnits[pid] = (enc.HelperUnits.TryGetValue(pid, out var c) ? c : 0) + 1;
          }

          if (enc.WeakPointOpen)
          {
            // Allies deal +25% bonus while Weak Point is open
            // (guarded: this damage is an event of its own -- without the flag it called itself until the game stopped)
            _bonusHit = true;
            UnitDamageTarget(src, enc.Unit, dmg * (BossConfig.WeakPointAllyBonus - 1f), false, false, ATTACK_TYPE_HERO,
              DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
            _bonusHit = false;
          }
        }
      }
    }

    private static void HandleDefeated(BossEncounter enc)
    {
      if (!enc.Alive)
      {
        return;
      }

      enc.Alive = false;
      if (enc.CollapsedByItself)
      {
        CleanupEncounter(enc, false);
        Active.Remove(enc);
        return;
      }

      DefeatedCodes.Add(enc.Code);
      BossesDefeatedCount++;
      NotifyArena(enc, enc.FallLine, false);

      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);

      // Brann credit & reward (B 7.2 rule 8)
      if (AdventurerState.Active && AdventurerState.Owner != null)
      {
        var full = HasFullCredit(enc.BrannDamageDealt, enc.TotalDamageTaken, enc.BrannBarsBroken);
        var gold = BossConfig.TierGold[enc.Tier] / (full ? 1 : 2);
        var xp = BossConfig.TierXp[enc.Tier] / (full ? 1 : 2);
        SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD,
          GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD) + gold);
        Favor.Add(BossConfig.BossFavorReward, "Boss " + enc.Name);
        if (AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          AddHeroXP(AdventurerState.Hero, xp, true);
        }

        if (enc.CoreItemId != 0)
        {
          var core = CreateItem(enc.CoreItemId, bx, by);
          SetItemDroppable(core, true);
          SetItemInvulnerable(core, true);
          Tell.NoteBrann(enc.Name + " defeated! Dropped boss core (+" + I2S(gold) + "g, +" + I2S(BossConfig.BossFavorReward) + " Favor).");
        }
      }

      // Helper faction gold (5g per participating unit, max 100g)
      for (var pid = 0; pid < 24; pid++)
      {
        if (enc.HelperUnits.TryGetValue(pid, out var helped))
        {
          var bonus = helped * BossConfig.HelperGoldPerUnit;
          AdventurerUtil.AddGold(Player(pid), bonus > BossConfig.HelperGoldCap ? BossConfig.HelperGoldCap : bonus);
        }
      }

      var onDef = enc.OnDefeated;
      CleanupEncounter(enc, false);
      Active.Remove(enc);
      onDef?.Invoke(enc);
      ContractEngine.NotifyBossDefeated(enc.Code);
      InsurgencyDirector.NoteBossDefeated(enc.Code);
    }

    private static void PruneAdds(BossEncounter enc)
    {
      for (var i = enc.Adds.Count - 1; i >= 0; i--)
      {
        if (!AdventurerUtil.IsAlive(enc.Adds[i]))
        {
          enc.Adds.RemoveAt(i);
        }
      }
    }

    private static void CleanupEncounter(BossEncounter enc, bool removeBossUnit)
    {
      enc.Alive = false;
      StopBeam(enc);
      if (enc.WeakPointFx != null)
      {
        DestroyEffect(enc.WeakPointFx);
        enc.WeakPointFx = null;
      }

      for (var i = 0; i < enc.Adds.Count; i++)
      {
        var a = enc.Adds[i];
        if (a != null && GetUnitTypeId(a) != 0)
        {
          RemoveUnit(a);
        }
      }

      enc.Adds.Clear();

      for (var i = 0; i < enc.TempFx.Count; i++)
      {
        DestroyEffect(enc.TempFx[i]);
      }

      enc.TempFx.Clear();

      if (removeBossUnit && enc.Unit != null && GetUnitTypeId(enc.Unit) != 0)
      {
        RemoveUnit(enc.Unit);
      }
    }

    private static void DealTelegraphDamage(BossEncounter enc, float x, float y, float radius, float heroFlatDmg)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsBossTarget(u))
        {
          ApplyTierHit(enc, u, heroFlatDmg);
        }
      }

      DestroyGroup(g);
    }

    private static void ApplyTierHit(BossEncounter enc, unit u, float heroFlatDmg)
    {
      var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
      float dmg;
      if (IsUnitType(u, UNIT_TYPE_HERO))
      {
        dmg = heroFlatDmg > 0f ? heroFlatDmg : maxHp * BossConfig.TierHeroAoePct[enc.Tier];
      }
      else
      {
        dmg = maxHp * BossConfig.TierUnitAoePct[enc.Tier];
      }

      if (enc.LocalMode)
      {
        dmg *= BossConfig.LocalModeAoeFactor;
      }

      UnitDamageTarget(enc.Unit, u, dmg, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
    }

    private static bool IsBossTarget(unit u)
    {
      if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
      {
        return false;
      }

      var pid = GetPlayerId(GetOwningPlayer(u));
      return pid >= 0 && pid < 24;
    }

    private static int CountEnemiesAndFindCluster(float bx, float by, float range, out float cx, out float cy)
    {
      cx = bx;
      cy = by;
      var sumX = 0f;
      var sumY = 0f;
      var cnt = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, bx, by, range, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsBossTarget(u))
        {
          continue;
        }

        sumX += GetUnitX(u);
        sumY += GetUnitY(u);
        cnt++;
      }

      DestroyGroup(g);
      if (cnt > 0)
      {
        cx = sumX / cnt;
        cy = sumY / cnt;
      }

      return cnt;
    }

    private static void NotifyArena(BossEncounter enc, string lineKey, bool ping)
    {
      if (string.IsNullOrEmpty(lineKey))
      {
        return;
      }

      var text = Tell.GetText(lineKey);
      if (string.IsNullOrEmpty(text))
      {
        return;
      }

      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (i == AdventurerConfig.BrannSlot || HasUnitNear(p, bx, by, 1600f))
        {
          Tell.Alarm(p, lineKey, enc.Name + ": " + text, ping, bx, by);
        }
      }
    }

    private static void PingNearbyGood(float x, float y, string msg)
    {
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (Diplomacy.IsGoodSide(p) && HasUnitNear(p, x, y, 6000f))
        {
          Tell.Alarm(p, "boss_wake", msg, true, x, y);
        }
      }
    }

    private static bool HasUnitNear(player p, float x, float y, float range)
    {
      var found = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, range, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && AdventurerUtil.IsAlive(u))
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }

    private static float AngleDiff(float a, float b)
    {
      var d = a - b;
      while (d > 3.1415926f) d -= 6.2831853f;
      while (d < -3.1415926f) d += 6.2831853f;
      return d < 0f ? -d : d;
    }

    internal static void ResetForTest()
    {
      StopAll();
      DefeatedCodes.Clear();
      BossesDefeatedCount = 0;
      ActiveBeamTimers = 0;
    }
  }
}
