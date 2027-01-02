"""0.89.5: Clean 20-slot lobby & 3-slot hidden SlotPool migration.

  python3 tools/shattered-legacies/content/slot_pool_0895.py [--check]

Actions:
  1. Re-owns all preplaced units on P21 (OwnerId 20) -> Neutral Aggressive (OwnerId 24) in
     mapdata/WarcraftLegacies/Units/*.json, freeing P21 from frame 0 with zero gameplay change.
  2. Updates mapdata/WarcraftLegacies/Info.json:
     - Removes P11 (Id 10) and P14 (Id 13) from Players (no pool slots in the lobby).
     - Adds/keeps P22 (Id 21) as fixed Computer lobby slot "NPC Events" (20 lobby slots total:
       18 standard factions + Explorers' League + NPC Events).
     - Moves bits 14, 20, 21 out of Force 0 ("Scourge, Legion") into Force 6 ("NPC") so no hidden
       or event slot inherits Scourge/Legion alliances (preserving Force 0's high bits 24..31).
     - Equalizes TechData & UpgradeData bitmasks for pid 13, 20, 21 to match pid 10 (P11).
"""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MAP = ROOT / "mapdata" / "WarcraftLegacies"
INFO_PATH = MAP / "Info.json"
UNITS_DIR = MAP / "Units"

POOL_PIDS = (10, 13, 20)
EVENT_PID = 21
FREE_PID = 14
NPC_FORCE_BITS = (10, 13, 14, 20, 21)


def read_json_preserve_meta(path: Path):
    raw = path.read_bytes()
    has_bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    crlf = "\r\n" in text
    trailing_nl = text.endswith("\n")
    return json.loads(text), has_bom, crlf, trailing_nl


def write_json_preserve_meta(path: Path, data, has_bom: bool, crlf: bool, trailing_nl: bool):
    text = json.dumps(data, indent=2, ensure_ascii=False)
    if trailing_nl:
        text += "\n"
    if crlf:
        text = text.replace("\n", "\r\n")
    raw = text.encode("utf-8")
    if has_bom:
        raw = b"\xef\xbb\xbf" + raw
    path.write_bytes(raw)


def migrate_units(check_only: bool) -> int:
    changed_units = 0
    changed_files = 0
    for p in sorted(UNITS_DIR.glob("*.json")):
        data, has_bom, crlf, trailing_nl = read_json_preserve_meta(p)
        units = data if isinstance(data, list) else data.get("Units", [])
        file_hits = 0
        for u in units:
            if u.get("OwnerId") == 20:
                u["OwnerId"] = 24
                file_hits += 1
        if file_hits:
            changed_units += file_hits
            changed_files += 1
            if not check_only:
                write_json_preserve_meta(p, data, has_bom, crlf, trailing_nl)
    return changed_units, changed_files


def migrate_info(check_only: bool) -> list[str]:
    issues = []
    data, has_bom, crlf, trailing_nl = read_json_preserve_meta(INFO_PATH)

    # 1. Players: remove pool slots (10, 13); ensure P22 (21) is fixed Computer "NPC Events"
    players = data["Players"]
    kept = [pl for pl in players if pl["Id"] not in (10, 13, 21)]
    npc_events = {
        "Id": 21,
        "Controller": 2,
        "Race": 3,
        "Flags": 1,
        "Name": "NPC Events",
        "StartPosition": {"X": -21824, "Y": -29112},
        "AllyLowPriorityFlags": 0,
        "AllyHighPriorityFlags": 0,
        "EnemyLowPriorityFlags": 0,
        "EnemyHighPriorityFlags": 0,
    }
    kept.append(npc_events)
    kept.sort(key=lambda pl: pl["Id"])
    if kept != players:
        issues.append(f"Players differ (expected {len(kept)} slots with P22 'NPC Events' and no P11/P14)")
        data["Players"] = kept

    # 2. Forces: remove bits 14, 20, 21 from Force 0 (keeping high bits 24..31); place 10, 13, 14, 20, 21 in Force 6
    forces = data["Forces"]
    f0 = forces[0]
    f0_u32 = f0["Players"] & 0xFFFFFFFF
    for b in (14, 20, 21):
        f0_u32 &= ~(1 << b)
    f0_new = f0_u32 - 0x100000000 if f0_u32 & 0x80000000 else f0_u32
    if f0["Players"] != f0_new:
        issues.append(f"Force 0 Players {f0['Players']} != {f0_new}")
        f0["Players"] = f0_new

    f6 = forces[6]
    f6_new = 0
    for b in NPC_FORCE_BITS:
        f6_new |= (1 << b)
    if f6["Players"] != f6_new:
        issues.append(f"Force 6 Players {f6['Players']} != {f6_new}")
        f6["Players"] = f6_new

    # 3. Equalize TechData & UpgradeData bitmasks for pid 13, 20, 21 to match pid 10 (proven working P11)
    for key in ("TechData", "UpgradeData"):
        arr = data.get(key, [])
        diffs = 0
        for entry in arr:
            mask = entry["Players"] & 0xFFFFFFFF
            bit10 = (mask >> 10) & 1
            new_mask = mask
            for target_pid in (13, 20, 21):
                if bit10:
                    new_mask |= (1 << target_pid)
                else:
                    new_mask &= ~(1 << target_pid)
            new_val = new_mask - 0x100000000 if new_mask & 0x80000000 else new_mask
            if new_val != entry["Players"]:
                entry["Players"] = new_val
                diffs += 1
        if diffs:
            issues.append(f"{key}: {diffs} entries aligned to pid 10")

    if issues and not check_only:
        write_json_preserve_meta(INFO_PATH, data, has_bom, crlf, trailing_nl)
    return issues


def main():
    check_only = "--check" in sys.argv
    u_count, f_count = migrate_units(check_only)
    info_issues = migrate_info(check_only)
    if check_only:
        if u_count or info_issues:
            print(f"FAIL slot_pool_0895: {u_count} OwnerId=20 units in {f_count} files; Info.json: {info_issues}")
            sys.exit(1)
        print("OK slot_pool_0895: 0 OwnerId=20 units, Info.json clean (20 lobby slots, Force 6 NPC, aligned masks).")
        return

    print(f"slot_pool_0895.py: migrated {u_count} units across {f_count} files (OwnerId 20 -> 24).")
    for msg in info_issues:
        print(f"  Info.json: {msg}")
    if not info_issues:
        print("  Info.json: already up to date.")


if __name__ == "__main__":
    main()
