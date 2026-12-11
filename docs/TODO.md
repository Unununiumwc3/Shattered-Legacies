# TODO

Open work and checks only. `[you]` = needs a decision or in-game data from the maintainer, `[ai]` = implementation
work. A finished item is deleted here and recorded in `CHANGELOG.md`; designs and ideas go to `docs/DESIGN.md`; how to
test: `docs/TESTING.md`. The older lists (playtest lists 0.46 - 0.72, phase plans, old bug lists) are in
`docs/history/TODO-archive.md` -- partly reviewed in 0.80.3, see "Next round". Current version: 0.81.3.

**Categories** (0.80.3): *bug, cause found* (ready to fix) -- *bug, to investigate* -- *concept, mostly complete*
(direction set, details may change while building; no concept here is complete) -- *concept, needs more thought* --
*tools and measurement*. Marks: *decided* = the maintainer said so; *default* = proposed, accepted unless changed;
*open* = still to decide. "Notes" describe the code as of 0.80.2. Items keep their IDs (B1, I3, C4 ...).

**Order**: "Check now" (the 0.80.5 playtest first: Great Alliance fixes, food cap, difficulty) -> I1-I19 (one game
with `-autodump`) -> T1 / T2 (the measurements; C4, the difficulty, is built) -> the concepts -> N items.

## Check now (0.80.1)

- [you] **Wise Council, bot path** (2 min): `-testkit council` with autopilot ON -- the bot spends the points of The
  Dark Prophet and Lady Vashj; Wise Council must stay unlearned, the game must not freeze, and `WLAI_checkpoint.txt`
  shows `op=learn hero=OZxj` lines (with `-trace freeze` or `-autodump` on). If the points stay unspent, the spawn's
  level-up did not reach the bot -- then this check cannot be done this way; say so.
- [you] **Wise Council, players** (2 min): `-autopilot off`, `-testkit council`; learn Wise Council by hand on The
  Dark Prophet, level 1, then level 2; then on Lady Vashj (one hero per session). A freeze here = human players are hit
  too: `A033` / `A0OF` need a non-item base (e.g. a unit ability + the effect in C#).
- [you] **A full game with The Dark Prophet in it**, with `-autodump`, well past 53 min. The 0.80.1 game ran past 60
  min, but `WLAI_checkpoint.txt` had no `op=learn hero=OZxj` line: he never came into play (the Zandalari are the
  Orcish Horde's fallback) or never levelled -- no evidence yet. A freeze anyway: do NOT close the game, run the
  post-mortem (`docs/TESTING.md`, "If the game freezes").
- [ai] Once these are in: players hit -> rebuild `A033` / `A0OF`; not hit -> `docs/LESSONS.md` "Open" stays open
  (why only this skill and hero).
- [you] War3Log: are the `model creation failed - ` lines with an empty path gone (0.80.1 guards three sources)? If
  not, how often -- the source is then elsewhere (fork code).
- [you] The 0.80.0 playtest items:
  - Gates: every gate a bot owns stands open -- from the start, after a capture, and gates that spawn later in
    the game; a gate a player owns is his to switch (he can still use a bot ally's open gate). Armies (yours and the
    bots') pass Stormwind's / Quel'thalas' / Lordaeron's gates; nobody gets stuck in a gate that closes. Heartbeat
    line "gates": "closed now (N of bots)" stays at 0 of bots; "closed again" counts players' and bots' switches.
  - Fork content on the scheduler (0.91.0: 46 repeating timers -> `AiApi.Every`): Kezan oil / trade / slave camps
    / bombers, Quilboar plague, Deepholm, Maw of Madness, Acherus flight, Centaur wind rush / blood feast, Ashtongue,
    Garithos, Amnennar, Hourglass and the objectives behave as in 0.90.2 (same periods, rounded to 0.25 s).
  - Recall: at most 24 own + 24 allied units per call (heroes first), none left on a hill they cannot leave (dump
    line "recall": "put back on the landing level").
  - Nafien's Bear's Charge no longer ends on a cliff the bear cannot leave.
  - One multiplayer game with two clients up to minute 2 (the 0.90.1 start drop) -- 0.91.0 changes code that
    runs in the first minute (the fork's timers, the log folder, the gates).
- [you] **0.80.6 -- the crash on the easiest level (0.80.5)**: not reproduced here (no build in the sandbox). If a
  game still crashes: say whether WC3 closes (an error window?) or freezes, the minute, the difficulty, and send
  `War3Log.txt` + `WLAI_checkpoint.txt` / `WLAI_heartbeat.txt` (a freeze: the post-mortem first, `docs/TESTING.md`).
  0.80.6 removed the two suspects (paid heroes / revives, negative bot gold). Try Recruit and Veteran once each.
- [you] **0.80.6 -- tax convoy**: as Stormwind, keep the alliance: at 20:00 "The Thandol Span is open" and at once a
  gold ping at Stormwind (the convoy: three Pack Horses) and a red ping (the Defias ambush, visible); the gold ping
  follows the convoy every 20 s. `-taxconvoy` works in debug builds only (a release build answers that access is
  off).
- [you] **0.80.5 -- the fixes** (`CHANGELOG.md`):
  - The tax: the scoreboard line "Imperial Tax: N gold in the chest, ..." while the Great Alliance stands; the first
    convoy (three Pack Horses) leaves at the 4-turn mark after 20:00 with an ambush pinged red. Without waiting:
    `-taxconvoy` (debug build) sends one at once. A Lordaeron that becomes the Scarlet Crusade keeps receiving it.
    NOTE: with all three southern kingdoms as bots the alliance breaks at about 1:05 -- then there is no tax at all
    (see "Next round").
  - Recall: during the truce no bot of the other side sends help (Dalaran's troops no longer go to Ironforge).
  - Scarlet Crusade: Tyr's Hand, Capital Palace and Stratholme Castle lost -> its Hourglass offers "Fallback:
    Gilneas" (a bot takes it).
  - Twilight's Hammer: Grim Batol never taken, the Great Hall lost, Cho'gall dead or never trained -> "Fallback:
    Dragonmaw" (also when Cho'gall was never trained).
- [you] **0.80.5 -- food cap and difficulty (C4)**:
  - Scoreboard: a food column (farm icon) -- 50 + 5 per CP held, at most the faction's maximum (200; 250 Legion /
    Scourge / Fel Horde / Illidari / Sunfury; 60 Centaur / Harpies). The food counter in the top bar stops there
    however many farms you build; a CP's tooltip names the rule.
  - Heroes cost no food (training and revive, all factions, also the fork's).
  - The vote at 0:49: "Bot difficulty (hardest first)": Warlord, Commander, Veteran (default), Soldier, Recruit; after
    it one line lists what the bots get. Dump header: `difficulty=<name>`. Warlord should feel like the old Recruit;
    0.80.6: every level keeps free heroes and revives, only the tech comes slower.
  - Afterwards (C4): is the late game still too crowded (units on the map in the heartbeat)? Compare Warlord with
    Veteran and Recruit.
- [you] **0.80.4 -- the Great Alliance (C1)**, one game as a southern kingdom (Stormwind is best: it sends the tax):
  - At the start the scoreboard shows "Great Alliance" with Lordaeron, Dalaran, Quel'thalas, Stormwind, Ironforge,
    Kul Tiras (no North / South Alliance rows); they share vision; the announcement comes at about 1:04.
  - Your Hourglass shows "Leave the Great Alliance" (button top right); the northern kingdoms' Hourglasses do not.
    The bots' votes are announced ("votes to leave ... (n of m)") within seconds of the Hourglass appearing.
  - Do not vote: the alliance holds. The Thandol Span stays closed until 20:00, then the rocks go
    ("The Thandol Span is open"). The tax: the first convoy -- three Pack Horses of Stormwind -- leaves at the next
    4-turn mark after 20:00; the ambush site is pinged red and visible; each horse that reaches Dalaran pays Lordaeron
    its third; killing all three drops the Tax Coin.
  - Vote: the alliance breaks -- North / South Alliance on the scoreboard, a "Truce" bar at the top (15 min before
    30:00, 10 min after), still allied but no shared vision, stones on the Thandol Span (units on it put down at their
    end), horses on the way turn back (gold to Stormwind), the chest goes back to its payers. When the bar runs out:
    war, the stones go, the lore announcement.
  - With all three southern kingdoms as bots (any other slot): the alliance breaks at about 1:05 and the truce runs
    until 20:00 -- then war, the span open.
  - Bot log / dump: "great alliance: formed with 6 factions", "voted to leave", "broken at ... truce until ...",
    "truce over"; "thandol: the span is open / sealed"; "gate 'thandol' open / closed".
  - Garithos path (Lordaeron human, "Grand Marshal Garithos"): the Great Alliance and the tax run there too; Treason
    puts Quel'thalas out of it.
- [you] The B1-B4 fixes (0.80.4, `CHANGELOG.md`):
  - The tax convoy shows Pack Horses.
  - The Book of Medivh: one button (the spell book) holds "Summon the Burning Legion" AND "Guardian's Abjuration";
    Guardian's Abjuration can be cast by any holder (5 s invulnerable allies around the bearer); a bot Legion /
    Scourge hero with the book still performs the ritual (`AiRitual`).
  - Bots' free researches: the dump's tech lines -- a bot no longer has a research before its requirements (e.g. an
    "Adept Training" before its Keep / Castle); the Fel Horde bot has no Felsteel Refining before the Great Forge
    falls; the Scourge bot researches Flight at a Graveyard after turn 6 (log "event research ordered (1378892120)")
    and can complete "Sapphiron" -- other bots still get Flight for free.
  - Recall: a bot calls its troops only to a capital it owns (also Stratholme, Feathermoon ...) or a registered
    headquarters that no worker builds -- never to an ordinary castle (dump line "recall": "last: <faction> ->
    <building>"). Fallbacks with buildable halls only (Dragonmaw, Twilight's Hammer before Grim Batol, the Dark
    Iron's halls) have no recall unless they own such a building -- the decided default.

## Next round

- [you] **Great Alliance: bots vote at once** (*decided* in C1) -- so in a game without a human southern kingdom the
  alliance breaks at about 1:05, the truce runs to 20:00, and there is never a tax or a convoy (the 0.80.4 playtest:
  "no convoy, no bandits"). Keep it, or let bots vote later (e.g. at 20:00, when the span opens, or when a human
  northern kingdom is in it)? *Open*.
- [you] **Difficulty levels (0.80.6: the rhythm of free tech only), defaults to confirm** (`Ai/AiDifficulty.cs`,
  hardest first). Every level: a base deduction of 13 gold per bot production service (rate depends on lobby size, see I4),
  free heroes and revives, the
  misc researches (Flight, Oil Prospecting) per 2 CPs captured.

  | Level | Free combat upgrades | Free researches (start + 1 per N min + 1 per N CPs captured) |
  |---|---|---|
  | Warlord (= the old Recruit) | +1 every 10 min | 2 + 1 per 2 min + 1 per CP |
  | Commander | every 15 min | 1 + 1 per 3 min + 1 per 2 CPs |
  | Veteran (default) | every 20 min | 1 + 1 per 4 min + 1 per 3 CPs |
  | Soldier | every 25 min | 1 per 6 min + 1 per 4 CPs |
  | Recruit | every 30 min | 1 per 8 min |

  The food cap: 50 + 5 per CP (*default* from C4), the faction's food maximum still on top; the CPs keep their +3
  food; the bot's own unit budget (30 + 5 per CP army food, `-cap`) stays below it.

- [you] **Great Alliance (0.80.4), defaults to confirm** -- built this way, say if one is wrong:
  - The truce-end announcement (lore text was *open*): "The truce is over. Old grievances boil over -- the levy for
    the internment camps, Lordaeron's debts from the Second War, the fate of Alterac ..." (`GreatAlliance.EndTruce`).
  - The two sides are WL's teams "North Alliance" / "South Alliance" (the concept said "Northern / Southern
    Alliance"; renaming WL's teams touches WL code and the Chinese texts).
  - The tax runs on Garithos' path too (the alliance does, *decided*). The chest fills from the start; the first
    convoy leaves once the Thandol Span opens (20:00), as no road leads north before.
  - At the break, a member that is neither North nor South by its faction goes to the North; a conquered vassal
    follows its master on the conquest's next check.
  - Undelivered tax at the break: the chest back to its payers, horses on the way back to Stormwind.

- [you] Review the rest of `docs/history/TODO-archive.md` (the items decided on 2026-12-06 are gone from it): move what
  is still open here, drop the rest.
- [ai] Bring `docs/FEATURES.md` "Timelines" and "Void dungeons" up to the code (their state is 0.87 - 0.89 in parts).
- [you] **The void after 0.81.2** (the swap): check in game
  - Nazjatar is 768 from Argus, the Timbermaw Hold about 1,300 from the Azuremyst coast, the Deepholm passage about
    1,150 from Kalimdor's west coast (the 1536 rule of "Void dungeons"): whether units see or hit across.
  - WL's `HideUnitBottomLeft` (x -24128 .. -9024, y -30848 .. -22816) hides PREPLACED Neutral Passive units at setup:
    Azjol-Nerub and the Undercity lie in it now (their units are Neutral Hostile or made by code -- the Spider Throne
    too). Keep it that way, or shrink the region.
  - The free area at the bottom (x about -11800 .. 9000, y -32000 .. -26000) is for later.
  - The minimap image (Git LFS) still shows the old layout; the Kul Tiras flagship's regions are unused.
  - The Mannoroth stones by the waterfall stay until Mannoroth is freed and looked at again (maintainer).
  - `void_dungeons.py` is the source of the dungeon CPs again (0.81.2: the Deepholm Core in it; it keeps the fields
    other scripts or hands add to its object files).

- [you] **0.81.3 in game** (`docs/TESTING.md` "0.81.3 checks"), especially:
  - the look: the Timbermaw cave model by Nordrassil (`war3mapImported\Prop_Cave 2.mdl`, facing south), the rune doors
    in Azjol-Nerub's gate hall, the Exodar's landing deck, the Deathwing ritual (beams, fire, bar);
  - balance: the sacrifice goal (20,000 = 100%), the dig (4 units, 90 s), the waystones' speed, the Claw's bonuses, the
    furbolg crafts' prices (lumber from 3 wisps);
  - bots: the Furbolg bot neither trains wisps nor researches the lodge's crafts (no production data); Ahn'Qiraj's bot
    digs by itself after Nordrassil.

## Bugs, to investigate

### I1 -- Units walk through closed gates
- Example (*decided*): Stormwind's gate. Find out whether the gate is open while it looks closed (state / model) or
  closed with broken pathing. Check whose units walk through (bot, human, allied).

### I2 -- `-edges` shows no colors
- The colors (white = walkable, grey = blocked by rocks, purple = portal) are missing. Fix before judging the graph
  (N2): an edge is drawn as a straight line but may be walked along a curve.

### I3 -- Few heroes late in the game; bots stop training with a small army
- Check with dumps: which heroes are available but not bought, whether the unit budget blocks training, whether the
  free hero still applies after a hero died for good. 0.80.5: heroes cost no food, the food cap comes from CPs, and
  on Soldier / Recruit bots pay for heroes -- check again with the new difficulty.

### I4 -- Recruit economy and free tech
- CP and bonus income accrue every second. The flat -13 gold runs once per serviced bot; production rotates
  through one bot per second. Building reserves protect part of the bank. All five levels use the same deduction.
- [ai] Measure gross income, actual deductions, food used/cap and free tech at 5, 10 and 15 minutes on Recruit and
  Warlord with the same faction and bot count. Compare a small and a full lobby.
- Balance proposal for playtest: scale bot CP income on receipt. Compare reduced CP food for bots with lowering Recruit's normal army budget
  from +5 to +3 food per held CP if armies still hit the budget. Try free weapon/armour levels every 5 minutes on Warlord through 15 on Recruit.
  Open: ability research cadence (up to three eligible advances per five minutes on Warlord) and capture bonuses.

### I5 -- Deepholm channel button
- [you] Identify the selected unit, ability tooltip and intended command-card slot (a screenshot is enough).
  The Deathwing sacrifice consumes troops in the circle automatically. The four decorative smiths have no ritual
  command. Placement and animation checks for this build are in `docs/TESTING.md`.

### I6 -- The Ebon Blade does nothing when a bot controls it
- A hero-only faction (four heroes, Acherus): find out what the bot lacks -- no production, so it needs targets for
  heroes alone and the Acherus flight.

### I7 -- Defias: Pillage works, but nobody knows why
- Find out how the pillage quest counts today. Then C3 (every Defias unit gets the fork's own plunder ability).

### I8 -- Brutus Ironfist: do his abilities work and level up?
- Check every ability of the arena champion, at every level he reaches. (New ability: C3.)

### I9 -- Bot building order: some factions never build their barracks
- The builder already uses WL's building categories (`UnitCategory`: Barracks, Magic, Specialist, TownHall ...), not
  per-faction lists. The 24p imports write categories too (the Zandalari's list has them). A script checks that every
  fork faction's buildings have a category; a dump shows why a faction skips its barracks. The new order is C7.

### I11 -- The Fel Horde never trains Kazzak
- Kazzak (`n05T`, "Kazzak the Supreme", a demi-hero: a unit with limit 1, not a hero) is trained at the Fel Horde's
  altar (`o02V`); the bot's data knows it (`AiData.Trains`). Likely cause: the bot trains heroes at altars
  (`AiAltars`) and units only at producer buildings (barracks, magic, specialist ...), so a unit sold at an altar
  falls between both. Check, then let the altar's units count as production. Same check for other demi-heroes.

### I12 -- Outland elves (Sunfury) and their troops
- Your note: "Outland elves are building troops and I k ow why" -- I read it as "are NOT building troops and I don't
  know why". Correct me if it was the other way round. Check with a dump: production buildings, budget, categories (I9).

### I13 -- Dalaran's fallback (Jaina) does not come
- The fallback cannot be picked when Dalaran has fallen: its research was built as an emergency teleport, not for a
  fallen Dalaran. In games, Dalaran dies and no fallback starts. Find out why; the new design is C11.

### I14 -- Garithos' path: more than one Garithos
- Several Garithos can exist; the first one seems to vanish when killed and cannot be revived. Find out how he is
  created on this path (quest reward, legend registration) and why a second one appears.

### I15 -- The three newest artifacts are slightly bugged
- Which three, and what is wrong with each: to note in the next game (name, owner, what happens).

### I16 -- Majordomo's model is completely white
- A missing or wrong texture path (or a model that needs a texture from an import that is gone). Check his unit data
  against the content index.

### I17 -- Astral Walk requires a research that does not exist
- The Legion's Astral Walk (`R01Y`) requires `R09S` (map data `greq`). `R09S` is in neither map's upgrade data and
  no code sets it -- WC3 can never see it researched, so nobody can research Astral Walk, and bots no longer get it
  for free. The maintainer remembers it as a Sunwell quest's unlock: the Legion's quest "Fall of Silvermoon"
  (`QuestLegionCaptureSunwell`, take the Sunwell) sets `R054` "Quest Completed: Fall of Silvermoon".
  *Default*: `R01Y` requires `R054` (map data, a WL change for `docs/WARCRAFT_LEGACIES_UPSTREAM.md`). Then Astral Walk
  is quest-gated and `gen_upgrade_reqs.py` asks to drop it from the Legion's free list -- the bot gets it only by
  researching (it does not research pool researches today).

### I18 -- Dark Iron fallback prerequisites
- The Dark Iron cannot build Dark Iron Pinnacle or Dark Iron Workshop. Keep their fallback roster without a
  buildable town hall. Audit both buildings and all unit, upgrade and ability requirements for inaccessible
  prerequisites such as Dwarf Hold, and verify the replacement requirements as a human and as a bot.

### I19 -- Shadowforge dungeon portal can be destroyed
- Identify which end loses invulnerability. Both entrances must survive attacks and scripted ownership changes
  before opening, during the Dark Iron transition and after capture.

## Concepts, mostly complete

### C2 -- The Forsaken split always happens
- A human Quel'thalas player gets **3 minutes** to choose the betrayal, with a timer bar at the top (*decided*).
- He chooses it: the split works as today. He does not: the split happens anyway -- a bot plays the Forsaken on a free
  slot, Quel'thalas stays Quel'thalas and can later take the Sunfury (Outland elves) path. A bot Quel'thalas always
  chooses it.
- *Default*: the Forsaken get what they get today (Sylvanas); Quel'thalas loses nothing beyond what the split takes
  today. Where they start and their HQ: N14.
- **Condition** (*decided*): on Arthas's path the Forsaken spawn only once Arthas has joined the Scourge and left
  Lordaeron. On Garithos' path no Arthas condition -- stays as it is.

### C3 -- Defias and the Deadmines
- **Arena layout** (*decided*): the fences stand upright with a small gap as the entrance; Brutus moves further left,
  close to the hill; the fences move to the right and the zone grows on the right side, so ranged attacks from outside
  are harder. The zone ends at the fences and is the push-out radius.
- **One against one** (*decided*): only one unit fights Brutus. *Default*: a push-out (a check every 0.25 s pushes every
  other unit out of the zone; damage from outside the zone does not reach him) -- cheap. The alternative, a gate that
  closes while a unit is inside, risks what `docs/LESSONS.md` warns about (switching pathing under units standing in
  a gate); only if it closes when nobody stands in the gateway.
- **Brutus** (*decided*): one more active ability (a frenzy); I8 checks the existing ones.
- **Plunder** (*decided*): every Defias unit gets the fork's own plunder ability with an icon and its own name (not
  "Pillage": it also counts damage against units, vanilla Pillage only against buildings). I7 first.
- **Deadmines content** (*decided*): buildings where the Defias troops spawn; a cheap shop with common items (Claws of
  Attack +3 and similar, nothing special); more bandit types, each with at least two active abilities (one a snare).
  *Default*: four bandit types -- melee, ranged, caster, saboteur. The building list: N12.

### C5 -- Book of Medivh: new spells for every faction
- The mechanism is fixed (B4, 0.80.4): the book's spells go into its spell book `A0BT` (spell list, minimum /
  maximum spells = their count), never onto the item. *Decided*: the new spells are available to every faction (the old plan -- Legion /
  Scourge spells plus one for the rest -- is replaced). *Default*: the Legion / Scourge spells stay in the book too.
- Spell ideas with a lore reason (*open*, pick two or three):
  - **Guardian's Banishment** -- banish demons and undead in an area for a few seconds (Medivh, the last Guardian).
  - **Scrying of Karazhan** -- reveal a chosen spot of the map for 15 s (Medivh's tower watched all of Azeroth).
  - **Path of the Magus** -- teleport the bearer and nearby units to Karazhan (long cooldown).
  - **Echo of the Last Guardian** -- summon a short-lived image of Medivh that casts arcane spells.

### C6 -- Flying units: hover instead of fly
- *Decided*: they keep counting as **air** for anti-air units.
- *Default*: movement type "hover" (ground pathing: they follow edges and cannot cut over hills), their flying height
  kept (they still look like flyers), and **"Targeted as: air"** in their unit data (`utar`) so anti-air can attack
  them and ground melee cannot. Test with one unit type first: does WC3 combine hover movement with air targeting as
  expected? If not: another approach (open).
- No terrain changes across the map (*decided*).

### C7 -- Bot building order
- *Decided*: every unit-producing building twice (barracks first, casters and specialists once available), every other
  building once, never a shipyard; then expand with town halls. Built on WL's building categories (I9).

### C8 -- Argus
- *Decided*: Sargeras' portal becomes usable for human players. It appears when the Eye of Sargeras is taken, at that
  spot (not in front of the tomb), with a visible portal model like the Dragonmaw portal.
- *Decided*: the Legion's fallback works without a summon: the CP inside Argus (today invulnerable) can be attacked and
  counts for the fallback when the Legion was never summoned.
- The ferry to the Tomb islands: N11.

### C9 -- Twilight's Hammer starts in Deepholm
- *Decided*: the Twilight's Hammer starts at Deathwing in Deepholm -- that forces the sacrifice. The sacrifice must not
  work on heroes. The Twilight Citadel becomes a quest reward with a unique ability (which: N10).
- *Decided*: Deepholm's exit is open from the start, so the Twilight's Hammer cannot hide until Deathwing arrives.
  Deepholm becomes a labyrinth with more CPs and many creeps. A bot that reaches Deathwing summons him within 15
  minutes at most; bots train troops in Deepholm.
- 0.81.0: the labyrinth stands (west of Kalimdor, `terrain_081.py`; the gate in the exit chamber in the far north,
  Deathwing in the Stonecore in the far south). Open: the start there, the CPs and creeps of its chambers (Therazane's
  Throne, the Crumbling Depths, the Temple of Earth, the Crimson Expanse, the North Hall, three dead ends).
- 0.81.2: **the cult starts there** (TwilightStart: the camp in the Stonecore, the Deepholm Core its start CP; the
  Twilight Citadel waits in the Highlands for "Return to the Highlands"). Deepholm 1,024 shorter in the north (room
  for the Exodar); every plateau walkable with ramps; Deathwing on the Crimson Expanse above the base; CPs Therazane's
  Throne, Masters' Gate, Lorthuna's Gate (by the exit) with creeps. The rift opens with Lorthuna's Gate + the Ritual
  of the Rift (no turn); base -> gate about 13,000 walking. The Ny'alotha end of the passage is an entrance (obelisks).
  Open: the passage's event, the hills' bosses, N10's quest.
- 0.81.1: rebuilt longer after the maintainer's sketch (x -28416 .. -23552, y -1920 .. 11392, about 30 M walkable):
  the Stonecore in the south, the Temple of Earth (hub) in the middle, four hills (the Crimson Expanse, Therazane's
  Throne, the Masters' Glade, Deathwing's Rise -- its short ramp blocked by breakable rocks), the exit chamber with the
  gate in the far north (gate -> forge about 17,700 walking). A sealed passage leads south to Ny'alotha
  (`Terrain/Seals.cs`, `Seals.Nyalotha`). Open: the event that opens it (lore: N'Zoth's tunnels under Deepholm), the
  hills' CPs and creeps.
- A quest inside Deepholm (lore: N10). The reported channel button: I5.

### C10 -- Winner announcement
- *Decided*: WL's 90-CP victory is removed. A **team with more than 10 members** wins (conquered factions join their
  conqueror, so a winning team grows). The win is soft: announced once, the game goes on. A permanent box near the
  scoreboard (like the Legion summon's) shows the winning team's name.
- *Default*: the first team that reaches 11 members wins (24 slots: two teams of 11 are possible -- the first counts).
  The dump records the winner and the time. This replaces the old "win rule and game length" item.

### C11 -- Dalaran: limits and a soft fallback
- *Decided*: Crystal Golems limited to 6.
- *Decided*: the Jaina fallback is a soft fallback -- the faction mostly stays the same -- and it must work when Dalaran
  has fallen (I13). It needs a price: *open* -- lower unit limits, or units removed from the roster. *Default*: the
  strongest units (golems, the elite choice) lose half their limit, and the roster loses one unit type.

### C12 -- Imperial Tax convoy deliveries and alliance failure
- First five mules leave Stormwind at minute 5, then five every 5 minutes. The current Thandol Span opens at
  minute 20. Provide a usable early route or change the crossing schedule before enforcing the delivery quota.
- Require six arrivals per ten-minute window. Proposed first deadline: minute 15, after the minute-5 and minute-10
  departures. Count each arrival once and resolve the closing window before dispatching its next convoy.
- If the southern players miss quota, announce the failed protection in lore text and trigger the Great Alliance
  break once. Define the fate of surviving mules and settle the outstanding tax ledger through the alliance break.
- Stormwind Castle may dispatch replacement mules at 100 gold each. Limit human and bot purchases to confirmed
  losses still needed for quota, accounting for arrivals, surviving mules and replacements already ordered.
- Remove the incentive to kill your own convoy: no allied payout, and enemy loot must come from actual undelivered
  tax. A destroyed convoy with less than 250 gold aboard must never create a 250-gold coin.

## Concepts, need more thought

### N1 -- Ships
- A sea route from the western to the eastern big continent; why bots rarely use the routes to islands. Likely the
  ferry cost in the route planner (300 + sailing time), not where the piers stand -- measure first (T2), then decide.
  Whether ship nodes should line up with land nodes: answer after the measurement.

### N2 -- Route graph quality
- No edge over ground that cannot be walked: more nodes where a straight line crosses cliffs or water (after I2).
- Missing or wrong nodes: west Tirisfal (a Scourge base spawns there later), Teldrassil, Dun Morogh <-> Loch Modan,
  Deepholm and the other dungeons.

### N3 -- Portals only bots can use
- List them (WL's waygates are fair; the Old Gods' rift, Argus?). *Default*: what bots can use, players get too, or it
  goes.

### N4 -- Nerubian dungeon for the Scourge
- 0.81.0: the terrain stands (Azjol-Nerub in the void south of Skywall: the 24p halls below, the Upper City, the Brood
  Warrens and the Frozen Web Caverns above -- the layout inspired by "Azeroth Reinvented 2.0", none of its assets).
- Open: the gates to Northrend (spots: Dragonblight north-west, Icecrown north-east, Storm Peaks at the 24p "North
  Exit"), CPs and Nerubian creeps for the Scourge ("War of the Spider"), a closed deep road to Silithus (*open*).
  C'Thun stays in Ahn'Qiraj (Skywall's fallback depends on it); Yogg-Saron in the Old Kingdom (the deepest 24p hall)
  instead of Ulduar is *open* -- his Storm Peaks quest for Ahn'Qiraj ("Fiend of a Thousand Faces") would move too.
- 0.81.1: Azjol-Nerub moved to the north-west corner of the void (near Northrend, x -28672 .. -22144, y 17920 ..
  24960). The Nerubian Tunnels ("what if": Kalimdor -> tunnels -> Azjol-Nerub -> Northrend) stand in the void's
  lower-left column and corner: entered from Ahn'Qiraj's west wall behind a seal (`Seals.NerubianTunnels`), about
  39,000 walking to their far end. Open: the portal from the tunnels' end to Azjol-Nerub and from Azjol-Nerub to
  Northrend, the event that opens the seal, creeps and CPs in the halls.
- 0.81.2 (maintainer): **swapped** -- Azjol-Nerub at the bottom of the void, walkable from the tunnels' end (the Gilded
  Gate, no portal); its door to Northrend by Sapphiron's lair (an Instance, open from the start). A wall all round,
  eggs and webs. The Spider Throne (HQ, trains nerubians) is won by the Scourge in "War of the Spider" (+ the Azjol-Nerub
  CP) or by Ahn'Qiraj in "Reclaim Azjol-Nerub" after "The Sundered Tunnels" (turn 16: the seal opens). CPs: Azjol-Nerub
  (30), the Brood Pit, Hadronox's Lair; in the tunnels Kith'ix's Delve, the Ruins of Azj'Aqir, the Gilded Gate.
  Open: the second door (west of Shadowvault), Yogg-Saron.

### N5 -- Forsaken corpse looters (mostly decided; the asset and the name are open)
- *Decided*: a special Forsaken worker that turns corpses into gold: at most **3** units, **35 gold** each, available
  only through a quest; its ability has a **5-s cooldown**; all looters together make at most **150 gold per minute**,
  however many corpses there are.
- Name (the German "Leichenfledderer" = corpse looter / grave robber). Lore name ideas: **Forsaken Undertaker** (the
  Forsaken have undertakers in Lordaeron's lore), **Gravepicker**, **Bone Collector**. *Default*: Forsaken Undertaker.
- Asset: *open* -- a hooded figure with a shovel or sack; candidates from stock WC3 or the 24p map via the content
  index (`Content/`).
- Open: which quest unlocks them; *default* gold per corpse: 10 (the cap decides the rest).

### N6 -- Mercenary hero tavern
- Late game, hard: a shared quest every faction can complete -- also after another faction did. Open: where (lore),
  which heroes, the quest.

### N7 -- Onslaught Harbor (Scarlet Harbour)
- 0.81.0: the island stands (a crescent off Northrend's west coast, the ford at the Crimson Cathedral's height).
  0.81.1: the sea around it has straight edges to the void.
- 0.81.2: the Crimson Cathedral stands on the island; its CP Scarlet Harbour (15 gold, murlocs) is the cathedral
  quest's objective instead of Sholazar Basin.
- Open: a harbour for the bot ferries.

### N8 -- The Maw near Grim Batol
- Design a quest and lore for the living Maw. Open.

### N9 -- The Ebon Blade under a bot
- After I6: what a hero-only faction should do as a bot (targets, Acherus flight, quests).

### N10 -- Twilight's Hammer: Deepholm quest and the Citadel's ability
- Lore for a quest inside Deepholm; a unique ability that makes the Twilight Citadel feel like a reward.

### N11 -- The Tomb islands: a ferry for bots from the eastern continent
- Probably only with requirements. Open: which (the Eye of Sargeras taken? a quest?).

### N12 -- Deadmines buildings
- Which buildings, which unit spawns at which one, spawn rate and food.

### N13 -- Ethereals (Fel Horde's fallback): base, economy, roster, two paths
Pitch -- correct what does not fit:
- **Base** (*decided*): an HQ that cannot be destroyed, with a connected HQ CP that can be conquered (so the
  Ethereals change teams like the other conquered fallbacks). *Default*: at Aeris Landing near Oshu'gun, as today's
  seat.
- **Economy** (*decided*: crystals from Oshu'gun, delivered to the cities): workers harvest crystals at Oshu'gun -- a
  gold mine with a crystal model (the gold mine mechanic, reused), returned at the Ethereals' HQ. *Default*: the
  existing crystal caravans carry a share on to Shattrath and Halaa for a bonus (trade), so the cities matter and the
  caravans can be raided.
- **Roster** (*decided*: units that LOOK ethereal -- translucent tint -- without WC3's "ethereal" game effect). Unit
  ideas, each with a model from stock WC3 / the 24p map tinted translucent-violet:
  - *Nexus Stalker* -- fast melee assassin (base: a Blood Elf Swordsman / Spell Breaker model);
  - *Arcane Warder* -- caster with a mana shield on allies;
  - *Mana Wraith* -- ranged spirit, drains mana (Banshee / Wraith model);
  - *Consortium Smuggler* -- light unit that steals gold on hit;
  - *Warp Engine* -- siege (a tinted Arcane Vault / mechanical model).
- **Two paths: Consortium or Protectorate** (*decided*: the main difference is the hero choice). Ideas:
  - *Consortium* (traders): hero **Nexus-Prince Haramad**; quest: deliver N crystal caravans to Shattrath and Halaa
    (the trade contract from the old open item).
  - *Protectorate* (fighters against Nexus-King Salhadaar): hero **Commander Ameer**; quest: destroy Salhadaar's
    Manaforge / defeat his champion in Netherstorm.
  - Completing one quest fails the other (as planned); each unlocks its elite research.

### N14 -- Forsaken without the Undercity
- *Decided*: while the Forsaken do not own the Undercity, they have an HQ that cannot be destroyed, so that when the
  Scourge / Icecrown falls they join the conqueror like the Scourge does and can rebuild.
- *Decided*: when the Undercity is taken, it becomes their HQ, the previous HQ becomes attackable, and the Undercity
  gets a CP that acts as the conquerable HQ CP (team change). Only the Undercity building stays indestructible.
- Open: where they start. A base near Icecrown is hard to justify by lore. Ideas with a lore anchor: **Vengeance
  Landing** (Howling Fjord) or **Venomspite** (Dragonblight) -- the Forsaken's own Northrend outposts.

### N15 -- Kezan: a real reward
- *Decided*: the quest reward becomes a real 20,000 gold, plus something awesome that does not win the game.
  Ideas: a unique hero (a Trade Prince), a goblin zeppelin fleet, a one-time "Kezan Bank" that pays interest, a
  mercenary army bought at once. Open: which.

### N17 -- The Scourge breaks with the Legion too soon
- The maintainer (0.80.4 playtest): the Scourge / Legion break "feels weird and too soon". Today the bot does it the
  moment the Legion is summoned (`Ai/AiLegion.cs`, `OnLegionSummonedSteps`: the Scourge gets its own team, "Scourge
  Pact", and turns on its masters) -- for every Legion summon a bot handles. Needs a better condition; no concept
  yet (*open*: what should trigger it -- the Lich King's Ascension, Archimonde's death, a quest?).

### N16 -- Garithos' path: Arthas as a storyteller, a reward and a new hero
- Arthas on Garithos' path is not playable: a unit that cannot move, playing a fight animation against Murdock (name
  to confirm) without doing damage -- like Rexxar's start fighting the ogres.
- When something big happens to Lordaeron, Arthas moves to another spot and tells his part of the story.
- Arthas gives Garithos a quest reward: an item that summons two murlocs.
- Garithos' path gets a new hero from a quest in Northrend. Open: which hero, which quest.

## Tools and measurement

### T1 -- Hero skill scan
- **In game**: a dump section with every hero -- type, level, each skill's level, unspent points, casts per skill.
  Shows skills nobody learns or uses.
- **Offline**: a check of the button positions -- learnable hero skills on the bottom row (QWER), bonus abilities
  above.

### T2 -- Game statistics over time (after C4: only games of the same difficulty are compared)
- **Goal**: numbers per game that can be compared across versions, to see whether something got better or worse --
  including the movement system. They replace `Ai/MEASUREMENTS.md` (which stays as history).
- **In game**: every 60 s a statistics snapshot per faction, written like the dumps (`WLAI_stats_<time>.txt`, a new
  file every N minutes -- WC3's file writing is limited in size).
- **Per faction**: food used / CP food cap; units per type; heroes (type, level, skill levels); CPs held (count and
  names); gold / lumber income and bank; buildings standing per category, buildings finished; researches done;
  abilities learned and casts per ability; the current target (node / CP) and how it is reached (walk / ferry /
  portal); kills and losses (units, heroes, buildings); recalls, ferry trips, gates opened, quests completed.
- **Per game**: version, difficulty, players (human / bot per slot), game length, units on the map, orders per
  minute, scheduler load.
- **Python** (`tools/shattered-legacies/ai/game_stats.py`): reads the snapshots -> one CSV per game (time series) and
  appends one summary row per game to a `measurements.csv` (version, difficulty, date, key numbers), so versions can be
  compared and charted.
- Open: the final list of key numbers for the summary row; where `measurements.csv` lives (repository, so every chat
  sees it?).
