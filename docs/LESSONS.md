# Hard-learned facts

What went wrong before and must not happen again. Each entry: the fact or rule, then why (the version that taught
it). New entries when something cost a playtest or a broken build -- the rule first. The story of a fix belongs in
`CHANGELOG.md`, its rule here.

## Rules at a glance

Read these before every code drop; the sections below give the reason for each.

Engine and map data
1. A freeze under Proton is usually WC3's main thread dead of a native stack overflow: do not close the game, run
   `freeze_stackdump.py` first ("Engine freezes").
2. Ability data: every field on every level; hero skills on hero-ability bases; `check_json.py` after every change
   (it runs `check_ability_levels.py`). A periodic spell never has a 0-s interval. Instant (`Ncl2=0`) Channel buttons
   need pure no-target `Ncl6` orders (never `"acidbomb"`/`"ambush"`). Items sharing `OldId: "sreg"` must set distinct
   `icdg` cooldown groups, and non-perishable (`iper=0`) items require explicit script charge consumption (0.89.4).
3. A new hero: learn every skill to its second level by hand (`-testkit`, `-autopilot off`) before long games.
4. Never remove units, destroy triggers or timers, swap skins or switch pathing inside a synchronous engine event --
   defer it; pause a timer before `DestroyTimer`. Never call `BlzSetUnitSkin` on `nmrk`/structure buildings (0.89.4).
5. Waygate exits stand outside the other gate's teleport zone; switch a waygate off before removing it.
6. Check coordinates offline before using them (`map_query.py`); doodads block pathing but are not in the pathing data.

C# to Lua (CSharp.lua)
7. Small classes: at most ~200 Lua locals and ~55 initialized static fields per class; shared state `internal static`
   without `readonly`; `partial` does not help -- split.
8. No compound assignment to an array element with a ternary / comparison on the right; compute into a local first.
9. Callbacks get a distinctive delegate signature (`Func<unit>` next to `Action<unit>` broke map init); a shorter
   `Func<A, B>` is a prefix of `Action<A, B, C>` too -- run `delegate_source_check.py` (0.85.0).
10. A local named like a type (`timer timer`) hides the type in its whole block -- never add code to such a method.
11. No `string.Replace` with text that may contain `%`.
12. `dotnet build` of the CLI proves nothing: `compile_check.sh`, `check_refs.py`, `using_check.py`, `scope_check.py`.
13. Keep file encodings (WL's files have a UTF-8 BOM).

Game logic
14. No synced decision on wall-clock time, local files or localized text (desync).
15. Every repeating timer runs through the scheduler (`AiApi.Every`); nothing per faction on a fixed timer --
    factions register late.
16. Every change to a WL file gets its marker (`[SL]`, `[BOT]`) and its list entry in the same drop.

Bot movement
17. Measure what the units do (unit trail), not only what the bot decides.
18. Never re-order busy units on a timer; commit to routes and targets; WC3 has no group movement.
19. Read `src/WarcraftLegacies.Source/Ai/README.md` "Already tried" before proposing a movement change.

Process
20. One change per build while hunting a bug; the version is raised only when the maintainer asks (AGENTS.md).
21. After a change to code that runs in the first minute: one multiplayer game with two clients.

Review (0.85.0)
22. Never re-run one content generator alone: later passes edit its objects. Re-run it and every later pass, or make
    the change in the newest pass (0.85.0: `minor_factions.py` reset 16 Defias / Centaur / furbolg objects).
23. Compare factions by their type or name constant, never by a literal name (0.85.0: "Scarlet" and "Twilight's
    Hammer" never matched -- the Scarlet temptation could not open).

Terrain (0.85.1)
24. Moving a block of terrain: re-path only the strip it leaves. Recomputing the pasted tiles from their corners drops
    the doodads' baked pathing (the first run took Zandalar's mountains away).
25. Water depth per cell = WaterHeight - Height (bilinear): deep from about 1.12, shallow from about 0.7. Some seas use
    WaterHeight -1 (Nazjatar's shallows); `terrain_081.cell_value` assumes 1.
26. After moving or sculpting sea, test who walks where (`layout_0851.py` prints it): one shallow edge joins a
    sea-walk area to a continent (the first run joined Zin-Azshari to the Azshara coast).
27. Closing an area with a rim: check the walls the area already has (often doodads with baked pathing, not cliffs --
    Un'Goro's south wall is a tree line) and the preplaced units on the rim's line before choosing its shape. A pass
    walkable along one line can still be shut by the wall beside it: scan the whole pass footprint (round 2's first
    try sat Un'Goro's south pass in the tree wall; the first ellipse would have walled Spinebark Grove's CP and
    Ahn'Qiraj's C'Thun buildings into the crater).
28. Reuse the map's own assets before making new ones, and copy the look of the area next door (0.85.2): a new rim,
    cave or shallow channel that the map already has in its own style reads as foreign in game. Seas differ in their
    water level (the Maelstrom's ring uses -1 with its ground near -2; most coasts use 1): new shallows take the level
    and the ground mix of the water they join, or they show as a raised sand ridge.
29. A one-shot script's "done" marker must not be the same file as one of its outputs (0.85.3): layout_0852.py wrote
    its new doodads into `Doodads/Terrain_Layout_0852.json` and then saved an empty list over that same file as the
    marker -- the pathing bakes stayed, the 244 trees, rocks and tomb pieces were gone. Write the marker only if the
    file does not exist yet, and check a script's output files (count of objects) before shipping.
30. Python's `json.dumps` does not write the map's JSON style (War3Net escapes `'`, `<`, `>`, `&`, `+` as `\uXXXX` and
    writes floats like `4.7683716E-07`): rewrite only the files whose content changes, with the map's escapes
    (`content/fixes_0853.py`: `dumps`), or every touched file shows a noisy diff.
31. Object data fields can be stored per level -- a research's name (`gnam`) has `"Level": 1`. Setting a field means
    changing the entry it already has, at every level; an extra entry without a level is ignored by the game while
    the JSON checks pass (0.85.4: "The Empire Reborn" kept "City of Gold"). Read the file back after a data fix.
32. `BlzPauseUnitEx` (`SetPausedEx`) is a **reference-counted** pause (hit twice: Mannoroth in 0.83.1, double
    `PrepareUnitsForRescue` in 0.85.6): calling `SetPausedEx(true)` twice (e.g. a fallback's `Prepare()` plus a WL
    quest's `PrepareUnitsForRescue()`) leaves units permanently paused after a single `Rescue()` unpause, and calling
    `SetPausedEx(false)` on a unit paused by `CinematicMode` (first 59 s) prematurely unpauses it. Guard every
    rescue-pause with an idempotent `HashSet<unit>` (`Add`/`Contains`/`Remove` only -- never iterate) and never call
    unpaired `SetPausedEx(false)`.
33. **Patch 3.0 equipment (`HeroBag`, 0.89.0)**: never attach `AIni`/`AEqu`/`ASde` directly to a hero (items can leak
    bonuses from the bag); grant the undroppable backpack item `ebua` instead. Never set `iusa=1` ("Actively Used") on
    an equipment item in `ItemData.patch3` (its ability can stick permanently on the hero; enforced by `check_json.py`).
34. **Releasing a leased player slot (`SlotPool.Release`, 0.89.0)**: never call `Faction.Defeat()` (it removes the
    player). `PlayerData.SetTeam(null)` originally returned without clearing `Team` (fixed `[SL]`), and
    `FactionManager` keeps faction/team names forever until `FactionManager.Unregister` is called. Always verify all
    five post-conditions (0 units, 0 CPs, null faction, null team, bot stopped) before marking a slot free.
35. **CSharp.lua delegate prefixes include `Func<bool>` and `Func<int>` (0.89.0)**: any `Action<int, ...>` or
    `Action<bool, ...>` collides with WCSharp's `System.Delegate(System.Int32)` or `System.Delegate(System.Boolean)`.
    Lead multi-arg callbacks with a non-colliding type (e.g. `float` or a domain class) and always verify
    `delegate_check.py artifacts/war3map.lua` after building.
36. **Boss armor (Divine) ownership (0.89.0)**: `war3mapMisc.txt` column 7 is Boss armor now; run
    `tools/shattered-legacies/content/check_boss_armor.py` after any unit-data edit so non-bosses never inherit Divine
    from a stock base (like `Ecen`).
37. **CSharp.lua: never declare an `out var x` behind `||`, `&&` or `? :` when `x` is used after the statement (0.89.2)**:
    `if (a == null || !F(out var x)) { return; } Use(x);` is right in C#; in Lua `x` is local to the branch and nil at `Use`.
    Call F in a statement of its own. `lua_build_check.sh` finds it (`ai/lua_globals.py` also reads a built `war3map.lua`).
38. **Patch 3.0.1 Talent Tree (`ATal`) abilities read tier lists from field `aabi`, never `"Tal1"` (0.89.4)**:
    `aabi` (`Type = 3`, `Level = 1..6`, `Pointer = 0`) is Blizzard's real `ATal` Talent Tier Abilities field; `"Tal1"` is
    silently ignored, leaving the unit on Anya's stock campaign tree. Keep stock `ebua` backpack untouched (do not clone/rename
    it), and nil-guard `BlzResetUnitTalents` in Lua (`if BlzResetUnitTalents then ... end`) for Patch 3.0.0 safety. Enforced
    by `check_json.py`.
39. **Tooltips: never put `<` followed by a digit (e.g. `(<600)`) in WC3 object tooltips (0.89.4)**:
    WC3 parses `<...` as an unclosed `<obj,field>` dynamic tooltip tag and truncates everything after it. Write `(under 600)`
    instead; enforced by `check_json.py`.
40. **Custom UI: reuse `SpecialMenuManager` + `ArtifactMenuBackdrop` / `ArtifactItemBox` under `UpperButtonBar` instead of
    floating `BoxedText` overlays (0.89.4)**: `BoxedText` (`UseActiveContext`, `ToolTipBorder`, missing
    `BackdropBackgroundSize`/default size) collapsed into a tiny gold corner square overlapping `"Game starts in:"`. Use the
    proven `ArtifactBook`/`PowerBook` templates instead.
41. **Patch 3.0 `BlzUnitItemInEquipmentSlot` / `BlzUnitUnequipItemFromSlot` require `ConvertLoadoutSlot(int)` (0.89.4)**:
    Passing a raw integer slot index throws `bad argument #2 ... (loadoutslot expected)` at runtime in Lua (`none-20261230-222551`).
    Always wrap slot indices with `ConvertLoadoutSlot({1})` in CSharp.lua templates.

## Engine freezes

The freeze hunt of the development builds 0.89.3 - 0.91.4 (released as 0.80.0) took about ten builds and many
playtests. Details: `tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md`; how to react to a freeze: `docs/TESTING.md`.

- **Under Proton a "freeze" is usually a dead main thread**, not a loop or a deadlock: a native stack overflow or crash
  kills only WC3's main thread (`virtual_setup_exception` -> `abort_thread`); the picture stops, the process lives on,
  ~120 other threads sleep, the main thread shows `Z` in `ps -L`. Check this first (`FREEZE_DIAGNOSTICS.md`, "Proton:
  is the game thread alive?"); low CPU does not mean deadlock.
- **Read the dead stack before closing the game**: it stays in memory while the frozen game is open.
  `sudo python3 tools/shattered-legacies/ai/freeze_stackdump.py` names the repeating engine functions, the objects
  (RTTI classes, object ids) and strings. One run found what ten builds of guessing (timers, gates, recall, caches,
  portal scans) did not.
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

## WC3 engine limits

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

## C# to Lua (CSharp.lua) and the build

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
    `Ai/WORKAROUNDS.md` in the same drop (fork changes: `[SL]` and `docs/WARCRAFT_LEGACIES_UPSTREAM.md`).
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

## Content and map data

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

- **Re-running an old generator reverts the later passes** (0.84.0 code, found in the 0.85.0 review): to drop the
  Harpy faction, `minor_factions.py` was changed and run again. It rewrote every minor-faction object from its 0.7x
  base -- Nafien's custom skills (`content_0813.py`), the Defias' pillage replacement (`content_0814.py`), the Centaur
  khans and the furbolg buildings -- so the furbolg upgrades had no building left and two heroes had colliding
  buttons. `check_hero_buttons.py` showed it only because the new collisions differed from the old ones. Rule: never
  re-run one generator alone; diff `mapdata/` against the base and explain every changed object before a drop.
- **Faction names in code** (0.85.0): the temptations compared `fac.Name == "Scarlet"` (the faction is "Scarlet
  Crusade"), the alignment list `"Twilight's Hammer"` (the faction is "Twillight") -- neither ever matched, and no check
  catches it. Compare with `is ScarletCrusadeFaction` or the faction's name constant.

## Map data files (offline, no game needed)

- `mapdata/WarcraftLegacies/PathingMap.json`: 32-unit cells, rows bottom-up from (-28672, -32256), flag 0x02 not
  walkable / 0x04 not flyable / 0x08 not buildable / 0x40 NOT water. Destructables (trees, WL's `LTrc` rocks) and
  units are NOT in it -- `gen_routes.py` adds trees (64 x 64) and rock doodads; `LTrc` marks removable edges (+-192:
  +-96 left a gap at the Thandol bridge railing). `tools/shattered-legacies/ai/map_query.py` wraps it (walk / area / near / find / around / rect).
- **0.83.2: every unwalkable cell is unflyable** (`tools/shattered-legacies/terrain/unflyable.py`, flyers follow the
  ground). **Only the bits WC3 knows** go into PathingMap.json (0x02 / 0x04 / 0x08 / 0x20 / 0x40 / 0x80): 0.83.2 used
  the unused bit 0x10 as a marker and War3Net's json-to-w3x refused the map ("Value '0b01011110' is not defined for
  enum of type PathingType"); `compile_check.sh` does not build the w3x, so `unflyable.py --check` also counts unknown
  bits. A cliff cell (0xca) is 0xce now, the void's value: tools tell the void by the terrain (a tile with a boundary
  corner). On disk: 74 -> 78, 10 -> 14, 202 -> 206. `terrain_081.save()` re-applies the rule to every PathingMap.json
  a tool writes. A FLYING unit created on unflyable ground is moved off it (decor, dummies: put it back with
  `SetUnitX/Y`; `SetUnitPosition` / WCSharp `SetPosition` respect the air pathing).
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

## Warcraft Legacies facts that bit us

Engine / API
- **A freeze leaves only what was written before it.** The heartbeat (every 2 s, in `CustomMapData\ShatteredLegacies`) and the checkpoints are
  the whole record; event-trigger callbacks (`TriggerAddAction`) are not in the task ring unless they go through
  `AiApi.Safe`. A ring that ends with matched begin / end pairs says: not inside a periodic task that ran before the
  last heartbeat -- nothing more.
- `ControlPointManager.Instance.GetFromUnitType()` **throws** for non-CP ids -> always `SimpleBot.SafeCp()`.
- Player slots 24+ (neutrals) also report `PLAYER_SLOT_STATE_PLAYING`; only 0-23 are real players.
- **`SetPlayerTechResearched` skips the requirements and fires no "research finished" event.** A free research must
  check its requirements first (`AiTech.RequirementsMet`, `gen_upgrade_reqs.py`), and a research a quest asks for
  (`ObjectiveResearch`) is never granted to that quest's faction: the quest never sees it, and the research cannot be
  started again -- the quest can never finish. The bots got Felsteel Refining without the Great Forge, and the
  Scourge's free Flight blocked "Sapphiron" (found in 0.80.4).
- **A turning point's HQ list must hold a building the faction holds from the start.** `ObjectiveHqLost` fires only
  after an HQ was held once: the Twilight's Hammer, whose only HQ was Grim Batol, never fell back when it lost its
  start without ever taking Grim Batol (0.80.5). The same for a faction that changes mid-game: a successor (the Scarlet
  Crusade) needs its own turning point -- Lordaeron's does not follow it.
- **An item uses only one active ability**: a second one (Guardian's Abjuration beside the Book of Medivh's spell
  book) is never castable. More spells on one item go into its spell book (`Aspb`: spell list, minimum / maximum
  spells = their count; the spells as unit abilities, `aite` 0).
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

## Bot movement (phase 1, 0.39 - 0.51)

What cost the most games to find out. Details and numbers: `src/WarcraftLegacies.Source/Ai/README.md` "Already tried", the changelogs,
`Ai/MEASUREMENTS.md`.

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
- **Build sites: search the grid, do not sample (0.88.3)**: WC3 snaps buildings to a 64-unit grid (odd tile counts, 6x6 /
  10x10 cells: 32 mod 64; even ones: 0 mod 64). A sampled point that passes can snap onto a blocked tile, and a tight
  home has a handful of valid tiles that samples miss. "Not found yet" is not "full": 0.85.7 and 0.88.2 tuned the
  fallback distance while the home search itself could never succeed. Replay the search on `PathingMap.json` first.
- **"Buildable" depends on the building (0.88.3)**: this map sets `upap` = `unwalkable` on nearly all buildings, so they
  may stand on ground the pathing map calls unbuildable (0x08). `map_query.py buildable` is the stock rule, not ours; read
  the object's `upap` first. War3Api's generated names of `upap` / `upar` are swapped.
- **Offline replay beats guessing**: the Dark Portal bug (0.48.5) was found by replaying the planner's two Dijkstra
  searches in Python on `AiRoutes.g.cs` + the dump's NODES / portal list (owner names with spaces broke the first regex
  -- parse `own=(.*?) unc=`).
- **A creep that must walk somewhere needs `RemoveGuardPosition` (0.89.1)**: a Neutral Hostile unit remembers where it was
  made; after some distance it turns round and goes home, and it sleeps at night. Raiders, wagons and marching bosses of
  0.89.0 never arrived. Use `AdventurerUtil.SpawnRoamer`.
- **`UnitDamageTarget` inside a damage event raises the same event again (0.89.1)**: extra damage needs a flag around the
  call, or it calls itself until the game stops.
- **A menu that shows "the first N that are possible" hides all others for good (0.89.0)**: collect everything that is
  possible, then choose; and let a test ask for every entry of the table once.
