using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.81.4 (C10, maintainer): the winner announcement. WL's 90-Control-Point victory is gone
  /// (GameModes/GameModeExtensions.SetupControlPointVictory). The first team with MORE THAN 10 members wins --
  /// conquered factions join their conqueror's team, so a winning team grows. The win is soft: announced once, the game
  /// goes on; a box under the scoreboard keeps the winner's name (and the game time of the win), the dump records it.
  /// A member is a faction with a player that is not defeated.
  /// </summary>
  internal static class TeamVictory
  {
    internal const int Members = 11;
    private static bool _won;
    private static timer _clock;
    private static timerdialog _box;

    internal static string Winner { get; private set; } = "";

    internal static void Setup()
    {
      GameTimer(); // the game clock starts with the setup
      AiRepeat t = null;
      t = AiApi.Every("team victory", 5f, () =>
      {
        if (_won)
        {
          t.Stop();
          return;
        }

        foreach (var team in FactionManager.GetAllTeams())
        {
          if (team != null && Count(team) >= Members)
          {
            Win(team);
            t.Stop();
            return;
          }
        }
      });
    }

    internal static int Count(Team team)
    {
      var n = 0;
      foreach (var f in team.GetAllFactions())
      {
        if (f.Player != null && f.ScoreStatus != ScoreStatus.Defeated)
        {
          n++;
        }
      }

      return n;
    }

    private static void Win(Team team)
    {
      _won = true;
      Winner = team.Name;
      var seconds = (int)TimerGetElapsed(GameTimer());
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 30f,
          "\n|cff911499TEAM VICTORY!|r\nThe " + team.Name + " has " + I2S(Count(team))
          + " members and wins the game! You may choose to continue playing.");
      }

      if (!string.IsNullOrEmpty(team.VictoryMusic))
      {
        PlayThematicMusic(team.VictoryMusic);
      }

      foreach (var f in team.GetAllFactions())
      {
        if (f.Player != null && f.ScoreStatus != ScoreStatus.Defeated)
        {
          GameLogic.Mmd.MmdManager.SetResult(f.Player, "win");
        }
      }

      GameLogic.Mmd.MmdManager.WriteToMmd();

      // the box: a paused timer showing the minute of the win, titled with the winner
      _clock = CreateTimer();
      TimerStart(_clock, seconds > 0 ? seconds : 1, false, null);
      PauseTimer(_clock);
      _box = CreateTimerDialog(_clock);
      TimerDialogSetTitle(_box, "Winner: " + team.Name);
      TimerDialogDisplay(_box, true);
      AiApi.LogPin("TEAM VICTORY: " + team.Name + " (" + I2S(Count(team)) + " members) at " + I2S(seconds / 60) + ":"
                   + (seconds % 60 < 10 ? "0" : "") + I2S(seconds % 60));
    }

    private static timer _game;

    private static timer GameTimer()
    {
      if (_game == null)
      {
        _game = CreateTimer();
        TimerStart(_game, 1000000f, false, null);
      }

      return _game;
    }
  }
}
