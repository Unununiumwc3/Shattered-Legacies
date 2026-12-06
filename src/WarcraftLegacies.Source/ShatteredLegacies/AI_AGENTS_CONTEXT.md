# Context for AI assistants -- Shattered Legacies (start here)

Read this first. Then, depending on the task:
- **fork content** (timelines, new factions, map content, fork rules): `TODO.md` here, then `Timelines/TIMELINES.md`
  (how) and `Timelines/SCENARIO_CONCEPTS.md` (what);
- **the bot**: `../Ai/AI_AGENTS_CONTEXT.md` (the bot's architecture, hard-learned facts) and `../Ai/TODO.md`.

"AI" in file and class names means the **bots**; this file is about **AI assistants** working on the code.

## State (0.80.0)

- **0.80.0 is one release for the development builds 0.80.0 - 0.91.4** (2026-11-26 to 2026-12-06; the git history
  squashes them into one commit, tag `v0.80.0`). Code comments and notes that name a 0.8x / 0.9x build belong to it.
  The next build is 0.80.1.
- **The freeze hunt** (dev builds 0.89.3 - 0.91.4; single player froze at 20-55 min, one build dropped multiplayer at
  the start): the dead stack of a frozen game showed an engine loop on Wise Council (`A033`) of The Dark Prophet;
  bots no longer learn it. Playtest of the fix: open (`../Ai/TODO.md` "Freeze"). Read "Hard-learned facts" below and
  `tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md` before touching ability data or chasing a freeze.
- **Development state**: 0.80.0 (patches on top of the pushed branch; the maintainer applies, builds and playtests in
  bulk). Everything since 0.52 is in `CHANGELOG.md` (fork) and `../Ai/CHANGELOG.md` (bot).
- **Every slot has its fallback**: `Timelines/TIMELINES.md` section 0 (base, seat, team, code). Most are **conquered,
  not defeated** (`Core/Conquest`, `Core/LastConqueror`); five live in **void dungeons** (`Dungeons/VoidDungeons.cs`,
  `Timelines/VOID_DUNGEONS.md`). On hold: Maiev, Twilight's Hammer as a faction. Still open: the Garithos path (D1)
  and the Great Alliance (`Timelines/SCENARIO_CONCEPTS.md` sections 7 and 8).
- **Next work**: the playtest lists and the planned items of `TODO.md` ("6. Faction by faction"); bot: `../Ai/TODO.md`.
- **Reusing the 24p map**: read `tools/shattered-legacies/content/README.md` FIRST -- the steps of an import set and
  WL's rules a copied faction must follow (object limits or WL refunds the unit, Flight / Navigation, tooltip
  placeholders, workers, command card, LFS).
- **How we work**: the maintainer edits nothing by hand. The assistant clones the repo in the sandbox, makes the
  change, runs every check, and hands over ONE `git apply` patch per version; the maintainer applies, commits, builds
  on Windows (`dotnet build src\WarcraftLegacies.Source` first, then the CLI and `json-to-w3x publish`), playtests,
  and sends screenshots / `-dump` files. Version bump in every code patch (`AiSetup.Build` in `Ai/AiSetup.cs`,
  `appsettings.json`), both changelogs.
- **Checks before every patch**: `tools/shattered-legacies/compile_check.sh` (a real C# compile without NuGet, 0.72),
  `tools/shattered-legacies/ai/check_refs.py`, `using_check.py`, `scope_check.py`, `check_build_data.py`,
  `gen_spells.py --check`; after map data changes `tools/shattered-legacies/content/check_json.py` (also unknown ids
  in ability / training / build lists, 0.86.1), `void_dungeons.py --check`, `dungeon_content.py --check`; then
  `git apply --check` on a clean worktree of the base.
- **Generators** (never edit their output): `gen_hourglass.py` (Hourglass; it does not delete stale files -- remove
  them by hand), `timeline_overview_gen.py` (the drawio), `import_24p.py` (24p objects, object limits, id constants,
  main-map equivalents; sets FORSAKEN, KEZAN, DARK_IRON ...), `kezan_objects.py`, `forsaken_heroes.py`,
  `ashtongue_objects.py`, `ebon_blade.py`, `deathwing.py`, `minor_factions.py` (the conquered fallbacks' objects),
  `dark_iron.py`, `content_088.py` (0.88's hand-made objects; run after `import_24p.py`), `void_dungeons.py` (dungeon objects), `dungeon_content.py` (creeps and props ->
  `Units/Dungeon_Content.json`), `terrain/copy_area.py` (24p terrain into the void), `gen_ai_data.py`,
  `gen_build_data.py`, `gen_routes.py`, `gen_lanes.py`, `gen_spells.py` (rules in `spell_rules.txt`),
  `content_index.py` (`Content/`). `terrain/exodar_move.py` was a one-shot (0.87.0).

## The project in one paragraph

**Shattered Legacies: Botified Realm** is an unofficial fork of **Warcraft Legacies 4.8.2** (a Warcraft III Reforged
map written in C# with WCSharp and transpiled to Lua by **CSharp.lua**). It stays on 4.8.2 because 5.x removed the
Old Gods; changes from WL 5.x come in by cherry-pick only. Repo: `https://github.com/Unununiumwc3/Shattered-Legacies`,
branch `botified-dev`, tags `v0.MINOR.PATCH`. Never present it as "Warcraft Legacies" or "WL" in anything players see
(lobby, loading screen, chat): the original maintainer asked for that, and players mistook the fork for an official
release. Attribution and the fork notice ("based on Warcraft Legacies", "not the official version") stay -- he asked
for those too.

**Three layers** (`README.md`):
- WL 4.8.2 -- touched as little as possible; every change marked (`[BOT]`, `[SL]`, `[WORKAROUND]`).
- `src/WarcraftLegacies.Source/Ai/` = the bot. Goal: a pull request to the original Warcraft Legacies (`Ai/*.cs` + the
  `[BOT]` hooks). It contains **no fork content** and never uses fork code. Its docs describe the bot only.
- `src/WarcraftLegacies.Source/ShatteredLegacies/` = the fork's own content. It may use the bot, but only through
  `Ai/AiApi.cs`. `tools/shattered-legacies/ai/check_refs.py` enforces both directions (LAYER, API).

Markers in WL files: `// [BOT]` = hook the bot needs (list: `../Ai/WORKAROUNDS.md`), `// [SL]` = fork change (list:
`README.md`), `// [WORKAROUND]` = temporary. Find them with `grep -rn "\[BOT\]\|\[SL\]\|\[WORKAROUND\]" src`.
Every change to a WL file gets a marker and a row in the matching list in the same drop. Map data (JSON) cannot hold
comments -- it is only listed.

## History of the work (0.52 - 0.58; the state is at the top)

- **0.52.0 (released, map works)**: the structure is in place -- `Timelines/` (`Core/` engine, `TimelineCatalog`,
  `Factions/<X>/`), `Bot/`, separate docs for bot and fork, tools in `tools/shattered-legacies/`. Behaviour as in
  0.51.1: one turning point per faction, mostly placeholders (all replaced or removed by 0.87.1); Kul Tiras -> Kezan
  Enterprise was the only real one.
- **Content index (after 0.52.0, tools / docs only)**: `Content/` lists what the main map, the 24p map and stock WC3
  offer, used or unused. Use it for every content question instead of scanning the map data:
  `grep -i <name> Content/units.tsv`, browse `Content/REUSE.md`. Content is named `<map>:<id>` (`24p:u011`).
- **0.53.0**: the turning-point core -- turning points are WL quests (`Core/TurningPointQuest`), the Hourglass of
  Fate has one research per turning point (generated by `tools/shattered-legacies/timelines/gen_hourglass.py`), the
  effect library (`Core/Effects/`), the fork's defeat rule (`Rules/EliminationRule`: no CP for more than 5 turns; an
  unused fallback starts instead; removed in 0.80.0 together with WL's elimination), pilot Quel'thalas -> WL's
  Sunfury (no Sunfury pick any more). Waits for the playtest (`TODO.md`, step 2).
- **0.54.0**: the betrayal structure -- any objective as trigger, effects on the trigger, several turning points per
  faction, the split ("one player becomes two", `AiApi.TakeOver`) and spawn effects, the fork's first own faction
  (`Timelines/Factions/Forsaken/`, object limits in `src/WarcraftLegacies.Shared/ShatteredLegacies/`); pilot:
  Quel'thalas' betrayal -> Forsaken (placeholder tech).
- **0.55.0**: the import tool (`tools/shattered-legacies/content/import_24p.py`, import sets per faction) and the
  Forsaken tree from the 24p map, Sylvanas' phases, the quests "Free Will" and "The Throne of Lordaeron".
- **0.56.x**: Sylvanas' three phase heroes (`forsaken_heroes.py`), "Plague Research" (`ObjectiveRepeatingKills`),
  income for new starts. 0.56.1: her new skills had the stock tech requirement (invisible after learning).
- **0.57.0**: the Forsaken reworked (Domination, Ghostform, level-6 / Free Will / Tier 4 gates, ships), the Undercity
  as the first instance (`Core/Effects/Instance`), Hourglass models per faction.
- **0.57.1**: free slots are lobby computer slots "NPC" (P11, P14, P20; reserved for the bot until a split), late
  factions' starting quests, the Throne via holding the Capital Palace, the Undercity built after WL's corner hiding.
- **0.57.2**: the free slots are fixed computer slots (the map's "fixed player settings" keep humans out); the bot
  completes a bot faction's starting / deadline quests in the last 30 s of the turn before (deadline read from WL's
  `ObjectiveExpire`, no list), arriving factions get the same time from their arrival.
- **0.58.0**: Kul Tiras -> Kezan Enterprise rebuilt -- the second full faction of the fork, the same template:
  import set `KEZAN` (`force`: copied although WL keeps creep versions under the 24p ids), `KezanEnterpriseFaction`,
  `KultirasFallback` (hidden base -> `StartArea.Take` with `MainEquivalents`, `LeaveBehind.ToHeir`), oil
  (`KezanEnterpriseOil`), five quests. Next: the playtest, then the Forsaken's small issues (step 4). Every new turning
  point follows `Timelines/TIMELINES.md` sections 3 and 4; new content comes through an import set.
- **0.59 - 0.87**: one line each in `CHANGELOG.md`; the fallbacks as they are now: `Timelines/TIMELINES.md` section 0.
- **Bot side**: phase 2 (restructure) is the bot's next step (`../Ai/TODO.md`); fork work does not wait for it --
  anything the fork needs from the bot is one `AiApi` method.
- The maintainer plays test games in the Windows VM and reports what he sees; he recycles content, he does not create
  assets.

## Building blocks so far -- reuse them, do not rebuild

Everything a new faction's content needs exists once; `Timelines/TIMELINES.md` sections 1-4 explain each.

| Need | Building block | Where |
|---|---|---|
| a turning point (fallback, betrayal, sub path, pick) | `TurningPointDef` in `TimelineCatalog` -> a WL quest (`TurningPointQuest`) with a trigger + the Hourglass decision | `Timelines/Core/` |
| a 24p faction whose ids the main map uses for something else (WL's creep versions) | import set with `"force": True`; preplaced creep units become the copies with `StartArea.Take(..., <X>Objects.MainEquivalents)` | `import_24p.py`, `KultirasFallback` |
| a count only code knows (rigs built, ...) | `ObjectiveCounter` (`Add(n)`) | `Timelines/Core/` |
| an end goal "hold N gold" | `ObjectiveHoldGold(n)` | `Timelines/Core/` |
| a line on the scoreboard (end goals, a faction's numbers) | `ScoreboardLines.Add(() => text or "")` | `Rules/` |
| control points a faction gets when it arrives | `StartCps.Give(p, cpTypes...)` (neutral ones only) | `Timelines/Core/Effects/` |
| something that happens when a faction falls (defeat or its fallback) | `TimelineSystem.FactionFell.Add(name => ...)` + `Faction.ScoreStatusChanged` | `Timelines/Core/` |
| an autocast bots should use | switch it on by code (its "on" order) and track toggles by `EVENT_PLAYER_UNIT_ISSUED_ORDER` | `KezanEnterpriseOil` / `Bombers` |
| a vassal on the team of whoever holds its seat CP (conquered, not defeated) | `Conquest.Register(vassal, seatCp, overlord, undefeatable, keepTeam, conquestText)`; the first overlord from `LastConqueror` | `Timelines/Core/` |
| one destination several slots may claim (first come) | `ExclusivePath` | `Timelines/Core/` |
| income per turn / heroes coming back | `TurnLevy`, `HeroRevival` | `Timelines/Core/Effects/` |
| an objective at a place (minimap icon) that code completes | `ObjectiveAt(text, x, y).Complete()` | `Timelines/Core/` |
| a successor's heroes removed instead of inherited | `LeaveBehind.RemoveHeroes(p, keep)` | `Timelines/Core/Effects/` |
| units any player can buy | a limit in EVERY faction (`FactionManager.FactionRegistered` + `ModObjectLimit`), or WL refunds them | `KezanEnterpriseSlaveCamps` |
| a hand-made object of a fork faction | a small generator next to `import_24p.py` (`forsaken_heroes.py`, `kezan_objects.py`) | `tools/shattered-legacies/content/` |
| leave behind to a lore heir | `LeaveBehind.ToHeir(p, "<faction>", keep)` (heir on the same team, else neutral hostile) | `Timelines/Core/Effects/` |
| its trigger | any WL objective (`MakeTrigger`); `ObjectiveHqLost` (default), `ObjectiveLegendKilledBy` | `Timelines/Core/` |
| the decision button | `tools/shattered-legacies/timelines/gen_hourglass.py` (decision + condition research, button position) | generator |
| what happens | effects: `SwapFaction`, `SplitFaction` (one player becomes two, bot on a free slot), `LeaveBehind`, `StartArea` (hidden base), `Spawn` (start kit), `ChangeTeam`; `OnTrigger` (e.g. a hero lost for good); `Prepare` (map setup) | `Timelines/Core/Effects/` |
| a new faction | `Faction` subclass + object limits generated into `src/WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/` (+ one `[SL]` line in `ObjectInfoRepository`) | `Timelines/Factions/Forsaken/` |
| its units / buildings | an import set in `tools/shattered-legacies/content/import_24p.py` (24p objects with new ids, dependencies, models; knowledge costs) | generator |
| a hero that changes with the story | one hero type per phase, `Legend.UnitType = ...` (WL carries over life, mana, XP, items); generated by `forsaken_heroes.py` | `ForsakenSylvanas` |
| its quests | WL `QuestData` + WL objectives (`ObjectiveLegendLevel`, `ObjectiveControlPoint`, `ObjectiveCapitalDead`, `ObjectiveQuestComplete` ...); a repeatable reward: `ObjectiveRepeatingKills`; another faction's state: `ObjectiveFactionState` | `Timelines/Factions/Forsaken/Quests/` |
| a base of its own (an "instance") | a **void dungeon**: 24p terrain copied into the map's unused void (`terrain/copy_area.py`), its objects from `void_dungeons.py`, the gate pair from `Instance` (`Entrance`, `Close()`, `MoveEntrance`); the south-west squares are gone (0.83) | `Dungeons/VoidDungeons.cs`, `Timelines/Core/Effects/Instance.cs`, `Timelines/VOID_DUNGEONS.md` |
| gates in a tech tree | condition techs (granted by a quest's `ResearchId`) as requirements set in the import set (`"set": {id: {"ureq": ...}}`, `=XXXX` = a main-map id) | `import_24p.py` |
| money for a new start | 150 gold per turn for 10 turns (`TimelineSystem.GrantArrivalIncome`), 10 turns of grace from the defeat rule | `Timelines/Core/TimelineSystem.cs` |
| the bot | `AiApi.TakeOver`, `RegisterHeroes`, production data (`SL_BUILDINGS` in `gen_ai_data.py`) | `Bot/SlBotSetup.cs` |

## Hard-learned facts (each cost a playtest)

The bot's engine-level facts (freezes, native crashes, what WC3 does under Proton) are in
`../Ai/AI_AGENTS_CONTEXT.md`, "Engine freezes: hard-learned facts". The ones that concern content and map data:

- **Ability levels above the base's** (dev 0.90.2, a hard freeze): an ability raised above its base's level count takes
  the stock column for every field a higher level leaves out -- 0 for a 1-level base, nothing above level 4. A
  periodic spell with a 0-s interval loops forever in the engine on the cast: the picture stops, no error (Deathwing's
  Searing Breath AZwf, levels 2-3). Write every data field on every level (the generators too) and run
  `tools/shattered-legacies/content/check_json.py` (it runs `check_ability_levels.py`).
- **The Wise Council freeze** (dev 0.89.3 - 0.91.3: about ten builds and three full playtests, freezes at 46-53 min):
  - What happened: WC3's main thread died of a native stack overflow -- picture stops, sound may go on, no Lua error,
    no log line except Proton's `stack overflow`. The dead stack (`tools/shattered-legacies/ai/freeze_stackdump.py`,
    run while the frozen game is still open) showed 3706 rounds of one engine tech check (`DepCheckAlias`) on Wise
    Council (`A033`, a 4-level hero skill on the 1-level ITEM ability `AImr`, WL data) of The Dark Prophet (`OZxj`,
    the Zandalari hero added in 0.80). Fix: bots never learn Wise Council (`AiHeroSkills.NeverLearn`).
  - Known: the engine itself can recurse forever on object data -- no script involved, so no guard in Lua or C#
    catches it; the hero was new and his kit was never played to level 2 before he went into long bot games.
  - Open: why only this skill on this hero (other item-based hero skills such as Archmage's Council or Carnage are
    learned to level 2 by bots without trouble). `-testkit council` checks whether players are hit too.
  - Rules: (1) a new hero, or a hero skill built on an item or unit ability, gets a short session (`-testkit`,
    `-autopilot off`) in which every skill is learned to its second level by hand before it goes into long games;
    (2) prefer hero abilities as bases for hero skills; an item or unit base is a risk to test, not a shortcut;
    (3) a freeze without a Lua trace is read from the dead stack, not guessed -- ten builds of guessing (timers,
    gates, recall, caches) did not find it, one post-mortem did; (4) one change per build while hunting.
- **Multiplayer dropped every game at the start** (0.90.1): terrain visible, then -- when the factions and the
  scoreboard were set up -- every client on WC3's score screen (where a desync, and also a defeat, puts you). Single
  player was fine, so it was not seen before the multiplayer test. 0.90.2 + "fix 2" made it go away; they were not
  tested one change at a time, so the cause is NOT isolated. What they changed at the start: `AiFreezeWatch.Setup` (now `AiDiag`),
  `SimpleBot.IsShipyardType` (0.90.1 re-read every faction's categories for every candidate building in every
  production / builder pass), `AiBudget.On`, the gate counters; turn 20+ only: the defeat rule removed. Lessons that
  hold either way: test one multiplayer game with two clients after any change to code that runs in the first minute
  (setup, picks, scoreboard, Hourglass, `OnCreated` of unit traits); no handle created inside `GetLocalPlayer()`; no
  decision on localized text; no decision on the ORDER of a `Dictionary` / `HashSet` keyed by handles (CSharp.lua
  enumerates them with Lua's `next`).
- **Changes to WL files without a marker** (0.90.1: `SetUnitPathing` in `Shared/UnitTraits/Gate.cs`): nobody saw them
  in the review lists, and they touch every game. Every change to a WL file gets its marker and its row (rule above),
  and a changelog line -- also in a "lag fix" drop.

- **A building's command card holds about 11 buttons** -- an altar also shows revive / hero buttons: the 0.63 temple
  trained 9 kinds and some (the Seer) were simply hidden. Spread production over buildings.
- **Lightning between units**: give the heights from `BlzGetUnitZ` (+ an offset), not fixed numbers -- on uneven
  terrain the beam misses (0.63).
- **Rooting a hero**: `UnitRemoveAbility(u, 'Amov')` (it cannot be given back properly -- replace the unit with a
  fresh one when it must move again); a leash that puts it back still lets it slide.

- **WL quests clear a player's buildings** (0.63.2): the Illidari's "Return to Outland" removes every building outside
  the Black Temple area -- the Hourglass was gone. A fork building a player must keep: `UnitType.Register(new
  UnitType(id) { NeverDelete = true })` (WL then hands it to Neutral Hostile instead) plus a watch that gives it back.

- **Nothing per faction on a fixed timer** (0.63.1): a faction can be registered late (a slow pick, a swap, a split).
  The Hourglass and the arming of the HQ triggers ran once at 62 s -- the Illidari, picked later, had neither. Hook
  per-faction setup on `FactionManager.FactionRegistered` / `PlayerData.FactionChange`, or handle "after the moment".
- **Non-human slots carry the lobby's faction name** (0.63.1): shown when their units are hovered -- a swap renames
  them (`SwapFaction.NameSlot`).

- `dotnet build src\WarcraftLegacies.CLI` does not compile the map code -- a missing `using` shows up only at
  publish. Run `using_check.py`; the maintainer builds `src\WarcraftLegacies.Source` first.
- WL records every finished research in the faction (FactionManager) and re-applies it on a faction change. A
  research level cannot be lowered while its limit is above 0: hide it (limit 0) FIRST, then reset the level. A
  research without an object limit throws "level (1) cannot be higher than the object limit" -- every research a
  faction's buildings offer needs one (the import tool adds them).
- Run effects one frame later (`TimelineSystem.Later`), not inside the event that fired them (a death, a research,
  a quest completion): WL is still updating the faction there.
- Stock UNIT spells made into hero spells keep their tech requirement (Banshee / Berserker training): the learned
  skill stays invisible. Set `areq` to "" (`forsaken_heroes.py`).
- Imports with more than one dot in the name do not show in game (WL #4190): the import tool renames them. Model
  files are Git LFS pointers in the sandbox: textures can only be found after `git lfs pull` (re-run the import tool).
- In WL's JSON, cooldown, duration, area, range and similar are "unreal" values (`Type 2`); levels, mana, positions
  are plain integers; text is `Type 3`. A value of the wrong type stops the publish step ("requires an element of
  type 'Number'"). Run `tools/shattered-legacies/content/check_json.py` after every map data change.
- Object ids of the fork: `?Z` + a lowercase letter (`nZh0`, `RZd1`, `uZf0`); one case only in the last character --
  Windows file names ignore case.
- A slot that should be played by the bot must be a COMPUTER player (lobby, `Info.json`): many bot features (quest
  auto-complete, production checks) are computer-only; a taken-over empty slot is only half a bot.
- WL hides every Neutral Passive unit in `Regions.HideUnitBottomLeft` at setup -- anything Neutral Passive the fork
  places must be created a moment later (it was learned with the old south-west squares).
- Capitals are never destroyed (the attacker takes them over): quest objectives use `ObjectiveControlCapital`.
- Alliances start from the lobby forces (`Info.json`); WL's teams only ADD alliances, never remove them. A player
  who changes sides needs an explicit unally (`SplitFaction.UnallyOutsideTeam`). WL puts every non-lobby slot into the
  "Scourge, Legion" force.
- A faction that arrives mid-game registers its quests then: WL code that schedules fixed turns failed for past
  turns -- always register arriving factions through `SwapFaction.RegisterArriving` (deadline shift + turn clamp).
- Successors keep the player's colour (`Faction.SetPlayerColor`, set before the swap); WL deadlines of arriving
  factions count from the arrival (`ObjectiveExpire.ExpirationOffset`).

## Getting the code (sandbox)

```
GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 --filter=blob:none --sparse --branch botified-dev \
    https://github.com/Unununiumwc3/Shattered-Legacies.git wl && cd wl
git sparse-checkout set src/WarcraftLegacies.Source/Ai src/WarcraftLegacies.Source/ShatteredLegacies tools/shattered-legacies \
    src/MacroTools src/WarcraftLegacies.Source/Setup src/WarcraftLegacies.Shared \
    mapdata/WarcraftLegacies/Units mapdata/WarcraftLegacies/UnitData mapdata/WarcraftLegacies/AbilityData \
    src/WarcraftLegacies.CLI src/Warcraft.Cartographer
```
- `WarcraftLegacies.Shared` is needed by `gen_ai_data.py`; `git sparse-checkout add src/WarcraftLegacies.Source/GameLogic`
  for the other marked files, `src/WarcraftLegacies.Source/Factions` to read WL's faction and quest classes (the
  templates for timeline content), `mapdata/WarcraftLegacies24p` for the 24p map's object data.
- Re-running the content index needs the whole `src/WarcraftLegacies.Source` (code references), `src/War3Api.Object`
  (stock data), `mapdata/WarcraftLegacies` and `mapdata/WarcraftLegacies24p` (object data, `Units/`, `Imports/` --
  LFS pointers are enough). Reading it needs only `ShatteredLegacies/Content/`.
- `git mv` into a folder outside the sparse set fails -- add the folder first.
- Cone mode also brings the files directly in the parent folders: `mapdata/WarcraftLegacies/PathingMap.json` and
  `src/WarcraftLegacies.Source/Regions.g.cs` -- what `tools/shattered-legacies/ai/map_query.py` needs.
- The repo is huge (map data, LFS models); never clone it fully. Upstream WL for comparison:
  `https://github.com/AzerothWarsLR/WarcraftLegacies` (`main` / `dev` = 5.x; tag `4.8.2` = this fork's base).

## Code rules

The hard rules in `../Ai/AI_AGENTS_CONTEXT.md` ("Hard rules") apply to ALL code of this repository, fork code
included -- above all the CSharp.lua limits (small classes; `internal static` without `readonly` for shared state),
the checks (`compile_check.sh` compiles the C# in the sandbox since 0.72; plus `check_refs.py`, `using_check.py`
and `scope_check.py` on every changed `.cs` file -- `dotnet build src/WarcraftLegacies.CLI` does NOT compile
WarcraftLegacies.Source, only the publish step does, so the maintainer builds `src\WarcraftLegacies.Source` first), file encodings (WL's C# / JSON files start with a UTF-8 BOM, files in `Ai/` and `ShatteredLegacies/`
don't -- keep whatever the file had) and desync safety. In addition, for fork code:

1. **Reuse WL's mechanics before writing new ones** -- `Timelines/TIMELINES.md` "Reused WL mechanics" lists them.
   New content for a faction follows the template there (folder, classes, data, docs).
2. **Extend WL by events, not edits** (`FactionManager.FactionRegistered`, `Faction` events). A WL file is changed only
   where no event exists, in one marked line where possible.
3. **New map objects: `?Za?` ids** (`Z` second, a lowercase letter third -- `README.md`, ID rule). Copies from the 24p map get a new id when they are truly
   new (same id in both maps is often a DIFFERENT object).
4. Fork code reaches the bot only through `AiApi`; a feature that needs bot data gets an `AiApi` method in the same drop
   (and a line in `../Ai/CHANGELOG.md`, since it is a bot change).
5. **Repeating work: `AiApi.Every(name, seconds, run)`**, not `CreateTimer` + `TimerStart(..., true, ...)` (0.91.0).
   It runs in the bot's scheduler (0.25-s slots), isolated by `AiDiag.Safe`, named in the heartbeat's task lines and the
   dump's LOAD table -- a freeze in fork content then has a name. Keep the returned `AiRepeat` and call `Stop()` to end
   it. One-shot timers stay plain WC3 timers; a period below 0.25 s keeps its own timer with a comment (Exodar).

## How we work

- Session start: the maintainer pastes the repo / branch and a task; clone sparsely (above), read this file and the
  matching TODO. He compiles in a Windows VM (Winboat) and runs git on Ubuntu; no GitHub Actions.
- "Discuss only" = do not code. When coding: leave out what is unclear, put it in the TODO, and say so.
- At most one question per reply; propose defaults instead of asking many.
- Two TODO files: `../Ai/TODO.md` = bot work only (what would go into the upstream PR); `TODO.md` here = everything
  fork-only (timelines, new factions, map content, the fork's win rule, faction balance, the maintainer's ideas). Put
  new items in the right one. TODO files hold open work only.
- Two CHANGELOG files with ONE version number: `../Ai/CHANGELOG.md` for bot changes, `CHANGELOG.md` here for fork
  changes. A drop that changes both gets an entry in both.
- Version on every code drop: `AiSetup.Build` (`../Ai/AiSetup.cs`) AND `MapSettings.Version` in
  `src/WarcraftLegacies.CLI/appsettings.json` (`v<build>`; also in the published file name). Docs-only drop: CHANGELOG
  only. Release = commit + push + tag `v<build>` (commands in `README.md`, "Releasing").
- Push only named tags (`git push origin v<build>`), never `--tags` (old tags drag Git LFS into history the clone
  never downloaded).
- Deliver one patch per version (`git diff --binary -M` against the pushed branch, or against the previous patch of
  the same delivery), verified with `git apply --check` on a clean worktree of the base (since 0.8x: the patch only, no zip). The maintainer downloads them to `~/Downloads/` and runs the commands given in the reply
  (apply, commit, tag); he cannot run `.ps1` scripts in Windows, only paste PowerShell commands.
- Content for new factions: recycle, then adjust -- the maintainer does not create assets. Reuse objects of the main
  map, the 24p map (`mapdata/WarcraftLegacies24p/`) and stock WC3 (referenced only, its data is in
  `src/War3Api.Object/Generated/`). The content index `Content/` is the search index for this -- use it instead of
  re-scanning the map data; re-run `tools/shattered-legacies/content/content_index.py` after map data changes.
- Generated files (`*.g.cs`, `Content/`, `FACTION_UNITS.md`, `ROUTES.md`, the drawio): change the generator, re-run
  it, never edit the output. Generated images (`tools/shattered-legacies/ai/out/`) are never committed.
