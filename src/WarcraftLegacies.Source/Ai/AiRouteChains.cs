using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0: split out of AiRoutes (no change) -- movement chains: backward route trees (cached, 32 slots), queued
  // attack-moves along the route with portal tickets, spread / staging / wait points.
  internal static class AiRouteChains
  {
    private static bool[][] _accessSnap = new bool[29][];
    private static int[] _accessPierVer = new int[29];
    private static int[] _accessPortalVer = new int[29];
    private static float[] _accessAt = new float[29];
    private static int[] _accessEpoch = new int[29];
    private static int[] _treeEpoch = new int[AiRoutes.TreeSlots];
    private static int[] _treeUse = new int[AiRoutes.TreeSlots];
    private static int[] _costVer = new int[29];
    private static int _useClock;

    internal static void ClearTrees()
    {
      for (var k = 0; k < AiRoutes.TreeSlots; k++)
      {
        AiRoutes._treeTo[k] = -1;
        _treeEpoch[k] = 0;
        _treeUse[k] = 0;
      }
    }

    internal static bool[] AccessFor(player p)
    {
      RefreshAccess(p);
      var pid = p == null ? 28 : GetPlayerId(p);
      return _accessSnap[pid];
    }

    // Snapshot each player's portal-access flags only when CP ownership or live portals actually changed
    // and bump _accessEpoch[pid] only on change -> eliminates 0.5s ferry pier re-checks (~95% fewer refused checks).
    private static int RefreshAccess(player p)
    {
      var pid = p == null ? 28 : GetPlayerId(p);
      var pCount = AiRoutes._pUnit.Count;
      var snap = _accessSnap[pid];
      if (snap != null && snap.Length == pCount
          && _accessPierVer[pid] == AiRoutes._pierCpVersion
          && _accessPortalVer[pid] == AiRoutes._portalVersion
          && SimpleBot.Clock - _accessAt[pid] < 15f)
      {
        return _accessEpoch[pid];
      }

      var changed = snap == null || snap.Length != pCount;
      if (changed)
      {
        snap = new bool[pCount];
        _accessSnap[pid] = snap;
      }

      for (var i = 0; i < pCount; i++)
      {
        var allow = AiRouteLive.PortalAllowed(p, i);
        if (snap[i] != allow)
        {
          snap[i] = allow;
          changed = true;
        }
      }

      _accessPierVer[pid] = AiRoutes._pierCpVersion;
      _accessPortalVer[pid] = AiRoutes._portalVersion;
      _accessAt[pid] = SimpleBot.Clock;
      if (changed || _accessEpoch[pid] == 0)
      {
        _accessEpoch[pid]++;
      }

      return _accessEpoch[pid];
    }

    // the slot holding the tree for (p, to) at this moment -- computed if needed (LRU eviction)
    private static int TreeFor(player p, int to)
    {
      RefreshEntryCosts(p);
      var epoch = RefreshAccess(p);
      var keyEpoch = AiTheatres.Secondary ? -epoch : epoch;
      SameAccessCalls++;
      var evict = 0;
      var oldest = 2147483647;
      for (var k = 0; k < AiRoutes.TreeSlots; k++)
      {
        if (AiRoutes._treeTo[k] == to && AiRoutes._treePlayer[k] == p && _treeEpoch[k] == keyEpoch)
        {
          _useClock++;
          _treeUse[k] = _useClock;
          return k;
        }

        if (AiRoutes._treeTo[k] < 0)
        {
          evict = k;
          oldest = -1;
        }
        else if (_treeUse[k] < oldest)
        {
          oldest = _treeUse[k];
          evict = k;
        }
      }

      BackwardTree(p, to, evict, keyEpoch);
      _useClock++;
      _treeUse[evict] = _useClock;
      return evict;
    }

    // Enemy-held nodes affect path costs as well as topology. Snapshot once per
    // player/AI tick when structure/CP version changed (or fallback every 20s).
    // Only invalidate cached trees when a CP changed or >= 4 nodes flipped, preventing one distant building
    // from wiping every bot's entire backward-tree cache.
    internal static void RefreshEntryCosts(player p)
    {
      var pid = p == null ? 28 : GetPlayerId(p);
      var costs = AiRoutes._entryCosts[pid];
      if (costs != null && (AiRoutes._costAt[pid] == SimpleBot.Clock
          || (_costVer[pid] == AiRoutes._costVersion && SimpleBot.Clock - AiRoutes._costAt[pid] < 20f)))
      {
        return;
      }

      var first = costs == null;
      if (first) costs = new float[AiRouteData.Nodes];
      var changedNodes = 0;
      var enemyMask = AiRoutes.EnemyMask(p);
      for (var i = 0; i < costs.Length; i++)
      {
        var cost = AiRoutes.EnterCostFast(p, enemyMask, i);
        if (costs[i] != cost)
        {
          changedNodes++;
          costs[i] = cost;
        }
      }
      SimpleBot.WaveOps += costs.Length;
      AiRoutes._entryCosts[pid] = costs;
      AiRoutes._costAt[pid] = SimpleBot.Clock;
      _costVer[pid] = AiRoutes._costVersion;
      // Only invalidate cached backward trees when >= 4 nodes changed for this player (portal flips are tracked via _accessEpoch).
      if (first || changedNodes >= 4)
      {
        for (var i = 0; i < AiRoutes.TreeSlots; i++)
        {
          if (AiRoutes._treePlayer[i] == p)
          {
            AiRoutes._treeTo[i] = -1;
            _treeUse[i] = 0;
          }
        }
      }
    }

    internal static int SameAccessCalls;

    private static void BackwardTree(player p, int to, int slot, int epoch)
    {
      AiRoutes.Trees++;
      AiRoutes._treeTo[slot] = to;
      AiRoutes._treePlayer[slot] = p;
      _treeEpoch[slot] = epoch;
      var pid = p == null ? 28 : GetPlayerId(p);
      var access = _accessSnap[pid];
      AiRoutes._treeAccess[slot] = access;
      var n = AiRouteData.Nodes;
      if (AiRoutes._rdist == null)
      {
        AiRoutes._rdist = new float[n * AiRoutes.TreeSlots];
        AiRoutes._rnext = new int[n * AiRoutes.TreeSlots];
        AiRoutes._rnextEdge = new int[n * AiRoutes.TreeSlots];
        AiRoutes._rdone = new bool[n * AiRoutes.TreeSlots];
      }

      AiRoutes._tb = slot * n;
      for (var i = 0; i < n; i++)
      {
        AiRoutes._rdist[AiRoutes._tb + i] = -1f;
        AiRoutes._rnext[AiRoutes._tb + i] = -1;
        AiRoutes._rnextEdge[AiRoutes._tb + i] = 0;
        AiRoutes._rdone[AiRoutes._tb + i] = false;
      }

      var relax = 0;
      AiRoutes._heapN = 0;
      AiRoutes._rdist[AiRoutes._tb + to] = 0f;
      AiRoutes.Push(to, 0f);
      while (AiRoutes._heapN > 0)
      {
        var v = AiRoutes.Pop();
        if (AiRoutes._rdone[AiRoutes._tb + v])
        {
          continue;
        }

        AiRoutes._rdone[AiRoutes._tb + v] = true;
        var dv = AiRoutes._rdist[AiRoutes._tb + v];
        var adj = AiRoutes._adj[v];
        for (var k = 0; k < adj.Count; k++)
        {
          var e = adj[k];
          var rock = AiRouteData.EdgeRocks[e];
          if (rock >= 0 && !AiRoutes._rockOpen[rock])
          {
            continue;
          }

          var u = AiRouteData.EdgeA[e] == v ? AiRouteData.EdgeB[e] : AiRouteData.EdgeA[e];
          relax++;
          BackRelax(p, u, v, dv + AiRouteData.EdgeCost[e], e);
        }

        var pin = !AiTheatres.Secondary && AiRoutes._padjIn != null ? AiRoutes._padjIn[v] : null;
        if (pin != null)
        {
          for (var k = 0; k < pin.Count; k++)
          {
            var pe = pin[k];
            if (access == null || pe >= access.Length || !access[pe])
            {
              continue; // 0.48: another player's waygate (uses cached tick snapshot)
            }

            relax++;
            BackRelax(p, AiRoutes._pFrom[pe], v, dv + AiRoutes._pCost[pe], -(pe + 1));
          }
        }
      }

      AiRoutes.LastRelax = relax;
      SimpleBot.WaveOps += relax;
    }

    // u -> v is the forward step; walking through v costs extra when v is enemy-held (as in the forward search)
    private static void BackRelax(player p, int u, int v, float nd, int edge)
    {
      if (AiRoutes._rdone[AiRoutes._tb + u])
      {
        return;
      }

      nd += AiRoutes._entryCosts[p == null ? 28 : GetPlayerId(p)][v];
      if (AiRoutes._rdist[AiRoutes._tb + u] < 0f || nd < AiRoutes._rdist[AiRoutes._tb + u])
      {
        AiRoutes._rdist[AiRoutes._tb + u] = nd;
        AiRoutes._rnext[AiRoutes._tb + u] = v;
        AiRoutes._rnextEdge[AiRoutes._tb + u] = edge;
        AiRoutes.Push(u, nd);
      }
    }

    // 0.85.7 (N84): distinguishes "no route across barriers/blocked piers" from "same node / -chain off"
    internal static bool LastChainUnreachable;

    // 0.85.7 (N86c): unified reachability predicate backed by TreeFor -> RefreshAccess -> PortalAllowed -> EntryAllowed
    internal static bool ReachableNodes(player p, int from, int to)
    {
      if (from < 0 || to < 0)
      {
        return true;
      }
      if (from == to)
      {
        return true;
      }

      AiRoutes.Ready();
      var tb = TreeFor(p, to) * AiRouteData.Nodes;
      return AiRoutes._rdone[tb + from];
    }

    internal static bool ReachablePoint(player p, float sx, float sy, float gx, float gy)
    {
      AiRoutes.Ready();
      var from = AiRoutes.StartNode(sx, sy);
      var to = AiRoutes.StartNode(gx, gy);
      return ReachableNodes(p, from, to);
    }

    // Orders unit u (owner p) to (x, y) as a chain. False = no chain possible (same area, unknown ground, unreachable):
    // the caller gives the plain order only when !LastChainUnreachable.
    internal static bool Chain(player p, unit u, float x, float y)
    {
      LastChainUnreachable = false;
      if (!AiRoutes.Chains || SimpleBot.SkipHero(p, u))
      {
        return false;
      }

      AiRoutes.Ready();
      var from = AiRoutes.StartNode(GetUnitX(u), GetUnitY(u));
      var to = AiRoutes.StartNode(x, y);
      if (from < 0 || to < 0 || from == to)
      {
        return false;
      }

      AiRoutes._tb = TreeFor(p, to) * AiRouteData.Nodes;
      if (!AiRoutes._rdone[AiRoutes._tb + from])
      {
        LastChainUnreachable = true;
        AiRoutes.ChainFallback++;
        return false;
      }

      var points = 0;
      var node = from;
      var guard = 0;
      var spread = AiAb.For(AiRoutes.SpreadMode, GetPlayerId(p), AiAb.BitSpread); // 0.46
      while (node != to && node >= 0 && points < AiRoutes.ChainMax && guard++ <= AiRouteData.Nodes)
      {
        var next = AiRoutes._rnext[AiRoutes._tb + node];
        var e = AiRoutes._rnextEdge[AiRoutes._tb + node];
        if (next < 0)
        {
          break;
        }

        if (e < 0)
        {
          var pe = -e - 1;
          var gate = AiRoutes._pUnit[pe];
          if (gate == null || GetUnitState(gate, UNIT_STATE_LIFE) <= 0.405f)
          {
            break; // the waygate is gone: the chain ends here, the heartbeat re-plans
          }

          // c_01 in front of the waygate, c_02 = the click on it, c_03 = its exit
          AiPortals.ApproachOf(gate, out var gx, out var gy);
          var bx = AiRouteData.NodeX[node] - gx;
          var by = AiRouteData.NodeY[node] - gy;
          var bl = SquareRoot(bx * bx + by * by);
          if (AiPortals.On)
          {
            // 0.46: PSEUDO-PORTAL. The chain ends in front of the waygate; the unit gets a ticket, and AiPortals'
            // enter trigger teleports it when it walks into the waygate's area and gives it the rest of the way from
            // the exit at once. No click on the waygate: the real teleport dropped the queue (1089 units idle at exits
            // in 0.45.0) and no bot ever crossed the Old Gods rift.
            if (points == 0 && AiPortals.Inside(u, gate)
                && AiPortals.TeleportNow(u, gate, AiRoutes._pExitX[pe], AiRoutes._pExitY[pe], x, y))
            {
              return true; // already in the area (no enter event): teleported, the rest of the chain is issued
            }

            AiPortals.SetTicket(u, gate, AiRoutes._pExitX[pe], AiRoutes._pExitY[pe], x, y);
            if (bl > 1f)
            {
              ChainPoint(u, gx + bx / bl * AiPortals.Approach, gy + by / bl * AiPortals.Approach, points == 0);
            }
            else
            {
              ChainPoint(u, gx + AiPortals.Approach, gy, points == 0);
            }

            points++;
            break;
          }

          if (bl > 1f)
          {
            ChainPoint(u, gx + bx / bl * AiRoutes.GateApproach, gy + by / bl * AiRoutes.GateApproach, points == 0);
            points++;
          }

          if (points == 0)
          {
            AiDiag.TargetId(u, AiRoutes.OrderSmart, gate);
          }
          else
          {
            BlzQueueTargetOrderById(u, AiRoutes.OrderSmart, gate);
          }

          points++;
          ChainPoint(u, AiRoutes._pExitX[pe], AiRoutes._pExitY[pe], false);
          points++;
        }

        if (next == to)
        {
          ChainPoint(u, x, y, points == 0);
        }
        else if (spread)
        {
          SpreadPoint(u, AiRouteData.NodeX[next], AiRouteData.NodeY[next], points == 0);
        }
        else
        {
          ChainPoint(u, AiRouteData.NodeX[next], AiRouteData.NodeY[next], points == 0);
        }

        points++;
        node = next;
      }

      if (points == 0)
      {
        return false;
      }

      AiRoutes.ChainsIssued++;
      AiRoutes.ChainPoints += points;
      SimpleBot.OpOrders++;
      SimpleBot.OrdersIssued++;
      return true;
    }

    // Batch helper for AiArmy.Select: resolves destination node and backward tree ONCE for an entire army loop.
    internal static void PrepareTree(player p, float tx, float ty, out int toNode, out int tb)
    {
      AiRoutes.Ready();
      toNode = AiRoutes.StartNode(tx, ty);
      tb = toNode >= 0 ? TreeFor(p, toNode) * AiRouteData.Nodes : -1;
    }

    internal static bool ReachablePrepared(float ux, float uy, int toNode, int tb)
    {
      if (toNode < 0 || tb < 0)
      {
        return true;
      }

      var from = AiRoutes.StartNode(ux, uy);
      if (from < 0 || from == toNode)
      {
        return true;
      }

      return AiRoutes._rdone[tb + from];
    }

    // 0.46: can a unit at (ux, uy) walk (or take a portal) to (tx, ty)? Unknown ground counts as reachable.
    // AiArmy.Select builds attack groups from these units only (0.45.0: the Fel Horde's group for the Maw of Gor'ma
    // was its Outland army, which had no way out).
    internal static bool Reachable(player p, float ux, float uy, float tx, float ty)
    {
      AiRoutes.Ready();
      var from = AiRoutes.StartNode(ux, uy);
      var to = AiRoutes.StartNode(tx, ty);
      if (from < 0 || to < 0 || from == to)
      {
        return true;
      }

      var tb = TreeFor(p, to) * AiRouteData.Nodes;
      return AiRoutes._rdone[tb + from];
    }

    private static void SpreadPoint(unit u, float x, float y, bool first)
    {
      var dir = GetHandleId(u) % 8;
      var ang = dir * 0.785398f;
      var cx = Cos(ang);
      var cy = Sin(ang);
      var r = AiRoutes.SpreadRadius;
      for (var k = 0; k < 2; k++)
      {
        float px = x + cx * r, py = y + cy * r;
        if (!IsTerrainPathable(px, py, PATHING_TYPE_WALKABILITY)) // true = NOT walkable
        {
          AiRoutes.SpreadPoints++;
          ChainPoint(u, px, py, first);
          return;
        }

        r = r * 0.5f;
      }

      ChainPoint(u, x, y, first);
    }

    // 0.46.2: STAGING on the route. The own node closest to the target ALONG the planned route (where the route leaves
    // the bot's land) -- the rest of the army waits there. Was: the own CP nearest in a straight line, often a dead end
    // across a gorge (Terrordale) that jumped with every target change: rest units walked back and forth between the
    // bot's own CPs (maintainer, 0.46.1 game; 10,416 rest orders in 30 min).
    internal static bool StagePoint(player p, int pid, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      if (pid < 0 || pid >= 24 || AiRoutes._path == null || AiRoutes._path[AiTheatres.S(pid)] == null)
      {
        return false;
      }

      var path = AiRoutes._path[AiTheatres.S(pid)];
      for (var j = path.Count - 2; j >= 0; j--)
      {
        if (AiRoutes.IsOwnNode(p, pid, path[j]))
        {
          x = AiRouteData.NodeX[path[j]];
          y = AiRouteData.NodeY[path[j]];
          return true;
        }
      }

      return false;
    }

    // 0.48: where to wait when nothing is reachable: the own-land end of the closed rock edge nearest to (sx, sy),
    // on the same land (walking component). False = no closed rock edge on this land.
    internal static bool WaitPoint(player p, int pid, float sx, float sy, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      AiRoutes.Ready();
      var comp = AiRouteLive.CompAt(sx, sy);
      // 0.48.2: keep the wait point while it still waits at closed rocks of this land -- recomputing "nearest" every
      // service made the North Alliance patrol between two rock edges at Tirisfal (0.48.1)
      var keep = pid >= 0 && pid < 24 ? AiRoutes._waitNode[AiTheatres.S(pid)] : -1;
      if (keep >= 0 && AiRouteLive.CompOfNode(keep) == comp && WaitNodeStillBlocked(keep))
      {
        x = AiRouteData.NodeX[keep];
        y = AiRouteData.NodeY[keep];
        AiRoutes.WaitPoints++;
        return true;
      }

      var bestNode = -1;
      var best = -1f;
      for (var e = 0; e < AiRouteData.Edges; e++)
      {
        if (AiRouteLive.WalkEdgeOpen(e))
        {
          continue;
        }

        for (var k = 0; k < 2; k++)
        {
          var nd = k == 0 ? AiRouteData.EdgeA[e] : AiRouteData.EdgeB[e];
          var other = k == 0 ? AiRouteData.EdgeB[e] : AiRouteData.EdgeA[e];
          if ((comp >= 0 && AiRouteLive.CompOfNode(nd) != comp) || AiRouteLive.CompOfNode(other) == AiRouteLive.CompOfNode(nd))
          {
            continue; // only rocks that separate this land from another one
          }

          float nx = AiRouteData.NodeX[nd], ny = AiRouteData.NodeY[nd];
          var d = (nx - sx) * (nx - sx) + (ny - sy) * (ny - sy);
          if (best < 0f || d < best)
          {
            best = d;
            x = nx;
            y = ny;
            bestNode = nd;
          }
        }
      }

      if (pid >= 0 && pid < 24)
      {
        AiRoutes._waitNode[AiTheatres.S(pid)] = bestNode;
      }

      if (best >= 0f)
      {
        AiRoutes.WaitPoints++;
        return true;
      }

      return false;
    }

    // a node is still a wait point while one of its rock edges stays closed and leads to another land
    private static bool WaitNodeStillBlocked(int nd)
    {
      for (var e = 0; e < AiRouteData.Edges; e++)
      {
        if (AiRouteLive.WalkEdgeOpen(e))
        {
          continue;
        }

        var a = AiRouteData.EdgeA[e];
        var b = AiRouteData.EdgeB[e];
        if ((a == nd || b == nd) && AiRouteLive.CompOfNode(a) != AiRouteLive.CompOfNode(b))
        {
          return true;
        }
      }

      return false;
    }

    // first point replaces the unit's orders (and old queue), the others are queued (shift-click)
    private static void ChainPoint(unit u, float x, float y, bool first)
    {
      if (first)
      {
        AiScheduler.CountOrder(u, x, y);
        AiProbe.Sample(u, x, y); // 0.46: before the order -- only units that are idle now are sampled
        AiDiag.PointId(u, AiRoutes.OrderAttack, x, y);
      }
      else
      {
        BlzQueuePointOrderById(u, AiRoutes.OrderAttack, x, y);
      }
    }

    // "-chain on" / "-chain off"
    internal static void OnChainCommand()
    {
      var msg = GetEventPlayerChatString();
      if (msg.Length >= 9 && msg.Substring(0, 9) == "-chain on")
      {
        AiRoutes.Chains = true;
      }
      else if (msg.Length >= 10 && msg.Substring(0, 10) == "-chain off")
      {
        AiRoutes.Chains = false;
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8, "army movement: "
        + (AiRoutes.Chains ? "CHAINS (queued attack-moves along the graph, waygates clicked)" : "ONE ORDER to the target (0.43)")
        + "  -- -chain on|off");
    }

    // 0.46: "-spread on|off|ab|ab2"
    internal static void OnSpreadCommand()
    {
      var m = AiAb.Parse(GetEventPlayerChatString(), "-spread");
      if (m >= 0)
      {
        AiRoutes.SpreadMode = m;
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8,
        "spread chain points (each unit its own spot around a node): " + AiAb.Name(AiRoutes.SpreadMode) + " [slots"
        + AiAb.Slots(AiRoutes.SpreadMode, AiAb.BitSpread) + "]  -- -spread on|off|ab|ab2");
    }
  }
}
