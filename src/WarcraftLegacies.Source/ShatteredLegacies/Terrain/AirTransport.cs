using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  // 0.84.0 (C6 / N48): Human naval transport support for flying units, Deathwing (UZwx), and Kalecgos Dragon Form
  // (EZn1). Works seamlessly alongside native Slo3/Sch5:
  // - If WC3's native Load boards a flyer within 0.12 s, AirTransport stays hands-off (native cargo portraits).
  // - If native Load refuses (e.g. unflyable coastal gap, umvt=fly, or Deathwing's ACmi Spell Immunity),
  //   AirTransport moves the flyer to shore (<= 420 u), hides & pauses it (proven AiFerries pattern), respects the
  //   10-slot cargo cap, and adds a dynamic "Unload Flyers" (AZa4, button (2,1)) ability on the ship.
  // - Unloads cleanly onto verified walkable+flyable shore cells via AZa4 OR native Sdro (Unload / Unload All).
  // - Bots continue using AiFerries (which already transports flyers, Deathwing, and Kalecgos).
  internal static class AirTransport
  {
    private const int MaxCargo = 10;
    private const float BoardRange = 420f;
    private const int OrderLoad = 852046;       // Slo3 / S000 "load"
    private const int OrderUnloadAt = 852047;   // Sdro "unload" (point)
    private const int OrderUnloadAll = 852048;  // Sdro "unloadall" (instant/point)
    private const string FxSplash = "Objects\\Spawnmodels\\Naga\\NagaDeath\\NagaDeath.mdl";

    private sealed class PendingBoard
    {
      internal unit Flyer;
      internal unit Ship;
      internal int Weight;
    }

    private sealed class ShipHold
    {
      internal unit Ship;
      internal float LastX;
      internal float LastY;
      internal List<unit> Flyers = new();
      internal List<int> Weights = new();
    }

    private static readonly HashSet<int> ShipTypes = new();
    private static readonly Dictionary<int, int> CustomWeights = new();
    private static readonly List<PendingBoard> Pending = new();
    private static readonly List<ShipHold> Holds = new();
    private static bool _ourOrder;

    internal static void Setup()
    {
      ShipTypes.Add(FourCC("hbot"));
      ShipTypes.Add(FourCC("obot"));
      ShipTypes.Add(FourCC("ubot"));
      ShipTypes.Add(FourCC("etrs"));
      ShipTypes.Add(FourCC("nbot"));
      ShipTypes.Add(FourCC("h060"));
      ShipTypes.Add(FourCC("o06G"));

      // Match flyer_transport.py + WL ucar values
      var heavy = new[]
      {
        "n04U", "n051", "n065", "n0AC", "n0AH", "nZd2", "nZm1", "nZw0", "ubdd",
        "ufro", "echm", "UZwx", "EZn1"
      };
      for (var i = 0; i < heavy.Length; i++)
      {
        CustomWeights[FourCC(heavy[i])] = 5;
      }

      var light = new[] { "ugar", "otbr", "hZo1", "hgyr", "hZk5" };
      for (var i = 0; i < light.Length; i++)
      {
        CustomWeights[FourCC(light[i])] = 2;
      }

      var tgt = CreateTrigger();
      var cancel = CreateTrigger();
      var spell = CreateTrigger();
      var death = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        TriggerRegisterPlayerUnitEvent(tgt, p, EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, null);
        TriggerRegisterPlayerUnitEvent(cancel, p, EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER, null);
        TriggerRegisterPlayerUnitEvent(cancel, p, EVENT_PLAYER_UNIT_ISSUED_ORDER, null);
        TriggerRegisterPlayerUnitEvent(spell, p, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        TriggerRegisterPlayerUnitEvent(death, p, EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(tgt, () => AiApi.Safe("air transport target", OnTargetOrder));
      TriggerAddAction(cancel, () => AiApi.Safe("air transport order", OnOtherOrder));
      TriggerAddAction(spell, () => AiApi.Safe("air transport spell", OnSpellEffect));
      TriggerAddAction(death, () => AiApi.Safe("air transport death", OnUnitDeath));

      AiApi.Every("air transport", 0.25f, Tick);
    }

    private static bool IsShip(unit u) => u != null && ShipTypes.Contains(GetUnitTypeId(u));

    private static bool IsBoardableFlyer(unit u)
    {
      if (u == null || !UnitAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
      {
        return false;
      }

      var tid = GetUnitTypeId(u);
      if (tid == 0 || SkyLanes.IsRegistered(tid) || ShipTypes.Contains(tid))
      {
        return false;
      }

      return IsUnitType(u, UNIT_TYPE_FLYING) || tid == Objects088.KalecgosDragon || tid == FourCC("UZwx");
    }

    private static int CargoWeight(int typeId) =>
      CustomWeights.TryGetValue(typeId, out var w) ? w : 3;

    private static void OnTargetOrder()
    {
      if (_ourOrder)
      {
        return;
      }

      var issuer = GetTriggerUnit();
      var target = GetOrderTargetUnit();
      if (issuer == null || target == null)
      {
        return;
      }

      var p = GetOwningPlayer(issuer);
      if (AiApi.IsBot(p))
      {
        return;
      }

      var ord = GetIssuedOrderId();
      unit flyer = null;
      unit ship = null;

      if (ord == ORDER_SMART && IsBoardableFlyer(issuer) && IsShip(target) && IsAlliedOwner(issuer, target))
      {
        flyer = issuer;
        ship = target;
      }
      else if ((ord == OrderLoad || ord == ORDER_SMART) && IsShip(issuer) && IsBoardableFlyer(target) && IsAlliedOwner(issuer, target))
      {
        ship = issuer;
        flyer = target;
      }
      else
      {
        CancelPending(issuer);
        return;
      }

      // Let WC3's native Slo3 try first (0.12 s grace); if native loaded it, stay hands-off.
      var f = flyer;
      var s = ship;
      var t = CreateTimer();
      TimerStart(t, 0.12f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("air transport queue", () =>
        {
          if (!UnitAlive(f) || !UnitAlive(s) || IsUnitLoaded(f) || IsStored(f))
          {
            return;
          }

          QueueBoard(f, s);
        });
      });
    }

    private static bool IsAlliedOwner(unit a, unit b)
    {
      var pa = GetOwningPlayer(a);
      var pb = GetOwningPlayer(b);
      return pa == pb || IsPlayerAlly(pa, pb);
    }

    private static void QueueBoard(unit flyer, unit ship)
    {
      var w = CargoWeight(GetUnitTypeId(flyer));
      for (var i = 0; i < Pending.Count; i++)
      {
        if (Pending[i].Flyer == flyer)
        {
          Pending[i].Ship = ship;
          Pending[i].Weight = w;
          MoveToward(flyer, ship);
          return;
        }
      }

      Pending.Add(new PendingBoard { Flyer = flyer, Ship = ship, Weight = w });
      MoveToward(flyer, ship);
    }

    private static void MoveToward(unit flyer, unit ship)
    {
      _ourOrder = true;
      IssuePointOrder(flyer, "move", GetUnitX(ship), GetUnitY(ship));
      _ourOrder = false;
    }

    private static void CancelPending(unit flyer)
    {
      for (var i = Pending.Count - 1; i >= 0; i--)
      {
        if (Pending[i].Flyer == flyer)
        {
          Pending.RemoveAt(i);
        }
      }
    }

    private static void OnOtherOrder()
    {
      if (_ourOrder)
      {
        return;
      }

      var u = GetTriggerUnit();
      if (u == null)
      {
        return;
      }

      CancelPending(u);

      var ord = GetIssuedOrderId();
      if ((ord == OrderUnloadAt || ord == OrderUnloadAll) && IsShip(u))
      {
        var hold = FindHold(u);
        if (hold != null)
        {
          var tx = GetTriggerEventId() == EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER ? GetOrderPointX() : GetUnitX(u);
          var ty = GetTriggerEventId() == EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER ? GetOrderPointY() : GetUnitY(u);
          UnloadHold(hold, tx, ty);
        }
      }
    }

    private static void OnSpellEffect()
    {
      if (GetSpellAbilityId() != Objects084.UnloadFlyers)
      {
        return;
      }

      var ship = GetTriggerUnit();
      var hold = FindHold(ship);
      if (hold == null)
      {
        return;
      }

      UnloadHold(hold, GetSpellTargetX(), GetSpellTargetY());
    }

    private static void OnUnitDeath()
    {
      var u = GetTriggerUnit();
      if (u == null)
      {
        return;
      }

      CancelPending(u);
      var hold = FindHold(u);
      if (hold != null)
      {
        HandleShipDeath(hold);
      }
    }

    private static bool IsStored(unit u)
    {
      for (var i = 0; i < Holds.Count; i++)
      {
        if (Holds[i].Flyers.Contains(u))
        {
          return true;
        }
      }

      return false;
    }

    private static ShipHold FindHold(unit ship)
    {
      for (var i = 0; i < Holds.Count; i++)
      {
        if (Holds[i].Ship == ship)
        {
          return Holds[i];
        }
      }

      return null;
    }

    private static int HoldWeight(ShipHold hold)
    {
      var sum = 0;
      for (var i = 0; i < hold.Weights.Count; i++)
      {
        sum += hold.Weights[i];
      }

      return sum;
    }

    private static void Tick()
    {
      if (Pending.Count == 0 && Holds.Count == 0)
      {
        return;
      }

      for (var i = Pending.Count - 1; i >= 0; i--)
      {
        var p = Pending[i];
        if (!UnitAlive(p.Flyer) || !UnitAlive(p.Ship) || !IsAlliedOwner(p.Flyer, p.Ship)
            || IsUnitLoaded(p.Flyer) || IsStored(p.Flyer))
        {
          Pending.RemoveAt(i);
          continue;
        }

        var dx = GetUnitX(p.Flyer) - GetUnitX(p.Ship);
        var dy = GetUnitY(p.Flyer) - GetUnitY(p.Ship);
        if (dx * dx + dy * dy <= BoardRange * BoardRange)
        {
          Pending.RemoveAt(i);
          TryBoard(p.Flyer, p.Ship, p.Weight);
        }
        else if (GetUnitCurrentOrder(p.Flyer) == 0)
        {
          MoveToward(p.Flyer, p.Ship);
        }
      }

      for (var i = Holds.Count - 1; i >= 0; i--)
      {
        var h = Holds[i];
        if (GetUnitTypeId(h.Ship) == 0 || GetUnitState(h.Ship, UNIT_STATE_LIFE) <= 0.405f)
        {
          HandleShipDeath(h);
          continue;
        }

        var sx = GetUnitX(h.Ship);
        var sy = GetUnitY(h.Ship);
        h.LastX = sx;
        h.LastY = sy;

        for (var j = h.Flyers.Count - 1; j >= 0; j--)
        {
          var u = h.Flyers[j];
          if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
          {
            // E.g. Deathwing's -10 HP/s drain killed him while aboard: unhide cleanly so death finishes.
            ShowUnit(u, true);
            PauseUnit(u, false);
            SetUnitX(u, sx);
            SetUnitY(u, sy);
            h.Flyers.RemoveAt(j);
            h.Weights.RemoveAt(j);
          }
          else
          {
            SetUnitX(u, sx);
            SetUnitY(u, sy);
          }
        }

        if (h.Flyers.Count == 0)
        {
          UnitRemoveAbility(h.Ship, Objects084.UnloadFlyers);
          Holds.RemoveAt(i);
        }
      }
    }

    private static void TryBoard(unit flyer, unit ship, int weight)
    {
      var hold = FindHold(ship);
      var used = hold != null ? HoldWeight(hold) : 0;
      if (used + weight > MaxCargo)
      {
        var owner = GetOwningPlayer(flyer);
        DisplayTimedTextToPlayer(owner, 0, 0, 5f,
          "|cffffcc00Transport full:|r " + I2S(used) + "/" + I2S(MaxCargo) + " air cargo used.");
        return;
      }

      if (hold == null)
      {
        hold = new ShipHold { Ship = ship, LastX = GetUnitX(ship), LastY = GetUnitY(ship) };
        Holds.Add(hold);
      }

      DestroyEffect(AddSpecialEffect(FxSplash, GetUnitX(flyer), GetUnitY(flyer)));
      PauseUnit(flyer, true);
      ShowUnit(flyer, false);
      SetUnitX(flyer, GetUnitX(ship));
      SetUnitY(flyer, GetUnitY(ship));

      hold.Flyers.Add(flyer);
      hold.Weights.Add(weight);

      if (GetUnitAbilityLevel(ship, Objects084.UnloadFlyers) == 0)
      {
        UnitAddAbility(ship, Objects084.UnloadFlyers);
      }

      var total = used + weight;
      DisplayTimedTextToPlayer(GetOwningPlayer(flyer), 0, 0, 5f,
        "|cff88ddffLoaded " + GetUnitName(flyer) + "|r (" + I2S(total) + "/" + I2S(MaxCargo)
        + " air cargo -- use Unload Flyers [E] near shore).");
    }

    private static void UnloadHold(ShipHold hold, float tx, float ty)
    {
      if (!FindLandingSpot(tx, ty, 520f, out var lx, out var ly)
          && !FindLandingSpot(GetUnitX(hold.Ship), GetUnitY(hold.Ship), 520f, out lx, out ly))
      {
        DisplayTimedTextToPlayer(GetOwningPlayer(hold.Ship), 0, 0, 5f,
          "|cffffcc00Move closer to shore to unload flying units.|r");
        return;
      }

      for (var i = 0; i < hold.Flyers.Count; i++)
      {
        var u = hold.Flyers[i];
        if (GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          ShowUnit(u, true);
          PauseUnit(u, false);
          SetUnitPosition(u, lx, ly);
          DestroyEffect(AddSpecialEffect(FxSplash, lx, ly));
        }
      }

      hold.Flyers.Clear();
      hold.Weights.Clear();
      UnitRemoveAbility(hold.Ship, Objects084.UnloadFlyers);
      Holds.Remove(hold);
    }

    private static void HandleShipDeath(ShipHold hold)
    {
      Holds.Remove(hold);
      var hasShore = FindLandingSpot(hold.LastX, hold.LastY, 240f, out var lx, out var ly);
      for (var i = 0; i < hold.Flyers.Count; i++)
      {
        var u = hold.Flyers[i];
        if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        ShowUnit(u, true);
        PauseUnit(u, false);
        if (hasShore)
        {
          SetUnitPosition(u, lx, ly);
        }
        else
        {
          SetUnitX(u, hold.LastX);
          SetUnitY(u, hold.LastY);
          KillUnit(u); // sunk over deep water: matches native WC3 transport death
        }
      }

      hold.Flyers.Clear();
      hold.Weights.Clear();
    }

    private static bool IsSafeLand(float x, float y) =>
      !IsTerrainPathable(x, y, PATHING_TYPE_WALKABILITY)
      && !IsTerrainPathable(x, y, PATHING_TYPE_FLYABILITY);

    private static bool FindLandingSpot(float cx, float cy, float maxRadius, out float lx, out float ly)
    {
      if (IsSafeLand(cx, cy))
      {
        lx = cx;
        ly = cy;
        return true;
      }

      for (var r = 96f; r <= maxRadius; r += 96f)
      {
        for (var k = 0; k < 12; k++)
        {
          var a = k * 0.5235988f; // 30 deg steps
          var tx = cx + r * Cos(a);
          var ty = cy + r * Sin(a);
          if (IsSafeLand(tx, ty))
          {
            lx = tx;
            ly = ty;
            return true;
          }
        }
      }

      lx = cx;
      ly = cy;
      return false;
    }
  }
}
