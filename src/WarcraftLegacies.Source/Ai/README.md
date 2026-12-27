# Bot AI for Warcraft Legacies

Computer-player bots for **Warcraft Legacies 4.8.2** (the version that still has the Old Gods; the bot's map data --
coordinates, ids, routes -- is bound to it, `WORKAROUNDS.md` section 4). The bots capture
control points, fight, produce, research, follow faction quests and lore events (Legion summon, Ragnaros, ...).
Current version: `AiSetup.Build` in `AiSetup.cs` (also `-version` in game).

Documents in this folder: `README.md` (this file: use, how the bots move, what was already tried, every class, key
mechanisms), `WORKAROUNDS.md` (what the bot needs outside `Ai/`), `ROUTES.md` (generated graph report) and
`MEASUREMENTS.md` (numbers per game, appended by `dump_summary.py`). They describe the bot only and travel with it.
The repository that hosts the bot keeps the rest at its root: `AGENTS.md`, `CHANGELOG.md`, `docs/TODO.md`,
`docs/TESTING.md` (commands, dumps, checks), `docs/LESSONS.md`, `docs/DESIGN.md` ("Bot concepts").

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

## Playing with bots

- **Bot difficulty vote** 49 s into the game (0.80.5, `AiDifficulty`), hardest first: Warlord (the old easiest level:
  combat upgrades +1 every 10 min, research steps 2 + 1/2 min + 1/CP), Commander, Veteran (default), Soldier,
  Recruit (upgrades every 30 min, one research per 8 min). 0.80.6: the level sets only the pace of the free combat
  upgrades and unit / ability researches; every level keeps the gold (~ -50/min, never below 0) and free heroes and
  revives. The announcement after the vote lists it. Majority wins; ties go toward the default; no votes = the
  default.
- `-autopilot` hands your faction to the AI; type it again to take over. Modes (0.85.7 N49, 0.88.0): `-autopilot full`
  (everything), `-autopilot -noheroes` (heroes stay manual), `-autopilot -nohourglass` (never researches Hourglass
  fallbacks, elite choices, votes, or temptations; combinable with `-noheroes` in any order), `-autopilot off`. All players are told.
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
paths, abort/retry behavior and the playtest matrix, see `docs/DESIGN.md`, "Bot: worker construction".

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
| Thandol Span rocks (Arathi <-> Dun Modr) | turn 30 (WL removes the rocks); a map may open it earlier or put rocks back -- edges and gate "thandol" follow the rocks both ways | WL |
| Other WL rocks (`LTrc`, 9 groups) | quests / events; the edges are closed while the rocks stand | WL |
| Emerald Portals (Shrine of Malorne <-> Feralas) | as soon as WL's preplaced pair is visible | bot activates WL's pair |
| Legion Teleporters (Argus -> Northrend landing / Alterac landing, one-way) | after the Legion's "Argus" quest | WL (player-owned waygates `n0BE`; bot edge for the Legion + allies since 0.48) |
| Tomb of Sargeras <-> Argus (both ways; Argus end beside WL's interior Demon Portal) | when the Legion is summoned OR the Tomb of Sargeras CP is held by any player | bot-only pseudo-portal (hidden markers, 0.49) |
| Demon Portal (where the ritual was performed <-> Antoran) | WL's "Under the Burning Sky": a hero with the Book of Medivh casts the ritual; a bot Legion / Scourge hero with the Book performs it itself (0.51: 180-s channel with timer, invulnerable), the bot then puts WL's portal on the spot | WL (bot ritual: `AiRitual`) |
| Deeprun Tram (Ironforge <-> Stormwind) | after the tram research | WL (player-owned `n03B`; bot edge for owner + allies since 0.48) |
| Ferries (12 sea links: 10 always-open incl. Scarlet Harbour 0.86.0 & Alcaz <-> Tel'Abim 0.88.0 + turn-30 Kul Tiras <-> Kezan + event Azshara <-> Northrend) | from the start (turn 30 / event for the last two); boarding requires a friendly departure pier CP (own or ally < 24); landing stays free | **bot-only asymmetry** (`AiFerries`, 0.50; documented under N3 as substitute for human naval transports): units board hidden, a boat sails the lane (`tools/shattered-legacies/ai/gen_lanes.py`), they land at the far pier |
| Water Passageways (Thandol Span; Highbank <-> western Kalimdor) -- SHIPS only, on deep water | always | WL (n03Q / n03S, Neutral Passive); no army edge since 0.46.1 |

`-edges` in game draws the route graph the bots use (0.46; the old hand-written graph is deleted since 0.91.0).

Designs of the planned parts: `docs/DESIGN.md`, "Bot concepts" 6-9. The engine is the limit: with thousands of units and orders, WC3's
pathfinder queue delays every order (players feel 1-2 s); see `docs/DESIGN.md`, "Bot concepts" 9.

## Already tried (movement, targeting, load)

Read this before proposing a movement change. Details: the changelog under the version (before 0.80.0: `docs/history/CHANGELOG-bot-0.34-0.79.md`).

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

## Files (classes and what they do)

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
| `AiTech.cs` | AiTech | tech pools, building credits, free/event/quest upgrades, CP-capture counter; a free research only when its requirements are met (`RequirementsMet`, `AiUpgradeReqs.g.cs`) |
| `AiMissions.cs` | AiMissions | Ragnaros, kill targets, area clears, one-shots, CP grants, Kul Tiras repair, palace handover, banned forms (former worker-consuming starter kit removed) |
| `AiBuilder.cs` | AiBuilder, AiBuildState, AiBuildProject, AiBuildBase | worker training, native construction event lifecycle, missing-production recovery, forward base limits |
| `AiBuildGrid.cs` | AiBuildGrid | 0.88.3: exhaustive nearest-first search of the build grid for tight homes, spread over visits |
| `AiBuildSites.cs` | AiBuildSites | original HQ / owned-or-allied CP fallback, walking graph checks, construction site and front selection |
| `AiLegion.cs` | AiLegion | Legion summon/betrayal, Argus start base, node events (Sunwell), demon portal fix, all AI portals |
| `AiGates.cs` | AiGates | named graph gates (greymane, tomb, thandol, oldgods), Old Gods rift, Emerald Portals (0.91.0: gate removal, sweeps, graph merge deleted) |
| `AiBotGates.cs` | AiBotGates | 0.91.0: every WL gate a bot owns stands open (events: enters the map, changes owner, closed by a morph, upgrade; 60-s sweep, 15-s retry); players' gates untouched |
| `AiRecall.cs` | AiRecall, AiRecallCall | 0.79 emergency HQ teleport; 0.91.0: at most 24 own units + 24 allied (allied count separate, idle allies only), heroes first, set down on walkable cells of the HQ's cliff level; 0.80.4: only to unique buildings: every owned capital + registered headquarters, never a buildable type (none = no recall) |
| `AiAutopilot.cs` | AiAutopilot | `-autopilot` |
| `AiDifficulty.cs` | AiDifficulty | bot difficulty vote at 49 s (the old game-mode vote slot; 0.80.5, was `AiGoldVote`): gold, combat upgrade and research pace, free heroes / revives |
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
| `AiStall.cs` | AiStall | 0.88.3: reports freezes in real time (gap between two slots, or one task); display and log only, never a decision |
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
| `AiUpgrades.cs` | AiUpgrades | data: tech pools per faction, building upgrades, event researches, `NeverGrantTo` (no research a quest sets, asks for or gates -- `gen_upgrade_reqs.py --check`) |
| `AiUpgradeReqs.g.cs` | AiUpgradeReqs | GENERATED (`tools/shattered-legacies/ai/gen_upgrade_reqs.py`): requirements per level of the free researches (map data, else the stock base) |
| `AiDebug.cs` | AiDebug | chat commands, readouts, **the command switch `Access`** |
| `AiDump.cs` | AiDump | 0.91.0 (from AiDebug): the `-dump` / `-autodump` file, every section |
| `AiDiag.cs` | AiDiag | 0.91.0: all freeze / error diagnostics in one class (`Safe`, ERRORS, heartbeat, checkpoints, `-trace`, cast ring, log folder `CustomMapData\ShatteredLegacies`); replaces AiFreezeWatch, AiNativeTrace |
| `tools/shattered-legacies/ai/check_refs.py` | | cross-class refs + CSharp.lua limits (run before every build) |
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
| `tools/shattered-legacies/ai/gen_upgrade_reqs.py` | | writes `AiUpgradeReqs.g.cs` from the map's upgrade data; fails on a free research that a quest sets, asks for or gates (`--check`: also when the file is stale); run after changing `AiUpgrades.cs` or upgrade data |
| `tools/shattered-legacies/ai/gen_ai_data.py` | | writes `AiData.g.cs` (WL factions) from WL's ObjectInfo + map data (and the fork's production data in the fork's folder); run after every WL update |
| `tools/shattered-legacies/ai/unit_scan.py` | | per faction: every unit/hero, can the AI train it, why not, which quest unlocks it |
| `tools/shattered-legacies/ai/map_query.py` | | offline map checks from `mapdata/` (walkable, nearest walkable, preplaced units, rects) |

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
- **Bot difficulty vote** (`AiDifficulty`, 49 s) sets `SimpleBot.BotGoldBonus` and the perks' pace; a free hero
  revive needs a living altar.

## Testing, commands, versions

Chat commands, the command switch (`Access` in `AiDebug.cs`), the dump file, measuring a game, the freeze procedure
and the developer checks: `docs/TESTING.md` in the repository that hosts the bot. The version is `AiSetup.Build`
(`AiSetup.cs`), shown by `-version` and in every dump header; history: `CHANGELOG.md` at the repository root (the
bot's entries before 0.80.0: `docs/history/CHANGELOG-bot-0.34-0.79.md`). Rules and hard-learned facts for code here:
`docs/LESSONS.md`; for AI assistants: `AGENTS.md`.

## Known WL 4.8.2 bug fixed with the bot: `%` in quest/power text (`[BOT]` in `Loc.cs`)

`SYSTEM ERROR: … invalid use of '%' in replacement string` (Kul Tiras, Stormwind). WL's `Loc.Format` used
`string.Replace`, which in the Lua build treats `%` in the replacement as a pattern character, so a power text
with "35%" crashed the quest reward before it handed over units. Upstream: #4061 added a safe replacement, #4083
removed it (4.8.2 ships that), #4189 (5.0 beta, 253 files) restored it — not cherry-pickable alone, so the bot
brings the same small change in `Loc.cs` as its own commit.
