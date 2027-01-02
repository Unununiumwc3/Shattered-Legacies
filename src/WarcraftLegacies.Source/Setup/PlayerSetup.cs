using System;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Factions.Ahnqiraj;
using WarcraftLegacies.Source.Factions.BlackEmpire;
using WarcraftLegacies.Source.Factions.Druids;
using WarcraftLegacies.Source.Factions.FelHorde;
using WarcraftLegacies.Source.Factions.Ironforge;
using WarcraftLegacies.Source.Factions.Kultiras;
using WarcraftLegacies.Source.Factions.Legion;
using WarcraftLegacies.Source.Factions.Lordaeron;
using WarcraftLegacies.Source.Factions.Quelthalas;
using WarcraftLegacies.Source.Factions.Scourge;
using WarcraftLegacies.Source.Factions.OrcishHorde;
using WarcraftLegacies.Source.Factions.TaurenTribes;
using WarcraftLegacies.Source.Factions.Stormwind;

namespace WarcraftLegacies.Source.Setup;

public static class PlayerSetup
{
  public static void Setup()
  {
    SetupPlayer(player.Create(1), new StormwindFaction());
    SetupPlayer(player.Create(2), new QuelthalasFaction());
    SetupPlayer(player.Create(3), new ScourgeFaction());
    SetupPlayer(player.Create(4), new IronforgeFaction());
    SetupPlayer(player.Create(6), new FelHordeFaction());
    player.Create(7).GetPlayerData().SetTeam(TeamSetup.NorthAlliance);
    SetupPlayer(player.Create(0), new OrcishHordeFaction());
    SetupPlayer(player.Create(5), new TaurenTribesFaction());
    // [SL] (0.84.0, N59): Trolls start faction on P9 (Sen'jin Village, TrollStart.cs)
    SetupPlayer(player.Create(8), new WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari.ZandalariFaction());
    SetupPlayer(player.Create(9), new LordaeronFaction());
    SetupPlayer(player.Create(11), new DruidsFaction());
    SetupPlayer(player.Create(12), new BlackEmpireFaction());
    SetupPlayer(player.Create(16), new AhnqirajFaction());
    // [SL] (0.89.5): P18 (index 17) is Brann Bronzebeard (Explorers' League); P22 (index 21) is the merged "NPC Events"
    // lobby slot (Kodo Caravan, Legion Impostor); P15 (index 14) is 100% clean/unused. If P18 is closed in the lobby or
    // Features.Brann is off, nothing runs for Brann.
    if (WarcraftLegacies.Source.ShatteredLegacies.Adventurer.AdventurerState.IsSlotPlayingInLobby())
    {
      SetupPlayer(player.Create(17), new WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot.BrannFaction());
    }
    // [SL] (0.89.0): Twilight's Hammer on P20 -- one of the fork's free NPC slots (ShatteredLegacies/Timelines/Factions/
    // TwilightHammer/TwilightStart.cs: its base is placed one second in)
    SetupPlayer(player.Create(19), new WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer.TwilightHammerFaction());
    player.Create(18).GetPlayerData().SetTeam(TeamSetup.NightElves);
    player.Create(15).GetPlayerData().SetTeam(TeamSetup.Outland);
    SetupPlayer(player.Create(22), new KultirasFaction());
    SetupPlayer(player.Create(23), new LegionFaction());
  }


  private static void SetupPlayer(player player, Faction faction)
  {
    var traditionalTeam = faction.TraditionalTeam;
    if (traditionalTeam != null)
    {
      player.GetPlayerData().SetTeam(traditionalTeam);
    }
    else
    {
      throw new InvalidOperationException($"{player.Name}'s {nameof(Faction)} doesn't have a {nameof(Faction.TraditionalTeam)}.");
    }

    player.GetPlayerData().Faction = faction;
    FactionManager.Register(faction);
  }
}
