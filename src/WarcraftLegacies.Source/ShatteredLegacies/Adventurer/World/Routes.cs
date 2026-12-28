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
  // 0.89.0: Brann's paid travel routes.
  // 3 s channel -> hero hidden (AdventurerUtil.Hide) -> moving visual along line -> Show at destination -> 3 s attack lock.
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
      internal unit MasterA;
      internal unit MasterB;
    }

    private static List<RouteDef> _defs = new();
    private static trigger _selectTrig;
    private static bool _channelling;
    private static effect _transitFx;
    private static dialog _dialog;
    private static trigger _dlgTrig;
    private static button _btnTravel;
    private static button _btnCancel;
    private static RouteDef _pendingRoute;
    private static bool _pendingFromA;
    private static AiRepeat _transitTask;
    internal static bool CrossedOnce;

    internal static void Setup()
    {
      if (!AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      InitTable();

      for (var i = 0; i < _defs.Count; i++)
      {
        var r = _defs[i];
        r.MasterA = SpawnMaster(r.Id + ": " + r.NameA + " -> " + r.NameB, r.Ax, r.Ay);
        r.MasterB = SpawnMaster(r.Id + ": " + r.NameB + " -> " + r.NameA, r.Bx, r.By);
      }

      _selectTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_selectTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SELECTED, null);
      TriggerAddAction(_selectTrig, () => AiApi.Safe("brann dock select", OnSelected));
    }

    internal static void InitTable()
    {
      if (_defs.Count > 0)
      {
        return;
      }

      _defs.Add(new RouteDef
      {
        Id = "R1", NameA = "Menethil Harbour", NameB = "Theramore",
        Ax = 12992f, Ay = -2048f, Bx = -7232f, By = -9856f,
        CpA = UNIT_N06W_MENETHIL_HARBOUR, CpB = DungeonObjects.TheramoreIsle,
        FavorCost = 2, DurationSec = 35f, LineKey = "dock.r1"
      });
      _defs.Add(new RouteDef
      {
        Id = "R2", NameA = "Booty Bay", NameB = "Ratchet",
        Ax = 10432f, Ay = -22272f, Bx = -10880f, By = -4032f,
        CpA = UNIT_N00L_BOOTY_BAY, CpB = UNIT_N0A6_RATCHET,
        FavorCost = 2, DurationSec = 35f, LineKey = "dock.r2"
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
        FavorCost = 1, DurationSec = 20f, GryphonOrLedge = true, LineKey = "dock.r6"
      });
      _defs.Add(new RouteDef
      {
        Id = "R7", NameA = "Thandol South", NameB = "Thandol North",
        Ax = 15744f, Ay = -800f, Bx = 15744f, By = 1216f,
        CpA = UNIT_N017_DUN_MODR, CpB = UNIT_N01A_HINTERLANDS,
        FavorCost = 1, DurationSec = 12f, OnlyWhileSpanSealed = true, GryphonOrLedge = true, LineKey = "dock.r7"
      });
      // Stop 3 remaining routes
      _defs.Add(new RouteDef
      {
        Id = "R3", NameA = "Menethil Harbour", NameB = "Howling Fjord",
        Ax = 12992f, Ay = -2048f, Bx = 6528f, By = 14848f,
        CpA = UNIT_N06W_MENETHIL_HARBOUR, CpB = UNIT_N02J_HOWLING_FJORDS,
        FavorCost = 2, DurationSec = 30f, LineKey = "dock.r1"
      });
      _defs.Add(new RouteDef
      {
        Id = "R4", NameA = "Stormwind Harbour", NameB = "Borean Tundra",
        Ax = 7872f, Ay = -10016f, Bx = -8608f, By = 15456f,
        CpA = UNIT_N010_STORMWIND_CITY, CpB = UNIT_N00G_BOREAN_TUNDRA,
        FavorCost = 2, DurationSec = 40f, LineKey = "dock.r1"
      });
      _defs.Add(new RouteDef
      {
        Id = "R8", NameA = "Gadgetzan", NameB = "Uldum",
        Ax = -7904f, Ay = -13952f, Bx = -14784f, By = -18496f,
        CpA = UNIT_N05C_GADGETZAN, CpB = UNIT_N05C_GADGETZAN,
        FavorCost = 3, DurationSec = 25f, LineKey = "dock.r5"
      });
      _defs.Add(new RouteDef
      {
        Id = "R10", NameA = "Menethil Harbour", NameB = "Boralus",
        Ax = 12992f, Ay = -2048f, Bx = 5088f, By = -7584f,
        CpA = UNIT_N06W_MENETHIL_HARBOUR, CpB = UNIT_N01W_BORALUS,
        FavorCost = 2, DurationSec = 25f, LineKey = "dock.r1"
      });
      _defs.Add(new RouteDef
      {
        Id = "R11", NameA = "Dalaran", NameB = "Area 52",
        Ax = 8960f, Ay = 5312f, Bx = 1152f, By = -22208f,
        CpA = UNIT_N01B_DALARAN, CpB = UNIT_N07Q_AREA_52,
        FavorCost = 3, DurationSec = 10f, LineKey = "dock.r6"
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

    internal static RouteDef GetRoute(int idx)
    {
      InitTable();
      return idx >= 0 && idx < _defs.Count ? _defs[idx] : null;
    }

    private static unit SpawnMaster(string label, float x, float y)
    {
      var u = CreateUnit(AdventurerState.Owner, AdventurerConfig.DockMasterUnitId, x, y, 270f);
      BlzSetUnitName(u, label);
      SetUnitInvulnerable(u, true);
      return u;
    }

    internal static void ClearAll()
    {
      CloseDialog();
      _transitTask?.Stop();
      _transitTask = null;
      _channelling = false;
      if (_transitFx != null)
      {
        DestroyEffect(_transitFx);
        _transitFx = null;
      }

      if (AdventurerState.InTransit)
      {
        AdventurerUtil.Show(AdventurerState.Hero); // the player left in mid-air: the hero must not stay hidden for ever
      }

      AdventurerState.InTransit = false;
      for (var i = 0; i < _defs.Count; i++)
      {
        var r = _defs[i];
        if (r.MasterA != null && GetUnitTypeId(r.MasterA) != 0)
        {
          RemoveUnit(r.MasterA);
        }

        if (r.MasterB != null && GetUnitTypeId(r.MasterB) != 0)
        {
          RemoveUnit(r.MasterB);
        }

        r.MasterA = null;
        r.MasterB = null;
      }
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

    private static void OnSelected()
    {
      var u = GetTriggerUnit();
      var hero = AdventurerState.Hero;
      if (u == null || !AdventurerUtil.IsAlive(hero) || AdventurerState.InTransit || _channelling)
      {
        return;
      }

      for (var i = 0; i < _defs.Count; i++)
      {
        var r = _defs[i];
        if (u != r.MasterA && u != r.MasterB)
        {
          continue;
        }

        var fromA = u == r.MasterA;
        var sx = fromA ? r.Ax : r.Bx;
        var sy = fromA ? r.Ay : r.By;
        if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), sx, sy) > 450f * 450f)
        {
          return;
        }

        if (r.OnlyWhileSpanSealed && ThandolBridge.IsOpen)
        {
          Tell.NoteBrann("The Thandol Span is open. No need for the smugglers' ledge.");
          return;
        }

        var cpHere = fromA ? r.CpA : r.CpB;
        var cpThere = fromA ? r.CpB : r.CpA;
        if (!IsDockOpen(cpHere) || !IsDockOpen(cpThere))
        {
          Tell.NoteBrann("This dock is closed while enemy forces hold it.");
          return;
        }

        OpenDialog(r, fromA);
        return;
      }
    }

    private static void OpenDialog(RouteDef r, bool fromA)
    {
      CloseDialog();
      _pendingRoute = r;
      _pendingFromA = fromA;
      var dest = fromA ? r.NameB : r.NameA;
      var cost = EffectiveCost(r);
      _dialog = DialogCreate();
      DialogSetMessage(_dialog, r.Id + ": Travel to " + dest + " (" + I2S(cost) + " Favor, " + I2S(R2I(r.DurationSec)) + " s)");
      _btnTravel = DialogAddButton(_dialog, "Board (" + I2S(cost) + " Favor)", 0);
      _btnCancel = DialogAddButton(_dialog, "Cancel", 27);

      _dlgTrig = CreateTrigger();
      TriggerRegisterDialogEvent(_dlgTrig, _dialog);
      TriggerAddAction(_dlgTrig, () => AiApi.Safe("brann route dialog", () =>
      {
        var clicked = GetClickedButton();
        var route = _pendingRoute;
        var dirA = _pendingFromA;
        CloseDialog();
        if (clicked == _btnTravel && route != null)
        {
          StartTravel(route, dirA, false);
        }
      }));

      DialogDisplay(AdventurerState.Owner, _dialog, true);
    }

    private static void CloseDialog()
    {
      if (_dialog != null)
      {
        if (AdventurerState.Owner != null)
        {
          DialogDisplay(AdventurerState.Owner, _dialog, false);
        }

        DialogClear(_dialog);
        DialogDestroy(_dialog);
        _dialog = null;
      }

      if (_dlgTrig != null)
      {
        DestroyTrigger(_dlgTrig);
        _dlgTrig = null;
      }
    }

    internal static bool StartTravel(RouteDef r, bool fromA, bool freeTest)
    {
      var hero = AdventurerState.Hero;
      if (r == null || !AdventurerUtil.IsAlive(hero) || AdventurerState.InTransit || _channelling)
      {
        return false;
      }

      var cost = freeTest ? 0 : EffectiveCost(r);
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
      var travelSec = freeTest ? 2f : r.DurationSec;
      IssueImmediateOrder(hero, "stop");

      AdventurerUtil.After(channelSec, "brann route embark", () =>
      {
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
        AdventurerUtil.Hide(hero);

        var elapsed = 0f;
        var fx = AddSpecialEffect("Abilities\\Spells\\Human\\CloudOfFog\\CloudOfFog.mdl", sx, sy);
        _transitFx = fx;
        _transitTask?.Stop();
        _transitTask = AiApi.Every("brann route transit", 0.5f, () =>
        {
          elapsed += 0.5f;
          var t = elapsed / travelSec;
          if (t >= 1f)
          {
            _transitTask?.Stop();
            _transitTask = null;
            DestroyEffect(fx);
            _transitFx = null;
            Arrive(hero, tx, ty, destName, destCp);
            return;
          }

          var px = sx + (tx - sx) * t;
          var py = sy + (ty - sy) * t;
          BlzSetSpecialEffectPosition(fx, px, py, 100f);
          if (GetLocalPlayer() == AdventurerState.Owner)
          {
            PanCameraToTimed(px, py, 0.5f);
          }
        });
      });

      return true;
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
        if (AdventurerUtil.IsAlive(hero))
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
