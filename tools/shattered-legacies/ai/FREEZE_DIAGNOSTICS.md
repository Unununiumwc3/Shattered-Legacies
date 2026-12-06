# Freeze diagnostics (0.80.0)

The build numbers in this file (0.89.6 - 0.91.4) are development builds, all released as 0.80.0. Short version:
on Proton check whether the main thread is dead ("Proton: is the game thread alive?"), and if it is, run
`freeze_stackdump.py` before closing the game ("The 0.91.3 game"). What the hunt taught:
`src/WarcraftLegacies.Source/Ai/AI_AGENTS_CONTEXT.md`, "Engine freezes: hard-learned facts".

Use `-autodump` in a single-human test game. Normal operation records paired
callback entry/exit/error breadcrumbs and maximum nesting depth in memory.
The heartbeat remains a periodic snapshot, not a crash stack.

`WLAI_checkpoint.txt` is separate from the heartbeat and is overwritten at each
selected checkpoint. Default `-trace boundary` writes before and after each turn
(two writes per minute). This identifies an unfinished turn without writing a
file for every callback during normal play.

For a short reproduction, select:

- `-trace turn`: checkpoint before/after each due turn callback and condition.
  Labels identify the registration site, callback instance, initial turn and
  interval. Control-point labels also identify the unit.
- `-trace all`: checkpoint every traced callback entry/exit/error and instrumented
  army/route native order or bomber-damage call. Includes the active nested stack.
  This mode adds substantial file I/O and can change observed performance.
- `-trace boundary`: return to lightweight turn-boundary persistence.
- `-trace off`: stop checkpoint writes; periodic autodumps/heartbeat continue.

Send the checkpoint, heartbeat and latest full dump after a freeze. A `begin`
without its matching `end` narrows the operation, but does not prove that operation
is defective: the engine may stall inside a native or later between checkpoints.
Only selected natives are instrumented; this is not a whole-engine profiler.
`-trace all` does not run gameplay from local-only state. Trace output is written
only on the autodump player's client; callback state and scheduling stay
synchronized. Diagnostic observer exceptions are counted and cannot abort tasks.

The dump summary accepts checkpoint files alongside dumps and heartbeat files:

```sh
python tools/shattered-legacies/ai/dump_summary.py WLAI_dump_35m00s.txt WLAI_heartbeat.txt WLAI_checkpoint.txt
```

## Reading a freeze (0.91.0)

Files: `Documents\Warcraft III\CustomMapData\ShatteredLegacies\` since 0.91.0 (before: `CustomMapData\`).

What the files can and cannot say, with the 0.90.2 game as the example (froze in single player at ~21:30):

- `WLAI_heartbeat.txt` is rewritten every 5 s (10 s before 0.91.0). Its `t=` is the last moment Lua still ran a
  timer: the freeze is between `t` and `t + 5 s` of game time. 0.90.2: `t=21m29s`.
- The `task` lines are the newest ~128 begin / end records. Every `begin` with its `end` = the freeze did not start
  inside a periodic task that had begun before the heartbeat. It can still be in a task, an event callback
  (`TriggerAddAction` outside `AiApi.Safe`), a one-shot timer, a native, or the engine itself.
- `cast` lines: the last hero / periodic-AoE casts and where. 0.90.2: P1's heroes at Stormwind Keep (a siege by P6).
- `WLAI_checkpoint.txt` is written only before selected operations (turn boundaries, recall arrival, turning points,
  watched spells at level >= 2). Older than the heartbeat = none of those ran in the last seconds.
- No `SYSTEM ERROR` line in the heartbeat = no Lua error was logged.
- Dumps: LOAD "order latency ... stuck" (units that never moved after an order) and "recall", "gates" show the trend.
- 0.91.0: heartbeat `tick-errors=` and the dump section ERRORS hold the first TICK ERROR of every task, also when the
  pinned log is full. `botbreak=1` = the game ran without bot tasks (`-botbreak`). All repeating work of the fork is a
  scheduler task since 0.91.0, so a fork task shows up in the `task` lines too; only event triggers and one-shot
  timers outside `AiApi.Safe` stay invisible.

What tells the kinds of freeze apart is outside the files: sound / music going on, one CPU core at 100 %, and whether
the game comes back after a minute (see `src/WarcraftLegacies.Source/Ai/TODO.md`, "Freeze").

Known engine freeze: a periodic spell with a 0 interval (`tools/shattered-legacies/content/check_ability_levels.py`).

## Proton: is the game thread alive? (0.91.1 / 0.91.2 games, 2026-12-05)

On Linux / Proton the first thing to look at is the state of WC3's main thread -- before killing the game:

```sh
pid=$(pgrep -i Warcraft)
grep -E '^(State|Threads)' /proc/$pid/status     # the main thread's state + how many threads are left
ps -L -p $pid -o tid,pcpu,stat,wchan:32 | head -3 # first line after the header: TID = PID = the main thread
pgrep -a wineserver                                # must still run
```

| main thread (TID = PID) | what it means |
|---|---|
| `R`, one core busy, no recovery | endless loop (engine or Lua) -- e.g. a periodic spell with a 0-s interval |
| `S` / `D` in a futex or I/O wait | deadlock / blocked call |
| `Z` while the other threads remain | the game thread is **dead**. Wine runs the Windows main thread (WC3's game loop, Lua, the window) on the process's first thread; when that thread dies, the window keeps its last frame and GNOME says "not responding" |

Both the 0.91.1 game (48m34s) and the 0.91.2 game (veteran, froze at ~46:02 game time) were the third case: main thread
`Z` with ~113–130 threads asleep. `ps`' `%CPU` is the thread's lifetime average, not its current load.

Wine ends a single thread (not the process) when an exception arrives while the thread's stack is on its last page
(`dlls/ntdll/unix/virtual.c`, `virtual_setup_exception`: "stack overflow ... unrecoverable" -> `abort_thread`). On
Windows the same overflow is a crash to the desktop. Rarer ways to the same picture: a non-overflow native SEH crash
(`c0000005` / `c0000094`) whose handler exits the thread, a dead wineserver (`pgrep wineserver` empty), or another
thread terminating the main thread. To tell them apart:

- launch options `PROTON_LOG=1 WINEDEBUG=+seh %command%`; after a freeze
  `grep -a -n -E 'seh:|stack overflow|c00000|nested exception|client error' ~/steam-*.log | tail -n 80`.
  `err:virtual:virtual_setup_exception stack overflow` = native stack overflow of a thread; `+seh` also records
  `c0000005` / `c0000094` exceptions and which DLL/module faulted.
  The log can grow past 1 GB in a long game (DXVK / VKD3D lines, the `+seh` assertions of an unrelated thread);
  quieter: `DXVK_LOG_LEVEL=none VKD3D_DEBUG=none PROTON_LOG=1 WINEDEBUG=fixme-all,+seh %command%` (0.80.1).
- Nothing in the standard WLAI error log can show it: Lua errors (also "C stack overflow") would be in ERRORS / heartbeat.

What overflows the main thread's native stack in a Lua map: Lua -> Lua calls do not use it; Lua's own recursion
limits raise ordinary errors. A native that fires its event synchronously and runs the Lua handlers before it
returns does use it (`IssueXOrder` -> `ISSUED_ORDER`, `KillUnit` / `SetWidgetLife(u, 0)` / lethal damage -> `DEATH`,
`UnitDamageTarget` -> `DAMAGED`, `SetUnitOwner` -> `CHANGE_OWNER`, `SetUnitPosition` / `CreateUnit` / `ShowUnit` ->
`ENTER_REGION`, `SelectHeroSkill` -> `HERO_SKILL`, item natives -> item events). A handler that calls such a native
again adds engine frames + a Lua call per level; trigger actions start their own coroutine, so Lua's C-call counter
starts over at every level and never stops the chain. More units, fights and deaths (veteran, late game) mean more
chances for a rare chain to start. Engine-internal recursion (map data: abilities, buffs) would overflow the same way
without any Lua in between.

### Re-entry guard (`src/Warcraft.Cartographer/Lua/ReentryGuard.lua`, 0.91.3)

The first chunk of `war3map.lua` (`AdvancedMapBuilder.AddCSharpCode`; build with `SL_REENTRY_GUARD=0` to leave it out;
check that the generated `war3map.lua` starts with it). It wraps every engine callback (trigger actions, conditions,
filters, timers, `ForGroup` / `ForForce` / `Enum*` callbacks) and the synchronous natives above, and writes
`CustomMapData\ShatteredLegacies\WLAI_reentry.txt`:

- `armed` once at the first callback (proves the guard is loaded),
- `new max` whenever callbacks nest deeper than ever before, from depth 6 on (`LOG_FROM = 6`),
- `CUT #n` when a callback deeper than 24 (`CUT_AT = 24`) is refused -- actions do nothing, conditions / filters return
  `false`. The game survives a runaway chain and the file names it. The cut is the same on every client.

One line per level: callback kind, event, unit (`type/owner@x,y`), registration line in `war3map.lua`, trigger detail
(`abil=...`, `ord=...`, `src=...`, `killer=...` from depth 3 on); under it `->` the native that level was calling when
the next level started, with a 4-frame `war3map.lua` caller chain (`a <- b <- c <- d` from `SITE_FROM = 3`) so calls
routed through `WCSharp.Events` or `UnitExtensions` still name the real C# handler. Read it with the `war3map.lua` of
the same build. No file beyond `armed` + a Proton `stack overflow` = the recursion is inside the engine (look at
`WLAI_checkpoint.txt` from `-trace freeze` and the heartbeat's `cast` / `unit-cast` lines); a `CUT` file = the chain is
in the map's Lua and the file names it. Test without the game:
`texlua tools/shattered-legacies/ai/reentry_guard_check.lua src/Warcraft.Cartographer/Lua/ReentryGuard.lua`.

### The 0.91.3 game (veteran, froze at 52:40, 2026-12-06): not Lua -- read the dead stack

- `WLAI_reentry.txt` held only `armed` (`LOG_FROM = 6`): engine callbacks never nested 6 deep. Not a Lua chain.
- Proton log (`WINEDEBUG=fixme-all`), one line from the main thread:
  `stack overflow 2176 bytes addr 0x6fffedd9a047 stack 0x120780 (0x120000-0x121000-0x320000)` -- the 2 MiB main stack
  (DeallocationStack-StackLimit-StackBase). StackLimit already at 0x121000 means the guard pages were used up: the first
  overflow went out as an ordinary `STATUS_STACK_OVERFLOW` exception, and the thread died at the next fault on the last
  page -- most likely while that exception was being dispatched. The address is where that last fault hit, not the
  recursion: per the maps of the post-mortem below it lies in a second memfd image at 0x6fffebee0000 (not
  `Warcraft III.exe`, probably the exe protector's runtime handling the exception). The 418
  `0b54:err:seh:dispatch_exception assertion failure exception` lines are another thread, three at a time all game
  long, before and after the freeze: unrelated.
- Heartbeat 52:39 (2-s timer), checkpoint `52:40 phase=pre-spell-effect abil=A0FX lvl=4 caster=E00H pid=P11` (Cenarius'
  Nature's Fury, a Frost Nova): the thread died between 52:40 and 52:41, at the front Ahn'qiraj (P16) / Druids (P11)
  near Southern Barrens. The 0.91.2 game died in an Ahn'qiraj (P16) / Zandalari (P0) fight near Dire Maul. Both had an
  Ahn'qiraj Vile Corrupter's Incubate (`h01N ZBRD L2`) in `unit-cast` shortly before. A lead, not proof: hero casts
  come about once a second, so one in the last second is expected anyway.

So the recursion is inside the engine (map data or engine state), or Lua recursing in C (pcall / metamethods) inside
fewer than 6 callbacks. The checkpoints cannot get closer; the dead thread's stack can -- it should stay in memory as
long as the frozen game is open (Wine's `abort_thread` ends the thread without freeing its stack):

```sh
sudo python3 tools/shattered-legacies/ai/freeze_stackdump.py      # while the frozen game is STILL OPEN
```

It finds the game (the Warcraft process whose main thread is `Z`), reads the stack range from the Proton log line
(else: the anonymous region with the most return addresses), reads the dead stack through a live thread
(`/proc/<pid>/task/<tid>/mem`) and writes `freeze_postmortem_<time>/report.txt`: return addresses -> functions of
`Warcraft III.exe` via the exe's own `.pdata` (no symbols needed), the cycle that repeats down the stack, class names
of the C++ objects the frames point at and of virtual functions in the cycle (the exe's RTTI: `CUnit::vf12` = slot 12 of
CUnit's vtable), object ids (`A0FX`, `n06I`, named from mapdata) and strings on the stack. `frames.tsv`, `stack.bin`,
`maps.txt` are for a deeper look. Self-test without a game (synthetic exe + stack; optionally a real MSVC x64 DLL):
`python3 tools/shattered-legacies/ai/freeze_stackdump_check.py [some_msvc_cpp.dll]`.

First run on the 0.91.3 game (still frozen, 2026-12-06): the stack was there (2044 of 2048 KiB written), but the
script did not find `Warcraft III.exe` in the maps and fell back to `ClientSdk.dll`, so only 27 Wine frames showed. It
still caught the recursion: **3706 times** the object id `A033` (Wise Council, a 4-level hero ability based on the
1-level item ability `AImr`) next to a pointer to the string `DepCheckAlias` -- about 566 bytes per level, the whole
2 MiB. A tech-tree dependency check on A033 that never ends. Heroes with A033 that bots train skills for: The Dark
Prophet `OZxj` (Zandalari P0, fighting in the last seconds of BOTH frozen games), Lady Vashj `Hvsh`, The Naaru
`H09M` / `HZy9`; `AiHeroSkills` tries A033 first whenever it is their lowest skill (`SelectHeroSkill`). Not yet
proven which call starts it -- the next run of the fixed script names the engine functions of one level.

Second run (same frozen game) + its `stack.bin` / `maps.txt`: Wine holds `Warcraft III.exe` in a memfd copy
(`/memfd:wine-mapping (deleted)`, no file name), header at **0x6fffee510000** (`r--s`), ~35 MiB of code pages that
switch between `---s` and `r-xs` (a code-page protector decrypting on demand), `.rdata` `r--s` (holds
`DepCheckAlias`), a huge `.data`. The script skipped it: its module filter wanted a `.exe` name. The stack itself:

- one recursion level is exactly 0x230 bytes, 8 frames, 3706 times, return addresses (exe RVAs, outer to inner)
  `0xd9550c 0x638d59 0x12d3dd3 0x4f93d7 0x4d3174 0x4f49c3 0x5106ac 0x426105`, every value the same on every level;
- the function at `0x638d59` calls the one at `0x12d3dd3` with stack arguments 5-7 = pointer to `"DepCheckAlias"`, an
  object pointer, `'A033'` (x64 convention: the slots right above the home space) -- a keyed data lookup ("field
  DepCheckAlias of object A033") whose own call chain ends in the same lookup with the same arguments: an endless
  fallback, e.g. an object that inherits a missing field from itself;
- each level holds one per-level pointer (something allocated on every round);
- the outermost round is entered differently (another caller of `0x638d59`, other arguments), so the A033 lookup is a
  step inside a larger check that started it; which game action that was is not readable without names.

The script (third version) also looks at memfd images, finds a header-less exe by the strings the stack points at
(found in the exe file on disk) or by its RTTI (every RTTI locator stores its own RVA), counts frames without the CALL
check when the code does not read as code, and summarizes the objects the recursion and its entry path point at
(class, object ids inside, the objects they point at with their ids) -- that names the unit the check was about.

Third run (same frozen game, third version): the objects that all 3706 rounds point at carry the ids `A033` (Wise
Council), `OZxj` (The Dark Prophet), `AZx8` (his Dark Grip) and `Amov` (move) -- one hero and his abilities. Above the
outermost round sit `AOcl` (his Chain Lightning), `Aatk` and `h000` (Capital Palace, in the `TWN2` / `TWN3` tech aliases
of `war3mapMisc.txt`): the engine was going through The Dark Prophet's abilities in a tech check, and on Wise Council it
never came back. The Dark Prophet came with the Zandalari fallback in 0.80.0, shortly before these freezes started; bots
train his skills in the order `AZx8 A033 AOcl AUls`, lowest level first, so Wise Council goes to level 1 at hero level 2
and to level 2 at hero level 5. A bot learning it in a fight is the most likely trigger. Open is why only here: Wise
Council is a 4-level hero skill on the 1-level ITEM ability `AImr`, but bots also take other hero skills on item
abilities to level 2 at hero level 4-5, with no freeze known (Antonidas' Archmage's Council `TPWC` on `AIdb`, Grom's
Carnage `A03S` on `AIpv`), and Lady Vashj carries the same `A033` (her bots reach its level 2 only at hero level 6-7).
Suspects: `A033` at level 2, or something in The Dark Prophet's own data. On that run the script also took the writable
second view of the exe's memfd (0x25c0000) for the exe and found no vtables; it now takes the copy the stack's code
addresses point into.

**0.91.4**: bots never learn Wise Council (`AiHeroSkills.NeverLearn`: `A033`, and `A0OF`, the same data; bots never
cast it, `spell_rules.txt` skip), and under `-trace freeze` every skill choice writes `op=learn hero=... skill=...
to-level=...` to `WLAI_checkpoint.txt`. Check for human players: `-autopilot off`, `-testkit council` (The Dark Prophet
and Lady Vashj at level 10), learn Wise Council by hand to level 2, one hero after the other. A freeze at the spawn or
at a learn means the data has to change (`A033` / `A0OF` on a unit ability with the effect in C#); none = play a normal
game with `-autodump` well past 53 min.

If the stack reads as zeros (the memory was freed after all): `PROTON_LOG=1 WINEDEBUG=fixme-all,+seh,+unwind,+loaddll`
-- the exception dispatcher walks the overflowing stack frame by frame and `+unwind` should log each frame, `+loaddll`
the module bases. Heavier than `fixme-all`; drop `+unwind` if the game lags.

### Static lead list (`tools/shattered-legacies/ai/reentry_scan.py`)

`python3 tools/shattered-legacies/ai/reentry_scan.py` lists event handlers that can (by name-based call resolution)
reach a native firing the event class they listen to, and the event-class graph; `EDGES=1` prints one line per
handler -> fired class, to diff two versions. It cannot see chains through WCSharp / CSharp.lua internals, interface
calls it cannot resolve, or the engine -- the runtime guard (`WLAI_reentry.txt`) is the ground truth.

## Refactor regression checks

Run against the newly published script, not an earlier map's Lua:

```sh
texlua tools/shattered-legacies/ai/runtime_refactor_check.lua artifacts/war3map.lua
texlua tools/shattered-legacies/ai/route_cache_check.lua artifacts/war3map.lua
```

These mock Warcraft natives to verify script control flow, resource lifecycle,
route-cache invalidation and scheduler backlog behavior. They do not reproduce
Warcraft's pathfinder, rendering, multiplayer or the reported freeze.

## Runtime changes

- Portal discovery is split into four owner batches, publishing the complete graph.
- Route trees survive clock ticks. Portal access is rechecked on reuse; graph and
  rock changes invalidate cached trees. Enemy-area costs are checked once per
  player/AI tick and invalidate that player's trees when ownership costs change. The bounded cache has 32 slots.
- Hero visits retain a 15-second interval per bot, spread over separate slots.
- Moving portal regions are repositioned; removed gates release their region,
  rectangle, trigger and effect bookkeeping. Tickets for removed gates are dropped.
- An enabled scheduler budget drains carried work only until the slot's budget is
  consumed, without running a carried task twice in one slot. A single callback
  is still indivisible; budget enforcement remains off by default.
- Refinery construction/upgrade/ownership events maintain the registry, with a
  30-second fallback scan for script-created units. Oil Supply lookup is cached
  with live ownership/type/life validation. Existing refining cadence stays 5s.
- Irrelevant Kezan order/spell events no longer flood the trace. Bomber/plague
  scans stop when they have found enough targets.
- Removed Furbolg handles are pruned. Dead heroes retain applied-bonus bookkeeping
  so reviving them does not apply the same bonus twice.

Generators under `tools/shattered-legacies` run at build time. Runtime changes are
in the source tree; these tools provide analysis and generated-Lua regression
checks. No changes to unit balance or faction quest design are included here.

Build-only tooltip translation now stays in the CLI, removing a pre-existing
`Func<string, string>` metadata collision from the game script. The source
reference audit recognizes lexically scoped local functions.
