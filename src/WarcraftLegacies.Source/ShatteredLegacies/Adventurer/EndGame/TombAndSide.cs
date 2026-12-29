using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame
{
  // 0.89.0 / 0.89.2: Mimiron's Tomb and Sjonnir (B12).
  // - Custodian N8 stands at (544, 23488) outside Tomb (128, 23424).
  // - Opens when Brann arrives with HasKey AND hero level >= 14.
  // - Defeating Sjonnir triggers Oath.Swear() (if not already sworn) and wakes V0-L7R-0N.
  internal static class TombAndSide
  {
    internal const float TombX = 128f;
    internal const float TombY = 23424f;
    internal const float CustodianX = 544f;
    internal const float CustodianY = 23488f;
    internal const int RequiredHeroLevel = 14;

    internal static bool TombOpened;
    private static Npc _custodian;

    internal static void Setup()
    {
      if (!Features.BrannEndGame || !AdventurerState.IsHuman || _custodian != null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      _custodian = NpcManager.Spawn("n8", "The Custodian", AdventurerConfig.CustodianUnitId,
        CustodianX, CustodianY, "", true, OnCustodianReached, OnCustodianReached);
    }

    internal static void Stop()
    {
      if (_custodian != null)
      {
        NpcManager.Remove(_custodian);
        _custodian = null;
      }
    }

    private static void OnCustodianReached()
    {
      if (TombOpened)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      var lvl = hero != null ? GetHeroLevel(hero) : 0;
      if (!ObelisksAndKey.HasKey || lvl < RequiredHeroLevel)
      {
        Tell.NoteBrann("The Custodian counts " + I2S(ObelisksAndKey.ObelisksRead) + " of "
                       + I2S(ObelisksAndKey.TotalObelisks) + " runes. Bring Mimiron's Key at level 14+ to open the tomb.");
        return;
      }

      OpenTomb();
    }

    internal static void OpenTomb()
    {
      if (TombOpened)
      {
        return;
      }

      TombOpened = true;
      Tell.Story("Mimiron's Tomb", "The runes blaze in the Storm Peaks. Brann Bronzebeard has opened Mimiron's tomb!");
      AdventurerConfig.EnsureIds();
      System.Action<BossEncounter> tick = null;
      if (Features.BrannNewBosses)
      {
        tick = BossesStop3.TickSjonnir;
      }

      var enc = BossFrame.Spawn(
        "B12", "Sjonnir the Ironshaper", AdventurerConfig.BossSjonnirId, 3, false, false,
        TombX, TombY, 380f, 0, "b12.wake", "b12.bar", "b12.die", tick, _ =>
        {
          BossesStop3.CleanupSjonnir();
          OnSjonnirDefeated();
        });
      if (Features.BrannNewBosses && enc != null)
      {
        BossesStop3.InitSjonnir(enc);
      }
    }

    internal static void OnSjonnirDefeated()
    {
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 2000, true);
      }

      Oath.Swear();
      TitanVoltron.Spawn(TombX + 160f, TombY, AdventurerState.Standing == AdventurerState.StandingUndead);
    }

    internal static void ResetForTest()
    {
      Stop();
      TombOpened = false;
    }
  }
}
