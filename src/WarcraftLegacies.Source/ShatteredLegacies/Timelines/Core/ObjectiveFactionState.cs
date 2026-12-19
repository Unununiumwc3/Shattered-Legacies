using System;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.57: an objective about ANOTHER faction's state, checked every 5 seconds -- complete while `test` holds for the
  // WL faction with that name (it can go back to incomplete). Two uses so far (the Forsaken's "Free Will"): another
  // faction's quest completed (QuestOf), another faction below N control points (ControlPointsBelow).
  internal sealed class ObjectiveFactionState : Objective
  {
    private readonly string _factionName;
    private readonly Func<Faction, bool> _test;

    private ObjectiveFactionState(string factionName, string text, Func<Faction, bool> test)
    {
      _factionName = factionName;
      _test = test;
      SetDescription(text);
      AiApi.Every("faction state objective", 5f, Check); // 0.91.0: scheduler (was a WC3 timer)
    }

    // "<quest title>" of the faction has been completed
    internal static ObjectiveFactionState QuestOf(string factionName, string questTitle, string text) =>
      new(factionName, text, f =>
      {
        foreach (var q in f.GetAllQuests())
        {
          if (q.Title == questTitle && q.Progress == QuestProgress.Complete)
          {
            return true;
          }
        }

        return false;
      });

    // the faction (played) holds fewer than `count` control points
    internal static ObjectiveFactionState ControlPointsBelow(string factionName, int count, string text) =>
      new(factionName, text, f => f.Player == null || f.Player.GetPlayerData().ControlPoints.Count < count);

    // 0.88.0: complete when other faction holds < otherBelow CPs (or no longer exists) OR this quest's own faction
    // holds >= selfAtLeast CPs (lets strong Forsaken break free even while the Scourge is strong).
    internal static ObjectiveFactionState ControlPointsBelowOrSelfAtLeast(string factionName, int otherBelow,
      int selfAtLeast, string text)
    {
      ObjectiveFactionState obj = null;
      obj = new ObjectiveFactionState(factionName, text, f =>
      {
        if (f == null || f.Player == null || f.Player.GetPlayerData().ControlPoints.Count < otherBelow)
        {
          return true;
        }

        if (obj != null && obj.EligibleFactions.Count > 0)
        {
          var self = obj.EligibleFactions[0].Player;
          if (self != null && self.GetPlayerData().ControlPoints.Count >= selfAtLeast)
          {
            return true;
          }
        }

        return false;
      }, missingCountsTrue: true);
      return obj;
    }

    private readonly bool _missingCountsTrue;

    private ObjectiveFactionState(string factionName, string text, Func<Faction, bool> test, bool missingCountsTrue)
    {
      _factionName = factionName;
      _test = test;
      _missingCountsTrue = missingCountsTrue;
      SetDescription(text);
      AiApi.Every("faction state objective", 5f, Check);
    }

    private void Check()
    {
      if (ProgressLocked)
      {
        return;
      }

      foreach (var f in FactionManager.GetAllFactions())
      {
        if (f.Name == _factionName)
        {
          Progress = _test(f) ? QuestProgress.Complete : QuestProgress.Incomplete;
          return;
        }
      }

      if (_missingCountsTrue)
      {
        Progress = _test(null) ? QuestProgress.Complete : QuestProgress.Incomplete;
      }
    }
  }
}
