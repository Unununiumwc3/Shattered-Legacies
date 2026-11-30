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
# 0.90.2: multi-level periodic AoE abilities must explicitly define positive interval fields on ranks above the stock
# base level count (omitted fields on 1-level bases like ANfs/Abof evaluate to 0.00 in WC3 and can hard-freeze on cast).
PERIODIC_GUARDS = {
    "ANfs": (1, ("Hfs2", "Hfs4", "adur", "ahdu")),
    "ACfs": (1, ("Hfs2", "Hfs4", "adur", "ahdu")),
    "Abof": (1, ("Hfs2", "Hfs4", "adur", "ahdu")),
    "AHfs": (3, ("Hfs2", "Hfs4", "adur", "ahdu")),
    "ANst": (1, ("Nst1", "Nst5", "adur", "ahdu")),
    "AEtq": (1, ("Etq2", "adur", "ahdu")),
}
periodic_bad = 0
for f in files:
    if os.path.basename(os.path.dirname(f)) != "AbilityData":
        continue
    d = json.load(open(f, encoding="utf-8-sig"))
    old = d.get("OldId")
    if old not in PERIODIC_GUARDS:
        continue
    stock_lv, req_fields = PERIODIC_GUARDS[old]
    mods = d.get("Modifications", [])
    alev = next((m["Value"] for m in mods if m["Id"] == "alev"), stock_lv)
    if alev <= stock_lv:
        continue
    by_lvl = {}
    for m in mods:
        lv = m.get("Level", 0)
        if lv >= 1:
            by_lvl.setdefault(lv, {})[m["Id"]] = m.get("Value")
    for lv in range(stock_lv + 1, alev + 1):
        have = by_lvl.get(lv, {})
        for fid in req_fields:
            val = have.get(fid)
            if val is None or (isinstance(val, (int, float)) and val <= 0):
                periodic_bad += 1
                bad += 1
                print(f"{os.path.relpath(f, ROOT)}: OldId={old} L{lv} missing/non-positive {fid}={val!r}")
print(f"json check: {len(files)} files, {bad} issues ({odd} unusual field types, {missing} unknown object ids, {periodic_bad} periodic-level gaps)")
sys.exit(1 if bad else 0)
