using System.Collections.Generic;

namespace WarcraftLegacies.Source.Ai
{
  // 0.88.3: one home search per anchor and footprint; kept over visits (see AiBuildState.Scans).
  internal sealed class AiBuildScan
  {
    internal float AnchorX;
    internal float AnchorY;
    internal int Component;
    internal int HalfWidth;
    internal bool NeedsBuildable;
    internal int Ring;       // next tile to test: square ring around the anchor ...
    internal int Step;       // ... and position on it
    internal bool Complete;  // every tile up to MaxRing was tested
    internal int NextCheck;  // next entry of X / Y for the changing checks (structures, enemies, projects)
    internal float FullUntil;
    internal readonly List<float> X = new(); // tiles whose ground is buildable (terrain does not change)
    internal readonly List<float> Y = new();
  }

  // 0.88.3: exhaustive, nearest-first search on WC3's 64-unit build grid for tight homes. The ring search in
  // AiBuildSites samples ~96 points; at Menethil Harbour only 5 grid positions (one real slot) on the whole island take
  // a 6x6 building on standard ground, the samples never hit one, and every Mustering Hall was sent to a far Control Point.
  // The work is spread over visits; an unfinished search means "wait", never "home is full".
  internal static class AiBuildGrid
  {
    private const int Tile = 64;
    private const int MaxRing = 38;           // 38 tiles = 2432 units around the anchor
    private const int TilesPerVisit = 800;
    private const int ChecksPerVisit = 40;    // unit group enumerations
    private const float FullPause = 20f;      // do not repeat a finished search for every type of one visit
    private const int MaxScans = 24;
    private const int WantedSites = 4;
    private const int LaneCells = 3;          // free way around a new building: 3 x 32

    // what stands around the site in question (centre, half width): structures, ordered buildings, blockers
    private static List<float> _nearX = new();
    private static List<float> _nearY = new();
    private static List<int> _nearHalf = new();
    private static Dictionary<int, int> _blockers; // destructable type -> half width of its pathing

    // WC3 centres a building on the build grid: an odd number of 64-tiles (6x6, 10x10 cells) on 32 mod 64, an even
    // number (4x4, 8x8, 12x12) on 0 mod 64 -- checked against the map's preplaced buildings.
    internal static float Snap(float v, int halfWidth)
    {
      var offset = (halfWidth / 32) % 2 != 0 ? 32f : 0f;
      return R2I((v - offset + 65536f) / Tile + 0.5f) * Tile - 65536f + offset;
    }

    // Every 32-unit pathing cell of the footprint is walkable, and buildable if asked (x, y already snapped). Nearly all
    // buildings of this map may stand on ANY walkable ground: their "Placement Prevented By" (upap) is "unwalkable",
    // stock WC3 says "unbuildable" (AiBuildData.NeedsBuildable).
    internal static bool GroundOpen(float x, float y, int halfWidth, bool buildable)
    {
      for (var dx = 16 - halfWidth; dx < halfWidth; dx += 32)
      {
        for (var dy = 16 - halfWidth; dy < halfWidth; dy += 32)
        {
          if (IsTerrainPathable(x + dx, y + dy, PATHING_TYPE_WALKABILITY)
              || (buildable && IsTerrainPathable(x + dx, y + dy, PATHING_TYPE_BUILDABILITY)))
          {
            return false;
          }
        }
      }
      return true;
    }

    internal static AiBuildScan Find(AiBuildState state, AiBuildCandidates sites)
    {
      for (var i = 0; i < state.Scans.Count; i++)
      {
        var scan = state.Scans[i];
        if (scan.AnchorX == sites.AnchorX && scan.AnchorY == sites.AnchorY && scan.Component == sites.Component
            && scan.HalfWidth == sites.HalfWidth && scan.NeedsBuildable == sites.NeedsBuildable)
        {
          return scan;
        }
      }
      return null;
    }

    // Adds up to four sites. sites.Searching = the search has not seen every tile yet.
    internal static void Search(player p, AiBuildState state, AiBuildCandidates sites)
    {
      var scan = Find(state, sites);
      if (scan == null)
      {
        scan = new AiBuildScan();
        scan.AnchorX = sites.AnchorX;
        scan.AnchorY = sites.AnchorY;
        scan.Component = sites.Component;
        scan.HalfWidth = sites.HalfWidth;
        scan.NeedsBuildable = sites.NeedsBuildable;
        if (state.Scans.Count >= MaxScans)
        {
          state.Scans.RemoveAt(0);
        }
        state.Scans.Add(scan);
      }
      if (SimpleBot.Clock < scan.FullUntil)
      {
        return;
      }
      while (true)
      {
        while (scan.NextCheck < scan.X.Count)
        {
          if (state.ChecksThisVisit >= ChecksPerVisit)
          {
            sites.Searching = sites.X.Count == 0;
            return; // NextCheck stays: the next visit goes on here
          }
          var x = scan.X[scan.NextCheck];
          var y = scan.Y[scan.NextCheck];
          scan.NextCheck++;
          if (AiBuildSites.IsBadSite(state, x, y) || AiBuildSites.OverlapsProject(state, x, y, sites.HalfWidth))
          {
            continue;
          }
          state.ChecksThisVisit++;
          SimpleBot.ProdOps++;
          if (AiBuildSites.StructureClear(x, y, sites.HalfWidth) && AiBuildSites.SiteSafe(p, sites, x, y)
              && PassageOpen(state, x, y, sites.HalfWidth))
          {
            sites.X.Add(x);
            sites.Y.Add(y);
            if (sites.X.Count == WantedSites)
            {
              scan.NextCheck = 0; // the next building starts at the nearest tile again
              return;
            }
          }
        }
        if (scan.Complete || sites.X.Count > 0)
        {
          break;
        }
        if (state.TilesThisVisit >= TilesPerVisit)
        {
          sites.Searching = true;
          return;
        }
        NextTile(state, scan);
      }
      scan.NextCheck = 0;
      if (sites.X.Count == 0)
      {
        scan.FullUntil = SimpleBot.Clock + FullPause;
      }
    }

    // The free ground around the footprint is one connected piece, so nothing that walked through here is cut off: a
    // building on walkable ground could close a bridge, a street or a gate. Also refuses sites on trees and invisible
    // pathing blockers (destructables: IsTerrainPathable does not know them).
    internal static bool PassageOpen(AiBuildState state, float x, float y, int halfWidth)
    {
      CollectNear(state, x, y, halfWidth);
      for (var i = 0; i < _nearX.Count; i++)
      {
        if (Covers(i, x, y, halfWidth))
        {
          return false;
        }
      }
      var open = 0;
      var pieces = 0;
      var first = false;
      var last = false;
      var any = false;
      for (var side = 0; side < 4; side++)
      {
        // clockwise: north side west -> east, east side north -> south, south side, west side; each with its corner
        var sx = side == 1 ? 1 : (side == 3 ? -1 : 0);
        var sy = side == 0 ? 1 : (side == 2 ? -1 : 0);
        for (var k = 16 - halfWidth; k <= halfWidth + 16; k += 32) // the last step is the corner
        {
          var corner = k >= halfWidth;
          var free = corner
            ? LaneFree(x + (sx + sy) * halfWidth, y + (sy - sx) * halfWidth, sx + sy, sy - sx)
            : LaneFree(x + sx * halfWidth + sy * k, y + sy * halfWidth - sx * k, sx, sy);
          if (!any)
          {
            any = true;
            first = free;
          }
          else if (free && !last)
          {
            pieces++;
          }
          if (free)
          {
            open++;
          }
          last = free;
        }
      }
      if (first && !last)
      {
        pieces++;
      }
      return open >= 3 && pieces <= 1;
    }

    private static bool Covers(int i, float x, float y, int halfWidth)
    {
      var space = _nearHalf[i] + halfWidth;
      return x > _nearX[i] - space && x < _nearX[i] + space && y > _nearY[i] - space && y < _nearY[i] + space;
    }

    private static bool LaneFree(float x, float y, int dx, int dy)
    {
      for (var c = 0; c < LaneCells; c++)
      {
        var px = x + (16 + 32 * c) * dx;
        var py = y + (16 + 32 * c) * dy;
        if (IsTerrainPathable(px, py, PATHING_TYPE_WALKABILITY))
        {
          return false;
        }
        for (var i = 0; i < _nearX.Count; i++)
        {
          if (Covers(i, px, py, 0))
          {
            return false;
          }
        }
      }
      return true;
    }

    private static void AddNear(float x, float y, int halfWidth)
    {
      _nearX.Add(x);
      _nearY.Add(y);
      _nearHalf.Add(halfWidth);
    }

    private static void CollectNear(AiBuildState state, float x, float y, int halfWidth)
    {
      _nearX.Clear();
      _nearY.Clear();
      _nearHalf.Clear();
      var reach = halfWidth + LaneCells * 32f;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, (reach + 256f) * 1.42f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_STRUCTURE) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          AddNear(GetUnitX(u), GetUnitY(u), AiBuildSites.HalfWidth(GetUnitTypeId(u)));
        }
      }
      DestroyGroup(g);
      for (var k = 0; k < state.Projects.Count; k++)
      {
        var project = state.Projects[k];
        if (project.Building == null)
        {
          AddNear(project.X, project.Y, AiBuildSites.HalfWidth(project.Type));
        }
      }
      var r = Rect(x - reach - 64f, y - reach - 64f, x + reach + 64f, y + reach + 64f);
      EnumDestructablesInRect(r, null, AddBlocker);
      RemoveRect(r);
    }

    private static void AddBlocker()
    {
      if (_blockers == null)
      {
        // same sizes as tools/shattered-legacies/ai/gen_routes.py
        _blockers = new Dictionary<int, int>();
        _blockers[FourCC("YTpb")] = 32;
        _blockers[FourCC("YTlb")] = 32;
        _blockers[FourCC("B009")] = 32;
        _blockers[FourCC("YTpc")] = 64;
        _blockers[FourCC("Ytlc")] = 64;
        _blockers[FourCC("YTlc")] = 64;
        _blockers[FourCC("LTrc")] = 64;
      }
      var d = GetEnumDestructable();
      if (GetDestructableLife(d) <= 0f)
      {
        return;
      }
      var type = GetDestructableTypeId(d);
      if (_blockers.TryGetValue(type, out var half))
      {
        AddNear(GetDestructableX(d), GetDestructableY(d), half);
      }
      else if (IsTree(type))
      {
        AddNear(GetDestructableX(d), GetDestructableY(d), 32);
      }
    }

    // '?T??' = a tree; 'YT??' = blockers (the ground ones are in the table, the others stop flyers only)
    private static bool IsTree(int type)
    {
      return (type / 65536) % 256 == 84 && type / 16777216 != 89;
    }

    private static void NextTile(AiBuildState state, AiBuildScan scan)
    {
      var k = scan.Ring;
      var dx = 0;
      var dy = 0;
      if (k > 0)
      {
        var side = scan.Step / (2 * k);
        var t = scan.Step % (2 * k);
        dx = side == 0 ? t - k : (side == 1 ? k : (side == 2 ? k - t : -k));
        dy = side == 0 ? k : (side == 1 ? k - t : (side == 2 ? -k : t - k));
      }
      scan.Step++;
      if (scan.Step >= 8 * k)
      {
        scan.Step = 0;
        scan.Ring++;
        scan.Complete = scan.Ring > MaxRing;
      }
      state.TilesThisVisit++;
      SimpleBot.ProdOps++;
      AiBuilder.SiteProbes++;
      var x = Snap(scan.AnchorX, scan.HalfWidth) + dx * Tile;
      var y = Snap(scan.AnchorY, scan.HalfWidth) + dy * Tile;
      if (GroundOpen(x, y, scan.HalfWidth, scan.NeedsBuildable) && AiRouteLive.CompAt(x, y) == scan.Component
          && AiBuildSites.ShortWalk(scan.AnchorX, scan.AnchorY, x, y))
      {
        scan.X.Add(x);
        scan.Y.Add(y);
      }
    }
  }
}
