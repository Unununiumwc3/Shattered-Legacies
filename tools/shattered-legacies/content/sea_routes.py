"""Way points of Brann's ship routes (0.89.2): the shortest way over water between two docks.

  python3 tools/shattered-legacies/content/sea_routes.py

Reads PathingMap.json (bit 0x40 = no water) and prints, for every ship route of Adventurer/World/Routes.cs, the points between
the two docks and how much of the way is land (straight lines: up to two thirds). Copy a line into the route's `Way`.
Run it again after a change of the coast or of a dock.
"""
import heapq
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
W, H = 1664, 1792
LEFT, BOTTOM = -28672, -32256
STEP = 8  # one search cell = 8 pathing cells = 256 units
ROUTES = {  # Id: Ax, Ay, Bx, By (Routes.cs)
    "R1": (12992, -2048, -7232, -9856), "R2": (10432, -22272, -10880, -4032), "R3": (12992, -2048, 6528, 14848),
    "R4": (7872, -10016, -8608, 15456), "R10": (12992, -2048, 5088, -7584),
}


def main():
    cells = json.loads((ROOT / "mapdata/WarcraftLegacies/PathingMap.json").read_text(encoding="utf-8"))["Cells"]
    w, h = W // STEP, H // STEP
    water = [[sum((cells[(r * STEP + a) * W + c * STEP + b] & 0x40) == 0 for a in range(STEP) for b in range(STEP))
              / (STEP * STEP) for c in range(w)] for r in range(h)]

    def cell(x, y):
        return int((x - LEFT) / 32 / STEP), int((y - BOTTOM) / 32 / STEP)

    def middle(c, r):
        return (c + .5) * STEP * 32 + LEFT, (r + .5) * STEP * 32 + BOTTOM

    def cost(c, r):
        if water[r][c] < .98:
            return 25 * (1 - water[r][c]) + 6
        coast = sum(1 for dc in (-1, 0, 1) for dr in (-1, 0, 1)
                    if 0 <= c + dc < w and 0 <= r + dr < h and water[r + dr][c + dc] < .98)
        return 1 + coast * .25

    def search(a, b):
        queue, best, came = [(0, a)], {a: 0}, {}
        while queue:
            _, u = heapq.heappop(queue)
            if u == b:
                break
            for dc in (-1, 0, 1):
                for dr in (-1, 0, 1):
                    v = (u[0] + dc, u[1] + dr)
                    if (dc or dr) and 0 <= v[0] < w and 0 <= v[1] < h:
                        n = best[u] + cost(*v) * math.hypot(dc, dr)
                        if n < best.get(v, 1e18):
                            best[v], came[v] = n, u
                            heapq.heappush(queue, (n + math.hypot(v[0] - b[0], v[1] - b[1]), v))
        way = [b]
        while way[-1] != a:
            way.append(came[way[-1]])
        return way[::-1]

    def simplify(p, eps=170):
        if len(p) < 3:
            return p
        (x0, y0), (x1, y1) = p[0], p[-1]
        d = math.hypot(x1 - x0, y1 - y0) or 1
        off = [abs((x1 - x0) * (y - y0) - (x - x0) * (y1 - y0)) / d for x, y in p]
        m = max(range(1, len(p) - 1), key=lambda i: off[i])
        return [p[0], p[-1]] if off[m] < eps else simplify(p[:m + 1], eps)[:-1] + simplify(p[m:], eps)

    def on_land(p):
        land = total = 0
        for (x0, y0), (x1, y1) in zip(p, p[1:]):
            d = math.hypot(x1 - x0, y1 - y0)
            n = max(1, int(d / 64))
            total += d
            for i in range(n):
                x, y = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n
                land += d / n if cells[int((y - BOTTOM) / 32) * W + int((x - LEFT) / 32)] & 0x40 else 0
        return land, total

    for name, (ax, ay, bx, by) in ROUTES.items():
        way = simplify([(ax, ay)] + [middle(*c) for c in search(cell(ax, ay), cell(bx, by))[1:-1]] + [(bx, by)])
        print(f"{name}: land {on_land(way)[0]:.0f} of {on_land(way)[1]:.0f} (straight: {on_land([(ax, ay), (bx, by)])[0]:.0f})")
        print("  " + ", ".join(f"{int(x)}f, {int(y)}f" for x, y in way[1:-1]))


if __name__ == "__main__":
    main()
