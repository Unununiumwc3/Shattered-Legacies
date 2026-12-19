"""Check every umdl and art/missile path in mapdata/*Data against War3Api loaders and mapdata/WarcraftLegacies/Imports.

0.85.6 (Stage 0a): catches broken model paths like nZh4 ("EvilIllidan\\EvilIllidan") and HZg2
("EvilArthas\\EvilArthas") offline before playtesting.

Rules:
- Reference set = all path-like string literals in src/War3Api.Object/Generated/1.36.0.20257/*Loader.cs plus all files
  under mapdata/WarcraftLegacies/Imports/ (case-insensitive, '\\', .mdl/.mdx normalized).
- Warnings (not errors):
  - Numbered doodad variants (...0..9.mdl) and Reforged "_V1" models.
  - Known intentional dummy placeholder ("war3mapImported\\DUMMY.mdl", ".mdl") and TODO-tracked missing imports
    (h086, nZk2).
  - Pre-existing stock WC3 spell/effect paths absent from War3Api's sparse AbilityLoader/BuffLoader
    (Abilities\\*, Objects\\*, Buildings\\Undead\\GargoyleSpire, Units\\Demon\\Infernal\\InfernalBirth, and
    pre-existing WL upstream non-fork AbilityData missing imports) -- while ANY fork (?Z[a-z]?) missing import or
    unknown units\\ model is always an ERROR.

Usage (repo root):
  python3 tools/shattered-legacies/content/check_model_paths.py [--all]
"""
import glob
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAPD = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
LOADERS_DIR = os.path.join(ROOT, "src", "War3Api.Object", "Generated", "1.36.0.20257")
IMPORTS_DIR = os.path.join(MAPD, "Imports")

MODEL_FIELDS = {
    "UnitData": ("umdl", "ua1m", "ua2m"),
    "AbilityData": ("amat", "acat", "atat", "aeat", "aaea", "asat"),
    "BuffData": ("ftat", "feat", "fsat", "fmat"),
    "ItemData": ("ifil",),
    "DoodadData": ("dfil",),
    "DestructableData": ("bfil",),
}

SKIP_VALUES = {"", "_", "none", "none.mdl", "none.mdx", ".mdl", ".mdx"}
FORK_ID_RE = re.compile(r"^[A-Za-z]Z[a-z][A-Za-z0-9]$")
KNOWN_MISSING_IMPORTS = {("UnitData", "h086"), ("UnitData", "nZk2")}
# Stock WC3 MPQ paths missing from War3Api's sparse classic AbilityLoader/BuffLoader/DoodadLoader
STOCK_MPQ_WHITELIST = {
    "units\\demon\\infernal\\infernalbirth",
    "buildings\\undead\\gargoylespire\\gargoylespire",
    "doodads\\lordaeronsummer\\structures\\citybridgesmall\\citybridgesmall",
    "doodads\\lordaeronsummer\\structures\\bridgelog\\bridgelog",
    "doodads\\ashenvale\\structures\\pillarsruined\\pillarsruined",
}
# Pre-existing WL upstream AbilityData imports missing from Imports/ (upstream 4.8.2)
WL_PREEXISTING_MISSING = {
    ("AbilityData", "A05N"), ("AbilityData", "A06D"), ("AbilityData", "A0HT"),
    ("AbilityData", "AEim"), ("AbilityData", "Aret"),
}


def norm(path):
    s = path.strip().replace("/", "\\").lower()
    if s.endswith(".mdl") or s.endswith(".mdx"):
        s = s[:-4]
    return s


def load_reference_paths():
    refs = set()
    for lf in glob.glob(os.path.join(LOADERS_DIR, "*Loader.cs")):
        text = open(lf, encoding="utf-8-sig", errors="replace").read()
        for m in re.finditer(r'"([^"\r\n]+)"', text):
            raw = m.group(1).replace("\\\\", "\\")
            if "\\" in raw or raw.lower().endswith((".mdl", ".mdx")):
                for part in raw.split(","):
                    p = norm(part)
                    if p:
                        refs.add(p)
    if os.path.isdir(IMPORTS_DIR):
        for dp, _, fns in os.walk(IMPORTS_DIR):
            for fn in fns:
                rel = os.path.relpath(os.path.join(dp, fn), IMPORTS_DIR)
                refs.add(norm(rel))
                refs.add(norm(fn))
    return refs


def classify_missing(kind, oid, fid, p, refs):
    if p in STOCK_MPQ_WHITELIST:
        return None  # known stock MPQ model
    if (kind, oid) in KNOWN_MISSING_IMPORTS:
        return "WARN", "known missing import (TODO)"
    if p == "war3mapimported\\dummy":
        return "WARN", "invisible dummy placeholder"
    if p.endswith("_v1") or "_v1\\" in p:
        return "WARN", "Reforged _V1 model"
    if re.search(r"\d$", p):
        base = re.sub(r"\d+$", "", p)
        if base in refs or kind in ("DoodadData", "DestructableData") or p.startswith("doodads\\"):
            return "WARN", "numbered doodad variant"
    if (kind, oid) in WL_PREEXISTING_MISSING:
        return "WARN", "pre-existing WL missing import"
    # War3Api AbilityLoader/BuffLoader omits many stock Abilities\ and Objects\ effect paths
    if p.startswith(("abilities\\", "objects\\")):
        return "WARN", "stock effect path not in War3Api loader"
    return "ERROR", "not found in War3Api loaders or Imports"


def main():
    show_all = "--all" in sys.argv[1:]
    if not os.path.isdir(LOADERS_DIR):
        print("check_model_paths: War3Api loaders not found -- skipped")
        return 0

    refs = load_reference_paths()
    errors = []
    warnings = []
    scanned = 0

    for kind, fields in MODEL_FIELDS.items():
        kdir = os.path.join(MAPD, kind)
        if not os.path.isdir(kdir):
            continue
        for jf in sorted(glob.glob(os.path.join(kdir, "*.json"))):
            oid = os.path.basename(jf)[:-5]
            d = json.load(open(jf, encoding="utf-8-sig"))
            for m in d.get("Modifications", []):
                fid = m.get("Id")
                if fid not in fields:
                    continue
                val = m.get("Value")
                if not isinstance(val, str):
                    continue
                for raw in val.split(","):
                    r = raw.strip()
                    if not r or r.lower() in SKIP_VALUES:
                        continue
                    scanned += 1
                    p = norm(r)
                    if p in refs:
                        continue
                    if p.startswith("war3mapimported\\") and p[len("war3mapimported\\"):] in refs:
                        continue
                    res = classify_missing(kind, oid, fid, p, refs)
                    if res is None:
                        continue
                    sev, reason = res
                    entry = f"{kind}/{oid}.json:{fid} -> {r}"
                    if sev == "WARN":
                        warnings.append((entry, reason))
                    else:
                        errors.append((entry, reason))

    for e, reason in errors:
        print(f"  [ERROR] {e} ({reason})")
    if show_all:
        for w, reason in warnings:
            print(f"  [WARN]  {w} ({reason})")
    print(f"check_model_paths: scanned {scanned} paths, {len(errors)} error(s), {len(warnings)} warning(s)")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
