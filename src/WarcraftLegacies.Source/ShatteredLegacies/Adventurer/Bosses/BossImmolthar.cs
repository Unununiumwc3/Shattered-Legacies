using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses
{
  // 0.89.5: Boss B4 -- Immol'thar (Dire Maul courtyard, -16576, -9664).
  // Puzzle mechanic: 4 Arcane Pylons tether Immol'thar with live mana-burn beams and make him completely
  // invulnerable while any Pylon stands. Destroying all 4 breaks his ward for 25 s (+ opens a 6 s Weak Point);
  // after 25 s the 4 Pylons reform. Drops Eye of Immol'thar (IZjh Boss Core) + permanent Arcane Ward (+100 HP / +50 Mana).
  internal static class BossImmolthar
  {
    internal const float B4X = -16576f;
    internal const float B4Y = -9664f;
    internal const float B4Half = 380f;
    internal const float VulnerableWindowSec = 25f;

    private static float[] PylonOffX = { -250f, 250f, 250f, -250f };
    private static float[] PylonOffY = { -250f, -250f, 250f, 250f };

    internal static unit[] Pylons = new unit[4];
    private static effect[] _pylonFx = new effect[4];
    private static lightning[] _tethers = new lightning[4];
    private static effect _invulFx;
    private static bool _shielded;
    private static float _respawnAt;
    private static float _lastHintAt;
    private static bool _warnedReform;
    private static bool _wardGranted;
    private static AiRepeat _wakeTask;

    internal static void Setup()
    {
      if (_wakeTask != null)
      {
        return;
      }

      _wakeTask = AiApi.Every("immolthar wake", 3f, TickProximityWake);
    }

    internal static void Stop()
    {
      _wakeTask?.Stop();
      _wakeTask = null;
      Cleanup();
    }

    internal static void ResetForTest()
    {
      Stop();
      _wardGranted = false;
    }

    private static void TickProximityWake()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      if (GameTimeManager.Turn < 5 || BossFrame.DefeatedCodes.Contains("B4") || BossFrame.FindByCode("B4") != null)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), B4X, B4Y) <= 550f * 550f)
      {
        Wake(1);
      }
    }

    internal static BossEncounter Wake(int tierOverride = 1)
    {
      AdventurerConfig.EnsureIds();
      var existing = BossFrame.FindByCode("B4");
      if (existing != null && existing.Alive && AdventurerUtil.IsAlive(existing.Unit))
      {
        return existing;
      }

      Cleanup();
      var local = !AdventurerState.Active || !AdventurerState.IsHuman;
      var enc = BossFrame.Spawn(
        "B4", "Immol'thar", AdventurerConfig.BossImmoltharId, tierOverride, local, false,
        B4X, B4Y, B4Half,
        AdventurerConfig.CoreImmoltharId, "", "", "",
        TickImmolthar, OnImmoltharDefeated);

      if (enc != null)
      {
        SpawnPylons(enc);
        Tell.NoteBrann("Immol'thar awakens in Dire Maul! Shatter all 4 Arcane Pylons to break his invulnerability!");
      }

      return enc;
    }

    internal static int LivingPylonCount()
    {
      var n = 0;
      for (var i = 0; i < 4; i++)
      {
        if (AdventurerUtil.IsAlive(Pylons[i]))
        {
          n++;
        }
      }

      return n;
    }

    internal static void SpawnPylons(BossEncounter enc)
    {
      CleanupPylonsAndFx();
      if (enc == null || !AdventurerUtil.IsAlive(enc.Unit))
      {
        return;
      }

      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      for (var i = 0; i < 4; i++)
      {
        var px = B4X + PylonOffX[i];
        var py = B4Y + PylonOffY[i];
        var p = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.ArcanePylonUnitId, px, py, 270f);
        BlzSetUnitMaxHP(p, 900);
        SetUnitState(p, UNIT_STATE_LIFE, 900);
        Pylons[i] = p;
        _pylonFx[i] = AddSpecialEffectTarget("war3mapImported\\ImmolationBlueTarget.mdx", p, "origin");
        _tethers[i] = AddLightning("MFPB", true, px, py, bx, by);
      }

      _shielded = true;
      _respawnAt = 0f;
      _warnedReform = false;
      _lastHintAt = enc.Clock;
      SetUnitInvulnerable(enc.Unit, true);
      _invulFx = AddSpecialEffectTarget("Abilities\\Spells\\Undead\\AntiMagicShell\\AntiMagicShell.mdl", enc.Unit, "origin");
      AdventurerUtil.FloatText(bx, by, "Arcane Pylons active (4) - IMMUNE!", 200, 130, 255, 2.2f);
    }

    internal static void TickImmolthar(BossEncounter enc)
    {
      if (enc == null || !enc.Alive || !AdventurerUtil.IsAlive(enc.Unit))
      {
        return;
      }

      var bx = GetUnitX(enc.Unit);
      var by = GetUnitY(enc.Unit);
      var alive = 0;

      // Update live lightning tethers & clean up dead pylons
      for (var i = 0; i < 4; i++)
      {
        if (AdventurerUtil.IsAlive(Pylons[i]))
        {
          alive++;
          if (_tethers[i] != null)
          {
            MoveLightning(_tethers[i], true, GetUnitX(Pylons[i]), GetUnitY(Pylons[i]), bx, by);
          }
        }
        else
        {
          if (_pylonFx[i] != null)
          {
            DestroyEffect(_pylonFx[i]);
            _pylonFx[i] = null;
          }

          if (_tethers[i] != null)
          {
            DestroyLightning(_tethers[i]);
            _tethers[i] = null;
          }

          Pylons[i] = null;
        }
      }

      if (_shielded)
      {
        if (alive == 0)
        {
          // All 4 Pylons destroyed -> break invulnerability for 25 s and open a 6 s Weak Point!
          _shielded = false;
          _respawnAt = enc.Clock + VulnerableWindowSec;
          _warnedReform = false;
          if (_invulFx != null)
          {
            DestroyEffect(_invulFx);
            _invulFx = null;
          }

          SetUnitInvulnerable(enc.Unit, false);
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\DispelMagic\\DispelMagicTarget.mdl", bx, by));
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.mdl", bx, by));
          AdventurerUtil.FloatText(bx, by, "VULNERABLE (25 s)!", 255, 220, 80, 2.2f);
          Cue.PlayNear(Cue.BarBreak, bx, by);
          BossFrame.OpenWeakPoint(enc, 6.0f);
          Tell.Now("All 4 Arcane Pylons shattered! Immol'thar is vulnerable for 25 s!");
          return;
        }

        // Remind players to smash the Pylons
        if (enc.Clock - _lastHintAt >= 3.5f)
        {
          _lastHintAt = enc.Clock;
          AdventurerUtil.FloatText(bx, by, "IMMUNE - Destroy Pylons (" + I2S(alive) + " left)!", 200, 130, 255, 1.5f);
        }

        // Void eruption circle every 9 s while shielded
        if (enc.Clock >= enc.NextAttack1At)
        {
          enc.NextAttack1At = enc.Clock + 9f;
          var hero = AdventurerState.Hero;
          var tx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : bx;
          var ty = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : by;
          BossFrame.TelegraphCircle(enc, tx, ty, 260f, 2.0f, 210f);
        }

        return;
      }

      // Vulnerable window (25 s): Void Cone + Break Bar + Pylon reform warning
      if (!_warnedReform && _respawnAt > 0f && enc.Clock >= _respawnAt - 5f)
      {
        _warnedReform = true;
        AdventurerUtil.FloatText(bx, by, "Pylons reforming in 5 s!", 200, 130, 255, 1.8f);
      }

      if (_respawnAt > 0f && enc.Clock >= _respawnAt && !enc.BarOpen)
      {
        SpawnPylons(enc);
        Tell.Now("Immol'thar's 4 Arcane Pylons reform -- shatter them again!");
        return;
      }

      if (!enc.BarOpen && enc.Clock >= enc.NextAttack1At)
      {
        enc.NextAttack1At = enc.Clock + 8f;
        var hero = AdventurerState.Hero;
        var dir = AdventurerUtil.IsAlive(hero) ? Atan2(GetUnitY(hero) - by, GetUnitX(hero) - bx) : GetUnitFacing(enc.Unit) * 0.01745329f;
        BossFrame.TelegraphCone(enc, dir, 400f, 0.87266f, 1.5f, 240f, null);
      }

      if (!enc.BarOpen && enc.Clock >= enc.NextAttack2At)
      {
        enc.NextAttack2At = enc.Clock + 18f;
        BossFrame.StartBreakBar(enc, 3, 7.0f, false, frac =>
        {
          if (enc.Alive && frac > 0f && AdventurerUtil.IsAlive(enc.Unit))
          {
            var maxHp = GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE);
            var next = GetUnitState(enc.Unit, UNIT_STATE_LIFE) + maxHp * 0.08f * frac;
            SetUnitState(enc.Unit, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
          }
        });
      }
    }

    private static void OnImmoltharDefeated(BossEncounter enc)
    {
      Cleanup();
      if (!_wardGranted && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        _wardGranted = true;
        var h = AdventurerState.Hero;
        BlzSetUnitMaxHP(h, BlzGetUnitMaxHP(h) + 100);
        SetUnitState(h, UNIT_STATE_LIFE, GetUnitState(h, UNIT_STATE_LIFE) + 100f);
        BlzSetUnitMaxMana(h, BlzGetUnitMaxMana(h) + 50);
        SetUnitState(h, UNIT_STATE_MANA, GetUnitState(h, UNIT_STATE_MANA) + 50f);
        DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl", h, "origin"));
        Tell.NoteBrann("Arcane Ward gained from Immol'thar: +100 permanent Max HP and +50 Max Mana!");
      }
    }

    internal static void Cleanup()
    {
      CleanupPylonsAndFx();
      _shielded = false;
      _respawnAt = 0f;
      _warnedReform = false;
    }

    private static void CleanupPylonsAndFx()
    {
      for (var i = 0; i < 4; i++)
      {
        if (_pylonFx[i] != null)
        {
          DestroyEffect(_pylonFx[i]);
          _pylonFx[i] = null;
        }

        if (_tethers[i] != null)
        {
          DestroyLightning(_tethers[i]);
          _tethers[i] = null;
        }

        if (Pylons[i] != null && GetUnitTypeId(Pylons[i]) != 0)
        {
          RemoveUnit(Pylons[i]);
        }

        Pylons[i] = null;
      }

      if (_invulFx != null)
      {
        DestroyEffect(_invulFx);
        _invulFx = null;
      }
    }
  }
}
