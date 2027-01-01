"""0.89.5: Carve Brann Bronzebeard's reusable Void Quest Arena in unused SouthVoidA.

Bounds (18 x 18 tiles = 2304 x 2304 units, centered at (-8064, -30080)):
  - Outer rim (unwalkable boundary wall): x = -9216..-6912, y = -31232..-28928
  - Inner playable floor (16 x 16 tiles): x = -9088..-7040, y = -31104..-29056
  - Safe wall-ricochet box:               x = -8960..-7168, y = -30976..-29184

Updates ONLY those tiles in Environment.json and PathingMap.json (preserving all other baked doodad pathing),
then regenerates VoidPushOutData.g.cs via gen_void_pushout.py.

  python3 tools/shattered-legacies/terrain/brann_arena_0895.py
"""
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MAP = ROOT / "mapdata" / "WarcraftLegacies"
ENV_PATH = MAP / "Environment.json"
PATH_PATH = MAP / "PathingMap.json"
GEN_PUSHOUT = ROOT / "tools" / "shattered-legacies" / "terrain" / "gen_void_pushout.py"

# Arena bounds (world coords, aligned to 128-unit tiles)
OUTER_X0, OUTER_Y0 = -9216, -31232
OUTER_X1, OUTER_Y1 = -6912, -28928
INNER_X0, INNER_Y0 = -9088, -31104
INNER_X1, INNER_Y1 = -7040, -29056

# PathingMap flags: 0x08 = unbuildable only (walkable + flyable); 0xCE = void/unwalkable/unflyable/unbuildable
CELL_FLOOR = 8
CELL_WALL = 206


def carve():
    env = json.loads(ENV_PATH.read_text(encoding="utf-8-sig"))
    w, h = env["Width"], env["Height"]
    left, bottom = env["Left"], env["Bottom"]
    tiles = env["TerrainTiles"]

    tx0 = (OUTER_X0 - left) // 128
    ty0 = (OUTER_Y0 - bottom) // 128
    tx1 = (OUTER_X1 - left) // 128
    ty1 = (OUTER_Y1 - bottom) // 128

    in_tx0 = (INNER_X0 - left) // 128
    in_ty0 = (INNER_Y0 - bottom) // 128
    in_tx1 = (INNER_X1 - left) // 128
    in_ty1 = (INNER_Y1 - bottom) // 128

    floor_tiles = 0
    for ty in range(ty0, ty1 + 1):
        for tx in range(tx0, tx1 + 1):
            t = tiles[ty * w + tx]
            inside = in_tx0 <= tx <= in_tx1 and in_ty0 <= ty <= in_ty1
            t["Height"] = 2.0
            t["WaterHeight"] = 1
            t["IsWater"] = False
            t["IsRamp"] = False
            t["IsBlighted"] = False
            t["IsEdgeTile"] = False
            t["CliffLevel"] = 2
            t["CliffTexture"] = 1
            if inside:
                t["Texture"] = 1  # Gsqd dungeon square stone
                t["IsBoundary"] = False
                floor_tiles += 1
            else:
                t["Texture"] = 0  # cOc1 dark void rim
                t["IsBoundary"] = True

    raw_env = ENV_PATH.read_bytes()
    enc_env = "utf-8-sig" if raw_env.startswith(b"\xef\xbb\xbf") else "utf-8"
    ENV_PATH.write_text(json.dumps(env, separators=(",", ":")), encoding=enc_env)

    pm = json.loads(PATH_PATH.read_text(encoding="utf-8-sig"))
    pw = pm["Width"]
    cells = pm["Cells"]
    # 1 tile = 4 pathing cells (32 units/cell)
    cx0 = (OUTER_X0 - left) // 32
    cy0 = (OUTER_Y0 - bottom) // 32
    cx1 = (OUTER_X1 - left) // 32
    cy1 = (OUTER_Y1 - bottom) // 32

    in_cx0 = (INNER_X0 - left) // 32
    in_cy0 = (INNER_Y0 - bottom) // 32
    in_cx1 = (INNER_X1 - left) // 32
    in_cy1 = (INNER_Y1 - bottom) // 32

    floor_cells = 0
    for cy in range(cy0, cy1):
        row_off = cy * pw
        for cx in range(cx0, cx1):
            inside = in_cx0 <= cx < in_cx1 and in_cy0 <= cy < in_cy1
            cells[row_off + cx] = CELL_FLOOR if inside else CELL_WALL
            if inside:
                floor_cells += 1

    raw_pm = PATH_PATH.read_bytes()
    enc_pm = "utf-8-sig" if raw_pm.startswith(b"\xef\xbb\xbf") else "utf-8"
    PATH_PATH.write_text(json.dumps(pm, separators=(",", ":")), encoding=enc_pm)

    print(f"brann_arena_0895: carved {floor_tiles} floor tiles ({floor_cells} walkable cells) at SouthVoidA (-8064, -30080)")
    subprocess.run([sys.executable, str(GEN_PUSHOUT)], check=True)


if __name__ == "__main__":
    carve()
