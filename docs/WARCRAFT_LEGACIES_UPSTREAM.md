# Warcraft Legacies -- the original project ("upstream")

Shattered Legacies is a fork of **Warcraft Legacies** by the Azeroth Wars LR team:

- Repository: `https://github.com/AzerothWarsLR/WarcraftLegacies` -- the original map, its code and its map data.
- Base of this fork: WL **4.8.2** (git tag `4.8.2`, commit `baff9d5c`), the last version with the Old Gods.
- WL's own development continues on `main` / `dev` (5.x). "Upstream" in this repository always means that original
  project; nothing of it is maintained here.

This file has two parts: (1) every change the fork made to WL's own files and data -- needed to cherry-pick from WL
and to tell WL code from fork code; (2) the ledger of WL 5.x changes: ported, wanted, not wanted. The bot's hooks in WL
files are listed in `src/WarcraftLegacies.Source/Ai/WORKAROUNDS.md` (they belong to the bot's pull request to WL).

## Part 1: changes to Warcraft Legacies' code (marked `[SL]`)

`grep -rn "\[SL\]" src` finds them. The bot's own hooks (`[BOT]`) are listed in `src/WarcraftLegacies.Source/Ai/WORKAROUNDS.md` -- they stay there
because they travel with the bot's pull request.

| Where | What | Since |
|---|---|---|
| `Setup/GameSetup.cs` | `ShatteredLegaciesSetup.Setup()` call | 0.39.10 |
| `Setup/GameSetup.cs` | no game-mode vote: Closed Alliance forced at 59 s (the bot's difficulty vote uses the freed slot, W5 in `Ai/WORKAROUNDS.md`) | 0.39.1 |
| `Warcraft.Cartographer/Deserialization/AdvancedMapBuilder.cs` | map title from `Info.json` + version | 0.39.9 |
| `Warcraft.Cartographer/Deserialization/AdvancedMapBuilder.cs` | imports are packed with `\` in their names on Mac and Linux, too (otherwise the game finds none of them) | 0.89.3 |
| `Warcraft.Cartographer/Deserialization/AdvancedMapBuilder.cs`, `AdvancedMapBuilderOptions.cs`, `WarcraftLegacies.CLI/Commands/MapCommand.cs`, `Contexts/MapBuildContext.cs`, `MapCommandContext.cs` (new: `Warcraft.Cartographer/Variants/`) | `--variant patch3`: the patch 3.0 map | 0.88.3 |
| `WarcraftLegacies.CLI/Settings/MapSettings.cs`, `DefaultOptionsFactory.cs` | optional published file name per map | 0.39.9 (marked 0.52) |
| `WarcraftLegacies.CLI/appsettings.json` (no comments possible) | version, published file name `ShatteredLegacies-BotifiedRealm` | 0.39.9 |
| `GameLogic/DisplayIntroText.cs`, `GameLogic/InfoQuests.cs`, `Setup/HintSetup.cs` | fork title and notice | 0.39.9 |
| `Shared/Spells/HealingWavePlus/HealingWavePlus.cs`, `Shared/Spells/SummonUnits.cs`, `Factions/Draenei/Spells/SummonUnitsTarget.cs` | no special effect for an empty model path ("model creation failed" spam in War3Log) | 0.80.1 |
| `Setup/GameSetup.cs` (`PlayerElimination.Setup()` removed), `GameLogic/GameEnd/PlayerElimination.cs` (deleted) | no elimination at all: WL's turn-20 rule and the fork's defeat rule (`Rules/EliminationRule`, 0.53) are gone | 0.80.0 |
| `Setup/FactionChoiceDialogSetup.cs` | no Sunfury pick for the Illidari slot (Sunfury = Quel'thalas' fallback) | 0.53 |
| `Setup/FactionChoiceDialogSetup.cs`, `Factions/Dalaran/DalaranFaction.cs`, `Factions/Gilneas/GilneasFaction.cs` | no Gilneas pick for the Dalaran slot; Dalaran no longer takes Gilneas (no "The Greymane Wall", no unit replacement in `Regions.Gilneas`); `GilneasFaction(asFallback: true)` without the pick's start quests and Book of Medivh (Gilneas = Stormwind's fallback; Lordaeron's since 0.85) | 0.76.0 |
| `Objectives/IObjectiveVisit.cs` + `ObjectiveLegendReachRect`, `ObjectiveLegendInRect`, `ObjectiveAnyUnitInRect`, `ObjectiveAnyUnitReachRect`, `ObjectiveHeroWithLevelInRect`, `ObjectiveAnyHeroWithLevelReachRect` | read-only "where / who" properties for the bot's quest runner | 0.76.0 |
| `MacroTools/Legends/LegendaryHero.cs` | WL 5.0.4's localised tooltip taken, its localised `Name` NOT (desync in mixed-language games: the bots compare legends by name) | 0.77.0 |
| `Commands/Forfeit.cs` | WL 5.0.4's localised team name, the 6 votes kept (WL 5: 5, for 7v7) | 0.77.0 |
| `Factions/Ahnqiraj/AhnqirajFaction.cs`, `Quests/QuestRebuildAhnqiraj.cs` (deleted) | no "Rebuilding of Ahn'Qiraj": gate `h02U` belongs to Neutral Hostile (0.86.0 N80, replaces 0.78.0 AQ-owned gate) | 0.78.0 / 0.86.0 |
| `Factions/Lordaeron/Quests/QuestScarletCrusade.cs` | `SwapFaction.NameSlot` after the faction change (bot slot name) | 0.78.0 |
| `WarcraftLegacies.Shared/FactionObjectLimits/DalaranObjectInfo.cs`, `GilneasObjectInfo.cs` | no Gilneas Manor for Dalaran; no Dalaran houses / Violet Tower for Gilneas | 0.80.0 |
| `WarcraftLegacies.Shared/ObjectInfoRepository.cs` | Dragonmaw / Zandalari / Ebon Blade / Nazjatar / Defias / Centaur / Harpy / Dark Iron (+ its 24p troops) / Furbolg object limits (`[SL]` lines) | 0.80.0, 0.84.0 - 0.87.0 |
| `Factions/Draenei/Quests/QuestDimensionalShip.cs` | the reward text: the Exodar can fly (`[SL]`) | 0.87.0 |
| `Setup/ShoreSetup.cs`, `Factions/BlackEmpire/Quests/QuestBladeoftheBlackEmpire.cs`, `Factions/Quelthalas/Quests/QuestQueensArchive.cs`, `Factions/Skywall/Quests/QuestSubduing.cs` | the new layout (`terrain/layout_0851.py`): Zandalar's shores 2048 east / 512 south, Xal'atath's spot at The Abyss (moved into the Maelstrom's ring, +1792 / -4288), WL's Nazjatar CP is Zin-Azshari (`UNIT_N04Y_ZIN_AZSHARI`) | 0.85.1 |
| `Factions/TaurenTribes/Mechanics/LongMarchDeparture.cs` | acquires P22 (`"NPC Events"`, `EventSlot`) dynamically as `"Kodo Caravan"` instead of WL's P9 (Darkspear Tribe since 0.84.0), non-capturing & allied with Tauren's team, and resets via `LongMarchCaravan.Conclude()` (`[SL]`) | 0.85.3, 0.89.5 |
| `MacroTools/Extensions/RectangleExtensions.cs`, `UnitExtensions.cs` | idempotent `PreparedForRescue` guard + `RescuePauseDepth` / `DoublePrepareBlockedCount` counting-pause tracking on `BlzPauseUnitEx` (`[SL]`, I33 / 0.88.0) | 0.85.6 / 0.88.0 |
| `Factions/Kultiras/Quests/QuestHighBank.cs` | replaces Booty Bay + Katherine requirements with `ObjectiveControlPoint(UNIT_N00M_HIGHBANK, 0)` (Kul Tiras or ally); excludes `n00M` from `PrepareUnitsForRescue` and makes it Neutral Aggressive / vulnerable from start (`[SL]`, Item F) | 0.88.0 |
| `mapdata/WarcraftLegacies/Environment.json`, `PathingMap.json`, `ShadowMap.json`, `Doodads/-9216_-2560.json`, `Doodads/Dungeon_WailingCaverns.json`, `Units/-8192_-4608.json`, `Info.json`, `war3mapMap.blp` | `terrain/layout_0880.py` (deepened Alcaz <-> Tel'Abim ford, sculpted Wailing Caverns void dungeon, removed Durotar cave doodads CN 15757/3958, moved P9 `sloc` to Echo Isles) + full-colour 256x256 BLP1 JPEG minimap (`terrain/gen_minimap.py`) | 0.88.0 |
| `Factions/Lordaeron/Quests/QuestScarletCrusade.cs`, `Factions/Dalaran/Quests/QuestTheramore.cs`, `Factions/OrcishHorde/Quests/QuestBreakBloodPact.cs`, `Commands/QuestText.cs`, `GameLogic/InfoQuests.cs`, `MacroTools/Localization/SlText.cs`, `ChineseTranslation.ShatteredLegacies.cs` | capture `slotPlayer` before Faction swap (fixes `"Lordaeron"` hover text); synchronous `TheramoreJaina.RegisterNow` on rescue; `QuestBreakBloodPact` compatibility with start-attackable `n08U`; `-questtext off` & F9 World Chronicle help text (`[SL]`) | 0.88.1 |
| `mapdata/WarcraftLegacies/Units/-3072_22016.json`, `Units/-10240_2048.json`, `Doodads/Dungeon_WailingCaverns.json`, `Doodads/Terrain_Layout_0881_Hives.json`, `Environment.json`, `PathingMap.json`, `war3mapMap.blp` | `content_0881.py` (Scourge Boneyard CN 1600 -> `uzg1` Spirit Tower; `n08U` Southern Ashenvale CN 2307 `OwnerId 27 -> 24`) + `layout_0881.py` (expanded Wailing Caverns north wing & 109 oasis props, 29 Hive'Regal/Hive'Zora props) | 0.88.1 |
| `Factions/Skywall/Quests/QuestVortexPinnacle.cs`, `Factions/Skywall/Quests/QuestThroneWind.cs`, `Factions/Dalaran/Quests/QuestTheramore.cs`, `Factions/Dalaran/DalaranFaction.cs`, `Factions/Gilneas/GilneasFaction.cs` | exclude `nVXP`/`nTFW` from Skywall quest `PrepareUnitsForRescue`; force-claim `TheramoreIsle` (`nZh8`) on Theramore rescue; extend `QuestBookOfMedivh` level-12 bypass to all factions with `TraditionalTeam == TeamSetup.Legion` (`[SL]`) | 0.88.2 |
| `WarcraftLegacies.Shared/FactionObjectLimits/ScourgeObjectInfo.cs`, `GameLogic/InfoQuests.cs`, `MacroTools/Localization/SlText.cs`, `ChineseTranslation.ShatteredLegacies.cs`, `mapdata/WarcraftLegacies/UnitData/uaod.json` | Lord Marrowgar (`UZaa`, Scourge quest hero: 300 kills, Lich King, three capitals): initial limit `0` in `ScourgeObjectInfo`, altar entry on `uaod`, `LRAC` credit in `InfoQuests.Thanks`, `SlText` + Chinese quest/announcement texts (`[SL]`) | 0.88.3 |
| `Factions/FelHorde/Mechanics/DemonGateBuff.cs` | `Retune`: another demon, interval, count and limit without a new buff, living demons keep counting (`[SL]`) | 0.88.3 |
| `Factions/FelHorde/Quests/QuestDarkPortal.cs`, `QuestFelHordeKillStormwind.cs`, `mapdata/WarcraftLegacies/UnitData/n081.json`, `n000.json`, `n05F.json` | Demon Gates by quest: reward texts, no upgrade buttons (`content_0883.py`); Fel Death Knights 4 (`[SL]`) | 0.88.3 |
| `WarcraftLegacies.Shared/FactionObjectLimits/FelHordeObjectInfo.cs`, `IllidariObjectInfo.cs` | Executioner, Fel Death Knight, Royal Guard, Sea Witch: 6 -> 4 (`[SL]`) | 0.88.3 |
| `Warcraft.Cartographer/Deserialization/AdvancedMapBuilder.cs`, `AdvancedMapBuilderOptions.cs`, `Variants/Patch3Data.cs`, `WarcraftLegacies.CLI/Contexts/MapBuildContext.cs` | `--variant patch3` also loads optional `ItemData.patch3` and `BuffData.patch3` folders (`[SL]`) | 0.89.0 |
| `WarcraftLegacies.CLI/appsettings.json`, `MacroTools/Localization/SlText.cs`, `ChineseTranslation.ShatteredLegacies.cs`, `mapdata/WarcraftLegacies/Info.json`, `zhCN/Info.json` | Rebrand to `"Azeroth Coop: Shattered Legacies"`, published name `AzerothCoop-ShatteredLegacies`, version `v0.89.0` (N109) | 0.89.0 |
| `Setup/TeamSetup.cs`, `Setup/PlayerSetup.cs`, `GameLogic/GameEnd/PlayerLeaves.cs`, `Factions/Ironforge/IronforgeFaction.cs`, `mapdata/WarcraftLegacies/Info.json` | Brann Bronzebeard (`Explorers' League`, P18 / index 17, own force, `"19 Players"`, P15 reserved comment), leaver handoff to `SupportHero`, skip Ironforge's 3 Explorers' League quests when human plays Brann (`[SL]`) | 0.89.0 |
| `MacroTools/ControlPoints/ControlPointManager.cs`, `MacroTools/Quests/Objective.cs`, `MacroTools/Quests/QuestData.cs` | Optional static CP liberation hooks (`CaptureDamageFactor`, `ResolveCaptureOwner`), objective minimap icon RGB (`IconRed`/`IconGreen`/`IconBlue`), and `QuestData.SetEnabled(bool)` for Brann contracts (`[SL]`) | 0.89.0 |
| `MacroTools/Quests/Objective.cs` | `DisplaysPosition` may change later, `HideMarker()`: a contract whose witness has been met takes its minimap symbol away | 0.89.1 |
| `MacroTools/UserInterface/Frames/Frame.cs` | `ReleaseFocus()` (a clicked button gives the keyboard back), `IgnoreMouse()` (clicks go through a text) for the tracker | 0.89.2 |
| `Warcraft.Cartographer/Deserialization/AdvancedMapBuilder.cs`, `AdvancedMapBuilderOptions.cs`, `Variants/Patch3Data.cs`, `WarcraftLegacies.CLI/Commands/MapCommand.cs`, `Contexts/MapBuildContext.cs`, `MapCommandContext.cs` | the 3.0 data is the default for a map that has `.patch3` folders, `--variant classic` for the map without; `TitleSuffix` | 0.89.2 |
| `mapdata/WarcraftLegacies/Imports/ArtifactBackdrop.fdf` | three text templates for the tracker (`TrackerTitle`, `TrackerLeft`, `TrackerRight`) | 0.89.2 |
| `Shared/Spells/Slipstream/SlipstreamSpellLegionTeleporter.cs`, `mapdata/WarcraftLegacies/AbilityData/{A0UB,A0UC}.json` | remove unconditional `stop`/`Refund` in `OnStartCast` and switch instant `ANcl` `Ncl6` orders to `"battleroar"`/`"howlofterror"` so Legion portals work (`[SL]`) | 0.89.5 |
| `MacroTools/Commands/CommandManager.cs` | format F9 `Commands` and `Cheats & Debug` quests into grouped, readable paragraphs (`[SL]`) | 0.89.5 |
| `mapdata/WarcraftLegacies/{Environment,PathingMap}.json`, `UpgradeData/{R0AA,RZa7,RZad,RZ72}.json`, `UnitData/{h0CO,u020,u021,u022,n05A}.json` | carve Brann Void Quest Arena (`SouthVoidA`), fix `RZa7`/`RZad` icon (`BTNChaosGrunt`), fix `R0AA`/`h0CO` Tauren metadata, add AQ `RZ72` excavation brood upgrade | 0.89.5 |
| `GameLogic/InfoQuests.cs` | added `TurieL`, `ZethHolyblade` (Brann Bronzebeard), `Direfury` (Captain Marwyn), and `Araven` (Brann Gryphon) to `Thanks` (`[SL]`) | 0.89.2 / 0.89.3 |
| `MacroTools/GameTime/GameTimeDialog.cs` | `HiddenForPlayer`: hides the top-center Turn timer dialog locally for Brann so it does not cover the 3.0 talent/inventory window (`[SL]`) | 0.89.3 |
| `Factions/Legion/Quests/QuestArgusControl.cs` | N87: yellow hint and minimap ping at Legion Teleporter on completion (`[SL]`) | 0.89.2 |
| `Factions/Legion/Quests/QuestSummonLegion.cs` | N88: invoke `ArchimondeLandingEvent.LandAtSatyrnaar` right after `RescueGroup` (`[SL]`) | 0.89.2 |
| `Factions/FelHorde/Mechanics/DemonGateBuff.cs` | `Shut`: a gate sends no demons while it is true (EV-2; the sealed gate of `DemonGates`) | 0.89.1 |
| `Factions/FelHorde/Quests/QuestDarkPortal.cs` | `Opened`, `SealedTurns`: the portal can open some turns after the quest (EV-2) | 0.89.1 |
| `Factions/Scourge/Quests/QuestPlague.cs` | `Unleashed`, `SparedSites`, `ScholomanceBlocked`, `HalfControlLevels`: one thing goes wrong for the Plague (EV-1) | 0.89.1 |
| `MacroTools/Extensions/PlayerData.cs`, `MacroTools/Factions/FactionManager.cs`, `Shared/UnitTraits/InfiniteInfluence.cs` | Clear `Team = null` in `SetTeam(null)` and add `FactionManager.Unregister(Faction/Team)` for `SlotPool.Release`; add `InfiniteInfluence.ExtraVessels` list for Old Gods Whisper vessel windows (`[SL]`) | 0.89.0 |
| `mapdata/WarcraftLegacies/war3mapMisc.txt`, `mapdata/WarcraftLegacies/UnitData/{Ecen,u000,ZBFT,nglm,nemi,o01U}.json` | Boss armor column 7 (Divine -> Boss: Normal/Pierce/Magic 0.50, Siege 0.40, Chaos 0.55, Hero 1.00, Spells 0.60); 6 non-boss units moved from Divine to Hero (`check_boss_armor.py`) | 0.89.0 |
| `mapdata/WarcraftLegacies/Units/17920_-15360.json` | Temple of Atal'Hakkar (`vP31`) `OwnerId` `27 -> 24` (Neutral Hostile, capturable, N107 part 1) | 0.89.0 |
| `WarcraftLegacies.Shared/FactionObjectLimits/SkywallObjectInfo.cs` | add missing `UNIT_ELFA_BAYT_SKYWALL_FARM` (`eLFA`, Unlimited, Farm) (`[SL]`, N45) | 0.85.6 |
| `mapdata/WarcraftLegacies/Doodads/19968_0.json` | the living Maw replaces the eastern Maw of Madness doodad | 0.80.6.1 |
| `mapdata/WarcraftLegacies/Environment.json`, `PathingMap.json`, `ShadowMap.json`, WL doodad chunk files on Northrend's west coast | Scarlet Harbour: the sea grows into the void west of Northrend, the island and the ford; six rocks and a tree of WL's on the landing removed (`terrain/terrain_081.py`) | 0.81.0 |
| `mapdata/WarcraftLegacies/Environment.json`, `PathingMap.json` | the void rearranged (`terrain/void_layout_0811.py`): straight coasts in the Scarlet sea and along Kalimdor's west coast (Azuremyst / Silvermyst), the Kul Tiras flagship's interior made void (Nazjatar lies there now), the Nerubian Tunnels' mouth cut into Ahn'Qiraj's west wall, Deepholm's passage reaching Ny'alotha's west edge (both sealed by rocks of ours) | 0.81.1 |
| `mapdata/WarcraftLegacies/Regions/ExodarBaseUnlock.json`, `SlipstreamArgusOrigin.json`, `SlipstreamTempestOrigin.json`, `Regions.g.cs` | moved 384 west with the Exodar (`ExodarBaseUnlock` cut at the map's left edge) | 0.81.1 |
| `Setup/AmbianceSetup.cs` | no city sound in `ShipAmbient` (the flagship is gone; `[SL]`) | 0.81.1 |
| `Factions/Kultiras/KultirasSpells.cs` | a note only: Open Ship (`A0LM`, no unit has it) still points at `ShipInside`, which is inside Nazjatar now (`[SL]`) | 0.81.1 |
| `GameModes/GameModeExtensions.cs` | no Control Point victory (the fork's team victory, `ShatteredLegacies/Events/TeamVictory.cs`) (`[SL]`) | 0.81.4 |
| `Factions/Dalaran/Quests/QuestCrystalGolem.cs` | the Earth Golems already trained become Crystal Golems (`[SL]`) | 0.81.4 |
| `WarcraftLegacies.Shared/FactionObjectLimits/DruidsObjectInfo.cs` | `eaow` (Ancient of Wind) changed from `Flyer` to `FlyingBuilding` (`[SL]`, I9) | 0.82.0 |
| `MacroTools/Cinematics/CinematicMode.cs` | `Ended` event fired after `_pausedUnits` are unpaused so open preplaced gates re-sync (`[SL]`, I1) | 0.82.0 |
| `Shared/UnitTraits/Gate.cs` | source-side open-gate animation re-sync on `CinematicMode.Ended`, `UnitTypeEvent.ChangesOwner`, and post-morph (`[SL]`, I1) | 0.82.0 |
| `Setup/RockSetup.cs` | removed `Regions.BridgeAmbient` turn-30 rock group (Thandol Span rocks placed only during Great Alliance truce; `[SL]`, C12) | 0.82.0 |
| `Factions/Dalaran/Quests/QuestTheramore.cs` | `RescueForFallback` helper and double-rescue guard for `DalaranFallback` (`[SL]`, C11/I13) | 0.82.0 |
| `WarcraftLegacies.Shared/ObjectInfoRepository.cs` | Ethereals object limits (`EtherealObjectInfo`, `[SL]`, N13) | 0.83.0 |
| `Factions/Ironforge/Quests/QuestDarkIron.cs` | exclude Shadowforge City (`h01O`) from `PrepareUnitsForRescue` so portal stays invulnerable (`[SL]`, I19) | 0.83.0 |
| `Factions/OrcishHorde/Quests/QuestBreakBloodPact.cs` | keep Fountain of Blood name intact & guard Grom reveal watch when Mannoroth is player-owned (`[SL]`, N21) | 0.83.0 |
| `Objectives/UnitBased/ObjectiveAnyUnitInRect.cs` | `AllowAllies` (init property): a unit of a player on the same team as an eligible faction completes it too | 0.83.1 |
| `Factions/FelHorde/Quests/QuestRebuildBlackTemple.cs` | "Ash and Smoke": allied units count (`AllowAllies`); the Shadowmoon Valley CP (`n09V`) is left out of the rescued base and made Neutral Hostile / vulnerable, so it can be attacked from the start | 0.83.1 |
| `Shared/Quests/QuestTombOfSargeras.cs` | the sealed Tomb's push-out leaves buildings where they are (the Tomb <-> Argus portal at the Eye of Sargeras' spot was moved to the entrance) | 0.83.1 |
| `MacroTools/DummyCasters/AbilitySpecificDummyCaster.cs`, `GlobalDummyCaster.cs` | the flying dummy is placed with `X` / `Y` (`SetUnitX/Y`), not `SetPosition` / `CreateUnit`'s spot -- unflyable ground (0.83.2: every unwalkable cell) would move it | 0.83.2 |
| `Setup/PlayerSetup.cs`, `GameModes/GameModeExtensions.cs` | P9 (`player.Create(8)`) Darkspear Tribe / Trolls start faction on Horde team (`[SL]`, N59) | 0.84.0 |
| `Factions/OrcishHorde/OrcishHordeFaction.cs`, `OrcishHordeObjectInfo.cs` | replace troll units/Vol'jin/QuestSenjinIsles with goblin equivalents & Ratchet/Kezan quests (`[SL]`, N58) | 0.84.0 |
| `Factions/TaurenTribes/TaurenTribesFaction.cs`, `TaurenTribesObjectInfo.cs` | replace Rokhan (`QuestDarkspearChampion`) with ogre hero Mok'Morokk `OZa0` (`[SL]`, N72) | 0.84.0 |
| `Factions/Skywall/SkywallFaction.cs`, `SkywallLegends.cs`, `Quests/QuestEmissary.cs`, `SkywallObjectInfo.cs`, `Setup/SharedQuestSetup.cs` | remove Firelands units/Ragnaros/Fireland Invasion from Skywall, Emissary of Uldum, remove Blackrock `QuestRagnaros` (`[SL]`, N63/N64/N74) | 0.84.0 |
| `Factions/Draenei/DraeneiFaction.cs` | clear stale `TraditionalTeam` (`[SL]`, N74) | 0.84.0 |
| `Factions/FelHorde/FelHordeLegends.cs`, `FelHordeObjectInfo.cs`, `Quests/QuestHellfireCitadel.cs` | Warbringer O'mrogg (`OZa2`) replaces Magtheridon for Fel Horde (`[SL]`, N70) | 0.84.0 |
| `WarcraftLegacies.Shared/FactionObjectLimits/ScourgeObjectInfo.cs` | add early Acherus (`uZe0`) & Thassarian (`UZe1`) limits (`[SL]`, N71) | 0.84.0 |
| `WarcraftLegacies.Shared/ObjectInfoRepository.cs` | remove `HarpyObjectInfo`, add `SatyrObjectInfo` (`[SL]`, N60/N61) | 0.84.0 |
| `mapdata/WarcraftLegacies/UnitData/uZf3.json` | (the fork's Forsaken Graveyard) trains the Forsaken Undertaker | 0.81.4 |
| `Factions/Scourge/Quests/QuestSpiderWar.cs` | War of the Spider also asks for the Azjol-Nerub CP and hands over the Spider Throne (`[SL]`) | 0.81.2 |
| `Factions/Scourge/Quests/QuestSpiderWar.cs` | War of the Spider has no turn limit (`[SL]`) | 0.81.3 |
| `WarcraftLegacies.Shared/FactionObjectLimits/ScourgeObjectInfo.cs` | 6 crypt fiends until the Scourge hold the Spider Throne (`[SL]`) | 0.81.3 |
| `Ai/AiGates.cs`, `AiWaveTasks.cs`, `AiConfig.cs`, `AiPortals.cs`, `AiDebug.cs` | the Old Gods rift removed (the fork's bot code) | 0.81.3 |
| `mapdata/WarcraftLegacies/Units/-5120_23040.json` | Queen Nezar'Azret moved to Azjol-Nerub's Spider Throne | 0.81.3 |
| `mapdata/WarcraftLegacies/UnitData/n074.json` | Queen Nezar'Azret: 3000 hit points, Impale and Web | 0.81.3 |
| `mapdata/WarcraftLegacies/Doodads/-23552_-1536.json`, `-23552_-2048.json`, `-23552_-17408.json`, `-24064_-17408.json`, `-24064_-17920.json` | the Silithid building below Deepholm and Ahn'Qiraj's decoration at the tunnel mouth removed | 0.81.3 |
| `Factions/ScarletCrusade/Quests/QuestCrimsonCathedral.cs` | the cathedral's quest asks for Scarlet Harbour instead of Sholazar Basin (`[SL]`) | 0.81.2 |
| `mapdata/WarcraftLegacies/Units/-7168_22016.json` -> `-11264_22016.json` | the Crimson Cathedral (h09L) moved onto the Scarlet island | 0.81.2 |
| `mapdata/WarcraftLegacies/Doodads/-23552_-4608.json`, `-24064_-4096.json`, `-24064_-4608.json` | Ny'alotha's north edge: the doodads blocking the Deepholm passage's end removed, the tomb moved west | 0.81.2 |
| `mapdata/WarcraftLegacies/Environment.json`, `PathingMap.json`, `Regions/ExodarBaseUnlock.json`, `SlipstreamArgusOrigin.json`, `SlipstreamTempestOrigin.json`, `Regions.g.cs` | the void swap (void_layout_0812.py); the Exodar's regions moved with it | 0.81.2 |
| `mapdata/WarcraftLegacies/UnitData/n00E.json` | WL's Dimensional Generator gets Set Course (`AZv0`, `content/void_dungeons.py`) | 0.87.0 |
| `Setup/FactionChoiceDialogSetup.cs` | no Draenei pick: the Sentinels' slot plays the Sentinels | 0.80.0 |
| `Factions/Draenei/DraeneiFaction.cs` | fallback mode (`asFallback`: no Darkshore quest, `RepairHull` for the fallback); 0.86.1 N56: removed `QuestTriumvirate` (replaced by global `CrownOfTheTriumvirateEvent`) | 0.80.0 / 0.86.1 |
| `Factions/Dalaran/Mechanics/Waygate.cs` | `IsOperational` without a property pattern (CSharp.lua null crash) | 0.81.0 |
| `Factions/Sentinels/Quests/QuestSentinelsKillCthun.cs`, `QuestSentinelsKillBlackEmpire.cs` | own research (`RZu1` / `RZu0`) + the shared one | 0.81.0 |
| `MacroTools/Factions/Faction.cs` | `SetPlayerColor` (a successor keeps the player's colour, scoreboard included) | 0.53 |
| `Objectives/TurnBased/ObjectiveExpire.cs` | `ExpirationOffset`: deadlines of a faction that arrives mid-game count from its arrival | 0.53 |
| `Objectives/UnitBased/ObjectiveHostilesInAreaAreDead.cs` | only living creeps count (a WL bug: corpses could never die again) -- could go upstream | 0.53 |
| `Objectives/ControlPointBased/ObjectiveControlPoint.cs` | only living creeps count when a mid-game faction adds a CP quest (corpses of already-dead creeps could never die again) | 0.89 |
| `Objectives/QuestBased/ObjectiveQuestComplete.cs` | immediately complete or fail on `OnAdd` if the target quest is already `Complete` or `Failed` | 0.89 |
| `MacroTools/UserInterface/Frames/Frame.cs`, `TextFrame.cs`, `Button.cs` | optional `createContext` parameter on constructors + `ReapplySize()` helper (`[SL]`, fixes WC3 `UseActiveContext` frame collisions and `BlzFrameClearAllPoints` size reset on `TrackerPanel` / `LeaguePanel`) | 0.89.4 |
| `WarcraftLegacies.Shared/ObjectInfoRepository.cs` | registers the fork's factions' object limits (`ShatteredLegacies/FactionObjectLimits/`) | 0.54, 0.58 (Kezan Enterprise) |
| `MacroTools/UserInterface/FactionMultiboard.cs` | `ExtraLines` / `RefreshExtraLines`: extra lines under the teams (the fork's end goals, `Rules/ScoreboardLines`) | 0.59 |
| `MacroTools/UserInterface/FactionMultiboard.cs` | a fourth column, the food cap (`FoodCap` hook, `RefreshFactionRows`; set by `Rules/FoodCap`) | 0.80.5 |
| `MacroTools/UserInterface/FactionMultiboard.cs` | `HideResourceColumns` hook so non-CP factions (Explorers' League) span `WidthTeam` cleanly | 0.89.5 |
| `Objectives/TurnBased/ObjectiveExpire.cs` | `ShouldDoubleDeadline`: doubles non-entangled `< 24` turn quest deadlines (Plague-entangled Lordaeron quests and Blackrock Unification stay untouched; `[SL]`) | 0.89.5 |
| `WarcraftLegacies.Shared/FactionObjectLimits/FelHordeObjectInfo.cs` | Kul Tiras-style unit caps on Fel Horde heavy units (`nchr` 10, `owar` 8, `o01O` 6, `nbdk` 4, `odkt` 4, `nina` 3; stats and 1-food preserved; `[SL]`) | 0.89.5 |
| `WarcraftLegacies.Shared/FactionObjectLimits/TaurenTribesObjectInfo.cs`, `Factions/TaurenTribes/TaurenTribesFaction.cs` | Tauren elite choice changed to Tauren Chieftain (`vP51`) vs Ragetotem Berserker (`oZtb`); Ogre Lord (`vP52`) moved to Ogre Mound (limit 4); Rexxar's `QuestTameMammoths` unlocks `h0CO` Mammoth Wrangler (limit 4) (`[SL]`) | 0.89.5 |
| `MacroTools/Utils/RefundSystem.cs` | summoned units have no items to drop (a WL bug) -- could go upstream | 0.57 |
| `MacroTools/GameTime/GameTimeManager.cs` | `TurnTimeRemaining` (read-only, for the bot's quest timing) -- part of the bot's PR | 0.57.2 |
| `Objectives/TurnBased/ObjectiveExpire.cs` | `ExpirationTurn` (read-only, for the bot) -- part of the bot's PR | 0.57.2 |
| `MacroTools/GameTime/TurnCallback.cs`, `GameTimeManager.cs` | `ClampPastTurns`: while a faction arrives mid-game, callbacks for past turns run on the next turn | 0.57.3 |
| `Objectives/TurnBased/ObjectiveTurn.cs` | the target turn counts from a mid-game arrival (`ExpirationOffset`) | 0.57.3 |
| `mapdata/WarcraftLegacies/Info.json`, `Units/*.json` | 20 lobby slots (18 factions + `Explorers' League` P18 + fixed Computer `NPC Events` P22; hidden `SlotPool` slots P11/P14/P21 moved out of lobby and into Force 6 `"NPC"` with aligned `TechData`/`UpgradeData` masks; 187 preplaced creeps migrated from `OwnerId: 20 -> 24` via `slot_pool_0895.py`) | 0.57.1, 0.89.5 |
| `mapdata/WarcraftLegacies/Environment.json`, `PathingMap.json`, `ShadowMap.json`, `Doodads/Dungeon_*.json`, `DoodadData/DZv*.json`, `DestructableData/BZv*.json`, `UnitData/nZv*.json`, `Units/Dungeon_ControlPoints.json` | void-area dungeons copied from the 24p map (`terrain/copy_area.py`, `content/void_dungeons.py`, `docs/FEATURES.md` "Void dungeons"): the Undercity, Nazjatar, Shadowforge, the Deadmines and their CPs | 0.82.0, 0.83.0 |
| the same files + `Units/Exodar_Interior.json`, `Units/Dungeon_Content.json`, `Regions/ExodarBaseUnlock.json` and the two slipstream origins, `Regions.g.cs`, 18 `Units/` chunk files | 0.87.0: Timbermaw Hold (our Felwood glade copied into the void), the Exodar's base MOVED into the void (`terrain/exodar_move.py`, one-shot; Azuremyst's old spot is void), the dungeon creeps and Shadowforge's props (`content/dungeon_content.py`) | 0.87.0 |
| `mapdata/WarcraftLegacies/UnitData/h01O.json` | Shadowforge City gets the waygate ability (`Awrp`): the entrance of the Shadowforge dungeon, shut until it opens (`Dungeons/VoidDungeons.cs`) | 0.84.0 |
| `Objectives/UnitBased/ObjectiveHostilesInAreaAreDead.cs` | `Targets`: the creeps it counts, read by the bot (quest creeps) | 0.71.0 |
| `Factions/TaurenTribes/Mechanics/LongMarchCaravan.cs` | tells the bot the caravan's next stop (`AiApi.SetEscortGoal`, vanguard) and releases `EventSlot` ("Kodo Caravan") on `Conclude()` (`[SL]`) | 0.71.0, 0.89.5 |
| `Factions/Druids/DruidsFaction.cs`, `Factions/Sentinels/SentinelsFaction.cs` | parts of WL 5.0.4 merged by hand into the 4.8.2 files: elite research choices, Master of Nature progression, Horn of Cenarius to Cenarius, Tyrande / Maiev / Naisha dialogue (Part 2 below, bundle 1) | 0.72.0 |
| `WarcraftLegacies.Shared/FactionObjectLimits/DruidsObjectInfo.cs`, `SentinelsObjectInfo.cs` | WL 5.0.4, but Siege Ancient 6 and Redeemed Highborne 12 (WL ties 4 / 6 to quests not ported yet) | 0.72.0 |
| `README.md` (repository root) | the fork's README | 0.39.9 |

Every new faction of the fork: one line in `WarcraftLegacies.Shared/ObjectInfoRepository.cs` (first: the Forsaken). (A hook in
`Faction.Defeat()` is not needed: that function also serves the observer command, cheats and the empty-slot cleanup,
which must stay real defeats. Since 0.80.0 there is no elimination rule at all.)

**Deleted on purpose** (do not restore when cherry-picking): `.github/workflows/dotnet.yml`,
`github-beta-releases-to-discord.yml`, `github-releases-to-discord.yml` -- the fork uses no GitHub Actions and no
Discord release posts; `GameLogic/GameEnd/PlayerElimination.cs` (0.80.0, no elimination rule).

Also in the history, not fork changes: WL commits after 4.8.2 that were cherry-picked as they are (#4099 dummy casters,
#4100 balance, #4190 import file names), the western 5.0.4 port (0.69) and the hero kits / artifacts of 0.72.0 --
the ledger of every WL 5.x change (ported, wanted, not wanted) is the second part of this file.

## Part 1: changes to Warcraft Legacies' map data

JSON cannot hold comments, so every change is listed here.

| Ids | What | Since |
|---|---|---|
| `Info.json` | map name, author, description, loading screen texts (the lobby slot names are still WL's, `docs/history/TODO-archive.md`) | 0.39.9 |
| `nZh0` | the Hourglass of Fate (copy of the old `n0FB`, researches instead of an ability) -- GENERATED by `gen_hourglass.py` | 0.53 |
| `RZd1`-`RZdI`, `RZc1`-`RZcI` | one decision research and one condition tech per turning point -- GENERATED by `gen_hourglass.py` | 0.53 / 0.54 |
| `RZa1` | "Leave the Great Alliance", the southern kingdoms' vote on the Hourglass -- GENERATED by `gen_hourglass.py` | 0.80.4 |
| `RZd2`/`RZc2`, `RZd8`/`RZc8` | Hourglass decisions & conditions for Dalaran soft fallback ("Fallback: Theramore", C11) and Twilight's Hammer ("The Hour of Madness", N10) -- GENERATED by `gen_hourglass.py` | 0.82.0 |
| `nZu0`, `hZu0`, `oZu4`; `h00X`, `h06N`, `oZwe`; `Doodads/15360_0.json`, `15360_1024.json`, `15872_0.json`, `15872_1024.json` | Replacement Tax Mule (`nZu0` on Stormwind Keep `h00X` & Castle `h06N`, C12), Vengeance Landing (`hZu0`, N14), Whispering Obelisk (`oZu4` on Cultist `oZwe`, N10), and 10 preplaced Thandol Span `LTrc` bridge rocks removed -- GENERATED by `tools/shattered-legacies/content/content_0820.py` | 0.82.0 |
| ~~`hgry`~~ | C6 one-unit walking-flyer test reverted to stock flying in 0.83.0 (`walking_flyers.py` `ENABLED_UNITS = []`) | 0.82.0-0.83.0 |
| `R01Y`, `h01O`, `h07F`, `h07G`, `u020`, `u021`, `u022`, `n05A`, `o02H`, `halt`, `h01Z`, 36 Fel Horde UnitData JSONs | 0.83.0 WL object edits: `R01Y` `greq=R054` (I17); `h01O` `Avul` (I19); `h07F`/`h07G` Dark Iron prereqs (I18); `u020`/`u021`/`u022`/`n05A` `ures += RZo2` (N38); `o02H` `uabi += AZd1` (N23); `halt` `utra += hZd0` (N26); `h01Z` `utra += nZd2` (N29); 36 Fel Horde units `upgr += RZo4` (N21) | 0.83.0 |
| 20 CP Defenders (`e01Y`, `h03F`, `h03W`, `h05X`, `h09O`, `h09W`, `h0AF`, `h0AL`, `n00N`, `n0AA`, `n0B6`, `n0BB`, `n0BC`, `n0D6`, `n0DV`, `n0DW`, `nECP`, `u008`, `u01U`, `u028`), 10 CP Multishots (`A0S8`, `A0ZK`-`A0ZX`), `o00Q`/`o00N`/`o00K`/`o018`, `R070`/`R071`/`Rowd`/`Rovs`/`RZ05`, `opeo`/`o05G`, `n0B5` | `content_0882.py`: CP Defenders & Multishots add `air`; Troll regional monuments train tribe units gated by `RZbo..RZbr`; Troll research reqs (`R070`/`R071` -> `oZx2`, `Rowd`/`Rovs`/`RZ05` clear Orc reqs); `opeo` deduplicates `obea` & `o05G` moves to `(3,1)`; `n0B5` tooltip cleaned | 0.88.2 |
| `AZws`, `AZwt`, `UZwx`; `Imports/Hero_Executus.blp`; `oZc0`, `nZc0`-`nZc7`, `AZc0`-`AZc5`, `IZc0`; `AZq7`; `oZs0`-`oZs3`, `nZs0`-`nZs5`, `AZs7`-`AZsa`, `BZs2`-`BZs3`, `RZo2`-`RZo3`; `nZvt`; `RZdM`/`RZcM`, `RZdN`/`RZcN`; `RZo4`, `AZd0`-`AZd1`, `BZd0`-`BZd1`, `OZd0`, `nZd0`-`nZd3`, `hZd0` | 0.83.0 fork objects: Deathwing lifesteal (I25), Majordomo texture (I16), Ethereals (`ethereals_objects.py`, N13), Kezan Bribe (`kezan_objects.py`, N15), Satyrnaar / Recall Capitals / Grizzlemaw / AQ Dig (`content_0830.py`, N18/N27/N36/N37/N38), Legion Stronghold CP (`void_dungeons.py`, N41), Kaldorei Accord & The Horde (`gen_hourglass.py`, N22), Blood of Mannoroth / Blackrock / Void Well / Turalyon / Grim Batol Dragons (`content_0840.py`, N21/N23/N25/N26/N29) | 0.83.0 |
| `Environment.json`, `PathingMap.json`, `Doodads/Dungeon_AzjolNerub*.json`, `Doodads/Dungeon_Deadmines_Arena_0814.json`, `Doodads/-4608_-14848.json`, `-2048_-7168.json`, `5120_18432.json` | 0.83.0 terrain & doodads: Azjol-Nerub Gate Hall +1280 east & pathing cleanup (I20/I27), Deadmines Arena flat enclosure (I21) via `void_layout_0822.py`; replaced static doodads `ZSrb`/`D038`/`B00W` for N36/N37 | 0.83.0 |
| `nbfl` (`uabi` + `AZo2`, new info ability "Fountain of Blood"); `PathingMap.json`, `Doodads/Dungeon_Deadmines.json`, `Dungeon_Deadmines_Arena_0814.json`, `Dungeon_NerubianTunnels.json`, `5120_18432.json`, `Terrain_Void_0831.json` | 0.83.1: the Fountain of Blood's tooltip (`content_0831.py`); the bigger Deadmines arena, the closed Deadmines / Ironclad fence, the rocks at the Nerubian Tunnels' Azjol-Nerub end, the Grizzlemaw stump `B00W` restored (`void_layout_0831.py`). Fork objects changed by `content_0831.py`: `oZs1` / `oZs2` (`upat` ""), `hZk1` (trains `oZke`), `AZq7` (Bribe tooltip) | 0.83.1 |
| `PathingMap.json` | 0.83.2: every unwalkable cell also unflyable (0x04; 0.83.3: no marker bit -- War3Net takes only known bits) -- flyers follow the ground (`unflyable.py`) | 0.83.2, 0.83.3 |
| `Info.json`, `Units/-8192_-4608.json` | 0.84.0 (N59): P9 (`Id: 8`) Darkspear Tribe player slot, Horde force bit 8, start location (`sloc` at Sen'jin `(-8832, -4928)`), aligned tech/upgrade bitmasks | 0.84.0 |
| `HZa0`, `UZa4`-`UZa6`, `UZa8`, `OZa0`-`OZa3`, `NZa0`, `hZo0`-`hZo1`, `oZo0`, `nZo0`, `nZa1`-`nZa6`, `eZo0`-`eZo1`, `eZa2`-`eZa5`, `AZa0`-`AZa4`, `RZa2`-`RZa6`; `RZdP`/`RZcP`, `RZdQ`/`RZcQ`, `RZa7`-`RZar`; WL UnitData/AbilityData edits (`obar`, `osld`, `obea`, `oalt`, `opeo`, `otal`, `ls05`, `n078`, `swSS`, `n05A`, `N00D`, `o02V`, `u01N`, `Nmag`, `uZf0`, `nZc6`, `hZi9`, `oZs0`, `HZn0`, `oZx3`/`4`/`6`/`7`, `OZxi`, `hZx1`; `Slo3`/`S000` + 17 flyers `ucar`/`utar` via `flyer_transport.py`) | 0.84.0 Timeline Direction objects, Neeru Fireblade (`OZa3`), naval flyer transport (`flyer_transport.py`, `AZa4`), and Hourglass temptation/fallback researches (`tools/shattered-legacies/content/timelines_084.py`, `gen_hourglass.py`); removed obsolete Harpy & Lordaeron/Scarlet->Gilneas JSONs (`RZdJ`/`RZcJ`, `RZdL`/`RZcL`, `RZdF`/`RZcF`, `OZj6`/`7`/`a`/`b`, `nZj3`-`5`, `RZj0`-`1`) | 0.84.0 |
| `Environment.json`, `PathingMap.json`, 52 WL doodad chunk files, `Doodads/Dungeon_NerubianTunnels.json`, `Doodads/Terrain_Layout_0851_BE.json`, `Doodads/Terrain_Layout_0852.json` (new), `Units/Uldum_TitanGuards.json` (new) | 0.85.2 layout fixes (`terrain/layout_0852.py`, one-shot): Un'Goro's rim back as before 0.85.1 + its wall's gaps closed with its own trees / rocks, Zin-Azshari's round shallows, Tel'Abim's yard, the Vault of Y'Shaarj's way and tomb, the Nerubian Tunnels' seal behind the Ruins of Azj'Aqir, titan construct guards | 0.85.2 |
| `AbilityData/SNin.json` (`aher` 1), `UnitData/u01N.json` (`utra` without `UZa8`), `Units/-8192_-4608.json` (P9 `sloc` -> Spitescale Cove -5880,-3430), 7 `Units/` chunk files round Un'Goro (15 creeps -> `nZh5`/`nZh6`/`nZh7`), `Doodads/Terrain_Layout_0853.json` (new: four `D00Z` round chained Magtheridon) | 0.85.3: Mal'Ganis' Inferno is a hero ability (its level 10 requirement holds again), Varimathras off the Legion's altar (the Forsaken's), the trolls start at Spitescale Cove, Un'Goro's fire elementals, Magtheridon's pillars (`content/fixes_0853.py`, `terrain/layout_0853.py`, `content/timelines_084.py`) | 0.85.3 |
| `nZh5`-`nZh7` (Ember / Fire / Magma Elemental), `nZh8` (Theramore Isle CP); `nZt0` (`uabi`: Plunder + ten spells), `RZx0` (`gnam` "Quest Completed: The Empire Reborn") | 0.85.3 fork objects (`content/fixes_0853.py`, `content/void_dungeons.py`, `content/content_0814.py`) | 0.85.3 |
| `Environment.json`, `PathingMap.json` (Nazjatar's gate: 650 cells deep -> shallow), 6 WL doodad chunk files (the aqir tunnel's BRcr / D02O removed, 17 sea-floor doodads back), `Doodads/Terrain_Layout_0855.json` (new: the prisoners' pillars) | 0.85.5 placement fixes (`terrain/layout_0855.py`, one-shot) | 0.85.5 |
| `UnitData/U00A.json`, `AbilityData/A0T5.json`, `AbilityData/A056.json`, `UnitData/Uwar.json`, `UnitData/u00G.json`, `UnitData/nZx0.json`, `Doodads/Terrain_Layout_0855.json`; fork objects `uZab`-`uZad`, `nZad`-`nZaf`, `hZa3`-`hZa4`, `AZab`, `AZai`, `AZao`, `AZav`-`AZaz`, `AZbu`-`AZbz`, `AZc6`-`AZcd`; `Imports/war3mapImported/{LordaeronMarwyn,EvilMarwyn}.mdx` | `content_0893.py`: Rivendare speed `270->290`; N87 `A0T5` `"Argus Incursion"->"Argus"`; `A056` *Call the Captains* (`ANcl` 4 levels); N89 recall buttons on `Uwar` & `u00G`; Spider Throne Crypt Lord / Vizier / Seer / Warrior roster on `nZx0`; Falric & Marwyn units/abilities + Direfury models; Magtheridon pillars moved to Hellfire Citadel `(240, -26152)` | 0.89.2 |
| `Imports/war3mapImported/Hero_Executus_Fixed.{blp,mdx}`; `UnitData/{UZz0,UZa5,o00G,n03F,ogru,o00A,oshm,vP51,oZtb,vP52,otau,okod,owyv,o006,otbe,otnt,otwl,othl,otwc,h0CO}.json`; `AbilityData/{AZtb,AZtc,AZtd,AZte}.json`; `UpgradeData/RT02.json` | `content_0895.py`: fixed white Majordomo/Hakkar model (`Hero_Executus_Fixed`), buffed Orcish Horde (`o00G`/`n03F`/`ogru`/`o00A`/`oshm`) & Tauren Tribes (`vP51`/`otau`/`okod`/`owyv`), added Tauren Elite Ragetotem Berserker (`oZtb` + `AZtb`..`AZte`), moved `vP52` to `o006`, added `h0CO` Mammoth Wrangler to `otbe` | 0.89.5 |
| `nZb0`, `nZb2`, `nZt2`, `nZh4`, `HZg2` | 0.85.6 fixes (`content/content_0856.py`): Nazjatar `nZb0` `ufma=20` & `nZb2` `udep=nZb0` (I33 BALANCE), Defias `nZt2` `ufma=60` (N45 BALANCE), fixed `umdl` on `nZh4` (`IllidanEvil`) and `HZg2` (`UndeadArthas`) | 0.85.6 |
| `UZa1`-`UZa3`, `AZs1`-`AZs5`, `BZs1`, `RZs1` | Sylvanas' three phase heroes, their new hero skills, the Ghostform buff, the condition "Sylvanas reaches level 6" -- GENERATED by `tools/shattered-legacies/content/forsaken_heroes.py` | 0.54-0.57 |
| `?Zf?` (91 objects) + 27 model files | the Forsaken tree copied from the 24p map -- GENERATED by `tools/shattered-legacies/content/import_24p.py`; every object in `Content/SL_OBJECTS.md` | 0.55 |
| ~~`n0FB`, `AFB1`~~ | the old "Fallback" building and its ability "Begin the Fallback" -- **removed in 0.53** | 0.39.1-0.53 |
| `?Zy?` (21 objects) + `oZt0`-`oZta`, `AZt0`, `RZt0-4` | the Ashtongue Deathsworn: 24p draenei copies (`import_24p.py`, set `ASHTONGUE`) and hand-made temples, fel-tainted / purified sites, food supply, Purify, conditions (`ashtongue_objects.py`) | 0.63, 0.64 |
| `oZq0`-`oZq5`, `?Zr*` (21 units), `RZr*` (21 conditions) | the Refugee Slave Camps, their refugee units and "No refugees from X yet" -- GENERATED by `tools/shattered-legacies/content/kezan_objects.py` | 0.60 |
| `RZko` Oil Refining, `hZq0` Oil Refinery, `AZq1` Refine Oil, `AZq0` Detonate | the Kezan Enterprise's oil and bombers -- GENERATED by `tools/shattered-legacies/content/kezan_objects.py` | 0.59, 0.61 |
| `?Zk?` (70 objects since 0.59: + the Trading Center, Trading Zeppelin, Trader) + 8 model / icon files | the Kezan Enterprise's tree copied from the 24p map's goblins -- GENERATED by `tools/shattered-legacies/content/import_24p.py` (set `KEZAN`); every object in `Content/SL_OBJECTS.md` | 0.58 |
| goblin buildings and units (`o03L`, `o03O`, `o03P`, `o03Q`, `o03S`, `o04M`, `o05T`, `h04Z`, `h08Y`, `h091`, `h09I`, ...) | Kezan Enterprise 0.39.6-0.57: train lists, oil supply, trading center -- since 0.58 / 0.59 WL's creep versions again (the fallback replaces the preplaced ones by the `?Zk?` copies; the creep market of `o04M` is gone) | 0.39.6-0.39.8 |
| every hero in `UnitData` (148 files: ids starting with a capital letter) | `ufoo` = 0 -- heroes cost no food (`tools/shattered-legacies/content/food_rules.py`) | 0.80.5 |
| every control point with "Provides +3 food while held." (181 files) | `utub`: also names the food cap rule (`food_rules.py`) | 0.80.5 |
| `AGAB`, `I006`, `A0BT` | Book of Medivh: third ability "Guardian's Abjuration" (0.39.9); 0.80.4: inside the book's spell book `A0BT` (spell list `A00J,AGAB`, 2 spells; `AGAB` a unit ability at button 3/0) instead of on the item, where WC3 never let it be cast | 0.39.9 |
| `IZh1` | Hammer of Twilight: the Twilight's Hammer's artifact (quest "The Hammer of Twilight", was Thunderfury -- Ironforge's) -- hand-made, copy of `I00Z` with +20 damage (`AItx`), +3 all stats (`AIx5`), +300 life (`AIl2`) | 0.72.0 |
| `A000`, `A00Y`, `R003`, `RZ02`, `n00K` back to their 4.8.2 data; `AZo0` (Frenzy), `AZo1` (Teleport, Sea Witch), `RZo0` (Improved Frenzy, requires `ofrt`), `RZo1` (Blademasters) = WL 5.0.4's objects under fork ids; references in `orai`, `ogru`, `n03F`, `o00G`, `o079`, `obar`, `ostr`, `ofrt`, `ogre`, `o01B`, `o02D` | ID collisions of the 0.69 port (Part 2 below) | 0.73.0 |
| `Units/-2560_-8704` (Darkspear Isles CP removed), `-8704_-3072` (3 razormanes removed), `-8704_-2560` (removed: its only creep) | the orc start in Durotar without WL 5's island CP and the razormane camp | 0.73.0 |
| `A0E0`, `A0E1`, `A0E3`, `B0DS`, `n0DS`, `DoodadData/XOcs` (WL 5.0.4); `Units/9216_4608` (new: the Power Generator at 9216,4736); `h022` builds `n0AO`; `h02D` + `A16B`; `h02N` researches `RDTP` | bundle 2, Dalaran (Shield, Way Gates, caster teleport) | 0.73.0 |
| `oZt0`-`oZt9` + "upap" / "ucol" (placement and collision of the building each copies; `ashtongue_objects.py`) | the Ashtongue's sites stand on their spot (were pushed away by CreateUnit) | 0.74.0 |
| `RZn0` (new: Quest Completed: Wrath of the Wild, WL 5.0.4 `R05A`); `e012` upgrades `RZn0` instead of `R05A`; `UpgradeData/YB01` removed; `A0FP` without requirement | bundle 3, Night Elves | 0.74.0 |
| `Info.json` MapDescription, LoadingScreenText (the maintainer's lobby / loading texts) | new texts | 0.75.0 |
| 74 objects from WL 5.0.4 (fork never touched them: gates, buildings without `R013`, `U00R`, `e014`, `e01X`, `n0D6`, `o029`, `swSS`, `A12J`, ...); `R013` / `R00J` dropped from 10 more (`audit.py`) | WL 5.0.4 data fixes | 0.77.0 |
| `*Data.zhCN/` (3,607 files), `zhCN/Info.json`, `zhCN/buildtext.json` | Chinese object text and lobby text -- GENERATED by `localization/build_overlays.py` from WL 5.0.4 (except `zhCN/`) | 0.75.0 |
| `TP49`, `A14Q`, `A01F`, `A10N`, `A0YX`, `ZBST`, `A10M`, `MD28`, `ZBIM` (0.71.0); `A14K`, `A01D`, `A159`, `A15R`, `A16K` (0.72.0) | `Ncl6` (Channel order string, every level) changed from a stock unit-target / no-target order to a point / no-target one the bot's script orders are not refused for (`docs/history/CHANGELOG-bot-0.34-0.79.md` 0.71.0, 0.72.0; `tools/shattered-legacies/ai/gen_spells.py` checks) | 0.71.0, 0.72.0 |
| `Units/-10752_-10240`, `-11264_-10752`, `-11776_-10240`, `-12288_-10752`, `-13312_-9728` removed; `-12800_-8704`, `-13312_-8704` added | Long March route creeps as in WL 5.0.4 | 0.70.3, 0.71.0 |
| ~~`n1A0`-`n1B2`, `A1HG` / `B1HG`~~ | the fork's 13 extra CPs and the four 100-gold CPs -- **removed in 0.46.2** (WL's CPs again) | 0.39.4-0.46.2 |

**ID rule (0.53):** new objects of the fork get an id with **`Z` as the second character and a lowercase letter as
the third** (`nZh0`, `RZd1`, `AZa1`, heroes `HZa1` / `OZa1` / `UZa1` / `EZa1`). The World Editor never generates
lowercase letters, and WL's own hand-made `?Z??` ids (`AZ2A`, `AZ3A`, `RZ02`, `RZZL`) use digits and capitals there,
so a WL object cherry-picked later cannot collide. (0.52 said "`Z` second" only -- `RZ02` showed that is not enough.)
Objects taken from the 24p map (`mapdata/WarcraftLegacies24p/`, part of WL 4.8.2) always get such an id: ~385 unit ids
exist in both maps as DIFFERENT objects.

## Part 2: WL 5.x into Shattered Legacies (ledger)

The fork stays on Warcraft Legacies **4.8.2** (`baff9d5c`). Changes from WL 5.x come in **by cherry-pick only**.
This file is the ledger: what WL changed after 4.8.2, what is ported, what is wanted next, and what the fork does
**not** want (decided by the maintainer). Update it with every port.

- WL source compared: `main` **5.0.4** (`a0c73082`, 2026-10-07) and `dev` (`ed63e89a`). The 4.8.2..dev range has 94
  commits; 5.0 came to `main` as one squashed merge (#4196), so compare against `dev` for the single PRs.
- How to compare: for each file a WL PR touched, compare the blob hashes of WL 4.8.2, WL 5.0.4 and the fork:
  fork == 5.0.4 -> ported; fork == 4.8.2 -> not ported (safe to take WL's file); fork differs from both -> merged by
  hand / fork changes, read the diff; missing -> not ported.
- Compile check without NuGet: `tools/shattered-legacies/compile_check.sh` (0.72.0).

### Decisions (maintainer, 2026-11-24)

| Topic | Decision |
|---|---|
| WL 5 removes Black Empire, Ahn'Qiraj, Skywall | **Not wanted.** The fork keeps the Old Gods and Skywall. |
| Great War 7v7, forfeit at 5 votes (#4188) | **Not wanted** (follows from the above; the fork stays 8v8 / its own teams). |
| South Kalimdor guard (#4126 `SouthKalimdorGuardSystem`: pushes everyone out of south Kalimdor until turn 15) | **Not wanted** -- the Old Gods live there. |
| Sulfuron Spire hidden in Ashenvale (#4109) | **Not wanted** -- the fork uses it for Skywall's Fireland Invasion. |
| `AhnQirajSetup` (5.0.4 hotfix: Gates of Ahn'Qiraj and C'Thun invulnerable) | **Not wanted** -- Ahn'qiraj is a faction here. |
| Orc island opening (Countdown to Extinction, Sea Witch assault, troll rescue, ship repair peons) | **Not wanted** -- 0.69 chose the Durotar mainland start ("Build Orgrimmar"). |
| WL 5 Kezan rework | **Not wanted** -- the fork restored its own Kezan (0.69). |
| Sentinels-only lobby choice (#4178) | **Done differently (0.80)**: Sentinels are the only START; the Draenei keep their terrain and are the **Legion's fallback** (since 0.87.0 the Exodar flies; see below). |
| Ironforge "Secrets of Uldum" artifact pool (Demon Soul, Gloves of Ahn'Qiraj, Thunderfury, Fandral's Flamescythe) | **Unchanged (WL).** The Twilight's Hammer gets a replacement instead (0.72.0: Hammer of Twilight). |

### Ported

| What (WL PR) | Fork version | Notes |
|---|---|---|
| Orcish Horde + Tauren Tribes rosters, quests, art, unit abilities, Thrall (Elemental Convergence), Magatha, Rexxar, Roots of the World, rebuilding Orgrimmar, the Long March (#4119-#4194) | 0.69 western port (`c1293066`) | the orc start is the fork's mainland one |
| 5.0 balance data (#4100 Vampirika, most of #4189) | 0.69 | ability / unit files identical to 5.0.4 |
| Choice dialog desync (#4192) | own fix | the fork's `ChoiceDialogPresenter` creates the buttons on every client |
| Long March creep layout | 0.70.3, 0.71.0 | hill archers removed, Thousand Needles / leg-two camps as in 5.0.4 |
| **Bundle 1 -- hero kits and artifacts** | **0.72.0** | 0.69 had ported the hero DATA without the code: 13 buttons did nothing |
| -- Tyrande: Lunar Sanctuary (#4149, crash fix #4182) | 0.72.0 | |
| -- Naisha: Glaive Trap, Watcher's Focus (#4151) | 0.72.0 | replaces Quick Knives in the hero-trait list |
| -- Priestess of the Moon elite: Light of the Goddess, Mass Wind Walk, Elune's Protection, Moonlit Arrows (#4191, hotfix 5.0.4) | 0.72.0 | Wind Walk moved from Archers / Huntresses to her (unit data) |
| -- Warden elite: Spirit of Vengeance trait; Vault of the Wardens rework (#4176) | 0.72.0 | |
| -- Sentinels elite choice Priestesses (RV01) / Wardens (RV02), hero levels (#4181), Tyrande / Maiev / Naisha dialogue (#4179) | 0.72.0 | bots research RV01 |
| -- Anasterian: Sunfire Barrage (#4152) | 0.72.0 | old Phoenix data files left in place (unused) |
| -- Rivendare: Corruption Mine (#4155) | 0.72.0 | replaces Death's Advance in the hero-trait list |
| -- Cenarius: Tree of Renewal, Lord of the Forest, Master of Nature progression (#4163) | 0.72.0 | |
| -- Heartwood Ancient: Undying Grove, Spirits of the Forest, Root Tap; Keeper: Living Wall; Druids elite choice Keepers (RK01) / Heartwood (RK02) (#4174, #4158) | 0.72.0 | bots research RK01 |
| -- Malfurion: Emerald Dream, Seed of Rebirth (#4150, #4165) | 0.72.0 | |
| -- Antonidas: Arcane Cataclysm (#4156) | 0.72.0 | Dalaran Shield: bundle 2 (0.73.0) |
| -- Artifacts: Soulseeker (Kel'Thuzad), Gorefiend's Truncheon (Teron), Bow of Elune's Grace (Tyrande), Horn of Cenarius restores mana and goes to Cenarius (#4183) | 0.72.0 | |
| **Bundle 2 -- Dalaran** | **0.73.0** | |
| -- Dalaran Shield + Power Generator, tidy-up (#4103, #4129) | 0.73.0 | 5.0.4 versions (dev's later cooldown / cancel changes not taken); the generator stands at WL 5's spot (9216,4736) in the fork's 4.8.2 city |
| -- Clickable Dalaran Way Gates (#4087) | 0.73.0 | data was already in (0.69); bot support: `AiPortals.AddDalaranGates` (owner + allies use an operational pair; bots do not build gates) |
| -- Dalaran caster teleport (#4185) | 0.73.0 | `RDTP` at the Hall of the Arcane, Teleport on Geomancers |
| **Bundle 3 -- Night Elves** | **0.74.0** | |
| -- Immortality regions, `WorldTreeProtection`, save once (#4184) | 0.74.0 | `YB01` removed as in WL 5; `A0FP` (fork-only Haste, unused) loses its requirement |
| -- Druid quest Wrath of the Wild, Siege Ancient limit 4 (#4172) | 0.74.0 | research under the fork id `RZn0` (WL 5: `R05A`, a collision) |
| -- Return to the Fold: Redeemed Highborne 6 (+6), texts (#4189) | 0.74.0 | |
| -- Druids / Sentinels income 190 / 195, intro texts (#4189) | 0.74.0 | intros: Old Gods and the fork's Feathermoon added |
| **Bundle 4 -- hotfix sync and Chinese** | **0.75.0** | |
| -- 5.0.1 (#4198): Boralus quest expires at turn 11 (was 8); scoreboard team names (`Team`) | 0.75.0 | Violet Citadel neutral passive: the fork had it already |
| -- client language lobby bug (#4199): `FactionManager`, locale merge / string table, tooltip migration | 0.75.0 | data parts (o006, vP53, RT14, the Tauren dream catcher model) were already in |
| -- 5.0.4 (#4203): Kil'jaeden's Command counts a destroyed Nordrassil; Redeemed Highborne Adept Training in the Sentinels' limits | 0.75.0 | the fork's Kil'jaeden's Command (4.8.2 shape: Scourge / Druids / Ahn'Qiraj) got the same rule for its capital target; Elune's Protection, Stonemaul altar, Orgrimmar Outskirts, Siege Ancient requirement, Arcane Annihilator limit were already in |
| -- Spell Conduction checks at damage time, no buffs (#4080, Ahn'Qiraj); tentacle attacks skip the primary target (#4097, Old Gods) | 0.75.0 | |
| -- Chinese: runtime table (#4146), object-text overlays and multilingual build (#4147, #4157), `-language zh` | 0.75.0 | from the maintainer's add-on (made on 0.68); overlays rebuilt for this map by `localization/build_overlays.py` (`docs/LOCALIZATION.md`) |
| -- credits list of WL 5.0.4 | 0.75.0 | in the fork's credits quest |

Fork deviations inside bundle 1 (deliberate):
- Bot order strings (Ncl6) changed so the bot's script orders are not refused: Sunfire Barrage `shockwave`,
  Lunar Sanctuary `blizzard`, Lord of the Forest `earthquake`, Undying Grove `monsoon`, Elune's Protection
  `thunderclap` (players cast them as before).
- Siege Ancient limit stays 6 and Redeemed Highborne 12: WL 5.0.4 ties 4 / 6 to "Wrath of the Wild" and the reworked
  "Return to the Fold" (not ported, bundle 3).
- Not ported with the kits: WL's `InfoQuests` texts, Druids / Sentinels income (190 / 195) and intro texts, Cenarion
  Hold given to Neutral Passive (5.0.4 `DruidsFaction`), the Immortality regions (bundle 3).

### Wanted, not ported yet

| Bundle | What (WL PR) | Interacts with | Notes |
|---|---|---|---|
| open | Cenarion Hold to Neutral Passive, invulnerable (5.0.4 `DruidsFaction`) | Druids vs Ahn'Qiraj | WL 5 empties southern Kalimdor; here Cenarion Hold is the Druids' outpost in Silithus -- **maintainer to decide** |
| not wanted | Feathermoon opens at turn 15 (`SouthKalimdorGuardSystem.UnlockTurn`); Feathermoon buildings at full life (5.0.4) | -- | follows from "South Kalimdor guard: not wanted"; the fork's rebuild objectives (and the damaged buildings) stay |
| not wanted | `AhnQirajSetup` (5.0.4: Gates of Ahn'Qiraj and C'Thun invulnerable) | -- | decision of 2026-11-24 |
| parked | Earthmother's Cradle (#4168, Tauren reward) | Skywall (Shimmering Flats, Firelands) | design review first |

Not from WL 5 but often named with it (fork roadmap): Dark Trolls / Hakkar (24p), the Quel'Thalas split, Sunfury
balance.

### Audit 0.77.0 (`tools/shattered-legacies/upstream/audit.py`)

Three-way against WL 4.8.2 (base) and WL 5.0.4, after 0.77.0:

| | object data | C# code |
|---|---|---|
| aligned with 5.0.4 | 3,792 | (the rest) |
| WL 5 changed, fork untouched ("take") | 0 (74 taken in 0.77.0) | 50 -- all left on purpose, below |
| both changed | 20 -- the fork's Ncl6 order strings (bot casting, 0.70), the orc fork ids (0.73), Grim Batol (Twilight), `e012` (`RZn0`), Warsong's War Camp / Kezan's Scrapyard | 48 -- hand-merged files (fork rules, bundles 1-4) |
| fork-only change | 16 (Ncl6 orders, Kezan units, Book of Medivh item) | 18 |
| ID collision | 6 (table below; `A01D` = WL 5's Lunar Sanctuary, taken in 0.69) | -- |
| gone in WL 5, kept here | 376 (Ahn'Qiraj, Black Empire, Skywall, Frostwolf / Warsong leftovers ...) | 74 |
| new in WL 5, missing | 9: the Tauren Tribes' WL 5 buildings (`OTBE`, `OTHL`, `OTKO`, `OTNT`, `OTSL`, `OTWC`, `OTWL` -- Earthmother's Cradle, #4168), the vertical wooden gate (`h009` ...), `Augh` | 8: Earthmother's Cradle, South Kalimdor guard, `AhnQirajSetup`, Sulfuron Spire setup, `CheatBenchmark`, the 24p project |

Code left on purpose ("take" but not taken): the dead Frostwolf / Warsong files (the fork plays the Orcish Horde);
generated War3Api stock classes; WL 5's Spanish table (entries removed); 7v7 (`TeamSetup`, `GameModes`, `Forfeit`'s 5
votes -- only its localised team name was taken); `FelHordeObjectInfo` (WL 5's renamed constants); Draenei
(`DraeneiLegends`, kept as they are); Feathermoon and the rocks / turn research of the South Kalimdor guard; the
Illidari's WL 5 Kil'jaeden's Command; Kezan ambience; the Darkspear Isles shore; WL 5's vertical gate and Old Gods unit
types; `NeutralLegends` (C'Thun / N'Zoth as neutral legends -- here they belong to factions); `IronforgeSpells` (needs
WL 5's shared Stormbolt).

### ID collisions of the 0.69 port (repaired in 0.73.0)

WL 5 reused the ids of objects it removed (Ahn'Qiraj, Skywall). This map still has those objects, so a WL 5 object
under such an id overwrites one of ours. The 0.69 port did that five times; 0.73.0 restored the 4.8.2 data and gave
WL 5's objects fork ids. **Also check every id a ported quest or unit REFERS to** (`R05A`, 0.74.0). **When porting from WL 5: map these ids, and check every other `M` (modified) object file
for a changed base / name before copying** (the remaining ones -- `A01D`, `A09Q`, `n049`, `o006`, `ocat`, `owyv` --
are harmless: same role or a dead faction).

| WL 5 id | WL 5 object | This map's object (4.8.2, restored) | WL 5 object here |
|---|---|---|---|
| `A000` | Frenzy (Orcish Horde) | Shifting Sands (Ouro, Ahn'Qiraj) | `AZo0` |
| `A00Y` | Teleport (Sea Witch) | Frost Bite (Neptulon, Skywall) | `AZo1` |
| `R003` | Improved Frenzy | Progenesis (C'Thun) | `RZo0` (requires `ofrt`, not WL 5's `o02S`) |
| `RZ02` | Blademasters | Shadow Weaver Adept Training (Ahn'Qiraj) | `RZo1` |
| `n00K` | Darkspear Isles (CP of the island start) | Tunnels of Ahn'Qiraj | not used (no island start) |
| `R05A` | Quest Completed: Wrath of the Wild (Druids) | Quest Completed: The War of the Shifting Sands (Druids' C'Thun quest) | `RZn0` (0.74.0; found with bundle 3 -- the 0.69 port had kept 4.8.2's file) |

### The Draenei (The Exodar) -- from start to fallback

**Done (0.80.0 - 0.87.1).** The Draenei are no lobby start any more: the Sentinels' slot plays the Sentinels only
(`FactionChoiceDialogSetup`), and the Draenei are the **Legion's fallback** (`Timelines/Factions/Draenei`), conquered
through the Exodar's bridge. 0.87.0: the Exodar is a ship that flies (`docs/FEATURES.md`, "Void dungeons"); 0.87.1: no second
fallback for them (the "Draenei of Shattrath" placeholder is gone) and no preplaced shipyards in the Exodar.

Superseded by that (0.87.1): Maiev's Watchers as the fallback "for both" (Maiev is on hold), The Triumvirate (D15) as a
decision (it is a Draenei quest), and the 0.72.0 candidates for the Draenei's master (the Druids -- replacing the
"Dream trees" placeholder -- or Gilneas). Still to check: the Exodar's hero types carry Druids suffixes (`E01I`
Ageless One, `E01J` High Shaman) -- harmless, but confusing in the editor.

### Test plan for a port bundle

One build per playtest: one content bundle + bot changes (bot changes have switches and are read from the dumps).
A bundle is checked in a short session with the debug command **`-testkit`** (0.72.0; only where the bot's control
commands work, never in a release build): `-testkit` spawns the bundle's heroes (level 10, full mana) and elite
units, `-testkit items` the new artifacts, `-testkit foes` eight hostile footmen to cast on. `ShatteredLegacies/Testing/TestKit.cs`
holds the lists -- update them with each bundle.
