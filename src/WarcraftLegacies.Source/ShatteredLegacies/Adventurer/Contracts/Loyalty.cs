using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.2 (Section 1, E1): Oath contract loyalty tracked per FACTION NAME (never by player slot).
  // - 1 completed contract = 1 point regardless of size.
  // - Tie-breaker 1: total size points (S=1, M=2, L=3). Tie-breaker 2: last completed contract.
  // - Aggregated per team at Oath time; clients turned evil are excluded while evil and return if they return.
  // - Destroyed clients keep their points on their last known team.
  internal static class Loyalty
  {
    internal sealed class FactionRecord
    {
      internal string FactionName = "";
      internal int Contracts;
      internal int SizePoints;
      internal string LastTeamName = "";
      internal int LastOrder;
      internal bool TraditionalSouth;
      internal bool TraditionalNorth;
    }

    internal sealed class TeamStanding
    {
      internal Team Team;
      internal string TeamName = "";
      internal int Contracts;
      internal int SizePoints;
      internal int LastOrder;
    }

    internal static List<FactionRecord> Records = new();
    internal static int TotalContracts;
    private static int _seq;

    internal static void Clear()
    {
      Records.Clear();
      TotalContracts = 0;
      _seq = 0;
    }

    internal static void RecordContractComplete(int clientSlot, int size)
    {
      // Once sworn, contracts continue for the sworn team but no longer change the Oath
      if (AdventurerState.Standing != AdventurerState.StandingNeutral || clientSlot < 0 || clientSlot >= 24)
      {
        return;
      }

      var p = Player(clientSlot);
      var data = p.GetPlayerData();
      var fac = data.Faction;
      var facName = fac != null ? fac.Name : ("P" + I2S(clientSlot + 1));
      var teamName = data.Team != null ? data.Team.Name : "";
      var isSouth = fac != null && fac.TraditionalTeam == TeamSetup.SouthAlliance;
      var isNorth = fac != null && fac.TraditionalTeam == TeamSetup.NorthAlliance;
      RecordForFaction(facName, teamName, size, isSouth, isNorth);
    }

    internal static void RecordForFaction(string facName, string teamName, int size, bool isSouth, bool isNorth)
    {
      if (string.IsNullOrEmpty(facName))
      {
        return;
      }

      var rec = FindOrCreate(facName);
      var szPts = size < 0 ? 1 : (size > 2 ? 3 : size + 1);
      rec.Contracts++;
      rec.SizePoints += szPts;
      if (!string.IsNullOrEmpty(teamName))
      {
        rec.LastTeamName = teamName;
      }

      _seq++;
      rec.LastOrder = _seq;
      if (isSouth) rec.TraditionalSouth = true;
      if (isNorth) rec.TraditionalNorth = true;
      TotalContracts++;
    }

    private static FactionRecord FindOrCreate(string facName)
    {
      for (var i = 0; i < Records.Count; i++)
      {
        if (Records[i].FactionName == facName)
        {
          return Records[i];
        }
      }

      var r = new FactionRecord { FactionName = facName };
      Records.Add(r);
      return r;
    }

    // Synced update for every alive faction's LastTeamName (call outside GetLocalPlayer()).
    internal static void SyncLastTeamNames()
    {
      for (var i = 0; i < Records.Count; i++)
      {
        var rec = Records[i];
        if (rec.Contracts <= 0) continue;
        if (FactionManager.TryGetFactionByName(rec.FactionName, out var fac)
            && fac != null && fac.Player != null && fac.ScoreStatus != ScoreStatus.Defeated
            && Diplomacy.IsGoodSide(fac.Player))
        {
          var team = fac.Player.GetPlayerData().Team;
          if (team != null)
          {
            rec.LastTeamName = team.Name;
          }
        }
      }
    }

    // Aggregates all eligible clients by their CURRENT team at the moment of query, sorted descending.
    // Pure read-only (safe to call inside local UI rendering without mutating shared state).
    internal static List<TeamStanding> Standings()
    {
      var list = new List<TeamStanding>();
      for (var i = 0; i < Records.Count; i++)
      {
        var rec = Records[i];
        if (rec.Contracts <= 0)
        {
          continue;
        }

        Team team = null;
        var teamName = rec.LastTeamName;
        var foundFac = FactionManager.TryGetFactionByName(rec.FactionName, out var fac);
        if (foundFac && fac != null && fac.Player != null && fac.ScoreStatus != ScoreStatus.Defeated)
        {
          // Alive faction: excluded if it went over to an evil side; returns automatically if it turns back
          if (!Diplomacy.IsGoodSide(fac.Player))
          {
            continue;
          }

          team = fac.Player.GetPlayerData().Team;
          if (team == null)
          {
            continue;
          }

          teamName = team.Name;
        }
        else
        {
          // Destroyed faction: points stay with its current team (if player still on a team) or last known team
          if (foundFac && fac != null && fac.Player != null)
          {
            var cur = fac.Player.GetPlayerData().Team;
            if (cur != null && TeamHasEligibleMember(cur))
            {
              team = cur;
            }
          }

          if (team == null)
          {
            team = ResolveTeamByName(teamName, rec.TraditionalSouth, rec.TraditionalNorth);
          }

          if (team == null || !TeamHasEligibleMember(team))
          {
            continue;
          }

          teamName = team.Name;
        }

        if (team == null || team == TeamSetup.ExplorersLeague)
        {
          continue;
        }

        var st = FindOrAddStanding(list, team, teamName);
        st.Contracts += rec.Contracts;
        st.SizePoints += rec.SizePoints;
        if (rec.LastOrder > st.LastOrder)
        {
          st.LastOrder = rec.LastOrder;
        }
      }

      // Insertion sort descending: Contracts -> SizePoints -> LastOrder
      for (var i = 1; i < list.Count; i++)
      {
        var key = list[i];
        var j = i - 1;
        while (j >= 0 && CompareStanding(key, list[j]) > 0)
        {
          list[j + 1] = list[j];
          j--;
        }

        list[j + 1] = key;
      }

      return list;
    }

    internal static int CompareStanding(TeamStanding a, TeamStanding b)
    {
      if (a.Contracts != b.Contracts) return a.Contracts > b.Contracts ? 1 : -1;
      if (a.SizePoints != b.SizePoints) return a.SizePoints > b.SizePoints ? 1 : -1;
      if (a.LastOrder != b.LastOrder) return a.LastOrder > b.LastOrder ? 1 : -1;
      return 0;
    }

    // E3: if the Great Alliance breaks AFTER Brann swore to it, he goes with the half he did more contracts for
    internal static bool PreferSouthAfterBreak()
    {
      var southC = 0;
      var southSz = 0;
      var southLast = 0;
      var northC = 0;
      var northSz = 0;
      var northLast = 0;
      for (var i = 0; i < Records.Count; i++)
      {
        var r = Records[i];
        if (r.TraditionalSouth)
        {
          southC += r.Contracts;
          southSz += r.SizePoints;
          if (r.LastOrder > southLast) southLast = r.LastOrder;
        }
        else if (r.TraditionalNorth)
        {
          northC += r.Contracts;
          northSz += r.SizePoints;
          if (r.LastOrder > northLast) northLast = r.LastOrder;
        }
      }

      if (southC != northC) return southC > northC;
      if (southSz != northSz) return southSz > northSz;
      if (southLast != northLast) return southLast > northLast;
      return true; // tie / 0 contracts -> Ironforge's half (South)
    }

    internal static string FormatStandingShort(int maxTeams = 3)
    {
      var st = Standings();
      if (st.Count == 0)
      {
        return "No contracts completed yet";
      }

      var s = "";
      var lim = st.Count < maxTeams ? st.Count : maxTeams;
      for (var i = 0; i < lim; i++)
      {
        s += (i > 0 ? "   " : "") + st[i].TeamName + " " + I2S(st[i].Contracts);
      }

      return s;
    }

    internal static string FormatScoreboardLine()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return null;
      }

      if (AdventurerState.SwornTeam != null)
      {
        return "Explorers' League: Sworn to " + AdventurerState.SwornTeam.Name;
      }

      var st = Standings();
      if (st.Count == 0)
      {
        return null;
      }

      var parts = "";
      for (var i = 0; i < st.Count; i++)
      {
        parts += (i > 0 ? ", " : "") + st[i].TeamName + " " + I2S(st[i].Contracts);
      }

      return "Explorers' League: " + parts;
    }

    private static TeamStanding FindOrAddStanding(List<TeamStanding> list, Team team, string name)
    {
      for (var i = 0; i < list.Count; i++)
      {
        if (list[i].Team == team)
        {
          return list[i];
        }
      }

      var s = new TeamStanding { Team = team, TeamName = name };
      list.Add(s);
      return s;
    }

    private static Team ResolveTeamByName(string teamName, bool isSouth, bool isNorth)
    {
      if (!string.IsNullOrEmpty(teamName))
      {
        foreach (var t in FactionManager.GetAllTeams())
        {
          if (t != null && t.Name == teamName && TeamHasEligibleMember(t))
          {
            return t;
          }
        }
      }

      // If the Great Alliance broke after this client fell, map to its traditional half
      if (isSouth && TeamSetup.SouthAlliance != null) return TeamSetup.SouthAlliance;
      if (isNorth && TeamSetup.NorthAlliance != null) return TeamSetup.NorthAlliance;
      return null;
    }

    private static bool TeamHasEligibleMember(Team team)
    {
      if (team == null)
      {
        return false;
      }

      foreach (var f in team.GetAllFactions())
      {
        if (f.Player != null && f.ScoreStatus != ScoreStatus.Defeated && Diplomacy.IsGoodSide(f.Player))
        {
          return true;
        }
      }

      return false;
    }
  }
}
