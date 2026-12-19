using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.80.4 (TODO C1): the southern kingdoms' vote to leave the Great Alliance -- research RZa1 at the Hourglass of Fate
  // (gen_hourglass.py). Every vote is announced; the break itself is GreatAlliance.Break (checked every 5 s and right
  // after a vote, deferred out of the research event). Bots vote at once (a free order at their Hourglass).
  internal static class GreatAllianceVote
  {
    internal static void Setup()
    {
      var done = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(done, Player(i), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(done, () =>
      {
        if (GetResearched() != HourglassData.LeaveGreatAlliance)
        {
          return;
        }

        var p = GetTriggerPlayer();
        var later = CreateTimer();
        TimerStart(later, 0.1f, false, () =>
        {
          DestroyTimer(later);
          AiApi.Safe("great alliance vote", () => OnVote(p));
        });
      });
    }

    private static void OnVote(player p)
    {
      if (!GreatAlliance.Standing)
      {
        return;
      }

      CountVotes(out var voters, out var voted);
      var name = p.GetPlayerData().Faction?.ColoredName ?? GetPlayerName(p);
      GreatAlliance.Tell(name + "|r |cffffcc00votes to leave the Great Alliance|r (" + I2S(voted) + " of " + I2S(voters)
                         + " southern kingdoms).", 15f);
      AiApi.LogPin("great alliance: P" + I2S(GetPlayerId(p)) + " voted to leave (" + I2S(voted) + "/" + I2S(voters) + ")");
    }

    private static void CountVotes(out int voters, out int voted)
    {
      voters = 0;
      voted = 0;
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!GreatAlliance.IsVoter(p))
        {
          continue;
        }

        voters++;
        if (GetPlayerTechCount(p, HourglassData.LeaveGreatAlliance, true) > 0)
        {
          voted++;
        }
      }
    }

    // every southern kingdom still in it has voted (none left = it stands)
    internal static bool AllVoted()
    {
      CountVotes(out var voters, out var voted);
      return voters > 0 && voted == voters;
    }

    private const float BotVoteAfterSec = 125f; // 0.82.0: wait ~1 min after the 1:04 Great Alliance announcement

    internal static void BotsVote()
    {
      if (GreatAlliance.Now < BotVoteAfterSec)
      {
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!GreatAlliance.IsVoter(p) || !AiApi.IsBot(p) || !AiApi.ControlsHourglass(p)
            || GetPlayerTechCount(p, HourglassData.LeaveGreatAlliance, true) > 0)
        {
          continue;
        }

        var glass = Hourglass.Get(i);
        if (glass != null && GetUnitCurrentOrder(glass) == 0)
        {
          AiApi.FreeOrder(p, glass, HourglassData.LeaveGreatAlliance);
        }
      }
    }
  }
}
