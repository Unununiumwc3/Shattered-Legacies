using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.1: the places a contract (or a Journal chapter) wants Brann to work at. One place = a light-blue minimap symbol
  // and a glow, both only for Brann, and a channel: he stands within `Radius` for `Seconds`. Damage sets the channel back
  // to 0. `Hidden` places have no glow and count only in the light of his Beacon. Every set must be Removed at its end.
  internal sealed class MarkSet
  {
    internal const float DefaultRadius = 260f;
    private const string Glow = "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl";
    private const string Lit = "Abilities\\Spells\\Human\\Flare\\FlareCaster.mdl";

    internal readonly List<float> X = new();
    internal readonly List<float> Y = new();
    internal readonly List<bool> Done = new();
    private readonly List<effect> _fx = new();
    private readonly List<minimapicon> _icons = new();
    internal float Seconds;
    internal float Radius = DefaultRadius;
    internal bool Hidden;
    internal int DoneCount;
    internal int LastDone = -1;
    private int _at = -1;
    private float _channel;
    private float _hitClock;

    internal MarkSet(float seconds)
    {
      Seconds = seconds;
    }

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
      _icons.Add(null);
      if (!Hidden)
      {
        Show(X.Count - 1);
      }
    }

    internal void Show(int i)
    {
      if (_icons[i] == null)
      {
        var icon = CreateMinimapIcon(X[i], Y[i], 80, 200, 255, SkinManagerGetLocalPath("MinimapQuestObjectivePrimary"),
          FOG_OF_WAR_MASKED);
        SetMinimapIconVisible(icon, GetLocalPlayer() == AdventurerState.Owner);
        _icons[i] = icon;
      }

      if (_fx[i] == null)
      {
        _fx[i] = AddSpecialEffect(GetLocalPlayer() == AdventurerState.Owner ? Glow : "", X[i], Y[i]);
      }
    }

    // one tick (seconds since the last one); true when a place was finished in it (its number is in LastDone)
    internal bool Tick(float dt)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        Reset();
        return false;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var at = -1;
      for (var i = 0; i < X.Count; i++)
      {
        if (Hidden && !Done[i] && BrannSpells.IsInBeaconLight(X[i], Y[i]))
        {
          Show(i);
        }

        if (!Done[i] && AdventurerUtil.DistSq(hx, hy, X[i], Y[i]) <= Radius * Radius
            && (!Hidden || BrannSpells.IsInBeaconLight(X[i], Y[i])))
        {
          at = i;
          break;
        }
      }

      if (at != _at || BrannSpells.LastHeroHit > _hitClock)
      {
        _at = at;
        _channel = 0f;
        _hitClock = BrannSpells.LastHeroHit;
      }

      if (at < 0)
      {
        BrannAnim.StopChannel("mark");
        return false;
      }

      BrannAnim.StartChannel(hero, "mark");
      _channel += dt;
      if (_channel < Seconds)
      {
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
      DestroyEffect(AddSpecialEffect(Lit, X[i], Y[i]));
      Reset();
    }

    // a finished place is open again (a ward stone that was broken, water that dried up)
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
        BrannAnim.StopChannel("mark");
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

      if (_icons[i] != null)
      {
        DestroyMinimapIcon(_icons[i]);
        _icons[i] = null;
      }
    }

    internal void Remove()
    {
      for (var i = 0; i < X.Count; i++)
      {
        Hide(i);
      }

      X.Clear();
      Y.Clear();
      Done.Clear();
      _fx.Clear();
      _icons.Clear();
      DoneCount = 0;
      Reset();
    }
  }
}
