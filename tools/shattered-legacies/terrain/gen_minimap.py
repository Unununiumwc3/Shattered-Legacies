"""0.88.0 (Item I): Generate full-colour 256x256 BLP1 JPEG war3mapMap.blp with hill shading, cliff edges, and forest tint.

Usage (repo root):
  python3 tools/shattered-legacies/terrain/gen_minimap.py

Reads:
  mapdata/WarcraftLegacies/Environment.json
  mapdata/WarcraftLegacies/PathingMap.json
  mapdata/WarcraftLegacies/DestructableData/*.json
  mapdata/WarcraftLegacies/Doodads/*.json

Writes:
  mapdata/WarcraftLegacies/war3mapMap.blp                256x256 BLP1 JPEG (comp=0, flags=0, ptype=5, raw 4-ch BGRA)
  tools/shattered-legacies/ai/out/minimap_preview.png    256x256 PNG preview (when Pillow is installed; untracked)
  tools/shattered-legacies/ai/out/minimap_preview.ppm    256x256 P6 PPM preview (always written; untracked)

Uses Pillow (PIL) for Lanczos resampling and PNG preview when available, and encodes the WC3-native raw 4-component
(B, G, R, A=255) 4:4:4 baseline JPEG stream directly (no JFIF/Adobe APP markers, matching stock WC3 BLP1 JPEG icons
such as BTNDarkIronCaster.blp) with a built-in round-trip verification check.
"""
import glob
import json
import math
import os
import struct
import sys

try:
    from PIL import Image  # type: ignore
except ImportError:
    Image = None

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
OUT_BLP = os.path.join(MAP, "war3mapMap.blp")
OUT_PPM = os.path.join(ROOT, "tools", "shattered-legacies", "ai", "out", "minimap_preview.ppm")
OUT_PNG = os.path.join(ROOT, "tools", "shattered-legacies", "ai", "out", "minimap_preview.png")

SIZE = 256
MINX, MINY, TILE = -28672, -32256, 128

# Tileset FourCC -> rich base RGB color (0..255)
TILE_COLORS = {
    "Isnw": (218, 228, 238),  # Icecrown snow
    "Idki": (118, 166, 202),  # Dark ice
    "Zsan": (204, 184, 130),  # Sand / desert
    "Lgrd": (76, 130, 62),    # Lordaeron grass
    "Vgrt": (92, 140, 68),    # Village grass
    "Zdrg": (62, 112, 66),    # Sunken dark grass
    "Fdrg": (58, 98, 60),     # Felwood dark grass
    "Bdrg": (126, 128, 70),   # Barrens grass
    "Ndrt": (128, 106, 78),   # Northrend dirt
    "Adrd": (116, 94, 72),    # Ashenvale dirt
    "Jdtr": (136, 98, 66),    # Rough dirt
    "Odtr": (146, 100, 64),   # Outland dirt
    "Bdrh": (122, 88, 62),    # Barrens rough dirt
    "Bflr": (152, 130, 98),   # Desert floor
    "Arck": (98, 100, 98),    # Ashenvale rock
    "Nrck": (108, 114, 122),  # Northrend rock
    "Qrck": (94, 98, 108),    # Ruined rock
    "Alvd": (82, 92, 72),     # Ashenvale leaves/dirt
    "Gsqd": (96, 88, 104),    # Dalaran/dungeon square
    "Ysqd": (120, 114, 106),  # City square
    "Vcbp": (134, 126, 114),  # Cobble path
    "Cvin": (68, 100, 60),    # Felwood vines
    "Avin": (62, 110, 66),    # Ashenvale vines
    "Olgb": (154, 82, 52),    # Outland abyssal rock
    "cOc1": (144, 76, 48),    # Custom Outland cliff/rock
    "cJc2": (92, 74, 106),    # Custom Old God / void stone
    "cZc1": (78, 96, 100),    # Custom sunken stone
}
DEFAULT_COLOR = (110, 106, 94)

# Standard JPEG zigzag order and baseline luminance quantization & Huffman tables (quality ~92)
ZIGZAG = [
    0, 1, 8, 16, 9, 2, 3, 10,
    17, 24, 32, 25, 18, 11, 4, 5,
    12, 19, 26, 33, 40, 48, 41, 34,
    27, 20, 13, 6, 7, 14, 21, 28,
    35, 42, 49, 56, 57, 50, 43, 36,
    29, 22, 15, 23, 30, 37, 44, 51,
    58, 59, 52, 45, 38, 31, 39, 46,
    53, 60, 61, 54, 47, 55, 62, 63,
]
STD_LUMINANCE_Q = [
    16, 11, 10, 16, 24, 40, 51, 61,
    12, 12, 14, 19, 26, 58, 60, 55,
    14, 13, 16, 24, 40, 57, 69, 56,
    14, 17, 22, 29, 51, 87, 80, 62,
    18, 22, 37, 56, 68, 109, 103, 77,
    24, 35, 55, 64, 81, 104, 113, 92,
    49, 64, 78, 87, 103, 121, 120, 101,
    72, 92, 95, 98, 112, 100, 103, 99,
]
DC_BITS = [0, 1, 5, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0]
DC_VALS = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]
AC_BITS = [0, 2, 1, 3, 3, 2, 4, 3, 5, 5, 4, 4, 0, 0, 1, 125]
AC_VALS = [
    0x01, 0x02, 0x03, 0x00, 0x04, 0x11, 0x05, 0x12,
    0x21, 0x31, 0x41, 0x06, 0x13, 0x51, 0x61, 0x07,
    0x22, 0x71, 0x14, 0x32, 0x81, 0x91, 0xA1, 0x08,
    0x23, 0x42, 0xB1, 0xC1, 0x15, 0x52, 0xD1, 0xF0,
    0x24, 0x33, 0x62, 0x72, 0x82, 0x09, 0x0A, 0x16,
    0x17, 0x18, 0x19, 0x1A, 0x25, 0x26, 0x27, 0x28,
    0x29, 0x2A, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39,
    0x3A, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48, 0x49,
    0x4A, 0x53, 0x54, 0x55, 0x56, 0x57, 0x58, 0x59,
    0x5A, 0x63, 0x64, 0x65, 0x66, 0x67, 0x68, 0x69,
    0x6A, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, 0x79,
    0x7A, 0x83, 0x84, 0x85, 0x86, 0x87, 0x88, 0x89,
    0x8A, 0x92, 0x93, 0x94, 0x95, 0x96, 0x97, 0x98,
    0x99, 0x9A, 0xA2, 0xA3, 0xA4, 0xA5, 0xA6, 0xA7,
    0xA8, 0xA9, 0xAA, 0xB2, 0xB3, 0xB4, 0xB5, 0xB6,
    0xB7, 0xB8, 0xB9, 0xBA, 0xC2, 0xC3, 0xC4, 0xC5,
    0xC6, 0xC7, 0xC8, 0xC9, 0xCA, 0xD2, 0xD3, 0xD4,
    0xD5, 0xD6, 0xD7, 0xD8, 0xD9, 0xDA, 0xE1, 0xE2,
    0xE3, 0xE4, 0xE5, 0xE6, 0xE7, 0xE8, 0xE9, 0xEA,
    0xF1, 0xF2, 0xF3, 0xF4, 0xF5, 0xF6, 0xF7, 0xF8,
    0xF9, 0xFA,
]

# Precomputed 8-point orthonormal DCT-II cosine matrix
_COS = [
    [(math.sqrt(1.0 / 8.0) if u == 0 else math.sqrt(2.0 / 8.0))
     * math.cos((2 * x + 1) * u * math.pi / 16.0)
     for x in range(8)]
    for u in range(8)
]


def clamp(v):
    return 0 if v < 0 else (255 if v > 255 else int(v + 0.5))


def build_huff_table(bits, vals):
    table = {}
    code = 0
    idx = 0
    for length in range(1, 17):
        for _ in range(bits[length - 1]):
            table[vals[idx]] = (code, length)
            code += 1
            idx += 1
        code <<= 1
    return table


def make_quant_table(quality):
    scale = 5000 // quality if quality < 50 else 200 - 2 * quality
    return [max(1, min(255, (q * scale + 50) // 100)) for q in STD_LUMINANCE_Q]


def dct_8x8(block):
    """2D separable 8x8 forward DCT on level-shifted samples (-128..127)."""
    tmp = [0.0] * 64
    for r in range(8):
        ro = r * 8
        for u in range(8):
            cu = _COS[u]
            tmp[ro + u] = (
                block[ro] * cu[0] + block[ro + 1] * cu[1] + block[ro + 2] * cu[2] + block[ro + 3] * cu[3]
                + block[ro + 4] * cu[4] + block[ro + 5] * cu[5] + block[ro + 6] * cu[6] + block[ro + 7] * cu[7]
            )
    out = [0.0] * 64
    for v in range(8):
        cv = _COS[v]
        vo = v * 8
        for u in range(8):
            out[vo + u] = (
                tmp[u] * cv[0] + tmp[8 + u] * cv[1] + tmp[16 + u] * cv[2] + tmp[24 + u] * cv[3]
                + tmp[32 + u] * cv[4] + tmp[40 + u] * cv[5] + tmp[48 + u] * cv[6] + tmp[56 + u] * cv[7]
            )
    return out


def idct_8x8(coeffs):
    """2D separable 8x8 inverse DCT (for round-trip self-test)."""
    tmp = [0.0] * 64
    for r in range(8):
        ro = r * 8
        for x in range(8):
            s = 0.0
            for u in range(8):
                s += coeffs[ro + u] * _COS[u][x]
            tmp[ro + x] = s
    out = [0] * 64
    for y in range(8):
        yo = y * 8
        for x in range(8):
            s = 0.0
            for v in range(8):
                s += tmp[v * 8 + x] * _COS[v][y]
            out[yo + x] = clamp(s + 128.0)
    return out


def encode_blp1_jpeg_bgra(rgb_bytes, width, height, quality=92):
    """Encode raw 4-channel BGRA (A=255) baseline 4:4:4 JPEG split into (jpeg_header, mip0) for WC3 BLP1."""
    qt = make_quant_table(quality)
    qt_zz = [qt[ZIGZAG[i]] for i in range(64)]
    dc_huff = build_huff_table(DC_BITS, DC_VALS)
    ac_huff = build_huff_table(AC_BITS, AC_VALS)

    # Shared BLP1 JPEG header: SOI + DQT(0) + DHT_DC(0) + DHT_AC(0)
    jh = bytearray()
    jh += b"\xFF\xD8"
    jh += struct.pack(">BBHB", 0xFF, 0xDB, 67, 0x00) + bytes(qt_zz)
    jh += struct.pack(">BBHB", 0xFF, 0xC4, 19 + len(DC_VALS), 0x00) + bytes(DC_BITS) + bytes(DC_VALS)
    jh += struct.pack(">BBHB", 0xFF, 0xC4, 19 + len(AC_VALS), 0x10) + bytes(AC_BITS) + bytes(AC_VALS)

    # Mipmap 0: SOF0 (4 components 0..3 = B,G,R,A, 4:4:4, qt 0) + SOS + entropy scan + EOI
    mip = bytearray()
    mip += struct.pack(">BBHBHHB", 0xFF, 0xC0, 20, 8, height, width, 4)
    for cid in range(4):
        mip += struct.pack(">BBB", cid, 0x11, 0)
    mip += struct.pack(">BBHB", 0xFF, 0xDA, 14, 4)
    for cid in range(4):
        mip += struct.pack(">BB", cid, 0x00)
    mip += bytes([0x00, 0x3F, 0x00])

    # Bit writer with JPEG 0xFF -> 0xFF 0x00 byte stuffing
    bit_buf = 0
    bit_cnt = 0

    def emit(val, nbits):
        nonlocal bit_buf, bit_cnt
        bit_buf = (bit_buf << nbits) | (val & ((1 << nbits) - 1))
        bit_cnt += nbits
        while bit_cnt >= 8:
            bit_cnt -= 8
            b = (bit_buf >> bit_cnt) & 0xFF
            mip.append(b)
            if b == 0xFF:
                mip.append(0x00)

    def encode_vli(v):
        if v == 0:
            return 0, 0
        av = abs(v)
        cat = av.bit_length()
        return cat, v if v > 0 else ((1 << cat) - 1 + v)

    prev_dc = [0, 0, 0, 0]
    # Constant alpha=255 block: DC = round(127 * 8 / qt[0]), all AC = 0
    alpha_dc = int(round(127.0 * 8.0 / qt[0]))
    a_cat, a_bits = encode_vli(alpha_dc)
    a_hcode, a_hlen = dc_huff[a_cat]
    z_hcode, z_hlen = dc_huff[0]
    eob_code, eob_len = ac_huff[0x00]
    zrl_code, zrl_len = ac_huff[0xF0]

    for by in range(0, height, 8):
        for bx in range(0, width, 8):
            # Components 0=B, 1=G, 2=R
            for comp, ch_off in ((0, 2), (1, 1), (2, 0)):
                blk = [0.0] * 64
                for y in range(8):
                    row_off = ((by + y) * width + bx) * 3 + ch_off
                    bo = y * 8
                    for x in range(8):
                        blk[bo + x] = rgb_bytes[row_off + x * 3] - 128.0
                dct = dct_8x8(blk)
                zz = [int(round(dct[ZIGZAG[k]] / qt_zz[k])) for k in range(64)]
                diff = zz[0] - prev_dc[comp]
                prev_dc[comp] = zz[0]
                cat, vbits = encode_vli(diff)
                hc, hl = dc_huff[cat]
                emit(hc, hl)
                if cat:
                    emit(vbits, cat)
                zeros = 0
                for k in range(1, 64):
                    v = zz[k]
                    if v == 0:
                        zeros += 1
                    else:
                        while zeros >= 16:
                            emit(zrl_code, zrl_len)
                            zeros -= 16
                        cat, vbits = encode_vli(v)
                        hc, hl = ac_huff[(zeros << 4) | cat]
                        emit(hc, hl)
                        emit(vbits, cat)
                        zeros = 0
                if zeros > 0:
                    emit(eob_code, eob_len)

            # Component 3 = Alpha (constant 255)
            if prev_dc[3] == 0:
                emit(a_hcode, a_hlen)
                emit(a_bits, a_cat)
                prev_dc[3] = alpha_dc
            else:
                emit(z_hcode, z_hlen)
            emit(eob_code, eob_len)

    if bit_cnt > 0:
        emit((1 << (8 - bit_cnt)) - 1, 8 - bit_cnt)
    mip += b"\xFF\xD9"
    return bytes(jh), bytes(mip)


def verify_blp1_jpeg(path, expected_rgb):
    """Parse written BLP1 JPEG and decode first & center MCUs to verify valid markers, Huffman stream, and BGRA values."""
    data = open(path, "rb").read()
    assert data[:4] == b"BLP1", "bad BLP1 magic"
    comp, flags, w, h, ptype, hmips = struct.unpack("<6I", data[4:28])
    assert (comp, flags, w, h, ptype, hmips) == (0, 0, SIZE, SIZE, 5, 0), f"unexpected header {(comp, flags, w, h, ptype, hmips)}"
    offs = struct.unpack("<16I", data[28:92])
    sizes = struct.unpack("<16I", data[92:156])
    jh_len = struct.unpack("<I", data[156:160])[0]
    stream = data[160:160 + jh_len] + data[offs[0]:offs[0] + sizes[0]]
    assert stream[:2] == b"\xFF\xD8" and stream[-2:] == b"\xFF\xD9", "missing SOI/EOI"

    # Parse markers up to SOS
    i = 2
    qt_zz = None
    huff_dec = {}
    sos_end = None
    while i < len(stream) - 1:
        assert stream[i] == 0xFF, f"expected marker at {i}"
        m = stream[i + 1]
        length = struct.unpack(">H", stream[i + 2:i + 4])[0]
        seg = stream[i + 4:i + 2 + length]
        if m == 0xDB:
            qt_zz = list(seg[1:65])
        elif m == 0xC4:
            tc_th = seg[0]
            bits = list(seg[1:17])
            vals = list(seg[17:])
            dec = {}
            code = 0
            idx = 0
            for ln in range(1, 17):
                for _ in range(bits[ln - 1]):
                    dec[(ln, code)] = vals[idx]
                    code += 1
                    idx += 1
                code <<= 1
            huff_dec[tc_th] = dec
        elif m == 0xC0:
            prec, sh, sw, nc = struct.unpack(">BHHB", seg[:6])
            assert (prec, sh, sw, nc) == (8, SIZE, SIZE, 4), f"bad SOF0 {(prec, sh, sw, nc)}"
        elif m == 0xDA:
            sos_end = i + 2 + length
            break
        else:
            raise AssertionError(f"unexpected marker FF{m:02X}")
        i += 2 + length
    assert qt_zz is not None and sos_end is not None

    # Decode entire scan to verify zero Huffman / bit-stream errors and measure reconstruction error
    scan = stream[sos_end:-2]
    pos = 0
    bbuf = 0
    bcnt = 0

    def get_bit():
        nonlocal pos, bbuf, bcnt
        if bcnt == 0:
            b = scan[pos]
            pos += 1
            if b == 0xFF:
                nxt = scan[pos]
                assert nxt == 0x00, f"unexpected marker in scan FF{nxt:02X}"
                pos += 1
            bbuf = b
            bcnt = 8
        bcnt -= 1
        return (bbuf >> bcnt) & 1

    def get_bits(n):
        v = 0
        for _ in range(n):
            v = (v << 1) | get_bit()
        return v

    def dec_sym(tbl):
        code = 0
        for ln in range(1, 17):
            code = (code << 1) | get_bit()
            s = tbl.get((ln, code))
            if s is not None:
                return s
        raise AssertionError("invalid Huffman code")

    dc_dec, ac_dec = huff_dec[0x00], huff_dec[0x10]
    prev_dc = [0, 0, 0, 0]
    err_sum = 0
    err_cnt = 0
    alpha_min = 255
    for by in range(0, SIZE, 8):
        for bx in range(0, SIZE, 8):
            comps = []
            for c in range(4):
                cat = dec_sym(dc_dec)
                v = get_bits(cat) if cat else 0
                if cat and v < (1 << (cat - 1)):
                    v -= (1 << cat) - 1
                dc = prev_dc[c] + v
                prev_dc[c] = dc
                zz = [0] * 64
                zz[0] = dc
                k = 1
                while k < 64:
                    rs = dec_sym(ac_dec)
                    if rs == 0x00:
                        break
                    r, s = rs >> 4, rs & 0x0F
                    if rs == 0xF0:
                        k += 16
                        continue
                    k += r
                    av = get_bits(s)
                    if av < (1 << (s - 1)):
                        av -= (1 << s) - 1
                    zz[k] = av
                    k += 1
                if by in (0, 128) and bx in (0, 128):
                    coeffs = [0.0] * 64
                    for idx in range(64):
                        coeffs[ZIGZAG[idx]] = float(zz[idx] * qt_zz[idx])
                    comps.append(idct_8x8(coeffs))
            if comps:
                for y in range(8):
                    for x in range(8):
                        off = ((by + y) * SIZE + (bx + x)) * 3
                        b_, g_, r_, a_ = comps[0][y * 8 + x], comps[1][y * 8 + x], comps[2][y * 8 + x], comps[3][y * 8 + x]
                        err_sum += abs(r_ - expected_rgb[off]) + abs(g_ - expected_rgb[off + 1]) + abs(b_ - expected_rgb[off + 2])
                        err_cnt += 3
                        if a_ < alpha_min:
                            alpha_min = a_
    mae = err_sum / max(1, err_cnt)
    assert mae < 4.5, f"high JPEG reconstruction error {mae:.2f}"
    assert alpha_min >= 250, f"alpha channel corrupted (min={alpha_min})"
    return mae


def write_blp1_jpeg(path, jh, mip):
    mip_offsets = [0] * 16
    mip_sizes = [0] * 16
    mip_offsets[0] = 160 + len(jh)
    mip_sizes[0] = len(mip)
    hdr = struct.pack(
        "<4s6I16I16II",
        b"BLP1",
        0,       # compression = 0 (JPEG)
        0,       # flags / alpha_depth = 0 (opaque)
        SIZE,    # width
        SIZE,    # height
        5,       # pictureType = 5 (matches stock opaque BLP1 JPEGs)
        0,       # hasMipmaps = 0 (matches war3mapMap.blp)
        *mip_offsets,
        *mip_sizes,
        len(jh),
    )
    with open(path, "wb") as f:
        f.write(hdr)
        f.write(jh)
        f.write(mip)


def write_ppm(path, rgb_bytes):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(f"P6\n{SIZE} {SIZE}\n255\n".encode("ascii"))
        f.write(rgb_bytes)


def collect_forest_density(tw, th):
    """Count tree destructables per terrain tile (tw x th, bottom-up) for forest canopy tinting."""
    custom_trees = set()
    for f in sorted(glob.glob(os.path.join(MAP, "DestructableData", "*.json"))):
        d = json.load(open(f, encoding="utf-8-sig"))
        old = d.get("OldId") or ""
        if len(old) == 4 and old[1] == "T" and old != "LTrc":
            custom_trees.add(os.path.basename(f)[:4])

    counts = bytearray(tw * th)
    for f in sorted(glob.glob(os.path.join(MAP, "Doodads", "*.json"))):
        for o in json.load(open(f, encoding="utf-8")):
            code = struct.pack("<I", o["TypeId"] & 0xFFFFFFFF).decode("latin1")
            if code == "LTrc":
                continue
            if (len(code) == 4 and code[1] == "T") or code in custom_trees:
                x, y = o["Position"]["X"], o["Position"]["Y"]
                i = int((x - MINX) // TILE)
                j = int((y - MINY) // TILE)
                if 0 <= i < tw and 0 <= j < th:
                    idx = j * tw + i
                    if counts[idx] < 255:
                        counts[idx] += 1
    return counts


def main():
    env = json.load(open(os.path.join(MAP, "Environment.json"), encoding="utf-8"))
    pm = json.load(open(os.path.join(MAP, "PathingMap.json"), encoding="utf-8"))
    cw, ch = env["Width"], env["Height"]
    tw, th = cw - 1, ch - 1
    tiles = env["TerrainTiles"]
    pw, cells = pm["Width"], pm["Cells"]

    tex_codes = []
    tex_colors = []
    for raw in env.get("TerrainTypes", []):
        code = struct.pack("<I", raw & 0xFFFFFFFF).decode("latin1")
        tex_codes.append(code)
        tex_colors.append(TILE_COLORS.get(code, DEFAULT_COLOR))

    trees = collect_forest_density(tw, th)

    # Northwest directional sun for crisp 3D hill shading
    lx, ly, lz = -0.58, 0.68, 0.45

    # Full-resolution tile RGB image (top-down for Pillow / box downsampling)
    src_rgb = bytearray(tw * th * 3)
    for j in range(th):
        r0 = j * cw
        r1 = (j + 1) * cw
        dst_y = th - 1 - j
        dst_row = dst_y * tw * 3
        for i in range(tw):
            c0 = tiles[r0 + i]
            c1 = tiles[r0 + i + 1]
            c2 = tiles[r1 + i]
            c3 = tiles[r1 + i + 1]
            off = dst_row + i * 3
            if c0["IsBoundary"] or c1["IsBoundary"] or c2["IsBoundary"] or c3["IsBoundary"]:
                walk_cnt = 0
                for dy in range(4):
                    rp = (j * 4 + dy) * pw + i * 4
                    for dx in range(4):
                        if (cells[rp + dx] & 0x02) == 0:
                            walk_cnt += 1
                if walk_cnt == 0:
                    continue  # pure black void

            h0 = c0["Height"] + (c0["CliffLevel"] - 2) * 1.0
            h1 = c1["Height"] + (c1["CliffLevel"] - 2) * 1.0
            h2 = c2["Height"] + (c2["CliffLevel"] - 2) * 1.0
            h3 = c3["Height"] + (c3["CliffLevel"] - 2) * 1.0
            h_avg = 0.25 * (c0["Height"] + c1["Height"] + c2["Height"] + c3["Height"])

            if c0["IsWater"] or c1["IsWater"] or c2["IsWater"] or c3["IsWater"]:
                wh = 0.25 * (c0["WaterHeight"] + c1["WaterHeight"] + c2["WaterHeight"] + c3["WaterHeight"])
                depth = wh - h_avg
                if depth >= 1.12:
                    t = min(1.0, (depth - 1.12) / 1.2)
                    r, g, b = 22 - 8 * t, 54 - 16 * t, 96 - 20 * t
                elif depth >= 0.7:
                    r, g, b = 48, 122, 156
                else:
                    tidx = c0["Texture"]
                    br, bg, bb = tex_colors[tidx] if 0 <= tidx < len(tex_colors) else DEFAULT_COLOR
                    r, g, b = br * 0.72 + 16, bg * 0.78 + 30, bb * 0.80 + 44
                src_rgb[off] = clamp(r)
                src_rgb[off + 1] = clamp(g)
                src_rgb[off + 2] = clamp(b)
                continue

            tidx = c0["Texture"]
            br, bg, bb = tex_colors[tidx] if 0 <= tidx < len(tex_colors) else DEFAULT_COLOR
            tcode = tex_codes[tidx] if 0 <= tidx < len(tex_codes) else ""

            # Directional hill shading from corner elevation gradient
            dhdx = 0.5 * ((h1 - h0) + (h3 - h2)) * 1.6
            dhdy = 0.5 * ((h2 - h0) + (h3 - h1)) * 1.6
            inv = 1.0 / math.sqrt(dhdx * dhdx + dhdy * dhdy + 1.0)
            ndotl = (-dhdx * lx - dhdy * ly + lz) * inv
            shade = 0.72 + 0.62 * max(0.0, min(1.0, ndotl))

            # Cliff edges and highland contrast
            cliff_levels = {c0["CliffLevel"], c1["CliffLevel"], c2["CliffLevel"], c3["CliffLevel"]}
            if len(cliff_levels) > 1:
                shade *= 0.56  # crisp dark cliff edge line
            elif min(cliff_levels) >= 3:
                shade *= 0.86

            if c0["IsBlighted"]:
                br, bg, bb = br * 0.70 + 26, bg * 0.68 + 18, bb * 0.84 + 34

            # Forest canopy tint from tree destructables on or adjacent to this tile
            tc = trees[j * tw + i]
            if tc > 0:
                w_tree = min(0.68, 0.28 + 0.16 * tc)
                if tcode in ("Isnw", "Idki"):
                    fr, fg, fb = 34, 68, 56       # snow pine canopy
                elif c0["IsBlighted"]:
                    fr, fg, fb = 44, 52, 48       # blighted woods
                elif tcode in ("Olgb", "cOc1", "Odtr"):
                    fr, fg, fb = 64, 56, 38       # Outland deadwood/mushroom canopy
                else:
                    fr, fg, fb = 24, 68, 30       # lush deep forest green
                br = br * (1.0 - w_tree) + fr * w_tree
                bg = bg * (1.0 - w_tree) + fg * w_tree
                bb = bb * (1.0 - w_tree) + fb * w_tree

            src_rgb[off] = clamp(br * shade)
            src_rgb[off + 1] = clamp(bg * shade)
            src_rgb[off + 2] = clamp(bb * shade)

    # Resample tw x th -> 256 x 256 (Pillow Lanczos when available, smooth area-box otherwise)
    if Image is not None:
        img = Image.frombytes("RGB", (tw, th), bytes(src_rgb))
        img = img.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
        rgb_bytes = img.tobytes()
        os.makedirs(os.path.dirname(OUT_PNG), exist_ok=True)
        img.save(OUT_PNG)
    else:
        rgb_bytes = bytearray(SIZE * SIZE * 3)
        for py in range(SIZE):
            y0 = int(py * th / SIZE)
            y1 = min(th, max(y0 + 1, int((py + 1) * th / SIZE)))
            for px in range(SIZE):
                x0 = int(px * tw / SIZE)
                x1 = min(tw, max(x0 + 1, int((px + 1) * tw / SIZE)))
                sr = sg = sb = cnt = 0
                for yy in range(y0, y1):
                    row = yy * tw * 3
                    for xx in range(x0, x1):
                        o = row + xx * 3
                        sr += src_rgb[o]
                        sg += src_rgb[o + 1]
                        sb += src_rgb[o + 2]
                        cnt += 1
                do = (py * SIZE + px) * 3
                rgb_bytes[do] = sr // cnt
                rgb_bytes[do + 1] = sg // cnt
                rgb_bytes[do + 2] = sb // cnt

    jh, mip = encode_blp1_jpeg_bgra(rgb_bytes, SIZE, SIZE, quality=92)
    write_blp1_jpeg(OUT_BLP, jh, mip)
    mae = verify_blp1_jpeg(OUT_BLP, rgb_bytes)
    write_ppm(OUT_PPM, rgb_bytes)
    engine = "Pillow Lanczos" if Image is not None else "stdlib area-box"
    print(f"gen_minimap: wrote {os.path.relpath(OUT_BLP, ROOT)} ({os.path.getsize(OUT_BLP)} bytes, "
          f"BLP1 JPEG 256x256, {engine}, round-trip MAE={mae:.2f}/255)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
