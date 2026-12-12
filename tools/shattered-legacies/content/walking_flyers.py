"""0.82.0 (TODO C6): "walking flyers" -- convert faction flying units to ground pathing while keeping air combat.

- Sets umvt = "foot" (NOT "hover", so flyers cannot cross water or cliffs).
- Preserves utar = "air" explicitly and preserves stock umvh / umvf flying height.
- Does NOT change ucol (collision size) unless playtest shows body-blocking.
- Creeps, naval ships/transports, and hero/boss flyers (UZwx, EZn1, OZj6/7/a/b) are NOT converted by default.

Usage (repo root):
  python3 tools/shattered-legacies/content/walking_flyers.py --single hgry   # apply to one test unit
  python3 tools/shattered-legacies/content/walking_flyers.py --check         # verify currently enabled units
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
UNIT_DIR = os.path.join(ROOT, "mapdata", "WarcraftLegacies", "UnitData")

# 0.82.0: one-unit test set per TODO.md ("Test with one unit first (-testkit)").
# Full faction combat-flyer list comes after the hgry playtest; hero/boss flyers (UZwx Deathwing, EZn1 Kalecgos
# Dragon Form, OZj6/7/a/b Harpy heroes) are flagged in TODO.md for maintainer decision.
# 0.83.0: C6 hgry test reverted (stood on ground and could not move); kept as unapplied tool until a new approach is ready.
STOCK_HEIGHT = {
    "hgry": (240, 90),
}
ENABLED_UNITS = []


def upsert_mod(mods, fid, value, typ=None):
    for m in mods:
        if m.get("Id") == fid:
            m["Value"] = value
            if typ is not None:
                m["Type"] = typ
            elif "Type" in m:
                del m["Type"]
            return
    entry = {"Id": fid, "Value": value}
    if typ is not None:
        entry["Type"] = typ
    mods.append(entry)


def apply_unit(uid, check_only=False):
    path = os.path.join(UNIT_DIR, uid + ".json")
    raw = open(path, "rb").read()
    has_bom = raw.startswith(b"\xef\xbb\xbf")
    data = json.loads(raw.decode("utf-8-sig"))
    mods = data.get("Modifications", [])
    by_id = {m["Id"]: m.get("Value") for m in mods}
    stock_h, stock_min = STOCK_HEIGHT.get(uid, (None, None))

    if check_only:
        errs = []
        if by_id.get("umvt") != "foot":
            errs.append(f"{uid}: umvt={by_id.get('umvt')!r} (expected 'foot')")
        if by_id.get("utar") != "air":
            errs.append(f"{uid}: utar={by_id.get('utar')!r} (expected 'air')")
        if stock_h is not None and by_id.get("umvh") is None:
            errs.append(f"{uid}: missing explicit umvh (expected {stock_h})")
        return errs

    upsert_mod(mods, "umvt", "foot", typ=3)
    upsert_mod(mods, "utar", "air", typ=3)
    if stock_h is not None and "umvh" not in by_id:
        upsert_mod(mods, "umvh", stock_h, typ=2)
    if stock_min is not None and "umvf" not in by_id:
        upsert_mod(mods, "umvf", stock_min, typ=2)

    data["Modifications"] = mods
    enc = "utf-8-sig" if has_bom else "utf-8"
    nl = "\r\n" if b"\r\n" in raw else "\n"
    with open(path, "w", encoding=enc, newline=nl) as f:
        json.dump(data, f, indent=2)
        if raw.endswith(b"\n"):
            f.write("\n")
    return []


def main():
    args = sys.argv[1:]
    if "--check" in args:
        errors = []
        for uid in ENABLED_UNITS:
            errors.extend(apply_unit(uid, check_only=True))
        if errors:
            for e in errors:
                print("FAIL:", e)
            sys.exit(1)
        print(f"walking_flyers check passed ({len(ENABLED_UNITS)} unit(s): {', '.join(ENABLED_UNITS)}).")
        return

    if "--single" in args:
        idx = args.index("--single")
        if idx + 1 >= len(args):
            print("Usage: walking_flyers.py --single <unit_id>")
            sys.exit(2)
        targets = [args[idx + 1]]
    else:
        targets = list(ENABLED_UNITS)

    for uid in targets:
        apply_unit(uid, check_only=False)
    print(f"walking_flyers: updated {', '.join(targets)}")


if __name__ == "__main__":
    main()
