using MacroTools.PreplacedWidgets;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Dungeons
{
  // 0.83.0, void-area dungeons (FEATURES.md "Void dungeons"): three 24p dungeons copied into the void
  // (tools/shattered-legacies/terrain/copy_area.py), each reached through one waygate pair:
  //   - Nazjatar     (24p Nazjatar)                         circle at Zin-Azshari (0.85.1: WL's Nazjatar CP, moved north-west of the Maelstrom)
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
    internal static Instance WailingCaverns;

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
      // 0.85.1: at Zin-Azshari (layout_0851.py, +6016); 0.85.2 (maintainer): on the ruins' big mosaic circle (doodad
      // D00P at -4556, 1159), the way out 240 north of it
      Nazjatar.PlaceEntrance(circle, -4556f, 1159f, -4556f, 1400f);

      Shadowforge = Make("Shadowforge", new Rectangle(-20736f, 21120f, -14208f, 24832f), circle, -16928f, 23230f,
        -16928f, 22980f); // 0.81.1: 3712 east
      if (AllPreplacedWidgets.Units.TryGetAll(UNIT_H01O_SHADOWFORGE_CITY_IRONFORGE_OTHER, out var cities)
          && cities.Count > 0)
      {
        Shadowforge.UseEntrance(cities[0], 11400f, -9336f);
        // 0.88.1: h01O has a solid 8x8Round.tga center -> set walkable portal approach so AiRouteLive adds surface->interior edge
        AiApi.SetPortalApproach(Shadowforge.Entrance, 11400f, -9336f);
      }

      Deadmines = Make("Deadmines", new Rectangle(-28672f, 16512f, -24576f, 25088f), circle, -27936f, 24096f,
        -27936f, 23840f); // 0.81.2: the north-west corner (void_layout_0812.py)
      Deadmines.PlaceEntrance(DungeonObjects.DeadminesEntrance, 7721f, -17503f, 7721f, -17253f);

      Timbermaw = new Instance("Timbermaw Hold", new Rectangle(-23808f, 13056f, -21760f, 14976f), circle, -22116f,
        14260f, -22116f, 14010f); // 0.81.1: east of the Exodar
      // 0.81.3 (maintainer): the Totem Lodge of Ursoc stands INSIDE (the tribes' tech building); the way in is a cave
      Timbermaw.Prepare(new[] { FurbolgObjects.Shrine, FurbolgObjects.Lodge },
        new[] { FurbolgFallback.ShrineX, FurbolgFallback.LodgeInsideX },
        new[] { FurbolgFallback.ShrineY, FurbolgFallback.LodgeInsideY });
      Timbermaw.PlaceEntrance(DungeonObjects.TimbermawCave, FurbolgFallback.LodgeX, FurbolgFallback.LodgeY,
        FurbolgFallback.LodgeApproachX, FurbolgFallback.LodgeApproachY);
      if (Timbermaw.Entrance != null)
      {
        AiApi.SetPortalApproach(Timbermaw.Entrance, FurbolgFallback.LodgeApproachX, FurbolgFallback.LodgeApproachY);
      }
      SetUnitOwner(Timbermaw.Entrance, Player(26), true); // Neutral Extra like before (README): visible

      // the ship is placed when the Draenei arrive (ExodarShip.Land); exit airlock at (-25718, 14029) (0.81.1: 384 west;
      // 0.81.2: 1152 south)
      Exodar = new Instance("The Exodar", new Rectangle(-28672f, 11648f, -25472f, 14976f), circle, -25718f, 14029f,
        -25974f, 14029f);
      Exodar.Prepare(new int[0], new float[0], new float[0]);

      // Deepholm: 0.81.0 moved into the void west of Kalimdor; 0.81.1 rebuilt longer after the maintainer's blueprint;
      // 0.81.2 (tools/shattered-legacies/terrain/void_layout_0812.py): the Twilight's Hammer start in the Stonecore
      // (south), Deathwing's forge on the Crimson Expanse above it, the gate in the exit chamber in the north-west. The
      // rift opens when the Twilight's Hammer holds Lorthuna's Gate and has the Ritual of the Rift (DeepholmEvent).
      // 0.81.3 (void_layout_0813.py): a snake of three lanes; the gate at the end of the third (north-west).
      Deepholm = Make("Deepholm", new Rectangle(-28416f, -1920f, -23552f, 10368f), circle, -27636f, 9730f,
        -27636f, 9474f);

      // 0.81.2 (maintainer): Azjol-Nerub at the bottom of the void, walkable from the Nerubian Tunnels (the Gilded Gate);
      // its door to Northrend: the inner gate at the arch on its east side, the world entrance by the Icecrown gate
      // beside Sapphiron's lair. Open from the start (the Spider Kingdom is contested: AzjolNerub.cs).
      // 0.81.3 (void_layout_0813.py): the arch on the east side opens into a corridor to a gate hall in the north-east
      // with two doors: Sapphiron's gate (this instance's gate) and the Icecrown wall between two spider statues
      // (AzjolNerubSeat, a second waygate pair). Both are rune doors in front of the door doodads.
      var door = DungeonObjects.RuneDoor;
      // 0.83.0 (I20): gate hall expanded east by +1280 (-15232 -> -13952) so Sapphiron & Icecrown doors sit 1280 apart
      AzjolNerub = Make("Azjol-Nerub", new Rectangle(-23168f, -31744f, -13952f, -24704f), door, -15620f, -25200f,
        -15620f, -25456f);
      AzjolNerub.PlaceEntrance(door, -2728f, 18824f, -2760f, 18470f);
      Open(AzjolNerub);
      AzjolNerubSeat.Setup();

      // 0.88.0 / 0.88.1: expanded Wailing Caverns void dungeon (north wing between Deadmines & Shadowforge).
      // Starts sealed until Orcs complete "The Deviate Blight" (or Turn 15 / Orc fall safety valve in WailingCavernsEvent).
      WailingCaverns = Make("Wailing Caverns", new Rectangle(-24192f, 16640f, -19456f, 24192f),
        circle, -23296f, 17920f, -22976f, 17920f);
      WailingCaverns.PlaceEntrance(DungeonObjects.WailingCavernsCave, -9693f, -3002f, -9536f, -3200f);
      if (WailingCaverns.Entrance != null)
      {
        SetUnitFacing(WailingCaverns.Entrance, 285.6f);
        AiApi.SetPortalApproach(WailingCaverns.Entrance, -9536f, -3200f);
      }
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
        BrannDungeons.Evict(dungeon);
        dungeon.Open(Player(PLAYER_NEUTRAL_PASSIVE));
      }
    }

    // 0.89.0: shuts a void dungeon's gates again (used when temporary Awakened Nazjatar withdraws)
    internal static void Close(Instance dungeon)
    {
      if (dungeon != null)
      {
        dungeon.ResetClosed();
      }
    }
  }
}
