# Changelog

One version for the whole map (`0.MINOR.PATCH`, in `Ai/AiSetup.cs` and `src/WarcraftLegacies.CLI/appsettings.json`).
Each entry has a **Map** part (the fork's features, WL changes, map data) and a **Bot** part (`Ai/`); a part without
changes is left out. Entries before 0.80.0: `docs/history/CHANGELOG-map-0.52-0.79.md` and
`docs/history/CHANGELOG-bot-0.34-0.79.md` (the bot's file also holds the map's entries before 0.52).

## 0.89.5 - Variable-choke Blunderbuss, Brann Void Quest Arena & Curator boss, Bird/Sewer/AQ-Tunnel minigames & 0.89.4 bug fixes

### Map

- **0.89.4 Playtest Bug Fixes & F9 Commands/Cheats** (`gen_hourglass.py`, `Hourglass.cs`, `SlipstreamSpellLegionTeleporter.cs`, `content_0895.py`, `QuestTameMammoths.cs`, `EventsSetup.cs`, `Loadout.cs`, `TestKit.cs`, `CommandManager.cs`): fixed the missing green icon on **Tempt: Whispers to the Horde (`RZa7`)** & **Accept: Embrace the Burning Blade (`RZad`)** (`BTNFelOrcGrunt` -> `BTNChaosGrunt`); fixed **Legion spawning 2 Hourglasses** by guarding `_building.ContainsKey(pid)` in `Hourglass.Create()` & `Place()`; fixed **Legion Teleporters (`A0UB` Portal to Northrend / `A0UC` Portal to Alterac)** by removing the unconditional `"stop"` + `Refund` in `SlipstreamSpellLegionTeleporter.OnStartCast` and switching their `Ncl2=0` `Ncl6` orders from `"cripple"`/`"corrosivebreath"` to pure no-target `"battleroar"`/`"howlofterror"`; fixed Tauren **Tame the Mammoths** (`QuestTameMammoths` moved from unreachable Borean Tundra to frostbound Kalimdor **Winterspring**, registered `h0CO`'s active `TP07` *Crippling Shout* in `EventsSetup`, updated `R0AA` name and `h0CO` tooltip/upgrades `Rhme,Rhar,R00W`); hardened bot Brann (`SupportHero`) against Turn-8 Patch 3.0 `HeroBag` crashes by skipping human `HeroBag` sync/essential-item handling when `!AdventurerState.IsHuman`; stopped `-testkit` typos from falling through to the legacy WL 5.0.4 hero dump (added `-testkit help` & explicit error); and formatted F9 **Commands** & **Cheats & Debug** into cleanly grouped, readable paragraphs.
- **Variable-Choke Blunderbuss (`AZj0`)** (`Brann/BlunderbussLine.cs`, `Brann/BrannSpells.cs`, `Slot/SupportHero.cs`, `adventurer.py`): reworked **Concussive Blunderbuss [Q]** into a free-aim point-target magical buckshot line (`Ncl2=2`, `Ncl6="carrionswarm"`, `900` range, castable anywhere without a target) whose cone & range scale dynamically with click distance (**Close `<=320`**: wide ±30° 420-range fan, 115% front / 65% pierce; **Mid `<=620`**: balanced ±15° 650-range cone, 100% / 55%; **Far `>620`**: tight ±5.5° 900-range slug, 100% / 45%) with choke-specific gunfire sounds, crisp pellet streaks, wall-ricochet support inside Brann's Void Vault, and updated bot `SupportHero` cast order.
- **Brann's Dynamic Void Quest Arena & Anti-Physical Boss: The Curator** (`Dungeons/BrannArena.cs`, `Bosses/BossCurator.cs`, `Brann/DamageRules.cs`, `terrain/brann_arena_0895.py`, `terrain/gen_minimap.py`, `Terrain/AreaLabels.cs`, `VoidPushOutData.g.cs`): carved a reusable `18×18`-tile Void Quest Arena in `SouthVoidA` `(-8064, -30080)`, re-rendered `war3mapMap.blp` so it shows on the minimap, added `"Explorer's Vault"` label + always-visible stone rim, Exit/Abort Rune, and Karazhan Vault Rift `(14336, -17344)` across all games; hosts 1 event at a time with live mid-game theming (`SetTerrainType`, `SetBlight`, perimeter props, weather, prop FX) and wall-mirroring projectile reflection; added **The Curator (`nZ58`)** — 90% Physical Resistance, +40% vulnerable to magical Blunderbuss, shielded by orbiting **Astral Flares (`nZ59`)** that block Blunderbuss shots along the line until cleared or bypassed via wall ricochets, awarding **Curator's Arcane Core (`IZjl`)** + **Ricochet Rounds** (+1 wall bounce).
- **Split Regional Bird Hunts (`OP-8a` / `OP-8b`) & Stackable Bird Flesh (`IZji`)** (`Contracts/BirdHuntContract.cs`, `Equipment/BirdFleshItem.cs`, `Digs/Survey.cs`, `World/Routes.cs`): added **Intercepted Dispatch (`OP-8a`, Kalimdor, 18 Ravens `nZ51`)** and **The Harbor Scavenger (`OP-8b`, Eastern Kingdoms, 18 Albatrosses `nZ57`)** where 18 visually identical neutral-passive birds hide 1 uniquely named target; clicking birds reveals names while **Surveyor's Kit** briefly flashes the target ONLY within `1000` range; every downed bird drops stackable **Bird Flesh (`IZji`, stacks to 10, +150 HP small potion on independent CD `AIh1`, sells for `12g × charges`)**; the target drops a physical quest item (`IZjj` / `IZjk`) Brann must return — and rival heroes can steal & fence at any shop for **250g**! Rewards: 90 s rival hero/capital vision + 4 min Spyglass True Sight (`OP-8a`); +15g/turn harbor trade + free Transport Ship + 2 Free Sea Ferry Passes (`OP-8b`).
- **Undercity Sewer Entrance (`DOsv` Sewer Vent) & Plague Rat Infestation (`OP-9`)** (`Contracts/RatInfestationContract.cs`, `Terrain/AreaLabels.cs`, `AdventurerSetup.cs`, `adventurer.py`): placed the always-visible exterior **Undercity Sewer Entrance** directly at the stock `DOsv` Sewer Vent west of Capital City `(6080, 8480)` with an `"Undercity Sewers"` label, linked to Undercity's NW iron gate `DZv1` `(-12846, -28366)` and usable by Brann anytime before Forsaken cultivate Undercity (with safe eviction if Forsaken claim it); surface rats leak from the Sewer Vent while 4 hidden **Plague Rat Nests (`nZ52`)** inside dormant Undercity spawn **Pestilence (`AZ7p`)** Plague Rats (`nZ53`) that burst toxic clouds on death; rewards **Apothecary Antitoxin** (client hero heal + 100g, Brann Field Flask refill + 5 min 50% Poison DR).
- **Always-Visible Direct Neutral Building & Yak Waystations** (`World/Waystations.cs`, `AdventurerSetup.cs`): moved the 12 decorative Neutral Passive Field Waystations (Thandol Span Barracks `hbar` "Kaserne", Lumber Mill `hlum`, Forges, Windmill, Merc Posts, Checkpoints) plus **`Yak`** (`Otch` in Mulgore) out of the human-Brann gate so all players see the renamed, invulnerable landmarks in every game; removed the redundant Rifleman helper so Brann clicks the actual building or Yak directly (interactions remain Brann-only).
- **Hourglass Autopilot "Turn All ON" Crash Fix & Burning Legion Temptations Rework** (`Timelines/Core/HourglassAutopilot.cs`, `Timelines/Core/TemptationManager.cs`, `Testing/TemptationTest.cs`, `timelines/gen_hourglass.py`, `Ai/AiSpells.cs`, `Ai/AiAutocast.cs`, `AbilityData/AZr6.json`, `UpgradeData/{RZa7..RZac}.json`): fixed the crash when pressing Hourglass **Autopilot: Toggle All (`AZr6`)** by replacing `Ncl6="berserk"` with pure no-target `"whirlwind"`, moving `AZr6` off `AZr0`'s `(3,0) R` slot to `(2,1) D`, deferring autopilot toggles and `BlzSetAbilityTooltip` refreshes onto a `0.0 s` timer outside `EVENT_PLAYER_UNIT_SPELL_EFFECT`, and guarding `AiSpells`/`AiAutocast` against structures; replaced boring `IsWeakened` Legion temptation gating with three concrete lore-driven one-time conditions — **Orcs (D18)**: Ashenvale forest line felled (`ForestLine.GapCut`), **Forsaken (D21)**: free Forsaken control Undercity (`Square.IsOpen` + Undercity CP), **Saidan / Scarlet Crusade (D22)**: Tyr's Hand has fallen.
- **Ahn'Qiraj Full-Corridor 50-Step Visual Debris Excavation & Brann Sabotage (`OP-10`)** (`Dungeons/AzjolNerub.cs`, `Terrain/Seals.cs`, `DestructableData/BZ70.json`, `Contracts/AqTunnelSabotageContract.cs`, `Brann/BrannAirStrike.cs`, `content_0895.py`): filled the **entire** 16,581-unit Nerubian Tunnel S-corridor with **50 sequential slices of unselectable, non-interactive `BZ70` Tunnel Debris**; unselectable `u019` Qiraji diggers physically stand at the active rubble front, shatter **1 debris slice per minute** (`50:00` base), and march deeper each step while the progress label moves with them; Ahn'Qiraj's **Deploy Excavation Brood (`RZ72`, 1000g × 3)** adds +2 marching diggers per level and speeds clearing to finish 5 minutes sooner each (`45m` / `40m` / `35m`, bot-supported); Brann's **Collapse the Shaft (`OP-10`)** re-collapses **5 debris slices** behind the dig front (`+5m` delay) on win or shatters **3 slices** (`-3m` + 150g) on fail. Added `-testkit qline|flesh|birds|birds ek|rats|mole|aqtunnel|arena curator|arena abort|shop` (`BrannTests0895.cs`).
- **Clean 20-Slot Lobby, Merged `NPC Events` (`EventSlot`), Hidden 3-Slot `SlotPool` & Multi-Wake Fix** (`Timelines/Core/EventSlot.cs`, `SlotPool.cs`, `Hourglass.cs`, `SplitFaction.cs`, `SlBotSetup.cs`, `NazjatarFallback.cs`, `NazjatarAlarmBot.cs`, `LongMarchDeparture.cs`, `LongMarchCaravan.cs`, `LegionImpostor.cs`, `AdventurerConfig.cs`, `BrannTests.cs`, `PlayerSetup.cs`, `slot_pool_0895.py`, `Info.json`, `Units/*.json`): migrated all 187 frame-0 creeps off `P21` (`OwnerId: 20 -> 24` Neutral Aggressive), removed pool slots (`P11`, `P14`) from the lobby, moved `P15`/`P21`/`P22` bits out of Force 0 (`Scourge, Legion`) into Force 6 (`"NPC"`), equalized `TechData`/`UpgradeData` masks across `P11`/`P14`/`P21`/`P22`, and kept **`P22` (`"NPC Events"`)** as the 20th lobby slot shared via `EventSlot` (dynamically renamed `"Kodo Caravan"` / `"Brann Bronzebeard"` with per-event alliances and clean reset, freeing `P15` completely for a future faction); expanded hidden `SlotPool` to 3 slots (`P11`, `P14`, `P21`) with automatic temporary-bot preemption so Forsaken always gets a slot; fixed repeated `-nagawake` -> `-nagahome` -> `-nagawake` cycles by adding `Hourglass.Remove`, living-unit filtering in `CountUnitsOf`, `BaseIncome` reset guard, `LastReleaseError` + `-slotpool` diagnostics, and per-wake trigger cleanup in `NazjatarFallback`.
- **Brann Workshop `rag1` Shop Vouchers & Archaedas Granite Skin / Earthmeld Fix** (`brann_recipes.py`, `RecipeData.g.cs`, `RecipeEngine.cs`, `ItemData.patch3/IZ20..IZ5d.json`, `BrannTests0895.cs`, `content_0870.py`, `AbilityData/{AZae,AZah}.json`, `Events/ArchaedasSpells.cs`): generated 120 inert `OldId="rag1"` shop vouchers (`IZ20..IZ4x` for 106 basic components, `IZ50..IZ5d` for 14 Direct Favor Actives) matching the proven working Smith Recipes so Workshops deliver real Patch 3.0 items cleanly on purchase (`CreateItem` -> `UnitAddItem`/`HeroBag.Equip`/ground drop + instant `TryCombineAll` recipe auto-forging + full gold refund on failure) and added `-testkit shop`; fixed Archaedas's missing **Granite Skin (`AZae`)** icon (`PassiveButtons\PASBTNHardenedSkin.blp` / `CommandButtons\BTNHardenedSkin.blp`) and rebuilt **Earthmeld (`AZah`)** on native 1-level **`ACds` (Divine Shield Creep)** (`8 s` invulnerability, `35 s` CD, `50` mana, hotkey `[D]`) removing `ANcl`/`barkskin`/`Abun`/`BlzUnitDisableAbility` while layering `Aeth` phase-walk, 70% move speed, stone tint, and `30 HP/s` (`240 HP`) regen.

### Bot

- **Hidden `SlotPool` Bot Quest Auto-Completion** (`Ai/AiQuestAutoComplete.cs`): switched timed-quest and deadline-quest checks from `GetPlayerController(f.Player) != MAP_CONTROL_COMPUTER` to `!SimpleBot.IsBot(f.Player)` so hidden `SlotPool` slots taken over via `AiApi.TakeOver(slot)` receive full bot quest auto-completion without needing lobby `"NPC"` slots.

## 0.89.4 - Brann 3.0 backpack/inventory, NPC/Travel Master buttons, starter kit cooldowns & multiplayer audit fixes

### Map

- **Brann UX, Shop Buying, Recipe Icons, Satchel (`Keeper's Map [C]` & `Feign Death [V]`), Travel Vision, Markers, Field Waystations & Yak** (`brann_recipes.py`, `adventurer.py`, `Workshops.cs`, `RecipeEngine.cs`, `FeignDeath.cs`, `BrannSpells.cs`, `BrannAirStrike.cs`, `Survey.cs`, `ObelisksAndKey.cs`, `BrannTests.cs`, `JournalJ1.cs`, `Routes.cs`, `TravelMasters.cs`, `Npc.cs`, `Diplomacy.cs`, `Waystations.cs`, `AdventurerSetup.cs`, `SaddleUp.cs`, `BossFrame.cs`): fixed the whitened 78×2 Smith Recipe `.blp` icons (fixed `write_blp` float normalization, skipped unreadable source BLPs, added automated brightness read-back check); fixed Workshop/Smith item buying by adding `ipow=0, isel=1` to all `IZ1*`/`IZr*`/`IZs*`/`IZt*` items, giving `IZ1m..IZ1s` 7 distinct icons, listening to `EVENT_PLAYER_UNIT_SELL_ITEM` alongside `PICKUP_ITEM` with per-handle dedup, and auto-equipping bought Direct Favor Actives onto `[D]`; moved `Saddle Up` off `A` (Attack Move collision) to `Z` (`Switch Mount` -> `X`), added **`Keeper's Map [C]`** (`AZ7m`) and **`Feign Death [V]`** (`AZ7n`, 15 s immovable/invulnerable death pose dropping aggro, blocked in boss arenas) into `Explorer's Satchel [T]`, and wired `Dig Here [R]`, `Survey [E]`, and `-testkit bt4 3` for Mimiron's Key; added live `900`-radius travel `fogmodifier` vision, moved Menethil/Stormwind/Theramore/Boralus Travel Masters onto verified walkable harbor piers with Brann-only light-blue overhead markers, switched quest-giver NPCs to golden `?` (`RandomObject.mdl`), and enabled one-way allied vision (allies share vision to Brann, not back); turned 12 truly unrescued decorative Neutral Passive buildings (including Thandol Span Barracks `hbar` & Lumber Mill `hlum`, Burning Steppes Forge, Arathi Windmill, Outland Forge, Mulgore Camp, 4 Utility Merc Posts, 2 Forward Checkpoints) into Brann **Field Waystations** (leaving all 17 Goblin Shops and faction rescue buildings untouched) plus turned **`Yak`** (`Otch` in Mulgore) into a Nomad Guide with remote Kalimdor recipe forging, flask refill, and Nomad's Stride (`+15%` MS).
- **World Chronicle #1, Doubled Quest Timers, Storytelling Insurgencies, Deathwing Drain, Majordomo Fix & Fel/Orc/Tauren Balance** (`Announcer.cs`, `ObjectiveExpire.cs`, `InsurgencyDirector.cs`, `DeepholmEvent.cs`, `FelHordeObjectInfo.cs`, `SlObjects.cs`, `TaurenTribesObjectInfo.cs`, `TaurenTribesFaction.cs`, `QuestTameMammoths.cs`, `content_0895.py`, `docs/BALANCE.md`, `dump_summary.py`, `Ai/MEASUREMENTS.md`): moved **World Chronicle** to #1 under Shared Quests in F9; doubled non-entangled `< 24` turn quest deadlines (preserving Plague-entangled Lordaeron quests and Blackrock Unification); switched Insurgencies to storytelling triggers (Stormwind/Ironforge/Harbors falls, zero blind random rolls without Brann) with stronger turn-scaled waves & tier-2 escorts; lowered Deathwing's self-drain from `10 HP/s` to `3 HP/s`; fixed white **Majordomo Executus (`UZz0`)** & **Hakkar (`UZa5`)** via clean palettised `Hero_Executus_Fixed.{blp,mdx}`; applied Kul Tiras–style caps to Fel Horde heavy units (`nchr` 10, `owar` 8, `o01O` 6, `nbdk` 4, `odkt` 4, `nina` 3 — stats, 1-food, and Dark Portal timing untouched); buffed Orcish Horde (`o00G` Kor'kron, `n03F` Blademaster, `ogru`, `o00A`, `oshm`, keeping the exclusive Blademaster vs Kor'kron choice); reworked Tauren Tribes' elite choice to **Tauren Chieftain (`vP51`) vs Ragetotem Berserker (`oZtb`**, Critical Strike `AZtb`, Cleaving Attack `AZtc`, active Bloodlust/Enrage `AZtd`, and Sunder Armor `-5` Orb of Corruption `AZte`), moved Ogre Lord (`vP52`, limit 4) to Ogre Mound, added Rexxar's **"Tame the Mammoths"** quest unlocking unused **Mammoth Wrangler (`h0CO`)** at Wyvern Roost, buffed `otau`/`okod`/`owyv`, and logged the 62m MP Warlord playtest (`no-20261231-123910`) + `>= 20m` bot-vs-bot balance benchmark (`docs/BALANCE.md`).
- **Brann 14-Workshop economy, Stormwind Cloak of Shadows, 8-Smith visual recipe crafting & 398-item catalog** (`Equipment/RecipeEngine.cs`, `Equipment/RecipeData.g.cs`, `Equipment/EquipCatalog.cs`, `Equipment/Gadgets.cs`, `Equipment/Smith.cs`, `World/Workshops.cs`, `World/Routes.cs`, `adventurer.py`, `brann_recipes.py`, `docs/BRANN_ITEMS.md`, `ItemData.patch3/IZr0..IZt5.json`, `Imports/ReplaceableTextures/CommandButtons{,Disabled}/{BTN,DISBTN}Recipe_*.blp`): added **Stormwind** as the 14th League Workshop at `(9856, -10496)` selling **Cloak of Shadows (`IZ1r`)** directly for `2 Favor + 100g` (reworked `Gadgets.IsCloakEligible` so it turns **all other nearby allied units invisible** — including heroes and troops — never Brann himself and never structures); gave every Workshop distinct regional Gold-only basic components + 1 Direct Favor Active 3.0 Item (including **Lich Orb `eslo`**, **Flame of Al'ar `efoa`**, and **Bottled Storm `etbs`** wired onto `D` via `AZ7d`/`AZ7e`/`AZ7f`) plus **Gryphon Fast Travel (15g)** between visited open Workshops (`Routes.StartFlight`); converted all 8 **League Smiths (`hZ52`)** into real Recipe Shops selling **78 scroll-badged visual Recipes (`IZr0..IZt5`)** with 156 generated gilded-scroll `BTNRecipe_*`/`DISBTNRecipe_*` BLP icons that require 2–4 basic components from at least 2 different Workshops + Favor and auto-forge from classic slots, 3.0 equipment slots, or the 30-slot bag; generated the complete 398-item slot-categorized abilities catalog (`docs/BRANN_ITEMS.md`).
- **Brann start, camera, CP liberation, Blunderbuss AoE, specialist pets, boss status bar & Keeper's Map UI** (`Rules/HeroBag.cs`, `MacroTools/UserInterface/FactionMultiboard.cs`, `Slot/BrannFaction.cs`, `Slot/Liberation.cs`, `AdventurerSetup.cs`, `Contracts/LeagueDesk.cs`, `Contracts/MarkSet.cs`, `Brann/BrannAnim.cs`, `Brann/BrannSpells.cs`, `Brann/BrannAirStrike.cs`, `Digs/Dig.cs`, `Digs/Survey.cs`, `World/MapIcons.cs`, `World/BrannTracker.cs`, `World/JournalJ1.cs`, `World/LeaguePanel.cs`, `Equipment/Loadout.cs`, `EndGame/KeepersMapUi.cs`, `EndGame/ObelisksAndKey.cs`, `Bosses/BossFrame.cs`, `Bosses/BossImmolthar.cs`, `BrannTests.cs`, `adventurer.py`): fixed the 1/s Patch 3.0 `HeroBag` runtime error by wrapping equipment slot indices in `ConvertLoadoutSlot(slot)` (added Rule 41 to `docs/LESSONS.md`, logged the separate MP `8:07` freeze `none-20261230-222551` in `docs/TODO.md`); hid CP/Income/Food scoreboard columns for Explorers' League (`FactionMultiboard.HideResourceColumns`) so Brann fits cleanly on the multiboard; paused Brann during the 59 s opening stop (`CinematicMode.AddPausedUnit`) and delayed intro/J1 hints until `CinematicMode.Ended`; removed `LeagueDesk.ShowPlace`'s 2 s camera snap-back; fixed `Liberation` CP ownership priority (active CP-conquer contract client always first -> Sworn teammate -> nearest friendly ally owning closest CP on the same landmass -> `lastGood` -> Ironforge); upgraded **Blunderbuss (`Q`)** with a larger fiery muzzle flash, visible fast `TripleBullet.mdx` projectile, and 50% buckshot splash in 200 AoE; stripped blue `MagicSentryCaster.mdl` / stock `ANcl` cast FX across Brann abilities; gave Row-4 specialist pets distinct abilities (**Primal Bite `AZ7g`**, **Wild Cheer `AZ7i`**, **EMP Shock `AZ7k`**) and fixed Clockwork Guardian's `BTNDwarfGolem.blp` icon; kept Boss Cores visible as real carried items (`Loadout.CarriedCoreItems`) and displayed `Cores` in `LeaguePanel`; replaced floating boss shield popups with a single stationary live-updating `texttag` above bosses (`Shield`, `Weak Point`, Immol'thar `Pylons`) while allowing `W`/`E` to chip shields; enlarged Brann-only quest markers (`1.9x` + ground halos), added persistent dig search rings + compass/distance Survey feedback + widened dig tolerance (`220`) + flicker-free `MapIcons` diffing; built a real Heroes III-style 4x4 visual **Keeper's Map** frame (`KeepersMapUi.cs`, `-testkit bt4 [0..3]`) peeling `0->5->11->16` tiles across 3 Obelisks with Ping/Dig buttons.
- **Archaedas Earthmeld & Acherus QWER icons** (`Events/ArchaedasSpells.cs`, `content_0870.py`, `ebon_blade.py`, `content_0880.py`, `AbilityData/{AZac,AZad,AZae,AZaf,AZah,AZak,AZal,AZam}.json`, `UnitData/{UZe1..UZe4,uZo2..uZo5}.json`): fixed **Archaedas's Earthmeld (`AZah`)** by adding `Ncl4=0.0` (eliminating silent `ANcl` follow-through lock), clearing stock `ANcl` caster FX, moving it to `(1,1) D` (`BTNStoneForm.blp`, `"barkskin"`), giving Granite Skin (`AZae`) `PASBTNHardenedSkin.blp`, and removing synchronous self-`BlzUnitDisableAbility` (using `Abun` + invulnerability + deferred disable of `Awaken`/`Boulder`); assigned 4 distinct icons and clean `Q/W/E/R` positions `(0,0)..(3,0)` to the 4 Death Knights on both Ebon Blade Acherus (`UZe1..UZe4`) and Scourge Acherus (`uZo2..uZo5`).
- **Brann combat kit rework (`Q/W/E/R` Gyrocopter Air Strike & `Explorer's Satchel [T]`)** (`BrannAirStrike.cs`, `BrannSpells.cs`, `Survey.cs`, `SaddleUp.cs`, `Gadgets.cs`, `Loadout.cs`, `EquipCatalog.cs`, `BrannTalentDefs.cs`, `BrannTalentHooks.cs`, `DamageRules.cs`, `SupportHero.cs`, `FelHordeDrain.cs`, `adventurer.py`): rebuilt Brann's main command bar around 4 combat hero skills (**Q Concussive Blunderbuss** `AZj0` with `BTNExplosiveShot.blp` and explosive SteamTank/Firebrand VFX; **W Flash Powder** `AZj1` native `ANsi` AoE Disarm with `BTNFlash.blp`, `WhiteChakraExplosion.mdx`, and a 3 s `-25%` boss damage flash debuff; **E Steel Trap** `AZjt` placing mechanical `Crystal Beartrap SD.mdl` `hZjq` traps that snap for burst Hero damage, a 6 s Bleed DoT, and 30% slow; **R Gyrocopter Air Strike** `AZj3` Lv 6/12/18 with a dodgeable 5 s countdown ring, 5 parallel `hZjp` Ironforge Gyrocopters flying overhead, 3 s mortar carpet bomb, Lv 2 Centerpiece Stun Bomb `DwarfDreadNaughtRocket.MDX` + `AZju` stun, and Lv 3 8 s friendly-fire Burning Napalm burning both enemies and allies), unified all active 3.0 trinkets/gear onto **`D`**, kept **`F`** clean for Hero Skills, and moved all utility/companion abilities into the **`Explorer's Satchel` (`T`, `AZsb`)** spellbook (**Q Call Bronzebeard's Bear** `AZjw` innate from Lv 1 with auto-scaling at Lv 1/6/12/18 and renamed **Wild Regeneration** `AZjq`/`BTNRegenerate.blp`; **W Expedition Beacon** `AZjx` auto-scaling at Lv 1/5/10/15 on upgraded dwarven lantern `PostLanternNOGLOW.mdl`; **E Survey** `AZj4` with golden `AImaTarget.mdl` compass lights instead of Flare; **R Dig Here** `AZjy`; **A Saddle Up** `AZj5` with real `BTNOrcRam.blp`/`BTNGryphonUp.BLP` icons; **S Switch Mount** `AZjz`); retired `IZj9` and `IZ1y`, formatted all 18 talent tooltips with clean single-newline paragraphs, and aligned talent synergies (**Serrated Traps**, **Blinding Flash**, **Sky-Captain's Salvo**).
- **Brann boss overhaul & new Boss B4: Immol'thar (Dire Maul)** (`BossImmolthar.cs`, `BossFrame.cs`, `BossesStop2.cs`, `BossesStop3.cs`, `BrannTests.cs`, `BrannTalents.cs`, `AdventurerSetup.cs`, `adventurer.py`, `check_boss_armor.py`): replaced cryptic `[O.]` Break Bar text with a glowing `ManaShieldCaster.mdl` shield bubble, `"SHIELD X/Y - Hit with Q!"` callouts, dispel/thunderclap break bursts, and `InnerFireTarget.mdl` `"WEAK POINT! Hit with Q!"` prompts; added per-boss telegraph/impact FX themes across all 7 bosses (eliminating generic Flare/FlameStrike repetition); upgraded boss models and scales (`2.10x–2.35x`) with distinct 24p assets (`Infernal FerSZ.mdx`, `StygianHulkV2.mdx`, gilded `Unit_DarkIronGolem.mdl`, `Doomlord.mdx`, `HeroNagaSeaWitch.mdl`, `SkyHydra.mdx`, `Thane_BoneHorn.mdx`); added new Tier II Boss **B4: Immol'thar** (`nZjz`) in Dire Maul courtyard `(-16576, -9664)` tethered to **4 respawning Arcane Pylons** (`hZjr`, `NerubianZiggurat.mdx`, `ImmolationBlueTarget.mdx`, live `"MFPB"` lightning beams) that grant invulnerability until all 4 are destroyed (opening a 25 s vulnerable window + 6 s Weak Point before reforming) and drop **`IZjh` *Eye of Immol'thar*** (Boss Core) plus permanent **Arcane Ward** (`+100` Max HP, `+50` Max Mana); expanded `-testkit boss` to cover all 7 bosses (`b1`–`b4`, `b11a`, `b11b`, `b12`) with minimap pings.
- **3.0 Backpack & native Brann Talent Tree** (`HeroBag.cs`, `BrannTalents.cs`, `AbilityData.patch3/ATua.json`, `adventurer.py`, `check_json.py`): kept the stock clickable `ebua` backpack untouched (30-slot inventory + 9 equipment slots) and overrode stock `ATua` in-place using the official Patch 3.0.1 `ATal` Talent Tier Abilities field **`"aabi"`** (Level 1–6, Pointer 0, replacing the non-existent `"Tal1"` field) with Brann's 6×3 Explorers' League talents (`AZ80`–`AZ8h`); restored `HeroBag.GrantTalentPoint` (`ttal`), wired Patch 3.0.1 `BlzResetUnitTalents` into the 150g Ironforge Smith reset, restored `BrannTalents.TickSync` native sync alongside `Explorers' League -> Talents`, and added a `"Tal1"` guard in `check_json.py`.
- **Surveyor's Kit, Field Flask & Cloak cooldown groups + tooltip fix** (`ItemData/{IZj9,IZjg,IZja}.json`, `AbilityData/AZj4.json`, `adventurer.py`, `check_json.py`): fixed the typo `"icdg"` -> real WC3 ItemData field `"icid"` with three distinct stock ability cooldown groups (`"AIfs"`, `"AIrl"`, `"AIvi"`), removed `<600` / `>1400` from Surveyor's Kit tooltips (which WC3 truncated as an unclosed `<obj,field>` tag), and added `"icdg"` / `<digit` guards in `check_json.py`.
- **Scalable 3rd upper-bar `Briefing` menu & `LeaguePanel` backdrop fix** (`TrackerPanel.cs`, `SatyrCorruption.cs`, `BrannTracker.cs`, `LeaguePanel.cs`, `LeagueTalentTab.cs`, `docs/LESSONS.md`, `docs/FEATURES.md`): replaced the broken floating top-right `BoxedText` HUD with a 3rd upper-bar special menu named **`Briefing`** anchored under **Allies (F11)** via `SpecialMenuManager` + `ArtifactMenuBackdrop` / `ArtifactItemBox` (identical look to **Artifacts (F7)** and **Powers**), visible only for relevant factions (North/South Alliance Imperial Tax, Bilgewater Cartel, Satyr Corruption, Brann & contract clients, and future events) with live 2 s updates and `×`/`Esc` closing; restored the standard top-right Turn timer for Brann; migrated `LeaguePanel` and `LeagueTalentTab` off `BoxedText`/`TrackerLeft` to `ArtifactMenuBackdrop`/`ArtifactItemOwnerText` (zero `BoxedText` frames remain) and made `-panel` immediately open/close `LeaguePanel`; added Rules 38–40 to `docs/LESSONS.md`.
- **Brann companion rework (Bronzebeard's Brown Bear + Row-4 Specialists) & Patch 3.0 secondary stats** (`BrannSpells.cs`, `BrannTalentDefs.cs`, `BrannTalents.cs`, `BrannTalentHooks.cs`, `DamageRules.cs`, `BossFrame.cs`, `BossesStop3.cs`, `AdventurerConfig.cs`, `BrannFaction.cs`, `adventurer.py`, `spell_rules.txt`, `SlAiSpells.g.cs`): replaced *Titan Watcher* with **Call Bronzebeard's Bear** (`hZja`, `GrizzlyBear` Tank ultimate that scales HP/damage/armor AND physical size `1.0x/1.22x/1.45x` across Lv 1/2/3 while unlocking **Bear Taunt** `AZjn` + **Stout Brew** self-heal `AZjq` at Lv 1, **Thick Dwarven Hide** `AZjr` at Lv 2, and **Earthshaker Slam** AoE stun `AZjs` at Lv 3; Sjonnir's Earthen allies now spawn `nZa8`); kept all 18 talents intact while turning Row 4 into a mutually exclusive 2nd-companion specialist choice fighting alongside the Bear (**Brann's Epic Egg → Devilsaur** `hZjn` [Damage], **Glibb, Loyal Ape** `hZjo` [Heal/Support], or **Clockwork Guardian** `hZjm` [Utility/Control]); smoothed talent progression to **Lv 3 / 6 / 9 / 12 / 15 / 18** with `+1` early bonus talent points from boss defeats (capped at 6 total); populated Blizzard's native Patch 3.0 secondary stats (`ASde` — Resolve, Spell Resistance, Ability Speed, Spell Amp, Spell Vamp, Crit Chance/Damage, Lifesteal, Mana Efficiency, Evasion) with modest, balanced scaling across all 18 talents (30 unique IDs), Relic/Titan/Ring 3.0 gear (`iabi`, `iusa=0`), and companion presence.
- **Brann Gryphon air travel & anti-air buff** (`Routes.cs`, `SaddleUp.cs`, `UnitData/hZj9.json`, `adventurer.py`): switched NPC air travel routes (`R5`–`R8`) to `war3mapImported\BrannGryphon.mdl`; buffed Gryphon Brann (`hZj9`) into a dedicated air-only fighter (`ua1g = "air"`, cannot attack ground units; `44–58` Hero damage at `1.55 s` CD, `550` range, `650` HP, `5` armor, scaling `+3` dmg and `+25` HP per Brann hero level on mount).
- **Lordaeron High Exarch Turalyon (`hZd0`) demi-hero fix & rework** (`QuestSonsOfLothar.cs`, `content_0840.py`, `UnitData/hZd0.json`, `AbilityData/AZh1..AZh4.json`, `Imports/war3mapImported/LegendaryPaladin.mdx`): initialized `SetObjectLimit(Turalyon, 0)` at startup (hiding him from the Altar until *The Sons of Lothar* completes instead of letting `RefundZeroLimitUnits` silently cancel spam-clicks) and unlocked `SetObjectLimit(Turalyon, 1)` on Hellfire Peninsula capture for Kazzak-style Altar revives (`100g / 60s`, max 1 alive, `upgr = "Rhme,Rhar"`); imported 24p's `LegendaryPaladin.mdx` model (100% stock textures, matching existing `LegendaryPaladin_portrait.mdx`); replaced his duplicate Paladin abilities with 4 distinct Army of the Light abilities Lordaeron lacked (**Radiant Rebuke** AoE Silence `AZh1`, **Blinding Flash** AoE Miss+Slow `AZh2`, **Lothar's Resolve** AS/MS Aura `AZh3`, **Lightforged Blade** Cleave `AZh4`), automatically added to `SlAiSpells.g.cs`.
- **Hourglass Autopilot Spellbook submenu** (`Timelines/Core/HourglassAutopilot.cs`, `Hourglass.cs`, `TimelineSystem.cs`, `ForsakenBetrayal.cs`, `gen_hourglass.py`, `AbilityData/AZr0..AZr6.json`, `UpgradeData/RZ70.json`): added the human-only **Autopilot Controls** Spellbook (`AZr0`, distinct `spb5 = "unrobogoblin"` so it never clashes with Zandalari's Loa Pacts `AZpx`) at `(3, 0)` on the Hourglass of Fate (shifted Fel Horde's `RZ70` to `(1, 0)`), giving every non-Brann human player an Hourglass with 5 independent fair-resource toggles (**Units**, **Spells & Abilities**, **Hourglass Abilities**, **Heroes**, **Unit Production**) plus **Toggle All**, live desync-safe local `[ON]`/`[OFF]` tooltips, and 3-layer bot protection (never added to computer bots, stripped on leaver takeover, rejected in the cast handler).
- **NPCs, Travel Masters, Diving Bell & Workshops** (`adventurer.py`, `TravelMasters.cs`, `Npc.cs`, `ContractEngine.cs`, `Workshops.cs`, `hZjb.json`): replaced unit-target/shadowmeld `BUTTON_ORDERS` (`"acidbomb"`, `"ambush"`, etc.) with 20 pure instant no-target orders, removed `BlzSetUnitSkin` calls on `nmrk`-based Travel Master and Witness buildings, checked Travel Master reach against `d.Unit`'s actual position with chat + floating error feedback, fixed `Npc.OnTalk` so Magellas still speaks after `JournalJ1` auto-starts at `0:10`, auto-attached `AZ68` (`Talk`) on every `NpcManager.Spawn` (fixing the Nazjatar Diving Bell), and added `Asid` + `SetItemTypeSlots(u, 11)` so Workshops sell regional stock.
- **Multiplayer desync & engine-event safety** (`LeagueDesk.cs`, `LeaguePanel.cs`, `Loyalty.cs`, `Distress.cs`, `DamageRules.cs`, `BrannTalentHooks.cs`, `MarkSet.cs`, `BrannSpells.cs`, `MenuDialog.cs`, `BossFrame.cs`, `Gadgets.cs`, `TitanVoltron.cs`): moved `LeagueDesk.ShowPlace`'s timer and `LeaguePanel._revivePicks` / `Loyalty.SyncLastTeamNames()` outside `GetLocalPlayer()` (also fixed revive button overlap and removed unused `CloseInCombat`), replaced non-deterministic `Dictionary` iteration in `Distress`, eliminated synchronous `UnitDamageTarget` inside `EVENT_PLAYER_UNIT_DAMAGING` (folded Crack the Shell shatter into event damage; deferred Runed Carapace thorns with `try/finally` and Break Bar DR), deferred synchronous `RemoveUnit`/`DestroyTrigger`/`BlzStartUnitAbilityCooldown`/`BlzEndUnitAbilityCooldown` calls, and added a `BeamSeq` token to prevent `BossFrame.StartRotatingBeam` windup leaks.
- **Alliances, 3.0 Loadout slots, mounts, kit & bosses** (`DesperationAlliance.cs`, `DiplomaticAccords.cs`, `Loadout.cs`, `EquipEffects.cs`, `Routes.cs`, `Revival.cs`, `BrannDungeons.cs`, `SaddleUp.cs`, `BossesStop3.cs`, `SupportHero.cs`, `BrannTracker.cs`, `Smith.cs`, `JournalStop2.cs`, `ContractEngine.cs`, `ContractCatalogue.cs`, `RegionalContracts.cs`, `InsurgencyDirector.cs`, `Cue.cs`, `content_0893.py`): kept sworn Brann synchronized on Grand Alliance / Kaldorei Accord / The Horde merges; separated `EquipCatalog.Slot*` from WC3 engine slots `0..8`, switched `IZ1u` Flail of the Deep to offhand base `epfc`, retired starter trinket `IZ1y` cleanly on upgrade, and scaled HP proportionally in `EquipEffects.Reapply` to close the mid-combat heal exploit; fixed `AZ79`/`AZjg` `Ncl6` orders (`"shockwave"`/`"stasistrap"`), `hZjh` `utar="ground"`, `HZj3` sound/walk/run, Blackwater Behemoth Bioluminescent Fish unit type (`nmrl`), Spider Throne `nZad`/`nZae` `Q` hotkey collisions (`AZao`->`W`, `AZce` Web->`W`), *Weak Point Savant* `+50%` ally bonus, *Ancient Vigil* Twin Watcher provoke & tooltip, *Heightened Reflexes* dodge order & hero stun, *Signal Flare* True Sight, *Gnomish Net* refund & Frostbite coexistence, *Leave No Dwarf Behind* ship/ward/speed-buff safety, `Routes` attack-enable after death, `Revival` / `IllidanThief` steal order & consumable droppability, Nazjatar mounted entry & ocean Gryphon fallback, `SupportHero` Q-cap / leaver cleanup / retreat hearth, `Features.BrannEndGame` Office tracker button, `JournalStop2` J2 step index, abandoned dig contract restore, Stitches `StageSiege` respawn, `DW-5` / `TH-1` / `ClientRewardNote` / `Cue.BarBreak` / `Smith` Thorium Point talent reset / `TitanVoltron` mines & first drop, and `check_refs.py` (`Cue.ToggleMute`, `LeaguePanel.SwitchMode`).
- **Pre-existing CSharp.lua delegate collisions** (`Conquest.cs`, `DefiasPlunder.cs`, `QuestStonemasonsDue.cs`, `FurbolgQuests.cs`, `TemptationChains.cs`, fallback callers): replaced colliding `Action<int, player, bool>`, `Action<int, int>`, and `Func<unit>` signatures with payload classes (`AlignmentEvent`, `PlunderEvent`) and direct `Capital` reference so `delegate_check.py` reports 0 collisions.

### Bot

- **Tauren Berserker / Mammoth Wrangler AI data & 11-suite Brann headless sim** (`AiData.g.cs`, `SlAiData.g.cs`, `AiSpells.g.cs`, `SlAiSpells.g.cs`, `spell_rules.txt`, `brann_sim.lua`): regenerated bot build/spell/upgrade tables for `oZtb` Ragetotem Berserker (`AZtd` Enrage), `vP52` Ogre Lord on Ogre Mound, `h0CO` Mammoth Wrangler (`TP07` Crippling Shout), and `AZ7m`/`AZ7n` skip rules; expanded `brann_sim.lua` to 11 passing suites (`patch_0895` verifying Workshop `SELL_ITEM` purchase & dedup, `FeignDeath`, one-way allied vision, Key digging, 12 Waystations + Yak, and storytelling Insurgencies).
- **Spell-cast freeze checkpoints & Brann specialist pet spell rules** (`AiSpells.cs`, `spell_rules.txt`, `SlAiSpells.g.cs`): added `AiDiag.FreezeCheckpoint(...)` right before `IssueTargetOrderById`, `IssuePointOrderById`, and `IssueImmediateOrderById` in `AiSpells` to pinpoint any future native-order freeze, and registered Brann's specialist pet spells (`AZ7g` Primal Bite, `AZ7i` Wild Cheer, `AZ7k` EMP Shock) in `spell_rules.txt` (554 total combat spells: 458 WL + 96 fork).
- **Granular fair-resource Autopilot engine** (`AiState.cs`, `AiSystem.cs`, `AiAutopilot.cs`, `AiApi.cs`, `AiCombat.cs`, `AiProduction.cs`, `AiBuilder.cs`, `AiTech.cs`, `AiAutocast.cs`, `AiQuestRunner.cs`, `AiDump.cs`): replaced coarse autopilot flags with a 5-bit per-player mask (`AutoUnits`, `AutoSpells`, `AutoHourglass`, `AutoHeroes`, `AutoProduction`) shared with the Hourglass Spellbook via `AiApi` (including pure spell-assist mode when Units is off) without forking bot logic; guaranteed **zero free resources** for autopilot by making `SimpleBot.HasPerks` always return `false` for autopilot (even in dev builds unless explicit `-autopilot perks` is used) and enforcing paid orders inside `AiTech.FreeOrder` whenever `!HasPerks`.
- **Sustained-fight bot spellcasting & complete stock spell coverage** (`AiSpells.cs`, `gen_spells.py`, `AiSpells.g.cs`, `SlAiSpells.g.cs`, `spell_rules.txt`): expanded the bot spell tables from 92 to **551** combat spells (458 WL + 93 fork incl. Turalyon's `AZh1` Radiant Rebuke & `AZh2` Blinding Flash, plus 119 autocast) by adding active combat stock-based spells (Blizzard, Storm Bolt, Frost Nova, Flame Strike, Chain Lightning, Healing Wave, Roar, War Stomp, Summons, etc. — essential for human Spell Autopilot where WC3's native AI never runs); reworked `AiSpellFight`/`AiSpells` to track sustained combat duration per cell (`FightDelaySec = 3 s`, tunable via `-spells delay <sec>`), chain multiple ready spells rapidly (`ChainEvery = 1 s`, protecting channels) within a tight scan budget, cast strictly inside cast range (never chasing), use O(1) first-valid-target selection for unit spells, and keep Blizzard-style cluster targeting for AoE spells.

## 0.89.3 - Brann 3.0 talent tree, E/D active bar, starter kit & Ram/Gryphon mounts

### Map

- **Brann Bronzebeard talent tree, E/D command bar, unlosable starter kit & mount models** (`Brann/BrannTalentDefs.cs`, `BrannTalents.cs`, `BrannTalentHooks.cs`, `World/LeagueTalentTab.cs`, `Rules/HeroBag.cs`, `BrannTracker.cs`, `GameTimeDialog.cs`, `adventurer.py`): replaced Anya's placeholder backpack with **Brann's Expedition Pack** (`IZ1z` -> `AZ8t` / `AZ80..AZ8h`, plus a full 6×3 **Talents** tab in `LeaguePanel` working in both Patch 3.0 and Classic) featuring 18 free-choice Explorer/Boss-Hunter/Watcher/Team talents unlocked at levels 6/8/10/12/14/16 (reusing/adapting Anya, Garek & Landen talents with 3-tier Boss > Creep > Player scaling and 150g Ironforge Smith reset); made **Relic Savant** automatic at Lv 3/7/11/15 (`10/14/17/20%` dmg, `3/5/8/10%` DR, no command button), moved Survey/Dig to the unlosable **Surveyor's Kit** (`IZj9`), added the unlosable workshop-refillable **Field Flask** (`IZjg`) and starter **Weathered Flash Powder** (`IZ1y`), replaced the 12 `IZ7*` bag proxies with dynamic **`E` (trinket)** and **`D` (active gear)** command-bar abilities (`AZ70..AZ7c`), moved Turn/Truce countdowns into `BrannTracker` locally for Brann so they never cover the 3.0 window, added `-testkit kit30` / `-testkit equip 1..34` / `-testkit talent`, and imported classic **BrannRam** (`HZj1`, johnwar) and **BrannGryphon** (`hZj9`, Araven) mount models & icons (credits in `docs/ASSETS.md` and `InfoQuests.cs`).

## 0.89.2 - The 3.0 map is the default; Brann gets a Contract Board, a League Office and a tracker; shops sell; people are buildings; ships and gryphons fly

Answers to the maintainer's playtest of 0.89.1. Checked with the simulated game and, for the first time, with the real C# -> Lua
conversion of the whole map (`lua_build_check.sh`), not in the game itself.

### Map

- **3.0 map by default**: `publish WarcraftLegacies` uses the game data of patch 3.0 and writes the plain file name; `--variant classic` builds the old one as a second file (`...-classic.w3x`, `[classic]` in the lobby). The 30-slot bag, the worn equipment and the smith exist only in the 3.0 map; the 0.89.1 playtest was the other one, that is why the inventory was "missing".
- **League Workshops sell**: they lacked the ability `Aall` that every working shop of this map has; without it a shop never finds its customer. Healing Salve left the list (the buttons need the place).
- **Contracts that stopped the bots**: "Letter Across the Span" raised an error whenever a bot wanted to post it (no other bot could post in that turn), "The Relief Drop" had no goal. CSharp.lua had lost a variable (LESSONS 37).
- **Contract Board** (`Contracts/ContractBoard.cs`, `hZ50`, left of the Hourglasses): one button per faction with work, always in the same place (north Alliance / south Alliance / Kalimdor). The tooltip says what, where, how far, pay and time; a click accepts. The last turn makes the name red. Giving a contract up is free in the first 30 s.
- **League Office** (`World/LeagueOffice.cs`, `hZ51`, above the board): the two running jobs (ping, give up with a second click), where to dig, nearest workshop, nearest travel master, the choice of a finding (now 90 s), two gadgets, the Keeper's Map, V0-L7R-0N. Both buildings work from anywhere. The Field Journal window and its ability `AZjb` are gone.
- **Brann's command card**: exactly twelve buttons, so R has its place.
- **Tracker** (`Rules/TrackerPanel.cs`, was `TrackerDropdown`): directly left of the scoreboard, in its look, below the timer windows. Every player reads only his own lines: tax = the Great Alliance, goal / oil / trade = the Cartel, corrupted trees = Satyrnaar, "what do I do now" with two buttons for board and office = Brann, "your contract" = a client.
- **People are buildings with a unit's model**: travel masters, witnesses, Magellas, Springspindle, purifiers and scouts were peasants and counted as idle workers. One travel master per dock (16, was 20) with a button per destination; the smith has a stall beside each workshop with a button per offer; a "Talk" button for the others. No windows any more for Brann.
- **Journeys**: a ship (over water: `content/sea_routes.py`), a gryphon or a zeppelin, each moving smoothly; the cloud stays below the fliers.
- **Fewer messages**: one new bot contract per turn (a cry for help first) and no line of chat for it; Brann's notes come one after the other; Favor floats over his head; boss messages only within 2000 of the boss.
- **Regional militia** (`Slot/RegionalMilitia.cs`): fighters of their own with the look of the faction's own workers; archers for the Night Elves.
- **Brann model, dual attacks, channeling & mounts** (`HZj0`/`HZj1`/`hZj9`, `Brann/BrannAnim.cs`, `Brann/SaddleUp.cs`, `DW-7`): installed TurieL's `BrahnBronzebeard.mdx` with ZethHolyblade's `Textures/BrahnBronzebeard.blp` skin and icons (credits in `docs/ASSETS.md` and `InfoQuests.cs`); added dual attacks (`uaen = 3`: Hero ranged Blunderbuss + Siege melee Dwarven Axe with matching `Alternate`/default weapon stances), unique ability icons (`BTNDwarfGolem`, `BTNRevealingLightnewalt`, `BTNBloodstoneBearRiderElite`, `BTNGryphonKing`), a sweeping `spell one` + rune channeling motion across Saddle Up / Survey / Marks / Recall / Travel, cartoon transformation puff VFX (`PolyMorphDone*` + `MirrorImageCaster`) on mount/dismount, a real flying Gryphon mount (`hZj9`, stock Gryphon Rider model, Brann's name, light normal attack, hidden-carried Brann, clear-walkable-ground landing, death survival) unlocked by the Alterac contract & visit quest **`DW-7: Wings of Alterac`**, and `-testkit mount|gryphon|channel`.
- **Spider Throne of Azjol-Nerub roster** (`content_0893.py`, `Dungeons/AzjolNerub.cs`): replaced the uncalibrated stock creep training list (200g–320g, wiped spells) on `nZx0` with four dedicated WL-scaled Nerubian units (leaving Neutral Hostile creeps untouched): **Crypt Lord** (`uZab`, Scourge Elite tier: 75g, 1650 HP, Impale, Spiked Carapace, Spawn Spiderlings, Resistant Skin; limit 4 / 3 for AQ), **Nerubian Vizier** (`nZad`, 32g, Shadow Bolt Volley, Raise Dead, Curse; limit 4), **Nerubian Seer** (`nZae`, 26g, Abolish Magic, Web, Raise Dead; limit 4), and **Nerubian Warrior** (`nZaf`, 17g, Spawn Spiderlings, Burrow; limit 12).
- **Baron Rivendare movement speed** (`UnitData/U00A.json`): raised from `270` to `290` to match Lord Marrowgar and fit his Deathcharger lore.
- **Captains Falric & Marwyn** (`Events/FalricMarwynEvent.cs`, `AbilityData/A056.json`, `content_0893.py`): imported Direfury's classic `LordaeronMarwyn.mdx` and `EvilMarwyn.mdx` (credits in `docs/ASSETS.md` and `InfoQuests.cs`); reworked Lordaeron Arthas's `A056` (*Call Royal Guard* -> *Call the Captains*) to summon Falric & Marwyn for 60 s with level-unlocking abilities (0→3 as Captains: Stalwart Plating dmg reduction, First Legion Bulwark, Shield Slam / Executioner's Cleave, Captain's Precision, Battle Roar) promoting to **Royal Commanders** under High King Arthas (`Harf`, +20% HP/dmg, 1→4 abilities adding Defender's Taunt & Execution Strike); added Scourge quest **`"Lords of Reflection"`** (after Lich King Ascension + Capital Palace fallen or LK lvl 13) restoring 250 max mana on the Frozen Throne and unlocking a 100-mana active summon (`AZcb`) of Risen Lords Falric & Marwyn (full 4-ability Halls of Reflection kits, 60 s duration).
- **Chained Magtheridon moved to Hellfire Citadel** (`Events/ChainedMagtheridonEvent.cs`, `Doodads/Terrain_Layout_0855.json`): relocated Magtheridon and his four shackle pillars from Betrayer's Citadel (`n055`) to Hellfire Citadel's NW courtyard (`240, -26152`) and updated `"Unchain the Pit Lord"` accordingly.
- **N87 — Leaving Argus** (`AbilityData/A0T5.json`, `Terrain/AreaLabels.cs`, `QuestArgusControl.cs`): fixed `"Argus Incursion"` -> `"Argus"` in teleporter tooltip; added yellow ground labels over the exit point `(22952, -29964)` and Legion Teleporter `(23072, -29344)` (hidden once summoned); added a yellow completion hint and minimap ping when `"Argus"` finishes.
- **N88 — Archimonde lands at Satyrnaar** (`Events/ArchimondeLandingEvent.cs`, `QuestSummonLegion.cs`, `Events/SatyrnaarEvent.cs`): when `"Under the Burning Sky"` completes, Archimonde and the Twisting Nether's entire non-structure army land at Satyrnaar `(-14144, 6848)` in batches of 20 every 0.25 s while buildings remain on Argus and ritual Demon Portals stay open.
- **N89 — Archimonde & Stronghold emergency recall** (`Events/ArchimondeRecallEvent.cs`, `UnitData/Uwar.json`, `UnitData/u00G.json`): added active `Emergency Recall` (`AZcc`, 240 s CD) on Archimonde and `Recall Legion` (`AZcd`, 180 s CD) on the Legion Stronghold for human Legion players, plus automatic <40% HP emergency recall (every 4 min) for bot Archimonde.
- **Brann Bronzebeard review & overhaul (Drops 0–10)** (`ShatteredLegacies/Adventurer/`, `adventurer.py`):
  - *Oath & victory* (`EndGame/Oath.cs`, `Contracts/Loyalty.cs`, `Slot/Diplomacy.cs`, `Events/TeamVictory.cs`, `Events/GreatAlliance.cs`, `Features.BrannOath`): faction-keyed contract points summed by team, manual Oath from turn 30 with 6 contracts or auto-Oath at 9 members (any team) / turn 60 / Sjonnir, real `SetTeam` + `SwornTeam` diplomacy across Liberation/SupportHero/Titan/ScourgeRaising, truce skip, excluded from 11-member victory count, Great Alliance break half-split, per-client Aid Ledger, 6-turn small-team cooldown, 100g/5-turn evil bounty (`D14`), `-testkit oath [now]`.
  - *Panel, sounds & minimap* (`World/LeaguePanel.cs`, `Contracts/LeagueDesk.cs`, `Story/Cue.cs`, `World/MapIcons.cs`, `Features.BrannPanel/Sounds/MapIcons`): full Explorers' League frame panel with `-panel` mid-game switch against the old buildings, Mount Ram/Gryphon toggle (no key events), 3-workshop revive picker while dead, throttled priority stock-sound table (`-testkit sounds`, `-brannsound`), sole minimap owner (`<= 6` closed / `<= 13` open / `0` on leave), `uhom=1` hiding 42 building/NPC dots.
  - *Contracts & Digs* (`Contracts/Foes.cs`, `MarkSet.cs`, `OpenWork/Regional/EventContracts.cs`, `Digs/Dig.cs`, `Survey.cs`, `Relics.cs`, `Features.BrannLongContracts`): simplified all 33 contracts with Touch/Quietly/Hold/Shoot modes, arrival-gated enemies/wagons/waves/holds, level-scaled foes (`Foes.cs`), Rush/Elite/Night twists, `-testkit long`, League-paid turn-1 starter contract, walkable 12-light dig rings, mounted 3 s Survey with overhead Far/Warmer/Hot/Here! & 3 s dig bar, Broken Statue always first, contract-dig preemption, 80% same-land / 3F overseas, and all 8 relic collection bonuses (including Highborne dead-hero fix).
  - *All 6 bosses* (`Bosses/BossFrame.cs`, `BossesStop2.cs`, `BossesStop3.cs`, `Features.BrannNewBosses`): 40/70/100% helper HP scaling, Q instant CD reset + 2.5 s/0-mana during open bars/forges, 3/5 pip Break Bars with 90% DR (all sources, never invulnerable), 4 s stun + 4 s Weak Point + 5 s ally stun ICD, true-shape red-orange warnings, Watcher beam blocking (`A8`), green-steam ticking chutes (`D5`), Stitches 900-line Hook & Goldshire rise-again (`D7`), plus full Sivara, Blackwater Behemoth, and Sjonnir encounters.
  - *Kit, 33 real equipment pieces, places, travel, models & Titan* (`BrannSpells.cs`, `Equipment/EquipEffects.cs`, `Gadgets.cs`, `Smith.cs`, `Workshops.cs`, `Routes.cs`, `JournalJ1/Stop2.cs`, `EndGame/ObelisksAndKey.cs`, `TitanVoltron.cs`): W/R hidden-ability swap (`AZjk`/`AZjl`), 12 classic usable proxy bag items (`IZ70..IZ7b`, excluded from death snapshot), all 33 Patch 3.0 pieces with symmetric stat/special effects & `iabi=""`, 8 Smiths + Everlook/Howling Fjord workshop forge button (`AZ5v`) + specialized shop stock + Area 52 rotation, 2 s travel camera follow + R11 Portal, 0:03/0:10/L5/B6 Journal pacing + 20 s out-of-combat hints, updated models/tints/regional skins/themed raiders, and 3 Obelisks + real 3 s Laser sweep / 5 × 60 s Mines / 10 s friendly-CP Orbital Drop on V0-L7R-0N (`Features.BrannEndGame` stays `false` until model import); fixed A1–A14 (including `FalricMarwynEvent` single-pair limit A13).

### Bot

- **Freeze log** (`AiStall.cs`): a gap outside the bot's tasks goes to the log only ("gap ..."), with a remark if the game window was not active; an orange FREEZE line on the screen only for a hang of more than 1 s measured inside a task.
- **N88 / N89 bot changes** (`AiApi.cs`, `AiPortals.cs`, `AiRecall.cs`, `spell_rules.txt`): removed the dead `SetSummonedTeleporterTarget` north-teleporter route (replaced by N88 direct landing); exposed `AiApi.RecallArmyToUnit` (`AiRecall.TriggerManual`) reusing cliff-safe flood-fill landing and 5 s warnings without forcing bot hold locks on human recalls; added `A056` (*Call the Captains*) combat summon rule and `skip` rules for `AZcc`/`AZcd`.

### Tools

- **`tools/shattered-legacies/lua_build_check.sh`** + `ai/lua_globals.py`: the real conversion to Lua without NuGet, Lua's own parser, and every variable that is read but never defined.

## 0.89.1 - Brann repaired: every contract can be offered, played and finished; bosses, insurgencies, digs, Journal and smith fixed; the "keep" list for the 3.0 items

Checked with a simulated game (all of `Adventurer/` running against a stand-in for the WC3 functions, on the real map's
walkable ground, for more than 80 turns), not in the game itself. **Still switched off** (`Rules/Features.cs`): the Hunt, the end game
with V0-L7R-0N and the Awakened Nazjatar bot. Models are unchanged (Brann = Rifleman, V0-L7R-0N = steam tank).

**What the 0.89.0 entry claimed and what was not so**: only OP-1 to OP-4 were ever offered to anybody; 16 of the 32
contracts were "stand there for 6 seconds"; DW-2, DW-3 and Journal chapter J2 could not be completed; the smith asked for
no relic and no boss core and kept the old piece; four gadgets did nothing. The numbers on the 33 Brann items of the 3.0 map
are still only text (see `TODO.md`).

### Map

- **Contract menu**: `ContractCatalogue.EligibleFor` returns everything a faction could post now; `OfferFor` picks the four cards: urgent first (help in distress, insurgency, event), then what only this faction has, then Open Work, changing every 3 turns. A contract that has no place right now costs nothing (`Prepare` before the fee). The Hourglass button is synced every turn, so late factions and changed sides get or lose it. Menus have pages ("More ..."), so nothing is cut off.
- **All 16 placeholders built** (`Contracts/OpenWorkContracts.cs`, `RegionalContracts.cs`, `EventContracts.cs`; places and channels: `MarkSet.cs`, `ContractSites.cs`, effects for the client: `ContractEffects.cs`):
  - *OP-4* the leader of a creep camp; *OP-5* letters over the sealed Thandol Span; *OP-7* read an enemy war table and get away.
  - *TH-3* three ward stones (new unit `hZjw`) burn for 150 s round the capital: buildings take 25% less damage; *TH-4* two of three strongboxes out of the lost capital to a workshop.
  - *EV-1* cauldron ledgers, *EV-2* Khadgar's seal, *EV-3* Hydraxian water, *EV-5* infected matriarchs (new unit `nZj3`), *EV-6* titan cores, *EV-7* the vents of Un'Goro: at the end Brann **chooses** what changes in the big event (a (+) choice costs 3 Favor; after 60 s the first one counts); *EV-8* closes the aqir tunnel for 4 turns.
  - *SC-1 to SC-4* for the undead Brann (only with the Hunt on).
- **Hooks for those events**: Plague (spared sites, Scholomance landing, half the control levels), Dark Portal (1-2 turns later), Demon Gates (one stays shut for 4 turns), Fireland Invasion (smaller wave, weaker Ragnaros, later march), quilboar boars (fewer or later), Uldum's constructs (+50% life, +30% damage), Un'Goro (sleep or wrath).
- **Contracts, other fixes**: TH-2 wagons that got through no longer count as destroyed, and the contract is only offered where a road exists; EV-4 ignores a convoy that was on its way before Brann took the job; a second dig no longer kills the first; rewards are paid before the contract's places are removed; DW-1 pays its 5 gold per turn, DW-3 digs up one of the four artifacts of "Secrets of Uldum", DW-6 raises control levels by 0.5 for 5 turns; distress looks at the region with the most losses that the enemy still holds.
- **Creeps that walk home (raiders, wagons, marching bosses, bombs, naga landings)**: they had a guard position and turned round. They now walk to their goal and do not sleep (`AdventurerUtil.SpawnRoamer`).
- **Insurgencies**: the Omen has three marked places; all three end it, each one weakens the boss. IN-6 lands on three coasts and marches to the nearest control point (it attacked its own landing place). At most 40 raiders alive. The boss leaves when his siege ends; a boss beaten early ends the insurgency; its contract is completed or refunded with it.
- **Bosses**: the +25% damage of an open Weak Point called itself without end; helpers are paid per unit, not per hit; stuns of allies count for the Break Bar; a dead boss can no longer vanish without its reward; Stitches' path had two graves inside a hill, and his collapse in Goldshire pays nobody; Thermaplugg's bombs explode (100 to units, 400 to buildings).
- **Speed and memory**: Brann's damage rules ran in full for every hit on the map and remembered every unit that was ever hit; now one cheap question first, and the list exists only while a Beacon stands.
- **Brann**: his damage to control points was halved twice; attacking dismounts; if the last workshop is in enemy hands he revives at the nearest open one, with normal speed; a missed boat gives the Favor back; a player who leaves in mid-air no longer leaves an invisible hero; the bot's Brann frees control points for others instead of owning them; the clock for alarms runs without Brann as well.
- **Digs and Journal**: the ping shows a search area (was: the exact spot); site types are named correctly; the trapped corridor has its flames; relics and boss cores are counted (Journal, smith) instead of filling the inventory. J1 to J4 stand in F9 (J1's quest existed on one computer only: desync risk) and can be finished: the workshop offers the dig a chapter needs, J2 has its two staff halves and the vault, J3 its own camp at Gnomeregan; the first crossing is free. A second story message in the same turn waits instead of being lost.
- **Smith and gadgets (3.0 map)**: Relic pieces need 1 relic, Titan pieces 1 boss core, and the old piece becomes the new one; spare relics sell for 40 gold (every map). Flash Powder, Gnomish Net, Lucky Compass, Purging Torch and Frostbite Rounds work; Stoneform halves damage (was: invulnerable); Battering Boots stop at walls.
- **Switched-off parts, repaired for later**: V0-L7R-0N can be boarded (Load, or "Board" in the Field Journal within 400) and keeps its cooldowns; his wreck cannot be destroyed; digging for the key takes 8 s; Illidan's death returns the item and its bonus; the Old Gods get each rank once; Soul Drain gives free skill points back; when Nazjatar shuts, everybody inside is put outside and the creeps return; the naga bot joins in the same order as other late factions. After Brann has sworn himself to a side, only that side can hire him.
- **`-testkit 30 keep`** (3.0 map, debug builds): everything bought in `-testkit 30 shop` goes on a list with ids; `keep` shows it and writes `kept_items.txt`, `keep <id>` takes one off, `keep clear` empties it (`Testing/KeepList.cs`).
- **`-testkit feature hunt | endgame | naga`**, **`-testkit titan`**, **`-testkit insurgency IN-3 | IN-6 | IN-7`** (debug builds): the switched-off parts one at a time in a running game.

### Bot

- `AiApi.WriteLogFile`: a debug command of the map can write its lines into the bot's log folder. Nothing else changed.

## 0.89.0 - Azeroth Coop: Shattered Legacies, 3.0 items & HeroBag, Brann Bronzebeard (full adventurer slot, contracts, bosses, Hunt, V0-L7R-0N, Awakened Nazjatar bot), survival fixes, slot lending

### Map

- **Rebrand to Azeroth Coop: Shattered Legacies (N109)**: updated map name, loading screen title (`Info.json`, `zhCN/Info.json`), `SlText` & Chinese translations, published file name (`AzerothCoop-ShatteredLegacies`), `-version` title, `README.md`, `AGENTS.md`, and `docs/TESTING.md`. Unofficial Warcraft Legacies attribution and `ShatteredLegacies` log folder stay unchanged.
- **`FactionSurvival.cs` name fixes**: replaced 7 mismatched faction names with `FactionName` constants (`Ebon Blade`, `Defias`, `Centaur`, `Dragonmaw`, `Nazjatar`, `The Exodar` -> `UNIT_N0BL_EXODAR_REGALIS`, `Ashtongue` / `Karabor`), added `Satyrnaar`, `Ethereals`, `Frostwolf`, `Warsong`, and skipped Brann (`Explorers' League`) and temporary `Awakened Nazjatar`. Verified bidirectionally against all 42 registered factions.
- **Temple of Atal'Hakkar (`vP31`, N107 part 1)**: changed preplaced owner in `Units/17920_-15360.json` from Neutral Passive (`27`) to Neutral Hostile (`24`) so it is attackable and capturable like the other four troll sites. Not seen in game.
- **Archaedas (`HZa2`) Shatter & Earthmeld fixes (N108)**: rebased `AZaf` (Shatter) from `AOre` Reincarnation onto passive hero base `AEev` (0% evasion) so engine reincarnation cannot double-fire; switched `ArchaedasSpells` to `EVENT_PLAYER_UNIT_DAMAGED` (final post-armor damage); adjusted Reform window to 5 s manual (`AZag` cooldown 5 s) / 15 s automatic; reworked `AZah` (Earthmeld) to 8 s invulnerable stone-walk (30% slower, walks through units via `Aeth`, cannot attack or cast, heals 30 HP/s = 240 HP total). Not seen in game.
- **Patch 3.0 items/buffs & `HeroBag` (`Warcraft.Cartographer/Variants/Patch3Data.cs`, `Rules/HeroBag.cs`)**: extended `--variant patch3` to load optional `ItemData.patch3` and `BuffData.patch3` folders (normal builds untouched); added `HeroBag` as the sole owner of `AInv`/`AIni`/`AEqu`/`ASde`/`ebua` and Patch 3.0 `Blz*` equipment extern templates behind `IsPatch3`; extended `check_json.py`, `patch3_catalog.py`, and `food_rules.py` to validate `.patch3` folders, cross-folder ID collisions, and `iusa` on equipment items. Not seen in game.
- **Feature switches (`Rules/Features.cs`)**: added runtime toggles `Brann`, `BrannHunt`, `BrannEndGame`, `BrannMapWindow`, `NazjatarBot`; with `Brann` off or P18 closed in the lobby, factions, alliances and object limits remain unchanged.
- **Brann Bronzebeard & the Explorers' League (`Adventurer/`, P18 / index 17, `Info.json` "19 Players")**: added Brann (`HZj0`, stock Rifleman placeholder until custom model import, `FoodMaximum = 10`, `HeroBag.Give`), solo team `Explorers' League`, diplomacy table (`MayHire`/`Hunts`, Ironforge ally without vision/XP, good neutral passport, evil hostile), workshop revival, Q Concussive Blunderbuss (`AZj0`), W Expedition Beacon (`AZj1` + Recall `AZj7`), E Relic Savant (`AZj2` + PvP/PvE `DamageRules`), R Awaken Titan Watcher (`AZj3` + Slam `AZj6`), D Survey (`AZj4`), F Saddle Up (`AZj5`), G Field Journal (`AZjb`), support hero mode for computer/leavers (`SupportHero` via `PlayerLeaves`), Ironforge Explorers' League quests skipped when a human plays Brann, story framework (`TextLine`, `Tell`, `Npc`, `Cast`, High Explorer Magellas N1, `brann_lines.tsv`, `LinesCore.g.cs`), `BRANN` dump section, and `-testkit brann` / `bt1`..`bt10` / `dig` / `routes` / `story`. Generated by `tools/shattered-legacies/content/adventurer.py`. Not seen in game.
- **Brann's world (`Adventurer/World/`, `Adventurer/Digs/`)**: Favor (lumber capped at 15, 10 g/turn stipend), all 13 League workshops (Ironforge, Dalaran, Booty Bay, Gadgetzan, Thorium Point, Aerie Peak, Silvermoon, Thunder Bluff, Theramore, Everlook, Boralus, Howling Fjord, Area 52), 10 paid travel routes (`R1`–`R8`, `R10`, `R11`), 31 dig sites x 6 pre-checked walkable anchors (`dig_sites.py` -> `Anchors.g.cs`), all 6 site types (Rune Path, Sleeping Guardian, Broken Statue, Two Crystals, Trapped Corridor, Haunted Camp), Survey tripod, 8 relic collections (`IZj1`..`IZj8`), Odd Jobs (Boundary Stones), and Journal Chapters J1–J4 (Springspindle Fizzlegear N2 in Gadgetzan). Not seen in game.
- **Brann contracts, weights & Control Point liberation (`Adventurer/Contracts/`, `Adventurer/Slot/Liberation.cs`)**: `ControlPointManager` capture hooks (`CaptureDamageFactor` 0.5x / 4-turn cooldown 0x; `ResolveCaptureOwner` single owner change by 5-step priority, 4 timed militia, 40g + 1 Favor), gold `Escrow` conserved across Complete/Failed/Abandoned/Void/Expired, 8-region `RegionsTable` (204 CPs), per-turn `Distress` & named aggressor (120 s post-contract hostility), anti-abuse `Locks` (15t pair / 4t region / 10t client / 10t abandon / max 2 active, max 1 regional), 20-turn `AidLedger` fee modifiers & Realm Tracker line, weighted `Loyalty` scoreboard counter (`S=1, M=2, L=3`, Ironforge DW commissions half weight), Hourglass button `(3,1)` (`AZja`, given to all good clients) & Brann Field Journal (`AZjb`) via `MenuDialog`, light-blue F9 `ContractQuest` (`Objective.cs` RGB, `QuestData.SetEnabled(false)` on finish), witness NPCs (`eZj3`), `BotClients`, sweeteners (`None`, `Open Doors`), and contracts `OP-1..7`, `DW-1..6`, `TH-1..4`, `EV-1..8` (hooked into `GreatAllianceTaxation` with lent classic Cloak of Shadows `IZja`/`AZjc` + 5%/s Beacon mule heal, `DemonGates.ShutOneGateForTurns`, `UngoroCrater.SetContractMode`, `AqirTunnel.CloseForTurns`), `IN-3/6/7`, and Scourge orders `SC-1..4`. Not seen in game.
- **Boss armor, bosses & insurgencies (`Adventurer/Bosses/`, `Adventurer/Insurgency/`)**: moved 6 non-boss units (`Ecen`, `u000`, `ZBFT`, `nglm`, `nemi`, `o01U`) from Divine to Hero armor, updated `war3mapMisc.txt` Divine (Boss) damage table (Normal/Pierce/Magic 0.50, Siege 0.40, Chaos 0.55, Hero 1.00, Spells 0.60) enforced by `check_boss_armor.py` (7 boss-like heroes + Brann bosses keep Divine); added shared `BossConfig`/`BossFrame` (Telegraphs cap 12, Break Bar 1–3 pips with 20 s non-Brann stun ICD, 4% Weak Point / +25% allies, 66%/33% phase gates, 0.1 s rotating beam cleanly stopped on end, 12 s leash, 50% heal on Brann death, credit & Brann-only cores `IZjb`–`IZjf`), bosses B1 Ironaya (`nZjn`), B2 Stitches (`nZjo`), B3 Mekgineer Thermaplugg (`nZjp` + `nZjr` walking bombs), B11a Commander Sivara (`nZjw`, drops Tidestone `IZje`), B11b Blackwater Behemoth (`nZjx`), B12 Sjonnir (`nZjy`), and staged `InsurgencyDirector` (`IN-3` Raven Hill, `IN-6` Tides of Azshara, `IN-7` Leper Revolt, local mode without Brann). Not seen in game.
- **Brann 3.0 equipment, gadgets & smith (`Adventurer/Equipment/`, `ItemData.patch3/IZ10..IZ1x.json`)**: 33 Patch 3.0 equipment items without `iusa` (7 Field, 7 Relic, 7 Titan, 7 active Trinkets, 5 Forsaken Kingdom specialty items), `Loadout` guardrails (max 3 Titan equipped, max 2 active items equipped, 10 s out-of-combat swap rule, no swaps in boss arenas, items survive death/revive, non-Brann pickup guard), `Gadgets` (classic + 3.0 Cloak of Shadows `Apiv` on up to 6 non-combat allies + active trinket/specialty effects), `Smith` workshop forge/upgrade menu with closed-workshop fallbacks, updated `BRANN` dump telemetry, and `-testkit post` / `distress` / `boss` / `army 40` / `equip` / `30 shop`. Not seen in game.
- **The Hunt (`Adventurer/Hunt/`, `Features.BrannHunt`)**: `HuntDirector` (4-turn protection, Hourglass `(3,1)` `AZji` Rumours for evil hunters), Fel Horde Soul Drain (-1 level, min 5, max 4/game, splits XP to living Fel Horde heroes <20), Old Gods Whisper (stages 1–3, C'Thun/N'Zoth Awakened ranks I–X via script stat scaling without raising `MaxHeroLevel`, `InfiniteInfluence.ExtraVessels`, 3 purification keepers `eZj5`), Illidan Thief (steals 1 non-essential item, max 3/game, +40 dmg / +600 HP cap, 5-turn drain, Black Temple break-in), Legion Impostor on P15 (`HZj4`), and Scourge 3-kill Butcher rescue in Scholomance (`eZj6`) -> Undead Brann (`BlzSetUnitSkin` to `HZj3`, keeps backpack & all items). Not seen in game.
- **End Game: Obelisks, Key, Mimiron's Tomb, V0-L7R-0N & Picking a Side (`Adventurer/EndGame/`, `Features.BrannEndGame`)**: 6 obelisks (4 good + 2 evil regions, global 10 s beam, League Scouts `eZj7`), 1 random key anchor (3-turn dig cooldown, Plan B text Map Window in Field Journal), Mimiron's Tomb `(128, 23424)` with Custodian N8 (`eZj4`, opens at Key + level 14 -> Sjonnir B12), combat titan `V0-L7R-0N` (`hZj5`, 0.25 s cargo-hold poll, Weapons Online `AZjd`, Rocket Strike `AZje`, Laser Barrage `AZjf`, Proximity Mines `AZjg`, Orbital Drop `AZjh`, `hZj6` wreck rebuild), and `PickASide` (swears Brann & Titan to highest-loyalty faction). Not seen in game.
- **Slot lending & Awakened Nazjatar bot (`Timelines/Core/SlotPool.cs`, `Adventurer/Dungeons/`, `Features.NazjatarBot`, N96)**: audited all per-slot state into `docs/DESIGN.md` 19.1; added `SlotPool.Lease` & `SlotPool.Release` (5-point post-check: 0 units, 0 CPs, null faction, null team, bot stopped) with `PlayerData.SetTeam(null)` and `FactionManager.Unregister` `[SL]` fixes and `Instance.ResetClosed` / `VoidDungeons.Close`; refactored `NazjatarFallback.GrantBaseAndArmy` & `RebuildDormantBase` so solo dormant Nazjatar (`BrannDungeons`) and 3rd-bell `NazjatarAlarmBot` share one setup, protect the Forsaken slot, yield cleanly if N'Zoth falls, and return home cleanly (verified 3 consecutive wake/home cycles headless). Debug commands `-nagawake` and `-nagahome`. Not seen in game.

## 0.88.3 - Bot builder: tight homes are searched tile by tile on all ground a building may use (Ironforge builds at Menethil Harbour)

### Map

- **`publish WarcraftLegacies --variant patch3` (test build)**: a second map file (`...-patch3.w3x`, title suffix `[3.0]`) with the game data version "Forsaken Kingdom" (`war3map.w3i` format 39, `Variants/Patch3Info.cs`; no new packages). Without the option the packed files are the same as before (compared file by file).
- **Garek Bandarion (`UZgk`, base `Ugrk`), 3.0 map only**: QWER + D (Provoke), normal skills 4 levels, ultimate 3 levels at hero level 10/15/20, normal inventory, no equipment.
- **Levi the Steadfast (`NZl1`, base `Npal`), 3.0 map only**: same scheme; range grows with the level: Righteous Fury 725/750/800/950, Consecration area 300/325/350/450, Sacred Aura 900/900/1000/1200, Cleansing Fire area 500/650/800 (cooldown 150/140/130). No faction, bot or quest uses him or Garek yet.
- **`-testkit 30` (3.0 map, debug builds)**: all 27 heroes, 29 units and 365 items of patch 3.0, six themed heroes with the new hero spells, four Explorers' League heroes with the 3.0 inventory (the fourth as in the campaign: normal inventory plus a backpack item), 38 shops. `-testkit garek` is gone (now `-testkit 30 garek`). Generated by `tools/shattered-legacies/content/patch3_catalog.py`; abilities in `mapdata/WarcraftLegacies/AbilityData.patch3`.
- **16 object ids renamed (no gameplay change)**: their file names differed from another object's only in upper/lower case, so Windows and macOS could keep only one of the two files, and the zhCN build (it matches overlay names ignoring case) could put one unit's translation on the other. Only the third letter changed, the last character stays: `hZa0`-`hZa1` -> `hZo0`-`hZo1`, `nZa0` -> `nZo0`, `oZa0`-`oZa2` -> `oZo0`-`oZo2`, `oZxi`/`oZxj` -> `oZoi`/`oZoj`, `eZa0`-`eZa1` -> `eZo0`-`eZo1`, `uZa1`-`uZa5` -> `uZo1`-`uZo5`; and `UZg1` -> `UZo6` (stock `uzg1` stays). Older changelog entries keep the old ids. New check: `tools/shattered-legacies/content/check_case_collisions.py`.
- **`AZbl` & `AZd7` empty unit-id references fixed (no gameplay change)**: set `AZbl` (Death Domain) `Nsy2` to `ncgb` (`import_24p.py`, `Nsy1 = 999` still prevents any spawn before the ward expires) and `AZd7` (Koltira's Raise Dead) `Rai4` from `"-"` to `uske` (`content_0880.py`, `Rai2 = 0` still spawns 0 of type two), unblocking `WarcraftLegacies.Map.Tests`'s `UnreachableObjectCollection`.
- **BALANCE -- food cap by difficulty (`Rules/FoodCap.cs`, N90)**: players 60 + 4 per control point; bots Warlord 60 + 3, Commander 55 + 3, Veteran 45 + 3, Soldier 35 + 2, Recruit 25 + 2, never below 40 (was 50 + 5 for everyone). The control points' tooltips and the text after the vote name it. Not seen in game.
- **BALANCE -- Demon Gates by quest (`Events/DemonGates.cs`, N93)**: the three gates of Outland wake when the Dark Portal opens and are upgraded for free by Nethergarde Keep, Deadwind Pass and Stormwind Keep's fall; no gold, no upgrade buttons, humans and bots alike. Two Hourglass researches of the Fel Horde (`RZay`, `RZ70`) change the demon every 3 minutes; living demons keep counting towards the limit. `-demongates` in debug builds. Not seen in game.
- **BALANCE -- Outland's elites 6 -> 4 (N92)**: Royal Guard, Sea Witch, Executioner, Fel Death Knight. Their damage stays.
- **Lord Marrowgar (`UZaa`, Scourge Strength Hero)**: **quest**: 300 enemy units slain, Arthas rules as the Lich King, and Dalaran, the Capital Palace and Silvermoon have fallen or their factions have fled (first version: the 300 kills alone). Classic model by LRAC (`LordMarrowgar.mdx`, credited in `docs/ASSETS.md` and `InfoQuests.cs`) with unused 24p spell icons (`BTNFreezeField`, `BTNBlueImmolationOn`, `BTNRaiderCleavingAttackPassive`, `BTNIceShardPassive`, `BTNSoulArmor`). Kit: **Bone Spike** (`AZap`, instant 360° Impale ring + dedicated 4-level stun `AZau` with shorter hero durations), **Cold Flame** (`AZaq`, instant self-centered 325-radius blue Flamestrike healing Marrowgar and burning enemies over 3 s), **Bone Splice** (`AZar`, 100% primary / 115–175% cleave to up to 4 nearby enemy land units), innate **Bone Armor** (`AZas`, Crypt Lord spikes +2 armor / 15% melee reflect), **Bone Storm** (`AZat`, `AOww` using Marrowgar's native `Attack Walk Stand Spin` animation), plus `Aamk` Attribute Bonus. Unlocked at level 5 via Scourge quest `"Distillation of the Fallen"` (`ObjectiveKillCount(300)`, `SlText` + Chinese translations) and revivable at the Altar of Darkness (`uaod`); playtest via `-testkit marrowgar` (level 10 + 8 foes).
- **Descriptive 24p asset index (`tools/shattered-legacies/content/index_24p_assets.py`, `24p_visual_notes.json`)**: generated `ShatteredLegacies/Content/24P_ASSETS.md` and `24p_assets.tsv` (675 rows) cataloging 24p's 184 new-OID classic v800 `.mdx` models (with triangle/animation counts, 17 24p-texture dependencies, and 19 probable older-version matches against `main`), 50 visually verified new-OID icons, 271 shared-unused icons (50 cryptic ones visually decoded), 126 exact SHA256 duplicates under different paths, 16 textures, 10 audio themes, and 410 colliding unit/ability duplicate-ID warnings (index only; no unused 24p assets imported).
- **24p concepts and content (`docs/24P_CONCEPTS.md`, `docs/CONTENT_24P.md`)**: what the old 24-player map has and ours does not. Checked id by id: of the 47 extra units 19 are in our map already, 9 do the job of a unit we have, 19 are new; of the 15 spells 3 are new, of the 8 mechanics 3. The Lightforged path is complete. Marks [HAVE] / [SIMILAR] / [NEW], kept true by `check_24p_concepts.py`.

### Bot

- **Cause**: nearly all buildings of this map may stand on ANY walkable ground (`upap` "Placement Prevented By" = `unwalkable`; stock WC3: `unbuildable`; 474 preplaced buildings stand on unbuildable ground). 0.88.2 removed the bot's search on such ground, so most of Menethil's island counted as full; each failed search opened an overflow anchor for 120 s, for ALL building types.
- **`NeedsBuildable` (`gen_build_data.py`, `AiBuildData.g.cs`, `SlBuildData.g.cs`)**: generated list of the few types that do need buildable ground; all others are tested for walkability only.
- **`AiBuildGrid.cs` (new)**: when the ring search (buildable ground, keeps streets free) finds nothing within 900 of the anchor, every 64-unit build tile up to 2432 around it is tested, nearest first. 800 tiles per visit, progress kept in `AiBuildState.Scans`. An unfinished search, used-up probes or a base under attack mean "wait", no longer "home is full".
- **`PassageOpen`**: a site is refused if it would cut the free ground around it in two (bridge, street, gate) or leave less than 96 units of way; also knows ordered buildings, trees and the invisible pathing blockers. Offline replay: 15 buildings within 1924 of the Mining Colony, nothing cut off.
- **Ring search**: tests the position WC3 really uses (snapped to the build grid) and stops at radius 900; `ShortWalk` (walking graph) replaces `LocalPathOpen`, whose 128-unit samples stepped over narrow water.
- **Overflow**: per footprint, only when no site exists and WC3 refused none in this visit, distances from the home instead of from the worker. Cached sites covered by the building just finished cause a new search, not an overflow.
- **Home**: the hall next to the first worker (was: that worker's position); it stays when a quest hands over another hall (The Great Forge) while the own one stands; a besieged HQ waits 90 s.
- **Bad sites**: only the failed tile (was 224 around it), 32 kept; places WC3 refuses at once are remembered for 120 s.
- **Bot income**: Soldier 62.5 -> 60%, Recruit 50 -> 40% (N90). `AiApi.DifficultyLevel`, `AiApi.SetDifficultyNote`: a map can hang its own rules on the voted difficulty.
- **Demon Gate upgrades (`AiTech.TryGateUpgrade`)**: does nothing in a map whose gates have no upgrades (ours since this version).
- **`AiStall.cs` (new)**: names a freeze. Real time between two scheduler slots (> 1 s) or in one bot task (> 0.25 s) gives an orange "FREEZE x s ..." line and a line in the pinned log, at most 12 per game. Only reported, never used for a decision (synced play).
- **Tech-gated spells of the fork**: `SlAiSpells.ReqId/ReqLvl` were generated in 0.88.2 but `AiApi.AddSpellData` dropped them; `AZfa` (`RZf5` lv2) and `AZxc` (`RZx2`) are no longer ordered before their research.

## 0.88.2 - Bug fixes: Trolls start & Loa Shrine, worker lumber removal, Satyrnaar conquest & upgrades, Hourglass attack/layout, CP anti-air, fallback starting CPs, Legion Book ritual & bot builder fixes

### Map

- **Trolls start, Loa Shrine, regional tribe training & tech fixes**:
  - **Start cleanup (`TrollStart.cs`)**: kept prebuilt level-1 Vol'jin, removed the 3 starting fighting units (Headhunters), and moved Zalazane's camp to `(-7744, -6528)` (`>1150` units south of Echo Isles start, outside minute-0 aggro range).
  - **Pact of the Lynx icon (`content_0882.py`, `TrollLoaPacts.cs`)**: replaced missing `BTNTiger.blp` (green icon) with verified `BTNProwl.blp` (`IconName = "Prowl"`) across `AZdt`, `AZp3`, `RZbi`, and the GUI Power.
  - **Spirit Spire (`oZx6`) & Dinosaur Pen (`oZx7`) impossible techs fixed (`content_0882.py`)**: updated `R070` (Haruspex Training) and `R071` (Hex Doctor Training) Lv2 `greq` from `o03Z` -> `oZx2`; cleared impossible Orc reqs on `Rowd` (`osld` -> `""`, Lv2 `oZx2`, button `(2,2)` hotkey `C`), `RZ05` Airborne Toxins (`obea` -> `""`, button `(1,2)` hotkey `X`), and `Rovs` Envenomed Spears (`obea` -> `""`).
  - **Bonus tribe units dmg/armor upgrades (`content_0882.py`)**: added `Rhme,Rhar` (`upgr`) to all 8 tribe units (`oZxm..oZxt`), 4 tribe demi-heroes (`oZxu..oZxx`), Bwonsamdi Spirit (`oZxy`), Hex Doctor (`oZxf`), and Haruspex (`oZxg`).
  - **Regional monuments + buildable `Loa Shrine` (`oZa2`) + quest-completed tech gates (`content_0882.py`, `TrollTribes.cs`, `ZandalariFaction.cs`, `ZandalariObjectInfo.cs`)**: added 4 quest-completed techs (`RZbo..RZbr` for Amani, Drakkari, Sandfury, Gurubashi) gating `oZxm..oZxx` so other factions see them locked; added each tribe's units + demi-hero to its grand preplaced monument (`o00Q` Shrine of Ula-Tek, `o00N` Gundrak, `o00K` Grand Pyramid of Zul'Farrak, `o018` Shrine of Zul'Gurub), added the 4 demi-heroes to `oZx3` (Altar of the Loa), and repurposed **`Loa Shrine` (`oZa2`)** as the buildable tribal barracks in Troll Gatherer `oZxd`'s free build slot `(3,1)` training all 8 tribe units once unlocked (preplaced `o04X` at Zul'Farrak converts to `oZa2`).
  - **Troll Elite Choice (`EliteChoices.cs`, `ZandalariFaction.cs`, `gen_hourglass.py`)**: both Boneseers (`oZxh`) and Direhorns (`eZx0`) now remain trainable at cap **6** from the start; picking one raises its cap from **6 -> 10** without removing the other. Fixed `QuestCouncilOfTheLoa` to check the researched elite upgrade (`EliteZandalariA`/`B`) instead of `GetObjectLimit > 0`.
- **Worker lumber harvesting removed (`content_0882.py`)**: stripped lumber-harvest abilities (`Arlm`, `Ahar`/`ANha`/`Ahr3` clones, `Awha`), tree targeting, and lumber/tree tooltips from all non-lumber workers (`oZxd` Troll Gatherer, `oZke` Kezan Builder, `nZk1` Shredder, `oZmb` Dragonmaw Peon, `oZwe` Twilight Cultist, `uZf1` Forsaken Acolyte, `nZbe` Mur'gul Slave, `nZa1` Corrupted Wisp, `n0B5` Scavenger; Furbolg Timbermaw Wisp `nZy3` keeps `Awha`).
- **Hourglass of Fate (`nZh0`) attack removal & bottom-to-top layout (`gen_hourglass.py`, `content_0882.py`)**:
  - Changed `nZh0` `utyp` from `"ancient,sapper"` to `"mechanical"` and removed leftover CP attack fields so `ControlPointMapMigration` no longer overwrites `uaen = 1` on build (eliminating the `0 - 0` attack damage and Attack/Stop buttons).
  - Reordered Hourglass buttons from bottom row (`y = 2`) up to middle row (`y = 1`): primary Turning Points at `(0,2)`, secondary Turning Points / `Leave the Great Alliance` (`RZa1`) / `Launch the Flying Citadels` (`RZas`) / `Hyjal Coalition` (`RZau`) / `Portal to Orgrimmar` (`RZy6`) at `(1,2)`, Elite Choices A/B at `(2,2)/(3,2)` (Orc `RZx8` at `(2,2)`), and `Pact of Theramore` / Temptations / Accords on row 1 (`y = 1`).
- **Control Point Towers attack air (`content_0882.py`)**: added `air` to `ua1g` on all 20 Control Point Defender unit types and to `atar` on all 10 exclusive CP Defender Multishot (`Aroc`) abilities.
- **Great Alliance truce +10 min (`GreatAlliance.cs`, `gen_hourglass.py`, `docs/FEATURES.md`)**: extended `LongTruce` `15 -> 25 min` (`1500 s`) and `ShortTruce` `10 -> 20 min` (`1200 s`).
- **Fallback starting-CP rule, Skywall & Satyrnaar fixes**:
  - **Skywall (`SkywallFallback.cs`, `QuestVortexPinnacle.cs` `[SL]`, `QuestThroneWind.cs` `[SL]`)**: clears Neutral Hostile Uldum Titan Guards (`nZu9`/`nZua`) around `nVXP` and `nTFW` before rescuing Vortex Pinnacle and force-claiming `n0BK`, `nVXP`, and `nTFW` (so the Titan Guards no longer kill and recapture `nVXP`/`nTFW` right after spawn); excluded `nVXP`/`nTFW` from both quests' `PrepareUnitsForRescue`.
  - **Satyrnaar conquest & upgrades (`SatyrFallback.cs`, `content_0882.py`)**: resolved `overlord` before `LeaveBehind`/`StartCps` and force-claimed Felwood CP (`n07C`) before `Conquest.Register` so Satyrnaar gets its starting CP and `Conquest.Check()` no longer flips Satyrnaar back to Druids' Night Elf team on the next 2 s tick. Added `Rhme,Rhar` to all Satyrnaar combat units (`nZs0..nZs4`, `nZa2`, `nZq0`; `Rhme` on `eZa5`), moved `ures = "Rhme,Rhar"` off colliding `eZa4` onto `eZa0..eZa2` (Corrupted Tree of Life/Ages/Eternity, shifting `nZa1` to `(1,0)`), and placed `nZa2` at `(2,1)`.
  - **Theramore, Forsaken & Ashtongue starting CPs**: `DalaranFallback.cs` and `QuestTheramore.cs` `[SL]` now force-claim `Theramore Isle` (`nZh8`); `ForsakenBetrayal.cs` clears nearby wolves and claims `Howling Fjord` (`n02J`); `IllidariFallback.cs` resolves `master` first and claims `Black Temple` (`n00I`) before `Conquest.Register`.
- **Burning Legion team Book of Medivh (`DalaranFaction.cs` `[SL]`, `GilneasFaction.cs` `[SL]`)**: extended `QuestBookOfMedivh` level-12 bypass to all factions whose `TraditionalTeam == TeamSetup.Legion` (Legion, Scourge, and Forsaken).
- **Orc build menu cleanup (`content_0882.py`)**: removed duplicate `obea` from `opeo.ubui` (fixing 12-entry overflow on the 11-slot Orc build menu) and moved `o05G` (Siege Workshop) to `(3,1)` to clear its `(1,1)` collision with `osld`.

### Bot

- **Burning Legion team Book of Medivh ritual (`AiRitual.cs`, `AiConfig.cs`, `AiHeroVisits.cs`)**: replaced hardcoded `"Legion" || "Scourge"` checks with `p.GetPlayerData().Team == TeamSetup.Legion` so Forsaken (while on the Burning Legion team) and any other Burning Legion team bot retrieve the Book of Medivh and channel the summoning ritual.
- **Bot builder fixes for Orcish Horde, Ironforge & Dalaran (`AiBuilder.cs`, `AiBuildSites.cs`)**:
  - **`FallbackAnchor` & `HomeAnchor`**: prioritize own CPs (`<= 5500` walk) and owned Capitals before allied CPs (`<= 3500` walk fallback / `<= 4000` home), stopping Ironforge from sending Masons 13,500 units south through creeps to Stormwind's Westfall.
  - **Site search & cache**: scan concentric rings sequentially outward (`ring 0..11`) instead of jumping randomly to `r = 2300`; check a denser 5x5 buildable+walkable footprint; drop the unbuildable `standard = false` fallback; add `LocalPathOpen` (line-of-walk + walking-graph guard) so workers are never ordered across closed walls/gates like Greymane Wall; check `Safe` for `radius > 450`; remember up to 12 failed build coordinates for 60 s, purge cached sites on `worker idle before construction`, skip active project overlaps when reusing cached sites, and lower idle-before-construction building cooldown to 10 s so Orcs reliably build their Altar of Storms.
- **Tech-gated bot spells (`gen_spells.py`, `AiSpells.cs`)**: emitted `ReqId`/`ReqLvl` (`areq`/`arqa`) into `AiSpellData`/`SlAiSpells` and checked player tech level in `AiSpells.Ready()`, stopping bots from repeatedly spamming and refusing tech-locked unit spells (`Summon Minion` `YBMM` needing `R027` lv2, `Summon Bear` `YBSB` needing `Redc` lv2) before Master Training is researched.
- Regenerated `AiData.g.cs`, `SlAiData.g.cs`, `AiBuildData.g.cs`, `SlBuildData.g.cs`, `AiSpells.g.cs`, `SlAiSpells.g.cs`, `AiAutocast.g.cs`, `AiUpgradeReqs.g.cs`, `HourglassData.g.cs`, `Objects0882.g.cs`, and `Content/`.

## 0.88.1 - Playtest fixes & reworks: Wailing Caverns expansion, Hourglass Loa Pacts + Powers UI, Fallback exceptions, Realm Trackers, World Chronicle, Recall & `-heroes`

### Map

- **Wailing Caverns expansion, visuals & Orc opening quest**:
  - Halved left Aqir Tunnel crater (`nZvu` `usca` `2.2 -> 1.1`) and Wailing Caverns entrance cave (`nZu2` `usca` `1.0 -> 0.5`).
  - Expanded Wailing Caverns (`layout_0881.py`, `void_dungeons.py`, `dungeon_content.py`, `VoidDungeons.cs`) into an L-shaped subterranean cavern growing north between Deadmines and Shadowforge City (all 14 connectivity/isolation checks passed), spreading the 3 CPs far apart (`nZu4` Cavern of Mists `-22272,17408`, `nZu5` Crag of the Everliving `-22656,22912`, `nZu6` Naralex's Sanctum `-20224,18560`), adding 2 roaming cavern packs, and replacing accidental invisible `Ytlc` blockers with 109 lush visible oasis/cave props (giant underground blue mushrooms, green waterfalls, lily pads, cattails, flower fields, stalagmites, mist, glow, oasis trees).
  - Wailing Caverns now starts sealed until Orcish Horde completes **`"The Deviate Blight"`** (`WailingCavernsEvent.cs`: secure Northern Barrens `n01T` + clear a small Druids of the Fang vanguard `nZud`/`nZue` outside the Durotar cave, +150 g), with an automatic Turn-15 / Orc-fall safety valve.
- **Hive'Regal & Hive'Zora**: dressed both southern Silithus dunes with 29 Silithid hive obelisks/columns/eggs/spires (`layout_0881.py`), added Neutral Hostile Silithid swarm guard camps + brood-queen mini-bosses (`nZub` Regal Broodmother, `nZuc` Zora Hive Queen), and added Ahn'Qiraj quest **`"The Southern Hives"`** (`Events/SouthernHivesQuest.cs`: hold both -> +300 g + Silithid brood reinforcements at both hives).
- **Uldum Titan Constructs & Veil of Uldum**:
  - Dedicated 2x-stronger Uldum guards (`nZu9` Titan Colossus 5,000 HP / 105 base dmg / `ACmi,ACtc`; `nZua` Uldum Battle Golem 1,400 HP / 44 base dmg / `ACmi`) replace only the 8 guards in `Units/Uldum_TitanGuards.json` (leaving Ahn'Qiraj's `nsgg`/`narg` untouched).
  - Fixed `UldumVeil.cs`: `ConstructsBroken()` now checks `Alignment.IsOldGods(p)` (full Old Gods team) instead of only `AhnqirajFaction`, so Black Empire / Twilight's Hammer / Old Gods capturing Throne of the Four Winds & Vortex Pinnacle properly lifts the Veil of Uldum.
- **Map & placement polish**:
  - Replaced preplaced Scourge Boneyard at `(-3360, 22112)` (`Units/-3072_22016.json` CN `1600`) with a Spirit Tower (`uzg1`).
  - Moved Sulfuron Spire CP (`nZu3`) and its fire guard camp to the left (west) of `swSS` at `(-11648, 4736)`.
  - Halved Timbermaw Hold cave (`nZvs` `usca` `1.3 -> 0.65`) and tucked it north against Mount Hyjal's northern slope at `(-11136, 11220)` (walkable exit/approach `(-11136, 10944)`).
  - Made Southern Ashenvale CP (`n08U`, `Units/-10240_2048.json` CN `2307`) Neutral Hostile (`OwnerId = 24`, attackable from minute 0); updated `QuestBreakBloodPact.cs` (`[SL]`) so Mannoroth's duel, `"Fell the Ashenvale Line"`, and bonus claim/+150 g keep working cleanly.
- **Troll Loa Pacts, GUI Powers & Elite Choice overhaul**:
  - Moved Loa Pact switching off Great Hall (`oZx0..oZx2` `ures` cleared) onto the Troll Hourglass via Spellbook **`AZpx`** (`Loa Pacts`, slot `(1, 2)`) with 8 instant Channel abilities (`AZp0..AZp7`), **5-minute shared cooldown**, dynamic live tooltips (`[ACTIVE]` / `[READY]` / `[LOCKED - reason]` / `[Wait Xm Ys]`), and bot support.
  - Active Loa Pacts now appear as **`Power`s** on the GUI **"Powers"** button (`LoaPactPower`).
  - Replaced hidden item bases and ringed auras with ring-free custom buffs (`BZp0..BZp7`, `ftat = ""`) and row-2 command-card icons at `(1, 1)` / `(2, 1)` (between Patrol and Hero Abilities — never bottom-left!). Fixed **Pact of the Sandfury** (`AZdv` -> ring-free `ACav` + `BZp5`, giving real +2 armor on every unit including Vol'jin).
  - Renamed `"The Soulflayer's Prison"` -> **`"The Gurubashi"`** (removing the misleading Hakkar implication) and fixed the **Troll Elite Choice** bug: Direhorn (`eZx0`) now requires `oZx2` (Fortress, matching Boneseers) instead of `RZx0` (all 4 cities), tooltip fixed to `"Can only train 6."`, and `"Council of the Loa"` adds `+2` cap to the chosen elite unit.
- **Fallback conquest exceptions & fixes**:
  - Fixed **`"(null)"`** appearing after Satyrnaar and 6 other fallback announcements (`TimelineSystem.cs` & `ForsakenBetrayal.cs` now guard `!string.IsNullOrEmpty(def.Announcement)`).
  - **Dalaran -> Theramore**: fixed the 0–2 s race with `FactionSurvival` (synchronous `TheramoreJaina.RegisterNow` + `seatCpHint = DungeonObjects.TheramoreIsle`) so Dalaran no longer joins Dalaran's destroyer; renamed `"Dalaran"` -> **`"Theramore"`** on Dalaran's fall (with `AiApi.AliasFaction("Theramore", "Dalaran")` and type-safe `DalaranFaction` checks); added mutually exclusive **`"Pact of Theramore"`** (`RZaw`/`RZax`, join good Orcs) alongside **`"Hyjal Coalition"`** (`RZau`/`RZav`, join good Druids) so Theramore never joins two teams and Horde + Night Elves never merge.
  - **Scarlet Crusade**: fixed hover text staying `"Lordaeron"` (`QuestScarletCrusade.cs` `[SL]` captures `slotPlayer` before assigning `Faction`, plus `SwapFaction.NameSlot` in `ScarletFallback`); kept first Scarlet fallback free (`keepTeam: true`, seat forced before Conquest snapshot) and added `PeakCps` reset + 3-minute swap grace in `TemptationManager` so D22 `"Balnazzar's Mask"` never flips Scarlet on tick 1.
  - **Sunfury**: always starts on **Outland (`TeamSetup.Outland`)** instead of Silvermoon's destroyer (`QuelthalasFallback.cs`) and blocks instant `"Form the Horde"` joining while any unconquered Illidari/Fel Horde ally stands on Outland or within 10 min of arrival (`DiplomaticAccords.cs`).
- **Forsaken Val'kyr & Satyrnaar rebuilding**:
  - Gated Forsaken **Val'kyr** (`uZfb`) behind **`RZf0,hZf2`** (Free Will + Haunted Castle, tooltip `"Can only train 6."`) and **Royal Sepulcrum** (`uZf8`) behind **`RZf0`** (Free Will).
  - Added Corrupted Wisp (`nZa1`) to invulnerable `oZs0` (`Satyrnaar`), cleared broken `ureq = edob` on `eZa5` (Corrupted Ancient Protector), fixed `eZa3` `urac = nightelf`, emitted `12x12TreeOfLife` half-width `192` in `gen_build_data.py`, and let `AiBuilder`/`AiProduction` yield `oZs0` when Satyrnaar has 0 workers.
- **Collapsible `Realm Trackers` UI & F9 `World Chronicle` / Announcer**:
  - Added `Rules/TrackerDropdown.cs` (collapsible native `BlzFrame` `"Realm Trackers"` dropdown beside the scoreboard, per-client toggle with zero desync) holding Imperial Tax, Bilgewater oil/trade/goal, and Satyrnaar corrupted trees — keeping `FactionMultiboard` clean and flicker-free.
  - Added `Timelines/Core/Announcer.cs`: optional F9 **`"World Chronicle"`** quest archiving full lore (newest first, `[Turn N]` headers), 3-second paced screen queue (11 s duration, respects `-questtext off` locally), eliminated all 4 duplicate fallback announcements, scoped individual Tax mule deaths to involved teams, and documented **`-questtext off`** prominently in both F9 `"Commands"` (`QuestText.cs` `[SL]`) and F9 Guide (`SlText.cs` / `InfoQuests.cs`).

### Bot

- **Shadowforge City portal route fixed**: added `AiApi.SetPortalApproach(Shadowforge.Entrance, 11400f, -9336f)` in `VoidDungeons.cs` (so `AiRouteLive.AddPortalEdgeCost` no longer drops `h01O`'s solid `8x8Round.tga` center as unwalkable) + `node @11400,-9336` in `route_exceptions.txt`.
- **Emergency Recall buff (`AiRecall.cs`)**: raised `MaxOwn` `24 -> 48` (`MaxAllies = 24`), removed the `IsAttacking` filter on allied bot units so allies send help even while fighting, and scoped recall chat notices to the defending team + attacking enemies near the HQ.
- **Compact `-heroes` command (`AiDebug.cs`)**: default `-heroes` clears local chat, scans ALL bot heroes (including fork heroes), uses short proper names, and packs 2 bots per line (`<= 10` lines, fitting on screen with no 60-ping flood); added `-heroes <pid|name>` and `-heroes stuck` for detailed view + 30 s tags/pings.
- **Worker-trainer queue yield (`AiBuilder.cs` / `AiProduction.cs`)**: non-TownHall structures that train a faction's worker (`NeedsWorkerQueue`) now yield queue priority when the bot has 0 workers.
- Regenerated `AiRoutes.g.cs`, `AiLanes.g.cs`, `AiData.g.cs`, `SlAiData.g.cs`, `AiBuildData.g.cs`, `SlBuildData.g.cs`, `AiSpells.g.cs`, `SlAiSpells.g.cs`, `AiAutocast.g.cs`, `AiUpgradeReqs.g.cs`, `war3mapMap.blp`, and `Content/`.

## 0.88.0 - Universal conquest, faction reworks (Scourge, Trolls, Bilgewater, Dalaran, Kul Tiras), Wailing Caverns, JPEG minimap & polish

### Map

- **Universal conquest & no-wipeout rules (Item A)**: added `Timelines/Core/FactionSurvival.cs` (seat CP registry for all 18 start factions and fallbacks) and upgraded `LastConqueror.cs` (`ResolveMaster`, enemy-only breaker tracking across HQs, town halls, and seat CPs) and `Conquest.cs` (seat dedupe, foreign-team-only `WaitForCapture` release). Standing factions without an unused fallback become their seat conqueror's vassal when their last seat falls; full fallbacks start on the enemy breaker's team (never a holder on their own old team); any faction with 0 town halls and 0 CPs for 60 s (after 2 min) gets its fallback early (fixing Orcs before Orgrimmar and Kul Tiras before Boralus) or rallies a small refugee camp at its seat (180 s cooldown).
- **Scourge rework**:
  - Lich King Arthas's permanent death no longer ends the Scourge -- a lore announcement passes command to Kel'Thuzad, and the Helm of Domination relocates to the foot of the Frozen Throne `(-3136, 20480)`.
  - Ebon Blade fallback (`ObjectiveIcecrownConquered`) triggers strictly when Icecrown Citadel CP (`n04R`) is conquered by an enemy, joining that conqueror and replacing Scourge Acherus/demi-heroes cleanly with full Ebon Blade heroes (`uZe0`, `UZe1`–`UZe4`).
  - Reworked `ScourgeEbonBladeQuest.cs` + `content_0880.py`: `"The Lich King's Knights"` now requires `"The Ascension"` completed (or, if Arthas is permanently dead, Black Citadel `unp2` + Icecrown Citadel + Turn 20) and raises Scourge Acherus (`uZa1`) + Frost DK demi-hero **Thassarian** (`uZa2`, limit 1, fixing the unlimited DK spam bug). Three war-deed quests unlock non-hero DK demi-heroes (1,900–2,200 HP, hero armor, 3 fixed unit abilities, limit 1 each): **Koltira Deathweaver** (`uZa3`, Tyr's Hand), **Thoras Trollbane** (`uZa4`, Stromgarde), and **Nazgrim** (`uZa5`, Orgrimmar or Warchief slain).
- **Trolls rework**:
  - Moved P9 start (`layout_0880.py` + `TrollStart.cs`) back to the **Echo Isles** `(-7424, -5376)` + Sen'jin Village owning Echo Isles CP (`n02V`) from minute 0 (eliminating the early Orc rush).
  - **Troll hero quest progression**: **Vol'jin** (`Orkn`) now starts at **level 1** (`StartingXp = 0`); every other Troll hero starts locked (`limit = 0`, no free spawns in `TrollStart` or `ZandalariFallback`) and unlocks strictly at the Altar of the Loa as a quest reward -- **Rokhan** (`MD25`) from Zalazane's Fall in `"Rebuild the Echo Isles"`, **King Rastakhan** (`OZxi`) from `"The Zandalari Envoy"`, **Zul** (`OZxj`, `ureq = RZbn`) from the new **`"Visions of the Dark Prophet"`** quest (`"The Zandalari Envoy"` + any 2 of the 4 ancient troll cities; also unlocked if D20 exiles Vol'jin), and **Hakkar** (`UZa5`) from the D20 ritual.
  - Replaced `"Free the Echo Isles"` with the 3-part **`"Rebuild the Echo Isles"`** quest with immediate per-part rewards: Bloodtalon Shore raptors -> unlocks Raptor Riders (`hZx1`, `ureq` cleared), Spitescale Cove naga -> CP (`nZvx`, +150 g), Zalazane's Fall (`oZxz` boss) -> Sen'jin huts/shrines awaken and Rokhan unlocks at the Altar of the Loa.
  - Added `TrollTribes.cs`: conquering Zul'Aman, Zul'Drak, Zul'Farrak, or Zul'Gurub places an unbuildable regional barracks (`oZxi`–`oZxl`) training 2 exclusive stock-model tribe units (`oZxm`–`oZxt`) + 1 tribe demi-hero (limit 1: **Zul'jin** `oZxu`, **Drakuru** `oZxv`, **Ukorz Sandscalp** `oZxw`, **Jin'do the Hexxer** `oZxx`).
  - Added `TrollLoaPacts.cs` (`RZbf`–`RZbm`, `AZdq`–`AZdw`, `oZxy`): 8 switchable Loa Pacts at the Great Hall (`oZx0`–`oZx2`), tuned to ~5%–10% bonuses (Darkspear Gonk +8% MS/+5% AS; Amani Bear +2 HP/s, Eagle +10% AS, Lynx 10% 1.5x crit; Drakkari -10% slow; Sandfury +2 armor; Gurubashi Hakkar 8% lifesteal; Zandalari Bwonsamdi 30% death spirit for 8 s).
  - Replaced `"The Empire Reborn"` with **`"Council of the Loa"`** (all 4 cities held simultaneously, `RZx0` renamed to match): allows 2 simultaneous Loa Pacts, unlocks Direhorns, and renames `"Darkspear Tribe"` -> **`"Zandalari Empire"`** (stays `"Darkspear Tribe"` until all 4 tribes are united).
- **Bilgewater Cartel rework**: starts immediately on **Kezan** with its full island base (Trading Center, Oil Supply, docks, Altar, Oil Refinery, Gazlowe/Gallywix, builders) and no mainland refinery, starting on whoever broke the Orcs and tied thereafter to Kezan CP (`n04Z`). Replaced `QuestClaimKezan` with **`"Return to Ratchet"`** (`QuestReturnToRatchet.cs`): capturing Ratchet (`n0A6`) builds the Ratchet Trading Post (`oZa1`) at `(-10048, -4288)` where Oil Tankers can also sell oil directly for gold (`KezanEnterpriseTrade.cs`).
- **Dalaran soft fallback & `"Hyjal Coalition"`**: Theramore remains a soft fallback (changes team only on first enemy capture of Jaina's Sanctum `h010`); added Hourglass decision **`"Hyjal Coalition"`** (`RZau`/`RZav`, button `(1, 0)` in `gen_hourglass.py` + `DalaranFallback.cs`) letting unconquered Theramore Dalaran leave North/Great Alliance and join the Druids' team (if still alive) with a Battle of Mount Hyjal lore announcement.
- **Forsaken Free Will when Scourge is strong**: `QuestForsakenFreeWill.cs` + `ObjectiveFactionState.ControlPointsBelowOrSelfAtLeast` now accept either Scourge `< 10` CPs or Forsaken `>= 10` CPs, keeping a conquerable seat (`n02J`) after breaking free until Undercity opens.
- **Wailing Caverns void dungeon + Orc quest**: `layout_0880.py`, `void_dungeons.py`, `dungeon_content.py`, `VoidDungeons.cs`, `AreaLabels.cs`, and `Events/WailingCavernsEvent.cs` turn the Durotar cave (`D02O` CN 15757 + `D04M` CN 3958 removed, replaced by open-from-start waygate `nZu2`) into the entrance to a sculpted 3-CP subterranean oasis dungeon above Timbermaw Hold (`nZu4` Cavern of Mists 10g, `nZu5` Crag of the Everliving 15g, `nZu6` Naralex's Sanctum 15g; landmass `'L'`) with boss **Mutanus the Devourer** (`nZu7`, drops `IZa4` Fang of the Dreamer), sleeping **Naralex** (`nZu8`), and Orcish Horde quest **`"Nightmare in the Caverns"`**.
- **Kul Tiras & Highbank (Item F)**: `Factions/Kultiras/Quests/QuestHighBank.cs` (`[SL]`) replaces Booty Bay + Katherine requirements with `ObjectiveControlPoint(UNIT_N00M_HIGHBANK, 0)` (Kul Tiras or ally), excludes `n00M` from `PrepareUnitsForRescue`, and makes `n00M` Neutral Aggressive and vulnerable from start.
- **Tel'Abim & Alcaz Isle (Item H)**: `layout_0880.py` deepens the shallow ford `TELABIM_FORDS[0]` into deep ocean so players need ships (South Seas Tel'Abim + Kezan + Zandalar become landmass `'I'` in `AiGeography.cs`).
- **Full-colour JPEG minimap (Item I)**: upgraded `tools/shattered-legacies/terrain/gen_minimap.py` to generate 256x256 BLP1 JPEG (`comp=0`, raw 4-channel BGRA, verified round-trip MAE 1.85/255) with NW directional hill shading, cliff edges, and tree-doodad forest canopy tinting.
- **Item J polish & code-review fixes**:
  - **Archimonde level 12 on summon**: `EventsSetup.cs` sets `AllLegends.Legion.Archimonde.StartingXp = 15400` and hooks `ChangedOwner` to raise Archimonde to level 12 when summoned (human, bot, or test command; zero WL edits).
  - Aqir Tunnel west crater (`nZvu`) shrunk `usca` `4.2 -> 2.2`.
  - Iso'rath (`UZa9`) renamed `"Maw of Madness"` -> `"Iso'rath"`, attack cooldown `2.4 -> 4.5 s`, base damage `115 -> 55` (~75% total level-10 attack damage).
  - Sulfuron Spire gets CP `nZu3` (15g at `-10752, 4480`), fire guard camp, and west canyon route node `@-12544,4480`.
  - Satyrnaar (`SatyrnaarEvent.cs` / `SatyrConfig.cs`) spawns and rallies units in verified open glade `(-14144, 6848)` with trained-unit safety nudge; scoreboard name shortened to **`"Satyrnaar"`**.
  - Evil-conquered Scarlet Crusade display name changes to **`"Corrupted Crusade"`** (`ScarletFallback.cs`, `ScourgeFlyingCitadels.cs` uses `TryGetFactionByType<ScarletCrusadeFaction>`).
  - Fixed **Two Maievs** (`ChainedIllidanEvent.AwardMaiev` zeroes `Ewrd` limit), **Two Deathwings** (`AvatarOfSargerasEvent.TrySpawnNeutralDeathwing` cancels `DeepholmEvent` and marks `QuestHourOfTwilight.DeathwingSummoned`), **Scarab Wall** comment/code mismatch (`ScarabWallBotGoal` checks `Turn >= 2 || TitanJailorsComplete`), **Avatar quest** backup direct-death triggers on `Cthun` & `Nzoth`, and **"still paused" counter** (`RectangleExtensions.RescuePauseDepth` & `DoublePrepareBlockedCount` catching `BlzPauseUnitEx` counting pauses).

### Bot

- **Autopilot `-nohourglass` flag**: `AiAutopilot.cs`, `AiState.cs`, `AiSystem.cs`, `AiTech.cs`, `AiUpgrades.cs`, `AiApi.ControlsHourglass`, and `AiDump.cs` add `-nohourglass` combinable with `-noheroes` in any order (`-autopilot -noheroes -nohourglass`), stopping bots from researching WL or fork Hourglass fallbacks, elite choices, accords, alliance votes, temptations, or flying citadels.
- **Scourge bot Ascension timing**: bumped forced `"The Ascension"` in `AiConfig.cs` from `2400f` (40 min) to **`3000f`** (50 min).
- **Alcaz Isle <-> Tel'Abim ferry & landmass updates**: added `PortalLink(-5632, -7296, -4352, -9856)` in `AiConfig.cs`, updated `AiGeography.cs` (`'I'` South Seas, `'L'` Wailing Caverns), and regenerated `AiLanes.g.cs`, `AiRoutes.g.cs`, `VoidPushOutData.g.cs`, `SlAiData.g.cs`, `SlBuildData.g.cs`, `AiSpells.g.cs`, `SlAiSpells.g.cs`, `AiAutocast.g.cs`, and `AiUpgradeReqs.g.cs`.
- **`AiApi.AliasFaction`**: mirrors bot tables (heroes, HQs, upgrades, budget, hero-only flag) for renamed display names (`"Corrupted Crusade"` -> `"Scarlet Crusade"`, `"Zandalari Empire"` -> `"Darkspear Tribe"`) without fork strings in `Ai/`.
- **Deterministic route graph**: wrapped all 6 unsorted `glob.glob(...)` calls in `tools/shattered-legacies/ai/gen_routes.py` with `sorted(...)` (verified byte-identical across repeated runs).

## 0.87.1 - Fork display text: no semicolons (Stage 6)

### Map

- **No semicolons in fork display text (N51, default: fork scope only)**: updated tooltip templates in `gen_hourglass.py` (regenerated `RZa1`, `RZa7`, `RZa9`, `RZab`, `RZd4`, `RZdC`) and in the fork content generators (`ashtongue_objects.py`, `content_0812.py`, `content_0830.py`, `content_0831.py`, `content_0840.py`, `content_088.py`, `ebon_blade.py`, `kezan_objects.py`, `minor_factions.py`, `timelines_084.py`); added idempotent `content_0871.py` to rewrite the remaining 69 fork `?Z[a-z]?` JSON tooltips (old content-script outputs and 24p-imported abilities/buffs, without re-running old content scripts alone per `LESSONS` rule 22); rewrote all 20 semicolon-bearing strings across 15 C# files in `ShatteredLegacies/` into short sentences; audited all `.zhCN` overlays (0 fork semicolons).
- **Gating semicolon check**: `tools/shattered-legacies/content/check_semicolons.py` (`--fork-only` default, also scanning `DestructableData.zhCN` and `zhCN/`) now exits `1` on findings and is added to `AGENTS.md` checks (`0 JSON + 0 C# = 0` findings).

## 0.87.0 - Heroes and big features: Illidan/Maiev race, Flying Citadels, Avatar of Sargeras, Archaedas, Iso'rath (Stage 5)

### Map

- **Chained Illidan race (N19, default)**: `Events/ChainedIllidanEvent.cs` + `content_0870.py` run a 10 s uncontested 300-range race at `(7116, -30624)` once the Black Temple falls (contested = paused). Sentinels winning transforms Maiev into Half-Demon Avatar of Vengeance (`EZa0`, `SpiritOfVengeance` model, Chaos attack, keeps levels/skills/items, `VengeanceTrait` registered, revivable at `e00R`); Druids winning grants Purged Illidan (`EZa1`, `HeroDemonHunter` model, `AZaj` Penance ultimate replacing Metamorphosis, revivable at `eate`). Bot guide goals steer Sentinels and Druids to the race.
- **Scourge Flying Citadels (N20)**: `gen_hourglass.py` adds Scourge-only Hourglass research `RZas`/`RZat` (button `(2, 0)`, hidden for non-Scourge in `EliteChoices.cs`), unlocked when both Dalaran and Lordaeron have used their fallbacks. `Events/ScourgeFlyingCitadels.cs` spawns shared immobile airborne `uZa0` necropolises (`umvs = 0`, `AZa6` Summon Zombies) 8 minutes apart with a countdown dialog: Naxxramas over Duskwood `(11400, -16504)`, Naxxanar over Loch Modan `(15432, -6648)`, and Kolramas over Drustvar `(2056, -8888)`.
- **Avatar of Sargeras (N30, Option A default)**: `content_0870.py` adds amphibious `UZa7` (`DoomGuard` 6.0x scale, `ucol = 32`, dark tint) with three 3-level ultimates: `AZa7` Meteor Starfall (instant 30 s moving storm), `AZa8`/`AZa9` Cataclysmic Eruption (12 s channel raising 4 `ANvc` volcano dummies cleaned on `ENDCAST`), and `AZaa` Super Rain of Chaos (Option A: 3 / 4 / 5 Fel Infernals). `Events/AvatarOfSargerasEvent.cs` tracks Deathwing (`EVENT_UNIT_DEATH` hook in `DeathwingHealth.Watch`), C'Thun, N'Zoth, and Yogg-Saron, spawns a 50-minute Neutral Hostile Deathwing fallback at Grim Batol `(17344, -3456)`, and attaches `QuestAvatarOfSargeras` (3-min Eye of Sargeras Tomb channel at `(-64, 10560)`, permanent death).
- **Archaedas (N48, default)**: `content_0870.py` adds `HZa2` (`GolemStatue` model, revivable at `h07B`), `nZa7` Earthen Fragment, `nZa8` Stone Watcher, `nZa9` Discs of Norgannon shrine at `(17400, -9216)`, and full kit `AZac` Awaken the Watchers, `AZad` Bouncing Boulder (`AZh0` `ORDER_CREEP_THUNDERBOLT` stun), `AZae` Granite Skin (`AUts`), `AZaf` Shatter (`AOre`, 120 s cd) + `AZag` Reform (autocast `Ahea`), and `AZah` small Earthmeld (4 s invulnerable stone burrow + heal without disabling pathing or crossing void). `Events/ArchaedasEvent.cs` + `ArchaedasSpells.cs` wire the Ironforge Uldaman quest (`IObjectiveVisit`).
- **Iso'rath & Heart of Iso'rath (N8, BALANCE & default)**: `MawOfMadness.cs` + `content_0870.py` turn the Maw at `(20032, -448)` into immovable Twilight's Hammer hero `UZa9` (`ForgottenOne`, `ubdg = 0`, `umvs = 0`, `Amov` removed, `ua1r = 4100` BALANCE, `ua1g = "ground,enemy,nonancient"`), with 4100-range `AZak` Tentacle Slam, `AZal` Nightmare (`AZan` `ORDER_SLEEP`), and `AZam` Digestive Acid (point order `"blizzard"`). Northern Highlands ogres converted to flyers (`nZaa`–`nZac`), Neutral Hostile auto-acquire guard added, bot casting driven in `MawOfMadness.cs`, and death drops `IZa3` Heart of Iso'rath at `(20032, -900)` (+5 all stats + 15% proc ordering non-hero victim to attack nearest ally for 5 s with no ownership change).

### Bot

- **Stage 5 bot tables & registrations**: updated `spell_rules.txt`, `gen_spells.py` (routes `?Z[a-z]?`-only Channel spells to `SlAiSpells.g.cs` instead of `AiSpells.g.cs`), `gen_ai_data.py` (`e00R`, `eate`, `h07B` in `SL_BUILDINGS`; `UZa7`, `UZa9` skills), and `SlBotSetup.cs` (`EZa0` hero family, `uZa0` Scourge HQ + non-army, `HZa2` Ironforge hero, `UZa9` non-army).

## 0.86.1 - Quests and rules: Legion Stronghold, Grand Alliance, Crown of the Triumvirate, Stasis Chambers (Stage 4)

### Map

- **Legion Stronghold early quest (N52, BALANCE)**: raised `nZvt` income from 10 to 20 gold (`void_dungeons.py`), strengthened its demon guard camp to 3 Fel Stalkers + 3 Greater Voidwalkers + 2 Eredar Sorcerers + 1 Eredar Warlock (`dungeon_content.py`), and attached `Events/LegionStrongholdQuest.cs` (`QuestLegionStronghold`, `ObjectiveHostilesInAreaAreDead`, `AiQuestCreeps`-compatible, safe with `ObjectiveLegionBroken`).
- **Desperation Alliance -- "The Grand Alliance" (N55, default)**: `Events/DesperationAlliance.cs` triggers once when the Great Alliance is not standing, 2+ of the initial North/South Alliance factions are defeated or their player left (team switches do not count), and at least one living North and one living South faction remain. Cancels any running truce and opens the Thandol Span, merges North and South (including vassals) into `"The Grand Alliance"`, and hooks `GreatAlliance.Redirect`, `Alignment.IsGoodTeam`, and `DiplomaticAccords` (blocks Kaldorei Accord while active).
- **Crown of the Triumvirate hunt (N56, default)**: `content_0861.py` adds `IZa0` (Crest of Knowledge), `IZa1` (Sigil of Awakening), `IZa2` (Eye of Prophecy), `HZa1` (L'ura, Darkened Naaru boss cloned from `HZa0`), `BZa0` (`XEsf` beam effect using `HolyLightBeam.mdx`), `AZa5` (Light's Judgment 1-level item `AEsf`), and updates `I011` `iabi` to `"AZa5,A0A1"` (leaving shared `A0BF` untouched). `Events/CrownOfTheTriumvirateEvent.cs` spawns L'ura at `(22354, -26944)` with `IZa0`, hands `IZa1` to Archimonde on summon (or drops it at `(19904, -24000)` if the Legion falls unsummoned), gives `IZa2` to Prophet Velen when he spawns (`DraeneiFallback.cs`), and reforges `I011` on any hero holding all three. Removed `QuestTriumvirate` from `Factions/Draenei/DraeneiFaction.cs` (`[SL]`).
- **Ethereal Stasis Chambers rework (N43)**: `QuestStasisChambers.cs` now uses three separate `ObjectiveChannelChamber` objectives (`IObjectiveVisit`, 20 s hero channel, arcane beam + countdown text tag, persistent minimap markers) placed in Netherstorm's three CP areas: Netherstorm `(536, -19840)`, Area 52 `(1442, -22306)`, and Farahlon `(2494, -19573)`.

## 0.86.0 - Map geometry, route graph, void push-out, minimap (Stage 3)

### Map

- **Azjol-Nerub alignment (I31)**: centered the Spider Throne (`ThroneX = -19968`) and moved the Azjol-Nerub CP + guard camp (`void_dungeons.py`, `dungeon_content.py`, `audit_dungeon_pathing.py`) to `(-19968, -26432)` on the gap axis.
- **The Nexus CP (N86a)**: added `nZh3` ("The Nexus", 15 gold) at `(-9600, 17408)` via `void_dungeons.py`, registered as a northern node via `SlBotSetup.cs`.
- **Feralas ridge & Un'Goro west pass (N85)**: one-shot `terrain/layout_0860.py` (with separate `layout_0860.done` marker) extends the southern Feralas ridge (`(-16200, -11600)` -> `(-14800, -12820)`) sealing the direct Silithus <-> Spinebark Grove gap (sealed walk 4,640 -> 15,136 u; AQ -> Thousand Needles 11,072 -> 18,496 u; AQ -> Thunder Bluff 16,320 -> 21,376 u) and carves a 4th sealed pass on Un'Goro's west rim (`(-14895, -13580)`, 5 `LTrc` rocks), wired in `UngoroCrater` and `AreaLabels`.
- **Scarab Wall Neutral Hostile (N80)**: replaces the 0.78.0 AQ-owned gate decision -- `Factions/Ahnqiraj/AhnqirajFaction.cs` (`[SL]`) sets `h02U` to Neutral Hostile, `layout_0860.py` adds 4 flanking `YTpb` blockers so units cannot squeeze past `Gate1Path.tga`, and `Events/ScarabWallBotGoal.cs` gives Ahn'Qiraj bots a high-priority KillUnit goal on `h02U` until it dies.
- **Un'Goro boulder stun (N78)**: `content_0860.py` adds `AZh0` (base `ACtb`, order `creepthunderbolt`, 0 dmg, 1.25 s unit / 0.75 s hero stun), cast on surviving boulder victims in `UngoroCrater.cs`.
- **Void Push-Out (N48)**: `terrain/gen_void_pushout.py` generates `Terrain/VoidPushOutData.g.cs` (35.6 KB; RLE escape compass 14.4 KB vs 186 KB raw, 649 merged void rects). `Terrain/VoidPushOut.cs` runs strictly event-driven (region enter + spell-near-void tiny tracked list swept every 0.5 s; no whole-map unit scan) with `SetExempt(unit, bool)`.
- **Minimap (N83)**: `terrain/gen_minimap.py` (stdlib-only BLP1 paletted 256x256, 66,716 bytes) regenerates `mapdata/WarcraftLegacies/war3mapMap.blp` from the final terrain (with preview PPM in `tools/shattered-legacies/ai/out/`).

### Bot

- **Scarlet Harbour <-> Borean Tundra ferry (N7, default)**: added `PortalLink(-9296, 21712, -8600, 15400)` in `AiConfig.cs` and regenerated `AiLanes.g.cs` (6-point lane, 6,543 u).
- **Route graph quality (N2)**: `gen_routes.py` checks pure `PathingMap` `terrain_walk` unconditionally inside `seg_ok` (not masked by `LTrc` rock boxes) and validates the closing segment past `len(chain) > 8` and `WAYPOINT_MERGE`. `route_exceptions.txt` adds West Tirisfal (`@5150,9400`), Ironforge -> Loch Modan pass nodes (`@10800,-5800`, `@13200,-6600`, `@14200,-6400`), and Teldrassil south corridor (`@-18480,13616`) while keeping `remove Teldrassil | @-16464,14128`. Regenerated `AiRoutes.g.cs`: 199 -> 200 CPs, 887 -> 903 nodes, 1,007 -> 1,029 edges, 0 terrain-violating non-rock edges (was 2), East Teldrassil reconnected (16 -> 15 components).
- **`AiApi.AddNorthernNode` & `AiConfig` cleanup (N86a)**: removed stale `n0NX` entry from `AiConfig.cs`; fork northern CPs register via `AiApi.AddNorthernNode`.

## 0.85.7 - Bot logic, ferry reachability, Uldum theatres, autopilot modes (Stage 2)

### Map

- **Aqir Tunnel west approach (N84)**: `Terrain/AqirTunnel.cs` registers a walkable approach point (`-16100, -17322`) via `AiApi.SetPortalApproach` without moving the visible crater-ramp gate (`-15835, -17322`, cell `0x4E`) so bots route through the tunnel in both directions.
- **Azshara <-> Northrend crossing (N3)**: `Events/KalimdorCrossing.cs` logs internally instead of announcing a human sea route when only the bot ferry lane opens.

### Bot

- **Friendly-pier ferry enforcement & unified reachability (N86c)**:
  - `AiFerries` snaps any pier whose node is an area node (`NodeType == 0`) to the nearest CP node in the same walking component (fixes 7 unguarded piers and Tol Barad mapping across water to Menethil Harbour).
  - `EntryAllowed` requires a friendly departure pier (own or ally `< 24`; landing stays free), increments `Blocked++` only on real boarding refusals (not 15 s `RefreshAccess` sweeps), and re-checks on `Board()`.
  - One unified predicate (`AiRouteChains.ReachableNodes` / `ReachablePoint` -> `PortalAllowed` -> `EntryAllowed`) guards the planner, `KeptOnNull` validation, and `AiCombat.ExecuteGoal` reachability.
- **Secondary theatre teardown & unreachable holds (N84)**:
  - Added `AiTheatres.SecondaryFoundNothing` (`NothingStreak` + `_doneComp`/`_doneUntil` 180 s cooldown) plus `sec closed` on the `THEATRES` dump line so isolated components (Uldum while the Veil stands) release idle armies back to the main theatre.
  - `AiArmy.Issue` suppresses blind straight-line attacks into unreachable components (`UnreachableHolds` in dump header) and forces a bounded re-plan.
  - `AiPortals` / `AiRouteLive` / `AiRouteChains` honor registered walkable portal approach points (`AiApi.SetPortalApproach`).
- **Second build anchor when home pocket is full (N86d)**: added `AiBuildSites.FallbackAnchor` and a 120 s per-component overflow anchor in `AiBuilder` (e.g. Ironforge's Menethil Harbour overflowing to Wetlands / Ironforge / Dun Morogh).
- **Legion Teleporters parity (N3, default)**: Alterac `n0BE` edge now requires `R01L` (`QuestCunningPlan`), and both teleporters carry a 10 s opening cost (`3000` walk units). `MoveLegionArmyToAlterac` / `SulfuronToSkywall` kept; bot ferries documented in `Ai/README.md` as a bot-only asymmetry substituting for human transports.
- **Autopilot modes (N49)**: `-autopilot`, `-autopilot full`, `-autopilot -noheroes`, and `-autopilot off` with strict token parsing. `SimpleBot.ControlsHeroes` / `SkipHero` guard unit selection and orders across all 14 `Ai/` modules; switching to `-noheroes` immediately releases hero missions, portal tickets, visits, quest-runner jobs, and ritual. Dump header logs `orders_to_manual_heroes` (must stay `0`).

## 0.85.6 - Tooling and critical fixes (Stage 0 + 1)

### Map

- **Throne of the Four Winds & Vortex Pinnacle attackable from the start (N86b)**: `IllidariFallback.Prepare` no longer calls `SafeCp` synchronously before `ControlPointSetup` runs (deferred with `TimelineSystem.Later`), and `SkywallFallback` no longer calls `SetPausedEx(false)` during the 59 s cinematic pause (code path only; no map-data `OwnerId` flip).
- **Idempotent rescue preparation (I33)**: `MacroTools/Extensions/RectangleExtensions.PrepareUnitsForRescue` and `UnitExtensions.Rescue` now guard `BlzPauseUnitEx` with a `HashSet<unit>` (`Add`/`Contains`/`Remove` only, cleaned on rescue/death/removal) so overlapping prepare calls (Sunfury, Skywall, Draenei) never double-pause rescued buildings.
- **BALANCE -- Nazjatar & Forsaken (I33)**: `nZb0` (Temple of Azshara) is tagged `TownHall` with `ufma = 20` and `nZb2` (Monument of Currents) lists `udep = "nZb0"` (`content_0856.py`); Forsaken's `hZu0` (Vengeance Landing) is tagged `Specialist` instead of `TownHall` so bots build `hZf0` -> `hZf1`.
- **Hourglass Orc-only techs (I32)**: `Events/EliteChoices.Apply` hides `FellTheAshenvaleLine` (`RZx8`) and `PortalToOrgrimmar` (`RZy6`) for every faction other than `OrcishHordeFaction`.
- **Fallback food (N45, BALANCE)**: added missing `UNIT_ELFA_BAYT_SKYWALL_FARM` (`eLFA`, Unlimited) to `SkywallObjectInfo`; set `DefiasFaction.FoodMaximum = 60` and `nZt2` (`DefiasHideout`) `ufma = 60` (`content_0856.py`).
- **Nazjatar Neutral Extra alliance (I24, default)**: `ShatteredLegaciesSetup` sets `Player(26)` -> `P0..P23` passive with shared vision off globally (all 6 P26 users audited; no conflict with Quilboar plague).
- **Broken model paths and dummy order fix**: `content_0856.py` fixes `nZh4` (`units\nightelf\EvilIllidan\IllidanEvil`) and `HZg2` (`units\undead\EvilArthas\UndeadArthas`); `NafienSpells.cs` casts `AZu6` (`ACtb`) with `ORDER_CREEP_THUNDERBOLT` instead of `ORDER_FIREBOLT`. `h086` and `nZk2` (missing imports) left untouched and listed in `docs/TODO.md`.
- **Regression `-autodump` lines (`Testing/RegressionDump.cs`)**: reports `nVXP`/`nTFW` owner, invulnerable and paused state at 65 s + live, count of rescued-but-still-paused units, and Orc-only Hourglass techs per player.
- **Tooling**: added `content/check_model_paths.py`, `content/check_dummy_orders.py`, and `content/check_semicolons.py` (warn-only until Stage 6); updated `docs/LESSONS.md` (rule 32: `BlzPauseUnitEx` counting pause) and `docs/WARCRAFT_LEGACIES_UPSTREAM.md`.

### Bot

- **`SimpleBot.SafeCp` (N86b)**: never caches an empty `_validCpIds` set before `ControlPointSetup` runs; re-scans while empty.
- **Difficulty income curve (N50, BALANCE)**: `AiDifficulty.GoldSharePct` changed to `{ 100, 87.5, 75, 62.5, 50 }` (Warlord -> Recruit). Note: the default **Veteran** level drops from **85% to 75%**, and TODO `I4`'s pending economy measurement is now against these new values.
- **Builder fixes (I33, N45)**: `AiBuilder` increments `missing` when a 2nd producer fails to place (not only `wanted == 1`), and `TryBuildFarmIfNeeded` no longer excludes Tower+Farm hybrids (`n071` Pillar of C'thun).
- **Spell generator**: added `"acidbomb"` to `UNIT_ORDERS` in `tools/shattered-legacies/ai/gen_spells.py`.
- **`AiApi.AddDumpSection`**: generic hook (`Action<List<string>, int>`) for fork dump sections without `Ai/` referencing fork types.

## 0.85.5 - The maintainer's 0.85.4 playtest

The maintainer's 37-minute game on 0.85.4 (dumps, stats, screenshots, 2026-12-17). One-shot placement script
`tools/shattered-legacies/terrain/layout_0855.py`; object data `tools/shattered-legacies/content/fixes_0855.py`.

### Map

- **Magtheridon** moves off the Betrayer's Citadel: his spot (and his four pillars) stands 600 north of it on open
  ground -- before, the pillars stood in the citadel's buildings.
- **Chained Illidan** (was never built -- TODO N19): when the Black Temple falls, Illidan appears in the room south of
  its CP, pinned between four pillars by shackle lightning like Magtheridon. Freeing him (the Druids / Maiev race)
  stays N19.
- **The aqir tunnel's ends are the map's own assets**: the crater ramp on the hill's west face (Silithus) and the cave
  in its east face (Uldum) ARE the two gates now -- the gates took their models, spots and facings (like WL's Grim
  Batol Tunnels); the portal glows of 0.85.2 and the archway end are gone.
- **The Nazjatar gate** stands on shallow ground again: 0.85.2's rounding of Zin-Azshari cut the corner under it; a disc
  of the ring's shallows round the gate, the sea-floor doodads of that disc back.
- **Ragnaros**: the invasion's Ragnaros carries no items; WL's Blackrock pedestal stays, so the level-12 boss can be
  summoned again (Ragnaros twice is fine -- the invasion comes first).
- **Kaja'mite Works and Atal'Dazar**: created on the build grid -- their click circle and model drifted apart when
  they were pushed off the grid (the pin log now says how far CreateUnit moved them).

### Bot

- **Ironforge's start**: the bot sat at Menethil Harbour without an army until turn 7 (no room for a Mustering Hall,
  its first army comes from quest rewards). "Murloc Menace", "The City of Invention" and "Mountain Village" are now
  completed for the bot at turns 2, 3 and 4 (were 9, 7, 10).
- **The Legion and Nordrassil**: when the Legion claims Satyrnaar, the order to take Nordrassil goes out only when it
  already has an army on Kalimdor, and for 10 minutes -- the whole army waited at Borean Tundra's shore for a ship
  that refuses an enemy pier.
- Regenerated: the route graph, lanes, landmass grid (Nazjatar's gate), bot data, the content index.
- Docs: `docs/TODO.md` N19, N86 (the playtest's open points and discussion items); `docs/FEATURES.md`;
  `docs/WARCRAFT_LEGACIES_UPSTREAM.md`.

## 0.85.4 - Two fixes from the first 0.85.3 test

### Map

- **The start-up SYSTEM WARNING is really gone now**: the research of "The Empire Reborn" stores its name per level
  ("Level": 1); 0.85.3 added a second name without a level, and the game kept "Quest Completed: City of Gold".
  `content/fixes_0853.py` now sets a field at every level it has and drops the duplicate.
- **The trolls' Spitescale Cove CP**: the dump at 0:14 still showed it Neutral Hostile. The bot then took its own home
  for unsafe (an enemy within 650) and built its first War Camp on Durotar. The start gives it again, logs (pinned)
  who held it, and keeps it for the trolls for the first minute -- each hand-over is logged with the previous owner,
  so the next dump shows what took it.
- Docs: `docs/LESSONS.md` rule 31.

### Bot

- Dump notes (no change): the landmass grid gives -1 to Spinebark Grove, Ahn'Qiraj, the Black Empire, the Throne and
  Twilight Landing -- the same since 0.84.0, not from the new layout.

## 0.85.3 - The maintainer's notes: trolls in exile, labels, fixes

The maintainer's handwritten notes and answers (2026-12-16). Includes 0.85.2 (not released on its own). One-shot
placement script `tools/shattered-legacies/terrain/layout_0853.py`; object data `tools/shattered-legacies/content/
fixes_0853.py` (idempotent).

### Map

- **The trolls start in exile at Spitescale Cove** (Great Hall, Gatherers, Vol'jin, the Cove's CP; the P9 start
  location moved there). Sen'jin Village and the Echo Isles' buildings stay Neutral Passive and invulnerable -- the
  towers no longer shoot anyone; only Zalazane's followers and the Echo Isles CP are hostile. **"Free the Echo
  Isles"** (was "Retake the Echo Isles": take the CP) gives the Darkspear Sen'jin and every building of the Isles as
  Zandalari buildings, then Rokhan's quest.
- **The Kodo Caravan no longer takes over the trolls**: the Long March's caravan used player slot 9 (WL's empty slot)
  -- the Darkspear's since 0.84.0. It renamed them "Kodo Caravan", made them unable to capture and changed their
  alliances ("the trolls deal no damage"). It uses the unused slot 22 now (`[SL]`).
- **Zul and Rastakhan only once**: the Zandalari envoy spawned them even when the trolls had already trained them at
  their altar; it brings only the heroes the player does not have.
- **"The Empire Reborn"** needs Zul'Aman, Zul'Drak, Zul'Farrak and Zul'Gurub held **at the same time**. Its research
  is renamed "Quest Completed: The Empire Reborn" -- the start-up SYSTEM WARNING (a quest research named "City of
  Gold") is gone. **"The Sandfury"** (Zul'Farrak) also gives the troll buildings round the pyramid.
- **Grim Batol and the red dragons**: no endless red dragons any more. The Twilight's Hammer's Dragonspawn have a limit
  of **6, 10 while they hold Grim Batol** (Alexstrasza in chains); whoever else takes Grim Batol after the Twilight's
  Hammer held it frees Alexstrasza and gets **four red dragons once**.
- **Theramore Isle** has a CP (10 gold).
- **Kil'jaeden** stands beside the Legion Stronghold. **The temptations' three offers** stand on the Legion's
  Hourglass all the time while the slot is free -- greyed out with their requirement until a target is weak (before
  they were hidden, so they looked missing); the Legion always gets an Hourglass.
- **Varimathras** is the Forsaken's only (off the Legion's Altar of Destruction). **Mal'Ganis' Inferno** was not
  flagged as a hero ability, so its level requirement (10) did not hold -- fixed (WL data).
- **Magtheridon** is pinned between four dark pillars by the Aerial Shackles' lightning instead of standing there
  chained; the shackles break when the Legion frees him.
- **Golems: Earth and Crystal Golems share one cap of 6.** "Hard Crystal Constructs" morphs every new Earth Golem into
  a Crystal Golem (Chaos), which freed its Earth Golem slot -- with an Earth limit back (a queued golem, a successor
  faction) the cap could be trained past again and again.
- **Defias Conjurers** know Plunder and **two random spells of ten** (Shackle, Fire Bolt, Faerie Fire, Bloodlust,
  Inner Fire, Heal, Purge, Polymorph, Rejuvenation, Frost Nova) -- each Conjurer rolls his own.
- **Area labels**: yellow text at every dungeon's way in and way out (the way out named after where it leads --
  "Northrend" inside Azjol-Nerub), the Nerubian Tunnels, Ny'alotha's seal, Un'Goro, Uldum and the aqir tunnel; a shut
  way reads "Name" and "(Closed)" until it opens.
- **Un'Goro's boulders hurt from the start** (every unit that is not magic immune; structures spared) -- a natural
  defence both ways. The crater's creeps are new **magic immune fire elementals** (Ember, Fire and Magma Elemental --
  the imported fire elemental model in three sizes) whom the boulders spare.
- Fixed in the 0.85.2 layout script: it saved its "done" marker over its own doodad file -- the new wall trees,
  rocks, sea doodads, Tel'Abim's yard and the Vault's tomb were missing while their pathing stayed. They are back
  (`docs/LESSONS.md` rule 29).
- Docs: `docs/TODO.md` N77, N78, N82 (built), N85 (Silithus / Spinebark, discussed), the 0.85.3 playtest list;
  `docs/DESIGN.md` "Map layout 0.85.1" (0.85.3 notes); `docs/FEATURES.md`; `docs/TESTING.md` "Layout test";
  `docs/LESSONS.md` rules 29, 30; `docs/WARCRAFT_LEGACIES_UPSTREAM.md`.

### Bot

- "Free the Echo Isles" keeps the Darkspear's early-quest entry (`AiConfig.EarlyQuests`, renamed).
- Regenerated: the route graph (199 CPs: Theramore Isle; node numbers shifted), the ferries' lanes, the bot's unit,
  build and spell data (the Conjurers' ten spells, the Legion's altar without Varimathras), the content index.

## 0.85.2 - Layout fixes from the first playtest

The maintainer's playtest of 0.85.1 (2026-12-16). One-shot fix script `tools/shattered-legacies/terrain/layout_0852.py`
(it compares with the map before 0.85.1, so it needs git).

### Map

- **Un'Goro's wall**: the 0.85.1 rock rim (cliff level 3, paved textures) is gone -- its terrain, pathing, shadows and
  the doodads' heights are back as before 0.85.1. The gaps in the crater's own wall are closed with the crater's own
  trees (Ashenvale canopy, ruins canopy, Ashenvale trees) and Felwood rocks. The three passes and their rocks stay.
  **Un'Goro opens at turn 20** (was 12).
- **The Veil of Uldum** has no turn any more: it fails when **Ahn'Qiraj holds both the Throne of the Four Winds and
  the Vortex Pinnacle** (lore spin: the Old Gods' servants break the titan constructs that keep the cloak) or when
  **Ahn'Qiraj falls**. Both CPs are guarded by titan constructs (a Siege Golem and three Arcane Golems each, Neutral
  Hostile -- the constructs of Ahn'Qiraj's Temple). The Throne of the Four Winds is conquerable from the start (it was
  hidden until Skywall's fallback); Skywall's fallback gets it back with the Pinnacle and the Lost City.
- **The aqir tunnel** uses the map's own assets: its ends are the silithid archway on Ahn'Qiraj's side and the cave in
  the hill's east face on Uldum's side (both unmoved); the gates are a small portal glow instead of a second cave.
- **Zin-Azshari**: the shallows are a rounded area round the ruins instead of a 28 x 28 block with straight edges; the
  channel to the Maelstrom looks like the Maelstrom's own shallows (its water level, its ground mix, seaweed, shells,
  clams, coral) instead of a raised sand ridge. **Nazjatar's gate** stands on the ruins' big mosaic circle.
- **The new shallows** of Tel'Abim and the Echo Isles: the coast's ground mix and a gentler depth instead of bare
  sand, some seaweed and shells.
- **Tel'Abim**: the rocks on the CP moved off it; a small banana export yard (crates, barrels) beside it.
- **The Vault of Y'Shaarj**: the way in from the Black Empire's old land is cleared (chain fences, mushroom trees and
  walls had left a 64-wide gap) and marked by a silithid archway; the Vault is an Old God's tomb now (a Maw of Madness
  behind a silithid circle, obelisks, pillars, ruins, glow, smog and mist -- Ny'alotha's own assets).
- **Kith'ix's Delve**: the Nerubian Tunnels' seal moved from Ahn'Qiraj's west wall to the tunnel behind the Ruins of
  Azj'Aqir -- Ahn'Qiraj, Kith'ix's Delve, the Ruins and the Black Empire's way in meet from the start; the road on to
  the Gilded Gate stays sealed until "The Sundered Tunnels".
- **The Fireland Invasion's Ragnaros** is the hero that belonged to Skywall (`U02K` "Lord of the Firelands") instead
  of WL's creep boss (`N00D`); he carries Sulfuras and keeps the boss's experience.
- Test: `-testlayout status` shows whether Ahn'Qiraj holds both titan CPs.
- Docs: `docs/DESIGN.md` "Map layout 0.85.1" (0.85.2 notes), `docs/FEATURES.md` "The new layout", `docs/TODO.md`
  N78, N79, N81, N84, `docs/TESTING.md` "Layout test", `docs/LESSONS.md` rule 28.

### Bot

- Regenerated: the route graph (the tunnels' seal is a rock group in its new place), the ferries' lanes, the landmass
  grid for the changed areas, the content index. Checked the Veil of Uldum's edges in the graph: with the veil and
  Un'Goro's rocks standing, no edge joins Uldum to Tanaris, Silithus, the Ruins of Ahn'Qiraj or Un'Goro (only the aqir
  tunnel's live portal edge); the masses at Uldum seen in the playtest are not explained by the graph yet (TODO N84).

## 0.85.1 - The new layout: the south and the Great Sea, Un'Goro closed, the Veil of Uldum

The maintainer's direction (2026-12-16, `docs/DESIGN.md` "Map layout 0.85.1"): more distance between the Old Gods
and the Horde, real room for the trolls, in the spirit of the lore -- a complete new layout first; round 2 (same day)
adds the south's seals: Un'Goro closed by its eruption, Uldum hidden behind the titans' veil. The Scarab Wall, labels
and dungeons follow (`docs/TODO.md` N77 - N83). The north and the middle of Kalimdor are unchanged.

### Map

- **The new layout** (`tools/shattered-legacies/terrain/layout_0851.py`, one-shot; `docs/FEATURES.md` "The new
  layout"):
  - **Nazjatar -> Zin-Azshari**: WL's naga ruins (east of Durotar) stand north-west of the Maelstrom now, on WL's
    The Abyss; their CP is renamed **Zin-Azshari** (`n04Y`, `UNIT_N04Y_ZIN_AZSHARI`; Azshara's sunken capital --
    Nazjatar itself is the city on the sea floor, the dungeon), with Nazjatar's gate (`VoidDungeons.cs`) and WL's
    `Regions.Nazjatar` (Quel'thalas' channel). A shallow channel joins it to the Maelstrom's ring; ships and flyers
    only.
  - **The Abyss is no area any more**: its CP (`n00P` -- the Black Empire's and Skywall's quests need it), hydras,
    `Regions.TheAbyss` and Xal'atath's spot moved into the Maelstrom's shallow ring (south-west of the Maelstrom).
  - **The Echo Isles cluster, spread out** over the old Nazjatar sea: Darkspear Isle (the Echo Isles grown east),
    **Bloodtalon Shore** to the east, **Spitescale Cove** (new CP, 10) to the north-east; a chain of shallow fords
    Echo Isles -> Bloodtalon -> Spitescale.
  - **Zandalar** moved 2048 east and 512 south. **Tel'Abim** (new CP, 10) is the hub of the strait: shallow fords to
    **Alcaz Isle** (and so Dustwallow Marsh), to **Kezan** and to **Zandalar** -- none to Tanaris / Gadgetzan (22,500
    walking from Gadgetzan). Kezan and Zandalar can be walked to from Kalimdor now. The void south-east of Zandalar is
    sea; a void rim stays round Outland (ships cannot reach it).
  - **Ahn'Qiraj grows south**: new land below the Tunnels of Ahn'Qiraj, **Hive'Regal** and **Hive'Zora** (new CPs,
    15 each); not joined to the Throne of the Four Winds or the Vortex Pinnacle.
  - **The Black Empire grows south** until it meets the Nerubian Tunnels' north end (the tunnels' seals unchanged);
    its new land has its own CP, **Vault of Y'Shaarj** (10). The plateau south of Twilight Landing gets **Twilight
    Base Camp** (10). (Both names are lore spirit, not lore places.)
- **Un'Goro Crater is closed** (`Terrain/UngoroCrater.cs`): a rock rim (cliff level 3) round the crater, the crater's
  floor unchanged; three passes -- north (Spinebark Grove), south-east (Tanaris), south (Uldum) -- sealed by five
  invulnerable rocks each. The crater's own volcano (the doodad `D05Q`, unchanged) erupts while it is closed: lava
  boulders (WC3's Volcano missile) fly from the cone, spreading until they cover the floor (show only). **Turn 12**:
  "the eruption is weakening" -- the rocks die, and a boulder hits a random spot of the crater every 4 s (120 damage,
  everyone there, no structures). Creeps that stood where the rim rises stepped onto the floor.
- **The Veil of Uldum** (`Terrain/UldumVeil.cs`, blocker type `BZv0` "Veil of Uldum", a golden shield based on
  `LTrc`): 26 blockers from Un'Goro's rim to the sea between Uldum and Tanaris. Uldum (with the Lost City) is closed:
  in only through the veil when **the titans' cloak fails (turn 18)**, through Un'Goro's south pass (turn 12) and
  through the aqir tunnel (always). Flyers are not stopped (as at every seal). Silithus -> Tanaris is 15,000 walking
  while the south is sealed (9,000 before).
- **The aqir tunnel** (`Terrain/AqirTunnel.cs`, gate type `nZvu`): a short portal pair through the hill between
  Ahn'Qiraj's outer terrace and Uldum (like WL's Grim Batol Tunnels; the hill is unchanged), open and invulnerable.
- Moved with the layout: the ferries Eldarath <-> Zin-Azshari and Echo Isles <-> The Abyss (`AiConfig.Portals`), the
  Nazmir piers, the Zandalari fallback's seat, the Atal'Dazar recall point, WL's Zuldazar / Vol'dun shores
  (`ShoreSetup`, `[SL]`), Xal'atath's spot (`QuestBladeoftheBlackEmpire`, `[SL]`), WL's Nazjatar CP's name in
  `QuestQueensArchive` / `QuestSubduing` (`[SL]`, the constant only). The satyrs' tree list is regenerated.
- The new CPs are in `content/void_dungeons.py` (one list of the fork's CPs). The minimap still shows the old layout
  (TODO N83).
- Test: `-testlayout status | ungoro | veil` opens Un'Goro / the veil at once (`docs/TESTING.md`).
- Docs: `docs/DESIGN.md` "Map layout 0.85.1", `docs/FEATURES.md` "The new layout", `docs/TODO.md` N76 - N83,
  `docs/LESSONS.md` rules 24 - 27.

### Bot

- Regenerated for the layout: the route graph (`AiRoutes.g.cs`, `ROUTES.md`: 198 CPs, 1011 edges, 18 rock groups --
  Un'Goro's passes and the veil are rock groups, `gen_routes.py` counts `BZv0` as removable), the ferries' lanes
  (`AiLanes.g.cs`), the landmass grid (`AiGeography.cs`: Zandalar, Tel'Abim and Kezan belong to Kalimdor's landmass
  now, the Zin-Azshari / Maelstrom / Abyss chain stays its own). The aqir tunnel needs nothing: every active waygate
  is a portal edge. The bot does not avoid the crater's hazard yet.

## 0.85.0 - The timeline direction built (N57 - N74, C6), and the review's fixes

The maintainer's unversioned commit `22d27b79` ("Timeline direction (N57-N74) and naval flyer transport (C6)") built
the 0.84.0 direction in one go; this version gives it its number and its changelog, and fixes what the review found.
First playtest of `22d27b79`: the map loads with the scoreboard and ran 3 minutes without visible errors.

### Map

Built in `22d27b79` (the details: `docs/FEATURES.md`, "Diplomatic Accords, Temptations & Faction Interactions"; the
designs: `docs/DESIGN.md`, "Timelines" 8 and 15 - 17):
- **The trolls (P9, Darkspear Tribe)**: a new player slot in `Info.json` (Horde force, `sloc` at Sen'jin Village,
  "18 Players"); `TrollStart.cs` (Sen'jin's buildings become Zandalari ones, a Great Hall, gatherers, Vol'jin; Zalazane
  holds the Echo Isles -- "Retake the Echo Isles"); Zandalar as their soft fallback; the Tauren get Mok'Morokk
  ("Stonemaul Champion") instead of Rokhan.
- **Pairings**: the Orcish Horde's fallback is the **Bilgewater Cartel** (Kezan renamed; Ratchet Outpost and the Kezan
  trade zeppelin quests); the Sentinels' fallback the **Satyrs of Satyrnaar** (Xavius, Alzzin, Zevrim; corrupted Night
  Elf buildings; "Corrupt the Forest", Shaladrassil, the Teldrassil channel); the Harpy faction removed (the
  Broodmother stays, a quest); Kul Tiras' fallback file removed (Gilneas); the Scarlet Crusade's fallback with
  Balnazzar; the furbolgs' Deadwood names.
- **Alignment, roster swaps, exile** (`Timelines/Core/Alignment.cs`, `RosterSwap.cs`, `Exile.cs`, `Conquest.cs`):
  good / evil by team; a vassal's roster changes when its master changes sides.
- **The Legion's temptation slot and the Horde chain** (`TemptationManager.cs`, `TemptationChains.cs`): Kil'jaeden on
  Argus, 500-gold offers to weakened orcs (D18), Forsaken (D21) and Scarlet Crusade (D22), 90 s to answer; the orcs'
  acceptance replaces Thrall with Neeru Fireblade and opens D19 (Tauren -> Night Elves) and D20 (trolls: Vol'jin
  Warchief, or Zul, the Old Gods and Hakkar); Sunfury summoning Kil'jaeden closes the slot for good.
- **Events**: the Fireland Invasion for Ahn'qiraj (turn 8 research, turn 15 at the latest; with Ahn'qiraj defeated it
  comes for Neutral Aggressive -- *decided* fine); Magtheridon chained at the Black Citadel ("Unchain the Pit Lord" for
  the Legion; the Fel Horde gets O'mrogg); the Consortium's Contract and a stronger Dimensius; the Scourge's early
  Ebon Blade ("The Lich King's Knights"); Skywall without its Firelands content.
- **C6 flyers by ship** (`Terrain/AirTransport.cs`): when the engine's Load refuses a flyer (Deathwing, Kalecgos'
  dragon form, unflyable coasts), the ship takes it anyway ("Unload Flyers").

Fixed in 0.85.0 (the review of `22d27b79`):
- **Five quest rewards could never run**: the nested quest classes called their outer class's methods unqualified
  (`check_refs.py`) -- Unchain Magtheridon, Blood of the Soulflayer (Hakkar), The Lich King's Knights (early Ebon
  Blade), Ratchet Outpost and Trade with Kezan. Now qualified.
- **A delegate shape that can break the map** (`docs/LESSONS.md` rule 9): `Conquest`'s alignment handlers were
  `Action<player, bool, int>`, and `Func<player, bool>` is a prefix of it. Now `Action<int, player, bool>` (sequence
  first); `delegate_source_check.py` passes again.
- **The Scarlet temptation (D22) never opened**: it looked for the faction name "Scarlet" (the faction is "Scarlet
  Crusade"). Now `is ScarletCrusadeFaction`; the slot remembers the real name.
- **Alignment by faction name**: "Twilight's Hammer", "Illidari" and "Satyrs" matched no faction -- now the factions'
  name constants (Twilight's Hammer, Dragonmaw, Nazjatar, the Satyrs).
- **16 Defias, Centaur and furbolg objects were reset to their old data** (re-running `minor_factions.py` for the
  Harpies undid `content_0813.py` / `content_0814.py`): Nafien's skills (and his button collisions), the pillage
  replacement of Ratsbon, Clessington and the Defias units, the Centaur khans and the Great Chieftain's War Tent, the
  Totem Lodge and the Shrine of Ursoc (the furbolg upgrades had no building). Restored from 0.84.0; the content index
  is regenerated.
- **The trolls' start units were not paused** during the opening cinematic: `StartArea.Take` -> `Rescue` unpauses;
  now every unit a start area hands over joins the cinematic's paused units (no effect after the cinematic), and
  Zalazane too.
- **`-testtempt`** (debug builds, `Testing/TemptationTest.cs`): status, weaken, offer, chain, accept / refuse, Hakkar,
  Kil'jaeden's departure and reset -- the temptations without waiting (`docs/TESTING.md`, "Temptation test").
- Docs: `docs/DESIGN.md` -- the main map's 20 player slots, the satyrs' trees are doodads (they stay green, only the
  ground changes), the invasion's Neutral Aggressive case, the trolls' start-area problem with measurements and
  options (new TODO N76); `docs/TODO.md` -- the 0.85.0 checks, N76, N61b; `docs/LESSONS.md` rules 22 and 23.

### Bot

From `22d27b79`:
- `AiConfig`: early quests "Ratchet Outpost" (was "The Darkspear Trolls"), "Retake the Echo Isles", "Stonemaul
  Champion".
- `AiQuestAutoComplete`: the trolls' start quests (Darkspear Tribe, Zandalari Empire, Troll Empire) are exempt.
- `AiMissions`: the Ragnaros mission is skipped when the pedestal is missing or hidden (WL's pedestal quest is gone).
- `AiRecall`: the cliff check now applies to flyers too.
- `AiFerries`: unloads beside the pier fall back to the pier when an offset lies over water, an unflyable cell or
  another cliff level.
- `AiApi`: goal-kind constants for the fork (`GoalAttackPoint` ... `GoalHoldPoint`); generated data
  (`AiData.g.cs`, `AiBuildData.g.cs`, `AiAutocast.g.cs`) for the new objects.
- Bots answer temptations with one roll (35 % accept, 65 % after losing CPs) and the Legion bot buys an offer as soon
  as one is open; the Ahn'qiraj bot researches the Fireland Invasion at turn 8.

## 0.84.0 - The timeline direction: new pairings, the troll start, the first temptations (docs only)

### Map

Docs only -- no code or map data changes (the version is bumped in `Ai/AiSetup.cs` and `appsettings.json` as for every
drop). The maintainer's roster discussion of 2026-12-15, written into the existing docs:
- **`docs/DESIGN.md`, "Timelines"**: new vocabulary (temptation, reaction, alignment, exile, pre-fall seat, levy seat,
  soft fallback) and ground rules (no liberations but the Forsaken; one alternative per faction; no Shadowlands lore;
  Illidari / Fel Horde / Sunfury are one side and are not tempted; master-neutral fallback quests; two alignments by
  team; the soft victory stays at 11); the P9 trolls in the slot table and the main map's real player slots (19 in
  `Info.json` -- P9 is not one yet); decisions D18 - D24 (D13 replaced by D22); every slot's 0.84.0 direction in section
  8; new sections 15 (the master table of pairings), 16 (alignment by team, roster swaps, exile, announcement drafts),
  17 (the Legion's temptation slot and the Horde chain) and 18 (concept gaps); the replaced designs and the rejected
  ideas in section 14. Corrected: section 8 still named the Dragonmaw as the Fel Horde's fallback (Ethereals since
  0.83.0).
- **The direction in short**: Kul Tiras -> Gilneas (Lordaeron and the Scarlet Crusade lose it; the Crusade is
  guaranteed through Scarlet Harbour and becomes a vassal with Balnazzar as its evil-master hero); Orcish Horde ->
  Bilgewater Cartel (Kezan renamed; Ratchet, the Kezan trade, goblins for the troll units); the trolls a new start (P9,
  Zandalar as a soft fallback, Hakkar on Zul's path); Black Empire -> Naga, the Harpies removed (the Broodmother a quest
  reward); Sentinels -> Satyrs of Satyrnaar (a new small faction, "Corrupt the Forest"); Skywall without Firelands
  content, its southern bases as levy seats; the Fireland Invasion to the Old Gods with an uncontrollable Ragnaros
  (turn 8 - 15); the Ethereals' Consortium contract and Dimensius as a level-12 boss; Magtheridon chained at the Black
  Citadel, the Fel Horde gets another hero; the Ebon Blade before the Scourge's fall; the Legion's temptations (orcs,
  Forsaken, Scarlet; one at a time; only while it holds Kil'jaeden).
- **`docs/FEATURES.md`, "Timelines" 0**: a table of the built rows that change and what has to change in the code; the
  built table stays the truth until then.
- **`docs/TODO.md`**: a new section "Timeline direction 0.84.0" with the work items N57 - N75 -- each names the existing
  code, data and docs that must change, the bot's part and the checks -- and a suggested order. N53 (Kil'jaeden) and
  N54 (Forsaken liberation) now point to N67 / N69; N19 (Illidan's cage) moves to the Black Citadel; N44's Dimensius
  goes to N65; N48: the maintainer's 0.83.3 check of `-testkit flyers` passed (no hills, no water, trees are fine --
  the proof of concept for the flyer rework); N55 got more name proposals.

## 0.83.3 - The map builds again; bot heroes learn their skills, summoners summon

### Map

- **Build fix**: 0.83.2 could not be built -- War3Net refused the pathing map ("Value '0b01011110' is not defined for
  enum of type PathingType"). The pathing map takes only the bits WC3 knows, and 0.83.2's marker for unflyable cells
  (0x10) is not one of them. `unflyable.py` now sets the unflyable bit alone (and drops any unknown bit); the terrain
  is the same as in 0.83.2. A cliff cell is 206 now, the void's value: `render_map.py` tells the void by the terrain
  (a boundary tile), `copy_area.py` by 206 / 238. `compile_check.sh` ends with `unflyable.py --check`, which counts
  unknown bits, because it does not run the map build itself.

### Bot

- **Heroes learn their skills**: the skill table only held heroes trained at an altar of a WL faction or a listed fork
  building, so fallback and quest heroes kept every skill point and never cast -- in the 0.83.1 game the Defias'
  Kingpin and Patron (level 6 / 8), the Centaur Khans, the Ethereals' Nexus-Prince and Protectorate Commander, the
  Aldor High Priestess and both Old Gods (9 points each). `gen_ai_data.py` now gives every hero of the map with
  skills a learning order (52 more heroes).
- **Summoners summon**: spells of ordinary units built on stock summons (Feral Spirit, Water Elemental, Summon Bear,
  their creep versions) are cast by the bot now -- the engine casts them for bot heroes (Jaina's Summon Water
  Elemental: 24 casts) but not for units. The Eredar Summoner's Summon Minion and 28 more ("Summon ..." / "Call ..."
  / companions), cast as soon as 2 enemy worth stand within 900 of the caster (`gen_spells.py`, `SUMMON_BASES`;
  a "skip" row in `spell_rules.txt` leaves one out).
- **Hero revives**: heroes cost no food, and a revive never needs food -- the altar no longer reserves food for a
  refused revive, nor for a 0-food hero (a bot over its food cap read "waiting for food"). Altar jobs of a dead or
  lost altar are dropped every 5 s (the Defias "revived" the King of Stormwind at no altar for 2732 s, the Centaur two
  heroes for 2500 s). The free revive skips a hero that an altar brought back in the same tick.
- Dump: the BOTS line shows `prod=<trainer buildings>/<units queued>(why none)` -- for bots that sit on their gold
  (the Sunfury: 13,500 gold, army 1, never a unit from their Training Quarter or Lyceum).

### Docs

- `docs/LESSONS.md`: only known pathing bits. `docs/TODO.md`: the maintainer's notes of 2026-12-14 (N49 - N56,
  I30 - I33). `docs/TESTING.md`: 0.83.3 checks.

## 0.83.2 - Flyers follow the ground

### Map

- **Unflyable terrain** (TODO C6 / N48, new tool `tools/shattered-legacies/terrain/unflyable.py`): every unwalkable
  pathing cell -- deep water, cliffs, hills, walls and other baked doodads -- is unflyable now (1,297,699 cells, 740,119
  of them deep water). Flying units take the ground's ways: ramps, bridges, shores, chokepoints. Combat stays as it was:
  they are still air units (ground melee cannot hit them, anti-air can, Ensnare / Web pull them down). Forests stay
  open to them (trees are destructables, not pathing cells); bridges stay open (the map bakes them walkable). The
  marked cells carry the unused bit 0x10 so they stay apart from the void (206); `terrain_081.save()` applies the rule
  to every PathingMap.json a terrain tool writes; `render_map.py` and `copy_area.py` tell the void by
  `v & 0x16 == 0x06`.
- **Sky lanes** (`ShatteredLegacies/Terrain/SkyLanes.cs`): the airships keep crossing what flyers cannot -- Acherus
  (the flying Ebon Hold), the Kezan Trading Zeppelins and goblin zeppelins. A move to a target the air pathing cannot
  reach (over unflyable ground, or another landmass) becomes a straight scripted flight at the ship's own speed, cargo
  inside; any new order ends it, a rooted Acherus does not fly. The Trading Zeppelins' trade waits for the flight.
- Flying dummies and decor stay where they are put: the dummy casters set X / Y instead of `SetPosition` (`[SL]`
  MacroTools), Alexstrasza's chained decor over Grim Batol is put back on her spot.
- `-testkit flyers` tests the new version: a stock Gryphon Rider (a real flyer now) and a Goblin Zeppelin, with the
  Footman / Rifleman / Ensnare / Web targets.

### Bot

- Nothing to change: the bots already route flyers over the ground graph (`AiRoutes`) and ferry them like ground units
  (`AiFerries` hides passengers, it does not load them). Flyers now count on their landmass instead of "over the sea".

### Docs

- `docs/LESSONS.md`: the unflyable rule and the void test. `docs/TODO.md`: C6 and N48 updated. `docs/TESTING.md`:
  0.83.2 checks. `docs/WARCRAFT_LEGACIES_UPSTREAM.md`: the dummy casters and the pathing map.

## 0.83.1 - The maintainer's 0.83.0 playtest: placements, Deadmines arena, fallbacks, Mannoroth

### Map

New one-shot tools: `tools/shattered-legacies/terrain/void_layout_0831.py` (mark `Doodads/Terrain_Void_0831.json`) and
`tools/shattered-legacies/content/content_0831.py` (idempotent).

- **Deadmines**:
  - The Defias Hideout and the Smugglers' Den moved from the entrance into the open middle hall (-27600, 21460 /
    -27600, 20980), away from walls and hills (`DefiasFallback.cs`).
  - The arena is bigger: walls x -28288..-26944, y 17792..18432 (1344 x 640, was 768 x 512), the doorway in the east
    wall at y 18112..18240, the floor unbuildable; the rock, pathing blocker and props that stood on the new floor
    are gone (`void_layout_0831.py`).
  - Only the challenger's damage reaches the champion (no ranged support from outside, nor from anyone else inside).
    The champion starts at level 1 and comes back one level higher after every death, up to 20
    (`DeadminesArena.cs`).
  - The fence between the Deadmines and Ironclad Cove is closed at both ends (YTpc blockers + a fence piece).
- **Grizzlemaw**: the map's own stump is back (the dead huge tree `B00W` at 5216, 18592, as before 0.83.0); the
  Grizzlemaw building stands exactly on it and is invisible (its model was the living tree).
- **Atal'Dazar & Kaja'mite Works**: Neutral Hostile from the start (were Neutral Passive), exactly on the spots and
  with the facing of the doodads they replace (a building is moved off a blocked spot by `CreateUnit`: now put back
  with `SetUnitX/Y`, and no pathing texture, like the doodads).
- **Azjol-Nerub**: the second exit (to Icecrown) is the ruined archway on the kingdom's west side (-19923, -28970)
  instead of the gate hall's east end. The Nerubian Tunnels are sealed at their Azjol-Nerub end too: four rocks at
  x -23936 that only Ahn'Qiraj's "The Sundered Tunnels" removes (`Seals.cs`: opening the tunnels opens both ends).
- **Twilight's Hammer**: owns the Elven Gate of the Grim Batol pass from the start (the bot's gate keeper kept it shut
  when it was handed over later; script-made gates are now tracked, `AiApi.TrackGate`). The fallback no longer waits
  for a living Cho'gall when the cult has no Twilight Citadel any more (playtest: Cho'gall alive, food 0/0, no
  fallback).
- **Fel Horde**: "Ash and Smoke" counts an allied unit in Shadowmoon Valley; the Shadowmoon Valley CP is no longer
  part of the rescued base -- Neutral Hostile and attackable from the start (`[SL]`). "Awaken the Destroyer" gives
  Mannoroth for real: WL's blood-pact quest stuns the hidden Mannoroth with `BlzPauseUnitEx`, which `PauseUnit` did not
  undo; a dead Mannoroth is replaced by a new one.
- **Fountain of Blood**: Neutral Hostile (was Neutral Passive) with an info ability (`AZo2`) saying what it does.
- **Ethereals**: no placeholder hero (Marin Noggenfogger) at the fallback.
- **Satyrnaar**: moved against the hill and the tree line north of the glade (-14360, 7088).
- **Kezan Oil Supply** (`hZk1`): trains the Kezan Builder (`oZke`) -- the Kezan fallback had none and could not get one.
- **Sunfury**: the fallback brings "Quest Completed: Eco-domes" along (the quest expires on turn 10, so a later
  fallback failed it at once and the Artificer's Court and Ancient Pool stayed locked).
- **Portal to Argus**: stands at the Eye of Sargeras' spot in the Tomb. The sealed Tomb's push-out (WL's
  `QuestTombOfSargeras`) had moved it to the entrance; it no longer moves buildings (`[SL]`).
- **Great Alliance taxation**: the tax mule death handler no longer throws "attempt to index a nil value (global
  'horse')" (an `out var` inside an `||` chain).
- **Kezan Bribe**: demi-heroes (Kazzak, Xavius, Turalyon, Sapphiron -- any 0-food unit its owner may have only one
  of) and the tax mules can no longer be bribed; the tooltip (`AZq7`) says so.

### Bot

- **Heroes come back** (maintainer: "bots do not revive heroes after a while"; Quel'thalas never brought Sylvanas
  back): new `Ai/AiHeroRevive.cs`. The altar path stays first, but it fails for good for a faction without an altar
  (most fallbacks: `altars=0` in the dump), for a revive queued behind units that wait for food (it never starts, the
  job expires, the next one queues behind the same units) and for refused orders. Every 5 s a bot hero (bots with
  perks) dead longer than its revive time (30 s + 8 s per level, at most 150 s) and not being revived at an altar
  comes back for free at an altar, else a town hall, else any building, else a CP. Heroes meant to stay dead stay
  dead: PermaDies, the bot's PermaDead list, a limit of 0 (Sylvanas after the Scourge slew her), or the same hero /
  another form of it alive. The dump's altar line shows `free revives=N`.
- Legion teleporters: once the Legion is summoned, the north teleporter's bot route leads to Satyrnaar instead of
  Northrend (the fork hands Satyrnaar's spot over through `AiApi.SetSummonedTeleporterTarget`).
- `AiBuildData.g.cs` / `SlBuildData.g.cs` regenerated: the Oil Supply's builder, and the 0.83.0 data that had not been
  regenerated (Grim Batol trains `nZd2`, the Altar of Kings trains Turalyon `hZd0`). `AiRoutes.g.cs` regenerated (the
  arena walls, the closed fence, the new rock group at the Nerubian Tunnels' end).
- Not fixed: Gilneas' units waiting beside the Greymane Wall -- the 69:41 dump does not show where they stood
  (`docs/TODO.md`).

### Docs

- `docs/TODO.md`: the maintainer's 0.83.0 discussion points (stasis chambers, Ethereal gold, the idle worker,
  Dimensius, fallback food, Azjol-Nerub's lost objects, the unflyable / void push-out / Archaedas spec, Gilneas).
- `docs/TESTING.md`: 0.83.1 checks. `docs/WARCRAFT_LEGACIES_UPSTREAM.md`: the 0.83.1 `[SL]` code and map-data changes.

## 0.83.0 - Bug fixes, terrain & pathing pass, Ethereals, Kezan Bribe, Satyrnaar, Accords, Faction Interactions & Diagnostics

### Map

New object generators: `tools/shattered-legacies/content/ethereals_objects.py` (`oZc0`, `nZc0..7`, `AZc0..5`, `IZc0`, `EtherealObjects.g.cs`, `EtherealObjectInfo.cs`), `content_0830.py` (`oZs0..3`, `nZs0..5`, `AZs7..sa`, `BZs2..3`, `RZo2..3`, `Objects0830.g.cs`), `content_0840.py` (`RZo4`, `AZd0..1`, `BZd0..1`, `OZd0`, `nZd0..3`, `hZd0`, `Objects0840.g.cs`), `kezan_objects.py` (`AZq7`), `gen_hourglass.py` (`RZdM`/`RZcM`, `RZdN`/`RZcN`), `void_dungeons.py` (`nZvt`), `terrain/void_layout_0822.py`.

- **Bug fixes & terrain**:
  - **C6 `hgry` revert**: reverted Stormwind Gryphon Rider (`hgry.json`) back to stock flying (`walking_flyers.py` `ENABLED_UNITS = []`; tool kept unapplied after `-testkit flyers` showed `umvt=foot` broke movement).
  - **Artifacts (I15)**: set `iusa = 0` and added tooltip titles on `IZq0` (Claw of Ursoc) and `IZq3` (Blackmane Warbanner); reordered active abilities first on `IZq2` (Pearl of the Grimscale) and `IZz2`; added title on `IZq1` (Benediction).
  - **Majordomo Executus (I16)**: imported missing `Hero_Executus.blp` from 24p map, added `copy_missing_textures()` to `import_24p.py`, and fixed stale Naga tooltip on `UZz0`.
  - **Astral Walk (I17)**: changed `R01Y.json` `greq` from nonexistent `R09S` to `R054` (Fall of Silvermoon) and removed `R01Y` from Legion's free upgrade pool.
  - **Brutus Ironfist & Deadmines Arena (I8, I21)**: Brutus scales up to level 20 across respawns (`12 + respawns`), spends skill points automatically, uses throttled War Stomp and sub-50% HP Bloodlust cleanly. Rebuilt Deadmines Arena enclosure (`void_layout_0822.py`) on flat `CliffLevel = 2` ground (`x = -28288..-27520, y = 17792..18304`) with end-to-end `D05B` wooden walls, 4 `DOcp` corner posts, clean 128-unit east doorway flanked by lanterns & torches, corner props (barrels, crates, mine carts, racks), and synced baked `74` pathing cells.
  - **Garithos path (I14)**: cleared `ureq` on `HZg0..2` and enforced strict single-hero limit swaps (`Hlgr -> HZg0 -> HZg1 -> HZg2`) plus registered hero family in `SlBotSetup.cs`.
  - **Dark Iron prerequisites (I18)**: kept Dark Iron fallback without buildable town halls (`DROPPED` in `dark_iron.py`), re-rooted Dark Iron Pinnacle/Workshop and upgrades onto `hZi7`/`hZi9`, cleaned `hZiy` Throne of Thaurissan, and granted `R01A` on fallback so Dagran revives cleanly.
  - **Shadowforge portal (I19)**: added `Avul` to `h01O.json`, excluded `h01O` from `QuestDarkIron`'s `PrepareUnitsForRescue` (`[SL]`), and added permanent invulnerability guards on `Instance.UseEntrance` & `DarkIronFallback.TakeShadowforgeCity`.
  - **Deathwing (I25, I26)**: earliest Deepholm awakening moved from Turn 30 to Turn 45 (`AwakenTurn = 45`). Removed heal clamp; player-owned Deathwing now drains `-10 HP/s` (`-2.5` per `0.25 s`, neutral Deathwing exempt), steals `15%` life on ranged attacks (`AZws` `AIva` + `AZwt` visible passive icon), and dies permanently on `EVENT_UNIT_HERO_REVIVABLE` (`SafeDisposeDeferred()`).
  - **Azjol-Nerub Gate Hall, Spider Throne & Pathing (I20, I23, I27)**: expanded Gate Hall east by `+1,280` (`x1 = -13952`) and shifted the 10-doodad Icecrown Glacier door assembly east so Sapphiron (`-15620, -25200`) and Icecrown (`-14340, -25200`) doors stand `1,280` apart. Kept the Spider Throne invulnerable after quest handover until no Neutral Hostile creeps remain in the throne hall (2 s poll). Created `tools/shattered-legacies/terrain/audit_dungeon_pathing.py` and cleaned Azjol-Nerub (`void_layout_0822.py`): removed 178 leftover 24p invisible blockers and passage clogs sealing Upper Azjol-Nerub and the East Arch, baked solid doodads, and verified all 7 Azjol-Nerub landmarks connect in one runtime component.
- **Core factions & new features**:
  - **Ethereals (N13)**: added indestructible **Aeris Nexus** HQ/Altar/Barracks (`oZc0`), fresh 5-unit Netherstorm roster (**Ethereum Shocktrooper** `nZc0`, **Nexus Stalker** `nZc1`, **Ethereal Soul-Trader** `nZc2` with **Soul Ledger** kill bounty, **Arcane Annihilator** `nZc3` summoning **Mana Wraith** `nZc4`), fixed `nZe0`/`HZe0`/`UZe5`, registered `EtherealObjectInfo` (`[SL]` in `ObjectInfoRepository.cs`), and added 3 quests (**The Consortium's Ledger**, **Stasis Chambers of Netherstorm**, and **Dimensius the All-Devouring** dropping **Heart of Dimensius** `IZc0` + `2500` gold).
  - **Kezan Enterprise Bribe (N15)**: added autocastable **Bribe** (`AZq7`, `Afae` base, 25 s CD, button `(1, 1)`, 10x gold cost for non-hero/non-structure/non-summon enemy units) to Gallywix, Gazlowe, Noggenfogger, and dynamically to Katherine Proudmoore (`H05L`) under Kezan (`KezanEnterpriseBribe.cs`).
  - **Satyrnaar, Xavius & Furbolg Claw (N18, N27)**: placed neutral invulnerable **Satyrnaar** (`oZs0`) in Ashenvale training satyrs (`nZs0..4`), worker, and demi-hero **Xavius** (`nZq0`); becomes destructible when claimed by the Burning Legion (`QuestWhispersOfXavius`) or -- only after Legion uses its Draenei fallback -- by the Black Empire (`QuestXaviusNewMaster`). Dropped the **Claw of Ursoc** (`IZq0`) on open ground near Nordrassil (`-10200, 10800`); Furbolg fallback joins Druids' conqueror directly.
  - **Zuldazar & Kezan recall capitals (N36)**: replaced static doodads with conquerable capitals **Atal'Dazar, Temple of the Loa** (`oZs1`, `+10%` MS aura `AZs7`) and **Kaja'mite Works** (`oZs2`, `+10%` AS aura `AZs8`), spawned after `StartArea.Prepare()` (`RecallCapitalsEvent.cs`).
  - **Northrend Grizzlemaw stump (N37)**: replaced `B00W` stump with clickable **Grizzlemaw** (`oZs3`, `upat=""`), sheltered the 4 stump-side Polar Furbolgs as Neutral Passive, and added `QuestGrizzlemaw` (bring Claw of Ursoc carrier to Grizzlemaw -> trains up to 6 **Grizzlemaw Snow Furbolgs** `nZs5`, recall anchor, and unlocks **Ursoc's Den** `+1` armor + `ACrk`).
  - **Ahn'Qiraj tunnel dig research (N38)**: replaced manual 4-unit dig with 90-second research **Dig the Sundered Tunnels** (`RZo2`/`RZo3`) on all 4 AQ halls (`u020`, `u021`, `u022`, `n05A`), with automatic bot `FreeOrder`.
  - **Legion Stronghold CP (N41)**: added preplaced Neutral Hostile CP **Legion Stronghold** (`nZvt` at `19904, -24000`, guarded by Argus demons); `ObjectiveLegionBroken` watches `nZvt` before summon and hands `nZvt` + guards to Legion at summon.
- **Faction interactions**:
  - **Fel Horde Blood of Mannoroth (N21)**: `QuestBreakBloodPact.cs` (`[SL]`) keeps Fountain of Blood name and guards Grom reveal watch if Mannoroth is player-owned. `BloodOfMannorothEvent.cs`: drinking researches `RZo4` (`+4` flat attack damage via `ratx` on 36 Fel Horde units/heroes/summons/ships); 3-minute channel revives 1.5x Mannoroth (`Nman`) with `4000`-range **Aura of the Destroyer** (`AZd0`), revivable at Fel Horde altar `o02V`.
  - **Kaldorei Accord & The Horde (N22)**: added Hourglass votes `RZdM`/`RZcM` (minute 50+, `!GreatAlliance.Standing`, full South Alliance + Night Elves) and `RZdN`/`RZcN` (free Forsaken or **Sunfury only**, `>= 3` votes with full Orcish Horde/Tauren Tribes) in `DiplomaticAccords.cs`; bots always vote immediately; fixed `Conquest.cs` so conquered vassals follow their overlord onto newly formed teams.
  - **Alterac Blackrock Encampment (N23)**: added **Banner of Alterac** (`AZd1` +15% AS) to `o02H`; `BlackrockEncampmentEvent.cs` keeps `QuestCunningPlan` hiding untouched and makes `o02H` capturable once Legion has held it (first Orcish Horde capture spawns **Orgrim Doomhammer** `OZd0` with stock unmounted Thrall `Oths` model; first Fel Horde capture grants `R03C` and rallies Rend if not alive).
  - **Halls of Ulduar race (N24)**: `UlduarRaceEvent.cs` adds Ironforge's `QuestHallsOfUlduar` racing Ahn'Qiraj's `QuestFiendThousandFaces` for Titan-Forged Wards (`R03O`/`A0I8` lvl 3, `-15%` magic damage).
  - **Black Empire Void Well (N25)**: `VoidSunwellEvent.cs` lets Black Empire (own CL 10 on Quel'Danas) twist the Sunwell into **The Void Well** (`nZd0`, training up to 12 translucent **Ren'dorei Void Rangers** `nZd1`).
  - **Sons of Lothar (N26)**: `QuestSonsOfLothar.cs` gives Lordaeron (own capture of Hellfire Peninsula) demi-hero **High Exarch Turalyon** (`hZd0`, golden stock Paladin `Hpb1`, re-trainable at `halt`).
  - **Grim Batol Red Dragons (N29)**: `GrimBatolDragonsEvent.cs` keeps Grim Batol non-capturable until Twilight's Hammer has held it once, adds chained Alexstrasza decor (`nZd3`), grants all factions limit 4 **Red Dragons** (`nZd2`) trained at `h01Z`, and adds info quests for Lordaeron & Quel'thalas.
  - **Utgarde Keep capturable (N33)**: `UtgardeCaptureEvent.cs` strips `Avul`/invulnerability once owned by a player and grants Vrykul limits (`h00P` 4, `h02G` 200, `h061` 12) to capturers.

### Bot

- **Scourge Civil War countdown (N17)**: `AiLegion.cs` starts a 10-minute (`600 s`) `"Scourge Civil War"` timer & dialog after the Legion summon before unallying Scourge from the Legion (covers human & bot Scourge; keeps `LegionNorthHandover` at summon).
- **Altar demi-heroes & Sunfury fix (I11, I12)**: `unit_scan.py` detects custom uppercase hero IDs (`TGGN`, `MD25`, `VSWS`, `TP83`, `VH01`); `AiProduction.cs` checks altar unit training independently of barracks, prioritizes demi-heroes (`Kazzak`, `Turalyon`, `Xavius`), and trains 0-food limit-1 demi-heroes even at food cap; `gen_ai_data.py` adds Tempest Keep `n05X -> n0E7` for Sunfury (`I12`).
- **Ebon Blade, Swap Reset & Recall Cache (I6, N9, I12, N18, N36)**: added `AiApi.ResetOnSwap`, `RegisterNonArmyUnitType`, `RegisterHeroOnlyFaction`, `AddHeadquarters`, `InvalidateRecallCache`, `AddArgusNode`, and `PriorityLow`/`PriorityNormal`/`PriorityHigh`/`PriorityCritical`. Hero-only factions (Ebon Blade) bypass `AiRegroup` holding, weight heroes by level in `AiArmy.Food()`, farm allied/neutral CPs, sweep non-legend heroes in `AiHeroSkills`/`AiHeroCare`, and relocate flying Acherus near living Death Knights (`AcherusFlight.cs`). `AiTech.OnUnitChangeOwner` invalidates `AiRecall` cache on any Capital capture.
- **Diagnostics & Measurements (T1, T2, T3)**:
  - `AiNeutrals.cs` (T3): `-neutrals` (`WLAI_neutrals.txt`) + minute-30+ `NEUTRALS` section in `-dump`.
  - `AiDiag.cs` & `AiDump.cs` (T1): per-hero spell cast tracking + `HERO_SKILLS` dump section across all living heroes; offline `tools/shattered-legacies/content/check_hero_buttons.py`.
  - `AiGameStats.cs` & `tools/shattered-legacies/ai/game_stats.py` (T2): 60 s stats snapshots flushing rolling 10-minute `WLAI_stats_*.txt` (`-autodump` / `-stats on` / `-statsdump`), parsed into `timeseries.csv` and `tools/shattered-legacies/ai/measurements.csv` with `--compare`.

### Docs

- `docs/FEATURES.md`: synced folder map, Timelines §0/§4-§5, Diplomatic Accords & Faction Interactions, Void dungeons (0.83.0), Great Alliance C12 taxation, and Tools table.
- `docs/TODO.md`: removed all completed items; updated `N30` (Avatar of Sargeras — docs-only with 2026-12-12 50-minute Neutral Hostile Deathwing decision, not coded yet) and `C6` (`hgry` revert); added `N42` (`ObjectiveExpire` quest deadlines audit); kept postponed items (`N3`, `N7`, `N19`, `N20`, `N39`) untouched.
- `docs/WARCRAFT_LEGACIES_UPSTREAM.md`: logged all 0.83.0 `[SL]` code and map-data changes.

## 0.82.1 - The maintainer's notes in TODO.md

### Map

Docs only. `docs/TODO.md`: the maintainer's handwritten notes (2026-12-11) and his answers (2026-12-12):
- bugs: Azjol-Nerub's two exits too close (I20) and its messy layout -- blocked passages, the Spider Throne out of
  reach, paths that look closed but are walkable (I27); the Deadmines arena's fences badly placed -- why, and the fix
  (I21); the pass gate by the Twilight Citadel off its arch (I22); the Spider Throne destroyed by neutrals after a quest
  won it (I23, cause found); Nazjatar's waiting base shown hostile (I24); I15's cause found for the Claw of Ursoc and
  the Blackmane Warbanner (a "usable" flag without an active ability);
- Deathwing: he loses life by himself and a small life steal slows it, explained in the tooltip (I25); later, and dead
  for good (I26);
- new: a conquerable building with a unique name at Zuldazar and at Kezan for the emergency recall (N36); the
  Grizzlemaw's great stump in Northrend (N37); Ahn'Qiraj's dig as a research (N38); less gold overall (N39, needs
  thought); a CP for the Legion Stronghold for the early fallback (N41);
- decided: the Horde accord's blood elves are the Sunfury (N22); the Blood of Mannoroth's +4 damage and 4000 radius
  (N21); the Avatar of Sargeras' model, ritual and three ultimates (N30);
- the Great Alliance's old tax timing note brought up to C12.

## 0.82.0 - Bot build order & difficulty rework, Imperial Tax windows, Forsaken split & Vengeance Landing, Dalaran fallback, Hour of Madness, C6 hgry test

### Map

New objects generated by `tools/shattered-legacies/content/content_0820.py` (`Objects0820.g.cs`: `nZu0`, `hZu0`, `oZu4`), Hourglass decisions via `gen_hourglass.py` (`RZd2`/`RZc2`, `RZd8`/`RZc8`), and one-unit walking-flyer test via `walking_flyers.py --single hgry`.

- **Gates (I1, source-side fix)**: re-syncs open gate animations (`"death alternate"`) at the exact break points -- after `CinematicMode` unpauses (`CinematicMode.Ended`, `[SL]`), on owner change/rescue (`UnitTypeEvent.ChangesOwner`, `OwnerSyncDelaySec = 0.10`), and after `ANrg` morph finishes (`MorphAnimDelaySec = 0.35`, `[SL]` in `Gate.cs`). No periodic sweep added; `SetUnitPathing` remains untouched. Note: `h005`/`h00B` (Vertical Wooden Gate) were left untouched because neither `Gate1PathVerticalDeath.tga` nor `h00C` exists in stock WC3 or map imports.
- **Imperial Tax convoys & Thandol Span (C12)**:
  - Thandol Span has **no preplaced rocks at start** (10 `LTrc` removed from 4 `Doodads/` chunks and `BridgeAmbient` removed from `RockSetup.cs`, `[SL]`; `ThandolBridge.IsOpen = true` from minute 0, zero death animations). On Great Alliance truce, `ThandolBridge.Seal` places 2 gapless rows of 7 invulnerable `LTrc` rocks across the full bridge deck (`SealStartX = 15328`, `SealStepX = 128`, `SealCountPerRow = 7`, `SealRowY = { 0, 640 }`); `Open()` removes them via `RemoveDestructable`. Removed `BridgeOpensAt = 1200` (truce is pure `LongTruce = 900` before `1800` s, `ShortTruce = 600` from `1800` s on).
  - **Bot Great Alliance vote delay**: bots wait until `BotVoteAfterSec = 125` (~2:05, 1 minute after the 1:04 announcement) before voting to leave (`GreatAllianceVote.cs`).
  - **Convoy schedule & failure windows** (`GreatAllianceTaxation.cs`): `MulesPerConvoy = 5` depart every `ConvoyIntervalSec = 300` (5 min) starting at `FirstConvoySec = 300` (min 5). Each `WindowDurationSec = 600` (10 min) window requires at least `WindowRequiredArrivals = 6` arrivals (checked strictly before the next window's first convoy leaves) or `GreatAlliance.BreakByTaxFailure` breaks the alliance once with a lore announcement.
  - **Replacement Tax Mules** (`nZu0`, `ReplacementMuleCost = 100` gold, 0 food, 2 s build time): added to Stormwind Keep (`h00X`) and Stormwind Castle (`h06N`), capped dynamically to `missing` for the current window via `SetPlayerTechMaxAllowed`; bot Stormwind uses them only to replace mules that actually died.
  - **No 250-gold Tax Coin**: removed `IZg0` drop. Killing a mule pays its actual carried gold directly to an **enemy** player killer only (0 to allies/payers/neutrals).
- **Dalaran soft fallback (C11 / I13)**: real `TurningPointSource.Timeline` fallback (`DalaranFallback.cs`, Hourglass `RZd2`/`RZc2`) triggered by `ObjectiveHqLost(Violet Citadel)` so it works when Dalaran has fallen (even if Jaina is dead) and runs automatically for bots. Keeps `DalaranFaction` intact (roster price stays open in `TODO.md` as *later*), rescues Theramore via `QuestTheramore.RescueForFallback` (`[SL]`) so Jaina's Sanctum conquest activates, handles Jaina with `ForceCreate` unless permanently dead (revives if dead, creates if untrained, moves if alive), and spawns `StarterFarmers = 1` Farmer if none is within `WorkerCheckRadius = 1500`. WL's voluntary `R0A7` stays at the Violet Citadel.
- **Forsaken split always happens & Vengeance Landing (C2 / N14)**:
  - **Arthas condition** (`ObjectiveForsakenSplit.cs`, `PollIntervalSec = 3`): Sylvanas slain by Scourge permanently kills her for Quel'thalas immediately. On Arthas's path, the split waits until Scourge's `"The Culling"` completes **or** fails (e.g., Lordaeron completes `"Line of Succession"`, removing the Arthas gate); on Garithos's path there is no Arthas gate.
  - **3-minute human timer** (`BetrayalDecisionSec = 180` in `ForsakenConfig.cs`): human Quel'thalas gets a 3-minute `"Forsaken Betrayal"` timer bar to take the Hourglass choice (human becomes Forsaken, bot takes Quel'thalas). If declined, `SplitFaction.SpawnBotSuccessor` spawns a bot Forsaken on a free slot while the human keeps Quel'thalas untouched (can still take Sunfury later). Bot Quel'thalas still splits immediately.
  - **Vengeance Landing HQ** (`hZu0` at `StartX = 6784`, `StartY = 15360` in Howling Fjord): unique worker-training HQ (`utra = uZf1`, 10 food) replacing the old Northrend Altar start (`-1340, 20171`). Stays indestructible while the Forsaken do not hold Undercity, with Icecrown Citadel (`n04R`) as conquest seat (`keepTeam: true`) while enslaved (released on `Free Will`). When `QuestForsakenThrone` opens the Undercity, only the Undercity building (`hZf7`) stays indestructible (`Instance.SetVulnerableExcept`), Vengeance Landing becomes attackable, and `DungeonObjects.Undercity` becomes the Forsaken's conquerable HQ CP.
- **Twilight's Hammer -- "The Hour of Madness" (N10)**: one-time Hourglass decision (`RZd8`/`RZc8`, `HourOfMadness.cs`) gated by Deathwing awake, Grim Batol held, and `ObeliskCount = 3` **Whispering Obelisks** (`oZu4`, limit 3, built by Cultists) charged (each by `ObeliskSacrificesPerCharge = 3` sacrifices at Deepholm's circle OR holding a CP for `ObeliskCpHoldTurns = 5` turns). Single range scan from Twilight Citadel out to `max(dist(Citadel, Dalaran), dist(Citadel, DarkPortal))`; independent `MadnessChancePercent = 10`% roll on all living non-hero/non-building/non-summon/non-locust/non-cargo player units (including Twilight's Hammer), converted permanently to Neutral Hostile in batches of `MadnessBatchSize = 40` every `MadnessBatchIntervalSec = 0.1` s.
- **Walking flyers one-unit test (C6)**: added `tools/shattered-legacies/content/walking_flyers.py` and applied `--single hgry` (Gryphon Rider: `umvt = "foot"`, explicit `utar = "air"`, stock `umvh = 240`, `umvf = 90`, collision `ucol` unchanged) plus `-testkit flyers` in `TestKit.cs`.
- **Druids Ancient of Wind category (I9)**: fixed `eaow` from `UnitCategory.Flyer` to `UnitCategory.FlyingBuilding` in `DruidsObjectInfo.cs` (`[SL]`).

### Bot

- **Bot building order & site search (I9 / C7)**:
  - `AiBuildSites.cs`: Ring-0 start radius now clears the anchor building's footprint (`MinStartRadius = 256`, `RingClearancePad = 64`, `GridStep = 64`, `RingStep = 192`, `DefaultAnchorHalfWidth = 128`), and `MaxProbesPerVisit` raised `20 -> 64`.
  - `AiBuilder.cs` / `AiBuildPlan.cs`: never cache empty site lists; implemented C7 priority sequence: workers (`WantedWorkers = 2`) & hall upgrades -> hall recovery -> **1st Barracks first** -> on-demand farms when under `PLAYER_STATE_FOOD_CAP_CEILING` with headroom `< FarmHeadroom` (`12`) -> Altar (1x) -> all unit-producing military buildings (`Barracks`, `Magic`, `SiegeWorkshop`, `Specialist`, `FlyingBuilding`) to `TargetProducers = 2` each (automatically building missing buildable prerequisite buildings once) -> every other buildable non-shipyard building once -> forward expansions (`ExpandCps1 = 10`, `ExpandCps2 = 20`, `ForwardProducers = 2`). Added `FamilyCount` across upgrade chains so upgraded Ziggurats/farms/towers/halls never loop.
  - `tools/shattered-legacies/ai/check_build_data.py`: extended to audit every WL and fork `*ObjectInfo.cs` for valid building categories on worker menus.
- **Late-game heroes & army food (I3)**: kept deliberate `AiBudget = 30 + 5/CP` unchanged; excluded workers (`UNIT_TYPE_PEON`) and timed summons (`UNIT_TYPE_SUMMONED`) from `armyFood` in `AiProduction.cs`; removed `GetObjectLimit <= 0` block from `AiAltars.TryReviveAtAltar` so quest/transformed heroes revive cleanly; recorded both original and transformed `UnitType` in `PermaDead` (`AiSystem.cs`); registered Twilight's Hammer altar heroes (`Cho'gall`, `Azil`, `Ignacious`, `Feludius` -- not Deathwing) and Forsaken HQs (`VengeanceLanding`, `Undercity`) in `SlBotSetup.cs`.
- **Difficulty rework**: removed flat `-13` gold deduction (`SimpleBot.BotGoldBonus`) from `AiProduction.cs`. Bot slots now receive CP income scaled directly in `AiIncome.cs` via `AiDifficulty.GoldShareFor` (`GoldSharePct = { 100.0, 92.5, 85.0, 77.5, 70.0 }` × `FactionGoldPct`; human players including `-autopilot` always receive `1.0`). New tech cadences: `CombatIntervalSec = { 300, 450, 600, 750, 900 }` (`MaxCombatLevel = 5`), `AbilityStartCount = { 4, 3, 3, 2, 2 }`, `AbilityIntervalSec = { 90, 120, 150, 180, 240 }`. `AiTech.TechStepsFor` prioritizes `AiUpgrades.CastableFirst` (caster trainings + castable unit spells) ahead of passive upgrades. `AiDump.cs` header prints `difficulty=<Name>(<pct>%)` and per-bot lines print `bank=<g> gold=<diff%>x<fac%>`, food/ceiling/budget, altars, and builder status. `-goldN` sets `AiDifficulty.GoldShareOverridePct`.
- **Gate control & diagnostics (I1)**: `AiBotGates.cs` re-applies `"death alternate"` after stripping/restoring a gate's morph ability (`PostControlAnimDelaySec = 0.10`, no periodic sweep); `-id` reports `gate=<OPEN|CLOSED> walkable=<1|0>` on gates.
- **`-edges` colors (I2)**: `AiDebug.cs` uses three distinct stock lightning codes (`CLSB` walking, `AFOD` rock-blocked, `MBUR` portal), initializes/refreshes `AiRouteLive.CheckRocks()`, and recreates individual walking bolts when rock status changes.
- **Thandol Span dynamic rock group (C12)**: `gen_routes.py` includes the Thandol Span truce seal coordinates so `AiRouteLive.CheckRocks()` sees the bridge open at minute 0, closed during truce, and open again after truce.
- **Walking-flyer recall check (C6)**: `AiRecall.cs` checks `u.MoveType != MoveTypes.Fly` instead of `UNIT_TYPE_FLYING` so walking flyers are cliff-checked on landing.

### Docs

- `docs/TESTING.md`: added `0.82.0 checks` section and updated command reference (`-edges`, `-gold*`, `-testkit flyers`, `-taxconvoy`).
- `docs/TODO.md`: removed completed items (`Difficulty rework`, bot Great Alliance vote delay, `I1`, `I2`, `I3`, `I9`, `I13`, `C2`, `C7`, `C12`, `N10`, `N14`); kept remaining open parts of `C6` (with hero/boss flyers flagged), `C9` (Ny'alotha passage & Deepholm hills' bosses), and `C11` (roster price).
- `docs/WARCRAFT_LEGACIES_UPSTREAM.md`: logged all new `[SL]` code and map-data edits.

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
