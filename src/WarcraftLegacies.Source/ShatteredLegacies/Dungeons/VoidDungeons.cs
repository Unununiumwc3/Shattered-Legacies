using MacroTools.PreplacedWidgets;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Dungeons
{
  // 0.83.0, void-area dungeons (FEATURES.md "Void dungeons"): three 24p dungeons copied into the void
  // (tools/shattered-legacies/terrain/copy_area.py), each reached through one waygate pair:
  //   - Nazjatar     (24p Nazjatar)                         circle by WL's Nazjatar CP beside the Maelstrom
  //   - Shadowforge  (24p Blackrock Depths / Molten Core)   WL's Shadowforge City building (Awrp since 0.84)
  //   - Deadmines    (24p Temple of Ahn'Qiraj, redecorated as a mine in 0.84)   a gold mine in Westfall
  // Their CPs are preplaced (DungeonObjects, Neutral Hostile, tools/shattered-legacies/content/void_dungeons.py).
  // 0.84 (maintainer): SHUT until the fallback that lives there arrives -- the extra CPs' gold would upset the balance
  // otherwise. The gates stand from the start (visible, invulnerable, closed): Nazjatar opens for the naga of Azshara
  // (Sentinels' fallback, Timelines/Factions/Nazjatar), Shadowforge for the Dark Iron (Ironforge's, 0.86), the
  // Deadmines for the Defias (Stormwind's, 0.85, Timelines/Factions/Defias). The Undercity is the fourth:
  // Factions/Forsaken/ForsakenUndercity.
  // 0.87.0 (maintainer): two more --
  //   - Timbermaw Hold (a Felwood glade copied into the void east of Shadowforge): the Furbolgs' den, its entrance the
  //     Totem Lodge of Ursoc by Nordrassil, the Shrine of Ursoc inside (their HQ / altar) -- opens for the Furbolgs
  //   - the Exodar (its Azuremyst base moved into the western void, tools/shattered-legacies/terrain/exodar_move.py):
  //     the inside of the ship; its entrance is the ship itself, which lands and flies (Factions/Draenei/ExodarShip)
  internal static class VoidDungeons
  {
    internal static Instance Nazjatar;
    internal static Instance Shadowforge;
    internal static Instance Deadmines;
    internal static Instance Timbermaw;
    internal static Instance Exodar;
    internal static Instance Deepholm;
    internal static Instance AzjolNerub;

    internal static void Setup()
    {
      // a moment after WL's setup (like the Undercity: nothing it hides or hands out at setup may catch the gates)
      var t = CreateTimer();
      TimerStart(t, 1f, false, () =>
      {
        DestroyTimer(t);
        Build();
      });
    }

    private static void Build()
    {
      var circle = DungeonObjects.GatewayCircle;
      // copy rectangle (with its wall); inner gate, arrival
      // 0.81.1 (the void rearranged, tools/shattered-legacies/terrain/void_layout_0811.py): between Outland and Argus
      Nazjatar = Make("Nazjatar", new Rectangle(9472f, -32000f, 17280f, -26624f), circle, 14144f, -30080f,
        14144f, -30336f);
      Nazjatar.PlaceEntrance(circle, -3744f, -3552f, -3744f, -3808f);

      Shadowforge = Make("Shadowforge", new Rectangle(-20736f, 21120f, -14208f, 24832f), circle, -16928f, 23230f,
        -16928f, 22980f); // 0.81.1: 3712 east
      if (AllPreplacedWidgets.Units.TryGetAll(UNIT_H01O_SHADOWFORGE_CITY_IRONFORGE_OTHER, out var cities)
          && cities.Count > 0)
      {
        Shadowforge.UseEntrance(cities[0], 11400f, -9336f);
      }

      Deadmines = Make("Deadmines", new Rectangle(-28672f, 16512f, -24576f, 25088f), circle, -27936f, 24096f,
        -27936f, 23840f); // 0.81.2: the north-west corner (void_layout_0812.py)
      Deadmines.PlaceEntrance(DungeonObjects.DeadminesEntrance, 7721f, -17503f, 7721f, -17253f);

      Timbermaw = new Instance("Timbermaw Hold", new Rectangle(-23808f, 13056f, -21760f, 14976f), circle, -22116f,
        14260f, -22116f, 14010f); // 0.81.1: east of the Exodar
      Timbermaw.Prepare(new[] { FurbolgObjects.Shrine }, new[] { FurbolgFallback.ShrineX },
        new[] { FurbolgFallback.ShrineY });
      Timbermaw.PlaceEntrance(FurbolgObjects.Lodge, FurbolgFallback.LodgeX, FurbolgFallback.LodgeY,
        FurbolgFallback.LodgeX, FurbolgFallback.LodgeY - 260f);
      SetUnitOwner(Timbermaw.Entrance, Player(26), true); // Neutral Extra like before (README): visible, a building

      // the ship is placed when the Draenei arrive (ExodarShip.Land); exit airlock at (-25718, 14029) (0.81.1: 384 west;
      // 0.81.2: 1152 south)
      Exodar = new Instance("The Exodar", new Rectangle(-28672f, 11648f, -25472f, 14976f), circle, -25718f, 14029f,
        -25974f, 14029f);
      Exodar.Prepare(new int[0], new float[0], new float[0]);

      // Deepholm: 0.81.0 moved into the void west of Kalimdor; 0.81.1 rebuilt longer after the maintainer's blueprint;
      // 0.81.2 (tools/shattered-legacies/terrain/void_layout_0812.py): the Twilight's Hammer start in the Stonecore
      // (south), Deathwing's forge on the Crimson Expanse above it, the gate in the exit chamber in the north-west. The
      // rift opens when the Twilight's Hammer holds Lorthuna's Gate and has the Ritual of the Rift (DeepholmEvent).
      Deepholm = Make("Deepholm", new Rectangle(-28416f, -1920f, -23552f, 10368f), circle, -27616f, 9730f,
        -27616f, 9474f);

      // 0.81.2 (maintainer): Azjol-Nerub at the bottom of the void, walkable from the Nerubian Tunnels (the Gilded Gate);
      // its door to Northrend: the inner gate at the arch on its east side, the world entrance by the Icecrown gate
      // beside Sapphiron's lair. Open from the start (the Spider Kingdom is contested: AzjolNerub.cs).
      AzjolNerub = Make("Azjol-Nerub", new Rectangle(-23168f, -31744f, -16640f, -24704f), circle, -17780f, -29847f,
        -18036f, -29847f);
      AzjolNerub.PlaceEntrance(circle, -2728f, 18824f, -2760f, 18470f);
      Open(AzjolNerub);
      AzjolNerubSeat.Setup();
    }

    private static Instance Make(string name, Rectangle area, int gateType, float gateX, float gateY, float arriveX,
      float arriveY)
    {
      var dungeon = new Instance(name, area, gateType, gateX, gateY, arriveX, arriveY);
      dungeon.Prepare(new int[0], new float[0], new float[0]);
      return dungeon;
    }

    // a fallback arrives: its dungeon's gates open (the gates stay Neutral Passive)
    internal static void Open(Instance dungeon)
    {
      if (dungeon != null && !dungeon.IsOpen)
      {
        dungeon.Open(Player(PLAYER_NEUTRAL_PASSIVE));
      }
    }
  }
}
