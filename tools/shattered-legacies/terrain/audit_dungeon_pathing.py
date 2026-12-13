"""0.83.0 (I27): Audit runtime pathing of void dungeons against PathingMap.json + destructables + doodads.

Simulates WC3 runtime ground pathing:
  - Base cells from mapdata/WarcraftLegacies/PathingMap.json (unwalkable bit 0x02).
  - Overlays every non-walkable destructable's runtime pathing footprint (bptx, from stock War3Api.Object +
    mapdata/WarcraftLegacies/DestructableData/*.json).
  - Checks connected components between each dungeon's landmarks (gates, CPs, key spots).
  - Reports:
      1. Disconnected landmarks and the destructables sitting on the cut between components.
      2. Invisible pathing blockers (YTpb/YTpc/YTfb/YTfc/B009/B011/etc.) sitting on walkable floor.
      3. Blocking doodads (non-empty dptx) whose footprint is NOT baked into PathingMap.json (units walk through them).

Usage (from repo root):
  python3 tools/shattered-legacies/terrain/audit_dungeon_pathing.py
  python3 tools/shattered-legacies/terrain/audit_dungeon_pathing.py --dungeon Azjol-Nerub
  python3 tools/shattered-legacies/terrain/audit_dungeon_pathing.py --strict
"""
import argparse
import json
import math
import os
import re
import struct
import sys
from collections import Counter, deque

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
OBJ_GEN = os.path.join(ROOT, "src", "War3Api.Object", "Generated", "1.36.0.20257")

MINX, MINY = -28672, -32256
CELL = 32

# Dungeons and their key runtime landmarks (name, x, y). Coordinates match VoidDungeons.cs / AzjolNerub.cs / dungeon_content.py.
DUNGEONS = {
    "Azjol-Nerub": {
        "rect": (-23168, -31744, -13952, -24704),
        "landmarks": [
            ("Gilded Gate (Tunnel Entry)", -22900, -31160),
            ("Lower Azjol Hall", -20160, -29600),
            ("Lower East Arch", -17500, -29600),
            ("Spider Throne (Upper)", -20060, -25740),
            ("Azjol-Nerub CP (Upper)", -19904, -26432),
            ("Sapphiron Gate Arrival", -15620, -25456),
            ("Icecrown Gate Arrival", -19923, -29226),  # 0.83.1: the west archway
        ],
    },
    "Nerubian Tunnels": {
        "rect": (-28672, -32000, -24576, -13440),
        "landmarks": [
            ("AQ Entry Hall", -26700, -17900),
            ("Waystone 1", -26656, -16416),
            ("Waystone 2", -26336, -26656),
            ("Waystone 3", -27040, -29024),
            ("Tunnel End (West of Gilded Gate)", -25088, -31168),
        ],
    },
    "Deepholm": {
        "rect": (-28416, -1920, -23552, 10368),
        "landmarks": [
            ("Base Core", -27116, 180),
            ("Ritual Circle", -25066, -20),
            ("Deathwing Forge", -24416, -970),
            ("Therazane Throne", -25266, 4480),
            ("Masters Gate", -26926, 5980),
            ("Lorthuna Gate", -27636, 8330),
            ("Exit Gate Arrival", -27636, 9474),
        ],
    },
    "Deadmines": {
        "rect": (-28672, 16512, -24576, 25088),
        "landmarks": [
            ("Entrance Arrival", -27936, 23840),
            ("Arena Inside (Brutus)", -28096, 18112),  # 0.83.1: void_layout_0831.py
            ("Arena Outside East", -26816, 18176),
        ],
    },
    "Shadowforge": {
        "rect": (-20736, 21120, -14208, 24832),
        "landmarks": [
            ("Entrance Arrival", -16928, 22980),
        ],
    },
    "Nazjatar": {
        "rect": (9472, -32000, 17280, -26624),
        "landmarks": [
            ("Entrance Arrival", 14144, -30336),
        ],
    },
    "Timbermaw": {
        "rect": (-23808, 13056, -21760, 14976),
        "landmarks": [
            ("Entrance Arrival", -22116, 14010),
            ("Spawn Clearing", -22788, 13412),
        ],
    },
    "Exodar": {
        "rect": (-28672, 11648, -25472, 14976),
        "landmarks": [
            ("Airlock Arrival", -25974, 14029),
        ],
    },
}

# Known stock pathing textures whose dimensions are not literal WxH in the filename
NAMED_PATH_SIZES = {
    "pathtextures\\gate1path.tga": (12, 4),
    "pathtextures\\gate2path.tga": (4, 12),
    "pathtextures\\gate1death.tga": (12, 4),
    "pathtextures\\gate2death.tga": (4, 12),
    "pathtextures\\icecrowngate1path.tga": (12, 4),
    "pathtextures\\icecrowngate2path.tga": (4, 12),
    "pathtextures\\icecrowngate3path.tga": (12, 12),
    "pathtextures\\icecrowngate4path.tga": (12, 12),
    "pathtextures\\stonewall1path.tga": (4, 4),
    "pathtextures\\stonewall2path.tga": (4, 4),
    "pathtextures\\stonewall3path.tga": (4, 4),
    "pathtextures\\stonewall4path.tga": (4, 4),
    "pathtextures\\pathblocker.tga": (2, 2),
    "pathtextures\\pathblockerlarge.tga": (4, 4),
    "pathtextures\\pathblockerboth.tga": (2, 2),
    "pathtextures\\pathblockerbothlarge.tga": (4, 4),
    "pathtextures\\barricade.tga": (4, 4),
    "pathtextures\\cagedoodad.tga": (4, 4),
    "pathtextures\\mushroompath.tga": (4, 4),
    "pathtextures\\citybuilding1.tga": (8, 8),
    "pathtextures\\citybuilding2.tga": (8, 8),
    "pathtextures\\citybuilding3.tga": (8, 8),
    "pathtextures\\citybuilding4.tga": (8, 8),
    "pathtextures\\rockchunk.tga": (4, 4),
}


def code(v):
    return struct.pack("<I", v).decode("latin1")


def load_json(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def parse_enum_ids(enum_path):
    """Map EnumName -> 4-char rawcode from War3Api.Object/Generated/.../Enums/*.cs."""
    out = {}
    if not os.path.exists(enum_path):
        return out
    txt = open(enum_path, encoding="utf-8-sig").read()
    # Format: /// 'ATtr' ... \n AshenvaleTreeWall = 1919243329,
    for m in re.finditer(r"(\w+)\s*=\s*(-?\d+)\s*,", txt):
        name, val = m.group(1), int(m.group(2)) & 0xFFFFFFFF
        try:
            out[name] = struct.pack("<I", val).decode("latin1")
        except Exception:
            pass
    return out


def parse_loader(loader_path, enum_map, is_destructable):
    """Parse stock DestructableLoader.cs or DoodadLoader.cs -> {rawcode: dict}."""
    db = {}
    if not os.path.exists(loader_path):
        return db
    txt = open(loader_path, encoding="utf-8-sig").read()
    blocks = txt.split("protected virtual ")
    type_pat = re.compile(r"new (?:Destructable|Doodad)\((?:DestructableType|DoodadType)\.(\w+),")
    name_pat = re.compile(r'\.TextName\s*=\s*"([^"]*)"')
    model_pat = re.compile(r'\.ArtModelFileRaw\s*=\s*"([^"]*)"')
    ptx_pat = re.compile(r'\.PathingPathingTextureRaw\s*=\s*"([^"]*)"')
    walk_pat = re.compile(r'\.Pathing(?:Is)?WalkableRaw\s*=\s*(\d+)')
    frot_pat = re.compile(r'\.ArtFixedRotation\s*=\s*([-\d.]+)f?')
    for blk in blocks[1:]:
        tm = type_pat.search(blk)
        if not tm:
            continue
        cid = enum_map.get(tm.group(1))
        if not cid:
            continue
        nm = name_pat.search(blk)
        mm = model_pat.search(blk)
        pm = ptx_pat.search(blk)
        wm = walk_pat.search(blk)
        rm = frot_pat.search(blk)
        ptx = pm.group(1) if pm else ""
        if ptx.lower() in ("_", "none"):
            ptx = ""
        db[cid] = {
            "kind": "destructable" if is_destructable else "doodad",
            "name": nm.group(1) if nm else cid,
            "model": mm.group(1) if mm else "",
            "ptx": ptx,
            "walkable": int(wm.group(1)) if wm else 0,
            "fixed_rot": float(rm.group(1)) if rm else -1.0,
        }
    return db


def load_object_db():
    dest_enum = parse_enum_ids(os.path.join(OBJ_GEN, "Enums", "DestructableType.cs"))
    dood_enum = parse_enum_ids(os.path.join(OBJ_GEN, "Enums", "DoodadType.cs"))
    dest = parse_loader(os.path.join(OBJ_GEN, "DestructableLoader.cs"), dest_enum, True)
    dood = parse_loader(os.path.join(OBJ_GEN, "DoodadLoader.cs"), dood_enum, False)

    # Overlay custom DestructableData
    ddir = os.path.join(MAP, "DestructableData")
    if os.path.isdir(ddir):
        for fn in os.listdir(ddir):
            if not fn.endswith(".json"):
                continue
            d = load_json(os.path.join(ddir, fn))
            cid = d.get("NewId") or d.get("OldId")
            base = dict(dest.get(d.get("OldId"), {"kind": "destructable", "name": cid, "model": "", "ptx": "", "walkable": 0, "fixed_rot": -1.0}))
            base["kind"] = "destructable"
            for m in d.get("Modifications", []):
                mid, val = m["Id"], m["Value"]
                if mid == "bnam":
                    base["name"] = str(val)
                elif mid == "bfil":
                    base["model"] = str(val)
                elif mid == "bptx":
                    base["ptx"] = "" if str(val).lower() in ("_", "none") else str(val)
                elif mid == "bwal":
                    base["walkable"] = int(val)
                elif mid == "bfxr":
                    base["fixed_rot"] = float(val)
            dest[cid] = base

    # Overlay custom DoodadData
    dodir = os.path.join(MAP, "DoodadData")
    if os.path.isdir(dodir):
        for fn in os.listdir(dodir):
            if not fn.endswith(".json"):
                continue
            d = load_json(os.path.join(dodir, fn))
            cid = d.get("NewId") or d.get("OldId")
            base = dict(dood.get(d.get("OldId"), {"kind": "doodad", "name": cid, "model": "", "ptx": "", "walkable": 0, "fixed_rot": -1.0}))
            base["kind"] = "doodad"
            for m in d.get("Modifications", []):
                mid, val = m["Id"], m["Value"]
                if mid == "dnam":
                    base["name"] = str(val)
                elif mid == "dfil":
                    base["model"] = str(val)
                elif mid == "dptx":
                    base["ptx"] = "" if str(val).lower() in ("_", "none") else str(val)
                elif mid == "dwlk":
                    base["walkable"] = int(val)
                elif mid == "dfxr":
                    base["fixed_rot"] = float(val)
            dood[cid] = base

    return dest, dood


def ptx_size(ptx):
    if not ptx:
        return None
    low = ptx.lower().replace("/", "\\")
    if low in NAMED_PATH_SIZES:
        return NAMED_PATH_SIZES[low]
    m = re.search(r"(\d+)\s*x\s*(\d+)", low)
    if m:
        return (int(m.group(1)), int(m.group(2)))
    # Fallback for named pathing textures (e.g. Gate, Wall, Pillar)
    return (4, 4)


def is_invisible_blocker(cid, info):
    if cid in ("YTpb", "YTpc", "YTfb", "YTfc", "YTlb", "YTlc", "B009", "B011"):
        return True
    nm = (info.get("name") or "").lower()
    md = (info.get("model") or "").lower()
    return ("pathing blocker" in nm or "path blocker" in nm or "invisible" in md or md == "" or md == "_.mdl")


def footprint_cells(x, y, w, h, rot, fixed_rot):
    # Rotate non-square footprints if object is rotated near 90/270 deg (and not fixed rotation)
    if w != h and fixed_rot < 0:
        deg = (math.degrees(rot) % 180.0)
        if 45.0 <= deg <= 135.0:
            w, h = h, w
    cx0 = int(round((x - MINX) / CELL - w / 2.0))
    cy0 = int(round((y - MINY) / CELL - h / 2.0))
    return [(cx, cy) for cy in range(cy0, cy0 + h) for cx in range(cx0, cx0 + w)]


def audit_dungeon(name, spec, pw, ph, cells, all_doodads, dest_db, dood_db):
    x0, y0, x1, y1 = spec["rect"]
    c_x0 = max(0, (x0 - MINX) // CELL)
    c_y0 = max(0, (y0 - MINY) // CELL)
    c_x1 = min(pw, (x1 - MINX) // CELL)
    c_y1 = min(ph, (y1 - MINY) // CELL)

    # Collect objects inside rect
    objs = []
    for fn, o in all_doodads:
        ox, oy = o["Position"]["X"], o["Position"]["Y"]
        if x0 <= ox <= x1 and y0 <= oy <= y1:
            objs.append((fn, o))

    # Build runtime blocked mask (destructables overlay)
    runtime_blocked = {}  # (cx, cy) -> list of (cid, fn, o)
    invisible_on_floor = []
    unbaked_doodads = []

    for fn, o in objs:
        cid = code(o["TypeId"])
        ox, oy = o["Position"]["X"], o["Position"]["Y"]
        rot = o.get("Rotation", 0.0)
        cx_c = int((ox - MINX) // CELL)
        cy_c = int((oy - MINY) // CELL)
        base_walk = (0 <= cx_c < pw and 0 <= cy_c < ph and (cells[cy_c * pw + cx_c] & 0x02) == 0)

        if cid in dest_db:
            info = dest_db[cid]
            if info["walkable"]:
                continue
            sz = ptx_size(info["ptx"])
            if sz:
                w, h = sz
                hits_walkable = False
                for cx, cy in footprint_cells(ox, oy, w, h, rot, info["fixed_rot"]):
                    if c_x0 <= cx < c_x1 and c_y0 <= cy < c_y1:
                        runtime_blocked.setdefault((cx, cy), []).append((cid, fn, o))
                        if (cells[cy * pw + cx] & 0x02) == 0:
                            hits_walkable = True
                if hits_walkable and is_invisible_blocker(cid, info):
                    invisible_on_floor.append((cid, info["name"], fn, round(ox, 1), round(oy, 1), sz))
        elif cid in dood_db:
            info = dood_db[cid]
            if info["walkable"]:
                continue
            sz = ptx_size(info["ptx"])
            if sz and base_walk:
                # Check if at least half of footprint is unbaked (walkable in PathingMap.json)
                fcells = footprint_cells(ox, oy, sz[0], sz[1], rot, info["fixed_rot"])
                walk_cnt = sum(1 for cx, cy in fcells if 0 <= cx < pw and 0 <= cy < ph and (cells[cy * pw + cx] & 0x02) == 0)
                if walk_cnt >= max(1, len(fcells) // 2):
                    unbaked_doodads.append((cid, info["name"], fn, round(ox, 1), round(oy, 1), sz, walk_cnt, len(fcells)))

    # Connected components on runtime walkable grid
    def is_rt_walkable(cx, cy):
        if not (c_x0 <= cx < c_x1 and c_y0 <= cy < c_y1):
            return False
        if (cells[cy * pw + cx] & 0x02) != 0:
            return False
        if (cx, cy) in runtime_blocked:
            return False
        return True

    comp = {}
    comp_sizes = Counter()
    cid_next = 0
    for cy in range(c_y0, c_y1):
        for cx in range(c_x0, c_x1):
            if (cx, cy) in comp or not is_rt_walkable(cx, cy):
                continue
            cid_next += 1
            q = deque([(cx, cy)])
            comp[(cx, cy)] = cid_next
            while q:
                a, b = q.popleft()
                comp_sizes[cid_next] += 1
                for da, db in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    na, nb = a + da, b + db
                    if (na, nb) not in comp and is_rt_walkable(na, nb):
                        comp[(na, nb)] = cid_next
                        q.append((na, nb))

    # Locate each landmark's nearest runtime walkable cell (within 4 cells)
    lm_comps = []
    for lname, lx, ly in spec["landmarks"]:
        lcx = int((lx - MINX) // CELL)
        lcy = int((ly - MINY) // CELL)
        found = None
        for r in range(0, 6):
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    c = comp.get((lcx + dx, lcy + dy))
                    if c is not None:
                        found = c
                        break
                if found is not None:
                    break
            if found is not None:
                break
        lm_comps.append((lname, lx, ly, found, comp_sizes[found] if found else 0))

    distinct = {c for _, _, _, c, _ in lm_comps if c is not None}
    ok = (len(distinct) <= 1) and all(c is not None for _, _, _, c, _ in lm_comps)

    # If disconnected, find destructables sitting on cells that touch >1 distinct landmark component (via base walkable)
    cut_dests = Counter()
    if not ok and len(distinct) > 1:
        # Check which destructables block cells on base-walkable floor separating distinct components
        for (cx, cy), dlist in runtime_blocked.items():
            if (cells[cy * pw + cx] & 0x02) != 0:
                continue
            for dcid, fn, o in dlist:
                cut_dests[(dcid, dest_db[dcid]["name"], fn)] += 1

    print(f"=== {name} ({len(objs)} placed objects) ===")
    print(f"  Runtime walkable components: {len(comp_sizes)} (top 5 sizes: {comp_sizes.most_common(5)})")
    for lname, lx, ly, c, sz in lm_comps:
        status = f"comp #{c} ({sz} cells)" if c is not None else "BLOCKED (no walkable cell within 192)"
        print(f"  Landmark {lname:34s} ({lx:7.0f}, {ly:7.0f}) -> {status}")
    if not ok:
        print(f"  [FAIL] Landmarks NOT in one runtime component! ({len(distinct)} components)")
        if cut_dests:
            print("  Destructables blocking base-walkable floor:")
            for (dcid, dnm, fn), cnt in cut_dests.most_common(15):
                print(f"    {dcid} ({dnm}) in {fn}: {cnt} walkable cells blocked")
    else:
        print("  [OK] All landmarks mutually reachable at runtime.")

    if invisible_on_floor:
        by_type = Counter((x[0], x[1], x[2]) for x in invisible_on_floor)
        print(f"  Invisible blockers on walkable floor: {len(invisible_on_floor)}")
        for (ic, inm, fn), cnt in by_type.most_common(10):
            print(f"    {ic} ({inm}) in {fn}: {cnt}")
    if unbaked_doodads:
        by_type = Counter((x[0], x[1], x[2]) for x in unbaked_doodads)
        print(f"  Unbaked blocking doodads (dptx set, floor still walkable): {len(unbaked_doodads)}")
        for (dc, dnm, fn), cnt in by_type.most_common(12):
            print(f"    {dc} ({dnm}) in {fn}: {cnt}")
    print()
    return ok


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dungeon", help="Audit only this dungeon name")
    ap.add_argument("--strict", action="store_true", help="Exit 1 if any dungeon has disconnected landmarks")
    args = ap.parse_args()

    dest_db, dood_db = load_object_db()
    pm = load_json(os.path.join(MAP, "PathingMap.json"))
    pw, ph, cells = pm["Width"], pm["Height"], pm["Cells"]

    all_doodads = []
    ddir = os.path.join(MAP, "Doodads")
    for fn in sorted(os.listdir(ddir)):
        if not fn.endswith(".json"):
            continue
        for o in load_json(os.path.join(ddir, fn)):
            all_doodads.append((fn, o))

    targets = {args.dungeon: DUNGEONS[args.dungeon]} if args.dungeon else DUNGEONS
    all_ok = True
    for name, spec in targets.items():
        if not audit_dungeon(name, spec, pw, ph, cells, all_doodads, dest_db, dood_db):
            all_ok = False
    return 0 if (all_ok or not args.strict) else 1


if __name__ == "__main__":
    sys.exit(main())
