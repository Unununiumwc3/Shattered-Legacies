using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Legends;

namespace WarcraftLegacies.Source.Ai
{
  // 0.79.0 (maintainer): EMERGENCY HQ TELEPORT. A bot whose headquarters is under attack while its army is far away (or
  // a human sniping its HQ / HQ CP) calls its troops home -- and its allied bots send help.
  // - HQ (0.80.4, maintainer): unique, named buildings only -- every capital the bot owns (Stratholme,
  //   Feathermoon ..., not only the essential ones) and its faction's registered headquarters
  //   (AiBuildSites.Headquarters, the timelines' Hq types). Never a type a worker builds or a building upgrades into
  //   (a hall or castle in a headquarters list), no "biggest town hall" fallback: without such a building, no recall.
  // - Under attack: the HQ is damaged and more than SimpleBot.DefendThreshold enemy-player units stand near it.
  // - Need: 1.5 x the attackers' food, minus the defenders' food already there.
  // - 0.91.0 (maintainer): at most MaxOwn of the bot's OWN units (from Radius on, also while attacking) and, counted
  //   separately, at most MaxAllies units of its allied bots together (each gives at most half of what it could send;
  //   only units at least FarFrom away and not fighting; 0.80.5: allied bots of the same team only). Heroes first,
  //   then the units with the most food, until the need is met. Never units at sea, on a mission, in a transport, or that cannot walk. (0.90.1 sent EVERY own unit:
  //   79 units for a need of 16 food.)
  // - A visible 5-s warning (effects on every unit and at the HQ, a text to EVERY player, a ping). Then the units land
  //   on walkable ground beside the HQ: 0.91.0 picks the landing cells by a walk (flood fill, Cell apart) from a spot
  //   on the HQ's side towards the attackers, on the HQ's own cliff level -- before, a random ring of 300-750 put units
  //   on hills they could not leave. They attack-move onto the HQ and stay out of the army logic for Hold seconds.
  // - Once per Cooldown per bot -- for its own HQ and, separately, as a helper. Bots with perks only (no autopilot
  //   in fair mode). "-recall on|off".
  internal sealed class AiRecallCall
  {
    internal int Pid;
    internal unit Hq;
    internal float At;
    internal bool LockBotUnits = true;
    internal List<unit> Units = new();
  }

  internal static class AiRecall
  {
    internal static bool On = true;
    private const float Cooldown = 180f;
    private const float Warning = 5f;
    private const float Hold = 45f;
    private const float Radius = 1500f;       // around the HQ: attackers / defenders
    private const float FarFrom = 3000f;      // nearer units walk (the normal defence)
    private const float NeedFactor = 1.5f;
    private const int MaxOwn = 48;            // 0.88.1: own units per recall (was 24)
    private const int MaxAllies = 24;         // 0.88.1: allied bots' units per recall, all allies together (no attacking filter)
    private const float Cell = 96f;           // 0.91.0: landing grid
    private const int MaxCells = 400;         // 0.91.0: flood-fill bound
    private const string FxGo = "Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTarget.mdl";
    private const string FxHq = "Abilities\\Spells\\Human\\MassTeleport\\MassTeleportCaster.mdl";
    private const string FxArrive = "Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTo.mdl";

    private static readonly float[] _ownNext = new float[24];
    private static readonly float[] _helpNext = new float[24];
    private static readonly Dictionary<unit, float> _hold = new();
    private static readonly List<AiRecallCall> _calls = new();
    private static readonly List<unit>[] _hqCache = new List<unit>[24];
    private static readonly float[] _hqCacheAt = new float[24];
    private static readonly string[] _hqCacheFac = new string[24];
    private static int _botCursor;
    private const float EmptyHqRetry = 60f;
    private const int BotsPerTick = 4;
    internal static int Calls;
    internal static int Moved;
    internal static int Helped;
    internal static string Last = "none";

    internal static void Setup()
    {
      AiScheduler.Add("recall", 4, 5, Tick, false); // every 1 s, staggered 4 bots/tick
    }

    internal static bool Holds(unit u)
    {
      if (!_hold.TryGetValue(u, out var until))
      {
        return false;
      }

      if (SimpleBot.Clock < until)
      {
        return true;
      }

      _hold.Remove(u);
      return false;
    }

    private static bool Alive(unit u) => u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;

    private static void Tick()
    {
      var now = SimpleBot.Clock;
      for (var i = _calls.Count - 1; i >= 0; i--)
      {
        if (now >= _calls[i].At)
        {
          Arrive(_calls[i]);
          _calls.RemoveAt(i);
        }
      }

      if (!On)
      {
        return;
      }

      var count = SimpleBot.Bots.Count;
      if (count == 0)
      {
        return;
      }

      var checks = count < BotsPerTick ? count : BotsPerTick;
      for (var step = 0; step < checks; step++)
      {
        if (_botCursor >= count)
        {
          _botCursor = 0;
        }

        var p = SimpleBot.Bots[_botCursor];
        _botCursor++;
        var pid = GetPlayerId(p);
        if (pid < 0 || pid >= 24 || now < _ownNext[pid] || !SimpleBot.HasPerks(p) || p.GetPlayerData().Faction == null)
        {
          continue;
        }

        var hq = HqUnderAttack(p, out var need);
        if (hq != null)
        {
          Call(p, pid, hq, need);
        }
      }
    }

    internal static void Invalidate(int pid)
    {
      if (pid >= 0 && pid < 24)
      {
        _hqCache[pid] = null;
        _hqCacheAt[pid] = 0f;
      }
    }

    // Keep HQ list cached indefinitely while faction is unchanged and cached HQ units remain alive and owned by p.
    // Eliminates periodic full-army GroupEnumUnitsOfPlayer scans every 30s across all 17 bots (~97% op reduction).
    private static List<unit> CachedHqOf(player p, int pid)
    {
      var facName = SimpleBot.FacName(p);
      var cached = _hqCache[pid];
      var valid = cached != null && _hqCacheFac[pid] == facName;
      if (valid)
      {
        if (cached.Count == 0)
        {
          valid = SimpleBot.Clock - _hqCacheAt[pid] < EmptyHqRetry;
        }
        else
        {
          for (var i = 0; i < cached.Count; i++)
          {
            if (!Alive(cached[i]) || GetOwningPlayer(cached[i]) != p)
            {
              valid = false;
              break;
            }
          }
        }
      }

      if (!valid)
      {
        cached = HqOf(p);
        _hqCache[pid] = cached;
        _hqCacheAt[pid] = SimpleBot.Clock;
        _hqCacheFac[pid] = facName;
      }

      return cached;
    }

    // 0.80.4: the bot's recall destinations (see the head comment) -- unique, named buildings only: every
    // capital it owns and its faction's registered headquarters, never a type a worker builds or a building upgrades
    // into. Empty = no recall.
    internal static List<unit> HqOf(player p)
    {
      var list = new List<unit>();
      var caps = CapitalManager.GetAll();
      for (var i = 0; i < caps.Count; i++)
      {
        var cu = caps[i].Unit;
        if (Alive(cu) && GetOwningPlayer(cu) == p && !Buildable(GetUnitTypeId(cu)))
        {
          list.Add(cu);
        }
      }

      AiBuildSites.Headquarters.TryGetValue(SimpleBot.FacName(p), out var ids);
      if (ids == null)
      {
        return list;
      }

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        SimpleBot.OpUnits++;
        var t = GetUnitTypeId(u);
        if (!Alive(u) || list.Contains(u) || Buildable(t))
        {
          continue;
        }

        for (var k = 0; k < ids.Length; k++)
        {
          if (ids[k] == t)
          {
            list.Add(u);
            break;
          }
        }
      }

      DestroyGroup(g);
      return list;
    }

    // 0.80.4: types on a worker's build menu or a building's upgrade list (AiBuildData, the fork's data merged in
    // by AiApi.AddBuildData at setup) -- ordinary halls and castles, never a recall destination. Built on first use.
    private static HashSet<int> _buildable;

    private static bool Buildable(int type)
    {
      if (_buildable == null)
      {
        _buildable = new HashSet<int>();
        AddValues(AiBuildData.Menus);
        AddValues(AiBuildData.Upgrades);
      }

      return _buildable.Contains(type);
    }

    private static void AddValues(Dictionary<int, int[]> source)
    {
      foreach (var entry in source)
      {
        for (var i = 0; i < entry.Value.Length; i++)
        {
          _buildable.Add(entry.Value[i]);
        }
      }
    }

    private static unit HqUnderAttack(player p, out int need)
    {
      need = 0;
      var hqs = CachedHqOf(p, GetPlayerId(p));
      unit worst = null;
      for (var i = 0; i < hqs.Count; i++)
      {
        var hq = hqs[i];
        var max = GetUnitState(hq, UNIT_STATE_MAX_LIFE);
        if (max <= 0f || GetUnitState(hq, UNIT_STATE_LIFE) >= max * 0.97f)
        {
          continue; // not being hit
        }

        Count(p, GetUnitX(hq), GetUnitY(hq), out var enemies, out var enemyFood, out var ownFood);
        var n = R2I(enemyFood * NeedFactor) - ownFood;
        if (enemies > SimpleBot.DefendThreshold && n > need)
        {
          need = n;
          worst = hq;
        }
      }

      return worst;
    }

    // enemy-player units / their food and the defenders' food (p and its allies) near (x, y)
    private static void Count(player p, float x, float y, out int enemies, out int enemyFood, out int ownFood)
    {
      enemies = 0;
      enemyFood = 0;
      ownFood = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, Radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!Alive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_PEON))
        {
          continue;
        }

        var owner = GetOwningPlayer(u);
        if (GetPlayerId(owner) >= 24)
        {
          continue;
        }

        var food = Food(u);
        if (owner == p || IsPlayerAlly(owner, p))
        {
          ownFood += food;
        }
        else if (IsPlayerEnemy(owner, p))
        {
          enemies++;
          enemyFood += food;
        }
      }

      DestroyGroup(g);
    }

    private static int Food(unit u)
    {
      var f = GetUnitFoodUsed(u);
      return f > 0 ? f : IsUnitType(u, UNIT_TYPE_HERO) ? 5 : 1;
    }

    private static void Call(player p, int pid, unit hq, int need)
    {
      var call = new AiRecallCall { Pid = pid, Hq = hq, At = SimpleBot.Clock + Warning };
      var hx = GetUnitX(hq);
      var hy = GetUnitY(hq);
      // own units: also while attacking, at most MaxOwn (0.91.0)
      var got = Pick(p, hx, hy, need, MaxOwn, call.Units, true);
      if (got <= 0 && need <= 0)
      {
        return;
      }

      // allied bots: up to MaxAllies total (0.88.1: no "is not attacking" filter for allies)
      var helpers = "";
      var alliesLeft = MaxAllies;
      for (var b = 0; b < SimpleBot.Bots.Count && got < need && alliesLeft > 0; b++)
      {
        var q = SimpleBot.Bots[b];
        var qid = GetPlayerId(q);
        // 0.80.5: only bots of the same TEAM help -- players allied across teams (a truce) do not (playtest: Dalaran's
        // troops teleported to Ironforge during the truce after the Great Alliance broke)
        if (q == p || qid < 0 || qid >= 24 || SimpleBot.Clock < _helpNext[qid] || !SimpleBot.HasPerks(q)
            || q.GetPlayerData().Faction == null || !IsPlayerAlly(q, p) || !IsPlayerAlly(p, q)
            || q.GetPlayerData().Team != p.GetPlayerData().Team)
        {
          continue;
        }

        var before = call.Units.Count;
        var spare = Spare(q, hx, hy);
        var gave = Pick(q, hx, hy, (need - got) < spare ? need - got : spare, alliesLeft, call.Units, false);
        if (gave > 0)
        {
          got += gave;
          alliesLeft -= call.Units.Count - before;
          _helpNext[qid] = SimpleBot.Clock + Cooldown;
          Helped += call.Units.Count - before;
          helpers += (helpers.Length > 0 ? ", " : "") + q.GetPlayerData().Faction.ColoredName;
        }
      }

      if (call.Units.Count == 0)
      {
        return; // nobody far away and free: the normal defence (walk) handles it
      }

      _ownNext[pid] = SimpleBot.Clock + Cooldown;
      Calls++;
      _calls.Add(call);
      for (var i = 0; i < call.Units.Count; i++)
      {
        _hold[call.Units[i]] = SimpleBot.Clock + Warning + Hold; // kept out of the army logic from now on
        DestroyEffect(AddSpecialEffectTarget(FxGo, call.Units[i], "origin"));
      }

      DestroyEffect(AddSpecialEffect(FxHq, hx, hy));
      var name = p.GetPlayerData().Faction.ColoredName;
      var text = name + " |cffffcc00calls its troops home|r to defend " + GetUnitName(hq)
                 + (helpers.Length > 0 ? " -- " + helpers + " send help" : "") + ".";
      // 0.88.1: notify the defending team and attacking enemies near the HQ (instead of spamming all 24 players)
      var notify = new bool[24];
      var defTeam = p.GetPlayerData().Team;
      for (var k = 0; k < 24; k++)
      {
        var kp = Player(k);
        if (kp == p || (defTeam != null && kp.GetPlayerData().Team == defTeam))
        {
          notify[k] = true;
        }
      }

      var eg = CreateGroup();
      GroupEnumUnitsInRange(eg, hx, hy, Radius + 400f, null);
      unit eu;
      while ((eu = FirstOfGroup(eg)) != null)
      {
        GroupRemoveUnit(eg, eu);
        if (!Alive(eu))
        {
          continue;
        }

        var ep = GetOwningPlayer(eu);
        var epid = ep != null ? GetPlayerId(ep) : 28;
        if (epid >= 0 && epid < 24 && IsPlayerEnemy(ep, p))
        {
          var et = ep.GetPlayerData().Team;
          for (var k = 0; k < 24; k++)
          {
            if (k == epid || (et != null && Player(k).GetPlayerData().Team == et))
            {
              notify[k] = true;
            }
          }
        }
      }

      DestroyGroup(eg);
      for (var k = 0; k < 24; k++)
      {
        if (notify[k])
        {
          DisplayTimedTextToPlayer(Player(k), 0, 0, 10f, text);
        }
      }

      PingMinimap(hx, hy, 3f);
      Last = SimpleBot.FacName(p) + " -> " + GetUnitName(hq) + ", need " + I2S(need) + " food, "
             + I2S(call.Units.Count) + " units" + (helpers.Length > 0 ? " (with allies)" : "") + " at "
             + I2S(R2I(SimpleBot.Clock)) + " s";
      SimpleBot.LogPin("recall: " + Last);
    }

    // what an allied bot can give: half of its far units' food (at least enough to cover up to MaxAllies)
    private static int Spare(player q, float hx, float hy)
    {
      var tmp = new List<unit>();
      var total = Pick(q, hx, hy, 100000, 100000, tmp, false, true);
      var half = total / 2;
      return half > 0 ? half : total;
    }

    // 0.91.0 / 0.88.1: eligible units of p, heroes first, then by food (most first), added until `need` food or `max`
    // units; returns the food added (dryRun: counts only, all eligible units). No attacking filter for allies.
    private static int Pick(player p, float hx, float hy, int need, int max, List<unit> into, bool own,
      bool dryRun = false)
    {
      var minDist = own ? Radius : FarFrom;
      var cands = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        SimpleBot.OpUnits++;
        if (!Alive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_PEON) || IsUnitHidden(u)
            || SimpleBot.SkipHero(p, u)
            || IsUnitLoaded(u) || GetUnitMoveSpeed(u) <= 1f || AiFerries.InTransit(u) || AiFerries.IsBoat(u)
            || AiState.MissionUnits.Contains(u) || u == SimpleBot._ragHero || AiRitual.Owns(u) || _hold.ContainsKey(u)
            || into.Contains(u))
        {
          continue;
        }

        var dx = GetUnitX(u) - hx;
        var dy = GetUnitY(u) - hy;
        if (dx * dx + dy * dy < minDist * minDist)
        {
          continue;
        }

        cands.Add(u);
      }

      DestroyGroup(g);
      var got = 0;
      if (dryRun)
      {
        for (var i = 0; i < cands.Count; i++)
        {
          got += Food(cands[i]);
        }

        return got;
      }

      var taken = 0;
      while (got < need && taken < max && cands.Count > 0)
      {
        var best = 0;
        for (var i = 1; i < cands.Count; i++)
        {
          if (Rank(cands[i]) > Rank(cands[best]))
          {
            best = i;
          }
        }

        var pick = cands[best];
        cands.RemoveAt(best);
        into.Add(pick);
        got += Food(pick);
        taken++;
      }

      return got;
    }

    private static int Rank(unit u) => (IsUnitType(u, UNIT_TYPE_HERO) ? 1000 : 0) + Food(u);

    internal static int TriggerManual(player p, unit target, int maxUnits, bool lockBotUnits, string announceText)
    {
      if (p == null || !Alive(target) || maxUnits <= 0)
      {
        return 0;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24)
      {
        return 0;
      }

      var call = new AiRecallCall
      {
        Pid = pid,
        Hq = target,
        At = SimpleBot.Clock + Warning,
        LockBotUnits = lockBotUnits
      };
      var tx = GetUnitX(target);
      var ty = GetUnitY(target);
      Pick(p, tx, ty, 100000, maxUnits, call.Units, true);
      call.Units.Remove(target);
      if (call.Units.Count == 0)
      {
        return 0;
      }

      Calls++;
      _calls.Add(call);
      for (var i = 0; i < call.Units.Count; i++)
      {
        if (lockBotUnits)
        {
          _hold[call.Units[i]] = SimpleBot.Clock + Warning + Hold;
        }

        DestroyEffect(AddSpecialEffectTarget(FxGo, call.Units[i], "origin"));
      }

      DestroyEffect(AddSpecialEffect(FxHq, tx, ty));
      var text = announceText;
      if (string.IsNullOrEmpty(text))
      {
        var fac = p.GetPlayerData().Faction;
        var name = fac != null ? fac.ColoredName : GetPlayerName(p);
        text = name + " |cffffcc00calls its troops|r to " + GetUnitName(target) + ".";
      }

      NotifyTeams(p, tx, ty, text);
      PingMinimap(tx, ty, 3f);
      Last = SimpleBot.FacName(p) + " -> " + GetUnitName(target) + ", " + I2S(call.Units.Count)
             + " units (manual) at " + I2S(R2I(SimpleBot.Clock)) + " s";
      SimpleBot.LogPin("recall: " + Last);
      return call.Units.Count;
    }

    private static void NotifyTeams(player p, float hx, float hy, string text)
    {
      var notify = new bool[24];
      var defTeam = p.GetPlayerData().Team;
      for (var k = 0; k < 24; k++)
      {
        var kp = Player(k);
        if (kp == p || (defTeam != null && kp.GetPlayerData().Team == defTeam))
        {
          notify[k] = true;
        }
      }

      var eg = CreateGroup();
      GroupEnumUnitsInRange(eg, hx, hy, Radius + 400f, null);
      unit eu;
      while ((eu = FirstOfGroup(eg)) != null)
      {
        GroupRemoveUnit(eg, eu);
        if (!Alive(eu))
        {
          continue;
        }

        var ep = GetOwningPlayer(eu);
        var epid = ep != null ? GetPlayerId(ep) : 28;
        if (epid >= 0 && epid < 24 && IsPlayerEnemy(ep, p))
        {
          var et = ep.GetPlayerData().Team;
          for (var k = 0; k < 24; k++)
          {
            if (k == epid || (et != null && Player(k).GetPlayerData().Team == et))
            {
              notify[k] = true;
            }
          }
        }
      }

      DestroyGroup(eg);
      for (var k = 0; k < 24; k++)
      {
        if (notify[k])
        {
          DisplayTimedTextToPlayer(Player(k), 0, 0, 10f, text);
        }
      }
    }

    private static void Arrive(AiRecallCall call)
    {
      var hq = call.Hq;
      if (!Alive(hq))
      {
        for (var i = 0; i < call.Units.Count; i++)
        {
          _hold.Remove(call.Units[i]); // HQ gone: the army logic takes them back where they are
        }

        return;
      }

      var hx = GetUnitX(hq);
      var hy = GetUnitY(hq);
      AiDiag.Checkpoint("op=recall-arrive pid=P" + I2S(call.Pid) + " units=" + I2S(call.Units.Count)
        + " hx=" + I2S(R2I(hx)) + " hy=" + I2S(R2I(hy)));
      var movedNow = 0;
      var cells = LandingCells(hq, call.Units.Count, out var cliff);
      var next = 0;
      for (var i = 0; i < call.Units.Count; i++)
      {
        var u = call.Units[i];
        if (!Alive(u) || IsUnitHidden(u) || IsUnitLoaded(u))
        {
          _hold.Remove(u);
          continue;
        }

        var c = cells.Count > 0 ? cells[next % cells.Count] : -1;
        next++;
        var x = c >= 0 ? _cellX[c] : hx;
        var y = c >= 0 ? _cellY[c] : hy;
        SetUnitPosition(u, x, y); // the engine still avoids units / buildings, at most a step away
        // 0.84.0 (C6/N48): flyers follow unflyable terrain too, so cliff-check every recalled unit regardless of MoveType.
        if (c >= 0 && GetTerrainCliffLevel(GetUnitX(u), GetUnitY(u)) != cliff)
        {
          SetUnitPosition(u, _cellX[cells[0]], _cellY[cells[0]]); // pushed onto another level: the first cell
          Relanded++;
        }

        DestroyEffect(AddSpecialEffectTarget(FxArrive, u, "origin"));
        IssuePointOrderById(u, 851983, hx, hy); // attack-move onto the HQ
        if (call.LockBotUnits)
        {
          _hold[u] = SimpleBot.Clock + Hold;
        }
        Moved++;
        movedNow++;
      }

      AiDiag.Checkpoint("op=recall-arrive-done pid=P" + I2S(call.Pid) + " moved=" + I2S(movedNow));
    }

    // 0.91.0: landing cells -- a walk from a start spot beside the HQ on the attackers' side, over walkable cells
    // (Cell apart) on the start spot's cliff level, so every cell is reachable on foot from that spot. Indices into
    // _cellX / _cellY, the nearest first; empty if no start spot was found (the units then land at the HQ itself).
    private static readonly List<float> _cellX = new();
    private static readonly List<float> _cellY = new();
    internal static int Relanded;

    private static List<int> LandingCells(unit hq, int want, out int cliff)
    {
      _cellX.Clear();
      _cellY.Clear();
      var found = new List<int>();
      var hx = GetUnitX(hq);
      var hy = GetUnitY(hq);
      cliff = GetTerrainCliffLevel(hx, hy);
      Enemies(GetOwningPlayer(hq), hx, hy, out var ex, out var ey);
      var dir = (ex == hx && ey == hy) ? 0f : Atan2(ey - hy, ex - hx);
      var sx = 0f;
      var sy = 0f;
      var start = false;
      for (var turn = 0; turn < 8 && !start; turn++)
      {
        // towards the attackers first, then alternately 45 degrees to either side
        var a = dir + (turn % 2 == 0 ? 1f : -1f) * ((turn + 1) / 2) * 0.785398f;
        for (var r = 450f; r <= 1050f && !start; r += 200f)
        {
          var x = hx + r * Cos(a);
          var y = hy + r * Sin(a);
          if (Walkable(x, y, cliff))
          {
            sx = x;
            sy = y;
            start = true;
          }
        }
      }

      if (!start)
      {
        return found;
      }

      var seen = new HashSet<int>();
      var queue = new List<int>();
      _cellX.Add(sx);
      _cellY.Add(sy);
      queue.Add(0);
      seen.Add(500500); // (0 + 500) * 1000 + (0 + 500) matches key formula below
      var head = 0;
      while (head < queue.Count && found.Count < want && _cellX.Count < MaxCells)
      {
        var c = queue[head];
        head++;
        found.Add(c);
        var gx = R2I((_cellX[c] - sx) / Cell);
        var gy = R2I((_cellY[c] - sy) / Cell);
        for (var k = 0; k < 4; k++)
        {
          var nx = gx + (k == 0 ? 1 : k == 1 ? -1 : 0);
          var ny = gy + (k == 2 ? 1 : k == 3 ? -1 : 0);
          var key = (nx + 500) * 1000 + (ny + 500);
          if (seen.Contains(key))
          {
            continue;
          }

          seen.Add(key);
          var x = sx + nx * Cell;
          var y = sy + ny * Cell;
          if (Walkable(x, y, cliff))
          {
            _cellX.Add(x);
            _cellY.Add(y);
            queue.Add(_cellX.Count - 1);
          }
        }
      }

      return found;
    }

    private static float _minX, _minY, _maxX, _maxY;
    private static bool _bounds;

    private static bool Walkable(float x, float y, int cliff)
    {
      if (!_bounds)
      {
        _bounds = true;
        var b = GetWorldBounds();
        _minX = GetRectMinX(b) + 256f;
        _maxX = GetRectMaxX(b) - 256f;
        _minY = GetRectMinY(b) + 256f;
        _maxY = GetRectMaxY(b) - 256f;
        RemoveRect(b);
      }

      return x > _minX && x < _maxX && y > _minY && y < _maxY && !IsTerrainPathable(x, y, PATHING_TYPE_WALKABILITY)
             && GetTerrainCliffLevel(x, y) == cliff;
    }

    // centre of the enemy-player units near the HQ (the HQ itself if none)
    private static void Enemies(player p, float x, float y, out float cx, out float cy)
    {
      cx = 0f;
      cy = 0f;
      var n = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, Radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var o = GetOwningPlayer(u);
        if (Alive(u) && GetPlayerId(o) < 24 && IsPlayerEnemy(o, p) && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          cx += GetUnitX(u);
          cy += GetUnitY(u);
          n++;
        }
      }

      DestroyGroup(g);
      if (n == 0)
      {
        cx = x;
        cy = y;
        return;
      }

      cx /= n;
      cy /= n;
    }

    internal static void OnCommand()
    {
      var msg = GetEventPlayerChatString();
      if (msg == "-recall on")
      {
        On = true;
      }
      else if (msg == "-recall off")
      {
        On = false;
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 8, "bot HQ recall: " + (On ? "ON" : "OFF")
        + "  -- -recall on|off");
    }

    internal static void Lines(List<string> o)
    {
      o.Add("recall (0.91.0: " + I2S(MaxOwn) + " own + " + I2S(MaxAllies) + " allied max) " + (On ? "on" : "off")
            + ": calls " + I2S(Calls) + ", units moved " + I2S(Moved) + " (allies' " + I2S(Helped) + "), held now "
            + I2S(_hold.Count) + ", put back on the landing level " + I2S(Relanded) + "; last: " + Last);
    }
  }
}
