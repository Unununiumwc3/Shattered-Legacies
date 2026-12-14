"""0.81.0 (maintainer): the terrain round -- one-shot, moves / sculpts the map data once.

  python3 tools/shattered-legacies/terrain/terrain_081.py           do it (refuses when already done)
  python3 tools/shattered-legacies/terrain/terrain_081.py --check   report only

Terrain only: no portals, no route nodes, no new units (the units that already stood in Deepholm move with it).

1. AZJOL-NERUB (the Nerubian empire, void south of Skywall). The lower halls are the 24p map's Azjol-Nerub
   (copy_area.py, offset -128, -512, the teleporter circle doodad D00F left out). New above them, built here, its
   layout inspired by "Azeroth Reinvented 2.0" (shape only, none of its assets): the walled Upper City (a square
   plaza, three gates, Anub'arak's dais in the middle), the Brood Warrens west (mushroom trees, webbed rocks) and the
   Frozen Web Caverns east (crystals, a frozen pool), three ways down into the lower halls. Spots for exits later:
   NW of the Brood Warrens (Dragonblight), NE of the Web Caverns (Icecrown), the 24p "North Exit" (Storm Peaks).
2. DEEPHOLM moves into the free void west of Kalimdor (it was a plain box north of the Deadmines, 10.7 M walkable) and
   becomes a labyrinth (about 2.2x): the Stonecore in the south (Deathwing's forge and the ritual circle, the Deepholm
   Core with its guards), two ways north (Therazane's Throne east, the Crumbling Depths west), the Temple of Earth
   around the shattered World Pillar in the middle, two ways on (the Crimson Expanse west, the North Hall east) to the
   exit chamber in the far north -- the gate stands there (VoidDungeons.cs). Corridors are unbuildable, chambers are
   not. The old place becomes void (copy_area.py --clear) after its units moved.
3. SCARLET HARBOUR: a crescent island off Northrend's west coast (the sea grows into the void there): a ring of
   snowy hills around a grass basin, one opening to the east, a shallow ford from it to Northrend at the Crimson
   Cathedral's height (y about 21800).
4. THE FOREST LINE (Kalimdor, south of Astranaar / the Fountain of Blood): invulnerable Ashenvale trees
   (ShatteredLegacies/Terrain/ForestLine.cs) from the Stonetalon foothills to the Orgrimmar road -- the night elves
   meet the Horde in the east corridor (Ashenvale <-> Orgrimmar) and the west corridor (Stonetalon / Desolace).
   Trees stand in the river fords inside the line too. All of it dies with ForestLine.Clear() (not called yet: the
   event that cuts the forest is open).
Then: gen_routes.py (the bot's graph: the forest is a wall for it), AiGeography.cs's landmass grid is patched here.
"""
import json
import math
import os
import random
import struct
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
COPY = os.path.join(ROOT, "tools", "shattered-legacies", "terrain", "copy_area.py")
GEO_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Ai", "AiGeography.cs")
MINX, MINY, TILE, CELL = -28672, -32256, 128, 32
MARK = os.path.join(MAP, "Doodads", "Dungeon_Deepholm.json")  # exists once done

# --- Deepholm: old box, new place
OLD_DEEPHOLM = (-28416, -20608, -25472, -16384)
DEEPHOLM = (-28416, -2048, -24192, 7552)
FORGE = (-26304.0, -320.0)      # DeepholmEvent.ForgeX/Y (ritual circle 300 south of it)
CORE = (-26304.0, -1344.0)      # nZvg Deepholm Core
GATE = (-26304.0, 6912.0)       # VoidDungeons: gate, arrival 256 south
OLD_FORGE, OLD_CORE = (-26944.0, -16960.0), (-26944.0, -18432.0)


def load(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def save(path, data):
    # the exact layout of the map-data files (round trip checked, no trailing newline): indent 2 -- except the files
    # that are kept on one line (Environment.json, PathingMap.json: 0.81.0, keep the layout a file already has)
    if os.path.basename(path) == "PathingMap.json" and isinstance(data, dict) and "Cells" in data:
        # 0.83.2: flyers follow the ground -- every unwalkable cell is unflyable (unflyable.py; the void stays 206)
        here = os.path.dirname(os.path.abspath(__file__))
        if here not in sys.path:
            sys.path.insert(0, here)
        from unflyable import apply_cells
        apply_cells(data["Cells"], data["Width"])
    one_line = False
    if os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            one_line = f.read(2) not in ("{\n", "[\n", "[]")
    with open(path, "w", encoding="utf-8") as f:
        f.write(json.dumps(data, ensure_ascii=False) if one_line else json.dumps(data, indent=2, ensure_ascii=False))


def fourcc(s):
    return struct.unpack("<I", s.encode("latin1"))[0]


def code(v):
    return struct.pack("<I", v).decode("latin1")


# ground texture variations as the map uses them (0 most, then 1, 4, 8, 12; the rest rare)
VARIATIONS = [0] * 24 + [1] * 10 + [4] * 9 + [8] * 9 + [12] * 9 + [5, 9, 13, 2, 6, 10, 14]


class Noise:
    """smooth value noise in [-1, 1], cell size `scale` world units"""

    def __init__(self, seed, scale):
        self.r = random.Random(seed)
        self.scale = scale
        self.v = {}

    def _at(self, i, j):
        if (i, j) not in self.v:
            self.v[(i, j)] = self.r.uniform(-1, 1)
        return self.v[(i, j)]

    def __call__(self, x, y):
        fx, fy = x / self.scale, y / self.scale
        i, j = math.floor(fx), math.floor(fy)
        ax, ay = fx - i, fy - j
        ax, ay = ax * ax * (3 - 2 * ax), ay * ay * (3 - 2 * ay)
        a = self._at(i, j) * (1 - ax) + self._at(i + 1, j) * ax
        b = self._at(i, j + 1) * (1 - ax) + self._at(i + 1, j + 1) * ax
        return a * (1 - ay) + b * ay


# --- signed distance shapes (negative inside)
def disc(cx, cy, r):
    return lambda x, y: math.hypot(x - cx, y - cy) - r


def box(cx, cy, hw, hh, round_=0.0):
    def f(x, y):
        dx, dy = abs(x - cx) - hw + round_, abs(y - cy) - hh + round_
        return math.hypot(max(dx, 0), max(dy, 0)) + min(max(dx, dy), 0) - round_
    return f


def path(points, width):
    segs = list(zip(points, points[1:]))

    def f(x, y):
        best = 1e9
        for (ax, ay), (bx, by) in segs:
            vx, vy = bx - ax, by - ay
            t = max(0.0, min(1.0, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy)))
            best = min(best, math.hypot(x - ax - t * vx, y - ay - t * vy))
        return best - width / 2
    return f


def union(*fs):
    return lambda x, y: min(f(x, y) for f in fs)


class Terrain:
    def __init__(self):
        self.env = load(os.path.join(MAP, "Environment.json"))
        self.pm = load(os.path.join(MAP, "PathingMap.json"))
        self.sm = load(os.path.join(MAP, "ShadowMap.json"))
        self.T, self.W, self.H = self.env["TerrainTiles"], self.env["Width"], self.env["Height"]
        self.C, self.PW, self.PH = self.pm["Cells"], self.pm["Width"], self.pm["Height"]
        self.tex = {code(v): i for i, v in enumerate(self.env["TerrainTypes"])}
        self.cliff = {code(v): i for i, v in enumerate(self.env["CliffTypes"])}
        self.rand = random.Random(81)
        self.baked = {}         # cell index -> pathing value forced by a new doodad (4x4 etc.)
        self.unbuildable = set()  # cell indices that must stay unbuildable

    def save(self):
        save(os.path.join(MAP, "Environment.json"), self.env)
        save(os.path.join(MAP, "PathingMap.json"), self.pm)
        save(os.path.join(MAP, "ShadowMap.json"), self.sm)

    def corner(self, i, j):
        return self.T[j * self.W + i]

    @staticmethod
    def cxy(i, j):
        return MINX + i * TILE, MINY + j * TILE

    def corners(self, rect):
        x0, y0, x1, y1 = rect
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE + 1):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE + 1):
                yield i, j

    def set_floor(self, i, j, h, tex, level=2, water=False, cliff_tex=None):
        t = self.corner(i, j)
        t.update({"Height": round(h, 4), "WaterHeight": 1, "IsEdgeTile": False, "Texture": self.tex[tex],
                  "IsRamp": False, "IsBlighted": False, "IsWater": water, "IsBoundary": False,
                  "Variation": self.rand.choice(VARIATIONS), "CliffVariation": self.rand.randrange(6),
                  "CliffLevel": level})
        if cliff_tex is not None:
            t["CliffTexture"] = self.cliff[cliff_tex]

    def set_void(self, i, j):
        t = self.corner(i, j)
        t.update({"Height": 0.875, "WaterHeight": 1, "IsEdgeTile": False, "Texture": 1, "IsRamp": False,
                  "IsBlighted": False, "IsWater": False, "IsBoundary": True, "CliffLevel": 2, "CliffTexture": 1})

    def ground_z(self, x, y):
        fx, fy = (x - MINX) / TILE, (y - MINY) / TILE
        i, j = int(fx), int(fy)
        ax, ay = fx - i, fy - j
        z = 0.0
        for di, dj, w in ((0, 0, (1 - ax) * (1 - ay)), (1, 0, ax * (1 - ay)), (0, 1, (1 - ax) * ay), (1, 1, ax * ay)):
            t = self.corner(i + di, j + dj)
            z += w * (t["Height"] + t["CliffLevel"] - 2)
        return z * 128

    def cell_value(self, cx, cy):
        """WC3's pathing cell from the four corners of its tile (the rules this map's data follows):
        boundary -> 206 (void), different cliff levels -> 202 (cliff), water by depth (bilinear ground height at the
        cell's centre against the water level): deep 10 / shallow 8, else land 64 (72 where unbuildable)."""
        i, j = cx // 4, cy // 4
        cs = [self.corner(i, j), self.corner(i + 1, j), self.corner(i, j + 1), self.corner(i + 1, j + 1)]
        if any(t["IsBoundary"] for t in cs):
            return 206
        levels = {t["CliffLevel"] for t in cs}
        if len(levels) > 1:
            return 202
        ax, ay = ((cx % 4) + 0.5) / 4, ((cy % 4) + 0.5) / 4
        h = (cs[0]["Height"] * (1 - ax) * (1 - ay) + cs[1]["Height"] * ax * (1 - ay)
             + cs[2]["Height"] * (1 - ax) * ay + cs[3]["Height"] * ax * ay)
        if levels == {2} and any(t["IsWater"] for t in cs):
            if h <= -0.12:
                return 10
            if h <= 0.3:
                return 8
        return 64

    def repath(self, rect, plateau_level=3):
        """recomputes every cell in rect; tiles with all corners at plateau_level or above (unreachable rock tops) are
        cliff (202); new doodads' footprints and unbuildable marks apply"""
        x0, y0, x1, y1 = rect
        for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
            for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
                k = cy * self.PW + cx
                v = self.cell_value(cx, cy)
                if v == 64:
                    i, j = cx // 4, cy // 4
                    if min(self.corner(i + a, j + b)["CliffLevel"] for a in (0, 1) for b in (0, 1)) >= plateau_level:
                        v = 202
                if v == 64 and k in self.unbuildable:
                    v = 72
                if k in self.baked and v in (64, 72, 8):
                    v = self.baked[k] if v != 8 else 10
                self.C[k] = v
                self.sm["Cells"][k] = 0

    def bake(self, x, y, w, h, value=74):
        cx0, cy0 = int(round((x - MINX) / CELL - w / 2)), int(round((y - MINY) / CELL - h / 2))
        for cy in range(cy0, cy0 + h):
            for cx in range(cx0, cx0 + w):
                self.baked[cy * self.PW + cx] = value

    def mark_unbuildable(self, rect_fn, rect):
        x0, y0, x1, y1 = rect
        for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
            for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
                if rect_fn(MINX + cx * CELL + 16, MINY + cy * CELL + 16):
                    self.unbuildable.add(cy * self.PW + cx)

    def walkable(self, x, y):
        return not self.C[((int(y) - MINY) // CELL) * self.PW + (int(x) - MINX) // CELL] & 0x02


class Doodads:
    """new doodads / destructables of this round, one file each"""

    def __init__(self, terrain):
        self.t = terrain
        nums = [d["CreationNumber"] for f in os.listdir(os.path.join(MAP, "Doodads"))
                for d in load(os.path.join(MAP, "Doodads", f))]
        self.next = max(nums) + 1
        self.files = {}

    def add(self, fname, typ, x, y, scale=1.0, variation=0, rot=None, life=100, z=None):
        n = {"TypeId": fourcc(typ), "Variation": variation,
             "Position": {"X": round(x, 3), "Y": round(y, 3), "Z": round(self.t.ground_z(x, y) if z is None else z, 3)},
             "Rotation": round(self.t.rand.uniform(0, 6.283) if rot is None else rot, 6),
             "Scale": {"X": scale, "Y": scale, "Z": scale}, "SkinId": fourcc(typ), "State": 2, "Life": life,
             "MapItemTableId": -1, "ItemTableSets": [], "CreationNumber": self.next}
        self.next += 1
        self.files.setdefault(fname, []).append(n)

    def save(self):
        for f, items in self.files.items():
            p = os.path.join(MAP, "Doodads", f)
            old = load(p) if os.path.exists(p) else []
            save(p, old + items)


def sculpt(t, rect, sdf, floor_h, floor_tex, wall_tex, cliff_tex, edge_noise, protect=None, wall_level=3,
           void_ring=True, water=None):
    """corners inside rect: floor (level 2) where sdf + noise < 0, rock (wall_level) elsewhere; the outermost ring of
    corners becomes void when void_ring. protect(i, j) -> True leaves a corner alone (existing content)."""
    x0, y0, x1, y1 = rect
    n1, n2 = Noise(1, 300), Noise(2, 900)
    for i, j in t.corners(rect):
        x, y = t.cxy(i, j)
        border = x in (x0, x1) or y in (y0, y1)
        d = sdf(x, y) + edge_noise * (0.7 * n1(x, y) + 0.3 * n2(x, y))
        if protect and protect(i, j, d):
            continue
        if border and void_ring:
            t.set_void(i, j)
        elif d < 0:
            w = water(x, y) if water else None
            if w is not None:
                t.set_floor(i, j, w[0], w[1], water=True, cliff_tex=cliff_tex)
            else:
                t.set_floor(i, j, floor_h(x, y), floor_tex(x, y), cliff_tex=cliff_tex)
        else:
            rise = min(d / 500.0, 1.0)
            t.set_floor(i, j, 0.45 + 0.9 * rise + 0.35 * n1(x * 1.7, y * 1.7), wall_tex(x, y), level=wall_level,
                        cliff_tex=cliff_tex)


def floor_points(t, rect, sdf, step=128, near_wall=None):
    """corner positions on flat floor (all four tiles around are flat level 2), optionally only those within
    near_wall world units of the floor's edge"""
    out = []
    for i, j in t.corners(rect):
        x, y = t.cxy(i, j)
        d = sdf(x, y)
        if d >= -64:
            continue
        if near_wall is not None and d < -near_wall:
            continue
        ok = all(t.corner(i + a, j + b)["CliffLevel"] == 2 and not t.corner(i + a, j + b)["IsBoundary"]
                 for a in (-1, 0, 1) for b in (-1, 0, 1))
        if ok:
            out.append((x, y))
    return out


# ------------------------------------------------------------------ 1. Azjol-Nerub
AZJOL_RECT = (-14720, -27264, -8064, -24448)  # the new upper part (the 24p halls lie below it)


def azjol(t, dd):
    r = random.Random(11)
    city = box(-11392, -25728, 1250, 650, 160)
    city_inner = box(-11392, -25728, 1110, 510, 60)
    gates = union(path([(-13000, -25728), (-12200, -25728)], 560),   # west
                  path([(-10600, -25728), (-9800, -25728)], 560),    # east
                  path([(-11392, -26800), (-11392, -26200)], 560))   # south
    west = union(disc(-13900, -25500, 850), disc(-14100, -26350, 600), disc(-14150, -24950, 480))
    east = union(disc(-9000, -25450, 850), disc(-8750, -26300, 600), disc(-9150, -24950, 480))
    ring = box(-11392, -25728, 1870, 1250, 420)   # the cavern around the city
    down = union(path([(-11392, -26900), (-11650, -27150), (-11950, -27500)], 700),   # the Great Ramp
                 path([(-13850, -26700), (-13700, -27450)], 640),                    # Brood Warrens -> west hall
                 path([(-8750, -26700), (-8700, -27300), (-8800, -28600)], 640),     # Web Caverns -> east hall
                 path([(-9450, -27500), (-8700, -27450)], 520))                     # the 24p side room
    wall_ring = lambda x, y: max(city(x, y), -city_inner(x, y))  # the city wall: inside city, outside inner
    cave = union(west, east, ring, down)

    def sdf(x, y):
        d = cave(x, y)
        w = wall_ring(x, y)
        if w < 0 and gates(x, y) > 0:
            return 1000.0   # the city wall is rock (no edge noise breaks it)
        return d
    pool = disc(-8850, -25650, 330)
    n = Noise(5, 400)

    def floor_tex(x, y):
        if city_inner(x, y) < 0:
            return "Gsqd" if n(x, y) > -0.55 else "Idki"
        if gates(x, y) < 0 or abs(x + 11392) < 260 and y < -26200:
            return "Ndrt"
        v = n(x * 1.3, y * 1.3)
        return "Isnw" if v > 0.35 else ("Ndrt" if v < -0.45 else "Idki")

    def floor_h(x, y):
        h = 0.55 + 0.12 * n(x, y)
        if city_inner(x, y) < 0:
            h = 0.62 + max(0.0, 0.4 - math.hypot(x + 11392, y + 25728) / 900.0)  # Anub'arak's dais
        return h

    def water(x, y):
        return (0.05 + 0.1 * n(x, y), "Idki") if pool(x, y) < 0 else None

    def protect(i, j, d):
        # existing content of the 24p halls stays, except where a way down is cut into it
        return not t.corner(i, j)["IsBoundary"] and down(*t.cxy(i, j)) >= 0

    rect = (-14720, -29056, -8064, -24448)
    sculpt(t, rect, sdf, floor_h, floor_tex, lambda x, y: "Nrck" if n(x, y) > 0 else "Isnw", "CIsn", 120,
           protect=protect, water=water)
    # the outer frame of the whole dungeon: void ring stays (24p halls keep theirs)
    pts_edge = floor_points(t, (-14720, -27264, -8064, -24448), sdf, near_wall=260)
    pts_any = floor_points(t, (-14720, -27264, -8064, -24448), sdf)
    # Brood Warrens: mushroom trees (destructables) and webbed rocks along the walls
    for x, y in pts_edge:
        if west(x, y) < 0 and r.random() < 0.3:
            dd.add("Dungeon_AzjolNerubUpper.json", "GTsh", x + r.uniform(-30, 30), y + r.uniform(-30, 30),
                   scale=r.uniform(0.9, 1.25), variation=r.randrange(8))
        elif (west(x, y) < 0 or east(x, y) < 0 or ring(x, y) < 0) and r.random() < 0.07:
            dd.add("Dungeon_AzjolNerubUpper.json", "NRwr", x, y, scale=r.uniform(0.8, 1.1), variation=r.randrange(8))
            t.bake(x, y, 8, 8)
        elif east(x, y) < 0 and r.random() < 0.12:
            dd.add("Dungeon_AzjolNerubUpper.json", "IRcy", x, y, scale=r.uniform(0.7, 1.0), variation=r.randrange(9))
            t.bake(x, y, 8, 8)
    # the city: obelisks flank the gates, ice spiders on the corners of the dais, skull torches
    for x, y in [(-12380, -25360), (-12380, -26096), (-10404, -25360), (-10404, -26096), (-11064, -26250),
                 (-11720, -26250)]:
        dd.add("Dungeon_AzjolNerubUpper.json", "IOob", x, y, scale=1.0, variation=r.randrange(3))
        t.bake(x, y, 4, 4)
    for x, y in [(-11800, -25450), (-10984, -25450), (-11800, -26006), (-10984, -26006)]:
        dd.add("Dungeon_AzjolNerubUpper.json", "IOss", x, y, scale=0.9, rot=math.atan2(-25728 - y, -11392 - x))
        t.bake(x, y, 4, 4)
    for x, y in pts_any:
        if city_inner(x, y) < -150 and r.random() < 0.012 and math.hypot(x + 11392, y + 25728) > 650:
            dd.add("Dungeon_AzjolNerubUpper.json", "IOst", x, y, scale=1.0)
            t.bake(x, y, 2, 2)
        if east(x, y) < 0 and r.random() < 0.01:
            dd.add("Dungeon_AzjolNerubUpper.json", "NObo", x, y, scale=r.uniform(0.8, 1.1), variation=r.randrange(10))
    t.repath(rect)
    return rect


# ------------------------------------------------------------------ 2. Deepholm
def deepholm_shapes():
    ch = {
        "exit": disc(-26304, 6656, 850),
        "northhall": disc(-25000, 5150, 710),
        "nepocket": disc(-24750, 6550, 520),
        "temple": disc(-26304, 2950, 1340),
        "crimson": union(disc(-27600, 4550, 740), disc(-27850, 5100, 510)),
        "therazane": disc(-25050, 1250, 810),
        "depths": union(disc(-27650, 900, 610), disc(-27900, 1500, 470)),
        "swpocket": disc(-27950, -1100, 520),
        "stonecore": union(disc(-26304, -700, 1190), disc(-25700, -1300, 690)),
        "epocket": disc(-24700, -1250, 510),
    }
    corridors = [
        [(-25700, -100), (-25350, 350), (-24850, 500), (-25050, 1250)],            # Stonecore -> Therazane
        [(-27050, -350), (-27500, 150), (-27650, 900)],                             # Stonecore -> Depths
        [(-27900, 1500), (-27950, 2150), (-27400, 2450), (-27150, 2800)],           # Depths -> Temple (west)
        [(-25050, 1250), (-24800, 1950), (-25300, 2350), (-25450, 2600)],           # Therazane -> Temple (south-east)
        [(-27100, 3800), (-27350, 4100), (-27600, 4550)],                           # Temple -> Crimson Expanse
        [(-25550, 3900), (-25050, 4300), (-25000, 5150)],                           # Temple -> North Hall
        [(-27850, 5100), (-27750, 5800), (-27200, 6100), (-26950, 6450)],           # Crimson -> Exit (west)
        [(-25000, 5150), (-25450, 5850), (-25650, 6350)],                           # North Hall -> Exit (east)
        [(-24750, 6550), (-24950, 5900)],                                           # North Hall -> NE pocket
        [(-27700, 900), (-28000, 200), (-27950, -1100)],                            # Depths -> SW pocket
        [(-25700, -1300), (-24700, -1250)],                                         # Stonecore -> E pocket
    ]
    cor = union(*[path(p, 840) for p in corridors])
    rooms = union(*ch.values())
    # rock spurs: no straight run through the wide parts (the way zigzags around them)
    spurs = union(disc(-28200, 250, 300), disc(-27300, 1300, 260), disc(-24650, 650, 280), disc(-27500, 5650, 260),
                  disc(-25250, 5750, 240), disc(-26900, -1500, 240))
    pillar = union(disc(-26304, 2950, 420), spurs)
    return ch, cor, rooms, pillar


def deepholm(t, dd):
    r = random.Random(12)
    ch, cor, rooms, pillar = deepholm_shapes()
    open_ = union(rooms, cor)

    def sdf(x, y):
        return max(open_(x, y), -pillar(x, y))
    n = Noise(7, 450)

    def floor_tex(x, y):
        if ch["crimson"](x, y) < 0 or ch["crimson"](x, y) < 250 and cor(x, y) < 0:
            return "Fdrg" if n(x, y) > -0.3 else "Odtr"
        if ch["temple"](x, y) < 0:
            dd_ = math.hypot(x + 26304, y - 2950)
            return "Olgb" if dd_ < 760 or n(x, y) > 0.3 else "Odtr"
        if ch["stonecore"](x, y) < 0:
            return "Odtr" if n(x, y) > -0.2 else "Bdrh"
        return "Odtr" if n(x * 1.4, y * 1.4) > -0.4 else "Olgb"

    def floor_h(x, y):
        h = 0.55 + 0.15 * n(x, y)
        if ch["temple"](x, y) < -200:
            h += 0.15
        return h

    sculpt(t, DEEPHOLM, sdf, floor_h, floor_tex, lambda x, y: "Qrck" if n(x, y) > -0.2 else "Nrck", "CNdi", 130)
    keep = [FORGE, (FORGE[0], FORGE[1] - 300), CORE, GATE, (GATE[0], GATE[1] - 256)]
    clear = lambda x, y: all(math.hypot(x - a, y - b) > 520 for a, b in keep)
    edge = floor_points(t, DEEPHOLM, sdf, near_wall=240)
    for x, y in edge:
        if not clear(x, y):
            continue
        inroom = rooms(x, y) < -100
        if ch["crimson"](x, y) < 0 and r.random() < 0.38:
            dd.add("Dungeon_Deepholm.json", "IRcy", x, y, scale=r.uniform(0.8, 1.2), variation=r.randrange(9))
            t.bake(x, y, 8, 8)
        elif inroom and r.random() < 0.13:
            dd.add("Dungeon_Deepholm.json", "GRst", x, y, scale=r.uniform(0.9, 1.3), variation=r.randrange(4))
            t.bake(x, y, 4, 4)
        elif r.random() < 0.09:
            dd.add("Dungeon_Deepholm.json", "GRrk", x, y, scale=r.uniform(0.8, 1.1), variation=r.randrange(10))
            t.bake(x, y, 4, 4)
    for x, y in floor_points(t, DEEPHOLM, sdf):
        if ch["stonecore"](x, y) < -150 and clear(x, y) and r.random() < 0.05:
            dd.add("Dungeon_Deepholm.json", "DOlc", x, y, scale=r.uniform(0.9, 1.3), variation=r.randrange(4))
        if ch["temple"](x, y) < 0 and pillar(x, y) < 260 and r.random() < 0.08:
            dd.add("Dungeon_Deepholm.json", "OZfc", x, y, scale=r.uniform(0.6, 0.9), z=t.ground_z(x, y) + 260)
    # the World Pillar's shards float over the hole in the temple
    for k in range(6):
        a = k * math.pi / 3
        dd.add("Dungeon_Deepholm.json", "OZfc", -26304 + 180 * math.cos(a), 2950 + 180 * math.sin(a), scale=1.1,
               z=520)
    # corridors are unbuildable (nobody seals the labyrinth with a tower); chambers are not
    t.mark_unbuildable(lambda x, y: rooms(x, y) > 0, DEEPHOLM)
    t.repath(DEEPHOLM)


def move_deepholm_units():
    moved = 0
    for name in ("Dungeon_Content.json", "Dungeon_ControlPoints.json"):
        p = os.path.join(MAP, "Units", name)
        units = load(p)
        for u in units:
            q = u["Position"]
            if OLD_DEEPHOLM[0] <= q["X"] < OLD_DEEPHOLM[2] and OLD_DEEPHOLM[1] <= q["Y"] < OLD_DEEPHOLM[3]:
                q["X"] += CORE[0] - OLD_CORE[0]
                q["Y"] += CORE[1] - OLD_CORE[1]
                moved += 1
        save(p, units)
    return moved


# ------------------------------------------------------------------ 3. Scarlet Harbour
SCARLET_RECT = (-13056, 20224, -7424, 24704)
ISLE = (-10560.0, 22336.0)  # centre of the crescent
LANDING = (-7700.0, 21760.0)


def scarlet(t, dd):
    r = random.Random(13)
    n = Noise(9, 350)
    cx, cy = ISLE
    R = 1300.0
    open_dir = math.atan2(21800 - cy, -9100 - cx)  # the opening faces the ford
    ford = path([(cx + 700 * math.cos(open_dir), cy + 700 * math.sin(open_dir)), (-9100, 21790), (-8200, 21760),
                 LANDING], 600)
    landing = disc(LANDING[0] - 100, LANDING[1], 380)
    sea = union(disc(cx, cy, 2250), box(-9900, 22400, 600, 2200))  # the new sea (void before) and its old part

    def ang(x, y):
        a = math.atan2(y - cy, x - cx) - open_dir
        return abs((a + math.pi) % (2 * math.pi) - math.pi)

    x0, y0, x1, y1 = SCARLET_RECT
    for i, j in t.corners(SCARLET_RECT):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        rr = math.hypot(x - cx, y - cy) + 90 * n(x, y)
        in_isle = rr < R
        old_land = not c["IsBoundary"] and (not c["IsWater"] or c["Height"] > 0.3)
        if old_land and landing(x, y) >= 0:
            continue  # Northrend itself stays (the landing is cut below)
        a = ang(x, y)
        if in_isle and a > 0.36 and rr > R - 470:
            # the crescent of hills, down to the sea on the outside; open toward the ford
            t.set_floor(i, j, 0.9 + 0.5 * max(0.0, n(x * 2, y * 2)), "Isnw" if n(x * 1.5, y * 1.5) > -0.3 else "Nrck",
                        level=3, cliff_tex="CIsn")
        elif in_isle:
            if rr > R - 160 and a <= 0.36:
                t.set_floor(i, j, 0.5 - (rr - (R - 160)) / 160.0 * 0.4, "Ndrt", water=True, cliff_tex="CIsn")
            else:
                g = n(x * 1.2, y * 1.2)
                t.set_floor(i, j, 0.75 + 0.08 * g, "Vgrt" if g > -0.25 else "Ndrt", cliff_tex="CIsn")
                if a < 0.3 and rr > R - 560:
                    t.corner(i, j)["Texture"] = t.tex["Vcbp"]  # the road out
        elif ford(x, y) < 0 or landing(x, y) < 0:
            if landing(x, y) < 0:
                t.set_floor(i, j, 0.42 + 0.06 * n(x, y), "Ndrt", water=True, cliff_tex="CIsn")
            else:
                t.set_floor(i, j, 0.06 + 0.05 * n(x, y), "Zsan", water=True, cliff_tex="CIsn")
        elif sea(x, y) < 0 and x0 < x < x1 and y0 < y < y1 and c["IsBoundary"]:
            edge = ford(x, y) < 160
            t.set_floor(i, j, -0.2 if edge else -0.5, "Zsan" if edge else "Gsqd", water=True, cliff_tex="CIsn")
        # else: unchanged (void stays void)
    # the old CRrk rocks on the landing go
    p = os.path.join(MAP, "Doodads")
    gone = 0
    for f in os.listdir(p):
        items = load(os.path.join(p, f))
        keep = [d for d in items if not (code(d["TypeId"]) in ("CRrk", "ZRrk", "ZTtw")
                                         and landing(d["Position"]["X"], d["Position"]["Y"]) < 120)]
        if len(keep) != len(items):
            gone += len(items) - len(keep)
            save(os.path.join(p, f), keep)
    # snowy rocks and pines on the hills, a few on the beach
    for i, j in t.corners((-12000, 20900, -9100, 23800)):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        if c["CliffLevel"] == 3 and r.random() < 0.2:
            dd.add("Terrain_ScarletHarbour.json", "NTtw" if r.random() < 0.6 else "IRrs", x + r.uniform(-40, 40),
                   y + r.uniform(-40, 40), scale=r.uniform(0.8, 1.15), variation=r.randrange(10))
    t.repath((x0, y0, x1, y1))
    return gone


# ------------------------------------------------------------------ 4. The forest line
FOREST = [(-18176, 64), (-17280, 160), (-16384, 224), (-15488, 192), (-14592, 192), (-13696, 224), (-12800, 256),
          (-11904, 320), (-11008, 352)]
FOREST_WIDTH = 704


def forest(t, dd):
    r = random.Random(14)
    band = path(FOREST, FOREST_WIDTH)
    units = []
    for f in os.listdir(os.path.join(MAP, "Units")):
        for u in load(os.path.join(MAP, "Units", f)):
            q = u["Position"]
            if -19000 < q["X"] < -10000 and -1500 < q["Y"] < 1800:
                units.append((q["X"], q["Y"]))
    trees = blockers = 0
    x0 = min(p[0] for p in FOREST) - 400
    x1 = max(p[0] for p in FOREST) + 400
    for gy in range(-1024, 1600, 128):
        for gx in range(int(x0) // 128 * 128, int(x1), 128):
            x, y = gx + 64, gy + 64
            if band(x, y) > 0:
                continue
            if any(math.hypot(x - ux, y - uy) < 170 for ux, uy in units):
                continue
            k = ((y - MINY) // CELL) * t.PW + (x - MINX) // CELL
            v = t.C[k]
            if v & 0x02:
                if v & 0x40 and v != 206 and r.random() < 0.5:  # rough land: trees for the look (no gap anyway)
                    dd.add("Terrain_ForestLine.json", "ATtr", x + r.uniform(-30, 30), y + r.uniform(-30, 30),
                           scale=r.uniform(0.95, 1.25), variation=r.randrange(5))
                    trees += 1
                continue  # unwalkable already
            if not v & 0x40:  # shallow water (a river ford): trees stand in it too -- a flooded stretch
                dd.add("Terrain_ForestLine.json", "ATtr", x + r.uniform(-18, 18), y + r.uniform(-18, 18),
                       scale=r.uniform(0.9, 1.1), variation=r.randrange(5))
                blockers += 1
                continue
            edge = band(x, y) > -110
            typ = "ATtc" if edge and r.random() < 0.35 else "ATtr"
            dd.add("Terrain_ForestLine.json", typ, x + r.uniform(-18, 18), y + r.uniform(-18, 18),
                   scale=r.uniform(0.95, 1.2), variation=r.randrange(3 if typ == "ATtc" else 5))
            trees += 1
    return trees, blockers


# ------------------------------------------------------------------ landmass grid (Ai/AiGeography.cs)
def patch_geography(t):
    src = open(GEO_CS, encoding="utf-8").read()
    import re
    m = re.search(r'Grid =\s*"([^"]*)"', src)
    g = list(m.group(1))
    gw = 416

    def walk_tile(i, j):  # a 128 tile is "land" when most of its cells are walkable
        n = 0
        for cy in range(j * 4, j * 4 + 4):
            for cx in range(i * 4, i * 4 + 4):
                if not t.C[cy * t.PW + cx] & 0x02:
                    n += 1
        return n >= 8

    def fill(rect, letter, only_dot=True):
        x0, y0, x1, y1 = rect
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
                k = j * gw + i
                if walk_tile(i, j):
                    if not only_dot or g[k] == '.':
                        g[k] = letter
                elif g[k] == letter:
                    g[k] = '.'
    # the old Deepholm is void now
    x0, y0, x1, y1 = OLD_DEEPHOLM
    for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
        for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
            if g[j * gw + i] == 'Y':
                g[j * gw + i] = '.'
    fill(DEEPHOLM, 'Y')
    fill((-15104, -32000, -7680, -24448), 'Z')   # Azjol-Nerub: landmass 25
    li, lj = (int(LANDING[0]) + 300 - MINX) // TILE, (int(LANDING[1]) - MINY) // TILE
    northrend = g[lj * gw + li]
    fill(SCARLET_RECT, northrend)
    text = "".join(g)
    src = src[:m.start(1)] + text + src[m.end(1):]
    src = src.replace("24 ('Y') Deepholm.", "24 ('Y') Deepholm (0.81: west of Kalimdor), 25 ('Z') Azjol-Nerub.", 1)
    open(GEO_CS, "w", encoding="utf-8").write(src)
    return northrend


def run(args):
    r = subprocess.run([sys.executable, COPY] + args, capture_output=True, text=True)
    print(r.stdout.strip())
    if r.returncode != 0 or "PROBLEM" in r.stdout:
        sys.exit("copy_area.py failed: " + r.stderr.strip())


def main(check):
    if os.path.exists(MARK):
        print("terrain_081: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    if check:
        run(["AzjolNerub", "-14592", "-31360", "-7808", "-26496", "-128", "-512", "--drop", "D00F", "--check"])
        return 0
    if not os.path.exists(os.path.join(MAP, "Doodads", "Dungeon_AzjolNerub.json")):
        run(["AzjolNerub", "-14592", "-31360", "-7808", "-26496", "-128", "-512", "--drop", "D00F"])
    moved = move_deepholm_units()
    run(["--clear"] + [str(v) for v in OLD_DEEPHOLM])
    t = Terrain()
    dd = Doodads(t)
    azjol(t, dd)
    deepholm(t, dd)
    gone = scarlet(t, dd)
    trees, blockers = forest(t, dd)
    t.save()
    dd.save()
    if not os.path.exists(MARK):
        save(MARK, [])
    north = patch_geography(t)
    print("terrain_081: Deepholm units moved %d, Scarlet landing rocks removed %d, forest trees %d (+%d in river fords), island landmass '%s'" % (moved, gone, trees, blockers, north))
    print("  new doodads: " + ", ".join("%s %d" % (f, len(v)) for f, v in dd.files.items()))
    return 0


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
