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
  // Once a bot-owned gate is open, its morph ability is disabled via BlzUnitDisableAbility so WC3's native computer AI
  // cannot close it back onto marching armies (0 re-closes). Whenever ownership passes to a human (or -autopilot is
  // turned off), the morph ability is re-enabled immediately so humans retain full open/close control.
  internal static class AiBotGates
  {
    private const float Sweep = 60f;
    private const float RetryEvery = 15f;

    private static HashSet<int> _gateTypes;
    private static Dictionary<int, int> _gateAbility;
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

      _gateAbility = new Dictionary<int, int>();
      RegisterPair("h00L", "h00K", "A0NZ");
      RegisterPair("h01X", "h01W", "A0NV");
      RegisterPair("h02J", "h02H", "A0NX");
      RegisterPair("h02M", "h02K", "A0O0");
      RegisterPair("h02S", "h02U", "A0O1");
      RegisterPair("h04R", "h04S", "A03U");

      var world = CreateRegion();
      var bounds = GetWorldBounds();
      RegionAddRect(world, bounds);
      RemoveRect(bounds);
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

      TriggerAddAction(changed, OnOwnerChanged);
      TriggerAddAction(upgraded, () => Watch(GetTriggerUnit(), 1f));
      TriggerAddAction(morphed, OnMorphed);
      AiScheduler.Add("bot gates", 4, 2, Tick, false); // every 1 s: due gates; the sweep every Sweep seconds
    }

    private static void RegisterPair(string openCode, string closedCode, string abilCode)
    {
      var openId = FourCC(openCode);
      var closedId = FourCC(closedCode);
      var abilId = FourCC(abilCode);
      _gateAbility[openId] = abilId;
      _gateAbility[closedId] = abilId;
      _gateTypes.Add(openId);
      _gateTypes.Add(closedId);
    }

    private static bool IsGate(unit u) => u != null && _gateTypes != null && _gateTypes.Contains(GetUnitTypeId(u));

    private static int AbilityOf(int unitType)
    {
      if (_gateAbility != null && _gateAbility.TryGetValue(unitType, out var abil))
      {
        return abil;
      }

      return 0;
    }

    // Ensures a gate's morph ability matches its current owner:
    // - human / neutral owner -> enabled (full manual open/close control)
    // - bot owner + open -> disabled (WC3 native AI cannot re-close it)
    // - bot owner + closed -> enabled so our open order succeeds (returns true if it needs opening)
    private static bool SyncControl(unit g)
    {
      var t = GetUnitTypeId(g);
      if (t == 0 || GetUnitState(g, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(g))
      {
        return false;
      }

      var abil = AbilityOf(t);
      var isBot = SimpleBot.IsBot(GetOwningPlayer(g));
      var isClosed = AiGraph.ClosedGateTypes.Contains(t);
      if (!isBot)
      {
        if (abil != 0)
        {
          BlzUnitDisableAbility(g, abil, false, false);
        }

        return false;
      }

      if (!isClosed)
      {
        if (abil != 0)
        {
          BlzUnitDisableAbility(g, abil, true, false);
        }

        return false;
      }

      if (abil != 0)
      {
        BlzUnitDisableAbility(g, abil, false, false);
      }

      return true;
    }

    // Called when a player switches between human and bot (-autopilot, leaver takeover, StopBot).
    internal static void SyncPlayer(player p)
    {
      if (p == null)
      {
        return;
      }

      for (var i = _gates.Count - 1; i >= 0; i--)
      {
        var g = _gates[i];
        if (GetUnitTypeId(g) == 0)
        {
          _nextTry.Remove(g);
          _gates.RemoveAt(i);
          continue;
        }

        if (GetOwningPlayer(g) == p && SyncControl(g))
        {
          Watch(g, 0f);
        }
      }
    }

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

    private static void OnOwnerChanged()
    {
      var u = GetTriggerUnit();
      if (!IsGate(u))
      {
        return;
      }

      if (!_gates.Contains(u))
      {
        _gates.Add(u);
      }

      if (SyncControl(u))
      {
        Watch(u, 0.5f);
      }
    }

    private static void OnMorphed()
    {
      var u = GetTriggerUnit();
      if (!IsGate(u))
      {
        return;
      }

      if (!_gates.Contains(u))
      {
        _gates.Add(u);
      }

      var isBot = SimpleBot.IsBot(GetOwningPlayer(u));
      var isClosed = AiGraph.ClosedGateTypes.Contains(GetUnitTypeId(u));
      if (!isBot)
      {
        SyncControl(u);
        return;
      }

      if (!isClosed)
      {
        // Gate just finished opening under bot ownership -> lock morph ability immediately so WC3 AI never closes it.
        SyncControl(u);
        return;
      }

      if (_nextTry.ContainsKey(u))
      {
        Reclosed++;
        SimpleBot.Log("gates: " + SimpleBot.FacName(GetOwningPlayer(u)) + "'s gate at " + I2S(R2I(GetUnitX(u))) + ","
                      + I2S(R2I(GetUnitY(u))) + " closed again");
      }

      Watch(u, 1f);
    }

    private static void Tick()
    {
      var now = SimpleBot.Clock;
      if (!_listed)
      {
        _listed = true;
        var g = CreateGroup();
        var bounds = GetWorldBounds();
        GroupEnumUnitsInRect(g, bounds, null);
        RemoveRect(bounds);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (IsGate(u))
          {
            if (!_gates.Contains(u))
            {
              _gates.Add(u);
            }

            if (SyncControl(u))
            {
              Watch(u, 0f);
            }
          }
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
          else if (SyncControl(_gates[i]))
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
      if (!SyncControl(g))
      {
        return;
      }

      if (_nextTry.TryGetValue(g, out var next) && now < next)
      {
        Watch(g, next - now); // try again once the retry time has passed
        return;
      }

      _nextTry[g] = now + RetryEvery;
      if (IssueImmediateOrderById(g, MacroTools.Shared.OrderIds.ORDER_ROBOGOBLIN))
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
