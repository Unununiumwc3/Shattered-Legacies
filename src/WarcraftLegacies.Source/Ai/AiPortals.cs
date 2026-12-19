using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.Ai
{
  // 0.46: PSEUDO-PORTALS (design: DESIGN.md bot 7). Bots no longer click waygates. A chain that crosses a portal edge
  // ends in front of the waygate and the unit gets a TICKET (waygate, exit, final destination). One enter-region
  // trigger per waygate area fires when a unit actually walks in -- so a unit is never teleported from somewhere else.
  // It teleports only a living unit whose ticket names THIS waygate (passers-by, human units, stale tickets: ignored),
  // then gives it the rest of the way from the exit at once. A unit already inside the area when it gets the ticket
  // gets no enter event: it is teleported on issue (AiRoutes.Chain). Real waygates stay for human players.
  // Why: the real teleport dropped the queued chain (1089 units idle at exits, 0.45.0), and no bot crossed the Old Gods
  // rift in 510 min (0.45.0) -- every WL / AI waygate went through units clicking it.
  // "-pportal off" = 0.45 (chains click the waygate).
  internal static class AiPortals
  {
    internal static bool On = true;
    private const float Area = 220f;        // half side of the square entry area around a waygate (trigger)
    private const float AreaIssue = 500f;   // on issue: a unit this close is teleported at once (stragglers, crowds)
    internal const float Approach = 150f;   // the chain's last point, in front of the waygate (0.46 part 2: 400 --
                                            // units vanished too far from the asset, maintainer's smoke test)
    private const int OrderAttack = 851983;
    private const string FxIn = "Abilities\\Spells\\Human\\MassTeleport\\MassTeleportCaster.mdl";
    private const string FxOut = "Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTarget.mdl";

    private static Dictionary<region, unit> _gateOf = new();
    private static Dictionary<unit, region> _watched = new();
    private static Dictionary<unit, rect> _watchBounds = new();
    private static Dictionary<unit, trigger> _watchTriggers = new();
    private static Dictionary<unit, unit> _ticket = new();     // unit -> waygate it should take
    private static Dictionary<unit, float> _exitX = new();
    private static Dictionary<unit, float> _exitY = new();
    private static Dictionary<unit, float> _destX = new();
    private static Dictionary<unit, float> _destY = new();
    private static Dictionary<unit, float> _fxAt = new();      // waygate -> last effect time (one per second)
    // 0.85.7 (N84): optional walkable approach point for gates standing on unwalkable ramps (e.g. Aqir Tunnel West)
    private static Dictionary<unit, float> _approachX = new();
    private static Dictionary<unit, float> _approachY = new();
    private static int _depth;
    internal static int Teleports;
    internal static int OnIssue;
    internal static int Ignored;
    internal static int Cleaned;

    // ---- entry areas -------------------------------------------------------------------------------------------

    // 0.85.7 (N84): register a walkable approach spot without moving a visible gate unit off its ramp
    internal static void SetApproach(unit gate, float ax, float ay)
    {
      if (gate == null)
      {
        return;
      }

      _approachX[gate] = ax;
      _approachY[gate] = ay;
    }

    internal static void ApproachOf(unit gate, out float gx, out float gy)
    {
      if (gate != null && _approachX.ContainsKey(gate))
      {
        gx = _approachX[gate];
        gy = _approachY[gate];
        return;
      }

      gx = GetUnitX(gate);
      gy = GetUnitY(gate);
    }

    // called for the waygate of every portal edge (AiRoutes.AddPortalEdge); once per waygate
    internal static void Watch(unit gate)
    {
      if (gate == null || GetUnitTypeId(gate) == 0) return;
      ApproachOf(gate, out var gx, out var gy);
      if (_watched.ContainsKey(gate))
      {
        var old = _watchBounds[gate];
        if (GetRectCenterX(old) == gx && GetRectCenterY(old) == gy) return;
        var existing = _watched[gate];
        RegionClearRect(existing, old);
        SetRect(old, gx - Area, gy - Area, gx + Area, gy + Area);
        RegionAddRect(existing, old);
        return;
      }
      var box = Rect(gx - Area, gy - Area, gx + Area, gy + Area);
      var reg = CreateRegion();
      RegionAddRect(reg, box);
      var enter = CreateTrigger();
      TriggerAddAction(enter, OnEnter);
      TriggerRegisterEnterRegion(enter, reg, null);
      _watched[gate] = reg;
      _watchBounds[gate] = box;
      _watchTriggers[gate] = enter;
      _gateOf[reg] = gate;
    }

    // on issue (AiRoutes.Chain): close enough to teleport now -- the enter event will not come
    internal static bool Inside(unit u, unit gate)
    {
      ApproachOf(gate, out var gx, out var gy);
      var dx = GetUnitX(u) - gx;
      var dy = GetUnitY(u) - gy;
      return dx <= AreaIssue && dx >= -AreaIssue && dy <= AreaIssue && dy >= -AreaIssue;
    }

    // ---- tickets -----------------------------------------------------------------------------------------------

    internal static void SetTicket(unit u, unit gate, float ex, float ey, float dx, float dy)
    {
      Watch(gate); // moved gates must have their entry region updated before issuing a ticket
      _ticket[u] = gate;
      _exitX[u] = ex;
      _exitY[u] = ey;
      _destX[u] = dx;
      _destY[u] = dy;
    }

    private static void Drop(unit u)
    {
      _ticket.Remove(u);
      _exitX.Remove(u);
      _exitY.Remove(u);
      _destX.Remove(u);
      _destY.Remove(u);
    }

    // every 30 s (AiRoutes.CheckPortals): forget tickets of dead / removed units. Collect first, then remove -- the
    // result does not depend on the dictionary's iteration order (desync-safe).
    internal static void Clean()
    {
      var goneGates = new List<unit>();
      var liveGates = new List<unit>();
      foreach (var entry in _watched)
      {
        if (GetUnitTypeId(entry.Key) == 0 || GetUnitState(entry.Key, UNIT_STATE_LIFE) <= 0.405f)
          goneGates.Add(entry.Key);
        else liveGates.Add(entry.Key);
      }
      foreach (var liveGate in liveGates) Watch(liveGate);
      foreach (var gate in goneGates)
      {
        var reg = _watched[gate];
        DestroyTrigger(_watchTriggers[gate]);
        RemoveRegion(reg);
        RemoveRect(_watchBounds[gate]);
        _gateOf.Remove(reg);
        _watched.Remove(gate);
        _watchBounds.Remove(gate);
        _watchTriggers.Remove(gate);
        _fxAt.Remove(gate);
        _approachX.Remove(gate);
        _approachY.Remove(gate);
      }
      var dead = new List<unit>();
      foreach (var kv in _ticket)
      {
        if (GetUnitTypeId(kv.Key) == 0 || GetUnitState(kv.Key, UNIT_STATE_LIFE) <= 0.405f
            || GetUnitTypeId(kv.Value) == 0 || GetUnitState(kv.Value, UNIT_STATE_LIFE) <= 0.405f)
        {
          dead.Add(kv.Key);
        }
      }

      for (var i = 0; i < dead.Count; i++)
      {
        Drop(dead[i]);
        Cleaned++;
      }
    }

    // 0.85.7 (N49): drop portal tickets belonging to p's heroes when switching to -autopilot -noheroes
    internal static void ReleasePlayerHeroes(player p)
    {
      var drop = new List<unit>();
      foreach (var kv in _ticket)
      {
        if (GetOwningPlayer(kv.Key) == p && IsUnitType(kv.Key, UNIT_TYPE_HERO))
        {
          drop.Add(kv.Key);
        }
      }

      for (var i = 0; i < drop.Count; i++)
      {
        Drop(drop[i]);
      }
    }

    // ---- teleport ----------------------------------------------------------------------------------------------

    private static void OnEnter()
    {
      try
      {
        var u = GetTriggerUnit();
        if (!_ticket.ContainsKey(u))
        {
          return; // not a bot unit on its way through a portal (the common case)
        }

        if (SimpleBot.SkipHero(GetOwningPlayer(u), u))
        {
          Drop(u);
          return;
        }

        var reg = GetTriggeringRegion();
        if (!_gateOf.ContainsKey(reg) || _gateOf[reg] != _ticket[u])
        {
          Ignored++; // walked into ANOTHER waygate's area: not its portal
          return;
        }

        Teleport(u, _ticket[u], _exitX[u], _exitY[u], _destX[u], _destY[u]);
      }
      catch (System.Exception e)
      {
        SimpleBot.LogPin("TICK ERROR in pseudo-portal: " + e.Message);
      }
    }

    // from AiRoutes.Chain: the unit stands in the area already. False = not now (nested teleports): walk in instead.
    internal static bool TeleportNow(unit u, unit gate, float ex, float ey, float dx, float dy)
    {
      if (_depth > 1)
      {
        return false;
      }

      OnIssue++;
      Teleport(u, gate, ex, ey, dx, dy);
      return true;
    }

    private static void Teleport(unit u, unit gate, float ex, float ey, float dx, float dy)
    {
      Drop(u);
      if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || gate == null
          || GetUnitState(gate, UNIT_STATE_LIFE) <= 0.405f || SimpleBot.SkipHero(GetOwningPlayer(u), u))
      {
        Ignored++;
        return;
      }

      if (AiFerries.On && AiFerries.IsPier(gate))
      {
        AiFerries.Board(u, gate, dx, dy); // 0.50: a ferry pier -- board, sail, land (no teleport)
        return;
      }

      var now = SimpleBot.Clock;
      var last = _fxAt.ContainsKey(gate) ? _fxAt[gate] : -10f;
      if (now - last >= 1f)
      {
        _fxAt[gate] = now;
        DestroyEffect(AddSpecialEffect(FxIn, GetUnitX(u), GetUnitY(u)));
        DestroyEffect(AddSpecialEffect(FxOut, ex, ey));
      }

      SetUnitPosition(u, ex, ey); // the engine picks the nearest free spot
      Teleports++;
      _depth++;
      AiTrack.Ordered(u, dx, dy, AiTrack.KPortal); // 0.48.3: measurement (rest of the chain after the teleport)
      if (!AiRouteChains.Chain(GetOwningPlayer(u), u, dx, dy) && !AiRouteChains.LastChainUnreachable)
      {
        AiScheduler.CountOrder(u, dx, dy);
        AiDiag.PointId(u, OrderAttack, dx, dy);
      }

      _depth--;
    }

    // ---- the Dark Portal ---------------------------------------------------------------------------------------
    // WL's Fel Horde quest "The Dark Portal" (turn 10, or research R02C at Hellfire Citadel, never before turn 8) shows
    // and activates three preplaced waygate pairs (n036, Neutral Hostile). Active neutral waygates are portal edges
    // anyway (AiRoutes.CheckPortals) -- but the 0.45.0 dump at 540 min had none. If WL made them VISIBLE (= opened)
    // and still no live edge exists, one pair is added here, in both directions. Positions: WL's preplaced units
    // (Blasted Lands side / Outland side) and their destinations (WL's Regions.Dark_Portal_Exit_2 / _Entrance_2).
    private const float DpEkX = 16736f;
    private const float DpEkY = -19680f;
    private const float DpOutX = 4704f;
    private const float DpOutY = -25376f;
    private const float DpToOutX = 4352f;
    private const float DpToOutY = -25504f;
    private const float DpToEkX = 16752f;
    private const float DpToEkY = -19680f;
    private static unit _dpEk;
    private static unit _dpOut;
    private static bool _dpSearched;
    internal static string DarkPortalState = "not checked";

    // ---- 0.48: bot-only portals at WL's spots (no visible waygates; maintainer's spec) ---------------------------
    // A HIDDEN, inactive marker (n036 without its blocking aura) is the "gate" of each one: the pseudo-portal trigger
    // works on its area like on any waygate; no human can use it, nothing shows. Open conditions follow WL's gates.
    //  - 0.49: Tomb of Sargeras <-> Argus, BOTH WAYS (maintainer): open once the Legion is summoned OR the Tomb of
    //    Sargeras CP (n00J) is held by any player (AiGates.TombPortalOpen, gate "tombportal"). 0.81.4 (C8, maintainer):
    //    also when a player takes the Eye of Sargeras -- and no longer bot-only: a VISIBLE waygate pair (the Dragonmaw
    //    portal's model, n07E) for everyone, at the Eye's spot in the Tomb and on Argus's north-east plaza (WL's
    //    Outland portal h03V and the Legion teleporters stand on the other eastern plateaus). Live waygates: the
    //    route graph's portal check (AiRouteLive.CheckPortals) finds them like any other.
    //  - (0.37-0.81.2: the Old Gods rift, Maw of Gor'ma <-> Twilight Highlands -- removed in 0.81.3)
    private const float TombX = -70f;      // the Eye of Sargeras' spot (Artifacts: -78, 10910), open ground +-96
    private const float TombY = 10918f;
    private const float TombLandX = -70f;  // arrivals from Argus: 310 south of the portal (walkable +-128)
    private const float TombLandY = 10608f;
    private const float ArgusX = 22016f;   // Argus' north-east plaza (walkable +-128)
    private const float ArgusY = -26880f;
    private const float ArgusLandX = 22016f; // arrivals from the Tomb: 128 south (walkable +-128)
    private const float ArgusLandY = -27008f;
    private static unit _tombPortal;
    private static unit _argusPortal;
    internal static string BotPortals = "-";

    internal static unit Marker(unit m, float x, float y)
    {
      if (m != null && GetUnitTypeId(m) != 0 && GetUnitState(m, UNIT_STATE_LIFE) > 0.405f)
      {
        return m;
      }

      m = CreateUnit(Player(27), AiWorld.PortalUnitId, x, y, 0f);
      UnitRemoveAbility(m, 1093677389); // A01M "Anti Portal Blocking" (1000-range immolation)
      UnitRemoveAbility(m, 1093677619); // A023
      WaygateActivate(m, false);          // not a live waygate: CheckPortals skips it
      SetUnitInvulnerable(m, true);
      ShowUnit(m, false);
      return m;
    }

    private static void AddBotPortals()
    {
      BotPortals = "";
      if (AiGates.TombPortalOpen())
      {
        if (_tombPortal == null)
        {
          _tombPortal = SargerasPortal(TombX, TombY, ArgusLandX, ArgusLandY, "Portal to Argus");
          _argusPortal = SargerasPortal(ArgusX, ArgusY, TombLandX, TombLandY, "Portal to the Tomb of Sargeras");
          for (var i = 0; i < 24; i++)
          {
            DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
              "|cff66ff66The Tomb of Sargeras opens a way to Argus.|r A portal now joins the Eye of Sargeras' chamber "
              + "and the Legion's home world -- both ways, for anyone.");
          }

          PingMinimap(TombX, TombY, 5f);
          PingMinimap(ArgusX, ArgusY, 5f);
        }

        BotPortals = " tomb<->Argus (visible)";
      }

      if (BotPortals == "")
      {
        BotPortals = " none open";
      }
    }

    private static unit SargerasPortal(float x, float y, float toX, float toY, string name)
    {
      var u = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), UNIT_N07E_PORTAL_QUELTHALAS_NAZJATAR, x, y, 270f);
      // 0.83.1: exactly at the Eye of Sargeras' spot (a building may be moved off a blocked spot; QuestTombOfSargeras'
      // push-out no longer moves buildings)
      SetUnitX(u, x);
      SetUnitY(u, y);
      BlzSetUnitName(u, name);
      SetUnitInvulnerable(u, true);
      WaygateSetDestination(u, toX, toY);
      WaygateActivate(u, true);
      return u;
    }

    // ---- 0.73.0: Dalaran's Way Gates (WL 5.0.4, built by Dalaran's workers, two at most) ------------------------
    // They are no native waygates (WL pairs them in code, Factions/Dalaran/Mechanics), so CheckPortals never sees them.
    // While the pair is operational, a hidden marker stands on each gate and is the "gate" of a pseudo-portal edge to
    // the other one -- usable by the gates' owner and its allies (MarkerOwner). A new pair gets new markers (an
    // edge's ends cannot move); the old ones are removed, which closes their edges. Bots do not build the gates.
    private static unit _dgA;
    private static unit _dgB;
    private static unit _dmA;
    private static unit _dmB;
    internal static string DalaranGates = "none";

    // the live owner of the Way Gate a marker stands for while the pair is operational; -1 = not a Dalaran marker or
    // the pair is not operational (closed)
    internal static int MarkerOwner(unit m)
    {
      if (m == null || (m != _dmA && m != _dmB))
      {
        return -1;
      }

      if (!Factions.Dalaran.Mechanics.WaygateManager.TryGetPair(out var a, out var b) || a != _dgA || b != _dgB)
      {
        return 24; // closed: nobody below 24 is player 24 or allied to it
      }

      var oid = GetPlayerId(GetOwningPlayer(m == _dmA ? _dgA : _dgB));
      return oid < 24 ? oid : 24;
    }

    private static void AddDalaranGates()
    {
      if (!Factions.Dalaran.Mechanics.WaygateManager.TryGetPair(out var a, out var b) || a == null || b == null)
      {
        DalaranGates = _dmA == null ? "none" : "closed";
        return;
      }

      if (a != _dgA || b != _dgB)
      {
        if (_dmA != null)
        {
          RemoveUnit(_dmA);
          RemoveUnit(_dmB);
        }

        _dgA = a;
        _dgB = b;
        _dmA = Marker(null, GetUnitX(a), GetUnitY(a));
        _dmB = Marker(null, GetUnitX(b), GetUnitY(b));
      }

      var n = 0;
      if (AiRouteLive.AddPortalEdge(_dmA, GetUnitX(b), GetUnitY(b) - 192f))
      {
        n++;
      }

      if (AiRouteLive.AddPortalEdge(_dmB, GetUnitX(a), GetUnitY(a) - 192f))
      {
        n++;
      }

      DalaranGates = "open, P" + I2S(GetPlayerId(GetOwningPlayer(a))) + (n > 0 ? " (+" + I2S(n) + " edges)" : "");
    }

    internal static void AddStatic()
    {
      // 0.81.0: every part on its own -- one error (0.73.0-0.80.0: Dalaran's Way Gates) skipped all that followed:
      // no ferry, no Legion teleporter, no Dark Portal edge for the rest of the game. The ferries come first now.
      Step("ferries", AiFerries.AddEdges); // 0.50: ferry piers (bot-only, hidden markers)
      Step("bot portals", AddBotPortals);
      Step("dalaran gates", AddDalaranGates);
      Step("legion teleporters", AddLegionTeleporters);
      Step("dark portal", AddDarkPortal);
    }

    private static readonly HashSet<string> _stepFailed = new();

    private static void Step(string name, System.Action step)
    {
      try
      {
        step();
      }
      catch (System.Exception e)
      {
        if (_stepFailed.Add(name))
        {
          SimpleBot.LogPin("portal rebuild: " + name + " failed (" + e.Message + ") -- the other parts still run");
        }
      }
    }

    private static void AddDarkPortal()
    {
      if (!_dpSearched)
      {
        _dpSearched = true;
        _dpEk = FindWaygate(DpEkX, DpEkY);
        _dpOut = FindWaygate(DpOutX, DpOutY);
      }

      if (_dpEk == null || _dpOut == null)
      {
        DarkPortalState = "waygates not found";
        return;
      }

      if (IsUnitHidden(_dpEk) && IsUnitHidden(_dpOut))
      {
        DarkPortalState = "closed (WL waygates hidden)";
        return;
      }

      if (AiRouteLive.IsPortalEdgeGate(_dpEk) || AiRouteLive.IsPortalEdgeGate(_dpOut))
      {
        DarkPortalState = "open (live waygate edges)";
        return;
      }

      var a = AiRouteLive.AddPortalEdge(_dpEk, DpToOutX, DpToOutY);
      var b = AiRouteLive.AddPortalEdge(_dpOut, DpToEkX, DpToEkY);
      DarkPortalState = "open (added by the bot: " + (a ? "EK->Outland " : "") + (b ? "Outland->EK" : "") + ")";
    }

    // by owner, not by range: WL keeps the Dark Portal waygates HIDDEN until it opens them, and range searches skip
    // hidden units (0.46 part 2 smoke test: "waygates not found")
    private static unit FindWaygate(float x, float y)
    {
      unit found = null;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, Player(24), null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var dx = GetUnitX(u) - x;
        var dy = GetUnitY(u) - y;
        if (found == null && GetUnitTypeId(u) == AiWorld.PortalUnitId && dx * dx + dy * dy < 300f * 300f)
        {
          found = u;
        }
      }

      DestroyGroup(g);
      return found;
    }

    // ---- 0.48.2: WL's Legion Teleporters as PSEUDO-PORTALS (maintainer: no spell casts, like the other portals) --
    // WL's Argus exit: the teleporter buildings (n0BE, Legion-owned) -- for humans a spell after the Legion's "Argus"
    // quest. For bots: once that quest is complete, each teleporter is a one-way pseudo-portal to WL's landing
    // (the one near 22939,-29345 -> Northrend 3587,20680; the other -> Alterac 11000,6424). Owner + allies only
    // (player-owned gate). 0.48.1 cast the spells -- the Legion never left Argus that way.
    private const int TeleporterType = 1848656453; // n0BE
    internal static bool SummonedTargetSet;
    internal static float SummonedTargetX;
    internal static float SummonedTargetY;
    internal static string LegionTeleporterState = "-";
    private static QuestData _argusQuest;

    private static void AddLegionTeleporters()
    {
      player legion = null;
      for (var i = 0; i < 24 && legion == null; i++)
      {
        var f = Player(i).GetPlayerData().Faction;
        if (f != null && f.Name == "Legion")
        {
          legion = Player(i);
          if (_argusQuest == null)
          {
            _argusQuest = QuestAutoComplete.FindQuest(f, "Argus");
          }
        }
      }

      if (legion == null)
      {
        LegionTeleporterState = "no Legion";
        return;
      }

      if (_argusQuest == null || _argusQuest.Progress != QuestProgress.Complete)
      {
        LegionTeleporterState = "closed (quest Argus not complete)";
        return;
      }

      var n = 0;
      var summoned = AiRitual.Summoned();
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, legion, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        // 0.71.1: no WaygateIsActive check -- the teleporters are dummies (base ndmg, no waygate ability), so
        // WaygateIsActive is always false and 0.69.0 (which added the check) left the Legion bot on Argus
        // ("open (0 edges)", 0.71.0 playtest: held 4:54-11:02). WL's landing points as in 0.48.2.
        if (GetUnitTypeId(u) != TeleporterType || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(u))
        {
          continue;
        }

        var dx = GetUnitX(u) - 22939f;
        var dy = GetUnitY(u) - (-29345f);
        var north = dx * dx + dy * dy < 300f * 300f;
        // 0.85.7 (N3): Alterac teleporter requires R01L (QuestCunningPlan) just like WL's A0UC for humans;
        // both teleporters include a 10 s opening cost (3000 walk units) matching WL's 10 s slipstream channel.
        if (!north && GetPlayerTechCount(legion, FourCC("R01L"), true) <= 0)
        {
          continue;
        }
        // 0.83.1 (maintainer): once the Legion is summoned the north teleporter leads the bots to Satyrnaar instead
        // of Northrend (the edges are rebuilt on every portal check, AiRouteLive.CheckPortals; the fork tells the
        // bot where Satyrnaar is: AiApi.SetSummonedTeleporterTarget)
        float tx = 11000f, ty = 6424f;
        if (north)
        {
          var useSummon = summoned && SummonedTargetSet;
          tx = useSummon ? SummonedTargetX : 3587f;
          ty = useSummon ? SummonedTargetY : 20680f;
        }

        if (AiRouteLive.AddPortalEdgeCost(u, tx, ty, 3000f))
        {
          n++;
        }
      }

      DestroyGroup(g);
      LegionTeleporterState = "open (" + I2S(n) + " edges" + (summoned && SummonedTargetSet ? ", north -> Satyrnaar" : "") + ")";
    }

    // ---- commands and dump -------------------------------------------------------------------------------------

    internal static void OnCommand()
    {
      var msg = GetEventPlayerChatString();
      if (msg == "-pportal on")
      {
        On = true;
      }
      else if (msg == "-pportal off")
      {
        On = false;
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8, "portals: "
        + (On ? "PSEUDO-PORTALS (bots teleport by trigger, 0.46)" : "units click the waygates (0.45)")
        + "  -- -pportal on|off");
    }

    internal static void Lines(List<string> o)
    {
      o.Add("pseudo-portals " + (On ? "on" : "off") + ": teleports " + I2S(Teleports) + " (on issue " + I2S(OnIssue)
            + "), ignored " + I2S(Ignored) + ", open tickets " + I2S(_ticket.Count) + ", cleaned " + I2S(Cleaned)
            + ", watched waygates " + I2S(_watched.Count));
      // 0.48.2: own line -- the dump cuts long lines (these parts were lost in 0.48.1)
      o.Add("portal states: Dark Portal " + DarkPortalState + "; bot portals:" + BotPortals + "; Legion teleporters "
            + LegionTeleporterState + "; Dalaran Way Gates " + DalaranGates);
      o.Add(AiBotGates.Line());

      // WL's own waygates (not the AI pairs of Neutral Extra): where, owner, active, hidden, destination
      var g = CreateGroup();
      for (var pl = 0; pl < 28; pl++) // 0.50: every owner (0.48.5: the Dark Portal waygates left the neutral list)
      {
        if (pl == 26)
        {
          continue;
        }

        GroupEnumUnitsOfPlayer(g, Player(pl), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if ((pl < 24 || GetUnitTypeId(u) != AiWorld.PortalUnitId) && !WaygateIsActive(u))
          {
            continue; // players: active waygates only; neutrals: also WL's inactive portal units
          }

          o.Add("  WL waygate " + GetUnitName(u) + " @" + I2S(R2I(GetUnitX(u))) + "," + I2S(R2I(GetUnitY(u)))
                + " P" + I2S(pl) + " active=" + (WaygateIsActive(u) ? "1" : "0") + " hidden="
                + (IsUnitHidden(u) ? "1" : "0") + " -> " + I2S(R2I(WaygateGetDestinationX(u))) + ","
                + I2S(R2I(WaygateGetDestinationY(u))) + (AiRouteLive.IsPortalEdgeGate(u) ? " edge" : " no-edge"));
        }
      }

      DestroyGroup(g);
    }
  }
}
