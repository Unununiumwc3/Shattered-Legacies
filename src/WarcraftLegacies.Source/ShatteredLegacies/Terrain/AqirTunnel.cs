using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.85.1 (maintainer, the new layout): the aqir tunnel -- a short-distance portal pair through the hill between
  /// Ahn'Qiraj's outer terrace and Uldum, like WL's Grim Batol Tunnels. The hill is unchanged; the qiraji dug beneath
  /// it (lore spirit: the aqir that rose under Uldum). Open from the start, for everyone, invulnerable. The bots take it
  /// as a portal edge (every active waygate is one, AiRouteLive.CheckPortals). A shortcut for now -- if Ahn'Qiraj
  /// reaches the Tauren too early through it, it can be closed or opened later (docs/TODO.md N80).
  /// 0.85.2 (maintainer): the tunnel's ends are the map's own assets -- the silithid archway on Ahn'Qiraj's side
  /// (doodad D05M at -17263, -17544) and the cave in the hill's east face on Uldum's side (doodad D02O at -15145,
  /// -17478); both stay where they are. The gates (nZvu) stand in them with a small portal glow instead of a second
  /// cave model (content/void_dungeons.py).
  /// </summary>
  internal static class AqirTunnel
  {
    internal const float WestX = -17263f;   // Ahn'Qiraj's side: in the silithid archway
    internal const float WestY = -17544f;
    internal const float EastX = -15000f;   // Uldum's side: at the cave's mouth (the cave itself blocks the ground)
    internal const float EastY = -17478f;
    internal const float WestOutX = -17263f;  // where travellers come out (open ground, map_query: walkable)
    internal const float WestOutY = -17760f;
    internal const float EastOutX = -14850f;
    internal const float EastOutY = -17478f;

    internal static void Setup()
    {
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var west = CreateUnit(passive, DungeonObjects.AqirTunnel, WestX, WestY, 270f);
      var east = CreateUnit(passive, DungeonObjects.AqirTunnel, EastX, EastY, 270f);
      SetUnitInvulnerable(west, true);
      SetUnitInvulnerable(east, true);
      WaygateSetDestination(west, EastOutX, EastOutY);
      WaygateActivate(west, true);
      WaygateSetDestination(east, WestOutX, WestOutY);
      WaygateActivate(east, true);
    }
  }
}
