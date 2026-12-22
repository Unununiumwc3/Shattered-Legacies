using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Legends;

namespace WarcraftLegacies.Source.Ai
{
  // Location policy lives separately from AiBuilder's project state to keep both classes small for CSharp.lua.
  internal static class AiBuildSites
  {
    internal static Dictionary<string, int[]> Headquarters = new();
    private const float Safety = 1500f;
    private const int Lane = 64;
    private const int MaxProbesPerVisit = 96;
    private const float MinStartRadius = 256f;
    private const float RingStep = 192f;
    private const int RingClearancePad = 64;
    private const int GridStep = 64;
    private const int DefaultAnchorHalfWidth = 128;
    private const float MaxOwnFallbackWalk = 5500f;
    private const float MaxAllyFallbackWalk = 3500f;
    private const float MaxAllyHomeWalk = 4000f;

    private const float MaxHomeSiege = 90f;
    private const float MaxRoomyRadius = 900f;

    // 0.88.3: only the failed grid position itself (was 224 around it: one failure closed Menethil's only big slot).
    internal static bool IsBadSite(AiBuildState state, float x, float y)
    {
      for (var i = 0; i < state.BadX.Count; i++)
      {
        if (SimpleBot.Clock < state.BadUntil[i] && Dist2(x, y, state.BadX[i], state.BadY[i]) < 48f * 48f)
        {
          return true;
        }
      }
      return false;
    }

    internal static bool OverlapsProject(AiBuildState state, float x, float y, int halfWidth)
    {
      for (var k = 0; k < state.Projects.Count; k++)
      {
        var project = state.Projects[k];
        if (Overlaps(x, y, project.X, project.Y, halfWidth + HalfWidth(project.Type) + Lane))
        {
          return true;
        }
      }
      return false;
    }

    internal static int HalfWidth(int type)
    {
      return AiBuildData.HalfWidth.TryGetValue(type, out var width) ? width : 96;
    }

    private static bool Overlaps(float x, float y, float otherX, float otherY, int space)
    {
      return x > otherX - space && x < otherX + space && y > otherY - space && y < otherY + space;
    }

    internal static unit StructureNear(player p, int type, float x, float y, float r)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, r, null);
      unit found = null;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (found == null && GetOwningPlayer(u) == p && GetUnitTypeId(u) == type
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          found = u;
        }
      }
      DestroyGroup(g);
      return found;
    }

    internal static unit AnyHallNear(player p, List<int> hallTypes, float x, float y, float r)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, r, null);
      unit found = null;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && (IsUnitType(u, UNIT_TYPE_TOWNHALL) || AiProduction.ListHas(hallTypes, GetUnitTypeId(u)))
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          found = u;
          break;
        }
      }
      DestroyGroup(g);
      return found;
    }

    internal static int ProducerCountNear(player p, List<int> types, float x, float y, float r)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, r, null);
      var count = 0;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
            && AiProduction.ListHas(types, GetUnitTypeId(u)))
        {
          count++;
        }
      }
      DestroyGroup(g);
      return count;
    }

    private static float Dist2(float x, float y, float a, float b)
    {
      var dx = x - a;
      var dy = y - b;
      return dx * dx + dy * dy;
    }

    private static float[] _walkDist;
    private static bool[] _walkDone;
    private static int[] _walkHeapN;
    private static float[] _walkHeapK;
    private static int _walkCacheSource = -1;
    private static float _walkCacheAt = -1f;

    // Shortest walking-graph cost from a worker, ignoring portals and ferries.
    // Uses adjacency lists + binary heap (O((V+E) log V) ~1k ops instead of O(V*(V+E)) ~163k ops)
    // and caches the result for the current tick and source node across workers.
    private static float[] WalkingCosts(float x, float y)
    {
      AiRoutes.Ready();
      var n = AiRouteData.Nodes;
      if (_walkDist == null)
      {
        _walkDist = new float[n];
        _walkDone = new bool[n];
        _walkHeapN = new int[AiRouteData.Edges * 2 + 128];
        _walkHeapK = new float[AiRouteData.Edges * 2 + 128];
      }

      var source = AiRoutes.NodeAt(x, y);
      if (source >= 0 && source == _walkCacheSource && _walkCacheAt == SimpleBot.Clock)
      {
        return _walkDist;
      }

      for (var i = 0; i < n; i++)
      {
        _walkDist[i] = -1f;
        _walkDone[i] = false;
      }

      if (source < 0)
      {
        _walkCacheSource = -1;
        return _walkDist;
      }

      _walkCacheSource = source;
      _walkCacheAt = SimpleBot.Clock;
      _walkDist[source] = 0f;
      var hn = 0;
      _walkHeapN[hn] = source;
      _walkHeapK[hn] = 0f;
      hn++;

      while (hn > 0)
      {
        var u = _walkHeapN[0];
        hn--;
        _walkHeapN[0] = _walkHeapN[hn];
        _walkHeapK[0] = _walkHeapK[hn];
        var hi = 0;
        while (true)
        {
          var l = 2 * hi + 1;
          var r = l + 1;
          var m = hi;
          if (l < hn && _walkHeapK[l] < _walkHeapK[m]) m = l;
          if (r < hn && _walkHeapK[r] < _walkHeapK[m]) m = r;
          if (m == hi) break;
          var tn = _walkHeapN[hi]; _walkHeapN[hi] = _walkHeapN[m]; _walkHeapN[m] = tn;
          var tk = _walkHeapK[hi]; _walkHeapK[hi] = _walkHeapK[m]; _walkHeapK[m] = tk;
          hi = m;
        }

        if (_walkDone[u])
        {
          continue;
        }

        _walkDone[u] = true;
        var du = _walkDist[u];
        var adj = AiRoutes._adj[u];
        for (var k = 0; k < adj.Count; k++)
        {
          var e = adj[k];
          if (!AiRouteLive.WalkEdgeOpen(e))
          {
            continue;
          }

          var v = AiRouteData.EdgeA[e] == u ? AiRouteData.EdgeB[e] : AiRouteData.EdgeA[e];
          if (_walkDone[v])
          {
            continue;
          }

          var nd = du + AiRouteData.EdgeCost[e];
          if (_walkDist[v] < 0f || nd < _walkDist[v])
          {
            _walkDist[v] = nd;
            if (hn < _walkHeapN.Length)
            {
              var ci = hn++;
              _walkHeapN[ci] = v;
              _walkHeapK[ci] = nd;
              while (ci > 0)
              {
                var par = (ci - 1) / 2;
                if (_walkHeapK[par] <= _walkHeapK[ci]) break;
                var tn = _walkHeapN[ci]; _walkHeapN[ci] = _walkHeapN[par]; _walkHeapN[par] = tn;
                var tk = _walkHeapK[ci]; _walkHeapK[ci] = _walkHeapK[par]; _walkHeapK[par] = tk;
                ci = par;
              }
            }
          }
        }
      }

      SimpleBot.ProdOps += n;
      return _walkDist;
    }

    private static bool FriendlyCp(unit u, player p)
    {
      if (u == null || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return false;
      }
      var o = GetOwningPlayer(u);
      return o == p || (GetPlayerId(o) < 24 && IsPlayerAlly(p, o));
    }

    private static bool Safe(player p, float x, float y)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, Safety, null);
      var safe = true;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitAlly(u, p))
        {
          continue;
        }
        var ownerId = GetPlayerId(GetOwningPlayer(u));
        if (ownerId >= 25)
        {
          continue; // neutral/passive map-owned units, buildings, CP scenery are NOT enemy armies
        }
        if (ownerId == 24)
        {
          // Neutral hostile creeps are a local danger, not a 1500-unit exclusion zone.
          // A remote camp must not make an entire faction HQ unbuildable.
          if (Dist2(x, y, GetUnitX(u), GetUnitY(u)) > 650f * 650f)
          {
            continue;
          }
        }
        safe = false;
        break;
      }
      DestroyGroup(g);
      return safe;
    }

    // Recover in the old HQ area if it is still supported by a friendly CP or hall.
    // If the HQ was lost, choose the NEAREST reachable own or allied CP; if there are none, use the worker.
    internal static bool HomeAnchor(player p, AiBuildState state, List<int> hallTypes, float hx, float hy, unit worker, out float x, out float y)
    {
      var established = state.Established;
      x = GetUnitX(worker);
      y = GetUnitY(worker);
      var comp = AiRouteLive.CompAt(x, y);
      var homeComp = AiRouteLive.CompAt(hx, hy);
      var cps = ControlPointManager.Instance.GetAllControlPoints();
      var homeStands = comp == homeComp && AnyHallNear(p, hallTypes, hx, hy, 1900f) != null;
      if (homeStands)
      {
        if (Safe(p, hx, hy))
        {
          state.HomeUnsafeSince = -1f;
          x = hx;
          y = hy;
          return true;
        }
        // 0.88.3: enemies passing a standing HQ (a ship is enough) sent the workers to another base at once -- wait first.
        if (state.HomeUnsafeSince < 0f)
        {
          state.HomeUnsafeSince = SimpleBot.Clock;
        }
        if (SimpleBot.Clock - state.HomeUnsafeSince < MaxHomeSiege)
        {
          return false;
        }
      }
      if (comp == homeComp)
      {
        for (var i = 0; i < cps.Count; i++)
        {
          var u = cps[i].Unit;
          if (FriendlyCp(u, p) && Dist2(hx, hy, GetUnitX(u), GetUnitY(u)) < 2000f * 2000f
              && Safe(p, hx, hy))
          {
            x = hx;
            y = hy;
            return true;
          }
        }
      }
      // Opening workers can establish themselves before capturing a CP. Recovery
      // after losing a supported base may instead use a living, owned capital.
      if (!established && Safe(p, x, y))
      {
        return true;
      }
      if (established)
      {
        Headquarters.TryGetValue(SimpleBot.FacName(p), out var ids);
        var capitals = CapitalManager.GetAll();
        for (var k = 0; k < capitals.Count; k++)
        {
          var capital = capitals[k];
          var home = capital.Unit;
          if (home == null || GetOwningPlayer(home) != p || GetUnitState(home, UNIT_STATE_LIFE) <= 0.405f)
          {
            continue;
          }
          var match = ids == null && capital.Essential;
          for (var h = 0; ids != null && h < ids.Length; h++)
          {
            match = match || ids[h] == capital.UnitType;
          }
          if (match && comp >= 0 && AiRouteLive.CompAt(GetUnitX(home), GetUnitY(home)) == comp && Safe(p, GetUnitX(home), GetUnitY(home)))
          {
            x = GetUnitX(home);
            y = GetUnitY(home);
            return true;
          }
        }
      }
      var walk = WalkingCosts(x, y);
      // 0.88.2: prefer own CPs before allied CPs, and never send workers > 4000 walk units to an ally's base.
      var best = -1;
      var bestD = 0f;
      for (var ownPass = 0; ownPass < 2 && best < 0; ownPass++)
      {
        for (var i = 0; i < cps.Count; i++)
        {
          var u = cps[i].Unit;
          if (ownPass == 0 ? GetOwningPlayer(u) != p : (!FriendlyCp(u, p) || GetOwningPlayer(u) == p))
          {
            continue;
          }
          if (AiRouteLive.CompAt(GetUnitX(u), GetUnitY(u)) != comp)
          {
            continue;
          }
          var n = AiRoutes.NodeAt(GetUnitX(u), GetUnitY(u));
          if (n < 0 || walk[n] < 0f)
          {
            continue;
          }
          var d = walk[n];
          if ((ownPass == 1 && d > MaxAllyHomeWalk) || (homeStands && d > MaxOwnFallbackWalk))
          {
            continue;
          }
          if ((best < 0 || d < bestD) && Safe(p, GetUnitX(u), GetUnitY(u)))
          {
            best = i;
            bestD = d;
          }
        }
      }
      if (best >= 0)
      {
        x = GetUnitX(cps[best].Unit);
        y = GetUnitY(cps[best].Unit);
      }
      else if (homeStands)
      {
        return false; // never found a base wherever the worker happens to stand while the HQ is alive
      }
      return Safe(p, x, y);
    }

    // 0.85.7 (N86d) / 0.88.2: secondary build anchor when the primary home pocket has no open placement.
    // Strictly prefers OWN CPs (<= 5500 walk) and owned Capitals (<= 5500 walk) before allowing a nearby allied CP
    // (<= 3500 walk) so Ironforge never marches Masons 13,500 units south through creeps to Stormwind's Westfall.
    // 0.88.3: distances count from the full anchor, not from the worker -- a worker already sent out made the next CP
    // 5500 further "near", so the building sites wandered away base by base.
    internal static bool FallbackAnchor(player p, int comp, float skipX, float skipY, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      if (comp < 0)
      {
        return false;
      }

      const float minSep2 = 1800f * 1800f;
      var walk = WalkingCosts(skipX, skipY);
      var cps = ControlPointManager.Instance.GetAllControlPoints();
      var best = -1;
      var bestD = 0f;
      // Pass 1: own CPs within MaxOwnFallbackWalk
      for (var i = 0; i < cps.Count; i++)
      {
        var u = cps[i].Unit;
        if (GetOwningPlayer(u) != p || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }
        float cx = GetUnitX(u), cy = GetUnitY(u);
        if (AiRouteLive.CompAt(cx, cy) != comp || Dist2(cx, cy, skipX, skipY) < minSep2)
        {
          continue;
        }
        var n = AiRoutes.NodeAt(cx, cy);
        if (n < 0 || walk[n] < 0f || walk[n] > MaxOwnFallbackWalk || !Safe(p, cx, cy))
        {
          continue;
        }
        var d = walk[n];
        if (best < 0 || d < bestD)
        {
          best = i;
          bestD = d;
        }
      }
      if (best >= 0)
      {
        x = GetUnitX(cps[best].Unit);
        y = GetUnitY(cps[best].Unit);
        return true;
      }

      // Pass 2: owned capitals within MaxOwnFallbackWalk
      var capitals = CapitalManager.GetAll();
      for (var k = 0; k < capitals.Count; k++)
      {
        var home = capitals[k].Unit;
        if (home == null || GetOwningPlayer(home) != p || GetUnitState(home, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }
        float hx = GetUnitX(home), hy = GetUnitY(home);
        if (AiRouteLive.CompAt(hx, hy) != comp || Dist2(hx, hy, skipX, skipY) < minSep2 || !Safe(p, hx, hy))
        {
          continue;
        }
        var n = AiRoutes.NodeAt(hx, hy);
        if (n >= 0 && walk[n] >= 0f && walk[n] <= MaxOwnFallbackWalk)
        {
          x = hx;
          y = hy;
          return true;
        }
      }

      // Pass 3: nearby allied CP only (<= MaxAllyFallbackWalk) -- never march across a continent to an ally
      for (var i = 0; i < cps.Count; i++)
      {
        var u = cps[i].Unit;
        if (!FriendlyCp(u, p) || GetOwningPlayer(u) == p)
        {
          continue;
        }
        float cx = GetUnitX(u), cy = GetUnitY(u);
        if (AiRouteLive.CompAt(cx, cy) != comp || Dist2(cx, cy, skipX, skipY) < minSep2)
        {
          continue;
        }
        var n = AiRoutes.NodeAt(cx, cy);
        if (n < 0 || walk[n] < 0f || walk[n] > MaxAllyFallbackWalk || !Safe(p, cx, cy))
        {
          continue;
        }
        var d = walk[n];
        if (best < 0 || d < bestD)
        {
          best = i;
          bestD = d;
        }
      }
      if (best >= 0)
      {
        x = GetUnitX(cps[best].Unit);
        y = GetUnitY(cps[best].Unit);
        return true;
      }
      return false;
    }

    // BFS limited to four OPEN walking edges (never portal/ferry edges). All search nodes are static map nodes.
    private static int[] WalkingHops(int from)
    {
      var hops = new int[AiRouteData.Nodes];
      for (var n = 0; n < hops.Length; n++)
      {
        hops[n] = -1;
      }
      if (from < 0 || from >= hops.Length)
      {
        return hops;
      }
      hops[from] = 0;
      for (var depth = 0; depth < 4; depth++)
      {
        for (var e = 0; e < AiRouteData.Edges; e++)
        {
          if (!AiRouteLive.WalkEdgeOpen(e))
          {
            continue;
          }
          var a = AiRouteData.EdgeA[e];
          var b = AiRouteData.EdgeB[e];
          if (hops[a] == depth && hops[b] < 0)
          {
            hops[b] = depth + 1;
          }
          if (hops[b] == depth && hops[a] < 0)
          {
            hops[a] = depth + 1;
          }
        }
      }
      return hops;
    }

    // Preferred site: an allied or owned CP two route edges behind the current army staging point.
    // No valid front or worker on the right continent -> no expansion (never teleport a worker across seas).
    internal static bool ForwardAnchor(player p, List<int> hallTypes, List<unit> workers, List<AiBuildBase> bases,
      out float x, out float y)
    {
      x = 0f;
      y = 0f;
      if (!AiRouteChains.StagePoint(p, GetPlayerId(p), out var sx, out var sy))
      {
        return false;
      }
      var stage = AiRoutes.NodeAt(sx, sy);
      var hops = WalkingHops(stage);
      var cps = ControlPointManager.Instance.GetAllControlPoints();
      var best = -1;
      var score = 0f;
      for (var i = 0; i < cps.Count; i++)
      {
        var cp = cps[i].Unit;
        if (!FriendlyCp(cp, p))
        {
          continue;
        }
        var cx = GetUnitX(cp);
        var cy = GetUnitY(cp);
        var n = AiRoutes.NodeAt(cx, cy);
        if (n < 0 || hops[n] < 1 || hops[n] > 4 || !Safe(p, cx, cy))
        {
          continue;
        }
        var nearestWorker = -1f;
        for (var w = 0; w < workers.Count; w++)
        {
          if (AiRouteLive.CompAt(GetUnitX(workers[w]), GetUnitY(workers[w])) != AiRouteLive.CompOfNode(n))
          {
            continue;
          }
          var d = Dist2(GetUnitX(workers[w]), GetUnitY(workers[w]), cx, cy);
          if (nearestWorker < 0f || d < nearestWorker)
          {
            nearestWorker = d;
          }
        }
        if (nearestWorker < 0f)
        {
          continue;
        }
        if (AnyHallNear(p, hallTypes, cx, cy, 2600f) != null)
        {
          continue;
        }
        var occupied = false;
        for (var b = 0; b < bases.Count; b++)
        {
          occupied = occupied || Dist2(cx, cy, bases[b].X, bases[b].Y) < 3200f * 3200f;
        }
        if (occupied)
        {
          continue;
        }
        var depth = hops[n] - 2;
        // Prefer two graph edges over Euclidean proximity; only then prefer the closest worker.
        var value = depth * depth * 100000000f + nearestWorker;
        if (best < 0 || value < score)
        {
          best = i;
          score = value;
        }
      }
      if (best < 0)
      {
        return false;
      }
      x = GetUnitX(cps[best].Unit);
      y = GetUnitY(cps[best].Unit);
      return true;
    }

    // Collect a few distinct sites once per anchor and planning pass. WC3 checks the
    // actual building mask, race-specific terrain requirements and obstructions.
    internal static void FindSites(player p, AiBuildState state, AiBuildCandidates sites)
    {
      // Skip expensive ring probes immediately if the anchor base itself is actively overrun.
      if (!Safe(p, sites.AnchorX, sites.AnchorY))
      {
        sites.Searching = true; // 0.88.3: under attack is not full
        return;
      }

      if (sites.Shore)
      {
        CollectSites(p, state, sites, true);
        return;
      }
      // 0.88.3: the ring search is for roomy bases and takes standard buildable ground only (keeps streets free). Once
      // it failed at an anchor, AiBuildGrid tests every tile there, on all ground this building may stand on. (0.88.2
      // had dropped walkable-but-unbuildable ground altogether: most of Menethil's island, the maintainer builds there.)
      if (AiBuildGrid.Find(state, sites) == null)
      {
        if (state.ProbesThisVisit >= MaxProbesPerVisit)
        {
          sites.Searching = true; // an earlier type used up this visit's probes: nothing is known yet
          return;
        }
        CollectSites(p, state, sites, true);
        if (sites.X.Count > 0)
        {
          return;
        }
      }
      AiBuildGrid.Search(p, state, sites);
    }

    // Drops cached sites that were built over or failed since; false = none left, search again.
    internal static bool Prune(AiBuildState state, AiBuildCandidates sites)
    {
      for (var i = sites.X.Count - 1; i >= 0; i--)
      {
        if (IsBadSite(state, sites.X[i], sites.Y[i]) || !StructureClear(sites.X[i], sites.Y[i], sites.HalfWidth)
            || (!sites.Shore && !AiBuildGrid.PassageOpen(state, sites.X[i], sites.Y[i], sites.HalfWidth)))
        {
          sites.X.RemoveAt(i);
          sites.Y.RemoveAt(i);
        }
      }
      return sites.X.Count > 0;
    }

    internal static bool SiteSafe(player p, AiBuildCandidates sites, float x, float y)
    {
      return Dist2(x, y, sites.AnchorX, sites.AnchorY) <= 450f * 450f || Safe(p, x, y);
    }

    // The walking graph reaches (x, y) without a long way round (another shore, the other side of a wall). Replaces
    // 0.88.2's LocalPathOpen: its straight line, sampled every 128 units, stepped over narrow water.
    internal static bool ShortWalk(float ax, float ay, float x, float y)
    {
      var d2 = Dist2(ax, ay, x, y);
      if (d2 <= 550f * 550f)
      {
        return true;
      }
      var walk = WalkingCosts(ax, ay);
      var node = AiRoutes.NodeAt(x, y);
      return node >= 0 && walk[node] >= 0f && walk[node] <= SquareRoot(d2) * 1.6f + 1000f;
    }

    private static int AnchorHalfWidth(float ax, float ay)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, ax, ay, 160f, null);
      var maxHalf = DefaultAnchorHalfWidth;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_STRUCTURE) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          var hw = HalfWidth(GetUnitTypeId(u));
          if (hw > maxHalf)
          {
            maxHalf = hw;
          }
        }
      }
      DestroyGroup(g);
      return maxHalf;
    }

    private static void CollectSites(player p, AiBuildState state, AiBuildCandidates sites, bool standard)
    {
      if (!AiRouteChains.StagePoint(p, GetPlayerId(p), out var rallyX, out var rallyY))
      {
        rallyX = sites.AnchorX;
        rallyY = sites.AnchorY;
      }
      var anchorHalf = AnchorHalfWidth(sites.AnchorX, sites.AnchorY);
      var minClear = anchorHalf + sites.HalfWidth + Lane + RingClearancePad;
      var startRadius = (float)(((minClear + GridStep - 1) / GridStep) * GridStep);
      if (startRadius < MinStartRadius)
      {
        startRadius = MinStartRadius;
      }
      // 0.88.2: scan concentric rings outward in order (0..11) instead of jumping randomly to r=2300,
      // and verify local reachability so sites behind closed gates/walls (Greymane Wall, Orgrimmar cliffs) are skipped.
      for (var ring = 0; ring < 12; ring++)
      {
        var radius = startRadius + RingStep * ring;
        if (!sites.Shore && radius > MaxRoomyRadius)
        {
          return; // 0.88.3: farther out AiBuildGrid takes the NEAREST free tile, not a sampled one
        }
        var angles = ring <= 4 ? 12 : 8;
        var stepRad = 6.283185f / angles;
        for (var a = 0; a < angles; a++)
        {
          if (state.ProbesThisVisit >= MaxProbesPerVisit)
          {
            return;
          }
          state.ProbesThisVisit++;
          SimpleBot.ProdOps++;
          AiBuilder.SiteProbes++;
          var angle = ((a * 5 + state.SearchPhase) % angles) * stepRad +
                      ((ring + state.SearchPhase) % 2) * (stepRad * 0.5f);
          // 0.88.3: test the position WC3 will really use (it snaps build orders to its 64-unit grid).
          var x = sites.AnchorX + radius * Cos(angle);
          var y = sites.AnchorY + radius * Sin(angle);
          if (!sites.Shore)
          {
            x = AiBuildGrid.Snap(x, sites.HalfWidth);
            y = AiBuildGrid.Snap(y, sites.HalfWidth);
          }
          if (IsBadSite(state, x, y)
              || !(sites.Shore ? ShoreOpen(x, y, sites.Component) : AiBuildGrid.GroundOpen(x, y, sites.HalfWidth, standard)
                  && AiRouteLive.CompAt(x, y) == sites.Component && ExitOpen(x, y, rallyX, rallyY, sites.HalfWidth))
              || !StructureClear(x, y, sites.HalfWidth) || (radius > 450f && !Safe(p, x, y)))
          {
            continue;
          }
          if (!ShortWalk(sites.AnchorX, sites.AnchorY, x, y))
          {
            continue;
          }
          if (!OverlapsProject(state, x, y, sites.HalfWidth)
              && (sites.Shore || AiBuildGrid.PassageOpen(state, x, y, sites.HalfWidth)))
          {
            sites.X.Add(x);
            sites.Y.Add(y);
            if (sites.X.Count == 4)
            {
              return;
            }
          }
        }
      }
    }

    private static bool ShoreOpen(float x, float y, int component)
    {
      var land = false;
      var water = false;
      for (var i = 0; i < 8; i++)
      {
        var angle = i * 0.785398f;
        var px = x + 160f * Cos(angle);
        var py = y + 160f * Sin(angle);
        land = land || (!IsTerrainPathable(px, py, PATHING_TYPE_WALKABILITY) && AiRouteLive.CompAt(px, py) == component);
        water = water || !IsTerrainPathable(px, py, PATHING_TYPE_FLOATABILITY);
      }
      return land && water;
    }

    private static bool ExitOpen(float x, float y, float rallyX, float rallyY, int halfWidth)
    {
      var heading = Atan2(rallyY - y, rallyX - x);
      for (var side = -1; side <= 1; side++)
      {
        var angle = heading + side * 0.785398f;
        var dx = Cos(angle);
        var dy = Sin(angle);
        var clear = true;
        for (var distance = halfWidth + 32; clear && distance <= halfWidth + 160; distance += 32)
        {
          var px = x + distance * dx;
          var py = y + distance * dy;
          clear = !IsTerrainPathable(px, py, PATHING_TYPE_WALKABILITY)
                  && !IsTerrainPathable(px - 32f * dy, py + 32f * dx, PATHING_TYPE_WALKABILITY)
                  && !IsTerrainPathable(px + 32f * dy, py - 32f * dx, PATHING_TYPE_WALKABILITY);
        }
        if (clear)
        {
          return true;
        }
      }
      return false;
    }

    internal static bool StructureClear(float x, float y, int halfWidth)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, (halfWidth + 256 + Lane) * 1.42f, null);
      var clear = true;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_STRUCTURE) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
            && Overlaps(x, y, GetUnitX(u), GetUnitY(u), halfWidth + HalfWidth(GetUnitTypeId(u)) + Lane))
        {
          clear = false;
          break;
        }
      }
      DestroyGroup(g);
      return clear;
    }
  }
}
