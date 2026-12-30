using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses
{
  // 0.89.0: First three bosses of Stop 2:
  // - B1 Ironaya (Uldaman 18044,-11204): Arcing Smash cone (miss -> Weak Point), Lens rotating beam (Bar 1), Wake the Stone at 50%.
  // - B2 Stitches (Duskwood 10304,-16512 -> 4 graves -> Darkshire -> Goldshire): Hook line, Gorge (Bar 2), Rot Cloud.
  // - B3 Mekgineer Thermaplugg (Gnomeregan 7996,-5572): 6 bomb chutes (nZjr), Steam Purge (Bar 1), Wrench Throw, Overload at 33%.
  internal static class BossesStop2
  {
    private static bool _b1WakeStoneDone;
    private static int _b2Stage;
    private static int _b2PartsMissing;
    private static float _b2GraveWaitUntil;
    private static bool[] _b3ChuteOpen = new bool[6];
    private static effect[] _b3ChuteFx = new effect[6];
    private static float[] _b3ChuteNextBomb = new float[6];
    private static float _b3LastTickTextAt;
    private static float _b3NextChuteOpenAt;
    private static int _b3RecentCloses;
    private static float _b3LastCloseAt;

    private static float _b2NextOrderAt;

    // 0.89.1: every point stands on open ground and is reached from the one before (two graves of 0.89.0 were in a hill)
    private static float[] _b2PathX = { 10816f, 11584f, 12800f, 12448f, 10720f };
    private static float[] _b2PathY = { -17088f, -14656f, -14656f, -15200f, -13664f };
    private const float BombRadius = 150f;
    private const float BombUnitDamage = 100f;
    private const float BombStructureDamage = 400f;

    internal static BossEncounter WakeIronaya(int tierOverride = 0)
    {
      AdventurerConfig.EnsureIds();
      if (AlreadyAwake("B1", out var awake))
      {
        return awake;
      }

      _b1WakeStoneDone = false;
      var local = !AdventurerState.Active || !AdventurerState.IsHuman;
      return BossFrame.Spawn(
        "B1", "Ironaya", AdventurerConfig.BossIronayaId, tierOverride, local, false,
        BossConfig.B1X, BossConfig.B1Y, BossConfig.B1Half,
        AdventurerConfig.CoreIronayaId, "b1.wake", "b1.bar", "b1.die",
        TickIronaya, _ => JournalStop2.NoteIronayaDefeated());
    }

    internal static BossEncounter WakeStitches(int partsFoundInStage0, int tierOverride = 0)
    {
      AdventurerConfig.EnsureIds();
      if (AlreadyAwake("B2", out var awake))
      {
        return awake; // the contract and the insurgency wake the same one: his march does not begin again
      }

      _b2Stage = 0;
      _b2NextOrderAt = 0f;
      _b2PartsMissing = partsFoundInStage0;
      _b2GraveWaitUntil = 0f;
      var local = !AdventurerState.Active || !AdventurerState.IsHuman;
      var enc = BossFrame.Spawn(
        "B2", "Stitches", AdventurerConfig.BossStitchesId, tierOverride, local, true,
        BossConfig.B2StartX, BossConfig.B2StartY, 420f,
        AdventurerConfig.CoreStitchesId, "b2.wake", "b2.bar", "b2.die",
        TickStitches, null);

      if (partsFoundInStage0 >= 2 && enc?.Unit != null)
      {
        var hp = (int)(GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE) * 0.85f);
        BlzSetUnitMaxHP(enc.Unit, hp);
        SetUnitState(enc.Unit, UNIT_STATE_LIFE, hp);
      }

      if (enc?.Unit != null)
      {
        SetUnitMoveSpeed(enc.Unit, 60f);
      }

      return enc;
    }

    internal static BossEncounter WakeThermaplugg(int tierOverride = 0)
    {
      AdventurerConfig.EnsureIds();
      if (AlreadyAwake("B3", out var awake))
      {
        return awake;
      }

      for (var i = 0; i < 6; i++)
      {
        _b3ChuteOpen[i] = false;
        if (_b3ChuteFx[i] != null)
        {
          DestroyEffect(_b3ChuteFx[i]);
          _b3ChuteFx[i] = null;
        }

        _b3ChuteNextBomb[i] = 0f;
      }

      _b3LastTickTextAt = 0f;
      _b3NextChuteOpenAt = 6f;
      _b3RecentCloses = 0;
      _b3LastCloseAt = -99f;
      var local = !AdventurerState.Active || !AdventurerState.IsHuman;
      return BossFrame.Spawn(
        "B3", "Mekgineer Thermaplugg", AdventurerConfig.BossThermapluggId, tierOverride, local, false,
        BossConfig.B3X, BossConfig.B3Y, BossConfig.B3Half,
        AdventurerConfig.CoreThermapluggId, "b3.wake", "b3.bar", "b3.die",
        TickThermaplugg, _ => ClearChuteFx());
    }

    internal static void ClearChuteFx()
    {
      for (var i = 0; i < 6; i++)
      {
        _b3ChuteOpen[i] = false;
        if (_b3ChuteFx[i] != null)
        {
          DestroyEffect(_b3ChuteFx[i]);
          _b3ChuteFx[i] = null;
        }
      }
    }

    internal static BossEncounter WakeSivara(int tierOverride = 2)
    {
      AdventurerConfig.EnsureIds();
      if (AlreadyAwake("B11a", out var awake))
      {
        return awake;
      }

      var local = !AdventurerState.Active || !AdventurerState.IsHuman;
      System.Action<BossEncounter> tick = null;
      if (Features.BrannNewBosses)
      {
        tick = BossesStop3.TickSivara;
      }

      var enc = BossFrame.Spawn(
        "B11a", "Commander Sivara", AdventurerConfig.BossSivaraId, tierOverride, local, false,
        -4556f, 1400f, 450f,
        AdventurerConfig.TidestoneItemId, "b11a.wake", "b11a.bar", "b11a.die",
        tick, _ => BossesStop3.CleanupSivara());
      if (Features.BrannNewBosses && enc != null)
      {
        BossesStop3.InitSivara(enc);
      }

      return enc;
    }

    private static bool AlreadyAwake(string code, out BossEncounter enc)
    {
      enc = BossFrame.FindByCode(code);
      return enc != null && enc.Alive && AdventurerUtil.IsAlive(enc.Unit);
    }

    private static void TickIronaya(BossEncounter enc)
    {
      var hpPct = GetUnitState(enc.Unit, UNIT_STATE_LIFE) / GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);

      // Phase gates at 66% and 33%: Lens of the Makers rotating beam (Bar 1)
      if ((!enc.Phase1Done && hpPct <= BossConfig.PhaseGate1Pct) || (!enc.Phase2Done && hpPct <= BossConfig.PhaseGate2Pct))
      {
        if (!enc.Phase1Done && hpPct <= BossConfig.PhaseGate1Pct) enc.Phase1Done = true;
        else enc.Phase2Done = true;

        BossFrame.StartBreakBar(enc, 1, BossConfig.BeamWindupSec + BossConfig.BeamDurationSec, true, null);
        BossFrame.StartRotatingBeam(enc);
        return;
      }

      // Wake the Stone at 50%: 2 Stone Watchers (550 HP)
      if (!_b1WakeStoneDone && hpPct <= 0.50f)
      {
        _b1WakeStoneDone = true;
        var bx = GetUnitX(enc.Unit);
        var by = GetUnitY(enc.Unit);
        for (var k = 0; k < 2; k++)
        {
          var a = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.GuardianUnitId, bx + (k == 0 ? -180f : 180f), by, 270f);
          BlzSetUnitMaxHP(a, 550);
          SetUnitState(a, UNIT_STATE_LIFE, 550);
          enc.Adds.Add(a);
        }
      }

      // Arcing Smash every 9 s (120 deg cone, 1.2 s; if it misses everybody -> Weak Point opens!)
      if (!enc.BarOpen && enc.Clock >= enc.NextAttack1At)
      {
        enc.NextAttack1At = enc.Clock + 9f;
        var dir = GetUnitFacing(enc.Unit) * 0.01745329f;
        BossFrame.TelegraphCone(enc, dir, 360f, 1.0472f, 1.2f, 250f, hits =>
        {
          if (hits == 0 && enc.Alive)
          {
            BossFrame.OpenWeakPoint(enc);
          }
        });
      }

      // Repeating Lens of the Makers every 18 s after phase 1
      if (enc.Phase1Done && !enc.BarOpen && enc.Clock >= enc.NextAttack2At)
      {
        enc.NextAttack2At = enc.Clock + 18f;
        BossFrame.StartBreakBar(enc, 1, BossConfig.BeamWindupSec + BossConfig.BeamDurationSec, false, null);
        BossFrame.StartRotatingBeam(enc);
      }
    }

    private static void TickStitches(BossEncounter enc)
    {
      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);

      // March along graves -> Darkshire -> Goldshire
      if (_b2Stage < _b2PathX.Length && enc.Clock >= _b2GraveWaitUntil)
      {
        var tx = _b2PathX[_b2Stage];
        var ty = _b2PathY[_b2Stage];
        if (AdventurerUtil.DistSq(bx, by, tx, ty) <= 220f * 220f)
        {
          _b2Stage++;
          _b2NextOrderAt = 0f;
          if (_b2Stage <= 4)
          {
            // Stops at each of 4 graves for 25 s and casts Gorge (Bar 2, heals 2%/s for 6 s)
            _b2GraveWaitUntil = enc.Clock + 25f;
            BossFrame.StartBreakBar(enc, 2, 8f, false, frac =>
            {
              if (enc.Alive && frac > 0f)
              {
                var heal = GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE) * 0.12f * frac;
                var cur = GetUnitState(enc.Unit, UNIT_STATE_LIFE) + heal;
                var max = GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
                SetUnitState(enc.Unit, UNIT_STATE_LIFE, cur < max ? cur : max);
              }
            });
          }
          else
          {
            // Reached Goldshire -> collapses by himself (B 7.4): nobody beat him, so no core and no gold.
            // D7: rises again at the first grave after 2 turns if IN-3 or its contract is still active.
            enc.CollapsedByItself = true;
            Tell.NoteBrann("Stitches fell apart in Goldshire. He will rise again at the first grave if the threat continues.");
            var parts = _b2PartsMissing;
            var tier = enc.Tier;
            KillUnit(enc.Unit);
            AdventurerUtil.After(120f, "stitches rise again", () =>
            {
              if (!BossFrame.DefeatedCodes.Contains("B2") && BossFrame.FindByCode("B2") == null
                  && (Insurgency.InsurgencyDirector.IsActive("IN-3") || Contracts.ContractEngine.IsRunning("IN-3")))
              {
                WakeStitches(parts, tier);
              }
            });
            return;
          }
        }
        else if (enc.Clock >= _b2NextOrderAt)
        {
          // every 4 s, not every tick: a new order twice a second broke off each of his own attacks
          _b2NextOrderAt = enc.Clock + 4f;
          IssuePointOrder(enc.Unit, "attack", tx, ty);
        }
      }

      // Hook every 12 s: 900-long line; missed -> sticks in ground, stands still 4 s + Weak Point
      if (_b2PartsMissing < 1 && !enc.BarOpen && enc.Clock >= enc.NextAttack1At)
      {
        enc.NextAttack1At = enc.Clock + 12f;
        var hero = AdventurerState.Hero;
        if (AdventurerUtil.IsAlive(hero) && AdventurerUtil.DistSq(bx, by, GetUnitX(hero), GetUnitY(hero)) <= 900f * 900f)
        {
          var ang = Atan2(GetUnitY(hero) - by, GetUnitX(hero) - bx);
          BossFrame.TelegraphLine(enc, ang, 900f, 95f, 1.2f, 150f, hits =>
          {
            if (hits == 0 && enc.Alive)
            {
              if (Features.BrannNewBosses)
              {
                BossFrame.StunBoss(enc, 4f);
              }

              BossFrame.OpenWeakPoint(enc);
            }
          });
        }
      }

      // Rot Cloud circle (removed if >= 3 parts found in stage 0)
      if (_b2PartsMissing < 3 && enc.Clock >= enc.NextAttack2At)
      {
        enc.NextAttack2At = enc.Clock + 14f;
        BossFrame.TelegraphCircle(enc, bx, by, 350f, 2.0f, 160f);
      }
    }

    private static void TickThermaplugg(BossEncounter enc)
    {
      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      var hpPct = GetUnitState(enc.Unit, UNIT_STATE_LIFE) / GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
      var overload = hpPct <= 0.33f;
      var openInterval = overload ? 4f : 6f;

      // Open a closed chute every 6 s (4 s in Overload); D5: visible green steam FX + ticking
      if (enc.Clock >= _b3NextChuteOpenAt)
      {
        _b3NextChuteOpenAt = enc.Clock + openInterval;
        var start = GetRandomInt(0, 5);
        for (var k = 0; k < 6; k++)
        {
          var pick = (start + k) % 6;
          if (!_b3ChuteOpen[pick])
          {
            OpenChute(enc, pick, enc.Clock + 2f);
            break;
          }
        }
      }

      var hero = AdventurerState.Hero;
      var heroAlive = AdventurerUtil.IsAlive(hero);
      var hx = heroAlive ? GetUnitX(hero) : 0f;
      var hy = heroAlive ? GetUnitY(hero) : 0f;
      var doTickText = enc.Clock - _b3LastTickTextAt >= 2.0f;
      if (doTickText)
      {
        _b3LastTickTextAt = enc.Clock;
      }

      for (var i = 0; i < 6; i++)
      {
        if (!_b3ChuteOpen[i])
        {
          continue;
        }

        var ang = i * 1.0472f;
        var cx = BossConfig.B3X + 260f * Cos(ang);
        var cy = BossConfig.B3Y + 260f * Sin(ang);

        if (doTickText)
        {
          AdventurerUtil.FloatText(cx, cy, "Tick...", 100, 255, 100, 1.0f);
        }

        // Brann standing within 140 of an open chute closes it! Two closed within 5 s -> Weak Point
        if (heroAlive && AdventurerUtil.DistSq(hx, hy, cx, cy) <= 140f * 140f)
        {
          CloseChute(i);
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl", cx, cy));
          if (enc.Clock - _b3LastCloseAt <= 5f)
          {
            _b3RecentCloses++;
            if (_b3RecentCloses >= 2)
            {
              _b3RecentCloses = 0;
              BossFrame.OpenWeakPoint(enc);
            }
          }
          else
          {
            _b3RecentCloses = 1;
          }

          _b3LastCloseAt = enc.Clock;
          continue;
        }

        if (enc.Clock >= _b3ChuteNextBomb[i] && enc.Adds.Count < 12)
        {
          _b3ChuteNextBomb[i] = enc.Clock + 4f;
          var bomb = AdventurerUtil.SpawnRoamer(AdventurerConfig.WalkingBombId, cx, cy, 270f);
          UnitApplyTimedLife(bomb, AdventurerConfig.TimedLifeBuffId, 20f);
          if (heroAlive)
          {
            IssuePointOrder(bomb, "attack", hx, hy);
          }

          enc.Adds.Add(bomb);
        }
      }

      TickBombs(enc, heroAlive, hx, hy);

      // Steam Purge every 20 s: 7 s bar in new mode (3.5 s legacy) -> unbroken opens all 6 chutes
      if (!enc.BarOpen && enc.Clock >= enc.NextAttack2At)
      {
        enc.NextAttack2At = enc.Clock + 20f;
        BossFrame.StartBreakBar(enc, 1, Features.BrannNewBosses ? 7.0f : 3.5f, false, frac =>
        {
          if (enc.Alive && frac > 0f)
          {
            for (var k = 0; k < 6; k++)
            {
              OpenChute(enc, k, enc.Clock + 1f);
            }
          }
        });
      }

      // Wrench Throw line every 10 s
      if (!enc.BarOpen && enc.Clock >= enc.NextAttack1At)
      {
        enc.NextAttack1At = enc.Clock + 10f;
        var dir = heroAlive ? Atan2(hy - by, hx - bx) : 0f;
        BossFrame.TelegraphLine(enc, dir, 600f, 90f, 1.2f, 180f, null);
      }
    }

    private static void OpenChute(BossEncounter enc, int idx, float firstBombAt)
    {
      _b3ChuteOpen[idx] = true;
      _b3ChuteNextBomb[idx] = firstBombAt;
      if (_b3ChuteFx[idx] == null)
      {
        var ang = idx * 1.0472f;
        var cx = BossConfig.B3X + 260f * Cos(ang);
        var cy = BossConfig.B3Y + 260f * Sin(ang);
        _b3ChuteFx[idx] = AddSpecialEffect("Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudTarget.mdl", cx, cy);
      }
    }

    private static void CloseChute(int idx)
    {
      _b3ChuteOpen[idx] = false;
      if (_b3ChuteFx[idx] != null)
      {
        DestroyEffect(_b3ChuteFx[idx]);
        _b3ChuteFx[idx] = null;
      }
    }

    // 0.89.1: the bombs of 0.89.0 had no explosion at all. One goes off next to an enemy; it hits hard on walls.
    private static void TickBombs(BossEncounter enc, bool heroAlive, float hx, float hy)
    {
      for (var i = enc.Adds.Count - 1; i >= 0; i--)
      {
        var b = enc.Adds[i];
        if (!AdventurerUtil.IsAlive(b) || GetUnitTypeId(b) != AdventurerConfig.WalkingBombId)
        {
          continue;
        }

        var x = GetUnitX(b);
        var y = GetUnitY(b);
        if (Explodes(enc, b, x, y))
        {
          DestroyEffect(AddSpecialEffect("Abilities\\Weapons\\Mortar\\MortarMissile.mdl", x, y));
          KillUnit(b);
          enc.Adds.RemoveAt(i);
        }
        else if (heroAlive && R2I(enc.Clock * 2f) % 4 == 0)
        {
          IssuePointOrder(b, "move", hx, hy); // it follows him
        }
      }
    }

    private static bool Explodes(BossEncounter enc, unit bomb, float x, float y)
    {
      var near = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, BombRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && GetPlayerId(GetOwningPlayer(u)) < 24 && !BlzIsUnitInvulnerable(u))
        {
          near.Add(u);
        }
      }

      DestroyGroup(g);
      for (var i = 0; i < near.Count; i++)
      {
        var dmg = IsUnitType(near[i], UNIT_TYPE_STRUCTURE) ? BombStructureDamage : BombUnitDamage;
        UnitDamageTarget(bomb, near[i], enc.LocalMode ? dmg * BossConfig.LocalModeAoeFactor : dmg, false, false,
          ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      }

      return near.Count > 0;
    }
  }
}
