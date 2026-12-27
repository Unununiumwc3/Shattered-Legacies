# 24p Reusable Concepts Catalog (Factions, Units, Mechanics & Spells)

> **Concept index only -- NOT integrated into the map.**
> This document catalogs missing factions, sub-factions, extra/elite units, branching tech trees, mechanics, and custom
> spells from `AzerothWarsLR/WarcraftLegacies24p` (`jass/` + `mapdata/WarcraftLegacies24p/`) that are worth considering
> for future Shattered Legacies TODOs.
>
> - **Assets (models, icons, textures, duplicates)**: `src/WarcraftLegacies.Source/ShatteredLegacies/Content/24P_ASSETS.md`
>   and `24p_assets.tsv`.
> - **Duplicate-ID rule**: 410 `UnitData`/`AbilityData` IDs in 24p exist in `main` as **different objects**. Every item
>   imported later must receive a fresh `?Za?` ID (never reuse 24p IDs directly).

---

## 1. Missing Factions, Sub-Factions & Mercenary Mini-Factions

| Concept | 24p Source | Key Units / Heroes / Buildings | Why It's Worth Reusing |
|---|---|---|---|
| **Argent Dawn / Argent Crusade** | `Quests/Scarlet/QuestArgentDawn.j`, `ScarletSetup.j`, `IncompatibleTierConfig.j` | `H09Z` Tirion Fordring (`LegendaryPaladin.mdx`), `h09I` Halberdier (`GoldenSpearman.mdx`), `h0A3` Lancer (`GoldenKnight.mdx`), Crusader roster | Mutually exclusive good-aligned split for Scarlet/Lordaeron (`R088` Argent Dawn vs `R03P` Unleash the Crusade). Reuses golden Argent models + Tirion portrait already in 24p. |
| **Grimscale (Murloc Mercenary Faction)** | `Setup/MercenariesSetup/MmmrrrggglllSetup.j`, `MercenaryConditions/MmmrrrggglllMercFaction.j` | `U02M` Grimscale Chieftain / Mmmrrrggglll, `o061` Cliffrunner, `o062` Murloc Hunter, `n0DD` Murloc Snarecaster, `n0DE` Murloc Mutant (4), `o05R` Murloc Gathering (`TreasuryOfTides.mdx`) | Compact coastal mercenary/vassal mini-faction that automatically pledges to a living liege (Forsaken / Naga / Dalaran / Scourge / N'Zoth). `U02M` is already imported as a creep boss in `Heroes088`. |
| **Blackmane (Fenris Keep Gnoll Mercenaries)** | `Setup/MercenariesSetup/SnarlmaneSetup.j`, `MercenaryConditions/SnarlmaneMercFaction.j` | `O05S` Snarlmane / Overseer of Fenris Keep (`HeroSlicerv2.mdx`), `o05V`/`o05Y`/`o05Z` Gnoll troops, `h0AJ` Overseer (4), `o05T` Gnoll Kennel (`KennelGnollV1.01.mdx`) | Second self-contained mercenary mini-faction (same `MercFaction` pattern as Grimscale & Defias), pledging to Forsaken / Troll / Twilight / Goblin / Warsong. |
| **Blue Dragonflight / The Nexus** | `Quests/Dalaran/QuestTheNexus.j`, `QuestBlueDragons.j` | `U026` Malygos (`MalygosV7.mdx`), `H04A` Lord of the Nexus (`Lord Admiral Jaina hoody.mdx`), `n0A1` Crystal Lord (`AzureDragonCrystalLord.mdx`), `u025` Elementalist (`AzureDragonElementarist.mdx`), `n09T` Judicator (`AzureDragonJudicator.mdx`), `h099` Zealot (`DraconianZealot.mdx`), `h09C` Whelp (`DragonSpawnWorkerGreen.mdx`) | Full arcane-dragonflight sub-faction roster for Dalaran (or a Northrend turning point at The Nexus CP `nZh3`, which already exists in SL). Complete set of self-contained v800 models & icons. |
| **Yogg-Saron / Ulduar Black Empire** | `Setup/FactionSetup/BlackEmpireSetup.j`, `Quests/BlackEmpire/QuestYoggSaron.j`, `QuestIntoTheVoid.j` | `n0B3` Library of Forbidden Knowledges, `u029` Stygian Hulk, `o04Z` Flying Horror, `U02A` N'raqi Aberration (`PeeKay's BoneSpear.mdx`), `n0B7`/`n0B8` Yogg Tentacles | Alternate Old God identity (Ulduar / Yogg-Saron) with distinct Faceless/Stygian models and an Obelisk -> Return-to-Ny'alotha portal questline. |
| **Draenei Lightforged Path** | `Quests/Draenei/QuestDimensionalShip.j`, `Setup/FactionSetup/DraeneiSetup.j` | `o064` Lightforged Gateway, `n0D6` Lightforged Dragoon (8), `n0D7` Lightforged Juggernaut (4), `n0D9` Lightforged Sharpshooter (6) | Late-game elite upgrade path for the Draenei once the Exodar / Dimensional Ship reaches Argus or completes its awakening. |
| **Scarlet Crusade Medieval Castle Tree** | `Setup/FactionSetup/ScarletSetup.j`, `Quests/Scarlet/QuestArathiVolunteers.j`, `QuestTownWatch.j` | 6-tier `Castle.mdx` / `BTNCastle1..6` (`h097` Guard Post -> `h09Q` Royal Fortress), Westfall buildings, `h09H` Scarlet Champion Herod (`Herod.mdx`), `h09X` Mounted Archer, `h08J` Arbalest, `h096` Light Cavalry, `o04C` Bombard, `n07N` Airship | Distinct medieval-militia visual & gameplay progression (upgrading a village camp into a 6-tier fortress), plus Herod & ranged/cavalry units. |
| **Gilneas Goldrinn Split (Elven vs Human)** | `Quests/Gilneas/QuestGoldrinnElvePath.j`, `QuestGoldrinnHumanPath.j`, `GilneasSetup.j` | Elven/Worgen branch: `h09K` Howling Oak (`citadel.mdx`), `Ewar` Princess of Gilneas, `O038` Worgen Blood Shaman; Human branch: `n06Q` Royal Guard, `n06Z` Gunship | Meaningful mid-game ideological turning point for Gilneas (embrace the Worgen/Night Elves vs stay Human Kingdom). |
| **Illidari 3-Way Path (Redemption / Exile / Madness)** | `Quests/Illidan/QuestRedemptionPath.j`, `QuestExilePath.j`, `IncompatibleTierConfig.j` | `n08H` Illidari Proving Grounds (`BarracksIllidariV1.01.mdx`), `e00S` Glaive Warrior (`Shandris V2.mdx`), `h08W` Demon Hunter (6), Altruis | Lets Illidari choose between redeeming with the Night Elves, going into exile with Naga, or descending into Madness. |
| **Ragnaros / Ironforge Firelands Turn** | `Setup/FactionSetup/RagnarosSetup.j`, `Quests/Ironforge/QuestRagnarosPath.j` | `h00B` Irondrake (`BloodstoneIrondrake.mdx`, limit 4) + Dark Iron / Firelands army | SL already has the Dark Iron fallback, but Ironforge's active choice to embrace Ragnaros and unlock Bloodstone Irondrakes is unused. |

*(Note: 24p's `EdwinSetup.j` Defias mercenary faction is already surpassed by SL's full Deadmines Defias Brotherhood fallback; Forsaken, Kezan/Goblin, Twilight's Hammer, Dragonmaw, Zandalari, and Nazjatar already have SL implementations derived from 24p.)*

---

## 2. Additional & Elite Units / Heroes for Existing Factions (Not Integrated Yet)

Every entry below exists in 24p's `FactionSetup/*.j` and `UnitData/` but is absent (or meaningfully different) in `main`. Bracketed notes warn when the 24p ID collides with a different `main` object.

### Lordaeron (`LordaeronSetup.j`)
- **Veteran Footman (`h029`)** — replaces Footmen via `Researches/Lordaeron/VeteranFootmen.j` (`R00B`); uses `Unit_VeteranFootman.mdx` + `BTNFootman Lordaeron_HD.blp`.
- **Pegasus Knight (`h02Q`, limit 6)** — flying heavy knight unlocked by `Pegasus Taming` (`R01Q`); uses `Knight on Pegasus(white) Lordaeron_L.mdx`.
- **Scorpion (`e017`, limit 8)** — anti-unit siege ballista (`Ballista.mdx` + `BTNBallista2.blp`).
- **Mangonel (`o02F`, limit 6)** — medieval stone-throwing catapult (`Mangonel.mdx` + `BTNRomanCatapult.blp`, shared with Gilneas).
- **Throne Guard (`h09Y`, limit 2)** — ultra-elite royal palace bodyguards.
- **Order Inquisitor (`h092`, limit 4)** — heavy paladin inquisitor (`Mograine.mdx`, also listed in Kul Tiras in 24p).
- **Captain Falric (`h012`, demi-hero)** & **Alexandros Mograine (`H01J`, hero)** — distinct Lordaeron commanders; `QuestGarithosCrusade` vs `QuestGarithosMindControl` branching choice (`R08E`/`R08F`).

### Stormwind (`StormwindSetup.j`, `Researches/Stormwind/`)
- **Stormwind Champion (`h05F`)** — elite heavy knight (`GeneralV2.06.mdx` + `BTNHumanKnight.BLP`), tied to `Code of Chivalry` (`R030`).
- **Bladesman (`h02O`)** & **Pikeman (`h04C`)** — medieval swordsman (`FootmanBanditV1.00.mdx`) and polearm infantry (`Spearman Lordaeron_Medium.mdx`).
- **Saboteur (`h03Z`, limit 12)** — Arathor/Stormwind demolition specialist.
- **Crown Prince of Stromgarde (`H00Z`)**, **Danath Trollbane (`h03W`)**, **Katrana Prestor (`n06F`)**, **High Sorcerer Andromath (`R03X`)** — hero/demi-hero unlocks gated behind Stormwind's branching tier researches.
- **Gothic Stormwind Building Set (`*StormwindV1.0*.mdx` + `NobbyMansion.blp`)** — complete 10-building architectural reskin + 14 `BTNNobbyMansion*` icons.

### Ironforge (`IronforgeSetup.j`, `RagnarosSetup.j`)
- **Baelgun Flamebeard (`h01M`, demi-hero)** — `Thane_BoneHorn.mdx` + `BTNFlamebeard.blp`.
- **Bloodstone Irondrake (`h00B`, limit 4)** `[ID_COLLISION main=Vertical Wooden Gate]` — armored dwarf fire-drake (`BloodstoneIrondrake.mdx`).

### Kul Tiras (`KultirasSetup.j`)
- **Proudmoore Flagship / Warship (`h04J`, limit 5; `h05V`/`h08T`)** — `KulTirasDreadnought.mdx` & `GalleonKulTiras.mdx` (with landed flagship state).
- **Navy Snipers (`h06J`)** — `RiflemanKulTirasV1.06.mdx` long-range marksmen.

### Sentinels & Druids (`SentinelsSetup.j`, `DruidsSetup.j`)
- **Nightsaber Knight (`h08V`)** `[ID_COLLISION main=Glaive Maiden]` — `Nightsaber Knight.mdx` + `BTNNightsaber.blp`.
- **Redeemed Highborne (`nnmg`)** — `WarMageHighborneV1.04.mdx` + `BTNHighborneWarMage.blp`.
- **Glaive Warrior (`e00S`)** — `Shandris V2.mdx` + `Glaive Missile.mdx`.
- **Guard Captain Jarod Shadowsong (`O02E`)** — `JarodWOTA.mdx` Sentinel vassal hero.
- **Charred Ancient (`n006`)** — Fandral summon (`Unit_BurnedAncient.mdx` + `Effect_BurningSoul.mdx`).

### Quel'Thalas & Dalaran (`QuelthalasSetup.j`, `DalaranSetup.j`)
- **Vereesa Windrunner (`n075`, demi-hero)** & **Blood Elven Ranger (`n09S`)** (`HeroBloodelfRanger.mdx` + `BTNSylvanusRedRunner.blp`).
- **Jailor Kassan (`njks`, Dalaran demi-hero)** (`Unit_JailorKassan.mdx`).

### Horde (Frostwolf, Warsong, Fel Horde) & Legion
- **Frostwolf**: **Mammoth Wrangler (`h0AN`, 2)** `[COLLIDES: Juggernaut]`, **Packleader (`h0AM`, 4)** `[COLLIDES: Fireship]`, **Tauren Gladiator (`o063`, 6)**, **Wanderer (`n0DH`, 4)**, **Pack Kodo (`oosc`)**, **Drek'Thar (`h00C`, demi-hero)**.
- **Warsong**: **War Station (`e01L`, 2)** `[COLLIDES: Gryphon Marksman]` (`OrcWarStation.mdx`), **Ragefire Warlock Jergosh (`O05O`)** (`Hero_Jergosh.mdx`), **Foreman Glibbs (`n0CN`, demi-hero)**, **Bear Rider (`o02K`, 6)** (`ForestTrollBearRider.mdx`), **Chen Stormstout (`QuestChenStormstout.j`)**.
- **Fel Horde**: **Gronn Overlord (`E01G`)** (`GronnUnitV4.mdx`), **War Master Voone (`n064`)** `[COLLIDES]`, **Neltharaku (`n08A`)** `[COLLIDES]`, **Eye of Grillok (`u018`)** (`Unit_EvilEye.mdx`).
- **Legion**: **Greater Doom Guard (`n04O`, 6)** `[COLLIDES: Doom Lord]` (`Unit_GreaterDoomguard.mdx`), **Immol'thar (`n04R`)** (`Doomlord.mdx`), **Queen of Suffering (`n07B`)** & **Maiden of Dominance (`n07D`)** Tier-3 Demon Gate summons.

---

## 3. Reusable Game Mechanics & Tech Systems

| Mechanic | 24p Source | How It Works | SL Status & Reuse Potential |
|---|---|---|---|
| **Incompatible Branching Tier Researches** | `IncompatibleUpgrades/IncompatibleTierConfig.j` + `Researches/Stormwind/Tier*.j` (12 files) | Registers pairs/triples of mutually exclusive upgrades (e.g. Stormwind Champion Hall Tiers 1–3: *Battle Tactics* vs *Veteran Guard*, *Exploit Weakness* vs *Reflective Plating*, *Code of Chivalry* vs *Expedition Survivors*; Wizard's Sanctum Tiers 1–3: *Electric Strike* vs *Solar Flare*, *Mages of Stromgarde* vs *Honor Hold*, *Andromath* vs *Katrana Prestor*). Researching one locks out the sibling(s). | **Not in SL** (SL only has Hourglass Elite Choices A/B). Easy to generalize in C# for deep faction customization trees. |
| **Dynamic Mercenary / Vassal Liege System** | `MercenaryConditions/*MercFaction.j`, `Setup/MercenariesSetup/*.j` | Small non-capital factions (`Defias`, `Grimscale`, `Blackmane`) dynamically resolve `DetermineLiege()` across a priority list of quests/living factions, receive a `TeleportItemType` (`I00V` Staff of Teleportation), and set an `AbsenceResearch` when defeated/absent. | **Partially covered** by SL's `Conquest.cs` seat system, but the dynamic liege-fallback priority chain is a great template for playable/bot minor tribes (Grimscale, Blackmane). |
| **Structure Packing into Pack Kodos** | `Mechanics/Frostwolf/StructurePacking.j` | Nomad buildings can transform into moving Pack Kodos (`oosc`) displaying a `0.25x` overhead miniature of the packed building (`PackedBuildingEffect`) and carry a build ability to unpack the structure at a new location. | **Not in SL.** Very flavorful signature mechanic for nomadic factions (Tauren Tribes, Centaur Khans, or Frostwolf). |
| **Artifact Titanforging** | `Researches/Ironforge/TitanforgeArtifact.j` | Completing `R08K` permanently **Titanforges** (upgrades stats/power of) whichever `Artifact` is in slot 0 of the researching hero/unit (or refunds cost if none held). | **Not in SL.** Clean, high-impact reward for Ironforge / Dark Iron / Titanic quests. |
| **Unit Promotion Research (Unit Swap)** | `Researches/Lordaeron/VeteranFootmen.j` | Completing a research (`R00B`) sets base Footman limit to `-UNLIMITED` and unlocks `Veteran Footman` (`h029`) `UNLIMITED` — clean mid-game roster evolution without cluttering the barracks card. | **Not in SL** (SL has `QuestCrystalGolem` morph, not a general barracks-tier swap helper). Very clean pattern for elite upgrades. |
| **Focal Demon Gate** | `Mechanics/Fel Horde/FocalDemonGate.j` | Lets a faction designate one Demon Gate as the **Focal Gate** so units trained at *any* Demon Gate spawn directly at the front-line Focal Gate. | **Not in SL.** Great QoL & strategic mechanic for Fel Horde / Legion / portal factions. |
| **Black Empire Obelisk & Ny'alotha Portal Chain** | `Mechanics/BlackEmpire/BlackEmpireObelisk.j`, `ReturnToNyalotha.j`, `QuestItemObelisk.j` | Capturing/raising three world Obelisks opens persistent void portals linked back to Ny'alotha. | **Not in SL** (SL has fixed void dungeon portals). Reusable for Old God global objectives. |
| **Deeprun Tram** | `Researches/Ironforge/DeeprunTram.j` | Research unlocks fast transit between Ironforge and Stormwind. | **Not in SL.** Fun Alliance logistics objective (needs bot portal registration via `AiApi` if added). |

---

## 4. Reusable Custom Spells (`jass/Spells/`)

### A. Spells NOT Yet in `main` / Shattered Legacies (15)

| Spell | 24p Source & IDs | Mechanic | Port Effort |
|---|---|---|---|
| **Reaping Hour** | `ReapingHour.j` (`A10N`) | Summons a formation of **7 spectral horsemen** spread across a `700`-wide line charging `1500` units forward at `250` speed, damaging every enemy struck within `50` radius of each horseman. | Medium (projectile wave; ideal Scourge/Forsaken/Ebon Blade ultimate) |
| **Empower Intellect** | `EmpowerIntellect.j` (`B069`) | Passive/buff trigger: while unit holds buff `B069`, casting any spell refunds **75% of its mana cost**. | Low (clean spell-cast mana refund listener) |
| **Illusionary Lance** | `IllusionaryLance.j` (`A0SF` / `A0SI`, on `U02A`) | On attack damage, **10% chance** (1% for illusions) to cast Wand of Illusion (`852274`) on the caster, spawning a fighting mirror clone. | Low (damage event + dummy cast) |
| **Thunder Fists** | `Fel Horde/ThunderFists.j` (`A0LN` / `A024`, on `O01P`) | On attack damage, **15% chance** to proc Forked Lightning (`A024`) from the attacker onto the struck enemy. | Low (damage event + dummy cast) |
| **Consecration** | `Consecration.j` (`A0WE` / `S00H`) | AoE (`225` radius) holy burst dealing `60 * level` damage and applying Cripple (`S00H`) to all living enemies around the caster. | Low (ideal Paladin / Argent Dawn ability) |
| **Crippling Shout** | `CripplingShout.j` (`A0ZS` / `A0ZT`) | Large `700`-radius warcry casting Cripple (`A0ZT`) on all living enemies in range. | Low (warrior/brute hero debuff) |
| **Elune's Gaze** | `ElunesGaze.j` (`A0VX` / `A0VY`) | `350`-radius AoE invisibility cast (`A0VY`) on friendly units around target/caster. | Low (Night Elf / Priestess support spell) |
| **Bombing Run** | `BombingRun.j` (`A0S5` / `A0S1`) | Temporary aerial bombardment toggle built on Locust Swarm (`A0S1`). | Low (flying siege / zeppelin / gryphon skill) |
| **Scattershot** | `Kul'tiras/Scattershot.j` (`A0GP` / `A0GL`) | `250`-radius AoE thunderbolt (`A0GL`) stun/damage volley at target area. | Low (gunpowder/marksman AoE stun) |
| **Seismic Shard** | `Seismic Shard.j` (`A0OD` / `A0OE`) | `250`-radius AoE stun/damage shard impact (`A0OE`, thunderbolt dummy). | Low (earth/elemental/dwarf AoE stun) |
| **Mass Anti-Magic Shell** | `MassAMS.j` (`A099` / `A0JN`) | `200`-radius AoE casting Anti-Magic Shell (`A0JN`) on all nearby allies. | Low (reusable via WL's `MassAnySpell`) |
| **Mass Ice Armor** | `MassIcearmor.j` (`A0H3` / `A0H6`) | `400`-radius AoE casting Frost Armor (`A0H6`) on all nearby allies. | Low (reusable via WL's `MassAnySpell`) |
| **Mass Banish** | `Quel'thalas/MassBanish.j` (`A0FD` / `A0FE`) | `250`-radius AoE casting Banish (`A0FE`) on all enemies in the zone. | Low (reusable via WL's `MassAnySpell`) |
| **Recurrent Flame Strike** | `Quel'thalas/RecurrentFlameStrike.j` (`A04H` / `A0F9`) | Drops a `14 s` zone that periodically casts Flame Strike (`A0F9`) every `7 s` at the target spot. | Low (use `AiApi.Every` per AGENTS rule 6) |
| **Summon Granite Golems** | `SummonGraniteGolems.j` (`A0EP` / `nggr`) | Summons **4 Granite Golems** in a `400`-radius ring (`45°` offset) around the caster for `60 s`. | Low (Titan / Dwarf / Earth ultimate) |

### B. 24p Spells Already Present in WL / Shattered Legacies (for reference)
Already implemented in `src/WarcraftLegacies.Source/` (no need to re-port): `ElectricStrike`, `ExactJustice`, `Execute` (`Warsong` / `BlackEmpire`), `InspireMadness`, `MassEnrage` (`A0QK`), `MassSimulacrum`, `SiphoningRitual`, `SolarJudgement`, `StormEarthAndFire`, `WarglaivesOfAzzinoth`, `BurningVengeance` / `TakeVengeance` (Maiev `VengeanceTrait`), and `ThunderClap` / `WarStomp*` variants.
