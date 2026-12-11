# Changelog

One version for the whole map (`0.MINOR.PATCH`, in `Ai/AiSetup.cs` and `src/WarcraftLegacies.CLI/appsettings.json`).
Each entry has a **Map** part (the fork's features, WL changes, map data) and a **Bot** part (`Ai/`); a part without
changes is left out. Entries before 0.80.0: `docs/history/CHANGELOG-map-0.52-0.79.md` and
`docs/history/CHANGELOG-bot-0.34-0.79.md` (the bot's file also holds the map's entries before 0.52).

## 0.81.4 - The Defias' Deadmines, the Sargeras portal, the team victory, the Undertakers

### Map

Agreed with the maintainer on 2026-12-11. New objects: `content/content_0814.py` (ids `?Zt?`); the arena's fences:
`terrain/void_layout_0814.py` (one-shot).

- **The Deadmines Arena (C3)**: village fences (map doodads, upright, blocking) close the arena on the north, south and
  east -- the map's edge on the west -- with one small gap as the entrance. Brutus stands by the west hill; the zone is
  everything inside the fences: the first unit in it fights him, everyone else is pushed out through the gap (every
  0.25 s), and damage from outside the fences does not reach him. Below half his life he flies into a frenzy
  (Bloodlust).
- **Plunder (C3, I7)**: the Brotherhood's own ability replaces WC3's Pillage on every Defias unit and hero -- half the
  damage to enemy buildings AND a tenth of the damage to enemy units becomes gold. "The Stonemasons' Due" counts
  exactly that gold (before, it guessed Pillage from the damage dealt to buildings -- the answer to I7).
- **Four bandit types with two active abilities each (one a snare)**: the Enforcer (melee: Throw Net, Brutal Stomp),
  the Assassin (ranged: Hamstring, Poisoned Blade), the new **Defias Conjurer** (caster, the Bandit Mage: Shackle,
  Fire Bolt) and the new **Defias Demolitionist** (saboteur, a goblin sapper: Smoke Bomb, Kaboom!). 2 food each for the
  new ones.
- **The Deadmines' buildings (N12)**: the **Defias Hideout** (the turn's bandits muster there) and the **Smugglers'
  Den** (a Conjurer and a Demolitionist muster there every turn; a cheap shop: Claws of Attack +3, Ring of Protection
  +2, Ring of Regeneration, Boots of Speed, Slippers of Agility, Cloak of Shadows, potions). Both indestructible.
- **The Sargeras portal (C8)**: the Tomb of Sargeras <-> Argus portal is no longer bot-only -- a visible portal pair
  (the Dragonmaw portal's model) for everyone, at the Eye of Sargeras' spot in the Tomb and on Argus' north-east
  plaza. It opens when a player takes the Eye of Sargeras -- and, as before, when the Legion is summoned or a player
  holds the Tomb of Sargeras' CP.
- **The Legion's fallback (C8)**: Nath'raxas Hold, Argus' CP, can be attacked from the start. Before the summon, an
  enemy of the Legion who takes it breaks the Legion (the Draenei fallback); after the summon the Legion Stronghold
  must fall, as before.
- **The winner (C10)**: WL's 90-Control-Point victory is gone. The first team with **11 members** wins -- conquered
  factions join their conqueror, so a winning team grows. Announced once, the game goes on; a box under the
  scoreboard keeps the winner's name (and the minute), the dump records it.
- **Dalaran's golems (C11)**: "Crystalsong Forest" now turns the Earth Golems already trained into Crystal Golems --
  never more than 6 golems (before: 6 + 6).
- **The Forsaken Undertaker (N5)**: corpse looters of the Royal Apothecary Society (the Zombie, tinted; 35 gold, 1
  food, at most 3, trained at the Graveyard). "Plague Research" unlocks them at its first payout (and sends one).
  Every 5 seconds each strips a corpse within 300 for 10 gold; together at most 150 gold a minute.

### Bot

- The Tomb <-> Argus portal is a live waygate pair now (no hidden markers); bots use it like any portal.
- The Defias' new abilities are stock-based (cast by the engine), their units come by muster as before.

### Docs

- `docs/TODO.md`: the 0.81.4 discussions. READY: the bots' Great Alliance vote one minute later; the difficulty
  rework (a share of the CP income instead of the broken flat deduction, heroes always free, ability researches early
  on every level); the tax convoy (C12; the Thandol Span without stones until the vote -- WL's rocks leaked anyway);
  walking flyers (C6, after a one-unit test); the Hour of Madness (N10); the Ethereals' direction (N13); Vengeance
  Landing (N14, with C2); Bribe for Kezan's heroes (N15); the Scourge's break 10 minutes after the summon (N17); new:
  Satyrnaar, the Legion's Kalimdor front with Xavius (N18), and Illidan's cage (N19). Still open: Iso'rath's abilities
  (N8, needs C6), the Book of Medivh's Voodoo check (C5). N4 and I7 removed.

## 0.81.3 - Deepholm as a snake, Deathwing's ritual, the Spider Kingdom, Timbermaw, the Orgrimmar portal

### Map

Agreed with the maintainer on 2026-12-10. One-shot terrain tool `tools/shattered-legacies/terrain/
void_layout_0813.py`; the CPs and creeps come from `content/void_dungeons.py` / `content/dungeon_content.py`, the new
objects from `content/content_0813.py`.

- **Deepholm, a snake**: lane 1 north, a corner, lane 2 south, a corner, lane 3 north to Lorthuna's Gate and the exit
  (about 30,000 walking from the base to the gate). The hills are defence lines on the ridges between the lanes: each
  is reached by a ramp from the lane nearer the base and looks down on the lane before it, no shortcut. The extra ramp
  north-west of the old forge, WL's Silithid building in the passage below Deepholm and the crystal in it are gone; 11
  more creep camps. The passage to Ny'alotha leaves Deathwing's forge alcove (shorter).
- **The cult's base and Deathwing swapped**: the camp lies in the south-west; the only way out passes the ritual circle
  before Deathwing's forge. Every 12 s the cult's strongest unit in the circle is sacrificed (a quarter of its maximum
  life counts; 20,000 is everything). **Deathwing wakes on turn 30 at the earliest** and rises with the sacrificed
  share of his life (at least 10%). He has no regeneration and cannot be healed, is spell immune (also against allies)
  and has no inventory. If "The Hour of Twilight" finishes first, Deathwing rises over Grim Batol and the ritual ends;
  after the ritual the quest pays 2,000 gold instead (one Deathwing only).
- **The ritual looks like one**: Deathwing lies dark and slow and glows redder as the sacrifice grows; four cultists pour
  red beams into him, fire pillars round the forge, a beam and blood for every victim, a progress bar over the forge.
  The dormant Deathwing is no longer green (his base, the Nether Dragon, tinted the model).
- **"Ritual of the Rift" is a quest** (no research, no tome): hold Lorthuna's Gate and keep a hero in the rune circle
  before the exit for 30 seconds (a bot: holding the gate is enough).
- **Azjol-Nerub**: the arch on its east side opens into a corridor to a new **gate hall** in the north-east with two
  doors -- Sapphiron's gate and a copy of the Icecrown Glacier wall between two spider statues, each a waygate to its
  original (rune doors in front of the door doodads). A uniform rock rim all round. The Undercity moved 1,536 further east.
- **The Spider Throne** is twice the size. **Queen Nezar'Azret** stands by it as a boss: 3,000 hit points, Impale and Web
  besides her old spells, spiderlings below half her life, she drops the Orb of Venom.
- **Crypt fiends**: the Scourge start with 6; holding the Spider Throne lifts the limit. **War of the Spider** has no
  turn limit any more. Ahn'Qiraj trains up to **3 spider lords** at the throne.
- **The Nerubian Tunnels**: the rocks are the only barrier (Ahn'Qiraj's decoration in front of them is gone); the floor
  changes from sand through Nerubian stone to frost; a rock rim where the floor met the void (also the open north end);
  a Silithid hive, rubble, webs, eggs, drifting dust, a dead end with an Arachnathid Overlord.
- **The Sundered Tunnels** (Ahn'Qiraj): needs the **War of the Shifting Sands** (Nordrassil), then four of the swarm dig
  at the sealed wall for 90 seconds (progress bar; a bot digs by itself). Three invulnerable **Aqir Waystones** along the
  tunnels: once one of the swarm reaches one, Ahn'Qiraj's units move at double speed in its stretch.
- **"Reunited Azj'Aqir"** (was "Reclaim Azjol-Nerub"): the Spider Throne and +10% attack speed, +1 armour for all of
  Ahn'Qiraj's units.
- **Timbermaw Hold**: the way in is a cave by Nordrassil; the Totem Lodge of Ursoc stands inside and is the tribes' tech
  building: up to **3 wisps** gather lumber from the den's trees, and the lodge researches **Thick Hide** (+2 armour),
  **Ursine Fury** (+15% attack speed) and **Ancestral Vigor** (+150 life) for every furbolg. Every Furbolg has **Maul**
  (15% chance to stun). The turn's furbolgs gather inside the den (no more spawn-killing at Nordrassil). A rock rim and a
  ring of trees round the den.
- **The Claw of Ursoc** blesses by its holder: Xavius or the Burning Legion's / Old Gods' team -> Deadwood Corruption
  (chaos attacks, +8 damage); a furbolg or the Night Elves' team -> Ursoc's Blessing (+3 armour, +3 life regeneration);
  anyone else -> Tribal Haste (+10% attack speed).
- **Furbolg quests**: "Seeds of Vordrassil" (a hero visits Vordrassil, Shaladrassil and Seradane) plants a sapling of
  Vordrassil in the den -- it counts as a world tree of theirs; "The Bear Gods Awaken" (the sapling and three world trees
  for their side) wakes **Ursoc and Ursol**.
- **Nafien**: the Ancestral Totem has a model now (also the Shrine of Ursoc); Entangling Roots also roots up to 4 random
  enemies near the target.
- **The Exodar**: the water north of the hull is void; the trees round the airlock became a landing deck.
- **The Old Gods rift** (Maw of Gor'ma <-> Twilight Highlands) is removed. New: **"Reunite the Horde"** (Orcish Horde,
  hold Dragonmaw Port) unlocks **Portal to Orgrimmar** at the Hourglass of Fate (100 gold) -- WL's portal at the port
  and a second one before Orgrimmar, both ways, for everyone.

### Bot

- The Old Gods rift's wave, portal link and pseudo-portal are gone (`-ogrift` too); the Orgrimmar portal is a live
  waygate pair (the live portal check finds it). A bot researches Portal to Orgrimmar as soon as it may.
- Routes regenerated (Deepholm's snake, the tunnels' rocks, Timbermaw's trees).

### Tools

- `content/content_0813.py` (new objects, ids `?Zy?`), `terrain/void_layout_0813.py` (one-shot). `content_0812.py` no
  longer writes the Ritual of the Rift research; `void_dungeons.py`: the Rune Door and the Timbermaw cave gates.
- Fixed before release: three new abilities were based on `AIas`, which does not exist (Gloves of Haste is `AIsx`) --
  the publish step stopped ("The value of argument 'abilityType' (1935755585) is invalid"). `check_json.py` now checks
  every custom object's base against War3Api's stock lists.

## 0.81.2 - The Twilight's Hammer starts in Deepholm; Azjol-Nerub joins the Nerubian Tunnels

### Map

Agreed with the maintainer on 2026-12-08 (sketches v3). One-shot terrain tool `tools/shattered-legacies/terrain/
void_layout_0812.py`; the CPs and creeps come from `content/void_dungeons.py` / `content/dungeon_content.py`, the new
objects from `content/content_0812.py`.

- **The swap**: Azjol-Nerub moves to the bottom of the void (where the Deadmines were) -- the far end of the Nerubian
  Tunnels walks straight into its lower halls through **the Gilded Gate**, no portal. The Deadmines go to the
  north-west corner, the Undercity 2,432 east, the Exodar 1,152 south (Deepholm gave 1,024 in the north). Every gap
  stays at least 1,536 (Timbermaw's coast about 1,300 as before).
- **Azjol-Nerub**: a wall all round (the 24p halls ran to the map's edges), the stray walls in the void east of it gone,
  more eggs and webs. Its door to Northrend: the arch on its east side <-> the Icecrown gate by Sapphiron's lair (open
  from the start). **The Spider Throne** (HQ, trains nerubians, 10 food) stands in the throne hall, Neutral Passive and
  invulnerable until won: by the Scourge through WL's **War of the Spider** (it now also asks for the Azjol-Nerub CP),
  or by Ahn'Qiraj through **The Sundered Tunnels** (turn 16: the tunnel seal opens) and **Reclaim Azjol-Nerub**. CPs
  Azjol-Nerub (30 gold, in front of the throne), the Brood Pit and Hadronox's Lair (15).
- **The Nerubian Tunnels**: CPs Kith'ix's Delve, the Ruins of Azj'Aqir and the Gilded Gate.
- **Deepholm, reworked**: every plateau is walkable with ramps (6 corners wide), corridors at least 640 wide, walkable
  pockets nobody could reach are rock. South to north: the Stonecore (the cult's base), the Crimson Expanse above it
  (the Deepholm Core and Deathwing's forge), the Temple of Earth, Therazane's Throne, Masters' Gate, the way north to
  Lorthuna's Gate and the exit chamber. Red, white and purple crystals, mushrooms, rubble. New CPs Therazane's Throne,
  Masters' Gate and Lorthuna's Gate (15 gold) with creeps. The passage's end in Ny'alotha is an entrance now: the
  tomb stays (a little west), the mountains and walls that blocked it are gone, two obelisks flank the seal.
- **The Twilight's Hammer starts in Deepholm**: the camp in the Stonecore, the Deepholm Core its start CP (no more
  guards there). The rift opens when the cult holds **Lorthuna's Gate** and has researched **Ritual of the Rift** (at a
  hall; bots order it) -- no turn any more; about 13,000 walking from the base to the gate. The Twilight Citadel waits in
  the Southern Highlands, invulnerable, until **Return to the Highlands** (hold the Southern Highlands CP) hands it back
  with the pass's gate.
- **The forest line**: no trees around Mannoroth's spot; once Mannoroth is slain, the Orcish Horde can research **Fell
  the Ashenvale Line** at the Hourglass of Fate -- a gap in the middle of the line (the bot's routes open with it).
- **Scarlet Harbour**: the island's own CP (murlocs); the Crimson Cathedral stands on the island and its quest asks for
  Scarlet Harbour instead of Sholazar Basin.
- More creeps in Deepholm, the tunnels and Azjol-Nerub -- around the CPs and in open halls and dead ends.
- Fixed: the War Camp and the Dragon Hatchery of the Deepholm event stood in the Nerubian Tunnels (Deepholm's pre-0.81
  spot); the Dark Iron fallback put Thaurissan's statue back at Shadowforge's pre-0.81.1 spot (in the void).

### Tools

- `void_dungeons.py` is the CPs' source again (the Deepholm Core in it, food fields; object files keep fields others
  added; CPs keep their creation numbers).
- `gen_routes.py`: the logging trees (BZf0) are a removable group; routes regenerated (668 non-CP nodes, 24 edges behind
  rock groups).

## 0.81.1 - The void rearranged: Deepholm with hills, the Nerubian Tunnels, a north-south forest line

### Map

Terrain and placement (maintainer's sketch, 2026-12-08). One-shot tool: `tools/shattered-legacies/terrain/void_layout_0811.py`
(refuses a second run). Every dungeon moves as a whole -- terrain, pathing, doodads, preplaced units, regions and the
code's spots (gates, fallback starts, arenas, spawn points); the dungeons themselves are unchanged.

- **The void rearranged** (closer to where each place lies in the world):
  - Azjol-Nerub -> the north-west corner (beside Northrend); Shadowforge -> the top band, 3,712 east.
  - The Exodar stays in the left column (384 west); the Timbermaw Hold east of it, by the Azuremyst coast.
  - The Undercity -> the bottom band; the Deadmines -> east of the Nerubian Tunnels' corner.
  - Nazjatar -> between Outland and Argus. The Kul Tiras flagship's interior (the old design) is gone.
  - The bottom band between the Undercity and Nazjatar is left free for later.
- **Deepholm, rebuilt longer** after the maintainer's sketch (x -28416 .. -23552, y -1920 .. 11392, about 30 M
  walkable, was 19.6): the Stonecore with Deathwing's forge in the south, the Temple of Earth as the hub, four hills
  (the Crimson Expanse, Therazane's Throne, the Masters' Glade, Deathwing's Rise -- its short ramp is blocked by
  rocks players can break), the gate in the exit chamber in the far north (gate -> forge about 17,700 walking).
  Corridors are unbuildable. A **sealed passage** leads south to Ny'alotha (indirect: a walk along Deepholm's east
  side, then down the passage).
- **The Nerubian Tunnels** (N4, a "what if": Kalimdor -> the tunnels -> Azjol-Nerub -> Northrend): a long L of
  tunnels in the void's lower-left column and corner (about 29 M walkable; about 39,000 walking from the mouth to the
  far end), halls and a dead end, Nerubian ruins and webs. The mouth is in Ahn'Qiraj's west wall, **sealed**. No exit
  to Azjol-Nerub yet.
- **The seals** (`ShatteredLegacies/Terrain/Seals.cs`): seven invulnerable rocks each (Deepholm -> Ny'alotha, Ahn'Qiraj
  -> the tunnels); `Seals.Open(seal)` breaks them -- for the events, not wired yet.
- **The forest line runs north-south** now (93 invulnerable trees, from the ridge south-west of the Fountain of Blood
  to the rocks by Mannoroth; `ForestLine.cs` follows it).
- **Straight water edges** in the Scarlet sea and along Kalimdor's west coast (Azuremyst / Silvermyst); the sea west of
  the Exodar's old place is smaller.
- `AmbianceSetup`: no city sound in the flagship's old region (Nazjatar lies there).

### Bot

- The route graph is regenerated (`gen_routes.py`; 658 non-CP nodes, 19 edges behind rock groups -- the two seals
  among them, closed while their rocks stand).
- `Geography.Grid`: the dungeons' landmasses moved with them, Deepholm `Y` with its passage, the Nerubian Tunnels are
  landmass 26 (`[`).

## 0.81.0 - Terrain: Azjol-Nerub, the Deepholm labyrinth, Scarlet Harbour, the forest line

### Map

Terrain only (maintainer, 2026-12-08): no portals, no route nodes by hand, no new units. One-shot tool:
`tools/shattered-legacies/terrain/terrain_081.py` (refuses a second run).

- **Azjol-Nerub** (TODO N4, the Nerubian empire; the void south of Skywall, about 29 M units² walkable): the lower
  halls are the 24p map's Azjol-Nerub (`copy_area.py`, offset -128, -512, without its teleporter circle doodad). New
  above them, its layout inspired by "Azeroth Reinvented 2.0" (the shape only, none of its assets): the walled Upper
  City (a square plaza, three gates, Anub'arak's dais, obelisks and ice spiders), the Brood Warrens west (mushroom
  trees, webbed rocks) and the Frozen Web Caverns east (crystals, a frozen pool), the cavern around the city and three
  ways down into the lower halls. Not reachable yet (no gates); the void to Nazjatar and Outland is about 900. Spots for exits: north-west of the Brood Warrens
  (Dragonblight), north-east of the Web Caverns (Icecrown), the 24p "North Exit" (Storm Peaks).
- **Deepholm moves and becomes a labyrinth** (C9): it was a plain box north of the Deadmines (10.7 M walkable); now
  it lies in the void west of Kalimdor (x -28416 .. -24192, y -2048 .. 7552, about 19.6 M walkable): the Stonecore in
  the south (Deathwing's forge and the ritual circle, the Deepholm Core and its six guards -- moved with it), two ways
  north (Therazane's Throne east, the Crumbling Depths west), the Temple of Earth around the shattered World Pillar in
  the middle, two ways on (the Crimson Expanse west, the North Hall east), three dead ends, the exit chamber in the far
  north. The gate stands there now (`VoidDungeons.cs`; the rift under the Twilight Highlands arch is unchanged): the
  way from the gate to Deathwing is about 8,000 long, never straight. Corridors are unbuildable, the chambers are not.
  `DeepholmEvent` uses the new forge and ritual spots. The old place is void.
- **Scarlet Harbour** (N7): a crescent island off Northrend's west coast (the sea grows into the void there): a ring
  of snowy hills around a grass basin, one opening to the east, a shallow ford from it to Northrend at the Crimson
  Cathedral's height (the landing is at y about 21760; six rocks / a tree of WL's on the landing are gone). The
  cathedral stays where it is for now (it moves to the island later).
- **The forest line** (the Orcs / Tauren between two fronts): 221 invulnerable Ashenvale trees across Kalimdor south
  of Astranaar and the Fountain of Blood, from the Stonetalon foothills (x -18500) to the Orgrimmar road (x -10700)
  -- the night elves meet the Horde in the east corridor and the Old Gods in the west corridor
  (`ShatteredLegacies/Terrain/ForestLine.cs`: invulnerable at setup; `Clear()` cuts the whole line down -- for the
  event that opens it, not wired yet).

### Bot

- The route graph is regenerated (`gen_routes.py`): the forest line is a wall for it; the new Deepholm (19 area
  nodes) and the island (1) have nodes, Azjol-Nerub gets its own with its gates (`route_exceptions.txt`).
- `Geography.Grid` (`Ai/AiGeography.cs`): Deepholm's landmass `Y` moved with it, Azjol-Nerub is landmass 25 (`Z`),
  the island is Northrend's (`A`).

## 0.80.6.1 - Misplaced objects (I5)

### Map

- Shadowforge keeps one clickable Statue of Thaurissan by the Siege Foundry. Removed the duplicate full-size
  dwarf scenery there. The Deepholm gateway uses the two Twilight Highlands arches' shared center after creation.
- The four ritual smiths play the Flagellant model's looping work animation beside Deathwing.
- The living Maw replaces the Maw of Madness scenery near Grim Batol at its position, facing and scale.
  Its tentacle attacks originate there. Its quest and lore remain open under N8.

## 0.80.6 - Difficulty = the rhythm of free tech; tax convoy pings

### Map

- **Imperial Tax** (0.80.4 playtest as Stormwind, alliance kept: no convoy seen): the first convoy leaves the moment
  the Thandol Span opens at 20:00 (it waited for the next 4-turn mark -- 24:00 when the turn came first), the next
  ones every 4 turns. The convoy is pinged in gold at Stormwind when it leaves and on its first horse every 20 s while
  it is out; the ambush stays pinged in red.

### Bot

- **Difficulty (maintainer)**: the levels change only the rhythm of the free tech. Every level keeps the gold (about
  -50 per minute, the old Recruit) and free heroes and revives (0.80.5 made heroes / revives paid on the easy levels);
  combat upgrades +1 every 10 / 15 / 20 / 25 / 30 min, researches from 2 + 1/2 min + 1/CP (Warlord) down to one per
  8 min (Recruit). The announcement after the vote says so.
- A bot's gold no longer goes below 0 through the penalty (0.43.1 let it; a suspect in the 0.80.5 crash on the
  easiest level -- the cause is not confirmed).

## 0.80.5 - Food cap and bot difficulty (TODO C4); Great Alliance and fallback fixes

### Map

- **Food cap from control points, for everyone (C4)** (`Rules/FoodCap.cs`): WC3's food ceiling = 50 + 5 per CP held,
  at most the faction's food maximum; set every 2 s. Food buildings (and the CPs' +3) still provide the food, up to
  that cap. The scoreboard gets a food column (farm icon; [SL] `FactionMultiboard.FoodCap`, `RefreshFactionRows`).
- **Heroes cost no food** (C4): `ufoo` = 0 on every hero in the map data (148 files); every CP's tooltip names the food
  cap rule (181 files). New `tools/shattered-legacies/content/food_rules.py [--check]` -- re-run it after generators
  that write heroes or CPs.
- **Scarlet Crusade -> Gilneas** (playtest: Lordaeron became the Crusade, lost Tyr's Hand too, never fell back): the
  Crusade gets the Gilneas fallback with Lordaeron's trigger (Tyr's Hand, Capital Palace, Stratholme Castle lost);
  Hourglass decision `RZdL` / condition `RZcL` (`gen_hourglass.py`).
- **Twilight's Hammer -> Dragonmaw** (playtest: lost everything, never fell back): "lost" needs an HQ held once, and a
  cult that never took Grim Batol had none. The HQs are now Grim Batol and the hall it arrives with (Great Hall /
  Stronghold / Fortress); "Cho'gall dead" is now "no living Cho'gall" (also never trained).
- **Imperial Tax** (playtest: no convoy seen): the receiver is Lordaeron's player also as the Scarlet Crusade or
  Gilneas (the Crusade ended the tax before); the chest and the next convoy are on the scoreboard; `-taxconvoy` (debug
  builds) sends a test convoy at once. Note: with three bot southern kingdoms the alliance breaks at about 1:05 by
  design -- then there is no tax at all (TODO "Next round").

### Bot

- **Bot difficulty (C4)**: the strength vote is now a difficulty vote (`AiDifficulty`, was `AiGoldVote`). The old
  easiest level is the hardest (Warlord); Commander, Veteran (default), Soldier and Recruit below it. Each level sets
  the gold per production turn, when the free weapon / armor upgrades come, the free unit / ability research pace
  (and the misc researches), and whether heroes and revives are free. The dialog shows the short names; one
  announcement lists what the bots get. The dump header shows `difficulty=`.
- Free combat upgrades only raise a level (they no longer set it back every pass).
- **Recall** (playtest: Dalaran's troops teleported to Ironforge during the truce): allied bots help only within the
  same team.
- The unit budget's upper bound is the player's real food ceiling (was the faction's food maximum).

## 0.80.4 - The Great Alliance (TODO C1); bugs B1-B4

### Map

- **The Great Alliance from the start (C1)**, on both of Lordaeron's paths (`Events/GreatAlliance.cs`,
  `GreatAllianceVote.cs`, `GreatAllianceTruce.cs`, `ThandolBridge.cs`):
  - At 1 s the North (Lordaeron, Dalaran, Quel'thalas) and the South (Stormwind, Ironforge, Kul Tiras) become one team,
    "Great Alliance", with shared vision. A faction that would join the North / South Alliance while it stands
    (Gilneas) joins it (`ChangeTeam.JoinOrAlone`).
  - **Leaving**: a new research on the Hourglass of Fate, "Leave the Great Alliance" (`RZa1`, button 3/0, 5 s, free;
    `gen_hourglass.py`), shown only to the southern kingdoms still in it on their start faction. Every vote is
    announced; the alliance breaks once all of them have voted (none left = it stands). Bots vote at once, so one
    human southern player keeps it together.
  - **Thandol Span**: closed until 20:00, then open while the alliance stands (WL's rocks would go at turn 30).
  - **The break**: the members go back to the North / South Alliance (their faction's traditional team; anyone else
    to the North -- a conquered vassal follows its master on the conquest's next check). Truce: 15 min, at least
    until 20:00, for a break before 30:00; 10 min from 30:00 on. The sides stay allied without shared vision (also
    for a player who joins a side during the truce), the span is sealed by invulnerable stones at WL's rock spots
    (units on it are put down at their side's end), a "Truce" timer bar runs at the top.
  - **After the truce**: North and South are at war, the stones go, a lore announcement (default text; final: open).
  - The Arthas / Garithos dialog no longer starts the tax ("Prince Arthas Menethil (Standard)").
- **The Imperial Tax reworked (C1)** (`GreatAllianceTaxation.cs`): runs while the Great Alliance stands, on both paths.
  - Three Pack Horses owned by Stormwind (the sender, allied to Lordaeron) instead of one convoy unit owned by
    Lordaeron; each surviving horse delivers its third, a convoy that loses all three drops the 250-gold Tax Coin.
    Horses are kept on their way even if given other orders.
  - The first convoy leaves once the Thandol Span is open (the chest fills from the start), then every 4 turns.
  - The Defias ambush (I10): pinged in red, announced, and visible to every player while its convoy is out.
  - The tax ends when the alliance breaks (the chest goes back to its payers, horses on the way to Stormwind), when
    Stormwind falls (announcement: the north waives the tax for Ironforge and Kul Tiras, who stay in the alliance) or
    when Lordaeron is no longer Lordaeron.
- **B1 -- the tax convoy is visible**: the Imperial Tax Convoy (`nZg0`) used `units\creeps\PackHorse\PackHorse.mdl`,
  which does not exist; it now uses WC3's Pack Horse, `units\critters\PackHorse\PackHorse.mdl` (stock `hrdh`).
- **B4 -- Guardian's Abjuration can be cast**: the Book of Medivh (`I006`) carried it as a second active ability beside
  its spell book, and WC3 lets an item use only one. It is now the second spell inside the spell book `A0BT` (spell
  list `A00J,AGAB`, 2 spells), off the item; `AGAB` is a unit ability at button 3/0 (hotkey R) -- WL map data,
  `docs/WARCRAFT_LEGACIES_UPSTREAM.md`.

### Bot

- Bots in the South vote to leave the Great Alliance at once (free order at their Hourglass).
- Gate "thandol" follows the Thandol Span rocks both ways (the truce puts rocks back; the route graph's rock edges
  already did, `AiRouteLive.CheckRocks`).
- **B2 -- no free quest researches, no free research before its requirements**: `SetPlayerTechResearched` skips WC3's
  requirement check, so the tech pools handed out e.g. Felsteel Refining (needs the Great Forge destroyed) and
  Escape to Theramore.
  - Removed from `AiUpgrades` (a quest sets, asks for or gates them): Activate the Blackrock Clan, The Dark Portal,
    Felsteel Refining, Blood Runes (Fel Horde), Mass Bloodlust (Frostwolf), Ogre Magi and Shadowpriest Adept Training
    (Warsong), Escape to Theramore, Hard Crystal Constructs (Dalaran), Gryphon Superior Breed (Ironforge), Arathorian
    Legacy (Lordaeron), Cursed Flesh (Black Empire); and the entries the pool skipped anyway because they are event
    researches or never granted (Deeprun Tram, both Northrend Expeditions, Flight Path, Build Orgrimmar, Fireland
    Invasion, The Scarlet Crusade, Plague of Undeath). The event researches stay: WC3 checks their requirements.
  - A pool step / misc tech is granted only when the requirements of its level (and the levels below) are met --
    `AiTech.RequirementsMet` with the new generated table `AiUpgradeReqs.g.cs`. A blocked step does not use up an
    unlocked step; it comes on a later pass. Casters' Adept / Master Training now wait for their Keep / Castle.
  - Flight (`MiscAll`) is an objective of the Scourge's quest "Sapphiron": a free Flight blocked the quest for good (no
    "research finished" event, and it cannot be researched again). The Scourge bot no longer gets it for free
    (`AiUpgrades.NeverGrantTo`) but researches it at a Graveyard as an event research (after turn 6, its
    requirement). Other bots still get Flight free, now after turn 6. A blocked misc tech no longer holds up the next.
  - New `tools/shattered-legacies/ai/gen_upgrade_reqs.py [--check]`: writes the requirement table and fails on a list
    entry that a quest sets, asks for or gates.
- **B3 -- recall destinations**: only unique, named buildings -- every capital the bot owns (Stratholme, Feathermoon
  ..., no longer only the essential ones) and its faction's registered headquarters, never a type a worker builds or
  a building upgrades into; the "biggest town hall" fallback is gone. No such building = no recall (Dragonmaw, the
  Twilight's Hammer before Grim Batol, the Dark Iron without the Throne of Thaurissan, Zandalari without Dazar'alor).
- Docs: `docs/TODO.md` (B1-B4, C1 and I10 removed, their checks under "Check now"; I17 Astral Walk's missing `R09S`),
  `docs/FEATURES.md` "The Great Alliance", `docs/DESIGN.md` 7 marked as replaced by it.

## 0.80.3 - TODO round: bugs, concepts, tools (no code change)

- **`docs/TODO.md` rewritten from the discussion of 2026-12-06**: items with IDs in five categories -- bugs with a
  cause found (B1-B4: the invisible tax convoy, free quest researches for bots, the recall's destinations, the Book of
  Medivh's third ability), bugs to investigate (I1-I16), concepts mostly complete (C1-C11: Thandol Bridge and the
  Great Alliance, the Forsaken split, the Deadmines, food cap and difficulty, the Book of Medivh, hovering flyers, the
  bots' building order, Argus, Twilight's Hammer in Deepholm, the winner announcement, Dalaran), concepts that need
  more thought (N1-N16) and tools (T1 hero skill scan, T2 game statistics over time).
- The win rule and the Ethereal quests of the old TODO are replaced by C10 and N13.
- `docs/history/TODO-archive.md`: the 16 items decided in the discussion are removed.

## 0.80.2 - Docs restructured (no code change)

- **One context file** for AI agents at the root, `AGENTS.md` (+ `CLAUDE.md` pointing to it): the project, which file
  answers which question, the folder map, code rules, checks, generators, how we work, releasing. It replaces
  `Ai/AI_AGENTS_CONTEXT.md` and `ShatteredLegacies/AI_AGENTS_CONTEXT.md`.
- **One `CHANGELOG.md`** (this file, Map / Bot parts) and **one `docs/TODO.md`** (open work and checks only). The old
  changelogs and the old TODO sections (playtest lists, phase plans) are in `docs/history/` -- the TODO archive still
  has open items for the next review.
- **`docs/LESSONS.md`**: every hard-learned fact of both context files in one place, with "Rules at a glance".
- **`docs/TESTING.md`**: build, every chat command (also `-trace`, `-recall`, `-testkit`), the test kits, the playtest
  protocol, what to send after a game, the freeze procedure, the developer checks.
- **`docs/FEATURES.md`**: the fork's layers, folder map, building blocks, timelines (was `Timelines/TIMELINES.md`) and
  void dungeons (was `Timelines/VOID_DUNGEONS.md`). **`docs/DESIGN.md`**: the scenario concepts, the map brainstorm, the
  bot concepts and the construction design (were `SCENARIO_CONCEPTS.md`, `CONCEPTS.md`, `BUILDING_DESIGN.md`).
- **`docs/WARCRAFT_LEGACIES_UPSTREAM.md`** (was `UPSTREAM.md`): links to the original project, every change to WL's
  code and map data (moved from the fork's README) and the WL 5.x ledger. `docs/LOCALIZATION.md` moved.
- The bot keeps its own docs in `Ai/` (`README.md` with the class table and key mechanisms, `WORKAROUNDS.md`), so a pull
  request to WL carries them. Generated files stay where their generators write them.
- Deleted: `Timelines/timeline-overview.drawio` and its generator `timelines/timeline_overview_gen.py` (outdated);
  `PLAYTEST-0.69.md` moved to `docs/history/`. Code comments point to the new files (comments only).

## 0.80.1 - Hero skills without refused learn calls; no effects with an empty model

### Map

- **"model creation failed - " with an empty path** (War3Log, 50-100 a minute in fights): Energy Wave's target mark
  (Legion and Fel Horde register it as `""`), the Legion's fel hounds and the Draenei's summons (no effect set) created
  a special effect with no model. WL's `HealingWavePlus.cs`, `SummonUnits.cs` and `SummonUnitsTarget.cs` skip an empty
  model (`[SL]`, `docs/WARCRAFT_LEGACIES_UPSTREAM.md`).

### Bot

- **`AiHeroSkills.Learnable`**: a learned skill at its last level, or one the hero is too young for (required level +
  level skip, read from the unit's ability), is no longer picked. Before, an ultimate at its last level was the
  lowest-level skill, so every later level-up called `SelectHeroSkill` on it first (refused by WC3) and wrote a bogus
  `op=learn ... to-level=N` checkpoint; the attribute bonus is checked the same way. `NeverLearn` (Wise Council)
  stays until the `-testkit council` result is in.
- `FREEZE_DIAGNOSTICS.md`: a quieter Proton log (`DXVK_LOG_LEVEL=none VKD3D_DEBUG=none`; the log grew past 1 GB).

## 0.80.0 - Every slot has its fallback: new factions, void dungeons, events, the freeze found

One release for the development builds 0.80.0 - 0.91.4 (2026-11-26 to 2026-12-06; the git history squashes them into
one commit, tag `v0.80.0`). Code comments, playtest notes and `tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md` still
name those build numbers (0.84, 0.89.3, 0.90.2, 0.91.3 ...): they all belong to this release. The fallback map as it
stands: `docs/FEATURES.md`, "Timelines" 0.

### Map

The freeze (single player, 45-55 min)
- **WC3's engine looped on Wise Council** (`A033`, a 4-level hero skill on the 1-level item ability `AImr`) of The Dark
  Prophet (`OZxj`, Zandalari) until the main thread's stack overflowed -- read from the dead stack of a frozen game
  (`tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md`). Bots no longer learn Wise Council. `-testkit council` spawns
  The Dark Prophet and Lady Vashj at level 10 to learn it by hand: if that freezes too, `A033` / `A0OF` need a non-item
  base. Lessons: `docs/LESSONS.md`, "Engine freezes".
- **Engine crash and deadlock vectors removed on the way**: `BlzSetUnitSkin` on 8x8 structures replaced by unit
  replacement (Frozen Throne, Kel'Thuzad's lich quest), Vengeance's skin swap out of the damage event, no
  `SetUnitPathing` on locust tentacles or on gates (WL's `Gate.cs` is upstream's again), waygate exits outside the
  teleport zone and waygates switched off before removal, self-destroying triggers and `RemoveUnit` deferred out of
  death / train / skill / revivable / buff-dispose events (`UnitExtensions.SafeDestroyTrigger`), timers paused before
  `DestroyTimer`, guards in `UnstableEvolution`, `GlobalDummyCaster`, `ChainManaBurn`, `SiphoningRitualSpell`,
  `SpellConductionTrait`, `LegendaryHero` (use after dispose).
- **Map data that broke the engine**: Deathwing's Searing Breath (`AZwf`) with a 0-s interval on levels 2-3, swapped
  `Amls` buff slots (`AZx8`, `AZn6`), zero cast / duration / impale / mana-flare fields on levels the base does not
  have, a summon of a nonexistent unit (`ZBRD`), zero attack cooldowns and missile speeds -- about 40 objects.
  `content/check_ability_levels.py` (run by `check_json.py`) checks every ability against WC3's stock data.

Factions -- every slot has its fallback now (most are conquered, not defeated: they serve whoever holds their seat)
- **Dragonmaw Clan** (24p import): Twilight's fallback at Dragonmaw Port -- Grim Batol lost and Cho'gall dead.
- **Zandalari Empire** (24p trolls, King Rastakhan, Zul, The Dark Prophet): the Orcish Horde's fallback at Zuldazar;
  quests for the Amani, Drakkari, Sandfury and Zul'Gurub, then "The Empire Reborn".
- **Knights of the Ebon Blade**: the Scourge's, a hero-only faction (Thassarian, Koltira, Nazgrim, Thoras Trollbane)
  around Acherus, which flies once all four reach level 10 ("The Ebon Hold Rises").
- **Draenei**: the Legion's, conquerable at the Exodar's bridge; the Exodar is a ship that flies to 16 landing spots
  ("Set Course"); "The Survivors of Shattrath" -> Maraad.
- **Naga of Nazjatar** (24p import, Lady Naz'jar, Queen Azshara, Atoph): the Sentinels'.
- **Defias Brotherhood**: Stormwind's, in the Deadmines; Pillage on every unit, Ratsbon and Clessington, "The
  Stonemasons' Due" -> Edwin VanCleef; the Deadmines Arena (a pit champion who grows with every death).
- **Centaur Khans**: the Tauren's; five khans and camps, levy every turn, Gale Winds on the Shaman, the Blood Feast.
- **Harpies of Stonetalon**: the Black Empire's; the caged Broodmother is the seat, scavengers feed her and she lays
  eggs (capped at 60 food).
- **Dark Iron of Shadowforge**: Ironforge's, the 24p's Dark Iron troops, the Throne Room as seat, Gatebreaker,
  Mercenary Charter, the Shadowforge Black Market.
- **Furbolgs**: the Druids', in Timbermaw Hold with Nafien, Xavius and the Claw of Ursoc.
- **Ethereals**: the Fel Horde's, at Aeris Landing near Oshu'gun, with crystal caravans to Halaa and Shattrath.
- **Gilneas** is Lordaeron's (conquerable at Gilneas City), **Skywall** Ahn'Qiraj's, **Sunfury** conquerable at
  Netherstorm, **Kezan** joins its conqueror when its CP falls. No second fallbacks.
- **Twilight's Hammer is a start faction on P20** (the Twilight Citadel in the Southern Highlands, Grim Batol by its CP,
  "The Old Pact" with the Dragonmaw).
- Helpers: `Core/Conquest` (seats), `Core/LastConqueror`, `Core/Effects/TurnLevy`, `HeroRevival`, `CaptureSeat`.

Void dungeons (`docs/FEATURES.md`, "Void dungeons")
- The 24p Undercity, Nazjatar, Shadowforge (Blackrock Depths + Molten Core) and the Deadmines are copied into the map's
  void (`terrain/copy_area.py`), each a WL instance with its own CPs; their gates stay shut until their fallback
  arrives. Timbermaw Hold and the Exodar's interior live there too. Creep camps guard the CPs a fallback does not get.

Events and quests
- Theramore conquerable (Jaina becomes a dreadlord under an evil holder), Kalecgos from "The Nexus", Benediction from
  Majordomo, mini-bosses with artifacts, the Kalimdor <-> Northrend crossing (70 % of Kalimdor's CPs), the plague goes
  south (Amnennar, plague boars, zombie plague), "Alexstrasza's Chains", elite choices on the Hourglass (one of two
  elite units per faction from turn 10), Garithos' campaign, Great Alliance taxation, Amnennar's ascension, Deepholm
  and the Maw of Madness, Kezan trade and slave camps reworked, food caps for every spawner camp.
- Rules: the zero-CP defeat rule is gone (`Rules/EliminationRule`, WL's `PlayerElimination.cs` hook); conquest
  without "undefeatable" flags.

Tools, startup, docs
- `import_24p.py` (sets DRAGONMAW, ZANDALAR, NAZJATAR, TWILIGHT, Dark Iron; repairs the 24p's broken id lists),
  `minor_factions.py`, `ebon_blade.py`, `dark_iron.py`, `content_088.py`, `void_dungeons.py`, `dungeon_content.py`,
  `copy_area.py`, `exodar_move.py`; `check_json.py` fails on unknown ids in ability / training / build lists.
- Multiplayer dropped to the score screen at the start in one development build; fixed, cause not isolated (lesson in
  `docs/LESSONS.md`). Map startup: CSharp.lua delegate collisions fixed (`startup_check.lua`).
- `-testkit council`; logs in `CustomMapData\ShatteredLegacies\`; the docs brought to 0.80.0.
- Model files (Git LFS): `git lfs pull` after checking out.

### Bot

The freeze (single player, 45-55 min; playtest of the fix still running)
- **Cause found in the dead main thread** (`tools/shattered-legacies/ai/freeze_stackdump.py`, three runs on the frozen
  game): WC3's main thread died of a native stack overflow -- 3706 nested rounds of one engine tech check
  (`DepCheckAlias`) on Wise Council (`A033`, a 4-level hero skill on the 1-level item ability `AImr`) of The Dark
  Prophet (`OZxj`, Zandalari). Most likely trigger: a bot learning it (`AiHeroSkills` gives each point to the lowest
  skill; Wise Council goes to level 2 at hero level 5). Why only this skill and hero is still open.
- **`AiHeroSkills.NeverLearn`**: bots never learn Wise Council (`A033`, and `A0OF` with the same data); they never cast
  it anyway (`spell_rules.txt`: skip). Every skill choice writes a checkpoint under `-trace freeze`
  (`op=learn hero=... skill=... to-level=...`).
- What the hunt ruled out on the way: Lua callback chains (`ReentryGuard.lua` stayed at `armed`), deadlocks and endless
  loops (Proton: the main thread is a zombie, the others sleep). Read `FREEZE_DIAGNOSTICS.md` before the next hunt.

Behaviour
- **New factions on bot slots**: heroes, HQs (the emergency teleport's anchor) and production / build data for the Ebon
  Blade (Acherus), the Dragonmaw Clan, the Zandalari Empire, the naga of Nazjatar (temples), the Defias, the Centaur
  Khans, the Harpies (Harpy Roost, nests), the Dark Iron (Throne of Thaurissan), the Furbolgs (Shrine of Ursoc) and
  Twilight's Hammer on P20 (Twilight Citadel). Factions without production (Defias, Centaur, Furbolgs) get units by
  code (`gen_ai_data.py`, `gen_build_data.py`, `SlBotSetup`).
- **Routes**: the Undercity, the void dungeons (Nazjatar, Shadowforge, the Deadmines; their 11 CPs are nodes with
  walking edges inside) and Timbermaw Hold are in the graph; their gates are portal edges once they stand open. A late
  ferry Kul Tiras <-> Kezan from turn 30 (`PortalLink.FromTurn`), the Exodar's ship as a live waygate wherever it lands,
  an event-gated ferry Azshara Coast <-> Northrend; more nodes and edges (`gen_routes.py`, `Ai/ROUTES.md` regenerated).
  `AiApi.Landmass(x, y)` for the fork's Kalimdor crossing.
- **Ferries, Argus and the Dark Portal work again**: the 30-s portal rebuild died at Dalaran's first Way Gate (WL 5's
  `Waygate.IsOperational` compiled without its null check) and skipped every ferry, the Legion teleporter and the Dark
  Portal for the rest of the game (since 0.73.0). Fixed in `Waygate.cs`; `AiPortals.AddStatic` runs each part on its
  own. The Legion bot must take the Argus CPs and finish its Burning Citadel before its Argus quest opens the
  teleporters to Northrend and Alterac.
- **Heroes that are no legends are revived** (`AiAltars` counts every hero the player owns; Sylvanas' three forms are
  one hero, `AiApi.RegisterHeroFamily`). Before, the fork's heroes were ordered again and again and never revived.
- **Gates** (`AiBotGates`): every WL gate a bot owns stands open, by events (enters the map, changes owner, closed by a
  morph, upgrade finished) plus a 60-s sweep; a refused order is retried after 15 s, the morph gets 0.5 s before
  anything else touches the gate. A player's gates are his. Replaces `AiGates` watching and `KeepBotGatesOpen`.
- **Recall** (emergency HQ teleport, `AiRecall`): at most 24 own units (heroes first, also while attacking) plus 24 idle
  units of allied bots, set down by a flood fill on the HQ's cliff level -- never on a hill they cannot leave.
- Builder: farms first, no food floor, no shipyards for bots. `-botbreak` pauses every bot task (the map runs on
  without bot logic). Spell rules for the new kits (Nafien's totem and charge cast, Acherus' flight skipped).

Diagnostics
- **`AiDiag`** holds all freeze / error diagnostics: `Safe`, the first TICK ERROR of every task (dump section ERRORS,
  heartbeat `tick-errors=`), the heartbeat (every 2 s: turn, last system error, recall, gates, plague, turning point, a
  16-slot ring of recent tasks, hero and L2+ unit casts), checkpoints, `-trace boundary|turn|freeze|all|off`.
  `-autodump` switches on the light `-trace freeze` (turns, hero / L2+ casts, recalls, gate opens, hero and structure
  deaths, skill choices). `AiFreezeWatch` and `AiNativeTrace` are gone.
- **`ReentryGuard.lua`** (`src/Warcraft.Cartographer/Lua/`, injected into `war3map.lua`; `SL_REENTRY_GUARD=0` omits
  it): engine <-> Lua callback nesting, `WLAI_reentry.txt` from depth 6 with the C# handlers' callers, a safety cut at
  depth 24. Checks: `reentry_guard_check.lua`, `reentry_scan.py`.
- **`freeze_stackdump.py`** (run with sudo while the frozen game is still open): reads the dead main thread's stack
  under Proton and names the repeating engine functions, the objects (RTTI classes, object ids) and strings.
  Self-test `freeze_stackdump_check.py`.
- All files go to `CustomMapData\ShatteredLegacies\` (`AiApi.SetLogFolder`); `dump_summary.py` reads ERRORS, peak task
  work and the last heartbeats.

Performance and engine safety
- Portal discovery spread over four scheduler slots (the old graph stays live meanwhile); route trees reused across
  ticks with live access checks and invalidated only on real changes (ferry-pier CP captures); hero visits spread per
  bot; scheduler backlog draining bounded; portal regions moved and disposed instead of leaked; refinery and oil
  lookups cached; route / scheduler spikes of the late game removed.
- `AiRitual` pauses timers before destroying them; loop guard in `AiRoutes.FirstHop`; `AiArmy.IsInAttackGroup` index
  fixed (`pid + 24 x theatre`).

Structure (no behaviour change)
- **The fork's repeating timers run in the scheduler** (`AiApi.Every`, `AiRepeat.Stop()`): 46 of 47; each is named in
  the heartbeat, the LOAD table and `AiDiag.Safe`.
- **Deleted**: the hand-written CP graph, invasion waves (`AiWaveRunner`), goals, doctrine steps, the old frontier
  picker, graph merge, gate removal, `-route`, `-orders`, `-ship`, dump sections WAVES / EDGES.
  `AiRoutes.Pick` is the only target picker.
- **Split**: `AiSystem.cs` -> `SimpleBot` + `AiCombat`, `AiProduction`, `AiWaveTasks`, `AiQuestAutoComplete`,
  `AiGeography`, `AiState`, `AiSetup` (the version: `AiSetup.Build`); `AiRoutes.cs` -> + `AiRouteLive`,
  `AiRouteChains`; `AiDebug.cs` -> + `AiDump`.
- Startup: locked elite choices in a named type and the vassal passed to the seat-holder callback (CSharp.lua
  delegate collisions stopped the map at load); turn countdown and two turn errors (round 1 Eternal Palace, round 10
  elite choice) fixed. Checks: `startup_check.lua`, `delegate_source_check.py`, `check_ability_levels.py`.
