"""Map data JSON check: every modification's value must match its type, or the CLI's publish step stops with
"The JSON value could not be converted ... requires an element of type 'Number'" (0.57.0: a requirement written
without "Type": 3). Types in WL's JSON: none / 0 = integer, 1 = real, 2 = unreal, 3 = text.
Usage (repo root): python3 tools/shattered-legacies/content/check_json.py   -- run after every map data change
"""
import glob
import json
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
bad = 0
files = glob.glob(os.path.join(ROOT, "mapdata", "WarcraftLegacies", "*Data", "*.json"))
for f in files:
    d = json.load(open(f, encoding="utf-8-sig"))
    for m in d.get("Modifications", []):
        t, v = m.get("Type"), m.get("Value")
        ok = (isinstance(v, int) and not isinstance(v, bool)) if t in (None, 0) else \
            isinstance(v, str) if t == 3 else isinstance(v, (int, float))
        if not ok:
            bad += 1
            print(f"{os.path.relpath(f, ROOT)}: {m['Id']} Type={t} Value={v!r}")
# 0.63: a field's Type must be the one the map uses for that field everywhere else (a scale written as unreal, Type 2,
# where WL writes real, Type 1 -- 0.61-0.62's Oil Refinery). Fields with one dominant type (>= 95 %, >= 20 uses).
from collections import Counter, defaultdict
seen = defaultdict(Counter)
where = []
for f in files:
    for m in json.load(open(f, encoding="utf-8-sig")).get("Modifications", []):
        t = m.get("Type") or 0
        seen[m["Id"]][t] += 1
        where.append((f, m["Id"], t))
odd = 0
for f, fid, t in where:
    c = seen[fid]
    top, n = c.most_common(1)[0]
    if t != top and n >= 20 and n >= 0.95 * sum(c.values()):
        odd += 1
        bad += 1
        print(f"{os.path.relpath(f, ROOT)}: {fid} Type={t}, the map uses Type={top} ({n} of {sum(c.values())})")
# 0.86.1: every ability a unit or item names must exist -- a stock ability (War3Api's AbilityType) or one in the
# map's AbilityData. The CLI's tooltip / hero-priority migrations read each unit's ability lists, and an unknown id
# stopped the publish step ("Could not find object with key 'A0PD'": a 24p id left in the Nazjatar copy of Azshara).
import re
enum = glob.glob(os.path.join(ROOT, "src", "War3Api.Object", "Generated", "*", "Enums", "AbilityType.cs"))
stock = set(re.findall(r"\('(\w{4})'\)", open(enum[0], encoding="utf-8").read())) if enum else set()
custom = {os.path.basename(f)[:-5] for f in glob.glob(os.path.join(ROOT, "mapdata", "WarcraftLegacies", "AbilityData",
                                                                   "*.json"))}
def _ids(enum_name, kind):
    e = glob.glob(os.path.join(ROOT, "src", "War3Api.Object", "Generated", "*", "Enums", enum_name))
    ids = set(re.findall(r"\('(\w{4})'\)", open(e[0], encoding="utf-8").read())) if e else set()
    return ids | {os.path.basename(f)[:-5] for f in glob.glob(os.path.join(ROOT, "mapdata", "WarcraftLegacies", kind,
                                                                           "*.json"))}


# the other id lists the migrations read (trained / sold / upgraded-to units, researches, items): same rule
units, upgrades, items = _ids("UnitType.cs", "UnitData"), _ids("UpgradeType.cs", "UpgradeData"), \
    _ids("ItemType.cs", "ItemData")
LISTS = {"utra": units, "uupt": units, "useu": units, "ubui": units, "ures": upgrades, "usei": items, "umki": items}
missing = 0
for f in files:
    if os.path.basename(os.path.dirname(f)) != "UnitData" or not stock:
        continue
    for m in json.load(open(f, encoding="utf-8-sig")).get("Modifications", []):
        if m["Id"] in LISTS and isinstance(m.get("Value"), str):
            for t in (x.strip() for x in m["Value"].split(",")):
                if t and (len(t) != 4 or t not in LISTS[m["Id"]]):
                    missing += 1
                    bad += 1
                    print(f"{os.path.relpath(f, ROOT)}: {m['Id']} names {t!r}, which does not exist")
for f in files:
    kind = os.path.basename(os.path.dirname(f))
    fields = {"UnitData": ("uabi", "uhab"), "ItemData": ("iabi",)}.get(kind)
    if not fields or not stock:
        continue
    for m in json.load(open(f, encoding="utf-8-sig")).get("Modifications", []):
        if m["Id"] in fields and isinstance(m.get("Value"), str):
            for t in (x.strip() for x in m["Value"].split(",")):
                if t and (len(t) != 4 or (t not in stock and t not in custom)):
                    missing += 1
                    bad += 1
                    print(f"{os.path.relpath(f, ROOT)}: {m['Id']} names the ability {t!r}, which does not exist")
# 0.81.3: every custom object's base (OldId) must be a STOCK object of its kind -- the CLI's object database builds
# each one from War3Api's factory and stops the publish step on an unknown base ("The value of argument
# 'abilityType' (1935755585) is invalid": AIas instead of AIsx, Gloves of Haste).
BASES = {"AbilityData": "AbilityType.cs", "UnitData": "UnitType.cs", "UpgradeData": "UpgradeType.cs",
         "ItemData": "ItemType.cs", "BuffData": "BuffType.cs", "DestructableData": "DestructableType.cs",
         "DoodadData": "DoodadType.cs"}
stock_of = {}
for kind, enum_name in BASES.items():
    e = glob.glob(os.path.join(ROOT, "src", "War3Api.Object", "Generated", "*", "Enums", enum_name))
    stock_of[kind] = set(re.findall(r"\('(\w{4})'\)", open(e[0], encoding="utf-8").read())) if e else None
for f in files:
    kind = os.path.basename(os.path.dirname(f))
    old_id = json.load(open(f, encoding="utf-8-sig")).get("OldId")
    if kind in stock_of and stock_of[kind] and old_id and old_id not in stock_of[kind]:
        missing += 1
        bad += 1
        print(f"{os.path.relpath(f, ROOT)}: based on {old_id!r}, which is no stock object of its kind")
# 0.90.2 / 0.91.0: a periodic spell whose interval falls back to 0 on a level the base does not have freezes the game
# on the cast (AZwf). check_ability_levels.py finds these for every base from War3Api's stock data -- no hand list.
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import check_ability_levels
periodic = check_ability_levels.check(ROOT)
if periodic is None:
    print("ability levels: src/War3Api.Object/Generated is not in the checkout -- skipped")
    periodic = []
for line in periodic:
    print(f"mapdata/WarcraftLegacies/AbilityData/{line}")
periodic_bad = len(periodic)
bad += periodic_bad
print(f"json check: {len(files)} files, {bad} issues ({odd} unusual field types, {missing} unknown object ids, {periodic_bad} periodic-level gaps)")
sys.exit(1 if bad else 0)
