"""0.83.2 (TODO C6 / N48, maintainer): flyers follow the ground -- no flying over water, cliffs or hills.

Every pathing cell that is UNWALKABLE (0x02: deep water, cliffs, hills, baked doodads) becomes UNFLYABLE too (0x04).
WC3's air pathing honours the unflyable flag like the map's edge, so flying units take the ground's ways (ramps,
bridges, shores) while combat stays as it is (they are still air units: ground melee cannot hit them, anti-air can,
Ensnare / Web pull them down). Forests stay open to flyers: trees are destructables, not pathing-map cells. Bridges
stay open: the map bakes them walkable.

The cells this tool marks carry the otherwise unused bit 0x10 as well, so they stay apart from the void (0xce = 206,
unwalkable + unflyable + unbuildable + 0x80) -- a cliff cell 0xca would otherwise become 0xce, the void's value.
  void           0xce (206)      cliff / hill 0xca -> 0xde (222)    baked doodad 0x4a (74) -> 0x5e (94)
  deep water     0x0a -> 0x1e    blighted cliff 0xea -> 0xfe
Tools that look for the void test `v & 0x16 == 0x06` (unwalkable + unflyable, no marker); `base(v)` gives a cell's
value without this tool's bits. terrain_081.save() applies the rule to every PathingMap.json a terrain tool writes.

Usage (repo root):
  python3 tools/shattered-legacies/terrain/unflyable.py           # apply (idempotent)
  python3 tools/shattered-legacies/terrain/unflyable.py --check   # every unwalkable cell is unflyable (exit 1 if not)
  python3 tools/shattered-legacies/terrain/unflyable.py --revert  # flyers fly everywhere again (removes the marks)

EXCEPTIONS: rectangles (x0, y0, x1, y1) where unwalkable cells stay flyable -- none yet. Add one only where flyers must
cross something ground units cannot (a scripted flight path, a flyer-only landing).
"""
import json
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
PATH = os.path.join(ROOT, "mapdata", "WarcraftLegacies", "PathingMap.json")
MINX, MINY, CELL = -28672, -32256, 32
MARK = 0x14            # unflyable (0x04) + this tool's marker (0x10)
EXCEPTIONS = []        # (x0, y0, x1, y1) in map coordinates


def base(v):
    """the cell's value without this tool's bits"""
    return v & ~MARK if v & 0x10 else v


def is_void(v):
    return v & 0x16 == 0x06


def wants(v):
    """an unwalkable cell that is still flyable (and not the void)"""
    return bool(v & 0x02) and not v & 0x04


def excepted(w):
    cells = set()
    for x0, y0, x1, y1 in EXCEPTIONS:
        for cy in range(int((y0 - MINY) // CELL), int((y1 - MINY) // CELL) + 1):
            for cx in range(int((x0 - MINX) // CELL), int((x1 - MINX) // CELL) + 1):
                cells.add(cy * w + cx)
    return cells


def apply_cells(cells, width):
    """mark every unwalkable, flyable cell (outside the exceptions); returns how many changed"""
    skip = excepted(width)
    n = 0
    for i, v in enumerate(cells):
        if i in skip:
            if v & 0x10:
                cells[i] = base(v)
                n += 1
            continue
        if wants(v):
            cells[i] = v | MARK
            n += 1
        elif v & 0x10 and not v & 0x02:
            cells[i] = base(v)  # walkable again (a tool reset the cell): flyable again
            n += 1
    return n


def load():
    with open(PATH, encoding="utf-8") as f:
        return json.load(f)


def save(d):
    # PathingMap.json is kept on one line (terrain_081.save)
    with open(PATH, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False))


def stats(cells):
    marked = sum(1 for v in cells if v & 0x10)
    left = sum(1 for v in cells if wants(v))
    void = sum(1 for v in cells if is_void(v))
    deep = sum(1 for v in cells if v & 0x10 and not base(v) & 0x40)
    return marked, left, void, deep


def main(argv):
    d = load()
    cells = d["Cells"]
    if "--check" in argv:
        skip = excepted(d["Width"])
        bad = [i for i, v in enumerate(cells) if wants(v) and i not in skip]
        marked, _, void, deep = stats(cells)
        print("unflyable: %d cells marked (%d deep water), %d void, %d unwalkable cells still flyable"
              % (marked, deep, void, len(bad)))
        if bad:
            w = d["Width"]
            for i in bad[:10]:
                print("  flyable unwalkable cell at %d, %d (value %d)"
                      % (MINX + (i % w) * CELL + 16, MINY + (i // w) * CELL + 16, cells[i]))
            return 1
        return 0
    if "--revert" in argv:
        n = 0
        for i, v in enumerate(cells):
            if v & 0x10:
                cells[i] = base(v)
                n += 1
        save(d)
        print("unflyable: reverted %d cells" % n)
        return 0
    n = apply_cells(cells, d["Width"])
    if n:
        save(d)
    marked, left, void, deep = stats(cells)
    print("unflyable: %d cells changed; %d marked (%d deep water), %d void, %d left" % (n, marked, deep, void, left))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
