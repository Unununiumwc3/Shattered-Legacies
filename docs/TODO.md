# TODO

Open work and checks only. `[you]` = needs a decision or in-game data from the maintainer, `[ai]` = implementation
work. A finished item is deleted here and recorded in `CHANGELOG.md`; designs and ideas go to `docs/DESIGN.md`; how to
test: `docs/TESTING.md`. The lists before 0.80.2 (playtest lists 0.46 - 0.72, phase plans, old bug lists) are in
`docs/history/TODO-archive.md` -- not reviewed yet, see the first item.

## Check now (0.80.1)

- [you] **Wise Council, bot path** (2 min): `-testkit council` with autopilot ON -- the bot spends the points of The
  Dark Prophet and Lady Vashj; Wise Council must stay unlearned, the game must not freeze, and `WLAI_checkpoint.txt`
  shows `op=learn hero=OZxj` lines (with `-trace freeze` or `-autodump` on). If the points stay unspent, the spawn's
  level-up did not reach the bot -- then this check cannot be done this way; say so.
- [you] **Wise Council, players** (2 min): `-autopilot off`, `-testkit council`; learn Wise Council by hand on The
  Dark Prophet, level 1, then level 2; then on Lady Vashj (one hero per session). A freeze here = human players are hit
  too: `A033` / `A0OF` need a non-item base (e.g. a unit ability + the effect in C#).
- [you] **A full game with The Dark Prophet in it**, with `-autodump`, well past 53 min. The 0.80.1 game ran past 60
  min, but `WLAI_checkpoint.txt` had no `op=learn hero=OZxj` line: he never came into play (the Zandalari are the
  Orcish Horde's fallback) or never levelled -- no evidence yet. A freeze anyway: do NOT close the game, run the
  post-mortem (`docs/TESTING.md`, "If the game freezes").
- [ai] Once these are in: players hit -> rebuild `A033` / `A0OF`; not hit -> `docs/LESSONS.md` "Open" stays open
  (why only this skill and hero).
- [you] War3Log: are the `model creation failed - ` lines with an empty path gone (0.80.1 guards three sources)? If
  not, how often -- the source is then elsewhere (fork code).
- [you] The 0.80.0 playtest items:
  - Gates: every gate a bot owns stands open -- from the start, after a capture, and gates that spawn later in
    the game; a gate a player owns is his to switch (he can still use a bot ally's open gate). Armies (yours and the
    bots') pass Stormwind's / Quel'thalas' / Lordaeron's gates; nobody gets stuck in a gate that closes. Heartbeat
    line "gates": "closed now (N of bots)" stays at 0 of bots; "closed again" counts players' and bots' switches.
  - Fork content on the scheduler (0.91.0: 46 repeating timers -> `AiApi.Every`): Kezan oil / trade / slave camps
    / bombers, Quilboar plague, Deepholm, Maw of Madness, Acherus flight, Centaur wind rush / blood feast, Ashtongue,
    Garithos, Amnennar, Hourglass and the objectives behave as in 0.90.2 (same periods, rounded to 0.25 s).
  - Recall: at most 24 own + 24 allied units per call (heroes first), none left on a hill they cannot leave (dump
    line "recall": "put back on the landing level").
  - Nafien's Bear's Charge no longer ends on a cliff the bear cannot leave.
  - One multiplayer game with two clients up to minute 2 (the 0.90.1 start drop) -- 0.91.0 changes code that
    runs in the first minute (the fork's timers, the log folder, the gates).

## Next round

- [you] Review `docs/history/TODO-archive.md` (bot and map lists up to 0.80.1): move what is still open back here,
  drop the rest.
- [ai] Bring `docs/FEATURES.md` "Timelines" and "Void dungeons" up to the code (their state is 0.87 - 0.89 in parts).

## Map: open design

- `[you]` **Ethereal path quests (§4.3)**: Choose the two competing quest objectives for the Ethereals (Fel Horde's fallback).
  - **Confirmed sequence**: The faction arrives as the **Ethereals** and receives two competing quests. Completing one immediately fails the other and unlocks the matching elite research. Researching that elite choice grants the faction its final name (**Consortium** or **Protectorate**) and its path rewards; until the research finishes, the faction keeps the **Ethereals** name. Bots must be able to pursue either quest and research the unlocked path, and simultaneous completions must resolve as a single choice.
  - **Open question (objectives to choose)**: Candidate ideas include a deliberate trade contract to Halaa and Shattrath for the Consortium and a prisoner rescue for the Protectorate, or centering both quests on a single captive (ransom delivery vs breakout). Gameplay implementation is deferred until the objectives are settled.

## Map: win rule and game length

- `[you]` Goal: a game ends with ONE winner after **100-140 min**, and the winner has to capture everything. WL's rule
  today: a TEAM wins at 90 CPs (`ControlPointVictory.CpsVictory`). Needs the fork's own rule (an `[SL]` change).
- Caution: "everything" must mean every CAPTURABLE CP -- some CPs are invulnerable / quest-locked and can never fall.
  The last few CPs (islands) make long tails; a share (e.g. 95 %) or "all capitals + N %" ends cleaner. Bots must be
  able to reach them all (ferries).
- Measurement: the dump pins when a team first reaches 80 / 90 CPs; the actual winner / victory is not recorded yet
  (bot debug item "winner record", `docs/history/TODO-archive.md`, bot part "Smaller work").
