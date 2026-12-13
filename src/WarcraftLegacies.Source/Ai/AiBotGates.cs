using System.Collections.Generic;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0 (maintainer): a gate a BOT owns is open -- nothing more. Gates of human players and neutral gates are never
  // touched (WL's gate mechanic for them), and an open bot gate lets everybody through (the open gate type's own
  // pathing). Replaces 0.77-0.90's blind open order every 15 s and the old gate removal.
  //
  // WL's gate: ONE morph ability (Robo-Goblin based, e.g. A0NZ "A Close") on both forms. In AbilityData, Eme1
  // (normal form) is OPEN (h00L/h01X/h02J/h02M/h02S/h04R/h005) and Emeu (alternate form) is CLOSED
  // (h00K/h01W/h02H/h02K/h02U/h04S/h00B). Therefore ORDER_UNROBOGOBLIN opens a closed gate, and ORDER_ROBOGOBLIN
  // closes an open gate.
  //
  // Once a bot-owned gate is in its open (normal) form, its morph ability is removed via UnitRemoveAbility so WC3's
  // native computer AI physically cannot close it -- even when Rescue() fires CHANGE_OWNER before unhiding/unpausing.
  // When ownership passes to a human (or -autopilot is turned off), UnitAddAbility restores full open/close control.
  // If any closed bot gate still fails to open after 2 retries, KillUnit converts it to a walkable rebuildable dead gate.
  internal static class AiBotGates
  {
    private const float Sweep = 60f;
    private const float RetryEvery = 15f;
    private const int MaxRetriesBeforeKill = 2;
    private const float PostControlAnimDelaySec = 0.10f;

    private static HashSet<int> _gateTypes;
    private static Dictionary<int, int> _gateAbility;
    private static List<unit> _gates = new();
    private static List<unit> _due = new();
    private static List<float> _dueAt = new();
    private static Dictionary<unit, float> _nextTry = new();
    private static Dictionary<unit, int> _tries = new();
    private static bool _listed;
    private static bool _rescanned;
    private static float _lastSweep = -1000f;
    internal static int Orders;    // open orders the engine accepted
    internal static int Reclosed;  // bot gates seen closing again after the bot had opened them
    internal static int FallbackKills;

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
      RegisterPair("h005", "h00B", "A015");

      // Only register CHANGE_OWNER and UPGRADE_FINISH (never global EnterRegion or SPELL_FINISH across all 28 players).
      var changed = CreateTrigger();
      var upgraded = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(changed, Player(i), EVENT_PLAYER_UNIT_CHANGE_OWNER, null);
        TriggerRegisterPlayerUnitEvent(upgraded, Player(i), EVENT_PLAYER_UNIT_UPGRADE_FINISH, null);
      }

      TriggerAddAction(changed, OnOwnerChanged);
      TriggerAddAction(upgraded, OnUpgraded);
      ScanAll(); // Lock preplaced open bot gates immediately on frame 0 before native WC3 AI ticks.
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
    // - human / neutral owner -> ability present (full manual open/close control)
    // - bot owner + open (normal form) -> ability removed (WC3 native AI physically cannot close it)
    // - bot owner + closed (alternate form) -> ability present so ORDER_UNROBOGOBLIN succeeds (returns true to open)
    // Runs even while hidden/paused so UnitExtensions.Rescue() (SetOwner before IsVisible=true) locks open gates immediately.
    private static bool SyncControl(unit g)
    {
      var t = GetUnitTypeId(g);
      if (t == 0 || GetUnitState(g, UNIT_STATE_LIFE) <= 0.405f)
      {
        return false;
      }

      var abil = AbilityOf(t);
      var isBot = SimpleBot.IsBot(GetOwningPlayer(g));
      var isClosed = AiGraph.ClosedGateTypes.Contains(t);
      if (!isBot)
      {
        var touched = false;
        if (abil != 0)
        {
          if (GetUnitAbilityLevel(g, abil) == 0)
          {
            UnitAddAbility(g, abil);
            touched = true;
          }

          BlzUnitDisableAbility(g, abil, false, false);
        }

        if (touched && !isClosed)
        {
          SyncOpenAnimation(g);
        }

        _tries.Remove(g);
        return false;
      }

      if (!isClosed)
      {
        if (abil != 0 && GetUnitAbilityLevel(g, abil) > 0)
        {
          UnitRemoveAbility(g, abil);
          SyncOpenAnimation(g);
        }

        _tries.Remove(g);
        return false;
      }

      // Closed bot gate (alternate form): keep ability present so ORDER_UNROBOGOBLIN can morph it back to open form.
      if (abil != 0)
      {
        if (GetUnitAbilityLevel(g, abil) == 0)
        {
          UnitAddAbility(g, abil);
        }

        BlzUnitDisableAbility(g, abil, false, false);
      }

      return true;
    }

    // 0.82.0 (I1): re-apply the open gate animation right after stripping/restoring the morph ability.
    private static void SyncOpenAnimation(unit g)
    {
      SetUnitAnimation(g, "death alternate");
      var syncTimer = CreateTimer();
      TimerStart(syncTimer, PostControlAnimDelaySec, false, () =>
      {
        PauseTimer(syncTimer);
        DestroyTimer(syncTimer);
        var cur = GetUnitTypeId(g);
        if (cur != 0 && GetUnitState(g, UNIT_STATE_LIFE) > 0.405f && !AiGraph.ClosedGateTypes.Contains(cur))
        {
          SetUnitAnimation(g, "death alternate");
        }
      });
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
          Forget(g);
          _gates.RemoveAt(i);
          continue;
        }

        if (GetOwningPlayer(g) == p && SyncControl(g))
        {
          Watch(g, 0f);
        }
      }
    }

    // 0.83.1: a gate a script created after the map-start scans (TwilightStart's Elven Gate) -- listed and looked at
    internal static void Track(unit g)
    {
      if (_gateTypes == null || !IsGate(g))
      {
        return;
      }

      Watch(g, 0.5f);
    }

    private static void Forget(unit g)
    {
      _nextTry.Remove(g);
      _tries.Remove(g);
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

      var at = SimpleBot.Clock + delay;
      var idx = _due.IndexOf(u);
      if (idx < 0)
      {
        _due.Add(u);
        _dueAt.Add(at);
      }
      else if (at < _dueAt[idx])
      {
        _dueAt[idx] = at;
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

      // Defer ability toggle out of synchronous EVENT_PLAYER_UNIT_CHANGE_OWNER.
      Watch(u, 0.5f);
    }

    private static void OnUpgraded()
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

      // Defer ability toggle out of synchronous EVENT_PLAYER_UNIT_UPGRADE_FINISH.
      Watch(u, 0.5f);
    }

    private static void ScanAll()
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
            Watch(u, 0.5f);
          }
        }
      }

      DestroyGroup(g);
    }

    private static void Tick()
    {
      var now = SimpleBot.Clock;
      if (!_listed)
      {
        ScanAll();
      }
      else if (!_rescanned && now >= 3f)
      {
        // Catch any gates created dynamically by t=0..2s map-start scripts (e.g. TwilightStart).
        _rescanned = true;
        ScanAll();
      }

      if (now - _lastSweep >= Sweep)
      {
        _lastSweep = now;
        for (var i = _gates.Count - 1; i >= 0; i--)
        {
          var gate = _gates[i];
          if (GetUnitTypeId(gate) == 0)
          {
            Forget(gate);
            _gates.RemoveAt(i); // removed; a dead gate is a new unit of the "dead" type
          }
          else if (SyncControl(gate))
          {
            if (_nextTry.ContainsKey(gate))
            {
              Reclosed++;
            }

            Watch(gate, 0f);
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
        return; // already open (and now ability-stripped), dead, or owned by a human/neutral
      }

      // Rescue() sets owner before unhiding/unpausing; wait briefly without burning a retry.
      if (IsUnitHidden(g) || IsUnitPaused(g))
      {
        Watch(g, 0.5f);
        return;
      }

      if (_nextTry.TryGetValue(g, out var next) && now < next)
      {
        Watch(g, next - now); // try again once the retry time has passed
        return;
      }

      var tries = _tries.TryGetValue(g, out var prev) ? prev : 0;
      if (tries >= MaxRetriesBeforeKill)
      {
        FallbackKills++;
        SimpleBot.Log("gates: " + SimpleBot.FacName(GetOwningPlayer(g)) + " fallback-destroys stuck closed gate "
                      + GetUnitName(g) + " at " + I2S(R2I(GetUnitX(g))) + "," + I2S(R2I(GetUnitY(g))));
        Forget(g);
        KillUnit(g);
        return;
      }

      _tries[g] = tries + 1;
      _nextTry[g] = now + RetryEvery;
      AiDiag.FreezeCheckpoint("op=gate-open gate=" + AiDebug.RawCode(GetUnitTypeId(g)) + " at=" + I2S(R2I(GetUnitX(g))) + "," + I2S(R2I(GetUnitY(g))));
      if (IssueImmediateOrderById(g, MacroTools.Shared.OrderIds.ORDER_UNROBOGOBLIN))
      {
        Orders++;
        SimpleBot.Log("gates: " + SimpleBot.FacName(GetOwningPlayer(g)) + " opens " + GetUnitName(g) + " at "
                      + I2S(R2I(GetUnitX(g))) + "," + I2S(R2I(GetUnitY(g))));
        // Wait 0.5s so the 0.25s ANrg Robo-Goblin morph finishes before SyncControl strips the ability.
        Watch(g, 0.5f);
      }
      else
      {
        Watch(g, RetryEvery);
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
             + " of bots), open orders " + I2S(Orders) + ", closed again " + I2S(Reclosed)
             + (FallbackKills > 0 ? ", fallback kills " + I2S(FallbackKills) : "");
    }
  }
}
