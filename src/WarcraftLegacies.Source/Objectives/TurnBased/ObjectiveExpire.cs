using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.GameTime;
using MacroTools.Localization;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.Objectives.TurnBased;

/// <summary>
/// Starts completed, then fails when the specified turn has been reached.
/// </summary>
public sealed class ObjectiveExpire : Objective
{
  private const int WarningTurnsBeforeExpiry = 2;

  private readonly string _questName;
  private readonly List<Faction> _assignedFactions = new();

  /// <param name="expirationTurn">The turn on which this objective will fail</param>
  /// <param name="questName">The name of the quest this objective belongs to</param>
  /// <summary>
  /// [SL] (0.53): added to every expiration turn while set -- a faction that arrives in the middle of the game gets its
  /// quests' deadlines counted from its arrival (Shattered Legacies turning points set it around the registration).
  /// </summary>
  public static int ExpirationOffset { get; set; }

  /// <summary>[SL] (0.57.2): the turn on which this objective fails (readable, e.g. for the bot's quest timing).</summary>
  public int ExpirationTurn { get; }

  public ObjectiveExpire(int expirationTurn, string questName)
  {
    // [SL] (0.89.5): double quest turn deadlines unless entangled with cross-faction scripted events (Plague / Blackrock) or already >= 24t.
    if (ShouldDoubleDeadline(expirationTurn, questName))
    {
      expirationTurn *= 2;
    }

    expirationTurn += ExpirationOffset; // [SL]
    ExpirationTurn = expirationTurn;    // [SL]
    SetDescription("Turn {turn} hasn't started", ("{turn}", expirationTurn.ToString()));
    _questName = questName;
    ShowsInPopups = false;

    GameTimeManager.RegisterOnTurn(expirationTurn, OnExpire, diagnosticName: "ObjectiveExpire:38");

    if (expirationTurn > WarningTurnsBeforeExpiry)
    {
      GameTimeManager.RegisterOnTurn(expirationTurn - WarningTurnsBeforeExpiry, OnWarning, diagnosticName: "ObjectiveExpire:42");
    }
  }

  // [SL] (0.89.5): excludes Lordaeron Plague-entangled quests and Blackrock Unification from turn doubling.
  private static bool ShouldDoubleDeadline(int turn, string questName)
  {
    if (turn <= 0 || turn >= 24)
    {
      return false;
    }

    return questName != "Blackrock and Roll"
           && questName != "Hearthlands"
           && questName != "Hearthglen"
           && questName != "The Defense of Strahnbrad"
           && questName != "Blackrock Unification";
  }

  public override void OnAdd(Faction whichFaction)
  {
    _assignedFactions.Add(whichFaction);
    Progress = QuestProgress.Complete;
  }

  private void OnExpire()
  {
    Progress = QuestProgress.Failed;
  }

  private void OnWarning()
  {
    if (Progress == QuestProgress.Complete)
    {
      return;
    }

    foreach (var assignedFaction in _assignedFactions)
    {
      var assignedFactionPlayer = assignedFaction.Player;
      if (assignedFactionPlayer != null)
      {
        assignedFactionPlayer.DisplayTextTo(Loc.Format(
          "\n|c00FF7F00WARNING|r - Quest {quest} will expire in {turns} turns.",
          ("{quest}", Loc.Get(_questName)),
          ("{turns}", WarningTurnsBeforeExpiry.ToString())));
      }
    }
  }
}
