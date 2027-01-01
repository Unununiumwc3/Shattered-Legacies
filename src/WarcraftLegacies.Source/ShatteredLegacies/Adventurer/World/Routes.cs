using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: Brann's paid travel routes: 3 s to board -> hero hidden (AdventurerUtil.Hide) -> a vehicle carries the camera along
  // the way -> Show at the destination -> 3 s attack lock. The docks and their buttons: TravelMasters.cs.
  // 0.89.2: a ship on water (way points from tools/.../content/sea_routes.py), a gryphon or a zeppelin with the cloud below it.
  internal static class Routes
  {
    internal sealed class RouteDef
    {
      internal string Id;
      internal string NameA;
      internal string NameB;
      internal float Ax;
      internal float Ay;
      internal float Bx;
      internal float By;
      internal int CpA;
      internal int CpB;
      internal int FavorCost;
      internal float DurationSec;
      internal bool OnlyWhileSpanSealed;
      internal bool GryphonOrLedge;
      internal string LineKey;
      internal string Vehicle = Gryphon;
      internal float[] Way = new float[0]; // x, y, x, y ... between A and B
    }

    internal const string Ship = "units\\creeps\\HumanTransportShip\\HumanTransportShip.mdl";
    internal const string Gryphon = "war3mapImported\\BrannGryphon.mdl";
    internal const string Zeppelin = "units\\creeps\\GoblinZeppelin\\GoblinZeppelin.mdl";
    internal const string Portal = "Abilities\\Spells\\Human\\MassTeleport\\MassTeleportCaster.mdl";
    private const float WaterLevel = 38f; // height of the sea (Environment.json, WaterHeight 1)
    private const string Cloud = "Abilities\\Spells\\Human\\CloudOfFog\\CloudOfFog.mdl";

    private static List<RouteDef> _defs = new();
    private static bool _channelling;
    private static effect _cloudFx;
    private static effect _vehicleFx;
    private static fogmodifier _visionFog;
    private static timer _flight;
    private static List<float> _px = new(); // the way of this journey
    private static List<float> _py = new();
    private static float _length;
    internal static bool CrossedOnce;
    internal static int TravelSecondsLeft;
    internal static string TravelDestName = "";

    internal static bool Busy => _channelling || AdventurerState.InTransit;

    internal static void InitTable()
    {
      if (_defs.Count > 0)
      {
        return;
      }

      _defs.Add(new RouteDef
      {
        Id = "R1", NameA = "Menethil Harbour", NameB = "Theramore",
        Ax = 11908f, Ay = -2972f, Bx = -7046f, By = -9846f,
        CpA = UNIT_N06W_MENETHIL_HARBOUR, CpB = DungeonObjects.TheramoreIsle,
        FavorCost = 2, DurationSec = 35f, LineKey = "dock.r1",
        Vehicle = Ship,
        Way = new[]
        {
          12416f, -1664f, 11136f, -2688f, 8832f, -2944f, 8320f, -3456f, 7040f, -3456f, 6784f, -3712f, 3968f, -3712f,
          3200f, -3200f, 2176f, -3200f, 640f, -3712f, -384f, -4736f, -1920f, -4736f, -4736f, -7552f, -5504f, -8576f,
          -5760f, -9856f, -6528f, -10624f, -7296f, -10368f
        }
      });
      _defs.Add(new RouteDef
      {
        Id = "R2", NameA = "Booty Bay", NameB = "Ratchet",
        Ax = 10432f, Ay = -22272f, Bx = -10880f, By = -4032f,
        CpA = UNIT_N00L_BOOTY_BAY, CpB = UNIT_N0A6_RATCHET,
        FavorCost = 2, DurationSec = 35f, LineKey = "dock.r2",
        Vehicle = Ship,
        Way = new[]
        {
          8576f, -21888f, 6528f, -19840f, 5504f, -17792f, 1408f, -13952f, 1152f, -12416f, -1152f, -10112f, -2944f,
          -9856f, -4480f, -8320f, -6016f, -8320f, -9600f, -5248f, -9600f, -4736f, -10112f, -3968f
        }
      });
      _defs.Add(new RouteDef
      {
        Id = "R5", NameA = "Ratchet", NameB = "Gadgetzan",
        Ax = -10880f, Ay = -4032f, Bx = -7904f, By = -13952f,
        CpA = UNIT_N0A6_RATCHET, CpB = UNIT_N05C_GADGETZAN,
        FavorCost = 1, DurationSec = 20f, LineKey = "dock.r5"
      });
      _defs.Add(new RouteDef
      {
        Id = "R6", NameA = "Ironforge", NameB = "Aerie Peak",
        Ax = 11232f, Ay = -4736f, Bx = 14272f, By = 3872f,
        CpA = UNIT_N015_IRONFORGE, CpB = UNIT_N01A_HINTERLANDS,
        FavorCost = 1, DurationSec = 20f, GryphonOrLedge = true, LineKey = "dock.r6", Vehicle = Gryphon
      });
      _defs.Add(new RouteDef
      {
        Id = "R7", NameA = "Thandol South", NameB = "Thandol North",
        Ax = 15744f, Ay = -800f, Bx = 15744f, By = 1216f,
        CpA = UNIT_N017_DUN_MODR, CpB = UNIT_N01A_HINTERLANDS,
        FavorCost = 1, DurationSec = 12f, OnlyWhileSpanSealed = true, GryphonOrLedge = true, LineKey = "dock.r7", Vehicle = Gryphon
      });
      // Stop 3 remaining routes
      _defs.Add(new RouteDef
      {
        Id = "R3", NameA = "Menethil Harbour", NameB = "Howling Fjord",
        Ax = 11908f, Ay = -2972f, Bx = 6528f, By = 14848f,
        CpA = UNIT_N06W_MENETHIL_HARBOUR, CpB = UNIT_N02J_HOWLING_FJORDS,
        FavorCost = 2, DurationSec = 30f, LineKey = "dock.r3",
        Vehicle = Ship,
        Way = new[]
        {
          12416f, -1664f, 11136f, -2688f, 8832f, -2944f, 8320f, -3456f, 4224f, -3712f, 2944f, -2176f, 2944f, -1664f,
          1920f, -640f, 2176f, 128f, 2176f, 2944f, 4224f, 5248f, 4224f, 7808f, 3712f, 9088f, 3712f, 10368f, 5248f,
          11904f, 5248f, 12416f, 5760f, 13184f, 5760f, 14720f
        }
      });
      _defs.Add(new RouteDef
      {
        Id = "R4", NameA = "Stormwind Harbour", NameB = "Borean Tundra",
        Ax = 7818f, Ay = -9846f, Bx = -8608f, By = 15456f,
        CpA = UNIT_N010_STORMWIND_CITY, CpB = UNIT_N00G_BOREAN_TUNDRA,
        FavorCost = 2, DurationSec = 40f, LineKey = "dock.r4",
        Vehicle = Ship,
        Way = new[]
        {
          6528f, -9344f, 6528f, -8064f, 5760f, -6272f, 5760f, -5248f, 2432f, -1920f, 2432f, -1408f, 384f, 640f,
          -1152f, 640f, -3712f, 3712f, -3968f, 5504f, -6016f, 9600f, -6016f, 10112f, -6528f, 11136f, -8320f, 13184f,
          -8832f, 14720f, -8832f, 15488f
        }
      });
      _defs.Add(new RouteDef
      {
        Id = "R8", NameA = "Gadgetzan", NameB = "Uldum",
        Ax = -7904f, Ay = -13952f, Bx = -14784f, By = -18496f,
        CpA = UNIT_N05C_GADGETZAN, CpB = UNIT_N05C_GADGETZAN,
        FavorCost = 3, DurationSec = 25f, LineKey = "dock.r8"
      });
      _defs.Add(new RouteDef
      {
        Id = "R10", NameA = "Menethil Harbour", NameB = "Boralus",
        Ax = 11908f, Ay = -2972f, Bx = 4676f, By = -7096f,
        CpA = UNIT_N06W_MENETHIL_HARBOUR, CpB = UNIT_N01W_BORALUS,
        FavorCost = 2, DurationSec = 25f, LineKey = "dock.r10",
        Vehicle = Ship,
        Way = new[]
        {
          12416f, -1664f, 11136f, -2688f, 8832f, -2944f, 8320f, -3456f, 7040f, -3456f, 6528f, -3712f, 5760f, -4480f,
          6016f, -7296f, 5248f, -7296f
        }
      });
      _defs.Add(new RouteDef
      {
        Id = "R11", NameA = "Dalaran", NameB = "Area 52",
        Ax = 8960f, Ay = 5312f, Bx = 1152f, By = -22208f,
        CpA = UNIT_N01B_DALARAN, CpB = UNIT_N07Q_AREA_52,
        FavorCost = 3, DurationSec = 10f, LineKey = "dock.r11", Vehicle = Portal
      });
    }

    internal static int RouteCount
    {
      get
      {
        InitTable();
        return _defs.Count;
      }
    }

    internal static bool SkipCamera;

    internal static void SkipCameraFollow()
    {
      SkipCamera = true;
    }

    internal static RouteDef GetRoute(int idx)
    {
      InitTable();
      return idx >= 0 && idx < _defs.Count ? _defs[idx] : null;
    }

    internal static void ClearAll()
    {
      EndFlight();
      _channelling = false;
      Brann.BrannAnim.StopAll();
      Brann.SaddleUp.Stop();
      Brann.FeignDeath.StopAll();
      Waystations.ClearAll();
      if (AdventurerState.InTransit)
      {
        AdventurerUtil.Show(AdventurerState.Hero); // the player left in mid-air: the hero must not stay hidden for ever
      }

      AdventurerState.InTransit = false;
    }

    internal static int EffectiveCost(RouteDef r)
    {
      if (r == null)
      {
        return 0;
      }

      // Dwarven relic collection bonus (B 12.6): gryphon & ledge routes are free
      if (r.GryphonOrLedge && Relics.IsComplete(0))
      {
        return 0;
      }

      // J4: the first crossing is free (B 13.6)
      if ((r.Id == "R1" || r.Id == "R2") && JournalStop2.J4Started && !JournalStop2.J4Completed && !CrossedOnce)
      {
        return 0;
      }

      // R6 free while Ironforge holds both sides (B 11)
      if (r.Id == "R6")
      {
        var cpA = AiApi.SafeCp(r.CpA);
        var cpB = AiApi.SafeCp(r.CpB);
        if (cpA?.Unit != null && cpB?.Unit != null
            && Diplomacy.IsIronforgeAlive(GetOwningPlayer(cpA.Unit))
            && Diplomacy.IsIronforgeAlive(GetOwningPlayer(cpB.Unit)))
        {
          return 0;
        }
      }

      // Open Doors sweetener (B 4.6): routes touching client land are free for 8 turns
      var dockA = AiApi.SafeCp(r.CpA);
      var dockB = AiApi.SafeCp(r.CpB);
      if ((dockA?.Unit != null && ContractEngine.HasOpenDoorsOn(GetPlayerId(GetOwningPlayer(dockA.Unit))))
          || (dockB?.Unit != null && ContractEngine.HasOpenDoorsOn(GetPlayerId(GetOwningPlayer(dockB.Unit)))))
      {
        return 0;
      }

      return r.FavorCost;
    }

    internal static bool IsDockOpen(int cpId)
    {
      var cp = AiApi.SafeCp(cpId);
      if (cp == null || cp.Unit == null)
      {
        return true;
      }

      var holder = GetOwningPlayer(cp.Unit);
      var pid = GetPlayerId(holder);
      if (pid < 24 && (Diplomacy.Hunts(holder) || AdventurerState.HostileTo[pid]))
      {
        return false;
      }

      return true;
    }

    // 0.89.5: Ad-hoc Gryphon Fast Travel between visited open League Workshops (15g paid by caller).
    internal static bool StartFlight(float sx, float sy, float tx, float ty, string destName)
    {
      var dist = SquareRoot(AdventurerUtil.DistSq(sx, sy, tx, ty));
      var dur = dist / 900f;
      if (dur < 6f) dur = 6f;
      if (dur > 24f) dur = 24f;
      var adhoc = new RouteDef
      {
        Id = "FT",
        NameA = "Workshop",
        NameB = destName,
        Ax = sx,
        Ay = sy,
        Bx = tx,
        By = ty,
        CpA = 0,
        CpB = 0,
        FavorCost = 0,
        DurationSec = dur,
        GryphonOrLedge = true,
        LineKey = "dock.r6",
        Vehicle = Gryphon
      };
      return StartTravel(adhoc, true, false);
    }

    internal static bool StartTravel(RouteDef r, bool fromA, bool freeTest)
    {
      var hero = AdventurerState.Hero;
      if (r == null || !AdventurerUtil.IsAlive(hero) || AdventurerState.InTransit || _channelling)
      {
        return false;
      }

      var cost = freeTest ? 0 : EffectiveCost(r);
      if (cost > 0 && r.Vehicle == Ship && Contracts.BirdHuntContract.FreeSeaFerryPasses > 0)
      {
        Contracts.BirdHuntContract.FreeSeaFerryPasses--;
        cost = 0;
        Tell.NoteBrann("Used a Free Sea Ferry Pass (" + I2S(Contracts.BirdHuntContract.FreeSeaFerryPasses) + " left).");
      }

      if (cost > 0 && !Favor.Pay(cost, r.Id + " travel"))
      {
        return false;
      }

      if (r.Id == "R1" || r.Id == "R2")
      {
        CrossedOnce = CrossedOnce || JournalStop2.J4Started;
      }

      _channelling = true;
      var sx = fromA ? r.Ax : r.Bx;
      var sy = fromA ? r.Ay : r.By;
      var tx = fromA ? r.Bx : r.Ax;
      var ty = fromA ? r.By : r.Ay;
      var destName = fromA ? r.NameB : r.NameA;
      var destCp = fromA ? r.CpB : r.CpA;

      if (!freeTest)
      {
        Tell.PlayKey(AdventurerState.Owner, r.LineKey);
      }

      var channelSec = freeTest ? 0.5f : 3f;
      var travelSec = freeTest ? 2f : r.DurationSec * Brann.BrannTalents.TravelSpeedFactor();
      Brann.SaddleUp.Dismount();
      IssueImmediateOrder(hero, "stop");
      Brann.BrannAnim.StartChannel(hero, "route");

      AdventurerUtil.After(channelSec, "brann route embark", () =>
      {
        Brann.BrannAnim.StopChannel("route");
        if (!_channelling)
        {
          return; // the player left
        }

        _channelling = false;
        if (!AdventurerUtil.IsAlive(hero) || AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), sx, sy) > 700f * 700f)
        {
          Favor.Add(cost, "refund: he did not board");
          return;
        }

        AdventurerState.InTransit = true;
        TravelDestName = destName;
        TravelSecondsLeft = R2I(travelSec);
        SkipCamera = false;
        AdventurerUtil.Hide(hero);
        BuildWay(r, fromA);
        BeginFlight(r, travelSec, () => Arrive(hero, tx, ty, destName, destCp));
      });

      return true;
    }

    private static void BuildWay(RouteDef r, bool fromA)
    {
      _px.Clear();
      _py.Clear();
      _px.Add(r.Ax);
      _py.Add(r.Ay);
      for (var i = 0; i + 1 < r.Way.Length; i += 2)
      {
        _px.Add(r.Way[i]);
        _py.Add(r.Way[i + 1]);
      }

      _px.Add(r.Bx);
      _py.Add(r.By);
      if (!fromA)
      {
        _px.Reverse();
        _py.Reverse();
      }

      _length = 0f;
      for (var i = 1; i < _px.Count; i++)
      {
        _length += SquareRoot(AdventurerUtil.DistSq(_px[i - 1], _py[i - 1], _px[i], _py[i]));
      }
    }

    // A timer of its own (0.03 s) for the time of one journey: a picture that jumps every half second is no flight. It only
    // moves effects and the camera of one player.
    private static void BeginFlight(RouteDef r, float seconds, System.Action arrived)
    {
      EndFlight();
      var flying = r.Vehicle != Ship && r.Vehicle != Portal;
      var x = _px[0];
      var y = _py[0];
      _vehicleFx = AddSpecialEffect(r.Vehicle, x, y);
      BlzSetSpecialEffectScale(_vehicleFx, flying ? 1.3f : 1f);
      _cloudFx = flying ? AddSpecialEffect(Cloud, x, y) : null;
      var ground = Location(x, y);
      var elapsed = 0f;
      var pan = 0f;
      var visTick = 0f;
      UpdateTravelVision(x, y);
      _flight = CreateTimer();
      TimerStart(_flight, 0.03f, true, () => AiApi.Safe("brann journey", () =>
      {
        elapsed += 0.03f;
        var rem = R2I(seconds - elapsed + 0.99f);
        TravelSecondsLeft = rem > 0 ? rem : 0;
        if (elapsed >= seconds)
        {
          RemoveLocation(ground);
          EndFlight();
          arrived();
          return;
        }

        if (r.Vehicle != Portal)
        {
          PointAt(_length * elapsed / seconds, out x, out y, out var angle);
          MoveLocation(ground, x, y);
          // the height of the ground differs a little between computers: only the picture depends on it
          var z = GetLocationZ(ground); // of the sea bed, where there is water
          z = (z < WaterLevel ? WaterLevel : z) + (flying ? 320f : 0f);
          BlzSetSpecialEffectPosition(_vehicleFx, x, y, z);
          BlzSetSpecialEffectYaw(_vehicleFx, angle);
          if (_cloudFx != null)
          {
            BlzSetSpecialEffectPosition(_cloudFx, x, y, z - 120f);
          }

          visTick -= 0.03f;
          if (visTick <= 0f)
          {
            visTick = 0.30f;
            UpdateTravelVision(x, y);
          }
        }

        // Section 9: camera follows for at most the first 2 s (free afterwards; Esc skips picture early, never the timer)
        pan -= 0.03f;
        if (!SkipCamera && elapsed <= 2.0f && pan <= 0f)
        {
          pan = 0.25f;
          if (GetLocalPlayer() == AdventurerState.Owner)
          {
            PanCameraToTimed(x, y, 0.4f);
          }
        }
      }));
    }

    private static void EndFlight()
    {
      TravelSecondsLeft = 0;
      if (_flight != null)
      {
        PauseTimer(_flight);
        DestroyTimer(_flight);
        _flight = null;
      }

      if (_vehicleFx != null)
      {
        DestroyEffect(_vehicleFx);
        _vehicleFx = null;
      }

      if (_cloudFx != null)
      {
        DestroyEffect(_cloudFx);
        _cloudFx = null;
      }

      if (_visionFog != null)
      {
        FogModifierStop(_visionFog);
        DestroyFogModifier(_visionFog);
        _visionFog = null;
      }
    }

    private static void UpdateTravelVision(float x, float y)
    {
      if (AdventurerState.Owner == null)
      {
        return;
      }

      if (_visionFog != null)
      {
        FogModifierStop(_visionFog);
        DestroyFogModifier(_visionFog);
      }

      _visionFog = CreateFogModifierRadius(AdventurerState.Owner, FOG_OF_WAR_VISIBLE, x, y, 900f, true, false);
      FogModifierStart(_visionFog);
    }

    // the point `dist` along the way and the direction there
    private static void PointAt(float dist, out float x, out float y, out float angle)
    {
      var last = _px.Count - 1;
      for (var i = 1; i <= last; i++)
      {
        var dx = _px[i] - _px[i - 1];
        var dy = _py[i] - _py[i - 1];
        var leg = SquareRoot(dx * dx + dy * dy);
        if (dist <= leg || i == last)
        {
          var t = leg <= 1f ? 1f : dist / leg;
          t = t > 1f ? 1f : t;
          x = _px[i - 1] + dx * t;
          y = _py[i - 1] + dy * t;
          angle = Atan2(dy, dx);
          return;
        }

        dist -= leg;
      }

      x = _px[last];
      y = _py[last];
      angle = 0f;
    }

    private static void Arrive(unit hero, float tx, float ty, string destName, int destCp)
    {
      AdventurerState.InTransit = false;
      SetUnitPosition(hero, tx, ty);
      AdventurerUtil.Show(hero);
      AdventurerState.LastPosX = tx;
      AdventurerState.LastPosY = ty;
      AdventurerState.HasLastPos = true;

      // 3 s attack lock on landing (B 11)
      BlzSetUnitWeaponBooleanField(hero, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
      AdventurerUtil.After(3f, "brann route unlock", () =>
      {
        if (hero != null && GetUnitTypeId(hero) != 0)
        {
          BlzSetUnitWeaponBooleanField(hero, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
        }
      });

      // Notify holder of arrival CP (B 11)
      var cp = AiApi.SafeCp(destCp);
      if (cp?.Unit != null)
      {
        var holder = GetOwningPlayer(cp.Unit);
        if (GetPlayerId(holder) < 24 && holder != AdventurerState.Owner)
        {
          Tell.Note(holder, "Brann Bronzebeard has landed in " + destName + ".");
        }
      }

      JournalJ1.NoteMounted();
    }
  }
}
