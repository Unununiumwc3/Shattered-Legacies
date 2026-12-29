using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.80.4 (TODO C1, maintainer): THE GREAT ALLIANCE, on both of Lordaeron's paths.
  // - From the start the North (Lordaeron, Dalaran, Quel'thalas) and the South (Stormwind, Ironforge, Kul Tiras) are
  //   one team, "Great Alliance", with shared vision. ChangeTeam.JoinOrAlone sends a faction that would join the North
  //   or South Alliance (Gilneas) to it while it stands.
  // - Breaking away: the southern kingdoms still in it on their start faction vote at their Hourglass ("Leave the
  //   Great Alliance", RZa1). It breaks once ALL of them have voted; bots vote at once, so one human southern player
  //   keeps it together. No southern kingdom left in it = it stands.
  // - The Thandol Span opens at 20:00 while it stands (ThandolBridge; WL's rocks would go at turn 30).
  // - The break: the members go back to the North / South Alliance (their faction's traditional team; anyone else to
  //   the North -- a conquered vassal follows its master on the conquest's next check). A truce follows: 25 min for a
  //   break before 30:00; 20 min from 30:00 on (0.88.2: +10 min). North and South stay allied without shared vision,
  //   the Thandol Span is sealed by stones that cannot be attacked, a "Truce" timer bar runs at the top.
  // - When the truce ends: war between North and South, the stones go, a lore announcement.
  // The tax (GreatAllianceTaxation) runs while it stands.
  // 0.82.0 (TODO C12): the Thandol Span is open from the start while the Great Alliance stands (no preplaced rocks;
  // sealed only on truce). The alliance also breaks if fewer than 6 tax mules reach Dalaran in a 10-minute window.
  internal static class GreatAlliance
  {
    internal const float LongTruceUntil = 1800f; // a break before 30:00 gets the long truce
    internal const float LongTruce = 1500f;      // 0.88.2: 25 min (+10 min)
    internal const float ShortTruce = 1200f;     // 0.88.2: 20 min (+10 min)
    internal const string TeamName = "Great Alliance";

    internal static Team Alliance; // the team
    internal static bool Standing;  // the Great Alliance exists
    internal static bool InTruce;   // broken, truce running
    internal static float TruceSecondsLeft => InTruce && _truceTimer != null ? TimerGetRemaining(_truceTimer) : 0f;
    internal static bool AtWar;     // broken, truce over

    private static timer _clock;    // game time (started at map init)
    private static timer _truceTimer;
    private static timerdialog _truceDialog;
    private static readonly int[] _limit = new int[24]; // the Leave research's max allowed as last set (-1 = never)

    internal static float Now => _clock == null ? 0f : TimerGetElapsed(_clock);

    internal static void Setup()
    {
      _clock = CreateTimer();
      TimerStart(_clock, 1000000f, false, null);
      for (var i = 0; i < 24; i++)
      {
        _limit[i] = -1;
      }

      // after WL's teams and the faction picks (PlayerSetup, FactionChoiceDialogSetup run at map init)
      var form = CreateTimer();
      TimerStart(form, 1f, false, () =>
      {
        DestroyTimer(form);
        AiApi.Safe("great alliance", Form);
      });
    }

    // the Great Alliance's side of a team change (ChangeTeam.JoinOrAlone): North / South joins go to it while it stands
    // 0.86.1 (N55): also redirects to DesperationAlliance ("The Grand Alliance") once formed.
    internal static Team Redirect(Team team)
    {
      if (team == TeamSetup.NorthAlliance || team == TeamSetup.SouthAlliance)
      {
        if (Standing && Alliance != null)
        {
          return Alliance;
        }

        if (DesperationAlliance.Formed && DesperationAlliance.Team != null)
        {
          return DesperationAlliance.Team;
        }
      }

      return team;
    }

    internal static bool IsSouth(string factionName) =>
      factionName == "Stormwind" || factionName == "Ironforge" || factionName == "Kul'tiras";

    // a southern kingdom on its start faction, still in the Great Alliance: it votes
    internal static bool IsVoter(player p) =>
      Standing && p.GetPlayerData().Team == Alliance && IsSouth(p.GetPlayerData().Faction?.Name);

    private static void Form()
    {
      Alliance = new Team(TeamName);
      FactionManager.Register(Alliance);
      var northSlots = new List<int>();
      var southSlots = new List<int>();
      var moved = 0;
      for (var i = 0; i < 24; i++)
      {
        var data = Player(i).GetPlayerData();
        if (data.Faction != null && (data.Team == TeamSetup.NorthAlliance || data.Team == TeamSetup.SouthAlliance))
        {
          if (data.Team == TeamSetup.NorthAlliance)
          {
            northSlots.Add(i);
          }
          else
          {
            southSlots.Add(i);
          }

          data.SetTeam(Alliance);
          moved++;
        }
      }

      DesperationAlliance.RecordInitialSlots(northSlots, southSlots);

      Standing = true;
      ThandolBridge.IsOpen = true;
      RefreshLimits();
      GreatAllianceTaxation.Activate();
      GreatAllianceVote.Setup();
      AiApi.Every("great alliance", 5f, Watch);
      var news = CreateTimer();
      TimerStart(news, 64f - Now, false, () =>
      {
        DestroyTimer(news);
        AiApi.Safe("great alliance news", AnnounceStart);
      });
      AiApi.LogPin("great alliance: formed with " + I2S(moved) + " factions");
    }

    private static void AnnounceStart()
    {
      if (!Standing)
      {
        return;
      }

      Tell("|cffffcc00The Great Alliance stands.|r Lordaeron, Dalaran and Quel'thalas in the north, Stormwind, Ironforge "
           + "and Kul Tiras in the south fight as one. The Thandol Span is open. Starting at minute 5, five Imperial "
           + "Tax mules depart Stormwind every 5 minutes -- at least 6 must reach Dalaran every 10 minutes or the "
           + "alliance breaks. The southern kingdoms may also vote to leave at their Hourglass of Fate.", 25f);
    }

    // every 5 s: the vote's limits, bots' votes, the break
    private static void Watch()
    {
      RefreshLimits();
      if (!Standing)
      {
        return;
      }

      GreatAllianceVote.BotsVote();
      if (GreatAllianceVote.AllVoted())
      {
        Break("vote", null);
      }
    }

    // only voters see "Leave the Great Alliance" on their Hourglass (it is in every Hourglass' list)
    internal static void RefreshLimits()
    {
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var want = IsVoter(p) || (Standing && GetPlayerTechCount(p, HourglassData.LeaveGreatAlliance, true) > 0) ? 1 : 0;
        if (_limit[i] != want)
        {
          _limit[i] = want;
          SetPlayerTechMaxAllowed(p, HourglassData.LeaveGreatAlliance, want);
        }
      }
    }

    internal static void BreakByTaxFailure(int arrived, int required)
    {
      var intro = "|cffff6666The Imperial Tax has failed!|r Only " + I2S(arrived) + " of " + I2S(required)
                  + " tax mules reached Dalaran in the last 10 minutes. Furious at the broken tribute and the south's "
                  + "failure to guard the road, Lordaeron dissolves the Great Alliance!";
      Break("tax failure (" + I2S(arrived) + "/" + I2S(required) + ")", intro);
    }

    private static void Break(string reason, string customIntro)
    {
      if (!Standing)
      {
        return;
      }

      var now = Now;
      var end = now < LongTruceUntil ? now + LongTruce : now + ShortTruce;

      Standing = false;
      InTruce = true;
      for (var i = 0; i < 24; i++)
      {
        var data = Player(i).GetPlayerData();
        if (data.Team == Alliance)
        {
          if (i == AdventurerConfig.BrannSlot)
          {
            // E3: if Brann swore to the Great Alliance before it broke, he goes with the half he did more contracts for
            var target = Loyalty.PreferSouthAfterBreak() ? TeamSetup.SouthAlliance : TeamSetup.NorthAlliance;
            data.SetTeam(target);
            AdventurerState.SwornTeam = target;
            AdventurerState.SwornTeamName = target.Name;
          }
          else
          {
            data.SetTeam(data.Faction?.TraditionalTeam == TeamSetup.SouthAlliance
              ? TeamSetup.SouthAlliance
              : TeamSetup.NorthAlliance);
          }
        }
      }

      for (var i = 0; i < 24; i++)
      {
        GreatAllianceTruce.Apply(Player(i)); // members of the North / South Alliance only
      }

      if (AdventurerState.Active)
      {
        Diplomacy.Refresh();
      }

      RefreshLimits();
      ThandolBridge.Seal();
      GreatAllianceTaxation.OnBreak();
      _truceTimer = CreateTimer();
      TimerStart(_truceTimer, end - now, false, () => AiApi.Safe("truce over", EndTruce));
      _truceDialog = CreateTimerDialog(_truceTimer);
      TimerDialogSetTitle(_truceDialog, "Truce");
      if (!Adventurer.AdventurerState.Active || !Adventurer.AdventurerState.IsHuman
          || GetLocalPlayer() != Adventurer.AdventurerState.Owner)
      {
        TimerDialogDisplay(_truceDialog, true);
      }
      var minutes = R2I((end - now + 30f) / 60f);
      var lead = customIntro ?? "|cffff6666The Great Alliance is broken!|r The southern kingdoms go their own way.";
      Tell(lead + " The North and the South Alliance keep a truce for " + I2S(minutes)
           + " minutes: still allied, but without shared vision, and the Thandol Span is sealed. When the truce ends, "
           + "North and South are at war.", 25f);
      AiApi.LogPin("great alliance: broken (" + reason + ") at " + I2S(R2I(now)) + " s, truce until " + I2S(R2I(end)) + " s");
    }

    private static void EndTruce()
    {
      InTruce = false;
      AtWar = true;
      TimerDialogDisplay(_truceDialog, false);
      DestroyTimerDialog(_truceDialog);
      PauseTimer(_truceTimer);
      DestroyTimer(_truceTimer);
      GreatAllianceTruce.War();
      ThandolBridge.Open();
      // lore text: open (TODO C1) -- a default
      Tell("|cffff6666The truce is over.|r Old grievances boil over -- the levy for the internment camps, Lordaeron's "
           + "debts from the Second War, the fate of Alterac. The stones on the Thandol Span are cleared, and the "
           + "kingdoms of the north and the south march against each other. |cffff6666North and South are at war.|r",
        25f);
      AiApi.LogPin("great alliance: truce over at " + I2S(R2I(Now)) + " s -- North and South at war");
    }

    // 0.86.1 (N55): cancel any running truce and clear Thandol Span when DesperationAlliance merges North & South
    internal static void CancelTruceForMerge()
    {
      if (InTruce)
      {
        InTruce = false;
        if (_truceDialog != null)
        {
          TimerDialogDisplay(_truceDialog, false);
          DestroyTimerDialog(_truceDialog);
          _truceDialog = null;
        }

        if (_truceTimer != null)
        {
          PauseTimer(_truceTimer);
          DestroyTimer(_truceTimer);
          _truceTimer = null;
        }
      }

      AtWar = false;
      ThandolBridge.Open();
    }

    internal static void Tell(string text, float seconds)
    {
      Timelines.Core.Announcer.Story(text, null, seconds > 12f ? 12f : seconds);
    }

    // 0.88.1: Scope routine tactical notices (e.g. individual Tax mule deaths) to involved teams only
    internal static void TellInvolved(player extra, string text, float seconds)
    {
      if (string.IsNullOrEmpty(text))
      {
        return;
      }

      var extraTeam = extra != null && GetPlayerId(extra) < 24 ? extra.GetPlayerData().Team : null;
      for (var i = 0; i < 24; i++)
      {
        var q = Player(i);
        var qt = q.GetPlayerData().Team;
        if ((Alliance != null && qt == Alliance) || (extraTeam != null && qt == extraTeam))
        {
          DisplayTimedTextToPlayer(q, 0, 0, seconds, text);
        }
      }
    }
  }
}
