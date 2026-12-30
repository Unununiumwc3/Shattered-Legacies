# 24p Reusable Concepts Catalog (Factions, Units, Mechanics & Spells)

> **Concept index only.** Reviewed on 2026-12-28 against our map: the first version called many things missing that we have.
> This document catalogs missing factions, sub-factions, extra/elite units, branching tech trees, mechanics, and custom
> spells from `AzerothWarsLR/WarcraftLegacies24p` (`jass/` + `mapdata/WarcraftLegacies24p/`) that are worth considering
> for future Shattered Legacies TODOs.
>
> - **Assets (models, icons, textures, duplicates)**: `src/WarcraftLegacies.Source/ShatteredLegacies/Content/24P_ASSETS.md`
>   and `24p_assets.tsv`.
> - **Ids**: 410 `UnitData`/`AbilityData` ids mean different objects in the two maps, so never compare ids alone. Something truly
>   new gets a fresh id (`AGENTS.md`, code rule 4). Something marked [HAVE] keeps ours: nothing is imported.
> - **Every single unit and hero, with a verdict**: `docs/CONTENT_24P.md`. What to do with them: `docs/DESIGN.md`, "Timelines" 19.12.

---

## 1. Missing Factions, Sub-Factions & Mercenary Mini-Factions

| Concept | 24p Source | Key Units / Heroes / Buildings | Why It's Worth Reusing | In our map (2026-12-28) |
|---|---|---|---|---|
| **Argent Dawn / Argent Crusade** | `Quests/Scarlet/QuestArgentDawn.j`, `ScarletSetup.j`, `IncompatibleTierConfig.j` | `H09Z` Tirion Fordring (`LegendaryPaladin.mdx`), `h09I` Halberdier (`GoldenSpearman.mdx`), `h0A3` Lancer (`GoldenKnight.mdx`), Crusader roster | Mutually exclusive good-aligned split for Scarlet/Lordaeron (`R088` Argent Dawn vs `R03P` Unleash the Crusade). Reuses golden Argent models + Tirion portrait already in 24p. | nothing. The Scarlet Crusade is built (`ScarletFallback.cs`) |
| **Grimscale (Murloc Mercenary Faction)** | `Setup/MercenariesSetup/MmmrrrggglllSetup.j`, `MercenaryConditions/MmmrrrggglllMercFaction.j` | `U02M` Grimscale Chieftain / Mmmrrrggglll, `o061` Cliffrunner, `o062` Murloc Hunter, `n0DD` Murloc Snarecaster, `n0DE` Murloc Mutant (4), `o05R` Murloc Gathering (`TreasuryOfTides.mdx`) | Compact coastal mercenary/vassal mini-faction that automatically pledges to a living liege (Forsaken / Naga / Dalaran / Scourge / N'Zoth). `U02M` is already imported as a creep boss in `Heroes088`. | the chieftain only, as a boss (`UZn1`) |
| **Blackmane (Fenris Keep Gnoll Mercenaries)** | `Setup/MercenariesSetup/SnarlmaneSetup.j`, `MercenaryConditions/SnarlmaneMercFaction.j` | `O05S` Snarlmane / Overseer of Fenris Keep (`HeroSlicerv2.mdx`), `o05V`/`o05Y`/`o05Z` Gnoll troops, `h0AJ` Overseer (4), `o05T` Gnoll Kennel (`KennelGnollV1.01.mdx`) | Second self-contained mercenary mini-faction (same `MercFaction` pattern as Grimscale & Defias), pledging to Forsaken / Troll / Twilight / Goblin / Warsong. | Snarlmane only, as a boss (`nZq2`) |
| **Blue Dragonflight / The Nexus** | `Quests/Dalaran/QuestTheNexus.j`, `QuestBlueDragons.j` | `U026` Malygos (`MalygosV7.mdx`), `H04A` Lord of the Nexus (`Lord Admiral Jaina hoody.mdx`), `n0A1` Crystal Lord (`AzureDragonCrystalLord.mdx`), `u025` Elementalist (`AzureDragonElementarist.mdx`), `n09T` Judicator (`AzureDragonJudicator.mdx`), `h099` Zealot (`DraconianZealot.mdx`), `h09C` Whelp (`DragonSpawnWorkerGreen.mdx`) | Full arcane-dragonflight sub-faction roster for Dalaran (or a Northrend turning point at The Nexus CP `nZh3`, which already exists in SL). Complete set of self-contained v800 models & icons. | partly: quest "The Nexus" (`QuestTheNexus.cs`), Kalecgos as a hero (`UZn0`, `EZn1`), the CP `nZh3`. No roster |
| **Yogg-Saron / Ulduar Black Empire** | `Setup/FactionSetup/BlackEmpireSetup.j`, `Quests/BlackEmpire/QuestYoggSaron.j`, `QuestIntoTheVoid.j` | `n0B3` Library of Forbidden Knowledges, `u029` Stygian Hulk, `o04Z` Flying Horror, `U02A` N'raqi Aberration (`PeeKay's BoneSpear.mdx`), `n0B7`/`n0B8` Yogg Tentacles | Alternate Old God identity (Ulduar / Yogg-Saron) with distinct Faceless/Stygian models and an Obelisk -> Return-to-Ny'alotha portal questline. | partly: Stygian Hulk, Flying Horror and Yor'sahj serve N'Zoth. No Yogg-Saron, no library |
| **Draenei Lightforged Path** | `Quests/Draenei/QuestDimensionalShip.j`, `Setup/FactionSetup/DraeneiSetup.j` | `o064` Lightforged Gateway, `n0D6` Lightforged Dragoon (8), `n0D7` Lightforged Juggernaut (4), `n0D9` Lightforged Sharpshooter (6) | Late-game elite upgrade path for the Draenei once the Exodar / Dimensional Ship reaches Argus or completes its awakening. | **complete**: `QuestDimensionalShip.cs`, gateway `o05U`, Dragoon `n0BM`, Juggernaut `n0BP`, Sharpshooter `n0BJ`. Nothing to import |
| **Scarlet Crusade Medieval Castle Tree** | `Setup/FactionSetup/ScarletSetup.j`, `Quests/Scarlet/QuestArathiVolunteers.j`, `QuestTownWatch.j` | 6-tier `Castle.mdx` / `BTNCastle1..6` (`h097` Guard Post -> `h09Q` Royal Fortress), Westfall buildings, `h09H` Scarlet Champion Herod (`Herod.mdx`), `h09X` Mounted Archer, `h08J` Arbalest, `h096` Light Cavalry, `o04C` Bombard, `n07N` Airship | Distinct medieval-militia visual & gameplay progression (upgrading a village camp into a 6-tier fortress), plus Herod & ranged/cavalry units. | nothing of the castle tiers |
| **Gilneas Goldrinn Split (Elven vs Human)** | `Quests/Gilneas/QuestGoldrinnElvePath.j`, `QuestGoldrinnHumanPath.j`, `GilneasSetup.j` | Elven/Worgen branch: `h09K` Howling Oak (`citadel.mdx`), `Ewar` Princess of Gilneas, `O038` Worgen Blood Shaman; Human branch: `n06Q` Royal Guard, `n06Z` Gunship | Meaningful mid-game ideological turning point for Gilneas (embrace the Worgen/Night Elves vs stay Human Kingdom). | partly: Goldrinn and Tess are there (`QuestGoldrinn.cs`, `TGGN`), the choice between two paths is not |
| **Illidari 3-Way Path (Redemption / Exile / Madness)** | `Quests/Illidan/QuestRedemptionPath.j`, `QuestExilePath.j`, `IncompatibleTierConfig.j` | `n08H` Illidari Proving Grounds (`BarracksIllidariV1.01.mdx`), `e00S` Glaive Warrior (`Shandris V2.mdx`), `h08W` Demon Hunter (6), Altruis | Lets Illidari choose between redeeming with the Night Elves, going into exile with Naga, or descending into Madness. | nothing of the paths; the chained Illidan is a different idea (`ChainedIllidanEvent.cs`) |
| **Ragnaros / Ironforge Firelands Turn** | `Setup/FactionSetup/RagnarosSetup.j`, `Quests/Ironforge/QuestRagnarosPath.j` | `h00B` Irondrake (`BloodstoneIrondrake.mdx`, limit 4) + Dark Iron / Firelands army | SL already has the Dark Iron fallback, but Ironforge's active choice to embrace Ragnaros and unlock Bloodstone Irondrakes is unused. | partly: the Dark Iron fallback. No choice of the Firelands |

*(Note: 24p's `EdwinSetup.j` Defias mercenary faction is already surpassed by SL's full Deadmines Defias Brotherhood fallback; Forsaken, Kezan/Goblin, Twilight's Hammer, Dragonmaw, Zandalari, and Nazjatar already have SL implementations derived from 24p.)*

---

## 2. Additional & Elite Units / Heroes for Existing Factions

Reviewed again on 2026-12-28, id by id: abilities, base unit, model, trainer and object limits of both maps. The first version of
this list called all of them "not integrated"; **19 of these 47 are in our map**, 9 do the job of a unit we have, 19 are new. `tools/shattered-legacies/content/check_24p_concepts.py`
keeps the marks true: it fails when something marked [NEW] exists in our map, or something marked [HAVE] does not.

- **[HAVE]**: in our map, mostly with the same id. Do not import. 24p may have another model for it: that is a reskin, not a unit.
- **[SIMILAR]**: does the same job as the unit named. Worth it only as a hero with a name, or for a faction that needs a whole set.
- **[NEW]**: nothing like it here.

### Lordaeron (`LordaeronSetup.j`)
- **Veteran Footman (`h029`)** [HAVE trained at `hbar`, unlocked by `VeteranFootmen.cs`] — replaces Footmen via `Researches/Lordaeron/VeteranFootmen.j` (`R00B`); uses `Unit_VeteranFootman.mdx` + `BTNFootman Lordaeron_HD.blp`.
- **Pegasus Knight (`h02Q`, limit 6)** [HAVE] — flying heavy knight unlocked by `Pegasus Taming` (`R01Q`); uses `Knight on Pegasus(white) Lordaeron_L.mdx`.
- **Scorpion (`e017`, limit 8)** [HAVE] — anti-unit siege ballista (`Ballista.mdx` + `BTNBallista2.blp`).
- **Mangonel (`o02F`, limit 6)** [HAVE] — medieval stone-throwing catapult (`Mangonel.mdx` + `BTNRomanCatapult.blp`, shared with Gilneas).
- **Throne Guard (`h09Y`, limit 2)** [HAVE] — ultra-elite royal palace bodyguards.
- **Order Inquisitor (`h092`, limit 4)** [NEW] — heavy paladin inquisitor (`Mograine.mdx`, also listed in Kul Tiras in 24p).
- **Captain Falric (`h012`, demi-hero)** [SIMILAR: Admiral Guard `h0A1`] & **Alexandros Mograine (`H01J`, hero)** [HAVE] — distinct Lordaeron commanders; `QuestGarithosCrusade` vs `QuestGarithosMindControl` branching choice (`R08E`/`R08F`).

### Stormwind (`StormwindSetup.j`, `Researches/Stormwind/`)
- **Stormwind Champion (`h05F`)** [HAVE] — elite heavy knight (`GeneralV2.06.mdx` + `BTNHumanKnight.BLP`), tied to `Code of Chivalry` (`R030`).
- **Bladesman (`h02O`)** [HAVE] & **Pikeman (`h04C`)** [HAVE: our Vanguard `h04C`, same abilities, other name] — medieval swordsman (`FootmanBanditV1.00.mdx`) and polearm infantry (`Spearman Lordaeron_Medium.mdx`).
- **Saboteur (`h03Z`, limit 12)** [SIMILAR: Brigadier `h05S`] — Arathor/Stormwind demolition specialist.
- **Crown Prince of Stromgarde (`H00Z`)** [HAVE], **Danath Trollbane (`h03W`)** [SIMILAR: Bear Rider `hZz1`], **Katrana Prestor (`n06F`)** [NEW], **High Sorcerer Andromath (`h05X`, research `R03X`)** [NEW] — hero/demi-hero unlocks gated behind Stormwind's branching tier researches.
- **Gothic Stormwind Building Set (`*StormwindV1.0*.mdx` + `NobbyMansion.blp`)** — complete 10-building architectural reskin + 14 `BTNNobbyMansion*` icons.

### Ironforge (`IronforgeSetup.j`, `RagnarosSetup.j`)
- **Baelgun Flamebeard (`h01M`, demi-hero)** [NEW] — `Thane_BoneHorn.mdx` + `BTNFlamebeard.blp`.
- **Bloodstone Irondrake (`h00B`, limit 4)** [SIMILAR: Rifleman `hrif` with a drake as the model] `[ID_COLLISION main=Vertical Wooden Gate]` — armored dwarf fire-drake (`BloodstoneIrondrake.mdx`).

### Kul Tiras (`KultirasSetup.j`)
- **Proudmoore Flagship / Warship (`h04J`, limit 5; `h05V`/`h08T`)** [NEW] — `KulTirasDreadnought.mdx` & `GalleonKulTiras.mdx` (with landed flagship state).
- **Navy Snipers (`h06J`)** [HAVE] — `RiflemanKulTirasV1.06.mdx` long-range marksmen.

### Sentinels & Druids (`SentinelsSetup.j`, `DruidsSetup.j`)
- **Nightsaber Knight (`h08V`)** [HAVE: our Glaive Maiden `h08V`, same abilities, other name] `[ID_COLLISION main=Glaive Maiden]` — `Nightsaber Knight.mdx` + `BTNNightsaber.blp`.
- **Redeemed Highborne (`nnmg`)** [HAVE] — `WarMageHighborneV1.04.mdx` + `BTNHighborneWarMage.blp`.
- **Glaive Warrior (`e00S`)** [NEW] — `Shandris V2.mdx` + `Glaive Missile.mdx`.
- **Guard Captain Jarod Shadowsong (`O02E`)** [NEW] — `JarodWOTA.mdx` Sentinel vassal hero.
- **Charred Ancient (`n006`)** [NEW] — Fandral summon (`Unit_BurnedAncient.mdx` + `Effect_BurningSoul.mdx`).

### Quel'Thalas & Dalaran (`QuelthalasSetup.j`, `DalaranSetup.j`)
- **Vereesa Windrunner (`n075`, demi-hero)** [SIMILAR: Farstrider `n00A`] & **Blood Elven Ranger (`n09S`)** [SIMILAR: Farstrider `n00A`] (`HeroBloodelfRanger.mdx` + `BTNSylvanusRedRunner.blp`).
- **Jailor Kassan (`njks`, Dalaran demi-hero)** [NEW] (`Unit_JailorKassan.mdx`).

### Horde (Frostwolf, Warsong, Fel Horde) & Legion
- **Frostwolf**: **Mammoth Wrangler (`h0AN`, 2)** [HAVE as `h0CO` of the Frostwolf faction, which nobody plays today] `[COLLIDES: Juggernaut]`, **Packleader (`h0AM`, 4)** [HAVE as `h0CN` of the Frostwolf faction, which nobody plays today] `[COLLIDES: Fireship]`, **Tauren Gladiator (`o063`, 6)** [HAVE as `o06T` of the Frostwolf faction, which nobody plays today], **Wanderer (`n0DH`, 4)** [NEW], **Pack Kodo (`oosc`)** [HAVE as `otko` (Tauren)], **Drek'Thar (`h00C`, demi-hero)** [SIMILAR: Far Seer `o00A`].
- **Warsong**: **War Station (`e01L`, 2)** [NEW] `[COLLIDES: Gryphon Marksman]` (`OrcWarStation.mdx`), **Ragefire Warlock Jergosh (`O05O`)** [NEW] (`Hero_Jergosh.mdx`), **Foreman Glibbs (`n0CN`, demi-hero)** [NEW], **Bear Rider (`o02K`, 6)** [SIMILAR: Dark Iron Bear Rider `hZz1`] (`ForestTrollBearRider.mdx`), **Chen Stormstout (`QuestChenStormstout.j`)** [NEW] (stock hero `Nbrn`).
- **Fel Horde**: **Gronn Overlord (`E01G`)** [NEW] (`GronnUnitV4.mdx`), **War Master Voone (`n064`)** [NEW] `[COLLIDES]`, **Neltharaku (`n08A`)** [SIMILAR: Nether Drake `n070`, here as a named hero with six spells] `[COLLIDES]`, **Eye of Grillok (`u018`)** [HAVE] (`Unit_EvilEye.mdx`).
- **Legion**: **Greater Doom Guard (`n04O`, 6)** [HAVE: our Doom Lord `n04O`, same abilities, other name] `[COLLIDES: Doom Lord]` (`Unit_GreaterDoomguard.mdx`), **Immol'thar (`n04R`)** [HAVE: Dire Maul Boss `nZjz`] (`Doomlord.mdx`), **Queen of Suffering (`n07B`)** [NEW] & **Maiden of Dominance (`n07D`)** [NEW] Tier-3 Demon Gate summons.

---

## 3. Reusable Game Mechanics & Tech Systems

| Mechanic | 24p Source | How It Works | SL Status & Reuse Potential |
|---|---|---|---|
| **Incompatible Branching Tier Researches** | `IncompatibleUpgrades/IncompatibleTierConfig.j` + `Researches/Stormwind/Tier*.j` (12 files) | Registers pairs/triples of mutually exclusive upgrades (e.g. Stormwind Champion Hall Tiers 1–3: *Battle Tactics* vs *Veteran Guard*, *Exploit Weakness* vs *Reflective Plating*, *Code of Chivalry* vs *Expedition Survivors*; Wizard's Sanctum Tiers 1–3: *Electric Strike* vs *Solar Flare*, *Mages of Stromgarde* vs *Honor Hold*, *Andromath* vs *Katrana Prestor*). Researching one locks out the sibling(s). | [HAVE] the system: `ResearchManager.RegisterIncompatibleSet` (Orcs, Sentinels, Tauren, Ironforge, every elite choice). Of the 12 Stormwind researches 4 exist (`TierCodeOfChivalry`, `TierExpeditionSurvivors`, `TierReflectivePlating`, `TierVeteranGuard`); the other pairs would be content, not code. |
| **Dynamic Mercenary / Vassal Liege System** | `MercenaryConditions/*MercFaction.j`, `Setup/MercenariesSetup/*.j` | Small non-capital factions (`Defias`, `Grimscale`, `Blackmane`) dynamically resolve `DetermineLiege()` across a priority list of quests/living factions, receive a `TeleportItemType` (`I00V` Staff of Teleportation), and set an `AbsenceResearch` when defeated/absent. | [NEW] the chain of lieges. `Conquest.cs` covers "serves whoever holds the seat". |
| **Structure Packing into Pack Kodos** | `Mechanics/Frostwolf/StructurePacking.j` | Nomad buildings can transform into moving Pack Kodos (`oosc`) displaying a `0.25x` overhead miniature of the packed building (`PackedBuildingEffect`) and carry a build ability to unpack the structure at a new location. | [NEW]. A strong idea for the Tauren or the Centaur. |
| **Artifact Titanforging** | `Researches/Ironforge/TitanforgeArtifact.j` | Completing `R08K` permanently **Titanforges** (upgrades stats/power of) whichever `Artifact` is in slot 0 of the researching hero/unit (or refunds cost if none held). | [HAVE] `Factions/Ironforge/Spells/TitanforgeArtifact.cs` (spell `A0T3`), in use at Ironforge. |
| **Unit Promotion Research (Unit Swap)** | `Researches/Lordaeron/VeteranFootmen.j` | Completing a research (`R00B`) sets base Footman limit to `-UNLIMITED` and unlocks `Veteran Footman` (`h029`) `UNLIMITED` — clean mid-game roster evolution without cluttering the barracks card. | [HAVE] `Factions/Lordaeron/Researches/VeteranFootmen.cs` is this very research. The pattern can be copied. |
| **Focal Demon Gate** | `Mechanics/Fel Horde/FocalDemonGate.j` | Lets a faction designate one Demon Gate as the **Focal Gate** so units trained at *any* Demon Gate spawn directly at the front-line Focal Gate. | [HAVE] `Factions/FelHorde/Mechanics/FocalDemonGate.cs`, buildable (`n0AP`). |
| **Black Empire Obelisk & Ny'alotha Portal Chain** | `Mechanics/BlackEmpire/BlackEmpireObelisk.j`, `ReturnToNyalotha.j`, `QuestItemObelisk.j` | Capturing/raising three world Obelisks opens persistent void portals linked back to Ny'alotha. | [NEW] the portals back to Ny'alotha. Twilight's Hammer has obelisks of another kind (`HourOfMadness.cs`). |
| **Deeprun Tram** | `Researches/Ironforge/DeeprunTram.j` | Research unlocks fast transit between Ironforge and Stormwind. | [HAVE] `Factions/Ironforge/Researches/DeeprunTram.cs` (`R014`). |

---

## 4. Reusable Custom Spells (`jass/Spells/`)

### A. The 15 spells of the first list: 3 are new, 12 are in our map

| Spell | 24p Source & IDs | Mechanic | In our map |
|---|---|---|---|
| **Reaping Hour** | `ReapingHour.j` (`A10N`) | Summons a formation of **7 spectral horsemen** spread across a `700`-wide line charging `1500` units forward at `250` speed, damaging every enemy struck within `50` radius of each horseman. | [HAVE] Apocalypse `A10N` of Arthas (`Spells/Apocalypse.cs`), the same spell with a new name |
| **Empower Intellect** | `EmpowerIntellect.j` (`B069`) | Passive/buff trigger: while unit holds buff `B069`, casting any spell refunds **75% of its mana cost**. | [NEW], low effort |
| **Illusionary Lance** | `IllusionaryLance.j` (`A0SF` / `A0SI`, on `U02A`) | On attack damage, **10% chance** (1% for illusions) to cast Wand of Illusion (`852274`) on the caster, spawning a fighting mirror clone. | [NEW], low effort |
| **Thunder Fists** | `Fel Horde/ThunderFists.j` (`A0LN` / `A024`, on `O01P`) | On attack damage, **15% chance** to proc Forked Lightning (`A024`) from the attacker onto the struck enemy. | [HAVE] our own version, `AZwn` / `AZw9` of Cho'gall (`TwilightHammerFaction.cs`) |
| **Consecration** | `Consecration.j` (`A0WE` / `S00H`) | AoE (`225` radius) holy burst dealing `60 * level` damage and applying Cripple (`S00H`) to all living enemies around the caster. | [HAVE] `A0WE`, Uther (`LordaeronSpells.cs`) |
| **Crippling Shout** | `CripplingShout.j` (`A0ZS` / `A0ZT`) | Large `700`-radius warcry casting Cripple (`A0ZT`) on all living enemies in range. | [HAVE] `TP07` (`FrostwolfSpells.cs`) |
| **Elune's Gaze** | `ElunesGaze.j` (`A0VX` / `A0VY`) | `350`-radius AoE invisibility cast (`A0VY`) on friendly units around target/caster. | [HAVE] `A00E` (`SentinelsSpells.cs`) |
| **Bombing Run** | `BombingRun.j` (`A0S5` / `A0S1`) | Temporary aerial bombardment toggle built on Locust Swarm (`A0S1`). | [HAVE] `A0S5` (`KultirasSpells.cs`) |
| **Scattershot** | `Kul'tiras/Scattershot.j` (`A0GP` / `A0GL`) | `250`-radius AoE thunderbolt (`A0GL`) stun/damage volley at target area. | [HAVE] `A0GP`, Lady Ashvane (`KultirasSpells.cs`) |
| **Seismic Shard** | `Seismic Shard.j` (`A0OD` / `A0OE`) | `250`-radius AoE stun/damage shard impact (`A0OE`, thunderbolt dummy). | [HAVE] `A0OD` (`SharedSpellSetup.cs`) |
| **Mass Anti-Magic Shell** | `MassAMS.j` (`A099` / `A0JN`) | `200`-radius AoE casting Anti-Magic Shell (`A0JN`) on all nearby allies. | [HAVE] `A099` (`WarsongSpells.cs`) |
| **Mass Ice Armor** | `MassIcearmor.j` (`A0H3` / `A0H6`) | `400`-radius AoE casting Frost Armor (`A0H6`) on all nearby allies. | [NEW], but close to Kel'Thuzad's Mass Frost Armor `A13R` |
| **Mass Banish** | `Quel'thalas/MassBanish.j` (`A0FD` / `A0FE`) | `250`-radius AoE casting Banish (`A0FE`) on all enemies in the zone. | [HAVE] `A0FD` Kael'thas, `MD29` Za'qul |
| **Recurrent Flame Strike** | `Quel'thalas/RecurrentFlameStrike.j` (`A04H` / `A0F9`) | Drops a `14 s` zone that periodically casts Flame Strike (`A0F9`) every `7 s` at the target spot. | [HAVE] Resurgent Flame Strike `A04H`, Kael'thas (`SunfurySpells.cs`) |
| **Summon Granite Golems** | `SummonGraniteGolems.j` (`A0EP` / `nggr`) | Summons **4 Granite Golems** in a `400`-radius ring (`45°` offset) around the caster for `60 s`. | [HAVE] `A0EP`, Sunwell (`QuelthalasSpells.cs`) |

### B. 24p Spells Already Present in WL / Shattered Legacies (for reference)
Already implemented in `src/WarcraftLegacies.Source/` (no need to re-port): `ElectricStrike`, `ExactJustice`, `Execute` (`Warsong` / `BlackEmpire`), `InspireMadness`, `MassEnrage` (`A0QK`), `MassSimulacrum`, `SiphoningRitual`, `SolarJudgement`, `StormEarthAndFire`, `WarglaivesOfAzzinoth`, `BurningVengeance` / `TakeVengeance` (Maiev `VengeanceTrait`), and `ThunderClap` / `WarStomp*` variants.
