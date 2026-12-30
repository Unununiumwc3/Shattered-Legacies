using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.86.1 (N55): "The Grand Alliance" -- desperation merge of North Alliance and South Alliance.
  /// Triggers once when:
  ///   - The Great Alliance is not standing and The Grand Alliance has not yet formed,
  ///   - At least 2 of the initial North/South Alliance factions are DEFEATED or their player LEFT
  ///     (a team switch / betrayal does NOT count), and
  ///   - At least 1 living initial North faction and at least 1 living initial South faction remain on their sides.
  /// Cancels any active truce (opening the Thandol Span), merges all North/South Alliance members (and vassals)
  /// into "The Grand Alliance", and hooks GreatAlliance.Redirect, Alignment.IsGoodTeam, and DiplomaticAccords.
  /// </summary>
  internal static class DesperationAlliance
  {
    internal const string TeamName = "The Grand Alliance";

    internal static Team? Team;
    internal static bool Formed;

    private static readonly List<int> InitialNorth = new();
    private static readonly List<int> InitialSouth = new();
    private static bool _recorded;
    private static AiRepeat? _poll;

    internal static void Setup()
    {
      _poll = AiApi.Every("desperation alliance", 5f, Watch);
    }

    internal static void RecordInitialSlots(List<int> northSlots, List<int> southSlots)
    {
      InitialNorth.Clear();
      InitialSouth.Clear();
      for (var i = 0; i < northSlots.Count; i++)
      {
        InitialNorth.Add(northSlots[i]);
      }

      for (var i = 0; i < southSlots.Count; i++)
      {
        InitialSouth.Add(southSlots[i]);
      }

      _recorded = true;
    }

    private static bool IsDefeatedOrLeft(int slot)
    {
      var p = Player(slot);
      if (GetPlayerSlotState(p) == PLAYER_SLOT_STATE_LEFT)
      {
        return true;
      }

      var fac = p.GetPlayerData().Faction;
      return fac == null || fac.ScoreStatus == ScoreStatus.Defeated;
    }

    private static void Watch()
    {
      if (Formed)
      {
        _poll?.Stop();
        _poll = null;
        return;
      }

      if (!_recorded || GreatAlliance.Standing)
      {
        return;
      }

      var missing = 0;
      var aliveNorth = 0;
      var aliveSouth = 0;

      for (var i = 0; i < InitialNorth.Count; i++)
      {
        var slot = InitialNorth[i];
        if (IsDefeatedOrLeft(slot))
        {
          missing++;
        }
        else if (Player(slot).GetPlayerData().Team == TeamSetup.NorthAlliance)
        {
          aliveNorth++;
        }
      }

      for (var i = 0; i < InitialSouth.Count; i++)
      {
        var slot = InitialSouth[i];
        if (IsDefeatedOrLeft(slot))
        {
          missing++;
        }
        else if (Player(slot).GetPlayerData().Team == TeamSetup.SouthAlliance)
        {
          aliveSouth++;
        }
      }

      if (missing < 2 || aliveNorth < 1 || aliveSouth < 1)
      {
        return;
      }

      Form(missing, aliveNorth, aliveSouth);
    }

    private static void Form(int missing, int aliveNorth, int aliveSouth)
    {
      Formed = true;
      _poll?.Stop();
      _poll = null;

      GreatAlliance.CancelTruceForMerge();
      Team = new Team(TeamName);
      FactionManager.Register(Team);

      var moved = 0;
      for (var i = 0; i < 24; i++)
      {
        var data = Player(i).GetPlayerData();
        if (data.Team == TeamSetup.NorthAlliance || data.Team == TeamSetup.SouthAlliance)
        {
          data.SetTeam(Team);
          moved++;
        }
      }

      if (Adventurer.AdventurerState.Active && Adventurer.AdventurerState.SwornTeam != null
          && (Adventurer.AdventurerState.SwornTeam == TeamSetup.NorthAlliance
              || Adventurer.AdventurerState.SwornTeam == TeamSetup.SouthAlliance))
      {
        Adventurer.AdventurerState.SwornTeam = Team;
        Adventurer.AdventurerState.SwornTeamName = Team.Name;
        Adventurer.Slot.Diplomacy.Refresh();
      }

      GreatAlliance.Tell(
        "|cffffcc00The Grand Alliance is forged!|r With two of the human and elven kingdoms fallen, the surviving "
        + "realms of North and South put their bitter grievances aside and stand together once more. The Thandol Span "
        + "is open.",
        25f);
      AiApi.LogPin("desperation alliance: " + TeamName + " formed with " + I2S(moved) + " players (missing="
        + I2S(missing) + ", north=" + I2S(aliveNorth) + ", south=" + I2S(aliveSouth) + ")");
    }
  }
}
