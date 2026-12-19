using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.85.1 (maintainer, the new layout): the aqir tunnel -- a short-distance portal pair through the hill between
  /// Ahn'Qiraj's outer terrace and Uldum, like WL's Grim Batol Tunnels. The hill is unchanged; the qiraji dug beneath
  /// it (lore spirit: the aqir that rose under Uldum). Open from the start, for everyone, invulnerable. The bots take it
  /// as a portal edge (every active waygate is one, AiRouteLive.CheckPortals). A shortcut for now -- if Ahn'Qiraj
  /// reaches the Tauren too early through it, it can be closed or opened later (docs/TODO.md N80).
  /// 0.85.5 (maintainer: "these are the existing assets -- make these the aqir portals"): the tunnel's ends ARE the map's
  /// own assets, like WL's Grim Batol Tunnels: the crater ramp on the hill's west face (Silithus side, stock BRcr) and the
  /// cave in its east face (Uldum side, doodad D02O). terrain/layout_0855.py removes the two doodads; the gates (nZvu
  /// with the crater's model, nZu1 with the cave's -- content/void_dungeons.py) stand on their spots with their facings.
  /// No portal glow, no second asset.
  /// </summary>
  internal static class AqirTunnel
  {
    internal const float WestX = -15835f;   // Silithus' side: the crater ramp on the hill's west face (BRcr)
    internal const float WestY = -17322f;
    private const float WestFacing = 104.5f; // the doodad's rotation, 1.824 rad
    internal const float EastX = -15145f;   // Uldum's side: the cave in the hill's east face (D02O)
    internal const float EastY = -17478f;
    private const float EastFacing = 327f;   // the doodad's rotation, 5.707 rad
    internal const float WestOutX = -16100f;  // where travellers come out (open ground at each foot of the hill)
    internal const float WestOutY = -17322f;
    internal const float EastOutX = -14900f;
    internal const float EastOutY = -17478f;

    internal static void Setup()
    {
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var west = CreateUnit(passive, DungeonObjects.AqirTunnel, WestX, WestY, WestFacing);
      var east = CreateUnit(passive, DungeonObjects.AqirTunnelCave, EastX, EastY, EastFacing);
      SetUnitInvulnerable(west, true);
      SetUnitInvulnerable(east, true);
      WaygateSetDestination(west, EastOutX, EastOutY);
      WaygateActivate(west, true);
      // 0.85.7 (N84): west crater ramp stands on unwalkable cell 0x4E; register walkable approach point at WestOut
      // without moving the visible gate unit so bots route through the tunnel both ways.
      AiApi.SetPortalApproach(west, WestOutX, WestOutY);
      WaygateSetDestination(east, WestOutX, WestOutY);
      WaygateActivate(east, true);
    }
  }
}
