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
  // a 6x6 building, the samples never hit one, and every Mustering Hall was sent to a far Control Point.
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

    // WC3 centres a building on the build grid: an odd number of 64-tiles (6x6, 10x10 cells) on 32 mod 64, an even
    // number (4x4, 8x8, 12x12) on 0 mod 64 -- checked against the map's preplaced buildings.
    internal static float Snap(float v, int halfWidth)
    {
      var offset = (halfWidth / 32) % 2 != 0 ? 32f : 0f;
      return R2I((v - offset + 65536f) / Tile + 0.5f) * Tile - 65536f + offset;
    }

    // Every 32-unit pathing cell of the footprint is buildable and walkable (x, y already snapped).
    internal static bool GroundOpen(float x, float y, int halfWidth, bool standard)
    {
      for (var dx = 16 - halfWidth; dx < halfWidth; dx += 32)
      {
        for (var dy = 16 - halfWidth; dy < halfWidth; dy += 32)
        {
          if (IsTerrainPathable(x + dx, y + dy, PATHING_TYPE_WALKABILITY)
              || (standard && IsTerrainPathable(x + dx, y + dy, PATHING_TYPE_BUILDABILITY)))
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
            && scan.HalfWidth == sites.HalfWidth)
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
          if (AiBuildSites.StructureClear(x, y, sites.HalfWidth) && AiBuildSites.SiteSafe(p, sites, x, y))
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
      if (GroundOpen(x, y, scan.HalfWidth, true) && AiRouteLive.CompAt(x, y) == scan.Component
          && AiBuildSites.AnyExit(x, y, scan.HalfWidth) && AiBuildSites.ShortWalk(scan.AnchorX, scan.AnchorY, x, y))
      {
        scan.X.Add(x);
        scan.Y.Add(y);
      }
    }
  }
}
