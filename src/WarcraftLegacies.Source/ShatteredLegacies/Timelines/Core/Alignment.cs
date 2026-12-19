using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dragonmaw;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.84.0 (N66, DESIGN "Timelines" 16): two alignments -- good and evil, decided by the team a faction serves.
  // Own / solo teams fall back to the faction's own fixed alignment flag.
  internal static class Alignment
  {
    internal static bool IsEvilTeam(Team team)
    {
      if (team == null)
      {
        return false;
      }

      return team == TeamSetup.Legion || team == TeamSetup.OldGods || team == TeamSetup.Outland;
    }

    internal static bool IsGoodTeam(Team team)
    {
      if (team == null)
      {
        return false;
      }

      return team == TeamSetup.Alliance || team == TeamSetup.NorthAlliance || team == TeamSetup.SouthAlliance
             || team == TeamSetup.Horde || team == TeamSetup.NightElves || team == TeamSetup.Kalimdor
             || team == GreatAlliance.Alliance || team == DesperationAlliance.Team
             || team == DiplomaticAccords.KaldoreiTeam || team == DiplomaticAccords.HordeTeam;
    }

    internal static bool IsEvilFaction(string factionName)
    {
      if (string.IsNullOrEmpty(factionName))
      {
        return false;
      }

      // 0.85.0: the fork factions by their name constants -- 0.84.0 checked "Twilight's Hammer" (the faction is named
      // "Twillight"), "Illidari" and "Satyrs", which no faction carries, so those never matched.
      return factionName == "Scourge" || factionName == "Legion" || factionName == "Black Empire"
             || factionName == "Ahn'qiraj" || factionName == TwilightHammerFaction.FactionName
             || factionName == "Fel Horde" || factionName == "Illidan" || factionName == DragonmawFaction.FactionName
             || factionName == NazjatarFaction.FactionName || factionName == SatyrConfig.Name
             || factionName == "Sunfury";
    }

    internal static bool IsEvil(player p)
    {
      if (p == null || GetPlayerId(p) >= 24)
      {
        return false;
      }

      var data = p.GetPlayerData();
      var team = data.Team;
      if (IsEvilTeam(team))
      {
        return true;
      }

      if (IsGoodTeam(team))
      {
        return false;
      }

      return IsEvilFaction(data.Faction?.Name);
    }

    internal static bool IsOldGods(player p)
    {
      if (p == null || GetPlayerId(p) >= 24)
      {
        return false;
      }

      return p.GetPlayerData().Team == TeamSetup.OldGods;
    }
  }
}
