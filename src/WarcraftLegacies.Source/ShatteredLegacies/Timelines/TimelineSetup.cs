using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines
{
  // Entry point of the timelines (fallbacks, sub paths, betrayals, picks -- FEATURES.md "Timelines").
  internal static class TimelineSetup
  {
    internal static void Setup()
    {
      TimelineSystem.Setup();
      FactionSurvival.Setup(); // 0.88.0 (Item A): universal seat conquest + 60 s no-hall/no-CP survival
      Factions.TwilightHammer.TwilightStart.Setup(); // 0.89.0: Twilight's Hammer, a start faction on P20
      Factions.Zandalari.TrollStart.Setup(); // 0.84.0 (N59): Trolls start faction on P9 (0.85.3: Spitescale Cove) + Tauren N72 quest
    }
  }
}
