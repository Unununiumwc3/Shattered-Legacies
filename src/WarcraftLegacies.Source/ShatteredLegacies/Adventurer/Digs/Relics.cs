using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs
{
  // 0.89.0: 8 relic collections of 3 pieces each (BRANN_PLAN.md 12.6).
  // Completing a collection grants +1% Relic Savant (max +8%) plus its theme bonus.
  internal static class Relics
  {
    internal const int PiecesPerCollection = 3;
    internal static int[] Counts = new int[Anchors.ThemeCount];
    internal static bool[] Completed = new bool[Anchors.ThemeCount];

    internal static bool IsComplete(int themeIndex)
    {
      return themeIndex >= 0 && themeIndex < Completed.Length && Completed[themeIndex];
    }

    internal static void Award(int themeIndex)
    {
      if (themeIndex < 0 || themeIndex >= Anchors.ThemeCount)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      Counts[themeIndex]++;

      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero) && themeIndex < AdventurerConfig.RelicItemIds.Length)
      {
        var it = UnitAddItemById(hero, AdventurerConfig.RelicItemIds[themeIndex]);
        if (it == null)
        {
          CreateItem(AdventurerConfig.RelicItemIds[themeIndex], GetUnitX(hero), GetUnitY(hero));
        }
      }

      if (!Completed[themeIndex] && Counts[themeIndex] >= PiecesPerCollection)
      {
        Completed[themeIndex] = true;
        AdventurerState.CollectionsCompleted++;
        ApplyCollectionBonus(themeIndex);
        Tell.NoteBrann("Collection complete: " + Anchors.ThemeNames[themeIndex]
                       + " (" + I2S(AdventurerState.CollectionsCompleted) + " of " + I2S(Anchors.ThemeCount)
                       + "). +1% Relic Savant and collection bonus unlocked.");
      }
    }

    private static void ApplyCollectionBonus(int themeIndex)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      // Theme 4 = Highborne (+150 max mana)
      if (themeIndex == 4)
      {
        BlzSetUnitMaxMana(hero, BlzGetUnitMaxMana(hero) + 150);
      }
    }

    internal static void ResetForTest()
    {
      for (var i = 0; i < Counts.Length; i++)
      {
        Counts[i] = 0;
        Completed[i] = false;
      }
    }
  }
}
