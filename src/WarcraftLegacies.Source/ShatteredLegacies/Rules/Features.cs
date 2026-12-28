namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.89.0: feature switches. Turning a switch off leaves the map behaving as before 0.89.0 for that system.
  // Non-readonly static fields so CSharp.lua keeps them out of the uncounted readonly local pool (LESSONS rule 7)
  // and headless tests can toggle them directly.
  internal static class Features
  {
    internal static bool Brann = true;
    internal static bool BrannHunt = false;
    internal static bool BrannEndGame = false;
    internal static bool BrannMapWindow = false;
    internal static bool NazjatarBot = false;
  }
}
