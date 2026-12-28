# Testing

How to build a test map, every chat command, the test kits, what to check and what to send after a game. What is to
be checked in the CURRENT build is in `docs/TODO.md`; this file is the how-to. Files of a game:
`Documents\Warcraft III\CustomMapData\ShatteredLegacies\`.

## Build

The map is built on Mac (git, build and playtest happen there; the Windows VM is the fallback).
`dotnet build src/WarcraftLegacies.CLI` alone does not compile the map's code -- build
`src/WarcraftLegacies.Source` first (the publish step also compiles C# to Lua):
```bash
dotnet build src/WarcraftLegacies.Source -c Debug
dotnet build src/WarcraftLegacies.CLI -c Debug
(cd src/WarcraftLegacies.CLI/bin/Debug/net10.0 && dotnet WarcraftLegacies.CLI.dll json-to-w3x publish WarcraftLegacies)
```
The published `.w3x` lands in `maps/published/`.

Windows VM fallback (Winboat; paste into PowerShell):
```powershell
$repo  = "C:\Users\leif\Desktop\Shared\WarcraftLegacies"
$start = Get-Date
dotnet build "$repo\src\WarcraftLegacies.CLI" -c Debug
cd "$repo\src\WarcraftLegacies.CLI\bin\Debug\net10.0"
dotnet WarcraftLegacies.CLI.dll json-to-w3x publish WarcraftLegacies
Get-ChildItem "$repo\maps\published\*.w3x" | Where-Object { $_.LastWriteTime -ge $start } | Copy-Item -Destination "C:\Users\leif\Desktop\Shared\" -Force -PassThru
cd $repo
```

### The patch 3.0 data and the classic variant (0.88.3, default since 0.89.2)

The normal build has the game data version "Forsaken Kingdom" plus the objects of
`mapdata/WarcraftLegacies/{UnitData,AbilityData,ItemData,BuffData}.patch3` (written by
`tools/shattered-legacies/content/patch3_catalog.py`, which rewrites both folders: change the script, not the files). These are
added after the object data migrations (War3Api.Object does not know 3.0 objects), so state every field there by hand.
`publish WarcraftLegacies --variant classic` builds `AzerothCoop-ShatteredLegacies-v<version>-classic.w3x` beside it, without the
3.0 data: normal inventory of six, no smith's equipment. Both work together with `--locale`.

## Release build or test build: the command switch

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

## Chat commands

Every command of the bot and of the fork's test tools. Warcraft Legacies' own player commands (`-cam`, `-share`,
`-unally`, ...) are in `src/WarcraftLegacies.Source/Commands/` and work as in WL.

Levels: **read** (everyone, cheap), **heavy** (single-human games only), **game-changing** ⚠ (host only in `HostOnly`).

| Command | Level | What it does |
|---|---|---|
| `-version` | always | Map name and bot build (works in every build, also with `Access = Off`) |
| `-help` | read | Version, command access and the most used commands |
| `-dump` | read | Full snapshot to `Documents\Warcraft III\CustomMapData\ShatteredLegacies\WLAI_dump_<time>.txt` |
| `-why` / `-why <pid>` | read | One line per bot (state, target, reason) / detailed trace for one bot |
| `-track` / `-track <pid>` / `-track off` | read | Unit trail (0.48.3): lists and pings the followed units / follows up to 8 units of that bot (default P11 Druids) / off. The dump's TRAIL section has every order, turnaround and death of them |
| `-portals` | read | Labels and pings every AI portal for 30 s; says whether the graphs are merged |
| `-heroes` / `-heroes <pid\|name\|stuck>` | read | Compact 2-bots-per-line hero overview fitting on screen (all bot heroes); pass `<pid\|name>` or `stuck` for detailed list + 30 s tags/pings |
| `-xy` | read | Position and landmass of your selected unit |
| `-id` | read | Type id, name, owner, position of your selected unit |
| `-fac` | read | Each bot's faction and its unit/building types per category |
| `-autodump` | heavy | Toggle: a dump every 5 minutes |
| `-edges` | heavy | Toggle: draws the ROUTE graph the bots use (0.82.0: blue/white `CLSB` walking, red `AFOD` closed by rocks, purple `MBUR` portals) |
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
| `-gold0` … `-gold200` | ⚠ | Override bot CP income share in percent (0.82.0; default follows voted difficulty: 100/87.5/75/60/40 %; Scourge/Legion x 150 %) |
| `-trace off\|freeze\|boundary\|turn\|spells\|all` | heavy | Diagnostics checkpoints to `WLAI_checkpoint.txt` (`AiDiag`): `freeze` = cheap checkpoints (turns, hero / L2+ casts, recalls, gate opens, hero and structure deaths, skill choices); `-autodump` switches it on. The others trace more and cost more (`all`: native details) |
| `-recall on\|off` | control | Emergency HQ teleport of bot armies (`AiRecall`, default on) |
| `-testkit [kits\|items\|foes\|flyers\|dalaran\|council\|marrowgar\|30 ...]` | control | Debug builds only: spawns test heroes / items / targets beside your camera (see "Test kits") |
| `-testtempt [status\|weaken\|offer\|chain\|accept\|refuse\|hakkar\|kj\|reset] [who]` | control | Debug builds only (0.85.0): drives the Legion's temptation slot and the Horde chain (see "Temptation test") |
| `-testlayout [status\|ungoro\|veil]` | control | Debug builds only (0.85.1): opens Un'Goro (turn 20) or fails the Veil of Uldum (Ahn'Qiraj holds the Throne + the Pinnacle, or falls) at once (see "Layout test") |
| `-demongates` | control | Debug builds only (0.88.3): wakes the Demon Gates of Outland; each further call upgrades the next one (hound, void, hound) |
| `-taxconvoy` | control | Debug builds only (0.82.0): sends a 5-mule Imperial Tax convoy of 500 gold now (Great Alliance standing, Stormwind in it) and starts the delivery window |
| `-autopilot` | always | Hands your faction to the bot and back (`src/WarcraftLegacies.Source/Ai/README.md`, "Playing with bots") |

## Test kits (`-testkit`, debug builds only)

`-testkit [option]` spawns beside the typing player's camera what a change needs, so one short session checks it
instead of a full game (`src/WarcraftLegacies.Source/ShatteredLegacies/Testing/TestKit.cs`; update its lists with
every port bundle):
- `kits` (default): the heroes / units whose abilities were ported from WL 5.0.4, level 10, full mana.
- `items`: the new / changed artifacts.
- `foes`: 8 Neutral Hostile footmen to cast on.
- `flyers` (0.82.0, C6): spawns a friendly Gryphon Rider (`hgry`, `umvt=foot`, `utar=air`) alongside a hostile Footman,
  Rifleman, Raider (Ensnare researched), and Crypt Fiend (Web researched), printing `UNIT_TYPE_FLYING` and `MoveType`.
- `dalaran`: the Power Generator with Antonidas beside it (Dalaran Shield), two Farmers + 1500 gold / 600 lumber for
  the two Way Gates, Teleportation researched, three Geomancers (caster teleport).
- `council`: The Dark Prophet (`OZxj`) and Lady Vashj (`Hvsh`) at level 10 with their skill points free. Type
  `-autopilot off` first, or the bot spends the points. Learn Wise Council by hand, level 1, then level 2 -- the
  0.80.0 freeze was the engine stuck on Wise Council of The Dark Prophet (`docs/LESSONS.md`). One hero per session:
  a freeze ends the session.
- `marrowgar` (0.88.3): Lord Marrowgar (`UZaa`) at level 10 with full mana and free skill points (learn every skill to
  level 2+ by hand before long games) alongside 8 hostile footmen to test Bone Spike (`Q`), Cold Flame (`W`), Bone
  Splice (`E`), innate Bone Armor, and Bone Storm (`R`).
- `30` (not in the classic variant): `-testkit 30` says whether the 3.0 data is active and lists the options: `heroes`,
  `units` (every new one, id in the name), `themes` (six test heroes that carry the new hero spells), `levi`, `garek`
  (ours beside the game's), `spells` (unit spells on three footmen), `explorers` (three heroes with bag and equipment as abilities, the fourth with the campaign's backpack item), `shop`
  (all items in 38 shops), `keep` (0.89.1), `items 1`..`items 10` (on the ground), `foes`, `clear`. Heroes are level 20.
  **Picking items**: after `shop`, everything you buy (or pick up from `items N`) goes on a list. `-testkit 30 keep` shows the
  last 12 and writes all of them with id, equipment type and shop to `kept_items.txt` in the log folder (the message names
  the path); `keep <id>` takes one off, `keep clear` empties the list. A full bag is no problem: drop it, it stays listed.
- **Brann** (0.89.1; most need a human on P18): `brann` (level 10 test hero), `dig <site>`, `routes`, `story [key]`,
  `post <code> [player]` (any contract, whatever the turn or the client's gold; e.g. `post TH-2 1`), `distress <player>`,
  `insurgency IN-3|IN-6|IN-7`, `boss b1|b2|b3 [tier]` or `boss b11`, `army 40`, `equip`, `bt1`..`bt10`, `titan` (V0-L7R-0N beside
  you), `feature hunt|endgame|naga` (switches that part on for this game; there is no off).

**Freeze lines** (`Ai/AiStall.cs`, not in release builds): an orange "FREEZE x s ..." names the bot task that took the
time, or says that it was outside the bot. Pausing the game or a window in the background can cause one too.

## Temptation test (`-testtempt`, debug builds only, 0.85.0)

`-testtempt <what> [who]` skips the waiting of the Legion's temptation slot (a weakened target, 500 gold, the 5 s
tick) and then runs the same Open / Resolve code as a real game
(`src/WarcraftLegacies.Source/ShatteredLegacies/Testing/TemptationTest.cs`). `who` = `orcs`, `tauren`, `trolls`,
`forsaken` or `scarlet`. Every answer is also written to the bot log.
- `status` (default): Kil'jaeden (on Argus / departed), the slot (free / offer pending / held by whom), each choice
  (closed / open / resolved) with its target, CPs and peak CPs, and the chain flags (orcs -> Legion, Tauren -> Night
  Elves, trolls -> Old Gods, Hakkar).
- `weaken <who>`: the target counts as weakened for 10 minutes. Within 5 s the offer button appears on the Legion's
  Hourglass (human Legion) or the Legion bot buys it with 500 gold -- this checks the real unlock path.
- `offer <who>` (orcs, forsaken, scarlet): opens the offer at once -- the target gets the Hourglass, the 90 s timer
  and Accept / Refuse; a bot target rolls after 6 s (35 %, 65 % when it has lost CPs). The Forsaken need Free Will.
- `chain`: opens D19 (Cenarius' Call, Tauren) and D20 (N'Zoth's Call, trolls) without the orcs accepting.
- `accept <who>` / `refuse <who>`: answers an open choice as if the target clicked it.
- `hakkar`: gives the trolls the reward of "Blood of the Soulflayer" without the ritual (Hakkar at Zul'Gurub, level 10;
  the quest itself stays open).
- `kj`: Kil'jaeden leaves Argus (as after Sunfury's "The Deceiver") -- the slot closes for good.
- `reset`: forgets the choices (NOT their effects: teams, heroes and exiles stay), so the same session can test again.

Suggested session (with the Legion, the orcs, the Tauren and the trolls in the game, `-autopilot off` on yours):
1. `-testtempt weaken orcs` -> the offer appears on the Legion's Hourglass within 5 s (or the Legion bot buys it).
2. `-testtempt accept orcs` -> Thrall becomes Neeru Fireblade where he stands, "The World-Shaman" fails, the orcs join
   the Legion's team, D19 and D20 open (timer dialogs).
3. `-testtempt refuse tauren`, `-testtempt accept trolls` -> Vol'jin into exile, the trolls on the Old Gods' team, the
   quest "Blood of the Soulflayer" appears; `-testtempt hakkar` -> Hakkar at Zul'Gurub.
4. `-testtempt status` -> the slot is held by the orcs; `-testtempt offer scarlet` must say "not free".
5. `-testtempt kj` -> Kil'jaeden gone, the slot closed; `-testtempt status` agrees.
6. In another session: `-testtempt offer scarlet` -> accept = Balnazzar replaces Saiden, Legion team; refuse = Saiden
   dies for good.

## Layout test (`-testlayout`, debug builds only, 0.85.1)

`-testlayout <what>` runs the south's two timed openings at once, through the code a real game runs
(`src/WarcraftLegacies.Source/ShatteredLegacies/Testing/LayoutTest.cs`); every answer also goes to the bot log.
- `status` (default): Un'Goro open / closed, the Veil of Uldum standing / gone, and whether Ahn'Qiraj holds both
  the Throne of the Four Winds and the Vortex Pinnacle (that breaks the veil, 0.85.2).
- `ungoro`: Un'Goro's eruption weakens (`UngoroCrater.Open`): the 15 rocks of its three passes die, the announcement
  shows, a boulder hits the crater every 4 s from then on.
- `veil`: the Veil of Uldum fails (`UldumVeil.Fail`): its 26 blockers die, the announcement shows.

Look at (first session, any faction near the south, `-autopilot off`):
1. At the start: Un'Goro's volcano throws boulders from its cone; within about two minutes they land all over the
   crater floor; they hurt every unit that is not magic immune (0.85.3) -- the crater's fire elementals are spared. The crater's tree wall is unbroken except the three passes, each closed by five
   rocks.
2. The veil: a line of golden shields from Un'Goro's rim to the sea between Uldum and Tanaris -- does it read as a
   titan barrier? (If not: another model for `BZv0`, `terrain/layout_0851.py` VEIL_MODEL.) Units cannot pass.
3. The aqir tunnel (the silithid archway <-> the cave in the hill) brings units from Ahn'Qiraj's terrace into Uldum;
   Uldum's other ways are closed. Ahn'Qiraj taking the Throne of the Four Winds and the Vortex Pinnacle (titan
   constructs guard both) breaks the veil.
4. `-testlayout ungoro` -> rocks die, a boulder hits anywhere in the crater every 4 s (120 per hit), structures and
   magic immune units are spared.
7. The yellow labels (0.85.3, `Terrain/AreaLabels.cs`): "Un'Goro Crater (Closed)" turns into "Un'Goro Crater" with
   `-testlayout ungoro`, "Uldum (Closed)" into "Uldum" with `-testlayout veil`; the dungeon gates read "(Closed)" until
   their fallback arrives; inside Azjol-Nerub the gate reads "Northrend".
5. `-testlayout veil` -> the shields die; units walk Uldum <-> Tanaris.
6. With `-autodump` before / after: the bot's rock groups for Un'Goro and the veil switch to open (routes through them
   appear in ROUTES' "Edges behind rocks").

## Testing a build

1. `-version` shows the map title and the expected bot build. 2. No `SYSTEM ERROR` text in
the first turns. 3. `-autodump` at the start; afterwards PINNED has no `TICK ERROR`/`FAILED` and "portals: 0
pair(s) created (always)" (0.50: no AI waygates any more; LOAD shows "ferries (0.50) on: 8 links"). 4. BOTS: states like `atk`/`cap`/`def`, real army sizes. 5. `-portals` shows all pairs;
after a summon the Demon Portal stands where the ritual was cast. The checks of the current build are in `docs/TODO.md`.

## Playtest protocol

- Empty `CustomMapData` first; Veteran; `-autodump`; 40 min (longer when possible). Autopilot allowed -- say which
  faction in the note.
- **Stopwatch**: write down the real time when the turn counter shows turn 5, 10, 20, 30, 40 (e.g. "t10 = 10:30").
  It goes into the note (0.46: `dump_summary.py --real`). It shows whether the game falls behind real time.
- Note which A/B assignment ran (`ab` or `ab2`); the next game uses the other one.
- If you take control of units: does an order start at once or after 1-2 s? (Compare with the latency probe.)

- Multiplayer: after every change to code that runs in the first minute, one game with two clients up to minute 2.

## After a game: what to send

- The dumps (`WLAI_dump_*.txt`, with `-autodump` every 5 min), `WLAI_heartbeat.txt`, `WLAI_checkpoint.txt`,
  `WLAI_reentry.txt` from the folder above.
- `War3Log.txt` when something looked wrong (`Documents\Warcraft III\Logs\`).
- What you saw: screenshots, `-xy` / `-id` readouts, the stopwatch notes.
- After a freeze: the post-mortem report first (below).

## The dump file

`call Preload( "…" )` wraps every line — send the file as it is. Sections:
**ERRORS** (0.91.0: the first `TICK ERROR` of every task, never pushed out — read first), **PINNED** (one-off events, `TICK ERROR`/`FAILED` lines), **UNITS** (units per player, orders), **TEAMS** (CPs per team), **TRAINED** (what each bot trained / never trained), **PORTALS**, **LOAD** (units touched per tick,
the multiplayer lag indicator; since 0.40 also the scheduler, orders by distance and one line per periodic task; since
0.41-0.44 the army orders line (change / idle-away / rest / refill / exit, chains, stalled %), switches per bot, bot
income paid), **ROUTES** (0.42+: per bot target / score / front / next node; waygates, creep camps, gather counters),
**SPELLS** (0.70: casts per bot / spell, big-fight checks, refusals, re-chains), **BOTS** (target, reason, frontiers, army by landmass, heroes),
**PERMADEAD**, **EVENT LOG** (last 300 changes), **TURNAROUNDS** / **TRAIL**, **NODES** (0.91.0: WAVES and EDGES are gone).

Reading one dump in full (the lines are wrapped in `call Preload`):
```
python3 -c "import re,sys;[print(m.group(1)) for l in open(sys.argv[1],errors='replace') for m in [re.match(r'\s*call Preload\( \"(.*)\" \)',l)] if m]" dump.txt
```
The header shows the build -- ignore dumps of another build. The dump wraps lines at ~180 characters (`  ~`
continuation). Read **ERRORS** and **PINNED** first, then **BOTS**, **TEAMS**, **PORTALS**, **EVENT LOG**.

## Measuring a game

`python3 tools/shattered-legacies/ai/dump_summary.py <the game's WLAI_*.txt files> --append "<note>"` writes a short summary (units,
orders/min, LOAD, errors at 10/20/30/45 min) to `src/WarcraftLegacies.Source/Ai/MEASUREMENTS.md`, so the numbers stay in the repo. Details there.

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
(this found the 0.80.0 freeze: Wise Council, `docs/LESSONS.md` "Engine freezes"). Then close the game and send
`freeze_postmortem_*/report.txt` with the files below. Everything else:
`tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md`.

With `-autodump` on (it also switches on `-trace freeze`), `CustomMapData\ShatteredLegacies\` holds
`WLAI_heartbeat.txt` (every 2 s: time, units on the map, orders per minute, errors, recall / gates, last casts and
tasks), `WLAI_checkpoint.txt` (turns, casts, deaths, skill choices up to the last second), `WLAI_reentry.txt` and the
dumps.

If a freeze comes back and the dead stack does not name the cause, halve the suspects, one game each:
1. `-botbreak` at 0:00 (pauses EVERY bot task -- the map runs with the fork's content and WL, without bot logic;
   heartbeat "botbreak=1"). Freezes too = map / fork / WL, not the bot. No freeze = the bot.
2. Bot: `-recall off`, then `-spells off` (one switch per game). A freeze that goes away with a switch names the
   subsystem.
3. Map: the heartbeat's "task" lines name the last fork task that ran (every fork timer is a scheduler task); a game
   without the faction of that task.

A freeze that comes with a cast of Deathwing in the heartbeat's "cast" lines: say so (his Searing Breath had a 0-s
interval once; `check_ability_levels.py` finds no other case).

## 0.83.3 checks

- **Build**: the map builds again (the War3Net PathingType error of 0.83.2 is gone). Flyers still follow the ground
  (the 0.83.2 checks below).
- **Hero skills**: in a long game with fallbacks, the dump's HERO_SKILLS section: no bot hero sits on unspent points
  (`pts=` above 0 with no skills listed) -- the Defias, Centaur, Ethereals, Aldor and Old God heroes have skills.
- **Summons**: an Eredar Summoner (Legion) or another summoner of a bot in a fight: it summons (`-spells` dump: the
  SPELLS section lists "Summon Minion" with casts). `-trace` counts every cast.
- **Revives**: the dump's TRAINED block: no "altar job ... age=" above about 210 s; a bot without an altar (Defias,
  Centaur) gets its heroes back for free ("hero revive: ... back for free" in the event log).
- **Production**: the BOTS line's `prod=` -- a bot with a big bank and a small army shows why it trains nothing (send
  the dump if it is the Sunfury again).
- Offline: `tools/shattered-legacies/compile_check.sh` ends with the unflyable check: "0 with unknown bits".

## 0.83.2 checks

- **Flyers follow the ground**: `-testkit flyers` beside a coast or a cliff. Order the Gryphon Rider across the water
  and up a cliff: it flies around (shore, ramp, bridge) or stops at the edge, never over. It still flies over trees.
  The Footman cannot hit it until the Raider's Ensnare or the Crypt Fiend's Web pulls it down; the Rifleman hits it.
- **Airships**: the Goblin Zeppelin from the test kit, ordered across the sea, flies straight over it (smooth, facing
  its way) and lands on the far side; a new order mid-flight stops the flight. Ebon Blade: Acherus, once risen, flies
  over the sea the same way; rooted (landed) it does not move. Kezan: the Trading Zeppelins reach the goblin towns
  over the sea and pay on their return (`Kezan trade` on the scoreboard grows).
- **Bots**: a bot with flyers on an island (Zandalari, Kul Tiras, Night Elves on Teldrassil) gets them across by its
  ferry; no flyer hangs over the sea at a shore for minutes.
- **Spells with dummies** near cliffs and coasts (any dummy-cast spell -- e.g. Dalaran's, the Scourge's ice block):
  the effect lands where it was aimed.
- **Decor**: Alexstrasza chained over Grim Batol stays at her spot; flying creeps (dragons on the mountains) may have
  moved a little at the start -- report any that look wrong.
- Offline: `python3 tools/shattered-legacies/terrain/unflyable.py --check` -- 0 unwalkable cells still flyable.

## 0.83.1 checks

- **Deadmines**: start as Stormwind and lose Stormwind Keep (or `-testkit` the Defias). The Hideout and the Smugglers'
  Den stand in the open middle hall, the levies muster below them. The arena is twice as long and taller; walk in
  through the east doorway: the first unit inside is the challenger, a second one is pushed out. Shoot the champion
  from outside the walls and from inside with a second unit: no damage. The first champion is level 1; kill him and
  check the next one is level 2. The fence between the Deadmines and Ironclad Cove has no gap at either end.
- **Grizzlemaw**: the stump at 5216, 18592 looks like before 0.83.0 (a stump, not a tree) and can still be clicked
  (selection circle on the stump); bring the Claw of Ursoc and check the Furbolgs get it.
- **Atal'Dazar & Kaja'mite Works**: both are red (Neutral Hostile) from the start and stand exactly where the old
  doodads stood (compare with a 0.82 replay or screenshot); attack one down and check the capture.
- **Azjol-Nerub**: the Icecrown door is at the ruined archway on the west side (-19923, -28970); use it both ways.
  The Nerubian Tunnels are blocked by rocks at the Azjol-Nerub end until Ahn'Qiraj finishes "The Sundered Tunnels";
  then both ends open.
- **Twilight's Hammer**: at the start the Elven Gate in the Grim Batol pass is the cult's and open (bot). Lose
  everything but keep Cho'gall alive: the fallback offer comes once the Twilight Citadel is not the cult's.
- **Fel Horde**: an allied unit in Shadowmoon Valley completes "Ash and Smoke"'s first objective; the Shadowmoon
  Valley CP is attackable from minute 0. Drink at the Fountain of Blood, channel 3 minutes: Mannoroth appears, is
  yours and can act (not stunned). The Fountain of Blood is red and shows its info ability.
- **Ethereals**: the fallback brings no Marin Noggenfogger.
- **Satyrnaar** stands against the hill north of the glade (-14360, 7088). After the Legion's summon, a Legion bot on
  Argus that uses the north teleporter arrives at Satyrnaar, not in Northrend (dump: `Legion teleporters open (...,
  north -> Satyrnaar)`).
- **Kezan**: the Oil Supply trains a Builder; a Kezan bot without builders trains two.
- **Sunfury** after a mid-game fallback: the Artificer's Court and the Ancient Pool can be built; the bot trains units.
- **Portal to Argus**: once open it stands at the Eye of Sargeras' spot inside the Tomb (not at the entrance), also
  while the Tomb is still sealed.
- **Taxation**: no `TICK ERROR in tax mule death` in `WLAI_heartbeat.txt` after a mule dies.
- **Hero revives (bots)**: kill a bot's hero (Quel'thalas' Sylvanas by a non-Scourge faction, a fallback faction's
  hero, e.g. Kezan's Gallywix): it comes back at the altar, or -- if the altar does not bring it -- for free after
  30 s + 8 s per level (at most 150 s) at an altar / town hall / building. The event log shows `hero revive: ...`,
  the dump's altar line `free revives=N`. Sylvanas slain by the Scourge stays dead for Quel'thalas.
- **Bribe**: Kazzak, Xavius, Turalyon, Sapphiron and the tax mules cannot be bribed (the cast stops with a message).

## 0.82.0 checks

- **Bot build order & economy (I9 / C7 / I3 / Difficulty)**:
  - Run a 20+ min `-autodump` game on **Recruit (70%)** and **Warlord (100%)**.
  - Check dump header `difficulty=Recruit(70%)` / `Warlord(100%)` and per-bot `gold=70%x100%` / `gold=85%x150%` (a human
    on `-autopilot` must show `gold=100%`).
  - Verify every bot (especially Scourge, Druids, Twilight's Hammer, Sunfury) builds its first Barracks early, does not
    loop on Ziggurats/farms, builds 2x military producers (Barracks -> casters/specialists) + Altar + 1x utility
    buildings, scales farms on demand up to `FoodCapCeiling`, and revives/trains heroes late game (Twilight bot trains
    Cho'gall/Azil/Ignacious/Feludius, never Deathwing at the altar).
  - Verify caster trainings and castable unit spells unlock ahead of passive upgrades even on Recruit.
- **Gates (I1)**:
  - Before and after unlocking Stormwind City, select Stormwind's main gate (`h00L`) and run `-id`: verify it prints
    `gate=OPEN walkable=1` AND visually displays open (`death alternate`) rather than closed. Close a player-owned gate
    by hand and verify `-id` reports `gate=CLOSED walkable=0` and units cannot walk through it.
- **`-edges` (I2)**:
  - Run `-edges`: verify walking edges are blue/white (`CLSB`), rock-blocked edges are red (`AFOD`), and portal edges
    are purple (`MBUR`). Break or seal a rock group (e.g. Thandol Span truce) and confirm edge color updates live.
- **Imperial Tax & Thandol Span (C12 + bot vote delay)**:
  - Confirm ZERO rocks stand on the Thandol Span at minute 0 (no death animation on start) and armies walk across freely.
  - With all-bot southern kingdoms, confirm bot Great Alliance votes wait until ~2:05 (after the 1:04 announcement).
  - As human Stormwind (holding the alliance): confirm first 5-mule convoy departs at minute 5, scoreboard shows `0/6`
    delivery window, Stormwind Keep (`h00X`) and Castle (`h06N`) offer 100g Replacement Tax Mules (`nZu0`) capped to the
    missing count, killing a mule as an enemy awards only its carried gold (no 250g Tax Coin; allies/payers get 0), and
    delivering `< 6` mules by minute 15 breaks the Great Alliance and seals the Thandol Span with 14 gapless rocks (try
    walking units around both sides of the bridge deck).
- **Dalaran soft fallback (C11 / I13)**:
  - Let Jaina die and destroy the Violet Citadel: verify Dalaran's Hourglass unlocks `"Fallback: Theramore"` (auto-runs
    for bot Dalaran), rescues Theramore + Jaina's Sanctum (conquest seat active), revives Jaina at Theramore (unless
    permanently dead), and leaves Dalaran's faction & roster intact.
- **Forsaken split & Vengeance Landing (C2 / N14)**:
  - On Arthas's path as human Quel'thalas: kill Sylvanas before `"The Culling"` -> she dies permanently at once, split
    waits until `"The Culling"` completes (or fails via `"Line of Succession"`), then a 3-minute `"Forsaken Betrayal"`
    timer bar appears. Let it expire -> human stays Quel'thalas (Sunfury fallback still available) while a bot Forsaken
    spawns at **Vengeance Landing** (`6784, 15360`, Howling Fjord) with an indestructible worker-training HQ.
  - Complete `"The Throne of Lordaeron"` -> only the Undercity building (`hZf7`) stays indestructible, Vengeance Landing
    becomes attackable, and the Undercity CP becomes the Forsaken's conquerable seat.
- **The Hour of Madness (N10)**:
  - As Twilight's Hammer: build 3 Whispering Obelisks (`oZu4`), charge them (3 Deepholm sacrifices or 5 turns holding a
    CP), awaken Deathwing, hold Grim Batol -> `"The Hour of Madness"` unlocks at the Hourglass (auto for bot) and
    converts ~10% of non-hero/non-building/non-summon/non-cargo player units within range (including Twilight's) to
    Neutral Hostile smoothly in batches without hitching.
- **Walking flyers 1-unit test (C6)**:
  - Run `-testkit flyers`: verify `hgry` follows ground paths (cannot cross cliffs/water), Footman cannot hit it until
    netted, Rifleman hits it, Raider Ensnare and Crypt Fiend Web pull it down so Footman hits it, and check animation &
    body-blocking in narrow passes.
- **Multiplayer start check**: two clients up to minute 2 (verify zero desync from first-minute changes).

## 0.81.4 checks

- **Deadmines Arena**: the fences stand upright and close the arena; the only way in is the gap in the east fence.
  One unit fights Brutus, a second one is pushed out through the gap; ranged attacks from outside the fences do no
  damage to him; below half his life he casts Bloodlust.
- **Defias**: every unit and hero shows Plunder (no Pillage); hitting units and buildings gives gold (half of the
  damage to buildings, a tenth to units); "The Stonemasons' Due" counts it. The Enforcer, the Assassin, the Conjurer
  and the Demolitionist have their two abilities (enough mana). The Hideout and the Smugglers' Den stand in the south
  hall, cannot be destroyed; the turn's bandits appear at the Hideout, a Conjurer and a Demolitionist at the Den; the
  Den sells its items to the Defias' heroes.
- **Sargeras portal**: take the Eye of Sargeras -> the portal pair appears (Tomb, Argus north-east), works both ways.
- **Legion fallback**: an enemy of the Legion takes Nath'raxas Hold before the summon -> the Legion's turning point
  fires (the Draenei fallback); after the summon only the Legion Stronghold counts.
- **Team victory**: `-testkit` / a long game: the first team with 11 members -> the announcement once, the box
  "Winner: <team>" under the scoreboard, the game goes on. No Control Point victory any more.
- **Dalaran**: train Earth Golems, complete "Crystalsong Forest" -> they become Crystal Golems; never more than 6.
- **Forsaken**: "Plague Research" first pays -> an Undertaker appears at the Graveyard (or the hero), up to 3 can be
  trained there (35 gold); near corpses they loot 10 gold every 5 s (floating "+10"), at most 150 gold a minute.

## 0.81.3 checks

- **Deepholm**: walk base -> ritual circle -> lane 1 -> lane 2 -> lane 3 -> Lorthuna's Gate -> exit; every hill only from
  the lane nearer the base, no ramp elsewhere (north-west of the forge either). The Silithid building is gone.
- **Deathwing**: units of the cult in the circle are sacrificed every 12 s (red beam, blood, the bar fills, he glows
  redder); he does not wake before turn 30; he wakes with the bar's share of his life; heals and regeneration do
  nothing to him, no inventory, spells of allies fail. Not green any more.
- **Ritual of the Rift** (quest): Lorthuna's Gate held + a hero 30 s in the rune circle -> the gate opens both ways.
  The Hour of Twilight after the ritual pays 2,000 gold, before it spawns him at Grim Batol.
- **Azjol-Nerub**: walk through the east arch to the gate hall; both rune doors work both ways (Sapphiron's gate,
  Icecrown Glacier's wall). The Spider Throne is twice as big; Nezar'Azret fights by it (spiderlings below half, the Orb
  of Venom). Scourge: 6 crypt fiends, no limit with the throne; War of the Spider does not expire. Ahn'Qiraj with the
  throne: 3 spider lords.
- **Nerubian Tunnels**: the dig starts only after Nordrassil (War of the Shifting Sands); 4 units at the wall for 90 s
  open the rocks; the waystones speed Ahn'Qiraj's units in their stretch, nobody else. Reunited Azj'Aqir: +10% attack
  speed and +1 armour on all their units (also new ones).
- **Furbolgs**: enter through the cave by Nordrassil; the lodge inside trains 3 wisps that gather from the den's trees;
  the researches give their abilities; Furbolgs have Maul; the turn's furbolgs appear inside. The Claw's bonus changes
  with its holder. Seeds of Vordrassil (sapling in the den) -> The Bear Gods Awaken (Ursoc and Ursol). Nafien's totem is
  visible; his roots catch up to 4 more enemies.
- **Exodar**: no water outside, the deck round the airlock; arriving and leaving still work.
- **Orgrimmar portal**: Orcish Horde holds Dragonmaw Port -> the research at the Hourglass -> the portals at the port
  and before Orgrimmar work both ways. The Old Gods rift does not open any more.

## 0.81.2 checks

- **Twilight's Hammer start** (P20): the camp stands in Deepholm's Stonecore, the camera there, the Deepholm Core is
  theirs, the War Camp and Dragon Hatchery come to them. The rift is shut until they hold Lorthuna's Gate AND researched
  Ritual of the Rift at a hall (greyed out before). Then the gate opens both ways, the ritual circle works. Bot: does it
  walk to Lorthuna's Gate and get out?
- **Return to the Highlands**: the citadel in the Southern Highlands cannot be hurt; holding the Southern Highlands CP
  gives it (and the pass's gate) to the cult.
- **Deepholm terrain**: every plateau has a ramp, no narrow corners, nothing stands in the corridors' middle. The
  Ny'alotha end of the passage looks like an entrance; the seal rocks cannot be damaged.
- **Azjol-Nerub**: walk from the tunnels' end hall into it (the Gilded Gate). Its door: the circle by the east arch <->
  the Icecrown gate beside Sapphiron -- both ways from the start. Walls all round, no gap to the void. The Spider Throne
  cannot be hurt until War of the Spider (Scourge, now with the Azjol-Nerub CP) or Reclaim Azjol-Nerub (Ahn'Qiraj, after
  The Sundered Tunnels on turn 16) gives it; it trains nerubians (limits 12/6/4/4).
- **Moved dungeons**: the Deadmines (north-west corner: gate, arena event, the Defias start), the Undercity (gate,
  buildings), the Exodar (inside, airlock, slipstreams) -- nothing in walls or void.
- **Forest line**: Mannoroth's spot is free of trees; after his death the Orcish Horde sees Fell the Ashenvale Line at
  the Hourglass; it opens a gap in the middle; bots path through it afterwards.
- **Scarlet Harbour**: the CP and its murlocs on the island; the Crimson Cathedral there (hidden until its quest).

## 0.81.1 void checks

- **Every moved dungeon** (Undercity, Nazjatar, Shadowforge, the Deadmines, the Timbermaw Hold, the Exodar): play or
  `-testkit` its fallback (or open its gate) -- you arrive inside, at the gate; its CPs, creeps and buildings are in
  place, nothing stands in the void or in a wall. The Deadmines arena event and the Undercity's gate work. Nazjatar's
  naga spawn inside. The Exodar's base unlock and its slipstreams to Argus / Tempest Keep work.
- **Deepholm**: arrive in the exit chamber (north); walk to Deathwing (south) through the hub -- all four hills can be
  climbed; the rocks on Deathwing's Rise's short ramp can be broken. The sacrifice ritual and the Deepholm Core work.
  The passage's end at Ny'alotha is closed: the rocks cannot be damaged (also not by siege).
- **The Nerubian Tunnels**: from Ahn'Qiraj's west side, the rock row cannot be damaged. Camera into the tunnels
  (`-cam`): the long L, nothing floats or sinks.
- **The forest line** (north-south now): no ground unit gets from Astranaar's side to Mannoroth's side through it;
  siege / splash do not hurt the trees. Bots go around it.
- **The water**: straight void edges around the Scarlet island and along Kalimdor's west coast; ships do not get stuck
  at the new edges.
- **The void gaps**: from Argus look at Nazjatar (768 apart), from the Azuremyst coast at the Timbermaw Hold -- units
  must not see or hit across.

## 0.81.0 terrain checks

- **Deepholm** (turn 15, or `-testkit` / a Twilight's Hammer game): go through the rift -- you arrive in the exit
  chamber in the far north. Walk to Deathwing in the Stonecore (south): the way winds through the Temple of Earth;
  no straight run. The sacrifice ritual and the Deepholm Core work as before (both moved). Try to build in a corridor
  (refused) and in a chamber (allowed).
- **Scarlet Harbour**: walk from the Crimson Cathedral west over the ford onto the island; the basin is buildable, the
  ring of hills is not; ships land only in the bay / the ford. Look at it from the sea side (cliffs, no gaps).
- **The forest line**: south of Astranaar no ground unit gets through; siege / splash do not hurt the trees; the west
  corridor (Stonetalon) and the east corridor (the Orgrimmar road) are open. Bots: Horde and Sentinels armies use the
  corridors and do not stick at the trees.
- **Azjol-Nerub** (not reachable yet): camera there (`-cam` or a debug teleport) -- the Upper City, the caverns and
  the three ways down into the 24p halls; nothing floats or sinks.

## 0.80.6.1 placement checks

- Select the statue by the Siege Foundry. Capture the CP as another player after the Dark Iron arrive and check
  the owner and armour aura on a nearby friendly unit.
- At turn 15 watch the rift open under the Twilight Highlands arch. Send a ground unit through and back.
  In Deepholm check all four smiths move while their beams are up, a troop sacrifice raises Deathwing's health,
  and awakening removes smiths and beams.
- Click the large Maw by the tentacles near Grim Batol. Approach with an enemy ground unit and check the warning,
  eruption and tentacle. Kill the Maw and check that its model and attacks disappear.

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
- `python3 tools/shattered-legacies/content/food_rules.py [--check]` — heroes cost no food (`ufoo` 0) and every CP's
  tooltip names the food cap rule (0.80.5, `Rules/FoodCap.cs`); run after any generator that writes heroes or CPs.
- `python3 tools/shattered-legacies/ai/gen_upgrade_reqs.py [--check]` — regenerates `AiUpgradeReqs.g.cs` (requirements per
  level of the bots' free researches) and fails on a list entry in `AiUpgrades.cs` that a quest sets, asks for or
  gates; `--check` also fails when the file is stale. Run after changing `AiUpgrades.cs` or upgrade data.
- `python3 tools/shattered-legacies/ai/gen_ai_data.py` — regenerates `AiData.g.cs` (train lists, hero skills ...) from WL's data
  (and the fork's own production data, handed over through `AiApi.AddProductionData`); run after every WL update, then
  rebuild.
- `python3 tools/shattered-legacies/ai/render_map.py [--regions]` — draws terrain, CPs and the route graph to `tools/shattered-legacies/ai/out/route_map.png`
  (for discussing the graph; run after `gen_routes.py`).
- `python3 tools/shattered-legacies/ai/gen_routes.py` — regenerates the route graph `AiRoutes.g.cs` from map data (CPs, pathing,
  trees, rocks) and writes the report `Ai/ROUTES.md`; run after map changes. `--without <ids>` shows the graph as if
  those CPs did not exist.
- `python3 tools/shattered-legacies/ai/unit_scan.py [faction|--summary]` — which units/heroes each faction has and whether the AI can
  train them (with the reason / the unlocking quest). Compare with the dump's TRAINED section.
- `python3 tools/shattered-legacies/ai/map_query.py walk X Y` (also `near`, `area`, `find`, `around`, `rect`) — checks coordinates
  against the map's source data (terrain pathing, preplaced units, `Regions.X`) before they go into `AiConfig.cs`.

**CSharp.lua limits to remember:** all static members of a class become locals of one Lua function (limit 200),
and non-private static `readonly` fields are added uncounted; initialized static fields past ~55 per class stay
`nil`. Keep classes small; shared state as `internal static` without `readonly`.

WL's own tests (`test/`: `MacroTools.Tests`, `WarcraftLegacies.Map.Tests` for map data rules,
`WarcraftLegacies.Source.Tests`) are xUnit projects: `dotnet test` (needs NuGet -- works on Mac, in the Windows VM
fallback, and in the sbx sandbox; `WarcraftLegacies.Map.Tests` requires `dotnet build src/WarcraftLegacies.Source`
first so its `MapTestFixture` can compile C# to Lua against `WCSharp`). In game, WL's `RuntimeIntegrityChecker`
(`src/WarcraftLegacies.Source/Testing/`) reports misconfigured objects at startup.
