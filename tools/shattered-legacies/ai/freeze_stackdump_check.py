#!/usr/bin/env python3
"""Self-test of freeze_stackdump.py without a game: a synthetic Warcraft III.exe (PE32+ with .pdata, a chained
function fragment and RTTI), a synthetic ntdll.dll, a heap with C++ objects and strings, and a dead thread's stack
with a 3-frame recursion repeated 1000 times plus its unreadable guard pages.

Usage (repo root): python3 tools/shattered-legacies/ai/freeze_stackdump_check.py   -> ALL TESTS PASSED
Optional: ... freeze_stackdump_check.py some_msvc_cpp.dll -- also checks .pdata / RTTI / naming on a real MSVC x64
binary (e.g. _zmq.pyd from a pyzmq win_amd64 wheel): a recursion through three of its virtual functions.
"""
import os
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import freeze_stackdump as fs  # noqa: E402

EXE = 0x140000000
NTDLL = 0x6FFFEDD90000
HEAP = 0x30000000
LO, HI = 0x120000, 0x320000
FAILS = []


def check(cond, what):
    if not cond:
        FAILS.append(what)
        print("FAIL:", what)


def cc(text):
    return struct.pack("<I", int.from_bytes(text.encode(), "big"))


def pe_image(size, sections, pdata_rva, pdata_size, stack_reserve=0x200000):
    """Headers of a PE32+ image; sections = [(name, rva, size, characteristics)]."""
    img = bytearray(size)
    img[0:2] = b"MZ"
    struct.pack_into("<I", img, 0x3C, 0x80)
    img[0x80:0x84] = b"PE\0\0"
    struct.pack_into("<HHIIIHH", img, 0x84, 0x8664, len(sections), 0, 0, 0, 240, 0x22)
    opt = 0x98
    struct.pack_into("<H", img, opt, 0x20B)
    struct.pack_into("<Q", img, opt + 24, EXE)
    struct.pack_into("<II", img, opt + 32, 0x1000, 0x200)
    struct.pack_into("<II", img, opt + 56, size, 0x1000)
    struct.pack_into("<Q", img, opt + 72, stack_reserve)
    struct.pack_into("<I", img, opt + 108, 16)
    struct.pack_into("<II", img, opt + 112 + 3 * 8, pdata_rva, pdata_size)
    sec = opt + 240
    for i, (name, rva, vs, chars) in enumerate(sections):
        o = sec + 40 * i
        img[o:o + 8] = name.encode().ljust(8, b"\0")
        struct.pack_into("<IIII", img, o + 8, vs, rva, vs, rva)
        struct.pack_into("<I", img, o + 36, chars)
    return img


def build_exe():
    text, rdata, data, pdata = 0x1000, 0x5000, 0x8000, 0x9000
    img = pe_image(0xA000, [(".text", text, 0x4000, 0x60000020), (".rdata", rdata, 0x3000, 0x40000040),
                            (".data", data, 0x1000, 0xC0000040), (".pdata", pdata, 0x1000, 0x40000040)],
                   pdata, 8 * 12)
    img[text:text + 0x4000] = b"\xCC" * 0x4000
    fn = [text + i * 0x200 for i in range(8)]
    for fb in fn:
        img[fb + 0x10:fb + 0x15] = b"\xE8\x00\x01\x00\x00"           # call rel32      -> ret +0x15
        img[fb + 0x40:fb + 0x46] = b"\xFF\x15\x00\x02\x00\x00"       # call [rip+d32]  -> ret +0x46
        img[fb + 0x60:fb + 0x63] = b"\x41\xFF\xD3"                   # call r11        -> ret +0x63
        img[fb + 0x80:fb + 0x83] = b"\xFF\x50\x08"                   # call [rax+8]    -> ret +0x83
        img[fb + 0xA0:fb + 0xA3] = b"\x48\x8B\xC1"                   # mov rax, rcx    (no call)
    img[rdata:rdata + 4] = bytes([0x01, 0, 0, 0])                    # plain unwind info
    img[rdata + 0x10:rdata + 0x14] = bytes([0x01 | (fs.UNW_FLAG_CHAININFO << 3), 0, 0, 0])
    struct.pack_into("<III", img, rdata + 0x14, fn[6], fn[6] + 0x200, rdata)   # F7 is a fragment of F6
    rows = [(fb, fb + 0x200, rdata if i != 7 else rdata + 0x10) for i, fb in enumerate(fn)]
    for i, r in enumerate(rows):
        struct.pack_into("<III", img, pdata + 12 * i, *r)
    classes = [(".?AVCUnit@@", [fn[1], fn[2], fn[5]]), (".?AVCAbilitySpawn@@", [fn[3], fn[4]]),
               (".?AVCDamage@Engine@@", [fn[6]])]
    classes += [(".?AVCFiller%d@@" % k, [fn[0]]) for k in range(25)]  # enough locators to find a base by RTTI alone
    vtables = []
    for k, (name, funcs) in enumerate(classes):
        td = data + k * 0x40
        img[td + 16:td + 16 + len(name) + 1] = name.encode() + b"\0"
        col = rdata + 0x100 + k * 0x20
        struct.pack_into("<6I", img, col, 1, 0, 0, td, data + 0x800 + k * 8, col)
        vt = rdata + 0x800 + k * 0x40
        struct.pack_into("<Q", img, vt, EXE + col)
        for j, f in enumerate(funcs):
            struct.pack_into("<Q", img, vt + 8 + 8 * j, EXE + f)
        vtables.append(EXE + vt + 8)
    lit = rdata + 0x1800
    s = b"Abilities\\Spells\\Test\\Test.mdl\0"
    img[lit:lit + len(s)] = s
    return bytes(img), fn, vtables, EXE + lit


def build_ntdll():
    img = pe_image(0x10000, [(".text", 0x1000, 0x1000, 0x60000020), (".pdata", 0x3000, 0x1000, 0x40000040)],
                   0x3000, 12)
    img[0x1000:0x2000] = b"\xCC" * 0x1000
    img[0x1010:0x1015] = b"\xE8\x10\x00\x00\x00"
    struct.pack_into("<III", img, 0x3000, 0x1000, 0x1100, 0x2000)
    img[0x2000:0x2004] = bytes([1, 0, 0, 0])
    return bytes(img)


class FakeMem:
    def __init__(self, regions):
        self.regions = sorted(regions)

    def read(self, addr, size):
        for lo, data in self.regions:
            if lo <= addr < lo + len(data):
                return data[addr - lo:addr - lo + size]
        return b""


def real_pe(path):
    """A real PE file laid out as the loader maps it, at its preferred base (its vtables hold absolute addresses)."""
    raw = open(path, "rb").read()
    lfanew = struct.unpack_from("<I", raw, 0x3C)[0]
    nsec, opt_size = struct.unpack_from("<H", raw, lfanew + 6)[0], struct.unpack_from("<H", raw, lfanew + 20)[0]
    opt = lfanew + 24
    base = struct.unpack_from("<Q", raw, opt + 24)[0]
    size, headers = struct.unpack_from("<II", raw, opt + 56)
    img = bytearray(size)
    img[:headers] = raw[:headers]
    for i in range(nsec):
        o = opt + opt_size + 40 * i
        vs, va, rs, rp = struct.unpack_from("<IIII", raw, o + 8)
        n = min(rs, vs or rs, len(raw) - rp)
        img[va:va + n] = raw[rp:rp + n]
    return base, bytes(img)


def check_real(path):
    base, img = real_pe(path)
    name = os.path.basename(path)
    mem = FakeMem([(base, img), (LO + 0x2000, bytes(HI - LO - 0x2000))])
    cache = fs.Cache(mem)
    pe = fs.PE(cache, base, name)
    pe.load_pdata(mem)
    vt2cls, fn2cls, ncls = fs.scan_rtti(cache, mem, pe)
    print("%s: %d functions in .pdata, %d classes, %d vtables, %d virtual functions"
          % (name, len(pe.begins), ncls, len(vt2cls), len(fn2cls)))
    check(len(pe.begins) > 100 and ncls > 5 and len(vt2cls) >= ncls, "real PE: .pdata and RTTI found")
    picked = []  # (function, return address after a real rel32 call inside it, name)
    for rva in sorted(fn2cls):
        i = fs.bisect.bisect_right(pe.begins, rva) - 1
        if i < 0 or pe.begins[i] != rva:
            continue
        for off in range(rva, pe.ends[i] - 5):
            if img[off] == 0xE8:
                target = off + 5 + struct.unpack_from("<i", img, off + 1)[0]
                if pe.is_exec(target) and fs.bisect.bisect_right(pe.begins, target) - 1 >= 0:
                    picked.append((rva, base + off + 5, fn2cls[rva][0]))
                    break
        if len(picked) == 3:
            break
    check(len(picked) == 3, "real PE: three virtual functions with a call inside")
    if len(picked) < 3:
        return
    stack = bytearray(HI - LO)
    for k in range(500):
        for j, (_, ret, _) in enumerate(picked):
            struct.pack_into("<Q", stack, 0x4000 + k * 0x40 + j * 0x10, ret)
    mem = FakeMem([(base, img), (LO + 0x2000, bytes(stack[0x2000:]))])
    maps_text = "\n".join(["00120000-00122000 ---p 00000000 00:00 0", "00122000-00320000 rw-p 00000000 00:00 0",
                           "%x-%x r--p 00000000 08:01 7   /x/%s" % (base, base + page_align(len(img)), name)])
    rep, _, summary = fs.analyze(mem, maps_text, LO, HI, None, exe_hint=name)
    print("\n".join(rep[:14]))
    want = sorted("%s+0x%x" % (name, p[0]) for p in picked)
    got = sorted(summary.get("cycle", {}).get("functions", []))
    check(got == want, "real PE: cycle = the three functions (%s vs %s)" % (got, want))
    text = "\n".join(rep)
    check(all(p[2] in text for p in picked), "real PE: functions named by their vtable slot")


def page_align(n):
    return (n + 0xFFF) & ~0xFFF


def main():
    exe, fn, vtables, literal = build_exe()
    ntdll = build_ntdll()
    heap = bytearray(0x10000)
    obj = {"unit": HEAP + 0x100, "spawn": HEAP + 0x400, "damage": HEAP + 0x800}
    struct.pack_into("<Q", heap, 0x100, vtables[0])
    heap[0x130:0x134] = cc("n06I")
    struct.pack_into("<Q", heap, 0x400, vtables[1])
    heap[0x420:0x424] = cc("YlS2")
    struct.pack_into("<Q", heap, 0x800, vtables[2])
    heap[0x1018:0x1018 + 14] = b"OnDamageTaken\0"                     # Lua string: 24-byte header first
    heap[0x2000:0x2000 + 23] = b"units\\ahnqiraj\\egg.mdl\0"

    stack = bytearray(HI - LO)
    pos = 0x4000
    for _ in range(1000):
        b = pos
        struct.pack_into("<Q", stack, b + 0x00, EXE + fn[1] + 0x15)     # CUnit::vf0
        struct.pack_into("<Q", stack, b + 0x08, obj["unit"])
        stack[b + 0x10:b + 0x14] = cc("A0FX")
        struct.pack_into("<Q", stack, b + 0x18, EXE + fn[3] + 0x46)     # CAbilitySpawn::vf0
        struct.pack_into("<Q", stack, b + 0x20, obj["spawn"])
        struct.pack_into("<Q", stack, b + 0x28, literal)
        struct.pack_into("<Q", stack, b + 0x30, EXE + fn[7] + 0x63)     # fragment of F6 = Engine::CDamage::vf0
        struct.pack_into("<Q", stack, b + 0x38, obj["damage"])
        struct.pack_into("<Q", stack, b + 0x40, HEAP + 0x1000)
        struct.pack_into("<Q", stack, b + 0x48, EXE + fn[2] + 0xA3)     # into code, but not after a call
        struct.pack_into("<Q", stack, b + 0x50, HEAP + 0x2000)
        pos += 0x60
    for i in range(3):
        struct.pack_into("<Q", stack, HI - LO - 0x100 + 8 * i, EXE + fn[0] + 0x83)   # main loop
        struct.pack_into("<Q", stack, 0x2100 + 8 * i, NTDLL + 0x1015)                 # the dispatcher
    stack[0x3000:0x300C] = b"abcd" + cc("A0FX") + b"efgh"                       # inside a text: not an id
    stack = bytes(stack)

    mem = FakeMem([(LO + 0x2000, stack[0x2000:]), (HEAP, bytes(heap)), (EXE, exe), (NTDLL, ntdll)])
    maps_text = "\n".join([
        "00120000-00122000 ---p 00000000 00:00 0",
        "00122000-00320000 rw-p 00000000 00:00 0",
        "30000000-30010000 rw-p 00000000 00:00 0",
        "140000000-140001000 r--p 00000000 08:01 1234   /home/u/Games/Warcraft III/_retail_/x86_64/Warcraft III.exe",
        "140001000-140005000 r-xp 00000000 00:00 0",
        "140005000-14000a000 r--p 00000000 00:00 0",
        "6fffedd90000-6fffedd91000 r--p 00000000 08:01 99   /p/files/lib/wine/x86_64-windows/ntdll.dll",
        "6fffedd91000-6fffedda0000 r-xp 00001000 08:01 99   /p/files/lib/wine/x86_64-windows/ntdll.dll",
    ])

    # unit pieces
    check(fs.call_before(b"\xCC\xCC\xCC\xE8\x00\x01\x00\x00"), "call rel32")
    check(fs.call_before(b"\xCC\xCC\xFF\x15\x00\x02\x00\x00"), "call [rip+disp32]")
    check(fs.call_before(b"\xCC\xCC\xCC\xCC\xCC\x41\xFF\xD3"), "call r11")
    check(fs.call_before(b"\xCC\xCC\xCC\xCC\xFF\x54\x24\x08"), "call [rsp+8]")
    check(fs.call_before(b"\xCC\xFF\x14\xC5\x00\x10\x00\x00"), "call [rax*8+disp32]")
    check(not fs.call_before(b"\xCC\xCC\xCC\xCC\xCC\x48\x8B\xC1"), "mov is not a call")
    check(not fs.call_before(b"\xCC\xCC\xCC\xCC\xCC\xFF\xE0\x90"), "jmp is not a call")
    check(fs.demangle(".?AVCDamage@Engine@@") == "Engine::CDamage", "demangle nested")
    check(fs.find_cycle(list("abcabcabcabcx"))[0] == 3, "cycle of 3")
    line = ("0b38:err:virtual:virtual_setup_exception stack overflow 2176 bytes addr 0x6fffedd9a047 stack 0x120780 "
            "(0x120000-0x121000-0x320000)")
    m = fs.OVERFLOW.search(line)
    check(m and int(m.group(4), 16) == LO and int(m.group(6), 16) == HI and m.group(2) == "0x6fffedd9a047",
          "Proton log line parsed")
    check(fs.auto_stack(mem, maps_text) == (LO, HI), "stack found without the log line")

    known = {"A0FX": "ability Nature's Fury", "n06I": "unit Soldier", "YlS2": "ability Progeny Gland"}
    rep, rows, summary = fs.analyze(mem, maps_text, LO, HI, known, fault=0x6FFFEDD9A047)
    text = "\n".join(rep)
    print(text)
    check(summary["frames"] == 3006, "3006 frames (1000 x 3 + 3 + 3), got %s" % summary["frames"])
    check(summary["modules"].get("ntdll.dll") == 3, "3 ntdll frames")
    cyc = summary.get("cycle", {})
    check(cyc.get("period") == 3 and cyc.get("repetitions", 0) >= 990, "cycle 3 x ~1000: %s" % cyc)
    check(sorted(cyc.get("functions", [])) == sorted("Warcraft III.exe+0x%x" % fn[i] for i in (1, 3, 6)),
          "cycle functions F1 F3 F6 (F7 folded into F6): %s" % cyc.get("functions"))
    check("CUnit::vf0" in text and "CAbilitySpawn::vf0" in text and "Engine::CDamage::vf0" in text,
          "virtual functions named")
    check(summary["objects"].get("CUnit") == [1000, 1] and summary["objects"].get("Engine::CDamage") == [1000, 1],
          "objects counted: %s" % summary["objects"])
    check(summary["ids"].get("A0FX") == 1000, "A0FX on the stack")
    check("n06I" in text and "YlS2" in text, "ids inside the objects")
    check("Abilities\\Spells\\Test\\Test.mdl" in text and "+0x18: OnDamageTaken" in text
          and "units\\ahnqiraj\\egg.mdl" in text, "strings")
    check("ntdll.dll+0xa047" in text, "fault address named")
    check("stack reserve in its header 0x200000" in text, "stack reserve read")
    check("0x%x" % (EXE + fn[2] + 0xA3) not in "\n".join(rows), "no frame for the non-call value")
    check(len(rows) == 3006, "frames.tsv rows")
    check(summary.get("level_bytes") == 0x60, "one recursion level = 0x60 bytes: %s" % summary.get("level_bytes"))
    check("== one recursion level" in text and "CUnit object" in text, "level dump annotated")

    # the exe's header page not found in memory: headers from the file on disk, image found two ways
    import tempfile
    tmp = tempfile.mkdtemp()
    exe_path = os.path.join(tmp, "Warcraft III.exe")
    with open(exe_path, "wb") as f:
        f.write(exe)
    wiped = b"\0" * 0x1000 + exe[0x1000:]
    mem2 = FakeMem([(LO + 0x2000, stack[0x2000:]), (HEAP, bytes(heap)), (EXE, wiped), (NTDLL, ntdll)])
    maps_b = maps_text.replace("/home/u/Games/Warcraft III/_retail_/x86_64/Warcraft III.exe", exe_path)
    _, _, sb = fs.analyze(mem2, maps_b, LO, HI, known)
    check(sb["frames"] == 3006 and sb.get("cycle", {}).get("period") == 3,
          "header wiped in memory, file-mapped: exe found from the file (%s frames)" % sb["frames"])
    maps_c = "\n".join(line if "Warcraft" not in line else "140000000-140001000 r--p 00000000 00:00 0"
                       for line in maps_text.split("\n"))
    rep_c, _, sc = fs.analyze(mem2, maps_c, LO, HI, known, exe_file=exe_path)
    check(sc["frames"] == 3006 and "exe Warcraft III.exe @0x140000000" in "\n".join(rep_c),
          "anonymous image: exe located by its code bytes (%s frames)" % sc["frames"])
    # like the 0.91.3 game: Wine's memfd copy of the exe ('/memfd:wine-mapping (deleted)'), code pages without access
    memfd = "/memfd:wine-mapping (deleted)"
    maps_e = "\n".join([
        "00120000-00122000 ---p 00000000 00:00 0", "00122000-00320000 rw-p 00000000 00:00 0",
        "30000000-30010000 rw-p 00000000 00:00 0",
        "140000000-140001000 ---s 00000000 00:01 77   " + memfd,
        "140001000-140005000 ---s 00001000 00:01 77   " + memfd,
        "140005000-14000a000 r--s 00005000 00:01 77   " + memfd,
        "6fffedd90000-6fffedd91000 r--p 00000000 08:01 99   /p/files/lib/wine/x86_64-windows/ntdll.dll",
        "6fffedd91000-6fffedda0000 r-xp 00001000 08:01 99   /p/files/lib/wine/x86_64-windows/ntdll.dll"])
    rep_e, _, se = fs.analyze(mem, maps_e, LO, HI, known, exe_file=exe_path)
    check(se["frames"] == 3006 and "exe Warcraft III.exe @0x140000000" in "\n".join(rep_e),
          "memfd copy with its header: found and named after the exe file (%s frames)" % se["frames"])
    # the protector's second, writable view of the same memory at a low address: same name, no stack value points in
    view = 0x25C0000
    mem_v = FakeMem([(LO + 0x2000, stack[0x2000:]), (HEAP, bytes(heap)), (EXE, exe), (view, exe), (NTDLL, ntdll)])
    maps_v = maps_e + "\n" + "\n".join("%x-%x rw-s %08x 00:01 77   %s" % (view + a, view + b, a, memfd)
                                       for a, b in ((0, 0x1000), (0x1000, 0x5000), (0x5000, 0xA000)))
    rep_v, _, sv = fs.analyze(mem_v, maps_v, LO, HI, known, exe_file=exe_path)
    text_v = "\n".join(rep_v)
    check("exe Warcraft III.exe @0x140000000" in text_v and "another copy at 0x25c0000" in text_v
          and "RTTI: 28 classes, 28 vtables" in text_v and sv["frames"] == 3006,
          "two copies of the exe: the one the stack points into is used (RTTI vtables found)")
    other = bytearray(exe)                                                # a file whose image size differs
    struct.pack_into("<I", other, 0x98 + 56, 0xB000)
    tmp2 = tempfile.mkdtemp()
    exe_path2 = os.path.join(tmp2, "Warcraft III.exe")
    with open(exe_path2, "wb") as f:
        f.write(bytes(other))
    rep_h, _, sh = fs.analyze(mem, maps_e, LO, HI, known, exe_file=exe_path2)
    check(sh["frames"] == 3006 and "identified by the strings the stack points at" in "\n".join(rep_h),
          "memfd copy with a header but another size than the file: named by the string anchor")
    garbled = bytearray(wiped)
    import random
    rnd = random.Random(5)
    for i in range(0x1000, 0x5000):
        garbled[i] = rnd.randrange(256)                                   # code that does not read as code
    mem3 = FakeMem([(LO + 0x2000, stack[0x2000:]), (HEAP, bytes(heap)), (EXE, bytes(garbled)), (NTDLL, ntdll)])
    rep_f, _, sf = fs.analyze(mem3, maps_e, LO, HI, known, exe_file=exe_path)
    text_f = "\n".join(rep_f)
    check("found by: headers from the file on disk, base from the strings" in text_f and "protected" in text_f,
          "no header, protected code: base from the string anchor, frames without the CALL check")
    check(sf.get("cycle", {}).get("period") == 4 and "CUnit::vf0" in text_f and "Engine::CDamage::vf0" in text_f,
          "protected code: cycle of 4 values (3 calls + 1 code pointer) named by vtable slots: %s" % sf.get("cycle"))
    rep_g, _, sg = fs.analyze(mem3, maps_e, LO, HI, known)
    text_g = "\n".join(rep_g)
    check("no header anywhere: base from its RTTI" in text_g and sg.get("cycle", {}).get("period") == 4,
          "no header, no exe file: base from the RTTI locators, cycle found (%s)" % sg.get("cycle"))
    check("CUnit object" in text_g and "== objects the recursion keeps pointing at" in text_g
          and "CUnit | n06I" in text_g, "objects named and their ids listed without any header")
    print()
    if len(sys.argv) > 1:
        check_real(sys.argv[1])
        print()
    if FAILS:
        print("%d FAILED" % len(FAILS))
        sys.exit(1)
    print("ALL TESTS PASSED")


if __name__ == "__main__":
    main()
