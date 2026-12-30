using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Per-turn Distress Score & Named Aggressor tracking.
  // Distress = 60 * loss + seat(20) + weakTeam(0..20)
  // >= 35 enables Regional Contracts; <= 15 for 2 consecutive turns marks a faction stabilised.
  internal static class Distress
  {
    internal const float OfferThreshold = 35f;
    internal const float StabilisedThreshold = 15f;
    internal const int HistoryWindow = 10;
    internal const int AggressorWindow = 6;

    internal sealed class CpLoss
    {
      internal int Turn;
      internal int VictimSlot;
      internal int AggressorSlot;
      internal int Region;
      internal int CpTypeId;
    }

    internal static float[] Score = new float[24];
    internal static int[] LowTurns = new int[24];
    internal static int[] ForcedScore = new int[24]; // -testkit distress <player>
    internal static List<int>[] CpHistory = new List<int>[24];
    internal static List<CpLoss> RecentLosses = new();
    private static Dictionary<int, int> _lastOwnerByCp = new();
    private static int _lastTurn = -1;
    private static AiRepeat _task;

    internal static void Setup()
    {
      if (_task != null)
      {
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        CpHistory[i] = new List<int>();
        ForcedScore[i] = -1;
      }

      SnapshotOwners();
      _task = AiApi.Every("brann distress", 5f, Tick);
    }

    internal static void Stop()
    {
      _task?.Stop();
      _task = null;
    }

    // Pure Distress formula for headless tests (B 4.5)
    internal static float ComputePure(int cpsNow, int maxCps10t, bool seatLost, float teamCpsPerMember, float avgTeamCpsPerMember)
    {
      var loss = 0f;
      if (maxCps10t > 0 && cpsNow < maxCps10t)
      {
        loss = 1f - (cpsNow / (float)maxCps10t);
        if (loss < 0f) loss = 0f;
        if (loss > 1f) loss = 1f;
      }

      var seat = seatLost ? 20f : 0f;
      var weak = 0f;
      if (avgTeamCpsPerMember > 0.01f)
      {
        weak = 20f * (1f - teamCpsPerMember / avgTeamCpsPerMember);
        if (weak < 0f) weak = 0f;
        if (weak > 20f) weak = 20f;
      }

      return 60f * loss + seat + weak;
    }

    internal static float GetScore(int pid)
    {
      if (pid < 0 || pid >= 24)
      {
        return 0f;
      }

      return ForcedScore[pid] >= 0 ? ForcedScore[pid] : Score[pid];
    }

    internal static bool IsStabilised(int pid)
    {
      return pid >= 0 && pid < 24 && ForcedScore[pid] < 0 && LowTurns[pid] >= 2;
    }

    internal static Team LeadingTeam()
    {
      var teams = new List<Team>();
      var counts = new List<int>();
      var all = ControlPointManager.Instance.GetAllControlPoints();
      for (var i = 0; i < all.Count; i++)
      {
        var cp = all[i];
        if (cp == null || cp.Unit == null)
        {
          continue;
        }

        var pid = GetPlayerId(cp.Owner);
        if (pid < 0 || pid >= 24)
        {
          continue;
        }

        var team = cp.Owner.GetPlayerData().Team;
        if (team == null)
        {
          continue;
        }

        var idx = teams.IndexOf(team);
        if (idx < 0)
        {
          teams.Add(team);
          counts.Add(1);
        }
        else
        {
          counts[idx]++;
        }
      }

      Team best = null;
      var bestCount = -1;
      for (var i = 0; i < teams.Count; i++)
      {
        var c = counts[i];
        if (c > bestCount || (c == bestCount && best != null && string.CompareOrdinal(teams[i].Name, best.Name) < 0))
        {
          bestCount = c;
          best = teams[i];
        }
      }

      return best;
    }

    // Returns named aggressor slot who took most CPs from victimSlot in region within last 6 turns (-1 if none).
    internal static int NamedAggressor(int victimSlot, int region, out int lostCpTypeId)
    {
      lostCpTypeId = 0;
      var cutoff = GameTimeManager.Turn - AggressorWindow;
      var counts = new int[24];
      var lastCp = new int[24];

      for (var i = 0; i < RecentLosses.Count; i++)
      {
        var l = RecentLosses[i];
        if (l.Turn < cutoff || l.VictimSlot != victimSlot)
        {
          continue;
        }

        if (region > 0 && l.Region != region)
        {
          continue;
        }

        if (l.AggressorSlot < 0 || l.AggressorSlot >= 24)
        {
          continue;
        }

        // Never allow contracts against Ironforge (B 4.1 rule 6)
        if (Diplomacy.IsIronforgeAlive(Player(l.AggressorSlot)))
        {
          continue;
        }

        counts[l.AggressorSlot]++;
        lastCp[l.AggressorSlot] = l.CpTypeId;
      }

      var bestAgg = -1;
      var bestCnt = 0;
      for (var slot = 0; slot < 24; slot++)
      {
        if (counts[slot] > bestCnt)
        {
          bestCnt = counts[slot];
          bestAgg = slot;
        }
      }

      if (bestAgg >= 0)
      {
        lostCpTypeId = lastCp[bestAgg];
      }

      return bestAgg;
    }

    // Finds the region where victimSlot lost a CP most recently (within 6 turns) and has a valid named aggressor.
    internal static int BestDistressRegion(int victimSlot, out int aggressorSlot, out int lostCpTypeId)
    {
      // 0.89.1: the region with the most losses whose lost point the same enemy still HOLDS (it was simply the first region
      // of the table, and the point could long be back in the client's hands)
      aggressorSlot = -1;
      lostCpTypeId = 0;
      var best = RegionsTable.OwnZone;
      var bestLosses = 0;
      for (var r = 1; r <= 8; r++)
      {
        if (Locks.IsRegionLocked(r, GameTimeManager.Turn))
        {
          continue;
        }

        var agg = NamedAggressor(victimSlot, r, out var cpId);
        if (agg >= 0 && !Locks.IsPairLocked(victimSlot, agg, GameTimeManager.Turn))
        {
          var losses = LossesTo(victimSlot, agg, r, ref cpId);
          if (losses > bestLosses)
          {
            bestLosses = losses;
            best = r;
            aggressorSlot = agg;
            lostCpTypeId = cpId;
          }
        }
      }

      return best;
    }

    // how many of the victim's points in this region the aggressor took AND still holds; cpId = the last of them
    private static int LossesTo(int victimSlot, int aggressorSlot, int region, ref int cpId)
    {
      var n = 0;
      cpId = 0;
      for (var i = 0; i < RecentLosses.Count; i++)
      {
        var l = RecentLosses[i];
        if (l.VictimSlot != victimSlot || l.AggressorSlot != aggressorSlot || l.Region != region
            || l.Turn < GameTimeManager.Turn - AggressorWindow)
        {
          continue;
        }

        var cp = AiApi.SafeCp(l.CpTypeId);
        if (cp?.Unit != null && GetPlayerId(cp.Owner) == aggressorSlot)
        {
          n++;
          cpId = l.CpTypeId;
        }
      }

      return n;
    }

    internal static void ForceForTest(int pid, int score)
    {
      if (pid >= 0 && pid < 24)
      {
        ForcedScore[pid] = score;
      }
    }

    private static void Tick()
    {
      TrackOwnerChanges();
      var turn = GameTimeManager.Turn;
      if (turn == _lastTurn)
      {
        return;
      }

      _lastTurn = turn;
      RecomputeAll(turn);
    }

    private static void SnapshotOwners()
    {
      var all = ControlPointManager.Instance.GetAllControlPoints();
      for (var i = 0; i < all.Count; i++)
      {
        var cp = all[i];
        if (cp?.Unit != null)
        {
          _lastOwnerByCp[cp.UnitType] = GetPlayerId(cp.Owner);
        }
      }
    }

    private static void TrackOwnerChanges()
    {
      var turn = GameTimeManager.Turn;
      var all = ControlPointManager.Instance.GetAllControlPoints();
      for (var i = 0; i < all.Count; i++)
      {
        var cp = all[i];
        if (cp?.Unit == null)
        {
          continue;
        }

        var nowOwner = GetPlayerId(cp.Owner);
        if (_lastOwnerByCp.TryGetValue(cp.UnitType, out var prevOwner) && prevOwner != nowOwner)
        {
          var reg = RegionsTable.RegionOf(cp);
          if (prevOwner >= 0 && prevOwner < 24 && nowOwner >= 0 && nowOwner < 24 && reg > 0)
          {
            var prevTeam = Player(prevOwner).GetPlayerData().Team;
            var nowTeam = Player(nowOwner).GetPlayerData().Team;
            if (prevTeam != nowTeam)
            {
              RecentLosses.Add(new CpLoss
              {
                Turn = turn,
                VictimSlot = prevOwner,
                AggressorSlot = nowOwner,
                Region = reg,
                CpTypeId = cp.UnitType
              });
            }
          }
        }

        _lastOwnerByCp[cp.UnitType] = nowOwner;
      }

      // Prune old losses beyond 12 turns
      for (var i = RecentLosses.Count - 1; i >= 0; i--)
      {
        if (turn - RecentLosses[i].Turn > 12)
        {
          RecentLosses.RemoveAt(i);
        }
      }
    }

    private static void RecomputeAll(int turn)
    {
      var teams = new List<Team>();
      var teamCps = new List<int>();
      var teamMembers = new List<int>();

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var pd = p.GetPlayerData();
        if (pd.Faction == null || pd.Faction.ScoreStatus == ScoreStatus.Defeated || i == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var t = pd.Team;
        if (t != null)
        {
          var idx = teams.IndexOf(t);
          if (idx < 0)
          {
            teams.Add(t);
            teamCps.Add(pd.ControlPoints.Count);
            teamMembers.Add(1);
          }
          else
          {
            teamCps[idx] += pd.ControlPoints.Count;
            teamMembers[idx]++;
          }
        }
      }

      var avgPerMember = 0f;
      if (teams.Count > 0)
      {
        var sum = 0f;
        for (var i = 0; i < teams.Count; i++)
        {
          var m = teamMembers[i];
          sum += m > 0 ? teamCps[i] / (float)m : 0f;
        }

        avgPerMember = sum / teams.Count;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var pd = p.GetPlayerData();
        if (pd.Faction == null || pd.Faction.ScoreStatus == ScoreStatus.Defeated)
        {
          Score[i] = 0f;
          LowTurns[i] = 0;
          continue;
        }

        var now = pd.ControlPoints.Count;
        var hist = CpHistory[i];
        hist.Add(now);
        if (hist.Count > HistoryWindow)
        {
          hist.RemoveAt(0);
        }

        var max10 = 0;
        for (var k = 0; k < hist.Count; k++)
        {
          if (hist[k] > max10)
          {
            max10 = hist[k];
          }
        }

        var seatCp = FactionSurvival.SeatCpOf(p);
        var seatLost = false;
        if (seatCp != 0)
        {
          var cp = AiApi.SafeCp(seatCp);
          if (cp?.Unit != null && cp.Owner != p)
          {
            seatLost = true;
          }
        }

        var t = pd.Team;
        var myTeamRate = 0f;
        var tIdx = t != null ? teams.IndexOf(t) : -1;
        if (tIdx >= 0 && teamMembers[tIdx] > 0)
        {
          myTeamRate = teamCps[tIdx] / (float)teamMembers[tIdx];
        }

        var s = ComputePure(now, max10, seatLost, myTeamRate, avgPerMember);
        Score[i] = s;
        LowTurns[i] = s <= StabilisedThreshold ? LowTurns[i] + 1 : 0;
      }
    }

    internal static void ResetForTest()
    {
      Stop();
      RecentLosses.Clear();
      _lastOwnerByCp.Clear();
      _lastTurn = -1;
      for (var i = 0; i < 24; i++)
      {
        Score[i] = 0f;
        LowTurns[i] = 0;
        ForcedScore[i] = -1;
        if (CpHistory[i] != null)
        {
          CpHistory[i].Clear();
        }
      }
    }
  }
}
