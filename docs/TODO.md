# TODO

Open work and checks only. `[you]` = needs a decision or in-game data from the maintainer, `[ai]` = implementation
work. A finished item is deleted here and recorded in `CHANGELOG.md`; designs and ideas go to `docs/DESIGN.md`; how to
test: `docs/TESTING.md`. The older lists (playtest lists 0.46 - 0.72, phase plans, old bug lists) are in
`docs/history/TODO-archive.md` -- partly reviewed in 0.80.3, see "Next round". Current version: 0.85.5.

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

Read from a photo of handwritten notes (2026-12-11), answered by the maintainer on 2026-12-12. (Completed in 0.83.0 and moved to `CHANGELOG.md`: I20, I21, I23, I25, I26, I27, N36, N37, N38, N41.)

### I22 -- The pass gate by the Twilight Citadel sits slightly off its arch
- *Decided* (maintainer, 0.82.1): the gate near the Twilight Citadel -- almost under the arch asset, but slightly off.
- Code (`TwilightStart.Gate`): the pass's wooden gate is replaced by the Elven Gate (`h01X`, open) at 18048 / -2176.
  The arch's two pillars (doodad `D01K`) stand at 17658 / -2184 and 18438 / -2175 -- their middle is 18048 / -2180, so
  x matches; the offset is in y or in the gate model's own pivot / facing.
- [you] which way it is off (a screenshot from above is enough) -- then move or turn it by that amount.

### I24 -- Nazjatar: a hostile building at the start
- `NazjatarFallback.cs`: the naga's base waits (visible, invulnerable) as **Neutral Extra** (player 26) -- WL clears
  Neutral Passive units in its regions. Neutral Extra is hostile to players by default (red, attack-move targets it).
- *Proposal*: passive alliance both ways between every player and Neutral Extra.
- The maintainer's worry (0.82.1): does it clash with mechanics like the Kalimdor (Quilboar) plague? *Checked*: the
  plague does not use player 26. Its users: the bot portals (`AiLegion`), Kezan's unruled slave camps, the waiting
  units of Deepholm and Nazjatar, the Timbermaw entrance. With the passive alliance, players no longer auto-attack an
  unruled slave camp (an explicit attack order still works). [you] fine, or only change the Nazjatar base?

### N39 -- Less gold overall (needs more thought)
- Note: "reduce overall gold". Maintainer (0.82.1): extremely difficult, needs more thought; removing 5 gold from
  every CP could already help.
- To measure first: income per faction over time (T2, built in 0.83.0), the share of CP income vs. quests / events.

## The maintainer's 0.83.0 playtest (2026-12-13)

Fixed in 0.83.1: the list in `CHANGELOG.md`. Open:

### I29 -- Gilneas: units wait beside the Greymane Wall
- Maintainer: Gilneas' units wait on the other side of the wall although there are enough ways out.
- Looked at in 0.83.1: the wall is a line of pathing blockers (`YTlb`, y 2656) with Greymane's Gate (6912, 2688) in
  a 640-wide opening; the route graph crosses there (edge 609 -> 92), the bot opened the gate at 65:26. The 256-unit
  route regions along the wall mix both sides (cells at y 2560-2816), so a unit north of the wall can count as south
  and the reverse. Not proven to be the cause; the dump does not say where the units stood.
- [you] a screenshot (where they wait, which side) or `-trail on` + `-dump` while it happens.

### N43 -- Stasis chambers (Ethereals): better than "go there" quests
- Maintainer: badly placed, only "walk to it" quests, the third one cannot be found.
- [ai] proposal for the next round: a chamber is a structure that must be held or channelled (like the Fountain's
  ritual), marked on the minimap from the start, each one in a CP area; or one stasis quest with three objectives that
  show their positions.

### N45 -- Fallback factions need food
- Some fallbacks cannot build food buildings. [ai] a bot production rule: build food while the cap is below what the
  CPs allow (`Rules/FoodCap.cs`); fallbacks without a food building get one indestructible food giver at their HQ.

### N47 -- Azjol-Nerub: 179 of 376 objects gone in 0.83.0
- 0.83.0's cleanup removed `B011` x40, `YTpc` / `YTpb`, `B009` x26 ... (the invisible 24p blockers) and some visible
  props; the audit says all landmarks are connected. [you] look at the kingdom in game: is anything missing that
  should be there?

### N48 -- Unflyable terrain (BUILT 0.83.2), the void push-out, Archaedas (spec for Antigravity; on hold)
- **Unflyable terrain**: built in 0.83.2 (`unflyable.py`: every unwalkable cell unflyable; bridges and forests stay
  open by themselves; airships fly sky lanes, `Terrain/SkyLanes.cs`). **Checked by the maintainer (0.83.3, 2026-12-15):
  `-testkit flyers` works -- the Gryphon Rider cannot cross hills or water but flies over trees; the proof of concept
  for the flyer rework stands.** Still [you] in a real game: which places need an exception rectangle (`EXCEPTIONS`
  in the tool)? Decide: island flyers (Teldrassil,
  Zandalar, Northrend's frost wyrms) can no longer leave by air, and WC3's transports cannot load flyers -- only the
  bots' ferries carry them. Keep it, give those factions a zeppelin, or open sea lanes as exceptions?
- **Void push-out**: one push-out for every void area, its region generated offline from the terrain tile type (the
  boundary tiles), instead of rectangles; units that end up in the void are moved to the nearest walkable cell.
  The one exception: Archaedas while Earthmelded (he moves under stone).
- **Archaedas** (Ironforge, quest at Uldaman): "The Discs of Norgannon" -- bring a hero to the Northern Badlands
  (`n02M`, 16960 / -9216) and use Awaken; lore: the Titan watcher wakes, finds the dwarves (the earthen's heirs)
  guarding the discs and joins Ironforge against the Old Gods. Kit: Q Awaken the Watchers, W Bouncing Boulder (a
  chain of stone that stuns), E Granite Skin, R Shatter (Reincarnation based, 120 s cooldown: he breaks into
  fragments that reform), Reform (autocast, so bots use it), Z Earthmeld. Fragments younger than 10 s do not split
  again and have no Earthmeld.

## The maintainer's notes (2026-12-14) and the 0.83.1 long game

Answers to the questions about the paper notes. Fixed in 0.83.3: the build, hero skills, summons, revives (see
`CHANGELOG.md`). Open:

### Checks [you]
- **Twilight fallback**: the 0.83.1 game's heartbeat shows it fired (P19 Twilight's Hammer -> Dragonmaw at 56:40).
  Check in game that the fallback rule holds (only after Cho'gall died or the Twilight Citadel was lost).
- **Marin Noggenfogger** must not come with the Ethereals (Fel Horde -> Ethereals at 66:53 in that game): check
  whether he still spawns.
- **Capital Palace / Undercity**: check again whether the Undercity spawns reliably.
- Stasis chamber "breached": already N43 / N44.

### I31 -- Spider Throne: centre it horizontally
- Vertically right. Horizontally it must sit on the axis of the gap between the two walls in front of it; the CP goes
  into that gap. [ai] measure the gap from the doodads, move the throne and the CP.

### I32 -- Hourglass: "Portal to Orgrimmar" / "Fel Ashenvale" shown to every faction
- The techs appear in other factions' Hourglass although only the orcs can use them. [ai] orc only (the Hourglass
  data per faction, `Timelines/Core/HourglassData.g.cs` and its generator).

### I33 -- Sunfury (and other bots) sit on their gold
- 0.83.1 game, 70 min: the Sunfury had 13,520 gold, army 1, food 2 / 113; they never trained a unit of the Training
  Quarter or the Lyceum (Centurion, Bowman, Astromancer ...), only Scorpions and Ancients from the Ancient Pool; the
  builder said "production satisfied". The Mastermind was ordered at the Altar of Blood 10 times and started once.
  Others with big banks and small armies: Forsaken 8,300 / 2, Centaur 12,000 / 25, Furbolgs 12,400 / 3, Ashtongue
  16,100 / 22, Nazjatar 11,700 / 5 (the Defias 54,600 at food 60 / 12: N45).
- Suspect: the builder counts a producer by WC3's dependency equivalents (`FamilyCount`, "loose" count), so a
  building of another faction can stand in for the Training Quarter while it trains nothing for them.
- 0.83.3 dumps `prod=<trainers>/<queued>(why)` on the BOTS line. [you] one more game with `-autodump`.

### N49 -- Autopilot modes
- `-autopilot -noheroes` (the bot plays the army, the human his heroes) and `-autopilot full` (everything, as now).

### N50 -- Difficulty: Easy = half the bot income
- Easy: bots get 50 % income, the rest unchanged. The hardest level stays as it is; the levels between are spaced
  evenly between the two (`AiDifficulty`).

### N51 -- Text structure: no semicolons
- Tooltips, buttons, quest lore and objectives use short sentences and line breaks instead of semicolons. [ai] a
  check over the map data and the quest strings, then rewrite (both languages).

### N52 -- Legion Stronghold CP
- Worth 20 gold. Given early, as the reward of a quest: beat the creeps next to it (make them stronger). The tech and
  Archimonde stay the reward of the summoning.

### N55 -- An alliance of desperation
- North Alliance and South Alliance: when the two teams together miss two factions, they merge like the Great
  Alliance, but out of desperation, putting their differences aside. Not called "Great Alliance" -- [you] a name
  (proposals: "The Last Bastion", "The Desperate Alliance", "The Remnant Alliance"; 0.84.0: "The Grand Alliance" -- a
  lore name of the later Alliance --, "The Last Alliance", "The Concord of Kings"). 0.84.0: it is a GOOD team for the
  alignment rule (`docs/DESIGN.md`, "Timelines" 16).

### N56 -- Crown of the Triumvirate: a hunt quest
- Replaces the current quest (no "Velen alive" condition). Three parts, one combined artifact: Kil'jaeden's Crest of
  Knowledge (fuchsia), Archimonde's Sigil of Awakening (purple), Velen's Eye of Prophecy (light pink). Velen starts
  with the Eye, Archimonde with the Sigil; the Crest is held by a boss: a tinted naaru / L'ura hero. The combined
  item gives "Light's Judgment" (beams of light falling like Starfall).

## Timeline direction 0.84.0 -- playtest checks

**0.85.0 state**: the maintainer's first run of the 0.84.0 code (2026-12-15) loaded with the scoreboard and ran the
first 3 minutes without visible errors. 0.85.0 fixes what the review found (`CHANGELOG.md`). Next checks, in this order:

- [you] **Temptations (`-testtempt`, 10 min)**: the suggested session in `docs/TESTING.md`, "Temptation test" -- the
  offer appears after `weaken orcs`; accept -> Neeru replaces Thrall, D19 / D20 open; trolls accept -> Vol'jin exiled,
  "Blood of the Soulflayer"; `kj` closes the slot. Then once with `offer scarlet` (it never opened before 0.85.0).
- [you] **The quest rewards that were unreachable in 0.84.0** (each now qualified): Unchain Magtheridon (the Legion
  gets him), Blood of the Soulflayer (Hakkar appears), The Lich King's Knights (the early Ebon Blade), Ratchet Outpost
  and Trade with Kezan (Gazlowe's outpost, the zeppelin starts).
- [you] **The troll start**: the Sen'jin units (the converted buildings too) stay paused until the opening cinematic
  ends, like every other start; Zalazane stands still until then.
- [you] **Furbolgs, Defias, Centaur**: their heroes and buildings are back to the 0.83.3 data (the 0.84.0 code had
  re-run `minor_factions.py` and reset them) -- Nafien's custom skills, Ratsbon's and Clessington's pillage
  replacement, the Centaur khans, the Totem Lodge and the Shrine of Ursoc.
- [you] **A long game** after these: the alignment handlers (`Conquest.OnAlignmentChanged`) run first when a vassal's
  master changes sides -- the 0.84.0 delegate shape could break exactly there, not at map start.


All planned 0.84.0 items (C6 flyer transport + Deathwing/Kalecgos naval transport, N57 - N74, N44, N53, N54, I30, Satyrnaar = Felwood `n07C`, and D18 Thrall -> Neeru Fireblade `OZa3`) are built. Required in-game checks:

- [you] **C6 / N48 (`-testkit flyers`)**: load `hgry` (Gryphon Rider), `n065` (Green Dragon), `EZn1` (Kalecgos Dragon Form), and `UZwx` (Deathwing) into the friendly `hbot` Transport Ship at a coast, sail across water, unload via `Unload Flyers [E]` (`AZa4`) or `Sdro`, and sink a loaded ship over deep water to confirm passenger drowning.
- [you] **N59 (P9 Trolls lobby & multiplayer check)**: verify the new P9 slot (`Darkspear Tribe`, `sloc` at Sen'jin) in the
  lobby and run a 2-client minute-2 multiplayer test (`docs/LESSONS.md` rule 21). Also look at Hakkar's model (`UZa5`,
  scaled 3.2x `Hero_Executus.mdl`).
- [you] **New hero skills check (`AGENTS.md` rule 9)**: hand-learn every new 0.84.0 hero's skills to level 2 before long
  games (`HZa0` Darkened Naaru, `UZa4` Balnazzar, `NZa0` Orc Gazlowe, `UZa5` Hakkar, `OZa0` Mok'Morokk, `OZa1` Alzzin,
  `UZa6` Zevrim, `OZa2` Warbringer O'mrogg, `OZa3` Neeru Fireblade, `UZa8` Varimathras).
- [you] **N63 - N73 playtest spots**: verify Skywall pre-fall levy seats (`nVXP`/`n0BK`), marching Ragnaros (`N00D`) +
  Sulfuras drop + Dark Iron kill reward, level-12 Dimensius + Consortium's Contract caravans, chained Magtheridon at Black
  Citadel (`n055`) + Legion unchain channel, Scourge early Acherus + Thassarian carryover, Sunfury Kil'jaeden vassal guard,
  Legion's 500g temptation slot + D18-D22 timers (including Thrall -> Neeru Fireblade `OZa3` + failing `"The World-Shaman"`).

### N76 -- The trolls' start area: the Echo Isles cluster (layout built 0.85.1)
- Done in 0.85.1 (`terrain/layout_0851.py`, `docs/FEATURES.md` "The new layout"): round 2 spread the cluster over the
  old Nazjatar sea -- Darkspear Isle (Echo Isles grown east), Bloodtalon Shore east, Spitescale Cove (CP 10) north-east,
  fords Echo -> Bloodtalon -> Spitescale; The Abyss is no area any more (its CP moved into the Maelstrom's ring).
  Tel'Abim (CP 10) is the hub to Alcaz Isle, Kezan and Zandalar.
- [you] playtest: does the trolls' area feel big enough, do the fords make the islands one place, is the Horde's
  first contact with others still too early (then option E: rocks on a ford, opened at a turn). Kezan and Zandalar
  can be walked to from Kalimdor now (Alcaz Isle -> Tel'Abim): does that hurt Kezan or Zandalar?

## The new layout -- next steps (maintainer's order: the layout first, then this; `docs/DESIGN.md` "Map layout 0.85.1")

### N77 -- The trolls' start quest on the outer island (DONE 0.85.3)
- Done 0.85.3 (`Timelines/Factions/Zandalari/TrollStart.cs`): the Darkspear start in exile at Spitescale Cove (Great
  Hall, Gatherers, Vol'jin, the Cove's CP; the P9 start location moved: `terrain/layout_0853.py`). Sen'jin Village and
  the Echo Isles' buildings stay Neutral Passive and invulnerable (the towers shoot nobody); Zalazane's witch doctors
  and headhunters and the Echo Isles CP are hostile. "Free the Echo Isles" (the CP) gives the Darkspear Sen'jin and
  every building of the Isles (as Zandalari buildings), then Rokhan.
- [you] playtest: is Spitescale big enough for the first base (the Great Hall stands west of the CP), is the walk over
  the fords to the Echo Isles right, does the bot free the Isles in time?

### N78 -- Un'Goro: the closed crater and the eruption (BUILT 0.85.1, fixed 0.85.2, hurts from the start 0.85.3)
- Built: the crater's own wall (0.85.2: gaps filled with its own trees and rocks, the 0.85.1 rock rim removed), three
  passes with five rocks each, the eruption from the volcano doodad while closed, **turn 20** opening + hazard
  (`Terrain/UngoroCrater.cs`, `-testlayout ungoro`).
- 0.85.3 (maintainer): the boulders hurt from the beginning (120 each, every unit that is not magic immune, no
  structures) -- a natural defence both ways; the bot does NOT avoid it (decided). The crater's creeps are magic immune
  fire elementals (Ember / Fire / Magma Elemental, `content/fixes_0853.py`) the boulders spare.
- [you] playtest: the tree wall's look, the eruption's look (boulder size, how often), the damage (closed: ~2.7
  boulders a second spreading from the cone; open: one every 4 s anywhere), the new elementals' strength.
- [ai] open: a short stun with the hazard (needs a dummy stun ability -- new object data).

### N79 -- The Feralas highlands and the Veil of Uldum (veil BUILT 0.85.1, trigger 0.85.2)
- Built: the Veil of Uldum (`Terrain/UldumVeil.cs`, `BZv0`). 0.85.2: it fails when Ahn'Qiraj holds the Throne of the
  Four Winds AND the Vortex Pinnacle (titan constructs guard both: `Units/Uldum_TitanGuards.json`) or Ahn'Qiraj falls
  (`-testlayout veil` forces it). Uldum is reached only through the veil, Un'Goro's south pass and the aqir tunnel.
- Measured (walking over the pathing map, the seals as walls): Ahn'Qiraj's Temple -> Thousand Needles 19,456 and ->
  Thunder Bluff 26,112 -- UNCHANGED by the seals (that way runs north of Un'Goro); -> Tanaris 20,960 before, 26,976
  sealed, 22,368 open. Silithus -> Tanaris 9,056 before, 15,072 sealed. So the seals keep the Old Gods off Tanaris /
  the Horde's south, not off the Tauren.
- [you] the lever for the Tauren is still the north: the Feralas highlands / Spinebark - Thousand Needles passes
  (rocks, opened at a turn). Decide after a playtest of the seals.
- [you] the constructs' strength (a Siege Golem + three Arcane Golems per CP) -- enough to keep Ahn'Qiraj busy?

### N80 -- The Scarab Wall and the aqir tunnel
- [ai] an attackable wall (WL's Gates of Ahn'Qiraj units `h02S` / `h02T` / `h02U`) between Ahn'Qiraj's realm and
  Silithus: Ahn'Qiraj breaks it to get out north. The aqir tunnel (`Terrain/AqirTunnel.cs`) stays a shortcut; if it
  brings Ahn'Qiraj to the Tauren too early it closes or opens mid-game ([you] after a playtest).

### N81 -- The Nerubian Tunnels open early (north half DONE 0.85.2)
- Done 0.85.2: the seal sits behind the Ruins of Azj'Aqir (`Terrain/Seals.cs`, six rocks at y -26000): Ahn'Qiraj,
  Kith'ix's Delve, the Ruins and the Black Empire's way in meet from the start; the road to the Gilded Gate (and the
  Azjol-Nerub mouth) opens with "The Sundered Tunnels".
- [you] playtest: is the early Black Empire <-> Ahn'Qiraj road good for the Old Gods' team, does the Black Empire need
  the tunnels' CPs?

### N82 -- Area labels (BUILT 0.85.3)
- Built (`Terrain/AreaLabels.cs`): yellow text tags at the ways in to Nazjatar, Shadowforge City, the Deadmines,
  Timbermaw Hold, Deepholm (once its rift exists), Azjol-Nerub (both doors), the Nerubian Tunnels (Kith'ix's mouth, the
  seal before the Gilded Gate, the mouth into Azjol-Nerub), Ny'alotha's seal, Un'Goro, Uldum (the veil) and both ends
  of the aqir tunnel; inside each dungeon at its way out, named after where it leads ("Northrend", "Westfall" ...).
  "Name" + "(Closed)" while shut; the line goes when it opens. 22 tags of WC3's 100 per player.
- [you] playtest: size and height of the text, the spots (some are guessed from the gates' coordinates), seen through
  the fog / black mask -- keep or hide there?

### N84 -- The bots massing at Uldum (playtest 0.85.1)
- [you] saw big bot groups standing at the Uldum CP while the veil stood. Checked (0.85.2): the route graph has no edge
  from Uldum to Tanaris / Silithus / the Ruins / Un'Goro while the veil and Un'Goro's rocks stand (only the aqir
  tunnel's live portal edge), the veil's rock group counts its own type (`BZv0`), refreshed every 15 s. Not found yet.
  Suspects: Ahn'Qiraj's bot keeps a theatre group in the closed Uldum component (it reached it through the tunnel)
  and has nothing to do there; or a target behind the veil gets the plain-order fallback (`AiRouteChains.Chain`:
  no chain -> plain order) and the units stop at the nearest reachable spot.
- [you] next game: `-autodump` while they stand there (BOTS: who, state, target; ROUTES / theatres) and send the log.

### N85 -- Silithus closed to Spinebark Grove, a sealed pass into Un'Goro (discussed 0.85.3, not built)
- [you] screenshot (2026-12-16): close the open land between Silithus and Spinebark Grove (pink) with the hill /
  mountain of the Feralas highlands, longer; add a closed pass from Silithus west into Un'Goro (green) that opens with
  Un'Goro; Spinebark Grove becomes a smaller hub. Goal: the Old Gods walk longer to the Tauren (N79: Ahn'Qiraj ->
  Thousand Needles 19,456 / Thunder Bluff 26,112 run through that gap today).
- [ai] when built: one-shot `terrain/layout_08xx.py` with the crater's own wall assets (cliff + trees, rule 28), the
  new pass as a rock group opened by `UngoroCrater.Open`, re-measure the walks, regenerate routes / geography.

### N86 -- The maintainer's 0.85.4 playtest (2026-12-17): open points
- [ai] **The Nexus needs a CP** (maintainer).
- [ai] **The Throne of the Four Winds and the Vortex Pinnacle attackable from the beginning** (maintainer) -- today
  they are invulnerable until the Skywall fallback hands them over (SkywallFallback / UldumVeil).
- [you] decide **the Death Knights (Acherus / Ebon Blade) for the Scourge**: today a building's research list where
  the hero buttons can be spammed (the maintainer's screenshot: Koltira and others trainable over and over). Proposal:
  a quest reward with a much higher requirement; the Death Knights as demi-heroes -- their own unit objects, no
  levelling, limit 1 each.
- [you] decide **the Echo Isles as the trolls' quest reward** (orcs rush the hostile CP today; an ally's CP completes
  "Free the Echo Isles" but the trolls get nothing of the CP). Options: the CP uncapturable (invulnerable) until the
  quest, the objective "kill Zalazane" (a boss in the camp) instead of the CP, the CP handed to the trolls by the quest.
- [you] decide **the Zandalari and the orcs' CPs** (the trolls expand into Durotar's / the Barrens' CPs; the Tauren
  hold their ground): give the trolls their own expansion line (Echo Isles -> Tel'Abim -> Zandalar) and the bot a
  "don't take an ally's home CPs" rule, or leave it.
- [you] decide **Bilgewater's start** (Ratchet: the Druids beat Orgrimmar, the Old Gods take it; the early alliance
  swap does not save it). Options: start in Orgrimmar (the Horde's capital as a goblin trade city), on Kezan with the
  oil refinery there instead of Durotar, or Ratchet with a guaranteed ally swap.
- [ai] bot: **the ferry refuses an enemy pier** (12,273 refusals in 37 min) but the route planner keeps planning the
  ship -- the army waits at the shore. 0.85.5 only limited the Legion's Nordrassil goal (SatyrnaarEvent); the planner
  should drop a ship link whose pier is not friendly.
- [ai] bot: **Ironforge's start**: Menethil Harbour has no room for a Mustering Hall ("no open placement"); 0.85.5
  moved the three early quests forward (AiConfig). Better: a second build anchor (Wetlands / Dun Morogh) when the home
  pocket is full.
- [you] playtest: the early lag (the first 10 minutes). The dumps show it is not the bot's scheduler (its cost per
  minute is flat from 5 to 37 min) -- the map has 4,600 units then (1,300 creeps, 18 armies clearing camps, 3,000
  orders per minute) and 2,900 later. Check with -botbreak (every bot task paused) whether the first minutes still lag.

### N83 -- Layout leftovers
- [you] the minimap (`war3mapMap.blp`) still shows the old layout: open the map in the World Editor and save once (or
  [ai] find a BLP writer for its format).
- [ai] home dungeons last, only where an area needs CPs / creep XP (never passages).
- [ai] Azjol-Nerub wider and flatter (more room for Ahn'Qiraj) -- only if Ahn'Qiraj still lacks room after a playtest.
- [you] playtest the layout: Zin-Azshari and The Abyss (in the Maelstrom's ring) reachable by ship, the Eldarath and
  Echo Isles ferries, Nazjatar's gate at Zin-Azshari (Black Empire fallback), Quel'thalas' Rommath channel at
  Zin-Azshari, the Black Empire's Xal'atath at The Abyss, Zandalar's buildings / Zandalari start after the move, the
  troll recall to Atal'Dazar, Tel'Abim's three fords (Alcaz Isle, Kezan, Zandalar), the Echo Isles' fords, the aqir
  tunnel (both ways, bots too), Hive'Regal / Hive'Zora, Vault of Y'Shaarj, Twilight Base Camp, the Black Empire's way
  into the Nerubian Tunnels, Un'Goro's rim / passes / eruption, the Veil of Uldum (`docs/TESTING.md` "Layout test").
- [you] playtest 0.85.2: Un'Goro's tree wall, Zin-Azshari's round shallows and channel, Nazjatar's gate on the mosaic
  circle, Tel'Abim's yard and shallows, the Vault's way and tomb, the aqir tunnel in its archway / cave (both ways),
  the titan constructs and the veil failing when Ahn'Qiraj takes both CPs, the hero Ragnaros in the invasion, the
  tunnels' seal behind the Ruins of Azj'Aqir.
- [you] playtest 0.85.3: the trolls at Spitescale and "Free the Echo Isles" (Sen'jin and the Isles' buildings handed
  over, the towers peaceful before), the Kodo Caravan no longer touching P9 (the trolls deal damage and capture again),
  Grim Batol's Dragonspawn limit (6 / 10 with Grim Batol) and the four freed red dragons for Alexstrasza's liberator
  (once), "The Empire Reborn" needing the four troll cities at the same time and no start-up warning, the Sandfury's
  buildings for Zul'Farrak, one Zul / Rastakhan only, the Theramore Isle CP, Kil'jaeden by the Legion Stronghold and
  the three temptation buttons on the Legion's Hourglass (greyed until a target is weak), Varimathras only for the
  Forsaken, Mal'Ganis' Inferno at level 10, Magtheridon pinned to four pillars, Earth + Crystal Golems capped at 6,
  the Conjurers' two random spells, the area labels, Un'Goro's boulders hurting from the start.

### N61b -- Satyrs: corrupted trees stay green (needs a look, [you])
- Most trees are doodads; "Corrupt the Forest" only paints the ground under them (`docs/DESIGN.md`, P19). [you] look at
  it in game: acceptable, or [ai] try `SetDoodadAnimationRect` with an animation of the tree model (no new assets).

### N75 -- Concept gaps (needs more thought, [you])
- `docs/DESIGN.md`, "Timelines" 18: what the Legion pays per offer; bots for every new mechanic; one seat list; an
  alignment flag per faction; which fallbacks need a hook before the fall; exile details; one turn timeline of all
  events (the invasion turn 8 - 15, temptations, Zandalar, the troll cities, Dimensius); the cosmic powers that barely
  appear (Light, Order, Death -- DEFERRED).

## Bugs, to investigate

### I4 -- Recruit economy and free tech
- 0.81.4: superseded by the difficulty rework (built in 0.82.0) -- measure again with T2 (`game_stats.py` / `measurements.csv`).
- [ai] Measure gross income, actual deductions, food used/cap and free tech at 5, 10 and 15 minutes on Recruit and
  Warlord with the same faction and bot count. Compare a small and a full lobby.

### I5 -- Deepholm channel button
- [you] Identify the selected unit, ability tooltip and intended command-card slot (a screenshot is enough).
  The Deathwing sacrifice consumes troops in the circle automatically. The four decorative smiths have no ritual
  command. Placement and animation checks for this build are in `docs/TESTING.md`.

## Concepts, mostly complete

### C5 -- Book of Medivh: new spells for every faction
- Status (maintainer, 0.81.4): the book has **two spells** now -- a pseudo "Voodoo" and the portal (B4, 0.80.4: in its
  spell book `A0BT`). [you] Check whether the Voodoo spell works (one cast, a screenshot of the effect). The old idea
  list (Guardian's Banishment, Scrying of Karazhan, Path of the Magus, Echo of the Last Guardian) stays a pool *if* a
  third spell is wanted -- *open*.

### C6 -- Flying units (BUILT 0.83.2 - 0.84.0)
- *Decided* (maintainer): flyers follow the ground's paths (`unflyable.py` in 0.83.2) while combat stays air; airships
  fly `SkyLanes`; combat flyers including Deathwing (`UZwx`) and Kalecgos Dragon Form (`EZn1`) cross water via transport
  for both bots (`AiFerries`) and humans (`flyer_transport.py` + `Terrain/AirTransport.cs` + `AZa4` Unload Flyers).
- 0.84.0: built bot recall cliff-check (`AiRecall`), ferry `LandBatch` ring check (`AiFerries`), `SkyLanes` airships +
  same-landmass raycast, `flyer_transport.py` (`ucar` on all combat flyers + `UZwx`/`EZn1`, `EZn1` `utar=air`, `Slo3`/
  `S000` range `225`), `Terrain/AirTransport.cs` fallback (handles unflyable coastlines and Spell-Immune Deathwing), and
  extended `-testkit flyers` (`hgry`, `n065`, `EZn1`, `UZwx`, `hbot`). Check in game with `-testkit flyers`.

### C9 -- Twilight's Hammer starts in Deepholm (open: Ny'alotha passage event & hills' bosses)
- Built through 0.83.0: Deepholm snake start, ritual circle (no heroes), Turn 45 Deathwing (drains -10 HP/s, 15%
  lifesteal, permanent death), `QuestRitualOfTheRift`, `QuestReturnToHighlands`, `HourOfMadness` (N10 + 3 Whispering
  Obelisks), Twilight altar hero registration.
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
  visible for everyone since 0.81.4). *Default*: what bots can use, players get too, or it goes.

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

### N11 -- The Tomb islands: a ferry for bots from the eastern continent
- Probably only with requirements. Open: which (the Eye of Sargeras taken? a quest?).

### N16 -- Garithos' path: Arthas as a storyteller, a reward and a new hero
- Arthas on Garithos' path is not playable: a unit that cannot move, playing a fight animation against Murdock (name
  to confirm) without doing damage -- like Rexxar's start fighting the ogres.
- When something big happens to Lordaeron, Arthas moves to another spot and tells his part of the story.
- Arthas gives Garithos a quest reward: an item that summons two murlocs.
- Garithos' path gets a new hero from a quest in Northrend. Open: which hero, which quest.

### N19 -- Illidan's cage: Maiev or Malfurion (chained Illidan BUILT 0.85.5, the race postponed)
- 0.85.5 (maintainer: "I can't find chained Illidan when the Black Temple falls -- there is room south of the CP"):
  Events/ChainedIllidanEvent.cs -- when the Black Temple falls, Illidan appears (nZh4, invulnerable) pinned between
  four pillars by shackle lightning in the room south of the Black Temple's CP (7116, -30624). Still open: the race
  below (who frees him and how).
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
- **0.84.0 (maintainer)**: Illidan is chained at the **Black Citadel** (not in a cage by the Black Temple), next to the
  chained **Magtheridon** (N70) -- both prisoners side by side, both can be freed again. The race stays: the Druids
  free him (he joins their roster), the Sentinels / Maiev extract his powers (Maiev becomes a demon). [you] confirm the
  trigger stays "the Black Temple destroyed" now that the cage moves.

### Faction interactions (0.81.4+)
Goal (maintainer): every start faction has a quest / objective / event with every other start faction -- directly or
in its region; allies count as interacting. Built in 0.83.0: N21, N22, N23, N24, N25, N26, N27, N29, N33. Still open
below: N20, N28, N30, N32, N34, N35. Rule (maintainer): **no new portals**.

### N20 -- The Scourge Invasion: flying citadels (READY, postponed)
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

### N28 -- Ner'zhul's Legacy (no concept yet)
- A "what if" between the Scourge and the Fel Horde: the Lich King was once Ner'zhul, chieftain of the Shadowmoon.
  Seeds only: the Lich King pulls Shadowmoon orcs away from the Fel Horde, or the Fel Horde claims Ner'zhul's power.
- Would close: the Scourge with the Fel Horde.

### N30 -- The Avatar of Sargeras: the Legion against the Old Gods (READY, not coded in 0.83.0 -- awaiting 3rd ultimate choice)
- *Decided* (maintainer, 0.81.4): the Legion can **create the Avatar of Sargeras** once **Deathwing, C'Thun, N'Zoth
  and Yogg-Saron** (the boss in Northrend) are **destroyed** -- by anyone. Lore: Sargeras' crusade exists to stop the
  void's corruption of the world-soul.
- *Decided* (maintainer, 2026-12-12):
  - The Deathwing kill requirement **stays**. **NEW**: if Twilight's Hammer is not played or used its fallback before
    waking him, **Deathwing appears after 50 minutes as a Neutral Hostile unit** (default spot: Grim Batol / Twilight
    Highlands, `17344, -3456`) so he can still be killed.
  - *Default*: the Neutral Hostile Deathwing does **NOT** lose life by himself (`I25` drain applies only to player-owned
    Deathwing, already guarded in `DeathwingHealth.Watch`), otherwise he would die alone.
- *Decided* (maintainer, 0.82.1):
  - **Model**: Kazzak's demon model (`units\demon\DoomGuard\DoomGuard`) at **5x** size (`usca = 6.0`, `ucol = 32` to
    clear the Tomb's exit corridor), with the Ethereals' cosmetic look (`SetUnitVertexColor`) tinted darker, almost black.
  - **Also needs the Eye of Sargeras** (`I003`), and a **ritual**: created at the **Tomb of Sargeras** (`-64, 10560`).
  - **Walks over water**: note that WC3 `umvt = "hover"` only crosses *shallow* water and stops at deep ocean (so the
    Avatar would be stranded on the Broken Isles); use **`umvt = "amph"`** (amphibious) to walk over both land and deep
    ocean!
  - **Three ultimates, no other abilities**, all with a big radius, each **3 levels** (`arlv = 1, alsk = 2`):
    1. **Starfall** with meteors as the particles, **no channel** (instant `ANcl` starting a 30 s `AiApi.Every` storm
       following the Avatar);
    2. **Volcanic eruption** -- four volcanoes around him (north, south, west, east, 500 away); he channels, no target
       (4 `u00X` dummies casting `ANvc`, cleaned up on `SPELL_ENDCAST`);
    3. **another existing ultimate, "on crack"** -- [you] pick one of 3 options:
       - **Option A — Super Rain of Chaos** (huge-area meteor barrage spawning 3 / 4 / 5 Fel Infernals);
       - **Option B — Apocalypse / Mass Doom** (casts Doom on up to 3 / 5 / 7 enemy heroes or strong units within 1100);
       - **Option C — World-Breaker Earthquake / Cataclysm** (massive 1400-radius ground/building shatter + heavy slow).
- *Default*: the ritual = the Legion's hero holding the Eye of Sargeras channels 3 minutes at the Tomb
  (`ObjectiveChannelAt`, as N21); one Avatar, a hero that does not revive (`EVENT_UNIT_HERO_REVIVABLE`); deaths of the
  four before the summon count too.
- Pairs closed: the Legion with Ahn'Qiraj and Twilight's Hammer (the Black Empire already via N27).

### N32 -- The Well of Eternity: more claimants (*open*)
- Today a reward only for the blood elves (Sunfury, `QuestWellOfEternity`). Lore claimants: the **Legion** (the
  original gate for Sargeras), the **Illidari** (Illidan made the second well from its vials), the **Druids** (they
  destroyed it and planted Nordrassil on the second -- they would seal it), the **Black Empire** / Nazjatar (Azshara,
  N'Zoth's servant), **Dalaran** (arcane -- weaker in the lore). *Proposal*: a different reward per claimant, the
  first claim locks the others.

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

### N42 -- Remove quest fail deadlines (`ObjectiveExpire`) (2026-12-12, awaiting report approval)
- *Decided* (maintainer, 2026-12-12): players must be able to complete quests slowly without fail-turn time pressure.
  Minimum times (`ObjectiveTurn`: "at least turn N", 23 uses) stay; fail deadlines (`ObjectiveExpire`: "fails when turn
  N starts", 58 uses) should be removed or replaced by real requirements where the deadline was the only requirement.
- Full 58-quest analysis report delivered (`objective_expire_report.md`, grouped into: **(a)** 29 quests where the
  deadline can just go, **(b)** 23 quests needing a replacement requirement / pacing adjustment, **(c)** 6 quests where
  the deadline is part of the design, plus `AiQuestAutoComplete` / `ExpirationTurn` bot-timing impact).
- [you] Review and approve the report before any code changes are made to quests.

## Decisions recorded on 2026-12-12 (implemented in 0.83.0, kept for reference)
- N29 Grim Batol: capturable by others only after Twilight's Hammer has held it at least once.
- N23 Blackrock Encampment: capturable only once the Legion has had it (keep `QuestCunningPlan` hiding as is); Orgrim Doomhammer uses stock mountless Thrall (`Oths`).
- N18 / N27 Satyrnaar: Black Empire can claim it only after the Legion used its fallback. (0.84.0: changes with N61 --
  Satyrnaar is held through the CP in front of it and becomes the satyrs' seat.)
- N13 Ethereals: built as planned, gold rewards included.
- N22 Accords: blood elves = Sunfury ONLY (not Quel'thalas); bots ALWAYS vote for the accords.
- N21 Blood of Mannoroth: `+4` damage as a research (`ratx`), `4000` aura radius, Mannoroth revivable at the Fel Horde altar.
- I8 Brutus: scales up to level 20 with respawns.
- T2 Measurements: `tools/shattered-legacies/ai/measurements.csv` with accepted summary columns.
