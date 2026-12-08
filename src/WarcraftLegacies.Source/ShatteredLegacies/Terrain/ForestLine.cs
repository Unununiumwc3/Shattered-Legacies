using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  // 0.81.0 (maintainer, the Orcs / Tauren between two fronts): a forest line in Kalimdor; 0.81.1 it runs roughly
  // north-south, from the ridge south-west of the Fountain of Blood to the rocks by Mannoroth
  // (tools/shattered-legacies/terrain/void_layout_0811.py places it: Doodads/Terrain_ForestLine.json).
  // Nobody harvests lumber in this map, but siege and splash kill trees -- so the trees are invulnerable. The night
  // ground west of the line (Astranaar's side) and east of it (Mannoroth's side) do not meet there.
  // Clear() cuts the whole line down (for the event that opens it -- lore: the Warsong logging Ashenvale; not wired
  // yet). The bot's route graph treats the trees as walls (gen_routes.py); after Clear() it needs the rock-like live
  // check (open).
  internal static class ForestLine
  {
    // the line's centre (same as void_layout_0811.FOREST2) and its half width + a margin for the jitter
    private static readonly float[] LineX = { -14336f, -14016f, -13568f, -13120f, -12736f, -12544f };
    private static readonly float[] LineY = { -128f, 384f, 1024f, 1664f, 2240f, 2432f };
    private const float Reach = 320f + 96f;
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
      var r = Rect(-14336f - Reach, -128f - Reach, -12544f + Reach, 2432f + Reach);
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
