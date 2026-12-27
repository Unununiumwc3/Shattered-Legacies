# 24p Reusable Asset Index (GENERATED -- `tools/shattered-legacies/content/index_24p_assets.py`)

Descriptive, deduplicated catalog of models, icons/symbols, textures, and audio in `mapdata/WarcraftLegacies24p/`
compared against `mapdata/WarcraftLegacies/`. Companion machine-searchable table: `24p_assets.tsv`.
Visual descriptions for all 50 new-OID icons, 50 cryptic shared-unused icons, and vague/unreferenced models are
stored in `tools/shattered-legacies/content/24p_visual_notes.json`.

## Summary

- **24p `Imports/` total**: `2944` files (vs `4342` in `main`)
- **Identical at same path**: `2493` files (of which **`271`** `BTN`/`PASBTN` icons are currently **unused** in `main` JSONs)
- **Exact byte-identical duplicates under a different path** (`same_oid_dup`): **`126`** files -- **do not re-import**
- **24p-only new-OID non-portrait `.mdx` models**: **`184`** (all **Classic MDX v800**, `19` flagged as probable older/alternate versions of existing `main` models; `167` self-contained textures, `17` require 24p-only `.blp` textures)
- **24p-only new-OID portraits**: `16` `.mdx`
- **24p-only new-OID icons**: **`50`** `BTN`/`PASBTN` (plus `47` `DISBTN` companions)
- **24p-only textures / diff-OID textures**: `15` new + `1` diff-OID (`CW_Galen_Trollbane.blp`)
- **24p-only audio themes**: `10` `.mp3`
- **Duplicate-ID trap count**: `410` `UnitData`/`AbilityData` IDs exist in BOTH maps with **different names/models** (always allocate a fresh `?Za?` ID when importing -- never assume a 24p ID matches `main`!).

## 1. New-OID 24p Icons & Symbols (50 -- all visually verified)

| File | Descriptive Name | Visual Description | DISBTN | Tags | Used by (24p) |
|---|---|---|---|---|---|
| `BTNAllianceTransporter.blp` | Alliance Sailing Transport Ship | Red-and-white striped square-sail wooden transport ship with red hull trim | yes | `ship,alliance,human,transport` | U:hbot Alliance Transport Ship (Alliance) [ID_COLLISION main=Transport Ship] |
| `BTNAltarOfBlood.blp` | Altar of Blood / Fel Orc Shrine | Dark stone altar with glowing green cauldron, torches, and horned skulls | yes | `building,altar,orc,fel,horde,unreferenced` | (unreferenced in 24p JSONs) |
| `BTNBallista2.blp` | Heavy Wooden Ballista / Scorpion | Wooden siege bolt-thrower with taut rope bowstring and iron-tipped spear | yes | `siege,ballista,lordaeron,human` | U:e017 Scorpion (lordaeron) |
| `BTNBanditMercenaryFort.blp` | Mercenary Siege Camp / Fort | Fortified stone wall compound with orange canvas tents and wooden tower | yes | `building,fort,camp,bandit,mercenary,human` | U:h094 Siege Camp (lord) [ID_COLLISION main=Siege Workshop] |
| `BTNBanditWarrior.blp` | Bearded Human Bandit / Stromgarde Warrior | Stern bearded man in iron open-face helm with brown mustache | yes | `hero,unit,human,bandit,stromgarde,warrior` | U:H00Z Crown Prince of Stromgarde (Stormwind) |
| `BTNBlackEmpireAncientLibraryOfForbiddenKnowledge.blp` | Black Empire Forbidden Library | Dark stone stepped temple with glowing violet crystal spires and blue roof dome | yes | `building,oldgods,blackempire,yogg,library` | U:n0B3 Library of Forbidden Knowledges (Yogg) [ID_COLLISION main=Shadow Lair] |
| `BTNCastle1.blp` | Medieval Tier 1: Thatched Cottage / Guard Post | Simple timber-and-stone cottage with bright yellow thatched roof | yes | `building,human,tier1,village,scarlet` | U:h097 Guard Post (Scarlet) |
| `BTNCastle2.blp` | Medieval Tier 2: Wooden Palisade Camp | Thatched cottage encircled by a circular wooden palisade wall | yes | `building,human,tier2,camp,scarlet` | U:h09M Training Camp (Scarlet) |
| `BTNCastle3.blp` | Medieval Tier 3: Blue-Roofed Fortified Gatehouse | Two blue-roofed stone towers joined by a walled wooden courtyard gate | yes | `building,human,tier3,fort,scarlet` | U:h09N Palisade Fort (Scarlet) |
| `BTNCastle4.blp` | Medieval Tier 4: Stone Keep with Watchtower | Grey stone keep with blue pitched roof and tall flanking watchtower | yes | `building,human,tier4,keep,scarlet` | U:h09P Scarlet Keep (Scarlet) [ID_COLLISION main=Longbowman] |
| `BTNCastle5.blp` | Medieval Tier 5: Twin-Turret Blue Castle | Walled stone fortress with two tall blue-coned turrets and central hall | yes | `building,human,tier5,castle,scarlet` | U:h09O Crimson Castle (Scarlet) [ID_COLLISION main=Control Point Defender] |
| `BTNCastle6.blp` | Medieval Tier 6: Grand Multi-Tower Fortress | Massive multi-tower grey stone citadel with blue slate roofs and arched gate | yes | `building,human,tier6,citadel,scarlet` | U:h09Q Royal Fortress (Scarlet) [ID_COLLISION main=Crimson Commander] |
| `BTNChaosBerserker.blp` | Fel / Chaos Troll Berserker | Red-skinned forest troll face with mohawk, glowing eyes, and white tusks | yes | `unit,troll,fel,chaos,berserker,unreferenced` | (unreferenced in 24p JSONs) |
| `BTNDanath.blp` | Danath Trollbane Portrait | Rugged brown-haired bearded human commander portrait with warm lighting | yes | `hero,human,danath,stromgarde,alliance` | U:h03W Danath Trollbane (Arathor-Demi) [ID_COLLISION main=Control Point Defender] |
| `BTNDoomlord.blp` | Crimson Horned Demon Beast (Immol'thar) | Snarling red-skinned horned demon hound/beast with jagged white fangs | yes | `boss,demon,legion,immolthar` | U:n04R Immol'thar [ID_COLLISION main=Icecrown Citadel] |
| `BTNFootman Lordaeron_HD.blp` | Lordaeron Veteran Footman Helm | Silver-steel great helm with T-visor and gold-trimmed shoulder pauldrons | yes | `unit,human,lordaeron,footman,elite` | U:h029 Veteran Footman (Lordaeron); U:R00B Veteran Footmen (Lordaeron) |
| `BTNFrosty.blp` | Frost-Clad Runeblade (Passive Border) | Silver sword crackling with bright icy-blue frost lightning aura (passive border) [no DISBTN in 24p] | no | `ability,passive,frost,sword,scourge,dk` | A:A04M The Power of Frostmourne (Red - Lich King, DK Arthas, Purple - King Arthas) |
| `BTNGreaterDoomguard.blp` | Blue-Skinned Greater Doomguard | Blue-skinned horned Doomguard demon with glowing green eyes and golden armor | yes | `unit,demon,legion,doomguard` | U:n04O Greater Doom Guard (Legion) [ID_COLLISION main=Doom Lord] |
| `BTNHeroDeathKnightR.blp` | White-Haired Death Knight (Purple Eyes) | Pale bearded Death Knight with swept white hair and glowing violet eyes | yes | `hero,undead,scourge,deathknight` | U:U00A Scourge Commander (Scourge) |
| `BTNHeroRanger.blp` | Blue-Hooded High Elf Ranger | Blonde female elf ranger in blue hood with dark green cheek markings | yes | `hero,elf,ranger,highelf,unreferenced` | (unreferenced in 24p JSONs) |
| `BTNHeroVarianWrynn.blp` | Varian Wrynn Portrait | Square-jawed brown-haired human king with diagonal nose scar | yes | `hero,human,stormwind,varian` | U:H00R King of Stormwind (Dark Green); A:A0J0 Stormwind selection (faction select) [ID_COLLISION main=Mass Ice Lance] |
| `BTNHighborneWarMage.blp` | Highborne War Mage | Purple-skinned male Highborne elf with white hair and glowing pale eyes | yes | `unit,elf,nightelf,highborne,mage` | U:nnmg Redeemed Highborne (Sentinels) |
| `BTNHumanFootman.BLP` | Bearded Stormwind Footman / Knight | Blonde-bearded human soldier wearing steel open-faced helm | yes | `unit,human,stormwind,footman,knight` | U:h054 Stormwind Knight (Arathor); U:R030 Code of Chivalry (Arathor-T3) |
| `BTNHumanKnight.BLP` | Steel-Visored Stormwind Champion | Heavy steel nose-guard knight helmet with blue-gold pauldrons | yes | `unit,human,stormwind,champion,elite` | U:h05F Stormwind Champion (Stormwind - Elite) |
| `BTNIllidariOrcBarracks.blp` | Illidari Fel Orc Proving Grounds | Spiked purple-and-gold domed Outland orc barracks structure | yes | `building,felhorde,illidari,barracks` | U:n08H Illidari Proving Grounds (Illidari) |
| `BTNMalygos.blp` | Malygos Humanoid Aspect Portrait | White-bearded elf/dragon aspect with blue arcane runes and glowing cyan eyes | yes | `hero,dragon,blue,malygos,nexus` | U:U026 Aspect of Magic (nexus) [ID_COLLISION main=Matriarch of House Waycrest] |
| `BTNMirjana.blp` | Noblewoman Portrait (Katrana Prestor) | Dark-haired human noblewoman with gold headband and green velvet gown | yes | `hero,unit,human,katrana,onyxia,stormwind` | U:n06F Katrana Prestor (Arathor-Demi) [ID_COLLISION main=Silvermyst Island]; U:R03Y Katrana Prestor Aid (Arathor-T3) |
| `BTNNightsaber.blp` | Night Elf Male Warrior Portrait | Purple-skinned male night elf with silver crescent brow mark and glowing blue eyes | yes | `unit,nightelf,sentinel,warrior` | U:h08V Nightsaber Knight (sentinel) [ID_COLLISION main=Glaive Maiden] |
| `BTNNobbyMansionArcaneAcademy.blp` | Gothic Stone Arcane Academy (NobbyMansion) | Grey stone domed academy building with arched windows (Stormwind/Gilneas set) | yes | `building,human,stormwind,gilneas,magic,nobbymansion` | U:n07T Royal Treasury (Stormwind) [ID_COLLISION main=Auction House] |
| `BTNNobbyMansionArcaneTower.blp` | Gothic Arcane Spire Tower (NobbyMansion) | Grey stone spire topped with floating glowing blue arcane orb | yes | `building,tower,human,stormwind,arcane,nobbymansion` | U:h06Z Improved Arcane Tower (stormwind); U:h06Y (stormwind) |
| `BTNNobbyMansionBarracks.blp` | Gothic Stone Barracks (NobbyMansion) | Multi-story dark-roofed stone barracks hall with courtyard | yes | `building,barracks,human,stormwind,nobbymansion` | U:h05E Nethergarde Barracks (Arathor); U:h06E (stormwind) |
| `BTNNobbyMansionBlacksmith.blp` | Gothic Stone Blacksmith (NobbyMansion) | Grey stone forge house with tall square chimney and courtyard | yes | `building,research,human,stormwind,nobbymansion` | U:h06F (stormwind) |
| `BTNNobbyMansionCannonTower.blp` | Gothic Cannon Tower (NobbyMansion) | Stone cylindrical tower housing a massive brass siege cannon barrel | yes | `building,tower,siege,human,stormwind,nobbymansion` | U:h071 Improved Cannon Tower (stormwind); U:h025 Stormwind Cannon; U:h06X (stormwind) |
| `BTNNobbyMansionCastle.blp` | Gothic Grand Castle (NobbyMansion) | Sprawling grey stone cathedral-castle with dark green slate spires | yes | `building,castle,human,stormwind,nobbymansion` | U:h00X Stormwind Keep (Dark Green); U:h06N (Stormwind); U:h02V Stromgarde Keep (Dark Green) |
| `BTNNobbyMansionFarm.blp` | Gothic Stone House / Farm (NobbyMansion) | Steep-roofed grey stone townhouse cottage | yes | `building,farm,human,stormwind,nobbymansion` | U:h072 (stormwind) |
| `BTNNobbyMansionGryphonAviary.blp` | Gothic Gryphon Aviary (NobbyMansion) | White stone perch tower with armored white gryphon | yes | `building,flyer,human,stormwind,nobbymansion` | U:hgra (ironforge) |
| `BTNNobbyMansionGuardTower.blp` | Gothic Guard Tower (NobbyMansion) | Stone watchtower with octagonal orange-trimmed roof and arrow slits | yes | `building,tower,human,stormwind,nobbymansion` | U:h03X Sentinel Tower (Arathor); U:h070 Improved Guard Tower (stormwind); U:h06W (stormwind) |
| `BTNNobbyMansionKeep.blp` | Gothic Stone Keep (NobbyMansion) | Tier 2 fortified stone manor keep with pointed slate roofs | yes | `building,keep,human,stormwind,nobbymansion` | U:h06M (stormwind) |
| `BTNNobbyMansionScoutTower.blp` | Gothic Scout Tower (NobbyMansion) | Crenellated round stone watchtower flying a small pennant | yes | `building,tower,human,stormwind,nobbymansion` | U:h06V (stormwind) |
| `BTNNobbyMansionShipyard.blp` | Gothic Stone Shipyard (NobbyMansion) | Fortified harbor building with green-roofed tower and wooden pier | yes | `building,shipyard,human,stormwind,nobbymansion` | U:h06D Royal Harbour (stormwind) |
| `BTNNobbyMansionTownHall.blp` | Gothic Town Hall / Cathedral (NobbyMansion) | Tall grey stone hall with steep green spire roof and arched door | yes | `building,townhall,human,stormwind,nobbymansion` | U:h09K Howling Oak (Gilneas; U:h09L Crimson Cathedral (Stormwind); U:h00N Goldshire (Stormwind); +3 more |
| `BTNNobbyMansionWorkshop.blp` | Gothic Siege Workshop (NobbyMansion) | Stone-and-iron workshop with roofed bay and crane/gear | yes | `building,workshop,siege,human,stormwind,nobbymansion` | U:h06A Smitty (stormwind) [ID_COLLISION main=Smithy] |
| `BTNParagon_by67chrome.blp` | Plumed Steel Knight Helm (Herod / Paragon) | Riveted dark steel closed knight visor helm with purple crest and gold trim | yes | `hero,unit,human,scarlet,paladin,knight` | U:h09H Scarlet Champion Herod (Scarlet) [ID_COLLISION main=Walker] |
| `BTNRomanCatapult.blp` | Wooden Mangonel / Onager Catapult | Timber torsion-arm catapult frame with sling on dark background | yes | `siege,catapult,lordaeron,human` | U:o02F Mangonel (lordaeron) |
| `BTNSiegeCannon.blp` | Heavy Brass Siege Cannon / Bombard | Large brass-and-iron wheeled cannon barrel angled upward | yes | `siege,cannon,scarlet,human` | U:o01A Cannon (kultiras); U:o04C Bombard (scarlet) [ID_COLLISION main=Seraphim] |
| `BTNSniper2.blp` | Hooded Orange-Eyed Insectoid / Shadow Ambush (Silithid Reaver) | DECEPTIVE NAME: dark cowled silhouette with glowing orange insectoid eyes (NOT a rifleman) | yes | `unit,aq,silithid,oldgods,shadow,deceptive_name` | U:o00L Silithid Reaver (C'thun Silithid Reaver) [ID_COLLISION main=Crematogaster] |
| `BTNSylvanusRedRunner.blp` | Crimson-Hooded Blood Elf Ranger | Blonde female elf ranger in red-and-gold trimmed hood | yes | `unit,hero,bloodelf,quelthalas,ranger` | U:n09S Blood Elven Ranger (Quel'Thalas) [ID_COLLISION main=Centurion] |
| `BTNTaint.blp` | Toxic Green Fel/Plague Flame | Swirling bright neon-green poisonous smoke and candle/rune flame | yes | `ability,fel,plague,poison,corrupt,undead` | A:A0N8 Corrupt (forsaken) [ID_COLLISION main=Citadel Shield] |
| `BTNuther......blp` | Older Bearded Paladin Portrait (Uther) | White-bearded human paladin with glowing blue eyes and silver armor | yes | `hero,human,lordaeron,paladin,uther` | U:Huth Leader of the Silver Hand (Lordaeron) |
| `BTN_EyeOfShadows.blp` | Violet Arcane / Shadow Slit Eye | Glowing purple vertical slit eye crackling with dark violet lightning | yes | `ability,shadow,void,legion,oldgods,vision` | A:A0WB Sight of Sargeras (Legion-Dreadlord); A:A04Z Nether's Eye (void hunter) |

## 2. Cryptic Shared-Unused Icons (50 visually decoded of 271)

These icons already exist in `mapdata/WarcraftLegacies/Imports/` (same hash as 24p) but are **not referenced by any `main` JSON** -- ready to reuse immediately with zero file copies. All 271 are in `24p_assets.tsv` (`category=icon_shared_unused`).

| File | Descriptive Name | Visual Description | Tags | Used by (24p) |
|---|---|---|---|---|
| `BTN_cr_BagLEFT.blp` | Gold Coin Sacks Transfer Arrow | Three tied cloth money bags with a curved blue left-pointing arrow | `ability,economy,gold,trade,goblin,ui` | (unreferenced in 24p JSONs) |
| `BTN_cr_Glimpse of Madness.blp` | Psychic Starburst Eye (Glimpse of Madness) | Blue-lit face with white-gold psychic starburst exploding over one eye | `ability,void,oldgods,madness,psychic` | (unreferenced in 24p JSONs) |
| `BTN_cr_HOODEDI.blp` | Scarred Crimson-Hooded Ranger/Assassin | Dark-skinned scarred human face under a crimson-bordered grey hood | `unit,hero,scarlet,archer,assassin` | U:h09X Mounted Archer (Scarlet) [ID_COLLISION main=Shipyard] |
| `BTN_CR_TIDE_weir.blp` | Teal Water Spirit Silhouette | Dark humanoid silhouette emerging from glowing teal-green swirling ocean waves | `ability,water,naga,elemental,tide` | (unreferenced in 24p JSONs) |
| `BTN_cr_Warp2.blp` | Golden Portal on Purple Rune Circle | Fiery golden warp rift rising from a glowing magenta arcane floor circle | `ability,teleport,portal,arcane,void` | (unreferenced in 24p JSONs) |
| `BTNAbomEat.blp` | Bloody Jagged Fangs / Cannibalize Bite | Close-up of blood-stained monstrous teeth and stitched jaws | `ability,undead,scourge,cannibalize,bite` | (unreferenced in 24p JSONs) |
| `BTNAdept 003.blp` | Glowing Red-Runed Scroll | Unrolled parchment scroll inscribed with bright red glowing runes | `upgrade,item,scroll,magic,caster` | (unreferenced in 24p JSONs) |
| `BTNak1e.blp` | Fire-and-Frost Crossed Swords Clash | Glowing fiery orange sword clashing diagonally with icy blue blade | `ability,weapon,fire,frost,combat` | (unreferenced in 24p JSONs) |
| `BTNAlleriaWindrunnerOld.blp` | Alleria Windrunner Classic Portrait | Blonde high elf archer with blue war-paint across cheek and gold circlet | `hero,highelf,ranger,alleria` | (unreferenced in 24p JSONs) |
| `BTNalliance.blp` | Golden Diplomacy Handshake | Two hands clasping in a warm golden handshake | `ability,diplomacy,alliance,pact,ui` | A:A0IG Join the Alliance (Faction event) |
| `BTNAna.blp` | Pale Horned Dreadlord Portrait (Anetheron) | Grey-skinned horned Nathrezim dreadlord with glowing yellow eyes | `hero,demon,legion,dreadlord` | (unreferenced in 24p JSONs) |
| `BTNBaine.blp` | Tauren Chieftain Portrait (Baine) | Brown-furred tauren with gold nose ring, horns, and glowing purple eyes | `hero,tauren,horde,baine` | (unreferenced in 24p JSONs) |
| `BTNBlackpyro tyrant.blp` | Spiked Dark Demon Skull with Red Plumes | Horned black-and-white demonic mask with glowing red-violet fire plumes | `hero,boss,demon,fire,oldgods` | (unreferenced in 24p JSONs) |
| `BTNBolster.blp` | Radiant Holy Cross Aura Figure | Silhouette standing in golden light with glowing holy cross on chest | `ability,holy,paladin,buff,lordaeron` | (unreferenced in 24p JSONs) |
| `BTNChaosOrb.blp` | Swirling Fel Green Orb | Spinning emerald-green fel energy vortex sphere | `ability,item,fel,chaos,orb,legion` | (unreferenced in 24p JSONs) |
| `BTNCoD.blp` | Flame-Outlined Hooded Cultist (Cult of the Damned) | Dark hooded silhouette with glowing red eyes ringed in orange fire | `ability,unit,undead,cult,scourge,twilight` | (unreferenced in 24p JSONs) |
| `BTNCrowley.blp` | Mustachioed Human Nobleman (Darius Crowley) | Brown-haired mustachioed human lord portrait in fur-trimmed collar | `hero,human,gilneas,crowley` | (unreferenced in 24p JSONs) |
| `BTNDarkKael.blp` | Frost-Eyed Pale Elf (Dark Kael'thas) | Pale white-haired elf snarling with bright cyan glowing eyes | `hero,elf,undead,frost,dk` | (unreferenced in 24p JSONs) |
| `BTNDH_Revive.blp` | Golden Radiant Resurrection / Ascension | Glowing golden humanoid figure rising with arms outstretched in sunbeams | `ability,holy,revive,resurrection,buff` | B:B07I |
| `BTNDKArthas.blp` | Death Knight Arthas Portrait | Pale gaunt white-haired Arthas in dark runed plate armor | `hero,undead,scourge,arthas,deathknight` | (unreferenced in 24p JSONs) |
| `BTNDread.blp` | Venom-Green Screaming Skull | Glowing toxic-green skeletal skull surrounded by grasping hands | `ability,undead,plague,fear,dread` | A:A050 Consume (void Hunter) |
| `BTNDwarve Shaman.blp` | Yellow-Hooded Dwarf Shaman | White-bearded dwarf wearing a mustard-yellow hood (Wildhammer/shaman) | `unit,hero,dwarf,shaman,ironforge` | (unreferenced in 24p JSONs) |
| `BTNfinger of death .blp` | Green-Clawed Hooded Necromancer | Dark cowled wraith reaching forward with a glowing green necrotic hand | `ability,undead,necromancer,death,shadow` | (unreferenced in 24p JSONs) |
| `BTNFlash.blp` | Bright Blue-White Arcane/Lightning Flash | Blinding white-blue electrical burst radiating lightning arcs | `ability,arcane,lightning,flash,stun` | A:A0JD EMP (Yellow - Dwarven Engineer) |
| `BTNgoblet of fire.blp` | Blue-Flaming Golden Goblet | Ornate gold chalice overflowing with radiant icy-blue magical mist | `item,goblet,arcane,mana,frost` | (unreferenced in 24p JSONs) |
| `BTNHodir.blp` | Frost Giant / Titan Keeper Portrait (Hodir) | Pale icy-blue bearded giant/keeper portrait with frosted armor | `hero,titan,frost,northrend,hodir` | (unreferenced in 24p JSONs) |
| `BTNHoly Ban.blp` | Golden Light Beam Banish | Dark silhouette struck by blinding golden radiant light rays | `ability,holy,banish,smite,paladin` | (unreferenced in 24p JSONs) |
| `BTNHyper.blp` | Crazed Blue Gremlin / Ghoul Face (Passive) | Snarling blue pointy-eared goblin/ghoul with glowing red eyes (passive border) | `ability,passive,frenzy,goblin,undead` | (unreferenced in 24p JSONs) |
| `BTNInfected Wounds.blp` | Purple Shadow-Clawed Zombie Hand (Passive) | Decayed clawed arm dripping violet shadow corruption (passive border) | `ability,passive,undead,poison,disease` | (unreferenced in 24p JSONs) |
| `BTNJergosh.blp` | Purple-Hooded Orc Warlock (Jergosh) | Green-skinned orc in dark purple warlock hood with glowing yellow eyes | `hero,orc,warlock,fel,horde` | U:O05O Ragefire Warlock (Warsong) |
| `BTNJolt.blp` | Electrified Blue Warhammer | Hammer head crackling with bright blue lightning bolts | `ability,lightning,hammer,dwarf,shaman` | U:R05P Tinkerer Adept Training (Ironforge) |
| `BTNJudgment.blp` | Golden Flaming Greatsword (Judgment) | Ornate upright greatsword blazing with radiant golden holy fire | `ability,holy,paladin,sword,judgment` | (unreferenced in 24p JSONs) |
| `BTNkazz.blp` | Red Fel Demon Portrait (Kazzak) | Crimson-skinned horned demon side profile with glowing green eyes | `hero,demon,legion,kazzak` | (unreferenced in 24p JSONs) |
| `BTNLoathe.blp` | Purple Shadow Tentacles & Red Thorn | Dark violet shadow tendrils coiling around a crimson thorn/eye | `ability,shadow,void,oldgods,curse` | B:B095 |
| `BTNMagician.blp` | Pointed-Hat Wizard Portrait | White-bearded human mage wearing wide-brimmed blue-gold wizard hat | `hero,unit,human,mage,dalaran` | U:h05X High Sorcerer Andromath (Arathor-Demi) [ID_COLLISION main=Control Point Defender]; U:R03X High Sorcerer Andromath Aid (Arathor-T3) [ID_COLLISION main=Conjurers] |
| `BTNmedkit.blp` | Red First-Aid Medkit Box | Simple flat red rectangular medkit/cross graphic | `item,heal,modern,ui` | A:A0TX Field Medkit (muskateer) [ID_COLLISION main=Innervate] |
| `BTNMograine.blp` | Brown-Bearded Paladin Portrait (Mograine) | Fierce brown-bearded human paladin with silver-blue pauldrons | `hero,human,lordaeron,scarlet,mograine` | (unreferenced in 24p JSONs) |
| `BTNoverlord.blp` | Horned Red Fel Orc Overlord | Roaring red-skinned chaos orc wearing horned flame-crested iron helm | `hero,felhorde,orc,overlord` | B:B07S Overlord's Endurance Aura |
| `BTNPigHead.blp` | Roast Pig with Apple in Mouth | Cooked pink roast pig head with red apple on garnished green platter | `item,food,tavern,feast` | (unreferenced in 24p JSONs) |
| `BTNPTMOON.blp` | Silver-Haired Night Elf Priestess | Pale purple female night elf with dark silver crown and glowing eyes | `hero,unit,nightelf,priestess,sentinel` | (unreferenced in 24p JSONs) |
| `BTNRagnaB1.blp` | Fiery Meteor / Burning Fist Silhouette | Black silhouette of a flame-shaped fist/meteor framed in bright orange fire | `ability,fire,ragnaros,elemental` | A:A0VU Magma Blast (Ragnaros) |
| `BTNRagnaB2.blp` | Blazing Steel Warhammer | Heavy silver-grey warhammer glowing with fiery orange aura | `ability,item,fire,hammer,ragnaros,dwarf` | A:A0W9 Elemental Fire (Ragnaros) [ID_COLLISION main=Death Pact]; B:B0AA (DoT) |
| `BTNRegalia.blp` | Crimson-and-Gold Plate Armor Shoulders | Close-up of glossy red-and-gold trimmed paladin/blood-elf armor helm & pauldron | `upgrade,item,armor,bloodelf,scarlet` | (unreferenced in 24p JSONs) |
| `BTNReginald.blp` | Grey-Bearded Veteran Knight (Reginald Windsor) | Weathered grey-bearded human veteran in dark steel armor | `hero,human,stormwind,reginald` | U:h03F Reginald Windsor (Arathor-Demi) [ID_COLLISION main=Control Point Defender] |
| `BTNRoar.blp` | Roaring Bear in Firelight | Fierce brown bear roaring upward amid glowing orange embers | `ability,beast,bear,roar,druid,furbolg` | A:A0ZS Crippling Shout (Frostwolf) [ID_COLLISION main=Multishot]; B:B083 |
| `BTNSwarm.blp` | Green Swarm of Bats / Locusts | Black flying bats/insects silhouetted over bright toxic green mist | `ability,undead,swarm,plague,cryptlord` | (unreferenced in 24p JSONs) |
| `BTNTriclyde.blp` | Three-Headed Red Hydra / Serpent | Three crimson scaled reptilian serpent heads snapping together | `unit,boss,hydra,naga,beast` | A:A0HB Multiple Heads (Warsong - Gahz'rilla) |
| `BTNTruck.blp` | Industrial Steam/Goblin Truck | Smoky dark iron wheeled cargo truck/wagon with exhaust chimney | `unit,goblin,kezan,mechanical,siege` | (unreferenced in 24p JSONs) |
| `BTNWaygate1.blp` | Twin-Spire Arcane Waygate | Stone portal gate flanked by twin spires under a glowing blue ring | `building,portal,dalaran,arcane` | U:n06J Sentinel Outpost (Sentinels); U:n06P Sentinel Enclave (Sentinels); U:n06O Sentinel Embassy (Sentinels) |

## 3. Probable Older / Alternate Versions of Existing `main` Models (19)

Different LFS hash from `main`, but high filename/asset similarity -- compare before importing so we don't duplicate an asset `main` already updated.

| 24p Model | Likely `main` Counterpart | MDX Info | Used by (24p) |
|---|---|---|---|
| `war3mapImported/ArcaneWave.mdx` | `war3mapImported/ArcaneGlaive_2.mdx` | v800 / 66 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/AuraDemonRunes_Fixed.mdx` | `war3mapImported/AuraDemon_Fixed.mdx` | v800 / 1 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Building_NyAlothaObelisk.mdx` | `war3mapImported/Building_NyAlothaObeliskFix.mdx` | v800 / 604 tris / 5 anims / self-contained tex | U:n0BA Ny'alotha Obelisk |
| `war3mapImported/Doomlord.mdx` | `war3mapImported/HeroDoomLord.mdx` | v800 / 1118 tris / 17 anims / self-contained tex | U:n04R Immol'thar [ID_COLLISION main=Icecrown Citadel] |
| `war3mapImported/Effect_DalaranPortal.mdx` | `war3mapImported/Building_DarkPortal.mdx` | v800 / 26 tris / 3 anims / self-contained tex | U:n03A Dalaran Dungeons [ID_COLLISION main=Nath'raxas Hold] |
| `war3mapImported/ForestTrollBearRider.mdx` | `war3mapImported/ForestTrollBerserker.mdx` | v800 / 1279 tris / 14 anims / self-contained tex | U:o02K Bear Rider (warsong) |
| `war3mapImported/Glaive Missile.mdx` | `war3mapImported/BEGlaiveMissile.mdx` | v800 / 110 tris / 3 anims / self-contained tex | U:e00S Glaive Warrior (Sentinels) |
| `war3mapImported/GoldenKnight.mdx` | `war3mapImported/Golden Light.mdx` | v800 / 839 tris / 12 anims / needs 24p tex: GoldenGuardArmour.blp | U:h0A3 Lancer (argent) |
| `war3mapImported/Hero_Khadgar.mdx` | `Hero_Khadgar.mdx` | v800 / 1445 tris / 20 anims / self-contained tex | U:h02B Arcane Phantom (Khadgar); U:H05Y Lord Wizard (Stormwind) |
| `war3mapImported/HumanTransportShip.mdx` | `war3mapImported/Unit_HumanTransportShip.mdx` | v800 / 312 tris / 4 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/King Varian Wrynn1.mdx` | `King Varian Wrynn.mdx` | v800 / 1438 tris / 16 anims / needs 24p tex: VarianWrynn.blp | U:H00R King of Stormwind (Dark Green) |
| `war3mapImported/Lightnings Long.mdx` | `war3mapImported/Lightning.mdx` | v800 / 112 tris / 7 anims / self-contained tex | U:h03C Lightning Bolt (illidan cine) [ID_COLLISION main=Black Rook Hold] |
| `war3mapImported/Mograine.mdx` | `war3mapImported/Morgraine.mdx` | v800 / 918 tris / 14 anims / self-contained tex | U:h092 Order Inquisitor (Lordaeron) |
| `war3mapImported/NerubianArcaneSanctum.mdx` | `war3mapImported/Building_DalaranArcaneSanctum.mdx` | v800 / 2935 tris / 6 anims / self-contained tex | U:o00D Pyramid (C'thun Building) |
| `war3mapImported/NightFlyer(Purple).mdx` | `war3mapImported/NightFlyerPurpleSmall.mdx` | v800 / 389 tris / 10 anims / self-contained tex | U:o04Z Flying Horror (yogg) |
| `war3mapImported/OrmanOfStromgardeV1.01.mdx` | `FootmanStromgardeV1_04.mdx` | v800 / 608 tris / 17 anims / self-contained tex | U:H00Z Crown Prince of Stromgarde (Stormwind) |
| `war3mapImported/SpiritDragonMissile_Fixed.mdx` | `war3mapImported/SpiritDragonMissile(Azure).mdx` | v800 / 330 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Unit_DarkIronShadowCaster.mdx` | `war3mapImported/Unit_DarkIronCaster.mdx` | v800 / 515 tris / 12 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/WorgenHunter.mdx` | `war3mapImported/OrderHunter.mdx` | v800 / 1188 tris / 10 anims / self-contained tex | U:O038 Worgen Blood Shaman (worgen Hero) |

## 4. New-OID 24p Unit & Hero Models (71)

| 24p Model | Descriptive Name | Description & Notes | MDX Info | Used by (24p) |
|---|---|---|---|---|
| `FootmanBanditV1.00.mdx` | Bladesman (Stormwind) | Soldier of Arathor, ready to defend his nation. Abilities:/R Defend, Combat Experience Can Learn:/R Runic Strength Attac | v800 / 479 tris / 18 anims / self-contained tex | U:h02O Bladesman (Stormwind) |
| `GeneralV2.06.mdx` | Stormwind Champion (Stormwind - Elite) | Icon: Heavy steel nose-guard knight helmet with blue-gold pauldrons | v800 / 828 tris / 20 anims / self-contained tex | U:h05F Stormwind Champion (Stormwind - Elite) |
| `Hero_LichKing.mdx` | hllh (Tier 1 Patron) | unit or hero (Lich King) | v800 / 741 tris / 18 anims / self-contained tex | U:n0D5 hllh (Tier 1 Patron) |
| `Infernal FerSZ.mdx` | Storm/Rock Infernal Golem (Unreferenced) | Large 2,329-tri rock-and-lightning Infernal golem unit with full Walk/Attack/Death animations | v800 / 2329 tris / 10 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `RiflemanKulTirasV1.06.mdx` | Navy Snipers (Kul Tiras) | Short range powerful sharpshooter. Abilities:/R Ensnare Attacks land and air units. | v800 / 529 tris / 13 anims / self-contained tex | U:h06J Navy Snipers (Kul Tiras) [ID_COLLISION main=Navy Sniper] |
| `Thane_BoneHorn.mdx` | Baelgun Flamebeard (Khaz Modan-Demi) | Second in command of Muradin's expedition force, Baelgun is a stout scout of bristling fire and wily leadership. | v800 / 1206 tris / 13 anims / self-contained tex | U:h01M Baelgun Flamebeard (Khaz Modan-Demi) |
| `war3mapImported/altpeon.mdx` | altpeon | Hard working, back breaking laborer. Abilities: Repair, Gather Attacks land units and trees. | v800 / 571 tris / 22 anims / self-contained tex | U:o04L (Warsong, Worker) |
| `war3mapImported/ArchBishopV1.00.mdx` | Grand Inquisitor Isilien (scarlet) | Healer demi-hero. Has Restoration Aura and can cast Greater Heal, Power Word: Shield, and Restoration Aura. Attacks land | v800 / 812 tris / 18 anims / self-contained tex | U:h05W Grand Inquisitor Isilien (scarlet) |
| `war3mapImported/AzureDragonCrystalLord.mdx` | Crystal Lord (nexus) | Strongest breed of Draconian warriors. Abilities:/R Devour Magic, Breath of Frost, Devotion Aura, Cleaving Attack, Resis | v800 / 1660 tris / 12 anims / self-contained tex | U:n0A1 Crystal Lord (nexus) |
| `war3mapImported/AzureDragonElementarist.mdx` | Elementalist (nexus) | Mage warrior of the Draconians. Abilities:/R Blizzard, Frost Armor, Mana Shield Can only train 12. Attacks land units. | v800 / 878 tris / 11 anims / self-contained tex | U:u025 Elementalist (nexus) |
| `war3mapImported/AzureDragonJudicator.mdx` | Judicator (nexus) | Powerful Ranged Unit. Abilities:/R Chain Heal, Frost Attack Can only train 6. Attacks land and air units. | v800 / 721 tris / 7 anims / self-contained tex | U:n09T Judicator (nexus) |
| `war3mapImported/BloodstoneIrondrake.mdx` | Irondrake (Ironforge) | Highly skilled sharpshooter, and fan of the boomstick. Abilities:/R Ensnare Can Learn:/R Armor Penetration Rounds Attack | v800 / 764 tris / 13 anims / self-contained tex | U:h00B Irondrake (Ironforge) [ID_COLLISION main=Vertical Wooden Gate] |
| `war3mapImported/BreelandBowman.mdx` | Bowman (scarlet) | Skilled militia with a bow dedicated to protect their farms. Abilities:/R United for the Cause Attacks land and air unit | v800 / 632 tris / 11 anims / self-contained tex | U:h095 Bowman (scarlet) |
| `war3mapImported/BreelandMilitiaV3.mdx` | Man-at-arms (scarlet) | Armed men of Lordaeron, dedicated to protect their home. Can build simple structures. Abilities:/R Build, Bash, United f | v800 / 656 tris / 14 anims / self-contained tex | U:h08M Man-at-arms (scarlet) |
| `war3mapImported/CaptainGilneasV1.03.mdx` | Protector (Gilneas) | Stern fighters of Gilneas, very resilient melee unit. Attacks land units. | v800 / 482 tris / 18 anims / self-contained tex | U:h04E Protector (Gilneas) |
| `war3mapImported/Champion of the Uncrowned.mdx` | Champion of the Uncrowned (gilneas) | Cunning Hero, adept at entering and escaping combat. Can learn Shadow Strike, Silence, Battle Experience, Fan of Knives. | v800 / 2804 tris / 12 anims / self-contained tex | U:E01O Champion of the Uncrowned (gilneas) |
| `war3mapImported/CrossbowFootman.mdx` | Arbalest (scarlet) | Crossbowmen soldiers of the Crusade. Abilities:/R Ensnare, United for the Cause Attacks land and air units. | v800 / 479 tris / 15 anims / self-contained tex | U:h08J Arbalest (scarlet) |
| `war3mapImported/DemonHunter_Variant1.mdx` | Demon Hunter Variant1 | unit or hero (Demon Hunter Variant1) | v800 / 1888 tris / 26 anims / self-contained tex | U:E00E (Morphed Level 2); U:Eilm; U:E00D (Morphed Level 3); +1 more |
| `war3mapImported/Doomlord.mdx` | Immol'thar *(older cand)* | Icon: Snarling red-skinned horned demon hound/beast with jagged white fangs; Possible older/alt version of main/war3mapImported/HeroDoomLord.mdx (sim=0.80) | v800 / 1118 tris / 17 anims / self-contained tex | U:n04R Immol'thar [ID_COLLISION main=Icecrown Citadel] |
| `war3mapImported/DraconianZealot.mdx` | Zealot (Nexus) | Fighter of the Blue Dragonkin. Abilities: /RCharge, Unholy Plating, Elite Combat Experience Attacks land units. | v800 / 924 tris / 12 anims / self-contained tex | U:h099 Zealot (Nexus) |
| `war3mapImported/DragonSpawnWorkerGreen.mdx` | Whelp (Dalaran) | Gatherers and builders of the Blue Dragonkin. Abilities: Repair, Gather Attacks land units and trees. | v800 / 906 tris / 25 anims / self-contained tex | U:h09C Whelp (Dalaran) |
| `war3mapImported/Drone.mdx` | Silithid Wasp (cthun) | Aerial warriors of the Silithid. Abilities:/R Envenomed Dart Can only train 24. Attacks land and air units. | v800 / 1394 tris / 14 anims / needs 24p tex: Drone.blp | U:o02N Silithid Wasp (cthun) [ID_COLLISION main=Elate] |
| `war3mapImported/FacelessNightmareWeaver.mdx` | Herald of Ny'alotha (Black Emprie) | Heralds of Ny'alotha, use them to summon the Obelisks Abilities:/R Blink, Spell Immunity, Summon Obelisk Can only train | v800 / 511 tris / 9 anims / self-contained tex | U:u02E Herald of Ny'alotha (Black Emprie) |
| `war3mapImported/FootmanRevised_squished.mdx` | Crusader (scarlet) | Versatile foot soldier of Lordaeron. Abilities:/R Charge, Defend, Combat Experience, United for the Cause Attacks land u | v800 / 514 tris / 12 anims / self-contained tex | U:h08I Crusader (scarlet) |
| `war3mapImported/ForestTrollBearRider.mdx` | Bear Rider (warsong) *(older cand)* | Mounted warriors of the Vilebranch tribe. Abilities:/R Mass Anti-magic Shell, Pulverize, Toughened Hides Can only train ; Possible older/alt version of main/war3mapImported/ForestTrollBerserker.mdx (sim=0.80) | v800 / 1279 tris / 14 anims / self-contained tex | U:o02K Bear Rider (warsong) |
| `war3mapImported/GarithosUndeadV2.08.mdx` | Scourge Commander (Scourge) | Icon: Pale bearded Death Knight with swept white hair and glowing violet eyes | v800 / 945 tris / 20 anims / self-contained tex | U:U00A Scourge Commander (Scourge) |
| `war3mapImported/GeneralGilneasHorseV1.01.mdx` | Gilnean Lord (gilneas) | Warrior Hero, excels at augmenting nearby friendly troops. Can learn:/R Greater Storm Bolt, Earth's grace, Devotion Aura | v800 / 608 tris / 12 anims / self-contained tex | U:Hpb2 Gilnean Lord (gilneas) |
| `war3mapImported/GoldenCrossbowman.mdx` | Crossbowman (scarlet) | Crossbowmen soldiers of the Argent Crusade. Abilities:/R Ensnare Attacks land and air units. | v800 / 1384 tris / 15 anims / needs 24p tex: GoldenGuardArmour.blp | U:h09J Crossbowman (scarlet) [ID_COLLISION main=Grenadier] |
| `war3mapImported/GoldenKnight.mdx` | Lancer (argent) *(older cand)* | Mounted Soldier for the Argent Cause. Abilities:/R Charge Attacks land units.; Possible older/alt version of main/war3mapImported/Golden Light.mdx (sim=0.87) | v800 / 839 tris / 12 anims / needs 24p tex: GoldenGuardArmour.blp | U:h0A3 Lancer (argent) |
| `war3mapImported/GronnUnitV4.mdx` | Gronn Overlord (Gilneas) | Warrior hero, adept at melee combat and bolstering nearby allies. Abilities: Critical Strike Can Learn:/R White Wolf's F | v800 / 1618 tris / 14 anims / self-contained tex | U:E01G Gronn Overlord (Gilneas) |
| `war3mapImported/Hero_BloodPrince.mdx` | Archmage (Green) | Mystical Hero, adept at supporting magic. Can Learn:/R Healing Wave, Ice Lance, Brilliance Aura, Chain Mana Burn Attacks | v800 / 810 tris / 16 anims / self-contained tex | U:H04F Archmage (Green) |
| `war3mapImported/Hero_IllidanV3.mdx` | The Betrayer (Naga) | unit or hero (Illidan) | v800 / 1413 tris / 28 anims / self-contained tex | U:Eill The Betrayer (Naga) |
| `war3mapImported/Hero_Jergosh.mdx` | Ragefire Warlock (Warsong) | Icon: Green-skinned orc in dark purple warlock hood with glowing yellow eyes | v800 / 854 tris / 22 anims / self-contained tex | U:O05O Ragefire Warlock (Warsong) |
| `war3mapImported/Hero_Khadgar.mdx` | Arcane Phantom (Khadgar) *(older cand)* | unit or hero (Khadgar); Possible older/alt version of main/Hero_Khadgar.mdx (sim=1.00) | v800 / 1445 tris / 20 anims / self-contained tex | U:h02B Arcane Phantom (Khadgar); U:H05Y Lord Wizard (Stormwind) |
| `war3mapImported/HeroBloodelfRanger.mdx` | Blood Elven Ranger (Quel'Thalas) | Icon: Blonde female elf ranger in red-and-gold trimmed hood | v800 / 786 tris / 13 anims / self-contained tex | U:n09S Blood Elven Ranger (Quel'Thalas) [ID_COLLISION main=Centurion] |
| `war3mapImported/Herod.mdx` | Scarlet Champion Herod (Scarlet) | Icon: Riveted dark steel closed knight visor helm with purple crest and gold trim | v800 / 743 tris / 13 anims / self-contained tex | U:h09H Scarlet Champion Herod (Scarlet) [ID_COLLISION main=Walker] |
| `war3mapImported/HeroSlicerv2.mdx` | Overseer of Fenris Keep (gnoll) | You will lose your current faction and join an Employer as a new small 1 hero faction Possible employers in order of pri | v800 / 472 tris / 12 anims / self-contained tex | U:O05S Overseer of Fenris Keep (gnoll) |
| `war3mapImported/JarodWOTA.mdx` | Guard Captain (Sentinel Vassal) | Ancient hero, adept at sustaining damage and producing units. Can learn:/R Maiming Strike, Mirror Image, Battle Experien | v800 / 642 tris / 14 anims / self-contained tex | U:O02E Guard Captain (Sentinel Vassal) |
| `war3mapImported/King Varian Wrynn1.mdx` | King of Stormwind (Dark Green) *(older cand)* | Icon: Square-jawed brown-haired human king with diagonal nose scar; Possible older/alt version of main/King Varian Wrynn.mdx (sim=1.00) | v800 / 1438 tris / 16 anims / needs 24p tex: VarianWrynn.blp | U:H00R King of Stormwind (Dark Green) |
| `war3mapImported/Knight on Pegasus(white) Lordaeron_L.mdx` | Pegasus Knight (Lordaeron) | Swift flying unit. Abilities:/R Cloud, Shackles Can only train 6. Attacks air units. | v800 / 2123 tris / 10 anims / self-contained tex | U:h02Q Pegasus Knight (Lordaeron) |
| `war3mapImported/LegendaryPaladin.mdx` | Supreme Commander (Argent) | Warrior Hero, exceptional at melee combat and bolstering nearby troops. Can Learn:/R Shockwave, Divine Shield, Fiery Aur | v800 / 996 tris / 8 anims / self-contained tex | U:H09Z Supreme Commander (Argent) |
| `war3mapImported/Lord Admiral Jaina hoody.mdx` | Lord of the Nexus (Nexus) | unit or hero (Lord Admiral Jaina hoody) | v800 / 1803 tris / 9 anims / self-contained tex | U:H04A Lord of the Nexus (Nexus) |
| `war3mapImported/MageGilneasV1.01.mdx` | Cleric (Gilneas) | Healing caster. Abilities:/R Greater Heal Can Learn:/R Renewal, Resurrection Attacks land and air units./R | v800 / 552 tris / 14 anims / self-contained tex | U:h04M Cleric (Gilneas) |
| `war3mapImported/MalygosV7.mdx` | Aspect of Magic (nexus) | Icon: White-bearded elf/dragon aspect with blue arcane runes and glowing cyan eyes | v800 / 789 tris / 9 anims / self-contained tex | U:U026 Aspect of Magic (nexus) [ID_COLLISION main=Matriarch of House Waycrest] |
| `war3mapImported/Mograine.mdx` | Order Inquisitor (Lordaeron) *(older cand)* | Merciless warriors of the Order of Ember. Abilities: Holy Light, Divine Shield, Consecrated Strikes, War Plating Can onl; Possible older/alt version of main/war3mapImported/Morgraine.mdx (sim=0.94) | v800 / 918 tris / 14 anims / self-contained tex | U:h092 Order Inquisitor (Lordaeron) |
| `war3mapImported/Nathanos Blightcaller.mdx` | Ranger-Lord (Forsaken) | Cunning Hero, adept at ranged combat and area of effect damage. Abilities: Wind Walk Can Learn:/R Rain of Arrows, Barbed | v800 / 1029 tris / 11 anims / self-contained tex | U:H049 Ranger-Lord (Forsaken) |
| `war3mapImported/NerubianGuard.mdx` | Silithid Warrior (C'thun Silithid Warrior) | Fierce Silithid warrior with poison stings. Has Poison Sting and Charge. Attacks land units. | v800 / 868 tris / 8 anims / self-contained tex | U:n06I Silithid Warrior (C'thun Silithid Warrior) [ID_COLLISION main=Soldier] |
| `war3mapImported/NightFlyer(Purple).mdx` | Flying Horror (yogg) *(older cand)* | Long Range flying Horrors. Abilities:/R Envenomed Dart Can only train 12. Attacks land and air units.; Possible older/alt version of main/war3mapImported/NightFlyerPurpleSmall.mdx (sim=0.86) | v800 / 389 tris / 10 anims / self-contained tex | U:o04Z Flying Horror (yogg) |
| `war3mapImported/Nightsaber Knight.mdx` | Nightsaber Knight (sentinel) | Icon: Purple-skinned male night elf with silver crescent brow mark and glowing blue eyes | v800 / 1173 tris / 10 anims / self-contained tex | U:h08V Nightsaber Knight (sentinel) [ID_COLLISION main=Glaive Maiden] |
| `war3mapImported/OrmanOfStromgardeV1.01.mdx` | Crown Prince of Stromgarde (Stormwind) *(older cand)* | Icon: Stern bearded man in iron open-face helm with brown mustache; Possible older/alt version of main/FootmanStromgardeV1_04.mdx (sim=0.80) | v800 / 608 tris / 17 anims / self-contained tex | U:H00Z Crown Prince of Stromgarde (Stormwind) |
| `war3mapImported/PaladinSword.mdx` | High Commander (garithos) | Warrior Hero, adept at bolstering troops around him. Can Learn:/R Consecration, Silence, Devotion Aura, Call Reinforceme | v800 / 2726 tris / 10 anims / self-contained tex | U:E00O High Commander (garithos) |
| `war3mapImported/RiflemanGilneasV1.01.mdx` | Shotgunner (gilneas) | Short range powerful sharpshooter with an aoe attack. Abilities:/R Ensnare Attacks land and air units. | v800 / 530 tris / 13 anims / self-contained tex | U:h03L Shotgunner (gilneas) |
| `war3mapImported/RoyalGuardGilneasV1.02.mdx` | Royal Guard (Gilneas) | Strongest soldiers of Gilneas. Abilities:/R Combat Experience, Heavy Plating, Cleaving Attack, Charge Can only train 12. | v800 / 640 tris / 11 anims / self-contained tex | U:n06Q Royal Guard (Gilneas) [ID_COLLISION main=Dire Maul] |
| `war3mapImported/Shandris V2.mdx` | Glaive Warrior (Sentinels) | Warriors of the Illidari. Abilities: Moon Glaive Attacks land units. | v800 / 1233 tris / 15 anims / self-contained tex | U:e00S Glaive Warrior (Sentinels) |
| `war3mapImported/Sniper2.mdx` | Silithid Reaver (Deceptive Filename) | DECEPTIVE NAME: Insectoid/Silithid ambush unit (used by 24p o00L Silithid Reaver with BTNSniper2), NOT a human sniper | v800 / 2686 tris / 9 anims / self-contained tex | U:o00L Silithid Reaver (C'thun Silithid Reaver) [ID_COLLISION main=Crematogaster] |
| `war3mapImported/SorceressForsakenV1.00.mdx` | Forsaken Undead Sorceress (Unreferenced) | Undead Forsaken female caster reskinned with Lich/Dreadlord/DK textures (594 tris, full caster anims) | v800 / 594 tris / 16 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/StygianHulkV2.mdx` | Stygian Hulk (yogg) | Heavy melee Siege unit. Abilities:/R Heavy Bash. Can only train 12. Attacks land units and trees. | v800 / 697 tris / 11 anims / self-contained tex | U:u029 Stygian Hulk (yogg) |
| `war3mapImported/TemplarArcherWithFace.mdx` | Mounted Archer (Scarlet) | Icon: Dark-skinned scarred human face under a crimson-bordered grey hood | v800 / 1462 tris / 18 anims / self-contained tex | U:h09X Mounted Archer (Scarlet) [ID_COLLISION main=Shipyard] |
| `war3mapImported/TwilightPeon.mdx` | Twilight Peon | Servitor of the Dragonmaw Clan. Abilities: Repair, Gather Attacks land units and trees. | v800 / 557 tris / 22 anims / self-contained tex | U:o05P (Dragonmaw, Worker) |
| `war3mapImported/Unit_BurnedAncient.mdx` | Charred Ancient (Brown - Fandral Summon) | The product of a very insidious druid spell. Attacks land units. | v800 / 1406 tris / 9 anims / self-contained tex | U:n006 Charred Ancient (Brown - Fandral Summon) [ID_COLLISION main=Ancient of the Arcane] |
| `war3mapImported/Unit_DarkIronShadowCaster.mdx` | Dark Iron Shadow Caster (Unreferenced) *(older cand)* | Dark Iron caster unit with Kel'Thuzad/Dreadlord dark robes (515 tris, full caster anims); older/alt variant of main Unit_DarkIronCaster.mdx | v800 / 515 tris / 12 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Unit_EvilEye.mdx` | Eye of Grillok (Fel Horde) | Bleeding Hallow Clan's contribution to the war, used to scout the lands of its enemies. Abilities:/R True Sight, Shade C | v800 / 148 tris / 5 anims / self-contained tex | U:u018 Eye of Grillok (Fel Horde) |
| `war3mapImported/Unit_GreaterDoomguard.mdx` | Greater Doom Guard (Legion) | Icon: Blue-skinned horned Doomguard demon with glowing green eyes and golden armor | v800 / 591 tris / 11 anims / needs 24p tex: Unit_GreaterDoomguard.blp | U:n04O Greater Doom Guard (Legion) [ID_COLLISION main=Doom Lord] |
| `war3mapImported/Unit_JailorKassan.mdx` | Jailor Kassan | The Kirin Tor's jailor for their dungeons. He guards the mage's failed experiments from running amuck in Dalaran and is | v800 / 513 tris / 15 anims / self-contained tex | U:njks (Dalaran-Demi) |
| `war3mapImported/Unit_VeteranFootman.mdx` | Veteran Footman (Lordaeron) | Icon: Silver-steel great helm with T-visor and gold-trimmed shoulder pauldrons | v800 / 456 tris / 18 anims / self-contained tex | U:h029 Veteran Footman (Lordaeron) |
| `war3mapImported/VileKnight.mdx` | Dark Knight (Garithos) | Human Knights who have lost the way of the Light. Abilities:/R Dark Hammer, Soul Burn, Inner Fire, Unholy Plating, Death | v800 / 1035 tris / 13 anims / self-contained tex | U:h009 Dark Knight (Garithos) |
| `war3mapImported/VillagerCavalier.mdx` | Light Cavalry (scarlet) | Simple rider warrior of Lordaeron. Abilities:/R Charge, United for the Cause Attacks land units. | v800 / 646 tris / 13 anims / self-contained tex | U:h096 Light Cavalry (scarlet) |
| `war3mapImported/WarMageHighborneV1.04.mdx` | Redeemed Highborne (Sentinels) | Icon: Purple-skinned male Highborne elf with white hair and glowing pale eyes | v800 / 668 tris / 15 anims / self-contained tex | U:nnmg Redeemed Highborne (Sentinels) |
| `war3mapImported/WorgenHunter.mdx` | Worgen Blood Shaman (worgen Hero) *(older cand)* | Powerful Shaman of the Old Horde, can cast chain heal, Bloodlust totem, and Summon Nether Dragons. Attacks land and air ; Possible older/alt version of main/war3mapImported/OrderHunter.mdx (sim=0.78) | v800 / 1188 tris / 10 anims / self-contained tex | U:O038 Worgen Blood Shaman (worgen Hero) |
| `war3mapImported/YoggSaronTentacle.mdx` | YoggTentacle | unit or hero (Yogg Saron Tentacle) | v800 / 128 tris / 4 anims / self-contained tex | U:n0B7 YoggTentacle |
| `war3mapImported/YoggSaronTentacleClub.mdx` | YoggTentacleMace | unit or hero (Yogg Saron Tentacle Club) | v800 / 242 tris / 4 anims / self-contained tex | U:n0B8 YoggTentacleMace |

## 5. New-OID 24p Building Models (45)

| 24p Model | Descriptive Name | Description & Notes | MDX Info | Used by (24p) |
|---|---|---|---|---|
| `war3mapImported/AltarofAnub.mdx` | Altar of the Old Ones (C'thun Building) | Revives slain Heroes. | v800 / 2198 tris / 6 anims / self-contained tex | U:u01F Altar of the Old Ones (C'thun Building) |
| `war3mapImported/AltarOfHarvestWestfallV1.00.mdx` | Altar of Harvest (Scarlet) | Revives slain Heroes and Demi-heroes. | v800 / 1098 tris / 6 anims / self-contained tex | U:h080 Altar of Harvest (Scarlet) |
| `war3mapImported/AltarOfKingsStormwindV2.01.mdx` | Altar Of Kings Stormwind | Revives slain Heroes and Demi-heroes. | v800 / 1156 tris / 6 anims / needs 24p tex: NobbyMansion.blp | U:h06T (stormwind) |
| `war3mapImported/ArcaneAcademyStormwindV1.02.mdx` | Royal Treasury (Stormwind) | Icon: Grey stone domed academy building with arched windows (Stormwind/Gilneas set) | v800 / 1456 tris / 6 anims / needs 24p tex: NobbyMansion.blp | U:n07T Royal Treasury (Stormwind) [ID_COLLISION main=Auction House] |
| `war3mapImported/ArcaneSanctumStormwindV1.00.mdx` | Arcane Sanctum Stormwind | Sanctum for the spellcasters of Stormwind. Trains:/R Clergyman, Chaplain Researches:/R Clergyman Training, Light's Prais | v800 / 1160 tris / 6 anims / needs 24p tex: NobbyMansion.blp | U:hars (Stormwind) |
| `war3mapImported/BarracksIllidariV1.01.mdx` | Illidari Proving Grounds (Illidari) | Icon: Spiked purple-and-gold domed Outland orc barracks structure | v800 / 882 tris / 6 anims / self-contained tex | U:n08H Illidari Proving Grounds (Illidari) |
| `war3mapImported/BarracksStormwindV1.02.mdx` | Nethergarde Barracks (Arathor) | Icon: Multi-story dark-roofed stone barracks hall with courtyard | v800 / 1288 tris / 7 anims / needs 24p tex: NobbyMansion.blp | U:h05E Nethergarde Barracks (Arathor); U:h06E (stormwind) |
| `war3mapImported/BlackEmpireAncientLibraryOfForbiddenKnowledge.mdx` | Library of Forbidden Knowledges (Yogg) | Icon: Dark stone stepped temple with glowing violet crystal spires and blue roof dome | v800 / 4562 tris / 6 anims / self-contained tex | U:n0B3 Library of Forbidden Knowledges (Yogg) [ID_COLLISION main=Shadow Lair] |
| `war3mapImported/BlacksmithStormwindV1.01.mdx` | Blacksmith Stormwind | Icon: Grey stone forge house with tall square chimney and courtyard | v800 / 1111 tris / 6 anims / needs 24p tex: NobbyMansion.blp | U:h06F (stormwind) |
| `war3mapImported/BlacksmithWestfallV1.00.mdx` | Blacksmith Westfall | Forges iron and steel for the war effort. Researches: /RForged Weaponry, Armor Plating, Power Infusion | v800 / 1257 tris / 6 anims / self-contained tex | U:h06G (Scarlet) |
| `war3mapImported/Building_BarracksWestfall.mdx` | Barracks Westfall | Housing for the crusaders of the Scarlet Crusade. Trains:/R Crusaders, Arbalest, Cavalier | v800 / 1322 tris / 7 anims / self-contained tex | U:h081 (Scarlet) |
| `war3mapImported/Building_FarmPigHuman.mdx` | Farm Pig Human | Civilian farmstead supplying food for your nation. Provides 8 food, which increases the maximum number of units that can | v800 / 873 tris / 5 anims / self-contained tex | U:h088 (Scarlet) |
| `war3mapImported/Building_NyAlothaObelisk.mdx` | Ny'alotha Obelisk *(older cand)* | building (Ny Alotha Obelisk); Possible older/alt version of main/war3mapImported/Building_NyAlothaObeliskFix.mdx (sim=0.91) | v800 / 604 tris / 5 anims / self-contained tex | U:n0BA Ny'alotha Obelisk |
| `war3mapImported/Building_SpawningGroundsWestfall.mdx` | Field Stockpile (Scarlet) | Creates a shop with purchasable items. | v800 / 1228 tris / 6 anims / self-contained tex | U:h086 Field Stockpile (Scarlet) |
| `war3mapImported/Castle.mdx` | Palisade Fort (Scarlet) | Icon: Two blue-roofed stone towers joined by a walled wooden courtyard gate | v800 / 3285 tris / 28 anims / self-contained tex | U:h09N Palisade Fort (Scarlet); U:h09M Training Camp (Scarlet); U:h09O Crimson Castle (Scarlet) [ID_COLLISION main=Control Point Defender]; +3 more |
| `war3mapImported/ChurchOfTheHolyLightV1.00.mdx` | Chapel (Lordaeron) | Place of divine worship. Trains:/R Inquisitor, Pastor, Silver Hand Squire Researches:/R Cleric Adept Training, Light's P | v800 / 828 tris / 6 anims / self-contained tex | U:h035 Chapel (Lordaeron) [ID_COLLISION main=Arcane Study] |
| `war3mapImported/citadel.mdx` | Wood-Elf / Worgen Great Tree Citadel | Large woodland stone-and-tree citadel (used by 24p h09K Howling Oak; requires 4 24p-only textures) | v800 / 1376 tris / 10 anims / needs 24p tex: citadel.blp,townhallwall.blp,LordaeronSummerTree.blp,ground.blp | U:h09K Howling Oak (Gilneas |
| `war3mapImported/ConjuringTower.mdx` | Human Arcane Conjuring Tower (Unreferenced) | 1,019-tri Arcane Sanctum-styled wizard tower building | v800 / 1019 tris / 6 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/DomeOfTruth.mdx` | Capital Palace (Lordaeron) | building (Dome Of Truth) | v800 / 1064 tris / 5 anims / self-contained tex | U:h000 Capital Palace (Lordaeron) |
| `war3mapImported/DraeneiArcaneProtector V1.01.mdx` | Improved Crystal Protector (Draenei) | Infused tower with arcane energy that fires magic shards eminating offensive magic. Attacks land and air units. | v800 / 466 tris / 13 anims / self-contained tex | U:u01Q Improved Crystal Protector (Draenei); U:u00U Crystal Protector (Draenei) |
| `war3mapImported/DraeneiDimensionalGate.mdx` | Exodar Regalis (Draenei) | building (Draenei Dimensional Gate) | v800 / 431 tris / 5 anims / self-contained tex | U:o05E Exodar Regalis (Draenei) [ID_COLLISION main=Lurking Tempest] |
| `war3mapImported/DwarvenLumberMill.mdx` | Dwarven Lumber Mill / Forge (Unreferenced) | 1,529-tri dwarven production/research mill building | v800 / 1529 tris / 6 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/FarmStormwindV1.01.mdx` | Farm Stormwind | Icon: Steep-roofed grey stone townhouse cottage | v800 / 837 tris / 5 anims / needs 24p tex: NobbyMansion.blp | U:h072 (stormwind) |
| `war3mapImported/Human Garrison.mdx` | Upgradable Human Garrison (2-Tier, Unreferenced) | 2,405-tri fortified stone human garrison with Birth/Stand Upgrade First animations | v800 / 2405 tris / 14 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/HumanChurch.mdx` | Church (Scarlet) | Caster building for the Scarlet Crusade. Trains:/R Inquisitor, Monk, Bishop Researches:/R Monk Training, Light's Praise | v800 / 1847 tris / 6 anims / self-contained tex | U:h083 Church (Scarlet) |
| `war3mapImported/HuntersHallForsakenV1.03.mdx` | Forsaken Research Hall (Unreferenced) | 1,530-tri Forsaken gothic research hall using GargoyleSpire/Graveyard textures | v800 / 1530 tris / 6 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/KennelGnollV1.01.mdx` | Gnoll Kennel (gnoll) | Primary structure, used to train workers and gather resources. Trains:/R Peon | v800 / 793 tris / 6 anims / self-contained tex | U:o05T Gnoll Kennel (gnoll) [ID_COLLISION main=Tank Factory] |
| `war3mapImported/KultirasLumberMillV1.mdx` | Kul Tiras Lumber Mill (Unreferenced) | 2,222-tri Kul Tiran coastal timber/research mill building | v800 / 2222 tris / 6 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/MercenaryCampV2.02.mdx` | Siege Camp (lord) | Icon: Fortified stone wall compound with orange canvas tents and wooden tower | v800 / 1614 tris / 16 anims / self-contained tex | U:h094 Siege Camp (lord) [ID_COLLISION main=Siege Workshop] |
| `war3mapImported/NerubianArcaneSanctum.mdx` | Pyramid (C'thun Building) *(older cand)* | Spellcaster production building. Trains Silithid Tunneler, Faceless Shadow Weaver and Tol'vir Statue. Contains caster he; Possible older/alt version of main/war3mapImported/Building_DalaranArcaneSanctum.mdx (sim=0.78) | v800 / 2935 tris / 6 anims / self-contained tex | U:o00D Pyramid (C'thun Building) |
| `war3mapImported/NerubianArmory.mdx` | Spirit Hall (C'thun Building) | Provides attack, armor and infusion upgrades for Old God units. | v800 / 1008 tris / 6 anims / self-contained tex | U:u01G Spirit Hall (C'thun Building) |
| `war3mapImported/NerubianBarracksV2.mdx` | Ancient Catacombs (C'thun Building) | Advanced unit building. Produces Faceless Corruptors, Silithid Overlords and Immortal Guardian. | v800 / 1314 tris / 6 anims / self-contained tex | U:u01H Ancient Catacombs (C'thun Building) |
| `war3mapImported/NerubianHatcheryV2.mdx` | Hatchery (C'thun building) | Primary troop production building. Trains Faceless One, Silithid Reaver and Giant Scarab. Contains the researches for We | v800 / 2291 tris / 6 anims / self-contained tex | U:o00R Hatchery (C'thun building) |
| `war3mapImported/NerubianReliquary.mdx` | Chamber of Wonders (C'thun Building Item) | Creates a shop with purchasable items. | v800 / 1417 tris / 6 anims / self-contained tex | U:u01I Chamber of Wonders (C'thun Building Item) |
| `war3mapImported/NerubianStrongholdV2.mdx` | Nexus (C'thun building) | Horrifying citadel of the Qiraji. Trains:/R Drone, Colossus /R Attacks land and air units. | v800 / 1746 tris / 16 anims / self-contained tex | U:u022 Nexus (C'thun building); U:u021 Ruined Temple (C'thun building); U:u020 Monument (C'thun building) |
| `war3mapImported/NerubianZiggurat.mdx` | Pillar of C'thun (C'thun Pillars) | building (Nerubian Ziggurat) | v800 / 1068 tris / 13 anims / self-contained tex | U:n071 Pillar of C'thun (C'thun Pillars) |
| `war3mapImported/TempleOfTheCursedGilneasV1.00.mdx` | Gilneas / Worgen Temple (Unreferenced) | 1,280-tri cursed woodland Gilnean temple using Night Elf / Hunter's Hall architecture | v800 / 1280 tris / 6 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/ThievesGuildV2.02.mdx` | Defias Hideout (defias) | Primary structure, used to train workers and gather resources. Trains:/R Peon | v800 / 973 tris / 6 anims / self-contained tex | U:o05U Defias Hideout (defias) [ID_COLLISION main=Lightforged Gateway] |
| `war3mapImported/TowerStormwindV1.02.mdx` | Light House (Stormwind) | Icon: Stone cylindrical tower housing a massive brass siege cannon barrel | v800 / 1171 tris / 22 anims / needs 24p tex: NobbyMansion.blp | U:h024 Light House (Stormwind); U:h071 Improved Cannon Tower (stormwind); U:h03X Sentinel Tower (Arathor); +7 more |
| `war3mapImported/TowerWestfallV1.00.mdx` | Tower Westfall | Basic observation tower. Has no attack. Can learn: Magic Sentry Upgrades into: Guard Tower, Cannon Towe | v800 / 1190 tris / 22 anims / self-contained tex | U:h084 (Scarlet); U:h087 Improved Guard Tower (Scarlet); U:h085 (Scarlet) |
| `war3mapImported/TownHallStormwindV1.02.mdx` | Goldshire (Stormwind) | Icon: Tall grey stone hall with steep green spire roof and arched door | v800 / 2297 tris / 16 anims / needs 24p tex: NobbyMansion.blp | U:h00N Goldshire (Stormwind); U:h00X Stormwind Keep (Dark Green); U:h06N (Stormwind); +5 more |
| `war3mapImported/TownHallWestfallV1.00.mdx` | Town Hall Westfall | Small fort for the Alliance Nations. Abilities:/R Summon Garrison Upgrades to:/R Castle | v800 / 2249 tris / 16 anims / self-contained tex | U:h07Y (Scarlet); U:h07Z (Scarlet); U:h07X (Scarlet) |
| `war3mapImported/TreasuryOfTides.mdx` | Murloc / Naga Treasury of Tides | Coastal murloc/naga gathering hall building (used by 24p o05R Murloc Gathering) | v800 / 1028 tris / 4 anims / self-contained tex | U:o05R Murloc Gathering (murloc) |
| `war3mapImported/WorkshopStormwindV1.01.mdx` | Smitty (stormwind) | Icon: Stone-and-iron workshop with roofed bay and crane/gear | v800 / 1069 tris / 6 anims / needs 24p tex: NobbyMansion.blp | U:h06A Smitty (stormwind) [ID_COLLISION main=Smithy] |
| `war3mapImported/WorkshopWestfallV1.00.mdx` | Workshop Westfall | Artisan workshop to produce machines of war. Trains: Bombard, Airship Researches:/R | v800 / 1091 tris / 6 anims / self-contained tex | U:h082 (Scarlet) |

## 6. New-OID 24p Ships & Siege Models (11)

| 24p Model | Descriptive Name | Description & Notes | MDX Info | Used by (24p) |
|---|---|---|---|---|
| `KulTirasDreadnought.mdx` | Warship (Kul'tiras) | Pride of the Kul'tiran fleet. Each Warship built is a different flagship with slightly different attributes. Can only bu | v800 / 1652 tris / 4 anims / self-contained tex | U:h04J Warship (Kul'tiras) |
| `war3mapImported/Ballista.mdx` | Scorpion (lordaeron) | Icon: Wooden siege bolt-thrower with taut rope bowstring and iron-tipped spear | v800 / 908 tris / 5 anims / self-contained tex | U:e017 Scorpion (lordaeron) |
| `war3mapImported/battleship.mdx` | Zandalari Golden Vessel / Warship | Heavy golden-trimmed troll/orc battleship (used by 24p o04W Golden Vessel) | v800 / 724 tris / 5 anims / self-contained tex | U:o04W Golden Vessel (zandalar) |
| `war3mapImported/Cannon.mdx` | Bombard (scarlet) | Icon: Large brass-and-iron wheeled cannon barrel angled upward | v800 / 433 tris / 6 anims / self-contained tex | U:o04C Bombard (scarlet) [ID_COLLISION main=Seraphim] |
| `war3mapImported/GalleonKulTiras.mdx` | Proudmoore Flagship (Kul'tiras) | Pride of the Kul'tiran fleet. Each Warship built is a different flagship with slightly different attributes. Can only bu | v800 / 1159 tris / 4 anims / self-contained tex | U:h05V Proudmoore Flagship (Kul'tiras); U:h08T Proudmoore Flagship (landed) |
| `war3mapImported/Human Destroyer Zeppelin.mdx` | Airship (scarlet) | Dwarven engineering in the hands of ingenuic humans. Abilities: Cloud, Rocket Barrage, Repair Crew, Spyglass Can only bu | v800 / 405 tris / 7 anims / self-contained tex | U:n07N Airship (scarlet) [ID_COLLISION main=Pavilion] |
| `war3mapImported/HumanShipyard.mdx` | Human Shipyard | ship or siege (Human Shipyard) | v800 / 1210 tris / 6 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/HumanTransportShip.mdx` | Human Transport Ship *(older cand)* | ship or siege (Human Transport Ship); Possible older/alt version of main/war3mapImported/Unit_HumanTransportShip.mdx (sim=1.00) | v800 / 312 tris / 4 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Mangonel.mdx` | Mangonel (lordaeron) | Icon: Timber torsion-arm catapult frame with sling on dark background | v800 / 915 tris / 5 anims / self-contained tex | U:o02F Mangonel (lordaeron) |
| `war3mapImported/OrcWarStation.mdx` | War Station (Warsong) | Short Range siege support station. Abilities: Multi shot, Spike Aura Can only build 2. Attacks land units. | v800 / 584 tris / 6 anims / self-contained tex | U:e01L War Station (Warsong) [ID_COLLISION main=Gryphon Marksman] |
| `war3mapImported/ShipyardStormwindHumanV1.01.mdx` | Royal Harbour (stormwind) | Icon: Fortified harbor building with green-roofed tower and wooden pier | v800 / 1289 tris / 6 anims / needs 24p tex: NobbyMansion.blp | U:h06D Royal Harbour (stormwind) |

## 7. New-OID 24p Effects, Auras, Missiles & Attachments (55)

| 24p Model | Descriptive Name | Description & Notes | MDX Info | Used by (24p) |
|---|---|---|---|---|
| `Blink Blue Caster.mdx` | Blink Blue Caster | effect or attachment (Blink Blue Caster) | v800 / 162 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `Blink Blue Target.mdx` | Blink Blue Target | effect or attachment (Blink Blue Target) | v800 / 162 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `Divine Wings.mdx` | Ashbringer Wings (Lordaeron-Ashbringer) | effect or attachment (Divine Wings) | v800 / 1040 tris / 6 anims / self-contained tex | A:A06A Ashbringer Wings (Lordaeron-Ashbringer); B:B07D |
| `Ember Shield I FX 3.mdx` | Perfect Defend indicator (perfect defend) | effect or attachment (Ember Shield I FX 3) | v800 / 208 tris / 2 anims / self-contained tex | A:A09R Perfect Defend indicator (perfect defend); B:B08G |
| `Fog.mdx` | Mist | effect or attachment (Fog) | v800 / 0 tris / 1 anims / self-contained tex | D:D00D Mist; D:D00A Netherstorm Energy |
| `Spearman Lordaeron_Medium.mdx` | Pikeman (Stormwind) | Veteran warrior ready to risk his life and blood for humanity. Abilities:/R Defend, Combat Experience, Evasion Abilities | v800 / 1092 tris / 13 anims / self-contained tex | U:h04C Pikeman (Stormwind) [ID_COLLISION main=Vanguard] |
| `war3mapImported/Arcane Bomb.mdx` | Arcane Bomb (yogg) | Adds 35 bonus damage to the unit's attack and causes its attacks to do area of effect damage. | v800 / 0 tris / 2 anims / self-contained tex | A:A0RZ Arcane Bomb (yogg) |
| `war3mapImported/Arcane Disperse Aura.mdx` | Brilliant Counsel (Khadgar) | effect or attachment (Arcane Disperse Aura) | v800 / 4 tris / 2 anims / self-contained tex | A:A0JM Brilliant Counsel (Khadgar) |
| `war3mapImported/ArcaneWave.mdx` | Arcane Wave *(older cand)* | effect or attachment (Arcane Wave); Possible older/alt version of main/war3mapImported/ArcaneGlaive_2.mdx (sim=0.82) | v800 / 66 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/AuraAstral_Fixed.mdx` | Aura Astral | effect or attachment (Aura Astral) | v800 / 1 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/AuraAstralAgony_Fixed.mdx` | Aura Astral Agony | effect or attachment (Aura Astral Agony) | v800 / 1 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/AuraBeast_Fixed.mdx` | Aura Beast | effect or attachment (Aura Beast) | v800 / 9 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/AuraDemonRunes_Fixed.mdx` | Aura Demon Runes *(older cand)* | effect or attachment (Aura Demon Runes); Possible older/alt version of main/war3mapImported/AuraDemon_Fixed.mdx (sim=0.78) | v800 / 1 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/AuraHoly_Fixed.mdx` | Aura Holy | effect or attachment (Aura Holy) | v800 / 1 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/AuraSpeed_Fixed.mdx` | Aura Speed | effect or attachment (Aura Speed) | v800 / 9 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Bascinet_Knight_Black_Shield.mdx` | Black-Shield Bascinet Foot Knight (Unreferenced) | Medieval infantry knight in bascinet helm carrying a black shield (762 tris, full combat anims) | v800 / 762 tris / 13 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/BlueShockwaveMissile.mdx` | Shockwave (Defense Tower) | Sends a gigantic wave which deals <A01T,DataA1> damage to each enemy land unit in a line, up to <A01T,DataB1> max damage | v800 / 68 tris / 3 anims / self-contained tex | A:A0LV Shockwave (Defense Tower) |
| `war3mapImported/Bridge_Narrow.mdx` | Narrow Stone Lordaeron Bridge (Unreferenced) | 320-tri narrow stone bridge model with Stand & Death animations (candidate for destructible bridge work) | v800 / 320 tris / 2 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Chain Coif.mdx` | Light Cavalry Head (Attachment) | effect or attachment (Chain Coif) | v800 / 96 tris / 2 anims / self-contained tex | A:A0P4 Light Cavalry Head (Attachment) |
| `war3mapImported/Dalaran BrillianceSmall.mdx` | Dalaran Brilliance Small | This unit has Arcane Intellect; its attack damage is increased and it refunds mana costs whenever it casts a spell. | v800 / 42 tris / 3 anims / self-contained tex | B:B069 |
| `war3mapImported/Effect_BurningConversion.mdx` | Burning Conversion | effect or attachment (Burning Conversion) | v800 / 78 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Effect_BurningSoul.mdx` | Burning Spirits (Charred Ancient) | effect or attachment (Burning Soul) | v800 / 339 tris / 3 anims / self-contained tex | A:A0KR Burning Spirits (Charred Ancient) |
| `war3mapImported/Effect_DalaranPortal.mdx` | Dalaran Dungeons *(older cand)* | effect or attachment (Dalaran Portal); Possible older/alt version of main/war3mapImported/Building_DarkPortal.mdx (sim=0.78) | v800 / 26 tris / 3 anims / self-contained tex | U:n03A Dalaran Dungeons [ID_COLLISION main=Nath'raxas Hold] |
| `war3mapImported/Effect_HealingWardTarget.mdx` | Healing Ward Target | effect or attachment (Healing Ward Target) | v800 / 0 tris / 2 anims / self-contained tex | B:Boar |
| `war3mapImported/Effect_RiftPurple.mdx` | Rift Purple | effect or attachment (Rift Purple) | v800 / 112 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Effect_RiftRed.mdx` | Rift Red | effect or attachment (Rift Red) | v800 / 112 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Effect_ShieldBreak_Red.mdx` | Shield Break Red | effect or attachment (Shield Break Red) | v800 / 18 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Effect_WaveCrash (2).mdx` | WaveCrash | effect or attachment (Wave Crash (2)) | v800 / 5 tris / 2 anims / self-contained tex | U:h043 WaveCrash |
| `war3mapImported/Ember.mdx` | Ember | This units attack rate is increased and it takes increased damage. | v800 / 6 tris / 3 anims / self-contained tex | B:B02M |
| `war3mapImported/FelArtillery_Fixed.mdx` | Fel Artillery | effect or attachment (Fel Artillery) | v800 / 136 tris / 2 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/FelFlame_Fixed.mdx` | Fel Flame | effect or attachment (Fel Flame) | v800 / 0 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/FelStrike.mdx` | Fel Strike | effect or attachment (Fel Strike) | v800 / 414 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Glaive Missile.mdx` | Glaive Warrior (Sentinels) *(older cand)* | Warriors of the Illidari. Abilities: Moon Glaive Attacks land units.; Possible older/alt version of main/war3mapImported/BEGlaiveMissile.mdx (sim=0.93) | v800 / 110 tris / 3 anims / self-contained tex | U:e00S Glaive Warrior (Sentinels) |
| `war3mapImported/GoldenSpearman.mdx` | Halbardier (Argent) | Veteran warrior ready to risk his life and blood for humanity. Abilities:/R First Strike, Sunder Armor Attacks land unit | v800 / 741 tris / 17 anims / needs 24p tex: GoldenGuardArmour.BLP | U:h09I Halbardier (Argent) [ID_COLLISION main=Personal Tank] |
| `war3mapImported/Great Sword.mdx` | Blue-Steel Greatsword Attachment (Unreferenced) | 258-tri standalone two-handed blue-steel greatsword weapon attachment | v800 / 258 tris / 2 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Heal Aura.mdx` | Protector of King's (protector) | Gives 15 additional armor to your nearby heroes. | v800 / 32 tris / 2 anims / self-contained tex | A:A0US Protector of King's (protector) |
| `war3mapImported/Heaven's Gate Channel.mdx` | Rays of the new dawn (Effect) | effect or attachment (Heaven's Gate Channel) | v800 / 1810 tris / 3 anims / self-contained tex | B:X00U Rays of the new dawn (Effect) |
| `war3mapImported/HolyRetribution_Fixed.mdx` | Holy Retribution | effect or attachment (Holy Retribution) | v800 / 1 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/ImmolationBlueDamage.mdx` | Immolation Blue Damage | effect or attachment (Immolation Blue Damage) | v800 / 0 tris / 2 anims / self-contained tex | B:B08J (Scourge-Frozen Throne) |
| `war3mapImported/ImmolationBlueTarget.mdx` | Immolation effect obelisk (Attachment) | effect or attachment (Immolation Blue Target) | v800 / 4 tris / 3 anims / self-contained tex | A:A00F Immolation effect obelisk (Attachment) [ID_COLLISION main=Rend Soul]; B:B08J (Scourge-Frozen Throne) |
| `war3mapImported/Lightnings Long.mdx` | Lightning Bolt (illidan cine) *(older cand)* | effect or attachment (Lightnings Long); Possible older/alt version of main/war3mapImported/Lightning.mdx (sim=0.78) | v800 / 112 tris / 7 anims / self-contained tex | U:h03C Lightning Bolt (illidan cine) [ID_COLLISION main=Black Rook Hold] |
| `war3mapImported/Lujka Arrow.mdx` | Troll Rune Arrow Missile (Unreferenced) | 50-tri troll voodoo arrow projectile using Shadow Hunter / TrollSymbol textures | v800 / 50 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/PeeKay's BoneSpear.mdx` | Bone Spear / N'raqi Aberration Model | Spiked bone/aberration projectile or model (used by 24p U02A N'raqi Aberration) | v800 / 57 tris / 3 anims / self-contained tex | U:U02A N'raqi Aberration (yogg) |
| `war3mapImported/RemorselessWinter.mdx` | Remorseless Winter Frost Vortex SFX (Unreferenced) | Swirling frost/snowflake & Frostmourne rune AoE effect (308 tris) -- ideal for DK/Lich King/Marrowgar cold aura | v800 / 308 tris / 2 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/RighteousGuard_Fixed.mdx` | Righteous Guard | effect or attachment (Righteous Guard) | v800 / 0 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/RuneSpear.mdx` | Spectral Rune Spear Missile (Unreferenced) | 60-tri glowing ghostly rune spear projectile | v800 / 60 tris / 2 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/SacredShield.mdx` | Sacred Shield | This unit has Light's Shield | v800 / 0 tris / 3 anims / self-contained tex | B:B063 (Purple) |
| `war3mapImported/Siren.mdx` | Dummy Nuke Warning Beacon | Warning beacon / siren visual indicator (used by 24p h06L Dummy Nuke Warning) | v800 / 68 tris / 3 anims / self-contained tex | U:h06L Dummy Nuke Warning |
| `war3mapImported/SmashingPalm.mdx` | Necrotic Hand Slam SFX (Unreferenced) | 119-tri dark acolyte/soul-gem giant hand slam birth effect | v800 / 119 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/SonicMissile_Fixed.mdx` | Sonic Missile | effect or attachment (Sonic Missile) | v800 / 150 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/SoulBeamBlue_Fixed.mdx` | Soul Beam Blue | effect or attachment (Soul Beam Blue) | v800 / 2 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/SoulfireMissile_Fixed.mdx` | Soulfire Missile | effect or attachment (Soulfire Missile) | v800 / 0 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/SpiritDragonMissile_Fixed.mdx` | Spirit Dragon Missile *(older cand)* | effect or attachment (Spirit Dragon Missile); Possible older/alt version of main/war3mapImported/SpiritDragonMissile(Azure).mdx (sim=0.88) | v800 / 330 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/SweepHolyLarge_Fixed.mdx` | Sweep Holy Large | effect or attachment (Sweep Holy Large) | v800 / 9 tris / 3 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/ToxicField_Fixed.mdx` | Toxic Field | effect or attachment (Toxic Field) | v800 / 2 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |

## 8. New-OID 24p Props & Doodads (2)

| 24p Model | Descriptive Name | Description & Notes | MDX Info | Used by (24p) |
|---|---|---|---|---|
| `war3mapImported/Prop_Darkness.mdx` | Darkness | prop or doodad (Darkness) | v800 / 10 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |
| `war3mapImported/Prop_Stump.mdx` | Stump | prop or doodad (Stump) | v800 / 30 tris / 1 anims / self-contained tex | (unreferenced in 24p JSONs) |

## 9. New-OID Textures (16) & Audio Themes (10)

| 24p File | Kind | Status / Size | Notes |
|---|---|---|---|
| `Ashbringer.blp` | texture | `new_unique` (57KB) | 24p-only texture / passive icon companion |
| `Bloodnaga1.blp` | texture | `new_unique` (28KB) | 24p-only texture / passive icon companion |
| `Bloodnaga2.blp` | texture | `new_unique` (83KB) | 24p-only texture / passive icon companion |
| `Buildings/woodelf/citadel/citadel.blp` | texture | `new_unique` (683KB) | 24p-only texture / passive icon companion |
| `Buildings/woodelf/citadel/ground.blp` | texture | `new_unique` (171KB) | 24p-only texture / passive icon companion |
| `CW_Galen_Trollbane.blp` | texture | `diff_oid_same_path` (-) | Same path as main/Imports but different LFS hash (older/alternate texture version) |
| `Drone.blp` | texture | `new_unique` (50KB) | 24p-only texture / passive icon companion |
| `GoldenGuardArmour.blp` | texture | `new_unique` (204KB) | 24p-only texture / passive icon companion |
| `NobbyMansion.blp` | texture | `new_unique` (82KB) | 24p-only texture / passive icon companion |
| `ReplaceableTextures/PassiveButtons/PASFreezeField.blp` | texture | `new_unique` (5KB) | 24p-only texture / passive icon companion |
| `Textures/LordaeronSummerTree.blp` | texture | `new_unique` (171KB) | 24p-only texture / passive icon companion |
| `Textures/townhallwall.blp` | texture | `new_unique` (86KB) | 24p-only texture / passive icon companion |
| `Unit_GreaterDoomguard.blp` | texture | `new_unique` (93KB) | 24p-only texture / passive icon companion |
| `VarianWrynn.blp` | texture | `new_unique` (275KB) | 24p-only texture / passive icon companion |
| `war3mapImported/ATCShadowForm.blp` | texture | `new_unique` (4KB) | 24p-only texture / passive icon companion |
| `war3mapImported/BlackEmpireTheme.mp3` | audio | `new_unique` (1696KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/Cinematic5Illidan.mp3` | audio | `new_unique` (40KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/CthunTheme.mp3` | audio | `new_unique` (1648KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/ForsakenTheme.mp3` | audio | `new_unique` (3687KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/GoblinTheme.mp3` | audio | `new_unique` (3271KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/Illidancinematic3.mp3` | audio | `new_unique` (1740KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/IllidanCinematicEnd.mp3` | audio | `new_unique` (760KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/RadiantGlow.blp` | texture | `new_unique` (3KB) | 24p-only texture / passive icon companion |
| `war3mapImported/TwilightTheme.mp3` | audio | `new_unique` (1685KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/WolfHowl.mp3` | audio | `new_unique` (119KB) | 24p faction music theme or cinematic audio clip |
| `war3mapImported/ZandalarTheme.mp3` | audio | `new_unique` (2728KB) | 24p faction music theme or cinematic audio clip |

## 10. Exact Hash Duplicates Under Different Paths (126 -- Do Not Re-Import)

These files exist in `24p/Imports` under a different folder or filename, but share the **exact same SHA256 LFS hash** with a file already in `main/Imports`. Full list also in `24p_assets.tsv` (`status=same_oid_dup`).

| 24p Path | Identical `main` Path |
|---|---|
| `CaptainKulTirasV1.03.mdx` | `CaptainKulTirasV1_03.mdx` |
| `DruidoftheClawKulTirasV1.02.mdx` | `DruidoftheClawKulTirasV1_02.mdx` |
| `FlyingMachineKulTirasV1.02.mdx` | `FlyingMachineKulTirasV1_02.mdx` |
| `FootmanStromgardeV1.04.mdx` | `FootmanStromgardeV1_04.mdx` |
| `FrozenThrone.blp` | `Textures/FrozenThrone.blp` |
| `FrozenThrone.mdx` | `war3mapImported/FrozenThrone.mdx` |
| `HunterKulTirasV1.12.mdx` | `HunterKulTirasV1_12.mdx` |
| `LichKing02.blp` | `LichKing.blp` |
| `MageKulTirasV1.01.mdx` | `MageKulTirasV1_01.mdx` |
| `PeasantKulTirasV1.02.mdx` | `PeasantKulTirasV1_02.mdx` |
| `ReplaceableTextures/CommandButtons/BTNAdmiral......blp` | `ReplaceableTextures/CommandButtons/BTNAdmiral_____.blp` |
| `ReplaceableTextures/CommandButtons/DISBTNFootarcher.blp` | `ReplaceableTextures/CommandButtonsDisabled/DISBTNFootarcher.blp` |
| `ReplaceableTextures/CommandButtonsDisabled/DISBTNAdmiral......blp` | `ReplaceableTextures/CommandButtonsDisabled/DISBTNAdmiral_____.blp` |
| `ReplaceableTextures/CommandButtonsDisabled/DISBTNuther......blp` | `ReplaceableTextures/CommandButtonsDisabled/DISBTNutherAlt.blp` |
| `ReplaceableTextures/CommandButtonsDisabled/DISPASFreezeField.blp` | `ReplaceableTextures/CommandButtonsDisabled/DISBTNFreezeField.blp` |
| `ReplaceableTextures/PassiveButtons/PASFeatherMoonAura.blp` | `ReplaceableTextures/CommandButtons/PASFeatherMoonAura.blp` |
| `SiegeEngineKulTirasV1.01.mdx` | `SiegeEngineKulTirasV1_01.mdx` |
| `war3mapImported/AcolyteForsakenV1.00.mdx` | `war3mapImported/AcolyteForsakenV1_00.mdx` |
| `war3mapImported/AltarIllidariV1.01.mdx` | `war3mapImported/AltarIllidariV1_01.mdx` |
| `war3mapImported/AltarOfDarknessDemonV1.02.mdx` | `war3mapImported/AltarOfDarknessDemonV1_02.mdx` |
| `war3mapImported/AltarOfLoaGurubashiV1.01.mdx` | `war3mapImported/AltarOfLoaGurubashiV1_01.mdx` |
| `war3mapImported/AltarOfQueensForsakenV1.08.mdx` | `war3mapImported/AltarOfQueensForsakenV1_08.mdx` |
| `war3mapImported/AltarofStormsFelOrcV1.03.mdx` | `war3mapImported/AltarofStormsFelOrcV1_03.mdx` |
| `war3mapImported/AltarofStormsHumanV1.00.mdx` | `war3mapImported/AltarofStormsHumanV1_00.mdx` |
| `war3mapImported/AltarofStormsUndeadV1.00.mdx` | `war3mapImported/AltarofStormsUndeadV1_00.mdx` |
| `war3mapImported/AltarOfWatchersV1.00.mdx` | `war3mapImported/AltarOfWatchersV1_00.mdx` |
| `war3mapImported/AncientVaultIllidariV1.01.mdx` | `war3mapImported/AncientVaultIllidariV1_01.mdx` |
| `war3mapImported/ArcaneAcademyElfV1.01.mdx` | `war3mapImported/ArcaneAcademyElfV1_01.mdx` |
| `war3mapImported/ArcaneCastleV1.04.mdx` | `war3mapImported/ArcaneCastleV1_04.mdx` |
| `war3mapImported/ArcaneLoungeHumanV1.01.mdx` | `war3mapImported/ArcaneLoungeHumanV1_01.mdx` |
| `war3mapImported/ArcaneSanctumIllidariV1.01.mdx` | `war3mapImported/ArcaneSanctumIllidariV1_01.mdx` |
| `war3mapImported/ArcaneVaultNagaV2.01.mdx` | `war3mapImported/ArcaneVaultNagaV2_01.mdx` |
| `war3mapImported/ArcaneWellIllidariV1.01.mdx` | `war3mapImported/ArcaneWellIllidariV1_01.mdx` |
| `war3mapImported/ArchmageDraeneiV1.01.mdx` | `war3mapImported/ArchmageDraeneiV1_01.mdx` |
| `war3mapImported/BarracksDalaranV1.02.mdx` | `war3mapImported/BarracksDalaranV1_02.mdx` |
| `war3mapImported/BarracksFelOrcV1.03.mdx` | `war3mapImported/BarracksFelOrcV1_03.mdx` |
| `war3mapImported/BarracksGurubashiV1.01.mdx` | `war3mapImported/BarracksGurubashiV1_01.mdx` |
| `war3mapImported/BarracksOrcHumanV1.02.mdx` | `war3mapImported/BarracksOrcHumanV1_02.mdx` |
| `war3mapImported/BarracksOrcUndeadV2.00.mdx` | `war3mapImported/BarracksOrcUndeadV2_00.mdx` |
| `war3mapImported/BarrowDenForsakenV1.04.mdx` | `war3mapImported/BarrowDenForsakenV1_04.mdx` |
| `war3mapImported/BarrowDenHighElfV1.02.mdx` | `war3mapImported/BarrowDenHighElfV1_02.mdx` |
| `war3mapImported/BeastiaryFelOrcV1.03.mdx` | `war3mapImported/BeastiaryFelOrcV1_03.mdx` |
| `war3mapImported/BeastiaryGurubashiV1.02.mdx` | `war3mapImported/BeastiaryGurubashiV1_02.mdx` |
| `war3mapImported/BeastiaryHumanV2.01.mdx` | `war3mapImported/BeastiaryHumanV2_01.mdx` |
| `war3mapImported/BlacksmithElfV1.01.mdx` | `war3mapImported/BlacksmithElfV1_01.mdx` |
| `war3mapImported/BlackTempleIllidari4TierV1.01.mdx` | `war3mapImported/BlackTempleIllidari4TierV1_01.mdx` |
| `war3mapImported/BTNFootarcher.blp` | `ReplaceableTextures/CommandButtons/BTNFootarcher.blp` |
| `war3mapImported/BunkerGoblinV1.01.mdx` | `war3mapImported/BunkerGoblinV1_01.mdx` |
| `war3mapImported/BurialMoundV1.00.mdx` | `war3mapImported/BurialMoundV1_00.mdx` |
| `war3mapImported/BurrowFelOrcV1.01.mdx` | `war3mapImported/BurrowFelOrcV1_01.mdx` |
| `war3mapImported/BurrowGurubashiV1.01.mdx` | `war3mapImported/BurrowGurubashiV1_01.mdx` |
| `war3mapImported/CannonTowerGoblinV1.02.mdx` | `war3mapImported/CannonTowerGoblinV1_02.mdx` |
| `war3mapImported/CryptDemonV1.01.mdx` | `war3mapImported/CryptDemonV1_01.mdx` |
| `war3mapImported/DeathGuardV1.04.mdx` | `war3mapImported/DeathGuardV1_04.mdx` |
| `war3mapImported/DeathSeerV1.03.mdx` | `war3mapImported/DeathSeerV1_03.mdx` |
| `war3mapImported/DemonGateV2.01.mdx` | `war3mapImported/DemonGateV2_01.mdx` |
| `war3mapImported/DimensionalGateIllidariV1.01.mdx` | `war3mapImported/DimensionalGateIllidariV1_01.mdx` |
| `war3mapImported/DraeneiAltarB V1.01.mdx` | `war3mapImported/DraeneiAltarB V1_01.mdx` |
| `war3mapImported/DraeneiCeremonialAltar V1.01.mdx` | `war3mapImported/DraeneiCeremonialAltar V1_01.mdx` |
| `war3mapImported/DraeneiCrystalSpire V1.01.mdx` | `war3mapImported/DraeneiCrystalSpire V1_01.mdx` |
| `war3mapImported/DraeneiVaultOfRelics V1.01.mdx` | `war3mapImported/DraeneiVaultOfRelics V1_01.mdx` |
| `war3mapImported/DragonRoostNetherIllidariV1.02.mdx` | `war3mapImported/DragonRoostNetherIllidariV1_02.mdx` |
| `war3mapImported/DruidoftheTalonGilneasV1.06.mdx` | `war3mapImported/DruidoftheTalonGilneasV1_06.mdx` |
| `war3mapImported/ElvenTowerV1.01.mdx` | `war3mapImported/ElvenTowerV1_01.mdx` |
| `war3mapImported/FarmPigFelOrcV1.01.mdx` | `war3mapImported/FarmPigFelOrcV1_01.mdx` |
| `war3mapImported/ForgeHumanV1.00.mdx` | `war3mapImported/ForgeHumanV1_00.mdx` |
| `war3mapImported/ForgeIllidariV1.01.mdx` | `war3mapImported/ForgeIllidariV1_01.mdx` |
| `war3mapImported/ForgeUndeadV1.00.mdx` | `war3mapImported/ForgeUndeadV1_00.mdx` |
| `war3mapImported/FoundryIronHordeV1.01.mdx` | `war3mapImported/FoundryIronHordeV1_01.mdx` |
| `war3mapImported/GateNagaV1.00.mdx` | `war3mapImported/GateNagaV1_00.mdx` |
| `war3mapImported/GeneralDraeneiLightforgedV1.03.mdx` | `war3mapImported/GeneralDraeneiLightforgedV1_03.mdx` |
| `war3mapImported/GraveForsakenV1.03.mdx` | `war3mapImported/GraveForsakenV1_03.mdx` |
| `war3mapImported/GraveyardForsakenV1.00.mdx` | `war3mapImported/GraveyardForsakenV1_00.mdx` |
| `war3mapImported/GreatHallFelOrcV1.05.mdx` | `war3mapImported/GreatHallFelOrcV1_05.mdx` |
| `war3mapImported/GreatHallGoblinV1.01.mdx` | `war3mapImported/GreatHallGoblinV1_01.mdx` |
| `war3mapImported/GreatHallGurubashiV1.04.mdx` | `war3mapImported/GreatHallGurubashiV1_04.mdx` |
| `war3mapImported/GreatHallUndeadV1.00.mdx` | `war3mapImported/GreatHallUndeadV1_00.mdx` |
| `war3mapImported/HydromancerKulTirasV1.06.mdx` | `war3mapImported/HydromancerKulTirasV1_06.mdx` |
| `war3mapImported/KatherineProudmooreV1.02.mdx` | `war3mapImported/KatherineProudmooreV1_02.mdx` |
| `war3mapImported/LaboratoryForsakenV1.02.mdx` | `war3mapImported/LaboratoryForsakenV1_02.mdx` |
| `war3mapImported/LichFemaleV1.00.mdx` | `war3mapImported/LichFemaleV1_00.mdx` |
| `war3mapImported/LumberMillBanditV1.01.mdx` | `war3mapImported/LumberMillBanditV1_01.mdx` |
| `war3mapImported/LumberMillDalaranV1.03.mdx` | `war3mapImported/LumberMillDalaranV1_03.mdx` |
| `war3mapImported/MageDalaranV1.01.mdx` | `war3mapImported/MageDalaranV1_01.mdx` |
| `war3mapImported/MageInitiateV1.00.mdx` | `war3mapImported/MageInitiateV1_00.mdx` |
| `war3mapImported/MerchantGoblinAlternateV1.02.mdx` | `war3mapImported/MerchantGoblinAlternateV1_02.mdx` |
| `war3mapImported/MetropolisDemon4TierV1.01.mdx` | `war3mapImported/MetropolisDemon4TierV1_01.mdx` |
| `war3mapImported/NetherDragonRiderV1.02.mdx` | `war3mapImported/NetherDragonRiderV1_02.mdx` |
| `war3mapImported/OceanReef1.2.mdx` | `war3mapImported/OceanReef1_2.mdx` |
| `war3mapImported/OrcBarrackAlphaV2.01.mdx` | `war3mapImported/OrcBarrackAlphaV2_01.mdx` |
| `war3mapImported/PeasantBanditV1.02.mdx` | `war3mapImported/PeasantBanditV1_02.mdx` |
| `war3mapImported/PlagueatoriumForsakenV1.01.mdx` | `war3mapImported/PlagueatoriumForsakenV1_01.mdx` |
| `war3mapImported/QuelThalasTree.blp` | `QuelThalasTree.blp` |
| `war3mapImported/RangerLightforgedDraeneiV1.03.mdx` | `war3mapImported/RangerLightforgedDraeneiV1_03.mdx` |
| `war3mapImported/SacrificialPitDemonV1.01.mdx` | `war3mapImported/SacrificialPitDemonV1_01.mdx` |
| `war3mapImported/SaplingOfLoreV1.01.mdx` | `war3mapImported/SaplingOfLoreV1_01.mdx` |
| `war3mapImported/ShipyardDemonV2.00.mdx` | `war3mapImported/ShipyardDemonV2_00.mdx` |
| `war3mapImported/ShipyardElfNightElfV1.01.mdx` | `war3mapImported/ShipyardElfNightElfV1_01.mdx` |
| `war3mapImported/ShipyardFelOrcV1.01.mdx` | `war3mapImported/ShipyardFelOrcV1_01.mdx` |
| `war3mapImported/ShipyardForsakenV1.03.mdx` | `war3mapImported/ShipyardForsakenV1_03.mdx` |
| `war3mapImported/ShipyardGilneasHumanV1.03.mdx` | `war3mapImported/ShipyardGilneasHumanV1_03.mdx` |
| `war3mapImported/ShipyardGurubashiV1.01.mdx` | `war3mapImported/ShipyardGurubashiV1_01.mdx` |
| `war3mapImported/ShipyardIronforgeHumanV1.01.mdx` | `war3mapImported/ShipyardIronforgeHumanV1_01.mdx` |
| `war3mapImported/ShrineRuinsV1.01.mdx` | `war3mapImported/ShrineRuinsV1_01.mdx` |
| `war3mapImported/SlaughterHouseDemonV1.01.mdx` | `war3mapImported/SlaughterHouseDemonV1_01.mdx` |
| `war3mapImported/SpawningGroundsIllidariV1.02.mdx` | `war3mapImported/SpawningGroundsIllidariV1_02.mdx` |
| `war3mapImported/SpiritLodgeFelOrcV1.01.mdx` | `war3mapImported/SpiritLodgeFelOrcV1_01.mdx` |
| `war3mapImported/SpiritLodgeGurubashiV1.01.mdx` | `war3mapImported/SpiritLodgeGurubashiV1_01.mdx` |
| `war3mapImported/SteamTankDarkIronV1.00.mdx` | `war3mapImported/SteamTankDarkIronV1_00.mdx` |
| `war3mapImported/TempleofTides4TierV3.00.mdx` | `war3mapImported/TempleofTides4TierV3_00.mdx` |
| `war3mapImported/TeronGorefiendWC2V1.02.mdx` | `war3mapImported/TeronGorefiendWC2V1_02.mdx` |
| `war3mapImported/TotemUndeadV1.00.mdx` | `war3mapImported/TotemUndeadV1_00.mdx` |
| `war3mapImported/TowerForsakenV1.02.mdx` | `war3mapImported/TowerForsakenV1_02.mdx` |
| `war3mapImported/TowerIllidariV1.03.mdx` | `war3mapImported/TowerIllidariV1_03.mdx` |
| `war3mapImported/TownHallElfV1.01.mdx` | `war3mapImported/TownHallElfV1_01.mdx` |
| `war3mapImported/TownHallForsakenV1.03.mdx` | `war3mapImported/TownHallForsakenV1_03.mdx` |
| `war3mapImported/VoodooLoungeFelOrcV1.01.mdx` | `war3mapImported/VoodooLoungeFelOrcV1_01.mdx` |
| `war3mapImported/VoodooLoungeGurubashiV1.01.mdx` | `war3mapImported/VoodooLoungeGurubashiV1_01.mdx` |
| `war3mapImported/VoodooLoungeUndeadV1.00.mdx` | `war3mapImported/VoodooLoungeUndeadV1_00.mdx` |
| `war3mapImported/WarDrummerFrostwolfOrcMammothV1.00.mdx` | `war3mapImported/WarDrummerFrostwolfOrcMammothV1_00.mdx` |
| `war3mapImported/WarMillFelOrcV1.02.mdx` | `war3mapImported/WarMillFelOrcV1_02.mdx` |
| `war3mapImported/WarMillGurubashiV1.01.mdx` | `war3mapImported/WarMillGurubashiV1_01.mdx` |
| `war3mapImported/WatchTowerFelOrcV1.02.mdx` | `war3mapImported/WatchTowerFelOrcV1_02.mdx` |
| `war3mapImported/WatchTowerGurubashiV1.02.mdx` | `war3mapImported/WatchTowerGurubashiV1_02.mdx` |
| `war3mapImported/WatchTowerUndeadV1.00.mdx` | `war3mapImported/WatchTowerUndeadV1_00.mdx` |
| `war3mapImported/ZigguratDemonV1.05.mdx` | `war3mapImported/ZigguratDemonV1_05.mdx` |

## 11. Duplicate-ID Trap Sample (first 40 of 410 colliding Unit/Ability IDs)

Never reuse a 24p 4-char ID directly in `main` without checking: these IDs refer to **different objects/models** in the two maps.

| Kind | ID | 24p Object (Model) | `main` Object (Model) |
|---|---|---|---|
| `U` | `E01D` | N'raqi Arcanist (yogg) (`Mindflayer.mdl`) | Harbinger of Ny'alotha (Nzoth) (`Mindflayer.mdl`) |
| `U` | `H00Y` | Commander of the Scarlet Crusade (Rise from the ashes) (`Brigitte_Abbendis.mdl`) | High General (Scarlet) (`Brigitte_Abbendis.mdl`) |
| `U` | `H08G` | Scarlet Crusader Lord (Scarlet) (`saidandathrohan.mdl`) | Grand Crusader (Scarlet) (`saidandathrohan.mdl`) |
| `U` | `H0A2` | Monastery Commander (Scarlet) (`RenaultMograine.mdl`) | Scarlet Commander (Scarlet) (`RenaultMograine.mdl`) |
| `U` | `Nman` | The Destroyer (Warsong-Bloodpact) (`-`) | Mannoroth, the Destroyer (Warsong-Bloodpact) (`-`) |
| `U` | `O04H` | Fire Ascendant (twilight) (`DreadRevenant.mdl`) | Champion of the Twilight's Hammer (Creep) (`DreadRevenant.mdl`) |
| `U` | `U00P` | C'thrax Aberration  (`GeneralVezax.mdl`) | Lieutenant of N'Zoth (Nzoth) (`GeneralVezax.mdl`) |
| `U` | `U026` | Aspect of Magic (nexus) (`MalygosV7.mdl`) | Matriarch of House Waycrest (KulTiras) (`MeredithWaycrestV1_01.mdl`) |
| `U` | `U02B` | Yogg-Saron Champion  (`FacelessOneReaper.mdl`) | N'raqi Aberration (Nzoth) (`FacelessOneReaper.mdl`) |
| `U` | `e00B` | Thornspeaker (Bear Form) (`DruidoftheClawKulTirasV1.02.mdl`) | Wickerbeast  (`DruidoftheClawKulTirasV1_02.mdl`) |
| `U` | `e00W` | Broll Bearmantle (Brown)(Bear Form) (`-`) | Arcane Annihilator (Quelthalas Siege Form) (`Bloodelf_Arcane_Annihilator_V2.mdl`) |
| `U` | `e01L` | War Station (Warsong) (`OrcWarStation.mdl`) | Gryphon Marksman (Scarlet) (`ScarletGryphonRider.mdl`) |
| `U` | `h004` | Troll House  (`ForestTrollHut0.mdl`) | Troll Hut (Frostwolf Farm) (`ForestTrollHut0.mdl`) |
| `U` | `h005` | Barricades (Tinker Barricades) (`Barricade1.mdl`) | Vertical Wooden Gate (Gate - Open) (`Gate_Vertical_L.mdl`) |
| `U` | `h00B` | Irondrake (Ironforge) (`BloodstoneIrondrake.mdl`) | Vertical Wooden Gate (Gate - Closed) (`Gate_Vertical_L.mdl`) |
| `U` | `h014` | Forward-Marshal (Stormwind-Offensive) (`-`) | Trading Post (Sea) (`Building_TradingPost.mdl`) |
| `U` | `h018` | Defender (Ironforge) (`DwarvenWarrior.mdl`) | Warrior (Ironforge) (`DwarvenWarrior.mdl`) |
| `U` | `h01N` | Faceless Corrupter (C'thun Faceless Corruptor) (`FacelessOne.mdl`) | Vile Corrupter (Cthun) (`Rhinolox.mdl`) |
| `U` | `h01W` | Gate of Silvermoon (Closed) (`ElfGate.mdl`) | Elven Gate (Gate - Closed) (`ElfGate.mdl`) |
| `U` | `h01X` | Gate of Silvermoon (Open) (`ElfGate.mdl`) | Elven Gate (Gate - Open) (`ElfGate.mdl`) |
| `U` | `h01Y` | Gate of Silvermoon (Dead) (`ElfGate.mdl`) | Elven Gate (Gate - Dead) (`ElfGate.mdl`) |
| `U` | `h02P` | Naga Sea Witch (Nzoth Elite) (`HeroNagaSeawitch.mdl`) | Holding (Sunfury T1) (`BE_TownHall1.mdl`) |
| `U` | `h02W` | Plague Cauldron  (`CauldronWithHeads.mdl`) | Dummy (Warsong) (`DUMMY.mdl`) |
| `U` | `h035` | Chapel (Lordaeron) (`ChurchOfTheHolyLightV1.00.mdl`) | Arcane Study (Lordaeron Magic) (`LordaeronMageTower.mdl`) |
| `U` | `h03C` | Lightning Bolt (illidan cine)  (`Lightnings Long.mdl`) | Black Rook Hold (Neutral Hostile) (`FoundryIronHordeV1_01.mdl`) |
| `U` | `h03E` | Training Hall (Gilneas) (`GilneasCathedral.mdl`) | Worgen Manor (Gilneas Specialist) (`GilneasCathedral.mdl`) |
| `U` | `h03F` | Reginald Windsor (Arathor-Demi) (`HeroPaladin.mdl`) | Control Point Defender (Sentinels) (`Building_SentinelTower.mdl`) |
| `U` | `h03I` | Moon Priestess Amara (sentinels - demi) (`HeroMoonPriestess.mdl`) | Nijara (Skywall Research) (`DarkIronMill2.mdl`) |
| `U` | `h03M` | Runestone (Sentinels) (`BridgeObelisk.mdl`) | Hunter Tower (Sentinels Tower) (`Building_SentinelTower.mdl`) |
| `U` | `h03N` | Improved Runestone (Sentinels) (`BridgeObelisk.mdl`) | Improved Hunter Tower (Sentinels Tower) (`Building_SentinelTower.mdl`) |
| `U` | `h03P` | Gnomish House  (`HeroTinkerFactory.mdl`) | Gnome Dwelling (Ironforge Other) (`Workshop.mdl`) |
| `U` | `h03Q` | Garrison (Gilneas) (`GilneasBarracks.mdl`) | City Watch (Gilneas Barracks) (`GilneasBarracks.mdl`) |
| `U` | `h03W` | Danath Trollbane (Arathor-Demi) (`TheCaptain.mdl`) | Control Point Defender (Lordaeron) (`-`) |
| `U` | `h048` | Guild (Ironforge) (`DwarvenForge.mdl`) | Forgeworks (Ironforge Research) (`DwarvenForge.mdl`) |
| `U` | `h04C` | Pikeman (Stormwind) (`Spearman Lordaeron_Medium.mdl`) | Vanguard (Stormwind) (`stormwindfootman.mdl`) |
| `U` | `h04R` | Uldum Gate (Open) (`BigElfGate45.mdl`) | Diagonal Wooden Gate (Gate - Open) (`Gate_45_RightAlternate.mdl`) |
| `U` | `h04S` | Uldum Gate (Closed) (`BigElfGate45.mdl`) | Diagonal Wooden Gate (Gate - Closed) (`Gate_45_RightAlternate.mdl`) |
| `U` | `h04T` | Uldum Gate (Dead) (`BigElfGate45.mdl`) | Diagonal Wooden Gate (Gate - Dead) (`Gate_45_RightAlternate.mdl`) |
| `U` | `h04X` | Darkshore Runestone (Sentinels) (`BridgeObelisk.mdl`) | Harvest-Witch (Gilneas) (`VrykulHuntressRider.mdl`) |
| `U` | `h057` | Light's Dawn Cathedral (Gilneas) (`Cathedral.mdl`) | Galley (NightElves) (`NightElfDestroyerShip.mdl`) |
