using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;

namespace WarcraftLegacies.Source.Ai
{
  // 0.83.0 (T2): Periodic game statistics over time (60s snapshots, rolling 10-min WLAI_stats_<min>m.txt flush).
  // Active only when -autodump is on or explicitly enabled with "-stats on". Zero impact in normal games.
  internal static class AiGameStats
  {
    private const float SnapshotEvery = 60f;
    private const int FlushEverySnaps = 10;

    internal static bool On;
    internal static player TargetPlayer;

    private static readonly int[] _killsUnits = new int[24];
    private static readonly int[] _killsHeroes = new int[24];
    private static readonly int[] _killsBuildings = new int[24];
    private static readonly int[] _lostUnits = new int[24];
    private static readonly int[] _lostHeroes = new int[24];
    private static readonly int[] _lostBuildings = new int[24];
    private static readonly int[] _built = new int[24];
    private static readonly int[] _researched = new int[24];
    private static readonly int[] _casts = new int[24];

    private static readonly List<string> _buf = new();
    private static int _snapsInBuf;
    private static int _lastOrders;
    private static float _lastOrdersAt;

    private static bool Active => On || AiDiag.AutoDumpFor != null;

    internal static void Setup()
    {
      var death = CreateTrigger();
      var build = CreateTrigger();
      var res = CreateTrigger();
      var cast = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        TriggerRegisterPlayerUnitEvent(death, p, EVENT_PLAYER_UNIT_DEATH, null);
        TriggerRegisterPlayerUnitEvent(build, p, EVENT_PLAYER_UNIT_CONSTRUCT_FINISH, null);
        TriggerRegisterPlayerUnitEvent(res, p, EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
        TriggerRegisterPlayerUnitEvent(cast, p, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      }

      TriggerAddAction(death, OnDeath);
      TriggerAddAction(build, OnBuilt);
      TriggerAddAction(res, OnResearched);
      TriggerAddAction(cast, OnCast);

      AiScheduler.Every("gamestats", SnapshotEvery, Tick);
    }

    internal static void OnCommand()
    {
      var p = GetTriggerPlayer();
      var s = GetEventPlayerChatString().ToLower();
      if (s.IndexOf("off") >= 0)
      {
        On = false;
        DisplayTimedTextToPlayer(p, 0, 0, 8, "stats recording OFF");
      }
      else
      {
        On = true;
        TargetPlayer = p;
        DisplayTimedTextToPlayer(p, 0, 0, 8, "stats recording ON (60s snapshots, rolling 10m WLAI_stats_*.txt)");
      }
    }

    internal static void OnDumpCommand()
    {
      var p = GetTriggerPlayer();
      TargetPlayer = p;
      RecordSnapshot();
      Flush(p);
    }

    private static void OnDeath()
    {
      if (!Active) return;
      var dead = GetTriggerUnit();
      var victimPid = GetPlayerId(GetOwningPlayer(dead));
      var killer = GetKillingUnit();
      var killerPid = killer != null ? GetPlayerId(GetOwningPlayer(killer)) : -1;
      var isHero = IsUnitType(dead, UNIT_TYPE_HERO);
      var isStruct = IsUnitType(dead, UNIT_TYPE_STRUCTURE);

      if (victimPid >= 0 && victimPid < 24)
      {
        if (isHero) _lostHeroes[victimPid]++;
        else if (isStruct) _lostBuildings[victimPid]++;
        else _lostUnits[victimPid]++;
      }

      if (killerPid >= 0 && killerPid < 24 && killerPid != victimPid)
      {
        if (isHero) _killsHeroes[killerPid]++;
        else if (isStruct) _killsBuildings[killerPid]++;
        else _killsUnits[killerPid]++;
      }
    }

    private static void OnBuilt()
    {
      if (!Active) return;
      var pid = GetPlayerId(GetOwningPlayer(GetTriggerUnit()));
      if (pid >= 0 && pid < 24) _built[pid]++;
    }

    private static void OnResearched()
    {
      if (!Active) return;
      var pid = GetPlayerId(GetOwningPlayer(GetTriggerUnit()));
      if (pid >= 0 && pid < 24) _researched[pid]++;
    }

    private static void OnCast()
    {
      if (!Active) return;
      var pid = GetPlayerId(GetOwningPlayer(GetTriggerUnit()));
      if (pid >= 0 && pid < 24) _casts[pid]++;
    }

    private static void Tick()
    {
      if (!Active)
      {
        return;
      }

      RecordSnapshot();
      if (_snapsInBuf >= FlushEverySnaps)
      {
        var who = TargetPlayer ?? AiDiag.AutoDumpFor;
        if (who != null)
        {
          Flush(who);
        }
      }
    }

    private static void RecordSnapshot()
    {
      var now = SimpleBot.Clock;
      var dt = now - _lastOrdersAt;
      var opm = dt > 1f ? R2I((SimpleBot.OrdersIssued - _lastOrders) * 60f / dt) : 0;
      _lastOrders = SimpleBot.OrdersIssued;
      _lastOrdersAt = now;

      // Count total units & CPs per player
      var cpCount = new int[24];
      var cpInc = new int[24];
      foreach (var cp in ControlPointManager.Instance.GetAllControlPoints())
      {
        if (cp.Unit == null) continue;
        var pid = GetPlayerId(GetOwningPlayer(cp.Unit));
        if (pid >= 0 && pid < 24)
        {
          cpCount[pid]++;
          cpInc[pid] += R2I(cp.Value);
        }
      }

      var totalUnits = 0;
      var uCount = new int[24];
      var bCount = new int[24];
      var heroStr = new string[24];
      for (var i = 0; i < 28; i++)
      {
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, Player(i), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f) continue;
          totalUnits++;
          if (i >= 24) continue;
          if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
          {
            bCount[i]++;
          }
          else
          {
            uCount[i]++;
            if (IsUnitType(u, UNIT_TYPE_HERO))
            {
              var h = AiDebug.RawCode(GetUnitTypeId(u)) + ":" + I2S(GetHeroLevel(u));
              heroStr[i] = heroStr[i] == null ? h : heroStr[i] + "," + h;
            }
          }
        }

        DestroyGroup(g);
      }

      if (_snapsInBuf == 0)
      {
        _buf.Add("HEADER build=" + AiSetup.Build + " diff=" + AiDifficulty.Name
                 + " bots=" + I2S(SimpleBot.BotCount) + " humans=" + I2S(AiDebug.HumanCount()));
      }

      _buf.Add("SNAP t=" + I2S(R2I(now)) + " turn=" + I2S(GameTimeManager.Turn)
               + " units=" + I2S(totalUnits) + " opm=" + I2S(opm)
               + " maxops=" + I2S(SimpleBot.MaxOpUnits)
               + " recalls=" + I2S(AiRecall.Calls) + " ferries=" + I2S(AiFerries.Voyages));

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var data = p.GetPlayerData();
        var fac = data.Faction;
        if (fac == null) continue;
        var teamName = data.Team != null ? data.Team.Name : "-";
        var foodUsed = GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_USED);
        var foodCap = GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_CAP);
        var gold = GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD);
        var wood = GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER);
        var isBot = SimpleBot.IsBot(p) ? "1" : "0";
        var heroes = heroStr[i] ?? "-";
        _buf.Add("P" + I2S(i)
                 + " fac=\"" + fac.Name + "\" team=\"" + teamName + "\" bot=" + isBot
                 + " food=" + I2S(foodUsed) + "/" + I2S(foodCap)
                 + " cp=" + I2S(cpCount[i]) + " inc=" + I2S(cpInc[i])
                 + " gold=" + I2S(gold) + " wood=" + I2S(wood)
                 + " u=" + I2S(uCount[i]) + " b=" + I2S(bCount[i])
                 + " heroes=" + heroes
                 + " kills=" + I2S(_killsUnits[i]) + "/" + I2S(_killsHeroes[i]) + "/" + I2S(_killsBuildings[i])
                 + " lost=" + I2S(_lostUnits[i]) + "/" + I2S(_lostHeroes[i]) + "/" + I2S(_lostBuildings[i])
                 + " built=" + I2S(_built[i]) + " res=" + I2S(_researched[i]) + " casts=" + I2S(_casts[i]));
      }

      _snapsInBuf++;
    }

    private static void Flush(player who)
    {
      if (_buf.Count == 0)
      {
        return;
      }

      var min = R2I(SimpleBot.Clock / 60f);
      var tag = (min < 10 ? "0" : "") + I2S(min);
      var file = "WLAI_stats_" + tag + "m.txt";
      AiDiag.Write(who, _buf, file);
      _buf.Clear();
      _snapsInBuf = 0;
    }
  }
}
