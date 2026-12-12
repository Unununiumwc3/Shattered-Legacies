"""0.83.0 (I20, I21, I27): Azjol-Nerub Gate Hall expansion + pathing cleanup, Deadmines Arena flat enclosure.

ONE-SHOT (refuses if Terrain_Void_0822.json exists). Run from repo root:
  python3 tools/shattered-legacies/terrain/void_layout_0822.py

Changes:
  1. Azjol-Nerub Gate Hall (I20):
     - Expand the north-east Gate Hall east by +1,280 into empty void (x1: -15232 -> -13952).
     - Keep Sapphiron's gate at (-15620, -24930) (rune door -15620, -25200).
     - Shift the 10-doodad Icecrown Glacier wall assembly (cn 44527..44536 in Dungeon_AzjolNerub_0813.json)
       east by +1,840 to (-14340, -24960) (rune door -14340, -25200, arrival -14340, -25456 — 1,280 apart).
  2. Azjol-Nerub Runtime Pathing Cleanup (I27):
     - Remove all leftover 24p invisible pathing blockers (B011, B009, YTpc, YTpb) from Dungeon_AzjolNerub.json.
     - Open the three clogged passages (Middle North -> Spider Throne, West North -> Upper Hall, East Arch -> Gate Hall)
       and remove the old closed 24p gate ITtg (cn=43546) & visual-only passage rubble (ISrb/ISa1).
     - Bake pathing (74) under remaining solid blocking doodads (IOob, NRwr, IOsl, IRgc) on walkable floor in
       Azjol-Nerub and Nerubian Tunnels so no asset looks closed while remaining walkable.
  3. Deadmines Arena Enclosure (I21):
     - Restore old void_layout_0814.py baked cells back to walkable where terrain is walkable.
     - Replace Dungeon_Deadmines_Arena_0814.json with a straight, closed, flat-ground enclosure on
       x = [-28288 .. -27520], y = [17792 .. 18304] (CliffLevel 2, delta-H <= 0.4) built from thick D05B
       Wooden Walls end-to-end (pitch 192 E-W, 160 N-S), 4 DOcp corner posts, a clean 128-unit east doorway
       (y = 17984..18112) flanked by YOlp lantern posts + LOtz torches, and barrels/crates/mine carts/racks
       inside the corners, with exact synced 74 baked pathing cells.
  4. Update Ai/AiGeography.cs landmass 'Z' cells for the expanded Azjol-Nerub Gate Hall.
"""
import json
import math
import os
import re
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import void_layout_0811 as v11  # noqa: E402
import void_layout_0812 as v12  # noqa: E402
from terrain_081 import Terrain, Doodads, Noise, box, union, load, save, MINX, MINY, TILE, CELL, MAP, ROOT  # noqa: E402

MARK = os.path.join(MAP, "Doodads", "Terrain_Void_0822.json")
GEO_CS = v12.GEO_CS

AZJOL_RECT = (-23168, -31744, -13952, -24704)
HALL_EXPAND = (-16640, -26240, -14080, -24832)
ICECROWN_DX = 1840.0
ICECROWN_CNS = set(range(44527, 44537))  # 44527..44536 in Dungeon_AzjolNerub_0813.json


def code(v):
    return struct.pack("<I", v).decode("latin1")


def expand_azjol_gate_hall(t):
    """Expand Azjol-Nerub Gate Hall east by +1,280 into empty void and shift the Icecrown wall assembly."""
    n1 = Noise(91, 260)
    # Match existing gate hall floor cliff level & height (sampled at -15872, -25472)
    si, sj = (-15872 - MINX) // TILE, (-25472 - MINY) // TILE
    lv = t.corner(si, sj)["CliffLevel"]
    h = t.corner(si, sj)["Height"]
    top = 3

    hall = box((HALL_EXPAND[0] + HALL_EXPAND[2]) / 2.0,
               (HALL_EXPAND[1] + HALL_EXPAND[3]) / 2.0,
               (HALL_EXPAND[2] - HALL_EXPAND[0]) / 2.0 - 128.0,
               (HALL_EXPAND[3] - HALL_EXPAND[1]) / 2.0 - 128.0,
               180.0)
    # Only touch the newly expanded eastern half + boundary overlap (-15616 .. -13952)
    rect = (-15616, -26496, AZJOL_RECT[2], AZJOL_RECT[3])
    t.changed = set()
    for i, j in t.corners(rect):
        x, y = t.cxy(i, j)
        e = min(AZJOL_RECT[2] - x, y - (-26496), AZJOL_RECT[3] - y)
        if e <= 0:
            t.set_void(i, j)
            continue
        if e <= TILE:
            t.set_floor(i, j, 1.0, "Nrck" if (i * 7 + j * 3) % 5 else "Isnw", level=min(top + 1, 6), cliff_tex="CNdi")
            continue
        d = hall(x, y) + 40 * n1(x, y)
        if d < 0:
            t.set_floor(i, j, h + 0.04 * n1(x * 1.3, y * 1.3),
                        "Idki" if n1(x, y) > -0.2 else "Isnw", level=lv, cliff_tex="CNdi")
        elif d < 420 or x >= -15360:
            t.set_floor(i, j, 0.9 + 0.25 * n1(x, y),
                        "Nrck" if n1(x * 1.7, y * 1.7) > -0.1 else "Isnw", level=min(top + 1, 6), cliff_tex="CNdi")
    v11.repath_changed(t, plateau_level=top + 1)

    # Shift the Icecrown Glacier wall assembly in Dungeon_AzjolNerub_0813.json by dx = +1840
    fn = os.path.join(MAP, "Doodads", "Dungeon_AzjolNerub_0813.json")
    items = load(fn)
    moved = 0
    for o in items:
        if o["CreationNumber"] in ICECROWN_CNS:
            sx, sy, sz = o["Position"]["X"], o["Position"]["Y"], o["Position"]["Z"]
            nx = sx + ICECROWN_DX
            # Keep same height relative to ground
            o["Position"]["X"] = round(nx, 2)
            moved += 1
    save(fn, items)
    return moved


def clean_azjol_pathing(t):
    """Remove 24p invisible blockers & passage clogs in Azjol-Nerub; bake remaining solid doodads."""
    fn = os.path.join(MAP, "Doodads", "Dungeon_AzjolNerub.json")
    items = load(fn)

    invis = {"B011", "B009", "YTpc", "YTpb"}
    passage_clogs = {"ITw0", "ITw1", "ITw2", "ITw3", "IRgc", "NRwr", "IOsl", "JOgr", "IOss", "ISrb", "ISa1",
                     "IOob", "IOpr", "CSbc", "D02F", "NRic", "IRcy", "B01C"}

    def in_cleared_passage(x, y):
        # 1. Middle North Passage -> Spider Throne / Upper Hall
        if -20550 <= x <= -19600 and -28300 <= y <= -27200:
            return True
        # 2. West North Passage -> Upper Hall west flank
        if -22350 <= x <= -21750 and -28150 <= y <= -27200:
            return True
        # 3. East Arch & Gate Hall Corridor Mouth
        if -18750 <= x <= -16900 and -30100 <= y <= -29250:
            return True
        return False

    kept = []
    removed = 0
    for o in items:
        cid = code(o["TypeId"])
        ox, oy = o["Position"]["X"], o["Position"]["Y"]
        cn = o["CreationNumber"]
        # Remove all invisible blockers
        if cid in invis:
            removed += 1
            continue
        # Remove closed 24p Frozen Throne gate sitting in the main hall, and IOob cn=43737 inside Brood Pit CP clearing
        if (cid == "ITtg" and cn == 43546) or cn == 43737:
            removed += 1
            continue
        # Remove passage-blocking walls/rocks/rubble in the 3 key passages
        if cid in passage_clogs and in_cleared_passage(ox, oy):
            removed += 1
            continue
        # Remove visual-only rubble piles (ISrb, ISa1) sitting on walkable floor so nothing looks blocked when walkable
        if cid in ("ISrb", "ISa1") and t.walkable(ox, oy):
            removed += 1
            continue
        kept.append(o)

    save(fn, kept)

    # Bake footprints for remaining solid blocking doodads on walkable floor in Azjol-Nerub & Nerubian Tunnels
    baked = 0
    bake_types = {"IOob": (2, 2), "NRwr": (4, 4), "IOsl": (2, 2), "IRgc": (4, 4)}
    for dfile in ("Dungeon_AzjolNerub.json", "Dungeon_AzjolNerub_0813.json", "Dungeon_NerubianTunnels_0813.json"):
        p = os.path.join(MAP, "Doodads", dfile)
        if not os.path.exists(p):
            continue
        for o in load(p):
            cid = code(o["TypeId"])
            if cid not in bake_types:
                continue
            ox, oy = o["Position"]["X"], o["Position"]["Y"]
            if not t.walkable(ox, oy):
                continue
            w, h = bake_types[cid]
            cx0 = int(round((ox - MINX) / CELL - w / 2.0))
            cy0 = int(round((oy - MINY) / CELL - h / 2.0))
            for cy in range(cy0, cy0 + h):
                for cx in range(cx0, cx0 + w):
                    if 0 <= cx < t.PW and 0 <= cy < t.PH:
                        k = cy * t.PW + cx
                        if t.C[k] in (64, 72, 8):
                            t.C[k] = 74
                            baked += 1
    return removed, baked


def rebuild_deadmines_arena(t, dd):
    """I21: Clear old 0.81.4 sloped fences & baked cells; place straight flat-ground D05B walls + props + pathing."""
    # 1. Restore old 0.81.4 baked 74 cells in the arena region back to terrain-computed pathing
    old_rect = (-28672, 17536, -27360, 18624)
    restored = 0
    for cy in range((old_rect[1] - MINY) // CELL, (old_rect[3] - MINY) // CELL):
        for cx in range((old_rect[0] - MINX) // CELL, (old_rect[2] - MINX) // CELL):
            k = cy * t.PW + cx
            if t.C[k] == 74:
                v = t.cell_value(cx, cy)
                if v in (64, 72, 8):
                    t.C[k] = v
                    restored += 1

    # Remove old Dungeon_Deadmines_Arena_0814.json file (we replace it cleanly)
    arena_fn = "Dungeon_Deadmines_Arena_0814.json"
    old_path = os.path.join(MAP, "Doodads", arena_fn)
    if os.path.exists(old_path):
        os.remove(old_path)

    # 2. Place flat-ground wooden palisade walls on x = [-28288 .. -27520], y = [17792 .. 18304]
    # D05B ("Wall Wooden"): 49.5 x 211.5 x 178.6, long axis along Y at rot=0.0, along X at rot=1.5708.
    # Ground is uniformly CliffLevel 2, Height 5.7..6.1 across this entire rectangle.
    pieces = 0
    # North wall (y = 18304) & South wall (y = 17792): 4x D05B each at pitch 192 (piece length 211.5 -> seamless)
    for y_wall in (18304.0, 17792.0):
        for x_mid in (-28192.0, -28000.0, -27808.0, -27616.0):
            dd.add(arena_fn, "D05B", x_mid, y_wall, scale=1.0, rot=math.pi / 2.0)
            pieces += 1

    # West wall (x = -28288): 3x D05B at pitch 160 (solid flat-ground backstop behind Brutus)
    for y_mid in (17888.0, 18048.0, 18208.0):
        dd.add(arena_fn, "D05B", -28288.0, y_mid, scale=1.0, rot=0.0)
        pieces += 1

    # East wall (x = -27520): 2x D05B leaving a clean 128-unit entrance gap at y = [17984 .. 18112]
    dd.add(arena_fn, "D05B", -27520.0, 17888.0, scale=0.90, rot=0.0)
    dd.add(arena_fn, "D05B", -27520.0, 18208.0, scale=0.90, rot=0.0)
    pieces += 2

    # 4 closed corner chain posts
    for cx_p, cy_p in ((-28288.0, 18304.0), (-27520.0, 18304.0), (-28288.0, 17792.0), (-27520.0, 17792.0)):
        dd.add(arena_fn, "DOcp", cx_p, cy_p, scale=1.1, rot=0.0)
        pieces += 1

    # Entrance gate posts & glowing torches flanking the 128-unit east doorway
    for gy in (17972.0, 18124.0):
        dd.add(arena_fn, "YOlp", -27520.0, gy, scale=1.0, rot=0.0)
        dd.add(arena_fn, "LOtz", -27476.0, gy, scale=1.0, rot=0.0)
        pieces += 2

    # Arena props tucked cleanly into the 4 inside corners & beside the outside entrance
    props = [
        # NW corner: barrels + crates
        ("D04C", -28208.0, 18228.0, 1.0, 0.4),
        ("D04C", -28148.0, 18244.0, 0.9, 1.2),
        ("YOec", -28224.0, 18164.0, 0.95, 0.2),
        # SW corner: mine cart + barrel
        ("DOmc", -28196.0, 17868.0, 1.0, 0.6),
        ("D04C", -28116.0, 17848.0, 1.0, 2.1),
        # NE corner: weapon & armor racks
        ("LOwp", -27616.0, 18240.0, 1.0, 4.71),
        ("LOam", -27700.0, 18240.0, 1.0, 4.71),
        # SE corner: empty mine cart + crates + barrel
        ("DOme", -27616.0, 17864.0, 1.0, 2.5),
        ("YOec", -27700.0, 17852.0, 0.95, 1.4),
        ("D04C", -27584.0, 17916.0, 0.9, 0.9),
        # Outside east wall flanks: barricades & barrel
        ("DZv6", -27456.0, 18224.0, 0.85, 0.0),
        ("DZv6", -27456.0, 17872.0, 0.85, 0.0),
        ("D04C", -27456.0, 17816.0, 0.95, 1.8),
    ]
    for cid, px, py, sc, rot in props:
        dd.add(arena_fn, cid, px, py, scale=sc, rot=rot)
        pieces += 1

    # 3. Bake exact 2-cell-thick (64-unit) unwalkable 74 wall strips, leaving doorway y = [17984 .. 18112] open
    baked = 0

    def bake_rect(x0, y0, x1, y1):
        nonlocal baked
        for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
            for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
                k = cy * t.PW + cx
                if t.C[k] in (64, 72, 8):
                    t.C[k] = 74
                    baked += 1

    bake_rect(-28320, 18272, -27488, 18336)  # North wall
    bake_rect(-28320, 17760, -27488, 17824)  # South wall
    bake_rect(-28320, 17760, -28256, 18336)  # West wall
    bake_rect(-27552, 17760, -27488, 17984)  # East wall (south of gap)
    bake_rect(-27552, 18112, -27488, 18336)  # East wall (north of gap)
    return restored, pieces, baked


def update_geography(t):
    """Sync Ai/AiGeography.cs 'Z' landmass cells for the expanded Azjol-Nerub Gate Hall."""
    src = open(GEO_CS, encoding="utf-8").read()
    m = re.search(r'Grid =\s*"([^"]*)"', src)
    g = list(m.group(1))
    gw = 416

    def walk_tile(i, j):
        return sum(1 for cy in range(j * 4, j * 4 + 4) for cx in range(i * 4, i * 4 + 4)
                   if not (t.C[cy * t.PW + cx] & 0x02)) >= 8

    a, b, c2, d = AZJOL_RECT
    changed = 0
    for j in range((b - MINY) // TILE, (d - MINY) // TILE):
        for i in range((a - MINX) // TILE, (c2 - MINX) // TILE):
            k = j * gw + i
            w = walk_tile(i, j)
            if g[k] == "Z" and not w:
                g[k] = "."
                changed += 1
            elif g[k] == "." and w:
                g[k] = "Z"
                changed += 1
    src = src[:m.start(1)] + "".join(g) + src[m.end(1):]
    open(GEO_CS, "w", encoding="utf-8").write(src)
    return changed


def main():
    if os.path.exists(MARK):
        print("void_layout_0822: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    t = Terrain()
    dd = Doodads(t)

    moved_door = expand_azjol_gate_hall(t)
    removed_az, baked_az = clean_azjol_pathing(t)
    restored_dm, pieces_dm, baked_dm = rebuild_deadmines_arena(t, dd)

    t.save()
    dd.save()
    save(MARK, [])

    t2 = Terrain()
    geo_changed = update_geography(t2)

    print("void_layout_0822 complete:")
    print("  I20 Azjol-Nerub Gate Hall expanded east (+1280), %d Icecrown door doodads shifted (+1840)" % moved_door)
    print("  I27 Azjol-Nerub cleaned: %d blockers/clogs removed, %d cells baked under solid doodads" % (removed_az, baked_az))
    print("  I21 Deadmines Arena rebuilt: %d old cells restored, %d wall/prop pieces placed, %d cells baked"
          % (restored_dm, pieces_dm, baked_dm))
    print("  AiGeography.cs: %d tiles updated" % geo_changed)
    return 0


if __name__ == "__main__":
    sys.exit(main())
