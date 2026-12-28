using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story
{
  // 0.89.0: Explorers' League cast (BRANN_PLAN.md 17.2). Stop 1 spawns N1 High Explorer Magellas.
  // Not created when a bot or nobody plays Brann; removed cleanly before leaver hand-over (P16).
  internal static class Cast
  {
    internal static Npc Magellas;

    internal static void Setup()
    {
      if (!AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      NpcManager.Setup();

      Magellas = NpcManager.Spawn(
        "n1",
        "High Explorer Magellas",
        AdventurerConfig.MagellasUnitId,
        AdventurerConfig.MagellasX,
        AdventurerConfig.MagellasY,
        "n1.intro",
        true,
        OnMagellasReached,
        OnMagellasReached);
    }

    private static void OnMagellasReached()
    {
      JournalJ1.EnsureStarted();
    }

    internal static void ClearAll()
    {
      Magellas = null;
      NpcManager.ClearAll();
    }
  }
}
