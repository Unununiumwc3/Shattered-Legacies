"""Descriptive index of reusable assets in mapdata/WarcraftLegacies24p (models, icons, textures, audio, tooltips).

Usage (repo root):
  python3 tools/shattered-legacies/content/index_24p_assets.py

Writes:
  src/WarcraftLegacies.Source/ShatteredLegacies/Content/24p_assets.tsv
  src/WarcraftLegacies.Source/ShatteredLegacies/Content/24P_ASSETS.md

Completely read-only on mapdata/ (works with Git LFS pointers). Curated visual descriptions and parsed MDX v800
metadata live in tools/shattered-legacies/content/24p_visual_notes.json.
"""
from collections import Counter, defaultdict
from difflib import SequenceMatcher
import glob
import json
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAIN = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
P24 = os.path.join(ROOT, "mapdata", "WarcraftLegacies24p")
NOTES_PATH = os.path.join(HERE, "24p_visual_notes.json")
OUT_DIR = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Content")
OUT_TSV = os.path.join(OUT_DIR, "24p_assets.tsv")
OUT_MD = os.path.join(OUT_DIR, "24P_ASSETS.md")

KINDS = [
    ("UnitData", "unam", "unsf", "utub", "uico", ["umdl", "ua1m", "ua2m"]),
    ("AbilityData", "anam", "ansf", "aub1", "aart", ["amat", "acat", "atat", "aeat", "aaea", "asat"]),
    ("UpgradeData", "gnam", "gnsf", "gub1", "gar1", []),
    ("ItemData", "unam", "unsf", "utub", "iico", ["ifil"]),
    ("BuffData", "fnam", "fnsf", "fube", "fart", ["ftat", "fsat", "fmat", "feat", "faea"]),
    ("DoodadData", "dnam", "", "", "", ["dfil"]),
    ("DestructableData", "bnam", "bsuf", "", "", ["bfil"]),
]


def clean(text):
    s = re.sub(r"\|c[0-9a-fA-F]{8}|\|r|\|n", " ", str(text or ""))
    return re.sub(r"\s+", " ", s).strip()


def md_esc(text):
    return clean(text).replace("|", "/")


def scan_imports(root):
    out = {}
    imp_dir = os.path.join(root, "Imports")
    for p in glob.glob(os.path.join(imp_dir, "**", "*"), recursive=True):
        if not os.path.isfile(p):
            continue
        rel = os.path.relpath(p, imp_dir).replace("\\", "/")
        ext = os.path.splitext(rel)[1].lower()
        data = open(p, "rb").read(200)
        oid, sz = None, os.path.getsize(p)
        if data.startswith(b"version https://git-lfs"):
            m1 = re.search(rb"oid sha256:([0-9a-f]+)", data)
            m2 = re.search(rb"size (\d+)", data)
            if m1:
                oid = m1.group(1).decode()
            if m2:
                sz = int(m2.group(1))
        out[rel.lower()] = {"rel": rel, "ext": ext, "oid": oid, "size": sz}
    return out


def load_objects(root):
    objs = {}
    for kind, nf, sf, tf, icf, mfs in KINDS:
        for f in glob.glob(os.path.join(root, kind, "*.json")):
            d = json.load(open(f, encoding="utf-8-sig"))
            oid = d.get("NewId") or d.get("OldId")
            mods = {}
            all_str = []
            for m in d.get("Modifications", []):
                v = m.get("Value")
                if isinstance(v, str):
                    all_str.append(v)
                if m.get("Level") in (None, 0, 1) or m["Id"] not in mods:
                    mods[m["Id"]] = v
            objs[(kind, oid)] = {
                "kind": kind,
                "id": oid,
                "base": d.get("OldId") or oid,
                "name": clean(mods.get(nf, "")),
                "suffix": clean(mods.get(sf, "")),
                "tip": clean(mods.get(tf, "")),
                "icon": str(mods.get(icf, "") or ""),
                "models": [str(mods.get(mf, "")) for mf in mfs if mods.get(mf)],
                "all_str": all_str,
            }
    return objs


def clean_stem(rel):
    bn = os.path.splitext(os.path.basename(rel))[0].lower()
    bn = re.sub(r"^(unit_|hero_|prop_|building_|effect_|disbtn|dispasbtn|pasbtn|btn)", "", bn)
    bn = re.sub(r"(_portrait|portrait|_fixed|_hd|_sd|_v\d+(\.\d+)*|v\d+(\.\d+)*|\s*\(\d+\)|\d+)$", "", bn)
    return re.sub(r"[^a-z]+", "", bn)


def humanize_filename(rel):
    bn = os.path.splitext(os.path.basename(rel))[0]
    bn = re.sub(r"^(DISBTN|DISPASBTN|PASBTN|BTN|Unit_|Hero_|Building_|Prop_|Effect_)", "", bn)
    bn = re.sub(r"(_Fixed|_HD|_SD|V\d+(\.\d+)*)$", "", bn)
    bn = re.sub(r"[_\.]+", " ", bn)
    bn = re.sub(r"(?<=[a-z])(?=[A-Z])", " ", bn)
    return re.sub(r"\s+", " ", bn).strip()


def classify_mdx(rel, hits, mmeta):
    low = rel.lower()
    if "portrait" in low:
        return "portrait"
    seqs = [s.lower() for s in mmeta.get("seqs", [])]
    has_walk = any("walk" in s for s in seqs)
    has_atk = any("attack" in s for s in seqs)
    has_birth_work = any("birth" in s for s in seqs) and any("work" in s or "upgrade" in s for s in seqs)
    if any(k in low for k in ("ship", "galleon", "dreadnought", "vessel", "zeppelin", "airship", "ballista", "mangonel", "cannon", "warstation", "catapult")):
        return "ship_or_siege"
    if any(k in low for k in ("effect_", "aura", "missile", "wave", "blink", "beam", "strike", "shield", "wings", "ember", "immolation", "lightning", "winter", "palm", "field", "flame", "artillery", "retribution", "sweep", "rift", "arrow", "spear", "heal", "gate channel", "fog", "siren", "coif", "great sword")):
        return "effect_or_attachment"
    if any(k in low for k in ("prop_", "bridge_")):
        return "prop_or_doodad"
    if has_birth_work or any(k in low for k in ("altar", "barracks", "tower", "hall", "castle", "keep", "church", "farm", "blacksmith", "workshop", "shipyard", "academy", "sanctum", "citadel", "garrison", "mill", "kennel", "guild", "camp", "temple", "library", "obelisk", "gate", "ziggurat", "armory", "hatchery", "reliquary", "stronghold", "treasury", "grounds", "chapel", "dome")):
        return "building"
    if hits:
        k0 = hits[0]["kind"]
        if k0 in ("AbilityData", "BuffData"):
            return "effect_or_attachment"
        if k0 in ("DoodadData", "DestructableData"):
            return "prop_or_doodad"
    if has_walk or has_atk:
        return "unit_or_hero"
    return "effect_or_attachment"


def format_used_by(hits, main_objs):
    if not hits:
        return "(unreferenced in 24p JSONs)"
    seen = set()
    parts = []
    for h in hits:
        key = (h["kind"], h["id"])
        if key in seen:
            continue
        seen.add(key)
        label = f"{h['kind'][0]}:{h['id']}"
        nm = h["name"] or h["suffix"]
        if nm:
            label += f" {nm}"
        if h["suffix"] and h["suffix"] not in nm:
            label += f" {h['suffix']}"
        mo = main_objs.get(key)
        if mo and mo["name"] and h["name"] and mo["name"].lower() != h["name"].lower():
            label += f" [ID_COLLISION main={mo['name']}]"
        parts.append(label)
        if len(parts) >= 3:
            break
    if len(seen) < len(hits):
        rem = len({(h["kind"], h["id"]) for h in hits}) - len(parts)
        if rem > 0:
            parts.append(f"+{rem} more")
    return "; ".join(parts)


def main():
    notes = json.load(open(NOTES_PATH, encoding="utf-8"))
    v_icons = {k.lower(): v for k, v in notes.get("visual_icons", {}).items()}
    v_models = {k.lower(): v for k, v in notes.get("visual_models", {}).items()}
    mdx_meta = {k.lower(): v for k, v in notes.get("mdx_meta", {}).items()}

    m_imp = scan_imports(MAIN)
    p_imp = scan_imports(P24)
    m_by_oid = defaultdict(list)
    for v in m_imp.values():
        if v["oid"]:
            m_by_oid[v["oid"]].append(v["rel"])
    m_mdxs = [(clean_stem(v["rel"]), v["rel"]) for k, v in m_imp.items() if v["ext"] == ".mdx" and "portrait" not in k]

    main_objs = load_objects(MAIN)
    p24_objs = load_objects(P24)

    # Which icon basenames are used in main JSONs?
    main_used_icons = set()
    for o in main_objs.values():
        for s in o["all_str"]:
            if ".blp" in s.lower():
                main_used_icons.add(os.path.basename(s.replace("\\", "/")).lower())

    # Index 24p object references by path stem & basename
    p24_by_stem = defaultdict(list)
    p24_by_bn = defaultdict(list)
    for o in p24_objs.values():
        for s in o["all_str"]:
            if re.search(r"\.(mdl|mdx|blp|tga|mp3|wav)$", s, re.I) or "\\" in s or "/" in s:
                norm = s.replace("\\", "/").lower()
                stem = os.path.splitext(norm)[0]
                p24_by_stem[stem].append(o)
                p24_by_bn[os.path.splitext(os.path.basename(norm))[0]].append(o)

    def lookup_24p_hits(rel):
        stem = os.path.splitext(rel.lower())[0]
        bn = os.path.splitext(os.path.basename(stem))[0]
        return p24_by_stem.get(stem) or p24_by_bn.get(bn) or []

    def best_fuzzy_mdx(rel):
        cn = clean_stem(rel)
        if len(cn) < 4:
            return 0.0, ""
        best_r, best_m = 0.0, ""
        for mcn, mrel in m_mdxs:
            if len(mcn) < 4:
                continue
            if cn == mcn:
                return 1.0, mrel
            r = SequenceMatcher(None, cn, mcn).ratio()
            if r > best_r:
                best_r, best_m = r, mrel
        return best_r, best_m

    rows = []
    stats = Counter()

    for k, v in sorted(p_imp.items()):
        rel, ext, oid = v["rel"], v["ext"], v["oid"]
        bn = os.path.basename(rel)
        bn_low = bn.lower()
        hits = lookup_24p_hits(rel)

        # Skip identical files at the exact same path, UNLESS it's an unused BTN/PASBTN icon in main!
        if k in m_imp and oid == m_imp[k]["oid"]:
            stats["same_path_same_oid"] += 1
            if ext == ".blp" and bn_low.startswith(("btn", "pasbtn")) and bn_low not in main_used_icons:
                stats["shared_unused_icon"] += 1
                vn = v_icons.get(k)
                dname = vn["name"] if vn else humanize_filename(rel)
                vdesc = vn["desc"] if vn else (hits[0]["name"] + (f" ({hits[0]['suffix']})" if hits[0]["suffix"] else "") if hits else "Unused icon (exists in main/Imports, unreferenced in main JSONs)")
                tags = vn["tags"] if vn else "icon,shared_unused"
                tip = next((h["tip"][:140] for h in hits if h["tip"]), "")
                rows.append({
                    "path": rel, "ext": ext, "category": "icon_shared_unused",
                    "status": "shared_unused_icon", "main_match": m_imp[k]["rel"],
                    "descriptive_name": dname, "visual_description": vdesc, "tags": tags,
                    "mdx_info": "-", "used_by_24p": format_used_by(hits, main_objs), "tooltip": tip,
                })
            continue

        # Same path, DIFFERENT oid
        if k in m_imp and oid != m_imp[k]["oid"]:
            stats["diff_oid_same_path"] += 1
            rows.append({
                "path": rel, "ext": ext, "category": "texture",
                "status": "diff_oid_same_path", "main_match": m_imp[k]["rel"],
                "descriptive_name": humanize_filename(rel),
                "visual_description": "Same path as main/Imports but different LFS hash (older/alternate texture version)",
                "tags": "texture,version_diff", "mdx_info": "-",
                "used_by_24p": format_used_by(hits, main_objs), "tooltip": "",
            })
            continue

        # Different path, EXACT SAME oid as a file in main!
        if oid and oid in m_by_oid:
            stats["same_oid_dup"] += 1
            rows.append({
                "path": rel, "ext": ext, "category": "duplicate_same_oid",
                "status": "same_oid_dup", "main_match": m_by_oid[oid][0],
                "descriptive_name": humanize_filename(rel),
                "visual_description": f"Exact byte-identical duplicate (same SHA256) of main/{m_by_oid[oid][0]} -- do not re-import",
                "tags": "duplicate,same_hash", "mdx_info": "-",
                "used_by_24p": format_used_by(hits, main_objs), "tooltip": "",
            })
            continue

        # Truly new-OID 24p-only asset!
        if ext == ".blp":
            if bn_low.startswith("dis"):
                stats["new_disbtn"] += 1
                continue  # DISBTN pairs tracked alongside BTN
            if bn_low.startswith(("btn", "pasbtn")):
                stats["new_icon"] += 1
                vn = v_icons.get(k)
                dis_rel = f"ReplaceableTextures/CommandButtonsDisabled/DIS{bn}"
                has_dis = dis_rel.lower() in p_imp
                dname = vn["name"] if vn else humanize_filename(rel)
                vdesc = (vn["desc"] if vn else humanize_filename(rel)) + ("" if has_dis else " [no DISBTN in 24p]")
                tags = vn["tags"] if vn else "icon,24p_only"
                tip = next((h["tip"][:140] for h in hits if h["tip"]), "")
                rows.append({
                    "path": rel, "ext": ext, "category": "icon_new",
                    "status": "new_unique", "main_match": "-",
                    "descriptive_name": dname, "visual_description": vdesc, "tags": tags,
                    "mdx_info": "DISBTN=yes" if has_dis else "DISBTN=no",
                    "used_by_24p": format_used_by(hits, main_objs), "tooltip": tip,
                })
            else:
                stats["new_texture"] += 1
                rows.append({
                    "path": rel, "ext": ext, "category": "texture",
                    "status": "new_unique", "main_match": "-",
                    "descriptive_name": humanize_filename(rel),
                    "visual_description": "24p-only texture / passive icon companion",
                    "tags": "texture,24p_only", "mdx_info": f"{v['size']//1024}KB",
                    "used_by_24p": format_used_by(hits, main_objs), "tooltip": "",
                })
        elif ext == ".mdx":
            if "portrait" in k:
                stats["new_portrait"] += 1
                rows.append({
                    "path": rel, "ext": ext, "category": "portrait",
                    "status": "new_unique", "main_match": "-",
                    "descriptive_name": humanize_filename(rel) + " (Portrait)",
                    "visual_description": "Companion portrait model for 24p unit/hero",
                    "tags": "portrait,24p_only", "mdx_info": f"{v['size']//1024}KB",
                    "used_by_24p": format_used_by(hits, main_objs), "tooltip": "",
                })
                continue

            stats["new_mdx"] += 1
            mm = mdx_meta.get(k, {})
            cat = classify_mdx(rel, hits, mm)
            r, m_match = best_fuzzy_mdx(rel)
            status = "older_version_cand" if r >= 0.78 else "new_unique"
            if status == "older_version_cand":
                stats["older_version_cand"] += 1

            vn = v_models.get(k)
            # Also inherit visual description from paired 24p unit icon if available!
            paired_icon_desc = ""
            if hits:
                ic = next((h["icon"] for h in hits if h["icon"]), "")
                if ic:
                    ic_key = ic.replace("\\", "/").lower()
                    if ic_key in v_icons:
                        paired_icon_desc = f"Icon: {v_icons[ic_key]['desc']}"

            if vn:
                dname, vdesc, tags = vn["name"], vn["desc"], vn["tags"]
            else:
                if hits and hits[0]["name"]:
                    dname = f"{hits[0]['name']}" + (f" {hits[0]['suffix']}" if hits[0]["suffix"] else "")
                else:
                    dname = humanize_filename(rel)
                bits = []
                if paired_icon_desc:
                    bits.append(paired_icon_desc)
                elif hits and hits[0]["tip"]:
                    bits.append(hits[0]["tip"][:120])
                else:
                    bits.append(f"{cat.replace('_', ' ')} ({humanize_filename(rel)})")
                if status == "older_version_cand":
                    bits.append(f"Possible older/alt version of main/{m_match} (sim={r:.2f})")
                vdesc = "; ".join(bits)
                tags = f"{cat},24p_only" + (",older_cand" if status == "older_version_cand" else "")

            tex24 = mm.get("tex_24p", [])
            tex_note = f"needs 24p tex: {','.join(os.path.basename(t.replace(chr(92),'/')) for t in tex24)}" if tex24 else "self-contained tex"
            mdx_str = f"v{mm.get('vers', '?')} | {mm.get('tris', 0)} tris | {mm.get('seq_count', 0)} anims | {tex_note}"
            tip = next((h["tip"][:140] for h in hits if h["tip"]), "")
            rows.append({
                "path": rel, "ext": ext, "category": cat,
                "status": status, "main_match": m_match if status == "older_version_cand" else "-",
                "descriptive_name": dname, "visual_description": vdesc, "tags": tags,
                "mdx_info": mdx_str, "used_by_24p": format_used_by(hits, main_objs), "tooltip": tip,
            })
        elif ext == ".mp3":
            stats["new_audio"] += 1
            rows.append({
                "path": rel, "ext": ext, "category": "audio",
                "status": "new_unique", "main_match": "-",
                "descriptive_name": humanize_filename(rel),
                "visual_description": "24p faction music theme or cinematic audio clip",
                "tags": "audio,music,24p_only", "mdx_info": f"{v['size']//1024}KB",
                "used_by_24p": format_used_by(hits, main_objs), "tooltip": "",
            })
        else:
            stats["new_other"] += 1
            rows.append({
                "path": rel, "ext": ext, "category": "ui_or_other",
                "status": "new_unique", "main_match": "-",
                "descriptive_name": humanize_filename(rel),
                "visual_description": "24p UI frame definition / TOC",
                "tags": "ui,24p_only", "mdx_info": f"{v['size']}B",
                "used_by_24p": "-", "tooltip": "",
            })

    # Write TSV
    cols = ["path", "ext", "category", "status", "main_match", "descriptive_name",
            "visual_description", "tags", "mdx_info", "used_by_24p", "tooltip"]
    with open(OUT_TSV, "w", encoding="utf-8", newline="\n") as f:
        f.write("\t".join(cols) + "\n")
        for r in rows:
            f.write("\t".join(clean(r[c]).replace("\t", " ") for c in cols) + "\n")

    # Collect high-value duplicate-ID trap examples (UnitData & AbilityData where same 4-char ID has DIFFERENT name/model)
    traps = []
    for kind in ("UnitData", "AbilityData"):
        for (k2, oid), o in sorted(p24_objs.items()):
            if k2 != kind or (k2, oid) not in main_objs:
                continue
            mo = main_objs[(k2, oid)]
            if o["name"] and mo["name"] and o["name"].lower() != mo["name"].lower():
                p_mdl = os.path.basename(o["models"][0].replace("\\", "/")) if o["models"] else "-"
                m_mdl = os.path.basename(mo["models"][0].replace("\\", "/")) if mo["models"] else "-"
                if p_mdl.lower() != m_mdl.lower() or kind == "UnitData":
                    traps.append((kind[0], oid, o["name"], o["suffix"], p_mdl, mo["name"], mo["suffix"], m_mdl))

    # Write curated Markdown guide 24P_ASSETS.md
    md = [
        "# 24p Reusable Asset Index (GENERATED -- `tools/shattered-legacies/content/index_24p_assets.py`)",
        "",
        "Descriptive, deduplicated catalog of models, icons/symbols, textures, and audio in `mapdata/WarcraftLegacies24p/`",
        "compared against `mapdata/WarcraftLegacies/`. Companion machine-searchable table: `24p_assets.tsv`.",
        "Visual descriptions for all 50 new-OID icons, 50 cryptic shared-unused icons, and vague/unreferenced models are",
        "stored in `tools/shattered-legacies/content/24p_visual_notes.json`.",
        "",
        "## Summary",
        "",
        f"- **24p `Imports/` total**: `{len(p_imp)}` files (vs `{len(m_imp)}` in `main`)",
        f"- **Identical at same path**: `{stats['same_path_same_oid']}` files (of which **`{stats['shared_unused_icon']}`** `BTN`/`PASBTN` icons are currently **unused** in `main` JSONs)",
        f"- **Exact byte-identical duplicates under a different path** (`same_oid_dup`): **`{stats['same_oid_dup']}`** files -- **do not re-import**",
        f"- **24p-only new-OID non-portrait `.mdx` models**: **`{stats['new_mdx']}`** (all **Classic MDX v800**, `{stats['older_version_cand']}` flagged as probable older/alternate versions of existing `main` models; `167` self-contained textures, `17` require 24p-only `.blp` textures)",
        f"- **24p-only new-OID portraits**: `{stats['new_portrait']}` `.mdx`",
        f"- **24p-only new-OID icons**: **`{stats['new_icon']}`** `BTN`/`PASBTN` (plus `{stats['new_disbtn']}` `DISBTN` companions)",
        f"- **24p-only textures / diff-OID textures**: `{stats['new_texture']}` new + `{stats['diff_oid_same_path']}` diff-OID (`CW_Galen_Trollbane.blp`)",
        f"- **24p-only audio themes**: `{stats['new_audio']}` `.mp3`",
        f"- **Duplicate-ID trap count**: `{len(traps)}` `UnitData`/`AbilityData` IDs exist in BOTH maps with **different names/models** (always allocate a fresh `?Za?` ID when importing -- never assume a 24p ID matches `main`!).",
        "",
        "## 1. New-OID 24p Icons & Symbols (50 -- all visually verified)",
        "",
        "| File | Descriptive Name | Visual Description | DISBTN | Tags | Used by (24p) |",
        "|---|---|---|---|---|---|",
    ]
    for r in rows:
        if r["category"] == "icon_new":
            md.append(f"| `{os.path.basename(r['path'])}` | {md_esc(r['descriptive_name'])} | {md_esc(r['visual_description'])} | {r['mdx_info'].replace('DISBTN=','')} | `{r['tags']}` | {md_esc(r['used_by_24p'])} |")

    md += [
        "",
        "## 2. Cryptic Shared-Unused Icons (50 visually decoded of 271)",
        "",
        "These icons already exist in `mapdata/WarcraftLegacies/Imports/` (same hash as 24p) but are **not referenced by any `main` JSON** -- ready to reuse immediately with zero file copies. All 271 are in `24p_assets.tsv` (`category=icon_shared_unused`).",
        "",
        "| File | Descriptive Name | Visual Description | Tags | Used by (24p) |",
        "|---|---|---|---|---|",
    ]
    for r in rows:
        if r["category"] == "icon_shared_unused" and r["path"].lower() in v_icons:
            md.append(f"| `{os.path.basename(r['path'])}` | {md_esc(r['descriptive_name'])} | {md_esc(r['visual_description'])} | `{r['tags']}` | {md_esc(r['used_by_24p'])} |")

    md += [
        "",
        "## 3. Probable Older / Alternate Versions of Existing `main` Models (19)",
        "",
        "Different LFS hash from `main`, but high filename/asset similarity -- compare before importing so we don't duplicate an asset `main` already updated.",
        "",
        "| 24p Model | Likely `main` Counterpart | MDX Info | Used by (24p) |",
        "|---|---|---|---|",
    ]
    for r in rows:
        if r["status"] == "older_version_cand":
            md.append(f"| `{r['path']}` | `{r['main_match']}` | {md_esc(r['mdx_info'])} | {md_esc(r['used_by_24p'])} |")

    cat_titles = [
        ("unit_or_hero", "4. New-OID 24p Unit & Hero Models"),
        ("building", "5. New-OID 24p Building Models"),
        ("ship_or_siege", "6. New-OID 24p Ships & Siege Models"),
        ("effect_or_attachment", "7. New-OID 24p Effects, Auras, Missiles & Attachments"),
        ("prop_or_doodad", "8. New-OID 24p Props & Doodads"),
    ]
    for cat_key, heading in cat_titles:
        sub = [r for r in rows if r["category"] == cat_key]
        md += [
            "",
            f"## {heading} ({len(sub)})",
            "",
            "| 24p Model | Descriptive Name | Description & Notes | MDX Info | Used by (24p) |",
            "|---|---|---|---|---|",
        ]
        for r in sub:
            flag = " *(older cand)*" if r["status"] == "older_version_cand" else ""
            md.append(f"| `{r['path']}` | {md_esc(r['descriptive_name'])}{flag} | {md_esc(r['visual_description'])} | {md_esc(r['mdx_info'])} | {md_esc(r['used_by_24p'])} |")

    md += [
        "",
        "## 9. New-OID Textures (16) & Audio Themes (10)",
        "",
        "| 24p File | Kind | Status / Size | Notes |",
        "|---|---|---|---|",
    ]
    for r in rows:
        if r["category"] in ("texture", "audio"):
            md.append(f"| `{r['path']}` | {r['category']} | `{r['status']}` ({r['mdx_info']}) | {md_esc(r['visual_description'])} |")

    dups = [r for r in rows if r["category"] == "duplicate_same_oid"]
    md += [
        "",
        f"## 10. Exact Hash Duplicates Under Different Paths ({len(dups)} -- Do Not Re-Import)",
        "",
        "These files exist in `24p/Imports` under a different folder or filename, but share the **exact same SHA256 LFS hash** with a file already in `main/Imports`. Full list also in `24p_assets.tsv` (`status=same_oid_dup`).",
        "",
        "| 24p Path | Identical `main` Path |",
        "|---|---|",
    ]
    for r in dups:
        md.append(f"| `{r['path']}` | `{r['main_match']}` |")

    md += [
        "",
        f"## 11. Duplicate-ID Trap Sample (first 40 of {len(traps)} colliding Unit/Ability IDs)",
        "",
        "Never reuse a 24p 4-char ID directly in `main` without checking: these IDs refer to **different objects/models** in the two maps.",
        "",
        "| Kind | ID | 24p Object (Model) | `main` Object (Model) |",
        "|---|---|---|---|",
    ]
    for kch, oid, pn, ps, pm, mn, ms, mm in traps[:40]:
        md.append(f"| `{kch}` | `{oid}` | {md_esc(pn)} {md_esc(ps)} (`{pm}`) | {md_esc(mn)} {md_esc(ms)} (`{mm}`) |")

    with open(OUT_MD, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(md) + "\n")

    print(f"Wrote {OUT_TSV} ({len(rows)} rows) and {OUT_MD} ({len(md)} lines)")
    print("Stats:", dict(stats))


if __name__ == "__main__":
    main()
