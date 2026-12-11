"""Check the shipped construction tables against starting workers and known unlocks.
Run after gen_build_data.py from the repo root. No game client required.
"""
import re
from pathlib import Path
import unit_scan as us

source = Path(us.SRC) / "WarcraftLegacies.Source"
tables = {}
for file in [source / "Ai/AiBuildData.g.cs", source / "ShatteredLegacies/Bot/SlBuildData.g.cs"]:
    for name, body in re.findall(r"Dictionary<int, int\[\]> (\w+) = new\(\)\s*\{(.*?)\n    \};", file.read_text(), re.S):
        entries = tables.setdefault(name, {})
        for key, values in re.findall(r"\{ (\d+), new\[\] \{ ([\d, ]+) \} \}", body):
            entries[us.code(int(key))] = [us.code(int(v)) for v in values.split(",")]
menus, required = tables["Menus"], tables["Required"]
infos = us.object_infos(us.load_consts())
assert len(infos) >= 20, "Include WarcraftLegacies.Shared/FactionObjectLimits in the checkout"
tested = 0
for faction, objects in infos.items():
    workers = [us.code(v) for _, v, cats in objects if "Builder" in cats]
    if not workers:
        continue
    options = {b for w in workers for b in menus.get(w, [])}
    for category in ("TownHall", "Barracks", "Research", "Altar"):
        candidates = {us.code(v) for _, v, cats in objects if category in cats}
        assert candidates & options, (faction, category)
    tested += 1

# Check both edges of each declared three-tier faction hall family.
chains = 0
for faction, entries in infos.items():
    tiers = {name[-1]: us.code(value) for name, value, cats in entries
             if re.search(r"_T[123]$", name) and set(cats) & {"TownHall", "Keep", "Castle"}}
    if set(tiers) == {"1", "2", "3"}:
        for source, target in (("1", "2"), ("2", "3")):
            assert tiers[target] in tables["Upgrades"].get(tiers[source], []), (faction, tiers)
        chains += 1
assert chains >= 21
assert set(tables["Upgrades"]["n081"]) == {"n000", "n05F"}
for gate in tables["Upgrades"]["n081"]:
    assert len(tables["Upgrades"][gate]) == 3
    assert "o02Z" in required[gate]
    for target in tables["Upgrades"][gate]:
        assert "o030" in required[target]
print(f"{chains} complete hall chains and both Demon Gate branches verified.")

# Shared peasant menu; Stormwind's Smithy requires BOTH Keep and Blacksmith.
assert {"h06F", "h06A", "h06K", "h06T", "hars"} <= set(menus["hpea"])
assert set(required["h06A"]) == {"h06M", "h06F"}
assert tables["Upgrades"]["h06K"] == ["h06M"]
assert tables["Upgrades"]["h06M"] == ["h06N"]
assert "h06T" in required["h06N"]
assert "h06F" not in tables["Products"] and "h06A" in tables["Products"]
assert "n04Q" in menus["u00D"] and "u00F" in menus["u00D"]
assert "ugho" not in menus and "uaco" in menus
assert "oZk3" in menus["oZke"] and "uZf3" in menus["uZf1"]

# I9 (0.82.0): every buildable structure on a worker's menu (WL AND ShatteredLegacies fork factions) must carry
# at least one valid building UnitCategory (not empty, not a combat-unit category like Flyer/Fighter).
BUILDING_CATS = {
    "TownHall", "Keep", "Castle", "GilneasManor", "Farm", "Altar", "Barracks", "Magic", "SiegeWorkshop",
    "Specialist", "FlyingBuilding", "Research", "Shop", "Tower", "Shipyard", "Waygate", "Lighthouse",
    "Teleport", "Unique",
}
CAT_RE = re.compile(
    r"\b(TownHall|Keep|Castle|GilneasManor|Shipyard|Lighthouse|Farm|Altar|Specialist|SiegeWorkshop|"
    r"Barracks|Research|Magic|Tower|Shop|Teleport|Waygate|FlyingBuilding|Builder|Elite|Support|Marksman|"
    r"Fighter|Flyer|Siege|Destroyer|Tank|Assassin|Summoner|AntiMage|AntiAir|Unique|Scout)\b"
)
consts = us.load_consts()


def audit_object_info_dir(folder):
    checked = 0
    bad = []
    for path in sorted(Path(folder).glob("*ObjectInfo.cs")):
        text = path.read_text(encoding="utf-8-sig")
        fac = path.stem.replace("ObjectInfo", "")
        by_code = {}
        for args in re.findall(r"yield return new\((.*?)\);", text, re.S):
            parts = [x.strip() for x in re.split(r",(?![^<]*>)(?![^{]*})", args, maxsplit=2)]
            raw = parts[0]
            if raw in consts:
                c = us.code(consts[raw])
            elif re.fullmatch(r"\d+", raw):
                c = us.code(int(raw))
            else:
                fm = re.search(r'FourCC\("([A-Za-z0-9]{4})"\)', raw)
                c = fm.group(1) if fm else None
            if not c:
                continue
            cats = set(CAT_RE.findall(parts[2] if len(parts) > 2 else ""))
            by_code.setdefault(c, set()).update(cats)
        workers = [c for c, cats in by_code.items() if "Builder" in cats]
        if not workers:
            continue
        checked += 1
        for w in workers:
            for b in menus.get(w, []):
                if b not in by_code:
                    continue
                cats = by_code[b]
                if not (cats & BUILDING_CATS):
                    bad.append((fac, w, b, sorted(cats)))
    return checked, bad


wl_checked, wl_bad = audit_object_info_dir(Path(us.SRC) / "WarcraftLegacies.Shared/FactionObjectLimits")
sl_checked, sl_bad = audit_object_info_dir(Path(us.SRC) / "WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits")
assert not wl_bad and not sl_bad, f"Missing/non-building categories: WL={wl_bad} SL={sl_bad}"
print(f"{tested} faction worker menus cover hall, barracks, research and altar. "
      f"Category audit passed ({wl_checked} WL + {sl_checked} fork factions).")
