using System.Collections.Generic;
using MacroTools.ControlPoints;

namespace WarcraftLegacies.Source.Ai
{
  public sealed class AiAutopilotChange
  {
    public player Player;
    public int Flags;
  }

  public delegate void AiAutopilotChangedHandler(AiAutopilotChange change);

  // 0.39.10: the bot's public surface for code OUTSIDE Ai/ (a fork's own content). Rule: other code
  // may use the bot only through this class; the bot never uses code outside Ai/ except WL's own (checked by
  // tools/shattered-legacies/ai/check_refs.py, LAYER). Add a method here instead of reaching into SimpleBot's internals.
  public static class AiApi
  {
    // --- players ---------------------------------------------------------------------------------------------

    // True for a computer slot the bot plays (also a taken-over leaver, also an autopilot human).
    // target(owner) = the unit to escort now, or null when there is none (0.70.1: Func<player, unit> -- see AiMissions)
    public static void RegisterEscort(player p, System.Func<player, unit> target) => AiMissions.RegisterEscort(p, target);

    // 0.71.0: the escort's next stop (call it whenever it changes); the army walks ahead of the escort towards it
    public static void SetEscortGoal(player p, float x, float y) => AiMissions.SetEscortGoal(p, x, y);

    // Composable movement goal API: fork quests, events and factions can declare strategic goals for bots without
    // modifying AiRoutes/AiCombat. Goals route cleanly through AiRouteChains, AiPortals and AiFerries.
    public const int PriorityLow = AiGoalPriority.Low;
    public const int PriorityNormal = AiGoalPriority.Normal;
    public const int PriorityHigh = AiGoalPriority.High;
    public const int PriorityCritical = AiGoalPriority.Critical;
    public const int GoalAttackPoint = AiGoalKind.AttackPoint;
    public const int GoalCaptureCp = AiGoalKind.CaptureCp;
    public const int GoalKillUnit = AiGoalKind.KillUnit;
    public const int GoalDefendPoint = AiGoalKind.DefendPoint;
    public const int GoalHoldPoint = AiGoalKind.HoldPoint;

    public static void SetPointGoal(player p, string key, int kind, float x, float y,
      int priority = AiGoalPriority.Normal, float durationSec = 0f, float radius = 600f,
      bool wholeArmy = true, bool completeOnArrive = false) =>
      AiGoals.SetPoint(p, key, kind, x, y, priority, durationSec, radius, wholeArmy, completeOnArrive);

    public static void SetUnitGoal(player p, string key, int kind, unit target,
      int priority = AiGoalPriority.Normal, float durationSec = 0f, bool wholeArmy = true) =>
      AiGoals.SetUnit(p, key, kind, target, priority, durationSec, wholeArmy);

    public static void SetCpGoal(player p, string key, int cpUnitTypeId,
      int priority = AiGoalPriority.Normal, float durationSec = 0f, bool wholeArmy = false)
    {
      var cp = SimpleBot.SafeCp(cpUnitTypeId);
      if (cp != null && cp.Unit != null)
      {
        AiGoals.SetUnit(p, key, AiGoalKind.CaptureCp, cp.Unit, priority, durationSec, wholeArmy);
      }
    }

    public static void ClearGoal(player p, string key) => AiGoals.Clear(p, key);
    public static void ClearGoals(player p) => AiGoals.ClearAll(p);
    public static bool HasGoal(player p, string key) => AiGoals.Has(p, key);

    public static bool IsBot(player p) => SimpleBot.IsBot(p);

    // 0.89.5: true only for computer bots / taken-over leavers (false for human autopilot slots).
    public static bool IsRealBot(player p) => SimpleBot.IsRealBot(p);

    // 0.89.5: granular autopilot subsystem flags for the Hourglass Autopilot Spellbook.
    public const int AutoUnits = AiState.AutoUnits;
    public const int AutoSpells = AiState.AutoSpells;
    public const int AutoHourglass = AiState.AutoHourglass;
    public const int AutoHeroes = AiState.AutoHeroes;
    public const int AutoProduction = AiState.AutoProduction;
    public const int AutoAll = AiState.AutoAll;

    public static int GetAutopilotFlags(player p) => AiAutopilot.GetFlags(p);
    public static int ToggleAutopilotFlag(player p, int bit) => AiAutopilot.ToggleFlag(p, bit);
    public static int ToggleAllAutopilot(player p) => AiAutopilot.ToggleAll(p);
    public static void OnAutopilotChanged(AiAutopilotChangedHandler listener) => AiAutopilot.AddListener(listener);

    // 0.88.3: the voted bot difficulty (0 = hardest .. 4 = easiest; the default until the vote is over), and a sentence of the
    // map that is added to the text after the vote
    public static int DifficultyLevel => AiDifficulty.Level;

    public static void SetDifficultyNote(System.Func<string> note) => AiDifficulty.Note = note;

    // 0.81.4: the Legion's host has come through (WL's summon quest; AiRitual)
    public static bool LegionSummoned() => AiRitual.Summoned();

    // 0.83.1: a gate created by script after the map-start scans (AiBotGates) -- kept open while a bot owns it
    public static void TrackGate(unit gate) => AiBotGates.Track(gate);

    // 0.89.2 (N89): recall up to maxUnits distant own units to target unit's position (5 s warning, cliff-safe landing)
    public static int RecallArmyToUnit(player p, unit target, int maxUnits, bool lockBotUnits, string announceText) =>
      AiRecall.TriggerManual(p, target, maxUnits, lockBotUnits, announceText);

    // 0.88.0: the bot's landmass id of a point (0 = Eastern Kingdoms / Northrend, 1 = Kalimdor; Geography's grid)
    public static int Landmass(float x, float y) => Geography.Landmass(x, y);

    public static void StopBot(player p)
    {
      var pid = GetPlayerId(p);
      AiState.TakenOver.Remove(pid);
      AiState.Autopilot.Remove(pid);
      if (pid >= 0 && pid < 24)
      {
        AiState.AutopilotFlags[pid] = 0;
      }

      AiState.AutopilotPerks.Remove(pid);
      if (SimpleBot.IsBot(p))
      {
        SimpleBot.RemoveBot(p);
      }

      AiAutopilot.Notify(p, 0);
    }

    // 0.88.0: false when a human player enabled -autopilot -nohourglass (skip bot Hourglass/fallback/elite/vote tech).
    public static bool ControlsHourglass(player p) => SimpleBot.ControlsHourglass(p);

    // True when the bot gives this player its bonuses (real bots, test-mode autopilot; false for fair autopilot).
    public static bool HasPerks(player p) => SimpleBot.HasPerks(p);

    // True for a slot that still plays (human or bot, incl. taken-over leavers).
    public static bool IsActive(player p) => SimpleBot.IsActive(p);

    // --- logging and safety ----------------------------------------------------------------------------------

    public static void Log(string msg) => SimpleBot.Log(msg);

    // Pinned log: one-off events, shown first in the -dump file (max 150 lines).
    public static void LogPin(string msg) => SimpleBot.LogPin(msg);

    // Runs a periodic task isolated: an error is written once to the pinned log ("TICK ERROR in <name>") and never
    // stops the caller. Also records the task for the freeze heartbeat.
    public static void Safe(string name, System.Action task) => AiDiag.Safe(name, task);

    // 0.90.2: pre-op freeze checkpoint and diagnostic counters for non-Ai code (DeadminesArena, QuilboarPlague,
    // TimelineSystem). 0.91.0: the gate counter is gone with the gate pathing toggles (WL's Gate.cs is upstream again).
    public static void Checkpoint(string tag) => AiDiag.Checkpoint(tag);

    // 0.91.0: repeating work of code outside Ai/ -- runs in the bot's scheduler (0.25-s slots; the period is rounded
    // to whole slots) through Safe, so it is in the heartbeat's task ring and the dump's load table. Use it instead of
    // a periodic WC3 timer. Stop() ends it (instead of DestroyTimer).
    public static AiRepeat Every(string name, float seconds, System.Action run) =>
      new AiRepeat(AiScheduler.Every(name, seconds, run));
    public static void RecordArenaPush() => AiDiag.RecordArenaPush();
    public static void SetPlagueActive() => AiDiag.PlagueActive = true;
    public static void SetLastTurningPoint(string text) => AiDiag.LastTurningPoint = text;

    // 0.91.0: the diagnostic files (dumps, heartbeat, checkpoint) go to CustomMapData\<folder>\ (WC3 creates it)
    public static void SetLogFolder(string folder) => AiDiag.LogFolder = folder ?? "";

    // --- world -----------------------------------------------------------------------------------------------

    // ControlPointManager.GetFromUnitType THROWS for non-CP ids; this returns null instead.
    public static ControlPoint SafeCp(int unitTypeId) => SimpleBot.SafeCp(unitTypeId);

    // Changes the owner without counting it as a capture in the bot's statistics.
    public static void GiveUnit(unit u, player to) => SimpleBot.GiveUnit(u, to);

    // Open ground for a ~512-wide building 500-2000 around (cx, cy), at least 600 from the spots in usedX/usedY.
    public static bool FindBuildSpot(float cx, float cy, List<float> usedX, List<float> usedY, out float x, out float y)
    {
      var found = AiLegion.FindBuildSpot(cx, cy, usedX, usedY);
      x = SimpleBot._spotX;
      y = SimpleBot._spotY;
      return found;
    }

    // --- data hooks (call once at setup, after AiSetup.Setup) ------------------------------------------------

    // Hero types a faction's bot trains, best first. Replaces the list for that faction name (e.g. a faction
    // renamed by a fork).
    // 0.81.0: phases of one hero (the bot never trains another phase while one lives or waits for a revive)
    public static void RegisterHeroFamily(params int[] types) => AiConfig.HeroFamilies.Add(types);

    public static void RegisterHeroes(string factionName, List<int> heroTypes)
    {
      AiConfig.Heroes[factionName] = heroTypes;
    }

    // Extra production data (same format as the generated AiData tables). Entries replace the bot's own.
    public static void AddProductionData(Dictionary<int, int[]> trains, Dictionary<int, int[]> altarHeroes,
      Dictionary<int, int[]> requires, Dictionary<int, int[]> heroSkills)
    {
      Merge(AiData.Trains, trains);
      Merge(AiData.AltarHeroes, altarHeroes);
      Merge(AiData.Requires, requires);
      Merge(AiData.HeroSkills, heroSkills);
    }

    public static void AddBuildData(Dictionary<int, int[]> menus, Dictionary<int, int[]> products,
      Dictionary<int, int[]> upgrades, Dictionary<int, int[]> required, Dictionary<int, int> halfWidth,
      HashSet<int> needsBuildable)
    {
      Merge(AiBuildData.Menus, menus);
      Merge(AiBuildData.Products, products);
      Merge(AiBuildData.Upgrades, upgrades);
      Merge(AiBuildData.Required, required);
      foreach (var entry in halfWidth)
      {
        AiBuildData.HalfWidth[entry.Key] = entry.Value;
      }
      foreach (var type in needsBuildable)
      {
        AiBuildData.NeedsBuildable.Add(type);
      }
    }

    // 0.70.0: Channel spells of a fork's units for the bot's spellcasting (AiSpells); same columns as AiSpellData
    // (tools/shattered-legacies/ai/gen_spells.py writes both). A row for an ability already in the table replaces it.
    public static void AddSpellData(int[] id, int[] kind, int[] who, int[] min, int[] radius, int[] flags,
      string[] order, int[] carrierType, int[] carrierRow, int[] reqId, int[] reqLvl)
    {
      AiSpellBook.Add(id, kind, who, min, radius, flags, order, carrierType, carrierRow, reqId, reqLvl);
    }

    // 0.72.0: a debug chat command of the fork ("-testkit ..."), gated like the bot's control commands (AiDebug.Access:
    // off in a release build). The command text is read with GetEventPlayerChatString inside the action.
    public static void RegisterDebugCommand(string cmd, System.Action act) => AiDebug.RegisterControl(cmd, act);

    // 0.89.1: lines of a debug command of the fork as a file in the bot's log folder, on `p`'s machine; returns its path
    // below CustomMapData (each call writes the file new)
    public static string WriteLogFile(player p, List<string> lines, string file)
    {
      AiDiag.Write(p, lines, file);
      return AiDiag.PathOf(file);
    }

    // 0.79.0: a bot's caster-research pace (SimpleBot's tech pool: 2 + one step per 2 min + one per CP captured)
    public static int CpCaptures(player p) =>
      SimpleBot._cpCaptures.TryGetValue(GetPlayerId(p), out var n) ? n : 0;

    // 0.79.0: train / research for free (gold and lumber topped up for the order, restored right after)
    public static bool FreeOrder(player p, unit building, int orderId) => AiTech.FreeOrder(p, building, orderId);

    public static void RegisterHeadquarters(string faction, int[] types)
    {
      AiBuildSites.Headquarters[faction] = types;
    }

    // 0.83.0 (N18/N27/N37): append one HQ building type without overwriting existing HQs for that faction
    public static void AddHeadquarters(string faction, int type)
    {
      if (!AiBuildSites.Headquarters.TryGetValue(faction, out var existing) || existing == null)
      {
        AiBuildSites.Headquarters[faction] = new[] { type };
        return;
      }
      for (var i = 0; i < existing.Length; i++)
      {
        if (existing[i] == type)
        {
          return;
        }
      }
      var next = new int[existing.Length + 1];
      for (var i = 0; i < existing.Length; i++)
      {
        next[i] = existing[i];
      }
      next[existing.Length] = type;
      AiBuildSites.Headquarters[faction] = next;
    }

    // 0.83.0 (N18/N36): force AiRecall to refresh cached HQs for this player immediately
    public static void InvalidateRecallCache(player p) => AiRecall.Invalidate(GetPlayerId(p));

    // 0.83.0 (I6/I12): clear inherited regroup / recall / goal state when a slot swaps to a successor faction
    public static void ResetOnSwap(player p)
    {
      var pid = GetPlayerId(p);
      AiRegroup.Reset(pid);
      AiRecall.Invalidate(pid);
      AiGoals.ClearAll(p);
    }

    // 0.83.0 (I6/N9): mark a unit type as self-managed (e.g. flying Acherus) so AiCombat never army-orders it
    public static void RegisterNonArmyUnitType(int unitTypeId) => AiState.NonArmyTypes.Add(unitTypeId);

    // 0.83.0 (I6/N9): mark a faction as hero-only (no AiRegroup lock, level-weighted hero creep farming)
    public static void RegisterHeroOnlyFaction(string factionName) => AiState.HeroOnlyFactions.Add(factionName);

    // 0.83.0 (N41): register a fork Argus CP (e.g. Legion Stronghold nZvt) into AiGraph.ArgusNodes
    public static void AddArgusNode(int cpUnitTypeId) => AiGraph.ArgusNodes.Add(cpUnitTypeId);

    // 0.54: the bot takes over a player and plays it from now on, with the full bot treatment -- the same as for a
    // leaving human (AiAutopilot.TakeOverLeaver). For a fork that hands a faction to a free slot mid-game. False if
    // the player has no faction (or it is defeated).
    public static bool TakeOver(player p)
    {
      AiState.Reserved.Remove(GetPlayerId(p));
      return AiAutopilot.TakeOverLeaver(p);
    }

    // 0.65: after a fallback/split, request construction for the arriving faction. No instant building grants.
    public static void GiveStarterProduction(player p)
    {
      if (SimpleBot.IsBot(p))
      {
        AiBuilder.Request(p);
      }
    }

    // 0.57.1: a computer slot of the lobby that stays without a bot until TakeOver (a fork's free slot for a faction
    // that arrives later). Call before the bot starts (map setup).
    public static void ReserveSlot(int playerId)
    {
      AiState.Reserved.Add(playerId);
      SimpleBot.Bots.Remove(Player(playerId)); // the bot may already have listed it (it sets up before the fork)
    }

    // 0.52: the map title shown by -version (default "Warcraft Legacies").
    public static void SetMapTitle(string title)
    {
      AiDebug.MapTitle = title;
    }

    // 0.52: a faction a bot never picks in a faction dialog at game start (by WL faction name). A dialog whose other
    // factions are all excluded keeps WL's default.
    public static void ExcludeFromBotPicks(string factionName)
    {
      AiChoices.Excluded.Add(factionName);
    }

    // 0.46: the bots' unit budget = base + perCp x held CPs (AiBudget). A different base per faction, e.g. to balance
    // teams; default for all factions: AiBudget.Base (40).
    public static void OpenFerry(string nameA) => AiFerries.OpenEventFerry(nameA);

    public static void SetBudgetBase(string factionName, int baseFood)
    {
      AiBudget.SetBase(factionName, baseFood);
    }

    // 0.88.0: mirror a faction's bot tables (heroes, HQs, upgrades, budget, hero-only flag) under a renamed display name.
    public static void AliasFaction(string aliasName, string baseName)
    {
      if (string.IsNullOrEmpty(aliasName) || string.IsNullOrEmpty(baseName) || aliasName == baseName)
      {
        return;
      }
      if (AiConfig.Heroes.TryGetValue(baseName, out var heroes))
      {
        AiConfig.Heroes[aliasName] = heroes;
      }
      if (AiBuildSites.Headquarters.TryGetValue(baseName, out var hqs))
      {
        AiBuildSites.Headquarters[aliasName] = hqs;
      }
      if (AiUpgrades.ByFaction.TryGetValue(baseName, out var ups))
      {
        AiUpgrades.ByFaction[aliasName] = ups;
      }
      if (AiUpgrades.Extra.TryGetValue(baseName, out var extra))
      {
        AiUpgrades.Extra[aliasName] = extra;
      }
      if (AiUpgrades.NeverGrantTo.TryGetValue(baseName, out var ng))
      {
        AiUpgrades.NeverGrantTo[aliasName] = ng;
      }
      if (AiState.HeroOnlyFactions.Contains(baseName))
      {
        AiState.HeroOnlyFactions.Add(aliasName);
      }
      AiBudget.CopyBase(aliasName, baseName);
    }

    // 0.85.7 (N84): register a walkable approach point for a waygate standing on an unwalkable ramp (e.g. Aqir Tunnel)
    public static void SetPortalApproach(unit gate, float ax, float ay) => AiPortals.SetApproach(gate, ax, ay);

    // 0.86.0 (N86a): register a fork CP id as a northern node (for Legion betrayal handover) without fork ids in AiConfig
    public static void AddNorthernNode(int cpUnitTypeId) => AiGraph.NorthernNodes.Add(cpUnitTypeId);

    // 0.85.6: register an extra -dump / -autodump section from fork code without Ai/ referencing fork types.
    // Distinctive 2-arg delegate signature avoids CSharp.lua delegate-type prefix collisions (LESSONS rule 9).
    public static void AddDumpSection(string name, System.Action<List<string>, int> writer)
    {
      AiDump.AddExtraSection(name, writer);
    }

    private static void Merge(Dictionary<int, int[]> into, Dictionary<int, int[]> from)
    {
      foreach (var kv in from)
      {
        into[kv.Key] = kv.Value;
      }
    }
  }

  // 0.91.0: a running AiApi.Every task
  public sealed class AiRepeat
  {
    private readonly AiTask _task;

    internal AiRepeat(AiTask task)
    {
      _task = task;
    }

    public void Stop()
    {
      _task.Stopped = true;
    }
  }
}
