using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.86.0 (N48 Void Push-Out): keeps units from getting stranded in black void tiles (blink, knockback, teleport,
  /// dungeon wall clips). Event-driven:
  ///   1. One WC3 region built from VoidPushOutData.Rects triggers immediately when any unit enters void.
  ///   2. Spell cast events near void add the caster (and optional target) to a tiny tracked list for 4 s so delayed
  ///      blinks/knockbacks are caught without scanning all ~3,000-4,600 map units.
  ///   3. A 0.5 s AiApi.Every task sweeps ONLY that tiny tracked list (normally 0-5 units).
  /// Exempt units: structures, hidden (incl. AirTransport cargo), Locust, invulnerable, active SkyLanes airships,
  /// and anything explicitly marked via <see cref="SetExempt"/>.
  /// </summary>
  internal static class VoidPushOut
  {
    private const float TrackDuration = 4f;
    private const int MaxPushSteps = 24;
    private const int NearVoidTiles = 5;

    private static readonly int[] DirX = { 1, 1, 0, -1, -1, -1, 0, 1 };
    private static readonly int[] DirY = { 0, 1, 1, 1, 0, -1, -1, -1 };
    private static readonly int LocustAbility = FourCC("Aloc");

    // 0 = non-void, 1..8 = direction index (0..7) + 1
    private static byte[] _dir = new byte[0];
    private static readonly HashSet<unit> Exempt = new();
    private static readonly HashSet<unit> TrackedSet = new();
    private static readonly List<unit> Tracked = new();
    private static readonly List<float> TrackedUntil = new();

    private static float _elapsed;
    private static bool _started;
    internal static int PushedCount;

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      DecodeCompass();

      // 1. Single region covering all merged void rectangles
      var r = CreateRegion();
      var rects = VoidPushOutData.Rects;
      for (var i = 0; i + 3 < rects.Length; i += 4)
      {
        var rc = Rect(rects[i], rects[i + 1], rects[i + 2], rects[i + 3]);
        RegionAddRect(r, rc);
        RemoveRect(rc);
      }

      var enterTrig = CreateTrigger();
      TriggerRegisterEnterRegion(enterTrig, r, null);
      TriggerAddAction(enterTrig, () => AiApi.Safe("void pushout enter", OnEnterVoid));

      // 2. Track spell casters / targets near void edges (catches delayed blinks, leaps, knockbacks)
      var spellTrig = CreateTrigger();
      for (var p = 0; p < 24; p++)
      {
        var pl = Player(p);
        TriggerRegisterPlayerUnitEvent(spellTrig, pl, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        TriggerRegisterPlayerUnitEvent(spellTrig, pl, EVENT_PLAYER_UNIT_SPELL_ENDCAST, null);
      }

      TriggerAddAction(spellTrig, () => AiApi.Safe("void pushout spell", OnSpellNearVoid));

      // 3. Slow sweep over ONLY the small tracked list (never whole-map enumeration)
      AiApi.Every("void pushout", 0.5f, SweepTracked);
    }

    internal static void SetExempt(unit u, bool exempt)
    {
      if (u == null)
      {
        return;
      }

      if (exempt)
      {
        Exempt.Add(u);
      }
      else
      {
        Exempt.Remove(u);
      }
    }

    private static void DecodeCompass()
    {
      var total = VoidPushOutData.Width * VoidPushOutData.Height;
      _dir = new byte[total];
      var s = VoidPushOutData.CompassRle;
      var len = s.Length;
      var outIdx = 0;
      var count = 0;
      for (var i = 0; i < len; i++)
      {
        var ch = s[i];
        if (ch >= '0' && ch <= '9')
        {
          count = count * 10 + (ch - '0');
          continue;
        }

        var run = count > 0 ? count : 1;
        count = 0;
        byte val = 0;
        if (ch >= 'A' && ch <= 'H')
        {
          val = (byte)(ch - 'A' + 1);
        }

        if (val != 0)
        {
          for (var k = 0; k < run && outIdx < total; k++)
          {
            _dir[outIdx++] = val;
          }
        }
        else
        {
          outIdx += run;
        }
      }
    }

    private static int TileIndex(float x, float y, out int ti, out int tj)
    {
      ti = (int)((x - VoidPushOutData.MinX) / VoidPushOutData.Tile);
      tj = (int)((y - VoidPushOutData.MinY) / VoidPushOutData.Tile);
      if (ti < 0 || ti >= VoidPushOutData.Width || tj < 0 || tj >= VoidPushOutData.Height)
      {
        return -1;
      }

      return tj * VoidPushOutData.Width + ti;
    }

    private static bool IsInVoid(float x, float y)
    {
      var idx = TileIndex(x, y, out _, out _);
      return idx >= 0 && _dir[idx] != 0;
    }

    private static bool IsNearVoid(float x, float y)
    {
      if (TileIndex(x, y, out var ti, out var tj) < 0)
      {
        return false;
      }

      var w = VoidPushOutData.Width;
      var h = VoidPushOutData.Height;
      for (var dy = -NearVoidTiles; dy <= NearVoidTiles; dy += 2)
      {
        var nj = tj + dy;
        if (nj < 0 || nj >= h)
        {
          continue;
        }

        var row = nj * w;
        for (var dx = -NearVoidTiles; dx <= NearVoidTiles; dx += 2)
        {
          var ni = ti + dx;
          if (ni >= 0 && ni < w && _dir[row + ni] != 0)
          {
            return true;
          }
        }
      }

      return false;
    }

    private static bool ShouldSkip(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return true;
      }

      if (Exempt.Contains(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitHidden(u) ||
          GetUnitAbilityLevel(u, LocustAbility) > 0 || BlzIsUnitInvulnerable(u) || SkyLanes.IsFlying(u))
      {
        return true;
      }

      return false;
    }

    private static void OnEnterVoid()
    {
      var u = GetTriggerUnit();
      if (ShouldSkip(u))
      {
        return;
      }

      if (PushIfInVoid(u))
      {
        Track(u);
      }
    }

    private static void OnSpellNearVoid()
    {
      var caster = GetTriggerUnit();
      if (!ShouldSkip(caster) && IsNearVoid(GetUnitX(caster), GetUnitY(caster)))
      {
        Track(caster);
      }

      var target = GetSpellTargetUnit();
      if (target != null && !ShouldSkip(target) && IsNearVoid(GetUnitX(target), GetUnitY(target)))
      {
        Track(target);
      }
    }

    private static void Track(unit u)
    {
      var until = _elapsed + TrackDuration;
      if (TrackedSet.Contains(u))
      {
        for (var i = 0; i < Tracked.Count; i++)
        {
          if (Tracked[i] == u)
          {
            TrackedUntil[i] = until;
            return;
          }
        }

        return;
      }

      TrackedSet.Add(u);
      Tracked.Add(u);
      TrackedUntil.Add(until);
    }

    private static void SweepTracked()
    {
      _elapsed += 0.5f;
      for (var i = Tracked.Count - 1; i >= 0; i--)
      {
        var u = Tracked[i];
        var expired = _elapsed >= TrackedUntil[i];
        if (ShouldSkip(u))
        {
          if (u != null && (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f))
          {
            Exempt.Remove(u);
          }

          TrackedSet.Remove(u);
          Tracked.RemoveAt(i);
          TrackedUntil.RemoveAt(i);
          continue;
        }

        var pushed = PushIfInVoid(u);
        if (!pushed && expired)
        {
          TrackedSet.Remove(u);
          Tracked.RemoveAt(i);
          TrackedUntil.RemoveAt(i);
        }
      }
    }

    private static bool PushIfInVoid(unit u)
    {
      var x = GetUnitX(u);
      var y = GetUnitY(u);
      var idx = TileIndex(x, y, out var ti, out var tj);
      if (idx < 0 || _dir[idx] == 0)
      {
        return false;
      }

      var w = VoidPushOutData.Width;
      var h = VoidPushOutData.Height;
      var ci = ti;
      var cj = tj;
      for (var step = 0; step < MaxPushSteps; step++)
      {
        var d = _dir[cj * w + ci];
        if (d == 0)
        {
          break;
        }

        var ni = ci + DirX[d - 1];
        var nj = cj + DirY[d - 1];
        if (ni < 0 || ni >= w || nj < 0 || nj >= h)
        {
          break;
        }

        ci = ni;
        cj = nj;
      }

      if (ci == ti && cj == tj)
      {
        return false;
      }

      var tx = VoidPushOutData.MinX + (ci + 0.5f) * VoidPushOutData.Tile;
      var ty = VoidPushOutData.MinY + (cj + 0.5f) * VoidPushOutData.Tile;
      SetUnitX(u, tx);
      SetUnitY(u, ty);
      PushedCount++;
      return true;
    }
  }
}
