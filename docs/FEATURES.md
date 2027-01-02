# Shattered Legacies -- the map's own features

What this fork adds to Warcraft Legacies 4.8.2 and where its code is: layers, folder map, the building blocks to
reuse, the timelines (fallbacks and other turning points) and the void dungeons. The bot is documented in
`src/WarcraftLegacies.Source/Ai/README.md`; changes to Warcraft Legacies' own files are listed in
`docs/WARCRAFT_LEGACIES_UPSTREAM.md`.

## Layers

```
Shattered Legacies (ShatteredLegacies/)  --AiApi only-->  bot (Ai/)  -->  WL 4.8.2
```

- This code may use the bot, but only through `WarcraftLegacies.Source.Ai.AiApi`. The bot never uses this code and
  contains no fork content, so `Ai/` can be copied into a WL branch as it is (a pull request = `Ai/*.cs` + the `[BOT]`
  hooks). `python3 tools/shattered-legacies/ai/check_refs.py` enforces both directions (LAYER, API).
- Shattered Legacies follows WL's own patterns wherever it can: `Faction` subclasses for new factions, `QuestData` for
  turning points, `FactionChoice` for picks, `ObjectInfo` for object limits, WL's rescue rectangles for hidden bases
  ("Timelines" below). Shattered Legacies code then reads like WL code, and cherry-picks work both ways.
- WL is extended by **events, not edits** (`FactionManager.FactionRegistered`, `Faction` events). Where no event
  exists, a one-line `// [SL]` hook -- preferably a generic one WL could take upstream.
- Every project that needs fork code gets a `ShatteredLegacies/` subfolder (planned:
  `src/WarcraftLegacies.Shared/ShatteredLegacies/` for the object limits of new factions); tools live in
  `tools/shattered-legacies/`. Map data cannot have subfolders: it is listed below.

## Folder map

All paths below are inside `src/WarcraftLegacies.Source/ShatteredLegacies/` unless they say otherwise.

```
ShatteredLegacies/
  ShatteredLegaciesSetup.cs     entry point, called from Setup/GameSetup.cs ([SL]) right after the bot
  Bot/
    SlBotSetup.cs               everything handed to the bot (AiApi): production data, build data, spells, HQs, heroes
    SlAiData.g.cs               GENERATED (gen_ai_data.py): fork buildings' production & hero skill tables
    SlBuildData.g.cs            GENERATED (gen_build_data.py): fork builders & structures
    SlAiSpells.g.cs             GENERATED (gen_spells.py): fork Channel spells
  Content/                      GENERATED content index: REUSE.md + units / abilities / upgrades / items .tsv
  Dungeons/
    VoidDungeons.cs             the void-area dungeons (Nazjatar, Shadowforge, Deadmines, Timbermaw Hold, the Exodar,
                                Deepholm, Azjol-Nerub): gates + instances
    AzjolNerub.cs               the Spider Throne, Queen Nezar'Azret, Aqir Waystones, 90s AQ tunnel dig research (0.83.0)
    DungeonObjects.g.cs         GENERATED (tools/shattered-legacies/content/void_dungeons.py): CP & gate types
  Terrain/
    ForestLine.cs, Seals.cs     invulnerable Ashenvale forest line; Deepholm <-> Ny'alotha & Nerubian Tunnels seals (0.85.2:
                                behind the Ruins of Azj'Aqir)
    SkyLanes.cs, AirTransport.cs  airship straight-flight sky lanes; human naval transport fallback for flyers, Deathwing & Kalecgos (`AZa4`)
    AqirTunnel.cs               0.85.1: the aqir tunnel -- a portal pair through the hill Ahn'Qiraj <-> Uldum (`nZvu`)
    UngoroCrater.cs             0.85.1: Un'Goro's three sealed passes, the volcano's eruption, turn 20 opening + hazard
    UldumVeil.cs                0.85.1: the Veil of Uldum (`BZv0` blockers Un'Goro -> sea); fails when Ahn'Qiraj holds the
                                Throne of the Four Winds + the Vortex Pinnacle, or falls (0.85.2)
    AreaLabels.cs               0.85.3: yellow labels at the dungeons' ways in / out and the passages, "(Closed)"
  Events/                       Theramore / Jaina, Kalecgos (The Nexus), creep bosses, elite choices, Kalimdor <->
                                Northrend crossing, quilboar plague, Garithos campaign, Portal to Orgrimmar,
                                TeamVictory (11 members), Satyrnaar (Legion / Black Empire), RecallCapitals (Zuldazar /
                                Kezan), Blood of Mannoroth, Diplomatic Accords (Kaldorei Accord & The Horde), Blackrock
                                Encampment, Halls of Ulduar race, Void Sunwell, Sons of Lothar (Turalyon), Grim Batol
                                Red Dragons, Utgarde Keep capture
    GreatAlliance.cs            the Great Alliance -- team, vote, break, truce timer ("The Great Alliance" below);
                                GreatAllianceVote.cs, GreatAllianceTruce.cs, ThandolBridge.cs, GreatAllianceTaxation.cs
  Testing/
    TestKit.cs                  "-testkit": spawns a port bundle's heroes / artifacts for a short check (debug only, 0.72.0;
                                "council": Wise Council heroes, 0.80.0)
    KeepList.cs                 "-testkit 30 keep": the items picked in the 3.0 test shops, to the screen and a file (0.89.1)
    TestKit30.cs                "-testkit 30": heroes, units, spells and items of patch 3.0 (3.0 map only, 0.88.3; lists in
                                Patch3Catalog.g.cs)
    TemptationTest.cs           "-testtempt": forces the Legion's temptation offers, the Horde chain, Hakkar and
                                Kil'jaeden's departure through the real Open / Resolve code (debug only, 0.85.0)
    LayoutTest.cs               "-testlayout": opens Un'Goro / fails the Veil of Uldum at once (debug only, 0.85.1)
  Rules/
    ScoreboardLines.cs          per-player faction briefing lines: Add(provider) -- a provider adds lines for the player who reads
    TrackerPanel.cs             3rd upper-bar special menu ("Briefing" under Allies, 0.89.4, matching Artifacts/Powers); TrackerLines.cs: one player's lines
    FoodCap.cs                  0.80.5: the food cap from control points: players 60 + 4 per CP, bots by difficulty (Warlord
                                60 + 3 ... Recruit 25 + 2), never below 40, at most the faction's food maximum (0.88.3; before:
                                50 + 5 for everyone); scoreboard food column; map data: content/food_rules.py
    GolemCap.cs                 0.85.3: Earth + Crystal Golems share one cap of 6 (Hard Crystal Constructs' Chaos morph)
  Timelines/
    TimelineSetup.cs            entry point of the timelines
    TimelineCatalog.cs          one turning-point definition per WL faction (overview: "Timelines" 0 below; no
                                placeholders since 0.87.1)
    Core/                       the engine:
      TurningPointDef / Kind / Source   what a turning point is
      TurningPointQuest.cs      a turning point as a WL quest (objectives: ObjectiveHqLost + the Hourglass decision)
      ObjectiveHqLost.cs        the trigger "all HQ units lost" as a WL quest objective
      ObjectiveLegendKilledBy.cs  the trigger "<legend> slain by <faction>" (0.54)
      ObjectiveCounter.cs       a count from code (0.58); ObjectiveHoldGold.cs: hold N gold at once (0.59)
      TimelineSystem.cs         attaches the quests (FactionRegistered), HQ checks, bot decisions, effects
      Hourglass.cs              the Hourglass of Fate buildings and their per-player research limits
      HourglassData.g.cs        GENERATED (tools/shattered-legacies/timelines/gen_hourglass.py): its object ids
      Conquest.cs, LastConqueror.cs, ExclusivePath.cs  conquered vassals, alignment swaps, first master, one-claim paths
      Alignment.cs, RosterSwap.cs, Exile.cs            0.84.0 (N66): team alignment helper, name/skin/hero swaps, exile
      TemptationManager.cs, TemptationChains.cs        0.84.0 (N67-N69): Legion temptation slot, Horde chain & Forsaken coup
      ObjectiveHeroChannelAt.cs                        0.84.0 (N68/N70): reusable any-hero channel objective
      Effects/                  SwapFaction, LeaveBehind, StartArea, ChangeTeam, SplitFaction, Spawn, StartCps,
                                TurnLevy, HeroRevival, Instance -- the building blocks of turning points
      Factions/<Faction>/         content per WL faction or new faction -- the template is in "Timelines" 3 below
      Quelthalas/               Quel'thalas -> WL's Sunfury (`QuelthalasFallback`, `SunfuryKiljaedenGuard`)
      Forsaken/                 Quel'thalas' betrayal -> the Forsaken (`ForsakenBetrayal`, Howling Fjord seat, Varimathras)
      Dalaran/                  Dalaran soft fallback to Theramore (`RZd2`/`RZc2`)
      Gilneas/                  Kul Tiras -> Kingdom of Gilneas (`GilneasFallback`, Genn / Lord Godfrey)
      ScarletCrusade/           Guaranteed Scarlet Crusade fallback at Scarlet Harbour + Conquest & Balnazzar swap (`ScarletFallback`)
      Ashtongue/                the Ashtongue Deathsworn (Illidari fallback): purification, income, Quests/
      Illidari/                 IllidariFallback
      KezanEnterprise/          Orcish Horde -> Bilgewater Cartel (`BilgewaterFallback`, `OrcishHordeRatchet`, oil, trade, Bribe, Slave Camps)
      Ethereals/                the Ethereals (Fel Horde fallback; pre-fall `ConsortiumContractEvent`, Dimensius boss, trimmed caravans)
      TwilightHammer/           the Twilight's Hammer (P20 start faction): Deepholm snake, Deathwing (45m, lifesteal, drain, permadeath), Hour of Madness
      Dragonmaw/                the Dragonmaw Clan (Twilight's Hammer fallback at Dragonmaw Port)
      Zandalari/                P9 start faction Darkspear Tribe -> Zandalari Empire -> Troll Empire (`TrollStart`, soft Zandalar fallback, Hakkar)
      Nazjatar/                 the Naga of Azshara (Black Empire fallback in Nazjatar void dungeon)
      Satyrs/                   the Satyrs of Satyrnaar (Sentinels fallback; Xavius forest corruption, Shaladrassil, Dire Maul lords)
      Defias/, Centaur/         Defias Brotherhood (Deadmines + Brutus arena + Plunder + Stromgarde handover; 0.85.3:
                                ConjurerSpells -- two random spells of ten per Conjurer), Centaur Khans
      Harpy/                    `HarpyBroodmother.cs` only (Harpy faction removed; Broodmother awarded by neutral `Events/BroodmotherQuest.cs`)
      DarkIron/, DarkIronForces/  Dark Iron of Shadowforge (Ironforge fallback, town-hall-free tech tree; Firelands reward on Ragnaros kill)
      Furbolg/                  Furbolg Tribes (Druids fallback in Timbermaw Hold, Nordrassil Claw drop, Timbermaw / Deadwood Bloodmaw swap)
      EbonBlade/                Knights of the Ebon Blade (Scourge fallback + early `ScourgeEbonBladeQuest` Acherus & Thassarian)
      Draenei/                  the Draenei (Legion fallback; `HZa0` Darkened Naaru swap; flying Exodar)
      Skywall/                  Skywall (Ahn'Qiraj fallback; pre-fall Vortex Pinnacle & Lost City levy seats, Firelands moved to `FirelandInvasionEvent`)
      Heroes088/                shared custom hero spell logic (0.88+)
```

## Building blocks -- reuse them, do not rebuild

Everything a new faction's content needs exists once; "Timelines" 1-4 below explain each.

| Need | Building block | Where |
|---|---|---|
| a turning point (fallback, betrayal, sub path, pick) | `TurningPointDef` in `TimelineCatalog` -> a WL quest (`TurningPointQuest`) with a trigger + the Hourglass decision | `Timelines/Core/` |
| a 24p faction whose ids the main map uses for something else (WL's creep versions) | import set with `"force": True`; preplaced creep units become the copies with `StartArea.Take(..., <X>Objects.MainEquivalents)` | `import_24p.py`, `KultirasFallback` |
| a count only code knows (rigs built, ...) | `ObjectiveCounter` (`Add(n)`) | `Timelines/Core/` |
| an end goal "hold N gold" | `ObjectiveHoldGold(n)` | `Timelines/Core/` |
| a line on the scoreboard (end goals, a faction's numbers) | `ScoreboardLines.Add(() => text or "")` | `Rules/` |
| control points a faction gets when it arrives | `StartCps.Give(p, cpTypes...)` (neutral ones only) | `Timelines/Core/Effects/` |
| something that happens when a faction falls (defeat or its fallback) | `TimelineSystem.FactionFell.Add(name => ...)` + `Faction.ScoreStatusChanged` | `Timelines/Core/` |
| an autocast bots should use | switch it on by code (its "on" order) and track toggles by `EVENT_PLAYER_UNIT_ISSUED_ORDER` | `KezanEnterpriseOil` / `Bombers` |
| a vassal on the team of whoever holds its seat CP (conquered, not defeated) | `Conquest.Register(vassal, seatCp, overlord, undefeatable, keepTeam, conquestText)`; the first overlord from `LastConqueror` | `Timelines/Core/` |
| one destination several slots may claim (first come) | `ExclusivePath` | `Timelines/Core/` |
| income per turn / heroes coming back | `TurnLevy`, `HeroRevival` | `Timelines/Core/Effects/` |
| an objective at a place (minimap icon) that code completes | `ObjectiveAt(text, x, y).Complete()` | `Timelines/Core/` |
| a successor's heroes removed instead of inherited | `LeaveBehind.RemoveHeroes(p, keep)` | `Timelines/Core/Effects/` |
| units any player can buy | a limit in EVERY faction (`FactionManager.FactionRegistered` + `ModObjectLimit`), or WL refunds them | `KezanEnterpriseSlaveCamps` |
| a hand-made object of a fork faction | a small generator next to `import_24p.py` (`forsaken_heroes.py`, `kezan_objects.py`) | `tools/shattered-legacies/content/` |
| leave behind to a lore heir | `LeaveBehind.ToHeir(p, "<faction>", keep)` (heir on the same team, else neutral hostile) | `Timelines/Core/Effects/` |
| its trigger | any WL objective (`MakeTrigger`); `ObjectiveHqLost` (default), `ObjectiveLegendKilledBy` | `Timelines/Core/` |
| the decision button | `tools/shattered-legacies/timelines/gen_hourglass.py` (decision + condition research, button position) | generator |
| what happens | effects: `SwapFaction`, `SplitFaction` (one player becomes two, bot on a free slot), `LeaveBehind`, `StartArea` (hidden base), `Spawn` (start kit), `ChangeTeam`; `OnTrigger` (e.g. a hero lost for good); `Prepare` (map setup) | `Timelines/Core/Effects/` |
| a new faction | `Faction` subclass + object limits generated into `src/WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/` (+ one `[SL]` line in `ObjectInfoRepository`) | `Timelines/Factions/Forsaken/` |
| its units / buildings | an import set in `tools/shattered-legacies/content/import_24p.py` (24p objects with new ids, dependencies, models; knowledge costs) | generator |
| a hero that changes with the story | one hero type per phase, `Legend.UnitType = ...` (WL carries over life, mana, XP, items); generated by `forsaken_heroes.py` | `ForsakenSylvanas` |
| its quests | WL `QuestData` + WL objectives (`ObjectiveLegendLevel`, `ObjectiveControlPoint`, `ObjectiveCapitalDead`, `ObjectiveQuestComplete` ...); a repeatable reward: `ObjectiveRepeatingKills`; another faction's state: `ObjectiveFactionState` | `Timelines/Factions/Forsaken/Quests/` |
| a base of its own (an "instance") | a **void dungeon**: 24p terrain copied into the map's unused void (`terrain/copy_area.py`), its objects from `void_dungeons.py`, the gate pair from `Instance` (`Entrance`, `Close()`, `MoveEntrance`); the south-west squares are gone (0.83) | `Dungeons/VoidDungeons.cs`, `Timelines/Core/Effects/Instance.cs`, "Void dungeons" below |
| gates in a tech tree | condition techs (granted by a quest's `ResearchId`) as requirements set in the import set (`"set": {id: {"ureq": ...}}`, `=XXXX` = a main-map id) | `import_24p.py` |
| money for a new start | 150 gold per turn for 10 turns (`TimelineSystem.GrantArrivalIncome`) | `Timelines/Core/TimelineSystem.cs` |
| the bot | `AiApi.TakeOver`, `RegisterHeroes`, production data (`SL_BUILDINGS` in `gen_ai_data.py`) | `Bot/SlBotSetup.cs` |

## Timelines

Turning points: what happens to a faction's slot when the faction falls (fallback), splits (betrayal), or takes a
path. The design behind it (vocabulary, decision register D1-D17, every slot) is in `docs/DESIGN.md`, "Timelines";
this section is how it is built. The sections keep their numbers (code comments cite them: "Timelines 0", "3", "4").
Parts are older than 0.80.0 -- a review is in `docs/TODO.md`.

### 0. The fallback map today (0.84.0)

Every successor is **conquered, not defeated** unless the table says otherwise: it serves the TEAM of its SEAT's
holder (`Core/Conquest`, migrating automatically if its overlord changes team); at first that is the conqueror of the
old faction (`Core/LastConqueror`). Alignment-driven roster swaps (`Core/Alignment`, `Core/RosterSwap`, `Core/Exile`)
fire only when good <-> evil alignment flips. "Undefeatable" = its halls cannot be destroyed. Soft team victory
(`Events/TeamVictory`) triggers when any team reaches 11 members. Fallbacks get no second fallback.

| Slot | Turning point | Base | Seat (whoever holds it is the master) | Team at the start | Undefeatable | Code |
|---|---|---|---|---|---|---|
| Lordaeron | Scarlet Crusade (WL `R0XZ` or guaranteed Scarlet Harbour fallback `RZdP`) | Tyr's Hand / Crimson Cathedral | Tyr's Hand (`n02W`) or Scarlet Harbour (`nZvq`); Balnazzar (`UZa4`) under evil master | Lordaeron's team (`keepTeam`) | no | WL + `Factions/ScarletCrusade` |
| Dalaran | Theramore (`RZd2`/`RZc2` soft fallback when Violet Citadel falls) | Theramore | Jaina's Sanctum (taken at 0 life; Jaina a dreadlord under evil holder) | Dalaran keeps faction | no | `Factions/Dalaran` + `Events/TheramoreJaina` |
| Quel'thalas | Sunfury | Netherstorm | Netherstorm CP (`The Deceiver` only while unconquered) | Outland / own (eligible for The Horde) | no | `Factions/Quelthalas` |
| Quel'thalas | Forsaken (betrayal, a split) | Vengeance Landing (HQ), Undercity | Howling Fjord (`n02J`) before Undercity, then Undercity CP; Sylvanas exiled on D21 coup | Scourge's, free later (eligible for The Horde) | no | `Factions/Forsaken` |
| Stormwind | Defias Brotherhood | the Deadmines (void dungeon + Brutus arena) | Deadmines | the conqueror's | yes | `Factions/Defias` |
| Ironforge | Dark Iron of Shadowforge | Shadowforge (void dungeon, town-hall-free tech tree; Firelands units on Ragnaros kill) | Throne Room | the conqueror's | yes | `Factions/DarkIron` |
| Kul Tiras | Gilneas (`RZd5`) | Gilneas (behind Greymane Wall; Genn / Lord Godfrey name swap) | Gilneas City (mercy text) | Kul Tiras's current team (`keepTeam`) | no | `Factions/Gilneas` |
| Druids | Furbolgs | Timbermaw Hold + Grizzlemaw stump (Timbermaw / Deadwood Bloodmaw swap) | Claw of Ursoc (drops near Nordrassil) | the conqueror's, then Claw carrier's | yes | `Factions/Furbolg` |
| Sentinels | Satyrs of Satyrnaar (`RZd7`) | Satyrnaar (Xavius forest corruption, Alzzin & Zevrim; bound / unleashed) | Satyrnaar CP (`n07C` Felwood) | the CP holder's | no | `Factions/Satyrs` |
| Orcish Horde | Bilgewater Cartel (`RZd9`) | Ratchet outpost (Kezan won by quest; Gazlowe / Gallywix swap; 20k gold goal) | Kezan | Orgrimmar's conqueror's | no | `Factions/KezanEnterprise` |
| Darkspear Tribe (P9) | Zandalar (`RZdQ` soft fallback to itself) | Sen'jin / Echo Isles -> Zuldazar (Vol'jin / Zul + Hakkar on D20) | Zuldazar (conquerable on Zul's path) | Horde (keeps Troll faction) | no | `Factions/Zandalari` |
| Tauren Tribes | Centaur Khans | Thunder Bluff and the khans' huts (Tauren get ogre hero Mok'Morokk `OZa0`) | Thunder Bluff | the conqueror's | yes | `Factions/Centaur` |
| Scourge | Knights of the Ebon Blade | Acherus (early Acherus + Thassarian carried across; hero-only, flies at lv10) | Icecrown Citadel | the conqueror's | yes | `Factions/EbonBlade` |
| Legion | Draenei (`ObjectiveLegionBroken`: `nZvt` CP before summon, `u00G` after) | the Exodar (flying ship; `HZa0` Darkened Naaru under evil master) | the Exodar's bridge | the conqueror's | no | `Factions/Draenei` |
| Fel Horde | Ethereals | Aeris Landing (`oZc0` Aeris Nexus HQ; pre-fall Consortium's Contract & lv12 Dimensius) | Oshu'gun | own, until Oshu'gun is taken (`keepTeam`) | no | `Factions/Ethereals` |
| Twilight's Hammer (P20 start in Deepholm snake; Deathwing at 45m + Hour of Madness) | Dragonmaw Clan | Dragonmaw Port | Dragonmaw Port | Grim Batol's holder / Cho'gall's killer | yes | `Factions/Dragonmaw` |
| Illidari | Ashtongue Deathsworn | the Black Temple | Black Temple CP | the destroyer's | no | `Factions/Ashtongue` |
| Black Empire | Naga of Azshara (`RZdG`) | Nazjatar (void dungeon) | Eternal Palace | N'Zoth's slayer's | yes | `Factions/Nazjatar` |
| Ahn'qiraj | Skywall | Lost City & Vortex Pinnacle (both pre-fall levy seats; Firelands moved to Fireland Invasion) | the Vortex Pinnacle | Pinnacle holder's / C'Thun's slayer's | yes | `Factions/Skywall` |

Shared paths: `ExclusivePath` (`Core/`) -- one destination, claimed once (`TwilightHammerFallback.Path` = the
Dragonmaw). Twilight's Hammer starts in Deepholm (P20, `TwilightStart`), sacrifices armies at the ritual circle to
forge Deathwing (wakes at turn 45+, 10 HP/s drain, 15% lifesteal, permanent death), exits via `QuestRitualOfTheRift`,
and can trigger the one-time Hour of Madness (`RZd8`/`RZc8`). The Harpy faction is removed; the Broodmother wagon is
awarded by the neutral Stonetalon quest `Events/BroodmotherQuest.cs`.

### Diplomatic Accords, Temptations & Faction Interactions (0.83.0 - 0.84.0)

- **Kaldorei Accord (`RZdM`) & The Horde (`RZdN`)** (`Events/DiplomaticAccords.cs`): late-game Hourglass votes at
  `(2, 1)`. Kaldorei Accord unlocks at minute 50 while the Great Alliance is dissolved (all living South Alliance +
  Night Elves); The Horde unlocks once free Forsaken or Sunfury (Sunfury only, not Quel'thalas) exists (`>= 3` votes
  including all living non-defected core Horde: Orcish Horde, Tauren Tribes, Trolls). Bots always vote immediately;
  conquered vassals follow their overlords onto the new team (`Conquest.cs`).
- **Burning Legion Temptation Slot & Horde Chain (`Timelines/Core/TemptationManager.cs`, `TemptationChains.cs`)**:
  Immovable Argus Kil'jaeden (`nZa6`) directs one temptation slot at a time (500g offer on weakened free Orcs D18,
  free Forsaken D21, or free Scarlet Crusade D22; 90s Accept/Refuse timer; closes permanently if Sunfury summons
  Kil'jaeden). D18 Orcs accepting permanently replaces Thrall with **Neeru Fireblade (`OZa3`)** (fails `"The World-Shaman"`)
  and triggers D19 Tauren (Cenarius' Call -> Night Elves) and D20 Trolls (Vol'jin Warchief vs N'Zoth's Call -> Old Gods
  + Zul'Gurub Hakkar summoning ritual). 0.85.0: the Scarlet offer (D22) matched the faction name "Scarlet" (the faction is
  "Scarlet Crusade") and never opened -- fixed; `-testtempt` tests the whole slot (`docs/TESTING.md`).
- **Fireland Invasion (`Events/FirelandInvasionEvent.cs`)**: Old Gods (Ahn'Qiraj) quest (Turn 8 research `RZa6` on
  `n05A`, or Turn 15 guaranteed even if C'Thun fell early) unleashes Sulfuron Spire (`swSS`), Hyjal fire waves, and an
  uncontrollable marching Ragnaros (`N00D` carrying Sulfuras); with Ahn'qiraj defeated it comes for Neutral Aggressive. Dark Iron slaying Ragnaros unlocks Core Hounds & Fire
  Wyrms (`hZi9`). WL's Blackrock pedestal `QuestRagnaros` is removed (bot skips cleanly when pedestal is absent).
- **Chained Magtheridon (`Events/ChainedMagtheridonEvent.cs`)**: Magtheridon (`nZa5`) starts chained at the Black
  Citadel (`n055`); Fel Horde gets Warbringer O'mrogg (`OZa2`) from `QuestHellfireCitadel`, while Legion channels 60s
  at the Black Citadel to free Magtheridon (`Nmag`).
- **Consortium's Contract & Dimensius (`Events/ConsortiumContractEvent.cs`)**: Aeris Trading Post (`nZa4`) and
  Netherstorm Void Rift (`nZa3`) stand from start; level-12 hero summons raid-boss Dimensius (`nZc6`), and holding
  Halaa + visiting Aeris runs raidable crystal caravans until Fel Horde falls.
- **Satyrnaar (`Events/SatyrnaarEvent.cs`)**: permanently invulnerable Ashenvale stronghold (`oZs0`) owned by whoever
  holds `SatyrConfig.SeatCp` (`n07C` Felwood); grants satyr limits to Legion/Black Empire and serves as the Satyrs' seat.
- **Demon Gates by quest (`Events/DemonGates.cs`, 0.88.3)**: Outland's three gates (`n081`) wake when the Dark Portal opens and are upgraded for free:
  one each for holding Nethergarde Keep (`n00T`), holding Deadwind Pass (`n00Y`) and destroying Stormwind Keep. Hourglass researches `RZay` (hound
  gates) and `RZ70` (void gate) move on to the next demon, every 3 minutes. No gold, no upgrade buttons.
- **Lord Marrowgar (`Events/MarrowgarEvent.cs`, `MarrowgarSpells.cs`, 0.88.3)**: Scourge hero `UZaa`. Quest: 300 kills, Arthas rules as the Lich King, and
  Dalaran, the Capital Palace and Silvermoon have fallen or their factions have fled.
- **Blood of Mannoroth (`Events/BloodOfMannorothEvent.cs`)**: Fel Horde drinks at the Fountain of Blood (`RZo4` +4 flat
  damage across all Fel Horde units) and channels 3 minutes to revive 1.5x Mannoroth with a 4000-range Command Aura
  (`AZd0`), revivable at the Fel Horde altar (`o02V`).
- **Conquerable world seats**: Atal'Dazar (`oZs1`) & Kaja'mite Works (`oZs2`) recall capitals (`Events/RecallCapitalsEvent.cs`);
  Alterac Blackrock Encampment (`o02H`, capturable after Legion holds it -> Orgrim Doomhammer `OZd0` / Rend); Grim Batol
  Red Dragons (`nZd2`, limit 4 for all factions after Twilight holds Grim Batol once); Utgarde Keep (`h00O`, capturable
  with Vrykul limits for capturers); Black Empire Void Sunwell (`nZd0`, Ren'dorei `nZd1`); Ironforge vs Ahn'Qiraj
  Halls of Ulduar race (`Events/UlduarRaceEvent.cs`); Lordaeron Hellfire Peninsula -> Turalyon (`hZd0`).

### 1. The model: turning points

A **turning point** is any deviation from WL's default history: a fallback, a sub path, a betrayal or a pick
(`docs/DESIGN.md`, "Timelines" 1). Every turning point has the same frame:

- **Trigger** -- when it becomes available (the HQ falls, a legend dies, a turn, another turning point ...).
- **Decision** -- humans decide at the Hourglass of Fate (or in a pick / pop-up dialog), bots by code (the bot rules
  in `docs/DESIGN.md`, "Timelines" 2).
- **Effects** -- what it does, as a list of small reusable steps:

| Effect | What it does | WL mechanic it reuses |
|---|---|---|
| Swap faction | the player gets a new `Faction` object (full successor) | `QuestScarletCrusade`: `new X()`, `CopyObjectLevelsFrom`, `GetPlayerData().Faction = x`, `FactionManager.Register` |
| Modify faction | rename, new icon, object limits added / removed (light successor) | `Faction.Name`, `Faction.Icon`, `Faction.ModObjectLimit`, an `ObjectInfo` delta |
| Change team | joins team X (once -- ground rules) | `PlayerData.SetTeam`, `Faction.Unally` |
| Relocate | a hidden base appears, units arrive | `Rectangle.PrepareUnitsForRescue` + `player.RescueGroup` (Theramore, Scarlet Crusade) |
| Leave behind | old holdings kept / to a lore heir / neutral hostile | the inheritance rule (`docs/DESIGN.md`, "Timelines" 6) |
| Heroes | legends come along or are created | `LegendaryHero.ForceCreate`, `AllLegends` |
| Announce | text for everyone, minimap ping | -- |
| Split (0.54) | one player becomes two: the old faction moves with army, quests and colour to a free slot (P11 / P14 / P20) and the bot plays it; the player gets the successor | `PlayerData.Faction` on both players, `AiApi.TakeOver` (the bot's leaver takeover) |
| Spawn start (0.54) | a start kit created by code (buildings on free spots, units) for a successor without a preplaced base | `AiApi.FindBuildSpot` |
| Hero fate (0.54) | a legend is lost to its faction for good, whatever is decided (runs when the trigger fires: `TurningPointDef.OnTrigger`) | `LegendaryHero.PermanentlyKill`, object limit 0 |

**Full vs light.** Not every faction gets a completely new faction. A **full** turning point swaps the faction (Quel'thalas
-> WL's Sunfury, Kul Tiras -> a Kezan Enterprise faction, like Lordaeron -> Scarlet Crusade). A **light** one keeps the
faction object and modifies it (0.63: no case left -- the Illidari's Ashtongue became a full one). Rule (0.63): a
successor with its own name, tech tree, quests or income gets its own `Faction` class; light is only for "the same
faction, a few objects more or less" and never brings a mechanic of its own. Both run
through the same frame; only the effect list differs.

**Turning points are WL quests.** Each one is a `QuestData` (objectives = trigger + the Hourglass research,
`OnComplete` = the effect list), so it shows in the F9 quest log like WL's Scarlet Crusade and reuses WL's objectives
and the bot's quest handling. WL's own turning points (Scarlet Crusade, Theramore) stay WL's quests; the Hourglass only
lists them.

### 2. Reused WL mechanics (4.8.2) -- look here before writing new code

| Need | WL mechanic | Where |
|---|---|---|
| a new faction (full successor) | `Faction` subclass, registered on the quest's completion | `Factions/ScarletCrusade/ScarletCrusadeFaction.cs`, `Factions/Lordaeron/Quests/QuestScarletCrusade.cs` |
| a turning point | `QuestData` + objectives + `OnComplete` | `MacroTools/Quests/QuestData.cs`, `WarcraftLegacies.Source/Objectives/` (`ObjectiveControlPoint`, `ObjectiveLegendDead`, `ObjectiveCapitalDead`, `ObjectiveControlLegend`, ...) |
| a research as the decision | `ObjectiveResearch` -- completes when the research finishes in ANY building (checked: no building check) | `Objectives/UnitBased/ObjectiveResearch.cs` |
| stay / betray alternatives | `ResearchManager.RegisterIncompatibleSet` -- researching one removes the others | `MacroTools/Researches/ResearchManager.cs` (used by `ScourgeFaction`) |
| quests on a WL faction without editing its file | `FactionManager.FactionRegistered` event + `Faction.AddQuest` | `MacroTools/Factions/FactionManager.cs`, `Faction.cs` |
| an alternative start (pick) | `FactionChoice` + `FactionChoiceDialogPresenter` (one active choice = picked without a dialog) | `Setup/FactionChoiceDialogSetup.cs`, `MacroTools/UserInterface/ChoiceDialogPresenter.cs` |
| object limits of a faction | `ObjectInfo` list + `Faction.ProcessObjectInfo` | `WarcraftLegacies.Shared/FactionObjectLimits/*ObjectInfo.cs`, `ObjectInfoRepository.cs` |
| a hidden base until the turning point | `PrepareUnitsForRescue` (`RescuePreparationMode.HideAll` / `HideNonStructures` / `Invulnerable`) + `RescueGroup` | `MacroTools/Extensions/RectangleExtensions.cs`, `PlayerExtensions.cs` |
| a quest as a requirement | "Quest completed: X" researches as `ureq` of units / researches | WL's quests; `unit_scan.py` names them |
| bonus income | `PlayerData.BonusIncome` | the Kezan Oil Supply (`Factions/KezanEnterprise/`) |

### 3. Template: adding content for a faction

One folder per WL faction that gets timeline content, and one per new faction -- the same layout as WL's
`Factions/<Faction>/`:

```
Timelines/Factions/<Faction>/
  <Faction>Fallback.cs        a turning point's effects (TurningPointDef.Run; the definition is in TimelineCatalog,
                              the quest is attached by TimelineSystem through FactionManager.FactionRegistered)
  Quests/Quest<Name>.cs       the turning points and follow-up quests (QuestData, like WL)
  Mechanics/<Name>.cs         special mechanics (like Kezan's oil income and creep market)
  <New>Faction.cs             only for a full successor: Faction subclass (like ScarletCrusadeFaction)
src/WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/<New>ObjectInfo.cs
                              object limits of a new faction (+ one [SL] line in ObjectInfoRepository.cs)
```

Steps, in this order:

1. **Design** -- the slot's entry in `docs/DESIGN.md`, "Timelines" (lore anchor, divergence, decision ID).
2. **Content** -- choose what to recycle from the content index (main map, 24p map, stock WC3 assets) and note it in
   the slot's row of section 6. Never re-scan the map data for this.
3. **Map data** -- copies get `?Za?` ids (`Z` second, lowercase third) (`docs/WARCRAFT_LEGACIES_UPSTREAM.md`, ID rule); list every new / changed object in
   `docs/WARCRAFT_LEGACIES_UPSTREAM.md` "changes to map data". Hidden bases: preplaced Neutral Passive inside a start rectangle (section 5).
4. **Object limits** -- an `ObjectInfo` file for a new faction; a light turning point uses `ModObjectLimit`.
5. **Code** -- the turning-point quest (trigger, Hourglass research, effects), the `Faction` subclass for a full one,
   mechanics. Announcement texts: drafts by the assistant, final text by the maintainer.
6. **Bot** -- production data of buildings no WL faction owns: add them to `SL_BUILDINGS` in
   `tools/shattered-legacies/ai/gen_ai_data.py` and re-run it (`../Bot/SlAiData.g.cs`); heroes and anything else
   through `AiApi` in `../Bot/SlBotSetup.cs`. A missing `AiApi` method is added in the same drop.
7. **Docs** -- section 6 status, the lists in `docs/WARCRAFT_LEGACIES_UPSTREAM.md`, `CHANGELOG.md`, `docs/TODO.md`.

### 4. The engine today (0.87)

| Part | Today |
|---|---|
| `TimelineCatalog` + `Core/TurningPointDef` | one definition per turning point: source faction, HQ unit types, trigger text, Hourglass ids, `Prepare` (map setup), `Run` (the effects); `ExclusivePath` for a destination several sources share |
| `Core/TurningPointQuest` | a turning point = a WL quest of its faction, attached through `FactionManager.FactionRegistered`. Objectives: the trigger (`ObjectiveHqLost` by default, any WL objective through `MakeTrigger`) + the Hourglass decision (`ObjectiveResearch`). `OnTrigger` effects run when the trigger fires |
| `Core/TimelineSystem` | every 5 s: the HQ objectives; bots decide at once, humans at the Hourglass; arrival income and grace |
| `Core/Hourglass` | the Hourglass of Fate (`nZh0`), one per slot, per-player limits hide other factions' researches |
| `Core/Conquest` (0.63, 0.80+) | vassals: the team of the seat's holder, optional undefeatable, optional own team until conquered (`keepTeam`), optional conquest text (0.87) |
| `Core/LastConqueror` (0.85) | who took / destroyed a building last -- the first master of a successor |
| `Core/Effects/` | `SwapFaction`, `SplitFaction`, `LeaveBehind` (incl. `ToHeir`, `RemoveHeroes`, `ToNeutralHostile`), `StartArea`, `StartCps` (`Force` / `Give`), `Spawn` (`Units` / `Buildings`), `ChangeTeam`, `TurnLevy` and `HeroRevival` (0.85), `Instance` (a void-area base behind waygates; 0.87: the entrance can move and both gates can shut) |
| `Dungeons/VoidDungeons` (0.82+) | the void-area bases: Nazjatar, Shadowforge, the Deadmines (0.83), Timbermaw Hold and the Exodar (0.87); shut until their fallback ("Void dungeons" below) |
| Defeat | none since 0.80.0: `Rules/EliminationRule` (no CP for more than 5 turns) and WL's turn-20 elimination are removed |

**The Hourglass of Fate.** One DECISION research per turning point; it requires a CONDITION tech with a readable
name ("Requires: Silvermoon Palace lost"), which `ObjectiveHqLost` grants while the trigger holds --
until then WC3 shows the button greyed out, so players see what is possible. Turning points that are not built yet
show "Requires: Not available yet". WL's own researches stay where they are and are listed too (the Scarlet
Crusade's `R0XZ`: Tyr's Hand and the Hourglass -- `ObjectiveResearch` accepts it from any building). Researches of
other factions are hidden by their object limits (0). Data and ids: `tools/shattered-legacies/timelines/gen_hourglass.py`
(writes the map data and `Core/HourglassData.g.cs`). Alternatives (stay / betray) will be incompatible sets
(`ResearchManager.RegisterIncompatibleSet`).

**Placement of the Hourglass** (`Regions.ArtifactDummyInstance`, 19584..22688 x 23232..24800): no preplaced units, no
path out, inside the camera area up to y 24576. Three columns around x 22208 from y 23500 north, 150 apart, 7 per
column; the middle column fills first (0.39.7).

**Adding a turning point** (on top of section 3): a row in `gen_hourglass.py` (decision + condition, re-run), the
definition in `TimelineCatalog` (`Decision` / `Condition` from `HourglassData`, `Hq`, `Trigger`, `Run`), the effects
in `Timelines/Factions/<X>/`.

### 5. Data for the engine

**Hidden bases.** 0.53: a turning point's `Prepare` runs at map setup -- Sunfury's start area is hidden with WL's
`PrepareUnitsForRescue(HideAll)` and taken over by `StartArea.Take`; areas a successor's own quests take over later
(Tempest Keep, Area 52, Upper Netherstorm) are made invulnerable and paused (`Invulnerable`), because hidden units
cannot be found again by those quests. Preplaced in the map data (Neutral Passive) inside a start rectangle and prepared with WL's rescue
mechanism, like Theramore: structures visible and invulnerable (nobody can build on the spot), units hidden; the
turning point hands everything over (`RescueGroup`). Reused neutral buildings inside the rectangle get the same
treatment. Check per rectangle that no other WL rescue / cleanup covers the area (WL removes Neutral Passive units in
some areas at runtime -- `CleanupNeutralPassiveUnits`).

**HQ per faction** (the trigger: ALL of them lost after having held one).

| Faction | HQ in the catalog |
|---|---|
| Lordaeron | Capital Palace `h000` (Gilneas); WL's Scarlet Crusade has its own research |
| Dalaran | WL's Theramore quest (the Violet Citadel) |
| Quel'thalas | Silvermoon Palace `h003` |
| Stormwind | Stormwind Keep `h00X` |
| Ironforge | the Great Forge `h001` |
| Kul Tiras | Boralus Keep `h046` |
| Druids | Nordrassil `n002`, Cenarion Hold `n06D` |
| Sentinels | Auberdine `e00J`, Feathermoon `e00M` |
| Orcish Horde | Orgrimmar `o01B` (also hidden preplaced) |
| Tauren Tribes | Thunder Bluff `o00J` |
| Scourge | the Frozen Throne `u000` |
| Legion | the Legion Stronghold `u00G` |
| Fel Horde | Kil'sorrow Fortress `o017` |
| Illidari | the Black Temple `o00F` destroyed |
| Black Empire / Ahn'qiraj | N'Zoth `U01Z` / C'Thun `U00R` |

**Placement data.** Each successor's spots, CPs and reused assets are in its `Timelines/Factions/<X>/` code (start
spots as constants at the top) and, for the void-area bases, in "Void dungeons" below. (0.87.1: the old placement table
of planned successors -- Valiance Expedition, Dwarven Expedition, Dream trees, Maiev's Watchers, Mag'har, Brood of
Nozdormu, Twilight's Hammer for the Horde -- is gone: none of them was built that way.)

**Light successors -- what the engine can do without copying units.** Removing units / buildings: object limits = 0.
Adding units: only when a building of the player trains them (train lists belong to the building TYPE -- give the
player such a building, or a copy with a changed list). Changing trained units without copies: on "training finished"
name, HP, damage, armour, attack speed can be set per unit (`BlzSetUnitName`, `BlzSetUnitMaxHP`, ...); the build menu
still shows the original (WC3 has no per-player text for unit types). Upgrades / researches can be given or taken per
player. The bot's data is keyed by faction name: a renamed faction needs its own entries (`AiApi.RegisterHeroes`).
`FACTION_UNITS.md` (generated) lists every unit / hero per WL faction with a "Timeline" column (keep / lose).

### 6. Status per slot

Section 0 is the status (0.87.1). Open work per slot: `docs/TODO.md`; designs still open (the Garithos path for
Lordaeron, the Great Alliance and its tax, Jaina's choice, the civil war ...): `docs/DESIGN.md`, "Timelines".
0.84.0: the planned pairings per slot are in `docs/DESIGN.md`, "Timelines" 15 (the master table) and the planned
changes under section 0 above.

### 7. History (implemented so far)

- 0.64-0.87 (details: `docs/history/CHANGELOG-map-0.52-0.79.md`, `CHANGELOG.md`): the WL 5.0.4 alignment (0.69-0.77), the conquest rule for most successors
  (0.76+), the fallback pairings (0.80-0.81: Dragonmaw, Zandalari, Ebon Blade, Draenei), the void-area dungeons (0.82-0.84:
  the Undercity, Nazjatar, Shadowforge, the Deadmines; naga), Defias / Centaur / Harpies (0.85), Dark Iron / Furbolgs
  (0.86), the flying Exodar, Timbermaw Hold, the 24p's Dark Iron, dungeon creeps (0.87), no second fallbacks (0.87.1).

- 0.39.1: first slice in `Ai/Fallbacks/`: one definition per faction, trigger buildings (`n0FB`, `AFB1`), bots run by
  code. 0.39.2: bots take over leaving humans. 0.39.4: every faction gets a trigger building, every good faction a
  placeholder, HQs from WL's essential legends. 0.39.5-0.39.8: Kul Tiras -> Kezan Enterprise (Katherine to Kezan, old
  army to Stormwind or removed, Kezan + local creeps, no allies, goblin buildings, oil income, creep market).
- 0.39.10: moved to `ShatteredLegacies/`, uses the bot only through `AiApi`.
- 0.52: renamed to timelines (`Timelines/`, turning points, the Hourglass), split into `Core/`, the catalog and
  `Factions/<X>/`; same behaviour.
- 0.54: any objective as trigger, effects on the trigger, several turning points per faction, the split and spawn
  effects, the fork's first own faction (Forsaken), `AiApi.TakeOver`; pilot: Quel'thalas' betrayal.
- 0.63: Illidari -> Ashtongue Deathsworn (full): the conquest rule (Core/Conquest), purification, the Temple of the
  Deathsworn / of Karabor.
- 0.60: Kezan: the Refugee Slave Camps at the goblin towns (Master of the Slave Trade); Sunfury starts with Area 52,
  Farahlon, Netherstorm.
- 0.59: Kezan: the 24p Trading Center (traders), Oil Refining, the end goal on the scoreboard; arriving factions on
  a bot get production buildings.
- 0.58: Kul Tiras -> Kezan Enterprise rebuilt: own faction (24p goblin tree), base on Kezan via WL's rescue mechanism,
  lore heir Stormwind (`LeaveBehind.ToHeir`), Oil Rigs, the 24p goblin quests.
- 0.53: turning points as WL quests, the Hourglass of Fate with researches (`nZh0`, `RZd*` / `RZc*`, replaces `n0FB`
  / `AFB1`), the effect library, the fork's defeat rule, Quel'thalas -> Sunfury (no Sunfury pick any more).

## Void dungeons (0.82.0 - 0.87.0)


Maintainer's idea (2026-11-26): the black, unwalkable void of the map holds dungeons that can be entered only through
gates. The void stays as the wall around and between them. Pack them tightly, so that most of the void gets used:
existing things may move a little towards the edges, and a small dungeon can take a small pocket. Leave room for
dungeons that have no concept yet.

Source of the terrain: Warcraft Legacies 24p 1.18a (`mapdata/WarcraftLegacies24p`). It has the same size and origin
as our map (417 x 449 corners from -28672, -32256), and all 16 of its ground textures are among our 27. The 5 cliff
types are the same.

### Tool

`tools/shattered-legacies/terrain/copy_area.py NAME X0 Y0 X1 Y1 DX DY [--types A=B,..] [--check]` copies these:

- the terrain corners (with the texture ids remapped)
- the pathing and shadow cells
- the doodads, with new CreationNumbers, into `Doodads/Dungeon_NAME.json`

It refuses if the destination is not void (walkable cells, our doodads or our preplaced units). It also refuses if a
custom doodad type is unknown here: `--types` copies such a type under a fork id (`?Z<lower>?`; `DZv*` = void
dungeons).

Units, regions and the minimap are not copied. The code places the buildings, gates and CPs. Run it again after a
change: a destination that already holds the same copy counts as free.

Each dungeon also needs these, so the bot finds it:

- a fixed node in `tools/shattered-legacies/ai/route_exceptions.txt` (`node @x,y`), then run `gen_routes.py`
- its own landmass letter in `Geography.Grid` (`Ai/AiSystem.cs`)

The code registers it as a WL instance (`Core/Effects/Instance`). Inside, world-tree immortality, Summon Legion and
slipstreams across its border do not work.

### Done

| Dungeon | 24p source (copied with its wall) | Offset | Our rectangle (0.81.3) | Landmass | Since |
|---|---|---|---|---|---|
| Undercity | -28672,14208 .. -25728,17920 | +13568, -46080 | -13568,-31872 .. -10624,-28160 (the bottom band; 0.81.3: 1536 east) | 20 `U` | 0.82 |
| Nazjatar | 7936,-31488 .. 15744,-26112 | +1536, -512 | 9472,-32000 .. 17280,-26624 (between Outland and Argus) | 21 `V` | 0.83 |
| Shadowforge (24p Blackrock Depths + Molten Core) | 16256,-32000 .. 22784,-28288 | -36992, +53120 | -20736,21120 .. -14208,24832 | 22 `W` | 0.83 |
| Deadmines (24p Temple of Ahn'Qiraj) | -28416,-16640 .. -24192,-8064 | -384, +33152 | -28672,16512 .. -24576,25088 (the north-west corner) | 23 `X` | 0.83 |
| Timbermaw Hold (OUR Felwood glade by the furbolg camp, `--src mapdata/WarcraftLegacies`) | -12416,7680 .. -10368,9600 | -11392, +5376 | -23808,13056 .. -21760,14976 (east of the Exodar) | `.` | 0.87 |
| The Exodar (OUR Azuremyst base, MOVED: `terrain/exodar_move.py` -- the old place is void now) | -24704,5632 .. -21248,8960 | -4224, +6016 | -28672,11648 .. -25472,14976 | `.` | 0.87 |
| Azjol-Nerub (24p Azjol-Nerub = the lower halls; the upper part built by `terrain/terrain_081.py`; 0.83.0: gate hall expanded +1280, runtime pathing cleaned by `void_layout_0822.py`) | -14592,-31360 .. -7808,-26496 | -8704, -640 | -23168,-31744 .. -13952,-24704 (Sapphiron & Icecrown doors 1280 apart; Spider Throne invuln until hall creeps die) | 25 `Z` | 0.81.0 |
| Deepholm (`terrain/void_layout_0813.py`: a snake of three lanes; the Twilight's Hammer's start; a sealed passage south to Ny'alotha) | -- | -- | -28416,-1920 .. -23552,10368 | 24 `Y` | 0.81.1 |
| The Nerubian Tunnels (`terrain/void_layout_0811.py`; from Ahn'Qiraj's west wall, sealed until "The Sundered Tunnels"; the Gilded Gate into Azjol-Nerub) | -- | -- | -28672,-22784 .. -26112,-13440 + -28672,-32000 .. -24576,-22784 | 25 `Z` | 0.81.1 |

0.81.3 (maintainer, `terrain/void_layout_0813.py`, one-shot): Deepholm rebuilt as a snake (base in the south-west, the
ritual circle and Deathwing's forge on the way out, three lanes, the hills as defence lines on the ridges); Azjol-Nerub's
east arch opens into a gate hall with two rune doors (Sapphiron's gate, Icecrown Glacier's spider wall), the Undercity
1536 east; the Nerubian Tunnels textured from sand to frost with a rim all round; Timbermaw Hold with a rock rim and a
ring of trees (its way in a cave by Nordrassil, the Totem Lodge inside); the Exodar's water is void, a deck round the
airlock. Objects: `content/content_0813.py`.

0.81.2 (maintainer, `terrain/void_layout_0812.py`, one-shot): Azjol-Nerub swapped with the Deadmines + Undercity --
Azjol-Nerub at the bottom (the tunnels walk into it), the Deadmines in the north-west corner, the Undercity 2432 east,
the Exodar 1152 south (Deepholm 1024 shorter in the north). CPs and creeps of the new places: `content/void_dungeons.py`,
`content/dungeon_content.py`; the throne, the techs: `content/content_0812.py`.

0.81.1 (maintainer's rearrangement, `terrain/void_layout_0811.py`, one-shot): each dungeon moved as a whole (terrain,
pathing, doodads, units, regions, the code's spots); the Kul Tiras flagship's interior is gone (the old design). The
Exodar could not go into the bottom band: WL's `HideUnitBottomLeft` hides Neutral Passive units there at setup.
Gaps below 1536: Nazjatar -- Argus 768, the Timbermaw Hold -- the Azuremyst coast about 1,280. Free: the bottom band
between the Undercity and Nazjatar (x about -14000 .. 9000).

New doodad types (stock models or imports we already have): `DZv0` Gargoyle Hub, `DZv1` Iron Gate (Undercity),
`DZv2`-`DZv5` naga tower / desolace plant / naga walls (Nazjatar), `DZv6` Shadowforge Barricades, `DZv7` Teleporter
Circle Indicator (Shadowforge). `BZv0` (0.83) is gone: the Deadmines' Outland trees became stock cave walls. For Shadowforge, our own `D030`
"Dark Iron City" (dwarven barracks import) is used instead of the 24p's human barracks. When the 24p map only
changes a stock type (scale limits, tints), the copy keeps the stock type.

### The void that is left (0.83.0)

After the 0.81.1-0.83.0 layouts (including Azjol-Nerub's expanded gate hall to `x = -13952`), the main open void band
is along the southern edge between the Undercity (`x = -10624`) and Nazjatar (`x = 9472`), plus smaller pockets along
the north-east void edge east of Shadowforge.

## The new layout (0.85.1, `terrain/layout_0851.py`; fixes 0.85.2, `terrain/layout_0852.py`; 0.85.3, `terrain/layout_0853.py`; 0.85.5, `terrain/layout_0855.py`)

The maintainer's direction of 2026-12-16 (`docs/DESIGN.md`, "Map layout 0.85.1"): first a complete new layout, then
the gameplay layer on top. Round 2 (same day) added the south's seals -- Un'Goro's rocks, the Veil of Uldum; 0.85.2
fixed what the first playtest showed (both scripts are one-shot and end with walk checks);
the Scarab Wall, labels and dungeons are still to come (`docs/TODO.md` N77 - N83). The north and the middle of Kalimdor
are unchanged. One-shot script (refuses a second run: `Doodads/Terrain_Layout_0851.json` marks it done); it ends with
walk checks (who reaches whom, with the seals standing and gone); render before / after with `ai/render_map.py`.

| Part | What | Where |
|---|---|---|
| Zin-Azshari | WL's Nazjatar (the naga ruins east of Durotar) moved 6016 north onto WL's The Abyss: a 28 x 28 tile block (terrain, pathing, shadows, doodads, units, regions). Its CP `n04Y` is **Zin-Azshari** (`UNIT_N04Y_ZIN_AZSHARI`), the dungeon entrance stands on the ruins' big mosaic circle (`VoidDungeons.cs`, 0.85.2); 0.85.2 rounded its shallows and gave the channel the Maelstrom's look (water level -1, the ring's ground mix, sea-floor doodads); WL's `Regions.Nazjatar` (Quel'thalas' channel) sits on it. A shallow channel joins it to the Maelstrom's ring; deep water keeps it off the Azshara coast -- ships and flyers only | -5632,128 .. -2048,3712 |
| The Abyss | no area any more: its CP `n00P` (the Black Empire's and Skywall's quests), its hydras, smog, `Regions.TheAbyss` and Xal'atath's spot moved (+1792, -4288) into the Maelstrom's shallow ring, south-west of the Maelstrom; the Echo Isles ferry docks there | CP -2112, -2368 |
| Zandalar | moved 2048 east, 512 south with the sea around it; the void it moved into is sea now, a void rim stays round Outland (no ships into Outland) | block -6016,-17792 .. -640,-11264 -> +2048, -512 |
| Tel'Abim | a jungle island, the hub of the strait (CP `nZvy`, 10 gold): shallow fords to Alcaz Isle, Kezan and Zandalar; none to Tanaris. 0.85.2: rocks off the CP, a banana export yard (crates, barrels), the coast's ground mix in its shallows. Zandalar and Kezan are part of Kalimdor's landmass now (`AiGeography`) | -4288, -10304 |
| Echo Isles cluster | spread over the old Nazjatar sea (deep now): Darkspear Isle (the Echo Isles grown east), Bloodtalon Shore (east, no CP), Spitescale Cove (north-east, CP `nZvx`, 10 gold); fords Echo -> Bloodtalon -> Spitescale; Zalazane's Fall = the land south of the Echo Isles. 0.85.3: the Darkspear start at Spitescale Cove (`TrollStart.cs`, the P9 start location moved by `layout_0853.py`); Sen'jin and the Isles' buildings are neutral until "Free the Echo Isles" | -7424,-5376 / -5000,-5250 / -5496,-3288 |
| Ahn'Qiraj | new land south of the Tunnels of Ahn'Qiraj (two ways down from the terrace): Hive'Regal (`nZvv`, 15) and Hive'Zora (`nZvw`, 15). NOT joined to the Throne of the Four Winds or the Vortex Pinnacle | -24192,-24192 .. -18944,-19712 |
| Black Empire | its land grows south until it meets the Nerubian Tunnels' north end (one way in, open terrain -- the tunnels' seals are unchanged); CP Vault of Y'Shaarj (`nZvz`, 10) -- 0.85.2: its way in cleared and marked by an archway, the Vault an Old God's tomb (Maw of Madness, silithid circle, obelisks, pillars, ruins, glow / smog / mist). South of Twilight Landing: Twilight Base Camp (`nZh9`, 10) | -28416,-14336 .. -24576,-9600; CPs -25600,-11550 / -22416,-13712 |
| Un'Goro Crater | closed by the crater's own wall: 0.85.2 (`terrain/layout_0852.py`) filled the gaps of its tree and rock wall with its own trees (Ashenvale canopy, ruins canopy, Ashenvale trees) and Felwood rocks -- the 0.85.1 rock rim is gone, the floor unchanged. Three passes (north to Spinebark Grove, south-east to Tanaris, south to Uldum; the south pass cut through the tree wall), five invulnerable `LTrc` each. `Terrain/UngoroCrater.cs`: the volcano doodad (`D05Q`, -13691,-13710) erupts while closed (boulders, spread growing to the floor); **turn 20** the rocks die, a boulder every 4 s hits anywhere. 0.85.3: the boulders hurt from the start (120, every unit that is not magic immune, no structures; the bot does not avoid them); the crater's creeps are magic immune fire elementals (`nZh5` Ember, `nZh6` Fire, `nZh7` Magma Elemental -- the imported fire elemental model in three sizes, `content/fixes_0853.py`) | ellipse -13760,-13580, radii 1300 x 1700 |
| Veil of Uldum | 26 blockers `BZv0` ("Veil of Uldum", based on `LTrc`, the Divine Shield model) from Un'Goro's wall to the sea between Uldum and Tanaris. Uldum and the Lost City are closed: in through the veil when it fails, Un'Goro's south pass (turn 20), the aqir tunnel (always). 0.85.2: the veil fails when **Ahn'Qiraj holds both the Throne of the Four Winds and the Vortex Pinnacle** (each guarded by titan constructs: a Siege Golem and three Arcane Golems, `Units/Uldum_TitanGuards.json`) or **Ahn'Qiraj falls** (`Terrain/UldumVeil.cs`, Skywall's fallback). Flyers pass | -13095,-15156 -> -11464,-17787 |
| Aqir tunnel | a portal pair (`nZvu`, a small portal glow -- 0.85.2) in the map's own assets: the silithid archway on Ahn'Qiraj's side and the cave in the hill's east face on Uldum's side (both unmoved); the hill is unchanged. Open, invulnerable; the bots use it (every active waygate is a portal edge) | -17263,-17544 <-> -15000,-17478 (`Terrain/AqirTunnel.cs`) |

0.85.5: the aqir tunnel's gates ARE the crater ramp (nZvu) and the cave (nZu1) of the hill between Silithus and Uldum;
the Nazjatar gate on shallows again; Magtheridon 600 north of the Betrayer's Citadel; chained Illidan
(`Events/ChainedIllidanEvent.cs`, nZh4) south of the Black Temple's CP when the temple falls.

0.85.3 added (`Terrain/AreaLabels.cs`) yellow labels at the dungeons' ways in and out and at the passages ("Name" and
"(Closed)" while shut), the Theramore Isle CP (`nZh8`, 10 gold, -7036,-9308, `content/void_dungeons.py`) and four dark
pillars round chained Magtheridon (`layout_0853.py`; `ChainedMagtheridonEvent.cs` shackles him to them).

Moved with it in code: the Eldarath / Echo Isles / Nazmir ferries (`AiConfig.Portals`, lanes regenerated), the
Zandalari fallback's seat (`ZandalariFallback`), the Atal'Dazar recall point (`RecallCapitalsEvent`), WL's Zuldazar /
Vol'dun shores (`ShoreSetup`, `[SL]`) and Xal'atath's spot at The Abyss (`QuestBladeoftheBlackEmpire`, `[SL]`).
Regenerated: `AiRoutes.g.cs` / `ROUTES.md` (198 CPs; Un'Goro's passes and the veil are rock groups -- `gen_routes.py`
counts `BZv0` as removable), `AiLanes.g.cs`, the content index, the satyrs' tree list. Test command: `-testlayout`
(`Testing/LayoutTest.cs`). NOT regenerated: the minimap (`war3mapMap.blp`, a format the tools cannot write -- open and
save the map in the World Editor once, TODO N83).

## The Great Alliance (0.80.4 - 0.82.0)

The concept is TODO C1 / C12. Code in `Events/`:

| Part | Class | What |
|---|---|---|
| team | `GreatAlliance` | at 1 s the members of WL's North and South Alliance (Lordaeron, Dalaran, Quel'thalas; Stormwind, Ironforge, Kul Tiras) join the team "Great Alliance" (shared vision), on both of Lordaeron's paths. `Redirect` (used by `ChangeTeam.JoinOrAlone`) sends North / South joins to it while it stands. A 5-s watch sets the vote's limits, lets bots vote, breaks the alliance |
| vote | `GreatAllianceVote` | research `RZa1` "Leave the Great Alliance" on every Hourglass (`gen_hourglass.py`, `HourglassData.LeaveGreatAlliance`), allowed only for the southern kingdoms in it on their start faction; it breaks when all of them have voted (none left = it stands). Bots vote at once (`AiApi.FreeOrder`) |
| truce | `GreatAlliance.Break`, `GreatAllianceTruce` | members back to the North / South Alliance (traditional team; others North); truce 25 min before 30:00, 20 min after (0.88.2: +10 min); the sides allied without vision, pair by pair (also players who join a side later); "Truce" timer dialog; then war (`War`) |
| bridge | `ThandolBridge` | open from the start while the Great Alliance stands (0.82.0 C12: no preplaced rocks); sealed during the truce by invulnerable `LTrc` rocks at WL's ten span spots; opened again when the truce ends |
| tax | `GreatAllianceTaxation` | 10% of the southern kingdoms' CP income per turn into a chest; starting at minute 5 and every 5 minutes thereafter, 5 Pack Horses (`nZg0`, with replacement mules on death) depart Stormwind for Dalaran (pinged every 20 s). At least 6 must reach Dalaran every 10-minute window or the Great Alliance dissolves (`BreakByTaxFailure`). Chest and next convoy on the scoreboard; `-taxconvoy` sends a test convoy |

The bot needs nothing of its own: allied players are not attacked, its route graph follows the span's rocks
(`AiRouteLive.CheckRocks`, gate "thandol").

## Brann Bronzebeard & the Explorers' League (0.89.0, repaired in 0.89.1, buildings and tracker 0.89.2)

Standalone adventurer slot on **P18 (index 17)**, own force and solo team `"Explorers' League"`, colour Snow (`Info.json` 20 lobby slots: 18 factions + Brann + fixed Computer `"NPC Events"` on P22). The Legion impostor shares **P22 (`EventSlot`)** with other short-lived scripted events, leaving P15 (index 14) 100% clean. Gated behind runtime switches in `Rules/Features.cs` (`Brann`, `BrannHunt`, `BrannEndGame`, `BrannMapWindow`, `NazjatarBot`). Code lives in `ShatteredLegacies/Adventurer/`; objects and story lines are generated by `tools/shattered-legacies/content/adventurer.py` and `dig_sites.py`.

| Module | What |
|---|---|
| `Slot/` (`BrannFaction`, `Diplomacy`, `Revival`, `Liberation`, `SupportHero`) | Hero `HZj0` (`FoodMaximum = 10`, `HeroBag.Give`). Neutral passport with good factions, Ironforge ally without vision/XP, evil hostile (`MayHire`/`Hunts`). Revives at last visited workshop (`min(90, 20 + 4*lvl)` s, `5*lvl` g) preserving all items. `Liberation` hooks `ControlPointManager` so CPs Brann liberates change owner **once** (5-step priority, 4 timed militia, 40g + 1 Favor, 4-turn cooldown). Computer/leaver becomes Ironforge's `SupportHero` (voids open contracts and stops all timers first). |
| `Brann/` (`BrannSpells`, `DamageRules`, `SaddleUp`) | Q Concussive Blunderbuss (`AZj0`, Break Bar pip / Weak Point), W Expedition Beacon (`AZj1`, True Sight, Light of the League, Recall `AZj7`, 5%/s EV-4 mule heal), E Relic Savant (`AZj2`, PvE scaling only), R Awaken Titan Watcher (`AZj3`, Slam `AZj6`), D Survey (`AZj4`), F Saddle Up (`AZj5`, speed boost without morph). Exactly twelve buttons with the five orders and "learn": nothing else fits on the hero. `CommandButtons` (0.89.2): name, text, picture and click of every button of his buildings (`AZ5?`, `AZ6?`). |
| `World/` & `Digs/` | Favor (lumber capped at 15, 10 g/turn stipend), all 13 League workshops (revival hearth, goods, digs, Odd Jobs; the smith in a stall beside each), 10 paid travel routes (`R1`–`R8`, `R10`, `R11`: `Routes` = price and journey, `TravelMasters` = 16 docks with a button per destination), `LeagueOffice` (`hZ51`: jobs, finder, choices, gadgets), `BrannTracker` (his lines and the two buttons in `Rules/TrackerPanel`), 31 dig sites x 6 pre-checked walkable anchors (`Anchors.g.cs`), all 6 site types (Rune Path, Sleeping Guardian, Broken Statue, Two Crystals, Trapped Corridor, Haunted Camp), Survey tripod, 8 relic collections (`IZj1`–`IZj8`), Odd Jobs, Journal chapters J1–J4 (Springspindle `eZj2`). |
| `Contracts/` | Hourglass `(3,1)` button `AZja` for good factions (a `MenuDialog`), `ContractBoard` (`hZ50`) for Brann: a button per faction with an open posting. Gold `Escrow` conserved across Complete/Failed/Abandoned/Void/Expired; 8-region `RegionsTable` (204 CPs); `Distress` & named aggressor (120 s post-contract hostility); `Locks` (15t pair / 4t region / 10t client / 10t abandon, max 2 active, max 1 regional); 20-turn `AidLedger`; weighted `Loyalty` (S=1, M=2, L=3; Ironforge DW half); `BotClients`; light-blue F9 `ContractQuest` disabled on finish. Life of a contract (0.89.1): `ContractCatalogue.EligibleFor` (all possible) -> `OfferFor` (four cards, changing every 3 turns) -> `Prepare` (places; before the fee) -> `Start` (witness reached) -> `Tick` -> `Reward` (before the cleanup), in `OpenWorkContracts` (OP, digs of DW), `RegionalContracts` (TH, SC), `EventContracts` (EV, with Brann's choice at the end), bosses (DW-4/5, IN). Places to work at = `MarkSet`; what a client gets = `ContractEffects`. `OP-1..7`, `DW-1..6`, `TH-1..4`, `EV-1..8` (hooked into `GreatAllianceTaxation`, `DemonGates`, `UngoroCrater`, `AqirTunnel`), `IN-3/6/7`, `SC-1..4`. |
| `Bosses/` & `Insurgency/` | Divine armor = Boss armor (`war3mapMisc.txt` col 7: Normal/Pierce/Magic 0.50, Siege 0.40, Chaos 0.55, Hero 1.00, Spells 0.60; enforced by `check_boss_armor.py` — 7 boss heroes + Brann bosses keep Divine, 6 non-bosses moved to Hero). Shared `BossConfig`/`BossFrame` (Telegraphs cap 12, Break Bar 1–3 pips with 20 s non-Brann stun ICD, 4% Weak Point, 66%/33% phase gates, 0.1 s rotating beam, 12 s leash, 50% heal on Brann death, cores `IZjb`–`IZjf`), bosses B1 Ironaya, B2 Stitches, B3 Thermaplugg, B11a Sivara (drops Tidestone `IZje`), B11b Behemoth, B12 Sjonnir, and staged `InsurgencyDirector` (`IN-3`, `IN-6`, `IN-7`, local mode without Brann). |
| `Equipment/` (3.0 map) | `Rules/HeroBag.cs` owns `AInv`/`AIni`/`AEqu`/`ASde`/`ebua` + Patch 3.0 `Blz*` extern templates behind `IsPatch3`. 33 `ItemData.patch3/IZ10..IZ1x.json` items (`iusa=0`), `Loadout` guardrails (max 3 Titan, max 2 active, 10 s out-of-combat swap, no boss-arena swaps, death persistence), `Gadgets` (classic `IZja` + 3.0 `IZ1r` Cloak of Shadows `Apiv` on up to 6 non-combat units), and `Smith` workshop forge with closed-workshop fallbacks. |
| `Hunt/` (`BrannHunt`) | `HuntDirector` (4-turn protection, Hourglass `AZji` Rumours): Fel Horde level drain (-1 lvl, min 5, max 4/game, splits XP to living heroes <20), Old Gods corruption (stages 1–3, C'Thun/N'Zoth Awakened rank I–X via Plan B script scaling without raising `MaxHeroLevel`, `InfiniteInfluence.ExtraVessels`, 3 purification keepers), Illidan item theft (max 3/game, +40 dmg/+600 HP cap, 5-turn drain, Black Temple break-in), Legion Impostor on P22 `"NPC Events"` (`EventSlot`, `HZj4`), Scourge 3-kill Butcher rescue in Scholomance (`eZj6`) -> Undead Brann (`BlzSetUnitSkin` to `HZj3`, keeps backpack & items). |
| `EndGame/` (`BrannEndGame`) | 6 obelisks (4 good + 2 evil regions, global 10 s beam), 1 key at random anchor (3-turn dig cooldown, the map is a tooltip in the League Office), Mimiron's Tomb `(128, 23424)` (Key + level 14 -> Sjonnir B12), V0-L7R-0N (`hZj5` cargo-hold titan with 0.25 s poll, 4 abilities, Orbital Drop, `hZj6` wreck rebuild), and `PickASide` (swears to highest-loyalty faction, voids running contracts). |
| `Dungeons/` (`NazjatarBot`) | Dormant Nazjatar solo visit via Tidestone + 3 Favor (hides creeps, invulnerable CPs, 3 alarm bells, Behemoth B11b, full restore on exit/eviction). 3rd bell wakes `NazjatarAlarmBot` as a real temporary bot faction via `SlotPool.Lease(RoleNazjatar, reserveForForsaken: true, onPreempt: ...)` across hidden pool slots (`P11`, `P14`, `P21`) sharing `NazjatarFallback.GrantBaseAndArmy` (solo hostile team, no vassal/refugee/TeamVictory); closes cleanly via `SlotPool.Release` (5-point post-check + trigger & Hourglass cleanup), rebuilding dormant base and shutting gates. Debug: `-nagawake`, `-nagahome`, `-slotpool`, `-testkit brann/bt1..bt10/dig/routes/story/post/distress/boss/army 40/equip/30 shop/shop`. |

## Tools (`tools/shattered-legacies/`)

| Folder | What |
|---|---|
| `ai/` | bot checks, generators & measurements: `check_refs.py`, `using_check.py`, `scope_check.py`, `lua_check.py`, `lua_globals.py`, `delegate_check.py`, `gen_ai_data.py`, `gen_build_data.py`, `gen_spells.py`, `gen_upgrade_reqs.py`, `gen_routes.py`, `gen_lanes.py`, `unit_scan.py`, `map_query.py`, `render_map.py`, `dump_summary.py`, `game_stats.py` + `measurements.csv` (T2), `back_forth.py`, `freeze_stackdump.py` |
| `timelines/` | `gen_hourglass.py` -- the Hourglass of Fate's map data (turning points, elite choices, Leave Great Alliance, Kaldorei Accord, Form the Horde) + `Timelines/Core/HourglassData.g.cs` |
| `content/` | `content_index.py`, `import_24p.py`, `forsaken_heroes.py`, `kezan_objects.py`, `ethereals_objects.py`, `dark_iron.py`, `minor_factions.py`, `content_088.py`, `content_0812.py`, `content_0813.py`, `content_0830.py`, `content_0840.py`, `void_dungeons.py`, `dungeon_content.py`, `fixes_0853.py`, `fixes_0855.py`, `food_rules.py`, `walking_flyers.py`, `check_json.py`, `check_hero_buttons.py` (T1) |
| `terrain/` | `copy_area.py`, `terrain_081.py`, `void_layout_0811..0814.py`, `void_layout_0822.py`, `layout_0851.py`, `layout_0852.py`, `layout_0853.py`, `layout_0855.py`, `audit_dungeon_pathing.py` (I27) |
| `localization/` | `publish.py`, `build_overlays.py` -- `docs/LOCALIZATION.md` |
| `upstream/` | `audit.py` -- three-way audit against WL 4.8.2 and 5.0.4, `docs/WARCRAFT_LEGACIES_UPSTREAM.md` |

Generated images (`ai/out/`) are never committed.
