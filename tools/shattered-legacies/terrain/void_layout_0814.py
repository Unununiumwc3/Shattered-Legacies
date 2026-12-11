"""0.81.4 (maintainer, C3): the Deadmines Arena gets a real enclosure. ONE-SHOT, after void_layout_0813.py.

The arena in the Deadmines' south-west was an open floor with a row of fence EFFECTS (lying in the game). Now:
- village fences (doodads, "Fence Long" VOfl / "Fence Short" VOfs) close it on the north, south and east, standing
  upright; the map's west edge closes the fourth side;
- a small gap in the east fence is the only way in;
- Brutus (the Pit Champion) stands by the west hill (DeadminesArena.ArenaX / Y), the zone reaches from there to the
  east fence (the push-out zone, DeadminesArena.Zone*) -- ranged units outside cannot reach him (and their damage
  does not count: DeadminesArena);
- the fences block walking (their 8x2 / 4x2 cells baked into the pathing map: 74, unwalkable and unbuildable).

The same numbers are in src/.../Timelines/Factions/Defias/DeadminesArena.cs.

  python3 tools/shattered-legacies/terrain/void_layout_0814.py   (from the repo root)
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from terrain_081 import Terrain, Doodads, MAP, MINX, MINY, CELL  # noqa: E402

MARK = os.path.join(MAP, "Doodads", "Terrain_Void_0814.json")
FILE = "Dungeon_Deadmines_Arena_0814.json"

ZONE = (-28640, 17600, -27424, 18560)   # x0, y0, x1, y1: inside the fences (DeadminesArena.Zone*)
GAP = (18016, 18176)                     # the entrance in the east fence (y from .. to)
LONG, SHORT = 256, 128                   # VOfl: 8x2 cells, VOfs: 4x2 cells


def walkable(t, x, y):
    return t.walkable(x, y)


def fence_row(t, dd, cells, x0, x1, y, horizontal=True):
    """fences from x0 to x1 (along x, or along y when not horizontal) at the line y; long pieces, a short one to
    finish; skips pieces with no walkable ground under them (the map's edge closes it there)"""
    a = x0
    n = 0
    while a < x1 - 8:
        length = LONG if x1 - a >= LONG else SHORT
        mid = a + length / 2
        x, y_ = (mid, y) if horizontal else (y, mid)
        samples = [a + length * k / 4 for k in range(5)]
        if any(walkable(t, *((v, y) if horizontal else (y, v))) for v in samples):
            dd.add(FILE, "VOfl" if length == LONG else "VOfs", x, y_, scale=1.0, rot=0.0 if horizontal else 1.5708)
            w, h = (length // CELL, 2) if horizontal else (2, length // CELL)
            cx0 = int(round((x - MINX) / CELL - w / 2))
            cy0 = int(round((y_ - MINY) / CELL - h / 2))
            for cy in range(cy0, cy0 + h):
                for cx in range(cx0, cx0 + w):
                    cells.add(cy * t.PW + cx)
            n += 1
        a += length
    return n


def main():
    if os.path.exists(MARK):
        print("void_layout_0814: already applied (%s exists)" % os.path.relpath(MARK))
        return
    t = Terrain()
    dd = Doodads(t)
    cells = set()
    x0, y0, x1, y1 = ZONE
    n = fence_row(t, dd, cells, x0, x1, y1)                      # north
    n += fence_row(t, dd, cells, x0, x1, y0)                     # south
    n += fence_row(t, dd, cells, y0, GAP[0], x1, horizontal=False)   # east, below the gap
    n += fence_row(t, dd, cells, GAP[1], y1, x1, horizontal=False)   # east, above the gap
    for k in cells:
        if t.C[k] in (64, 72, 8):   # walkable land: a baked doodad (unwalkable, unbuildable)
            t.C[k] = 74
    dd.save()
    t.save()
    with open(MARK, "w", encoding="utf-8") as f:
        f.write("[]")
    print("void_layout_0814: the arena's fences -- %d pieces, %d pathing cells" % (n, len(cells)))


if __name__ == "__main__":
    main()
