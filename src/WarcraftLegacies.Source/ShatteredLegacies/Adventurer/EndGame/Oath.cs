using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame
{
  // 0.89.2 (Section 1): Brann's Oath -- how he picks a side and wins together with his sworn team.
  // - Manual: from turn 30 with >= 6 completed contracts (panel / Office button).
  // - Automatic: when ANY team (including evil teams, Correction E) has >= 9 members (1-turn warning, then swear),
  //   or at turn 60 (1-turn warning at turn 59).
  // - Sjonnir: TombAndSide calls Oath.Swear() when Sjonnir falls.
  // - Independent of Features.BrannEndGame; gated by Features.BrannOath.
  internal static class Oath
  {
    internal const int ManualMinTurn = 30;
    internal const int ManualMinContracts = 6;
    internal const int AutoTurn = 60;
    internal const int AutoMembers = 9;

    internal static bool Sworn;
    private static bool _turnWarned;
    private static int _nineWarnTurn = -1;
    private static AiRepeat _task;

    internal static void Setup()
    {
      if (!Features.BrannOath || _task != null)
      {
        return;
      }

      _task = AiApi.Every("brann oath", 5f, Tick);
    }

    internal static void Stop()
    {
      _task?.Stop();
      _task = null;
    }

    internal static void ResetForTest()
    {
      Stop();
      Sworn = false;
      _turnWarned = false;
      _nineWarnTurn = -1;
    }

    internal static bool CanSwearManual(out string reason)
    {
      reason = "";
      if (!Features.BrannOath)
      {
        reason = "Oath is off";
        return false;
      }

      if (Sworn || AdventurerState.Standing != AdventurerState.StandingNeutral)
      {
        reason = "Already sworn";
        return false;
      }

      if (GameTimeManager.Turn < ManualMinTurn)
      {
        reason = "from turn " + I2S(ManualMinTurn);
        return false;
      }

      if (Loyalty.TotalContracts < ManualMinContracts)
      {
        reason = I2S(Loyalty.TotalContracts) + " of " + I2S(ManualMinContracts) + " contracts";
        return false;
      }

      return true;
    }

    internal static Team PreviewTeam(out int contracts)
    {
      contracts = 0;
      var standings = Loyalty.Standings();
      if (standings.Count > 0)
      {
        contracts = standings[0].Contracts;
        return standings[0].Team;
      }

      return FindFallbackTeam();
    }

    internal static void Tick()
    {
      if (!Features.BrannOath || Sworn || !AdventurerState.Active
          || AdventurerState.Standing != AdventurerState.StandingNeutral)
      {
        return;
      }

      var turn = GameTimeManager.Turn;
      if (turn >= AutoTurn)
      {
        Swear();
        return;
      }

      if (!_turnWarned && turn == AutoTurn - 1)
      {
        _turnWarned = true;
        AnnounceAll("Next turn Brann Bronzebeard will swear himself to a side (" + Loyalty.FormatStandingShort() + ").");
      }

      // Correction E: auto-Oath triggers when ANY team (including evil teams) reaches 9 members
      if (_nineWarnTurn >= 0)
      {
        if (turn >= _nineWarnTurn + 1)
        {
          Swear();
        }

        return;
      }

      foreach (var team in FactionManager.GetAllTeams())
      {
        if (team != null && TeamVictory.Count(team) >= AutoMembers)
        {
          _nineWarnTurn = turn;
          AnnounceAll(team.Name + " has " + I2S(TeamVictory.Count(team))
                      + " members! Next turn Brann Bronzebeard will swear himself to a side.");
          return;
        }
      }
    }

    internal static bool Swear()
    {
      if (!Features.BrannOath || Sworn || !AdventurerState.Active)
      {
        return false;
      }

      if (AdventurerState.Standing == AdventurerState.StandingUndead && AdventurerState.SwornTeam != null)
      {
        Sworn = true;
        return false;
      }

      var winner = PreviewTeam(out var contracts);
      if (winner == null)
      {
        return false;
      }

      Sworn = true;

      // End posted & running contracts for OTHER teams with full refund; own team's contracts go on
      for (var i = ContractEngine.Posted.Count - 1; i >= 0; i--)
      {
        var c = ContractEngine.Posted[i];
        if (Player(c.ClientSlot).GetPlayerData().Team != winner)
        {
          ContractEngine.EndContract(c, ContractStatus.Void);
        }
      }

      for (var i = ContractEngine.Active.Count - 1; i >= 0; i--)
      {
        var c = ContractEngine.Active[i];
        if (Player(c.ClientSlot).GetPlayerData().Team != winner)
        {
          ContractEngine.EndContract(c, ContractStatus.Void);
        }
      }

      for (var i = 0; i < 24; i++)
      {
        AdventurerState.HostileTo[i] = false;
        if (Player(i).GetPlayerData().Team == winner)
        {
          Locks.ClientUntilTurn[i] = 0;
        }
      }

      AdventurerState.Standing = AdventurerState.StandingJoined;
      AdventurerState.SwornTeam = winner;
      AdventurerState.SwornTeamName = winner.Name;

      // E2: actually join the team so scoreboard, TeamVictory.Win and diplomacy align
      if (AdventurerState.Owner != null)
      {
        AdventurerState.Owner.GetPlayerData().SetTeam(winner);
      }

      Diplomacy.Refresh();
      Cue.PlayAll(Cue.Oath);

      var countText = contracts == 1 ? "1 contract" : I2S(contracts) + " contracts";
      var msg = "Brann Bronzebeard swears himself to the " + winner.Name + " (" + countText + ").";
      AnnounceAll(msg);
      AiApi.LogPin("Brann Oath -> " + winner.Name + " (" + countText + ")");

      // Section 1: if that team has already won, Brann wins at once
      if (TeamVictory.HasWon(winner) && AdventurerState.Owner != null)
      {
        TeamVictory.AwardLateWin(AdventurerState.Owner, winner);
      }

      return true;
    }

    private static Team FindFallbackTeam()
    {
      // Section 1: if nobody ever had a contract done, join Ironforge's team
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (Diplomacy.IsIronforgeAlive(p))
        {
          var t = p.GetPlayerData().Team;
          if (t != null && t != TeamSetup.ExplorersLeague)
          {
            return t;
          }
        }
      }

      // Fallback: first living eligible good faction's team
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (Diplomacy.IsGoodSide(p))
        {
          var t = p.GetPlayerData().Team;
          if (t != null && t != TeamSetup.ExplorersLeague)
          {
            return t;
          }
        }
      }

      return null;
    }

    private static void AnnounceAll(string msg)
    {
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f, "|cffffcc00THE OATH:|r " + msg);
      }
    }
  }
}
