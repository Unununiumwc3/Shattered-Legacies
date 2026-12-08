"""0.81.1 (maintainer): the void rearranged -- one-shot (refuses when already done).

  python3 tools/shattered-legacies/terrain/void_layout_0811.py

Terrain only (plus the objects that stand in the moved dungeons); the code that knows dungeon coordinates is changed
by hand in the same version (VoidDungeons.cs, the fallback factions' spots, DeepholmEvent, ForestLine, Seals).

1. MOVES (whole dungeons: terrain corners, pathing and shadow cells, doodads, units, regions -- by tile offsets):
   Azjol-Nerub -> the north-west corner; Shadowforge 3712 east; the Undercity -> the bottom, east of the Deadmines;
   the Exodar 384 west; Timbermaw -> east of the Exodar; the Deadmines -> east of the old corner; Nazjatar -> between
   Outland and Argus. The Kul Tiras flagship's interior is removed (void; its ability A0LM was on no unit any more).
   All snapshots first, then every old place is cleared, then everything is pasted (the new places overlap old ones).
2. WATER, straight edges: the Scarlet sea becomes a rectangle down to the sea north of Kalimdor (west edge x -12800);
   Kalimdor's west coast: a straight line at x -22528 (y -3500 .. 9216: the notch south of it becomes water, the sea
   west of it void), then x -21504 (to 11520, the islet stays) and x -20224 (to 16512: the sea west of the Azuremyst
   island becomes void -- room for Timbermaw).
3. DEEPHOLM, rebuilt longer (x -28416 .. -24064, y -1920 .. 11392; the maintainer's blueprint): the Stonecore (the
   start, Deathwing's forge and the ritual circle, the Deepholm Core) in the south-west; the Crumbling Depths, a
   serpentine up the east side; the Temple of Earth (the hub, off the main way) in the middle; three high grounds one
   cliff level up (the Crimson Expanse above the Stonecore with a ramp down into it, Therazane's Throne east of the
   hub, Masters' Gate / Deathwing's Fall in the north, reached from the hub by a ramp and from the way by a ramp that
   rocks block); the way winds on (Needlerock Chasm) to the exit chamber in the north-west (the rift's gate).
   A sealed passage leaves the way east of Therazane's Throne and runs south outside Deepholm's wall into Ny'alotha
   (rocks at its south end: ShatteredLegacies/Terrain/Seals.cs keeps them invulnerable until opened).
4. THE NERUBIAN TUNNELS (new, west of Ahn'Qiraj and the south-west corner, about 45k of way): from a sealed
   entrance in the temple of Ahn'Qiraj's west wall a hall, then north, back south along the west wall, then eight
   switchbacks through the corner down to the end hall (the spot for the portal to Azjol-Nerub later); a dead end
   south of the entrance hall.
5. THE FOREST LINE, now roughly north-south (the maintainer's line): from the ridge south-west of the Fountain of Blood
   to the rocks by Mannoroth.
Then the landmass grid (Ai/AiGeography.cs) follows; gen_routes.py runs after this (by hand).
"""
import json
import math
import os
import random
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import terrain_081 as t81  # noqa: E402
from terrain_081 import (Terrain, Doodads, Noise, disc, box, path, union, load, save, code, floor_points,  # noqa
                         MINX, MINY, TILE, CELL, MAP, ROOT)

REGIONS_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Regions.g.cs")
GEO_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Ai", "AiGeography.cs")
MARK = os.path.join(MAP, "Doodads", "Dungeon_NerubianTunnels.json")

# (name, source rectangle (tile aligned, takes in the dungeon and its void ring), dx, dy)
MOVES = [
    ("Azjol-Nerub", (-14592, -31744, -7936, -24448), -14080, 49536),
    ("Shadowforge", (-24448, 21120, -17920, 24832), 3712, 0),
    ("Undercity", (-28672, 21120, -25728, 24832), 11136, -52992),
    ("Exodar", (-28288, 12800, -25088, 16256), -384, 0),
    ("Timbermaw", (-16512, 21376, -14208, 23552), -7424, -8448),
    ("Deadmines", (-28672, -31488, -24448, -22912), 5504, -128),
    ("Nazjatar", (-23168, -30976, -15360, -25600), 32640, -1024),
]
CLEAR = [("Kul Tiras flagship", (8576, -31488, 10112, -28672))]
DEEPHOLM_OLD = (-28416, -2048, -24192, 7552)
DEEPHOLM = (-28416, -1920, -23552, 11392)   # the passage to Ny'alotha runs inside its east wall (x -24064)

# Deepholm, in its own frame (u, v from the south-west corner -28416, -1920)
DU, DV = -28416, -1920
FORGE = (DU + 1150.0, DV + 1600.0)     # DeepholmEvent ForgeX/Y; the ritual circle 300 south of it
CORE = (DU + 1150.0, DV + 700.0)       # nZvg Deepholm Core
GATE = (DU + 760.0, DV + 12720.0)      # VoidDungeons: the gate, arrival 256 south
OLD_CORE = (-26304.0, -1344.0)
NY_SEAL = (-24064.0, -4096.0)          # rocks at the Ny'alotha end of the passage
PASS_X = -24064                        # the passage's centre line
AQ_SEAL = (-24576.0, -17920.0)         # rocks at the Ahn'Qiraj end of the tunnels' entrance
TUNNEL_END = (-25150.0, -31250.0)      # the end hall (the portal to Azjol-Nerub, later)
FOREST2 = [(-14336, -128), (-14016, 384), (-13568, 1024), (-13120, 1664), (-12736, 2240), (-12544, 2432)]
FOREST2_WIDTH = 640


def inside(r, x, y):
    return r[0] <= x < r[2] and r[1] <= y < r[3]


# --- WC3 ramps: a tile whose four corners are all ramp corners is walkable (unbuildable) even across a cliff level
_cell_value = Terrain.cell_value


def cell_value(self, cx, cy):
    i, j = cx // 4, cy // 4
    cs = [self.corner(i, j), self.corner(i + 1, j), self.corner(i, j + 1), self.corner(i + 1, j + 1)]
    if all(c["IsRamp"] for c in cs) and not any(c["IsBoundary"] for c in cs):
        return 72
    return _cell_value(self, cx, cy)


Terrain.cell_value = cell_value
_set_floor, _set_void = Terrain.set_floor, Terrain.set_void


def _track(self, i, j):
    if not hasattr(self, "changed"):
        self.changed = set()
    self.changed.add((i, j))


def set_floor(self, i, j, *a, **k):
    _track(self, i, j)
    return _set_floor(self, i, j, *a, **k)


def set_void(self, i, j):
    _track(self, i, j)
    return _set_void(self, i, j)


Terrain.set_floor, Terrain.set_void = set_floor, set_void


def repath_changed(t, plateau_level=3):
    """recomputes only the cells of tiles that touch a changed corner (existing ground keeps its baked doodads)"""
    tiles = set()
    for i, j in getattr(t, "changed", ()):
        for a in (-1, 0):
            for b in (-1, 0):
                tiles.add((i + a, j + b))
    for i, j in tiles:
        if not (0 <= i < t.W - 1 and 0 <= j < t.H - 1):
            continue
        x, y = MINX + i * TILE, MINY + j * TILE
        t.repath((x, y, x + TILE, y + TILE), plateau_level=plateau_level)
    t.changed = set()


# ------------------------------------------------------------------ 1. moves
def move_dungeons(t):
    W, PW = t.W, t.PW
    snaps = []
    for name, (x0, y0, x1, y1), dx, dy in MOVES:
        assert dx % TILE == 0 and dy % TILE == 0, name
        corners = {}
        for i, j in t.corners((x0, y0, x1, y1)):
            corners[(i, j)] = dict(t.corner(i, j))
        cells = {}
        for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
            for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
                k = cy * PW + cx
                cells[(cx, cy)] = (t.C[k], t.sm["Cells"][k])
        snaps.append((name, (x0, y0, x1, y1), dx, dy, corners, cells))
    for name, r in [(m[0], m[1]) for m in MOVES] + CLEAR:
        clear(t, r)
    for name, r, dx, dy, corners, cells in snaps:
        di, dj, dcx, dcy = dx // TILE, dy // TILE, dx // CELL, dy // CELL
        for (cx, cy), (v, s) in cells.items():
            k = (cy + dcy) * PW + cx + dcx
            if t.C[k] != 206 and v != 206:
                sys.exit("void_layout_0811: %s lands on ground at cell %d,%d" % (name, cx + dcx, cy + dcy))
        for (i, j), c in corners.items():
            t.T[(j + dj) * W + i + di].update(c)
        for (cx, cy), (v, s) in cells.items():
            k = (cy + dcy) * PW + cx + dcx
            t.C[k] = v
            t.sm["Cells"][k] = s


def clear(t, r):
    for i, j in t.corners(r):
        t.set_void(i, j)
    x0, y0, x1, y1 = r
    for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
        for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
            k = cy * t.PW + cx
            t.C[k] = 206
            t.sm["Cells"][k] = 0


def move_objects():
    """doodads and units in a moved dungeon move with it; those in a cleared place (and the old Deepholm's doodads
    and the old forest line) go"""
    moved = removed = 0
    for sub in ("Doodads", "Units"):
        d = os.path.join(MAP, sub)
        for f in sorted(os.listdir(d)):
            if sub == "Doodads" and f in ("Dungeon_Deepholm.json", "Terrain_ForestLine.json"):
                os.remove(os.path.join(d, f))
                continue
            items = load(os.path.join(d, f))
            keep, changed = [], False
            for o in items:
                q = o["Position"]
                if any(inside(r, q["X"], q["Y"]) for _, r in CLEAR):
                    removed += 1
                    changed = True
                    continue
                for name, r, dx, dy in MOVES:
                    if inside(r, q["X"], q["Y"]):
                        q["X"] = round(q["X"] + dx, 3)
                        q["Y"] = round(q["Y"] + dy, 3)
                        moved += 1
                        changed = True
                        break
                keep.append(o)
            if changed:
                save(os.path.join(d, f), keep)
    return moved, removed


def move_deepholm_units():
    n = 0
    for name in ("Dungeon_Content.json", "Dungeon_ControlPoints.json"):
        p = os.path.join(MAP, "Units", name)
        units = load(p)
        for u in units:
            q = u["Position"]
            if inside(DEEPHOLM_OLD, q["X"], q["Y"]):
                q["X"] = round(q["X"] + CORE[0] - OLD_CORE[0], 3)
                q["Y"] = round(q["Y"] + CORE[1] - OLD_CORE[1], 3)
                n += 1
        save(p, units)
    return n


def move_regions():
    """regions wholly inside a moved dungeon move (JSON and Regions.g.cs)"""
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
            # a region just over the edge of its dungeon (the Exodar's base) moves too, kept inside the map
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


# ------------------------------------------------------------------ 2. water
def is_water_corner(c):
    return c["IsWater"] and not c["IsBoundary"] and c["Height"] <= 0.3


def cut_sea(t, rect):
    """water -> void (land stays)"""
    x0, y0, x1, y1 = rect
    n = 0
    for i, j in t.corners(rect):
        c = t.corner(i, j)
        if is_water_corner(c):
            t.set_void(i, j)
            n += 1
    for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
        for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
            k = cy * t.PW + cx
            if t.C[k] != 206 and not t.C[k] & 0x40:
                t.C[k] = 206
                t.sm["Cells"][k] = 0
    return n


def fill_sea(t, rect, depth=-0.5):
    """void -> deep sea"""
    n = 0
    for i, j in t.corners(rect):
        c = t.corner(i, j)
        if c["IsBoundary"]:
            t.set_floor(i, j, depth, "Gsqd", water=True)
            n += 1
    return n


def water_edits(t):
    a = fill_sea(t, (-12800, 18688, -8064, 24704))
    # only Kalimdor's own sea is cut (x from -24320: the dungeons west of it keep their water)
    b = cut_sea(t, (-24320, -3328, -22528, 9216))
    c = fill_sea(t, (-22528, 4096, -20480, 9216))
    d = cut_sea(t, (-24320, 9216, -21504, 11520))
    e = cut_sea(t, (-24320, 11520, -20224, 16512))  # to the Azuremyst island's own coast (room for Timbermaw)
    repath_changed(t)
    return a, b + d + e, c


# ------------------------------------------------------------------ 3. Deepholm
def D(u, v):
    return DU + u, DV + v


def dpath(points, width):
    return path([D(u, v) for u, v in points], width)


def ddisc(u, v, r):
    return disc(DU + u, DV + v, r)


def dbox(u0, v0, u1, v1, rnd=200):
    return box(DU + (u0 + u1) / 2, DV + (v0 + v1) / 2, (u1 - u0) / 2, (v1 - v0) / 2, rnd)


def deepholm_shapes():
    rooms = {
        "stonecore": ddisc(1150, 1250, 980),
        "temple": ddisc(1250, 6150, 640),
        "exit": ddisc(760, 12560, 560),
    }
    way = [
        [(1950, 1450), (2850, 850), (3420, 1350), (3420, 2150), (2850, 2700), (3420, 3300), (3420, 4050), (2900, 4550),
         (3420, 5000)],                                                      # the Crumbling Depths (lower serpentine)
        [(3420, 5000), (3420, 8100)],                                        # east of Therazane's Throne
        [(3420, 8100), (2050, 8350), (2050, 9050), (3420, 9300), (3420, 11850), (2500, 12500), (1100, 12620)],
    ]                                                                        # Needlerock Chasm to the exit
    branches = [
        [(3420, 4750), (2400, 4700), (1700, 5550)],                          # the way -> the Temple (hub)
        [(1250, 6150), (2000, 6150)],                                        # hub -> ramp up to Therazane's Throne
        [(1000, 6700), (760, 7350), (760, 7800)],                            # hub -> ramp up to Masters' Gate
        [(3420, 10560), (3000, 10560)],                                      # the way -> the blocked ramp
        [(3420, 6600), (4100, 6600)],                                        # the way -> the sealed passage
    ]
    floor = union(*rooms.values(), *[dpath(p, 780) for p in way], *[dpath(p, 700) for p in branches])
    hills = {
        "crimson": dbox(300, 2380, 2250, 4150, 300),        # the Crimson Expanse
        "therazane": dbox(2240, 5250, 2950, 7700, 250),      # Therazane's Throne
        "masters": dbox(200, 8020, 1600, 10300, 300),        # Masters' Gate
        "deathwing": dbox(900, 9700, 2830, 11500, 300),      # Deathwing's Fall
    }
    hill = union(*hills.values())
    return rooms, floor, hills, hill


# ramps: (u at the low side's first corner, v at the first corner across, axis, direction, width in corners)
#   axis 'x': the slope runs along u (direction +1 = up eastwards); axis 'y': along v
RAMPS = [
    ("crimson-stonecore", 576, 2176, "y", +1, 5),    # up north from the Stonecore into the Crimson Expanse
    ("therazane", 2048, 5888, "x", +1, 5),           # up east from the hub corridor
    ("masters", 512, 7680, "y", +1, 5),              # up north from the hub's way into Masters' Gate
    ("deathwing-blocked", 2944, 10368, "x", -1, 5),  # up west from the way into Deathwing's Fall (rocks)
]


def stamp_ramp(t, u0, v0, axis, direction, width):
    i0 = (DU + u0 - MINX) // TILE
    j0 = (DV + v0 - MINY) // TILE
    for k in range(-1, 4):
        for a in range(width):
            i, j = (i0 + direction * k, j0 + a) if axis == "x" else (i0 + a, j0 + direction * k)
            c = t.corner(i, j)
            level = 2 if k <= 1 else 3
            c["CliffLevel"] = level
            c["Height"] = 0.55
            c["IsBoundary"] = False
            c["IsWater"] = False
            c["IsRamp"] = 0 <= k <= 2
    # the corners beside the ramp keep it closed (rock on both sides, one tile out)
    for k in range(0, 3):
        for a in (-1, width):
            i, j = (i0 + direction * k, j0 + a) if axis == "x" else (i0 + a, j0 + direction * k)
            c = t.corner(i, j)
            if c["CliffLevel"] == 2 and k == 2:
                c["CliffLevel"] = 3


def ramp_centre(u0, v0, axis, direction, width):
    if axis == "x":
        return D(u0 + direction * 128, v0 + (width - 1) * 64)
    return D(u0 + (width - 1) * 64, v0 + direction * 128)


def deepholm(t, dd):
    r = random.Random(21)
    rooms, floor, hills, hill = deepholm_shapes()
    n1, n2 = Noise(31, 300), Noise(32, 900)
    calm = [ramp_centre(*rp[1:]) for rp in RAMPS]

    def noise(x, y):
        q = min(math.hypot(x - a, y - b) for a, b in calm)
        k = 0.0 if q < 450 else min(1.0, (q - 450) / 300)
        return k * (0.7 * n1(x, y) + 0.3 * n2(x, y))

    passage = path([D(3900, 6600), (PASS_X, DV + 6400), (PASS_X, -1920)], 600)
    x0, y0, x1, y1 = DEEPHOLM
    for i, j in t.corners(DEEPHOLM):
        x, y = t.cxy(i, j)
        if x in (x0, x1) or y in (y0, y1):
            if passage(x, y) < 0 and y == y0:
                t.set_floor(i, j, 0.55, "Odtr", cliff_tex="CNdi")
            else:
                t.set_void(i, j)
            continue
        fl = floor(x, y) + 110 * noise(x, y)
        hl = hill(x, y) + 110 * noise(x, y)
        ps = passage(x, y)
        if fl < 0 or ps < 0:
            tex = "Odtr" if n1(x * 1.4, y * 1.4) > -0.35 else "Olgb"
            if rooms["stonecore"](x, y) < 0:
                tex = "Odtr" if n1(x, y) > -0.2 else "Bdrh"
            if rooms["temple"](x, y) < 0:
                tex = "Olgb" if math.hypot(x - DU - 1250, y - DV - 6150) < 420 or n1(x, y) > 0.3 else "Odtr"
            t.set_floor(i, j, 0.55 + 0.12 * n1(x, y), tex, cliff_tex="CNdi")
        elif hl < 0:
            tex = "Olgb"
            if hills["crimson"](x, y) < 0:
                tex = "Fdrg" if n1(x, y) > -0.3 else "Odtr"
            elif hills["therazane"](x, y) < 0:
                tex = "Olgb" if n1(x, y) > -0.2 else "Qrck"
            t.set_floor(i, j, 0.55 + 0.1 * n1(x, y), tex, level=3, cliff_tex="CNdi")
        else:
            d = max(-fl, -hl, 0)
            rise = min(max(min(fl, hl), 0) / 500.0, 1.0)
            t.set_floor(i, j, 0.45 + 0.9 * rise + 0.35 * n1(x * 1.7, y * 1.7),
                        "Qrck" if n2(x, y) > -0.2 else "Nrck", level=4, cliff_tex="CNdi")
    for name, u0, v0, axis, direction, width in RAMPS:
        stamp_ramp(t, u0, v0, axis, direction, width)
    # the passage below Deepholm's wall down to Ny'alotha (cut through Ny'alotha's northern rocks)
    ny_h = t.corner((-24000 - MINX) // TILE, (-5120 - MINY) // TILE)["Height"]
    low = path([(PASS_X, -1920), (PASS_X, -3584), (-24192, -4600), (-24064, -5150)], 600)
    lrect = (-24832, -5376, -23552, -1920)
    for i, j in t.corners(lrect):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        d = low(x, y)
        if d < 0:
            h = 0.55 + (ny_h - 0.55) * min(1.0, max(0.0, (-2600 - y) / 2200))
            t.set_floor(i, j, h, "Odtr", cliff_tex="CNdi")
        elif d < 260 and c["IsBoundary"]:
            t.set_floor(i, j, 0.9 + 0.3 * n1(x, y), "Nrck", level=3, cliff_tex="CNdi")
    repath_changed(t, plateau_level=4)
    # rocks: the blocked ramp (destructible), the seal at Ny'alotha (invulnerable: Seals.cs)
    bx, by = ramp_centre(*RAMPS[3][1:])
    # rocks stand 128 apart (a 4x4 footprint each: no gap)
    for k in (-384, -256, -128, 0, 128, 256, 384):
        dd.add("Dungeon_Deepholm.json", "LTrc", bx + 64, by + k, scale=1.1, rot=0.0)
    for k in (-384, -256, -128, 0, 128, 256, 384):
        dd.add("Dungeon_Deepholm.json", "LTrc", NY_SEAL[0] + k, NY_SEAL[1], scale=1.2, rot=0.0)
    # decoration
    keep = [FORGE, (FORGE[0], FORGE[1] - 300), CORE, GATE, (GATE[0], GATE[1] - 256)] + calm
    free = lambda x, y: all(math.hypot(x - a, y - b) > 480 for a, b in keep)
    sdf_open = lambda x, y: min(floor(x, y), hill(x, y))
    for x, y in floor_points(t, DEEPHOLM, sdf_open, near_wall=240):
        if not free(x, y):
            continue
        if hills["crimson"](x, y) < 0 and r.random() < 0.3:
            dd.add("Dungeon_Deepholm.json", "IRcy", x, y, scale=r.uniform(0.8, 1.2), variation=r.randrange(9))
            t.bake(x, y, 8, 8)
        elif r.random() < 0.07:
            dd.add("Dungeon_Deepholm.json", "GRst", x, y, scale=r.uniform(0.9, 1.3), variation=r.randrange(4))
            t.bake(x, y, 4, 4)
        elif r.random() < 0.05:
            dd.add("Dungeon_Deepholm.json", "GRrk", x, y, scale=r.uniform(0.8, 1.1), variation=r.randrange(10))
            t.bake(x, y, 4, 4)
    for x, y in floor_points(t, DEEPHOLM, floor):
        if rooms["stonecore"](x, y) < -150 and free(x, y) and r.random() < 0.05:
            dd.add("Dungeon_Deepholm.json", "DOlc", x, y, scale=r.uniform(0.9, 1.3), variation=r.randrange(4))
    for k in range(6):
        a = k * math.pi / 3
        x, y = D(1250 + 230 * math.cos(a), 6150 + 230 * math.sin(a))
        dd.add("Dungeon_Deepholm.json", "OZfc", x, y, scale=1.0, z=t.ground_z(x, y) + 420)
    # corridors are unbuildable (nobody seals the way with a tower); chambers and high grounds are not
    big = union(*rooms.values(), hill)
    t.mark_unbuildable(lambda x, y: big(x, y) > 0, DEEPHOLM)
    t.repath((x0, y0, x1, y1), plateau_level=4)
    t.changed = set()


# ------------------------------------------------------------------ 4. the Nerubian tunnels
L_COLUMN = (-28672, -22784, -26112, -13440)
L_CORNER = (-28672, -32000, -24576, -22784)


def in_l(x, y):
    return (L_COLUMN[0] <= x <= L_COLUMN[2] and L_COLUMN[1] <= y <= L_COLUMN[3]) or \
           (L_CORNER[0] <= x <= L_CORNER[2] and L_CORNER[1] <= y <= L_CORNER[3])


def l_border(x, y):
    return in_l(x, y) and not all(in_l(x + a, y + b) for a in (-128, 0, 128) for b in (-128, 0, 128))


def tunnels(t, dd):
    r = random.Random(41)
    n1 = Noise(51, 260)
    route = [(-26700, -17900), (-26700, -13950), (-28050, -13950), (-28050, -22400), (-28100, -23200)]
    lanes = [-23200 - 1150 * k for k in range(8)]
    for k, y in enumerate(lanes):
        a, b = (-28100, -25150) if k % 2 == 0 else (-25150, -28100)
        route += [(a, y), (b, y)]
    route = [q for k, q in enumerate(route) if k == 0 or q != route[k - 1]]
    corridors = path(route, 760)
    halls = union(disc(-26700, -17900, 520), disc(-27380, -13950, 560), disc(-28050, -18600, 480),
                  disc(-26200, -27800, 520), disc(-27050, -25500, 480), disc(*TUNNEL_END, 640),
                  path([(-26700, -17900), (-26700, -21000)], 700), disc(-26700, -21100, 560))
    entrance = path([(-26700, -17900), (-23880, -17900)], 620)
    sdf = union(corridors, halls)
    aq_h = t.corner((-23800 - MINX) // TILE, (-17920 - MINY) // TILE)["Height"]
    rect = (-28672, -32000, -23552, -13440)
    for i, j in t.corners(rect):
        x, y = t.cxy(i, j)
        e = entrance(x, y)
        if e < 0 and x > -26112:
            h = 0.55 + (aq_h - 0.55) * max(0.0, min(1.0, (x + 25200) / 1300))
            t.set_floor(i, j, h, "Ndrt" if n1(x, y) > -0.2 else "Odtr", cliff_tex="CNdi")
            continue
        if not in_l(x, y):
            if 0 <= e < 260 and t.corner(i, j)["IsBoundary"]:
                t.set_floor(i, j, 0.9 + 0.3 * n1(x, y), "Nrck", level=3, cliff_tex="CNdi")
            continue
        if l_border(x, y) and e >= 0:
            t.set_void(i, j)
            continue
        d = min(sdf(x, y), e) + 100 * n1(x, y)
        if d < 0:
            t.set_floor(i, j, 0.5 + 0.12 * n1(x * 1.3, y * 1.3), "Ndrt" if n1(x, y) > -0.25 else "Idki", cliff_tex="CNdi")
        else:
            rise = min(d / 500.0, 1.0)
            t.set_floor(i, j, 0.45 + 0.9 * rise + 0.3 * n1(x * 1.7, y * 1.7), "Nrck" if n1(x, y) > -0.1 else "Isnw",
                        level=3, cliff_tex="CNdi")
    changed = set(t.changed)
    repath_changed(t, plateau_level=3)
    for k in (-384, -256, -128, 0, 128, 256, 384):
        dd.add("Dungeon_NerubianTunnels.json", "LTrc", AQ_SEAL[0], AQ_SEAL[1] + k, scale=1.2, rot=0.0)
    for x, y in floor_points(t, rect, lambda x, y: sdf(x, y) if in_l(x, y) else 999, near_wall=230):
        if r.random() < 0.05:
            dd.add("Dungeon_NerubianTunnels.json", "NRwr", x, y, scale=r.uniform(0.7, 1.0), variation=r.randrange(8))
            t.bake(x, y, 8, 8)
        elif r.random() < 0.08:
            dd.add("Dungeon_NerubianTunnels.json", "GTsh", x, y, scale=r.uniform(0.8, 1.1), variation=r.randrange(8))
    t.changed = changed
    repath_changed(t, plateau_level=3)


# ------------------------------------------------------------------ 5. the forest line
def forest(t, dd):
    r = random.Random(14)
    band = path(FOREST2, FOREST2_WIDTH)
    units = []
    for f in os.listdir(os.path.join(MAP, "Units")):
        for u in load(os.path.join(MAP, "Units", f)):
            q = u["Position"]
            if -15500 < q["X"] < -11500 and -1000 < q["Y"] < 3500:
                units.append((q["X"], q["Y"]))
    n = 0
    for gy in range(-512, 3000, 128):
        for gx in range(-14848, -12032, 128):
            x, y = gx + 64, gy + 64
            if band(x, y) > 0 or any(math.hypot(x - ux, y - uy) < 200 for ux, uy in units):
                continue
            v = t.C[((y - MINY) // CELL) * t.PW + (x - MINX) // CELL]
            if v == 206 or (v & 0x02 and not v & 0x40):
                continue  # void / deep water
            if v & 0x02 and r.random() < 0.5:
                continue  # rough land: half as dense (no gap anyway)
            typ = "ATtc" if band(x, y) > -100 and r.random() < 0.35 else "ATtr"
            dd.add("Terrain_ForestLine.json", typ, x + r.uniform(-18, 18), y + r.uniform(-18, 18),
                   scale=r.uniform(0.95, 1.2), variation=r.randrange(3 if typ == "ATtc" else 5))
            n += 1
    return n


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
    for _, (x0, y0, x1, y1) in CLEAR:
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
                g[j * gw + i] = '.'

    def walk_tile(i, j):
        return sum(1 for cy in range(j * 4, j * 4 + 4) for cx in range(i * 4, i * 4 + 4)
                   if not t.C[cy * t.PW + cx] & 0x02) >= 8

    def fill(rect, letter, clear_first):
        x0, y0, x1, y1 = rect
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
                k = j * gw + i
                if clear_first and g[k] == letter:
                    g[k] = '.'
                if walk_tile(i, j) and g[k] in ('.', letter):
                    g[k] = letter
    fill(DEEPHOLM_OLD, 'Y', True)
    fill(DEEPHOLM, 'Y', False)
    fill((-24832, -4352, -23552, -1920), 'Y', False)    # the passage (sealed: Ny'alotha stays its own)
    fill((-28672, -32000, -23552, -13440), '[', True)   # the tunnels: landmass 26
    src = src[:m.start(1)] + "".join(g) + src[m.end(1):]
    src = src.replace("25 ('Z') Azjol-Nerub.", "25 ('Z') Azjol-Nerub (0.81.1: the north-west corner), 26 ('[') the Nerubian "
                      "Tunnels.", 1)
    open(GEO_CS, "w", encoding="utf-8").write(src)


def main():
    if os.path.exists(MARK):
        print("void_layout_0811: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    t = Terrain()
    w = water_edits(t)  # first, on the old layout (the cuts must not reach a dungeon)
    t.changed = set()
    move_dungeons(t)
    clear(t, DEEPHOLM_OLD)
    t.changed = set()   # moved and cleared cells are final (a repath would lose the doodads baked into them)
    t.save()
    moved, removed = move_objects()
    dh = move_deepholm_units()
    regs = move_regions()
    t = Terrain()
    dd = Doodads(t)
    deepholm(t, dd)
    tunnels(t, dd)
    trees = forest(t, dd)
    t.save()
    dd.save()
    if not os.path.exists(MARK):
        save(MARK, [])
    geography(t)
    print("void_layout_0811: objects moved %d, removed %d (flagship), Deepholm units %d, regions %s" %
          (moved, removed, dh, ", ".join(regs)))
    print("  water: %d corners filled (Scarlet), %d cut (west coast), %d filled (notch); forest trees %d" %
          (w[0], w[1], w[2], trees))
    print("  new doodads: " + ", ".join("%s %d" % (f, len(v)) for f, v in dd.files.items()))
    return 0


if __name__ == "__main__":
    sys.exit(main())
