using MacroTools.ControlPoints;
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

    private static readonly int AvulId = FourCC("Avul");
    private static unit _building;
    private static bool _claimed;
    private static bool _blackEmpireOffered;
    private static QuestData _legionQuest;
    private static QuestData _blackEmpireQuest;

    internal static bool Claimed => _claimed;
    internal static unit Building => _building;

    internal static void Setup()
    {
      _building = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0830.Satyrnaar, SatyrX, SatyrY, 270f);
      SetUnitInvulnerable(_building, true);
      // 0.83.1 (maintainer): after the summon the Legion's north teleporter brings the bots here (not Northrend)
      AiApi.SetSummonedTeleporterTarget(SatyrX, SatyrY - 300f);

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

      // 2026-12-12 decision: Black Empire can claim Satyrnaar ONLY after the Legion has used its fallback ("Draenei")
      AiRepeat watch = null;
      watch = AiApi.Every("satyrnaar black empire watch", 5f, () =>
      {
        if (_claimed || _blackEmpireOffered || _building == null || GetUnitTypeId(_building) == 0
            || GetUnitState(_building, UNIT_STATE_LIFE) <= 0.405f)
        {
          watch.Stop();
          return;
        }

        if (FactionManager.TryGetFactionByName("Draenei", out _))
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

      // Hand Satyrnaar over and make it destructible from now on
      UnitRemoveAbility(_building, AvulId);
      SetUnitInvulnerable(_building, false);
      SetUnitOwner(_building, p, true);

      // Grant Satyr & Xavius demi-hero limits (worker u00D or n0B5 is already in each faction's own limits!)
      winner.ModObjectLimit(Objects0830.SatyrTrickster, 12);
      winner.ModObjectLimit(Objects0830.SatyrShadowdancer, 12);
      winner.ModObjectLimit(Objects0830.SatyrSoulstealer, 8);
      winner.ModObjectLimit(Objects0830.SatyrHellcaller, 6);
      winner.ModObjectLimit(Objects0830.SatyrShadowmancer, 6);
      winner.ModObjectLimit(Objects088.Xavius, 1);

      // Spawn Lord Xavius & an opening warband beside Satyrnaar
      var xav = CreateUnit(p, Objects088.Xavius, SatyrX, SatyrY - 240f, 270f);
      DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Undead\\DarkSummoning\\DarkSummonTarget.mdl", xav, "origin"));
      CreateUnit(p, Objects0830.SatyrHellcaller, SatyrX - 180f, SatyrY - 240f, 270f);
      CreateUnit(p, Objects0830.SatyrShadowmancer, SatyrX + 180f, SatyrY - 240f, 270f);
      CreateUnit(p, Objects0830.SatyrTrickster, SatyrX - 120f, SatyrY - 340f, 270f);
      CreateUnit(p, Objects0830.SatyrShadowdancer, SatyrX + 120f, SatyrY - 340f, 270f);

      AiApi.InvalidateRecallCache(p);
      if (winner.Name == "Legion" && AiApi.IsBot(p))
      {
        AiApi.SetCpGoal(p, "legion-nordrassil", UNIT_N01P_NORDRASSIL, AiApi.PriorityHigh, wholeArmy: true);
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
  }
}
