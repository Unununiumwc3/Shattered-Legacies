using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.Ai
{
  // 0.42 (refactor phase 3): route planner on ONE generated graph (AiRouteData, tools/shattered-legacies/ai/gen_routes.py -- map data
  // only). The only target picker since 0.91.0 (-route off and the hand-written frontier graph of 0.41 are deleted).
  // - Edges: walking edges from the generator; closed while the LTrc rock group on them stands (checked every 15 s).
  //   Portal edges: every ACTIVE waygate of the neutral players (WL's own and the AI's portals), every 30 s.
  // - Targets: CPs not held by the bot or an ally (same rules as before: 10-min lock on enemy CPs, uncapturable,
  //   Argus Legion-only before the summon, skip nodes, stuck blacklist) and AREA nodes where an enemy structure stands
  //   (every 15 s) -- harbours, camps, bases without a CP.
  // - Target (0.43): lowest walking cost from the faction's TERRITORY (own + allied nodes) -- neutral CPs count half,
  //   a quest CP on the front 0.3, entering an enemy-held node costs extra. Route: Dijkstra from the AREA the attack
  //   group stands in (region map, 0.42.1). The bot commits to the route and follows it node by node ("planning").
  // - Waypoint: the next node on the route (the engine walks through a waygate on its own).
  internal static class AiRoutes
  {
    private const float EnemyNodePenalty = 2000f;
    internal const float PortalCost = 300f;

    private static bool _ready;
    internal static List<int>[] _adj;      // node -> walking edge indices
    internal static List<int>[] _padj;     // node -> portal edge indices (one-way)
    internal static List<int> _pFrom = new();
    internal static List<int> _pTo = new();
    internal static List<float> _pCost = new();
    internal static List<unit> _pUnit = new();  // 0.44: the waygate of each portal edge (chains click it)
    internal static List<float> _pExitX = new();
    internal static List<float> _pExitY = new();
    internal static bool[] _rockOpen;
    internal static unit[] _areaUnit;      // node * 24 + owner -> one alive structure of that owner near an area node
    internal static int[] _nodeStructMask; // node -> 24-bit player occupancy bitmask (for O(1) EnterCostFast)
    private static float[] _dist;
    private static int[] _prev;
    private static int[] _prevEdge;       // >= 0 walking edge, < 0 portal edge -(i + 1)
    private static bool[] _done;
    private static int[] _heapNode;
    private static float[] _heapKey;
    internal static int _heapN;
    internal static rect _rockRect;
    internal static int _rockCount;

    // last result per bot (diagnostics + orders)
    internal static float[] WpX = new float[AiTheatres.Agents];
    internal static float[] WpY = new float[AiTheatres.Agents];
    private static int[] _lastTarget = new int[AiTheatres.Agents];
    private static int[] _lastWp = new int[AiTheatres.Agents];
    private static int[] _lastHops = new int[AiTheatres.Agents];
    private static float[] _lastCost = new float[AiTheatres.Agents];
    private static bool[] _lastFront = new bool[AiTheatres.Agents];
    private static bool[] _lastQuest = new bool[AiTheatres.Agents];
    internal static int Runs;
    internal static int LastRelax;

    internal static void Ready()
    {
      if (_ready)
      {
        return;
      }

      _ready = true;
      var n = AiRouteData.Nodes;
      _adj = new List<int>[n];
      _padj = new List<int>[n];
      for (var i = 0; i < n; i++)
      {
        _adj[i] = new List<int>();
        _padj[i] = new List<int>();
      }

      for (var e = 0; e < AiRouteData.Edges; e++)
      {
        _adj[AiRouteData.EdgeA[e]].Add(e);
        _adj[AiRouteData.EdgeB[e]].Add(e);
      }

      _rockOpen = new bool[AiRouteData.RockX.Length + 1]; // false = rocks stand (closed) until the first check
      _areaUnit = new unit[n * 24];
      _nodeStructMask = new int[n];
      _dist = new float[n];
      _prev = new int[n];
      _prevEdge = new int[n];
      _done = new bool[n];
      _heapNode = new int[AiRouteData.Edges * 2 + 512];
      _heapKey = new float[AiRouteData.Edges * 2 + 512];
      for (var i = 0; i < AiTheatres.Agents; i++)
      {
        _lastTarget[i] = -1;
        _lastWp[i] = -1;
        _waitNode[i] = -1;
      }
    }

    internal static void Setup()
    {
      AiScheduler.Add("route rocks", 60, 30, AiRouteLive.CheckRocks, true);   // every 15 s
      // 0.44.1: enemy structures per node AREA (region map), 6 players per task, spread over the cycle
      AiScheduler.Add("route structures 1", 60, 34, () => AiRouteLive.CheckStructures(0), true);
      AiScheduler.Add("route structures 2", 60, 38, () => AiRouteLive.CheckStructures(6), true);
      AiScheduler.Add("route structures 3", 60, 42, () => AiRouteLive.CheckStructures(12), true);
      AiScheduler.Add("route structures 4", 60, 46, () => AiRouteLive.CheckStructures(18), true);
      // Chunked creep scan every 30 s across 3 slots (<= 400 Neutral Hostile units per slot).
      AiScheduler.Add("route creeps 1", 120, 50, () => AiRouteLive.CheckCreeps(0), true);
      AiScheduler.Add("route creeps 2", 120, 51, () => AiRouteLive.CheckCreeps(1), true);
      AiScheduler.Add("route creeps 3", 120, 52, () => AiRouteLive.CheckCreeps(2), true);
      // Six consecutive quarter-second slots every 30 seconds so neutral players (P24 & P27) run in separate slots.
      for (var phase = 16; phase <= 21; phase++)
      {
        AiScheduler.Add("route portals " + I2S(phase - 15), 120, phase, AiRouteLive.CheckPortals, true);
      }
    }

    // ---- live edge state ----------------------------------------------------------------------------------

    internal static int _rockType; // 0.46.3: destructable type of the group being counted

    // ---- 0.44.3: creep targets ---------------------------------------------------------------------------------
    // Neutral Hostile (slot 24) units per node AREA (region map), like the structures: one creep to attack and the
    // camp's strength (sum of levels -- bosses often use 0 food). A camp is a target for a bot that holds the CP the
    // area belongs to (an area node's patch: the nearest CP on foot), when the bot's army is strong enough
    // (CreepFoodPerLevel x levels), at any time; invulnerable / hidden creeps are skipped (a boss that becomes
    // attackable through a quest appears by itself). Lower priority than CPs (+CreepCost). Replaces the hand-placed
    // one-shots (AiConfig.OneShots, skipped while Creeps is on). "-creeps off" = 0.44.2.
    internal static bool Creeps = true;
    private const float CreepCost = 3000f;
    private const float ForwardWeight = 0.5f; // 0.47: weight of the walk from the army in a target's score
    internal static int SecondaryPlans;       // 0.47: plans for secondary theatres
    private static float _armyX;     // 0.46.4: where the army (group centre) stands while Plan scores
    private static float _armyY;
    private static bool _armyKnown;

    // 0.46.3: FINISH OFF. A target of a faction that is nearly beaten (at most FinishCps control points left) counts
    // FinishBias of its distance -- dynamic, no per-faction lists. 0.46.2 game: Druids, Frostwolf, Exodar, Stormwind
    // kept a few CPs and units for 50+ minutes while the winners fought each other elsewhere.
    private const float FinishBias = 0.5f;
    internal const int FinishCps = 3;
    internal static int FinishTargets;

    private const float CreepFoodPerLevel = 1.5f;
    internal static unit[] _creep;
    internal static int[] _creepLevel;
    internal static int[] _ownerCp;    // node -> the CP node its area belongs to (itself for CP nodes), -1 = none
    internal static int CreepCamps;

    // the creep to attack at node i for bot p, or null
    private static unit CreepAt(player p, int pid, int i, BotDiag d)
    {
      if (Creeps && AiQuestCreeps.Has(i))
      {
        return QuestCreepAt(pid, i, d); // 0.71.0: an open quest wants these dead -- also outside the bot's CPs
      }

      if (!Creeps || _creep == null || _creep[i] == null || _ownerCp[i] < 0)
      {
        return null;
      }

      var cu = _creep[i];
      if (GetUnitState(cu, UNIT_STATE_LIFE) <= 0.405f || GetOwningPlayer(cu) != Player(24) || IsUnitHidden(cu)
          || BlzIsUnitInvulnerable(cu) || !AiArmy.CanFight(cu))
      {
        return null;
      }

      var cp = SimpleBot.SafeCp(AiRouteData.NodeType[_ownerCp[i]]);
      if (cp == null || cp.Unit == null)
      {
        return null;
      }

      var cpOwner = GetOwningPlayer(cp.Unit);
      var heroOnly = AiState.HeroOnlyFactions.Contains(SimpleBot.FacName(p));
      if (cpOwner != p && !(heroOnly && (IsPlayerAlly(cpOwner, p) || GetPlayerId(cpOwner) >= 24)))
      {
        return null; // normal bots: own CPs only; hero-only bots (I6/N9): allied/neutral CPs too so heroes can level
      }

      if (AiArmy.ArmyFood(pid) < _creepLevel[i] * CreepFoodPerLevel || AiCombat.IsBlacklisted(pid, cu))
      {
        return null;
      }

      d.Neutral++;
      return cu;
    }

    // 0.71.0: the quest creep at node i (AiQuestCreeps, checked alive by QuestNodes this plan); the camp strength
    // check of CreepAt (all creeps of the area, when CheckCreeps has run; braver: FoodPerLevel 1.0 instead of 1.5 --
    // the quest expires) and the stuck blacklist still apply
    private static unit QuestCreepAt(int pid, int i, BotDiag d)
    {
      var cu = AiQuestCreeps.At(i);
      if (cu == null || AiCombat.IsBlacklisted(pid, cu))
      {
        return null;
      }

      if (_creepLevel != null && AiArmy.ArmyFood(pid) < _creepLevel[i] * AiQuestCreeps.FoodPerLevel)
      {
        return null;
      }

      AiQuestCreeps.Candidates++;
      d.Neutral++;
      return cu;
    }

    // a target at node i: a CP / enemy building / leftover (Candidate), else a creep camp
    private static unit NodeTarget(player p, int pid, Faction fac, int i, BotDiag d)
    {
      var c = Candidate(p, pid, fac, i, d);
      return c ?? CreepAt(p, pid, i, d);
    }

    private static bool IsCreep(unit u) => GetOwningPlayer(u) == Player(24) && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
                                           && SimpleBot.SafeCp(GetUnitTypeId(u)) == null;

    internal static List<unit> _portalCandidates = new();
    internal static int _nextPortalOwner;

    // 0.48: who may use portal edge pe -- everyone (neutral / bot pseudo-portals) or the owner and its allies
    internal static List<int> _pOwner = new();

    // 0.50.1: a unit on a mission (hero visit, Ragnaros, stranded hero) walks to (x, y) the way the army does -- along
    // the route graph, so it takes ferries and portals. A plain move order cannot cross the sea: 0.50.0 removed the AI
    // ship waygates, and Maiev ("Vault of the Wardens") stood at the coast. Falls back to the plain move.
    internal static void ForceReplan(int slot)
    {
      if (slot >= 0 && slot < _planAt.Length)
      {
        _planAt[slot] = -1000f;
      }
    }

    internal static void MoveVia(unit u, float x, float y)
    {
      if (u == null || AiFerries.InTransit(u) || SimpleBot.SkipHero(GetOwningPlayer(u), u))
      {
        return; // at sea or manual hero
      }

      if (!AiRouteChains.Chain(GetOwningPlayer(u), u, x, y) && !AiRouteChains.LastChainUnreachable)
      {
        AiDiag.Point(u, "move", x, y);
      }
    }

    // 0.50: the route node whose area holds (x, y) (or the nearest on the same land)
    internal static int NodeAt(float x, float y) => StartNode(x, y);

    // 0.47: WALKING COMPONENTS (theatres): nodes joined by open walking edges (live rock state), no portals. Rebuilt
    // when a rock group opens (CheckRocks).
    internal static int[] _comp;
    internal static bool _compDirty = true;

    internal static int NavalSkipped; // 0.46.1: waygate checks skipped because an end is on water (ships only)

    internal static int PortalEdges => _pFrom.Count;

    // ---- planning -----------------------------------------------------------------------------------------
    // 0.42.1: a bot COMMITS to a route and follows it node by node (never backwards). It plans again only when the
    // target is no longer valid, the group stands in an area that is not on the route, or every ReplanEvery seconds
    // (and then switches only to a target that costs less than half). 0.42 planned every service from the node
    // nearest in a straight line: groups ran back and forth, across the closed Thandol bridge and over mountains.

    private const float ReplanEvery = 30f;
    // 0.48.4: COMMIT -- a periodic re-plan keeps the current (still valid) target when the new best one is FARTHER from
    // the group on foot. 0.48.3 Druids: 1500 before Northern Ashenvale the 30-s re-plan chose Felwood (its territory
    // distance was cheaper) -- the group turned north, took Felwood, then walked back to Northern Ashenvale.
    internal static int CommitMode = AiAb.OnAll;
    internal static int CommitKept;
    internal static int[] CommitKeptBy = new int[24];
    private static string[] _why = new string[AiTheatres.Agents]; // 0.48.4: why the last plan changed the target
    internal static int KeptOnNull;  // 0.46: re-plan found nothing, valid target kept (was: old picker)
    internal static int NullNoRoute; // 0.46: Pick returned null -- nothing reachable / no candidate
    internal static int NullNoStart; // 0.46: Pick returned null -- the group stands on no node area
    private const float LeftoverCost = 2500f; // 0.44.1: score of an enemy building left in an own node's area
    private const float QuestBias = 0.3f;   // a CP of an open quest objective counts this much of its cost
    private const float WaypointReach = 8000f; // 0.43.1: order to the farthest route node within this distance
    private const float DetourFactor = 1.35f;  // 0.43.2: ... reachable without a detour (route cost vs straight line)
    private const float DetourSlack = 2000f;
    internal static List<int>[] _path = new List<int>[AiTheatres.Agents];
    private static List<float>[] _pathCost = new List<float>[AiTheatres.Agents]; // 0.43.2: walking cost from the group, per route node
    private static int[] _step = new int[AiTheatres.Agents];
    private static float[] _planAt = new float[AiTheatres.Agents];
    private static HashSet<int> _questNodes = new();

    // Target for bot p; (sx, sy) = where its attack group (or army) stands. Null = nothing reachable (the caller holds
    // where the army stands; 0.91.0: the old frontier picker is deleted). Sets WpX/WpY[AiTheatres.S(pid)] (-1/-1 = go straight to the target).
    internal static unit Pick(player p, int pid, Faction fac, float sx, float sy, BotDiag d)
    {
      Ready();
      d.EdgeSet = "route";
      var here = StartNode(sx, sy);
      if (here < 0)
      {
        NullNoStart++;
        return null;
      }

      _armyX = sx; // 0.46.4: creep / leftover targets are scored from here (Score)
      _armyY = sy;
      _armyKnown = true;

      var t = _lastTarget[AiTheatres.S(pid)];
      var tu = t >= 0 ? NodeTarget(p, pid, fac, t, d) : null;
      // 0.43.1: plan again only when the target is gone or every ReplanEvery seconds. 0.42.1/0.43.0 also planned
      // whenever the group stood in an area that is not on the route -- which happens all the time while walking
      // past other nodes (~1 plan per bot every 13 s, new routes, back and forth).
      var path = _path[AiTheatres.S(pid)];
      if (tu == null || path == null || SimpleBot.Clock - _planAt[AiTheatres.S(pid)] >= ReplanEvery)
      {
        var planned = Plan(p, pid, fac, here, t, tu, d);
        if (planned == null && tu != null && path != null && AiRouteChains.ReachableNodes(p, here, t))
        {
          // 0.46: the periodic re-plan found nothing reachable from where the group stands -- keep the target that is
          // still valid AND reachable under current pier/portal access (0.85.7 N86c).
          KeptOnNull++;
          _planAt[AiTheatres.S(pid)] = SimpleBot.Clock;
        }
        else if (planned == null)
        {
          NullNoRoute++;
          _lastTarget[AiTheatres.S(pid)] = -1;
          _path[AiTheatres.S(pid)] = null;
          return null;
        }
        else
        {
          // 0.48.4: first = no target before, gone = the old one was taken / died / unreachable, switch = the re-plan
          // found a better one (stay = kept; not logged, the target did not change)
          _why[AiTheatres.S(pid)] = tu == null ? (t >= 0 ? "gone" : "first") : (planned != tu ? "switch" : "stay");
          tu = planned;
        }

        path = _path[AiTheatres.S(pid)];
      }

      // 0.43.1: the order goes to the FARTHEST node on the route within WaypointReach of the group (a CP before an
      // area node), never to one behind the last. The point moves ahead while the units still walk -- 0.42.1/0.43.0
      // ordered to the next node, units stopped there and waited until the group's centre came within 1200
      // ("stop go stop go", ~950 waypoint orders/min).
      // 0.43.2: ... and only a node the units can walk to WITHOUT a big detour: its route cost from where the group
      // is may be at most DetourFactor x the straight line + DetourSlack. 0.43.1 chose Arathi Highlands from the other
      // side of the closed Thandol bridge (close in a line, far on foot): the units stood at the bridge.
      var last = path.Count - 1;
      var costs = _pathCost[AiTheatres.S(pid)];
      var h = path.IndexOf(here);
      var baseIdx = h > _step[AiTheatres.S(pid)] - 1 ? h : _step[AiTheatres.S(pid)] - 1;
      var baseCost = costs != null && baseIdx >= 0 && baseIdx < costs.Count ? costs[baseIdx] : 0f;
      var pick = -1;
      var pickCp = -1;
      for (var k = last; k >= _step[AiTheatres.S(pid)] && k >= 0; k--)
      {
        if (!Near(path[k], sx, sy, WaypointReach))
        {
          continue;
        }

        if (costs != null && k < costs.Count && k > _step[AiTheatres.S(pid)]
            && costs[k] - baseCost > DetourFactor * Dist(AiRouteData.NodeX[path[k]], AiRouteData.NodeY[path[k]], sx, sy)
               + DetourSlack)
        {
          continue;
        }

        if (pick < 0)
        {
          pick = k;
        }

        if (AiRouteData.NodeType[path[k]] != 0)
        {
          pickCp = k;
          break;
        }
      }

      if (pick != last && pickCp >= 0 && pick - pickCp <= 2)
      {
        pick = pickCp; // a CP is a better gathering point than an area node, if it is at most 2 nodes back
      }

      if (pick > _step[AiTheatres.S(pid)])
      {
        _step[AiTheatres.S(pid)] = pick;
      }

      if (_step[AiTheatres.S(pid)] > last)
      {
        _step[AiTheatres.S(pid)] = last;
      }

      var wp = path[_step[AiTheatres.S(pid)]];
      _lastWp[AiTheatres.S(pid)] = wp;
      _lastHops[AiTheatres.S(pid)] = last - _step[AiTheatres.S(pid)];
      if (wp == path[path.Count - 1])
      {
        WpX[AiTheatres.S(pid)] = -1f;
        WpY[AiTheatres.S(pid)] = -1f;
      }
      else
      {
        WpX[AiTheatres.S(pid)] = AiRouteData.NodeX[wp];
        WpY[AiTheatres.S(pid)] = AiRouteData.NodeY[wp];
      }

      UpdateGather(p, pid, path);
      return tu;
    }

    // ---- 0.45.0: gather points (waves) -- DESIGN.md bot 0, step 2 -----------------------------------------
    // A route longer than GatherHops nodes ends first at the LAST OWN NODE before the frontier: the attack group
    // waits there until GatherShare of its food has arrived (within GatherRadius) or GatherMax seconds passed, then
    // it gets the chain to the target. Short routes go without waiting. Decided once per target. "-gather off" = 0.44.
    internal static int GatherMode = AiAb.Off; // 0.46.2 A/B per phase (80 min): no difference in any phase -> off
    internal static float GatherTimeoutShare;  // 0.46: sum of the arrived shares at timeouts (diagnostics)
    private const int GatherHops = 5;
    private const float GatherMax = 60f;
    private const float GatherRadius = 1500f;
    private const float GatherShare = 0.8f;
    private static int[] _gatherFor = new int[AiTheatres.Agents];     // target node the decision belongs to (-1 = none yet)
    private static int[] _gatherNode = new int[AiTheatres.Agents];    // -1 = no gathering for this target
    private static float[] _gatherStart = new float[AiTheatres.Agents];
    private static bool[] _gatherInit = new bool[AiTheatres.Agents];
    internal static int GatherStarted;
    internal static int GatherAssembled;
    internal static int GatherTimeout;

    private static void UpdateGather(player p, int pid, List<int> path)
    {
      if (pid < 0 || pid >= 24)
      {
        return;
      }

      if (!_gatherInit[AiTheatres.S(pid)])
      {
        _gatherInit[AiTheatres.S(pid)] = true;
        _gatherFor[AiTheatres.S(pid)] = -1;
        _gatherNode[AiTheatres.S(pid)] = -1;
      }

      var target = path[path.Count - 1];
      if (_gatherFor[AiTheatres.S(pid)] != target)
      {
        _gatherFor[AiTheatres.S(pid)] = target;
        var gatherOn = AiAb.For(GatherMode, pid, AiAb.BitGather);
        _gatherNode[AiTheatres.S(pid)] = gatherOn && path.Count - 1 > GatherHops ? GatherNodeOn(p, pid, path) : -1;
        _gatherStart[AiTheatres.S(pid)] = SimpleBot.Clock;
        if (_gatherNode[AiTheatres.S(pid)] >= 0)
        {
          GatherStarted++;
        }

        return;
      }

      var gn = _gatherNode[AiTheatres.S(pid)];
      if (gn < 0)
      {
        return;
      }

      if (!AiAb.For(GatherMode, pid, AiAb.BitGather))
      {
        _gatherNode[AiTheatres.S(pid)] = -1;
        return;
      }

      if (AiArmy.GroupAssembled(pid, AiRouteData.NodeX[gn], AiRouteData.NodeY[gn], GatherRadius, GatherShare))
      {
        _gatherNode[AiTheatres.S(pid)] = -1;
        GatherAssembled++;
      }
      else if (SimpleBot.Clock - _gatherStart[AiTheatres.S(pid)] >= GatherMax)
      {
        _gatherNode[AiTheatres.S(pid)] = -1;
        GatherTimeout++;
        GatherTimeoutShare += AiArmy.LastShare; // computed by GroupAssembled just above
      }
    }

    // the last own node on the path before the first node that is not the bot's -- not the group's own start node
    private static int GatherNodeOn(player p, int pid, List<int> path)
    {
      for (var j = 1; j < path.Count; j++)
      {
        if (!IsOwnNode(p, pid, path[j]))
        {
          return j - 1 >= 1 ? path[j - 1] : -1;
        }
      }

      return -1;
    }

    // true while the bot's attack group should go to its gather point (x, y) instead of the target
    internal static bool Gathering(int pid, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      if (pid < 0 || pid >= 24 || !_gatherInit[AiTheatres.S(pid)] || _gatherNode[AiTheatres.S(pid)] < 0)
      {
        return false;
      }

      x = AiRouteData.NodeX[_gatherNode[AiTheatres.S(pid)]];
      y = AiRouteData.NodeY[_gatherNode[AiTheatres.S(pid)]];
      return true;
    }

    // "-gather on" / "-gather off"
    internal static void OnGatherCommand()
    {
      var m = AiAb.Parse(GetEventPlayerChatString(), "-gather");
      if (m >= 0)
      {
        GatherMode = m;
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8,
        "gather points (routes > 5 nodes wait at the last own node: 80 % of the group or 60 s): "
        + AiAb.Name(GatherMode) + " [slots" + AiAb.Slots(GatherMode, AiAb.BitGather)
        + "]  -- -gather on|off|ab|ab2");
    }

    // 0.48.4: "-commit on|off|ab|ab2"
    internal static void OnCommitCommand()
    {
      var m = AiAb.Parse(GetEventPlayerChatString(), "-commit");
      if (m >= 0)
      {
        CommitMode = m;
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8,
        "commit (a re-plan keeps the valid target when the new one is farther from the group): " + AiAb.Name(CommitMode)
        + " [slots" + AiAb.Slots(CommitMode, AiAb.BitCommit) + "]  -- -commit on|off|ab|ab2");
    }

    internal static string Why(int pid)
    {
      var w = pid >= 0 && pid < 24 ? _why[AiTheatres.S(pid)] : null;
      return w != null ? w : "-";
    }

    // 0.43: the TARGET is chosen by distance from the faction's TERRITORY (Dijkstra from all own and allied nodes at
    // once, plus area nodes where its own buildings stand) -- natural expansion: neutral CPs in the own area first,
    // then the front. 0.42 measured from the attack group: once a group had marched off, the neutral CPs at home were
    // "far" and the enemy ahead "near" (Druids). The ROUTE is still planned from where the group stands.
    private static float[] _score;
    private static bool[] _source;
    private static bool[] _front;

    private static unit Plan(player p, int pid, Faction fac, int here, int cur, unit curUnit, BotDiag d)
    {
      QuestNodes(fac);
      if (AiTheatres.Secondary)
      {
        SecondaryPlans++;
      }

      if (_score == null)
      {
        _score = new float[AiRouteData.Nodes];
        _source = new bool[AiRouteData.Nodes];
        _front = new bool[AiRouteData.Nodes];
      }

      // 1) distance from the territory: score every candidate
      var sources = 0;
      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        _source[i] = IsOwnNode(p, pid, i) && (!AiTheatres.Secondary || AiTheatres.Allowed(AiRouteLive.CompOfNode(i)));
        if (_source[i])
        {
          sources++;
        }
      }

      if (sources == 0)
      {
        _source[here] = true; // no territory left: from where the group stands
      }

      Dijkstra(p, -1);
      unit[] cands = null;
      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        _score[i] = -1f;
        _front[i] = false;
        if (!_done[i])
        {
          continue; // 0.44.1: own nodes too -- leftover enemy buildings in their area (Leftover)
        }

        if (!AiTheatres.Allowed(AiRouteLive.CompOfNode(i)))
        {
          continue; // 0.47: another theatre's front (main) or outside this theatre (secondary)
        }

        var cand = i == cur ? curUnit : NodeTarget(p, pid, fac, i, d);
        if (cand == null)
        {
          continue;
        }

        if (cands == null)
        {
          cands = new unit[AiRouteData.Nodes];
        }

        cands[i] = cand;
        _front[i] = _prev[i] >= 0 && _source[_prev[i]];
        _score[i] = Score(i, cand);
      }

      if (cands != null)
      {
        AiHomeFirst.Filter(pid, d, _score, _questNodes, _armyX, _armyY, _armyKnown); // 0.71.0: opening, home first
      }

      if (cands == null)
      {
        NullNoCandidate++; // 0.48.1: nothing to attack on the allowed lands
        return null;
      }

      // 2) the route from where the group stands: the best-scored candidate it can reach
      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        _source[i] = false;
      }

      _source[here] = true;
      Dijkstra(p, -1);
      var best = -1;
      var curOk = false;
      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        if (_score[i] < 0f || !_done[i])
        {
          continue;
        }

        if (i == cur)
        {
          curOk = true;
        }

        // 0.47: ONLY FORWARD -- a target also costs the walk from where the army stands (ForwardWeight of it). The
        // territory distance alone let any point of a long border win: the army turned back to a CP behind it
        // whenever its target fell (North Alliance, Kul Tiras, Druids -- 0.46 games).
        _score[i] = _score[i] + ForwardWeight * _dist[i];
        if (best < 0 || _score[i] < _score[best])
        {
          best = i;
        }
      }

      if (best < 0)
      {
        NullFromGroup++; // 0.48.1: candidates exist, none reachable from where the group stands
        return null;
      }

      if (curOk && best != cur && _score[best] >= _score[cur] * SimpleBot.StickySwitch)
      {
        d.Sticky++;
        best = cur;
      }
      else if (curOk && best != cur && pid >= 0 && pid < 24 && AiAb.For(CommitMode, pid, AiAb.BitCommit)
               && _dist[best] > _dist[cur])
      {
        CommitKept++; // 0.48.4: never turn away from a valid target for one that is farther on foot
        CommitKeptBy[pid] = CommitKeptBy[pid] + 1;
        best = cur;
      }

      if (cur >= 0 && curUnit == null && OrdinaryExpansion(best, cands[best]))
      {
        best = NextExpansion(pid, here, best, cands);
      }

      var path = new List<int>();
      var n = best;
      while (n >= 0 && path.Count <= AiRouteData.Nodes)
      {
        path.Add(n);
        if (n == here)
        {
          break;
        }

        n = _prev[n];
      }

      path.Reverse();
      var costs = new List<float>();
      for (var k = 0; k < path.Count; k++)
      {
        costs.Add(_dist[path[k]]);
      }

      _path[AiTheatres.S(pid)] = path;
      _pathCost[AiTheatres.S(pid)] = costs;
      _step[AiTheatres.S(pid)] = path.Count > 1 ? 1 : 0;
      _planAt[AiTheatres.S(pid)] = SimpleBot.Clock;
      _lastTarget[AiTheatres.S(pid)] = best;
      _lastCost[AiTheatres.S(pid)] = _score[best];
      _lastFront[AiTheatres.S(pid)] = _front[best];
      _lastQuest[AiTheatres.S(pid)] = _questNodes.Contains(best);
      if (AiQuestCreeps.Has(best) && cands[best] == AiQuestCreeps.At(best))
      {
        AiQuestCreeps.Picked(pid, cands[best]);
      }

      return cands[best];
    }

    private static bool OrdinaryExpansion(int node, unit target)
    {
      return target != null && AiRouteData.NodeType[node] != 0 && GetUnitTypeId(target) == AiRouteData.NodeType[node]
          && IsNeutral(target) && !_questNodes.Contains(node);
    }

    private static int FirstHop(int here, int node)
    {
      var guard = 0;
      while (_prev[node] >= 0 && _prev[node] != here && guard <= AiRouteData.Nodes)
      {
        node = _prev[node];
        guard++;
      }
      return node;
    }

    // After a capture, compare nearby strategic alternatives using the already computed army routes.
    // Retracing the last walking edge costs at most 600 extra. A substantially shorter return still wins.
    private static int NextExpansion(int pid, int here, int original, unit[] candidates)
    {
      var previous = _path[AiTheatres.S(pid)];
      var at = previous == null ? -1 : previous.IndexOf(here);
      var back = at > 0 ? previous[at - 1] : -1;
      var ceiling = _score[original] * 1.25f + 400f;
      var best = -1;
      var second = -1;
      var bestCost = 0f;
      var secondCost = 0f;
      for (var i = 0; i < candidates.Length; i++)
      {
        if (!_done[i] || _score[i] < 0f || _score[i] > ceiling || !OrdinaryExpansion(i, candidates[i]))
        {
          continue;
        }
        var hop = FirstHop(here, i);
        var cost = _dist[i] + (hop == back && _prevEdge[hop] >= 0 ? 600f : 0f);
        if (best < 0 || cost < bestCost || (cost == bestCost && _score[i] < _score[best]))
        {
          second = best;
          secondCost = bestCost;
          best = i;
          bestCost = cost;
        }
        else if (second < 0 || cost < secondCost)
        {
          second = i;
          secondCost = cost;
        }
      }
      if (second >= 0)
      {
        SimpleBot.Log("expansion " + SimpleBot.FacName(Player(pid)) + " from " + I2S(here)
          + " node/hop/cost " + I2S(best) + "/" + I2S(FirstHop(here, best)) + "/" + I2S(R2I(bestCost))
          + " runner " + I2S(second) + "/" + I2S(FirstHop(here, second)) + "/" + I2S(R2I(secondCost)));
      }
      return best >= 0 ? best : original;
    }

    // own territory: CPs held by p, area nodes where p has a structure. 0.43.1: NOT the allies' -- with them every bot
    // of a team computed the same front (the team's cheapest) and the whole team marched there as one ball (Druids,
    // Ahn'Qiraj and the Sentinels from Kalimdor to Arathi Highlands, 9 hops).
    internal static bool IsOwnNode(player p, int pid, int i)
    {
      var t = AiRouteData.NodeType[i];
      if (t != 0)
      {
        var cp = SimpleBot.SafeCp(t);
        return cp != null && cp.Unit != null && GetOwningPlayer(cp.Unit) == p;
      }

      var s = _areaUnit[i * 24 + pid];
      return s != null && GetUnitState(s, UNIT_STATE_LIFE) > 0.405f;
    }

    private static float Score(int i, unit cand)
    {
      var s = _dist[i];
      if (IsCreep(cand) || _source[i])
      {
        // 0.46.4: ONLY FORWARD -- creep camps and leftovers inside the own land are measured from where the army
        // stands, not from the territory: a camp at home looked cheap while the army fought far ahead (Druids went
        // back from the Broken Isles, 0.46.3). The straight line from the army is a lower bound of the walk.
        var gx = GetUnitX(cand) - _armyX;
        var gy = GetUnitY(cand) - _armyY;
        var fromArmy = SquareRoot(gx * gx + gy * gy);
        if (_armyKnown && fromArmy > s)
        {
          s = fromArmy;
        }

        if (IsCreep(cand) && AiQuestCreeps.Has(i))
        {
          return s * AiQuestCreeps.Bias; // 0.71.0: quest creeps -- no CreepCost, ahead of other camps and far CPs
        }

        return s + (IsCreep(cand) ? CreepCost : LeftoverCost); // 0.44.3 / 0.44.1
      }

      if (IsNeutral(cand))
      {
        s *= SimpleBot.NeutralBias;
      }
      else if (AiRouteLive.FinishOff(cand))
      {
        s *= FinishBias; // 0.46.3: finish off a beaten faction (maintainer: crippled factions lived for ever)
      }

      if (_questNodes.Contains(i) && _front[i])
      {
        s *= QuestBias; // 0.43: only on the front -- a far quest CP waits until the territory reaches it
      }

      return s;
    }

    // CP nodes where an open objective of the faction's open quests lies (Objective.Position; any objective type)
    private static void QuestNodes(Faction fac)
    {
      _questNodes.Clear();
      AiQuestCreeps.Clear(); // 0.71.0: quest creeps of this faction, refreshed with the quest CPs
      var quests = fac.GetAllQuests();
      for (var q = 0; q < quests.Count; q++)
      {
        var qd = quests[q];
        if (qd.Progress != QuestProgress.Incomplete && qd.Progress != QuestProgress.Undiscovered)
        {
          continue;
        }

        var objs = qd.Objectives;
        for (var k = 0; k < objs.Count; k++)
        {
          AiQuestCreeps.Note(objs[k]); // 0.71.0: creeps the objective wants dead (multi-area ones have no Position)
          var pos = objs[k].Position;
          if (objs[k].Progress == QuestProgress.Complete || pos == null)
          {
            continue;
          }

          var node = Region(pos.X, pos.Y);
          if (node >= 0 && AiRouteData.NodeType[node] != 0 && Near(node, pos.X, pos.Y, 800f))
          {
            _questNodes.Add(node);
          }
        }
      }

      AiQuestCreeps.Done();
    }

    private static bool Near(int node, float x, float y, float r)
    {
      var dx = AiRouteData.NodeX[node] - x;
      var dy = AiRouteData.NodeY[node] - y;
      return dx * dx + dy * dy <= r * r;
    }

    // the area (node) the point stands in; the straight-line nearest node on the same landmass where the region map
    // has no walkable ground
    internal static int StartNode(float x, float y)
    {
      var r = Region(x, y);
      return r >= 0 ? r : NearestSameLand(x, y);
    }

    internal static int Region(float x, float y)
    {
      var col = (int)((x - AiRouteData.RegionMinX) / AiRouteData.RegionCell);
      var row = (int)((y - AiRouteData.RegionMinY) / AiRouteData.RegionCell);
      if (col < 0 || col >= AiRouteData.RegionW || row < 0 || row >= AiRouteData.RegionH)
      {
        return -1;
      }

      var i = (row * AiRouteData.RegionW + col) * 2;
      var a = AiRouteData.Regions[i];
      if (a == '.')
      {
        return -1;
      }

      var v = Letter(a) * 52 + Letter(AiRouteData.Regions[i + 1]);
      return v < AiRouteData.Nodes ? v : -1;
    }

    private static int Letter(char c) => c <= 'Z' ? c - 'A' : c - 'a' + 26;

    // 0.42.1: can a unit at (ux, uy) walk to (x, y) without a closed edge -- same area, or neighbouring areas joined
    // by an open walking edge? Unknown ground counts as reachable (the old behaviour). Used by the defence scan: enemies
    // across the closed Thandol bridge no longer pull an army to the bank.
    internal static bool Reachable(float x, float y, float ux, float uy)
    {
      Ready();
      var a = Region(x, y);
      var b = Region(ux, uy);
      if (a < 0 || b < 0 || a == b)
      {
        return true;
      }

      var adj = _adj[a];
      for (var k = 0; k < adj.Count; k++)
      {
        var e = adj[k];
        if ((AiRouteData.EdgeA[e] == b || AiRouteData.EdgeB[e] == b)
            && (AiRouteData.EdgeRocks[e] < 0 || _rockOpen[AiRouteData.EdgeRocks[e]]))
        {
          return true;
        }
      }

      return false;
    }

    // the unit to attack at node i, or null when node i is no target for p
    private static unit Candidate(player p, int pid, Faction fac, int i, BotDiag d)
    {
      var t = AiRouteData.NodeType[i];
      if (t == 0)
      {
        var s = EnemyStructure(p, i);
        if (s == null)
        {
          return null;
        }

        if (SimpleBot.Clock < 600f)
        {
          d.Locked++;
          return null;
        }

        if (AiCombat.IsBlacklisted(pid, s))
        {
          d.Stuck++;
          return null;
        }

        d.Enemy++;
        return s;
      }

      var cp = SimpleBot.SafeCp(t);
      if (cp == null || cp.Unit == null)
      {
        d.NoCp++;
        return null;
      }

      var cu = cp.Unit;
      if (GetOwningPlayer(cu) == p || IsUnitAlly(cu, p))
      {
        return Leftover(p, pid, i, d); // 0.44.1: our CP -- enemy buildings left in its area?
      }

      if (fac.Name != "Legion" && !SimpleBot.GateOpen("legion") && !SimpleBot.GateOpen("tombportal") // 0.49: or the Tomb
          && AiGraph.ArgusNodes.Contains(t))
      {
        d.Skipped++;
        return null;
      }

      if (AiGraph.SkipNodes.Contains(t))
      {
        d.Skipped++;
        return null;
      }

      if (SimpleBot.IsUncapturable(cu))
      {
        d.Invuln++;
        return null;
      }

      var enemy = SimpleBot.IsEnemyCp(cu, p);
      if (SimpleBot.Clock < 600f && enemy)
      {
        d.Locked++;
        return null;
      }

      if (AiCombat.IsBlacklisted(pid, cu))
      {
        d.Stuck++;
        return null;
      }

      if (enemy)
      {
        d.Enemy++;
      }
      else
      {
        d.Neutral++;
      }

      return cu;
    }

    // an enemy structure left in the area of a node the bot or an ally already holds (after the 10-min lock)
    private static unit Leftover(player p, int pid, int i, BotDiag d)
    {
      if (SimpleBot.Clock < 600f)
      {
        return null;
      }

      var s = EnemyStructure(p, i);
      if (s == null || AiCombat.IsBlacklisted(pid, s))
      {
        return null;
      }

      d.Enemy++;
      return s;
    }

    private static bool IsNeutral(unit tu)
    {
      return GetPlayerId(GetOwningPlayer(tu)) >= 24;
    }

    // an enemy structure that can be attacked (alive, visible, not invulnerable) near area node i
    private static unit EnemyStructure(player p, int i)
    {
      for (var k = 0; k < 24; k++)
      {
        var s = _areaUnit[i * 24 + k];
        if (s != null && IsPlayerEnemy(Player(k), p) && GetUnitState(s, UNIT_STATE_LIFE) > 0.405f
            && GetOwningPlayer(s) == Player(k) && !IsUnitHidden(s) && !BlzIsUnitInvulnerable(s))
        {
          return s;
        }
      }

      return null;
    }

    // Precompute 24-bit mask of players that are enemies of p (24 native calls once per RefreshEntryCosts).
    internal static int EnemyMask(player p)
    {
      var mask = 0;
      if (p == null)
      {
        return mask;
      }

      for (var k = 0; k < 24; k++)
      {
        if (IsPlayerEnemy(Player(k), p))
        {
          mask += 1 << k;
        }
      }

      return mask;
    }

    // O(1) entry cost for RefreshEntryCosts: uses _nodeStructMask for non-CP nodes (0 native calls per waypoint/area node).
    internal static float EnterCostFast(player p, int enemyMask, int i)
    {
      var t = AiRouteData.NodeType[i];
      if (t == 0)
      {
        return _nodeStructMask != null && (_nodeStructMask[i] & enemyMask) != 0 ? EnemyNodePenalty : 0f;
      }

      var cp = SimpleBot.SafeCp(t);
      return cp != null && cp.Unit != null && SimpleBot.IsEnemyCp(cp.Unit, p) ? EnemyNodePenalty : 0f;
    }

    // a node held by an enemy of p costs extra to walk through (fights on the way)
    internal static float EnterCost(player p, int i)
    {
      var t = AiRouteData.NodeType[i];
      if (t == 0)
      {
        return EnemyStructure(p, i) != null ? EnemyNodePenalty : 0f;
      }

      var cp = SimpleBot.SafeCp(t);
      return cp != null && cp.Unit != null && SimpleBot.IsEnemyCp(cp.Unit, p) ? EnemyNodePenalty : 0f;
    }

    // start < 0: from every node marked in _source (multi-source)
    private static void Dijkstra(player p, int start)
    {
      Runs++;
      AiRouteChains.RefreshEntryCosts(p);
      var access = AiRouteChains.AccessFor(p);
      var pid = p == null ? 28 : GetPlayerId(p);
      var entryCosts = _entryCosts[pid];
      var relax = 0;
      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        _dist[i] = -1f;
        _prev[i] = -1;
        _prevEdge[i] = 0;
        _done[i] = false;
      }

      _heapN = 0;
      if (start >= 0)
      {
        _dist[start] = 0f;
        Push(start, 0f);
      }
      else
      {
        for (var i = 0; i < AiRouteData.Nodes; i++)
        {
          if (_source[i])
          {
            _dist[i] = 0f;
            Push(i, 0f);
          }
        }
      }
      while (_heapN > 0)
      {
        var u = Pop();
        if (_done[u])
        {
          continue;
        }

        _done[u] = true;
        var du = _dist[u];
        var adj = _adj[u];
        for (var k = 0; k < adj.Count; k++)
        {
          var e = adj[k];
          var rock = AiRouteData.EdgeRocks[e];
          if (rock >= 0 && !_rockOpen[rock])
          {
            continue;
          }

          var v = AiRouteData.EdgeA[e] == u ? AiRouteData.EdgeB[e] : AiRouteData.EdgeA[e];
          relax++;
          Relax(entryCosts, u, v, du + AiRouteData.EdgeCost[e], e);
        }

        var padj = _padj[u];
        for (var k = 0; k < padj.Count && !AiTheatres.Secondary; k++) // 0.47: a secondary theatre stays on its land
        {
          var pe = padj[k];
          if (access == null || pe >= access.Length || !access[pe])
          {
            continue; // 0.48: another player's waygate (uses per-tick cached portal access snapshot)
          }

          relax++;
          Relax(entryCosts, u, _pTo[pe], du + _pCost[pe], -(pe + 1));
        }
      }

      LastRelax = relax;
      SimpleBot.WaveOps += relax;
    }

    private static void Relax(float[] entryCosts, int u, int v, float nd, int edge)
    {
      if (_done[v])
      {
        return;
      }

      nd += entryCosts[v];
      if (_dist[v] < 0f || nd < _dist[v])
      {
        _dist[v] = nd;
        _prev[v] = u;
        _prevEdge[v] = edge;
        Push(v, nd);
      }
    }

    internal static bool HasWaypoint(int pid) => WpX[AiTheatres.S(pid)] != -1f || WpY[AiTheatres.S(pid)] != -1f;

    // ---- 0.44: movement chains --------------------------------------------------------------------------------
    // Every army order becomes a CHAIN: queued attack-moves along the route from the unit's own area -- like a player
    // shift-clicking attack-move B, C, D. Each unit follows the graph node by node on its own (no waiting for the
    // group, no "advance" orders) and fights what it meets. A waygate on the route: attack-move to a point in front of
    // it, then a queued right-click ON the waygate (walk in), then onward from the exit. Never an attack-move onto the
    // waygate itself: a unit teleported by it would then walk all the way back to "click" it.
    // At most ChainMax points; a unit that used them up stands idle away from its target and gets the next chain at
    // the heartbeat. "-chain off" = 0.43 (one order to the target, the engine finds the way).

    internal static bool Chains = true;
    internal const int ChainMax = 14;
    internal const float GateApproach = 400f;
    internal const int OrderAttack = 851983;
    internal const int OrderSmart = 851971;
    internal static int ChainsIssued;
    internal static int ChainPoints;
    internal static int ChainFallback;

    // 0.44.1: ONE backward route tree per destination (Dijkstra from the destination over reversed edges): every unit
    // heading there reads its way from it. 0.44.0 planned from each unit's own area and kept only the last result --
    // a group spread over several areas recomputed again and again (9261 plans in 25 min, 34860 ops in one slot).
    // 0.44.2: TreeSlots trees kept at once (flat arrays, slot s at offset s * Nodes). One tree only (0.44.1) was
    // recomputed whenever the loop alternated between destinations -- the attack group's target and the rest's
    // staging CP: up to 78318 ops in one slot in the 9.5-hour game.
    internal const int TreeSlots = 64;
    internal static int _costVersion = 1;
    internal static int _cpVersion = 1;
    internal static int _pierCpVersion = 1;
    internal static int _portalVersion = 1;
    internal static float[] _rdist;
    internal static int[] _rnext;      // next node toward the destination
    internal static int[] _rnextEdge;  // edge used for that step: >= 0 walking edge, < 0 portal edge -(i + 1)
    internal static bool[] _rdone;
    internal static List<int>[] _padjIn; // node -> portal edges ENDING there (for the backward search)
    internal static int[] _treeTo = new int[TreeSlots];
    internal static player[] _treePlayer = new player[TreeSlots];
    internal static bool[][] _treeAccess = new bool[TreeSlots][];
    internal static float[][] _entryCosts = new float[29][];
    internal static float[] _costAt = new float[29];
    internal static int _treeNext;
    internal static int _tb;           // offset of the slot in use
    internal static int Trees;

    // 0.46: SPREAD chain points (test, not a certain gain). Units sent to the same point compete for it -- crowds at
    // nodes and bridges. An intermediate node point gets a per-unit offset: one of 8 directions (from the unit's
    // handle id, the same on every client) at SpreadRadius, or half of it, if walkable; else the node itself. The final
    // target and portal approach points are never moved. "-spread on|off|ab|ab2" (default ab, bit 2).
    // 0.46.2 A/B per phase: MORE stalled from 50 min on (17-24 % vs 3-13 %) -> off
    internal static int SpreadMode = AiAb.Off;
    internal static int SpreadPoints;
    internal const float SpreadRadius = 250f;

    internal static int[] _waitNode = new int[AiTheatres.Agents];

    internal static int WaitPoints;
    internal static int NullNoCandidate; // 0.48.1
    internal static int NullFromGroup;   // 0.48.1

    // 0.46.2: "-xy" shows the route node under the selected unit (the numbers of route_map.png / ROUTES.md)
    internal static string NodeLabel(float x, float y)
    {
      var n = StartNode(x, y);
      if (n < 0)
      {
        return "no route node";
      }

      var t = AiRouteData.NodeType[n];
      var name = t != 0 ? GetObjectName(t) : "area " + I2S(n);
      return "route node #" + I2S(n) + " " + name + " @" + I2S(AiRouteData.NodeX[n]) + "," + I2S(AiRouteData.NodeY[n]);
    }

    // ---- helpers ------------------------------------------------------------------------------------------

    internal static float Dist(float ax, float ay, float bx, float by)
    {
      var dx = ax - bx;
      var dy = ay - by;
      return SquareRoot(dx * dx + dy * dy);
    }

    // nearest node on the same landmass (Geography grid) when the point's landmass is known
    private static int NearestSameLand(float x, float y)
    {
      var lm = Geography.Landmass(x, y);
      var best = -1;
      var bd = 0f;
      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        var dx = AiRouteData.NodeX[i] - x;
        var dy = AiRouteData.NodeY[i] - y;
        var dd = dx * dx + dy * dy;
        if (best >= 0 && dd >= bd)
        {
          continue;
        }

        if (lm >= 0)
        {
          var nl = Geography.Landmass(AiRouteData.NodeX[i], AiRouteData.NodeY[i]);
          if (nl >= 0 && nl != lm)
          {
            continue;
          }
        }

        best = i;
        bd = dd;
      }

      return best;
    }

    internal static void Push(int node, float key)
    {
      if (_heapN >= _heapNode.Length)
      {
        return; // cannot happen with the sized arrays; never grow inside the loop
      }

      var i = _heapN++;
      _heapNode[i] = node;
      _heapKey[i] = key;
      while (i > 0)
      {
        var parent = (i - 1) / 2;
        if (_heapKey[parent] <= _heapKey[i])
        {
          break;
        }

        Swap(i, parent);
        i = parent;
      }
    }

    internal static int Pop()
    {
      var top = _heapNode[0];
      _heapN--;
      _heapNode[0] = _heapNode[_heapN];
      _heapKey[0] = _heapKey[_heapN];
      var i = 0;
      while (true)
      {
        var l = 2 * i + 1;
        var r = l + 1;
        var m = i;
        if (l < _heapN && _heapKey[l] < _heapKey[m])
        {
          m = l;
        }

        if (r < _heapN && _heapKey[r] < _heapKey[m])
        {
          m = r;
        }

        if (m == i)
        {
          break;
        }

        Swap(i, m);
        i = m;
      }

      return top;
    }

    private static void Swap(int a, int b)
    {
      var n = _heapNode[a];
      var k = _heapKey[a];
      _heapNode[a] = _heapNode[b];
      _heapKey[a] = _heapKey[b];
      _heapNode[b] = n;
      _heapKey[b] = k;
    }

    // ---- readouts -----------------------------------------------------------------------------------------

    private static string NodeName(int i)
    {
      if (i < 0)
      {
        return "-";
      }

      var t = AiRouteData.NodeType[i];
      if (t != 0)
      {
        var cp = SimpleBot.SafeCp(t);
        if (cp != null && cp.Unit != null)
        {
          return GetUnitName(cp.Unit);
        }
      }

      return "area #" + I2S(i);
    }

    internal static void Lines(List<string> o)
    {
      Ready();
      var closed = 0;
      for (var gidx = 0; gidx < AiRouteData.RockX.Length; gidx++)
      {
        if (!_rockOpen[gidx])
        {
          closed++;
        }
      }

      var areas = 0;
      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        for (var k = 0; k < 24; k++)
        {
          if (_areaUnit[i * 24 + k] != null)
          {
            areas++;
            break;
          }
        }
      }

      o.Add("## ROUTES (0.42: generated graph)  nodes " + I2S(AiRouteData.Nodes)
            + ", edges " + I2S(AiRouteData.Edges) + " + " + I2S(_pFrom.Count) + " waygate edges; rock groups closed "
            + I2S(closed) + "/" + I2S(AiRouteData.RockX.Length) + "; nodes with enemy-able structures " + I2S(areas)
            + "; plans " + I2S(Runs) + ", last relaxations " + I2S(LastRelax));
      for (var pid = 0; pid < 24; pid++)
      {
        if (_lastTarget[AiTheatres.S(pid)] < 0)
        {
          continue;
        }

        o.Add("P" + I2S(pid) + " -> " + NodeName(_lastTarget[AiTheatres.S(pid)]) + " score " + I2S(R2I(_lastCost[AiTheatres.S(pid)]))
              + (_lastFront[AiTheatres.S(pid)] ? " front" : " inside") + (_lastQuest[AiTheatres.S(pid)] ? " quest" : "") + ", "
              + I2S(_lastHops[AiTheatres.S(pid)]) + " hops left, next " + NodeName(_lastWp[AiTheatres.S(pid)]));
      }

      // 0.44.1: the waygate edges (to see e.g. the Dark Portal pairs) and units found idle at a waygate exit
      o.Add("waygates (" + I2S(_pFrom.Count) + "), units idle at an exit: " + I2S(ExitIdle) + ", chain trees "
            + I2S(Trees) + "; creep camps " + I2S(CreepCamps) + " (creeps " + (Creeps ? "on" : "off") + "); gather "
            + AiAb.Name(GatherMode) + " started=" + I2S(GatherStarted) + " assembled=" + I2S(GatherAssembled)
            + " timeout=" + I2S(GatherTimeout) + " (arrived at timeout avg "
            + I2S(GatherTimeout > 0 ? R2I(100f * GatherTimeoutShare / GatherTimeout) : 0) + "%)");
      o.Add(AiQuestCreeps.Line()); // 0.71.0
      o.Add(AiHomeFirst.Line());   // 0.71.0
      var caps = new int[24];
      for (var k = 0; k < 24; k++)
      {
        caps[k] = SimpleBot._cpCaptures.ContainsKey(k) ? SimpleBot._cpCaptures[k] : 0;
      }

      o.Add("commit (0.48.4) " + AiAb.Name(CommitMode) + " [slots" + AiAb.Slots(CommitMode, AiAb.BitCommit)
            + "]: re-plan switches blocked (new target farther on foot) " + I2S(CommitKept) + ", per bot "
            + AiAb.Compare(CommitMode, AiAb.BitCommit, CommitKeptBy));
      o.Add("A/B gather [slots" + AiAb.Slots(GatherMode, AiAb.BitGather) + "]: CP captures per bot "
            + AiAb.Compare(GatherMode, AiAb.BitGather, caps));
      // 0.46.2: raw counts per bot (not a %), so dump_summary can compute every game phase from dump differences
      o.Add("A/B spread [slots" + AiAb.Slots(SpreadMode, AiAb.BitSpread) + "]: stalled samples per bot "
            + AiAb.Compare(SpreadMode, AiAb.BitSpread, AiArmy.StallBy) + "; sampled per bot "
            + AiAb.Compare(SpreadMode, AiAb.BitSpread, AiArmy.StallSeenBy) + "; spread points " + I2S(SpreadPoints));
      o.Add("planner nulls (0.46): kept valid target " + I2S(KeptOnNull) + ", nothing reachable " + I2S(NullNoRoute)
            + ", no start node " + I2S(NullNoStart) + "; naval waygates ignored (checks) " + I2S(NavalSkipped)
            + "; finish-off scores " + I2S(FinishTargets) + "; secondary-theatre plans " + I2S(SecondaryPlans)
            + "; waits at closed rocks " + I2S(WaitPoints));
      o.Add("empty plans (0.48.1): no candidate " + I2S(NullNoCandidate) + ", none reachable from the group "
            + I2S(NullFromGroup)); // 0.48.2: own line (the dump cuts long lines)
      AiTheatres.Lines(o); // 0.47
      AiPortals.Lines(o);
      for (var k = 0; k < _pFrom.Count; k++)
      {
        o.Add("  " + NodeName(_pFrom[k]) + " -> " + NodeName(_pTo[k]) + " cost " + I2S(R2I(_pCost[k])) + " exit "
              + I2S(R2I(_pExitX[k])) + "," + I2S(R2I(_pExitY[k])));
      }
    }

    internal static int ExitIdle;

    // 0.44.1: is (x, y) within 800 of a waygate exit? (a unit idle there lost its queued chain in the teleport)
    internal static bool NearWaygateExit(float x, float y)
    {
      for (var k = 0; k < _pExitX.Count; k++)
      {
        var dx = _pExitX[k] - x;
        var dy = _pExitY[k] - y;
        if (dx * dx + dy * dy < 800f * 800f)
        {
          return true;
        }
      }

      return false;
    }

  }
}
