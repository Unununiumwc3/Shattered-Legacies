"""0.85.3 (maintainer's notes, 2026-12-16): small placements -- one-shot, doodads and units only (no terrain).

  python3 tools/shattered-legacies/terrain/layout_0853.py           do it (refuses when already done)
  python3 tools/shattered-legacies/terrain/layout_0853.py --check   report only (nothing written)

1. MAGTHERIDON'S PILLARS: four dark pillars (D00Z, the Black Citadel's darkened ruin pillar, no pathing) round the
   chained Pit Lord at the Black Citadel -- ChainedMagtheridonEvent.cs shackles him to their tops with the Aerial
   Shackles' lightning. Spot and offset must match the code (SpotX/SpotY, PillarOffset).
2. THE TROLL START: the P9 start location (sloc) moves from Sen'jin Village to Spitescale Cove, where the Darkspear
   now start (TrollStart.cs: StartX/StartY -- the Great Hall's spot).
"""
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import layout_0851 as L0851  # noqa: E402
from terrain_081 import MAP, ROOT, Doodads, load, save  # noqa: E402

DD_FILE = "Terrain_Layout_0853.json"
MARK = os.path.join(MAP, "Doodads", DD_FILE)

MAGTHERIDON = (5064.0, -30968.0)
PILLAR_OFFSET = 240.0
PILLAR = ("D00Z", 1.3)

TROLL_SLOT = 8
TROLL_START = (-5880.0, -3430.0)


def code(v):
    return struct.pack("<I", v).decode("latin1")


def run_pillars(dd):
    mx, my = MAGTHERIDON
    n = 0
    for i in range(4):
        x = mx + (-PILLAR_OFFSET if i % 2 == 0 else PILLAR_OFFSET)
        y = my + (-PILLAR_OFFSET if i < 2 else PILLAR_OFFSET)
        dd.add(DD_FILE, PILLAR[0], x, y, scale=PILLAR[1], rot=0.0)
        n += 1
    return n


def run_troll_start(t):
    d = os.path.join(MAP, "Units")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        items = load(p)
        hit = [o for o in items if code(o["TypeId"]) == "sloc" and o["OwnerId"] == TROLL_SLOT]
        if not hit:
            continue
        for o in hit:
            o["Position"]["X"], o["Position"]["Y"] = TROLL_START
            o["Position"]["Z"] = round(t.ground_z(*TROLL_START), 3)
        save(p, items)
        return f
    return None


def main(check):
    if os.path.exists(MARK):
        print("layout_0853: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    if check:
        print("layout_0853: would place Magtheridon's pillars and move the P9 start location to Spitescale Cove")
        return 0
    t = L0851.Layout()
    dd = Doodads(t)
    pillars = run_pillars(dd)
    moved = run_troll_start(t)
    dd.save()
    print("layout_0853:")
    print("  Magtheridon: %d dark pillars round the chained Pit Lord" % pillars)
    print("  the P9 start location moved to Spitescale Cove (%s)" % (moved or "NOT FOUND"))
    return 0 if moved else 1


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
