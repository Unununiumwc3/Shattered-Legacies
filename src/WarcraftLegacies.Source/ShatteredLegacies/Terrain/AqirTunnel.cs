using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.85.1 (maintainer, the new layout): the aqir tunnel -- a short-distance portal pair through the hill between
  /// Ahn'Qiraj's outer terrace and Uldum, like WL's Grim Batol Tunnels. The hill is unchanged (its two caves were
  /// decoration only); the qiraji dug beneath it (lore spirit: the aqir that rose under Uldum). Open from the start,
  /// for everyone, invulnerable. The bots take it as a portal edge (every active waygate is one,
  /// AiRouteLive.CheckPortals). A shortcut for now -- if Ahn'Qiraj reaches the Tauren too early through it, it can be
  /// closed or opened later (docs/TODO.md N80).
  /// </summary>
  internal static class AqirTunnel
  {
    internal const float WestX = -17408f;   // Ahn'Qiraj's side, in front of the silithid archway
    internal const float WestY = -17536f;
    internal const float EastX = -14720f;   // Uldum's side, by the cave
    internal const float EastY = -17408f;
    private const float Arrive = 256f;      // travellers come out this far south of the other end (open ground)

    internal static void Setup()
    {
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var west = CreateUnit(passive, DungeonObjects.AqirTunnel, WestX, WestY, 270f);
      var east = CreateUnit(passive, DungeonObjects.AqirTunnel, EastX, EastY, 270f);
      SetUnitInvulnerable(west, true);
      SetUnitInvulnerable(east, true);
      WaygateSetDestination(west, EastX, EastY - Arrive);
      WaygateActivate(west, true);
      WaygateSetDestination(east, WestX, WestY - Arrive);
      WaygateActivate(east, true);
    }
  }
}
