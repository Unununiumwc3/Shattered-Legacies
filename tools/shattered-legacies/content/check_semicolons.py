"""Check display text for semicolons (TODO N51: short sentences and line breaks instead of semicolons).

0.87.1 (Stage 6): gating by default for fork scope (--fork-only, exit 1 on findings; pass --warn-only to warn).
Scans fork scope by default (?Z[a-z]? objects in mapdata/*Data and *Data.zhCN, plus mapdata/zhCN/ and C# strings in
src/WarcraftLegacies.Source/ShatteredLegacies/ excluding Content/ and Testing/). Pass --all to include WL objects
and WL Factions/Shared quests (warn-only unless --strict is also given).

Usage (repo root):
  python3 tools/shattered-legacies/content/check_semicolons.py [--fork-only] [--all] [--strict] [--warn-only]
"""
import glob
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAPD = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
SRC_SL = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies")
SRC_WL = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Factions")

TEXT_FIELDS = {
    "anam", "atp1", "aub1", "aut1", "auu1", "arut", "aret", "ansf",
    "unam", "utip", "utub", "uawt", "urev", "upro", "unsf",
    "gnam", "gtp1", "gub1", "gnsf",
    "ides", "iutb",
    "fnam", "ftip", "fube", "fnsf",
    "bnam",
}

FORK_ID_RE = re.compile(r"^[A-Za-z]Z[a-z][A-Za-z0-9]$")
STRING_RE = re.compile(r'(?<!@)"((?:\\.|[^"\\])*)"')


def is_fork_id(oid):
    return bool(FORK_ID_RE.match(oid))


def scan_json(include_all):
    findings = []
    dirs = [
        "AbilityData", "UnitData", "UpgradeData", "ItemData", "BuffData", "DestructableData",
        "AbilityData.zhCN", "UnitData.zhCN", "UpgradeData.zhCN", "ItemData.zhCN", "BuffData.zhCN",
        "DestructableData.zhCN",
    ]
    for sub in dirs:
        dpath = os.path.join(MAPD, sub)
        if not os.path.isdir(dpath):
            continue
        is_zh = sub.endswith(".zhCN")
        for jf in sorted(glob.glob(os.path.join(dpath, "*.json"))):
            oid = os.path.basename(jf)[:-5]
            if not include_all and not is_zh and not is_fork_id(oid):
                continue
            if not include_all and is_zh and not is_fork_id(oid):
                # In fork scope, include zhCN overlays for fork objects (and optionally all zhCN if requested)
                continue
            d = json.load(open(jf, encoding="utf-8-sig"))
            for m in d.get("Modifications", []):
                fid = m.get("Id")
                val = m.get("Value")
                if fid in TEXT_FIELDS and isinstance(val, str) and (";" in val or "；" in val):
                    rel = os.path.relpath(jf, ROOT)
                    findings.append((rel, fid, val))
    zh_dir = os.path.join(MAPD, "zhCN")
    if os.path.isdir(zh_dir):
        for jf in sorted(glob.glob(os.path.join(zh_dir, "*.json"))):
            d = json.load(open(jf, encoding="utf-8-sig"))
            if isinstance(d, dict):
                for k, val in d.items():
                    if isinstance(val, str) and (";" in val or "；" in val):
                        findings.append((os.path.relpath(jf, ROOT), k, val))
    return findings


def scan_cs(include_all):
    findings = []
    roots = [SRC_SL] + ([SRC_WL] if include_all else [])
    for r in roots:
        for cs in sorted(glob.glob(os.path.join(r, "**", "*.cs"), recursive=True)):
            rel = os.path.relpath(cs, ROOT)
            if "/Content/" in rel or "/Testing/" in rel or rel.endswith(".g.cs"):
                continue
            lines = open(cs, encoding="utf-8-sig", errors="replace").read().splitlines()
            for lineno, line in enumerate(lines, 1):
                stripped = line.lstrip()
                if stripped.startswith("//") or stripped.startswith("using ") or "AiApi.Log" in line:
                    continue
                for m in STRING_RE.finditer(line):
                    s = m.group(1)
                    if ";" not in s and "；" not in s:
                        continue
                    # Ignore obvious code/log/debug formats (key=val; or single-token delimiters)
                    if len(s) < 8 or s.strip() in (";", "; ", ";\\n"):
                        continue
                    # Heuristic: skip technical strings without spaces (paths, formats)
                    if " " not in s and "；" not in s:
                        continue
                    findings.append((f"{rel}:{lineno}", "string", s))
    return findings


def main():
    args = set(sys.argv[1:])
    include_all = "--all" in args
    warn_only = "--warn-only" in args
    strict = (not warn_only) and (not include_all or "--strict" in args)
    jf = scan_json(include_all)
    cf = scan_cs(include_all)
    total = len(jf) + len(cf)
    scope = "all" if include_all else "fork-only"
    for loc, fid, val in jf[:30]:
        preview = val.replace("\n", " ")[:90]
        print(f"  [{scope}] {loc} ({fid}): {preview}")
    if len(jf) > 30:
        print(f"  ... ({len(jf) - 30} more JSON findings)")
    for loc, fid, val in cf[:30]:
        preview = val.replace("\n", " ")[:90]
        print(f"  [{scope}] {loc}: {preview}")
    if len(cf) > 30:
        print(f"  ... ({len(cf) - 30} more C# findings)")
    mode = "STRICT" if strict else "WARN-ONLY"
    print(f"check_semicolons ({scope}, {mode}): {len(jf)} JSON + {len(cf)} C# = {total} finding(s)")
    return 1 if (strict and total > 0) else 0


if __name__ == "__main__":
    sys.exit(main())
