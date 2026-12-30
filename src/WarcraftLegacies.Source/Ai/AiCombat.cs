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

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0: split out of SimpleBot (no change) -- the combat tick: one bot per service, defence / escort / kill
  // target / route target, the secondary theatres, army orders and their throttle, the stuck blacklist.
  internal static class AiCombat
  {
    internal static void OnCombatTick()
    {
      SimpleBot._clock += SimpleBot.Tick;
      if (SimpleBot.BotBreak || SimpleBot.Bots.Count == 0)
      {
        return;
      }

      // v8: service exactly ONE bot this tick, then advance the cursor. This is the whole
      // multiplayer fix -- per-second unit enumeration + orders drop ~13x versus v7.
      if (SimpleBot._cursor >= SimpleBot.Bots.Count)
      {
        SimpleBot._cursor = 0;
      }

      var p = SimpleBot.Bots[SimpleBot._cursor];
      SimpleBot._cursor++; // v26.1: advance BEFORE Process -- if Process ever throws, the cursor still moves on so the
                 // round-robin can't wedge on one bot (the bug that left every bot but P0 doing nothing).
      SimpleBot.OpUnits = 0;
      SimpleBot.OpOrders = 0;
      SimpleBot.DefOps = 0;
      try
      {
        Process(p);
      }
      finally
      {
        AiTheatres.Done(); // 0.47: no theatre restriction outside a bot's service
      }

      SimpleBot.LastOpUnits = SimpleBot.OpUnits;
      SimpleBot.LastOpOrders = SimpleBot.OpOrders;
      SimpleBot.LastDefOps = SimpleBot.DefOps;
      if (SimpleBot.OpUnits > SimpleBot.MaxOpUnits)
      {
        SimpleBot.MaxOpUnits = SimpleBot.OpUnits;
      }

      if (SimpleBot.DefOps > SimpleBot.MaxDefOps)
      {
        SimpleBot.MaxDefOps = SimpleBot.DefOps;
      }
    }

    private static void Process(player p)
    {
      var pid = GetPlayerId(p);
      var ctrlUnits = SimpleBot.ControlsUnits(p);
      var ctrlHeroes = SimpleBot.ControlsHeroes(p);
      var ctrlSpells = SimpleBot.ControlsSpells(p);
      if (!ctrlUnits && !ctrlHeroes && !ctrlSpells)
      {
        return;
      }

      var hasFaction = p.GetPlayerData().Faction != null;
      float bx = 0f, by = 0f;
      var haveBase = false;
      float sumX = 0f, sumY = 0f;
      var army = 0;
      // 0.36: army per landmass (index = landmass + 1; 0 = sea / uncovered cells). The target anchor is the biggest
      // group on real ground, not the centroid of everything -- an army split over two continents had its centroid
      // in the sea and switched targets every few seconds (85-min test: Sentinels 98 on an island + 84 mainland).
      var lmCount = new int[SimpleBot.LmSlots];
      var lmX = new float[SimpleBot.LmSlots];
      var lmY = new float[SimpleBot.LmSlots];
      AiArmy.Units.Clear(); // 0.41: the orderable army, collected in this one pass (no second pass for orders)

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        SimpleBot.OpUnits++;
        if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          if (!haveBase || IsUnitType(u, UNIT_TYPE_TOWNHALL))
          {
            bx = GetUnitX(u);
            by = GetUnitY(u);
            haveBase = true;
          }
        }
        else if (!IsUnitType(u, UNIT_TYPE_PEON) && !AiFerries.InTransit(u) && !AiFerries.IsBoat(u)) // 0.50: at sea
        {
          var isHero = IsUnitType(u, UNIT_TYPE_HERO);
          if (ctrlSpells && SimpleBot.ControlsSpellFor(p, u))
          {
            AiSpells.Note(u); // 0.70.0 / 0.89.5: register casters even when Units autopilot is off
            AiAutocast.Note(u);
          }

          if (isHero ? !ctrlHeroes : !ctrlUnits)
          {
            continue;
          }

          if (AiState.NonArmyTypes.Contains(GetUnitTypeId(u)))
          {
            continue; // 0.83.0 (I6): self-managed flying bases (Acherus) stay out of ground army chains
          }
          army++;
          var ux = GetUnitX(u);
          var uy = GetUnitY(u);
          sumX += ux;
          sumY += uy;
          var slot = Geography.Landmass(ux, uy) + 1;
          if (slot < 0 || slot >= SimpleBot.LmSlots)
          {
            slot = 0;
          }

          lmCount[slot]++;
          lmX[slot] += ux;
          lmY[slot] += uy;
          if (u != SimpleBot._ragHero && !AiState.MissionUnits.Contains(u) && !AiRecall.Holds(u) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
              && GetUnitMoveSpeed(u) > 1f)
          {
            AiArmy.Units.Add(u); // 0.41: alive, can move, not on a mission
            AiGuard.Apply(pid, u); // 0.48.4: no walk back to the spot where it was trained
          }

          if (isHero)
          {
            AiProduction.HeroGrabItems(u); // v24: only heroes, only on this bot's turn -> effectively free
          }
        }
      }

      DestroyGroup(g);
      if (!ctrlUnits && !ctrlHeroes)
      {
        return; // pure spell-assist autopilot: caster registration done, no movement orders issued
      }
      AiTrack.Sample(p, pid, AiArmy.Units); // 0.48.3: turnarounds + unit trail (measurement only), all army units
      // 0.47: theatres -- AiArmy.Units keeps the main theatre's units; the others are serviced in ProcessTheatres
      var theatres = AiTheatres.Split(pid, out var mainX, out var mainY);

      float ax, ay;
      if (haveBase)
      {
        ax = bx;
        ay = by;
      }
      else if (army > 0)
      {
        ax = sumX / army;
        ay = sumY / army;
      }
      else
      {
        SimpleBot.BotArmy[pid] = 0;
        SimpleBot.BotFac[pid] = hasFaction ? 1 : 0;
        SimpleBot.BotLm[pid] = -999;
        SetState(p, pid, "idle");
        NoteTarget(p, pid, null, "no-army");
        return;
      }

      // v30: TARGET anchor = where the army actually is (its centroid), not the town hall. Picking "nearest
      // frontier to the base" sent armies that had marched far away back across the map (e.g. Scourge army in
      // Lordaeron re-targeting Borean Tundra in Northrend). Nearest-to-army is also naturally sticky: an army
      // walking toward X keeps X as its nearest frontier. ax/ay (base) is still used for landmass + holding.
      // 0.36: ...of the biggest group on real ground (see lmCount above); sea-only armies fall back to the centroid.
      float tx = ax, ty = ay;
      var anchorUnits = 0;
      if (army > 0)
      {
        var bestSlot = 0;
        for (var k = 1; k < SimpleBot.LmSlots; k++)
        {
          if (lmCount[k] > lmCount[bestSlot] || (bestSlot == 0 && lmCount[k] > 0))
          {
            bestSlot = k;
          }
        }

        anchorUnits = lmCount[bestSlot];
        tx = lmX[bestSlot] / anchorUnits;
        ty = lmY[bestSlot] / anchorUnits;
      }

      if (theatres)
      {
        tx = mainX; // 0.47: the main theatre's centre
        ty = mainY;
      }

      var diag = SimpleBot.GetDiag(pid);
      diag.AnchorX = tx;
      diag.AnchorY = ty;
      diag.AnchorIsBase = army == 0;
      diag.AnchorUnits = anchorUnits;
      diag.TurnX = tx; // 0.48.4: reference point of the target-change angle (the group centre on the route branch)
      diag.TurnY = ty;

      var lm = Geography.Landmass(ax, ay);
      var state = "off";

      if (SimpleBot.AtkOn)
      {
        // reachability anchor: prefer an owned capital/CP's landmass -- reliable even when the army sits
        // in a grid cell the downsample never covered (this is the Druids "l-1" fix).
        var homeLm = HomeLandmass(p, lm);
        diag.HomeLm = homeLm;

        var criticalGoal = AiGoals.Resolve(p, pid, tx, ty, AiGoalPriority.Critical);
        var defend = criticalGoal == null ? AiDefense.Pick(p, pid, tx, ty) : null; // 0.43.2: reach + hysteresis
        var escort = criticalGoal == null ? AiMissions.EscortTarget(p) : null;
        if (criticalGoal != null)
        {
          state = ExecuteGoal(p, pid, criticalGoal);
        }
        else if (escort != null)
        {
          state = "escort";
          NoteTarget(p, pid, escort, "escort");
          TrackStuck(p, pid, null);
          // 0.71.0: VANGUARD -- the army walks ahead of the escort along the way to its next stop (AiApi.SetEscortGoal,
          // the Long March's camp exit / Thousand Needles / Mulgore / Thunder Bluff), up to EscortLead, and clears the
          // creeps there before the kodos arrive. 0.70.3 aimed 500 ahead along the kodo's FACING: on the winding
          // canyon road the point swung around (16 whole-army turnarounds) and the army still trailed. Without a goal:
          // the facing, as 0.70.3.
          var ex = GetUnitX(escort);
          var ey = GetUnitY(escort);
          if (AiMissions.EscortGoal(pid, out var gx, out var gy))
          {
            // the straight line may cross a mesa (Thousand Needles): take the farthest of EscortLead / 600 / 300
            // that is walkable on the escort's cliff level (as the caravan's own ambush spawns), else the escort
            var dx = gx - ex;
            var dy = gy - ey;
            var dist = SquareRoot(dx * dx + dy * dy);
            var cliff = GetTerrainCliffLevel(ex, ey);
            var lead = dist < SimpleBot.EscortLead ? dist : SimpleBot.EscortLead;
            while (dist > 1f && lead >= 300f)
            {
              var px = ex + dx / dist * lead;
              var py = ey + dy / dist * lead;
              if (!IsTerrainPathable(px, py, PATHING_TYPE_WALKABILITY) && GetTerrainCliffLevel(px, py) == cliff)
              {
                ex = px;
                ey = py;
                SimpleBot.EscortLeads++;
                break;
              }

              lead = lead > 600f ? 600f : lead - 300f;
            }
          }
          else if (GetUnitCurrentOrder(escort) == SimpleBot.OrderMove)
          {
            var face = GetUnitFacing(escort) * 0.0174533f;
            ex += Cos(face) * SimpleBot.EscortLead;
            ey += Sin(face) * SimpleBot.EscortLead;
            SimpleBot.EscortLeads++;
          }

          IssueAttackToPoint(p, pid, ex, ey, true, ex, ey);
        }
        else if (defend != null)
        {
          // Rule 0: base/CP under attack -> recall, overriding whatever offense was committed.
          SimpleBot.Committed[pid] = defend;
          SimpleBot.CommitTime[pid] = SimpleBot._clock;
          state = "def";
          NoteTarget(p, pid, defend, "defend(" + I2S(SimpleBot._defWorst) + " enemy units, " + I2S(SimpleBot._defCreeps) + " neutrals ignored)");
          TrackStuck(p, pid, null);
          AiArmy.DefendCall = true; // 0.46.4: units on another landmass are not pulled back (Druids, 0.46.3)
          IssueAttackToPoint(p, pid, GetUnitX(defend), GetUnitY(defend), true, GetUnitX(defend), GetUnitY(defend));
          AiArmy.DefendCall = false;
        }
        else
        {
          // v26: no MinArmy gate any more -- the staging/clash system IS the gathering, so bots always act.
          var handled = false;
          var fac = p.GetPlayerData().Faction;
          SimpleBot.BotTargetName[pid] = "-";

          // High-priority scripted goal (AiGoalPriority.High+) outranks kill targets and territorial expansion.
          var goal = AiGoals.Resolve(p, pid, tx, ty, AiGoalPriority.High);
          if (goal != null && GoalReachable(p, tx, ty, goal))
          {
            state = ExecuteGoal(p, pid, goal);
            handled = true;
          }

          // v31: a scripted kill target (AiConfig.KillTargets, e.g. Scourge -> Sapphiron) outranks expansion until
          // the unit is dead. Whole army attack-moves it; defence above still pre-empts.
          var kill = !handled ? AiMissions.ActiveKillTarget(p, pid) : null;
          if (kill != null)
          {
            state = "kill";
            SimpleBot.BotTargetName[pid] = "K:" + GetUnitName(kill);
            NoteTarget(p, pid, kill, "kill-target");
            TrackStuck(p, pid, null);
            IssueAttackToPoint(p, pid, GetUnitX(kill), GetUnitY(kill), true, GetUnitX(kill), GetUnitY(kill));
            AiWake.Near(p, pid, GetUnitX(kill), GetUnitY(kill)); // 0.48.5: a sleeping boss is never attacked
            handled = true;
          }

          // Standard scripted goal (Low..Normal) outranks default territorial expansion while yielding to defense/escort/kill.
          if (!handled)
          {
            var stdGoal = AiGoals.Resolve(p, pid, tx, ty, 0);
            if (stdGoal != null && GoalReachable(p, tx, ty, stdGoal))
            {
              state = ExecuteGoal(p, pid, stdGoal);
              handled = true;
            }
          }

          // 0.42: route planner on the generated graph. From the attack group's centre (or the army's); orders go to
          // the next waypoint. Nothing reachable -> wait at the rocks or hold (0.91.0: the only targeting left).
          if (!handled && fac != null)
          {
            float sx = tx, sy = ty;
            AiArmy.GroupCenter(pid, ref sx, ref sy);
            diag.TurnX = sx;
            diag.TurnY = sy;
            var rt = AiRoutes.Pick(p, pid, fac, sx, sy, diag);
            if (rt != null)
            {
              AiTheatres.MainFoundTarget(pid); // 0.48.1: resets the "nothing found" streak
              var enemyRt = GetPlayerId(GetOwningPlayer(rt)) < 24;
              SimpleBot.Committed[pid] = rt;
              SimpleBot.CommitTime[pid] = SimpleBot._clock;
              state = "atk";
              SimpleBot.BotTargetName[pid] = (enemyRt ? "E:" : "N:") + GetUnitName(rt);
              NoteTarget(p, pid, rt, (enemyRt ? "route-enemy:" : "route-neutral:") + AiRoutes.Why(pid)); // 0.48.4: why
              TrackStuck(p, pid, rt);
              float rx = GetUnitX(rt), ry = GetUnitY(rt);
              if (AiRoutes.Gathering(pid, out var gx, out var gy)) // 0.45.0: long route -- gather first
              {
                IssueAttackToPoint(p, pid, gx, gy, false, rx, ry);
              }
              else if (AiRoutes.HasWaypoint(pid) && !AiRoutes.Chains) // 0.44: chains carry the route themselves
              {
                IssueAttackToPoint(p, pid, AiRoutes.WpX[pid], AiRoutes.WpY[pid], false, rx, ry);
              }
              else
              {
                IssueAttackToPoint(p, pid, rx, ry, false, rx, ry);
              }

              AiWake.Near(p, pid, rx, ry); // 0.48.5: wake sleeping creeps once the army stands at the target
              handled = true;
            }
            else
            {
              AiTheatres.MainFoundNothing(pid); // 0.47: the main theatre moves to the bot's next front
              // 0.48: nothing reachable -- wait IN FRONT of the nearest closed rock edge of this land (Northrend
              // rocks, whirlpools, Thandol), not the old pickers: they ignore rocks and sent the North Alliance to the
              // Brill coast towards Northrend (0.47.0)
              if (AiRouteChains.WaitPoint(p, pid, sx, sy, out var wx, out var wy))
              {
                state = "wait";
                NoteTarget(p, pid, null, "wait-at-rocks");
                IssueAttackToPoint(p, pid, wx, wy, true, wx, wy);
              }
              else
              {
                // 0.48.1: hold WHERE THE ARMY STANDS (tx, ty), not at the base (ax, ay): 0.48.0 walked the army back
                // to its production buildings every time the planner briefly found nothing ("a->b->c->d, then back")
                state = "hold";
                NoteTarget(p, pid, null, "hold-nothing-reachable");
                IssueAttackToPoint(p, pid, tx, ty, true, tx, ty);
              }

              handled = true;
            }
          }

          if (!handled)
          {
            // 0.91.0: no faction (between a swap and its successor): hold where the army stands -- the old frontier
            // picker, the doctrine steps and the nearest-CP fallback that ran here are deleted
            state = "hold";
            NoteTarget(p, pid, null, "hold-no-faction");
            IssueAttackToPoint(p, pid, tx, ty, true, tx, ty);
          }
        }

        ProcessTheatres(p, pid); // 0.47: the bot's other fronts
      }
      else
      {
        NoteTarget(p, pid, null, "atk-off");
      }

      SimpleBot.BotArmy[pid] = army;
      SimpleBot.BotLm[pid] = lm;
      SimpleBot.BotFac[pid] = hasFaction ? 1 : 0;
      SetState(p, pid, state);
    }

    // 0.85.7 (N86c): check unified route reachability (including friendly-pier ferry access) before executing a goal
    private static bool GoalReachable(player p, float sx, float sy, AiGoal goal)
    {
      AiGoals.Coords(goal, out var gx, out var gy);
      return AiRouteChains.ReachablePoint(p, sx, sy, gx, gy);
    }

    private static string ExecuteGoal(player p, int pid, AiGoal goal)
    {
      AiGoals.Coords(goal, out var gx, out var gy);
      var kindName = AiGoals.KindName(goal.Kind);
      SimpleBot.BotTargetName[pid] = "G:" + goal.Key;
      NoteTarget(p, pid, goal.TargetUnit, "goal:" + goal.Key + "(" + kindName + ")");
      TrackStuck(p, pid, goal.TargetUnit);
      var isDef = goal.Kind == AiGoalKind.DefendPoint;
      if (isDef)
      {
        AiArmy.DefendCall = true;
      }

      IssueAttackToPoint(p, pid, gx, gy, goal.WholeArmy, gx, gy);
      if (isDef)
      {
        AiArmy.DefendCall = false;
      }

      if (goal.Kind == AiGoalKind.AttackPoint || goal.Kind == AiGoalKind.CaptureCp || goal.Kind == AiGoalKind.KillUnit)
      {
        AiWake.Near(p, pid, gx, gy);
      }

      return "goal:" + kindName;
    }

    // v28: state/target bookkeeping for diagnostics. Logs CHANGES only.
    private static void SetState(player p, int pid, string state)
    {
      var old = SimpleBot.BotState.ContainsKey(pid) ? SimpleBot.BotState[pid] : "-";
      if (old != state)
      {
        SimpleBot.Log("P" + I2S(pid) + " " + SimpleBot.FacName(p) + ": state " + old + " -> " + state);
        if (pid >= 0 && pid < 24 && old != "-")
        {
          AiScheduler.StateSwitch[pid]++; // 0.44
        }
      }

      if (AiRoutes.Chains)
      {
        AiArmy.ExitPass(pid); // 0.44.3: units idle at a waygate exit continue now
      }

      SimpleBot.BotState[pid] = state;
    }

    private static void NoteTarget(player p, int pid, unit tgt, string reason)
    {
      var d = SimpleBot.GetDiag(pid);
      if (d.Target != tgt)
      {
        var from = d.Target != null ? GetUnitName(d.Target) : "-";
        var to = tgt != null ? GetUnitName(tgt) : "-";
        SimpleBot.Log("P" + I2S(pid) + " " + SimpleBot.FacName(p) + ": target " + from + " -> " + to + " [" + reason + "]"
            + TurnNote(d, tgt)); // 0.48.3: where the army stood, and how far the new target turns away from the old
        if (pid >= 0 && pid < 24)
        {
          AiScheduler.TargetSwitch[pid]++; // 0.44
        }
        AiObserve.Target(pid, d.Target, tgt); // 0.46: returns (A -> B -> A), targets by owner
        d.Target = tgt;
        d.TargetSince = SimpleBot._clock;
      }

      d.Reason = reason;
    }

    // 0.48.3: " | army @x,y new 4100 at 160deg" -- the angle between old and new target as seen from the army anchor
    // (d.AnchorX/Y, set before the decision). 0.48.2's target-to-target estimate found 114 turns of > 120 deg in 25 min.
    // 0.48.4: measured from d.TurnX/Y -- the attack group's centre on the route branch (0.48.3 used the whole army's
    // centre, which includes the units at home and was often far from the walking group)
    private static string TurnNote(BotDiag d, unit tgt)
    {
      var ax = d.TurnX;
      var ay = d.TurnY;
      var s = " | army @" + I2S(R2I(ax)) + "," + I2S(R2I(ay));
      if (tgt == null)
      {
        return s;
      }

      var nx = GetUnitX(tgt) - ax;
      var ny = GetUnitY(tgt) - ay;
      var nl = SquareRoot(nx * nx + ny * ny);
      s = s + " new " + I2S(R2I(nl));
      if (d.Target == null || nl < 1f)
      {
        return s;
      }

      var ox = GetUnitX(d.Target) - ax;
      var oy = GetUnitY(d.Target) - ay;
      var ol = SquareRoot(ox * ox + oy * oy);
      if (ol < 1f)
      {
        return s;
      }

      var c = (ox * nx + oy * ny) / (ol * nl);
      if (c > 1f)
      {
        c = 1f;
      }

      if (c < -1f)
      {
        c = -1f;
      }

      return s + " old " + I2S(R2I(ol)) + " at " + I2S(R2I(Acos(c) * 57.29578f + 0.5f)) + "deg";
    }

    // Rule 0 (v29 rewrite): the most-threatened owned anchor (capital or control point), or null.
    // An anchor counts as threatened only if BOTH hold:
    //   1. it is DAMAGED (HP below DamagedFraction of max). WL gives owned CPs regeneration, so this means
    //      "something hit it recently". Undamaged anchors cost one HP read -- no unit enumeration at all,
    //      which removes the per-CP range scan that dominated the combat-tick load.
    //   2. more than DefendThreshold units of ENEMY PLAYERS stand near it on walkable ground.
    // Never counted: neutrals (creeps, critters, the ~1900 preplaced Neutral-Passive rescue units that sit next
    // to many CPs), allies, structures, and anything on unwalkable terrain (ships offshore, flyers over sea) --
    // an army attack-moved toward those can't reach them and just stands at the coast.
    // 0.43.2: only what the army at (ax, ay) can reach -- its landmass, and within AiDefense.DefendReach (an own
    // capital on that landmass at any distance). Before: any damaged own CP on the whole map.
    internal static unit FindDefenseTarget(player p, float ax, float ay)
    {
      unit best = null;
      var worst = 0;
      SimpleBot._defCreeps = 0;
      var armyLm = Geography.Landmass(ax, ay);

      var caps = CapitalManager.GetAll();
      for (var i = 0; i < caps.Count; i++)
      {
        var cu = caps[i].Unit;
        if (cu == null || GetOwningPlayer(cu) != p || !IsDamaged(cu) || !DefendableFrom(cu, ax, ay, armyLm, true))
        {
          continue;
        }

        var n = CountEnemiesNear(p, GetUnitX(cu), GetUnitY(cu));
        if (n > SimpleBot.DefendThreshold && n > worst)
        {
          worst = n;
          best = cu;
          SimpleBot._defCreeps = SimpleBot._lastCreepCount;
        }
      }

      var mine = p.GetPlayerData().ControlPoints;
      for (var i = 0; i < mine.Count; i++)
      {
        var cu = mine[i].Unit;
        if (cu == null || !IsDamaged(cu) || !DefendableFrom(cu, ax, ay, armyLm, false))
        {
          continue;
        }

        var n = CountEnemiesNear(p, GetUnitX(cu), GetUnitY(cu));
        if (n > SimpleBot.DefendThreshold && n > worst)
        {
          worst = n;
          best = cu;
          SimpleBot._defCreeps = SimpleBot._lastCreepCount;
        }
      }

      SimpleBot._defWorst = worst;
      return best;
    }

    private static bool DefendableFrom(unit cu, float ax, float ay, int armyLm, bool capital)
    {
      var x = GetUnitX(cu);
      var y = GetUnitY(cu);
      var lm = Geography.Landmass(x, y);
      if (armyLm >= 0 && lm >= 0 && lm != armyLm)
      {
        return false;
      }

      var dx = x - ax;
      var dy = y - ay;
      return capital || dx * dx + dy * dy <= AiDefense.DefendReach * AiDefense.DefendReach;
    }

    private static bool IsDamaged(unit u)
    {
      var max = GetUnitState(u, UNIT_STATE_MAX_LIFE);
      return max > 0f && GetUnitState(u, UNIT_STATE_LIFE) < max * SimpleBot.DamagedFraction;
    }

    // Enemy-PLAYER ground units near (x,y). _lastCreepCount = neutral units that were seen and ignored
    // (diagnostics only: shows how often the old rule would have recalled the army for nothing).
    // 0.46: the defence log shows the real enemy count while a defence is kept (AiDefense; was "0 enemy units")
    internal static void NoteDefCount(int enemies)
    {
      SimpleBot._defWorst = enemies;
      SimpleBot._defCreeps = 0;
    }

    internal static int CountEnemiesNear(player p, float x, float y)
    {
      var n = 0;
      SimpleBot._lastCreepCount = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, SimpleBot.DefendRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        SimpleBot.OpUnits++;
        SimpleBot.DefOps++;
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var owner = GetOwningPlayer(u);
        if (GetPlayerId(owner) >= 24)
        {
          SimpleBot._lastCreepCount++;
          continue; // neutral: never a reason to recall
        }

        if (owner == p || IsUnitAlly(u, p) || !IsPlayerEnemy(owner, p))
        {
          continue;
        }

        // IsTerrainPathable returns TRUE when the point is NOT walkable (WC3's inverted API): deep water / cliffs.
        if (IsTerrainPathable(GetUnitX(u), GetUnitY(u), PATHING_TYPE_WALKABILITY))
        {
          continue;
        }

        // 0.42.1: enemies that cannot walk here (other area, no open edge -- e.g. across the closed Thandol bridge) are
        // no reason to recall the army: both sides stood at the banks and shot across.
        if (!AiRoutes.Reachable(x, y, GetUnitX(u), GetUnitY(u)))
        {
          continue;
        }

        n++;
      }

      DestroyGroup(g);
      return n;
    }

    // An owned capital/CP sits on real terrain, so it reads a valid landmass even when the army centroid
    // falls in an uncovered grid cell. Falls back to the army's own landmass.
    private static int HomeLandmass(player p, int fallback)
    {
      var caps = CapitalManager.GetAll();
      for (var i = 0; i < caps.Count; i++)
      {
        var cu = caps[i].Unit;
        if (cu != null && GetOwningPlayer(cu) == p && GetUnitState(cu, UNIT_STATE_LIFE) > 0.405f)
        {
          var l = Geography.Landmass(GetUnitX(cu), GetUnitY(cu));
          if (l >= 0)
          {
            return l;
          }
        }
      }

      var mine = p.GetPlayerData().ControlPoints;
      for (var i = 0; i < mine.Count; i++)
      {
        var cu = mine[i].Unit;
        if (cu != null)
        {
          var l = Geography.Landmass(GetUnitX(cu), GetUnitY(cu));
          if (l >= 0)
          {
            return l;
          }
        }
      }

      return fallback;
    }

    // Re-issue attack-move only when the destination moved a lot or the heartbeat elapsed -- avoids the
    // stop-and-go stutter from constant re-issuing. Works for a unit target (pass its x/y) or a waypoint.
    // 0.41: whole = defence / kill target / hold (every unit); otherwise AiArmy sends an attack group (smart mode).
    // 0.42: (x, y) = where to go now (a waypoint or the target), (fx, fy) = the final target (group size, staging).
    private static void IssueAttackToPoint(player p, int pid, float x, float y, bool whole, float fx, float fy)
    {
      var key = pid + AiTheatres.Offset; // 0.47: one throttle per theatre
      var moved = !SimpleBot.LastPtX.ContainsKey(key)
        || (x - SimpleBot.LastPtX[key]) * (x - SimpleBot.LastPtX[key]) + (y - SimpleBot.LastPtY[key]) * (y - SimpleBot.LastPtY[key]) > 300f * 300f;
      var recent = SimpleBot.LastIssueTime.ContainsKey(key) && SimpleBot._clock - SimpleBot.LastIssueTime[key] <= SimpleBot.HeartbeatEvery;
      if (!moved && recent)
      {
        return;
      }

      AiArmy.Attack(p, pid, x, y, moved, whole, fx, fy); // 0.41: attack group, rest at the staging CP, idle-and-away

      SimpleBot.LastPtX[key] = x;
      SimpleBot.LastPtY[key] = y;
      SimpleBot.LastIssueTime[key] = SimpleBot._clock;
    }

    private static void ServiceTheatreTarget(player p, int pid, int t, Faction fac, float cx, float cy)
    {
      float sx = cx, sy = cy;
      AiArmy.GroupCenter(pid, ref sx, ref sy);
      var rt = AiRoutes.Pick(p, pid, fac, sx, sy, AiTheatres.Diag(pid, t));
      if (rt != null)
      {
        AiTheatres.SecondaryFoundTarget(pid, t);
        AiTheatres.Note(p, pid, t, rt, GetPlayerId(GetOwningPlayer(rt)) < 24 ? "route-enemy" : "route-neutral");
        IssueAttackToPoint(p, pid, GetUnitX(rt), GetUnitY(rt), false, GetUnitX(rt), GetUnitY(rt));
        AiWake.Near(p, pid, GetUnitX(rt), GetUnitY(rt)); // 0.48.5
      }
      else
      {
        AiTheatres.SecondaryFoundNothing(pid, t); // 0.85.7 (N84): close empty secondary theatre after NothingStreak
        AiTheatres.Note(p, pid, t, null, "hold-nothing-in-theatre");
      }
    }

    // 0.47: the bot's secondary theatres -- same planner and army code, each with its own state slot (AiTheatres):
    // defence of its own land first, else the best target of its land (no portals), else hold.
    private static void ProcessTheatres(player p, int pid)
    {
      var fac = p.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      var mainUnits = new List<unit>(); // restored afterwards: ExitPass etc. work on the main theatre
      mainUnits.AddRange(AiArmy.Units);
      for (var t = 1; t < AiTheatres.MaxTheatres; t++)
      {
        if (!AiTheatres.Has(pid, t))
        {
          continue;
        }

        AiTheatres.Begin(pid, t);
        try
        {
          float cx = AiTheatres.X(pid, t), cy = AiTheatres.Y(pid, t);
          var defend = AiDefense.Pick(p, pid, cx, cy);
          if (defend != null)
          {
            AiTheatres.Note(p, pid, t, defend, "defend");
            AiArmy.DefendCall = true;
            IssueAttackToPoint(p, pid, GetUnitX(defend), GetUnitY(defend), true, GetUnitX(defend), GetUnitY(defend));
            AiArmy.DefendCall = false;
          }
          else
          {
            ServiceTheatreTarget(p, pid, t, fac, cx, cy); // no "continue" inside try (CSharp.lua: closure)
          }

          if (AiRoutes.Chains)
          {
            AiArmy.ExitPass(pid); // 0.44.3 / 0.47: per theatre (its own slot)
          }
        }
        finally
        {
          AiArmy.DefendCall = false;
          AiTheatres.End();
        }
      }

      AiArmy.Units.Clear();
      AiArmy.Units.AddRange(mainUnits);
    }

    private static void TrackStuck(player p, int pid, unit tgt)
    {
      if (tgt == null)
      {
        AiState.StuckTarget[pid] = null;
        return;
      }

      var hp = GetUnitState(tgt, UNIT_STATE_LIFE);
      var owner = GetOwningPlayer(tgt);
      var same = AiState.StuckTarget.ContainsKey(pid) && AiState.StuckTarget[pid] == tgt && AiState.StuckOwner[pid] == owner;
      if (!same)
      {
        AiState.StuckTarget[pid] = tgt;
        AiState.StuckSince[pid] = SimpleBot._clock;
        AiState.StuckHp[pid] = hp;
        AiState.StuckOwner[pid] = owner;
        return;
      }

      if (hp < AiState.StuckHp[pid] * 0.9f)
      {
        AiState.StuckSince[pid] = SimpleBot._clock; // real progress -> reset the timer
        AiState.StuckHp[pid] = hp;
        return;
      }

      if (SimpleBot._clock - AiState.StuckSince[pid] < SimpleBot.StuckSec)
      {
        return;
      }

      if (!AiState.BlackUnits.ContainsKey(pid))
      {
        AiState.BlackUnits[pid] = new List<unit>();
        AiState.BlackUntil[pid] = new List<float>();
      }

      // 0.37.2: back-off -- every repeat on the same target doubles the skip (5, 10, 20 min max). Dwarves kept
      // returning to the closed Thandol bridge every 9 min (4 stuck + 5 skipped).
      if (!AiState.StuckCount.ContainsKey(pid))
      {
        AiState.StuckCount[pid] = new Dictionary<unit, int>();
      }

      var repeats = AiState.StuckCount[pid].ContainsKey(tgt) ? AiState.StuckCount[pid][tgt] : 0;
      AiState.StuckCount[pid][tgt] = repeats + 1;
      var skip = SimpleBot.BlacklistSec * (repeats >= 2 ? 4f : (repeats == 1 ? 2f : 1f));
      AiState.BlackUnits[pid].Add(tgt);
      AiState.BlackUntil[pid].Add(SimpleBot._clock + skip);
      AiState.StuckTarget[pid] = null;
      SimpleBot.Log("P" + I2S(pid) + " " + SimpleBot.FacName(p) + ": STUCK on " + GetUnitName(tgt) + " for "
          + I2S(R2I(SimpleBot.StuckSec)) + "s, no progress -> skip it for " + I2S(R2I(skip)) + "s");
    }

    internal static bool IsBlacklisted(int pid, unit cp)
    {
      if (!AiState.BlackUnits.ContainsKey(pid))
      {
        return false;
      }

      var us = AiState.BlackUnits[pid];
      var ts = AiState.BlackUntil[pid];
      for (var i = us.Count - 1; i >= 0; i--)
      {
        if (ts[i] <= SimpleBot._clock)
        {
          us.RemoveAt(i);
          ts.RemoveAt(i);
        }
        else if (us[i] == cp)
        {
          return true;
        }
      }

      return false;
    }
  }
}
