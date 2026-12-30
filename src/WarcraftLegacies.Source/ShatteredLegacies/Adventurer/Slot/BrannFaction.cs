using System.Collections.Generic;
using MacroTools.Cinematics;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Localization;
using WCSharp.Shared.Data;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot
{
  // 0.89.0: Brann Bronzebeard's faction on P18 (index 17), team "Explorers' League", colour Snow.
  // FoodMaximum = 10 (X6: caps his food cap below 40 while fitting Brann + companions/summons).
  public sealed class BrannFaction : Faction
  {
    public const string FactionName = "Explorers' League";

    public LegendaryHero Brann { get; private set; }

    public BrannFaction()
      : base(FactionName, playercolor.Snow, @"ReplaceableTextures\CommandButtons\BTNHeroBrahnBronzebeard.blp")
    {
      AdventurerConfig.EnsureIds();
      TraditionalTeam = TeamSetup.ExplorersLeague;
      FoodMaximum = 10;
      StartingGold = new StartingGold
      {
        Instant = AdventurerConfig.StartGold,
        Income = 0,
        Turns = 0
      };
      CinematicMusic = "PursuitTheme";
      IntroText = () => Loc.Format(
        "You are playing as {faction}.\n\nYou command Brann Bronzebeard alone, with no land or army. Explore Azeroth's dig sites, use League workshops and travel routes, and earn Favor to uncover ancient secrets.",
        ("{faction}", $"{PrefixCol}{Loc.Get("Brann Bronzebeard and the Explorers' League")}|r"));
      Nicknames = new List<string>
      {
        "brann",
        "league",
        "explorers",
        "explorer"
      };
      SetObjectLimit(AdventurerConfig.BrannHeroId, 1);
      SetObjectLimit(AdventurerConfig.BeaconUnitId, 1);
      SetObjectLimit(AdventurerConfig.WatcherUnitId, 1);
      SetObjectLimit(AdventurerConfig.ClockworkUnitId, 1);
      SetObjectLimit(AdventurerConfig.DevilsaurUnitId, 1);
      SetObjectLimit(AdventurerConfig.GlibbUnitId, 1);
    }

    public override void OnRegistered()
    {
      AdventurerConfig.EnsureIds();
      Brann = new LegendaryHero("Brann Bronzebeard")
      {
        UnitType = AdventurerConfig.BrannHeroId,
        StartingXp = 0
      };
      LegendaryHeroManager.Register(Brann);

      var p = Player;
      if (p == null)
      {
        return;
      }

      Brann.ForceCreate(p, new Point(AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY), 270f);
      var hero = Brann.Unit;
      AdventurerState.Owner = p;
      AdventurerState.Hero = hero;
      AdventurerState.Active = true;
      AdventurerState.IsHuman = GetPlayerController(p) == MAP_CONTROL_USER
                                && GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING;

      if (hero != null)
      {
        HeroBag.Give(hero);
        if (AdventurerState.IsHuman)
        {
          Equipment.Loadout.GrantStarterKit(hero);
        }

        BrannAnim.ApplyDefaultStance(hero);
        AdventurerState.LastPosX = GetUnitX(hero);
        AdventurerState.LastPosY = GetUnitY(hero);
        AdventurerState.HasLastPos = true;
        if (CinematicMode.State == CinematicState.Active)
        {
          CinematicMode.AddPausedUnit(hero);
        }
      }

      AdventurerSetup.OnBrannRegistered(this);
    }
  }
}
