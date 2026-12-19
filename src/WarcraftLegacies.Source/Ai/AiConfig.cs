using System.Collections.Generic;

namespace WarcraftLegacies.Source.Ai;

// ---------------------------------------------------------------------------------------------------------
//  WORLD CONSTANTS  (edit these; every coordinate can be checked in-game with -xy, every CP id is in
//  WL-ControlPoints.txt). Monuments gate the invasion; portal endpoints drive the Legion summon and the
//  Outland node bridge. All teleport/portal visuals use one asset that is confirmed present in the map.
// ---------------------------------------------------------------------------------------------------------
public static class AiWorld
{
  // A real waygate unit (units walking onto it are teleported). This is the map's Dark Portal Waygate
  // 'n036', which FelHorde/Stormwind already use, so its model is confirmed to render. Swap if a patch
  // ever changes it (generic Way Gate 'nwgt' = 1853319028 is the fallback).
  public const int PortalUnitId = 1848652598; // 'n036' Dark Portal Waygate

  // 0.36: n036 carries two Permanent Immolation abilities with a 1000 range -- "Anti Portal Blocking" A01M (units,
  // 5 dps) and A023 (structures, 75 dps). Owned by Neutral Extra, an AI portal burned every player's units in a wide
  // circle. Shrunk to this radius on the AI portals only (landing spots are 300+ away, see AiLegion.LandBeside).
  public const float PortalBurnRadius = 250f;
  // 0.38: minimap icon of the AI portals -- WC3's small neutral-building icon (the one waygates use)
  // 0.39.1: -icontest showed variants 3-6; 6 (this texture) is the small square, 1 (NeutralBuilding.blp) shows nothing
  public const string PortalIconPath = "UI\\Minimap\\MinimapIcon\\MinimapIconGoldmine.blp";
  public const int PortalBurnUnitsAbility = 1093677389;      // A01M
  public const int PortalBurnStructuresAbility = 1093677619; // A023

  // 0.49: the v34 Argus hub constants (bot portal Argus <-> Northrend / Felwood, the Legion's host collected at Felwood,
  // WL's Demon Portal moved beside Quel'Danas) are gone -- the Legion arrives through WL's own Demon Portal at the
  // ritual's caster, and Argus <-> Tomb of Sargeras is a bot pseudo-portal (AiPortals).
  // v34.1: Kul Tiras' starting quest ("The Admiralty of Kul Tiras") crashes in WL's reward code (a '%' in the
  // City of Admirals text breaks WL's text replacement) BEFORE it hands over the base. The AI repairs that
  // step: Neutral-Passive units left in WL's Kul Tiras rescue area (Regions.Kultiras) are rescued for Kul Tiras.
  public const float KulTirasRescueMinX = 704f;
  public const float KulTirasRescueMinY = -10304f;
  public const float KulTirasRescueMaxX = 5856f;
  public const float KulTirasRescueMaxY = -4672f;
  // WL's preplaced interior Demon Portal (n03C) in Antoran -- re-pointed at the exit (from war3mapUnits.doo).
  public const float LegionInteriorX = 20443f;
  public const float LegionInteriorY = -28656f;
  public const int LegionSummonGold = 3000;   // v31: one-time gold for a bot Legion on summon
}

// AUTO-DERIVED from Warcraft Legacies source (branch: main / 4.8.x) -- DATA ONLY, no logic.
// Keyed by faction.Name (exact runtime string). Values are hero unit-type ids as generated
// constants: a WL update that RENAMES or REMOVES a hero fails the build HERE, at the exact line,
// which is the signal to refresh. A WL update that ADDS a hero compiles fine but stays uncovered
// until this file is regenerated -- after any WL update, re-extract heroes from source and diff.
// AiSystem falls back gracefully (skips hero training) for any faction not listed here.
public static class AiConfig
{
  // v30-v32: quests force-completed for BOT factions, so quest-locked CPs / units / heroes become available to
  // bots that never meet the objectives themselves. Matched by the quest's exact Title. Checked every 30 s;
  // fires once, the first time ALL of its set conditions hold (unset = no condition):
  //   AtSec              game time reached (seconds)
  //   UnlessPlayed       that faction is NOT held by a player (don't hand away a played faction's land)
  //   CapitalLost        a capital of this unit type is DEAD or owned by an ENEMY PLAYER (v32: never "neutral")
  //   CpHeldByAlly       this CP is owned by the faction or an ally
  //   CapitalHeldByAlly  a living capital of this unit type is owned by the faction or an ally
  //   MinCps             the faction owns at least this many CPs
  //   HeroAlive          the faction owns a living hero of this unit type (quests whose reward acts on him)
  public static readonly List<QuestRule> QuestRules = new()
  {
    // Dalaran's Greymane Wall (normally: hold Hinterlands + Jintha'Alor + Arathi) -> Gilneas City & co.
    // 0.76.0: "The Greymane Wall" is gone -- Gilneas is Stormwind's fallback now (Timelines/Factions/Gilneas)
    // Stormwind Keep (h00X) destroyed or taken by an enemy -> Galen Trollbane's Stromgarde forces join.
    // v32 fix: the keep is preplaced Neutral-Passive and handed over later; "not Stormwind's" fired at 0:29.
    new QuestRule("Stormwind", "Stromgarde", 0f) { CapitalLost = 1747988568 },
    // Quel'thalas: an Alliance member (Quel'thalas or any ally) holds Hinterlands (n01A) -> Quel'danil Lodge.
    new QuestRule("Quel'thalas", "Quel'danil Lodge", 0f) { CpHeldByAlly = 1848652097 },
    // 0.39: "Shores of Feathermoon" (unlocks Maiev) wants 3 different buildings BUILT in Feathermoon -- bots never
    // build. Done for a bot Sentinels holding Feathermoon (n05U); AiMissions.RunFeathermoon places the 3 buildings.
    new QuestRule("Sentinels", "Shores of Feathermoon", 0f) { CpHeldByAlly = 1848653141 },
    // 0.39.5: Kul Tiras "Continental Outpost" (5 buildings BUILT in Stranglethorn/Westfall) -- done for a bot Kul Tiras
    // once it or an ally (Stormwind) holds Western Stranglethorn; AiMissions.RunContinentalOutpost places the buildings.
    new QuestRule("Kul'tiras", "Continental Outpost", 0f) { CpHeldByAlly = 1848652361 },

    // ---- v32 late-game payoffs ----
    // Thrall becomes the World-Shaman: Frostwolf hold 20 CPs after 30 min, Thrall (Othr) alive.
    new QuestRule("Frostwolf", "The World-Shaman", 1800f) { MinCps = 20, HeroAlive = 1333028978 },
    // Guardian of Tirisfal: Dalaran or an ally holds Karazhan (h00G) after 30 min.
    new QuestRule("Dalaran", "Guardian of Tirisfal", 1800f) { CapitalHeldByAlly = 1747988551 },
    // 0.37: "Line of Succession" (Lordaeron) is no longer forced at 30:00 -- it made the Scourge's "The Culling"
    // impossible (that needs Line of Succession still open when Stratholme falls), so the Scourge never got Arthas.
    // The Ascension: Scourge (or ally) holds Icecrown Citadel (n04R) after 50 min (0.88.0: bumped from 40 min), Arthas (Uear) alive.
    new QuestRule("Scourge", "The Ascension", 3000f) { CpHeldByAlly = 1848652882, HeroAlive = 1432707442 },
  };

  // v32: EARLY quests that expire ("fail") on a WL turn. For BOT factions each still-open one is force-completed
  // during the turn BEFORE it expires (turn N-1, read from WL's own turn counter), one every few seconds so the
  // rewards (rescued bases, heroes) don't all land in the same frame. Expiry turns extracted from the 4.8.2 map
  // script (ObjectiveExpire). Remove a line to let that quest fail for bots.
  public static readonly List<EarlyQuest> EarlyQuests = new()
  {
    new EarlyQuest("Awakening of Stormrage", 8),       // Druids -> Malfurion
    new EarlyQuest("Daughters of the Moon", 8),        // Sentinels
    new EarlyQuest("Hyjal's Rest", 8),                 // Druids
    new EarlyQuest("The Admiralty of Kul Tiras", 8),   // Kul Tiras -> Katherine Proudmoore (chain to Booty Bay)
    // 0.85.5 (maintainer: "the dwarfs have an early-game problem -- they didn't even take the Wetlands"): the Ironforge
    // bot starts at Menethil Harbour with five Masons, no army and no room for a Mustering Hall (no open placement);
    // its first army is these three quests' rewards, which it got only at turns 7-10. Now at turns 2, 3 and 4.
    new EarlyQuest("The City of Invention", 4),        // Ironforge (was 8)
    new EarlyQuest("The Crossroads", 8),               // Frostwolf (8) / Warsong (10) -- earliest used
    new EarlyQuest("The Druid's Rise", 8),             // Druids
    new EarlyQuest("Clear the Outskirts", 10),         // Stormwind
    new EarlyQuest("Gnoll Troubles", 10),              // Stormwind
    new EarlyQuest("Murloc Menace", 3),                // Ironforge (was 10)
    new EarlyQuest("Nethergarde Relief", 10),          // Stormwind
    new EarlyQuest("The Citadel", 10),                 // Fel Horde
    new EarlyQuest("The Scourge of Elwynn", 10),       // Stormwind
    new EarlyQuest("The Spirits of Ashenvale", 10),    // Druids
    new EarlyQuest("Blackrock and Roll", 11),          // Lordaeron
    new EarlyQuest("Coilfang Reservoir", 11),          // Illidan
    new EarlyQuest("Drak'tharon Keep", 11),            // Scourge
    new EarlyQuest("Hearthglen", 11),                  // Lordaeron
    new EarlyQuest("Hearthlands", 11),                 // Lordaeron
    new EarlyQuest("Marauding Ogres", 11),             // Stormwind
    new EarlyQuest("Mountain Village", 5),             // Ironforge (was 11)
    new EarlyQuest("Murloc Troubles", 11),             // Dalaran
    new EarlyQuest("Outskirts", 11),                   // Dalaran
    new EarlyQuest("Return to Outland", 11),           // Illidan
    new EarlyQuest("Shadowfang Keep", 11),             // Dalaran / Gilneas
    new EarlyQuest("Shadows of Silverpine Forest", 11),// Dalaran
    new EarlyQuest("SouthShore", 11),                  // Dalaran / Gilneas
    new EarlyQuest("Temple City of En'kilah", 11),     // Scourge
    new EarlyQuest("The Cape of Stranglethorn", 11),   // Illidan
    new EarlyQuest("The Defense of Strahnbrad", 11),   // Lordaeron
    new EarlyQuest("The Siege of Silvermoon", 11),     // Quel'thalas
    new EarlyQuest("War of the Spider", 11),           // Scourge
    // Old Gods early quests (Skywall / Black Empire / Ahn'qiraj) -- remove if they make the Old Gods too strong:
    new EarlyQuest("Desolace", 11),
    new EarlyQuest("Feralas", 11),
    new EarlyQuest("Shimmering Flats", 11),
    new EarlyQuest("Slithering Forward", 11),
    new EarlyQuest("The Noxious Lair", 11),
    new EarlyQuest("The Throne of the Four Winds", 11),
    new EarlyQuest("The Vortex Pinnacle", 11),
    new EarlyQuest("The Waking City", 11),
    new EarlyQuest("Titan Jailors", 11),
    new EarlyQuest("Twilight landing", 11),
    new EarlyQuest("The Long March", 12),              // Frostwolf
    new EarlyQuest("To Tame a Land", 13),              // Frostwolf
    new EarlyQuest("Blackrock Unification", 15),       // Fel Horde
    new EarlyQuest("Ratchet Outpost", 15),              // Orcish Horde (0.84.0 N58)
    new EarlyQuest("Rebuild the Echo Isles", 10),       // Darkspear Tribe (0.88.0 reworked Echo Isles start)
    new EarlyQuest("Stonemaul Champion", 12),           // Tauren Tribes (0.84.0 N72)
  };

  // v32: a perma-dead legend that WL brings back in a NEW FORM is removed again when a BOT owns it.
  // 0.74.0 (maintainer): empty -- bots keep WL's mechanic like players: Cenarius returns as his revivable ghost
  // (E00H, CenariusGhost) after his first death. Was: E00H (v32, Cenarius stayed dead for bots).
  public static readonly HashSet<int> BannedNewForms = new();

  // v32: Ragnaros summoning pedestal (n02B). WL's neutral quest "Lord of the Firelands" completes when a hero
  // of level >= 10 stands in its rect; the pedestal then belongs to that hero's owner. A bot that owns one of
  // 0.35.2: the first bot whose best hero has reached RagnarosHeroLevel sends it (no level raising; the trigger CP
  // list below is no longer used).
  // Blackrock Depths itself starts Neutral-Passive (uncapturable), so its graph neighbours also count.
  public const int RagnarosPedestalId = 1848652354;   // n02B
  public const float RagnarosX = 12352f;
  public const float RagnarosY = -10624f;
  public const int RagnarosHeroLevel = 12;
  public const int RagnarosRequireCpId = 1848652340; // 0.38: n024 Blackrock Depths -- the bot must control it
  public static readonly List<int> RagnarosTriggerCps = new()
  {
    1848652340, // n024 Blackrock Depths
    1848652376, // n02X Searing Gorge
    1848652082, // n012 Burning Steppes
  };

  // v32: Lordaeron's Capital Palace (h000) and Lordaeron City (n01G): taken by a bot Legion while it is still
  // allied to the Scourge -> handed to the Scourge (the Scourge, not the demons, sacks the capital).
  public const int CapitalPalaceId = 1747988528;
  public const int LordaeronCityCpId = 1848652103;

  // 0.37-0.81.2: Old Gods rift (removed in 0.81.3; the constants stay for the tools)
  public static readonly List<string> OldGodsFactions = new() { "Ahn'qiraj", "Black Empire" };
  public const int NordrassilCpId = 1848652112;             // n01P -- an Old Gods faction taking it opens the rift
  public const float RiftMawX = -27768f;                    // 0.39.5: landing ring fully clear (Highlands -> Maw failed)                    // Maw of Gor'ma end (Black Empire realm, west edge)
  public const float RiftMawY = -7864f;                     // 0.38: 530 south -- the old spot stood on a Silithid
                                                            // archway + obelisk (doodads block ground units)
  public const float RiftHighlandsX = 22545f;               // Twilight Highlands end, beside the preplaced n07E
  public const float RiftHighlandsY = -4684f;               // 0.45.0: 100 north of n07E (-4784) -- the maintainer
                                                            // found this east end not working in game (the west end
                                                            // works); the n07E removal (300 range) still finds it
  public const int RiftPreplacedPortalType = 1848653637;    // n07E -- removed when the real end is created there

  // 0.37: Sulfuron Spire -- when Skywall's "Fireland Invasion" completes, each Old Gods BOT faction gets one
  // barracks beside the Spire so its troops also spawn there. Spots west/south-west of Regions.SulfuronSpire,
  // footprint walkable and clear of preplaced units (tools/shattered-legacies/ai/map_query.py).
  public const string FirelandQuestTitle = "Fireland Invasion";
  public static readonly float[] SulfuronSpotX = { -11550f, -11392f, -12127f };
  public const int SulfuronCpId = 1848660816; // 0.39.3: n0SP, goes to Skywall at the Fireland Invasion
  public static readonly float[] SulfuronSpotY = { 4927f, 4339f, 4458f };

  // 0.36: named graph gates (AiGates.OpenNamedGates)
  // 0.38.1: the Yogg-Saron prison (yLL4) and its "Free Yogg-Saron" spell (LLLN, channel with order "selfdestruct")
  public const int YoggPrisonType = 2035043380;
  public const float YoggPrisonX = 4160f;
  public const float YoggPrisonY = 23424f;
  public const string YoggReleaseOrder = "selfdestruct";
  // 0.38.1: Terrordale goes to the Scourge when WL's "Plague of Undeath" rescues the Stratholme Scourge base around it
  // 0.39.5: Kul Tiras' outpost buildings (Garrison x2, School of the Tides, Town Hall, Workshop) at Western Stranglethorn
  public const int WesternStranglethornCpId = 1848652361;
  public static readonly int[] ContinentalOutpostTypes = { 1747990098, 1747990098, 1747990353, 1747990066, 1747990352 };
  public const int EmeraldPortalUnitType = 1848653638; // n07F
  // 0.39.5: CPs handed to the Scourge when "Plague of Undeath" lands: Terrordale, Deathknell (new CP n1B2)
  public static readonly int[] PlagueHandoverCps = { 1848661060, 1848721970 };
  public const string PlagueQuestTitle = "Plague of Undeath";
  // 0.38.1: Old Gods rift, second trigger: the Maw of Gor'ma held by a non-Old-Gods faction and N'Zoth dead
  public const int MawCpId = 1850560327;
  public const int NZothType = 1429221722;            // U01Z, Black Empire's immobile Old God (Essential)
  public const string BookQuestTitle = "Book of Medivh";

  // 0.76.0: quests the quest runner (AiQuestRunner) leaves alone -- they have their own bot code. Hero visits
  // (HeroVisits) are skipped anyway.
  public static readonly HashSet<string> QuestRunnerSkip = new()
  {
    BookQuestTitle,          // AiRitual carries the Book and channels the summoning
    "Under the Burning Sky", // the Legion's summoning (AiRitual)
    "Lord of the Firelands", // the Ragnaros mission (AiMissions.RunRagnarosMission)
  };
  // 0.39: Feathermoon -- 3 building spots in Regions.FeathermoonUnlock (first = maintainer's spot; walkable, clear)
  public const int FeathermoonCpId = 1848653141;
  public static readonly float[] FeathermoonSpotX = { -20316f, -20736f, -20160f };
  public static readonly float[] FeathermoonSpotY = { -9904f, -9888f, -9504f };
  // 0.39: when the Scourge's "Plague of Undeath" lands, a bot Legion's army is moved to Alterac Mountains
  public const int AlteracCpId = 1848652089;
  public const int GilneasCityCpId = 1848652854;           // "greymane" opens when a player owns it
  public const string TombQuestTitle = "Tomb of Sargeras"; // "tomb" opens when this shared quest is complete

  // v31: extra share of the flat bot gold subsidy (SimpleBot.BotGoldBonus) per faction, in percent.
  // Scourge/Legion were losing to the Alliance -> +50%. Factions not listed get 100%.
  public static readonly Dictionary<string, int> FactionGoldPct = new()
  {
    { "Scourge", 150 },
    { "Legion", 150 },
  };

  // v31: a bot hunts one specific unit (by TYPE id, searched once near X/Y) from AtSec until it is dead.
  // Replaces the old xy "one-shot" force for Sapphiron, which sent 6 units that the next army order recalled.
  public static readonly List<KillTarget> KillTargets = new()
  {
    new KillTarget("Scourge", "Sapphiron", 1969382514 /* 'ubdr' */, -2633f, 18715f, 1200f, 180f),
    // v32: Murmur (n03T, Outland, lvl 9) -- Fel Horde clears it inside the first 10 minutes.
    new KillTarget("Fel Horde", "Murmur", 1848652628 /* 'n03T' */, -74f, -30990f, 1500f, 360f),
  };

  // 0.35.2: HERO VISITS -- a bot sends its best hero to a quest location and keeps it there until the quest is
  // complete (the hero leaves the army for that time). Gives up after 8 min and tries again 5 min later.
  // 0.36: optional fields (object initializer):
  //   Hero          the visit needs THIS legend (LegendaryHero.Name, any form) instead of the bot's best hero
  //   LastObjective send only when every other objective of the quest is complete (turn timers, capitals, ...)
  //   SameLandmass  send only while the hero already stands on the target's landmass (no route across the sea)
  // Shared quests (Faction "") send one hero at a time, all bots together -- only one can complete them.
  // Targets: centre of the quest's Regions.X rectangle (src/WarcraftLegacies.Source/Regions.g.cs), moved to the
  // nearest walkable point where needed (checked with tools/shattered-legacies/ai/map_query.py).
  public static readonly List<HeroVisit> HeroVisits = new()
  {
    // Yogg-Saron: hero level 14 in the Prison of Yogg-Saron (Regions.YoggSaronPrison). 0.38.1: only for a bot that
    // holds Storm Peaks (n02S). Afterwards the bot owns the prison and casts "Free Yogg-Saron" (AiMissions.RunYogg);
    // Yogg appears as a boss and is killed by the Storm Peaks holder (ClearArea "Yogg-Saron", Val'anyr).
    new HeroVisit("The Beast With a Thousand Maws", "", 14, 1848652371, 4080f, 23408f),
    // Fel Horde "Ash and Smoke": a unit in Shadowmoon Valley (Regions.ShadowmoonBaseUnlock) + Terokkar Forest held
    new HeroVisit("Ash and Smoke", "Fel Horde", 0, 1848652372, 2816f, -30336f),
    // 0.36: Tomb of Sargeras (shared): turn 15 + any level-10 hero at Regions.Sargeras_Entrance. Opens the Tomb
    // and the graph gate "tomb". Broken Isles only (reached by the Azsuna ship).
    new HeroVisit("Tomb of Sargeras", "", 10, 0, -736f, 8336f) { LastObjective = true, SameLandmass = true },
    // 0.36: Dalaran "The Soul Gem": Jaina at Caer Darrow (Regions.CaerDarrow) while Dalaran controls Caer Darrow.
    new HeroVisit("The Soul Gem", "Dalaran", 0, 0, 14832f, 6896f) { Hero = "Jaina Proudmoore", LastObjective = true },
    // 0.36: Kul Tiras "Old Hatreds": Daelin Proudmoore in Hellfire (Regions.HellfireUnlock). Kul Tiras -> ship ->
    // Stormwind -> Dark Portal; WC3's pathing uses the waygates. Gives up after 8 min if he can't get there.
    // 0.37: level 10 first -- the 0.36 test sent him at level 1 from 1:00 on; he died on the way every time.
    new HeroVisit("Old Hatreds", "Kul'tiras", 10, 0, 1120f, -26112f) { Hero = "Daelin Proudmoore" },
    // 0.37: Legion "Twilight of the Gods": Archimonde must ENTER Regions.ArchimondeChannel (centre -9952,10848, next
    // to the World Tree) -- that starts WL's 420 s channel. Sent once the Legion holds Nordrassil (n01P), so his
    // army is around. Not re-ordered while standing there (an order would break the channel).
    new HeroVisit("Twilight of the Gods", "Legion", 0, 1848652112, -9952f, 10848f) { Hero = "Archimonde" },
    // (0.37: "Lone Wanderer" / "Jailor of the Damned" removed -- Frostwolf never reaches Northrend.)
    // 0.38: Legion "Book of Medivh": once Dalaran's capital is dead (LastObjective), a Legion hero goes to the pedestal
    // (Regions.BookOfMedivhDalaran; for the Legion any unit counts) -> it carries the Book -> 0.49: it casts WL's
    // ritual there (AiRitual) -- the Demon Portal opens where it stands.
    new HeroVisit("Book of Medivh", "Legion", 0, 0, 9456f, 5040f) { LastObjective = true, AtBookPedestal = true },
    // 0.49: the Scourge too (lore: Kel'Thuzad summons Archimonde with the Book) -- WL wants a level-12 hero for every
    // faction but the Legion. Kel'Thuzad's own copy of the ritual is NOT used: only the Book summons.
    // 0.50: bots need no level 12 (maintainer): any hero goes once only the hero objective is open, and AiRitual
    // completes the bot's own Book quest when it stands at the pedestal (WL's level objective is not changed).
    new HeroVisit("Book of Medivh", "Scourge", 0, 0, 9456f, 5040f) { LastObjective = true, AtBookPedestal = true },
    // 0.39: Frostwolf "A Feast for Our Kin": Cairne into Highmountain (Regions.Highmountain_Unlock), only while the
    // Frostwolf or an ally holds Stormheim (n05Z)
    new HeroVisit("A Feast for Our Kin", "Frostwolf", 0, 1848653146, 2039f, 10926f) { Hero = "Cairne Bloodhoof", AllyCp = true },
    // 0.39: Sentinels "Vault of the Wardens": Maiev ENTERS Regions.VaultoftheWardens -> WL's channel (not re-ordered
    // while there, see AtTarget)
    new HeroVisit("Vault of the Wardens", "Sentinels", 0, 0, -2272f, 4000f) { Hero = "Maiev Shadowsong" },
    // 0.39.6: Fel Horde "Gul'dans Legacy": a level-12 hero to Gul'dan's corpse in the Tomb of Sargeras
    // (Regions.GuldansCorpse) -- only once the Tomb is open; the army escorts the hero (the Tomb's guards kill a lone
    // hero). 0.46.2: no CP requirement any more -- Broken Shore (n1A6) was a fork CP, removed with the WL CP restore.
    new HeroVisit("Gul'dans Legacy", "Fel Horde", 12, 0, -672f, 9936f) { WithArmy = true, RequireGate = "tomb" },
  };

  // v34.2: AREA CLEARS (one-shot): the bot that owns TriggerCpId sends its army to kill every Neutral Hostile
  // unit within Radius of X/Y (nearest first), once per game. Gives up after 8 min.
  public static readonly List<ClearArea> ClearAreas = new()
  {
    new ClearArea("the Oculus", 1848652336 /* n020 Tanaris */, -9103f, -15943f, 1200f),
    // (0.39.3: "the Nexus" area clear removed -- the Nexus is a CP now, bots attack it through the graph)
    // 0.37: Ramzes the Horror (h0BD, carries an artifact) and his centaur guards, by whoever holds Desolace -- only
    // while Ramzes is alive (RequireType).
    new ClearArea("Ramzes the Horror", 1848652121 /* Desolace */, -20185f, -4704f, 450f) { RequireType = 1747993156 },
    // 0.38: the green dragons of the Nightmare, by whoever holds the neighbouring CP, only while the dragon lives
    new ClearArea("Ysondre", 1848656457 /* Shrine to Malorne */, -8240f, 9090f, 450f) { RequireType = 1848652888 },
    new ClearArea("Taerar", 1848652343 /* Feralas */, -17908f, -6308f, 450f) { RequireType = 1848652883 },
    // 0.38.1: Yogg-Saron (U02C) once a bot released him from his prison -- by whoever holds Storm Peaks
    new ClearArea("Yogg-Saron", 1848652371 /* Storm Peaks */, 3995f, 23488f, 700f) { RequireType = 1429221955 },
  };

  // v31: neutral CPs handed to a BOT faction at a game time (creeps around each are removed so they can't
  // retake it). Only CPs still owned by Neutral Hostile are granted. No graph needed.
  public static readonly List<CpGrant> CpGrants = new()
  {
    // v34: Illidan's Broken Isles grant removed -- Illidan plays from Outland; the Broken Isles are now ordinary
    // Kalimdor island nodes reached by ship (lore-fitting connection: to do).
  };

  // Standard combat upgrades (weapons / armor / defense), by raw code. Granted to every bot, scaling
  // with game time. A code a faction's units don't use is a harmless no-op.
  public static readonly List<int> CombatUpgrades = new()
  {
    1382575461, // Rhme  Forged Weaponry (melee/attack)
    1382572402, // Rhar  Armor Plating
    1382576745, // Rhri  (piercing/defense)
    1382572387, // Rhac  (artillery/defense)
    1383031154, // Roar  Orc Armor
    1383036772, // Rowd  (orc defense)
    1382379106, // Renb  (elf defense)
    1382380147, // Rers  (elf defense)
  };

  public static readonly Dictionary<string, List<int>> Heroes = new()
  {
    { "Ahn'qiraj", new List<int> { UNIT_E005_THE_PROPHET, UNIT_U00Z_OBSIDIAN_DESTROYER, UNIT_U02S_ANCIENT_SAND_WORM } },
    { "Black Empire", new List<int> { UNIT_E01D_HARBINGER_OF_NY_ALOTHA_NZOTH, UNIT_U00P_LIEUTENANT_OF_N_ZOTH_NZOTH, UNIT_U02B_N_RAQI_ABERRATION_NZOTH } },
    { "Dalaran", new List<int> { UNIT_H09N_MATRIARCH_OF_TIRISFAL_DALARAN, UNIT_HAAH_THE_FALLEN_GUARDIAN_DALARAN, UNIT_HANT_GRAND_MAGUS_OF_THE_KIRIN_TOR_DALARAN, UNIT_HJAI_ARCHMAGE_OF_DALARAN_DALARAN } },
    { "Druids", new List<int> { UNIT_E00A_ANCIENT_GUARDIAN_DRUIDS, UNIT_ECEN_DEMIGOD_OF_THE_NIGHT_ELVES_DRUIDS, UNIT_EFUR_ARCHDRUID_DRUIDS, UNIT_H04U_DEMIGOD_DRUIDS } },
    { "Fel Horde", new List<int> { UNIT_N03D_WARCHIEF_OF_THE_FEL_HORDE_FEL, UNIT_NBBC_WARCHIEF_OF_THE_BLACKROCK_CLAN_FEL, UNIT_NMAG_LORD_OF_OUTLAND_FEL, UNIT_U02D_DEATH_KNIGHT_LORD_FEL_HORDE } },
    { "Tauren Tribes", new List<int> { UNIT_OCBH_CHIEFTAIN_OF_THE_BLOODHOOF_TAUREN_TRIBES, UNIT_OREX_BEASTMASTER_TAUREN_TRIBES, UNIT_MD25_DARKSPEAR_CHAMPION_TAUREN_TRIBES, UNIT_TP83_GRIMTOTEM_MATRIARCH_TAUREN_TRIBES } },
    { "Orcish Horde", new List<int> { UNIT_OTHR_WARCHIEF_OF_THE_HORDE_FROSTWOLF, UNIT_OGRH_CHIEFTAIN_OF_THE_WARSONG_CLAN_ORCISH_HORDE, UNIT_ORKN_CHIEFTAIN_OF_THE_DARKSPEAR_TRIBE_FROSTWOLF, UNIT_O06L_WARLORD_OF_THE_WARSONG_CLAN_ORCISH_HORDE } },
    { "Frostwolf", new List<int> { UNIT_OCBH_CHIEFTAIN_OF_THE_BLOODHOOF_FROSTWOLF, UNIT_OREX_BEASTMASTER_FROSTWOLF, UNIT_ORKN_CHIEFTAIN_OF_THE_DARKSPEAR_TRIBE_FROSTWOLF, UNIT_OTHR_WARCHIEF_OF_THE_HORDE_FROSTWOLF } },
    { "Gilneas", new List<int> { UNIT_E01E_ANCIENT_GUARDIAN_GILNEAS, UNIT_HHKL_KING_OF_GILNEAS_GILNEAS, UNIT_HPB2_GILNEAN_LORD_GILNEAS, UNIT_TGGN_PRINCESS_OF_GILNEAS_GILNEAS } },
    { "Illidan", new List<int> { UNIT_EEVI_DEMON_HUNTER_ILLIDARI_HYBRID_ILLIDAN, UNIT_HVSH_SEA_WITCH_ILLIDARI, UNIT_NAKA_ELDER_SAGE_ILLIDARI, UNIT_U00S_HIGH_WARLORD_ILLIDARI } },
    { "Ironforge", new List<int> { UNIT_H00S_KING_OF_KHAZ_MODAN_IRONFORGE, UNIT_H028_THANE_OF_AERIE_PEAK_IRONFORGE, UNIT_H03G_EMPEROR_OF_BLACKROCK_IRONFORGE } },
    { "Kul'tiras", new List<int> { UNIT_E016_RULER_OF_HOUSE_WAYCREST_KULTIRAS, UNIT_H05L_LADY_OF_HOUSE_PROUDMOORE_KULTIRAS, UNIT_HAPM_LORD_ADMIRAL_OF_KUL_TIRAS_KULTIRAS, UNIT_U026_MATRIARCH_OF_HOUSE_WAYCREST_KULTIRAS } },
    { "Legion", new List<int> { UNIT_U00L_ENVOY_OF_ARCHIMONDE_LEGION, UNIT_UMAL_THE_CUNNING_LEGION, UNIT_UTIC_THE_DARKENER_LEGION } },
    { "Lordaeron", new List<int> { UNIT_H01J_THE_ASHBRINGER_LORDAERON, UNIT_HARF_HIGH_KING_LORDAERON_HIGH_KING, UNIT_HART_CROWN_PRINCE_OF_LORDAERON_LORDAERON, UNIT_HLGR_GRAND_MARSHAL_SCARLET, UNIT_HUTH_LEADER_OF_THE_SILVER_HAND_LORDAERON } },
    { "Quel'thalas", new List<int> { UNIT_H00Q_KING_OF_QUEL_THALAS_QUELTHALAS, UNIT_H02E_REGENT_OF_QUEL_THALAS_QUELTHALAS_VASSAL, UNIT_H04F_ARCHMAGE_QUELTHALAS, UNIT_HVWD_RANGER_GENERAL_OF_SILVERMOON_QUELTHALAS } },
    { "Scarlet Crusade", new List<int> { UNIT_H00Y_HIGH_GENERAL_SCARLET, UNIT_H08G_GRAND_CRUSADER_SCARLET, UNIT_H08H_HIGH_INQUISITOR_SCARLET, UNIT_H0A2_SCARLET_COMMANDER_SCARLET } },
    // 0.37: Arthas (UEAR, trainable after WL's "The Culling") FIRST -- he was last, so a full roster never got him.
    { "Scourge", new List<int> { UNIT_UEAR_CHAMPION_OF_THE_SCOURGE_SCOURGE, UNIT_N009_REVENANT_SCOURGE, UNIT_N023_LORD_OF_THE_SCOURGE_SCOURGE, UNIT_U001_MASTER_OF_THE_CULT_OF_THE_DAMNED_SCOURGE_NECROMANCER, UNIT_U00A_SCOURGE_COMMANDER_SCOURGE, UNIT_U00M_MASTER_OF_THE_CULT_OF_THE_DAMNED_SCOURGE_GHOST, UNIT_UANB_KING_OF_AZJOL_NERUB_SCOURGE } },
    { "Sentinels", new List<int> { UNIT_E002_GENERAL_OF_THE_SENTINEL_ARMY_SENTINELS, UNIT_E025_LIEUTENANT_OF_THE_WATCHERS_SENTINELS, UNIT_ETYR_HIGH_PRIESTESS_OF_ELUNE_SENTINELS, UNIT_EWRD_LEADER_OF_THE_WATCHERS_SENTINELS } },
    { "Skywall", new List<int> { UNIT_E023_GRAND_VIZIER_SKYWALL, UNIT_U01S_WINDLORD_SKYWALL, UNIT_U02K_LORD_OF_THE_FIRELANDS_SKYWALL, UNIT_UELN_THE_TIDEHUNTER_SKYWALL } },
    { "Stormwind", new List<int> { UNIT_H00R_KING_OF_STORMWIND_STORMWIND, UNIT_H00Z_CROWN_PRINCE_OF_STROMGARDE_STORMWIND, UNIT_H017_HIGHLORD_OF_THE_ALLIANCE_STORMWIND, UNIT_H05Y_LORD_WIZARD_STORMWIND } },
    { "Sunfury", new List<int> { UNIT_H098_SUNFURY_MASTERMIND_QUELTHALAS, UNIT_HKAL_PRINCE_OF_QUEL_THALAS_QUELTHALAS, UNIT_U004_THE_DECEIVER_LEGION, UNIT_U02V_HIGH_ASTROMANCER_SUNFURY } },
    { "The Exodar", new List<int> { UNIT_E01I_AGELESS_ONE_DRUIDS, UNIT_E01J_HIGH_SHAMAN_DRUIDS, UNIT_H09M_THE_NAARU_DRAENEI, UNIT_H09S_HAMMER_OF_THE_LIGHT_DRAENEI } },
    { "Warsong", new List<int> { UNIT_MD25_DARKSPEAR_CHAMPION_WARSONG, UNIT_NMAN_MANNOROTH_THE_DESTROYER_WARSONG_BLOODPACT, UNIT_O005_WARSONG_BATTLEMASTER_WARSONG, UNIT_O06L_WARLORD_OF_THE_WARSONG_CLAN_WARSONG, UNIT_OGRH_CHIEFTAIN_OF_THE_WARSONG_CLAN_WARSONG, UNIT_OPGH_CORRUPTOR_OF_THE_WARSONG_CLAN_WARSONG_BLOODPACT, UNIT_VSWS_HIGH_OVERLORD_OF_THE_KOR_KRON_WARSONG } },
    // Factions of forks register their own list through AiApi.RegisterHeroes (0.39.10).
  };

  // 0.37: a hero type counts as "alive" while one of its LATER forms is alive (same legend, new unit type), so the
  // bot doesn't train the first form again. Arthas: Champion of the Scourge (UEAR) -> Lord of the Scourge (N023,
  // after "The Ascension").
  // 0.81.0: hero types that are phases of ONE hero (owning one = owning all): Sylvanas' three forms (SlBotSetup)
  public static readonly List<int[]> HeroFamilies = new();

  public static readonly Dictionary<int, int> HeroForms = new()
  {
    { UNIT_UEAR_CHAMPION_OF_THE_SCOURGE_SCOURGE, UNIT_N023_LORD_OF_THE_SCOURGE_SCOURGE },
  };

}

// ---------------------------------------------------------------------------------------------------------
// AUTHORED CONTROL-POINT GRAPH  (fill real ids via the in-game -ids overlay; comment every line)
// Edges are undirected: { A, B } means a bot holding A can push to B and vice-versa. A bot walks from the
// CPs it owns to the nearest bordering CP it does NOT own -- so the same graph drives every faction, each
// from its own side. Continents chain linearly (00->01->02...), branch only for detours (a spur just needs
// its one connecting edge; the bot captures it then backtracks). Ids left as 0 are ignored.
public sealed class QuestRule
{
  public readonly string Faction;
  public readonly string Title;
  public readonly float AtSec;
  // optional conditions (set with an object initializer; 0 / "" = not used)
  public string UnlessPlayed = "";
  public int CapitalLost;
  public int CpHeldByAlly;
  public int CapitalHeldByAlly;
  public int MinCps;
  public int HeroAlive;

  public QuestRule(string faction, string title, float atSec)
  {
    Faction = faction;
    Title = title;
    AtSec = atSec;
  }
}

public sealed class EarlyQuest
{
  public readonly string Title;
  public readonly int ExpireTurn;

  public EarlyQuest(string title, int expireTurn)
  {
    Title = title;
    ExpireTurn = expireTurn;
  }
}

public sealed class KillTarget
{
  public readonly string Faction;
  public readonly string Label;
  public readonly int UnitType;
  public readonly float X;
  public readonly float Y;
  public readonly float Radius;
  public readonly float AtSec;

  public KillTarget(string faction, string label, int unitType, float x, float y, float radius, float atSec)
  {
    Faction = faction;
    Label = label;
    UnitType = unitType;
    X = x;
    Y = y;
    Radius = radius;
    AtSec = atSec;
  }
}

public sealed class HeroVisit
{
  public readonly string Quest;      // WL quest title; the visit runs while the bot's faction has it incomplete
  public readonly string Faction;    // "" = any bot that has the quest
  public readonly int MinLevel;      // hero level needed (the bot WAITS for it -- no level raising)
  public readonly int RequireCpId;   // 0 = none; else the bot must own this CP (or capital, 0.36) first
  public readonly float X;
  public readonly float Y;
  public string Hero = "";          // 0.36: LegendaryHero.Name the visit needs ("" = the bot's best hero)
  public bool LastObjective;        // 0.36: wait until every other objective of the quest is complete
  public bool SameLandmass;         // 0.36: only while the hero is on the target's landmass
  public bool AllyCp;               // 0.39: RequireCpId may also be held by an ally
  public bool WithArmy;             // 0.39.6: only with the army close by; the nearby army escorts the hero
  public string RequireGate = "";   // 0.39.6: graph gate that must be open (e.g. "tomb")
  public bool AtBookPedestal;       // 0.50: X / Y = where WL placed the Book of Medivh (Dalaran or Gilneas)

  public HeroVisit(string quest, string faction, int minLevel, int requireCpId, float x, float y)
  {
    Quest = quest;
    Faction = faction;
    MinLevel = minLevel;
    RequireCpId = requireCpId;
    X = x;
    Y = y;
  }
}

public sealed class ClearArea
{
  public readonly string Label;
  public readonly int TriggerCpId;
  public readonly float X;
  public readonly float Y;
  public readonly float Radius;

  public int RequireType;            // 0.37: != 0 -> only while a living unit of this type is in the area

  public ClearArea(string label, int triggerCpId, float x, float y, float radius)
  {
    Label = label;
    TriggerCpId = triggerCpId;
    X = x;
    Y = y;
    Radius = radius;
  }
}

public sealed class CpGrant
{
  public readonly string Faction;
  public readonly float AtSec;
  public readonly List<int> CpIds;

  public CpGrant(string faction, float atSec, List<int> cpIds)
  {
    Faction = faction;
    AtSec = atSec;
    CpIds = cpIds;
  }
}

// The bot's map data that is not generated: northern nodes, Argus, portals / ferries, gate types, one-shots, events.
public static class AiGraph
{

  // 0.91.0: the control points of the old hand-written "Combined" graph (Northrend, Lordaeron, the Eastern Kingdoms,
  // Outland) -- the graph itself is gone (the route planner uses AiRoutes.g.cs). Kept for one rule only: at the Legion's
  // betrayal its northern CPs go to the Scourge (AiLegion.LegionNorthHandover).
  internal static HashSet<int> NorthernNodes = new()
  {
    1848652882, // Icecrown Citadel
    1848653892, // Icecrown Glacier
    1848657219, // Mord’rethar
    1848652370, // Crystalsong Forest
    1848652371, // Storm Peaks
    1848652592, // Drak'Tharon Keep
    1848651848, // Zul'Drak
    1848652629, // Grizzly Hills
    1848652362, // Howling Fjords
    1848653657, // Venture Bay
    1848652369, // Dragonblight
    1848651847, // Borean Tundra
    1848654152, // En'Kilah
    1848651846, // Sholazar Basin
    1848652102, // Tirisfal Glades
    1848652100, // Silverpine Forest
    1848652098, // Dalaran
    1848653901, // Southshore
    1848652089, // Alterac Mountains
    1848652099, // Strahnbrad
    1848652104, // Andorhal
    1848652852, // Hearthglen
    1848652616, // Brill
    1848652103, // Lordaeron City
    1848652624, // Corin's Crossing
    1848652375, // Tyr's Hand
    1848652887, // Havenshire
    1848652109, // Stratholme
    1848652110, // Tranquillien
    1848652118, // Zul'Aman
    1848652108, // Eversong Woods
    1848652111, // Silvermoon
    1848652622, // Quel'Danas
    1848660801, // Sunsail Anchorage (n0SA, Quel'thalas harbour)
    1848661060, // Terrordale (n0TD, Scourge camp)
    1848660550, // Runestone Falithas (n0RF)
    1848652105, // Caer Darrow
    1848652097, // Hinterlands
    1848657218, // Jintha'Alor
    1848652122, // Arathi Highlands
    1848652107, // Stromgarde
    1848652088, // Durnholde
    1848652087, // Dun Modr
    1848652632, // Grim Batol
    1848654150, // Southern Highlands
    1848653908, // Dragonmaw Port
    1848652886, // Northern Highlands
    1848652086, // Wetlands
    1848653399, // Menethil Harbour
    1848652084, // Dun Morogh
    1848652085, // Ironforge
    1848653400, // Gnomeregan
    1848652083, // Loch Modan
    1848652365, // Northern Badlands
    1848652376, // Searing Gorge
    1848652340, // Blackrock Depths
    1848652082, // Burning Steppes
    1848652101, // Fuselight
    1848652081, // Redridge Mountains
    1848651861, // Swamp of Sorrows
    1848651860, // Nethergarde Keep
    1848656185, // Blasted Lands
    1848651866, // Elwynn Forest
    1848652080, // Stormwind City
    1848652364, // Westfall
    1848651862, // Duskwood
    1848651864, // Stranglethorn
    1848651863, // Zul'Gurub
    1848651852, // Booty Bay
    1848652631, // Jaguero Isle
    1848652361, // Western Stranglethorn
    1848651865, // Deadwind Pass
    1848651859, // Hellfire Peninsula
    1835282482, // East-Zangarmarsh
    1848652366, // Blade's Edge Mountains
    1848652367, // Netherstorm
    1848656727, // Farahlon
    1848653649, // Area 52
    1835282481, // West-Zangarmarsh
    1848656726, // Halaar
    1848654169, // Kil'sorrow Fortress
    1848651842, // Nagrand
    1848654168, // Shattrath City
    1848652372, // Terokkar Forest
    1848654166, // Shadowmoon Valley
    1835282483, // Warden's Cage
    1835282484, // Altar of Shatar
    1848651849, // Black Temple
    1848652854, // Gilneas City
    1848653912, // Keel Harbor
    1848652593, // Duskhaven
    1848653398, // Blackwald
    1848651825, // The Sunwell (triggers Legion)
    1848653625, // Sunwell Corrupted
    1848656470, // Drustvar
    1848656471, // Stormsong Valley
    1848652119, // Boralus
    1848656472, // Tiragarde Sound
    1848653644, // Balor (same island, ground path -- v34.1)
    1848651853, // Highbank
    1848653905, // Tol Barad
    1848656454, // Antoran Wastes
    1848656456, // Eredath
    1848656455, // Krokuun
    1848652609, // Nath'raxas Hold
    1848656184, // Nazmir
    1848652890, // restored Kezan (ship)
    1848721717, // 0.39.4: Seradane (new CP n1A5)
    1848721719, // 0.39.4: Dragonmaw Gates (new CP n1A7)
    1848721721, // 0.39.4: Thundermar (new CP n1A9)
    1848721968, // 0.39.4: Sporeggar (new CP n1B0)
    1848721969, // 0.39.4: Sylvanaar (new CP n1B1)
    1848721720, // 0.39.5: Twilight Shore (new CP n1A8)
    1848721970, // 0.39.5: Deathknell (new CP n1B2)
    1848653876, // Tempest Reach (0.39 runtime edge)
  };

  // v34: Argus nodes (Legion home). Among the northern nodes, but never handed to the Scourge at the betrayal.
  // 0.39.7: also used so that only the Legion targets these CPs before the summon (AiSystem, AiLegion).
  // Defined only here -- a second ArgusNodes list in this class breaks the map build (duplicate definition).
  public static readonly HashSet<int> ArgusNodes = new()
  {
    1848656454, // n0BF Antoran Wastes
    1848656456, // Eredath
    1848656455, // Krokuun
    1848652609, // n03A Nath'raxas Hold
  };

  // 0.50: phase "ship" = the bot FERRIES (AiFerries): no waygates any more, pier A / pier B are the harbours, the boat
  // sails the lane of tools/shattered-legacies/ai/gen_lanes.py (AiLanes.g.cs, same order). Re-run gen_lanes.py when a pier moves.
  // v34: physical portals (real waygates -- everyone can use them). Created at game start ("always",
  // "prelegion") or at the Legion summon ("legion"); "prelegion" ones are removed at the summon. A/B order is
  // free; each end lands its travellers on open ground beside the OTHER end. Skin = unit type whose model the
  // waygate shows (ships: "hbot" transport ship; "" = keep the Dark Portal model). Names show on mouse-over.
  public static readonly List<PortalLink> Portals = new()
  {
    new PortalLink(-2391f, 3837f, -4476f, 4880f, "hbot", "Ship to Azshara Coast", "Ship to Azsuna", "ship"),
    // 0.85.1 (terrain/layout_0851.py): WL's Nazjatar moved 6016 north onto The Abyss's spot (Zin-Azshari) -- the
    // Eldarath ferry sails to Zin-Azshari (WL's Nazjatar pier, moved); The Abyss (CP, hydras) moved into the
    // Maelstrom's shallow ring, the Echo Isles ferry docks there (-2250, -2700: map_query area +-64 walkable);
    // Zandalar moved 2048 east, 512 south (the Nazmir piers with it)
    new PortalLink(-6362f, 2171f, -4998f, 1637f, "hbot", "Ship to Zin-Azshari", "Ship to Eldarath", "ship"),
    new PortalLink(-7617f, -4539f, -2250f, -2700f, "hbot", "Ship to The Abyss", "Ship to Echo Isles", "ship"),
    new PortalLink(-2883f, -12543f, -7726f, -14142f, "hbot", "Ship to Gadgetzan", "Ship to Nazmir", "ship"),
    new PortalLink(6507f, -12298f, 7869f, -10014f, "hbot", "Ship to Stormwind", "Ship to Kul Tiras", "ship"),
    // v34.1: Balor <-> Western Stranglethorn. Given as x-4853 y-14342; that point is open sea near Zandalar,
    // while x+4853 y-14342 is walkable on the Kul Tiras island 2000 from Balor -> sign typo assumed.
    new PortalLink(4853f, -14342f, 8447f, -18608f, "hbot", "Ship to Stranglethorn", "Ship to Balor", "ship"),
    new PortalLink(205f, -12463f, -1201f, -9903f, "hbot", "Ship to Kezan", "Ship to Nazmir", "ship"),
    // 0.35.3: Tol Barad <-> Menethil Harbour (both ends checked: island / mainland ground)
    // 0.39.1: mainland end moved to 13007,-2039 (maintainer: the old end was bugged)
    new PortalLink(11356f, -2009f, 13007f, -2039f, "hbot", "Ship to Menethil", "Ship to Tol Barad", "ship"),
    // 0.87.0 (maintainer): east -> west over the islands, not before turn 30 (the early game stays as it is): Kul
    // Tiras (Stormsong coast) <-> Kezan; with Stormwind <-> Kul Tiras and Kezan <-> Nazmir <-> Gadgetzan the bots'
    // armies can cross between the Eastern Kingdoms and Kalimdor. Announced when it opens (AiFerries).
    new PortalLink(1338f, -6112f, 138f, -6662f, "hbot", "Ship to Kezan", "Ship to Kul Tiras", "ship", 30),
    // Event-gated bot transport ship between Azshara Coast and Northrend (opened by KalimdorCrossing; replaces the removed harbor waygate portal).
    new PortalLink(-4476f, 4880f, -8600f, 15400f, "hbot", "Ship to Northrend", "Ship to Azshara Coast", "ship", -1),
    // 0.86.0 (N7): Scarlet Harbour <-> Borean Tundra pier ferry
    new PortalLink(-9296f, 21712f, -8600f, 15400f, "hbot", "Ship to Borean Tundra", "Ship to Scarlet Harbour", "ship"),
    // 0.88.0 (Item H): Alcaz Isle <-> Tel'Abim ferry (shallow ford deepened to ocean)
    new PortalLink(-5632f, -7296f, -4352f, -9856f, "hbot", "Ship to Tel'Abim", "Ship to Alcaz Isle", "ship"),
    // 0.49: the Argus <-> Northrend (prelegion) and Argus <-> Felwood (legion) bot waygates are removed for good.
    // 0.37-0.81.2: the Old Gods rift (Maw of Gor'ma <-> Twilight Highlands) -- removed in 0.81.3 (maintainer).
  };

  // v34: Kul Tiras (Combined), Broken Isles, Zandalar, Nazjatar, The Abyss, Maelstrom (Kalimdor) are wired via
  // ship portals now (Kezan 0.34.2, Tol Barad 0.35.3). Tomb of Sargeras 1848651850: gated edge since 0.36.
  //   Unresolved       : Highbank 1848651853 (island), Balor 1848653644, Whipping Wind 1848653914

  // Gate unit-types (closed AND open variants of every wall-gate family in the map). A gate of these types that a bot
  // owns is kept open (AiBotGates, 0.91.0). A strict id set -- the "DEMON_GATE" unit spawners and the Dark Portal
  // Waygate are deliberately NOT here. (0.77-0.90 also had a switched-off gate REMOVAL; deleted in 0.91.0.)

  // closed forms of the gates (the morph's alternate form Emeu; "unrobogoblin" opens them to normal form Eme1)
  public static readonly HashSet<int> ClosedGateTypes = new()
  {
    1747988555, // h00K Horizontal Wooden
    1747988823, // h01W Elven
    1747989064, // h02H Stormwind Harbour
    1747989067, // h02K Greymane's
    1747989077, // h02U Ahn'Qiraj
    1747989587, // h04S Diagonal Wooden
    1747988546, // h00B Vertical Wooden
  };

  public static readonly List<int> GateTypes = new()
  {
    // WL custom gates use LOWERCASE-h codes (confirmed via -id: h01W 'Elven Gate' = 1747988823). These are the
    // ones actually on the map; the uppercase-H stock codes below are kept too in case any gate uses them.
    1747988555, // h00K Horizontal Wooden (closed)
    1747988556, // h00L Horizontal Wooden (open)
    1747988823, // h01W Elven (closed)  <- confirmed
    1747988824, // h01X Elven (open)
    1747989064, // h02H Stormwind Harbour (closed)
    1747989066, // h02J Stormwind Harbour (open)
    1747989067, // h02K Greymane's (closed)
    1747989069, // h02M Greymane's (open)
    1747989077, // h02U Ahn'Qiraj (closed)
    1747989075, // h02S Ahn'Qiraj (open)
    1747989587, // h04S Diagonal Wooden (closed)
    1747989586, // h04R Diagonal Wooden (open)
    1747988546, // h00B Vertical Wooden (closed)
    1747988533, // h005 Vertical Wooden (open)
    // uppercase-H stock variants (fallback)
    1211117643, // H00K
    1211117644, // H00L
    1211117911, // H01W
    1211117912, // H01X
    1211118152, // H02H
    1211118154, // H02J
    1211118155, // H02K
    1211118157, // H02M
    1211118165, // H02U
    1211118163, // H02S
    1211118675, // H04S
    1211118674, // H04R
  };

  // Nodes the walker passes through but must never capture (so a scripted event can still fire there).
  public static readonly List<int> SkipNodes = new()
  {
    1848652340, // Blackrock Depths -- leave uncaptured so Ragnaros can trigger
  };

  // One-shot objectives: off-path points a bot visits ONCE (destroy/clear) when it owns a nearby CP, then
  // never again. Not graph nodes -- evaluated on the slow wave tick, no scanning. Exclude = faction names
  // that must NOT trigger it (e.g. the Alliance won't smash elven runestones).
  public sealed class OneShot
  {
    public readonly float X;
    public readonly float Y;
    public readonly int NearCpId;              // trigger when a non-excluded bot owns this CP
    public readonly float NearRadius;          // ...or owns any CP within this radius of (X,Y) if NearCpId==0
    public readonly List<string> Exclude;

    public OneShot(float x, float y, int nearCpId, float nearRadius, List<string> exclude)
    {
      X = x; Y = y; NearCpId = nearCpId; NearRadius = nearRadius; Exclude = exclude;
    }
  }

  private static readonly List<string> AllianceFactions = new()
  {
    // v28: exact faction.Name strings -- was "Quel'Thalas" (capital T), which never matched, so a Quel'thalas bot
    // counted as non-Alliance and smashed its own runestones. ("Wildhammer" isn't a WL faction; removed.)
    "Lordaeron", "Stormwind", "Dalaran", "Kul'tiras", "Gilneas", "Ironforge", "Quel'thalas"
  };

  public static readonly List<OneShot> OneShots = new()
  {
    // Elven runestones near Quel'Thalas: destroyed by anyone NOT of the Alliance (one-shot each).
    new OneShot(17408f, 13184f, 0, 5000f, AllianceFactions),
    new OneShot(20480f, 17472f, 0, 5000f, AllianceFactions),
    // (v31: the Sapphiron xy test moved to AiConfig.KillTargets -- found by unit type 'ubdr', hunted until dead.)
  };

  public static readonly List<NodeEvent> Events = new()
  {
    // 0.49: no "legion" events -- the Scourge (or anyone) taking the Sunwell no longer summons the Legion; only the
    // Book of Medivh ritual does (AiRitual). Kind "chat" still works for announcements.
  };
}

public sealed class PortalLink
{
  public readonly float AX;
  public readonly float AY;
  public readonly float BX;
  public readonly float BY;
  public readonly string Skin;   // 4-char unit type code whose model the waygate shows; "" = default model
  public readonly string NameA;  // mouse-over name of the A end
  public readonly string NameB;
  public readonly string Phase;  // "always" | "prelegion" (removed at the summon) | "legion" (created at it)
  public readonly int FromTurn;  // 0.87.0: a ferry that sails from this WL turn on (0 = from the start)

  public PortalLink(float ax, float ay, float bx, float by, string skin, string nameA, string nameB, string phase,
    int fromTurn = 0)
  {
    FromTurn = fromTurn;
    AX = ax;
    AY = ay;
    BX = bx;
    BY = by;
    Skin = skin;
    NameA = nameA;
    NameB = nameB;
    Phase = phase;
  }
}

public sealed class NodeEvent
{
  public readonly int NodeId;
  public readonly string ByFaction;  // faction.Name that must own the node to trigger
  public readonly string Kind;       // "legion" | "chat"
  public readonly string Text;       // for "chat"

  public NodeEvent(int nodeId, string byFaction, string kind, string text)
  {
    NodeId = nodeId;
    ByFaction = byFaction;
    Kind = kind;
    Text = text;
  }
}

