# Azeroth Coop: Shattered Legacies -- start here (AI agents and developers)

This file explains the repository, says which document answers which question, and holds the working rules. It is
the only context file: read it first, then the file the task needs (table below). "AI" in file and class names means
the **bots**; this file is about **AI assistants** working on the code. People who want to play or build the map:
`README.md`.

## The project

**Azeroth Coop: Shattered Legacies** is an unofficial fork of **Warcraft Legacies 4.8.2**
(`https://github.com/AzerothWarsLR/WarcraftLegacies`, tag `4.8.2`), a Warcraft III Reforged map written in C# with
WCSharp and transpiled to Lua by **CSharp.lua**. It stays on 4.8.2 because 5.x removed the Old Gods; changes from WL
5.x come in by cherry-pick only (`docs/WARCRAFT_LEGACIES_UPSTREAM.md`). Repo:
`https://github.com/Unununiumwc3/Shattered-Legacies`, branch `botified-dev`, tags `v0.MINOR.PATCH`.

Never present it as "Warcraft Legacies" or "WL" in anything players see (lobby, loading screen, chat): the original
maintainer asked for that, and players mistook the fork for an official release. Attribution and the fork notice
("based on Warcraft Legacies", "not the official version") stay -- he asked for those too.

Two systems live in it:
- **The bot** (`src/WarcraftLegacies.Source/Ai/`): computer players that move, fight, build and quest on a generated
  route graph. Goal: a pull request to the original Warcraft Legacies (`Ai/*.cs` + its `[BOT]` hooks), so it contains
  **no fork content**, never uses fork code, and keeps its own docs in its folder (`Ai/README.md`,
  `Ai/WORKAROUNDS.md`).
- **The map's own features** (`src/WarcraftLegacies.Source/ShatteredLegacies/`): fallbacks and other turning points,
  new factions, void dungeons, events, rules (`docs/FEATURES.md`). They may use the bot, but only through
  `Ai/AiApi.cs`.

`tools/shattered-legacies/ai/check_refs.py` enforces both directions (LAYER, API). Markers in WL files: `// [BOT]` =
a hook the bot needs (list: `Ai/WORKAROUNDS.md`), `// [SL]` = a fork change, `// [WORKAROUND]` = temporary (list of
both: `docs/WARCRAFT_LEGACIES_UPSTREAM.md`). Every change to a WL file gets a marker and a row in its list in the same
drop; map data (JSON) cannot hold comments -- it is only listed. Find them with
`grep -rn "\[BOT\]\|\[SL\]\|\[WORKAROUND\]" src`.

## Which file for what

| Question | File |
|---|---|
| What is open, what must be checked next? | `docs/TODO.md` |
| What changed in which version? | `CHANGELOG.md` (from 0.80.0; older: `docs/history/`) |
| What must I not do -- what went wrong before? | `docs/LESSONS.md` (read the "Rules at a glance" before every code drop) |
| How do I test a build, which chat commands exist, what do I send after a game? | `docs/TESTING.md` |
| How do the map's features work (fallbacks, factions, void dungeons), where is their code? | `docs/FEATURES.md` |
| How does the bot work, which class does what, what was already tried? | `src/WarcraftLegacies.Source/Ai/README.md` |
| What does the bot need outside `Ai/`? | `src/WarcraftLegacies.Source/Ai/WORKAROUNDS.md` |
| Designs and ideas, decided or not (timelines, bot concepts, construction) | `docs/DESIGN.md` |
| Every 24p unit with a verdict: same, similar or new (never compare ids alone) | `docs/CONTENT_24P.md` |
| What we changed in Warcraft Legacies' files, what we ported from WL 5.x | `docs/WARCRAFT_LEGACIES_UPSTREAM.md` |
| A game froze | `docs/TESTING.md` "If the game freezes", then `tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md` |
| Chinese clients | `docs/LOCALIZATION.md` |
| Copying content from the 24p map | `tools/shattered-legacies/content/README.md` FIRST |
| Which 24p factions, units, mechanics & spells are worth reusing, and which we already have | `docs/24P_CONCEPTS.md` (assets: `ShatteredLegacies/Content/24P_ASSETS.md`) |
| Importing a model or icon, also from Reforged | `docs/MODEL_IMPORT.md` (credits: `docs/ASSETS.md`) |
| Old plans, playtest lists, state notes | `docs/history/` (not current -- read only when the history matters) |

**Generated files -- never edit them, read them only when the task needs their data** (change the generator and
re-run it): `*.g.cs`, `Ai/ROUTES.md` (`gen_routes.py`), `Ai/MEASUREMENTS.md` (appended by `dump_summary.py`),
`ShatteredLegacies/Content/` (`content_index.py`, `import_24p.py`), `ShatteredLegacies/Timelines/FACTION_UNITS.md`.
They are large; an agent that reads them by default wastes its context.

## Folder map

```
src/WarcraftLegacies.Source/        the map's code (C# -> Lua)
  Ai/                               the bot (README, WORKAROUNDS, ROUTES, MEASUREMENTS + code)
  ShatteredLegacies/                the fork's features: Timelines/ (turning points, factions), Adventurer/ (Brann
                                    Bronzebeard & Explorers' League), Dungeons/, Rules/, Bot/ (fork bot data via AiApi),
                                    Testing/ (-testkit), Content/ (index)
  everything else                   Warcraft Legacies 4.8.2 (+ marked changes)
src/WarcraftLegacies.Shared/        object ids and limits (WL; the fork's in ShatteredLegacies/)
src/MacroTools/                     WL's engine library
src/WarcraftLegacies.CLI/           builds the map (appsettings.json holds the version)
src/Warcraft.Cartographer/          map building; Lua/ReentryGuard.lua is injected into war3map.lua
src/War3Api.Object/                 stock WC3 object data (read by the tools)
test/                               WL's xUnit tests: MacroTools.Tests, WarcraftLegacies.Map.Tests (map data rules),
                                    WarcraftLegacies.Source.Tests (`dotnet test`; needs NuGet, works on Mac and in sbx)
mapdata/WarcraftLegacies/           the map's data (JSON; models through Git LFS)
mapdata/WarcraftLegacies24p/        the old 24-player map: a content source, not built
tools/shattered-legacies/           checks and generators: ai/ (bot), content/ (objects, JSON checks), terrain/,
                                    timelines/ (Hourglass), localization/, upstream/ (WL audit)
docs/                               project docs (this table); docs/history/ = archive
```

## Code rules

The full list with the reasons is `docs/LESSONS.md`; these are the ones every drop must follow.

1. **CSharp.lua limits**: small classes; shared state `internal static` without `readonly`; no compound assignment
   to an array element with a ternary on the right; delegate types with a distinctive signature.
   `check_refs.py` checks them.
2. **Reuse before you write**: WL's mechanics and the fork's building blocks (`docs/FEATURES.md`, "Building blocks",
   "Timelines" 2). New content for a faction follows the template in `docs/FEATURES.md`, "Timelines" 3.
3. **Extend WL by events, not edits** (`FactionManager.FactionRegistered`, `Faction` events). A WL file is changed
   only where no event exists, in one marked line where possible.
4. **New map objects: `?Za?` ids** (`Z` second, a lowercase letter or a digit third). Copies from the 24p map get a new id when
   they are truly new (the same id in both maps is often a DIFFERENT object).
   A new id must also differ from every existing one by more than upper/lower case (`hZa0` / `HZa0`): the id is the
   file name, and Windows and macOS keep only one of two such files (`check_case_collisions.py`).
5. **Fork code reaches the bot only through `AiApi`**; a feature that needs bot data gets an `AiApi` method in the
   same drop (a bot change: its own line in the changelog's Bot part).
6. **Repeating work: `AiApi.Every(name, seconds, run)`**, not `CreateTimer` + `TimerStart(..., true, ...)`: it runs in
   the bot's scheduler, isolated by `AiDiag.Safe`, named in the heartbeat and the dump -- a freeze then has a name.
   Keep the returned `AiRepeat` and call `Stop()` to end it. One-shot timers stay plain WC3 timers; a period below
   0.25 s keeps its own timer with a comment (Exodar).
7. **Nothing synced may depend on wall-clock time, local files or per-client text** (desync).
8. **Keep file encodings**: WL's C# / JSON files start with a UTF-8 BOM, files in `Ai/`, `ShatteredLegacies/` and
   `docs/` don't -- keep whatever the file had.
9. **Ability data: every field on every level**, hero skills on hero bases; a new hero's skills are learned to level 2
   by hand before he goes into long games (`docs/LESSONS.md`, "Engine freezes").

## Checks before every commit / patch

- C#: `tools/shattered-legacies/compile_check.sh` (a real compile without NuGet, needs dotnet 10),
  `tools/shattered-legacies/ai/check_refs.py`, `using_check.py`, `scope_check.py` on every changed `.cs` file --
  `dotnet build src/WarcraftLegacies.CLI` does NOT compile WarcraftLegacies.Source; only the publish step does (the
  maintainer builds `src/WarcraftLegacies.Source` first).
- Bot data: `check_build_data.py`, `gen_spells.py --check`, `gen_upgrade_reqs.py --check`.
- Map data changes: `tools/shattered-legacies/content/check_json.py` (types, unknown ids, `check_ability_levels.py`),
  `check_boss_armor.py` (only bosses keep Divine), `check_model_paths.py`, `check_dummy_orders.py`, `check_24p_concepts.py` (the marks in `docs/24P_CONCEPTS.md`), `check_semicolons.py` (fork-only default, gating since 0.87.1), `check_case_collisions.py`,
  `void_dungeons.py --check`, `dungeon_content.py --check`, `food_rules.py --check` (heroes cost no food, CP
  tooltips; re-run `food_rules.py` after any generator that writes heroes or CPs).
- Lua: `reentry_guard_check.lua`, `startup_check.lua` (`tools/shattered-legacies/ai/`); after a build,
  `lua_check.py artifacts/war3map.lua` and `delegate_check.py`. Without a build (0.89.2):
  `tools/shattered-legacies/lua_build_check.sh` converts the map to Lua and finds lost variables; run `delegate_check.py` on its
  `out.lua`.
- Python tools: `freeze_stackdump_check.py` after changes to `freeze_stackdump.py`.
- WL's own tests (`test/`, xUnit) run with `dotnet test` (needs NuGet -- works on Mac and in the sbx sandbox, not in
  chat sandboxes without NuGet); `WarcraftLegacies.Map.Tests` needs `dotnet build src/WarcraftLegacies.Source` first
  so its `MapTestFixture` finds `WCSharp`. Not part of the routine so far (several fork objects fail WL's legacy map
  rules). In game, WL's `RuntimeIntegrityChecker` reports misconfigured objects.
- Without the sbx sandbox (patch delivery): last, `git apply --check` of the patch on a clean worktree of the base.

Details of every check and tool: `docs/TESTING.md`, "Developer checks".

## Generators (never edit their output)

`gen_hourglass.py` (Hourglass; it does not delete stale files -- remove them by hand), `import_24p.py` (24p objects,
object limits, id constants, main-map equivalents; sets FORSAKEN, KEZAN, DARK_IRON ...), `kezan_objects.py`,
`forsaken_heroes.py`, `ashtongue_objects.py`, `ebon_blade.py`, `deathwing.py`, `minor_factions.py` (the conquered
fallbacks' objects), `dark_iron.py`, `content_088.py` (run after `import_24p.py`), `void_dungeons.py` (dungeon
objects), `dungeon_content.py` (creeps and props -> `Units/Dungeon_Content.json`), `terrain/copy_area.py` (24p terrain
into the void), `gen_ai_data.py`, `gen_build_data.py`, `gen_upgrade_reqs.py`, `gen_routes.py`, `gen_lanes.py`,
`gen_spells.py` (rules in `spell_rules.txt`), `content_index.py` (`Content/`), `patch3_catalog.py` (3.0 map: `*.patch3` folders, `Patch3Catalog.g.cs`), `content_0883.py` (Demon Gates without upgrade
buttons), `adventurer.py` (Brann units, abilities, items, 3.0 equipment, `LinesCore.g.cs`), `dig_sites.py` (31 dig sites
-> `Anchors.g.cs`), `sea_routes.py` (prints the ship routes of `Routes.cs`). `terrain/exodar_move.py` was a one-shot (0.87.0).

## How we work

- Session start: read this file and the matching part of `docs/TODO.md` (assistants without the sbx sandbox clone
  sparsely first; see below). The maintainer works on a Mac (git, build, playtest); the Windows VM (Winboat) is the
  fallback; no GitHub Actions.
- "Discuss only" = do not code. When coding: leave out what is unclear, put it in `docs/TODO.md`, and say so.
- At most one question per reply; propose defaults instead of asking many.
- The maintainer edits nothing by hand: run every check before handing over work. Delivery depends on the environment:
  - **agy in the sbx sandbox**:
    - You work in an sbx sandbox on the local branch `botified-dev`. No other branches.
    - Commit your finished work locally with a clear message. Never push or tag.
    - The maintainer imports your commits as one patch, reviews it, and commits it himself. He also refreshes your
      clone, so your local commits can be replaced by his version afterwards.
  - **Assistants without this sandbox (for example Claude in a chat)**:
    - Hand over ONE `git apply` patch per delivery (`git diff --binary -M` against the pushed branch, or against the
      previous patch of the same delivery), verified with `git apply --check` on a clean worktree of the base. The
      maintainer downloads it to `~/Downloads/` and applies it with his own script (on the Windows fallback he cannot
      run `.ps1` scripts, only paste PowerShell commands).
    - Commits only when the maintainer asks; push only named tags (`git push origin v<build>`), never `--tags` (old
      tags drag Git LFS into history the clone never downloaded).
- **The version is raised only when the maintainer asks for it** (since 0.88.3; before: every drop). Until then a drop
  extends the current version's changelog entry. Where it lives: `AiSetup.Build` (`Ai/AiSetup.cs`) AND
  `MapSettings.Version` in `src/WarcraftLegacies.CLI/appsettings.json` (`v<build>`). `0.MINOR.PATCH`: feature build =
  MINOR, fix / small build = PATCH (whole numbers, 0.39.9 -> 0.39.10).
- **One `CHANGELOG.md`**: one entry per version with a **Map** and a **Bot** part (leave out a part that has nothing).
  **One `docs/TODO.md`**: open work and checks only; a finished item is deleted there (the changelog records it).
- `docs/LESSONS.md` gets an entry when something cost a playtest or a broken build: the rule first, then why.
- Bot: before proposing a movement change, read `Ai/README.md` "Already tried"; add a row there when an approach is
  dropped or replaced (same drop).
- Content for new factions: recycle, then adjust -- the maintainer does not create assets. Reuse objects of the main
  map, the 24p map and stock WC3 (`src/War3Api.Object/Generated/`); search the content index `Content/` first and
  re-run `tools/shattered-legacies/content/content_index.py` after map data changes.
- Generated images (`tools/shattered-legacies/ai/out/`) and freeze post-mortems (`freeze_postmortem_*/`, they hold
  memory of the maintainer's machine) are never committed.

## Sandbox (agy in sbx)

- A full clone already exists here and the maintainer refreshes it -- do not clone again.
- NuGet is reachable here (`dotnet build src/WarcraftLegacies.Source` and `dotnet test` work).
- Playtest logs are in `/home/agent/inbox/playtests/<game>`. Read them only when the maintainer names a folder.
  Run `dump_summary.py` on them first, then grep. Never read whole logs.
- Pictures for the maintainer (previews) go to `/home/agent/outbox` as `.png`.
- New models and textures come from `/home/agent/inbox/assets/<asset>`. Existing `.mdx` and `.blp` files are small
  Git LFS placeholders here: never change, move or delete them. Do not run `git lfs install`. Importing:
  `docs/MODEL_IMPORT.md`.
- The real files behind these placeholders are in the maintainer's repo, mounted read-only at `/run/sandbox/source`
  (same paths, e.g. `/run/sandbox/source/mapdata/WarcraftLegacies/Imports/war3mapImported`). Read them there or copy
  them to `/tmp` for previews and conversions, never into this clone. A file of about 130 bytes there is still a
  placeholder: ask the maintainer to run `git lfs pull`.

## Getting the code (without sbx sandbox)

```
GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 --filter=blob:none --sparse --branch botified-dev \
    https://github.com/Unununiumwc3/Shattered-Legacies.git wl && cd wl
git sparse-checkout set docs src/WarcraftLegacies.Source/Ai src/WarcraftLegacies.Source/ShatteredLegacies \
    tools/shattered-legacies src/MacroTools src/WarcraftLegacies.Source/Setup src/WarcraftLegacies.Shared \
    mapdata/WarcraftLegacies/Units mapdata/WarcraftLegacies/UnitData mapdata/WarcraftLegacies/AbilityData \
    src/WarcraftLegacies.CLI src/Warcraft.Cartographer
```
- `git sparse-checkout add src/WarcraftLegacies.Source/GameLogic` for the other marked files,
  `src/WarcraftLegacies.Source/Factions` to read WL's faction and quest classes, `mapdata/WarcraftLegacies24p` for
  the 24p map's object data, `src/War3Api.Object` for stock data (`check_ability_levels.py`).
- Re-running the content index needs the whole `src/WarcraftLegacies.Source`, `src/War3Api.Object`,
  `mapdata/WarcraftLegacies` and `mapdata/WarcraftLegacies24p` (LFS pointers are enough). Reading it needs only
  `ShatteredLegacies/Content/`.
- `git mv` into a folder outside the sparse set fails -- add the folder first.
- Cone mode also brings the files directly in the parent folders: `mapdata/WarcraftLegacies/PathingMap.json` and
  `src/WarcraftLegacies.Source/Regions.g.cs` -- what `tools/shattered-legacies/ai/map_query.py` needs.
- The repo is huge (map data, LFS models); never clone it fully.

## Releasing

1. Bump the version in both places, write the `CHANGELOG.md` entry.
2. Build the map (`docs/TESTING.md`, "Build"); the lobby shows "Azeroth Coop: Shattered Legacies v<version>",
   `-version` the same build. Published file: `maps/published/AzerothCoop-ShatteredLegacies-v<version>.w3x`.
3. Commit, push, tag (Mac, maintainer only; push only named tags, never `--tags`):
   ```
   git add <changed files>        # check with git status first
   git commit -m "<version>: <one line>"
   git push
   git tag -a v<version> -m "Azeroth Coop: Shattered Legacies v<version>"
   git push origin v<version>
   ```
The map name lives in `mapdata/WarcraftLegacies/Info.json`; the version is appended on publish.
