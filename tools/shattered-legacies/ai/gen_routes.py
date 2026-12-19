"""Generates the bot's route graph from MAP DATA ONLY (0.42, refactor phase 3) -- so it can run on any WL version.

  python3 tools/shattered-legacies/ai/gen_routes.py        (repo root; a few minutes)  -> src/WarcraftLegacies.Source/Ai/AiRoutes.g.cs
                                                              + src/WarcraftLegacies.Source/Ai/ROUTES.md (report)
Nodes
  CP         every preplaced unit whose type carries an income marker ability (an ability whose buff is one of the
             CP buffs listed in Setup/ControlPointSetup.cs) -- the same rule WL uses at runtime.
  area       walkable ground farther than AREA_GAP (walking) from every other node gets a node (farthest point
             first, until no such ground is left): harbours, camps, bases without a CP. At runtime an area node is
             a target only while enemy STRUCTURES stand near it (replaces the bot-only CPs, WORKAROUNDS W1-W4).
             (0.42 first tried clusters of preplaced player units: those bases belong to neutral players in the map
             data and are handed over by WL at runtime -- only 1 cluster was found.)
Edges
  Walkable grid (WC3's 32-unit pathing cells) from PathingMap.json (terrain), minus trees ('?T??' destructables and custom ones
  based on them) and rock doodads ('?Rrk'). Multi-source Dijkstra from all nodes; two nodes are connected when their
  areas touch; cost = walking distance through the cheapest touching point. Water separates landmasses (portals are
  added at runtime from the live waygates).
  WL's removable rock blockers ('LTrc', Setup/RockSetup.cs) count as walkable, but every edge whose path crosses them
  remembers the rock group -> closed at runtime while those rocks stand.
Region map (0.42.1): which node's area every 256 x 256 cell belongs to (majority of its walkable 32-unit cells),
  two letters per cell -- the bot starts a route in the area its group STANDS in (not the nearest node in a straight
  line, which can be across a chasm or a mountain) and ignores enemies it cannot walk to.
Known gaps (v1): other doodads (archways, walls) and units (gates) are not in the grid.

  python3 tools/shattered-legacies/ai/gen_routes.py --without n0SA,n0TD,n0RF   report only (nothing written): the graph as if these CPs
                                                            did not exist -- which objective nodes would replace them
"""
from collections import deque
import glob
import heapq
import json
import math
import os
import re
import struct
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
OUT = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Ai", "AiRoutes.g.cs")
REPORT = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Ai", "ROUTES.md")
CP_SETUP = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Setup", "ControlPointSetup.cs")
AICONFIG = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Ai", "AiConfig.cs")
MINX, MINY = -28672.0, -32256.0
C = 32                      # grid cell size = WC3's pathing cell (64 closed city entrances: trees fill whole cells)
TREE_HALF = 32              # a tree blocks 64 x 64 (its pathing texture)
ROCK_HALF = 64              # a rock doodad blocks 128 x 128
# 0.46.3: WC3's invisible PATHING BLOCKERS (destructables) block ground units too. Ignored before: ~6600 on the map,
# behind most of the maintainer's "wrong connections" (e.g. Howling Fjords <-> Grizzly Hills past the Northrend
# rocks). Footprints from the map itself: small ones stand on a 64 grid (nearest neighbour 64), large ones on 128.
BLOCKER_HALF = {"YTpb": 32, "YTlb": 32, "YTpc": 64, "Ytlc": 64, "YTlc": 64}  # both / ground
AIR_BLOCKERS = {"YTfb", "YTfc", "YTab", "YTac"}  # air only: no ground blocker
GATE_ROCK_HALF = 192        # LTrc: marked as a removable blocker in this box (0.43.2: 96 left a gap at the
                            # west railing of the Thandol bridge -- the walk "around" the closed bridge)
GATE_GROUP = 700            # LTrc within this distance form one rock group
AREA_GAP = 3000             # walking distance from the nearest node that gets an area node
RC = 256                    # region map cell
LETTERS = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"


def le(v):
    return struct.pack("<I", v).decode("latin1")


def be(c):
    return struct.unpack(">I", c.encode("latin1"))[0]


def load(path):
    return json.load(open(path, encoding="utf-8-sig"))


def mods(d):
    return {m.get("Id"): m.get("Value") for m in d.get("Modifications", []) if isinstance(m, dict)}


def cp_types():
    src = open(CP_SETUP, encoding="utf-8-sig").read()
    buffs = set(re.findall(r"BUFF_(B\w{3})_", src)) | set(re.findall(r'FourCC\("(B\w{3})"\)', src))
    markers = set()
    for f in sorted(glob.glob(os.path.join(MAP, "AbilityData", "*.json"))):
        if mods(load(f)).get("abuf") in buffs:
            markers.add(os.path.basename(f)[:4])
    types = set()
    for f in sorted(glob.glob(os.path.join(MAP, "UnitData", "*.json"))):
        abil = mods(load(f)).get("uabi") or ""
        if any(a.strip() in markers for a in str(abil).split(",")):
            types.add(os.path.basename(f)[:4])
    return types, buffs, markers


def preplaced():
    out = []
    for f in sorted(glob.glob(os.path.join(MAP, "Units", "*.json"))):
        for u in load(f):
            out.append((le(u["TypeId"]), u["Position"]["X"], u["Position"]["Y"], u.get("OwnerId", -1),
                        u.get("CreationNumber", 0)))
    out.sort(key=lambda t: t[4])
    return out


def tree_like():
    """destructable type codes that are trees: '?T??' or custom destructables based on one."""
    custom = set()
    for f in sorted(glob.glob(os.path.join(MAP, "DestructableData", "*.json"))):
        d = load(f)
        old = d.get("OldId") or ""
        if len(old) == 4 and old[1] == "T" and old != "LTrc":  # 0.46.3: LTrc ("rock chunks") is no tree
            custom.add(os.path.basename(f)[:4])
    return custom


def rock_types():
    """0.46.3: (removable, walls). REMOVABLE = destructable types WL's code puts into a RockGroup (LTrc via
    RockSetup, B013 "Whirlpool Blockers" in the Scourge's Plague quest, ...) -- read from the source, so new groups are
    picked up. WALLS = other custom destructables based on LTrc (never removed, e.g. B008 Ashenvale tree blockade,
    B01L outside-Kalimdor blockade): {code: half size}, from their pathing texture; none = no pathing (B000).
    Before 0.46.3 all LTrc-based customs counted as trees (OldId 'LTrc' has 'T' as second letter)."""
    removable = {"LTrc", "BZf0"}  # 0.81.2: BZf0 = the forest line's logging trees (Terrain/ForestLine.cs fells them)
    removable.add("BZv0")  # 0.85.1: the Veil of Uldum (Terrain/UldumVeil.cs kills it when the titans' cloak fails)
    files = []
    for base, dirs, names in os.walk(os.path.join(ROOT, "src", "WarcraftLegacies.Source")):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
        files += [os.path.join(base, n) for n in names if n.endswith(".cs")]
    for f in files:
        txt = open(f, encoding="utf-8", errors="replace").read()
        if "RockGroup(" not in txt:
            continue
        for line in txt.splitlines():
            if "RockGroup(" in line:
                removable.update(re.findall(r'FourCC\("(\w{4})"\)', line))
    walls = {}
    for f in sorted(glob.glob(os.path.join(MAP, "DestructableData", "*.json"))):
        d = load(f)
        code = os.path.basename(f)[:4]
        if (d.get("OldId") or "") != "LTrc" or code in removable:
            continue
        tex = None
        for m in d.get("Modifications") or []:
            if m.get("Id") == "bptx" and m.get("Variation") in (None, 0):
                tex = str(m.get("Value") or "")
        mm = re.search(r"(\d+)x(\d+)", tex) if tex else None
        walls[code] = (int(mm.group(1)) * C // 2) if mm else (0 if tex == "" else GATE_ROCK_HALF)
    return removable, walls


def custom_paths():
    """0.46.3: custom doodads / destructables with their OWN pathing texture ('dptx' / 'bptx', e.g.
    'PathTextures\\4x4SimpleSolid.tga' = 4 x 4 cells of 32 = 128 x 128). Custom doodads (D0..) were ignored entirely:
    29 snowy trees with 128 x 128 pathing seal the land between Howling Fjords and Grizzly Hills. Value = half size;
    0 = the type sets NO pathing (skip it, even if it looks like a tree)."""
    out = {}
    # doodads only: custom DESTRUCTABLES with a pathing texture are mostly bridges (B0..), which make ground WALKABLE
    # -- marking them sealed Stormwind City and split Outland (0.46.3 test run)
    for sub, field in (("DoodadData", "dptx"),):
        for f in sorted(glob.glob(os.path.join(MAP, sub, "*.json"))):
            d = load(f)
            for m in d.get("Modifications") or []:
                if m.get("Id") == field and m.get("Variation") in (None, 0):
                    v = str(m.get("Value") or "")
                    mm = re.search(r"(\d+)x(\d+)", v)
                    out[os.path.basename(f)[:4]] = (int(mm.group(1)) * C // 2) if mm else 0
    return out


EXCEPTIONS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "route_exceptions.txt")


def apply_exceptions(edges, nodes):
    """0.46.3: what the map files cannot tell (standard doodads' built-in pathing, invisible walls the maintainer
    knows from playing). route_exceptions.txt, one per line:  remove A | B   (A, B = CP name or @x,y for the node
    nearest to that point). Unknown names stop the generator -- a typo must not silently keep a wrong edge."""
    if not os.path.exists(EXCEPTIONS):
        return edges

    def node_of(ref):
        ref = ref.strip()
        m = re.match(r"@\s*(-?\d+)\s*,\s*(-?\d+)$", ref)
        if m:
            x, y = int(m.group(1)), int(m.group(2))
            return min(range(len(nodes)), key=lambda i: (nodes[i][2] - x) ** 2 + (nodes[i][3] - y) ** 2)
        hits = [i for i, n in enumerate(nodes) if n[4] == ref]
        if not hits:
            sys.exit(f"route_exceptions.txt: unknown node '{ref}'")
        return hits[0]

    remove, add = set(), []
    for verb, rest in read_exceptions():
        if verb == "node":
            continue
        a, b = (node_of(r) for r in rest.split("|", 1))
        if verb == "remove":
            remove.add((min(a, b), max(a, b)))
        else:
            add.append((min(a, b), max(a, b)))
    kept = [e for e in edges if (min(e[0], e[1]), max(e[0], e[1])) not in remove]
    have = {(e[0], e[1]) for e in kept}
    added = 0
    for a, b in add:
        if (a, b) not in have:  # cost: straight line x 1.3 (a walking detour); no rocks
            kept.append((a, b, round(1.3 * math.hypot(nodes[a][2] - nodes[b][2], nodes[a][3] - nodes[b][3])), -1))
            added += 1
    print(f"exceptions: {len(edges) - len(kept) + added} of {len(remove)} edges removed, {added} of {len(add)} added")
    return sorted(kept)


def read_exceptions():
    """[(verb, rest)] -- verbs: remove A | B, add A | B, node @x,y"""
    out = []
    if not os.path.exists(EXCEPTIONS):
        return out
    for line in open(EXCEPTIONS, encoding="utf-8"):
        line = line.split("#", 1)[0].strip()
        if not line:
            continue
        verb, _, rest = line.partition(" ")
        if verb not in ("remove", "add", "node") or (verb != "node" and "|" not in rest):
            sys.exit(f"route_exceptions.txt: cannot read '{line}'")
        out.append((verb, rest))
    return out


def grid():
    d = load(os.path.join(MAP, "PathingMap.json"))
    w, h, cells = d["Width"], d["Height"], d["Cells"]
    return w, h, bytearray(1 if (c & 2) == 0 else 0 for c in cells)


def mark(walk, gw, gh, x, y, half, val, tag=None, tags=None):
    """box of +-half around (x, y): set walkability to val, or (tags given) tag the walkable cells"""
    c0, c1 = int((x - half - MINX) // C), int((x + half - 1 - MINX) // C)
    r0, r1 = int((y - half - MINY) // C), int((y + half - 1 - MINY) // C)
    for r in range(max(r0, 0), min(r1, gh - 1) + 1):
        for c in range(max(c0, 0), min(c1, gw - 1) + 1):
            if tags is not None:
                if walk[r * gw + c]:
                    tags[r * gw + c] = tag
            else:
                walk[r * gw + c] = val


def nearest_walkable(walk, gw, gh, x, y, maxr=24):
    c0, r0 = int((x - MINX) // C), int((y - MINY) // C)
    for k in range(maxr + 1):
        best = None
        for r in range(r0 - k, r0 + k + 1):
            for c in range(c0 - k, c0 + k + 1):
                if max(abs(r - r0), abs(c - c0)) != k or not (0 <= c < gw and 0 <= r < gh):
                    continue
                if walk[r * gw + c]:
                    d = (c - c0) ** 2 + (r - r0) ** 2
                    if best is None or d < best[0]:
                        best = (d, r * gw + c)
        if best:
            return best[1]
    return None


def hand_edges():
    src = open(AICONFIG, encoding="utf-8").read()
    return {(min(a, b), max(a, b)) for a, b in
            ((int(m.group(1)), int(m.group(2))) for m in re.finditer(r"new Edge\((\d+),\s*(\d+)", src))}


def main():
    without = set()
    if "--without" in sys.argv:
        without = set(sys.argv[sys.argv.index("--without") + 1].split(","))
    cps, buffs, markers = cp_types()
    cps -= without
    units = preplaced()
    tree_custom = tree_like()
    own_path = custom_paths()
    rocks_of, rock_walls = rock_types()
    gw, gh, walk = grid()
    terrain_walk = bytearray(walk)  # pure PathingMap terrain (cliffs / water / mountains), before doodads & trees
    print(f"grid {gw}x{gh} ({C}-unit cells), walkable {sum(walk)}; CP buffs {sorted(buffs)}, markers {len(markers)}, "
          f"CP types {len(cps)}")

    # blockers
    gate_rocks = []
    ntrees = nrocks = nblock = ncustom = 0
    for f in sorted(glob.glob(os.path.join(MAP, "Doodads", "*.json"))):
        for d in load(f):
            code = le(d["TypeId"])
            x, y = d["Position"]["X"], d["Position"]["Y"]
            if code in rocks_of:
                gate_rocks.append((x, y, code))
            elif code in rock_walls:  # 0.46.3: LTrc-based blockade nobody removes -- a wall
                if rock_walls[code] > 0:
                    mark(walk, gw, gh, x, y, rock_walls[code], 0)
                    nblock += 1
            elif code in BLOCKER_HALF:  # 0.46.3: before the tree rule -- "YT.." matched it (large ones at tree size)
                mark(walk, gw, gh, x, y, BLOCKER_HALF[code], 0)
                nblock += 1
            elif code in AIR_BLOCKERS:
                continue  # air-only pathing blockers: ground units pass (were marked as trees)
            elif code in own_path:  # 0.46.3: custom doodad / destructable with its own pathing texture
                if own_path[code] > 0:
                    mark(walk, gw, gh, x, y, own_path[code], 0)
                    ncustom += 1
            elif (len(code) == 4 and code[1] == "T") or code in tree_custom:
                mark(walk, gw, gh, x, y, TREE_HALF, 0)
                ntrees += 1
            elif code.endswith("Rrk"):
                mark(walk, gw, gh, x, y, ROCK_HALF, 0)
                nrocks += 1
    # 0.82.0 (C12): Thandol Span has no preplaced rocks at start; ThandolBridge.Seal spawns two gapless LTrc rows
    # on truce. Keep those exact positions in gate_rocks so AiRouteLive.CheckRocks tracks the span both ways
    # (open from minute 0, closed while sealed, open again after truce).
    for ry in (0, 640):
        for rx in range(15328, 16097, 128):
            gate_rocks.append((rx, ry, "LTrc"))
    # rock groups
    groups = []        # lists of (x, y); one destructable type per group (the runtime check counts that type)
    group_type = []
    for x, y, code in gate_rocks:
        for gidx, g in enumerate(groups):
            if group_type[gidx] == code and any((x - a) ** 2 + (y - b) ** 2 <= GATE_GROUP ** 2 for a, b in g):
                g.append((x, y))
                break
        else:
            groups.append([(x, y)])
            group_type.append(code)
    rocktag = [-1] * (gw * gh)
    for gidx, g in enumerate(groups):
        for x, y in g:
            mark(walk, gw, gh, x, y, GATE_ROCK_HALF, 1)  # the rocks themselves: walkable for generation
            mark(walk, gw, gh, x, y, GATE_ROCK_HALF, None, gidx, rocktag)
    print(f"blockers: {ntrees} trees, {nrocks} rock doodads, {nblock} pathing blockers, {ncustom} custom doodads with "
          f"own pathing ({sum(1 for v in own_path.values() if v)} types), {len(gate_rocks)} rocks "
          f"({', '.join(sorted(set(c for _, _, c in gate_rocks)))}) in "
          f"{len(groups)} groups")

    # obstacle clearance field (in 32-unit cells, capped at 12 = 384u) via multi-source BFS from blocked cells
    clear = [-1] * (gw * gh)
    cq = deque()
    for idx in range(gw * gh):
        if not walk[idx]:
            clear[idx] = 0
            cq.append(idx)
    while cq:
        cur = cq.popleft()
        nd = clear[cur] + 1
        if nd > 12:
            continue
        r, c = divmod(cur, gw)
        for dc, dr in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            nc, nr = c + dc, r + dr
            if 0 <= nc < gw and 0 <= nr < gh:
                ni = nr * gw + nc
                if clear[ni] < 0:
                    clear[ni] = nd
                    cq.append(ni)
    for idx in range(gw * gh):
        if clear[idx] < 0:
            clear[idx] = 12

    # nodes (CP nodes are NEVER moved)
    nodes = []  # (kind, code, x, y, name)
    for code, x, y, owner, _ in units:
        if code in cps:
            name = mods(load(os.path.join(MAP, "UnitData", code + ".json"))).get("unam") or code
            nodes.append((0, code, x, y, name))
    seen = {}
    nodes = [n for n in nodes if not (n[1] in seen or seen.setdefault(n[1], True) is None)]
    num_cps = len(nodes)

    # multi-source Dijkstra from the CPs (with mild wall-hugging penalty so paths center in corridors away from
    # cliffs/trees), then open-clearance area nodes until all walkable ground is within AREA_GAP
    INF = float("inf")
    dist = [INF] * (gw * gh)
    label = [-1] * (gw * gh)
    rk = [-1] * (gw * gh)       # rock group crossed on the way from the source (first one)
    parent = [-1] * (gw * gh)   # grid predecessor for tracing shortest walkable polylines along edges
    steps = [(-1, 0, C), (1, 0, C), (0, -1, C), (0, 1, C),
             (-1, -1, C * 1.4142), (1, -1, C * 1.4142), (-1, 1, C * 1.4142), (1, 1, C * 1.4142)]

    def cell_xy(cidx):
        r, c = divmod(cidx, gw)
        return round(MINX + (c + 0.5) * C), round(MINY + (r + 0.5) * C)

    def grow(seeds):
        pq = []
        for i, cidx in seeds:
            if dist[cidx] > 0:
                dist[cidx] = 0.0
                label[cidx] = i
                rk[cidx] = -1
                parent[cidx] = -1
                heapq.heappush(pq, (0.0, cidx))
        while pq:
            dcur, cidx = heapq.heappop(pq)
            if dcur > dist[cidx]:
                continue
            r, c = divmod(cidx, gw)
            for dc, dr, w in steps:
                nc, nr = c + dc, r + dr
                if not (0 <= nc < gw and 0 <= nr < gh):
                    continue
                n = nr * gw + nc
                if not walk[n]:
                    continue
                if dc and dr and not (walk[r * gw + nc] and walk[nr * gw + c]):
                    continue  # no corner cutting
                cl = clear[n]
                pen = (5 - cl) * 8.0 if cl < 5 else 0.0
                nd = dcur + w + pen
                if nd < dist[n]:
                    dist[n] = nd
                    label[n] = label[cidx]
                    parent[n] = cidx
                    rk[n] = rk[cidx] if rk[cidx] >= 0 else rocktag[n]
                    heapq.heappush(pq, (nd, n))

    def snap_open(cidx, min_dist=1200.0, max_walk=1024.0):
        """Pull a non-CP node inward from cliff/water/tree edges onto high-clearance open walkable ground."""
        seen_local = {cidx: 0.0}
        q = deque([cidx])
        best = (min(clear[cidx], 8), dist[cidx], cidx)
        while q:
            cur = q.popleft()
            dl = seen_local[cur]
            cl = min(clear[cur], 8)  # target >= 256u clearance (8 cells)
            if dist[cur] >= min_dist or clear[cidx] < 5:
                cand = (cl, dist[cur] - dl * 0.35, cur)
                if cand > best:
                    best = cand
            if dl >= max_walk:
                continue
            r, c = divmod(cur, gw)
            for dc, dr in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nc, nr = c + dc, r + dr
                if 0 <= nc < gw and 0 <= nr < gh:
                    ni = nr * gw + nc
                    if walk[ni] and ni not in seen_local:
                        seen_local[ni] = dl + C
                        q.append(ni)
        return best[2]

    seeds = []
    for i, (_, _, x, y, _) in enumerate(nodes):
        cidx = nearest_walkable(walk, gw, gh, x, y)
        if cidx is not None:
            seeds.append((i, cidx))
    grow(seeds)
    forced = [r for v, r in read_exceptions() if v == "node"]  # 0.46.3: fixed area nodes (route_exceptions.txt)
    for ref in forced:
        m = re.match(r"@\s*(-?\d+)\s*,\s*(-?\d+)$", ref.strip())
        if not m:
            sys.exit(f"route_exceptions.txt: 'node' needs @x,y, got '{ref}'")
        cidx = nearest_walkable(walk, gw, gh, int(m.group(1)), int(m.group(2)))
        if cidx is None:
            sys.exit(f"route_exceptions.txt: no walkable cell near {ref}")
        cidx = snap_open(cidx, min_dist=0.0, max_walk=256.0)
        nx, ny = cell_xy(cidx)
        nodes.append((1, "", nx, ny, f"area {len(nodes)}"))
        grow([(len(nodes) - 1, cidx)])
    while True:
        far, at = 0.0, -1
        for cidx in range(gw * gh):
            d = dist[cidx]
            if far < d < INF:
                far, at = d, cidx
        if far <= AREA_GAP:
            break
        open_at = snap_open(at, min_dist=1400.0, max_walk=1024.0)
        if dist[open_at] < 400.0:
            open_at = at
        nx, ny = cell_xy(open_at)
        nodes.append((1, "", nx, ny, f"area {len(nodes)}"))
        grow([(len(nodes) - 1, open_at)])
    base_area_count = len(nodes) - num_cps
    print(f"base nodes: {num_cps} CPs, {base_area_count} area nodes")

    # edges where areas touch (remember both touching cells so we can trace the exact shortest walkable polyline)
    best = {}
    for cidx in range(gw * gh):
        a = label[cidx]
        if a < 0:
            continue
        r, c = divmod(cidx, gw)
        for dc, dr, w in steps[:4] + steps[5:6] + steps[7:8]:
            nc, nr = c + dc, r + dr
            if not (0 <= nc < gw and 0 <= nr < gh):
                continue
            n = nr * gw + nc
            b = label[n]
            if b < 0 or b == a:
                continue
            cost = dist[cidx] + w + dist[n]
            key = (min(a, b), max(a, b))
            rock = rk[cidx] if rk[cidx] >= 0 else (rk[n] if rk[n] >= 0 else rocktag[n])
            if key not in best or cost < best[key][0]:
                ca, cb = (cidx, n) if a < b else (n, cidx)
                best[key] = (cost, rock, ca, cb)
    edges = sorted((a, b, round(cost), rock) for (a, b), (cost, rock, _, _) in best.items())
    edges = apply_exceptions(edges, nodes)

    # Subdivide edges whose straight line crosses terrain/water/cliffs (>=96u) or trees/blockers (>=128u / tot>=224u)
    # by tracing the shortest walkable grid polyline and greedily inserting minimal high-clearance intermediate nodes.
    SUBDIV_TERR_RUN = 2   # > 2 cells (64u) of continuous terrain/cliff/water blocks straight line
    SUBDIV_ALL_RUN = 3    # > 3 cells (96u) of continuous obstacle (trees/rocks/blockers) blocks straight line
    SUBDIV_ALL_TOT = 6    # > 6 cells (192u) total blocked cells along straight line
    WAYPOINT_MERGE = 576  # reuse existing non-CP node within 576u when straight-line clear

    def seg_ok(x0, y0, x1, y1):
        d = math.hypot(x1 - x0, y1 - y0)
        nsteps = max(1, int(d // C))
        run_a = run_t = tot_a = 0
        for s in range(1, nsteps):
            if s * C < 160 or (nsteps - s) * C < 160:
                continue  # ignore 160u footprint immediately around CP structures
            t = s / nsteps
            cc = int((x0 + (x1 - x0) * t - MINX) // C)
            rr = int((y0 + (y1 - y0) * t - MINY) // C)
            in_bounds = 0 <= cc < gw and 0 <= rr < gh
            # 0.86.0 (N2): check pure PathingMap terrain_walk unconditionally (LTrc rock boxes set walk=1 over cliffs)
            if not in_bounds or not terrain_walk[rr * gw + cc]:
                run_t += 1
                if run_t > SUBDIV_TERR_RUN:
                    return False
            else:
                run_t = 0
            if not in_bounds or not walk[rr * gw + cc]:
                run_a += 1
                tot_a += 1
                if run_a > SUBDIV_ALL_RUN or tot_a > SUBDIV_ALL_TOT:
                    return False
            else:
                run_a = 0
        return True

    rock_centers = [(sum(x for x, _ in g) / len(g), sum(y for _, y in g) / len(g)) for g in groups]

    sub_edges = []
    wp_added = 0
    subdivided = 0
    for a, b, cost, rock in edges:
        x0, y0 = nodes[a][2], nodes[a][3]
        x1, y1 = nodes[b][2], nodes[b][3]
        if seg_ok(x0, y0, x1, y1) or (a, b) not in best:
            sub_edges.append((a, b, cost, rock))
            continue
        _, _, ca, cb = best[(a, b)]
        pa, cur, guard = [], ca, 0
        while cur >= 0 and guard < 10000:
            pa.append(cur)
            cur = parent[cur]
            guard += 1
        pa.reverse()
        pb, cur, guard = [], cb, 0
        while cur >= 0 and guard < 10000:
            pb.append(cur)
            cur = parent[cur]
            guard += 1
        fp = pa + pb
        if len(fp) < 3:
            sub_edges.append((a, b, cost, rock))
            continue
        pts = [cell_xy(cidx) for cidx in fp]
        chain = [a]
        i = 0
        npts = len(fp)
        while i < npts - 1:
            ax, ay = nodes[chain[-1]][2], nodes[chain[-1]][3]
            if seg_ok(ax, ay, x1, y1):
                break
            furthest = i + 1
            for j in range(npts - 1, i, -2):
                if seg_ok(ax, ay, pts[j][0], pts[j][1]):
                    furthest = j
                    break
            best_j = furthest
            best_cl = clear[fp[furthest]]
            for dj in range(-5, 3):
                cj = furthest + dj
                if i < cj < npts - 1 and clear[fp[cj]] > best_cl:
                    if seg_ok(ax, ay, pts[cj][0], pts[cj][1]):
                        best_cl = clear[fp[cj]]
                        best_j = cj
            wcidx = fp[best_j]
            if clear[wcidx] < 5:
                sc = snap_open(wcidx, min_dist=0.0, max_walk=192.0)
                sx, sy = cell_xy(sc)
                if clear[sc] > clear[wcidx] and seg_ok(ax, ay, sx, sy):
                    wcidx = sc
            wx, wy = cell_xy(wcidx)
            reused = -1
            nxt_x, nxt_y = (x1, y1) if best_j >= npts - 1 else pts[min(npts - 1, best_j + 1)]
            for wi in range(num_cps, len(nodes)):
                if wi == chain[-1] or wi == b:
                    continue
                if (nodes[wi][2] - wx) ** 2 + (nodes[wi][3] - wy) ** 2 <= WAYPOINT_MERGE ** 2:
                    if seg_ok(ax, ay, nodes[wi][2], nodes[wi][3]) and seg_ok(nodes[wi][2], nodes[wi][3], nxt_x, nxt_y):
                        reused = wi
                        break
            if reused >= 0:
                nid = reused
            else:
                nid = len(nodes)
                nodes.append((1, "", wx, wy, f"area {nid}"))
                wp_added += 1
            chain.append(nid)
            i = best_j
            if len(chain) > 8:
                # 0.86.0 (N2): only stop early if the closing segment to b is actually terrain-valid
                lx, ly = nodes[chain[-1]][2], nodes[chain[-1]][3]
                if seg_ok(lx, ly, x1, y1) or len(chain) > 24:
                    break
        # 0.86.0 (N2): if the closing segment still violates terrain/obstacles, step forward without merge until valid
        if i < npts - 1 and not seg_ok(nodes[chain[-1]][2], nodes[chain[-1]][3], x1, y1):
            while i < npts - 1 and len(chain) <= 48:
                ax, ay = nodes[chain[-1]][2], nodes[chain[-1]][3]
                if seg_ok(ax, ay, x1, y1):
                    break
                furthest = i + 1
                for j in range(npts - 1, i, -1):
                    if seg_ok(ax, ay, pts[j][0], pts[j][1]):
                        furthest = j
                        break
                wx, wy = pts[furthest]
                nid = len(nodes)
                nodes.append((1, "", wx, wy, f"area {nid}"))
                wp_added += 1
                chain.append(nid)
                i = furthest
        chain.append(b)
        subdivided += 1
        # Split into straight sub-edges; preserve rock group on whichever segment(s) actually cross the rock gate
        seg_list = []
        rock_assigned = False
        for k in range(len(chain) - 1):
            u, v = chain[k], chain[k + 1]
            if u == v:
                continue
            scost = max(C, round(math.hypot(nodes[u][2] - nodes[v][2], nodes[u][3] - nodes[v][3])))
            srock = -1
            if rock >= 0:
                nsteps = max(1, scost // C)
                for s in range(nsteps + 1):
                    t = s / nsteps
                    cc = int((nodes[u][2] + (nodes[v][2] - nodes[u][2]) * t - MINX) // C)
                    rr = int((nodes[u][3] + (nodes[v][3] - nodes[u][3]) * t - MINY) // C)
                    if 0 <= cc < gw and 0 <= rr < gh and rocktag[rr * gw + cc] == rock:
                        srock = rock
                        rock_assigned = True
                        break
            seg_list.append([min(u, v), max(u, v), scost, srock])
        if rock >= 0 and not rock_assigned and seg_list:
            # Safety net: never leak a rock-blocked edge open if stepping missed the rock tag
            rx, ry = rock_centers[rock]
            closest_seg = min(
                seg_list,
                key=lambda e: ((nodes[e[0]][2] + nodes[e[1]][2]) * 0.5 - rx) ** 2
                + ((nodes[e[0]][3] + nodes[e[1]][3]) * 0.5 - ry) ** 2,
            )
            closest_seg[3] = rock
        for seg in seg_list:
            sub_edges.append(tuple(seg))

    dedup = {}
    for u, v, c, r in sub_edges:
        key = (min(u, v), max(u, v))
        if key not in dedup or c < dedup[key][0]:
            dedup[key] = (c, r)
        elif r >= 0 and dedup[key][1] < 0:
            dedup[key] = (dedup[key][0], r)
    edges = sorted((u, v, c, r) for (u, v), (c, r) in dedup.items())

    # Re-grow final Voronoi regions over all nodes (including corridor waypoints) so StartNode/Regions snap locally
    if wp_added > 0:
        dist[:] = [INF] * (gw * gh)
        label[:] = [-1] * (gw * gh)
        rk[:] = [-1] * (gw * gh)
        parent[:] = [-1] * (gw * gh)
        all_seeds = []
        for i, (_, _, x, y, _) in enumerate(nodes):
            cidx = nearest_walkable(walk, gw, gh, x, y)
            if cidx is not None:
                all_seeds.append((i, cidx))
        grow(all_seeds)

    via = {(a, b): (round((nodes[a][2] + nodes[b][2]) / 2), round((nodes[a][3] + nodes[b][3]) / 2))
           for a, b, _, _ in edges}
    print(f"final nodes: {num_cps} CPs, {len(nodes) - num_cps} non-CP nodes ({base_area_count} area + {wp_added} waypoints)")
    print(f"final edges: {len(edges)} (subdivided {subdivided} blocked edges; {sum(1 for e in edges if e[3] >= 0)} behind rocks)")

    # compare with the hand-written graph
    hand = hand_edges()
    idx = {be(code): i for i, (k, code, _, _, _) in enumerate(nodes) if k == 0}
    gen_cp = {(min(be(nodes[a][1]), be(nodes[b][1])), max(be(nodes[a][1]), be(nodes[b][1])))
              for a, b, _, _ in edges if nodes[a][0] == 0 and nodes[b][0] == 0}
    both = hand & gen_cp
    missing = sorted(hand - gen_cp)
    reach = check_reach(nodes, edges, missing, idx)
    if without:
        print(f"--without {sorted(without)}: area nodes:")
        for n in nodes:
            if n[0] == 1:
                print(f"  {n[4]} @ {n[2]},{n[3]}")
        return
    write_cs(nodes, edges, groups, regions(label, gw, gh), group_type)
    write_report(nodes, edges, groups, hand, both, missing, idx, reach, via)
    globals()["LAST"] = (nodes, edges, via, walk, gw, gh)
    print(f"hand-written edges: {len(hand)}, also generated: {len(both)}, not generated: {len(missing)}")
    print(f"wrote {os.path.relpath(OUT, ROOT)} and {os.path.relpath(REPORT, ROOT)}")


def check_reach(nodes, edges, missing, idx):
    """for every hand-written edge that was not generated: is B reachable from A, and how far compared to the
    straight line? -> {(a, b): ratio or None}"""
    adj = {i: [] for i in range(len(nodes))}
    for a, b, cost, _ in edges:
        adj[a].append((b, cost))
        adj[b].append((a, cost))
    res = {}
    for a, b in missing:
        if a not in idx or b not in idx:
            res[(a, b)] = "no CP"
            continue
        i, j = idx[a], idx[b]
        dist = {i: 0}
        pq = [(0, i)]
        while pq:
            d, u = heapq.heappop(pq)
            if u == j:
                break
            if d > dist[u]:
                continue
            for v, c in adj[u]:
                if d + c < dist.get(v, float("inf")):
                    dist[v] = d + c
                    heapq.heappush(pq, (d + c, v))
        straight = math.hypot(nodes[i][2] - nodes[j][2], nodes[i][3] - nodes[j][3]) or 1
        res[(a, b)] = round(dist[j] / straight, 1) if j in dist else None
    ok = sum(1 for v in res.values() if isinstance(v, float) and v <= 2.0)
    far = sum(1 for v in res.values() if isinstance(v, float) and v > 2.0)
    print(f"not generated: {ok} reachable at <= 2x the straight line, {far} only by a detour > 2x, "
          f"{sum(1 for v in res.values() if v is None)} unreachable on foot (portal / ship / wall)")
    return res


def regions(label, gw, gh):
    k = RC // C
    rw, rh = gw // k, gh // k
    out = []
    for r in range(rh):
        for c in range(rw):
            cnt = {}
            for rr in range(r * k, r * k + k):
                base = rr * gw
                for cc in range(c * k, c * k + k):
                    lab = label[base + cc]
                    if lab >= 0:
                        cnt[lab] = cnt.get(lab, 0) + 1
            if cnt:
                lab = max(sorted(cnt), key=lambda v: cnt[v])
                out.append(LETTERS[lab // 52] + LETTERS[lab % 52])
            else:
                out.append("..")
    return rw, rh, "".join(out)


def chunk(vals, per=16):
    vals = [str(v) for v in vals]
    return "\n".join("      " + ", ".join(vals[i:i + per]) + "," for i in range(0, len(vals), per))


def write_cs(nodes, edges, groups, reg, group_type):
    gx = [round(sum(x for x, _ in g) / len(g)) for g in groups]
    gy = [round(sum(y for _, y in g) / len(g)) for g in groups]
    gr = [round(max(math.hypot(x - cx, y - cy) for x, y in g) + 200) for g, cx, cy in zip(groups, gx, gy)]
    arr = [
        ("NodeType", "CP unit type (big-endian id); 0 = area node", [be(n[1]) if n[0] == 0 else 0 for n in nodes]),
        ("NodeX", "", [round(n[2]) for n in nodes]),
        ("NodeY", "", [round(n[3]) for n in nodes]),
        ("EdgeA", "node index", [e[0] for e in edges]),
        ("EdgeB", "node index", [e[1] for e in edges]),
        ("EdgeCost", "walking distance through the cheapest touching point", [e[2] for e in edges]),
        ("EdgeRocks", "rock group that closes the edge while it stands, -1 = none", [e[3] for e in edges]),
        ("RockX", "rock group centre", gx),
        ("RockY", "", gy),
        ("RockR", "radius that holds all rocks of the group", gr),
        ("RockType", "destructable type of the group (big-endian id): LTrc or a custom one based on it", [be(t) for t in group_type]),
    ]
    out = ["// <auto-generated>",
           "// Generated by tools/shattered-legacies/ai/gen_routes.py from map data only (PathingMap, Units, Doodads, UnitData,",
           "// AbilityData, the CP buffs in Setup/ControlPointSetup.cs). DO NOT EDIT -- re-run the generator.",
           "// </auto-generated>",
           "namespace WarcraftLegacies.Source.Ai",
           "{",
           "  internal static class AiRouteData",
           "  {",
           f"    internal const int Nodes = {len(nodes)};",
           f"    internal const int Edges = {len(edges)};",
           ""]
    for name, comment, vals in arr:
        if comment:
            out.append(f"    // {comment}")
        out.append(f"    internal static readonly int[] {name} =")
        out.append("    {")
        if vals:
            out.append(chunk(vals))
        out.append("    };")
        out.append("")
    rw, rh, text = reg
    out += [f"    // region map: {RC}-unit cells, {rw} x {rh}, rows bottom-up from ({int(MINX)}, {int(MINY)}); per cell two letters",
            "    // = node index (A-Z a-z, base 52), \"..\" = no walkable ground",
            f"    internal const float RegionMinX = {MINX}f;",
            f"    internal const float RegionMinY = {MINY}f;",
            f"    internal const int RegionCell = {RC};",
            f"    internal const int RegionW = {rw};",
            f"    internal const int RegionH = {rh};",
            "    internal const string Regions ="]
    out.append(f'      "{text}";')  # ONE literal, like Geography.Grid: a long "+" chain can exceed Lua's parser limits
    out += ["  }", "}", ""]
    open(OUT, "w", encoding="utf-8", newline="\n").write("\n".join(out))


def write_report(nodes, edges, groups, hand, both, missing, idx, reach, via):
    name = {be(n[1]): n[4] for n in nodes if n[0] == 0}
    lines = ["# Route graph (generated)", "",
             "Written by `python3 tools/shattered-legacies/ai/gen_routes.py` together with `AiRoutes.g.cs`. Review this after every run.", "",
             f"- Nodes: {sum(1 for n in nodes if n[0] == 0)} CPs, {sum(1 for n in nodes if n[0] == 1)} area nodes",
             f"- Edges: {len(edges)}, of them {sum(1 for e in edges if e[3] >= 0)} behind rock groups "
             f"({len(groups)} groups of `LTrc`)",
             f"- Hand-written graph (`AiConfig`): {len(hand)} edges, {len(both)} of them also generated.", "",
             "## Hand-written edges NOT generated", "",
             "A missing direct edge is fine when the generated graph still walks from A to B (through another",
             "node) at a similar cost. \"unreachable\" = different landmass: waygate / ship / portal (added at",
             "runtime from live waygates) -- or a wall the generator does not know. \"detour Nx\" = the generated",
             "walk is N times the straight line: check whether something blocks it that does not block in game.", ""]
    for a, b in missing:
        r = reach.get((a, b))
        tag = "unreachable on foot" if r is None else ("not a CP in the map data" if r == "no CP"
                                                        else ("ok, " if r <= 2.0 else "detour ") + f"{r}x")
        lines.append(f"- {name.get(a, '?' + le(a)[::-1])} <-> {name.get(b, '?' + le(b)[::-1])}: {tag}")
    lines += ["", "## Area nodes (targets only while enemy structures stand near them)", ""]
    for i, n in enumerate(nodes):
        if n[0] == 1:
            lines.append(f"- #{i} {n[4]} @ {n[2]},{n[3]}")
    lines += ["", "## All edges (A <-> B, walking cost, where the two areas touch)", "",
              "Check suspicious ones in the editor at the 'via' point: a wall, cliff or mountain the generator missed.", ""]
    for a, b, cost, rock in edges:
        vx, vy = via.get((a, b), (round((nodes[a][2] + nodes[b][2]) / 2), round((nodes[a][3] + nodes[b][3]) / 2)))
        lines.append(f"- {nodes[a][4]} <-> {nodes[b][4]}: {cost} via {vx},{vy}" + (f" (rocks {rock})" if rock >= 0 else ""))
    lines += ["", "## Edges behind rocks", ""]
    for a, b, cost, rock in edges:
        if rock >= 0:
            lines.append(f"- {nodes[a][4]} <-> {nodes[b][4]} (cost {cost}, rock group {rock})")
    open(REPORT, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
