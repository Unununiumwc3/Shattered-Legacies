using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: entry point for Brann Bronzebeard & the Explorers' League.
  // When Features.Brann is false, no Brann code runs. Insurgencies and Nazjatar alarm remain available when enabled.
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
      InsurgencyDirector.Setup();
      NazjatarAlarmBot.Setup();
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
      BossFrame.Setup();
      Loadout.Setup();
      Gadgets.Setup();
      AiApi.Every("brann track", 2f, TrackDistance);

      if (AdventurerState.IsHuman)
      {
        Dig.Setup();
        Workshops.Setup();
        Routes.Setup();
        Cast.Setup();
        ContractEngine.Setup();
        Board.Setup();
        JournalStop2.Setup();
        HuntDirector.Setup();
        BrannDungeons.Setup();
        ObelisksAndKey.Setup();
        TombAndSide.Setup();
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
