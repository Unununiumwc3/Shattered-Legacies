using MacroTools.Extensions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Dalaran.Quests;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dalaran
{
  // 0.82.0 (TODO C11 / I13): Dalaran soft fallback to Theramore when the Violet Citadel falls.
  // - Works even when Jaina is dead or untrained (WL's R0A7 required Jaina alive) and runs automatically for a bot.
  // - Soft fallback: Dalaran keeps its faction, team, tech and roster (roster price stays open in TODO.md as "later").
  // - Rescues Theramore via QuestTheramore.RescueForFallback so TheramoreJaina's CaptureSeat activates Jaina's Sanctum.
  // - Jaina (default): revived at Theramore if dead, spawned if never trained, moved if alive; skipped only if
  //   permanently dead.
  internal static class DalaranFallback
  {
    private const float WorkerCheckRadius = 1500f;
    private const int StarterFarmers = 1;

    private static bool _prepared;
    private static bool _jainaPermaDead;

    internal static void Prepare()
    {
      if (_prepared)
      {
        return;
      }

      _prepared = true;
      AllLegends.Dalaran.Jaina.Died += e =>
      {
        if (e.Permanent)
        {
          _jainaPermaDead = true;
        }
      };
    }

    internal static bool AlreadyEvacuated(player p)
    {
      var fac = p?.GetPlayerData().Faction;
      var q = fac?.GetQuestByType<QuestTheramore>();
      return q != null && q.Progress == QuestProgress.Complete;
    }

    internal static void Run(player p, TurningPointDef def)
    {
      var fac = p.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      var quest = fac.GetQuestByType<QuestTheramore>();
      if (quest != null)
      {
        if (quest.Progress == QuestProgress.Complete)
        {
          return;
        }

        quest.RescueForFallback(p);
      }

      var center = Regions.Theramore.Center;
      if (!_jainaPermaDead)
      {
        AllLegends.Dalaran.Jaina.ForceCreate(p, center, 270f);
      }

      if (!HasWorkerNear(p, center.X, center.Y))
      {
        for (var i = 0; i < StarterFarmers; i++)
        {
          CreateUnit(p, UNIT_H022_FARMER_DALARAN_WORKER, center.X + 120f * i, center.Y - 120f, 270f);
        }
      }

      p.RepositionCamera(center);
      AiApi.LogPin("Dalaran soft fallback -> Theramore (P" + I2S(GetPlayerId(p))
                   + ", jainaPermaDead=" + (_jainaPermaDead ? "1" : "0") + ")");
    }

    private static bool HasWorkerNear(player p, float x, float y)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, WorkerCheckRadius, null);
      var found = false;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && GetUnitTypeId(u) == UNIT_H022_FARMER_DALARAN_WORKER
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          found = true;
        }
      }

      DestroyGroup(g);
      return found;
    }
  }
}
