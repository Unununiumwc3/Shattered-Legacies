"""0.86.0 (N83): Generate war3mapMap.blp (256x256 BLP1 paletted, stdlib only) from the final map terrain.

Usage (repo root):
  python3 tools/shattered-legacies/terrain/gen_minimap.py

Reads:
  mapdata/WarcraftLegacies/Environment.json
  mapdata/WarcraftLegacies/PathingMap.json

Writes:
  mapdata/WarcraftLegacies/war3mapMap.blp                256x256 BLP1 Paletted (compression=1, alpha_depth=0, 66716 bytes)
  tools/shattered-legacies/ai/out/minimap_preview.ppm    256x256 P6 PPM visual preview (untracked/not committed)
"""
import json
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
OUT_BLP = os.path.join(MAP, "war3mapMap.blp")
OUT_PPM = os.path.join(ROOT, "tools", "shattered-legacies", "ai", "out", "minimap_preview.ppm")

SIZE = 256

# Tileset FourCC -> base RGB color (0..255)
TILE_COLORS = {
    "Isnw": (212, 224, 232),  # Icecrown snow
    "Idki": (122, 166, 198),  # Dark ice
    "Zsan": (196, 178, 128),  # Sand / desert
    "Lgrd": (74, 124, 62),    # Lordaeron grass
    "Vgrt": (90, 134, 68),    # Village grass
    "Zdrg": (64, 108, 66),    # Sunken dark grass
    "Fdrg": (60, 96, 62),     # Felwood dark grass
    "Bdrg": (118, 122, 68),   # Barrens grass
    "Ndrt": (124, 104, 78),   # Northrend dirt
    "Adrd": (112, 92, 72),    # Ashenvale dirt
    "Jdtr": (132, 98, 68),    # Rough dirt
    "Odtr": (138, 100, 66),   # Outland dirt
    "Bdrh": (116, 86, 64),    # Barrens rough dirt
    "Bflr": (144, 124, 96),   # Desert floor
    "Arck": (96, 98, 96),     # Ashenvale rock
    "Nrck": (106, 112, 118),  # Northrend rock
    "Qrck": (92, 96, 104),    # Ruined rock
    "Alvd": (82, 86, 74),     # Ashenvale leaves/dirt
    "Gsqd": (92, 86, 98),     # Dalaran/dungeon square
    "Ysqd": (114, 110, 104),  # City square
    "Vcbp": (128, 122, 112),  # Cobble path
    "Cvin": (72, 96, 64),     # Felwood vines
    "Avin": (66, 104, 68),    # Ashenvale vines
    "Olgb": (146, 82, 54),    # Outland abyssal rock
    "cOc1": (136, 76, 52),    # Custom Outland cliff/rock
    "cJc2": (86, 72, 96),     # Custom Old God / void stone
    "cZc1": (78, 92, 94),     # Custom sunken stone
}
DEFAULT_COLOR = (108, 104, 92)


def clamp(v):
    return 0 if v < 0 else (255 if v > 255 else int(v))


def build_palette():
    """Uniform 6x7x6 RGB cube (252 entries) + black + 3 neutral grays = 256 BGRA entries."""
    pal = [(0, 0, 0)]  # index 0 = pure black (void)
    for r in range(6):
        rv = round(r * 255 / 5)
        for g in range(7):
            gv = round(g * 255 / 6)
            for b in range(6):
                bv = round(b * 255 / 5)
                if (rv, gv, bv) == (0, 0, 0):
                    continue
                pal.append((rv, gv, bv))
    # Fill remaining slots up to 256 with useful dark blues & mid-grays
    extras = [(20, 46, 84), (30, 74, 122), (48, 118, 152), (96, 96, 96), (160, 160, 160)]
    for e in extras:
        if len(pal) < 256:
            pal.append(e)
    return pal[:256]


def build_lut(pal):
    """Nearest palette index for quantized 32x32x32 RGB lookup table (fast pure-Python quantization)."""
    lut = bytearray(32 * 32 * 32)
    for r5 in range(32):
        rv = r5 * 8 + 4
        for g5 in range(32):
            gv = g5 * 8 + 4
            for b5 in range(32):
                bv = b5 * 8 + 4
                best_i = 0
                best_d = 10**9
                for idx, (pr, pg, pb) in enumerate(pal):
                    dr = rv - pr
                    dg = gv - pg
                    db = bv - pb
                    d = dr * dr + dg * dg + db * db
                    if d < best_d:
                        best_d = d
                        best_i = idx
                lut[(r5 << 10) | (g5 << 5) | b5] = best_i
    return lut


def write_blp1_paletted(path, pal, indices):
    """Write 256x256 BLP1 uncompressed paletted image (comp=1, flags=0, ptype=5, hmips=0, 66716 bytes)."""
    assert len(pal) == 256
    assert len(indices) == SIZE * SIZE
    mip_offsets = [0] * 16
    mip_sizes = [0] * 16
    mip_offsets[0] = 156 + 1024  # header (156) + 256*4 BGRA palette (1024) = 1180
    mip_sizes[0] = SIZE * SIZE   # 65536

    hdr = struct.pack(
        "<4s6I16I16I",
        b"BLP1",
        1,      # compression = 1 (paletted)
        0,      # flags / alpha_depth = 0 (opaque)
        SIZE,   # width
        SIZE,   # height
        5,      # pictureType = 5 (paletted RGB, no alpha)
        0,      # hasMipmaps = 0 (matches original war3mapMap.blp)
        *mip_offsets,
        *mip_sizes,
    )
    pal_bytes = bytearray()
    for r, g, b in pal:
        pal_bytes.extend((b, g, r, 255))  # BLP1 palette is BGRA

    with open(path, "wb") as f:
        f.write(hdr)
        f.write(pal_bytes)
        f.write(indices)


def write_ppm(path, rgb_bytes):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(f"P6\n{SIZE} {SIZE}\n255\n".encode("ascii"))
        f.write(rgb_bytes)


def main():
    env = json.load(open(os.path.join(MAP, "Environment.json"), encoding="utf-8"))
    pm = json.load(open(os.path.join(MAP, "PathingMap.json"), encoding="utf-8"))
    cw, ch = env["Width"], env["Height"]
    tw, th = cw - 1, ch - 1
    tiles = env["TerrainTiles"]
    pw, cells = pm["Width"], pm["Cells"]

    tex_colors = []
    for raw in env.get("TerrainTypes", []):
        code = struct.pack("<I", raw & 0xFFFFFFFF).decode("latin1")
        tex_colors.append(TILE_COLORS.get(code, DEFAULT_COLOR))

    # Precompute tile RGB grid (tw x th, bottom-up)
    tile_rgb = [(0, 0, 0)] * (tw * th)
    for j in range(th):
        r0 = j * cw
        r1 = (j + 1) * cw
        for i in range(tw):
            c0 = tiles[r0 + i]
            c1 = tiles[r0 + i + 1]
            c2 = tiles[r1 + i]
            c3 = tiles[r1 + i + 1]
            if c0["IsBoundary"] or c1["IsBoundary"] or c2["IsBoundary"] or c3["IsBoundary"]:
                # Pure black void unless tile actually has walkable ground
                walk_cnt = 0
                for dy in range(4):
                    rp = (j * 4 + dy) * pw + i * 4
                    for dx in range(4):
                        if (cells[rp + dx] & 0x02) == 0:
                            walk_cnt += 1
                if walk_cnt == 0:
                    tile_rgb[j * tw + i] = (0, 0, 0)
                    continue

            h_avg = 0.25 * (c0["Height"] + c1["Height"] + c2["Height"] + c3["Height"])
            if c0["IsWater"] or c1["IsWater"] or c2["IsWater"] or c3["IsWater"]:
                wh = 0.25 * (c0["WaterHeight"] + c1["WaterHeight"] + c2["WaterHeight"] + c3["WaterHeight"])
                depth = wh - h_avg
                if depth >= 1.12:
                    tile_rgb[j * tw + i] = (18, 44, 82)       # deep ocean
                elif depth >= 0.7:
                    tile_rgb[j * tw + i] = (46, 114, 146)     # shallow walkable water / fords
                else:
                    # coastal wet edge
                    tidx = c0["Texture"]
                    br, bg, bb = tex_colors[tidx] if 0 <= tidx < len(tex_colors) else DEFAULT_COLOR
                    tile_rgb[j * tw + i] = (clamp(br * 0.75 + 14), clamp(bg * 0.8 + 26), clamp(bb * 0.8 + 38))
                continue

            tidx = c0["Texture"]
            br, bg, bb = tex_colors[tidx] if 0 <= tidx < len(tex_colors) else DEFAULT_COLOR
            # Subtle shading for elevation & cliffs
            cliff_levels = {c0["CliffLevel"], c1["CliffLevel"], c2["CliffLevel"], c3["CliffLevel"]}
            shade = 0.92 + max(-0.22, min(0.22, (h_avg - 0.5) * 0.14))
            if len(cliff_levels) > 1:
                shade *= 0.62  # cliff edge darkening
            elif min(cliff_levels) >= 3:
                shade *= 0.80  # highland mountain ridge
            if c0["IsBlighted"]:
                br, bg, bb = br * 0.72 + 24, bg * 0.70 + 18, bb * 0.82 + 30
            tile_rgb[j * tw + i] = (clamp(br * shade), clamp(bg * shade), clamp(bb * shade))

    # Downsample tw x th -> 256 x 256 (row 0 = north / top, row 255 = south / bottom)
    pal = build_palette()
    lut = build_lut(pal)
    rgb_bytes = bytearray(SIZE * SIZE * 3)
    indices = bytearray(SIZE * SIZE)

    for py in range(SIZE):
        # map py=0 -> top (j near th-1), py=255 -> bottom (j near 0)
        j0 = int((SIZE - 1 - py) * th / SIZE)
        j1 = max(j0 + 1, int((SIZE - py) * th / SIZE))
        j1 = min(th, j1)
        for px in range(SIZE):
            i0 = int(px * tw / SIZE)
            i1 = max(i0 + 1, int((px + 1) * tw / SIZE))
            i1 = min(tw, i1)
            sr = sg = sb = cnt = 0
            for jj in range(j0, j1):
                row = jj * tw
                for ii in range(i0, i1):
                    r, g, b = tile_rgb[row + ii]
                    sr += r
                    sg += g
                    sb += b
                    cnt += 1
            r = sr // cnt
            g = sg // cnt
            b = sb // cnt
            off = (py * SIZE + px) * 3
            rgb_bytes[off] = r
            rgb_bytes[off + 1] = g
            rgb_bytes[off + 2] = b
            if r == 0 and g == 0 and b == 0:
                indices[py * SIZE + px] = 0
            else:
                indices[py * SIZE + px] = lut[((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3)]

    write_blp1_paletted(OUT_BLP, pal, indices)
    write_ppm(OUT_PPM, rgb_bytes)
    print(f"gen_minimap: wrote {os.path.relpath(OUT_BLP, ROOT)} ({os.path.getsize(OUT_BLP)} bytes, BLP1 paletted 256x256)")
    print(f"  preview PPM: {os.path.relpath(OUT_PPM, ROOT)} ({os.path.getsize(OUT_PPM)} bytes, untracked)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
