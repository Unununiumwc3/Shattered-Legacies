using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Aid Ledger.
  // Rolling 20-turn Aid Value (AV) per team. Teams above average pay +25% / +50% (and lose L contracts);
  // teams >200 below average get -25%. Difference goes to/from the League, not Brann.
  internal static class AidLedger
  {
    internal const int WindowTurns = 20;

    internal sealed class Entry
    {
      internal string TeamName;
      internal int Turn;
      internal int Av;
    }

    internal static List<Entry> Records = new();

    internal static void Record(player beneficiary, int av)
    {
      if (beneficiary == null || av <= 0)
      {
        return;
      }

      var team = beneficiary.GetPlayerData().Team;
      if (team == null)
      {
        return;
      }

      RecordForTeam(team.Name, GameTimeManager.Turn, av);
    }

    internal static void RecordForTeam(string teamName, int turn, int av)
    {
      if (string.IsNullOrEmpty(teamName) || av <= 0)
      {
        return;
      }

      Records.Add(new Entry { TeamName = teamName, Turn = turn, Av = av });
    }

    internal static int TeamAv(string teamName, int currentTurn)
    {
      var cutoff = currentTurn - WindowTurns;
      var sum = 0;
      for (var i = 0; i < Records.Count; i++)
      {
        var r = Records[i];
        if (r.Turn >= cutoff && r.TeamName == teamName)
        {
          sum += r.Av;
        }
      }

      return sum;
    }

    // Pure fee modifier calculation for headless verification (B 15.2)
    // Returns fee multiplier percent: 75, 100, 125, or 150. Sets blocksLarge = true when delta > 400.
    internal static int FeePercentPure(int teamAv, float avgGoodTeamAv, out bool blocksLarge)
    {
      var delta = teamAv - avgGoodTeamAv;
      if (delta > 400f)
      {
        blocksLarge = true;
        return 150;
      }

      blocksLarge = false;
      if (delta >= 200f)
      {
        return 125;
      }

      if (delta < -200f)
      {
        return 75;
      }

      return 100;
    }

    internal static int AdjustedFee(player client, int baseFee, out bool blocksLarge)
    {
      blocksLarge = false;
      if (client == null)
      {
        return baseFee;
      }

      var clientTeam = client.GetPlayerData().Team;
      if (clientTeam == null)
      {
        return baseFee;
      }

      var turn = GameTimeManager.Turn;
      var goodTeams = new List<string>();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!Diplomacy.MayHire(p))
        {
          continue;
        }

        var t = p.GetPlayerData().Team;
        if (t != null && !goodTeams.Contains(t.Name))
        {
          goodTeams.Add(t.Name);
        }
      }

      if (goodTeams.Count == 0)
      {
        return baseFee;
      }

      var total = 0;
      for (var i = 0; i < goodTeams.Count; i++)
      {
        total += TeamAv(goodTeams[i], turn);
      }

      var avg = total / (float)goodTeams.Count;
      var pct = FeePercentPure(TeamAv(clientTeam.Name, turn), avg, out blocksLarge);
      return (baseFee * pct) / 100;
    }

    internal static void ResetForTest()
    {
      Records.Clear();
    }
  }
}
