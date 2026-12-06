# Context for AI assistants (vibecoding handover)

Read the repository's own context file first (way of working, delivery, releasing -- in this repository
`../ShatteredLegacies/AI_AGENTS_CONTEXT.md`), then this file, then `TODO.md`. Humans: the normal docs are in
`README.md`; "AI" in file and class names means the **bots**, this file is about **AI assistants** working on the code.
This file and the other docs in `Ai/` describe the bot only.

## The project in one paragraph

Computer-player bots for **Warcraft Legacies 4.8.2** (a Warcraft III Reforged map written in C# with WCSharp and
transpiled to Lua by **CSharp.lua**). 4.8.2 is the last version with the Old Gods; the bot's map data (coordinates,
ids, routes) is bound to it (`WORKAROUNDS.md` section 4). Developed in a fork that stays on 4.8.2; WL's own branches
are 5.x.

**Layers** (0.39.10):
- `src/WarcraftLegacies.Source/Ai/` = the bot. Long-term goal: a pull request to the original Warcraft Legacies that
  works on the original map without workarounds (`Ai/*.cs` + the `[BOT]` hooks). It contains no fork content.
- Code outside `Ai/` -- WL's own, and a fork's own content -- may use the bot, but fork code only through
  `Ai/AiApi.cs`. The bot never uses fork code. `tools/shattered-legacies/ai/check_refs.py` enforces both (LAYER, API).

Changes outside `Ai/` that the bot needs are marked `// [BOT]` (hook) or `// [WORKAROUND]` (temporary) and listed in
`WORKAROUNDS.md` (incl. map data and runtime map changes; "blocks PR" yes/no). Other markers (`// [SL]`) belong to
the fork. Find them with `grep -rn "\[BOT\]\|\[WORKAROUND\]" src`.

## Current release (0.80.0)

0.80.0 is one release for the development builds 0.80.0 - 0.91.4 (2026-11-26 to 2026-12-06, one commit, tag
`v0.80.0`); comments that name a 0.8x / 0.9x build belong to it. Since 0.79 (details: `CHANGELOG.md` 0.80.0): bot
data for the new factions, the void dungeons and Timbermaw Hold in the route graph, ferries / Argus / Dark Portal
working again, non-legend heroes revived, bot gates by events (`AiBotGates`), recall 24 own + 24 allied, the fork's
timers in the scheduler (`AiApi.Every`), one diagnostics class (`AiDiag`), `ReentryGuard.lua`, `freeze_stackdump.py`,
logs in `CustomMapData\ShatteredLegacies`, old code deleted, the biggest classes split (Files below).

The freeze hunt (dev 0.89.3 - 0.91.4) ended with the dead-stack finding: an engine loop on Wise Council (`A033`) of
The Dark Prophet; bots never learn Wise Council (`AiHeroSkills.NeverLearn`). Playtest of the fix: open (`TODO.md`
"Freeze"). Read "Engine freezes: hard-learned facts" below before the next hunt.

## Development build 0.89.0

What changed since 0.71 (details: `CHANGELOG.md`):
- 0.72 - 0.74: the WL 5.0.4 hero kits; skills learned round robin; free instant revive; Dalaran Way Gates; heroes
  revived at the altar again, Cenarius' ghost.
- 0.76: the **quest runner** (`AiQuestRunner`: "bring a unit to a place" objectives via `IObjectiveVisit`).
- 0.77 - 0.78: gates stay (`AiGraph.RemoveGates = false`), bots open their own gates (`AiGates.KeepBotGatesOpen`,
  `ORDER_UNROBOGOBLIN`).
- 0.79: the **emergency HQ teleport** (`AiRecall`).
- 0.80, 0.84 - 0.86: bot data for every new fallback (heroes, HQs, production / build data from `gen_ai_data.py`,
  `gen_build_data.py`).
- 0.81: the portal rebuild no longer dies on WL 5's `Waygate.IsOperational`; ferries, Argus and the Dark Portal back;
  non-legend heroes revived (`AiApi.RegisterHeroFamily`).
- 0.82 - 0.83: the void dungeons in the route graph (their CPs as nodes, gates as live portal edges; the south-west
  squares are gone from the grid).
- 0.87: a late sea route (`PortalLink.FromTurn`: Kul Tiras <-> Kezan from turn 30, `AiFerries`); the Exodar's ship as
  a live waygate read by `AiRoutes.CheckPortals`. 0.87.1: version only. 0.88.0: `AiApi.Landmass` (for the fork's
  Kalimdor crossing).

## Development build 0.71.0

0.71.0: `AiAutocast.cs` switches autocast on for bot / autopilot units (table `AiAutocast.g.cs`, also written by
`gen_spells.py`; the base -> "on" order map `AUTOCAST` is in the generator). `AiSpellFight.Level` has two fight levels
(big 3+/3+ for enemy-targeted unit / point spells, skirmish 1+ enemy for self / ally / no-target ones).
`spell_rules.txt` may list item-based no-target abilities (order "" = by ability id). `AiQuestCreeps.cs` makes the
creeps of open `ObjectiveHostilesInAreaAreDead` objectives priority candidates in `AiRoutes.Plan`;
`AiHomeFirst.cs` filters Plan's candidates to the home landmass in turns 1-8. `AiAb` bits 5+ are XORs of low bits.
The Long March calls `AiApi.SetEscortGoal` (vanguard).

## Development build 0.70.1

0.70.1 fixes a map-init crash (since 0.69.0) from a `Func<unit>` escort callback -- see "Delegate types" in the
hard-learned list and `tools/shattered-legacies/ai/delegate_check.py`.

0.70.0 adds bot spellcasting (`AiSpells.cs`, data `AiSpells.g.cs` from `tools/shattered-legacies/ai/gen_spells.py` +
the reviewed `spell_rules.txt`): WL's Channel-based spells, cast only in big fights, targets inside cast range. Its
two movement hooks are in `AiArmy` (`Issue` skips a channelling caster, `ExitPass` re-chains after a cast);
`-spells off` restores 0.68 movement. A new Channel ability on a unit needs a row in `spell_rules.txt` (the
generator lists unreviewed ones); re-run `gen_spells.py` after map data changes. Playtest plan: `TODO.md` 0.70.0.

## Previous development build (0.68.0)

The 0.67.0 movement and altar results are in `MEASUREMENTS.md`. `check_build_data.py` now checks both edges of all 21 declared hall chains and the Demon Gate branches. Native altar lifecycle counters and expansion route choices are in the dump. Read `BUILDING_DESIGN.md` and the current priorities in `TODO.md` for worker menus, first-copy coverage, duplicate producers, hall upgrades and the native altar queue. Regenerate construction tables with `tools/shattered-legacies/ai/gen_build_data.py` and verify them with `check_build_data.py`. Include the stock 1.36 UnitLoader and enum, the main map UnitData and WarcraftLegacies.Shared in the sparse checkout. A real map build and combined playtest are still required.

## Historical state of the work (0.52.0; the below documents the movement milestone)

- **0.52.0 changed no bot logic**: the fork's content left `Ai/` (map title and pick exclusions now come through
  `AiApi.SetMapTitle` / `ExcludeFromBotPicks`), the tools moved to `tools/shattered-legacies/ai/`, and the docs here
  describe the bot only. The last behaviour change is 0.51.1; the state below still holds.

- **Phase 1 (movement "good enough") is DONE** (maintainer, 0.51: "we are ready for the refactor"). Back and forth fixed
  (0.48.4: guard positions), portals reworked to WL's rules (0.48-0.51), ferries replace the AI ship waygates (0.50),
  the Legion is summoned only through the Book of Medivh (0.49 / 0.51). Two mechanics wait for a playtest because they
  happen rarely: a mission hero by ferry (Maiev's "Vault of the Wardens") and Tomb of Sargeras <-> Argus.
- **Next: phase 2 = restructure** (`TODO.md` "Phase 2"): layout for the upstream PR, state in objects, the old code
  (old pickers, hand-written graph, doctrine, wave runner) deleted. Do it as pure refactors -- no behaviour change in
  the same drop -- and compare a game's dump numbers (`tools/shattered-legacies/ai/dump_summary.py`) before / after.
- **How the bots move today** -- `README.md` "How the bots move" (the pipeline), "Already tried" (every dropped
  approach and why -- read it before proposing a movement change), and "Movement: hard-learned facts" below.
- **Measuring**: every game's dumps -> `tools/shattered-legacies/ai/dump_summary.py ... --append`; back and forth -> `tools/shattered-legacies/ai/back_forth.py`
  (stitches all dumps of a game). **The dump wraps lines at ~180 characters** (`  ~` continuation): put new information
  on its own line. Read PINNED first (`TICK ERROR` / `FAILED`), then BOTS, EVENT LOG, LOAD, TURNAROUNDS / TRAIL.
- **Upstream PR method**: not this code base -- clone upstream WL, PR branch, copy `Ai/` in plus its `[BOT]` hooks.
  The map's CPs are WL's (0.46.2): never add CPs for the bot -- area nodes are bot data.
- **Phase-2 style is proven**: state in objects works with CSharp.lua (0.46 check; `AiVoyage`, `AiTrackUnit` since).
  New subsystems: own class, state in an object or in `S(pid)`-indexed arrays.
- The maintainer plays 20-40 min test games (also multiplayer), often with `-autopilot` on one faction; he reports what
  he SEES (screenshots, `-xy`) -- map them to route nodes (`-xy` shows the node) and to the dumps.

## Getting the code (sandbox)

The clone command is in the repository's context file (`../ShatteredLegacies/AI_AGENTS_CONTEXT.md`). For bot work the
sparse set needs at least `src/WarcraftLegacies.Source/Ai`, `tools/shattered-legacies/ai`, `src/MacroTools`,
`src/WarcraftLegacies.Source/Setup`, `src/WarcraftLegacies.Shared` (for `gen_ai_data.py`) and the map data the tools
read (`mapdata/WarcraftLegacies/Units`, `UnitData`, `AbilityData`; `PathingMap.json` and `Regions.g.cs` come with cone
mode). Upstream WL for comparison: `https://github.com/AzerothWarsLR/WarcraftLegacies` (`main` = 5.x; tag `4.8.2`).

## Files

| File | Class(es) | Contents |
|---|---|---|
| `AiSystem.cs` | SimpleBot | core state and loop wiring: bots, clock, logging (`Log` / `LogPin`), switches (`-botbreak` / `-prod` / `-atk`), defense, heroes, graph targeting (0.91.0: 476 lines; the rest moved to the files below) |
| `AiCombat.cs` | AiCombat | 0.91.0 (from SimpleBot): combat round robin (0.5 s, one bot per tick), attack / defence decisions |
| `AiProduction.cs` | AiProduction | 0.91.0 (from SimpleBot): production tick (1 s, one bot per tick), training, hero revive |
| `AiWaveTasks.cs` | AiWaveTasks | 0.91.0 (from SimpleBot): the 15-s wave cycle's subtasks and hero visits in the scheduler |
| `AiQuestAutoComplete.cs` | QuestAutoComplete | 0.91.0 (from AiSystem.cs): quest automation (timed / early quests) |
| `AiGeography.cs` | Geography | 0.91.0 (from AiSystem.cs): landmass grid |
| `AiState.cs` | AiState, BotDiag | 0.91.0 (from AiSystem.cs): shared runtime collections, per-bot diagnostics |
| `AiSetup.cs` | AiSetup | 0.91.0 (from AiSystem.cs): setup + version (`AiSetup.Build`) |
| `AiTech.cs` | AiTech | tech pools, building credits, free/event/quest upgrades, CP-capture counter |
| `AiMissions.cs` | AiMissions | Ragnaros, kill targets, area clears, one-shots, CP grants, Kul Tiras repair, palace handover, banned forms (former worker-consuming starter kit removed) |
| `AiBuilder.cs` | AiBuilder, AiBuildState, AiBuildProject, AiBuildBase | worker training, native construction event lifecycle, missing-production recovery, forward base limits |
| `AiBuildSites.cs` | AiBuildSites | original HQ / owned-or-allied CP fallback, walking graph checks, construction site and front selection |
| `AiLegion.cs` | AiLegion | Legion summon/betrayal, Argus start base, node events (Sunwell), demon portal fix, all AI portals |
| `AiGates.cs` | AiGates | named graph gates (greymane, tomb, thandol, oldgods), Old Gods rift, Emerald Portals (0.91.0: gate removal, sweeps, graph merge deleted) |
| `AiBotGates.cs` | AiBotGates | 0.91.0: every WL gate a bot owns stands open (events: enters the map, changes owner, closed by a morph, upgrade; 60-s sweep, 15-s retry); players' gates untouched |
| `AiRecall.cs` | AiRecall, AiRecallCall | 0.79 emergency HQ teleport; 0.91.0: at most 24 own units + 24 allied (allied count separate, idle allies only), heroes first, set down on walkable cells of the HQ's cliff level |
| `AiAutopilot.cs` | AiAutopilot | `-autopilot` |
| `AiGoldVote.cs` | AiGoldVote | bot strength vote at 49 s (the old game-mode vote slot) (sets `SimpleBot.BotGoldBonus`) |
| `AiHeroVisits.cs` | AiHeroVisits | quests that need a hero at a place (Yogg-Saron, Tomb, Soul Gem, ...); config `AiConfig.HeroVisits` |
| `AiChoices.cs` | AiChoices | bot picks in WL's click menus (orc faction random, Scourge always invades); hook `MacroTools/UserInterface/BotChoicePolicy.cs` |
| `AiData.g.cs` | AiData | GENERATED (tools/shattered-legacies/ai/gen_ai_data.py): train lists, altar heroes, requirements, hero skill order of WL's factions -- re-run after WL updates |
| `AiRoutes.cs` | AiRoutes | route planner (0.42): live edge state (rocks every 15 s, waygates every 30 s, enemy structures / creeps per node area), territory Dijkstra -> target, route from the group's area, commit + 30-s re-plan; movement chains (0.44, backward route trees, 4 kept); leftover / creep targets (0.44.1/0.44.3); gather points (0.45) |
| `AiRouteLive.cs` | AiRouteLive | 0.91.0 (from AiRoutes): live edge checks -- rocks, enemy structures, creeps, waygates |
| `AiRouteChains.cs` | AiRouteChains | 0.91.0 (from AiRoutes): movement chains, backward route trees, `Reachable` |
| `AiDefense.cs` | AiDefense | 0.43.2: which CP the army defends -- same landmass, within 9000, min 30 s, 45-s cooldown |
| `AiIncome.cs` | AiIncome | 0.44.2: pays computer slots the CP income WL pays only to human slots (`PlayerData.TotalIncome`, per second) |
| `AiPortals.cs` | AiPortals | 0.46: pseudo-portals (tickets, enter-region trigger per waygate, teleport + rest of the chain), Dark Portal edge, WL waygate dump |
| `AiFerries.cs` | AiFerries, AiVoyage | 0.50: bot ferries -- piers as pseudo-portal gates, boarding (hidden + paused, `InTransit`), a boat sails the lane, landing + rest of the chain |
| `AiLanes.g.cs` | AiLaneData | GENERATED (`tools/shattered-legacies/ai/gen_lanes.py`): sea lanes of the ferries, one per ship link |
| `AiRitual.cs` | AiRitual | 0.49: a bot Legion / Scourge hero with the Book of Medivh casts WL's ritual (the only summon path); invulnerable only while channelling |
| `AiWake.cs` | AiWake | 0.48.5: wakes sleeping creeps at the bot's target once its army stands there (no orders) |
| `AiTrack.cs` | AiTrack, AiTrackUnit | 0.48.3, measurement only: turnarounds of every army unit with their cause (last bot order or engine), group swaps; unit trail of one bot (`-track`, default P11) -> dump TURNAROUNDS / TRAIL |
| `AiLoad.cs` | AiAb, AiGuard, AiBudget, AiProbe, AiObserve, AiCaster, AiLoad | 0.46: per-bot A/B (slot bits), guard positions, unit budget per CP, order-latency probe, activity / returns / targets by owner, caster cap |
| `AiTheatres.cs` | AiTheatres | 0.47: theatres per bot (walking components), state slots, restrictions, dump |
| `AiRoutes.g.cs` | AiRouteData | GENERATED (`tools/shattered-legacies/ai/gen_routes.py`, map data only): nodes (CPs + area nodes), walking edges, rock groups. Report: `ROUTES.md` |
| `AiArmy.cs` | AiArmy | 0.41: army orders -- attack group sized from the target, rest at the staging CP, orders only for idle units away from their point (`-orders smart`) |
| `AiScheduler.cs` | AiScheduler, AiTask | 0.40: the one timer for all periodic bot work (0.25-s slots, period + fixed phase per task), load counters and budget; 0.91.0: also the fork's repeating work (`AiApi.Every`), `-botbreak` pauses every task but those (`AiTask.Always`) |
| `AiApi.cs` | AiApi, AiRepeat | **the bot's public surface** for code outside `Ai/` (players, logging, `Safe`, build spots, data hooks `RegisterHeroes` / `AddProductionData`; 0.91.0: `Every` for the fork's repeating work, `SetLogFolder`) |
| `AiHeroSkills.cs` | AiHeroSkills | bot heroes learn skills (level-up event + wave tick); never Wise Council (`NeverLearn`, 0.80.0) |
| `AiSpells.cs` | AiSpellBook, AiSpellFight, AiSpells | 0.70: bots cast WL's Channel spells in big fights (spell table + fork rows, big-fight gate with a per-cell unit cache, casting, channel protection / re-chain for AiArmy, `-spells`, dump SPELLS) |
| `AiAutocast.cs` | AiAutocast | 0.71: autocast on for every autocast ability of bot / autopilot units (once per unit and ability; heroes once learned), dump SPELLS "autocast" |
| `AiAutocast.g.cs` | AiAutocastData | GENERATED (`gen_spells.py`): autocast abilities (custom by base), their "on" order, carrier unit types (stock defaults included) |
| `AiQuestCreeps.cs` | AiQuestCreeps | 0.71: creeps of open quests' `ObjectiveHostilesInAreaAreDead` = priority route candidates (fed by `AiRoutes.QuestNodes`), `-questcreeps` |
| `AiHomeFirst.cs` | AiHomeFirst | 0.71: opening (turns 1-8) home-landmass filter on `AiRoutes.Plan` candidates, `-home` (bit 6) |
| `AiSpells.g.cs` | AiSpellData | GENERATED (`tools/shattered-legacies/ai/gen_spells.py` from map data + `spell_rules.txt`): one row per cast Channel spell, carrier unit types |
| `AiStats.cs` | AiStats | what bots train (train-finish event) -> dump section TRAINED (0.38) |
| `AiHeroCare.cs` | AiHeroCare, AiStandings | stranded bot heroes (walk back / to the altar); team CP standings (dump TEAMS, 80/90 pins) |
| `AiConfig.cs` | AiConfig, AiGraph, AiWorld, ... | data: portals, quest rules, kill targets, coordinates (0.91.0: the old CP graph edges / waves / doctrine / goals deleted) |
| `AiUpgrades.cs` | AiUpgrades | data: tech pools per faction, building upgrades, event researches |
| `AiDebug.cs` | AiDebug | chat commands, readouts, **the command switch `Access`** |
| `AiDump.cs` | AiDump | 0.91.0 (from AiDebug): the `-dump` / `-autodump` file, every section |
| `AiDiag.cs` | AiDiag | 0.91.0: all freeze / error diagnostics in one class (`Safe`, ERRORS, heartbeat, checkpoints, `-trace`, cast ring, log folder `CustomMapData\ShatteredLegacies`); replaces AiFreezeWatch, AiNativeTrace |
| `tools/shattered-legacies/ai/check_refs.py` | | cross-class refs + CSharp.lua limits (run before every build) |
| `CONCEPTS.md` | | designs: movement steps, theatres, pseudo-portals / ferries, unit budget, load measuring; gold, production places, quest requirements |
| `WORKAROUNDS.md` | | everything the bot needs outside `Ai/` (hooks, workarounds, runtime map changes, version-bound data) |
| `MEASUREMENTS.md` | | load numbers per version (from `dump_summary.py`) |
| `tools/shattered-legacies/ai/gen_routes.py` | | generates `AiRoutes.g.cs` (nodes, edges, rock groups, region map) + report `ROUTES.md` from map data only; `--without <ids>` |
| `tools/shattered-legacies/ai/render_map.py` | | draws terrain, CPs, area nodes and the route graph to `tools/shattered-legacies/ai/out/route_map.png` (never committed); `--regions` |
| `ROUTES.md` | | generated report: every edge with its "via" point, detours, edges behind rocks |
| `tools/shattered-legacies/ai/dump_summary.py` | | condenses one game's dumps into a block for `MEASUREMENTS.md` (`--append "note"`) |
| `tools/shattered-legacies/ai/gen_lanes.py` | | 0.50: sea lanes for the ferries from `PathingMap.json` -> `AiLanes.g.cs` (re-run after moving a pier) |
| `tools/shattered-legacies/ai/back_forth.py` | | 0.48.3: stitches one game's dumps (event log + trail): target turn-backs by cause, defence ping-pong, followed units; `--unit U3`, `--bot 11` |
| `tools/shattered-legacies/ai/lua_check.py` | | compile-check a built `war3map.lua` with Lua 5.3 |
| `tools/shattered-legacies/ai/scope_check.py` | | C# scope errors tree-sitter misses (local hides a type, CS0841; nested re-declaration, CS0136) |
| `tools/shattered-legacies/ai/delegate_check.py` | | 0.70.1: run on a built `war3map.lua` -- finds CSharp.lua delegate-type prefix collisions (the 0.69.0 init crash) |
| `tools/shattered-legacies/ai/gen_spells.py` + `spell_rules.txt` | | 0.70: writes `AiSpells.g.cs` (and the fork's `SlAiSpells.g.cs`) from the Channel abilities units carry and the reviewed rules; `--check` reports unreviewed / clashing spells |
| `tools/shattered-legacies/ai/gen_ai_data.py` | | writes `AiData.g.cs` (WL factions) from WL's ObjectInfo + map data (and the fork's production data in the fork's folder); run after every WL update |
| `tools/shattered-legacies/ai/unit_scan.py` | | per faction: every unit/hero, can the AI train it, why not, which quest unlocks it |
| `tools/shattered-legacies/ai/map_query.py` | | offline map checks from `mapdata/` (walkable, nearest walkable, preplaced units, rects) |

## Hard rules (each one cost a broken build)

1. **CSharp.lua: all static members of a class become Lua locals of ONE function (Lua limit 200 incl. 1 param).**
   It counts methods, non-auto property getters and private static fields up to ~195 (overflow goes to a table
   named `const`), but **every non-private static `readonly` field is added on top, uncounted** -> 201 = map won't
   load ("map unavailable or corrupted", no error text). Keep classes small; shared state = `internal static`
   **without** `readonly`.
2. **CSharp.lua: static fields with a non-literal initializer (`= new()`, a call) are built in one static
   constructor limited to ~55 upvalues; fields past that are silently `nil` at runtime.** Keep each class under ~45.
3. `dotnet build` passing proves nothing about the Lua; wrong-class references only fail at the transpile step.
   Run `tools/shattered-legacies/ai/check_refs.py` (refs + both limits) and, after building, `tools/shattered-legacies/ai/lua_check.py artifacts/war3map.lua`.
4. Never `string.Replace` with user/game text that may contain `%` (Lua pattern). WL's `Loc.Format` is fixed.
5. Avoid `GetHandleId` (key dictionaries by unit/player objects instead).
6. Every periodic task is registered in `AiScheduler` (0.40; no new periodic timers) and runs through
   `AiDiag.Safe(name, task)`; errors go to the pinned log and the dump section ERRORS once
   (`TICK ERROR in ...`), never abort the tick. Commands and dump sections are isolated the same way. 0.91.0: the
   fork's repeating work too -- `AiApi.Every(name, seconds, run)` instead of `CreateTimer` + `TimerStart(..., true,
   ...)`; it returns an `AiRepeat` (`Stop()` ends it). Exceptions only with a reason in a comment (Exodar's 0.1-s
   ship movement). One-shot timers (`TimerStart(..., false, ...)`) stay as they are.
7. `partial` classes do NOT help with the limits (still one Lua function). Split into separate classes.
8. Class names must be unique in the namespace -- `dotnet build` of the CLI does not compile the AI code, only the
   map build does ("namespace already contains a definition for ..."). `check_refs.py` reports DUPLICATE CLASS.
9. **A local variable hides a type of the same name in its WHOLE block** (0.37.1 break, CS0841): WL code uses
   lowercase API types (`timer`, `unit`, `player`, `trigger`, `dialog`, `effect`) and sometimes names locals the same
   (`timer timer = timer.Create();` in `ChoiceDialogPresenter.Run`). Any `timer.Create()` ABOVE that line in the same
   block then fails. Never add code to a method that declares such a local -- put it in an own method.
   `tools/shattered-legacies/ai/scope_check.py` catches this and nested re-declarations (CS0136).
10. **No NuGet in the sandbox** -- but since 0.72.0 a real C# compile: `tools/shattered-legacies/compile_check.sh` builds
    MacroTools + WarcraftLegacies.Shared + WarcraftLegacies.Source against WCSharp compiled from its GitHub source
    (dotnet 10 + github.com reachable). It does not run CSharp.lua: still `check_refs.py` (Lua limits), `scope_check.py`,
    and JSON files through `json.load` before every drop.
11. **Unqualified calls across classes don't compile** (0.39.2 break, CS0103): a helper added to `SimpleBot` and
    called as `IsActive(...)` from `QuestAutoComplete` (same file, other class). `check_refs.py` reports these as
    UNQUALIFIED since 0.39.3.
12. **Keep file encodings**: WL's C#/JSON files start with a UTF-8 BOM (files in `Ai/` and the fork's folder don't).
    Keep whatever the file had. Python: read `utf-8-sig`, write the BOM back
    if it was there; `/bin/sh` is dash -- `printf '\xef'` writes the text `\xef`, not the byte. Compare BOMs with
    `git show HEAD:<file> | head -c 3 | od -An -tx1` before delivering.
13. **Layers** (0.39.10): nothing in `Ai/` may reference a class outside `Ai/` except WL's own code; fork code uses
    the bot only through `AiApi` (add a method there instead of reaching into `SimpleBot`). `check_refs.py`: LAYER, API.
14. **Markers**: every change the bot needs in an original file gets `// [BOT]` or `// [WORKAROUND]` and an entry in
    `WORKAROUNDS.md` in the same drop (fork changes: the fork's marker and list).
15. **Desync**: never base a decision on wall-clock time, local files or per-client text. Counters for budgets must
    be deterministic (units enumerated, orders issued).
16. **CSharp.lua: no compound assignment to an ARRAY element with a ternary / comparison / logic on the right**
    (0.44.3-0.45.0, silent TICK ERROR on every run): `a[i] += c ? x : y` became `a:get(i) + (c) and x or y` --
    arithmetic on a boolean. A plain variable (`food += c ? x : y`) was translated correctly. Compute the value into a
    local first. `check_refs.py` flags it ("INDEXER COMPOUND").
17. **State slots (0.47)**: per-bot STATE of the planner, army, defence and order throttle is indexed by
    `AiTheatres.S(pid)` (= pid + 24 x theatre while a secondary theatre is serviced, else pid). Player facts (CPs,
    area units, blacklist, counters per bot) stay indexed by the real pid. New per-bot state in those classes: size
    `AiTheatres.Agents`, index `S(pid)`.

## How we work (bot-specific; the general way of working is in the repository's context file)

- Bot work goes to `TODO.md` / `CHANGELOG.md` here; anything that exists only in the fork goes to the fork's files.
- Before proposing a movement change, read `README.md` "Already tried"; add a row there when an approach is dropped
  or replaced (same drop).
- Bot build on every code drop: `AiSetup.Build` (bottom of `AiSystem.cs`); `CHANGELOG.md` entry.
- Keep `TODO.md` and `CHANGELOG.md` current in the same drop; TODO only holds open work.
- Measurements live in `MEASUREMENTS.md` (written by `tools/shattered-legacies/ai/dump_summary.py --append`), so a new chat sees them.
- Testing data comes as `-dump` files (`CustomMapData/WLAI_dump_<time>.txt`). `dump_summary.py` condenses a whole
  game; to read one dump in full, decode:
  ```
  python3 -c "import re,sys;[print(m.group(1)) for l in open(sys.argv[1],errors='replace') for m in [re.match(r'\s*call Preload\( \"(.*)\" \)',l)] if m]" dump.txt
  ```
  The header shows the build -- ignore dumps of another build. Read **PINNED** first (one-off events,
  `TICK ERROR`/`FAILED`), then **BOTS** (state, target, army), **TEAMS**, **PORTALS**, **EVENT LOG**.

## Map data (offline, no game needed)

- `mapdata/WarcraftLegacies/PathingMap.json`: 32-unit cells, rows bottom-up from (-28672, -32256), flag 0x02 not
  walkable / 0x04 not flyable / 0x08 not buildable / 0x40 NOT water. Destructables (trees, WL's `LTrc` rocks) and
  units are NOT in it -- `gen_routes.py` adds trees (64 x 64) and rock doodads; `LTrc` marks removable edges (+-192:
  +-96 left a gap at the Thandol bridge railing). `tools/shattered-legacies/ai/map_query.py` wraps it (walk / area / near / find / around / rect).
- Preplaced units: `Units/<x>_<y>.json`, grouped by area. The names follow NO simple rounding rule (checked in
  0.38) -- append a new unit to the file that already holds its nearest neighbours; never create new files. `TypeId`/`SkinId` **little-endian** (`struct.unpack('<I', b'n0JS')`), unique
  `CreationNumber` (max + 1). Doodads/destructables: `Doodads/*.json`. Object data: `UnitData/<id>.json` (`OldId`
  base, `NewId`, `Modifications`: `unam` name, `uabi` abilities, `uupt` upgrades to), `AbilityData`, `DestructableData`.
  Rectangles: `src/WarcraftLegacies.Source/Regions.g.cs`. The JSON files round-trip exactly with
  `json.dumps(obj, indent=2, ensure_ascii=False)` + the original trailing whitespace (check before editing).
- **A new control point** (0.37.2, Jaina's Sanctum): copy an existing CP's `UnitData` (e.g. `n09C` Alcaz Isle) to a
  free id, rename it, place one unit (owner 24, like every CP) on a walkable 64-aligned spot clear of units. WL's
  `ControlPointSetup` finds it at runtime by its income marker ability (`A0LO` = 10 gold/min, buff B025; markers exist
  for 10/15/20/25/30/50, and since 0.38 `A0ZG`/`B0ZG` = 1 gold). Then add the graph edges (big-endian id, e.g.
  `n0JS` = 1848658515) -- in the edge list of the CP's continent (see "edge list membership" below).
- Map coordinates from the maintainer had sign typos 3 times -- always check them offline first.
- **Doodads block pathing but are not in the pathing data**: the first Maw of Gor'ma rift end stood on a Silithid
  archway -> ground units could not enter the waygate (one-way rift). For portal ends and building spots also check
  `Doodads/*.json` within ~250 (decor like fog/glow is harmless; archways, obelisks, walls are not).
- Fixed building spots: the old Argus ring search tested corners at +-220 and rejected 7 of 8 good spots; Argus
  spots (`AiWorld.ArgusSpotX/Y`) were picked with a flood fill so the exits stay open. Same method for Sulfuron Spire.
- `mapdata/WarcraftLegacies24p` ("1.18a", 24 slots) is an OLD layout: 20 of our graph nodes missing, 65 moved. Not
  supported.

## Engine (WC3) limits -- the constraints behind the movement work

- **Order delay = the pathfinder queue.** Every path request (each order; each queued chain point when it becomes
  active) waits in one queue per game -- bots' and players' alike. Many units + many orders -> players' orders start
  1-2 s late (0.43.1 with 4000+ units, 0.44.2 with 5227). The game clock can run on time meanwhile.
- **Pathing is part of the synced simulation**: delays measured in GAME time are the same on every client
  (desync-safe), unlike wall-clock time.
- **Lua runs in the same frame as the simulation**: a Lua spike is a hitch for everything (0.44.1: 78k ops in one
  slot). Average Lua work is small next to thousands of units; the bot's main engine cost is the orders it issues.
  Op counters (0.40) = spike detector, not an engine-load measure.
- **No group movement**: every unit paths on its own. Units sent to the same point compete for it (crowds at nodes,
  bridges) -- 0.46 tests spreading the points.
- **Waygate teleports drop the queued orders** (0.44.1: 1048 units idle at exits) -> pseudo-portals (0.46).
- **Guard positions** (CONFIRMED 0.48.3): a computer player's unit that runs out of orders walks back to the spot
  where it was TRAINED, ~15-25 s later, with an attack order (so "busy" for every idle check). This was the
  back-and-forth movement. `AiGuard` removes them for all bots since 0.48.4 (`RemoveGuardPosition`, every service).
- **Sleeping creeps** (0.48.5): at night WC3 creeps sleep and units never auto-acquire a sleeping unit -- an
  attack-move army stands next to the camp until day. `AiWake` wakes them (`UnitWakeUp`) once the army is there.
- **Enter-region events fire only on entering**: a unit already inside the region when the trigger matters gets no
  event -- handle that case when the decision is made.
- **Hidden** (`ShowUnit` false) = out of the game world: no target, no collision, not revealed by true sight (not the
  invisibility mechanic). Range searches skip hidden units, player enumerations do not. Pair it with `PauseUnit` when
  units must not act at all (ferries).
- **Game speed**: when the simulation cannot keep up, single player slows down (turn counter behind a stopwatch);
  multiplayer shows lag screens.

## Engine freezes: hard-learned facts (0.80.0)

The freeze hunt of the development builds 0.89.3 - 0.91.4 took about ten builds and many playtests. Details:
`tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md`.

- **Under Proton a "freeze" is usually a dead main thread**, not a loop or a deadlock: a native stack overflow or crash
  kills only WC3's main thread (`virtual_setup_exception` -> `abort_thread`); the picture stops, the process lives on,
  ~120 other threads sleep, the main thread shows `Z` in `ps -L`. Check this first (`FREEZE_DIAGNOSTICS.md`, "Proton:
  is the game thread alive?"); low CPU does not mean deadlock.
- **Read the dead stack before closing the game**: it stays in memory while the frozen game is open.
  `sudo python3 tools/shattered-legacies/ai/freeze_stackdump.py` names the repeating engine functions, the objects
  (RTTI classes, object ids) and strings. One run found what ten builds of guessing (timers, gates, recall, caches,
  portal scans) did not.
- **The engine can recurse forever on object data, with no script involved**: 3706 nested rounds of a tech check
  (`DepCheckAlias`) on Wise Council (`A033`, a 4-level hero skill on the 1-level item ability `AImr`) of The Dark
  Prophet (`OZxj`, new in 0.80), most likely started by a bot learning it -> `AiHeroSkills.NeverLearn`. No Lua or C#
  guard can catch such a loop; the defence is testing new heroes' skills to level 2 by hand (`-testkit`) and keeping
  bots off skills they do not use. Why only this skill and hero is still open.
- **Ability levels above the base's**: missing fields on higher levels fall back to the stock column -- 0 for a
  1-level base. A periodic spell with a 0-s interval loops forever on the cast (Deathwing's `AZwf`). Write every field
  on every level; `tools/shattered-legacies/content/check_ability_levels.py` checks intervals, delays, `acas`, `adur`
  and buff slots against WC3's stock data.
- **What crashed or deadlocked the engine inside synchronous events** (all deferred or removed in 0.80.0): `RemoveUnit`
  and self-destroying triggers inside death / train / hero-skill / revivable / buff-dispose events,
  `BlzSetUnitSkin` on active 8x8 structures, `SetUnitPathing` switched under units that stand in the building (gates),
  `DestroyTimer` on a running timer, waygate exits inside the other gate's teleport zone, removing an active waygate.
  Defer such work out of the event (scheduler, 0-s timer) and pause timers before destroying them.
- **The Lua side can be ruled out cheaply**: `ReentryGuard.lua` logs engine <-> Lua callback nesting from depth 6;
  a freeze with only `armed` in `WLAI_reentry.txt` is not a Lua chain. `-trace freeze` (on with `-autodump`) costs
  nothing per tick and leaves checkpoints (turns, casts, deaths, recalls, gates, skill choices) up to the last second.
- **Process**: one change per build while hunting; a 4,000-line drop without a version (dev 0.90.1) made the
  multiplayer drop impossible to pin down; after any change to code that runs in the first minute, one multiplayer
  test with two clients.

## Movement: hard-learned facts (phase 1, 0.39-0.51)

What cost the most games to find out. Details and numbers: `README.md` "Already tried", `CHANGELOG.md`, `MEASUREMENTS.md`.

- **Measure what the units DO, not only what the bot decides.** Order counts misled twice: 0.46 judged guard-position
  removal by order counts (3-10 x idle-away orders) and kept the guard positions -- which were the back and forth. The
  unit trail (0.48.3, `AiTrack`: one bot's units from their building, every order / turn) found it in one game.
- **Guard positions** (computer players): a unit that runs out of orders walks back to where it was TRAINED, ~15-25 s
  later, with an attack order (so every idle check sees it as busy). Removed for all bots (`AiGuard`, 0.48.4): engine
  turnarounds 4.5 % -> 1.0 % of walks.
- **Never re-order busy units on a timer**; only idle units away from their point (0.39/0.41). Re-issuing attack-moves
  made stop-go stutter; re-sending every rest unit at each target change made rest units walk back and forth (0.44.3).
- **Commit to routes and targets**: re-planning every service or from the straight-line nearest node made armies run
  back and forth (0.42); plan from the group's AREA (0.42.1), re-plan every 30 s, switch only for < 0.5 x the score,
  never to a target farther on foot than the current valid one (0.48.4 "commit").
- **Score targets from the territory AND the army** ("only forward", 0.47): territory distance alone let any point of
  a long border win, the army turned back; creep camps / leftovers scored from where the army stands.
- **Queued attack-move chains** along the route (0.44), one backward tree per destination, 4 kept (0.44.2) -- per-unit
  planning made 34k-op spikes. No group movement in WC3: every unit paths alone; the "group" is bookkeeping.
- **Waygates break chains** (a teleport drops the queued orders): pseudo-portals (0.46) -- the chain ends at the entry,
  a trigger teleports ticketed units and gives them the rest of the way at once. Bot-only by construction.
- **Ferries instead of ship waygates** (0.50): board hidden + paused (`ShowUnit` false = out of the world; keep them OUT
  of every enumeration -- `AiFerries.InTransit`), a boat sails with real move orders (moving it by `SetUnitX/Y` every
  0.25 s stuttered), units land and continue. The boat is the bot's own unit (minimap), invulnerable, removed on landing.
  WC3 clamps move speeds to MinUnitSpeed (150 by default).
- **Missions must travel by route too** (`AiRoutes.MoveVia`, 0.50.1): a plain move order cannot cross the sea or use a
  pseudo-portal -- Maiev stood at the coast once the ship waygates were gone.
- **Player-owned waygates**: "owner + allies only" is right only for WL's private ones (Deeprun Tram n03B, Legion
  Teleporters n0BE, exterior Demon Portal n037). The Dark Portal's waygates follow WL's "Dark Portal Aura Control
  Nexus" -- whoever holds it owns them; with the owner rule both sides lost the Dark Portal for 10-20 min (0.48.5).
- **Theatres** (0.47): one front per walking component, own state slot per theatre (`S(pid)`). The main front moves
  only after ~30 s of empty plans and a 60-s "twice the food" hold -- instant switches moved fronts 36-47 times in 25 min.
- **Empty plans**: hold where the army stands (0.48.1), wait at the nearest closed rock edge of its land (0.48, sticky
  0.48.2) -- holding at the base walked armies home; the old pickers ignore rocks (Brill coast).
- **Defence**: only the army's landmass, within 9000, min 30 s, 45-s cooldown (0.43.2); a CP far behind the group is
  defended by the rest (0.47). Known: the cooldown is skipped when the threat is within 4000 -> defence ping-pong
  (0.48.2 data; phase 3).
- **Sleeping creeps**: units never auto-acquire a sleeping unit -- armies stood at night camps for minutes. `AiWake`
  wakes them once the army is there (0.48.5).
- **Engine load = orders**: every order (and every chain point that becomes active) waits in one pathfinder queue
  for the whole game; thousands of units -> 1-2 s order delay. Levers that worked: idle-only orders, chains, unit
  budget per CP (now 30 + 5), caster cap. The latency probe samples orders to IDLE units -- its numbers change meaning
  when the idle population changes (0.48.4), compare with care. Stopwatch (turn vs real time) is the honest measure:
  0.48.5 multiplayer ~5 s behind at 20 min.
- **Delegate types in fields / signatures (0.70.1)**: CSharp.lua caches delegate types (reflection metadata) in a
  tree keyed by their type arguments. If one delegate's arguments are a prefix of another's -- `Func<unit>` (unit)
  vs `Action<unit>` (unit, Void) -- the shorter one can come back nameless and map init dies with "invalid value
  (nil) at index N in table for 'concat'" (0.69.0: escort `Func<unit>`; no control points, no scoreboard). Give a
  new callback a distinctive signature (a parameter) and run `tools/shattered-legacies/ai/delegate_check.py` on
  the built `artifacts/war3map.lua`.
- **Spells (0.70)**: WC3's computer AI casts spells by their BASE ability, so only Channel-based (`ANcl`) spells
  need the bot; `AiSpells` orders them (order string = `Ncl6`). Never order a unit that is casting something else
  (the engine's own Blizzard would be cut); a cast drops the queued chain (re-chain, `AiArmy.ExitPass`).
- **Spells by order**: a bot could not cast WL's Legion ritual A00J (a Death and Decay variant inside the Book's item
  spellbook) -- "volcano" (its object-data order string) and "deathanddecay" were both refused. The bot performs the
  ritual itself and completes WL's quest (`AiRitual`, 0.51). Changed order strings work only for Channel-based abilities.
- **Offline replay beats guessing**: the Dark Portal bug (0.48.5) was found by replaying the planner's two Dijkstra
  searches in Python on `AiRoutes.g.cs` + the dump's NODES / portal list (owner names with spaces broke the first regex
  -- parse `own=(.*?) unc=`).

## WL facts that bit us

Engine / API
- **A periodic spell with a 0 interval hangs the game for good** (0.90.2: Deathwing's Searing Breath AZwf, base Abof,
  levels 2-3 without Hfs2 / Hfs4 -> 0.00 s). No Lua error, no log line, the picture stops. An ability with more levels
  than its base takes the stock column for the missing fields, and that column is 0 for a 1-level base (no column at
  all above level 4). `tools/shattered-legacies/content/check_ability_levels.py` (run by `check_json.py`) checks every
  ability against War3Api's stock data -- run it after every ability data change.
- **A freeze leaves only what was written before it.** The heartbeat (every 5 s since 0.91.0; written to `CustomMapData\ShatteredLegacies` since 0.91.0) and the checkpoints are
  the whole record; event-trigger callbacks (`TriggerAddAction`) are not in the task ring unless they go through
  `AiApi.Safe`. A ring that ends with matched begin / end pairs says: not inside a periodic task that ran before the
  last heartbeat -- nothing more.
- `ControlPointManager.Instance.GetFromUnitType()` **throws** for non-CP ids -> always `SimpleBot.SafeCp()`.
- Player slots 24+ (neutrals) also report `PLAYER_SLOT_STATE_PLAYING`; only 0-23 are real players.
- `LegendaryHero.PermaDies` is set-only; detect death via `LegendaryHero.Died` or ability `LEgo`.
- Gates are lowercase-h custom units; gate destructables use big-endian FourCC.
- **A WL gate is ONE morph switch** (Robo-Goblin based, A0NZ / A0O0 on both forms): the same button opens and
  closes, there is no "open" or "close" event of its own. The state is the unit type -- closed = the normal form
  (h00K ...), open = the morphed form (h00L ...); `AiGraph.ClosedGateTypes` lists the closed ones. Open with order
  "robogoblin", close with "unrobogoblin"; a closed-again gate shows up as SPELL_FINISH of the morph on a closed type.
  0.91.0 `AiBotGates` keeps bots' gates open from these events (a player who takes the gate keeps the switch).
- WL removes Neutral-Passive units from whole areas at runtime -> AI-created portals are owned by Neutral Extra (26).
- Some heroes can't walk (Old Gods' god heroes): anything sending "the best hero" must filter `GetUnitMoveSpeed > 1`.
- Choice names (`IChoice.Name`) and other `Loc.Get` text are localized PER CLIENT -- never base a synced decision on
  them (desync). Decide from objects/types.
- `Geography.Landmass()` returns -1 for islands, isolated realms (Black Empire / Maw of Gor'ma) and 9 Kalimdor CPs.

Map mechanics
- **Rocks**: WL blocks paths with invulnerable `LTrc` rock destructibles (`Setup/RockSetup.cs`, `RockSystem`), removed
  at a turn: Bridge Rocks (Thandol Span, `Regions.BridgeAmbient`) turn 30, Northrend rocks turn 6, Kalimdor south and
  AQ by quests. The Thandol bridge itself is only made invulnerable (walkable); the rocks are what blocks it. Not in
  the pathing data. The AI's "thandol" gate follows the real rocks since 0.37.2 (before: guessed 20:00 -> dwarves
  stood at the rocks for 10 min).
- (OLD frontier picker only, `-route off` / fallback:) **Edge list membership defines a node's continent**: `ResolveEdgeSet` counts a faction's CPs per list (Combined /
  Kalimdor). An edge in the WRONG list turns its end node into a node of that continent (0.37.1: the rift edge in
  Combined made the Maw an EK node -> Black Empire walked the EK graph all game). Cross-continent edges belong in
  ONE list (the home side of the factions that use them) or are gated and handled by the edge-set logic.
- Graph gate flags (`Edge.Gate`) must be opened by code: `legion`/`prelegion` (AiLegion), `greymane`/`tomb`/`thandol`/
  `oldgods` (AiGates). `greymane` was never opened from v25 to 0.35.4 -- a new flag needs its opener.
- (OLD frontier picker only; the route planner walks the generated graph with closed rock edges:) A frontier can come
  from an ALLY's node on the far side of a barrier (Ironforge got Arathi through an ally node
  north of the closed bridge): the graph says reachable, the army can't get there. The stuck blacklist (4 min, then
  5/10/20 min skip since 0.37.2) limits the damage; real fix = walking costs (TODO, CP graph weights).
- Waygates: a landing spot on/near a building or preplaced unit lets flyers through but not ground units. Keep portal
  ends on open ground (`LandBeside` keeps 250 from buildings). Waygate n036 carries A01M/A023 "Anti Portal Blocking"
  (1000-range immolation); AI portals shrink it to 250.
- **Two graphs** (until phase 2): the route planner uses the GENERATED graph (`AiRoutes.g.cs`, drawn by
  `tools/shattered-legacies/ai/render_map.py`); the OLD hand-written graph (`AiConfig` edges) is only the fallback picker's -- but it is
  what `-edges` draws in game and what the dump's EDGES sections list. The maintainer's 0.46 edge list was made from
  the old graph; the generated one already matched 12 of its 13 items. Always say which graph you mean.
- **Dark Portal** (Outland <-> Blasted Lands): WL's Fel Horde quest "The Dark Portal" (`QuestDarkPortal`, global)
  completes at turn 10, or earlier by research R02C at Hellfire Citadel, never before turn 8. It then shows and
  activates three preplaced waygate pairs (n036, owner Neutral Hostile, hidden until then). The route graph reads
  active neutral waygates every 30 s -- yet the 0.45.0 dump at 540 min had no Dark Portal edge (cause open, 0.46
  lists WL's own waygates in the dump).
- **Graph generator inputs** (0.46.2): terrain (PathingMap), trees, LTrc rocks, WC3 pathing blockers (YTpb / YTlb
  64, YTpc / Ytlc 128; air-only YTfb / YTfc / YTab / YTac ignored), custom doodads with their own `dptx` pathing.
  NOT known: standard doodads' built-in pathing (no game data in the repo) -> `tools/shattered-legacies/ai/route_exceptions.txt`.
  Rocks (0.46.3): removable = types WL's code registers in a `RockGroup` (LTrc, B013 whirlpools -- read from the
  source by the generator); other LTrc-based customs are walls. `route_exceptions.txt`: `remove`, `add`, `node @x,y`.
  Custom DESTRUCTABLE pathing is mostly bridges (walkable) -- never mark it as blocking (that split Outland).
- **Naval waygates**: WL's "Water Passageway" pairs (n03Q / n03S, Neutral Passive) stand on deep water for SHIPS
  (Thandol Span; Highbank <-> western Kalimdor). Not army edges (0.46.1 skips waygates on / to unwalkable ground).
- The Sunwell (`n001`) and Sunwell Corrupted (`n079`) are **capitals**, not CPs. Win threshold: 90 CPs per team.
- Shared quests (`SharedQuestRepository.RegisterQuest`: Tomb of Sargeras, Yogg-Saron, Ragnaros, ...) are ONE instance
  added to every faction -- completing it for one completes it for all.

Units and production
- A faction's units, heroes, buildings, limits and categories come from `src/WarcraftLegacies.Shared/
  FactionObjectLimits/<Faction>ObjectInfo.cs` (`ProcessObjectInfo` in the faction class); only the FIRST category is
  used by `Faction.TryGetObjectByCategory`. Which building trains what: map data `UnitData/<building>.json` `utra`.
  Unit requirements: `ureq` (often a "QUEST_COMPLETED" research set by a quest's `ResearchId`).
- Hero ids start with a capital H/O/E/N/U; Z.../R... entries in ObjectInfo are researches.
- Production since 0.38: each building trains from its own list (`AiData.Trains`), least-ordered type first,
  only types with met requirements (`SimpleBot.RequirementsMet`); heroes first, the bot saves gold for an available
  hero. Before (category pools -> building kinds) only 105 of 448 unit types were trainable; now 248 (rest: ships,
  builders, quest/summon units). Vanilla buildings used unmodified have no `utra` in the map data -> their WC3
  default lists are in `unit_scan.VANILLA_TRAINS` (Crypt, Ancients) -- extend it when the scan shows such gaps.
- Gold was the hidden hero blocker: bots spent everything on units each turn (Quel'thalas ~18-110 gold), so
  available heroes (Rommath after "The Blood Elves") were never bought.

Economy
- Income/min = CP values (10-50 each) + `PlayerData.BonusIncome`, paid every second by `ControlPointManager` -- **to
  HUMAN slots only** (`EnumeratePlayers(Playing, User)`). Computer slots got nothing until 0.44.2 (`AiIncome` now pays
  them the same). Every faction's `StartingGold` adds `Income` to `BonusIncome` for 10 turns -> WL's early bonus ends
  at 11:00.
- The strength-vote bonus is a per-production-turn `SetPlayerState` (pays more the fewer bots there are). Scale since
  0.43.1: Recruit -13, Soldier -6, Veteran 0, Commander +13, Warlord +25. Before 0.44.2 it was the bots' ONLY income.

Quests and story
- **Click menus**: every WL dialog is a `ChoiceDialogPresenter`. Since 0.37.1 computer players pick through
  `BotChoicePolicy.Pick` (set by `AiChoices`). Without a pick: option 1 after 24 s (bot orcs always Frostwolf, the
  Scourge "No invasion"). `AiSetup.Setup()` runs before `FactionChoiceDialogSetup.Setup()` in `GameSetup.cs`.
- **Arthas**: Scourge quest "The Culling" (Stratholme destroyed while Lordaeron's "Line of Succession" is open)
  permanently removes Lordaeron's Arthas (Hart) and lets the Scourge train its own (UEAR; N023 after "The Ascension"
  -- same legend, new unit type). Both legends are named "Arthas Menethil".
- **Legion summon**: "Under the Burning Sky" = the ritual A00J ("Summon the Burning Legion", order `volcano`, 180-s
  channel, 410 mana, needs R04T "Legion exists") in the Book of Medivh's spellbook (item I006, A0BT); Kel'Thuzad has
  A00J natively. The quest completes on the cast; WL opens the exterior Demon Portal (n037) WHERE THE CASTER STANDS
  and points Antoran's n03C at it; WL gives the caster spell immunity while channelling. "Book of Medivh" quest (one
  per faction): Dalaran's capital dead + a unit at the pedestal (Legion: any unit; others a level-12 hero). Since 0.49
  this is the ONLY summon: a bot Legion / Scourge hero with the Book -> since 0.51 the bot performs the ritual itself
  (`AiRitual`: 180-s channel, timer, then WL's quest completed and WL's portal moved from (0,0) to the spot) -- every
  bot cast ORDER of A00J was refused (0.50.0 / 0.50.1, "volcano" and "deathanddecay"); no Sunwell event, no
  `-legion`, no Felwood teleport. `ObjectiveCastSpell.Caster` has a private setter -- no caster for a bot completion.
- "Twilight of the Gods" = Archimonde ENTERS `Regions.ArchimondeChannel` -> 420 s channel (any order breaks it).
- "Fireland Invasion" (Skywall) rescues the Sulfuron Spire base. Skywall's own Ragnaros hero ("Lord of the
  Firelands", U02K) comes from its quest "Emissary of the Firelands" -- not the neutral boss.
- **Highbank** = reward of Kul Tiras' "Eliminate Piracy" (Booty Bay + Katherine), not a backup start.
- **Subdue/Pillage** (trolls, tauren, ogres) is Warsong only (CP + Grom). Frostwolf gets trolls/tauren from plain
  quests and has no ogre quest.
- Hero-visit quests are `ObjectiveHeroWithLevelInRect` / `...ReachRect` / `ObjectiveLegendInRect`; read level and
  `Regions.X` rectangle from the quest class (Ragnaros 10 in WL, our rule 12; Yogg-Saron 14; Tomb of Sargeras 10).
- Ramzes the Horror = `h0BD` (-20185,-4704, carries an artifact); Ysondre `n04X` (-8240,9090); Taerar `n04S`
  (-17908,-6308). Old Gods rift ends: Maw of Gor'ma (`AiConfig.RiftMawX/Y`, -27768,-7864) and the Twilight Highlands
  end 100 north of the preplaced `n07E` (22545,-4684 since 0.45.0; `n07E` at -4784 is removed at opening).
- Computer players' units use some abilities on their own (e.g. Blink) -- that is WC3's built-in unit AI, not ours.
- Yogg-Saron: after "The Beast With a Thousand Maws" the completing player owns the prison (`yLL4`, 4160,23424),
  which must cast "Free Yogg-Saron" (`LLLN`, channel, order `selfdestruct`); Yogg (`U02C`) then appears as a Neutral
  Aggressive boss. Storm Peaks CP = `n02S`.
- "Plague of Undeath" (Scourge, turn 8-11) rescues the Stratholme Scourge base (`Regions.StratholmeScourgeBase`) and
  refunds enemy structures there -- CPs are never refunded (`IsRemovable`), but their towers fight on.
- Hidden units (WL's rescue preparation) are NOT found by range searches -- "not found" is not "dead".
- WL heroes cost 100 gold (map data); bot heroes are free since 0.38 (`AiTech.FreeOrder`).
- Gate sweep is wanted (maintainer: bots must not use the gate mechanic; forcing bots to open gates failed). New
  gates are caught by an enter-map trigger since 0.38.

Your setup
- Freezes on the maintainer's Linux/Proton setup came only with alt-tabbing (also without autopilot). 0.37.1, turn
  17: picture frozen, sound kept playing. Points to the graphics layer -- but music streams on its own thread, so
  sound alone is no proof. Not an AI bug until a freeze without alt-tabbing (or on Windows) shows up.

## Key mechanisms (where to look)

- **Targeting** (default, `-route on`): `AiRoutes.Pick` -- Dijkstra from the bot's own nodes (territory) over the
  generated graph; candidates = CPs (neutral half cost, quest CPs on the front 0.3), enemy buildings in node areas,
  leftovers in own areas (+2500), creep camps (+3000); 10-min lock on player-owned targets, stuck blacklist, stickiness.
  Fallback / `-route off`: the old frontier picker `SimpleBot.PickGraphTarget` on the hand-written graph
  (`AiGraph.Combined` / `Kalimdor`, merged at the Legion summon) -- to be deleted once the planner is proven.
- **Movement** (`-chain on`): `AiArmy.Issue` -> `AiRoutes.Chain` (queued attack-moves along the route; portal legs end
  at the entry with a ticket -> `AiPortals` teleports, `AiFerries` boards / sails / lands); the attack group / rest /
  staging logic in `AiArmy.Attack`; defence `AiDefense.Pick` before targeting; missions `AiRoutes.MoveVia`; theatres
  `AiTheatres.Split` / `S(pid)`; guard positions `AiGuard`; sleeping creeps `AiWake`; commit / why in `AiRoutes.Pick`.
- **Measuring movement**: `AiTrack` (TURNAROUNDS all bots, TRAIL one bot, `-track`), `AiObserve` (activity, returns),
  `AiProbe` (order latency), `tools/shattered-legacies/ai/back_forth.py`, `tools/shattered-legacies/ai/dump_summary.py`.
- **Bot bonuses**: `SimpleBot.HasPerks(p)` -- real bots and test-mode autopilot only.
- **Command switch**: `AiDebug.Access` (`Off` release / `HostOnly` / `Everyone`); levels Read / Heavy / Control.
- **Portals**: live waygates read every 30 s (`AiRoutes.CheckPortals`; owner rule `PrivateGate`), bot portals
  (`AiPortals.AddBotPortals`: Tomb <-> Argus, rift), Legion teleporters, the Dark Portal fallback, ferry piers
  (`AiFerries.AddEdges`; harbours = `AiGraph.Portals` phase "ship", lanes `AiLanes.g.cs`). No visible bot waygates
  any more (`AiLegion.CreatePortals` creates none). Old picker only: `SimpleBot.TravelDist2`, `Edge.Weight`.
- **Legion summon**: `AiRitual` (Book carrier, bot ritual, portal placement); `AiLegion.CheckLegionSummoned` runs the
  summon handling (graph switches, war chest, betrayal, `CheckDemonPortal`).
- **Missions**: Ragnaros (`AiMissions`, real level-12 hero), hero visits (`AiHeroVisits`, `AiConfig.HeroVisits`),
  kill targets / area clears (`AiConfig.KillTargets`, `ClearAreas`, `RequireType`). Heroes on a mission are in
  `AiState.MissionUnits`. Stranded heroes: `AiHeroCare`. Bot menu picks: `AiChoices`.
- **Bot strength vote** (`AiGoldVote`, 49 s) sets `SimpleBot.BotGoldBonus`; free hero revive needs a living altar.
