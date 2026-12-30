using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Shared;
using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Factions.Legion.Quests;
using WarcraftLegacies.Source.Objectives.TurnBased;

// 0.91.0: moved out of AiSystem.cs (split of the biggest files; no change).
namespace WarcraftLegacies.Source.Ai
{
  // v28: per-bot diagnostics, written by SimpleBot.Process, read by AiDebug. Display only.
  public sealed class BotDiag
  {
    public string EdgeSet = "-";
    public int Neutral;      // capturable neutral frontiers found this service
    public int Enemy;        // capturable enemy frontiers (after the 10-min lock)
    public int Locked;       // enemy frontiers skipped because t < 10 min
    public int Invuln;       // frontiers skipped as uncapturable (Neutral Passive / invulnerable)
    public int Closed;       // frontiers behind a not-yet-open time edge or closed named gate
    public int Skipped;      // frontiers that are SkipNodes
    public int NoCp;         // edges with an id that isn't a registered control point
    public int Stuck;        // v31: frontiers skipped because this bot gave up on them (stuck blacklist)
    public int Sticky;       // 0.36: 1 = the current target was kept although another frontier scored better
    public int AnchorUnits;  // 0.36: units in the group the target anchor is taken from (biggest landmass group)
    public bool Saving;      // 0.38: last production turn saved gold for an available hero (no units)
    public unit Target;      // current objective unit (null = point/none)
    public string Reason = "-";
    public float TargetSince;
    public float AnchorX;
    public float AnchorY;
    public float TurnX; // 0.48.4: where the target-change angle is measured from
    public float TurnY;
    public bool AnchorIsBase;
    public int HomeLm = -999;
  }

  // 0.34.4: runtime collections of SimpleBot, kept in their own class. CSharp.lua turns every static member of a
  // class into a Lua local of one function (limit 200) and builds initialized static fields in one static
  // constructor (about 55 upvalues). SimpleBot sits at both limits: in v34-v34.2 fields past the second limit were
  // nil (no bot attacked), and 0.34.3 crossed the first one (map would not load). New state goes here or into
  // another small class -- never into SimpleBot. tools/shattered-legacies/ai/check_refs.py checks both limits.
  internal static class AiState
  {
    internal static readonly Dictionary<int, unit> StuckTarget = new();
    internal static readonly Dictionary<int, float> StuckSince = new();
    internal static readonly Dictionary<int, float> StuckHp = new();
    internal static readonly Dictionary<int, player> StuckOwner = new();
    internal static readonly Dictionary<int, List<unit>> BlackUnits = new();
    internal static readonly Dictionary<int, List<float>> BlackUntil = new();
    internal static readonly Dictionary<int, Dictionary<unit, int>> StuckCount = new(); // 0.37.2: repeats per target
    internal static readonly HashSet<int> TakenOver = new(); // 0.39.2: slots taken over from leaving humans
    internal static readonly HashSet<int> Reserved = new();  // 0.57.1: computer slots kept free (AiApi.ReserveSlot)
    internal static readonly Dictionary<int, unit> KillTargetUnit = new();
    internal static readonly HashSet<int> KillDone = new();
    internal static readonly Dictionary<int, float> KillSince = new();
    internal static readonly HashSet<int> ClearDone = new();
    internal static readonly Dictionary<int, int> ClearActive = new();
    internal static readonly Dictionary<int, float> ClearSince = new();
    internal static readonly List<int> PairLink = new();
    internal static readonly List<unit> PairA = new();
    internal static readonly List<unit> PairB = new();
    internal static readonly HashSet<int> Autopilot = new();                 // 0.35: human pids the AI plays
    internal static int[] AutopilotFlags = new int[24];                      // 0.89.5: granular bitmask per pid (1..31)
    internal static HashSet<int> AutopilotPerks = new();                     // 0.89.5: explicit dev-only -autopilot perks opt-in
    internal const int AutoUnits = 1;
    internal const int AutoSpells = 2;
    internal const int AutoHourglass = 4;
    internal const int AutoHeroes = 8;
    internal const int AutoProduction = 16;
    internal const int AutoAll = 31;
    internal static readonly HashSet<unit> MissionUnits = new();             // 0.35.2: heroes on a hero visit
    internal static readonly Dictionary<int, float> AutopilotToggled = new(); // 0.35: last toggle time per pid
    internal static HashSet<int> NonArmyTypes = new();                        // 0.83.0 (I6): flying Acherus etc., not army-ordered
    internal static HashSet<string> HeroOnlyFactions = new();                 // 0.83.0 (I6/N9): hero-only bot factions
  }
}
