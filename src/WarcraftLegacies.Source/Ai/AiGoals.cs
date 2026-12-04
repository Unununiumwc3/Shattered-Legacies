using System.Collections.Generic;

namespace WarcraftLegacies.Source.Ai
{
  // Composable strategic goal kinds for AiApi.SetPointGoal / SetUnitGoal / SetCpGoal.
  public static class AiGoalKind
  {
    public const int AttackPoint = 1;
    public const int CaptureCp = 2;
    public const int KillUnit = 3;
    public const int DefendPoint = 4;
    public const int HoldPoint = 5;
  }

  // Standard priority tiers for scripted movement goals.
  // Escort / Defense sit between High (65) and Critical (90).
  public static class AiGoalPriority
  {
    public const int Low = 20;
    public const int Normal = 40;
    public const int High = 65;
    public const int Critical = 90;
  }

  internal sealed class AiGoal
  {
    internal string Key;
    internal int Kind;
    internal int Priority;
    internal float X;
    internal float Y;
    internal unit TargetUnit;
    internal float Radius;
    internal float ExpiresAt;
    internal bool WholeArmy;
    internal bool CompleteOnArrive;
  }

  // Unified strategic movement goal store per bot player.
  // Fork quests/events/factions declare goals through AiApi without editing AiRoutes or AiCombat.
  // Goals automatically route through AiRouteChains, AiPortals and AiFerries, expire on TTL or
  // completion (target dead, CP captured, or arrival), and appear in -dump.
  internal static class AiGoals
  {
    private static readonly List<AiGoal>[] _byPlayer = new List<AiGoal>[24];
    internal static int GoalsSet;
    internal static int GoalsCompleted;

    internal static void SetPoint(player p, string key, int kind, float x, float y, int priority,
      float durationSec, float radius, bool wholeArmy, bool completeOnArrive)
    {
      if (p == null || string.IsNullOrEmpty(key))
      {
        return;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24)
      {
        return;
      }

      var goal = FindOrCreate(pid, key);
      goal.Kind = kind;
      goal.Priority = priority;
      goal.X = x;
      goal.Y = y;
      goal.TargetUnit = null;
      goal.Radius = radius > 64f ? radius : 600f;
      goal.ExpiresAt = durationSec > 0f ? SimpleBot.Clock + durationSec : 0f;
      goal.WholeArmy = wholeArmy;
      goal.CompleteOnArrive = completeOnArrive;
      GoalsSet++;
      SimpleBot.Log("P" + I2S(pid) + " " + SimpleBot.FacName(p) + ": goal set '" + key + "' (" + KindName(kind)
                    + " prio=" + I2S(priority) + " @" + I2S(R2I(x)) + "," + I2S(R2I(y)) + ")");
    }

    internal static void SetUnit(player p, string key, int kind, unit target, int priority,
      float durationSec, bool wholeArmy)
    {
      if (p == null || string.IsNullOrEmpty(key) || target == null || GetUnitTypeId(target) == 0)
      {
        return;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24)
      {
        return;
      }

      var goal = FindOrCreate(pid, key);
      goal.Kind = kind;
      goal.Priority = priority;
      goal.X = GetUnitX(target);
      goal.Y = GetUnitY(target);
      goal.TargetUnit = target;
      goal.Radius = 600f;
      goal.ExpiresAt = durationSec > 0f ? SimpleBot.Clock + durationSec : 0f;
      goal.WholeArmy = wholeArmy;
      goal.CompleteOnArrive = false;
      GoalsSet++;
      SimpleBot.Log("P" + I2S(pid) + " " + SimpleBot.FacName(p) + ": goal set '" + key + "' (" + KindName(kind)
                    + " prio=" + I2S(priority) + " unit=" + GetUnitName(target) + ")");
    }

    internal static void Clear(player p, string key)
    {
      if (p == null || string.IsNullOrEmpty(key))
      {
        return;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24 || _byPlayer[pid] == null)
      {
        return;
      }

      var list = _byPlayer[pid];
      for (var i = list.Count - 1; i >= 0; i--)
      {
        if (list[i].Key == key)
        {
          list.RemoveAt(i);
        }
      }
    }

    internal static void ClearAll(player p)
    {
      if (p == null)
      {
        return;
      }

      var pid = GetPlayerId(p);
      if (pid >= 0 && pid < 24 && _byPlayer[pid] != null)
      {
        _byPlayer[pid].Clear();
      }
    }

    internal static bool Has(player p, string key)
    {
      if (p == null || string.IsNullOrEmpty(key))
      {
        return false;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24 || _byPlayer[pid] == null)
      {
        return false;
      }

      var list = _byPlayer[pid];
      for (var i = 0; i < list.Count; i++)
      {
        if (list[i].Key == key)
        {
          return true;
        }
      }

      return false;
    }

    // Prunes expired/completed goals and returns the highest-priority valid goal >= minPriority (or null).
    internal static AiGoal Resolve(player p, int pid, float armyX, float armyY, int minPriority)
    {
      if (pid < 0 || pid >= 24)
      {
        return null;
      }

      var list = _byPlayer[pid];
      if (list == null || list.Count == 0)
      {
        return null;
      }

      var now = SimpleBot.Clock;
      AiGoal best = null;
      for (var i = list.Count - 1; i >= 0; i--)
      {
        var g = list[i];
        if (!IsStillValid(p, g, now, armyX, armyY))
        {
          list.RemoveAt(i);
          GoalsCompleted++;
          continue;
        }

        if (g.Priority >= minPriority && (best == null || g.Priority > best.Priority))
        {
          best = g;
        }
      }

      return best;
    }

    internal static void Coords(AiGoal g, out float x, out float y)
    {
      if (g.TargetUnit != null && GetUnitTypeId(g.TargetUnit) != 0)
      {
        x = GetUnitX(g.TargetUnit);
        y = GetUnitY(g.TargetUnit);
        return;
      }

      x = g.X;
      y = g.Y;
    }

    internal static string KindName(int kind)
    {
      if (kind == AiGoalKind.AttackPoint) return "attack";
      if (kind == AiGoalKind.CaptureCp) return "capture-cp";
      if (kind == AiGoalKind.KillUnit) return "kill";
      if (kind == AiGoalKind.DefendPoint) return "defend";
      if (kind == AiGoalKind.HoldPoint) return "hold";
      return "goal";
    }

    internal static string ActiveSummary(int pid)
    {
      if (pid < 0 || pid >= 24 || _byPlayer[pid] == null || _byPlayer[pid].Count == 0)
      {
        return "";
      }

      var list = _byPlayer[pid];
      var best = list[0];
      for (var i = 1; i < list.Count; i++)
      {
        if (list[i].Priority > best.Priority)
        {
          best = list[i];
        }
      }

      Coords(best, out var gx, out var gy);
      return best.Key + ":" + KindName(best.Kind) + "(p" + I2S(best.Priority) + " @" + I2S(R2I(gx)) + "," + I2S(R2I(gy)) + ")";
    }

    internal static void Lines(List<string> o)
    {
      o.Add("## GOALS (scripted movement goals via AiApi: set=" + I2S(GoalsSet) + ", done=" + I2S(GoalsCompleted) + ")");
      var any = false;
      for (var pid = 0; pid < 24; pid++)
      {
        var list = _byPlayer[pid];
        if (list == null || list.Count == 0)
        {
          continue;
        }

        any = true;
        for (var i = 0; i < list.Count; i++)
        {
          var g = list[i];
          Coords(g, out var gx, out var gy);
          var ttl = g.ExpiresAt > 0f ? " ttl=" + I2S(R2I(g.ExpiresAt - SimpleBot.Clock)) + "s" : "";
          o.Add("  P" + I2S(pid) + " " + SimpleBot.FacName(Player(pid)) + ": '" + g.Key + "' " + KindName(g.Kind)
                + " prio=" + I2S(g.Priority) + (g.WholeArmy ? " whole" : " group")
                + " @" + I2S(R2I(gx)) + "," + I2S(R2I(gy)) + ttl);
        }
      }

      if (!any)
      {
        o.Add("(none active)");
      }
    }

    private static AiGoal FindOrCreate(int pid, string key)
    {
      var list = _byPlayer[pid];
      if (list == null)
      {
        list = new List<AiGoal>();
        _byPlayer[pid] = list;
      }

      for (var i = 0; i < list.Count; i++)
      {
        if (list[i].Key == key)
        {
          return list[i];
        }
      }

      var g = new AiGoal { Key = key };
      list.Add(g);
      return g;
    }

    private static bool IsStillValid(player p, AiGoal g, float now, float armyX, float armyY)
    {
      if (g.ExpiresAt > 0f && now >= g.ExpiresAt)
      {
        return false;
      }

      if (g.TargetUnit != null)
      {
        if (GetUnitTypeId(g.TargetUnit) == 0 || GetUnitState(g.TargetUnit, UNIT_STATE_LIFE) <= 0.405f)
        {
          return false;
        }

        if (g.Kind == AiGoalKind.CaptureCp)
        {
          var owner = GetOwningPlayer(g.TargetUnit);
          if (owner == p || (GetPlayerId(owner) < 24 && IsPlayerAlly(p, owner)))
          {
            return false; // CP already captured by us or an ally
          }

          if (SimpleBot.IsUncapturable(g.TargetUnit))
          {
            return false;
          }
        }
      }

      if (g.CompleteOnArrive)
      {
        Coords(g, out var gx, out var gy);
        var dx = armyX - gx;
        var dy = armyY - gy;
        if (dx * dx + dy * dy <= g.Radius * g.Radius)
        {
          return false;
        }
      }

      return true;
    }
  }
}
