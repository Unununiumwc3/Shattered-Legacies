# Content of the 24p map we do not have

Made on 2026-12-23 from the map data, not by hand: `mapdata/WarcraftLegacies24p` (1967 unit types) against
`mapdata/WarcraftLegacies` (2216). What to do with it is in `docs/DESIGN.md`, "Timelines" 19.

**Never compare ids alone.** 1476 ids exist in both maps, but 360 of them have another name and 305 another model there:
the same id is often another unit. This list therefore compares name, base unit and model.

- **In the list**: heroes and units whose name our map does not have, plus the buildings that belong to a planned set.
  Units that Warcraft Legacies only renamed (same id, same base, same model) are left out.
- **Id here**: `free`, or the unit that uses the id in our map. Imports get a new `?Z??` id, so a taken id is no
  problem -- it only means: do not look the unit up by its 24p id.
- **Model**: `stock` = in the game, `yes` = one of our units already uses it, `import` = has to be copied (LFS).
- **Limit** is the number in the 24p tooltip; `-` = none named. HP and damage are raw base values (heroes: `-`).
- An empty field in the data means the stock value of the base unit; it is shown as `-`.
- A 24p unit whose id **and** name we have is not in this list at all (for example Pegasus Knight, Veteran Footman): see the marks
  [HAVE] in `docs/24P_CONCEPTS.md`.
- Import with `tools/shattered-legacies/content/import_24p.py` (read `tools/shattered-legacies/content/README.md` first).
- The repository `AzerothWarsLR/WarcraftLegacies24p` holds the old JASS code, not this data. It is only needed for spell
  and event code (for example the Herald of Ny'alotha).

**Compared with ours** (2026-12-23, checked again 2026-12-28; abilities, base, model and HP side by side, then read by hand):
- **same** (24): Warcraft Legacies or we already have it under another name or with a newer model. Do not import.
- **similar** (24): the same job as one of ours. Only worth it as a hero with a name or for a short-lived faction.
- **new** (61): nothing like it in our map. What to do with these: `docs/DESIGN.md`, "Timelines" 19.12.

Worth knowing:
- **Order Inquisitor `h092`** is the limited Lordaeron unit we lack (4 at most, "Order of Ember"; Holy Light, Divine
  Shield, Consecrated Strikes, War Plating; needs research `R06U`). **Captain Falric `h012`** is missing too.
- **Chaos Blademaster**: 24p `o005` (925 HP) and our `o06R` (1275 HP) are the same idea -- keep ours.
- `h09J`, `h09I`, `h0A3`, `h09H`, `h09X`, `n07N`, `n006` are other units in our map.

| Set | 24p id | Name | Kind | HP | Damage | Limit | Id here | Model | Compared with ours |
|---|---|---|---|---|---|---|---|---|---|
| Scarlet Crusade | `n07N` | Airship | unit | 875 | 15 | - | taken by Pavilion | import | similar: Gunship `n06N` |
| Scarlet Crusade | `h08J` | Arbalest | unit | 750 | 41 | - | free | import | similar: Longbowman `h09P` |
| Scarlet Crusade | `h09J` | Crossbowman | unit | 630 | 21 | - | taken by Grenadier | import | new |
| Scarlet Crusade | `h05W` | Grand Inquisitor Isilien | unit | 995 | 26 | - | free | import | new |
| Scarlet Crusade | `h096` | Light Cavalry | unit | 650 | - | - | free | import | similar: Cavalier `h08L` |
| Scarlet Crusade | `h08M` | Man-at-arms | unit | 625 | 14 | - | free | import | similar: Crusader `h08I` |
| Scarlet Crusade | `h09X` | Mounted Archer | unit | 950 | 21 | 12 | taken by Shipyard | import | new |
| Scarlet Crusade | `h09H` | Scarlet Champion Herod | unit | 1600 | 48 | - | taken by Walker | import | new |
| Scarlet Crusade | `h080` | Altar of Harvest | building | - | - | - | free | import | building |
| Scarlet Crusade | `h083` | Church | building | - | - | - | free | import | building |
| Scarlet Crusade | `h097` | Guard Post | building | 1000 | - | - | free | import | building |
| Scarlet Crusade | `h09N` | Palisade Fort | building | 1800 | - | - | free | import | building |
| Scarlet Crusade | `h09M` | Training Camp | building | - | - | - | free | import | building |
| Argent Dawn | `H09Z` | Supreme Commander (Tirion Fordring) | hero | - | - | - | free | import | new |
| Argent Dawn | `h09I` | Halbardier | unit | 825 | 27 | - | taken by Personal Tank | import | new |
| Argent Dawn | `h0A3` | Lancer | unit | 995 | 31 | - | taken by Blacksmith | import | similar: Protector `h04E` |
| Lordaeron | `h012` | Captain Falric | unit | 1200 | 20 | - | free | stock | similar: Admiral Guard `h0A1` |
| Lordaeron | `h092` | Order Inquisitor | unit | 1150 | - | 4 | free | import | new |
| Garithos | `E00O` | High Commander (Michael Goodchilde) | hero | - | - | - | free | import | new |
| Garithos | `h009` | Dark Knight | unit | 1475 | 43 | 6 | free | import | similar: Death Knight `h00H` |
| Forsaken | `Uvar` | Arch Dreadlord | hero | - | - | - | free | stock | new |
| Forsaken | `E01O` | Champion of the Uncrowned (Lilian Voss) | hero | - | - | - | free | import | new |
| Forsaken | `H049` | Ranger-Lord (Nathanos Marris) | hero | - | - | - | free | import | similar: Ranger-General `Hvwd` |
| Forsaken | `u01U` | Cultist of the Damned | unit | 100 | - | - | taken by Control Point Defender | stock | **same**: Acolyte `uaco` |
| Scourge | `e013` | Naxxramas | unit | 6000 | 60 | - | free | stock | **same**: Scourge Necropolis `uZa0` (but this one flies) |
| Nexus | `H04A` | Lord of the Nexus (Jaina Proudmoore) | hero | - | - | - | free | import | new |
| Nexus | `U027` | Steward of Magic (Kalecgos) | hero | - | - | - | free | yes | **same**: Kalecgos `UZn0` |
| Nexus | `H04K` | The Dragonheart (Rhonin) | hero | - | - | - | free | yes | new |
| Nexus | `n0A4` | Blue Dragonspawn | unit | 1400 | 60 | - | free | stock | **same**: Twilight Dragonspawn `nZw2` |
| Nexus | `n0A1` | Crystal Lord | unit | 1800 | 60 | - | free | import | similar: Doom Lord `n04O` |
| Nexus | `u025` | Elementalist | unit | 1125 | 35 | 12 | free | import | new |
| Nexus | `n09T` | Judicator | unit | 1450 | 37 | 6 | free | import | new |
| Nexus | `h09C` | Whelp | unit | 200 | - | - | free | import | new |
| Nexus | `h099` | Zealot | unit | 1150 | 21 | - | free | import | similar: Dreadguard `hZf9` |
| Nexus | `h09B` | Blue Dragon Roost | building | - | - | - | free | stock | building |
| Nexus | `h09A` | Draconian Spire | building | - | - | - | free | yes | building |
| Illidari | `E015` | Champion of the Illidari (Altruis the Sufferer) | hero | - | - | - | free | import | new |
| Illidari | `h08W` | Demon Hunter | unit | 1115 | 35 | 6 | free | stock | new |
| Illidari | `e00S` | Glaive Warrior | unit | 770 | 23 | - | free | import | new |
| Illidari | `n08H` | Illidari Proving Grounds | building | - | - | - | free | import | building |
| Fel Horde | `O01Q` | Dragonmaw Chieftain (Nek'rosh Skullcrusher) | hero | - | - | - | free | yes | **same**: Nek'rosh `OZmg` |
| Fel Horde | `O00Y` | Dragonmaw Chieftain (Zuluhed The Whacked) | hero | - | - | - | free | yes | **same**: Zuluhed `OZmh` |
| Fel Horde | `E01G` | Gronn Overlord (Gruul) | hero | - | - | - | free | import | new |
| Fel Horde | `nbdm` | Blackrock Dragonkin | unit | 1000 | 26 | - | free | stock | new |
| Fel Horde | `nbwm` | Nefarian | unit | 1500 | 122 | - | free | stock | new |
| Fel Horde | `n08A` | Neltharaku | unit | 1000 | 42 | - | taken by Foundry | stock | similar: Nether Drake `n070`, but a named hero with six spells |
| Fel Horde | `n0D3` | Ogron | unit | 2550 | 80 | - | free | import | new |
| Fel Horde | `n08C` | Voidcrusher | unit | 975 | 43 | - | free | stock | **same**: Voidlord `n088` |
| Fel Horde | `n064` | War Master Voone | unit | 1000 | 26 | - | taken by Grove of the Ancients | stock | new |
| Fel Horde | `ogrk` | Warbringer | unit | 875 | 35 | 12 | free | stock | similar: Fel Raider `nchr` |
| Orcs / Tauren | `O05O` | Ragefire Warlock (Jergosh the Invoker) | hero | - | - | - | free | import | new |
| Orcs / Tauren | `Osam` | Veteran of the Horde (Eitrigg) | hero | - | - | - | free | stock | new |
| Orcs / Tauren | `o060` | Annihilan Guard | unit | 1655 | 38 | - | free | stock | similar: Pit Fiend `o015` |
| Orcs / Tauren | `h00C` | Drek'Thar | unit | 850 | 30 | - | free | stock | similar: Far Seer `o00A` |
| Orcs / Tauren | `n0CN` | Foreman Glibbs | unit | 1050 | 41 | - | free | stock | new |
| Orcs / Tauren | `nckb` | Kodo War Beast | unit | 1200 | 25 | - | free | stock | similar: Chaos Kodo Beast `o06Q` |
| Orcs / Tauren | `o01R` | Nazgrel | unit | 1250 | 49 | - | free | stock | new |
| Orcs / Tauren | `o021` | Ravager | unit | 1005 | 50 | 12 | free | import | new |
| Orcs / Tauren | `n0DH` | Wanderer | unit | 1155 | 55 | 4 | free | import | new |
| Orcs / Tauren | `e01L` | War Station | unit | 2100 | 57 | - | taken by Gryphon Marksman | import | new |
| Orcs / Tauren | `n03R` | Warsong Blood-Rider | unit | 1150 | 37 | 6 | taken by Dalaran Shield Level 2 | stock | new |
| Night Elves | `E001` | Archdruid of Darnassus (Fandral Staghelm) | hero | - | - | - | free | stock | new |
| Night Elves | `E00K` | Archdruid of Darnassus (Fandral Staghelm) | hero | - | - | - | free | stock | new |
| Night Elves | `O02E` | Guard Captain (Jarod Shadowsong) | hero | - | - | - | free | import | new |
| Night Elves | `e00X` | Elemental Guardian | unit | 1000 | 25 | - | free | stock | new |
| Night Elves | `h03I` | Moon Priestess Amara | unit | 950 | 43 | - | taken by Nijara | stock | similar: Priestess of the Moon `h04L` |
| Night Elves | `h08V` | Nightsaber Knight | unit | 950 | - | - | taken by Glaive Maiden | import | **same**: Glaive Maiden `h08V` |
| Night Elves | `e00U` | Poison Treant | unit | 1000 | 35 | - | free | stock | new |
| Night Elves | `n07R` | War Turtle | unit | 1250 | 37 | 8 | free | stock | new |
| Quel'Thalas | `n09S` | Blood Elven Ranger | unit | 825 | 39 | 6 | taken by Centurion | import | similar: Farstrider `n00A` |
| Quel'Thalas | `n075` | Vereesa Windrunner | unit | 850 | 41 | - | free | stock | similar: Farstrider `n00A` |
| Ironforge | `H04Q` | Leader of the Explorers' League (Brann Bronzebeard) | hero | - | - | - | free | stock | new |
| Ironforge | `U00W` | Majordomo of Ragnaros (Majordomo Executus) | hero | - | - | - | free | yes | new |
| Ironforge | `h01M` | Baelgun Flamebeard | unit | 1300 | 44 | - | free | import | new |
| Ironforge | `h00B` | Irondrake | unit | - | - | - | taken by Vertical Wooden Gate | import | similar: Rifleman `hrif`, with a drake as the model |
| Ironforge | `n0CC` | Shadowforge Gatebreaker | unit | 2200 | 177 | - | taken by Shadowforge Titan | yes | **same**: Dark Iron Gatebreaker `nZz1` |
| Ironforge | `h03R` | Tinkerer | unit | 430 | 8 | - | free | import | new |
| Arathor | `h03W` | Danath Trollbane | unit | 1050 | - | - | taken by Control Point Defender | stock | similar: Bear Rider `hZz1` |
| Arathor | `h05X` | High Sorcerer Andromath | unit | 1075 | 66 | - | taken by Control Point Defender | stock | new |
| Arathor | `n06F` | Katrana Prestor | unit | 1125 | 38 | - | taken by Silvermyst Island | stock | new |
| Arathor | `h03F` | Reginald Windsor | unit | 1550 | 75 | - | taken by Control Point Defender | stock | similar: Paladin `h00F` |
| Arathor | `h03Z` | Saboteur | unit | 950 | 30 | 12 | free | stock | similar: Brigadier `h05S` |
| Murlocs | `U02M` | Grimscale Chieftain (Mmmrrrggglll) | hero | - | - | - | free | yes | **same**: Grimscale Chieftain `UZn1` |
| Murlocs | `o061` | Cliffrunner | unit | 650 | - | - | free | stock | new |
| Murlocs | `o062` | Murloc Hunter | unit | 550 | 11 | - | free | stock | new |
| Murlocs | `n0DE` | Murloc Mutant | unit | 2300 | 87 | 4 | free | stock | new |
| Murlocs | `n0DD` | Murloc Snarecaster | unit | 680 | 14 | - | free | stock | new |
| Murlocs | `o05R` | Murloc Gathering | building | 2500 | - | - | free | import | building |
| Gnolls | `O05S` | Overseer of Fenris Keep (Snarlmane) | hero | - | - | - | free | import | new |
| Gnolls | `o05V` | Gnoll Brawler | unit | 800 | 25 | - | free | stock | new |
| Gnolls | `o05Y` | Gnoll Crossbowman | unit | 650 | 23 | - | free | stock | new |
| Gnolls | `h0AJ` | Gnoll Overseer | unit | 1300 | 38 | 4 | free | stock | new |
| Gnolls | `o05Z` | Gnoll Warden | unit | 650 | 16 | - | free | stock | new |
| Gnolls | `o05T` | Gnoll Kennel | building | 2500 | - | - | taken by Tank Factory | import | building |
| Bandits | `o05W` | Axeman | unit | - | 24 | - | free | stock | similar: Grunt `ogru` |
| Bandits | `n0DC` | Bandit Mage | unit | 680 | 14 | - | free | stock | new |
| Bandits | `o05X` | Bandit Spearman | unit | 550 | 24 | - | free | stock | **same**: Spearthrower `oZmd` |
| Trolls | `O00O` | Chieftan of the Amani Tribe (Zul'jin) | hero | - | - | - | free | yes | **same**: Zul'jin `oZxu` |
| Trolls | `O024` | Chieftan of the Sandfury Tribe (Ukorz Sandscalp) | hero | - | - | - | free | stock | **same**: Ukorz `oZxw` |
| Trolls | `O02C` | High Prophet of Akali (Gal'darah) | hero | - | - | - | free | stock | new |
| Trolls | `O023` | Witch Doctor of the Gurubian Tribe (Jin'do) | hero | - | - | - | free | yes | **same**: Jin'do `oZxx` |
| Black Empire | `u02E` | Herald of Ny'alotha | unit | 2500 | 35 | 1 | free | import | new |
| Old Gods | `u01E` | Burrowed Giant Scarab | unit | 1700 | 200 | - | free | import | new |
| Old Gods | `h01N` | Faceless Corrupter | unit | 975 | 23 | 8 | taken by Vile Corrupter | stock | **same**: Vile Corrupter `h01N` |
| Old Gods | `u013` | Giant Scarab | unit | 1300 | 54 | - | taken by Super Major | stock | **same**: Super Major `u013` |
| Old Gods | `h01K` | Scorpid Overlord | unit | 1355 | 35 | 12 | taken by a stock Water Elemental | stock | new |
| Old Gods | `o00L` | Silithid Reaver | unit | 750 | 24 | - | taken by Crematogaster | import | **same**: Crematogaster `o00L` |
| Old Gods | `n060` | Silithid Tunneler | unit | 520 | 22 | - | taken by Tunneler | stock | **same**: Tunneler `n060` |
| Old Gods | `n06I` | Silithid Warrior | unit | 850 | 17 | - | taken by Soldier | import | **same**: Soldier `n06I` |
| Old Gods | `o02N` | Silithid Wasp | unit | 865 | 12 | 24 | taken by Elate | import | **same**: Elate `o02N` |
| Druids | `n006` | Charred Ancient | unit | - | - | - | taken by Ancient of the Arcane | import | new |
| Legion | `n04J` | Fel Creeper | unit | 650 | - | - | taken by Imp | stock | **same**: Imp `n04J` |
| Legion | `n04O` | Greater Doom Guard | unit | 1600 | 60 | - | taken by Doom Lord | import | **same**: Doom Lord `n04O` |
| Stormwind | `h014` | Forward-Marshal | unit | 1025 | 21 | 12 | taken by Trading Post | stock | similar: Marshal `h03K` |
| Stormwind | `h04C` | Pikeman | unit | 850 | 27 | - | taken by Vanguard | import | **same**: Vanguard `h04C` |
| Immol'thar | `n04R` | Immol'thar | unit | 4500 | 335 | - | taken by Icecrown Citadel | import | new |
| Other | `H00E` | Centaur Khan (Ramzes the Horror) | hero | - | - | - | free | stock | **same**: our four Centaur Khans |
| Other | `O025` | Guardian of the Caverns (Occulus) | hero | - | - | - | free | stock | new |
| Other | `O038` | Worgen Blood Shaman (Acwulf) | hero | - | - | - | free | import | new |
