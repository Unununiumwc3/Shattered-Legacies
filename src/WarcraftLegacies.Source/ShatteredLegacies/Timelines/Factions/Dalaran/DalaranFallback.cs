using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Dalaran.Quests;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dalaran
{
  // 0.82.0 / 0.88.0: Dalaran soft fallback to Theramore when the Violet Citadel falls.
  // - Soft fallback: Dalaran keeps its faction, team, tech and roster; only changes team via Conquest when Jaina's
  //   Sanctum (h010) is captured for the first time (Events/TheramoreJaina.cs).
  // - 0.88.0: Once in Theramore (unconquered) while the Druids still exist, Dalaran unlocks the "Hyjal Coalition"
  //   Hourglass decision (RZau/RZav), allowing them to leave North Alliance / Great Alliance and join the Druids'
  //   team with a Battle of Mount Hyjal announcement against the Burning Legion.
  internal static class DalaranFallback
  {
    private const float WorkerCheckRadius = 1500f;
    private const int StarterFarmers = 1;

    private static bool _prepared;
    private static bool _jainaPermaDead;
    private static bool _hyjalUnlockedNotified;
    private static bool _hyjalUsed;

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

      var trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(trig, Player(i), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(trig, () =>
      {
        if (GetResearched() == HourglassData.HyjalCoalition && !_hyjalUsed)
        {
          var p = GetTriggerPlayer();
          AiApi.Safe("hyjal coalition", () => JoinHyjalCoalition(p));
        }
      });

      AiApi.Every("hyjal coalition check", 5f, TickHyjalCoalition);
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

      var theramoreQuest = fac.GetQuestByType<QuestTheramore>();
      if (theramoreQuest != null)
      {
        if (theramoreQuest.Progress == QuestProgress.Complete)
        {
          return;
        }

        theramoreQuest.RescueForFallback(p);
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
      TickHyjalCoalition();
    }

    private static void TickHyjalCoalition()
    {
      if (_hyjalUsed)
      {
        return;
      }

      if (!FactionManager.TryGetFactionByName("Dalaran", out var dalaran) || dalaran.Player == null)
      {
        return;
      }

      var p = dalaran.Player;
      var inTheramore = AlreadyEvacuated(p);
      var druidsAlive = FactionManager.TryGetFactionByName("Druids", out var druids)
                        && druids.Player != null
                        && druids.ScoreStatus != ScoreStatus.Defeated
                        && druids.Player.GetPlayerData().Team != null;
      var druidsTeam = druidsAlive ? druids.Player.GetPlayerData().Team : null;
      var eligible = inTheramore
                     && druidsAlive
                     && !Conquest.IsVassal(p)
                     && p.GetPlayerData().Team != druidsTeam;

      SetPlayerTechMaxAllowed(p, HourglassData.HyjalCoalition, eligible ? 1 : 0);
      if (!eligible)
      {
        return;
      }

      if (GetPlayerTechCount(p, HourglassData.HyjalCoalitionCond, true) == 0)
      {
        SetPlayerTechResearched(p, HourglassData.HyjalCoalitionCond, 1);
      }

      if (!_hyjalUnlockedNotified)
      {
        _hyjalUnlockedNotified = true;
        DisplayTimedTextToPlayer(p, 0, 0, 20f,
          "|cff66ffccHyjal Coalition|r is available at your Hourglass of Fate: leave the Alliance and join the Druids to prepare for the Battle of Mount Hyjal!");
        AiApi.LogPin("Hyjal Coalition unlocked for Dalaran (Theramore)");
      }

      // Bot Dalaran joins the Hyjal Coalition once the Burning Legion arrives (unless -nohourglass)
      if (AiApi.IsBot(p) && AiApi.ControlsHourglass(p) && AiApi.LegionSummoned())
      {
        var glass = Hourglass.Get(GetPlayerId(p));
        if (glass != null)
        {
          AiApi.FreeOrder(p, glass, HourglassData.HyjalCoalition);
        }
      }
    }

    private static void JoinHyjalCoalition(player p)
    {
      if (_hyjalUsed || p == null || Conquest.IsVassal(p))
      {
        return;
      }

      if (!FactionManager.TryGetFactionByName("Druids", out var druids)
          || druids.Player == null
          || druids.ScoreStatus == ScoreStatus.Defeated)
      {
        return;
      }

      var druidsTeam = druids.Player.GetPlayerData().Team;
      if (druidsTeam == null)
      {
        return;
      }

      _hyjalUsed = true;
      SetPlayerTechMaxAllowed(p, HourglassData.HyjalCoalition, 0);
      p.GetPlayerData().SetTeam(druidsTeam);
      SplitFaction.UnallyOutsideTeam(p);

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 22f,
          "|cff66ffccThe Hyjal Coalition forms!|r Leaving the northern alliances behind, Jaina Proudmoore rallies "
          + "Theramore alongside the Night Elves and Druids -- preparing for the Battle of Mount Hyjal against the Burning Legion!");
      }

      AiApi.LogPin("Dalaran joined Hyjal Coalition -> team " + druidsTeam.Name);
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
