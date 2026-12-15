# TODO

Open work and checks only. `[you]` = needs a decision or in-game data from the maintainer, `[ai]` = implementation
work. A finished item is deleted here and recorded in `CHANGELOG.md`; designs and ideas go to `docs/DESIGN.md`; how to
test: `docs/TESTING.md`. The older lists (playtest lists 0.46 - 0.72, phase plans, old bug lists) are in
`docs/history/TODO-archive.md` -- partly reviewed in 0.80.3, see "Next round". Current version: 0.84.0.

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

### N44 -- Ethereals: gold, the idle worker, Dimensius
- The fallback has far too much gold -- the crystal traders need a nerf (measure with T2 first: income per minute).
- Their worker does nothing and cannot be destroyed -- give it a use (build the Nexus' add-ons) or remove it.
- Dimensius is too weak and needs abilities (a kit of 4 like the other demi-heroes). 0.84.0: Dimensius becomes a
  stronger neutral boss spawn with a level 12 requirement -- part of N65 (the caravan nerf too: the same caravans run
  for the contract holder before the fall).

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

### I30 -- Whispers of Xavius: the F9 (quest log) text is badly formatted
- [ai] rewrite the quest's description and objectives in short lines (see N51).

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

### N53 -- Temptation: Kil'jaeden, the Legion's immovable hero
- The Legion holds Kil'jaeden from the start as an immovable, indestructible hero ("soft control"); Kil'jaeden himself
  is the Sunstriders' (Sunfury's) reward. 0.84.0: designed in `docs/DESIGN.md`, "Timelines" 17 -- the Legion may tempt
  only while it controls him; the work is N67. His corruption spells beyond the temptations: *open* (later).

### N54 -- Forsaken: liberation from the Scourge (part of N69 since 0.84.0)
- While not free, the Forsaken stay with the Scourge. Two ways out: (1) someone conquers Howling Fjord -> the
  Forsaken are liberated, with a lore announcement; (2) they free themselves when the Scourge is weak (too few CPs).
  [ai] the announcement text for (1); (2) exists, check it is only used for the weak-Scourge case. 0.84.0: Howling Fjord
  becomes their seat while they do not hold the Undercity -- N69.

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

## Timeline direction 0.84.0 (2026-12-15)

Decided in the maintainer's roster discussion of 2026-12-15. The design (WHAT and WHY) is in `docs/DESIGN.md`,
"Timelines" 2, 3, 4 (D18 - D24), 8 and 15 - 18; `docs/FEATURES.md`, "Timelines" 0 lists the built rows that change.
Every item below says what EXISTING code, data and docs must change -- nothing of it is built. Each item ends with a
"Bot" line (what the bot must do) and its checks; when an item is built, its rows in `docs/FEATURES.md`, "Timelines" 0
and `docs/WARCRAFT_LEGACIES_UPSTREAM.md` are updated in the same drop.

**Suggested order** (each step leaves a playable map): N66 (alignment helper; the swaps need it) -> N57, N62 (Gilneas
moves, the Crusade guaranteed: the same files) -> N60 (Naga to the Black Empire, Harpies out) -> N58 (Bilgewater) ->
N59 (trolls, needs the map slot first) -> N61 (satyrs) -> N63, N64 (Skywall, the invasion) -> N65 (Ethereals) -> N70,
N71, N72 -> N67, N68, N69 (temptations; they need N58, N59, N62, N69's hero) -> N73, N74. N75 is thinking, not building.

### N57 -- Kul Tiras -> Gilneas; Lordaeron / Scarlet -> Gilneas removed
- *Decided*: Gilneas becomes Kul Tiras' fallback (South Alliance); Lordaeron and the Scarlet Crusade lose it.
- Existing things that change:
  - `Timelines/TimelineCatalog.cs`: delete the definitions `("Lordaeron", "Gilneas")` (around line 58) and
    `("Scarlet Crusade", "Gilneas")` (around line 81); replace `("Kul'tiras", "Kezan Enterprise")` (around line 167) by
    `("Kul'tiras", "Gilneas")` -- trigger "Boralus Keep is lost" (`h046`), `Prepare` / `Run` from `GilneasFallback`.
  - `Timelines/Factions/Gilneas/GilneasFallback.cs`: the team (`ChangeTeam.JoinOrAlone(..., NorthAlliance)` ->
    Kul Tiras' team at the moment of the fall: South, or the Great Alliance / the alliance of desperation if it still
    stands); the arrival text and mercy text (Kul Tiras' survivors, not Lordaeron's); what is left behind of Kul Tiras
    (`LeaveBehind`, today Kezan's `KultirasFallback` decides it).
  - `tools/shattered-legacies/timelines/gen_hourglass.py`: rows `LordaeronGilneas` (`RZdJ` / `RZcJ`) and
    `ScarletGilneas` (`RZdL` / `RZcL`) go, the row `Kultiras` (`RZd5` / `RZc5`) becomes "Fallback: Gilneas" with a new
    text; `BUTTONS` loses `LordaeronGilneas`; re-run; delete the stale generated files by hand (the generator does not).
  - `Timelines/Factions/Kultiras/KultirasFallback.cs`: no longer the Kezan start (that moves to N58).
  - Roster swap (N66): Genn Greymane / Lord Godfrey -- name only (`Hhkl` "King of Gilneas").
- Docs: `docs/FEATURES.md` "Timelines" 0 (three rows), `docs/DESIGN.md` "Timelines" 8 P10 / P23 (mark built), this
  file's "Check now" (the 0.80.5 check "Scarlet Crusade ... Fallback: Gilneas" goes).
- Bot: none new (the bot takes the Hourglass decision as for every fallback). Check: Kul Tiras bot loses Boralus Keep ->
  Gilneas, team South, Greymane's Gate works for it (I29).

### N58 -- Orcish Horde -> Bilgewater Cartel (Kezan); Ratchet; the Kezan trade; goblins for trolls
- *Decided*: Kezan Enterprise is renamed **Bilgewater Cartel** and becomes the orcs' fallback; Kezan itself is won
  through a quest; the 20,000-gold goal stays; special abilities later. Before the fall: Ratchet (Gazlowe + a small
  outpost), then "Trade with Kezan" (a zeppelin trader Ratchet <-> Kezan, gold per finished run while the orcs hold
  Kezan). The orcs' troll units are replaced function for function by goblins; no healer replacement for now.
- Existing things that change:
  - `TimelineCatalog.cs`: the orcs' fallback becomes the Bilgewater Cartel (trigger Orgrimmar `o01B`, as today);
    `TwilightHammer/TwilightHammerFallback.HordeRoute` and `Zandalari/ZandalariFallback.FromHorde` go (the Zandalari
    become the trolls', N59); the Hourglass row `OrcishHorde` (`RZd9` / `RZc9`) gets the new text.
  - `KezanEnterprise/KezanEnterpriseConfig.Name` (the faction name), `KezanEnterpriseFaction` (colour: today
    `playercolor.Peanut` -- a successor keeps its player's colour, so Red; leader: Katherine Proudmoore goes,
    Gazlowe / Gallywix lead -- `NZk3` / `OZki` exist), the intro text; `KezanEnterpriseSlaveCamps.g.cs` lists factions
    by name (`Kul'tiras`, `Frostwolf|Warsong` ...) -- check its generator.
  - Kezan's team: today **own team until Kezan is taken** (`keepTeam`). New: a conquered vassal; its seat Kezan; if the
    orcs still hold Kezan when they fall, Kezan passes to Orgrimmar's conqueror (*default*, no accidental liberation).
  - Where the Cartel starts now: not on Kezan (it is won by quest). *Default*: at the Ratchet outpost; [you] confirm.
  - **The bot's data is keyed by faction name** (`docs/FEATURES.md`, "Timelines" 5): `AiApi.RegisterHeroes`,
    `Bot/SlBotSetup.cs`, `SlAiData.g.cs` -- re-register under the new name.
  - **Orcs (WL files, `[SL]` markers + rows in `docs/WARCRAFT_LEGACIES_UPSTREAM.md`)**: `Factions/OrcishHorde/
    OrcishHordeFaction.cs` (`QuestSenjinIsles` "The Darkspear Trolls" -> a Ratchet event at `Regions.Ratchet_Unlock_1`,
    then the Kezan trade quest; Vol'jin no longer the orcs'); `WarcraftLegacies.Shared/FactionObjectLimits/
    OrcishHordeObjectInfo.cs`: remove Headhunter `ohun`, Witch Doctor `odoc`, Batrider `otbr`, Vol'jin `Orkn`, Voodoo
    Lounge `ovln`, Envenomed Spears `Rovs`, Witch Doctor Adept Training `Rowd`, Airborne Toxins `RZ05` (check it is the
    Batrider's); add Gunner `hZk2`, Alchemist `oZkg`, a War Zeppelin copy without "Oil Consumer" (`A0MN`, new `?Za?`
    id), Gazlowe `NZk3`, Alchemist Training `RZk1`, a shop (`oZkb` or `oZkj`). Which building trains the goblins
    (War Camp / Beastiary / a goblin building at the outpost) -- [ai] decide with the train lists.
  - The Kezan trade: reuse `KezanEnterpriseTrade` and the Trading Zeppelin (`nZk5`; it already flies sky lanes,
    `Terrain/SkyLanes.cs`); a zeppelin can be shot down.
  - `Ai/AiConfig.cs` `EarlyQuest("The Darkspear Trolls", 15)` -- a bot file: replace by the Ratchet event's name (a Bot
    line in the changelog).
- Docs: FEATURES "Timelines" 0 (Kul Tiras / Orcs rows), DESIGN "Timelines" 8 P1 (built), the Hourglass row text.
- Bot: the orc bot takes Ratchet and the Kezan trade early (an early quest), keeps the zeppelin's route; the Cartel bot
  works for the quest on Kezan. Checks: an orc bot game -- Gazlowe at the outpost, zeppelin gold in the dump; orcs fall
  -> Cartel serves Orgrimmar's conqueror.

### N59 -- The trolls: a new start faction (P9)
- *Decided*: a third Horde start. Start beside the Echo Isles (candidate Sen'jin Village, *open*); start quest: retake
  the Echo Isles from Zalazane; "The Zandalari Envoy" (text only) -> reach Zandalar -> Rastakhan, dinosaurs, golden
  buildings; the existing troll-city quests -> "The Empire Reborn". The Zandalari tree; the Echo Isles' buildings are
  replaced by Zandalari ones. Soft fallback to itself (Zandalar). Rokhan joins them. Hakkar on Zul's path (N68).
- **First, the map slot** (`docs/DESIGN.md`, "Timelines" 3): P9 is not a player slot of the main map. [ai] add it in
  `mapdata/WarcraftLegacies/Info.json` (player, Horde force -- today players 0 and 5 --, colour, start location; the
  lobby names there are stale anyway, DESIGN 13); check `GameModes/GreatWar.cs` (puts P9 on the Legion team) is not
  offered or is updated. [you] test the lobby with the slot before any faction code.
- Existing things that change:
  - `Setup/PlayerSetup.cs` (WL file, `[SL]`): `SetupPlayer(player.Create(8), new <Troll faction>())`.
  - `Timelines/Factions/Zandalari/`: `ZandalariFaction` becomes the trolls' start faction (name before / after
    Zandalar *open*: proposal "Darkspear Tribe" -> "Zandalari Empire" -> "Troll Empire"); its quests stay
    (`QuestTrollCity` x4, `QuestEmpireReborn`) plus the start quest and the envoy quest; `ZandalariFallback` becomes the
    soft fallback (lose the mainland -> Zandalar); Atal'Dazar (`oZs1`, today a recall world seat in
    `Events/RecallCapitalsEvent.cs`) becomes their last seat -- conquerable, so N68's "Hakkar lost" can happen.
  - The Echo Isles today are the orcs' rescue region (`Regions.EchoUnlock`, `QuestSenjinIsles`); they become hostile
    (Zalazane's camp) at the start; their preplaced buildings get Zandalari counterparts (id pairs like
    `KezanEnterpriseObjects`' "main-map id -> faction copy").
  - Object limits: a new `...ObjectInfo` for the trolls (Vol'jin `Orkn`, Headhunter `ohun`, Witch Doctor `odoc`,
    Batrider `otbr`, Voodoo Lounge `ovln` and their upgrades + `ZandalariObjects`); dinosaurs behind the Zandalar quest.
  - Tauren: `QuestDarkspearChampion` (Rokhan) leaves the Tauren (N72); Rokhan's quest moves to the trolls.
  - Hakkar: copy the 24p hero "The Soulflayer" (`U023`; its model `war3mapImported\Hero_Executus.mdl` is already
    imported) with a new `?Za?` id, scale up; [you] look at the model first.
- Docs: DESIGN 3 (P9 colour), FEATURES "Timelines" 0 (a row for the trolls), `docs/TESTING.md` (a troll check).
- Bot: a full new start bot -- builder data (`gen_ai_data.py` `SL_BUILDINGS` for the Zandalari buildings), routes from
  Sen'jin (`gen_routes.py`), missions to the troll cities, the start quest as an early quest. Checks: a bot-only game
  with the trolls to minute 30 (builds, quests, joins Horde fights).

### N60 -- Black Empire -> Naga; the Harpies removed; the Broodmother as a quest reward
- *Decided*: the naga of Azshara become the Black Empire's fallback (Azshara is N'Zoth's queen); the Harpy faction goes;
  the Broodmother stays as a quest reward.
- Existing things that change:
  - `TimelineCatalog.cs`: `("Sentinels", NazjatarFallback.Path)` (around line 199) moves to the Black Empire (trigger:
    N'Zoth `U01Z`, as the Harpies' today); `("Black Empire", HarpyFallback.Path)` (around line 334) goes.
  - `Timelines/Factions/Nazjatar/NazjatarFallback.cs`: the trigger and the arrival / conquest texts (N'Zoth's queen,
    not the Sentinels' foe); the seat (the Eternal Palace) stays.
  - `Timelines/Factions/Harpy/`: the faction, fallback and objects go; `HarpyBroodmother.cs` stays and gets a new owner
    rule (whoever completes the quest; "Production pauses at 60 food" -> the holder's food rules).
  - `Rules/FoodCap.cs` (60 for the Harpies) and every other Harpy reference (`grep -rn Harpy src tools`); the
    generator that writes the Harpy objects (`minor_factions.py` or the 24p import) -- [ai] check before deleting.
  - `gen_hourglass.py`: rows `BlackEmpire` ("Fallback: Harpies" -> "Fallback: Naga of Azshara") and `Sentinels`
    (N61).
  - The Broodmother quest: *open* where -- proposal: a neutral quest in Stonetalon ("The Brood of Stonetalon": kill
    the harpy matriarchs -> the wagon), the Tauren closest.
- Bot: the Naga bot as today; the Broodmother quest as a neutral bot quest (`AiApi`). Check: N'Zoth dies -> the naga
  serve his slayer.

### N61 -- Sentinels -> the Satyrs of Satyrnaar (a new small faction)
- *Decided*: see `docs/DESIGN.md`, "Timelines" 8 P19. Seat: Satyrnaar, held through the CP in front of it; buildings
  stock (corrupted night elf buildings); Xavius the one corruption carrier; 100 corrupted trees = 10 lumber; quest
  "reach Shaladrassil"; Teldrassil as a channel; bound / unleashed.
- Existing things that change:
  - `Events/SatyrnaarEvent.cs`: today Neutral Passive and invulnerable until the Legion (`QuestWhispersOfXavius`) or --
    after the Legion's fallback -- the Black Empire (`QuestXaviusNewMaster`) claims it, then destructible. New: owned by
    whoever holds the CP in front of it (the nearest CP is Felwood `n07C` at -14080 / 8448, about 1,400 north of the
    building -- [you] confirm which CP is meant), **never destructible**; the Legion's / Black Empire's satyr limits
    stay a benefit of holding it; the two quests' texts and conditions change (I30 rewrites one of them anyway).
  - `TimelineCatalog.cs`: the Sentinels' definition gets the satyrs (trigger: Auberdine `e00J` + Feathermoon `e00M`, as
    today); `gen_hourglass.py` row `Sentinels` (`RZd7` / `RZc7`).
  - New faction: `Timelines/Factions/Satyrs/` (Faction class, fallback, quests, the corruption mechanic),
    `WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/SatyrObjectInfo.cs` + one `[SL]` line in
    `ObjectInfoRepository.cs`. Buildings: copies of `nctl` / `ncta` / `ncte` / `ncmw` / `ncaw` / `ncap` / `nenc` with
    `?Za?` ids (`ncap` / `ncaw` are already preplaced as creeps -- the satyr camp next to Satyrnaar), no lumber cost
    (`AiBuilder` checks lumber), Satyrnaar trains the heroes.
  - "Corrupting Presence" on Xavius (`HZn0`): a code-driven toggle (WC3 cannot autocast on trees): catch the on / off
    orders, every N seconds swap living normal trees around him for corrupted ones in small batches (type check with
    `GetDestructableTypeId` like `Terrain/ForestLine.cs`; skip the Forest Line's invulnerable trees, Barrens / dead
    trees, doodad trees), change the ground tile (`SetTerrainType`, Outland Dirt `Odrt` / Outland stones `Olgb` -- both
    in `Environment.json`), count the trees, +10 lumber per 100; show the cooldown (`BlzStartUnitAbilityCooldown`).
    Not WC3 blight (`Factions/Scourge/Mechanics/Blight/BlightSystem.cs` is only the template for the placement logic).
  - Quests: "reach Shaladrassil" (Broken Isles, `Regions.BrokenIslesA/B`) -> Corrupted Ents; the Teldrassil channel
    (`Regions.TeldrassilUnlock` / `TeldrassilAmbient` exist).
  - Roster swap (N66): bound / unleashed (name + tint).
  - Two more heroes: *open* ([you] confirm the Dire Maul satyr lords or other candidates).
- Bot: builder data (`gen_ai_data.py`), the toggle always on, the Shaladrassil quest as a mission (a ferry to the
  Broken Isles?). Checks: Sentinels fall -> satyrs at Satyrnaar serving the CP holder; trees turn, lumber counts.

### N62 -- The Scarlet Crusade: guaranteed, a conquered vassal, Balnazzar
- *Decided*: Lordaeron keeps only the Crusade; if Tyr's Hand is lost before WL's research, the Crusade rises at
  Scarlet Harbour (the Crimson Cathedral, N7). It becomes a conquered vassal. Evil master: Balnazzar (real hero change).
  Temptation while free: D22 (N67).
- Existing things that change:
  - A new turning point in `TimelineCatalog.cs` for Lordaeron: trigger proposal -- the old `ScarletGilneas` trigger
    (Tyr's Hand, Capital Palace, Stratholme Castle lost) while WL's `R0XZ` is not researched; `Run` creates WL's
    `ScarletCrusadeFaction` at the Crimson Cathedral (the WL quest `QuestScarletCrusade` does the swap at Tyr's Hand
    today -- reuse its effect list).
  - The conquest registration for WL's Crusade (through `FactionManager.FactionRegistered`, no WL edit): seat Tyr's Hand
    or the Crimson Cathedral (*open*).
  - Balnazzar: a new hero type (a dreadlord copy) for Saidan Dathrohan's unmasking (the `TheramoreJaina.SyncLegend`
    pattern, N66).
  - `docs/FEATURES.md` "Timelines" 0: the row says the Crusade starts on its "own" team; WL's quest keeps Lordaeron's
    team -- [ai] check in code and correct the row.
- Bot: Lordaeron bot takes the Scarlet Harbour path when the trigger holds. Check: lose Tyr's Hand early, then the
  palace -> Crusade at the Cathedral.

### N63 -- Skywall: Firelands content out, a new emissary, the southern bases as levy seats
- *Decided*: Ragnaros, the Core Hound, the Fire Wyrm and their techs leave Skywall; the Efreet stays; "Emissary of the
  Firelands" becomes the emissary of something else; the Vortex Pinnacle and the Lost City can be conquered before the
  fall and pay free units; the hook "the master's bond passes on".
- Existing things that change (WL files, `[SL]` markers):
  - `WarcraftLegacies.Shared/FactionObjectLimits/SkywallObjectInfo.cs`: remove `U02K` (Lord of the Firelands), `n0CG`
    (Core Hound), `n0CF` (Fire Wyrm), `RELD` (Magma Fire Elemental) and `RELS` (Magma Heart) -- [ai] check what the two
    upgrades affect first; keep `ls06` (Efreet).
  - `Factions/Skywall/SkywallLegends.cs`: the `Ragnaros` legend goes (the neutral one stays, N64);
    `Factions/Skywall/SkywallFaction.cs`: `QuestEmissary` (line 64) is replaced, `QuestFirelandInvasion` (line 95)
    moves (N64); the invasion's army list there uses Core Hounds.
  - `Factions/Skywall/Quests/QuestEmissary.cs`: "Take control of Un'Goro Crater ... Ragnaros ... Magma Complex" -> the
    emissary of something else -- [you] decide (proposals: the Stonemother (Therazane, earth), or Uldum's tol'vir).
  - `Timelines/Factions/Skywall/SkywallFallback.cs`: the pre-fall seats -- the Vortex Pinnacle (seat `nVXP`) and the
    Lost City conquerable before Ahn'qiraj falls, a `TurnLevy` per base every 3 minutes (Vortex: Whipping Wind `n08Z`,
    Air Revenant `sfh5`, Lurking Tempest `o05E` -- 2 units; Lost City: proposal Djinn `u02P`, Animated Armor `o01I`);
    when Ahn'qiraj falls Skywall serves the Pinnacle's holder (today: C'Thun's slayer first).
  - The hook text (arrival / conquest): "the elemental lords were the Old Gods' lieutenants; the bond passes to whoever
    broke the master".
- Bot: the levy bases as capture targets (`AiApi`). Check: Skywall's roster has no fire units but the Efreet.

### N64 -- The Fireland Invasion (Old Gods) and Ragnaros
- *Decided*: the invasion always comes -- from turn 8 if researched, at turn 15 at the latest; Ragnaros comes with it
  as an uncontrollable hero walking from the Sulfuron Spire to the World Tree; permanent death for his controller (text:
  he is driven back into the Firelands); the Sulfuron Spire trains Core Hounds and Fire Wyrms for the invader; slaying
  him drops Sulfuras (everyone's reward); the Dark Iron also get Core Hounds and Fire Wyrms.
- Existing things that change:
  - `Factions/Skywall/Quests/QuestFirelandInvasion.cs` (WL; objectives today: research `RSW5` at the Vortex Pinnacle
    OR turn 10, AND turn 8; victim the Druids, secondary faction Ahn'qiraj): a fork copy for the Old Gods' owner --
    *open*: Ahn'qiraj (already the secondary faction) or Twilight's Hammer; objectives "turn 8 + research" OR "turn
    15"; the army list without Skywall's worker.
  - Ragnaros: the neutral legend `AllLegends.Neutral.Ragnaros` (`N00D`, carries Sulfuras `I00H`) spawned for the
    invader at the Sulfuron Spire; "not controllable" = the code re-issues attack-move along
    `InvasionParameters.AttackTargets` every 1-2 s (`AiApi.Every`); NOT Locust (he must stay attackable); no revive.
  - The Sulfuron Spire's train list (map data): Core Hound `n0CG`, Fire Wyrm `n0CF` (they leave Skywall, N63).
  - The Dark Iron reward: on Ragnaros' death by a Dark Iron unit, Core Hounds and Fire Wyrms become trainable for them
    (limits).
  - WL's neutral "Lord of the Firelands" (`Shared/Quests/QuestRagnaros.cs`, created in `Setup/SharedQuestSetup.cs`,
    the pedestal `n02B` at Blackrock Depths): *open* -- remove it (*default*: the invasion always brings Ragnaros). The
    **bot** uses it: `Ai/AiMissions.cs` (`RagSummonX`) and `Ai/AiConfig.cs` (`RagnarosPedestalId`,
    `RagnarosTriggerCps`) -- a bot change (Bot line in the changelog).
- Bot: the owner bot researches at turn 8; nobody orders Ragnaros. Check: Ragnaros walks to Nordrassil; kill him ->
  Sulfuras drops, the text shows, he does not revive.

### N65 -- Ethereals: the Consortium's Contract (neutral) and Dimensius as a boss
- *Decided*: Fel Horde -> Ethereals stays. Before the fall, any faction can complete "The Consortium's Contract":
  slay Dimensius, hold Halaa, bring a hero to Aeris Landing -> the crystal caravans run for the holder; raidable;
  losing Halaa suspends it; it ends when the Fel Horde falls. Dimensius: a stronger boss spawn like Yogg-Saron
  (`Factions/Ahnqiraj/Quests/QuestFiendThousandFaces.cs`), a level 12 hero required.
- Existing things that change: `Timelines/Factions/Ethereals/Quests/QuestDimensius.cs` (an Ethereal quest today) ->
  the neutral boss; `EtherealFallback.cs` / the caravan code (routes to Halaa and Shattrath) run before the fall for
  the contract holder; the caravan gold nerf of N44; Aeris Landing must exist before the fall -- today the Aeris
  Nexus (`oZc0`) is created by code at the fallback (`EtherealFallback`, `CreateUnit`), so a neutral trading post (the
  caravans' start) is needed from the map start.
- Bot: the contract as a neutral quest (level-12 hero to Dimensius). Check: income per minute with T2 before / after.

### N66 -- Conquest framing: the alignment rule, roster swaps, exile, announcements
- *Decided*: `docs/DESIGN.md`, "Timelines" 16 (two alignments by team; name-only / name + model / real swaps; exile;
  tints; the announcement drafts).
- Existing things that change: `Events/TheramoreJaina.cs` (`IsEvil`, line 216: its own evil list -- the Legion's and the
  Old Gods' teams and their vassals, plus the Fel Horde and the Dragonmaw) -> one shared helper `Alignment.IsEvil(team)`
  (Outland evil, a fixed flag per faction for own teams); Theramore uses it.
- New: a small swap library in `Timelines/Core/` -- `NameSwap` (`BlzSetHeroProperName`), `SkinSwap`
  (`BlzSetUnitSkin`; never on 8x8 structures, never inside a damage event -- see the `[SL]` comments in
  `QuestReplenishSunwell.cs`, `TheFrozenThrone.cs`, `VengeanceBuff.cs`), `HeroSwap` (the `TheramoreJaina.SyncLegend`
  pattern), `Exile` (store XP, items, skills; restore revived), all called from `Core/Conquest` when a vassal's master
  changes alignment, each with its announcement (DESIGN 16).
- Per fallback (built when its item is built): Gilneas (N57), Bilgewater (N58), Furbolgs (Timbermaw / Deadwood: rename
  the chieftain -- [you] names --, tint), Satyrs (N61), Scarlet (N62), Draenei ("The Naaru" `H09M` -> a darkened naaru
  type), Forsaken (N69), trolls (N68).
- Bot: none (swaps keep units). Check: `-testkit` a conquest by an evil then a good team: names, models, texts.

### N67 -- The Legion's temptation slot (absorbs N53)
- *Decided*: `docs/DESIGN.md`, "Timelines" 17 -- targets the orcs (D18), the Forsaken (D21), the Scarlet Crusade (D22);
  one target at a time (the slot frees when the target is beaten; a refusal frees it at once, *default*); no turn limit;
  only while the Legion controls Kil'jaeden; Sunfury summoning Kil'jaeden ends it.
- New: Kil'jaeden as the Legion's immovable, indestructible hero at the start (N53); a slot manager in
  `Timelines/Core/` (who is tempted, frees on defeat); `gen_hourglass.py` rows: three Legion offers (D24: names
  proposals "Whispers to the Horde", "Varimathras' Envoy", "The Grand Crusader's Mask") and for each target an Accept /
  Refuse pair as an incompatible set (`ResearchManager.RegisterIncompatibleSet`) with a timer (no choice = Refuse).
- Existing things that change: Sunfury's "The Deceiver" quest (`QuestSummonKil`, summons Kil'jaeden) -- only while
  Sunfury is on its starting team (Outland / alone), not as a vassal; on completion the Legion's Kil'jaeden is removed
  and its offers close (N73).
- Open: what the Legion pays per offer (DESIGN 18); the offer conditions per target (*default*: the target is losing --
  fewer CPs than at its peak, or its capital under attack).
- Bot: the Legion bot offers when a condition holds; a target bot rolls once (bot rules 1-3). Check: the slot blocks a
  second offer; Sunfury's summon closes the Legion's offers.

### N68 -- The Horde chain: Burning Blade, the Tauren's and the trolls' reactions, Hakkar
- *Decided*: D18 -> the orcs join the Legion's team; then D19 (Tauren may join the Night Elves) and D20 (trolls: stay
  -- Vol'jin Warchief -- or Zul's path to the Old Gods, offered by the Black Empire). On Zul's path: Vol'jin into exile,
  Zul leads, Hakkar can be summoned (a ritual at Zul'Gurub, strong like Arthas, one per game; lost when a good team
  conquers the trolls, Vol'jin returns).
- Existing things that change: `ChangeTeam` for the three; `Events/DiplomaticAccords.cs` ("The Horde" accord counts
  living orcs and Tauren -- check it with the orcs on the Legion's team and a third Horde member); what the orcs lose
  with D18 (*open*: Thrall leaves? to whom?).
- Open: what "Vol'jin Warchief" gives (*proposal*: the Horde accord's leadership and a hero buff); Hakkar's ritual
  numbers.
- Bot: reactions by one roll; the Hakkar ritual as a channel mission. Check: a game with D18 accepted -- both reactions
  appear, the teams change, Hakkar never with Vol'jin.

### N69 -- Forsaken: Howling Fjord, Varimathras, the coup (absorbs N54)
- *Decided*: the Forsaken's seat while they do not hold the Undercity is Howling Fjord; Varimathras joins their roster;
  D21: Accept -> Varimathras overthrows Sylvanas, the Forsaken join the Legion's team, Sylvanas in exile (returns when a
  good team conquers them); Refuse -> Varimathras defects to the Legion. Only after "Free Will".
- Existing things that change: `Timelines/Factions/Forsaken/ForsakenBetrayal.cs` (`SetupForsakenBase`:
  `Conquest.Register(..., UNIT_N04R_ICECROWN_CITADEL, keepTeam: true)` -> the Howling Fjord CP); N54's announcement;
  `ForsakenObjects` / `forsaken_heroes.py` (Varimathras: a dreadlord copy, new `?Za?` id, his skills learned to level 2
  by hand before long games -- AGENTS code rule 9); the exile helper (N66) must store **Sylvanas' current phase hero**
  (`ForsakenConfig.PhaseHeroes`) -- "Free Will" is done by then, so her phase quests are not touched.
- Bot: none special beyond N67. Check: Accept -> Sylvanas gone, Varimathras rules; a good team conquers Howling Fjord
  -> Sylvanas back.

### N70 -- Magtheridon chained at the Black Citadel; the Fel Horde's new hero
- *Decided*: Magtheridon is chained at the Black Citadel next to the chained Illidan (N19), cannot be slain, stays
  chained unless the Legion frees him (-> a Legion hero). The Fel Horde's "The Citadel" keeps its mechanics but gives a
  tanky hero of another race.
- Existing things that change (WL files, `[SL]`): `Factions/FelHorde/FelHordeLegends.cs` (`Magtheridon`, `Nmag`) and
  `Factions/FelHorde/Quests/QuestHellfireCitadel.cs` ("Magtheridon is being kept alive by Illidan, if we break him, he
  could serve us well" -> the new hero and text); the Fel Horde's object limits; the chained decor at the Black Citadel
  (invulnerable, like Alexstrasza's chained decor over Grim Batol).
- New hero: *proposal* **Warbringer O'mrogg** (the two-headed ogre of the Shattered Halls), stock two-headed Ogre Magi
  model scaled up and tinted, a melee / tank kit; text draft: "The clans in Hellfire Citadel still do not bow to Kargath.
  In the Shattered Halls Warbringer O'mrogg rules the ogres and the outcasts. Break him, and the Citadel's champion
  fights for the Fel Horde." [you] confirm.
- The Legion's quest to free Magtheridon: *open* (condition, place, channel).
- Bot: the Legion quest as a mission. Check: Magtheridon invulnerable in chains; the Fel Horde gets the new hero.

### N71 -- The Ebon Blade before the Scourge falls
- *Decided*: the Scourge gets Acherus and one death knight before the fall. *Proposal*: Thassarian through a Scourge
  quest "The Lich King's Knights".
- Existing things that change: `Timelines/Factions/EbonBlade/EbonBladeFallback.cs` (the four heroes `UZe1` - `UZe4`,
  Acherus) -- one of them and Acherus exist earlier for the Scourge and pass to the Ebon Blade at the fall; the
  Scourge's object limits.
- Bot: the quest as an early quest. Check: the fall hands the existing death knight over, no duplicate.

### N72 -- Tauren: an ogre hero instead of Rokhan
- *Decided*. Existing things that change (WL files, `[SL]`): `Factions/TaurenTribes/TaurenTribesFaction.cs` (line 165:
  `QuestDarkspearChampion`) -> an ogre quest (the Tauren already have "Stonemaul Diplomacy" with Rexxar and "The
  Dunemaul Ogres"); the Tauren's object limits. Candidate: Mok'Morokk (a Stonemaul ogre leader, Classic -- [you] verify
  / choose).
- Bot: the quest as an early quest.

### N73 -- Sunfury: Kil'jaeden only on its starting team
- *Decided*: "The Deceiver" (Kil'jaeden) can be summoned only while Sunfury is on its own starting team; a conquered
  Sunfury cannot. Summoning him ends the Legion's temptations (N67).
- Existing things that change: WL's Sunfury quest "The Deceiver" (`Factions/Sunfury/Quests/QuestSummonKil.cs`) -- an
  extra objective "not a vassal" (through `FactionManager.FactionRegistered` / a fork objective, no WL edit if
  possible); its completion removes the Legion's Kil'jaeden (N67).

### N74 -- Docs and data left over by the direction
- `TimelineCatalog.cs`: the leftover entry `("Skywall", "not decided yet")` (Skywall has no slot); the Druids'
  description still names Xavius (he moved to Satyrnaar in N18).
- `DraeneiFaction.TraditionalTeam` (Night Elves) and `SkywallFaction.TraditionalTeam` (Horde) are WL leftovers -- they
  serve their conqueror; harmless, but confusing in the code.
- `TeamSetup.Kalimdor` exists and is unused (a possible home for a rogue faction later).
- `mapdata/WarcraftLegacies/Info.json`: stale lobby names (DESIGN 13) -- with N59's new slot.
- `Timelines/FACTION_UNITS.md` (generated) lists the orcs' roster as "Frostwolf" -- fix the generator's naming when it
  is re-run.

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

### C6 -- Flying units: "walking flyers" (0.83.2: solved by unflyable terrain instead -- N48)
- *Decided* (maintainer, 0.81.4 discussion): flyers must **NOT** fly over hills and water -- they follow the ground's
  paths (chokepoints, Deepholm's lanes, the defence lines on the hills) -- but **combat stays exactly as today**: they
  are air units with their flying height; ground melee cannot hit them, anti-air can; a net or a web (Ensnare, Web)
  pulls them down so that melee can hit them, as now.
- *Result* (maintainer, 2026-12-12): the 0.82.0 `-testkit flyers` test on `hgry` **FAILED** -- the Gryphon Rider stands
  on the ground and cannot move (`umvt=foot` + `utar=air` does not work as intended). Needs another engine solution later.
- 0.83.0: `hgry.json` reverted to stock flying (`walking_flyers.py` kept as an unapplied tool, `ENABLED_UNITS = []`).
- [you] **Decide when revisited**: should hero/boss flyers (`UZwx` Deathwing, `EZn1` Kalecgos Dragon Form, Harpy heroes)
  and morph forms (`edtm`, `ugrm`) be included or left as true flyers? (Not included by default.)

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

### N19 -- Illidan's cage: Maiev or Malfurion (READY, postponed)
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
