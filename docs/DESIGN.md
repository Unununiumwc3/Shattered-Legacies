# Designs and ideas

Designs (decided, built or not) and ideas (not decided). Nothing here is a task: what is scheduled is in
`docs/TODO.md`, what is built is described in `docs/FEATURES.md` (map) and `src/WarcraftLegacies.Source/Ai/README.md`
(bot). Sections keep their numbers -- code comments cite them ("Timelines 1", "Bot concepts 7").

## Timelines (map)

**Design file (WHAT).** Ideas are discussed and decided here. How they are built -- the turning-point model, the reused
WL mechanics, the faction template, the status per slot -- is in `docs/FEATURES.md`, "Timelines"; open work in
`docs/TODO.md`. Nothing here implies code changes by itself.

Status: everything below is **agreed** unless marked *open*.

**2026-12-23 (maintainer): the faction rework.** Section 19 (the slot pool, factions that end, Argent Dawn, the
Undercity's own entrances, the undead conversion, the Fel Horde's gates, bot food and variety) is newer than the rest
of this file and wins where they differ. Built so far (0.88.3): 19.7 Demon Gates, 19.8 food and gold, 19.9 step 1, 19.14 Marrowgar.
The rest: N87 - N110 in `docs/TODO.md`.

**0.87.1 (maintainer):** the fallbacks that exist are those of `docs/FEATURES.md`, "Timelines" 0 -- conquered vassals, no second
fallback. The fallback concepts they replaced are listed in section 14 (one line each, kept for the record). Still
open and kept here in full: the **Garithos path** of Lordaeron (D1, section 8 P10) and the **Great Alliance**
(section 7). New ideas were in the old TODO ("Discussed 0.87.1", now `docs/history/TODO-archive.md`).

**0.84.0 (maintainer, 2026-12-15): a new direction for the pairings and the first temptations.** Decided in a
discussion of the whole roster: five fallbacks move (Kul Tiras -> Gilneas, Orcish Horde -> Bilgewater Cartel, Black
Empire -> Naga, Sentinels -> Satyrs; Lordaeron keeps only the Scarlet Crusade), the Harpies go, the trolls become a
start faction (P9), the Fireland Invasion moves to the Old Gods with Ragnaros, and the Legion gets a temptation slot.
NOTHING of it is built yet: `docs/FEATURES.md`, "Timelines" 0 stays the built state until the work items in
`docs/TODO.md` ("Timeline direction 0.84.0", N57 - N75) are done. Where it lands in this file: vocabulary (1), ground
rules (2), slots (3), decision register (4, D18 - D24), shared mechanics (5), the slots (8), the new sections 15
(the master table), 16 (conquest framing: alignment, roster swaps, exile, announcements), 17 (temptation) and 18
(concept gaps); replaced designs in section 14.

---

### 1. Vocabulary

| Term              | Meaning                                                                                                 |
|-------------------|---------------------------------------------------------------------------------------------------------|
| Timeline          | umbrella for all of this: any deviation from WL's default history (folder `ShatteredLegacies/Timelines/`) |
| Pick              | a start choice in WL's pick dialog (`FactionChoiceDialogSetup`)                                          |
| Fallback          | second start when the HQ falls                                                                          |
| Sub path          | voluntary commitment to another direction while the faction still stands                                |
| Betrayal          | the faction (or one of its leaders) turns on its team or allies                                         |
| Turning point     | taking a fallback / sub path / betrayal -- from the Hourglass (humans) or by code (bots, forced)        |
| Hourglass of Fate | the trigger building (`nZh0`, 0.53); one research per turning point, greyed out until its trigger fired; WL's own turning-point researches (Scarlet Crusade) are listed too. Sudden death shatters it |
| Full / light      | a full turning point swaps the faction (like WL's Scarlet Crusade); a light one keeps it and changes it (name, object limits, a few additions) -- `docs/FEATURES.md`, "Timelines" 1 |
| Rogue nation      | a faction forced out of its team while it still stands; own team, hostile to all                        |
| Shared box        | one goal several factions race for; the first one closes it (World Tree, Helm of Domination)            |
| End goal          | a faction's final quest; some change alliances                                    |
| Defection         | the human switches to a new faction; the old faction moves to a free slot as a bot                      |
| Arthas game / Garithos game | the two outcomes of Lordaeron's pick (D1)                                                     |
| Soft fallback     | the faction keeps itself and moves on (Dalaran -> Theramore, the trolls -> Zandalar)                    |
| Temptation (0.84) | a cosmic power offers a STANDING faction its one alternative; Accept / Refuse at the Hourglass with a timer (section 17) |
| Reaction (0.84)   | an alternative that opens only because another faction took its temptation (the Horde chain, section 17) |
| Alignment (0.84)  | good or evil, decided by the TEAM a faction serves (section 16)                                         |
| Exile (0.84)      | a faction turns dark: its good leader is stored away and a dark leader rules; the good one returns when a good team conquers it (section 16) |
| Pre-fall seat (0.84) | a fallback's building / CP that stands on the map before the fallback exists; its holder gets a small benefit and becomes the fallback's master when it spawns |
| Levy seat         | a conquerable building whose holder receives units on a timer (`TurnLevy`)                              |

Alliance terms: **Great Alliance** = the starting alliance in Arthas games. **North / South Alliance** = what is left
after it breaks (and the start teams in Garithos games). **Empire of Mankind** = Garithos' empire.

---

### 2. Ground rules

- **Scope cap per slot**: fallback, plus at most 1 sub path, 1 betrayal, 1 pick. A sub path may also be the betrayal.
  0.84.0: tightened -- besides the fallback, at most ONE alternative per faction (a temptation or a reaction).
- **Lore test**: every concept names a lore anchor and one divergence.
- **One fallback per faction; team changes at most once.** Approved exceptions: rogue Quel'thalas (North -> rogue -> Kalimdor / South), Forsaken (puppet -> free), South factions joining the Empire of Mankind, evil fallbacks that join the victor after an earlier betrayal.
- **Living target**: an option to join team X only appears while team X has a member.
- **Successors keep their player's colour.** A new colour is only needed when one player produces two factions at once (defection).
- **Punishment is a feature**: betrayals and early commitments carry real costs -- that is also the abuse protection.
- **Defeat (fork rule)**: leavers are taken over by bots; the only way to lose is having no CP at all for more than
  5 turns (1 CP is enough to live); losing the essential legends does not defeat a faction. A faction with an
  unused fallback is never defeated -- the fallback runs instead (`docs/FEATURES.md`, "Timelines" 4; the defeat rule is gone since 0.80.0).
- **Recycle, then adjust**: successors reuse objects of the main map, the 24p map and stock WC3 assets (content index,
  `docs/history/TODO-archive.md`); no new assets.
- **Fallback vs betrayal of the same faction must clearly differ** (team, start size, heroes, what is left behind).
- **A human always keeps playing** (2026-12-23, maintainer): whatever happens to his faction, a human's slot always has an
  option to go on. Only bot factions may end for good, first of all the short-lived ones (section 19).
- **Conquered, not defeated** (0.76 - 0.87; since 2026-12-23 not for short-lived bot factions, section 19): most fallbacks serve the team of whoever holds their seat (`Core/Conquest`,
  `docs/FEATURES.md`, "Timelines" 0); a fallback never has a fallback of its own.
  0.84.0: combinations that make little sense in lore WILL happen (the Scourge holding the Scarlet Crusade, Lordaeron
  holding the satyrs) -- accepted. They are softened by framing (section 16: loyalty objects, roster swaps, exile,
  announcements); what is still odd after that is ignored on purpose.

**0.84.0 ground rules (maintainer, 2026-12-15)** -- they come on top of the list above:
- **No liberations** (factions freeing themselves prolong the game). The one exception: the **Forsaken**. The Ebon
  Blade, the Draenei and the Dark Iron are NOT liberation factions.
- **Few choices**: per faction "stay on your path, or take ONE alternative" -- no three-way forks, no menus. Many
  factions have no alternative at all.
- **No Shadowlands lore** (no Maw, Jailer, afterlife realms, covenants). "Death" as a power = undeath and necromancy
  (the Lich King, the Scourge, the Cult of the Damned).
- **The Illidari, the Fel Horde and Sunfury are one side** (Outland): no pairing or turning point sets them against each
  other. No Fel Horde team flip, no temptation of the Outland team (it would put too much pressure on the Alliance).
- **Fallback quests are master-neutral**: a fallback can serve anyone, so its quests are about its own land, power and
  people -- never about who its master is.
- **Two alignments only** -- good and evil, decided by the team (section 16).
- **Pre-fall seat = future master** (where a fallback has one): Satyrnaar, Skywall's southern bases, Kezan.
- **No built faction is benched forever**: content that loses its slot gets another use (a pairing, a hero-only
  faction, a quest reward, a levy seat, a neutral quest). A short-lived faction that ends in ONE game is no breach of it.
- **Start positions of existing factions do not move** (too complex, above all for bots). New content may add terrain
  (void dungeons joined by in-game portals) and rename / re-model heroes; stock WC3 objects need no import.
- **The soft team victory stays at 11 members**; temptations have no turn limit.

#### Bot rules

1. Bots decide at random -- humans can't predict or abuse them.
2. Bots decide the moment a path appears.
3. Single-option paths (betrayals, secession): one roll -- take or never.
4. Picks are decided at the start only.

Deterministic exceptions based on world state are allowed where a random choice would be absurd (D9, D14).

---

### 3. Player slots and colours

From `PlayerSetup.cs` and each faction's `playercolor`. P = WC3 player number (P1 = `player.Create(0)`).

| P   | Faction                              | Colour     | | P   | Faction                     | Colour   |
|-----|--------------------------------------|------------|-|-----|-----------------------------|----------|
| P1  | Orcish Horde                         | Red        | | P12 | Druids                      | Brown    |
| P2  | Stormwind                            | Blue       | | P13 | Black Empire                | Maroon   |
| P3  | Quel'thalas                          | Teal       | | P16 | Illidari                    | Violet   |
| P4  | Scourge                              | Purple     | | P17 | Ahn'qiraj                   | Wheat    |
| P5  | Ironforge                            | Yellow     | | P19 | Sentinels                   | Mint     |
| P6  | Tauren Tribes                        | Orange     | | P23 | Kul Tiras                   | Emerald  |
| P7  | Fel Horde                            | Green      | | P24 | Burning Legion              | Peanut   |
| P8  | Dalaran                              | Pink       | | P9  | **Darkspear Tribe** (trolls, 0.84.0) | Aqua |
| P10 | Lordaeron (Arthas / Garithos pick: *open*) | Light Blue | | P20 | Twilight's Hammer (0.89) | Red      |

0.87.1: from `Setup/PlayerSetup.cs`. The picks are gone: Sunfury (0.53, Quel'thalas' fallback), Gilneas (0.76, now
Lordaeron's fallback), the Draenei (0.80, the Legion's fallback); Frostwolf / Warsong and Skywall have no slot of their
own (Skywall is Ahn'qiraj's fallback since 0.85). P9 plays the trolls (the Darkspear Tribe) since the 0.84.0 code. A
fallback plays in its old faction's slot.

New colours: **Forsaken = Lavender** (the P3 human after defecting); the Quel'thalas bot keeps Teal. **Sunfury = Teal**
(Quel'thalas' fallback, same player; WL's Violet now belongs to the Illidari only).

**Unassigned slots** (checked against the 24p map's preplaced units and the code):

| Slot | State                                                        | Use                         |
|------|--------------------------------------------------------------|-----------------------------|
| P11, P14 | nothing preplaced, not used in code (0.89: P20 plays Twilight's Hammer) | **defections, in this order** |
| P22  | nothing preplaced; the Tauren caravan plays on it from Cairne's training until it arrives or dies (`LongMarchDeparture.KodoControllerSlot` = 21) | pool, once the caravan is over |
| P15  | main map: nothing preplaced, no code names it | **Brann**: the Legion's impostor (0.89.0) |
| P18  | main map: nothing preplaced, no code names it | **Brann**, the Explorers' League (0.89.0, *decided*) |
| P21  | 187 preplaced creeps; `NeutralHostileSetup` hands them all to Neutral Hostile at the start, afterwards the slot is empty | pool, after a check in game |

- Checked (0.52): WL's `CleanupUnoccupiedPlayerSlots` only defeats empty slots that HAVE a faction, so the preplaced
  units of P15 / P18 stay in the game. *Open*: remove them at start (then the slots are free too)?
- **Checked against the MAIN map (0.84.0 docs, updated 0.85.0)**: `mapdata/WarcraftLegacies/Info.json` now defines
  **20 player slots** -- the 18 start factions (P9 added by the 0.84.0 code: "Darkspear Tribe", start location at
  Sen'jin Village, -8832 / -4928, an `sloc` unit, the Horde force) plus P11 and P14 (computer "NPC" slots, the
  defections); `RecommendedPlayers` "18 Players". **P15, P18, P21 and P22 are not player slots of the main map** (the
  table above was checked against the 24p map). Preplaced units in the main map: P15 0, P18 0, **P21 187**
  (`NeutralHostileSetup`), P22 0.
- The lobby names in `Info.json` are stale (old WL 24p layout: index 9 "Forsaken", 19 "Twilight Hammer", 21 "Nazjatar" ...) -> rename to the Shattered Legacies layout.
- WL still has Twilight's Hammer creep assets (Grim Batol, Enforcer, Champion, dragonspawn, Altar of Visions) -> reused by the Dragonmaw (0.80) and, *open*, by a Twilight sub path of the Black Empire (`docs/history/TODO-archive.md`).

---

### 4. Decision register

| ID  | Decision                         | Appears when                                                  | Human                              | Bots                                   |
|-----|----------------------------------|---------------------------------------------------------------|------------------------------------|----------------------------------------|
| D1  | Lordaeron: Arthas / Garithos     | game start (pick dialog)                                      | pick                               | random                                 |
| D2  | Tax vote                         | Arthas games, from turn 10; again every 5 turns               | majority of human payers, tie = pay | abstain; all-bot South: one roll      |
| D3  | Quel'thalas: keep / defect       | Sylvanas slain by the Scourge                                 | 60 s, default keep                 | random (needs a free slot)             |
| D4  | Forsaken break free              | from the civil war on; automatic when the Lich King dies      | Hourglass                          | one roll                               |
| D5  | Civil war                        | Scourge, from turn 15                                         | Hourglass                          | always                                 |
| D6  | Jaina's choice                   | Violet Citadel falls                                          | 60 s, default Stay                 | random among available                 |
| D7  | The Gates Close                  | no Great Alliance + plague + Genn alive                       | Hourglass                          | one roll                               |
| D8  | The River                        | Maiev available (Sentinels pick)                              | Hourglass                          | one roll                               |
| D9  | South fallback goes North        | Ironforge's / Stormwind's fallback                            | choice                             | North if Arthas is loyal, or Garithos game |
| D10 | Treason!                         | Garithos games, Lordaeron lost > 2 CPs                        | Hourglass                          | always                                 |
| D11 | Wear / shatter the Helm          | Garithos claims the Helm                                      | choice                             | random                                 |
| D12 | Found the Horde                  | Archimonde dies                                               | Hourglass                          | one roll                               |
| D13 | The Grand Crusader               | Legion, after the civil war, Arthas games                     | Hourglass                          | always                                 |
| D14 | Scarlet restart                  | Tyr's Hand quest done (WL research)                           | research                           | at HQ fall                             |
| D15 | The Triumvirate                  | Draenei pick, Velen meets Archimonde; open 3 min              | Hourglass                          | one roll                               |
| D16 | Rogue Quel'thalas: Kalimdor / South | Garithos games; Kalimdor any time, South once Lordaeron is gone | Hourglass                     | random among available                 |
| D17 | The Blade turns                  | Xal'atath on the victor's team, World Tree not yet consumed   | channel at the World Tree          | one roll                               |
| D18 | Orcs: the Burning Blade (0.84)   | the Legion offers it (D24)                                    | Accept / Refuse, timer, default Refuse | one roll                           |
| D19 | Tauren: join the Night Elves (0.84) | reaction: the orcs accepted D18                            | Accept / Refuse, timer, default Refuse | one roll                           |
| D20 | Trolls: Zul's path (0.84)        | reaction: the orcs accepted D18 (the Horde's alliance breaks); offered by the Black Empire | Accept / Refuse, timer, default Refuse (= stay, Vol'jin Warchief) | one roll |
| D21 | Forsaken: Varimathras' coup (0.84) | the Legion offers it (D24), only after "Free Will"          | Accept / Refuse, timer, default Refuse | one roll                           |
| D22 | Scarlet: the Grand Crusader's mask (0.84; replaces D13) | the Legion offers it (D24), only while the Crusade is free | Accept / Refuse, timer, default Refuse | one roll |
| D23 | The Fireland Invasion (0.84)     | the Old Gods' owner, from turn 8; automatic at turn 15        | research (early) / automatic       | research at once from turn 8 (*default*) |
| D24 | The Legion's offer (0.84)        | the Legion controls Kil'jaeden, its temptation slot is free, the target's condition holds | Hourglass research per target | offers as soon as a condition holds (*default*) |

Pop-up choices (D3, D6, D11) have a 60 s window; Hourglass options stay until used or until their condition disappears.
Accept / Refuse pairs (D18 - D22, 0.84.0) are incompatible sets (`ResearchManager.RegisterIncompatibleSet`) with a
timer; no choice when the timer ends = Refuse. Bots roll once when the pair appears (bot rules 1 - 3); a higher accept
chance for a losing target is allowed (still random). Details: section 17.

**Superseded by 0.87** (section 14): D6 (Theramore stays WL's; Jaina's new idea is in `docs/history/TODO-archive.md`), D7 (Gilneas is
Lordaeron's fallback), D8 (Maiev on hold), D9 (Stormwind / Ironforge fall to the Defias / Dark Iron), D15 (the
Draenei are the Legion's fallback; "The Triumvirate" is a Draenei quest), D17 (no Xal'atath -- the Black Empire falls
to the Harpies). Still open: D1 - D5, D10 - D14, D16.
**0.84.0**: D13 is replaced by D22 (the Grand Crusader becomes a temptation of the free Crusade, not a forced one after
the civil war). D5 (civil war) and D12 (Found the Horde) stay open; the Kil'jaeden bargain with Illidan and the
Scourge's schism are DEFERRED to the temptation phase (section 17).

---

### 5. Shared mechanics

| Mechanic                  | Used by                                         | Notes                                                                                     |
|---------------------------|-------------------------------------------------|-------------------------------------------------------------------------------------------|
| Hourglass turning points  | all                                             | the Hourglass of Fate (`nZh0`, 0.53): one research per turning point, greyed out until available |
| Pick                      | D1 (*open*); WL's picks are gone (section 3) | WL's pick dialog                                                                    |
| Conquest                  | most fallbacks (0.76 - 0.87)                    | serves the team of the seat's holder (`Core/Conquest`); first the conqueror (`Core/LastConqueror`) |
| Tax task                  | Imperial Tax (South -> North), Legion's Tithe (Scourge -> Legion) | every second X % of the payer's income (CP + `PlayerData.TotalIncome` + bot strength-vote bonus) to the recipient(s), never below 0 gold |
| Defection                 | D3 (Forsaken)                                   | WC3 can't move humans between slots: the human keeps the slot and gets the new faction; the old faction moves to a free slot (P11 -> P14) as a bot. [ai] check whether `PlayerDistributor` helps |
| Shared box                | World Tree, Helm of Domination                  | first claimant closes it                                                                  |
| Channel                   | World Tree (Archimonde, Garithos), Argus portal            | WL's existing channel mechanic (Archimonde at the tree)                        |
| Inheritance               | every fallback, sub path, betrayal              | see section 6                                                                             |
| Barks                     | Garithos, Quel'thalas                           | one table: event / speaker / line / sound                                                 |
| Temptation slot (0.84)    | the Legion (Orcs, Forsaken, Scarlet); the Old Gods (trolls, as a reaction only) | one target at a time; Accept / Refuse with a timer (section 17) |
| Roster swap by alignment (0.84) | Gilneas, Bilgewater, Furbolgs, Satyrs, Scarlet, Draenei, Theramore (built) | name only / name + model / real hero change (section 16) |
| Exile (0.84)              | Forsaken, trolls (Gilneas as a name-only variant) | the good leader stored (XP, items), the dark leader rules; reversed by a good conqueror (section 16) |
| Levy seat (0.84)          | Skywall's Vortex Pinnacle and Lost City (before the fall); the Sulfuron Spire trains for the invader | `TurnLevy`; the holder gets units on a timer |
| Neutral quest (0.84)      | the Consortium's Contract (Ethereals), the Broodmother (Stonetalon), Ragnaros (slay -> Sulfuras) | any faction; the first / current holder gets the reward |

---

### 6. Inheritance rule (used by the "leave behind" effect, `docs/FEATURES.md` "Timelines")

**Left behind** = everything the player owns outside the new start area at the moment of the turning point, minus what the concept takes along.

| Step | Outcome             | When                                                                                  | Example                                      |
|------|---------------------|---------------------------------------------------------------------------------------|----------------------------------------------|
| 1    | **Kept**            | the faction stays where it is (team change only)                                      | rogue Quel'thalas, free Scourge, Corrupted Scarlet |
| 2    | **Lore heir**       | the concept names an heir AND the heir is still on the old team                       | Sentinels -> Druids; Dalaran -> Lordaeron    |
| 3    | **Neutral hostile** | everything else (old base becomes a creep camp / neutral capital, like Grim Batol)    | Druids' Kalimdor ruins                       |
| --   | Never by default    | to the enemy that caused the turning point                                            | --                                           |

Heroes listed by the concept go along; others follow the chain. Timing: at the turning point, always before WL's defeat / observer switch.
*Open* [ai]: do neutral-hostile WL capitals still count for other factions' quests?

---

### 7. Great Alliance (Arthas games only)

*Replaced in 0.80.4* by TODO C1 as decided on 2026-12-06 and built (`docs/FEATURES.md`, "The Great Alliance"): from
the start on both paths, a vote of the southern kingdoms at the Hourglass, a truce, then war. Kept as history.

- **Start**: North (Lordaeron, Quel'thalas, Dalaran / Gilneas) and South (Stormwind, Ironforge, Kul Tiras) are one team (`TeamSetup.Alliance`), the Thandol rocks are gone, the **Imperial Tax** (South -> North) runs. Garithos games use WL's default North / South teams instead -- no tax, no Defias, no dissolution. The Thandol vote is retired.
- **Lore anchor**: the first Alliance of Lordaeron broke apart over Terenas' levy for the internment camps -- Gilneas, Stromgarde and Quel'thalas refused to pay.
- **Dissolution -- first trigger wins**: D2 tax vote passes · Lordaeron's HQ falls · the Lich King's Ascension · Archimonde consumes the World Tree. Then the Great Alliance becomes the North Alliance, the payers form the South Alliance; every coin paid north bought nothing.
- **D2 tax vote**: human payers decide by majority (one human alone decides; two humans must agree; tie = keep paying), bots abstain; an all-bot South rolls once. Opens at turn 10, can be called again every 5 turns. The North doesn't vote.
- **Defias**: neutral hostile spawns near Stormwind's CPs every X minutes, no XP; stop with the dissolution.

**Announcements** (drafts):

| Event                | Announcement                                                                                                                                       |
|----------------------|----------------------------------------------------------------------------------------------------------------------------------------------------|
| tax vote passes      | "The southern kingdoms refuse to pay another coin for the north. The Great Alliance is no more."                                                   |
| Lordaeron's HQ falls | "The capital of Lordaeron has fallen, and the Great Alliance dies with it. Every coin the South sent north bought nothing but ashes."               |

(Stormwind / Ironforge / Kul Tiras individual lines from earlier drafts can be reused as flavour if the vote shows who voted.)

---

### 8. Slots

#### P10 Lordaeron -- pick D1: Arthas or Garithos

**Arthas games** (WL as is, plus the Great Alliance):
- WL's **"The Culling"**: Stratholme falls and "Line of Succession" is not done -> Arthas joins the Scourge.
- WL's **"Line of Succession"** (Arthas lvl 10 + Howling Fjord): King Arthas, can't permanently die. End goal: **Kingdom of Man** (WL).
- **Scarlet Crusade** = WL's research restart at Tyr's Hand (D14). Hero Saidan Dathrohan -- the man Balnazzar impersonates.
- Lordaeron's HQ falling breaks the Great Alliance.

**Garithos games** (meme, reference: Executor N'ral's playlist "Garithos Takes Over the Human Campaign"):
- **Lore anchor**: Grand Marshal Othmar Garithos, last commander of Lordaeron's resistance, xenophobic ("The only good non-human is a dead non-human."), arrested Kael's elves for treason. His army: humans and dwarves.
- **Divergence**: Terenas keeps Arthas at court and gives the plague to the Grand Marshal.
- **No fallback** -- the gamble. No Scarlet Crusade can exist, so the Legion never gets its puppet (Garithos' people are nobody's puppet).
- Garithos = main hero, buffed (*open*, `docs/history/TODO-archive.md`: a stronger Garithos with the 24p Dark Knights). Detheroc cannot be revived (his death freed Garithos' men in *Dreadlord's Fall*).
- **The campaign chain**:
  1. **Shores of Northrend** (reuses WL's quest): Mal'Ganis slain, Frostmourne refused (bark).
  2. **The Well of Eternity**: Garithos channels at the World Tree (shared box) -> empowered.
  3. **Empowered Garithos reaches Northrend** -> the **Empire of Mankind** forms: every human and dwarven faction of North and South joins (dwarves stay in his army). End goal crown. Announcement: "The kingdoms of men and dwarves kneel to the first Emperor of Mankind. The elves are not invited."
  4. **Victor over the Scourge** -> claims the Helm of Domination (shared box) -> **D11 wear or shatter**: wear = Lich King Garithos, undead serve the Empire (Ebon Blade: "Technically human."); shatter = all Scourge undead die, the free Forsaken survive.
- **D10 Treason!** (Lordaeron lost > 2 CPs -- the elves clearly didn't help enough; bots always): Quel'thalas becomes a rogue nation, no compensation. Also fires when the Empire forms.
- **The Coronation**: capital lost and retaken -> King Arthas is crowned and fights murlocs forever (invulnerable, nobody dies). Once Lordaeron is eliminated he becomes attackable; if the Scourge kills him, it gets Arthas.
- **Barks**: "The only good non-human is a dead non-human." (faction eliminated, verified) · "Die, mongrel!" (enemy hero dies near Garithos, *open*: source) · "Garithos... I'm starting to hate that man." (Kael, when Treason fires, real TFT line).
- Gilneas in the Empire: "Imperial Hounds" announcement -- man's best friend, on a very short leash.

#### P3 Quel'thalas

- **D3 Keep or defect** -- when Sylvanas is slain by the Scourge (lore: Arthas killed her and raised her as a banshee).
  - keep: the Scourge gets Sylvanas as a banshee hero.
  - defect: the human plays the **Forsaken** in P3 (Lavender) as an enslaved puppet on the Scourge's team; Quel'thalas moves to a free slot as a bot (Teal).
  - 0.54 (maintainer): Sylvanas is lost to Quel'thalas either way. Bots always defect (one player becomes two). No time window: the decision stays open. The Forsaken start in Northrend near Drak'Tharon (2968, 17655; safe, not lore) with Sylvanas as a banshee hero, an altar and builders, and grow quest by quest into a full faction; breaking free (D4) turns her into the Dark Ranger and frees more of the tech tree; the last quest takes Lordaeron City as Undercity.
- **Fallback: Sunfury** (HQ: Silvermoon Palace lost -- 0.53, maintainer): Kael leads the survivors to Netherstorm. Team: Outland while the Black Citadel stands under the Illidari, then the Horde, otherwise own team (lore: the blood elves joined the Horde after Illidan).
- **Garithos games -- rogue nation** after Treason: **D16** join the night elves (Kalimdor, any time -- the Highborne come home after ten thousand years) or the South (once Lordaeron is gone; bark "Selama ashal'anore!").
- **0.84.0**: Sunfury stays Quel'thalas' fallback (the only slot it fits: canon, Kael's elves served Illidan in Outland
  while Lor'themar still held Silvermoon; it cannot be a start faction -- the pure Sunwell exists at the start).
  **Kil'jaeden** ("The Deceiver") can only be summoned while Sunfury is on its own starting team (Outland / alone), never
  as a conquered vassal; summoning him ends the Legion's temptations (section 17). No roster swap (they serve whoever
  feeds their addiction).

**Forsaken** (P3 human, Lavender):
- **D4 break free**: from the civil war on (lore: Sylvanas broke free when the Lich King's grip failed, in the Plaguelands civil war). Latest: automatic when Lich King Arthas dies. May also stay with the Scourge.
- Free Forsaken: Horde if it exists, otherwise own team -- meant to be hard. Quest "The Throne of Lordaeron" (take Lordaeron City -> Undercity).
- **0.84.0 (maintainer)**: the Forsaken stay the one liberation exception. Their seat while they do not hold the
  Undercity is **Howling Fjord** (Vengeance Landing; the code uses Icecrown Citadel today -- TODO N69). **Varimathras**
  joins their roster (lore: he swore himself to Sylvanas in The Frozen Throne and betrayed her at the Battle for the
  Undercity). Only once free ("Free Will") can they be tempted: **D21 Varimathras' coup** -- Accept: he overthrows
  Sylvanas, the Forsaken join the Legion's team, Sylvanas goes into **exile** and returns when a good team conquers
  them; Refuse: Varimathras defects to the Legion (it gains him as a hero). Section 17.

#### P8 Dalaran

- **Fallback: Theramore** (WL's, as is). *Open* (`docs/history/TODO-archive.md`): Jaina's Sanctum conquerable; Jaina stays allied to her
  conqueror. D6 and D7 are superseded (section 14).

#### P10 Lordaeron -- fallback Gilneas (built; to be replaced, 0.84.0)

- **Fallback: Gilneas** (0.85): the survivors flee behind the Greymane Wall; North Alliance, conquered through Gilneas
  City (mercy text). Lordaeron's other fallback stays WL's Scarlet Crusade. Garithos games: the P10 section above
  (*open*; it says "no fallback" -- the gamble).
- **0.84.0 (maintainer)**: Lordaeron -> Gilneas and Scarlet -> Gilneas go -- the cause contradicted the lore (Greymane
  built the wall to keep Lordaeron's refugees OUT). Gilneas becomes **Kul Tiras'** fallback (P23 below). Lordaeron keeps
  **only the Scarlet Crusade**, now **guaranteed**: if Tyr's Hand is lost before WL's research, the Crusade rises at
  **Scarlet Harbour** (the Crimson Cathedral, TODO N7) -- trigger proposal: the old Gilneas trigger (Tyr's Hand,
  Capital Palace, Stratholme Castle lost). Since a fallback has no fallback, the Crusade becomes a **conquered vassal**
  (seat: Tyr's Hand or the Crimson Cathedral, *open*). Its evil-master roster: Saidan Dathrohan unmasked as
  **Balnazzar** (a real hero change); while it is free, the Legion may tempt it (D22). TODO N62.

#### P2 Stormwind / P5 Ironforge / P23 Kul Tiras

- **P2 Defias Brotherhood** (0.85): the Deadmines, sworn to whoever holds them (undefeatable).
- **P5 Dark Iron of Shadowforge** (0.86 / 0.87): Shadowforge, sworn to whoever holds the Throne Room (undefeatable).
- **P23 Kezan Enterprise** (fallback, own team). End goal: **acquire 20,000 gold** (confirmed, 0.59).
- In Garithos games all three join the Empire of Mankind when it forms (*open*, with the Garithos path).
- **0.84.0 (maintainer)**:
  - **P23 Kul Tiras -> Gilneas** (replaces Kezan). Lore anchor: both kingdoms left the Alliance and closed themselves
    off. Divergence: Genn kept Lordaeron's refugees out, but when Boralus burns he opens his harbour to a navy. Team:
    Kul Tiras' (South). Roster swap: Genn Greymane (good master) / Lord Godfrey (evil master; he betrayed Genn in
    Cataclysm) -- **name only** (the "King of Gilneas" hero has a human king model). TODO N57.
  - **Kezan Enterprise** becomes the **Orcish Horde's** fallback under the name **Bilgewater Cartel** (P1 below).
  - **P2 Defias** and **P5 Dark Iron** stay; **no roster swap** for either (bandits serve whoever pays; the Dark Iron are
    bound by the Mercenary Charter -- Ragnaros enslaved them for about two centuries, they are used to kneeling; no
    Moira model exists). The Dark Iron get an extra reward when they slay Ragnaros (P17 below).

#### P12 Druids

- **Fallback: Furbolgs** (0.86): Timbermaw Hold (void den), sworn to whoever holds Nordrassil (undefeatable).
- **0.84.0**: stays (built). Good master: the **Timbermaw** (`Nafien`); evil master: the **Deadwood** (Felwood's
  fel-corrupted furbolgs -- renamed **Chieftain Bloodmaw** + unit tint).

#### P19 Sentinels

- **Fallback: the naga of Azshara** (0.84): Nazjatar (void dungeon), sworn to whoever holds the Eternal Palace.
- Maiev (fallback / D8 The River) is on hold (0.87.0); the announcements are kept in section 14.
- **0.84.0 (maintainer): the Sentinels' fallback becomes the Satyrs of Satyrnaar** (built; new small faction); the naga
  go to the Black Empire (P13). Lore anchor: Xavius and the Highborne who became satyrs; Satyrnaar stands in Ashenvale,
  the Sentinels' own land -- the Sentinels were the wall that kept the satyrs in, and when they fall the satyrs fill
  the room.
  - **Satyrnaar** (`Events/SatyrnaarEvent.cs`): keeps working for the Legion / the Black Empire, but belongs to
    **whoever holds Felwood (`n07C`, `SatyrConfig.SeatCp`)**; the main building **cannot be destroyed**. When the satyrs
    spawn they get Satyrnaar and serve Felwood's holder (their conquest seat) -- an early claim picks their future
    master.
  - **Buildings** (`?Za?` copies of stock WC3 corrupted Night Elf buildings, no import): Corrupted Tree of Life -> Tree of
    Ages -> Tree of Eternity (`eZo0`, `eZo1`, `eZa2`), Corrupted Moon Well (`eZa3`, food), Corrupted Ancient of War (`eZa4`,
    production), Corrupted Ancient Protector (`eZa5`, tower); altar: Satyrnaar itself; worker: Corrupted Wisp (`nZa1`).
    No lumber cost.
  - **Units / heroes**: the five satyrs of the event (Trickster, Shadowdancer, Soulstealer, Hellcaller, Shadowmancer),
    Xavius (`HZn0`), and the two Dire Maul satyr lords **Alzzin the Wildshaper (`OZa1`)** and **Zevrim Thornhoof (`UZa6`)**
    (no Peroth'arn -- not a satyr and already `nZq1`).
  - **Core loop "Corrupt the Forest"**: ONE carrier, **Xavius** ("Corrupting Presence" `AZa1`, a code-driven toggle on
    `ACim`: while on, living trees around him are corrupted in small batches; bots: always on). Every **100 corrupted
    trees give 10 lumber** (lumber = tech points; nothing else in the map harvests lumber). No purification. Most trees in
    this map are **doodads** (about 4,700 living forest trees, pre-indexed by `tools/shattered-legacies/content/
    gen_satyr_trees.py` into `SatyrTrees.g.cs`, Teldrassil's 65 first): a doodad cannot be removed or swapped at
    runtime, so a corrupted doodad tree **stays green** -- only the ground under it turns to a tile already in the map,
    Outland Dirt (`Odtr`) or Outland stones (`Olgb`) (`SetTerrainType`), plus a short burst effect (no permanent effect
    per tree, and NOT WC3 blight). The few real **destructable** trees (`ATtr`, `LTlt`, `VTlt`, `FTtw`, `ZTtw`, `NTtw`)
    are replaced by a corrupted tree. *Open* (0.85.0, `docs/TODO.md` N61b): whether green trees on fel ground look
    acceptable; the cheap test is `SetDoodadAnimationRect` with one of the tree model's animations.
  - **Quest** (master-neutral): reach **Shaladrassil** (Val'sharah, the Broken Isles) -- reward: Corrupted Ents as
    fighting units (lore: the Nightmare corrupted Shaladrassil). **Teldrassil**: no quest (too easy to reach); a channel
    ability that corrupts many of its trees at once (a one-time lumber burst; *default*).
  - Roster swap: **bound** satyrs under a good master (shackled, weaker -- an untrusted ally), **unleashed** under an
    evil one (name + tint). Rejected: corrupting a world tree as a goal.

#### P1 Orcish Horde / P6 Tauren Tribes

- **D12 Found the Horde** when Archimonde dies (*open*; lore: after Hyjal the pact ended and Thrall's people went
  their own way).
- **P1 fallback: the Zandalari** (0.80; trolls only since 0.87.0): Zuldazar, sworn to the conqueror (`HordeRoute`).
- **P6 fallback: the Centaur Khans** (0.85): Thunder Bluff and the khans' huts, sworn to whoever holds Thunder Bluff.

**0.84.0 (maintainer)** -- the Horde gets a third start, the orcs get goblins, and the Legion can open a chain:
- **P1 fallback: the Bilgewater Cartel** (Kezan Enterprise renamed; replaces the Zandalari). Lore anchor: the Bilgewater
  goblins joined the Horde; goblin sappers and zeppelins served the Horde in WC3; Ratchet is Gazlowe's goblin port.
  TODO N58.
  - **Before the fall** (replaces the orcs' Darkspear event "The Darkspear Trolls"): reach **Ratchet** -> Gazlowe and a
    small goblin outpost (same event mechanic as the old Echo Isles rescue and the Tauren's ogre events). Follow-up
    quest **"Trade with Kezan"**: a zeppelin trader flies between Ratchet and Kezan; **while the orcs hold Kezan, every
    finished run pays gold** (it can be shot down).
  - **The orcs' troll units go to the trolls**; the orcs get goblins **function for function** from the Kezan roster:
    Headhunter -> Gunner (`hZk2`), Witch Doctor -> Alchemist (`oZkg`; no healer replacement for now), Batrider -> War
    Zeppelin (`hZk5`, without "Oil Consumer"), Vol'jin -> Gazlowe (`NZk3`), Voodoo Lounge -> Kezan's Voodoo Lounge copy
    (`oZkb`) or Trading Center (`oZkj`), Witch Doctor Adept Training -> Alchemist Training (`RZk1`).
  - **The fallback**: Kezan itself is won through a **quest**; the **20,000-gold** end goal stays; special abilities
    later. Roster swap: Gazlowe (good master) / Gallywix (evil master) -- name + model. Seat: Kezan (*open*: if the orcs
    still hold Kezan when they fall, it passes to Orgrimmar's conqueror -- no accidental liberation).
  - **D18 the Burning Blade** -- the orcs' one alternative, a Legion temptation (lore: the Burning Blade cult in
    Durotar; Grom and Mannoroth's blood). Accept: the orcs join the Legion's team, **Thrall** is permanently replaced by
    **Neeru Fireblade (`OZa3`)** (Burning Blade warlock, no exile, `"The World-Shaman"` fails if incomplete), and the
    **Horde chain** opens (section 17): the Tauren (D19) and the trolls (D20) react. If the orcs are conquered instead,
    the chain stays shut.
- **P6 Tauren**: Centaur stay their fallback. **D19**: only as a reaction to D18, they may join the **Night Elves**
  (Elune; lore: tauren and night elves stood together at Hyjal) -- never at the start, so they do not leave the orcs
  at once. They get an **ogre hero instead of Rokhan** (Rokhan goes to the trolls; candidate: Mok'Morokk, a Stonemaul
  ogre leader -- to be verified). TODO N72.
- **No Pact of Hyjal** for now (a Horde / Night Elves truce at the start was discussed and set aside).

#### P9 Trolls (0.84.0, new start -- built; the start area needs a new concept, 0.85.0)

- **Lore anchor**: the Zandalari tried to unite all troll tribes (Cataclysm, Mists of Pandaria); Vol'jin refused.
  **Divergence**: what if Vol'jin answered the call -- the Darkspear become the heart of a reunited troll empire that
  stays in the Horde. Big goal: reunite all trolls (the existing quests). TODO N59.
- **Team**: Horde (the third member -- the Horde's two-front problem). **Slot**: P9 (a player slot since the 0.84.0
  code, section 3).
- **Start**: retaking the Echo Isles from **Zalazane** (Vol'jin's canon fight) is the start quest, so the trolls start
  beside them -- candidate: **Sen'jin Village** on the Durotar coast (the map has the unused region
  `Zandalari_Echo_Unlock`; *open*: room for a start base).
- **Quests**: (1) retake the Echo Isles; (2) **"The Zandalari Envoy"** (text only, no envoy unit): reach Zandalar ->
  Rastakhan, the dinosaurs and the golden buildings; (3) the existing troll cities -- Zul'Aman, Zul'Drak, Zul'Farrak,
  Zul'Gurub -> "The Empire Reborn".
- **Buildings**: the Zandalari tree; the Echo Isles' preplaced buildings are replaced at the start by their Zandalari
  counterparts (like Kezan's id pairs).
- **Roster**: Vol'jin (`Orkn`, the leader -- the orcs lose him), Rokhan (from the Tauren), the Headhunter, Witch Doctor,
  Batrider and Voodoo Lounge (from the orcs, with their upgrades), the Zandalari units, Rastakhan (with Zandalar), Zul.
- **Fallback: soft, to itself** -- lose the mainland and the trolls carry on from Zandalar (like Dalaran -> Theramore);
  Zandalar must be conquerable as their last seat.
- **D20 Zul's path** (a reaction, offered by the Black Empire only when the Horde's alliance breaks, i.e. after D18):
  Refuse = stay -- **Vol'jin becomes Warchief of the true Horde** (lore: the Darkspear Rebellion and Vol'jin as Warchief,
  Mists of Pandaria). Accept = the trolls join the Old Gods: **Vol'jin goes into exile, Zul leads** (lore: Zul served
  N'Zoth), and **Hakkar** can be **summoned** (a ritual at Zul'Gurub; a strong hero, like Arthas; never together with
  Vol'jin). Conquered by a good team: Hakkar is bound again (lost), Vol'jin returns. Model: the 24p hero "The Soulflayer"
  (`U023`, its model `Hero_Executus.mdl` is already imported), made bigger.

- **Built (0.84.0 code, `Timelines/Factions/Zandalari/TrollStart.cs`)**: the trolls start at **Sen'jin Village**
  (-8832 / -4928): a Great Hall, 4 gatherers and Vol'jin; Sen'jin's preplaced buildings become Zandalari ones; the
  **Echo Isles** (CP, 15 gold, the island just east) are Zalazane's hostile camp -- the start quest "Retake the Echo
  Isles".
- **0.85.0 (maintainer's first playtest)**: the start works, but the concept does not yet:
  1. **No room for CPs.** Distances from the start: Echo Isles 1,480, Durotar 1,660 (orcs), Ratchet 2,030 (the orcs'
     Bilgewater quest), Dustwallow Marsh 2,390 (the Tauren's Stonemaul quest), Alcaz Isle 3,820, Nazjatar 3,840. Every
     CP within reach belongs to someone else's start or quest. The map's CPs stand about 2,500 apart (median nearest
     neighbour of 195 CPs; 10 % are closer than 1,800, the closest pair 1,300), so **no new CP fits on the Sen'jin
     peninsula** -- it would sit within 1,700 of two others.
  2. **Too little terrain**: the peninsula holds one base; the trolls meet the orcs' and the Tauren's ground at once.
  3. **The start quest is next door** (Zalazane's island is 1,500 away): it is done in the first minute and opens
     nothing to explore.
  4. The start area's units were not paused during the opening cinematic (`StartArea.Take` -> `Rescue` unpauses):
     **fixed 0.85.0**.
- **Free space (measured 0.85.0)**: the open South Sea between Alcaz Isle, Kezan, Theramore and Zandalar's north tip
  (no CP there) is the largest CP-free water near the Horde: around -5250 / -11000 every CP is at least 3,600 away.
  Two island CPs fit with at least 3,300 to every CP, to Theramore's city and to each other -- e.g. **-5400 / -11500**
  and **-2200 / -10300** (`map_query.py`, the 195 CPs of the main map). Room for **two, at most three CPs**. Both spots
  are first candidates: the first lies just north of Zandalar's empty north tip, the second off Kezan's south-west
  coast -- the real layout keeps deep water to both (unless the chain is meant to reach Zandalar on foot). Zandalar's
  north tip itself is land without a CP (around -4500 / -12000; Nazmir 2,700 away): one CP could go there with no
  terrain work at all.
- **0.85.1**: option A built as part of the new layout ("Map layout 0.85.1" below; the start stays at Sen'jin for now,
  Zalazane still holds the Echo Isles CP -- moving him to the outer island is TODO N77). The options as discussed:
  - **A -- the Echo Isles become an island chain (proposal, recommended).** Sculpt two or three islands into that sea
    (a terrain script like `terrain_081.py`'s Scarlet Harbour: hills, a beach, shallow fords), linked to the Echo
    Isles by **shallow water east of Alcaz Isle** (through the open sea, away from the Dustwallow coast); **deep water
    stays** between the chain and Zandalar, Kezan and Theramore (ships stay the way there, so no early land clash). The trolls **start on the Echo Isles** -- lore: after
    the Third War the Darkspear lived on the Echo Isles (the preplaced Darkspear Hold already stands there); Sen'jin
    Village is their mainland village (kept, no CP). **Zalazane holds the outermost new island**, so the start quest
    is a march over the fords, not a minute's walk; retaking it gives the first new CP, the second island the other.
    Lore names for the new islands -- *to verify*, I am not certain of the exact WoW names: the Cataclysm Echo Isles had
    the Darkspear Training Grounds, Zalazane's Fall, Bloodtalon Shore (raptors) and Spitescale Cavern (naga --
    fits the naga next door at Nazjatar); Reign of Chaos calls the trolls' old home in the South Seas the Darkspear
    Isles. Work: the terrain script, regions, the CP units, the start moved, `gen_routes.py` / `gen_lanes.py` /
    `gen_ai_data.py` again, the ship lanes and `ShipyardBanZonesSetup` checked, `AiConfig` early quests.
  - **B -- a gated dungeon** (like Deepholm or Azjol-Nerub in the map's void): adds CPs but no room at the front, and
    no troll dungeon fits Durotar's lore. Only as an extra (e.g. Spitescale Cavern as a small naga cave on option A's
    chain).
  - **C -- a bigger map**: the playable area is 410 x 446 tiles of WC3's 480 x 480 maximum. New room only appears at the
    map's outer edges, far from Durotar; room in the middle means moving every coordinate (`Regions.g.cs`, `AiConfig`,
    the route graph, hundreds of positions in code). Not worth it.
  - **D -- scale everything down so the map looks bigger**: no. The engine fixes the tile size (128), the cliff steps
    and the pathing footprints of buildings, trees and doodads; only models, speeds, ranges and areas could shrink, for
    thousands of objects, and units would still collide at their old size.
  - **E -- later first contact (cheap, combines with A)**: WL's removable rocks (`RockGroups`, "edges closed while
    rocks stand") on the new fords, opened at a turn.

#### P4 Scourge

- **D5 Civil war -- "Exile of the Dreadlords"** (from turn 15, bots always): the Scourge breaks from the Legion -> own team.
  - push: the **Legion's Tithe** (tax task, rate grows) ends;
  - pull: the **Ascension is gated** behind the civil war (WL's "The Ascension": Arthas lvl 12 + channel on the Frozen Throne) -> Arthas claims the Helm -> Lich King Arthas (end goal).
  - the civil war also opens D4 (Forsaken) and D13 (Grand Crusader).
- In Garithos games the civil war is possible too (Kel'Thuzad leads); the Ascension then needs Arthas from the Coronation path.
- **Fallback: Knights of the Ebon Blade** (0.80): Acherus, sworn to whoever holds Icecrown Citadel (undefeatable).
  *Open* (`docs/history/TODO-archive.md`): a flying Acherus.
- **0.84.0**: the Scourge gets the Ebon Blade **before** it falls -- Acherus and one death knight (proposal: Thassarian,
  through a Scourge quest "The Lich King's Knights"), so the switch is seamless (TODO N71). No roster swap: Thassarian,
  Koltira, Nazgrim and Thoras Trollbane served the Lich King and later both sides.

#### P24 Burning Legion

- **HQ**: all Argus CPs; while the Legion controls Archimonde, Archimonde replaces that rule.
- Archimonde can consume the World Tree (shared box; in Arthas games this also breaks the Great Alliance).
- **Fallback: the Draenei** (0.80; flying since 0.87.0): the Exodar, conquered through its bridge.
- **D13 The Grand Crusader** (after the civil war, Arthas games): forces the Scarlet Crusade into the Legion team -- Balnazzar's mask slips.
- **Puppets in the Legion team**: Corrupted Scarlet Crusade, Fel Horde (if the Legion beats the Illidari). Jaina
  (turncoat) and the Man'ari draenei are superseded (section 14).
- **Argus**: the portal is one-way; a non-Legion hero channels at its site to make it two-way (*Beyond the Dark Portal*: the Alliance went through the enemy's own gate).
- **0.84.0 (maintainer)**:
  - The **Draenei** stay its fallback ("with the hunter gone they can land"; the Exodar can start anywhere). Evil master:
    the **"The Naaru" hero (`H09M`) darkens** (lore: M'uru drained by Kael's elves became Entropius) -- a real hero
    change; Velen stays.
  - The Legion holds a **temptation slot** (section 17): it tempts the orcs (D18), the Forsaken (D21) and the Scarlet
    Crusade (D22) -- **one target at a time**; the slot frees when the tempted faction is beaten. It may tempt only
    **while it controls Kil'jaeden** (an immovable hero from the start, TODO N53 / N67); when Sunfury summons Kil'jaeden
    ("The Deceiver"), the Legion loses its temptations -- the light link between the Legion and Outland.
  - D13 / "Puppets in the Legion team" above: replaced by D22; the Fel Horde does NOT join the Legion (P16 / P7 below).
  - **Magtheridon**: the Legion can free him by a quest (he is chained at the Black Citadel, P16 below) -> a Legion
    hero.

#### P16 Illidari / P7 Fel Horde

- **Illidari** HQ: the Black Citadel. Magtheridon is enslaved by the Illidari.
- **Illidari fallback: the Ashtongue Deathsworn** (0.63, maintainer; a **full** turning point -- a faction of its own,
  not a light one). Akama's redemption arc.
  - **Trigger:** the Black Temple (`o00F`) destroyed. It stays WL's building and is never renamed (other factions'
    quests need it destroyed); where it stood rises the **Temple of the Deathsworn** (the fork's own type,
    indestructible, the Ashtongue's production centre).
  - **Allies -- the conquest rule** (a reusable building block, meant for most evil factions later: they are
    conquered instead of defeated): the Ashtongue belong to the TEAM of whoever destroyed the Black Temple, then of
    whoever holds the Black Temple's CP (`n00I`). The old team's alliances are removed. Anti-abuse: the Ashtongue
    taking the CP themselves changes nothing; a later conquest by another player switches them again.
  - **The sites** (0.64) -- Shattrath, Halaa (the original map's "Halaar" is a typo), Telredor (placed at
    Zangarmarsh), Oshu'gun -- become the Ashtongue's at once, whoever holds them, and indestructible: FEL-TAINTED
    buildings without buttons. Halaa / Shattrath are conquered (WL's capital capture), not destroyed, before; one that
    is gone anyway is built again.
  - **Purification (0.64):** SHATTRATH is the node. Every 8 s it draws up to 50 mana from each own / allied unit within
    1,500 (160 in all -- many units at once, slower; a mana-burn beam to each), +2 per second by itself, while
    Ishanah's Purify (autocast) is on. Its mana pool IS the purification of the current step (no regeneration, its
    maximum = the step's cost). The order: Shattrath 2,000, Halaa 2,400, Telredor 2,400, Oshu'gun 2,600, the temple
    itself 2,600 = 12,000 -> 10 minutes with perfect mana. While mana flows the current site shows the Obsidian
    Statue's replenish at the size of the bubble, a shield bubble (not at Shattrath -- it has its own; gone when the
    step is done) and a ring of healing-light pillars. Each step done: the tainted building becomes the purified one --
    it trains its units and researches its techs (Shattrath: Luminarchs, Vindicators, weapons, armour, the Luminarchs'
    training; Halaa: Elekk Knights; Telredor: Rangari; Oshu'gun: Elementalists and their training). Every site has a
    quest with a map marker.
  - **Ishanah**, High Priestess of the Aldor, stands next to Shattrath: no move ability, invulnerable until Karabor is
    restored; then a free Ishanah (level, skills, items kept) without Purify.
  - **Final goal "Restoring Karabor to the Light"** (the fifth step: the temple itself): the Temple of the Deathsworn
    becomes the Temple of Karabor (trains Xi'ri the naaru), Ishanah is free, the faction is called **Karabor**.
  - **Start:** the Temple of the Deathsworn trains Defenders, Deathsworn and Seers; the Draenei Hut (Illidari) its
    techs; Akama.
  - **Food (0.64):** 30 from the temple, +6 for every Outland CP their team holds.
  - **Gold:** 10 per minute for every Outland CP their team holds -- they profit from defending their allies' land.
  - **Units:** the Illidari's draenei (Akama -- the same unit, levels kept -- Deathsworn, Seers, Draenei Huts) and the
    24p draenei as their own copies (distinct from WL's Exodar). Illidan is gone for good; naga and demons are not
    theirs.
- **Sunfury is no longer the Illidari slot's pick** -- it becomes Quel'thalas' fallback (a full turning point to WL's Sunfury faction).
- If the **Legion** beats the Illidari, Magtheridon is unleashed and the **Fel Horde** joins the Legion. Otherwise the Fel Horde stays where it is.
  **0.84.0: replaced** -- no Fel Horde team flip (its base stands in front of the Illidari: a flip hits Illidan from his
  own front line, he has no other allies there, and "only after Illidan is dead" never triggers because the Fel Horde
  dies first).
- **Fel Horde fallback: the Dragonmaw Clan** (0.80; dragons since 0.87.0): Dragonmaw Port, sworn to the conqueror
  (undefeatable). **Out of date**: since 0.83.0 the Fel Horde's fallback is the **Ethereals** (Aeris Landing, Oshu'gun;
  `docs/FEATURES.md`, "Timelines" 0); the Dragonmaw are Twilight's Hammer's fallback.
- **0.84.0 (maintainer)**:
  - **Fel Horde -> Ethereals stays** (the link: a power vacuum in Nagrand). New: the Ethereals appear **before** the fall
    through a neutral quest, **"The Consortium's Contract"** (any faction, one holder at a time): slay **Dimensius**
    (stronger, spawned as a boss like Yogg-Saron, a level 12 hero required), hold Halaa, bring a hero to Aeris Landing
    -> the Consortium's crystal caravans run for the holder; they can be raided, losing Halaa suspends the contract,
    and it ends when the Fel Horde falls. TODO N65.
  - **Magtheridon** is no longer the Fel Horde's hero: he is **chained at the Black Citadel** (a divergence for the look
    -- in lore beneath Hellfire Citadel), next to the planned chained Illidan (TODO N19). He **cannot be slain** and
    stays chained unless the Legion frees him. The Fel Horde's quest "The Citadel" keeps its mechanics but gives a
    **tanky hero of another race** (no pit lord ever served Magtheridon): proposal **Warbringer O'mrogg**, the
    two-headed ogre of the Shattered Halls (Kargath's part of Hellfire Citadel), with the stock two-headed Ogre Magi
    model scaled up and tinted. TODO N70.
  - **Illidan** (planned, maintainer): chained at the Black Citadel; freed by the Druids (he joins their roster) or his
    powers extracted by the Sentinels / Maiev (Maiev becomes a demon) -- TODO N19 moves from the Black Temple's cage to
    the Black Citadel.
  - **Outland is not tempted** (too much pressure on the Alliance teams).

#### Old Gods: P13 Black Empire / P17 Ahn'qiraj

- **Black Empire fallback: the Harpies** (0.85): Stonetalon, sworn to the Black Empire's slayer, then to whoever holds
  Stonetalon Peak (undefeatable). *Open* (`docs/history/TODO-archive.md`): the broodmother; Twilight as a sub path.
- **Ahn'qiraj fallback: Skywall** (0.85): the Lost City and the Vortex Pinnacle, sworn to C'Thun's slayer, then to
  whoever holds the Vortex Pinnacle. Skywall is itself a fallback: no fallback of its own (the Hourglass shows an info
  row).
- Old Gods flavour: they win through other people's falls. Later candidates: Emerald Nightmare, Druids of the Flame.

**0.84.0 (maintainer)**:
- **P13 Black Empire -> the Naga of Azshara** (moved from the Sentinels; replaces the Harpies). Lore anchor: Azshara is
  N'Zoth's queen; when he falls she looks for new ways and new allies. Nazjatar and its seat (the Eternal Palace) stay;
  the trigger becomes N'Zoth (`U01Z`). No roster swap (Azshara leases her people to anyone). TODO N60.
- **The Harpies are removed** as a faction (they were only Black Empire's fallback, never a start faction). The
  **Broodmother** (`HarpyBroodmother`: corpse-fed eggs) stays as a **quest reward** that boosts a faction's forces --
  placement *open* (proposal: a neutral quest in Stonetalon, "kill the harpy matriarchs").
- **P17 Ahn'qiraj -> Skywall stays**, with a better hook: the elemental lords were the Old Gods' lieutenants; when
  C'Thun falls, the bond passes to whoever broke the master. TODO N63.
  - **Firelands content leaves Skywall**: Ragnaros (Lord of the Firelands, `U02K`), the Core Hound (`n0CG`), the Fire
    Wyrm (`n0CF`) and their upgrades go; the **Efreet stays** (a genie of Uldum). The quest "Emissary of the Firelands"
    becomes the emissary of something else (*open*).
  - **Southern bases as pre-fall seats**: the **Vortex Pinnacle** (air units) and the **Lost City of the Tol'vir**
    (proposal: Djinn, Animated Armor) can be conquered before the fall; their holder gets free units every 3 minutes;
    when Ahn'qiraj falls, Skywall serves the Pinnacle's holder.
- **The Fireland Invasion goes to the Old Gods** (it was Skywall's quest in WL; owner *open*: Ahn'qiraj -- already the
  invasion's secondary faction in WL's code -- or Twilight's Hammer, canon in Cataclysm). TODO N64.
  - It **always** happens: from turn 8 if researched, **at turn 15 at the latest** (WL: turn 10).
  - **Ragnaros comes with it** as a hero that is **not controllable**: he walks an attack path from the Sulfuron Spire to
    the World Tree. Permanent death for his controller; on death: "Ragnaros is driven back into the Firelands".
  - The **Sulfuron Spire trains Core Hounds and Fire Wyrms** for the invader.
  - Slaying Ragnaros drops **Sulfuras** -- everyone's reward. The **Dark Iron** also get Core Hounds and Fire Wyrms.
  - No "who comes first" with WL's Blackrock summon ("Lord of the Firelands"): the invasion always brings him (built:
    WL's pedestal quest is no longer registered; the bot's Ragnaros mission tolerates the missing pedestal).
  - **Built (0.84.0 code, `Events/FirelandInvasionEvent.cs`)**: the owner is **Ahn'qiraj** (research at the Temple of
    Ahn'Qiraj from turn 8, a bot researches at once; turn 15 launches it anyway). **If Ahn'qiraj is defeated by then, the
    invasion still comes at turn 15 for Neutral Aggressive** -- Ragnaros and the Spire's units march on Nordrassil
    without an owner (*decided* 0.85.0: fine).
- **P20 Twilight's Hammer -> Dragonmaw stays** (*decided*: no better pairing exists, not even with a new faction).

---

### 9. Shared boxes

| Box                         | Claimants (first one closes it)                                   | Effect                                                                       |
|-----------------------------|-------------------------------------------------------------------|------------------------------------------------------------------------------|
| **World Tree consumed**     | Archimonde (channel) · Garithos (Well of Eternity) | Archimonde: breaks the Great Alliance (Arthas games). Garithos: empowered |
| **Helm of Domination**      | Arthas (Ascension, after the civil war) · Garithos (victor over the Scourge) | Lich King Arthas / D11 wear or shatter. When a Lich King dies, the Helm is free again |

---

### 10. End goals

Open for most factions. Known so far:

| Faction             | End goal                                 | Changes alliances |
|---------------------|------------------------------------------|-------------------|
| P10 Arthas          | Kingdom of Man (WL)                      | no                |
| P10 Garithos        | Empire of Mankind                        | yes               |
| P4 Scourge          | The Ascension (WL)                       | no                |
| P23 Kezan           | acquire 20,000 gold (0.59: hold it at once, on the scoreboard) | no |

---

### 11. Sudden death: The End Time (shared quest)

- **Lore anchor**: the Infinite Dragonflight unravels timelines; the bronze flight guards the true one. Shattered Legacies *is* a broken timeline -- the bronze dragons don't care who wins, only that someone does.
- **Trigger**: turn >= X and one of: stalemate; nothing decisive for Y turns; all fallbacks used up.
- **Phases**: Omen (announcement + countdown) -> the sands run out (every Hourglass of Fate shatters, rifts at contested CPs) -> resolution (hold the Caverns of Time for N turns, or most CPs when the countdown ends).
- *Open*: X, N, Y.

---

### 12. Backlog

- **Army of the Light** (lore upgrade for a Legion fallback) and the **Vindicaar** (second way to Argus -- hard for bots).
- **Naxxramas** (extra reward for a free Scourge).
- **The Four Horsemen** (raise enemy heroes) -- too strong, too much setup.
- **The Scarlet Enclave** (Ebon Blade vs the Scarlet puppet) -- breaks with the "wrong" victor.
- **Arugal's Folly** (a Gilneas worgen sub path) -- not reviewed. 0.84.0: Arugal's worgen are an option for Gilneas'
  evil-master roster (section 16).
- **Sylvanas' Knife** (Forsaken vs Garithos -- the TFT ending).
- **Emerald Nightmare / Druids of the Flame** (Old Gods corruption paths).

---

### 13. Open

- End goals for the remaining factions; what reaching an end goal does (Kezan's 20,000 gold: confirmed, 0.59).
- Rename lobby slots in `Info.json`.
- Sudden death numbers.
- Source / sound for "Die, mongrel!".
- 0.84.0 open points (details in `docs/TODO.md`, N57 - N76): the trolls' start area (P9 section, 0.85.0 options; the
  slot itself is built); the owner of the Fireland Invasion; the Scarlet Crusade's seat; Skywall's new emissary quest; the Lost City's levy units; the satyrs'
  two heroes; the Tauren's ogre hero; the furbolg names; the Fel Horde's new hero (O'mrogg?); what the Legion pays for
  an offer (section 18); the Broodmother's quest; the name of the alliance of desperation (TODO N55).

---

### 14. Superseded (0.87.1)

Removed from this file because a built fallback took the slot (`docs/FEATURES.md`, "Timelines" 0). One line each, so nothing is
lost; any of them can come back as a sub path or a quest.

- **P8 Dalaran / Gilneas pick** -- Gilneas became a fallback (0.76). Theramore "for both picks".
- **D6 Jaina's choice** at the Violet Citadel's fall: Stay (North, "Return to Dalaran") · Pact of Hyjal (Horde /
  Kalimdor) · Daughter of the Sea (South) · Turncoat (Legion, Garithos games: "I swear she is a demon").
- **D7 The Gates Close**: Genn reseals the Greymane Wall, Gilneas joins the South, Dalaran left behind.
- **P2 Valiance Expedition** / **P5 Dwarven Expedition** (Storm Peaks base, frost dwarves, "Secrets of Ulduar") and
  **D9** South fallback goes North; **Bolvar** as a Helm claimant, end goal Lich King Bolvar.
- **P12 Dream trees** (Twilight Grove, Seradane; South Alliance; trigger: Nordrassil falls).
- **P19 Maiev's Watchers** (Warden's Cage; quest "The Hunt"), **D8 The River**, **D15 The Triumvirate** (Man'ari
  draenei join the Legion). Announcements: "Ashenvale burns, and the Sentinels are no more. With nothing left to
  defend, Maiev Shadowsong clings to the only duty that remains: the Betrayer must not go free." · "Maiev Shadowsong
  has left Tyrande to the river. Let Ashenvale burn -- for ten thousand years she guarded the Betrayer, and she will
  not lose him for one more day."
- **P1 Frostwolf / Warsong pick**; **P1 Twilight's Hammer** fallback (Grim Batol, Old Gods team; end goal "The Hour of
  Twilight -- Deathwing returns"). Its code stays on hold (`docs/FEATURES.md`, "Timelines" 0).
- **P4 Ebon Blade "join the victor"** (now: conquered through Icecrown Citadel).
- **P24 Dreadlord Insurgents** (same team, crippled, dreadlords revive at a hidden lair).
- **P7 Mag'har** (Kil'sorrow Fortress; a trading post with 4 traders on fixed routes to Booty Bay / Fuselight; a quest
  for 4 on the road).
- **Old Gods fallbacks**: Skywall -> Earthen Ring / Ramkahen; Black Empire -> Xal'atath / Titan Watchers (and **D17 The
  Blade turns**, Xal'atath at the World Tree and in sudden death); Ahn'qiraj -> Brood of Nozdormu.
- Open items that went with them: the Dwarven Expedition's name; assets for the Earthen Ring, Brood of Nozdormu,
  Xal'atath, Mag'har; "Azshara's naga" (backlog, built in 0.84).

**Superseded by the 0.84.0 direction** (built, to be changed by the TODO items N57 - N75):
- **Lordaeron -> Gilneas** and **Scarlet Crusade -> Gilneas** (Gilneas goes to Kul Tiras; the Scarlet Crusade is
  guaranteed through Scarlet Harbour).
- **Kul Tiras -> Kezan Enterprise** (Kezan goes to the orcs as the Bilgewater Cartel; Kul Tiras gets Gilneas).
- **Orcish Horde -> Zandalari** (`HordeRoute`; the Zandalari become the trolls' start content and soft fallback).
- **Sentinels -> Naga** (the naga go to the Black Empire; the Sentinels get the satyrs).
- **Black Empire -> Harpies** (removed; the Broodmother becomes a quest reward).
- **Skywall's Ragnaros**, the Core Hounds / Fire Wyrms and "Emissary of the Firelands"; Skywall's Fireland Invasion
  (moves to the Old Gods).
- **D13 The Grand Crusader** (replaced by D22); the Fel Horde joining the Legion after the Illidari's defeat.
- **Magtheridon as the Fel Horde's hero** ("The Citadel" gives another hero).
- **Satyrnaar's claims** as they are (Legion quest; Black Empire only after the Legion's fallback): the satyrs' seat
  rule replaces them.
- **The Forsaken's seat at Icecrown Citadel** (Howling Fjord instead).
- Discussed and rejected (2026-12-15), kept so they are not proposed again: Draenei as the Sentinels' fallback (no
  cause), Wildhammer as a fallback (already merged into Ironforge), Drust / Drustvar for Kul Tiras (no assets),
  Pandaria, Quel'thalas -> Amani / Zandalari (Sunfury would lose its slot; the Zandalari assets are dinosaur-themed),
  Fel Horde -> Sunfury (one side in lore), Sunfury as a start or neutral faction, merging Illidari / Sunfury / Fel
  Horde, an earlier start with an independent Fel Horde, the orcs starting from the internment camps, a replacement
  hero for Ragnaros in Skywall, the satyrs corrupting a world tree, conquered factions playing their master's tech tree,
  hero locks through a repeatable quest, more than two alignments, a cap of "two accepted temptations per game",
  the Pact of Hyjal (for now), new factions from another assistant's proposal (Kvaldir, Shadow Council, Krokul, Sons of
  Gruul, Argent Dawn, Grimtotem), three-way forks and fail deadlines (conflict with TODO N42).

---

### 15. The pairings after 0.84.0 (master table)

Pairing tests: **cause** (the fall creates the successor), **place** (it inherits the land), **niche** (same role,
different play), **universal** (plausible under any master and after a reconquest; section 16 softens the rest).
"Built" = as in `docs/FEATURES.md`, "Timelines" 0 today.

| P | Start faction | Team | Fallback | State | Hook before the fall | Good / evil master (16) | TODO |
|---|---|---|---|---|---|---|---|
| 1 | Orcish Horde | Horde | **Bilgewater Cartel** (Kezan renamed) | built | Ratchet: Gazlowe + outpost; Kezan trade zeppelin | Gazlowe / Gallywix (name + model) | -- |
| 2 | Stormwind | Great Alliance -> South | Defias | built | -- | no swap | -- |
| 3 | Quel'thalas | Great Alliance -> North | Sunfury | built | -- | no swap; Kil'jaeden only while unconquered | -- |
| 4 | Scourge | Burning Legion | Ebon Blade (hero-only) | built | Acherus + Thassarian early (`QuestLichKingsKnights`) | no swap | -- |
| 5 | Ironforge | Great Alliance -> South | Dark Iron | built | -- | no swap | -- |
| 6 | Tauren Tribes | Horde | Centaur Khans | built | Stonemaul ogre hero Mok'Morokk (`OZa0`) | no swap | -- |
| 7 | Fel Horde | Outland | Ethereals | built | the Consortium's Contract (neutral quest + lv12 Dimensius) | no swap | -- |
| 8 | Dalaran | Great Alliance -> North | Theramore (soft) | built | WL's "Theramore" quest | Jaina's court / dreadlords (`Alignment`) | -- |
| 9 | **Darkspear Tribe** (Trolls) | Horde | Zandalar (soft, to itself) | built | Echo Isles -> Zandalari Envoy -> Troll Empire | Vol'jin / Zul + Hakkar (exile) | -- |
| 10 | Lordaeron | Great Alliance -> North | Scarlet Crusade (only) | built | WL's research; guaranteed Scarlet Harbour fallback | Saiden / Balnazzar (`UZa4`, real) | -- |
| 12 | Druids | Night Elves | Furbolgs | built | the Claw of Ursoc | Timbermaw / Deadwood (Bloodmaw + tint) | -- |
| 13 | Black Empire | Old Gods | **Naga of Azshara** | built | -- | no swap | -- |
| 16 | Illidari | Outland | Ashtongue | built | Chained Magtheridon at Black Citadel (`n055`) | no swap | N19 |
| 17 | Ahn'qiraj | Old Gods | Skywall | built | Vortex Pinnacle / Lost City levy seats; Old Gods Fireland Invasion | no swap | -- |
| 19 | Sentinels | Night Elves | **Satyrs of Satyrnaar** | built | Satyrnaar (invulnerable, held through Felwood `n07C`) | bound / unleashed (name + tint) | -- |
| 20 | Twilight's Hammer | Old Gods | Dragonmaw | built | -- | no swap | -- |
| 23 | Kul Tiras | Great Alliance -> South | **Gilneas** | built | -- | Genn / Godfrey (name only) | -- |
| 24 | Burning Legion | Burning Legion | Draenei | built | Immovable Argus Kil'jaeden + Temptation slot | "The Naaru" darkens (`HZa0`, real); Velen stays | -- |
| -- | Forsaken (split from P3) | Scourge's, later own | -- (the liberation exception) | built | Howling Fjord seat; Varimathras (`UZa8`) | Sylvanas / Varimathras (exile) | -- |

Teams at the start afterwards: Great Alliance 6, Horde 3, Burning Legion 2, Night Elves 2, Outland 2, Old Gods 3 (18
start factions).

---

### 16. Conquest framing: alignment, roster swaps, exile, announcements (0.84.0)

**Alignment by team** (*decided*: two alignments, team-based):

| Alignment | Teams |
|---|---|
| Evil | Burning Legion, Old Gods, Outland |
| Good | Great Alliance, North Alliance, South Alliance, the alliance of desperation (TODO N55), Horde, Night Elves, Kalimdor |
| Own team / alone | the faction's own fixed flag (*open*: one list for every faction) |

A vassal takes the alignment of the team it serves; a faction that changes team by a turning point changes alignment
with it, and its vassals swap. A swap happens only when the alignment changes (a reconquest by a master of the same
alignment changes nothing). This replaces the evil list of `Events/TheramoreJaina.cs` (today: the Legion's and the Old
Gods' teams and whoever serves them, plus the Fel Horde and the Dragonmaw -- not the Illidari).

**The tools** (*decided*):

| Tool | How | For |
|---|---|---|
| Name only | `BlzSetHeroProperName` at runtime; no second unit type, no level loss | Gilneas, the furbolg chieftain, the satyrs |
| Name + model | also `BlzSetUnitSkin` (already used in `Ai/AiLegion.cs`; never on 8x8 structures, never inside a damage event -- Reforged crash / deadlock, see the code comments) | Bilgewater |
| Real hero change | WL's unit replacement (life, mana, XP, items kept; skill points refunded; a dead hero changes when revived) -- the `TheramoreJaina.SyncLegend` pattern | Theramore (built), Balnazzar, the darkened naaru |
| Exile | the good leader is removed and stored (XP and items), the dark leader appears; reversed when a good team conquers the faction | Forsaken (Sylvanas / Varimathras), trolls (Vol'jin / Zul + Hakkar); Gilneas as a name-only variant |
| Unit tint | a vertex colour, like the Ethereals' translucency | the Deadwood, the unleashed satyrs, Old God corruption (*default*: a void tint for any vassal of the Old Gods) |
| Loyalty object | the vassal obeys whoever holds an object or a place | the Claw of Ursoc, the Mercenary Charter, Satyrnaar, the Vortex Pinnacle |
| No swap | -- | Defias, Sunfury, Dark Iron, Ebon Blade, Centaur, Ethereals, Naga, Ashtongue, Skywall, Dragonmaw |
| Garrison (*open*) | the vassal gets one unit or building of its master | -- |

**Announcements** (drafts; vague on purpose so they fit any master):

| Fallback | To evil | Back to good |
|---|---|---|
| Gilneas | "Genn Greymane goes into exile. Lord Godfrey takes control of what remains of Gilneas -- and bends the knee to its new masters." | "Godfrey's rule collapses. Genn Greymane returns from exile to lead his people." |
| Forsaken | "Varimathras strikes. Sylvanas flees the Undercity, and the dreadlord rules the Forsaken in the Legion's name." | "The dreadlord's rule breaks. Sylvanas returns from exile to reclaim her people." |
| Trolls | "Vol'jin will not kneel to the Blood God and walks into exile. Zul speaks for the trolls now." | "Hakkar is bound again in Zul'Gurub. Vol'jin returns to lead his people." |
| Bilgewater Cartel | "Gazlowe is bought out. Trade Prince Gallywix now runs the Cartel -- and the new masters pay well." | "Gallywix's ledger burns. Gazlowe takes the Cartel back." |
| Furbolgs | "A dark rot spreads through the tribe. The Deadwood rise, and the Timbermaw flee into the hills." | "The rot fades. The Timbermaw elders return to the fires." |
| Satyrs | "The shackles break. The satyrs are unleashed." | "New shackles are forged. The satyrs bow -- for now." |
| Scarlet Crusade | "Grand Crusader Dathrohan's mask slips. Balnazzar commands the Crusade." | "The dreadlord is cast out. The Crusade's true zealots take back their banner." |
| Draenei | "The naaru's light gutters and turns to void." | "The void recedes. The naaru shines again." |

---

### 17. Temptation (0.84.0)

The first temptations; the rest of the old "temptation" ideas (pacts with debts, more cosmic powers) stays DEFERRED.

- **Who tempts**: the **Legion** (Fel) -- the orcs (D18), the Forsaken (D21), the Scarlet Crusade (D22). The **Old Gods**
  (Void) tempt only the trolls, and only as a reaction when the Horde's alliance breaks (D20). **Life** catches the
  Tauren (D19, a reaction). Outland is never tempted.
- **Limit** (*decided*): **one tempted target at a time**. The slot frees when the tempted faction is beaten (conquered /
  fallen); a refused offer frees it at once (*default*). No turn limit.
- **Kil'jaeden** (*decided*): the Legion may tempt only **while it controls Kil'jaeden** -- an immovable hero it holds
  from the start (TODO N53). When **Sunfury summons Kil'jaeden** ("The Deceiver"; only while on its starting team) the
  Legion loses all temptations.
- **How the choice works**: the Legion researches an offer at its Hourglass when the slot is free and the target's
  condition holds (D24); the target gets **Accept** and **Refuse** with a timer -- no choice = Refuse. Bots: the Legion
  bot offers as soon as a condition holds; a target bot rolls once.

| Target | Lore anchor | Condition | Accept | Refuse |
|---|---|---|---|---|
| Orcs (D18) | the Burning Blade cult; Mannoroth's blood | the Legion offers | the orcs join the Legion's team; the Horde chain opens | they stay in the Horde |
| Forsaken (D21) | Varimathras inside Sylvanas' court; the Battle for the Undercity | after "Free Will" (on the Scourge's team an offer would change nothing) | Varimathras' coup: the Forsaken join the Legion's team, Sylvanas in exile (returns when a good team conquers them) | Varimathras defects to the Legion (the Legion gains him) |
| Scarlet Crusade (D22) | Balnazzar wore Saidan Dathrohan's face | while the Crusade is free; conquered by an evil team the mask slips by itself | Balnazzar unmasked; the Crusade joins the Legion's team | the zealots purge the dreadlord; Dathrohan dies |

**The Horde chain**: (1) the Legion offers the Burning Blade; (2) the orcs accept and leave for the Legion's team -- the
Horde is the Tauren and the trolls; (3) reactions: the Tauren stay or join the Night Elves (D19); the trolls stay --
Vol'jin Warchief of the true Horde -- or follow Zul to the Old Gods (D20; Hakkar can be summoned). Fel opens it, Life
and Void exploit it. The orcs pay with their neighbour; the Tauren stay good.

---

### 18. Concept gaps (0.84.0, *open* -- think before building)

| Gap | Why it matters | Pitch |
|---|---|---|
| What the Legion pays | the ground rule says both sides pay; today only the target does | every offer costs the Legion something visible (gold up front, a hero on loan, a CP) -- decide per target; today every price falls on the target, even a refusal (the Forsaken lose Varimathras to the Legion) |
| The trolls' Void path is rare | Zul only opens after the Burning Blade -- in many games Hakkar never appears | accepted for now (*decided*: the Old Gods tempt the trolls only when the Horde breaks) |
| Bots for every new mechanic | trolls (a new start: builder, routes, missions), satyrs, Ragnaros' path, the Kezan zeppelin, Accept / Refuse, Hakkar's ritual, Xavius' toggle | a "what does the bot do" line in every TODO item before building |
| One seat list | "pre-fall seat = future master" has special cases (Kezan, Satyrnaar, the Vortex Pinnacle, Scarlet Harbour, Howling Fjord, Zandalar) | one table in `docs/FEATURES.md`, "Timelines" 0 when built |
| Alignment flags | own / alone teams (the free Forsaken), the unused Kalimdor team, the alliance of desperation | one flag per faction |
| Hooks before the fall | the Defias, Sunfury, Dark Iron, Centaur, Naga, Dragonmaw, Gilneas, Draenei have none | decide which need one (a sentence of lore or a small quest) |
| Exile details | the exiled leader dead at the time; items; hero limits while two leaders "exist" | stored with XP and items, returns revived; the dark leader's items drop |
| Pacing | the invasion (turn 8 - 15), temptations, Zandalar, the troll cities, Dimensius (level 12) can pile up | one turn timeline of all events |
| Cosmic powers | Light (only the naaru), Order (nothing), Death (only the deferred schism) barely appear | DEFERRED -- keep slots in mind (Death: Dalaran / Kel'Thuzad; the Scourge schism) |

### 19. The faction rework (2026-12-23, *decided in parts*)

Marks: *decided* = the maintainer said so; *default* = proposed, taken unless changed; *open* = needs a decision.

**Goal**: factions that appear in the middle of a game and can end again, without a new path for every combination.

#### 19.1 The slot pool (*decided*)

A slot is rented and given back; no slot belongs to one faction. The first use is for **short-lived factions**: Argent
Dawn against the Scarlet Crusade, the Cult of the Damned, a naga kingdom late in the game.

- **Slots (0.89.5 — Clean 20-Slot Lobby, Hidden 3-Slot `SlotPool` & Merged `NPC Events`)**:

| Slot (`pid`) | In Lobby? | Role & Lifecycle |
|---|---|---|
| **18 Factions** + **P18 (`17`) Explorers' League** | Yes (19 playable slots) | Permanent playable factions + Brann Bronzebeard |
| **P22 (`21`) `NPC Events`** | Yes (20th lobby slot, fixed Computer) | **Merged Scripted-Events Slot (`EventSlot.cs`)** — Tauren Kodo Caravan (`"Kodo Caravan"`), Brann Legion Impostor (`"Brann Bronzebeard"`), and future short-lived non-bot scripted events. Reserved out of bot AI (`AiApi.ReserveSlot(21)`). `EventSlot.Acquire(...)` resets alliances, renames P22 dynamically in-game, sets per-event alliances; `EventSlot.Release(...)` cleans leftover units, resets to passive neutral, and restores `"NPC Events"`. |
| **P11 (`10`), P14 (`13`), P21 (`20`)** | **No (Hidden)** | **3-Slot Dynamic `SlotPool`** (`Force 6 "NPC"` bitmask only, out of Force 0; `TechData`/`UpgradeData` aligned to `pid 10`). `P21` was reclaimed by migrating its 187 frame-0 creeps (`OwnerId: 20 -> 24` Neutral Aggressive) via `slot_pool_0895.py`. `AiQuestAutoComplete.cs` checks `!SimpleBot.IsBot(f.Player)` so hidden bot slots get full quest & production support. Permanent leases (Forsaken) are protected by `reserveForForsaken: true` AND automatic `onPreempt` recall of temporary leases (e.g. `NazjatarAlarmBot.GoHomeNow`) if all 3 slots are ever busy. |
| **P15 (`14`)** | **No (Hidden)** | **100% clean, 0 preplaced units** — held free for a future **20th playable faction** (or a 4th `SlotPool` slot in 1 line). |
| **`Player 24` (Neutral Aggressive)** | Engine Neutral (outside 0..23) | Built-in WC3 Creeps player — consumes 0 player slots, keeps standard name `"Neutral Hostile"`. |
- **One class decides** (`SlotPool`): `Lease(role)`, `Release(slot, reason)`, `CanLease()`, `RoleOf(slot)`, a queue
  `Request(role, start, giveUpAfter)`. States Free -> Leased -> Closing -> Free. Same choice on every client. No slot
  free = the caller has a plan B. Everything goes to the pinned log. A human's slot is never in the pool.
- **Kinds**: *Lead* (all start factions and today's fallbacks: today's rules stay), *Sidekick* and *Visitor* (short-lived:
  may end for good, no refugee camp, no vassal, do not count for the 11 members of the team victory). A short-lived
  faction ends when it has no CP and no hall for 60 s, or when its event ends.
- **Handover in steps**: one job at a time, 20 units per 0.25 s; order: announce, stop the bot, units, tech and quests,
  start the new bot. Units that died or changed owner while waiting are skipped.
- **Giving back**: never `Faction.Defeat()` (it removes the player). `PlayerData.SetTeam(null)` leaves `Team` set, so a later
  join of the same team does nothing -- fix with an `[SL]` marker. Faction names are unique and cannot be unregistered.
  About 38 files in `Ai/` keep something per slot. Control points left behind go to Neutral Hostile. A slot is Free only
  after a check: no units, no CPs, no faction, no team, no bot.
- **Order of work**: (1) the list of everything kept per slot; (2) the pool with P11 / P14 (then P21, P22) and the Forsaken as its user,
  same play as today; (3) the handover queue; (4) giving back, by debug command only; (5) the kinds; (6) Argent Dawn.
  The queue comes before giving back, because giving back moves units too.
- **Cost**: each more bot makes all bots slower (18 bots: a combat turn every 9 s; 22 bots: every 11 s) and may own more
  units. *Default*: at most two short-lived factions at the same time.

##### N96 -- Per-slot state inventory (audited 0.89.0, Stop 1)

Every static field keyed by player id (`pid` 0..23), theatre slot (`AiTheatres.S(pid)`), or `player` handle that must
be cleared or reset when a leased slot is returned to `SlotPool`:

| File | Per-slot fields | How to clear on release |
|---|---|---|
| `MacroTools/Extensions/PlayerData.cs` | `Faction`, `Team`, `ControlPoints`, `BaseIncome`, `BonusIncome`, `_dialogueQueue` | Clear `Faction = null`; fix `SetTeam(null)` (`[SL]`) to null `Team` and remove from old `Team`; transfer CPs to Neutral Hostile; zero `BonusIncome`; clear queue |
| `MacroTools/Factions/FactionManager.cs` | `_factionsByName`, `_allFactions` | Add `[SL]` `Unregister(Faction)` so a returning name (e.g. `"Nazjatar"`) can register again |
| `MacroTools/UserInterface/FactionMultiboard.cs` | faction rows, food column | Refresh multiboard rows after faction removal |
| `ShatteredLegacies/Rules/FoodCap.cs` | `_shown[24]` | Zero `_shown[pid]` |
| `Timelines/Core/SlotPool.cs` | `_roles[24]` | Clear `_roles[pid] = null` after post-release invariant check |
| `Timelines/Core/Conquest.cs` | `Vassals`, `Holders`, `ConquestTexts`, `AlignmentHandlers` | Remove `slot` entries from all four collections |
| `Timelines/Core/FactionSurvival.cs` | `_zeroSecs[24]`, `_lastRefugee[24]`, `_seatOwner` | Zero `_zeroSecs[pid]`, reset `_lastRefugee[pid] = -RefugeeCooldown` |
| `Timelines/Core/Hourglass.cs` | `_building[pid]`, `_x[pid]`, `_y[pid]` | Remove Hourglass unit if alive; remove `pid` keys |
| `Timelines/Core/LastConqueror.cs` | `_lastEnemyBreaker[pid]`, `_watched[pid]` | Remove `pid` keys and any values pointing to `slot` |
| `Timelines/Core/RosterSwap.cs` | `NamePlayers`, `SkinPlayers`, `LegendPlayers`, `PlayerEvil` | Remove `slot` entries |
| `Timelines/Core/TemptationManager.cs` | `PeakCps[24]`, `CapitalAttackedUntil[24]`, `SwapGraceUntil[24]` | Zero all three at `[pid]` |
| `Ai/AiSystem.cs` | `Bots`, `Committed`, `CommitTime`, `Cand`, `BotArmy`, `BotLm`, `BotFac`, `BotState`, `BotTargetName`, `Diag`, `LastPtX/Y`, `LastIssueTime`, `_bSpent`, `_cpCaptures`, `NextSavingWindow`, `SaveUntil` | `AiApi.StopBot(slot)` removes from `Bots`; remove `pid` keys from all dicts and zero `[pid]` arrays |
| `Ai/AiState.cs` | `StuckTarget/Since/Hp/Owner`, `BlackUnits/Until`, `StuckCount`, `TakenOver`, `Reserved`, `KillTargetUnit/Done/Since`, `ClearDone/Active/Since`, `Autopilot*` | Remove `pid` from all sets/dicts; re-add `pid` to `Reserved` |
| `Ai/AiAltars.cs` | `HeroJobs[24]`, `ReviveCursor`, `HeroAccepted/Started/Finished/Cancelled/Expired/Refused`, `AltarCount`, `FoodNeeded`, `UnstartedType`, `AltarReason` | Clear `HeroJobs[pid]`; zero all `[pid]` counters |
| `Ai/AiArmy.cs` | `_group`, `_whole`, `_hasStage`, `_stageX/Y/Name`, `_need`, `_groupFood`, `_armyFood`, `_hasFinal`, `_fx/fy`, `IdleBy`, `RestBy`, `StallSeenBy`, `StallBy`, `_sx/sy/sl` | Clear/zero for every theatre index `s = pid + 24 * t` |
| `Ai/AiAutocast.cs` | `SwitchedBy[24]` | Zero `[pid]` |
| `Ai/AiBuilder.cs` | `States[24]`, `Ready` | Reset `States[pid] = null`; remove `slot` from `Ready` |
| `Ai/AiCastLog.cs` | `_byBot[24]` | Zero `[pid]` |
| `Ai/AiDebug.cs` | `On1`, `On2`, `On3`, `On4` | Remove `pid` |
| `Ai/AiDefense.cs` | `_current`, `_since`, `_ended` | Clear/zero for every theatre slot `s = pid + 24 * t` |
| `Ai/AiDiag.cs` | `_hbPerPlayer[24]` | Zero `[pid]` |
| `Ai/AiGameStats.cs` | `_killsUnits/Heroes/Buildings`, `_lostUnits/Heroes/Buildings`, `_built`, `_researched`, `_casts` | Zero all `[pid]` entries |
| `Ai/AiGoals.cs` | `_byPlayer[24]` | `AiGoals.ClearAll(slot)` |
| `Ai/AiHeroRevive.cs` | `Revived[24]` | Zero `[pid]` |
| `Ai/AiHeroVisits.cs` | `_hero`, `_since`, `_pauseUntil`, `_bestHeroCache[24]`, `_bestHeroAt[24]` | Remove `pid` keys; null `_bestHeroCache[pid]`, zero `_bestHeroAt[pid]` |
| `Ai/AiHomeFirst.cs` | `FilteredBy[24]` | Zero `[pid]` |
| `Ai/AiIncome.cs` | `_partial[24]`, `Paid[24]` | Zero `[pid]` |
| `Ai/AiLoad.cs` | `Budget`, `Army`, `CappedTurns`, `Returns`, `_leftNext`, `Skipped`, `Active`, `Peaked`, `Entered` | Zero/false all `[pid]` |
| `Ai/AiMissions.cs` | `Escorts`, `EscortGoalX`, `EscortGoalY` | Remove `pid` keys |
| `Ai/AiProduction.cs` | `Trainers[24]`, `Queued[24]`, `Why[24]` | Zero/null `[pid]` |
| `Ai/AiRecall.cs` | `_ownNext`, `_helpNext`, `_hqCache`, `_hqCacheAt`, `_hqCacheFac` | `AiRecall.Invalidate(pid)` and zero cooldowns |
| `Ai/AiRoutes.cs` | `WpX/Y`, `_lastTarget/Wp/Hops/Cost/Front/Quest`, `CommitKeptBy`, `_why`, `_path`, `_pathCost`, `_step`, `_planAt`, `_gatherFor/Node/Start/Init`, `_waitNode` | Clear/zero for every theatre slot `s = pid + 24 * t` |
| `Ai/AiScheduler.cs` | `TargetSwitch[24]`, `StateSwitch[24]` | Zero `[pid]` |
| `Ai/AiSpells.cs` | `CastsBy[24]` | Zero `[pid]` |
| `Ai/AiStats.cs` | `_trained[pid]`, `Pending[24]` | Remove `_trained[pid]`; clear `Pending[pid]` |
| `Ai/AiTech.cs` | `GateChoice[24]` | Zero `[pid]` |
| `Ai/AiTheatres.cs` | `_mainIdle`, `_doneComp`, `_doneUntil`, `_nothing`, `_switchTo`, `_switchSince` | Clear/zero for `[pid]` and theatre slots |
| `Ai/AiTrack.cs` | `_walks`, `_swapBusy`, `_swapBack`, `_restBack` | Zero `[pid]` |
| `Ai/AiWake.cs` | `WokenBy[24]` | Zero `[pid]` |

*(Also checked and confirmed global/type-keyed rather than per-slot: `AiConfig`, `AiFerries`, `AiLegion`, `AiQuestAutoComplete`, `AiQuestCreeps`, `AiUpgrades`, `AiBotGates`, `AiBuildGrid`, `AiBuildSites`.)*

#### 19.2 What happens to a beaten faction (*open* -- on purpose no general rule)

The proposal of one fate table for all (first fall = fallback, second fall = serve or end, survivors to the kin) is **not
accepted**, above all not for the Forsaken. The maintainer leans towards an own plan per faction. So that the plans can be
compared, each one answers the same six questions; an unanswered one means "as today":

1. Who usually beats it, and who may do so in the lore?
2. What happens to its army: serves, flees, goes over, dies with a last stand?
3. Where do survivors go, and who leads them?
4. What does the winner get besides the land?
5. What can a HUMAN of this faction still do? (must have an answer)
6. May the bot faction end?

Order (*default*): Lordaeron / Scarlet Crusade (Argent Dawn needs it), Quel'thalas / Forsaken, then one by one.

#### 19.3 Argent Dawn against the Scarlet Crusade: a civil war (*decided*: first faction of the pool)

- Splits from the Scarlet Crusade, as the Forsaken split from Quel'thalas. Lore: the Argent Dawn left the Crusade's
  fanaticism behind; Tirion Fordring leads it here.
- *Default trigger*: the Scarlet Crusade fallback has started, a slot is free, and two turns have passed. Warning one
  turn before.
- *Default choice*: a human Scarlet player chooses who he plays; the bot takes the other. Without an answer he stays.
- **Two bases** (*default*):

| | First base | Second base when it falls |
|---|---|---|
| Argent Dawn | **Hearthglen** (`n044`, 11968 / 11008) | the Light's Hope chapel |
| Scarlet Crusade | Tyr's Hand (`n02W`, 20224 / 7872) | **Scarlet Harbour** (built, near Northrend) |

- *Why Hearthglen*: in the lore it is Tirion's own land. It has a town hall, barracks and towers on the map already and is 8,800
  from Tyr's Hand, so the two do not stand in each other's base. If somebody else holds it at the split, its CP and buildings
  change to the Argent Dawn only if the holder is Lordaeron's old team or neutral; otherwise the Argent Dawn starts at the chapel.
- *Light's Hope chapel* (maintainer: fine to add): there is no open ground of 512 x 512 near Corin's Crossing; the free ground in the
  east belongs to Tyr's Hand and Havenshire. Place to be found by eye (N98).
- If the Crusade started at Scarlet Harbour (Tyr's Hand was already lost), the two are apart anyway.
- Roster: Tirion `H09Z`, Halbardier `h09I`, Lancer `h0A3`, plus Crusade units. The Scarlet Crusade gets Isilien, Herod, Arbalest ...
- **War goal**: whoever holds Hearthglen AND Tyr's Hand wins the civil war; a bot loser ends, its units go over to the winner.
- *Open*: the Argent Dawn's team -- North Alliance, or alone. *Proposal*: alone, enemy of the Scourge and the Crusade, neutral to the rest.

#### 19.4 The Undercity gets its own entrances (*decided*; places *default*)

Today "The Throne of Lordaeron" removes the Capital Palace and puts the only entrance into its ruins. New:

- **The palace is no entrance.** The Capital Palace can be destroyed and rebuilt while the Undercity stays in use.
- **Sewer entrance, outside the walls**: a pocket in the hills west of the city, **6336, 8544** (*default*). The old 24p
  map had its "Undercity Escape" there (`Regions.Undercity_Escape`), a cave model stands beside it, bandits guard it.
  About 2,960 of walking to the palace, 1,700 to the road. At least 160 free around it. Its weakness is its strength: a
  single way in, easy to block for both sides. Reserve on the open road side: 7040, 8480 (2,100 to the palace).
- **A destroyed palace**: the ruins are a unit of their own (no attack, cannot be attacked, no longer a capital). Whoever
  holds the Lordaeron City CP can rebuild it there (*default*: 500 gold, 120 s). Model
  (*decided*): a half destroyed church or city building of the game itself, scaled to the size of the palace; no import. Three
  "City Building RUINED" stand beside the palace already (`YS00` - `YS02`). A `-testkit` option
  shows the candidates side by side in the game; [you] pick one there.
- **The second inner gate**: the Undercity already has a door that looks like one -- the iron gate doodad `DZv1` at -12846, -28366,
  in the north-west. It becomes a waygate with the same model (`DungeonObjects.UndercityGate`) and leads to the sewers.
- **Naxxramas over Lordaeron** (scene, 19.6) destroys the palace for good: no rebuild after it. It tears open the second
  entrance, today's one in the palace's place.
- To keep in mind: Line of Succession (`QuestKingArthas`), Uther, `KalimdorCrossing` and the citadels ask for the palace.
  "In ruins" must count as lost for them. `Instance` knows one world entrance today and needs a second. Bots need both
  gates as portal edges. The Throne quest keeps its CP; "hold the palace" becomes "clear the sewers" (*default*).

#### 19.5 The Scourge turns factions into undead: "United in Death" (*decided*: one quest; names *open*)

Lore: Arthas takes the strongest enemies into his ranks and believes, in his twisted way, that a world where everyone is dead
has no more wars. A faction the Scourge has conquered becomes undead, gets a small Scourge roster and keeps some heroes.

- **One quest in F9, several rewards** (*decided*): "United in Death". It never closes while a faction is left to turn. Its text
  lists what has been turned and what each one gave. Each turned faction adds one reward for the Scourge (*default*: +1 to
  the limit of its elites; the third also a Death Knight hero slot).
- **Heroes**: dark tint, the title **"the Risen"** (*decided*: "Uther the Risen"), and ONE undead spell that REPLACES a normal one,
  otherwise the hero only gets stronger. A tint alone would look like the vassals of the Old Gods. Spell by role
  (*default*): fighter = a self frenzy that costs life, caster = Death Coil, leader = Raise Dead.
- **Faction names** (*proposal*): a name of its own only where the lore or a good image gives one, "The Risen of ..." for all others. So no
  "X 1, X 2", and nobody has to invent 18 names:

| Turned faction | Name |
|---|---|
| Lordaeron, Scarlet Crusade | The Risen (lore) |
| Quel'Thalas | The San'layn (lore: the undead elves of Icecrown) |
| Kul Tiras | The Drowned Fleet |
| Stormwind | The Fallen Lion |
| Ironforge | The Cold Forge |
| Orcish Horde | The Bone Horde |
| Druids, Sentinels | The Moonless |
| all others | The Risen of <name> |

- **Roster** (*default*): Ghoul, Abomination, Necromancer, Banshee; Crypt, Graveyard. Living units stay until they die, but only
  half of the old roster can be trained any more.
- **Costs the Scourge something**: a hero channels at the fallen capital; the faction's CPs give the Scourge no gold for 3
  minutes (*default*). At most two or three such factions per game.
- **Not for** demons, elementals, the Old Gods, the Ebon Blade and the Forsaken. The Forsaken are undead already: conquered by the
  Scourge they are "bound to the Lich King's will again", with their own text.
- **Way back** (*default*): a good team that takes the seat ends it; new units are living ones again (`RosterSwap`).
- A human whose faction is turned keeps playing it. **Pilot** (*default*): the Scarlet Crusade.

#### 19.6 Acherus, the citadels and Naxxramas (*decided in parts*)

- **Acherus**: "The Lich King's Knights" raises a standing Acherus for the Scourge; only the Ebon Blade's can fly (`AcherusFlight`).
  *Default*: it flies too once all four knights are earned. (The Ebon Blade's condition, all four at hero level 10, does not
  fit: the Scourge's knights are units without a level.)
- **The citadels** (*decided*: a condition each, instead of one after the other every 8 minutes). *Default*: one fallen enemy each, so
  that they show where the Scourge has won:

| Citadel | Condition | Where |
|---|---|---|
| Naxxramas | Lordaeron has fallen, or the free Forsaken hold the Undercity | over the Capital Palace, with the scene below |
| Naxxanar | Dalaran has fallen | Loch Modan, as today |
| Kolramas | Silvermoon has fallen | Drustvar, as today |

  The Hourglass research stays, one per citadel. The place over Duskwood is free then.
- **The Naxxramas scene** (*decided*; numbers *default*): about 50 s, scripted, once per game.
  1. *Arrival* (0 s): Naxxramas appears over the coast north of Brill, a line of lore for everyone, a ping, a dark sky over the city.
  2. *Approach* (0 - 35 s): it flies slowly to a point 900 north of the palace. Everybody can see where it goes and leave.
  3. *Charge* (35 - 38 s): light gathers under it, a deep sound, a second ping.
  4. *Blast* (38 - 46 s): a thick beam onto the palace -- several lightning bolts side by side plus a beam effect
     (`HolyLightBeam` is imported, `SoulBeamBlue_Fixed` exists in the 24p files) -- and every half second another explosion on the
     building: pillars of fire, rock, smoke. Only for the eyes: units take no damage.
  5. *Collapse* (46 s): the ruin takes the palace's place, the ground shakes, the second entrance to the Undercity opens.
  Naxxramas stays over the ruins as the first citadel. It moves by script (position every 0.05 s), so bots and pathing do not see it.
  *Open*: can the defenders stop it? *Proposal*: no -- but the palace can only be hit if the Scourge holds a CP in Tirisfal.

#### 19.7 The Fel Horde's Demon Gates (BUILT 0.88.3, `Events/DemonGates.cs`; not seen in game)

As built: gates 1 and 3 are the hound line, gate 2 the void line; "taken" = held by the gates' owner or an ally; an upgrade once
earned stays; bots draw a demon and keep it. The building itself never changes, only its summoning, tint and name, so living
demons keep counting.

Three gates stand in Outland (`n081`). Before, each was upgraded for free to Fel Hounds (`n000`) or Voidwalkers (`n05F`) and then
for 250 - 700 gold to a stronger demon; bots got the upgrade for free. New, for humans and bots the same:

| Step | When | What |
|---|---|---|
| 0 | the Dark Portal opens (turn 8 - 10) | all three gates start: Fel Hounds / Voidwalkers |
| 1 | Nethergarde Keep (`n00T`) is taken | gate 1 upgrades itself |
| 2 | Karazhan / Deadwind Pass (`n00Y`) is taken | gate 2 upgrades itself |
| 3 | Stormwind Keep is destroyed: one more reward of the quest "Those Who Came Before" | gate 3 upgrades itself |

- No gold and no upgrade by hand any more.
- The Hourglass gets a research per gate line that **only changes what the gate produces from now on**, within its pool (hounds: Pack /
  Felguard / Pit Fiend; voidwalkers: Nether Drake / Voidlord / Terrorguard), cooldown 3 minutes. It brings no extra units.
- **For the code**: today every gate keeps at most 6 - 12 of its demons alive. It counts them in a list that belongs to the gate's
  buff, and an upgrade makes a new buff with an empty list -- after a change the gate would fill up again although the old demons
  still live. So the list has to move over to the new buff; otherwise a change does bring extra units.

#### 19.8 Food, difficulty and variety (food and gold BUILT 0.88.3; variety = N91 open)

Nearly every unit costs 1 food, so the food cap is the unit count. Decided: a flat part of 25 - 60, 2 - 4 per CP, growing
less with many CPs than today's 50 + 5; the text after the vote explains it. **Never below 40** (*decided*):

**food cap = the larger of 40 and (flat + per CP x control points)**, at most the faction's maximum.

| | Flat | Per CP | With 11 CPs | With 30 CPs | All 18 slots, 198 CPs | Bot gold | Variety |
|---|---|---|---|---|---|---|---|
| today, everyone | 50 | 5 | 105 | 200 | 1890 | 50 - 100% | -- |
| Humans | 60 | 4 | 104 | 180 | -- | 100% | -- |
| Warlord | 60 | 3 | 93 | 150 | 1674 (-11%) | 100% | 0% |
| Commander | 55 | 3 | 88 | 145 | 1584 (-16%) | 87.5% | 10% |
| Veteran | 45 | 3 | 78 | 135 | 1404 (-26%) | 75% | 20% |
| Soldier | 35 | 2 | 57 | 95 | 1026 (-46%) | 60% | 35% |
| Recruit | 25 | 2 | 47 | 85 | 846 (-55%) | 40% | 50% |

With the minimum a Recruit bot has 40 food up to 7 CPs and grows from the 8th on; a Soldier bot from the 3rd.

- The faction maximum (200 / 250, minor factions 60) stays on top. Free units of quests come on top as well.
- **A second limit for bots** (`AiBudget`, bot 8): they stop training at 30 + 5 per control point of army food. So today's real number for a bot
  was 85 at 11 CPs, not 105. The new cap is the lower one from about 8 CPs (Veteran), 13 (Commander) and 15 (Warlord) on; Soldier and
  Recruit feel it almost from the start.
- Warlord with 60 + 4 would save 1% of the units -- too little to feel; therefore 60 + 3.
- **Variety** = the share of training orders in which the bot takes a random unit it can train. Today it always takes limited
  (strong) units first and then the type it has fewest of; that stays for the rest of the orders, and for Warlord alone.
- **Text after the vote** (*default*): "Bots: 60% gold, food 35 + 2 per control point (at least 40), 35% mixed
  armies. You: food 60 + 4 per control point."

#### 19.9 Outland (*decided*: small steps; step 1 BUILT 0.88.3)

Fewer, but strong units; the Royal Guard's damage stays. **Step 1**: the 75-gold elites from 6 to 4 -- Royal Guard and Sea
Witch (Illidari), Executioner and Fel Death Knight (Fel Horde). Other limits stay for now (Coilfang Summoner 6, Dragon Turtle
8, Couatl 8, Scylla 4, Deathsworn 12, Seer 6; Obsidian Drake 6, Occultist 6, Bonebreaker 12, Demolisher 8, Juggernaut 4).
**Step 2** only if they are still too strong: the next two types by 2. *Why not all at once*: 2 less on every type takes 16
of the Illidari's 56 limited units (-29%); together with the lower food cap that is no small step.

#### 19.10 Quel'Thalas defends its home (*open*, *proposal*)

Silvermoon holds against a Scourge bot but falls too easily to a human. No aura. **Farstrider ambush**: when at least 12
enemy units and an enemy hero stand in Quel'Thalas and Silvermoon still stands, a horn sounds (a warning of 5 s), then
rangers appear in the woods BEHIND them and shoot; they vanish after 60 s.

- Size: 1 ranger per 3 attackers, at least 6, at most 16; no food, no experience for killing them. At most 3 times per game, 5
  minutes apart. Each time from another of 4 - 5 fixed places.
- Fair: attackers can prepare for it; clearing the ranger camp in the woods first (*default*: three small camps) switches it off.
- *Default*: only when a human leads the attack, because a bot Scourge already fails there.
- Alternatives: the gate falls shut behind the attackers; the runestones' "Summon Mystic Defenders" charges faster.

#### 19.11 Archimonde (*decided*)

The portals of the summoning are right and stay open, so that others can invade Argus. New: when the summoning is
complete, **Archimonde and the army of the Twisting Nether appear at Satyrnaar** (-14144, 6848), buildings stay. Human and bot.

- The bots' older route "the north teleporter leads to Satyrnaar after the summoning" cannot work: the summoning removes
  both teleporters. It is replaced by this.
- *Default*: 20 units at a time, 0.25 s apart, so that it does not hitch. If enemies hold Satyrnaar (the satyr fallback
  serves another team), they land there anyway -- it is an invasion.
- **The whole army goes** (*decided*). If Argus is invaded, the headquarters' own recall brings help (`AiRecall`: the Legion
  Stronghold is one). That recall is for bots only today, so a human Legion gets the button at the Stronghold too (*default*).
- **Emergency recall**: below 40% health Archimonde calls his army, as a headquarters does (`AiRecall`: warning, 5 s, units
  land beside him), every 4 minutes (*default*). For a human it is an ability he uses himself, with the same cooldown. Units
  come to him; he does not flee -- he can still be killed, but no longer by a few heroes alone.

#### 19.12 24p content: what to do with it (*proposal*; list: `docs/CONTENT_24P.md`)

The suspicion was right: about half of the list are units we have under another name or with a better model, or units
that do the same job. Players ask for more variety; more units of the same kind do not give it. Rules (*default*):

1. A unit marked *same* is not imported. One marked *similar* only as a named hero or for a short-lived faction.
2. **At most one new unit per existing faction and drop**, with a limit (4 - 6), and it must do something the faction cannot do yet.
3. New factions (the slot pool) get whole sets, because there the same roles are needed again.

| Faction | New and different | What it adds |
|---|---|---|
| Lordaeron | Order Inquisitor (limit 4) | a knight that heals and shields itself |
| Ironforge | Tinkerer | barricades and a mechanical helper; Baelgun as a hero. (Brann has a faction and a slot of his own) |
| Orcish Horde | Ravager (Execute), Blood-Rider (limit 6) | finishing weak units; Nazgrel as a named hero |
| Tauren | Wanderer (limit 4) | the first strong ranged unit, with a net |
| Druids | Elemental Guardian; Poison Treant + Charred Ancient | "Druids of the Flame" as a dark path |
| Sentinels | Jarod Shadowsong | a hero |
| Dalaran | Elementalist, Judicator, Crystal Lord | the Nexus path |
| Illidari | Demon Hunter (limit 6), Glaive Warrior, Altruis | the demon hunters' path -- after 19.9 is tested |
| Fel Horde | Ogron, Gruul | after 19.9 is tested |
| Black Empire | Herald of Ny'alotha | keeps a portal open while it lives (needs code) |
| Garithos | Goodchilde, Dark Knight | his own guard |
| Forsaken | Nathanos, Lilian Voss | heroes |
| Scarlet Crusade / Argent Dawn | Herod, Isilien, Mounted Archer / Tirion, Halbardier, Lancer | the civil war (19.3) |
| Short-lived | Murlocs, Gnolls | visitors; else creep camps |

Many old faction names in the data mislead (Gruul stands under "gilneas", the Demon Hunter under "light blue").

#### 19.13 The Cult of the Damned: sidekick, later the Forsaken (*direction decided*, details *open*)

- **Act 1 -- the plague**: the Cult plays as a bot on a pool slot at the Scourge's side and prepares the plague in Lordaeron (WL's
  "Plague of Undeath" today simply comes in turn 8 - 11). *Default*: from turn 3; a few cultists and hidden places, no real army; each
  place that survives until the plague gives the Scourge something (one of its bases, one more army).
- **Lordaeron can fight back**: finding a hidden place takes that reward away. That gives Lordaeron something to do early.
- **Act 2 -- the invasion**: the Cult gets ghouls and necromancers and fights beside the Scourge.
- **Act 3 -- the Forsaken**: when Sylvanas falls and the split happens, the Cult's slot becomes the Forsaken. *Lore problem*: cultists
  are the Lich King's most loyal servants, they would not rebel. *Proposal*: the dead of the plague -- the Cult's undead -- become
  the Forsaken; the living cultists go to the Scourge.
- **A human Quel'Thalas player who chooses the Forsaken** (*decided*: a swap): the two slots exchange their factions. The human stays on
  his slot (Warcraft cannot move people) and gets the Forsaken with everything the Cult's slot owned; the bot gets Quel'Thalas with
  everything the human owned. Today only the second half exists (`SplitFaction.Run`). Needs the handover queue: two armies change
  owner at once.
- Without a free slot, or if the Cult was destroyed: the split runs as today.
- Order: after Argent Dawn has proved the pool.

#### 19.14 Lord Marrowgar (BUILT 0.88.3)

As built (`Events/MarrowgarEvent.cs`, `MarrowgarSpells.cs`): the maintainer's own model and spells differ from the table below, which stays as the
first idea. **Condition** (*decided* 2026-12-28): 300 enemy units slain, Arthas rules as the Lich King, **and** Dalaran, the Capital Palace and Silvermoon
have fallen (destroyed, or their faction used its fallback). Not built, open if wanted: "Lord of Icecrown", the long bleed of Bone Storm.

A strength hero of the Scourge. Map scheme: four levels, the ultimate three, attribute bonus as for all heroes.

- **How to get him**: quest "Harvest of Bones". Arthas is the Lich King, and Dalaran, the Capital City and Silvermoon have fallen or used their
  fallback. *Objection*: then the Scourge has won the north already, and a hero whose strength is to defend Northrend comes when
  nobody attacks it. *Proposal*: two of the three.
- **Lord of Icecrown** (always on): in Northrend +5 armor and a little life regeneration. Simple to build: every 2 s the code asks whether
  he stands in Northrend and adds or removes a hidden ability with a visible buff.

| Key | Spell | How it works |
|---|---|---|
| Q | Bone Spike | no target: spikes all around him, radius 300; damage 60 / 95 / 130 / 165, stun 0.8 / 1.0 / 1.2 / 1.4 s. Weaker than the Crypt Lord's Impale |
| W | Coldflame | no target: blue fire around him, radius 250 / 275 / 300 / 325, 20 / 30 / 40 / 50 damage per second for 5 s |
| E | Bone Slice | always on: attacks cleave for 15 / 25 / 35 / 45%, melee attackers take 10 / 15 / 20 / 25% back, +1 / 2 / 3 / 4 armor |
| R | Bone Storm | 6 / 7 / 8 s of whirling, small hits of 30 / 40 / 50 per second, and everyone hit bleeds 15 / 22 / 30 per second for 15 s (does not stack) |

- **Model**: we already import two skeleton models, `SkeletonBerserker` (creep `ndr2`) and `DragonboneGolem` (Goliathon). *Default*:
  the first, scaled up. In the 3.0 map also the game's new Giant Skeleton Warrior (`oisg`; `-testkit 30 units` shows it).
- **The whirl**: *proposal*: no change of model -- the code turns him around quickly while he moves (his facing, every 0.03 s) and hangs bone and wind
  effects on him. That works with every model. Plan B (maintainer's idea): during the storm he gets the skin of a pitch black
  Blademaster, which has the animation.
- **The blue fire**: the stock effect tinted blue by code. **The spikes** of the Crypt Lord's Carapace belong to his model as far as known;
  another model needs an attached effect. Check first.
- **Bot**: Q and W when 3 enemies are near, R when 5 are; the lists in `gen_spells.py`.

#### 19.15 The fifth troll tribe: the Atal'ai (*proposal*)

The **Temple of Atal'Hakkar** (`vP31`, 17792 / -15680, between Nethergarde and the swamp) is Neutral Passive on the map, so nobody has to fight
for it and bots pass by. The other four troll sites are Neutral Hostile. It does have an aura ("Blood of Hakkar", life regeneration, radius 5000), but
nobody owns it.

- For everyone: Neutral Hostile, taken over like the other sites, the aura works for its holder.
- For the trolls: a fifth tribe like the other four. Two units (*default*, stock models): Dark Troll Berserker, Atal'ai Priest; hero *Jammal'an
  the Prophet*; a Loa pact of Hakkar. Its price fits the story: Hakkar's gift brings the trolls closer to the Void path (Zul).

#### 19.16 The 3.0 inventory (*decided* 2026-12-28 for Brann; implemented in 0.89.0, not yet tested in WC3 3.0)

- Implemented in `ShatteredLegacies/Rules/HeroBag.cs`: the hero keeps the **normal inventory** (`AInv`), and the undroppable **backpack item** (`ebua`) brings the 30-slot bag (`AIni`), 9 equipment slots (`AEqu`) and stats panel (`ASde`) in `--variant patch3` builds (`HeroBag.IsPatch3` probes `Ugrk` + `ebua` once deterministically). Normal builds never touch 3.0 natives or `.patch3` folders.
- All Patch 3.0 Blz equipment natives (`BlzUnitItemInEquipmentSlot`, `BlzUnitEquipItem`, `BlzUnitUnequipItemFromSlot`, `BlzGetItemEquipmentType`) use `/// @CSharpLua.Template` extern wrappers in `HeroBag.cs` (verified verbatim in transpiled `war3map.lua`).
- All 33 Brann equipment items in `ItemData.patch3/IZ10..IZ1x.json` omit `iusa` (enforced by `check_json.py`); active gadgets run through `Adventurer/Equipment/Gadgets.cs` via the League Office so the 3.0 permanent-ability bug cannot occur.
- Undead Brann uses `BlzSetUnitSkin` (`HZj3`) on the same hero handle so backpack and equipped items survive without copying.
- Sources: hiveworkshop.com threads 374193, 374119, 374131.

---

## Map layout 0.85.1 (maintainer, 2026-12-16)

**Goal**: more distance between the Old Gods and the Horde (above all the Tauren) without taking the Old Gods out of
the fight, and real room for the trolls -- in the spirit of the lore, not to scale (the map may scale areas as it
likes). The north and the middle of Kalimdor stay: the Horde vs the Night Elves in Ashenvale (the forest line works)
and the Night Elves vs the Black Empire are fine (a team member weaker in CPs is acceptable). Allies start close; the
temptation can break the Horde into an instant Orcs-vs-Tauren war -- accepted, playtests decide.

**Order (maintainer)**: one complete new layout first (`docs/FEATURES.md`, "The new layout"), played open; then the
gameplay layer: rocks, walls, seals, the eruption, labels, the route graph's tuning, dungeons last.

Built in 0.85.1, round 1 (terrain): Zandalar 2048 east / 512 south, Ahn'Qiraj's new land south of its Tunnels
(Hive'Regal, Hive'Zora; NOT joined to Skywall's islands), the Black Empire's land grown to the Nerubian Tunnels, the
aqir tunnel (portal pair AQ <-> Uldum). Round 2 (the maintainer's review of round 1, same day):
- **Nazjatar's ruins moved onto The Abyss** (Zin-Azshari, north-west of the Maelstrom); **The Abyss removed as an area**
  -- its CP stays (the Black Empire's and Skywall's quests need it), moved with its hydras into the Maelstrom's shallow
  ring.
- **The Echo Isles spread out** over the old Nazjatar sea (Darkspear, Bloodtalon, Spitescale -- fords in a chain).
- **Tel'Abim moved north, the hub of the strait**: fords to Alcaz Isle, Kezan and Zandalar, none to Gadgetzan.
  Consequence: Kezan and Zandalar are walkable from Kalimdor (through Alcaz Isle -> Dustwallow).
- **Two graph nodes got CPs**: the Black Empire's new land (node 267, moved west: Vault of Y'Shaarj) and the plateau
  south of Twilight Landing (node 745: Twilight Base Camp). Names in the lore's spirit -- [you] rename freely.
- **Un'Goro closed** (decided earlier, built now): a rock rim with three sealed passes; the eruption starts at the
  crater's own volcano doodad (reuse the map's assets: the volcano's size unchanged) and spreads over the floor; turn
  12 the passes open and a hazard stays. Damage only, no stun yet (no fitting dummy ability without new data).
- **The Veil of Uldum** (the maintainer's line, screenshot): Uldum is closed off from the Tanaris side -- the titans'
  cloak. In only when the cloak fails (turn 18), when Un'Goro is open (its south pass), or through the aqir tunnel.
  The hill west of Uldum and Un'Goro's rim close the rest; no blocker was needed on the Silithus side. The veil's look
  is WC3's Divine Shield (golden, titan-like) -- [you] check it in game.
- Turns 12 / 18 were proposals; 0.85.2: Un'Goro turn 20, the veil by the titan constructs (below).
- Walking distance Silithus -> Tanaris while sealed: 15,000 (9,000 before). Earlier "Old Gods meet the Horde through
  Uldum - Tanaris" no longer holds until turn 12 / 18: until then the Old Gods' way to the Horde is the north (Spinebark
  Grove -> Thousand Needles), the Black Empire's Desolace front (F2) and the aqir tunnel into Uldum (a dead end until
  the veil fails or Un'Goro opens).

0.85.2 (the maintainer's playtest of 0.85.1, same day):
- **Reuse the map's assets** (a rule for every layout step): Un'Goro's gaps close with the crater's own trees and
  rocks, not a new rock rim; the aqir tunnel's ends are the existing archway and cave (not moved, no second cave);
  Nazjatar's gate stands on the ruins' mosaic circle; the Vault of Y'Shaarj is dressed with Ny'alotha's assets; new
  shallows copy the look of the sea next to them (the Maelstrom's water level and ground mix at Zin-Azshari).
- **Un'Goro opens at turn 20** at the earliest.
- **The Veil of Uldum** fails when Ahn'Qiraj holds the Throne of the Four Winds AND the Vortex Pinnacle -- lore spin:
  the Old Gods' servants destroy the titan constructs that keep the cloak (both CPs guarded by constructs) -- or when
  Ahn'Qiraj falls. Skywall's fallback gets both CPs back.
- **The Nerubian Tunnels' seal** sits behind the Ruins of Azj'Aqir: the north half (Kith'ix's Delve, the Ruins) is the
  Black Empire <-> Ahn'Qiraj road from the start (N81's first half), the Gilded Gate stays sealed.
- **The Fireland Invasion** uses the hero Ragnaros (Skywall's old `U02K`), not WL's creep boss.

0.85.3 (the maintainer's notes, same day):
- **The trolls start in exile at Spitescale Cove**; Sen'jin and the Echo Isles stay neutral (the towers shoot nobody)
  until "Free the Echo Isles" hands all of it over -- Zalazane's followers are the only hostiles.
- **Un'Goro's boulders hurt from the start** -- a natural defence both ways; the bot does NOT avoid them (decided).
  The crater's creeps are magic immune fire elementals the boulders spare.
- **Area labels** built: "Name" + "(Closed)" at the dungeons' ways in and out (named after where they lead) and the
  passages.
- **Discussed, not built (screenshot)**: close the open land between Silithus and Spinebark Grove with the highlands'
  hill, a sealed pass Silithus -> Un'Goro that opens with Un'Goro, Spinebark Grove a smaller hub (TODO N85).

Still to decide / build (`docs/TODO.md` N77 - N85):
- **The Feralas highlands** (Feralas <-> Thousand Needles) closed early -- with Un'Goro and the veil closed too, check
  that the Old Gods still reach the Horde at all early (playtest) before closing this one.
- **The Scarab Wall**: an attackable wall Ahn'Qiraj must destroy to get out north (WL has gate units for it:
  `h02S` / `h02T` / `h02U` "Gates of Ahn'Qiraj").
- **The aqir tunnel**: a shortcut for now; if it brings Ahn'Qiraj to the Tauren too early, it closes or opens mid-game.
- **The Nerubian Tunnels**: 0.85.2 opened the north half (the seal moved behind the Ruins of Azj'Aqir); the rest is a
  playtest question.
- **Dungeons last**: only for CPs and creep XP inside a faction's home area where it needs a buff -- never as
  passages between areas.
- Rejected: a bigger map (new room only at the edges), shrinking everything (pathing footprints are fixed), Throne /
  Vortex joined to Ahn'Qiraj.

## Map ideas (brainstorm)

The maintainer's own ideas -- half-baked is fine. Timeline ideas go to "Timelines" above (backlog, section 12).
- [you] **Pseudo-flyers**: air units lose real flying and become pseudo-flyers, because bots handle flying pathing
  badly (orc air units fly over the ocean). Affects the bot too.
- [you] **Book of Medivh redesign**: the Book gets its own spell; if the Scourge or the Legion gets it, it can trigger
  the summon on that spot.
- [you] Loading screen: a red "BOTIFIED" picture needs an image edit of `Imports/LoadingScreenTL/TR/BL/BR.blp`.
- [you] Islands still free for neutral roadblocks (Zandalar trolls -- 24p: God King, Gurubashi, Amani, Sandfury).
- [you] Chinese (0.75.0): build with `localization/publish.py`, test a mixed English / Chinese game (`docs/LOCALIZATION.md`
  playtest list). The fork's own quests, fallbacks and bot messages are still English.

## Bot concepts

Designs and ideas. They interact -- movement, gold spending, production and its buildings belong together -- so decide
them together, one version per step, each measured (`Ai/MEASUREMENTS.md`). Agreed items are scheduled in `docs/TODO.md`; their design stays here. What
was already tried and why it changed: `src/WarcraftLegacies.Source/Ai/README.md`, "Already
tried". `[you]` = maintainer decision, `[ai]` = implementation.

Guiding rules (maintainer): natural movement first; stay close to the original Warcraft Legacies (no changes to WL's
CP income); simple and not engine-heavy. Engine limits come first: WC3 slows down with many units and many orders
(order delay of 1-2 s seen in 0.43.1 and 0.44.2) -- a movement idea that needs more orders has to pay for them.

### 0. Movement rework -- steps

| Step | Version | Content |
|---|---|---|
| 1 | 0.44 (done, tested) | **Movement chains**: queued attack-moves along route nodes; waygate legs; a new chain only when the target changes. |
| 2 | 0.45 (done, test running) | **Gather points**: routes longer than 5 nodes wait at the last own node (80 % of the group's food within 1500, or 60 s). |
| L | 0.46 | **Load**: unit budget per CP (8), order-latency probe, guard positions, activity / flapping counters. |
| P | 0.46 | **Pseudo-portals** (7): bots teleport by trigger instead of clicking waygates. |
| T | 0.47 | **Theatres** (6): up to 3 groups per bot, one per walking component of the graph. Replaces the old "step 3". |
| F | 0.47 | **Ferries** (7): sea links as harbour-to-harbour trips with a visible boat and a delay. |
| 2b | 0.48+ | **Extend or re-order** a chain when the target changes during it (<= ~1.2 x the direct route: extend). |
| G | alongside | **Graph quality**: maintainer's edge list (0.46), exceptions file, pass nodes; phase 3: graph without CPs. |

Decisions behind it:
- Attack-move never attacks own / allied units: own CPs on the route are passed, enemy CPs and hostile neutrals fought.
- "A falls behind us" is the defence rule's business (0.43.2: reach + minimum times; 0.47: per theatre).
- Group stretching matters only for small groups -- hence gather points by chain length, not always.
- Portal edges need no hand-placed nodes: every live waygate gives its entry and exit. Ferries need a harbour list.
- WC3 has no group movement: every unit walks on its own. "Group" is only the bot's bookkeeping; cohesion comes from
  waiting (gather points, ferry boarding), never from the engine.

Graph notes:
- **Graph independent of CPs** (phase 3, optional): nodes generated from terrain only; CPs are TARGETS inside a node's
  area (region map). Since 0.46.2 the map has WL's CPs only (fork and workaround CPs removed); the graph is CP nodes +
  generated area nodes, all bot data in `Ai/`.
- **The map image** (`render_map.py`) is NOT committed (~1-2 MB per graph change, for good). Regenerate locally; attach
  a version worth keeping to its GitHub release.

### 1. Waves to the front -- done as step 2 (0.45)

Front = nodes bordering the own land; staging = own node next to the target; wave = the group goes once enough food
has gathered. Built as gather points (0.45). The 0.45.0 game: 149 started in 540 min, 12 assembled, 121 timeouts --
barely used and mostly 60-s waits; diagnostics and per-bot A/B in 0.46. Left open: the threshold for neutral targets
(same rule today), and what waiting units do (they stand -- no orders is the cheapest). The unit budget (8) adds the
economic side of waves: capped bots save gold and rebuild in bursts after losses -- but in 0.45.0 the strong bots
were already food-capped with 95-227k gold, so the budget changes little for them.

### 2. Gold in bursts / gold depot

Problem (maintainer): late-game fights are boring -- a few troops against a few, or a few against a death stack.
Units trickle to the front one by one.

Options:
- **Bonus gold in bursts** (difficulty vote): bot-only code (`AiTech` subsidy / later WL's `BonusIncome`), so it does
  not touch WL's CP income. Bursts fit waves: lump -> production spike -> wave.
- **Gold depot**: a bot saves until a threshold, then spends everything, then saves again. Tried before without
  success -- unclear whether the depot or something else was the cause. Numbers from the maintainer: the most
  expensive units cost ~50 gold; 10 units = 500; doubled -> a depot of **~1000 gold**. Needs a dynamic factor
  (smaller depot when income is low). Bursts of 5000 were spent very fast -- spending speed is not the problem.
- **Spend in intervals** (all gold every N minutes): hard to tune.
- [you] Not wanted: bursts in the CP income itself (a step away from WL).

**0.44.2 correction**: bots never received CP income (WL pays human slots only) -- every gold observation before
0.44.2 is void; the bonus WAS their whole income. Re-measure before deciding depot / bursts / scale.

Data (0.43.1, new Veteran = 0 bonus): at 20:00 armies of 2-50 food, gold ~0 for every bot, the map felt empty.
Without any bonus a bot cannot hold an army -- the free techs / heroes do not make up for it.

Open: [you] depot vs. bursts of the bonus only; [ai] measure first how the gold of a bot flows today (income per
minute, spent per minute, gold on hand) -- a dump line per bot would show whether the trickle comes from income or
from spending.

### 3. Where bots produce

Historically bots trained from buildings they already owned, including buildings granted by the starter kit. In
0.65 the starter kit is retired; worker construction adds recovery near the HQ and up to two forward bases. Units
may still come from any owned producer; this is separate from where new sites should be constructed.

Options:
- Produce only in the starting region: simple, predictable; new units walk far to the front.
- Produce near the front: short ways, waves assemble faster; but production follows the front and can be lost.
- Mixed: production where it is, but new units go to the staging node of the current wave (0.41 already sends the
  "rest" there) -- may already be enough. [you] decide after waves.

Note: "home region" needs no configuration -- the territory (own + allied nodes) is known at runtime (0.43).

#### Construction policy implemented for first testing (0.65.0)

`AiBuilder` owns project states, native build orders, worker training, and completion/cancellation tracking;
`AiBuildSites` owns spatial decisions. The original faction HQ (captured on first evaluation) is the preferred
recovery area while a friendly hall/CP supports it. On loss of that area, use the lowest walking-cost reachable,
safe owned or **allied** CP. If no suitable CP exists, build locally near a surviving worker. This is not an
instruction to restore a dead HQ by teleporting a worker.

At 10 and 20 **owned** CPs the bot may have respectively two and three bases in total (including HQ); three is
the hard cap. Expansion can use an allied CP behind the active main-theatre front if a worker can reach it on
walking edges. The initial forward base has one hall and **two military producers total**, not two of every kind.
No automatic ferry/portal transport of workers is part of the first version.

Building checks reserve a wide walking ring and exclude crowded sites. This does **not** establish exact
pathing-texture clearance or global walkability; those and WC3 cost timing are playtest follow-ups. See
"Bot: worker construction and altar production" below for the implemented contract and next steps.

### 4. Quest objectives beyond "capture a CP"

0.42.1/0.43: a CP where an open objective of an open quest lies counts 0.3 of its cost when it is on the front
(`AiRoutes.QuestNodes`: reads WL's `Objective.Position` -- no ids, every faction).

Next level (feasible, not now): WL's objective classes keep their requirements private (required hero level, area,
building type, research). Proposal:
- [ai] a small `[BOT]` hook in WL: objectives expose their requirements read-only (good upstream candidate -- no
  gameplay change);
- [ai] one bot handler per objective type: CP -> route target; hero + level + place -> hero visits (today configured by
  hand in `AiConfig.HeroVisits`, then derived); build in an area -> the bot places the buildings (it can already find
  build spots); research -> `AiTech`.
- This would replace the Kul Tiras workaround (buildings placed around, quest given) with the real quest.

### 5. Defence

"Natural" defence (units that react where the enemy attacks) is not feasible cheaply. Today: `AiDefense` (0.43.2) --
the whole army defends a CP on its landmass within 9000, at least 30 s, 45-s cooldown; still ~1 switch per minute for
weak factions under pressure. With theatres (6) the decision is per theatre: a defence in one theatre never pulls the
group of another. A cheaper trigger than scanning: `EVENT_PLAYER_UNIT_ATTACKED` on CPs / bases (events are synced).

### 6. Theatres (built in 0.47.0)

As built: `AiTheatres.cs`; state slots `pid + 24 x theatre` for AiRoutes / AiArmy / AiDefense / the order throttle;
open at 30 food, keep down to 15, main follows 2x the food or moves when its land is done; secondary theatres plan
without portals inside their land; plus "only forward" (target score + 0.5 x walk from the army; far defence by the
rest). The design notes below are the original plan.

### 6 (plan). Theatres

Problem: one attack group and one staging CP per bot for an empire on several continents. Every decision is global:
attack <-> defence flapping, rest units sent across the map, new units from far production buildings funnelled to one
target.

Design:
- **Theatre** = a walking component of the route graph (walking edges with the live rock state, no portals): Kalimdor,
  Eastern Kingdoms, Northrend, Outland, each island group. Computed at runtime from the generated graph -- NOT from
  `Geography.Landmass`, which returns -1 for islands, isolated realms and 9 Kalimdor CPs.
- A bot has up to **3 active theatres**: the ones where it holds nodes and has at least ~30 food of army; ranked by
  army food. Units in other theatres join the biggest one (by portal / ferry).
- Per theatre: own target (Pick restricted to that component; territory = own nodes in it), own attack group, own
  staging CP, own gather point, own defence decision (only its units defend).
- **Big fights stay**: one front = one theatre = one group (plus its rest). Splitting is by geography, never by size
  on the same front. (The old "step 3" -- several groups when the army is bigger than one target needs -- is dropped
  unless the data asks for it.)
- Cost: up to 3 x the target planning per bot (the route trees are shared per destination).
- Counters: theatres per bot, food per theatre, switches per theatre.

### 7. Pseudo-portals (0.46) and ferries (built 0.50 -- `AiFerries`)

Problem: waygates were the most unstable part (0.42-0.45): units click the waygate, the teleport drops their queued
chain (WC3), they stand at the exit; fixes made it better, the next change worse. Ships as real transports are too
complex.

**Pseudo-portals (0.46, instant)** -- bots stop using waygates:
- A chain that crosses a portal edge **ends at the portal entry** (the spot in front of the waygate). The chain holds
  no teleport.
- The unit gets a **ticket**: portal edge + its final destination. Set when the chain is issued; a new chain
  overwrites it.
- One **enter-region trigger** per entry (radius ~250). It fires only for a unit that actually walks in -- so a
  "teleport from a distant location" cannot happen. It teleports only a living bot unit whose ticket names this
  portal; passers-by, human units, stale tickets and dead portals are ignored.
- Teleport: effect at the entry, `SetUnitPosition` beside the exit (the engine picks the nearest free spot), effect at
  the exit (at most one effect per portal per second), then **at once the rest of the chain** from the exit. No
  waiting at exits, no polling.
- Edge case: a unit already INSIDE the entry area when it gets the ticket gets no enter event -> teleport on issue.
- Each unit is handled on its own (WC3 has no group movement): units arrive one by one, like human players' units.
  Cohesion comes from the gather point on the far side, not from the portal.
- Applies to every portal edge: Old Gods rift (existing assets stay where they are -- the east-end position does not
  matter for bots; 0.45.0: no bot crossed it in 510 min), Argus / Legion portals, Emerald Portals, the AI ship
  waygates, and the **Dark Portal** (Outland <-> Blasted Lands -- missing from the live graph in 0.45.0). Portal
  edges then come from a data list (with an "open" condition), not only from live waygates. Real waygates stay for
  humans.
  Bot-only by construction: no human can use the trigger.
- `-pportal off` = 0.45 (click the waygate). Counters: teleports, stale tickets ignored, teleports on issue.

**Ferries (0.47)** -- sea links with a delay and a visible boat:
- **Harbours** (data: a list, later maybe generated): landmass, pier point (entry), landing point (exit). Sea lanes
  between harbour pairs as polylines over water, computed offline from `PathingMap.json` (water cells).
- Graph: **one-way edges** harbour A -> harbour B per lane (the planner already handles one-way portal edges); cost =
  sail time as walking distance + boarding wait. Usable as ENTRY only when the bot or an ally holds the harbour's
  area (taking a harbour matters); landing anywhere (an invasion lands in enemy land).
- Every landmass the bots can reach needs at least one harbour that can also be an entry -- else units are stranded
  (Broken Isles, 0.43.2). Hence harbours are both entry and exit. A harbour is a data point, not a building: islands
  without a shipyard get a **beach landing** (the boat anchors offshore, units are rowed over -- the same boarding and
  landing, only the spot differs). Exit-only beaches are an option for invasion flavour. Bot-built shipyards as
  entries: dropped (overkill).
- **Boarding**: units with a ticket entering the pier area are hidden (`ShowUnit` false -- removed from the game world:
  no target, no collision, no true-sight reveal; not the invisibility mechanic) AND paused (`PauseUnit` -- no order
  runs, even if some bot code orders them by mistake) and listed as passengers. Sleep / invisibility effects are not
  used: sleep wakes on damage and needs dummy casters, invisibility is revealed by true sight. The boat
  leaves when the group's share has boarded or after N s (gather logic).
- **Boat**: a dummy ship owned by the bot (team colour), Locust (not clickable, not targetable), moved with
  `SetUnitX/Y` along the lane every scheduler slot -- no pathfinder, fixed travel time, visible to everyone.
- **Landing**: passengers shown beside the landing point (`SetUnitPosition`), re-chained at once; boat removed.
- Hidden passengers keep HP, mana, items and food. They must be kept OUT of the army logic and the samplers
  (in-transit set): player enumerations still return hidden units.
- 0.50.1: the boat is owned by the bot (minimap), sails by move orders between lane points, speed 200; 0.51: 150 (the
  engine's minimum speed -- the maintainer wanted 100).
- Decided (0.50, built): boat invulnerable; no warning ping; humans lose the AI ship waygates (no visible bot
  waygates -- maintainer, 0.48). Boat leaves 12 s after its first passenger (per direction and player); speed 400;
  a pier is no ENTRY while an enemy holds its CP (neutral or own / allied: yes); landing anywhere. Lanes: A* over
  128-unit water cells (all water, else half for narrow channels), smoothed -- `tools/shattered-legacies/ai/gen_lanes.py`.
  Harbours = the 8 former ship pairs (`AiConfig` PortalLink phase "ship").
- [ai] Check WL's defeat handling for hidden units (a bot defeated during a trip): land them or remove them.
- Later idea, not planned: shipyards a bot builds as extra entries. Bots build no ships today and every landmass
  would still need a harbour.

### 8. Unit budget per CP (0.46, agreed)

Problem: 5227 units on the map at 14:12 (0.44.2, first game with bot income); 4000+ units in 0.43.1 with ~2-s order
delay. Every faction may train up to its food maximum (250 for some); bots spend instantly, so they reach it.

Design:
- A bot trains units only while its army food (heroes not counted) is below **budget = base + perCp x held CPs**,
  capped at the faction's food maximum. Default **40 + 10** (maintainer): ~150 food for an average faction once the
  neutral CPs are taken (~187 CPs / ~17 factions = ~11 each); the faction maximum (250) is reached at 21 CPs; early
  (~4 CPs) ~80. Caution: 16 bots x 150 = ~2400 food, only ~20 % below 0.44.2 at 14 min (2986, already lagging) -- the
  0.46 data decides. `-cap off|<base> <perCp>` to try other values in game.
- **Base per faction**: the bot owns the mechanism; the values per faction / team (good vs evil balance) come from
  the map / fork through an `AiApi` hook (`AiApi.SetBudgetBase`). Default: the same base for all.
- A production gate in the bot, not WL's food cap: WL's food state stays untouched (no fight with `FoodMaximum` and the
  bots' food floor of 100).
- The total is bounded by the number of CPs -- the property that matters for the engine. Few factions with mass
  armies are fine: CPs are limited, so not everyone can have one.
- Humans keep WL's normal cap: they pace themselves; bots spend every coin at once.
- Side effects to watch: snowball (more CPs -> more army -> more CPs, on top of the CP income); weak bots cannot rebuild
  to recover (games end faster -- fine for the game-length goal). Capped bots bank gold and rebuild in a burst after
  losses -> waves (section 2's goal, without a depot).
- Numbers: from the 0.46 games -- order latency and stopwatch drift against units on the map; set the budget below the
  point where they start to climb.

### 9. Measuring engine load (0.46)

- **Stopwatch** (maintainer, no code): real time at turns 5, 10, 20, 30, 40. Shows whether the whole simulation falls
  behind (single player: the game slows; multiplayer: lag screens).
- **Order-latency probe** (code): the delay a player feels (orders start 1-2 s late) is WC3's pathfinder queue -- every
  unit's path requests wait in it, the bots' and the player's. The game clock can run on time while orders wait, so
  the stopwatch does not show it. The probe samples orders the bot gives anyway (idle units, <= 8 tracked) and records
  the game time until the unit has moved 32. Pathing is part of the synced simulation, so the result is the same on
  every client -- safe to show, and later safe to use (e.g. a load governor).
- **What the bot costs the engine**: Lua runs in the same frame as the simulation, so a Lua spike is a hitch for
  everything (78k ops in one slot, 0.44.1 -- fixed). Average Lua work is small next to thousands of units. The bot's
  main engine cost is **orders**: each order, and each queued chain point when it becomes active, is a path request
  (~2000 orders/min at 14:12 in 0.44.2). Fewer units AND fewer orders both shorten the queue.
- Load counters in ops (0.40) stay as the spike detector; they do not measure engine load.

## Bot: worker construction and altar production (0.65 - 0.68)

### Planning

Starting workers establish a local base. If its supporting hall and friendly CP are lost after construction has begun, a safe owned strategic HQ on the worker's walking component is a recovery option. The timeline catalog supplies HQ types through AiApi. For factions without an override, the bot checks owned essential capitals. The existing friendly CP and local-worker fallbacks still apply. Legion Heralds build on Argus through the same system.

Each pass first tries to restore a hall, military producers, altars, research buildings and the remaining legal worker menu. Ordinary building upgrade paths are considered for missing upgraded types. After first copies, buildings with a unit train list are eligible for a second copy, subject to the faction limit. This includes altars, shipyards and halls which train units. Hall tiers count as one family. A temporarily unavailable order is retried on a later visit. Forward bases still use the CP thresholds and get two local military producers.

A hall with a worker available attempts its next legal tier immediately and for free. A faction with no worker first tries to train one. Regular troops cannot occupy a hall queue needed for recovery or a legal upgrade. Check the current worker's actual build menu, the player's object limits and prerequisites before assigning construction.

Construction, worker/hero training, hall upgrades, research, quest progress and hero revival events wake individual factions. The scheduler alternates queued requests with round-robin visits, servicing one faction per half-second. Each visit can issue up to eight native worker build attempts and probe 384 sites. It can accept one new project. Two projects may be active per faction. A single surviving worker chains projects as construction finishes.

The generator fills missing stock hall links from an unambiguous adjacent faction tier. Explicit map overrides take priority. The three preplaced Demon Gates use their object-data menus independently of worker construction. On a production visit an idle gate takes a free branch once Stronghold exists. After Fortress, it waits for the full cost of the most expensive legal upgrade on its branch and issues a native paid order. Tied choices rotate. Food cap and elapsed time do not gate this decision.

### Placement and costs

The search rotates near and farther rings within 2368 units. Square pathing textures supply footprint widths. Unknown or irregular masks use a 96-unit half-width estimate. Placement reserves a 64-unit lane between estimated footprints and samples an outward walkable exit toward the staging point or anchor. Shipyards look for both water and a reachable shore. The native order validates the building mask. Inspect worker access and newly produced unit movement in the map.

Computer bots and test-mode autopilot receive the normal resource subsidy for workers, structures, upgrades and altar orders. For a worker order, the bot leaves the uncharged portion of the grant available during travel. Regular army training checks its costs against the unreserved balance. Arrival consumes the grant. Failure releases outstanding funds. Native construction cancellation refunds are recovered using the map's 100% refund setting. Fair human autopilot uses its own resources.

Idle altars try dead eligible legends first, then alternate successful revivals with available new recruits. The bot targets the existing dead hero with the native revival order. Once a hero is available, new recruitment uses the altar's train order. Both use the altar's normal queue and time. Permanent death, ownership and quest restrictions apply.

### Combined playtest

- Start Stormwind and Legion with other bots. Look for a worker-built Nether Pit on Argus and Stormwind's local hall upgrade, Blacksmith and Smithy. At zero gold/wood, watch a free project start while regular troops still require their gold.
- Use one worker, then five. Record the order of first copies, upgrades, and second producers. Cancel one of two concurrent projects during travel and after construction starts. Compare gold/wood and the other worker's orders.
- Kill a revivable hero while an altar is busy. Watch the existing hero enter the next available altar's queue. Unlock a second hero through a quest. Check a permanent death, two altars, an altar destroyed during revival and a faction switch.
- Compare faction-tagged builder and altar messages, the two builder counters and scheduler load in dumps at 3 and 7 minutes. The offline menu test is `python3 tools/shattered-legacies/ai/check_build_data.py`.

### 0.65.0 observed failures and 0.65.1 diagnostics

The first 16-bot playtest produced only four normal builder completions through 12:22. Frostwolf, Illidan and
Skywall built; accepted Archive and Pavilion orders stalled for ~3 minutes before the first version retried.
A key code problem: the original `Safe()` treated neutral passive map units as enemy threats. In the 5-minute
dump, P27 alone owned 587 units and 1234 structures. This could reject HQ anchors and construction spots without
any log. The 0.65.1 fix narrows those exclusions and logs one `builder: <faction> idle:` reason whenever it changes,
or every three minutes, to distinguish missing categories from actual no-space/no-build-menu failures.

The new native idle-order check is a heuristic: in the next test, verify that builders with valid long travel orders
are not incorrectly cancelled. One-project-per-faction remains a throughput bottleneck, and the heuristic cannot
replace generated worker build-menu data. A log with `production satisfied` means the builder believes the faction
needs no HQ recovery; it is not a promise that the faction's unit production itself is functioning.

### Earlier milestones listed for 0.65.1

Exact build-menu data generation, building-specific footprints/pathing masks and corridor checks, direct rescue
of abandoned incomplete structures, richer construction failure instrumentation, worker transport between islands,
and broader quest/objective-driven construction. Debug commands remain enabled for development and are a 1.0 gate.

---

## Brann Bronzebeard & the Explorers' League (0.89.0)

### Core design decisions (2026-12-28)

- **Slot & Force:** Brann owns **P18 (index 17)** in his own solo force `"Explorers' League"` (`Info.json` "19 Players"), colour Snow, `FoodMaximum = 10`, skipped by `FactionSurvival` and `TeamVictory`. **P15 (index 14)** stays undefined in the lobby for the Legion impostor. The `SlotPool` holds P11 (10) and P14 (13) with `reserveForForsaken` so temporary Awakened Nazjatar never starves the Forsaken betrayal split.
- **Neutral-rework readiness:** Every Brann module queries `Diplomacy.MayHire(p)` and `Diplomacy.Hunts(p)` rather than `Alignment.IsEvil` directly.
- **Boss armor (Divine -> Boss):** Column 7 in `war3mapMisc.txt` set to `Normal/Pierce/Magic=0.50, Siege=0.40, Chaos=0.55, Hero=1.00, Spells=0.60`. Seven boss-like heroes (`U00R`, `U01Z`, `UZa7`, `UZa9`, `U004`, `Uwar`, `N023`) plus Brann's bosses (`nZjn`, `nZjo`, `nZjp`, `nZjw`, `nZjx`, `nZjy`, `hZj5`) keep Divine; six non-bosses (`Ecen`, `u000`, `ZBFT`, `nglm`, `nemi`, `o01U`) moved to Hero (`check_boss_armor.py`).
- **Safe engine-test defaults (T1–T10):** V0-L7R-0N uses `AZe2` cargo hold with 0.25 s polling + script-hide fallback (T1); standard telegraph circle 350 / 2.0 s as constants in `BossConfig.cs` (T2); Unseen use `Agho + Apiv` (T3); Map Window uses Plan B text dialog while picture frames wait behind `Features.BrannMapWindow` (T4); Old Gods awakening uses Plan B hero-name ranks (`Awakened I..X`) + script stat scaling instead of raising `MaxHeroLevel` above 20 (T6); Fel Horde level drain uses `UnitStripHeroLevel` on Brann only with skill memory (T7); Legion impostor uses P15 script movement without shared control (T9).
- **Hourglass layout:** `(2, 0)` and `(3, 0)` belong to Fel Horde Demon Gates; `(3, 1)` is reserved for Brann's `AZja` (*Commission the Explorers' League* for good clients) and `AZji` (*Rumours of the Dwarf* for evil hunters).
- **Contract guardrails & weights:** Escrow conserved across all 4 ends (Complete/Failed/Abandoned/Void) + Expired; max 2 active contracts, max 1 Regional; Distress >= 35 required for Regional Contracts (<= 15 for 2 turns stabilises); pair lock 15 turns, region lock 4 turns, client cooldown 10 turns, abandon type lock 10 turns; 20-turn Aid Ledger adjusts fees (-25% to +50% / blocks L); weighted loyalty `S=1, M=2, L=3` (Ironforge DW commissions = half weight).

### Healthy balance targets (measure via `-autodump` `BRANN` section)

| Metric | Target band (60 min game) | Dial |
|---|---|---|
| Brann level at turns 10 / 25 / 40 / 60 | 5 / 10 / 14 / 17 | Contract/boss XP, catch-up rule |
| Favor income / spend | ~80 in / ~74 out, cap 15 | Route & smith Favor costs |
| Contracts completed | 10–15 (at least 5 bot postings in 60 min) | `BotClients` gold threshold (3x fee) |
| Boss fight duration (Tier I–IV) | Brann alone ~185–205 s; 40 units + Brann ~52–116 s | `BossConfig.BossPower`, Weak Point 4%, Divine col 7 |
| V0-L7R-0N wake time | Turn 38–48 (key + level 14) | Tomb level requirement, 6 obelisks |
| Nazjatar temporary bot wake | Cleans up in <= 12 turns; 0 leaked units/CPs/slots | `NazjatarAlarmBot.MaxAwakeTurns`, `SlotPool.Release` |
