using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0: split out of AiRoutes (no change) -- the live state of the route graph: rocks, enemy structures and creep
  // camps per node area, portal / waygate edges (owner rule, costs), walking components.
  internal static class AiRouteLive
  {
    private const int DeadminesPitChampType = 1331327031; // OZp7: 1v1 Deadmines Arena champion, not a normal creep camp
    private static group _creepGroup;
    private static int _portalStep;
    private static readonly List<int> _prevPFrom = new();
    private static readonly List<int> _prevPTo = new();
    private static readonly List<int> _prevPOwner = new();
    private static readonly List<unit> _prevPUnit = new();

    internal static void CheckRocks()
    {
      AiRoutes.Ready();
      for (var gidx = 0; gidx < AiRouteData.RockX.Length; gidx++)
      {
        float x = AiRouteData.RockX[gidx], y = AiRouteData.RockY[gidx], r = AiRouteData.RockR[gidx];
        if (AiRoutes._rockRect == null)
        {
          AiRoutes._rockRect = Rect(x - r, y - r, x + r, y + r);
        }
        else
        {
          SetRect(AiRoutes._rockRect, x - r, y - r, x + r, y + r);
        }

        AiRoutes._rockCount = 0;
        AiRoutes._rockType = AiRouteData.RockType[gidx]; // 0.46.3: LTrc or a type based on it (B013 Whirlpool Blockers)
        EnumDestructablesInRect(AiRoutes._rockRect, null, CountRock);
        var open = AiRoutes._rockCount == 0;
        if (open != AiRoutes._rockOpen[gidx])
        {
          AiRoutes._compDirty = true; // 0.47: theatres follow the rocks
          AiRouteChains.ClearTrees();
        }

        AiRoutes._rockOpen[gidx] = open;
        SimpleBot.WaveOps++;
      }
    }

    private static void CountRock()
    {
      var d = GetEnumDestructable();
      if (GetDestructableTypeId(d) == AiRoutes._rockType && GetDestructableLife(d) > 0f)
      {
        AiRoutes._rockCount++;
      }
    }

    // 0.44.1: for players first .. first+5: one alive structure per node AREA and owner (region map).
    // Updates _nodeStructMask bitmask and only increments _costVersion when occupancy actually changes.
    internal static void CheckStructures(int first)
    {
      AiRoutes.Ready();
      var anyChanged = false;
      var n = AiRouteData.Nodes;
      var g = CreateGroup();
      for (var k = first; k < first + 6 && k < 24; k++)
      {
        var bit = 1 << k;
        for (var i = 0; i < n; i++)
        {
          AiRoutes._areaUnit[i * 24 + k] = null;
        }

        GroupEnumUnitsOfPlayer(g, Player(k), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          SimpleBot.WaveOps++;
          if (!IsUnitType(u, UNIT_TYPE_STRUCTURE) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
          {
            continue;
          }

          var node = AiRoutes.Region(GetUnitX(u), GetUnitY(u));
          if (node >= 0 && AiRoutes._areaUnit[node * 24 + k] == null)
          {
            AiRoutes._areaUnit[node * 24 + k] = u;
          }
        }

        for (var i = 0; i < n; i++)
        {
          var mask = AiRoutes._nodeStructMask[i];
          var had = (mask & bit) != 0;
          var has = AiRoutes._areaUnit[i * 24 + k] != null;
          if (had != has)
          {
            AiRoutes._nodeStructMask[i] = has ? mask + bit : mask - bit;
            anyChanged = true;
          }
        }
      }

      DestroyGroup(g);
      if (anyChanged)
      {
        AiRoutes._costVersion++;
      }
    }

    internal static bool FinishOff(unit cand)
    {
      var owner = GetOwningPlayer(cand);
      var oid = GetPlayerId(owner);
      if (oid < 0 || oid >= 24)
      {
        return false;
      }

      var pd = owner.GetPlayerData();
      if (pd == null || pd.ControlPoints.Count > AiRoutes.FinishCps)
      {
        return false;
      }

      AiRoutes.FinishTargets++;
      return true;
    }

    // Chunked across 3 slots every 30 s (<= 400 Neutral Hostile units per slot) to eliminate 1.5k-op spikes.
    internal static void CheckCreeps(int step)
    {
      AiRoutes.Ready();
      var n = AiRouteData.Nodes;
      if (AiRoutes._creep == null)
      {
        AiRoutes._creep = new unit[n];
        AiRoutes._creepLevel = new int[n];
        OwnerCps();
      }

      if (step == 0)
      {
        for (var i = 0; i < n; i++)
        {
          AiRoutes._creep[i] = null;
          AiRoutes._creepLevel[i] = 0;
        }

        if (_creepGroup == null)
        {
          _creepGroup = CreateGroup();
        }
        else
        {
          GroupClear(_creepGroup);
        }

        GroupEnumUnitsOfPlayer(_creepGroup, Player(24), null);
      }

      if (_creepGroup != null)
      {
        var limit = step >= 2 ? 100000 : 400;
        var processed = 0;
        unit u;
        while (processed < limit && (u = FirstOfGroup(_creepGroup)) != null)
        {
          GroupRemoveUnit(_creepGroup, u);
          processed++;
          SimpleBot.WaveOps++;
          var tid = GetUnitTypeId(u);
          if (IsUnitType(u, UNIT_TYPE_STRUCTURE) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(u)
              || BlzIsUnitInvulnerable(u) || tid == DeadminesPitChampType || SimpleBot.SafeCp(tid) != null)
          {
            continue; // not a CP itself (neutral CPs can belong to Neutral Hostile) or 1v1 Deadmines Arena champion
          }

          var node = AiRoutes.Region(GetUnitX(u), GetUnitY(u));
          if (node < 0)
          {
            continue;
          }

          // 0.46: no ternary in a compound assignment to an array element -- CSharp.lua emitted
          // "a:get(i) + (lv > 0) and lv or 1" (arithmetic on a boolean, TICK ERROR on every run in 0.44.3-0.45.0)
          var lvl = GetUnitLevel(u);
          if (lvl < 1)
          {
            lvl = 1;
          }

          AiRoutes._creepLevel[node] = AiRoutes._creepLevel[node] + lvl;
          if (AiRoutes._creep[node] == null)
          {
            AiRoutes._creep[node] = u;
          }
        }
      }

      if (step >= 2)
      {
        AiRoutes.CreepCamps = 0;
        for (var i = 0; i < n; i++)
        {
          if (AiRoutes._creep[i] != null)
          {
            AiRoutes.CreepCamps++;
          }
        }
      }
    }

    // once: every node's CP -- CP nodes themselves, area/waypoint nodes the nearest CP node on foot (multi-source heap Dijkstra)
    private static void OwnerCps()
    {
      var n = AiRouteData.Nodes;
      AiRoutes._ownerCp = new int[n];
      var dist = new float[n];
      var done = new bool[n];
      AiRoutes._heapN = 0;
      for (var i = 0; i < n; i++)
      {
        if (AiRouteData.NodeType[i] != 0)
        {
          AiRoutes._ownerCp[i] = i;
          dist[i] = 0f;
          AiRoutes.Push(i, 0f);
        }
        else
        {
          AiRoutes._ownerCp[i] = -1;
          dist[i] = -1f;
        }
      }

      while (AiRoutes._heapN > 0)
      {
        var u = AiRoutes.Pop();
        if (done[u])
        {
          continue;
        }

        done[u] = true;
        var du = dist[u];
        var adj = AiRoutes._adj[u];
        for (var k = 0; k < adj.Count; k++)
        {
          var e = adj[k];
          var v = AiRouteData.EdgeA[e] == u ? AiRouteData.EdgeB[e] : AiRouteData.EdgeA[e];
          if (done[v])
          {
            continue;
          }

          var nd = du + AiRouteData.EdgeCost[e];
          if (dist[v] < 0f || nd < dist[v])
          {
            dist[v] = nd;
            AiRoutes._ownerCp[v] = AiRoutes._ownerCp[u];
            AiRoutes.Push(v, nd);
          }
        }
      }
    }

    // "-creeps on" / "-creeps off"
    internal static void OnCreepsCommand()
    {
      var msg = GetEventPlayerChatString();
      if (msg.Length >= 10 && msg.Substring(0, 10) == "-creeps on")
      {
        AiRoutes.Creeps = true;
      }
      else if (msg.Length >= 11 && msg.Substring(0, 11) == "-creeps off")
      {
        AiRoutes.Creeps = false;
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8, "creep camps as targets: "
        + (AiRoutes.Creeps ? "ON (one-shots off)" : "OFF (one-shots on, 0.44.2)") + "  -- -creeps on|off");
    }

    internal static void CheckPortals()
    {
      if (_portalStep == 0)
      {
        AiRoutes._portalCandidates.Clear();
      }

      // Split into 6 slots so heavy neutral slots P24 (~1000 units) and P27 (~1300 units) never collide in one frame:
      // 0: [0..7], 1: [8..15], 2: [16..23], 3: [24], 4: [25..26], 5: [27] + publish.
      int start, end;
      if (_portalStep == 0) { start = 0; end = 8; }
      else if (_portalStep == 1) { start = 8; end = 16; }
      else if (_portalStep == 2) { start = 16; end = 24; }
      else if (_portalStep == 3) { start = 24; end = 25; }
      else if (_portalStep == 4) { start = 25; end = 27; }
      else { start = 27; end = 28; }

      var g = CreateGroup();
      for (var pl = start; pl < end; pl++)
      {
        GroupEnumUnitsOfPlayer(g, Player(pl), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          SimpleBot.WaveOps++;
          if (!WaygateIsActive(u))
          {
            continue;
          }

          AiRoutes._portalCandidates.Add(u);
        }
      }

      DestroyGroup(g);
      _portalStep++;
      if (_portalStep < 6)
      {
        return;
      }

      // Keep the previous graph available during collection. Snapshot previous edges so we only invalidate
      // cached BackwardTrees when the live portal graph actually changed.
      _portalStep = 0;
      AiRoutes.Ready();
      if (AiRoutes._padjIn == null)
      {
        AiRoutes._padjIn = new List<int>[AiRouteData.Nodes];
        for (var i = 0; i < AiRouteData.Nodes; i++)
        {
          AiRoutes._padjIn[i] = new List<int>();
        }
      }

      _prevPFrom.Clear();
      _prevPTo.Clear();
      _prevPOwner.Clear();
      _prevPUnit.Clear();
      for (var i = 0; i < AiRoutes._pFrom.Count; i++)
      {
        _prevPFrom.Add(AiRoutes._pFrom[i]);
        _prevPTo.Add(AiRoutes._pTo[i]);
        _prevPOwner.Add(AiRoutes._pOwner[i]);
        _prevPUnit.Add(AiRoutes._pUnit[i]);
      }

      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        AiRoutes._padj[i].Clear();
        AiRoutes._padjIn[i].Clear();
      }

      AiRoutes._pFrom.Clear();
      AiRoutes._pTo.Clear();
      AiRoutes._pCost.Clear();
      AiRoutes._pUnit.Clear();
      AiRoutes._pExitX.Clear();
      AiRoutes._pExitY.Clear();
      AiRoutes._pOwner.Clear();
      foreach (var gate in AiRoutes._portalCandidates)
      {
        if (GetUnitTypeId(gate) != 0 && WaygateIsActive(gate) && GetUnitState(gate, UNIT_STATE_LIFE) > 0.405f)
        {
          AddPortalEdge(gate, WaygateGetDestinationX(gate), WaygateGetDestinationY(gate));
        }
      }
      AiPortals.AddStatic(); // 0.46: the Dark Portal, if WL opened it but it is no live edge (0.45.0: none at 540 min)
      AiPortals.Clean();     // 0.46: tickets of dead units

      var portalsChanged = _prevPFrom.Count != AiRoutes._pFrom.Count;
      for (var i = 0; !portalsChanged && i < AiRoutes._pFrom.Count; i++)
      {
        if (_prevPFrom[i] != AiRoutes._pFrom[i] || _prevPTo[i] != AiRoutes._pTo[i]
            || _prevPOwner[i] != AiRoutes._pOwner[i] || _prevPUnit[i] != AiRoutes._pUnit[i])
        {
          portalsChanged = true;
        }
      }

      if (portalsChanged)
      {
        AiRoutes._portalVersion++;
        AiRouteChains.ClearTrees();
      }
    }

    // one portal edge: waygate u -> its exit (dx, dy). False = no edge (unknown ground, both ends in one area).
    internal static bool AddPortalEdge(unit u, float dx, float dy) => AddPortalEdgeCost(u, dx, dy, 0f);

    // 0.50: extra = cost on top of the walk to / from the ends (ferries: sailing + boarding time as walking distance)
    internal static bool AddPortalEdgeCost(unit u, float dx, float dy, float extra)
    {
      if (u == null || AiRoutes._pUnit.Contains(u))
      {
        return false;
      }

      AiPortals.ApproachOf(u, out var ux, out var uy);
      // 0.46.1: NAVAL waygates are no edge for armies. WL's "Water Passageway" pairs (n03Q / n03S, Neutral Passive) stand
      // on deep water and exit onto water: ships pass the Thandol Span and sail Highbank <-> western Kalimdor through
      // them. Since 0.42 they were graph edges (Dun Modr -> Dragonmaw Gates, Highbank <-> Feralas coast); units could
      // not reach them, and with the 0.46 pseudo-portals they were teleported -- dwarves landed beside the bridge.
      if (IsTerrainPathable(ux, uy, PATHING_TYPE_WALKABILITY) || IsTerrainPathable(dx, dy, PATHING_TYPE_WALKABILITY))
      {
        AiRoutes.NavalSkipped++; // IsTerrainPathable is true when the spot is NOT walkable
        return false;
      }

      var a = AiRoutes.StartNode(ux, uy); // 0.43.2: the AREA of each waygate end (was: nearest node in a straight line --
      var b = AiRoutes.StartNode(dx, dy); // the Emerald Portal at the Thandol bridge got the node across the gorge)
      if (a < 0 || b < 0 || a == b)
      {
        return false;
      }

      var cost = AiRoutes.Dist(AiRouteData.NodeX[a], AiRouteData.NodeY[a], ux, uy) + AiRoutes.PortalCost + extra
                 + AiRoutes.Dist(dx, dy, AiRouteData.NodeX[b], AiRouteData.NodeY[b]);
      AiRoutes._padj[a].Add(AiRoutes._pFrom.Count);
      AiRoutes._padjIn[b].Add(AiRoutes._pFrom.Count);
      AiRoutes._pFrom.Add(a);
      AiRoutes._pTo.Add(b);
      AiRoutes._pCost.Add(cost);
      AiRoutes._pUnit.Add(u);
      AiRoutes._pExitX.Add(dx);
      AiRoutes._pExitY.Add(dy);
      var oid = GetPlayerId(GetOwningPlayer(u));
      var marked = AiPortals.MarkerOwner(u); // 0.73.0: Dalaran's Way Gates (hidden markers, owner + allies)
      AiRoutes._pOwner.Add(marked >= 0 ? marked : oid < 24 && PrivateGate(u) ? oid : -1);
      AiPortals.Watch(u); // 0.46: entry area for the pseudo-portal trigger
      return true;
    }

    internal static bool IsPortalEdgeGate(unit u) => AiRoutes._pUnit.Contains(u);

    // 0.50: only the waygates WL gives to a player on purpose are owner + allies only: the Deeprun Tram (n03B), the
    // Legion Teleporters (n0BE) and the Legion's exterior Demon Portal (n037). Every other waygate is open to all bots,
    // whoever owns it. 0.48.5 game: the six Dark Portal waygates (Neutral Hostile at 5:00) belonged to a player from
    // ~10:00 on -- neither South Alliance nor Outland -- and both sides lost the Dark Portal (Fel Horde and Illidan held
    // in Outland for 10 min with 36 reachable EK targets; Stormwind / Ironforge waited at the rocks).
    private static bool PrivateGate(unit u)
    {
      var t = GetUnitTypeId(u);
      return t == FourCC("n03B") || t == FourCC("n0BE") || t == FourCC("n037");
    }

    internal static bool PortalAllowed(player p, int pe)
    {
      if (!AiFerries.EntryAllowed(p, AiRoutes._pUnit[pe], false))
      {
        return false; // 0.85.7 (N86c): boarding requires a friendly pier (no refusal-counter spam on snapshots)
      }

      var gate = AiRoutes._pUnit[pe];
      if (GetUnitTypeId(gate) == 0 || GetUnitState(gate, UNIT_STATE_LIFE) <= 0.405f)
      {
        return false;
      }

      // 0.73.0: a Dalaran Way Gate marker -- only while its pair is operational, for the gates' owner and allies
      var marked = AiPortals.MarkerOwner(gate);
      if (marked >= 0)
      {
        return p == null || GetPlayerId(p) == marked || IsPlayerAlly(p, Player(marked));
      }
      // 0.71.1: the Legion teleporters (n0BE) are dummies, never an active waygate -- only hidden counts for them
      // (their edges exist only once the Argus quest is complete, AiPortals.AddLegionTeleporters)
      if ((PrivateGate(gate) || GetUnitTypeId(gate) == FourCC("n06Z"))
          && ((GetUnitTypeId(gate) != FourCC("n0BE") && !WaygateIsActive(gate)) || IsUnitHidden(gate)))
      {
        return false;
      }
      var liveOwner = GetPlayerId(GetOwningPlayer(gate));
      var owner = PrivateGate(gate) && liveOwner < 24 ? liveOwner : -1;
      if (owner < 0 || p == null)
      {
        return true;
      }

      return GetPlayerId(p) == owner || IsPlayerAlly(p, Player(owner));
    }

    private static void Components()
    {
      var n = AiRouteData.Nodes;
      if (AiRoutes._comp == null)
      {
        AiRoutes._comp = new int[n];
      }

      for (var i = 0; i < n; i++)
      {
        AiRoutes._comp[i] = i;
      }

      for (var e = 0; e < AiRouteData.Edges; e++)
      {
        if (!WalkEdgeOpen(e))
        {
          continue;
        }

        var a = Root(AiRouteData.EdgeA[e]);
        var b = Root(AiRouteData.EdgeB[e]);
        if (a > b)
        {
          AiRoutes._comp[a] = b; // the smaller index is the root: the same on every client
        }
        else if (b > a)
        {
          AiRoutes._comp[b] = a;
        }
      }

      for (var i = 0; i < n; i++)
      {
        AiRoutes._comp[i] = Root(i);
      }

      AiRoutes._compDirty = false;
    }

    private static int Root(int i)
    {
      var guard = 0;
      while (AiRoutes._comp[i] != i && guard < 10000)
      {
        i = AiRoutes._comp[i];
        guard++;
      }

      return i;
    }

    internal static int CompOfNode(int i)
    {
      if (AiRoutes._comp == null || AiRoutes._compDirty)
      {
        Components();
      }

      return i >= 0 && i < AiRouteData.Nodes ? AiRoutes._comp[i] : -1;
    }

    internal static int CompAt(float x, float y) => CompOfNode(AiRoutes.StartNode(x, y));

    // a readable name: the first CP of the component
    internal static string CompName(int c)
    {
      if (c < 0)
      {
        return "-";
      }

      for (var i = 0; i < AiRouteData.Nodes; i++)
      {
        if (CompOfNode(i) == c && AiRouteData.NodeType[i] != 0)
        {
          return GetObjectName(AiRouteData.NodeType[i]);
        }
      }

      return "area " + I2S(c);
    }

    // 0.46: for "-edges" (draws the generated graph)
    internal static bool WalkEdgeOpen(int e)
    {
      var rock = AiRouteData.EdgeRocks[e];
      return rock < 0 || AiRoutes._rockOpen == null || AiRoutes._rockOpen[rock];
    }

    internal static unit PortalGate(int k) => AiRoutes._pUnit[k];

    internal static float PortalExitX(int k) => AiRoutes._pExitX[k];

    internal static float PortalExitY(int k) => AiRoutes._pExitY[k];
  }
}
