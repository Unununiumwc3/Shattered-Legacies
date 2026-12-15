using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Shared;
using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Factions.Legion.Quests;
using WarcraftLegacies.Source.Objectives.TurnBased;

// 0.91.0: moved out of AiSystem.cs (split of the biggest files; no change).
namespace WarcraftLegacies.Source.Ai
{
  // ---- freebie: complete each faction's first quest at 2:00 ----
  public static class QuestAutoComplete
  {

    private static readonly HashSet<int> _timedDone = new();

    public static void Setup()
    {
      // 0.57.2: starting quests and deadline quests in ONE rule (OnEarlyQuestTick) -- the old 120 s OnFire and the
      // title list AiConfig.EarlyQuests are only a fallback now
      // 0.40: periodic checks run in the scheduler (AiScheduler); phases chosen to avoid the production slots
      AiScheduler.Add("timed quests", 120, 11, OnTimedQuests, true); // v30: every 30 s
      AiScheduler.Add("early quests", 12, 7, OnEarlyQuestTick, true); // v32: every 3 s
      FactionManager.FactionRegistered += OnLateFaction; // 0.57.1: factions that arrive mid-game
    }

    // v30/v31: AiConfig.QuestRules -- force-complete a bot faction's quest once all its conditions hold.
    private static void OnTimedQuests()
    {
      var list = AiConfig.QuestRules;
      for (var i = 0; i < list.Count; i++)
      {
        var r = list[i];
        if (_timedDone.Contains(i) || SimpleBot.Clock < r.AtSec)
        {
          continue;
        }

        var f = FindFaction(r.Faction);
        if (f == null || f.Player == null || GetPlayerController(f.Player) != MAP_CONTROL_COMPUTER)
        {
          _timedDone.Add(i); // faction absent or human-played: never applies
          continue;
        }

        if (r.UnlessPlayed != "")
        {
          var other = FindFaction(r.UnlessPlayed);
          if (other != null && other.Player != null
              && SimpleBot.IsActive(other.Player))
          {
            _timedDone.Add(i);
            SimpleBot.Log("quest rule skipped: " + r.Title + " (" + r.UnlessPlayed + " is played)");
            continue;
          }
        }

        if (r.CapitalLost != 0 && !CapitalLost(r.CapitalLost, f.Player))
        {
          continue; // condition not met yet -- re-check in 30 s
        }

        if (r.CpHeldByAlly != 0 && !CpHeldByAlly(r.CpHeldByAlly, f.Player))
        {
          continue;
        }

        if (r.CapitalHeldByAlly != 0 && !CapitalHeldByAlly(r.CapitalHeldByAlly, f.Player))
        {
          continue;
        }

        if (r.MinCps > 0 && f.Player.GetPlayerData().ControlPoints.Count < r.MinCps)
        {
          continue;
        }

        if (r.HeroAlive != 0 && !HeroAlive(r.HeroAlive, f.Player))
        {
          continue;
        }

        _timedDone.Add(i);
        var q = FindQuest(f, r.Title);
        if (q == null)
        {
          SimpleBot.Log("quest rule: '" + r.Title + "' not found for " + r.Faction);
        }
        else if (q.Progress == QuestProgress.Incomplete || q.Progress == QuestProgress.Undiscovered)
        {
          if (ForceComplete(q, r.Faction))
          {
            SimpleBot.LogPin("quest rule COMPLETED: " + r.Faction + " / " + r.Title);
          }
        }
        else
        {
          SimpleBot.Log("quest rule not needed: " + r.Faction + " / " + r.Title
                        + (q.Progress == QuestProgress.Complete ? " (already completed)" : " (already failed)"));
        }
      }
    }

    internal static QuestData FindQuest(Faction f, string title)
    {
      var quests = f.GetAllQuests();
      for (var k = 0; k < quests.Count; k++)
      {
        if (quests[k].Title == title)
        {
          return quests[k];
        }
      }

      return null;
    }

    // v32 fix: "lost" = a capital of this unit type is DEAD (or removed) or owned by an ENEMY PLAYER. A capital that
    // is still neutral (e.g. Stormwind Keep, preplaced Neutral-Passive and handed over later) is NOT lost.
    private static bool CapitalLost(int unitType, player owner)
    {
      var caps = CapitalManager.GetAll();
      for (var i = 0; i < caps.Count; i++)
      {
        if (caps[i].UnitType != unitType)
        {
          continue;
        }

        var cu = caps[i].Unit;
        if (cu == null || GetUnitTypeId(cu) == 0 || GetUnitState(cu, UNIT_STATE_LIFE) <= 0.405f)
        {
          return true; // destroyed
        }

        var o = GetOwningPlayer(cu);
        if (o != owner && GetPlayerId(o) < 24 && !IsPlayerAlly(o, owner))
        {
          return true; // captured by an enemy player
        }
      }

      return false;
    }

    private static bool CapitalHeldByAlly(int unitType, player owner)
    {
      var caps = CapitalManager.GetAll();
      for (var i = 0; i < caps.Count; i++)
      {
        var cu = caps[i].Unit;
        if (caps[i].UnitType != unitType || cu == null || GetUnitTypeId(cu) == 0
            || GetUnitState(cu, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var o = GetOwningPlayer(cu);
        if (o == owner || (GetPlayerId(o) < 24 && IsPlayerAlly(o, owner)))
        {
          return true;
        }
      }

      return false;
    }

    private static bool HeroAlive(int unitType, player owner)
    {
      var all = LegendaryHeroManager.GetAll();
      for (var i = 0; i < all.Count; i++)
      {
        var hu = all[i].Unit;
        if (hu != null && GetUnitTypeId(hu) == unitType && GetOwningPlayer(hu) == owner
            && GetUnitState(hu, UNIT_STATE_LIFE) > 0.405f)
        {
          return true;
        }
      }

      return false;
    }

    private static bool CpHeldByAlly(int cpId, player owner)
    {
      var cp = SimpleBot.SafeCp(cpId);
      if (cp == null || cp.Unit == null)
      {
        return false;
      }

      var o = GetOwningPlayer(cp.Unit);
      return o == owner || (GetPlayerId(o) < 24 && IsPlayerAlly(o, owner));
    }

    private static Faction FindFaction(string name)
    {
      var all = FactionManager.GetAllFactions();
      for (var i = 0; i < all.Count; i++)
      {
        if (all[i].Name == name)
        {
          return all[i];
        }
      }

      return null;
    }

    // 0.57.2: the turn a faction arrived (0 = the game start). A faction that arrives later (a fork's successor) gets
    // the same time as at a start: its starting quest is due at the end of its first full turn.
    private static readonly Dictionary<string, int> _arrival = new();

    private static void OnLateFaction(Faction f)
    {
      _arrival[f.Name] = GameTimeManager.Turn;
    }

    // v32: complete a quest; a WL error inside its reward code (e.g. Kul Tiras' unescaped '%') is caught and
    // logged instead of breaking the AI timer. The quest's own OnComplete may then be only partly applied.
    private static bool ForceComplete(QuestData q, string facName)
    {
      try
      {
        q.Progress = QuestProgress.Complete;
        return true;
      }
      catch (System.Exception)
      {
        SimpleBot.LogPin("quest '" + q.Title + "' (" + facName + "): WL error during completion -- caught");
        return false;
      }
    }

    // ---- 0.57.2 bot quest timing (replaces v32's early quests) -------------------------------------------------
    // A bot faction's quest is completed for it in the LAST 30 SECONDS of a turn, if the bot has not done it itself:
    //   - a quest with a deadline (WL's ObjectiveExpire, turn N): in turn N-1 -- read from the objective, no list;
    //     a faction that arrives later has its deadlines shifted (the fork's ObjectiveExpire.ExpirationOffset)
    //   - the faction's starting quest without a deadline: in the first turn, for factions of the game start only
    //   - quests of AiConfig.EarlyQuests (titles + turns): as before, for deadlines that are not an ObjectiveExpire
    // At most one completion per tick (3 s), so rescued bases do not all land in the same frame. Computer players only.
    internal const float QuestWindowSeconds = 30f;

    private static void OnEarlyQuestTick()
    {
      var turn = GameTimeManager.Turn;
      if (turn < 1 || GameTimeManager.TurnTimeRemaining > QuestWindowSeconds)
      {
        return;
      }

      var factions = FactionManager.GetAllFactions();
      for (var i = 0; i < factions.Count; i++)
      {
        var f = factions[i];
        if (f.Player == null || GetPlayerController(f.Player) != MAP_CONTROL_COMPUTER)
        {
          continue;
        }

        var arrival = _arrival.ContainsKey(f.Name) ? _arrival[f.Name] : 0;
        foreach (var q in f.GetAllQuests())
        {
          if (q.Progress != QuestProgress.Incomplete && q.Progress != QuestProgress.Undiscovered)
          {
            continue; // done (perhaps by the bot itself) or failed
          }

          // 0.57.3: a deadline that already passed when the faction arrived (a WL successor such as the Scarlet
          // Crusade, whose deadlines are not shifted) is not the bot's business; starting quests without a deadline
          // only for factions of the game start (a later faction's starting quest is a real goal -- e.g. "A Once Great
          // People" of the Scarlet Crusade, the Forsaken's "The Banshee's Rise")
          // These opening campaigns depend on live objectives, including the Legion capturing Argus and upgrading its hall.
          // 0.84.0 (N59): Darkspear Tribe's Echo Isles start quest has no ObjectiveExpire (N42) -- exempt it here.
          if (q == f.StartingQuest && (f.Name == "Orcish Horde" || f.Name == "Tauren Tribes" || f.Name == "Legion"
              || f.Name == "Darkspear Tribe" || f.Name == "Zandalari Empire" || f.Name == "Troll Empire"))
          {
            continue;
          }
          var deadline = DeadlineOf(q);
          var due = deadline > 0
            ? deadline > arrival && turn >= deadline - 1
            : arrival == 0 && q == f.StartingQuest && turn >= 1;
          if (!due)
          {
            continue;
          }

          if (ForceComplete(q, f.Name))
          {
            SimpleBot.LogPin("bot quest COMPLETED (turn " + I2S(turn) + "): " + f.Name + " / " + q.Title);
          }

          return;
        }
      }
    }

    // the turn a quest fails on: its ObjectiveExpire, else AiConfig.EarlyQuests by title; 0 = no deadline
    private static int DeadlineOf(QuestData q)
    {
      for (var o = 0; o < q.Objectives.Count; o++)
      {
        if (q.Objectives[o] is ObjectiveExpire expire)
        {
          return expire.ExpirationTurn;
        }
      }

      for (var e = 0; e < AiConfig.EarlyQuests.Count; e++)
      {
        if (AiConfig.EarlyQuests[e].Title == q.Title)
        {
          return AiConfig.EarlyQuests[e].ExpireTurn;
        }
      }

      return 0;
    }
  }
}
