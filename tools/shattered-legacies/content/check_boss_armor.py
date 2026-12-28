"""Verify that ONLY designated bosses have Divine (Boss) armor across UnitData, UnitData.patch3 and War3Api stock bases.

0.89.0 (Stop 2, 6.2 / BRANN_PLAN.md 7.2):
- 7 boss-like WL/fork heroes keep Divine armor: U00R (C'Thun), U01Z (N'Zoth), UZa7 (Avatar of Sargeras),
  UZa9 (Iso'rath), U004 (Kil'jaeden), Uwar (Archimonde), N023 (Lich King).
- 6 non-bosses moved from Divine to Hero (Ecen, u000, ZBFT, nglm, nemi, o01U).
- Brann's bosses (nZjn..nZjz) and V0-L7R-0N (hZj5) use Divine armor.

Usage (repo root): python3 tools/shattered-legacies/content/check_boss_armor.py
Exit 1 if any non-boss unit has Divine armor.
"""
import glob
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))

ALLOWED_DIVINE = {
    # 7 existing boss-like heroes (BRANN_PLAN.md D15 / 7.2 / Q11)
    "U00R", "U01Z", "UZa7", "UZa9", "U004", "Uwar", "N023",
    # Brann bosses (Stop 2: B1-B3; Stop 3: B4-B12 & V0-L7R-0N)
    "nZjn", "nZjo", "nZjp", "hZj5",
}


def load_stock_divine():
    loader = glob.glob(os.path.join(ROOT, "src", "War3Api.Object", "Generated", "*", "UnitLoader.cs"))
    ut_enum = glob.glob(os.path.join(ROOT, "src", "War3Api.Object", "Generated", "*", "Enums", "UnitType.cs"))
    if not loader or not ut_enum:
        return set()
    enum_to_id = {}
    for m in re.finditer(r"\('(\w{4})'\).*?\n\s*(\w+)\s*=", open(ut_enum[0], encoding="utf-8-sig").read()):
        enum_to_id[m.group(2)] = m.group(1)
    txt = open(loader[0], encoding="utf-8-sig").read()
    stock = set()
    for m in re.finditer(r'var unit = new Unit\(UnitType\.(\w+), db\);(.*?)\n        \}', txt, re.S):
        ename, body = m.group(1), m.group(2)
        if '"divine"' in body.lower() and ename in enum_to_id:
            stock.add(enum_to_id[ename])
    return stock


def main():
    stock_divine = load_stock_divine()
    found = []
    unexpected = []
    for folder in ("UnitData", "UnitData.patch3"):
        for f in sorted(glob.glob(os.path.join(ROOT, "mapdata", "WarcraftLegacies", folder, "*.json"))):
            d = json.load(open(f, encoding="utf-8-sig"))
            oid = os.path.basename(f)[:-5]
            old = d.get("OldId")
            mods = {m["Id"]: m.get("Value") for m in d.get("Modifications", [])}
            udty = mods.get("udty")
            is_divine = (udty == "divine") or (udty is None and old in stock_divine)
            if is_divine:
                unam = mods.get("unam", mods.get("upro", ""))
                found.append((folder, oid, old, unam))
                if oid not in ALLOWED_DIVINE:
                    unexpected.append((folder, oid, old, unam))
    for folder, oid, old, unam in unexpected:
        print(f"ERROR: non-boss unit has Divine armor: {folder}/{oid} (base={old}, name={unam!r})")
    print(f"check_boss_armor: {len(found)} Divine (boss) unit(s), {len(unexpected)} unexpected")
    return 1 if unexpected else 0


if __name__ == "__main__":
    sys.exit(main())
