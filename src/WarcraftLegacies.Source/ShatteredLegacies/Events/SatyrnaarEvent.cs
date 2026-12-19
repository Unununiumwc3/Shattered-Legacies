using MacroTools.ControlPoints;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N18 & N27): Satyrnaar stronghold in Ashenvale (0.83.1: -14360, 7088).
  /// Stands Neutral Passive & invulnerable from map start; becomes destructible once claimed by the Burning Legion
  /// (QuestWhispersOfXavius) or -- ONLY after the Legion has used its Draenei fallback (2026-12-12 decision) -- by
  /// the Black Empire (QuestXaviusNewMaster).
  /// </summary>
  internal static class SatyrnaarEvent
  {
    // 0.83.1 (maintainer): against the hill and the tree line north of the glade (was -14200, 6600 in the open);
    // the 256 x 256 footprint is walkable and clear of the trees (CreateUnit would push it off), the cliff ~190 away
    internal const float SatyrX = -14360f;
    internal const float SatyrY = 7088f;
    // 0.88.0 (Item J): verified area192 walkable open glade south-east of Satyrnaar, clear of west cliff and east trees
    internal const float SpawnX = -14144f;
    internal const float SpawnY = 6848f;

    private static unit _building;
    private static bool _claimed;
    private static bool _ownedBySatyrs;
    private static bool _blackEmpireOffered;
    private static QuestData _legionQuest;
    private static QuestData _blackEmpireQuest;
    private static player _lastSeatHolder;
    private static readonly System.Collections.Generic.HashSet<Faction> GrantedLimits = new();

    internal static bool Claimed => _claimed;
    internal static unit Building => _building;

    internal static void HandToSatyrs(player satyrPlayer)
    {
      _ownedBySatyrs = true;
      _claimed = true;
      if (_building != null && GetUnitTypeId(_building) != 0)
      {
        SetUnitInvulnerable(_building, true);
        SetUnitOwner(_building, satyrPlayer, true);
        IssuePointOrder(_building, "setrally", SpawnX, SpawnY);
      }
    }

    internal static void Setup()
    {
      _building = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0830.Satyrnaar, SatyrX, SatyrY, 270f);
      SetUnitInvulnerable(_building, true); // 0.84.0 (N61): permanently indestructible
      // 0.83.1 / 0.88.0: teleport & trained-unit safety nudge into the open glade away from cliff & trees
      AiApi.SetSummonedTeleporterTarget(SpawnX, SpawnY);
      var trainNudge = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(trainNudge, Player(i), EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      }

      TriggerAddAction(trainNudge, () =>
      {
        if (GetTriggerUnit() != _building)
        {
          return;
        }

        var trained = GetTrainedUnit();
        if (trained != null && !IsUnitType(trained, UNIT_TYPE_STRUCTURE))
        {
          SetUnitPosition(trained, SpawnX + GetRandomReal(-96f, 96f), SpawnY + GetRandomReal(-96f, 96f));
        }
      });

      // 0.84.0 (N61): Satyrnaar belongs to whoever holds the CP in front of it (until the Satyrs fallback arrives).
      AiApi.Every("satyrnaar seat", 2f, SyncSeatOwner);

      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("satyrnaar setup", () =>
        {
          if (FactionManager.TryGetFactionByName("Legion", out var legion))
          {
            _legionQuest = legion.AddQuest(new QuestWhispersOfXavius());
          }
        });
      });

      // Black Empire can claim Satyrnaar ONLY after the Legion has used its Draenei fallback ("The Exodar")
      AiRepeat watch = null;
      watch = AiApi.Every("satyrnaar black empire watch", 5f, () =>
      {
        if (_claimed || _ownedBySatyrs || _blackEmpireOffered || _building == null || GetUnitTypeId(_building) == 0)
        {
          watch.Stop();
          return;
        }

        if (FactionManager.TryGetFactionByName("The Exodar", out _))
        {
          _blackEmpireOffered = true;
          watch.Stop();
          if (FactionManager.TryGetFactionByName("Black Empire", out var be))
          {
            _blackEmpireQuest = be.AddQuest(new QuestXaviusNewMaster());
            if (be.Player != null)
            {
              DisplayTimedTextToPlayer(be.Player, 0, 0, 18f,
                "|cffff66ccThe Burning Legion has fallen!|r In Ashenvale, Lord Xavius turns his whispers toward the Black Empire -- Satyrnaar awaits a new master.");
            }

            AiApi.LogPin("Satyrnaar: Legion used Draenei fallback -> QuestXaviusNewMaster unlocked for Black Empire");
          }
        }
      });
    }

    internal static bool HasHeroInSatyrCamp(player p)
    {
      if (p == null)
      {
        return false;
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, SatyrX, SatyrY, 900f, null);
      var ok = false;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitIllusion(u)
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          ok = true;
          break;
        }
      }

      DestroyGroup(g);
      return ok;
    }

    internal static bool HoldsKalimdorCp(player p)
    {
      if (p == null)
      {
        return false;
      }

      foreach (var cp in ControlPointManager.Instance.GetAllControlPoints())
      {
        var u = cp.Unit;
        if (u == null || GetOwningPlayer(u) != p)
        {
          continue;
        }

        if (AiApi.Landmass(GetUnitX(u), GetUnitY(u)) == 1)
        {
          return true;
        }
      }

      return false;
    }

    internal static void Claim(Faction winner)
    {
      if (_claimed || winner == null || winner.Player == null)
      {
        return;
      }

      if (_building == null || GetUnitTypeId(_building) == 0 || GetUnitState(_building, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      _claimed = true;
      var p = winner.Player;

      // Hand Satyrnaar over while keeping it permanently invulnerable (0.84.0 N61)
      SetUnitInvulnerable(_building, true);
      SetUnitOwner(_building, p, true);
      IssuePointOrder(_building, "setrally", SpawnX, SpawnY);
      GrantSatyrLimits(winner);

      // Spawn Lord Xavius & an opening warband in the open glade away from hill and trees (0.88.0)
      var xav = CreateUnit(p, Objects088.Xavius, SpawnX, SpawnY, 270f);
      DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Undead\\DarkSummoning\\DarkSummonTarget.mdl", xav, "origin"));
      CreateUnit(p, Objects0830.SatyrHellcaller, SpawnX - 110f, SpawnY, 270f);
      CreateUnit(p, Objects0830.SatyrShadowmancer, SpawnX + 110f, SpawnY, 270f);
      CreateUnit(p, Objects0830.SatyrTrickster, SpawnX - 80f, SpawnY - 110f, 270f);
      CreateUnit(p, Objects0830.SatyrShadowdancer, SpawnX + 80f, SpawnY - 110f, 270f);

      AiApi.InvalidateRecallCache(p);
      // 0.85.5 (maintainer's screenshot: the Legion's whole army at Borean Tundra's shore): the order went to the
      // whole army wherever it stood -- from the Eastern Kingdoms the only way to Nordrassil is the Northrend ship,
      // which refuses an enemy pier, so the army waited at the shore for good. Now only while the Legion already has
      // an army on Kalimdor (landmass 1), and for 10 minutes.
      if (winner.Name == "Legion" && AiApi.IsBot(p) && UnitsOnKalimdor(p) >= MinKalimdorArmy)
      {
        AiApi.SetCpGoal(p, "legion-nordrassil", UNIT_N01P_NORDRASSIL, AiApi.PriorityHigh, 600f, wholeArmy: true);
      }

      if (_legionQuest != null && _legionQuest.Progress == QuestProgress.Incomplete && winner.Name != "Legion")
      {
        _legionQuest.Progress = QuestProgress.Failed;
      }

      if (_blackEmpireQuest != null && _blackEmpireQuest.Progress == QuestProgress.Incomplete && winner.Name != "Black Empire")
      {
        _blackEmpireQuest.Progress = QuestProgress.Failed;
      }

      PingMinimap(SatyrX, SatyrY, 5f);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cffff55ccSatyrnaar answers to " + winner.Name + "!|r Lord Xavius and the satyrs of Ashenvale march on Kalimdor.");
      }

      AiApi.LogPin("Satyrnaar claimed by " + winner.Name + " (P" + I2S(GetPlayerId(p)) + ")");
    }

    private const int MinKalimdorArmy = 12;
    private const int Kalimdor = 1;   // AiGeography: landmass 1 ('B')

    private static int UnitsOnKalimdor(player p)
    {
      var n = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsUnitType(u, UNIT_TYPE_STRUCTURE) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
            && AiApi.Landmass(GetUnitX(u), GetUnitY(u)) == Kalimdor)
        {
          n++;
        }
      }

      DestroyGroup(g);
      return n;
    }

    private static void GrantSatyrLimits(Faction fac)
    {
      if (fac == null || !GrantedLimits.Add(fac))
      {
        return;
      }

      fac.ModObjectLimit(Objects0830.SatyrTrickster, 12);
      fac.ModObjectLimit(Objects0830.SatyrShadowdancer, 12);
      fac.ModObjectLimit(Objects0830.SatyrSoulstealer, 8);
      fac.ModObjectLimit(Objects0830.SatyrHellcaller, 6);
      fac.ModObjectLimit(Objects0830.SatyrShadowmancer, 6);
      fac.ModObjectLimit(Objects088.Xavius, 1);
    }

    private static void SyncSeatOwner()
    {
      if (_ownedBySatyrs || _building == null || GetUnitTypeId(_building) == 0)
      {
        return;
      }

      var cp = AiApi.SafeCp(Timelines.Factions.Satyrs.SatyrConfig.SeatCp);
      if (cp == null || cp.Unit == null)
      {
        return;
      }

      var holder = GetOwningPlayer(cp.Unit);
      if (holder == _lastSeatHolder || holder == null || GetPlayerId(holder) >= 24)
      {
        return;
      }

      _lastSeatHolder = holder;
      SetUnitInvulnerable(_building, true);
      SetUnitOwner(_building, holder, true);
      var fac = MacroTools.Extensions.PlayerExtensions.GetPlayerData(holder).Faction;
      if (fac != null && (fac.Name == "Legion" || fac.Name == "Black Empire"))
      {
        GrantSatyrLimits(fac);
      }
    }
  }
}
