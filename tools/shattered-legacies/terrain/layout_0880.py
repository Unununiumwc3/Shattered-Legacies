"""0.88.0: Tel'Abim/Alcaz Isle ocean cut, Wailing Caverns void dungeon, and Troll Echo Isles start -- one-shot.

  python3 tools/shattered-legacies/terrain/layout_0880.py           apply (refuses when layout_0880.done exists)
  python3 tools/shattered-legacies/terrain/layout_0880.py --check   report only (nothing written)

1. TEL'ABIM / ALCAZ ISLE (Item H): deepens the shallow-water ford TELABIM_FORDS[0] between Alcaz Isle (-5632, -7296)
   and Tel'Abim (-4352, -9856) into deep ocean so players must use ships (and bots use the new ferry link). Tel'Abim,
   Kezan, and Zandalar remain connected to each other and become landmass 'I' (South Seas) in AiGeography.cs.
2. WAILING CAVERNS VOID DUNGEON: sculpts a 3-CP subterranean oasis cavern in the void pocket
   (-23040, 16640) .. (-19456, 19584) above Timbermaw Hold (landmass 'L'), with entrance (-22400, 17920), Cavern of
   Mists (-21632, 17408), Crag of the Everliving (-21376, 18944), and Naralex's Sanctum (-20096, 18176), plus cave
   mushrooms/crystals/rocks in Doodads/Dungeon_WailingCaverns.json. Removes the Durotar cave doodads D02O (CN 15757)
   and D04M (CN 3958) from Doodads/-9216_-2560.json so waygate nZu2 takes their exact spot and facing.
3. TROLL ECHO ISLES START: moves P9 (OwnerId 8) start location sloc (CN 900811) from Spitescale Cove (-5880, -3430)
   to Echo Isles (-7424, -5376) and aligns Info.json Player 8 StartPosition.
"""
import math
import os
import random
import sys
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import layout_0851 as L0851  # noqa: E402
import layout_0852 as L0852  # noqa: E402
import unflyable  # noqa: E402
from terrain_081 import (  # noqa: E402
    CELL, MAP, MINX, MINY, ROOT, TILE, Doodads, Noise, code, disc, load, path, save, sculpt, union,
)

DD_FILE = "Dungeon_WailingCaverns.json"
MARK = os.path.join(HERE, "layout_0880.done")

# 1. Tel'Abim <-> Alcaz Isle shallow ford to deepen
FORD_PTS = [(-4550, -9520), (-5150, -8800), (-5600, -7936)]
FORD_RECT = (-6016, -9600, -4096, -7808)
SOUTH_SEAS_RECT = (-6272, -18176, 1536, -5504)

# 2. Wailing Caverns void dungeon (strictly inside empty void above Timbermaw Hold)
WC_RECT = (-23040, 16640, -19456, 19584)
WC_ENTRANCE = (-22400, 17920)
WC_MISTS = (-21632, 17408)
WC_CRAG = (-21376, 18944)
WC_SANCTUM = (-20096, 18176)
WC_MUTANUS = (-20352, 18176)
WC_NARALEX = (-19776, 18176)
WC_POOLS = [(-21504, 16960, 195), (-20864, 19200, 185), (-20224, 17664, 175)]
WC_KEEP_CLEAR = [WC_ENTRANCE, WC_MISTS, WC_CRAG, WC_SANCTUM, WC_MUTANUS, WC_NARALEX]

DUROTAR_DOODADS = os.path.join(MAP, "Doodads", "-9216_-2560.json")
DUROTAR_CAVE_CNS = {15757, 3958}  # D02O cave + D04M darkness

# 3. Troll P9 (OwnerId 8) start location move -> Echo Isles
SLOC_FILE = os.path.join(MAP, "Units", "-8192_-4608.json")
SLOC_CN = 900811
ECHO_START = (-7424.0, -5376.0)


def wc_sdf(x, y):
    chambers = union(
        disc(-22272, 17920, 480),  # West Entrance chamber
        disc(-21632, 17408, 520),  # South-Central: Cavern of Mists
        disc(-21376, 18944, 520),  # North-Central: Crag of the Everliving
        disc(-20096, 18176, 650),  # East Boss Chamber: Naralex's Sanctum
    )
    corridors = union(
        path([(-22272, 17920), (-21632, 17408)], 420),
        path([(-22272, 17920), (-21376, 18944)], 420),
        path([(-21632, 17408), (-21376, 18944)], 360),
        path([(-21632, 17408), (-20864, 17536), (-20096, 18176)], 400),
        path([(-21376, 18944), (-20736, 18816), (-20096, 18176)], 400),
    )
    return min(chambers(x, y), corridors(x, y))


def run_telabim_cut(t):
    ford_sdf = path(FORD_PTS, 720)
    nt = Noise(880, 260)
    nd = Noise(881, 220)
    n = 0
    for i, j in t.corner_range(FORD_RECT):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        if c["IsBoundary"] or not c["IsWater"]:
            continue
        # Never disturb Theramore's west shore or Alcaz/Tel'Abim dry land
        if x < -5888:
            continue
        if ford_sdf(x, y) <= 220:
            depth = c["WaterHeight"] - c["Height"]
            if depth < 1.35:
                c["WaterHeight"] = 1
                c["Height"] = round(-0.55 + 0.08 * nd(x, y), 4)
                c["Texture"] = L0852.tex_by_noise(t, nt, x, y, [("Gsqd", 0.65), ("Zsan", 0.35)])
                t.changed.add((i, j))
                n += 1
    return n


def run_wailing_caverns(t, dd):
    nf, nw, nh = Noise(882, 260), Noise(883, 240), Noise(884, 340)

    def floor_tex(x, y):
        # Lush underground Barrens/oasis moss mix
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
                # Shallow glowing oasis water (WaterHeight=1, Height=0.10 -> depth 0.90, walkable shallow)
                return (0.10, "Zsan")
        return None

    sculpt(t, WC_RECT, wc_sdf, floor_h, floor_tex, wall_tex, "CNdi", edge_noise=65.0,
           wall_level=3, void_ring=True, water=water)
    for i, j in t.corners(WC_RECT):
        t.changed.add((i, j))

    # Repath Wailing Caverns immediately so doodad placement can verify walkable floor
    t.repath(WC_RECT, plateau_level=3)

    r = random.Random(880)
    props = [("APms", 0.9, 1.3), ("CPms", 0.85, 1.25), ("ZPms", 0.9, 1.3), ("Ytlc", 0.75, 1.0), ("ARrk", 0.7, 1.0)]
    placed = 0
    for i, j in t.corners(WC_RECT):
        x, y = t.cxy(i, j)
        d = wc_sdf(x, y)
        # Perimeter props along cavern walls only (never block corridors or key spots)
        if not (-220 <= d <= -90):
            continue
        if any(math.hypot(x - kx, y - ky) < 380 for kx, ky in WC_KEEP_CLEAR):
            continue
        c = t.corner(i, j)
        if c["IsBoundary"] or c["CliffLevel"] != 2 or c["IsWater"]:
            continue
        if r.random() > 0.24:
            continue
        typ, smin, smax = r.choice(props)
        sc = round(r.uniform(smin, smax), 2)
        dd.add(DD_FILE, typ, x + r.uniform(-24, 24), y + r.uniform(-24, 24), scale=sc)
        placed += 1

    # Remove Durotar cave doodads D02O (CN 15757) and D04M (CN 3958)
    d_items = load(DUROTAR_DOODADS)
    keep = [o for o in d_items if o["CreationNumber"] not in DUROTAR_CAVE_CNS]
    removed = len(d_items) - len(keep)
    return placed, removed, keep


def check_void_empty(t):
    non_void = 0
    for i, j in t.corners(WC_RECT):
        if not t.corner(i, j)["IsBoundary"]:
            non_void += 1
    return non_void


def area_walkable(t, x, y, half=96):
    w = t.PW
    for dy in range(-half, half + 1, CELL):
        for dx in range(-half, half + 1, CELL):
            cx = (int(x + dx) - MINX) // CELL
            cy = (int(y + dy) - MINY) // CELL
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


def move_troll_sloc(check):
    units = load(SLOC_FILE)
    found_u = False
    for u in units:
        if u["CreationNumber"] == SLOC_CN and code(u["TypeId"]) == "sloc":
            found_u = True
            if not check:
                u["Position"]["X"] = ECHO_START[0]
                u["Position"]["Y"] = ECHO_START[1]
    info_path = os.path.join(MAP, "Info.json")
    info = load(info_path)
    found_p = False
    for p in info.get("Players", []):
        if p.get("Id") == 8:
            found_p = True
            if not check:
                p["StartPosition"] = {"X": int(ECHO_START[0]), "Y": int(ECHO_START[1])}
    if not check:
        save(SLOC_FILE, units)
        save(info_path, info)
    return found_u, found_p


def main(check):
    if os.path.exists(MARK):
        print("layout_0880: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    t = L0851.Layout()
    dd = Doodads(t)
    non_void = check_void_empty(t)
    d_items = load(DUROTAR_DOODADS)
    found_cave = sum(1 for o in d_items if o["CreationNumber"] in DUROTAR_CAVE_CNS)
    found_u, found_p = move_troll_sloc(check=True)
    print(f"layout_0880 pre-check: WC non-void corners={non_void}, Durotar cave doodads={found_cave}/2, "
          f"sloc={found_u}, Info P8={found_p}")
    if non_void != 0 or found_cave != 2 or not found_u or not found_p:
        print("  PROBLEM: pre-check failed")
        return 1
    if check:
        return 0

    ford_corners = run_telabim_cut(t)
    wc_props, cave_removed, keep_durotar = run_wailing_caverns(t, dd)
    # Repath all changed tiles (Tel'Abim strait + Wailing Caverns boundary)
    repathed = t.repath_changed(also_rects=[FORD_RECT])
    # Re-apply Wailing Caverns plateau_level=3 repath cleanly
    t.repath(WC_RECT, plateau_level=3)
    # Apply unflyable rule across PathingMap
    unfly_changed = unflyable.apply_cells(t.C, t.PW)

    # Verify walkability and connectivity before saving
    checks = {
        "Tel'Abim does NOT reach Alcaz Isle": not can_reach(t, (-4288, -10304), (-5632, -7296)),
        "Tel'Abim does NOT reach Durotar": not can_reach(t, (-4288, -10304), (-9120, -2848)),
        "Tel'Abim STILL reaches Kezan": can_reach(t, (-4288, -10304), (-960, -7180)),
        "Tel'Abim STILL reaches Zandalar": can_reach(t, (-4288, -10304), (-1728, -15616)),
        "Alcaz pier (-5632,-7296) walkable96": area_walkable(t, -5632, -7296, 96),
        "Tel'Abim pier (-4352,-9856) walkable96": area_walkable(t, -4352, -9856, 96),
        "WC Entrance walkable96": area_walkable(t, *WC_ENTRANCE, 96),
        "WC Cavern of Mists walkable96": area_walkable(t, *WC_MISTS, 96),
        "WC Crag of the Everliving walkable96": area_walkable(t, *WC_CRAG, 96),
        "WC Naralex's Sanctum walkable96": area_walkable(t, *WC_SANCTUM, 96),
        "WC Mutanus walkable64": area_walkable(t, *WC_MUTANUS, 64),
        "WC Naralex walkable64": area_walkable(t, *WC_NARALEX, 64),
        "WC Entrance -> Mists": can_reach(t, WC_ENTRANCE, WC_MISTS),
        "WC Entrance -> Crag": can_reach(t, WC_ENTRANCE, WC_CRAG),
        "WC Entrance -> Sanctum": can_reach(t, WC_ENTRANCE, WC_SANCTUM),
        "WC isolated from Timbermaw": not can_reach(t, WC_ENTRANCE, (-22316, 13560)),
        "WC isolated from Shadowforge": not can_reach(t, WC_ENTRANCE, (-18432, 22784)),
        "WC isolated from Deadmines": not can_reach(t, WC_ENTRANCE, (-26176, 21120)),
    }
    for k, v in checks.items():
        print(f"  {k:44s}: {'ok' if v else 'FAILED'}")
    if not all(checks.values()):
        return 1

    # Save terrain, doodads, Durotar cave edit, Troll sloc, and AiGeography.cs
    t.save()
    dd.save()
    save(DUROTAR_DOODADS, keep_durotar)
    move_troll_sloc(check=False)

    # Patch AiGeography.cs: South Seas (Tel'Abim + Kezan + Zandalar) -> 'I', Wailing Caverns -> 'L'
    refs = [
        (-9120, -2848, "B"),       # Kalimdor + Alcaz + Theramore + Echo Isles
        (-4288, -10304, "I"),      # South Seas (Tel'Abim + Kezan + Zandalar)
        (-3840, 1920, "E"),        # Zin-Azshari / Maelstrom
        (WC_ENTRANCE[0], WC_ENTRANCE[1], "L"),  # Wailing Caverns
    ]
    geo = L0851.patch_geography(t, [SOUTH_SEAS_RECT, WC_RECT], refs)

    with open(MARK, "w", encoding="utf-8") as f:
        f.write("layout_0880 applied\n")
    print(f"layout_0880: ford_corners={ford_corners}, wc_props={wc_props}, cave_removed={cave_removed}, "
          f"repathed={repathed}, unflyable={unfly_changed}, geo_tiles={geo}")
    return 0


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
