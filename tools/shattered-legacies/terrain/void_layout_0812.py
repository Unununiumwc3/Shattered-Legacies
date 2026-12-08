"""0.81.2 (maintainer, 2026-12-08): the void after the swap -- one-shot (refuses when already done).

  python3 tools/shattered-legacies/terrain/void_layout_0812.py

Terrain and the objects that stand in it; the code that knows the coordinates is changed by hand in the same version
(VoidDungeons.cs, the fallbacks, DeepholmEvent, TwilightStart, ForestLine), the CPs and creeps by
content/void_dungeons.py and content/dungeon_content.py (run them after this, then ai/gen_routes.py).

1. MOVES (whole dungeons, like 0.81.1): Azjol-Nerub -> the Deadmines' old place at the bottom (its west side faces the
   far end of the Nerubian Tunnels); the Deadmines -> the north-west corner; the Undercity 2432 east; the Exodar 1152
   south. Doodads left standing on void inside a moved dungeon go (the walls in the void east of Azjol-Nerub).
2. AZJOL-NERUB: a wall all round (the 24p halls ran up to the map's edges); the Gilded Gate -- a corridor from the
   tunnels' end hall into its lower west halls; more eggs and webs.
3. DEEPHOLM, rebuilt (x -28416 .. -23552, y -1920 .. 10368: 1024 shorter in the north, room for the Exodar): south to
   north the Stonecore (the Twilight's Hammer's start base), the Crimson Expanse above it (the Deepholm Core, Deathwing's
   forge), the Temple of Earth (hub), Therazane's Throne east of it, Masters' Gate north-west, the way up the east side
   (the Crumbling Depths, Needlerock Chasm) to Lorthuna's Gate and the exit chamber. Every high ground is a walkable
   plateau with ramps (6 corners wide); the plateaus left between the corridors get a ramp each. Corridors at least
   640 wide. Crystals (red, white, purple), mushrooms, rubble.
   The sealed passage to Ny'alotha as before; its end in Ny'alotha is an entrance now: the ruins and the mountain
   doodads that blocked it move aside, two obelisks flank the rocks.
4. THE FOREST LINE: no trees around Mannoroth's spot; the trees in the middle of the line are "Ashenvale Tree (logging)"
   (BZf0, content: this script writes the type) -- the Orcish Horde's "Fell the Ashenvale Line" cuts them
   (ShatteredLegacies/Terrain/ForestLine.cs); the bot's routes count them as a removable group.
Then the landmass grid (Ai/AiGeography.cs).
"""
import json
import math
import os
import random
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import void_layout_0811 as v11  # noqa: E402  (its ramp rule and change tracking patch Terrain)
from terrain_081 import (Terrain, Doodads, Noise, disc, box, path, union, load, save, code,  # noqa: E402
                         MINX, MINY, TILE, CELL, MAP, ROOT)

REGIONS_CS = v11.REGIONS_CS
GEO_CS = v11.GEO_CS
MARK = os.path.join(MAP, "Doodads", "Terrain_Deepholm_0812.json")
FOREST_FILE = os.path.join(MAP, "Doodads", "Terrain_ForestLine.json")
LOGGING_TREE = "BZf0"

# (name, source rectangle with its void ring, dx, dy) -- tile aligned
MOVES = [
    ("Azjol-Nerub", (-28672, 17792, -22016, 25088), 5504, -49664),
    ("Deadmines", (-23040, -31616, -18944, -23040), -5632, 48128),
    ("Undercity", (-17536, -31872, -14592, -28160), 2432, 0),
    ("Exodar", (-28672, 12928, -25344, 16256), 0, -1152),
]
AZJOL = (-23168, -31744, -16640, -24704)       # the moved dungeon's ground
DEEPHOLM_011 = (-28416, -1920, -23552, 11392)
DEEPHOLM = (-28416, -1920, -23552, 10368)
DU, DV = v11.DU, v11.DV                        # Deepholm's frame (south-west corner)
PASS_X = v11.PASS_X
NY_SEAL = v11.NY_SEAL
TUNNEL_END = (int(v11.TUNNEL_END[0]), int(v11.TUNNEL_END[1]))

# Deepholm's spots (world) -- the code uses the same numbers (VoidDungeons, DeepholmEvent, TwilightStart, CPs)
FORGE = (-27132.0, 2480.0)       # Deathwing; the ritual circle 300 south of it
CORE = (-27132.0, 1497.0)        # the Deepholm Core (the maintainer's spot)
GATE = (-27616.0, 9730.0)        # the gate in the exit chamber, arrival 256 south
CP_SPOTS = {"Therazane's Throne": (-25816.0, 4580.0), "Masters' Gate": (-27466.0, 6530.0),
            "Lorthuna's Gate": (-26216.0, 9380.0)}
BASE = (DU + 250, DV + 250, DU + 2700, DV + 2750)   # the Stonecore (the Twilight's Hammer's base), buildable
MANNOROTH = (-12658.0, 2715.0)


def inside(r, x, y):
    return r[0] <= x < r[2] and r[1] <= y < r[3]


def cell_of(t, x, y):
    return t.C[int((y - MINY) // CELL) * t.PW + int((x - MINX) // CELL)]


# ------------------------------------------------------------------ 1. moves
def move_dungeons(t):
    W, PW = t.W, t.PW
    snaps = []
    for name, (x0, y0, x1, y1), dx, dy in MOVES:
        assert dx % TILE == 0 and dy % TILE == 0, name
        assert x0 + dx >= MINX, name
        corners = {(i, j): dict(t.corner(i, j)) for i, j in t.corners((x0, y0, x1, y1))}
        cells = {}
        for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
            for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
                k = cy * PW + cx
                cells[(cx, cy)] = (t.C[k], t.sm["Cells"][k])
        snaps.append((name, dx, dy, corners, cells))
    for name, r, dx, dy in MOVES:
        v11.clear(t, r)
    v11.clear(t, (DEEPHOLM[0], DEEPHOLM[3], DEEPHOLM_011[2], DEEPHOLM_011[3] + 128))  # Deepholm's old north end
    for name, dx, dy, corners, cells in snaps:
        di, dj, dcx, dcy = dx // TILE, dy // TILE, dx // CELL, dy // CELL
        for (cx, cy), (v, s) in cells.items():
            k = (cy + dcy) * PW + cx + dcx
            if t.C[k] != 206 and v != 206:
                sys.exit("void_layout_0812: %s lands on ground at cell %d,%d" % (name, cx + dcx, cy + dcy))
        for (i, j), c in corners.items():
            t.T[(j + dj) * W + i + di].update(c)
        for (cx, cy), (v, s) in cells.items():
            k = (cy + dcy) * PW + cx + dcx
            t.C[k] = v
            t.sm["Cells"][k] = s


def move_objects():
    moved = 0
    for sub in ("Doodads", "Units"):
        d = os.path.join(MAP, sub)
        for f in sorted(os.listdir(d)):
            items = load(os.path.join(d, f))
            changed = False
            for o in items:
                q = o["Position"]
                for name, r, dx, dy in MOVES:
                    if inside(r, q["X"], q["Y"]):
                        q["X"] = round(q["X"] + dx, 3)
                        q["Y"] = round(q["Y"] + dy, 3)
                        moved += 1
                        changed = True
                        break
            if changed:
                save(os.path.join(d, f), items)
    return moved


def move_regions():
    cs = open(REGIONS_CS, encoding="utf-8").read()
    done = []
    d = os.path.join(MAP, "Regions")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        with open(p, encoding="utf-8-sig") as fh:
            raw = fh.read()
        reg = json.loads(raw)
        cx, cy = (reg["Left"] + reg["Right"]) / 2, (reg["Bottom"] + reg["Top"]) / 2
        for name, r, dx, dy in MOVES:
            whole = r[0] <= reg["Left"] and reg["Right"] <= r[2] and r[1] <= reg["Bottom"] and reg["Top"] <= r[3]
            near = inside(r, cx, cy) and (reg["Right"] - reg["Left"]) <= (r[2] - r[0]) + 512 and \
                (reg["Top"] - reg["Bottom"]) <= (r[3] - r[1]) + 512
            if whole or near:
                old = (reg["Left"], reg["Bottom"], reg["Right"], reg["Top"])
                reg["Left"] = max(MINX, reg["Left"] + dx)
                reg["Right"] += dx
                reg["Bottom"] += dy
                reg["Top"] += dy
                new = (reg["Left"], reg["Bottom"], reg["Right"], reg["Top"])
                with open(p, "w", encoding="utf-8-sig" if raw.startswith("﻿") else "utf-8") as fh:
                    fh.write(json.dumps(reg, indent=2, ensure_ascii=False))
                pat = "new Rectangle(%s)" % ", ".join("%gf" % v for v in old)
                if pat in cs:
                    cs = cs.replace(pat, "new Rectangle(%s)" % ", ".join("%gf" % v for v in new))
                done.append(reg["Name"])
                break
    open(REGIONS_CS, "w", encoding="utf-8").write(cs)
    return done


def drop_doodads_on_void(t, rects, keep_files=()):
    """doodads (not units) whose spot is void inside the given rectangles go"""
    n = 0
    d = os.path.join(MAP, "Doodads")
    for f in sorted(os.listdir(d)):
        if f in keep_files:
            continue
        items = load(os.path.join(d, f))
        keep = []
        for o in items:
            q = o["Position"]
            if any(inside(r, q["X"], q["Y"]) for r in rects) and cell_of(t, q["X"], q["Y"]) == 206:
                n += 1
                continue
            keep.append(o)
        if len(keep) != len(items):
            save(os.path.join(d, f), keep)
    return n


# ------------------------------------------------------------------ 2. Azjol-Nerub
def azjol_walls(t):
    """the ground's outermost ring of corners -> void, the next one -> rock one level above its neighbours"""
    x0, y0, x1, y1 = AZJOL
    gate = path([TUNNEL_END, (x0 + 300, TUNNEL_END[1])], 700)
    ring1, ring2 = [], []
    for i, j in t.corners(AZJOL):
        x, y = t.cxy(i, j)
        e = min(x - x0, x1 - x, y - y0, y1 - y)
        if gate(x, y) < 0:
            continue
        if e <= 0:
            ring1.append((i, j))
        elif e <= TILE:
            ring2.append((i, j))
    for i, j in ring2:
        c = t.corner(i, j)
        if c["IsBoundary"]:
            continue
        lv = max(t.corner(i + a, j + b)["CliffLevel"] for a in (-1, 0, 1) for b in (-1, 0, 1)
                 if not t.corner(i + a, j + b)["IsBoundary"])
        t.set_floor(i, j, 0.6, "Isnw" if (i + j) % 3 else "Nrck", level=min(lv + 1, 6), cliff_tex="CNdi")
    for i, j in ring1:
        if not t.corner(i, j)["IsBoundary"]:
            t.set_void(i, j)
    return len(ring2)


def gilded_gate(t):
    """the corridor from the tunnels' end hall (inside the L's corner) east into Azjol-Nerub's lower west halls"""
    n1 = Noise(61, 240)
    y = TUNNEL_END[1]
    corridor = path([TUNNEL_END, (AZJOL[0] + 520, y)], 680)
    # the level of Azjol's floor where the corridor arrives
    ai, aj = (AZJOL[0] + 640 - MINX) // TILE, (int(y) - MINY) // TILE
    lv = t.corner(ai, aj)["CliffLevel"]
    h = t.corner(ai, aj)["Height"]
    rect = (TUNNEL_END[0], y - 640, AZJOL[0] + 640, y + 640)
    for i, j in t.corners(rect):
        x, yy = t.cxy(i, j)
        d = corridor(x, yy) + 60 * n1(x, yy)
        c = t.corner(i, j)
        if d < 0:
            if x < AZJOL[0]:
                t.set_floor(i, j, 0.55 + 0.1 * n1(x * 1.3, yy * 1.3), "Ndrt" if n1(x, yy) > -0.2 else "Idki",
                            level=2 if x < AZJOL[0] - 700 else lv, cliff_tex="CNdi")
            elif c["IsBoundary"] or c["CliffLevel"] != lv:
                t.set_floor(i, j, h, "Ndrt", level=lv, cliff_tex="CNdi")
        elif d < 300 and c["IsBoundary"] and x < AZJOL[0] + 200:
            t.set_floor(i, j, 0.9 + 0.3 * n1(x, yy), "Nrck", level=max(lv, 2) + 2, cliff_tex="CNdi")
    # a ramp where the tunnel floor (level 2) meets a higher Azjol floor
    if lv > 2:
        u0 = AZJOL[0] - 700 - 256
        i0, j0 = (u0 - MINX) // TILE, (int(y) - 320 - MINY) // TILE
        for step in range(lv - 2):
            for k in range(-1, 4):
                for a in range(6):
                    c = t.corner(i0 + k + 3 * step, j0 + a)
                    c.update({"CliffLevel": 2 + step if k <= 1 else 3 + step, "Height": 0.55, "IsBoundary": False,
                              "IsWater": False, "IsRamp": 0 <= k <= 2})
    return lv


def azjol_decor(t, dd):
    r = random.Random(71)
    n = 0
    x0, y0, x1, y1 = AZJOL
    for j in range((y0 - MINY) // TILE + 3, (y1 - MINY) // TILE - 3):
        for i in range((x0 - MINX) // TILE + 3, (x1 - MINX) // TILE - 3):
            x, y = t.cxy(i, j)
            cs = [t.corner(i + a, j + b) for a in (-1, 0, 1) for b in (-1, 0, 1)]
            if any(c["IsBoundary"] or c["IsRamp"] or c["IsWater"] for c in cs):
                continue
            if len({c["CliffLevel"] for c in cs}) != 1:
                continue
            # by a wall: some corner two tiles out is higher or void
            near_wall = any(t.corner(i + a, j + b)["IsBoundary"] or
                            t.corner(i + a, j + b)["CliffLevel"] > cs[4]["CliffLevel"]
                            for a in (-2, 0, 2) for b in (-2, 0, 2))
            if not near_wall or not t.walkable(x + 16, y + 16):
                continue
            q = r.random()
            if q < 0.06:
                dd.add("Dungeon_AzjolNerub_0812.json", "B01C", x, y, scale=r.uniform(0.8, 1.1), variation=0)
                t.bake(x, y, 4, 4)
                n += 1
            elif q < 0.15:
                dd.add("Dungeon_AzjolNerub_0812.json", "LOwb", x, y, scale=r.uniform(0.8, 1.3),
                       variation=r.randrange(3))
                n += 1
    return n


# ------------------------------------------------------------------ 3. Deepholm
def D(u, v):
    return DU + u, DV + v


def dpath(points, width):
    return path([D(u, v) for u, v in points], width)


def ddisc(u, v, r):
    return disc(DU + u, DV + v, r)


def dbox(u0, v0, u1, v1, rnd=200):
    return box(DU + (u0 + u1) / 2, DV + (v0 + v1) / 2, (u1 - u0) / 2, (v1 - v0) / 2, rnd)


def shapes():
    rooms = {
        "base": dbox(250, 250, 2700, 2750, 450),          # the Stonecore
        "hub": ddisc(1250, 6150, 700),                    # the Temple of Earth
        "lorthuna": ddisc(2200, 11250, 540),              # Lorthuna's Gate (the rift's CP)
        "exit": ddisc(800, 11450, 560),                   # the exit chamber
    }
    corridors = [
        ([(2550, 1500), (3300, 1000), (3300, 2300), (2950, 2800), (3300, 3400), (3300, 4300), (2950, 4650), (3250, 5000)],
         800),                                   # the Crumbling Depths
        ([(3250, 5000), (1900, 5000), (1450, 5600)], 760),                                   # the way -> the hub
        ([(3250, 5000), (3250, 8200), (2350, 8650), (2350, 9300), (3250, 9750), (3250, 10650), (2200, 11250)], 800),
        ([(2200, 11250), (800, 11450)], 760),                                                # -> the exit chamber
        ([(1250, 6150), (2000, 6150)], 700),                                                 # hub -> Therazane
        ([(1000, 6700), (950, 7250)], 760),                                                  # hub -> Masters' Gate
        ([(3250, 7300), (3200, 7300)], 760),                                                 # the way -> Therazane
        ([(3250, 6600), (3900, 6600)], 640),                                                 # the way -> the passage
    ]
    floor = union(*rooms.values(), *[dpath(p, w) for p, w in corridors])
    hills = {
        "crimson": dbox(300, 2900, 2600, 4850, 250),      # the Crimson Expanse: the Core, Deathwing's forge
        "therazane": dbox(2050, 5450, 2800, 7900, 250),   # Therazane's Throne
        "masters": dbox(200, 7350, 1750, 9600, 250),      # Masters' Gate
    }
    return rooms, floor, corridors, hills


# (name, u0 of the low side's first corner, v0 of the first corner across, axis, direction, width in corners)
RAMPS = [
    ("base -> Crimson Expanse", 1024, 2688, "y", +1, 6),
    ("hub -> Therazane's Throne", 1792, 5888, "x", +1, 6),
    ("the way -> Therazane's Throne", 3072, 7040, "x", -1, 6),
    ("hub -> Masters' Gate", 640, 7168, "y", +1, 6),
]


def stamp_ramp(t, u0, v0, axis, direction, width, low=2):
    i0 = (DU + u0 - MINX) // TILE
    j0 = (DV + v0 - MINY) // TILE
    for k in range(-1, 4):
        for a in range(width):
            i, j = (i0 + direction * k, j0 + a) if axis == "x" else (i0 + a, j0 + direction * k)
            c = t.corner(i, j)
            c.update({"CliffLevel": low if k <= 1 else low + 1, "Height": 0.55, "IsBoundary": False,
                      "IsWater": False, "IsRamp": 0 <= k <= 2})
            t.changed.add((i, j))
    for k in range(0, 3):
        for a in (-1, width):
            i, j = (i0 + direction * k, j0 + a) if axis == "x" else (i0 + a, j0 + direction * k)
            c = t.corner(i, j)
            if c["CliffLevel"] == low and k == 2:
                c["CliffLevel"] = low + 1
                t.changed.add((i, j))


def ramp_centre(u0, v0, axis, direction, width):
    if axis == "x":
        return D(u0 + direction * 128, v0 + (width - 1) * 64)
    return D(u0 + (width - 1) * 64, v0 + direction * 128)


def auto_ramps(t, given):
    """every plateau (level 3 corners, 4-connected) without a ramp gets one where a straight edge of 6 corners meets
    the floor (level 2) -- the candidate nearest the plateau's middle"""
    x0, y0, x1, y1 = DEEPHOLM
    I0, J0, I1, J1 = (x0 - MINX) // TILE, (y0 - MINY) // TILE, (x1 - MINX) // TILE, (y1 - MINY) // TILE

    def lvl(i, j):
        c = t.corner(i, j)
        return -1 if c["IsBoundary"] else c["CliffLevel"]

    seen, comps = set(), []
    for j in range(J0, J1 + 1):
        for i in range(I0, I1 + 1):
            if (i, j) in seen or lvl(i, j) != 3:
                continue
            comp, stack = [], [(i, j)]
            seen.add((i, j))
            while stack:
                a, b = stack.pop()
                comp.append((a, b))
                for da, db in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q = (a + da, b + db)
                    if I0 <= q[0] <= I1 and J0 <= q[1] <= J1 and q not in seen and lvl(*q) == 3:
                        seen.add(q)
                        stack.append(q)
            comps.append(comp)
    ramp_tiles = set()
    for _, u0, v0, axis, direction, width in given:
        i0, j0 = (DU + u0 - MINX) // TILE, (DV + v0 - MINY) // TILE
        for k in range(-1, 4):
            for a in range(width):
                ramp_tiles.add((i0 + direction * k, j0 + a) if axis == "x" else (i0 + a, j0 + direction * k))
    added, left = [], []
    for comp in comps:
        cset = set(comp)
        if cset & ramp_tiles:
            continue
        if len(comp) < 30:
            left.append(comp)
            continue
        ci = sum(a for a, _ in comp) / len(comp)
        cj = sum(b for _, b in comp) / len(comp)
        best = None
        for (i, j) in comp:
            for axis, direction in (("x", 1), ("x", -1), ("y", 1), ("y", -1)):
                # (i, j) = the plateau's first corner (k = 2); low side at k = -1 .. 1, plateau behind at k = 3
                ok = True
                for a in range(6):
                    for k in range(-1, 4):
                        ii, jj = ((i + direction * (k - 2), j + a) if axis == "x" else (i + a, j + direction * (k - 2)))
                        want = 2 if k <= 1 else 3
                        if lvl(ii, jj) != want or (want == 3 and (ii, jj) not in cset):
                            ok = False
                            break
                    if not ok:
                        break
                if not ok:
                    continue
                dist = (i - ci) ** 2 + (j - cj) ** 2
                if best is None or dist < best[0]:
                    best = (dist, i, j, axis, direction)
        if best is None:
            left.append(comp)
            continue
        _, i, j, axis, direction = best
        il, jl = (i - 2 * direction, j) if axis == "x" else (i, j - 2 * direction)
        u0, v0 = MINX + il * TILE - DU, MINY + jl * TILE - DV
        added.append(("plateau", u0, v0, axis, direction, 6))
    return added, left


def deepholm(t, dd):
    r = random.Random(22)
    rooms, floor, corridors, hills = shapes()
    hill = union(*hills.values())
    n1, n2 = Noise(33, 300), Noise(34, 900)
    calm = [ramp_centre(*rp[1:]) for rp in RAMPS] + [FORGE, CORE, GATE] + list(CP_SPOTS.values())

    def noise(x, y):
        q = min(math.hypot(x - a, y - b) for a, b in calm)
        k = 0.0 if q < 500 else min(1.0, (q - 500) / 300)
        return k * (0.7 * n1(x, y) + 0.3 * n2(x, y))

    passage = path([D(3900, 6600), (PASS_X, DV + 6400), (PASS_X, DV)], 600)
    x0, y0, x1, y1 = DEEPHOLM
    t.changed = set()
    for i, j in t.corners(DEEPHOLM):
        x, y = t.cxy(i, j)
        edge = min(x - x0, x1 - x, y - y0, y1 - y)
        ps = passage(x, y)
        if edge <= 0:
            if ps < 0 and y == y0:
                t.set_floor(i, j, 0.55, "Odtr", cliff_tex="CNdi")
            else:
                t.set_void(i, j)
            continue
        fl = floor(x, y) + 60 * noise(x, y)
        if fl < 0 or ps < 0:
            tex = "Odtr" if n1(x * 1.4, y * 1.4) > -0.35 else "Olgb"
            if rooms["base"](x, y) < 0:
                tex = "Odtr" if n1(x, y) > -0.2 else "Bdrh"
            if rooms["hub"](x, y) < 0:
                tex = "Olgb" if math.hypot(x - DU - 1250, y - DV - 6150) < 440 or n1(x, y) > 0.3 else "Odtr"
            t.set_floor(i, j, 0.55 + 0.1 * n1(x, y), tex, cliff_tex="CNdi")
        elif edge <= 256 or (passage(x, y) < 260 and floor(x, y) > 0):
            rise = min(edge / 256.0, 1.0)
            t.set_floor(i, j, 0.5 + 0.6 * rise + 0.3 * n1(x * 1.7, y * 1.7),
                        "Qrck" if n2(x, y) > -0.2 else "Nrck", level=4, cliff_tex="CNdi")
        else:
            tex = "Olgb" if n1(x, y) > -0.25 else "Qrck"
            if hills["crimson"](x, y) < 0:
                tex = "Fdrg" if n1(x, y) > -0.3 else "Odtr"
            elif hills["therazane"](x, y) < 0:
                tex = "Olgb" if n1(x, y) > -0.2 else "Qrck"
            elif hills["masters"](x, y) < 0:
                tex = "Vgrt" if n1(x, y) > 0.1 else "Olgb"
            t.set_floor(i, j, 0.55 + 0.1 * n1(x, y), tex, level=3, cliff_tex="CNdi")
    for name, u0, v0, axis, direction, width in RAMPS:
        stamp_ramp(t, u0, v0, axis, direction, width)
    extra, left = auto_ramps(t, RAMPS)
    for name, u0, v0, axis, direction, width in extra:
        stamp_ramp(t, u0, v0, axis, direction, width)
    # a plateau no ramp can reach is rock (it would only look walkable)
    for comp in left:
        for i, j in comp:
            x, y = t.cxy(i, j)
            t.set_floor(i, j, 0.9 + 0.3 * n1(x * 1.7, y * 1.7), "Qrck" if n2(x, y) > -0.2 else "Nrck", level=4,
                        cliff_tex="CNdi")
    # the passage below Deepholm's wall down to Ny'alotha; its end is an entrance now (a little east, wider)
    ny_h = t.corner((-23968 - MINX) // TILE, (-5120 - MINY) // TILE)["Height"]
    low = union(path([(PASS_X, -1920), (PASS_X, -3584), (-24000, -4480), (-23968, -5150)], 640),
                disc(-24000, -4560, 400))
    lrect = (-24960, -5376, -23424, -1920)
    for i, j in t.corners(lrect):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        d = low(x, y)
        if d < 0:
            h = 0.55 + (ny_h - 0.55) * min(1.0, max(0.0, (-2600 - y) / 2200))
            t.set_floor(i, j, h, "Odtr", cliff_tex="CNdi")
        elif d < 260 and c["IsBoundary"]:
            t.set_floor(i, j, 0.9 + 0.3 * n1(x, y), "Nrck", level=3, cliff_tex="CNdi")
    # rocks: the seal at Ny'alotha (invulnerable: Seals.cs) -- 128 apart (4x4 footprints, no gap)
    for k in (-384, -256, -128, 0, 128, 256, 384):
        dd.add("Dungeon_Deepholm.json", "LTrc", NY_SEAL[0] + k, NY_SEAL[1], scale=1.2, rot=0.0)
    # decoration: crystals (red, white, purple), mushrooms, rubble -- off the corridors' middles, the key spots and the
    # Stonecore's building ground
    keep = calm + [(FORGE[0], FORGE[1] - 300), (GATE[0], GATE[1] - 256)]
    base_inner = box((BASE[0] + BASE[2]) / 2, (BASE[1] + BASE[3]) / 2, (BASE[2] - BASE[0]) / 2 - 420,
                     (BASE[3] - BASE[1]) / 2 - 420)
    free = lambda x, y: all(math.hypot(x - a, y - b) > 520 for a, b in keep) and base_inner(x, y) > 0
    pts = 0
    for i, j in t.corners((x0 + 256, y0 + 256, x1 - 256, y1 - 256)):
        x, y = t.cxy(i, j)
        cs = [t.corner(i + a, j + b) for a in (-1, 0, 1) for b in (-1, 0, 1)]
        if any(c["IsBoundary"] or c["IsRamp"] for c in cs) or len({c["CliffLevel"] for c in cs}) != 1:
            continue
        lv = cs[4]["CliffLevel"]
        if lv == 4 or not free(x, y):
            continue
        near_wall = any(t.corner(i + a, j + b)["IsBoundary"] or t.corner(i + a, j + b)["CliffLevel"] != lv
                        for a in (-2, 0, 2) for b in (-2, 0, 2))
        corridor = floor(x, y) < 0 and all(rooms[k](x, y) > 0 for k in rooms)
        if corridor and not near_wall:
            continue  # the middle of a corridor stays clear
        q = r.random()
        if lv == 3 and hills["crimson"](x, y) < 0 and q < 0.10:
            dd.add("Dungeon_Deepholm.json", "DZc1", x, y, scale=r.uniform(0.8, 1.3), variation=1 + r.randrange(9))
            t.bake(x, y, 4, 4)
        elif near_wall and q < 0.09:
            typ = r.choice(["DZc1", "DZc1", "IRcy", "IRcy", "D037"])
            dd.add("Dungeon_Deepholm.json", typ, x, y, scale=r.uniform(0.8, 1.25),
                   variation=1 + r.randrange(9) if typ != "IRcy" else r.randrange(10))
            t.bake(x, y, 4, 4)
        elif q < 0.13:
            dd.add("Dungeon_Deepholm.json", r.choice(["ZPms", "APms"]), x, y, scale=r.uniform(0.8, 1.2),
                   variation=r.randrange(3))
        elif near_wall and q < 0.17:
            dd.add("Dungeon_Deepholm.json", r.choice(["GRst", "GRrk"]), x, y, scale=r.uniform(0.8, 1.2),
                   variation=r.randrange(4))
            t.bake(x, y, 4, 4)
        else:
            continue
        pts += 1
    for k in range(6):
        a = k * math.pi / 3
        x, y = D(1250 + 230 * math.cos(a), 6150 + 230 * math.sin(a))
        dd.add("Dungeon_Deepholm.json", "OZfc", x, y, scale=1.0, z=t.ground_z(x, y) + 420)
    # corridors are unbuildable (nobody seals the way with a tower); rooms and plateaus are not
    corr = union(*[dpath(p, w) for p, w in corridors])
    big = union(*rooms.values())
    t.mark_unbuildable(lambda x, y: corr(x, y) < 0 and big(x, y) > 0, DEEPHOLM)
    t.repath((x0, y0, x1, y1), plateau_level=4)
    # walkable pockets that cannot be reached from the Stonecore (noise between two cliffs) become rock
    for _ in range(2):
        pockets = unreachable_tiles(t, DEEPHOLM, D(1450, 1450))
        for i, j in pockets:
            for a in (0, 1):
                for b in (0, 1):
                    c = t.corner(i + a, j + b)
                    if not c["IsBoundary"] and not c["IsRamp"]:
                        c["CliffLevel"] = 4
                        c["Texture"] = t.tex["Qrck"]
        if not pockets:
            break
        t.repath((x0, y0, x1, y1), plateau_level=4)
    # below Deepholm only the passage's own cells are recomputed (Ny'alotha's doodads keep their baked pathing; the
    # ones that stood in the passage are gone or moved)
    for cy in range((lrect[1] - MINY) // CELL, (DEEPHOLM[1] - MINY) // CELL):
        for cx in range((lrect[0] - MINX) // CELL, (lrect[2] - MINX) // CELL):
            x, y = MINX + cx * CELL + 16, MINY + cy * CELL + 16
            if low(x, y) < 300:
                k = cy * t.PW + cx
                v = t.cell_value(cx, cy)
                if v == 64 and k in t.baked:
                    v = t.baked[k]
                t.C[k] = v
                t.sm["Cells"][k] = 0
    t.changed = set()
    return extra, pts


def unreachable_tiles(t, rect, start):
    x0, y0, x1, y1 = rect
    cx0, cy0, cx1, cy1 = (x0 - MINX) // CELL, (y0 - MINY) // CELL, (x1 - MINX) // CELL, (y1 - MINY) // CELL
    walk = lambda cx, cy: not t.C[cy * t.PW + cx] & 0x02
    s = (int((start[0] - MINX) // CELL), int((start[1] - MINY) // CELL))
    seen, stack = {s}, [s]
    while stack:
        a, b = stack.pop()
        for da, db in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (a + da, b + db)
            if cx0 <= q[0] < cx1 and cy0 <= q[1] < cy1 and q not in seen and walk(*q):
                seen.add(q)
                stack.append(q)
    tiles = set()
    for cy in range(cy0, cy1):
        for cx in range(cx0, cx1):
            if walk(cx, cy) and (cx, cy) not in seen:
                tiles.add((cx // 4, cy // 4))
    return tiles


def nyalotha_entrance(t, dd):
    """the doodads in the passage's end move aside (the tomb stays, a little west), two obelisks flank the rocks"""
    moves = {33992: (-24600, -4700)}                       # D01T the tomb (and its roof obelisk)
    roof = {33994: (-24600 + 8, -4700 + 29)}
    drop = {33988, 33984, 34165, 34166, 34068, 33996, 33990, 34030}  # silithid walls, mountains, ruins, obelisks
    out = 0
    d = os.path.join(MAP, "Doodads")
    for f in sorted(os.listdir(d)):
        items = load(os.path.join(d, f))
        keep, changed = [], False
        for o in items:
            n = o["CreationNumber"]
            if n in drop and abs(o["Position"]["X"] + 24100) < 700 and abs(o["Position"]["Y"] + 4600) < 700:
                changed = True
                out += 1
                continue
            for table, dz in ((moves, 0.0), (roof, 205.0)):
                if n in table and abs(o["Position"]["X"] + 24100) < 700:
                    x, y = table[n]
                    o["Position"]["X"], o["Position"]["Y"] = x, y
                    o["Position"]["Z"] = round(t.ground_z(x, y) + dz, 3)
                    changed = True
            keep.append(o)
        if changed:
            save(os.path.join(d, f), keep)
    for x in (-24000 - 360, -24000 + 360):
        dd.add("Dungeon_Deepholm.json", "D05D", x, -4300, scale=1.6, rot=5.5)
    return out


# ------------------------------------------------------------------ 4. the forest line
def logging_tree_type():
    p = os.path.join(MAP, "DestructableData", LOGGING_TREE + ".json")
    data = {"OldId": "ATtr", "NewId": LOGGING_TREE, "Unk": [0], "Modifications": [
        {"Id": "bnam", "Type": 3, "Value": "Ashenvale Tree (logging)"},
        {"Id": "bsuf", "Type": 3, "Value": "(the forest line)"}]}
    with open(p, "w", encoding="utf-8") as f:
        f.write(json.dumps(data, indent=2, ensure_ascii=False))


def red_crystal_type():
    p = os.path.join(MAP, "DoodadData", "DZc1.json")
    mods = [{"Id": "dnam", "Type": 3, "Value": "Crystal (Red)"}, {"Id": "dptx", "Type": 3, "Value": ""},
            {"Id": "dtil", "Type": 3, "Value": "*"}]
    for v in range(1, 10):
        mods += [{"Variation": v, "Id": "dvg1", "Value": 40}, {"Variation": v, "Id": "dvb1", "Value": 40}]
    with open(p, "w", encoding="utf-8") as f:
        f.write(json.dumps({"OldId": "IRcy", "NewId": "DZc1", "Unk": [0], "Modifications": mods}, indent=2,
                           ensure_ascii=False))


def forest_edit():
    """no trees within 520 of Mannoroth; the trees across the line's middle (480 along it) are logging trees"""
    line = v11.FOREST2
    total = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(line, line[1:]))
    half, s = total / 2, 0.0
    for a, b in zip(line, line[1:]):
        seg = math.hypot(b[0] - a[0], b[1] - a[1])
        if s + seg >= half:
            f = (half - s) / seg
            mid = (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)
            dirv = ((b[0] - a[0]) / seg, (b[1] - a[1]) / seg)
            break
        s += seg
    trees = load(FOREST_FILE)
    keep, cut, logs = [], 0, 0
    for o in trees:
        x, y = o["Position"]["X"], o["Position"]["Y"]
        if math.hypot(x - MANNOROTH[0], y - MANNOROTH[1]) < 520:
            cut += 1
            continue
        along = (x - mid[0]) * dirv[0] + (y - mid[1]) * dirv[1]
        if abs(along) <= 240:
            o["TypeId"] = o["SkinId"] = struct_le(LOGGING_TREE)
            o["Variation"] = o["Variation"] % 5
            logs += 1
        keep.append(o)
    save(FOREST_FILE, keep)
    return cut, logs, mid


def struct_le(c):
    import struct
    return struct.unpack("<I", c.encode("latin1"))[0]


# ------------------------------------------------------------------ landmass grid
def geography(t):
    src = open(GEO_CS, encoding="utf-8").read()
    m = re.search(r'Grid =\s*"([^"]*)"', src)
    g = list(m.group(1))
    gw = 416
    old = g[:]
    for name, (x0, y0, x1, y1), dx, dy in MOVES:
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
                g[j * gw + i] = '.'
    for name, (x0, y0, x1, y1), dx, dy in MOVES:
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
                if old[j * gw + i] != '.':
                    g[(j + dy // TILE) * gw + i + dx // TILE] = old[j * gw + i]

    def walk_tile(i, j):
        return sum(1 for cy in range(j * 4, j * 4 + 4) for cx in range(i * 4, i * 4 + 4)
                   if not t.C[cy * t.PW + cx] & 0x02) >= 8

    def fill(rect, letter, clear_letters=()):
        x0, y0, x1, y1 = rect
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
                k = j * gw + i
                if g[k] in clear_letters:
                    g[k] = '.'
                if walk_tile(i, j) and g[k] in ('.', letter):
                    g[k] = letter
    for j in range(len(g) // gw):
        for i in range(gw):
            if g[j * gw + i] == 'Y' and not walk_tile(i, j):
                g[j * gw + i] = '.'
    fill(DEEPHOLM_011, 'Y', ('Y',))
    fill((-24960, -4352, -23424, -1920), 'Y')            # the passage (sealed: Ny'alotha stays its own)
    # the Nerubian Tunnels and Azjol-Nerub are one landmass now (the Gilded Gate)
    for k in range(len(g)):
        if g[k] == '[':
            g[k] = 'Z'
    fill((-28672, -32000, -23168, -13440), 'Z')
    fill(AZJOL, 'Z')
    src = src[:m.start(1)] + "".join(g) + src[m.end(1):]
    src = src.replace("25 ('Z') Azjol-Nerub (0.81.1: the north-west corner), 26 ('[') the Nerubian Tunnels.",
                      "25 ('Z') Azjol-Nerub and the Nerubian Tunnels (0.81.2: Azjol-Nerub at the bottom, joined to the "
                      "tunnels by the Gilded Gate; 26 is free again).", 1)
    open(GEO_CS, "w", encoding="utf-8").write(src)


def main():
    if os.path.exists(MARK):
        print("void_layout_0812: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    t = Terrain()
    t.changed = set()
    move_dungeons(t)
    t.changed = set()
    t.save()
    moved = move_objects()
    regs = move_regions()
    t = Terrain()
    t.changed = set()
    voids = drop_doodads_on_void(t, [AZJOL])
    # Deepholm's old doodads go (rebuilt below)
    p = os.path.join(MAP, "Doodads", "Dungeon_Deepholm.json")
    if os.path.exists(p):
        os.remove(p)
    red_crystal_type()
    logging_tree_type()
    dd = Doodads(t)
    walls = azjol_walls(t)
    lv = gilded_gate(t)
    v11.repath_changed(t, plateau_level=max(lv, 2) + 2)
    extra, deco = deepholm(t, dd)
    dropped = nyalotha_entrance(t, dd)
    adec = azjol_decor(t, dd)
    t.save()
    dd.save()
    save(MARK, [])
    cut, logs, mid = forest_edit()
    t = Terrain()
    geography(t)
    print("void_layout_0812: objects moved %d, regions %s; doodads on void dropped %d" % (moved, ", ".join(regs), voids))
    print("  Azjol-Nerub: wall corners %d, Gilded Gate arrives at level %d, eggs/webs %d" % (walls, lv, adec))
    print("  Deepholm: plateaus with an added ramp %d, decoration %d; Ny'alotha entrance: %d doodads dropped" %
          (len(extra), deco, dropped))
    print("  forest line: %d trees by Mannoroth gone, %d logging trees at %d, %d" % (cut, logs, mid[0], mid[1]))
    print("  new doodads: " + ", ".join("%s %d" % (f, len(v)) for f, v in dd.files.items()))
    return 0


if __name__ == "__main__":
    sys.exit(main())
