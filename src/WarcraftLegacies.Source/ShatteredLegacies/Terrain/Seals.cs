using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  // 0.81.1 (maintainer): two sealed passages, each a row of seven rocks (LTrc, 128 apart) that
  // tools/shattered-legacies/terrain/void_layout_0811.py places:
  //   Deepholm -> Ny'alotha: the passage south of Deepholm's west wall (Doodads/Dungeon_Deepholm.json);
  //   Ahn'Qiraj -> the Nerubian Tunnels: the tunnel mouth in Ahn'Qiraj's west wall (Doodads/Dungeon_NerubianTunnels.json).
  // The rocks are invulnerable from the start; Open(seal) kills them (for the events that open the passages; not wired
  // yet). The bot's route graph keeps a route across rocks (gen_routes.py: a rock group) closed while they stand.
  // Deepholm's rocks on the blocked ramp to Deathwing's hill are NOT a seal: players may break those.
  internal static class Seals
  {
    internal const int Nyalotha = 0;
    internal const int NerubianTunnels = 1;

    // per seal: the rocks' bounding box (centres) + a margin
    private static readonly float[] MinX = { -24448f, -24576f };
    private static readonly float[] MinY = { -4096f, -18304f };
    private static readonly float[] MaxX = { -23680f, -24576f };
    private static readonly float[] MaxY = { -4096f, -17536f };
    private const float Margin = 64f;
    private static readonly int Rock = FourCC("LTrc");

    private static readonly bool[] Closed = { false, false };

    internal static bool IsClosed(int seal) => Closed[seal];

    internal static void Setup()
    {
      for (var seal = 0; seal < Closed.Length; seal++)
      {
        var n = Each(seal, false);
        Closed[seal] = n > 0;
        AiApi.LogPin("seal " + I2S(seal) + ": " + I2S(n) + " invulnerable rocks");
      }
    }

    // the event that opens a passage: its rocks die
    internal static void Open(int seal)
    {
      Each(seal, true);
      Closed[seal] = false;
    }

    private static int Each(int seal, bool kill)
    {
      var count = 0;
      var r = Rect(MinX[seal] - Margin, MinY[seal] - Margin, MaxX[seal] + Margin, MaxY[seal] + Margin);
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        if (GetDestructableTypeId(d) == Rock && GetDestructableLife(d) > 0f)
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
  }
}
