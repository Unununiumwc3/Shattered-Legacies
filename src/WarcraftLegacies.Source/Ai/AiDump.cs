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

// 0.91.0: split out of AiDebug (no change) -- the -dump / -autodump file: every section of it. Written by AiDiag.Write
// on the requesting player's machine only.
internal static class AiDump
{
  // 0.85.6: extra dump sections registered through AiApi.AddDumpSection
  private static readonly List<string> ExtraNames = new();
  private static readonly List<System.Action<List<string>, int>> ExtraWriters = new();

  internal static void AddExtraSection(string name, System.Action<List<string>, int> writer)
  {
    ExtraNames.Add(name);
    ExtraWriters.Add(writer);
  }

  // 0.39: dump section UNITS -- units per player (army / structures), total on the map, orders per minute
  private static void UnitLines(List<string> o)
  {
    var total = 0;
    var line = "";
    for (var i = 0; i < 28; i++)
    {
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, Player(i), null);
      var army = 0;
      var buildings = 0;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          buildings++;
        }
        else
        {
          army++;
        }
      }

      DestroyGroup(g);
      total += army + buildings;
      if (army + buildings > 0)
      {
        line = line + " P" + I2S(i) + "=" + I2S(army) + "/" + I2S(buildings);
      }
    }

    o.Add("## UNITS (per player: units/structures; 24 NeutralHostile, 25-27 neutral)  total " + I2S(total)
          + " | orders total " + I2S(SimpleBot.OrdersIssued));
    o.Add(line);
  }

  // ---- -dump / -autodump ------------------------------------------------------------------------------
  internal static void OnAutoDump()
  {
    var p = GetTriggerPlayer();
    AiDiag.AutoDumpFor = AiDiag.AutoDumpFor == p ? null : p;
    if (AiDiag.AutoDumpFor != null)
    {
      AiDiag.EnableFreezeTraceIfOff();
    }

    DisplayTimedTextToPlayer(p, 0, 0, 8, "autodump " + (AiDiag.AutoDumpFor != null
      ? "ON (every 5 min; -trace freeze active -- use -trace off to disable)"
      : "OFF"));
  }

  internal static void OnAutoDumpTick()
  {
    if (AiDiag.AutoDumpFor != null)
    {
      WriteDump(AiDiag.AutoDumpFor, "auto");
    }
  }

  // The file is written ONLY on the requesting player's machine (AiDiag.Write). Everything above (building the
  // lines) runs identically on every client.
  internal static void WriteDump(player who, string tag)
  {
    var lines = new List<string>();
    BuildDump(lines, tag);
    var file = "WLAI_dump_" + AiDiag.FileTime(SimpleBot.Clock) + ".txt";
    AiDiag.Write(who, lines, file);
    DisplayTimedTextToPlayer(who, 0, 0, 12, "|cff88ff88dump written|r (" + I2S(lines.Count)
      + " lines) -> Documents\\Warcraft III\\CustomMapData\\" + AiDiag.PathOf(file));
  }

  private static void BuildDump(List<string> o, string tag)
  {
    o.Add("=== WLAI DUMP build=" + AiSetup.Build + " t=" + SimpleBot.TimeTag(SimpleBot.Clock) + " tag=" + tag
          + " turn=" + I2S(GameTimeManager.Turn) + " bots=" + I2S(SimpleBot.BotCount)
          + " difficulty=" + AiDifficulty.Name + "(" + AiDifficulty.ShareText() + ")"
          + " botbreak=" + B(SimpleBot.BotBreak) + " prod=" + B(SimpleBot.ProdOn) + " atk=" + B(SimpleBot.AtkOn)
          + " orders_to_manual_heroes=" + I2S(SimpleBot.ManualHeroOrders)
          + " nohourglass=" + I2S(AiState.AutopilotNoHourglass.Count)
          + " unreachable_holds=" + I2S(AiArmy.UnreachableHolds) + " ===");

    if (Logger.LastError is { } error)
    {
      o.Add(error.Replace("\r", " ").Replace("\n", " "));
    }

    Section(o, "errors", () =>
    {
      o.Add("## ERRORS (0.91.0: first TICK ERROR of every task / callback, never pushed out)");
      AiDiag.Lines(o);
    });

    Section(o, "pinned", () =>
    {
      o.Add("## PINNED (one-off events, never pushed out)");
      for (var i = 0; i < SimpleBot.PinnedLog.Count; i++)
      {
        o.Add(SimpleBot.PinnedLog[i]);
      }
    });

    Section(o, "portals", () =>
    {
      o.Add("## PORTALS (AI waygates: name @x,y alive -> destination)");
      for (var i = 0; i < AiLegion.PortalPairCount; i++)
      {
        o.Add(PortalLine(AiLegion.PortalA(i)) + "   <->   " + PortalLine(AiLegion.PortalB(i)));
      }
    });

    Section(o, "units", () => UnitLines(o));          // 0.39: refactor step 0 (measure)
    Section(o, "teams", () => AiStandings.Lines(o)); // 0.36
    Section(o, "trained", () => AiStats.Lines(o));   // 0.38
    Section(o, "routes", () => AiRoutes.Lines(o));   // 0.42: route planner state, target and next waypoint per bot

    Section(o, "load", () =>
    {
      o.Add("## LOAD  (units touched; last/max. combat = one bot's service; def is part of combat)");
      o.Add("combat " + I2S(SimpleBot.LastOpUnits) + "/" + I2S(SimpleBot.MaxOpUnits)
            + " orders=" + I2S(SimpleBot.LastOpOrders)
            + " | def-scan " + I2S(SimpleBot.LastDefOps) + "/" + I2S(SimpleBot.MaxDefOps)
            + " | production peak " + I2S(SimpleBot.MaxProdOps)
            + " | wave-tick " + I2S(SimpleBot.LastWaveOps) + "/" + I2S(SimpleBot.MaxWaveOps));
      o.Add("uncounted-ops: select-ops=" + I2S(AiArmy.SelectOps)
            + " same-access-calls=" + I2S(AiRouteChains.SameAccessCalls)
            + " | arena-push=" + I2S(AiDiag.ArenaPushes)
            + " plague=" + (AiDiag.PlagueActive ? "1" : "0"));
      AiArmy.Lines(o);      // 0.41: orders by reason, attack group per bot
      AiWake.Lines(o);      // 0.48.5: sleeping creeps woken at the target
      AiRitual.Lines(o);    // 0.49: the Book of Medivh ritual (bot casters)
      AiFerries.Lines(o);   // 0.50: bot ferries
      AiRecall.Lines(o);    // 0.79.0: emergency HQ teleport
      AiIncome.Lines(o);    // 0.44.2: CP income paid to computer slots
      AiLoad.Lines(o);      // 0.46: order latency, unit budget, guard positions A/B
      AiScheduler.Lines(o); // 0.40: scheduler, orders by distance, one line per task (by total ops)
    });

    Section(o, "spells", () => { AiSpells.Lines(o); AiCastLog.Lines(o); }); // 0.70.0: bot spellcasting (casts, refusals, re-chains)
    Section(o, "autocast", () => AiAutocast.Lines(o)); // 0.71.0: autocast switched on
    Section(o, "quest runner", () => AiQuestRunner.Lines(o)); // 0.76.0
    Section(o, "goals", () => AiGoals.Lines(o)); // Composable movement goals via AiApi

    o.Add("## BOTS");
    for (var b = 0; b < SimpleBot.BotCount; b++)
    {
      var pid = GetPlayerId(SimpleBot.BotAt(b));
      Section(o, "bot P" + I2S(pid), () => BotLines(pid, o, true));
    }

    Section(o, "permadead", () =>
    {
      o.Add("## PERMADEAD hero types (never re-trained/revived)");
      var all = LegendaryHeroManager.GetAll();
      var pd = "";
      for (var i = 0; i < all.Count; i++)
      {
        if (SimpleBot.PermaDead.Contains(all[i].UnitType))
        {
          pd = pd + AiDebug.RawCode(all[i].UnitType) + " ";
        }
      }

      o.Add(pd == "" ? "(none)" : pd);
    });

    Section(o, "hero skills", () => HeroSkillLines(o)); // 0.83.0 (T1): all living heroes + skill levels + cast counts
    if (SimpleBot.Clock >= 1800f)
    {
      Section(o, "neutrals", () => AiNeutrals.Lines(o)); // 0.83.0 (T3): Neutral Passive buildings & heroes at min 30+
    }

    Section(o, "event log", () =>
    {
      o.Add("## EVENT LOG (oldest first, state changes only)");
      for (var i = 0; i < SimpleBot.EventLog.Count; i++)
      {
        o.Add(SimpleBot.EventLog[i]);
      }
    });

    Section(o, "track", () => AiTrack.Lines(o)); // 0.48.3: turnarounds (all bots) + unit trail (one bot)
    for (var i = 0; i < ExtraNames.Count; i++)
    {
      var idx = i;
      Section(o, ExtraNames[idx], () => ExtraWriters[idx](o, idx));
    }
    Section(o, "nodes", () => NodeLines(o));
    o.Add("=== END ===");
  }

  // 0.83.0 (T1): dump section HERO_SKILLS -- every living hero across P0..P23 (incl. fork non-legends)
  private static void HeroSkillLines(List<string> o)
  {
    o.Add("## HERO_SKILLS (living heroes: pid fac code name lv unspent [abil:L<lvl>(<casts>)...])");
    var found = 0;
    for (var pid = 0; pid < 24; pid++)
    {
      var p = Player(pid);
      var fac = p.GetPlayerData().Faction?.Name ?? "-";
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsUnitType(u, UNIT_TYPE_HERO) || IsUnitIllusion(u) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var ht = GetUnitTypeId(u);
        var hCode = AiDebug.RawCode(ht);
        var sb = "  P" + I2S(pid) + " " + fac + " " + hCode + " \"" + GetUnitName(u) + "\" lv="
                 + I2S(GetHeroLevel(u)) + " pts=" + I2S(GetHeroSkillPoints(u));
        if (AiData.HeroSkills.TryGetValue(ht, out var skills))
        {
          for (var i = 0; i < skills.Length; i++)
          {
            var ab = skills[i];
            var aCode = AiDebug.RawCode(ab);
            var lvl = GetUnitAbilityLevel(u, ab);
            var key = hCode + ":" + aCode;
            var casts = AiDiag.HeroCastCounts.TryGetValue(key, out var c) ? c : 0;
            sb += " " + aCode + ":L" + I2S(lvl) + "(" + I2S(casts) + ")";
          }
        }

        o.Add(sb);
        found++;
      }

      DestroyGroup(g);
    }

    if (found == 0)
    {
      o.Add("  (none)");
    }
  }

  private static void Section(List<string> o, string name, System.Action build)
  {
    try
    {
      build();
    }
    catch (System.Exception e)
    {
      o.Add("## ERROR in " + name + ": " + e.Message);
    }
  }

  private static string B(bool v) => v ? "1" : "0";

  private static string PortalLine(unit u)
  {
    if (u == null || GetUnitTypeId(u) == 0)
    {
      return "(gone)";
    }

    return GetUnitName(u) + " @" + I2S(R2I(GetUnitX(u))) + "," + I2S(R2I(GetUnitY(u)))
           + (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f ? "" : " DEAD")
           + " -> " + I2S(R2I(WaygateGetDestinationX(u))) + "," + I2S(R2I(WaygateGetDestinationY(u)));
  }

  // ---- per-bot block (shared by -dump and -why) -------------------------------------------------------
  internal static void BotLines(int pid, List<string> o, bool withHeroes)
  {
    var pl = Player(pid);
    var d = SimpleBot.GetDiag(pid);
    var buildInfo = AiBuilder.DumpSummary(pl);
    o.Add("P" + I2S(pid) + " " + FacOf(pl)
          + " st=" + AiDebug.GetS(SimpleBot.BotState, pid)
          + " set=" + d.EdgeSet
          + " army=" + I2S(AiDebug.GetI(SimpleBot.BotArmy, pid))
          + " bank=" + I2S(GetPlayerState(pl, PLAYER_STATE_RESOURCE_GOLD))
          + " gold=" + AiDifficulty.GoldShareTag(pl)
          + " food=" + I2S(GetPlayerState(pl, PLAYER_STATE_RESOURCE_FOOD_USED))
          + "/" + I2S(GetPlayerState(pl, PLAYER_STATE_RESOURCE_FOOD_CAP))
          + "(ceil=" + I2S(GetPlayerState(pl, PLAYER_STATE_FOOD_CAP_CEILING))
          + ",bgt=" + I2S(AiBudget.Budget[pid]) + ")"
          + " altars=" + I2S(AiAltars.AltarCount[pid])
          + " prod=" + I2S(AiProduction.Trainers[pid]) + "/" + I2S(AiProduction.Queued[pid])
          + (AiProduction.Why[pid] != null && AiProduction.Why[pid] != "" ? "(" + AiProduction.Why[pid] + ")" : "")
          + (buildInfo != "" ? " " + buildInfo : "")
          + " anchor=" + (d.AnchorIsBase ? "base" : "army") + "@" + I2S(R2I(d.AnchorX)) + "," + I2S(R2I(d.AnchorY))
          + "(" + I2S(d.AnchorUnits) + "u)"
          + " lm=" + I2S(AiDebug.GetI(SimpleBot.BotLm, pid)) + " homeLm=" + I2S(d.HomeLm));

    // army by landmass (non-structure, non-worker, alive) -> exposes units stranded on another continent
    var lms = new List<int>();
    var cnt = new List<int>();
    var sx = new List<float>();
    var sy = new List<float>();
    float tx = 0f, ty = 0f;
    var tn = 0;
    var g = CreateGroup();
    GroupEnumUnitsOfPlayer(g, pl, null);
    unit u;
    while ((u = FirstOfGroup(g)) != null)
    {
      GroupRemoveUnit(g, u);
      if (IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_PEON)
          || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        continue;
      }

      var x = GetUnitX(u);
      var y = GetUnitY(u);
      tx += x;
      ty += y;
      tn++;
      var lm = Geography.Landmass(x, y);
      var k = lms.IndexOf(lm);
      if (k < 0)
      {
        lms.Add(lm);
        cnt.Add(0);
        sx.Add(0f);
        sy.Add(0f);
        k = lms.Count - 1;
      }

      cnt[k] = cnt[k] + 1;
      sx[k] = sx[k] + x;
      sy[k] = sy[k] + y;
    }

    DestroyGroup(g);

    var t = d.Target;
    var tline = "  tgt=" + TargetLabel(d) + " why=" + d.Reason;
    if (t != null)
    {
      var maxLife = GetUnitState(t, UNIT_STATE_MAX_LIFE);
      var hp = maxLife > 0f ? R2I(100f * GetUnitState(t, UNIT_STATE_LIFE) / maxLife) : 0;
      tline = tline + " own=" + OwnerTag(GetOwningPlayer(t))
              + " inv=" + B(BlzIsUnitInvulnerable(t))
              + " hp=" + I2S(hp) + "%"
              + " lm=" + I2S(Geography.Landmass(GetUnitX(t), GetUnitY(t)));
      if (tn > 0)
      {
        var dx = GetUnitX(t) - tx / tn;
        var dy = GetUnitY(t) - ty / tn;
        tline = tline + " armyDist=" + I2S(R2I(SquareRoot(dx * dx + dy * dy)));
      }
    }

    tline = tline + " for=" + I2S(R2I(SimpleBot.Clock - d.TargetSince)) + "s";
    o.Add(tline);
    var goalLine = AiGoals.ActiveSummary(pid);
    if (goalLine.Length > 0)
    {
      o.Add("  goal=" + goalLine);
    }

    o.Add("  frontiers: neutral=" + I2S(d.Neutral) + " enemy=" + I2S(d.Enemy) + " locked<10m=" + I2S(d.Locked)
          + " uncapturable=" + I2S(d.Invuln) + " closed=" + I2S(d.Closed) + " skipnode=" + I2S(d.Skipped)
          + " stuck-skip=" + I2S(d.Stuck)
          + " kept=" + I2S(d.Sticky)
          + " non-cp-edges=" + I2S(d.NoCp));

    var ul = "  army by landmass:";
    for (var i = 0; i < lms.Count; i++)
    {
      ul = ul + " lm" + I2S(lms[i]) + "=" + I2S(cnt[i])
           + "@" + I2S(R2I(sx[i] / cnt[i])) + "," + I2S(R2I(sy[i] / cnt[i]));
    }

    o.Add(lms.Count == 0 ? "  army by landmass: (none)" : ul);

    if (!withHeroes)
    {
      return;
    }

    var hl = "  heroes:";
    var any = false;
    var all = LegendaryHeroManager.GetAll();
    for (var i = 0; i < all.Count; i++)
    {
      var hu = all[i].Unit;
      if (hu == null || GetUnitTypeId(hu) == 0 || GetOwningPlayer(hu) != pl)
      {
        continue;
      }

      any = true;
      hl = hl + " " + GetUnitName(hu) + "(" + AiDebug.RawCode(GetUnitTypeId(hu)) + ","
           + (GetUnitState(hu, UNIT_STATE_LIFE) > 0.405f ? "alive" : "DEAD")
           + (GetUnitAbilityLevel(hu, FourCC("LEgo")) > 0 ? ",perma" : "")
           + (AiState.MissionUnits.Contains(hu) ? ",mission" : "")
           + (AiHeroCare.Status(hu) != "" ? "," + AiHeroCare.Status(hu) : "") + ")";
    }

    o.Add(any ? hl : "  heroes: (none)");
  }

  internal static string TargetLabel(BotDiag d)
  {
    return d.Target != null ? GetUnitName(d.Target) + "{" + AiDebug.RawCode(GetUnitTypeId(d.Target)) + "}" : "-";
  }

  internal static string FacOf(player p)
  {
    var f = p.GetPlayerData().Faction;
    return f != null ? f.Name : "?";
  }

  private static string OwnerTag(player o)
  {
    if (o == Player(PLAYER_NEUTRAL_AGGRESSIVE))
    {
      return "NA";
    }

    if (o == Player(PLAYER_NEUTRAL_PASSIVE))
    {
      return "NP";
    }

    var id = GetPlayerId(o);
    return id < 24 ? "P" + I2S(id) + "(" + FacOf(o) + ")" : "N" + I2S(id);
  }

  // ---- graph audit ------------------------------------------------------------------------------------
  // Every control point on the map: where it is, which landmass the grid gives it, who owns it, whether it
  // can be captured, and (0.91.0) whether it is a northern node (AiGraph.NorthernNodes: N, else -).
  private static void NodeLines(List<string> o)
  {
    var cps = ControlPointManager.Instance.GetAllControlPoints();
    o.Add("## NODES (" + I2S(cps.Count) + " control points)  id raw name @x,y lm owner uncapturable north");
    for (var i = 0; i < cps.Count; i++)
    {
      var cp = cps[i];
      var cu = cp.Unit;
      if (cu == null)
      {
        o.Add(I2S(cp.UnitType) + " " + AiDebug.RawCode(cp.UnitType) + " " + cp.Name + " (no unit)");
        continue;
      }

      var x = GetUnitX(cu);
      var y = GetUnitY(cu);
      o.Add(I2S(cp.UnitType) + " " + AiDebug.RawCode(cp.UnitType) + " " + cp.Name
            + " @" + I2S(R2I(x)) + "," + I2S(R2I(y))
            + " lm=" + I2S(Geography.Landmass(x, y))
            + " own=" + OwnerTag(GetOwningPlayer(cu))
            + " unc=" + B(SimpleBot.IsUncapturable(cu))
            + " north=" + (AiGraph.NorthernNodes.Contains(cp.UnitType) ? "N" : "-"));
    }
  }
}
