using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // The timeline engine (0.39.1 FallbackSystem; 0.53 quest-based). Every WL faction that has a quest-run turning point
  // (TurningPointDef.IsQuest) gets one TurningPointQuest per turning point when it registers
  // (FactionManager.FactionRegistered -- no WL faction file changes). When a trigger fires: its OnTrigger effects
  // (once), then a bot decides at once, a human gets the decision at the Hourglass of Fate. Completing the quest runs
  // the effects: the turning point's own (TurningPointDef.Run, Timelines/Factions/<X>/), the placeholder hero, the
  // announcement and a ping.
  internal static class TimelineSystem
  {
    // 0.60: called with the old faction's name when a real fallback runs (before its effects); 0.62 also when a
    // fallback's trigger fires (its HQ lost) -- a fallen faction for whoever cares (the Kezan Enterprise's Refugee
    // Slave Camps; a defeat they take from WL's ScoreStatus). Listeners must tolerate repeats.
    internal static List<System.Action<string>> FactionFell = new();

    internal const float CheckEvery = 5f;
    internal const int ArrivalIncome = 150; // 0.56 (maintainer): gold per turn for a new start without CPs ...
    internal const int ArrivalTurns = 10;   // ... for this many turns

    private static readonly List<TurningPointQuest> _quests = new();

    internal static void Setup()
    {
      for (var i = 0; i < TimelineCatalog.All.Count; i++)
      {
        var def = TimelineCatalog.All[i];
        if (def.Prepare != null)
        {
          AiApi.Safe("timelines prepare", def.Prepare);
        }
      }

      FactionManager.FactionRegistered += Attach;
      foreach (var f in FactionManager.GetAllFactions())
      {
        Attach(f); // factions registered before this setup (none in 4.8.2's order, but safe)
      }

      Hourglass.Setup();
      AiApi.Every("timelines", CheckEvery, Check);
    }

    private static void Attach(Faction faction)
    {
      var defs = TimelineCatalog.FindAll(faction.Name);
      for (var d = 0; d < defs.Count; d++)
      {
        var def = defs[d];
        if (!def.IsQuest || def.Path?.Claimed == true || HasQuest(def))
        {
          continue; // a definition belongs to one faction, once
        }

        var quest = new TurningPointQuest(def, faction.Icon);
        faction.AddQuest(quest);
        _quests.Add(quest);
        quest.Trigger.ProgressChanged += _ => AiApi.Safe("turning point trigger", () => OnTriggerChanged(quest));
        if (_allArmed && quest.HqLost != null)
        {
          quest.HqLost.Arm(); // 0.63.1: a faction registered after the arming (a late pick) -- its trigger was never armed
        }
      }
    }

    private static bool HasQuest(TurningPointDef def)
    {
      for (var i = 0; i < _quests.Count; i++)
      {
        if (_quests[i].Def == def)
        {
          return true;
        }
      }

      return false;
    }

    // called by the Hourglass once it exists (62 s, after the picks): the HQ units are found now
    private static bool _allArmed;

    internal static void ArmAll()
    {
      _allArmed = true;
      // Single whole-map scan shared across all ObjectiveHqLost instances (eliminates 15x full scans + 15 leaked rects at t=62s).
      var byType = new Dictionary<int, List<unit>>();
      var g = CreateGroup();
      var bounds = GetWorldBounds();
      GroupEnumUnitsInRect(g, bounds, null);
      RemoveRect(bounds);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var t = GetUnitTypeId(u);
        if (!byType.TryGetValue(t, out var list))
        {
          list = new List<unit>();
          byType[t] = list;
        }

        list.Add(u);
      }

      DestroyGroup(g);
      for (var i = 0; i < _quests.Count; i++)
      {
        if (_quests[i].HqLost != null)
        {
          _quests[i].HqLost.Arm(byType);
        }
      }
    }

    private static void Check()
    {
      for (var i = 0; i < _quests.Count; i++)
      {
        var q = _quests[i];
        if (q.HqLost != null && q.HqLost.Armed && q.Progress != QuestProgress.Complete)
        {
          if (q.Def.HourglassAbility != 0)
          {
            var owner = PlayerOf(q);
            if (owner != null)
            {
              Hourglass.RefreshChase(owner);
            }
          }
          q.HqLost.Poll(); // sets the objective's progress -> OnTriggerChanged
        }
      }
    }

    private static player PlayerOf(TurningPointQuest q) =>
      q.Trigger.EligibleFactions.Count > 0 ? q.Trigger.EligibleFactions[0].Player : null;

    internal static bool AbilityReady(player p, int ability)
    {
      foreach (var q in _quests)
      {
        if (q.Def.HourglassAbility == ability && PlayerOf(q) == p && q.Trigger.Progress == QuestProgress.Complete
            && q.Progress != QuestProgress.Complete && q.Progress != QuestProgress.Failed
            && (q.Def.Prerequisite == null || q.Def.Prerequisite(p)))
        {
          return true;
        }
      }
      return false;
    }

    private static void OnTriggerChanged(TurningPointQuest q)
    {
      var p = PlayerOf(q);
      if (p == null || q.Progress == QuestProgress.Complete || q.Def.Path?.Claimed == true)
      {
        return;
      }

      if (q.Trigger.Progress != QuestProgress.Complete)
      {
        if (q.HqLost != null)
        {
          DisplayTimedTextToPlayer(p, 0, 0, 15, "|cffffcc00" + q.Def.Title + " no longer available:|r your HQ is held again.");
        }

        return;
      }

      // 0.62: the faction FELL when its trigger fires (its HQ lost) -- not only when its fallback runs: placeholders and
      // factions that never take their fallback count too (the Kezan Enterprise's Refugee Slave Camps; maintainer)
      if (q.Def.Kind == TurningPointKind.Fallback)
      {
        for (var i = 0; i < FactionFell.Count; i++)
        {
          var fell = FactionFell[i];
          var name = q.Def.Faction;
          AiApi.Safe("faction fell", () => fell(name));
        }
      }

      if (!q.TriggerRan && q.Def.OnTrigger != null)
      {
        q.TriggerRan = true;
        var def = q.Def;
        Later(() => def.OnTrigger(p, def)); // outside the event that fired the trigger (e.g. a hero's death)
      }

      if (q.Def.HourglassAbility != 0)
      {
        Hourglass.Refresh(p);
      }

      if (AiApi.IsBot(p) && AiApi.HasPerks(p) && AiApi.ControlsHourglass(p))
      {
        q.Decided.Progress = QuestProgress.Complete; // bots decide at once -> the quest completes
        return;
      }

      DisplayTimedTextToPlayer(p, 0, 0, 20, "|cffffcc00" + q.Def.Title + " is possible now.|r Use the "
        + "Hourglass of Fate in the north-east corner of the map when you want to start it.");
      AiApi.LogPin("turning point ready for P" + I2S(GetPlayerId(p)) + " " + q.Def.Faction + ": " + q.Def.Title
                   + " (human decides)");
    }

    // 0.56: a new start lives from CPs it does not have yet -- 150 gold per turn for 10 turns, while the player keeps
    // the faction he got
    internal static void GrantArrivalIncome(player p)
    {
      var fac = p.GetPlayerData().Faction;
      var now = MacroTools.GameTime.GameTimeManager.Turn;
      MacroTools.GameTime.GameTimeManager.RegisterOnTurnRange(now + 1, now + ArrivalTurns, () =>
      {
        if (p.GetPlayerData().Faction == fac)
        {
          SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + ArrivalIncome);
        }
      }, diagnosticName: "TimelineSystem:195");
    }

    internal static void Later(System.Action action)
    {
      var t = CreateTimer();
      TimerStart(t, 0f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("turning point", action);
      });
    }

    // TurningPointQuest.OnComplete: the effects of the turning point. 0.53: one frame later, outside the quest / research
    // event (inside it WL is still updating the faction), after the decision research is taken back (below).
    internal static void RunEffects(TurningPointQuest quest, Faction faction)
    {
      var p = faction.Player;
      if (p == null)
      {
        return;
      }

      var def = quest.Def;
      // Reserve before another research or bot decision can queue the same arrival.
      if (def.Path != null && !def.Path.TryClaim())
      {
        return;
      }

      Later(() => ApplyEffects(def, p));
      if (def.Path == null)
      {
        return;
      }

      foreach (var other in _quests)
      {
        if (other != quest && other.Def.Path == def.Path)
        {
          other.Progress = QuestProgress.Failed;
          var owner = PlayerOf(other);
          if (owner != null)
          {
            Hourglass.Refresh(owner);
          }
        }
      }
    }

    private static void ApplyEffects(TurningPointDef def, player p)
    {
      // 0.53 fix: WL's FactionManager records every finished research in the faction's object levels, and a faction
      // change resets / re-applies them -- which failed for the decision research ("Failed to set the object level of
      // Fallback: Sunfury to 0; it is 1 instead"): a research level cannot be lowered while the research is allowed.
      // 0.54.1 fix (the Forsaken split did not happen): the ORDER matters -- first the limit 0 (hides the button; WL's
      // own work-around then sets levels with the limit raised for a moment), then the faction's record 0. A failure
      // there must not stop the turning point: the record is 0 before WL touches the player (Faction.SetObjectLevel).
      var level = GetPlayerTechCount(p, def.Decision, true);
      if (level > 0)
      {
        BlzDecPlayerTechResearched(p, def.Decision, level);
      }

      p.GetPlayerData().SetObjectLimit(def.Decision, 0);
      var fac = p.GetPlayerData().Faction;
      if (fac != null && fac.GetObjectLevel(def.Decision) > 0)
      {
        try
        {
          fac.SetObjectLevel(def.Decision, 0);
        }
        catch (System.Exception ex)
        {
          AiApi.Log("timelines: decision research level kept (" + ex.Message + ")");
        }
      }

      var tpLabel = "P" + I2S(GetPlayerId(p)) + ":" + def.Faction + "->" + def.Name;
      AiApi.SetLastTurningPoint(tpLabel);
      AiApi.Checkpoint("op=turning-point-begin " + tpLabel);
      if (def.Run != null)
      {
        if (def.Kind == TurningPointKind.Fallback)
        {
          // 0.60: a fallback counts as the old faction falling (the Kezan Enterprise's Refugee Slave Camps)
          for (var i = 0; i < FactionFell.Count; i++)
          {
            var fell = FactionFell[i];
            AiApi.Safe("faction fell", () => fell(def.Faction));
          }
        }

        def.Run(p, def);
      }

      if (def.HeroType != 0)
      {
        CreateUnit(p, def.HeroType, def.X, def.Y, 270f);
      }

      Hourglass.Refresh(p);                     // the new faction's turning points (none of the old one's)
      if (def.Run != null && !def.NoArrivalBonus)
      {
        GrantArrivalIncome(p);                  // real new starts (not the placeholders)
        if (AiApi.IsBot(p))
        {
          // 0.59: a bot never builds -- the new faction gets its production buildings like every bot at the game start
          // (Sunfury / the Kezan Enterprise on a bot slot trained nothing); a moment later, once its base is taken
          var bot = p;
          var t = CreateTimer();
          TimerStart(t, 3f, false, () =>
          {
            DestroyTimer(t);
            AiApi.Safe("arrival production", () => AiApi.GiveStarterProduction(bot));
          });
        }
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20, def.Announcement);
      }

      PingMinimap(def.X, def.Y, 5f);
      AiApi.Checkpoint("op=turning-point-end " + tpLabel);
      AiApi.LogPin("TURNING POINT P" + I2S(GetPlayerId(p)) + " " + def.Faction + " -> " + def.Title);
    }

    // 0.88.0 (Item A): true if player p has a Timeline fallback quest that has not yet been completed or claimed.
    internal static bool HasUnusedFallback(player p)
    {
      return FindUnusedFallback(p) != null;
    }

    // 0.88.0 (Item A): unlock (and for bots, trigger) player p's unused fallback early after 60 s with 0 halls and 0 CPs.
    internal static bool TriggerEarlyFallback(player p)
    {
      var q = FindUnusedFallback(p);
      if (q == null)
      {
        return false;
      }

      if (q.Trigger.Progress != QuestProgress.Complete)
      {
        if (q.HqLost != null)
        {
          q.HqLost.ForceComplete();
        }
        else
        {
          q.Trigger.Progress = QuestProgress.Complete;
        }
      }
      else if (AiApi.IsBot(p) && AiApi.HasPerks(p) && AiApi.ControlsHourglass(p) && q.Decided.Progress != QuestProgress.Complete)
      {
        q.Decided.Progress = QuestProgress.Complete;
      }

      AiApi.LogPin("early fallback triggered (0 halls/0 CPs 60s): P" + I2S(GetPlayerId(p)) + " " + q.Def.Faction
                   + " -> " + q.Def.Title);
      return true;
    }

    private static TurningPointQuest FindUnusedFallback(player p)
    {
      if (p == null)
      {
        return null;
      }

      for (var i = 0; i < _quests.Count; i++)
      {
        var q = _quests[i];
        if (q.Def.Kind != TurningPointKind.Fallback || q.Def.Source != TurningPointSource.Timeline)
        {
          continue;
        }
        if (PlayerOf(q) != p || q.Progress == QuestProgress.Complete || q.Progress == QuestProgress.Failed)
        {
          continue;
        }
        if (q.Def.Path != null && q.Def.Path.Claimed)
        {
          continue;
        }
        if (q.Def.Prerequisite != null && !q.Def.Prerequisite(p))
        {
          continue;
        }

        return q;
      }

      return null;
    }

    // 0.82.0 (TODO C2): close a pending turning-point decision for a player who declined within the timeout window.
    internal static void CloseDecision(TurningPointDef def, player p)
    {
      if (def == null || p == null)
      {
        return;
      }

      for (var i = 0; i < _quests.Count; i++)
      {
        var q = _quests[i];
        if (q.Def == def && PlayerOf(q) == p && q.Progress != QuestProgress.Complete && q.Progress != QuestProgress.Failed)
        {
          q.Progress = QuestProgress.Failed;
        }
      }

      if (def.Decision != 0)
      {
        p.GetPlayerData().SetObjectLimit(def.Decision, 0);
      }

      Hourglass.Refresh(p);
    }
  }
}
