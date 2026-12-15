using System;
using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Sunfury.Quests;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Quelthalas
{
  // 0.84.0 (N73): Sunfury can only summon Kil'jaeden ("The Deceiver") while unconquered (free, not a vassal).
  // If Sunfury completes "The Deceiver", notify registered listeners (TemptationManager) so Legion's immovable
  // Argus Kil'jaeden disappears and Legion's temptation slot closes permanently.
  internal static class SunfuryKiljaedenGuard
  {
    private static readonly List<Action> KiljaedenSummonedCallbacks = new();
    private static readonly List<Faction> Hooked = new();

    internal static void OnKiljaedenSummoned(Action cb)
    {
      if (cb != null)
      {
        KiljaedenSummonedCallbacks.Add(cb);
      }
    }

    internal static void Setup()
    {
      FactionManager.FactionRegistered += OnFactionRegistered;
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("sunfury kil guard init", () =>
        {
          if (FactionManager.TryGetFactionByName("Sunfury", out var sf))
          {
            Attach(sf);
          }
        });
      });
    }

    private static void OnFactionRegistered(Faction faction)
    {
      if (faction != null && faction.Name == "Sunfury")
      {
        Attach(faction);
      }
    }

    private static void Attach(Faction sunfury)
    {
      if (Hooked.Contains(sunfury))
      {
        return;
      }

      Hooked.Add(sunfury);
      var quest = sunfury.GetAllQuests().Find(q => q is QuestSummonKil);
      if (quest == null)
      {
        return;
      }

      quest.AddObjective(new ObjectiveNotConquered(sunfury));
      sunfury.QuestProgressChanged += args =>
      {
        if (args.Quest == quest && quest.Progress == QuestProgress.Complete)
        {
          AiApi.LogPin("Sunfury summoned Kil'jaeden -> notifying Legion temptation slot");
          for (var i = 0; i < KiljaedenSummonedCallbacks.Count; i++)
          {
            KiljaedenSummonedCallbacks[i]();
          }
        }
      };
    }

    private sealed class ObjectiveNotConquered : Objective
    {
      private readonly Faction _faction;
      private AiRepeat _watch;

      internal ObjectiveNotConquered(Faction faction)
      {
        _faction = faction;
        SetDescription("Remain unconquered (not a vassal of another power)");
        Progress = QuestProgress.Complete;
      }

      public override void OnAdd(Faction faction)
      {
        _watch = AiApi.Every("sunfury kil vassal check", 2f, Tick);
      }

      private void Tick()
      {
        var p = _faction.Player;
        if (p == null)
        {
          _watch?.Stop();
          _watch = null;
          return;
        }

        var free = !Conquest.IsVassal(p);
        Progress = free ? QuestProgress.Complete : QuestProgress.Incomplete;
      }
    }
  }
}
