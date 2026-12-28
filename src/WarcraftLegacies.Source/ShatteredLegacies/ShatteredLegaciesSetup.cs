using WarcraftLegacies.Source.ShatteredLegacies.Bot;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines;

namespace WarcraftLegacies.Source.ShatteredLegacies
{
  // 0.39.10: entry point of the Shattered Legacies code. Called from WL's Setup/GameSetup.cs right after the bot's
  // AiSetup.Setup() ([SL] line). Layers (docs/FEATURES.md): this code may use the bot, but only through
  // Ai/AiApi.cs; the bot never uses this code (tools/shattered-legacies/ai/check_refs.py, LAYER / API).
  public static class ShatteredLegaciesSetup
  {
    public static void Setup()
    {
      // 0.85.6 (I24): Neutral Extra (P26) passive alliance back toward P0..P23 (NeutralVictimAndPassiveSetup only set P0..23 -> P26).
      var extra = player.Create(26);
      for (var i = 0; i < 24; i++)
      {
        var p = player.Create(i);
        extra.SetAlliance(p, alliancetype.Passive, true);
        extra.SetAlliance(p, alliancetype.SharedVision, false);
      }

      SlBotSetup.Setup();    // the fork's data for the bot (Bot/)
      Timelines.Core.Announcer.Setup(); // 0.88.1: F9 World Chronicle archive + paced story banner queue
      TimelineSetup.Setup(); // turning points: fallbacks, sub paths, betrayals, picks (Timelines/)
      Dungeons.VoidDungeons.Setup(); // 0.83: Nazjatar, Shadowforge, Deadmines in the void (FEATURES.md "Void dungeons")
      Terrain.ForestLine.Setup(); // 0.81.0: the forest line south of Astranaar is invulnerable (terrain_081.py)
      Terrain.Seals.Setup(); // 0.81.1: the sealed passages (Deepholm -> Ny'alotha, Ahn'Qiraj -> the Nerubian Tunnels)
      Terrain.SkyLanes.Setup(); // 0.83.2: airships (Acherus, zeppelins) fly straight where flyers cannot
      Terrain.AirTransport.Setup(); // 0.84.0 (C6/N48): human naval transport for flyers, Deathwing & Kalecgos
      Terrain.VoidPushOut.Setup(); // 0.86.0 (N48): event-driven void push-out via RLE escape compass & merged void rects
      Terrain.AqirTunnel.Setup(); // 0.85.1: the aqir tunnel -- a portal pair through the hill Ahn'Qiraj <-> Uldum
      Terrain.UngoroCrater.Setup(); // 0.85.1: Un'Goro closed (0.85.2: until turn 20), the volcano's eruption, then a hazard
      Terrain.UldumVeil.Setup(); // 0.85.1: the Veil of Uldum (titans' cloak) between Uldum and Tanaris -- 0.85.2: fails
                                 // when Ahn'Qiraj holds the Throne of the Four Winds + the Vortex Pinnacle, or falls
      Terrain.AreaLabels.Setup(); // 0.85.3: yellow labels at the dungeons' ways in / out and the passages, "(Closed)"
      Timelines.Factions.Defias.ConjurerSpells.Setup(); // 0.85.3: every Defias Conjurer keeps 2 random spells of 10
      ScoreboardLines.Setup(); // 0.58: the fork's lines on the scoreboard (end goals)
      FoodCap.Setup();         // 0.80.5: the food cap from control points, for everyone (TODO C4)
      GolemCap.Setup();        // 0.85.3: Earth + Crystal Golems share one cap of 6 (the Chaos morph freed slots)
      Testing.TestKit.Setup(); // 0.72.0: "-testkit" -- spawns the heroes / artifacts of a port for a quick check
      Testing.TemptationTest.Setup(); // 0.85.0: "-testtempt" -- forces the Legion's temptations and the Horde chain
      Testing.LayoutTest.Setup(); // 0.85.1: "-testlayout" -- opens Un'Goro / the Veil of Uldum early
      Testing.RegressionDump.Setup(); // 0.85.6: -autodump regression lines (nVXP/nTFW at 65 s, rescue pauses, Orc Hourglass techs)
      Events.EventsSetup.Setup(); // 0.88.0: Theramore / Jaina, Kalecgos, bosses, elite choices, crossing, plague (Events/)
      Adventurer.AdventurerSetup.Setup(); // 0.89.0: Brann Bronzebeard & Explorers' League (Adventurer/)
    }
  }
}
