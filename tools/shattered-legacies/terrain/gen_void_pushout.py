"""0.86.0 (N48 Void Push-Out): generate compact RLE escape compass and merged void rects from final map terrain.

Usage (repo root):
  python3 tools/shattered-legacies/terrain/gen_void_pushout.py

Reads:
  mapdata/WarcraftLegacies/Environment.json
  mapdata/WarcraftLegacies/PathingMap.json

Writes:
  src/WarcraftLegacies.Source/ShatteredLegacies/Terrain/VoidPushOutData.g.cs

Format:
  - 416 x 448 tile grid (128u tiles from (-28672, -32256), rows bottom-up).
  - A tile (i, j) is VOID when any of its 4 corners has IsBoundary=True and none of its 4x4 pathing cells are walkable.
  - A tile (i, j) is PLAYABLE TARGET when none of its 4 corners has IsBoundary=True and >= 8 of its 4x4 cells are walkable.
  - 8-connected multi-source BFS from all playable target tiles computes shortest escape direction A..H for every void tile
    (A=E, B=NE, C=N, D=NW, E=W, F=SW, G=S, H=SE). Non-void tiles are '.'.
  - Run-length encoded with decimal count prefixes (<count><char> for runs >= 2, <char> for 1) to minimize war3map.lua size.
  - Void tiles are greedily merged into maximal axis-aligned rectangles for a single WC3 region enter trigger (zero polling).
"""
from collections import deque
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
OUT = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Terrain", "VoidPushOutData.g.cs")
MINX, MINY, TILE = -28672, -32256, 128

# 8 directions: A..H -> (dx, dy)
DIRS = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)]
DIR_CHARS = "ABCDEFGH"


def rle_encode(chars):
    out = []
    n = len(chars)
    i = 0
    while i < n:
        ch = chars[i]
        j = i + 1
        while j < n and chars[j] == ch:
            j += 1
        run = j - i
        if run > 1:
            out.append(f"{run}{ch}")
        else:
            out.append(ch)
        i = j
    return "".join(out)


def merge_rects(void_grid, tw, th):
    """Merge boolean void_grid (row-major th x tw) into maximal axis-aligned world-coord rects [x0,y0,x1,y1]."""
    active = {}  # (i0, i1) -> j0
    rects = []
    for j in range(th):
        runs = set()
        i = 0
        row_off = j * tw
        while i < tw:
            if not void_grid[row_off + i]:
                i += 1
                continue
            i0 = i
            while i < tw and void_grid[row_off + i]:
                i += 1
            runs.add((i0, i))
        # Close rectangles whose horizontal span ended on this row
        for span in list(active.keys()):
            if span not in runs:
                j0 = active.pop(span)
                rects.append((MINX + span[0] * TILE, MINY + j0 * TILE, MINX + span[1] * TILE, MINY + j * TILE))
        # Start new spans
        for span in runs:
            if span not in active:
                active[span] = j
    for span, j0 in active.items():
        rects.append((MINX + span[0] * TILE, MINY + j0 * TILE, MINX + span[1] * TILE, MINY + th * TILE))
    rects.sort()
    return rects


def main():
    env = json.load(open(os.path.join(MAP, "Environment.json"), encoding="utf-8"))
    pm = json.load(open(os.path.join(MAP, "PathingMap.json"), encoding="utf-8"))
    cw, ch = env["Width"], env["Height"]
    tw, th = cw - 1, ch - 1
    tiles = env["TerrainTiles"]
    pw, cells = pm["Width"], pm["Cells"]

    void_grid = bytearray(tw * th)
    target_grid = bytearray(tw * th)
    void_count = target_count = 0

    for j in range(th):
        r0 = j * cw
        r1 = (j + 1) * cw
        for i in range(tw):
            b0 = tiles[r0 + i]["IsBoundary"]
            b1 = tiles[r0 + i + 1]["IsBoundary"]
            b2 = tiles[r1 + i]["IsBoundary"]
            b3 = tiles[r1 + i + 1]["IsBoundary"]
            any_b = b0 or b1 or b2 or b3

            walk_cnt = 0
            for dy in range(4):
                row_p = (j * 4 + dy) * pw + i * 4
                for dx in range(4):
                    if (cells[row_p + dx] & 0x02) == 0:
                        walk_cnt += 1

            idx = j * tw + i
            if any_b and walk_cnt == 0:
                void_grid[idx] = 1
                void_count += 1
            elif not any_b and walk_cnt >= 8:
                target_grid[idx] = 1
                target_count += 1

    # Multi-source BFS from all playable target tiles to compute shortest escape direction
    dist = [-1] * (tw * th)
    esc = bytearray(tw * th)  # 0 = none, 1..8 = dir index + 1
    q = deque()
    for idx in range(tw * th):
        if target_grid[idx]:
            dist[idx] = 0
            q.append(idx)

    # Opposite direction index: stepping from neighbor (ni, nj) to (i, j) by (dx, dy) means escape from (ni, nj) is (-dx, -dy)
    opp = [4, 5, 6, 7, 0, 1, 2, 3]
    while q:
        cur = q.popleft()
        nd = dist[cur] + 1
        j, i = divmod(cur, tw)
        for d_idx, (dx, dy) in enumerate(DIRS):
            ni, nj = i + dx, j + dy
            if 0 <= ni < tw and 0 <= nj < th:
                nidx = nj * tw + ni
                if dist[nidx] < 0:
                    dist[nidx] = nd
                    esc[nidx] = opp[d_idx] + 1
                    q.append(nidx)

    # Emit compass grid: A..H on void tiles, '.' elsewhere
    chars = []
    unreachable_void = 0
    for idx in range(tw * th):
        if void_grid[idx] and esc[idx] > 0:
            chars.append(DIR_CHARS[esc[idx] - 1])
        else:
            if void_grid[idx]:
                unreachable_void += 1
            chars.append(".")

    rle = rle_encode(chars)
    rects = merge_rects(void_grid, tw, th)

    # Flat rect array: x0, y0, x1, y1 repeated
    flat_rects = []
    for x0, y0, x1, y1 in rects:
        flat_rects.extend([x0, y0, x1, y1])

    def chunk(vals, per=16):
        svals = [str(v) for v in vals]
        return "\n".join("      " + ", ".join(svals[k:k + per]) + "," for k in range(0, len(svals), per))

    lines = [
        "// <auto-generated>",
        "// Generated by tools/shattered-legacies/terrain/gen_void_pushout.py -- DO NOT EDIT, re-run the generator.",
        "// </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain",
        "{",
        "  internal static class VoidPushOutData",
        "  {",
        f"    internal const int MinX = {MINX};",
        f"    internal const int MinY = {MINY};",
        f"    internal const int Tile = {TILE};",
        f"    internal const int Width = {tw};",
        f"    internal const int Height = {th};",
        "",
        "    // Run-length encoded compass (rows bottom-up): '.' = non-void, A..H = escape direction (E,NE,N,NW,W,SW,S,SE).",
        f"    internal const string CompassRle = \"{rle}\";",
        "",
        f"    // {len(rects)} merged axis-aligned void rectangles (x0, y0, x1, y1) for event-driven region enter.",
        "    internal static readonly int[] Rects =",
        "    {",
        chunk(flat_rects),
        "    };",
        "  }",
        "}",
        "",
    ]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    text = "\n".join(lines)
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)

    print(f"gen_void_pushout: grid {tw}x{th} ({tw*th} tiles), void={void_count} (unreachable={unreachable_void}), playable={target_count}")
    print(f"  RLE compass: {len(rle)} bytes (vs {tw*th} raw, {100.0*len(rle)/(tw*th):.1f}%)")
    print(f"  merged void rects: {len(rects)}")
    print(f"  wrote {os.path.relpath(OUT, ROOT)} ({len(text.encode('utf-8'))} bytes)")
    return 0 if unreachable_void == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
