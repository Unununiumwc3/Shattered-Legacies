using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Dalaran;
using WarcraftLegacies.Source.Factions.Dalaran.Quests;
using WarcraftLegacies.Source.Factions.Druids;
using WarcraftLegacies.Source.Factions.OrcishHorde;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dalaran
{
  // 0.82.0 / 0.88.0 / 0.88.1: Dalaran soft fallback to Theramore when the Violet Citadel falls.
  // - Soft fallback: Dalaran keeps its current team (never joins Dalaran's destroyer!), renames to "Theramore" once
  //   Dalaran falls, and synchronously registers Jaina's Sanctum (h010) / Theramore Isle as its conquerable seat so
  //   it only changes team if Theramore Isle is captured.
  // - 0.88.1: Unconquered Theramore gets ONE mutually exclusive diplomatic choice on the Hourglass:
  //     * "Hyjal Coalition" (RZau): leave Alliance and join good Druids' team (Battle of Mount Hyjal).
  //     * "Pact of Theramore" (RZaw): leave Alliance and join good Orcs' team (Kalimdor defense).
  //   Picking either locks the other permanently so Theramore never joins 2 teams and Horde + Night Elves never merge.
  internal static class DalaranFallback
  {
    private const float WorkerCheckRadius = 1500f;
    private const int StarterFarmers = 1;

    private static bool _prepared;
    private static bool _jainaPermaDead;
    private static bool _renamed;
    private static bool _pivotNotified;
    private static bool _pivotUsed;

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
        var rid = GetResearched();
        if (rid == HourglassData.HyjalCoalition && !_pivotUsed)
        {
          var p = GetTriggerPlayer();
          AiApi.Safe("hyjal coalition", () => JoinHyjalCoalition(p));
        }
        else if (rid == HourglassData.PactOfTheramore && !_pivotUsed)
        {
          var p = GetTriggerPlayer();
          AiApi.Safe("pact of theramore", () => JoinPactOfTheramore(p));
        }
      });

      AiApi.Every("theramore diplomacy", 5f, TickDiplomacy);
    }

    internal static bool AlreadyEvacuated(player p)
    {
      var fac = p?.GetPlayerData().Faction;
      var q = fac?.GetQuestByType<QuestTheramore>();
      return q != null && q.Progress == QuestProgress.Complete;
    }

    private static void RenameToTheramore(player p, Faction fac)
    {
      if (_renamed || p == null || fac == null)
      {
        return;
      }

      _renamed = true;
      fac.Name = "Theramore";
      SwapFaction.NameSlot(p, fac);
      AiApi.LogPin("Dalaran renamed -> Theramore (P" + I2S(GetPlayerId(p)) + ")");
    }

    internal static void Run(player p, TurningPointDef def)
    {
      var fac = p.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      var theramoreQuest = fac.GetQuestByType<QuestTheramore>();
      if (theramoreQuest != null && theramoreQuest.Progress != QuestProgress.Complete)
      {
        theramoreQuest.RescueForFallback(p);
      }

      // 0.88.1 / 0.88.2: Claim Theramore Isle CP (general fallback starting-CP rule), register Jaina's Sanctum
      // synchronously BEFORE FactionSurvival can tick, and rename Dalaran -> Theramore.
      StartCps.Force(p, WarcraftLegacies.Source.ShatteredLegacies.Dungeons.DungeonObjects.TheramoreIsle);
      TheramoreJaina.RegisterNow(p);
      RenameToTheramore(p, fac);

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
      TickDiplomacy();
    }

    private static bool VioletCitadelLost(player p)
    {
      var vc = AllLegends.Dalaran.Dalaran?.Unit;
      return vc == null || GetUnitTypeId(vc) == 0 || GetUnitState(vc, UNIT_STATE_LIFE) <= 0.405f
             || GetOwningPlayer(vc) != p;
    }

    private static void TickDiplomacy()
    {
      if (!FactionManager.TryGetFactionByType<DalaranFaction>(out var dalaran) || dalaran.Player == null)
      {
        return;
      }

      var p = dalaran.Player;
      var inTheramore = AlreadyEvacuated(p);
      if (inTheramore)
      {
        TheramoreJaina.RegisterNow(p);
        if (!_renamed && VioletCitadelLost(p))
        {
          RenameToTheramore(p, dalaran);
        }
      }

      if (_pivotUsed)
      {
        SetPlayerTechMaxAllowed(p, HourglassData.HyjalCoalition, 0);
        SetPlayerTechMaxAllowed(p, HourglassData.PactOfTheramore, 0);
        return;
      }

      var freeTheramore = inTheramore && !Conquest.IsVassal(p);

      // 1. Hyjal Coalition: Druids still active, still good (!Alignment.IsEvil), and on a different team
      var druidsElig = false;
      if (freeTheramore && FactionManager.TryGetFactionByType<DruidsFaction>(out var druids)
          && druids.Player != null && druids.ScoreStatus != ScoreStatus.Defeated)
      {
        var dp = druids.Player;
        var dTeam = dp.GetPlayerData().Team;
        druidsElig = dTeam != null && !Alignment.IsEvil(dp) && p.GetPlayerData().Team != dTeam;
      }

      // 2. Pact of Theramore: Orcish Horde still active, still good (!Alignment.IsEvil), and on a different team
      var orcsElig = false;
      if (freeTheramore && FactionManager.TryGetFactionByType<OrcishHordeFaction>(out var orcs)
          && orcs.Player != null && orcs.ScoreStatus != ScoreStatus.Defeated)
      {
        var op = orcs.Player;
        var oTeam = op.GetPlayerData().Team;
        orcsElig = oTeam != null && !Alignment.IsEvil(op) && p.GetPlayerData().Team != oTeam;
      }

      SetPlayerTechMaxAllowed(p, HourglassData.HyjalCoalition, druidsElig ? 1 : 0);
      SetPlayerTechMaxAllowed(p, HourglassData.PactOfTheramore, orcsElig ? 1 : 0);

      if (druidsElig && GetPlayerTechCount(p, HourglassData.HyjalCoalitionCond, true) == 0)
      {
        SetPlayerTechResearched(p, HourglassData.HyjalCoalitionCond, 1);
      }

      if (orcsElig && GetPlayerTechCount(p, HourglassData.PactOfTheramoreCond, true) == 0)
      {
        SetPlayerTechResearched(p, HourglassData.PactOfTheramoreCond, 1);
      }

      if ((druidsElig || orcsElig) && !_pivotNotified)
      {
        _pivotNotified = true;
        DisplayTimedTextToPlayer(p, 0, 0, 18f,
          "|cff66ffccTheramore Diplomacy|r is open at your Hourglass of Fate: choose either |cffffcc00Hyjal Coalition|r (join Druids) or |cffffcc00Pact of Theramore|r (join good Orcs). Picking one locks the other.");
        AiApi.LogPin("Theramore diplomacy unlocked (druids=" + (druidsElig ? "1" : "0") + ", orcs=" + (orcsElig ? "1" : "0") + ")");
      }

      // Bot Theramore picks ONE option cleanly (unless -nohourglass): Hyjal Coalition once Legion arrives, or Pact of Theramore from Turn 15+
      if (AiApi.IsBot(p) && AiApi.ControlsHourglass(p))
      {
        var glass = Hourglass.Get(GetPlayerId(p));
        if (glass != null)
        {
          if (druidsElig && AiApi.LegionSummoned())
          {
            AiApi.FreeOrder(p, glass, HourglassData.HyjalCoalition);
          }
          else if (orcsElig && GameTimeManager.Turn >= 15)
          {
            AiApi.FreeOrder(p, glass, HourglassData.PactOfTheramore);
          }
        }
      }
    }

    private static void JoinHyjalCoalition(player p)
    {
      if (_pivotUsed || p == null || Conquest.IsVassal(p))
      {
        return;
      }

      if (!FactionManager.TryGetFactionByType<DruidsFaction>(out var druids)
          || druids.Player == null || druids.ScoreStatus == ScoreStatus.Defeated
          || Alignment.IsEvil(druids.Player))
      {
        return;
      }

      var druidsTeam = druids.Player.GetPlayerData().Team;
      if (druidsTeam == null)
      {
        return;
      }

      LockPivot(p, druidsTeam);
      RosterSwap.Announce(
        "|cff66ffccThe Hyjal Coalition forms!|r Leaving the northern alliances behind, Jaina Proudmoore rallies "
        + "Theramore alongside the Night Elves and Druids -- preparing for the Battle of Mount Hyjal against the Burning Legion!");
      AiApi.LogPin("Theramore joined Hyjal Coalition -> team " + druidsTeam.Name);
    }

    private static void JoinPactOfTheramore(player p)
    {
      if (_pivotUsed || p == null || Conquest.IsVassal(p))
      {
        return;
      }

      if (!FactionManager.TryGetFactionByType<OrcishHordeFaction>(out var orcs)
          || orcs.Player == null || orcs.ScoreStatus == ScoreStatus.Defeated
          || Alignment.IsEvil(orcs.Player))
      {
        return;
      }

      var orcTeam = orcs.Player.GetPlayerData().Team;
      if (orcTeam == null)
      {
        return;
      }

      LockPivot(p, orcTeam);
      RosterSwap.Announce(
        "|cff66ffccThe Pact of Theramore is sealed!|r Jaina Proudmoore sets aside the northern wars and binds "
        + "Theramore to Thrall's Horde to defend Kalimdor together.");
      AiApi.LogPin("Theramore joined Pact of Theramore -> team " + orcTeam.Name);
    }

    private static void LockPivot(player p, Team targetTeam)
    {
      _pivotUsed = true;
      SetPlayerTechMaxAllowed(p, HourglassData.HyjalCoalition, 0);
      SetPlayerTechMaxAllowed(p, HourglassData.PactOfTheramore, 0);
      p.GetPlayerData().SetTeam(targetTeam);
      SplitFaction.UnallyOutsideTeam(p);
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
