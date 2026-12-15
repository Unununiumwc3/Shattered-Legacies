using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  // 0.83.2 (TODO C6 / N48): flyers follow the ground -- every unwalkable pathing cell is unflyable
  // (tools/shattered-legacies/terrain/unflyable.py), so a gryphon or a frost wyrm no longer crosses the sea or a
  // mountain. A few AIRSHIPS exist to cross exactly that: Acherus (the flying Ebon Hold), the Kezan Trading Zeppelins and
  // goblin zeppelins (transports). For them a move order whose target the engine cannot reach in the air -- the target
  // or the ship over unflyable ground, or another landmass -- becomes a straight flight along a "sky lane": the ship is
  // stopped and moved by script (SetUnitX/Y ignore pathing) at its own move speed, its cargo inside. Any new order
  // ends the flight (a new far move starts the next one); a ship that cannot move (rooted Acherus: speed 0) does not
  // fly. At the end the ship is put on the nearest open spot (SetUnitPosition).
  internal static class SkyLanes
  {
    private const float Step = 0.05f; // 20 frames a second -- smooth (the scheduler's 0.25-s slots would stutter)
    private static readonly HashSet<int> Types = new();
    private static readonly List<unit> Ships = new();
    private static readonly List<float> ToX = new();
    private static readonly List<float> ToY = new();
    private static timer _timer;
    private static bool _running;
    private static bool _ourOrder;
    internal static int Flights;

    internal static void Setup()
    {
      Types.Add(Objects088.AcherusFlying);
      Types.Add(KezanEnterpriseObjects.TradingZeppelin);
      Types.Add(FourCC("nzep")); // Goblin Zeppelin (transport)
      Types.Add(FourCC("n0B9")); // Gallywix Personal Transport
      Types.Add(FourCC("n03L")); // Legion Sky Barge
      Types.Add(FourCC("n06N")); // Stormwind Gunship
      Types.Add(FourCC("n0E8")); // Sunfury Skyship
      var point = CreateTrigger();
      var other = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(point, Player(i), EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER, null);
        TriggerRegisterPlayerUnitEvent(other, Player(i), EVENT_PLAYER_UNIT_ISSUED_ORDER, null);
        TriggerRegisterPlayerUnitEvent(other, Player(i), EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, null);
      }

      TriggerAddAction(point, () => AiApi.Safe("sky lanes order", OnPointOrder));
      TriggerAddAction(other, () => AiApi.Safe("sky lanes other order", OnOtherOrder));
    }

    internal static void Register(int unitTypeId) => Types.Add(unitTypeId);

    internal static bool IsRegistered(int unitTypeId) => Types.Contains(unitTypeId);

    internal static bool IsFlying(unit u) => Ships.Contains(u);

    private static void OnPointOrder()
    {
      var u = GetTriggerUnit();
      if (_ourOrder || u == null || !Types.Contains(GetUnitTypeId(u)))
      {
        return;
      }

      var id = GetIssuedOrderId();
      if (id != ORDER_MOVE && id != ORDER_SMART)
      {
        End(u);
        return;
      }

      var x = GetOrderPointX();
      var y = GetOrderPointY();
      if (GetUnitMoveSpeed(u) <= 0f || !NeedsLane(u, x, y))
      {
        End(u);
        return;
      }

      Begin(u, x, y);
    }

    private static void OnOtherOrder()
    {
      var u = GetTriggerUnit();
      if (!_ourOrder && u != null && Ships.Contains(u))
      {
        End(u);
      }
    }

    // the engine's air pathing cannot get there: unflyable end, another landmass, or unflyable terrain along the line
    private static bool NeedsLane(unit u, float x, float y)
    {
      var ux = GetUnitX(u);
      var uy = GetUnitY(u);
      if (IsTerrainPathable(x, y, PATHING_TYPE_FLYABILITY) || IsTerrainPathable(ux, uy, PATHING_TYPE_FLYABILITY))
      {
        return true; // true = NOT pathable
      }

      var a = AiApi.Landmass(ux, uy);
      var b = AiApi.Landmass(x, y);
      if (a < 0 || b < 0 || a != b)
      {
        return true;
      }

      var dx = x - ux;
      var dy = y - uy;
      var dist = SquareRoot(dx * dx + dy * dy);
      var steps = (int)(dist / 128f);
      if (steps > 64)
      {
        steps = 64;
      }

      for (var i = 1; i < steps; i++)
      {
        var t = (float)i / steps;
        if (IsTerrainPathable(ux + dx * t, uy + dy * t, PATHING_TYPE_FLYABILITY))
        {
          return true;
        }
      }

      return false;
    }

    private static void Begin(unit u, float x, float y)
    {
      var i = Ships.IndexOf(u);
      if (i < 0)
      {
        Ships.Add(u);
        ToX.Add(x);
        ToY.Add(y);
      }
      else
      {
        ToX[i] = x;
        ToY[i] = y;
      }

      Flights++;
      // stop the engine's own (failing) move after this order event -- inside the event it would be overwritten
      var t = CreateTimer();
      TimerStart(t, 0f, false, () =>
      {
        DestroyTimer(t);
        if (Ships.Contains(u))
        {
          _ourOrder = true;
          IssueImmediateOrderById(u, ORDER_STOP);
          _ourOrder = false;
        }
      });

      if (!_running)
      {
        _running = true;
        if (_timer == null)
        {
          _timer = CreateTimer();
        }

        // a period below the scheduler's 0.25-s slots keeps its own timer (AGENTS.md rule 6, like the Exodar)
        TimerStart(_timer, Step, true, () => AiApi.Safe("sky lanes", Tick));
      }
    }

    private static void End(unit u)
    {
      var i = Ships.IndexOf(u);
      if (i >= 0)
      {
        Ships.RemoveAt(i);
        ToX.RemoveAt(i);
        ToY.RemoveAt(i);
      }
    }

    private static void Tick()
    {
      for (var i = Ships.Count - 1; i >= 0; i--)
      {
        var u = Ships[i];
        var speed = GetUnitMoveSpeed(u);
        if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(u)
            || IsUnitPaused(u) || speed <= 0f)
        {
          Ships.RemoveAt(i);
          ToX.RemoveAt(i);
          ToY.RemoveAt(i);
          continue;
        }

        var x = GetUnitX(u);
        var y = GetUnitY(u);
        var dx = ToX[i] - x;
        var dy = ToY[i] - y;
        var dist = SquareRoot(dx * dx + dy * dy);
        var stepLen = speed * Step;
        if (dist <= stepLen)
        {
          var tx = ToX[i];
          var ty = ToY[i];
          Ships.RemoveAt(i);
          ToX.RemoveAt(i);
          ToY.RemoveAt(i);
          SetUnitX(u, tx);
          SetUnitY(u, ty);
          if (IsTerrainPathable(tx, ty, PATHING_TYPE_FLYABILITY))
          {
            SetUnitPosition(u, tx, ty); // landed over unflyable ground: the nearest open spot
          }

          continue;
        }

        SetUnitX(u, x + dx / dist * stepLen);
        SetUnitY(u, y + dy / dist * stepLen);
        SetUnitFacing(u, Atan2(dy, dx) * 57.29578f);
      }

      if (Ships.Count == 0 && _running)
      {
        _running = false;
        PauseTimer(_timer);
      }
    }
  }
}
