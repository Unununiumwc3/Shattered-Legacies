"""Keeps the marks [HAVE] / [SIMILAR] / [NEW] of docs/24P_CONCEPTS.md true.

  python3 tools/shattered-legacies/content/check_24p_concepts.py

Units (section 2): something marked [NEW] must not exist in our map under its 24p name (a unit or hero, any id); something marked
[HAVE] must exist, with the 24p id or with the id named in the mark. Spells and mechanics (sections 3, 4): every id and every .cs
file named beside [HAVE] must exist. Run it after content was imported -- the mark changes in the same drop.
"""
import glob
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
DOC = os.path.join(ROOT, "docs", "24P_CONCEPTS.md")


def load(folder, kind):
    out = {}
    for path in glob.glob(os.path.join(ROOT, "mapdata", folder, kind, "*.json")):
        data = json.load(open(path, encoding="utf-8-sig"))
        out[data.get("NewId") or data["OldId"]] = {m["Id"]: m.get("Value") for m in data["Modifications"]}
    return out


def norm(text):
    return re.sub(r"[^a-z]", "", str(text or "").lower()).rstrip("s")


def main():
    ours, theirs = load("WarcraftLegacies", "UnitData"), load("WarcraftLegacies24p", "UnitData")
    abilities = load("WarcraftLegacies", "AbilityData")
    files = {os.path.basename(f) for f in glob.glob(os.path.join(ROOT, "src", "**", "*.cs"), recursive=True)}
    names = {}
    for code, unit in ours.items():
        for field in ("unam", "upro"):
            for part in str(unit.get(field) or "").split(","):
                names.setdefault(norm(part), []).append(code)
    names.pop("", None)
    text = open(DOC, encoding="utf-8").read()
    units = text[text.index("## 2. "):text.index("## 3. ")]
    rest = text[text.index("## 3. "):]
    problems, count = [], {"HAVE": 0, "SIMILAR": 0, "NEW": 0}
    for code, mark, note in re.findall(r"\(`(\w{4})`[^)]*\)\*\* \[(HAVE|SIMILAR|NEW)([^\]]*)\]", units):
        count[mark] += 1
        unit = theirs.get(code)
        if unit is None:
            problems.append(f"{code}: not in the 24p map")
            continue
        if mark == "NEW":
            same = names.get(norm(unit.get("upro")), []) + names.get(norm(unit.get("unam")), [])
            if same:
                problems.append(f"{code} {unit.get('unam')}: marked NEW, but we have {sorted(set(same))}")
        elif mark == "HAVE":
            named = [c for c in re.findall(r"`(\w{4})`", note) if c in ours]
            if not named and code not in ours:
                problems.append(f"{code} {unit.get('unam')}: marked HAVE, but it is not in our map")
            if not note.strip() and norm(ours.get(code, {}).get("unam")) != norm(unit.get("unam")):
                problems.append(f"{code}: same id, but another unit ({ours.get(code, {}).get('unam')})")
    for line in rest.split("\n"):
        if "[HAVE]" not in line:
            continue
        mark = line[line.index("[HAVE]"):]
        for name in re.findall(r"(\w+\.cs)`", mark):
            if name not in files:
                problems.append(f"{name}: named beside [HAVE], but no such file")
        for code in re.findall(r"`([A-Z]\w{3})`", mark):
            if code not in abilities and code not in ours and not code.startswith("R"):
                problems.append(f"{code}: named beside [HAVE], but no such ability")
    for p in problems:
        print("ERROR: " + p)
    print(f"24p concepts: {count['HAVE']} units we have, {count['SIMILAR']} similar, {count['NEW']} new, {len(problems)} error(s)")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
