using System;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.58 / 0.88.1: Special faction & world production trackers (Great Alliance Imperial Tax, Bilgewater Cartel oil/trade/
  // goal, Satyrnaar corrupted trees, etc.). Routed into the collapsible Realm Trackers dropdown box (TrackerDropdown) so
  // WL's main FactionMultiboard stays clean and never flickers when trackers appear or vanish.
  public static class ScoreboardLines
  {
    internal static void Setup()
    {
      TrackerDropdown.Setup();
    }

    internal static void Add(Func<string> line)
    {
      TrackerDropdown.Add(line);
    }
  }
}
