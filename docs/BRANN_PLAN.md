# Brann Bronzebeard -- implementation plan

What to build for the new player slot, in which order, and how to see that each step works.

Checked against the public repo at `1c2d5220` (0.88.3). This file **replaces** `BRANN.md`. Your answers of 27 December
are worked in; what fell away is gone. No code has been written, and nothing here has been tested in the game.

**How the file is built**

| Part | Content | Read it when |
|---|---|---|
| **I. Plan** (A to E) | decisions, problems, steps 0 to 10, tests | always |
| **II. Specification** (sections 2 to 17) | the exact rules and numbers, section 17: all people and texts | only the sections a step names |
| **III. Data** (appendices) | regions, dig sites, coordinates, sources | when a generator needs them |

**Marks:** *default* = my proposal, valid until you change it. `[you]` = your decision. `[check]` = must be tested in
the game. `Q` numbers = the open questions in B.3. Every number is a starting value.

---

# Part I: Plan

## A. What is decided

| # | Decision | From | Details |
|---|---|---|---|
| D1 | One hero, no land, hired by other players through contracts | first brief | 4 |
| D2 | Ironforge is his ally without shared vision until he picks a side | first brief | 2.3 |
| D3 | A bot in the slot, or a player who leaves: Brann only supports Ironforge. **Nobody else controls him** | your answer 2 | 2.7 |
| D4 | A CP he captures goes to another faction | your feedback | 2.4 |
| D5 | Eight regions plus own zones | your feedback | 4.5, A |
| D6 | **Scourge: 3 kills and he is raised as their pawn, for good.** No earliest turn | your answers | 16.2 |
| D7 | **Legion: a dreadlord takes his face** and his gear for a few turns | discussion | 16.3 |
| D8 | **Fel Horde: he loses a level.** Its XP is shared equally by all Fel Horde heroes, whoever made the kill | your answer | 16.4 |
| D9 | **Old Gods: he is a double agent against his will.** Every contract he finishes, for anyone, feeds C'Thun and N'Zoth: levels above 20 **and stronger spells**. Every kill makes it worse. He never joins them | your answers | 16.5 |
| D9b | **Brann knows** that he is corrupted, everybody else does not. No dispel helps, only a visit to a place like the Sunwell | your answer 3 | 16.5 |
| D10 | **Illidan steals an item** (nothing essential) and absorbs its power **bit by bit**. Brann goes free | your answer 2 | 16.6 |
| D11 | **There is one key.** Each of the 6 obelisks shows a part of the one map that leads to it. The key lies in a random place, the tomb does not move | your answer 1 | 13 |
| D11b | **Digging for the key is a channel of some seconds with a long cooldown**, so nobody can search the map by trying | your answer 1 | 13.3 |
| D12 | In the tomb stands **V0-L7R-0N**. Only with Brann inside can it fight | "sounds perfect" | 13.8 |
| D13 | It is a **real transporter**, not a morph | your answer | 13.8 |
| D14 | **He joins the faction with the most contracts, automatically.** Undead: he stays with the Scourge. **On the scoreboard he stays single** in both cases | your answers | 13.9 |
| D15 | Boss armor = the armor type **Divine**, with its own row in the damage table. **Existing heroes that feel like bosses keep it** | your answer | 7.2 |
| D16 | One gadget makes **other** units invisible, for the tax convoy | your feedback | 10.4 |
| D17 | Contract weights are balancing and come **last** | your feedback | step 10 |
| D18 | Raid bosses stay open for everybody; new bosses only appear when he arrives | your feedback | 7.1, 7.5 |
| D19 | **People, lore texts and announcements are part of every step.** The NPCs belong to his slot and start the events | your feedback | 17 |

**Fallen away:** gold for killing him, marks and the evil teams' own vault, map pages that drop, the Gift, the three
titan modules, accusing him in public, shared control for Ironforge, the Long Road, six keys, the stolen key, "the
killer gets the XP", the earliest turn for the undead, the corruption he does not know of, joining a team on the
scoreboard.

---

## B. Problems I found, and what I need from you

### B.1 Problems in the code or the engine

Each has a solution in the plan. The first three change something you or I assumed before.

| # | Problem | Where I saw it | Solution in the plan |
|---|---|---|---|
| **P1** | **C'Thun and N'Zoth start at level 20, the maximum.** XP alone would do nothing, and their spells have no level left either: see P1b | `AhnqirajLegends.cs`, `BlackEmpireLegends.cs`: `StartingXp = 41800` = exactly level 20 with your XP table; `MaxHeroLevel=20` | your idea to raise their maximum is **required**, not optional: `MaxHeroLevel` 30 for them, everybody else is stopped at 20 by script (16.5, test T6) |
| **P1b** | **You remembered right: their quests use up the scaling.** Each god has 3 spells with 3 levels = 9. Both start with 7 points missing; three quests give back 2 + 2 + 3 = 7. After that everything is learned | `AddSkillPoints(-7)`; `QuestDesolation`, `QuestFreshMeat`, `QuestWarOfTheShiftingSand`; `QuestDestruction`, `QuestWorldStone`, `QuestAlignement` | the spells grow **by script** with the god's level above 20, on top of the learned level. No new spell levels: they would let the player skip the quests. Skill points from level 21 on are taken away again for the same reason (16.5, tests T6 and T10) |
| **P2** | **More than 8 units have Divine armor: 13**, among them C'Thun, N'Zoth, Kil'jaeden, Archimonde, Cenarius, the Frozen Throne and the Avatar of Sargeras. I had only counted units that set it themselves. Lowering the row would make all of them twice as hard | stock values + `UnitData` | 7 boss-like heroes **stay** and get tougher against armies, as you want. The other 6 move to Hero armor; both columns are identical in your table, so nothing changes for them (7.2, step 4a) |
| **P2b** | **The 7 that stay take only about half the damage from armies.** Heroes hurt them as before. That makes some quests of others harder: "kill C'Thun" (Druids, Sentinels, Warsong), "kill N'Zoth" (Sentinels, Warsong) | quest classes, 7.2 | one dial per hero: its life. Start unchanged, measure in step 4a, then lower it if a kill takes too long |
| **P3** | A level loss with `UnitStripHeroLevel` also takes a **learned spell point**, and people report bugs with it | forum reports | he gets the point back when he regains the level. Script remembers the skills (16.4, test T7) |
| P4 | **3.0 items cannot be built from the repo yet.** The `patch3` variant only adds units | `Variants/Patch3Data.cs` | equipment is its own late step (7). Steps 1 to 6 use the six classic item places. Q6 |
| P5 | There is an event for "unit is loaded", but I found none for "unit gets out" | `UnitTypeEvent.IsLoaded`, `IsUnitLoaded` | ask `IsUnitLoaded` every 0.25 s while he is inside (13.8) |
| P6 | A loaded transporter shows its cargo and not its damage, as you said | your note; Steam Tank `h01P` works like this | a "Weapons online" icon with the numbers, a changed name, a visible effect (13.8, test T1) |
| P7 | **How does the titan leave Northrend?** It is a ground unit, the tomb is in the Storm Peaks, his faction may live in Kalimdor or Outland | map | an orbital drop: one free jump to the capital of his faction, later jumps for Favor (13.8) |
| P8 | `ChoiceDialogPresenter` waits 4 s, closes after 24 s, and picks by itself if only one choice is left. My concept wanted it for contracts | `ChoiceDialogPresenter.cs` | own small dialog class, like `GarithosCampaign.cs` does it (step 3) |
| P9 | An allied player also **shares XP** with him | `PlayerAllianceExtensions.cs` sets `SharedExperience` | the diplomacy table sets each flag on its own (2.3) |
| P10 | The Legion's copy must not be attacked on sight, but a Legion unit always is | alliances work per player | the copy belongs to an unused player number, as the Kodo Caravan does (16.3, test T9) |
| P11 | **Ironforge would nearly always win him.** Its board offers a commission every 8 turns, so about 5 points until turn 40. Everybody else has a cooldown of 10 turns after each contract, so about 3 | 4.1, 5.2 | commissions give **no points** until the weights come in step 10 |
| P12 | Ties will be common: about 13 contracts spread over up to 11 clients | 3.2 | the tie rule of 13.9 decides often. Weights (step 10) make ties rarer |
| P13 | **A quest title may exist only once per faction**, a second one throws an error. Contracts repeat | `Faction.cs`, `AddQuest` | every contract title gets a running number: "The Missing Patrol (No. 7)" (step 3) |
| P14 | **"Single on the scoreboard" means: he never changes his team.** Then nothing that works per team reaches him: shared vision, the bots' help in defence, the win | `Team.cs`, `AiRecall.cs` (compares teams), `TeamVictory.cs` | alliance and vision are set by script (13.9). He is never counted as an 11th member, so `TeamVictory.Count` needs no change. The win message names him too (step 6c). Bots of his side fight beside him, but send no help home for him |
| P15 | The bot's escort forgets its target as soon as that hero dies | `AiMissions.EscortTarget` | the support hero registers it again every 5 s (step 1) |
| P16 | The NPCs are units of an active player. Bots could count them as an army or a target, and a leaver's units are handed over | `AiAutopilot.TakeOverLeaver` | invulnerable, no food, no attack; removed before a hand-over; one bot game with the dump open (step 1) |

**Good news:** the shared-vision event at turn 14 needs no exception, because he stays alone in his team: vision is
only given inside a team (`Team.cs`). And the bot already has an **escort** function (`AiApi.RegisterEscort`), so the
support hero needs no movement code.

### B.2 A bug in today's map, independent of Brann

`FactionSurvival.cs` compares faction names that no faction carries (the mistake of `LESSONS.md` rule 23):

| List | Written | Real name | Effect |
|---|---|---|---|
| `_noHallFactions` | "Knights of the Ebon Blade", "Defias Brotherhood", "Centaur Khans" | "Ebon Blade", "Defias", "Centaur" | without a CP they can get a refugee base after 60 s, although the list should prevent it |
| `_seats` | "Dragonmaw Clan", "Naga of Azshara", "Draenei" | "Dragonmaw", "Nazjatar", "The Exodar" | their seat is only known if `Conquest` registered it |

Found by reading, not in a game. I would fix this **before** step 1, because Brann needs the first list.

### B.3 Open questions

**Answered by you** and worked in: one key instead of six, Illidan takes an item, Brann knows of his corruption, no
earliest turn for the undead, the commissions wait for the weights.

**Left open on purpose.** Nothing before step 7 depends on them, except the look of the titan:

| # | Topic | How the plan handles it until you decide |
|---|---|---|
| Q6 | the 3.0 version and your inventory work | equipment is its own step (7). Everything before uses the six classic item places |
| Q8 | your rework with neutral factions and a pool of bot slots | the plan only asks `MayHire` and `Hunts` (C.4). The alarm of Nazjatar starts with simple landings (8.7) |
| Q9 | the model of V0-L7R-0N | placeholder: the Titan Colossus of Uldum (`nZu9`), scale 1.5 |

**New or still small.** The *default* counts if you say nothing:

| # | Question | *Default* |
|---|---|---|
| **Q11** | **Which heroes feel like bosses?** My list: C'Thun, N'Zoth, Avatar of Sargeras, Iso'rath, Kil'jaeden, Archimonde, Lich King | these 7 stay in boss armor. Cenarius goes to Hero armor: 900 base life, and he walks with an army like any other hero |
| **Q12** | How strong may the spells of the Old Gods get? | "amounts" up to x 2.25 at level 30, areas up to x 1.5 (table in 16.5). Realistic at turn 60: x 1.2 to 1.5 |
| **Q5** | If he is undead: can he still take contracts from good factions? | no, only from the Legion team |
| **Q7** | The strongest faction may also have the most contracts. Then the titan makes the leader even stronger. Limit it? | no limit in the first version, measured in step 10 |

---

## C. Architecture

### C.1 Folder and classes

Everything lives in `src/WarcraftLegacies.Source/ShatteredLegacies/Adventurer/`. Many small classes, because of the
Lua limits (`LESSONS.md` 7). The bot is only used through `AiApi`.

| Folder | Classes | Step |
|---|---|---|
| (root) | `AdventurerSetup`, `AdventurerConfig` (all numbers), `AdventurerState`, `AdventurerDef` | 1 |
| `Slot/` | `BrannFaction`, `Diplomacy`, `Liberation`, `Revival`, `SupportHero` | 1, 3 |
| `Brann/` | `BrannSpells`, `Blunderbuss`, `Beacon`, `RelicSavant`, `TitanWatcher`, `SaddleUp`, `DamageRules` | 1 |
| `World/` | `Favor`, `Workshops`, `Inn`, `Routes`, `OddJobs` | 2 |
| `Digs/` | `Anchors.g`, `Dig`, one class per site type, `Clues`, `Survey`, `Relics`, `Unseen` | 2, 7 |
| `Contracts/` | `ContractDef`, `Contract`, `ContractQuest`, `Board`, `MenuDialog`, `Escrow`, `Distress`, `Regions.g`, `Locks`, `AidLedger`, `Loyalty`, `Sweeteners`, `BotClients` | 3, 7 |
| `Contracts/Catalogue/` | one small class per contract | 3, 8 |
| `Bosses/` | `BossFrame`, `BreakBar`, `WeakPoint`, `Telegraph`, `RotatingBeam`, `Loot`, one class per boss | 4, 6, 9 |
| `Insurgency/` | `Director`, `Insurgency`, one class per type | 4, 8 |
| `Hunt/` | `HuntDirector` (who killed him), `ScourgeRaising`, `UndeadBrann`, `Impostor`, `SoulDrain`, `Whispers`, `Awakening` (level and spells of the gods), `LevelCap`, `Purify`, `ItemThief`, `Rumours` | 5 |
| `Titan/` | `Obelisks`, `KeyDig`, `MapWindow`, `Tomb`, `Voltron`, `TitanSpells`, `OrbitalDrop`, `PickASide` | 6 |
| `Story/` | `TextLine`, `Tell`, `Npc`, `Cast`, `Lines*.g` | 1, then every step |
| `Equipment/` | `Smith`, `Loadout`, `Gadgets` | 7 |
| `Dungeons/` | `BrannDungeons`, `NazjatarAlarm` | 9 |

### C.2 State that several systems share

One class, `AdventurerState`. `internal static` without `readonly`, one instance, no save needed.

| Field | Written by | Read by |
|---|---|---|
| `Hero`, `Owner`, `IsHuman` | Slot | all |
| `Standing` = Neutral / Undead / Joined | `UndeadBrann`, `PickASide` | Diplomacy, Board, Titan |
| `HostileTo[]` per player | Contracts, Hunt | Diplomacy (the only place that sets alliances) |
| `KillsByScourge`, `Corruption` 0 to 3, `ProtectedUntil` | `HuntDirector`, `Purify` | Hunt, Contracts, Story |
| `SideSlot`: the player he is sworn to, or none | `UndeadBrann`, `PickASide` | Diplomacy, Board, Titan, scoreboard line |
| `Active` contracts, `Points[24]` per player slot | Contracts | Loyalty, scoreboard |
| `ObelisksRead` 0 to 6, `KeySite`, `Key`: hidden / found / used, `NextDigAt` | Titan | Titan, map window, `Cast` |
| `Stolen`: item, turn, parts absorbed | `ItemThief` | `ItemThief`, Smith |
| `Favor` = the lumber of his player | Favor | all |

Two rules that save trouble later:

- **Points belong to a player slot, not to a faction name.** Factions change through fallbacks, the slot stays.
- **Only `Diplomacy.Refresh()` sets alliances.** Everything else changes the state and calls it. It also runs every 5
  s, because teams change through accords, conquests and splits. For a sworn Brann it copies the relations of
  `SideSlot`; his own team never changes (P14).

### C.3 Changes in existing files

Each one marked `[SL]` with a row in `docs/WARCRAFT_LEGACIES_UPSTREAM.md`, in the same drop.

| File | Change | Step |
|---|---|---|
| `Timelines/Core/FactionSurvival.cs` | the names of B.2, plus Brann | 1 |
| `Setup/PlayerSetup.cs`, `Setup/TeamSetup.cs` | the slot, the team "Explorers' League" | 1 |
| `mapdata/.../Info.json` | player 17 with start location and own force, "19 Players" | 1 |
| `GameLogic/GameEnd/PlayerLeaves.cs` | Brann's slot goes to `SupportHero` | 1 |
| `ShatteredLegaciesSetup.cs` | one line `Adventurer.AdventurerSetup.Setup()` | 1 |
| `MacroTools/ControlPoints/ControlPointManager.cs` | `Func` for the recipient of a capture, and for the damage factor | 3 |
| `MacroTools/Quests/Objective.cs` | colour of the minimap symbol as a property, default 255, 255, 0 | 3 |
| `IronforgeFaction.cs` | three League quests only without a human Brann | 3 |
| `war3mapMisc.txt` | column 7 (Divine) of the seven `DamageBonus` rows; later `MaxHeroLevel` | 4, 5 |
| `UnitData` of 6 units | `udty` divine -> hero (list in 7.2) | 4 |
| `Shared/UnitTraits/InfiniteInfluence.cs` | a list of extra "vessels" besides own heroes; `Radius` can be raised | 5 |
| `SpawnTentacle.cs`, `UnstableEvolution.cs`, `InspireMadness.cs` | one static `Func<unit, float> Power`, default 1, multiplied into life, damage, radius, number | 5 |
| `QuestPlague`, `QuestDarkPortal`, `FirelandInvasionEvent`, `GreatAllianceTaxation`, `QuilboarPlague`, `UldumVeil`, `UngoroCrater`, `AqirTunnel` | see 5.3 | 8 |
| `Events/TeamVictory.cs` | the win message and the MMD result also name a Brann who is sworn to the winning team. `Count` stays | 6 |
| `VoidDungeons.Open` | `BrannDungeons.Evict` first | 9 |

### C.4 Prepared for your faction rework

You plan neutral factions and a pool of bot slots. How it will look is open (Q8), so this stays small on purpose. No
Brann code asks "is this faction evil?" directly. It asks two functions in `Diplomacy`, which today use
`Alignment.IsEvil`:

- `MayHire(player)`: today every good faction,
- `Hunts(player)`: today every evil faction.

Later a neutral faction can answer both as you like. *Note:* Brann's own team is neither good nor evil for
`Alignment`, also after he picked a side. Code that wants to know where he stands must ask `SideSlot`.

### C.5 Object ids

Third letter **j** (`?Zj?`). Free today: all abilities, items, upgrades, buffs and heroes. Taken: the units `nZj0`,
`nZj1`, `nZj2`, `nZj8`, `nZj9`, `nZjc`. Run `check_case_collisions.py` after each step.

| Range | For |
|---|---|
| `HZj0`, `HZj3`, `HZj4` | Brann, the undead look (skin only), the impostor |
| `hZj5`, `hZj6` | V0-L7R-0N, its wreck |
| `hZj7`, `hZja` | Beacon, Titan Watcher |
| `hZjb`, `hZjd`, `hZje`, `hZjf` | smith, obelisk, key chest, tomb door |
| `hZjg` to `hZjz` | dock master, boundary stones, companions, contract props |
| `eZj0` to `eZj9`, `oZj0` to `oZj9` | the people of 17.2 and the witnesses (one type per look, names by script) |
| `nZjk` to `nZjz` | bosses and their helpers |
| `AZj0` to `AZj9` / `AZja` to `AZjz` | his own abilities / board, titan, gadgets, bosses |
| `IZj?`, `RZj?`, `BZj?` | relics and the key, tech marks, buffs |

One new generator writes them all: `tools/shattered-legacies/content/adventurer.py`.

### C.6 Rules for every step

1. **One step = one delivery** (your patch workflow). Big steps are split where the text says "drop 6a, 6b".
2. Everything from the check list of `AGENTS.md`: compile check, `check_refs`, `using_check`, `scope_check`,
   `check_json`, ability levels, model paths, dummy orders, case collisions, `food_rules`.
3. Every new skill: learn it to level 2 by hand first (`-testkit brann`, `-autopilot off`). Hero abilities as bases.
4. Repeating work through `AiApi.Every`. Only the rotating beam (0.1 s) has its own timer, with a comment.
5. Nothing that differs per player inside synced code. Clues, lights and the map window exist for everybody and are
   only **visible** for Brann.
6. In death, damage and owner events: only write down what happened, do the work one 0 s timer later.
7. Never call `SetPausedEx` or `ShowUnit` without its partner. One helper class, `Hide(unit)` / `Show(unit)`.
8. Texts players read go through `Story/Tell`, which uses `Loc.Get`. **No system is finished without its lines from
   section 17.**
9. A dump section `BRANN` from step 1 on. Without it nobody can balance this later.
10. Changelog, `docs/TODO.md` and `docs/FEATURES.md` in the same drop. The version number only when you ask.

---

## D. The steps

### D.0 Overview

| Step | Content | Needs | You can judge |
|---|---|---|---|
| **0** | ten engine tests, no game content | -- | do the ideas work at all? |
| **1** | slot, hero, diplomacy, support bot, **the story tools and Magellas** | 0 | does the slot run a full game without harm? |
| **2** | workshops, Favor, routes, digs, Odd Jobs | 1 | is moving and digging fun for 15 minutes? |
| **3** | contracts: engine, board, first 8 | 2 | do other players use him? |
| **4** | bosses: frame, armor, first 3 + 2 insurgencies | 3 | does interrupting work? Do armies suffer? |
| **5** | the Hunt: Fel Horde, Old Gods, Illidan, Legion, Scourge | 3 | do evil players hunt him? |
| **6** | obelisks, the key, tomb, **V0-L7R-0N**, picking a side | 4, 5 | is there a good end? |
| **7** | equipment (3.0), gadgets, sweeteners | 3; 3.0 build | does he stay interesting after turn 25? |
| **8** | the other contracts, all insurgencies, raids | 4 | is it still fair? |
| **9** | dungeons, last bosses, Nazjatar alarm | 6, 8 | the full game |
| **10** | contract weights, balance, other adventurers | all | -- |

```
0 -> 1 -> 2 -> 3 -+-> 4 -+-> 6 ----------+-> 9 -> 10
                  |      |               |
                  +-> 5 -+   4 -> 8 -----+
                  |
                  +-> 7 (also needs the 3.0 build)
```

**Two good places to stop:** after step 4 (a complete mercenary without an end game) and after step 6 (the whole idea,
with fewer contracts). I moved the end game **before** the big contract catalogue, because everything you decided last
hangs on it.

**Where each piece is built** (every contract, boss, route and chapter exactly once):

| | 2 | 3 | 4 | 6 | 7 | 8 | 9 |
|---|---|---|---|---|---|---|---|
| Contracts | Odd Jobs | OP-1, 2, 3, 6; DW-1, 6; TH-1, 2 | DW-4, 5; IN-3, 7 | -- | -- | EV-1 to 8; TH-3, 4; DW-2; OP-4, 5, 7; RA-1 to 6; IN-1, 2, 4, 6, 8, 9, 10, 11 | DW-3; IN-5 |
| Bosses | -- | -- | B1, B2, B3 | B12 | -- | B4, B5, B6, B7 | B8, B9, B10, B11 |
| Routes | R1, 2, 5, 6, 7 | -- | -- | R3, 4, 8, 10, 11 | -- | -- | R9 |
| Site types | rune path, guardian, statue | -- | -- | two crystals, trapped corridor | -- | haunted camp | -- |
| Journal | J1 | J3, J4 | J2 | J8 | -- | J5 | J6, J7 |
| Workshops | 4 | -- | -- | -- | the other 9 | -- | -- |
| People (17.2) | masters | N2 | -- | N8, N9, N13 | masters | N3 | -- |

*Not in the table:* step 1 has the story tools and N1; step 5 has the five hunt effects and N4 to N7, N12, N14. The
witnesses (N11) and all lines come with their contract, boss or chapter.

IN-6 comes in step 8 without its boss; Sivara follows in step 9.

---

### Step 0: Engine tests

**Goal:** ten questions that no file can answer. All through one debug command `-testkit bt1` to `bt10`, thrown away
or kept as a regression test.

| Test | Build | Passed if | If not |
|---|---|---|---|
| **T1** transporter | copy of the Steam Tank (`h01P`) with a cargo hold that only takes heroes (as Acherus: `AZe2`), capacity 1 | attack is off when empty and on when loaded (`UNIT_WEAPON_BF_ATTACKS_ENABLED`, as in `AcherusFlight.cs`); the icon with the numbers is visible while loaded; when it dies, the hero stands beside it alive | the script hides the hero instead of a cargo hold. It still behaves like a transporter |
| **T2** delayed circle | radius 350, 2.0 s, against 40 footmen | one hero walks out, a group ordered as one loses about 40% | change delay or radius in 7.2 |
| **T3** Unseen | a unit with `Agho` attacks | it stays invisible | add `Apiv`; else a script hides it again after each hit |
| **T4** map window | one picture, 16 tiles, an X, a close button | looks right at 16:9 and 21:9, nothing reacts for other players | the book window with text (13.4, plan B) |
| **T5** boss armor | a unit with Divine and the new column, attacked by footmen, a hero and spells | damage as in the table of 7.2 | -- |
| **T6** level 21 | `MaxHeroLevel=30`, C'Thun gets a level; a normal hero at 20 gets XP and a quest reward | C'Thun shows 21 **with no new skill point left over**, his quests still give theirs; the other hero stays 20 and his skills are unchanged | ranks in the name ("C'Thun, Awakened III") and stats by script, `MaxHeroLevel` stays 20 |
| **T7** level loss | a level 10 hero with all points spent loses one level, then regains it | level 9, no lost skill after regaining, XP bar sane | remember all skills, rebuild the hero by script |
| **T8** capture hook | a unit of A "captures" a CP, the hook gives it to B | one owner change, income goes to B, quests of B count, A's do not | -- |
| **T9** impostor | a unit of player 15 (index 14, not in the lobby), passive to all good players, shared control for the Legion | good units ignore it, the Legion can steer it, no other unit is affected | the Legion bot and player only give it a target, a script moves it |
| **T10** stronger spell | on N'Zoth, by script: area of *Mind Confusion* (`ABILITY_RLF_AREA_OF_EFFECT`), damage and number of *Corrupt Blood* (`ABILITY_RLF_DAMAGE_PER_SECOND_NDO1`, `ABILITY_ILF_NUMBER_OF_SUMMONED_UNITS_NDO2`), cooldown of *Sleep* (`BlzSetUnitAbilityCooldown`) | the next cast uses the new value, also after learning the next level, and a second unit with the same spell is unchanged | the spell becomes a script spell like C'Thun's *Spawn Tentacle*, or a second ability with fixed ranks is swapped in |

**Done when:** the result of each test is written into this file. Steps 4 to 6 depend on T1, T2, T4, T5, T6 and T10.

---

### Step 1: The slot and the hero

**Goal:** a human can play Brann from start to end, a bot follows Ironforge, and nothing else in the map changes.

**Spec:** 2.1 to 2.3, 2.5 to 2.7, 9, 15, 17.1 to 17.3, 17.11.

| Part | Work |
|---|---|
| Data | `Info.json` (player 17, start 11232, -4736, own force); `HZj0` from the 24p Brann `24p:H04Q` with the values of 9.1; model and skin (2.2) through `wl_install_model.py`; abilities on hero bases |
| Faction | `BrannFaction : Faction`, name "Explorers' League", colour Snow, no object limits except his own; `LegendaryHero` "Brann Bronzebeard", created with `ForceCreate` at the great forge |
| Diplomacy | table 2.3 as code; `MayHire`, `Hunts`; refresh every 5 s and on `PlayerData` team changes |
| Kit | Q, W, E, R, F of 9.2; `DamageRules` (9.4): one handler on his damage, factors from the config |
| Survival | add his name to `_noHallFactions`, fix the names of B.2 |
| Revival | 2.5, first version: always at Ironforge |
| Support hero | `SupportHero`: `AiApi.RegisterHeroOnlyFaction`, then `AiApi.RegisterEscort(brann, _ => strongest hero of Ironforge)`, again every 5 s (P15); for a leaver first end everything he has running |
| Story | `TextLine`, `Tell`, `Npc`, `Cast`, the generator for the lines; **N1 Magellas** with his first line. All later steps only add lines and people |
| Dump | section `BRANN`: level, gold, Favor, deaths and killers, distance walked |

**Test:** `-testkit brann` (level 10, free points), every skill to level 2. One bot game of 60 minutes with Brann as
bot, one with a human who leaves at minute 10. Multiplayer with two clients to minute 2, because it touches the start.

**Done when:** no refugee camp appears for him; no good unit attacks him and he cannot attack them; the bot hero stays
within 1,500 of Ironforge's army for most of the game; no change in the income or CP numbers of the other bots;
Magellas speaks once, only to Brann, and no bot attacks or counts him.

**Risk:** a passive alliance makes `IsPlayerAlly` true. Bots may "defend" him. If so: `AiApi` method "ignore as ally",
with a line in the bot changelog.

---

### Step 2: The world

**Goal:** 15 minutes of useful things to do alone. No contracts yet, so Favor comes only from digs and Odd Jobs.

**Spec:** 3, 5.7, 10.5, 11, 12.1 to 12.5, appendices B and C.

| Part | Work |
|---|---|
| Favor | lumber of his player, cap 15, one method `Favor.Pay(cost, reason)` for all systems |
| Workshops | 4 of the 13: Ironforge, Dalaran, Booty Bay, Gadgetzan. Potions, revival, closed when the town is hostile |
| Routes | R1, R2, R5, R6, R7. One class, data as a table |
| Digs | generator `dig_sites.py` writes `Anchors.g.cs` from appendix B; the 5 selection rules (12.2); site types *Rune path*, *Sleeping guardian*, *Broken statue*; Survey; relics as items |
| Odd Jobs | 5.7 |
| Journal | J1 only, as the tutorial. Magellas starts and ends it (17.4) |
| Texts | one line per workshop and dock master, Odd Jobs, two clue texts per theme |

**Bot:** nothing, the support hero does none of this.

**Test:** `-testkit dig <site>` starts a dig at once. Ten digs by hand in different regions. `-testkit routes` flies
all routes.

**Done when:** every anchor of the first ten digs can be reached; no dig takes longer than 5 minutes including the
way; the player has something to do for 15 minutes; two clients stay in sync.

---

### Step 3: Contracts

**Goal:** other players and bots can hire him, and his work is counted.

**Spec:** 2.4, 4, 5.1, 5.2, 5.5, 15.1, 15.2.

**Drop 3a, the engine:** `ContractDef` (data) and `Contract` (state machine of 4.3); `ContractQuest : QuestData`, so
F9 and the minimap symbol come for free, with a running number in the title (P13); escrow; Board with `MenuDialog`:
button (3, 1) at the Hourglass for clients, the ability *Field Journal* for Brann; `Hourglass.Give` for every faction
that has none; Distress, regions and locks; OP-1, OP-2, DW-1, DW-6.

**Drop 3b, side effects on others:** the capture hook and `Liberation` (2.4); named aggressor and his 120 s after the
end; TH-1, TH-2; OP-3, OP-6; `BotClients`; Aid Ledger; sweeteners *None* and *Open Doors*; Journal J3, J4.

**Loyalty counter:** from the first contract on, `Points[slot] += 1` for each completed contract, whatever its size or
type, except Ironforge's commissions (P11). Shown as one scoreboard line: "Explorers' League: Quel'thalas 3, Ironforge
2". Nothing uses the number until step 6.

**Story:** the witness (N11) is part of `Contract`: no spawn, marker or timer before Brann has reached him. Lines of
17.8 for the first 8 contracts, Springspindle (N2) with J3.

**Test:** `-testkit post <contract> <player>` posts for any player, `-testkit distress <player>` forces the offer.
Each contract once completed, failed, abandoned and void (client defeated). Bot game: at least 5 postings in 60
minutes.

**Done when:** escrow never loses gold in any of the four ends; a captured CP changes its owner exactly once; no
posting is possible against the rules G3 to G6; F9 stays readable after 15 contracts (finished ones are switched off,
`IsEnabled`).

**Risk:** quests cannot be deleted in this quest class, only hidden. If F9 gets too long, reuse finished
`ContractQuest` objects.

---

### Step 4: Bosses

**Goal:** the frame for all bosses, tried out on three small ones.

**Spec:** 6, 7.1 to 7.4 (B1 to B3), 7.6.

**Drop 4a, armor:** 6 of the 13 units of 7.2 from Divine to Hero, then the new column in `war3mapMisc.txt`. Alone in
one drop, so a mistake is easy to see. *Check:* damage on the Frozen Throne, the mine and Cenarius is the same as
before. C'Thun, N'Zoth, Kil'jaeden, Archimonde and the Lich King take about half from units and the same from heroes.
Then one bot game each with Sentinels and Warsong: do they still kill the Old Gods? If not, lower the life (P2b).

**Drop 4b, frame:** the three lines per boss (17.9); `Telegraph` (circle, cone, line, grid; hero and unit damage by
tier), `BreakBar`, `WeakPoint`, phase gates, `RotatingBeam`, leash and reset, credit, loot. Then **B1 Ironaya**.

**Drop 4c:** B2 Stitches with insurgency IN-3, B3 Thermaplugg with IN-7, DW-4, DW-5; the insurgency stages and the
director with only these two; Journal J2.

**Bot:** bots attack a boss like a creep camp. In local mode (6.4) it is weaker.

**Test:** `-testkit boss <id> [tier]`; `-testkit army 40` puts 40 units against it. Measure time and losses.

**Done when:** times are within 25% of the table in 7.2; a player reads each telegraph without explanation; no boss
leaves its arena; 40 a-moving units lose at least half against a tier II boss.

**Risk:** many ground effects at once. Limit: 12 telegraphs per arena.

---

### Step 5: The Hunt

**Goal:** every evil faction has its own reason to kill him.

**Spec:** 16, 17.7.

| Drop | Content | Notes |
|---|---|---|
| **5a** | `HuntDirector`: who killed him, protection for 4 turns, one place that calls the five effects; **Fel Horde** (level loss, XP shared by all their heroes); *Rumours* | the smallest effect first |
| **5b** | **Old Gods, part 1:** corruption, the quest "Black Water", `Purify` with N4, N5, N6, the camp of N7, the vessel hook in `InfiniteInfluence` | works without any new level |
| **5c** | **Old Gods, part 2:** `LevelCap` with `MaxHeroLevel=30`, `Awakening` with the growing spells | needs T6 and T10. The level cap touches **all** heroes: alone in one drop, one bot game |
| **5d** | **Illidan**: the stolen item, absorbed in 5 parts | with classic items; the 3.0 gear follows in step 7 |
| **5e** | **Legion**: the impostor | needs T9 |
| **5f** | **Scourge**: three kills, the Butcher at Scholomance, rescue, `UndeadBrann` with his changed kit, board for the Legion team, four Scourge orders | the biggest part |

Illidan moved here from step 6, because he no longer needs keys.

**Bot:** all effects are automatic. Only the impostor needs a program (16.3). An evil bot hero within 2,500 of an
obelisk beam goes there if he has nothing more important.

**Test:** `-testkit kill <faction>` lets a faction kill him. `-testkit undead` jumps to the third kill. `-testkit
awaken <level>` sets both gods to a level from 20 to 30. After each effect: play 10 more minutes, because most errors
come later (revival, alliance, open contracts).

**Done when:** each effect works for a bot and for a human of that faction; undead Brann can still quest, sees and is
seen by the team of the Scourge, and still stands alone on the scoreboard; no hero except C'Thun and N'Zoth is ever
above level 20; the three skill point quests of both gods and their ultimates still work at level 25; no spell or
potion removes the corruption, each of the three places does; a stolen item comes back when Illidan dies in time.

---

### Step 6: The end game

**Goal:** obelisks, the key, tomb, titan, picking a side.

**Spec:** 13, 7.4 (B12), 17.5, 17.6.

| Drop | Content |
|---|---|
| **6a** | `titan_maps.py` makes the 31 pictures; `MapWindow`; 6 obelisks with their scouts (N9); the one key and `KeyDig`; routes R3, R4, R8, R10, R11 (without them he cannot reach all obelisks); two more site types; *From the Archives* sweetener; J8 with Mimiron's lines |
| **6b** | **V0-L7R-0N** alone, in an empty arena: boarding, weapons, four abilities, death, wreck, repair, orbital drop |
| **6c** | the tomb: the Custodian (N8), door, B12, titan awakes, `PickASide` with alliance and vision by script, Story lines, the Scourge variant |

**Order inside 6b matters:** first the unit without any quest around it (`-testkit titan`), because T1 only proves the
principle.

**Test:** `-testkit obelisk <n>` reads n obelisks, `-testkit key` gives him the key and level 14 in front of the door.
Picking a side with a human client, a bot client, a client who has changed his faction or his team, and a tie. The
titan dies with him inside, on land, at a bridge and during an orbital drop.

**Done when:** 40 to 45 normal units and the titan are about equal (13.8); he joins the right player in all tested
cases; after joining, no leftover alliance or vision with old partners exists; the scoreboard still shows him alone;
the key cannot be found by trying in less than 15 turns; the window works for two Brann players in two different games
(classic and widescreen).

**Risk:** the change of side is the moment with the most possible errors: running contracts, hostile docks, Ironforge.
The list in 13.9 must be done in exactly that order.

---

### Step 7: Equipment and gadgets

**Goal:** reasons to change his gear, and the sweeteners that hand out gear.

**Still open (Q6).** This step is a sketch until you decide about 3.0. If the 3.0 build is not ready, do step 8 first.

**Spec:** 10, 4.6.

**First:** the CLI variant `patch3` must also add items and abilities (today only `UnitData.patch3`). Then: 8 slots
Field and Relic, the limits of 10.4, the trinkets, **Cloak of Shadows** for the convoy, five items with 3.0 abilities,
contract tags on every posting, the other 9 workshops, companions and *The Master's Hand*, Titan items.

*If you want the convoy help earlier:* the Cloak also works as a classic item with charges. It can move to step 3.

**Done when:** a third active item is refused; gear survives death, the change to undead and picking a side; no
hero of another player can use or carry it.

---

### Step 8: The rest of the catalogue

**Goal:** all 42 contracts, 11 insurgencies, 6 raids.

**Spec:** 5, 6, 7.5, 14.

| Drop | Content |
|---|---|
| **8a** | event contracts EV-1 to EV-8. Each one is one hook in one existing file. **EV-4 (tax convoy) first** |
| **8b** | TH-3, TH-4, DW-2, OP-4, OP-5, OP-7 |
| **8c** | insurgencies 1, 2, 4, 6, 8, 9, 10, 11 with B5, B6, B7; B4 with J5; the Unseen (12.3) with IN-11 |
| **8d** | raid contracts RA-1 to RA-6 |

Each drop brings its witnesses and lines (17.8), its omens and boss lines (17.9). Karnik (N3) comes with J5.

**Done when:** each event contract was tested with the event starting **before**, **during** and **after** it; without
Brann every event behaves exactly as today (compare two dumps).

---

### Step 9: Dungeons

**Goal:** Nazjatar, Shadowforge, the Deadmines, and the alarm.

**Spec:** 8, 7.4 (B8 to B11).

Order: enter and evict with an empty dungeon first, then B9 Magmus with J6, then DW-3 with B10, then B8 with IN-5,
then Sivara and the Behemoth with R9 and J7, and **last the alarm of 8.7** with the lines of the bells (17.9), because
it can start an invasion. The version with Nazjatar as a real bot faction is only an idea for later (Q8).

**Done when:** a fallback starts while he is inside, and the new faction finds the dungeon exactly as today.

---

### Step 10: Balance and more heroes

- **Contract weights** (your D17). One table `size and type -> points`. Look at the dumps first: who gets him, how
  often is it Ironforge, how often the leading team? Candidates: S 1, M 2, L 3; commissions of Ironforge half.
- The dials in this order: `BossPower`, Weak Point 4%, damage to units, level cap of the Old Gods, titan strength.
- **A second adventurer** (Chen first: he exists in stock WC3). He needs his own `AdventurerDef`: a way to break a
  bar, to hit a Weak Point, to make light, to search. All contracts, obelisks and enemies stay the same.

---

## E. After every step

| Question | Healthy | Look at |
|---|---|---|
| Brann's share of all player unit kills (without the titan) | below 3% | G9 |
| CPs a client regains per Regional Contract | 1 to 2 | TH group |
| contracts completed / accepted | 65 to 80% | time limits |
| time without anything to do | below 40 s on average | digs, Odd Jobs |
| deaths by evil heroes in 60 minutes | 3 to 6 | Rumours, routes |
| how he ends: joined / undead / nobody | 60 / 20 / 20% | kills by the Scourge, obelisks |
| turn in which the tomb opens | 38 to 48 | hero level 14, cooldown of the key dig |
| turns from the 6th obelisk to the key | 1 to 4 | 13.3 |
| level of C'Thun and N'Zoth at turn 60 | 20 to 25 | 16.5 |
| purifications per game, if he was corrupted | 1 to 2 | 16.5: 0 means nobody understood it |
| Story lines from Brann in 60 minutes | 4 to 8 | 17.10 |
| units an army of 40 loses at a tier II boss, without / with him | 20 to 30 / 5 to 12 | 7.2 |

---

# Part II: Specification

The section numbers follow the old concept, so notes you have stay valid. Section 1 is not needed any more, section 17
is new.

## 2. The slot

### 2.1 Which player number

**P18 (index 17), *default*.** Do not use P22, although `docs/DESIGN.md` lists it as free:
`Factions/TaurenTribes/Mechanics/LongMarchDeparture.cs` uses index 21 as the "Kodo Caravan" player during the Long
March.

| Slot | State in the main map | Verdict |
|---|---|---|
| P11, P14 | reserved for splits (`SplitFaction.FreeSlotOrder`) | no |
| P15, P18 | no preplaced units, no `Player(14)` / `Player(17)` in the code, not in `Info.json` | **P18**, P15 as reserve |
| P21 | 187 preplaced creeps go through `NeutralHostileSetup` | no |
| P22 | the Kodo Caravan (index 21) | no |

- Colour: **Snow** (*default*). No faction uses Snow or Peach today.
- A new entry in `Info.json` (player, start location, its own force) and "19 Players" in `RecommendedPlayers`.
- Team: a new team **"Explorers' League"** with one member. `TeamVictory` (11 members) is not affected.
- Add him to `FactionSurvival._noHallFactions`. Without that he gets a refugee camp after 60 s, because he has no hall
  and no CP. Use the name constant of the faction, not a typed name (problem B.2).

### 2.2 The model

Your link: <https://www.hiveworkshop.com/threads/brann-bronzebeard.350035/>. What to know before you import it:

- It is a **texture, not a complete model**: `Textures\BrahnBronzebeard.blp`, 512 x 512, about 554 KB, by
  ZethHolyblade. It belongs on a base model by **TurieL**. Without that model the file does nothing, so get both.
- It is a classic (SD) texture, so nothing has to be converted: step 1 of `docs/MODEL_IMPORT.md` sends you straight to
  step 4 (install).
- He carries a gun and an axe. That fits the kit: shot, claw, digging.
- One comment on the thread reports black eyelids. Look at the portrait before you install it.
- The page states no licence. Credit **both** authors in the quest log.

### 2.3 Who is hostile to whom

| Relation | State | Why |
|---|---|---|
| Ironforge | **ally, no shared vision**, until he picks a side (13.9) or is undead | your brief |
| every other good-aligned faction | **neutral passport**: nobody can attack the other, no vision | he can travel, and he cannot grief |
| evil-aligned factions (Legion, Old Gods, Outland teams) | **always hostile** | crossing their land is a real cost, and they hunt him (section 16) |
| the client of a Regional Contract | ally without vision, until the contract ends | he can heal and assist |
| the **named aggressor** of a Regional Contract | hostile both ways until 120 s after the contract | the enemy of his client must be able to kill him |
| Neutral Hostile | hostile | -- |

- "Evil" is the existing `Alignment.IsEvil(player)`, asked only through `Hunts` and `MayHire` (C.4). A conquered good
  faction changes its team and with it its relation to Brann.
- If Ironforge falls and becomes the Dark Iron, the permanent alliance ends. The Dark Iron follow the normal rule.
- WC3 can only set alliances per player pair, not per region. That is why a Regional Contract names **one** aggressor
  and why only one Regional Contract may run at a time.
- `MapFlagSetup` already locks resource trading and manual alliance changes, so nobody can feed him gold. Script calls
  still work (the Kodo Caravan does it).
- "Battle for Azeroth" (turn 14) only shares vision **inside a team**. Alone in his team, Brann gives and gets none.
  No exception is needed.
- Never use `SetAllianceState(Allied)` for him: it also switches on shared XP and shared spells. Set `Passive` alone
  for the neutral passport; for Ironforge and clients `Passive`, `HelpRequest`, `HelpResponse` and `SharedSpells`,
  **not** `SharedExperience`.
- After he has picked a side or become undead, this table no longer counts. Then he has the friends and enemies of
  **one player**, set by script (13.9). His own team stays "Explorers' League" with one member for the whole game.
- `[check]` A passive alliance makes `IsPlayerAlly` return true. Contract code must compare **teams**, never
  `IsPlayerAlly`, and the bot must not treat Brann as an ally to defend.

### 2.4 Control points: he liberates, somebody else owns

He may attack CPs of **evil factions, of Neutral Hostile and of his named aggressor**, but never keeps one. When his
attack would capture the CP, the game asks "who gets it?" and takes the first match:

| Order | New owner |
|---|---|
| 1 | the client of his active contract, if the CP lies in that contract's region |
| 2 | the last good faction that owned this CP |
| 3 | the good faction with the nearest CP, **not** from the team with the most CPs |
| 4 | Ironforge, if it is alive |
| 5 | nobody: the CP becomes Neutral Hostile ("the locals have taken over") |

- **Price of the shortcut:** the CP starts at Control Level 0, as after every capture. Four militia (90 s timed life)
  stand there, so it is not lost again in the next second.
- **Reward for Brann:** 40 gold, 1 Favor. The new owner gets the CP and a message with Brann's name.
- **Limits:** his damage to CPs is halved, and he can liberate **one CP per 4 turns**. In between his damage to CPs is
  0.
- What this means (level 10 hero, about 80 damage per second, without the defender tower):

  | Control Level | 0 | 5 | 10 | 20 |
  |---|---|---|---|---|
  | seconds alone | 48 | 73 | 104 | 182 |

  So he can free a fresh, badly guarded CP behind the enemy's back. He cannot crack a developed one.
- **Code:** `OnControlPointDamaged` in `ControlPointManager.cs` gets two static functions, empty by default:
  `ResolveCaptureOwner(attackerOwner, controlPoint)` before `SetOwner`, and `CaptureDamageFactor(attackerOwner)` at
  the top. MacroTools knows nothing about Brann. The 4-turn pause is factor 0.
- **After he picked a side** he still never owns a CP: it goes to the player he is sworn to.
- **Bots:** nothing to do. For the new owner it is a normal CP, with its normal value.

### 2.5 Death

- He revives at the **last workshop he visited** (10.5) after `20 + 4 x level` seconds (at most 90 s) for `5 x level`
  gold. No altar. That is his hearthstone, and it makes visiting workshops worth something.
- **Who killed him** decides what else happens (section 16). Creeps, bosses and good players change nothing.
- The key, quest items and boss cores always stay with him. Illidan can take one other item (16.6).
- A boss heals 50% when Brann dies. A running contract continues; its timer does not stop.
- **Undead Brann** revives at Scholomance. If that is closed, at the capital of the Scourge player.

### 2.6 Regular and shared quests: he gets both

**Shared quests: yes, and it needs no change.** `SharedQuestRepository` gives its quests to every faction that is
registered (`FactionManager.FactionRegistered`). If Brann is a real `Faction` with a player, he has them
automatically.

- He can **finish** them: the Tomb of Sargeras asks for any hero of level 10, Yogg-Saron for level 14.
- Artifact rewards are the exception (G13). He cannot equip a registered artifact. It lies on the ground for the
  client of the raid contract (5.6), otherwise for whoever picks it up.

**Regular quests:** his faction quests are the Journal, and in it the search for the one key (section 13). If he is
corrupted, "Black Water" is added (16.5). So the F9 log of a Brann player looks like everybody else's: a few personal
quests, the shared ones, and his contracts.

### 2.7 Bot, leaver, empty slot

| Case | *Default* |
|---|---|
| **computer in the slot** | **support hero of Ironforge** (below). No contracts, no Favor, no obelisks |
| **the human leaves** | contracts are voided with a full refund, then the same support hero. The key and the obelisks are switched off, his NPCs are removed (17.3) |
| the human leaves after he picked a side or as undead | support hero of the faction he belongs to; the titan stays where it is and can be boarded by nobody |
| slot closed | nothing spawns. Insurgencies run in local mode (6.4) at half frequency |

**The support hero.** He follows the army of Ironforge and does three things: Blunderbuss on a channelling enemy or a
boss cast, Beacon when the army rests, Watcher in a fight with 10 or more enemies.

- Movement: `AiApi.RegisterEscort(brann, _ => ...)` with the strongest living hero of Ironforge as the unit to follow.
  The function exists already (the Long March uses it). It forgets the target when that hero dies, so register it
  again every 5 s. `[check]` it was made for an army that protects a caravan, here a single hero follows.
- Below 35% life he goes home to Ironforge.
- **Human Ironforge:** the same. **Nobody gets shared control** (your decision: too strong).
- Ironforge dead or turned into the Dark Iron: he follows the nearest good faction that still has a hero.
- He levels normally and gets one Field item every 8 turns, so he does not fall behind. No Relic or Titan gear.
- The three old Explorers' League quests of Ironforge stay active, because nobody works on commissions.
- **Code:** `AiApi.RegisterHeroOnlyFaction` at setup, as for the Ebon Blade. `PlayerLeaves` calls
  `SupportHero.TakeOver` before the normal `TakeOverLeaver`: end contracts, leave dungeon (8.4), then hand over.
- The insurgencies keep running, in local mode. They must never need Brann (G22).

---

## 3. Resources

He has **no income from land**. Everything comes from work.

### 3.1 Gold

| Source | Amount |
|---|---|
| League stipend | 10 per turn |
| contract fee (paid by the client) | 60 / 120 / 200 for size S / M / L |
| boss | 100 / 150 / 200 / 300 for tier I to IV |
| spare relic sold | 40 |
| liberated CP | 40 |

For scale: a unit on this map costs about 25 gold (median of 257 faction units) and a faction starts with 100 to 230
gold per turn. A medium contract costs a client about five units.

### 3.2 Favor (the lumber slot)

Lumber is **Knowledge** for every other faction. For Brann the same resource is called **Favor**: people owe him one.
Rule of thumb: **gold buys simple things, Favor buys access and craftsmanship.**

| Income | Favor | | Expense | Favor |
|---|---|---|---|---|
| start | 3 | | ferry between continents | 2 |
| contract S / M / L | 2 / 4 / 6 | | zeppelin or gryphon inside a continent | 1 |
| finished dig (also 150 XP) | 1 | | Thandol ledge while the span is sealed | 1 |
| obelisk (also 300 XP) | 1 | | special route (Veil, Outland, Nazjatar) | 3 |
| boss | 2 | | Relic / Titan upgrade at a smith | 2 / 4 |
| liberated CP | 1 | | event contract: the stronger finding | 3 |
| Odd Job | 1 | | purification from the whispers (16.5) | 4 |
| | | | repair or drop of the titan (13.8) | 2 / 3 |

- **Cap 15** (*default*), so he cannot save a whole game's worth and then ignore everybody.
- **Never stuck:** Odd Jobs (5.7) are always available and always pay 1 Favor.
- Model for a 60-minute game: 3 S + 7 M + 3 L contracts, 10 digs, 6 obelisks, 5 bosses, 2 liberated CPs = **83 Favor
  and about 3,250 gold in**. Planned spending: about 74 Favor (36 travel, 22 gear, 9 events, 4 purification, 3 titan)
  and about 2,800 gold. Both sides are close on purpose: he should choose, not collect.

---

## 4. The contract system

### 4.1 Rules

1. **At most 2 active contracts**, and **at most 1 of them a Regional Contract** (PvP side effects). Odd Jobs do not
   count.
2. Every faction may have **1 open posting**. Brann sees all postings, with distance, tags (10.4) and sweetener (4.6).
3. **The fee goes into escrow when the client posts.** An offer that nobody accepts expires after 5 turns with a full
   refund.
4. **Client cooldown:** 10 turns after a completed contract before the same client can post again.
5. Postings only from players for whom `MayHire` is true (C.4): today the good factions. For undead Brann the Legion
   team instead (16.2), after he picked a side only the team of the player he is sworn to.
6. Contracts **against Ironforge** cannot be posted. If Ironforge is the aggressor in a region, the Regional Contract
   is not offered there; the client can still post Open Work.
7. The **Aid Ledger** (15.2) raises or lowers the fee.
8. **Loyalty:** every completed contract gives its client **1 point** (commissions of Ironforge: none until step 10).
   The client with the most points gets him in the end (13.9). Weights come in step 10.
9. **Whispers:** every completed contract also feeds the Old Gods while Brann is corrupted (16.5).
10. The fee is the same for every client of the same size. Clients compete with **sweeteners**, not with gold.

### 4.2 Where players post

**At the Hourglass of Fate**, button **(3, 1)**: *Commission the Explorers' League*. It is the only button that is
still free for every faction: the trolls' Loa pacts fill the whole row 0 and (0, 1), and the generator uses all other
positions of rows 1 and 2.

It is an **ability**, not a research, because it must be usable again and again. The precedents on the same building
are `A0J5` (Chase Illidan) and the Loa pacts `AZp0` to `AZp4`. It opens a dialog with at most 4 contracts that are
possible for this faction **right now**, each with fee and one line of effect; the second page asks for the sweetener.
Do **not** use `ChoiceDialogPresenter` (problem P8). `MenuDialog` is a small own class: open for one player, buttons,
one trigger, destroy. Hourglasses are only created for factions with a turning point, so call `Hourglass.Give` for
every client that has none.

Brann accepts at his own Hourglass or with the hero ability **Field Journal**, which opens the same list anywhere.

**Slow start.** Before turn 6 only sizes S and M are offered, and the first event contract is always announced with
one line of explanation. New players of the slot should not see 42 contracts at once.

### 4.3 Life of a contract

```
POSTED --(5 turns)--> EXPIRED
   |
 accept
   v
ACTIVE --> COMPLETE      goal reached
   |-----> FAILED        timer over, or the protected target died
   |-----> ABANDONED     Brann gives up
   +-----> VOID          client conquered / left, or the event started first
```

| End | Client | Brann | The threat |
|---|---|---|---|
| Complete | the listed reward | fee, Favor, XP, sweetener | gone |
| Failed | 50% of the fee back | 25% of the XP, nothing else | continues in local mode |
| Abandoned | 100% back | **-2 Favor**, this contract type locked for 10 turns | continues in local mode |
| Void | 100% back | nothing lost, the slot is free | depends on the event |

Abandoning hurts Brann a little and the client not at all. Nobody loses a game because the Brann player lost interest.

### 4.4 Sizes, and how a contract looks in the game

| Size | Fee | Favor | XP | Time limit | Largest value for the client (AV, 15.2) |
|---|---|---|---|---|---|
| S | 60 | 2 | 500 | 3 turns | 100 |
| M | 120 | 4 | 900 | 6 turns | 220 |
| L | 200 | 6 | 1,500 | 9 turns | 400 |

**A contract is a normal quest.** `ContractQuest` derives from `QuestData` and uses the existing objectives. Then it
gets everything a regular quest has, without new code: the entry in F9, "quest discovered / completed", and the
**minimap symbol**. That symbol already exists: `Objective.cs` creates a `minimapicon` as soon as an objective has a
`Position` and `DisplaysPosition` is set.

| Who | Sees |
|---|---|
| Brann | the symbol of every open step, in **light blue** (regular quests stay yellow), and the quest text |
| the client | the same symbol in his own list, "Brann works for you: 2 of 3 marks" |
| Ironforge | nothing extra (no shared vision, G15) |
| the named aggressor | nothing until the first mark is touched, then one warning ping |

- `Objective.cs` uses a fixed colour (255, 255, 0). Add a colour parameter with that value as the default.
- For a **search**, the symbol marks the search circle, not the target. Otherwise it would solve the puzzle.

### 4.5 Regional Contracts: who counts as an underdog

**8 regions instead of 25 theatres** (your list; all 207 CPs are assigned in appendix A):

| Region | CPs | | Region | CPs |
|---|---|---|---|---|
| North Kalimdor | 17 | | The Islands (all together) | 24 |
| South Kalimdor | 29 | | Northrend | 16 |
| North Alliance (north of the Thandol Span) | 30 | | Nerubian Kingdom and tunnels | 6 |
| South Alliance (south of it) | 31 | | Outland | 16 |

**Own zones**, never a place for a Regional Contract: Argus (5), Deepholm (4), Ahn'Qiraj (4), Ny'alotha (5) and the
void dungeons (16). The last 4 of the 207 are the Trading Posts.

A Regional Contract is only offered to a faction in distress.

**Distress Score (0 to 100), calculated once per turn per faction:**

```
loss     = 1 - CPs now / highest CP count of the last 10 turns        (0 .. 1)
seat     = 20 if the faction's seat CP is lost, else 0                (the seat list of FactionSurvival)
weakTeam = 20 x (1 - team CPs per member / average of all teams)      (limited to 0 .. 20)
Distress = 60 x loss + seat + weakTeam
```

| Distress | Effect |
|---|---|
| 35 or more | Regional Contracts are offered |
| 15 or less for 2 turns | **stabilised**: the running contract ends as Complete, even if its goal is not finished |

Two hard rules on top: the client's team must not hold the most CPs of all teams, and the client must have **lost** a
CP in that region within the last 6 turns. *Example:* a faction falls from 12 CPs to 6 (30 points) while its team is
25% below the average (5 points). That is exactly 35, so the contract is available. Losing two border CPs is not
enough.

**Named aggressor** = the player who took most of the client's CPs in this region in the last 6 turns.

**The lock against ping-pong.** A region is now big, so locking it for long would block factions that have nothing to
do with the fight. The lock therefore sits on the **pair**, and only briefly on the region:

- the **pair** client and aggressor is locked for **15 turns** in both directions, in every region,
- the **region** is locked for **4 turns** for everybody,
- the same client needs 10 turns until his next contract (rule 4).

So he cannot save the Horde from the Sentinels, then the Sentinels from the Horde, then the Horde again.

### 4.6 Sweeteners: why he should work for *you*

The fee is fixed, so two postings of the same size would look the same. When posting, the client therefore picks **one
sweetener, or none**. It is paid only if the contract is completed.

| Sweetener | What Brann gets | What it costs the client |
|---|---|---|
| **None** | -- | nothing |
| **Open Doors** | for 8 turns every dock and route on land of the client is free | nothing directly, but he moves freely through your land |
| **From the Archives** | the client's librarians know **the exact place of one obelisk** he has not read yet | 5 Knowledge |
| **A Sworn Companion** | one named follower for 8 turns (table below) | one unit of food for that time, 40 gold |
| **The Master's Hand** | the client's own smith makes **one faction item** (table below) | 80 gold, once per game and faction |
| **A Share of the Harvest** | 10% of the client's income for 4 turns | 40 to 90 gold in total |

- **Companion** and **Master's Hand** are what makes the factions different. The other three are the same for
  everyone.
- **Against buying him:** the same client cannot offer the same sweetener twice in a row. A Share of the Harvest
  exists twice per game at most. Brann's gold does not become an arms race.
- A companion is controlled by Brann, has about 900 life, and does one thing. He never fights well.
- **Bots** pick by a fixed preference: Archives if Brann misses an obelisk, else Companion, else none.

| Faction | Sworn Companion (8 turns) | The Master's Hand (one item, Relic strength) |
|---|---|---|
| Ironforge | *Mountaineer*: holds a lever or a second mark | *Magni's Mark*: every smith is 25% cheaper |
| Stormwind | *SI:7 agent*: unlocks doors, sees 1 clue | *Lion's Buckler* (offhand): blocks one boss hit every 30 s |
| Lordaeron | *Field chaplain*: heals 2% per second outside of combat | *Silver Hand Seal* (ring): 20% less damage from undead |
| Dalaran | *Apprentice*: slows one enemy | *Kirin Tor Ring*: teleport to the Dalaran workshop every 10 turns, 4 s channel |
| Gilneas (same slot) | *Worgen tracker*: shows the next guardian | *Gilnean Greatcoat* (chest): 30% less damage from the Unseen |
| Quel'thalas | *Farstrider*: sees 700 further on a height | *Farstrider Sight* (primary): +75 range |
| Kul Tiras | *Tidesage*: sea routes take half the time | *Admiral's Compass* (trinket): ferries cost 1 Favor less |
| Orcish Horde | *Wolf rider*: nets one creep every 20 s | *Frostwolf Harness* (boots): Saddle Up in 1 s |
| Tauren | *Pathfinder*: +10% speed on foot | *Earthmother's Drum* (offhand): Beacon radius +100 |
| Trolls | *Witch doctor*: his ward shows what is hidden | *Loa Fetish* (trinket): once per 5 turns a deadly hit leaves him 1 life |
| Druids | *Dryad*: removes poison and disease | *Moonwell Vial* (trinket): 40% life and mana, 3 turns cooldown |
| Sentinels | *Huntress with owl*: one free look at a place 1,500 away | *Moonstone Lens* (head): the Beacon shows the Unseen 250 further |

A trinket from this table takes the **one** trinket place (9.3), so it competes with the gadgets.

---

## 5. Contract catalogue

42 contracts in six groups, plus Odd Jobs. Rule for all: every mechanic needs a bot line. Unless stated otherwise a
bot posts when Distress or the event condition fits and it has at least 3x the fee in gold. **Tags** in brackets tell
Brann which gear helps (10.4). The witness who opens each contract and all texts are in 17.8.

### 5.1 Regional Contracts (TH) -- for a distressed faction

Brann creates the **opening**; the client's own army does the fighting.

**TH-1 Reclaim the Banner (M)** [Chase] -- the control point contract

- **Offered when:** the client lost a CP to the named aggressor and the aggressor still holds it.
- **Goal:** three marks appear at dig-site anchors 900 to 2,000 away from the CP. Brann needs **any two**, 6 s channel
  each:

  | Mark | Effect |
  |---|---|
  | Supply cache | the CP loses 5 Control Levels (`controlPoint.ControlLevel`, not below 0) |
  | Signal fire | the CP's defender tower cannot attack for 90 s |
  | Muster horn | 8 militia appear for the client (180 s timed life, no XP for either side) |

- **Finish:** the CP belongs to the client within 3 turns after the second mark and stays his for 1 turn. His troops
  may take it, or Brann himself (2.4, order 1).
- **What 5 levels are worth:** with WL's settings (1,900 HP + 70 HP and 1 armour per level) a level 20 CP has 7,260
  effective HP, a level 15 CP 5,605. It shortens the fight, it does not win it.
- **Against him:** the aggressor sees a warning at the first mark and can hunt him; he is hostile to him now.
- **Bot client:** gets the CP as its goal through `AiApi.SetCpGoal` for 3 turns.

**TH-2 Cut the Supply Line (M)** [Chase]

- **Offered when:** an aggressor army of 25 or more units stands in the region.
- **Goal:** supply wagons (neutral, 700 HP) drive along the aggressor's road, one per 45 s. Brann destroys **3 of 6**.
  He chooses where: open road is quick and visible, a narrow pass is safe but he waits longer.
- **Reward:** for 3 turns the aggressor's units within 4,000 of the road have no natural life regeneration and move
  10% slower.
- **Limit:** no damage or armour effect. It gives the client time to retreat or regroup.
- **Bot client:** nothing to do, the effect is automatic.

**TH-3 Hold the Gate (L)** [Swarm]

- **Offered when:** the client's capital or seat CP was attacked in the last 2 turns.
- **Goal:** three ward stones (600 HP) stand around the seat. Brann lights each with a 5 s channel. While **all
  three** burn, the client's structures within 1,200 take 25% less damage. The aggressor can break a stone; Brann can
  light it again after 20 s. Keep the wards complete for **150 s in total** within 4 turns.
- **Why it fits one hero:** the fight is about three points at once, not about damage.
- **Bot client:** nothing to do.

**TH-4 Save the Archives (L)** [Dark, Unseen] -- replaces "The Long Road Out"

- **Offered when:** the client's seat has fallen and the client still lives somewhere.
- **Goal:** the libraries of the lost capital are still there, in enemy hands. Three strongboxes stand hidden in or
  near it. Brann opens **2 of 3** (8 s channel each) and brings what he found to any workshop.
- **The trick:** a box can only be seen in the light of his Beacon, and the light is visible to the enemy. So he plans
  where to light it and how he leaves.
- **Pressure:** the first box raises the alarm. The aggressor sees a ping every 20 s until Brann has left the city.
- **Reward:** 15 Knowledge and 100 gold per box for the client (at most 2). If the seat is taken back later, one lost
  research building starts with half its build time.
- **Why it is better than the wagons:** nobody has to conquer the way first, nothing has to be escorted, and it gives
  him a reason to be behind enemy lines.
- **Bot client:** nothing to do.

### 5.2 Dwarven Commissions (DW) -- Ironforge only

This replaces the three old quests **Explorer's League Foundation, Explorer's League Kalimdor Expedition and Secrets
of Uldum** whenever a human plays Brann. Without a human the old quests stay as they are.

**The Commission Board** is a dialog at the Hourglass and at the Explorer's Vault (`n07U`, one stands at 11584,
-4928). Every 8 turns it offers **three cards; Ironforge picks one, pays, and is finished.** No hero has to travel, no
CP is needed. Unpicked cards come back later. Commissions use one of Brann's 2 contract slots, and he may decline.

| ID | Commission | Size | What Brann does | What Ironforge gets |
|---|---|---|---|---|
| DW-1 | The Foundation Dig | S | one dig site in the **Swamp of Sorrows or Zul'Gurub** (random, as in WL's quest) | 5 Knowledge and +5 gold per turn for 10 turns |
| DW-2 | The Kalimdor Expedition | L | one dig in the north (**Eldarath or Stonetalon Peak**), one in the south (**Dire Maul or Zul'Farrak**) | 30 Knowledge, 250 gold |
| DW-3 | Secrets of Uldum | L | enter Uldum (zeppelin over the Veil), solve the mirror puzzle, beat Anhuur (B10) | 5 Knowledge and **the artifact of today's quest**: Demon Soul, Gloves of Ahn'Qiraj, Thunderfury or Fandral's Flamescythe |
| DW-4 | The Staff of Prehistoria | M | find both halves of the staff in the Badlands and Loch Modan, open the vault, beat Ironaya (B1) | 10 Knowledge, 2 War Golems (`n02D`) |
| DW-5 | Thermaplugg's Reckoning | M | end the leper gnome revolt at Gnomeregan (B3) | 10 Knowledge, 1 Steam Tank (`h01P`) |
| DW-6 | Ore Survey (repeatable) | S | a dig in Khaz Modan (Loch Modan, Wetlands or Searing Gorge) | +0.5 Control Levels per turn on own CPs for 5 turns |

- **Artifact rule:** if the chosen artifact already exists, the commission pings it, as WL's `QuestExpedition` does
  today. Brann cannot equip it. He drops it at the Ironforge workshop or at the Explorer's Vault for the dwarves.
- **Macro upgrades** (*default*): each finished commission also unlocks **one** purchase on the board, at most **4 per
  game**: *Deep Veins* (+10 gold per turn for 10 turns, 60 gold) · *Runed Masonry* (towers of Ironforge +15% HP, 120
  gold) · *Titan Alloys* (War Golems and Steam Tanks +1 armour, 120 gold) · *League Couriers* (Commission Board every
  6 instead of 8 turns, 80 gold).
- **Compared with today:** the three old quests give 40 Knowledge, 500 gold and an artifact, but Ironforge has to hold
  up to four far-away CPs and send heroes there. The new version pays 250 gold less and costs fees, but it is
  reachable.
- **Bot Ironforge:** picks a random affordable card.

### 5.3 Event contracts (EV) -- change how a big event happens

Rules for all of them:

- The event **always happens**. Brann changes one detail.
- He works for the event's victims. At hand-in **he picks exactly one finding** from the list. Findings marked **(+)**
  are stronger and cost him 3 Favor.
- The faction that owns the event is **told at once** and gets the listed compensation.
- At most **3 event contracts per game** (EV-4 and EV-8 do not count), never two in a row against the same team.
- If the event starts before he is finished, the contract is Void.

| ID | Event (today's code) | Possible clients | Window | Goal | Findings (pick one) | Compensation |
|---|---|---|---|---|---|---|
| **EV-1** The Cauldron Ledger (M) | Plague of Undeath, research from turn 8, automatic at turn 11 (`QuestPlague`) | Lordaeron, Dalaran, Quel'thalas | turn 3 until it starts | find 3 cult ledgers in the Plaguelands and Tirisfal, then burn the cult's store | **a)** 2 of the 7 plague sites spawn no army · **b) (+)** one of the 3 landing sites (Scholomance, Stratholme, Deathknell) is missing from the Scourge's teleport dialog · **c)** Lordaeron's CPs fall to half their Control Level instead of 0 | Scourge: 100 gold |
| **EV-2** Khadgar's Last Seal (M) | The Dark Portal, research from turn 8, automatic at turn 10 (`QuestDarkPortal`) | Stormwind, Ironforge, Kul Tiras | turn 3 until it opens | restore rune stones in the Blasted Lands and the Swamp (3 anchors, 8 s channel each) | **a)** opens 1 turn later · **b) (+)** opens 2 turns later, at turn 12 at the latest · **c)** one of the three gates stays shut for 4 turns | Fel Horde: 75 gold per turn of delay, 100 for c) |
| **EV-3** Hydraxian Waters (M) | Fireland Invasion, research from turn 8, automatic at turn 15 | Druids, Sentinels, Orcish Horde, Tauren | turn 4 until it launches | carry water from Eldarath to 3 runes around Sulfuron Spire (-11136, 4736); the water dries up after 90 s | **a)** the first wave is one third smaller · **b) (+)** Ragnaros starts with 15% less life · **c)** the march begins 1 turn later | Ahn'Qiraj: 100 gold |
| **EV-4** The King's Coin (M) | the Imperial Tax convoys (from minute 5) | Stormwind, Lordaeron, Dalaran | while the Great Alliance stands | see below | see below | -- (bandits) |
| **EV-5** Razorfen Quarantine (M) | The Plague Goes South (`RZq2`, six boar bands) | Orcish Horde, Tauren, Trolls, Druids, Sentinels | from the announcement until they march | kill 3 infected matriarchs at Razorfen Downs (-12700, -8200) | **a)** 4 bands instead of 6 · **b)** the bands start 90 s later and their targets are shown | Scourge: 100 gold |
| **EV-6** The Titans Must Stand (M) | the Veil of Uldum (fails when the Old Gods hold both titan CPs) | Orcish Horde, Tauren, Trolls | while the Veil stands | collect 3 titan cores from the wreck fields in Uldum | see below | Ahn'Qiraj: 100 gold |
| **EV-7** Heart of the Volcano (M) | Un'Goro, open from turn 20 | Orcish Horde, Tauren, Trolls, Druids, Sentinels | turn 18 to 45 | reach the crater rim by gyrocopter, read 3 vents while the boulders fall | see below | -- |
| **EV-8** Cave-In (S) | the aqir tunnel between Silithus and Uldum (`AqirTunnel.cs`) | Tauren, Trolls, Druids | from turn 10, once per 15 turns | place 3 charges at the east mouth (-14900, -17478) | the tunnel is shut for 4 turns in both directions | Ahn'Qiraj: sees the charges 60 s before they blow |

EV-1 in numbers: one plague site spawns 6 combat units plus an acolyte, so finding a) removes 12 of 42 combat units.
The three Scourge bases, the other five armies and the remaining landing sites are untouched.

**EV-4 The King's Coin.** *Your point:* the South cannot protect the convoy, because it is busy with the Fel Horde and
the creeps along the road are strong. So Brann does not only fight the ambush, he **brings the mules through**.

What the code does today: 5 mules per convoy, speed 210, 650 life; 6 of 10 must arrive in each 10-minute window. Each
convoy gets **one** ambush at one of three random places (Burning Steppes, Thandol approach, Hillsbrad foothills), at
most 6 bandits.

- **Goal:** at least **4 of the 5** mules of the next convoy reach Dalaran. (Together with 2 of the other convoy the
  window is safe.)
- **Cloak of Shadows** (10.4) hides up to 6 units that do not fight. The mules only get move orders, so they stay
  invisible the whole time, and bandits and creeps without true sight let them pass. This contract **lends** him the
  cloak if he does not own it.
- The straight way is about 21,000, so about 100 s at least. The cloak lasts 45 s with 45 s pause: he must choose the
  dangerous parts. That is the game in this contract.
- He sees the ambush place 60 s early and can go there first. His Beacon heals mules by 5% per second.
- **Client gets:** the convoy's gold as always, and the next convoy has no ambush.
- **Limit:** at most every second window, so the South still has something to do itself.

**EV-6 The Titans Must Stand.** He brings the cores to the Throne or the Pinnacle and picks one:

- **a) Repair:** every construct that still stands gets +50% life and +30% damage until the Veil falls. A Titan
  Colossus (`nZu9`) goes from 5,000 life and 105 damage to **7,500 and 137**. With its armour that is about 12,000
  effective life instead of 8,000.
- **b) (+) Reawaken:** the same, and one fallen Colossus rises again. Once per game.

**EV-7 Heart of the Volcano.** The client picks the direction. Both last 10 turns:

| | Damage | Radius | Every | |
|---|---|---|---|---|
| today | 120 | 180 | 4 s | -- |
| **a) Wrath** | 200 | 260 | 3 s | for a client who wants to hold the crater's rim |
| **b) Sleep** | 0 | -- | -- | the eruption stops: for a client who must get an army through |

It hits everybody in the crater, also the client. That is the fun of it.

**Bot clients** post the event contract of their list in the first turn of its window with a 50% roll. In EV-7 a bot
that holds Un'Goro takes b), any other bot takes a). EV-4 is posted by a bot Stormwind whenever the last window was
missed or barely met.

### 5.4 Insurgency Contracts (IN)

Every insurgency of section 6 can also be posted as a contract by any good faction that holds a CP nearby. Brann may
fight an insurgency **without** a contract, then he only gets the boss or camp reward. With a contract he is also
paid.

| ID | Insurgency | Place (region) | Size | Tags |
|---|---|---|---|---|
| IN-1 | The Bloodsail Landing | Stranglethorn coast (South Alliance) | M | Swarm |
| IN-2 | The Syndicate Uprising | Alterac, Hillsbrad (North Alliance) | M | Chase |
| IN-3 | The Thing from Raven Hill | Duskwood (South Alliance) | M | Poison |
| IN-4 | The Dragonflayer Raids | Howling Fjord (Northrend) | M | -- |
| IN-5 | Elemental Breach (one of four) | Un'Goro, Winterspring, Azshara or Silithus (both Kalimdors) | L | by element |
| IN-6 | Tides of Azshara | Broken Isles, Darkshore, Azshara | L | Swarm |
| IN-7 | The Leper Revolt | Gnomeregan (South Alliance) | M | Construct, Poison |
| IN-8 | The Amani War Drums | Zul'Aman (North Alliance) | S | Swarm |
| IN-9 | The Magnataur Stampede | Borean Tundra (Northrend) | S | -- |
| IN-10 | The Atal'ai Awakening | Swamp of Sorrows (South Alliance) | M | Swarm |
| IN-11 | The Haunting of Eldre'Thalas | Dire Maul (South Kalimdor) | M | **Unseen** |

### 5.5 Open Work (OP) -- any good faction, any time

For players who are not in trouble but want something useful. Small effects, no PvP (except OP-7).

| ID | Contract | Size | What Brann does | What the client gets |
|---|---|---|---|---|
| OP-1 | Dig for Knowledge | S | a dig site the client chooses | 8 Knowledge |
| OP-2 | The Missing Patrol | M | **the solo mission**: eight prisoners in a camp with patrols. Patrol guards see 500 in front of them; he can sneak past, lure them with a flare or fight one group at a time. Alarm = a second patrol | 8 basic units of the client. For Brann: a specialist joins him (10.5, first two times) |
| OP-3 | The Cartographer's Fee | S | plant 4 survey poles at anchors in one region within 3 turns | the 4 poles give the client 700 vision each for 3 turns |
| OP-4 | Lame the Beast | S | kill the leader of the creep camp at a neutral hostile CP | the rest of the camp fights with 30% less damage for 2 turns. The client must still clear and capture it |
| OP-5 | A Letter Across the Span | S | only during the truce: carry letters over the sealed Thandol Span and back | **both** clients (one northern, one southern faction) get 6 Knowledge and see each other's capital for 60 s |
| OP-6 | The Relief Drop | S | fly supplies from the client's capital to an ally with Distress of 25 or more (route is free) and light a Beacon there | the ally gets 80 gold, the client 4 Knowledge |
| OP-7 | Behind Enemy Lines | M | the client names an evil faction. Brann reads the war table in one of its CPs or bases (10 s channel) and gets out alive | 60 s vision of that faction's capital, 10 Knowledge. For Brann: his next obelisk in evil land has no guards |

### 5.6 Raid Contracts (RA) -- the big bosses that already exist

Ragnaros, the Tomb of Sargeras and others are part of this, with one principle: **the boss, its place, its quest and
its reward stay as they are, and everybody can still fight it.** The contract only pays Brann for being there and
gives him one job a single hero can do (details in 7.5).

| ID | Raid | When and where | Brann's job | Client gets on top of the quest |
|---|---|---|---|---|
| RA-1 | Ragnaros | Fireland Invasion, at -11136, 4736 | break *Wrath of Ragnaros* | -- |
| RA-2 | The Tomb of Sargeras | from turn 15, gate at -704, 8768 | solve the gate runes, so the first guard groups sleep | the guards at the gate do not fight |
| RA-3 | Yogg-Saron | after the prison opens, 3995, 23488 | keep the sanity light (Beacon) burning | -- |
| RA-4 | Dragons of Nightmare | Taerar -17908, -6308, Ysondre -8240, 9090 | close the dream rifts | -- |
| RA-5 | The Broodmother of Stonetalon | -18300, 1200 | burn the eggs before they hatch | -- |
| RA-6 | Dimensius | the Void Rift (Consortium Contract) | carry the light through the void field | -- |

- **Client:** any faction that has the shared quest and an army within reach. Size L. Offered only if the client owns
  at least 30 units, so nobody posts it alone.
- **The artifact goes to the client**, if he posted the contract and his units were there. Otherwise first come, first
  served, as today. Brann never gets it.
- Without a contract Brann can help too. Then he gets the XP and the boss Favor, nothing else.
- **Bots** do not post raids in the first version.

### 5.7 Odd Jobs -- the boring lane

Your idea: no time limit, but a bit annoying, so he prefers everything else.

- **Always available**, at every workshop. One at a time. **No timer, no failure, no guards.** It uses no contract
  slot and waits while he does something better.
- **The job:** "Boundary Stones for the Royal Surveyors". Four stones, somewhere in one region, found **only** by
  Survey (12.4). No riddles, no fights, no story. About 3 to 4 minutes of walking and looking.
- **Pay:** 1 Favor and 15 gold. **No XP, no relic, no map page.** A small contract pays 2 Favor, 60 gold and 500 XP
  for less time.
- Why exactly this job: finding things only by the survey tool is what World of Warcraft players found tedious about
  Archaeology. Here that is the point.

---

## 6. Insurgencies: scripted trouble

### 6.1 Principle

An insurgency is a **local, bot-controlled threat that grows in stages**. Brann can end it early and cheaply. Without
him the region can end it later and at a higher price. **It always ends** and never becomes a permanent faction.

| Stage | Length | What the region sees | Cheap way out (Brann) | Way out without Brann |
|---|---|---|---|---|
| 0 **Omen** | 3 turns | "Strange lights over Raven Hill": the area, not the place | solve the site's puzzle, no big fight | search the area with units (the site shows itself within 600) |
| 1 **Camp** | 3 turns | the camp is on the minimap, `0.5 x R` units | kill the lieutenant: the camp scatters | destroy the camp |
| 2 **Raids** | 6 turns, one raid every 2 turns | `R` units attack one CP | break the raid's signal during the attack: half of it flees | defend three raids |
| 3 **Siege** | at most 8 turns | the boss marches with `0.5 x R` guards | the boss fight of section 7 | kill the boss without interrupts |
| End | -- | after stage 3 the rest loots and leaves; one CP may stay Neutral Hostile | -- | -- |

**Raid size:** `R = 6 + 0.6 x turn`, at most 36. That is 11 units at turn 8, 15 at turn 15, 24 at turn 30, 33 at turn
45. The units match a basic unit of this map (about 1,000 HP and 20 damage per second; the median of the faction units
I sampled is 985 HP). A region can defend itself, but it has to react.

Raids **can** take a CP: the capture code gives a CP to the owner of the attacker, and Neutral Hostile CPs do not gain
levels. `[check]` a player-to-neutral capture once with `-testkit`.

### 6.2 Which one starts, and when

- First insurgency at turn 6, then one new roll every 8 turns. At most **2** run at the same time.
- Weights: `+3` if the CPs around the place belong to the team with the most CPs · `+1` normal · `0` if their owner
  has a Distress of 35 or more, has a Regional Contract, or was hit in the last 16 turns · `0` in the 2 turns before
  and 3 turns after a big event in the same region (14.2).
- Never two at the same time in one region.
- The strongest team is hit more often. This is the quiet balancing effect of the whole system, and it does not need
  Brann.
- All rolls use the synced `GetRandomInt`.

### 6.3 The eleven insurgencies

| | Who and where | Stage 0 puzzle for Brann | Signature | Stage 3 |
|---|---|---|---|---|
| **IN-1 Bloodsail Landing** Stranglethorn coast | pirates (stock bandits, assassins, `h0AX` frigates offshore) | three signal lamps on the beach: light them in the order the ship blinks | raids come by boat at random beaches | Fleet Master Firallon (B5) |
| **IN-2 Syndicate Uprising** Alterac, Hillsbrad | bandits of old Alterac: `nban`, `nrog`, `nenf`, `nbld` | read 2 of 4 dead drops to find out which farmhouse is the headquarters | raids steal 1 gold per second while they stand at a CP, at most 40 per raid | no boss: Lord Aliden Perenolde with 3 lieutenants who must die within 20 s of each other |
| **IN-3 Raven Hill** Duskwood | the hermit's "harmless" experiment, undead | collect 3 body parts **before** the hermit does; each one missing weakens the boss | no raids: the graveyards of Duskwood open one after the other | Stitches (B2) marches to Darkshire |
| **IN-4 Dragonflayer Raids** Howling Fjord | vrykul (`h02G`, `h061`) | the war horn: silence 3 of 5 horn posts | raiders are few but strong (half the units, double life) | Ingvar the Plunderer (B6) |
| **IN-5 Elemental Breach** | one of four: fire (Un'Goro), frost (Winterspring), earth (Azshara), air (Silithus) | close 4 rifts; each closed rift makes the next one stronger, so the order matters | rifts spread: +1 per turn until closed, at most 6 | the matching Elemental Lord (B8) |
| **IN-6 Tides of Azshara** Broken Isles, Darkshore, Azshara | naga (`nmyr`, `nnsw`, `nsnp`) | find the idol that calls the tide, a clue hunt in shallow water | landings at 3 coasts at the same time | Commander Sivara (B11), and the way into Nazjatar (section 8) |
| **IN-7 Leper Revolt** Gnomeregan | leper gnomes and clockwork goblins (`n0AI`) at Gnomeregan | shut 3 valves within 25 s of each other | a slow gas cloud at Gnomeregan: 1% life per second to units, never below 10% life, not to structures | Mekgineer Thermaplugg (B3) |
| **IN-8 Amani War Drums** Zul'Aman | forest trolls (`nftr`, `nftt`) | four drums in the woods, each silenced drum lowers raid speed by 10% | while a drum plays, raiders attack 15% faster | no boss: the last drum with a high priest |
| **IN-9 Magnataur Stampede** Borean Tundra | magnataur (`nmgr`, `nmgd`) | build a barricade at the right pass (survey the tracks) | no camp and no raids: one stampede runs through the tundra and tramples units, not buildings | no boss |
| **IN-10 Atal'ai Awakening** Swamp of Sorrows | dark trolls, temple `vP31` at 17792, -15680 | the serpent statues, wrong order spawns guards (12.5) | the trolls sacrifice their own units to heal others | Atal'alarion (B7) |
| **IN-11 Haunting of Eldre'Thalas** Dire Maul | the ghosts of the Shen'dralar. **Unseen** (12.3): they stay invisible, even while they attack | light three dead wardstones with the Beacon, in an order the ghosts whisper | raids cannot be seen, only their footprints and their victims. Any true sight helps | no boss: a banshee who can only be hurt inside light |

Bloodsail, Syndicate and Dragonflayer are deliberately **not** the Defias, Dark Iron, Centaur, Furbolg or Naga
**factions**: those are fallbacks of other players and must not be used up by an event. IN-6 only uses naga raiders,
and it is switched off as soon as the Naga of Azshara exist.

**A fair warning for IN-11:** units that hit from invisibility are only fun if everybody has an answer. So the omen
names the problem ("You cannot see them. Bring light."), footprints appear at every attack, and defender towers near
the raid get true sight for its duration.

### 6.4 Rewards with and without Brann

| Ends at | with Brann, region gets | without Brann, region gets |
|---|---|---|
| stage 0 or 1 | nothing was destroyed, +30 gold | +60 gold |
| stage 2, per raid beaten | +20 gold | +40 gold |
| stage 3, boss killed | +60 gold | +150 gold and 10 Knowledge |
| the event runs out | -- | one looted CP stays Neutral Hostile at Control Level 0 |

"The region" here means the holder of the attacked CP. The reward **without** him is higher because the region paid
with units. So a strong player may prefer to do it alone, and that is fine: he is not Brann's target group.

**Local mode** (no Brann, or he abandoned it): the same stages. The stage 3 boss has 40% less life, no phase gates,
its area damage is halved, and its strongest cast comes only every second time, so a normal army can handle it. The
ghosts of IN-11 become visible when they attack.

---

## 7. Bosses

### 7.1 Which bosses there are, and when they appear

| Kind | Examples | Appears | Who may fight it |
|---|---|---|---|
| **Raid bosses that already exist** | Ragnaros, Tomb of Sargeras, Yogg-Saron, Dragons of Nightmare | exactly as today | everybody, as today (5.6, 7.5) |
| **Brann's own bosses** | Ironaya, Gahz'rilla, Magmus, Anhuur, the Behemoth, the tomb guard | **only when Brann arrives and solves the lock** | whoever is there |
| **Insurgency bosses** | Stitches, Firallon, Ingvar, Thermaplugg | at stage 3 of the insurgency, with or without him | everybody |

Reasons for "only when he arrives": no performance cost for bosses nobody visits, no early farming by armies, and
nobody can use a boss as a weapon, because it is bound to its arena and sleeps when he leaves. Insurgency bosses are
the exception, otherwise ignoring an insurgency would have no consequence.

So that others can find him: when a Brann boss wakes, good factions within 6,000 get a minimap ping. Helping pays
(rule 8).

Off limits for his own quests stay all major lore bosses that belong to a faction quest: Archimonde, Kil'jaeden,
Illidan, the Lich King, Kel'Thuzad, Sapphiron, Deathwing, C'Thun, N'Zoth, Hakkar, Mannoroth, Magtheridon, the Avatar
of Sargeras. None of the 12 bosses below exists in the repo today (checked by name). Golem Lord Argelmach would be the
obvious choice for Shadowforge, but he is already a Dark Iron hero.

### 7.2 Shared rules (one framework for all bosses)

**1. Boss armor.** WC3 cannot get a new armor type, but **Divine** is almost free. It becomes "Boss", with its own
column (number 7) in the damage table of `war3mapMisc.txt`:

| Attack | Divine today | Boss armor, start value |
|---|---|---|
| Normal, Pierce, Magic | 1.00, 0.50, 0.50 | **0.50** each |
| Siege | 0.50 | 0.40 |
| Chaos | 1.10 | 0.55 |
| **Hero** | 1.00 | **1.00** |
| Spells | 0.60 | 0.60 (also used by many abilities, do not touch) |

So an army does about **half damage** and heroes do full damage. That is the middle between the 20% you found too low
and full damage. What an army really loses against is rule 2.

**Who keeps the type, who leaves it.** 13 units have Divine today. Your rule: heroes that feel like bosses may stay.

| Unit | Today | From now on |
|---|---|---|
| C'Thun `U00R`, N'Zoth `U01Z` | Divine | **stay: boss armor** |
| Avatar of Sargeras `UZa7`, Iso'rath `UZa9` | Divine | **stay** |
| Kil'jaeden `U004`, Archimonde `Uwar`, the Lich King `N023` | Divine | **stay** |
| Cenarius `Ecen` | Divine | Hero (Q11) |
| the Frozen Throne `u000` and `ZBFT`, the mine `nglm`, King Terenas `nemi`, Gul'dan's Remains `o01U` | Divine | Hero: buildings and props, not bosses |

- For the 6 that move **nothing changes**: the Hero and the Divine column of your table have the same seven values.
  For Cenarius the stock value is the source, so `udty` must be added to his file.
- For the 7 that stay this is a **real buff**: units do about half of what they do today, so an army needs about twice
  as long. Heroes hurt them as before. It fits: they should fall to heroes, not to a crowd.
- `[check]` Kil'jaeden, Archimonde and the Lich King can **walk**. In the middle of an army they are now worth more.
  And killing C'Thun or N'Zoth is a quest goal of the Druids, Sentinels and Warsong (P2b). The dial is their **life**,
  one number per hero. The awakening (16.5) adds life on top, so measure both together.

New units with boss armor: the bosses of 7.3 and V0-L7R-0N. The raid bosses of 7.5 keep the armor they have.

**Brann's own dial:** he attacks with type Hero (1.00). His spells deal their damage by script with attack type Hero
too, times `BrannVsBoss` = 1.0. No new attack type is needed, and there is no free one: all are in use.

**2. Delayed area attacks: easy for one, hard for many.** Every big attack is a clear marker on the ground, then a
delay, then the hit.

| Delay | Largest circle | One hero at speed 255 | An army ordered away as one group: share hit |
|---|---|---|---|
| 1.5 s | radius 200 | walks out | about 30% |
| 2.0 s | radius 350 | walks out | about 40 - 45% |
| 2.5 s | radius 400 | walks out with time to spare | about 20 - 30% |

How I got this: a small simulation (12 to 60 round units standing close together, speed 250, half a second reaction).
An army that is **split in all directions** gets almost everybody out. So a player with good micro is rewarded, and
one who a-moves loses his army. It is a simplified model: real pathing, melee surround and orders for groups of 12
will make it worse for the army. `[check]` one circle with 40 footmen before you build ten bosses.

- **So 2.0 s with radius 350 is the standard attack.** Longer delays help the army more than the hero.
- **Damage:** because the attack can be dodged, it may hurt:

  | Tier | Player units, of maximum life | Heroes, of maximum life |
  |---|---|---|
  | I | 60% | 20% |
  | II | 75% | 25% |
  | III | 90% | 30% |
  | IV | 100% | 35% |

  The encounter tables (7.4) give the hero value as a number for the usual hero level. Buildings take nothing.
- One circle at least every 10 s, and always one on the **largest group of units** in the arena. That is what hits
  armies.

**3. The Break Bar: his niche.** Bosses are immune to normal stuns. During a **big cast** 1 to 3 pips appear over the
boss.

- Every hard stun removes 1 pip, but a second stun by **anyone except Brann** within 20 s does nothing.
- **Concussive Blunderbuss** always removes 1 pip.
- The bar is open from the start of the wind-up **until the cast is over**, not only during the wind-up.
- An empty bar cancels the cast, and the boss is **staggered** for 3 s: his Weak Point opens.
- **Every pip counts, even if the bar is not empty.** With 1 of 2 pips removed the effect is halved, with 1 of 3 it is
  a third weaker.

What this means for him: his shot has a cooldown of 6 to 7.5 s. **Bar 1** he breaks alone. **Bar 2** he breaks alone
only if the cast is long (two shots); otherwise he halves it, or he spends the Watcher's slam, a Titan Key or a
client's stun. **Bar 3** always needs such help. So he is useful alone from the first boss on and still has a reason
to cooperate.

*Lesson from Guild Wars 2, where this comes from:* players complained that the bar was never explained and that it sat
on too many normal enemies. So: **only on bosses**, only one bar at a time, and Ironaya teaches it (a line of text, a
bar with one pip, and nothing else to do in that moment).

**4. Weak Points: how one hero kills a boss made for an army.** After a broken bar, and after some dodged attacks, a
glowing point opens for 3 s. **Brann's next shot into it deals 4% of the boss's maximum life.** Others deal +25%
damage in this time.

So his damage grows with the boss, and his skill decides the fight, not his gear. One Weak Point per 15 s is the plan.

**5. Phase gates.** At 66% and 33% life the boss becomes immune and starts its signature cast. The gate ends when the
bar is empty **or** the cast has run its full length. Nobody is ever locked out: without Brann the gate costs units,
not the fight. It also stops an army from killing the boss before he has done anything.

**6. The rotating beam.** This is your "laser in circles": Ironaya has one, Anhuur two, and the Tribunal uses crossing
beams.

| Value | *Default* |
|---|---|
| wind-up | 2.0 s (a thin line shows the start direction) |
| rotation | 36 degrees per second, 10 s for one full circle |
| length / width | 700 / 120, shorter in small arenas |
| damage per contact | units 40% of maximum life, heroes 12% of maximum life + 50; at most one contact per second |
| if not interrupted | repeats every 18 s |

Brann walks at 255. Inside a radius of about **400** he is faster than the beam at 36 degrees per second and can run
in front of it. A group of 40 melee units cannot do that, and three contacts kill any normal unit. So a single hero
has two answers (run close, or interrupt), an army has one (interrupt or lose units).

**7. Tiers.** Boss armor with 0 armour points, so life is the only dial.

| Tier | Brann level | from turn | Life | Attack | Gold | XP | Brann alone | 40 units alone | 40 units + Brann |
|---|---|---|---|---|---|---|---|---|---|
| I | 5 - 8 | 6 | 20,000 | 90 | 100 | 800 | about 185 s | 71 s | 52 s |
| II | 9 - 12 | 14 | 32,000 | 130 | 150 | 1,200 | about 195 s | 114 s | 72 s |
| III | 12 - 16 | 24 | 50,000 | 180 | 200 | 1,600 | about 200 s | 179 s | 94 s |
| IV | 15+ | 34 | 75,000 | 240 | 300 | 2,000 | about 205 s | 268 s | 116 s |

- Model: Brann with 55 / 80 / 118 / 167 damage per second plus one Weak Point per 15 s; a unit with 20 damage per
  second that hits 70% of the time and does half damage. Phase gates (10 to 20 s each) and losses are **not**
  included, so real fights are longer.
- For comparison: Dimensius has 22,000 life and 16 armour, that is about 43,000 effective life. He lies between II and
  III.
- **An army that does not split does not win.** At tier II about ten standard circles fall in 114 s, each hits about
  40% of the units for 75% of their life. Two hits kill. A player who splits his army can do it, and so can an army
  **with** Brann, because he breaks the big casts and shortens the fight.

**8. Credit.** If Brann did 20% of the damage or broke 2 bars, he gets the full boss reward, no matter who hits last.
Otherwise he gets half. A helping faction gets 5 gold per unit that was in the arena, at most 100. This removes the
race for the last hit.

**9. Leash and reset.** A boss that finds no enemy for 12 s walks home and heals 4% per second. Bosses that march
(Stitches) do not reset, they continue.

**10. Loot.** Every boss drops one **core** (needed for a Titan item, only Brann can pick it up) and the gold above.
No boss drops an artifact that other heroes can use, except DW-3, where the artifact already exists today.

### 7.3 Boss overview

| | Boss | Tier | Where | Spawned by | The one idea |
|---|---|---|---|---|---|
| B1 | Ironaya | I | Uldaman, Badlands | Brann (staff puzzle) | learn the beam and the bar |
| B2 | Stitches | I | Duskwood | IN-3 | a boss that walks towards a town |
| B3 | Mekgineer Thermaplugg | I | Gnomeregan | IN-7 / DW-5 | six bomb chutes, one pair of hands |
| B4 | Gahz'rilla | II | Zul'Farrak | Brann (gong and mallet) | the arena shrinks |
| B5 | Fleet Master Firallon | II | Stranglethorn coast | IN-1 | the danger comes from the ship, not from him |
| B6 | Ingvar the Plunderer | II | Howling Fjord | IN-4 | he comes back, if you let him |
| B7 | Atal'alarion | II | Sunken Temple | IN-10 or Brann | hide behind statues |
| B8 | Elemental Lord (4 variants) | III | Un'Goro, Winterspring, Azshara, Silithus | IN-5 | four rules, one frame |
| B9 | Magmus | III | Shadowforge, while dormant | Brann | a corridor of flame statues |
| B10 | Temple Guardian Anhuur | III | Uldum | DW-3 | two levers, two beams |
| B11 | Commander Sivara, then the Blackwater Behemoth | IV | coast, then Nazjatar | IN-6 | light in the dark |
| B12 | Tribunal of Ages and Sjonnir | IV | Mimiron's tomb | the key | survive while you must stand still |

**Where the Weak Point comes from.** A broken bar always opens it. Bars come only every 16 to 25 s, so each boss has a
second way, and only both together give the planned one per 15 s:

| Boss | Second way | | Boss | Second way |
|---|---|---|---|---|
| B1 | *Arcing Smash* misses everybody | | B7 | *Sweeping Slam* breaks one of his own statues |
| B2 | the Hook hits a tree, a wall or the Watcher | | B8 | the lord is hit by his own arena rule |
| B3 | two chutes closed within 5 s | | B9 | *Fiery Burst* lands on a flame statue |
| B4 | she surfaces on the ice | | B10 | a lever is pulled while a beam passes behind him |
| B5 | a keg explodes next to him | | B11 | Behemoth: it bites a spot he lit as bait. Sivara: she stands in her own pool |
| B6 | *Smash* hits the wall | | B12 | a face he switched off shoots at Sjonnir |

### 7.4 The encounters

Format: cast -- telegraph -- effect -- answer. What the bosses say: 17.9. "Bar n" = Break Bar with n pips. **The
damage numbers are for heroes.** Player units take the tier's percentage of 7.2 (60 to 100% of their maximum life)
from every telegraphed attack. The arena is the largest free square I found near the spot (offline pathing, doodads
not included, so `[check]` in the editor).

---

**B1 Ironaya** -- arena around 18044, -11204 (half size about 390) · model: `GolemStatue`, scale 1.8

*Lore:* the titans' sleeping guardian of the map chamber of Uldaman. *Divergence:* Archaedas is a hero of Ironforge
here ("The Discs of Norgannon"), so she guards the staff, not him. The two quests do not touch each other.

| Cast | Telegraph | Effect | Brann's answer |
|---|---|---|---|
| Arcing Smash (every 9 s) | cone of 120 degrees, 1.2 s | 250 damage, knock back 250 | step through her, not away |
| Lens of the Makers (at 66% and 33%, later every 18 s) | line, 2.0 s | rotating beam. **Bar 1** | interrupt, or run inside 400 |
| Wake the Stone (at 50%) | two statues glow for 3 s | 2 Stone Watchers, 550 HP each | shoot a glowing statue once: it stays stone |

- **Lesson:** save the shot for the lens. If he uses it for damage, it is on cooldown.
- **Weak Point:** the lens itself, after a broken cast.
- **Army without him:** she dies fast, but two full beams at the gates cross the whole army.
- **Ignored:** nothing happens, she sleeps.
- **Core:** *Lens of the Makers*.

**B2 Stitches** -- starts near 10304, -16512 (west of Duskwood) and walks to Darkshire (12448, -15200), then Goldshire
(10720, -13664) · model: stock Abomination, scale 1.6

*Lore:* an old hermit asks for harmless ingredients and builds an abomination. The town learns it too late.

- He walks at speed 60 and stops at 4 graves for 25 s each to eat. The whole march takes a little over 3 minutes.
- If he reaches Darkshire, he destroys buildings until he is killed. If he reaches Goldshire, he collapses by himself.

| Cast | Telegraph | Effect | Brann's answer |
|---|---|---|---|
| Hook (every 12 s) | line of 900, 1.2 s | pulls the first unit to him, 150 damage | side step; a summoned Watcher can take it |
| Gorge (at a grave, and at the gates) | he grabs a unit, 2.0 s | eats for 6 s, heals 2% per second. **Bar 2** | two shots within 8 s, or one shot + one stun of the client |
| Rot Cloud | circle of 350, 2.0 s | the first hit, then 40 damage per second for 8 s | leave |

- **Every body part he found in stage 0** removes one thing: no Hook, -15% life, or no Rot Cloud.
- **Army without him:** kill him between the graves, because he heals at each one.
- **Core:** *Stitched Heart*.

**B3 Mekgineer Thermaplugg** -- arena at 7996, -5572 (half size about 320) beside Gnomeregan · model: stock Tinker
robot

*Lore:* the traitor of Gnomeregan. *Divergence:* it happens above ground, because the city is Ironforge's quest
target. If Ironforge has already finished "The City of Invention", he attacks from outside.

- **Six chutes** stand in a circle. Every 6 s a random chute opens and releases a walking bomb every 4 s until it is
  closed.
- A bomb walks to the nearest **structure** and deals 400 damage to it (100 to units).
- Brann closes a chute by using it (1.0 s). A shot into an open chute closes it for 25 s and explodes the bomb inside.

| Cast | Telegraph | Effect | Brann's answer |
|---|---|---|---|
| Steam Purge (every 20 s) | he rises, 1.5 s | all chutes open at once. **Bar 1** | interrupt. This is the whole fight |
| Wrench Throw | line, 1.2 s | 180 damage, 1 s stun | side step |
| Overload (at 33%) | red glow | chutes open every 4 s instead of 6 s | clear one half of the circle, stay there |

- **Army without him:** place one unit at each chute. It works and binds six units.
- **Core:** *Pocket Reactor*.

**B4 Gahz'rilla** -- arena at -9732, -14084 (half size about 640) by Zul'Farrak · model: `SkyHydra.mdx` or stock Hydra

*Lore:* the hydra the Sandfury worship as a demigod. She rises when the gong is struck with the right mallet.

- **Lock and key:** the mallet comes from **Jintha'Alor** (17792, 3456) in the Hinterlands, on the other continent. It
  weighs him down (-15% speed) and is lost when he dies: it lies on the ground for 60 s, then returns to Jintha'Alor.
- If the trolls (P9) hold Zul'Farrak, they are asked first: they may forbid it (no fight, Brann keeps the mallet) or
  allow it and receive 10 Knowledge.

| Cast | Telegraph | Effect | Brann's answer |
|---|---|---|---|
| Freezing Breath (every 11 s) | cone of 60 degrees, 1.5 s | 200 damage, frozen for 2 s | circle around her |
| Flood (at 66% and 33%) | water rises at the edge, 2.0 s, then 6 s | after that the outer third of the arena is ice: 60 damage per second. **Bar 2** (one pip: the ice melts after 20 s) | two shots, or fight in a smaller arena for the rest |
| Submerge (every 25 s) | bubbles follow him for 4 s | 350 damage where she comes up | keep moving, lead her to the ice: she stuns herself for 3 s |

- **Army without him:** two missed Floods leave one third of the arena, and 40 units do not fit there.
- **Core:** *Hydra Scale*.

**B5 Fleet Master Firallon** -- beach near 10812, -20484 (half size about 450) · model: Bandit Lord; ship: `h0AX`
frigate

*Lore:* captain of the *Crimson Veil*, the Bloodsail flagship before Booty Bay.

- He is weak (his life counts as tier II, his attack as tier I). The **ship** is the boss: it cannot be attacked.

| Cast | Telegraph | Effect | Brann's answer |
|---|---|---|---|
| Signal the Broadside (every 16 s) | he raises a flag, 2.0 s | 9 shells in a 3 x 3 grid (each a circle of 200), 220 damage. **Bar 1** | shoot the flag |
| Powder Run | 3 pirates with kegs run at him | a keg explodes for 300 | shoot the kegs next to Firallon: they hurt him three times as much |
| Riposte (4 s) | blade raised | melee attackers take their damage back | stop attacking or use range |

- **Twist:** in the last phase he runs for his boat (40 s). If he escapes, he comes back once, 8 turns later, with
  full life.
- **Core:** *Captain's Spyglass*.

**B6 Ingvar the Plunderer** -- arena at 6012, 16316 (half size about 320), Howling Fjord · model:
`VrykulWarriorV5Optimized`, second form `UndeadVrykul`

*Lore:* lord of the Dragonflayer clan. When he falls, a val'kyr raises him again.

- **Life 1** (60% of the total): *Smash* (cone of 90 degrees, 1.5 s, 300 damage) and *Staggering Roar* (silence 3 s,
  **Bar 1**).
- **The return:** he dies, a val'kyr descends and channels for 8 s. **Bar 3.** Every pip removed takes a third of the
  life he would return with. Three pips: he stays dead.
- **Life 2** (40% of the total, less with pips): *Shadow Axe* flies in a slow circle through the arena, 120 damage per
  second.
- **Why Brann:** 3 pips in 8 s need two shots (cooldown 6.5 s) **and** one helper: a client's stun, the Watcher's slam
  or a Titan Key. This is the boss for playing together.
- **Core:** *Val'kyr Feather*.

**B7 Atal'alarion** -- arena at 16508, -16068 (half size about 580), beside the Temple of Atal'Hakkar · model: stock
Mountain Giant or `EarthElemental.mdx`, green

*Lore:* the guardian who appears when the six serpent statues are touched in the right order. Hakkar himself is not
involved, because he belongs to the trolls' path.

- The six statues of the puzzle (12.5) are the arena. They are cover.

| Cast | Telegraph | Effect | Brann's answer |
|---|---|---|---|
| Gaze of the Serpent (every 20 s) | eyes glow, 2.5 s | a pulse over the whole arena: 450 damage. **Bar 2** (one pip: half) | stand behind a statue. "Behind" = the line from the boss to him passes within 90 of a statue |
| Sweeping Slam | half circle, 1.2 s | 280 damage, throws him 300 away -- out of cover | bait it before the gaze |
| Shatter (after every gaze) | the statue that covered him cracks | statues are used up: 6, 5, 4 ... | change sides; a gaze with an empty bar cracks nothing |

- **Army without him:** there is cover for about 6 units.
- **Core:** *Serpent Idol*.

**B8 Elemental Lord** -- one of four, decided by the breach · models: stock Lava Spawn / Revenant / Rock Golem /
Tornado

*Lore:* the four lords who led elemental invasions into Kalimdor.

Shared: every 18 s **Elemental Fury** (2.0 s, **Bar 2**): the rule of the arena becomes twice as strong for 10 s (two
shots end it after about 7 s). At 66% and 33% a rift opens; close it (3 s channel) or the lord heals 5%.

| Lord | Arena | Rule of the arena | What Brann does |
|---|---|---|---|
| Baron Charr (fire) | Un'Goro rim -14212, -14148 (only from turn 20) | the ground burns where he stood | never fight twice in one place |
| Princess Tempestria (frost) | Winterspring -9668, 5948 | everybody slides 100 further after stopping | stop earlier, use walls |
| Avalanchion (earth) | Azshara -8452, 3900 | rock walls rise and cut the arena | use walls against his charge |
| The Windreaver (air) | Silithus -18052, -15620 (half size about 520) | gusts push for 2 s, direction shown first | shoot with the wind (+150 range), not against it |

- **Core:** *Elemental Core* (counts for every variant).

**B9 Magmus** -- Shadowforge void dungeon, hall at -17828, 22330 (half size about 900) · model:
`Unit_DarkIronGolem.mdx`

*Lore:* the guard of the iron hall before the emperor's throne; the statues of the hall spit fire.

- Only while Shadowforge is **dormant** (section 8). Majordomo Executus on the west side is not part of it; the path
  to him is closed with rocks.
- **The hall:** four flame statues at the corners. Every 7 s two neighbours fire a wall of flame along one side
  (telegraph 1.5 s, 300 damage). The pattern has a rhythm: north, east, south, west, then two sides at once.

| Cast | Telegraph | Effect | Brann's answer |
|---|---|---|---|
| Fiery Burst | circle of 350, 2.0 s | 260 damage | move with the statues' rhythm |
| Stoke the Statues (at 66% and 33%) | he hammers the floor, 2.0 s | the rhythm runs twice as fast for 15 s. **Bar 2** | break it |
| War Stomp | 1.2 s | 1.5 s stun in 250 | never stand close on beat 5 |

- **Core:** *Ember of the Black Forge*.

**B10 Temple Guardian Anhuur** -- arena at -15236, -19332 (half size about 520), Uldum · model: `HeroErtan_Fixed.mdx`
or stock Obsidian Statue

*Lore:* the first guardian of the Halls of Origination, a place Brann really explored.

- **Shield of Light** at 66% and 33%: immune, and he heals 1% per second until **two levers**, 1,000 apart, are pulled
  within 12 s of each other (2 s channel each). At the same time **two beams** turn in opposite directions (30 degrees
  per second).
- The levers are the puzzle: Brann runs from one to the other through a rhythm of two beams. His Watcher can hold one
  lever.
- Between shields: *Divine Reckoning* (circle of 200 on him, 1.5 s, 220 damage) and *Burning Light* (3 beams from the
  sky, 1.2 s).
- **Army without him:** easy levers, but two beams run through the army for as long as the shield is up.
- **Core:** *Sun Disc*.

**B11 Commander Sivara**, then **the Blackwater Behemoth**

*Sivara* leads the third landing of IN-6. She counts as tier III and drops the **Tidestone**, the key to Nazjatar.

- *Frost and Venom:* every 15 s she marks him blue or green for 10 s. Pools of the **other** colour heal him by 5%,
  pools of his own colour hurt. The colours have different shapes too (ring and star), for colour-blind players.
- *Overflow* (2.0 s, then 6 s, **Bar 2**): fills half of the beach with one colour (one pip: a quarter).

*The Behemoth* lives in the Lightless Cavern, arena around 15672, -28364 (half size about 800), the largest free space
of the Nazjatar dungeon. Tier IV · model: `Unit_Ny'alothaTentacle.mdx` plus stock Sea Elemental, or `NyalothaNaga.mdx`

- **Darkness:** his sight drops to 250, and the Behemoth is **Unseen** outside of light. Glowing jellyfish drift
  through the cave. Killing one gives him light (800) for 20 s and leaves a lit spot. His own Beacon works too, but
  only once a minute.
- *Feeding Frenzy* (every 30 s): the Behemoth hunts **the brightest spot**. So light is safety and bait at the same
  time.
- *Shockwave* (2.0 s, **Bar 3**): a ring runs outwards, 500 damage, a third less per pip; it passes over lit spots
  without damage.
- **66% and 33%:** it swims to another corner. Bubbles and dead jellyfish show the way.
- **Rule:** no CP can be attacked and no naga building is touched during the fight (section 8).
- **Core:** *Abyssal Pearl*, the strongest one, once per game.

**B12 The Tribunal of Ages and Sjonnir the Ironshaper** -- in Mimiron's tomb (13.5). The arena is at **128, 23424**,
at the western edge of the Storm Peaks (half size about 380). The old place at 3260, 22780 is out: the CP of the Storm
Peaks stands in it

*Lore:* in the Halls of Stone, Brann works at the console of the Tribunal while the watchers' faces fire at his
protectors, and Sjonnir waits behind the door. *Divergence:* here he stands there without five heroes, and the place
is the tomb of a keeper. It has **no** effect on "The Halls of Ulduar" (Ironforge against Ahn'Qiraj).

*Changed:* in the original, players protect an NPC who stands at the console, and protecting helpless NPCs is
unpopular. Here nobody is protected: Brann is the one at the console, he always has something to do, and part 1 is
short.

- **Part 1, the console (about 75 s):** Brann must collect 45 s of **channel time** at the console. Threats force him
  away:
  - *Marnak*: a dark star chases him slowly. Lead it away.
  - *Kaddrak*: two beams of light cross the platform (telegraph 1.5 s).
  - *Abedneum*: a burning circle (radius 200, 1.5 s) follows his last position.
  - every 20 s 3 iron dwarves. A Beacon or Watcher can hold them.
- After 15 s and 30 s of channel time one face is switched off, and **he chooses which one**.
- **Part 2, Sjonnir:** *Lightning Ring* (stay outside 400 for 6 s), *Chain Lightning*, and *Overcharge the Forge* (9
  s, **Bar 3**: 3 iron golems arrive, one less per pip). The faces he switched off in part 1 now shoot at Sjonnir and
  open his **Weak Points**.
- **Dying here** costs nothing but time: the door stays open for him, and the fight starts again at the part he
  reached.

### 7.5 The raid bosses that already exist

Rules: life, damage, place, quest and reward stay **as they are** (the two exceptions: finding b) of EV-3 and
Dimensius' armour below). Brann only adds one object or one bar to the fight, and only while a raid contract (5.6) is
active. Without one everything is as today. Every addition is a trade: one new danger, and a bigger chance when it is
handled well.

| Raid | What is there today | What Brann's presence adds |
|---|---|---|
| **Ragnaros** (Fireland Invasion) | leads the invasion from Sulfuron Spire; drops Sulfuras | *Wrath of Ragnaros*: a circle on the largest group, 2.0 s, knocks back. **Bar 2**. A broken bar stops his march for 10 s, so the defenders can regroup, and opens a Weak Point |
| **Tomb of Sargeras** | turn 15 and a hero of level 10 at the gate; a dungeon of demons and sea creatures up to Gul'dan's remains | four gate runes, readable only in the Beacon's light. Solved: the first three guard groups sleep until attacked. Unsolved: nothing changes |
| **Yogg-Saron** | the prison needs a hero of level 14; he drops Val'anyr | *Sanity:* every 30 s a wave of whispers (2.5 s). Who stands in the Beacon's light keeps control, everybody else runs away for 3 s. Each wave that nobody fails opens a Weak Point |
| **Dragons of Nightmare** (Taerar, Ysondre) | asleep at open portals from turn 6 | dream rifts heal the dragon by 1% per second. Brann closes them (3 s channel). A good first raid for a low-level group |
| **Broodmother of Stonetalon** | two harpy queens in Stonetalon | nests with eggs: a flare or a shot burns one. Each nest less means one wave less |
| **Dimensius** (Void Rift) | 22,000 life, needs a level 12 hero | a dark field closes in from the edge. The Beacon keeps a safe spot of its own radius. While he stands in the light, Dimensius loses 4 of his 16 armour |

*Open:* Yogg-Saron and Ragnaros could get a permanent Break Bar for everybody later. I would first see how the bar
works on Brann's own bosses.

### 7.6 Difficulty dial

The first dial is the boss column of the damage table (all armies at once). The second is one number per boss:
`BossPower` = 1.0. It scales life and damage together. Local mode lowers it (6.4). The third is the Weak Point (4%):
it only changes the fight for Brann. Never tune single spells first.

---

## 8. Dormant dungeons: Nazjatar and friends

### 8.1 Idea

`Dungeons/VoidDungeons.cs` keeps several dungeons shut until "their" fallback faction arrives. Until then they are
empty rooms with creeps. Brann may visit them as **temporary solo dungeons**. When the fallback starts, he is thrown
out and everything is as if he had never been there.

| Dungeon | Belongs to | For Brann | From |
|---|---|---|---|
| **Nazjatar** 9472, -32000 .. 17280, -26624 | the fallback of the Black Empire | Behemoth (B11), Highborne relics | turn 34, after Sivara |
| **Shadowforge** -20736, 21120 .. -14208, 24832 | the fallback of Ironforge | Magmus (B9), dwarven relics | turn 24 |
| **Deadmines** -28672, 16512 .. -24576, 25088 | the fallback of Stormwind | a timed escape: get the plans out before the mine floods, no boss | turn 14 |
| Timbermaw Hold, Exodar, Undercity | Druids, Legion, Forsaken | not used: too small, or the base is the dungeon | -- |
| Azjol-Nerub, Wailing Caverns | open for everybody | normal dig sites and one obelisk, no solo rules | -- |

### 8.2 The door: only for him

**Do not call `Instance.Open()`.** It activates both waygates for everyone, and the extra CPs inside would change the
economy (that is why the gates are shut, says the code comment). Instead:

1. Brann stands at the entrance (Nazjatar: the mosaic circle, stand at -4556, 1400) with the key item and pays 3
   Favor.
2. The script moves **only his hero** to the arrival point (14144, -30336) with `SetUnitPosition`.
3. The inner gate stays a waygate for nobody; standing on it for 2 s takes him out again.
4. While he is inside, the CPs of the dungeon are invulnerable, so he cannot liberate them (2.4) and give them away.

### 8.3 The visit resets everything

Preplaced creeps guard three of the four CPs inside Nazjatar. If Brann killed them, the naga player would later get
those CPs for free. So:

- **On entry:** record all Neutral Hostile units inside (type, place), hide them (`ShowUnit` false + pause) and spawn
  Brann's own encounter units with a `BrannDungeon` tag.
- **On exit, death, or eviction:** remove everything with the tag, show the recorded creeps again at full life.
- The prepared naga base (owned by Neutral Extra, invulnerable) is **never** touched.

### 8.4 Eviction

`VoidDungeons.Open(dungeon)` gets one line before it opens: `BrannDungeons.Evict(dungeon)`.

| Step | What happens |
|---|---|
| 1 | if Brann is inside: message ("The gates of Nazjatar are opening. Out!"), he is moved to the world entrance with 3 s of protection |
| 2 | his boss and adds are removed, the creeps come back (8.3) |
| 3 | the contract ends as **Void**, with 50% of the XP for the progress he made |
| 4 | if he had not got the core yet, the Ironforge workshop sells it from now on for 200 gold + 4 Favor. A Titan item never becomes impossible because somebody else lost a war |
| 5 | the dungeon is closed for Brann for the rest of the game; IN-6 stops |

Defer steps 2 and 3 out of the death or owner-change event (0 s timer), as `docs/LESSONS.md` rule 4 demands.

### 8.5 Same rules for a player who leaves

If the human leaves while he is inside, run the eviction first and hand the hero to the bot afterwards (2.7).

### 8.6 Order of the visit

Sivara drops the Tidestone (IN-6), the Tidestone opens the door for Brann alone, the way to the Lightless Cavern leads
past three alarm bells (8.7), the Behemoth waits at the end.

### 8.7 The Nazjatar alarm (your idea)

The way in is a trap run. Every mistake rings **one bell of the deep**. The third bell wakes Azshara.

| Trap | How to pass | Mistake |
|---|---|---|
| patrols that see 500 in front of them | time them, or lure them with a flare | seen for 1.5 s |
| pressure plates between coral, visible in the light of the Beacon | walk around | stepped on |
| sirens: whoever stands in the song walks towards them | stay behind pillars, or interrupt the song | reached the siren |
| currents that push for 2 s | cross in the pause | pushed into a patrol |

- He sees "Bells: 1 of 3" on the screen. A bell cannot be taken back.
- **Third bell:** from now on a naga landing of `R` units (6.1) every 2 turns at **every coast in turn**, good and
  evil, starting from the Maelstrom. Evil coasts too, otherwise he could use it as a weapon.
- **He can end it:** go back in and close the tide gate (three levers, 6 s each, while the dungeon is awake). Or the
  Behemoth dies. Or it ends by itself after 12 turns.
- **It cannot be closed** if a human or bot plays Nazjatar as his fallback: then the gate belongs to that player, and
  the landings stop because the faction fights for itself.
- It never starts before turn 30, and once per game.
- **Punishment for Brann:** while landings run, no new contracts except IN-6. Points he has stay.
- *Only an idea, as long as your rework is open (Q8):* the third bell summons Nazjatar as a **real temporary bot
  faction** instead of landings. Closing the gate removes it and frees the slot.

---

## 9. Abilities

### 9.1 Base values

An intelligence skirmisher. The 24-player map already has a Brann (`24p:H04Q`, range 900, speed 255). The look comes
from your new model (2.2); the kit is new. Range drops from 900 to 650.

| | Level 1 | 6 | 10 | 15 | 20 |
|---|---|---|---|---|---|
| Life without items | 750 | 988 | 1,178 | 1,415 | 1,652 |
| Mana | 360 | 578 | 752 | 969 | 1,187 |
| Average attack damage without items | 48 | 63 | 74 | 89 | 103 |

STR 19 + 1.9, AGI 17 + 1.5, INT 24 + 2.9, base life 275, base damage 20, attack cooldown 1.9 s, range 650, speed 255
(many heroes here: 220). He has **less life than any frontline hero** and no way to heal in a fight except potions.

20 skill points (`MaxHeroLevel=20`): Q, W, E with 4 levels each, R with 3 levels (hero level 6 / 12 / 18), 5 points
attributes.

### 9.2 Skills

**Q -- Concussive Blunderbuss** (unit target, range 650, cast point 0.2 s, instant shot)

| Level | Damage | Cooldown | Mana |
|---|---|---|---|
| 1 / 2 / 3 / 4 | 100 / 160 / 220 / 280 | 7.5 / 7 / 6.5 / 6 s | 25 / 30 / 35 / 40 |

- Stun: 0.4 s on units and creeps, **0.25 s on heroes**: enough to stop a channel (a town portal, a ritual), not
  enough to start a kill.
- On bosses: 1 Break Bar pip, or a Weak Point hit (4% of maximum life). The cooldown is the puzzle: whoever shoots for
  damage has no interrupt.

**W -- Expedition Beacon** (point target, range 400)

| Level | Radius of the light | Lasts | Life regeneration per second |
|---|---|---|---|
| 1 / 2 / 3 / 4 | 500 / 550 / 600 / 650 | 60 / 75 / 90 / 105 s | 1.0 / 1.5 / 2.0 / 2.5% |

- **True sight** in the whole radius, from level 1.
- **Light of the League** (the aura): everyone friendly in the radius carries the light. On its own the light does
  nothing for combat. It is a **key** that other content asks for:

  | In the light ... | Used in |
  |---|---|
  | the **Unseen** become visible and can be hurt | IN-11, TH-4, B11 |
  | hidden runes, doors, traps and strongboxes appear | digs (12.3), TH-4, Tomb of Sargeras, Nazjatar (8.7) |
  | crystals start to glow if one Beacon reaches all of them | the placing puzzle (12.3) |
  | fear, whispers and darkness have no effect | Yogg-Saron, Dimensius, the Behemoth |

- **Healing:** Brann and at most **8** units of his client. It stops for 3 s on every unit that takes damage.
- *Recall:* a 4 s channel brings him back to the Beacon from up to 3,000 away. Any damage cancels it.
- 1 Beacon at a time, 300 HP, cooldown 60 s, 75 mana. **Enemies see the light** on the minimap when it burns on their
  land.
- In PvP the true sight also uncovers dreadlords, assassins and mines. That is fine: 500 to 650 in one place, and he
  has to stand near it.

**E -- Relic Savant** (passive)

| Level | More damage to creeps, constructs, bosses | Less damage from them |
|---|---|---|
| 1 / 2 / 3 / 4 | 16 / 24 / 32 / 40% | 5 / 10 / 15 / 20% |

- **No effect on player units.** This is the most important line of the kit: his growth goes into PvE.
- Each completed relic collection (12.6) gives +1% to both, at most +8%.
- Weak Point hits are not increased by it, otherwise solo fights get too short.
- Does not work inside V0-L7R-0N.

**R -- Awaken Titan Watcher** (point target, range 500)

| Level | Life | Damage | Lasts | Cooldown |
|---|---|---|---|---|
| 1 / 2 / 3 | 1,200 / 2,000 / 2,800 | 30 / 45 / 60 | 40 s | 150 / 135 / 120 s |

- *Stone Shadow:* boss beams and pulses stop at the Watcher. Behind it is safe.
- *Slam* (once per summon): removes 1 Break Bar pip, or stuns creeps for 1 s.
- Deals 50% to player units, nothing to structures, gives no vision beyond 600.
- Look: the "Stone Watcher" of Archaedas (`nZa8`). Give Brann his **own** unit type, otherwise balancing one changes
  both.

**D -- Survey** (innate, cooldown 6 s, 12.4) and **F -- Saddle Up** (innate): 3 s channel, then speed 400 until he
attacks, casts or takes damage. 15 s cooldown after losing the ram. Not inside dungeons or boss arenas.

### 9.3 Deliberate gaps

| He has no ... | which means | a gadget (10.4) can fix **one** of them |
|---|---|---|
| blink, stealth, jump | caught = in danger | *Flash Powder* or *Battering Boots* |
| long stun | no kill setup | *Gnomish Net* (not on heroes) |
| healing in combat | loses long fights | *Stoneform Charm* or *Soul Lantern* |
| area damage | useless against 40 units | *Flail of the Deep*, against creeps only |
| damage to structures | cannot siege | -- nothing fixes this |

There is only **one trinket place**, and at most **two** items with an active ability work at once (10.4). So he never
closes all gaps.

### 9.4 Damage against players

| Target | Multiplier on everything he does |
|---|---|
| player units | 0.7 |
| player heroes | 0.6 |
| player structures | 0.25 |
| control points | 0.5, and 0 for 4 turns after a liberated CP (2.4) |
| creeps, insurgents | 1.0, plus Relic Savant |
| bosses | `BrannVsBoss` = 1.0, plus Relic Savant |
| V0-L7R-0N with him inside | not in this table, see 13.8 |

One damage handler, one table. Dials: 7.6.

---

## 10. Equipment, gadgets and workshops

### 10.1 What the engine gives you

Collected from the 3.0 / 3.0.1 notes and the Hive tutorial thread (sources in appendix D). Compare with your local
build.

| Fact | Consequence |
|---|---|
| 9 fixed slots: head, chest, gloves, boots, 2 rings, primary, offhand, trinket. The count cannot be changed | the item table below has exactly these slots |
| the bag has 30 fixed places; the ability field for the size does nothing in 3.0.0 and 3.0.1 | plan with 30 |
| items with an **equipment type** go only into the bag. A hero without the bag ability cannot pick them up | **a free guardrail:** Brann's gear is useless for every other hero, without any script |
| items resting in the bag give no bonuses, **but** with the bag ability attached to the unit and a full 6-slot inventory, items picked up from the ground can still work from the bag | keep his 6 classic slots for potions and keys and test this case |
| "Actively Used" = true on an equipment item can leave its ability on the hero for ever | leave it off on every equipment item |
| two items that change the **same** ability: only the first works | never let two items change Q, W, E or R |
| no native reads the summed stats | keep an own table of item values for the `-heroes` command and dumps |
| morphing can remove talent abilities | Saddle Up must **not** be a morph: change speed and attach a ram effect |
| events and natives exist: `EVENT_PLAYER_UNIT_EQUIP_ITEM` / `UNEQUIP_ITEM`, `BlzUnitEquipItem`, `BlzUnitUnequipItemFromSlot`, `BlzUnitItemInEquipmentSlot`, `BlzGetItemEquipmentType`, `BlzGetEquippedItem` | set bonuses and the rule "at most 3 Titan items" are possible. **Use the `Blz` names**: the ones without prefix will be removed |
| the new abilities only show up with the game data version "Forsaken Kingdom" | the slot needs your `--variant patch3` build, or the normal map moves to it |

**3.0 talents:** *default* not in the first version. There is no "talent learned" event, and the reports about
resetting them are full of bugs. The three item tiers already give him a build.

### 10.2 Three tiers

*Only in the 3.0 build (step 7). Until then he uses the six classic places and normal shop items.*

| Tier | How | Price | Where | Limit |
|---|---|---|---|---|
| **Field** (basic) | bring a classic item: the smith turns it into the same item for an equipment slot | the item + 40 gold | Ironforge and every workshop | -- |
| **Relic** (complicated) | a Field item + one matching relic from a dig | 120 gold + **2 Favor** | **only the workshop that masters this slot** (10.5) | needs 3 finished contracts |
| **Titan** (extreme) | a Relic item + a boss core | 250 gold + **4 Favor** | **only Ironforge**: the hero comes home to the great forge | needs 8 finished contracts; **at most 3 equipped** |

So your two ideas fit together: simple things cost money, complicated things also cost Favor, and the way of an item
leads from Ironforge into the world and back.

He can only improve, never lose an item. All equipment has "Can Be Dropped" = false and stays with him on death.

### 10.3 Item table

The classic item in the second column already exists in the map; the price is today's shop price, where the map sets
one.

| Slot | Bring this | Field | Relic | Titan |
|---|---|---|---|---|
| **Head** | Sobi Mask `rwiz` (50) | *Miner's Goggles*: +3 INT | +6 INT, Survey cooldown -1 s | *Eye of the Makers*: +10 INT, sees traps and hidden doors within 600 |
| **Chest** | Robe of the Magi `ciri` (65) | *Expedition Coat*: +100 life | +200 life, +1 armour | *Mithril Longcoat*: +350 life, +2 armour, 15% less damage from boss casts |
| **Gloves** | Runed Bracers `brac` (60) | *Rune-Reader's Gloves*: +8% attack speed | +12%, runes and marks 1 s faster | *Hands of the Earthen*: +18%, all channels 25% faster |
| **Boots** | Boots of Speed `bspd` (75) | *Ram-Leather Boots*: +15 speed | +25 speed, Saddle Up in 2 s | *Ley-Walker's Boots*: +35 speed, no slow from cold or mud |
| **Ring 1 / 2** | Ring of Protection `rde3` (100) or Slippers of Agility `rag1` (35) | *League Band*: +1 all | +2 all | *Signet of the Three Brothers*: +4 all |
| **Primary** | Tech-Orb 4000 `I01P` (50, sold at the Explorer's Vault) | *Scoped Blunderbuss*: +5 damage | +12 damage, +50 range | *Titan-Bored Blunderbuss*: +22 damage, +100 range |
| **Offhand** | **Claws of Attack** `rat3` to `ratf` | *Excavator's Claw*: +3 damage, a real claw on the hand | +6 damage, digging takes 1 s instead of 3 s | *Claw of Ironaya*: +10 damage, once per boss a claw strike removes 1 pip |
| **Trinket** | see 10.4 | gadget I | gadget II | gadget III |

Your example from the first brief, "turn a claw into a real claw", is the offhand row. With everything at Titan or
Relic he gains about **+50 damage and +500 life**: a level 20 Brann then has about 2,200 life. King Magni has about
2,670 at level 20 without any item.

**Speed is worth more than it looks:** +35 speed adds about 50 to the circle he can still leave in 2 s. Do not stack
more than one speed item, otherwise the numbers of 7.2 no longer hold.

### 10.4 Gadgets = ability items, and why he changes them

**Yes, gadgets are my name for ability items**: equipment with an active ability. There are two sorts.

**Trinkets** (one place). Made by goblins and gnomes. The unused ones stay in the bag.

| Trinket | From | Active effect (tier I / II / III) | Cooldown | Good against |
|---|---|---|---|---|
| **Flash Powder** | Talisman of Evasion `evtl` (55) | enemies within 250 miss for 1.0 / 1.25 / 1.5 s | 60 s | players |
| **Gnomish Net** | Dust of Appearance `dust` | roots one unit for 2 / 2.5 / 3 s, **not heroes** | 45 s | Chase |
| **Stoneform Charm** | Periapt of Vitality `prvt` (70) | 3 / 3.5 / 4 s: takes 50% less damage, cannot attack | 60 s | Poison, players |
| **Titan Key** | Amulet of Spell Shield `spsh` (125) | removes 1 Break Bar pip | 45 / 40 / 35 s | bosses |
| **Signal Flare** | Potion of Omniscience `pomn` (180) | reveals 900 / 1,100 / 1,300 for 12 s, with true sight | 60 s | Unseen |
| **Cloak of Shadows** | Cloak of Shadows `clsd` | makes up to **6 other units within 400 invisible for 45 s**: only units that do not fight (workers, mules, companions), never himself, never heroes. Attacking or casting ends it. Script: add `Apiv` for 45 s | 90 / 80 / 70 s | convoys, rescues |
| **Lucky Compass** | Amulet of Recall `amrc` (45) | the next Survey shows the exact spot | 180 / 150 / 120 s | Odd Jobs, digs |

**Items from Forsaken Kingdom.** These use abilities that the 3.0 campaign items already have, so there is little new
to script. They sit in a normal slot **instead of** the item of 10.3, at Relic strength.

| 3.0 item or ability | What it does there | For Brann | Slot | Good against |
|---|---|---|---|---|
| **Nevermelting Ice** | gives Cold Arrows | *Frostbite Rounds*: shots slow by 30% for 3 s | ring | **Chase**, Stitches |
| **Huge Flail** | gives Thunder Clap | *Flail of the Deep*: hits everything within 250; creeps only, no pip | offhand | **Swarm** |
| **Battering Ram** dash | charges in a line | *Battering Boots*: 350 forward in a straight line, 40 s cooldown | boots | **Beam**, being caught |
| **Soul Lantern** | a healing tether to one unit | *Lantern of the Deep*: tether to companion, Watcher or client hero, heals both; small light of 250 | offhand | **Dark**, long fights |
| **Cleansing Fire** | burns away harmful effects | *Purging Torch*: removes poison and burns graves, eggs and webs | primary | **Poison** |

`[check]` The names and effects come from public patch notes and forum guides, not from the campaign file. Open the
items in your 3.0 editor first. I found no complete list online.

**Limits**

- At most **2** items with an active ability equipped (script: `EVENT_PLAYER_UNIT_EQUIP_ITEM` takes the third one off
  again).
- He may change gear anywhere, but only after **10 s without fighting** and never inside a boss arena.
- The ring *of the Firelands* and other items with a random stun stay out: random stuns would break bars by luck.

**Contract tags** give him the reason to change. Every posting, dig and boss shows up to two tags **before** he
accepts:

| Tag | What waits for him | Helps a lot | Works too |
|---|---|---|---|
| **Swarm** | many weak enemies | Flail of the Deep | Watcher, a narrow pass |
| **Chase** | something runs away | Frostbite Rounds, Net | a detour on the ram |
| **Unseen** | invisible attackers | Beacon + Signal Flare | a companion with true sight |
| **Dark** | short sight | Lantern of the Deep | Beacon |
| **Beam** | rotating beams, moving walls | Battering Boots | running close, interrupting |
| **Poison** | clouds, disease, webs | Purging Torch, Stoneform | keeping distance |
| **Construct** | armoured machines | Titan Key, primary for damage | patience |

**No tag ever requires an item.** The third column must always work, only slower (guardrail G26). Preparing for a
known monster is a well reviewed part of The Witcher 3's contracts. Being locked out because an item is missing would
be the opposite.

### 10.5 Workshops all over Azeroth

The travelling camp is gone. Instead there are **13 fixed workshops**: NPC units owned by Brann's slot, invulnerable,
selling only to him (`Apit` without `Aall`; the Explorer's Vault `n07U` has both, which is why allies can use it.
`[check]` with an allied hero next to the smith).

Every workshop does four things: potions, Field items, Odd Jobs, and it is an **inn**: he revives at the last one he
visited, and the master knows where the nearest obelisk scout camps (13.2). What makes each one special:

| Workshop | Position | Region | Masters (Relic) | Also |
|---|---|---|---|---|
| **Ironforge**, great forge | 11232, -4736 | South Alliance | -- | start, **all Titan work** |
| Thorium Point | 14336, -8320 | South Alliance | **Primary** | Purging Torch |
| Booty Bay | 10432, -22272 | South Alliance | -- | trinkets Flash Powder, Net |
| Aerie Peak | 14272, 3872 | North Alliance | **Boots** | Battering Boots |
| Dalaran | 8960, 5312 | North Alliance | **Head** | the historian, once rescued |
| Silvermoon | 20576, 18720 | North Alliance | **Rings** | -- |
| Thunder Bluff | -15424, -3616 | South Kalimdor | **Chest** | Stoneform Charm |
| Gadgetzan | -8640, -13376 | South Kalimdor | **Gloves** | the engineer, once rescued: trinkets tier II and III |
| Theramore | -6784, -9376 | South Kalimdor | -- | Signal Flare, Titan Key |
| Everlook (Winterspring) | -9600, 7488 | North Kalimdor | -- | Frostbite Rounds, Lucky Compass |
| Boralus | 5088, -7584 | The Islands | **Offhand** | Lantern of the Deep |
| Howling Fjord | 6528, 14848 | Northrend | -- | Flail of the Deep |
| Area 52 | 1152, -22208 | Outland | -- | sells **one random Relic** for 150 gold, new every 10 turns |

- **Why so spread out:** upgrading an item is now a journey, and the way there leads past digs, obelisks and people
  who want something.
- **Closed:** while the town belongs to an evil faction or a hostile army stands within 900, the smith is "lying low".
  Then Ironforge does his Relic work for 50% more gold. If Ironforge itself falls, Thorium Point takes over the Titan
  work. So no item ever becomes impossible.
- A workshop gives **no** vision beyond 400. It cannot be used as a wall or a shield.
- **First version:** 4 workshops (Ironforge, Dalaran, Booty Bay, Gadgetzan), step 2. The others in step 7.
- **After he picked a side** workshops of enemy towns are closed for him.

**The two specialists** are rescued in OP-2 or in the Journal (J3, J5): *Springspindle Fizzlegear*, engineer, and
*Karnik*, historian (one free hint per dig or hunt, swaps 2 spare relics for 1 missing one).

Who they are and what they say: 17.2 and 17.4. Models that are already in the map: `DwarvenPaladin.mdx` (smith),
`Unit_DwarfEngineer.mdx` (engineer), `HeroRunemaster.mdx` (historian). Stock villagers, goblins and ethereals for the
rest.

---

## 11. Travel routes

He does not blink across war zones, he **buys passage**. Travel is his main Favor sink and works without any contract.

**How a trip works:** 3 s channel at the dock, the hero is hidden (`ShowUnit` false + pause, like the bot ferries),
the camera follows an effect along the line, he appears at the other end and cannot attack for 3 s. The holder of the
arrival CP gets a short message ("Brann Bronzebeard has landed in Ratchet"). Players who hunt him see it too.

| ID | Route | Points (checked: walkable, no doodad or preplaced unit close by) | Favor | Time | Condition |
|---|---|---|---|---|---|
| R1 | Menethil Harbour <-> Theramore, ferry | 12992, -2048 <-> -7232, -9856 | 2 | 35 s | -- |
| R2 | Booty Bay <-> Ratchet, ferry | 10432, -22272 <-> -10880, -4032 | 2 | 35 s | -- |
| R3 | Menethil Harbour <-> Howling Fjord, icebreaker | 12992, -2048 <-> 6528, 14848 | 2 | 30 s | the only way north before the plague removes the rocks |
| R4 | Stormwind Harbour <-> Borean Tundra, ferry | 7872, -10016 <-> -8608, 15456 | 2 | 40 s | from turn 10 |
| R5 | Ratchet <-> Gadgetzan, goblin zeppelin | -10880, -4032 <-> -7904, -13952 | 1 | 20 s | -- |
| R6 | Ironforge <-> Aerie Peak, gryphon | 11232, -4736 <-> 14272, 3872 | 1 | 20 s | free while Ironforge holds both sides |
| R7 | **Thandol Span, smugglers' ledge** | 15744, -800 <-> 15744, 1216 | 1 | 12 s | only while the span is sealed |
| R8 | Gadgetzan <-> Uldum, over the Veil | -7904, -13952 <-> -14784, -18496 | 3 | 25 s | while the Veil stands; free during DW-3 |
| R9 | Zin-Azshari -> Nazjatar, diving bell | -4556, 1400 -> 14144, -30336 | 3 | 15 s | section 8 |
| R10 | Menethil Harbour <-> Boralus, ferry | 12992, -2048 <-> 5088, -7584 | 2 | 25 s | -- |
| R11 | Dalaran <-> Area 52, mage's gate | 8960, 5312 <-> 1152, -22208 | 3 | 10 s | from turn 12. The way through the Dark Portal is free and dangerous |

R1 to R4 are the well-known harbour lines of World of Warcraft, so players will look for them in the right places.

**War risk.** A dock is closed while an evil or otherwise hostile player holds its CP, and for 30 s after that CP took
damage. The way back can be cut off: then he walks, rides, or uses another dock. That is wanted.

**Special routes as part of a contract** (free, once): the gyrocopter to Un'Goro's rim (EV-7), a gryphon to the
Pinnacle (EV-6), the supply flight (OP-6). Everything else is a normal purchase, as you suggested.

**Mount or route?** On foot (255) from Ironforge to Stormwind City about 2 minutes, on the ram (400) 75 s. To Howling
Fjord 153 s on foot, 98 s on the ram. Measured on the bot's route graph.

**No new portals** (your ground rule) is respected: only his hero travels, and nobody can follow.

---

## 12. Digs and puzzles

### 12.1 What a dig is now

World of Warcraft players found searching with a survey tool boring. So Survey is only a tool for the last few steps,
and the dig itself is a **small site with one thing to solve**:

| Site type | What he does | Time |
|---|---|---|
| **Rune path** | 5 hidden runes; the Beacon shows them; step on them in the right order while guards come | 60 s |
| **Two crystals** | one Beacon must light both. Where can it stand? (the placing puzzle) | 40 s |
| **Trapped corridor** | moving flame walls or beams in a rhythm, treasure at the end | 45 s |
| **Sleeping guardian** | one strong enemy with a Break Bar of 1 pip | 60 s |
| **Broken statue** | 3 pieces lie around, each guarded; which one goes where? | 60 s |
| **Haunted camp** | Unseen enemies; survive 40 s in the light while the lock opens | 45 s |

A dig = travel, a short clue, one site, one relic. Never the same type twice in a row.

### 12.2 Why every game is different, without breaking pathing

Nothing is ever placed at a random coordinate. **Every find uses a pre-checked anchor** (appendix B: 31 dig sites with
6 anchors each, generated from `PathingMap.json`, the doodads and the preplaced units).

```
dig  = theme (8)  ->  1 of the theme's 5 sites  ->  1 of 6 anchors  ->  1 of 6 site types
hunt = 3 digs of one theme in random order, for a whole collection
```

One hunt has 5 x 4 x 3 = 60 orders times 6 x 6 x 6 anchors = **12,960 variants per theme**, before site types and
clues.

Rules when the script picks an anchor:

1. skip it if a structure stands within 300 or if it is not walkable now (`IsTerrainPathable`),
2. skip places where a big event or a Regional Contract is running,
3. skip land of a hostile player, except when the dig is marked **forbidden** (on evil land, 2 relics instead of 1),
4. never the same place twice in a row,
5. all rolls once, synced, at the start. Clue texts are the same data for every client and only **shown** to Brann, so
   nothing can desync.

### 12.3 The Beacon as a key: light puzzles and the Unseen

**The Unseen** are enemies that stay invisible **while they attack**. In WC3 an invisible unit normally shows itself
when it hits. The stock ability **Ghost** (`Agho`) does not: forum threads agree that a unit with it stays hidden
during attacks, some say best together with Permanent Invisibility (`Apiv`). Both ids are already used in your map
(`u018`, `ushd`). `[check]` once in 3.0 with an attacking unit.

Rules, so that this is exciting and not unfair:

- every hit leaves **footprints** or a cold breath for 1 s, so attentive players can guess the direction,
- in the first 5 s of a fight they deal only **one third** of their damage,
- they never attack a base without a warning (IN-11 announces them, towers get true sight),
- in the light of the Beacon they are visible **and** move 20% slower. The same goes for every other true sight in the
  game.

**Three light puzzles** that need no terrain change:

1. *Hidden runes:* effects that are only shown while the Beacon's radius covers them.
2. *Two crystals:* both must be inside one radius. At level 1 (500) there is only one good spot, at level 4 (650)
   many. So the same puzzle gets easier with skill points.
3. *Hold the light:* the Beacon has 300 HP and attracts the Unseen. Protect it until the lock is open.

Code: a distance check against the active Beacon every 0.25 s. No aura buff is needed for the logic, only for the
icon.

### 12.4 Survey: the last few steps

A clue leads to a circle of 800. **Survey** (D, cooldown 6 s) places a tripod with an arrow and a light. Only he sees
it.

| Light | Distance to the find | Error of the arrow |
|---|---|---|
| red | more than 1,400 | up to 70 degrees |
| yellow | 600 to 1,400 | up to 30 degrees |
| green | less than 600 | up to 10 degrees |
| the ground glitters | less than 150 | dig: 3 s channel |

Simulated with 20,000 searches: from 800 away **2 surveys** (median), from 2,000 away 4. In a dig he needs one or two.
In an **Odd Job** (5.7) he starts far away and has no clue, so there he needs many. Same tool, opposite feeling, on
purpose.

**Clue types** that lead to the circle:

| Type | What he sees | Example (written for this document) |
|---|---|---|
| **Riddle** | a text with a landmark | "Where the serpent sleeps under green water, six stones still bow to it." -> Swamp of Sorrows |
| **Three pings** | three places on the minimap, one is true | a torn letter |
| **Rubbing** | the picture of a building or doodad that stands near the find | the pyramid of Zul'Farrak |
| **Carrier** | a roaming creep carries the next clue; tracks lead to it | "The gnoll with the shiny hat went south." |
| **Compass** | a start and two directions: "From the bridge 900 steps north, then towards the mountain" | Thandol, Menethil, Dun Modr |

The historian gives one free hint. After 3 minutes without progress the circle shrinks to 400.

### 12.5 Lock and key

A key is an item in his 6 classic slots, so carrying it has a cost. Keys and locks are never in the same place.

| Lock | Key(s) | Opens |
|---|---|---|
| Vault of Uldaman (Discs shrine area, 17400, -9216) | two staff halves: Badlands and Loch Modan | Ironaya (B1) |
| Gong of Zul'Farrak | the mallet from Jintha'Alor | Gahz'rilla (B4) |
| Six serpent statues of Atal'Hakkar | no item: the **order**. Each statue shows 1 to 6 marks when touched; the order changes every game. A mistake spawns 2 guards and resets it | Atal'alarion (B7) |
| Mirror chamber of Uldum | 3 mirrors, found in the ruins; turn them until the light hits the door | Anhuur (B10) |
| Shadowforge side door | the key a Dark Iron smuggler drops in the Searing Gorge | Magmus (B9) |
| **Mimiron's tomb** | the one key (section 13) | the Tribunal (B12), then V0-L7R-0N |

### 12.6 Relics: 8 collections of 3 pieces

| Collection | Dig sites (5 per theme) | Bonus when complete, besides +1% Relic Savant |
|---|---|---|
| **Dwarven** | Loch Modan, Badlands, Searing Gorge, Wetlands, Arathi | gryphon and ledge routes are free |
| **Troll** | Zul'Gurub, Swamp of Sorrows, Zul'Farrak, Stranglethorn, Tanaris | potions heal 25% more |
| **Kaldorei** | Dire Maul, Darkshore, Stonetalon, Winterspring, Desolace | sight +200 at night |
| **Vrykul** | Howling Fjord, Grizzly Hills, Storm Peaks, Dragonblight, Borean Tundra | the Watcher lasts 10 s longer |
| **Highborne** | Eldarath, Azsuna, Suramar, Dire Maul, Winterspring | +150 mana |
| **Tol'vir** | Uldum, Silithus, Tanaris, Zul'Farrak, Desolace | Survey also shows guardians |
| **Lost Kingdoms** (human) | Alterac, Arathi, Plaguelands, Westfall, Duskwood | Odd Jobs need 2 stones instead of 4 |
| **Titan** | Badlands, Uldum, Storm Peaks, Twilight Highlands, Barrens | the Break Bar of phase gates has 1 pip less (not below 1) |

Every relic can be used **once** as material for a Relic item. It still counts for the collection.

**Guardians:** each find has a 60% chance of a guard: 2 to 4 creeps that fit the region, `2 + turn / 12` units, at
most 5. No CP creeps are used, so nobody's early creep route changes.

---

## 13. One key, the tomb and V0-L7R-0N

### 13.1 The idea

> Loken murdered Keeper Mimiron and called it an accident. His mechagnomes saved his mind, but his greatest machine
> was locked away with his old body. They threw the key far away and cut the way to it into six stones, one piece each.

As in Heroes 3: every **obelisk** uncovers **a part of the same map**. The map shows where the **one key** lies. The
key opens **the tomb**. In the tomb waits **V0-L7R-0N**. When Brann climbs in, he finally has to belong somewhere.

*Lore check:* that Loken arranged Mimiron's death as a lab accident and that his mechagnomes built him a new body is
Warcraft canon. So are the machines he climbs into, and Brann's camp in front of Ulduar. *Divergence:* the key, the
obelisks and a tomb for the old body are invented. In lore the keeper lives on; here he can be the voice inside the
machine.

### 13.2 The six obelisks

8 regions, 2 checked places each. Per game the script draws **6 regions**: 4 of the first five, 2 of the last three.
So two obelisks always stand in evil land.

| Region | Possible places | Danger |
|---|---|---|
| North Alliance | Arathi 17408, 1600 · Plaguelands 12736, 10432 | low, the Plaguelands after turn 8 high |
| South Alliance | Swamp of Sorrows 16896, -15424 · Searing Gorge 15744, -9472 | medium |
| North Kalimdor | Winterspring -9344, 6592 · Stonetalon -18240, 128 | low |
| South Kalimdor | Barrens -13248, -6400 · Uldum -14464, -19648 (needs R8) | low |
| The Islands | Zuldazar -2624, -16064 · Stormheim 2304, 6592 | medium |
| **Northrend** | Dragonblight -1920, 16192 · Storm Peaks 1664, 22784 | **Scourge** |
| **Outland** | Blade's Edge -2496, -22720 · Nagrand -3392, -29248 | **Fel Horde, Illidari** |
| **Nerubian Kingdom** | Azjol-Nerub -20736, -25920 · its deep south -22848, -31360 | **Scourge.** Way in: the Icecrown door at -5547, 23940 |

- **Finding one:** the quest symbol marks a circle of 2,000. A **League scout** (N9) camps at its edge; for 30 gold he
  shows the way, and the circle shrinks to 800. The sweetener *From the Archives* gives the exact place.
- **Reading one:** a small site (12.1), then an 8 s channel. For 10 s a beam of light rises that **everybody** can
  see. 300 XP, 1 Favor, a piece of the map, and Mimiron says one line (17.5).
- They can be read in any order. Which piece he gets depends only on **how many** he has read.

### 13.3 The one key

**Where:** once per game the script draws one of the 31 dig sites and one of its 6 anchors (appendix B). So there are
186 possible places. Never within 3,000 of an obelisk of this game, never in Uldum while the Veil stands.

**What the map shows:**

| Obelisks read | Open tiles (of 16) | He knows |
|---|---|---|
| 1 | 3 | a coast or some trees: which continent, perhaps |
| 2 | 6 | with luck the zone |
| 3 | 9 | the zone, if he knows Azeroth |
| 4 | 12 | the zone for sure, the corner of it |
| 5 | 14 | one of the **2 closed tiles** hides the place |
| 6 | 16 | **the X** |

The tiles open from the edge inwards. The tile with the X always comes last.

**Digging.** *Field Journal* has the entry "Dig for the key here" as soon as he has read one obelisk.

| Rule | Value | Why |
|---|---|---|
| channel | **8 s**, damage or an order ends it | he must be alone and safe there |
| cooldown | **3 turns** after every finished try, right or wrong | nobody can comb the map: 186 places would take 9 hours |
| interrupted | 30 s cooldown | a wolf should not cost him 3 turns |
| hit | the key lies within **300** of him | the X on the map is about that exact |
| miss | "no key here", **no** hint about the distance | otherwise three tries would find it like a compass |
| seen by others | a cloud of dust during the channel, for everybody who has vision there | hunters may learn where he looks |

- So **guessing early is allowed**: with 4 or 5 obelisks a clever player can save one or two trips, and a wrong guess
  costs him 3 turns.
- **The right place:** the ground breaks open, a guardian rises (rules of *Sleeping guardian*, 12.1, with the strength
  of a tier I boss and a Break Bar of 1 pip). Then he takes the key. 1,200 XP.
- The key is **not an item**. It is a line in the quest and a sign on his screen. It cannot be dropped, traded, lost
  or stolen, also not by Illidan.
- If the anchor is built over or closed when he digs, the nearest free point within 300 counts.
- **Code:** a dialog entry instead of an own ability, because his command card is full. Click -> stop -> the channel
  of `ObjectiveHeroChannelAt` -> compare the distance. The cooldown is `NextDigAt` in the state and shown in the
  entry.

### 13.4 The map window

```
window (backdrop, about 0.40 x 0.40 of the screen, centred)
 +- picture of the zone with the key   1 frame, BLP 256 x 256, made before the game by a script
 +- the X                              1 frame, at the key's position inside the picture
 +- 16 parchment tiles, 4 x 4          cover the picture; each obelisk removes 2 or 3
 +- a line of text                     "Pieces: 4 of 6 -- next dig in 2 turns"
 +- title and close button
```

- The title is "?" until the sixth obelisk. The name of the zone is never written there before; to recognise the land
  is the game.
- **Pictures:** made from height, water, cliffs, trees and CPs like the test in `titan_map_popup_preview.png`. 31
  pictures, about 0.7 MB. Landmarks stay visible, because players of similar games had the full map and still did not
  know where to dig.
- **Frames:** `MacroTools/UserInterface/Frames/Frame.cs` (texture property). Create everything for all players at the
  start, load all pictures, only change `Visible` for Brann's player.
- Opens with *Field Journal* or a small button. Closes with Escape and when he takes damage.
- **Plan B** (T4 fails): the book window with one sentence per obelisk instead of a picture.

### 13.5 The tomb

- **Place:** 128, 23424, western edge of the Storm Peaks. It never moves and stands there from the start as a sealed
  door with six dark runes. **Each obelisk he reads lights one.** Everybody can see how far he is.
- In front of it stands **the Custodian** (N8), a mechagnome. He counts the runes for Brann.
- **Opens** when Brann reaches the Custodian with **the key** and hero level **14**. Nobody else can open it.
  Expected: turn 38 to 48. One key is less work than six, so the level is now what keeps the titan from coming too
  early.
- When it opens, all players get a story message and a ping. From now on everybody knows where he is for a few
  minutes.
- **The fight:** the Tribunal of Ages and Sjonnir (B12). Others may come and help or disturb.
- **Then** V0-L7R-0N stands up, and 13.9 runs.

### 13.6 The Journal: his regular quests

The first seven chapters are independent of the key. J8 is the main quest and runs beside them from turn 3. The pages
and what the people say: 17.4.

| | Chapter | From turn | What happens | Reward |
|---|---|---|---|---|
| **J1** | *A Map with Holes in It* | 0 | starts in Ironforge. One dig in Loch Modan, one conversion at the smith, one ride. At the end he finds the **empty map window** | 300 XP, 2 Favor, the claw as a first item |
| **J2** | *The Two Halves of the Staff* | 3 | Badlands and Loch Modan, then Ironaya (B1). The same content as DW-4: if Ironforge pays for it, both are done at once | 500 XP, core of B1 |
| **J3** | *The Tinker's Distress Call* | 6 | the first solo rescue: get the engineer out of a leper gnome camp near Gnomeregan (rules of OP-2) | 500 XP, engineer |
| **J4** | *Across the Great Sea* | 9 | the first crossing (R1 or R2 is free). Two digs in Kalimdor, one workshop there | 700 XP, 3 Favor |
| **J5** | *The Historian of Zul'Farrak* | 14 | free the historian, find the mallet, ring the gong (B4) | 900 XP, historian |
| **J6** | *Beneath the Black Mountain* | 24 | the Searing Gorge key, the dormant Shadowforge, Magmus (B9). If Ironforge has fallen: a dig in the Burning Steppes instead | 1,100 XP |
| **J7** | *What Glows in the Deep* | 34 | the way to Nazjatar: Sivara and the Behemoth (B11). If the naga have arrived: a duel with Sivara on the coast instead | 1,500 XP |
| **J8** | *A Key for a Keeper* | 3 | six obelisks, one key, tomb, titan | 2,000 XP |

### 13.7 If he falls behind

`expected level = 5 at turn 10, 10 at turn 25, 14 at turn 40, 17 at turn 60` (linear in between).

- 2 or more levels below (also after a level loss): Journal, obelisk and contract XP +50%.
- 2 or more levels above: contract XP -25%.

Check with the map's XP table (14 = 20,800, 17 = 30,400): contracts 12,300, five bosses 7,200, Journal 7,500, 10 digs
1,500, 6 obelisks and the key 3,000 give **31,500**. That is level 17 after 60 minutes, minus what the Fel Horde
takes.

### 13.8 V0-L7R-0N: a transporter with one seat

**Unit** `hZj5`, base Steam Tank (`h01P` / `hmtt`): your map already has ground units that carry others and fight.

| Value | Start |
|---|---|
| Life / armour | 9,000 / 8, **boss armor** (7.2) |
| Attack | 180 splash, every 1.6 s, range 600, chaos |
| Speed | 230 with Brann, **0 without him** |
| Size | collision 64: test bridges and gates |
| Damage to structures / CPs | 0.5 / 0.25 |

*Where the numbers come from:* against average units of your map (985 life, 20 damage per second, hitting 70% of the
time) it beats 40 of them with almost no life left and loses to 50. So it is worth **about 40 units**: like one more
faction army, in one place.

**Boarding**

| Moment | What the script does |
|---|---|
| empty | attack off (`UNIT_WEAPON_BF_ATTACKS_ENABLED`), speed 0, grey tint, name "V0-L7R-0N (empty)" |
| Brann uses *Load* | only his own hero is accepted (cargo hold copied from Acherus' `AZe2`: heroes only, capacity 1) |
| event `UnitTypeEvent.IsLoaded` | attack on, speed 230, normal colour, glowing eyes, four abilities added, name "V0-L7R-0N (Brann inside)" |
| every 0.25 s while loaded | `IsUnitLoaded(brann)` false -> back to "empty" (there is no unload event) |
| the titan dies | WC3 puts the passenger on the ground. One 0 s timer later the script checks that he is alive and visible, else it places him there with 40% life |
| Brann cannot be killed inside | the hunters must destroy the machine first |

**The hidden numbers (your GUI point):** while somebody is inside, WC3 shows the passenger instead of damage and
armour. So the abilities added on boarding include one **passive icon "Weapons online"**. Its text names damage, range
and armour. Enemies see the glowing eyes, the name when they point at it, and hear the engine.

**Abilities, only with him inside**

| Ability | Effect | Cooldown |
|---|---|---|
| **Rocket Strike** | circle 300, 2.0 s delay, 250 damage | 14 s |
| **Laser Barrage** | he stands and turns a beam through 120 degrees for 3 s, 100 damage per contact | 35 s |
| **Proximity Mines** | 6 mines around him, 150 damage each, visible to enemies | 30 s |
| **Orbital Drop** | see below | 10 turns |

**Orbital Drop: how it leaves Northrend.** Channel 10 s, 3 Favor, target: a CP or capital of the team he is sworn to.
It lands with a 2.5 s warning circle. **The first drop is free** and goes to the capital of his new faction. No
dungeons.

**Losing it:** a wreck (`hZj6`) stays for the rest of the game. Brann alone can rebuild it: 20 s channel, 200 gold, 2
Favor, then 3 turns wait, back with 50% life. Each loss adds one turn. Enemies see the wreck and can guard it. Out of
combat it repairs 1% per second at an own capital.

**Not possible:** Relic Savant, Weak Points and his items do not work inside. No kill by the titan gives him XP.

**Scourge version:** same unit, frost tint, name "V0-L7R-0N, Bound in Ice".

### 13.9 Picking a side

Runs once, when the titan wakes. The order matters:

1. **Who?** Undead: the Scourge player (he serves him already, only steps 7 and 8). Otherwise the client slot with the
   **most points**. Tie: who had the last completed contract. Nobody has points: Ironforge. Defeated factions do not
   count.
2. All running contracts end as **Void** with a full refund, all postings close.
3. Named aggressor, locks and passports are deleted.
4. `SideSlot` = that player. **His team does not change.** On the scoreboard he stays alone under "Explorers' League",
   with the line "sworn to Quel'thalas" instead of the points.
5. `Diplomacy.Refresh` sets, in both directions and with every member of that player's team: `Passive`, `HelpRequest`,
   `HelpResponse`, `SharedSpells`, `SharedVision`. Everybody else becomes hostile or neutral exactly as they are to
   `SideSlot`. **This can make Ironforge his enemy.**
6. The Board only offers him to that team.
7. The titan belongs to him, the first drop is ready.
8. Story message, chronicle, scoreboard line (17.6).

**What "single on the scoreboard" costs, and how it is solved:**

| Works per team today | For Brann |
|---|---|
| shared vision | by script, step 5 |
| the refresh when teams change (accords, conquest, fallback) | every 5 s: the relations of `SideSlot` are copied again, so he goes with the **slot** |
| the win with 11 members | he is **not** a member and does not count. If his side wins, the message and the game result name him as well |
| help of the bots | attack and heal beside him work through the alliance. The call home "a friend is under attack" compares teams, so nobody comes back for him. That is fine: he has no home |
| "Battle for Azeroth", taxes, votes of a team | he has no part in them |

- The **whispers do not stop**. If he is still corrupted, he now feeds the Old Gods as the friend of that team.
- Everybody can see the points on the scoreboard from the first contract on. That is the reason to hire him, and to
  stop others from doing it.

---

## 14. Existing events and pacing

### 14.1 What he may touch

| Existing content | Brann may | Brann may not |
|---|---|---|
| Plague of Undeath | EV-1: one detail | stop it, enter the three hidden bases before it |
| Dark Portal | EV-2: up to 2 turns | close it (that is Stormwind's "Seal the Dark Portal" with Khadgar) |
| Fireland Invasion, Ragnaros | EV-3, RA-1 | take Sulfuras |
| Imperial Tax | EV-4: hide and heal the mules, fight the ambush | raid the convoys |
| Great Alliance, truce, Thandol | R7, OP-5 | vote, open the span for others |
| Un'Goro, Veil of Uldum, aqir tunnel | EV-6, EV-7, EV-8, R8 | open Uldum for an army |
| Shared quests (Tomb of Sargeras, Yogg-Saron, Dragons of Nightmare, Broodmother ...) | work on them like every faction, RA contracts | keep an artifact |
| The Discs of Norgannon (Archaedas) | nothing, only shares the place | wake him |
| The Halls of Ulduar (race) | nothing | influence the race |
| Crown of the Triumvirate, Zin'rokh, Demon Soul fragments, Book of Medivh, Helm of Domination | carry them only as delivery for a client (RA, DW-3) | keep them |
| Temptations, accords, fallbacks | nothing | -- |

### 14.2 One timeline (turn = minute)

| Turn | The map today | Brann | The hunters |
|---|---|---|---|
| 0 - 5 | openings, first tax convoy at 5 | Magellas, J1, J2 starts, EV-1 / EV-2 windows open at 3, first obelisk | -- |
| 6 - 7 | dragons at the portals (6) | **first insurgency** (turn 6), Ironaya | -- |
| 8 - 11 | Plague (8 - 11), Dark Portal (8 - 10), Fireland research (8) | EV hand-ins; **no new insurgency** in the Plaguelands, the Swamp and Hyjal | first real chances to catch him |
| 12 - 15 | Fireland at the latest at 15, Shared Vision (14), Tomb of Sargeras (15) | J4, second insurgency at 14, Deadmines, Outland by R11 | first level losses and whispers |
| 16 - 24 | Un'Goro opens at 20 | tier II bosses, first Relic items, insurgency at 22, about 3 obelisks: the zone of the key | the third Scourge kill can come at any time |
| 25 - 34 | truce or war between North and South, Kalimdor crossing possible from 30 | main time for Regional Contracts, raids, J6, insurgency at 30, obelisks 4 and 5: the first guess | Old Gods at level 21 to 23 |
| 35 - 48 | fallbacks, flying citadels, Deathwing (45+) | Nazjatar, first Titan items, insurgency at 38 and 46, the sixth obelisk, **the key, the tomb** | last chance before he picks a side |
| 45 - 60 | accords (50), Avatar of Sargeras | **V0-L7R-0N fights for his faction**, insurgencies stop after 54 | the titan is now the target |

From turn 45 the end game belongs to the factions. That is why no new insurgency starts after turn 54.

---

## 15. Guardrails

### 15.1 The list

| # | Rule | What it prevents | Dial |
|---|---|---|---|
| G1 | he never owns a CP; a captured one goes to a good faction by a fixed order (2.4) | land grabbing | -- fixed |
| G2 | half damage to CPs, one liberated CP per 4 turns, never for the team with the most CPs (orders 3 and 4) | a free conquest machine | 3 - 6 turns |
| G3 | at most 2 contracts, at most 1 Regional Contract | hopping between fronts | 1 - 2 |
| G4 | Distress of 35 or more, never for the team with the most CPs | a win-more hero | 30 - 45 |
| G5 | the pair is locked 15 turns, the region 4 turns | ping-pong | 8 - 20 / 2 - 6 |
| G6 | client cooldown 10 turns | a private hero | 8 - 15 |
| G7 | a cap on the value of each contract (4.4) | contracts that decide games | see 15.2 |
| G8 | Aid Ledger: the most helped team pays more | one-sided help over time | 15.2 |
| G9 | damage to units 0.7, heroes 0.6, structures 0.25 | PvP carry | 0.5 - 0.8 |
| G10 | Relic Savant and Weak Points work only against PvE | PvE growth leaking into PvP | -- fixed |
| G11 | Beacon heals at most 8 allied units, stops on damage | a healing station for armies | 6 - 10 |
| G12 | equipment needs his bag and cannot be dropped | gearing other heroes | -- engine |
| G13 | registered artifacts only as delivery for a client | denying artifacts | -- fixed |
| G14 | at most 3 Titan items, at most 2 items with an active ability | late game scaling | 2 - 4 |
| G15 | no shared vision with anybody, also not with Ironforge, until he picks a side or is undead | a free scout. OP-3, OP-5 and OP-7 are the paid, short exceptions, the whispers (16.5) the unpaid one | -- fixed |
| G16 | resource trading is locked (already so) | feeding him | -- exists |
| G17 | neutral passport: he cannot attack good factions without a contract | griefing | -- fixed |
| G18 | after a contract the aggressor stays hostile for 120 s | switching sides in the middle of a fight | 60 - 180 |
| G19 | every event contract has a compensation, at most 3 per game | "my event was stolen" | amount |
| G20 | bosses he wakes stay in their arena and sleep when he leaves | aiming a boss at a player | -- fixed |
| G21 | insurgencies hit the strongest team more often, never a faction in distress | kicking the weak | weights |
| G22 | every insurgency can be solved without him and ends by itself | "we need Brann" | local mode |
| G23 | dungeon creeps are restored | a gift to the fallback player | -- fixed |
| G24 | Favor cap 15 | saving up, then flying everywhere | 12 - 20 |
| G25 | contract units are few, and militia has timed life | an army by contract | -- fixed |
| G26 | no contract, dig or boss needs a certain item | a wrong build that blocks the game | -- fixed |
| G27 | sweeteners: never the same one twice in a row, income share twice per game | buying him | -- |
| G28 | no hunt effect for 4 turns after a death | farming a helpless hero | 3 - 6 |
| G29 | raid bosses keep place, life and reward; a contract never locks others out | stealing shared content | -- fixed |
| G30 | the titan is worth about 40 units, is useless without him and stands in one place only | a weapon that ends the game | 13.8 |
| G31 | level loss: at most 1 per death, 4 per game, never below 5 | a death spiral | 2 - 6 |
| G32 | corruption has at most 3 stages, he knows of it, and three places can end it | a punishment without end | -- |
| G33 | three Scourge kills with 4 turns of protection between them: the raising takes at least 8 turns from the first kill | losing him in one bad fight | 3 - 6 turns |
| G34 | he joins a side only once | switching with a titan | -- fixed |
| G35 | digging for the key: 8 s channel, 3 turns cooldown, no hint after a miss | combing the map | 2 - 5 turns |
| G36 | Illidan takes at most 1 item per kill, 3 per game, never anything a quest or the end game needs | a robbed player who gives up | 2 - 4 |
| G37 | the spells of the gods never hold heroes longer than today; only area, damage, number and one cooldown grow | heroes who cannot play | 16.5 |
| G38 | at most one Story line from Brann per turn | a screen full of dwarf | 17.10 |

### 15.2 Aid value and the Aid Ledger

Every client reward has an **aid value (AV)** in gold, so contracts can be compared:

| Aid | AV |
|---|---|
| 1 gold | 1 |
| 1 basic unit | 25 (the map's median price) |
| 1 worker | 20 |
| 1 unit with 180 s timed life | 5 |
| 1 Knowledge | 5 (assumption, please correct) |
| a returned or liberated CP | its gold per turn x 10 |
| 1 Control Level removed | 2 |
| an area effect for 3 turns, or a capital seen for 60 s | 100 |

Check of the contracts: TH-1 with a 15-gold CP = 150 + 8 militia (40) + 5 levels (10) = **200** (cap 220). TH-4 with
two boxes = 2 x (75 + 100) = **350** (cap 400). OP-2 = 8 x 25 = **200** (cap 220). OP-7 = 100 + 50 = **150** (cap
220). DW-2 = 150 + 250 = **400** (cap 400).

**The ledger** adds up the AV per **team** over the last 20 turns. Liberated CPs count too.

| The client's team compared with the average of all good teams | Fee |
|---|---|
| more than 400 above | +50%, no L contracts |
| 200 to 400 above | +25% |
| normal | 100% |
| more than 200 below | -25% |

The difference is paid by or given to the League, not to Brann. A line in the Realm Trackers shows the ledger to
everyone, so accusations can be answered with a number.

### 15.3 What about the other side?

Eleven good factions can hire him, seven evil ones cannot. Against that:

1. each evil faction gains something of its own when it kills him (section 16),
2. the Scourge can win him completely, the titan included,
3. every event contract pays the owner of the event,
4. he is not needed anywhere (G22),
5. a **leading** good team gets more insurgencies (G21),
6. his obelisk beams and his Beacon give his position away.

The table of what to measure is in section E.

---

## 16. The Hunt: every enemy takes something else

| Who kills him | Takes | Effect | Ends |
|---|---|---|---|
| **Scourge** | his body | 3 kills: he is raised and belongs to them | never |
| **Legion** | his face | a dreadlord copy for 4 turns | unmasked or time over |
| **Fel Horde** | his strength | 1 level, its XP is shared by all Fel Horde heroes | he levels again |
| **Old Gods** | his mind | his contracts feed C'Thun and N'Zoth | purification, or both dead |
| **Illidan** | his treasure | one item, absorbed in 5 turns | Illidan dies in time, or it is gone |

### 16.1 Rules for all

- **Who counts as killer:** the owner of the unit with the last hit. If that is a creep or nobody: the last hunting
  player who damaged him within 10 s. Good players and bosses: no effect.
- **Which effect:** by faction. Ahn'Qiraj, Black Empire, Twilight's Hammer: Old Gods. Later factions take the effect
  of the slot's first faction (Sunfury: Illidan. Dragonmaw and Nazjatar: Old Gods. Satyrs: Legion).
- **Protection:** for 4 turns after a death no second effect, from anybody.
- **Finding him:** landing messages (11), obelisk beams (13.2), his Beacon on their land, and *Rumours*: button (3, 1)
  at the Hourglass of every hunter, 30 gold, once per 3 turns: "last seen in Northrend".
- Only with a **human** Brann. The support bot just dies and revives.
- What Brann and the others read after each kill: 17.7.
- One class `HuntDirector` listens to his death and calls exactly one effect, after a 0 s timer. No effect listens on
  its own.

### 16.2 Scourge: raised against his will

**The three kills.** Each one takes a visible piece. He comes back and has it replaced:

| Kill | What is missing | Replacement |
|---|---|---|
| 1 | his left hand | a gnomish claw (attachment on the hand) |
| 2 | an eye | a lens, slight grey skin |
| 3 | the rest | the Butcher |

- **No earliest turn** (your answer: he hardly meets them early). The protection of 4 turns (16.1) also counts here,
  so the third kill comes at least 8 turns after the first.
- **The Butcher.** After the third kill he does not revive. His body lies on a table in Scholomance (14880, 7328),
  where Doctor Krastinov cuts for **90 s**. All good players get a ping: "They are cutting him open." If Krastinov
  (3,000 life, 6 guards) dies in time, Brann is saved, revives normally, and the count goes back to 1. If Scholomance
  is in good hands, the table stands at the capital of the Scourge.
- **Bot help:** good bots with an army within 6,000 get the table as a goal through `AiApi.SetPointGoal`.

**Undead Brann (`HZj3`), for the rest of the game**

| | |
|---|---|
| Side | `SideSlot` = the Scourge player. Alliance and vision with his team by script (13.9), through every fallback. **On the scoreboard he stays single** |
| Hero | **the same unit** with another skin (`BlzSetUnitSkin` to `HZj3`, as `RosterSwap.ApplySkinNow` does), another name and new effects. So level, skills, items and the key need no copying. Look: pale, stitched, claw hand, frost breath |
| Kit | same numbers. The Beacon becomes a *Grave Lantern* (heals undead, still shows the Unseen), the Watcher a *Bone Watcher* |
| Running contracts | Void, full refund |
| Points | deleted for good clients. He does not pick a side any more |
| New contracts | only from the Legion team (Q5): OP-1 to OP-4, OP-7 against a good faction, TH-1 to TH-3 if they are in distress, RA, and the orders below |
| Key and tomb | he goes on with the pieces he has. The titan then fights for the Scourge |
| Travel and workshops | docks and workshops of evil or neutral towns; League smiths refuse him. Scholomance is his workshop |

**Four Scourge orders**

| Order | Size | What he must do | What the client gets |
|---|---|---|---|
| **SC-1 Fill the Wells** | M | poison 3 wells in one region (8 s each) | enemies there do not regenerate for 3 turns |
| **SC-2 A Familiar Face** | M | the guards still know him: he switches off the tower of a good CP for 90 s | an opening for an attack |
| **SC-3 The Corpse Cart** | S | collect 10 corpses after a battle | 6 skeletons for 180 s |
| **SC-4 The League's Archive** | L | rob the archive of a good capital and get out | 15 Knowledge |

**He does it, but he does not want it.** His quest texts are his own, with lines struck through and a second
handwriting below. Example: "Dig here. *I'm sorry, Magni.* Dig here." This is cheap to build (texts, 17.7) and carries
the whole idea.

**If others kill undead Brann:** good factions: he needs 30 s longer to revive and they get 5 Knowledge. Fel Horde,
Old Gods and Illidan: their normal effect. So yes, the concept also works for evil against evil.

### 16.3 Legion: the impostor

- 10 s after the kill `HZj4` appears at the place of death: his model, his name, his colour, his level minus 2. His
  gear is copied as plain numbers (life, damage), not as items.
- **Owner:** player 15 (index 14), not in the lobby, passive to all good players. The Legion gets shared control and
  vision (test T9).
- **He can:** walk through good land without being attacked, *Sabotage* (a CP tower within 600 stops for 60 s,
  cooldown 90 s), *Sleep* (10 s, one unit).
- **Unmasked** by any true sight, by his own attack, or by the real Brann within 800: he turns into a dreadlord of the
  Legion for 30 s and then leaves.
- Lasts 4 turns. He cannot take contracts, read obelisks or capture CPs.
- **Bot Legion:** a fixed program: walk to the capital of Brann's last client, sabotage the next two CP towers on the
  way, attack at the end.

### 16.4 Fel Horde: soul drain

- Brann loses **1 level**. Not below level 5, at most 4 times per game (G31).
- **The XP of that level goes to all living heroes of the Fel Horde player in equal parts.** It does not matter who
  made the kill (mostly a normal unit) or where the heroes are.

  | Brann falls from level | XP of that level | 1 hero | 2 heroes | 3 heroes | 4 heroes |
  |---|---|---|---|---|---|
  | 10 | 2,000 | 2,000 | 1,000 | 667 | 500 |
  | 14 | 2,800 | 2,800 | 1,400 | 933 | 700 |
  | 18 | 3,600 | 3,600 | 1,800 | 1,200 | 900 |

- Heroes at level 20 take no share, dead heroes neither. If nobody can take it, it is lost.
- After a fallback the heroes of the same slot get it (Dragonmaw follows 16.1).
- `UnitStripHeroLevel` takes a spell point with it. That is fine: he gets it back with the next level. The script
  notes his skills before and compares after (test T7).
- The catch-up rule (13.7) helps him back.

### 16.5 Old Gods: the double agent

**Who knows what**

| | |
|---|---|
| **Brann** | **everything about himself**: the stage, that his contracts now feed the Old Gods, and which places can heal him. He gets the quest "Black Water" with a minimap symbol on each of the three places, and a small icon at the edge of the screen (only for him) |
| the Old Gods team | the stage, and each vessel window: a private line (17.7) |
| everybody else | **nothing**. Not that he is corrupted, not by whom. They can only guess when a tentacle rises next to him |

**Stages:** each kill by an Old Gods player raises his corruption by 1, at most 3.

**After every contract he completes, whoever paid for it:**

| | Stage 1 | Stage 2 | Stage 3 |
|---|---|---|---|
| **C'Thun and N'Zoth**, if alive, each get | 1/3 level | 2/3 level | 1 level |
| **Vessel:** the Old Gods team sees through his eyes for | 20 s | 40 s | 60 s |

**1. Levels beyond the limit.** Both start at level 20, today's maximum. They alone may rise to **30**. Each level
gives the normal growth: about 125 life for C'Thun, 75 for N'Zoth, plus damage. Both are immobile, so life only helps
them at home. What the world feels is the next point.

**2. Their spells grow with every level above 20.** *Your point, checked in the code:* today each god has 3 spells
with 3 levels. 7 of these 9 points are held back and come from three quests. After that nothing can grow any more. So
the awakening adds a **power factor** on top of the learned level:

```
n        = level of the god - 20                (0 .. 10)
amount   = 1 + 0.06 x n + 0.0065 x n x n        life, damage, number of units: x 1.00 ... x 2.25
area     = square root of amount                radius: x 1.00 ... x 1.50, so the covered ground grows like the amount
```

Each level gives more than the one before, and every single contract is felt. For fully learned spells:

| God, spell | What grows | 20 (today) | 22 | 24 | 26 | 28 | 30 |
|---|---|---|---|---|---|---|---|
| **C'Thun** Spawn Tentacle | life / damage | 800 / 80 | 917 / 92 | 1,075 / 108 | 1,275 / 128 | 1,517 / 152 | 1,800 / 180 |
| Silence | radius | 250 | 268 | 290 | 316 | 344 | 375 |
| Unstable Evolution | radius | 300 | 321 | 348 | 379 | 413 | 450 |
| Inspire Madness (ultimate) | units turned | 6 | 6 | 8 | 9 | 11 | 13 |
| **N'Zoth** Spawn Tentacle (9 of them) | damage each | 30 | 34 | 40 | 48 | 57 | 67 |
| Corrupt Blood | damage per second | 100 | 115 | 134 | 159 | 190 | 225 |
| | Deathbringers | 4 | 4 | 5 | 6 | 7 | 9 |
| Sleep | cooldown | 45 s | 42 s | 39 s | 36 s | 33 s | 30 s |
| Mind Confusion (ultimate) | radius | 450 | 482 | 522 | 568 | 620 | 675 |

*Inspire Madness* and N'Zoth's tentacles also gain radius and life by the same factors. A spell learned only to level
1 or 2 grows by the same factor from its own value.

And three steps for the gods themselves:

| Level | |
|---|---|
| 24 | *Infinite Influence* reaches 1,000 instead of 800 |
| 28 | 12 tentacles instead of 9 around them |
| 30 | vessel windows always last 90 s |

- **What does not grow:** how long heroes are silenced, asleep or confused. Sleep already holds a hero for 120 s.
  Longer would only mean that somebody cannot play (G37).
- **The quests keep their value.** New spell levels would be the obvious way, but then a player could put his points
  there and skip the quests. So the factor sits on top, and a **skill point gained above level 20 is taken away**
  again (`AddSkillPoints(-1)`, test T6). The quests for the ultimates ("spend 5 skill points") do not change.
- **Code:** *Spawn Tentacle* of C'Thun, *Unstable Evolution* and *Inspire Madness* are script spells: one factor in
  their `OnCast`. *Silence*, *Corrupt Blood*, *Sleep* and *Mind Confusion* are engine spells: set the field of the
  god's own ability again after each level and after each learned spell level (test T10). N'Zoth's tentacles: adjust
  them when they appear (`UnitTypeEvent.Summons`).
- The text of the spells names the old numbers. After each new level the
  Old Gods team reads it in a private line: "C'Thun 24: spells +34%". Not on the scoreboard, it is secret.

**3. The vessel: the unique part.** C'Thun and N'Zoth have spells with unlimited range (*Spawn Tentacle*, *Inspire
Madness*, *Corrupt Blood*, *Mind Confusion* ...), but your trait *Infinite Influence* only allows them within 800 of
an **own hero**. During the window **Brann counts as such a hero.** So right after he helped Stormwind, a tentacle
can break out of the ground in the middle of Stormwind's army. This is exactly "his death hurts his allies", it uses
what the map has, and no other faction can do it.

- **Code:** `InfiniteInfluence.IsWithinRangeOfAnyHero` also asks a static list of vessels. Vision:
  `UnitShareVision(brann, player, true)` for the Old Gods team.
- **Bots:** levels, spells and vision work by themselves. `[check]` whether bot spell targeting uses enemies that are
  only visible near Brann.
- **Level cap** (`LevelCap`): `MaxHeroLevel=30` in `war3mapMisc.txt`. Every other hero that reaches 20: XP off
  (`SuspendHeroXP`), and if a quest pushes him higher, strip back to 20. Also after revival, hero swaps and
  `SetHeroXP`. This touches the whole map: its own drop and its own bot game.
- If C'Thun and N'Zoth are both dead, the corruption ends.

**Purification**

**No dispel, potion, item or healing removes it.** The corruption is a number in the script, not a buff, so there is
nothing on him that a spell could take off. Only somebody at one of three special places can do it:

| Place | Who | Position | Works while |
|---|---|---|---|
| Sunwell | Caelwyn Dawnsong (N4) | 18368, 21680 | the place is not hostile to him |
| Moonglade | Keeper Remulos (N5) | -13920, 11776 | same |
| Stormwind, at the square where the tax convoy starts | High Priestess Laurena (N6) | 10016, -10112 | same |

- He talks to the NPC and pays **4 Favor** (each further purification +2). Then a ritual: **15 s** in the light, any
  damage ends it and he can start again without paying twice.
- All stages are gone, the quest "Black Water" is completed. The levels C'Thun and N'Zoth already have **stay**.
- If all three places are lost, Remulos waits beside the nearest open workshop, and the ritual takes 30 s there. A way
  out always exists.
- Undead Brann cannot be purified. Whoever is not corrupted gets no offer, so nobody pays for nothing.
- *Why he will go there although he gains nothing himself:* the whispers get louder with each stage, each contract
  makes a future enemy stronger, and later he fights at the side of one of his clients.

**He never joins them.** Whatever the stage is, 13.9 decides by contracts.

### 16.6 Illidan: the thief

Illidan does not want the dwarf, he wants **what the dwarf carries**. He has always taken power from things. Brann
goes free and revives as after any death.

**What he takes:** one item per kill, **the most valuable one that is not essential**.

| Can be taken | Never |
|---|---|
| shop items in his six places (claws, rings, boots ...) | the key, everything a quest or contract needs |
| Field and Relic gear, trinkets (from step 7 on) | boss cores and Titan gear |
| if he has none of these: one relic of a collection (12.6) | potions, the lent Cloak of Shadows, his gun without upgrades |

**Absorbing: not at once.** Each turn Illidan drinks **a fifth** of the item. After **5 turns** it is empty and gone.

| Item | Illidan in the end | per turn |
|---|---|---|
| relic of a collection | +5 damage, +75 life | +1, +15 |
| shop item, Field gear | +10 damage, +150 life | +2, +30 |
| Relic gear | +20 damage, +300 life | +4, +60 |

- The bonus is a plain number on Illidan, not a copy of the item. A dwarf's glove on Illidan's hand would only cause
  bugs, and intelligence would be worth nothing to him.
- **At most 3 items per game**, together never more than **+40 damage and +600 life** (G36).
- While Illidan is dead or not yet trained, he does not drink.

**Getting it back** within the 5 turns:

1. **anybody kills Illidan:** Brann gets the item back, and Illidan loses what he has drunk from it,
2. **a break-in:** a 10 s channel at the Black Temple (7424, -29984), as long as at least one fifth is left. Illidan
   keeps what he already has.

After 5 turns the bonus stays with Illidan for good. Brann can make or buy the item again; the smith gives him 25% off
the first replacement.

- So a kill is worth something at once (one fifth), a lot later, and gives his enemies a reason to hunt **Illidan** in
  the next minutes.
- **Technical:** the item goes into a hidden storage, it is not destroyed, so it comes back as the same item. If
  Illidan changes his unit (metamorphosis, quests), the bonus is added again. `[check]` both.
- **Bots:** automatic. If the Illidari change through a fallback, items in storage return, finished ones stay gone.
- With a neutral Illidan (your rework, open) this rule can simply be switched off by `Hunts`.

---

## 17. Story: people, texts, announcements

### 17.1 What was missing, and the rule from now on

The plan so far said what happens, but hardly who tells it. From now on **a system without
its texts is not finished.** Every step delivers the lines of this section that belong to it. The texts below are
first drafts written for this map. Change the wording freely, the triggers stay.

**The voice.** Brann writes and talks dry, curious and a bit too brave. NPCs speak in one or two sentences. Nobody
explains a rule in a story line: numbers and rules belong in the quest text.

**Five channels**

| Channel | Who sees it | Tool | Length |
|---|---|---|---|
| **Say** | Brann only | a caption in the dialogue queue of the map, "**Name:** text" | up to 160 characters |
| **Page** | Brann only (client: his own version) | the quest text in F9, `QuestData` flavour and reward texts | up to 350 |
| **Note** | one player | one private line on the screen | up to 120 |
| **Alarm** | one team or one region | a line and a minimap ping | up to 120 |
| **Story** | everybody | `Announcer.Story` with a one-line headline; it also lands in the F9 "World Chronicle" | up to 220 |

- The existing `Dialogue` class needs a **sound file**. Our lines have none. So one small class `TextLine` implements
  `IHasPlayableDialogue`: `Play` shows the caption, `Length` is `2 + 0.055 x characters` seconds. Then `QueueDialogue`
  works as usual, two speakers never talk at the same time, and a recording can be added later without touching
  anything else.
- Captions can be switched off (`-captions off`). So **nothing important is only said**: every task also stands in the
  quest text.
- *Portrait of the speaker:* a transmission shows the talking head. Nice, but it covers part of the interface.
  `[check]`; the first version uses the caption alone.

### 17.2 The cast

All League NPCs are **units of Brann's slot**: same colour, invulnerable, no food, no attack, sight 400. Nobody has to
ally them, and one owner is easy to find and to remove in code.

| # | Who | Where | Model | Job in the story | Step |
|---|---|---|---|---|---|
| **N1** | **High Explorer Magellas**, head of the League | Ironforge, 11072, -4736. If Ironforge falls: beside the nearest open workshop | dwarf, `DwarvenPaladin.mdx` without weapon | hands out the Journal chapters, comments on them | 1 |
| **N2** | **Springspindle Fizzlegear**, engineer | captive at Gnomeregan (J3), then Gadgetzan, -8800, -13376 | `Unit_DwarfEngineer.mdx`, small | gadgets; knows how to repair the titan | 3 |
| **N3** | **Karnik**, historian | captive at Zul'Farrak (J5), then Dalaran, 8800, 5312 | `HeroRunemaster.mdx` | hints for digs, tells the story of a relic | 8 |
| **N4** | **Caelwyn Dawnsong**, priestess (invented) | Sunwell, 18496, 21648 | stock blood elf priest | purification | 5 |
| **N5** | **Keeper Remulos** | Moonglade, -13792, 11808 | stock Keeper of the Grove | purification | 5 |
| **N6** | **High Priestess Laurena** | Stormwind, 10048, -9984 | stock human priest | purification | 5 |
| **N7** | **Frankal Stonebridge and Rutgar Glyphshaper**, his old crew | camp in Silithus, -17600, -15132 | two stock dwarves, a tent | listen to the whispers | 5 |
| **N8** | **The Custodian**, a mechagnome | the tomb, 544, 23488 | stock clockwork goblin, grey | guards the door, counts the runes | 6 |
| **N9** | **League scouts**, one per obelisk | at the edge of each search circle, on a free anchor | stock rifleman without gun | show the way to an obelisk | 6 |
| **N10** | **workshop and dock masters** (13 and 11) | 10.5 and 11 | see 10.5 | service, one line on the first visit | 2, 7 |
| **N11** | **witnesses**, one per contract | where the contract begins | a villager who fits the region | open the scene, point to the goal | with each contract |
| **N12** | **Doctor Krastinov**, the Butcher | Scholomance, 14784, 7328, **owner: the Scourge player** | stock necromancer | enemy at first; after the raising he gives the Scourge orders | 5 |
| **N13** | **the voice of Mimiron** | no unit | -- | speaks from the obelisks, the tomb and the titan | 6 |
| **N14** | **the Whisper** | no unit | -- | the Old Gods in his head | 5 |

*Lore check:* N1, N2 and N3 stand in Ironforge in World of Warcraft, N5 and N6 where they stand here, N12 in
Scholomance. Frankal and Rutgar really wait in Silithus for Brann, who went into Ahn'Qiraj alone. All from memory,
please check the spelling once. None of these names exists in the map today.

### 17.3 How an NPC works as a trigger

One class `Npc` (place, model, owner, lines, `OnReach`, `OnTalk`) and one list. A single repeating check every 0.5 s
(`AiApi.Every`) compares the distance to Brann. No region and no own trigger per NPC.

| Moment | What happens |
|---|---|
| something new to tell | a "!" over the head (`TalkToMe`, the effect `Objective.cs` uses already), visible only for Brann |
| Brann comes within **300** | the line plays, `OnReach` runs. It fires again only after he was more than 600 away |
| Brann clicks him within 300 | the last line again, or the menu (purification, repair, hint) as a small dialog |
| the NPC is an objective | the quest gets the minimap symbol of 4.4; `OnReach` completes the step |
| Brann is undead | N1, N2, N3 and N9 send him away with one line; N4 to N6 refuse; N8 does his job |
| the town is hostile to him | N10 and N4 to N6 are "lying low": hidden, no service |
| a bot or nobody plays Brann | NPCs are **not created**. If the human leaves, they are removed before the slot is handed over |

**Which trigger hangs on whom.** This is the reason to have them: a scene starts because he walks up to somebody, not
because a clock runs out.

| NPC | Reached or used | Starts |
|---|---|---|
| N1 | from turn 0, again for each chapter | J1, then the chapters whose turn has come (13.6); the scene after picking a side |
| N2 | in the camp; later at Gadgetzan | end of J3; tier II and III gadgets; one free rebuild hint when the titan is a wreck |
| N3 | at Zul'Farrak; later in Dalaran | the mallet step of J5 and boss B4; one free hint per dig |
| N4, N5, N6 | menu "Purify" | the 15 s ritual (16.5) |
| N7 | when he is corrupted | shows him the present level of C'Thun and N'Zoth and how long the next vessel window is |
| N8 | with 0 to 6 obelisks read | says how many runes are dark; with the key and level 14 the **door opens** and boss B12 begins |
| N9 | menu, 30 gold | the search circle shrinks from 2,000 to 800 |
| N11 | on the way to a contract | the first step of the contract: spawns, markers and timers start **here**, so nothing runs before he has arrived |
| N12 | with the undead Brann | the four Scourge orders (16.2) |

**Technical limits:** collision size 16, so nobody gets stuck on them. No `SetUnitPathing(false)`: a comment in
`HideousAppendagesBuff` warns of a freeze. At most 20 NPCs at once: 9 fixed, up to 6 scouts, up to 2 witnesses, plus
the masters of the open workshops, which are not checked for story lines after the first visit.

### 17.4 The Journal (Page), and what Magellas says

| | Opening page | Magellas or the NPC (Say) | Last page |
|---|---|---|---|
| **J1** *A Map with Holes in It* | "Bought a map of the whole world for two silver. Now I know why. Half of it is holes. Well. Somebody has to fill them in, and I've got a pick." | **Magellas:** "The League has no gold, no army and one working ram, Brann. Try to bring back at least the ram." | "Under the dust in Loch Modan: a metal frame, sixteen fields, all empty. It hums when I hold it north. I do not think a dwarf made this." |
| **J2** *The Two Halves of the Staff* | "Two villages, two halves of one staff, and each swears the other one stole it. They are both right." | **Magellas:** "What is behind that door has been asleep since before there were dwarves. Knock politely." | "She was made to guard a map, and she guarded it well. I told her I was sorry. I think she understood that better than the shooting." |
| **J3** *The Tinker's Distress Call* | "The signal says: HELP. GNOMEREGAN. BRING CHEESE. I have been wrong about gnomes before, but not about cheese." | **Springspindle:** "You came! And only eleven days late! Mind the green puddle, it used to be a colleague." | "Springspindle talks all the way to Gadgetzan. He can fix anything. He broke most of it himself, so he knows where to start." |
| **J4** *Across the Great Sea* | "Three weeks on a ship to dig in hotter sand. The captain asked what I am looking for. I said I would know when I trip over it." | **Magellas:** "Kalimdor has older stones than we do. It also has bigger lizards." | "Same metal. Same hum. An ocean between them, and they were cut on the same bench. Who builds on both sides of a sea?" |
| **J5** *The Historian of Zul'Farrak* | "The trolls hold a scholar who told them their gong was upside down. He was right, which made it worse." | **Karnik:** "Do not touch the gong! ... You have brought the mallet. Of course you have brought the mallet." | "Karnik can read the frame. Not a map of the world, he says. A map of one grave." |
| **J6** *Beneath the Black Mountain* | "The Dark Iron have a hall where the statues breathe fire in time. I hummed along for an hour before I dared to move." | **Magellas:** "Your brother asks whether you eat enough. I told him you are studying local cooking." | "The statues are older than the dwarves who oil them. Everything is older than somebody." |
| **J7** *What Glows in the Deep* | "Down there it is dark, and something eats the light. So I will bring some. Nobody ever called me wise." | **Karnik:** "If you hear a bell, leave. If you hear three, do not bother with your luggage." | "It never hated me. It hated the lamp. I put it out when I left." |
| **J8** *A Key for a Keeper* | "Six stones, one picture. Every stone gives me a corner of it. Somewhere on that picture lies a key, and somebody took great care that I would have to walk." | see 17.5 | "It has one seat. It is my size. I do not believe in coincidence, and I do not believe Mimiron did either." |

If Brann is undead, the opening pages stay and the last pages change to the second handwriting (17.7).

### 17.5 Obelisks, key, tomb, titan

| Moment | Channel | Text |
|---|---|---|
| scout, first contact | Say | **Scout:** "It lights up at night, sir. The sheep will not go near it. Neither will I, but I can point." |
| obelisk 1 read | Say, Mimiron | "Hello? Is this thing -- ah. A visitor. Short. Excellent. You are looking at the first piece of my last map." |
| obelisk 2 | Say | "Do you know what the worst part of being murdered is? The paperwork. Piece two." |
| obelisk 3 | Say | "He called it an accident. I have caused many accidents. I know what they look like. This was not one." |
| obelisk 4 | Say | "My mechagnomes saved the mind. The body they buried. The machine they hid. One key, and they threw it far." |
| obelisk 5 | Say | "One stone left. You could guess from here, of course. I always did. Look where it got me." |
| obelisk 6 | Say | "There. An X. I wanted something cleverer, but they had only one chisel left." |
| dig, wrong place | Note | "Clay, roots, somebody's boot. No key. The frame needs time before it hums again (3 turns)." |
| dig, right place | Say, Mimiron | "Oh! You found it. Step back, please. I seem to remember leaving a guard." |
| key in hand | Page | "Smaller than I thought. Warm. It turns a little in my palm, always to the same side: north." |
| the Custodian, 0 to 5 obelisks | Say | **Custodian:** "Greetings. {n} of six runes are lit. This unit has waited nine thousand years and is not in a hurry. Are you?" |
| the Custodian, key but below level 14 | Say | "Key: valid. Bearer: not yet. The guardians within would break you. This unit would have to mop." |
| **the door opens** | **Story** | headline "The tomb in the Storm Peaks is open" -- "In the Storm Peaks a door opens that no hand has touched since the Keepers fell. Brann Bronzebeard goes in alone. What waits inside was built to end wars." |
| B12, part 1 | Say, Mimiron | "The console, quick! Hold the lever. I will do the talking. I always do the talking." |
| B12 won | Say, Mimiron | "Loken's lapdog is scrap. Now then. There is a seat, and a big red button. Please press the button." |
| **the titan wakes** | **Story** | headline "V0-L7R-0N walks" -- "The ground shakes from the Storm Peaks to the sea. V0-L7R-0N stands up, and a dwarf is laughing inside it." |
| first boarding | Say, Mimiron | "Seat: adjusted. Beard: secured. Weapons online. Try not to step on anything I would have liked." |
| Orbital Drop | Note, target team | "Look up. Then look for cover: V0-L7R-0N is landing." |
| the titan falls | **Story** | headline "V0-L7R-0N has fallen" -- "V0-L7R-0N is down at {place}. The dwarf crawled out. The wreck still hums." |
| wreck, Brann alone | Say, **Springspindle** if rescued, else Mimiron | "Good news: most of it is still there. Bad news: most of it is over there." |

### 17.6 Picking a side

| Moment | Channel | Text |
|---|---|---|
| he joins | **Story** | headline "Brann Bronzebeard stands with {faction}" -- "He worked for everybody, as long as they paid for the shovel. But he counted who asked first, and who said thank you. Brann Bronzebeard and V0-L7R-0N stand with {faction}." |
| the chosen player | Note | "He is yours: {n} finished contracts. The titan needs him inside. Keep the dwarf alive." |
| other clients | Note | "Brann has made up his mind, and it was not you." |
| Ironforge, if he now stands against it | Say to both | **Magellas:** "Magni closed the door to your room. He did not lock it. I thought you should know." |
| Brann | Page | "I told the League we take no sides. I meant it for a very long time." |
| the League on the scoreboard | -- | he stays "Explorers' League", alone in his team, with the line "sworn to {faction}" |

### 17.7 The Hunt

**Scourge**

| Moment | Channel | Text |
|---|---|---|
| kill 1 | Page | "They kept the hand. Got a claw for it now. Digs better, to be honest. I am not going to say that twice." |
| kill 2 | Page | "Lost the eye as well. The lens shows me things in green. Mostly it shows me that they are collecting." |
| kill 3, on the table | **Alarm**, all good players | "They are cutting him open! Brann Bronzebeard lies on the Butcher's table in Scholomance. 90 seconds." |
| Krastinov, at the start | Say | **Krastinov:** "Hold still, Master Bronzebeard. We have most of you already. This is only the tidying up." |
| rescued | Alarm, all good players | "The Butcher is dead. Brann walks out of Scholomance on his own legs. Both of them." |
| **raised** | **Story** | headline "Brann Bronzebeard serves the Lich King" -- "He has mapped half the world, and now somebody else holds the map. Brann Bronzebeard rises in Scholomance and does what he is told." |
| Magellas, undead Brann near him | Say | "No closer. ... You still have his coat on. Please. Not one step closer." |
| Krastinov, first order | Say | "The hands remember how to dig. The rest of you may complain as much as it likes." |

*Two handwritings:* every page after the raising has an order in the first line and his own words below it.

- SC-1: "Fill the wells with this. *Do not drink. If you can read this, do not drink.*"
- SC-2: "They still know your face. Go in. *Bar the gate, lad. Please be cleverer than me and bar the gate.*"
- SC-3: "Bring the cart back full. *I said their names, the ones I knew.*"
- SC-4: "Take the archive. *I put half of these books there myself. Take the wrong ones, Brann. Take the wrong ones.*"
- the tomb, undead: "Open the door for the king. *Mimiron, if you hear me, jam it.*" -- Mimiron: "I tried. It is a
  very good door."

**Legion**

| Moment | Channel | Text |
|---|---|---|
| Brann revives | Note | "You woke up without your hat. Somewhere, somebody is wearing it." |
| the Legion | Note | "A dreadlord wears the face of Brann Bronzebeard. For 4 turns no good unit will attack him." |
| unmasked | **Alarm**, all good players | "That was no dwarf! The Brann at {place} drops his face and spreads his wings." |
| Brann, after that | Page | "He told my jokes. They laughed. I am not sure which part upsets me more." |

**Fel Horde**

| Moment | Channel | Text |
|---|---|---|
| Brann revives | Note | "Something is missing: a level, and the last thing you learned." |
| the Fel Horde | Note | "His strength flows into your warlords: {xp} experience, shared by {n} heroes." |
| Brann, first time | Page | "I know that I knew how to do this. There is a warlock somewhere who now knows how to do this." |

**Old Gods.** Brann is told clearly. All other players see nothing.

| Moment | Channel | Text |
|---|---|---|
| infected, stage 1 | Say, the Whisper | "Little digger. You left the door open behind you." |
| at the same time | quest **"Black Water"** (Page) | "I dream of black water, and it dreams back. Whatever work I finish now, something below finishes a little of its own. **Stage 1 of 3.** No potion and no priest on the road can wash this out. The Sunwell can, or Moonglade, or the cathedral in Stormwind." |
| stage 2 / stage 3 | Say, the Whisper | "You signed the contract. We both did." / "We like {client}. You walk there so often. Walk there again." |
| a contract is completed while corrupted | Note, Brann | "The work is done. Behind your eyes, something is pleased." |
| the Old Gods team | Note | "The dwarf finished his work for {client}. C'Thun and N'Zoth grow. You see through his eyes for {n} seconds." |
| Frankal and Rutgar | Say | **Rutgar:** "We put an ear to the ground every night, boss. The big one says your name now. It says it right, too. Even Frankal can't." |
| C'Thun or N'Zoth reaches level 25 | Alarm, all good players | "The ground hums at night. Whatever sleeps under the sand sleeps badly." (does not name Brann) |
| purified | Say, N4 / N5 / N6 | **Caelwyn:** "The light does not take it away. It only shows it the door." · **Remulos:** "Sleep. It will be loud, and then it will be quiet." · **Laurena:** "Do not look at the floor until I say so." |
| purified | Page, quest completed | "Slept nine hours. Dreamed of cheese. Never been so happy about cheese." |

**Illidan**

| Moment | Channel | Text |
|---|---|---|
| he takes the item | Say | **Illidan:** "You dig things up and carry them about. I use them." |
| Brann revives | Note | "Illidan kept your {item}. Every turn he drinks a fifth of it. 5 turns, then nothing is left to take back." |
| Illidan's player | Note | "{item}: 1 of 5 parts absorbed." (each turn) |
| Illidan falls in time | Alarm, all good players | "Illidan is down, and something rolls out of his hand: {item}. Brann has it back." |
| all absorbed | Page | "The {item} is an ordinary piece of iron now. He sent it back. With a note. I am not going to write down what was in the note." |

### 17.8 Contracts: who opens the scene, and what they say

The **witness** (N11) stands at the first place of the contract. His line opens the scene. The last column is the
client's message on success. Failure has one line for all: "Brann comes back empty-handed. Half the fee is yours
again." Texts are chosen by contract, names of places by region.

| | Witness | He says | The client reads on success |
|---|---|---|---|
| TH-1 Reclaim the Banner | an old militiaman | "They sleep, they eat, they blow a horn. Take away two of three and it is just a hill with men on it." | "The hill is only a hill again. Your banner fits on it." |
| TH-2 Cut the Supply Line | a carter without a cart | "A wagon every minute, regular as rain. Even bread needs a road." | "Three wagons burn. An army that cannot eat walks slower." |
| TH-3 Hold the Gate | a young mason | "Three stones, sir. My father set them. He said they hold as long as somebody cares." | "The stones burned long enough. The gate still stands." |
| TH-4 Save the Archives | a librarian in a torn coat | "They burned the shelves. They did not find the boxes, because I did not tell them. I did not enjoy not telling them." | "What you knew is still yours. He carried it out under his coat." |
| DW-1 The Foundation Dig | a League digger | "Trolls to the left, swamp to the right, history in the middle. Boots off, please, that is a floor." | "First find of the season. Magellas cried a little. He says it was dust." |
| DW-2 The Kalimdor Expedition | a sunburnt porter | "Two digs, one continent, no shade. Whoever planned this lives in a mountain." | "Two crates from Kalimdor. One hums. We put it in the back." |
| DW-3 Secrets of Uldum | a goblin pilot | "I drop you, I leave. If the sun moves in there, it is not the sun." | "He came back from Uldum with sand in everything and a legend in a sack." |
| DW-4 The Staff of Prehistoria | two quarrelling villagers | "It is our half." "It is OUR half." | "Two halves, one door, one very old guard. The machines behind her are yours." |
| DW-5 Thermaplugg's Reckoning | a gnome with a gas mask | "He used to be our king. Then he used to be our problem. He is good at 'used to be'." | "Gnomeregan is quiet. The ticking has stopped. They miss it, a little." |
| DW-6 Ore Survey | a prospector with a dog | "The dog finds the ore. I find the dog. You find me. It is a system." | "Good stone, close to the road. The masons are already singing." |
| EV-1 The Cauldron Ledger | a gravedigger from Tirisfal | "People here buy grain and stop talking. I write down who. Nobody asked me until now." | "The ledger names wells, dates and names. For some places it came in time." |
| EV-2 Khadgar's Last Seal | an apprentice of Medivh's tower | "The seal is not broken. It is tired. You can lend it a little." | "The stones hold. Not for ever. For exactly as long as he said." |
| EV-3 Hydraxian Waters | a water spirit | "FIRE COMES. CARRY US. DO NOT SPILL US." | "The runes are cold. What marches will march a little smaller." |
| EV-4 The King's Coin | the mule driver | "Five mules, a king's ransom and two guards. One of the guards is a mule." | "Every purse arrived. The bandits are still looking at an empty road." |
| EV-5 Razorfen Quarantine | a Tauren herbalist | "The boars do not run from the fire. That is how you know they are already dead." | "The sick mothers are burned. Fewer will come, and later." |
| EV-6 The Titans Must Stand | a half-buried construct | "Function: stand. Status: standing. Request: please." | "The old guards stand straighter. They looked at the sand, and then at us." |
| EV-7 Heart of the Volcano | a goblin geologist | "She breathes in, she breathes out. You can teach her to hold it. Or to cough." | "The mountain does what you asked. It does it to everybody." |
| EV-8 Cave-In | a nervous sapper | "Light it, walk away, do not look brave. The brave ones are in the wall." | "The tunnel is shut. You can hear them scratching. Far away." |
| IN-1 The Bloodsail Landing | a fisherman | "Three lamps on the beach, and none of them mine." | "The red sails turn away. The lamps are his now." |
| IN-2 The Syndicate Uprising | a farmer's wife | "They ask politely for half. Next week they ask politely for the other half." | "Four lords without land, and now without a barn." |
| IN-3 The Thing from Raven Hill | a hermit, too friendly | "Just a few ingredients. Harmless! Nobody ever asks what the needle is for." | "It has come apart. Duskwood is burying it in several places." |
| IN-4 The Dragonflayer Raids | a tuskarr elder | "The horn is older than the men who blow it. Break the horn." | "No horn, no fleet. The fjord hears only gulls." |
| IN-5 Elemental Breach | a shaman of the Earthen Ring | "The world has a wound here. Do not fight it. Close it." | "The breach is shut. The ground remembers how to be ground." |
| IN-6 Tides of Azshara | a shipwrecked sailor | "The tide came in at noon and did not go out. Then it had arms." | "The idol is broken. The sea goes home, twice a day, as it should." |
| IN-7 The Leper Revolt | a gnome behind a door | "Do not open the valve! Not that valve! ... That valve!" | "The gas is gone. So are most of the valves." |
| IN-8 The Amani War Drums | a Farstrider scout | "You hear four. When you hear one, run. When you hear none, you did well." | "The woods are quiet. Even the birds seem surprised." |
| IN-9 The Magnataur Stampede | a trapper on a tree | "Look at the tracks. The deep ones are not the big ones. The deep ones are the angry ones." | "They ran past. The tundra shook, the tents did not." |
| IN-10 The Atal'ai Awakening | a Draenei exile | "Six stones, one order. The wrong order also works, but for them." | "The god stays asleep. His priests are not so lucky." |
| IN-11 The Haunting of Eldre'Thalas | an elf who whispers | "You cannot see them. Bring light. And if the grass bends towards you, do not ask what for." | "They wanted somebody to light the lamps. That was all, for ten thousand years." |
| OP-1 Dig for Knowledge | a clerk with a list | "Item one: something old. Item two: a receipt." | "Something old, as ordered. The receipt is in troll." |
| OP-2 The Missing Patrol | a wounded scout | "Eight of us. They count them every hour. So they need them alive. Hurry before they stop counting." | "Eight went missing. Eight are back. One has a new hat." |
| OP-3 The Cartographer's Fee | a surveyor | "Four poles. If one is crooked, the whole kingdom is crooked." | "The land lies open before you, for a little while." |
| OP-4 Lame the Beast | a hunter with one arm | "Do not kill them all. Kill the one they look at." | "The pack has no head any more. The rest is your work." |
| OP-5 A Letter Across the Span | a border guard | "I see nothing. My colleague over there also sees nothing. We have not spoken for years." | "The letter arrived. The answer is longer than the question." |
| OP-6 The Relief Drop | a quartermaster | "Flour, bandages, candles. The candles first. People forgive hunger, not the dark." | "They saw the light and knew it was from you." |
| OP-7 Behind Enemy Lines | a spy who is packing | "The table with the flags. Look, remember, leave. I only managed two of those." | "He drew it from memory. The coffee stain is part of the plan." |
| RA-1 Ragnaros | a druid of the Flame's watch | "When he raises the hammer, he does not look down. That is where you are." | "The Firelord stumbled, and you were there." |
| RA-2 The Tomb of Sargeras | an old warden | "The runes only talk to light. The guards only talk to their feet, if you are quiet." | "The gate let you in without a word." |
| RA-3 Yogg-Saron | a keeper's echo | "He will tell you the truth. Do not listen. Stand in the light and think of something dull." | "Nobody in the light went mad. Brann told them about roof tiles." |
| RA-4 Dragons of Nightmare | a dryad | "She is not evil. She is asleep, and it is a bad dream. Close it." | "The dream is shut. The dragon is only a dragon now." |
| RA-5 The Broodmother of Stonetalon | a wind rider | "Mother is loud. The eggs are the problem." | "No more eggs. No more singing. Mostly the singing." |
| RA-6 Dimensius | an ethereal in torn wrappings | "He ate our world and was still hungry. Carry the lamp. Do not let it out." | "He learned that light has an aftertaste." |
| *Odd Jobs* | a royal surveyor | "Boundary stones. Four of them. No, there is no treasure under them. People always ask." | -- |

### 17.9 Insurgencies, bosses, Nazjatar

**Omens (Alarm, good players of the region):**

| | Omen | When it marches or breaks out |
|---|---|---|
| IN-1 | "Red sails off Stranglethorn. They do not fish." | "Boats on the beach! The Bloodsail are landing." |
| IN-2 | "Barns in Hillsbrad are locked at noon. Somebody is counting swords." | "The Syndicate comes out of the barns and wants Alterac back." |
| IN-3 | "Strange lights over Raven Hill. The hermit is buying thread." | "It walks. It is made of neighbours. It is coming to Darkshire." |
| IN-4 | "A horn over the fjord. Nobody has blown that horn for an age." | "Longboats in the Howling Fjord. The Dragonflayer are few, and that is no comfort." |
| IN-5 | "The {element} in {place} does not behave." | "A breach tears open in {place}, and it grows." |
| IN-6 | "Low tide lasts too long on three coasts." | "The sea stands up. Naga on three beaches at once." |
| IN-7 | "Something ticks in Gnomeregan that should not tick." | "Green gas rolls out of Gnomeregan. The ticking has legs." |
| IN-8 | "Drums in Zul'Aman, one more each night." | "The drums have stopped. That is worse. The Amani are on the road." |
| IN-9 | "The snow in the Borean Tundra jumps." | "Stampede! Nothing between the hills and the sea stays standing." |
| IN-10 | "The serpent statues in the swamp are clean. Who cleans them?" | "The Atal'ai open the temple and call a name nobody should call." |
| IN-11 | "Patrols vanish at Dire Maul. **You cannot see them. Bring light.**" | "Doors open in Dire Maul, and nobody goes through them." |

**Boss lines.** One when he wakes, one when the bar breaks for the first time (so it is also the tutorial), one when
he falls. Alarm for the arena, everybody inside 1,600 reads them.

| Boss | Wakes | Bar broken | Falls |
|---|---|---|---|
| B1 Ironaya | "None may touch the chamber of the makers." | "Lens ... misaligned." *(Shoot the lens!)* | "Watch ... ends. Who ... watches ... now?" |
| B2 Stitches | "Stitches wants to meet everybody." | "Stitches dropped it!" | "Stitches ... come loose ..." |
| B3 Thermaplugg | "Out! Out of my city! It is only slightly poisonous!" | "That was load-bearing steam!" | "I still had ... six more ... plans ..." |
| B4 Gahz'rilla | (the gong, then a roar) | (the ice cracks) | (the water closes) |
| B5 Firallon | "Raise the flag! Let the ship do the arguing!" | "Who shot my flag?" | "Tell them ... it was ... a bigger ... crew ..." |
| B6 Ingvar | "I will drink from that round little skull!" | "You break the song, dwarf?" | "Not ... again ..." |
| B7 Atal'alarion | "Six were touched. One must be fed." | "The stone ... turns away ..." | "The serpent ... was ... never ... hungry." |
| B8 Elemental Lord | "This land was ours before it had a name." | "Smaller. You make us ... smaller." | "We go back. We do not go far." |
| B9 Magmus | "The hall keeps time. You are late." | "You lose me the beat!" | "The hall ... is ... silent." |
| B10 Anhuur | "The sun judges. I only turn it." | "Two levers. One dwarf. Unfair." | "The scale ... tips." |
| B11 Sivara / Behemoth | "Blue or green, land-walker. Choose quickly." / (the light goes out) | "My tide!" / (it turns away from the lamp) | "The Queen ... has other ... hands." / (the jellyfish light up, all of them) |
| B12 Sjonnir | "The console is not for flesh!" | "The forge! Not the forge!" | "Loken ... said ... nobody ... would come." |

**The bells of Nazjatar**

| Bell | Channel | Text |
|---|---|---|
| 1 | Say, Karnik | "That was one. She has heard one before. Go on, but go softly." |
| 2 | Say, Karnik | "Two. She is sitting up. Brann, I have your luggage." |
| **3** | **Story** | headline "Azshara is awake" -- "Three bells ring under the sea, and a queen opens her eyes. Every coast of Azeroth will hear from her. A dwarf in a diving bell says it was the door." |
| the gate is closed | **Story** | headline "The tide gate is shut" -- "The landings stop. Under the sea somebody is very angry, and she has a good memory." |

### 17.10 Announcements: who hears what

Only what changes the game **for everybody** becomes a Story line. Everything else stays with those it concerns.

| Event | Who | Channel | Chronicle | Ping |
|---|---|---|---|---|
| Brann takes / finishes a contract | the client | Note | -- | -- |
| the first contract of the game is posted | all good players | Story, once: "The Explorers' League takes contracts at the Hourglass of Fate." | yes | -- |
| first mark of a Regional Contract | the named aggressor | Alarm | -- | yes |
| an event contract succeeds | client, owner of the event | Note | -- | -- |
| an insurgency: omen / breaks out | good players of the region | Alarm | -- | area / place |
| an insurgency boss falls | the same | Alarm | yes | -- |
| an obelisk is read | everybody **sees the beam** for 10 s; hunters | Alarm for hunters only | -- | hunters |
| a wrong dig, the key is found | Brann | Note, Say | -- | -- |
| the tomb opens | everybody | **Story** | yes | yes |
| the titan wakes / he picks a side / falls | everybody | **Story** (waking and side in one queue, 6 s apart) | yes | yes |
| body on the Butcher's table | all good players | Alarm | -- | yes |
| rescued | all good players | Alarm | yes | -- |
| raised as undead | everybody | **Story** | yes | -- |
| the impostor walks | Legion, a vague Note for Brann | Note | -- | -- |
| the impostor is unmasked | all good players | Alarm | yes | yes |
| level stolen | Brann, Fel Horde | Note | -- | -- |
| corruption, vessel, purification | Brann, Old Gods team | Note, Say | **never** (it is secret) | -- |
| an item is stolen / comes back | Brann, Illidan / also good players | Note / Alarm | -- / yes | -- |
| third bell, gate closed | everybody | **Story** | yes | yes |

**Against spam**

- At most **one** Brann Story per turn. A second one waits, a third only goes to the chronicle. In a normal game that
  makes about 4 to 8 Story lines in 60 minutes.
- An Alarm of the same kind at most every 60 s per player.
- During the big moments of others (Plague, Dark Portal, Fireland Invasion, Avatar of Sargeras) no Brann Story for 20
  s after theirs.
- `-questtext off` shortens Story lines to the headline, as everywhere.
- The line of a first meeting plays once per game. NPCs do not repeat themselves unasked.

### 17.11 Code and data

| Piece | Content |
|---|---|
| `Content/brann_lines.tsv` | one line per text: key, speaker, channel, audience, English text |
| `adventurer.py` | writes `Story/Lines*.g.cs`, split into several classes (Lua limits), and reports texts that are too long or miss a placeholder |
| `Story/TextLine` | caption without sound for the dialogue queue |
| `Story/Npc`, `Story/Cast` | 17.3; the list of N1 to N12 with the step from which each exists |
| `Story/Tell` | the only way to a player: `Tell.Say`, `Tell.Note`, `Tell.Alarm`, `Tell.Story`. It checks the audience, the 60 s rule and the limit per turn, and calls `Announcer` |

- All texts go through `Loc.Get`, so the Chinese version can follow. Placeholders only through `Loc.Format`.
- `-testkit story <key>` plays one line, `-testkit story all` runs through a chapter. That is also the proofreading.
- A line may depend on the local player only for **showing** it. What an NPC triggers always runs for everybody.

---

# Part III: Data

## Appendix A -- the regions

All 207 CPs of the map, each in exactly one row (checked by script). The border between North and South Alliance is
the Thandol Span: Dun Modr belongs to the south, Stromgarde to the north. The border between North and South Kalimdor
runs south of Ashenvale and Azshara. In code this is one table, `CP id -> region`, so moving a CP is one line.

| | Region | CPs | Gold | Control points |
|---|---|---|---|---|
| R1 | North Kalimdor | 17 | 205 | Nordrassil, Northern Ashenvale, Astranaar, Azshara Coast, Stonetalon Peak, Winterspring, Moonglade, Darkshore, Windshear Crossing, Grove of the Ancients, Felwood, Southern Ashenvale, Auberdine, Eldarath, Ascendant's Rise, Shrine to Malorne, Sulfuron Spire |
| R2 | South Kalimdor | 29 | 410 | Northern Barrens, Desolace, Tanaris, Stonemaul, Un'Goro Crater, Thousand Needles, Feralas, Southern Barrens, Ruins of Ahn'Qiraj, Echo Isles, Thunderbluff, Durotar, Silithus, Gadgetzan, Feathermoon, Dire Maul, Orgrimmar Outskirts, Zul'Farrak, Mulgore, Ratchet, Dustwallow Marsh, Uldum, Lost City of the Tol'vir, Shimmering Flats, Theramore Isle, Spinebark Grove, Throne of the Four Winds, The Vortex Pinnacle, Spitescale Cove |
| R3 | North Alliance | 30 | 550 | Quel'Danas, Silvermoon, Eversong Woods, Tranquillien, Zul'Aman, Stratholme, Hearthglen, Havenshire, Corin's Crossing, Andorhal, Caer Darrow, Tyr's Hand, Brill, Tirisfal Glades, Lordaeron City, Silverpine Forest, Dalaran, Alterac Mountains, Strahnbrad, Durnholde, Southshore, Hinterlands, Jintha'Alor, Arathi Highlands, Stromgarde, Keel Harbor, Gilneas City, Tempest Reach, Duskhaven, Blackwald |
| R4 | South Alliance | 31 | 460 | Dun Modr, Wetlands, Menethil Harbour, Ironforge, Gnomeregan, Loch Modan, Dun Morogh, Northern Highlands, Dragonmaw Port, Grim Batol, Southern Highlands, Highbank, Searing Gorge, Northern Badlands, Fuselight, Blackrock Depths, Burning Steppes, Redridge Mountains, Stormwind City, Elwynn Forest, Westfall, Duskwood, Deadwind Pass, Swamp of Sorrows, Nethergarde Keep, Blasted Lands, Western Stranglethorn, Zul'Gurub, Stranglethorn, Booty Bay, Jaguero Isle |
| R5 | The Islands | 24 | 300 | Stormsong Valley, Boralus, Drustvar, Tiragarde Sound, Balor, Kezan, Nazmir, Zuldazar, Tel'Abim, Azsuna, Val'sharah, Stormheim, Suramar, Tomb of Sargeras, Maelstrom, The Abyss, Zin-Azshari, Tol Barad, Teldrassil, Azuremyst Isle, Silvermyst Island, Alcaz Isle, Ranazjar Isle, Isle of Dread |
| R6 | Northrend | 16 | 280 | Icecrown Citadel, Icecrown Glacier, Mord'rethar, Sholazar Basin, Crystalsong Forest, En'Kilah, The Nexus, Dragonblight, Borean Tundra, Storm Peaks, Zul'Drak, Drak'Tharon Keep, Grizzly Hills, Venture Bay, Howling Fjords, Scarlet Harbour |
| R7 | Nerubian Kingdom and tunnels | 6 | 95 | Azjol-Nerub, The Gilded Gate, The Brood Pit, Hadronox's Lair, Ruins of Azj'Aqir, Kith'ix's Delve |
| R8 | Outland | 16 | 255 | Hellfire Peninsula, Nagrand, Shattrath City, Halaar, Kil'sorrow Fortress, Farahlon, Area 52, Netherstorm, Blade's Edge Mountains, Terokkar Forest, Black Temple, Shadowmoon Valley, West-Zangarmarsh, East-Zangarmarsh, Warden's Cage, Altar of Shatar |
| | **Own zones** (no Regional Contracts) | | | |
| Z1 | Argus | 5 | 75 | Eredath, Antoran Wastes, Krokuun, Nath'raxas Hold, Legion Stronghold |
| Z2 | Deepholm | 4 | 65 | Lorthuna's Gate, Masters' Gate, Therazane's Throne, Deepholm Core |
| Z3 | Ahn'Qiraj | 4 | 95 | Temple of Ahn'Qiraj, Tunnels of Ahn'Qiraj, Hive'Regal, Hive'Zora |
| Z4 | Ny'alotha | 5 | 105 | Ny'alotha, the Waking City, Maw of Gor'ma, Twilight Landing, Vault of Y'Shaarj, Twilight Base Camp |
| Z5 | Void dungeons and inner places | 16 | 255 | Undercity, Eternal Palace, Heart of Azeroth, Lightless Cavern, Gishan Cavern, Dark Iron Treasury, Siege Foundry, Throne Room, The Deadmines, Goblin Foundry, Ironclad Cove, Cavern of Mists, Crag of the Everliving, Naralex's Sanctum, Timbermaw Hold, Exodar Regalis |
| -- | Trading Posts | 4 | -- | four posts at sea, not counted |

Things to know:

- **Nerubian Kingdom:** nobody good starts there, so Regional Contracts will be rare. It matters for the obelisk and
  for digs.
- **Outland:** the same. If the Alliance gets a foothold (Honor Hold), it can post contracts there.
- **Tol Barad, Teldrassil and the Azuremyst isles** count as islands, although their owners live elsewhere. The seat
  rule (Distress) does not depend on the region, so Sentinels and Druids lose nothing.

---

## Appendix B -- dig-site anchors

Generated offline from the repo with these conditions for every point: a square of +-96 is walkable, no doodad within
128, no preplaced unit or structure within 350 (300 for Zul'Farrak, Stonetalon and Zul'Gurub), at least 520 apart, and
**reachable on foot** from the CP next to it over 700 to 3,600 units. `[check]` once in the editor: cliffs and runtime
buildings are not part of the data.

| Dig site | Anchors (x, y) |
|---|---|
| Badlands | (15936, -9408) (16576, -8192) (17344, -10304) (14848, -9088) (17536, -8960) (16640, -6976) |
| Loch Modan | (14656, -7424) (16192, -6720) (15296, -6784) (15168, -3584) (14080, -6336) (13440, -6720) |
| Searing Gorge | (15744, -8576) (14976, -9600) (15744, -9472) (14976, -6976) (14336, -7680) (12480, -9216) |
| Wetlands | (14272, -1536) (15488, -2624) (13120, -2112) (14656, -2112) (13696, -960) (14528, -3392) |
| Arathi | (16640, 1920) (17408, 1600) (14848, 1856) (15936, 768) (18240, 1792) (15808, -448) |
| Alterac | (11840, 4800) (12864, 6720) (12544, 5824) (11904, 7616) (12416, 5184) (11712, 4160) |
| Plaguelands | (12352, 9536) (11968, 7936) (12736, 10432) (12736, 7040) (12800, 8896) (13120, 7808) |
| Twilight Highlands | (21056, -2304) (19712, -2496) (19328, -3520) (19264, -1856) (19136, -2880) (19904, -1024) |
| Westfall | (8384, -15168) (8640, -16640) (8320, -15872) (6976, -17344) (7872, -16640) (6720, -15872) |
| Duskwood | (14080, -16064) (10304, -16512) (11584, -14656) (12800, -14656) (10816, -17088) (13696, -16832) |
| Swamp of Sorrows | (16576, -14720) (16896, -15424) (19136, -15040) (17216, -16704) (16192, -15616) (16896, -14144) |
| Zul'Gurub | (10944, -18688) (11648, -19072) (12864, -17728) (14208, -18880) (12480, -18432) (13504, -19008) |
| Stranglethorn | (10176, -21376) (10496, -20096) (13056, -22720) (11840, -20224) (11328, -19648) (11136, -22208) |
| Howling Fjord | (7296, 15040) (5632, 13440) (5760, 16320) (5504, 14528) (6912, 16000) (4864, 14784) |
| Grizzly Hills | (5632, 19136) (4928, 19200) (6848, 18944) (6336, 19648) (7424, 17920) (7488, 18624) |
| Storm Peaks | (2560, 23680) (1792, 23680) (4288, 22720) (1664, 22784) (3072, 22592) (3520, 23552) |
| Dragonblight | (-1408, 18048) (-448, 16192) (-1920, 16192) (-576, 18688) (-512, 19520) (128, 18112) |
| Borean Tundra | (-7296, 15168) (-7488, 16704) (-8192, 16512) (-7040, 16000) (-8896, 16704) (-6464, 15616) |
| Suramar | (-448, 5504) (960, 4992) (-320, 8000) (768, 6784) (-960, 6400) (-1472, 6912) |
| Azsuna | (-384, 5568) (-2560, 6272) (-2432, 7360) (-960, 6272) (-1472, 5376) (-2880, 4096) |
| Eldarath | (-8256, 4288) (-7552, 1728) (-9408, 2880) (-8064, 2496) (-7872, 3584) (-8640, 2112) |
| Winterspring | (-10880, 6464) (-8192, 7360) (-9344, 6592) (-9280, 7488) (-9856, 5760) (-10112, 6720) |
| Darkshore | (-16448, 7104) (-17536, 5184) (-18048, 7104) (-16576, 6080) (-17472, 4352) (-18496, 8128) |
| Stonetalon | (-17408, 448) (-17728, -1088) (-18240, 128) (-17344, -704) (-17856, 960) (-18432, -768) |
| Desolace | (-19840, -4608) (-18368, -4032) (-18944, -2880) (-19584, -3456) (-19456, -5312) (-18240, -2496) |
| Barrens | (-10816, -4928) (-13312, -3328) (-13248, -6400) (-11776, -5056) (-11968, -3264) (-13440, -5696) |
| Dire Maul | (-15296, -9216) (-18432, -8832) (-16576, -9664) (-17664, -9984) (-17664, -9280) (-16064, -10112) |
| Zul'Farrak | (-10368, -14592) (-10240, -13440) (-9728, -14080) (-11392, -15360) (-9152, -14080) (-11072, -14592) |
| Tanaris | (-9920, -14208) (-10240, -15808) (-9728, -15104) (-9088, -14592) (-11456, -15360) (-12544, -15168) |
| Uldum | (-13248, -18432) (-14784, -18496) (-14464, -19648) (-13440, -16576) (-14016, -16000) (-14272, -17024) |
| Silithus | (-15488, -13440) (-17728, -14720) (-15936, -14528) (-16128, -12672) (-17920, -15424) (-18624, -13824) |

Suramar and Azsuna overlap a little. When both are in one hunt, keep 1,500 between the two finds.

The same 186 points are the possible places of the one key (13.3), except Uldum while the Veil stands.

---

## Appendix C -- workshops, docks, obelisks, arenas

**Workshops** (table in 10.5) and docks: a square of +-128 is walkable, no doodad within 150, no preplaced unit within
260.

**Obelisks** (table in 13.2): a square of +-96 is walkable, no doodad within 128, no preplaced unit within 300. Both
places in the Nerubian Kingdom are connected with each other on foot, and the Icecrown door is open from the start.

**Places of purification and Scholomance** (16.2, 16.5): a square of +-96 is walkable, no doodad within 120, no unit
within 220.

**People** (17.2): a square of +-48 is walkable, no doodad within 90, no preplaced unit within 150, 110 between two
NPCs, 96 or more from the point where Brann stands.
The Black Temple point (16.6) is 300 away from its CP.

**Boss arenas** (centre, half size of the largest walkable square in the pathing data; doodads not checked):

| Boss | Centre | Half size | | Boss | Centre | Half size |
|---|---|---|---|---|---|---|
| B1 Ironaya | 18044, -11204 | 388 | | B8 fire | -14212, -14148 | 260 |
| B3 Thermaplugg | 7996, -5572 | 324 | | B8 frost | -9668, 5948 | 324 |
| B4 Gahz'rilla | -9732, -14084 | 644 | | B8 earth | -8452, 3900 | 324 |
| B5 Firallon | 10812, -20484 | 452 | | B8 air | -18052, -15620 | 516 |
| B6 Ingvar | 6012, 16316 | 324 | | B9 Magmus | -17828, 22330 | 900 |
| B7 Atal'alarion | 16508, -16068 | 580 | | B10 Anhuur | -15236, -19332 | 516 |
| B11 Behemoth | 15672, -28364 | 808 | | B12, the tomb | 128, 23424 | 380 |

Arenas with a half size below 400 need a shorter beam (450 to 500) or a few removed doodads. Players should not be
able to build in an arena: `ShipyardBanZones` shows how a building ban per area works here.

---

## Appendix D -- sources

**Repo (0.88.3, checked again at `1c2d5220`):** `AGENTS.md`, `docs/FEATURES.md`, `docs/DESIGN.md`, `docs/LESSONS.md`,
`docs/TODO.md`, `docs/MODEL_IMPORT.md`, the quest and event classes named above, `Ai/ROUTES.md` for distances, the
JSON in `mapdata/WarcraftLegacies` for coordinates, prices and life.

**Patch 3.0:**
- Equipment, bag and talents, limits and bugs: <https://www.hiveworkshop.com/threads/reforged-3-0-new-equipment-stats-and-talent-system.374193/> (pages 1 and 2)
- Constants and natives: <https://www.hiveworkshop.com/threads/warcraft-3-reforged-forsaken-kingdom-expansion-and-major-updates.374111/> (a community diff, not an official list)
- Abilities and items of the campaign: <https://us.forums.blizzard.com/en/warcraft3/t/forsaken-kingdom-campaign-ability-and-talent-guide/38851>
- Patch 3.0.1, the `Blz` prefix: <https://liquipedia.net/warcraft/Patch_3.0.1>, <https://warcraft.wiki.gg/wiki/Warcraft_III/Patch_3.0.1>

**Model:** <https://www.hiveworkshop.com/threads/brann-bronzebeard.350035/>

**Attacking while invisible (`Agho`, `Apiv`):** <https://www.hiveworkshop.com/threads/sc-style-cloaking-where-to-start.98404>,
<https://www.hiveworkshop.com/threads/permanently-invisible-buildings.259944>

**Lore and design references:**
- Brann: <https://warcraft.wiki.gg/wiki/Brann_Bronzebeard> · Tribunal of Ages: <https://warcraft.wiki.gg/wiki/Bronzebeard_escort>
- Archaeology survey: <https://warcraft.wiki.gg/wiki/Dig_site> · Obelisk and puzzle map: <https://heroes.v.thelazy.net/index.php/Puzzle>
- Defiance bar: <https://snowcrows.com/guides/new-player-guides/combat/defiance-and-cc-guide> · Dark Events: <https://www.gamepressure.com/xcom2/dark-events-game-mechanics/z78546>
- StarCraft II "Supreme": <https://www.gamepressure.com/starcraftiiheartoftheswarm/supreme/zf4bb7>

The dungeon lore of the bosses (Uldaman, Zul'Farrak, Sunken Temple, Gnomeregan, Blackrock Depths, Utgarde Keep, Halls
of Origination, The Eternal Palace), the lore behind the trophies and the names of the smiths are from memory. Check
the spelling before you put them in the game.
