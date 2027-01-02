using MacroTools.Cinematics;
using MacroTools.UserInterface;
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
    private static trigger _levelTrig;
    private static bool _beaconHintShown;

    internal static void Setup()
    {
      if (!Features.Brann)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      FactionMultiboard.HideResourceColumns = f => f != null && f.Name == BrannFaction.FactionName;
      Cue.Setup();
      // 0.89.1: the clock of this folder. It ran inside Brann's Beacon, so without Brann it stood still: every alarm came
      // once per game and never again.
      AiApi.Every("brann clock", 1f, () => AdventurerState.Clock += 1f);
      AiApi.Every("brann stories", 5f, Tell.PlayWaitingStory);
      AiApi.Every("brann notes", 0.5f, () => Tell.TickNotes(0.5f));
      AdventurerDump.Setup();
      InsurgencyDirector.Setup();
      NazjatarAlarmBot.Setup();

      // 0.89.5: Always-visible world fixtures (Void Quest Arena rim/rift, Undercity DOsv Sewer Vent gate,
      // and the 12 renamed Neutral Passive Field Waystations + Yak) so every player sees them in-game,
      // while Brann-only interactions still activate exclusively when Brann is human.
      var wt = CreateTimer();
      TimerStart(wt, 1.5f, false, () =>
      {
        PauseTimer(wt);
        DestroyTimer(wt);
        AiApi.Safe("brann world fixtures", () =>
        {
          BrannArena.SetupWorld();
          RatInfestationContract.EnsureSewerGates();
          Waystations.SetupWorld();
        });
      });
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
      BrannTalents.Setup();
      BrannSpells.Setup();
      SaddleUp.Setup();
      Liberation.Setup(); // also for the support hero of a bot: he frees control points, he never owns one
      Favor.Setup();
      BossFrame.Setup();
      BossImmolthar.Setup();
      Loadout.Setup();
      Gadgets.Setup();
      AiApi.Every("brann track", 2f, TrackDistance);

      if (AdventurerState.IsHuman)
      {
        CommandButtons.Setup();
        Dig.Setup();
        Workshops.Setup();
        TravelMasters.Setup();
        Waystations.SetupBrann();
        Cast.Setup();
        ContractEngine.Setup();
        Board.Setup();
        ContractBoard.Setup();
        LeagueOffice.Setup();
        LeaguePanel.Setup();
        BrannTracker.Setup();
        MapIcons.Setup();
        JournalStop2.Setup();
        HuntDirector.Setup();
        BrannDungeons.Setup();
        BrannArena.SetupBrann();
        RatInfestationContract.EnsureSewerGates();
        ObelisksAndKey.Setup();
        Oath.Setup();
        TombAndSide.Setup();

        // Section 8: First ten minutes pacing -- wait until the 59 s opening stop ends before firing intro hints / J1 dig.
        if (CinematicMode.State == CinematicState.Active)
        {
          CinematicMode.Ended += StartOpeningPacing;
        }
        else
        {
          StartOpeningPacing();
        }
        // First level up -> remind about Flash Powder / Steel Trap & Satchel [T]
        _levelTrig = CreateTrigger();
        TriggerRegisterPlayerUnitEvent(_levelTrig, AdventurerState.Owner, EVENT_PLAYER_HERO_LEVEL, null);
        TriggerAddAction(_levelTrig, () => AiApi.Safe("brann lvl hint", () =>
        {
          if (_beaconHintShown || GetTriggerUnit() != AdventurerState.Hero)
          {
            return;
          }

          _beaconHintShown = true;
          if (GetUnitAbilityLevel(AdventurerState.Hero, AdventurerConfig.FlashPowderAbilId) == 0)
          {
            Tell.Hint("Learn Flash Powder [W] or Steel Trap [E]. Open Explorer's Satchel [T] for your Bear, Beacon, Survey and Mount.");
          }
        }));
      }
      else
      {
        SupportHero.Start();
      }

      AiApi.LogPin("brann setup complete: human=" + (AdventurerState.IsHuman ? "1" : "0")
                   + " patch3Bag=" + (HeroBag.IsPatch3 ? "1" : "0"));
    }

    private static bool _pacingStarted;

    private static void StartOpeningPacing()
    {
      if (_pacingStarted || !AdventurerState.IsHuman)
      {
        return;
      }

      _pacingStarted = true;
      AdventurerUtil.After(3f, "brann start intro", () =>
        Tell.Hint("Brann works alone. Open Explorer's Satchel [T] for Bear, Beacon, Survey & Mount. Visit Workshops to buy gear and Smith Recipes."));
      AdventurerUtil.After(10f, "brann j1 auto start", JournalJ1.EnsureStarted);
    }

    private static void TrackDistance()
    {
      if (!AdventurerState.Active || AdventurerState.InTransit)
      {
        return;
      }

      var hero = AdventurerUtil.ActiveUnit();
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
