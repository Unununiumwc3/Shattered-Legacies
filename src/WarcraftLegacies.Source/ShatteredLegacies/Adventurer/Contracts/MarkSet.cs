using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.1 / 0.89.2 (Section 5): unified contract/journal place tracker.
  // Four modes:
  //   ModeTouch (Seconds <= 0): instant complete within 150.
  //   ModeHold: overhead bar; leaving circle stops progress, being hit does NOT.
  //   ModeQuietly: overhead bar; being hit resets progress.
  //   ModeShoot: targetable neutral props with overhead pips; each Blunderbuss [Q] removes 1 pip (2.5 s CD, 0 mana).
  internal sealed class MarkSet
  {
    internal const float DefaultRadius = 260f;
    internal const int ModeTouch = 0;
    internal const int ModeQuietly = 1;
    internal const int ModeHold = 2;
    internal const int ModeShoot = 3;

    private const string Glow = "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl";
    private const string GroundHalo = "Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl";
    private const string Lit = "Abilities\\Spells\\Human\\Flare\\FlareCaster.mdl";

    private static int _nextTagId;
    private static List<MarkSet> _shootSets = new();

    internal readonly List<float> X = new();
    internal readonly List<float> Y = new();
    internal readonly List<bool> Done = new();
    internal readonly List<unit> ShootTargets = new();
    internal readonly List<int> PipsLeft = new();
    private readonly List<effect> _fx = new();
    private readonly List<effect> _haloFx = new();
    private readonly List<minimapicon> _icons = new();
    private readonly string _tag;
    internal int Mode;
    internal float Seconds;
    internal float Radius = DefaultRadius;
    internal bool Hidden;
    internal int DoneCount;
    internal int LastDone = -1;
    internal int ShootMaxPips = 2;
    private int _at = -1;
    private float _channel;
    private float _hitClock;
    private float _barFloatClock;

    internal MarkSet(float seconds, int mode = -1)
    {
      Seconds = seconds;
      if (mode >= 0)
      {
        Mode = mode;
      }
      else
      {
        Mode = seconds <= 0f ? ModeTouch : ModeQuietly;
      }

      if (Mode == ModeTouch)
      {
        Radius = 150f;
      }

      _nextTagId++;
      _tag = "mark:" + I2S(_nextTagId);
      if (Mode == ModeShoot)
      {
        _shootSets.Add(this);
      }
    }

    internal static MarkSet Touch() => new MarkSet(0f, ModeTouch);
    internal static MarkSet Hold(float seconds, float radius = DefaultRadius) => new MarkSet(seconds, ModeHold) { Radius = radius };
    internal static MarkSet Quietly(float seconds, float radius = DefaultRadius) => new MarkSet(seconds, ModeQuietly) { Radius = radius };
    internal static MarkSet Shoot(int pipsPerTarget = 2) => new MarkSet(0f, ModeShoot) { ShootMaxPips = pipsPerTarget };

    internal void Add(float x, float y, bool findGround)
    {
      if (findGround)
      {
        AdventurerUtil.FindWalkable(ref x, ref y);
      }

      X.Add(x);
      Y.Add(y);
      Done.Add(false);
      _fx.Add(null);
      _haloFx.Add(null);
      _icons.Add(null);
      PipsLeft.Add(Mode == ModeShoot ? ShootMaxPips : 0);

      unit target = null;
      if (Mode == ModeShoot)
      {
        AdventurerConfig.EnsureIds();
        target = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.MarkerUnitId, x, y, 270f);
        if (target != null)
        {
          SetUnitInvulnerable(target, false);
          BlzSetUnitMaxHP(target, 5000);
          SetUnitState(target, UNIT_STATE_LIFE, 5000);
        }
      }

      ShootTargets.Add(target);
      if (!Hidden)
      {
        Show(X.Count - 1);
      }
    }

    internal void Show(int i)
    {
      if (!Features.BrannMapIcons && _icons[i] == null)
      {
        var icon = CreateMinimapIcon(X[i], Y[i], 80, 200, 255, SkinManagerGetLocalPath("MinimapQuestObjectivePrimary"),
          FOG_OF_WAR_MASKED);
        SetMinimapIconVisible(icon, GetLocalPlayer() == AdventurerState.Owner);
        _icons[i] = icon;
      }

      if (_fx[i] == null)
      {
        var isOwner = GetLocalPlayer() == AdventurerState.Owner;
        var fx = AddSpecialEffect(isOwner ? Glow : "", X[i], Y[i]);
        BlzSetSpecialEffectScale(fx, 1.9f);
        _fx[i] = fx;
        var halo = AddSpecialEffect(isOwner ? GroundHalo : "", X[i], Y[i]);
        BlzSetSpecialEffectScale(halo, 1.6f);
        _haloFx[i] = halo;
      }
    }

    // Called from BrannSpells.OnBlunderbuss when Brann shoots a Shoot target with Q
    internal static bool OnBlunderbussHit(unit target)
    {
      if (target == null)
      {
        return false;
      }

      for (var s = _shootSets.Count - 1; s >= 0; s--)
      {
        var set = _shootSets[s];
        for (var i = 0; i < set.ShootTargets.Count; i++)
        {
          if (!set.Done[i] && set.ShootTargets[i] == target)
          {
            set.PipsLeft[i]--;
            var left = set.PipsLeft[i];
            var done = set.ShootMaxPips - left;
            Cue.Play(left <= 0 ? Cue.StepDone : Cue.BarHit, AdventurerState.Owner, done);
            if (left <= 0)
            {
              set.Finish(i);
            }
            else
            {
              AdventurerUtil.FloatText(set.X[i], set.Y[i], PipString(left, set.ShootMaxPips), 80, 200, 255, 2.0f);
            }

            return true;
          }
        }
      }

      return false;
    }

    internal static bool HasActiveShootNear(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return false;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      for (var s = 0; s < _shootSets.Count; s++)
      {
        var set = _shootSets[s];
        for (var i = 0; i < set.X.Count; i++)
        {
          if (!set.Done[i] && AdventurerUtil.DistSq(hx, hy, set.X[i], set.Y[i]) <= 1000f * 1000f)
          {
            return true;
          }
        }
      }

      return false;
    }

    private static string PipString(int left, int max)
    {
      var s = "";
      for (var i = 0; i < max; i++)
      {
        s += i < left ? "O" : ".";
      }

      return "[" + s + "]";
    }

    internal bool Tick(float dt)
    {
      if (Mode == ModeShoot)
      {
        // Periodically float remaining pips over open shoot targets when Brann is nearby
        var h = AdventurerUtil.ActiveUnit();
        if (AdventurerUtil.IsAlive(h) && AdventurerState.Clock >= _barFloatClock)
        {
          _barFloatClock = AdventurerState.Clock + 2.0f;
          var shx = GetUnitX(h);
          var shy = GetUnitY(h);
          for (var i = 0; i < X.Count; i++)
          {
            if (!Done[i] && AdventurerUtil.DistSq(shx, shy, X[i], Y[i]) <= 900f * 900f)
            {
              AdventurerUtil.FloatText(X[i], Y[i], PipString(PipsLeft[i], ShootMaxPips), 80, 200, 255, 1.8f);
            }
          }
        }

        return false;
      }

      var hero = AdventurerUtil.ActiveUnit();
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        Reset();
        return false;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var at = -1;
      var reveals = Equipment.EquipEffects.RevealsTraps();
      for (var i = 0; i < X.Count; i++)
      {
        var seenHidden = !Hidden || BrannSpells.IsInBeaconLight(X[i], Y[i])
                         || (reveals && AdventurerUtil.DistSq(hx, hy, X[i], Y[i]) <= 600f * 600f);
        if (Hidden && !Done[i] && seenHidden)
        {
          Show(i);
        }

        if (!Done[i] && AdventurerUtil.DistSq(hx, hy, X[i], Y[i]) <= Radius * Radius && seenHidden)
        {
          at = i;
          break;
        }
      }

      var prevAt = _at;
      var hitReset = Mode == ModeQuietly && BrannSpells.LastHeroHit > _hitClock;
      if (at != _at || hitReset)
      {
        _at = at;
        _channel = 0f;
        _hitClock = BrannSpells.LastHeroHit;
      }

      if (at < 0)
      {
        if (prevAt >= 0)
        {
          BrannAnim.StopChannel(_tag);
        }

        return false;
      }

      if (Mode == ModeTouch || Seconds <= 0f)
      {
        Finish(at);
        return true;
      }

      if (Mode == ModeQuietly)
      {
        BrannAnim.StartChannel(hero, _tag);
      }

      var effSec = Equipment.EquipEffects.ChannelDuration(Seconds);
      _channel += dt;
      if (_channel < effSec)
      {
        var rem = R2I(effSec - _channel + 0.5f);
        if (rem > 0 && AdventurerState.Clock >= _barFloatClock)
        {
          _barFloatClock = AdventurerState.Clock + 1.0f;
          var lbl = Mode == ModeHold ? "Hold: " : "Quiet: ";
          AdventurerUtil.FloatText(hx, hy, lbl + I2S(rem) + " s", 255, 220, 90, 0.9f);
        }

        return false;
      }

      Finish(at);
      return true;
    }

    private void Finish(int i)
    {
      Done[i] = true;
      DoneCount++;
      LastDone = i;
      Hide(i);
      if (i < ShootTargets.Count && ShootTargets[i] != null && GetUnitTypeId(ShootTargets[i]) != 0)
      {
        var deadTarget = ShootTargets[i];
        ShootTargets[i] = null;
        AdventurerUtil.Defer("brann markset rm", () =>
        {
          if (deadTarget != null && GetUnitTypeId(deadTarget) != 0) RemoveUnit(deadTarget);
        });
      }

      DestroyEffect(AddSpecialEffect(Lit, X[i], Y[i]));
      Cue.Play(Cue.StepDone, AdventurerState.Owner);
      Reset();
    }

    internal void Reopen(int i)
    {
      if (Done[i])
      {
        Done[i] = false;
        DoneCount--;
        Show(i);
      }
    }

    internal float SecondsLeft() => _at < 0 ? 0f : Seconds - _channel;

    private void Reset()
    {
      if (_at >= 0)
      {
        BrannAnim.StopChannel(_tag);
      }

      _at = -1;
      _channel = 0f;
    }

    private void Hide(int i)
    {
      if (_fx[i] != null)
      {
        DestroyEffect(_fx[i]);
        _fx[i] = null;
      }

      if (i < _haloFx.Count && _haloFx[i] != null)
      {
        DestroyEffect(_haloFx[i]);
        _haloFx[i] = null;
      }

      if (_icons[i] != null)
      {
        DestroyMinimapIcon(_icons[i]);
        _icons[i] = null;
      }
    }

    internal void Remove()
    {
      _shootSets.Remove(this);
      for (var i = 0; i < X.Count; i++)
      {
        Hide(i);
        if (i < ShootTargets.Count && ShootTargets[i] != null && GetUnitTypeId(ShootTargets[i]) != 0)
        {
          RemoveUnit(ShootTargets[i]);
          ShootTargets[i] = null;
        }
      }

      X.Clear();
      Y.Clear();
      Done.Clear();
      ShootTargets.Clear();
      PipsLeft.Clear();
      _fx.Clear();
      _haloFx.Clear();
      _icons.Clear();
      DoneCount = 0;
      Reset();
    }
  }
}
