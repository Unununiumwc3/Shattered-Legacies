using System;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.58 / 0.89.2: lines beside the scoreboard (Great Alliance tax, Cartel goal and oil, corrupted trees, Brann's work). A
  // provider gets the player who reads and adds his lines to the list; what does not concern him he adds not.
  public static class ScoreboardLines
  {
    internal static void Setup()
    {
      TrackerPanel.Setup();
    }

    internal static void Add(Action<player, TrackerLines> provider)
    {
      TrackerPanel.Add(provider);
    }
  }
}
