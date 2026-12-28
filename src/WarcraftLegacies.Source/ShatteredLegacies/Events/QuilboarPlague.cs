using System.Collections.Generic;
using MacroTools.DummyCasters;
using MacroTools.Extensions;
using MacroTools.Legends;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.0 (maintainer): THE PLAGUE GOES SOUTH -- a Scourge option (the Hourglass and the Frozen Throne: the same
  // research), unlocked once WL's Plague of Undeath has completed AND Dalaran's Violet Citadel, Lordaeron's Tyr's Hand,
  // and Quel'thalas's Silvermoon Palace have all fallen (counted permanently on first fall).
  internal static class QuilboarPlague
  {
    private const float DownsX = -12700f; // Razorfen Downs
    private const float DownsY = -8200f;
    private const int Bands = 6;
    private const int PerBand = 5;
    private const float Range = 420f;
    private const int PerCast = 3;
    private const float RoamSeconds = 30f;
    private const float MaxBoarLife = 180f;
    private const int MaxZombies = 40;
    private static readonly int Zombie = FourCC("nzom");
    private static readonly int InvulnerableAbil = FourCC("Avul");
    private static readonly int LocustAbil = FourCC("Aloc");
    private static readonly int TimedLifeBuff = FourCC("BTLF");
    private const string FxInfect = "Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudCaster.mdl";

    // Destinations: Orgrimmar, Thunder Bluff, Nordrassil, Auberdine, Feathermoon, Theramore
    private static readonly float[] TargetX = { -7424f, -15552f, -10496f, -16640f, -20288f, -7488f };
    private static readonly float[] TargetY = { -448f, -4096f, 10944f, 10048f, -8768f, -8768f };
    // Intermediate walkable waypoints (verified against PathingMap.json)
    private static readonly float[] MidX = { -11500f, -13800f, -11891f, -13722f, -16500f, -10200f };
    private static readonly float[] MidY = { -4200f, -6200f, 1717f, 2628f, -8600f, -8756f };

    private sealed class BoarState
    {
      internal unit Unit;
      internal int Band;
      internal bool PassedMid;
      internal float DestX;
      internal float DestY;
      internal float LastX;
      internal float LastY;
      internal int StuckTicks;
      internal bool Arrived;
      internal float RoamLeft;
      internal float LifeLeft;
    }

    private static readonly List<BoarState> _boars = new();
    private static readonly HashSet<unit> _infected = new();
    private static readonly List<unit> _zombies = new();
    private static readonly List<unit> _goneScratch = new();
    private static player _scourge;
    private static bool _started;

    // 0.89.1 (EV-5 "Razorfen Quarantine"): what Brann's contract changes
    internal static int SparedBands;
    internal static bool LateBoars;
    private const float LateSeconds = 90f;
    private static bool _marchPending;
    internal static bool Started => _started;

    // the north is falling: two of the three landmarks are gone, the boars come next (the contract's window)
    internal static bool Looming =>
      !_started && (_dalaranFell ? 1 : 0) + (_tyrsHandFell ? 1 : 0) + (_silvermoonFell ? 1 : 0) >= 2;

    private static AiRepeat _watchTask;
    private static AiRepeat _spreadTask;
    private static AiRepeat _marchTask;
    private static AiRepeat _eatTask;
    private static trigger _noFireTrig;
    private static trigger _deathTrig;
    private static AbilitySpecificDummyCaster _plagueCaster;

    // Permanent first-fall tracking for the three required northern landmarks
    private static bool _dalaranSeen;
    private static bool _dalaranFell;
    private static bool _tyrsHandSeen;
    private static bool _tyrsHandFell;
    private static bool _silvermoonSeen;
    private static bool _silvermoonFell;

    internal static void Setup()
    {
      _watchTask = AiApi.Every("plague goes south", 5f, Watch);
      var done = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(done, Player(i), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(done, () =>
      {
        if (GetResearched() == Objects088.PlagueGoesSouth && !_started)
        {
          var p = GetTriggerPlayer();
          AiApi.Safe("plague start", () =>
          {
            UpdateLandmarkFalls();
            if (CanUnlock(p))
            {
              MacroTools.Extensions.UnitExtensions.SafeDestroyTrigger(done);
              Start(p);
            }
          });
        }
      });
    }

    private static void CheckLandmark(Capital capital, player defender, ref bool seen, ref bool fell)
    {
      if (fell || capital == null)
      {
        return;
      }

      var u = capital.Unit;
      if (u == null)
      {
        if (seen)
        {
          fell = true;
        }
        return;
      }

      var alive = GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;
      var owner = GetOwningPlayer(u);
      if (alive && GetPlayerId(owner) < 24 && !IsPlayerEnemy(owner, defender))
      {
        seen = true;
        return;
      }

      if (!seen)
      {
        return; // still neutral/unassigned at setup
      }

      if (!alive || (GetPlayerId(owner) < 24 && IsPlayerEnemy(owner, defender)))
      {
        fell = true;
      }
    }

    private static void UpdateLandmarkFalls()
    {
      CheckLandmark(AllLegends.Dalaran.Dalaran, Player(7), ref _dalaranSeen, ref _dalaranFell);
      CheckLandmark(AllLegends.Lordaeron.TyrsHand, Player(9), ref _tyrsHandSeen, ref _tyrsHandFell);
      CheckLandmark(AllLegends.Quel.Silvermoon, Player(2), ref _silvermoonSeen, ref _silvermoonFell);
    }

    private static bool CanUnlock(player p) =>
      p != null
      && p.GetPlayerData().Faction?.Name == "Scourge"
      && GetPlayerTechCount(p, UPGRADE_R009_QUEST_COMPLETED_PLAGUE_OF_UNDEATH, true) > 0
      && _dalaranFell && _tyrsHandFell && _silvermoonFell;

    // Unlock only after Plague of Undeath AND Violet Citadel, Tyr's Hand, and Silvermoon Palace have all fallen.
    private static void Watch()
    {
      if (_started)
      {
        return;
      }

      UpdateLandmarkFalls();
      if (!_dalaranFell || !_tyrsHandFell || !_silvermoonFell)
      {
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!CanUnlock(p))
        {
          continue;
        }

        SetPlayerTechResearched(p, Objects088.PlagueGoesSouthCondition, 1);
        var glass = Hourglass.Get(i);
        if (AiApi.IsBot(p) && glass != null)
        {
          AiApi.FreeOrder(p, glass, Objects088.PlagueGoesSouth);
        }
      }
    }

    private static void Start(player p)
    {
      _started = true;
      _watchTask?.Stop();
      _scourge = p;
      AiApi.SetPlagueActive();
      var lich = CreateUnit(p, Objects088.Amnennar, DownsX, DownsY, 270f);
      SetHeroLevel(lich, 6, false);

      // §7.3 Razorfen Downs Scourge base (trainable reinforcements + defenders)
      CreateUnit(p, FourCC("unpl"), DownsX, DownsY - 300f, 270f);        // Necropolis
      CreateUnit(p, FourCC("usep"), DownsX + 350f, DownsY - 150f, 270f); // Crypt
      CreateUnit(p, FourCC("uslh"), DownsX - 350f, DownsY - 150f, 270f); // Slaughterhouse
      CreateUnit(p, FourCC("uzg1"), DownsX + 250f, DownsY + 250f, 270f); // Spirit Tower
      CreateUnit(p, FourCC("uzg1"), DownsX - 250f, DownsY + 250f, 270f); // Spirit Tower
      for (var k = 0; k < 3; k++) CreateUnit(p, FourCC("uaco"), DownsX - 100f + 100f * k, DownsY - 480f, 270f);
      for (var k = 0; k < 4; k++) CreateUnit(p, FourCC("ugho"), DownsX - 150f + 100f * k, DownsY + 120f, 270f);

      // Prevent Scourge units (Amnennar and Razorfen defenders) from attacking their own event plague boars
      _noFireTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_noFireTrig, p, EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, null);
      TriggerAddAction(_noFireTrig, () =>
      {
        var tgt = GetOrderTargetUnit();
        if (tgt != null && GetUnitTypeId(tgt) == Objects088.PlagueBoar)
        {
          IssueImmediateOrder(GetTriggerUnit(), "stop");
        }
      });

      // §7.4 Grant Amnennar's Temple of the Moon ascension quest to the Scourge
      p.GetPlayerData().Faction?.AddQuest(new QuestAmnennarAscension(lich));
      AiApi.RegisterHeroFamily(Objects088.Amnennar, QuestAmnennarAscension.AmnennarLichId);

      if (LateBoars)
      {
        _marchPending = true;
        for (var i = 0; i < 24; i++)
        {
          if (!Alignment.IsEvil(Player(i)))
          {
            DisplayTimedTextToPlayer(Player(i), 0, 0, 25, "|cffffcc00The League burned the sick matriarchs.|r The boars march in "
              + "90 seconds: to Orgrimmar, Thunder Bluff, Nordrassil, Auberdine, Feathermoon and Theramore.");
          }
        }

        var late = CreateTimer();
        TimerStart(late, LateSeconds, false, () =>
        {
          DestroyTimer(late);
          _marchPending = false;
          AiApi.Safe("plague late boars", SpawnBands);
        });
      }
      else
      {
        SpawnBands();
      }

      AfterBands(p);
    }

    private static void SpawnBands()
    {
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      for (var b = 0; b < Bands - SparedBands; b++)
      {
        // Spawn each band outside Amnennar's immediate acquisition range, in the direction of its first waypoint.
        var dx = MidX[b] - DownsX;
        var dy = MidY[b] - DownsY;
        var len = SquareRoot(dx * dx + dy * dy);
        var sx = len > 1f ? DownsX + dx / len * 950f : DownsX;
        var sy = len > 1f ? DownsY + dy / len * 950f : DownsY;

        for (var i = 0; i < PerBand; i++)
        {
          var ox = sx + (i - 2) * 56f;
          var oy = sy + ((i % 2) * 56f - 28f);
          var boar = CreateUnit(hostile, Objects088.PlagueBoar, ox, oy, 270f);
          RemoveGuardPosition(boar); // prevent WC3 neutral creep leash from pulling boars back to spawn
          var st = new BoarState
          {
            Unit = boar,
            Band = b,
            DestX = TargetX[b] + GetRandomReal(-200f, 200f),
            DestY = TargetY[b] + GetRandomReal(-200f, 200f),
            LastX = ox,
            LastY = oy,
            RoamLeft = RoamSeconds,
            LifeLeft = MaxBoarLife
          };
          IssuePointOrder(boar, "move", MidX[b] + GetRandomReal(-150f, 150f), MidY[b] + GetRandomReal(-150f, 150f));
          _boars.Add(st);
        }
      }
    }

    private static void AfterBands(player p)
    {
      _plagueCaster = DummyCasterManager.GetAbilitySpecificDummyCaster(Objects088.ZombiePlague, ORDER_FAERIE_FIRE);
      _spreadTask = AiApi.Every("plague spread", 1.5f, Spread);
      _marchTask = AiApi.Every("plague march", 2f, March);
      _eatTask = AiApi.Every("plague eats", 1f, Eat);
      _deathTrig = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(_deathTrig, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(_deathTrig, () =>
      {
        var u = GetTriggerUnit();
        if (!_infected.Remove(u) || IsUnitType(u, UNIT_TYPE_HERO) || GetUnitTypeId(u) == Zombie)
        {
          return;
        }

        // Prune dead zombies and cap active plague zombies to avoid late-game unit bloat
        for (var i = _zombies.Count - 1; i >= 0; i--)
        {
          if (GetUnitTypeId(_zombies[i]) == 0 || GetUnitState(_zombies[i], UNIT_STATE_LIFE) <= 0.405f)
          {
            _zombies.RemoveAt(i);
          }
        }

        if (_zombies.Count >= MaxZombies)
        {
          return;
        }

        var z = CreateUnit(_scourge, Zombie, GetUnitX(u), GetUnitY(u), GetUnitFacing(u));
        UnitApplyTimedLife(z, TimedLifeBuff, 120f);
        _zombies.Add(z);
      });
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 25, "|cff00ff00The plague goes south!|r Amnennar the Coldbringer "
          + "rises in Razorfen Downs, and plague boars swarm out towards the strongholds of Kalimdor. Kill the boars -- "
          + "and dispel what they leave behind.");
      }

      PingMinimap(DownsX, DownsY, 6f);
      AiApi.LogPin("The plague goes south (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void CheckDone()
    {
      if (_boars.Count > 0 || _marchPending)
      {
        return;
      }

      if (_noFireTrig != null)
      {
        DestroyTrigger(_noFireTrig);
        _noFireTrig = null;
      }

      _spreadTask?.Stop();
      _marchTask?.Stop();

      if (_infected.Count > 0)
      {
        return;
      }

      _eatTask?.Stop();
      if (_deathTrig != null)
      {
        DestroyTrigger(_deathTrig);
        _deathTrig = null;
      }
    }

    private static void March()
    {
      for (var i = _boars.Count - 1; i >= 0; i--)
      {
        var st = _boars[i];
        var boar = st.Unit;
        if (GetUnitTypeId(boar) == 0 || GetUnitState(boar, UNIT_STATE_LIFE) <= 0.405f)
        {
          _boars.RemoveAt(i);
          continue;
        }

        st.LifeLeft -= 2f;
        if (st.LifeLeft <= 0f)
        {
          RemoveUnit(boar);
          _boars.RemoveAt(i);
          continue;
        }

        var bx = GetUnitX(boar);
        var by = GetUnitY(boar);

        if (st.Arrived)
        {
          st.RoamLeft -= 2f;
          if (st.RoamLeft <= 0f)
          {
            RemoveUnit(boar);
            _boars.RemoveAt(i);
            continue;
          }

          if (GetUnitCurrentOrder(boar) == 0)
          {
            IssuePointOrder(boar, "move", st.DestX + GetRandomReal(-500f, 500f), st.DestY + GetRandomReal(-500f, 500f));
          }
          continue;
        }

        var goalX = st.PassedMid ? st.DestX : MidX[st.Band];
        var goalY = st.PassedMid ? st.DestY : MidY[st.Band];
        var dx = goalX - bx;
        var dy = goalY - by;
        var distSq = dx * dx + dy * dy;

        if (!st.PassedMid && distSq < 600f * 600f)
        {
          st.PassedMid = true;
          st.StuckTicks = 0;
          IssuePointOrder(boar, "move", st.DestX, st.DestY);
          continue;
        }

        if (st.PassedMid && distSq < 450f * 450f)
        {
          st.Arrived = true;
          IssuePointOrder(boar, "move", st.DestX + GetRandomReal(-500f, 500f), st.DestY + GetRandomReal(-500f, 500f));
          continue;
        }

        var movedSq = (bx - st.LastX) * (bx - st.LastX) + (by - st.LastY) * (by - st.LastY);
        st.LastX = bx;
        st.LastY = by;
        if (movedSq < 64f * 64f)
        {
          st.StuckTicks++;
        }
        else
        {
          st.StuckTicks = 0;
        }

        // Re-issue move order if idle or stalled (no teleporting through defenses).
        if (GetUnitCurrentOrder(boar) == 0 || st.StuckTicks >= 2)
        {
          var jitter = st.StuckTicks >= 2 ? 250f : 0f;
          IssuePointOrder(boar, "move", goalX + GetRandomReal(-jitter, jitter), goalY + GetRandomReal(-jitter, jitter));
          if (st.StuckTicks >= 6 && !st.PassedMid)
          {
            st.PassedMid = true;
            st.StuckTicks = 0;
          }
        }
      }

      CheckDone();
    }

    private static void Spread()
    {
      if (_boars.Count == 0)
      {
        CheckDone();
        return;
      }

      for (var i = _boars.Count - 1; i >= 0; i--)
      {
        var boar = _boars[i].Unit;
        if (GetUnitTypeId(boar) == 0 || GetUnitState(boar, UNIT_STATE_LIFE) <= 0.405f)
        {
          _boars.RemoveAt(i);
          continue;
        }

        var g = CreateGroup();
        GroupEnumUnitsInRange(g, GetUnitX(boar), GetUnitY(boar), Range, null);
        var cast = 0;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (cast >= PerCast) break;
          if (!Victim(u))
          {
            continue;
          }

          // Count every CastUnit attempt so immune/resistant units cannot trigger unbounded dummy-cast storms.
          cast++;
          _plagueCaster.CastUnit(boar, 1, u, DummyCastOriginType.Target);
          if (GetUnitAbilityLevel(u, Objects088.ZombiePlagueBuff) > 0)
          {
            _infected.Add(u);
            DestroyEffect(AddSpecialEffectTarget(FxInfect, u, "origin"));
          }
        }

        DestroyGroup(g);
      }

      CheckDone();
    }

    private static bool Victim(unit u)
    {
      var owner = GetOwningPlayer(u);
      return GetPlayerId(owner) < 24
             && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
             && !IsUnitHidden(u)
             && !IsUnitLoaded(u)
             && !BlzIsUnitInvulnerable(u)
             && GetUnitMoveSpeed(u) > 1f
             && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
             && !IsUnitType(u, UNIT_TYPE_MECHANICAL)
             && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE)
             && !IsUnitType(u, UNIT_TYPE_ETHEREAL)
             && GetUnitAbilityLevel(u, InvulnerableAbil) == 0
             && GetUnitAbilityLevel(u, LocustAbil) == 0
             && GetUnitTypeId(u) != Zombie
             && GetUnitAbilityLevel(u, Objects088.ZombiePlagueBuff) == 0
             && !_infected.Contains(u)
             && owner != _scourge && !IsPlayerAlly(owner, _scourge);
    }

    // 2 life a second; dispelling removes the buff and immediately clears infection status
    private static void Eat()
    {
      if (_infected.Count == 0)
      {
        CheckDone();
        return;
      }

      _goneScratch.Clear();
      foreach (var u in _infected)
      {
        if (GetUnitTypeId(u) == 0)
        {
          _goneScratch.Add(u);
          continue;
        }

        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        if (GetUnitAbilityLevel(u, Objects088.ZombiePlagueBuff) == 0)
        {
          _goneScratch.Add(u);
          continue;
        }

        var life = GetUnitState(u, UNIT_STATE_LIFE);
        if (life > 3f)
        {
          SetUnitState(u, UNIT_STATE_LIFE, life - 2f);
        }
      }

      for (var i = 0; i < _goneScratch.Count; i++)
      {
        _infected.Remove(_goneScratch[i]);
      }

      CheckDone();
    }
  }
}
