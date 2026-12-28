using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Contract definitions, sizes, states and active instance records (BRANN_PLAN.md 4.1-4.6, 5).
  internal static class ContractKind
  {
    internal const int OpenWork = 0;    // OP-*
    internal const int Dwarven = 1;     // DW-* (Ironforge only)
    internal const int Regional = 2;    // TH-* (PvP side effects, Distress >= 35)
    internal const int Event = 3;       // EV-* (EV-4 in Stop 2)
    internal const int Insurgency = 4;  // IN-* (IN-3, IN-7 in Stop 2)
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
    internal int RequiredSteps;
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
    internal int Required;
    internal bool AlertedAggressor;

    // Dynamic marks / spawned units owned by this contract (cleaned on every end!)
    internal List<unit> Spawns = new();
    internal List<effect> Effects = new();
    internal List<fogmodifier> FogMods = new();
    internal float[] MarkX = new float[4];
    internal float[] MarkY = new float[4];
    internal bool[] MarkDone = new bool[4];
    internal float ChannelingSec;
    internal int ChannelingMark = -1;
    internal float NextSpawnAt;
    internal int WagonsSpawned;
    internal int WagonsKilled;
    internal bool LentCloak;
    internal int AllyTargetSlot = -1;

    // F9 Quest handles
    internal ContractQuest BrannQuest;
  }
}
