# TODO

Open work and checks only. `[you]` = needs a decision or in-game data from the maintainer, `[ai]` = implementation
work. A finished item is deleted here and recorded in `CHANGELOG.md`; designs and ideas go to `docs/DESIGN.md`; how to
test: `docs/TESTING.md`. The older lists (playtest lists 0.46 - 0.72, phase plans, old bug lists) are in
`docs/history/TODO-archive.md` -- partly reviewed in 0.80.3, see "Next round". Current version: 0.89.2.

**Categories** (0.80.3): *bug, cause found* (ready to fix) -- *bug, to investigate* -- *concept, mostly complete*
(direction set, details may change while building; no concept here is complete) -- *concept, needs more thought* --
*tools and measurement*. Marks: *decided* = the maintainer said so; *default* = proposed, accepted unless changed;
*open* = still to decide; **READY** = decided enough to build next round. "Notes" describe the code as of 0.80.2. Items
keep their IDs (B1, I3, C4 ...).

**Order**: "Check now" (the 0.80.5 playtest first: Great Alliance fixes, food cap, difficulty) -> I1-I19 (one game
with `-autodump`) -> T1 / T2 (the measurements; C4, the difficulty, is built) -> the concepts -> N items.

## Check now (0.89.2 playtest list, in this order)

The normal build is the 3.0 map now.

1. [you] **Start as Brann, 5 minutes**: `patch3Bag=1` in the dump; the backpack opens bag and equipment; the tracker stands left
   of the scoreboard and below the timers, its two buttons open Contract Board and League Office; no worker icon.
2. [you] **Buy at the League Workshop in Ironforge**: an arrow over Brann, boots and potions can be bought. Smith below it.
3. [you] **Level 6 with all skills**: Q W E R stand in the bottom row.
4. [you] **Accept a contract on the board, give one up, choose a finding** (`-testkit post EV-1 3`), all without a window.
5. [you] **Travel**: ship from Menethil, gryphon from Ironforge, zeppelin from Ratchet: does the model look the right way, is the
   height right?
6. [you] **Free a control point in Kalimdor**: militia that looks like the faction's own workers, and they fight.
7. [you] **Two players for 2 minutes** (19 players, force "Explorers' League" on P18): no desync, also when F9 fills up.
8. [you] **As Stormwind, as the Cartel, as the Legion**: tax, oil, nothing in the tracker.
9. [you] **TH-2 wagons and IN-6 naga**: do they walk the whole way? (`-testkit post TH-2 1`, `-testkit insurgency IN-6`)
10. [you] **Bosses**: `-testkit boss b2`: Stitches walks 5 points to Goldshire without getting stuck; `boss b3`: the bombs
    explode; a Footman stun or Storm Bolt takes a pip off the Break Bar.
11. [you] **`-testkit bt1` to `-testkit bt10`**: the engine checks. **A long bot game with `-autodump`**: the `BRANN` section.

### The maintainer's next steps for Brann (*decided* 2026-12-28)

- [you] **Step 2, pick the 3.0 items**: `-testkit 30 shop`, buy what fits, `-testkit 30 keep` -> `kept_items.txt`.
  Then [ai]: they replace the 33 pieces of `EquipCatalog` / `ItemData.patch3/IZ10..IZ1x`, **whose numbers are only text
  today** (the item gives nothing by itself), with real stats, slots and tiers; and the small bonuses of the plan (faster
  mounting and digging, less boss damage) come with them. Smith, limits and gadgets are ready for it.
- [you] **Step 3, the two models**: Brann (TurieL's base dwarf + ZethHolyblade's `BrahnBronzebeard.blp`) and V0-L7R-0N into
  `/home/agent/inbox/assets`, install with `wl_install_model.py`, credits in `docs/ASSETS.md` and `InfoQuests.cs`. Until then
  Brann is a Rifleman and the titan a steam tank.
- [you] **Step 3, switch on the rest one part at a time** (`Rules/Features.cs`; for one game `-testkit feature ...`):
  (1) `hunt`: get killed by each evil faction once; (2) `endgame`: 6 obelisks, key, tomb, titan -- quick: `-testkit titan`, then
  board with Load and with its button; (3) `naga`: `-nagawake` and `-nagahome` twice with bots running: the slot is free
  again, the gates are shut, nobody is locked in.
- [you] **3.0 map without owning the campaign** (important now that it is the default; if it fails, publish `--variant classic` as well): does the shop open, does the backpack work, do worn items survive dying?

### Open / deferred Brann follow-ups

- [ai] **Deferred 0.89.0 content (follow-up drops)**: (1) Deadmines and Shadowforge as solo dormant dungeons (`B9 Magmus`), (2) Raid contracts `RA-1` to `RA-6` (Ragnaros, Tomb of Sargeras, Yogg-Saron, Dragons of Nightmare, Broodmother, Dimensius), (3) secondary insurgencies `IN-1, 2, 4, 5, 8, 9, 10, 11` and bosses `B4`–`B8`, `B10` (`Gahz'rilla`, `Firallon`, `Ingvar`, `Atal'alarion`, `Elemental Lords`, `Anhuur`), (4) `Features.BrannMapWindow` 256x256 BLP parchment-tile frame popup (currently Plan B text dialog).

## Check now (0.88.3)

- [you] **Patch 3.0 test**: note the colored line of `-testkit 30` and any orange FREEZE line; then `levi`, `garek`, `themes`, `explorers`, `shop` (one group at a time, `clear` between). **`explorers`, the fourth hero**: does the backpack open bag and equipment, are five places free, do items work after dying and reviving? That is how Brann will have it. Look for: missing models, icons or texts, spells that do nothing, level 4 values, items that do not fit the bag, crashes. Once online with a player who does not own the campaign.
- [ai] **After the 3.0 test**: final kits (Garek, Levi, Anya), fix for the freeze once it is named, hero list / skill order / spell data for the bot, object database and checks for 3.0 ids.
- [you] **Ironforge builds at home (`-autodump`)**: Mustering Hall north of the Mining Colony (~`12192,-2976`), next big building south of it (~`12192,-3808`), then right across the bridge (~`12960,-2912`); taverns / towers on the island. No `home full ... overflow anchor` for the first ~15 buildings, units still leave the island and the shipyard. `buildFail=(searching home for ...)` for up to ~1 min is normal.
- [you] **Other bots after 0.88.3**: home is now the hall, not the first worker, and stays there when a quest hands over another hall; confirm nobody stops building (a besieged HQ waits 90 s before it builds elsewhere).
- [you] **Food and difficulty (0.88.3)**: the text after the vote names both food rules; the food column shows 60 + 4 per CP for you and less for bots (never below 40); do Soldier and Recruit still field an army?
- [you] **Demon Gates (0.88.3)**: no upgrade buttons; the gates wake when the Dark Portal opens; Nethergarde Keep, Deadwind Pass and Stormwind Keep upgrade one each; the two buttons at the Fel Horde's Hourglass change the demon and come back after 3 minutes; nobody else sees them. Quick check in a debug build: `-demongates` (wake), then once more per upgrade.
- [you] **Outland (0.88.3)**: Royal Guard, Sea Witch, Executioner and Fel Death Knight at 4. Too weak, right, or the next two types as well?
- [you] **Marrowgar's quest (0.88.3)**: five conditions in F9; the three capitals tick when they fall or their faction flees; he comes only while the Lich King lives.
- [you] **Fork spells (0.88.3)**: `## SPELLS` shows no refusals on `AZfa` and `AZxc` before their research.

## Check now (0.88.2)

- [you] **Trolls polish**: verify Vol'jin prebuilt lv1 with no starting fighting units and Zalazane moved south (`-7744, -6528`, no minute-0 aggro); verify `BTNProwl.blp` icon on Pact of the Lynx (no green icon); verify Spirit Spire (`R070`/`R071`/`Rowd`) and Dinosaur Pen (`RZ05`/`Rovs`) researches are all researchable; verify bonus tribe units train at grand regional buildings (`o00Q`/`o00N`/`o00K`/`o018`, locked for other factions behind `RZbo..RZbr`) AND at buildable **`Loa Shrine` (`oZo2`)** in Gatherer's free `(3,1)` slot, gain `Rhme`/`Rhar` upgrades, and tribe demi-heroes train at both monuments and Altar of the Loa (`oZx3`); verify Troll Elite Choice keeps both Boneseers and Direhorns at 6 and raises the chosen one to 10 (plus +2 from Council of the Loa).
- [you] **Workers, Hourglass, CP Towers & Great Alliance**: confirm Troll Gatherer (`oZxd`) and other 24p/fork workers no longer harvest trees or show lumber tooltips (Furbolg `nZy3` still harvests); confirm Hourglass (`nZh0`) has no attack damage or Attack/Stop buttons and fills buttons bottom-to-top (`y=2` -> `y=1`); confirm CP Defender towers + Multishot attack air units; confirm Great Alliance truce lasts 25 min before 30:00 / 20 min after.
- [you] **Fallbacks, Satyrnaar & Legion Book**: confirm Skywall claims and keeps `nVXP` & `nTFW` cleanly (Titan Guards cleared on spawn); confirm Satyrnaar claims Felwood (`n07C`), joins Sentinels' conqueror (never stays Night Elves), and upgrades unit damage/armor (`Rhme`/`Rhar`) at Corrupted Tree of Life (`eZo0`, `eZo1`, `eZa2`); confirm Theramore gets `nZh8`, Forsaken gets `n02J`, and Ashtongue gets `n00I` on arrival; confirm Forsaken (while on Burning Legion team) and any Burning Legion team member retrieve and use the Book of Medivh to summon Archimonde.
- [you] **Bot builder & spells (`-autodump`)**: confirm P0 Orcish Horde builds its Altar of Storms cleanly early (and P7 Dalaran builds without Greymane-Wall idle loops), and `## SPELLS` shows 0 refusals on `Summon Minion` (`YBMM`) and `Summon Bear` (`YBSB`).

## Check now (0.88.0 - 0.88.1 remaining visual / edge-case checks)

- [you] **Visual / terrain spot-checks (0.88.1)**: inspect halved Aqir Tunnel (`nZvu` 1.1) & Wailing Caverns cave (`nZu2` 0.5), expanded Wailing Caverns oasis/cave props, Hive'Regal/Hive'Zora hive visuals, Sulfuron Spire CP on left of `swSS`, halved Timbermaw Hold tucked into hill, Scourge Spirit Tower at `(-3360, 22112)`, and Southern Ashenvale (`n08U`) + `"Break the Blood Pact"`; test collapsible `"Realm Trackers"` dropdown, F9 `"World Chronicle"`, `-questtext off` in F9 `"Commands"`, bot Shadowforge route opening, and compact `-heroes` output.
- [you] **Remaining 0.88.0 mechanics not yet hit in the 15-min 0.88.1 log**: (1) standing faction without fallback becoming vassal / 60s refugee fallback, (2) Scourge Ebon Blade on Icecrown capture + Lich King's Knights & war-deed DK quests + 50-min bot Ascension + Helm of Domination drop at Frozen Throne, (3) Bilgewater immediate Kezan base + `"Return to Ratchet"` tanker oil selling, (4) Dalaran soft fallback -> `"Theramore"` + `"Pact of Theramore"` / `"Hyjal Coalition"`, (5) Scarlet Crusade free first fallback & hover text, (6) Sunfury joining Outland, (7) Forsaken 10-CP Free Will & Val'kyr gate, (8) Kul Tiras Highbank base on `n00M` capture, (9) Archimonde lvl 12 summon, `"Corrupted Crusade"` rename, `-autopilot -nohourglass`, single Maiev / single Deathwing after 50 min, and N'Zoth permanent-death tracking on Avatar quest (`C'Thun` already verified 1/4 in 0.88.1 log).

## The faction rework (2026-12-23)

Design, numbers and reasons: `docs/DESIGN.md`, "Timelines" 19. **READY** = can be built with the defaults there. **After 0.89.0** (Brann comes
first, *decided* 2026-12-28), except N96, N107 - N109 and the first piece of N97 (lending a slot to the naga and taking it back), which are part of it. Order: the small items in one drop, then the pool step by step, then
the new factions and pairings (one drop per step, playtest after each).

**Small items, no pool needed**

- [ai] **N87 -- Leaving Argus** (**READY**): the teleporter's text names "Argus Incursion", the quest is called "Argus" -- correct it;
  a yellow label over the exit point (22952, -29964) and one at the teleporters; when the quest completes, a yellow hint and a
  ping: "Select the teleporter and open a portal". Done when a human finds the way out without help.
- [ai] **N88 -- Archimonde lands at Satyrnaar** (**READY**, 19.11): he and the Nether's whole army appear at -14144, 6848 when the summoning
  is complete; the ritual portals stay open; the dead teleporter route (`SetSummonedTeleporterTarget`) goes.
- [ai] **N89 -- Archimonde's emergency recall** (**READY**, 19.11): below 40% health his army lands beside him, every 4 minutes; an
  ability for humans, automatic for bots. A human Legion gets the same button at the Legion Stronghold.
- [ai] **N91 -- Variety by difficulty** (**READY**, 19.8): 0 / 10 / 20 / 35 / 50% random picks in `AiProduction`; the vote's text names it (`AiApi.SetDifficultyNote`).
- [you] **N92 -- Outland step 2** (19.9): only if the four elites are still too strong at 4: the next two types by 2.
- [ai] **N94 -- The Scourge's Acherus flies** (19.6). [you] all four knights as the condition?
- [ai] **N95 -- Farstrider ambush** (19.10). [you] this one, or one of the alternatives? Only against humans?

**The slot pool** (19.1)

- [ai] **N97 -- Steps 2 to 5**: `SlotPool` leasing + release (P11/P14, Forsaken + Awakened Nazjatar) and N96 per-slot audit done in 0.89.0 (`DESIGN.md` 19.1). Remaining: handover queue, kinds; P21 and P22 join after the check in game (19.1). P15 and P18 belong to Brann.
- [ai] **N98 -- Step 6: Argent Dawn against the Scarlet Crusade** (19.3): Hearthglen against Tyr's Hand, second bases Light's Hope and Scarlet Harbour.
  [you] a place for the chapel (a screenshot is enough); the team: alone or North Alliance?

**Concepts, need more thought**

- [you] **N99 -- A plan per faction** (19.2): the six questions, faction by faction; Lordaeron / Scarlet Crusade first.
- [you] **N100 -- The Undercity's entrances** (19.4): look at the sewer spot 6336, 8544 (and 7040, 8480) and at the iron gate in the Undercity
  (-12846, -28366) in game; pick a stock ruin for the palace ([ai] a `-testkit` option shows the candidates first); the rebuild price.
- [you] **N101 -- "United in Death"** (19.5): the names of the turned factions, the undead spell per role, the reward per faction.
- [you] **N102 -- A reason to take a region**: one region and one reward per faction that fits its lore. *Default*: start with three, the
  Scourge with Dalaran first; the reward changes how it plays (a unit, a spell, a route), not only a number.
- [ai] **N103 -- 24p content** (19.12): Order Inquisitor for Lordaeron first (one new unit per faction and drop); the Scarlet and Argent sets
  with N98. Verdict per unit: `docs/CONTENT_24P.md`; factions, spells and mechanics: `docs/24P_CONCEPTS.md` (checked 2026-12-28: many things of the first
  list are in our map already). First make a *set* the unit of `import_24p.py`: units, abilities, models, icons, limits and credits in one entry.
- [you] **N110 -- New factions and fallback pairings**: which factions of `docs/24P_CONCEPTS.md` section 1 do we want, and instead of or beside which
  fallback of `docs/FEATURES.md` "Timelines" 0? Really new there: Argent Dawn (N98), Grimscale murlocs, Blackmane gnolls, a Nexus roster, Yogg-Saron, the Scarlet
  castle tiers, the Illidari's three paths, the Firelands choice. The Lightforged path is complete already. Needs the pool (N97) and N99 first.
- [ai] **N104 -- Citadels with a condition each, and the Naxxramas scene** (19.6). [you] the three conditions; can the scene be stopped?
- [you] **N105 -- The Cult of the Damned** (19.13): the three acts; may the Cult's undead, but not the cultists, become the Forsaken? After N98.
- [you] **N106 -- Lord Marrowgar** (19.14): built. Wanted as well: more armor in Northrend, a long bleed after Bone Storm?

**Bugs, cause found**

- [you] **N107 -- Temple of Atal'Hakkar (second part)**: first part (`vP31` Neutral Hostile) done in 0.89.0 Stop 1. Second part: the Atal'ai as
  the fifth tribe with two units and a hero ([you] yes?).
- [you] **Brann custom model/texture (0.89.0)**: `HZj0` currently uses `24p:H04Q`'s stock Rifleman model (`units\human\Rifleman\Rifleman.mdl`). Drop the Hiveworkshop Brann texture (`BrahnBronzebeard.blp`) + TurieL base model into `/home/agent/inbox/assets` when ready to install.

## Planned concepts (TODO.md only -- not yet implemented)

- [you] **Sunfury joins Horde rework** (*concept, needs more thought*): better concept for Sunfury joining the Horde -- something like returning to Silvermoon and becoming the Blood Elves.
- [you] **Item G -- Thandol Span rework / Destructible WC3 bridges** (*concept, mostly complete*): WC3 bridges as destructible objects so a dead bridge blocks passage and a "rebuild" (gold cost or worker) restores it. Needs: (1) terrain edit putting water or a chasm under the Thandol Span, (2) bot dynamic gate support like rock groups today, and (3) moving units standing on a bridge off to safety when the bridge dies.

## Check now (0.85.6+)

- [you] **0.87.1 confirm default (N51)**: confirm fork-scope-only semicolon rewrite (`check_semicolons.py --fork-only` is now gating with 0 findings; WL upstream objects left untouched unless `--all` is requested).
- [you] **0.87.0 hand-learn every new hero skill to level 2** (LESSONS rule 9): before long games, learn every new hero skill to level 2 by hand on `EZa1` (`AZaj` Penance), `UZa7` (`AZa7` Meteor Starfall, `AZa8` Cataclysmic Eruption, `AZaa` Super Rain of Chaos), `HZa2` (`AZac` Awaken the Watchers, `AZad` Bouncing Boulder, `AZae` Granite Skin, `AZaf` Shatter -- bot already levelled all 4 to L1-L2 in 0.88.1 without freeze), and `UZa9` (`AZak` Tentacle Slam, `AZal` Nightmare, `AZam` Digestive Acid).
- [you] **0.87.0 confirm defaults, BALANCE & future ideas**:
  - **N19 default**: keep chained Illidan at `(7116, -30624)` (Black Temple) and Purged Illidan's `"Penance"` ultimate (`AZaj`). Confirm Half-Demon Maiev (`EZa0`) keeps levels/skills/items and `VengeanceTrait`.
  - **N20 playtest**: verify Scourge Hourglass `RZas` unlocks after Dalaran + Lordaeron fallbacks, hides for non-Scourge, and spawns Naxxramas / Naxxanar / Kolramas 8 min apart with countdown dialog and HQ recall.
  - **N30 default**: confirm Option A (`AZaa` Super Rain of Chaos) as Avatar of Sargeras's 3rd ultimate, 50-min Neutral Hostile Deathwing at `(17344, -3456)`, amphibious crossing from Tomb `(-64, 10560)`, and permanent death.
  - **N48 Archaedas default**: confirm `GolemStatue` model and small Earthmeld (`AZah`: 4 s invulnerable stone burrow + heal without disabling pathing or crossing void). *Future idea*: full stone-walking Earthmeld (`VoidPushOut.SetExempt` + walking under terrain/void) if desired after playtest.
  - **N8 Iso'rath BALANCE & default**: confirm 4100 attack/spell range, airborne Northern Highlands ogres (`nZaa`–`nZac`), Neutral Hostile auto-acquire guard, and `"Heart of Iso'rath"` (`IZa3`) 5 s attack-nearest-ally madness proc with NO ownership change. *Future idea*: temporary ownership-swap madness variant if desired after playtest.
- [you] **0.86.1 confirm defaults & BALANCE**:
  - **N55 default**: desperation merge named `"The Grand Alliance"`, counting only defeated-or-left initial North/South slots (team switches excluded).
  - **N56 default**: Prophet Velen starts with the Eye of Prophecy (`IZa2`), Archimonde carries the Sigil of Awakening (`IZa1`) with fallback drop at `(19904, -24000)` if the Legion falls unsummoned, and L'ura (`HZa1`) guards `IZa0` at Eredath (verified spawning at `0:02` in 0.88.1). Test Light's Judgment (`AZa5`) beam visuals (`HolyLightBeam.mdx`) on `I011`.
  - **N43 playtest**: verify all 3 Netherstorm Stasis Chamber minimap markers, 20 s channel beam + countdown, and Ethereal bot hero visits.
- [you] **0.86.0 confirm defaults & playtest**:
  - **N7 default**: confirm Scarlet Harbour `(-9296, 21712)` <-> Borean Tundra `(-8600, 15400)` pier ferry.
  - **N2 (`-edges` check)**: inspect Teldrassil (reconnected via south corridor `@-18480,13616` while keeping `remove Teldrassil | @-16464,14128`), Ironforge -> Loch Modan pass, and West Tirisfal with `-edges`.
  - **I31 / N86a / N85 / N80 / N78 / N48 / N83**: check Azjol-Nerub throne + CP alignment, The Nexus CP `nZh3`, Feralas ridge visuals + Un'Goro west pass (`-testlayout ungoro`), Neutral Hostile Scarab Wall `h02U` (AQ bot attacks it cleanly in 0.88.1), Un'Goro boulder stun (`AZh0`), blinking into void triggers `VoidPushOut` cleanly, and updated JPEG minimap (`war3mapMap.blp`).
- [you] **0.85.7 confirm defaults & playtest**:
  - **N3 default**: confirm keeping bot ferries (`Ai/README.md`: bot-only asymmetry substituting for human transports) and scripted army moves (`MoveLegionArmyToAlterac`, `SulfuronToSkywall`), with Legion `n0BE` gated by `R01L` + 10 s cost and `KalimdorCrossing` log-only.
  - **N49 (`-autopilot -noheroes` / `-autopilot full` / `-autopilot off`)**: test switching mid-game (`orders_to_manual_heroes=0` verified in 0.88.1).
- [you] **2-client minute-2 multiplayer test** (LESSONS rule 21): verify desync-free start across first-minute setup changes (`ShatteredLegaciesSetup`, `SafeCp`, `SkywallFallback`, `RectangleExtensions`, `TrollStart`, `TrackerDropdown`).
- [you] **0.85.6 confirm defaults & BALANCE**:
  - I24 default: global two-way passive alliance between Neutral Extra (`P26`) and `P0..P23` (shared vision off).
  - I33 BALANCE: Nazjatar `nZb0` tagged `TownHall` with `ufma = 20`, `nZb2` `udep = "nZb0"`; Forsaken `hZu0` tagged `Specialist` instead of `TownHall`.
  - N45 BALANCE: Defias `FoodMaximum = 60` and `nZt2` `ufma = 60`; Skywall `eLFA` Bayt farm limit Unlimited.
  - N50 BALANCE: `GoldSharePct = { 100, 87.5, 75, 62.5, 50 }` (default Veteran dropped from 85% to 75%; since 0.88.3 60 and 40 for the last two).
- [you] **Missing imports check** (from `check_model_paths.py`): verify `h086` (`Building_SpawningGroundsWestfall.mdl`) and `nZk2` (`DUMMY.mdl`) in game -- left untouched in 0.85.6 because their imports are missing.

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
- [you] **0.80.5 -- late-game unit density (C4)**: compare Warlord vs Veteran vs Recruit late-game unit count on the map (difficulty vote, food cap, and zero-food heroes verified working in 0.88.1).
- [you] **0.80.4 -- the Great Alliance (C1) human southern-kingdom hold**: play as a southern kingdom (Stormwind) and keep the alliance intact to test the tax convoy & Garithos path (bot break, truce, and Thandol Span sealing already verified in 0.88.1).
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
- **Void push-out**: BUILT 0.86.0 (`gen_void_pushout.py` + `Terrain/VoidPushOut.cs`, event-driven with `SetExempt`).
- **Archaedas**: BUILT 0.87.0 (`Events/ArchaedasEvent.cs`, `ArchaedasSpells.cs`, `HZa2`). *Idea*: full stone-walking Earthmeld (crossing stone/void via `VoidPushOut.SetExempt`) remains a future option beyond the 0.87.0 small burrow default.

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
  boulders a second spreading from the cone; open: one every 4 s anywhere), the new elementals' strength, and the
  0.86.0 `AZh0` boulder stun.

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

### N80 -- The Scarab Wall and the aqir tunnel (wall BUILT 0.86.0)
- Built 0.86.0: `h02U` owned by Neutral Hostile (with 4 flanking `YTpb` blockers and `ScarabWallBotGoal` for AQ bots).
- [you] playtest: if the aqir tunnel (`Terrain/AqirTunnel.cs`) brings Ahn'Qiraj to the Tauren too early it closes or
  opens mid-game.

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

### N86 -- The maintainer's 0.85.4 playtest (2026-12-17): open points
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
- [you] playtest: the early lag (the first 10 minutes). The dumps show it is not the bot's scheduler (its cost per
  minute is flat from 5 to 37 min) -- the map has 4,600 units then (1,300 creeps, 18 armies clearing camps, 3,000
  orders per minute) and 2,900 later. Check with -botbreak (every bot task paused) whether the first minutes still lag.

### N83 -- Layout leftovers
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
- 0.81.4: superseded by the difficulty rework (built in 0.82.0; updated in 0.85.6 N50 to 100 / 87.5 / 75 / 62.5 / 50%) -- measure again with T2 (`game_stats.py` / `measurements.csv`) against the new 0.85.6 values.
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

### N6 -- Mercenary hero tavern
- Late game, hard: a shared quest every faction can complete -- also after another faction did. Open: where (lore),
  which heroes, the quest.

### N11 -- The Tomb islands: a ferry for bots from the eastern continent
- Probably only with requirements. Open: which (the Eye of Sargeras taken? a quest?).

### N16 -- Garithos' path: Arthas as a storyteller, a reward and a new hero
- Arthas on Garithos' path is not playable: a unit that cannot move, playing a fight animation against Murdock (name
  to confirm) without doing damage -- like Rexxar's start fighting the ogres.
- When something big happens to Lordaeron, Arthas moves to another spot and tells his part of the story.
- Arthas gives Garithos a quest reward: an item that summons two murlocs.
- Garithos' path gets a new hero from a quest in Northrend. Open: which hero, which quest.

### Faction interactions (0.81.4+)
Goal (maintainer): every start faction has a quest / objective / event with every other start faction -- directly or
in its region; allies count as interacting. Built in 0.83.0: N21, N22, N23, N24, N25, N26, N27, N29, N33; built in
0.87.0: N20, N30. Still open below: N28, N32, N34, N35. Rule (maintainer): **no new portals**.

### N28 -- Ner'zhul's Legacy (no concept yet)
- A "what if" between the Scourge and the Fel Horde: the Lich King was once Ner'zhul, chieftain of the Shadowmoon.
  Seeds only: the Lich King pulls Shadowmoon orcs away from the Fel Horde, or the Fel Horde claims Ner'zhul's power.
- Would close: the Scourge with the Fel Horde.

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
