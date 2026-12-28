# PLAN 0.89.0 -- Brann and the 3.0 inventory, three stops (TEMPORARY FILE)

> **This file is temporary. It is a work order, not documentation.** It exists because the job is too big for
> `docs/TODO.md`. The last work package of stop 3 deletes it, together with `docs/BRANN_PLAN.md`. Whatever is still
> open then moves to `docs/TODO.md`; whatever is a lasting fact moves to `docs/DESIGN.md`, `docs/FEATURES.md` or
> `docs/LESSONS.md` (section 9). Never link to this file from code, the changelog or another lasting document.

Written on 2026-12-28 for the state "0.88.3 with the food, Demon Gate and Outland changes". Reader: the Claude Opus
that does the work **with shell access**. The maintainer applies patches, commits, builds and plays.

Marks: *decided* = the maintainer said so. *default* = take this unless the shell shows something better. **[check]**
= look it up first. "B 13.8" = section 13.8 of `docs/BRANN_PLAN.md`.

**Not part of this plan** (*decided*): new factions from the 24p map, new fallback pairings, and most of the slot pool.
They are in `docs/TODO.md`, "The faction rework". **One small piece of the pool is part of it** (*decided*
2026-12-28): the naga of Nazjatar as a real bot faction for some turns (5.5 and 7.4).

---

## 1. Before you start

### 1.1 What is decided

- Two changes together: the 3.0 hero inventory, and Brann. **At most 3 commits, one minor version: 0.88.3 -> 0.89.0.**
- No time for playtests in between. Section 1.4 says what replaces them.
- **Brann is a faction with his own slot, P18.** He has priority over every other use of a free slot. He IS the
  Explorers' League: the older idea of a heroes-only fallback for Ironforge is dropped.
- **Brann gets the equipment inventory** (section 3).
- Everything else may be changed if it does not fit. Contradictions are decided by you, in the shell (section 4).

### 1.2 Files you need

`docs/BRANN_PLAN.md` (about 3,300 lines) is the specification. This file only says when each part comes and what has
changed since it was written. **If it is missing, stop and ask for it. Never rebuild it from memory.**

### 1.3 What a stop is

1. Finish the work packages of the stop, run all checks, fill in the decision log (section 10).
2. Hand over the way `AGENTS.md` says for your environment: one `git apply` patch, or local commits in the sbx
   sandbox.
3. **End your turn**: the commit message from this plan, at most 10 lines about what changed, and what you could not
   verify.
4. The maintainer commits and says "go on". Fetch first.

One stop = one commit. If a stop does not fit, cut (section 7); do not add a fourth. The bump to `0.89.0`
(`AiSetup.Build`, `appsettings.json`) is part of stop 1; stops 2 and 3 extend the same `CHANGELOG.md` entry. The tag
comes after stop 3.

### 1.4 What replaces the playtest

Each stop must leave a map that is **not worse than before**, even if a new part does not work.

| Rule | How |
|---|---|
| **Evidence, in this order** | (E1) `compile_check.sh`; dotnet 10 is in Ubuntu's packages (`dotnet-sdk-10.0`). (E2) all checks of `AGENTS.md`. (E3) a Lua build with `startup_check.lua`, `lua_check.py`, `delegate_check.py`, where NuGet is reachable. (E4) state machines run against fake natives: a small C# project that includes the real class files and stubs the natives they call. (E5) the game, later |
| **Say what you have** | in the changelog, a new feature ends with "not seen in game" unless it reached E5 |
| **Switches** | one small class, *default* `ShatteredLegacies/Rules/Features.cs`: `Brann`, `BrannHunt`, `BrannEndGame`, `BrannMapWindow`, `NazjatarBot`. Off = the map behaves as before this version |
| **Plan B first** | where the engine's behaviour is unknown, build what the map already does; the nicer variant goes behind a switch (section 8) |
| **Crashes come first** | a hero skill with a wrong field can freeze the game (`LESSONS.md`, "Engine freezes"): `check_ability_levels.py` clean, hero bases only |
| **No other balance changes** | 0.88.3 has just changed food, Demon Gates and Outland. Only values that Brann needs |

`AGENTS.md` and `docs/LESSONS.md` apply in full, except: LESSONS 20 (one change per build) and LESSONS 3 (learn every
skill by hand first) cannot be kept here. New heroes go on the playtest list instead.

---

## 2. The order, and why

```
STOP 1  the ground, Brann exists         STOP 2  Brann, a complete mercenary      STOP 3  Brann, his story
------------------------------------     ------------------------------------     ------------------------------------
5.1 survival names, two bugs, the name   6.1 contracts          (B step 3)        7.1 the Hunt           (B step 5)
5.2 3.0: items, one inventory class  --> 6.2 bosses             (B step 4)   -->  7.2 the end game       (B step 6)
5.3 slot, hero, diplomacy (B step 1) --> 6.3 equipment          (B step 7)        7.3 the other contracts(B step 8)
5.4 the world             (B step 2) -->                                          7.4 dungeons, naga bot (B step 9)
5.5 lend a slot           (N96)      -------------------------------------------> 7.4
                                                                                  7.5 cleanup, delete this file
------------------------------------     ------------------------------------     ------------------------------------
commit 1                                 commit 2                                 commit 3, then the tag
```

1. **3.0 items come before Brann**, because he must know from his first day which inventory he has.
2. **The bugs come first**, because Brann is added to the very list whose names are wrong (5.1).
3. **Equipment moves forward**, from step 7 to directly after the bosses. The maintainer wants it, and boss loot needs
   a place to go.
4. **Stop 2 ends where `BRANN_PLAN.md` names a good place to stop**: he is complete, only without an end game.
5. **The Hunt comes after the contracts**: each enemy's effect changes contracts, alliances or keys.

---

## 3. Brann's inventory (*decided*: equipment)

The Forsaken Kingdom campaign does it this way, and Brann does the same:

- The hero keeps the **normal inventory** (`AInv`, six places).
- In one of them lies a **backpack item** that cannot be dropped (the campaign's `ebua`, "Anya's Backpack"). The item
  carries the abilities of the bag (`AIni`, 30 places) and of the nine equipment places (`AEqu`), and the panel with
  his values (`ASde`).
- So **five places stay free** for normal items and artifacts. That also answers the Brann plan's question P4 / Q6.

What is reported about it (hiveworkshop, threads 374193, 374119, 374131), **not tested by us**:

| Report | For Brann |
|---|---|
| Nothing can be equipped without the bag; an item with an equipment type cannot even be picked up | the backpack comes with him and can never be lost: not by dropping, dying, the change to undead, or the change of team |
| Items in the bag give no bonus; equipped ones do | say so in his first tip |
| An equipment item with "actively used" (`iusa`) gives its bonus twice | none of his items has this field; add it to `check_json.py` |
| Bag and equipment put on the hero **as abilities**, next to `AInv`: a crash was reported and later withdrawn, and bonuses can leak from the bag | never do that. The item is the only way |
| The bag vanishes when the hero changes into another unit type that lacks it | matters for undead Brann (B 16.2): the new body needs the same setup, and his items must be moved over by script |
| Slot numbers (30 and 9) are fixed | the limits of B 10.4 are rules in our script |

`-testkit 30 explorers` shows it: the fourth hero (`HZt4`) has the normal inventory plus the backpack.

**The 3.0 map only.** The normal map does not know these objects. There Brann has the six normal places and no
equipment; everything else works in both maps. Whether the 3.0 map becomes the main one is the maintainer's decision,
after one test with a player who does not own the campaign.

---

## 4. Contradictions: decide them in the shell

For each one: check, decide, write one line into section 10. The *default* counts if the check shows nothing new.

| # | Contradiction | *Default* | By |
|---|---|---|---|
| **X1** | `BRANN_PLAN.md` was checked against commit `1c2d5220`. Since then `TestKit.cs`, `EventsSetup.cs`, `EliteChoices.cs`, `SlBotSetup.cs`, `SlText.cs`, `AiApi.cs`, `AiDifficulty.cs`, `FoodCap.cs`, `gen_hourglass.py` and others changed (`git diff --stat 1c2d5220 -- src tools`) | look up every file, line and class before using it. All files of its table C.3 still exist | all |
| **X2** | **Slots.** Brann needs P18 for himself and P15 for the Legion's impostor. The planned slot pool wanted both | Brann gets both (*decided*: he has priority). The pool keeps P11, P14, P21 and P22 (`DESIGN.md` 19.1). 0.89.0 needs only P11 and P14: one for the Forsaken, one for the naga. Leave a comment at both slots | 5.3 |
| **X3** | `FactionSurvival.cs` holds seven names that no faction has: six from B.2, and `"Ashtongue Deathsworn"` (really `"Ashtongue"`, later `"Karabor"`) | fix all, with the `FactionName` constants (5.1) | 5.1 |
| **X4** | **"Nobody is wiped out"** (`FactionSurvival`) against a faction without halls and control points | survival skips Brann. He cannot be defeated, only killed and revived | 5.3 |
| **X5** | **Good and evil.** Brann hires and hunts by `Alignment.IsEvil`. The later rework wants neutral factions | his code only asks `MayHire(player)` and `Hunts(player)` (B C.4) | 5.3 |
| **X6** | **Food.** The food cap is now 60 + 4 per control point for players and depends on the difficulty for bots, never below 40. Brann has neither army nor control points | his faction's `FoodMaximum` limits him; companions (B 10) must fit into it **[check]** | 5.3 |
| **X7** | **Step 0 is ten tests in the game**, and steps 4 - 6 wait for them | section 8: a safe variant for each. The commands `-testkit bt1` - `bt10` are built anyway | 5.3 |
| **X8** | **"One step = one delivery"** (B C.6, about 20 drops) against 3 commits | work and check step by step, deliver once per stop | all |
| **X9** | **`MaxHeroLevel` 30** for two Old Gods (B 16.5) is a value of the whole map | it stays 20. The gods get ranks in their name and stronger stats by script (plan B of test T6) | 7.1 |
| **X10** | **Contract time limits** against N42 in `TODO.md` (*decided*: no quest fails because time runs out) | a contract is an offer, not a faction's quest: limits stay, but failing costs nothing except the reward | 6.1 |
| **X11** | **Nazjatar as a real bot faction** (B 8.7) needs the slot pool, which is not built | *decided* 2026-12-28: **build it.** Only the small piece it needs: lend a slot (5.5), take it back (7.4). Neutral landings stay as plan B: no slot free, or switch `NazjatarBot` off | 5.5, 7.4 |
| **X12** | **Mercenaries three times**: the tavern (N6), the "liege" idea of 24p, Brann's contracts | only the contracts. N6 stays in `TODO.md` and points to `ContractDef` | 7.5 |
| **X13** | **Two maps.** Equipment exists only in the 3.0 one (section 3) | stops 1 and 2 are complete in the normal map without 6.3 | 6.3 |
| **X14** | **The name**: `AGENTS.md` and `appsettings.json` say "Shattered Legacies: Botified Realm"; *decided* on 12-23 is "Azeroth Coop: Shattered Legacies" (N109) | rename in stop 1, before new texts are written | 5.1 |
| **X15** | Old code comments say "0.89.0" and "0.89.1": development numbers from before the numbering changed | leave them; do not be misled by a grep | 5.1 |
| **X16** | **Ids.** Brann takes `?Zj?` (free except `nZj0`, `nZj1`, `nZj2`, `nZj8`, `nZj9`, `nZjc`). Every lowercase letter is in use somewhere | when `j` is full: the digit `1` (`?Z1?`). `4` belongs to the 3.0 test objects, `7` to the Demon Gate researches; `5`, `6`, `8`, `9` are free | 5.3 |

If you find another one: add a row, decide it the same way, and mention it in the hand-over.

---

## 5. Stop 1: the ground, and Brann exists

### 5.1 Names, two bugs, the version

1. **`FactionSurvival.cs`** (X3):

| List | Written | Real name |
|---|---|---|
| `_noHallFactions` | Knights of the Ebon Blade / Defias Brotherhood / Centaur Khans | `Ebon Blade` / `Defias` / `Centaur` |
| `_seats` | Dragonmaw Clan / Naga of Azshara / Draenei / Ashtongue Deathsworn | `Dragonmaw` / `Nazjatar` / `The Exodar` / `Ashtongue`, later `Karabor` |

   Then compare all entries with all registered names by script, both ways. Watch out: with correct names, rules start
   to work that never ran before. Read what happens to each of the seven.
2. **N107** (first part): the Temple of Atal'Hakkar becomes Neutral Hostile. **N108**: Archaedas' Shatter and
   Earthmeld. Both are described in `TODO.md`.
3. **N109** / X14: the new map name. Version `0.89.0`, a new changelog entry.

### 5.2 The 3.0 map: items, and one class for the inventory

Units and abilities are done (`Variants/Patch3Data.cs`, `patch3_catalog.py`).

1. The same for `ItemData.patch3` and `BuffData.patch3`; a missing folder is fine. Without `--variant` the packed
   files stay the same, compared file by file.
2. **`ShatteredLegacies/Rules/HeroBag.cs`** (*default*): `IsPatch3`, `Give(unit)` (the backpack), `Equipped(unit,
   slot)`, `Move(from, to)`. Nobody else knows the ids `AInv`, `AIni`, `AEqu`, `ASde`, `ebua`. `IsPatch3` looks once
   at the start for an object that only the 3.0 data has (as `TestKit30.Exists` does); the same on every client.
3. New natives only through own `extern` lines, with the `Blz` name, and only behind `IsPatch3`.
4. The checks learn the `.patch3` folders: an id must be free in **all** data folders. `AZrf` of the first 3.0 patch
   collided with a doodad of ours, and no check saw it.

### 5.3 Slot, hero, diplomacy (B step 1)

First read parts I and II of `BRANN_PLAN.md` once, completely, and compare its names with the code (X1). Build
`-testkit bt1` - `bt10`.

| Part | What differs from `BRANN_PLAN.md` |
|---|---|
| Slot | P18 (index 17), own force, "19 Players". P15 (index 14) stays undefined in the lobby and is named in one constant for the impostor |
| Nobody plays him | *default*: the bot plays the support hero. If the slot is closed in the lobby, he does not exist, and no part of his code runs |
| Survival | the names are right already (5.1); add only his own |
| Inventory | `HeroBag.Give`; in the normal map six classic places |
| Good and evil | only `MayHire` and `Hunts` (X5) |
| Ironforge | its three quests named "Explorers' League" (`IronforgeFaction.cs`) are off when a human plays Brann, as planned |

### 5.4 The world (B step 2)

As written. Favor is the lumber of his player. Workers no longer harvest lumber since 0.88.2; **[check]** quests and
commands that give lumber to a team.

### 5.5 Lend a slot (the first piece of the pool, for 7.4)

No change of play yet; the Forsaken work exactly as before.

1. **N96**: the list of everything that is kept per slot (file, field, how it is cleared). About 38 files in `Ai/`,
   plus `Timelines/Core`. Write it into `DESIGN.md` 19.1. 7.4 works through this list.
2. **`Timelines/Core/SlotPool.cs`** (*default*) around what exists already: `SplitFaction.FindFreeSlot`,
   `FreeSlotOrder` (P11, P14) and `SpawnBotSuccessor`. `CanLease()`, `Lease(role)`, `RoleOf(slot)`; every step goes to
   the pinned log. First user: the Forsaken.
3. **They must always find a slot.** The naga ask with "leave one for the Forsaken" as long as their split can still
   happen.

**Done when (stop 1):** with `Brann` off, factions, alliances and object limits are the same as before (compare two
dumps or two headless starts). With him on: no refugee camp for him, no good unit attacks him, ten digs can be
reached. The Forsaken split takes the same slot as before.

**Commit 1:** `0.89.0 (1/3): Brann Bronzebeard (slot, hero, digs, routes), 3.0 items and inventory, survival names,
slot lending, new map name`

---

## 6. Stop 2: a complete mercenary

### 6.1 Contracts (B step 3)

- The Hourglass button **(3, 1) is free** (checked on 2026-12-28). (2, 0) and (3, 0) belong to the Fel Horde's Demon
  Gates now. Write it into the comments of `gen_hourglass.py`.
- *Default*: the Cloak of Shadows already here, as a classic item with charges, together with contract EV-4 (tax
  convoy) from step 8a. The convoy was the maintainer's own example of what is too hard today.
- Limits: X10.

### 6.2 Bosses (B step 4)

- **Armor first**: 13 units go from Divine to Hero armor, then the Divine column becomes the boss column. In
  `war3mapMisc.txt` both columns are identical in all seven rows, so nothing changes for the
  13. Eight of our unit files name Divine themselves (`N023`, `U00R`, `U01Z`, `ZBFT`, `nemi`, `nglm`, `o01U`, `u000`);
      find the others through their stock base, and prove by script that afterwards **only** bosses have it. The
      `.patch3` folders count, too.
- Then the frame and the three first bosses. Boss numbers are constants in one file, because they will be wrong at
  first.

### 6.3 Equipment (B step 7), 3.0 map

On section 3 and 5.2. The smith, the limits of B 10.4, the trinkets, relics as equipment. From the 365 items of the
game take only those that fit his limits; `-testkit 30 shop` lists them all.

**Done when (stop 2):** escrow keeps its gold in all four ends; a captured control point changes its owner once;
leaving, dying and reviving leave no timer behind; his items survive death; a third active item is refused; the dump
has its `BRANN` section.

**Commit 2:** `0.89.0 (2/3): Brann: contracts, first bosses, equipment (3.0 map)`

---

## 7. Stop 3: his story, and cleanup

| Part | From | What differs |
|---|---|---|
| **7.1 The Hunt** | B step 5, switch `BrannHunt` | order 5a, 5b, 5c, 5d. No higher level limit (X9). Undead Brann keeps backpack and items (section 3) |
| **7.2 The end game** | B step 6, switch `BrannEndGame` | first V0-L7R-0N alone (6b), then obelisks and key (6a), then the tomb (6c). The map window starts as the book with text; pictures behind `BrannMapWindow` |
| **7.3 The other contracts** | B step 8 | EV-4 is done. **[check]** the event contracts against the Demon Gates and the food cap of 0.88.3 |
| **7.4 Dungeons** | B step 9 | Nazjatar first, then Shadowforge, then the Deadmines. The third bell wakes a real bot faction, see below (X11) |
| **Weights** | B step 10 | only the default weights (S 1, M 2, L 3; Ironforge's commissions half), in one table. No second adventurer |

### 7.4 The naga wake up (B 8.7, switch `NazjatarBot`)

**What the maintainer wants:** the third bell brings the naga as a real bot faction. When the tide gate is closed, they
are gone and the slot is free again. The start is easy (`SpawnBotSuccessor` exists); **the end is the work**, because
nothing in the map ever gives a slot back today.

| Step | What (*default*) | Seen in the code |
|---|---|---|
| **Wake** | lease a slot, `NazjatarFaction`, the base in Nazjatar, the Eternal Palace, the gates open. The setup is `NazjatarFallback.Run` without what belongs to a beaten player (`SwapFaction`, `LeaveBehind`, camera): share one method, do not copy it | `Run(player, def)` mixes both |
| **Side** | alone, hostile to everybody, evil coasts too. **No vassal**: no `Conquest.Register`. No refugee camp, not counted for the team victory | the fallback serves the slayer of N'Zoth |
| **Brann** | he is put outside when they wake, and may go in again to close the gate | B 8.4 |
| **Going home** | when the gate is closed, the Behemoth is dead, or after 12 turns: announce, stop the bot, remove its units over some seconds, control points outside to Neutral Hostile, clear everything on the list of 5.5, take faction, team and name off the slot. Free only after a check: no units, no control points, no faction, no team, no bot | never `Faction.Defeat()`: it removes the player. `PlayerData.SetTeam(null)` leaves `Team` set. `FactionManager` cannot forget a name; a second "Nazjatar" would fail. Small `[SL]` changes |
| **The dungeon after it** | as at the start of the game: base rebuilt from the tables of `NazjatarFallback`, neutral and invulnerable, creeps back, gates shut | `VoidDungeons` has `Open`, but no way to shut a gate again |
| **N'Zoth falls while they are awake** | first they go home, then the normal fallback runs; the Black Empire's player gets a fresh base | the same base serves both |
| **The naga are a fallback already** | the alarm cannot start | B 8.7 |

Debug commands `-nagawake` and `-nagahome`.

**Done when:** in the headless test, wake and home three times in a row leave the same state as before the first one;
the Black Empire's fallback works before, while and after they are awake; the Forsaken still find a slot.

**7.5 Cleanup:** section 9, every line.

**If it gets too big**, cut in this order; what is cut goes to `TODO.md`: (1) the Deadmines and Shadowforge as
solo dungeons, (2) raids 8d, (3) insurgencies 8c except IN-6 (it opens Nazjatar), (4) the impostor 5c, (5) the drop
from orbit and the repair of the titan, (6) undead Brann 5d. Never cut 5.1, Nazjatar (7.4), the switches or 7.5. If only
the way home of the naga cannot be made safe, leave `NazjatarBot` off (landings instead) and say so.

**Stop at once and ask** (one question) only if a stock object that others depend on would change, if the normal map
can no longer be built the same, or if `BRANN_PLAN.md` is missing.

**Commit 3:** `0.89.0 (3/3): Brann: the Hunt, the titan V0-L7R-0N, all contracts, dungeons, the naga as a bot
faction; plan files removed`

---

## 8. Brann's ten engine tests: what to build without them

| Test | Question | Build in 0.89.0 | Reason |
|---|---|---|---|
| **T1** | a transporter whose weapons work only with the hero inside | a cargo hold with a check every 0.25 s; if boarding fails twice, the script hides the hero instead | `AcherusFlight.cs` combines a hold and `UNIT_WEAPON_BF_ATTACKS_ENABLED` already |
| **T2** | time to leave a warning circle | the planned values (350, 2.0 s) as constants | only a number |
| **T3** | the Unseen stay invisible while attacking | `Agho` and `Apiv` together, and a script that hides them again after a hit | the third variant includes the others |
| **T4** | the map window | pages of text in the existing book window | many frames for one player are a desync risk that nobody has tested |
| **T5** | boss armor | as planned | follows from the table; a script can calculate it |
| **T6** | level 21 for two heroes | ranks in the name, stats by script (X9) | the other way touches every hero |
| **T7** | a hero loses a level | `UnitStripHeroLevel` for Brann only, his skills remembered and given back by script | a mistake is limited to one hero |
| **T8** | a captured point goes to someone else | the hook as planned, tested headless | our own code |
| **T9** | the impostor | the Legion chooses a target, a script moves him, on P15 | shared control of an extra player is untested |
| **T10** | stronger spells by script | `BlzSetAbility...LevelField` with the old value kept; if a value does not read back as set, a second ability with fixed ranks | can be checked and logged at run time |

---

## 9. Cleanup checklist (last work package of stop 3)

- [ ] Move out of `BRANN_PLAN.md`: how he works -> `FEATURES.md`; reasons, numbers and the "healthy values" of its
      section E -> `DESIGN.md` (new section "Brann"); open questions and cut parts -> `TODO.md`; coordinates live in
      the generators.
- [ ] Move out of this file: lasting results of the decision log -> `DESIGN.md`; section 3 -> `DESIGN.md` 19.16 (what
      was tested); new traps -> `LESSONS.md`.
- [ ] `TODO.md`: finished items deleted; the playtest list added, in this order: two players for 2 minutes (19
      players, a new force); bots alone for 10 minutes; `-testkit brann` and every new skill to level 2 by hand;
      `-testkit bt1` - `bt10` with the table of B step 0; `-nagawake` and `-nagahome` twice with bots running; a long
      bot game with `-autodump`; the 3.0 map with a player
      who does not own the campaign; 60 minutes as Brann.
- [ ] `AGENTS.md`: new generators and the folder `Adventurer/`. `WARCRAFT_LEGACIES_UPSTREAM.md`: a row for every
      changed WL file. Credits in `ASSETS.md` and `InfoQuests.cs`.
- [ ] `CHANGELOG.md`: one entry 0.89.0 for all three commits, without a reference to the plans.
- [ ] Last: `git rm docs/PLAN_0.89.md docs/BRANN_PLAN.md`; remove the row of this file from `AGENTS.md` and the
      pointer from `TODO.md`; `grep -rn "PLAN_0.89\|BRANN_PLAN" .` finds nothing.

---

## 10. Decision log

| # | Decision | Seen in the shell | Stop |
|---|---|---|---|
| **X1** | Looked up every file/id against HEAD `d2979d22` (`Patch3Data.cs` lives in `src/Warcraft.Cartographer/Variants/`, CP constants in `WarcraftLegacies.Shared/Units.g.cs`, `ThandolBridge.IsOpen` in `Events/ThandolBridge.cs`). | `git diff --stat 1c2d5220 -- src tools`, grep across `src/` | 1 |
| **X2** | Brann owns P18 (`AdventurerConfig.BrannSlot = 17`, own force `"Explorers' League"` in `Info.json` with bit 17 removed from `"Scourge, Legion"`, `"19 Players"`); P15 (`ImpostorSlot = 14`) stays undefined in lobby with comment in `PlayerSetup.cs` and `SlotPool.cs`. Pool keeps P11 (10), P14 (13) now. | `Info.json` Forces bitmask (`-5095416` -> `-5226488`), `SplitFaction.FreeSlotOrder` | 1 |
| **X3** | Fixed all 7 mismatched names in `FactionSurvival.cs` with `FactionName` constants; also discovered `"The Exodar"`'s real seat is `UNIT_N0BL_EXODAR_REGALIS` (`DraeneiFallback.cs`), not `UNIT_N02O_NETHERSTORM`, and added `SatyrConfig.Name`, `EtherealFaction.FactionName`, `"Frostwolf"`, `"Warsong"`. Bidirectional script audit: 42 registered factions, 0 mismatches. | `DraeneiFallback.cs:117`, bidirectional regex audit across all `Faction` subclasses | 1 |
| **X4** | `FactionSurvival.Tick()` skips `BrannFaction.FactionName` completely and `_noHallFactions` includes it: no refugee camp, no vassalization. | `FactionSurvival.cs` | 1 |
| **X5** | All Brann code asks `Diplomacy.MayHire(player)` and `Diplomacy.Hunts(player)` only (wrapping `Alignment.IsEvil`). | `Diplomacy.cs`, `Workshops.cs`, `Routes.cs`, `SupportHero.cs` | 1 |
| **X6** | `FoodCap.Cap(p)` already clamps to `Faction.FoodMaximum` when `> 0`. Set `BrannFaction.FoodMaximum = 10` so Brann + companions/summons fit while staying well below the 40 minimum. | `Rules/FoodCap.cs:60-61` | 1 |
| **X7** | Built `-testkit bt1`..`bt10` (plus `brann`, `dig`, `routes`, `story`) in `Adventurer/BrannTests.cs` using the safe variants of section 8. | `Testing/TestKit.cs`, `Adventurer/BrannTests.cs` | 1 |
| **X8** | Delivered Stop 1 (5.1-5.5) in one commit with E1-E4 verification. | `dotnet build`, Python checks, `war3map.lua`, E4 headless suite | 1 |
| **X11** | Built `SlotPool.cs` (5.5) around P11/P14 with `reserveForForsaken` flag so Forsaken always find a slot (and take P11 first, identical to before); wrote complete N96 per-slot state table (34 `Ai/` files, 6 `Timelines/Core/` files, `FoodCap`, `MacroTools`) into `DESIGN.md` 19.1 for 7.4. | `SplitFaction.cs`, `ForsakenBetrayal.cs`, N96 scan | 1 |
| **X14** | Rebranded to `"Azeroth Coop: Shattered Legacies"` (`Info.json`, `zhCN/Info.json`, `SlText.cs`, `ChineseTranslation.ShatteredLegacies.cs`, `appsettings.json` -> `AzerothCoop-ShatteredLegacies`, `SlBotSetup.cs`, `README.md`, `AGENTS.md`, `docs/TESTING.md`) and bumped to `0.89.0`. | `appsettings.json`, `AiSetup.cs`, `Info.json`, `SlText.cs` | 1 |
| **X15** | Left pre-existing `"0.89.0"` / `"0.89.1"` comments untouched. | `PlayerSetup.cs`, `TimelineSetup.cs`, `SplitFaction.cs` | 1 |
| **X16** | Allocated collision-free `?Zj?` ids (`HZj0`, `hZj7`, `hZja`, `hZjb`, `hZjg`, `hZjh`, `eZj1`, `nZjk`, `nZjm`, `hZjt`, `nZju`, `AZj0..AZj9`, `IZj0..IZj8`), avoiding `nZj0/1/2/8/9/c` and all case-insensitive duplicates. | `check_json.py`, `check_case_collisions.py` | 1 |
| **S1-A** | **Brann model placeholder (B 2.2):** Hiveworkshop Brann texture/TurieL model is not in `/home/agent/inbox/assets`. Used `24p:H04Q`'s stock `units\human\Rifleman\Rifleman.mdl` + `BTNRifleman.blp` on `HZj0` until the asset arrives (noted in `TODO.md`). | `ls /home/agent/inbox/assets` | 1 |
| **S1-B** | **5.2 `HeroBag` & Patch 3.0 checks:** Used CSharp.lua `/// @CSharpLua.Template` `extern` methods for `BlzUnitItemInEquipmentSlot`/`BlzUnitEquipItem`/`BlzUnitUnequipItemFromSlot`/`BlzGetItemEquipmentType` (verified verbatim in transpiled `war3map.lua`). Added 3.0 tavern hero/spell stock ids (`Npal`, `ANcp`, `AHcr`, `AHpa`, `AHcl`) to `check_json.py` alongside `patch3_objects.tsv` so all 49 `.patch3` files validate with 0 issues. | `artifacts/war3map.lua`, `check_json.py` | 1 |
| **S1-C** | **5.4 lumber check:** Audited all `PLAYER_STATE_RESOURCE_LUMBER` / `.Lumber` writes across `src/`: no command or quest grants lumber to a team (`QuestData.cs` grants `Knowledge` only to the completing faction's player). `Favor.cs` enforces the 0..15 cap on every mutation and 5 s tick. | `grep` across `src/WarcraftLegacies.Source` and `src/MacroTools` | 1 |
| **S1-D** | **N108 Archaedas Earthmeld:** Used stock `Aeth` (Ghost Visible) to walk through units without `SetUnitPathing(false)` (avoids WC3 pathfinder freeze, LESSONS 4), paired with `SetUnitMoveSpeed(base * 0.7f)`, `UNIT_WEAPON_BF_ATTACKS_ENABLED = false`, `BlzUnitDisableAbility` for Q/W/Z, invulnerability, and 30 HP/s over 8 s. Rebased `AZaf` Shatter onto `AEev` (0% evasion) and switched `ArchaedasSpells` to `EVENT_PLAYER_UNIT_DAMAGED`. | `War3Api.Object` `GhostVisible` / `DemonHunterEvasion`, `ArchaedasSpells.cs` | 1 |
| **X10** | **Hourglass button layout (`gen_hourglass.py`):** Documented that `(2, 0)` and `(3, 0)` belong to Fel Horde Demon Gates and reserved `(3, 1)` for Brann's `AZja` (*Commission the Explorers' League*); added `Board.SyncHourglassFor` / `EnsureGoodHourglasses` so every good faction has an Hourglass with `AZja`. | `gen_hourglass.py`, `Hourglass.cs`, `Board.cs` | 2 |
| **X13** | **EV-4 *The King's Coin* in Stop 2:** Hooked `GreatAllianceTaxation` with optional `IsActiveAndStanding`, `LastWindowArrived`/`LastWindowLost`, `SuppressNextAmbush`, `OnConvoyDispatched`/`OnConvoyEnded` (distinctive non-`int`-first delegate signatures for CSharp.lua), lent classic Cloak of Shadows (`IZja` / `AZjc`) on both normal and 3.0 maps, and 5%/s Beacon healing for `nZg0` mules. | `GreatAllianceTaxation.cs`, `ContractEngine.cs`, `Gadgets.cs`, `BrannSpells.cs` | 2 |
| **S2-A** | **Boss armor contradiction (`PLAN_0.89` 6.2 vs `BRANN_PLAN` D15 / 7.2):** Followed the maintainer-decided rule in `BRANN_PLAN` D15 & 7.2: the 7 boss-like heroes (`U00R`, `U01Z`, `UZa7`, `UZa9`, `U004`, `Uwar`, `N023`) + Brann's bosses (`nZjn`, `nZjo`, `nZjp`) keep Divine (Boss armor column 7 in `war3mapMisc.txt`), while the 6 non-bosses (`Ecen`, `u000`, `ZBFT`, `nglm`, `nemi`, `o01U`) move to Hero. Enforced across `UnitData`, `UnitData.patch3`, and `War3Api.Object` `UnitLoader.cs` by `check_boss_armor.py`. | `check_boss_armor.py`, `war3mapMisc.txt`, `UnitLoader.cs` | 2 |
| **S2-B** | **Supply Wagon model (`nZjs`) & 33 Patch 3.0 equipment items (`IZ10..IZ1x`):** `SupplyWagon.mdl` does not exist in `War3Api.Object`; used `units\critters\PackHorse\PackHorse.mdl` (same as `nZg0`). Generated all 33 Patch 3.0 equipment items in `ItemData.patch3/` with `iusa` omitted (0 `iusa` verified by `check_json.py`), keeping active gadget casting in script via Field Journal / `Gadgets.cs` to avoid the 3.0 permanent-ability bug (B 10.1). | `check_model_paths.py`, `check_json.py`, `adventurer.py` | 2 |
| **S2-C** | **CP name normalization in `RegionsTable.cs`:** Found 4 mismatches between `BRANN_PLAN` Appendix A and `UnitData` `unam` (`"Jintha'Alor "` trailing space, `"Mord\u2019rethar"` curly apostrophe, `"Ny'alotha, the Waking City"`, `"Trading Post"`). Trimmed names and added both apostrophe variants so all 204 map CPs classify cleanly. | `RegionsTable.cs`, Python audit against `UnitData/*.json` | 2 |
