#!/usr/bin/env python3
"""wc3_hd2sd - convert Warcraft III: Reforged (HD) models to classic (SD, MDX 800) models.

    python wc3_hd2sd.py MODEL_OR_FOLDER_OR_ZIP [...] -o OUT [--textures EXTRACTED_GAME_FILES]

Needs Python 3.9+, and:  pip install numpy pillow scipy
Everything is automatic; run with -h for the options.
"""
import argparse, heapq, struct, sys, tempfile, zipfile
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage
from scipy.spatial import cKDTree

U32 = struct.Struct('<I')
u32 = lambda b, o: U32.unpack_from(b, o)[0]
p32 = U32.pack
cstr = lambda b: b.split(b'\0')[0].decode('latin1')
NONE = 0xFFFFFFFF


class Unsupported(Exception):
    pass


# ------------------------------------------------------------------ MDX reading
TRACK_WIDTH = {  # floats per value
    b'KGTR': 3, b'KGRT': 4, b'KGSC': 3, b'KMTA': 1, b'KMTF': 1, b'KMTE': 1, b'KFC3': 3, b'KFCA': 1, b'KFTC': 1}


def track_len(b, o):
    n, interp = struct.unpack_from('<II', b, o + 4)
    return 16 + n * (4 + 4 * TRACK_WIDTH[b[o:o + 4]] * (3 if interp > 1 else 1))


def read_chunks(d):
    if d[:4] != b'MDLX':
        raise Unsupported('not a binary MDX file')
    o, out = 4, []
    while o + 8 <= len(d):
        n = u32(d, o + 4)
        out.append((d[o:o + 4], d[o + 8:o + 8 + n]))
        o += 8 + n
    return out


def sized(b):
    """split a chunk whose records start with their own inclusive size"""
    o = 0
    while o < len(b):
        n = u32(b, o)
        yield b[o:o + n]
        o += n


class Node:
    """head = bytes before the node struct, node = generic node, tail = the type's own data"""
    def __init__(s, kind, head, node, tail):
        s.kind, s.head, s.node, s.tail = kind, head, bytearray(node), tail
        s.name = cstr(node[4:84])
        s.id, s.parent, s.flags = struct.unpack_from('<III', node, 84)


def read_nodes(kind, b):
    k, o, out = kind.decode(), 0, []
    while o < len(b):
        if k in ('LITE', 'ATCH', 'PREM', 'PRE2', 'RIBB', 'CORN'):
            end, start = o + u32(b, o), o + 4
            ne = start + u32(b, start)
        else:
            start, ne = o, o + u32(b, o)
            if k == 'BONE': end = ne + 8
            elif k == 'HELP': end = ne
            elif k == 'EVTS': end = ne + 12 + 4 * u32(b, ne + 4)
            elif k == 'CLID': end = ne + 4 + {0: 24, 1: 28, 2: 16, 3: 28}[u32(b, ne)]
        out.append(Node(k, b[o:start], b[start:ne], b[ne:end]))
        o = end
    return out


class Geoset:
    pass


def read_geoset(b, version):
    g, o = Geoset(), 4

    def arr(tag, dt, w, required=True):
        nonlocal o
        if b[o:o + 4] != tag:
            if required: raise Unsupported(f'geoset: expected {tag}, found {b[o:o+4]}')
            return None
        n = u32(b, o + 4) * w
        a = np.frombuffer(b, dt, n, o + 8).copy()
        o += 8 + a.nbytes
        return a.reshape(-1, w) if w > 1 else a

    g.pos, g.nrm = arr(b'VRTX', '<f4', 3), arr(b'NRMS', '<f4', 3)
    ptyp, _ = arr(b'PTYP', '<u4', 1), arr(b'PCNT', '<u4', 1)
    if (ptyp != 4).any(): raise Unsupported('geoset uses non-triangle primitives')
    g.tri = arr(b'PVTX', '<u2', 1).astype(np.int64).reshape(-1, 3)
    gndx, mtgc, mats = arr(b'GNDX', 'u1', 1), arr(b'MTGC', '<u4', 1), arr(b'MATS', '<u4', 1)
    g.mat, g.selgrp, g.selflag = struct.unpack_from('<III', b, o); o += 12
    g.lod, g.name = NONE, ''
    if version >= 900:
        g.lod, g.name = u32(b, o), cstr(b[o + 4:o + 84]); o += 84
    g.extent = b[o:o + 28]; n = u32(b, o + 28); o += 32
    g.seqext = [b[o + 28 * i:o + 28 * i + 28] for i in range(n)]; o += 28 * n
    arr(b'TANG', '<f4', 4, False)
    skin = arr(b'SKIN', 'u1', 1, False)            # counted in bytes: 4 bones + 4 weights
    if b[o:o + 4] != b'UVAS': raise Unsupported('geoset: UVAS missing')
    nuv = u32(b, o + 4); o += 8
    g.uv = [arr(b'UVBS', '<f4', 2) for _ in range(nuv)]
    # skin -> per vertex tuple of (bone, weight)
    if skin is not None and len(skin):
        g.groups, g.vgrp = classic_groups(skin.reshape(-1, 8))
    else:
        ends = np.cumsum(mtgc)
        g.groups = [tuple(int(x) for x in mats[e - c:e]) for e, c in zip(ends, mtgc)]
        g.vgrp = gndx.astype(np.int64)
    return g


def classic_groups(skin):
    """Classic vertices follow the plain average of a bone list, so pick, per vertex, the
    k strongest bones (k=1..4) whose equal weights 1/k are closest to the real weights."""
    w = skin[:, 4:].astype(float); w /= np.maximum(w.sum(1, keepdims=True), 1)
    order = np.argsort(-w, axis=1, kind='stable')
    ws = np.take_along_axis(w, order, 1); bs = np.take_along_axis(skin[:, :4], order, 1)
    err = np.stack([((ws[:, :k] - 1 / k) ** 2).sum(1) + (ws[:, k:] ** 2).sum(1) for k in (1, 2, 3, 4)], 1)
    k = err.argmin(1) + 1
    key = np.where(np.arange(4) < k[:, None], bs, 255)
    key = np.where(np.arange(4) < k[:, None], key.astype(int), 999)
    key.sort(1)
    uniq, inv = np.unique(key, axis=0, return_inverse=True)
    groups = [tuple(sorted({int(x) for x in r if x != 999})) for r in uniq]
    return groups, inv.reshape(-1)


def read_materials(b, version):
    out = []
    for m in sized(b):
        mat = dict(priority=m[4:8], flags=u32(m, 8), shader='', layers=[])
        o = 12
        if 900 <= version < 1100:
            mat['shader'] = cstr(m[o:o + 80]); o += 80
        assert m[o:o + 4] == b'LAYS'
        n = u32(m, o + 4); o += 8
        for _ in range(n):
            size = u32(m, o); L = m[o:o + size]; o += size
            f, shading, tex, tva, coord, alpha = struct.unpack_from('<IIIIIf', L, 4)
            q = 28 + (4 if version >= 900 else 0) + (20 if version >= 1000 else 0)
            tr = {}
            while q < size:
                n2 = track_len(L, q); tr[L[q:q + 4]] = L[q:q + n2]; q += n2
            mat['layers'].append(dict(filter=f, shading=shading, tex=tex, tva=tva, coord=coord, alpha=alpha, tracks=tr))
        out.append(mat)
    return out


# ------------------------------------------------------------------ textures
class TextureFinder:
    """Looks a game path up in local folders; ignores extension and case, prefers HD copies."""
    EXT = {'.dds', '.blp', '.tga', '.png', '.tif', '.tiff'}

    def __init__(s, roots):
        s.index, s.missing = {}, {}
        for rank, r in enumerate(roots):
            for f in sorted(Path(r).rglob('*')):
                if f.suffix.lower() in s.EXT and f.is_file():
                    parts = [x.lower() for x in f.relative_to(r).with_suffix('').parts]
                    s.index.setdefault(parts[-1], []).append((rank, parts, f))

    def find(s, game_path):
        want = game_path.replace('\\', '/').lower().rsplit('.', 1)[0].split('/')
        best = None
        for rank, parts, f in s.index.get(want[-1], []):
            m = 0
            while m < min(len(want), len(parts)) and want[-1 - m] == parts[-1 - m]: m += 1
            # exact path, or the file simply lies next to the model
            if m == len(want) or len(parts) == 1 or (rank == 0 and m == 1):
                key = (m, '_hd.w3mod' in '/'.join(parts), -rank)
                if best is None or key > best[0]: best = (key, f)
        return best and best[1]

    def load(s, game_path):
        f = s.find(game_path)
        if f is None:
            s.missing[game_path] = 1
            return None
        try:
            a = np.asarray(Image.open(f).convert('RGBA')).astype(np.float32) / 255
            d = f.read_bytes()
            if d[:4] == b'BLP1' and struct.unpack_from('<II', d, 4) == (1, 8):   # Pillow skips this alpha plane
                w, h = struct.unpack_from('<II', d, 12)
                a[..., 3] = np.frombuffer(d, 'u1', w * h, u32(d, 28) + w * h).reshape(h, w) / 255
            return a
        except Exception as e:
            print(f'  ! cannot read {f.name}: {e}')
            s.missing[game_path] = 1
            return None


def resize(a, w, h):
    if a.shape[:2] == (h, w): return a
    ch = [np.asarray(Image.fromarray(a[..., i]).resize((w, h), Image.BOX if a.shape[1] >= w else Image.BILINEAR))
          for i in range(a.shape[2])]
    return np.stack(ch, 2)


def sd_size(w, h, limit):
    p = lambda v: max(4, min(limit, 1 << (int(v).bit_length() - 1)))
    f = max(w / limit, h / limit, 1)
    return p(w / f), p(h / f)


def bake(diff, nrm, orm, brightness, relief):
    """fold normal, AO, roughness and metalness into the painted colour"""
    h, w = diff.shape[:2]
    rgb = diff[..., :3].copy()
    conv = np.zeros((h, w), np.float32)
    if nrm is not None and relief > 0:
        n = resize(nrm, w, h)[..., :2] * 2 - 1
        gx, gy = np.gradient(n[..., 0], axis=(0, 1))[1], np.gradient(n[..., 1], axis=(0, 1))[0]
        # a height field is curl free: use that to detect which way the green channel points
        cx, cy = np.gradient(n[..., 0], axis=0), np.gradient(n[..., 1], axis=1)
        s = 1.0 if (cx * cy).mean() >= 0 else -1.0
        d = gx + s * gy
        for sigma, k in ((0.8, 1.0), (3, 2.0)):       # fine + broad bumps
            conv += k * ndimage.gaussian_filter(d, sigma, mode='wrap')
        conv = np.clip(conv / (np.percentile(np.abs(conv), 97) + 0.05), -1, 1)
        nz = np.sqrt(np.clip(1 - (n ** 2).sum(-1), 0, 1))
        rgb *= (1 - relief * 0.5 * (1 - nz))[..., None]
        rgb *= (1 + relief * 0.45 * conv)[..., None]
    if orm is not None:
        o = resize(orm, w, h)
        ao, rough, metal = o[..., 0], o[..., 1], o[..., 2]
        if ao.max() > 0.02:
            rgb *= (0.25 + 0.75 * ao)[..., None]
        shine = np.clip(conv, 0, 1) * (1 - rough) * (0.15 + 0.35 * metal)
        rgb = rgb * (1 - 0.15 * metal[..., None]) + shine[..., None] * (0.4 + 0.6 * rgb)
    return np.clip(rgb * brightness, 0, 1)


def write_blp(path, rgb, alpha=None):
    """palettised BLP1 with mipmaps, readable by every classic patch"""
    h, w = rgb.shape[:2]
    im = Image.fromarray((np.clip(rgb, 0, 1) * 255 + .5).astype(np.uint8))
    pal_im = im.quantize(256, Image.Quantize.MEDIANCUT, kmeans=2, dither=Image.Dither.NONE)
    pal = (pal_im.getpalette() + [0] * 768)[:768]
    palette = b''.join(bytes((pal[i + 2], pal[i + 1], pal[i], 255)) for i in range(0, 768, 3))
    mips, k = [], 0
    while k < 16:
        mw, mh = max(1, w >> k), max(1, h >> k)
        lv = im if k == 0 else im.resize((mw, mh), Image.BOX)
        data = lv.quantize(palette=pal_im, dither=Image.Dither.FLOYDSTEINBERG).tobytes()
        if alpha is not None:
            data += (np.clip(resize(alpha[..., None].astype(np.float32), mw, mh)[..., 0], 0, 1) * 255 + .5).astype(np.uint8).tobytes()
        mips.append(data); k += 1
        if mw == mh == 1: break
    off, offs = 156 + 1024, []
    for m in mips: offs.append(off); off += len(m)
    pad = [0] * (16 - len(mips))
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b'BLP1' + struct.pack('<6I', 1, 8 if alpha is not None else 0, w, h, 4 if alpha is not None else 5, 1)
                     + struct.pack('<16I', *offs, *pad) + struct.pack('<16I', *map(len, mips), *pad) + palette + b''.join(mips))


# ------------------------------------------------------------------ painting textures from the mesh
PALETTES = {  # shadow, base, highlight, crack strength
    'bone':  ((52, 40, 38), (172, 152, 118), (232, 218, 184), .55),
    'horn':  ((26, 20, 22), (98, 78, 62), (190, 168, 134), .35),
    'stone': ((38, 38, 44), (124, 122, 120), (186, 184, 178), .5),
    'metal': ((26, 28, 36), (112, 118, 130), (214, 220, 230), .15),
    'gold':  ((62, 34, 12), (190, 138, 48), (255, 232, 140), .1),
    'wood':  ((34, 22, 14), (114, 78, 46), (172, 130, 84), .4),
    'cloth': ((24, 22, 30), (92, 84, 100), (142, 134, 150), .0),
    'flesh': ((62, 28, 24), (168, 122, 96), (222, 184, 154), .1),
    'glow':  ((4, 40, 70), (40, 190, 245), (190, 250, 255), .0),
    'backdrop': ((8, 10, 18), (24, 32, 54), (44, 58, 90), .0)}


def guess_palette(stem):
    n = stem.lower()
    for words, p in ((('portrait_bg',), 'backdrop'), (('bone', 'skull', 'skelet', 'lich', 'undead'), 'bone'), (('dragon', 'horn', 'claw'), 'horn'),
                     (('metal', 'armor', 'steel', 'sword', 'weapon', 'axe'), 'metal'), (('gold',), 'gold'), (('wood', 'tree'), 'wood'),
                     (('cloth', 'cape', 'robe'), 'cloth'), (('skin', 'body', 'orc', 'human', 'hero'), 'flesh')):
        if any(w in n for w in words): return p
    return 'stone'


def noise3(p, seed):
    grid = np.random.default_rng(seed).random((32, 32, 32)).astype(np.float32)
    return ndimage.map_coordinates(grid, (p % 32).T, order=1, mode='grid-wrap')


def paint(parts, spec, size, brightness):
    """parts: [(positions, normals, uvs)] per triangle corner, most detailed model first -> rgb image"""
    name, _, rgb = spec.partition(':')
    lo, mid, hi, crack = PALETTES[name]
    if rgb: mid = tuple(float(x) for x in rgb.split(',')); lo = tuple(.28 * x for x in mid); hi = tuple(255 - .55 * (255 - x) for x in mid)
    lo, mid, hi = (np.array(c, np.float32) / 255 for c in (lo, mid, hi))
    img = np.zeros((size, size, 3), np.float32); filled = np.zeros((size, size), bool); rng = np.random.default_rng(7)
    for pos, nrm, uv, height in parts:
        T, P, N = [], [], []
        e = np.abs(uv - np.roll(uv, 1, 1)).max((1, 2)) * size
        steps = np.clip(2 ** np.ceil(np.log2(np.maximum(e * 1.5, 1))), 1, 512).astype(int)
        for n in np.unique(steps):
            a, b = np.meshgrid(np.arange(n), np.arange(n), indexing='ij'); k = a + b < n
            w = np.column_stack([a[k] + 1 / 3, b[k] + 1 / 3]) / n; w = np.column_stack([1 - w.sum(1), w]).astype(np.float32)
            sel = np.flatnonzero(steps == n)
            for c in np.array_split(sel, max(1, len(sel) * len(w) // 2000000 + 1)):
                xy = np.floor(np.einsum('kc,tcd->tkd', w, uv[c]) * size).astype(np.int64) % size
                t = (xy[..., 1] * size + xy[..., 0]).ravel(); order = rng.permutation(len(t))
                # keep at most three samples per texel
                srt = order[np.argsort(t[order], kind='stable')]; ts = t[srt]
                rank = np.arange(len(ts)) - np.searchsorted(ts, ts); keep = srt[rank < 3]
                tri, bar = c[keep // len(w)], w[keep % len(w)]
                T.append(t[keep]); P.append(np.einsum('nc,ncd->nd', bar, pos[tri])); N.append(np.einsum('nc,ncd->nd', bar, nrm[tri]))
        T, P, N = np.concatenate(T), np.concatenate(P), np.concatenate(N)
        N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-6)
        if name == 'backdrop':
            v = np.clip(1.15 - np.hypot(T % size / size - .5, (T // size) / size - .45) * 1.9, 0, 1); col = lo + (hi - lo) * v[:, None] ** 1.5
        else:
            area = np.linalg.norm(np.cross(pos[:, 1] - pos[:, 0], pos[:, 2] - pos[:, 0]), axis=1) + 1e-9
            t = rng.choice(len(pos), 40000, p=area / area.sum()); b = rng.dirichlet((1, 1, 1), 40000)
            tree = cKDTree(np.einsum('nc,ncd->nd', b, pos[t]))
            def bend(rad, k):                          # > 0 in crevices, < 0 on edges
                d, i = tree.query(P, k, distance_upper_bound=rad, workers=-1); ok = np.isfinite(d) & (d > rad * .05)
                v = tree.data[np.where(ok, i, 0)] - P[:, None]
                return ((np.einsum('nkd,nd->nk', v, N) / np.maximum(d, 1e-6)) * ok).sum(1) / np.maximum(ok.sum(1), 3)
            fine, broad = bend(.02 * height, 24), bend(.07 * height, 48)
            q = P / height; f = sum(noise3(q * m + 5 * i, i) / 2 ** i for i, m in enumerate((14, 31, 67, 140))) / 1.875
            ridge = 1 - np.abs(2 * noise3(q * 22 + 3 * (f[:, None] - .5), 11) - 1); ridge = np.clip((ridge - .93) / .07, 0, 1) * (noise3(q * 6, 12) > .5)
            cav = np.clip(fine * 1.5, 0, 1) + np.clip(broad * 1.6, 0, 1); edge = np.clip(-fine * 1.8, 0, 1)
            if name == 'glow': shade = .75 - .9 * np.clip(broad, 0, .6) + .5 * edge + .5 * (f - .5)
            else: shade = .54 + 1.1 * (f - .5) - 1.05 * cav + .5 * edge + .13 * N[:, 2] - crack * .5 * ridge
            shade = np.clip(shade, 0, 1)[:, None]
            col = np.where(shade < .5, lo + (mid - lo) * shade * 2, mid + (hi - mid) * (shade * 2 - 1))
        cnt = np.bincount(T, minlength=size * size); acc = np.stack([np.bincount(T, col[:, i], size * size) for i in range(3)], 1)
        new = (cnt > 0) & ~filled.ravel(); img.reshape(-1, 3)[new] = acc[new] / cnt[new][:, None]; filled.ravel()[new] = True
    if not filled.all():
        i = ndimage.distance_transform_edt(~filled, return_distances=False, return_indices=True); img = img[tuple(i)]
    return np.clip(img * (1 if name in ('glow', 'backdrop') else brightness / 1.25), 0, 1)


# ------------------------------------------------------------------ mesh reduction
def weld(g):
    key = np.column_stack([np.round(g.pos * 1000), np.round(g.uv[0] * 8192), g.vgrp]).astype(np.int64)
    _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
    inv = inv.reshape(-1)
    nrm = np.zeros((len(first), 3)); np.add.at(nrm, inv, g.nrm)
    ln = np.linalg.norm(nrm, axis=1); bad = ln < 0.3
    nrm[bad] = g.nrm[first][bad]
    g.nrm = (nrm / np.maximum(np.linalg.norm(nrm, axis=1), 1e-9)[:, None]).astype(np.float32)
    g.pos, g.vgrp, g.uv = g.pos[first], g.vgrp[first], [u[first] for u in g.uv]
    t = inv[g.tri]
    g.tri = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]


def simplify(g, target):
    """quadric edge collapse onto existing vertices; never merges different bones or UV seams"""
    weld(g)
    if len(g.tri) <= target: return
    _, P = np.unique(np.round(g.pos * 1000).astype(np.int64), axis=0, return_inverse=True)
    P = P.reshape(-1); np_ = P.max() + 1
    X = np.zeros((np_, 3)); X[P] = g.pos
    tri = [list(map(int, t)) for t in g.tri]
    P = P.tolist(); grp = g.vgrp.tolist(); groups = [frozenset(x) for x in g.groups]
    alive = [True] * len(tri); fan = [set() for _ in range(np_)]
    Q = np.zeros((np_, 4, 4)); edges = {}
    for i, t in enumerate(tri):
        a, b, c = (P[v] for v in t)
        n = np.cross(X[b] - X[a], X[c] - X[a]); area = np.linalg.norm(n)
        for v in (a, b, c): fan[v].add(i)
        for e in ((a, b), (b, c), (c, a)): edges.setdefault((min(e), max(e)), []).append((i, n))
        if area < 1e-12: continue
        n = n / area; q = np.append(n, -n @ X[a]); q = np.outer(q, q) * area
        Q[a] += q; Q[b] += q; Q[c] += q
    for (a, b), l in edges.items():                   # keep open borders in place
        if len(l) == 1:
            d = X[b] - X[a]; n = np.cross(d, l[0][1]); ln = np.linalg.norm(n)
            if ln > 1e-12:
                n /= ln; q = np.append(n, -n @ X[a]); q = np.outer(q, q) * (d @ d) * 3
                Q[a] += q; Q[b] += q
    X4 = np.column_stack([X, np.ones(np_)])
    gone = [False] * np_; heap = []; stamp = [0] * np_

    def push(u, v):
        for a, b in ((u, v), (v, u)):
            c = float(X4[b] @ (Q[a] + Q[b]) @ X4[b]) + 1e-7 * float(((X[a] - X[b]) ** 2).sum())
            heapq.heappush(heap, (c, a, b, stamp[a], stamp[b]))
    for a, b in edges: push(a, b)
    count = len(tri)
    while count > target and heap:
        _, u, v, su, sv = heapq.heappop(heap)
        if gone[u] or gone[v] or su != stamp[u] or sv != stamp[v]: continue
        shared = [i for i in fan[u] if i in fan[v]]
        if not shared: continue
        remap, ok = {}, True
        for i in shared:
            cu = next(x for x in tri[i] if P[x] == u); cv = next(x for x in tri[i] if P[x] == v)
            if remap.setdefault(cu, cv) != cv or not (groups[grp[cu]] & groups[grp[cv]]): ok = False; break
        if not ok: continue
        for i in fan[u]:
            if i in fan[v]: continue
            t = tri[i]; cu = next(x for x in t if P[x] == u)
            if cu not in remap: ok = False; break
            p = [X[P[x]] for x in t]; q = [X[v] if P[x] == u else X[P[x]] for x in t]
            n0 = np.cross(p[1] - p[0], p[2] - p[0]); n1 = np.cross(q[1] - q[0], q[2] - q[0])
            if n0 @ n1 < 0.2 * np.linalg.norm(n0) * np.linalg.norm(n1) + 1e-14: ok = False; break
        if not ok: continue
        for i in list(fan[u]):
            if i in fan[v]:
                for x in tri[i]: fan[P[x]].discard(i)
                alive[i] = False; count -= 1
            else:
                tri[i] = [remap.get(x, x) if P[x] == u else x for x in tri[i]]; fan[v].add(i)
        fan[u].clear(); gone[u] = True; Q[v] += Q[u]; stamp[v] += 1
        for w in {P[x] for i in fan[v] for x in tri[i]} - {v}: push(v, w)
    g.tri = np.array([t for t, a in zip(tri, alive) if a], np.int64).reshape(-1, 3)


def subset(g, tri):
    used, inv = np.unique(tri, return_inverse=True)
    n = Geoset(); n.__dict__.update(g.__dict__)
    n.pos, n.nrm, n.vgrp, n.uv = g.pos[used], g.nrm[used], g.vgrp[used], [u[used] for u in g.uv]
    n.tri = inv.reshape(-1, 3)
    ids, gi = np.unique(n.vgrp, return_inverse=True)
    n.groups, n.vgrp = [g.groups[i] for i in ids], gi.reshape(-1)
    return n


def split_limits(g):
    """classic: 8 bit matrix group index, 16 bit vertex index"""
    out, cur, verts, grps = [], [], set(), set()
    if len(g.groups) <= 255 and len(g.pos) <= 65535: return [g]
    order = np.argsort(g.vgrp[g.tri].min(1), kind='stable')
    for t in g.tri[order]:
        v = set(map(int, t)); q = {int(g.vgrp[x]) for x in t}
        if cur and (len(verts | v) > 65535 or len(grps | q) > 255):
            out.append(subset(g, np.array(cur))); cur, verts, grps = [], set(), set()
        cur.append(t); verts |= v; grps |= q
    return out + [subset(g, np.array(cur))]


def write_geoset(g, idmap):
    n = len(g.pos)
    t = lambda tag, c, a: tag + p32(c) + a
    mats = [idmap[b] for q in g.groups for b in q]
    b = (t(b'VRTX', n, g.pos.astype('<f4').tobytes()) + t(b'NRMS', n, g.nrm.astype('<f4').tobytes())
         + t(b'PTYP', 1, p32(4)) + t(b'PCNT', 1, p32(g.tri.size)) + t(b'PVTX', g.tri.size, g.tri.astype('<u2').tobytes())
         + t(b'GNDX', n, g.vgrp.astype('u1').tobytes()) + t(b'MTGC', len(g.groups), np.array([len(q) for q in g.groups], '<u4').tobytes())
         + t(b'MATS', len(mats), np.array(mats, '<u4').tobytes()) + struct.pack('<III', g.mat, g.selgrp, g.selflag)
         + g.extent + p32(len(g.seqext)) + b''.join(g.seqext) + b'UVAS' + p32(len(g.uv))
         + b''.join(t(b'UVBS', n, u.astype('<f4').tobytes()) for u in g.uv))
    return p32(len(b) + 4) + b


# ------------------------------------------------------------------ the conversion
class Converter:
    def __init__(s, opt, out, finder):
        s.opt, s.out, s.finder, s.baked, s.files, s.linked = opt, out, finder, {}, {}, {}
        s.meshes, s.made, s.pack = {}, [], 'model'
        s.palettes = {k.lower(): v for k, v in (p.split('=', 1) for p in opt.paint)}

    def survey(s, models):
        """remember which triangles use which missing texture, over all models of the pack"""
        s.pack = (min((m.stem for m in models), key=len)).replace(' ', '_'); found = []
        for m in models:
            ch = {}
            for t, b in read_chunks(m.read_bytes()): ch[t] = ch.get(t, b'') + b
            v = u32(ch[b'VERS'], 0)
            if v > 1000: continue
            tex = [cstr(ch[b'TEXS'][i + 4:i + 264]) for i in range(0, len(ch.get(b'TEXS', b'')), 268)]
            mats = read_materials(ch.get(b'MTLS', b''), v); gs = [read_geoset(b, v) for b in sized(ch.get(b'GEOS', b''))]
            lods = [g.lod for g in gs if g.lod != NONE]; best = min(lods, default=None, key=lambda x: (abs(x - s.opt.lod), x))
            gs = [g for g in gs if g.lod in (best, NONE) and 'HD' in mats[g.mat]['shader'].upper()]
            if not gs: continue
            body = [g for g in gs if 'background' not in g.name.lower()] or gs
            H = float(np.percentile(np.concatenate([g.pos for g in body]), 99, 0)[2] - np.percentile(np.concatenate([g.pos for g in body]), 1, 0)[2])
            found.append((-sum(len(g.tri) for g in gs), m.name, gs, mats, tex, max(H, 1)))
        for _, _, gs, mats, tex, H in sorted(found, key=lambda x: x[:2]):
            by = {}
            for g in gs: by.setdefault(tex[mats[g.mat]['layers'][0]['tex']], []).append(g)
            for d, l in by.items():
                c = lambda k: np.concatenate([(g.uv[0] if k == 'uv' else getattr(g, k))[g.tri] for g in l]).astype(np.float32)
                parts, team = s.meshes.setdefault(d, ([], []))
                parts.append((c('pos'), c('nrm'), c('uv'), H))
                team += [g.name for g in l if 'team' in g.name.lower() and 'col' in g.name.lower()]

    def save_tex(s, stem, rgb, alpha=None):
        name = f'{s.opt.prefix}{stem}.blp'
        s.files[name] = 1
        write_blp(s.out / Path(name.replace('\\', '/')), rgb, alpha)
        return name

    def load_sd(s, path):
        """texture used by an ordinary (non HD) layer"""
        if path in s.baked: return s.baked[path]
        name = path.replace('/', '\\')
        f = s.finder.find(path)
        if f is not None and f.is_relative_to(s.finder.local):
            a = s.finder.load(path); w, h = sd_size(a.shape[1], a.shape[0], s.opt.max_texture); a = resize(a, w, h)
            name = s.save_tex(Path(path.replace('\\', '/')).stem, a[..., :3], a[..., 3] if a[..., 3].min() < .99 else None)
        else:
            name = name.rsplit('.', 1)[0] + '.blp'    # stock texture, exists in classic under .blp
        s.baked[path] = name
        return name

    def hd_textures(s, paths, filt, has_tc):
        """-> dict(kind -> texture name), teamcolour mask, cutout mask"""
        key = (paths, filt, has_tc)
        if key in s.baked: return s.baked[key]
        diff, nrm, orm, emi = paths
        stem = Path(diff.replace('\\', '/')).stem
        stem = stem[:-8] if stem.lower().endswith('_diffuse') else stem
        r = dict(plain=None, tc=None, glow=None, tcmask=None, cut=None)
        mode = s.opt.missing
        if mode != 'grey' and s.finder.find(diff) is None:
            if mode == 'link':                         # point at the HD file inside the player's installation (1.32+)
                link = lambda p: 'war3.w3mod:_hd.w3mod:' + p.replace('/', '\\').rsplit('.', 1)[0] + '.dds'
                r['plain'], r['cut'] = link(diff), (True if filt == 1 else None)
                r['glow'] = link(emi) if emi else None
            else:
                spec = s.palettes.get(stem.lower()) or guess_palette(stem)
                parts, team = s.meshes[diff]; size = s.opt.max_texture
                rgb = paint([p for p in parts], spec, size if spec != 'backdrop' else 128, s.opt.brightness)
                r['unlit'] = spec.split(':')[0] in ('glow', 'backdrop'); name = f'{s.pack}_{stem}'
                if team and has_tc:
                    lum = np.clip(rgb.max(2) * 1.3, 0, 1); m_ = .8; a = 1 - m_ * lum
                    r['tc'] = s.save_tex(name + '_TC', np.clip(rgb * (1 - m_) / np.maximum(a, 1e-3)[..., None], 0, 1), a)
                else: r['plain'] = s.save_tex(name, rgb)
                spec += ' + team colour' if r['tc'] else ''
                s.made.append(f'{stem}={spec}')
            s.linked[diff] = 1; s.baked[key] = r
            return r
        d = s.finder.load(diff)
        n, o, e = (s.finder.load(p) if p and not p.lower().endswith('textures/normal.blp') else None for p in (nrm, orm, emi))
        if d is None:                                  # neutral stand-in so the model still loads
            yy, xx = np.mgrid[:64, :64]
            v = 0.5 + 0.03 * np.sin(xx * .7) * np.cos(yy * .5)
            r['plain'] = s.save_tex(stem, np.stack([v * 1.05, v, v * .88], 2).astype(np.float32))
        else:
            w, h = sd_size(d.shape[1], d.shape[0], s.opt.max_texture)
            rgb = bake(d, n, o, s.opt.brightness, s.opt.relief)
            rgb = resize(rgb, w, h); al = resize(d[..., 3:], w, h)[..., 0]
            uses_alpha = filt != 0 and (al < .5).mean() > .002
            if uses_alpha: r['cut'] = al
            mask = resize(o[..., 3:], w, h)[..., 0] if o is not None and has_tc else None
            if mask is not None and mask.min() < .98 and (mask > .15).mean() > .002:
                lum = np.clip(rgb.max(2) * 1.15, 0, 1)
                a = 1 - mask * lum                     # team colour * brightness + rest, exactly
                r['tc'] = s.save_tex(stem + '_TC', np.clip(rgb * (1 - mask)[..., None] / np.maximum(a, 1e-3)[..., None], 0, 1), a)
                r['tcmask'] = mask
            if r['tc'] is None or uses_alpha: r['plain'] = s.save_tex(stem, rgb, al if uses_alpha else None)
            if e is not None and e[..., :3].max() > .12:
                w, h = sd_size(e.shape[1], e.shape[0], s.opt.max_texture)
                r['glow'] = s.save_tex(stem + '_Glow', resize(e[..., :3], w, h))
        s.baked[key] = r
        return r

    def convert(s, src, dst):
        opt = s.opt; ch = read_chunks(src.read_bytes()); chunk = {}
        for t, b in ch: chunk[t] = chunk.get(t, b'') + b
        version = u32(chunk[b'VERS'], 0)
        if version > 1000: raise Unsupported(f'MDX version {version}; this tool reads 800-1000')
        rep = dict(version=version, dropped=[], before=0, after=0)

        # sequences: classic wants them in time order
        seqs = [chunk.get(b'SEQS', b'')[i:i + 132] for i in range(0, len(chunk.get(b'SEQS', b'')), 132)]
        sorder = sorted(range(len(seqs)), key=lambda i: u32(seqs[i], 80))

        # nodes: popcorn effects do not exist in classic; ids must run in chunk order
        nodes = [n for t, b in ch if t in (b'BONE', b'LITE', b'HELP', b'ATCH', b'PREM', b'PRE2', b'CORN', b'RIBB', b'EVTS', b'CLID')
                 for n in read_nodes(t, b)]
        ref = {n.parent for n in nodes if n.parent != NONE}
        keep = []
        for n in nodes:
            if n.kind == 'CORN':
                rep['dropped'].append(n.name)
                if n.id not in ref: continue
                n.kind, n.head, n.tail, n.flags = 'HELP', b'', b'', n.flags & 0xFF
            keep.append(n)
        order = ['BONE', 'LITE', 'HELP', 'ATCH', 'PREM', 'PRE2', 'RIBB', 'EVTS', 'CLID']
        keep.sort(key=lambda n: order.index(n.kind))
        idmap = {n.id: i for i, n in enumerate(keep)}
        piv = chunk.get(b'PIVT', b'')
        pivots = b''.join((piv[n.id * 12:n.id * 12 + 12] or b'').ljust(12, b'\0') for n in keep)

        # geosets
        allg = [read_geoset(b, version) for b in sized(chunk.get(b'GEOS', b''))]
        lods = {g.lod for g in allg if g.lod != NONE}
        lod = min(lods, key=lambda x: (abs(x - opt.lod), x)) if lods else None
        geos = [(i, g) for i, g in enumerate(allg) if g.lod in (lod, NONE)]
        rep['before'] = total = sum(len(g.tri) for _, g in geos)
        mats = read_materials(chunk.get(b'MTLS', b''), version)
        tex = [(u32(chunk[b'TEXS'], i), cstr(chunk[b'TEXS'][i + 4:i + 264]), u32(chunk[b'TEXS'], i + 264))
               for i in range(0, len(chunk.get(b'TEXS', b'')), 268)]
        newtex, newmat, geosets, geoa = [], [], [], []

        def tid(rep_id, path, flags=3):
            k = (rep_id, path, flags)
            if k not in newtex: newtex.append(k)
            return newtex.index(k)

        def layer(filt, shading, texid, L, tracks=(), tva=None):
            b = struct.pack('<IIIIIf', filt, shading, texid, L['tva'], L['coord'], L['alpha']) + b''.join(tracks)
            return p32(len(b) + 4) + b

        def material(m, layers):
            b = m['priority'] + p32(m['flags'] & 0x39) + b'LAYS' + p32(len(layers)) + b''.join(layers)
            b = p32(len(b) + 4) + b
            if b not in newmat: newmat.append(b)
            return newmat.index(b)

        info = []
        for m in mats:
            hd = 'HD' in m['shader'].upper() or m['shader'].lower().startswith('shader_crystal')
            if not hd:
                ls = []
                for L in m['layers']:
                    if b'KMTF' in L['tracks']:         # flip book: register every frame in order
                        t = bytearray(L['tracks'][b'KMTF']); step = 8 if u32(t, 8) < 2 else 16
                        for q in range(16, len(t), step):
                            for w in range(4, step, 4):
                                r_, p_, f_ = tex[u32(t, q + w)] if u32(t, q + w) < len(tex) else tex[0]
                                t[q + w:q + w + 4] = p32(tid(r_, s.load_sd(p_) if p_ else '', f_))
                        L['tracks'][b'KMTF'] = bytes(t)
                    r_, p_, f_ = tex[L['tex']]
                    ls.append(layer(L['filter'], L['shading'], tid(r_, s.load_sd(p_) if p_ else '', f_), L,
                                    [v for k, v in L['tracks'].items() if k in (b'KMTA', b'KMTF')]))
                i = material(m, ls); info.append(dict(plain=i, tc=None, mask=None, vis=None)); continue
            D = m['layers'][0]
            get = lambda i: tex[m['layers'][i]['tex']][1] if len(m['layers']) > i else ''
            has_tc = any(tex[L['tex']][0] == 1 for L in m['layers'])
            emi = get(3) if 'black32' not in get(3).lower() else ''
            r = s.hd_textures((get(0), get(1), get(2), emi), D['filter'], has_tc)
            sh = D['shading'] | (0x10 if m['flags'] & 2 else 0) | (1 if r.get('unlit') else 0)
            glow = [layer(3, sh | 1, tid(0, r['glow']), D)] if r['glow'] else []
            wrap = tex[D['tex']][2]
            f = D['filter'] if D['filter'] != 1 else (1 if r['cut'] is not None else 0)
            tc = material(m, [layer(0, sh, tid(1, ''), D), layer(2, sh, tid(0, r['tc'], wrap), D)] + glow) if r['tc'] else None
            plain = material(m, [layer(f, sh, tid(0, r['plain'], wrap), D)] + glow) if r['plain'] else tc
            info.append(dict(plain=plain, tc=tc, mask=r['tcmask'], cut=r['cut'] is not None, vis=D['tracks'].get(b'KMTA')))

        old_ga = {}
        for b in sized(chunk.get(b'GEOA', b'')): old_ga[u32(b, 24)] = b
        for gi, g in geos:
            m = info[g.mat]; reduced = opt.max_tris and total > opt.max_tris
            # classic expects exactly one bounding box per sequence
            g.seqext = [g.seqext[i] for i in sorder] if len(g.seqext) == len(seqs) else [g.extent] * len(seqs)
            g.uv = g.uv[:1 + max(L['coord'] for L in mats[g.mat]['layers'])]
            if reduced: simplify(g, max(12, round(len(g.tri) * opt.max_tris / total)))
            parts = [(g, m['plain'])]
            if m['tc'] is not None:
                if not m['cut']: parts = [(g, m['tc'])]
                else:                                  # split by what each triangle needs the alpha for
                    k = np.array([(a, b, 6 - a - b) for a in range(7) for b in range(7 - a)]) / 6
                    uv = np.einsum('kc,tcu->tku', k, g.uv[mats[g.mat]['layers'][0]['coord']][g.tri]); H, W = m['mask'].shape
                    x = np.floor(uv[..., 0] * W).astype(int) % W; y = np.floor(uv[..., 1] * H).astype(int) % H
                    is_tc = (m['mask'][y, x] > .15).mean(1) > .05
                    parts = [(g, m['tc'], g.tri[is_tc]), (g, m['plain'], g.tri[~is_tc])]
            for p in parts:
                tri = p[2] if len(p) > 2 else p[0].tri
                if not len(tri): continue
                for q in split_limits(subset(p[0], tri)):
                    q.mat = p[1]; rep['after'] += len(q.tri); n = len(geosets); geosets.append(write_geoset(q, idmap))
                    ga = old_ga.get(gi)
                    if ga is None and m['vis'] is None: continue
                    alpha, flags, r_, g_, b_ = struct.unpack_from('<fIfff', ga or struct.pack('<IfIfffI', 28, 1, 0, 1, 1, 1, 0), 4)
                    tracks = ga[28:] if ga else b''
                    # classic ignores layer alpha on opaque layers, so hide parts through the geoset instead
                    if m['vis'] is not None and b'KGAO' not in tracks: tracks = b'KGAO' + m['vis'][4:] + tracks
                    b = struct.pack('<fIfffI', alpha, flags, r_, g_, b_, n) + tracks
                    geoa.append(p32(len(b) + 4) + b)

        # assemble
        out = {b'BONE': [], b'LITE': [], b'HELP': [], b'ATCH': [], b'PREM': [], b'PRE2': [], b'RIBB': [], b'EVTS': [], b'CLID': []}
        for i, n in enumerate(keep):
            struct.pack_into('<III', n.node, 84, i, idmap.get(n.parent, NONE), n.flags)
            tail = bytearray(n.tail)
            if n.kind == 'BONE': tail = struct.pack('<ii', -1, -1)
            if n.kind == 'RIBB': struct.pack_into('<I', tail, 44, info[u32(tail, 44)]['plain'])
            if n.kind == 'PRE2' and u32(tail, 155) < len(tex):
                r_, p_, f_ = tex[u32(tail, 155)]
                struct.pack_into('<I', tail, 155, tid(r_, s.load_sd(p_) if p_ else '', f_))
            body = bytes(n.node) + bytes(tail)
            out[n.kind.encode()].append(p32(len(body) + 4) + body if n.head else body)
        T = b''.join(p32(r) + p.encode('latin1').ljust(260, b'\0') + p32(f) for r, p, f in newtex)
        body = {b'SEQS': b''.join(seqs[i] for i in sorder), b'MTLS': b''.join(newmat), b'TEXS': T,
                b'GEOS': b''.join(geosets), b'GEOA': b''.join(geoa), b'PIVT': pivots, **{k: b''.join(v) for k, v in out.items()}}
        d = b'MDLX' + b'VERS' + p32(4) + p32(800)
        for t in (b'MODL', b'SEQS', b'GLBS', b'MTLS', b'TEXS', b'TXAN', b'GEOS', b'GEOA', b'BONE', b'LITE', b'HELP',
                  b'ATCH', b'PIVT', b'PREM', b'PRE2', b'RIBB', b'EVTS', b'CAMS', b'CLID'):
            b = body.get(t, chunk.get(t, b''))
            if b: d += t + p32(len(b)) + b
        dst.parent.mkdir(parents=True, exist_ok=True); dst.write_bytes(d)
        rep.update(geosets=len(geosets), nodes=len(keep))
        return rep


def convert_icons(folder, out):
    n = 0
    for f in sorted(folder.rglob('*')):
        if f.suffix.lower() in ('.dds', '.png', '.tga') and f.name.upper().startswith(('BTN', 'DISBTN', 'PASBTN', 'ATCBTN')):
            a = np.asarray(Image.open(f).convert('RGBA')).astype(np.float32) / 255
            sub = 'CommandButtonsDisabled' if f.name.upper().startswith('DIS') else 'CommandButtons'
            write_blp(out / 'ReplaceableTextures' / sub / (f.stem + '.blp'), resize(a, 64, 64)[..., :3]); n += 1
    return n


def main():
    ap = argparse.ArgumentParser(description='Reforged (HD) to classic (SD) Warcraft III model converter')
    ap.add_argument('input', nargs='+', help='.mdx file, folder or .zip')
    ap.add_argument('-o', '--out', default='classic', help='output folder (default: classic)')
    ap.add_argument('-t', '--textures', action='append', default=[], help='folder with extracted Reforged game files (repeatable)')
    ap.add_argument('--max-tris', type=int, default=8000, help='triangle budget per model, 0 = keep all (default 8000)')
    ap.add_argument('--max-texture', type=int, default=512, help='largest texture side (default 512)')
    ap.add_argument('--lod', type=int, default=0, help='LOD to use when the model has several; 0 = finest')
    ap.add_argument('--brightness', type=float, default=1.25)
    ap.add_argument('--relief', type=float, default=1.0, help='strength of the baked normal map, 0 = off')
    ap.add_argument('--prefix', default='war3mapImported\\', help='import path for the textures')
    ap.add_argument('--missing', choices=('paint', 'link', 'grey'), default='paint',
                    help='missing game textures: paint = make new ones from the mesh (default); link = reference the '
                         "HD file in the player's game, 1.32+, untested; grey = plain stand-in")
    ap.add_argument('--paint', action='append', default=[], metavar='TEXTURE=PALETTE[:R,G,B]',
                    help='palette for a painted texture, repeatable: ' + ', '.join(PALETTES))
    opt = ap.parse_args(); failed = False
    for inp in map(Path, opt.input):
        tmp = None
        if inp.suffix.lower() == '.zip':
            tmp = tempfile.TemporaryDirectory()
            with zipfile.ZipFile(inp) as z: z.extractall(tmp.name)
            folder = Path(tmp.name)
        else: folder = inp if inp.is_dir() else inp.parent
        models = [inp] if inp.suffix.lower() == '.mdx' else sorted(folder.rglob('*.mdx'))
        out = Path(opt.out) / inp.stem if len(opt.input) > 1 else Path(opt.out)
        finder = TextureFinder([folder] + opt.textures); finder.local = folder
        conv = Converter(opt, out, finder)
        try: conv.survey(models)
        except Unsupported: pass
        if not models: print(f'{inp}: no .mdx files found'); failed = True
        for m in models:
            try: r = conv.convert(m, out / m.name)
            except Unsupported as e: print(f'{m.name}: SKIPPED, {e}'); failed = True; continue
            print(f"{m.name}: v{r['version']} -> v800, {r['before']} -> {r['after']} triangles, {r['geosets']} geosets, {r['nodes']} nodes")
            if r['dropped']: print(f"  {len(r['dropped'])} PopcornFX effect(s) removed: {', '.join(dict.fromkeys(r['dropped']))}")
        if inp.suffix.lower() != '.mdx' and (n := convert_icons(folder, out)): print(f'{n} icon(s) converted')
        print(f'{len(conv.files)} texture(s) written')
        if conv.made: print('painted from the mesh: ' + ', '.join(conv.made))
        elif conv.linked: print(f'{len(conv.linked)} texture(s) linked to the installed game')
        if finder.missing:
            failed = True
            print('MISSING game textures (grey stand-ins where the diffuse is missing):')
            for p in sorted(finder.missing): print('   ', p)
        if tmp: tmp.cleanup()
    return 1 if failed else 0


if __name__ == '__main__':
    sys.exit(main())
