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

// Warcraft Legacies bot AI -- see README.md here (overview, classes) and the repository root: AGENTS.md,
// CHANGELOG.md, docs/TODO.md. Version: AiSetup.Build in AiSetup.cs.
//
// This file: SimpleBot -- the bot list, clock, logs, switches and shared helpers. 0.91.0: the core loop's parts are
// classes of their own: AiCombat (targets, defence, theatres, army orders), AiProduction (training, heroes),
// AiWaveTasks (the 15-s cycle), AiState, AiGeography, AiQuestAutoComplete, AiSetup (build number). CSharp.lua turns
// all static members of a class into Lua locals of one function (limit 200): keep every class small and run
// tools/shattered-legacies/ai/check_refs.py before building.

namespace WarcraftLegacies.Source.Ai
{

  public static class SimpleBot
  {
    internal const float Tick = 0.5f;              // v8: one bot per tick -> ~13 bots serviced every ~6.5s
    private const float ProdTick = 1.0f;           // v12: production timer interval; one bot per tick
    internal const float HeartbeatEvery = 20.0f;    // v12: re-issue attack-move at most this often per bot
    internal const float EscortLead = 1000f;        // 0.71.0: vanguard distance ahead of the escort (0.70.3: 500)
    internal const int OrderMove = 851986;
    internal static int EscortLeads;               // 0.70.3: escort orders aimed ahead of the escort

    internal static int OrdersIssued;          // all attack orders since game start (army + gather)
    internal const int QueuePerBuilding = 2;
    internal const int LmSlots = 27;                // 0.36: landmass ids -1..25 -> array slots 0..26
    internal const float StickySwitch = 0.5f;       // 0.36: leave the current frontier only for one with < 0.5x its
                                                   // (squared) score, i.e. about 30 % closer
    private const int FoodFloor = 100;             // 0.36: bots' food cap never below this (humans kill farms)
    public static int BotGoldBonus = 0;      // v13/v21/v24: flat gold per bot per production service; set live with -gold*
    internal const int DefendThreshold = 5;         // Rule 0: recall if >N enemies near an owned anchor
    internal const float DefendRadius = 1500f;      // how close counts as "at my base/CP"
    internal const float DamagedFraction = 0.97f;   // v29: anchor below this share of max HP = "being hit"
    internal const float NeutralBias = 0.5f;        // v31: a neutral frontier counts as this much of its distance
                                                   // v34.2: 0.75 -> 0.5 (stronger pull to free CPs before players)

    // v8 control toggles (chat-driven -> evaluated in lockstep on every machine, so desync-safe)
    public static bool BotBreak = false;          // -botbreak : master emergency stop
    public static bool ProdOn = true;             // -prod     : production on/off
    public static bool AtkOn = true;              // -atk      : attack/gather orders on/off

    internal static List<player> Bots = new();
    public static Dictionary<int, unit> Committed = new();
    internal static Dictionary<int, float> CommitTime = new();
    public static Dictionary<int, int> Cand = new();

    internal static int _cursor;                    // v8: round-robin bot index
    // per-bot state written by logic, read-only for AiDebug
    public static Dictionary<int, int> BotArmy = new();
    public static Dictionary<int, int> BotLm = new();
    public static Dictionary<int, int> BotFac = new();
    public static Dictionary<int, string> BotState = new();
    public static Dictionary<int, string> BotTargetName = new(); // v21: current graph/attack target
    // deterministic op counters (same on every machine -> safe to display, never branch logic on them)
    public static int OpUnits;
    public static int OpOrders;
    public static int LastOpUnits;
    public static int LastOpOrders;
    public static int MaxOpUnits;
    public static int ProdOps;
    public static int MaxProdOps;
    internal static int _prodCursor;                // v12: round-robin for staggered production
    // v28: per-subsystem op counters (deterministic; display only). Combat = OpUnits above.
    public static int DefOps;          // part of OpUnits spent in the defense scan (this combat tick)
    public static int LastDefOps;
    public static int MaxDefOps;
    public static int WaveOps;         // units touched by the 15s wave tick (gate sweep, wave gates, gather, teleport)
    public static int LastWaveOps;
    public static int MaxWaveOps;    // units touched by the last whole-map gate sweep
    // v28: diagnostics written by logic, read by AiDebug. Never branch logic on these.
    public static Dictionary<int, BotDiag> Diag = new();
    public static List<string> EventLog = new();
    private const int EventLogCap = 300;
    // v28: hero types that died PERMANENTLY (from LegendaryHero.Died). Never re-train / revive these.
    public static HashSet<int> PermaDead = new();
    private static int _legendsHooked;
    internal static readonly int PermaDiesMarker = FourCC("LEgo"); // WL adds this dummy ability to PermaDies heroes
    internal static int _defWorst;      // enemies near the anchor FindDefenseTarget picked (for the log)
    internal static int _defCreeps;     // ...of which neutral (creeps)
    internal static int _lastCreepCount;
    internal static Dictionary<int, float> LastPtX = new();
    internal static Dictionary<int, float> LastPtY = new();
    internal static Dictionary<int, float> LastIssueTime = new();
    internal static Dictionary<string, bool> _gateOpen = new();       // v25: inject Blackwald<->Tempest Reach edge once
    internal static rect _itemRect;           // v24: reused hero item-grab rect (no per-call allocation)
    internal static unit _grabHero;           // v24: hero currently grabbing (read by the enum callback)
    internal static float _clock;
    private static float _diag;

    public static int BotCount => Bots.Count;

    public static float Clock => _clock;

    // v33: spend ONE building/misc credit: upgrade a town hall (else another upgradable building) for free --
    // WC3 refuses the order if the tier's requirements aren't met; otherwise grant the next misc research.
    internal static Dictionary<int, int> _bSpent = new();

    // CP captures per bot (for the tech pool). A WC3 change-owner trigger on every player; deduplicated per
    // unit+owner so a double fire counts once; transfers made by the AI itself are not counted.
    internal static Dictionary<int, int> _cpCaptures = new();
    internal static bool _suppressCaptureCount;

    // Ownership transfers done by the AI (grants, hand-overs) -- not counted as captures.
    internal static void GiveUnit(unit u, player to)
    {
      _suppressCaptureCount = true;
      SetUnitOwner(u, to, true);
      _suppressCaptureCount = false;
    }

    // First walkable point on a ring 600 units around (cx, cy) -> _spotX/_spotY. Overlap with other buildings
    // isn't checked (CreateUnit places structures regardless).
    internal static float _spotX;
    internal static float _spotY;

    // ---- v32/v33 Ragnaros pedestal mission (one shot) -------------------------------------------------------
    // 1. A bot owning one of AiConfig.RagnarosTriggerCps sends its highest-level hero to the pedestal; within
    //    1500 the hero is raised to RagnarosHeroLevel. WL completes "Lord of the Firelands" (level >= 10 in the
    //    rect) and hands the pedestal to the bot.
    // 2. With that level-12 hero standing by (<= 1500), the bot casts the pedestal's Summon Ragnaros
    //    (order "selfdestruct", WL's channel ability A0PY). WL spawns Ragnaros as a hostile boss.
    // 3. The hero kills Ragnaros "for free" (one lethal damage instance credited to the hero), so the kill and
    //    its rewards (Sulfuras) go to the bot.
    // The hero ignores army orders for the whole mission. Travel gives up after 6 min; at most 3 attempts.
    internal static unit _ragHero;

    internal static unit BestHero(player p)
    {
      unit best = null;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        WaveOps++;
        // 0.35.3: only heroes that can walk -- the Old Gods' god heroes (level 20) can't move; hero visits sent
        // them to Yogg-Saron again and again
        if (IsUnitType(u, UNIT_TYPE_HERO) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && GetUnitMoveSpeed(u) > 1f
            && (best == null || GetHeroLevel(u) > GetHeroLevel(best)))
        {
          best = u;
        }
      }

      DestroyGroup(g);
      return best;
    }

    public static BotDiag GetDiag(int pid)
    {
      if (!Diag.ContainsKey(pid))
      {
        Diag[pid] = new BotDiag();
      }

      return Diag[pid];
    }

    // v34.1: important one-off events (portals, summon, repairs, caught errors) are ALSO kept in a pinned list
    // that the ring buffer can't push out -- early-game lines were lost in long games.
    public static List<string> PinnedLog = new();

    public static void LogPin(string msg)
    {
      Log(msg);
      if (PinnedLog.Count < 150)
      {
        PinnedLog.Add(TimeTag(_clock) + " " + msg);
      }
    }

    // v28: append one line to the decision/event ring buffer (state CHANGES only -- never per-tick spam).
    public static void Log(string msg)
    {
      EventLog.Add(TimeTag(_clock) + " " + msg);
      if (EventLog.Count > EventLogCap)
      {
        EventLog.RemoveAt(0);
      }
    }

    public static string TimeTag(float t)
    {
      var s = R2I(t);
      var m = s / 60;
      var r = s - m * 60;
      return I2S(m) + ":" + (r < 10 ? "0" : "") + I2S(r);
    }

    internal static string FacName(player p)
    {
      var f = p.GetPlayerData().Faction;
      return f != null ? f.Name : "?";
    }

    public static player BotAt(int i) => Bots[i];

    public static void Setup()
    {
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING && GetPlayerController(p) == MAP_CONTROL_COMPUTER
            && !AiState.Reserved.Contains(i)) // 0.57.1: a reserved slot gets its bot by AiApi.TakeOver
        {
          Bots.Add(p);
          Committed[i] = null;
          CommitTime[i] = 0f;
          Cand[i] = 0;
        }
      }

      EnsureLegendHooks();
      AiTech.SetupCaptureCounting(); // v32

      // 0.40: one scheduler instead of five timers (refactor phase 1). Same periods as before: combat every 0.5 s
      // (even slots), production every 1 s, the wave work every 15 s -- now spread over the odd slots of the cycle
      // in the old order instead of all at once.
      AiScheduler.Add("combat", R2I(Tick / AiScheduler.SlotSeconds + 0.5f), 0, AiCombat.OnCombatTick, false);
      AiScheduler.Add("production", R2I(ProdTick / AiScheduler.SlotSeconds + 0.5f), 1, AiProduction.OnProductionTick, false);
      AiScheduler.Add("legion events", 8, 3, AiLegion.OnEventCheck, true); // every 2 s
      AiWaveTasks.RegisterWaveTasks();
      AiRoutes.Setup(); // 0.42: rock / area / waygate checks for the route planner
      AiBuilder.Setup(); // [BOT] native worker construction, recovery and forward bases
      AiIncome.Setup(); // 0.44.2: CP income for computer slots (WL pays only human slots)
      AiLoad.Setup();   // 0.46: guard positions, order-latency probe
      AiSpells.Setup(); // 0.70.0: bots cast WL's Channel spells in big fights
      AiCastLog.Setup(); // 0.73.0: every cast of a bot unit, for the dump
      AiAutocast.Setup(); // 0.71.0: autocast on for every autocast ability of bot units
      AiHeroRevive.Setup(); // 0.83.1: free revive for bot heroes the altars do not bring back
      AiScheduler.Start();

      var portals = CreateTimer();
      TimerStart(portals, 2.0f, false, AiLegion.SetupPortals);
    }

    internal static void OnBotBreak()
    {
      BotBreak = !BotBreak;
      LogPin(BotBreak ? "botbreak ON: every bot task paused (fork tasks and diagnostics run on)" : "botbreak OFF");
      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 6,
        BotBreak ? "|cffff5555bots PAUSED (-botbreak)|r" : "|cff55ff55bots RESUMED|r");
    }

    internal static void OnProd()
    {
      ProdOn = !ProdOn;
      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 6, "production " + (ProdOn ? "ON" : "OFF"));
    }

    internal static void OnAtk()
    {
      AtkOn = !AtkOn;
      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 6, "attacking " + (AtkOn ? "ON" : "OFF"));
    }

    // Rank legal units by scarcity in the current army, including queued orders.
    internal static float[] NextSavingWindow = new float[24];
    internal static float[] SaveUntil = new float[24];

    // v28: subscribe to every registered LegendaryHero's Died event (append-only list -> hook only the new ones;
    // cheap enough to call every production tick, so legends registered mid-game are covered too).
    // v32: also remember each legend's unit type at hook time, so a permanent death blacklists the ORIGINAL form
    // even when WL has already switched the legend to a new form (Cenarius -> ghost) in an earlier handler.
    internal static List<LegendaryHero> _hookedLegends = new();
    private static readonly List<int> _hookedType = new();

    internal static void EnsureLegendHooks()
    {
      var all = LegendaryHeroManager.GetAll();
      for (var i = _legendsHooked; i < all.Count; i++)
      {
        all[i].Died += OnLegendDied;
        _hookedLegends.Add(all[i]);
        _hookedType.Add(all[i].UnitType);
      }

      _legendsHooked = all.Count;
    }

    private static void OnLegendDied(LegendDiedEventArgs e)
    {
      var lh = e.LegendaryHero;
      if (!e.Permanent || lh == null)
      {
        return;
      }

      var orig = lh.UnitType;
      for (var i = 0; i < _hookedLegends.Count; i++)
      {
        if (_hookedLegends[i] == lh && _hookedType[i] != 0)
        {
          orig = _hookedType[i];
          break;
        }
      }

      if (orig != 0 && !PermaDead.Contains(orig))
      {
        PermaDead.Add(orig);
        LogPin("PERMA-DEATH " + lh.Name + " (" + I2S(orig) + ") -> excluded from train/revive");
      }

      if (lh.UnitType != 0 && lh.UnitType != orig && !PermaDead.Contains(lh.UnitType))
      {
        PermaDead.Add(lh.UnitType);
        LogPin("PERMA-DEATH " + lh.Name + " form (" + I2S(lh.UnitType) + ") -> excluded from train/revive");
      }

      AiMissions.RemoveBannedForm(lh); // the new form may already exist if WL's handler ran first
    }

    // v31: hop distance from every node to the faction's goal CP over its current edge set (all edges, open or
    // not -- topology only). Cached per (set, goal). Null when the faction has no goal, the goal isn't in this
    // edge set, or the faction (or an ally) already owns it.

    // ---- v31 stuck detection -------------------------------------------------------------------------------
    // If a bot keeps the same capture target for StuckSec and the target neither changed owner nor lost HP
    // (army can't reach it, can't hurt it, keeps losing), the bot gives up on it for BlacklistSec. Catches
    // every "parked forever" cause at once: unreachable islands, blocked bridges, invulnerable CPs, etc.
    internal const float StuckSec = 240f;
    internal const float BlacklistSec = 300f;

    // v28: a CP nobody can capture right now -- owned by Neutral Passive (WL makes those invulnerable) or
    // invulnerable for any other reason. Public so AiDebug's graph audit uses the exact same test.
    public static bool IsUncapturable(unit cp)
    {
      return GetOwningPlayer(cp) == Player(PLAYER_NEUTRAL_PASSIVE) || BlzIsUnitInvulnerable(cp);
    }

    // A frontier is "enemy" only if a live bot/human owns it (and isn't our ally). Neutral/unowned CPs are not.
    // v30: the neutral players (24..27) ALSO report PLAYER_SLOT_STATE_PLAYING, so before this check every
    // creep-held CP counted as an "enemy" frontier: locked before 10 min (the graph found nothing -> every bot
    // ran on the fallback picker) and pushed through the muster/clash yo-yo after 10 min in older builds.
    // An enemy CP must belong to a real player slot (0..23).
    internal static bool IsEnemyCp(unit cp, player p)
    {
      var owner = GetOwningPlayer(cp);
      return owner != p
             && GetPlayerId(owner) < 24
             && IsActive(owner)
             && !IsPlayerAlly(p, owner);
    }

    // 0.39.2: a slot that plays: a playing human / computer, or a slot whose human left and the AI took over
    internal static bool IsActive(player p)
    {
      return GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING || AiState.TakenOver.Contains(GetPlayerId(p));
    }

    internal static void Announce(string msg)
    {
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 12, msg);
      }
    }

    // Bright flashing minimap ping (visible to everyone) so a big event isn't missed.
    internal static void PingAt(float x, float y)
    {
      PingMinimapEx(x, y, 6f, 255, 40, 40, true);
      PingMinimapEx(x, y, 8f, 255, 0, 255, true); // second, offset-colour ping = "double ping"
    }

    // v34.2: run one wave-tick subtask; an error is logged (once per subtask) instead of aborting the tick.

    public static bool GateOpen(string gate) => _gateOpen.ContainsKey(gate) && _gateOpen[gate];

    // v26.1: ControlPointManager.GetFromUnitType THROWS for any id that isn't a registered control point, and
    // our authored graphs contain non-CP ids (Legion-nether zones, special leaves). This wrapper returns null
    // for those instead, so the walker/staging/objective code simply skips them. Never call the raw method.
    internal static HashSet<int> _validCpIds;
    public static ControlPoint SafeCp(int id)
    {
      if (_validCpIds == null || _validCpIds.Count == 0)
      {
        var all = ControlPointManager.Instance.GetAllControlPoints();
        if (all.Count == 0)
        {
          return null;
        }
        _validCpIds = new HashSet<int>();
        for (var i = 0; i < all.Count; i++)
        {
          _validCpIds.Add(all[i].UnitType);
        }
      }

      return _validCpIds.Contains(id) ? ControlPointManager.Instance.GetFromUnitType(id) : null;
    }

    internal static unit FindUnitOfType(int typeId, float x, float y, float r)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, r, null);
      unit found = null;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (found == null && GetUnitTypeId(u) == typeId)
        {
          found = u;
        }
      }

      DestroyGroup(g);
      return found;
    }

    internal static player PlayerOfFaction(string name)
    {
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var f = p.GetPlayerData().Faction;
        if (f != null && f.Name == name)
        {
          return p;
        }
      }

      return null;
    }

    // 0.35 / 0.89.5: the AI controls this slot AND it gets bot resource bonuses (gold subsidy, free techs/upgrades,
    // free hero revives, starter kit, scripted missions, waves). ALWAYS false for human autopilot slots so autopilot
    // never grants free resources, heroes, buildings, or tech (unless dev-only '-autopilot perks' is opted in).
    internal static bool HasPerks(player p)
    {
      if (!IsBot(p))
      {
        return false;
      }

      var pid = GetPlayerId(p);
      if (!AiState.Autopilot.Contains(pid))
      {
        return true;
      }

      return AiDebug.Access != AiDebug.CommandAccess.Off && AiState.AutopilotPerks.Contains(pid);
    }

    internal static bool IsRealBot(player p)
    {
      return IsBot(p) && !AiState.Autopilot.Contains(GetPlayerId(p));
    }

    // 0.85.7 (N49): -autopilot -noheroes keeps hero control completely manual; counter audits 0 orders to manual heroes.
    internal static int ManualHeroOrders;

    internal static bool ControlsFlag(player p, int bit)
    {
      if (p == null)
      {
        return true;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24)
      {
        return false;
      }

      if (!AiState.Autopilot.Contains(pid))
      {
        return true;
      }

      return (AiState.AutopilotFlags[pid] & bit) != 0;
    }

    internal static bool ControlsUnits(player p) => ControlsFlag(p, AiState.AutoUnits);
    internal static bool ControlsSpells(player p) => ControlsFlag(p, AiState.AutoSpells);
    internal static bool ControlsHourglass(player p) => ControlsFlag(p, AiState.AutoHourglass);
    internal static bool ControlsHeroes(player p) => ControlsFlag(p, AiState.AutoHeroes);
    internal static bool ControlsProduction(player p) => ControlsFlag(p, AiState.AutoProduction);

    internal static bool ControlsSpellFor(player p, unit u)
    {
      if (!ControlsSpells(p))
      {
        return false;
      }

      if (u != null && IsUnitType(u, UNIT_TYPE_HERO))
      {
        // Cast hero spells when Heroes are controlled, OR in pure spell-assist mode (Units also off).
        return ControlsHeroes(p) || !ControlsUnits(p);
      }

      return true;
    }

    internal static bool SkipHero(player p, unit u)
    {
      return u != null && IsUnitType(u, UNIT_TYPE_HERO) && !ControlsHeroes(p);
    }

    internal static void AuditOrder(unit u)
    {
      if (u != null && SkipHero(GetOwningPlayer(u), u))
      {
        ManualHeroOrders++;
      }
    }

    // 0.35: autopilot -- a human slot joins / leaves the bot list
    internal static void AddBot(player p)
    {
      var i = GetPlayerId(p);
      if (IsBot(p) || p.GetPlayerData().Faction?.ScoreStatus == ScoreStatus.Defeated)
      {
        return;
      }

      Bots.Add(p);
      Committed[i] = null;
      CommitTime[i] = 0f;
      Cand[i] = 0;
      AiBotGates.SyncPlayer(p);
    }

    internal static void RemoveBot(player p)
    {
      AiBuilder.Release(p);
      // 0.35.2: by player id, not by object -- make sure the slot really leaves the bot list
      var id = GetPlayerId(p);
      for (var i = Bots.Count - 1; i >= 0; i--)
      {
        if (GetPlayerId(Bots[i]) == id)
        {
          Bots.RemoveAt(i);
        }
      }

      AiBotGates.SyncPlayer(p);
      AiGoals.ClearAll(p);
    }

    internal static bool IsBot(player p)
    {
      for (var i = 0; i < Bots.Count; i++)
      {
        if (Bots[i] == p)
        {
          return true;
        }
      }

      return false;
    }
  }
}
