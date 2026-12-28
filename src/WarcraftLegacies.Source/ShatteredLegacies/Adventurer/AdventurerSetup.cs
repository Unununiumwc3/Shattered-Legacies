using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: entry point for Brann Bronzebeard & the Explorers' League (PLAN_0.89.md 5.3, 5.4).
  // When Features.Brann is false or P18 is closed in the lobby, no Brann code runs.
  internal static class AdventurerSetup
  {
    private static bool _initialized;

    internal static void Setup()
    {
      if (!Features.Brann)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      AdventurerDump.Setup();
    }

    // Called from BrannFaction.OnRegistered() once P18 is created (only when slot is occupied in lobby).
    internal static void OnBrannRegistered(BrannFaction faction)
    {
      if (_initialized || !Features.Brann)
      {
        return;
      }

      _initialized = true;
      Diplomacy.Setup();
      Revival.Setup();
      DamageRules.Setup();
      BrannSpells.Setup();
      SaddleUp.Setup();
      Favor.Setup();
      AiApi.Every("brann track", 2f, TrackDistance);

      if (AdventurerState.IsHuman)
      {
        Dig.Setup();
        Workshops.Setup();
        Routes.Setup();
        Cast.Setup();
      }
      else
      {
        SupportHero.Start();
      }

      AiApi.LogPin("brann setup complete: human=" + (AdventurerState.IsHuman ? "1" : "0")
                   + " patch3Bag=" + (HeroBag.IsPatch3 ? "1" : "0"));
    }

    private static void TrackDistance()
    {
      if (!AdventurerState.Active || AdventurerState.InTransit)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        return;
      }

      var x = GetUnitX(hero);
      var y = GetUnitY(hero);
      if (AdventurerState.HasLastPos)
      {
        var dx = x - AdventurerState.LastPosX;
        var dy = y - AdventurerState.LastPosY;
        var step = SquareRoot(dx * dx + dy * dy);
        if (step < 1500f)
        {
          AdventurerState.DistanceWalked += step;
        }
      }

      AdventurerState.LastPosX = x;
      AdventurerState.LastPosY = y;
      AdventurerState.HasLastPos = true;
    }
  }
}
