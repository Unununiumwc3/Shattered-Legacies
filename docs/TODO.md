# TODO

Open work and playtest checks only. `[ai]` = implementation work, `[you]` = human playtest check or design decision.
Finished items are deleted here and recorded in `CHANGELOG.md`; designs live in `docs/DESIGN.md`; testing commands
and procedures live in `docs/TESTING.md`. Older lists: `docs/history/TODO-archive.md`. Current version: `0.89.2`.

---

## Open Implementation Work (`[ai]`)

### Ready & Short-Term
- [ai] **N91 -- Variety by difficulty** (**READY**, `DESIGN.md` 19.8): 0 / 10 / 20 / 35 / 50% random picks in `AiProduction`; the vote's text names it (`AiApi.SetDifficultyNote`).
- [ai] **Deferred 0.89.0 Brann follow-ups**: (1) Deadmines and Shadowforge as solo dormant dungeons (`B9 Magmus`), (2) Raid contracts `RA-1` to `RA-6` (Ragnaros, Tomb of Sargeras, Yogg-Saron, Dragons of Nightmare, Broodmother, Dimensius), (3) secondary insurgencies `IN-1, 2, 4, 5, 8, 9, 10, 11` and bosses `B4`–`B8`, `B10` (`Gahz'rilla`, `Firallon`, `Ingvar`, `Atal'alarion`, `Elemental Lords`, `Anhuur`), (4) `Features.BrannMapWindow` 256x256 BLP parchment-tile frame popup (currently Plan B text dialog).
- [ai] **Brann Step 2 (after `kept_items.txt`)**: replace the 33 pieces of `EquipCatalog` / `ItemData.patch3/IZ10..IZ1x` (numbers currently text-only) with real stats, slots, tiers, and small bonuses (faster mounting/digging, less boss damage).
- [ai] **Patch 3.0 post-test work**: final kits (Garek, Levi, Anya), fix any named freeze, hero list / skill order / spell data for the bot, object database and checks for 3.0 ids.
- [ai] **I4 -- Recruit economy and free tech**: measure gross income, actual deductions, food used/cap and free tech at 5, 10 and 15 minutes on Recruit and Warlord with `game_stats.py` / `measurements.csv` against the 0.85.6/0.88.3 difficulty rates.
- [ai] **Wise Council follow-up (after human `-testkit council` check)**: if human players are hit by the freeze, rebuild `A033` / `A0OF` on a non-item base; otherwise keep `docs/LESSONS.md` "Open".

### Faction Rework & Slot Pool (`DESIGN.md` 19)
- [ai] **N94 -- The Scourge's Acherus flies** (19.6): awaiting `[you]` decision on all four knights as condition.
- [ai] **N95 -- Farstrider ambush** (19.10): awaiting `[you]` decision (this variant vs. alternatives; human-only?).
- [ai] **N97 -- Slot pool steps 2 to 5** (19.1): handover queue, kinds; P21 and P22 join after in-game check (P15 and P18 belong to Brann).
- [ai] **N98 -- Step 6: Argent Dawn against the Scarlet Crusade** (19.3): Hearthglen against Tyr's Hand, second bases Light's Hope and Scarlet Harbour (awaiting `[you]` chapel placement & team choice).
- [ai] **N103 -- 24p content** (19.12): make a *set* the unit of `import_24p.py` (units, abilities, models, icons, limits, credits in one entry); Order Inquisitor for Lordaeron first, Scarlet/Argent sets with N98 (`docs/CONTENT_24P.md`, `docs/24P_CONCEPTS.md`).
- [ai] **N104 -- Citadels with a condition each, and the Naxxramas scene** (19.6): awaiting `[you]` three conditions & whether the scene can be stopped.
- [ai] **N83 -- Layout leftovers**: home dungeons last (only where an area needs CPs / creep XP, never passages); Azjol-Nerub wider and flatter only if Ahn'Qiraj still lacks room after playtest.

---

## Playtest Checklist (`[you]`)

Every in-game verification item grouped by version, newest first.

### 0.89.2
- [you] **Brann start (5 minutes, default 3.0 map)**: `patch3Bag=1` in the dump; backpack opens bag and equipment; tracker sits left of scoreboard and below timers with Contract Board & League Office buttons; no idle worker icon.
- [you] **League Workshop & Smith in Ironforge**: arrow over Brann; boots and potions buyable; Smith stall below it.
- [you] **Brann Level 6 & contracts**: Q W E R sit in the bottom row; accept a contract, give one up, pick a finding (`-testkit post EV-1 3`), all without windows.
- [you] **Brann travel & militia**: ship from Menethil, gryphon from Ironforge, zeppelin from Ratchet (model facing & height); free a CP in Kalimdor -> militia looks like the faction's workers and fights.
- [you] **Brann multiplayer & other factions**: 2 players for 2 min (19 players, Explorers' League on P18, no desync when F9 fills); as Stormwind, Cartel, Legion -> tax/oil show cleanly, nothing Brann-related in tracker; also test 3.0 map without owning the campaign (shop, backpack, worn items surviving death).
- [you] **Wagons, insurgencies, bosses & bot dump**: TH-2 wagons & IN-6 naga walk the whole way (`-testkit post TH-2 1`, `-testkit insurgency IN-6`); `-testkit boss b2` (Stitches walks 5 points to Goldshire) & `boss b3` (bombs explode; Footman stun/Storm Bolt chips Break Bar); `-testkit bt1`..`bt10`; long bot game with `-autodump` (`BRANN` section).
- [you] **Brann Step 2 & 3**: run `-testkit 30 shop` -> `-testkit 30 keep` -> `kept_items.txt`; drop V0-L7R-0N model into `/home/agent/inbox/assets`; switch on `hunt`, `endgame` (`-testkit titan`), and `naga` (`-nagawake`/`-nagahome` twice with bots) one feature at a time (`Rules/Features.cs`).
- [you] **Direfury Captain Marwyn models (`LordaeronMarwyn.mdx` & `EvilMarwyn.mdx`)**: check in-game textures, scale, click box, sounds, and effects on Captain/Royal Commander Marwyn (`hZa4`) and Risen Lord Marwyn (`uZad`).
- [you] **Falric & Marwyn (`A056` & `"Lords of Reflection"`)**: hand-learn `A056` (*Call the Captains*) to **level 2** (`LESSONS.md` rule 3); test L1–L4 summons as Crown Prince (`Hart`, 0→3 abilities, Falric's passive dmg reduction) and High King (`Harf`, Royal Commanders with +20% stats and 1→4 abilities); as Scourge Lich King complete `"Lords of Reflection"` and cast the 100-mana Frozen Throne summon (`AZcb`, 60 s Risen Falric & Marwyn).
- [you] **Spider Throne of Azjol-Nerub (`nZx0`)**: claim Azjol-Nerub (`War of the Spider` / `Reclaim Azjol-Nerub`) and train Crypt Lords (`uZab`, 75g, Impale + Spiked Carapace), Nerubian Viziers (`nZad`, 32g, Shadow Bolt Volley + Curse + Raise Dead), Nerubian Seers (`nZae`, 26g, Abolish Magic + Web + Raise Dead), and Warriors (`nZaf`, 17g).
- [you] **Baron Rivendare (`U00A`)**: verify movement speed (`290`) feels right in game.
- [you] **Chained Magtheridon at Hellfire Citadel**: inspect Magtheridon and his 4 shackle pillars at `(240, -26152)` NW of Hellfire Citadel (`o008`), confirm Fel Horde's Citadel rescue leaves him chained, and test Legion's `"Unchain the Pit Lord"` 60-s channel.
- [you] **N87 -- Leaving Argus**: verify teleporter tooltip reads `"Argus"`, yellow ground labels sit over `(22952, -29964)` and `(23072, -29344)` (and hide once summoned), and completing `"Argus"` prints the yellow hint + yellow minimap ping at the teleporter.
- [you] **N88 -- Archimonde lands at Satyrnaar**: summon the Burning Legion (human & bot) and confirm Archimonde + the Twisting Nether's non-structure army land in batches at Satyrnaar `(-14144, 6848)` while buildings stay on Argus and Demon Portals stay open.
- [you] **N89 -- Archimonde & Stronghold emergency recall**: cast `Emergency Recall` (`AZcc`, 4 min CD) on Archimonde and `Recall Legion` (`AZcd`, 3 min CD) on Legion Stronghold (`u00G`) as human; drop a bot Archimonde below 40% HP near enemies to verify automatic 5-s warning and army landing beside him.

### 0.88.3
- [you] **Patch 3.0 testkit**: `-testkit 30` (`levi`, `garek`, `themes`, `explorers`, `shop`, `clear` between); check orange FREEZE lines, missing models/icons/texts, level 4 values, backpack/item death survival, and online without owning campaign.
- [you] **Ironforge & other bots building at home (`-autodump`)**: Mustering Hall north of Mining Colony (~`12192,-2976`), next big building south (~`12192,-3808`), then across bridge (~`12960,-2912`); no early `home full ... overflow anchor`; confirm no other bot stops building when gaining quest halls.
- [you] **Food & difficulty**: vote text names both food rules; scoreboard shows `60 + 4/CP` for humans (lower for bots, min 40); Soldier and Recruit still field armies.
- [you] **Demon Gates**: no upgrade buttons; wake on Dark Portal open; Nethergarde, Deadwind Pass, Stormwind Keep upgrade one each; two Hourglass swap buttons for Fel Horde only (3 min CD); quick test `-demongates`.
- [you] **Outland elites (N92)**: Royal Guard, Sea Witch, Executioner, Fel Death Knight at limit 4 — check if too weak, right, or if next two types also need reducing by 2.
- [you] **Marrowgar's quest & fork spells**: 5 conditions in F9, 3 capitals tick on fall/flee, only while Lich King lives; `## SPELLS` shows no refusals on `AZfa` and `AZxc` before research.

### 0.88.2
- [you] **Trolls polish**: Vol'jin prebuilt lv1 with no starting fighters; Zalazane at `(-7744, -6528)` (no min-0 aggro); `BTNProwl.blp` on Pact of the Lynx; Spirit Spire & Dinosaur Pen researches work; tribe units train at monuments (`o00Q`/`o00N`/`o00K`/`o018`, gated by `RZbo..RZbr`) and buildable Loa Shrine (`oZo2`) with `Rhme`/`Rhar`; Troll Elite Choice keeps both at 6 and raises chosen to 10 (+2 Council).
- [you] **Workers, Hourglass, CP Towers & Great Alliance**: 24p/fork workers (except Furbolg `nZy3`) don't harvest trees; Hourglass (`nZh0`) has no attack/Attack/Stop buttons and fills bottom-to-top; CP Defenders + Multishot hit air; Great Alliance truce lasts 25 min before 30:00 / 20 min after.
- [you] **Fallbacks, Satyrnaar & Legion Book**: Skywall claims & keeps `nVXP`/`nTFW`; Satyrnaar claims Felwood (`n07C`), joins Sentinels' conqueror, upgrades `Rhme`/`Rhar` at Corrupted Tree; Theramore gets `nZh8`, Forsaken `n02J`, Ashtongue `n00I`; Forsaken (on Legion team) & any Legion ally can use Book of Medivh.
- [you] **Bot builder & spells (`-autodump`)**: P0 Orcish Horde builds Altar of Storms early; P7 Dalaran avoids Greymane Wall loops; 0 refusals on `YBMM` and `YBSB`.

### 0.88.0 - 0.88.1
- [you] **Visual / terrain spot-checks**: halved Aqir Tunnel (`nZvu` 1.1) & Wailing Caverns cave (`nZu2` 0.5), expanded Wailing Caverns oasis/cave props, Hive'Regal/Hive'Zora props, Sulfuron Spire CP left of `swSS`, halved Timbermaw Hold tucked into hill, Scourge Spirit Tower `(-3360, 22112)`, Southern Ashenvale (`n08U`) + `"Break the Blood Pact"`; F9 `"World Chronicle"`, `-questtext off`, bot Shadowforge route, compact `-heroes`.
- [you] **Remaining 0.88.0 mechanics**: standing faction without fallback -> vassal / 60 s refugee fallback; Scourge Ebon Blade on Icecrown capture + Lich King's Knights & war-deed DKs + 50-min bot Ascension + Helm drop; Bilgewater Kezan base & `"Return to Ratchet"` tanker oil; Dalaran -> `"Theramore"` + `"Pact of Theramore"` / `"Hyjal Coalition"`; Scarlet free first fallback & hover text; Sunfury joining Outland; Forsaken 10-CP Free Will & Val'kyr gate; Kul Tiras Highbank on `n00M`; Archimonde lvl 12, `"Corrupted Crusade"`, `-autopilot -nohourglass`, single Maiev / single Deathwing after 50 min, N'Zoth permadeath on Avatar quest.

### 0.87.0 - 0.87.1
- [you] **Confirm 0.87.1 default (N51)**: fork-scope-only semicolon rewrite (`check_semicolons.py --fork-only` gating).
- [you] **Hand-learn new hero skills to level 2 (`LESSONS.md` rule 3)**: `EZa1` (`AZaj` Penance), `UZa7` (`AZa7`, `AZa8`, `AZaa`), `HZa2` (`AZac`–`AZaf`), `UZa9` (`AZak`–`AZam`).
- [you] **Confirm 0.87.0 defaults & balance**: N19 chained Illidan `(7116, -30624)`, Purged Illidan Penance, Half-Demon Maiev (`EZa0`); N20 Scourge Hourglass `RZas` flying citadels; N30 Avatar of Sargeras 3rd ultimate (`AZaa`) + 50-min Deathwing `(17344, -3456)` + amphibious Tomb crossing; N48 Archaedas `GolemStatue` & small Earthmeld (`AZah`); N8 Iso'rath 4100 range, airborne ogres, Heart of Iso'rath (`IZa3`) 5-s madness.

### 0.86.0 - 0.86.1
- [you] **Confirm 0.86.1 defaults**: N55 `"The Grand Alliance"` desperation merge; N56 Crown of the Triumvirate (Velen `IZa2`, Archimonde `IZa1` + fallback drop, L'ura `HZa1` at Eredath, Light's Judgment `AZa5` beam); N43 Netherstorm Stasis Chamber markers & 20-s channel beam.
- [you] **Confirm 0.86.0 layout & defaults**: N7 Scarlet Harbour <-> Borean Tundra pier ferry; N2 `-edges` check (Teldrassil south corridor, Ironforge -> Loch Modan, West Tirisfal); I31 Azjol-Nerub throne/CP alignment; N86a Nexus CP `nZh3`; N85 Feralas ridge & Un'Goro west pass (`-testlayout ungoro`); N80 Neutral Hostile Scarab Wall `h02U`; N78 Un'Goro boulder stun `AZh0`; N48 VoidPushOut on blink into void; JPEG minimap (`war3mapMap.blp`).

### 0.85.1 - 0.85.7
- [you] **0.85.7 defaults**: N3 bot ferries & scripted army moves (`MoveLegionArmyToAlterac`, `SulfuronToSkywall`, `n0BE` gated by `R01L` + 10 s cost); N49 `-autopilot -noheroes` / `full` / `off` mid-game switching.
- [you] **0.85.6 defaults & missing imports**: 2-client minute-2 multiplayer test; I24 Neutral Extra passive alliance; I33 Nazjatar `nZb0` `ufma=20` & `nZb2` `udep=nZb0`; N45 Defias 60 food & Skywall `eLFA` unlimited; N50 difficulty gold share; check `h086` (`Building_SpawningGroundsWestfall.mdl`) and `nZk2` (`DUMMY.mdl`) in game.
- [you] **0.85.4 early lag check**: run `-botbreak` during minutes 0–10 to separate unit-count lag from bot tasks.
- [you] **0.85.1 - 0.85.3 layout & mechanics (`docs/TESTING.md` "Layout test")**:
  - N76 Echo Isles cluster size, fords (Echo -> Bloodtalon -> Spitescale, Tel'Abim -> Alcaz/Kezan/Zandalar), Horde early-contact timing.
  - N77 Spitescale start base space & `"Free the Echo Isles"` walk/handover.
  - N78 Un'Goro tree wall, eruption boulder rate/size/damage, fire elementals & `AZh0` stun.
  - N79 Veil of Uldum (`-testlayout veil`), titan constructs strength, and whether Feralas/Thousand Needles passes need timed rocks.
  - N80 Aqir Tunnel timing (does it bring AQ to Tauren too early?).
  - N81 Early Black Empire <-> Ahn'Qiraj road through Nerubian Tunnels.
  - N82 Area labels size/height/positions and fog visibility.
  - N83 General layout checks: Zin-Azshari & The Abyss ships/ferries/channels, Zandalar start & Atal'Dazar recall, Vault of Y'Shaarj, Hive'Regal/Hive'Zora, Sandfury Zul'Farrak, Grim Batol dragons, Theramore Isle CP, Kil'jaeden & temptation Hourglass buttons, Mal'Ganis lvl 10 Inferno, Earth/Crystal Golems cap 6, Conjurers' random spells.

### 0.84.0
- [you] **Temptations (`-testtempt`, 10 min)**: `weaken orcs` -> Neeru replaces Thrall, D19/D20 open; trolls accept -> Vol'jin exiled, `"Blood of the Soulflayer"` (Hakkar `UZa5`); `kj` closes slot; `offer scarlet` opens cleanly.
- [you] **Quest rewards & starts**: Blood of the Soulflayer, The Lich King's Knights (early Acherus + Thassarian carryover), Ratchet Outpost & Trade with Kezan, Skywall pre-fall seats (`nVXP`/`n0BK`), marching Ragnaros (`N00D`) + Sulfuras, lvl 12 Dimensius + Consortium caravans, Sunfury Kil'jaeden vassal guard, Furbolgs/Defias/Centaur 0.83.3 data intact, troll start pause until cinematic ends, long game checking `Conquest.OnAlignmentChanged`.
- [you] **C6 / N48 flyer transport (`-testkit flyers`)**: load `hgry`, `n065`, `EZn1`, `UZwx` into `hbot`, sail, unload via `AZa4`/`Sdro`, sink over deep water to verify drowning.
- [you] **P9 Trolls lobby & hand-learn 0.84.0 hero skills to level 2**: 2-client min-2 MP test with P9 Darkspear Tribe; hand-learn skills on `HZa0`, `UZa4`, `NZa0`, `UZa5`, `OZa0`, `OZa1`, `UZa6`, `OZa2`, `OZa3`, `UZa8`.
- [you] **N61b Satyrs**: check corrupted trees staying green under painted ground (acceptable vs. `SetDoodadAnimationRect`).

### 0.83.0 - 0.83.3
- [you] **I29 Gilneas Greymane Wall**: screenshot or `-trail on` + `-dump` if units still wait beside the wall.
- [you] **N47 Azjol-Nerub cleanup**: inspect kingdom in game to confirm no needed prop was removed.
- [you] **N48 Unflyable terrain**: note which areas need exception rectangles (`EXCEPTIONS` in `unflyable.py`) and how island flyers (Teldrassil, Zandalar, Northrend wyrms) should cross water.
- [you] **0.83.1 follow-ups**: Twilight fallback rule (only after Cho'gall died or Twilight Citadel lost); Marin Noggenfogger not spawning with Ethereals; Capital Palace -> Undercity spawning reliably.

### 0.81.2 - 0.82.1
- [you] **I22 Twilight Citadel pass gate**: screenshot from above showing which way Elven Gate (`h01X` at `18048, -2176`) sits off arch `D01K`.
- [you] **0.81.2 / 0.81.3 void & dungeons (`docs/TESTING.md` "0.81.3 checks")**: Nazjatar/Timbermaw/Deepholm void spacing (no cross-void sight/attacks); `HideUnitBottomLeft` vs Azjol-Nerub/Undercity; Timbermaw cave model, Azjol-Nerub rune doors, Exodar landing deck, Deathwing ritual visuals, sacrifice goal/dig/waystones/Claw/furbolg prices.
- [you] **I5 Deepholm channel button**: screenshot identifying selected unit, tooltip, and intended slot if an unexpected button appears.
- [you] **C5 Book of Medivh**: cast `"Guardian's Abjuration"` / Voodoo spell once to confirm effect & visuals.

### 0.80.1 - 0.80.6
- [you] **Wise Council (`-testkit council`)**: bot path (`-autopilot on`, check `op=learn hero=OZxj` without freeze), human path (`-autopilot off`, learn to lvl 2 on Dark Prophet `OZxj` and Lady Vashj), and full `-autodump` game with Dark Prophet past 53 min.
- [you] **War3Log empty-model spam**: confirm `model creation failed - ` lines with empty path are gone.
- [you] **0.80.0 - 0.80.6 core checks**: bot gates open (`closed now 0 of bots`), scheduler timers (`AiApi.Every`), recall cliff landing, Nafien Bear's Charge cliff safety, 2-client min-2 MP test; Great Alliance tax convoy (`-taxconvoy`, Pack Horses, Defias ambush ping), human southern-kingdom hold & Garithos tax path, truce recall isolation, Twilight Dragonmaw fallback without Cho'gall, C4 late-game unit density across difficulties, Book of Medivh spell book `A0BT` + `AiRitual`, bots' free research requirements & Scourge Flight, recall capitals only.

---

### Open Design Decisions (`[you]`)

Non-playtest choices waiting for maintainer direction before `[ai]` implementation:

- [you] **Great Alliance defaults (0.80.4)**: confirm truce-end lore text, team names (`North Alliance`/`South Alliance`), Garithos tax, neutral-member/vassal split behavior, and undelivered tax return.
- [you] **N39 -- Less gold overall**: measure income share with T2 first, then decide (e.g. -5 gold per CP).
- [you] **N42 -- Remove quest fail deadlines (`ObjectiveExpire`)**: review and approve `objective_expire_report.md` before changing the 58 quests.
- [you] **N75 -- Concept gaps (`DESIGN.md` "Timelines" 18)**: Legion temptation prices, bots for new mechanics, unified seat list, alignment flags, pre-fall hooks, exile details, global turn timeline.
- [you] **N86 (0.85.4) open design choices**: Echo Isles CP vs. Zalazane kill objective for trolls (avoid ally snatching), Zandalari vs. Orc home CP expansion rule, Bilgewater start location (Ratchet vs. Orgrimmar vs. Kezan).
- [you] **N94 / N95 / N98 / N104 / N106 / N107**: Acherus flight condition (all 4 knights?), Farstrider ambush variant/human-only, Argent Dawn chapel spot & team, Naxxramas scene conditions, Marrowgar extra Northrend armor/bleed, Atal'ai as 5th troll tribe.
- [you] **N99 - N102 / N105 / N110 (`DESIGN.md` 19)**: per-faction plans (Lordaeron/Scarlet first), Undercity entrances & palace ruin pick, `"United in Death"` turned faction names/spells/rewards, regional capture rewards (Scourge Dalaran first), Cult of the Damned 3 acts, new factions & fallback pairings from `docs/24P_CONCEPTS.md`.
- [you] **Other open concepts**: Sunfury joins Horde rework (return to Silvermoon / Blood Elves), Item G destructible WC3 Thandol Span bridge, C9 Ny'alotha seal event & Deepholm hills bosses, C11 Dalaran Theramore fallback roster price, N1 sea route / ferry cost after T2, N6 mercenary hero tavern, N11 Tomb islands bot ferry condition, N16 Garithos storyteller Arthas & Northrend hero, N28 Ner'zhul's Legacy, N32 Well of Eternity multi-claimants, N34 Kul Tiras invades Kalimdor, N35 Quel'Thalas & Sentinels reunification.
- [you] **Archive triage**: review remaining items in `docs/history/TODO-archive.md`.
