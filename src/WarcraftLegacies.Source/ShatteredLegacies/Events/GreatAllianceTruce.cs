using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.80.4 (TODO C1): the truce after the Great Alliance broke -- the North and the South Alliance stay allied without
  // shared vision (WL's teams only ally within a team: the two sides are allied here, pair by pair). A player who joins
  // one side during the truce (Gilneas, a conquered vassal) gets the truce with the other side; one who leaves a side
  // for another team loses it. Applied 0.1 s after the team change, so the conquest's own clean-up
  // (UnallyOutsideTeam) runs first.
  // When the truce ends: war between the sides.
  // 0.89.2: Brann's slot is skipped here; Diplomacy.Refresh() mirrors his sworn team's relations without SharedXP.
  internal static class GreatAllianceTruce
  {
    private static bool _listening;

    // a member of one side: allied (no vision) with every member of the other side
    internal static void Apply(player p)
    {
      Listen();
      if (GetPlayerId(p) == AdventurerConfig.BrannSlot)
      {
        if (AdventurerState.Active)
        {
          Diplomacy.Refresh();
        }

        return;
      }

      var team = p.GetPlayerData().Team;
      if (!GreatAlliance.InTruce || !IsSide(team))
      {
        return;
      }

      var other = team == TeamSetup.NorthAlliance ? TeamSetup.SouthAlliance : TeamSetup.NorthAlliance;
      SetWith(p, other, AllianceState.Allied);
    }

    private static void SetWith(player p, Team team, AllianceState state)
    {
      for (var i = 0; i < 24; i++)
      {
        if (i == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var q = Player(i);
        if (q != p && q.GetPlayerData().Team == team)
        {
          p.SetAllianceState(q, state);
          q.SetAllianceState(p, state);
        }
      }
    }

    private static void Listen()
    {
      if (_listening)
      {
        return;
      }

      _listening = true;
      for (var i = 0; i < 24; i++)
      {
        Player(i).GetPlayerData().PlayerJoinedTeam += e => Later(e.Player, e.PreviousTeam);
      }
    }

    // during the truce: joined a side -> the truce with the other side; left a side for another team -> no more truce
    // with the side it left's counterpart
    private static void Later(player p, Team previous)
    {
      if (!GreatAlliance.InTruce)
      {
        return;
      }

      var t = CreateTimer();
      TimerStart(t, 0.1f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("truce join", () =>
        {
          if (IsSide(p.GetPlayerData().Team))
          {
            Apply(p);
          }
          else if (IsSide(previous) && GreatAlliance.InTruce)
          {
            SetWith(p, previous == TeamSetup.NorthAlliance ? TeamSetup.SouthAlliance : TeamSetup.NorthAlliance,
              AllianceState.Unallied);
          }
        });
      });
    }

    private static bool IsSide(Team team) => team == TeamSetup.NorthAlliance || team == TeamSetup.SouthAlliance;

    internal static void War()
    {
      for (var i = 0; i < 24; i++)
      {
        if (i == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var p = Player(i);
        if (p.GetPlayerData().Team != TeamSetup.NorthAlliance)
        {
          continue;
        }

        for (var j = 0; j < 24; j++)
        {
          if (j == AdventurerConfig.BrannSlot)
          {
            continue;
          }

          var q = Player(j);
          if (q.GetPlayerData().Team == TeamSetup.SouthAlliance)
          {
            p.SetAllianceState(q, AllianceState.Unallied);
            q.SetAllianceState(p, AllianceState.Unallied);
          }
        }
      }

      if (AdventurerState.Active)
      {
        Diplomacy.Refresh();
      }
    }
  }
}
