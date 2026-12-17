"""0.85.2 (maintainer's playtest of 0.85.1, 2026-12-16): fixes to the new layout -- one-shot, terrain and doodads.

  python3 tools/shattered-legacies/terrain/layout_0852.py           do it (refuses when already done)
  python3 tools/shattered-legacies/terrain/layout_0852.py --check   report only (nothing written)

Needs git: the Un'Goro and shallow-water fixes compare with the map BEFORE 0.85.1 (commit BEFORE below).

1. UN'GORO: the 0.85.1 rock rim (cliff level 3, paved rock textures) did not fit the crater and looked wrong. The rim's
   terrain, pathing, shadows and the heights of the doodads on it go back to the map before 0.85.1; the gaps in the
   crater's own wall are closed with the crater's own trees (Ashenvale canopy / ruins canopy / Ashenvale trees) and
   Felwood rocks -- the wall Un'Goro already has. The passes (cleared in 0.85.1) and their rocks stay.
2. ZIN-AZSHARI's shallows were a 28 x 28 tile block with straight edges and the channel to the Maelstrom a raised
   sand ridge (water level 1 on a sea that uses level -1). Now a rounded shallow area round the ruins and a channel in
   the Maelstrom's own style: water level -1, the ring's ground mix (sand, dark grass, rock, dirt), seaweed, shells,
   clams and coral; the rest of the block is deep sea (doodads standing there go).
3. THE NEW SHALLOWS OF 0.85.1 (Tel'Abim, the Echo Isles' fords): the coast's ground mix and a gentler depth instead of
   bare sand, some seaweed and shells.
4. TEL'ABIM: the rocks that stood on the CP move off it; a banana export yard (crates, barrels) by the CP.
5. THE VAULT OF Y'SHAARJ: the way in from the Black Empire's old land is cleared (chain fences, mushroom trees and
   walls stood in it, a 64-wide gap was left) and an archway marks it; the Vault becomes an Old God's tomb (a Maw of
   Madness behind a silithid circle, obelisks, pillars, glow, smog and mist -- Ny'alotha's own assets).
6. KITH'IX'S DELVE: the seal of the Nerubian Tunnels moves from Ahn'Qiraj's west wall to the tunnel behind the Ruins
   of Azj'Aqir -- Ahn'Qiraj and the Black Empire meet in the tunnels' north half from the start (Terrain/Seals.cs).
7. THE TITAN CONSTRUCTS: the Throne of the Four Winds and the Vortex Pinnacle get guards (Neutral Hostile) -- a Siege
   Golem and three Arcane Golems each, the constructs Ahn'Qiraj's Temple already has; they keep the Veil of Uldum
   (Terrain/UldumVeil.cs: Ahn'Qiraj holding both CPs breaks it). Units/Uldum_TitanGuards.json.
"""
import json
import math
import os
import random
import subprocess
import sys
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import layout_0851 as L0851  # noqa: E402
from terrain_081 import MINX, MINY, TILE, CELL, MAP, ROOT, Noise, Doodads, disc, path, union, load, save, code  # noqa: E402

MARK = os.path.join(MAP, "Doodads", "Terrain_Layout_0852.json")
BEFORE = "22d27b79"          # the map before 0.85.1
DD_FILE = "Terrain_Layout_0852.json"

# 1. Un'Goro
UNGORO_RECT = (-15360, -15744, -12160, -11392)
WALL_TREES = [("D06M", 0.55), ("D079", 0.25), ("D015", 0.2)]
# 2. Zin-Azshari: shallow ellipse round the ruins (the gate, the CP, the mosaic circle inside) + the channel east
ZIN_C, ZIN_R = (-3900.0, 2050.0), (1450.0, 1130.0)
ZIN_TOP = 3150                # the islet north of it (whose shallows reach Azshara) stays out of reach
ZIN_RECT = (-5632, 128, -1792, 3712)
RING_TEX = [("Zsan", 0.45), ("Zdrg", 0.21), ("Qrck", 0.18), ("Ndrt", 0.1), ("Lgrd", 0.06)]
COAST_TEX = [("Zsan", 0.5), ("Zdrg", 0.18), ("Lgrd", 0.17), ("Qrck", 0.15)]
SEA_DECO = [("ZWsw", 0.35, (2.6, 3.6)), ("ZOsh", 0.3, (0.9, 1.1)), ("ZWcl", 0.25, (0.9, 1.1)), ("D076", 0.1, (0.9, 1.1))]
# 3. the shallows 0.85.1 made
NEW_SHALLOW_RECTS = [L0851.TELABIM_RECT, L0851.ECHO_RECT]
# 4. Tel'Abim
TELABIM = L0851.TELABIM
# 5. the Vault of Y'Shaarj
VAULT = (-25600.0, -11550.0)
VAULT_WAY = [(-26700, -8900), (-26720, -9600), (-26800, -10450)]
VAULT_WAY_W = 320
KEEP_IN_WAY = {"D02Y", "D00D", "D05R"}      # smog, mist, glow: no pathing
# 7. titan constructs: CP, the side the way comes from (degrees), guards
GUARD_SITES = [((-16320.0, -20992.0), 340), ((-10560.0, -22208.0), 150)]
GUARDS = ["nsgg", "narg", "narg", "narg"]
GUARD_FILE = "Uldum_TitanGuards.json"
# 6. Kith'ix's Delve -> behind the Ruins of Azj'Aqir
OLD_SEAL = (-24640, -18368, -24512, -17472)  # seven LTrc at x -24576 (Dungeon_NerubianTunnels.json)
NEW_SEAL_Y = -26000.0
NEW_SEAL_X = [-25432.0, -25304.0, -25176.0, -25048.0, -24920.0, -24792.0]


def git_json(rel):
    raw = subprocess.check_output(["git", "-C", ROOT, "show", "%s:%s" % (BEFORE, rel)], stderr=subprocess.DEVNULL)
    return json.loads(raw.decode("utf-8-sig"))


def pick(r, table):
    x = r.random() * sum(w for _, w, *rest in table)
    for row in table:
        x -= row[1]
        if x <= 0:
            return row
    return table[-1]


def tex_by_noise(t, n, x, y, table):
    """a stable texture choice from noise (neighbouring corners alike, patches instead of salt and pepper)"""
    v = (n(x, y) + 1) / 2
    acc = 0.0
    for name, w in table:
        acc += w
        if v <= acc:
            return t.tex[name]
    return t.tex[table[-1][0]]


def each_doodad(fn):
    """fn(file, items) -> new items or None (unchanged)"""
    d = os.path.join(MAP, "Doodads")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        items = load(p)
        out = fn(f, items)
        if out is not None:
            save(p, out)


# ------------------------------------------------------------------ 1. Un'Goro
def run_ungoro(t, dd, old_env, old_pm, old_sm):
    restored = 0
    for i, j in t.corner_range(UNGORO_RECT):
        k = j * t.W + i
        cur, old = t.T[k], old_env["TerrainTiles"][k]
        if old is None:
            continue
        if cur["CliffLevel"] == 3 and old["CliffLevel"] == 2:
            t.T[k] = json.loads(json.dumps(old))
            restored += 1
    cells = 0
    for cx, cy in t.cell_range(UNGORO_RECT):
        x, y = MINX + cx * CELL + 16, MINY + cy * CELL + 16
        if L0851.pass_footprint(x, y):
            continue
        k = cy * t.PW + cx
        if t.C[k] != old_pm["Cells"][k]:
            t.C[k] = old_pm["Cells"][k]
            t.sm["Cells"][k] = old_sm["Cells"][k]
            cells += 1
    # the doodads 0.85.1 lifted onto the rim: their old heights
    old_z = {}
    for f in os.listdir(os.path.join(MAP, "Doodads")):
        try:
            items = git_json("mapdata/WarcraftLegacies/Doodads/" + f)
        except subprocess.CalledProcessError:
            continue
        for o in items:
            q = o["Position"]
            if L0851.inside(UNGORO_RECT, q["X"], q["Y"]):
                old_z[(o["TypeId"], round(q["X"], 1), round(q["Y"], 1))] = q["Z"]
    lowered = [0]

    def fix(f, items):
        changed = False
        for o in items:
            q = o["Position"]
            z = old_z.get((o["TypeId"], round(q["X"], 1), round(q["Y"], 1)))
            if z is not None and abs(z - q["Z"]) > 1:
                q["Z"] = z
                lowered[0] += 1
                changed = True
        return items if changed else None
    each_doodad(fix)
    # the crater's own wall closes its gaps: trees (and some rocks) on every walkable spot of the old rim band
    r = random.Random(852)
    planted = 0
    R = max(L0851.UNGORO_R) + 120
    y = L0851.UNGORO[1] - R
    while y < L0851.UNGORO[1] + R:
        x = L0851.UNGORO[0] - R
        while x < L0851.UNGORO[0] + R:
            px, py = x + r.uniform(-24, 24), y + r.uniform(-24, 24)
            if L0851.on_rim(px, py, 32) and not L0851.pass_footprint(px, py) and not L0851.in_pass(px, py) \
                    and any(t.walkable(px + a, py + b) for a in (-48, 0, 48) for b in (-48, 0, 48)):
                if r.random() < 0.14:
                    dd.add(DD_FILE, "CRrk", px, py, scale=r.uniform(1.1, 1.5), variation=r.randrange(6))
                else:
                    typ = pick(r, WALL_TREES)[0]
                    dd.add(DD_FILE, typ, px, py, scale=r.uniform(0.85, 1.1), variation=0)
                t.bake(px, py, 4, 4, 78)
                planted += 1
            x += 112
        y += 112
    return restored, cells, lowered[0], planted


# ------------------------------------------------------------------ 2. Zin-Azshari
def zin_sdf():
    n = Noise(85, 380)
    chan = path(L0851.ZIN_CHANNEL + [(-1350, 560)], 430)

    def f(x, y):
        if y > ZIN_TOP or x < -5376:
            return 999.0
        dx, dy = (x - ZIN_C[0]) / ZIN_R[0], (y - ZIN_C[1]) / ZIN_R[1]
        e = (math.hypot(dx, dy) - 1) * min(ZIN_R)
        return min(e, chan(x, y)) + 150 * n(x, y)
    return f


def run_zin(t, dd):
    sdf = zin_sdf()
    nd, nt = Noise(86, 300), Noise(87, 260)
    shallow, deepened = 0, 0
    deep_corners = set()
    for i, j in t.corner_range(ZIN_RECT):
        x, y = t.cxy(i, j)
        c = t.corner(i, j)
        if c["IsBoundary"] or not c["IsWater"]:
            continue
        depth = c["WaterHeight"] - c["Height"]
        if x > -2100 and y < 900 and c["WaterHeight"] == -1:
            continue                                  # the ring itself
        if sdf(x, y) < 0:
            if c["WaterHeight"] == -1 and 0.7 <= depth < 1.12:
                continue                              # Nazjatar's own ruins floor stays
            c["WaterHeight"] = -1
            c["Height"] = -1 - (0.9 + 0.12 * nd(x, y))
            c["Texture"] = tex_by_noise(t, nt, x, y, RING_TEX)
            t.changed.add((i, j))
            shallow += 1
        elif depth < 1.12 or c["WaterHeight"] != 1:
            t.deep(i, j)
            deep_corners.add((i, j))
            deepened += 1

    def drop(f, items):
        if f == DD_FILE:
            return None
        keep = [o for o in items if (int((o["Position"]["X"] - MINX + TILE / 2) // TILE),
                                     int((o["Position"]["Y"] - MINY + TILE / 2) // TILE)) not in deep_corners]
        return keep if len(keep) != len(items) else None
    removed_before = sum(len(load(os.path.join(MAP, "Doodads", f))) for f in os.listdir(os.path.join(MAP, "Doodads")))
    each_doodad(drop)
    removed = removed_before - sum(len(load(os.path.join(MAP, "Doodads", f)))
                                   for f in os.listdir(os.path.join(MAP, "Doodads")))
    # the channel's sea floor: seaweed, shells, clams, coral
    r = random.Random(853)
    deco = 0
    chan = path(L0851.ZIN_CHANNEL + [(-1350, 560)], 380)
    for i, j in t.corner_range((-3900, 200, -1400, 1900)):
        x, y = t.cxy(i, j)
        if chan(x, y) < 0 and r.random() < 0.16:
            typ, _, (s0, s1) = pick(r, SEA_DECO)
            dd.add(DD_FILE, typ, x + r.uniform(-50, 50), y + r.uniform(-50, 50), scale=r.uniform(s0, s1),
                   variation=r.randrange(2))
            deco += 1
    return shallow, deepened, removed, deco


# ------------------------------------------------------------------ 3. the new shallows of 0.85.1
def run_new_shallows(t, dd, old_env):
    nd, nt = Noise(88, 340), Noise(89, 240)
    r = random.Random(854)
    n, deco = 0, 0
    for rect in NEW_SHALLOW_RECTS:
        for i, j in t.corner_range(rect):
            k = j * t.W + i
            c, old = t.T[k], old_env["TerrainTiles"][k]
            if not c["IsWater"] or c["WaterHeight"] != 1 or c == old:
                continue
            depth = c["WaterHeight"] - c["Height"]
            if not 0.6 <= depth < 1.12:
                continue
            x, y = t.cxy(i, j)
            # gentler: 0.72 .. 1.0 by noise (stays walkable shallow), the coast's ground mix
            c["Height"] = 1 - (0.86 + 0.13 * nd(x, y))
            c["Texture"] = tex_by_noise(t, nt, x, y, COAST_TEX)
            t.changed.add((i, j))
            n += 1
            if r.random() < 0.05:
                typ, _, (s0, s1) = pick(r, SEA_DECO[:3])
                dd.add(DD_FILE, typ, x + r.uniform(-50, 50), y + r.uniform(-50, 50), scale=r.uniform(s0, s1) * 0.8,
                       variation=r.randrange(2))
                deco += 1
    return n, deco


# ------------------------------------------------------------------ 4. Tel'Abim
def run_telabim(t, dd):
    moved = [0]
    cx, cy = TELABIM

    def fix(f, items):
        changed = False
        for o in items:
            q = o["Position"]
            d = math.hypot(q["X"] - cx, q["Y"] - cy)
            if d < 330 and code(o["TypeId"]) not in ("D07A", "D079"):
                a = math.atan2(q["Y"] - cy, q["X"] - cx) if d > 1 else 2.4
                q["X"], q["Y"] = round(cx + math.cos(a) * (d + 380), 1), round(cy + math.sin(a) * (d + 380), 1)
                q["Z"] = round(t.ground_z(q["X"], q["Y"]), 3)
                moved[0] += 1
                changed = True
        return items if changed else None
    each_doodad(fix)
    # the banana export yard: south-east of the CP, by the ford to Kezan / Zandalar
    yard = [("YOec", 300, -230, 1.0, 0.3), ("YOec", 360, -170, 0.9, 1.1), ("YOec", 250, -300, 0.95, 2.0),
            ("D04C", 410, -250, 1.0, 0.0), ("D04C", 330, -330, 0.9, 1.4), ("YOec", -280, 250, 0.95, 0.7),
            ("D04C", -340, 200, 0.95, 2.2), ("YOec", -230, 320, 0.9, 1.8)]
    for typ, ox, oy, sc, rot in yard:
        x, y = cx + ox, cy + oy
        if t.walkable(x, y):
            dd.add(DD_FILE, typ, x, y, scale=sc, rot=rot)
            t.bake(x, y, 2, 2, 78)
    return moved[0], len(yard)


# ------------------------------------------------------------------ 5. the Vault of Y'Shaarj
def run_vault(t, dd):
    way = path(VAULT_WAY, VAULT_WAY_W)
    removed = [0]

    def fix(f, items):
        keep = [o for o in items if not (way(o["Position"]["X"], o["Position"]["Y"]) < 60
                                         and code(o["TypeId"]) not in KEEP_IN_WAY)]
        if len(keep) != len(items):
            removed[0] += len(items) - len(keep)
            return keep
        return None
    each_doodad(fix)
    cleared = 0
    xs, ys = [p[0] for p in VAULT_WAY], [p[1] for p in VAULT_WAY]
    rect = (int(min(xs) - VAULT_WAY_W), int(min(ys) - VAULT_WAY_W), int(max(xs) + VAULT_WAY_W),
            int(max(ys) + VAULT_WAY_W))
    for ccx, ccy in t.cell_range(rect):
        x, y = MINX + ccx * CELL + 16, MINY + ccy * CELL + 16
        if way(x, y) < 0:
            k = ccy * t.PW + ccx
            v = t.cell_value2(ccx, ccy)
            if v != t.C[k]:
                t.C[k] = v
                t.sm["Cells"][k] = 0
                cleared += 1
    # the tomb: an archway at the way's end, a silithid circle under the CP, the Maw of Madness behind it,
    # obelisks and pillars round it, glow / smog / mist
    vx, vy = VAULT
    r = random.Random(855)
    placed = 0

    def put(typ, x, y, sc, rot, bake=0):
        nonlocal placed
        dd.add(DD_FILE, typ, x, y, scale=sc, rot=rot)
        if bake:
            t.bake(x, y, bake, bake, 78)
        placed += 1
    ex, ey = VAULT_WAY[-1]
    put("D05M", ex, ey + 40, 1.1, 1.57)                         # Archway Silithid over the way's end
    put("D05N", vx, vy, 1.6, 0.0)                               # Silithid Circle (no pathing) under the CP
    put("D05P", vx + 120, vy - 560, 1.3, 1.9, bake=6)           # Maw of Madness: the dead god below
    for k in range(7):
        a = math.radians(200 + k * 40)
        put("D05D", vx + math.cos(a) * 720, vy + math.sin(a) * 620, r.uniform(0.9, 1.1), a + 1.57, bake=3)
    for a_deg in (150, 30):
        a = math.radians(a_deg)
        put("D05J", vx + math.cos(a) * 430, vy + math.sin(a) * 380, 1.0, a, bake=3)
    for k in range(6):
        a = r.uniform(0, 6.28)
        d = r.uniform(200, 650)
        put(r.choice(["D05R", "D02Y", "D00D"]), vx + math.cos(a) * d, vy + math.sin(a) * d, r.uniform(1.2, 1.8), 0.0)
    for k in range(4):
        a = math.radians(r.uniform(180, 360))
        put("D03G", vx + math.cos(a) * 900, vy + math.sin(a) * 800, r.uniform(0.8, 1.0), r.uniform(0, 6.28), bake=3)
    return removed[0], cleared, placed


# ------------------------------------------------------------------ 6. Kith'ix's Delve
def run_seal(dd):
    p = os.path.join(MAP, "Doodads", "Dungeon_NerubianTunnels.json")
    items = load(p)
    keep = [o for o in items if not (code(o["TypeId"]) == "LTrc" and L0851.inside(OLD_SEAL, o["Position"]["X"],
                                                                                   o["Position"]["Y"]))]
    gone = len(items) - len(keep)
    save(p, keep)
    for k, x in enumerate(NEW_SEAL_X):
        dd.add("Dungeon_NerubianTunnels.json", "LTrc", x, NEW_SEAL_Y, scale=1.2, rot=0.0, variation=k % 6)
    return gone, len(NEW_SEAL_X)


def run_guards(t):
    """four constructs per site on open ground 300..520 from the CP, fanned towards the way in"""
    out, n = [], 0
    base = 1 + max(o["CreationNumber"] for f in os.listdir(os.path.join(MAP, "Units"))
                   for o in load(os.path.join(MAP, "Units", f)))
    for (cx, cy), facing in GUARD_SITES:
        spots = []
        for k in range(-30, 31, 4):
            a = math.radians(facing + k * 4)
            for d in (380, 330, 450, 520):
                x, y = cx + math.cos(a) * d, cy + math.sin(a) * d
                if all(t.walkable(x + ox, y + oy) for ox in (-64, 64) for oy in (-64, 64)):
                    spots.append((x, y, a))
                    break
        picked = []
        for x, y, a in spots:
            if all(math.hypot(x - px, y - py) > 150 for px, py, _ in picked):
                picked.append((x, y, a))
            if len(picked) == len(GUARDS):
                break
        for (x, y, a), typ in zip(picked, GUARDS):
            tid = int.from_bytes(typ.encode("latin1"), "little")
            out.append({"TypeId": tid, "Variation": 0,
                        "Position": {"X": round(x, 3), "Y": round(y, 3), "Z": round(t.ground_z(x, y), 3)},
                        "Rotation": round((a + math.pi) % (2 * math.pi), 6), "Scale": {"X": 1, "Y": 1, "Z": 1},
                        "SkinId": tid, "Flags": 2, "OwnerId": 24, "Unk1": 0, "Unk2": 0, "HP": -1, "MP": -1,
                        "MapItemTableId": -1, "ItemTableSets": [], "GoldAmount": 0, "TargetAcquisition": -2,
                        "HeroLevel": 1, "HeroStrength": 0, "HeroAgility": 0, "HeroIntelligence": 0,
                        "InventoryData": [], "AbilityData": [], "RandomDataMode": -1, "CustomPlayerColorId": -1,
                        "WaygateDestinationRegionId": -1, "CreationNumber": base + n})
            n += 1
    save(os.path.join(MAP, "Units", GUARD_FILE), out)
    return n


def apply_bakes(t):
    for k, v in t.baked.items():
        t.C[k] = v
        t.sm["Cells"][k] = 0
    return len(t.baked)


# ------------------------------------------------------------------ checks
def checks(t):
    w = t.PW

    def cell(x, y):
        return ((int(y) - MINY) // CELL) * w + (int(x) - MINX) // CELL

    def near(x, y, r=600):
        best = None
        for dy in range(-r, r + 1, 32):
            for dx in range(-r, r + 1, 32):
                if not t.C[cell(x + dx, y + dy)] & 0x02 and (best is None or dx * dx + dy * dy < best[0]):
                    best = (dx * dx + dy * dy, x + dx, y + dy)
        return best[1:] if best else (x, y)

    seals = []
    for f in (L0851.SEALS_FILE, "Dungeon_NerubianTunnels.json"):
        for o in load(os.path.join(MAP, "Doodads", f)):
            if code(o["TypeId"]) in ("LTrc", "BZv0"):
                seals.append((code(o["TypeId"]), o["Position"]["X"], o["Position"]["Y"], f))

    def blocked(kinds):
        out = set()
        for typ, x, y, f in seals:
            if (typ, f) in kinds or (typ, None) in kinds:
                for oy in range(-64, 64, 32):
                    for ox in range(-64, 64, 32):
                        out.add(cell(x + ox + 16, y + oy + 16))
        return out

    def reach(a, b, closed=frozenset()):
        s, tgt = cell(*near(*a)), cell(*near(*b))
        seen, q = {s}, deque([s])
        while q:
            k = q.popleft()
            if k == tgt:
                return True
            for nk in (k + 1, k - 1, k + w, k - w):
                if nk not in seen and not t.C[nk] & 0x02 and nk not in closed:
                    seen.add(nk)
                    q.append(nk)
        return False
    south = blocked({("LTrc", L0851.SEALS_FILE), ("BZv0", L0851.SEALS_FILE)})
    veil = blocked({("BZv0", L0851.SEALS_FILE)})
    tunnels = blocked({("LTrc", "Dungeon_NerubianTunnels.json")})
    ungoro, silithus, tanaris, uldum = (-13900, -14100), (-17150, -13330), (-11290, -15090), (-14592, -17400)
    zin, mael = (-3840, 1920), (512, -2304)
    return {
        "Un'Goro closed: not to Silithus / Tanaris / Uldum": not any(reach(ungoro, p, south)
                                                                    for p in (silithus, tanaris, uldum)),
        "Un'Goro open: to Silithus, Tanaris and Uldum": all(reach(ungoro, p, veil) for p in (silithus, tanaris, uldum)),
        "Uldum closed: not to Tanaris / Silithus": not any(reach(uldum, p, south) for p in (tanaris, silithus)),
        "Zin-Azshari reaches the Maelstrom": reach(zin, mael),
        "Zin-Azshari reaches the Nazjatar gate (mosaic circle)": reach(zin, (-4556, 1159)),
        "Zin-Azshari does NOT reach Durotar / Azshara": not reach(zin, (-9120, -2848)) and not reach(zin, (-6800, 2500)),
        "Tel'Abim reaches Alcaz Isle, Kezan and Zandalar": all(reach(TELABIM, p) for p in
                                                              ((-5700, -7100), (-960, -7180), (-1728, -15616))),
        "Spitescale / Bloodtalon reach Sen'jin": reach(L0851.SPITESCALE[:2], (-8832, -4928))
        and reach(L0851.BLOODTALON[:2], (-8832, -4928)),
        "Twilight Landing reaches the Vault (through the way)": reach((-24272, -9032), VAULT),
        "Ahn'Qiraj reaches the Ruins of Azj'Aqir (seal stands)": reach((-23500, -17900), (-27050, -25500), tunnels),
        "the Black Empire reaches Kith'ix's Delve (seal stands)": reach((-26900, -11300), (-26620, -17916), tunnels),
        "the seal closes the Gilded Gate": not reach((-27050, -25500), (-25150, -31250), tunnels),
    }


def main(check):
    if os.path.exists(MARK):
        print("layout_0852: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    if not os.path.exists(os.path.join(MAP, "Doodads", "Terrain_Layout_0851.json")):
        print("layout_0852: needs the 0.85.1 layout (layout_0851.py) first")
        return 1
    if check:
        print("layout_0852: would fix Un'Goro, Zin-Azshari, the new shallows, Tel'Abim, the Vault, Kith'ix's seal")
        return 0
    old_env = git_json("mapdata/WarcraftLegacies/Environment.json")
    old_pm = git_json("mapdata/WarcraftLegacies/PathingMap.json")
    old_sm = git_json("mapdata/WarcraftLegacies/ShadowMap.json")
    t = L0851.Layout()
    dd = Doodads(t)
    ung = run_ungoro(t, dd, old_env, old_pm, old_sm)
    zin = run_zin(t, dd)
    sh = run_new_shallows(t, dd, old_env)
    tel = run_telabim(t, dd)
    vault = run_vault(t, dd)
    seal = run_seal(dd)
    guards = run_guards(t)
    cells = t.repath_changed()
    # re-pathing a coast tile from its corners drops the 0.85.1 trees' baked pathing there: keep it
    kept = 0
    for rect in NEW_SHALLOW_RECTS + [ZIN_RECT]:
        for ccx, ccy in t.cell_range(rect):
            k = ccy * t.PW + ccx
            if t.snap_C[k] == 78 and t.C[k] in (64, 72):
                t.C[k] = 78
                kept += 1
    baked = apply_bakes(t)
    t.save()
    dd.save()
    if not os.path.exists(MARK):   # dd.save() wrote it (an empty marker only if nothing was placed)
        save(MARK, [])
    print("layout_0852:")
    print("  Un'Goro: %d rim corners and %d cells back to before 0.85.1, %d doodads lowered, %d trees / rocks close "
          "the gaps" % ung)
    print("  Zin-Azshari: %d corners to the ring's shallow style, %d to deep sea, %d doodads in the deep removed, "
          "%d sea-floor doodads" % zin)
    print("  new shallows (Tel'Abim, Echo Isles): %d corners re-textured / gentler, %d sea-floor doodads" % sh)
    print("  Tel'Abim: %d doodads off the CP, %d crates / barrels" % tel)
    print("  the Vault: %d doodads cleared from the way, %d cells re-pathed, %d tomb doodads" % vault)
    print("  Kith'ix's seal: %d rocks removed at Ahn'Qiraj's wall, %d placed behind the Ruins of Azj'Aqir" % seal)
    print("  titan constructs: %d guards at the Throne of the Four Winds and the Vortex Pinnacle" % guards)
    print("  re-pathed cells %d, baked cells %d, tree pathing kept on %d coast cells" % (cells, baked, kept))
    t2 = L0851.Layout()
    ok = True
    for k, v in checks(t2).items():
        print("  %-60s %s" % (k, "ok" if v else "FAILED"))
        ok = ok and v
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
