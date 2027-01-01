using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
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
      internal int Stage0Solved;  // body parts found (IN-3), valves shut (IN-7), idols broken (IN-6)
      internal MarkSet Marks;     // 0.89.1: the three places of the Omen, shown to Brann
      internal float X;
      internal float Y;
      internal float TargetCpX;
      internal float TargetCpY;
      internal List<unit> Units = new();
    }

    internal static List<ActiveInsurgency> Running = new();
    private static int _lastRollTurn = -8;
    private static bool _firedStoryIn3;
    private static bool _firedStoryIn7;
    private static bool _firedStoryIn6;
    private static int _brannQuietRolls;
    private static AiRepeat _task;
    private static AiRepeat _markTask;

    // the three places of an Omen, all on open ground that he can walk to
    private static float[] _omenIn3 = { 10304f, -16512f, 10816f, -17088f, 12800f, -14656f };
    private static float[] _omenIn7 = { 7680f, -5400f, 8350f, -5400f, 8000f, -5950f };
    private static float[] _omenIn6 = { -4200f, 1800f, -4200f, 1000f, -2560f, 2000f };

    // IN-6 lands on three coasts; the raid goes to the nearest control point of the good side
    private static float[] _landing = { -448f, 3000f, -4200f, 1000f, -16448f, 7104f };

    internal static void Setup()
    {
      if (_task != null)
      {
        return;
      }

      _task = AiApi.Every("brann insurgency", 10f, Tick);
      _markTask = AiApi.Every("brann omen places", 1f, TickMarks);
    }

    internal static void Stop()
    {
      for (var i = Running.Count - 1; i >= 0; i--)
      {
        EndInsurgency(Running[i], false);
      }

      Running.Clear();
      _markTask?.Stop();
      _markTask = null;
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

    internal static int StageOf(string code)
    {
      for (var i = 0; i < Running.Count; i++)
      {
        if (Running[i].Code == code)
        {
          return Running[i].Stage;
        }
      }

      return -1;
    }

    internal static int PartsFound(string code)
    {
      for (var i = 0; i < Running.Count; i++)
      {
        if (Running[i].Code == code)
        {
          return Running[i].Stage0Solved;
        }
      }

      return 0;
    }

    internal static string BossOf(string code) => code == "IN-3" ? "B2" : (code == "IN-6" ? "B11a" : "B3");

    // the boss of the insurgency; the siege wakes him, or Brann, who does not wait for it
    internal static BossEncounter WakeBoss(string code)
    {
      return code == "IN-3" ? BossesStop2.WakeStitches(PartsFound(code))
        : code == "IN-6" ? BossesStop2.WakeSivara()
        : BossesStop2.WakeThermaplugg();
    }

    // 0.89.1: beaten before the siege or in it -- without its boss an insurgency is over
    internal static void NoteBossDefeated(string bossCode)
    {
      for (var i = Running.Count - 1; i >= 0; i--)
      {
        if (BossOf(Running[i].Code) == bossCode)
        {
          EndInsurgency(Running[i], true);
        }
      }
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
        TargetCpX = isIn3 ? BossConfig.B2DarkshireX : AdventurerConfig.IronforgeX,
        TargetCpY = isIn3 ? BossConfig.B2DarkshireY : AdventurerConfig.IronforgeY
      };
      Running.Add(ins);
      ShowOmenPlaces(ins);
      BroadcastGood(isIn3 ? "in3.omen" : (isIn6 ? "in6.omen" : "in7.omen"), ins.X, ins.Y);
      AiApi.LogPin("insurgency started: " + code + " turn=" + I2S(GameTimeManager.Turn));
      return ins;
    }

    private static void Tick()
    {
      var turn = GameTimeManager.Turn;

      // 0.89.5: Storytelling triggers -- real world falls unleash matching insurgencies (works with or without Brann!)
      if (turn >= 6)
      {
        CheckStoryTriggers();
      }

      // Without Brann: ZERO blind random timer spam -- insurgencies ONLY fire from real storytelling falls!
      // With Brann: at most 2 quiet-world fallback rolls (Turn 14 & Turn 30) so Brann always has Omen/Boss work.
      if (AdventurerState.Active && _brannQuietRolls < 2 && Running.Count == 0
          && ((turn >= 14 && _brannQuietRolls == 0) || (turn >= 30 && _brannQuietRolls == 1))
          && turn - _lastRollTurn >= 12)
      {
        _lastRollTurn = turn;
        _brannQuietRolls++;
        var pick = !_firedStoryIn3 && !IsActive("IN-3") ? "IN-3"
          : (!_firedStoryIn7 && !IsActive("IN-7") ? "IN-7"
          : (!NazjatarFallback.IsPermanentFallbackActive && !IsActive("IN-6") ? "IN-6" : "IN-3"));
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

    private static void CheckStoryTriggers()
    {
      if (!_firedStoryIn3 && IsCapitalFallen(UNIT_N010_STORMWIND_CITY, "Stormwind"))
      {
        _firedStoryIn3 = true;
        if (!IsActive("IN-3") && Start("IN-3") != null)
        {
          Timelines.Core.Announcer.Story(
            "With Stormwind's garrison broken, the Hermit of Duskwood unleashes Stitches and an undead uprising across the south!",
            "Duskwood Uprising: Stitches stirs after Stormwind's fall!");
        }
      }

      if (!_firedStoryIn7 && IsCapitalFallen(UNIT_N015_IRONFORGE, "Ironforge"))
      {
        _firedStoryIn7 = true;
        if (!IsActive("IN-7") && Start("IN-7") != null)
        {
          Timelines.Core.Announcer.Story(
            "As Ironforge falters, Mekgineer Thermaplugg bursts from Gnomeregan with troggs and war machines!",
            "Gnomeregan Revolt: Thermaplugg rises as Ironforge falls!");
        }
      }

      if (!_firedStoryIn6 && !NazjatarFallback.IsPermanentFallbackActive
          && (IsCapitalFallen(UNIT_N01W_BORALUS, "Kul'tiras") || IsCapitalFallen(ShatteredLegacies.Dungeons.DungeonObjects.TheramoreIsle, "Dalaran")))
      {
        _firedStoryIn6 = true;
        if (!IsActive("IN-6") && Start("IN-6") != null)
        {
          Timelines.Core.Announcer.Story(
            "Sensing the weakened harbors, Lady Sivara's naga surge onto Azeroth's coasts!",
            "Nazjatar Coastal Raids: Lady Sivara strikes the weakened harbors!");
        }
      }
    }

    private static bool IsCapitalFallen(int cpId, string originalFaction)
    {
      var cp = AiApi.SafeCp(cpId);
      if (cp?.Unit == null)
      {
        return false;
      }

      var owner = GetOwningPlayer(cp.Unit);
      var pid = GetPlayerId(owner);
      if (pid < 0 || pid >= 24)
      {
        return false;
      }

      var fac = owner.GetPlayerData().Faction;
      return fac != null && fac.Name != originalFaction && !Diplomacy.IsGoodSide(owner);
    }

    private static void ShowOmenPlaces(ActiveInsurgency ins)
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      // Section 5: IN-3 = Touch 3 ingredients (Long: 4 s), IN-6 = Shoot 3 idols (2 pips), IN-7 = Shoot 3 valves (2 pips)
      if (ins.Code == "IN-3")
      {
        ins.Marks = Rules.Features.BrannLongContracts ? new MarkSet(4f) : MarkSet.Touch();
      }
      else
      {
        ins.Marks = MarkSet.Shoot(2);
      }

      var places = ins.Code == "IN-3" ? _omenIn3 : (ins.Code == "IN-6" ? _omenIn6 : _omenIn7);
      for (var i = 0; i < places.Length; i += 2)
      {
        ins.Marks.Add(places[i], places[i + 1], true);
      }

      Tell.NoteBrann(ins.Code == "IN-3"
        ? "Touch the hermit's three ingredients within 3 turns: all three end it, each weakens Stitches."
        : ins.Code == "IN-6"
          ? "Shoot the three tide idols with [Q] (2 pips each) within 3 turns and no naga land."
          : "Shoot the three valves of Gnomeregan with [Q] (2 pips each) within 3 turns and the revolt never starts.");
    }

    // the human Brann left: nobody works at the places any more (the insurgencies themselves go on)
    internal static void DropPlaces()
    {
      for (var i = 0; i < Running.Count; i++)
      {
        Running[i].Marks?.Remove();
        Running[i].Marks = null;
      }
    }

    private static void TickMarks()
    {
      for (var i = Running.Count - 1; i >= 0; i--)
      {
        var ins = Running[i];
        if (ins.Stage != StageOmen || ins.Marks == null)
        {
          continue;
        }

        ins.Marks.Tick(1f);
        if (ins.Marks.DoneCount == ins.Stage0Solved)
        {
          continue;
        }

        ins.Stage0Solved = ins.Marks.DoneCount;
        Tell.NoteBrann(I2S(ins.Stage0Solved) + " of 3 done.");
        if (ins.Stage0Solved >= 3)
        {
          Tell.NoteBrann(ins.Code + " is stopped before it began!");
          EndInsurgency(ins, true);
        }
      }
    }

    private const int MaxRaiders = 40; // alive at once: raids nobody answers must not pile up into an army of ninety

    private static void SpawnWave(ActiveInsurgency ins, int count)
    {
      var room = MaxRaiders - AliveCount(ins);
      if (count > room)
      {
        count = room;
      }

      if (count <= 0)
      {
        return;
      }

      if (ins.Code != "IN-6")
      {
        SpawnRaiders(ins, count, ins.X, ins.Y, ins.TargetCpX, ins.TargetCpY);
        return;
      }

      for (var i = 0; i < 3; i++)
      {
        var x = _landing[i * 2];
        var y = _landing[i * 2 + 1];
        var cp = ContractSites.NearestCp(x, y, c => GetPlayerId(c.Owner) < 24);
        if (cp != null)
        {
          SpawnRaiders(ins, (count + 2) / 3, x, y, GetUnitX(cp.Unit), GetUnitY(cp.Unit));
        }
      }
    }

    private static void TickOne(ActiveInsurgency ins, int turn)
    {
      var elapsed = turn - ins.StageStartTurn;
      var r = RaidSize(turn);

      if (ins.Stage == StageOmen)
      {
        // the places of the Omen are worked at in TickMarks (every second)
        if (elapsed >= 3)
        {
          ins.Marks?.Remove();
          ins.Marks = null;
          ins.Stage = StageCamp;
          ins.StageStartTurn = turn;
          SpawnWave(ins, r / 2);
        }
      }
      else if (ins.Stage == StageCamp)
      {
        if (AliveCount(ins) == 0)
        {
          EndInsurgency(ins, true);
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
          SpawnWave(ins, r / 2);
        }

        if (elapsed >= 6)
        {
          ins.Stage = StageSiege;
          ins.StageStartTurn = turn;
          WakeBoss(ins.Code);
        }
      }
      else if (ins.Stage == StageSiege)
      {
        // (a boss that was beaten ends it at once in NoteBossDefeated; here he left or fell apart by himself)
        // Stitches (B2) can collapse in Goldshire and rise again after 2 turns, so only end IN-3 on timeout (elapsed >= 8).
        if ((ins.Code != "IN-3" && BossFrame.FindByCode(BossOf(ins.Code)) == null) || elapsed >= 8)
        {
          EndInsurgency(ins, false);
        }
      }
    }

    private static void SpawnRaiders(ActiveInsurgency ins, int count, float x, float y, float tx, float ty)
    {
      AdventurerConfig.EnsureIds();
      var turn = GameTimeManager.Turn;
      var skin = ins.Code == "IN-6" ? FourCC("nmyr") : ins.Code == "IN-3" ? FourCC("uske") : FourCC("ncgb");
      var heavySkin = ins.Code == "IN-6" ? FourCC("nnrg") : ins.Code == "IN-3" ? FourCC("uabo") : FourCC("nsgg");
      // 0.89.5: +35% stronger waves with turn scaling + heavy tier-2 escorts from Turn 20+ so insurgencies matter!
      var hp = (int)((320 + turn * 24) * 1.35f);
      var dmg = (int)((18 + turn * 1.5f) * 1.35f);
      var n = count > 18 ? 18 : count;
      for (var i = 0; i < n; i++)
      {
        var isHeavy = turn >= 20 && (i % 4 == 0);
        var u = AdventurerUtil.SpawnRoamer(AdventurerConfig.InsurgentRaiderId, x + (i % 4) * 70f, y + (i / 4) * 70f, 270f);
        if (u != null)
        {
          BlzSetUnitSkin(u, isHeavy ? heavySkin : skin);
          var uHp = isHeavy ? (hp * 16) / 10 : hp;
          var uDmg = isHeavy ? (dmg * 14) / 10 : dmg;
          BlzSetUnitMaxHP(u, uHp);
          SetUnitState(u, UNIT_STATE_LIFE, uHp);
          BlzSetUnitBaseDamage(u, uDmg, 0);
        }

        IssuePointOrder(u, "attack", tx, ty);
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

    internal static bool WhereWork(string code, float hx, float hy, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      var boss = BossFrame.FindByCode(BossOf(code));
      if (boss != null && AdventurerUtil.IsAlive(boss.Unit))
      {
        x = GetUnitX(boss.Unit);
        y = GetUnitY(boss.Unit);
        return true;
      }

      for (var r = 0; r < Running.Count; r++)
      {
        var ins = Running[r];
        if (ins.Code != code)
        {
          continue;
        }

        if (ins.Marks != null)
        {
          var best = 1e14f;
          var found = false;
          for (var i = 0; i < ins.Marks.X.Count; i++)
          {
            if (!ins.Marks.Done[i])
            {
              var d = AdventurerUtil.DistSq(hx, hy, ins.Marks.X[i], ins.Marks.Y[i]);
              if (d < best)
              {
                best = d;
                x = ins.Marks.X[i];
                y = ins.Marks.Y[i];
                found = true;
              }
            }
          }

          if (found)
          {
            return true;
          }
        }

        x = ins.X;
        y = ins.Y;
        return true;
      }

      return false;
    }

    private static void EndInsurgency(ActiveInsurgency ins, bool beaten)
    {
      if (!Running.Remove(ins))
      {
        return;
      }

      ins.Marks?.Remove();
      ins.Marks = null;
      // D11: living raiders flee for 5 s and fade; dead stay as corpses
      AdventurerUtil.SendAway(ins.Units);

      // his siege is over: the boss does not stay on the map for ever (unless Ironforge pays for the same one, DW-5)
      if (ins.Code != "IN-7" || !ContractEngine.IsRunning("DW-5"))
      {
        BossFrame.Dismiss(BossOf(ins.Code));
      }

      ContractEngine.NotifyInsurgencyOver(ins.Code, beaten);
      AiApi.LogPin("insurgency over: " + ins.Code + " beaten=" + (beaten ? "1" : "0") + " turn=" + I2S(GameTimeManager.Turn));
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
        if (i == AdventurerConfig.BrannSlot || Diplomacy.IsGoodSide(p))
        {
          Tell.Alarm(p, lineKey, text, true, x, y);
        }
      }
    }
  }
}
