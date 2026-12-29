#!/usr/bin/env python3
"""Static checks for Brann Bronzebeard & the Explorers' League (0.89.2, Section 12).

Checks:
  1. Every text key used in Adventurer/ (Tell.PlayKey, NpcManager.Spawn, LineKey=) exists in brann_lines.tsv.
  2. Every Cue.Play* string literal exists in Cue.cs.
  3. Hero base data (HZj0, HZj1) explicitly sets primary attribute (upra), walk/run speed (uwal, urun), and voice (usnd).
  4. Every equipment piece in EquipCatalog.cs has an obtainable source (shop, upgrade chain, J1 claw, or specialty forge).
  5. Clickable client menus do not silently discard ContractEngine.Post results.

Flags:
  --strict-all   Fail on checks gated for later drops (equipment reachability, HZj1 anim speeds).
  --drop N       Enforce checks expected to pass at Drop N (default: 0 = report warnings for future drops).
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
ADV_DIR = ROOT / "src" / "WarcraftLegacies.Source" / "ShatteredLegacies" / "Adventurer"
LINES_TSV = ROOT / "src" / "WarcraftLegacies.Source" / "ShatteredLegacies" / "Content" / "brann_lines.tsv"
UNIT_DATA = ROOT / "mapdata" / "WarcraftLegacies" / "UnitData"


def load_line_keys() -> set[str]:
    keys = set()
    for line in LINES_TSV.read_text(encoding="utf-8").splitlines():
        if not line or line.startswith("#"):
            continue
        parts = line.split("\t")
        if parts and parts[0] != "key":
            keys.add(parts[0].strip())
    return keys


def check_text_keys() -> list[str]:
    valid = load_line_keys()
    issues = []
    patterns = [
        re.compile(r'Tell\.PlayKey\s*\([^,]+,\s*"([^"]+)"'),
        re.compile(r'LineKey\s*=\s*"([^"]+)"'),
        re.compile(r'NpcManager\.Spawn\s*\([^,]+,[^,]+,[^,]+,[^,]+,[^,]+,\s*"([^"]+)"'),
    ]
    for cs in sorted(ADV_DIR.rglob("*.cs")):
        if cs.name.endswith(".g.cs"):
            continue
        text = cs.read_text(encoding="utf-8")
        for pat in patterns:
            for m in pat.finditer(text):
                key = m.group(1)
                if not key:
                    continue
                if key.endswith("."):
                    if not any(v.startswith(key) for v in valid):
                        line_no = text.count("\n", 0, m.start()) + 1
                        issues.append(f"MISSING LINE PREFIX '{key}' at {cs.relative_to(ROOT)}:{line_no}")
                elif key not in valid:
                    line_no = text.count("\n", 0, m.start()) + 1
                    issues.append(f"MISSING LINE KEY '{key}' at {cs.relative_to(ROOT)}:{line_no}")
    return issues


def check_sound_keys() -> list[str]:
    cue_cs = ADV_DIR / "Story" / "Cue.cs"
    if not cue_cs.exists():
        return ["MISSING Story/Cue.cs"]
    cue_text = cue_cs.read_text(encoding="utf-8")
    valid = set(re.findall(r'internal\s+const\s+string\s+\w+\s*=\s*"([^"]+)"', cue_text))
    issues = []
    pat = re.compile(r'Cue\.Play(?:All|Near)?\s*\(\s*"([^"]+)"')
    for cs in sorted(ADV_DIR.rglob("*.cs")):
        text = cs.read_text(encoding="utf-8")
        for m in pat.finditer(text):
            key = m.group(1)
            if key not in valid:
                line_no = text.count("\n", 0, m.start()) + 1
                issues.append(f"UNKNOWN SOUND KEY '{key}' at {cs.relative_to(ROOT)}:{line_no}")
    return issues


def check_hero_fields(drop: int) -> list[str]:
    issues = []
    reqs = {
        "HZj0": ["upra", "usnd"] + (["uwal", "urun"] if drop >= 8 else []),
        "HZj1": ["usnd"] if drop >= 8 else [],
    }
    for uid, fields in reqs.items():
        if not fields:
            continue
        p = UNIT_DATA / f"{uid}.json"
        if not p.exists():
            issues.append(f"MISSING {p.relative_to(ROOT)}")
            continue
        data = json.loads(p.read_text(encoding="utf-8-sig"))
        present = {m["Id"]: m.get("Value") for m in data.get("Modifications", [])}
        for f in fields:
            if f not in present:
                issues.append(f"HERO {uid}.json missing explicit field '{f}' (inherited from base)")
        if uid == "HZj0" and "upra" in present and present["upra"] != "INT":
            issues.append(f"HERO HZj0.json upra={present['upra']!r}, expected 'INT'")
        if uid == "HZj1" and drop >= 8 and present.get("usnd") != "Rifleman":
            issues.append(f"HERO HZj1.json usnd={present.get('usnd')!r}, expected 'Rifleman'")
    return issues


def check_equipment_sources() -> list[str]:
    cat_cs = ADV_DIR / "Equipment" / "EquipCatalog.cs"
    smith_cs = ADV_DIR / "Equipment" / "Smith.cs"
    ws_cs = ADV_DIR / "World" / "Workshops.cs"
    if not cat_cs.exists():
        return []
    cat = cat_cs.read_text(encoding="utf-8")
    smith = smith_cs.read_text(encoding="utf-8") if smith_cs.exists() else ""
    ws = ws_cs.read_text(encoding="utf-8") if ws_cs.exists() else ""
    hZjb = json.loads((UNIT_DATA / "hZjb.json").read_text(encoding="utf-8-sig"))
    shop_items = set()
    for m in hZjb.get("Modifications", []):
        if m["Id"] == "umki":
            shop_items |= {x.strip() for x in str(m.get("Value", "")).split(",") if x.strip()}
    # Also allow items added dynamically in Workshops.cs (Drop 8/9)
    shop_items |= set(re.findall(r'FourCC\("([A-Za-z0-9]{4})"\)', ws))
    # J1 claw IZj0 is granted directly by JournalJ1
    shop_items.add("IZj0")

    entries = re.findall(
        r'Add\("([^"]+)",\s*"([^"]+)",\s*Slot\w+,\s*(Tier\w+),\s*"([^"]*)",\s*"([^"]*)",\s*"([^"]*)"',
        cat,
    )
    by_id = {e[0]: e for e in entries}
    specialty_forged = "DirectForge" in smith or "UpgradeFromId == \"\"" in smith or "string.IsNullOrEmpty(e.UpgradeFromId)" in smith

    issues = []
    for code, name, tier, src, upg, town in entries:
        if tier == "TierField":
            if not src or src not in shop_items:
                issues.append(f"UNREACHABLE EQUIP {code} ({name}): source '{src}' not sold in workshop/J1")
        elif tier in ("TierRelic", "TierTitan"):
            if upg:
                if upg not in by_id:
                    issues.append(f"BROKEN UPGRADE {code} ({name}): UpgradeFrom '{upg}' missing")
            elif not specialty_forged:
                issues.append(f"UNREACHABLE EQUIP {code} ({name}): no SourceClassicId and no UpgradeFromId")
    return issues


def check_click_feedback() -> list[str]:
    board_cs = ADV_DIR / "Contracts" / "Board.cs"
    if not board_cs.exists():
        return []
    text = board_cs.read_text(encoding="utf-8")
    issues = []
    if re.search(r'(?m)^\s*ContractEngine\.Post\s*\(', text):
        issues.append("Board.cs discards return value of ContractEngine.Post (A10)")
    return issues


def main() -> int:
    drop = 0
    for i, a in enumerate(sys.argv[1:]):
        if a == "--strict-all":
            drop = 10
        elif a == "--drop" and i + 2 < len(sys.argv):
            drop = int(sys.argv[i + 2])

    errors = []
    warnings = []

    def add(lst, enforce):
        if enforce:
            errors.extend(lst)
        else:
            warnings.extend(lst)

    add(check_text_keys(), drop >= 1)
    add(check_sound_keys(), True)
    add(check_hero_fields(drop), drop >= 1)
    add(check_equipment_sources(), drop >= 9)
    add(check_click_feedback(), drop >= 1)

    for w in warnings:
        print(f"[WARN] {w}")
    for e in errors:
        print(f"[FAIL] {e}")
    print(f"check_brann (drop={drop}): {len(errors)} errors, {len(warnings)} warnings")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
