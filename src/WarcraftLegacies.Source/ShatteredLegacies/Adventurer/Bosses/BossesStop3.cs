using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses
{
  // 0.89.2 (Section 7, A9): Full boss mechanics for Sivara (B11a), Blackwater Behemoth (B11b), and Sjonnir (B12).
  internal static class BossesStop3
  {
    // ---- Sivara (B11a): the two halves (west frost blue, east poison green) -----------------------------------------
    internal const float SivaraSplitX = -4556f;
    internal const float SivaraCenterY = 1400f;
    private static bool _sivaraWestNext;
    private static float _sivaraNextSplitAt;
    private static float _sivaraNextTideAt;
    private static bool _sivaraExploding;

    internal static void InitSivara(BossEncounter enc)
    {
      _sivaraWestNext = true;
      _sivaraNextSplitAt = 6f;
      _sivaraNextTideAt = 25f;
      _sivaraExploding = false;

      // Persistent midline frost markers showing the N-S split at x = -4556
      for (var k = -4; k <= 4; k++)
      {
        enc.TempFx.Add(AddSpecialEffect("Abilities\\Spells\\Undead\\FrostNova\\FrostNovaTarget.mdl",
          SivaraSplitX, SivaraCenterY + k * 100f));
      }
    }

    internal static void CleanupSivara()
    {
      _sivaraExploding = false;
    }

    internal static void TickSivara(BossEncounter enc)
    {
      var hpPct = GetUnitState(enc.Unit, UNIT_STATE_LIFE) / GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
      var splitCd = hpPct <= 0.50f ? 7f : 10f;

      // Tide Break Bar every 25 s (8 s; unbroken = both halves explode, only outer 100-wide ring safe)
      if (!enc.BarOpen && enc.Clock >= _sivaraNextTideAt)
      {
        _sivaraNextTideAt = enc.Clock + 25f;
        BossFrame.StartBreakBar(enc, 3, 8f, false, frac =>
        {
          if (enc.Alive && frac > 0f)
          {
            DetonateSivaraTide(enc);
          }
        });
        return;
      }

      // Half-arena Frost / Poison explosion every 10 s (7 s below 50%)
      if (!enc.BarOpen && !_sivaraExploding && enc.Clock >= _sivaraNextSplitAt)
      {
        _sivaraNextSplitAt = enc.Clock + splitCd;
        _sivaraExploding = true;
        var west = _sivaraWestNext;
        _sivaraWestNext = !_sivaraWestNext;

        if (west)
        {
          SetUnitVertexColor(enc.Unit, 90, 170, 255, 255);
          AdventurerUtil.FloatText(GetUnitX(enc.Unit), GetUnitY(enc.Unit), "Frost (West)!", 80, 180, 255, 2.2f);
        }
        else
        {
          SetUnitVertexColor(enc.Unit, 90, 255, 110, 255);
          AdventurerUtil.FloatText(GetUnitX(enc.Unit), GetUnitY(enc.Unit), "Poison (East)!", 90, 255, 110, 2.2f);
        }

        Cue.PlayNear(Cue.BossWarn, SivaraSplitX, SivaraCenterY);
        var warnFx = new List<effect>();
        var xOff = west ? -220f : 220f;
        for (var k = -2; k <= 2; k++)
        {
          warnFx.Add(AddSpecialEffect(
            west ? "Abilities\\Spells\\Undead\\FrostNova\\FrostNovaTarget.mdl"
                 : "Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudTarget.mdl",
            SivaraSplitX + xOff, SivaraCenterY + k * 140f));
        }

        AdventurerUtil.After(2.5f, "sivara half blast", () =>
        {
          _sivaraExploding = false;
          for (var i = 0; i < warnFx.Count; i++)
          {
            DestroyEffect(warnFx[i]);
          }

          if (!enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
          {
            return;
          }

          SetUnitVertexColor(enc.Unit, 255, 255, 255, 255);
          var sx = GetUnitX(enc.Unit);
          var sivaraInHalf = west ? sx < SivaraSplitX : sx >= SivaraSplitX;
          if (sivaraInHalf)
          {
            BossFrame.OpenWeakPoint(enc);
            Tell.Now("Sivara caught herself in her own blast -- Weak Point open!");
          }

          DamageSivaraHalf(enc, west, false);
        });
      }
    }

    private static void DamageSivaraHalf(BossEncounter enc, bool west, bool bothHalves)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, SivaraSplitX, SivaraCenterY, enc.ArenaHalf + 150f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var pid = GetPlayerId(GetOwningPlayer(u));
        if (pid < 0 || pid >= 24)
        {
          continue;
        }

        var ux = GetUnitX(u);
        var uy = GetUnitY(u);
        if (bothHalves)
        {
          // Outer ring of width 100 at the edge of the arena is safe
          var dist = SquareRoot(AdventurerUtil.DistSq(ux, uy, SivaraSplitX, SivaraCenterY));
          if (dist >= enc.ArenaHalf - 100f)
          {
            continue;
          }
        }
        else
        {
          var inHalf = west ? ux < SivaraSplitX : ux >= SivaraSplitX;
          if (!inHalf)
          {
            continue;
          }
        }

        var dmg = GetUnitState(u, UNIT_STATE_MAX_LIFE) * 0.25f;
        if (u == AdventurerState.Hero)
        {
          dmg *= Relics.TrapAndBossFactor() * Equipment.EquipEffects.BossDamageFactor()
                 * Brann.BrannTalents.BossTelegraphTakenFactor();
        }

        BossFrame.ApplyingTelegraphDamage = true;
        try
        {
          UnitDamageTarget(enc.Unit, u, dmg, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
        }
        finally
        {
          BossFrame.ApplyingTelegraphDamage = false;
        }
      }

      DestroyGroup(g);
    }

    private static void DetonateSivaraTide(BossEncounter enc)
    {
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\CrushingWave\\CrushingWaveDamage.mdl", SivaraSplitX, SivaraCenterY));
      DamageSivaraHalf(enc, true, true);
    }

    // ---- Blackwater Behemoth (B11b): the light ----------------------------------------------------------------------
    private static List<unit> _fish = new();
    private static float[] _poolX = new float[4];
    private static float[] _poolY = new float[4];
    private static float[] _poolUntil = new float[4];
    private static effect[] _poolFx = new effect[4];
    private static float _behemothDarkTickAt;
    private static float _behemothBiteAt;
    private static float _behemothBreathAt;
    internal static float BehemothLightsOutUntil;

    internal static void InitBehemoth(BossEncounter enc)
    {
      CleanupBehemoth();
      _behemothDarkTickAt = 1f;
      _behemothBiteAt = 10f;
      _behemothBreathAt = 30f;
      BehemothLightsOutUntil = 0f;

      for (var i = 0; i < 4; i++)
      {
        SpawnFish(enc, i);
      }
    }

    internal static void CleanupBehemoth()
    {
      for (var i = 0; i < _fish.Count; i++)
      {
        if (_fish[i] != null && GetUnitTypeId(_fish[i]) != 0)
        {
          RemoveUnit(_fish[i]);
        }
      }

      _fish.Clear();
      for (var i = 0; i < 4; i++)
      {
        _poolUntil[i] = 0f;
        if (_poolFx[i] != null)
        {
          DestroyEffect(_poolFx[i]);
          _poolFx[i] = null;
        }
      }

      BehemothLightsOutUntil = 0f;
    }

    private static void SpawnFish(BossEncounter enc, int idx)
    {
      var a = idx * 1.570796f;
      var fx = enc.HomeX + 340f * Cos(a);
      var fy = enc.HomeY + 340f * Sin(a);
      var f = AdventurerUtil.SpawnRoamer(FourCC("nmrl"), fx, fy, 270f);
      BlzSetUnitName(f, "Bioluminescent Fish");
      BlzSetUnitMaxHP(f, 180);
      SetUnitState(f, UNIT_STATE_LIFE, 180);
      SetUnitScale(f, 0.55f, 0.55f, 0.55f);
      SetUnitVertexColor(f, 120, 255, 255, 255);
      while (_fish.Count <= idx)
      {
        _fish.Add(null);
      }

      _fish[idx] = f;
    }

    internal static bool IsInBehemothLight(BossEncounter enc, float x, float y)
    {
      if (enc != null && enc.Clock < BehemothLightsOutUntil)
      {
        return false;
      }

      if (BrannSpells.IsInBeaconLight(x, y))
      {
        return true;
      }

      if (Equipment.EquipEffects.HasPersonalLight() && AdventurerUtil.IsAlive(AdventurerState.Hero)
          && AdventurerUtil.DistSq(x, y, GetUnitX(AdventurerState.Hero), GetUnitY(AdventurerState.Hero)) <= 250f * 250f)
      {
        return true;
      }

      for (var i = 0; i < _fish.Count; i++)
      {
        var f = _fish[i];
        if (AdventurerUtil.IsAlive(f) && AdventurerUtil.DistSq(x, y, GetUnitX(f), GetUnitY(f)) <= 250f * 250f)
        {
          return true;
        }
      }

      if (enc != null)
      {
        for (var i = 0; i < 4; i++)
        {
          if (_poolUntil[i] > enc.Clock && AdventurerUtil.DistSq(x, y, _poolX[i], _poolY[i]) <= 250f * 250f)
          {
            return true;
          }
        }
      }

      return false;
    }

    internal static void TickBehemoth(BossEncounter enc)
    {
      var hero = AdventurerState.Hero;
      var heroAlive = AdventurerUtil.IsAlive(hero);

      // Update 4 glowing fish: dead fish leaves a 20 s light pool (250 r) then respawns
      for (var i = 0; i < 4; i++)
      {
        var f = i < _fish.Count ? _fish[i] : null;
        if (f != null && !AdventurerUtil.IsAlive(f))
        {
          if (_poolUntil[i] <= enc.Clock)
          {
            _poolX[i] = GetUnitX(f);
            _poolY[i] = GetUnitY(f);
            _poolUntil[i] = enc.Clock + 20f;
            if (_poolFx[i] != null) DestroyEffect(_poolFx[i]);
            _poolFx[i] = AddSpecialEffect("Abilities\\Spells\\Human\\Brilliance\\Brilliance.mdl", _poolX[i], _poolY[i]);
          }

          _fish[i] = null;
        }
        else if (f == null && _poolUntil[i] > 0f && enc.Clock >= _poolUntil[i])
        {
          _poolUntil[i] = 0f;
          if (_poolFx[i] != null)
          {
            DestroyEffect(_poolFx[i]);
            _poolFx[i] = null;
          }

          SpawnFish(enc, i);
        }
        else if (f != null && R2I(enc.Clock * 2f) % 8 == i * 2)
        {
          var a = enc.Clock * 0.25f + i * 1.570796f;
          IssuePointOrder(f, "move", enc.HomeX + 340f * Cos(a), enc.HomeY + 340f * Sin(a));
        }
      }

      // Darkness damage: 3% max HP/s outside Beacon (500..650) or fish light (250)
      if (heroAlive && enc.Clock >= _behemothDarkTickAt)
      {
        _behemothDarkTickAt = enc.Clock + 1.0f;
        var hx = GetUnitX(hero);
        var hy = GetUnitY(hero);
        if (AdventurerUtil.DistSq(hx, hy, enc.HomeX, enc.HomeY) <= 1000f * 1000f && !IsInBehemothLight(enc, hx, hy))
        {
          var dmg = GetUnitState(hero, UNIT_STATE_MAX_LIFE) * 0.03f * Relics.TrapAndBossFactor()
                    * Brann.BrannTalents.BossTelegraphTakenFactor();
          BossFrame.ApplyingTelegraphDamage = true;
          try
          {
            UnitDamageTarget(enc.Unit, hero, dmg, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
          }
          finally
          {
            BossFrame.ApplyingTelegraphDamage = false;
          }
        }
      }

      // Deep Breath every 30 s: 8 s bar; unbroken = all light goes out for 5 s
      if (!enc.BarOpen && enc.Clock >= _behemothBreathAt)
      {
        _behemothBreathAt = enc.Clock + 30f;
        BossFrame.StartBreakBar(enc, 3, 8f, false, frac =>
        {
          if (enc.Alive && frac > 0f)
          {
            BehemothLightsOutUntil = enc.Clock + 5f;
            Tell.Now("The Behemoth snuff out all light for 5 s!");
          }
        });
        return;
      }

      // Bite at Beacon (or Brann if no Beacon) every 14 s (9 s below 30% HP): 300 r, 2.5 s warn; hits nobody -> Weak Point
      var hpPct = GetUnitState(enc.Unit, UNIT_STATE_LIFE) / GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
      if (!enc.BarOpen && enc.Clock >= _behemothBiteAt)
      {
        _behemothBiteAt = enc.Clock + (hpPct <= 0.30f ? 9f : 14f);
        var beacon = AdventurerState.BeaconUnit;
        float tx, ty;
        if (AdventurerUtil.IsAlive(beacon))
        {
          tx = GetUnitX(beacon);
          ty = GetUnitY(beacon);
        }
        else if (heroAlive)
        {
          tx = GetUnitX(hero);
          ty = GetUnitY(hero);
        }
        else
        {
          return;
        }

        BossFrame.TelegraphCircle(enc, tx, ty, 300f, 2.5f, 260f, hits =>
        {
          if (hits == 0 && enc.Alive)
          {
            BossFrame.OpenWeakPoint(enc);
            Tell.Now("The Behemoth's teeth stick in the floor -- Weak Point open!");
          }
        });
      }
    }

    // ---- Sjonnir (B12): the 3 forges --------------------------------------------------------------------------------
    internal static unit[] SjonnirForges = new unit[3];
    internal static int[] ForgePips = new int[3];
    internal static float[] ForgeSilentUntil = new float[3];
    private static int _activeForge = -1;
    private static float _forgeSpawnAt;
    private static float _sjonnirRingAt;
    private static bool _sjonnirEarthenSpawned;
    private static effect _activeForgeFx;

    internal static void InitSjonnir(BossEncounter enc)
    {
      CleanupSjonnir();
      _activeForge = 0;
      _forgeSpawnAt = 4f;
      _sjonnirRingAt = 15f;
      _sjonnirEarthenSpawned = false;

      for (var i = 0; i < 3; i++)
      {
        var a = i * 2.094395f;
        var fx = enc.HomeX + 330f * Cos(a);
        var fy = enc.HomeY + 330f * Sin(a);
        var u = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.MarkerUnitId, fx, fy, 270f);
        SetUnitInvulnerable(u, false);
        BlzSetUnitName(u, "Iron Forge " + I2S(i + 1));
        BlzSetUnitMaxHP(u, 99999);
        SetUnitState(u, UNIT_STATE_LIFE, 99999);
        SjonnirForges[i] = u;
        ForgePips[i] = 2;
        ForgeSilentUntil[i] = 0f;
      }

      SetActiveForgeFx(0);
    }

    internal static void CleanupSjonnir()
    {
      for (var i = 0; i < 3; i++)
      {
        if (SjonnirForges[i] != null && GetUnitTypeId(SjonnirForges[i]) != 0)
        {
          RemoveUnit(SjonnirForges[i]);
        }

        SjonnirForges[i] = null;
        ForgePips[i] = 0;
        ForgeSilentUntil[i] = 0f;
      }

      if (_activeForgeFx != null)
      {
        DestroyEffect(_activeForgeFx);
        _activeForgeFx = null;
      }

      _activeForge = -1;
      _sjonnirEarthenSpawned = false;
    }

    private static void SetActiveForgeFx(int idx)
    {
      if (_activeForgeFx != null)
      {
        DestroyEffect(_activeForgeFx);
        _activeForgeFx = null;
      }

      _activeForge = idx;
      if (idx >= 0 && idx < 3 && SjonnirForges[idx] != null)
      {
        _activeForgeFx = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl",
          GetUnitX(SjonnirForges[idx]), GetUnitY(SjonnirForges[idx]));
      }
    }

    internal static bool HasActiveForgeNear(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero) || _activeForge < 0 || SjonnirForges[_activeForge] == null)
      {
        return false;
      }

      var f = SjonnirForges[_activeForge];
      return AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), GetUnitX(f), GetUnitY(f)) <= 1200f * 1200f;
    }

    internal static bool OnForgeHit(unit target)
    {
      if (target == null)
      {
        return false;
      }

      var enc = BossFrame.FindByCode("B12");
      if (enc == null || !enc.Alive)
      {
        return false;
      }

      for (var i = 0; i < 3; i++)
      {
        if (SjonnirForges[i] != target)
        {
          continue;
        }

        if (ForgeSilentUntil[i] > enc.Clock)
        {
          return true;
        }

        ForgePips[i]--;
        Cue.PlayNear(Cue.BarHit, GetUnitX(target), GetUnitY(target), 1500f, 2 - ForgePips[i]);
        if (ForgePips[i] <= 0)
        {
          ForgeSilentUntil[i] = enc.Clock + 45f;
          ForgePips[i] = 0;
          Cue.PlayNear(Cue.BarBreak, GetUnitX(target), GetUnitY(target));
          AdventurerUtil.FloatText(GetUnitX(target), GetUnitY(target), "Forge silent (45 s)!", 80, 220, 255, 2.0f);

          // Activate next non-silent forge, or open 6 s Weak Point if all 3 are silent!
          var next = -1;
          for (var k = 1; k <= 3; k++)
          {
            var idx = (i + k) % 3;
            if (ForgeSilentUntil[idx] <= enc.Clock)
            {
              ForgePips[idx] = 2;
              next = idx;
              break;
            }
          }

          SetActiveForgeFx(next);
          if (next < 0)
          {
            BossFrame.OpenWeakPoint(enc, 6.0f);
            Tell.Now("All three forges silenced -- Sjonnir's Weak Point open for 6 s!");
          }
        }
        else
        {
          AdventurerUtil.FloatText(GetUnitX(target), GetUnitY(target), "Forge 1/2 - Hit with Q!", 90, 220, 255, 1.5f);
        }

        return true;
      }

      return false;
    }

    internal static void TickSjonnir(BossEncounter enc)
    {
      // Re-awaken any forge whose 45 s silence expired if no forge is currently active
      if (_activeForge < 0)
      {
        for (var i = 0; i < 3; i++)
        {
          if (ForgeSilentUntil[i] <= enc.Clock)
          {
            ForgePips[i] = 2;
            SetActiveForgeFx(i);
            break;
          }
        }
      }

      // Active glowing forge sends 2 iron dwarves (scaled guards) every 8 s
      if (_activeForge >= 0 && SjonnirForges[_activeForge] != null && enc.Clock >= _forgeSpawnAt)
      {
        _forgeSpawnAt = enc.Clock + 8f;
        var fx = GetUnitX(SjonnirForges[_activeForge]);
        var fy = GetUnitY(SjonnirForges[_activeForge]);
        for (var k = 0; k < 2 && enc.Adds.Count < 10; k++)
        {
          var d = Foes.SpawnGuard(fx + (k == 0 ? -60f : 60f), fy, false, false, 0);
          if (d != null)
          {
            if (AdventurerUtil.IsAlive(AdventurerState.Hero))
            {
              IssuePointOrder(d, "attack", GetUnitX(AdventurerState.Hero), GetUnitY(AdventurerState.Hero));
            }

            enc.Adds.Add(d);
          }
        }
      }

      // Lightning ring around Sjonnir (radius 300) every 15 s, 2 s warning
      if (enc.Clock >= _sjonnirRingAt)
      {
        _sjonnirRingAt = enc.Clock + 15f;
        BossFrame.TelegraphCircle(enc, GetUnitX(enc.Unit), GetUnitY(enc.Unit), 300f, 2.0f, 240f);
      }

      // Below 25% HP: 4 earthen arrive and fight for Brann!
      var hpPct = GetUnitState(enc.Unit, UNIT_STATE_LIFE) / GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
      if (!_sjonnirEarthenSpawned && hpPct <= 0.25f && AdventurerState.Owner != null)
      {
        _sjonnirEarthenSpawned = true;
        Tell.Now("Four Earthen storm the forge to fight beside you!");
        for (var k = 0; k < 4; k++)
        {
          var a = k * 1.570796f;
          var e = CreateUnit(AdventurerState.Owner, AdventurerConfig.EarthenAllyUnitId,
            enc.HomeX + 260f * Cos(a), enc.HomeY + 260f * Sin(a), 270f);
          BlzSetUnitName(e, "Earthen Ally");
          BlzSetUnitMaxHP(e, 900);
          SetUnitState(e, UNIT_STATE_LIFE, 900);
          UnitApplyTimedLife(e, AdventurerConfig.TimedLifeBuffId, 60f);
          IssueTargetOrder(e, "attack", enc.Unit);
        }
      }
    }
  }
}
