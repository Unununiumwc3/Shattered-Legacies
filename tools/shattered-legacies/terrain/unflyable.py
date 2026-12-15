"""0.83.2 (TODO C6 / N48, maintainer): flyers follow the ground -- no flying over water, cliffs or hills.

Every pathing cell that is UNWALKABLE (0x02: deep water, cliffs, hills, baked doodads) becomes UNFLYABLE too (0x04).
WC3's air pathing honours the unflyable flag like the map's edge, so flying units take the ground's ways (ramps,
bridges, shores) while combat stays as it is (they are still air units: ground melee cannot hit them, anti-air can,
Ensnare / Web pull them down). Forests stay open to flyers: trees are destructables, not pathing-map cells. Bridges
stay open: the map bakes them walkable.

0.83.3: only the unflyable bit 0x04 is set. 0.83.2 also set the unused bit 0x10 as a marker, and War3Net's
json-to-w3x refused the map ("Value '0b01011110' is not defined for enum of type PathingType") -- the pathing map
takes ONLY the bits WC3 knows (0x02 walk, 0x04 fly, 0x08 build, 0x20 blight, 0x40 water, 0x80). So a cliff cell 0xca
becomes 0xce, the void's value: offline tools tell the void apart by the terrain (`is_void`: 0xce / 0xee on a tile
with a boundary corner). terrain_081.save() applies the rule to every PathingMap.json a terrain tool writes.
  cliff / hill 0xca -> 0xce    baked doodad 0x4a (74) -> 0x4e (78)    deep water 0x0a -> 0x0e    blight 0xea -> 0xee

Usage (repo root):
  python3 tools/shattered-legacies/terrain/unflyable.py           # apply (idempotent)
  python3 tools/shattered-legacies/terrain/unflyable.py --check   # every unwalkable cell is unflyable, no unknown bits
  (to undo it, restore PathingMap.json from git: the original 0x04 cells cannot be told apart afterwards)

EXCEPTIONS: rectangles (x0, y0, x1, y1) where unwalkable cells stay flyable -- none yet. Add one only where flyers must
cross something ground units cannot (a scripted flight path, a flyer-only landing).
"""
import json
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
PATH = os.path.join(ROOT, "mapdata", "WarcraftLegacies", "PathingMap.json")
MINX, MINY, CELL = -28672, -32256, 32
MARK = 0x04            # unflyable
KNOWN = 0x02 | 0x04 | 0x08 | 0x20 | 0x40 | 0x80  # the bits War3Net's PathingType accepts
EXCEPTIONS = []        # (x0, y0, x1, y1) in map coordinates


def is_void(v, boundary=True):
    """the void: 0xce / 0xee on a tile with a boundary corner (a cliff cell 0xca is 0xce too since 0.83.2)"""
    return v in (0xce, 0xee) and boundary


def wants(v):
    """an unwalkable cell that is still flyable"""
    return bool(v & 0x02) and not v & 0x04


def excepted(w):
    cells = set()
    for x0, y0, x1, y1 in EXCEPTIONS:
        for cy in range(int((y0 - MINY) // CELL), int((y1 - MINY) // CELL) + 1):
            for cx in range(int((x0 - MINX) // CELL), int((x1 - MINX) // CELL) + 1):
                cells.add(cy * w + cx)
    return cells


def apply_cells(cells, width):
    """mark every unwalkable, flyable cell (outside the exceptions); drop unknown bits; returns how many changed"""
    skip = excepted(width)
    n = 0
    for i, v in enumerate(cells):
        nv = v & KNOWN  # 0.83.2's marker 0x10 (and any other unknown bit) goes
        if i not in skip and wants(nv):
            nv |= MARK
        if nv != v:
            cells[i] = nv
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
    marked = sum(1 for v in cells if v & 0x02 and v & 0x04)
    left = sum(1 for v in cells if wants(v))
    unknown = sum(1 for v in cells if v & ~KNOWN & 0xff)
    deep = sum(1 for v in cells if v & 0x02 and v & 0x04 and not v & 0x40)
    return marked, left, unknown, deep


def main(argv):
    d = load()
    cells = d["Cells"]
    if "--check" in argv:
        skip = excepted(d["Width"])
        bad = [i for i, v in enumerate(cells) if wants(v) and i not in skip]
        marked, _, unknown, deep = stats(cells)
        print("unflyable: %d unwalkable cells unflyable (%d deep water), %d still flyable, %d with unknown bits"
              % (marked, deep, len(bad), unknown))
        if bad or unknown:
            w = d["Width"]
            for i in bad[:10]:
                print("  flyable unwalkable cell at %d, %d (value %d)"
                      % (MINX + (i % w) * CELL + 16, MINY + (i // w) * CELL + 16, cells[i]))
            return 1
        return 0
    n = apply_cells(cells, d["Width"])
    if n:
        save(d)
    marked, left, unknown, deep = stats(cells)
    print("unflyable: %d cells changed; %d unwalkable cells unflyable (%d deep water), %d left, %d unknown bits"
          % (n, marked, deep, left, unknown))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
