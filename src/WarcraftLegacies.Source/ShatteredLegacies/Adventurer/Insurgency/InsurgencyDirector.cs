using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency
{
  // 0.89.0: Staged Insurgency Director.
  // Stages: 0 Omen (3t) -> 1 Camp (3t) -> 2 Raids (6t) -> 3 Siege (8t, boss) -> End.
  // Works identically with Brann or in local mode without him (G22). Raid size R = min(36, 6 + 0.6 * turn).
  internal static class InsurgencyDirector
  {
    internal const int StageOmen = 0;
    internal const int StageCamp = 1;
    internal const int StageRaids = 2;
    internal const int StageSiege = 3;

    internal sealed class ActiveInsurgency
    {
      internal string Code;       // "IN-3" or "IN-7"
      internal int Stage;
      internal int StageStartTurn;
      internal int LastRaidTurn;
      internal int Stage0Solved;  // body parts found (IN-3) or valves shut (IN-7)
      internal float X;
      internal float Y;
      internal float TargetCpX;
      internal float TargetCpY;
      internal List<unit> Units = new();
    }

    internal static List<ActiveInsurgency> Running = new();
    private static int _lastRollTurn = -8;
    private static AiRepeat _task;

    internal static void Setup()
    {
      if (_task != null)
      {
        return;
      }

      _task = AiApi.Every("brann insurgency", 10f, Tick);
    }

    internal static void Stop()
    {
      for (var i = Running.Count - 1; i >= 0; i--)
      {
        EndInsurgency(Running[i]);
      }

      Running.Clear();
      _task?.Stop();
      _task = null;
    }

    // Pure raid size formula for headless tests (B 6.1)
    internal static int RaidSize(int turn)
    {
      var r = 6 + (int)(0.6f * turn);
      return r > 36 ? 36 : (r < 6 ? 6 : r);
    }

    internal static bool IsActive(string code)
    {
      for (var i = 0; i < Running.Count; i++)
      {
        if (Running[i].Code == code)
        {
          return true;
        }
      }

      return false;
    }

    internal static ActiveInsurgency Start(string code)
    {
      if (IsActive(code) || Running.Count >= 2)
      {
        return null;
      }

      if (code == "IN-6" && NazjatarFallback.IsPermanentFallbackActive)
      {
        return null; // B 6.3: IN-6 disabled once Naga of Azshara exist as a fallback
      }

      var isIn3 = code == "IN-3";
      var isIn6 = code == "IN-6";
      var ins = new ActiveInsurgency
      {
        Code = code,
        Stage = StageOmen,
        StageStartTurn = GameTimeManager.Turn,
        LastRaidTurn = GameTimeManager.Turn,
        X = isIn3 ? BossConfig.B2StartX : (isIn6 ? -4556f : BossConfig.B3X),
        Y = isIn3 ? BossConfig.B2StartY : (isIn6 ? 1400f : BossConfig.B3Y),
        TargetCpX = isIn3 ? BossConfig.B2DarkshireX : (isIn6 ? -4556f : AdventurerConfig.IronforgeX),
        TargetCpY = isIn3 ? BossConfig.B2DarkshireY : (isIn6 ? 1400f : AdventurerConfig.IronforgeY)
      };
      Running.Add(ins);
      BroadcastGood(isIn3 ? "in3.omen" : (isIn6 ? "in6.omen" : "in7.omen"), ins.X, ins.Y);
      AiApi.LogPin("insurgency started: " + code + " turn=" + I2S(GameTimeManager.Turn));
      return ins;
    }

    private static void Tick()
    {
      var turn = GameTimeManager.Turn;

      // First roll at turn 6, stop new insurgencies after turn 54 (B 14.2)
      var cadence = AdventurerState.Active ? 8 : 16;
      if (turn >= 6 && turn <= 54 && turn - _lastRollTurn >= cadence && Running.Count < 2)
      {
        _lastRollTurn = turn;
        var roll = GetRandomInt(0, turn >= 24 && !NazjatarFallback.IsPermanentFallbackActive ? 2 : 1);
        var pick = roll == 0 ? "IN-3" : (roll == 1 ? "IN-7" : "IN-6");
        if (!IsActive(pick))
        {
          Start(pick);
        }
      }

      for (var i = Running.Count - 1; i >= 0; i--)
      {
        TickOne(Running[i], turn);
      }
    }

    private static void TickOne(ActiveInsurgency ins, int turn)
    {
      var elapsed = turn - ins.StageStartTurn;
      var r = RaidSize(turn);

      if (ins.Stage == StageOmen)
      {
        // Brann proximity in Omen weakens or prevents escalation
        var hero = AdventurerState.Hero;
        if (AdventurerUtil.IsAlive(hero) && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), ins.X, ins.Y) <= 500f * 500f)
        {
          ins.Stage0Solved++;
          if (ins.Stage0Solved >= 3)
          {
            Tell.NoteBrann(ins.Code + " stopped in the Omen stage!");
            EndInsurgency(ins);
            return;
          }
        }

        if (elapsed >= 3)
        {
          ins.Stage = StageCamp;
          ins.StageStartTurn = turn;
          SpawnRaiders(ins, r / 2, ins.X, ins.Y);
        }
      }
      else if (ins.Stage == StageCamp)
      {
        if (AliveCount(ins) == 0)
        {
          EndInsurgency(ins);
          return;
        }

        if (elapsed >= 3)
        {
          ins.Stage = StageRaids;
          ins.StageStartTurn = turn;
          ins.LastRaidTurn = turn - 2;
          BroadcastGood(ins.Code == "IN-3" ? "in3.out" : (ins.Code == "IN-6" ? "in6.out" : "in7.out"), ins.X, ins.Y);
        }
      }
      else if (ins.Stage == StageRaids)
      {
        if (turn - ins.LastRaidTurn >= 2)
        {
          ins.LastRaidTurn = turn;
          SpawnRaiders(ins, r / 2, ins.X, ins.Y);
        }

        if (elapsed >= 6)
        {
          ins.Stage = StageSiege;
          ins.StageStartTurn = turn;
          if (ins.Code == "IN-3")
          {
            BossesStop2.WakeStitches(ins.Stage0Solved);
          }
          else if (ins.Code == "IN-6")
          {
            BossesStop2.WakeSivara();
          }
          else
          {
            BossesStop2.WakeThermaplugg();
          }
        }
      }
      else if (ins.Stage == StageSiege)
      {
        var bossCode = ins.Code == "IN-3" ? "B2" : (ins.Code == "IN-6" ? "B11a" : "B3");
        if (BossFrame.FindByCode(bossCode) == null || elapsed >= 8)
        {
          EndInsurgency(ins);
        }
      }
    }

    private static void SpawnRaiders(ActiveInsurgency ins, int count, float x, float y)
    {
      AdventurerConfig.EnsureIds();
      var n = count > 18 ? 18 : count;
      var nh = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      for (var i = 0; i < n; i++)
      {
        var u = CreateUnit(nh, AdventurerConfig.InsurgentRaiderId, x + (i % 4) * 70f, y + (i / 4) * 70f, 270f);
        IssuePointOrder(u, "attack", ins.TargetCpX, ins.TargetCpY);
        ins.Units.Add(u);
      }
    }

    private static int AliveCount(ActiveInsurgency ins)
    {
      var n = 0;
      for (var i = 0; i < ins.Units.Count; i++)
      {
        if (AdventurerUtil.IsAlive(ins.Units[i]))
        {
          n++;
        }
      }

      return n;
    }

    private static void EndInsurgency(ActiveInsurgency ins)
    {
      for (var i = 0; i < ins.Units.Count; i++)
      {
        var u = ins.Units[i];
        if (u != null && GetUnitTypeId(u) != 0)
        {
          RemoveUnit(u);
        }
      }

      ins.Units.Clear();
      Running.Remove(ins);
    }

    private static void BroadcastGood(string lineKey, float x, float y)
    {
      var text = Tell.GetText(lineKey);
      if (string.IsNullOrEmpty(text))
      {
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (i == AdventurerConfig.BrannSlot || Diplomacy.MayHire(p))
        {
          Tell.Alarm(p, lineKey, text, true, x, y);
        }
      }
    }
  }
}
