using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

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
             || team == GreatAlliance.Alliance || team == DiplomaticAccords.KaldoreiTeam
             || team == DiplomaticAccords.HordeTeam;
    }

    internal static bool IsEvilFaction(string factionName)
    {
      if (string.IsNullOrEmpty(factionName))
      {
        return false;
      }

      return factionName == "Scourge" || factionName == "Legion" || factionName == "Black Empire"
             || factionName == "Ahn'qiraj" || factionName == "Twilight's Hammer" || factionName == "Fel Horde"
             || factionName == "Illidan" || factionName == "Illidari" || factionName == "Dragonmaw"
             || factionName == "Nazjatar" || factionName == "Satyrs" || factionName == "Satyrs of Satyrnaar"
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
