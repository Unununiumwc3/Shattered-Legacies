using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Shared;
using MacroTools.GameTime;
using MacroTools.Utils;
using MacroTools.ControlPoints;
using MacroTools.Quests;
using MacroTools.Legends;
using WarcraftLegacies.Source.Factions.Legion.Quests;

namespace WarcraftLegacies.Source.Ai;

// All inspection / measurement lives here, separate from the logic in AiSystem.cs.
//  * Master switch (0.35): Access below -- Off / HostOnly / Everyone. Off is a release build with NO AI chat command
//    (except -autopilot, which then runs in fair mode) and NO display work at
//    all. The op counters in AiSystem stay (they're near-free and always on); only the display is gated.
//  * Per-player, default OFF -> zero screen spam until someone opts in. Toggles are independent:
//      -debug1  per-bot state     (army / landmass / candidates / has-target)
//      -debug2  load profiler      (combat ops per tick + peak, orders, production peak; 0.40: scheduler line)
//      -debug3  targeting decision (what each bot is doing: atk/def/gather/hold)
//      -xy      selected unit's X/Y + landmass id (one-shot)
//      -fac     each bot's faction + buildable category counts (one-shot)
//      -help    lists every command
//  * v28 AI-development tools (all display-only / local file output -> cannot desync):
//      -dump        write a full snapshot (load, bots, waves, event log, node + edge audit) to
//                   Documents\Warcraft III\CustomMapData\WLAI_dump_<time>.txt  (paste that file to the assistant)
//      -autodump    toggle: write a dump every 5 min for you (WLAI_dump_05m00s.txt, WLAI_dump_10m00s.txt, ...)
//      -why [pid]   decision trace on screen: one bot in detail, or every bot in one line each
//      -edges       toggle: draw every graph edge as a lightning line, coloured by state (only you see it)
//  * IMPORTANT: the op counters measure the BOT LOGIC only, never this display. So an on-screen number is a
//    pessimistic reading -- the real (debug-off) game always has more headroom than what you see here.
//  * Op counts are DETERMINISTIC (identical on every machine), so displaying them can't desync. They are a
//    load *proxy* (units/candidates touched, orders issued), not wall-clock ms -- the right metric for
//    lockstep, and the one to watch: MaxOpUnits in the heaviest single tick, full-bots lategame.
public static class AiDebug
{
  // ============================================================================================================
  // 0.35: THE ONE SWITCH FOR ALL AI CHAT COMMANDS -- check it before publishing a map (see README).
  //   Off      = release: no AI command at all; -autopilot still works but FAIR (no bot bonuses).
  //   HostOnly = read-only commands for everyone; game-changing ones only for the host (lowest human slot).
  //   Everyone = every command for every player (testing).
  // Heavy display commands (-debug1..4, -edges, -ids, -autodump) only work when a single human is in the game.
  // ============================================================================================================
  public enum CommandAccess
  {
    Off,
    HostOnly,
    Everyone,
  }

  public const CommandAccess Access = CommandAccess.Everyone;

  private enum Level
  {
    Read,
    Heavy,
    Control,
  }

  private const float ShowEvery = 3.0f;
  private const float AutoDumpEvery = 300f;

  private static readonly Dictionary<int, bool> On1 = new();
  private static readonly Dictionary<int, bool> On2 = new();
  private static readonly Dictionary<int, bool> On3 = new();
  private static readonly Dictionary<int, bool> On4 = new();

  public static void Setup()
  {
    // 0.39.9: -version works in every build (also Access = Off): read-only, shows which map and bot build is running.
    Register("-version", OnVersion, Level.Read);

    if (Access == CommandAccess.Off)
    {
      return;
    }

    RegisterLoose("-trace", AiDiag.OnTraceCommand, Level.Heavy);
    Register("-debug1", () => Toggle(On1, "state"), Level.Heavy);
    Register("-debug2", () => Toggle(On2, "load"), Level.Heavy);
    Register("-debug3", () => Toggle(On3, "decisions"), Level.Heavy);
    Register("-debug4", () => Toggle(On4, "economy"), Level.Heavy);
    Register("-xy", OnXy, Level.Read);
    Register("-fac", OnFac, Level.Read);
    Register("-ids", OnIds, Level.Heavy);
    Register("-id", OnId, Level.Read);
    Register("-portals", OnPortals, Level.Read);
    RegisterLoose("-heroes", OnHeroes, Level.Read); // 0.88.1: compact overview or -heroes <pid|name|stuck>
    RegisterLoose("-tp", OnTp, Level.Heavy);      // 0.36: single-human games only (selection is not synced)
    RegisterLoose("-icontest", OnIconTest, Level.Heavy); // 0.39: "-icontest N" = one variant on your unit
    RegisterLoose("-budget", AiScheduler.OnBudgetCommand, Level.Control); // 0.40: -budget on|off (load budget)
    RegisterLoose("-chain", AiRouteChains.OnChainCommand, Level.Control);      // 0.44: -chain on|off (movement chains)
    RegisterLoose("-creeps", AiRouteLive.OnCreepsCommand, Level.Control);    // 0.44.3: -creeps on|off (creep camps)
    RegisterLoose("-questcreeps", AiQuestCreeps.OnCommand, Level.Control); // 0.71.0: -questcreeps on|off
    RegisterLoose("-home", AiHomeFirst.OnCommand, Level.Control);         // 0.71.0: -home on|off|ab|ab2 (opening)
    RegisterLoose("-gather", AiRoutes.OnGatherCommand, Level.Control);    // 0.45.0: -gather on|off (gather points)
    RegisterLoose("-pportal", AiPortals.OnCommand, Level.Control);        // 0.46: -pportal on|off (pseudo-portals)
    RegisterLoose("-guard", AiGuard.OnCommand, Level.Control);            // 0.46: -guard on|off|ab|ab2
    RegisterLoose("-cap", AiBudget.OnCommand, Level.Control);             // 0.46: -cap on|off|<base> <perCp>
    RegisterLoose("-spread", AiRouteChains.OnSpreadCommand, Level.Control);    // 0.46: -spread on|off|ab|ab2
    RegisterLoose("-regroup", AiRegroup.OnCommand, Level.Control);        // 0.46.2: -regroup on|off|ab|ab2
    RegisterLoose("-commit", AiRoutes.OnCommitCommand, Level.Control);    // 0.48.4: -commit on|off|ab|ab2
    RegisterLoose("-wake", AiWake.OnCommand, Level.Control);              // 0.48.5: -wake on|off (sleeping creeps)
    RegisterLoose("-ferry", AiFerries.OnCommand, Level.Control);          // 0.50: -ferry on|off (bot ferries)
    RegisterLoose("-recall", AiRecall.OnCommand, Level.Control);          // 0.79.0: -recall on|off (HQ teleport)
    RegisterLoose("-spells", AiSpells.OnCommand, Level.Control);          // 0.70.0: -spells on|off|ab|ab2
    Register("-gold0", () => SetGold(0), Level.Control);
    Register("-gold50", () => SetGold(50), Level.Control);
    Register("-gold100", () => SetGold(100), Level.Control);
    Register("-gold150", () => SetGold(150), Level.Control);
    Register("-gold200", () => SetGold(200), Level.Control);
    Register("-help", OnHelp, Level.Read);
    Register("-dump", () => AiDump.WriteDump(GetTriggerPlayer(), "manual"), Level.Read);
    Register("-autodump", AiDump.OnAutoDump, Level.Heavy);
    Register("-neutrals", AiNeutrals.OnCommand, Level.Read); // 0.83.0 (T3)
    RegisterLoose("-stats", AiGameStats.OnCommand, Level.Heavy); // 0.83.0 (T2)
    Register("-statsdump", AiGameStats.OnDumpCommand, Level.Read); // 0.83.0 (T2)
    RegisterLoose("-edges", OnEdges, Level.Heavy); // 0.46: the generated route graph (0.91.0: the old graph is gone)
    RegisterLoose("-why", OnWhy, Level.Read);
    RegisterLoose("-track", AiTrack.OnCommand, Level.Read); // 0.48.3: -track <pid>|off -- unit trail (dump TRAIL)
    Register("-botbreak", SimpleBot.OnBotBreak, Level.Control); // 0.35: moved here from SimpleBot (now switched)
    Register("-prod", SimpleBot.OnProd, Level.Control);
    Register("-atk", SimpleBot.OnAtk, Level.Control);

    var t = CreateTimer();
    TimerStart(t, ShowEvery, true, Show);
    var ad = CreateTimer();
    TimerStart(ad, AutoDumpEvery, true, AiDump.OnAutoDumpTick);
  }

  // Like Register, but matches any chat line CONTAINING cmd (so "-why 3" works).
  private static void RegisterLoose(string cmd, System.Action act, Level level)
  {
    var tr = CreateTrigger();
    for (var i = 0; i < 24; i++)
    {
      TriggerRegisterPlayerChatEvent(tr, Player(i), cmd, false);
    }

    TriggerAddAction(tr, () => RunCommand(cmd, act, level));
  }

  // 0.72.0: a fork's debug command (AiApi.RegisterDebugCommand) -- the same gate as the bot's control commands
  // (AiDebug.Access: none in a release build)
  internal static void RegisterControl(string cmd, System.Action act) => RegisterLoose(cmd, act, Level.Control);

  private static void Register(string cmd, System.Action act, Level level)
  {
    var tr = CreateTrigger();
    for (var i = 0; i < 24; i++)
    {
      TriggerRegisterPlayerChatEvent(tr, Player(i), cmd, true);
    }

    TriggerAddAction(tr, () => RunCommand(cmd, act, level));
  }

  // humans in the game (playing, user-controlled) and the "host" = lowest such slot (WC3 can't see the real host)
  public static int HumanCount()
  {
    var n = 0;
    for (var i = 0; i < 24; i++)
    {
      if (GetPlayerSlotState(Player(i)) == PLAYER_SLOT_STATE_PLAYING && GetPlayerController(Player(i)) == MAP_CONTROL_USER)
      {
        n++;
      }
    }

    return n;
  }

  public static bool IsHost(player p)
  {
    for (var i = 0; i < 24; i++)
    {
      if (GetPlayerSlotState(Player(i)) == PLAYER_SLOT_STATE_PLAYING && GetPlayerController(Player(i)) == MAP_CONTROL_USER)
      {
        return Player(i) == p;
      }
    }

    return false;
  }

  private static string Denied(Level level, player p)
  {
    if (level == Level.Heavy && HumanCount() > 1)
    {
      return "only in single-player games (it costs every player performance)";
    }

    if (level == Level.Control && Access == CommandAccess.HostOnly && !IsHost(p))
    {
      return "only the host may use it in this build";
    }

    if (level == Level.Heavy && Access == CommandAccess.HostOnly && !IsHost(p))
    {
      return "only the host may use it in this build";
    }

    return null;
  }

  // v34.2: a failing command reports its error to the player instead of silently doing nothing.
  // 0.35: and a command the access switch doesn't allow says so.
  private static void RunCommand(string cmd, System.Action act, Level level)
  {
    var why = Denied(level, GetTriggerPlayer());
    if (why != null)
    {
      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8, "|cffffcc00" + cmd + "|r: " + why);
      return;
    }

    try
    {
      act();
    }
    catch (System.Exception e)
    {
      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 15, "|cffff4444AI command " + cmd + " failed:|r " + e.Message);
    }
  }

  private static void Toggle(Dictionary<int, bool> set, string label)
  {
    var pid = GetPlayerId(GetTriggerPlayer());
    var on = !(set.ContainsKey(pid) && set[pid]);
    set[pid] = on;
    DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 6, "debug " + label + (on ? " ON" : " OFF"));
  }

  private static bool IsOn(Dictionary<int, bool> set, int pid)
  {
    return set.ContainsKey(pid) && set[pid];
  }

  private static void Show()
  {
    if (Bolts.Count > 0)
    {
      RecolorBolts(); // edge states change as CPs flip; recolor only (no new handles)
    }

    for (var i = 0; i < 24; i++)
    {
      var pl = Player(i);
      if (GetPlayerSlotState(pl) != PLAYER_SLOT_STATE_PLAYING || GetPlayerController(pl) != MAP_CONTROL_USER)
      {
        continue;
      }

      if (IsOn(On1, i))
      {
        DisplayTimedTextToPlayer(pl, 0, 0, ShowEvery + 0.5f, StateLine());
      }

      if (IsOn(On2, i))
      {
        DisplayTimedTextToPlayer(pl, 0, 0, ShowEvery + 0.5f, LoadLine());
      }

      if (IsOn(On3, i))
      {
        DisplayTimedTextToPlayer(pl, 0, 0, ShowEvery + 0.5f, DecisionLine());
      }

      if (IsOn(On4, i))
      {
        DisplayTimedTextToPlayer(pl, 0, 0, ShowEvery + 0.5f, EconLine());
      }
    }
  }

  private static string StateLine()
  {
    var s = "|cff00ffffAI|r bots=" + I2S(SimpleBot.BotCount);
    for (var b = 0; b < SimpleBot.BotCount; b++)
    {
      var pid = GetPlayerId(SimpleBot.BotAt(b));
      var hasT = SimpleBot.Committed.ContainsKey(pid) && SimpleBot.Committed[pid] != null ? 1 : 0;
      s = s + "  P" + I2S(pid)
          + " a" + I2S(GetI(SimpleBot.BotArmy, pid))
          + " l" + I2S(GetI(SimpleBot.BotLm, pid))
          + " c" + I2S(GetI(SimpleBot.Cand, pid))
          + " t" + I2S(hasT);
    }

    return s;
  }

  private static string LoadLine()
  {
    return "|cffffcc00LOAD|r combat units last=" + I2S(SimpleBot.LastOpUnits)
           + " max=" + I2S(SimpleBot.MaxOpUnits)
           + " orders=" + I2S(SimpleBot.LastOpOrders)
           + " def=" + I2S(SimpleBot.LastDefOps) + "/" + I2S(SimpleBot.MaxDefOps)
           + "  |  prod peak=" + I2S(SimpleBot.MaxProdOps)
           + "  |  wave cycle=" + I2S(SimpleBot.LastWaveOps) + "/" + I2S(SimpleBot.MaxWaveOps)
           + "\n" + AiScheduler.ShortLine() // 0.40
           + "\n" + AiArmy.ShortLine();     // 0.41
  }

  private static string EconLine()
  {
    var s = "|cff44ff44ECON|r";
    for (var b = 0; b < SimpleBot.BotCount; b++)
    {
      var pl = SimpleBot.BotAt(b);
      s = s + "  P" + I2S(GetPlayerId(pl))
          + " g" + I2S(GetPlayerState(pl, PLAYER_STATE_RESOURCE_GOLD))
          + " f" + I2S(GetPlayerState(pl, PLAYER_STATE_RESOURCE_FOOD_USED))
          + "/" + I2S(GetPlayerState(pl, PLAYER_STATE_RESOURCE_FOOD_CAP));
    }

    return s;
  }

  private static string DecisionLine()
  {
    var s = "|cffff88ffDECIDE|r";
    for (var b = 0; b < SimpleBot.BotCount; b++)
    {
      var pid = GetPlayerId(SimpleBot.BotAt(b));
      s = s + "  P" + I2S(pid) + ":" + GetS(SimpleBot.BotState, pid) + " " + GetS(SimpleBot.BotTargetName, pid);
    }

    return s;
  }

  internal static int GetI(Dictionary<int, int> d, int k)
  {
    return d.ContainsKey(k) ? d[k] : 0;
  }

  internal static string GetS(Dictionary<int, string> d, int k)
  {
    return d.ContainsKey(k) ? d[k] : "-";
  }

  // 0.49: "-legion" (force-summon) removed -- only the Book of Medivh ritual summons the Legion (AiRitual).
  // Float a label + ping at the Legion portal endpoints so they can be located even if the model is unclear.
  // v34.1: label + ping every AI portal that currently exists (ship and Argus portals).
  private static void OnPortals()
  {
    var n = 0;
    for (var i = 0; i < AiLegion.PortalPairCount; i++)
    {
      n += MarkUnit(AiLegion.PortalA(i)) + MarkUnit(AiLegion.PortalB(i));
    }

    DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 10, "|cffffcc00-portals|r: " + I2S(n)
      + " AI portal ends labelled + pinged for 30s (" + I2S(AiLegion.PortalPairCount) + " pairs)");
  }

  // 0.36 / 0.88.1: compact screen-fitting bot hero overview (includes non-legend fork heroes too!).
  //   -heroes             compact 2-bots-per-line table (<= 10 lines, clears local chat, no ping flood)
  //   -heroes <pid|name>  detailed view + 30 s world tags & minimap pings for that faction
  //   -heroes stuck       only heroes with still / walking-back status (+ pings)
  private static void OnHeroes()
  {
    var p = GetTriggerPlayer();
    var raw = GetEventPlayerChatString() ?? "";
    var arg = raw.Length > 7 ? raw.Substring(7).Trim().ToLower() : "";
    var stuckOnly = arg == "stuck";
    var filterPid = -1;
    var filterName = "";
    if (!stuckOnly && arg.Length > 0)
    {
      var num = S2I(arg);
      if ((num > 0 || arg == "0") && num < 24)
      {
        filterPid = num;
      }
      else
      {
        filterName = arg;
      }
    }

    var detailed = stuckOnly || filterPid >= 0 || filterName.Length > 0;
    var entries = new List<string>();
    var totalAlive = 0;
    var totalDead = 0;
    var marked = 0;

    for (var pid = 0; pid < 24; pid++)
    {
      var bp = Player(pid);
      if (!SimpleBot.IsBot(bp))
      {
        continue;
      }

      var facName = AiDump.FacOf(bp);
      if (filterPid >= 0 && pid != filterPid)
      {
        continue;
      }

      if (filterName.Length > 0 && facName.ToLower().IndexOf(filterName) < 0)
      {
        continue;
      }

      var list = "";
      var dead = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, bp, null);
      unit hu;
      while ((hu = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, hu);
        if (GetUnitTypeId(hu) == 0 || !IsUnitType(hu, UNIT_TYPE_HERO) || IsUnitType(hu, UNIT_TYPE_SUMMONED))
        {
          continue;
        }

        if (GetUnitState(hu, UNIT_STATE_LIFE) <= 0.405f)
        {
          dead++;
          totalDead++;
          continue;
        }

        if (IsUnitHidden(hu))
        {
          continue;
        }

        totalAlive++;
        var st = AiState.MissionUnits.Contains(hu) ? "mission" : AiHeroCare.Status(hu);
        if (stuckOnly && st == "")
        {
          continue;
        }

        var hname = ShortHeroName(hu, detailed);
        var lvl = I2S(GetHeroLevel(hu));
        if (detailed)
        {
          Mark(hname + " L" + lvl + " P" + I2S(pid) + (st != "" ? " [" + st + "]" : ""), GetUnitX(hu), GetUnitY(hu));
          marked++;
          list += (list.Length > 0 ? ", " : "") + hname + " L" + lvl + (st != "" ? " |cffffcc00" + st + "|r" : "");
        }
        else
        {
          var flag = st != "" ? "|cffffcc00*|r" : "";
          list += (list.Length > 0 ? " " : "") + hname + ":" + lvl + flag;
        }
      }

      DestroyGroup(g);
      if (list.Length == 0 && (stuckOnly || dead == 0))
      {
        continue;
      }

      var shortFac = detailed ? facName : (facName.Length > 10 ? facName.Substring(0, 10) : facName);
      var deadStr = dead > 0 ? " |cffff5050-" + I2S(dead) + "|r" : "";
      entries.Add("|cffaaaaaaP" + I2S(pid) + "|r " + shortFac + ": " + (list.Length > 0 ? list : "-") + deadStr);
    }

    if (GetLocalPlayer() == p)
    {
      ClearTextMessages();
    }

    if (detailed)
    {
      for (var i = 0; i < entries.Count; i++)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 25, entries[i]);
      }

      DisplayTimedTextToPlayer(p, 0, 0, 15, "|cffffcc00-heroes|r: " + I2S(marked) + " hero(es) marked for 30 s");
      return;
    }

    // Pack 2 bots per line so all 18-20 bots fit cleanly in <= 10 lines on screen
    for (var i = 0; i < entries.Count; i += 2)
    {
      var row = i + 1 < entries.Count ? entries[i] + "  |cff666666/|r  " + entries[i + 1] : entries[i];
      DisplayTimedTextToPlayer(p, 0, 0, 18, row);
    }

    DisplayTimedTextToPlayer(p, 0, 0, 15, "|cffffcc00-heroes|r: " + I2S(totalAlive) + " alive, " + I2S(totalDead)
      + " dead (* = stuck/mission). Details + pings: -heroes <pid|name> or -heroes stuck");
  }

  private static string ShortHeroName(unit hu, bool detailed)
  {
    var name = GetHeroProperName(hu);
    if (string.IsNullOrEmpty(name))
    {
      name = GetUnitName(hu) ?? "?";
    }

    if (detailed)
    {
      return name;
    }

    // First word, capped at 9 chars, so 2 bots fit cleanly on one screen line
    var sp = name.IndexOf(' ');
    if (sp > 2)
    {
      name = name.Substring(0, sp);
    }

    return name.Length > 9 ? name.Substring(0, 9) : name;
  }

  // 0.38.1: the AI portals' minimap icons did not show in the 0.38 test. Six variants in a row eastwards from your
  // selected unit (2500 apart, number labels in the world) -- report which numbers appear on the minimap.
  private static void OnIconTest()
  {
    var p = GetTriggerPlayer();
    var g = CreateGroup();
    GroupEnumUnitsSelected(g, p, null);
    var u = FirstOfGroup(g);
    DestroyGroup(g);
    if (u == null)
    {
      DisplayTimedTextToPlayer(p, 0, 0, 8, "|cffffcc00-icontest|r: select a unit first");
      return;
    }

    var paths = new[]
    {
      "UI\\Minimap\\MinimapIcon\\MinimapIconNeutralBuilding.blp", "UI\\Minimap\\MinimapIcon\\MinimapIconNeutralBuilding.blp",
      "UI\\Minimap\\MiniMap-ControlPoint.mdl", "UI\\Minimap\\Minimap-QuestObjectivePrimary.mdl",
      "UI\\Minimap\\MiniMap-Hero.mdl", "UI\\Minimap\\MinimapIcon\\MinimapIconGoldmine.blp",
    };
    // 0.39: one variant per call, ON the selected unit: "-icontest 1" ... "-icontest 6"
    var msg = GetEventPlayerChatString();
    var n = msg.Length >= 11 ? S2I(msg.Substring(10, 1)) : 0;
    if (n < 1 || n > paths.Length)
    {
      DisplayTimedTextToPlayer(p, 0, 0, 15, "|cffffcc00-icontest N|r (N = 1..6): one minimap icon on your selected unit. "
        + "1 current portal icon, 2 same with fog VISIBLE, 3 ControlPoint.mdl, 4 QuestObjectivePrimary.mdl, 5 Hero.mdl, "
        + "6 Goldmine.blp. Tell which numbers show.");
      return;
    }

    CreateMinimapIcon(GetUnitX(u), GetUnitY(u), 170, 0, 255, paths[n - 1], n == 2 ? FOG_OF_WAR_VISIBLE : FOG_OF_WAR_MASKED);
    DisplayTimedTextToPlayer(p, 0, 0, 10, "|cffffcc00-icontest|r: variant " + I2S(n) + " placed on your selected unit -- "
      + "look at the minimap.");
  }

  // 0.36: "-tp x y" -- move your selected units there (testing; Heavy = single-human games, selection isn't synced)
  private static void OnTp()
  {
    var p = GetTriggerPlayer();
    var msg = GetEventPlayerChatString();
    var rest = msg.Length > 4 && msg.Substring(0, 4) == "-tp " ? msg.Substring(4) : "";
    var sp = -1;
    for (var i = 1; i < rest.Length && sp < 0; i++) // only Substring/Length -- safest in CSharp.lua
    {
      if (rest.Substring(i, 1) == " ")
      {
        sp = i;
      }
    }

    if (sp <= 0)
    {
      DisplayTimedTextToPlayer(p, 0, 0, 8, "|cffffcc00-tp|r: usage -tp <x> <y>, e.g. -tp -13580 8448");
      return;
    }

    var x = S2R(rest.Substring(0, sp));
    var y = S2R(rest.Substring(sp + 1));
    var g = CreateGroup();
    GroupEnumUnitsSelected(g, p, null);
    var n = 0;
    unit u;
    while ((u = FirstOfGroup(g)) != null)
    {
      GroupRemoveUnit(g, u);
      if (!IsUnitType(u, UNIT_TYPE_STRUCTURE))
      {
        SetUnitPosition(u, x, y);
        n++;
      }
    }

    DestroyGroup(g);
    DisplayTimedTextToPlayer(p, 0, 0, 8, "|cffffcc00-tp|r: " + I2S(n) + " unit(s) -> " + I2S(R2I(x)) + "," + I2S(R2I(y))
      + " landmass " + I2S(Geography.Landmass(x, y)) + (IsTerrainPathable(x, y, PATHING_TYPE_WALKABILITY) ? " (NOT walkable)" : ""));
  }

  private static int MarkUnit(unit u)
  {
    if (u == null || GetUnitTypeId(u) == 0)
    {
      return 0;
    }

    Mark(GetUnitName(u), GetUnitX(u), GetUnitY(u));
    return 1;
  }

  private static void Mark(string label, float x, float y)
  {
    var tt = CreateTextTag();
    SetTextTagText(tt, label, 0.022f);
    SetTextTagPos(tt, x, y, 96f);
    SetTextTagColor(tt, 255, 120, 120, 255);
    SetTextTagVisibility(tt, true);
    SetTextTagPermanent(tt, false);
    SetTextTagLifespan(tt, 30f);
    SetTextTagFadepoint(tt, 27f);
    PingMinimap(x, y, 30f);
  }

  // Float every control point's id + name above it for 30s, so you can read ids off the map.
  private static void OnIds()
  {
    var cps = ControlPointManager.Instance.GetAllControlPoints();
    for (var i = 0; i < cps.Count; i++)
    {
      var cp = cps[i];
      var tt = CreateTextTag();
      SetTextTagText(tt, I2S(cp.UnitType) + " " + cp.Name, 0.020f);
      SetTextTagPos(tt, GetUnitX(cp.Unit), GetUnitY(cp.Unit), 64f);
      SetTextTagColor(tt, 255, 255, 0, 255);
      SetTextTagVisibility(tt, true);
      SetTextTagPermanent(tt, false);
      SetTextTagLifespan(tt, 30f);
      SetTextTagFadepoint(tt, 27f);
    }

    DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8, "|cffffcc00-ids|r: control-point ids shown for 30s.");
  }

  private static void SetGold(int amount)
  {
    AiDifficulty.GoldShareOverridePct = amount;
    DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 6, "bot CP gold share = " + I2S(amount) + "%");
  }


  // Report the identity of the selected unit: type id as decimal AND 4-char rawcode (so FourCC byte-order
  // mistakes are obvious), plus name, owner and position. Read-only -> lockstep-safe, fine to leave in.
  private static void OnId()
  {
    var p = GetTriggerPlayer();
    var g = CreateGroup();
    GroupEnumUnitsSelected(g, p, null);
    var u = FirstOfGroup(g);
    DestroyGroup(g);
    if (u == null)
    {
      DisplayTimedTextToPlayer(p, 0, 0, 10, "|cffffcc00-id|r: select a unit first (destructibles aren't reported).");
      return;
    }

    var tid = GetUnitTypeId(u);
    var owner = GetOwningPlayer(u);
    var ux = GetUnitX(u);
    var uy = GetUnitY(u);
    var gateTag = AiGraph.GateTypes.Contains(tid)
      ? "  gate=" + (AiGraph.ClosedGateTypes.Contains(tid) ? "CLOSED" : "OPEN")
        + " walkable=" + (!IsTerrainPathable(ux, uy, PATHING_TYPE_WALKABILITY) ? "1" : "0")
      : "";
    DisplayTimedTextToPlayer(p, 0, 0, 30,
      "|cffffcc00-id|r " + RawCode(tid) + " = " + I2S(tid)
      + "  '" + GetUnitName(u) + "'"
      + "  owner=P" + I2S(GetPlayerId(owner))
      + "  @ " + I2S(R2I(ux)) + "," + I2S(R2I(uy)) + gateTag);
  }

  // Decode a big-endian FourCC int back to its 4 characters (non-printable bytes shown as '?').
  internal static string RawCode(int id)
  {
    var s = "";
    for (var shift = 24; shift >= 0; shift -= 8)
    {
      var b = (id >> shift) & 0xFF;
      s = s + (b >= 32 && b <= 126 ? "" + (char)b : "?");
    }

    return s;
  }

  private static void OnXy()
  {
    var p = GetTriggerPlayer();
    var g = CreateGroup();
    GroupEnumUnitsSelected(g, p, null);
    var u = FirstOfGroup(g);
    DestroyGroup(g);
    if (u == null)
    {
      DisplayTimedTextToPlayer(p, 0, 0, 8, "|cffffcc00-xy|r: select a unit first.");
      return;
    }

    var x = GetUnitX(u);
    var y = GetUnitY(u);
    DisplayTimedTextToPlayer(p, 0, 0, 30,
      "|cffffcc00X=" + I2S(R2I(x)) + " Y=" + I2S(R2I(y)) + "|r landmass=" + I2S(Geography.Landmass(x, y))
      + " | " + AiRoutes.NodeLabel(x, y)); // 0.46.2: the route node (numbers as in route_map.png)
  }

  private static int CatCount(Faction f, UnitCategory cat)
  {
    if (f.TryGetObjectByCategory(cat, out var ids) && ids != null)
    {
      return ids.Count;
    }

    return 0;
  }

  private static string CatTok(Faction f, string label, UnitCategory cat)
  {
    var n = CatCount(f, cat);
    return n > 0 ? " " + label + I2S(n) : "";
  }

  private static void OnFac()
  {
    var p = GetTriggerPlayer();
    for (var b = 0; b < SimpleBot.BotCount; b++)
    {
      var bot = SimpleBot.BotAt(b);
      var pid = GetPlayerId(bot);
      var faction = bot.GetPlayerData().Faction;
      if (faction == null)
      {
        continue;
      }

      var line = "|cff00ffffP" + I2S(pid) + " " + faction.Name + "|r u:"
                 + CatTok(faction, "Fi", UnitCategory.Fighter)
                 + CatTok(faction, "Ma", UnitCategory.Marksman)
                 + CatTok(faction, "Si", UnitCategory.Siege)
                 + CatTok(faction, "Ta", UnitCategory.Tank)
                 + CatTok(faction, "De", UnitCategory.Destroyer)
                 + CatTok(faction, "Fl", UnitCategory.Flyer)
                 + CatTok(faction, "Su", UnitCategory.Support)
                 + CatTok(faction, "El", UnitCategory.Elite)
                 + "  b:"
                 + CatTok(faction, "Ba", UnitCategory.Barracks)
                 + CatTok(faction, "Sw", UnitCategory.SiegeWorkshop)
                 + CatTok(faction, "Mg", UnitCategory.Magic)
                 + CatTok(faction, "Fb", UnitCategory.FlyingBuilding)
                 + CatTok(faction, "Al", UnitCategory.Altar)
                 + CatTok(faction, "Sh", UnitCategory.Shipyard);
      DisplayTimedTextToPlayer(p, 0, 0, 60, line);
    }
  }

  // =========================================================================================================
  //  v28 AI-DEVELOPMENT TOOLS
  // =========================================================================================================

  // v34.2: -help is short now -- the full command list lives in docs/TESTING.md.
  private static void OnHelp()
  {
    var p = GetTriggerPlayer();
    DisplayTimedTextToPlayer(p, 0, 0, 20, "|cffffcc00Bot AI|r " + AiSetup.Build + " (commands: " + (Access == CommandAccess.HostOnly ? "host only" : "everyone")
      + ") -- full list: docs/TESTING.md."
      + " Most used: -dump  -autodump  -trace boundary|turn|all|off  -why  -track  -portals  -heroes  -edges  -xy  -id  -autopilot  -version");
  }

  // 0.52: the map title in -version; a map that hosts the bot sets its own through AiApi.SetMapTitle.
  internal static string MapTitle = "Warcraft Legacies";

  // 0.39.9: replaces the chat banner at game start.
  private static void OnVersion()
  {
    DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 15,
      "|cffffcc00" + MapTitle + "|r -- Bot AI " + AiSetup.Build);
  }

  // ---- -why -------------------------------------------------------------------------------------------
  private static void OnWhy()
  {
    var p = GetTriggerPlayer();
    var msg = GetEventPlayerChatString();
    var arg = msg.Length > 5 ? msg.Substring(5) : "";
    if (arg == "")
    {
      for (var b = 0; b < SimpleBot.BotCount; b++)
      {
        var pid = GetPlayerId(SimpleBot.BotAt(b));
        var d = SimpleBot.GetDiag(pid);
        DisplayTimedTextToPlayer(p, 0, 0, 20, "P" + I2S(pid) + " " + AiDump.FacOf(SimpleBot.BotAt(b))
          + " " + GetS(SimpleBot.BotState, pid) + " -> " + AiDump.TargetLabel(d) + " [" + d.Reason + "]"
          + " n" + I2S(d.Neutral) + " e" + I2S(d.Enemy) + " inv" + I2S(d.Invuln) + " cl" + I2S(d.Closed));
      }

      return;
    }

    var want = S2I(arg);
    for (var b = 0; b < SimpleBot.BotCount; b++)
    {
      if (GetPlayerId(SimpleBot.BotAt(b)) == want)
      {
        var lines = new List<string>();
        AiDump.BotLines(want, lines, false);
        for (var i = 0; i < lines.Count; i++)
        {
          DisplayTimedTextToPlayer(p, 0, 0, 30, lines[i]);
        }

        return;
      }
    }

    DisplayTimedTextToPlayer(p, 0, 0, 10, "-why: P" + I2S(want) + " is not a bot. Use -why alone to list bots.");
  }

  // ---- -edges (lightning overlay) ---------------------------------------------------------------------
  private static readonly List<lightning> Bolts = new();
  private static readonly List<int> BoltFixed = new(); // 0.46: the colour of each bolt
  private static readonly List<int> BoltEdge = new();  // 0.82.0 (I2): walk edge index (>= 0) or -1 for portals
  private static player _edgesViewer;
  private static location _zLoc;

  private static void OnEdges()
  {
    var p = GetTriggerPlayer();
    if (Bolts.Count > 0)
    {
      for (var i = 0; i < Bolts.Count; i++)
      {
        DestroyLightning(Bolts[i]);
      }

      Bolts.Clear();
      BoltFixed.Clear();
      BoltEdge.Clear();
      _edgesViewer = null;
      DisplayTimedTextToPlayer(p, 0, 0, 6, "edges OFF");
      return;
    }

    _edgesViewer = p;
    DrawRouteGraph();
    RecolorBolts();
    DisplayTimedTextToPlayer(p, 0, 0, 20, "ROUTE graph ON (" + I2S(Bolts.Count) + " edges, generated -- the one the "
      + "bots use). blue/white=walking red=closed by rocks purple=portal");
  }

  private static string LightningCode(int colour)
  {
    if (colour == 0)
    {
      return "AFOD"; // red: blocked by rocks
    }

    if (colour == 8)
    {
      return "MBUR"; // purple: portal
    }

    return "CLSB";   // blue/white: walkable
  }

  // 0.46: the generated route graph (AiRouteData) and the live portal edges
  private static void DrawRouteGraph()
  {
    AiRoutes.Ready();
    AiRouteLive.CheckRocks();
    for (var e = 0; e < AiRouteData.Edges; e++)
    {
      var a = AiRouteData.EdgeA[e];
      var b = AiRouteData.EdgeB[e];
      Bolt(AiRouteData.NodeX[a], AiRouteData.NodeY[a], AiRouteData.NodeX[b], AiRouteData.NodeY[b],
        AiRouteLive.WalkEdgeOpen(e) ? 7 : 0, e);
    }

    for (var k = 0; k < AiRoutes.PortalEdges; k++)
    {
      var gate = AiRouteLive.PortalGate(k);
      if (gate != null)
      {
        Bolt(GetUnitX(gate), GetUnitY(gate), AiRouteLive.PortalExitX(k), AiRouteLive.PortalExitY(k), 8, -1);
      }
    }
  }

  private static lightning CreateBolt(float x1, float y1, float x2, float y2, int colour)
  {
    if (_zLoc == null)
    {
      _zLoc = Location(0f, 0f);
    }

    // GetLocationZ is client-local terrain height -> only ever used for visuals, never logic.
    MoveLocation(_zLoc, x1, y1);
    var z1 = GetLocationZ(_zLoc) + 90f;
    MoveLocation(_zLoc, x2, y2);
    var z2 = GetLocationZ(_zLoc) + 90f;
    return AddLightningEx(LightningCode(colour), false, x1, y1, z1, x2, y2, z2);
  }

  private static void Bolt(float x1, float y1, float x2, float y2, int colour, int edgeIdx)
  {
    Bolts.Add(CreateBolt(x1, y1, x2, y2, colour));
    BoltFixed.Add(colour);
    BoltEdge.Add(edgeIdx);
  }

  private static void RecolorBolts()
  {
    AiRouteLive.CheckRocks();
    // Only the player who toggled -edges sees them (alpha computed locally; no handle work inside).
    var a = GetLocalPlayer() == _edgesViewer ? 1f : 0f;
    for (var i = 0; i < Bolts.Count; i++)
    {
      var e = BoltEdge[i];
      if (e >= 0)
      {
        var want = AiRouteLive.WalkEdgeOpen(e) ? 7 : 0;
        if (want != BoltFixed[i])
        {
          DestroyLightning(Bolts[i]);
          var na = AiRouteData.EdgeA[e];
          var nb = AiRouteData.EdgeB[e];
          Bolts[i] = CreateBolt(AiRouteData.NodeX[na], AiRouteData.NodeY[na], AiRouteData.NodeX[nb], AiRouteData.NodeY[nb], want);
          BoltFixed[i] = want;
        }
      }

      var c = BoltFixed[i];
      float r = 1f, gr = 0.2f, b = 0.2f;                 // 0 red: closed by rocks (AFOD)
      if (c == 1) { r = 1f; gr = 0f; b = 1f; }           // magenta: crosses landmass
      else if (c == 2) { r = 0.2f; gr = 1f; b = 0.2f; }  // green: held (same owner / allies)
      else if (c == 3) { r = 1f; gr = 0.15f; b = 0.15f; } // red: contested between players
      else if (c == 4) { r = 1f; gr = 1f; b = 0.1f; }    // yellow: player -> capturable neutral
      else if (c == 5) { r = 1f; gr = 0.55f; b = 0f; }   // orange: player -> uncapturable neutral
      else if (c == 6) { r = 0.3f; gr = 0.45f; b = 1f; } // blue: neutral <-> neutral (faded: background)
      else if (c == 7) { r = 0.95f; gr = 0.95f; b = 0.95f; } // 0.46 white: route graph, walking edge (CLSB)
      else if (c == 8) { r = 0.75f; gr = 0.2f; b = 1f; }  // 0.46 purple: route graph, portal edge (MBUR)
      SetLightningColor(Bolts[i], r, gr, b, c == 6 ? a * 0.35f : a);
    }
  }

}
