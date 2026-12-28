using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs
{
  // 0.89.0: 8 relic collections of 3 pieces each.
  // Completing a collection grants +1% Relic Savant (max +8%) plus its theme bonus.
  internal static class Relics
  {
    internal const int PiecesPerCollection = 3;
    internal static int[] Counts = new int[Anchors.ThemeCount]; // ever found (for the collections)
    internal static int[] Stock = new int[Anchors.ThemeCount];  // 0.89.1: still in the pack (the smith takes them)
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
      // 0.89.1: counted (the tracker and the smith show it), no item: after six digs his whole inventory was full of old stones
      Counts[themeIndex]++;
      Stock[themeIndex]++;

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

    internal static int TotalStock()
    {
      var n = 0;
      for (var i = 0; i < Stock.Length; i++)
      {
        n += Stock[i];
      }

      return n;
    }

    // the smith takes one: of the kind he has most of
    internal static bool TakeOne()
    {
      var best = -1;
      for (var i = 0; i < Stock.Length; i++)
      {
        if (Stock[i] > 0 && (best < 0 || Stock[i] > Stock[best]))
        {
          best = i;
        }
      }

      if (best < 0)
      {
        return false;
      }

      Stock[best]--;
      return true;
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
        Stock[i] = 0;
        Completed[i] = false;
      }
    }
  }
}
