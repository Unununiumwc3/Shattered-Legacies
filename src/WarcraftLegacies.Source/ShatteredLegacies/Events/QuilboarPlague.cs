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
    private static readonly int Zombie = FourCC("nzom");
    private static readonly int InvulnerableAbil = FourCC("Avul");
    private const string FxInfect = "Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudCaster.mdl";

    // Destinations: Orgrimmar, Thunder Bluff, Nordrassil, Auberdine, Feathermoon, Theramore
    private static readonly float[] TargetX = { -7424f, -15552f, -10496f, -16640f, -20288f, -7488f };
    private static readonly float[] TargetY = { -448f, -4096f, 10944f, 10048f, -8768f, -8768f };
    // Intermediate walkable waypoints (Barrens hub for northern routes, Mulgore for TB, Desolace/Feralas for Feathermoon, Dustwallow for Theramore)
    private static readonly float[] MidX = { -11500f, -13800f, -12200f, -13500f, -16500f, -10200f };
    private static readonly float[] MidY = { -4200f, -6200f, 1800f, 2500f, -8600f, -8500f };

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
    }

    private static readonly List<BoarState> _boars = new();
    private static readonly HashSet<unit> _infected = new();
    private static player _scourge;
    private static bool _started;

    // Permanent first-fall tracking for the three required northern landmarks
    private static bool _dalaranSeen;
    private static bool _dalaranFell;
    private static bool _tyrsHandSeen;
    private static bool _tyrsHandFell;
    private static bool _silvermoonSeen;
    private static bool _silvermoonFell;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 5f, true, () => AiApi.Safe("plague goes south", Watch));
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
      var noFire = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(noFire, p, EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, null);
      TriggerAddAction(noFire, () =>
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

      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      for (var b = 0; b < Bands; b++)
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
            RoamLeft = RoamSeconds
          };
          IssuePointOrder(boar, "move", MidX[b] + GetRandomReal(-150f, 150f), MidY[b] + GetRandomReal(-150f, 150f));
          _boars.Add(st);
        }
      }

      var spread = CreateTimer();
      TimerStart(spread, 1.5f, true, () => AiApi.Safe("plague spread", Spread));
      var march = CreateTimer();
      TimerStart(march, 2f, true, () => AiApi.Safe("plague march", March));
      var eat = CreateTimer();
      TimerStart(eat, 1f, true, () => AiApi.Safe("plague eats", Eat));
      var death = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(death, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(death, () =>
      {
        var u = GetTriggerUnit();
        if (!_infected.Remove(u) || IsUnitType(u, UNIT_TYPE_HERO) || GetUnitTypeId(u) == Zombie)
        {
          return;
        }

        CreateUnit(_scourge, Zombie, GetUnitX(u), GetUnitY(u), GetUnitFacing(u));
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
    }

    private static void Spread()
    {
      var caster = DummyCasterManager.GetGlobalDummyCaster();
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

          // Cast from Target origin so dummy u00X (umvs=1) never fails turn-rate before RemoveAbility.
          caster.CastUnit(boar, Objects088.ZombiePlague, ORDER_FAERIE_FIRE, 1, u, DummyCastOriginType.Target);
          if (GetUnitAbilityLevel(u, Objects088.ZombiePlagueBuff) > 0)
          {
            _infected.Add(u);
            DestroyEffect(AddSpecialEffectTarget(FxInfect, u, "origin"));
            cast++;
          }
        }

        DestroyGroup(g);
      }
    }

    private static bool Victim(unit u)
    {
      var owner = GetOwningPlayer(u);
      return GetPlayerId(owner) < 24
             && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
             && !IsUnitHidden(u)
             && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
             && !IsUnitType(u, UNIT_TYPE_MECHANICAL)
             && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE)
             && !IsUnitType(u, UNIT_TYPE_ETHEREAL)
             && GetUnitAbilityLevel(u, InvulnerableAbil) == 0
             && GetUnitTypeId(u) != Zombie
             && GetUnitAbilityLevel(u, Objects088.ZombiePlagueBuff) == 0
             && !_infected.Contains(u)
             && owner != _scourge && !IsPlayerAlly(owner, _scourge);
    }

    // 2 life a second; dispelling removes the buff and immediately clears infection status
    private static void Eat()
    {
      var gone = new List<unit>();
      foreach (var u in _infected)
      {
        if (GetUnitTypeId(u) == 0)
        {
          gone.Add(u);
          continue;
        }

        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        if (GetUnitAbilityLevel(u, Objects088.ZombiePlagueBuff) == 0)
        {
          gone.Add(u);
          continue;
        }

        var life = GetUnitState(u, UNIT_STATE_LIFE);
        if (life > 3f)
        {
          SetUnitState(u, UNIT_STATE_LIFE, life - 2f);
        }
      }

      for (var i = 0; i < gone.Count; i++)
      {
        _infected.Remove(gone[i]);
      }
    }
  }
}
