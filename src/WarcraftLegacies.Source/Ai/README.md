# Bot AI for Warcraft Legacies

Computer-player bots for **Warcraft Legacies 4.8.2** (the version that still has the Old Gods). The bots capture
control points, fight, produce, research, follow faction quests and lore events (Legion summon, Ragnaros, ...).
Current version: see `AiSetup.Build` in `AiSetup.cs`, the `-version` chat command and `CHANGELOG.md`.

Documents in this folder: `README.md` (this file: use, commands, how the bots move, what was already tried),
`TODO.md` (the plan in phases and open work), `CONCEPTS.md` (designs), `CHANGELOG.md` (every version),
`MEASUREMENTS.md` (numbers per game), `WORKAROUNDS.md` (what the bot needs outside `Ai/`), `ROUTES.md` (generated graph
report), `BUILDING_DESIGN.md` (0.65 construction plan and playtest matrix), `AI_AGENTS_CONTEXT.md` (handover). These describe the bot only; the map it is
developed in (a fork) documents itself in its own folder.

## Installing into a WL fork

1. Copy this `Ai/` folder to `src/WarcraftLegacies.Source/Ai/`.
2. Add one line to `src/WarcraftLegacies.Source/Setup/GameSetup.cs`, directly after `Artifacts.Setup();`:
   ```csharp
   WarcraftLegacies.Source.Ai.AiSetup.Setup(); // [BOT]
   ```
3. The other hooks and what still ties the bot to the 4.8.2 map are listed in `WORKAROUNDS.md` (bot picks in click
   menus, leaver takeover, the `%` fix in `Loc.cs`).
4. Build as usual. Every computer slot in the lobby becomes a bot.
5. Code outside `Ai/` (a fork's own content) talks to the bot only through `AiApi.cs`; the bot never uses such code.

## Before you publish a build: the command switch

At the top of `AiDebug.cs`:

```csharp
public const CommandAccess Access = CommandAccess.Everyone;
```

| Setting | Effect |
|---|---|
| `Off` | **Release.** No AI chat command at all. `-autopilot` still works, but fair (see below). |
| `HostOnly` | Read-only commands for everyone; game-changing commands only for the host (lowest human slot). |
| `Everyone` | Every command for every player. **Testing only.** |

Heavy commands (`-debug1..4`, `-edges`, `-ids`, `-autodump`, `-tp`) only work when a single human is in the game.

## Playing with bots

- **Bot strength vote** 49 s into the game (0.43.1 scale): Recruit (bots lose ~50 gold/min), Soldier (lose ~25),
  Veteran (no bonus gold), Commander (+~50), Warlord (+~100, the old Veteran; may lag). Majority wins; ties go toward
  Veteran; no votes = Veteran. Bots still get free techs, heroes and revives.
- `-autopilot` hands your faction to the AI; type it again to take over. All players are told.
  - **Fair** (release build, `Access = Off`): the AI plays with your own resources — no bot bonuses, 60 s cooldown.
  - **Test** (`HostOnly`/`Everyone`): full bot treatment (gold subsidy, free techs, revives, missions, waves).
- Bots get bonuses humans don't: gold subsidy, free techs, upgrades and heroes, free hero revives,
  worker-ordered construction with an order-time subsidy (requires playtest), scripted missions. The timed
  instant-starter building grants have been retired.

## Worker construction (0.65.0 candidate; build/playtest required)

`AiBuilder` evaluates each controlled faction for workers, town halls, missing useful military producers and an
altar. It orders a *real worker* to construct with `IssueBuildOrderById`, and tracks the project until Warcraft III
reports construction finished or cancelled. `AiBuildSites` searches safe open ground with walking-component checks,
not the old "destroy worker and spawn building" approach. This is deliberately a single concurrent project per bot.

Production recovery prefers the remembered initial HQ while it is still friendly, then the nearest *reachable*
owned or **allied CP** by walking-graph cost, then the surviving worker's position. At 10/20 **owned** CPs, perked
bots may add a second/third production base near a friendly CP about two open walking edges behind the front. Three
bases **including HQ** is the cap; each new base aims for one hall and two producers in total. Fair autopilot does
not receive free expansions or resource subsidies.

This behavior is **not yet verified in Warcraft III**. For unresolved worker build menus, cost timing, blocking
paths, abort/retry behavior and the playtest matrix, see [`BUILDING_DESIGN.md`](BUILDING_DESIGN.md).

## How the bots move (0.51 -- end of phase 1)

One bot is serviced every 0.5 s (round-robin: with 16 bots each one every ~8 s); all periodic work runs in one
scheduler with 0.25-s slots (`AiScheduler`). Per service, in this order:

1. **Army pass** (`SimpleBot.Process`): every orderable army unit of the bot -- not on a mission (`AiState.MissionUnits`),
   not at sea (`AiFerries.InTransit`), not a ferry boat. Guard positions are removed once per unit (`AiGuard`, 0.48.4:
   without that, units out of orders walk back to where they were trained). Measurement samples (`AiTrack`).
2. **Theatres** (`AiTheatres`, 0.47): the units are split by walking component (a continent, an island group); up to
   3 fronts per bot, each with its own state slot (`S(pid)`), target, staging, attack group and defence. The main
   front moves only after ~30 s of empty plans or a 60-s "twice the food" hold.
3. **Graph** (`AiRoutes.g.cs`, generated by `tools/shattered-legacies/ai/gen_routes.py` from map data only): nodes = CPs + area nodes,
   walking edges, a 256-unit region map. Live: rock edges closed while WL's rocks stand (15 s); portal edges every
   30 s -- every active waygate (owner-only for WL's tram / Legion teleporters / exterior Demon Portal), the bot's
   hidden portals (Tomb <-> Argus, Old Gods rift) and the ferry piers.
4. **Defence first** (`AiDefense`): an attacked own CP on the army's landmass within 9000 -> min 30 s, 45-s cooldown;
   a CP far behind the attack group is defended by the rest (0.47).
5. **Target** (`AiRoutes.Pick`): Dijkstra from the bot's own nodes (territory) scores candidates -- CPs (neutral half
   cost, quest CPs on the front 0.3, finish-off 0.5), enemy structures in node areas, leftovers (+2500) and creep camps
   (+3000) scored from the army; plus half the walk from the group ("only forward"). Re-plan when the target is gone or
   every 30 s; switch only for < 0.5 x the score and never to a target farther on foot (commit, 0.48.4). Nothing
   reachable: wait at the nearest closed rock edge of the land, else hold where the army stands. Sleeping creeps at the
   target are woken once the army is there (`AiWake`).
6. **Army split** (`AiArmy`): the attack group = the units nearest to the target until their food covers the need
   (enemy food x 1.5 + structures x 8, at least 50; everybody at 80 %); the rest waits at the staging point (the last
   own node on the route, kept within 2500). Orders on a target change, else on the 20-s heartbeat only to IDLE units
   away from their point; refill after losses.
7. **Movement chain** (`AiRoutes.Chain`): queued attack-moves along the route (at most 8 points; one backward route tree
   per destination, 4 kept). A portal leg ends at the entry: the unit gets a ticket and the pseudo-portal trigger
   (`AiPortals`) teleports it and gives it the rest of the way. A ferry leg (`AiFerries`, 0.50): the unit boards
   (hidden, paused), the bot's boat sails the lane (`tools/shattered-legacies/ai/gen_lanes.py`) and the units land and continue. Missions
   (hero visits, stranded heroes, Ragnaros) travel the same way (`AiRoutes.MoveVia`).
8. **Production** (separate 1-s task): every building trains from its own list, only below the unit budget
   (`AiBudget`, 30 + 5 food per held CP).
9. **Spells** (separate task, 0.70, `AiSpells`): in a big fight only, casters cast WL's Channel spells on targets
   already inside cast range. A cast replaces the unit's chain; `AiArmy.ExitPass` re-chains it once idle, and a
   channelling caster gets no army order. Spells on stock abilities are cast by WC3's own AI as before.

**Portals and passages -- how they open** (each open waygate of a neutral owner is a one-way graph edge, read every
30 s; rocks every 15 s):

| Passage | Opens | Made by |
|---|---|---|
| Dark Portal (Blasted Lands <-> Outland, 3 waygate pairs) | Fel Horde quest "The Dark Portal": turn 10, or earlier by research R02C at Hellfire Citadel, never before turn 8 | WL (preplaced n036, Neutral Hostile, hidden until then) |
| Thandol Span rocks (Arathi <-> Dun Modr) | turn 30 (WL removes the rocks) | WL |
| Other WL rocks (`LTrc`, 9 groups) | quests / events; the edges are closed while the rocks stand | WL |
| Old Gods rift (Maw of Gor'ma <-> Twilight Highlands) | an Old Gods faction takes Nordrassil, or the Maw is taken from outside the Old Gods (details: `AiGates`); `-ogrift` | bot-only pseudo-portal (hidden markers, 0.48; WL's portal at the Highlands stays) |
| Emerald Portals (Shrine of Malorne <-> Feralas) | as soon as WL's preplaced pair is visible | bot activates WL's pair |
| Legion Teleporters (Argus -> Northrend landing / Alterac landing, one-way) | after the Legion's "Argus" quest | WL (player-owned waygates `n0BE`; bot edge for the Legion + allies since 0.48) |
| Tomb of Sargeras <-> Argus (both ways; Argus end beside WL's interior Demon Portal) | when the Legion is summoned OR the Tomb of Sargeras CP is held by any player | bot-only pseudo-portal (hidden markers, 0.49) |
| Demon Portal (where the ritual was performed <-> Antoran) | WL's "Under the Burning Sky": a hero with the Book of Medivh casts the ritual; a bot Legion / Scourge hero with the Book performs it itself (0.51: 180-s channel with timer, invulnerable), the bot then puts WL's portal on the spot | WL (bot ritual: `AiRitual`) |
| Deeprun Tram (Ironforge <-> Stormwind) | after the tram research | WL (player-owned `n03B`; bot edge for owner + allies since 0.48) |
| Ferries (8 sea links: Kalimdor islands, Kul Tiras, Tol Barad, Kezan, Balor; replace the AI ship waygates) | from the start; a pier is no entry while an enemy holds its CP | bot-only (`AiFerries`, 0.50): units board hidden, a boat sails the lane (`tools/shattered-legacies/ai/gen_lanes.py`), they land at the far pier |
| Water Passageways (Thandol Span; Highbank <-> western Kalimdor) -- SHIPS only, on deep water | always | WL (n03Q / n03S, Neutral Passive); no army edge since 0.46.1 |

`-edges` in game draws the route graph the bots use (0.46; the old hand-written graph is deleted since 0.91.0).

Designs of the planned parts: `CONCEPTS.md` 6-9. The engine is the limit: with thousands of units and orders, WC3's
pathfinder queue delays every order (players feel 1-2 s); see `CONCEPTS.md` 9.

## Already tried (movement, targeting, load)

Read this before proposing a movement change. Details: `CHANGELOG.md` under the version.

| Version | Tried | What happened | Now |
|---|---|---|---|
| v6-v8 | one attack-move to the nearest hostile; gather to 5 first | snaking through nearest hostiles | v9: CP areas first, then capitals |
| v8, v12 | all bots serviced in one tick | big load spikes | one bot per tick (combat 0.5 s, production 1 s) |
| v12 | attack-move re-issued every service | stop-and-go stutter | only on target change or the 20-s heartbeat |
| v13 | mass to 20 units before attacking | -- | replaced by the attack group (0.41) |
| v14 | per-faction "doctrine": hand-placed waypoint marches | hand config per faction, not portable | bypassed by the route planner; deleted in phase 2 |
| v28 | clash window + muster at a staging CP | armies yo-yo'd back to the muster CP mid-march | removed; 0.41 stages only the REST |
| v29-0.43.1 | defence on any damaged own CP on the whole map | attack <-> defence every 15-90 s, across seas | 0.43.2 reach + minimum times; 0.47 per theatre |
| v30-0.35 | target anchor = centroid of the whole army | centroid in the sea, target changed every few s | 0.36: biggest group on one landmass |
| v34-0.41 | hand-written CP graph, edge lists per continent, merge | wrong-list edges moved nodes to another continent; frontiers behind barriers | 0.42: graph generated from map data (old picker = fallback) |
| v34 | AI ship waygates (real waygates) for islands | work, but chains break at every teleport | 0.46 pseudo-portals, 0.47 ferries |
| v34-0.38 | portal landing spots next to buildings / on a doodad | flyers pass, ground units blocked (one-way rift) | landing on open ground, 250 from buildings |
| -- | forcing bots to open WL's gates | failed | gate sweep: bot gates removed (kept) |
| up to 0.38 | re-order every army unit every heartbeat | ~3700 orders/min | 0.39 idle units only; 0.41 idle AND away from their point |
| 0.42.0 | route from the node nearest in a straight line; re-plan every service | wrong side of gorges; back and forth | 0.42.1: route from the group's AREA; committed routes |
| 0.42.0 | target measured from the attack group | home CPs "far" once the group left | 0.43: from the territory |
| 0.43.0 | territory = own + allied nodes | whole teams marched to one front | 0.43.1: own nodes only |
| 0.42.1-0.43.0 | waypoint = next node, wait for the group centre | "stop go stop go", ~950 orders/min | 0.43.1 far waypoints (8000) -> 0.44 chains |
| 0.44.0 | chain planned per unit from its own area | 9261 plans in 25 min, 34,860-op spikes | 0.44.1 one backward tree per destination |
| 0.44.1 | one route tree at a time | 78,318 ops in one slot (alternating destinations) | 0.44.2: 4 trees kept |
| 0.44.1 | waygate click inside the chain | 1048 units idle at exits | 0.44.3 exit re-chain; 0.46 pseudo-portals |
| 0.44.2 | every target change re-sent all rest units | 12,913 rest orders in 14 min | 0.44.3: only idle rest units |
| 0.43.0 (old Veteran) | +25 gold per production turn | 250-food armies, 4000+ units, ~2-s order delay | 0.43.1 lower scale; 0.46 unit budget |
| before 0.44.2 | (unnoticed) bots without CP income | empty map, 9.5-h stalemate | 0.44.2 `AiIncome` |
| 0.42-0.46.1 | graph generator: trees, rock doodads and LTrc only | ~6600 invisible pathing blockers missing or half-size, custom doodads ignored: phantom edges (Howling Fjords - Grizzly Hills) | 0.46.2: blockers + custom doodad pathing + `route_exceptions.txt` |
| 0.41-0.46.1 | staging = own CP nearest the target in a straight line | dead ends across gorges, jumping with every target: rest units walked between own CPs | 0.46.2: own node on the route, kept within 2500 |
| 0.39.4-0.46.1 | extra CPs on the map for the bot (W1-W4) and the fork (13 CPs, four at 100 gold) | changed WL's economy; bot needs covered by area nodes since 0.42 | 0.46.2: WL's CPs restored |
| 0.46-0.46.2 | guard positions removed for bot units (hypothesis: units walk back after chases) | the removed half issued 3-10 x the idle-away orders in every phase, both splits | 0.46.3: off (engine guard positions kept) -- **wrong call, 0.48.4: on again** |
| 0.46.3-0.48.3 | engine guard positions kept (judged by order counts) | units out of orders walked back to the spot where they were TRAINED with an attack order (bot saw them as busy): the back and forth, 38 % of all turnarounds (0.48.3 trail) | 0.48.4: removed for all bots; judge movement changes by the trail / turnarounds, not by order counts alone |
| 0.45-0.46.2 | gather points (wait at the last own node) | 81 % timeouts (0.45.0); no difference in any phase (0.46.2 A/B) | 0.46.3: off |
| 0.46-0.46.2 | spread chain points (per-unit offset at nodes) | more stalled units from 50 min on (0.46.2 A/B) | 0.46.3: off |
| 0.42-0.46.2 | rocks = LTrc only; LTrc-based custom destructables counted as trees | WL's Whirlpool Blockers (B013, removed after the Plague) were permanent; other blockades sized as trees | 0.46.3: removable types read from WL's `RockGroup` code, others walls |
| 0.46.2-0.46.3 | regroup below N food with no start condition | every regroup-half bot regrouped at 0:00 and idled for minutes | 0.46.3 only after a meltdown; 0.46.4 in units per phase |
| 0.47.0 | old target pickers as fallback when the planner found nothing | they ignore rocks: North Alliance ran to the Brill coast towards Northrend | 0.48.0: wait at closed rocks / hold |
| 0.48.0 | hold at the BASE when nothing was found | armies walked back to their production buildings on every empty plan | 0.48.1: hold where the army stands |
| 0.47.0-0.48.1 | main front follows the biggest army at once (2x) / on every empty plan | "main moved" 36-47 times per 25 min, armies between fronts | 0.48.1 streak, 0.48.2 60 s hold |
| 0.48.1 | bot Legion casts WL's teleporter spells | never left Argus | 0.48.2: teleporters as pseudo-portals after the "Argus" quest |
| v24-0.48.5 | bot completes WL's summon quest itself (Sunwell event, Book quest done, `-legion`); Demon Portal moved from (0,0); Legion army teleported to Felwood | not WL; the portal had no caster | 0.49: only WL's Book of Medivh ritual (`AiRitual`), portal where it was cast |
| 0.49-0.50.1 | bot ORDERS WL's ritual spell A00J ("volcano", then "deathanddecay") | every order refused, the Book carrier stood | 0.51: the bot performs the ritual itself (180-s channel, timer, no-damage rain of fire), completes WL's quest, portal on the spot |
| 0.50.0 | ferry boat moved by `SetUnitX/Y` every 0.25 s, Neutral Extra + Locust | stuttered, not on the minimap | 0.50.1: the bot's own unit, real move orders |
| 0.48-0.49 | player-owned waygate = edge for owner + allies only (for the tram / Legion teleporters) | the Dark Portal's waygates became player-owned mid-game (0.48.5): both sides lost the Dark Portal for 10+ min | 0.50: owner rule only for the tram, Legion teleporters and the exterior Demon Portal |
| v34-0.49 | AI ship waygates (real waygates, also for humans) | not WL; chains broke at each teleport (fixed by pseudo-portals) | 0.50: bot-only ferries with a visible boat |
| 0.42-0.46.0 | every active neutral waygate = graph edge | WL's naval Water Passageways became army routes (Thandol, Highbank <-> Kalimdor); 0.46 teleported dwarves onto the shore | 0.46.1: waygates on / to water skipped |

**A/B in one game (0.46)**: behaviour switches have the modes `on`, `off`, `ab` and `ab2`. `ab` switches the
feature on for the bots whose player slot has a 0 in the switch's bit, `ab2` for those with a 1 -- guard bit 0, gather
bit 1, spread bit 2, so the halves of different tests are independent. The dump names the slots of each half and
compares them. Next game: `ab2` (swaps the halves; factions differ).

## Chat commands

Levels: **read** (everyone, cheap), **heavy** (single-human games only), **game-changing** ⚠ (host only in `HostOnly`).

| Command | Level | What it does |
|---|---|---|
| `-version` | always | Map name and bot build (works in every build, also with `Access = Off`) |
| `-help` | read | Version, command access and the most used commands |
| `-dump` | read | Full snapshot to `Documents\Warcraft III\CustomMapData\ShatteredLegacies\WLAI_dump_<time>.txt` (0.91.0; WL without the fork: `CustomMapData\`) |
| `-why` / `-why <pid>` | read | One line per bot (state, target, reason) / detailed trace for one bot |
| `-track` / `-track <pid>` / `-track off` | read | Unit trail (0.48.3): lists and pings the followed units / follows up to 8 units of that bot (default P11 Druids) / off. The dump's TRAIL section has every order, turnaround and death of them |
| `-portals` | read | Labels and pings every AI portal for 30 s; says whether the graphs are merged |
| `-heroes` | read | Labels and pings every living bot hero for 30 s (level, owner, mission / stranded state) |
| `-xy` | read | Position and landmass of your selected unit |
| `-id` | read | Type id, name, owner, position of your selected unit |
| `-fac` | read | Each bot's faction and its unit/building types per category |
| `-autodump` | heavy | Toggle: a dump every 5 minutes |
| `-edges` | heavy | Toggle: draws the ROUTE graph the bots use (0.46: white walking, grey closed by rocks, purple portals) |
| `-ids` | heavy | Every control point's id above it for 30 s |
| `-debug1` … `-debug4` | heavy | Repeating readouts: state / load / decisions / economy |
| `-tp x y` | heavy | Moves your selected units to x, y (testing) |
| `-icontest N` | heavy | Minimap icon variant N (1-6) on your selected unit (which one shows?) |
| `-creeps on\|off` | control | Creep camps in own areas as targets (default, 0.44.3; one-shots off) or the hand-placed one-shots (0.44.2) |
| `-gather on\|off\|ab\|ab2` | control | Gather points: routes longer than 5 nodes wait at the last own node (80 % of the group or 60 s); default off (0.46.3: no difference in any game phase) |
| `-spread on\|off\|ab\|ab2` | control | Spread chain points: each unit its own spot around a node (test); default off (0.46.3: more stalled late) |
| `-ferry on\|off` | control | Bot ferries: board, sail, land (default, 0.50) / instant crossing |
| `-spells on\|off\|ab\|ab2` | control | Bot spellcasting (0.70) and autocast (0.71): Channel and item-based spells; enemy-targeted ones in big fights (3+ enemy and 3+ friendly within 2000, heroes 3), self / ally / no-target ones in any fight; targets inside cast range; autocast switched on. Default on, slot bit 5. `off` = 0.68 movement exactly, no autocast |
| `-questcreeps on\|off` | control | 0.71: creeps an open quest wants dead are priority route targets (default on) |
| `-home on\|off\|ab\|ab2` | control | 0.71: opening home-first -- turns 1-8, targets on the home landmass before others while the army is at home (default on, slot bit 6) |
| `-pportal on\|off` | control | Portals: pseudo-portals -- bots teleport by trigger at the waygate (default, 0.46) or click the waygate (0.45) |
| `-guard on\|off\|ab\|ab2` | control | Guard positions removed for bots: all / none / ab / ab2 (slot bit 0); default ON (0.48.4: with them, units out of orders walk back to where they were trained) |
| `-commit on\|off\|ab\|ab2` | control | Commit on re-plan: keep the valid target when the new best one is farther from the group on foot (slot bit 4); default on (0.48.4) |
| `-cap on\|off\|<base> <perCp>` | control | Unit budget: bots train units only below base + perCp x held CPs food (default 30 + 5, 0.48.5) |
| `-wake on\|off` | control | Wake sleeping creeps (night) at the bot's target once 3 of its units stand within 900 -- units never attack sleeping creeps on their own (default on, 0.48.5) |
| `-regroup on\|off\|ab\|ab2` | control | Regroup: an army that fell below half of 10 / 15 / 40 units (early / mid / late) gathers at the staging point and attacks again as one wave at 10 / 15 / 40; default ab (slot bit 3) |
| `-chain on\|off` | control | Army movement: chains of queued attack-moves along the graph, waygates clicked (default, 0.44) or one order to the target (0.43) |
| `-budget on\|off` | control | Load budget: report only (default) or let deferrable tasks slide after a busy slot (test) |
| `-botbreak` `-prod` `-atk` | ⚠ | Toggle all bot logic (0.91.0: every bot task; the fork's tasks and diagnostics run on) / production / attacking |
| `-gold0` … `-gold200` | ⚠ | Gold every bot gets per production turn (default 25 ≈ 100 gold/min; Scourge/Legion 150 %) |
| `-ogrift` | ⚠ | Force the Old Gods rift (Maw of Gor'ma <-> Twilight Highlands) open |
| `-autopilot` | always | See "Playing with bots" |

## The dump file

`call Preload( "…" )` wraps every line — send the file as it is. Sections:
**ERRORS** (0.91.0: the first `TICK ERROR` of every task, never pushed out — read first), **PINNED** (one-off events, `TICK ERROR`/`FAILED` lines), **UNITS** (units per player, orders), **TEAMS** (CPs per team), **TRAINED** (what each bot trained / never trained), **PORTALS**, **LOAD** (units touched per tick,
the multiplayer lag indicator; since 0.40 also the scheduler, orders by distance and one line per periodic task; since
0.41-0.44 the army orders line (change / idle-away / rest / refill / exit, chains, stalled %), switches per bot, bot
income paid), **ROUTES** (0.42+: per bot target / score / front / next node; waygates, creep camps, gather counters),
**SPELLS** (0.70: casts per bot / spell, big-fight checks, refusals, re-chains), **BOTS** (target, reason, frontiers, army by landmass, heroes),
**PERMADEAD**, **EVENT LOG** (last 300 changes), **TURNAROUNDS** / **TRAIL**, **NODES** (0.91.0: WAVES and EDGES are gone).

## Measuring a game

`python3 tools/shattered-legacies/ai/dump_summary.py <the game's WLAI_*.txt files> --append "<note>"` writes a short summary (units,
orders/min, LOAD, errors at 10/20/30/45 min) to `MEASUREMENTS.md`, so the numbers stay in the repo. Details there.

## Testing a build

1. `-version` shows the map title and the expected bot build. 2. No `SYSTEM ERROR` text in
the first turns. 3. `-autodump` at the start; afterwards PINNED has no `TICK ERROR`/`FAILED` and "portals: 0
pair(s) created (always)" (0.50: no AI waygates any more; LOAD shows "ferries (0.50) on: 8 links"). 4. BOTS: states like `atk`/`cap`/`def`, real army sizes. 5. `-portals` shows all pairs;
after a summon the Demon Portal stands where the ritual was cast. The release-specific checks are in `TODO.md` ("Check in the next playtest").

## Checking which units the bots build

1. Offline, what is possible: `python3 tools/shattered-legacies/ai/unit_scan.py <faction>` -- every unit/hero of the faction, where it
   is trained, and why the AI leaves it out. Classification is exact: buildings by WL's category, ships by their WC3
   naval base type, builders by WL's "Builder" category, researches by `UpgradeData`; "no building of this faction
   trains it" = quest/summon unit. 0.38: 248 trainable, 161 ships, 21 builders, 9 quest/summon units (439 total).
2. In the game: `-dump` -> section TRAINED, per bot "trained types x count" and "never (N): ...". A type in "never"
   that the scan marks OK means: requirement not met yet (often a quest -- the scan names it) or not reached yet.

## If the game freezes
**Do not close the game first.** Under Proton a freeze is usually WC3's main thread dead of a native stack overflow
(the picture stops, the process lives on); its stack stays in memory while the game is open:
`sudo python3 tools/shattered-legacies/ai/freeze_stackdump.py` reads it and names the engine functions and objects
(this found the 0.80.0 freeze: Wise Council, `AI_AGENTS_CONTEXT.md` "Engine freezes"). Then close the game and send
`freeze_postmortem_*/report.txt` with the files below. Everything else:
`tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md`.

With `-autodump` on (it also switches on `-trace freeze`), `CustomMapData\ShatteredLegacies\` holds
`WLAI_heartbeat.txt` (every 2 s: time, units on the map, orders per minute, errors, recall / gates, last casts and
tasks), `WLAI_checkpoint.txt` (turns, casts, deaths, skill choices up to the last second), `WLAI_reentry.txt` and the
dumps.

## Developer checks

Python, `pip install tree-sitter tree-sitter-c-sharp lupa --break-system-packages`. The tools are development aids of
the repository that hosts the bot (here `tools/shattered-legacies/ai/`), not part of the bot:

- `python3 tools/shattered-legacies/ai/check_refs.py` — wrong-class/private references, the two CSharp.lua limits (Lua locals per
  class, initialized static fields per class) and the layer rule (LAYER: the bot uses fork code; API: fork code
  bypasses `AiApi`). Checks `Ai/` and the fork's folder. **Run before every build.**
- `python3 tools/shattered-legacies/ai/lua_check.py artifacts/war3map.lua` — compiles the built script with Lua 5.3; catches what
  makes Warcraft III call the map "unavailable or corrupted".
- `python3 tools/shattered-legacies/ai/scope_check.py src/WarcraftLegacies.Source/Ai <other changed .cs files>` — catches C# scope
  errors a syntax check misses (a local hiding a type name, e.g. `timer timer = ...`; a local re-declared in a nested
  block). Not a compiler, but it caught the 0.37.1 build break.
- `python3 tools/shattered-legacies/ai/using_check.py` — extension methods called without their `using` (the publish step's
  CSharp.lua compile fails on them; `dotnet build` of the CLI does not compile the map code). **Run before every build.**
- `python3 tools/shattered-legacies/ai/gen_ai_data.py` — regenerates `AiData.g.cs` (train lists, hero skills ...) from WL's data
  (and the fork's own production data, handed over through `AiApi.AddProductionData`); run after every WL update, then
  rebuild.
- `python3 tools/shattered-legacies/ai/render_map.py [--regions]` — draws terrain, CPs and the route graph to `tools/shattered-legacies/ai/out/route_map.png`
  (for discussing the graph; run after `gen_routes.py`).
- `python3 tools/shattered-legacies/ai/gen_routes.py` — regenerates the route graph `AiRoutes.g.cs` from map data (CPs, pathing,
  trees, rocks) and writes the report `ROUTES.md`; run after map changes. `--without <ids>` shows the graph as if
  those CPs did not exist.
- `python3 tools/shattered-legacies/ai/unit_scan.py [faction|--summary]` — which units/heroes each faction has and whether the AI can
  train them (with the reason / the unlocking quest). Compare with the dump's TRAINED section.
- `python3 tools/shattered-legacies/ai/map_query.py walk X Y` (also `near`, `area`, `find`, `around`, `rect`) — checks coordinates
  against the map's source data (terrain pathing, preplaced units, `Regions.X`) before they go into `AiConfig.cs`.

**CSharp.lua limits to remember:** all static members of a class become locals of one Lua function (limit 200),
and non-private static `readonly` fields are added uncounted; initialized static fields past ~55 per class stay
`nil`. Keep classes small; shared state as `internal static` without `readonly`.

## Working on this with an AI assistant

`AI_AGENTS_CONTEXT.md` (architecture, hard rules, hard-learned facts) and `TODO.md` let a fresh chat pick up the bot.
The repository's own context file (way of working, delivery, releasing) comes first -- in this repository
`../ShatteredLegacies/AI_AGENTS_CONTEXT.md`.

## Versions

`AiSetup.Build` (bottom of `AiSystem.cs`) = the bot build, shown by `-version` and in every dump header;
`0.MINOR.PATCH` (feature build = MINOR, fix / small build = PATCH; whole numbers, 0.39.9 -> 0.39.10). History:
`CHANGELOG.md`. The map that hosts the bot may use the same number as its map version (this repository does).

## Known WL 4.8.2 bug fixed with the bot: `%` in quest/power text (`[BOT]` in `Loc.cs`)

`SYSTEM ERROR: … invalid use of '%' in replacement string` (Kul Tiras, Stormwind). WL's `Loc.Format` used
`string.Replace`, which in the Lua build treats `%` in the replacement as a pattern character, so a power text
with "35%" crashed the quest reward before it handed over units. Upstream: #4061 added a safe replacement, #4083
removed it (4.8.2 ships that), #4189 (5.0 beta, 253 files) restored it — not cherry-pickable alone, so the bot
brings the same small change in `Loc.cs` as its own commit.
