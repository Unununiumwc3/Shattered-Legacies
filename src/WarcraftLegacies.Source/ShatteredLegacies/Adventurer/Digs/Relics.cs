using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs
{
  // 0.89.0 / 0.89.2 (Section 6, C16): 8 relic collections of 3 pieces each.
  // Theme bonuses:
  //   0 Dwarven:       gryphon & ledge trips free (Routes.cs)
  //   1 Troll:         walking speed +20 (SaddleUp.FootMoveSpeed / EnsureHeroBonuses)
  //   2 Kaldorei:      Survey passive glitter already from 600 (Dig.cs)
  //   3 Vrykul:        Watcher +10 s (BrannSpells.cs)
  //   4 Highborne:     +150 max mana (also applied on revive if Brann was dead when unlocked)
  //   5 Tol'vir:       25% less damage from traps and boss attacks (Dig.cs / BossFrame.cs)
  //   6 Lost Kingdoms: Odd Jobs need 2 stones (OddJobs.cs)
  //   7 Titan:         Slam of the Watcher takes 2 pips (BrannSpells.cs)
  internal static class Relics
  {
    internal const int PiecesPerCollection = 3;
    internal const int ThemeDwarven = 0;
    internal const int ThemeTroll = 1;
    internal const int ThemeKaldorei = 2;
    internal const int ThemeVrykul = 3;
    internal const int ThemeHighborne = 4;
    internal const int ThemeTolvir = 5;
    internal const int ThemeLostKingdoms = 6;
    internal const int ThemeTitan = 7;

    internal static int[] Counts = new int[Anchors.ThemeCount];
    internal static int[] Stock = new int[Anchors.ThemeCount];
    internal static bool[] Completed = new bool[Anchors.ThemeCount];
    private static bool _highborneApplied;

    internal static bool IsComplete(int themeIndex) =>
      themeIndex >= 0 && themeIndex < Completed.Length && Completed[themeIndex];

    internal static float SpeedBonus() => IsComplete(ThemeTroll) ? 20f : 0f;
    internal static float GlitterRange() => BrannTalents.DigGlitterBase() + (IsComplete(ThemeKaldorei) ? 300f : 0f);
    internal static float TrapAndBossFactor() => IsComplete(ThemeTolvir) ? 0.75f : 1f;
    internal static int WatcherSlamPips() => IsComplete(ThemeTitan) ? 2 : 1;

    internal static void Award(int themeIndex)
    {
      if (themeIndex < 0 || themeIndex >= Anchors.ThemeCount)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      Counts[themeIndex]++;
      Stock[themeIndex]++;

      if (!Completed[themeIndex] && Counts[themeIndex] >= PiecesPerCollection)
      {
        Completed[themeIndex] = true;
        AdventurerState.CollectionsCompleted++;
        EnsureHeroBonuses(AdventurerState.Hero);
        Tell.NoteBrann("Collection complete: " + Anchors.ThemeNames[themeIndex]
                       + " (" + I2S(AdventurerState.CollectionsCompleted) + " of " + I2S(Anchors.ThemeCount)
                       + "). +1% Relic Savant and collection bonus unlocked.");
      }
    }

    // Safe to call on unlock AND on Revival.CompleteRevive so Highborne (+150 mana) and Troll (+20 speed)
    // are never lost if Brann is dead when the 3rd relic is awarded.
    internal static void EnsureHeroBonuses(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (Completed[ThemeHighborne] && !_highborneApplied)
      {
        _highborneApplied = true;
        BlzSetUnitMaxMana(hero, BlzGetUnitMaxMana(hero) + 150);
      }

      if (Completed[ThemeTroll] && !AdventurerState.Mounted)
      {
        SetUnitMoveSpeed(hero, SaddleUp.FootMoveSpeed(hero));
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

    // The smith takes one: of the kind he has most of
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

    internal static void ResetForTest()
    {
      _highborneApplied = false;
      for (var i = 0; i < Counts.Length; i++)
      {
        Counts[i] = 0;
        Stock[i] = 0;
        Completed[i] = false;
      }
    }
  }
}
