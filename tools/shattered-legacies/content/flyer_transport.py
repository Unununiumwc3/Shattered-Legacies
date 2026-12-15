"""0.84.0 (C6 / N48): Naval transport support for flying units, Deathwing (UZwx), and Kalecgos Dragon Form (EZn1).

Usage (repo root):
  python3 tools/shattered-legacies/content/flyer_transport.py          # apply
  python3 tools/shattered-legacies/content/flyer_transport.py --check  # verify (exit 1 on drift)

Sets explicit ucar cargo weights on trainable combat flyers currently at ucar=0 plus UZwx & EZn1,
fixes EZn1 utar="air", and updates Slo3 / S000 (Load Ships) to accept air targets at 225 range.
Preserves UTF-8 BOMs on all modified files.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")

LIGHT_FLYERS = ("nZm0", "nwgs", "nbdk", "n070", "nZe4", "uZfb")  # ucar = 3
HEAVY_FLYERS = (
    "n04U", "n051", "n065", "n0AC", "n0AH", "nZd2", "nZm1", "nZw0", "ubdd",
    "UZwx", "EZn1",
)  # ucar = 5
LOAD_ABILITIES = ("Slo3", "S000")
LOAD_TARGETS = "air,friend,ground,invulnerable,vulnerable"
LOAD_RANGE = 225


def read_json(path):
    raw = open(path, "rb").read()
    had_bom = raw.startswith(b"\xef\xbb\xbf")
    data = json.loads(raw.decode("utf-8-sig"))
    return data, had_bom


def write_json(path, data, had_bom):
    enc = "utf-8-sig" if had_bom else "utf-8"
    with open(path, "w", encoding=enc, newline="\n") as f:
        f.write(json.dumps(data, indent=2, ensure_ascii=False))


def set_mod(mods, fid, value, typ=None, level=None):
    for m in mods:
        if m.get("Id") == fid and m.get("Level") == level:
            changed = (m.get("Value") != value) or (typ is not None and m.get("Type") != typ)
            m["Value"] = value
            if typ is not None:
                m["Type"] = typ
            return changed
    entry = {}
    if level is not None:
        entry["Level"] = level
    entry["Id"] = fid
    if typ is not None:
        entry["Type"] = typ
    entry["Value"] = value
    mods.append(entry)
    return True


def run(check_only=False):
    drifted = []

    for uid in LIGHT_FLYERS + HEAVY_FLYERS:
        path = os.path.join(MAP, "UnitData", uid + ".json")
        data, had_bom = read_json(path)
        mods = data["Modifications"]
        want_ucar = 3 if uid in LIGHT_FLYERS else 5
        dirty = set_mod(mods, "ucar", want_ucar)
        if uid == "EZn1":
            dirty = set_mod(mods, "utar", "air", typ=3) or dirty
        if dirty:
            drifted.append(f"UnitData/{uid}.json")
            if not check_only:
                write_json(path, data, had_bom)

    for aid in LOAD_ABILITIES:
        path = os.path.join(MAP, "AbilityData", aid + ".json")
        data, had_bom = read_json(path)
        mods = data["Modifications"]
        d1 = set_mod(mods, "atar", LOAD_TARGETS, typ=3, level=1)
        d2 = set_mod(mods, "aran", LOAD_RANGE, typ=2, level=1)
        if d1 or d2:
            drifted.append(f"AbilityData/{aid}.json")
            if not check_only:
                write_json(path, data, had_bom)

    if check_only:
        if drifted:
            print("flyer_transport --check FAILED; drifted files:", ", ".join(drifted))
            return 1
        print(f"flyer_transport: {len(LIGHT_FLYERS) + len(HEAVY_FLYERS)} flyers + {len(LOAD_ABILITIES)} load abilities OK.")
        return 0

    print(f"flyer_transport: updated {len(drifted)} file(s) ({len(LIGHT_FLYERS)} light ucar=3, {len(HEAVY_FLYERS)} heavy ucar=5, {len(LOAD_ABILITIES)} load abilities).")
    return 0


if __name__ == "__main__":
    sys.exit(run("--check" in sys.argv))
