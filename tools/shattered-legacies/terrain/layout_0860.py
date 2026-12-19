"""0.86.0 (N85, N80): Feralas ridge extension, Un'Goro west pass, and Scarab Wall flank blockers -- one-shot.

  python3 tools/shattered-legacies/terrain/layout_0860.py           apply (refuses when layout_0860.done exists)
  python3 tools/shattered-legacies/terrain/layout_0860.py --check   report only (nothing written)

1. FERALAS RIDGE EXTENSION (N85): extends the southern Feralas cliff/forest ridge from (-16200, -11600) to
   (-14850, -12800), meeting Un'Goro's north-west rim to seal the direct Silithus <-> Spinebark Grove gap while
   keeping ngme (-16576, -12032), QirajOutpost2, and AQFeralasUnlock's Spinebark structures clear. Keeps CliffLevel 2
   with raised ground, Arck/Alvd/Nrck rock-earth textures, Un'Goro/Feralas trees (D06M/D079/D015), Felwood rocks (CRrk),
   and baked unwalkable/unflyable cells (0x4E).
2. UN'GORO WEST PASS (N85): carves a fourth pass on Un'Goro's western rim at angle 180 deg, midpoint (-14895, -13580),
   clearing doodads in the corridor, re-pathing floor cells walkable, and placing 5 LTrc rocks along the pass rim.
   Registered in Terrain/UngoroCrater.cs (PassX/PassY) and Terrain/AreaLabels.cs.
3. SCARAB WALL FLANKS (N80): h02U (-17984, -15040) uses Gate1Path.tga (12x4 = 384u wide, [-18176, -17792]), leaving
   128u walkable gaps on each side before the existing YTpc blockers at -18368 and -17600. Places 4 flanking YTpb
   blockers (-18272, -18208, -17760, -17696 at y = -15040) so units cannot squeeze past the closed Neutral Hostile gate
   while leaving a full 384u opening once h02U dies.
"""
import glob
import json
import math
import os
import random
import sys
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import layout_0851 as L0851  # noqa: E402
import layout_0852 as L0852  # noqa: E402
from terrain_081 import MINX, MINY, TILE, CELL, MAP, ROOT, Noise, Doodads, load, save, code  # noqa: E402

DD_FILE = "Terrain_Layout_0860.json"
MARK = os.path.join(HERE, "layout_0860.done")  # separate from DD_FILE (LESSONS rule 29) and outside Doodads/

# 1. Feralas ridge extension: seals Silithus <-> Spinebark Grove
RIDGE_A = (-16200.0, -11600.0)
RIDGE_B = (-14800.0, -12820.0)
RIDGE_HALF = 190.0
RIDGE_RECT = (-16640, -13312, -14336, -11264)
RIDGE_TEX = [("Arck", 0.45), ("Alvd", 0.35), ("Nrck", 0.20)]

# 2. Un'Goro west pass at 180 deg: midpoint (-14895.0, -13580.0), tangent (0, -1)
WEST_PASS_ANGLE = 180
WEST_MID = L0851.rim_point(WEST_PASS_ANGLE, -L0851.RIM_W / 2)   # (-14895.0, -13580.0)
WEST_TAN = L0851.rim_tangent(WEST_PASS_ANGLE)                    # (0.0, -1.0)
WEST_CORRIDOR = (-15380.0, -13740.0, -14420.0, -13420.0)

# 3. Scarab Wall h02U (-17984, -15040) flanking YTpb (64x64) blockers
SCARAB_FLANKS = [
    (-18272.0, -15040.0),
    (-18208.0, -15040.0),
    (-17760.0, -15040.0),
    (-17696.0, -15040.0),
]


def seg_dist(x, y, a, b):
    vx, vy = b[0] - a[0], b[1] - a[1]
    t = max(0.0, min(1.0, ((x - a[0]) * vx + (y - a[1]) * vy) / (vx * vx + vy * vy)))
    return math.hypot(x - (a[0] + t * vx), y - (a[1] + t * vy))


def in_west_corridor(x, y):
    return (WEST_CORRIDOR[0] <= x <= WEST_CORRIDOR[2] and
            WEST_CORRIDOR[1] <= y <= WEST_CORRIDOR[3])


def collect_seal_cells(t, extra_rocks=()):
    w = t.PW

    def cell(x, y):
        return ((int(y) - MINY) // CELL) * w + (int(x) - MINX) // CELL

    rocks, veil = set(), set()
    for fn in glob.glob(os.path.join(MAP, "Doodads", "*.json")):
        for o in load(fn):
            c = code(o["TypeId"])
            if c not in ("LTrc", "BZv0"):
                continue
            x, y = o["Position"]["X"], o["Position"]["Y"]
            target = rocks if c == "LTrc" else veil
            for oy in range(-64, 64, 32):
                for ox in range(-64, 64, 32):
                    target.add(cell(x + ox + 16, y + oy + 16))
    for x, y in extra_rocks:
        for oy in range(-64, 64, 32):
            for ox in range(-64, 64, 32):
                rocks.add(cell(x + ox + 16, y + oy + 16))
    return rocks, veil


def walk_dist(t, a, b, closed=frozenset()):
    w = t.PW

    def cell(x, y):
        return ((int(y) - MINY) // CELL) * w + (int(x) - MINX) // CELL

    def near(x, y, r=600):
        best = None
        for dy in range(-r, r + 1, 32):
            for dx in range(-r, r + 1, 32):
                k = cell(x + dx, y + dy)
                if not (t.C[k] & 0x02) and k not in closed and (best is None or dx * dx + dy * dy < best[0]):
                    best = (dx * dx + dy * dy, k)
        return best[1] if best else cell(x, y)

    s, tgt = near(*a), near(*b)
    dist = {s: 0}
    q = deque([s])
    while q:
        k = q.popleft()
        if k == tgt:
            return dist[k] * CELL
        for nk in (k + 1, k - 1, k + w, k - w):
            if 0 <= nk < len(t.C) and nk not in dist and not (t.C[nk] & 0x02) and nk not in closed:
                dist[nk] = dist[k] + 1
                q.append(nk)
    return -1


def measure_walks(t, label, extra_rocks=()):
    rocks, veil = collect_seal_cells(t, extra_rocks=extra_rocks)
    sealed = rocks | veil
    silithus = (-17150, -13330)
    spinebark = (-14592, -11264)
    aq = (-18050, -16000)
    needles = (-12416, -10560)
    t_bluff = (-12928, -4800)
    ungoro = (-13900, -14100)
    tanaris = (-11290, -15090)
    uldum = (-14592, -17400)

    res = {
        "Silithus -> Spinebark (sealed)": walk_dist(t, silithus, spinebark, sealed),
        "Silithus -> Spinebark (Un'Goro open)": walk_dist(t, silithus, spinebark, veil),
        "AQ -> Thousand Needles (sealed)": walk_dist(t, aq, needles, sealed),
        "AQ -> Thousand Needles (Un'Goro open)": walk_dist(t, aq, needles, veil),
        "AQ -> Thunder Bluff (sealed)": walk_dist(t, aq, t_bluff, sealed),
        "AQ -> Thunder Bluff (Un'Goro open)": walk_dist(t, aq, t_bluff, veil),
        "Un'Goro -> Silithus (sealed)": walk_dist(t, ungoro, silithus, sealed),
        "Un'Goro -> Silithus (Un'Goro open)": walk_dist(t, ungoro, silithus, veil),
        "Un'Goro -> Spinebark (sealed)": walk_dist(t, ungoro, spinebark, sealed),
        "Un'Goro -> Spinebark (Un'Goro open)": walk_dist(t, ungoro, spinebark, veil),
        "Un'Goro -> Tanaris (sealed)": walk_dist(t, ungoro, tanaris, sealed),
        "Un'Goro -> Tanaris (Un'Goro open)": walk_dist(t, ungoro, tanaris, veil),
        "Un'Goro -> Uldum (sealed)": walk_dist(t, ungoro, uldum, sealed),
        "Un'Goro -> Uldum (Un'Goro open)": walk_dist(t, ungoro, uldum, veil),
    }
    print(f"--- {label} ---")
    for k, v in res.items():
        print(f"  {k:40s}: {v}u" if v >= 0 else f"  {k:40s}: UNREACHABLE")
    return res


def check_unit_clearances():
    problems = []
    for fn in sorted(glob.glob(os.path.join(MAP, "Units", "*.json"))):
        for u in load(fn):
            x, y = u["Position"]["X"], u["Position"]["Y"]
            cid = code(u["TypeId"])
            d = seg_dist(x, y, RIDGE_A, RIDGE_B)
            if d < RIDGE_HALF + 80:
                problems.append(f"unit {cid} at ({x:.0f}, {y:.0f}) within {d:.0f}u of Feralas ridge")
            if in_west_corridor(x, y):
                problems.append(f"unit {cid} at ({x:.0f}, {y:.0f}) inside Un'Goro west pass corridor")
    return problems


def run_ridge(t, dd):
    nt, nh = Noise(860, 220), Noise(861, 180)
    r = random.Random(860)
    corners = 0
    for i, j in t.corner_range(RIDGE_RECT):
        x, y = t.cxy(i, j)
        d = seg_dist(x, y, RIDGE_A, RIDGE_B)
        if d > RIDGE_HALF + 80:
            continue
        c = t.corner(i, j)
        if c["IsBoundary"]:
            continue
        # Keep CliffLevel 2 (no cliff-3 spikes), gentle mound + rock/earth textures
        k = max(0.0, 1.0 - d / (RIDGE_HALF + 80.0))
        c["Height"] = round(c["Height"] + 0.55 * k + 0.12 * nh(x, y), 4)
        c["Texture"] = L0852.tex_by_noise(t, nt, x, y, RIDGE_TEX)
        t.changed.add((i, j))
        corners += 1

    # Bake every pathing cell inside the ridge band unwalkable + unflyable (78 = 0x4E)
    baked = 0
    for cx, cy in t.cell_range(RIDGE_RECT):
        x, y = MINX + cx * CELL + 16, MINY + cy * CELL + 16
        if seg_dist(x, y, RIDGE_A, RIDGE_B) <= RIDGE_HALF:
            k = cy * t.PW + cx
            t.baked[k] = 78
            t.C[k] = 78
            t.sm["Cells"][k] = 0
            baked += 1

    # Plant Feralas/Un'Goro trees + CRrk rocks across the ridge
    planted = 0
    y = RIDGE_RECT[1]
    while y < RIDGE_RECT[3]:
        x = RIDGE_RECT[0]
        while x < RIDGE_RECT[2]:
            px, py = x + r.uniform(-24, 24), y + r.uniform(-24, 24)
            if seg_dist(px, py, RIDGE_A, RIDGE_B) <= RIDGE_HALF - 10:
                if r.random() < 0.22:
                    dd.add(DD_FILE, "CRrk", px, py, scale=r.uniform(1.1, 1.5), variation=r.randrange(6))
                else:
                    typ = L0852.pick(r, L0852.WALL_TREES)[0]
                    dd.add(DD_FILE, typ, px, py, scale=r.uniform(0.85, 1.1), variation=0)
                t.bake(px, py, 4, 4, 78)
                planted += 1
            x += 112
        y += 112
    return corners, baked, planted


def run_west_pass(t, dd):
    removed = 0
    ddir = os.path.join(MAP, "Doodads")
    for fn in sorted(os.listdir(ddir)):
        if not fn.endswith(".json") or fn == DD_FILE:
            continue
        p = os.path.join(ddir, fn)
        items = load(p)
        keep = [o for o in items if not in_west_corridor(o["Position"]["X"], o["Position"]["Y"])]
        if len(keep) != len(items):
            removed += len(items) - len(keep)
            save(p, keep)

    # Re-path corridor cells from terrain (making pass cleanly walkable)
    cleared_cells = 0
    x0, y0, x1, y1 = [int(v) for v in WEST_CORRIDOR]
    for cx, cy in t.cell_range((x0, y0, x1, y1)):
        x, y = MINX + cx * CELL + 16, MINY + cy * CELL + 16
        if in_west_corridor(x, y):
            k = cy * t.PW + cx
            t.baked.pop(k, None)
            t.C[k] = t.cell_value2(cx, cy)
            t.sm["Cells"][k] = 0
            cleared_cells += 1

    # Place 5 LTrc rocks along the pass rim (same pattern as layout_0851.py)
    px, py = WEST_MID
    tx, ty = WEST_TAN
    rocks = []
    for idx, k in enumerate((-256, -128, 0, 128, 256)):
        rx, ry = px + tx * k, py + ty * k
        dd.add(DD_FILE, "LTrc", rx, ry, scale=1.2, rot=0.0, variation=idx % 6)
        rocks.append((rx, ry))
    return removed, cleared_cells, rocks


def run_scarab_flanks(dd):
    for fx, fy in SCARAB_FLANKS:
        dd.add(DD_FILE, "YTpb", fx, fy, scale=1.0, rot=0.0, variation=0)
    return len(SCARAB_FLANKS)


def main(check):
    if os.path.exists(MARK):
        print("layout_0860: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    probs = check_unit_clearances()
    for p in probs:
        print("  PROBLEM:", p)
    if probs:
        return 1
    t = L0851.Layout()
    before = measure_walks(t, "BEFORE layout_0860")
    if check:
        print("layout_0860 --check: clearances OK; west pass midpoint = (%.1f, %.1f)" % WEST_MID)
        return 0

    dd = Doodads(t)
    corners, baked, planted = run_ridge(t, dd)
    removed, cleared_cells, rocks = run_west_pass(t, dd)
    flanks = run_scarab_flanks(dd)

    # Preserve existing baked doodad cells outside our edits (do NOT call repath_changed(), which would un-bake
    # layout_0852's adjacent Un'Goro rim trees). Apply ridge bakes, then open west pass corridor floor.
    for k, v in t.baked.items():
        t.C[k] = v
        t.sm["Cells"][k] = 0
    x0, y0, x1, y1 = [int(v) for v in WEST_CORRIDOR]
    for cx, cy in t.cell_range((x0, y0, x1, y1)):
        x, y = MINX + cx * CELL + 16, MINY + cy * CELL + 16
        if in_west_corridor(x, y):
            k = cy * t.PW + cx
            t.C[k] = t.cell_value2(cx, cy)
            t.sm["Cells"][k] = 0

    t.save()
    dd.save()
    with open(MARK, "w", encoding="utf-8") as f:
        f.write("layout_0860 applied\n")

    after = measure_walks(t, "AFTER layout_0860")
    placed = len(load(os.path.join(MAP, "Doodads", DD_FILE)))
    print("layout_0860 summary:")
    print(f"  Feralas ridge: {corners} corners, {baked} baked cells, {planted} trees/rocks")
    print(f"  Un'Goro west pass at ({WEST_MID[0]:.1f}, {WEST_MID[1]:.1f}): {removed} doodads cleared, {cleared_cells} cells opened, {len(rocks)} LTrc placed")
    print(f"  Scarab Wall flanks: {flanks} YTpb placed")
    print(f"  {DD_FILE} holds {placed} doodads; marker {os.path.relpath(MARK, ROOT)}")

    ok = (
        after["Silithus -> Spinebark (sealed)"] > before["Silithus -> Spinebark (sealed)"] + 5000 and
        after["Un'Goro -> Silithus (sealed)"] == -1 and
        after["Un'Goro -> Spinebark (sealed)"] == -1 and
        after["Un'Goro -> Tanaris (sealed)"] == -1 and
        after["Un'Goro -> Uldum (sealed)"] == -1 and
        after["Un'Goro -> Silithus (Un'Goro open)"] > 0 and
        after["Un'Goro -> Spinebark (Un'Goro open)"] > 0 and
        after["Un'Goro -> Tanaris (Un'Goro open)"] > 0 and
        after["Un'Goro -> Uldum (Un'Goro open)"] > 0 and
        placed == planted + len(rocks) + flanks
    )
    print("  ALL CHECKS:", "OK" if ok else "FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
