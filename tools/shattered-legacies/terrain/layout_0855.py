"""0.85.5 (maintainer's playtest of 0.85.4, 2026-12-17): placement fixes -- one-shot, terrain and doodads.

  python3 tools/shattered-legacies/terrain/layout_0855.py           do it (refuses when already done)
  python3 tools/shattered-legacies/terrain/layout_0855.py --check   report only (nothing written)

Needs git: the sea-floor doodads round the Nazjatar gate come back from the map before 0.85.2 (commit BEFORE below).

1. NAZJATAR'S GATE: the 0.85.2 rounding of Zin-Azshari's shallows cut the corner the gate stands on -- half of its circle
   stood over deep sea. A disc of the ring's shallow style (water level -1, the ring's ground mix) round the gate; the
   sea-floor doodads 0.85.2 took from that disc come back.
2. THE AQIR TUNNEL: its ends are the map's own assets -- the crater ramp on the hill's west face (BRcr) and the cave in
   its east face (D02O). The two doodads go; the gates (nZvu / nZu1, Terrain/AqirTunnel.cs) take their models, spots
   and facings.
3. MAGTHERIDON'S PILLARS move off the Betrayer's Citadel: his spot moves 600 north to open ground (the four pillars of
   0.85.3 go, four stand round the new spot -- ChainedMagtheridonEvent.cs: SpotX/SpotY, PillarOffset).
4. ILLIDAN'S PILLARS: four dark pillars in the room south of the Black Temple's CP, where chained Illidan appears when
   the Black Temple falls (Events/ChainedIllidanEvent.cs: SpotX/SpotY, PillarOffset).
"""
import math
import os
import subprocess
import json
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import layout_0851 as L0851  # noqa: E402
import layout_0852 as L0852  # noqa: E402
from terrain_081 import MAP, ROOT, Noise, Doodads, load, save, code  # noqa: E402

DD_FILE = "Terrain_Layout_0855.json"
MARK = os.path.join(MAP, "Doodads", DD_FILE)
BEFORE = "675effc6"            # the map before 0.85.2

NAZJATAR_GATE = (-4556.0, 1159.0)
NAZJATAR_R = 640.0

TUNNEL_DOODADS = {("BRcr", 15887), ("D02O", 10653)}   # (type, CreationNumber)

PILLAR = ("D00Z", 1.3)
OLD_MAG_FILE = "Terrain_Layout_0853.json"
MAGTHERIDON = (5236.0, -30152.0)   # ChainedMagtheridonEvent.SpotX / SpotY
MAG_OFFSET = 200.0
ILLIDAN = (7116.0, -30624.0)       # ChainedIllidanEvent.SpotX / SpotY
ILL_OFFSET = 180.0


def git_json(rel):
    out = subprocess.run(["git", "show", "%s:%s" % (BEFORE, rel)], cwd=ROOT, capture_output=True, check=True).stdout
    return json.loads(out.decode("utf-8-sig"))


def run_nazjatar(t):
    nd, nt, ne = Noise(95, 300), Noise(96, 260), Noise(97, 220)
    n = 0
    gx, gy = NAZJATAR_GATE
    rect = tuple(int(v) for v in (gx - NAZJATAR_R - 200, gy - NAZJATAR_R - 200, gx + NAZJATAR_R + 200, gy + NAZJATAR_R + 200))
    for i, j in t.corner_range(rect):
        x, y = t.cxy(i, j)
        if math.hypot(x - gx, y - gy) > NAZJATAR_R + 90 * ne(x, y):
            continue
        c = t.corner(i, j)
        if c["IsBoundary"] or not c["IsWater"]:
            continue
        depth = c["WaterHeight"] - c["Height"]
        if c["WaterHeight"] == -1 and 0.7 <= depth < 1.12:
            continue                                    # already the ring's shallows
        c["WaterHeight"] = -1
        c["Height"] = -1 - (0.9 + 0.12 * nd(x, y))
        c["Texture"] = L0852.tex_by_noise(t, nt, x, y, L0852.RING_TEX)
        t.changed.add((i, j))
        n += 1
    # the sea-floor doodads 0.85.2 removed from the disc come back (by creation number)
    now = set()
    for f in os.listdir(os.path.join(MAP, "Doodads")):
        for o in load(os.path.join(MAP, "Doodads", f)):
            now.add(o["CreationNumber"])
    back = 0
    ls = subprocess.run(["git", "ls-tree", "--name-only", BEFORE, "mapdata/WarcraftLegacies/Doodads/"], cwd=ROOT,
                        capture_output=True, text=True, check=True).stdout.split()
    for rel in ls:
        name = os.path.basename(rel)
        old = git_json(rel)
        lost = [o for o in old if o["CreationNumber"] not in now
                and math.hypot(o["Position"]["X"] - gx, o["Position"]["Y"] - gy) <= NAZJATAR_R]
        if not lost:
            continue
        p = os.path.join(MAP, "Doodads", name)
        cur = load(p) if os.path.exists(p) else []
        save(p, cur + lost)
        back += len(lost)
    return n, back


def drop_doodads(match):
    gone = 0
    for f in sorted(os.listdir(os.path.join(MAP, "Doodads"))):
        p = os.path.join(MAP, "Doodads", f)
        items = load(p)
        keep = [o for o in items if not match(f, o)]
        if len(keep) != len(items):
            save(p, keep)
            gone += len(items) - len(keep)
    return gone


def pillars(dd, spot, offset):
    for i in range(4):
        x = spot[0] + (-offset if i % 2 == 0 else offset)
        y = spot[1] + (-offset if i < 2 else offset)
        dd.add(DD_FILE, PILLAR[0], x, y, scale=PILLAR[1], rot=0.0)
    return 4


def main(check):
    if os.path.exists(MARK):
        print("layout_0855: already done (%s exists)" % os.path.relpath(MARK, ROOT))
        return 0
    if check:
        print("layout_0855: would widen the shallows at the Nazjatar gate, turn the tunnel's assets into its gates and "
              "move / place the prisoners' pillars")
        return 0
    t = L0851.Layout()
    dd = Doodads(t)
    naz, back = run_nazjatar(t)
    tunnel = drop_doodads(lambda f, o: (code(o["TypeId"]), o["CreationNumber"]) in TUNNEL_DOODADS)
    old_mag = drop_doodads(lambda f, o: f == OLD_MAG_FILE and code(o["TypeId"]) == PILLAR[0])
    mag = pillars(dd, MAGTHERIDON, MAG_OFFSET)
    ill = pillars(dd, ILLIDAN, ILL_OFFSET)
    cells = t.repath_changed()
    t.save()
    # the bot's landmass grid round the gate: Zin-Azshari's letter (E, the CP at -3840, 1920)
    geo = L0851.patch_geography(t, [(-5400, 300, -3700, 2000)], [(-3840, 1920, "E")])
    dd.save()
    if not os.path.exists(MARK):   # dd.save() wrote it; an empty marker only if nothing was placed (LESSONS rule 29)
        save(MARK, [])
    print("layout_0855:")
    print("  Nazjatar's gate: %d corners to the ring's shallows, %d sea-floor doodads back, %d cells re-pathed, %d "
          "landmass tiles" % (naz, back, cells, geo))
    print("  aqir tunnel: %d doodads removed (the gates take their models)" % tunnel)
    print("  Magtheridon: %d old pillars removed, %d placed at %d, %d" % (old_mag, mag, MAGTHERIDON[0], MAGTHERIDON[1]))
    print("  Illidan: %d pillars at %d, %d" % (ill, ILLIDAN[0], ILLIDAN[1]))
    placed = len(load(MARK))
    print("  %s holds %d doodads" % (DD_FILE, placed))
    return 0 if tunnel == 2 and old_mag == 4 and placed == 8 else 1


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
