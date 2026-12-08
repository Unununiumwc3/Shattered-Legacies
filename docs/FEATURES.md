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
    SlBotSetup.cs               everything handed to the bot (AiApi): production data, heroes, map title, pick rules
    SlAiData.g.cs               GENERATED (tools/shattered-legacies/ai/gen_ai_data.py): the Kezan buildings' bot data
  Content/                      GENERATED content index: REUSE.md + units / abilities / upgrades / items .tsv
  Dungeons/
  Events/                       0.88: Theramore / Jaina, Kalecgos (The Nexus), creep bosses, elite choices, the
                                Kalimdor <-> Northrend crossing, the quilboar plague (objects: content_088.py)
    GreatAlliance.cs            0.80.4: the Great Alliance -- team, vote, break, truce timer ("The Great Alliance" below);
                                GreatAllianceVote.cs, GreatAllianceTruce.cs, ThandolBridge.cs, GreatAllianceTaxation.cs
    VoidDungeons.cs             the void-area dungeons (Nazjatar, Shadowforge, Deadmines, Timbermaw Hold, the Exodar):
                                gates + instances, shut until their fallback opens them (0.83 - 0.87)
    DungeonObjects.g.cs         GENERATED (tools/shattered-legacies/content/void_dungeons.py): their CP types
  Testing/
    TestKit.cs                  "-testkit": spawns a port bundle's heroes / artifacts for a short check (debug only, 0.72.0;
                                "council": Wise Council heroes, 0.80.0)
  Rules/
    ScoreboardLines.cs          the fork's lines on WL's scoreboard (end goals, 0.59; [SL] FactionMultiboard.ExtraLines)
    FoodCap.cs                  0.80.5: the food cap from control points, for everyone (50 + 5 per CP, at most the
                                faction's food maximum; scoreboard food column; map data: content/food_rules.py)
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
      Conquest.cs, LastConqueror.cs, ExclusivePath.cs  conquered vassals, their first master, one-claim paths
      Effects/                  SwapFaction, LeaveBehind, StartArea, ChangeTeam, SplitFaction, Spawn, StartCps,
                                TurnLevy, HeroRevival, Instance -- the building blocks of turning points
    Factions/<Faction>/         content per WL faction or new faction -- the template is in "Timelines" 3 below
      Quelthalas/               Quel'thalas -> WL's Sunfury (QuelthalasFallback, the full-turning-point pilot)
      Forsaken/                 Quel'thalas' betrayal -> the Forsaken (ForsakenBetrayal, the split pilot), the fork's
                                first own faction (ForsakenFaction, ForsakenConfig)
      Kultiras/                 Kul Tiras -> Kezan Enterprise (KultirasFallback)
      Ashtongue/                the Ashtongue Deathsworn (0.63, the Illidari's fallback): config, objects (generated),
                                purification, income, Quests/
      Illidari/                 IllidariFallback (0.63)
      KezanEnterprise/          the Kezan Enterprise (0.58: own faction): config, objects (generated), oil, trade
                                (0.59), the Refugee Slave Camps (0.60), the end goal on the scoreboard, Quests/
      Nazjatar/                 the naga of Azshara (0.84, the Sentinels' fallback in the Nazjatar dungeon): faction,
                                fallback, objects (generated)
      Defias/, Centaur/, Harpy/ the Defias Brotherhood (Stormwind's), the Centaur Khans (the Tauren's), the Harpies
                                (the Black Empire's) -- 0.85, objects from content/minor_factions.py
      DarkIron/, Furbolg/       the Dark Iron of Shadowforge (Ironforge's, content/dark_iron.py), the Furbolgs (the
                                Druids', content/minor_factions.py) -- 0.86
      DarkIronForces/           GENERATED ids of the Dark Iron's 24p troops (import_24p.py set DARK_IRON) -- 0.87
      Draenei/ExodarShip.cs     the Exodar flies: landing spots, Set Course, the flight -- 0.87
      Defias/StromgardeHandover.cs  Stromgarde's quest passes to Lordaeron when Stormwind falls back -- 0.87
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

### 0. The fallback map today (0.80.0)

Every successor is **conquered, not defeated** unless the table says otherwise: it serves the TEAM of its SEAT's
holder (`Core/Conquest`); at first that is the conqueror of the old faction (`Core/LastConqueror`). "Undefeatable" =
its halls cannot be destroyed. There is no defeat rule any more (0.80.0). Fallbacks get no second fallback.

| Slot | Turning point | Base | Seat (whoever holds it is the master) | Team at the start | Undefeatable | Code |
|---|---|---|---|---|---|---|
| Lordaeron | Scarlet Crusade (WL) | Tyr's Hand | -- | own | no | WL |
| Lordaeron | Gilneas | Gilneas | Gilneas City (mercy text) | North Alliance | no | `Factions/Gilneas` |
| Scarlet Crusade (Lordaeron after WL's turning point, 0.80.5) | Gilneas -- the same trigger (Tyr's Hand, Capital Palace, Stratholme Castle lost) | Gilneas | Gilneas City | North Alliance | no | `Factions/Gilneas` |
| Dalaran | Theramore (WL) | Theramore | Jaina's Sanctum (0.88: taken at 0 life; Jaina a dreadlord under an evil holder) | the holder's | no | WL + `Events/TheramoreJaina` |
| Quel'thalas | Sunfury | Netherstorm | Netherstorm CP | Outland / own | no | `Factions/Quelthalas` |
| Quel'thalas | Forsaken (betrayal, a split) | Northrend, later the Undercity | -- | the Scourge's, free later | no | `Factions/Forsaken` |
| Stormwind | Defias Brotherhood | the Deadmines (void dungeon) | Deadmines | the conqueror's | yes | `Factions/Defias` |
| Ironforge | Dark Iron of Shadowforge | Shadowforge (void dungeon) | Throne Room | the conqueror's | yes | `Factions/DarkIron` |
| Kul Tiras | Kezan Enterprise | Kezan | Kezan | own | no | `Factions/KezanEnterprise` |
| Druids | Furbolgs | Timbermaw Hold (void den) | the Claw of Ursoc (0.88: free while Xavius lives or the Claw is theirs) | their own, then the Claw holder's | yes | `Factions/Furbolg` |
| Sentinels | Naga of Azshara | Nazjatar (void dungeon) | Eternal Palace | the conqueror's | yes | `Factions/Nazjatar` |
| Orcish Horde | Zandalari | Zuldazar | Zuldazar | the conqueror's | yes | `Factions/Zandalari` |
| Tauren Tribes | Centaur Khans | Thunder Bluff and the khans' huts | Thunder Bluff | the conqueror's | yes | `Factions/Centaur` |
| Scourge | Knights of the Ebon Blade | Acherus (0.88: flies once the four are level 10) | Icecrown Citadel | the conqueror's | yes | `Factions/EbonBlade` |
| Legion | Draenei | the Exodar (a ship that flies) | the Exodar's bridge | the conqueror's | no | `Factions/Draenei` |
| Fel Horde | Ethereals | Aeris Landing near Oshu'gun (crystal caravans to Halaa and Shattrath) | Oshu'gun | own, until Oshu'gun is taken (`keepTeam`) | no | `Factions/Ethereals` |
| Twilight's Hammer (P20, a start faction since 0.89; 0.80.5 trigger: Grim Batol AND its first Great Hall lost, Cho'gall not alive) | Dragonmaw Clan | Dragonmaw Port (its base waits there from the start) | Dragonmaw Port | Grim Batol's holder / Cho'gall's killer | yes | `Factions/Dragonmaw` |
| Illidari | Ashtongue Deathsworn | the Black Temple | Black Temple CP | the destroyer's | no | `Factions/Ashtongue` |
| Black Empire | Harpies | Stonetalon | the caged Broodmother (0.88) | the slayer's | yes | `Factions/Harpy` |
| Ahn'qiraj | Skywall | the Lost City, the Vortex Pinnacle | the Vortex Pinnacle | the slayer's | yes | `Factions/Skywall` |
| Skywall (itself a fallback) | -- (Hourglass info row "Conquered, not defeated") | -- | -- | -- | -- | `TimelineCatalog` |

Shared paths: `ExclusivePath` (`Core/`) -- one destination, claimed once (`TwilightHammerFallback.Path` = the
Dragonmaw, `HordeRoute` = the Zandalari). Twilight's Hammer is a START faction since 0.89.0 (P20, `TwilightStart`):
The clan starts at the Twilight Citadel in the Southern Highlands with five Cultists and the gate of the pass. Train Cho'gall at the Altar of Visions.
Capturing the Grim Batol control point for its team awards the fortress. Its fallback is the Dragonmaw.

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

| Dungeon | 24p source (copied with its wall) | Offset | Our rectangle | Landmass | Since |
|---|---|---|---|---|---|
| Undercity | -28672,14208 .. -25728,17920 | 0, +6912 | -28672,21120 .. -25728,24832 | 20 `U` | 0.82 |
| Nazjatar | 7936,-31488 .. 15744,-26112 | -31104, +512 | -23168,-30976 .. -15360,-25600 | 21 `V` | 0.83 |
| Shadowforge (24p Blackrock Depths + Molten Core) | 16256,-32000 .. 22784,-28288 | -40704, +53120 | -24448,21120 .. -17920,24832 | 22 `W` | 0.83 |
| Deadmines (24p Temple of Ahn'Qiraj) | -28416,-16640 .. -24192,-8064 | -256, -14848 | -28672,-31488 .. -24448,-22912 | 23 `X` | 0.83 |
| Timbermaw Hold (OUR Felwood glade by the furbolg camp, `--src mapdata/WarcraftLegacies`) | -12416,7680 .. -10368,9600 | -3968, +13824 | -16384,21504 .. -14336,23424 | `.` | 0.87 |
| The Exodar (OUR Azuremyst base, MOVED: `terrain/exodar_move.py` -- the old place is void now) | -24704,5632 .. -21248,8960 | -3840, +7168 | -28544,12800 .. -25088,16128 | `.` | 0.87 |
| Azjol-Nerub (24p Azjol-Nerub = the lower halls; the upper part built by `terrain/terrain_081.py`, no gates yet) | -14592,-31360 .. -7808,-26496 | -128, -512 | -14720,-32000 .. -8064,-24448 | 25 `Z` | 0.81.0 (new numbering) |
| Deepholm (built by `terrain/terrain_081.py`, MOVED from -28416,-20608 .. -25472,-16384 -- void now) | -- | -- | -28416,-2048 .. -24192,7552 | 24 `Y` | 0.81.0 (new numbering) |

**0.81.0 (new numbering) terrain round** (`terrain/terrain_081.py`, one-shot): Azjol-Nerub (above), Deepholm moved
and rebuilt as a labyrinth (above), Scarlet Harbour (a crescent island off Northrend's west coast, a shallow ford to
the Crimson Cathedral) and the forest line across Kalimdor south of Astranaar (invulnerable trees,
`ShatteredLegacies/Terrain/ForestLine.cs`). The tool sculpts with real cliffs (rock = cliff level 3, floor = 2) and
computes the pathing cells itself (boundary 206, cliff 202, deep 10 / shallow 8 by depth, land 64 / unbuildable 72,
new doodads' footprints baked). Gaps: Deepholm 1408 to Kalimdor, Azjol-Nerub about 900 to Nazjatar / Outland.

**What counts as void**: unflyable cells only (pathing flag 0x04, the map boundary). Deep sea is unwalkable too, but
ships and flyers cross it. The 0.82 measurement mixed the two: much of the "northern band" and "western column" is
sea. Each placement leaves at least 1536 (12 tiles) of void between its ground and any other flyable ground (land or
sea), so no attack reaches across and nothing flies over. The places were found by search: walkable bounding box + 12
tiles, all void, no doodads or units. Measured after the copies: 1568 for all four.

**Room made**: WL's seven unused squares in the south-west corner (walkable boxes in the void, x -23040 .. -9984,
y -30208 .. -24960; the 0.57 Undercity used one; landmasses 8, 9, 11-17) are void now (`copy_area.py --clear
-23296 -30464 -9728 -24704`); Nazjatar stands there. `Regions.HideUnitBottomLeft` still covers it. That region only
hides Neutral Passive units at setup, so the CPs (Neutral Hostile) and the gate (created 1 s later) are not
affected.

The commands (rerunnable; after a copy, run the generators again):

```
T=tools/shattered-legacies/terrain/copy_area.py
python3 $T Undercity -28672 14208 -25728 17920 0 6912 --types D00O=DZv0,D00K=DZv1 --drop DZv1@-26537,21323
python3 $T --clear -23296 -30464 -9728 -24704
python3 $T Nazjatar 7936 -31488 15744 -26112 -31104 512 --types D03U=DZv2,D020=DZv3,D03V=DZv4,D03Q=DZv5
python3 $T Shadowforge 16256 -32000 22784 -28288 -40704 53120 --types D06C=DZv6,D00F=DZv7,D030=D030 \
  --drop DZv7@-20640,23230
python3 $T Deadmines -28416 -16640 -24192 -8064 -256 -14848 \
  --retype D05I=NOfl,D05K=LOlp,D05M=DSar,D05D=DOmc,D05J=LOth,D05O=DRst,D05F=DRrk,D05H=LOwb,D05L=DOjp,D05N=DOtp,\
D05G=DOjp,D05U=DRrk,B01R=LTcr,B00U=DTsh,JOgr=LOtz,ZPms=GPsh,BRgs=GRrk,OOal=DOtp \
  --drop LPcw,LOfl,OPop --tex Zsan=Adrd,Gsqd=Ndrt
python3 tools/shattered-legacies/content/void_dungeons.py
python3 tools/shattered-legacies/ai/gen_routes.py
```

**Gates** (0.84, maintainer). Each gate is a stock Waygate with another model (`void_dungeons.py`: `nZvb`
"Gateway", the circle effect of the 24p's teleporter indicator; `nZvc` a gold mine; `nZvd` the Undercity's iron
gate). They are invulnerable and Neutral Passive. They stand from the start, visible and SHUT, so everyone sees
that something will happen there. A dungeon opens when the fallback that lives there arrives (the extra CPs' gold
would upset the balance otherwise). Code: `Dungeons/VoidDungeons.cs`; the Undercity is in
`Factions/Forsaken/ForsakenUndercity.cs`.

| Dungeon | Inner gate | World entrance | Opens with |
|---|---|---|---|
| Undercity | the 24p iron gate at -26537,21323 (its doodad is dropped) | stock waygate in Lordaeron's palace ruins | "The Throne of Lordaeron" (Forsaken) |
| Nazjatar | circle at -18496,-29056 (24p "NazjatarExit2") | circle at -3744,-3552, by WL's Nazjatar CP beside the Maelstrom | the naga of Azshara (Sentinels' fallback, 0.84) |
| Shadowforge | circle at -20640,23230 (the 24p's teleporter circle; its doodad is dropped) | WL's Shadowforge City building (h01O, Awrp added) | the Dark Iron (Ironforge's fallback, 0.86) |
| Deadmines | circle at -27808,-23904 (24p north portal) | gold mine at 7721,-17503, Westfall | the Defias (Stormwind's fallback, 0.85) |
| Timbermaw Hold | circle at -14692,22708 | the Totem Lodge of Ursoc at -11154,10970 by Nordrassil (Awrp) | the Furbolgs (the Druids' fallback, 0.87) |
| The Exodar | circle at -26200,13400 | the ship itself (`nZvf`), at one of 16 landing spots; it flies (`Factions/Draenei/ExodarShip.cs`) | the Draenei (the Legion's fallback, 0.87; 0.87.1: its two preplaced shipyards removed -- the Draenei can still build them) |

**Control points** (`tools/shattered-legacies/content/void_dungeons.py`: types `nZv*`, preplaced Neutral Hostile,
with Chinese names). The 24p names are kept except where our map already has the name or the dungeon changed.
Shadowforge is Shadowforge City itself (0.84: districts; 0.86: the Dark Iron's Treasury and Siege Foundry; 0.87: the
Throne Room is their seat):

| CP | Gold | Spot | 24p |
|---|---|---|---|
| Undercity | 20 | -27139,22825 | n0BC "Undercity"; goes to the Forsaken with the buildings |
| Eternal Palace | 25 | -22208,-30016 | n05Q "Nazjatar" (WL has a Nazjatar CP at the Maelstrom); the naga's seat |
| Heart of Azeroth | 30 | -19008,-27904 | n0A0 |
| Lightless Cavern | 15 | -16192,-28352 | n05W |
| Gishan Cavern | 10 | -20288,-26368 | n04E |
| Dark Iron Treasury | 20 | -22144,22784 | n0AA "Blackrock Depths" (0.84: Imperial District) |
| Siege Foundry | 15 | -23040,23936 | n00P "Molten Core" (0.84: Forge District); their Mercenary Charter, the Statue of Thaurissan |
| Throne Room | 10 | -18944,23360 | n00O "Blackrock Spire" (0.84 - 0.86: Tavern District); the Dark Iron's seat (0.87), the Throne of Thaurissan beside it |
| The Deadmines | 20 | -26048,-26880 | n078 "Temple of Ahn'Qiraj" |
| Goblin Foundry | 10 | -27952,-28256 | new |
| Ironclad Cove | 15 | -25232,-30176 | new |
| Timbermaw Hold | 10 | -14892,22008 | new (0.87); the Furbolgs' |

**The Deadmines look like a mine** (0.84). The copy swaps the temple's look:
- Ground: sand becomes rough dirt, tiles become dirt (`--tex`).
- Silithid walls become wooden fences, wall ends become lantern posts, arches become dungeon archways.
- Obelisks become mine carts, pillars become torches, columns become stalagmites or rocks, stakes become wheelbarrows.
- Trash becomes piles of junk; the circle and the altar become piles of treasure.
- Egg sacks become crates, Outland trees become the dungeon's cave walls, magic orbs become glowing torches.
- Plants are removed (`--retype` / `--drop`).

The baked pathing keeps the old doodads' footprints. Fine-tune in the editor if something looks off.

The 24p creeps are not copied. A CP is Neutral Hostile, with WL's 5000 life, and it defends itself.

**Creeps (0.87, maintainer)**: a fallback starts with its dungeon's SEAT only; every other CP of a dungeon is guarded
by a Neutral Hostile camp (`tools/shattered-legacies/content/dungeon_content.py`, `Units/Dungeon_Content.json`):

| Dungeon | Guarded CPs | Camp |
|---|---|---|
| Nazjatar | Heart of Azeroth, Lightless Cavern, Gishan Cavern | mur'gul, hydras, a giant sea turtle |
| Shadowforge | Dark Iron Treasury, Siege Foundry | Ragnaros' loyalists: Core Hounds, Fire Wyrms, a Shadowforge Titan; Majordomo Executus (24p, level 8) and two Core Hounds at the west throne (-24313,21273) |
| Deadmines | Goblin Foundry, Ironclad Cove | kobolds, goblin shredders |

**Shadowforge's props (0.87)**: the throne doodad by the Throne Room is the Throne of Thaurissan (`hZiy`, the Dark Iron
HQ), the big dwarf statue by the Siege Foundry the Statue of Thaurissan (`hZix`: the Foundry's holder owns it, the
24p's Will of the Emperor at level 4, +4 armour), and the Shadowforge Black Market (`nZiy`, neutral, a Goblin Merchant
copy) stands by the Treasury: expensive Titanforged trinkets and the 24p's Book of Experience, staves and Granite
Token. All Neutral Passive and invulnerable until the Dark Iron arrive (the market stays neutral).

New doodad types (stock models or imports we already have): `DZv0` Gargoyle Hub, `DZv1` Iron Gate (Undercity),
`DZv2`-`DZv5` naga tower / desolace plant / naga walls (Nazjatar), `DZv6` Shadowforge Barricades, `DZv7` Teleporter
Circle Indicator (Shadowforge). `BZv0` (0.83) is gone: the Deadmines' Outland trees became stock cave walls. For Shadowforge, our own `D030`
"Dark Iron City" (dwarven barracks import) is used instead of the 24p's human barracks. When the 24p map only
changes a stock type (scale limits, tints), the copy keeps the stock type.

### The void that is left (measured 0.83, true void)

Searched like the placements above:

| Area | Room for (walkable box) |
|---|---|
| Western column | 4096 x 4096 at x -28672 .., y 12300 .. 16400 (below the Undercity) |
| South-west, east of Nazjatar | 4096 x 4096 at x -16400 .. -12300, y -32256 .. -28700 |
| South-east, east of the Black Temple | 4096 x 4096 at x 8200 .. 16300, y -32256 .. -28700 |
| South-west strip | 4096 x 4096 at x -28672 .., y -4100 .. 4100, north of our Ny'alotha |
| Small pockets (2048) | x -16400 .. -12300, y 20500 .. 24500 (east of Shadowforge); along the west edge |

No 6144 x 4096 box is left. A bigger dungeon needs a smaller gap or something moved.

## The Great Alliance (0.80.4)

The concept is TODO C1 as decided on 2026-12-06 (it replaces `docs/DESIGN.md` "Timelines" 7). Code in `Events/`:

| Part | Class | What |
|---|---|---|
| team | `GreatAlliance` | at 1 s the members of WL's North and South Alliance (Lordaeron, Dalaran, Quel'thalas; Stormwind, Ironforge, Kul Tiras) join the team "Great Alliance" (shared vision), on both of Lordaeron's paths. `Redirect` (used by `ChangeTeam.JoinOrAlone`) sends North / South joins to it while it stands. A 5-s watch sets the vote's limits, lets bots vote, breaks the alliance |
| vote | `GreatAllianceVote` | research `RZa1` "Leave the Great Alliance" on every Hourglass (`gen_hourglass.py`, `HourglassData.LeaveGreatAlliance`), allowed only for the southern kingdoms in it on their start faction; it breaks when all of them have voted (none left = it stands). Bots vote at once (`AiApi.FreeOrder`) |
| truce | `GreatAlliance.Break`, `GreatAllianceTruce` | members back to the North / South Alliance (traditional team; others North); truce 15 min (at least until 20:00) before 30:00, 10 min after; the sides allied without vision, pair by pair (also players who join a side later); "Truce" timer dialog; then war (`War`) |
| bridge | `ThandolBridge` | open at 20:00 while it stands and when the truce ends (every LTrc on the span dies); sealed for the truce by own invulnerable LTrc at WL's ten rock spots (WL's turn-30 removal does not know them), units on the span put down at their side's end |
| tax | `GreatAllianceTaxation` | 10% of the southern kingdoms' CP income per turn into a chest (refund ledger per payer); the moment the span opens (0.80.6) and then every 4 turns three Pack Horses (pinged gold every 20 s) (`nZg0`) of Stormwind carry it to Dalaran for Lordaeron's player (0.80.5: also as the Scarlet Crusade or Gilneas), a third each; a Defias ambush at 1 of 3 sites, pinged and visible while the convoy is out; ends with the break, Stormwind's fall or when the receiver leaves the alliance. Chest and next convoy on the scoreboard; `-taxconvoy` sends a test convoy |

The bot needs nothing of its own: allied players are not attacked, its route graph follows the span's rocks
(`AiRouteLive.CheckRocks`, gate "thandol").

## Tools (`tools/shattered-legacies/`)

| Folder | What |
|---|---|
| `ai/` | the bot's checks and generators: `check_refs.py`, `using_check.py`, `scope_check.py`, `lua_check.py`, `gen_ai_data.py`, `gen_routes.py`, `gen_lanes.py`, `unit_scan.py`, `map_query.py`, `render_map.py`, `dump_summary.py`, `back_forth.py` -- details in `docs/TESTING.md` "Developer checks" |
| `timelines/` | `gen_hourglass.py` -- the Hourglass of Fate's map data + `Timelines/Core/HourglassData.g.cs` |
| `content/` | `content_index.py` -- the content index `Content/` (main map, 24p map, stock WC3; used / unused); `import_24p.py` -- copies 24p objects into the main map (new ids, dependencies, model files; ids kept in `import_ids.json`) and writes the faction's object limits, id constants and `Content/SL_OBJECTS.md`; `forsaken_heroes.py` -- Sylvanas' heroes and skills; `check_json.py` -- every map data value against its type (run after map data changes) |
| `localization/` | `publish.py` -- one map for English and Chinese clients; `build_overlays.py` -- the Chinese object-text overlays from WL 5.0.4 (only fields whose English is still WL's) -- `docs/LOCALIZATION.md` |
| `upstream/` | `audit.py` -- three-way audit against WL 4.8.2 and 5.0.4 (object data and C#), `docs/WARCRAFT_LEGACIES_UPSTREAM.md` "Audit 0.77.0" |

Generated images (`ai/out/`) are never committed.
