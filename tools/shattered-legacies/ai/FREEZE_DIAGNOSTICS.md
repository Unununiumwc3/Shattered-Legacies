# Freeze diagnostics (0.89.6)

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
