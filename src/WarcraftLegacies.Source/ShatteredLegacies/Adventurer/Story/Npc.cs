using System;
using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story
{
  // 0.89.0: proximity & click trigger for Explorers' League NPCs. 0.89.2: buildings with a unit's model (as peasants they were
  // counted as idle workers) and a "Talk" button; Hint is its tooltip.
  // One repeating 0.5 s check across all registered NPCs; no per-NPC regions or triggers.
  internal sealed class Npc
  {
    internal string Id;
    internal string Name;
    internal unit Unit;
    internal float X;
    internal float Y;
    internal string LineKey;
    internal string Hint = "";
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

    internal static void Setup()
    {
      if (_tickTask != null || !AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      _tickTask = AiApi.Every("brann npcs", 0.5f, Tick);

      CommandButtons.OnClick(AdventurerConfig.TalkButtonId, 0, c => OnTalk(c.Building, c.Index));
      CommandButtons.OnSelected(c => OnSelected(c.Building));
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
      CommandButtons.Show(u, AdventurerConfig.TalkButtonId, true);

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
        // 0.89.5: Quest-giver NPCs display a golden '?' overhead (RandomObject.mdl), Brann-only (sync-safe empty path on others)
        var path = GetLocalPlayer() == AdventurerState.Owner
          ? "Objects\\RandomObject\\RandomObject.mdl"
          : "";
        npc.ExclamationFx = AddSpecialEffectTarget(path, npc.Unit, "overhead");
        BlzSetSpecialEffectScale(npc.ExclamationFx, 1.4f);
        BlzSetSpecialEffectColor(npc.ExclamationFx, 255, 220, 60);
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

      var hero = AdventurerUtil.ActiveUnit();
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

    private static Npc Find(unit u)
    {
      for (var i = 0; i < _all.Count; i++)
      {
        if (_all[i].Unit == u)
        {
          return _all[i];
        }
      }

      return null;
    }

    private static void OnSelected(unit u)
    {
      var npc = Find(u);
      if (npc != null)
      {
        CommandButtons.Text(AdventurerConfig.TalkButtonId, 0, "Talk to " + npc.Name,
          (npc.Hint == "" ? "" : npc.Hint + "|n|n") + "Bring Brann here first.", "");
      }
    }

    private static void OnTalk(unit u, int index)
    {
      var npc = Find(u);
      if (npc == null)
      {
        return;
      }

      if (!AdventurerUtil.HeroWithin(npc.X, npc.Y, ReachDist))
      {
        AdventurerUtil.PingForBrann(npc.X, npc.Y);
        Tell.NoteBrann("Brann has to stand beside " + npc.Name + ".");
        return;
      }

      npc.OnSelect?.Invoke();
      if (!string.IsNullOrEmpty(npc.LineKey))
      {
        Tell.PlayKey(AdventurerState.Owner, npc.LineKey);
      }
      else if (npc.OnSelect == null && !string.IsNullOrEmpty(npc.Hint))
      {
        Tell.NoteBrann(npc.Name + ": " + npc.Hint);
      }
    }
  }
}
