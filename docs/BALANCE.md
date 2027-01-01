# Bot-vs-Bot Balance Benchmark

This document tracks measurable bot-vs-bot balance goals so regressions are caught immediately between versions (automatically checked by `tools/shattered-legacies/ai/dump_summary.py` and recorded in `src/WarcraftLegacies.Source/Ai/MEASUREMENTS.md`).

## Target Metrics (All-Bot Warlord / Veteran Benchmark)

1. **No starting faction falls before `20:00`** (first fallback `>= 20m`).
2. **Active regional back-and-forth through `25:00`**:
   - No team holds `> 45` Control Points before `25:00`.
   - No major fighting team drops below `8` Control Points before `15:00`.
3. **Active bot spellcasting**: no combat bot faction records `0` spell casts by `16:00` (`WLAI_stats_16m.txt` — flags missing `spell_rules.txt` entries or idle-hero/research bottlenecks).
4. **Core Design Rules**:
   - **Never nerf factions by increasing unit food cost** (standard `1` food per combat unit).
   - **Do not delay early Outland pacing** (`QuestDarkPortal` stays Turn `8/10`, `QuestBlackrock` stays Turn `9`); control runaway army composition through **Kul Tiras–style unit caps** on stronger units so factions must mix core troops too.

## Version History

| Build | Log | Mode / Diff | First Faction Fall | 20m Team CPs (Top / Low) | Key Findings & Follow-Up |
|---|---|---|---|---|---|
| `0.89.4` | `no-20261231-123910` | MP (18 bots Warlord + human Brann, 62m09s, 0 freezes) | **20m00s** (`Quel'Thalas`, `Lordaeron`); `Tauren` `25m`; `Orcs/SW/IF/Dalaran` `30m` | Old Gods `42`, Legion `33`, NE `23`, Outland `22`, SA `22` / NA `11`, Horde `12` | Fel Horde (`115` units / `406` casts at 16m) snowballed South EK; Orcs (`0` casts at 16m, `5` CPs) & Tauren (`2` casts, fell 25m) lagged in Kalimdor. Addressed in next drop: Kul Tiras–style Fel Horde caps, Orc Blademaster/Kor'kron & core buffs, Tauren Ragetotem Berserker + Rexxar Mammoth Wrangler quest + core buffs. |
