"""0.81.3 (maintainer, 2026-12-10): Deepholm as a snake, Azjol-Nerub's gate hall, the Nerubian Tunnels reworked --
one-shot (refuses when already done).

  python3 tools/shattered-legacies/terrain/void_layout_0813.py

Terrain and the objects standing in it; the code that knows the coordinates changes by hand in the same version, the
CPs / creeps come from content/void_dungeons.py and content/dungeon_content.py (run them after this, then
ai/gen_routes.py).

1. THE UNDERCITY moves 1536 east (room for Azjol-Nerub's gate hall).
2. AZJOL-NERUB: the arch on its east side opens -- a corridor east and north to the GATE HALL in the top-right corner
   (new ground). On its north wall: a copy of the Icecrown Glacier door (the wall between two spider statues, where
   Queen Nezar'Azret stood) -> Icecrown Glacier, and a copy of the Icecrown gate by Sapphiron's lair -> Sapphiron.
   The rim: a uniform rock wall all round (one level above the highest floor), the outermost ring void.
3. DEEPHOLM, a snake (the maintainer: "go the whole way north, corner, the whole way south, corner, the whole way north
   -> exit"): the Twilight's Hammer's base in the south-west, its only way out through the Stonecore (Deathwing's forge
   and the ritual circle lie ON the way), lane 1 north (east), lane 2 south (middle, the Temple of Earth), lane 3 north
   (west) to Lorthuna's Gate and the exit chamber. The hills are the ridges between the lanes -- defence lines: each
   is reached from the lane nearer the base and looks down on the lane before it (no shortcut). The passage to
   Ny'alotha leaves the forge alcove (shorter). About 30,000 walking from the base to the gate.
   The Silithid building that stood in the passage below Deepholm (WL's, from the sea) is gone.
4. THE NERUBIAN TUNNELS: the AQ mouth is clear (the egg sacks, geysers and columns in front of the rocks go); the
   floor changes from Ahn'Qiraj's sand through Nerubian stone to the frost of Azjol-Nerub (by the walking distance);
   a rock rim wherever the floor met the void (the open north end); a Silithid hive at the mouth, rubble in the north
   hall, webs and egg sacks, drifting dust.
5. TIMBERMAW HOLD: a rock rim against the void, a ring of trees inside it (the furbolgs' wisps cut them), clearings for
   the gate, the Shrine of Ursoc, the CP, the Totem Lodge (inside since 0.81.3) and the furbolgs' muster.
6. THE EXODAR: the water north of the hull becomes void; the trees round the airlock become a landing deck (square
   tiles, lanterns along its open edge).
Then the landmass grid (Ai/AiGeography.cs).
"""
import json
import math
import os
import random
import re
import struct
import sys
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import void_layout_0811 as v11  # noqa: E402  (ramp rule, change tracking)
import void_layout_0812 as v12  # noqa: E402
from terrain_081 import (Terrain, Doodads, Noise, disc, box, path, union, load, save,  # noqa: E402
                         MINX, MINY, TILE, CELL, MAP, ROOT)

MARK = os.path.join(MAP, "Doodads", "Terrain_Void_0813.json")
GEO_CS = v12.GEO_CS

UNDERCITY_MOVE = ("Undercity", (-15104, -31872, -12160, -28160), 1536, 0)
AZJOL = (-23168, -31744, -16640, -24704)          # the dungeon before 0.81.3
AZJOL_NEW = (-23168, -31744, -15232, -24704)      # with the gate hall (VoidDungeons.AzjolNerub)
HALL = (-16640, -26240, -15360, -24832)           # the gate hall (ground)
DOOR_ICECROWN = (-16180.0, -24960.0)              # the copied Icecrown Glacier door (centre of its wall)
DOOR_SAPPHIRON = (-15620.0, -24930.0)             # the copied Icecrown gate (Sapphiron)
ICECROWN_DOOR_SRC = (-5545.0, 24017.0)
SAPPHIRON_GATE_SRC = (-2752.0, 18944.0)
DOOR_KEEP = {22169, 22168, 34759, 34760, 31085, 34748, 34802, 34801, 34753, 34762}  # the door's doodads (copied)
NEZAR = (-19440.0, -25700.0)                      # Queen Nezar'Azret by the Spider Throne

DEEPHOLM = v12.DEEPHOLM
DU, DV = v12.DU, v12.DV
D, dpath, ddisc, dbox = v12.D, v12.dpath, v12.ddisc, v12.dbox
PASS_X = v12.PASS_X
# the snake's spots (world) -- the code uses the same numbers (TwilightStart, DeepholmEvent, VoidDungeons, CPs)
FORGE = D(4000, 950)              # Deathwing in the Stonecore's forge alcove
RITUAL = D(3350, 1900)            # the ritual circle, ON the way out of the base
CORE = D(1300, 2100)              # the Deepholm Core (the start CP) in the base
GATE = D(780, 11650)              # the gate in the exit chamber (arrival 256 south)
RIFT_CIRCLE = D(780, 11250)       # the Ritual of the Rift: a hero stands here 30 s (quest)
CPS = {"Therazane's Throne": D(3150, 6400), "Masters' Gate": D(1490, 7900), "Lorthuna's Gate": D(780, 10250)}
BASE = (DU + 300, DV + 300, DU + 2450, DV + 2550)


def inside(r, x, y):
    return r[0] <= x < r[2] and r[1] <= y < r[3]


def cell_of(t, x, y):
    return t.C[int((y - MINY) // CELL) * t.PW + int((x - MINX) // CELL)]


def le(c):
    return struct.unpack("<I", c.encode("latin1"))[0]


def code(v):
    return struct.pack("<I", v).decode("latin1")


# ------------------------------------------------------------------ helpers
def cave_rim(t, rect, keep=lambda x, y: False, level=None, tex=("Nrck", "Qrck"), n=Noise(77, 300)):
    """floor corners that touch the void (within one tile) become a rock wall: the uniform level given (or one above
    the highest neighbour), the void stays void"""
    hits = []
    for i, j in t.corners(rect):
        c = t.corner(i, j)
        if c["IsBoundary"] or c["IsRamp"]:
            continue
        x, y = t.cxy(i, j)
        if keep(x, y):
            continue
        if any(t.corner(i + a, j + b)["IsBoundary"] for a in (-1, 0, 1) for b in (-1, 0, 1)):
            hits.append((i, j))
    for i, j in hits:
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        lv = level if level is not None else min(6, max(t.corner(i + a, j + b)["CliffLevel"] for a in (-1, 0, 1)
                                                        for b in (-1, 0, 1) if not t.corner(i + a, j + b)["IsBoundary"]) + 1)
        if c["CliffLevel"] >= lv and c["Height"] > 0.8:
            continue
        t.set_floor(i, j, 0.9 + 0.25 * n(x, y), tex[0] if n(x * 1.7, y * 1.7) > -0.1 else tex[1], level=lv,
                    cliff_tex="CNdi")
    return len(hits)


def copy_doodads(t, dd, fname, src_centre, dst_centre, pick, dz_extra=0.0):
    """copies the picked doodads (same rotation / scale / variation), keeping their height above the ground"""
    out = 0
    d = os.path.join(MAP, "Doodads")
    for f in sorted(os.listdir(d)):
        for o in load(os.path.join(d, f)):
            if not pick(o):
                continue
            q = o["Position"]
            sx, sy = q["X"], q["Y"]
            x, y = dst_centre[0] + sx - src_centre[0], dst_centre[1] + sy - src_centre[1]
            above = q["Z"] - t.ground_z(sx, sy)
            dd.add(fname, code(o["TypeId"]), x, y, scale=o["Scale"]["X"], rot=o["Rotation"],
                   variation=o["Variation"], z=t.ground_z(x, y) + max(0.0, above) + dz_extra)
            out += 1
    return out


def drop_doodads(rect, keep=lambda o: False, files=None):
    n = 0
    d = os.path.join(MAP, "Doodads")
    for f in sorted(os.listdir(d)):
        if files is not None and f not in files:
            continue
        items = load(os.path.join(d, f))
        out = [o for o in items if not inside(rect, o["Position"]["X"], o["Position"]["Y"]) or keep(o)]
        if len(out) != len(items):
            n += len(items) - len(out)
            save(os.path.join(d, f), out)
    return n


def recompute_cells(t, rect, pred=lambda x, y: True, plateau_level=9):
    for cy in range((rect[1] - MINY) // CELL, (rect[3] - MINY) // CELL):
        for cx in range((rect[0] - MINX) // CELL, (rect[2] - MINX) // CELL):
            x, y = MINX + cx * CELL + 16, MINY + cy * CELL + 16
            if not pred(x, y):
                continue
            k = cy * t.PW + cx
            v = t.cell_value(cx, cy)
            if v == 64:
                lv = [t.corner(cx // 4 + a, cy // 4 + b)["CliffLevel"] for a in (0, 1) for b in (0, 1)]
                if min(lv) >= plateau_level:
                    v = 202
                elif k in t.baked:
                    v = t.baked[k]
            t.C[k] = v
            t.sm["Cells"][k] = 0


# ------------------------------------------------------------------ 2. Azjol-Nerub's gate hall
def azjol_gate_hall(t, dd):
    n1 = Noise(91, 260)
    # the floor level / height beside the arch (west of it, inside the hall)
    ai, aj = (-17500 - MINX) // TILE, (-29600 - MINY) // TILE
    lv, h = t.corner(ai, aj)["CliffLevel"], t.corner(ai, aj)["Height"]
    corridor = path([(-17650, -29600), (-15920, -29600), (-15920, -26000)], 640)
    hall = box((HALL[0] + HALL[2]) / 2, (HALL[1] + HALL[3]) / 2, (HALL[2] - HALL[0]) / 2, (HALL[3] - HALL[1]) / 2, 250)
    shape = union(corridor, hall)
    rect = (-17664, -30080, AZJOL_NEW[2], AZJOL_NEW[3])
    for i, j in t.corners(rect):
        x, y = t.cxy(i, j)
        d = shape(x, y) + 50 * n1(x, y)
        e = min(x - AZJOL_NEW[0], AZJOL_NEW[2] - x, y - AZJOL_NEW[1], AZJOL_NEW[3] - y)
        if e <= 0:
            continue
        c = t.corner(i, j)
        if d < 0:
            t.set_floor(i, j, h + 0.05 * n1(x * 1.3, y * 1.3), "Idki" if n1(x, y) > -0.2 else "Isnw", level=lv,
                        cliff_tex="CNdi")
        elif d < 420 and (c["IsBoundary"] or x > AZJOL[2] - 300):
            t.set_floor(i, j, 0.9 + 0.3 * n1(x, y), "Nrck" if n1(x * 1.7, y * 1.7) > -0.1 else "Isnw", level=lv + 1,
                        cliff_tex="CNdi")
    # the doors: copies of the two Northrend doors on the hall's north wall
    n = copy_doodads(t, dd, "Dungeon_AzjolNerub_0813.json", ICECROWN_DOOR_SRC, DOOR_ICECROWN,
                     lambda o: o["CreationNumber"] in DOOR_KEEP)
    n += copy_doodads(t, dd, "Dungeon_AzjolNerub_0813.json", SAPPHIRON_GATE_SRC, DOOR_SAPPHIRON,
                      lambda o: code(o["TypeId"]) == "ITtg" and abs(o["Position"]["X"] - SAPPHIRON_GATE_SRC[0]) < 64
                      and abs(o["Position"]["Y"] - SAPPHIRON_GATE_SRC[1]) < 64)
    return lv, n


def azjol_rim(t):
    """0.81.2's rim was one level above each spot (steps everywhere): now one uniform level -- that of Azjol-Nerub's
    own rock (3) + 1"""
    top = 3
    gate = path([v12.TUNNEL_END, (AZJOL[0] + 300, v12.TUNNEL_END[1])], 700)
    x0, y0, x1, y1 = AZJOL_NEW
    for i, j in t.corners(AZJOL_NEW):
        x, y = t.cxy(i, j)
        e = min(x - x0, x1 - x, y - y0, y1 - y)
        if gate(x, y) < 0 or e > TILE:
            continue
        if e <= 0:
            if not t.corner(i, j)["IsBoundary"]:
                t.set_void(i, j)
        else:
            t.set_floor(i, j, 1.0, "Nrck" if (i * 7 + j * 3) % 5 else "Isnw", level=min(top + 1, 6), cliff_tex="CNdi")
    return top


def move_nezar():
    d = os.path.join(MAP, "Units")
    for f in sorted(os.listdir(d)):
        items = load(os.path.join(d, f))
        for u in items:
            if code(u["TypeId"]) == "n074":
                u["Position"]["X"], u["Position"]["Y"] = NEZAR
                u["Rotation"] = 4.71
                save(os.path.join(d, f), items)
                return f
    return None


# ------------------------------------------------------------------ 3. Deepholm, the snake
LANES = [
    ([(2350, 1400), (3350, 1900), (4000, 2500)], 760),    # base gate -> the ritual circle -> lane 1 (the Stonecore)
    ([(3350, 1900), (3950, 1050)], 660),                  # the ritual circle -> the forge alcove (Deathwing, the passage)
    ([(4000, 2300), (4000, 11350)], 720),                 # lane 1, north (east)
    ([(4000, 11350), (2300, 11350)], 720),                # the top corner
    ([(2300, 11350), (2300, 3450)], 720),                 # lane 2, south (middle)
    ([(2300, 3450), (700, 3450)], 720),                   # the bottom corner
    ([(700, 3450), (700, 10250)], 720),                   # lane 3, north (west)
    ([(700, 10250), (780, 11450)], 680),                  # -> the exit chamber
]
ROOMS = {
    "base": lambda: dbox(300, 300, 2450, 2550, 400),
    "forge": lambda: ddisc(4000, 950, 520),
    "temple": lambda: ddisc(2300, 7400, 640),
    "chasm": lambda: ddisc(4050, 6900, 480),
    "depths": lambda: ddisc(720, 6300, 470),
    "lorthuna": lambda: ddisc(780, 10250, 500),
    "exit": lambda: ddisc(780, 11450, 520),
}
HILLS = {   # the ridges' plateaus (A: u 1040 .. 1940, B: u 2660 .. 3640)
    "crimson": (1040, 3830, 1940, 5600),       # ridge A south: reached from lane 2, overlooks lane 3
    "masters": (1040, 6000, 1940, 9900),       # ridge A: Masters' Gate (CP)
    "therazane": (2660, 4300, 3640, 8400),     # ridge B: Therazane's Throne (CP), reached from lane 1, overlooks lane 2
    "rise": (2660, 8800, 3640, 10950),         # ridge B north
}
RAMPS = [   # (name, u0 of the low side's first corner, v0 across, axis, direction, width)
    ("lane 2 -> Crimson Expanse", 2048, 4608, "x", -1, 6),
    ("lane 2 -> Masters' Gate", 2048, 7552, "x", -1, 6),
    ("lane 1 -> Therazane's Throne", 3840, 6144, "x", -1, 6),
    ("lane 1 -> Deathwing's Rise", 3840, 9600, "x", -1, 6),
]


def deepholm(t, dd):
    r = random.Random(23)
    n1, n2 = Noise(35, 300), Noise(36, 900)
    rooms = {k: f() for k, f in ROOMS.items()}
    floor = union(*rooms.values(), *[dpath(p, w) for p, w in LANES])
    hills = {k: dbox(*b, 160) for k, b in HILLS.items()}
    ramp_centres = [v12.ramp_centre(*rp[1:]) for rp in RAMPS]
    calm = ramp_centres + [FORGE, RITUAL, CORE, GATE, RIFT_CIRCLE] + list(CPS.values())

    def noise(x, y):
        q = min(math.hypot(x - a, y - b) for a, b in calm)
        k = 0.0 if q < 450 else min(1.0, (q - 450) / 300)
        return k * (0.7 * n1(x, y) + 0.3 * n2(x, y))

    passage = dpath([(4000, 950), (4352, 450), (4352, 0)], 600)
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
        fl = floor(x, y) + 55 * noise(x, y)
        if fl < 0 or ps < 0:
            tex = "Odtr" if n1(x * 1.4, y * 1.4) > -0.35 else "Olgb"
            if rooms["base"](x, y) < 0:
                tex = "Odtr" if n1(x, y) > -0.2 else "Bdrh"
            elif rooms["forge"](x, y) < 0 or math.hypot(x - RITUAL[0], y - RITUAL[1]) < 520:
                tex = "Fdrg" if n1(x * 2, y * 2) > -0.3 else "Bdrg"
            elif rooms["temple"](x, y) < 0:
                tex = "Olgb" if n1(x, y) > -0.1 else "Odtr"
            t.set_floor(i, j, 0.55 + 0.1 * n1(x, y), tex, cliff_tex="CNdi")
            continue
        hill = next((k for k, s in hills.items() if s(x, y) < 0), None)
        if hill and edge > 256:
            tex = {"crimson": "Fdrg", "masters": "Vgrt", "therazane": "Olgb", "rise": "Qrck"}[hill]
            if n1(x, y) < -0.3:
                tex = "Olgb" if hill != "therazane" else "Qrck"
            t.set_floor(i, j, 0.55 + 0.1 * n1(x, y), tex, level=3, cliff_tex="CNdi")
            continue
        rise = min(edge / 256.0, 1.0)
        t.set_floor(i, j, 0.6 + 0.5 * rise + 0.3 * n1(x * 1.7, y * 1.7), "Qrck" if n2(x, y) > -0.2 else "Nrck",
                    level=4, cliff_tex="CNdi")
    for name, u0, v0, axis, direction, width in RAMPS:
        v12.stamp_ramp(t, u0, v0, axis, direction, width)
    # the passage below Deepholm's wall down to Ny'alotha (0.81.2's entrance at its end)
    ny_h = t.corner((-23968 - MINX) // TILE, (-5120 - MINY) // TILE)["Height"]
    low = union(path([(PASS_X, -1920), (PASS_X, -3584), (-24000, -4480), (-23968, -5150)], 640),
                disc(-24000, -4560, 400))
    lrect = (-24960, -5376, -23424, -1920)
    for i, j in t.corners(lrect):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        d = low(x, y)
        if d < 0:
            t.set_floor(i, j, 0.55 + (ny_h - 0.55) * min(1.0, max(0.0, (-2600 - y) / 2200)), "Odtr", cliff_tex="CNdi")
        elif d < 260 and c["IsBoundary"]:
            t.set_floor(i, j, 0.9 + 0.3 * n1(x, y), "Nrck", level=3, cliff_tex="CNdi")
    for k in (-384, -256, -128, 0, 128, 256, 384):
        dd.add("Dungeon_Deepholm.json", "LTrc", v12.NY_SEAL[0] + k, v12.NY_SEAL[1], scale=1.2, rot=0.0)
    for x in (-24000 - 360, -24000 + 360):
        dd.add("Dungeon_Deepholm.json", "D05D", x, -4300, scale=1.6, rot=5.5)
    # decoration: crystals by the walls, mushrooms, rubble; the lanes' middles, the base's building ground and the key
    # spots stay clear
    keep = calm + [(GATE[0], GATE[1] - 256)]
    base_inner = box((BASE[0] + BASE[2]) / 2, (BASE[1] + BASE[3]) / 2, (BASE[2] - BASE[0]) / 2 - 380,
                     (BASE[3] - BASE[1]) / 2 - 380)
    pts = 0
    for i, j in t.corners((x0 + 256, y0 + 256, x1 - 256, y1 - 256)):
        x, y = t.cxy(i, j)
        cs = [t.corner(i + a, j + b) for a in (-1, 0, 1) for b in (-1, 0, 1)]
        if any(c["IsBoundary"] or c["IsRamp"] for c in cs) or len({c["CliffLevel"] for c in cs}) != 1:
            continue
        lv = cs[4]["CliffLevel"]
        if lv == 4 or base_inner(x, y) < 0 or any(math.hypot(x - a, y - b) < 480 for a, b in keep):
            continue
        near_wall = any(t.corner(i + a, j + b)["IsBoundary"] or t.corner(i + a, j + b)["CliffLevel"] != lv
                        for a in (-2, 0, 2) for b in (-2, 0, 2))
        if lv == 2 and not near_wall:
            continue
        q = r.random()
        if near_wall and q < 0.10:
            typ = r.choice(["DZc1", "DZc1", "DZc1", "IRcy", "IRcy", "D037"])
            dd.add("Dungeon_Deepholm.json", typ, x, y, scale=r.uniform(0.8, 1.25),
                   variation=1 + r.randrange(9) if typ != "IRcy" else r.randrange(10))
            t.bake(x, y, 4, 4)
        elif lv == 3 and q < 0.06:
            dd.add("Dungeon_Deepholm.json", "DZc1", x, y, scale=r.uniform(0.9, 1.4), variation=1 + r.randrange(9))
            t.bake(x, y, 4, 4)
        elif q < 0.15:
            dd.add("Dungeon_Deepholm.json", r.choice(["ZPms", "APms"]), x, y, scale=r.uniform(0.8, 1.2),
                   variation=r.randrange(3))
        elif near_wall and q < 0.19:
            dd.add("Dungeon_Deepholm.json", r.choice(["GRst", "GRrk"]), x, y, scale=r.uniform(0.8, 1.2),
                   variation=r.randrange(4))
            t.bake(x, y, 4, 4)
        else:
            continue
        pts += 1
    # the forge: lava-red floor, fire, an anvil ring of crystals round the ritual circle
    for k in range(8):
        a = k * math.pi / 4
        x, y = RITUAL[0] + 470 * math.cos(a), RITUAL[1] + 470 * math.sin(a)
        dd.add("Dungeon_Deepholm.json", "DZc1", x, y, scale=1.3, variation=1 + k % 9)
        t.bake(x, y, 4, 4)
    for k in range(6):
        a = k * math.pi / 3
        x, y = D(2300 + 230 * math.cos(a), 7400 + 230 * math.sin(a))  # the Temple of Earth's floating stones
        dd.add("Dungeon_Deepholm.json", "OZfc", x, y, scale=1.0, z=t.ground_z(x, y) + 420)
    lanes = union(*[dpath(p, w) for p, w in LANES])
    big = union(*rooms.values())
    t.mark_unbuildable(lambda x, y: lanes(x, y) < 0 and big(x, y) > 0, DEEPHOLM)
    t.repath(DEEPHOLM, plateau_level=4)
    for _ in range(2):
        pockets = v12.unreachable_tiles(t, DEEPHOLM, D(1300, 1400))
        for i, j in pockets:
            for a in (0, 1):
                for b in (0, 1):
                    c = t.corner(i + a, j + b)
                    if not c["IsBoundary"] and not c["IsRamp"]:
                        c["CliffLevel"] = 4
                        c["Texture"] = t.tex["Qrck"]
        if not pockets:
            break
        t.repath(DEEPHOLM, plateau_level=4)
    recompute_cells(t, (lrect[0], lrect[1], lrect[2], DEEPHOLM[1]), lambda x, y: low(x, y) < 300)
    t.changed = set()
    return pts


# ------------------------------------------------------------------ 4. the Nerubian Tunnels
L_COLUMN = (-28672, -22784, -26112, -13440)
L_CORNER = (-28672, -32000, -24576, -22784)
AQ_MOUTH = (-24560, -18420, -23900, -17440)


def in_l(x, y):
    return inside(L_COLUMN, x, y) or inside(L_CORNER, x, y)


def tunnel_distance(t):
    """walking distance (cells) from the tunnels' entry hall, over the floor"""
    start = (int((-26700 - MINX) // CELL), int((-17900 - MINY) // CELL))
    dist = {start: 0}
    q = deque([start])
    while q:
        a, b = q.popleft()
        for da, db in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (a + da, b + db)
            x, y = MINX + n[0] * CELL, MINY + n[1] * CELL
            if n in dist or not (in_l(x, y) or inside((-25400, -31800, -22600, -30700), x, y)):
                continue
            if t.C[n[1] * t.PW + n[0]] & 0x02:
                continue
            dist[n] = dist[(a, b)] + 1
            q.append(n)
    return dist


def tunnels(t, dd):
    r = random.Random(43)
    n1 = Noise(53, 300)
    # the mouth: Ahn'Qiraj's decoration in front of the rocks goes (the rocks are the only barrier)
    mouth = drop_doodads(AQ_MOUTH, keep=lambda o: code(o["TypeId"]) == "LTrc")
    dist = tunnel_distance(t)
    top = max(dist.values())
    walls = cave_rim(t, (-28672, -32000, -24576, -13440),
                     keep=lambda x, y: (x > -24900 and -18500 < y < -17300) or
                     (x > -25600 and -31700 < y < -30800))
    v11.repath_changed(t, plateau_level=3)

    def frac(x, y):
        k = (int((y - MINY) // CELL), int((x - MINX) // CELL))
        best = None
        for dy in (0, -2, 2, -5, 5, -9, 9):
            for dx in (0, -2, 2, -5, 5, -9, 9):
                v = dist.get((k[1] + dx, k[0] + dy))
                if v is not None:
                    best = v if best is None else min(best, v)
            if best is not None:
                break
        return None if best is None else best / top

    for i, j in t.corners((-28672, -32000, -24576, -13440)):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        if c["IsBoundary"] or not in_l(x, y):
            continue
        f = frac(x, y)
        if f is None:
            f = 0.5
        f = min(1.0, max(0.0, f + 0.08 * n1(x, y)))
        rock = c["CliffLevel"] >= 3
        if rock:
            tex = "Arck" if f < 0.25 else ("Nrck" if f < 0.75 or n1(x, y) > 0.2 else "Isnw")
        elif f < 0.2:
            tex = "Zsan" if n1(x * 1.5, y * 1.5) > -0.3 else "Bdrh"
        elif f < 0.35:
            tex = "Zsan" if n1(x * 1.5, y * 1.5) > 0.2 else "Ndrt"
        elif f < 0.7:
            tex = "Ndrt" if n1(x * 1.5, y * 1.5) > -0.3 else "Bdrg"
        elif f < 0.85:
            tex = "Ndrt" if n1(x * 1.5, y * 1.5) > 0.1 else "Idki"
        else:
            tex = "Idki" if n1(x * 1.5, y * 1.5) > -0.2 else "Isnw"
        c["Texture"] = t.tex[tex]
    # decoration by distance: a Silithid hive at the mouth, Nerubian ruins in the middle, frost at the end; dust
    deco = 0
    for (a, b), v in dist.items():
        if r.random() > 0.004:
            continue
        x, y = MINX + a * CELL + 16, MINY + b * CELL + 16
        f = v / top
        near_wall = any(t.C[(b + db) * t.PW + a + da] & 0x02 for da in (-5, 0, 5) for db in (-5, 0, 5))
        if f < 0.25:
            typ = r.choice(["B01C", "D05F", "D05G"]) if near_wall else "D05G"
        elif f < 0.75:
            typ = r.choice(["NRwr", "LOwb", "B01C"]) if near_wall else r.choice(["LOwb", "ZZcd"])
        else:
            typ = r.choice(["IRcy", "LOwb", "NRwr"]) if near_wall else "ZZcd"
        if not near_wall and typ not in ("ZZcd", "LOwb", "D05G"):
            continue
        dd.add("Dungeon_NerubianTunnels_0813.json", typ, x, y, scale=r.uniform(0.8, 1.2),
               variation=0 if typ in ("B01C", "ZZcd") else r.randrange(3))
        if typ in ("B01C", "D05F", "NRwr", "IRcy"):
            t.bake(x, y, 6, 6)
        deco += 1
    # the north hall's rubble (a collapsed roof), dust everywhere in the halls
    for k in range(14):
        a = r.uniform(0, 2 * math.pi)
        x, y = -27380 + r.uniform(250, 480) * math.cos(a), -13950 + r.uniform(250, 420) * math.sin(a)
        if not cell_of(t, x, y) & 0x02:
            dd.add("Dungeon_NerubianTunnels_0813.json", r.choice(["BRrk", "GRst"]), x, y, scale=r.uniform(0.9, 1.4),
                   variation=r.randrange(4))
            t.bake(x, y, 4, 4)
    # boulders along the north wall (0.81.3: the open north end has a rim now)
    for k in range(9):
        x = -28420 + k * 250 + r.uniform(-60, 60)
        y = -13600 + r.uniform(-40, 40)
        if t.corner((int(x) - MINX) // TILE, (int(y) - MINY) // TILE)["CliffLevel"] >= 3:
            dd.add("Dungeon_NerubianTunnels_0813.json", "ARrk", x, y, scale=r.uniform(1.1, 1.7), variation=r.randrange(10))
    for x, y in [(-26700, -17900), (-27380, -13950), (-28050, -18600), (-26700, -21100), (-27050, -25500),
                 (-26200, -27800), v12.TUNNEL_END]:
        dd.add("Dungeon_NerubianTunnels_0813.json", "ZZcd", x + 120, y - 90, scale=1.5)
    return mouth, walls, deco


# ------------------------------------------------------------------ 5. Timbermaw Hold: walls and the lodge's clearing
TIMBERMAW = (-23808, 13056, -21760, 14976)
TIMBERMAW_GATE = (-22116.0, 14260.0)               # VoidDungeons: the inner gate
TIMBERMAW_SHRINE = (-22916.0, 13860.0)             # FurbolgFallback.ShrineX / Y
TIMBERMAW_CP = (-22316.0, 13560.0)
TIMBERMAW_LODGE = (-22804.0, 14366.0)              # the Totem Lodge of Ursoc inside (FurbolgFallback.LodgeInsideX / Y)
TIMBERMAW_SPAWN = (-22788.0, 13412.0)              # where the turn's furbolgs gather (below the shrine)


def timbermaw(t, dd):
    """a rock rim where the den met the void, a ring of felwood / ashenvale trees inside it (the furbolgs' wisps cut
    them), clearings for the gate, the shrine, the CP, the lodge and the spawn"""
    r = random.Random(57)
    rim = cave_rim(t, TIMBERMAW, level=3, tex=("Arck", "Nrck"))
    clear = [(TIMBERMAW_GATE, 380), (TIMBERMAW_SHRINE, 430), (TIMBERMAW_CP, 470), (TIMBERMAW_LODGE, 330),
             (TIMBERMAW_SPAWN, 330)]

    def floor(x, y):
        i, j = (int(x) - MINX) // TILE, (int(y) - MINY) // TILE
        return t.walkable(x, y) and all(not t.corner(i + a, j + b)["IsBoundary"]
                                        and t.corner(i + a, j + b)["CliffLevel"] == 2 for a in (0, 1) for b in (0, 1))

    def wall_dist(x, y):
        best = 9999
        for a in range(-4, 5):
            for b in range(-4, 5):
                c = t.corner((int(x) - MINX) // TILE + a, (int(y) - MINY) // TILE + b)
                if c["IsBoundary"] or c["CliffLevel"] >= 3:
                    best = min(best, math.hypot(a, b) * TILE)
        return best

    trees = 0
    x0, y0, x1, y1 = TIMBERMAW
    for y in range(y0 + 64, y1, 112):
        for x in range(x0 + 64, x1, 112):
            px, py = x + r.uniform(-30, 30), y + r.uniform(-30, 30)
            if not floor(px, py) or any(math.hypot(px - cx, py - cy) < rad for (cx, cy), rad in clear):
                continue
            wd = wall_dist(px, py)
            if wd > 330 or wd < 100:
                continue
            dd.add("Dungeon_Timbermaw_0813.json", r.choice(["CTtr", "ATtr", "CTtr"]), px, py,
                   scale=r.uniform(0.9, 1.15), variation=r.randrange(5))
            trees += 1
    # a few boulders on the rim, two lanterns at the lodge
    for k in range(10):
        a = r.uniform(0, 2 * math.pi)
        x, y = (x0 + x1) / 2 + 1010 * math.cos(a), (y0 + y1) / 2 + 960 * math.sin(a)
        if t.corner((int(x) - MINX) // TILE, (int(y) - MINY) // TILE)["CliffLevel"] >= 3:
            dd.add("Dungeon_Timbermaw_0813.json", "ARrk", x, y, scale=r.uniform(1.0, 1.6), variation=r.randrange(10))
    for dx in (-220, 220):
        dd.add("Dungeon_Timbermaw_0813.json", "D02M", TIMBERMAW_LODGE[0] + dx, TIMBERMAW_LODGE[1] - 230, scale=1.0)
    return rim, trees


# ------------------------------------------------------------------ 6. the Exodar: void instead of water, a landing deck
EXODAR = (-28672, 11648, -25472, 14976)
EXODAR_VOID = (-28672, 14464, -26240, 14976)       # the water strip north of the hull (and its shore)
EXODAR_DECK = (-26240, 13696, -25472, 14976)       # around the airlock (-25718, 14029): the trees become a deck
PLANTS = {"D015", "D06X", "D06M", "CPbs", "APbs", "APct", "D005", "D00D"}


def exodar(t, dd):
    r = random.Random(61)
    n1 = Noise(67, 200)
    gone = drop_doodads(EXODAR_VOID, files={"Dungeon_Exodar.json"})
    gone += drop_doodads(EXODAR_DECK, keep=lambda o: code(o["TypeId"]) not in PLANTS, files={"Dungeon_Exodar.json"})
    void = 0
    for i, j in t.corners(EXODAR_VOID):
        x, y = t.cxy(i, j)
        if EXODAR[0] < x < EXODAR[2] and y < EXODAR[3] + 1:
            t.set_void(i, j)
            void += 1
    deck = 0
    for i, j in t.corners(EXODAR_DECK):
        c = t.corner(i, j)
        if c["IsBoundary"] or c["CliffLevel"] != 2:
            continue
        x, y = t.cxy(i, j)
        t.set_floor(i, j, 0.9, "Ysqd" if n1(x, y) > -0.35 else "Gsqd", level=2, cliff_tex="CNdi")
        deck += 1
    # lanterns along the deck's open edge, two crystals by the airlock
    x0, y0, x1, y1 = EXODAR_DECK
    for i, j in t.corners(EXODAR_DECK):
        c = t.corner(i, j)
        if c["IsBoundary"] or (i + j) % 3:
            continue
        if any(t.corner(i + a, j + b)["IsBoundary"] for a in (-1, 0, 1) for b in (-1, 0, 1)):
            x, y = t.cxy(i, j)
            dd.add("Dungeon_Exodar_0813.json", "D02M", x, y, scale=0.9)
    for dx, dy in ((-200, 230), (200, 230)):
        dd.add("Dungeon_Exodar_0813.json", "IRcy", -25718 + dx, 14029 + dy, scale=0.8, variation=r.randrange(9))
    return gone, void, deck


def drop_silithid_building():
    """WL's Silithid building below Deepholm (it stood in the sea; the 0.81.1 passage ran into it)"""
    return drop_doodads((-24260, -2800, -23560, -1880), keep=lambda o: code(o["TypeId"]) == "LTrc",
                        files=None)


# ------------------------------------------------------------------ landmass grid
def geography(t):
    src = open(GEO_CS, encoding="utf-8").read()
    m = re.search(r'Grid =\s*"([^"]*)"', src)
    g = list(m.group(1))
    gw = 416
    name, (x0, y0, x1, y1), dx, dy = UNDERCITY_MOVE
    old = g[:]
    for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
        for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
            g[j * gw + i] = '.'
    for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
        for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
            if old[j * gw + i] != '.':
                g[j * gw + i + dx // TILE] = old[j * gw + i]

    def walk_tile(i, j):
        return sum(1 for cy in range(j * 4, j * 4 + 4) for cx in range(i * 4, i * 4 + 4)
                   if not t.C[cy * t.PW + cx] & 0x02) >= 8

    for rect in (EXODAR, TIMBERMAW):   # new void / rim: no landmass there
        a, b, c2, d = rect
        for j in range((b - MINY) // TILE, (d - MINY) // TILE):
            for i in range((a - MINX) // TILE, (c2 - MINX) // TILE):
                if not walk_tile(i, j):
                    g[j * gw + i] = '.'
    for rect, letter in ((DEEPHOLM, 'Y'), (AZJOL_NEW, 'Z'), ((-28672, -32000, -24576, -13440), 'Z')):
        a, b, c2, d = rect
        for j in range((b - MINY) // TILE, (d - MINY) // TILE):
            for i in range((a - MINX) // TILE, (c2 - MINX) // TILE):
                k = j * gw + i
                if g[k] == letter and not walk_tile(i, j):
                    g[k] = '.'
                elif g[k] == '.' and walk_tile(i, j):
                    g[k] = letter
    src = src[:m.start(1)] + "".join(g) + src[m.end(1):]
    open(GEO_CS, "w", encoding="utf-8").write(src)


def main():
    if os.path.exists(MARK):
        print("void_layout_0813: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    # 1. the Undercity 1536 east (the 0.81.2 machinery)
    v12.MOVES = [UNDERCITY_MOVE]
    t = Terrain()
    t.changed = set()
    v12.move_dungeons(t)
    t.changed = set()
    t.save()
    moved = v12.move_objects()
    regs = v12.move_regions()
    t = Terrain()
    t.changed = set()
    dd = Doodads(t)
    nezar = move_nezar()
    # 2. Azjol-Nerub
    lv, door = azjol_gate_hall(t, dd)
    top = azjol_rim(t)
    v11.repath_changed(t, plateau_level=top + 1)
    # 3. Deepholm (its old doodads go: rebuilt)
    p = os.path.join(MAP, "Doodads", "Dungeon_Deepholm.json")
    if os.path.exists(p):
        os.remove(p)
    sil = drop_silithid_building()
    deco = deepholm(t, dd)
    # 4. the tunnels
    mouth, walls, tdeco = tunnels(t, dd)
    t.repath(AQ_MOUTH, plateau_level=9)
    # 5. Timbermaw Hold, 6. the Exodar
    t.changed = set()
    trim, trees = timbermaw(t, dd)
    v11.repath_changed(t, plateau_level=3)   # only the rim: the den's pond keeps its water cells
    egone, evoid, edeck = exodar(t, dd)
    v11.repath_changed(t, plateau_level=9)
    t.save()
    dd.save()
    save(MARK, [])
    t = Terrain()
    geography(t)
    print("void_layout_0813: Undercity objects moved %d, regions %s; Nezar'Azret in %s" % (moved, ", ".join(regs), nezar))
    print("  Azjol-Nerub: gate hall at level %d, %d door doodads copied, rim level %d" % (lv, door, top + 1))
    print("  Deepholm: decoration %d; the Silithid building: %d doodads" % (deco, sil))
    print("  tunnels: mouth %d doodads gone, rim corners %d, decoration %d" % (mouth, walls, tdeco))
    print("  Timbermaw: rim corners %d, trees %d; the Exodar: %d doodads gone, %d void corners, %d deck corners"
          % (trim, trees, egone, evoid, edeck))
    print("  new doodads: " + ", ".join("%s %d" % (f, len(v)) for f, v in dd.files.items()))
    return 0


if __name__ == "__main__":
    sys.exit(main())
