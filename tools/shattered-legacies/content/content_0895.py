"""0.89.5 content & balance pass:
  1. Majordomo Executus (UZz0) & Hakkar (UZa5) white-model fix: decode Hero_Executus.blp from /run/sandbox/source
     to clean palettised BLP1 under new non-LFS Imports/war3mapImported/Hero_Executus_Fixed.{blp,mdx} (never touching
     existing LFS placeholders) and render /home/agent/outbox/MajordomoPreview.png.
  2. Orcish Horde buffs (keep exclusive Blademaster vs Kor'kron choice -- buff both + core units, all 1 food):
     - o00G Blademaster: HP 1275->1475, dmg 30->42, armor 2->4
     - n03F Kor'kron Elite: HP 1600->1750, dmg 58->62, armor 4->6
     - ogru Grunt: HP 850->950, armor 3->4
     - o00A Far Seer: HP 1000->1175, dmg 20->28, armor 1->3
     - oshm Shaman: HP 800->900
  3. Tauren Tribes rework (all 1 food):
     - vP51 Tauren Chieftain: HP 1600->1750, dmg 58->60, armor 4->6
     - NEW Elite oZtb Ragetotem Berserker (bourrin.mdl, trained via RT02 at Tauren Halls, cap 6):
       AZtb Critical Strike (20% x2.0), AZtc Cleaving Attack (35% splash), AZtd Ragetotem Enrage (active Absk +45% AS/+20% MS),
       AZte Sunder Armor (AIcb Orb of Corruption -5 armor for 5 s, Idic=0, atar=ground)
     - Move vP52 Ogre Lord out of elite choice to Ogre Mound (o006) as Stonemaul unit (ureq=othl,RT21,RT20)
     - Wire h0CO Mammoth Wrangler (HP 1200->1350, 35g, 1 food) onto Wyvern Roost (otbe) for Rexxar's Tame the Mammoths quest
     - Core Tauren buffs: otau HP 1500->1650, dmg 28->34, armor 5->6; okod gold 45->35, HP 1100->1300; owyv HP 1100->1220

  python3 tools/shattered-legacies/content/content_0895.py
"""
import json
import struct
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
MAP = ROOT / "mapdata" / "WarcraftLegacies"
UNIT_DIR = MAP / "UnitData"
ABIL_DIR = MAP / "AbilityData"
UPG_DIR = MAP / "UpgradeData"
IMP_DIR = MAP / "Imports" / "war3mapImported"
SRC_IMP = Path("/run/sandbox/source/mapdata/WarcraftLegacies/Imports")
OUTBOX_DOMO = Path("/home/agent/outbox/MajordomoPreview.png")

sys.path.insert(0, str(ROOT / "tools" / "shattered-legacies" / "models"))
from wc3_hd2sd import write_blp  # noqa: E402
from wc3_preview import blp as read_blp  # noqa: E402

INT, REAL, UNREAL, TEXT = None, 1, 2, 3


def field(fid, val, ftype=INT, level=None, pointer=None):
    out = {"Id": fid}
    if level is not None:
        out["Level"] = level
    if pointer is not None:
        out["Pointer"] = pointer
    if ftype is not None:
        out["Type"] = ftype
    out["Value"] = val
    return out


def set_mod(path: Path, updates: dict):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    mods = data.setdefault("Modifications", [])
    for fid, (val, ftype) in updates.items():
        found = None
        for m in mods:
            if m.get("Id") == fid and m.get("Level") is None:
                found = m
                break
        if found is not None:
            found["Value"] = val
            if ftype is not None:
                found["Type"] = ftype
            elif "Type" in found:
                del found["Type"]
        else:
            mods.append(field(fid, val, ftype))
    # Preserve UTF-8 BOM on existing WL JSONs if present
    raw = path.read_bytes()
    enc = "utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8"
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False), encoding=enc)


def write_new(folder: Path, code: str, old_id: str, mods: list):
    folder.mkdir(parents=True, exist_ok=True)
    obj = {"OldId": old_id, "NewId": code, "Unk": [0], "Modifications": mods}
    (folder / f"{code}.json").write_text(json.dumps(obj, indent=2, ensure_ascii=False), encoding="utf-8")


def fix_majordomo_asset():
    """Decode JPEG-CMYK Hero_Executus.blp into clean palettised BLP1 & patch TEXS[0] in a new non-LFS MDX copy."""
    src_blp = SRC_IMP / "Hero_Executus.blp"
    src_mdx = SRC_IMP / "war3mapImported" / "Hero_Executus.mdx"
    dst_blp = IMP_DIR / "Hero_Executus_Fixed.blp"
    dst_mdx = IMP_DIR / "Hero_Executus_Fixed.mdx"
    IMP_DIR.mkdir(parents=True, exist_ok=True)

    if src_blp.exists() and src_mdx.exists() and src_blp.stat().st_size > 1000:
        rgba = read_blp(src_blp)  # float32 [0..1] RGBA
        write_blp(dst_blp, rgba[..., :3], rgba[..., 3])
        # Verify round-trip palettised BLP is non-white and valid
        rt = read_blp(dst_blp)
        rt_mean = float(rt[..., :3].mean())
        assert 0.03 < rt_mean < 0.80, f"Hero_Executus_Fixed.blp mean out of range: {rt_mean:.3f}"

        # Patch TEXS chunk in MDX copy to point to war3mapImported\Hero_Executus_Fixed.blp
        mdx = bytearray(src_mdx.read_bytes())
        ti = mdx.find(b"TEXS")
        assert ti >= 0, "TEXS chunk missing in Hero_Executus.mdx"
        tsz = struct.unpack_from("<I", mdx, ti + 4)[0]
        new_tex = b"war3mapImported\\Hero_Executus_Fixed.blp"
        patched = False
        for k in range(tsz // 268):
            off = ti + 8 + k * 268
            fn = bytes(mdx[off + 4 : off + 264]).split(b"\x00")[0]
            if fn.lower() == b"hero_executus.blp":
                mdx[off + 4 : off + 264] = new_tex.ljust(260, b"\x00")
                patched = True
        assert patched, "Hero_Executus.blp entry not found in TEXS"
        dst_mdx.write_bytes(bytes(mdx))

        # Save a visual texture + info preview to /home/agent/outbox
        from PIL import Image
        OUTBOX_DOMO.parent.mkdir(parents=True, exist_ok=True)
        Image.fromarray(np.clip(rt[..., :3] * 255.0, 0, 255).astype(np.uint8), mode="RGB").save(OUTBOX_DOMO)

    # Point both UZz0 (Majordomo Executus) and UZa5 (Hakkar) to the fixed model
    for uid in ("UZz0", "UZa5"):
        p = UNIT_DIR / f"{uid}.json"
        if p.exists():
            set_mod(p, {"umdl": ("war3mapImported\\Hero_Executus_Fixed.mdl", TEXT)})


def buff_orcish_horde():
    # Keep exclusive Blademaster vs Kor'kron choice, buff both + core units (all 1 food)
    set_mod(UNIT_DIR / "o00G.json", {"uhpm": (1475, INT), "ua1b": (42, INT), "udef": (4, INT)})
    set_mod(UNIT_DIR / "n03F.json", {"uhpm": (1750, INT), "ua1b": (62, INT), "udef": (6, INT)})
    set_mod(UNIT_DIR / "ogru.json", {"uhpm": (950, INT), "udef": (4, INT)})
    set_mod(UNIT_DIR / "o00A.json", {"uhpm": (1175, INT), "ua1b": (28, INT), "udef": (3, INT)})
    set_mod(UNIT_DIR / "oshm.json", {"uhpm": (900, INT)})


def rework_tauren_tribes():
    # 1) Core Tauren unit buffs + Chieftain elite buff (all 1 food)
    set_mod(UNIT_DIR / "vP51.json", {"uhpm": (1750, INT), "ua1b": (60, INT), "udef": (6, INT)})
    set_mod(UNIT_DIR / "otau.json", {"uhpm": (1650, INT), "ua1b": (34, INT), "udef": (6, INT)})
    set_mod(UNIT_DIR / "okod.json", {"ugol": (35, INT), "uhpm": (1300, INT)})
    set_mod(UNIT_DIR / "owyv.json", {"uhpm": (1220, INT)})
    set_mod(UNIT_DIR / "h0CO.json", {"uhpm": (1350, INT), "ugol": (35, INT), "ufoo": (1, INT),
                                     "unsf": ("(Tauren Tribes)", TEXT),
                                     "ubpx": (2, INT), "ubpy": (0, INT), "uhot": ("E", TEXT)})

    # 2) Ragetotem Berserker (oZtb) 4 abilities (Crit + Cleave + Active Enrage + Orb of Corruption Anti-Armor)
    # AZtb: Critical Strike (ACct, 20% for 2.0x damage)
    write_new(ABIL_DIR, "AZtb", "ACct", [
        field("aher", 0), field("alev", 1), field("arac", "orc", TEXT),
        field("anam", "Ragetotem Strike", TEXT), field("ansf", "(Ragetotem Berserker)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNCriticalStrike.blp", TEXT),
        field("abpx", 0), field("abpy", 2),
        field("Ocr1", 20.0, UNREAL, 1, 1),
        field("Ocr2", 2.0, UNREAL, 1, 2),
        field("Ocr3", 0.0, UNREAL, 1, 3),
        field("atp1", "Ragetotem Strike", TEXT, 1),
        field("aub1", "Gives a 20% chance to deal 2x normal damage on an attack.", TEXT, 1),
    ])

    # AZtc: Cleaving Attack (ACce, 35% melee splash in 225 AoE)
    write_new(ABIL_DIR, "AZtc", "ACce", [
        field("aher", 0), field("alev", 1), field("arac", "orc", TEXT),
        field("anam", "Totem Cleave", TEXT), field("ansf", "(Ragetotem Berserker)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNCleavingAttack.blp", TEXT),
        field("abpx", 1), field("abpy", 2),
        field("Nca1", 0.35, UNREAL, 1, 1),
        field("aare", 225.0, UNREAL, 1),
        field("atar", "ground,enemy,neutral", TEXT, 1),
        field("atp1", "Totem Cleave", TEXT, 1),
        field("aub1", "Massive sweeps splash 35% of attack damage onto nearby enemy ground units within 225 range.", TEXT, 1),
    ])

    # AZtd: Ragetotem Bloodlust / Enrage (Absk active Berserk self-buff: +45% AS, +20% MS, 0% extra dmg taken, 12 s, 25 s CD)
    write_new(ABIL_DIR, "AZtd", "Absk", [
        field("aher", 0), field("alev", 1), field("arac", "orc", TEXT), field("areq", "", TEXT),
        field("anam", "Ragetotem Enrage", TEXT), field("ansf", "(Ragetotem Berserker)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNBloodLust.blp", TEXT),
        field("abpx", 2), field("abpy", 2), field("ahky", "E", TEXT),
        field("Bsk1", 0.20, UNREAL, 1, 1),
        field("Bsk2", 0.45, UNREAL, 1, 2),
        field("Bsk3", 0.0, UNREAL, 1, 3),
        field("adur", 12.0, UNREAL, 1), field("ahdu", 12.0, UNREAL, 1),
        field("acdn", 25.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Ragetotem Enrage [|cffffcc00E|r]", TEXT, 1),
        field("aub1", "Enters a bloodlust frenzy, gaining 45% attack speed and 20% movement speed for 12 seconds.", TEXT, 1),
    ])

    # AZte: Sunder Armor (AIcb Orb of Corruption, aite=0, Idic=0, Iarp=5, 5 s duration, atar=ground -- stacks with Cleave & Crit!)
    write_new(ABIL_DIR, "AZte", "AIcb", [
        field("aher", 0), field("aite", 0), field("alev", 1), field("arac", "orc", TEXT),
        field("anam", "Sunder Armor", TEXT), field("ansf", "(Ragetotem Berserker)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNCorrosiveBreath.blp", TEXT),
        field("abpx", 3), field("abpy", 2),
        field("Idic", 0, INT, 1, 1),
        field("Iarp", 5, INT, 1, 2),
        field("adur", 5.0, UNREAL, 1), field("ahdu", 5.0, UNREAL, 1),
        field("atar", "ground,enemy,neutral", TEXT, 1),
        field("amat", "", TEXT), field("atat", "", TEXT), field("asat", "", TEXT),
        field("atp1", "Sunder Armor", TEXT, 1),
        field("aub1", "Brutal strikes shatter the primary target's armor by 5 for 5 seconds.", TEXT, 1),
    ])

    # 3) Ragetotem Berserker unit (oZtb, based on otau, reuses war3mapImported\bourrin.mdl!)
    write_new(UNIT_DIR, "oZtb", "otau", [
        field("unam", "Ragetotem Berserker", TEXT),
        field("unsf", "(Tauren Tribes-Elite)", TEXT),
        field("urac", "orc", TEXT),
        field("umdl", "war3mapImported\\bourrin.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNTauren.blp", TEXT),
        field("usca", 1.15, REAL), field("ussc", 1.7, REAL),
        field("uhpm", 1650), field("uhpr", 2.0, UNREAL),
        field("udef", 5), field("udty", "medium", TEXT),
        field("umvs", 280),
        field("ua1b", 54), field("ua1d", 2), field("ua1s", 6), field("ua1c", 1.55, UNREAL),
        field("ua1t", "normal", TEXT),
        field("ugol", 75), field("ulum", 0), field("ufoo", 1), field("ubld", 18),
        field("ubpx", 1), field("ubpy", 0), field("uhot", "W", TEXT),
        field("ureq", "othl,RT02,RT20", TEXT),
        field("upgr", "Rhme,Rhar,R00W", TEXT),
        field("uabi", "AZtb,AZtc,AZtd,AZte,ACrk,Aion", TEXT),
        field("utip", "Train Ragetotem Berserker [|cffffcc00W|r]", TEXT),
        field("utub", "Fierce elite warrior of the Ragetotem Tribe. Carries Ragetotem Strike (Critical Strike), Totem Cleave, active Ragetotem Enrage (Bloodlust), and Sunder Armor (-5 armor on hit).|n|n|cff99b4d1Can only train 6.|r", TEXT),
    ])

    # 4) Repurpose RT02 upgrade from Ogre Lords -> Ragetotem Berserkers
    rt02_p = UPG_DIR / "RT02.json"
    if rt02_p.exists():
        data = json.loads(rt02_p.read_text(encoding="utf-8-sig"))
        mods = data.setdefault("Modifications", [])
        def set_upg(fid, val, lvl=None):
            for m in mods:
                if m.get("Id") == fid and m.get("Level") == lvl:
                    m["Value"] = val
                    return
            mods.append(field(fid, val, TEXT, lvl))
        set_upg("gnam", "Ragetotem Berserkers", 1)
        set_upg("gtp1", "Research Ragetotem Berserkers [|cffffcc00W|r]", 1)
        set_upg("gub1", "Unlocks up to 6 Ragetotem Berserkers (Critical Strike, Cleaving Attack, active Enrage, Sunder Armor). Mutually exclusive with Tauren Chieftains.", 1)
        set_upg("gar1", "ReplaceableTextures\\CommandButtons\\BTNTauren.blp", 1)
        raw = rt02_p.read_bytes()
        rt02_p.write_text(json.dumps(data, indent=2, ensure_ascii=False), encoding="utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8")

    # 5) Swap vP52 -> oZtb on Tauren Hall trainers; move vP52 Ogre Lord to Ogre Mound (o006) without RT02 requirement
    for hall in ("otnt", "otwl", "othl", "o004", "o00J", "o06U"):
        p = UNIT_DIR / f"{hall}.json"
        if p.exists():
            d = json.loads(p.read_text(encoding="utf-8-sig"))
            for m in d.get("Modifications", []):
                if m.get("Id") == "utra" and "vP52" in str(m.get("Value", "")):
                    m["Value"] = str(m["Value"]).replace("vP52", "oZtb")
            raw = p.read_bytes()
            p.write_text(json.dumps(d, indent=2, ensure_ascii=False), encoding="utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8")

    # vP52 Ogre Lord -> Ogre Mound Stonemaul unit (non-elite, no RT02 needed)
    set_mod(UNIT_DIR / "vP52.json", {
        "ureq": ("othl,RT21,RT20", TEXT),
        "unsf": ("(Tauren Tribes)", TEXT),
        "ubpx": (3, INT), "ubpy": (0, INT),
    })
    o006_p = UNIT_DIR / "o006.json"
    if o006_p.exists():
        d = json.loads(o006_p.read_text(encoding="utf-8-sig"))
        for m in d.get("Modifications", []):
            if m.get("Id") == "utra" and "vP52" not in str(m.get("Value", "")):
                m["Value"] = str(m["Value"]) + ",vP52"
        raw = o006_p.read_bytes()
        o006_p.write_text(json.dumps(d, indent=2, ensure_ascii=False), encoding="utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8")

    # Add h0CO Mammoth Wrangler to Wyvern Roost (otbe) & fix Frostwolf metadata
    set_mod(UNIT_DIR / "h0CO.json", {
        "upgr": ("Rhme,Rhar,R00W", TEXT),
        "utub": ("Tauren-trained frost mammoth rider tamed by Rexxar in Winterspring. Carries Crippling Shout and War Cadence.", TEXT),
    })
    r0aa_p = UPG_DIR / "R0AA.json"
    if r0aa_p.exists():
        d = json.loads(r0aa_p.read_text(encoding="utf-8-sig"))
        for m in d.get("Modifications", []):
            if m.get("Id") == "gnam":
                m["Value"] = "Quest Completed: Tame the Mammoths"
        raw = r0aa_p.read_bytes()
        r0aa_p.write_text(json.dumps(d, indent=2, ensure_ascii=False), encoding="utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8")

    otbe_p = UNIT_DIR / "otbe.json"
    if otbe_p.exists():
        d = json.loads(otbe_p.read_text(encoding="utf-8-sig"))
        for m in d.get("Modifications", []):
            if m.get("Id") == "utra" and "h0CO" not in str(m.get("Value", "")):
                m["Value"] = str(m["Value"]) + ",h0CO"
        raw = otbe_p.read_bytes()
        otbe_p.write_text(json.dumps(d, indent=2, ensure_ascii=False), encoding="utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8")


def fix_legion_teleporters():
    """0.89.5: Instant (Ncl2=0) Legion portal Channel buttons need pure no-target Ncl6 orders (LESSONS.md Rule 2)."""
    for aid, order in (("A0UB", "battleroar"), ("A0UC", "howlofterror")):
        p = ABIL_DIR / f"{aid}.json"
        if not p.exists():
            continue
        d = json.loads(p.read_text(encoding="utf-8-sig"))
        mods = d.setdefault("Modifications", [])
        has_ncl2 = False
        for m in mods:
            if m.get("Id") == "Ncl6":
                m["Value"] = order
            elif m.get("Id") == "Ncl2":
                m["Value"] = 0
                has_ncl2 = True
        if not has_ncl2:
            mods.append(field("Ncl2", 0, INT, 1, 2))
        raw = p.read_bytes()
        p.write_text(json.dumps(d, indent=2, ensure_ascii=False), encoding="utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8")


def add_aq_tunnel_workforce():
    """0.89.5: 3-level 1000g research RZ72 on Ahn'Qiraj halls: deploys extra digging brood (-5 min each -> 35 min fastest)."""
    mods = [
        field("glvl", 3), field("gglb", 1000), field("gglm", 0), field("glmb", 0), field("glmm", 0),
        field("gtib", 15), field("gtim", 0), field("gbpx", 2), field("gbpy", 2),
        field("grac", "creeps", TEXT),
        field("gnsf", "(Ahn'Qiraj)", TEXT),
    ]
    for lvl in range(1, 4):
        mods += [
            field("gnam", f"Deploy Excavation Brood ({lvl}/3)", TEXT, lvl),
            field("gtp1", f"Deploy Excavation Brood [|cffffcc00{lvl}/3|r]", TEXT, lvl),
            field("gub1", "Commits an extra swarm of Qiraji diggers to the Sundered Tunnels debris wall, cutting 5 minutes off the breach timer (50 min base, down to 35 min with all 3 broods).", TEXT, lvl),
            field("gar1", "ReplaceableTextures\\CommandButtons\\BTNCarrionScarabs.blp", TEXT, lvl),
            field("ghk1", "D", TEXT, lvl),
        ]
    write_new(UPG_DIR, "RZ72", "Roch", mods)

    for hall in ("u020", "u021", "u022", "n05A"):
        p = UNIT_DIR / f"{hall}.json"
        if not p.exists():
            continue
        d = json.loads(p.read_text(encoding="utf-8-sig"))
        for m in d.get("Modifications", []):
            if m.get("Id") == "ures" and "RZ72" not in str(m.get("Value", "")):
                m["Value"] = str(m["Value"]) + ",RZ72"
        raw = p.read_bytes()
        p.write_text(json.dumps(d, indent=2, ensure_ascii=False), encoding="utf-8-sig" if raw.startswith(b"\xef\xbb\xbf") else "utf-8")


if __name__ == "__main__":
    fix_majordomo_asset()
    buff_orcish_horde()
    rework_tauren_tribes()
    fix_legion_teleporters()
    add_aq_tunnel_workforce()
    print("content_0895: fixed Majordomo/Hakkar model, buffed Orcs, reworked Tauren, fixed Legion portals & added AQ RZ72 workforce")
