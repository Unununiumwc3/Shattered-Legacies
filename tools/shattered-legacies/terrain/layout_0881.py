"""0.88.1: Expand Wailing Caverns north between Deadmines & Shadowforge with rich oasis/cave visuals,
and dress Hive'Regal & Hive'Zora with silithid hive mounds and egg clusters -- one-shot.

  python3 tools/shattered-legacies/terrain/layout_0881.py           apply (refuses when layout_0881.done exists)
  python3 tools/shattered-legacies/terrain/layout_0881.py --check   report only (nothing written)
"""
import math
import os
import random
import sys
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import layout_0851 as L0851  # noqa: E402
import unflyable  # noqa: E402
from terrain_081 import (  # noqa: E402
    CELL, MAP, MINX, MINY, ROOT, Doodads, Noise, disc, path, sculpt, union,
)

WC_DD_FILE = "Dungeon_WailingCaverns.json"
HIVE_DD_FILE = "Terrain_Layout_0881_Hives.json"
MARK = os.path.join(HERE, "layout_0881.done")

# Expanded L-shaped Wailing Caverns void dungeon:
#   - South/East main hall: X in [-24192, -19456], Y in [16640, 20480]
#   - New North cavern wing (between Deadmines X<=-24832 and Shadowforge X>=-20608):
#     X in [-24192, -21120], Y in [19840, 24192]
# Guaranteed >= 512 void buffer from Deadmines, Shadowforge, Timbermaw, Teldrassil, and map top edge.
WC_RECT_S = (-24192, 16640, -19456, 20480)
WC_RECT_N = (-24192, 19840, -21120, 24192)
WC_ALL_RECTS = [WC_RECT_S, WC_RECT_N]

WC_ENTRANCE = (-23296, 17920)
WC_ARRIVE = (-22976, 17920)
WC_MISTS = (-22272, 17408)      # nZu4 Cavern of Mists (10g, south-west grotto)
WC_CROSS = (-22016, 19328)      # Central Oasis Crossroads
WC_CRAG = (-22656, 22912)       # nZu5 Crag of the Everliving (15g, north chamber between Deadmines & Shadowforge)
WC_SANCTUM = (-20224, 18560)    # nZu6 Naralex's Sanctum (15g, eastern emerald shrine)
WC_MUTANUS = (-20480, 18560)
WC_NARALEX = (-19840, 18560)

WC_POOLS = [
    (-22528, 16896, 210),  # South Mists pool
    (-22016, 19328, 220),  # Central Oasis pool
    (-23296, 20992, 210),  # West North-Wing cascade pool
    (-22016, 22272, 200),  # Upper Fang pool
    (-22912, 23424, 195),  # Crag grotto pool
    (-20352, 17856, 200),  # Naralex emerald spring
]

WC_KEEP_CLEAR = [
    WC_ENTRANCE, WC_ARRIVE, WC_MISTS, WC_CROSS, WC_CRAG, WC_SANCTUM, WC_MUTANUS, WC_NARALEX,
    (-22784, 21120), (-22400, 21760), (-21248, 18432),
]

# Hive'Regal & Hive'Zora (Silithus southern dunes)
HIVES = [
    ("Hive'Regal", -23040, -21632),
    ("Hive'Zora", -21120, -22528),
]


def wc_sdf(x, y):
    chambers = union(
        disc(-23168, 17920, 560),  # West Entrance Grotto
        disc(-22272, 17408, 650),  # South-West CP: Cavern of Mists
        disc(-22016, 19328, 680),  # Central Oasis Crossroads
        disc(-22784, 21120, 660),  # Mid-North Winding Grotto
        disc(-22272, 22016, 580),  # Upper Fang Vault
        disc(-22656, 22912, 740),  # North CP: Crag of the Everliving
        disc(-20224, 18560, 740),  # East Boss Chamber: Naralex's Sanctum
    )
    corridors = union(
        path([(-23168, 17920), (-22272, 17408)], 460),
        path([(-23168, 17920), (-22016, 19328)], 460),
        path([(-22272, 17408), (-22016, 19328)], 440),
        path([(-22016, 19328), (-22784, 21120), (-22272, 22016), (-22656, 22912)], 480),
        path([(-22016, 19328), (-21888, 21248), (-22656, 22912)], 400),
        path([(-22272, 17408), (-21248, 17792), (-20224, 18560)], 460),
        path([(-22016, 19328), (-21120, 19200), (-20224, 18560)], 460),
    )
    return min(chambers(x, y), corridors(x, y))


def in_l_shape(x, y):
    in_s = WC_RECT_S[0] <= x <= WC_RECT_S[2] and WC_RECT_S[1] <= y <= WC_RECT_S[3]
    in_n = WC_RECT_N[0] <= x <= WC_RECT_N[2] and WC_RECT_N[1] <= y <= WC_RECT_N[3]
    return in_s or in_n


def run_wailing_caverns(t, dd):
    nf, nw, nh = Noise(8810, 260), Noise(8811, 240), Noise(8812, 340)

    def floor_tex(x, y):
        v = nf(x, y)
        if v < -0.25:
            return "Bdrg"
        if v < 0.05:
            return "Alvd"
        if v < 0.30:
            return "Fdrg"
        if v < 0.55:
            return "Cvin"
        return "Bdrh"

    def wall_tex(x, y):
        return "Arck" if nw(x, y) < 0.1 else "Nrck"

    def floor_h(x, y):
        return 0.42 + 0.14 * nh(x, y)

    def water(x, y):
        for px, py, pr in WC_POOLS:
            if math.hypot(x - px, y - py) <= pr:
                return (0.10, "Zsan")
        return None

    # Sculpt the L-shape in one continuous pass over its bounding box, protecting the NE Shadowforge quadrant.
    wc_bbox = (-24192, 16640, -19456, 24192)

    def protect_ne(i, j, d):
        x, y = t.cxy(i, j)
        return x > -21120 and y > 20480

    sculpt(t, wc_bbox, wc_sdf, floor_h, floor_tex, wall_tex, "CNdi", edge_noise=65.0,
           protect=protect_ne, wall_level=3, void_ring=True, water=water)
    # Also stamp a clean 1-corner void border along the inner L-step facing Shadowforge
    for i, j in t.corners(wc_bbox):
        x, y = t.cxy(i, j)
        if protect_ne(i, j, 0):
            continue
        if (x == -21120 and y >= 20480) or (y == 20480 and x >= -21120):
            t.set_void(i, j)
        t.changed.add((i, j))
    for rect in WC_ALL_RECTS:
        t.repath(rect, plateau_level=3)

    # Clear old Wailing Caverns doodads (removes the accidental Ytlc pathing blockers from 0.88.0!)
    dd.files[WC_DD_FILE] = []

    r = random.Random(881)
    # 1. Perimeter cave props along cliff walls (glowing blue shrooms, cave mushrooms, stalagmites, rocks, vines, oasis trees)
    rim_props = [
        ("D06S", 0.70, 1.05),   # Underground Blue Shrooms 3
        ("D06T", 0.65, 0.95),   # Underground Blue Shrooms 6
        ("APms", 0.95, 1.35),   # Ashenvale Mushrooms
        ("CPms", 0.90, 1.30),   # Felwood Mushrooms
        ("ZPms", 0.95, 1.35),   # Sunken Ruins Mushrooms
        ("DRst", 0.75, 1.15),   # Dungeon Stalagmite
        ("GRst", 0.75, 1.15),   # Underground Stalagmite
        ("DRrk", 0.75, 1.10),   # Dungeon Rocks
        ("GRrk", 0.75, 1.10),   # Underground Rocks
        ("APtv", 0.85, 1.25),   # Felwood Thorny Vines
        ("D06P", 0.70, 0.95),   # Barrens Green Oasis Tree
        ("D007", 0.85, 1.20),   # Flower Field
    ]
    placed_coords = []

    def add_wc_prop(typ, x, y, sc, rot=None):
        placed_coords.append((x, y))
        kw = {"scale": round(sc, 2)}
        if rot is not None:
            kw["rot"] = rot
        dd.add(WC_DD_FILE, typ, x, y, **kw)

    seen_corners = set()
    for rect in WC_ALL_RECTS:
        for i, j in t.corners(rect):
            if (i, j) in seen_corners:
                continue
            seen_corners.add((i, j))
            x, y = t.cxy(i, j)
            d = wc_sdf(x, y)
            # Wall-hugging props strictly on rim (-220 .. -75) -> never block corridors or CPs
            if not (-220 <= d <= -75):
                continue
            if any(math.hypot(x - kx, y - ky) < 340 for kx, ky in WC_KEEP_CLEAR):
                continue
            c = t.corner(i, j)
            if c["IsBoundary"] or c["CliffLevel"] != 2 or c["IsWater"]:
                continue
            if any(math.hypot(x - px, y - py) < 155 for px, py in placed_coords):
                continue
            if r.random() > 0.34:
                continue
            typ, smin, smax = r.choice(rim_props)
            add_wc_prop(typ, x + r.uniform(-24, 24), y + r.uniform(-24, 24), r.uniform(smin, smax))

    # 2. Oasis pool visuals: lily pads, cattails, emerald mist/glow, and cliffside green waterfalls
    for px, py, pr in WC_POOLS:
        # Floating lily pads & cattails (zero pathing impact)
        for k in range(4):
            a = r.uniform(0, 2 * math.pi)
            rad = r.uniform(40, pr * 0.75)
            add_wc_prop(r.choice(["CPlp", "ZPlp", "ZPru"]), px + rad * math.cos(a), py + rad * math.sin(a), r.uniform(0.85, 1.25))
        # Atmospheric mist over each subterranean oasis pool
        add_wc_prop("D00D", px, py, r.uniform(0.95, 1.35))

    # Emerald glow & flower rings framing Naralex's Sanctum (-19840, 18560) and Crag of the Everliving (-22656, 22912)
    for gx, gy in [(-19740, 18760), (-19740, 18360), (-20100, 19060), (-22656, 23380), (-22180, 22912)]:
        add_wc_prop("D05R", gx, gy, 1.0)
        add_wc_prop("D007", gx + r.uniform(-40, 40), gy + r.uniform(-40, 40), 1.1)

    # Green cavern waterfalls placed on cliff rim overlooking pools (facing inward)
    waterfalls = [
        (-22528, 16690, 1.57),   # South Mists pool cliff
        (-23480, 20992, 0.0),    # Mid-north west wall cascade
        (-22912, 23620, 4.71),   # Crag north wall cascade
        (-19640, 18560, 3.14),   # Naralex Sanctum east wall cascade
    ]
    for wx, wy, wrot in waterfalls:
        add_wc_prop("D01F", wx, wy, 0.95, rot=wrot)

    return len(dd.files[WC_DD_FILE])


def run_hive_visuals(t, dd):
    """Dress Hive'Regal and Hive'Zora with clustered Silithid hive obelisks, columns, spires & egg sacks."""
    dd.files[HIVE_DD_FILE] = []
    r = random.Random(8815)
    hive_props = [
        ("D05D", 0.85, 1.20),  # Silithid Obelisk
        ("D05F", 0.85, 1.15),  # Silithid Broken Column
        ("B01R", 0.90, 1.25),  # Silithid Egg Sack
        ("BRrs", 0.75, 1.10),  # Barrens Rock Spires
        ("BRsp", 0.85, 1.20),  # Barrens Rock Spires Small
    ]
    placed = []
    for _, hx, hy in HIVES:
        for k in range(18):
            angle = (2.0 * math.pi * k / 18.0) + r.uniform(-0.12, 0.12)
            rad = r.uniform(560, 980)
            x, y = round(hx + rad * math.cos(angle)), round(hy + rad * math.sin(angle))
            if not area_walkable(t, x, y, 48):
                continue
            if any(math.hypot(x - px, y - py) < 200 for px, py in placed):
                continue
            typ, smin, smax = r.choice(hive_props)
            dd.add(HIVE_DD_FILE, typ, x, y, scale=round(r.uniform(smin, smax), 2))
            placed.append((x, y))
    return len(dd.files[HIVE_DD_FILE])


def area_walkable(t, x, y, half=96):
    w = t.PW
    for dy in range(-half, half + 1, CELL):
        for dx in range(-half, half + 1, CELL):
            cx = (int(x + dx) - MINX) // CELL
            cy = (int(y + dy) - MINY) // CELL
            if cx < 0 or cy < 0 or cx >= w or cy * w + cx >= len(t.C):
                return False
            if t.C[cy * w + cx] & 0x02:
                return False
    return True


def can_reach(t, a, b):
    w = t.PW

    def cell(x, y):
        return ((int(y) - MINY) // CELL) * w + (int(x) - MINX) // CELL

    s, tgt = cell(*a), cell(*b)
    if (t.C[s] & 0x02) or (t.C[tgt] & 0x02):
        return False
    seen = {s}
    q = deque([s])
    while q:
        k = q.popleft()
        if k == tgt:
            return True
        for nk in (k + 1, k - 1, k + w, k - w):
            if 0 <= nk < len(t.C) and nk not in seen and not (t.C[nk] & 0x02):
                seen.add(nk)
                q.append(nk)
    return False


def main(check):
    if os.path.exists(MARK):
        print("layout_0881: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    t = L0851.Layout()
    dd = Doodads(t)

    # Pre-check: new north wing above old WC (Y > 19584) must be completely void
    north_non_void = 0
    for i, j in t.corners(WC_RECT_N):
        x, y = t.cxy(i, j)
        if y > 19712 and not t.corner(i, j)["IsBoundary"]:
            north_non_void += 1
    print(f"layout_0881 pre-check: north wing non-void corners={north_non_void}")
    if north_non_void != 0:
        print("  PROBLEM: north wing overlaps existing terrain!")
        return 1
    if check:
        return 0

    wc_props = run_wailing_caverns(t, dd)
    hive_props = run_hive_visuals(t, dd)
    repathed = t.repath_changed()
    for rect in WC_ALL_RECTS:
        t.repath(rect, plateau_level=3)
    unfly_changed = unflyable.apply_cells(t.C, t.PW)

    checks = {
        "WC Entrance walkable96": area_walkable(t, *WC_ENTRANCE, 96),
        "WC Arrive walkable96": area_walkable(t, *WC_ARRIVE, 96),
        "WC Cavern of Mists walkable96": area_walkable(t, *WC_MISTS, 96),
        "WC Crag of the Everliving walkable96": area_walkable(t, *WC_CRAG, 96),
        "WC Naralex's Sanctum walkable96": area_walkable(t, *WC_SANCTUM, 96),
        "WC Mutanus walkable64": area_walkable(t, *WC_MUTANUS, 64),
        "WC Naralex walkable64": area_walkable(t, *WC_NARALEX, 64),
        "WC Entrance -> Mists": can_reach(t, WC_ENTRANCE, WC_MISTS),
        "WC Entrance -> Crag (North Wing)": can_reach(t, WC_ENTRANCE, WC_CRAG),
        "WC Entrance -> Sanctum": can_reach(t, WC_ENTRANCE, WC_SANCTUM),
        "WC isolated from Timbermaw": not can_reach(t, WC_ENTRANCE, (-22316, 13560)),
        "WC isolated from Shadowforge": not can_reach(t, WC_ENTRANCE, (-18432, 22784)),
        "WC isolated from Deadmines": not can_reach(t, WC_ENTRANCE, (-26176, 21120)),
        "WC isolated from Teldrassil": not can_reach(t, WC_ENTRANCE, (-18480, 13616)),
    }
    for k, v in checks.items():
        print(f"  {k:44s}: {'ok' if v else 'FAILED'}")
    if not all(checks.values()):
        return 1

    t.save()
    dd.save()

    # Patch AiGeography.cs for expanded Wailing Caverns ('L')
    refs = [(WC_ENTRANCE[0], WC_ENTRANCE[1], "L")]
    geo = L0851.patch_geography(t, WC_ALL_RECTS, refs)

    with open(MARK, "w", encoding="utf-8") as f:
        f.write("layout_0881 applied\n")
    print(f"layout_0881: wc_props={wc_props}, hive_props={hive_props}, repathed={repathed}, "
          f"unflyable={unfly_changed}, geo_tiles={geo}")
    return 0


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
