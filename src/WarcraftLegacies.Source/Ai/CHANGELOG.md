# Changelog -- bot AI

Versions are `0.MINOR.PATCH` (feature build = MINOR, fix-only build = PATCH). Git tags: `v0.39.9` and later (older
builds were tagged `4.8.2-ai.<build>` in the deleted fork). The `-version` command and every `-dump` header show the
same version. Up to 0.51.1 this file also held the changes of the fork that hosts the bot (Shattered Legacies); from
0.52.0 on those are in `../ShatteredLegacies/CHANGELOG.md`.

## 0.91.0 - Bot gates by events, recall 24 + 24, fork timers in the scheduler, one diagnostics class, cleanup

Freeze hunt, continued (0.90.3 was a draft and is part of this build). The 0.90.2 single-player game that froze
between 21:29 and 21:39 does not name the cause (`tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md`, "Reading a
freeze"); this build removes engine-heavy changes of 0.90.1 that came without a playtest, puts all periodic work of the
map into one place the diagnostics see, and deletes code that no longer ran. No playtest yet (`TODO.md` "Freeze").

Behaviour
- **Gates** (`AiBotGates`, new): every WL gate a bot owns stands open; a player's gates are his to switch. A WL gate
  is one morph switch (the same Robo-Goblin button opens and closes; the unit type is the state), so the bot reacts to
  events instead of watching: a gate enters the map (also gates that spawn later), changes owner, is closed again by a
  morph, finishes an upgrade -> "robogoblin" order; a 60-s sweep catches the rest, a refused order is retried after
  15 s. Replaces 0.90.1's `AiGates.Setup` watching and 0.77's `KeepBotGatesOpen`. WL's `Shared/UnitTraits/Gate.cs` is
  upstream's again (fork change, `../ShatteredLegacies/CHANGELOG.md`); `AiApi.RecordGatePathToggle` is gone with it.
- **Recall** (the emergency HQ teleport, `AiRecall`): at most 24 of the bot's own units (heroes first, then by food,
  also while attacking -- 0.90.1's intent) and, counted separately, at most 24 units of allied bots (idle ones only,
  as before). 0.90.1 sent EVERY unit of the faction -- Dalaran: 79 units for a need of 16 food, set down beside the HQ
  in one tick. Landing spots: a flood fill over walkable cells on the HQ's cliff level toward the enemy (96-unit cells,
  at most 400) -- no unit is set down on a hill it cannot leave; dump "put back on the landing level".
- **`-botbreak` pauses every bot task** (was: only the 15-s wave cycle) -- the map runs on without bot logic, the first
  freeze test. The fork's tasks and the latency probe run on (`AiTask.Always`); heartbeat "botbreak=", pinned line.
- Spell rules: Nafien's Ancestral Totem (AZu0) and Bear's Charge (AZu1) cast, Acherus' Land / Take Flight (AZe3)
  skipped (`gen_spells.py --check` reported them unreviewed); `AiSpells.g.cs`, the fork's `SlAiSpells.g.cs` and
  `AiAutocast.g.cs` regenerated (`gen_spells.py` writes FourCC references).

Diagnostics
- **`AiDiag`** (new) holds all freeze / error diagnostics: `Safe`, the first TICK ERROR of every task (dump section
  ERRORS, never pushed out; heartbeat "tick-errors="), heartbeat, checkpoints, `-trace`, the cast ring of 0.90.2.
  `AiFreezeWatch` and `AiNativeTrace` are deleted; `AiApi.Safe` / `Checkpoint` / `RecordArenaPush` call `AiDiag`.
- **Heartbeat every 5 s** (was 10 s); it also names recall, gates, plague and the last turning point.
- **Log folder**: every file goes to `CustomMapData\ShatteredLegacies\` (`AiApi.SetLogFolder`, set by the fork's
  `SlBotSetup`; WL without the fork keeps `CustomMapData\`).
- The builder's "completed" lines go to the event log, not the pinned log (they filled its 150 lines by minute 15).
- `dump_summary.py` reads the ERRORS section.

Structure (no behaviour change)
- **The fork's repeating timers run in the scheduler**: `AiApi.Every(name, seconds, run)` returns an `AiRepeat`
  (`Stop()`); 46 of the fork's 47 `TimerStart(..., true, ...)` use it (Exodar's 0.1-s ship movement keeps its timer).
  Every one of them is now in the task ring (heartbeat "task" lines), the LOAD table and `AiDiag.Safe`.
- **Deleted** (phase 2, `TODO.md`): the hand-written CP graph (`AiGraph` edges, edge sets, `ActiveEdges`), invasion
  waves (`AiWaveRunner`, `WaveConfig`), goals, doctrine steps, the old frontier picker and its fallbacks, graph merge,
  gate removal and the gate / destructable sweeps of `AiGates`, `OpenThandolIfDue`, `RemovePreplacedRiftPortal`,
  `-route`, `-orders`, `-ship`, `-edges`, dump sections WAVES / EDGES. `AiRoutes.Pick` is the only target picker; with
  no target the army holds where it stands.
- **Split** (members moved unchanged): `AiSystem.cs` 2994 -> 477 lines (SimpleBot) + `AiCombat`, `AiProduction`,
  `AiWaveTasks`, `AiQuestAutoComplete`, `AiGeography`, `AiState`, `AiSetup`; `AiRoutes.cs` 2440 -> 1449 +
  `AiRouteLive`, `AiRouteChains`; `AiDebug.cs` 1690 -> 806 + `AiDump`.
- Map data check: `tools/shattered-legacies/content/check_ability_levels.py` replaces the hand list of 0.90.2 (see the
  fork's changelog).

## 0.90.2 / 0.90.1 (no entry at the time; summary from the commits)

- 0.90.1: recall sends all own troops (see 0.91.0), bots never build shipyards (`SimpleBot.IsShipyardType`), farms
  first in the builder, no food floor, `AiBudget.On = false`, gates watched from the start (`AiGates.Setup`), an
  event-gated ferry Azshara Coast <-> Northrend (`AiApi.OpenFerry`).
- 0.90.2: `AiFreezeWatch` (hero / periodic AoE casts in the heartbeat, pre-cast checkpoint for level >= 2), recall
  arrival checkpoints, `AiBudget.On = true` again, `IsShipyardType` cached per faction count, `AiArmy.IsInAttackGroup`
  index fixed (`pid + 24 x theatre`), loop guard in `AiRoutes.FirstHop`.

## 0.89.6 - Freeze checkpoints and runtime lifecycle refactors

Pair callback entry/exit/error records with nested stacks and explicit turn registration labels. Add `-trace boundary|turn|all|off` and a separate checkpoint file. Intensive tracing covers central army/route native orders and bomber damage. Diagnostic failures cannot stop callbacks.

Reuse route trees across ticks with live access checks, spread hero visits per bot, bound scheduler backlog draining, reposition and dispose portal regions, cache oil supply lookup, maintain refinery registrations, stop completed range scans early, and prune removed Furbolg handles. Include generated-Lua regression checks and `tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md`. Build-only tooltip translation no longer adds a conflicting delegate signature to runtime metadata; the reference audit recognizes scoped local functions. Based on botified-dev 9e7b51fa (including both Harpy updates). These changes do not establish or claim to fix the reported freeze.

## 0.89.5 - Spread portal discovery across four scheduler slots

Keep the previous portal graph live while scanning owners in batches. Refresh live destinations and scripted routes after the final batch. Dump summaries show peak task work and the latest heartbeat entries.

## 0.89.4 - Turn errors

- Fix the round-one Eternal Palace error and the round-ten elite-choice error reported in the 0.89.3 dumps.

## 0.89.3 - Turn display and freeze diagnostics

- Update the countdown title directly when the minute advances. A failing scheduled callback is reported and other callbacks can still run that turn.
- Heartbeats and dumps include the current turn and latest system error. Heartbeat unit counts use the engine's group size.

## 0.89.2 - Twilight opening and invasion routes

- The Legion bot must capture the Argus control points and finish its Burning Citadel before its Argus quest unlocks the teleporters to Northrend and Alterac.

## 0.89.1 - restore map startup

- Store locked elite choices in a named type so the Lua runtime can initialize the map before registering commands and starting the turn clock.
- Pass the vassal to the seat-holder callback to avoid a CSharp.lua delegate type collision during initialization.

## 0.89.0 — version only

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.89.0 (Twilight's Hammer on P20; gen_ai_data lists the Twilight
Citadel).

## 0.88.0 — AiApi.Landmass

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.88.0.
- `AiApi.Landmass(x, y)`: the bot's landmass id of a point (Geography), for the fork's Kalimdor crossing (70 % of
  Kalimdor's CPs).

## 0.87.1 — version only

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.87.1. No bot change (`AI_AGENTS_CONTEXT.md`: the current build
section now summarises 0.72 - 0.87).

## 0.87.0 — a late sea route, the Exodar's ship, new dens

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.87.0.
- **East -> west over the islands from turn 30** (maintainer): a ferry Kul Tiras (Stormsong coast) <-> Kezan
  (`PortalLink` with `FromTurn` 30; `AiFerries` builds no edges before that turn and announces the route once it
  opens). With Stormwind <-> Kul Tiras and Kezan <-> Nazmir <-> Gadgetzan the armies cross between the Eastern Kingdoms
  and Kalimdor. `gen_lanes.py` reads the optional turn.
- The edge Silvermyst Island <-> Exodar Regalis is gone (the Exodar is in the void; its ship is a live waygate, read by
  `AiRoutes.CheckPortals` wherever it lands). Routes regenerated (Timbermaw Hold, the Exodar's interior).
- HQs: the Dark Iron's Throne of Thaurissan, the Furbolgs' Shrine of Ursoc; both in the production data.

## 0.86.0 — bot data for the Dark Iron and the Furbolgs

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.86.0.
- The Dark Iron: their copied halls as HQs, Dagran / Argelmach / Darkvire as heroes, their buildings in the production
  data. The Furbolgs: the Totem Lodge as HQ, Nafien; their units come by code.

## 0.85.0 — bot data for the Defias, Centaur and Harpies

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.85.0.
- Heroes registered for the three new factions; the Harpy Roost is the Harpies' HQ, their nests are production
  (`gen_ai_data.py`). The Defias and Centaur get units by code every turn (no production to manage).

## 0.84.0 — bot data for the naga

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.84.0.
- The naga of Nazjatar on a bot slot: temples registered as HQs (the emergency teleport's anchor), Lady Naz'jar /
  Azshara / Atoph as heroes, their buildings in the production data (`gen_ai_data.py`, `gen_build_data.py`).
- The dungeons' gates are closed until a fallback opens them, so their portal edges appear only then (live
  waygates).

## 0.83.0 — the void dungeons in the route graph

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.83.0.
- The 11 CPs of the void dungeons are route nodes, with walking edges inside each dungeon. The gates are portal edges
  as soon as they stand: Nazjatar, Shadowforge and the Deadmines at once, the Undercity when the Forsaken open it.
  The 0.82 fixed Undercity node is gone (its CP replaces it). Landmasses 21 `V` Nazjatar, 22 `W` Shadowforge, 23 `X`
  the Deadmines. The south-west squares (landmasses 8, 9, 11-17) are void now, so their cells are gone from the grid. Generated: `AiRoutes.g.cs` (179 CP + 82 area nodes), `SlBuildData.g.cs` (the CP types' footprints).

## 0.82.0 — the Undercity in the route graph

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.82.0.
- **The Undercity is a node** (TODO since 0.57.3): it moved into the north-west void (24p terrain). It has a fixed area
  node (`route_exceptions.txt`, `node @-27136,22600`), so `gen_routes.py` gives its ground to that node. Once "The
  Throne of Lordaeron" opens the gates, both waygates are portal edges, and bots walk in and out like through any
  waygate. Landmass 20 (`U`) in `Geography.Grid`. The area nodes are renumbered (generated). The regeneration also
  picked up the CP names and rock groups changed since 0.80.

## 0.81.0 — ferries, Argus and the Dark Portal back; heroes revived

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.81.0.
- **Ferries / Legion stuck on Argus** (maintainer, 0.80.0 dump: "ferries 8 links, boarded 0"; Legion "hold-nothing-
  reachable"): the bots' portal rebuild (every 30 s) died as soon as Dalaran stood ONE Way Gate ("3:04 TICK ERROR in
  route portals: attempt to index a nil value (local 'ref')"): WL 5's `Waygate.IsOperational` used a property pattern
  that CSharp.lua compiles without the null check. Everything after it was skipped for the rest of the game: no ferry
  edge (waygate edges 10 instead of ~31), no Legion teleporter edge (Argus cut off), no Dark Portal edge. Since 0.73.0.
  Fixed in `Waygate.cs`, and `AiPortals.AddStatic` now runs each part on its own (ferries first); a failing part is
  pinned once ("portal rebuild: <part> failed").
- **Heroes that are no legends** (maintainer: "Legion was not rebuilding its hero ... many factions"): the altar logic
  only knew WL's legends. The fork's heroes (Twilight, Kezan, Forsaken apothecaries, Dragonmaw, Zandalari, Ebon Blade,
  Ashtongue ...) were ordered again while alive or dead ("WC3 refused" up to 600 times) and never revived. Now
  `AiAltars` counts every hero unit the player owns (alive or dead) and revives dead non-legend heroes too; Sylvanas'
  three forms count as one hero (`AiApi.RegisterHeroFamily`).

## 0.80.0 — bot data for the new factions

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.80.0. One patch on 0.77.0 carries 0.78.0-0.80.0.
- The Ebon Blade's heroes and Acherus (its HQ) registered; Acherus in the production data (it revives them).
- The Dragonmaw Clan's and the Zandalari Empire's buildings in the bot's production / build data (`gen_ai_data.py`
  SL_BUILDINGS, `gen_build_data.py`); their HQs (the HQ teleport's anchor) and heroes registered (`SlBotSetup`).

## 0.79.0 — emergency HQ teleport

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.79.0. (0.78.0 was not applied by the maintainer: the patch on 0.77.0
carries both.)
- **Emergency HQ teleport** (`AiRecall`, maintainer): a bot's HQ (its registered headquarters -- the timelines' Hq
  types; else its essential capitals; else its biggest town hall) is damaged and more than 5 enemy-player units stand
  within 1500 of it -> the bot calls troops home: 1.5 x the attackers' food minus the defenders already there. Own
  units first (farther than 3000, not fighting, not at sea / on a mission; heroes too), then every ALLIED bot gives
  up to half of what it could send. 5 s warning (teleport effects on the units and the HQ, a minimap ping, a text to
  every player: "<faction> calls its troops home to defend <HQ> -- <allies> send help"), then they stand beside the HQ,
  attack-move onto it and stay out of the army logic (and the quest runner) for 45 s. Once per 3 min per bot -- as
  the defender and, separately, as a helper. Bots with perks only. `-recall on|off`; dump line "recall (0.79.0)";
  every call is pinned.
- Twilight's HQ for it: Grim Batol, until then the Great Hall they arrive with (`SlBotSetup`).
- Bot Sylvanas learns her skills now (`UZa1`-`UZa3` were missing from the hero skill table): `gen_ai_data.py`.
- Dark Lady's Command (`AZs6`) is cast like the other Inspire Madness spells (`spell_rules.txt`, min worth 4).

## 0.78.0 — gates really open; ferry check

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.78.0.
- **Bots open their gates now** (maintainer: "bots don't open gates, they lock themselves in"): 0.77.0 sent the
  orders 852156 / 852157 -- those are Unraven Form / Recharge, not the gates' Robo-Goblin morph -- so no gate ever
  opened. Now `OrderIds.ORDER_UNROBOGOBLIN` (852657; the closed gate is the morph's alternate form) and, as a fallback,
  `ORDER_ROBOGOBLIN` (852656). Checked every wave (15 s) instead of every 30 s.
- "Rebuilding of Ahn'Qiraj" is gone (see the map changelog), and with it its early-quest entry.
- **Ferries**: the code has not changed since 0.72.0, and the 0.72.0 dump showed them running (99 voyages in 35 min). The boats
  are invisible in fog. The first voyage of a game is now pinned ("ferries: first voyage ..."), so a dump shows
  whether they run. Possible blocker in 0.77.0: the Stormwind Harbour Gate stayed shut (gate orders above).

## 0.77.0 — gates stay; bots keep their gates open

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.77.0.
- **Gate removal off, not gone** (maintainer): since v26 the bot removed every gate unit (and gate doodad) on the map
  for everybody. The code stays, switched off: `AiGraph.RemoveGates = false` (in `AiConfig.cs`; `true` = the old
  removal again).
- **Bots open their own gates and keep them open** (`AiGates.KeepBotGatesOpen`, every 30 s): every gate on the map is
  listed once (preplaced + new ones); a closed gate that a bot owns gets its open order (the gates' Robo-Goblin-based
  morph). Gates of players and of Neutral Passive are left alone. Dump: "gates (0.77.0 ...)" in the portal section.
- Known: a player's CLOSED gate on a bot's route is not opened or attacked by the bot (not done yet).
- Bot data regenerated (Temple of the Moon trains as in WL 5.0.4).

## 0.76.0 — quest runner

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.76.0 (Skywall conquered not defeated, Gilneas = Stormwind's
fallback).
- **Quest runner** (`AiQuestRunner`, design of 2026-11-25): bots finish "bring a unit to a place" quests without one-off
  code. Every incomplete quest of a bot is read; an objective that implements `IObjectiveVisit` (legend reaches /
  stands in an area, a unit or hero (of a level) in an area -- six WL objective types) names the place and who may go.
  The unit is sent **only when every other objective of that quest is complete** (maintainer). It is kept out of the
  army (`AiState.MissionUnits`), walks the route graph (ferries, portals) and stops giving orders once inside the area.
  Released when done, failed, dead, below 35 % life, or slower than 2.5x its walking time + 90 s; each failure pauses
  the job (60 s, doubling), 4 failures = given up for the game; a dead legend is waited for. At most 2 jobs per bot.
  Quests with a hand-made hero visit (`AiConfig.HeroVisits`) or their own code (`AiConfig.QuestRunnerSkip`: Book of
  Medivh, Under the Burning Sky, Lord of the Firelands) are left alone. Dump: section "quest runner".
- Example and limit: Illidan's "Broken Isles" needs the Broken Isles' hostiles dead first -- the runner sends Illidan to
  the Tomb of Sargeras entrance once they are; it does not clear areas itself.
- Dalaran's quest rule "The Greymane Wall" removed (the quest is gone).

## 0.75.0 — version only

Map / content: `../ShatteredLegacies/CHANGELOG.md` 0.75.0 (bundle 4, Chinese, new texts). No bot change.

## 0.74.0 — heroes are revived again (altar), Cenarius' ghost for bots

Maintainer's notes on 0.73.0. Map / content side: `../ShatteredLegacies/CHANGELOG.md` 0.74.0.
- **0.73.0's instant free revive taken back** -- the revive time was never the problem, a revive that never came
  was. Bots revive at the altar again (WC3's revive time; free for bots with perks, `AiTech.FreeOrder`).
- **Why heroes were not revived** (`AiAltars.TrainHeroes`), two causes:
  - after each revive the next turn went to a NEW hero first; when the bot was saving gold for that new hero, the
    function returned before the revive at its end -- with one altar the dead hero never came back (autopilot).
    Dead heroes now come first, always.
  - an altar that is busy was skipped: altars that also train units or research (the Ashtongue's Temple of the
    Deathsworn / Temple of Karabor, capitals with a revive ability) were never idle, so they never revived. The
    order is now given anyway; WC3 queues it behind what the altar is doing (one hero job per altar at a time).
  - Food: WC3 needs free food for a revive too; a refused revive still reserves the food ("waiting for food").
- **Cenarius for bots like for players** (`AiConfig.BannedNewForms` empty): since v32 the bot removed Cenarius'
  ghost (E00H) when a bot owned it, so for bots Cenarius stayed dead after his first death. WL 5.0.4 (and this map
  for players) brings him back as the revivable ghost; bots now keep him too.
- Bot data regenerated: Farmers can build Dalaran's Way Gates (the builder does not pick them), Power Generator size,
  Siege Ancients' upgrade list.

## 0.73.0 — skills learned round robin, free instant revive, faster casters, Dalaran Way Gates

From the 0.72.0 playtest (dumps 5:00-35:00). Map / content side: `../ShatteredLegacies/CHANGELOG.md` 0.73.0.
- **Hero skills round robin** (`AiHeroSkills`): each free point goes to the learnable skill with the lowest level
  (ties: the old order, auras first), the attribute bonus last. Before, every point went to the first learnable
  skill -- the aura / passive was maxed before the first active spell was learned. The SPELLS section showed why
  casts stayed low: "not ready 5382" against 4145 checks -- the spell was mostly not learned yet.
- **Stale skill lists**: `AiData.g.cs` was not regenerated after the 0.72.0 kits -- Malfurion (Efur) and Cenarius
  (E00H) had their OLD skills in the list, so their new spells were never learned by bots. Regenerated (and the
  Heartwood Ancient's builders).
- **Every cast counted** (`AiCastLog`, dump SPELLS): "all casts by bot units" -- the engine's own casts of spells on
  stock bases, autocast and the bot's Channel spells, per bot and the top 40 abilities. The table above it still
  counts only the bot's own Channel casts, which is why 0.72.0 looked like "10 spells ever cast".
- **Free revive at once** (`AiAltars.FreeRevive`, bots with perks): a dead hero comes back 8 s after its death at a
  living altar of its owner -- no native altar revive (up to ~100 s at high levels; it also needed the altar idle).
  Not food: the native revive does not wait for food, but the bot's altar is busy training / reviving the next hero
  and the revive time grows with the hero level. `ReviveHero` fires no "finishes reviving" event, so the unit traits
  and the hero colour WL applies on that event are applied here. Dump: "free revives=".
- **Tech pool faster** (perks): casters' and units' researches unlock 2 + one per 2 min + one per CP captured (was
  1 + one per 5 min + one per 2 CPs) -- at 10:00 about 7 steps plus CPs instead of 3.
- **Dalaran's Way Gates for bots** (`AiPortals.AddDalaranGates`): while a pair is operational, a hidden marker on
  each gate is a pseudo-portal edge to the other, usable by the gates' owner and its allies; a new pair replaces the
  markers. Bots do not build the gates (yet). Dump: "Dalaran Way Gates" in the portal states line.
- Routes regenerated (`gen_routes.py`): the Darkspear Isles CP is gone from the Durotar start; n00K is the Tunnels of
  Ahn'Qiraj again.

## 0.72.0 — bot side of the WL 5.0.4 hero kits (includes 0.71.1)

0.71.1 was not applied on its own; this build contains it. Content: `../ShatteredLegacies/CHANGELOG.md` 0.72.0.
- **Spell rules for the ported kits** (`spell_rules.txt`, were `skip` -- "no effect in code"): Lunar Sanctuary, Tree
  of Renewal, Undying Grove (point, ally), Glaive Trap, Sunfire Barrage, Corruption Mine, Lord of the Forest (point,
  enemy), Watcher's Focus, Elune's Protection (no target, allies around), Light of the Goddess, Emerald Dream (hurt
  ally), Seed of Rebirth (enemy). Skipped: Spirits of the Forest (mana toggle), Root Tap, Mass Wind Walk. 47 spells
  in the table (35).
- **Order strings**: `gen_spells.py` also rejects a point Channel spell with a stock NO-target order (`tranquility`,
  `roar`, ...) and knows more unit-target orders (`frostarmor`, `innerfire`, `bloodlust`, `heal`, `rejuvenation`);
  changed Ncl6: Sunfire Barrage `firebolt` -> `shockwave`, Lunar Sanctuary `tranquility` -> `blizzard`, Lord of the
  Forest -> `earthquake`, Undying Grove -> `monsoon`, Elune's Protection `frostarmor` -> `thunderclap`.
- **Elite choices**: bots research Keepers of the Grove (RK01) at a Tree of Life / Ages / Eternity and Priestesses of
  the Moon (RV01) at an Auberdine / Sentinel Outpost / Enclave / Embassy (event researches) -- without them the
  elites stay at limit 0 for bots.
- `AiApi.RegisterDebugCommand` (the fork's `-testkit`), gated like the control commands.
- Autocast table regenerated (new units with autocast abilities).

## 0.71.1 — Legion leaves Argus again, home-first for Illidan, lighter spell checks

From the 0.71.0 playtest (16 bots, dumps 5:00 / 10:00 / 13:08). Worked: Ironforge completed The City of Invention
(Gnomeregan) at 7:31; Tauren escort ended at 3:37 (0.70.3: 4:26); Muradin's Stormbolt 12 casts, 0 refused; Halaa
and Shattrath were pushed 951 / 454 away by CreateUnit and moved back.
- **Legion stuck on Argus (since 0.69.0)**: 0.69.0 made the bot's Legion teleporter edges require
  `WaygateIsActive` and used `WaygateGetDestination`; the teleporters (n0BE) are dummies (base `ndmg`, no waygate
  ability), so the check was always false -- "Legion teleporters open (0 edges)", the Legion held on Argus from
  4:54 to 11:02. Back to 0.48.2: WL's landing points (Northrend 3587,20680 / Alterac 11000,6424) once the Argus
  quest is complete; `AiRoutes.PortalAllowed` exempts n0BE from the active check (hidden still closes it).
- **Home-first used the wrong home**: the capital's landmass (`BotDiag.HomeLm`); Illidan's capital stands in
  Outland, so the filter never ran for him (he left the Broken Isles at 6:50 and fell back to the Ashtongue at
  7:10). Now the landmass where the bot holds the most CPs.
- **Spell checks lighter**: 0.71.0 collected units and searched targets in every skirmish -- the spells task was
  ~3x 0.70.3's load at 10:00 (91k vs 30k units touched; 31 % of combat at 13:08). A caster is now only collected
  for when a READY spell needs that fight level (skirmish: self / ally / no-target; big fight: the rest).
- **Item-based spells off**: WC3 refused every order by ability id (Carnage 27, Storming Brew 6, Emergency Repairs
  6, Nature Vitality 3; 0 casts). The 17 rows are `skip`.
- **Autocast retries capped**: 4998 refused "on" orders by 13:08, 26 accepted -- 12 of them on the autopilot's human
  slot. Computer players seem to have autocast on already, so the order is refused. A row refused 3 times (~1 min)
  counts as done. Dump: "given up after 3 tries".

## 0.71.0 — autocast, wider spell use, quest creeps, opening home-first, Tauren vanguard

From the 0.70.3 playtest (16 bots): 111 casts by 15:00, but the big-fight gate turned down ~74 % of the checks,
Muradin's Stormbolt still 0 casts / 9 refused, autocast abilities never on (also under `-autopilot`), Illidan bots
left their island at ~6:00, Ironforge never went for the Gnomeregan creeps (quest expires turn 8), the Tauren army
trailed the caravan.
- **Autocast on** (`AiAutocast.cs`, table `AiAutocast.g.cs` from `gen_spells.py`): every autocast ability a bot
  (or autopilot) unit carries is switched on once -- Heal, Inner Fire ("Powered Up Ammunition"), Slow, Curse,
  Frost Armor, Abolish Magic, Raise Dead, searing / cold / poison / black arrows, Bloodlust, Faerie Fire,
  Replenish, Spell Steal, Web, Parasite, ... (103 abilities, custom ones by their base, on 187 unit types incl.
  stock defaults). WC3 then casts them itself: no decision of ours. Heroes once learned, research-gated abilities
  once researched (retried every 20 s). Not switched: toggles / forms, Mana Shield, repair, Unstable Concoction.
  Follows `-spells` (off = no autocast either). Dump SPELLS: "autocast" line.
- **Spells in more fights**: two fight levels (one count per map cell and bot, as before). Enemy-targeted unit /
  point spells need a big fight of **3+ enemy and 3+ friendly worth** (was 5 / 5; a hero is worth 3); self buffs,
  ally spells and no-target spells already in a **skirmish** (1+ enemy worth within 2000) -- they still check their
  own targets around the caster. Dump: "big fight / skirmish / no".
- **Refused order strings fixed in the data**: point / no-target Channel spells whose Ncl6 belongs to a stock
  UNIT-target spell got a point order (Muradin's Stormbolt, Wild Throw `shockwave`; Solar Judgement, Apocalypse
  `carrionswarm`; Ancestral Legion `breathoffire`; Spawn Tentacle `clusterrockets`; Inspire Madness x2, Voodoo Hex
  `stampede`). `gen_spells.py` now reports such a spell as a PROBLEM (and checks order clashes against stock unit
  defaults too). The 0.70.3 fallback (cast on the unit at the point) stays.
- **Item-based spells**: no-target unit abilities built on item abilities (base `AI..`, no order string) can have a
  row in `spell_rules.txt`; the bot orders them by their ability id. 17 rows: Storming Brew (self heal below 70 %),
  Archmage's / Wise Council heals, Divine Intervention, Fel Energy, Emergency Repairs, Nature Vitality, Rally, Call to
  the Hunt, Carnage, Summon Goliathon. Untested in the engine: a refusal shows per spell in SPELLS ("refused") and
  switches the spell off after 3.
- **Quest creeps** (`AiQuestCreeps.cs`): the planner asks the faction's open quests which creeps they want dead
  (`ObjectiveHostilesInAreaAreDead`, now exposes `Targets`) and treats those camps as priority route targets -- also
  outside the CPs the bot holds, plain distance x 0.6 instead of distance + 3000, strength check 1.0 food per creep
  level (other camps 1.5). Same planner, routes and blacklist; no kill state, no wake event. `-questcreeps on|off`;
  dump ROUTES "quest creeps" line.
- **Opening home-first** (`AiHomeFirst.cs`): turns 1-8, while the army stands on its home landmass and the planner
  has a target there, targets on other landmasses are dropped from that plan. A filter on the candidates only --
  routes, chains, gathering, defence, missions untouched, an army that already left is never pulled back; quest CPs
  and quest creeps exempt; no home target -> no filter. `-home on|off|ab|ab2` (slot bit 6); dump ROUTES "home-first".
- **A/B bits 5+ fixed**: `AiAb.Half` used `pid / 32` for bit 5 -- 0 for every slot, so `-spells ab` switched all bots
  on and `ab2` none (0.70.0-0.70.3). Bits 5+ are now the XOR of two low bits (5: 0+1, 6: 0+2, 7: 1+2).
- **Tauren vanguard**: the Long March tells the bot where the caravan goes next (`AiApi.SetEscortGoal`, called by
  `LongMarchCaravan.SetCurrentTarget`); the army is aimed up to 1000 ahead of the kodo along that line (600 / 300
  when the point is not walkable or on another cliff level) and clears the creeps before the kodos arrive. Without
  a goal: the 0.70.3 facing lead.

## 0.70.3 — spells refused as point orders, Tauren escort

From the 0.70.2 playtest (30 min, 16 bots): **spells work** -- 186 casts of 12 spells (Blink Strike 68, Mass Frost
Armor 38, Sunstrike 24, Mass Ensnare 19, Chain Mana Burn 17, Mass Banish 10, ...). Movement unharmed: TRACK counts
2 turnarounds with cause `cast` and 3 `re-chain` of ~9,500.
- **Point orders refused**: Muradin's Stormbolt and Solar Judgement were refused every time (0 casts / 6 refused,
  switched off and pinned). Both are point-target Channel spells with a stock UNIT-target order string
  (`thunderbolt`, `creepthunderbolt`); every point spell with a stock point order (`flamestrike`, `deathanddecay`,
  ...) works. A refused point order is now retried as the same cast on the unit at the chosen point (self spells:
  on the caster). Also covers Wild Throw, Apocalypse and Ancestral Legion (same order strings). Dump SPELLS: "point
  spells cast on the unit instead".
- **Escort aims ahead**: a moving escort (the Tauren caravan's kodo, 170/s) is aimed 500 ahead along its facing
  instead of where it stands -- the army trailed behind it between services. Dump LOAD: "escort orders aimed ahead".

## 0.70.2 — map version only

Fork fix: Tauren Tribes' Darkspear Champion asked for a removed Orcish Horde quest (see
`../ShatteredLegacies/CHANGELOG.md`). No bot change.

## 0.70.1 — fix: map init crashed (no control points, no scoreboard, nothing buildable)

- **Cause** (since 0.69.0): `AiMissions`' caravan escort was a `Func<unit>`. CSharp.lua caches delegate types for the
  reflection metadata in one tree keyed by their type arguments; `Action<unit>` / `Func<unit, bool>` (elsewhere in
  WL) had already made `(unit)` a bare node of that tree, so `Func<unit>` got that node -- no type name -- and the
  first access to `AiMissions` (registering the "sulfuron barracks" wave task) threw "invalid value (nil) at index 7
  in table for 'concat'". `AiSetup.Setup` aborted, and with it everything GameSetup runs after the bot.
  Reproduced and verified with the map's own CSharp.lua runtime (lua 5.3, the old signature fails in both build
  orders, the new one passes in all).
- **Fix**: the escort is a `Func<player, unit>` (owner in, unit to escort out): `AiApi.RegisterEscort`,
  `AiMissions`, and the Tauren Long March caravan's lambda (`_ =>`).
- **New check**: `tools/shattered-legacies/ai/delegate_check.py <war3map.lua>` lists delegate signatures that are a
  prefix of another (the crash pattern) and fails on new ones. Two older WL pairs (`Func<string>`/`Action<string>`,
  `Func<int>`/`Action<int>`) are listed as known: they load in a safe order today.

## 0.70.0 — bot spellcasting in big fights (playtest candidate)

- **Bots cast WL's Channel-based spells** (`AiSpells`). WC3's computer AI already casts spells built on stock
  abilities (by their base); Channel (`ANcl`) is a dummy it never casts, so heroes like Kael'thas, Arthas, Uther or
  Magatha never used their custom spells. The bot now orders them with the order string from the ability data.
- **Only in a big fight**: 5+ enemy and 5+ friendly worth within ~2000 of the caster (heroes count 3; structures
  do not count). One unit search per 1000-cell, kept 3 s and shared by every caster there -- a marching army is
  never touched.
- **No chasing**: unit-target spells only on targets already inside cast range (enemy: heroes first, then the
  weakest; ally heals only below 70 % life); point spells on the spot inside cast range that hits the most enemies
  (or allies) in the area, at least 3 worth; no-target spells when enough enemies (or allies) stand around the caster.
  Skill learned, cooldown ready, enough mana; never on a unit that is casting something else, moving, on a mission,
  at sea or doing the ritual.
- **Movement hooks** (`AiArmy`): a unit channelling a bot spell gets no army order (`Issue` skips it); a unit whose
  chain was replaced by a cast is re-chained by `ExitPass` once idle, instead of waiting for the 20-s heartbeat.
  `-spells off` = exactly the 0.68 movement.
- **Data**: `tools/shattered-legacies/ai/gen_spells.py` writes `AiSpells.g.cs` from the map data and the reviewed
  `spell_rules.txt` (one row per carried Channel ability: kind, enemy / ally / self, area). 35 of 69 carried Channel
  spells are cast; skipped: travel, quest, sacrifice (Death Pact, Dark Pact, Dark Ritual, Rend Soul), Ice Block
  (freezes friend and foe) and 13 spells with no code behind them. The generator also refuses a spell whose order
  string is shared with another ability of the same unit, changes with the level, or does not match its target type.
  Fork-only spells go to `ShatteredLegacies/Bot/SlAiSpells.g.cs` (none today) through `AiApi.AddSpellData`.
- **Measuring**: dump section SPELLS (casts per bot / spell, big-fight checks, refusals, re-chains, channel
  protection; A/B line); a spell refused 3x in a row is off for 120 s and pinned once. New turnaround causes in
  TRACK: `cast`, `re-chain`. `-spells on|off|ab|ab2` (slot bit 5), default on. Scheduler task `spells` (every
  0.25 s, at most 3 checks; heroes every 2 s, other casters every 5 s).

## 0.68.0 — hall and gate upgrades (playtest candidate)

Generate missing hall upgrade links from faction tier declarations and validate both links in each family. Preplaced Demon Gates now use their native menus, prerequisites and gold costs on ordinary production visits.

## 0.67.0 — bot playtest candidate

- Track native altar orders through start, finish and cancel. Alternate new recruitment and revival when both have work. Reserve food for eligible heroes and restore missing altars early.
- Fix upgrade lookups that could abort the builder tick in Lua. Let independent producers advance while other construction finishes. Train replacement workers at a hall.
- Prefer limited troops below their cap and balance living plus queued regular troops. Limit saving for scarce units to a short window.
- On losing a target, compare ordinary neutral CPs close in strategic score using the army's current route cost and a bounded penalty for turning back. Dump the two best routes when there is a choice.

## 0.66.0 — worker build menus, hall tiers and altar queues (playtest candidate)

- Build the local settlement from available worker commands and faction prerequisites. Cover support buildings and ordinary morphs before duplicating producers. Check footprint spacing, rally exits and shore access.
- Reserve delayed construction funds from army spending. Start legal hall tiers without capture credits. Replace timed direct revival with free native altar recruitment and revival.
- Remove the bot Legion starter grant. Stagger event-driven planning with round-robin service. Dump site probes and native build attempts.

## 0.65.2 — construction in crowded bases (playtest candidate)

- Search smaller lots starting at 256 units from the anchor. Prefer buildable terrain and let the native worker order test custom placements. Reuse each anchor's candidate list across worker menus in a planning pass.
- Two different workers can recover different HQ buildings concurrently. Reserve their sites and keep expansion planning serialized. Visit one bot per half-second and retry idle orders and rejected types sooner.
- Include the faction in start, completion and retry messages for comparison with the 0.65.1 dump.

## 0.65.1 — construction coverage/speed diagnostic fix (needs playtest)

- Do not treat neutral passive map units/structures (P25–P27) as enemies when deciding whether construction
  ground is safe. Neutral hostile creep camps now exclude only a 650-unit vicinity, versus the former blanket
  1500-unit radius; player-owned enemies retain the broader safety distance.
- Native WC3 peon-flagged units can act as builders even without a faction Builder category.
- Visit a bot every ~16 instead of ~32 seconds in a 16-bot game; plan every 25 instead of 60 seconds.
  Pending orders are checked for abandoned idle workers and time out in 120 instead of 180 seconds; failed
  projects retry faster. Still only one project per bot.
- Throttled per-faction `builder: <name> idle:` lines explain no workers, missing producers, rejected orders,
  unsuitable anchors/sites, satisfied production and blocked forward expansion.
- Based on the 0.65.0 5-, 10- and 12-minute dumps. No compilation/in-game verification of this fix yet.

## 0.65.0 — worker construction candidate (requires map build and playtest)

- Added `AiBuilder` / `AiBuildSites` in `Ai/`: per-bot worker orders, native construct-start/finish/cancel
  lifecycle, retries, worker training, producer/altar/HQ recovery, and original-HQ / owned-or-allied CP / worker
  fallback. A real worker builds; routine magic starter structures are no longer generated.
- 10 owned CPs allow two total bases; 20+ allow three total (cap three including HQ). Allied CPs may anchor a
  safe forward base about two walking edges behind the front; each gets two troop producers total.
- `AiApi.GiveStarterProduction` signals the builder rather than spawning buildings. The scripted Legion Argus
  base remains temporarily, without deleting Herald workers. `AiScheduler` runs the worker construction task.
- Documentation roadmap updated. Debug access **unchanged** (1.0 release gate). Native worker build menus,
  delayed resource charging and map/pathing edge cases require testing: `BUILDING_DESIGN.md`.

## 0.64.0
No bot logic change. Fork data: the Ashtongue's purified sites train (`SL_BUILDINGS`); their heroes are also registered
under "Karabor" (the faction's name after its final goal).

## 0.63.2
No bot change.

## 0.63.1
No bot change.

## 0.63.0
No bot logic change. Fork data: the Ashtongue's temples in `SL_BUILDINGS`, their heroes (Akama, Xi'ri) registered.
The Ashtongue's mechanics (Purify, the conquest rule, the income) run by code -- bots need nothing.

## 0.62.0
No bot logic change. Fork data regenerated (`gen_ai_data.py`: the Oil Tanker renamed).

## 0.61.0
No bot logic change. Fork data regenerated (`gen_ai_data.py`): the Kezan copies of 0.61, the refugee units of the
slave camps (one per slot). The Enterprise's autocasts (Refine Oil, Detonate) are switched on by the fork's code, so
bots use them without knowing them.

## 0.60.0
No bot logic change. Fork data (`gen_ai_data.py`): workers are recognised by `peon` in their type too (the Forsaken
Acolyte was in the train lists); the Refugee Slave Camps in `SL_BUILDINGS` (a bot ruling a goblin town buys refugees).
TODO: bots that build with their workers, the food cap while the HQ is under siege (maintainer's proposals).

## 0.59.0
- **`AiApi.GiveStarterProduction(player)`**: a faction that arrives on a bot mid-game (a fork's fallback, a split)
  gets the starter production of the game start -- one of each production building of its faction it lacks, around
  its base (town hall, else any structure; not the slot's start location, which belonged to the faction it replaced),
  and an altar if it has none. `AiMissions.PlaceProduction(p, arriving)` is the game-start pass for one bot (0.39.2),
  split out. Bots never construct: a successor without a preplaced barracks trained nothing (Sunfury on P11, 0.57.3).
- Fork data: the Kezan Enterprise's Trading Center in `SL_BUILDINGS` (it trains the traders).

## 0.58.0
No bot logic change. Fork data only: the Kezan Enterprise's buildings in `SL_BUILDINGS` (`gen_ai_data.py`, now the
24p goblin copies) and its heroes (Gallywix, Gazlowe, Noggenfogger) through `AiApi.RegisterHeroes`.

## 0.57.4
No bot change.

## 0.57.3
- Quest timing: a starting quest without a deadline is completed only for factions of the game start; a deadline
  quest only if its deadline lies after the faction's arrival -- a later faction's starting quest is a real goal
  (WL's Scarlet Crusade got "A Once Great People" for free).

## 0.57.2
- **Quest timing for bots, one rule** (`QuestAutoComplete`): a bot faction's quest is completed for it in the last
  30 seconds of a turn, if the bot has not done it itself -- a quest with a deadline (WL's `ObjectiveExpire`, read
  from the objective, no title list) in the turn before the deadline; the faction's starting quest without a deadline
  in its first full turn. A faction that arrives mid-game counts from its arrival. Replaces the 120 s starting-quest
  timer and the title list `AiConfig.EarlyQuests` (kept as a fallback for deadlines that are not an
  `ObjectiveExpire`). Needs two read-only additions in WL: `GameTimeManager.TurnTimeRemaining`,
  `ObjectiveExpire.ExpirationTurn` -- part of the bot's WL pull request.

## 0.57.1
- **`AiApi.ReserveSlot(id)`**: a computer slot of the lobby stays without a bot until `AiApi.TakeOver` (a fork's
  free slot for a faction that arrives later).
- **Late factions**: when a faction registers mid-game on a computer slot, its starting quest is completed (as at
  the start) and the early-quest list is rebuilt to include its deadline quests.

## 0.57.0
No bot change.

## 0.56.1
No bot change.

## 0.56.0
No bot logic change (the Forsaken's three Sylvanas heroes registered through `AiApi.RegisterHeroes`).

## 0.55.1
No bot change.

## 0.55.0
No bot logic change. Generated data: the Forsaken buildings in `ShatteredLegacies/Bot/SlAiData.g.cs`
(`gen_ai_data.py` `SL_BUILDINGS`).

## 0.54.1
No bot change (the map's version moved for a fork fix).

## 0.54.0
- **`AiApi.TakeOver(player)`**: the bot takes over a player mid-game with the full bot treatment (the same as for a
  leaving human). For forks that hand a faction to a free slot (Shattered Legacies: the Forsaken betrayal).

## 0.53.0
No bot change (the map's version moved for the fork's turning-point core). `AiApi.ExcludeFromBotPicks` is no longer
used by this fork (Sunfury left the Illidari pick) but stays for other forks.

## After 0.52.0 (docs only)
- `AI_AGENTS_CONTEXT.md`: state of the work updated for 0.52.0 (no bot logic changed since 0.51.1).

## 0.52.0
Structure only: the bot holds no fork content any more. Version v0.52.0.
- **`AiApi.SetMapTitle`**: the title `-version` shows was a fixed fork text in `AiDebug`; default now "Warcraft
  Legacies", the fork sets its own.
- **Faction picks: one rule for every dialog** (`AiChoices`): a bot picks at random among the factions not excluded
  through the new **`AiApi.ExcludeFromBotPicks`**; a dialog with one allowed faction takes it without a roll. Before:
  random only when Warsong / Gilneas / The Exodar was among the choices, the Illidari / Sunfury dialog left to WL's
  24-s timeout (option 1). Same picks as before in this map (the fork excludes Sunfury); the one difference: a bot
  Illidari slot now gets the Illidari after 4 s like the other dialogs, not after 24 s.
- **Tools moved** to `tools/shattered-legacies/ai/` (development aids of this repository, not part of a WL pull
  request); paths in comments, generated headers and docs updated. `gen_ai_data.py` writes the fork's data to
  `ShatteredLegacies/Bot/SlAiData.g.cs` (same data).
- **Docs**: `README.md`, `AI_AGENTS_CONTEXT.md`, `TODO.md`, `CONCEPTS.md`, `WORKAROUNDS.md` describe the bot only;
  the repository-level way of working (clone, delivery, versions, releasing, map name) moved to
  `../ShatteredLegacies/AI_AGENTS_CONTEXT.md` and `../ShatteredLegacies/README.md`.

## 0.51.1
End of phase 1 (maintainer: ready for the restructure). Version v0.51.1.
- **The bot ritual cannot be stopped** (maintainer): the hero's invulnerability is set again every second (other code
  may reset it), and a hero pushed off its spot is put back instead of cancelling. Only a removed hero, losing the Book
  or changing owner ends it.
- **Docs for the handover**: `AI_AGENTS_CONTEXT.md` -- state rewritten (phase 1 done, phase 2 next) and a new section
  "Movement: hard-learned facts"; `README.md` "How the bots move" rewritten for 0.51 and "Already tried" extended;
  `TODO.md` -- open problems for phase 2/3, the superseded per-build playtest checklists and old result write-ups
  removed (history stays in `CHANGELOG.md` / `MEASUREMENTS.md`), still-open items kept ("Phase 3 candidates").

## 0.51.0
From the 0.50.1 game (maintainer gave a bot the Book; ferries look good). Version v0.51.0.
- **The bot performs the Legion ritual itself** (maintainer's choice): every cast order was refused in 0.50.0 / 0.50.1
  ("volcano" and "deathanddecay"; Scourge and Legion heroes, also Tichondrius with the maintainer's Book). Same
  requirements as WL's spell: a bot Legion / Scourge hero with the Book in its inventory, the Legion exists (R04T),
  not inside an instance, 410 mana (spent; raised for a bot hero that has less). The hero channels on its spot for
  180 s: hold position, channel animation, invulnerable, a rain of fire without damage (radius 750), a timer for
  everyone at the top ("Legion Summon (bot channelling)"), a minimap ping and a message. Moving off the spot, dying,
  losing the Book or changing owner cancels it (retry after 30 s). At the end the bot completes WL's "Under the
  Burning Sky" (WL's whole reward) and moves WL's Demon Portal from (0,0) -- a completion without a caster -- to the
  ritual spot, Antoran's portal pointed at it. Runs in its own 1-s task ("legion ritual"). Dump LOAD: "legion ritual
  (0.51, bot ritual)". A human hero uses WL's real spell as always.
- **Ferry boats at 150** (maintainer asked for half of 200; WC3 clamps move speeds to the map's minimum, 150 by
  default -- the map does not change it).

## 0.50.1
From the 0.50.0 game (maintainer: Dark Portal works, ferries work, "enter boat" good). Version v0.50.1.
- **Legion ritual order fixed**: the Book carrier (Arthas) stood without casting -- "volcano" (A00J's order string
  in the object data) was refused 4 times. A00J is based on Death and Decay, and WC3 uses a changed order string only
  for Channel-based abilities, so the bot now orders "deathanddecay" first (never for a hero with a real Death and
  Decay, i.e. Kel'Thuzad), then "volcano". After 3 refused orders the hero goes back to the army for 60 s instead of
  standing frozen.
- **Ferry boat**: owned by the bot (shows on the minimap; was Neutral Extra + Locust), sails with move orders from
  lane point to lane point (smooth; 0.50.0 jumped every 0.25 s and stuttered), half the speed (200), removed at the
  landing (timed life as a safety net), kept out of the bot's army logic. A stuck boat is put on its next point
  after 4 s.
- **Missions travel by route**: hero visits, stranded heroes and the Ragnaros hero walk along the route graph (chains)
  instead of one plain move order, so they take ferries and portals (`AiRoutes.MoveVia`). Maiev ("Vault of the
  Wardens") stood at the coast in 0.50.0 -- a plain move cannot cross the sea since the AI ship waygates are gone.
- Dump: "route checks refused (enemy pier)" (was "entries refused" -- it counts route checks, not units).
- Found (0.48.5 game, 38-min dump): the Dark Portal waygates belong to whoever holds WL's "Dark Portal Aura Control
  Nexus"; the Outland bots crossed at 31:35, right after Stormwind took it. Since 0.50 the owner does not matter.

## 0.50.0
Portal rework, part 2 (maintainer: playtest once all problem portals are done). Version v0.50.0.
- **Ferries replace the 8 AI ship waygates** (`AiFerries`, design `CONCEPTS.md` 7). No visible bot waygates any more.
  Each harbour pier is a hidden pseudo-portal gate with a one-way edge to the other pier (cost = walk + sailing +
  boarding time). A bot unit with a ticket that reaches the pier boards: hidden, paused, out of the army logic and
  hero care. The boat of that direction and player leaves 12 s after its first passenger: a transport-ship model in
  the bot's team colour (Neutral Extra, Locust, invulnerable) that sails a lane over water at 400/s; the passengers
  land beside the far pier and get the rest of their way at once. A pier is no entry while an enemy holds its CP.
  `-ferry on|off` (off = instant crossing). Dump LOAD: "ferries" line.
- **Sea lanes generated from the map** (`tools/ai/gen_lanes.py` -> `AiLanes.g.cs`): A* over 128-unit water cells,
  smoothed; all 8 lanes found (1,700-5,700 long; Tol Barad needed the narrow-channel fallback).
- **Dark Portal fixed** (0.48.5 game: Fel Horde 119 units and Illidan 63 held in Outland for 10 min, Stormwind /
  Ironforge waited at the rocks). Its six waygates (Neutral Hostile at 5:00) belonged to a player from ~10:00 on, and
  since 0.48 a player-owned waygate was an edge only for the owner and allies -- here neither side. Offline replay of
  the planner with the game's data: 36 EK targets for the Fel Horde and 16 Outland targets for Stormwind, all through
  the portal. Now only the Deeprun Tram, the Legion Teleporters and the exterior Demon Portal are owner-only; every
  other waygate is open to all bots. The dump lists every waygate with its owner (to find who takes them).
- **Book of Medivh without level 12 for bots** (maintainer): the Scourge's visit sends any hero once only the hero
  objective is open; a bot Legion / Scourge hero at the pedestal then completes the bot's own Book quest and gets the
  Book (`AiRitual`). WL's objective is unchanged -- humans still need level 12.
- **Book pedestal where WL put it**: Dalaran or Gilneas (whichever faction is in the game) -- the visits went to
  Dalaran only.
- `MEASUREMENTS.md`: the 0.48.5 multiplayer game.

## 0.49.0
Portal rework, part 1: the Legion (maintainer's spec). Version v0.49.0.
- **The Book of Medivh is the only way to summon the Legion**, as in WL: a hero carrying the Book casts WL's ritual
  ("Summon the Burning Legion", A00J, 180-s channel) and WL's quest "Under the Burning Sky" opens the Demon Portal
  where the hero stands. New `AiRitual`: a bot hero (real bot or test autopilot) of the Legion or the Scourge with
  the Book casts at once, kept out of army orders until the summon is done; mana raised to 410 if short (bot perk).
  The Scourge now also sends a level-12 hero to the Book's pedestal (`AiConfig.HeroVisits`); Kel'Thuzad's own copy
  of the ritual is not used.
- **Invulnerable only while channelling**: a bot Legion / Scourge hero channelling the ritual is invulnerable from the
  channel's start to its end (or interruption), then back to its previous state. WL's spell immunity stays as it is.
- **Removed**: the summon when the Scourge takes the Sunwell (Quel'thalas losing the Sunwell no longer summons the
  Legion); the forced quest completion when the Legion's Book quest was done; the `-legion` command; the bot Legion's
  army teleported to Felwood at the summon; WL's Demon Portal moved from (0,0) to Quel'Danas (FixDemonPortal and its
  15-s task); the unused Argus <-> Northrend / Felwood bot waygate links and their coordinates. After a summon the bot
  only checks WL's portal pair (logs it, activates it if needed).
- **Tomb of Sargeras <-> Argus, both ways** (bot pseudo-portal, hidden markers): open for good when the Legion is
  summoned or when any player holds the Tomb of Sargeras CP (n00J). The Argus end stands beside WL's interior Demon
  Portal (n03C, Antoran); landings 400 from each entry, all on open ground (`tools/ai/map_query.py`). With it open,
  every faction may target Argus (before: only after the summon).
- Dump LOAD: "legion ritual" line (state, hero, orders, channels).

## 0.48.5
From the 0.48.4 game (15 min, Ahn'Qiraj on autopilot; maintainer: "improved a lot", no back and forth seen). Version
v0.48.5.
- **Sleeping creeps are woken** (`AiWake`, `-wake on|off`, default on): at night creeps sleep and units never attack a
  sleeping unit on their own -- the Scourge's 85 units stood at a Mammut camp in Borean Tundra from 6:06 to 10:06
  (screenshot at En'Kilah). Once 3 units of the bot's army (the theatre being serviced) stand within 900 of its target
  (route target or kill target), every sleeping Neutral Hostile unit within 900 is woken (`UnitWakeUp`). No orders:
  movement is unchanged. Dump (LOAD): "wake ... sleeping creeps woken"; event log: "woke N sleeping creep(s)".
- **Unit budget 30 + 5 per CP** (was 30 + 7; maintainer: stutter, e.g. the dwarves at turn 15). 0.48.4 had 3852 units
  at 15 min (0.48.2: 3536) although the bots gave fewer orders (22,965 vs 25,178). Test other values in game with
  `-cap 30 <n>`.
- Guard positions: removed once per unit (0.48.4 called the native for every army unit on every service).
- `MEASUREMENTS.md`: the 0.48.4 game. Back and forth: engine walks 4.5 % -> 1.0 % of all walks (first 10 min), followed
  Druid units end 11,000-19,000 from their spawn (0.48.3: < 80); re-plan switches 14 of 252 route changes (commit
  blocked 4). Order-latency windows look worse, but the probe samples IDLE units -- without guard positions those are
  units standing in crowds at targets, so the windows are not comparable with 0.48.3 and older.

## 0.48.4
From the 0.48.3 measurement game (8.5 min, Druids followed). Version v0.48.4. Two behaviour changes, each with a switch.
- **Guard positions removed for all bots** (`-guard on`, was off since 0.46.3). The unit trail found the back and
  forth: a bot unit that runs out of orders (end of its chain, or dropped from the attack group at a target change)
  walks back to the spot where it was TRAINED 15-25 s later -- the engine's guard position. It walks with an attack
  order, so the bot sees it as busy and never re-orders it. Every followed Druid unit walked 28,000-52,000 and stood
  within 80 of its spawn point at 8:25; "engine" turnarounds were 38 % of all (1,747 of 4,600 in 8 min, all bots).
  0.46 judged the removal by order counts (3-10 x idle-away orders) -- those orders are the bot sending the units to
  the target / the staging point instead of the engine sending them home. Now also applied on every service to each
  army unit (revived heroes, units the enter trigger missed).
- **Commit on re-plan** (`-commit on|off|ab|ab2`, default on): the 30-s re-plan keeps the current, still valid target
  when the new best one is farther from the attack group on foot. Druids: 1500 before Northern Ashenvale the re-plan
  chose Felwood (cheaper from the territory), the group turned north, then walked back to Northern Ashenvale. Dump:
  "commit ... re-plan switches blocked" per bot.
- Event log: route target changes say why -- `[route-neutral:gone]` (the old target was taken / died / became
  unreachable), `:switch` (re-plan found a better one), `:first`. The angle (` | army @x,y ... at Ndeg`) is now
  measured from the attack group's centre (0.48.3: the whole army's, incl. units at home).
- `tools/ai/back_forth.py`: changes by why; turn-backs split by gone / switch.
- `MEASUREMENTS.md`: the 0.48.3 game.

## 0.48.3
Measurement build for the back-and-forth movement (`TODO.md` "Open problems" 1). **No behaviour change.** Version v0.48.3.
- **Turnarounds** (`AiTrack`, all bots): every army unit is sampled on its bot's service; two walks of >= 300 in a
  row that differ by more than 120 deg = a turnaround, attributed to the last bot order since the first walk began
  (change, rest, idle-away, refill, advance, exit, defend, whole, def-rest, portal, hero) or "engine" (no bot order:
  chases, creep leash, rally points, crowding). Dump section TURNAROUNDS: per bot and per 5-min phase; plus group
  swaps (units dropped from the attack group while still walking at a target change, and how many were later sent
  back to the staging point) and rest orders that point backwards.
- **Unit trail** (`-track <pid>|off`, default P11 Druids; `-track` alone lists and pings the followed units): up to 8
  units of one bot followed from the building that trained them (4 slots may adopt existing units at the start). Every
  bot order (kind, destination, distance of the destination from the unit's spawn point, BACK when it points against
  its current walk, the bot's reason and target), turnaround, teleport, drop from the group and death is a line; one
  position line per service. Dump section TRAIL, ~700 lines (with `-autodump` nothing is lost).
- Event log: every target change carries where the army stood and the angle between old and new target
  (` | army @x,y new 4100 old 3200 at 160deg`).
- `AiArmy.Issue` takes the order kind; hooks in `AiStats` (trained), `AiPortals` (rest of the chain after a
  teleport), `AiHeroCare` (stranded heroes).
- Tools: `tools/ai/back_forth.py` stitches one game's dumps (event log + trail): target turn-backs by cause and phase,
  defence ping-pong, followed units, `--unit U3` = one unit's whole trail, `--bot 11` = one bot's changes.
  `dump_summary.py` adds the turnaround totals.
- `MEASUREMENTS.md`: the 0.48.2 game (5 dumps), with the first back-and-forth numbers.

## 0.48.2
From the 0.48.1 game (25 min; "felt mostly good", tram worked). Version v0.48.2. Handover build for a new chat.
- **Legion Teleporters as pseudo-portals** (maintainer: no spell casts): once the Legion's "Argus" quest is complete,
  each WL teleporter building is a one-way pseudo-portal -- the one near 22939,-29345 to Northrend (3587,20680), the
  other to Alterac (11000,6424), for the Legion and its allies. The 0.48.1 spell casts are removed (the Legion never
  left Argus that way).
- **Main-front switches need 60 s**: "twice the food elsewhere" must hold 60 s before the main theatre moves (0.48.1:
  "main moved" 47 times in 25 min -- armies walking through portals shift the food for a moment).
- **Sticky wait point**: an army waiting at closed rocks keeps its wait point while it stays blocked (0.48.1: the North
  Alliance patrolled between two rock edges at Tirisfal).
- **Unit budget 30 + 7 per CP** (was 40 + 8; maintainer: a bit laggy).
- Dump: portal states and empty-plan reasons on their own lines -- the dump cuts long lines (both were lost in 0.48.1).
- Docs: `AI_AGENTS_CONTEXT.md` state rewritten for a new chat; `TODO.md` "Open problems" (back and forth first).

## 0.48.1
From the 0.48.0 game (25 min). Version v0.48.1.
- **Hold where the army stands**: when the planner finds nothing, the army holds at its own position. 0.48.0 held at
  the bot's BASE -- armies walked back to their production buildings every time a plan came back empty ("a->b->c->d,
  then back"; empty plans: 264 in 25 min).
- **The main theatre moves only after ~30 s of empty plans** (4 services in a row). 0.48.0 moved it on every single
  empty plan: "main moved" 36 times in 25 min, armies walking between fronts.
- **WL's Legion Teleporters are cast**: Argus is left through a SPELL of the teleporter buildings ("Portal to Alterac"
  / "Portal to Northrend", once each after the Legion's "Argus" quest), which opens a temporary Legion-owned
  slipstream portal. A bot Legion casts when it has 40 food of army on Argus -- Alterac first, Northrend next; the
  portal is read like every player-owned waygate. 0.48.0 had no caster: the Legion never left Argus. Dump: "Legion
  teleporters: ..." in the pseudo-portals line, PINNED on a cast.
- Dump: empty plans split by reason ("no candidate" / "none reachable from the group").

## 0.48.0
Portals aligned with WL (part 1 -- ferries and the Book of Medivh follow), "nothing reachable" fixed, theatre
tuning. From the 0.47.0 game (18 min: back and forth much reduced). Version v0.48.0.
- **Player-owned waygates are portal edges for their owner and allies**: the route graph reads the waygates of ALL
  players (was: neutral ones only). WL's Deeprun Tram (Ironforge / Stormwind after the tram research) and WL's
  Legion Teleporters (Argus -> Northrend landing / Alterac landing, after the Legion's "Argus" quest; one-way, like
  for humans) are used now -- found by the building, so a moved building keeps working, and the edge closes when it
  dies or is deactivated.
- **No visible bot waygates for Argus and the rift**: the bot's Argus <-> Northrend / Felwood waygates are gone.
  Tomb of Sargeras -> Argus is a ONE-WAY bot-only pseudo-portal, closed until the Tomb is open (gate "tomb"). The Old
  Gods rift is a bot-only pseudo-portal both ways (gate "oldgods"); WL's preplaced portal in the Twilight Highlands is
  no longer removed. Hidden inactive markers serve as their gates (no human can use them, nothing shows). The ship
  waygates stay until the ferries.
- **Nothing reachable -> wait in front of the rocks**: when the planner finds no target, the army waits at the own
  end of the nearest closed rock edge that separates its land from another (Northrend rocks, whirlpools, Thandol) --
  maintainer's rule; else it holds. The old pickers (old graph, nearest objective) no longer run while the route
  planner is on: they ignored rocks and sent the North Alliance to the Brill coast towards Northrend (0.47.0).
- **Theatres**: a second front opens at max(40 food, 25 % of the army) and stays down to max(20, 10 %) (0.47.0: 30
  / 15 split strong armies early -- Scourge, Legion and the Old Gods were weaker). The dump lists one line per bot.

## 0.47.0
**Theatres and "only forward"** (maintainer: "not going forward" is the main problem). Includes 0.46.4 (not played).
Version v0.47.0.
- **Theatres** (`AiTheatres.cs`, design `CONCEPTS.md` 6): a theatre is a walking component of the route graph (live
  rock state, no portals) -- Kalimdor, the Eastern Kingdoms (+ Northrend after its rocks), Outland, island groups.
  Up to 3 per bot, each with its own target, route, staging point, attack group and defence -- the same planner and
  army code with its own STATE SLOT (slot = player + 24 x theatre; `AiTheatres.S(pid)`). A land becomes a theatre at
  30 food of army and stays one down to 15; the main theatre follows the biggest army (switch at 2x); units on land
  without a theatre belong to the main one. The main theatre does not target lands with their own theatre; a
  secondary theatre targets only its own land and uses no portals. When the main theatre's land has no target left,
  the main theatre moves to the bot's next front (the old land is "done" for 3 min) and its units follow.
- **Only forward -- targets**: a target's score adds half the walk from where the army stands to the territory
  distance. Before, any point of a long border could win, so the army turned back whenever its target fell (North
  Alliance between its own CPs, Kul Tiras east-west, Druids back from the Broken Isles).
- **Only forward -- defence**: a CP more than 6000 behind the attack group is defended by the units not in the group
  (staging rest, new units); the group keeps its front. Defences are per theatre: a theatre defends only its land.
- Regroup counts only for the main theatre. Order throttle per theatre.
- `AiStyleCheck.cs` removed -- the in-game check passed ("OK, 300 instance fields"): state in objects works with
  CSharp.lua (phase 2 can use it).
- Dump: "theatres (0.47; opened, closed, main moved): P.. main <land> <food> | T2 <land> <food> -> <target>",
  "secondary-theatre plans", "defended by the rest (group kept its front)".

## 0.46.4
From the 0.46.3 game (15 min, maintainer). Version v0.46.4. Note: the 0.46.3 on GitHub is the FIRST 0.46.3 delivery
(without the regroup fix below) -- both deliveries had the same version number.
- **Regroup in units by game phase** (maintainer): resume at 10 units before 15 min, 15 until 45 min, 40 later;
  regroup below half of that, and only after the army had reached the resume size once. 0.46.3 (GitHub) still held 11
  bots at 0:00 -- they attacked between 3:21 and 7:03.
- **Defence does not pull units across the sea**: a defence order skips units on another landmass than the defended
  CP -- they keep fighting where they are. 0.46.3: the Druids' whole army came back from the Broken Isles twice for
  a few enemy units in Ashenvale. Dump: "defence kept away (other landmass)". A first step towards theatres (0.47).
- **Only forward -- creep camps and leftovers measured from the army**: their score is at least the straight line
  from where the army stands (was: the distance from the territory only, so a camp at home looked cheap while the
  army fought far ahead).

## 0.46.3
From the 0.46.2 game (81 min, A/B per game phase). Version v0.46.3.
- **A/B results applied** (`dump_summary.py` "A/B per game phase", 16 phases of 5 min):
  - guard positions: removal OFF -- the half without guard positions issued 3-10 x the idle-away orders and more rest
    orders in every phase, in both splits (0.46.1 ab, 0.46.2 ab2): units stay where a chase ended and the bot sends
    them back; the engine did that for free.
  - spread points: OFF -- more stalled units from 50 min on (17-24 % vs 3-13 %).
  - gather points: OFF -- no difference in any phase.
  - regroup: stays ab (entered rarely; no verdict yet).
- **Route graph corrections** (maintainer's map review, `route_exceptions.txt` + generator):
  - **Removable rocks are read from WL's code**: every destructable type WL puts into a `RockGroup` (LTrc; B013
    "Whirlpool Blockers", removed 2 turns after the Scourge's Plague) closes its edges until WL removes it; the bot's
    runtime check counts each group's own type. The whirlpools were trees before (OldId LTrc, 'T' as 2nd letter).
    Other LTrc-based blockades nobody removes (B008 Ashenvale tree blockade, B01L outside-Kalimdor/Northrend blockade)
    are walls; B000 has no pathing. 12 rock groups (was 9). B01L closes Loch Modan - Searing Gorge and Alterac -
    Andorhal (check in game); no CP lost its connection.
  - **Tirisfal - Howling Fjords channel**: a fixed node in the shallow water; Tirisfal <-> channel and channel <->
    Howling Fjords are rock edges (whirlpools) -- Lordaeron units gathered on the Brill coast while the channel was
    blocked (0.46.2).
  - Teldrassil only to the area node west of it (-> Auberdine); Ruins of Ahn'Qiraj no longer to the Tunnels' node
    (exit 216 -> 222 only); Barrens: a fixed hub at the corridor's south entrance (-13220,-8800), Southern Barrens at
    the other end; no hub link through the cliffs east (the "Dire Maul -> Ratchet" route).
  - `route_exceptions.txt` gains `node @x,y` (fixed area node) and `add A | B`.
- **Regroup fixed**: only an army that had once reached the "attack again" size can regroup. 0.46.2 regrouped every
  bot of its half at 0:03 (army 0 < 20 food): they stood until 40-50 food (Fel Horde attacked at 7:18, Gilneas not
  by 7:36; the maintainer's autopilot units were held back) -- the 0.46.2 regroup A/B was void.
- **Finish off beaten factions**: targets of a faction with at most 3 CPs count half their distance (dynamic, no
  lists). 0.46.2: Druids, Frostwolf, Exodar, Stormwind kept a few CPs for 50+ min. Dump: "finish-off scores".
- **The Scarlet Crusade**: condition is now "Arthas has joined the Scourge" (the Scourge's Arthas legend exists) --
  maintainer; Stratholme's fall comes before that anyway.

## 0.46.2
From the 0.46.1 game (44 min, maintainer as Lordaeron on autopilot). Version v0.46.2.
- **WL's control points restored** (maintainer): the 19 CPs the fork added are gone from the map data -- 13 Shattered
  Legacies CPs (`n1A0`-`n1B2`, 10 gold) and the bot's 6 workaround CPs W1-W4 (`n0SA`, `n0TD`, `n0RF`, `n0JS`,
  `n0SP`, `n0NX`, 1 gold) -- and the four 100-gold CPs (Ny'alotha, Vortex Pinnacle, Temple of Ahn'Qiraj, Icecrown
  Citadel) have WL's income markers again (`A0NS` / `A0NT`; `A1HG` / `B1HG` / `A0ZG` / `B0ZG` deleted). Preplaced
  units and `ControlPointSetup.cs` are byte-identical to upstream WL 4.8.2 again. The route graph regenerated: 168 CPs
  + 72 area nodes (the generator puts area nodes where the CPs stood -- bot data in `Ai/`, no effect on gameplay);
  no connection between the remaining CPs lost. Gul'dan's Legacy visit no longer needs Broken Shore (`n1A6`).
- **Route graph: pathing blockers and custom doodads** (`gen_routes.py`): WC3's invisible pathing blockers (YTpb /
  YTlb 64 x 64, YTpc / Ytlc 128 x 128 -- sizes from their 64 / 128 spacing on the map) were sized as trees (the
  large ones at half size: gaps in every wall) or ignored (Ytlc, 1568); air-only blockers wrongly blocked ground.
  Custom doodads with their own pathing texture (`dptx`, e.g. 128 x 128 snowy trees) were ignored entirely.
- **Route exceptions file** (`tools/ai/route_exceptions.txt`, `remove A | B`, CP names or @x,y): what the map files
  cannot tell. First entry (maintainer): Howling Fjords | Grizzly Hills -- Lordaeron is cut off from Northrend until
  the Northrend rocks fall.
- **Staging on the route**: the rest of the army waits at the own node closest to the target along the planned route,
  kept while the new one is within 2500. Was: the own CP nearest in a straight line -- often a dead end across a
  gorge (Terrordale), jumping with every target change: units walked back and forth between the bot's own CPs.
- `-xy` shows the route node under the selected unit (number = `route_map.png` / `ROUTES.md`, same build).
- **Regroup** (`AiRegroup`, `-regroup on|off|ab|ab2`, default ab = slot bit 3): an army below max(20, budget / 5)
  food stops attacking, gathers at the staging point (production goes on), attacks again as one wave at
  max(50, budget / 2).
- **A/B per game phase** (maintainer: a feature may help early, mid or late only): gather (ab), spread (ab), guard
  (ab2, swapped) and regroup (ab) all run in one long game; `dump_summary.py` prints a table per phase (difference
  between two dumps, per bot of each half). The spread line gives raw stalled / sampled counts for that.
- **Unit budget 40 + 8 per CP** (was + 10): order delay ~2 s at 10-15 min.
- **The Scarlet Crusade** is ordered by bots again -- only after Stratholme has fallen (`EventResearch.When`).

## 0.46.1
Fix from the first 0.46.0 game (maintainer: dwarves ran into a teleport at the Thandol Span and came out in a weird
spot).
- **Naval waygates are no army edges.** WL's "Water Passageway" pairs (n03Q / n03S, Neutral Passive) stand on deep
  water and exit onto water -- they let SHIPS pass the Thandol Span (15040,0 <-> 16384,128) and sail between Highbank
  and western Kalimdor (22720,-9664 <-> -20800,4864). The route graph took every active neutral waygate as an edge
  since 0.42, so the planner believed in a Dun Modr -> Dragonmaw Gates passage and a Highbank <-> Feralas coast
  shortcut. Units could not reach them (0.42-0.45: stuck at the shore); the 0.46 pseudo-portals teleported them, and
  the engine set them down at the nearest dry spot. Now a waygate whose position or exit is not walkable is skipped
  (all other portals checked: AI pairs, rift, Argus, Emerald Portals, Dark Portal stand and land on walkable ground).
  Dump: "naval waygates ignored".
- **Caster cap 35 %** (was 25 %): Quel'thalas is a caster faction.
- Version v0.46.1.

## 0.46.0
Fixes from the 0.45.0 game, pseudo-portals, engine-load measuring and the first per-bot A/B tests. Built in three
parts (smoke test of part 2: 397 teleports in 5 min, no errors). Version v0.46.0.

Part 1:
- **Creep camps finally run**: `AiRoutes.CheckCreeps` failed on every run since 0.44.3 (TICK ERROR "arithmetic on a
  boolean value", war3map.lua:29279): CSharp.lua translated `_creepLevel[node] += lv > 0 ? lv : 1` without the
  parentheses. With `-creeps on` (default) the one-shots were skipped too, so bots cleared no creep camps at all.
- `check_refs.py` flags compound assignments to array elements with a ternary / comparison / logic on the right
  (hard rule 16).
- Graph list review: the maintainer's add/remove list matches the OLD graph; the generated graph already had 12 of 13
  items as wanted (`TODO.md`). Docs: "Portals and passages -- how they open" (`README.md`), Dark Portal and "two
  graphs" facts (`AI_AGENTS_CONTEXT.md`).

Part 2:
- **Pseudo-portals** (new `AiPortals.cs`, `-pportal on|off`, default on): bots no longer click waygates. A chain
  that crosses a portal ends in front of the waygate and the unit gets a ticket; an enter-region trigger per waygate
  area teleports it (only a living unit whose ticket names THIS waygate) and gives it the rest of the way from the
  exit at once. A unit already inside the area is teleported on issue. Effects at both ends (at most one per waygate
  per second). Real waygates stay for humans. Dump: teleports, ignored, open tickets, "Dark Portal: ...".
- **Dark Portal**: if WL opened it (its n036 waygates visible) but no live edge exists, the bot adds one pair in both
  directions (0.45.0: no edge out of Outland at 540 min). The dump lists WL's own waygates (owner, active, hidden,
  destination, edge yes/no) -- the 0.45.0 cause is still open.
- **The planner keeps a valid target** when a periodic re-plan finds nothing reachable (was: old picker took over;
  0.45.0 Fel Horde: 608 target switches). Dump: "planner nulls".
- **Attack groups only from units with a way to the target** (walking or portal edge), unless none has one.
- **Unit budget per CP** (`AiBudget`, `-cap on|off|<base> <perCp>`): bots train units only while their army food
  (heroes not counted) is below 40 + 10 per held CP, at most the faction's food maximum. `AiApi.SetBudgetBase`
  sets a base per faction. Dump: army/budget and capped turns per bot.
- **Order-latency probe** (`AiProbe`): game time from an order to an idle unit until it moves; buckets per 5 min.
- **Guard positions** (`AiGuard`, `-guard on|off|ab|ab2`, default ab): removed for half of the bots (even slots);
  dump compares idle-away and rest orders per bot of both halves. Per-bot A/B helper `AiAb`.

Part 3:
- **Pseudo-portals closer to the asset** (maintainer's smoke test): the chain's last point is 150 in front of the
  waygate (was 400), the trigger area 220 (was 450); a unit within 500 when it gets its ticket is teleported at once
  (stragglers in a crowd).
- **Dark Portal finder fixed**: WL keeps those waygates hidden until it opens them, and range searches skip hidden
  units ("waygates not found" in the smoke test) -- now found by owner.
- **Per-bot A/B with independent halves**: every switch splits by its own bit of the player slot (guard bit 0,
  gather bit 1, spread bit 2), so the tests do not confound each other. The dump names the slots of each half.
- **Gather points A/B** (`-gather on|off|ab|ab2`, default ab): dump compares CP captures per bot of both halves and
  shows the share of the group that had arrived at timeouts.
- **Spread chain points** (`-spread on|off|ab|ab2`, default ab, a test): intermediate node points get a per-unit
  offset (8 directions from the unit's handle id, 250 or 125 if walkable). Dump compares the stalled share per bot.
- **Caster cap**: while casters (types whose units have mana; heroes excluded) are 25 % or more of a bot's units, no
  caster is queued (0.45.0: Quel'thalas 94 % casters). Dump: caster orders skipped per bot.
- **Observation counters**: activity of sampled army units (walking / fighting / idle / stalled), target RETURNS
  within 5 min (A -> B -> A) per bot, targets by owner per bot (who attacks whom).
- **`-edges` draws the generated route graph** (white walking, grey closed by rocks, purple portal edges); `-edges
  old` the old hand-written one.
- Defence log shows the real enemy count while a defence is kept (was "0 enemy units").
- **CSharp.lua style check** (`AiStyleCheck.cs`, removed in 0.47): a class with 300 instance fields and a static
  instance; dump line "style check (0.46)". The built 0.45.0 Lua already shows instance fields as table entries
  (`BotDiag`), so the phase-2 style should work.
- `dump_summary.py`: errors at the TOP of the summary; `--real "t5=5:02 t10=10:30"` (stopwatch -> real s per game
  min); the 5-min latency windows only once.

## 0.45.1 (docs only -- the in-game banner stays 0.45.0)
Plan and docs after the review of the movement approach (no map change).
- **Phases** (`TODO.md`): 1 movement "good enough" (0.46-0.49, ends at exit criteria: load, graph, activity,
  flapping returns, no dead map, maintainer's call) -> 2 restructure (~0.50) -> 3 fine-tuning. Upstream PR = `Ai/`
  copied into a fresh upstream branch. Playtest protocol (stopwatch at turns, per-bot A/B swap).
- **0.46 planned**: unit budget per CP (40 + 10 per CP, ~150 food on average), order-latency probe, guard
  positions (hypothesis), the maintainer's graph edits, instant pseudo-portals, per-bot A/B switches, activity /
  flapping-return counters, spread chain points (test), CSharp.lua instance-field check. **0.47**: theatres, ferries.
- `CONCEPTS.md`: new designs 6 theatres, 7 pseudo-portals + ferries, 8 unit budget per CP, 9 measuring engine load;
  step table updated; old "step 3" (groups by army size) replaced by theatres.
- `README.md`: "How the bots move" (the pipeline today, planned parts marked), "Already tried" (every movement /
  targeting / load approach since v6, what happened, what replaced it), list of the documents.
- **TODO split**: `TODO.md` = bot work only (what would go into the upstream PR); everything fork-only (fallbacks,
  Kezan, map content, the fork's win rule and game length, faction balance, brainstorming) in
  `../ShatteredLegacies/TODO.md`. New there: the Thandol Treaty (start vote, Great Alliance, Imperial Tax, Defias),
  the fork's win rule and game length (100-140 min), the per-faction base of the bots' unit budget.
- **0.45.0 played (540 min)**, results in `TODO.md` and `MEASUREMENTS.md`: no rift crossing in 510 min (dead map);
  creep camps never ran (TICK ERROR in route creeps every run); Fel Horde flapped between route planner and old
  picker (no graph edge out of Outland); gather points 12 of 149 assembled; lag at the end with fewer units than at
  10 min. 0.46 gets the fixes, pseudo-portals first.
- `AI_AGENTS_CONTEXT.md`: state of the work and plan, new section "Engine (WC3) limits", workflow rule (read / extend
  "Already tried").

## 0.45.0
Movement step 2 and handover docs (a new chat starts from here). NOT playtested.
- **Gather points (waves)** (`CONCEPTS.md` 0, step 2): a route longer than 5 nodes first goes to the last own node
  before the frontier; the attack group waits there until 80 % of its food is within 1500 or 60 s passed, then gets
  the chain to the target. Short routes go without waiting. Decided once per target. ROUTES line: "gather on
  started / assembled / timeout". `-gather off` = 0.44.
- **Old Gods rift east end moved 100 north** (22545,-4684), beside WL's preplaced `n07E` (-4784, still removed at
  opening). The maintainer found the east end not working in game; the west end (Maw) works. Map data around both
  spots is open ground -- in-game confirmation pending.
- Docs: `AI_AGENTS_CONTEXT.md` (state of the work, playtest status, targeting / movement / economy facts that were
  outdated: route planner is the default, bots had no CP income before 0.44.2, the rift and continents, PathingMap
  flags, push only named tags), `TODO.md` rewritten (playtest table per version, next test, movement / graph /
  mission / bug / balance lists with everything discussed), `CONCEPTS.md` step status, `WORKAROUNDS.md` (W1-W4
  status, one-shots replaced, rift move), `README.md` commands, Shattered Legacies TODO (LFS check for the invisible
  Kezan units).
- Version v0.45.0.

## 0.44.3
Movement focus (maintainer: balance later).
- **Creep camps are targets** (agreed spec): Neutral Hostile units per node AREA (region map, the same scan as the
  buildings, every 15 s). A camp is a target for a bot that holds the CP the area belongs to (an area node's patch:
  the nearest CP on foot, computed once), when its army has at least 1.5 food per creep level (bosses often use 0
  food -- level counts), at any time; invulnerable / hidden creeps are skipped; reachable on foot like every target.
  Score = walking distance + 3000: a neutral CP 4000 away (2000) comes first, a camp at home (3000) before an enemy
  CP 4000 away. The attack group's size counts creeps by level too. The hand-placed one-shots (`AiConfig.OneShots`)
  are skipped while this is on; `-creeps off` = 0.44.2 (one-shots back). Area clears and kill targets unchanged.
- **Rest churn**: on a target change only IDLE rest units get the new staging CP; the busy ones keep walking. Every
  target change used to re-send all rest units: 12,913 "rest" orders in 14 min (0.44.2 game).
- **Waygate exits**: units standing idle at an exit (their queued chain was lost in the teleport) continue on the
  next service (~7 s), not after the 20-s heartbeat ("exit" in the army orders line).
- Version v0.44.3.

## 0.44.2
- **CP income for bots** (`AiIncome.cs`) -- the root cause of the empty games, tiny armies and the 9.5-hour
  stalemate. WL pays control-point income only to HUMAN slots that are playing (`ControlPointManager`:
  `EnumeratePlayers(Playing, User)`); computer slots never got any. The strength-vote bonus was the bots' whole
  income -- since 0.43.1 Veteran pays 0, so they had none: in the 0.44.1 long game 15 bots trained almost nothing
  after 40:00 (Warsong 92 units by 40:00, still 92 at 570:00), lost their bases and altars (dead heroes never
  revived) and the map froze; only the maintainer's autopilot slot -- a human slot, paid by WL -- kept producing
  (718,000 gold from 108 CPs). Now the bot pays every slot WL does not pay (computer slots, taken-over leavers)
  exactly what WL would: `PlayerData.TotalIncome` per second from turn 1, with WL's fractional carry. Bot-side, no
  WL change. Dump LOAD: "bot income paid since start" per bot.
- **Chains: 4 route trees kept at once** (one destination each). With one tree (0.44.1) the loop alternated between
  the attack group's target and the rest's staging CP and recomputed every time: up to 78,318 ops in one slot.
- **`-heroes`**: pings only heroes you can see (WL parks some heroes hidden off the playable map -- they were pinged
  as if alive), one line per bot instead of one per hero (did not fit on screen), dead heroes counted.
- Version v0.44.2.

## 0.44.1
Fixes after the first chain game (0.44.0: chains worked -- long orders 4482 -> 615, orders/min ~470-770, stalled units
2-5 % -- but planning them was expensive).
- **One backward route tree per destination**: every unit heading to the same point reads its way from one Dijkstra
  run (from the destination over reversed edges, waygates included). 0.44.0 planned from each unit's own area and
  kept only the last result -- 9261 plans in 25 min, up to 34860 ops in one slot (script work, not visible on screen).
- **Leftover enemy buildings are targets**: every enemy structure counts for the AREA of the node it stands in
  (region map) -- CP nodes included, not only within 2000 of an area node. A CP the bot or an ally already holds is a
  target again while enemy buildings stand in its area (after the 10-min lock; inside the own land with +2500 cost so
  it does not override everything). Stratholme's city survived next to its captured CP. The scan runs in four tasks
  (6 players each) spread over the 15-s cycle.
- Dump ROUTES: every waygate edge by name (from -> to, cost, exit), units found idle at a waygate exit (= the queued
  chain was lost in the teleport), chain trees computed. Waygate hop cost unchanged (300) until the data shows what
  the Dark Portal "in and out" is.
- Version v0.44.1.

## 0.44.0
Movement rework, step 1 (`CONCEPTS.md` 1): movement chains. `-chain off` = 0.43 for A/B tests.
- **Every army order is a chain**: queued attack-moves along the route from the unit's own area, like a player
  shift-clicking attack-move B, C, D (`BlzQueuePointOrderById`, patch 1.32.10). Units follow the graph node by node,
  each on its own (nobody waits for the group's centre), and fight what they meet. Before, the order went straight
  to the farthest node within 8000 -- ground units used WC3's pathing in between, flyers flew straight over water.
- **Waygates on the route**: attack-move to a point 400 in front of the waygate, a queued right-click ON the waygate
  (walk in, like a player), then onward from the exit. Never an attack-move onto the waygate itself (a unit teleported
  by it would walk all the way back to click it).
- At most 8 points per chain; a unit that used them up gets the next chain at the heartbeat. A chain is given only
  when the target changes (plus to units standing idle away from their point) -- no "advance" orders any more.
- Applies to attack groups, the rest moving to the staging CP, refills, defence, kill targets and "hold".
- **Counters** (dump LOAD, `-debug2`): chains issued / points / fallbacks; **stalled units** (have an order, did not
  move 100 since the bot's last army round, did not lose health -- the overload signature; ranged units shooting
  unhurt count too, so compare between games); **switches per bot** (target / attack-defence state since the start --
  the flapping signature).
- Version v0.44.0.

## 0.43.2
Fixes from the first 0.43.1 game: armies walked back and forth ("stop go stop go"), the Scourge shuttled between
Lordaeron and Northrend, dwarves stood at the closed Thandol bridge.
- **Defence with reach and hysteresis** (`AiDefense.cs`). The main cause of the back and forth: Rule 0 took any
  damaged own CP on the WHOLE map, every service, without minimum times -- the army flipped attack <-> defence every
  15-90 s and turned around each time (Scourge: attack Borean Tundra <-> defend Tirisfal / Deathknell, across the
  sea; Druids: attack Feralas <-> defend Felwood / Nordrassil; up to 8 switches per bot in the log window). Now: only
  CPs on the army's landmass within 9000 of it (an own capital there at any distance); a defence lasts at least 30 s
  and as long as enemies stay; after it, no new defence for 45 s unless the threat is within 4000 of the army.
- **Waypoints without detours**: the farthest route node within 8000 must also be walkable without a big detour (route
  cost <= 1.35 x the straight line + 2000). 0.43.1 picked Arathi Highlands from the other side of the closed Thandol
  bridge (near in a line, far on foot).
- **Thandol bridge in the graph**: the generator marked only +-96 around each rock; the walk slipped past the first
  rock at the west railing (Dun Modr <-> Stromgarde "via 15376,560" was not behind rocks). Now +-192: both bridge
  edges are closed while the rocks stand -- Arathi is no target on foot from the Wetlands side until turn 30.
- **Waygate ends by area** (region map), not by the nearest node in a straight line (the Emerald Portal at the Thandol
  bridge was joined to the node across the gorge).
- New tool `tools/ai/render_map.py`: draws the map as the bot sees it -- terrain (water, cliffs, map edge), trees,
  WL's rocks, CPs (size = gold), area nodes, the route graph (closed and waygate links dashed); `--regions` tints each
  node's area. Writes `tools/ai/out/route_map.png` (+ `_small`), never committed.
- Version v0.43.2.

## 0.43.1
Movement fixes from the first 0.43.0 game, and a weaker strength scale (maintainer).
- **Territory = the bot's OWN nodes only.** With the allies' nodes every bot of a team computed the same front -- the
  team's cheapest -- and the whole team marched there as one ball: at 20:00 three bots on Mulgore and three on
  Drustvar, at 25:00 Druids, Black Empire and Sentinels from Kalimdor to Arathi Highlands (9 hops). This was also why
  the Druids did not take their own neighbourhood.
- **Far waypoints**: the order goes to the farthest node on the route within 8000 of the group (a CP rather than an
  area node, if at most 2 nodes back), never to one behind. 0.42.1/0.43.0 ordered to the next node: units stopped
  there and waited until the group's centre came within 1200 ("stop go stop go", ~950 waypoint orders/min).
- **Re-plan only when the target is gone or every 30 s.** 0.42.1/0.43.0 also re-planned whenever the group stood in an
  area that is not on its route -- all the time while walking past other nodes (1778 plans in 25 min, ~1 per bot every
  13 s): new routes, back and forth.
- **Strength vote shifted down**: Recruit -13, Soldier -6, Veteran 0 (default), Commander +13, Warlord +25 (the old
  Veteran) per production turn. Bots already get free techs, heroes and revives; the old Veteran made 250-food armies
  and 4000+ units, orders took ~2 s to start (engine overloaded) -- which also spoiled the movement tests. Negative
  bonus = bots lose gold (never below 0).
- Version v0.43.1.

## 0.43.0
Natural expansion: the route planner chooses the TARGET by distance from the faction's territory, not from its attack
group. Movement only -- waves, gold and production are in the new `CONCEPTS.md`.
- **Target = nearest to the territory**: one Dijkstra from all own and allied nodes at once (CPs, and area nodes where
  an own or allied structure stands -- no home region to configure). Neutral CPs in the own area come first, then the
  front. 0.42 measured from the group: once it had marched off, the neutral CPs at home were "far" and the enemy
  ahead "near" -- Druids went north and skipped their neighbourhood, new troops too. Offline check on the generated
  graph (Druids own Nordrassil + Moonglade, group in Winterspring): from the group -> Winterspring, Ascendant's Rise,
  Azshara Coast; from the territory -> Shrine to Malorne, Felwood, Auberdine.
- The **route** is still planned from where the group stands (second Dijkstra); the best-scored target the group can
  reach wins. Same rules: neutral half cost, enemy nodes on the way cost extra, stickiness, 30-s re-plan.
- **Quest CPs count 0.3 only on the front** (bordering the territory): a far quest CP waits until the territory
  reaches it (late-game quests no longer pull armies across the map).
- Dump ROUTES per bot: "score", "front" / "inside", "quest", hops left, next node.
- New `CONCEPTS.md`: waves to the front, gold depot / bursts, where bots produce, quest objectives beyond CPs,
  defence -- open questions to decide together.
- Version v0.43.0.

## 0.42.1
Fixes for the route planner after the first game (0.42.0: groups ran back and forth, fought across the closed
Thandol bridge and at the Outland portals, dwarves ran over a mountain, Druids skipped their quest CPs).
- **Route start = the area the group stands in.** The generator now also writes a region map (which node's area each
  256-unit cell belongs to, `AiRouteData.Regions`). 0.42.0 started at the node nearest in a STRAIGHT line -- across the
  Thandol gorge or a mountain (a group behind Fuselight "stood at" Twilight Shore, 3267 away in a line, 10861 on
  foot) -- and planned from the wrong side.
- **Group centre on one landmass** (the biggest part, like the army anchor since 0.36). A group half through a waygate
  had its centre between Azeroth and Outland and was sent back and forth at the portal.
- **Committed routes**: a bot plans, then follows its route node by node and never goes back. It plans again only
  when the target is no longer valid, the group stands in an area that is not on the route, or every 30 s (and then
  switches only to a target that costs less than half). 0.42.0 planned on every service: back and forth to dead ends
  (Gnomeregan, Terrordale), ~570 waypoint orders/min, and the planning ran in every combat slot.
- **Quest CPs first**: a CP where an open objective of one of the faction's open quests lies counts 0.3 of its
  walking cost (read from WL's `Objective.Position` -- works for every faction and quest, no names).
- **Defence ignores enemies that cannot walk to the CP** (other area and no open edge, e.g. across the closed
  Thandol bridge). Both armies stood at the banks and shot across.
- Area targets must be visible and vulnerable (hidden / invulnerable structures were targets that could never fall).
- `ROUTES.md` lists every edge with the point where the two areas touch ("via") -- check suspicious edges there.
- Version v0.42.1.

## 0.42.0
Refactor phase 3: route planner on one generated graph. New default `-route on`; `-route off` = 0.41's targeting
(the hand-written frontier graph) for A/B tests.
- **Graph generated from map data only** (`tools/ai/gen_routes.py` -> `AiRoutes.g.cs`, report `ROUTES.md`), so it
  can run on other WL versions: CPs = units with an income marker ability (the same rule WL uses); walkable grid =
  WC3's 32-unit pathing cells + trees + rock doodads; two nodes are linked when their areas touch, cost = walking
  distance. 187 CPs + 62 area nodes, 356 edges. 178 of the 220 hand-written edges come out directly; the rest walk
  through another node, or are waygate / ship links (13), or detours to check (7, listed in `ROUTES.md`).
- **Area nodes**: walkable ground farther than 3000 (walking) from every CP gets a node. It is a target only while an
  enemy structure stands within 2000 (checked every 15 s) -- harbours, camps, bases without a CP.
- **Live edge state**: edges through WL's removable rocks (`LTrc`, 9 groups, e.g. the Thandol Span) are closed while
  the rocks stand (every 15 s); every active waygate of the neutral players (WL's and the AI's portals) is an edge
  (every 30 s). The "frontier behind a barrier" problem (Ironforge -> Arathi through an ally node) is gone by
  construction: with the rocks standing the route goes around through Stromgarde.
- **Target**: Dijkstra from the node nearest to the attack group (or the army), over open edges; lowest walking cost
  wins (neutral CPs count half, walking through an enemy-held node costs 2000 extra), current target kept unless the
  new one costs less than half. Same rules as before: 10-min lock, uncapturable, Argus Legion-only before the summon,
  skip nodes, stuck blacklist. Nothing reachable -> the old frontier picker.
- **Waypoint orders**: the group goes to the first node on the route more than 2000 away (or the node behind a
  waygate -- the engine walks through it), not across the map in one order. A new waypoint only moves the group on
  ("advance" in the army orders line); a new target picks a new group.
- New dump section ROUTES (graph state, per bot target / cost / hops / next node). `-route on|off` (Control).
- Not replaced yet (only bypassed while the planner finds a target): the edge sets, graph merge, goals and doctrine
  steps.
- Version v0.42.0.

## 0.41.0
Refactor phase 2: army orders (`AiArmy.cs`). New default `-orders smart`; the old modes stay for A/B tests
(`-orders idle` = 0.39-0.40, `-orders all` = before 0.39).
- **Attack group**: the units nearest to the target until their food covers the need -- enemy food within 1200 of
  the target x 1.5 + enemy structures there x 8 (towers, the CP's defenders), at least 50 food. Enemy = an enemy
  player's unit or Neutral Hostile (creeps guarding neutral CPs). If the need is 80 % of the army or more, the whole
  army goes. A group that lost half its food is refilled with the nearest other units.
- **The rest waits at the staging point**: the bot's own CP nearest to the target (on the target's landmass). No
  owned CP there -> the rest stays where it is. Defence, kill targets and "hold" still use the whole army.
- **Orders only when needed** (fixes lever 1's hole): on a target change the group and the rest that is away from
  the staging point; on the 20-s heartbeat only IDLE units AWAY from their point (group 600 from the target, rest
  1500 from the staging point). Before, idle units standing at the target were re-ordered every heartbeat
  (~3700 orders/min in a 538-min game).
- **"Hold" is throttled** like any target. Before, a holding bot re-ordered every unit on every service (~every
  7 s with 15 bots) -- a second, unlisted order source.
- Units that cannot move (move speed <= 1, the Old Gods' god heroes), dead units, Ragnaros' hero and units on a
  hero visit get no army orders (also in the old modes).
- **One unit pass per service**: the order code uses the army that `Process` already collected (before, it
  enumerated every unit of the bot a second time). The combat "units touched" numbers drop accordingly.
- Readouts: `-debug2` third line and dump LOAD: orders by reason (change / idle-away / rest / refill) and per bot
  "group food / need of army @staging CP".
- `dump_summary.py` keeps one game only (the build most dumps share, the order counter never going back) and says
  which dumps it skipped; the 0.39.10 measurement had an old 0.39.9 dump mixed in. File times that cannot be right
  show "-".
- Version v0.41.0.

## 0.40.0
Refactor phase 1: scheduler + load budget. Same tasks, same periods, same order -- no gameplay change.
- **One scheduler** (`AiScheduler.cs`) instead of seven periodic timers: a 0.25-s slot timer; every task has a period
  and a fixed phase (deterministic, the same on every client). Combat every 0.5 s and production every 1 s as before;
  the 15-s wave tick is split into its 29 subtasks, one per odd slot of the 15-s cycle, in the old order (gates first,
  Legion check before the portal watchdog). Also in the scheduler: Legion events (2 s), early quests (3 s), timed
  quests (30 s), hero revive (180 s). Before, every 30 s about 31 tasks ran in one frame; now at most 3 per slot.
  Within a 15-s cycle a subtask may run up to 14 s later than before.
- Debug output (`-debug`, `-autodump`, heartbeat) keeps its own timers: the heartbeat keeps writing even if the
  scheduler breaks. The heartbeat's task list is longer (48 entries; combat and production are in it now).
- **Load counters** (deterministic only): per task runs and ops (last / max / sum; ops = units enumerated +
  production checks + wave work + orders), ops per slot, **orders by distance** (<2k / 2-8k / >8k) and **idle
  re-orders of units already at their target** -- the two proxies for engine pathing cost (and the baseline for 0.41).
  Shown in `-debug2` (second line) and in the dump's LOAD section (one line per task); `dump_summary.py` picks them up.
- **Load budget** 400 ops per slot, report-only ("over", "would-defer"). `-budget on|off` (Control) lets deferrable
  tasks (not combat / production) slide to the next slot after a busy slot -- a test switch, default off.
- "wave cycle" in `-debug2` / LOAD now counts all work of the wave subtasks (before: only their unit loops).
- Version v0.40.0.

## 0.39.10
Refactor step 0: the bot and the fork's own content are separate layers. No gameplay change except the two fixes.
- **Fallbacks moved** from `Ai/Fallbacks/` to `src/WarcraftLegacies.Source/ShatteredLegacies/` (namespace
  `WarcraftLegacies.Source.ShatteredLegacies`), with `FALLBACKS.md` and `FACTION_UNITS.md`. New entry point
  `ShatteredLegaciesSetup.Setup()`, called from `Setup/GameSetup.cs` right after the bot (same timing as before).
- **`Ai/AiApi.cs`**: the bot's public surface for code outside `Ai/` (players, logging, `Safe`, build spots) and data
  hooks (`RegisterHeroes`, `AddProductionData`). The fork code no longer reads `SimpleBot` internals.
- **The bot no longer knows fork data**: the Kezan Enterprise hero list left `AiConfig`; `gen_ai_data.py` writes the
  Kezan buildings' train lists to `ShatteredLegacies/SlAiData.g.cs` (merged at setup -- same tables as before).
- `check_refs.py` checks both folders and the layer rule: LAYER (bot code uses fork code), API (fork code bypasses
  `AiApi`).
- **Markers** in original files: `// [BOT]` (hooks the bot needs), `// [SL]` (fork content), `// [WORKAROUND]`.
- New docs: `Ai/WORKAROUNDS.md` (everything the bot needs outside `Ai/`, with "blocks PR"), `Ai/MEASUREMENTS.md`
  + `tools/ai/dump_summary.py` (a game's dumps -> summary in the repo), `ShatteredLegacies/README.md` (all fork
  changes to the original map / code, incl. the map data lists the context file had lost track of),
  `ShatteredLegacies/TODO.md` (fork work and the known issues from the root README). `Ai/TODO.md` rewritten: refactor
  phases 0.40 scheduler, 0.41 army orders, 0.42 route planner (+ waypoint orders, objective nodes); outdated facts
  fixed (vote at 49 s, no invasion waves).
- Fix: the Kezan Enterprise bot now trains Gallywix first -- the hero list was keyed "The Kezan Enterprise", but the
  faction is named "Kezan Enterprise" since 0.39.7.
- Fix: the Scarlet Crusade trigger building no longer says "WL event" ("story event").
- Version v0.39.10.

## 0.39.9
- **Book of Medivh** gets a third ability: **Guardian's Abjuration** -- WC3's Big Bad Voodoo (`AOvd`) as an item
  ability, 5 seconds (map data: ability `AGAB`, item `I006`).
- Docs: all md files reviewed (outdated versions / numbers fixed, playtest list consolidated, a "Where we are" handover
  section at the top of TODO.md).
- **Rebrand** to **Shattered Legacies: Botified Realm** at the original maintainer's request: map name, loading
  screen, lobby author/description, credits quest and hints say it is an unofficial fork; Discord links removed;
  published file `ShatteredLegacies-BotifiedRealm-v0.39.9.w3x`. The map title now comes from `Info.json`.
- The "WL AI" chat banner at game start is gone. New command `-version` (works in every build, also `Access = Off`)
  shows the map name and bot build; `-help` says "Bot AI".
- Build fix: duplicate `AiGraph.ArgusNodes` removed.
- Version v0.39.9 (new tag scheme; first release in the Shattered-Legacies repo).

## 0.39.8
- **Kezan Enterprise buildings** (maintainer's design; map data): Laboratory trains Sappers + Alchemist (function
  units / casters); Mercenary Den trains Merc Gunner (renamed Gunner), Ogre Mercenary, Trade Prince Guard; Tank Factory
  also trains the Goblin Shredder; Scrapyard is the tech building (Cluster Rockets; Personal Tank and War Zeppelin need
  it); Bunker already is a food tower (orc Burrow base). **Kezan Oil Supply: +50 gold per minute each** while it stands
  (`Fallbacks/KezanEnterprise.cs`, WL's BonusIncome; cannot be captured). **Kezan Trading Center: creep market** --
  Ogre Warrior, Ogre Magi, Forest Troll, Troll Shadow Priest, Murloc Huntsman, Centaur Outrunner; stock 3 each, +1 every
  2 min (by code: max allowed = alive + stock). Bots train Laboratory / Mercenary Den units (generated tables).
- **Scoreboard after the Legion betrayal**: the Scourge leaves through WL's `Faction.Unally()` ("Scourge Pact"), so the
  scoreboard follows (like the Kezan Enterprise).
- Version 4.8.2-ai.0.39.8.

## 0.39.7
- **Kezan Enterprise** (Kul Tiras fallback, from the maintainer's test): name without "The" (cut off on the
  scoreboard); everything neutral on Kezan (Regions.KezanAmbient: Scrapyard, Bunker, Laboratory, Rocket Tower, Oil
  Supply ..., passive AND hostile units) joins; WL's own `Faction.Unally()` gives it its own team ("... Pact") so the
  scoreboard follows; all three Altar of Industry heroes allowed (Gallywix, Tinker, Marin).
- **Argus is Legion-only before the summon**: other factions no longer pick Antoran Wastes, Eredath, Krokuun or
  Nath'raxas Hold as targets until the Legion is summoned (the Scourge took Antoran early; weight 15 was not enough).
- **Fallback buildings**: 3 columns around x 22208 from y 23500 northwards, 150 apart (maintainer's spot; 100
  overlapped the models): middle column first, then left, then right; order = team, then slot.
- Version 4.8.2-ai.0.39.7.

## 0.39.6
- **Kul Tiras fallback -> "The Kezan Enterprise"**: the faction is renamed, Katherine stays, the maintainer's new
  announcement. Start buildings at Kezan from unused main-map goblin data: goblin hall `o03L` (Tinker), Altar of
  Industry `o03O` (Gallywix, Tinker hero, Marin), Tank Factory `o05T` (Grenadier, Personal Tank, War Zeppelin), Kezan Oil
  Supply x2; kept from Kul Tiras: Garrison (Marines), Workshop (Cannons). Their units are allowed per player
  (`SetPlayerTechMaxAllowed`); `gen_ai_data.py` adds these buildings to the bots' train tables; Gallywix heads the
  Enterprise's hero list.
- **Hero visit "Gul'dans Legacy"** (Fel Horde, Gul'dan's corpse in the Tomb of Sargeras): level-12 hero, only when the
  Tomb is open (gate "tomb"), the Fel Horde holds Broken Shore and its army is within 3500; idle army units near the
  target escort the hero. New per-visit options `WithArmy`, `RequireGate`.
- Version 4.8.2-ai.0.39.6.

## 0.39.5
- **Fallback buildings in a symmetric layout**: one column per team (scoreboard order), one row per member.
- **Kul Tiras fallback** (maintainer's design): Katherine is moved to Kezan; everything else Kul Tiras owns goes to
  Stormwind (if it still plays) or is removed; Kezan and the Neutral Hostile creeps within 3000 become Kul Tiras';
  Kul Tiras loses all allies; announcement "Boralus lies in ruin ...". No placeholder hero.
- **Graph**: removed the "wall" edges Seradane-Corin's Crossing, Hive'Regal-Silithus, Hive'Zora-Uldum,
  Uldum-Hive'Ashi; added Ramkahen-Throne of the Four Winds and Scarab Wall-Hive'Zora (weight 0.5).
- **New CPs**: Twilight Shore (Twilight Highlands, the corrected spot) and **Deathknell** (Tirisfal) -- Deathknell
  goes to the Scourge when "Plague of Undeath" lands, like Terrordale.
- **100-gold CPs** (evil buff, new marker `A1HG`/`B1HG` + one line in WL's `ControlPointSetup`): Ny'alotha (the Waking
  City), The Vortex Pinnacle, Temple of Ahn'Qiraj, Icecrown Citadel.
- **Kul Tiras "Continental Outpost"**: a bot Kul Tiras gets the 5 required buildings at Western Stranglethorn once it
  or an ally (Stormwind) holds the CP; the quest is completed (WL counts only BUILT buildings).
- **Bugs**: Emerald Portals duplicated -- the preplaced pair was hidden when the AI pair replaced it; now the
  preplaced pair itself is activated once both are visible. Rift Highlands -> Maw did not work: the Maw end moves to
  (-27768,-7864), where the whole landing ring is free of doodads.
- Version 4.8.2-ai.0.39.5.

## 0.39.4
- **11 new CPs** (10 gold, maintainer's spots, map data `n1A0`-`n1B1`), each connected to its two nearest graph nodes
  (check with `-edges`): Scarab Wall, Hive'Zora, Hive'Ashi, Ramkahen, Hive'Regal (the way to Ahn'Qiraj), Seradane
  (Hinterlands), Broken Shore (Broken Isles), Dragonmaw Gates, Thundermar (Twilight Highlands), Sporeggar, Sylvanaar
  (Outland). (-16640,16829) was taken as (-16640,-16829) (the first is sea). (19065,-8289) left out: no walkable
  ground within 600.
- **Sulfuron Spire CP moved** to (-11160,4520), next to the Spire (the given -1169,4552 is on the Broken Isles).
- **Fallbacks for all factions**: a trigger building for every faction in the corner. Good factions get a
  placeholder fallback (Marin Noggenfogger at the planned place: Netherstorm, Darkshore, Borean Tundra, Storm Peaks,
  Kezan, Duskwood, Warden's Cage, Shattrath, Wetlands). Evil factions: building only. HQs = WL's essential legends;
  where there are several, ALL must be lost, and a recaptured HQ makes the fallback unavailable again. Ironforge's
  HQ is now the Great Forge (was the Ironforge CP).
- Version 4.8.2-ai.0.39.4.

## 0.39.3
- **Build fix** (0.39.2 did not compile): `IsActive(...)` was called without `SimpleBot.` from another class
  (`QuestAutoComplete`). `check_refs.py` now reports unqualified calls to methods of other classes (UNQUALIFIED) --
  it reproduces this error.
- From the 520-min test (0.39.0, no freeze, `-orders idle`): **graphs merge** when the Old Gods rift opens and at the
  latest at 60:00 -- without a Legion summon the two continents' graphs never merged, so Illidan / Fel Horde won the
  Eastern Kingdoms and never targeted Kalimdor. Home first still applies.
- **Sulfuron Spire CP** (new map data `n0SP`, 10 gold, in front of the Spire, edge to Northern Ashenvale): at the
  Fireland Invasion it goes to Skywall (an early Druids owner's tower killed the new buildings), and a bot Skywall
  moves its army there.
- **The Nexus CP** (new map data `n0NX`, 10 gold, edge to Borean Tundra) -- replaces the Nexus area clear.
- Version 4.8.2-ai.0.39.3.

## 0.39.2
- **Bots take over leaving humans**: WL used to defeat a leaving player's faction; now the AI plays the slot on as a
  full bot (bot bonuses) and everyone sees "<faction> is now played by the AI". WL change: one hook in
  `GameLogic/GameEnd/PlayerLeaves.cs` (falls back to WL's defeat if the AI declines). Taken-over slots count as active
  opponents (`SimpleBot.IsActive`).
- **Starter production**: at 0:35 every bot gets each production building of its faction it does not own yet (one of
  each, only types that train units), placed around its workers with the Argus ring search. Pin per bot: "starter
  production -- placed: ... | NO ROOM: ..." (maintainer checks where it worked). Fixes "never trained" units of
  buildings bots never had (Academy, Consortium, ...).
- Docs: `FALLBACKS.md` -- HQ list per faction (from WL's essential legends, input needed), "lighter fallbacks"
  (remove / add / re-tune units per player instead of full race changes); new generated `FACTION_UNITS.md`
  (`tools/ai/unit_scan.py --md`) for keep / lose decisions; TODO: guardian summons decided (bots only, 24 units).
- Version 4.8.2-ai.0.39.2.

## 0.39.1
- **No game-mode vote**: Closed Alliance is forced (WL change in `Setup/GameSetup.cs`: `ClosedAlliance.OnChoose()` at
  59 s, when the vote used to end). The bot difficulty vote moves into the freed slot: 49 s instead of 70 s.
- **Fallbacks, first slice** (new folder `Ai/Fallbacks/`, design in `FALLBACKS.md`): one **trigger building** per
  player slot with a fallback, in the sealed north-east corner (WL only creates artifact items there). New map data:
  unit `n0FB` "Fallback" (invulnerable, no attack) and ability `AFB1` "Begin the Fallback" (channel). Dalaran
  (Theramore) and Lordaeron (Scarlet Crusade) are listed as WL-driven. **Placeholder**: Ironforge loses its
  Ironforge CP -> a bot falls back at once, a human gets the ability -> Marin Noggenfogger (`VH01`) appears in the
  Storm Peaks with an announcement. No team change, base or unit package yet.
- Ship to Tol Barad: mainland end moved to 13007,-2039 (maintainer).
- AI portal minimap icon: `MinimapIconGoldmine.blp` (the square from `-icontest`; NeutralBuilding.blp showed nothing).
- Tools: `check_refs.py` and `scope_check.py` read subfolders (Fallbacks/).
- Version 4.8.2-ai.0.39.1.

## 0.39.0
Engine-load refactor started (step 0 + lever 1), fixes from the 0.38.1 playtest (froze at ~34 min WITHOUT alt-tabbing).

Refactor
- **Step 0 -- measure**: new dump section UNITS (units / structures per player, total, orders since the start, order
  mode). New **heartbeat file** `WLAI_heartbeat.txt` while `-autodump` is on: every 10 s game time, units on the
  map (counted every 60 s), orders per minute and the last 12 started periodic tasks -- after a freeze it shows the
  last state before it.
- **Lever 1 -- order discipline**: with an unchanged target the 20-s heartbeat only orders IDLE army units (new units
  after their rally point, units done fighting); a new target still orders the whole army. Switch `-orders idle|all`
  (default idle) for A/B tests in one build.

Fixes / gameplay
- Scourge no longer marches into Argus at the start: Argus <-> Crystalsong (pre-summon portal) weight 6 -> 15.
- **Bot Legion's Argus start**: Nether Pit x2, Summoning Circle, Infernal Siegeworks, Demon Gate instead of 5 Nether
  Pits (which only produced Felguards).
- **Legion supports the plague**: when "Plague of Undeath" lands, a bot Legion's army is moved next to Alterac
  Mountains (it could not reach Lordaeron, the invasion fizzled).
- **Emerald Portals** (Shrine of Malorne <-> Feralas): WL's preplaced pair had no destination; replaced by a working
  AI portal pair + graph edge (Ysondre / Taerar area).
- **Feathermoon**: a bot Sentinels holding Feathermoon gets 3 different buildings there and the quest "Shores of
  Feathermoon" (Maiev) is completed -- WL counts only buildings that were BUILT, which bots never do.
- Hero visits: **"Vault of the Wardens"** (Maiev into the channel area) and **"A Feast for Our Kin"** (Cairne into
  Highmountain, while the Frostwolf or an ally holds Stormheim -- new per-visit option `AllyCp`).
- `-icontest N`: one minimap icon variant at a time on the selected unit.
- Version 4.8.2-ai.0.39.0. Docs: `FALLBACKS.md` (new) holds the fallback project; `TODO.md` points to it.

## 0.38.1
From the 0.38.0 playtest (45 min; 0.38.0 was played but never pushed -- this release contains it).
Production check: every bot trained 7-14 unit types, quest heroes appeared (Quel'thalas: Rommath, Lor'themar),
LOAD about as in 0.37.2.
- **Terrordale** goes to the Scourge the moment WL's "Plague of Undeath" rescues the Stratholme Scourge base around
  it (checked every 2 s). Before, an early North Alliance owner's CP tower destroyed the new Scourge base.
- **Yogg-Saron**: the hero visit only for a bot that holds Storm Peaks; afterwards the bot that owns the prison
  casts "Free Yogg-Saron" (WL's spell; bots never did), and the Storm Peaks holder clears Yogg (Val'anyr).
- **Area clears** no longer give up when their target is not found: Ysondre was hidden at 2:00 and the clear was
  wrongly marked "already dead"; now it is retried later (also needed for Yogg, who only appears when released).
- **Argus weights** (0.38 test: the summoned Legion still went straight to the Sunwell): Argus <-> Quel'Danas and
  Argus <-> Crystalsong 6 (were 3), Argus <-> Felwood 1 (was 2).
- **Old Gods rift, second trigger**: a faction outside the Old Gods holds the Maw of Gor'ma and N'Zoth (Black
  Empire's immobile Old God) is dead -> the rift opens for the victors, with its own lore text and pings.
- **Faction picks**: the Sentinels slot is random for bots too (Sentinels / The Exodar). Illidari stays Basic.
- **Minimap icons** did not show in 0.38: new `-icontest` (heavy) shows six icon variants to find the working one.
- Version 4.8.2-ai.0.38.1.

## 0.38.0
From the 0.37.2 playtest (65 min, 15 bots).

Fixes
- **Black Empire marched east from Kezan into nothing** -- my 0.37.1 bug: the rift edge Maw of Gor'ma <-> Dragonmaw
  Port was also in the Eastern Kingdoms edge list, which made the Maw an EK node; Black Empire starts owning it and
  resolved to the EK graph at 0:05. The edge is now in the Kalimdor list only, and the Old Gods' default edge set is
  Kalimdor. Once the rift is open they walk the whole world (home Kalimdor first).
- **Old Gods rift only worked one way:** the Maw end stood on a Silithid archway + obelisk (doodads block ground
  units, and the terrain pathing data doesn't show them). Moved 530 south to -28049,-7701.
- **Gates that appear during the game** are removed the moment they enter the map (trigger on the whole map,
  one type lookup per new unit); the 5-min whole-map sweep stays for gates that were already on the map.

Gameplay
- **Argus weights** (maintainer): inside Argus 0.5, Argus <-> Felwood 2, Argus <-> Quel'Danas / Crystalsong 3 --
  in and out of Argus is expensive, Felwood cheaper than the Sunwell side.
- **Ragnaros** only for a bot that controls Blackrock Depths (no more level-12 race across the map).
- **Area clears** for the green dragons, only while they live: Ysondre by whoever holds Shrine to Malorne, Taerar
  by whoever holds Feralas.
- **Three 1-gold CPs** (new map data) so bots attack areas they used to skip: Sunsail Anchorage (Quel'thalas
  harbour, edge to Silvermoon), Terrordale (Scourge camp, edge to Stratholme), Runestone Falithas (edge to Eversong
  Woods). New income marker `A0ZG` / buff `B0ZG` (copies of the 10-gold marker) + one line in WL's
  `Setup/ControlPointSetup.cs` (`new(FourCC("B0ZG"), 1, true)`).
- Version 4.8.2-ai.0.38.0.

Production (from the unit scan)
- **Units come from the buildings' real train lists** (new generated `AiData.g.cs`, `tools/ai/gen_ai_data.py`).
  Before, production sent category pools (Fighter -> barracks, Tank/Siege -> siege workshop, ...) to building kinds
  and could train only **105 of 448** unit types (Quel'thalas: 4 of 22 -- no Swordsman, Farstrider, Spellbreaker,
  Dragonhawk ...). Now **248** (the rest are ships, builders and quest/summon units). Each building trains the type
  this bot has ordered least (random among equals) -> an even mix; only types whose requirements are met (researches
  / buildings via `GetPlayerTechCount`). Town halls and "Specialist" buildings now train too. Unmodified vanilla
  buildings (Crypt, Ancients) use WC3's default lists. Old category rule kept as fallback.
- **New heroes are free for bots** (like researches and upgrades -- before, only the revive was free): heroes are
  trained first, at no cost. Quel'thalas never had more than ~110 gold in the 0.37.2 test, so Rommath / Lor'themar
  never came although "The Blood Elves" was done. Candidates: AiConfig.Heroes (priority) + every hero of the altar.
  A fair autopilot (no perks) pays and saves gold for an available hero instead.
- **Heroes learn their skills** (`AiHeroSkills.cs`): auras/passives first, then the rest, attribute bonus last; on
  level-up and every 15 s for unspent points.

Gameplay
- **Dalaran slot random for bots** (Dalaran / Gilneas), like the orc slot since 0.37.1. Humans keep their dialog.
- **Legion summon only forced for a bot Legion**; a human Legion summons through WL's ritual. New second trigger
  (lore: Book of Medivh in Dalaran): once Dalaran's capital is dead a bot Legion sends a unit to the pedestal
  (hero visit "Book of Medivh"); the Legion holding the Book -> summon.
- **Small minimap icons on all AI portals** (ships blue, Legion/rift purple), destroyed with the portal.

Analysis
- **New dump section TRAINED** (`AiStats.cs`): per bot, every unit/hero type it finished training with counts, the
  faction's categorised types it NEVER trained, and "SAVING for a hero". Event-based, no scans.
- **New `tools/ai/unit_scan.py`**: per faction, every unit and hero, whether the AI trains it and where, and the
  quest a requirement depends on.

Docs: TODO.md restructured around the agreed refactor (scheduler, idle-only orders + attack groups, route planner,
economy, cleanup) and the 0.39 unit statistics; AI_AGENTS_CONTEXT.md: map-data facts corrected and extended.

## 0.37.2
Small fixes on top of 0.37.1 (playtest still running); docs reworked.
- **Thandol bridge:** the Arathi Highlands <-> Dun Modr edge opened at a guessed 20:00, but the bridge is blocked by
  WL's invulnerable "Bridge Rocks" (`LTrc` in `Regions.BridgeAmbient`, removed by WL at turn 30). Dwarves stood at
  the rocks for 10 minutes. The edge now has the gate "thandol", opened by `AiGates` when the rocks are gone.
- **Stuck back-off:** a target the bot gets stuck on again is skipped longer each time (5, 10, 20 min) -- the
  dwarves also came back to the rocks every 9 min through an ally-held node north of the bridge.
- **Jaina's Sanctum CP** (new map data): unit type `n0JS` (copy of Alcaz Isle's CP, 10 gold/min) placed at
  -7616,-9152 in Theramore (`mapdata/WarcraftLegacies/UnitData/n0JS.json`, `Units/-7168_-8704.json`); graph edge to
  Alcaz Isle.
- Version 4.8.2-ai.0.37.2 (`AiSetup.Build`, `appsettings.json`).
- Docs: `AI_AGENTS_CONTEXT.md` reorganised (hard rules 9-11 from the 0.37.1 build break: a local hiding a type,
  no compiler in the sandbox, file encodings; new "Map data" section incl. how to add a CP; WL facts grouped);
  `README.md` "Releasing" with the git commands; `TODO.md` refreshed.

## 0.37.1
(0.37.0 was never released -- its changes are part of this build.)

Build fix (first 0.37.1 drop did not compile): the bot hook in `ChoiceDialogPresenter.Run` called `timer.Create()`,
but `Run` declares a local named `timer` further down -- in C# that local hides the `timer` TYPE in the whole method
(CS0841). The bot pick is now its own method `TryBotPick`. New `tools/ai/scope_check.py` catches this kind of error
(a local hiding a type; the same local name in a nested block) -- run it before every drop.

Map
- **Own map name:** "Warcraft Legacies |cffff0000Botified|r 4.8.2-ai.0.37.1" (lobby and loading screen, "Botified"
  in red) -- `SetMapTitles` in `src/Warcraft.Cartographer/Deserialization/AdvancedMapBuilder.cs`. The version comes
  from `MapSettings.Version` in `src/WarcraftLegacies.CLI/appsettings.json` (now `4.8.2-ai.0.37.1`); it is also part
  of the published file name, so every AI build is its own `.w3x`.

Gameplay
- **Bots pick in WL's click menus** (new `AiChoices.cs` + a small hook in
  `MacroTools/UserInterface/ChoiceDialogPresenter.cs` / `BotChoicePolicy.cs`, only for computer players). Before,
  every menu timed out for bots and took option 1: orcs were always Frostwolf and the Scourge's plague always chose
  "No invasion". Now the orc slot is Frostwolf or Warsong at random, and the Scourge invades Scholomance,
  Stratholme or Deathknell at random. Other menus keep WL's default. Decisions use the choice objects, never the
  (localized) names -- comparing names could desync.
- **Old Gods rift replaces the Old Gods wave:** when an Old Gods faction takes Nordrassil, a real waygate pair opens
  between the Maw of Gor'ma and the Twilight Highlands (the unused preplaced portal `n07E` there becomes the real
  end), usable by every player; lore text for everyone and pings on both ends; graph edge Maw of Gor'ma <->
  Dragonmaw Port behind the gate "oldgods". `-ogwave` is replaced by `-ogrift`.
- **Sulfuron Spire:** after Skywall's "Fireland Invasion" each Old Gods bot gets one barracks beside the Spire, so
  its troops also spawn there.
- **Ramzes the Horror** (Desolace): area clear for whoever holds the Desolace CP -- only while Ramzes is alive.
- **Archimonde** walks into WL's channel spot next to the World Tree once the Legion holds Nordrassil (hero visit
  "Twilight of the Gods"). Hero visits no longer re-order a hero standing at its target (that broke the channel)
  and never give up there.
- **Arthas:** the Scourge trains Arthas first (he was last in the list); his later form (Lord of the Scourge) counts
  as alive, so he is not trained twice. The AI no longer forces Lordaeron's "Line of Succession" at 30:00 -- that
  made the Scourge's "The Culling" impossible.

Fixes (from the 0.36 playtest dumps)
- **Old Hatreds** looped all game: Daelin was sent at level 1 from 1:00 and died on the way 11 times. Now level 10
  first, and every hero visit pauses 5 min after "hero lost".
- **Stranded heroes:** the teleport to the altar did nothing when the hero already stood there (Black Empire's
  isolated realm, Scourge heroes at the Northrend base). Then the hero now goes to the bot's own CP nearest its army.
- Hero visits "Lone Wanderer" / "Jailor of the Damned" removed (Frostwolf never reaches Northrend).

## 0.36.1 (docs only -- the in-game banner stays 0.36.0)
- TODO.md: 0.37 plan agreed in discussion -- economy via WL's `BonusIncome` from 11:00 with food upkeep on the bonus
  (100 / 150 / 200), Arthas priority + no forced "Line of Succession", a bot hook for WL's click menus (random orc
  pick, Scourge always invades), Warsong AI data, CP graph weights from the pathing data, Old Gods portal instead of
  the wave; 0.38+: melee-like performance work. New "Freeze check" steps (0.36.0 froze in minute 1 with heavy
  alt-tabbing on Proton) -- no 0.37 code before that is settled.
- AI_AGENTS_CONTEXT.md: WL facts found in the source (economy and `StartingGold`, click-menu defaults for bots,
  Arthas hand-over, Book of Medivh, Highbank, Warsong-only subdue quests).

## 0.36.0
Gameplay
- **Army anchor = biggest group on real ground.** The target anchor was the centroid of the whole army; a winner split
  over two continents (85-min test: Sentinels 98 on an island + 84 on the mainland) had it in the sea and changed
  targets every few seconds. Now the biggest same-landmass group decides (dump: `anchor=army@x,y(Nu)`).
- **Target stickiness:** a bot keeps the frontier it is marching on unless another one is in a better class
  (home graph / goal route) or clearly closer (< 0.5x the squared score, about 30 % closer). Dump: `kept=1`.
- **Food floor 100** for bots (perks): food cap and ceiling are raised to 100 every production turn, never lowered.
  Humans killing a bot's farms no longer stops its production for good.
- **Stranded heroes** (new `AiHeroCare.cs`): a bot hero > 4000 from its army that hasn't moved for 2 min gets a move
  order back; still stuck 2 min later -> put beside its nearest living altar (perks only). Mission heroes and heroes
  that can't walk are left alone.
- **Fel Horde demon gates:** Unfocused Demon Gates (n081) are upgraded for free to Fel Hound / Voidwalker gates from
  15:00, their second tier from 20:00 (WC3 still enforces the hall tiers). `AiUpgrades.TimedUpgrades`.
- **Argus start:** the bot Legion's 8 buildings go to fixed spots computed from the map's pathing data (a flood fill
  confirmed the portal and both Argus CPs stay reachable). The ring search's +-220 footprint test rejected 7 of these 8
  spots -- the reason only 3 buildings appeared. Ring search kept as fallback; the pin says how many used fixed spots.
- **AI portals burn less:** n036's two "Anti Portal Blocking" immolations (A01M units, A023 structures) have a 1000
  range; on AI portals they are set to 250 (landing spots are 300+ away).
- **Hero visits** (`AiConfig.HeroVisits`) can name a legend (`Hero`), wait for the quest's other objectives
  (`LastObjective`) and require the hero to be on the target's landmass already (`SameLandmass`). New visits:
  Tomb of Sargeras (any level-10 hero, turn 15), The Soul Gem (Jaina, Caer Darrow held), Old Hatreds (Daelin to
  Hellfire), Lone Wanderer (Rexxar) and Jailor of the Damned (Thrall) -- the last two only once the hero is in
  Northrend. Shared quests send one hero at a time; a hero on one mission is never picked for another (visits and
  Ragnaros could both take the same hero before).
- **Tomb of Sargeras on the graph:** edge Val'sharah <-> Tomb (n00J) behind the new gate "tomb", opened when WL's
  shared quest has opened the Tomb.

Fixes
- **Gate "greymane" was never opened** (since v25): no bot could attack Gilneas City from Silverpine. It opens now
  once a real player owns Gilneas City (pinned).
- Removed dead code: `SimpleBot.PlaceFirstOf`, `LastAttack`, three unused constants, `AiLegion.SpawnPortalPair`.
  `AiGates.OpenThandolIfDue` is also never called -- left in place and marked (open question, TODO.md).

Debug / tools
- `-heroes` (read): label + ping every living bot hero for 30 s (level, owner, `mission` / `still Ns` /
  `walking back`) and list them in chat.
- `-tp x y` (heavy = single-human games only): move your selected units there.
- Dump: new TEAMS section (CPs per team and member); pins when a team first reaches 80 and 90 CPs; bot lines show the
  anchor group size and `kept=`; hero list shows `mission` and the stranded state.
- New `tools/ai/map_query.py`: walkability, nearest walkable point, preplaced units, `Regions.X` rectangles -- straight
  from the map's source files.
- `tools/ai/check_refs.py`: nested enums are members (the unchanged 0.35.4 tree reported 2x `MISSING
  AiDebug.CommandAccess`).

## 0.35.4 (docs only -- the in-game banner stays 0.35.3)
- `AI_AGENTS_CONTEXT.md`: new hard-won facts (waygate landing spots, immobile heroes, hero-visit quest data, map
  name/version location, the 24p map is an old unsupported layout, economy depends on bonus gold), session workflow
  (sparse clone, dump decode one-liner, check before delivery, docs-only drops).
- `TODO.md` restructured for 0.36 (gameplay / polish / next playtest / open questions / later), with the 85-min
  test findings: winners can't finish off losers (split armies), stranded Illidan heroes, Legion never summoned.

## 0.35.3
- **Edge weights**: an edge can make targets behind it count as farther (`Edge.Weight`). Arathi Highlands <-> Dun Modr
  has weight 3 -- the dwarves marched north over the (often still closed) Thandol bridge while their allies died.
- **Legion's Felwood portal** moved onto open ground (-13580, 8448): the old spot was exactly on a preplaced unit,
  180 from the Felwood CP, and ground units could not use the portal (flyers could). Portal landing spots now
  also keep 250 away from buildings.
- **Free hero revives need a living altar**, and the hero appears at that altar (nearest to the start location).
- **Tol Barad** ship portal to Menethil Harbour + graph edge.
- **Hero visits / Ragnaros skip heroes that can't walk** (the Old Gods' level-20 god heroes were sent to Yogg-Saron
  every 13 minutes and never arrived).

## 0.35.2
- **Illidan and Fel Horde pinned to the Outland/Eastern Kingdoms graph.** Owning Broken Isles nodes (Kalimdor graph
  since v34) flipped Illidan to Kalimdor: "nothing reachable", army parked at the Outland edge.
- **Portal-aware travel distance**: a target on another landmass is measured through the best AI portal, not as
  the crow flies. Fixes the Legion sitting in Argus (it aimed at Blasted Lands, which only looked close).
- **Ragnaros**: only a bot whose best hero has really reached level 12 goes (any bot, no trigger CP); no level raising.
- **Hero visits** (`AiHeroVisits.cs`, config `AiConfig.HeroVisits`): Yogg-Saron (hero level 14 in the prison) and
  Fel Horde "Ash and Smoke" (a hero in Shadowmoon Valley once Terokkar Forest is held). The hero leaves the army
  until the quest is done; gives up after 8 min, retries 5 min later.
- Autopilot off removes the slot by player id (safety; see TODO: freezes with autopilot under investigation).

## 0.35.1
- **Bot strength vote**: 70 s into the game every human player chooses Recruit (no bonus gold) / Soldier (half) /
  Veteran (normal, default) / Commander (1.5x) / Warlord (2x, may lag). Majority wins, ties go toward Veteran.
  New file `AiGoldVote.cs`. `-gold*` debug commands still override it.
- Kul Tiras invasion wave removed (Kul Tiras uses its two ship portals).
- The wave runner class is `AiWaveRunner` (0.35.0 named it `AiWaves`, which already existed in `AiConfig.cs` --
  the map build failed). `check_refs.py` reports duplicate class names.

## 0.35.0
- **Code split into separate classes** (not `partial`): `AiSystem.cs` (SimpleBot core loop, QuestAutoComplete,
  Geography, AiState, AiSetup) plus `AiTech`, `AiMissions`, `AiLegion`, `AiWaveRunner`, `AiGates`, `AiAutopilot` (the wave runner is not
  called `AiWaves` because that name is the wave data class in `AiConfig.cs`).
  SimpleBot went from ~194 to ~88 estimated Lua locals. Behaviour unchanged.
- **One command switch** `AiDebug.Access` = `Off` / `HostOnly` / `Everyone` now covers *every* AI chat command,
  including `-botbreak`, `-prod`, `-atk` (moved from SimpleBot into AiDebug). Commands have levels: read-only
  (everyone), heavy displays (`-debug1..4`, `-edges`, `-ids`, `-autodump`: single-human games only) and
  game-changing (host only in `HostOnly`).
- **`-autopilot`**: a human hands their faction to the AI and takes it back with the same command. Fair in a
  release build (`Access = Off`): no bot bonuses, 60 s toggle cooldown. With commands on: full bot treatment.
  Everyone is told when someone switches. No extra vision.
- New `SimpleBot.HasPerks(p)`: bot bonuses (gold subsidy, free techs/upgrades/revives, starter kit, Ragnaros, CP
  grants, Legion summon gold/teleport/handover, waves) only for real bots and test-mode autopilot.
- Version history moved from the top of `AiSystem.cs` into this file. New `AI_AGENTS_CONTEXT.md` and `TODO.md`.
- `tools/ai/check_refs.py` understands nested enums.

## 0.34.4
- 0.34.3 did not load ("map unavailable or corrupted"): SimpleBot's Lua function had 201 locals. The 18
  collections moved into `AiState`; SimpleBot's 11 public collections are no longer `readonly` (CSharp.lua adds
  every non-private static readonly field as an uncounted local). Verified by compiling the real script with Lua 5.3.
- New `tools/ai/lua_check.py` (compile-check a built `war3map.lua`); `check_refs.py` estimates Lua locals per class.

## 0.34.3
- Root cause of "bots produce but never attack" (v34-v34.2) found: CSharp.lua leaves static fields with
  initializers past ~55 per class `nil`. Portals, area clears and every bot's attack logic crashed on them.
- `Loc.cs` fix (own commit): `%` in quest/power text no longer crashes rewards (Kul Tiras base, Stormwind).
- Legion exit back beside Felwood; Legion's Argus buildings placed on searched open ground.
- `check_refs.py`: limit check for initialized static fields per class.

## Earlier builds (v8 - v34.2, as kept in the code header until 0.35)

```
Warcraft Legacies AI -- build 0.34.4 (hotfix). main / 4.8.x.
 * 0.34.4: 0.34.3 failed to load ("map corrupted"): SimpleBot's Lua function had more than 200 locals. CSharp.lua
   caps the members it counts at ~195 but adds every non-private static READONLY field on top. Fix: the 18
   collections moved into the new class AiState, and SimpleBot's 11 public readonly collections are no longer
   'readonly' (mutable public statics are class-table members, not locals). Verified by compiling the 0.34.3
   war3map.lua with Lua 5.3; tools/ai/check_refs.py now estimates the locals per class.
Warcraft Legacies AI -- build 0.34.3 (hotfix).
 * 0.34.3: 18 static collections created in InitState -- CSharp.lua left static fields with initializers past
   ~55 per class nil, which broke portals, area clears and every bot's attack logic (v34-v34.2). Legion exit
   back beside Felwood; Legion's Argus buildings placed on searched open ground. Versions now 0.MINOR.PATCH.
Warcraft Legacies AI -- build v34.2 (robustness: isolated tick/commands/dump; area clears; links).
 * v34.2: every wave-tick subtask, summon step, chat command and dump section runs isolated (one error used
   to stop the gate sweep, -dump and -portals); gates swept first. Area clears (Oculus, Nexus). Highbank <->
   Southern Highlands, Nazmir <-> Kezan ship. Neutral bias 0.5. -help shortened (README.md has the list).
Warcraft Legacies AI -- build v34.1 (portal + summon fixes, Kul Tiras repair, Balor).
 * v34.1: portals owned by Neutral Extra (WL removes Neutral-Passive units from areas) + watchdog + per-pair
   try/catch; summon handling runs whatever completed the quest (polled), once, merge guaranteed; Kul Tiras'
   crashed Admiralty reward repaired (base rescued); Balor <-> W. Stranglethorn ship + Balor on the island
   graph; pinned log + PORTALS section in -dump; -portals pings every AI portal.
Warcraft Legacies AI -- build v34 (node system: islands, Kul Tiras, Argus hub, merge event; bug fixes).
 * v34: ship portals (real waygates, named, landing beside the other end) for the Kalimdor islands and Kul
   Tiras; Argus open from the start and linked to Northrend until the summon, then to Felwood and (WL's demon
   portal) Quel'Danas; the summon MERGES the graphs, home graph first. Bot Legion starts in Argus (workers ->
   buildings). The Sunwell capital now triggers the summon (once). Construction Sites upgraded (Stormwind
   City). Fallback events (Theramore, Scarlet Crusade) no longer auto-ordered. Fallback target respects the
   10-min lock. No naval techs. Illidan's Broken Isles grant removed.
Warcraft Legacies AI -- build v33 (tech pools, Ragnaros summon+kill, ship-portal test).
 * v33: two tech pools besides weapon/armor (unchanged): UNIT/ABILITY (casters + abilities, incl. stock
   abilities the auto-list missed) = 1 + 1 per 5 min + 1 per 2 CPs, stepped by level; BUILDING/MISC (free
   building upgrades, town halls first; then naval/flight) = 1 per 2 CPs. v32 caster schedule removed.
   Ragnaros: pedestal captured -> summoned -> killed for free by the bot's level-12 hero standing by.
   Legion exit back beside Felwood. -ship asset test for the Kul Tiras ship portals.
Warcraft Legacies AI -- build v32 (early quests by turn, starter buildings, tech split, lore rules).
 * v32: early quests force-completed for bots during turn N-1 of their expiry (WL turn counter), one per 3 s.
   Starter barracks + altar for every bot (workers become buildings). Upgrades split: techs (5-min timer +1 per
   2 CP captures), caster trainings (all, up to max level at 4/10/18 min), event researches (ordered when WC3
   allows, free; Fireland Invasion not before 15:00; plague left to WL). Stromgarde rule fixed. Cenarius stays
   dead for bots. Late-game quest rules (World-Shaman, Guardian, Line of Succession, Ascension). Ragnaros
   pedestal hero trip. Murmur kill target. Legion's Lordaeron capital + northern CPs handed to the Scourge.
Warcraft Legacies AI -- build v31 (target ranking, stuck detection, quest rules, Legion portal).
 * v31: frontier ranking -- neutral-only before 10 min, then nearest-to-army with a neutral bias; per-faction
   goal routing (Legion -> Nordrassil); stuck detection blacklists a target after 4 min without progress.
   Kill targets by unit type (Scourge -> Sapphiron 'ubdr'). Quest rules with conditions (capital lost, CP
   held by ally). WL's caster-less Demon Portal rebuilt off (0,0) + Antoran portal re-pointed; +3000 gold
   for a bot Legion on summon. Per-faction gold subsidy. CP grants (Illidan's Broken Isles).
Warcraft Legacies AI -- build v30 (neutral-CP fix, army anchor, bot-only waves, graph edits).
 * v30: IsEnemyCp ignores neutral players (their slot state reads PLAYING -> every creep CP was "enemy").
   Target selection anchors on the army centroid. Waves only run when a BOT is in the group (a human
   Kul Tiras got the fleet messages). Timed quest auto-complete for bots (AiConfig.TimedQuests).
Warcraft Legacies AI -- build v29 (defense rewrite).
 * v29: Rule 0 defense only fires for a DAMAGED owned anchor with >5 ENEMY-PLAYER ground units near it.
   Neutrals (creeps + ~1900 preplaced Neutral-Passive rescue units), allies and units on unwalkable terrain
   (ships) are ignored. Undamaged anchors are not scanned at all (removes most of the combat-tick load).
 * v28: graph walker skips invulnerable / Neutral-Passive CPs (quest-locked; can never be captured -> bots parked
   on them forever). Clash window + staging REMOVED: enemy frontiers are attacked directly (the 30s release
   window yo-yo'd armies back to the muster CP mid-march). Perma-death guard: heroes that died permanently
   (LegendaryHero.Died, Permanent=true) or carry WL's 'LEgo' perma-dies marker are never re-trained/revived.
   Diagnostics: per-bot BotDiag + per-wave WaveDiag + decision event log + per-subsystem op counters, read by
   AiDebug (-dump writes them to a file). Logic only WRITES diagnostics; it never branches on them.
 * v14: per-faction ordered attack march from AiConfig.Doctrine (coordinate waypoints via -xy, time-gated,
   ownership-aware, advances when a step is clear+held). Falls back to the generic picker when unfilled.
 * v13: bots get a flat gold subsidy each production service (they were gold-starved, not food-capped);
   mass to MinArmy=20 before attacking (bigger pushes); free hero revival for bots every 3 min.
 * v12: production now services ONE bot per tick (was all bots every 15s) -> the big load spike is gone.
   Attack-move is re-issued only when the target changes or every ~20s -> no more stop-and-go stutter.
 * v11: inspection moved to AiDebug.cs (own file, master const, per-player -debug1/2/3, default OFF).
   Deterministic op counters live in the logic here (near-free, always on). Control commands
   -botbreak/-prod/-atk stay here so they work even in a no-debug build.
 * v8-main: dropped the dev-only H00B vertical-gate constant (absent on main -> would not compile).
 * v9: area doctrine -- attack nearest reachable enemy/neutral CONTROL POINT first, then CAPITAL;
   Rule 0 defense (recall if >5 enemies near an owned anchor); home landmass taken from an owned
   capital/CP (fixes idle-at-portal, snaking, and the Druids l-1 hug). Replaces FindTarget's scan.
 * v10: bots train/revive heroes at owned Altars using faction-correct ids from AiConfig.cs
   (source-derived, no id spray). Gold-gated; WC3 hero-limit self-caps; faction absent -> skip.
   NEW FILE: AiConfig.cs must sit beside this file in the Ai/ folder -- copy BOTH into the build.
 * v8: one bot serviced per combat tick (round-robin); ~13x less enum/orders per second.
 * v8: chat toggles -botbreak (stop), -debug (readout mute), -prod, -atk.  Diagnostics kept.
 * QuestAutoComplete: at 2:00, completes every in-play faction's designated StartingQuest (humans + bots for
   now; flip computerOnly=true later to exclude humans -- that is the split point).
 * Capital-targeting for SCOURGE only: attack-moves toward the nearest reachable enemy/unowned CAPITAL
   (clears the yard; capital becomes takeable), instead of snaking through nearest hostile. Others unchanged.
 * everything from v6 (gate removal, gather-to-5, attack-move, hold-if-unknown-landmass, faction production, -xy, -fac).
```
