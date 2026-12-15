using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs
{
  // 0.84.0 (N61): configuration for the Satyrs of Satyrnaar (Sentinels fallback).
  internal static class SatyrConfig
  {
    internal const string Name = "Satyrs of Satyrnaar";
    // Controlling CP in front of Satyrnaar ("pre-fall seat = future master").
    // Currently Felwood (n07C, nearest CP at 1,389 units north of Satyrnaar); see TODO.md to confirm vs n01Q.
    internal const int SeatCp = UNIT_N07C_FELWOOD;
    internal const float StartX = SatyrnaarEvent.SatyrX;
    internal const float StartY = SatyrnaarEvent.SatyrY - 260f;
    internal static int XaviusHero = FourCC("HZn0"); // 24p Xavius hero
  }
}
