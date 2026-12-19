using System.Collections.Generic;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.53: the trigger of a fallback as a WL quest objective (was TimelineSystem.Check, 0.39.4): complete when ALL HQ
  // units are lost (dead or owned by someone else) after the faction held at least one. 0.62 (maintainer): it stays
  // complete -- retaking the HQ no longer takes the turning point away (Kul Tiras' fallback came and went, 0.60
  // playtest). Its ResearchId (the turning point's condition tech) unlocks the decision at the Hourglass.
  internal sealed class ObjectiveHqLost : Objective
  {
    private readonly int[] _types;
    private List<unit> _units;
    private bool _hadHq;

    private bool _lost;
    private readonly System.Func<player, bool>? _prerequisite;

    public ObjectiveHqLost(int[] types, string text, System.Func<player, bool>? prerequisite = null)
    {
      _types = types;
      _prerequisite = prerequisite;
      SetDescription(text);
    }

    internal bool Armed => _units != null;

    // 0.88.0 (Item A): force fallback trigger when a faction has 0 town halls and 0 CPs for 60 seconds.
    internal void ForceComplete()
    {
      _hadHq = true;
      _lost = true;
      if (Progress != QuestProgress.Complete)
      {
        Progress = QuestProgress.Complete;
      }
    }

    // 0.39.4: whole-map scan for HQ units (supports shared map-unit index to avoid 15x full scans + rect leaks at t=62s)
    internal void Arm(Dictionary<int, List<unit>> byType = null)
    {
      _units = new List<unit>();
      if (_types.Length == 0)
      {
        return;
      }

      if (byType != null)
      {
        for (var i = 0; i < _types.Length; i++)
        {
          if (byType.TryGetValue(_types[i], out var found))
          {
            for (var k = 0; k < found.Count; k++)
            {
              _units.Add(found[k]);
            }
          }
        }
      }
      else
      {
        var g = CreateGroup();
        var bounds = GetWorldBounds();
        GroupEnumUnitsInRect(g, bounds, null);
        RemoveRect(bounds);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          var t = GetUnitTypeId(u);
          for (var i = 0; i < _types.Length; i++)
          {
            if (_types[i] == t)
            {
              _units.Add(u);
            }
          }
        }

        DestroyGroup(g);
      }

      // 0.73.0: hidden preplaced HQs too (GroupEnumUnitsInRect skips hidden units): Orgrimmar stays hidden until
      // the Orcish Horde builds it, so its fallback never armed and never fired when Orgrimmar fell
      for (var i = 0; i < _types.Length; i++)
      {
        if (!AllPreplacedWidgets.Units.TryGetAll(_types[i], out var pre))
        {
          continue;
        }

        for (var k = 0; k < pre.Count; k++)
        {
          if (!_units.Contains(pre[k]))
          {
            _units.Add(pre[k]);
          }
        }
      }
    }

    // returns +1 when the HQ was just lost, 0 otherwise
    internal int Poll()
    {
      if (_units == null || _units.Count == 0 || ProgressLocked || EligibleFactions.Count == 0)
      {
        return 0;
      }

      var p = EligibleFactions[0].Player;
      if (p == null)
      {
        return 0;
      }

      var held = 0;
      for (var i = 0; i < _units.Count; i++)
      {
        var u = _units[i];
        if (GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && GetOwningPlayer(u) == p)
        {
          held++;
        }
      }

      if (held > 0)
      {
        _hadHq = true;
      }
      else if (_hadHq)
      {
        _lost = true;
      }

      if (!_lost || Progress == QuestProgress.Complete || (_prerequisite != null && !_prerequisite(p)))
      {
        return 0; // never held -> not "lost"; or already lost
      }

      Progress = QuestProgress.Complete;
      return 1;
    }
  }
}
