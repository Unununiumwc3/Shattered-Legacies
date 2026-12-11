# TODO

Open work and checks only. `[you]` = needs a decision or in-game data from the maintainer, `[ai]` = implementation
work. A finished item is deleted here and recorded in `CHANGELOG.md`; designs and ideas go to `docs/DESIGN.md`; how to
test: `docs/TESTING.md`. The older lists (playtest lists 0.46 - 0.72, phase plans, old bug lists) are in
`docs/history/TODO-archive.md` -- partly reviewed in 0.80.3, see "Next round". Current version: 0.81.4.

**Categories** (0.80.3): *bug, cause found* (ready to fix) -- *bug, to investigate* -- *concept, mostly complete*
(direction set, details may change while building; no concept here is complete) -- *concept, needs more thought* --
*tools and measurement*. Marks: *decided* = the maintainer said so; *default* = proposed, accepted unless changed;
*open* = still to decide; **READY** = decided enough to build next round. "Notes" describe the code as of 0.80.2. Items
keep their IDs (B1, I3, C4 ...).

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

- **READY -- Great Alliance: the bots' vote waits a minute** (maintainer, 0.81.4 discussion). The old note ("bots vote
  at once, so a game without a human southern kingdom breaks the alliance at about 1:05") is outdated as a question:
  a south of bots alone is not meant to keep the alliance -- but their vote comes too early: their "left the Great
  Alliance" announcement lands on top of the opening announcements. *Decided*: bots vote 1 minute after the Great
  Alliance's own announcement (1:04 -> about 2:05). [ai] `GreatAllianceVote.BotsVote`: no vote before
  `GreatAlliance.Now >= 125`.
- **READY -- Difficulty rework** (maintainer, 0.81.4 discussion; replaces the 0.80.6 table).
  - Why the gold penalty is broken (checked in the code): bots get their CP income from WL's 1-second income timer
    (`ControlPointManager`), but the penalty is a flat -13 gold whenever production services a bot
    (`AiProduction`, `SimpleBot.BotGoldBonus`), and production serves ONE bot per tick in turn. So the penalty per bot
    shrinks with the number of bots (15 bots: about 52 gold a minute, 24 bots: 32.5), it does not scale with income
    (a rich bot pays as little as a poor one), it is skipped whenever the bot's gold is below its protected building
    reserve (the penalty sets the gold to the reserve), it never goes below 0, and every level pays the same.
  - The fix: a SHARE of the CP income, taken where the income is paid -- `ControlPointManager`'s tick adds
    `TotalIncome x share` for a bot with perks (an `[SL]` hook, a delegate the bot code sets), and `AddFractionalGold`
    already carries the fractions. Independent of the lobby size, the production rotation and the reserves; quest
    gold, bounties and the fork's own incomes stay whole. The flat -13 goes (and `AiConfig.FactionGoldPct` becomes a
    share per faction on top, *default*: kept as is).
  - The levels (*decided*: Recruit and Warlord, the three between as proposed; heroes and revives **free on every
    level**; ability researches -- caster trainings, unit spells -- come early even on low levels, bots that cast are
    fun; damage / armour carry the difficulty; unit unlocks stay at the bot's normal pace):

  | Level | Gold: share of the CP income | Free damage and armour | Free ability researches |
  |---|---|---|---|
  | Warlord | 100% | +1 every 5 min | 4 at the start, +1 every 1.5 min |
  | Commander | 92.5% | +1 every 7.5 min | 3 at the start, +1 every 2 min |
  | Veteran (the default level) | 85% | +1 every 10 min | 3 at the start, +1 every 2.5 min |
  | Soldier | 77.5% | +1 every 12.5 min | 2 at the start, +1 every 3 min |
  | Recruit | 70% | +1 every 15 min | 2 at the start, +1 every 4 min |

  - [ai] Spells the bot actually casts (`SlAiSpells` / WL's casters) first in the research queue, passive unit
    upgrades after them. `Ai/AiDifficulty.cs`, `AiUpgrades`, the dump line "difficulty" (show the share).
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
- 0.81.4: superseded by the difficulty rework ("Next round", READY) -- measure again after it is built.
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

### I8 -- Brutus Ironfist: do his abilities work and level up?
- 0.81.4: he also has a frenzy (Bloodlust, cast below half his life) and fights in a fenced arena (C3, built).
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

### C2 -- The Forsaken split always happens (READY: N14 decided the start)
- A human Quel'thalas player gets **3 minutes** to choose the betrayal, with a timer bar at the top (*decided*).
- He chooses it: the split works as today. He does not: the split happens anyway -- a bot plays the Forsaken on a free
  slot, Quel'thalas stays Quel'thalas and can later take the Sunfury (Outland elves) path. A bot Quel'thalas always
  chooses it.
- *Default*: the Forsaken get what they get today (Sylvanas); Quel'thalas loses nothing beyond what the split takes
  today. Where they start and their HQ: N14.
- **Condition** (*decided*): on Arthas's path the Forsaken spawn only once Arthas has joined the Scourge and left
  Lordaeron. On Garithos' path no Arthas condition -- stays as it is.

### C5 -- Book of Medivh: new spells for every faction
- Status (maintainer, 0.81.4): the book has **two spells** now -- a pseudo "Voodoo" and the portal (B4, 0.80.4: in its
  spell book `A0BT`). [you] Check whether the Voodoo spell works (one cast, a screenshot of the effect). The old idea
  list (Guardian's Banishment, Scrying of Karazhan, Path of the Magus, Echo of the Last Guardian) stays a pool *if* a
  third spell is wanted -- *open*.

### C6 -- Flying units: "walking flyers" (READY after a one-unit test -- important: it removes many problems on its own)
- *Decided* (maintainer, 0.81.4 discussion): flyers must **NOT** fly over hills and water -- they follow the ground's
  paths (chokepoints, Deepholm's lanes, the defence lines on the hills) -- but **combat stays exactly as today**: they
  are air units with their flying height; ground melee cannot hit them, anti-air can; a net or a web (Ensnare, Web)
  pulls them down so that melee can hit them, as now.
- How: the factions' flyers get a ground movement type ("foot"; NOT hover, which crosses water) and keep "Targeted as:
  air" and their flying height. Creeps stay true flyers (N8 needs that). The bots route them like ground units -- one
  graph for everyone.
- [you] / [ai] **Test with one unit first** (`-testkit`): does a foot-moving unit with "Targeted as: air" stay
  untouchable for ground melee, hittable for anti-air, and does Ensnare still bring it down? Do ground units and
  walking flyers body-block each other in narrow passes (*default*: smaller collision sizes for the flyers if so)? Do
  the dragons' and gryphons' animations look right on the ground paths? Ships and transports unchanged.
- Then: every faction flyer in one content tool (a list of the unit ids), the route graph unchanged.

### C7 -- Bot building order
- *Decided*: every unit-producing building twice (barracks first, casters and specialists once available), every other
  building once, never a shipyard; then expand with town halls. Built on WL's building categories (I9).

### C9 -- Twilight's Hammer starts in Deepholm
- *Decided*: the Twilight's Hammer starts at Deathwing in Deepholm -- that forces the sacrifice. The sacrifice must not
  work on heroes. The Twilight Citadel becomes a quest reward with a unique ability (which: N10).
- *Decided*: Deepholm's exit is open from the start, so the Twilight's Hammer cannot hide until Deathwing arrives.
  Deepholm becomes a labyrinth with more CPs and many creeps. A bot that reaches Deathwing summons him within 15
  minutes at most; bots train troops in Deepholm.
- 0.81.0: the labyrinth stands (west of Kalimdor, `terrain_081.py`; the gate in the exit chamber in the far north,
  Deathwing in the Stonecore in the far south). Open: the start there, the CPs and creeps of its chambers (Therazane's
  Throne, the Crumbling Depths, the Temple of Earth, the Crimson Expanse, the North Hall, three dead ends).
- 0.81.3: a snake of three lanes (base south-west, the ritual circle before Deathwing on the way out; Deathwing from
  turn 30, his strength = the sacrifice); "Ritual of the Rift" is a quest. Open: the passage's event, the hills'
  bosses, N10.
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

### C11 -- Dalaran: limits and a soft fallback
- 0.81.4: the golem limit holds -- "Crystalsong Forest" now turns the Earth Golems already trained into Crystal Golems
  (before: 6 old Earth Golems + 6 new Crystal Golems).
- *Decided*: the Jaina fallback is a soft fallback -- the faction mostly stays the same -- and it must work when Dalaran
  has fallen (I13). Its price (*decided*: later): lower unit limits or units removed from the roster.

### C12 -- Imperial Tax convoy deliveries and alliance failure (READY)
- **The Thandol Span** (*decided*, 0.81.4 discussion): no stones at the start. Found while checking: WL's two rows of
  five rocks (`RockSetup`, removed at turn 30) leave gaps of 1-2 pathing cells at both ends of each row -- units walk
  around them, so the span was open in practice from the start although the code thought it closed until 20:00 (and
  the truce's own stones, on the same spots, leak the same way). New: WL's bridge rocks are not placed at all (`[SL]`
  in `RockSetup`); the stones come only with the VOTE (the break's truce, `ThandolBridge.Seal`) and then close the
  whole width (the gaps included -- more stones or a pathing blocker at each end); `ThandolBridge.IsOpen` is true from
  the start while the Great Alliance stands.
- *Decided* (maintainer, 0.81.4 discussion):
  - **5 mules** per convoy, one convoy **every 5 minutes from minute 5**;
  - **at least 6 mules must arrive in every 10 minutes** (first window: minutes 5-15, counting the convoys of minutes 5
    and 10); every arrival counts once, a window closes before its next convoy leaves;
  - the south fails to protect them -> the Great Alliance **breaks**, with a lore announcement (once);
  - **Stormwind Castle** can send replacement mules, **100 gold** each -- only as many as are still missing for the
    window (arrivals, mules still on the way and replacements already ordered count); a bot uses it only to replace
    mules that died;
  - no money hack: no 250-gold Tax Coin any more -- killing a convoy pays (to an enemy only) what the dead mules
    actually carried, nothing to an ally or the payer; a convoy with less than 250 gold aboard never makes a 250 coin.
- *Default*: surviving mules at the break walk home, their gold back to the payers (as today); the failure's lore text
  is written when it is built.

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
- List them (WL's waygates are fair; the Old Gods' rift is gone since 0.81.3; the Tomb of Sargeras <-> Argus portal is
  visible for everyone since 0.81.4). *Default*: what bots can use, players get too, or it
  goes.

### N6 -- Mercenary hero tavern
- Late game, hard: a shared quest every faction can complete -- also after another faction did. Open: where (lore),
  which heroes, the quest.

### N7 -- Onslaught Harbor (Scarlet Harbour)
- 0.81.0: the island stands (a crescent off Northrend's west coast, the ford at the Crimson Cathedral's height).
  0.81.1: the sea around it has straight edges to the void.
- 0.81.2: the Crimson Cathedral stands on the island; its CP Scarlet Harbour (15 gold, murlocs) is the cathedral
  quest's objective instead of Sholazar Basin.
- Open: a harbour for the bot ferries.

### N8 -- The Maw near Grim Batol: Iso'rath (needs C6 first)
- *Decided* (maintainer, 0.81.4): the Maw of Madness becomes **Iso'rath**, an immovable hero like N'Zoth, owned by the
  **Twilight's Hammer**; a natural defence of the area -- his attack range and abilities reach at least to Grim Batol.
  Killing him gives a **reward artifact**.
- The creep problem: he would clear the creep camps around him for their bounty -- the creeps in his range become true
  flyers he cannot attack (C6 keeps creeps flying).
- *Proposal* (lore: in Cataclysm the Earthen Ring's shaman are swallowed by Iso'rath, survive its digestive juices and
  kill him from within, striking at his heart): the artifact **Heart of Iso'rath** -- a still-beating heart of the
  Old God's servant: +stats, and its bearer's attacks have a small chance to drive a non-hero enemy mad for a few
  seconds (it attacks its own side). Alternative: **Iso'rath's Eye** (vision far around, sees invisible units).
- *Open*: his abilities (*proposal*: a tentacle slam with very long range, a "Nightmare" that puts an area to sleep,
  digestive acid -- damage over time in a large area), and what Twilight's Hammer loses when he dies (nothing, *default*).

### N9 -- The Ebon Blade under a bot
- After I6: what a hero-only faction should do as a bot (targets, Acherus flight, quests).

### N10 -- Twilight's Hammer: "The Hour of Madness" (READY, the condition is *default*)
- *Decided* (maintainer, 0.81.4): no Citadel portal. A **one-time** event: **10% of ALL units** -- every side, the
  Twilight's Hammer's own too -- within range of the **Twilight Citadel** become **Neutral Hostile for good**. The
  range reaches as far as the Dark Portal / Dalaran (*default*: the larger of the two distances from the Citadel).
  The 10% is random over all units, not per faction. A text announcement for everyone.
- Engine-friendly (*default*): one enumeration at the moment (one rect / range scan, no periodic work), every unit
  goes mad on its own 1-in-10 roll -- no sorting, no lists per faction; the owner changes spread over a few frames
  (e.g. 40 units per 0.1 s) so the game does not hitch. Not affected (*default*): heroes, buildings, summons, dummy /
  locust units, the cargo of transports.
- Condition (*default*, the big preparation): Deathwing awake, Grim Batol held, and three "Whispering Obelisks"
  charged (built once each; charged by sacrifice at Deepholm's circle or by holding a CP for 5 turns). Then an
  Hourglass decision for a human cult, at once for a bot.

### N11 -- The Tomb islands: a ferry for bots from the eastern continent
- Probably only with requirements. Open: which (the Eye of Sargeras taken? a quest?).

### N13 -- Ethereals (Fel Horde's fallback): base, economy, roster, two paths (READY: the direction below is *decided*)
- The maintainer (0.81.4): not a fan of the roster and its abilities; the quests need to be fleshed out. The base and
  the economy stay as decided (an indestructible HQ with a conquerable CP; crystals from Oshu'gun delivered to the
  cities).
- *Fresh roster idea* (WoW's Netherstorm ethereals, models from stock WC3 / the 24p map, tinted): **Ethereum
  Shocktrooper** (melee, phases through units), **Nexus Stalker** (stealth hunter), **Ethereal Soul-Trader** (support:
  buys a dying enemy's soul -- gold on kill nearby), **Arcane Annihilator** (a mana-forge construct, siege), **Mana
  Wraith** (a summon of the Annihilator). *Quests*: "The Consortium's Ledger" (deliver caravans), "Stasis Chambers"
  (capture three Netherstorm chambers: each frees an elite unit), "Dimensius the All-Devouring" (a boss in
  Netherstorm: the faction's big reward). *Decided* (maintainer, 0.81.4: "sounds good"); the numbers come with the
  build.

### N14 -- Forsaken without the Undercity (READY together with C2)
- *Decided*: while the Forsaken do not own the Undercity, they have an HQ that cannot be destroyed, so that when the
  Scourge / Icecrown falls they join the conqueror like the Scourge does and can rebuild.
- *Decided*: when the Undercity is taken, it becomes their HQ, the previous HQ becomes attackable, and the Undercity
  gets a CP that acts as the conquerable HQ CP (team change). Only the Undercity building stays indestructible.
- *Decided* (0.81.4): they start at **Vengeance Landing** (Howling Fjord) -- a unique starting building that trains
  workers, so they need no altar at the start.

### N15 -- Kezan: Bribe (READY)
- *Decided*: 20,000 gold, and **Bribe** for **every Kezan hero** (maintainer, 0.81.4): an autocast spell that takes
  over an enemy unit (no heroes, no buildings, **no summons**) for **10x its production cost in gold**; **25 s
  cooldown**; no gold reserve. Lore: rich enough to bribe the whole world.
- How (checked): a spell with no mana cost; on "starts casting" (SPELL_CHANNEL) the code checks the owner's gold
  against 10x the target's gold cost (`GetUnitGoldCost`) and stops the cast if it is short (a message, the cooldown not
  spent); on "effect" it takes the gold and changes the owner. No mana pool to sync. *Default*: units with no gold cost
  in their data (some creeps, quest units) cannot be bribed. A bot casts it like any spell (`gen_spells.py`).

### N17 -- The Scourge breaks with the Legion: a 10-minute countdown (READY)
- *Decided* (maintainer, 0.81.4): the break comes **10 minutes after the summon** -- a countdown box like the summon's
  own, starting right after the summon, and an announcement of the civil war when it runs out; then the Scourge leaves
  the Legion's team (today: the bot breaks at the summon, `Ai/AiLegion.cs`). The same for a human Scourge.

### N18 -- Satyrnaar: the Legion's front in Kalimdor (READY, details *default*)
- Why (maintainer): the Legion bot does not invade Kalimdor after the summon, and the Scourge and the Legion together
  on the eastern continent dominate everything. A seat in Kalimdor draws the Legion there (the bot recalls its army
  to a headquarters it owns -- Archimonde fights in Kalimdor, as at Mount Hyjal) and lets the Scourge-Legion pact last
  longer (N17).
- *Decided*: **Satyrnaar** in Ashenvale, a unique **indestructible** building of the Legion; it **trains builders**
  (the Legion's worker) and **satyrs** (stock Trickster, Shadowdancer, Soulstealer, Hellcaller; the imported Satyr
  Headhunter / Shadowmancer models for an elite); registered as the bot's headquarters (recall); the Legion bot's
  Kalimdor target: Nordrassil.
- *Decided* (maintainer, 0.81.4, replaces "indestructible building of the Legion"): Satyrnaar **stands from the start**,
  **neutral and indestructible**; it becomes **destructible once the Legion or the Black Empire owns it** (N27).
- *Decided*: the Legion gets it with the quest **"Whispers of Xavius"** or, the alternative condition, the summon.
  *Proposal* for the quest: a Legion hero stands in Satyrnaar's ruins (Ashenvale) while the Legion holds a CP in
  Kalimdor -- a human Legion can open the front before the summon; a bot gets it at the summon.
- *Decided*: **Xavius** becomes the Legion's **demi-hero** there -- revivable, but he cannot level (like Lord Kazzak
  of the Fel Horde).
- *Decided*: so the Furbolgs lose their Claw-holder: the **Claw of Ursoc drops near Nordrassil** (an item anyone can
  take), and the Furbolg fallback joins the conqueror's team by itself (no Xavius / Claw hostility any more --
  `FurbolgClaw` is rebuilt around that; its holder bonus stays).

### N19 -- Illidan's cage: Maiev or Malfurion (READY, details *default*)
- *Decided* (maintainer, 0.81.4): when the Black Temple (`o00F`) is destroyed -- by anyone -- an **immovable cage**
  appears next to it with Illidan in it (the Broodmother's model, tinted). Then a race:
  - **Maiev near the cage** -> she extracts his powers: Illidan dies in the process, and Maiev becomes a half-demon --
    her hero is replaced by one with the **Avatar of Vengeance's model** (the Warden's ultimate in WC3), slightly bigger,
    with **chaos damage** and better stats (level, skills and items kept);
  - **a Druid hero near the cage** -> he purges the demonic infusions: **Illidan** joins the Druids as a hero with the
    **unused pre-demon model** (the stock night elf Illidan); **no Metamorphosis** -- a new ultimate that shows he is good
    now (*proposal*: "Penance" -- a channel that heals allies around him and burns demons; alternative: "Atonement" --
    he takes the damage his allies would suffer for a few seconds).
  - The extraction / purge has its own animation on the cage (beams into it, the cage glowing fel-green -> white for
    the purge, red for Maiev's extraction), then the transformation.
- *Default*: "near" = within 300 for 10 seconds without interruption; both near at once = nobody progresses; the cage
  vanishes after the race; the Ashtongue fallback (Illidari) runs as today otherwise (Illidan "gone for good" =
  in the cage).
- *Open*: if nobody comes -- the cage stays for good (*default*) or opens after N minutes and Illidan returns Neutral
  Hostile?

### Faction interactions (0.81.4)
Goal (maintainer): every start faction has a quest / objective / event with every other start faction -- directly or
in its region; allies count as interacting. The matrix (17 start factions, Garithos' path ignored) had 68 of 136 pairs
empty; N20 - N30 close 25 of them, N28, N34 and N35 more once they have a concept. Rule (maintainer): **no new
portals**.

### N20 -- The Scourge Invasion: flying citadels (READY, details *default*)
- *Decided* (maintainer, 0.81.4): an **Hourglass research** for the Scourge, available once **Dalaran and Lordaeron have
  both used their fallback**.
- *Decided*: up to three citadels, **one at a time** -- copies of the Ebon Blade's risen Acherus (`AcherusFlight`, one
  object for all three, not one per citadel). **Not movable, but in the air** (visually flying). They keep Acherus'
  abilities and get **Summon Zombies**. Each gets a **unique name** (set at spawn) so the emergency HQ teleport
  (`AiRecall`) can use it. A **countdown box** announces the next citadel.
- *Default* (maintainer: "you decide the order"): **Naxxramas** over Duskwood (Stormwind) with the research,
  **Naxxanar** over Loch Modan (Ironforge) 8 minutes later, **Kolramas** over Drustvar (Kul Tiras) 8 minutes after
  that (real Scourge strongholds' names). Acherus' Land / Take Flight toggle goes (they cannot move). Summon Zombies:
  autocast, 4 zombies with a 60-s life, 30-s cooldown (bots via `gen_spells.py`). A destroyed citadel does not come
  back.
- Pairs closed: Scourge with Stormwind, Ironforge, Kul Tiras.

### N21 -- Fel Horde: the Blood of Mannoroth (READY, details *default*)
- *Decided* (maintainer, 0.81.4): the **Fountain of Blood already on the map** (`nbfl`, Ashenvale, -10816 / 2688,
  `AllLegends.Neutral.FountainOfBlood`). A Fel Horde hero who reaches it **drinks the blood**: a **flat damage bonus**
  for the Fel Horde.
- *Decided*: then the Fel Horde can **revive Mannoroth** with a **3-minute channel** at the fountain, like Archimonde at
  Nordrassil (`ObjectiveChannelRect`, as in `QuestConsumeTree`). Mannoroth comes as their hero, **1.5x the size** of
  the existing `Nman` (too small today). His reward for the Fel Horde: a **+damage aura with a huge range**.
- *Decided*: **no reward** for the other factions for stopping the channel -- preventing the hero is reward enough;
  they have every reason to defend the area.
- *Decided* (maintainer, 0.81.4): **killing Mannoroth no longer cleanses the fountain** -- the Orcish Horde's
  **"Break the Blood Pact"** (`QuestBreakBloodPact`: Grom near the fountain reveals the preplaced, hidden `Nman` at
  -12658 / 2714; killing him opens Southern Ashenvale) is an early reward for the orcs, so a race against it could
  never be won by the Fel Horde. The fountain stays a fountain of blood; the Orcish Horde quest keeps its reward
  (code: drop the rename to "Cleansed Fountain" -- the "cleansing" is only that rename today).
- *Default*: the ritual uses the preplaced Mannoroth -- revives him if the orcs killed him, unhides him if they did not
  (the Orcish Horde quest then still counts his death with Grom nearby). Drinking and the ritual are open the whole
  game.
- *Open*: the size of the flat bonus (*proposal* +4; a grunt does about 20), and the aura's radius (*proposal* 4000).
- Pairs closed: Fel Horde with Orcish Horde, Tauren, Druids, Sentinels.

### N22 -- The Kaldorei Accord and the Horde (READY, details *default*)
- *Decided* (maintainer, 0.81.4): **Kaldorei Accord** -- an **Hourglass research** for Stormwind, Ironforge, Kul Tiras,
  the Druids and the Sentinels, from **minute 50**; a **new team** -- members leave their current team. **Only full
  teams** join (every living member of a team has researched it). **Not possible while the Great Alliance stands.**
- *Decided*: **the Horde** -- the same research for the Orcish Horde, the Tauren, the **Forsaken** and the **blood
  elves**: possible once the Forsaken **or** the blood elves exist; **no 50-minute timer**; the full-team rule applies
  only to the Orcish Horde / Tauren team; the new team is created once **at least 3** have researched it (the
  Forsaken or the blood elves + the Orcish Horde or the Tauren + one more).
- *Default*: the Kaldorei Accord forms once the full Night Elves team and at least one full Alliance team (the South
  Alliance) have researched it; nobody leaves an accord again. *Open*: "blood elves" = Quel'thalas or the Sunfury
  (conquerable: they serve whoever holds Netherstorm)? How `TeamVictory` counts a merged team.
- Pairs closed: Stormwind, Ironforge, Kul Tiras with the Druids and Sentinels; Quel'thalas with the Orcish Horde and
  Tauren (if the blood elves are Quel'thalas).

### N23 -- Alterac: the Blackrock Encampment can be captured (READY, details *default*)
- *Decided* (maintainer, 0.81.4): no new building or camp -- Lordaeron frees Alterac at the start, so the existing
  **Blackrock Encampment** (`o02H`, 11136 / 6656, the one the Legion gets at the start) becomes **capturable**. Its
  aura exists from the start, under a **name that also fits Lordaeron** when they hold it. The Orcish Horde and the
  Fel Horde race for it; the holder gets the building, the aura and a hero: **Orgrim Doomhammer** for the Orcish Horde,
  **Rend Blackhand** for the Fel Horde.
- *Default*: captured like a capital (`Capital.Capturable`: at 0 HP it changes owner); the hero once per faction;
  the aura +15% attack speed within 900 (*proposal*: "Banner of Alterac").
- Pairs closed: Orcish Horde with Lordaeron and the Fel Horde.

### N24 -- Halls of Ulduar: Ironforge against Ahn'Qiraj (READY)
- *Decided* (maintainer, 0.81.4): Ironforge gets the **same objectives** as Ahn'Qiraj's "Fiend of a Thousand Faces"
  (`QuestFiendThousandFaces`: Storm Peaks at control level 20 + Yogg-Saron dead); **whoever completes first**, the other
  quest fails. Ironforge's reward: **spell resistance** only -- reuse the Fel Horde's spell-resistance research /
  ability.
- Pair closed: Ironforge with the Scourge (Storm Peaks).

### N25 -- The void well: the Black Empire takes the Sunwell (READY, details *default*)
- *Decided* (maintainer, 0.81.4): when the **Black Empire** holds the **Sunwell CP at control level 10**, the Sunwell
  becomes a **Black Empire building** (the existing capture mechanic for buildings) and they get **corrupted
  Ren'dorei** in their roster -- reused elf models with the **Ethereals' cosmetic effect** (`EtherealFallback`:
  `SetUnitVertexColor(170, 140, 255, 135)` -- visual only, they attack normally); **no tinted models**.
- *Decided*: a **third Sunwell** (next to `n001` and the corrupted `n079`) for the void one. *Checked*: the cosmetic
  effect is a vertex colour and works on buildings too (applied once to the unit; reapply after an upgrade/replace).
- *Default*: the Ren'dorei train at the void Sunwell, limit 12.
- Pair closed: the Black Empire with Quel'thalas.

### N26 -- Sons of Lothar: Turalyon (READY, details *default*)
- *Decided* (maintainer, 0.81.4): Lordaeron's expedition through the existing Dark Portal; capturing **Hellfire** is
  enough. Reward: **Turalyon** as a **demi-hero** (revivable, does not level, like Lord Kazzak).
- *Default*: an allied capture (Stormwind's Honor Hold) does not count; Turalyon = a tinted paladin (no model yet).
- Pairs closed: Lordaeron with the Fel Horde and the Illidari.

### N27 -- Xavius' new master: the Black Empire and Satyrnaar (READY, details *default*)
- *Decided* (maintainer, 0.81.4): Satyrnaar is neutral and indestructible from the start (N18); the Black Empire can
  claim it -- Xavius served N'Zoth in the Emerald Nightmare; it becomes destructible once the Legion or the Black
  Empire owns it. **The Black Empire's quest fails if the Legion gets it.**
- *Default*: the Black Empire's objectives mirror "Whispers of Xavius" (a Black Empire hero in the ruins + a CP held in
  Kalimdor); Xavius becomes their demi-hero, as for the Legion.
- Pair closed: the Black Empire with the Legion.

### N28 -- Ner'zhul's Legacy (no concept yet)
- A "what if" between the Scourge and the Fel Horde: the Lich King was once Ner'zhul, chieftain of the Shadowmoon.
  Seeds only: the Lich King pulls Shadowmoon orcs away from the Fel Horde, or the Fel Horde claims Ner'zhul's power.
- Would close: the Scourge with the Fel Horde.

### N29 -- Grim Batol: red dragons (READY)
- *Decided* (maintainer, 0.81.4): **whoever controls Grim Batol** trains **red dragons** -- only at the building itself
  (`h01Z`), **limit 4**. Lordaeron and Quel'thalas get it as a quest (mainly information).
- *Default*: no Alexstrasza hero (an Aspect, neutral in the lore); *proposal*: a chained, invulnerable Alexstrasza in
  Grim Batol as decoration, the reason the dragons can be trained.
- Pairs closed: Twilight's Hammer with Lordaeron and Quel'thalas.

### N30 -- The Avatar of Sargeras: the Legion against the Old Gods (READY, details *default*)
- *Decided* (maintainer, 0.81.4): the Legion can **create the Avatar of Sargeras** once **Deathwing, C'Thun, N'Zoth
  and Yogg-Saron** (the boss in Northrend) are **destroyed** -- by anyone. Lore: Sargeras' crusade exists to stop the
  void's corruption of the world-soul.
- *Default*: an Hourglass research for the Legion that unlocks once all four are dead; one Avatar, a hero that does
  not revive; a new object (none exists yet). Deaths before the summon count too. *Open*: his model and abilities.
- Pairs closed: the Legion with Ahn'Qiraj and Twilight's Hammer (the Black Empire already via N27).

### N32 -- The Well of Eternity: more claimants (*open*)
- Today a reward only for the blood elves (Sunfury, `QuestWellOfEternity`). Lore claimants: the **Legion** (the
  original gate for Sargeras), the **Illidari** (Illidan made the second well from its vials), the **Druids** (they
  destroyed it and planted Nordrassil on the second -- they would seal it), the **Black Empire** / Nazjatar (Azshara,
  N'Zoth's servant), **Dalaran** (arcane -- weaker in the lore). *Proposal*: a different reward per claimant, the
  first claim locks the others.

### N16 -- Garithos' path: Arthas as a storyteller, a reward and a new hero
- Arthas on Garithos' path is not playable: a unit that cannot move, playing a fight animation against Murdock (name
  to confirm) without doing damage -- like Rexxar's start fighting the ogres.
- When something big happens to Lordaeron, Arthas moves to another spot and tells his part of the story.
- Arthas gives Garithos a quest reward: an item that summons two murlocs.
- Garithos' path gets a new hero from a quest in Northrend. Open: which hero, which quest.

### N33 -- Utgarde Keep becomes capturable (READY, details *default*)
- *Checked* (0.81.4): Utgarde Keep (`h00O`, a Scourge capital: trains Vrykul -- Mammoth Rider, Vrykul Warrior, Vrykul
  Berserk -- with a Devotion Aura) goes to whoever completes **"The Ascension"** (`QuestLichKingArthas`: Arthas level 12
  casts Ascend on the Frozen Throne) -- normally the Scourge. It is registered `Capturable = true`, but it has `Avul` in
  its object data and no protectors, so nobody can ever damage, let alone capture it.
- *Decided* (maintainer, 0.81.4): make it capturable. *Default*: it stays invulnerable while neutral; once a faction
  owns it (the Ascension), `Avul` is removed and the capital rule applies (at 0 HP it changes owner).

### N34 -- Kul Tiras invades Kalimdor (*open*)
- Idea (maintainer, 0.81.4): an invasion event for Kul Tiras into Kalimdor. Lore: Daelin Proudmoore's fleet landed in
  Durotar (Tiragarde Keep) in The Frozen Throne. Rule: no new portals -- by ship. *Open*: the condition, where they
  land, the target and the reward.
- Would close: Kul Tiras with the Orcish Horde, the Tauren (and more, depending on the landing).

### N35 -- Quel'thalas and the Sentinels: a reunification (*open*)
- Idea (maintainer, 0.81.4): some reunification between Quel'thalas and the Sentinels -- the high elves descend from
  the Highborne the Kaldorei exiled. *Open*: the condition, what each side gets, how it fits N22 (the Horde could
  also take the blood elves).
- Would close: Quel'thalas with the Sentinels and the Druids.

## Tools and measurement

### T3 -- Neutral buildings and heroes that do nothing (maintainer, 0.81.4)
- Goal: find clickable Neutral Passive buildings (and indestructible neutral heroes) that never change owner and do
  nothing, and give them a purpose (e.g. troll buildings as a reward when the trolls take their area). Neutral Hostile
  does not count.
- A static scan (0.81.4: preplaced units, no code reference, outside every rect the code rescues from) is unreliable
  -- the code often uses coordinates. Candidates it found: Barracks (15200 / -608) and Lumber Mill (16256 / -768) at
  the Thandol Span; a village east of Southshore (Windmill 15168 / 2560, Granary 14336 / 2816, Farm 15808 / 2496,
  Barracks 17056 / 2528, Inn 16960 / 1728); troll huts at Zul'Aman and Zul'Gurub; orc buildings in Stranglethorn
  (likely Grom'gol: Altar of Storms, Voodoo Lounge, Spirit Lodge); troll buildings near the Echo Isles (Sen'jin:
  Altar of Loa, Training Ground, Spirit Lodge, Watch Tower); huts in the Blasted
  Lands; two High Elven buildings (20000 / 14050); the Tauren Chieftain `Otch` (-12787 / -3416, invulnerable).
- *Proposal*: a runtime check instead -- a `-neutrals` command / dump section at minute 30 lists every Neutral
  Passive building and hero with type and position; whatever is still there and not a shop, waygate or CP is a
  candidate.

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
