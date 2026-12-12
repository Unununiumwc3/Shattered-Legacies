"""0.83.0 (T1): Offline hero command-card button checker.

Reads stock ability defaults from src/War3Api.Object/Generated/1.36.0.20257/AbilityLoader.cs + AbilityType.cs,
overlaid with mapdata/WarcraftLegacies/AbilityData/*.json, and inspects every hero unit in
mapdata/WarcraftLegacies/UnitData/*.json that has a hero skill list (uhab).

Flags:
  - ERROR: Duplicate cast button (abpx, abpy) among visible abilities on the same hero, or duplicate learn
           button (arpx, arpy) among hero skills on the same hero.
  - WARN:  Learnable hero skill (excluding Aamk Attribute Bonus) whose cast button is not on the bottom QWER
           row (abpy != 2), or a non-hero unit ability colliding with the bottom QWER row (abpy == 2).

Usage (repo root):
  python3 tools/shattered-legacies/content/check_hero_buttons.py
  python3 tools/shattered-legacies/content/check_hero_buttons.py --strict
"""
import argparse
import glob
import json
import os
import re
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
OBJ_GEN = os.path.join(ROOT, "src", "War3Api.Object", "Generated", "1.36.0.20257")

# Hidden / non-command-card abilities that do not occupy a visible button slot
HIDDEN_BASES = {"AInv", "Aloc", "Aatk", "Amov", "AIva", "AIms", "AId1", "AId2", "AId3", "AId4", "AId5",
                "AIlf", "AIsx", "AItg", "AItx", "AIx5", "Arel", "Aihn", "Awrp", "Avul", "Apiv", "Ashm",
                "A0GK", "A11J"}


def load_stock_abilities():
    enum_path = os.path.join(OBJ_GEN, "Enums", "AbilityType.cs")
    loader_path = os.path.join(OBJ_GEN, "AbilityLoader.cs")
    enum_map = {}
    if os.path.exists(enum_path):
        txt = open(enum_path, encoding="utf-8-sig").read()
        for m in re.finditer(r"(\w+)\s*=\s*(-?\d+)\s*,", txt):
            val = int(m.group(2)) & 0xFFFFFFFF
            try:
                enum_map[m.group(1)] = struct.pack("<I", val).decode("latin1")
            except Exception:
                pass

    db = {}
    if not os.path.exists(loader_path):
        return db
    txt = open(loader_path, encoding="utf-8-sig").read()
    blocks = txt.split("protected virtual ")
    t_pat = re.compile(r"(?:var ability = new (\w+)\(|AbilityType\.(\w+),)")
    n_pat = re.compile(r'\.TextName\s*=\s*"([^"]*)"')
    bx_pat = re.compile(r"\.ArtButtonPositionNormalX\s*=\s*(-?\d+)")
    by_pat = re.compile(r"\.ArtButtonPositionNormalY\s*=\s*(-?\d+)")
    rx_pat = re.compile(r"\.ArtButtonPositionResearchX\s*=\s*(-?\d+)")
    ry_pat = re.compile(r"\.ArtButtonPositionResearchY\s*=\s*(-?\d+)")
    h_pat = re.compile(r"\.StatsHeroAbilityRaw\s*=\s*(\d+)")
    for blk in blocks[1:]:
        tm = t_pat.search(blk)
        if not tm:
            continue
        ename = tm.group(1) or tm.group(2)
        cid = enum_map.get(ename)
        if not cid:
            continue
        db[cid] = {
            "base": cid,
            "name": n_pat.search(blk).group(1) if n_pat.search(blk) else cid,
            "abpx": int(bx_pat.search(blk).group(1)) if bx_pat.search(blk) else 0,
            "abpy": int(by_pat.search(blk).group(1)) if by_pat.search(blk) else 2,
            "arpx": int(rx_pat.search(blk).group(1)) if rx_pat.search(blk) else 0,
            "arpy": int(ry_pat.search(blk).group(1)) if ry_pat.search(blk) else 0,
            "aher": int(h_pat.search(blk).group(1)) if h_pat.search(blk) else 0,
        }
    return db


def load_abilities():
    db = load_stock_abilities()
    for fn in glob.glob(os.path.join(MAP, "AbilityData", "*.json")):
        d = json.load(open(fn, encoding="utf-8-sig"))
        cid = d.get("NewId") or d.get("OldId")
        old = d.get("OldId") or cid
        info = dict(db.get(old, {"base": old, "name": cid, "abpx": 0, "abpy": 2, "arpx": 0, "arpy": 0, "aher": 0}))
        info["base"] = old
        for m in d.get("Modifications", []):
            mid, val = m["Id"], m["Value"]
            if mid == "anam":
                info["name"] = str(val)
            elif mid == "abpx":
                info["abpx"] = int(val)
            elif mid == "abpy":
                info["abpy"] = int(val)
            elif mid == "arpx":
                info["arpx"] = int(val)
            elif mid == "arpy":
                info["arpy"] = int(val)
            elif mid == "aher":
                info["aher"] = int(val)
        db[cid] = info
    return db


def is_hidden(cid, info):
    if cid in HIDDEN_BASES or info["base"] in HIDDEN_BASES:
        return True
    if info["abpx"] == 0 and info["abpy"] == -11:
        return True
    return False


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--strict", action="store_true", help="Exit 1 if any fork (?Z*) hero has button collisions")
    ap.add_argument("--all", action="store_true", help="Print warnings for stock/WL heroes too (default: fork ?Z* heroes + summary)")
    args = ap.parse_args()

    abils = load_abilities()
    heroes_checked = 0
    fork_errors = []
    wl_errors = []
    fork_warns = []
    wl_warns = []

    for fn in sorted(glob.glob(os.path.join(MAP, "UnitData", "*.json"))):
        d = json.load(open(fn, encoding="utf-8-sig"))
        uid = d.get("NewId") or d.get("OldId")
        mods = {m["Id"]: m["Value"] for m in d.get("Modifications", [])}
        uhab_str = str(mods.get("uhab") or "").strip()
        if not uhab_str:
            continue
        heroes_checked += 1
        uname = str(mods.get("upro") or mods.get("unam") or uid)
        is_fork = len(uid) == 4 and uid[1] == "Z" and uid[2].islower()

        skills = [x.strip() for x in uhab_str.split(",") if len(x.strip()) == 4]
        extras = [x.strip() for x in str(mods.get("uabi") or "").split(",") if len(x.strip()) == 4]

        cast_slots = {}
        learn_slots = {}
        errs = fork_errors if is_fork else wl_errors
        warns = fork_warns if is_fork else wl_warns

        for sk in skills:
            info = abils.get(sk)
            if not info or is_hidden(sk, info):
                continue
            pos = (info["abpx"], info["abpy"])
            rpos = (info["arpx"], info["arpy"])
            if sk != "Aamk":
                if pos in cast_slots:
                    errs.append(f"{uid} ({uname}): duplicate cast button {pos} on {cast_slots[pos]} and {sk}")
                else:
                    cast_slots[pos] = sk
                if info["abpy"] != 2:
                    warns.append(f"{uid} ({uname}): hero skill {sk} ({info['name']}) not on bottom QWER row: {pos}")
            if rpos in learn_slots:
                errs.append(f"{uid} ({uname}): duplicate learn button {rpos} on {learn_slots[rpos]} and {sk}")
            else:
                learn_slots[rpos] = sk

        for ex in extras:
            info = abils.get(ex)
            if not info or is_hidden(ex, info):
                continue
            pos = (info["abpx"], info["abpy"])
            if pos in cast_slots:
                errs.append(f"{uid} ({uname}): extra ability {ex} collides with {cast_slots[pos]} at {pos}")
            elif info["abpy"] == 2:
                warns.append(f"{uid} ({uname}): extra ability {ex} ({info['name']}) sits on QWER row {pos}")

    print(f"check_hero_buttons: scanned {heroes_checked} heroes")
    print(f"  Fork (?Z*) heroes: {len(fork_errors)} error(s), {len(fork_warns)} warning(s)")
    for e in fork_errors:
        print("  [ERROR]", e)
    for w in fork_warns:
        print("  [WARN] ", w)
    print(f"  WL heroes:         {len(wl_errors)} error(s), {len(wl_warns)} warning(s)")
    if args.all:
        for e in wl_errors:
            print("  [WL-ERR] ", e)
        for w in wl_warns:
            print("  [WL-WARN]", w)
    return 1 if (args.strict and fork_errors) else 0


if __name__ == "__main__":
    sys.exit(main())
