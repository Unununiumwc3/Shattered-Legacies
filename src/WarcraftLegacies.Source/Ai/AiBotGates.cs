using System.Collections.Generic;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0 (maintainer): a gate a BOT owns is open -- nothing more. Gates of human players and neutral gates are never
  // touched (WL's gate mechanic for them), and an open bot gate lets everybody through (the open gate type's own
  // pathing). Replaces 0.77-0.90's blind open order every 15 s and the old gate removal.
  //
  // WL's gate: ONE morph ability (Robo-Goblin based, e.g. A0NZ "Close Gate") on both forms -- a switch. The state is
  // still readable: closed and open gates are different unit types (h00K closed <-> h00L open, AiGraph.ClosedGateTypes).
  // The closed type is the morph's normal form, so "robogoblin" opens it.
  //
  // When a gate is looked at:
  // - it appears: preplaced ones once at the first run, later ones by the "enters the map" trigger;
  // - its owner changes (conquest, handover, a bot taking over a slot);
  // - it finishes a morph (whoever closed it -- logged as "closed again");
  // - every Sweep seconds, all known gates (safety net, e.g. a slot that became a bot without any event).
  // A gate gets at most one open order per RetryEvery seconds, so a gate something keeps closing cannot ping-pong.
  internal static class AiBotGates
  {
    private const float Sweep = 60f;
    private const float RetryEvery = 15f;

    private static HashSet<int> _gateTypes;
    private static List<unit> _gates = new();
    private static List<unit> _due = new();
    private static List<float> _dueAt = new();
    private static Dictionary<unit, float> _nextTry = new();
    private static bool _listed;
    private static float _lastSweep = -1000f;
    internal static int Orders;    // open orders the engine accepted
    internal static int Reclosed;  // bot gates seen closing again after the bot had opened them

    internal static void Setup()
    {
      _gateTypes = new HashSet<int>();
      for (var i = 0; i < AiGraph.GateTypes.Count; i++)
      {
        _gateTypes.Add(AiGraph.GateTypes[i]);
      }

      var world = CreateRegion();
      RegionAddRect(world, GetWorldBounds());
      var enters = CreateTrigger();
      TriggerRegisterEnterRegion(enters, world, null);
      TriggerAddAction(enters, () => Watch(GetTriggerUnit(), 1f));

      var changed = CreateTrigger();
      var morphed = CreateTrigger();
      var upgraded = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(changed, Player(i), EVENT_PLAYER_UNIT_CHANGE_OWNER, null);
        TriggerRegisterPlayerUnitEvent(morphed, Player(i), EVENT_PLAYER_UNIT_SPELL_FINISH, null);
        TriggerRegisterPlayerUnitEvent(upgraded, Player(i), EVENT_PLAYER_UNIT_UPGRADE_FINISH, null);
      }

      TriggerAddAction(changed, () => Watch(GetTriggerUnit(), 1f));
      TriggerAddAction(upgraded, () => Watch(GetTriggerUnit(), 1f));
      TriggerAddAction(morphed, OnMorphed);
      AiScheduler.Add("bot gates", 4, 2, Tick, false); // every 1 s: due gates; the sweep every Sweep seconds
    }

    private static bool IsGate(unit u) => u != null && _gateTypes != null && _gateTypes.Contains(GetUnitTypeId(u));

    // a gate to look at in `delay` seconds (listed if new)
    private static void Watch(unit u, float delay)
    {
      if (!IsGate(u))
      {
        return;
      }

      if (!_gates.Contains(u))
      {
        _gates.Add(u);
      }

      if (!_due.Contains(u))
      {
        _due.Add(u);
        _dueAt.Add(SimpleBot.Clock + delay);
      }
    }

    private static void OnMorphed()
    {
      var u = GetTriggerUnit();
      if (!IsGate(u) || !AiGraph.ClosedGateTypes.Contains(GetUnitTypeId(u)) || !SimpleBot.IsBot(GetOwningPlayer(u)))
      {
        return;
      }

      if (_nextTry.ContainsKey(u))
      {
        Reclosed++;
        SimpleBot.Log("gates: " + SimpleBot.FacName(GetOwningPlayer(u)) + "'s gate at " + I2S(R2I(GetUnitX(u))) + ","
                      + I2S(R2I(GetUnitY(u))) + " closed again");
      }

      Watch(u, 2f);
    }

    private static void Tick()
    {
      var now = SimpleBot.Clock;
      if (!_listed)
      {
        _listed = true;
        var g = CreateGroup();
        GroupEnumUnitsInRect(g, GetWorldBounds(), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          Watch(u, 0f);
        }

        DestroyGroup(g);
      }

      if (now - _lastSweep >= Sweep)
      {
        _lastSweep = now;
        for (var i = _gates.Count - 1; i >= 0; i--)
        {
          if (GetUnitTypeId(_gates[i]) == 0)
          {
            _nextTry.Remove(_gates[i]);
            _gates.RemoveAt(i); // removed; a dead gate is a new unit of the "dead" type
          }
          else
          {
            Watch(_gates[i], 0f);
          }
        }
      }

      for (var i = _due.Count - 1; i >= 0; i--)
      {
        if (now < _dueAt[i])
        {
          continue;
        }

        var gate = _due[i];
        _due.RemoveAt(i);
        _dueAt.RemoveAt(i);
        Open(gate, now);
      }
    }

    private static void Open(unit g, float now)
    {
      if (GetUnitTypeId(g) == 0 || GetUnitState(g, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(g)
          || !AiGraph.ClosedGateTypes.Contains(GetUnitTypeId(g)) || !SimpleBot.IsBot(GetOwningPlayer(g)))
      {
        return;
      }

      if (_nextTry.TryGetValue(g, out var next) && now < next)
      {
        Watch(g, next - now); // try again once the retry time has passed
        return;
      }

      _nextTry[g] = now + RetryEvery;
      if (IssueImmediateOrderById(g, MacroTools.Shared.OrderIds.ORDER_ROBOGOBLIN)
          || IssueImmediateOrderById(g, MacroTools.Shared.OrderIds.ORDER_UNROBOGOBLIN))
      {
        Orders++;
        SimpleBot.Log("gates: " + SimpleBot.FacName(GetOwningPlayer(g)) + " opens " + GetUnitName(g) + " at "
                      + I2S(R2I(GetUnitX(g))) + "," + I2S(R2I(GetUnitY(g))));
      }
    }

    internal static string Line()
    {
      var closed = 0;
      var botClosed = 0;
      for (var i = 0; i < _gates.Count; i++)
      {
        var g = _gates[i];
        if (GetUnitTypeId(g) != 0 && AiGraph.ClosedGateTypes.Contains(GetUnitTypeId(g)))
        {
          closed++;
          if (SimpleBot.IsBot(GetOwningPlayer(g)))
          {
            botClosed++;
          }
        }
      }

      return "gates (0.91.0): " + I2S(_gates.Count) + " known, " + I2S(closed) + " closed now (" + I2S(botClosed)
             + " of bots), open orders " + I2S(Orders) + ", closed again " + I2S(Reclosed);
    }
  }
}
