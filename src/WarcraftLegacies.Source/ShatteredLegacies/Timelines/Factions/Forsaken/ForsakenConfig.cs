namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken
{
  // Data of the Forsaken (0.54 / 0.55, Quel'thalas' betrayal, DESIGN.md "Timelines" P3 / D3 / D4). Their
  // objects are copied from the 24p map (ForsakenObjects.g.cs, tools/shattered-legacies/content/import_24p.py).
  internal static class ForsakenConfig
  {
    internal const string Name = "Forsaken";

    // 0.82.0 (TODO N14): Vengeance Landing in Howling Fjord (verified open +-256 flat buildable clearing 576 u north
    // of Howling Fjord CP n02J, clear of wolf creeps). Replaces the old Northrend Altar start (-1340, 20171).
    internal const float StartX = 6784f;
    internal const float StartY = 15360f;
    internal const float BetrayalDecisionSec = 180f; // 0.82.0 (TODO C2): 3-minute timer bar for human Quel'thalas

    internal const int SylvanasBanshee = 1431986481; // UZa1 The Banshee (tools/shattered-legacies/content/forsaken_heroes.py)
    internal const int SylvanasDarkRanger = 1431986482; // UZa2 The Dark Ranger
    internal const int SylvanasQueen = 1431986483;   // UZa3 Queen of the Forsaken
    internal const int DarkLadysCommand = 1096446774; // AZs6 (0.79.0): her second ultimate, C'Thun's Inspire Madness
    internal const int EtherealWalk = 1096446772;    // AZs4 (Berserk's speed; the code adds Ethereal and phasing)
    internal const int Ethereal = 1097167980;        // Aetl (stock "Ethereal")
    internal const float EtherealWalkDuration = 20f; // Ghostform (0.57, maintainer)
    internal const int BansheeRise = 1381659441;     // RZs1 condition "Sylvanas reaches level 6" (forsaken_heroes.py)
    internal const int RiseLevel = 6;                // 0.57: the other troop buildings (Laboratory, Archive, Harbor)

    // 0.57 (maintainer), Free Will: Sylvanas level 10, the Scourge's "The Culling" done, and the Lich King's grip
    // broken -- the Scourge holds fewer than 10 CPs (while it holds 10, it keeps the Forsaken)
    internal const int ScourgeGripControlPoints = 10;
    internal const int FreeWillSelfControlPoints = 10; // 0.88.0: Forsaken with >= 10 CPs can break free even when Scourge is strong
    internal const string CullingQuest = "The Culling";

    // 0.82: the Undercity is the 24p map's (WL 24p 1.18a), copied into the north-west corner of the void
    // (tools/shattered-legacies/terrain/copy_area.py, offset 0, +6912 -- FEATURES.md "Void dungeons"). Walkable inside
    // -28672 .. -25856 / 21248 .. 24704 (0.81.3: -13568 .. -10752 / -31744 .. -28288); the rectangle also takes in its
    // wall. Its 24p spots: ForsakenUndercity.
    // 0.81.1: moved to the bottom of the void, east of the Deadmines (+11136, -52992: void_layout_0811.py); 0.81.2: 2432
    // east (void_layout_0812.py); 0.81.3: 1536 further east (void_layout_0813.py: room for Azjol-Nerub's gate hall)
    internal const float UndercityMinX = -13568f;
    internal const float UndercityMinY = -31872f;
    internal const float UndercityMaxX = -10624f;
    internal const float UndercityMaxY = -28160f;
    internal const float UndercityShiftY = -46080f; // 24p y + this = our y
    internal const int SylvanasRanger = UNIT_HVWD_RANGER_GENERAL_OF_SILVERMOON_QUELTHALAS; // Quel'thalas' Sylvanas

    // 0.55 (maintainer): the old faction keeps its gold and lumber; the Forsaken start with this (no abuse by dying)
    internal const int StartGold = 500;
    internal const int StartLumber = 0;

    internal static int[] StartUnits = { ForsakenObjects.Acolyte, ForsakenObjects.Acolyte, ForsakenObjects.Acolyte };

    // Sylvanas' phases (maintainer): 1 the Banshee (start) -> level 6: 2 the Dark Ranger, the Forsaken leave the
    // Scourge -> Lordaeron City taken: 3 Queen of the Forsaken. (Phase 0 is Quel'thalas' Ranger-General.) 0.56: one
    // hero type per phase (WC3 cannot change which skills a hero learns).
    internal static int[] PhaseHeroes = { SylvanasRanger, SylvanasBanshee, SylvanasDarkRanger, SylvanasQueen };
    internal const int FreeWillLevel = 10; // 0.57 (maintainer): was 6
  }
}
