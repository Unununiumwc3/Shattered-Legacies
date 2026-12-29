namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.2: Static definitions for Brann's 18 talents (6 rows x 3 choices).
  // Kept in its own small class for CSharp.lua local/upvalue limits (LESSONS 7).
  internal static class BrannTalentDefs
  {
    internal const int Rows = 6;
    internal const int Cols = 3;
    internal const int Count = 18;

    // Row 1 (Lv 6): Opening Moves
    internal const int RainOfLead = 0;
    internal const int DwarvenGrit = 1;
    internal const int AncientVigil = 2;
    // Row 2 (Lv 8): Boss-Hunter's Craft
    internal const int CrackTheShell = 3;
    internal const int WeakPointSavant = 4;
    internal const int RunedCarapace = 5;
    // Row 3 (Lv 10): Expedition Mastery
    internal const int MasterArchaeologist = 6;
    internal const int LeagueQuartermaster = 7;
    internal const int Trailblazer = 8;
    // Row 4 (Lv 12): Under Fire
    internal const int RhythmicVolley = 9;
    internal const int ExplorersResilience = 10;
    internal const int TwinWatchers = 11;
    // Row 5 (Lv 14): Veteran's Edge
    internal const int Marksmanship = 12;
    internal const int HeightenedReflexes = 13;
    internal const int AegisOfTheKeepers = 14;
    // Row 6 (Lv 16): Heart of the Alliance
    internal const int FieldHospital = 15;
    internal const int ExplorersBanner = 16;
    internal const int LeaveNoDwarfBehind = 17;

    internal static int[] UnlockLevels = { 6, 8, 10, 12, 14, 16 };
    internal static int[] SavantLevels = { 3, 7, 11, 15 };
    internal static int[] BotPicks = { 2, 2, 1, 2, 2, 0 }; // Ancient Vigil, Runed Carapace, Quartermaster, Twin Watchers, Aegis, Field Hospital

    internal static string[] RowTitles =
    {
      "Lv 6 - Opening Moves",
      "Lv 8 - Boss-Hunter's Craft",
      "Lv 10 - Expedition Mastery",
      "Lv 12 - Under Fire",
      "Lv 14 - Veteran's Edge",
      "Lv 16 - Heart of the Alliance",
    };

    internal static string[] Names =
    {
      "Rain of Lead", "Dwarven Grit", "Ancient Vigil",
      "Crack the Shell", "Weak Point Savant", "Runed Carapace",
      "Master Archaeologist", "League Quartermaster", "Trailblazer",
      "Rhythmic Volley", "Explorer's Resilience", "Twin Watchers",
      "Marksmanship", "Heightened Reflexes", "Aegis of the Keepers",
      "Field Hospital", "Explorer's Banner", "Leave No Dwarf Behind",
    };

    internal static string[] ShortTips =
    {
      "Attacks cut Q CD (-0.75s/-0.5s). Q deals +300 Boss / +100 creep / +40 player dmg.",
      "+6 Armor, -25% boss beam/trap dmg, -10% creep dmg, -5% player dmg.",
      "Watcher lasts 70 s and Provokes creeps every 8 s (slows player enemy AS -15%).",
      "+40% Boss / +15% creep / +8% player dmg. Every 4th hit shatters (3% Boss HP max 900, +90/+45).",
      "Weak Point +3 s (8% Brann burst, +50% allies). Q marks foes Exposed (+15% creep / +8% player).",
      "Watcher +45% HP, -40% boss AoE/beam dmg, reflects 35% PvE / 15% player melee dmg.",
      "Survey CD halved, glitter at 550, 30% chance of 2nd relic, +50% dig XP.",
      "+1 contract Favor, 40% faster travel, Field Flask holds 5 stronger sips & refills at Beacon.",
      "+30 move speed, mount channel -1 s, mount CD 4 s, hits <40 do not dismount.",
      "Same target stacks +8% AS (max +40%, half vs players) & +10% Boss / +4% creep / +2% player dmg.",
      "Below 40% HP: heal 28%/6s + cleanse (65s ICD). Lifesteal 12% Boss / 10% creep / 4% player.",
      "Summons 2 Watchers (70% HP & dmg each). Both block beams, 1st Slam breaks pips.",
      "20% Vital Shot crit: 2.75x vs Bosses, 2.0x vs creeps, 1.35x vs player units/heroes.",
      "18% Evasion. Dodging makes next Q free, +40% PvE / +15% player dmg & longer stun.",
      "Within 650 of Watcher: redirects 35% dmg to Watcher. Watcher death heals allies 20% HP.",
      "Beacon heals 16 allies at +60% rate, and heals in combat (half PvE, quarter PvP).",
      "Allies in Beacon light gain +15% AS and +25% Boss / +10% creep / +6% player dmg.",
      "Recall brings up to 5 nearby allies, 2.5 s channel, +20% speed for 2 s on arrival.",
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

    internal static int[] AbilIds;
    internal static int[] WorldBossTypeIds;

    internal static void EnsureIds()
    {
      if (AbilIds != null)
      {
        return;
      }

      AbilIds = new int[Count];
      for (var i = 0; i < Count; i++)
      {
        AbilIds[i] = FourCC(AbilCodes[i]);
      }

      // Matches check_boss_armor.py ALLOWED_DIVINE world bosses + V0-L7R-0N
      WorldBossTypeIds = new[]
      {
        FourCC("U00R"), FourCC("U01Z"), FourCC("UZa7"), FourCC("UZa9"),
        FourCC("U004"), FourCC("Uwar"), FourCC("N023"), FourCC("hZj5"),
      };
    }
  }
}
