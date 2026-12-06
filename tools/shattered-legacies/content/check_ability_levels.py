"""Ability level gaps that freeze the game (0.91.0).

A periodic spell whose interval resolves to 0 loops forever inside the engine on the cast: a HARD freeze, no Lua error,
no log line. It happens when an ability gets more levels than its base (`alev`) and a higher level leaves the field
out: WC3 then takes the stock column for that level, and the stock data of a 1-level base is 0 there (levels above 4
have no stock column at all). 0.90.2 found one by hand: Deathwing's Searing Breath (AZwf, base Abof, 3 levels) had a
0.00 full / half damage interval on levels 2 and 3 -- in the map since 0.77.

This check needs no hand list: it reads the stock values per level from War3Api's generated loader
(src/War3Api.Object/Generated/*/AbilityLoader.cs, the WC3 1.36 data) and the field names from the generated ability
classes, and looks at every ability in mapdata/WarcraftLegacies/AbilityData.
- a field whose name ends in "Interval" (a time between ticks) must be > 0 on every level (also when written as 0 by hand);
- a field whose name ends in "Delay", "Frequency" or "Period" must not FALL BACK to 0 on a level the base does not
  have (written by hand it is left alone: WL sets some on purpose, e.g. an Inferno impact delay of 0).
A field counts only if the stock base has it non-zero on level 1 or the map sets it non-zero on some level.

Usage (repo root): python3 tools/shattered-legacies/content/check_ability_levels.py   (also run by check_json.py)
Exit code 1 if anything is found.
"""
import glob
import json
import os
import re
import struct
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
HARD = re.compile(r"(?<!Per)Interval(seconds)?$") # a time between ticks ("DamagePerInterval" is an amount)
SOFT = re.compile(r"(Delay|Frequency|Period)$")
MIN_INTERVAL = 0.05  # sub-frame periodic intervals (e.g. 0.001s on AUls / TP11) stall or freeze WC3
STOCK_COLUMNS = 4  # AbilityData.slk has data columns for levels 1-4
CRITICAL_FALLBACKS = ("adur", "ahdu", "aare", "Osh3", "Osh4")
BLIND_BASE_ALIASES = {"Arsp": "ANst", "AOls": "AUls"}  # War3Api campaign bases with empty generated field tables
POCKET_FACTORY_BASES = {"ANsy", "ANs1", "ANs2", "ANs3"}
ACAS_SENSITIVE_BASES = {"AEsh", "Arpl", "Arpm", "ANpa"}  # bases where acas acts as a timing/tick field
IMPALE_BASES = {"AUim", "ACmp"}
MANA_FLARE_BASES = {"Amfl"}
SHACKLES_BASES = {"Amls"}


def _raw(number):
    return struct.pack("<I", int(number) & 0xFFFFFFFF).decode("latin1")


def _num(value):
    try:
        return float(str(value).strip().rstrip("f").strip('"'))
    except ValueError:
        return None


def _properties(path):
    """property name -> field id (e.g. DataFullDamageInterval -> Hfs2) of one generated class"""
    text = open(path, encoding="utf-8-sig").read()
    found = {}
    for m in re.finditer(r"private \w+ Get(\w+)\(int level\)\s*\{\s*return _modifications\.GetModification\((\d+), "
                         r"level\)", text):
        found[m.group(1)] = _raw(m.group(2))
    return found, text


def load_stock(root=ROOT):
    """(stock, names): stock[base id] = (levels, {field id: {level: value}}); names[base id][field id] = property
    names (the base's own class first, then every class that has the field).
    None if the generated War3Api data is not in the checkout."""
    gen = sorted(glob.glob(os.path.join(root, "src", "War3Api.Object", "Generated", "*", "AbilityLoader.cs")))
    if not gen:
        return None
    folder = os.path.dirname(gen[-1])
    base_props, _ = _properties(os.path.join(folder, "Ability.cs"))
    classes = {}
    for f in glob.glob(os.path.join(folder, "Abilities", "*.cs")):
        props, text = _properties(f)
        name = os.path.basename(f)[:-3]
        m = re.search(r"public %s\(\): base\((\d+)\)" % name, text)
        if m:
            classes[name] = (_raw(m.group(1)), props)
    names = {}
    for _, (_, props) in classes.items():
        for prop, fid in props.items():
            names.setdefault(fid, set()).add(prop)
    for prop, fid in base_props.items():
        names.setdefault(fid, set()).add(prop)
    loader = open(gen[-1], encoding="utf-8-sig").read()
    stock = {}
    for m in re.finditer(r"protected virtual (\w+) Load\w+\(ObjectDatabaseBase db\)\s*\{(.*?)\n        \}", loader, re.S):
        cls, body = m.group(1), m.group(2)
        if cls not in classes:
            continue
        rid, props = classes[cls]
        levels = re.search(r"ability\.StatsLevels = (\d+);", body)
        values = {}
        for a in re.finditer(r"ability\.(\w+)\[(\d+)\] = ([^;]+);", body):
            fid = props.get(a.group(1)) or base_props.get(a.group(1))
            if fid:
                values.setdefault(fid, {})[int(a.group(2))] = _num(a.group(3))
        stock[rid] = (int(levels.group(1)) if levels else 1, values)
    # field ids are shared by unrelated abilities (Eim1 is an amount in one class, a time in another): name a field
    # by the base ability's own class first
    own = {rid: {fid: {prop} for prop, fid in props.items()} for _, (rid, props) in classes.items()}
    for fid, props in names.items():
        for rid in own:
            own[rid].setdefault(fid, props)
    return stock, own


def check(root=ROOT):
    """list of problems (strings); None if War3Api's generated data is missing"""
    loaded = load_stock(root)
    if loaded is None:
        return None
    stock, all_names = loaded
    buff_bases = {}
    for bf in glob.glob(os.path.join(root, "mapdata", "WarcraftLegacies", "BuffData", "*.json")):
        bd = json.load(open(bf, encoding="utf-8-sig"))
        bown = os.path.basename(bf)[:-5]
        buff_bases[bown] = bd.get("OldId") or bown

    problems = []
    for f in sorted(glob.glob(os.path.join(root, "mapdata", "WarcraftLegacies", "AbilityData", "*.json"))):
        d = json.load(open(f, encoding="utf-8-sig"))
        own = os.path.basename(f)[:-5]
        base = d.get("OldId") or own
        alias = BLIND_BASE_ALIASES.get(base)
        base_levels, base_values = stock.get(base, (1, {}))
        if alias and alias in stock:
            _, alias_values = stock[alias]
            merged = dict(alias_values)
            merged.update(base_values)
            base_values = merged
        mods = d.get("Modifications", [])
        alev = next((m["Value"] for m in mods if m["Id"] == "alev" and not m.get("Level")), base_levels)
        by_level = {}
        raw_by_level = {}
        for m in mods:
            if m.get("Level", 0) >= 1:
                by_level.setdefault(m["Level"], {})[m["Id"]] = _num(m.get("Value"))
                raw_by_level.setdefault(m["Level"], {})[m["Id"]] = m.get("Value")
        if base in POCKET_FACTORY_BASES:
            for level in range(1, int(alev) + 1):
                nsy2 = raw_by_level.get(level, {}).get("Nsy2")
                if nsy2 is not None and str(nsy2).strip() == "0":
                    problems.append(f"{own} (base {base}, {alev} levels) level {level}: Nsy2 = \"0\" (invalid unit id)")
                nsy3 = by_level.get(level, {}).get("Nsy3")
                if nsy3 is not None and 0 < nsy3 < MIN_INTERVAL:
                    problems.append(f"{own} (base {base}, {alev} levels) level {level}: Nsy3 DataSpawnUnitDuration = {nsy3} (< {MIN_INTERVAL})")
        if base in ACAS_SENSITIVE_BASES and int(alev) > base_levels:
            for level in range(1, int(alev) + 1):
                written = by_level.get(level, {}).get("acas")
                fallback = base_values.get("acas", {}).get(level, 0) if level <= STOCK_COLUMNS else 0
                eff = written if written is not None else (fallback or 0)
                if eff < MIN_INTERVAL:
                    problems.append(f"{own} (base {base}, {alev} levels) level {level}: acas = {eff} (< {MIN_INTERVAL})")
        if base in IMPALE_BASES:
            for level in range(1, int(alev) + 1):
                uim4 = by_level.get(level, {}).get("Uim4")
                if uim4 is not None and uim4 < MIN_INTERVAL:
                    problems.append(f"{own} (base {base}, {alev} levels) level {level}: Uim4 DataAirTimeseconds = {uim4} (< {MIN_INTERVAL})")
        if base in MANA_FLARE_BASES:
            for level in range(1, int(alev) + 1):
                written = by_level.get(level, {}).get("mfl5")
                fallback = base_values.get("mfl5", {}).get(level, 0) if level <= STOCK_COLUMNS else 0
                eff = written if written is not None else (fallback or 0)
                if eff < MIN_INTERVAL:
                    problems.append(f"{own} (base {base}, {alev} levels) level {level}: mfl5 DataDamageCooldown = {eff} (< {MIN_INTERVAL})")
        if base in SHACKLES_BASES:
            for level in range(1, int(alev) + 1):
                abuf = raw_by_level.get(level, {}).get("abuf")
                if abuf is not None:
                    parts = [p.strip() for p in str(abuf).split(",") if p.strip()]
                    if len(parts) == 2:
                        b0 = buff_bases.get(parts[0], parts[0])
                        b1 = buff_bases.get(parts[1], parts[1])
                        if b0 != "Bmlc" or b1 != "Bmlt":
                            problems.append(f"{own} (base {base}, {alev} levels) level {level}: abuf = \"{abuf}\" (expected Bmlc,Bmlt bases, got {b0},{b1})")
        names = all_names.get(alias or base, {})
        fields = set(base_values) | {fid for lv in by_level.values() for fid in lv}
        for fid in sorted(fields):
            label = sorted(names.get(fid, ()))
            hard = any(HARD.search(n) for n in label)
            soft = any(SOFT.search(n) for n in label)
            crit = fid in CRITICAL_FALLBACKS
            if not hard and not soft and not crit:
                continue
            stock_l1 = base_values.get(fid, {}).get(1) or 0
            written_l1 = by_level.get(1, {}).get(fid)
            set_somewhere = any((lv.get(fid) or 0) > 0 for lv in by_level.values())
            if stock_l1 <= 0 and not set_somewhere:
                continue
            # For duration/area/distance fallbacks, skip if L1 was explicitly set to 0 by the map (e.g. permanent ward / single-target)
            if crit and not hard and not soft and written_l1 is not None and written_l1 <= 0:
                continue
            for level in range(1, int(alev) + 1):
                written = by_level.get(level, {}).get(fid)
                if written is not None:
                    if hard and written < MIN_INTERVAL:
                        problems.append(f"{own} (base {base}, {alev} levels) level {level}: {fid} {label[0]} = {written} (< {MIN_INTERVAL})")
                    continue
                fallback = base_values.get(fid, {}).get(level, 0) if level <= STOCK_COLUMNS else 0
                if not fallback or fallback <= 0:
                    # Skip crit fallbacks when the map only customized L1 to a tiny marker value or didn't raise above stock
                    if crit and not hard and not soft and (written_l1 is not None and written_l1 < 0.05):
                        continue
                    problems.append(f"{own} (base {base}, {alev} levels) level {level}: {fid} {label[0] if label else fid} not set, "
                                    f"falls back to 0 -- set it like the level below")
    return problems


if __name__ == "__main__":
    found = check()
    if found is None:
        print("ability levels: src/War3Api.Object/Generated is not in the checkout -- skipped")
        sys.exit(0)
    for line in found:
        print(line)
    print(f"ability levels: {len(found)} zero interval(s)")
    sys.exit(1 if found else 0)
