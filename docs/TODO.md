# TODO

Open work and checks only. `[you]` = needs a decision or in-game data from the maintainer, `[ai]` = implementation
work. A finished item is deleted here and recorded in `CHANGELOG.md`; designs and ideas go to `docs/DESIGN.md`; how to
test: `docs/TESTING.md`. The older lists (playtest lists 0.46 - 0.72, phase plans, old bug lists) are in
`docs/history/TODO-archive.md` -- partly reviewed in 0.80.3, see "Next round". Current version: 0.82.1.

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

- [you] **Great Alliance (0.80.4), defaults to confirm** -- built this way, say if one is wrong:
  - The truce-end announcement (lore text was *open*): "The truce is over. Old grievances boil over -- the levy for
    the internment camps, Lordaeron's debts from the Second War, the fate of Alterac ..." (`GreatAlliance.EndTruce`).
  - The two sides are WL's teams "North Alliance" / "South Alliance" (the concept said "Northern / Southern
    Alliance"; renaming WL's teams touches WL code and the Chinese texts).
  - The tax runs on Garithos' path too (the alliance does, *decided*). (0.82.0, C12: the span is open from the start,
    convoys leave every 5 minutes from minute 5.)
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

## The maintainer's notes (paper, 0.82.1)

Read from a photo of handwritten notes (2026-12-11), answered by the maintainer on 2026-12-12.

### I20 -- Azjol-Nerub: the gate hall's two doors are too close (READY)
- *Decided* (maintainer, 0.82.1): the two exits are simply too close to each other. Today both rune doors stand 560
  apart on one line: Sapphiron's gate (the instance's gate, -15620 / -25200 -> -2728 / 18824) and the Icecrown wall
  (`AzjolNerubSeat`, -16180 / -25200 -> -5547 / 23800).
- *Default*: Sapphiron's gate stays; the Icecrown door moves to the hall's other end (at least 1,200 apart, on walkable
  ground, its door doodad with it).

### I21 -- The Deadmines arena: the fences are badly placed (READY)
- *Decided* (maintainer, 0.82.1): the fences stay, but placed properly -- today there are many spaces between pieces
  and vertical pieces mixed with horizontal ones; barrels and the like as extras would be nice.
- Why (`void_layout_0814.py`): the script **guessed** the pieces' length (256 / 128) and their facing (0 / 90 degrees)
  instead of reading them from the models, and it **skipped** a piece wherever the ground under it was not walkable --
  hence the gaps and the turned pieces; no corner pieces.
- Fix: read the real length and native axis of `VOfl` / `VOfs` from their models (or measure one piece in game), one
  facing per side, pieces end to end at that pitch, corner posts, no skipping (the map's edge closes the west side
  only); the baked pathing cells follow the new pieces. Then props along the inside: barrels, crates, ore carts, a
  broken mine support.

### I22 -- The pass gate by the Twilight Citadel sits slightly off its arch
- *Decided* (maintainer, 0.82.1): the gate near the Twilight Citadel -- almost under the arch asset, but slightly off.
- Code (`TwilightStart.Gate`): the pass's wooden gate is replaced by the Elven Gate (`h01X`, open) at 18048 / -2176.
  The arch's two pillars (doodad `D01K`) stand at 17658 / -2184 and 18438 / -2175 -- their middle is 18048 / -2180, so
  x matches; the offset is in y or in the gate model's own pivot / facing.
- [you] which way it is off (a screenshot from above is enough) -- then move or turn it by that amount.

### I23 -- The Spider Throne is destroyed by neutrals (READY)
- *Confirmed* (maintainer, 0.82.1): a faction got the throne through the quest (automatically), then the neutrals
  destroyed it.
- `AzjolNerub.cs`: the throne turns vulnerable the moment a quest wins it, while Queen Nezar'Azret and the hall's creeps
  (Neutral Hostile) are still alive. Fix (*default*): the throne stays invulnerable while a Neutral Hostile unit lives
  in the throne hall (checked every 2 s, released once the hall is clear).

### I24 -- Nazjatar: a hostile building at the start
- `NazjatarFallback.cs`: the naga's base waits (visible, invulnerable) as **Neutral Extra** (player 26) -- WL clears
  Neutral Passive units in its regions. Neutral Extra is hostile to players by default (red, attack-move targets it).
- *Proposal*: passive alliance both ways between every player and Neutral Extra.
- The maintainer's worry (0.82.1): does it clash with mechanics like the Kalimdor (Quilboar) plague? *Checked*: the
  plague does not use player 26. Its users: the bot portals (`AiLegion`), Kezan's unruled slave camps, the waiting
  units of Deepholm and Nazjatar, the Timbermaw entrance. With the passive alliance, players no longer auto-attack an
  unruled slave camp (an explicit attack order still works). [you] fine, or only change the Nazjatar base?

### I25 -- Deathwing must fight: he loses life, life steal slows it (READY, numbers *default*)
- *Decided* (maintainer, 0.82.1, a feature, not a bug): Deathwing **loses life by himself** and has a **small vampiric
  effect**, so fighting slows his death a bit. The vampiric ability's **tooltip explains** that he loses life
  constantly.
- Today the code does the opposite (0.81.3: "he never regains life" -- `DeathwingHealth` takes back every gain every
  0.25 s, life steal included; his regeneration is 0, not negative). Change: drop the clamp, a negative regeneration
  on `UZwx`, a life-steal passive.
- *Default*: -10 life per second; life steal 15% of his attack damage; the passive "Hunger of the Destroyer": "Deathwing
  burns away -- he loses 10 life every second and can never regenerate. His attacks steal 15% of the damage dealt as
  life." *Open*: whether heals from others still count (*default*: yes, no clamp at all).

### I26 -- Deathwing: later, and dies for good (READY, the time *default*)
- *Decided* (maintainer, 0.82.1): a rule -- he spawns **too early** for the game's balance, and he must **die forever**.
- Today: the ritual can wake him from turn 30 (a bot within 15 minutes of reaching him); he is a normal hero made by
  code (`DeepholmEvent.AwakenDeathwing`) -- *check*: whether a Twilight altar offers his revive (WC3 altars revive the
  owner's dead heroes); if so, block it (remove him when he dies).
- *Default*: the earliest awakening moves from turn 30 to **turn 45**. [you] the turn.

### N36 -- Zuldazar and Kezan: a conquerable building each, for the emergency recall (READY, names *default*)
- *Decided* (maintainer, 0.82.1): the problem is that nobody can emergency-recall there, because the waiting bases'
  buildings are indestructible -- they stay indestructible. New: one building in each area that is **conquerable**,
  with a **unique name**, a **flavour ability**, and **on the recall list** (the emergency HQ teleport):
  - **Zuldazar**: a temple asset that is not clickable today becomes the building;
  - **Kezan**: the factory building near Kezan.
- *Default*: "Atal'Dazar, Temple of the Loa" (flavour: "Blessing of the Loa", +10% movement speed nearby) and the
  "Kaja'mite Works" (flavour: "Kaja'mite Rush", +10% attack speed nearby); conquered like a capital (at 0 HP it goes to
  the attacker), Neutral Passive at the start.

### N37 -- Northrend's furbolgs: the great stump (READY for a concept, details *default*)
- *Decided* (maintainer, 0.82.1): a **big tree stump asset** in Northrend becomes a **clickable building for quests**.
  At the start there are **snow furbolgs** there (killed very quickly). The Furbolgs get a quest, access to the snow
  furbolgs and some effect.
- Lore: Northrend's furbolgs live in the Grizzly Hills -- the **Grizzlemaw** (friendly, they keep Ursoc's memory: the
  bear god fell and was buried there, "Ursoc's Den"), the **Redfang** and **Frostpaw** (hostile). It ties to the
  Furbolgs' Claw of Ursoc.
- *Default*: quest "The Grizzlemaw" (Furbolgs): the holder of the Claw of Ursoc brings it to the stump (the hero
  within 400). Reward: the stump becomes the Furbolgs' (indestructible, recall-able), trains **Grizzlemaw snow
  furbolgs** (limit 6) and gives "Ursoc's Den": +1 armour and frost resistance (slow reduced) for all furbolgs. The
  snow furbolgs at the stump become Neutral Passive (no longer attacked) until the quest ends or fails.

### N38 -- Ahn'Qiraj's dig into Azjol-Nerub: make it a research (READY, *default*)
- *Decided* (maintainer, 0.82.1): the dig is not intuitive for humans and bots do not use it; the 90 s are fine.
- *Default*: a research "Dig the Sundered Tunnels" (90 s) at Ahn'Qiraj's main hall, available under the same condition
  as the dig today; finishing it opens the wall. Humans find a button, bots research it like any other step.

### N39 -- Less gold overall (needs more thought)
- Note: "reduce overall gold". Maintainer (0.82.1): extremely difficult, needs more thought; removing 5 gold from
  every CP could already help.
- To measure first: income per faction over time (T2), the share of CP income vs. quests / events.

### I27 -- Azjol-Nerub's layout is messy (READY)
- Maintainer (0.82.1, replaces "nerf"): several passages are blocked, the **Spider Throne cannot be reached**, and some
  paths look closed but are walkable (the assets there are visual only).
- Fix: a pathing pass over the whole dungeon -- a tool that lists every doodad without pathing over walkable cells and
  every blocked cell without a visible asset; then open the throne hall's way, block what looks closed (or remove the
  asset), and re-run the route graph (`gen_routes.py`).

### N41 -- A CP for the Legion Stronghold (the early fallback) (READY, *default*)
- Maintainer (0.82.1): "Control point for the Legion Stronghold -- did we remove it? We need one for the early fallback
  if the Stronghold never was part of the Legion."
- *Checked*: nothing was removed -- there never was a CP at the Stronghold (`u00G`, 20128 / -23776, Neutral Passive
  until the summon; same in 0.81.3 and 0.80.6). The early fallback (C8, `ObjectiveLegionBroken`) watches **Nath'raxas
  Hold** (`n03A`, 18944 / -30464), the Legion's own start CP in Argus' south, 6,700 away.
- *Default*: a new CP **"Legion Stronghold"** beside the Stronghold, Neutral Hostile (guarded) before the summon and
  the Legion's at the summon; before the summon an enemy taking it breaks the Legion (instead of Nath'raxas Hold).

## Bugs, to investigate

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

### I11 -- The Fel Horde never trains Kazzak
- Kazzak (`n05T`, "Kazzak the Supreme", a demi-hero: a unit with limit 1, not a hero) is trained at the Fel Horde's
  altar (`o02V`); the bot's data knows it (`AiData.Trains`). Likely cause: the bot trains heroes at altars
  (`AiAltars`) and units only at producer buildings (barracks, magic, specialist ...), so a unit sold at an altar
  falls between both. Check, then let the altar's units count as production. Same check for other demi-heroes.

### I12 -- Outland elves (Sunfury) and their troops
- Your note: "Outland elves are building troops and I k ow why" -- I read it as "are NOT building troops and I don't
  know why". Correct me if it was the other way round. Check with a dump: production buildings, budget, categories (I9).

### I14 -- Garithos' path: more than one Garithos
- Several Garithos can exist; the first one seems to vanish when killed and cannot be revived. Find out how he is
  created on this path (quest reward, legend registration) and why a second one appears.

### I15 -- The three newest artifacts are slightly bugged
- Which three, and what is wrong with each: to note in the next game (name, owner, what happens).
- 0.82.1, cause found for one or two (maintainer's note: "Claw of Ursoc has an active but it is broken"): the fork's
  four artifacts (`content_088.py`: Claw of Ursoc `IZq0`, Benediction `IZq1`, Pearl of the Grimscale `IZq2`,
  Blackmane Warbanner `IZq3`) copy the Scepter of the Queen (`I00I`), including **"usable" (`iusa = 1`)**. Benediction
  (a heal) and the Pearl (area armour) have an active ability; the **Claw** (+10 Strength, bash) and the **Warbanner**
  (+Strength, Command Aura) have none -- their button does nothing. Fix: `iusa = 0` for those two (and an `utip`, both
  have an empty tooltip title).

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

### C5 -- Book of Medivh: new spells for every faction
- Status (maintainer, 0.81.4): the book has **two spells** now -- a pseudo "Voodoo" and the portal (B4, 0.80.4: in its
  spell book `A0BT`). [you] Check whether the Voodoo spell works (one cast, a screenshot of the effect). The old idea
  list (Guardian's Banishment, Scrying of Karazhan, Path of the Magus, Echo of the Last Guardian) stays a pool *if* a
  third spell is wanted -- *open*.

### C6 -- Flying units: "walking flyers" (0.82.0: one-unit test `hgry` built; full list awaits playtest)
- *Decided* (maintainer, 0.81.4 discussion): flyers must **NOT** fly over hills and water -- they follow the ground's
  paths (chokepoints, Deepholm's lanes, the defence lines on the hills) -- but **combat stays exactly as today**: they
  are air units with their flying height; ground melee cannot hit them, anti-air can; a net or a web (Ensnare, Web)
  pulls them down so that melee can hit them, as now.
- 0.82.0: built `tools/shattered-legacies/content/walking_flyers.py` and applied `--single hgry` (`umvt=foot`,
  `utar=air`, stock `umvh=240`, `umvf=90`, collision `ucol` unchanged) + `-testkit flyers` + `AiRecall` `MoveType` check.
- [you] **Playtest `hgry` via `-testkit flyers`** (`docs/TESTING.md` "0.82.0 checks"): verify ground pathing, melee
  immunity, anti-air targeting, Ensnare/Web grounding, animations, and whether narrow passes show body-blocking (only
  shrink `ucol` if body-blocking occurs).
- [you] **Decide before the full flyer sweep**: should hero/boss flyers (`UZwx` Deathwing, `EZn1` Kalecgos Dragon Form,
  `OZj6`/`OZj7`/`OZja`/`OZjb` Harpy heroes -- note Harpy heroes inherit `utar=ground`) and morph forms (`edtm` Storm
  Crow Form, `ugrm` Gargoyle) be included or left as true flyers? (Not included by default.)

### C9 -- Twilight's Hammer starts in Deepholm (open: Ny'alotha passage event & hills' bosses)
- Built through 0.82.0: Deepholm snake start, ritual circle (no heroes), Turn 30 Deathwing, `QuestRitualOfTheRift`,
  `QuestReturnToHighlands`, `HourOfMadness` (N10 + 3 Whispering Obelisks), Twilight altar hero registration.
- *Open*:
  - Event/condition that opens the sealed Deepholm -> Ny'alotha passage (`Terrain/Seals.cs`, `Seals.Nyalotha`; lore:
    N'Zoth's tunnels under Deepholm).
  - Deepholm hills' bosses (concrete specs per boss: name, place, model, stats, 2 abilities, drop).
  - Reported channel button: I5.

### C11 -- Dalaran: limits and a soft fallback (open: fallback roster price)
- 0.81.4: the golem limit holds -- "Crystalsong Forest" turns existing Earth Golems into Crystal Golems (never > 6).
- 0.82.0: built the soft fallback to Theramore when the Violet Citadel falls (`DalaranFallback.cs`, works when Jaina is
  dead and for bots, keeps Dalaran faction intact).
- *Open* (*decided*: later): the fallback's roster price (lower unit limits or units removed from the roster).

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
- *Decided* (0.82.1): the flat bonus **+4 damage**, the aura's radius **4000**.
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
  Alliance) have researched it; nobody leaves an accord again. *Decided* (0.82.1): the "blood elves" are the
  **Sunfury**. *Open*: how `TeamVictory` counts a merged team.
- Pairs closed: Stormwind, Ironforge, Kul Tiras with the Druids and Sentinels.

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
- *Decided* (maintainer, 0.82.1):
  - **Model**: Kazzak's demon model at **5x** size, with the Ethereals' cosmetic look (`SetUnitVertexColor`) tinted
    darker, almost black.
  - **Also needs the Eye of Sargeras**, and a **ritual**: created at the **Tomb of Sargeras**.
  - **Walks over water** (*default*: movement type hover).
  - **Three ultimates, no other abilities**, all with a big radius, each **3 levels**:
    1. **Starfall** with meteors as the particles, **no channel**;
    2. **Volcanic eruption** -- four volcanoes around him (north, south, west, east, 500 away); he channels, no target;
    3. **another existing ultimate, "on crack"** -- *open*. *Proposals*: Rain of Chaos (Archimonde: infernals rain in a
       huge area), Doom on every enemy hero in range, or Inferno x5 (five infernals at once).
- *Default*: the ritual = the Legion's hero holding the Eye of Sargeras channels 3 minutes at the Tomb
  (`ObjectiveChannelRect`, as N21); one Avatar, a hero that does not revive; deaths of the four before the summon
  count too. *Open*: his life, damage and the ultimates' numbers per level.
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
