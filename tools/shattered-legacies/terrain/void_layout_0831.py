"""0.83.1 (maintainer's 0.83.0 playtest): Deadmines arena + fence, Nerubian Tunnels seal, Grizzlemaw stump.

ONE-SHOT (refuses if Doodads/Terrain_Void_0831.json exists). Run from the repo root:
  python3 tools/shattered-legacies/terrain/void_layout_0831.py

Changes (PathingMap.json and Doodads only -- Environment.json is not touched):
  1. Deadmines Arena (bigger): Doodads/Dungeon_Deadmines_Arena_0814.json is rebuilt on
     x = [-28288 .. -26944], y = [17792 .. 18432] (was [-28288 .. -27520] x [17792 .. 18304]): 7 D05B pieces on the
     north and south walls (pitch 192), 4 on the west wall, 3 on the east wall around a 128-unit doorway
     (y = 18112 .. 18240), DOcp corner posts, YOlp lantern posts + LOtz torches at the doorway, the corner props of
     0.83.0. The rock, pathing blocker and props of Dungeon_Deadmines.json that stand in the new floor are removed.
     Old baked wall cells (74) go back to the terrain's pathing; the new walls are baked (74, 2 cells thick); the
     floor is unbuildable (72) so nobody builds inside. DeadminesArena.cs carries the same rectangle.
  2. Deadmines / Ironclad fence: the fence row at y = 19840 is closed at both ends -- YTpc ground pathing blockers at
     x = -26752 (west end) and -25600 / -25472 / -25344 (east end) and a fence piece (NOfl) over the east gap.
  3. Nerubian Tunnels -> Azjol-Nerub: a second seal, four rocks (LTrc, 128 apart) across the tunnel's mouth at
     x = -23936, y = -31072 .. -31456 (Doodads/Dungeon_NerubianTunnels.json). Terrain/Seals.cs keeps them
     invulnerable until Ahn'Qiraj's "The Sundered Tunnels" opens both seals.
  4. Grizzlemaw: the dead huge tree (B00W, the stump) that 0.83.0 deleted from Doodads/5120_18432.json is back at its
     exact spot (5216, 18592); the Grizzlemaw unit stands on it, invisible (QuestGrizzlemaw.cs).
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from terrain_081 import Terrain, Doodads, load, save, MINX, MINY, CELL, MAP, ROOT  # noqa: E402

MARK = os.path.join(MAP, "Doodads", "Terrain_Void_0831.json")
ARENA_FILE = "Dungeon_Deadmines_Arena_0814.json"
X0, Y0, X1, Y1 = -28288, 17792, -26944, 18432          # the arena's walls (centre lines)
DOOR_Y0, DOOR_Y1 = 18112, 18240                         # the doorway in the east wall
REMOVE_DEADMINES = {42939, 42940, 42941, 42942, 42944}  # DRrk, YTpc, 2x LOth, GPsh on the new floor
GRIZZLEMAW = {
    "TypeId": 1462775874, "Variation": 0, "Position": {"X": 5216, "Y": 18592, "Z": 201.0592},
    "Rotation": 4.86336, "Scale": {"X": 5.0000024, "Y": 5.0000024, "Z": 5.0000024}, "SkinId": 1462775874,
    "State": 6, "Life": 0, "MapItemTableId": -1, "ItemTableSets": [], "CreationNumber": 2890,
}


def cells(rect):
    x0, y0, x1, y1 = rect
    for cy in range((y0 - MINY) // CELL, (y1 - MINY) // CELL):
        for cx in range((x0 - MINX) // CELL, (x1 - MINX) // CELL):
            yield cx, cy


def arena(t, dd):
    # old walls (0.83.0) and the new floor: terrain pathing, unbuildable
    restored = 0
    for cx, cy in cells((X0 - 32, Y0 - 32, X1 + 32, Y1 + 32)):
        k = cy * t.PW + cx
        if t.C[k] in (64, 72, 74):
            v = t.cell_value(cx, cy)
            if v == 64:
                t.C[k] = 72
                restored += 1
    # the new walls
    baked = 0
    for rect in ((X0 - 32, Y1 - 32, X1 + 32, Y1 + 32), (X0 - 32, Y0 - 32, X1 + 32, Y0 + 32),
                 (X0 - 32, Y0 - 32, X0 + 32, Y1 + 32), (X1 - 32, Y0 - 32, X1 + 32, DOOR_Y0),
                 (X1 - 32, DOOR_Y1, X1 + 32, Y1 + 32)):
        for cx, cy in cells(rect):
            k = cy * t.PW + cx
            if t.C[k] in (64, 72):
                t.C[k] = 74
                baked += 1

    # doodads: the arena file is rebuilt, the old floor's clutter goes
    save(os.path.join(MAP, "Doodads", ARENA_FILE), [])
    dm = os.path.join(MAP, "Doodads", "Dungeon_Deadmines.json")
    items = load(dm)
    kept = [d for d in items if d["CreationNumber"] not in REMOVE_DEADMINES]
    removed = len(items) - len(kept)
    save(dm, kept)

    pieces = 0
    for y in (Y1, Y0):
        for i in range(7):
            dd.add(ARENA_FILE, "D05B", X0 + 96 + 192 * i, y, scale=1.0, rot=1.5708)
            pieces += 1
    for ym in (17872, 18032, 18192, 18352):
        dd.add(ARENA_FILE, "D05B", X0, ym, scale=1.0, rot=0.0)
        pieces += 1
    for ym, sc in ((17872, 1.0), (18016, 0.9), (18336, 0.9)):
        dd.add(ARENA_FILE, "D05B", X1, ym, scale=sc, rot=0.0)
        pieces += 1
    for x, y in ((X0, Y1), (X1, Y1), (X0, Y0), (X1, Y0)):
        dd.add(ARENA_FILE, "DOcp", x, y, scale=1.1, rot=0.0)
        pieces += 1
    for gy in (DOOR_Y0 - 12, DOOR_Y1 + 12):
        dd.add(ARENA_FILE, "YOlp", X1, gy, scale=1.0, rot=0.0)
        dd.add(ARENA_FILE, "LOtz", X1 + 44, gy, scale=1.0, rot=0.0)
        pieces += 2
    props = [
        ("D04C", -28208, 18356, 1.0, 0.4), ("D04C", -28148, 18372, 0.9, 1.2), ("YOec", -28224, 18292, 0.95, 0.2),
        ("DOmc", -28196, 17868, 1.0, 0.6), ("D04C", -28116, 17848, 1.0, 2.1),
        ("LOwp", -27040, 18368, 1.0, 4.71), ("LOam", -27124, 18368, 1.0, 4.71),
        ("DOme", -27040, 17864, 1.0, 2.5), ("YOec", -27124, 17852, 0.95, 1.4), ("D04C", -27008, 17916, 0.9, 0.9),
        ("DZv6", -26880, 18352, 0.85, 0.0), ("DZv6", -26880, 17872, 0.85, 0.0), ("D04C", -26880, 17816, 0.95, 1.8),
    ]
    for cid, x, y, sc, rot in props:
        dd.add(ARENA_FILE, cid, x, y, scale=sc, rot=rot)
        pieces += 1
    return restored, baked, removed, pieces


def fence(dd):
    f = "Dungeon_Deadmines.json"
    for x in (-26752, -25600, -25472, -25344):
        dd.add(f, "YTpc", x, 19840, scale=1.0, rot=4.712389)
    dd.add(f, "NOfl", -25408, 19893, scale=1.3, rot=4.712389)
    return 5


def tunnel_seal(dd):
    for y in (-31072, -31200, -31328, -31456):
        dd.add("Dungeon_NerubianTunnels.json", "LTrc", -23936, y, scale=1.0, rot=None)
    return 4


def grizzlemaw():
    p = os.path.join(MAP, "Doodads", "5120_18432.json")
    items = load(p)
    if any(d["CreationNumber"] == GRIZZLEMAW["CreationNumber"] for d in items):
        return 0
    items.insert(3, GRIZZLEMAW)  # its old place in the file (0.82.1): the file is as it was before 0.83.0
    save(p, items)
    return 1


def run():
    if os.path.exists(MARK):
        print("void_layout_0831: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    t = Terrain()
    dd = Doodads(t)
    restored, baked, removed, pieces = arena(t, dd)
    fences = fence(dd)
    rocks = tunnel_seal(dd)
    stump = grizzlemaw()
    save(os.path.join(MAP, "PathingMap.json"), t.pm)
    dd.save()
    save(MARK, [])
    print("void_layout_0831 complete:")
    print("  Deadmines arena: %d floor cells reset (unbuildable), %d wall cells baked, %d old doodads removed, "
          "%d pieces placed" % (restored, baked, removed, pieces))
    print("  Deadmines / Ironclad fence: %d pieces" % fences)
    print("  Nerubian Tunnels seal: %d rocks" % rocks)
    print("  Grizzlemaw stump restored: %d" % stump)
    return 0


if __name__ == "__main__":
    sys.exit(run())
