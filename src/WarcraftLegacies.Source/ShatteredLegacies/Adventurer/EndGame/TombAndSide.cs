using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame
{
  // 0.89.0: Mimiron's Tomb, Sjonnir (B12), and Picking a Side.
  // - Custodian N8 stands at (544, 23488) outside Tomb (128, 23424).
  // - Opens when Brann arrives with HasKey AND hero level >= 14.
  // - Defeating Sjonnir wakes V0-L7R-0N and runs PickASide() ONCE: highest loyalty client wins Brann + Titan!
  internal static class TombAndSide
  {
    internal const float TombX = 128f;
    internal const float TombY = 23424f;
    internal const float CustodianX = 544f;
    internal const float CustodianY = 23488f;
    internal const int RequiredHeroLevel = 14;

    internal static bool TombOpened;
    internal static bool SidePicked;
    internal static int LastCompletedClientSlot = -1;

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

    // Pure side-picker for headless tests (B 13.9, G34):
    // Highest loyalty points -> tie goes to lastCompletedSlot -> nobody has points -> ironforgeSlot.
    internal static int PickWinnerSlotPure(int[] points, bool[] eligible, int lastCompletedSlot, int ironforgeSlot)
    {
      var bestSlot = -1;
      var bestPts = 0;
      for (var i = 0; i < 24; i++)
      {
        if (eligible != null && !eligible[i]) continue;
        var p = points[i];
        if (p > bestPts || (p > 0 && p == bestPts && i == lastCompletedSlot))
        {
          bestPts = p;
          bestSlot = i;
        }
      }

      return bestSlot >= 0 ? bestSlot : ironforgeSlot;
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
        Tell.NoteBrann("The Custodian counts " + I2S(ObelisksAndKey.ObelisksRead) + " of 6 runes. Bring Mimiron's Key at level 14+ to open the tomb.");
        return;
      }

      OpenTomb();
    }

    internal static void OpenTomb()
    {
      if (TombOpened) return;
      TombOpened = true;
      Tell.Story("Mimiron's Tomb", "Six runes blaze in the Storm Peaks. Brann Bronzebeard has opened Mimiron's tomb!");
      AdventurerConfig.EnsureIds();
      BossFrame.Spawn(
        "B12", "Sjonnir the Ironshaper", AdventurerConfig.BossSjonnirId, 3, false, false,
        TombX, TombY, 380f, 0, "b12.wake", "b12.bar", "b12.die", null, _ => OnSjonnirDefeated());
    }

    internal static void OnSjonnirDefeated()
    {
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 2000, true);
      }

      PickASide();
      TitanVoltron.Spawn(TombX + 160f, TombY, AdventurerState.Standing == AdventurerState.StandingUndead);
    }

    internal static void PickASide()
    {
      if (SidePicked)
      {
        return; // G34: joins a side only once
      }

      SidePicked = true;
      if (AdventurerState.Standing == AdventurerState.StandingUndead && AdventurerState.SideSlot >= 0)
      {
        return; // Undead Brann already serves Scourge
      }

      var eligible = new bool[24];
      var ifSlot = -1;
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        eligible[i] = Diplomacy.MayHire(p);
        if (Diplomacy.IsIronforgeAlive(p)) ifSlot = i;
      }

      var winner = PickWinnerSlotPure(AdventurerState.Points, eligible, LastCompletedClientSlot, ifSlot);
      if (winner < 0)
      {
        return;
      }

      // Void all running contracts with full refund, clear locks/passports, swear to winner
      for (var i = ContractEngine.Posted.Count - 1; i >= 0; i--)
      {
        ContractEngine.EndContract(ContractEngine.Posted[i], ContractStatus.Void);
      }

      for (var i = ContractEngine.Active.Count - 1; i >= 0; i--)
      {
        ContractEngine.EndContract(ContractEngine.Active[i], ContractStatus.Void);
      }

      for (var i = 0; i < 24; i++)
      {
        AdventurerState.HostileTo[i] = false;
      }

      AdventurerState.Standing = AdventurerState.StandingJoined;
      AdventurerState.SideSlot = winner;
      Diplomacy.Refresh();

      var facName = Player(winner).GetPlayerData().Faction?.Name ?? ("P" + I2S(winner + 1));
      Tell.Story("Explorers' League Swears", "Brann Bronzebeard and V0-L7R-0N swear themselves to " + facName + "!");
      AiApi.LogPin("Brann picked side -> P" + I2S(winner + 1) + " (" + facName + ")");
    }

    internal static void ResetForTest()
    {
      Stop();
      TombOpened = false;
      SidePicked = false;
      LastCompletedClientSlot = -1;
    }
  }
}
