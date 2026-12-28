using System;
using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story
{
  // 0.89.0: proximity & click trigger for Explorers' League NPCs (BRANN_PLAN.md 17.3).
  // One repeating 0.5 s check across all registered NPCs; no per-NPC regions or triggers.
  internal sealed class Npc
  {
    internal string Id;
    internal string Name;
    internal unit Unit;
    internal float X;
    internal float Y;
    internal string LineKey;
    internal bool Spoken;
    internal bool Inside;
    internal bool HasExclamation;
    internal effect ExclamationFx;
    internal Action OnReach;
    internal Action OnSelect;
  }

  internal static class NpcManager
  {
    private const float ReachDist = 300f;
    private const float LeaveDist = 600f;
    private static List<Npc> _all = new();
    private static AiRepeat _tickTask;
    private static trigger _selectTrig;

    internal static void Setup()
    {
      if (_tickTask != null || !AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      _tickTask = AiApi.Every("brann npcs", 0.5f, Tick);

      _selectTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_selectTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SELECTED, null);
      TriggerAddAction(_selectTrig, () => AiApi.Safe("brann npc select", OnSelected));
    }

    internal static Npc Spawn(string id, string name, int unitTypeId, float x, float y, string lineKey,
      bool exclamation, Action onReach, Action onSelect)
    {
      if (!AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return null;
      }

      var u = CreateUnit(AdventurerState.Owner, unitTypeId, x, y, 270f);
      BlzSetUnitName(u, name);
      SetUnitInvulnerable(u, true);

      var npc = new Npc
      {
        Id = id,
        Name = name,
        Unit = u,
        X = x,
        Y = y,
        LineKey = lineKey,
        HasExclamation = exclamation,
        OnReach = onReach,
        OnSelect = onSelect
      };

      if (exclamation)
      {
        ShowExclamation(npc, true);
      }

      _all.Add(npc);
      return npc;
    }

    internal static void ShowExclamation(Npc npc, bool on)
    {
      if (npc == null)
      {
        return;
      }

      if (npc.ExclamationFx != null)
      {
        DestroyEffect(npc.ExclamationFx);
        npc.ExclamationFx = null;
      }

      npc.HasExclamation = on;
      if (on && npc.Unit != null && GetUnitTypeId(npc.Unit) != 0)
      {
        // Visible only for Brann's player (sync-safe: effect created on all clients, empty path for others)
        var path = GetLocalPlayer() == AdventurerState.Owner
          ? "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl"
          : "";
        npc.ExclamationFx = AddSpecialEffectTarget(path, npc.Unit, "overhead");
      }
    }

    internal static void Remove(Npc npc)
    {
      if (npc == null)
      {
        return;
      }

      if (npc.ExclamationFx != null)
      {
        DestroyEffect(npc.ExclamationFx);
        npc.ExclamationFx = null;
      }

      if (npc.Unit != null && GetUnitTypeId(npc.Unit) != 0)
      {
        RemoveUnit(npc.Unit);
      }

      _all.Remove(npc);
    }

    internal static void ClearAll()
    {
      _tickTask?.Stop();
      _tickTask = null;
      for (var i = 0; i < _all.Count; i++)
      {
        var npc = _all[i];
        if (npc.ExclamationFx != null)
        {
          DestroyEffect(npc.ExclamationFx);
          npc.ExclamationFx = null;
        }

        if (npc.Unit != null && GetUnitTypeId(npc.Unit) != 0)
        {
          RemoveUnit(npc.Unit);
        }
      }

      _all.Clear();
    }

    private static void Tick()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      for (var i = 0; i < _all.Count; i++)
      {
        var npc = _all[i];
        if (npc.Unit == null || GetUnitTypeId(npc.Unit) == 0 || IsUnitHidden(npc.Unit))
        {
          continue;
        }

        var d2 = AdventurerUtil.DistSq(hx, hy, npc.X, npc.Y);
        if (!npc.Inside && d2 <= ReachDist * ReachDist)
        {
          npc.Inside = true;
          if (!npc.Spoken && !string.IsNullOrEmpty(npc.LineKey))
          {
            npc.Spoken = true;
            ShowExclamation(npc, false);
            Tell.PlayKey(AdventurerState.Owner, npc.LineKey);
          }

          npc.OnReach?.Invoke();
        }
        else if (npc.Inside && d2 >= LeaveDist * LeaveDist)
        {
          npc.Inside = false;
        }
      }
    }

    private static void OnSelected()
    {
      var u = GetTriggerUnit();
      var hero = AdventurerState.Hero;
      if (u == null || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      for (var i = 0; i < _all.Count; i++)
      {
        var npc = _all[i];
        if (npc.Unit != u)
        {
          continue;
        }

        if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), npc.X, npc.Y) <= ReachDist * ReachDist)
        {
          if (npc.OnSelect != null)
          {
            npc.OnSelect();
          }
          else if (!string.IsNullOrEmpty(npc.LineKey))
          {
            Tell.PlayKey(AdventurerState.Owner, npc.LineKey);
          }
        }

        return;
      }
    }
  }
}
