using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  // 0.81.1 (maintainer): two sealed passages, each a row of seven rocks (LTrc, 128 apart) that
  // tools/shattered-legacies/terrain/void_layout_0811.py places:
  //   Deepholm -> Ny'alotha: the passage south of Deepholm's west wall (Doodads/Dungeon_Deepholm.json);
  //   Ahn'Qiraj -> the Nerubian Tunnels: the tunnel mouth in Ahn'Qiraj's west wall (Doodads/Dungeon_NerubianTunnels.json).
  // The rocks are invulnerable from the start; Open(seal) kills them. 0.81.2: Ahn'Qiraj's quest "The Sundered Tunnels"
  // opens the tunnels (Dungeons/AzjolNerub.cs); the Ny'alotha seal has no event yet. The bot's route graph keeps a
  // route across rocks (gen_routes.py: a rock group) closed while they stand.
  // 0.83.1 (maintainer): the tunnels' other end -- four rocks across the mouth into Azjol-Nerub (x -23936,
  // y -31072..-31456, void_layout_0831.py); the tunnels were open from the Spider Kingdom. Opening the Nerubian
  // Tunnels opens both ends.
  // 0.85.2 (maintainer): the Ahn'Qiraj seal moved from Ahn'Qiraj's west wall (Kith'ix's Delve's mouth) to the tunnel
  // behind the Ruins of Azj'Aqir (six rocks at y -26000, terrain/layout_0852.py): Ahn'Qiraj, Kith'ix's Delve, the Ruins
  // and the Black Empire's way in meet from the start; the road on to the Gilded Gate stays sealed.
  internal static class Seals
  {
    internal const int Nyalotha = 0;
    internal const int NerubianTunnels = 1;
    private const int NerubianTunnelsAzjol = 2; // opens with NerubianTunnels

    // per seal: the rocks' bounding box (centres) + a margin
    private static readonly float[] MinX = { -24448f, -25432f, -23936f };
    private static readonly float[] MinY = { -4096f, -26000f, -31456f };
    private static readonly float[] MaxX = { -23680f, -24792f, -23936f };
    private static readonly float[] MaxY = { -4096f, -26000f, -31072f };
    private const float Margin = 64f;
    private static readonly int Rock = FourCC("LTrc");

    private static readonly bool[] Closed = { false, false, false };

    internal static bool IsClosed(int seal) => Closed[seal] || (seal == NerubianTunnels && Closed[NerubianTunnelsAzjol]);

    internal static void Setup()
    {
      for (var seal = 0; seal < Closed.Length; seal++)
      {
        var n = Each(seal, false);
        Closed[seal] = n > 0;
        AiApi.LogPin("seal " + I2S(seal) + ": " + I2S(n) + " invulnerable rocks");
      }
    }

    // 0.89.5: removes the 6 northern LTrc rocks at y=-26000 visually so AqTunnelExcavation's 50-step unselectable
    // debris corridor & marching diggers take over physically, while keeping Closed[NerubianTunnels] = true until step 50/50.
    internal static void ClearNerubianNorthVisualRocks()
    {
      Each(NerubianTunnels, true);
    }

    // the event that opens a passage: its rocks die
    internal static void Open(int seal)
    {
      Each(seal, true);
      Closed[seal] = false;
      if (seal == NerubianTunnels)
      {
        Each(NerubianTunnelsAzjol, true);
        Closed[NerubianTunnelsAzjol] = false;
      }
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
