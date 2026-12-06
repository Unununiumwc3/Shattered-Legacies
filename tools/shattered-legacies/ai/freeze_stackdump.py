#!/usr/bin/env python3
"""Freeze post-mortem for Warcraft III under Proton / Wine (0.91.4): what was the dead main thread doing?

On Linux the "freeze" is the game's main thread dying of a native stack overflow (Proton log:
"err:virtual:virtual_setup_exception stack overflow ... (lo-limit-base)"): the window stays, nothing moves. The
thread's stack is still in the process memory, full of the frames of whatever recursed. This script reads it through
a live thread of the same process and names the recursion:

  - return addresses -> functions of Warcraft III.exe (the exe's own .pdata table, no symbols needed) and the cycle
    that repeats down the stack
  - C++ objects the frames point at -> class names (the exe's RTTI), also for the functions in the cycle when they are
    virtual (CUnit::vf12 = slot 12 of CUnit's vtable)
  - object ids (FourCC like 'A0FX', 'n06I', with names from mapdata) and strings on the stack and in those objects

Run it while the frozen game is STILL OPEN (closing the window throws the evidence away):

  sudo python3 tools/shattered-legacies/ai/freeze_stackdump.py

It writes freeze_postmortem_<date>_<time>/ in the current folder: report.txt (read / send this one), frames.tsv
(every frame), stack.bin + maps.txt + summary.json (raw, for a deeper look). Takes a few seconds to a minute.

Options: --pid N (the game process; default: the Warcraft process whose main thread is a zombie), --stack 0xLO-0xHI
(default: from the Proton log line, else the anonymous region with the most return addresses), --log FILE (Proton
log; default: newest ~/steam-*.log with a stack overflow line), --repo DIR (mapdata for names; default: this
checkout), --out DIR. Needs root or ptrace permission (reading another process' memory). Python 3.8+, no packages.
Tested by freeze_stackdump_check.py (a synthetic exe and stack).
"""
import argparse
import bisect
import collections
import datetime
import glob
import json
import os
import re
import struct
import sys

PAGE = 0x1000
SCN_EXECUTE = 0x20000000
SCN_WRITE = 0x80000000
SCN_READ = 0x40000000
UNW_FLAG_CHAININFO = 0x4
OVERFLOW = re.compile(r"stack overflow (\d+) bytes(?: in thread [0-9a-fA-F]+)? addr (0x[0-9a-fA-F]+) stack "
                      r"(0x[0-9a-fA-F]+) \((0x[0-9a-fA-F]+)-(0x[0-9a-fA-F]+)-(0x[0-9a-fA-F]+)\)")
NAME_FIELDS = ("unam", "anam", "gnam", "fnam", "bnam", "inam")
PRINTABLE = set(range(0x20, 0x7F))
ALNUM = set(b"0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz")
ALPHA = set(b"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz")


# ---- memory ----------------------------------------------------------------------------------------------------------

class ProcMem:
    """Reads another process' memory through /proc/<pid>/task/<tid>/mem."""

    def __init__(self, path):
        self._f = open(path, "rb", buffering=0)

    def read(self, addr, size):
        """Up to size bytes from addr; shorter (or b'') where the memory is not readable."""
        if addr < 0 or size <= 0:
            return b""
        try:
            self._f.seek(addr)
            data = self._f.read(size) or b""
        except (OSError, OverflowError, ValueError):
            data = b""
        if len(data) == size or size <= PAGE:
            return data
        out = bytearray(data)  # a big read failed part-way: continue page by page, stop at the first hole
        pos = addr + len(data)
        end = addr + size
        while pos < end:
            n = min(end - pos, PAGE - (pos % PAGE))
            try:
                self._f.seek(pos)
                chunk = self._f.read(n) or b""
            except (OSError, OverflowError, ValueError):
                chunk = b""
            out += chunk
            if len(chunk) < n:
                break
            pos += n
        return bytes(out)


class Cache:
    """Page cache over a memory reader (the analysis does many small reads)."""

    def __init__(self, mem):
        self.mem = mem
        self.pages = {}

    def page(self, p):
        data = self.pages.get(p)
        if data is None:
            data = self.mem.read(p, PAGE)
            self.pages[p] = data
        return data

    def read(self, addr, size):
        out = bytearray()
        while size > 0:
            p = addr - addr % PAGE
            data = self.page(p)
            o = addr - p
            n = min(size, PAGE - o)
            chunk = data[o:o + n]
            out += chunk
            if len(chunk) < n:
                break
            addr += n
            size -= n
        return bytes(out)

    def qword(self, addr):
        data = self.read(addr, 8)
        return struct.unpack("<Q", data)[0] if len(data) == 8 else None

    def cstr(self, addr, limit=256):
        data = self.read(addr, limit)
        end = data.find(b"\0")
        return data[:end] if end >= 0 else None


def read_filled(mem, lo, hi):
    """lo..hi with unreadable pages as zeros (the guard pages at the bottom of a stack are not readable)."""
    out = bytearray()
    pos = lo
    while pos < hi:
        n = min(hi - pos, 0x100000)
        data = mem.read(pos, n)
        if len(data) == n:
            out += data
            pos += n
            continue
        for p in range(pos, pos + n, PAGE):  # a hole somewhere in this chunk: page by page
            m = min(PAGE, pos + n - p)
            chunk = mem.read(p, m)
            out += chunk + b"\0" * (m - len(chunk))
        pos += n
    return bytes(out)


# ---- maps / modules --------------------------------------------------------------------------------------------

Mapping = collections.namedtuple("Mapping", "lo hi perms offset path")


def parse_maps(text):
    maps = []
    for line in text.splitlines():
        parts = line.split(None, 5)
        if len(parts) < 5 or "-" not in parts[0]:
            continue
        lo, hi = (int(x, 16) for x in parts[0].split("-"))
        maps.append(Mapping(lo, hi, parts[1], int(parts[2], 16), parts[5].strip() if len(parts) > 5 else ""))
    maps.sort()
    return maps


class Maps:
    def __init__(self, maps):
        self.maps = maps
        self.los = [m.lo for m in maps]

    def find(self, addr):
        i = bisect.bisect_right(self.los, addr) - 1
        if i >= 0 and addr < self.maps[i].hi:
            return self.maps[i]
        return None


IMAGE_EXT = re.compile(r"\.(exe|dll|pyd|drv|sys|ocx|cpl|acm|ax|tlb)$", re.I)


def strip_deleted(path):
    return path[:-10] if path.endswith(" (deleted)") else path


def anon_like(path):
    """True for anonymous memory and for Wine's memfd copies ('/memfd:wine-mapping (deleted)'), which have no file."""
    path = strip_deleted(path)
    return not path or os.path.basename(path).startswith("memfd:")


class PE:
    """A PE32+ image mapped in memory. The headers come from memory, or from the file on disk (header= / file_path=)
    when the image's header page cannot be found or read in memory."""

    def __init__(self, cache, base, path, header=None, file_path=None):
        self.base = base
        self.path = path
        self.file_path = file_path
        self.name = re.split(r"[\\/]", path)[-1] or path
        h = header if header is not None else cache.read(base, PAGE)
        if len(h) < 0x40 or h[:2] != b"MZ":
            raise ValueError("no MZ header")
        lfanew = struct.unpack_from("<I", h, 0x3C)[0]
        if lfanew + 24 + 240 > len(h) or h[lfanew:lfanew + 4] != b"PE\0\0":
            raise ValueError("no PE header")
        fh = lfanew + 4
        nsec = struct.unpack_from("<H", h, fh + 2)[0]
        opt_size = struct.unpack_from("<H", h, fh + 16)[0]
        opt = fh + 20
        if struct.unpack_from("<H", h, opt)[0] != 0x20B:
            raise ValueError("not PE32+")
        self.size = struct.unpack_from("<I", h, opt + 56)[0]
        self.stack_reserve = struct.unpack_from("<Q", h, opt + 72)[0]
        ndirs = min(struct.unpack_from("<I", h, opt + 108)[0], 16)
        self.dirs = [struct.unpack_from("<II", h, opt + 112 + 8 * i) for i in range(ndirs)]
        self.sections = []
        self.raw = []  # (rva, virtual size, file offset, file size) per section
        sec = opt + opt_size
        for i in range(nsec):
            o = sec + 40 * i
            if o + 40 > len(h):
                break
            name = h[o:o + 8].rstrip(b"\0").decode("latin1")
            vsize, va, rsize, rptr = struct.unpack_from("<IIII", h, o + 8)
            chars = struct.unpack_from("<I", h, o + 36)[0]
            self.sections.append((name, va, vsize, chars))
            self.raw.append((va, vsize, rptr, rsize))
        self.exec_ranges = [(va, va + vs) for _, va, vs, ch in self.sections if ch & SCN_EXECUTE]
        self.begins, self.ends, self.unwind = [], [], []
        self._primary = {}

    def is_exec(self, rva):
        return any(a <= rva < b for a, b in self.exec_ranges)

    def readonly_sections(self):
        return [(n, va, vs) for n, va, vs, ch in self.sections
                if ch & SCN_READ and not ch & (SCN_EXECUTE | SCN_WRITE)]

    def data_sections(self):
        return [(n, va, vs) for n, va, vs, ch in self.sections if ch & SCN_READ and not ch & SCN_EXECUTE]

    def file_read(self, rva, size):
        """size bytes at rva from the file on disk (for a header or table that memory does not give)."""
        if not self.file_path:
            return b""
        for va, vs, rp, rs in self.raw:
            if va <= rva < va + max(vs, rs) and rp:
                try:
                    with open(self.file_path, "rb") as f:
                        f.seek(rp + rva - va)
                        return f.read(min(size, max(0, rs - (rva - va))))
                except OSError:
                    return b""
        return b""

    def load_pdata(self, mem):
        if len(self.dirs) <= 3 or not self.dirs[3][0] or not self.dirs[3][1]:
            return
        rva, size = self.dirs[3]
        data = mem.read(self.base + rva, size)
        if not self._sane_pdata(data) and self.file_path:
            data = self.file_read(rva, size) or data  # memory gave nothing sensible (protected): the file's table
        rows = [r for r in struct.iter_unpack("<III", data[:len(data) // 12 * 12]) if r[0] or r[1]]
        rows.sort()
        self.begins = [r[0] for r in rows]
        self.ends = [r[1] for r in rows]
        self.unwind = [r[2] for r in rows]

    def _sane_pdata(self, data):
        rows = [r for r in struct.iter_unpack("<III", data[:min(len(data), 12 * 2000) // 12 * 12]) if r[0] or r[1]]
        if len(rows) < 2:
            return False
        good = sum(1 for (b, e, u), (b2, _, _) in zip(rows, rows[1:])
                   if b < e <= b2 and e - b < 0x100000 and u < self.size)
        return good >= 0.9 * (len(rows) - 1)

    def function(self, cache, rva):
        """Begin RVA of the (primary) function containing rva, or None. Follows chained unwind info, so a function
        split into several fragments counts once."""
        i = bisect.bisect_right(self.begins, rva) - 1
        if i < 0 or rva >= self.ends[i]:
            return None
        begin = self.begins[i]
        if begin in self._primary:
            return self._primary[begin]
        b, u = begin, self.unwind[i]
        for _ in range(32):
            if u & 1:  # points at another RUNTIME_FUNCTION
                rf = cache.read(self.base + (u & ~1), 12)
            else:
                ui = cache.read(self.base + u, 4)
                if len(ui) < 4 or not (ui[0] >> 3) & UNW_FLAG_CHAININFO:
                    break
                rf = cache.read(self.base + u + 4 + 2 * ((ui[2] + 1) & ~1), 12)
            if len(rf) < 12:
                break
            b, _, u = struct.unpack("<III", rf)
        self._primary[begin] = b
        return b


def file_header(path):
    try:
        with open(path, "rb") as f:
            h = f.read(PAGE)
        return h if h[:2] == b"MZ" else None
    except OSError:
        return None


def find_modules(cache, maps, exe_file=None):
    """PE images in the maps, sorted by base:
    1. a readable mapping at file offset 0 that starts with an MZ / PE32+ header (named by its file, or image@<address>
       when Wine copied it into anonymous memory);
    2. images of mapped .exe / .dll files whose header page is not found that way: headers read from the file, the base
       from the mapping at offset 0 or from a section mapped at its file offset;
    3. exe_file (the game's exe on disk) when it is still missing: the base where its first code section's bytes are."""
    mods = {}
    exe_size = None
    if exe_file and file_header(exe_file):
        try:
            exe_size = PE(cache, 0, exe_file, header=file_header(exe_file)).size
        except (ValueError, struct.error):
            exe_size = None
    for m in maps:
        path = strip_deleted(m.path)
        if m.offset != 0 or m.lo in mods or path.startswith("["):
            continue
        if path and not IMAGE_EXT.search(path) and not anon_like(path):
            continue
        if cache.read(m.lo, 2) != b"MZ":  # read through /proc also works for pages mapped without read access
            continue
        try:
            img = PE(cache, m.lo, path if path and not anon_like(path) else "image@0x%x" % m.lo)
        except (ValueError, struct.error):
            continue
        if anon_like(path) and exe_size and img.size == exe_size:
            img = PE(cache, m.lo, exe_file, file_path=exe_file)  # Wine's memfd copy of the game's exe
        mods[m.lo] = img
    covered = {m.path for m in mods.values()}
    by_path = collections.defaultdict(list)
    for m in maps:
        path = strip_deleted(m.path)
        if path and not path.startswith("[") and IMAGE_EXT.search(path) and path not in covered:
            by_path[path].append(m)
    for path, ms in by_path.items():
        h = file_header(path)
        if not h:
            continue
        try:
            probe = PE(cache, 0, path, header=h, file_path=path)
        except (ValueError, struct.error):
            continue
        cands = collections.Counter()
        for m in ms:
            if m.offset == 0:
                cands[m.lo] += 2
            for va, _, rp, _ in probe.raw:
                if rp and rp == m.offset and m.lo >= va:
                    cands[m.lo - va] += 1
        if cands:
            base = cands.most_common(1)[0][0]
            if base not in mods:
                mods[base] = PE(cache, base, path, header=h, file_path=path)
    if exe_file and not any(m.name.lower() == os.path.basename(exe_file).lower() for m in mods.values()):
        base = locate_image(cache, maps, exe_file)
        if base is not None and base not in mods:
            mods[base] = PE(cache, base, exe_file, header=file_header(exe_file), file_path=exe_file)
    return [mods[b] for b in sorted(mods)]


def locate_image(cache, maps, path):
    """Base address of an image of the file at path that Wine copied into anonymous memory: the mapping whose start
    holds the bytes of the file's first code section."""
    h = file_header(path)
    if not h:
        return None
    try:
        probe = PE(cache, 0, path, header=h, file_path=path)
    except (ValueError, struct.error):
        return None
    code = [(va, vs) for (n, va, vs, ch) in probe.sections if ch & SCN_EXECUTE]
    if not code:
        return None
    va = code[0][0]
    sig = probe.file_read(va, 256)
    if len(sig) < 64 or len(set(sig)) < 8:
        return None
    for m in maps:
        if "r" in m.perms and m.lo >= va and cache.read(m.lo, len(sig)) == sig:
            return m.lo - va
    return None


class HeaderlessImage(PE):
    """An image whose header is gone (a protected exe): base from its RTTI, extent from the mappings around it; the
    parts that are not readable data count as code. No .pdata, so frames are not grouped into functions."""

    def __init__(self, base, size, name, maps):  # no PE header to parse: PE.__init__ is not called
        self.base, self.size, self.path, self.name, self.file_path = base, size, name, name, None
        self.stack_reserve = 0
        self.dirs, self.raw, self.begins, self.ends, self.unwind = [], [], [], [], []
        self._primary = {}
        self.sections = []
        for m in maps:
            if m.hi <= base or m.lo >= base + size:
                continue
            lo, hi = max(m.lo, base), min(m.hi, base + size)
            data = "r" in m.perms and "x" not in m.perms
            chars = SCN_READ | (SCN_WRITE if "w" in m.perms else 0) if data else SCN_EXECUTE
            self.sections.append((m.perms, lo - base, hi - lo, chars))
        self.exec_ranges = [(va, va + vs) for _, va, vs, ch in self.sections if ch & SCN_EXECUTE]


def locate_by_strings(cache, path, ptrs):
    """Base of the exe at path from strings the stack points at: a string at address A that the file holds at RVA R
    gives base = A - R. Bases must be 64 KiB aligned; the most votes win."""
    try:
        with open(path, "rb") as f:
            data = f.read()
        probe = PE(cache, 0, path, header=data[:PAGE], file_path=path)
    except (OSError, ValueError, struct.error):
        return None
    votes = collections.Counter()
    for a in ptrs:
        text = cache.cstr(a, 256)
        if not text or len(text) < 6:
            continue
        start = 0
        for _ in range(8):
            o = data.find(text + b"\0", start)
            if o < 0:
                break
            start = o + 1
            for va, _, rp, rs in probe.raw:
                if rp <= o < rp + rs and (a - (va + o - rp)) % 0x10000 == 0:
                    votes[a - (va + o - rp)] += 1
    return votes.most_common(1)[0][0] if votes else None


def locate_by_rtti(mem, maps, near, span=0x20000000):
    """Base of a headerless image near an address: every RTTI complete object locator holds its own RVA (pSelf), so
    position - pSelf is the base for all of them. Needs 20+ agreeing locators in readable anonymous / memfd memory."""
    votes = collections.Counter()
    for m in maps:
        if "r" not in m.perms or not anon_like(m.path) or abs(m.lo - near) > span or m.hi - m.lo > 0x4000000:
            continue
        data = mem.read(m.lo, m.hi - m.lo)
        for mt in re.finditer(b"(?=\x01\x00\x00\x00)", data):
            off = mt.start()
            if off % 4 or off + 24 > len(data):
                continue
            _, _, _, td, chd, pself = struct.unpack_from("<6I", data, off)
            if pself and td and chd and m.lo + off > pself and (m.lo + off - pself) % 0x10000 == 0:
                votes[m.lo + off - pself] += 1
    if not votes:
        return None
    base, n = votes.most_common(1)[0]
    return base if n >= 20 else None


def image_extent(maps, base, limit=0x10000000):
    """Size of the anonymous / memfd mappings from base on (gaps up to 1 MiB allowed)."""
    end = base
    for m in maps:
        if m.hi <= base:
            continue
        if m.lo > end + 0x100000 or m.lo - base > limit or not anon_like(m.path):
            break
        end = max(end, m.hi)
    return end - base


def code_verifiable(cache, img, vals):
    """False when the image's code cannot be read as code (encrypted / protected): then any stack value in its code
    sections counts as a frame, without the check for a CALL in front of it."""
    cands = collections.Counter(v for v in vals if img.base <= v < img.base + img.size and img.is_exec(v - img.base))
    top = [v for v, _ in cands.most_common(40)]
    if not top:
        return True
    return sum(1 for v in top if call_before(cache.read(v - 8, 8))) >= 0.3 * len(top)


def pick_exe(modules, exe_hint, frames=None):
    """The game's exe: by file name, else the image with the most return addresses on the stack, else the largest."""
    named = [m for m in modules if m.name.lower() == exe_hint.lower()]
    if named:
        return named[0]
    if frames:
        top = collections.Counter(f.module.name for f in frames).most_common(1)
        if top:
            return next(m for m in modules if m.name == top[0][0])
    return max(modules, key=lambda m: m.size) if modules else None


class Modules:
    def __init__(self, mods):
        self.mods = mods
        self.bases = [m.base for m in mods]

    def find(self, addr):
        i = bisect.bisect_right(self.bases, addr) - 1
        if i >= 0 and addr < self.mods[i].base + self.mods[i].size:
            return self.mods[i]
        return None

    def name(self, addr):
        m = self.find(addr)
        return "%s+0x%x" % (m.name, addr - m.base) if m else "0x%x" % addr


# ---- frames --------------------------------------------------------------------------------------------------------

def call_before(code):
    """True if the bytes right before a return address end with a CALL (E8 rel32 or FF /2 with any addressing)."""
    n = len(code)
    if n >= 5 and code[n - 5] == 0xE8:
        return True
    for k in range(2, min(8, n) + 1):
        i = n - k
        j = i + 1 if 0x40 <= code[i] <= 0x4F else i
        if j + 1 >= n or code[j] != 0xFF:
            continue
        modrm = code[j + 1]
        mod, reg, rm = modrm >> 6, (modrm >> 3) & 7, modrm & 7
        if reg != 2:
            continue
        length = (j - i) + 2
        if mod != 3 and rm == 4:
            if j + 2 >= n:
                continue
            length += 1
            if mod == 0 and (code[j + 2] & 7) == 5:
                length += 4
        if mod == 0 and rm == 5:
            length += 4
        elif mod == 1:
            length += 1
        elif mod == 2:
            length += 4
        if length == k:
            return True
    return False


Frame = collections.namedtuple("Frame", "addr ret module rva func")


def scan_frames(stack, lo, modules, cache, loose=()):
    """Return addresses on the stack: values that point into an executable section right after a CALL (for modules in
    loose: any value in an executable section). Lowest address first (= innermost: the stack grows down)."""
    frames = []
    checked = {}
    for off in range(0, len(stack) - 7, 8):
        q = struct.unpack_from("<Q", stack, off)[0]
        if q < 0x10000:
            continue
        mod = modules.find(q)
        if mod is None:
            continue
        rva = q - mod.base
        ok = checked.get(q)
        if ok is None:
            ok = mod.is_exec(rva) and (mod in loose or call_before(cache.read(q - 8, 8)))
            checked[q] = ok
        if ok:
            frames.append(Frame(lo + off, q, mod, rva, mod.function(cache, rva)))
    return frames


def frame_key(f):
    return (f.module.name, f.func if f.func is not None else f.rva)


def find_cycle(keys):
    """(period, repetitions, start index, share of the frames that repeat with that period) of the dominant cycle."""
    if len(keys) < 4:
        return None
    top = collections.Counter(keys).most_common(1)[0][0]
    pos = [i for i, k in enumerate(keys) if k == top]
    if len(pos) < 3:
        return None
    period, reps = collections.Counter(b - a for a, b in zip(pos, pos[1:])).most_common(1)[0]
    if period <= 0:
        return None
    same = sum(1 for i in range(len(keys) - period) if keys[i] == keys[i + period])
    start = pos[len(pos) // 2]
    return period, reps + 1, start, same / max(1, len(keys) - period)


# ---- RTTI ----------------------------------------------------------------------------------------------------------

def demangle(name):
    """'.?AVCUnit@@' -> 'CUnit', '.?AVInner@Outer@@' -> 'Outer::Inner' (templates stay as they are)."""
    if not (name.startswith(".?AV") or name.startswith(".?AU")):
        return name
    body = name[4:]
    if body.endswith("@@"):
        body = body[:-2]
    if "?$" in body:
        return body
    return "::".join(reversed([p for p in body.split("@") if p]))


def scan_rtti(cache, mem, pe):
    """(vtable address -> class, function begin RVA -> ['Class::vfN', ...], number of classes) from the image's RTTI:
    complete object locators (signature 1, pSelf = own RVA) and the vtables right after a pointer to one."""
    lo_img, hi_img = pe.base, pe.base + pe.size
    cols = {}
    sections = []
    ro = [s for s in pe.readonly_sections() if s[0] not in (".rsrc", ".reloc", ".pdata")]
    for _, va, vs in [s for s in ro if s[0] == ".rdata"] or ro:
        data = mem.read(pe.base + va, vs)
        sections.append((va, data))
        for m in re.finditer(b"(?=\x01\x00\x00\x00)", data):
            off = m.start()
            if off % 4 or off + 24 > len(data):
                continue
            _, _, _, td, _, self_rva = struct.unpack_from("<6I", data, off)
            if self_rva != va + off or not 0 < td < pe.size:
                continue
            raw = cache.cstr(pe.base + td + 16, 512)
            if raw and raw.startswith(b".?A"):
                cols[pe.base + va + off] = demangle(raw.decode("latin1"))
    vt2cls, fn2cls = {}, collections.defaultdict(list)
    for va, data in sections:
        qs = struct.unpack("<%dQ" % (len(data) // 8), data[:len(data) // 8 * 8])
        for i, q in enumerate(qs):
            cls = cols.get(q)
            if cls is None:
                continue
            vt = pe.base + va + 8 * i + 8
            vt2cls[vt] = cls
            for j in range(i + 1, min(len(qs), i + 1025)):
                f = qs[j]
                if not lo_img <= f < hi_img or not pe.is_exec(f - pe.base):
                    break
                tag = "%s::vf%d" % (cls, j - i - 1)
                lst = fn2cls[f - pe.base]
                if tag not in lst and len(lst) < 6:
                    lst.append(tag)
    return vt2cls, fn2cls, len(set(cols.values()))


# ---- ids / strings / objects ----------------------------------------------------------------------------------------

def load_known_ids(repo):
    """FourCC -> name from mapdata (fork objects with their names; their base ids as 'stock')."""
    known = {}
    root = os.path.join(repo, "mapdata", "WarcraftLegacies")
    for kind in ("UnitData", "AbilityData", "ItemData", "UpgradeData", "BuffData", "DestructableData"):
        for path in glob.glob(os.path.join(root, kind, "*.json")):
            try:
                with open(path, encoding="utf-8-sig") as f:
                    d = json.load(f)
            except (OSError, ValueError):
                continue
            nid = d.get("NewId") or os.path.basename(path)[:-5]
            name = ""
            for m in d.get("Modifications", []):
                if m.get("Id") in NAME_FIELDS and isinstance(m.get("Value"), str):
                    name = m["Value"]
                    break
            if len(nid) == 4:
                known[nid] = "%s %s" % (kind[:-4].lower(), name or "(%s)" % d.get("OldId", "?"))
            old = d.get("OldId")
            if old and len(old) == 4 and old not in known:
                known[old] = "%s (stock)" % kind[:-4].lower()
    return known


def fourcc(v):
    b = v.to_bytes(4, "big")
    if b[0] in ALPHA and all(c in ALNUM for c in b):
        return b.decode("ascii")
    return None


def texty(v):
    return all(0x20 <= (v >> s) & 0xFF < 0x7F for s in (0, 8, 16, 24))


def fourccs_in(data, known):
    """Object ids stored as integers ('A0FX' = 0x41304658), not the middle of a longer text."""
    out = collections.Counter()
    words = struct.unpack("<%dI" % (len(data) // 4), data[:len(data) // 4 * 4])
    last = len(words) - 1
    for i, v in enumerate(words):
        if v < 0x30000000:
            continue
        cc = fourcc(v)
        if not cc or (known is not None and cc not in known):
            continue
        if 0 < i < last and texty(words[i - 1]) and texty(words[i + 1]):
            continue
        out[cc] += 1
    return out


def printable_at(cache, addr):
    data = cache.read(addr, 96)
    n = 0
    while n < len(data) and data[n] in PRINTABLE:
        n += 1
    if n >= 6 and (n == len(data) or data[n] == 0):
        return data[:n].decode("latin1")
    return None


# ---- analysis ------------------------------------------------------------------------------------------------------

def analyze(mem, maps_text, lo, hi, known=None, fault=None, exe_hint="Warcraft III.exe", exe_file=None):
    """-> (report lines, frames rows, summary dict). mem: object with read(addr, size). exe_file: the game's exe on
    disk, used when its image is not found in the maps."""
    rep = []
    cache = Cache(mem)
    maps = Maps(parse_maps(maps_text))
    stack = read_filled(mem, lo, hi)
    vals = struct.unpack("<%dQ" % (len(stack) // 8), stack[:len(stack) // 8 * 8])
    mods = find_modules(cache, maps.maps, exe_file)
    how = "header in memory"
    if not any(m.name.lower() == exe_hint.lower() for m in mods):
        named = Modules(sorted((m for m in mods if not m.name.startswith("image@")), key=lambda m: m.base))
        heap = collections.Counter(v for v in vals if v >= 0x10000 and named.find(v) is None)
        ptrs = [v for v, _ in heap.most_common(400) if maps.find(v) is not None and printable_at(cache, v)][:60]
        base = locate_by_strings(cache, exe_file, ptrs) if exe_file else None
        same = next((m for m in mods if base is not None and m.base == base), None)
        if same is not None:  # its header was found in memory, only the name was missing
            same.name, same.path, same.file_path = exe_hint, exe_file, exe_file
            how = "header in memory (no file name), identified by the strings the stack points at"
        elif base is not None:
            mods.append(PE(cache, base, exe_file, header=file_header(exe_file), file_path=exe_file))
            mods[-1].name = exe_hint
            how = "headers from the file on disk, base from the strings the stack points at"
        else:
            code = collections.Counter(v for v in vals if maps.find(v) is not None and anon_like(maps.find(v).path)
                                       and ("r" not in maps.find(v).perms or "x" in maps.find(v).perms))
            near = code.most_common(1)[0][0] if code else None
            base = locate_by_rtti(mem, maps.maps, near) if near is not None else None
            same = next((m for m in mods if base is not None and m.base == base), None)
            if same is not None:
                same.name = exe_hint
                how = "header in memory (no file name), identified by its RTTI"
            elif base is not None:
                mods.append(HeaderlessImage(base, image_extent(maps.maps, base), exe_hint, maps.maps))
                how = "no header anywhere: base from its RTTI, no .pdata (frames are not grouped into functions)"
    modules = Modules(sorted(mods, key=lambda m: m.base))
    for m in modules.mods:
        m.load_pdata(mem)
    # several images can carry the exe's name (a protector maps the same memory twice: a writable copy and the one
    # that runs): the one the stack's code addresses point into
    copies = [m for m in modules.mods if m.name.lower() == exe_hint.lower()]
    exe = max(copies, key=lambda m: sum(1 for v in vals if m.base <= v < m.base + m.size
                                        and m.is_exec(v - m.base))) if copies else None
    loose = {exe} if exe is not None and not code_verifiable(cache, exe, vals) else set()
    frames = scan_frames(stack, lo, modules, cache, loose)
    if exe is None:
        exe = pick_exe(modules.mods, exe_hint, frames)
    rep.append("stack 0x%x-0x%x (%d KiB), %d KiB not zero" % (lo, hi, (hi - lo) // 1024,
                                                               sum(1 for p in range(0, len(stack), PAGE)
                                                                   if stack[p:p + PAGE].strip(b"\0")) * 4))
    if exe:
        rep.append("exe %s @0x%x size 0x%x, stack reserve in its header 0x%x, %d functions in .pdata%s"
                   % (exe.name, exe.base, exe.size, exe.stack_reserve, len(exe.begins),
                      "" if exe.name.lower() == exe_hint.lower() else " -- NOT the expected %s" % exe_hint))
        if exe.name.lower() == exe_hint.lower():
            rep.append("   found by: %s%s" % (how, "; its code does not read as code (protected), so every value in "
                                                    "its code counts as a frame" if exe in loose else ""))
            for other in copies:
                if other is not exe:
                    rep.append("   another copy at 0x%x (no stack values point into it: a second view of the same "
                               "memory)" % other.base)
            for name, va, vs, ch in exe.sections[:24]:
                m = maps.find(exe.base + va)
                rep.append("   section %-8s +0x%08x size 0x%08x %s%s%s  memory %s %s"
                           % (name, va, vs, "r" if ch & SCN_READ else "-", "w" if ch & SCN_WRITE else "-",
                              "x" if ch & SCN_EXECUTE else "-", m.perms if m else "unmapped",
                              os.path.basename(strip_deleted(m.path)) if m and m.path else ""))
    else:
        rep.append("no PE image found in the maps -- frames cannot be named")
    rep.append("%d modules: %s" % (len(modules.mods), ", ".join("%s@0x%x" % (m.name, m.base) for m in modules.mods)))
    game_maps = [m for m in maps.maps if "warcraft" in m.path.lower()]
    for m in game_maps[:12]:
        rep.append("   map %x-%x %s %08x %s" % (m.lo, m.hi, m.perms, m.offset, m.path))
    if fault is not None:
        rep.append("final fault (Proton log) at %s (where the thread died; the recursion fills the stack above it)"
                   % modules.name(fault))

    vt2cls, fn2cls, ncls = ({}, {}, 0)
    if exe:
        vt2cls, fn2cls, ncls = scan_rtti(cache, mem, exe)
        rep.append("RTTI: %d classes, %d vtables" % (ncls, len(vt2cls)))

    per_mod = collections.Counter(f.module.name for f in frames)
    rep.append("")
    rep.append("== %d return addresses on the stack: %s" % (len(frames), ", ".join(
        "%s %d" % kv for kv in per_mod.most_common(8))))

    vt_funcs = sorted(fn2cls)

    def vt_hint(mod, rva):
        """Without .pdata: the nearest virtual function below a code address (a hint, marked with '?')."""
        if mod is not exe or mod.begins or not vt_funcs:
            return ""
        i = bisect.bisect_right(vt_funcs, rva) - 1
        if i >= 0 and rva - vt_funcs[i] < 0x800:
            return " (%s+0x%x?)" % (fn2cls[vt_funcs[i]][0], rva - vt_funcs[i])
        return ""

    def label(f):
        if f.func is None:
            return "%s+0x%x%s" % (f.module.name, f.rva, vt_hint(f.module, f.rva))
        tags = fn2cls.get(f.func) if f.module is exe else None
        return "%s+0x%x (fn +0x%x%s)" % (f.module.name, f.rva, f.func, ", " + " / ".join(tags) if tags else "")

    keys = [frame_key(f) for f in frames]
    cyc = find_cycle(keys)
    summary = {"stack": [lo, hi], "frames": len(frames), "modules": dict(per_mod)}
    if cyc:
        period, reps, start, share = cyc
        summary["cycle"] = {"period": period, "repetitions": reps, "share": round(share, 3),
                            "functions": ["%s+0x%x" % k for k in keys[start:start + period]]}
        rep.append("")
        rep.append("== recursion: a cycle of %d frames, ~%d times, %.0f%% of the frames repeat with it"
                   % (period, reps, share * 100))
        rep.append("   (innermost first; fn = start of the function in the module, vfN = slot in a class' vtable)")
        for i, f in enumerate(frames[start:start + period]):
            rep.append("   %2d. %s" % (i + 1, label(f)))
    rep.append("")
    rep.append("== functions by number of frames")
    for k, n in collections.Counter(keys).most_common(15):
        tags = fn2cls.get(k[1]) if exe and k[0] == exe.name else None
        rep.append("   %6d  %s+0x%x%s" % (n, k[0], k[1], "  " + " / ".join(tags) if tags else ""))
    rep.append("")
    rep.append("== innermost 25 frames (where it died)")
    for f in frames[:25]:
        rep.append("   0x%x  %s" % (f.addr, label(f)))
    rep.append("")
    rep.append("== outermost 30 frames (main loop side, read upwards)")
    for f in frames[-30:]:
        rep.append("   0x%x  %s" % (f.addr, label(f)))

    # objects, ids and strings the stack points at
    obj_slots, obj_seen = collections.Counter(), collections.defaultdict(set)
    strings = collections.Counter()
    for off in range(0, len(stack) - 7, 8):
        q = struct.unpack_from("<Q", stack, off)[0]
        if q < 0x10000 or lo <= q < hi:
            continue
        m = maps.find(q)
        if m is None or "r" not in m.perms:
            continue
        img = modules.find(q)
        if img is not None and img.is_exec(q - img.base):
            continue  # code (return addresses, function pointers)
        if img is None:
            vt = cache.qword(q)
            cls = vt2cls.get(vt) if vt is not None else None
            if cls:
                obj_slots[cls] += 1
                obj_seen[cls].add(q)
                continue
        s = printable_at(cache, q)
        if s:
            strings[s] += 1
        elif img is None:
            s = printable_at(cache, q + 0x18)  # a Lua 5.3 string object: the characters follow a 24-byte header
            if s:
                strings["+0x18: " + s] += 1
    if obj_slots:
        rep.append("")
        rep.append("== C++ objects the stack points at (class: stack slots / distinct objects)")
        for cls, n in obj_slots.most_common(25):
            rep.append("   %6d / %-6d %s" % (n, len(obj_seen[cls]), cls))
    known_set = set(known) if known else None
    ids = fourccs_in(stack, known_set)
    inside = collections.defaultdict(collections.Counter)
    for cls, addrs in obj_seen.items():
        for a in list(addrs)[:400]:
            for cc, n in fourccs_in(cache.read(a, 0x400), known_set).items():
                inside[cc][cls] += 1
    if ids or inside:
        rep.append("")
        rep.append("== object ids on the stack (count) and in the first KiB of the objects above (objects per class)")
        for cc in sorted(set(ids) | set(inside), key=lambda c: -(ids[c] + sum(inside[c].values())))[:40]:
            where = ", ".join("%s %d" % kv for kv in inside[cc].most_common(3))
            rep.append("   %-4s %6d  %-40s %s" % (cc, ids[cc], (known or {}).get(cc, "")[:40], where))
    if strings:
        rep.append("")
        rep.append("== strings the stack points at (count; +0x18: the text starts 24 bytes after the pointer, "
                   "as in a Lua string)")
        for s, n in strings.most_common(30):
            rep.append("   %6d  %s" % (n, s[:110]))

    def describe(q):
        """What a stack value is: code / data of a module, an object, a string, an object id, a number."""
        parts = []
        mod = modules.find(q)
        code = mod is not None and mod.is_exec(q - mod.base)
        if mod is not None:
            rva = q - mod.base
            fn = mod.function(cache, rva) if code else None
            tags = fn2cls.get(fn) if code and mod is exe and fn is not None else None
            parts.append("%s+0x%x %s%s%s%s" % (mod.name, rva, "code" if code else "data",
                                                " fn +0x%x" % fn if fn is not None else "",
                                                " " + " / ".join(tags[:2]) if tags else "",
                                                vt_hint(mod, rva) if code and fn is None else ""))
        else:
            m = maps.find(q)
            if m is not None:
                parts.append("%s %s" % (m.perms, os.path.basename(strip_deleted(m.path)) or "anon"))
                vt = cache.qword(q)
                if vt in vt2cls:
                    parts.append("-> %s object" % vt2cls[vt])
        if not code and maps.find(q) is not None:
            text = printable_at(cache, q)
            if text:
                parts.append('"%s"' % text[:60])
            elif mod is None:
                text = printable_at(cache, q + 0x18)
                if text:
                    parts.append('+0x18 "%s"' % text[:60])
        if q >> 32 == 0:
            cc = fourcc(q) if q >= 0x30000000 else None
            if cc:
                parts.append("id %s%s" % (cc, " = " + known[cc][:32] if known and cc in known else ""))
            f = struct.unpack("<f", struct.pack("<I", q))[0]
            if not parts:
                parts.append("int %d%s" % (q, " / float %.6g" % f if 1e-3 < abs(f) < 1e7 else ""))
        return ", ".join(parts)

    counter = collections.Counter(v for v in vals if v >= 0x10000)
    common = counter.most_common(25)
    rep.append("")
    rep.append("== most frequent values on the stack (count: value = what it is)")
    for v, n in common:
        rep.append("   %6d  %016x  %s" % (n, v, describe(v)))
    # the anchor of one recursion level: the frequent pointer whose regular repeat explains the most stack (gap x number
    # of gaps of that size, so a value that occurs twice per level does not count double); exe code preferred on ties
    cand = {v for v, n in counter.most_common(60) if n >= 50 and maps.find(v) is not None}
    where = collections.defaultdict(list)
    for i, v in enumerate(vals):
        if v in cand:
            where[v].append(i)
    best = None
    for v, idx in where.items():
        gaps = collections.Counter(b - a for a, b in zip(idx, idx[1:]))
        if not gaps:
            continue
        gap = gaps.most_common(1)[0][0]
        if not 0 < gap <= 512:
            continue
        is_code = exe is not None and exe.base <= v < exe.base + exe.size and exe.is_exec(v - exe.base)
        key = (gap * gaps[gap], is_code)  # stack explained by that regular repeat
        if best is None or key > best[0]:
            best = (key, v, idx, gap)
    if best is not None:
        _, anchor, idx, period = best
        mid = idx[len(idx) // 2]
        rep.append("")
        rep.append("== one recursion level: %d bytes from a %016x at 0x%x (it recurs every %d bytes, %d times)"
                   % (period * 8, anchor, lo + mid * 8, period * 8, len(idx)))
        for k in range(min(period, 160)):
            v = vals[mid + k] if mid + k < len(vals) else 0
            rep.append("   +0x%03x  %016x  %s" % (k * 8, v, describe(v) if v else ""))
        summary["level_bytes"] = period * 8
    def heap_ptr(v):
        m = maps.find(v)
        return (v >= 0x10000 and not lo <= v < hi and m is not None and "r" in m.perms and anon_like(m.path)
                and modules.find(v) is None)

    def ids_of(data, all_ids):
        found = fourccs_in(data, None if all_ids else (set(known) if known else None))
        return " ".join(c + ("(%s)" % known[c][:24] if known and c in known else "") for c, _ in found.most_common(8))

    def obj_line(v):
        """class | object ids in its first 512 bytes | the objects (with their ids) and strings it points at"""
        vt = cache.qword(v)
        data = cache.read(v, 0x200)
        inner = []
        for k in range(0, len(data) - 7, 8):
            ptr = struct.unpack_from("<Q", data, k)[0]
            if ptr < 0x10000 or maps.find(ptr) is None or ptr == v:
                continue
            pv = cache.qword(ptr)
            pm = modules.find(ptr)
            if pv in vt2cls:
                sub = ids_of(cache.read(ptr, 0x200), False)
                inner.append("+0x%x->%s%s" % (k, vt2cls[pv], "[%s]" % sub if sub else ""))
            elif pm is None or not pm.is_exec(ptr - pm.base):
                text = printable_at(cache, ptr)
                if text:
                    inner.append('+0x%x->"%s"' % (k, text[:30]))
            if len(inner) >= 6:
                break
        return "%s | %s | %s" % (vt2cls.get(vt, "-") if vt is not None else "-", ids_of(data, True) or "-",
                                 ", ".join(inner) or "-")

    heap_top = [(v, n) for v, n in counter.most_common(200) if n >= 100 and heap_ptr(v)][:14]
    if heap_top:
        rep.append("")
        rep.append("== objects the recursion keeps pointing at (heap pointers on the stack 100+ times): class | ids in "
                   "its first 512 bytes | what it points at [ids in those]")
        for v, n in heap_top:
            rep.append("   %016x x%-5d %s" % (v, n, obj_line(v)))
    if best is not None:
        outer = max(best[2])
        seen = []
        for i in range(outer + 1, min(len(vals), outer + 1 + 0x1000 // 8)):
            v = vals[i]
            if v not in seen and counter[v] < 100 and heap_ptr(v):
                seen.append(v)
        if seen:
            rep.append("")
            rep.append("== objects on the path that started the recursion (heap pointers in the 4 KiB above its "
                       "outermost level): stack address | class | ids | what it points at [ids in those]")
            for v in seen[:30]:
                rep.append("   %016x @0x%x  %s" % (v, lo + 8 * vals.index(v, outer + 1), obj_line(v)))
    other = fourccs_in(stack, None)
    if known:
        other = collections.Counter({c: n for c, n in other.items() if c not in known})
    if other:
        rep.append("")
        rep.append("== other object ids on the stack (not fork objects in mapdata: stock ids, aliases like HERO / "
                   "TWN2, or numbers that only look like ids)")
        rep.append("   " + "  ".join("%s %d" % kv for kv in other.most_common(40)))
    summary["objects"] = {c: [n, len(obj_seen[c])] for c, n in obj_slots.most_common(25)}
    summary["ids"] = dict(ids.most_common(40))
    rows = ["%x\t%x\t%s\t%x\t%s\t%s" % (f.addr, f.ret, f.module.name, f.rva,
                                         "%x" % f.func if f.func is not None else "-",
                                         " / ".join(fn2cls.get(f.func, [])) if f.module is exe else "")
            for f in frames]
    return rep, rows, summary


# ---- live process --------------------------------------------------------------------------------------------------

def read_text(path):
    try:
        with open(path, encoding="utf-8", errors="replace") as f:
            return f.read()
    except OSError:
        return ""


def state_of(path):
    m = re.search(r"^State:\s*(\S)", read_text(os.path.join(path, "status")), re.M)
    return m.group(1) if m else "?"


def find_game(pid=None):
    if pid:
        return pid
    found = []
    for d in glob.glob("/proc/[0-9]*"):
        comm = read_text(os.path.join(d, "comm")).strip()
        if "warcraft" in comm.lower():
            found.append((state_of(d) != "Z", int(os.path.basename(d))))
    if not found:
        sys.exit("no Warcraft III process found (pass --pid)")
    found.sort()
    return found[0][1]


def live_task(pid):
    for d in sorted(glob.glob("/proc/%d/task/[0-9]*" % pid)):
        if state_of(d) not in ("Z", "X") and int(os.path.basename(d)) != pid:
            return int(os.path.basename(d))
    return pid


def user_home():
    user = os.environ.get("SUDO_USER")
    if user:
        try:
            import pwd
            return pwd.getpwnam(user).pw_dir
        except (ImportError, KeyError):
            pass
    return os.path.expanduser("~")


def find_overflow(log=None):
    """(path, groups) of the last stack overflow line of the newest Proton log that has one."""
    paths = [log] if log else []
    if not log:
        dirs = [os.environ.get("PROTON_LOG_DIR"), user_home(), os.path.expanduser("~")]
        for d in dict.fromkeys(x for x in dirs if x):
            paths += glob.glob(os.path.join(d, "steam-*.log"))
        paths.sort(key=lambda p: os.path.getmtime(p), reverse=True)
    for p in paths:
        last = None
        try:
            with open(p, encoding="utf-8", errors="replace") as f:
                for line in f:
                    if "stack overflow" in line:
                        m = OVERFLOW.search(line)
                        if m:
                            last = m
        except OSError:
            continue
        if last:
            return p, last
    return None, None


def game_exe_path(pid, tid):
    """The game's exe on disk: the Windows path in the process command line, translated with WINEPREFIX."""
    def raw(name):
        try:
            with open("/proc/%d/task/%d/%s" % (pid, tid, name), "rb") as f:
                return f.read()
        except OSError:
            return b""
    cmd = raw("cmdline").replace(b"\0", b" ").decode("utf-8", "replace")
    m = re.search(r"([A-Za-z]):\\([^\"]*?\.exe)", cmd, re.I)
    if not m:
        return None
    env = dict(kv.split("=", 1) for kv in raw("environ").decode("utf-8", "replace").split("\0") if "=" in kv)
    prefix = env.get("WINEPREFIX")
    if not prefix and env.get("STEAM_COMPAT_DATA_PATH"):
        prefix = os.path.join(env["STEAM_COMPAT_DATA_PATH"], "pfx")
    if not prefix:
        return None
    path = os.path.join(prefix, "dosdevices", m.group(1).lower() + ":", m.group(2).replace("\\", "/"))
    return path if os.path.exists(path) else None


def auto_stack(mem, maps_text, exe_file=None, budget=0x10000000):
    """The anonymous low region (256 KiB - 64 MiB) with the most return addresses (the dead main stack is full)."""
    cache = Cache(mem)
    maps = parse_maps(maps_text)
    modules = Modules(find_modules(cache, maps, exe_file))
    for m in modules.mods:
        m.load_pdata(mem)
    if not modules.mods:
        return None
    regions = []
    for m in maps:
        if m.path and not m.path.startswith("[stack"):
            continue
        if regions and regions[-1][1] == m.lo:
            regions[-1][1] = m.hi
        else:
            regions.append([m.lo, m.hi])
    best = None
    for lo, hi in regions:
        if not 0x40000 <= hi - lo <= 0x4000000 or lo >= 0x800000000 or budget <= 0:
            continue
        budget -= hi - lo
        n = len(scan_frames(read_filled(mem, lo, hi), lo, modules, cache))
        if n and (best is None or n > best[0]):
            best = (n, lo, hi)
    return (best[1], best[2]) if best and best[0] >= 50 else None


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--pid", type=int)
    ap.add_argument("--stack")
    ap.add_argument("--log")
    ap.add_argument("--repo", default=os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..")))
    ap.add_argument("--out")
    ap.add_argument("--exe", help="the game's exe on disk (default: from the command line + WINEPREFIX)")
    args = ap.parse_args()

    pid = find_game(args.pid)
    main_state = state_of("/proc/%d" % pid)
    tid = live_task(pid)
    head = ["WC3 freeze post-mortem (freeze_stackdump.py) %s" % datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
            "process %d (%s), main thread state %s, read through thread %d, %d threads"
            % (pid, read_text("/proc/%d/comm" % pid).strip(), main_state, tid,
               len(glob.glob("/proc/%d/task/[0-9]*" % pid)))]
    if main_state != "Z":
        head.append("WARNING: the main thread is not dead (state %s) -- this reads its stack as it is right now"
                    % main_state)
    maps_text = read_text("/proc/%d/task/%d/maps" % (pid, tid))
    try:
        mem = ProcMem("/proc/%d/task/%d/mem" % (pid, tid))
    except PermissionError:
        sys.exit("no permission to read the game's memory: run with sudo")
    if not maps_text:
        sys.exit("could not read /proc/%d/task/%d/maps (run with sudo)" % (pid, tid))

    exe_file = args.exe or game_exe_path(pid, tid)
    head.append("exe file on disk: %s" % (exe_file or "not found (pass --exe)"))
    fault = None
    if args.stack:
        lo, hi = (int(x, 16) for x in args.stack.split("-"))
        head.append("stack range from --stack")
    else:
        path, m = find_overflow(args.log)
        if m:
            lo, hi, fault = int(m.group(4), 16), int(m.group(6), 16), int(m.group(2), 16)
            head.append("stack range from %s: %s" % (path, m.group(0)))
        else:
            found = auto_stack(mem, maps_text, exe_file)
            if not found:
                sys.exit("no stack overflow line in a Proton log and no stack found automatically: pass --stack")
            lo, hi = found
            head.append("stack range found automatically (no Proton log line)")
    known = load_known_ids(args.repo) if os.path.isdir(os.path.join(args.repo, "mapdata")) else None
    started = datetime.datetime.now()
    rep, rows, summary = analyze(mem, maps_text, lo, hi, known, fault, exe_file=exe_file)
    head.append("analysis took %.1f s; %d object ids known from mapdata"
                % ((datetime.datetime.now() - started).total_seconds(), len(known or {})))
    head.append("how to read: the 'recursion' block is the loop that filled the stack; the objects, ids and strings "
                "below say what it was working on")

    out = args.out or "freeze_postmortem_%s" % datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "report.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(head + rep) + "\n")
    with open(os.path.join(out, "frames.tsv"), "w", encoding="utf-8") as f:
        f.write("stack_addr\treturn_addr\tmodule\trva\tfunction_rva\tvtable_slots\n" + "\n".join(rows) + "\n")
    with open(os.path.join(out, "maps.txt"), "w", encoding="utf-8") as f:
        f.write(maps_text)
    with open(os.path.join(out, "stack.bin"), "wb") as f:
        f.write(read_filled(mem, lo, hi))
    with open(os.path.join(out, "summary.json"), "w", encoding="utf-8") as f:
        json.dump(dict(summary, pid=pid, main_state=main_state, fault=fault), f, indent=1)
    uid, gid = os.environ.get("SUDO_UID"), os.environ.get("SUDO_GID")
    if uid and gid:  # leave the folder to the user who ran sudo
        for name in [out] + [os.path.join(out, n) for n in os.listdir(out)]:
            try:
                os.chown(name, int(uid), int(gid))
            except OSError:
                pass
    print("\n".join(head + rep))
    print("\nwritten to %s/ (send report.txt; stack.bin + maps.txt for a deeper look)" % out)


if __name__ == "__main__":
    main()
