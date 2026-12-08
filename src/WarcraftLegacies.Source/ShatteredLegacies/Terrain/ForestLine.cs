using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  // 0.81.0 (maintainer, the Orcs / Tauren between two fronts): a forest line across Kalimdor south of Astranaar and
  // the Fountain of Blood (tools/shattered-legacies/terrain/terrain_081.py places it: Doodads/Terrain_ForestLine.json).
  // Nobody harvests lumber in this map, but siege and splash kill trees -- so the trees are invulnerable. The night
  // elves meet the Horde in the east corridor (Ashenvale <-> Orgrimmar) and the west corridor (Stonetalon / Desolace).
  // Clear() cuts the whole line down (for the event that opens it -- lore: the Warsong logging Ashenvale; not wired
  // yet). The bot's route graph treats the trees as walls (gen_routes.py); after Clear() it needs the rock-like live
  // check (open).
  internal static class ForestLine
  {
    // the line's centre (same as terrain_081.FOREST) and its half width + a margin for the jitter
    private static readonly float[] LineX = { -18176f, -17280f, -16384f, -15488f, -14592f, -13696f, -12800f, -11904f, -11008f };
    private static readonly float[] LineY = { 64f, 160f, 224f, 192f, 192f, 224f, 256f, 320f, 352f };
    private const float Reach = 352f + 96f;
    private static readonly int TreeWall = FourCC("ATtr");
    private static readonly int Canopy = FourCC("ATtc");

    internal static bool IsStanding { get; private set; }

    internal static void Setup()
    {
      var n = Each(false);
      IsStanding = n > 0;
      AiApi.LogPin("forest line: " + I2S(n) + " invulnerable trees");
    }

    // the event that opens Kalimdor's middle again: every tree of the line dies
    internal static void Clear()
    {
      Each(true);
      IsStanding = false;
    }

    // every living tree of the line: invulnerable, or (kill) cut down
    private static int Each(bool kill)
    {
      var count = 0;
      var r = Rect(-18176f - Reach, -400f, -11008f + Reach, 800f);
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        var type = GetDestructableTypeId(d);
        if ((type == TreeWall || type == Canopy) && GetDestructableLife(d) > 0f
            && OnLine(GetDestructableX(d), GetDestructableY(d)))
        {
          SetDestructableInvulnerable(d, !kill);
          if (kill)
          {
            KillDestructable(d);
          }

          count++;
        }
      });
      RemoveRect(r);
      return count;
    }

    private static bool OnLine(float x, float y)
    {
      for (var i = 0; i + 1 < LineX.Length; i++)
      {
        var vx = LineX[i + 1] - LineX[i];
        var vy = LineY[i + 1] - LineY[i];
        var t = ((x - LineX[i]) * vx + (y - LineY[i]) * vy) / (vx * vx + vy * vy);
        t = t < 0f ? 0f : t > 1f ? 1f : t;
        var dx = x - LineX[i] - t * vx;
        var dy = y - LineY[i] - t * vy;
        if (dx * dx + dy * dy <= Reach * Reach)
        {
          return true;
        }
      }

      return false;
    }
  }
}
