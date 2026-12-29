using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: Odd Jobs -- "Boundary Stones for the Royal Surveyors".
  // Always available at any open workshop, no timer, no failure, no guards. Found only by Survey (D).
  // Pays 1 Favor + 15 gold (no XP, no relic).
  internal static class OddJobs
  {
    internal static bool HasActive;
    internal static int SiteIndex;
    internal static int TotalStones;
    internal static int FoundStones;
    internal static float TargetX;
    internal static float TargetY;
    private static int _anchorOrder;

    internal static void Start()
    {
      if (HasActive || !AdventurerState.IsHuman)
      {
        return;
      }

      // Pick a nearby friendly site (Khaz Modan / Wetlands / Loch Modan / Badlands / Westfall)
      var sitePool = new[] { "Loch Modan", "Wetlands", "Badlands", "Westfall", "Arathi" };
      var pick = sitePool[GetRandomInt(0, sitePool.Length - 1)];
      SiteIndex = Anchors.FindSite(pick);
      if (SiteIndex < 0)
      {
        SiteIndex = 1;
      }

      // Lost Kingdoms collection (index 6) cuts Odd Jobs from 4 stones to 2 (B 12.6)
      TotalStones = Relics.IsComplete(6) ? 2 : 4;
      FoundStones = 0;
      _anchorOrder = GetRandomInt(0, Anchors.AnchorsPerSite - 1);
      HasActive = true;
      PickNextStone();

      Tell.PlayKey(AdventurerState.Owner, "odd.witness");
      ReportStatus();
    }

    internal static string Describe() => "|cffffcc00Odd Job:|r boundary stones in " + Anchors.SiteNames[SiteIndex] + " ("
      + I2S(FoundStones) + " of " + I2S(TotalStones) + "), find them with your Surveyor's Kit.";

    internal static void ReportStatus()
    {
      if (!HasActive)
      {
        Tell.NoteBrann("No active Odd Job. Visit any League workshop to take one.");
        return;
      }

      Tell.NoteBrann("Odd Job -- Boundary Stones in " + Anchors.SiteNames[SiteIndex]
                     + ": " + I2S(FoundStones) + " of " + I2S(TotalStones) + " logged. Use your Surveyor's Kit to locate the next stone.");
    }

    internal static void OnStoneSurveyed()
    {
      if (!HasActive)
      {
        return;
      }

      FoundStones++;
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Items\\AIsm\\AIsmTarget.mdl", TargetX, TargetY));
      if (FoundStones >= TotalStones)
      {
        HasActive = false;
        AdventurerState.OddJobsCompleted++;
        Favor.Add(AdventurerConfig.OddJobFavor, "Odd Job");
        var owner = AdventurerState.Owner;
        if (owner != null)
        {
          SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD,
            GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD) + AdventurerConfig.OddJobGold);
        }

        Tell.PlayKey(AdventurerState.Owner, "odd.done");
        return;
      }

      PickNextStone();
      ReportStatus();
    }

    internal static void CancelActive()
    {
      HasActive = false;
      FoundStones = 0;
      TotalStones = 0;
    }

    private static void PickNextStone()
    {
      var a = (_anchorOrder + FoundStones) % Anchors.AnchorsPerSite;
      var idx = SiteIndex * Anchors.AnchorsPerSite + a;
      TargetX = Anchors.AnchorX[idx];
      TargetY = Anchors.AnchorY[idx];
    }
  }
}
