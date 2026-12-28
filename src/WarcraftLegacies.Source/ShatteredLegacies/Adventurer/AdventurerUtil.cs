using System;
using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: paired Hide/Show helper (BRANN_PLAN.md C.6 rule 7, LESSONS 32) and 0-s deferred callback helper (LESSONS 4).
  internal static class AdventurerUtil
  {
    private static HashSet<unit> _hidden = new();

    internal static void Hide(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      if (_hidden.Add(u))
      {
        PauseUnit(u, true);
        ShowUnit(u, false);
      }
    }

    internal static void Show(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      if (_hidden.Remove(u))
      {
        ShowUnit(u, true);
        PauseUnit(u, false);
      }
    }

    internal static bool IsHiddenByScript(unit u) => u != null && _hidden.Contains(u);

    internal static void ClearHiddenTracking() => _hidden.Clear();

    internal static void Defer(string name, Action run)
    {
      var t = CreateTimer();
      TimerStart(t, 0f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe(name, run);
      });
    }

    internal static void After(float seconds, string name, Action run)
    {
      var t = CreateTimer();
      TimerStart(t, seconds, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe(name, run);
      });
    }

    internal static float DistSq(float ax, float ay, float bx, float by)
    {
      var dx = ax - bx;
      var dy = ay - by;
      return dx * dx + dy * dy;
    }

    internal static bool IsAlive(unit u) =>
      u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;
  }
}
