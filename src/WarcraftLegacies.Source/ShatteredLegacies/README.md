# Shattered Legacies -- the fork's own content

**Shattered Legacies: Botified Realm** = Warcraft Legacies **4.8.2** (the last version with the Old Gods) + the bot AI
(`../Ai/`) + this fork's own content (this folder). The fork stays on 4.8.2: changes from WL 5.x come in by
**cherry-pick only**, never by merge (5.x deleted the Old Gods).

Documents of the fork (the bot has its own set in `../Ai/`):

| File | Contents |
|---|---|
| `README.md` | this file: layers, folder map, every change to WL's code and map, ID rule, tools, releasing |
| `TODO.md` | the fork's open work, in order |
| `UPSTREAM.md` | WL 5.x alignment ledger: ported, wanted (bundles), not wanted, the Draenei decision (0.72.0) |
| `AI_AGENTS_CONTEXT.md` | **start here** for AI assistants: repository, way of working, delivery |
| `CHANGELOG.md` | the fork's changes from 0.52 on (older entries: `../Ai/CHANGELOG.md`) |
| `Timelines/TIMELINES.md` | HOW timelines are built: the turning-point model, reused WL mechanics, the faction template, status |
| `Timelines/SCENARIO_CONCEPTS.md` | WHAT is planned: vocabulary, rules, decision register D1-D17, every slot |
| `Timelines/timeline-overview.drawio` | the flow of all timelines (GENERATED, `tools/shattered-legacies/timelines/`) |
| `Timelines/FACTION_UNITS.md` | units and heroes per WL faction (GENERATED, `unit_scan.py --md`) |
| `Timelines/VOID_DUNGEONS.md` | the gated dungeons in the map's void: tool, what is placed where, the void that is left |
| `Content/` | the content index: what the main map, the 24p map and stock WC3 offer, used or not (GENERATED; `Content/README.md`) |

## Layers

```
Shattered Legacies (ShatteredLegacies/)  --AiApi only-->  bot (Ai/)  -->  WL 4.8.2
```

- This code may use the bot, but only through `WarcraftLegacies.Source.Ai.AiApi`. The bot never uses this code and
  contains no fork content, so `Ai/` can be copied into a WL branch as it is (a pull request = `Ai/*.cs` + the `[BOT]`
  hooks). `python3 tools/shattered-legacies/ai/check_refs.py` enforces both directions (LAYER, API).
- Shattered Legacies follows WL's own patterns wherever it can: `Faction` subclasses for new factions, `QuestData` for
  turning points, `FactionChoice` for picks, `ObjectInfo` for object limits, WL's rescue rectangles for hidden bases
  (`Timelines/TIMELINES.md`). Shattered Legacies code then reads like WL code, and cherry-picks work both ways.
- WL is extended by **events, not edits** (`FactionManager.FactionRegistered`, `Faction` events). Where no event
  exists, a one-line `// [SL]` hook -- preferably a generic one WL could take upstream.
- Every project that needs fork code gets a `ShatteredLegacies/` subfolder (planned:
  `src/WarcraftLegacies.Shared/ShatteredLegacies/` for the object limits of new factions); tools live in
  `tools/shattered-legacies/`. Map data cannot have subfolders: it is listed below.

## Folder map

```
ShatteredLegacies/
  ShatteredLegaciesSetup.cs     entry point, called from Setup/GameSetup.cs ([SL]) right after the bot
  Bot/
    SlBotSetup.cs               everything handed to the bot (AiApi): production data, heroes, map title, pick rules
    SlAiData.g.cs               GENERATED (tools/shattered-legacies/ai/gen_ai_data.py): the Kezan buildings' bot data
  Content/                      GENERATED content index: REUSE.md + units / abilities / upgrades / items .tsv
  Dungeons/
  Events/                       0.88: Theramore / Jaina, Kalecgos (The Nexus), creep bosses, elite choices, the
                                Kalimdor <-> Northrend crossing, the quilboar plague (objects: content_088.py)
    VoidDungeons.cs             the void-area dungeons (Nazjatar, Shadowforge, Deadmines, Timbermaw Hold, the Exodar):
                                gates + instances, shut until their fallback opens them (0.83 - 0.87)
    DungeonObjects.g.cs         GENERATED (tools/shattered-legacies/content/void_dungeons.py): their CP types
  Testing/
    TestKit.cs                  "-testkit": spawns a port bundle's heroes / artifacts for a short check (debug only, 0.72.0;
                                "council": Wise Council heroes, 0.80.0)
  Rules/
    ScoreboardLines.cs          the fork's lines on WL's scoreboard (end goals, 0.59; [SL] FactionMultiboard.ExtraLines)
  Timelines/
    TimelineSetup.cs            entry point of the timelines
    TimelineCatalog.cs          one turning-point definition per WL faction (overview: TIMELINES.md section 0; no
                                placeholders since 0.87.1)
    Core/                       the engine:
      TurningPointDef / Kind / Source   what a turning point is
      TurningPointQuest.cs      a turning point as a WL quest (objectives: ObjectiveHqLost + the Hourglass decision)
      ObjectiveHqLost.cs        the trigger "all HQ units lost" as a WL quest objective
      ObjectiveLegendKilledBy.cs  the trigger "<legend> slain by <faction>" (0.54)
      ObjectiveCounter.cs       a count from code (0.58); ObjectiveHoldGold.cs: hold N gold at once (0.59)
      TimelineSystem.cs         attaches the quests (FactionRegistered), HQ checks, bot decisions, effects
      Hourglass.cs              the Hourglass of Fate buildings and their per-player research limits
      HourglassData.g.cs        GENERATED (tools/shattered-legacies/timelines/gen_hourglass.py): its object ids
      Conquest.cs, LastConqueror.cs, ExclusivePath.cs  conquered vassals, their first master, one-claim paths
      Effects/                  SwapFaction, LeaveBehind, StartArea, ChangeTeam, SplitFaction, Spawn, StartCps,
                                TurnLevy, HeroRevival, Instance -- the building blocks of turning points
    Factions/<Faction>/         content per WL faction or new faction -- the template is in TIMELINES.md
      Quelthalas/               Quel'thalas -> WL's Sunfury (QuelthalasFallback, the full-turning-point pilot)
      Forsaken/                 Quel'thalas' betrayal -> the Forsaken (ForsakenBetrayal, the split pilot), the fork's
                                first own faction (ForsakenFaction, ForsakenConfig)
      Kultiras/                 Kul Tiras -> Kezan Enterprise (KultirasFallback)
      Ashtongue/                the Ashtongue Deathsworn (0.63, the Illidari's fallback): config, objects (generated),
                                purification, income, Quests/
      Illidari/                 IllidariFallback (0.63)
      KezanEnterprise/          the Kezan Enterprise (0.58: own faction): config, objects (generated), oil, trade
                                (0.59), the Refugee Slave Camps (0.60), the end goal on the scoreboard, Quests/
      Nazjatar/                 the naga of Azshara (0.84, the Sentinels' fallback in the Nazjatar dungeon): faction,
                                fallback, objects (generated)
      Defias/, Centaur/, Harpy/ the Defias Brotherhood (Stormwind's), the Centaur Khans (the Tauren's), the Harpies
                                (the Black Empire's) -- 0.85, objects from content/minor_factions.py
      DarkIron/, Furbolg/       the Dark Iron of Shadowforge (Ironforge's, content/dark_iron.py), the Furbolgs (the
                                Druids', content/minor_factions.py) -- 0.86
      DarkIronForces/           GENERATED ids of the Dark Iron's 24p troops (import_24p.py set DARK_IRON) -- 0.87
      Draenei/ExodarShip.cs     the Exodar flies: landing spots, Set Course, the flight -- 0.87
      Defias/StromgardeHandover.cs  Stromgarde's quest passes to Lordaeron when Stormwind falls back -- 0.87
```

## Changes to WL's code (marked `[SL]`)

`grep -rn "\[SL\]" src` finds them. The bot's own hooks (`[BOT]`) are listed in `../Ai/WORKAROUNDS.md`.

| Where | What | Since |
|---|---|---|
| `Setup/GameSetup.cs` | `ShatteredLegaciesSetup.Setup()` call | 0.39.10 |
| `Setup/GameSetup.cs` | no game-mode vote: Closed Alliance forced at 59 s (the bot's strength vote uses the freed slot, W5 in `../Ai/WORKAROUNDS.md`) | 0.39.1 |
| `Warcraft.Cartographer/Deserialization/AdvancedMapBuilder.cs` | map title from `Info.json` + version | 0.39.9 |
| `WarcraftLegacies.CLI/Settings/MapSettings.cs`, `DefaultOptionsFactory.cs` | optional published file name per map | 0.39.9 (marked 0.52) |
| `WarcraftLegacies.CLI/appsettings.json` (no comments possible) | version, published file name `ShatteredLegacies-BotifiedRealm` | 0.39.9 |
| `GameLogic/DisplayIntroText.cs`, `GameLogic/InfoQuests.cs`, `Setup/HintSetup.cs` | fork title and notice | 0.39.9 |
| `Shared/Spells/HealingWavePlus/HealingWavePlus.cs`, `Shared/Spells/SummonUnits.cs`, `Factions/Draenei/Spells/SummonUnitsTarget.cs` | no special effect for an empty model path ("model creation failed" spam in War3Log) | 0.80.1 |
| `Setup/GameSetup.cs` (`PlayerElimination.Setup()` removed), `GameLogic/GameEnd/PlayerElimination.cs` (deleted) | no elimination at all: WL's turn-20 rule and the fork's defeat rule (`Rules/EliminationRule`, 0.53) are gone | 0.80.0 |
| `Setup/FactionChoiceDialogSetup.cs` | no Sunfury pick for the Illidari slot (Sunfury = Quel'thalas' fallback) | 0.53 |
| `Setup/FactionChoiceDialogSetup.cs`, `Factions/Dalaran/DalaranFaction.cs`, `Factions/Gilneas/GilneasFaction.cs` | no Gilneas pick for the Dalaran slot; Dalaran no longer takes Gilneas (no "The Greymane Wall", no unit replacement in `Regions.Gilneas`); `GilneasFaction(asFallback: true)` without the pick's start quests and Book of Medivh (Gilneas = Stormwind's fallback; Lordaeron's since 0.85) | 0.76.0 |
| `Objectives/IObjectiveVisit.cs` + `ObjectiveLegendReachRect`, `ObjectiveLegendInRect`, `ObjectiveAnyUnitInRect`, `ObjectiveAnyUnitReachRect`, `ObjectiveHeroWithLevelInRect`, `ObjectiveAnyHeroWithLevelReachRect` | read-only "where / who" properties for the bot's quest runner | 0.76.0 |
| `MacroTools/Legends/LegendaryHero.cs` | WL 5.0.4's localised tooltip taken, its localised `Name` NOT (desync in mixed-language games: the bots compare legends by name) | 0.77.0 |
| `Commands/Forfeit.cs` | WL 5.0.4's localised team name, the 6 votes kept (WL 5: 5, for 7v7) | 0.77.0 |
| `Factions/Ahnqiraj/AhnqirajFaction.cs`, `Quests/QuestRebuildAhnqiraj.cs` (deleted) | no "Rebuilding of Ahn'Qiraj": the gate is Ahn'Qiraj's from the start | 0.78.0 |
| `Factions/Lordaeron/Quests/QuestScarletCrusade.cs` | `SwapFaction.NameSlot` after the faction change (bot slot name) | 0.78.0 |
| `WarcraftLegacies.Shared/FactionObjectLimits/DalaranObjectInfo.cs`, `GilneasObjectInfo.cs` | no Gilneas Manor for Dalaran; no Dalaran houses / Violet Tower for Gilneas | 0.80.0 |
| `WarcraftLegacies.Shared/ObjectInfoRepository.cs` | Dragonmaw / Zandalari / Ebon Blade / Nazjatar / Defias / Centaur / Harpy / Dark Iron (+ its 24p troops) / Furbolg object limits (`[SL]` lines) | 0.80.0, 0.84.0 - 0.87.0 |
| `Factions/Draenei/Quests/QuestDimensionalShip.cs` | the reward text: the Exodar can fly (`[SL]`) | 0.87.0 |
| `mapdata/WarcraftLegacies/UnitData/n00E.json` | WL's Dimensional Generator gets Set Course (`AZv0`, `content/void_dungeons.py`) | 0.87.0 |
| `Setup/FactionChoiceDialogSetup.cs` | no Draenei pick: the Sentinels' slot plays the Sentinels | 0.80.0 |
| `Factions/Draenei/DraeneiFaction.cs` | fallback mode (`asFallback`: no Darkshore quest, `RepairHull` for the fallback) | 0.80.0 |
| `Factions/Dalaran/Mechanics/Waygate.cs` | `IsOperational` without a property pattern (CSharp.lua null crash) | 0.81.0 |
| `Factions/Sentinels/Quests/QuestSentinelsKillCthun.cs`, `QuestSentinelsKillBlackEmpire.cs` | own research (`RZu1` / `RZu0`) + the shared one | 0.81.0 |
| `MacroTools/Factions/Faction.cs` | `SetPlayerColor` (a successor keeps the player's colour, scoreboard included) | 0.53 |
| `Objectives/TurnBased/ObjectiveExpire.cs` | `ExpirationOffset`: deadlines of a faction that arrives mid-game count from its arrival | 0.53 |
| `Objectives/UnitBased/ObjectiveHostilesInAreaAreDead.cs` | only living creeps count (a WL bug: corpses could never die again) -- could go upstream | 0.53 |
| `Objectives/ControlPointBased/ObjectiveControlPoint.cs` | only living creeps count when a mid-game faction adds a CP quest (corpses of already-dead creeps could never die again) | 0.89 |
| `Objectives/QuestBased/ObjectiveQuestComplete.cs` | immediately complete or fail on `OnAdd` if the target quest is already `Complete` or `Failed` | 0.89 |
| `WarcraftLegacies.Shared/ObjectInfoRepository.cs` | registers the fork's factions' object limits (`ShatteredLegacies/FactionObjectLimits/`) | 0.54, 0.58 (Kezan Enterprise) |
| `MacroTools/UserInterface/FactionMultiboard.cs` | `ExtraLines` / `RefreshExtraLines`: extra lines under the teams (the fork's end goals, `Rules/ScoreboardLines`) | 0.59 |
| `MacroTools/Utils/RefundSystem.cs` | summoned units have no items to drop (a WL bug) -- could go upstream | 0.57 |
| `MacroTools/GameTime/GameTimeManager.cs` | `TurnTimeRemaining` (read-only, for the bot's quest timing) -- part of the bot's PR | 0.57.2 |
| `Objectives/TurnBased/ObjectiveExpire.cs` | `ExpirationTurn` (read-only, for the bot) -- part of the bot's PR | 0.57.2 |
| `MacroTools/GameTime/TurnCallback.cs`, `GameTimeManager.cs` | `ClampPastTurns`: while a faction arrives mid-game, callbacks for past turns run on the next turn | 0.57.3 |
| `Objectives/TurnBased/ObjectiveTurn.cs` | the target turn counts from a mid-game arrival (`ExpirationOffset`) | 0.57.3 |
| `mapdata/WarcraftLegacies/Info.json` | three computer slots "NPC" (P11, P14, P20) and their force -- the free slots for splits | 0.57.1 |
| `mapdata/WarcraftLegacies/Environment.json`, `PathingMap.json`, `ShadowMap.json`, `Doodads/Dungeon_*.json`, `DoodadData/DZv*.json`, `DestructableData/BZv*.json`, `UnitData/nZv*.json`, `Units/Dungeon_ControlPoints.json` | void-area dungeons copied from the 24p map (`terrain/copy_area.py`, `content/void_dungeons.py`, `Timelines/VOID_DUNGEONS.md`): the Undercity, Nazjatar, Shadowforge, the Deadmines and their CPs | 0.82.0, 0.83.0 |
| the same files + `Units/Exodar_Interior.json`, `Units/Dungeon_Content.json`, `Regions/ExodarBaseUnlock.json` and the two slipstream origins, `Regions.g.cs`, 18 `Units/` chunk files | 0.87.0: Timbermaw Hold (our Felwood glade copied into the void), the Exodar's base MOVED into the void (`terrain/exodar_move.py`, one-shot; Azuremyst's old spot is void), the dungeon creeps and Shadowforge's props (`content/dungeon_content.py`) | 0.87.0 |
| `mapdata/WarcraftLegacies/UnitData/h01O.json` | Shadowforge City gets the waygate ability (`Awrp`): the entrance of the Shadowforge dungeon, shut until it opens (`Dungeons/VoidDungeons.cs`) | 0.84.0 |
| `Objectives/UnitBased/ObjectiveHostilesInAreaAreDead.cs` | `Targets`: the creeps it counts, read by the bot (quest creeps) | 0.71.0 |
| `Factions/TaurenTribes/Mechanics/LongMarchCaravan.cs` | tells the bot the caravan's next stop (`AiApi.SetEscortGoal`, vanguard) | 0.71.0 |
| `Factions/Druids/DruidsFaction.cs`, `Factions/Sentinels/SentinelsFaction.cs` | parts of WL 5.0.4 merged by hand into the 4.8.2 files: elite research choices, Master of Nature progression, Horn of Cenarius to Cenarius, Tyrande / Maiev / Naisha dialogue (`UPSTREAM.md`, bundle 1) | 0.72.0 |
| `WarcraftLegacies.Shared/FactionObjectLimits/DruidsObjectInfo.cs`, `SentinelsObjectInfo.cs` | WL 5.0.4, but Siege Ancient 6 and Redeemed Highborne 12 (WL ties 4 / 6 to quests not ported yet) | 0.72.0 |
| `README.md` (repository root) | the fork's README | 0.39.9 |

Every new faction of the fork: one line in `WarcraftLegacies.Shared/ObjectInfoRepository.cs` (first: the Forsaken). (A hook in
`Faction.Defeat()` is not needed: that function also serves the observer command, cheats and the empty-slot cleanup,
which must stay real defeats. Since 0.80.0 there is no elimination rule at all.)

**Deleted on purpose** (do not restore when cherry-picking): `.github/workflows/dotnet.yml`,
`github-beta-releases-to-discord.yml`, `github-releases-to-discord.yml` -- the fork uses no GitHub Actions and no
Discord release posts; `GameLogic/GameEnd/PlayerElimination.cs` (0.80.0, no elimination rule).

Also in the history, not fork changes: WL commits after 4.8.2 that were cherry-picked as they are (#4099 dummy casters,
#4100 balance, #4190 import file names), the western 5.0.4 port (0.69) and the hero kits / artifacts of 0.72.0 --
`UPSTREAM.md` is the ledger of every WL 5.x change: ported, wanted, not wanted.

## Changes to map data

JSON cannot hold comments, so every change is listed here.

| Ids | What | Since |
|---|---|---|
| `Info.json` | map name, author, description, loading screen texts (the lobby slot names are still WL's, `TODO.md`) | 0.39.9 |
| `nZh0` | the Hourglass of Fate (copy of the old `n0FB`, researches instead of an ability) -- GENERATED by `gen_hourglass.py` | 0.53 |
| `RZd1`-`RZdI`, `RZc1`-`RZcI` | one decision research and one condition tech per turning point -- GENERATED by `gen_hourglass.py` | 0.53 / 0.54 |
| `UZa1`-`UZa3`, `AZs1`-`AZs5`, `BZs1`, `RZs1` | Sylvanas' three phase heroes, their new hero skills, the Ghostform buff, the condition "Sylvanas reaches level 6" -- GENERATED by `tools/shattered-legacies/content/forsaken_heroes.py` | 0.54-0.57 |
| `?Zf?` (91 objects) + 27 model files | the Forsaken tree copied from the 24p map -- GENERATED by `tools/shattered-legacies/content/import_24p.py`; every object in `Content/SL_OBJECTS.md` | 0.55 |
| ~~`n0FB`, `AFB1`~~ | the old "Fallback" building and its ability "Begin the Fallback" -- **removed in 0.53** | 0.39.1-0.53 |
| `?Zy?` (21 objects) + `oZt0`-`oZta`, `AZt0`, `RZt0-4` | the Ashtongue Deathsworn: 24p draenei copies (`import_24p.py`, set `ASHTONGUE`) and hand-made temples, fel-tainted / purified sites, food supply, Purify, conditions (`ashtongue_objects.py`) | 0.63, 0.64 |
| `oZq0`-`oZq5`, `?Zr*` (21 units), `RZr*` (21 conditions) | the Refugee Slave Camps, their refugee units and "No refugees from X yet" -- GENERATED by `tools/shattered-legacies/content/kezan_objects.py` | 0.60 |
| `RZko` Oil Refining, `hZq0` Oil Refinery, `AZq1` Refine Oil, `AZq0` Detonate | the Kezan Enterprise's oil and bombers -- GENERATED by `tools/shattered-legacies/content/kezan_objects.py` | 0.59, 0.61 |
| `?Zk?` (70 objects since 0.59: + the Trading Center, Trading Zeppelin, Trader) + 8 model / icon files | the Kezan Enterprise's tree copied from the 24p map's goblins -- GENERATED by `tools/shattered-legacies/content/import_24p.py` (set `KEZAN`); every object in `Content/SL_OBJECTS.md` | 0.58 |
| goblin buildings and units (`o03L`, `o03O`, `o03P`, `o03Q`, `o03S`, `o04M`, `o05T`, `h04Z`, `h08Y`, `h091`, `h09I`, ...) | Kezan Enterprise 0.39.6-0.57: train lists, oil supply, trading center -- since 0.58 / 0.59 WL's creep versions again (the fallback replaces the preplaced ones by the `?Zk?` copies; the creep market of `o04M` is gone) | 0.39.6-0.39.8 |
| `AGAB`, `I006` | Book of Medivh: third ability "Guardian's Abjuration" | 0.39.9 |
| `IZh1` | Hammer of Twilight: the Twilight's Hammer's artifact (quest "The Hammer of Twilight", was Thunderfury -- Ironforge's) -- hand-made, copy of `I00Z` with +20 damage (`AItx`), +3 all stats (`AIx5`), +300 life (`AIl2`) | 0.72.0 |
| `A000`, `A00Y`, `R003`, `RZ02`, `n00K` back to their 4.8.2 data; `AZo0` (Frenzy), `AZo1` (Teleport, Sea Witch), `RZo0` (Improved Frenzy, requires `ofrt`), `RZo1` (Blademasters) = WL 5.0.4's objects under fork ids; references in `orai`, `ogru`, `n03F`, `o00G`, `o079`, `obar`, `ostr`, `ofrt`, `ogre`, `o01B`, `o02D` | ID collisions of the 0.69 port (`UPSTREAM.md`) | 0.73.0 |
| `Units/-2560_-8704` (Darkspear Isles CP removed), `-8704_-3072` (3 razormanes removed), `-8704_-2560` (removed: its only creep) | the orc start in Durotar without WL 5's island CP and the razormane camp | 0.73.0 |
| `A0E0`, `A0E1`, `A0E3`, `B0DS`, `n0DS`, `DoodadData/XOcs` (WL 5.0.4); `Units/9216_4608` (new: the Power Generator at 9216,4736); `h022` builds `n0AO`; `h02D` + `A16B`; `h02N` researches `RDTP` | bundle 2, Dalaran (Shield, Way Gates, caster teleport) | 0.73.0 |
| `oZt0`-`oZt9` + "upap" / "ucol" (placement and collision of the building each copies; `ashtongue_objects.py`) | the Ashtongue's sites stand on their spot (were pushed away by CreateUnit) | 0.74.0 |
| `RZn0` (new: Quest Completed: Wrath of the Wild, WL 5.0.4 `R05A`); `e012` upgrades `RZn0` instead of `R05A`; `UpgradeData/YB01` removed; `A0FP` without requirement | bundle 3, Night Elves | 0.74.0 |
| `Info.json` MapDescription, LoadingScreenText (the maintainer's lobby / loading texts) | new texts | 0.75.0 |
| 74 objects from WL 5.0.4 (fork never touched them: gates, buildings without `R013`, `U00R`, `e014`, `e01X`, `n0D6`, `o029`, `swSS`, `A12J`, ...); `R013` / `R00J` dropped from 10 more (`audit.py`) | WL 5.0.4 data fixes | 0.77.0 |
| `*Data.zhCN/` (3,607 files), `zhCN/Info.json`, `zhCN/buildtext.json` | Chinese object text and lobby text -- GENERATED by `localization/build_overlays.py` from WL 5.0.4 (except `zhCN/`) | 0.75.0 |
| `TP49`, `A14Q`, `A01F`, `A10N`, `A0YX`, `ZBST`, `A10M`, `MD28`, `ZBIM` (0.71.0); `A14K`, `A01D`, `A159`, `A15R`, `A16K` (0.72.0) | `Ncl6` (Channel order string, every level) changed from a stock unit-target / no-target order to a point / no-target one the bot's script orders are not refused for (`../Ai/CHANGELOG.md` 0.71.0, 0.72.0; `tools/shattered-legacies/ai/gen_spells.py` checks) | 0.71.0, 0.72.0 |
| `Units/-10752_-10240`, `-11264_-10752`, `-11776_-10240`, `-12288_-10752`, `-13312_-9728` removed; `-12800_-8704`, `-13312_-8704` added | Long March route creeps as in WL 5.0.4 | 0.70.3, 0.71.0 |
| ~~`n1A0`-`n1B2`, `A1HG` / `B1HG`~~ | the fork's 13 extra CPs and the four 100-gold CPs -- **removed in 0.46.2** (WL's CPs again) | 0.39.4-0.46.2 |

**ID rule (0.53):** new objects of the fork get an id with **`Z` as the second character and a lowercase letter as
the third** (`nZh0`, `RZd1`, `AZa1`, heroes `HZa1` / `OZa1` / `UZa1` / `EZa1`). The World Editor never generates
lowercase letters, and WL's own hand-made `?Z??` ids (`AZ2A`, `AZ3A`, `RZ02`, `RZZL`) use digits and capitals there,
so a WL object cherry-picked later cannot collide. (0.52 said "`Z` second" only -- `RZ02` showed that is not enough.)
Objects taken from the 24p map (`mapdata/WarcraftLegacies24p/`, part of WL 4.8.2) always get such an id: ~385 unit ids
exist in both maps as DIFFERENT objects.

## Tools (`tools/shattered-legacies/`, not part of any WL pull request)

| Folder | What |
|---|---|
| `ai/` | the bot's checks and generators: `check_refs.py`, `using_check.py`, `scope_check.py`, `lua_check.py`, `gen_ai_data.py`, `gen_routes.py`, `gen_lanes.py`, `unit_scan.py`, `map_query.py`, `render_map.py`, `dump_summary.py`, `back_forth.py` -- details in `../Ai/README.md` "Developer checks" |
| `timelines/` | `timeline_overview_gen.py` -- writes `Timelines/timeline-overview.drawio` in place (keeps its old draft page); `gen_hourglass.py` -- the Hourglass of Fate's map data + `Timelines/Core/HourglassData.g.cs` |
| `content/` | `content_index.py` -- the content index `Content/` (main map, 24p map, stock WC3; used / unused); `import_24p.py` -- copies 24p objects into the main map (new ids, dependencies, model files; ids kept in `import_ids.json`) and writes the faction's object limits, id constants and `Content/SL_OBJECTS.md`; `forsaken_heroes.py` -- Sylvanas' heroes and skills; `check_json.py` -- every map data value against its type (run after map data changes) |
| `localization/` | `publish.py` -- one map for English and Chinese clients; `build_overlays.py` -- the Chinese object-text overlays from WL 5.0.4 (only fields whose English is still WL's) -- `LOCALIZATION.md` |
| `upstream/` | `audit.py` -- three-way audit against WL 4.8.2 and 5.0.4 (object data and C#), `UPSTREAM.md` "Audit 0.77.0" |

Generated images (`ai/out/`) are never committed.

## Map name and versions

- The map builds as **"Shattered Legacies: Botified Realm v<version>"** (lobby and loading screen; name in
  `mapdata/WarcraftLegacies/Info.json`, the version is appended on publish), so it is never mistaken for the official
  Warcraft Legacies. Players never see the map presented as "Warcraft Legacies" or "WL"; attribution and the fork
  notice ("based on Warcraft Legacies", "not the official version") stay -- the original maintainer asked for both.
- One version for the whole map: `0.MINOR.PATCH` (feature build = MINOR, fix / small build = PATCH; whole numbers,
  0.39.9 -> 0.39.10). It lives in **both** `AiSetup.Build` (`../Ai/AiSetup.cs`) and `MapSettings.Version`
  in `src/WarcraftLegacies.CLI/appsettings.json` (with a leading `v`). `-version` in game shows it.
- Published file: `maps/published/ShatteredLegacies-BotifiedRealm-v<version>.w3x`. Git tags: `v<version>` (builds
  before 0.39.9 were tagged `4.8.2-ai.<build>` in the deleted fork).

## Releasing

Git runs on Ubuntu, the map is compiled in the Windows VM (Winboat). Repo:
`https://github.com/Unununiumwc3/Shattered-Legacies`, branch `botified-dev`.

1. Bump the version in both places (above). Add the entry to `CHANGELOG.md` (fork) and / or `../Ai/CHANGELOG.md`
   (bot).
2. Compile in Windows (paste into PowerShell):
   ```powershell
   $repo  = "C:\Users\leif\Desktop\Shared\WarcraftLegacies"
   $start = Get-Date
   dotnet build "$repo\src\WarcraftLegacies.CLI" -c Debug
   cd "$repo\src\WarcraftLegacies.CLI\bin\Debug\net10.0"
   dotnet WarcraftLegacies.CLI.dll json-to-w3x publish WarcraftLegacies
   Get-ChildItem "$repo\maps\published\*.w3x" | Where-Object { $_.LastWriteTime -ge $start } | Copy-Item -Destination "C:\Users\leif\Desktop\Shared\" -Force -PassThru
   cd $repo
   ```
3. Playtest: the lobby shows "Shattered Legacies: Botified Realm v<version>", `-version` the same build.
4. Commit, push, tag (Ubuntu):
   ```
   git add <changed files>        # check with git status first
   git commit -m "<version>: <one line>"
   git push
   git tag -a v<version> -m "Shattered Legacies: Botified Realm v<version>"
   git push origin v<version>
   ```
