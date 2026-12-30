namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.4: Static definitions for Brann's 18 talents (6 rows x 3 choices), smooth Lv 3/6/9/12/15/18 curve,
  // mutually exclusive Row-4 Companion Specialists (Devilsaur / Glibb / Clockwork Guardian) paired with
  // Bronzebeard's Brown Bear, and modest non-overlapping Patch 3.0 native stat passives.
  internal static class BrannTalentDefs
  {
    internal const int Rows = 6;
    internal const int Cols = 3;
    internal const int Count = 18;

    // Row 1 (Lv 3): Opening Moves
    internal const int RainOfLead = 0;
    internal const int DwarvenGrit = 1;
    internal const int AncientVigil = 2;        // Bronzebeard's Bond
    // Row 2 (Lv 6): Boss-Hunter's Craft
    internal const int CrackTheShell = 3;
    internal const int WeakPointSavant = 4;
    internal const int RunedCarapace = 5;       // Runed Hide
    // Row 3 (Lv 9): Expedition Mastery
    internal const int MasterArchaeologist = 6;
    internal const int LeagueQuartermaster = 7;
    internal const int Trailblazer = 8;
    // Row 4 (Lv 12): Companion Specialists (Mutually Exclusive — fight alongside Bronzebeard's Bear)
    internal const int RhythmicVolley = 9;      // + Brann's Epic Egg (Devilsaur - Damage)
    internal const int ExplorersResilience = 10; // + Glibb, Loyal Ape (Heal/Support)
    internal const int TwinWatchers = 11;       // Clockwork Guardian (Utility/Control)
    // Row 5 (Lv 15): Veteran's Edge
    internal const int Marksmanship = 12;
    internal const int HeightenedReflexes = 13;
    internal const int AegisOfTheKeepers = 14;  // Loyal Protector
    // Row 6 (Lv 18): Heart of the Alliance
    internal const int FieldHospital = 15;
    internal const int ExplorersBanner = 16;
    internal const int LeaveNoDwarfBehind = 17;

    internal static int[] UnlockLevels = { 3, 6, 9, 12, 15, 18 };
    internal static int[] SavantLevels = { 3, 7, 11, 15 };
    internal static int[] BotPicks = { 2, 2, 1, 2, 2, 0 };

    internal static string[] RowTitles =
    {
      "Lv 3 - Opening Moves",
      "Lv 6 - Boss-Hunter's Craft",
      "Lv 9 - Expedition Mastery",
      "Lv 12 - Companion Specialist",
      "Lv 15 - Veteran's Edge",
      "Lv 18 - Heart of the Alliance",
    };

    internal static string[] Names =
    {
      "Rain of Lead", "Dwarven Grit", "Bronzebeard's Bond",
      "Crack the Shell", "Weak Point Savant", "Runed Hide",
      "Master Archaeologist", "League Quartermaster", "Trailblazer",
      "Brann's Epic Egg", "Glibb, Loyal Ape", "Clockwork Guardian",
      "Marksmanship", "Heightened Reflexes", "Loyal Protector",
      "Field Hospital", "Explorer's Banner", "Leave No Dwarf Behind",
    };

    internal static string[] ShortTips =
    {
      "+3% Abil Spd. Attacks cut Q CD (-0.75s/-0.5s). Q +300 Boss / +100 creep / +40 player dmg.",
      "+6 Armor, +6% Resolve, +3% Spell Res. -25% boss beam/trap, -10% creep, -5% player dmg.",
      "+4% Spell Res. Bear lasts 70 s, +15% MS, Provokes every 8 s, Bear Stomp slows 30%.",
      "+5% Crit Dmg. +40% Boss / +15% creep / +8% player dmg. 4th hit shatters (3% Boss HP max 900).",
      "+3% Spell Amp. Weak Point +3 s (8% burst, +50% allies). Q marks Exposed (+15% PvE / +8% PvP).",
      "+5% Spell Res. Bear +45% HP, -40% boss AoE/beam dmg, reflects 35% PvE / 15% player melee.",
      "+4% Mana Eff. Survey CD halved, glitter at 550, 30% chance of 2nd relic, +50% dig XP.",
      "+4% Abil Spd. +1 contract Favor, 40% faster travel, Field Flask 5 sips & Beacon refill.",
      "+8% Resolve, +30 MS, mount channel -1 s, mount CD 4 s, hits under 40 do not dismount.",
      "+4% Crit. Rhythmic Volley stacks + hatches Devilsaur [Dmg] beside Bear (Savage Rend + Bite).",
      "+3% Spell Vamp/Lifesteal. Resilience + summons Glibb [Heal] beside Bear (4% HoT, cleanse, cheer).",
      "+5% Abil Spd, +6% Mana Eff. Summons Clockwork Guardian [Util] beside Bear (True Sight, slow, EMP).",
      "+6% Crit, +4% Spell Crit. 20% Vital Shot crit: 2.75x Boss, 2.0x creep, 1.35x player.",
      "+4% Evasion, +3% Atk Spd. 18% dodge makes next Q free, +40% PvE / +15% player dmg & stun.",
      "+7% Spell Res. Within 650 of companion: redirects 35% dmg. Companion fall heals allies 20% HP.",
      "+5% Spell Amp, +4% Spell Vamp. Beacon heals 16 allies +60% rate, even in combat.",
      "+6% Atk Spd, +4% Spell Amp. Allies in Beacon light gain +15% AS & +25% Boss / +10% creep dmg.",
      "+6% Abil Spd, +10% Resolve. Recall brings 5 allies, 2.5 s channel, +20% speed on arrival.",
    };

    internal static string[] AbilCodes =
    {
      "AZ80", "AZ81", "AZ82",
      "AZ83", "AZ84", "AZ85",
      "AZ86", "AZ87", "AZ88",
      "AZ89", "AZ8a", "AZ8b",
      "AZ8c", "AZ8d", "AZ8e",
      "AZ8f", "AZ8g", "AZ8h",
    };

    // Modest, 100%-distinct native Patch 3.0 passive stat ability IDs (patch3_objects.tsv, zero overlap with each other or presence IDs)
    internal static string[] StatCodesA =
    {
      "ACDw", "AIRy", "ASRu",
      "ACXq", "AAPe", "ASRe",
      "AMEr", "ACDy", "AIRw",
      "ACSu", "ASVr", "ACDt",
      "ACSj", "AIEw", "ASRq",
      "AAPw", "AASy", "ACDu",
    };

    internal static string[] StatCodesB =
    {
      "",     "ASRw", "",
      "",     "",     "",
      "",     "",     "",
      "",     "ALs3", "AMEw",
      "ASCu", "AASs", "",
      "ASVt", "AAPi", "AIRq",
    };

    // Dedicated non-overlapping Patch 3.0 companion presence IDs (while companion is alive within 900 of Brann)
    internal static int PresenceBearId;      // AIR5 (+5% Resolve)
    internal static int PresenceDevilsaurId; // ACSe (+3% Crit Chance)
    internal static int PresenceGlibbId;     // ASVw (+2% Spell Vamp)
    internal static int PresenceClockworkId; // ACDp (+2% Ability Speed)

    internal static int[] AbilIds;
    internal static int[] StatIdsA;
    internal static int[] StatIdsB;
    internal static int[] WorldBossTypeIds;

    internal static void EnsureIds()
    {
      if (AbilIds != null)
      {
        return;
      }

      AbilIds = new int[Count];
      StatIdsA = new int[Count];
      StatIdsB = new int[Count];
      for (var i = 0; i < Count; i++)
      {
        AbilIds[i] = FourCC(AbilCodes[i]);
        StatIdsA[i] = StatCodesA[i] != "" ? FourCC(StatCodesA[i]) : 0;
        StatIdsB[i] = StatCodesB[i] != "" ? FourCC(StatCodesB[i]) : 0;
      }

      PresenceBearId = FourCC("AIR5");
      PresenceDevilsaurId = FourCC("ACSe");
      PresenceGlibbId = FourCC("ASVw");
      PresenceClockworkId = FourCC("ACDp");

      // Matches check_boss_armor.py ALLOWED_DIVINE world bosses + V0-L7R-0N
      WorldBossTypeIds = new[]
      {
        FourCC("U00R"), FourCC("U01Z"), FourCC("UZa7"), FourCC("UZa9"),
        FourCC("U004"), FourCC("Uwar"), FourCC("N023"), FourCC("hZj5"),
      };
    }
  }
}
