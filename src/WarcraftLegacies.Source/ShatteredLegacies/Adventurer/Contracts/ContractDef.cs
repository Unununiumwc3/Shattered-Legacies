using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Contract definitions, sizes, states and active instance records.
  internal static class ContractKind
  {
    internal const int OpenWork = 0;    // OP-*
    internal const int Dwarven = 1;     // DW-* (Ironforge only)
    internal const int Regional = 2;    // TH-* (PvP side effects, Distress >= 35)
    internal const int Event = 3;       // EV-* (one detail of a big event changes)
    internal const int Insurgency = 4;  // IN-*
    internal const int Scourge = 5;     // SC-* (undead Brann only)
  }

  internal static class ContractSize
  {
    internal const int Small = 0;   // 60g, 2 Favor, 500 XP, 3 turns
    internal const int Medium = 1;  // 120g, 4 Favor, 900 XP, 6 turns
    internal const int Large = 2;   // 200g, 6 Favor, 1500 XP, 9 turns

    internal static int Fee(int size) => size == Large ? 200 : (size == Medium ? 120 : 60);
    internal static int Favor(int size) => size == Large ? 6 : (size == Medium ? 4 : 2);
    internal static int Xp(int size) => size == Large ? 1500 : (size == Medium ? 900 : 500);
    internal static int Turns(int size) => size == Large ? 9 : (size == Medium ? 6 : 3);
    internal static string Tag(int size) => size == Large ? "L" : (size == Medium ? "M" : "S");
  }

  internal static class ContractStatus
  {
    internal const int Posted = 0;
    internal const int Expired = 1;
    internal const int Active = 2;
    internal const int Complete = 3;
    internal const int Failed = 4;
    internal const int Abandoned = 5;
    internal const int Void = 6;
  }

  internal sealed class ContractDef
  {
    internal string Code;
    internal string Title;
    internal string Summary;
    internal int Kind;
    internal int Size;
    internal string Tags;          // e.g. "[Chase]"
    internal string WitnessLine;   // key in brann_lines.tsv
    internal string DoneLine;      // key in brann_lines.tsv
    internal int AvValue;          // Aid Value (B 15.2)
    internal string TargetSite;    // for dig-based contracts (OP-1, DW-1, DW-6)
    internal float AnchorX;
    internal float AnchorY;
    internal int FixedRegion;      // 0 = dynamic
  }

  internal sealed class ContractInstance
  {
    internal int Id;               // running number No. N (P13)
    internal ContractDef Def;
    internal int ClientSlot;
    internal int AggressorSlot = -1;
    internal int TargetCpTypeId;
    internal int Region;
    internal int Status;
    internal string Sweetener = "none"; // "none" or "open_doors"
    internal int BaseFee;
    internal int ClientPaid;
    internal int PostedTurn;
    internal int AcceptedTurn;
    internal int DeadlineTurn;

    // Witness & runtime state (N11: spawns/marks wait until Brann reaches witness)
    internal Npc Witness;
    internal bool WitnessReached;
    internal float TargetX;
    internal float TargetY;
    internal int Progress;
    internal bool AlertedAggressor;

    // Dynamic marks / spawned units owned by this contract (cleaned on every end!)
    internal List<unit> Spawns = new();
    internal List<effect> Effects = new();
    internal List<fogmodifier> FogMods = new();
    internal string Site = "";     // 0.89.1: the dig site drawn for THIS contract
    internal string SecondSite = "";
    internal bool DigStarted;
    internal MarkSet Marks;        // 0.89.1: the places Brann works at (Contracts/MarkSet.cs)
    internal int Stage;            // 0.89.1: step of a contract with several stages
    internal float StageAt;        // clock of the last stage change / next event
    internal float Seconds;        // counted time (wards burning, water carried)
    internal bool GoalReached;     // 0.89.1: only the finding is still to be chosen
    internal int Finding = -1;
    internal bool Forced;          // -testkit post: the client is not in distress, so he cannot recover from it either
    internal bool LeaguePaid;      // D13 / Correction H: League-funded starter contract (0 gold taken from client)
    internal bool HasMadeProgress; // B7: Brann actually began work before distress auto-stabilised
    internal bool TurnLeftWarned;  // Section 3: 1-turn-left warning sound played once
    internal bool LongMode;        // Section 5: snapshot of Features.BrannLongContracts at accept
    internal bool Arrived;         // Correction B: enemies, wagons, waves & hold timers start only on arrival (<=1200)
    internal int Twist;            // 0=none, 1=Rush, 2=Elite, 3=Night work
    internal bool WitnessSpoke;    // Witness speaks once within 600; no meeting needed
    internal bool PreyCredited;    // OP-4: only Brann's or client's kill counts
    internal bool Wave2Spawned;    // EV-2: second wave at 10 s
    internal unit Prey;            // OP-4: the pack leader

    internal const int TwistNone = 0;
    internal const int TwistRush = 1;
    internal const int TwistElite = 2;
    internal const int TwistNight = 3;

    internal string TwistSuffix() => Twist == TwistRush ? " [Rush]"
      : Twist == TwistElite ? " [Elite]"
      : Twist == TwistNight ? " [Night]" : "";
    internal List<unit> Targets = new();      // wagons (TH-2), matriarchs (EV-5), ward stones (TH-3)
    internal List<float> TargetUntil = new(); // TH-2: the clock at which a wagon is through; TH-3: when a stone may be lit again
    internal float RoadAx;
    internal float RoadAy;
    internal float RoadBx;
    internal float RoadBy;
    internal int WagonsSpawned;
    internal int WagonsKilled;
    internal bool ConvoySeen;      // EV-4: a convoy left while the contract ran
    internal bool LentCloak;
    internal int AllyTargetSlot = -1;

    // F9 Quest handles
    internal ContractQuest BrannQuest;

    // what Brann has to do now (F9)
    internal string StepText = "Meet the witness at the contract site";
    internal string PlaceName = "";  // 0.89.2: "Ratchet, South Kalimdor" (Contract Board)
    internal float AcceptedClock;

    internal void Step(string text)
    {
      StepText = text;
      BrannQuest?.UpdateStep(text);
    }

    internal void PingBrann(float x, float y)
    {
      AdventurerUtil.PingForBrann(x, y);
    }
  }
}
