using System;
using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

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
    internal float BaseFullHp;
    internal int ScaledPlayers;
    internal float StunEndsAt;
    internal float LastBarFloatAt;

    // Break Bar state
    internal bool BarOpen;
    internal int BarMaxPips;
    internal int BarPipsLeft;
    internal float BarEndsAt;
    internal bool BarEverBroken;
    internal float LastNonBrannStunAt = -99f;
    internal float LastBrannPipAt = -99f;
    internal Action<float> BarOnFinish; // passes fraction remaining (0..1)
    internal effect ShieldFx;
    internal texttag StatusTag; // 0.89.5: single stationary overhead bar for Shield / Weak Point / Pylons
    internal string CustomStatusText;

    // Per-boss telegraph visual theme
    internal string MarkerFx;
    internal string CenterWarnFx;
    internal string ImpactFx;

    // Weak Point state
    internal bool WeakPointOpen;
    internal float WeakPointEndsAt;
    internal bool WeakPointShotUsed;
    internal effect WeakPointFx;

    // Rotating Beam (0.1 s own WC3 timer, always paused + destroyed on StopBeam / Cleanup)
    internal timer BeamTimer;
    internal int BeamSeq;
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
    internal static bool ApplyingTelegraphDamage;
    internal static int ActiveBeamTimers;

    internal static bool IsInAnyBossArena(float x, float y)
    {
      for (var i = 0; i < Active.Count; i++)
      {
        var b = Active[i];
        if (!b.Alive || b.Marches || b.ArenaHalf <= 0f)
        {
          continue;
        }

        var dx = x - b.HomeX;
        if (dx < 0f) dx = -dx;
        var dy = y - b.HomeY;
        if (dy < 0f) dy = -dy;
        if (dx <= b.ArenaHalf && dy <= b.ArenaHalf)
        {
          return true;
        }
      }

      return false;
    }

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

    // Pure Weak Point damage helper for headless testing (B 7.2 rule 4 + Weak Point Savant talent)
    internal static float ComputeWeakPointDamage(float bossMaxHp, bool isBrannShot, float baseDamage)
    {
      return isBrannShot
        ? bossMaxHp * Brann.BrannTalents.WeakPointBrannPct()
        : baseDamage * Brann.BrannTalents.WeakPointAllyBonus();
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
      var fullHp = BossConfig.TierHp[idx] * BossConfig.BossPower * (localMode ? BossConfig.LocalModeHpFactor : 1f);
      var players = CountPlayersNear(x, y, 1500f);
      if (players < 1)
      {
        players = 1;
      }

      var hpFactor = Features.BrannNewBosses ? HelperHpFactor(players) : 1f;
      var hp = (int)(fullHp * hpFactor);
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
        BaseFullHp = fullHp,
        ScaledPlayers = players,
        NextAttack1At = 6f,
        NextAttack2At = 12f,
        NextCircleAt = 8f,
        CustomTick = customTick,
        OnDefeated = onDefeated
      };

      AssignFxTheme(enc);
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

    internal static bool ApplyingWeakPointBurst;

    internal static bool IsBarOpen(unit u)
    {
      if (u == null)
      {
        return false;
      }

      for (var i = 0; i < Active.Count; i++)
      {
        var e = Active[i];
        if (e.Alive && e.BarOpen && e.Unit == u)
        {
          return true;
        }
      }

      return false;
    }

    internal static bool HasOpenBarNear(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return false;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      for (var i = 0; i < Active.Count; i++)
      {
        var e = Active[i];
        if (e.Alive && e.BarOpen && AdventurerUtil.IsAlive(e.Unit)
            && AdventurerUtil.DistSq(hx, hy, GetUnitX(e.Unit), GetUnitY(e.Unit)) <= 1200f * 1200f)
        {
          return true;
        }
      }

      return false;
    }

    // Called from Revival.cs when Brann dies (D4: only the boss within 1500 heals, by 25%)
    internal static void OnBrannDied()
    {
      var hero = AdventurerState.Hero;
      var hasPos = hero != null && GetUnitTypeId(hero) != 0;
      var hx = hasPos ? GetUnitX(hero) : 0f;
      var hy = hasPos ? GetUnitY(hero) : 0f;

      for (var i = 0; i < Active.Count; i++)
      {
        var e = Active[i];
        if (!e.Alive || !AdventurerUtil.IsAlive(e.Unit))
        {
          continue;
        }

        if (hasPos && AdventurerUtil.DistSq(hx, hy, GetUnitX(e.Unit), GetUnitY(e.Unit)) > 1500f * 1500f)
        {
          continue;
        }

        var maxHp = GetUnitState(e.Unit, UNIT_STATE_MAX_LIFE);
        var next = GetUnitState(e.Unit, UNIT_STATE_LIFE) + maxHp * 0.25f;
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

      // If Weak Point is open (and Break Bar is NOT currently blocking damage), trigger Weak Point burst (A14)
      if (fromBrann && !enc.BarOpen && enc.WeakPointOpen && !enc.WeakPointShotUsed && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        enc.WeakPointShotUsed = true;
        var burst = ComputeWeakPointDamage(GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE), true, 0f);
        ApplyingWeakPointBurst = true;
        try
        {
          UnitDamageTarget(AdventurerState.Hero, enc.Unit, burst, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
        }
        finally
        {
          ApplyingWeakPointBurst = false;
        }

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
        DestroyShieldFx(enc);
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

        var bx = GetUnitX(enc.Unit);
        var by = GetUnitY(enc.Unit);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\DispelMagic\\DispelMagicTarget.mdl", bx, by));
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl", bx, by));
        AdventurerUtil.FloatText(bx, by, "SHIELD BROKEN! STUNNED!", 255, 220, 80, 2.0f);

        OpenWeakPoint(enc);
        if (Features.BrannNewBosses)
        {
          StunBoss(enc, BossConfig.BarStunDurationSec);
        }

        Cue.PlayNear(Cue.BarBreak, bx, by);
        var cb = enc.BarOnFinish;
        enc.BarOnFinish = null;
        cb?.Invoke(0f);
      }
      else
      {
        var hitStep = enc.BarMaxPips - enc.BarPipsLeft;
        Cue.PlayNear(Cue.BarHit, GetUnitX(enc.Unit), GetUnitY(enc.Unit), 1500f, hitStep);
        FloatBarPips(enc);
        NoteFight(enc, enc.Name + " Shield: " + I2S(enc.BarPipsLeft) + "/" + I2S(enc.BarMaxPips) + " left (hit with Q!).");
      }

      return true;
    }

    internal static float HelperHpFactor(int players)
    {
      if (players <= 1) return 0.40f;
      if (players == 2) return 0.70f;
      return 1.00f;
    }

    internal static int HelperBarPips(float x, float y)
    {
      var others = CountOtherPlayersNear(x, y, 1500f);
      return others >= 2 ? 5 : 3;
    }

    internal static void StunBoss(BossEncounter enc, float seconds)
    {
      if (enc == null || !enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
      {
        return;
      }

      PauseUnit(enc.Unit, true);
      var until = enc.Clock + seconds;
      if (until > enc.StunEndsAt)
      {
        enc.StunEndsAt = until;
      }
    }

    private static void AssignFxTheme(BossEncounter enc)
    {
      if (enc.Code == "B1")
      {
        enc.MarkerFx = "Abilities\\Weapons\\AncestralGuardianMissile\\AncestralGuardianMissile.mdl";
        enc.CenterWarnFx = "Abilities\\Spells\\Human\\MagicSentry\\MagicSentryCaster.mdl";
        enc.ImpactFx = "Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl";
      }
      else if (enc.Code == "B2")
      {
        enc.MarkerFx = "Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudTarget.mdl";
        enc.CenterWarnFx = "Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudTarget.mdl";
        enc.ImpactFx = "Abilities\\Spells\\Undead\\DeathCoil\\DeathCoilSpecialArt.mdl";
      }
      else if (enc.Code == "B3")
      {
        enc.MarkerFx = "Abilities\\Weapons\\FarseerMissile\\FarseerMissile.mdl";
        enc.CenterWarnFx = "Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl";
        enc.ImpactFx = "Objects\\Spawnmodels\\Other\\NeutralBuildingExplosion\\NeutralBuildingExplosion.mdl";
      }
      else if (enc.Code == "B4")
      {
        enc.MarkerFx = "Abilities\\Spells\\Undead\\DarkRitual\\DarkRitualTarget.mdl";
        enc.CenterWarnFx = "Abilities\\Spells\\Demon\\RainOfFire\\RainOfFireTarget.mdl";
        enc.ImpactFx = "Abilities\\Spells\\Undead\\DeathAndDecay\\DeathAndDecayTarget.mdl";
      }
      else if (enc.Code == "B11a")
      {
        enc.MarkerFx = "Abilities\\Spells\\Undead\\FrostNova\\FrostNovaTarget.mdl";
        enc.CenterWarnFx = "Abilities\\Spells\\Undead\\FreezingBreath\\FreezingBreathTargetArt.mdl";
        enc.ImpactFx = "Abilities\\Spells\\Other\\CrushingWave\\CrushingWaveDamage.mdl";
      }
      else if (enc.Code == "B11b")
      {
        enc.MarkerFx = "Abilities\\Spells\\Human\\Brilliance\\Brilliance.mdl";
        enc.CenterWarnFx = "Abilities\\Spells\\Other\\CrushingWave\\CrushingWaveDamage.mdl";
        enc.ImpactFx = "Abilities\\Spells\\Other\\CrushingWave\\CrushingWaveDamage.mdl";
      }
      else
      {
        enc.MarkerFx = "Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl";
        enc.CenterWarnFx = "Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl";
        enc.ImpactFx = "Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl";
      }
    }

    private static void DestroyShieldFx(BossEncounter enc)
    {
      if (enc != null && enc.ShieldFx != null)
      {
        DestroyEffect(enc.ShieldFx);
        enc.ShieldFx = null;
      }
    }

    internal static void DestroyStatusTag(BossEncounter enc)
    {
      if (enc != null && enc.StatusTag != null)
      {
        DestroyTextTag(enc.StatusTag);
        enc.StatusTag = null;
      }
    }

    private static void UpdateStatusTag(BossEncounter enc)
    {
      if (enc == null || !enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
      {
        DestroyStatusTag(enc);
        return;
      }

      string text = null;
      if (!string.IsNullOrEmpty(enc.CustomStatusText))
      {
        text = enc.CustomStatusText;
      }
      else if (enc.BarOpen)
      {
        var rem = R2I(enc.BarEndsAt - enc.Clock + 0.5f);
        if (rem < 0) rem = 0;
        var bar = "";
        for (var k = 0; k < enc.BarMaxPips; k++)
        {
          bar += k < enc.BarPipsLeft ? "#" : ".";
        }

        text = "|cff50e0ff[" + bar + "] SHIELD (" + I2S(enc.BarPipsLeft) + " left, " + I2S(rem) + "s) - Cast Spells / Q to Break!|r";
      }
      else if (enc.WeakPointOpen)
      {
        var rem = R2I(enc.WeakPointEndsAt - enc.Clock + 0.5f);
        if (rem < 0) rem = 0;
        text = "|cffffd040>>> WEAK POINT (" + I2S(rem) + "s) - Hit with Q! <<<|r";
      }

      if (text == null)
      {
        DestroyStatusTag(enc);
        return;
      }

      if (enc.StatusTag == null)
      {
        enc.StatusTag = CreateTextTag();
        SetTextTagPermanent(enc.StatusTag, true);
      }

      SetTextTagText(enc.StatusTag, text, 0.025f);
      SetTextTagPos(enc.StatusTag, GetUnitX(enc.Unit) - 140f, GetUnitY(enc.Unit), 160f);
      SetTextTagVisibility(enc.StatusTag, true);
    }

    private static void FloatBarPips(BossEncounter enc)
    {
      UpdateStatusTag(enc);
    }

    internal static void StartBreakBar(BossEncounter enc, int pips, float durationSec, bool phaseGate, Action<float> onFinish)
    {
      if (enc == null || !enc.Alive || enc.BarOpen)
      {
        return;
      }

      var actualPips = Features.BrannNewBosses
        ? HelperBarPips(GetUnitX(enc.Unit), GetUnitY(enc.Unit))
        : (pips < 1 ? 1 : pips);

      enc.BarOpen = true;
      enc.BarMaxPips = actualPips;
      enc.BarPipsLeft = actualPips;
      enc.BarEndsAt = enc.Clock + durationSec;
      enc.LastBarFloatAt = enc.Clock;
      enc.BarOnFinish = onFinish;
      enc.InPhaseGate = phaseGate && !enc.LocalMode;
      // E8: never make the boss invulnerable while the bar is open (Q cannot target invulnerable units);
      // DamageRules applies 90% damage reduction to all hits while IsBarOpen(dst) is true.

      DestroyShieldFx(enc);
      enc.ShieldFx = AddSpecialEffectTarget("Abilities\\Spells\\Human\\ManaShield\\ManaShieldCaster.mdl", enc.Unit, "origin");

      // Section 7: when a Break Bar opens, Q is ready at once
      if (Features.BrannNewBosses && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        BlzEndUnitAbilityCooldown(AdventurerState.Hero, AdventurerConfig.BlunderbussId);
      }

      FloatBarPips(enc);
      Cue.PlayNear(Cue.BarOpen, GetUnitX(enc.Unit), GetUnitY(enc.Unit));
      NoteFight(enc, enc.Name + " raised a Shield (" + I2S(enc.BarMaxPips) + " hits)! Interrupt with Blunderbuss [Q].");
    }

    // 0.89.2: only while Brann is at the fight -- Ironforge fought Ironaya and he read it on the other side of the world
    private static void NoteFight(BossEncounter enc, string text)
    {
      if (enc.Unit != null && AdventurerUtil.HeroWithin(GetUnitX(enc.Unit), GetUnitY(enc.Unit), 2000f))
      {
        Tell.Now(text);
      }
    }

    internal static void OpenWeakPoint(BossEncounter enc, float durationOverride = 0f)
    {
      if (enc == null || !enc.Alive)
      {
        return;
      }

      var dur = durationOverride > 0f ? durationOverride : Brann.BrannTalents.WeakPointDurationSec();
      enc.WeakPointOpen = true;
      enc.WeakPointShotUsed = false;
      enc.WeakPointEndsAt = enc.Clock + dur;
      if (enc.WeakPointFx != null)
      {
        DestroyEffect(enc.WeakPointFx);
      }

      enc.WeakPointFx = AddSpecialEffectTarget("Abilities\\Spells\\Human\\InnerFire\\InnerFireTarget.mdl", enc.Unit, "overhead");
      AdventurerUtil.FloatText(GetUnitX(enc.Unit), GetUnitY(enc.Unit), "WEAK POINT! Hit with Q!", 255, 210, 60, 2.0f);
    }

    // D6: true-shape boss-themed warning (12 lights at exact circle radius, >= 1.2 s)
    internal static void TelegraphCircle(BossEncounter enc, float x, float y, float radius, float delay, float heroFlatDmg, Action<int> onResult = null)
    {
      if (enc == null || !enc.Alive || enc.ActiveTelegraphs >= BossConfig.MaxTelegraphsPerArena)
      {
        return;
      }

      var d = delay < 1.2f ? 1.2f : delay;
      enc.ActiveTelegraphs++;
      Cue.PlayNear(Cue.BossWarn, x, y);
      var ring = new List<effect>();
      var centerFx = string.IsNullOrEmpty(enc.CenterWarnFx) ? "Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl" : enc.CenterWarnFx;
      var markerFx = string.IsNullOrEmpty(enc.MarkerFx) ? "Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl" : enc.MarkerFx;
      var impactFx = string.IsNullOrEmpty(enc.ImpactFx) ? "Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl" : enc.ImpactFx;
      ring.Add(AddSpecialEffect(centerFx, x, y));
      if (Features.BrannNewBosses)
      {
        for (var k = 0; k < 12; k++)
        {
          var a = k * 0.5235988f;
          ring.Add(AddSpecialEffect(markerFx, x + radius * Cos(a), y + radius * Sin(a)));
        }
      }

      AdventurerUtil.After(d, "brann boss circle", () =>
      {
        for (var k = 0; k < ring.Count; k++)
        {
          DestroyEffect(ring[k]);
        }

        enc.ActiveTelegraphs = enc.ActiveTelegraphs > 0 ? enc.ActiveTelegraphs - 1 : 0;
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
        {
          return;
        }

        DestroyEffect(AddSpecialEffect(impactFx, x, y));
        var hits = DealTelegraphDamage(enc, x, y, radius, heroFlatDmg);
        onResult?.Invoke(hits);
      });
    }

    // D6: true-shape boss-themed warning (7 lights along cone arc edge + side rays, >= 1.2 s)
    internal static void TelegraphCone(BossEncounter enc, float dirRad, float range, float halfAngleRad, float delay,
      float heroFlatDmg, Action<int> onResult)
    {
      if (enc == null || !enc.Alive || enc.ActiveTelegraphs >= BossConfig.MaxTelegraphsPerArena)
      {
        return;
      }

      var d = delay < 1.2f ? 1.2f : delay;
      enc.ActiveTelegraphs++;
      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      Cue.PlayNear(Cue.BossWarn, bx, by);
      var markerFx = string.IsNullOrEmpty(enc.MarkerFx) ? "Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl" : enc.MarkerFx;
      var impactFx = string.IsNullOrEmpty(enc.ImpactFx) ? "Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl" : enc.ImpactFx;
      var fxs = new List<effect>();
      if (Features.BrannNewBosses)
      {
        for (var k = 0; k < 7; k++)
        {
          var a = dirRad - halfAngleRad + (2f * halfAngleRad * k) / 6f;
          fxs.Add(AddSpecialEffect(markerFx, bx + Cos(a) * range, by + Sin(a) * range));
        }

        fxs.Add(AddSpecialEffect(markerFx,
          bx + Cos(dirRad - halfAngleRad) * (range * 0.5f), by + Sin(dirRad - halfAngleRad) * (range * 0.5f)));
        fxs.Add(AddSpecialEffect(markerFx,
          bx + Cos(dirRad + halfAngleRad) * (range * 0.5f), by + Sin(dirRad + halfAngleRad) * (range * 0.5f)));
      }
      else
      {
        fxs.Add(AddSpecialEffect("Abilities\\Spells\\Orc\\Shockwave\\ShockwaveMissile.mdl",
          bx + Cos(dirRad) * 180f, by + Sin(dirRad) * 180f));
      }

      AdventurerUtil.After(d, "brann boss cone", () =>
      {
        for (var k = 0; k < fxs.Count; k++)
        {
          DestroyEffect(fxs[k]);
        }

        enc.ActiveTelegraphs = enc.ActiveTelegraphs > 0 ? enc.ActiveTelegraphs - 1 : 0;
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
        {
          return;
        }

        DestroyEffect(AddSpecialEffect(impactFx, bx + Cos(dirRad) * (range * 0.55f), by + Sin(dirRad) * (range * 0.55f)));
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

    // D6: true-shape boss-themed line warning (used by Stitches Hook 900 & Thermaplugg Wrench)
    internal static void TelegraphLine(BossEncounter enc, float dirRad, float length, float halfWidth, float delay,
      float heroFlatDmg, Action<int> onResult)
    {
      if (enc == null || !enc.Alive || enc.ActiveTelegraphs >= BossConfig.MaxTelegraphsPerArena)
      {
        return;
      }

      var d = delay < 1.2f ? 1.2f : delay;
      enc.ActiveTelegraphs++;
      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      var dx = Cos(dirRad);
      var dy = Sin(dirRad);
      Cue.PlayNear(Cue.BossWarn, bx, by);
      var markerFx = string.IsNullOrEmpty(enc.MarkerFx) ? "Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl" : enc.MarkerFx;
      var impactFx = string.IsNullOrEmpty(enc.ImpactFx) ? "Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl" : enc.ImpactFx;
      var fxs = new List<effect>();
      for (var k = 1; k <= 6; k++)
      {
        var dist = length * k / 6f;
        fxs.Add(AddSpecialEffect(markerFx, bx + dx * dist, by + dy * dist));
      }

      AdventurerUtil.After(d, "brann boss line", () =>
      {
        for (var k = 0; k < fxs.Count; k++)
        {
          DestroyEffect(fxs[k]);
        }

        enc.ActiveTelegraphs = enc.ActiveTelegraphs > 0 ? enc.ActiveTelegraphs - 1 : 0;
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
        {
          return;
        }

        DestroyEffect(AddSpecialEffect(impactFx, bx + dx * (length * 0.5f), by + dy * (length * 0.5f)));
        var hits = 0;
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, bx, by, length, null);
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
          if (proj < 0f || proj > length)
          {
            continue;
          }

          var perp = vx * dy - vy * dx;
          if (perp < 0f) perp = -perp;
          if (perp <= halfWidth)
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
      enc.BeamSeq++;
      var beamSeq = enc.BeamSeq;
      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      var hero = AdventurerState.Hero;
      enc.BeamAngle = AdventurerUtil.IsAlive(hero) ? Atan2(GetUnitY(hero) - by, GetUnitX(hero) - bx) : 0f;
      enc.BeamLength = enc.ArenaHalf < 400f ? BossConfig.BeamShortLength : BossConfig.BeamLength;
      enc.BeamEndsAt = enc.Clock + BossConfig.BeamWindupSec + BossConfig.BeamDurationSec;
      enc.BeamLastHit.Clear();

      var beamFxPath = string.IsNullOrEmpty(enc.MarkerFx) ? "Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl" : enc.MarkerFx;
      var windFx = AddSpecialEffect(beamFxPath,
        bx + Cos(enc.BeamAngle) * 260f, by + Sin(enc.BeamAngle) * 260f);

      AdventurerUtil.After(BossConfig.BeamWindupSec, "brann beam start", () =>
      {
        DestroyEffect(windFx);
        if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit) || !enc.BarOpen || enc.BeamSeq != beamSeq)
        {
          return;
        }

        StopBeam(enc);
        enc.BeamSeq = beamSeq;
        for (var k = 0; k < 4; k++)
        {
          enc.BeamFx[k] = AddSpecialEffect(beamFxPath, bx, by);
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

      enc.BeamSeq++;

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

      // A8: Titan Watcher(s) block boss beams -- anything behind a Watcher is safe; Watcher loses 5% max HP/s (* Runed Carapace)
      var effLen = enc.BeamLength;
      unit blockingWatcher = null;
      for (var wi = 0; wi < 2; wi++)
      {
        var wCand = wi == 0 ? AdventurerState.WatcherUnit : AdventurerState.WatcherUnit2;
        if (!AdventurerUtil.IsAlive(wCand)) continue;
        var wvx = GetUnitX(wCand) - bx;
        var wvy = GetUnitY(wCand) - by;
        var wProj = wvx * dx + wvy * dy;
        var wPerp = wvx * dy - wvy * dx;
        if (wPerp < 0f) wPerp = -wPerp;
        if (wProj > 0f && wProj < effLen && wPerp <= BossConfig.BeamWidth * 0.75f)
        {
          effLen = wProj;
          blockingWatcher = wCand;
        }
      }

      if (blockingWatcher != null)
      {
        var wMax = GetUnitState(blockingWatcher, UNIT_STATE_MAX_LIFE);
        var wDmg = wMax * 0.05f * BossConfig.BeamTickSec * Brann.BrannTalents.WatcherBossAoeFactor();
        UnitDamageTarget(enc.Unit, blockingWatcher, wDmg, false, false,
          ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      }

      var zLoc = Location(bx, by);
      for (var k = 0; k < 4; k++)
      {
        if (enc.BeamFx[k] != null)
        {
          var dist = effLen * (k + 1) * 0.25f;
          var fxX = bx + dx * dist;
          var fxY = by + dy * dist;
          MoveLocation(zLoc, fxX, fxY);
          BlzSetSpecialEffectPosition(enc.BeamFx[k], fxX, fxY, GetLocationZ(zLoc) + 60f);
        }
      }

      RemoveLocation(zLoc);

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, bx, by, effLen, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsBossTarget(u) || (blockingWatcher != null && u == blockingWatcher))
        {
          continue;
        }

        var vx = GetUnitX(u) - bx;
        var vy = GetUnitY(u) - by;
        var proj = vx * dx + vy * dy;
        if (proj < 0f || proj > effLen)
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

        if (u == AdventurerState.Hero)
        {
          dmg *= Digs.Relics.TrapAndBossFactor() * Equipment.EquipEffects.BossDamageFactor()
                 * Brann.BrannTalents.BossTelegraphTakenFactor();
        }
        else if (Brann.BrannTalentHooks.IsWatcher(u))
        {
          dmg *= Brann.BrannTalents.WatcherBossAoeFactor();
        }

        dmg *= Brann.BrannTalentHooks.BossFlashedFactor(enc.Unit);

        ApplyingTelegraphDamage = true;
      try
      {
        UnitDamageTarget(enc.Unit, u, dmg, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      }
      finally
      {
        ApplyingTelegraphDamage = false;
      }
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

        // Release Break-Bar / hook stun when expired
        if (enc.StunEndsAt > 0f && enc.Clock >= enc.StunEndsAt)
        {
          enc.StunEndsAt = 0f;
          PauseUnit(enc.Unit, false);
        }

        // Dynamic helper HP scaling: if more players join within 1500, scale max HP preserving HP%
        if (Features.BrannNewBosses)
        {
          var nowPlayers = CountPlayersNear(GetUnitX(enc.Unit), GetUnitY(enc.Unit), 1500f);
          if (nowPlayers > enc.ScaledPlayers && enc.ScaledPlayers < 3)
          {
            var curMax = GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
            var pct = curMax > 0f ? GetUnitState(enc.Unit, UNIT_STATE_LIFE) / curMax : 1f;
            enc.ScaledPlayers = nowPlayers > 3 ? 3 : nowPlayers;
            var nextMax = (int)(enc.BaseFullHp * HelperHpFactor(enc.ScaledPlayers));
            BlzSetUnitMaxHP(enc.Unit, nextMax);
            SetUnitState(enc.Unit, UNIT_STATE_LIFE, nextMax * pct);
          }

          UpdateStatusTag(enc);
        }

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
          DestroyShieldFx(enc);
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

        if (enemies > 0 || enc.Marches)
        {
          enc.CustomTick?.Invoke(enc);
        }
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
            // Allies deal +25% bonus (+50% with Weak Point Savant) while Weak Point is open
            // (guarded: this damage is an event of its own -- without the flag it called itself until the game stopped)
            var wpBonus = Brann.BrannTalents.WeakPointAllyBonus() - 1f;
            _bonusHit = true;
            try
            {
              UnitDamageTarget(src, enc.Unit, dmg * wpBonus, false, false, ATTACK_TYPE_HERO,
                DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
            }
            finally
            {
              _bonusHit = false;
            }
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

        Brann.BrannTalents.GrantBossBonusPoint(AdventurerState.Hero, enc.Name);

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
      if (enc.StunEndsAt > 0f && enc.Unit != null && GetUnitTypeId(enc.Unit) != 0)
      {
        enc.StunEndsAt = 0f;
        PauseUnit(enc.Unit, false);
      }

      StopBeam(enc);
      DestroyShieldFx(enc);
      DestroyStatusTag(enc);
      enc.CustomStatusText = null;
      if (enc.Code == "B3") BossesStop2.ClearChuteFx();
      else if (enc.Code == "B4") BossImmolthar.Cleanup();
      else if (enc.Code == "B11a") BossesStop3.CleanupSivara();
      else if (enc.Code == "B11b") BossesStop3.CleanupBehemoth();
      else if (enc.Code == "B12") BossesStop3.CleanupSjonnir();
      if (enc.WeakPointFx != null)
      {
        DestroyEffect(enc.WeakPointFx);
        enc.WeakPointFx = null;
      }

      // D11: living adds flee for 5 s and fade; dead adds remain as corpses
      AdventurerUtil.SendAway(enc.Adds);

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

    private static int DealTelegraphDamage(BossEncounter enc, float x, float y, float radius, float heroFlatDmg)
    {
      var hits = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsBossTarget(u))
        {
          hits++;
          ApplyTierHit(enc, u, heroFlatDmg);
        }
      }

      DestroyGroup(g);
      return hits;
    }

    internal static void ApplyTierHit(BossEncounter enc, unit u, float heroFlatDmg)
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

      if (u == AdventurerState.Hero)
      {
        dmg *= Digs.Relics.TrapAndBossFactor() * Equipment.EquipEffects.BossDamageFactor()
               * Brann.BrannTalents.BossTelegraphTakenFactor();
      }
      else if (Brann.BrannTalentHooks.IsWatcher(u))
      {
        dmg *= Brann.BrannTalents.WatcherBossAoeFactor();
      }

      dmg *= Brann.BrannTalentHooks.BossFlashedFactor(enc.Unit);

      ApplyingTelegraphDamage = true;
      try
      {
        UnitDamageTarget(enc.Unit, u, dmg, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      }
      finally
      {
        ApplyingTelegraphDamage = false;
      }
    }

    internal static int CountPlayersNear(float x, float y, float range)
    {
      var seen = new bool[24];
      var cnt = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, range, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var pid = GetPlayerId(GetOwningPlayer(u));
        if (pid >= 0 && pid < 24 && !seen[pid])
        {
          seen[pid] = true;
          cnt++;
        }
      }

      DestroyGroup(g);
      return cnt;
    }

    internal static int CountOtherPlayersNear(float x, float y, float range)
    {
      var seen = new bool[24];
      var cnt = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, range, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var pid = GetPlayerId(GetOwningPlayer(u));
        if (pid >= 0 && pid < 24 && pid != AdventurerConfig.BrannSlot && !seen[pid])
        {
          seen[pid] = true;
          cnt++;
        }
      }

      DestroyGroup(g);
      return cnt;
    }

    private static bool IsBossTarget(unit u)
    {
      if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE) || u == AdventurerState.BeaconUnit)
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
