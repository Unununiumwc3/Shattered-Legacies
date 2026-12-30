"""Globals that a Lua file reads but nobody defines (0.89.2). Each one is nil in the game.

  python3 tools/shattered-legacies/ai/lua_globals.py <out.lua or artifacts/war3map.lua>

Uses `luac5.3 -l`. Known: common.j, blizzard.j, src/Warcraft.Cartographer/Lua, Lua's own functions, natives newer than
build/common.j (NEW) and the roots the core system creates (ROOTS). Exit code 1 if something is missing or if the file does
not parse (too many locals or upvalues).
"""
import collections
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
LUA = """System _G _ENV print pairs ipairs next type tostring tonumber math string table setmetatable getmetatable select error
pcall xpcall os coroutine rawget rawset assert load utf8 collectgarbage require FourCC InitCSharp""".split()
ROOTS = "MacroTools WCSharp WarcraftLegacies Regions War3Api War3Net CSharpLua".split()
NEW = """BlzGetAbilityId BlzGetUnitMovementType BlzGetUnitOrderCount BlzQueuePointOrderById BlzQueueTargetOrderById
BlzGetItemEquipmentType BlzUnitEquipItem BlzUnitItemInEquipmentSlot BlzUnitUnequipItemFromSlot ConvertLoadoutSlot
GetPlayerUnitTypeCount GetUnitGoldCost GetUnitWoodCost UnitAlive""".split()  # common.ai and 1.33 / 2.0 / 3.0 natives


def known():
    names = set(LUA) | set(ROOTS) | set(NEW)
    for f in ("common.j", "blizzard.j"):
        text = (ROOT / "build" / f).read_text(encoding="utf-8", errors="replace")
        names |= set(re.findall(r"(?m)^\s*(?:constant\s+)?(?:native|function)\s+(\w+)", text))
        names |= set(re.findall(r"(?m)^\s*(?:constant\s+)?\w+\s+(?:array\s+)?(\w+)\s*(?:=|$)", text))
    for f in (ROOT / "src/Warcraft.Cartographer/Lua").glob("*.lua"):
        names |= set(re.findall(r"(?m)^\s*(?:function\s+)?(\w+)\s*(?:=|\()", f.read_text(encoding="utf-8", errors="replace")))
    return names


def main():
    run = subprocess.run(["luac5.3", "-l", "-l", "-p", sys.argv[1]], capture_output=True, text=True)
    if run.returncode:
        print("does not parse:", run.stderr.strip()[:500])
        return 1
    read, names = collections.defaultdict(list), known()
    for line in run.stdout.split("\n"):
        m = re.match(r'\s+\d+\s+\[(\d+)\]\s+(GETTABUP|SETTABUP)\s.*?;\s+_ENV "([^"]+)"', line)
        if m and m[2] == "SETTABUP":
            names.add(m[3])
        elif m:
            read[m[3]].append(int(m[1]))
    missing = sorted(n for n in read if n not in names)
    text = Path(sys.argv[1]).read_text(encoding="utf-8", errors="replace").split("\n") if missing else []
    for n in missing:
        print(f"MISSING {n}: " + "; ".join(f"line {i}: {text[i - 1].strip()[:90]}" for i in read[n][:3]))
    print(f"lua globals: {len(read)} read, {len(missing)} missing")
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
