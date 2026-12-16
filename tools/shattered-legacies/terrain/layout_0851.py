"""0.85.1 (maintainer, 2026-12-16): the new layout of the south and the Great Sea -- one-shot, terrain only.

  python3 tools/shattered-legacies/terrain/layout_0851.py           do it (refuses when already done)
  python3 tools/shattered-legacies/terrain/layout_0851.py --check   report only (nothing written)

The north and the middle of Kalimdor stay as they are. Labels and dungeons are the NEXT step (docs/TODO.md N77 -
N83); this round moves and builds land and places the south's seals (the code opens them).

1. NAZJATAR -> ZIN-AZSHARI: the naga ruins of WL's Nazjatar (east of Durotar) move 6016 north onto WL's The Abyss
   (north-west of the Maelstrom) -- a 28 x 28 tile block with its terrain, pathing, shadows, doodads, units (the CP
   n04Y) and regions. Its CP is renamed Zin-Azshari (content step), its dungeon entrance moves with it (VoidDungeons.cs).
   THE ABYSS AS AN AREA IS GONE (round 2): its CP (n00P, the Black Empire's and Skywall's quests need it), its hydras,
   its region and its smog move into the Maelstrom's shallow ring (south-west of the Maelstrom); its terrain is
   replaced by Zin-Azshari's. The old Nazjatar spot becomes open sea -- room for the Echo Isles.
2. ZANDALAR moves 2048 east and 512 south (its block with the sea around it: terrain, pathing, shadows, doodads,
   units, regions); the strip it leaves is deep sea, the void it moves into (south-east) is sea now -- the void rim
   around Outland stays (ships may not reach Outland).
3. TEL'ABIM (round 2): a jungle island north of Zandalar, the hub of the strait -- shallow fords to Alcaz Isle (and so
   Dustwallow Marsh), to Kezan and to Zandalar. No ford to Tanaris / Gadgetzan.
4. THE ECHO ISLES CLUSTER, spread out over the old Nazjatar sea (round 2): Darkspear Isle (the Echo Isles grown east),
   Bloodtalon Shore (east), Spitescale Cove (north-east); a chain of shallow fords Echo -> Bloodtalon -> Spitescale.
   Zalazane's Fall is the existing land south of the Echo Isles.
5. AHN'QIRAJ GROWS SOUTH into the void below the Temple and the Tunnels of Ahn'Qiraj (two ways down from the
   Tunnels' terrace). NOT joined to the Throne of the Four Winds or the Vortex Pinnacle.
6. THE BLACK EMPIRE GROWS SOUTH until it meets the Nerubian Tunnels' north end (one way in).
7. UN'GORO CRATER CLOSED (round 2): a rock rim (cliff level 3) around the crater, the crater itself unchanged; three
   passes (north to Spinebark, south-east to Tanaris, south to Uldum), each sealed by five invulnerable rocks (LTrc) --
   Terrain/UngoroCrater.cs opens them and runs the eruption from the crater's volcano doodad (D05Q).
8. THE VEIL OF ULDUM (round 2): a line of "Veil of Uldum" blockers (BZv0, based on LTrc; this script writes the type)
   from Un'Goro's rim to the sea between Uldum and Tanaris. With the rim and the hill west of Uldum, Uldum is closed:
   in only through the veil (when the titans' cloak fails, Terrain/UldumVeil.cs), Un'Goro's south pass (when Un'Goro
   opens) and the aqir tunnel (Terrain/AqirTunnel.cs).
Then: AiGeography.cs's landmass grid is patched for the changed areas. Code coordinates, CPs (content/void_dungeons.py),
the bot's graph (gen_routes.py), the ferries' lanes (gen_lanes.py) follow by hand / their own tools (FEATURES.md).
"""
import json
import math
import os
import random
import re
import sys
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from terrain_081 import (Terrain, Doodads, load, save, fourcc, code, Noise, disc, box, path, union,  # noqa: E402
                         VARIATIONS, MINX, MINY, TILE, CELL, MAP, ROOT, GEO_CS)

MARK = os.path.join(MAP, "Doodads", "Terrain_Layout_0851.json")
SEALS_FILE = "Terrain_Layout_0851_Seals.json"   # Un'Goro's rocks and the Veil of Uldum
REGIONS_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Regions.g.cs")
UNMOVED_REGIONS = {"IllidanBoat4"}   # a waypoint of WL's old Illidan boat, used by no code: stays
REGION_SET = {"Nazjatar": (-4224, 1536, -3456, 2464)}   # partly outside its block: set by hand (Zin-Azshari's ruins)

# 1. Nazjatar -> Zin-Azshari (28 x 28 tiles, multiples of 128); The Abyss into the Maelstrom's ring
NAZJATAR = (-5632, -5888, -2048, -2304)
ABYSS = (-5632, 128, -2048, 3712)
SWAP_DY = ABYSS[1] - NAZJATAR[1]          # 6016
ABYSS_CP = (-3904, 1920)                  # WL's n00P
ABYSS_SPOT = (-2112, -2368)               # its new spot: the Maelstrom's shallow ring, south-west
ABYSS_DX, ABYSS_DY = ABYSS_SPOT[0] - ABYSS_CP[0], ABYSS_SPOT[1] - ABYSS_CP[1]
ABYSS_DOODADS = {"D02Y", "D00D"}          # smog and mist go along (no pathing); the rest is replaced by Zin-Azshari
OLD_NAZ_SEA = (-6528, -6016, -2048, -2176)   # the old Nazjatar shallows and ruins -> deep sea (then the Echo Isles)
ZIN_GAPS = [(-6016, 128, -5376, 3712),        # deep: Zin-Azshari's shallows must not touch the Azshara coast
            (-5632, 3200, -2048, 3840)]       # nor the islet north of it (whose shallows reach Azshara too)
ZIN_CHANNEL = [(-3700, 1500), (-2900, 1000), (-2100, 700), (-1500, 600)]
# 2. Zandalar
ZANDALAR = (-6016, -17792, -640, -11264)
ZAN_DX, ZAN_DY = 2048, -512
# 3. Tel'Abim: the hub of the strait (fords to Alcaz Isle, Kezan, Zandalar)
TELABIM = (-4288.0, -10304.0)
TELABIM_RECT = (-6272, -12160, -2304, -7680)
TELABIM_FORDS = [[(-4600, -9700), (-5150, -8800), (-5650, -7850)],     # Alcaz Isle
                 [(-3750, -10000), (-3250, -9600), (-2750, -9250)],    # Kezan
                 [(-4000, -10950), (-3500, -11450), (-3000, -11850)]]  # Zandalar (moved)
KEZAN_RECT = (-3584, -10240, 512, -5120)      # walk-joined to Kalimdor now: its landmass letter follows
# 4. Echo Isles, spread over the old Nazjatar sea
ECHO_RECT = (-7168, -6400, -3712, -2304)
DARKSPEAR = [(-6750, -5250, 500), (-6450, -5600, 340)]
BLOODTALON = (-5000.0, -5250.0, 430)
SPITESCALE = (-5632.0, -3264.0, 560)
ECHO_FORDS = [[(-6380, -5300), (-5800, -5260), (-5300, -5250)],       # Darkspear -> Bloodtalon
              [(-4950, -4880), (-5200, -4150), (-5520, -3650)]]       # Bloodtalon -> Spitescale
ECHO_PIER = (-7617.0, -4539.0)            # the ferry to The Abyss docks here: keep its water open
KEZAN_SHORE = lambda x, y: x > -3328 and y < -5120   # noqa: E731 -- Kezan's own shallows stay
RING_SW = lambda x, y: x > -2944 and y > -3072        # noqa: E731 -- the Maelstrom's ring (The Abyss) stays
# 5. Ahn'Qiraj
AQ_RECT = (-24192, -24192, -18944, -19712)
AQ_BLOBS = [(-22600, -21900, 1350), (-20550, -22050, 1150), (-21600, -23050, 900), (-23300, -22900, 650)]
AQ_WAYS = [[(-22900, -19500), (-22950, -20500), (-22700, -21200)], [(-20900, -19300), (-20700, -20300), (-20550, -21300)]]
# 6. Black Empire
BE_RECT = (-28416, -14336, -24576, -9600)
BE_BLOBS = [(-26900, -11300, 1250), (-25500, -11600, 850), (-27700, -12350, 700)]
BE_WAYS = [[(-27500, -12200), (-27450, -13300), (-27400, -14200)],   # into the tunnels
           [(-26700, -9200), (-26800, -10600)]]                            # out of the old land
# 7. Un'Goro: the rim is an elliptic band on the crater's edge (inward from the ellipse): it closes the open sides
# (north-west, south-west, south, south-east) and runs over the natural walls (west, north-east, east) -- the crater's
# floor stays; the ellipse passes inside Ahn'Qiraj's preplaced C'Thun buildings west and north of the crater
UNGORO = (-13760.0, -13580.0)
UNGORO_R = (1300.0, 1700.0)
RIM_W = 330                               # rim width (world units, inward from the ellipse)
UNGORO_PASSES = {"north": 105, "south-east": 320, "south": 280}  # angles (degrees) of the passes through the rim
PASS_HALF = 200                           # half width of a pass along the rim
VOLCANO = (-13690.764, -13709.771)        # the crater's volcano (doodad D05Q "Blackrock Volcano") -- UngoroCrater.cs
# 8. the Veil of Uldum: from the rim (between the south and south-east passes) to the sea
VEIL_TYPE = "BZv0"
VEIL_MODEL = "Abilities\\Spells\\Human\\DivineShield\\DivineShieldTarget.mdl"
VEIL_LINE = [(-12200.0, -16900.0), (-11420.0, -17840.0)]   # after the rim point
VEIL_RIM_ANGLE = 298

DEEP = {"Height": -0.5, "WaterHeight": 1, "IsWater": True, "IsBoundary": False, "IsRamp": False, "IsBlighted": False,
        "IsEdgeTile": False, "CliffLevel": 2, "CliffTexture": 1}


class Layout(Terrain):
    def __init__(self):
        super().__init__()
        self.rand = random.Random(851)
        self.changed = set()
        self.snap_T = json.loads(json.dumps(self.T))
        self.snap_C = list(self.C)
        self.snap_S = list(self.sm["Cells"])

    # -- corners / cells by world rectangle
    def corner_range(self, rect):
        x0, y0, x1, y1 = rect
        return [(i, j) for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE + 1)
                for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE + 1)]

    def cell_range(self, rect):
        x0, y0, x1, y1 = rect
        return [(cx, cy) for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL)
                for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL)]

    def paste(self, src, dx, dy):
        """the snapshot's block src -> src + (dx, dy): corners, pathing, shadows (doodads / units: move_objects)"""
        oi, oj, oc, orow = dx // TILE, dy // TILE, dx // CELL, dy // CELL
        for i, j in self.corner_range(src):
            self.T[(j + oj) * self.W + i + oi] = json.loads(json.dumps(self.snap_T[j * self.W + i]))
        for cx, cy in self.cell_range(src):
            self.C[(cy + orow) * self.PW + cx + oc] = self.snap_C[cy * self.PW + cx]
            self.sm["Cells"][(cy + orow) * self.PW + cx + oc] = self.snap_S[cy * self.PW + cx]

    def deep(self, i, j):
        t = self.corner(i, j)
        t.update(DEEP)
        t["Texture"] = self.tex["Zsan"]
        t["Variation"] = self.rand.choice(VARIATIONS)
        self.changed.add((i, j))

    def fill_deep(self, rect, keep=None):
        for i, j in self.corner_range(rect):
            if keep and keep(*self.cxy(i, j)):
                continue
            self.deep(i, j)

    def land(self, i, j, h, tex, level=2):
        self.set_floor(i, j, h, tex, level=level, cliff_tex="CYsq")
        self.changed.add((i, j))

    def water(self, i, j, h, tex):
        self.set_floor(i, j, h, tex, water=True, cliff_tex="CYsq")
        self.corner(i, j)["WaterHeight"] = 1
        self.changed.add((i, j))

    # -- pathing of the changed tiles (depth-aware: water level minus ground, WaterHeight 1 in every new corner)
    def cell_value2(self, cx, cy):
        i, j = cx // 4, cy // 4
        cs = [self.corner(i, j), self.corner(i + 1, j), self.corner(i, j + 1), self.corner(i + 1, j + 1)]
        if any(t["IsBoundary"] for t in cs):
            return 206
        levels = {t["CliffLevel"] for t in cs}
        if len(levels) > 1:
            return 202
        ax, ay = ((cx % 4) + 0.5) / 4, ((cy % 4) + 0.5) / 4
        w = ((1 - ax) * (1 - ay), ax * (1 - ay), (1 - ax) * ay, ax * ay)
        h = sum(t["Height"] * k for t, k in zip(cs, w))
        if any(t["IsWater"] for t in cs):
            depth = sum(t["WaterHeight"] * k for t, k in zip(cs, w)) - h
            if depth >= 1.12:
                return 10
            if depth >= 0.7:
                return 8
        if min(t["CliffLevel"] for t in cs) >= 3:
            return 202
        return 64

    def repath_changed(self, also_rects=()):
        tiles = set()
        for i, j in self.changed:
            for a in (-1, 0):
                for b in (-1, 0):
                    tiles.add((i + a, j + b))
        for rect in also_rects:
            for i, j in self.corner_range(rect):
                tiles.add((i, j))
        n = 0
        for i, j in tiles:
            if not (0 <= i < self.W - 1 and 0 <= j < self.H - 1):
                continue
            for cy in range(j * 4, j * 4 + 4):
                for cx in range(i * 4, i * 4 + 4):
                    k = cy * self.PW + cx
                    v = self.cell_value2(cx, cy)
                    if v == 64 and k in self.unbuildable:
                        v = 72
                    if k in self.baked and v in (64, 72):
                        v = self.baked[k]
                    self.C[k] = v
                    self.sm["Cells"][k] = 0
                    n += 1
        return n


# ------------------------------------------------------------------ objects (doodads, units, regions)
def inside(rect, x, y):
    return rect[0] <= x < rect[2] and rect[1] <= y < rect[3]


def move_objects(moves, check):
    """moves: [(src_rect, dx, dy, only)] -- applied to the ORIGINAL positions. Doodads and units inside a source move
    (only(kind, code) -> False: this object does not move with it; None = everything moves). Anything standing in a
    BLOCK destination (only None) that is not itself moving is reported (doodads there are removed, units are a
    problem); a destination of a selective move (The Abyss into the ring) clears nothing."""
    def target(sub, typ, x, y):
        for r, dx, dy, only in moves:
            if inside(r, x, y):
                if only is None or only(sub, typ):
                    return dx, dy
                return None
        return None
    dests = [(r[0] + dx, r[1] + dy, r[2] + dx, r[3] + dy) for r, dx, dy, only in moves if only is None]
    out = {"doodads": 0, "units": 0, "removed": 0, "problems": []}
    for sub in ("Doodads", "Units"):
        d = os.path.join(MAP, sub)
        for f in sorted(os.listdir(d)):
            p = os.path.join(d, f)
            items = load(p)
            keep, changed = [], False
            for o in items:
                q = o["Position"]
                m = target(sub, code(o["TypeId"]), q["X"], q["Y"])
                if m:
                    q["X"] = round(q["X"] + m[0], 4)
                    q["Y"] = round(q["Y"] + m[1], 4)
                    out[sub.lower()] += 1
                    changed = True
                elif any(inside(r, q["X"], q["Y"]) for r in dests) or \
                        any(inside(r, q["X"], q["Y"]) for r, dx, dy, only in moves):
                    # in a destination, or left behind in a source (its block is replaced / flooded)
                    if sub == "Units":
                        out["problems"].append("unit %s at %d, %d stands in a destination" % (
                            code(o["TypeId"]), q["X"], q["Y"]))
                    else:
                        out["removed"] += 1
                        changed = True
                        continue
                keep.append(o)
            if changed and not check:
                save(p, keep)
    # regions wholly inside a source move (JSON + Regions.g.cs); REGION_SET by hand
    cs = open(REGIONS_CS, encoding="utf-8").read()
    names = []
    d = os.path.join(MAP, "Regions")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        raw = open(p, encoding="utf-8-sig").read()
        bom = open(p, "rb").read(3) == b"\xef\xbb\xbf"
        reg = json.loads(raw)
        if reg["Name"] in UNMOVED_REGIONS:
            continue
        old = (reg["Left"], reg["Bottom"], reg["Right"], reg["Top"])
        new = None
        if reg["Name"] in REGION_SET:
            new = REGION_SET[reg["Name"]]
        else:
            for r, dx, dy, only in moves:
                if r[0] <= reg["Left"] and reg["Right"] <= r[2] and r[1] <= reg["Bottom"] and reg["Top"] <= r[3]:
                    new = (reg["Left"] + dx, reg["Bottom"] + dy, reg["Right"] + dx, reg["Top"] + dy)
                    break
        if new is None:
            continue
        reg["Left"], reg["Bottom"], reg["Right"], reg["Top"] = new
        pat = "new Rectangle(%s)" % ", ".join("%gf" % v for v in old)
        if pat not in cs:
            out["problems"].append("region %s not found in Regions.g.cs" % reg["Name"])
        cs = cs.replace(pat, "new Rectangle(%s)" % ", ".join("%gf" % v for v in new))
        if not check:
            with open(p, "w", encoding="utf-8-sig" if bom else "utf-8") as fh:
                fh.write(json.dumps(reg, indent=2, ensure_ascii=False))
        names.append(reg["Name"])
    if not check:
        open(REGIONS_CS, "w", encoding="utf-8").write(cs)
    out["regions"] = names
    return out


# ------------------------------------------------------------------ shapes
def island(t, rect, sdf, floor_tex, floor_h, beach=220, shallow_ring=0, protect_land=True, ford=None):
    """corners in rect: land where sdf < 0, a beach band, shallow water out to shallow_ring, deeper beyond (only
    where the corner is sea now -- existing land is never lowered). ford(x, y) < 0: shallow water."""
    for i, j in t.corner_range(rect):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        is_sea = c["IsWater"] and c["Height"] < 0.3 or c["IsBoundary"]
        d = sdf(x, y)
        if d < 0:
            if protect_land and not is_sea:
                continue
            t.land(i, j, floor_h(x, y, d), floor_tex(x, y, d))
        elif ford and ford(x, y) < 0:
            if is_sea:
                t.water(i, j, 0.12 + 0.06 * math.sin(x / 180.0) * math.cos(y / 210.0), "Zsan")
        elif d < beach + shallow_ring and is_sea:
            k = d / float(beach + shallow_ring)
            t.water(i, j, 0.18 - 0.62 * k, "Zsan")


def jungle_tex(n):
    return lambda x, y, d: "Zsan" if d > -170 else ("Vgrt" if n(x, y) > 0.1 else ("Lgrd" if n(x, y) > -0.35 else "Zdrg"))


def run_naga(t):
    """Zin-Azshari onto The Abyss's block; the old Nazjatar sea (block and shallows) becomes deep -- the Echo Isles
    build in it afterwards; Kezan's own shallows and the Maelstrom's ring (the new Abyss) stay"""
    t.paste(NAZJATAR, 0, SWAP_DY)
    for i, j in t.corner_range(OLD_NAZ_SEA):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        if c["IsBoundary"] or KEZAN_SHORE(x, y) or RING_SW(x, y):
            continue
        if inside(NAZJATAR, x, y) or (c["IsWater"] and c["Height"] < 0.3):
            t.deep(i, j)


def channel(t, points, width):
    """shallow water along a path (sea corners only)"""
    f = path(points, width)
    xs, ys = [p[0] for p in points], [p[1] for p in points]
    rect = (int(min(xs) - width) // TILE * TILE, int(min(ys) - width) // TILE * TILE,
            int(max(xs) + width) // TILE * TILE + TILE, int(max(ys) + width) // TILE * TILE + TILE)
    for i, j in t.corner_range(rect):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        if f(x, y) < 0 and c["IsWater"] and not c["IsBoundary"] and c["Height"] < 0.3:
            t.water(i, j, 0.1 + 0.05 * math.sin(x / 150.0), "Zsan")


def run_naga_links(t):
    """Zin-Azshari's block keeps the sea-walk chain: a shallow channel to the Maelstrom's ring, and deep water parts
    it from the Azshara coast (its western shallows touched them)"""
    for rect in ZIN_GAPS:
        for i, j in t.corner_range(rect):
            c = t.corner(i, j)
            if c["IsWater"] and not c["IsBoundary"] and c["Height"] < 0.3:
                t.deep(i, j)
    channel(t, ZIN_CHANNEL, 520)


def run_zandalar(t):
    t.fill_deep(ZANDALAR)
    for cx, cy in t.cell_range(ZANDALAR):
        t.C[cy * t.PW + cx] = 10
        t.sm["Cells"][cy * t.PW + cx] = 0
    t.paste(ZANDALAR, ZAN_DX, ZAN_DY)
    # the pasted block keeps its own pathing (doodads baked in): only the strip it left is re-pathed
    x0, y0, x1, y1 = ZANDALAR
    t.changed -= set(t.corner_range((x0 + ZAN_DX, y0 + ZAN_DY, x1 + ZAN_DX, y1 + ZAN_DY)))


def run_echo(t, dd):
    n = Noise(31, 260)
    isles = union(*[disc(x, y, r) for x, y, r in DARKSPEAR])
    spite = disc(*SPITESCALE)
    blood = disc(*BLOODTALON)
    pier = disc(ECHO_PIER[0], ECHO_PIER[1], 420)

    def sdf(x, y):
        if pier(x, y) < 0:
            return 999.0
        return min(isles(x, y), spite(x, y), blood(x, y)) + 70 * n(x, y)
    fords = union(*[path(f, 400) for f in ECHO_FORDS])

    def floor_h(x, y, d):
        rise = min(1.0, -d / 500.0)
        h = 0.42 + 0.5 * rise + 0.15 * n(x * 1.7, y * 1.7)
        if spite(x, y) < 0 and y > SPITESCALE[1] + 120:   # Spitescale's rocky north rim
            h += 0.35 * rise
        return h
    island(t, ECHO_RECT, sdf, jungle_tex(n), floor_h, beach=200, shallow_ring=180, ford=fords)
    r = random.Random(32)
    for x, y in pts_on_land(t, ECHO_RECT, sdf, inner=180):
        if r.random() < 0.06:
            dd.add("Terrain_Layout_0851.json", "D07A" if r.random() < 0.6 else "D079", x + r.uniform(-30, 30),
                   y + r.uniform(-30, 30), scale=r.uniform(0.8, 1.1), variation=0)
            t.bake(x, y, 2, 2, 78)
        elif spite(x, y) < -150 and y > SPITESCALE[1] and r.random() < 0.05:
            dd.add("Terrain_Layout_0851.json", "ZRrs", x, y, scale=r.uniform(0.8, 1.2), variation=r.randrange(4))
            t.bake(x, y, 4, 4, 78)


def run_telabim(t, dd):
    n = Noise(41, 300)
    cx, cy = TELABIM
    body = union(disc(cx, cy, 700), disc(cx - 330, cy + 330, 440), disc(cx + 380, cy - 300, 420))
    sdf = lambda x, y: body(x, y) + 80 * n(x, y)
    fords = union(*[path(f, 560) for f in TELABIM_FORDS])

    def floor_h(x, y, d):
        return 0.45 + 0.55 * min(1.0, -d / 600.0) + 0.18 * n(x * 1.6, y * 1.6)
    island(t, TELABIM_RECT, sdf, jungle_tex(n), floor_h, beach=220, shallow_ring=240, ford=fords)
    r = random.Random(42)
    for x, y in pts_on_land(t, TELABIM_RECT, sdf, inner=200):
        if math.hypot(x - cx, y - cy) < 380:
            continue          # the CP's clearing
        if r.random() < 0.13:
            dd.add("Terrain_Layout_0851.json", "D07A" if r.random() < 0.5 else "D079", x + r.uniform(-30, 30),
                   y + r.uniform(-30, 30), scale=r.uniform(0.8, 1.15), variation=0)
            t.bake(x, y, 2, 2, 78)


def pts_on_land(t, rect, sdf, inner):
    out = []
    for i, j in t.corner_range(rect):
        x, y = t.cxy(i, j)
        if sdf(x, y) < -inner and (i, j) in t.changed and not t.corner(i, j)["IsWater"]:
            out.append((x, y))
    return out


def run_grow(t, dd, rect, blobs, ways, floor_texs, wall_tex, protect_rects, fname, seed):
    """void -> land (cliff level 2), rock (level 3) around it, a void ring on the rect border; the corners of the
    existing land are kept except where a way is cut through its rim"""
    n = Noise(seed, 320)
    open_ = union(*[disc(x, y, r) for x, y, r in blobs])
    way = union(*[path(w, 720) for w in ways])
    x0, y0, x1, y1 = rect
    for i, j in t.corner_range(rect):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        d_open = open_(x, y) + 110 * n(x, y)
        d_way = way(x, y)
        old_land = not c["IsBoundary"]
        if old_land and d_way >= 0:
            continue
        if old_land and d_way < 0 and any(inside(r, x, y) for r in protect_rects) and c["CliffLevel"] == 2 \
                and c["Height"] < 2.5:
            continue          # the existing floor the way starts on stays
        border = x in (x0, x1) or y in (y0, y1)
        if border and not old_land:
            continue          # stays void
        if d_open < 0 or d_way < 0:
            h = 0.6 + 0.18 * n(x * 1.5, y * 1.5)
            v = n(x * 0.8 + 999, y * 0.8)
            t.land(i, j, h, floor_texs[0] if v > 0.15 else (floor_texs[1] if v > -0.3 else floor_texs[2]))
        elif d_open < 520 or d_way < 360:
            rise = min(1.0, min(d_open, d_way + 160) / 520.0)
            t.land(i, j, 0.55 + 0.9 * rise + 0.3 * n(x * 1.7, y * 1.7), wall_tex, level=3)
    r = random.Random(seed + 1)
    sdf = lambda x, y: min(open_(x, y) + 110 * n(x, y), way(x, y))
    for x, y in pts_on_land(t, rect, sdf, inner=60):
        if sdf(x, y) > -260 and r.random() < 0.14:
            typ = r.choice(["D05D", "BRrs", "D05F"] if fname.endswith("AQ.json") else ["D05D", "D03G", "D05F"])
            dd.add(fname, typ, x + r.uniform(-25, 25), y + r.uniform(-25, 25), scale=r.uniform(0.9, 1.3),
                   variation=r.randrange(3))
            t.bake(x, y, 4, 4, 78)
        elif r.random() < 0.025:
            dd.add(fname, "B01R" if fname.endswith("AQ.json") else "D074", x, y, scale=r.uniform(0.8, 1.1), variation=0)


# ------------------------------------------------------------------ Un'Goro and the Veil of Uldum
def rim_d(x, y):
    """~ distance outside Un'Goro's ellipse (negative inside); the rim is -RIM_W <= d < 0"""
    dx, dy = (x - UNGORO[0]) / UNGORO_R[0], (y - UNGORO[1]) / UNGORO_R[1]
    return (math.hypot(dx, dy) - 1) * min(UNGORO_R)


def rim_point(angle, d):
    a = math.radians(angle)
    s = 1 + d / min(UNGORO_R)
    return UNGORO[0] + UNGORO_R[0] * s * math.cos(a), UNGORO[1] + UNGORO_R[1] * s * math.sin(a)


def rim_tangent(angle):
    a = math.radians(angle)
    tx, ty = -UNGORO_R[0] * math.sin(a), UNGORO_R[1] * math.cos(a)
    k = math.hypot(tx, ty)
    return tx / k, ty / k


def on_rim(x, y, margin=0):
    return -RIM_W - margin <= rim_d(x, y) < margin


def in_pass(x, y):
    d = rim_d(x, y)
    if abs(d + RIM_W / 2) > RIM_W / 2 + 140:
        return None
    for name, a in UNGORO_PASSES.items():
        px, py = rim_point(a, -RIM_W / 2)
        tx, ty = rim_tangent(a)
        if abs((x - px) * tx + (y - py) * ty) < PASS_HALF and math.hypot(x - px, y - py) < RIM_W + 300:
            return name
    return None


def pass_footprint(x, y):
    """the cleared way through a pass: across the rim and 200 beyond each side (the south side's tree wall)"""
    d = rim_d(x, y)
    if not -RIM_W - 200 <= d <= 200:
        return None
    for name, a in UNGORO_PASSES.items():
        px, py = rim_point(a, -RIM_W / 2)
        tx, ty = rim_tangent(a)
        if abs((x - px) * tx + (y - py) * ty) < PASS_HALF - 32 and math.hypot(x - px, y - py) < RIM_W + 400:
            return name
    return None


def clear_passes(t):
    """doodads (trees, rocks) in a pass's footprint go; the footprint's cells are re-pathed from the ground
    (after repath_changed)"""
    removed = 0
    d = os.path.join(MAP, "Doodads")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        items = load(p)
        keep = [o for o in items if not pass_footprint(o["Position"]["X"], o["Position"]["Y"])]
        if len(keep) != len(items):
            removed += len(items) - len(keep)
            save(p, keep)
    return removed


def repath_passes(t):
    R = max(UNGORO_R) + 600
    n = 0
    for cx, cy in t.cell_range((int(UNGORO[0] - R), int(UNGORO[1] - R), int(UNGORO[0] + R), int(UNGORO[1] + R))):
        x, y = MINX + cx * CELL + 16, MINY + cy * CELL + 16
        if pass_footprint(x, y):
            k = cy * t.PW + cx
            t.C[k] = t.cell_value2(cx, cy)
            t.sm["Cells"][k] = 0
            n += 1
    return n


def run_ungoro(t, dd):
    """the rim: every level-2 corner in the band becomes rock (cliff level 3), except in the passes; five LTrc across
    each pass on the rim's middle line"""
    n = Noise(71, 240)
    R = max(UNGORO_R) + RIM_W + 256
    rect = (int(UNGORO[0] - R) // TILE * TILE, int(UNGORO[1] - R) // TILE * TILE,
            int(UNGORO[0] + R) // TILE * TILE, int(UNGORO[1] + R) // TILE * TILE)
    raised = 0
    for i, j in t.corner_range(rect):
        x, y = t.cxy(i, j)
        d = rim_d(x, y)
        if not on_rim(x, y) or in_pass(x, y):
            continue
        c = t.corner(i, j)
        if c["IsBoundary"] or c["CliffLevel"] != 2:
            continue
        mid = 1 - abs(d + RIM_W / 2) / (RIM_W / 2)
        t.land(i, j, 0.5 + 0.6 * mid + 0.25 * n(x, y), "Qrck" if n(x * 1.3 + 77, y * 1.3) > -0.2 else "Arck", level=3)
        raised += 1
    rocks = []
    for name, a in UNGORO_PASSES.items():
        px, py = rim_point(a, -RIM_W / 2)
        tx, ty = rim_tangent(a)
        for k in (-256, -128, 0, 128, 256):
            x, y = px + tx * k, py + ty * k
            dd.add(SEALS_FILE, "LTrc", x, y, scale=1.2, rot=0.0, variation=(k // 128) % 6)
            rocks.append((x, y))
    return raised, rocks


def run_veil(t, dd):
    """the Veil of Uldum: BZv0 every 128 along the line, where the ground is walkable (or next to it)"""
    pts = [rim_point(VEIL_RIM_ANGLE, -RIM_W * 0.4)] + VEIL_LINE
    out = []
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        L = math.hypot(bx - ax, by - ay)
        for k in range(int(L // 128) + 1):
            x, y = ax + (bx - ax) * k * 128 / L, ay + (by - ay) * k * 128 / L
            if any(t.walkable(x + ox, y + oy) for ox in (-96, 0, 96) for oy in (-96, 0, 96)):
                out.append((x, y))
    for x, y in out:
        dd.add(SEALS_FILE, VEIL_TYPE, x, y, scale=1.5, rot=0.0, variation=0)
    return out


def write_veil_type():
    p = os.path.join(MAP, "DestructableData", VEIL_TYPE + ".json")
    data = {"OldId": "LTrc", "NewId": VEIL_TYPE, "Unk": [0], "Modifications": [
        {"Id": "bnam", "Type": 3, "Value": "Veil of Uldum"},
        {"Id": "bsuf", "Type": 3, "Value": "(the titans' cloak)"},
        {"Id": "bfil", "Type": 3, "Value": VEIL_MODEL},
        {"Id": "bvar", "Value": 1},
        {"Id": "bshd", "Type": 3, "Value": ""},
        {"Id": "bmis", "Type": 2, "Value": 1.5},
        {"Id": "bmas", "Type": 2, "Value": 1.5}]}
    with open(p, "w", encoding="utf-8") as f:
        f.write(json.dumps(data, indent=2, ensure_ascii=False))


def rim_creeps(check):
    """creeps standing where the rim rises step inward (onto the crater's floor, 160 inside the rim); a building or a
    CP there is a problem (the ellipse must pass outside it)"""
    problems, moved = [], 0
    d = os.path.join(MAP, "Units")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        items = load(p)
        changed = False
        for o in items:
            q = o["Position"]
            if not on_rim(q["X"], q["Y"], 96) or in_pass(q["X"], q["Y"]):
                continue
            typ = code(o["TypeId"])
            ud = os.path.join(MAP, "UnitData", typ + ".json")
            old_id = load(ud).get("OldId", "") if os.path.exists(ud) else typ
            if o.get("OwnerId") == 24 and old_id != "ncop":      # a creep (Neutral Hostile, not a CP)
                k = (min(UNGORO_R) - RIM_W - 160) / min(UNGORO_R)
                dx, dy = (q["X"] - UNGORO[0]) / UNGORO_R[0], (q["Y"] - UNGORO[1]) / UNGORO_R[1]
                r = math.hypot(dx, dy)
                q["X"] = round(UNGORO[0] + UNGORO_R[0] * dx / r * k, 1)
                q["Y"] = round(UNGORO[1] + UNGORO_R[1] * dy / r * k, 1)
                moved += 1
                changed = True
                print("  creep %s steps off the rim to %d, %d" % (typ, q["X"], q["Y"]))
            else:
                problems.append("unit %s (%s) at %d, %d stands on Un'Goro's rim" % (typ, old_id, q["X"], q["Y"]))
        if changed and not check:
            save(p, items)
    return problems, moved


def snap_units(t, rect):
    """units in rect standing on unwalkable cells (The Abyss's hydras in the ring) step to the nearest walkable spot"""
    moved = 0
    d = os.path.join(MAP, "Units")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        items = load(p)
        changed = False
        for o in items:
            q = o["Position"]
            if not inside(rect, q["X"], q["Y"]) or t.walkable(q["X"], q["Y"]):
                continue
            best = None
            for oy in range(-480, 481, 32):
                for ox in range(-480, 481, 32):
                    if all(t.walkable(q["X"] + ox + a, q["Y"] + oy + b) for a in (-48, 48) for b in (-48, 48)):
                        if best is None or ox * ox + oy * oy < best[0]:
                            best = (ox * ox + oy * oy, ox, oy)
            if best:
                q["X"], q["Y"] = round(q["X"] + best[1], 1), round(q["Y"] + best[2], 1)
                moved += 1
                changed = True
        if changed:
            save(p, items)
    return moved


def lift_rim_doodads(t):
    """doodads standing on the raised rim: their height follows the new ground; units there are reported"""
    problems, lifted = [], 0
    for sub in ("Doodads", "Units"):
        d = os.path.join(MAP, sub)
        for f in sorted(os.listdir(d)):
            p = os.path.join(d, f)
            items = load(p)
            changed = False
            for o in items:
                q = o["Position"]
                if not on_rim(q["X"], q["Y"], 96) or in_pass(q["X"], q["Y"]):
                    continue
                if sub == "Units":
                    problems.append("unit %s at %d, %d stands on Un'Goro's rim" % (code(o["TypeId"]), q["X"], q["Y"]))
                    continue
                z = round(t.ground_z(q["X"], q["Y"]), 3)
                if abs(z - q["Z"]) > 8:
                    q["Z"] = z
                    lifted += 1
                    changed = True
            if changed:
                save(p, items)
    return lifted, problems


# ------------------------------------------------------------------ checks
def walk_bfs(t, x, y, limit=6_000_000):
    w = t.PW
    s = ((int(y) - MINY) // CELL) * w + (int(x) - MINX) // CELL
    if t.C[s] & 0x02:
        return None
    seen = {s}
    q = deque([s])
    while q and len(seen) < limit:
        k = q.popleft()
        for nk in (k + 1, k - 1, k + w, k - w):
            if nk not in seen and 0 <= nk < len(t.C) and not t.C[nk] & 0x02:
                seen.add(nk)
                q.append(nk)
    return seen


def cell_of(x, y, w):
    return ((int(y) - MINY) // CELL) * w + (int(x) - MINX) // CELL


def patch_geography(t, rects, refs):
    """the landmass grid (128-unit tiles) of the changed areas: a tile with at least 8 walkable cells takes the letter
    of the reference point its cells reach (refs: [(x, y, letter)]), else '.'"""
    src = open(GEO_CS, encoding="utf-8").read()
    m = re.search(r'Grid =\s*"([^"]*)"', src)
    g = list(m.group(1))
    gw = 416
    comp = {}
    for x, y, letter in refs:
        seen = walk_bfs(t, x, y)
        if seen is None:
            raise SystemExit("reference %s at %d, %d is not walkable" % (letter, x, y))
        for k in seen:
            comp.setdefault(k, letter)
    changed = 0
    for rect in rects:
        x0, y0, x1, y1 = rect
        for j in range((y0 - MINY) // TILE, (y1 - MINY) // TILE):
            for i in range((x0 - MINX) // TILE, (x1 - MINX) // TILE):
                letters = {}
                for cy in range(j * 4, j * 4 + 4):
                    for cx in range(i * 4, i * 4 + 4):
                        k = cy * t.PW + cx
                        if not t.C[k] & 0x02:
                            letters[comp.get(k, "?")] = letters.get(comp.get(k, "?"), 0) + 1
                walkable = sum(letters.values())
                new = "."
                if walkable >= 8:
                    best = max(letters, key=letters.get)
                    new = best if best != "?" else g[j * gw + i]
                if g[j * gw + i] != new:
                    g[j * gw + i] = new
                    changed += 1
    src = src[:m.start(1)] + "".join(g) + src[m.end(1):]
    open(GEO_CS, "w", encoding="utf-8").write(src)
    return changed


def main(check):
    if os.path.exists(MARK):
        print("layout_0851: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    t = Layout()
    dd = Doodads(t)
    abyss_only = lambda sub, typ: sub == "Units" or typ in ABYSS_DOODADS   # noqa: E731
    moves = [(NAZJATAR, 0, SWAP_DY, None), (ABYSS, ABYSS_DX, ABYSS_DY, abyss_only), (ZANDALAR, ZAN_DX, ZAN_DY, None)]
    objs = move_objects(moves, check=True)
    print("moves: %d doodads, %d units, %d doodads in the way, regions %s" % (
        objs["doodads"], objs["units"], objs["removed"], ", ".join(objs["regions"]) or "-"))
    rim_units, rim_moves = rim_creeps(check=True)
    for p in objs["problems"] + rim_units:
        print("  PROBLEM: " + p)
    if objs["problems"] or rim_units:
        return 1
    if check:
        return 0
    run_naga(t)
    run_naga_links(t)
    run_zandalar(t)
    move_objects(moves, check=False)
    run_echo(t, dd)
    run_telabim(t, dd)
    run_grow(t, dd, AQ_RECT, AQ_BLOBS, AQ_WAYS, ("Zsan", "Bflr", "Odtr"), "Bdrh", [(-24192, -20480, -18944, -19712)],
             "Terrain_Layout_0851_AQ.json", 51)
    run_grow(t, dd, BE_RECT, BE_BLOBS, BE_WAYS, ("Gsqd", "Qrck", "cJc2"), "Nrck",
             [(-28416, -14336, -26112, -13440), (-28416, -10400, -24576, -9600)],
             "Terrain_Layout_0851_BE.json", 61)
    rim_creeps(check=False)
    cleared = clear_passes(t)
    raised, rocks = run_ungoro(t, dd)
    cells = t.repath_changed()
    cells += repath_passes(t)
    veil = run_veil(t, dd)        # on the final pathing
    write_veil_type()
    t.save()
    dd.save()
    lifted, _ = lift_rim_doodads(t)
    snapped = snap_units(t, (ABYSS_SPOT[0] - 1200, ABYSS_SPOT[1] - 1200, ABYSS_SPOT[0] + 1200, ABYSS_SPOT[1] + 1200))
    print("  The Abyss: %d units stepped onto walkable water" % snapped)
    if not os.path.exists(MARK):
        save(MARK, [])
    # report: who walks where now
    w = t.PW

    def near(x, y, r=900):
        best = None
        for dy in range(-r, r + 1, 32):
            for dx in range(-r, r + 1, 32):
                if not t.C[cell_of(x + dx, y + dy, w)] & 0x02 and (best is None or dx * dx + dy * dy < best[0]):
                    best = (dx * dx + dy * dy, x + dx, y + dy)
        return best[1:] if best else (x, y)

    def blocked_cells(points, half=64):
        out = set()
        for x, y in points:
            for oy in range(-half, half, 32):
                for ox in range(-half, half, 32):
                    out.add(cell_of(x + ox + 16, y + oy + 16, w))
        return out

    def walk(x, y, closed):
        s = cell_of(*near(x, y), w)
        seen, q = {s}, deque([s])
        while q:
            k = q.popleft()
            for nk in (k + 1, k - 1, k + w, k - w):
                if nk not in seen and not t.C[nk] & 0x02 and nk not in closed:
                    seen.add(nk)
                    q.append(nk)
        return seen

    def reach(a, b, closed=frozenset()):
        return cell_of(*near(*b), w) in walk(a[0], a[1], closed)
    rock_cells, veil_cells = blocked_cells(rocks), blocked_cells(veil)
    sealed = rock_cells | veil_cells
    zin, mael = (-3840, 1920), (512, -2304)
    durotar, sen = (-9120, -2848), (-8832, -4928)
    kezan, alcaz, gadgetzan, zandalar = (-960, -7180), (-5700, -7100), (-9500, -13500), (-1728, -15616)
    tanaris, silithus, ruins, uldum, lost_city = (-11290, -15090), (-17150, -13330), (-18050, -16000), \
        (-14592, -17400), (-12300, -19800)
    ungoro = (-13900, -14100)
    checks = {
        "Zin-Azshari reaches the Maelstrom": reach(zin, mael),
        "The Abyss (new spot) reaches the Maelstrom": reach(ABYSS_SPOT, mael),
        "Zin-Azshari does NOT reach Durotar": not reach(zin, durotar),
        "The Abyss does NOT reach the Echo Isles": not reach(ABYSS_SPOT, (-7424, -5376)),
        "The Abyss does NOT reach Kezan": not reach(ABYSS_SPOT, kezan),
        "Spitescale Cove reaches Sen'jin": reach(SPITESCALE[:2], sen),
        "Bloodtalon Shore reaches Sen'jin": reach(BLOODTALON[:2], sen),
        "Tel'Abim reaches Alcaz Isle": reach(TELABIM, alcaz),
        "Tel'Abim reaches Kezan": reach(TELABIM, kezan),
        "Tel'Abim reaches Zandalar": reach(TELABIM, zandalar),
        "AQ's new land reaches the Temple": reach((-22600, -21900), (-22784, -16448)),
        "Black Empire reaches the Nerubian Tunnels": reach((-26900, -11300), (-27300, -15500)),
        "Un'Goro closed: not to Silithus / Tanaris / Uldum": not any(
            reach(ungoro, p, sealed) for p in (silithus, tanaris, uldum)),
        "Un'Goro open: to Silithus, Tanaris and Uldum": all(
            reach(ungoro, p, veil_cells) for p in (silithus, tanaris, uldum)),
        "Uldum closed: not to Tanaris / Ruins / Silithus": not any(
            reach(uldum, p, sealed) for p in (tanaris, ruins, silithus)),
        "Uldum reaches the Lost City": reach(uldum, lost_city, sealed),
        "veil gone: Uldum reaches Tanaris": reach(uldum, tanaris, rock_cells),
        "Silithus still reaches Tanaris (around)": reach(silithus, tanaris, sealed),
    }
    walk_d = {}
    for name, (a_, b_) in {"Tel'Abim -> Gadgetzan": (TELABIM, gadgetzan),
                           "Silithus -> Tanaris (sealed)": (silithus, tanaris),
                           "Bloodtalon Shore -> Kezan": (BLOODTALON[:2], kezan)}.items():
        s = cell_of(*near(*a_), w)
        tgt = cell_of(*near(*b_), w)
        dist, q = {s: 0}, deque([s])
        while q:
            k = q.popleft()
            if k == tgt:
                break
            for nk in (k + 1, k - 1, k + w, k - w):
                if nk not in dist and not t.C[nk] & 0x02 and nk not in sealed:
                    dist[nk] = dist[k] + 1
                    q.append(nk)
        walk_d[name] = dist.get(tgt, -1) * CELL
    letter_ref = [(*near(-9120, -2848), "B"), (*near(-3776 + ZAN_DX, -15488 + ZAN_DY), "B"), (*near(*zin), "E"),
                  (*near(*mael), "E")]
    geo = patch_geography(t, [ZANDALAR, (ZANDALAR[0] + ZAN_DX, ZANDALAR[1] + ZAN_DY, ZANDALAR[2] + ZAN_DX,
                                          ZANDALAR[3] + ZAN_DY), TELABIM_RECT, ECHO_RECT, OLD_NAZ_SEA, NAZJATAR,
                                ABYSS, KEZAN_RECT], letter_ref)
    print("layout_0851: %d corners changed, %d cells re-pathed, geography tiles %d" % (len(t.changed), cells, geo))
    print("  Un'Goro: %d rim corners raised, %d rocks in %d passes (%d doodads cleared), %d rim doodads lifted; "
          "veil: %d blockers" % (raised, len(rocks), len(UNGORO_PASSES), cleared, lifted, len(veil)))
    print("  new doodads: " + ", ".join("%s %d" % (f, len(v)) for f, v in dd.files.items()))
    for k, v in checks.items():
        print("  %-52s %s" % (k, "ok" if v else "FAILED"))
    for k, v in walk_d.items():
        print("  walk %-40s %d" % (k, v))
    return 0 if all(checks.values()) else 1


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
