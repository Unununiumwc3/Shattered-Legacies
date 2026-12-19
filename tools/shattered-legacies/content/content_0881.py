"""0.88.1: Playtest polish & rework objects:
  - Uldum Titan Constructs 2x stronger dedicated copies (nZu9, nZua) -> Units/Uldum_TitanGuards.json
  - Hive'Regal & Hive'Zora brood queens (nZub, nZuc) + Wailing Caverns Orc vanguard (nZud, nZue)
  - Troll Loa Pacts: Hourglass Spellbook (AZpx) + 8 Channel sub-abilities (AZp0..AZp7), ring-free custom buffs
    (BZp0..BZp7), row-2 (1,1) unit passives (AZdq..AZdz), fixing Pact of the Sandfury (ACav + BZp5)
  - Troll Elite Choice fix: Direhorn (eZx0) ureq -> oZx2, tooltip "Can only train 6."
  - Forsaken Val'kyr gate: uZfb ureq -> RZf0,hZf2 ("Can only train 6."), uZf8 ureq -> RZf0
  - Satyrnaar worker/rebuilding fixes: oZs0 adds nZa1 to utra, eZa5 clears broken ureq, eZa3 urac -> nightelf
  - Preplaced WL unit edits ([SL] in WARCRAFT_LEGACIES_UPSTREAM.md):
      * Units/-3072_22016.json CN 1600 (-3360, 22112): ubon -> uzg1 (Scourge Spirit Tower)
      * Units/-10240_2048.json CN 2307 (-10560, 2240, n08U Southern Ashenvale): OwnerId 27 -> 24 (attackable at start)

Usage (repo root):
  python3 tools/shattered-legacies/content/content_0881.py
"""
import json
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import MAP, ROOT, dumps, rewrite, set_mod, write_new  # noqa: E402

BTN = "ReplaceableTextures\\CommandButtons\\"
OUT_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Objects0881.g.cs")


def be(code):
    return struct.unpack(">I", code.encode("latin1"))[0]


def le(code):
    return struct.unpack("<I", code.encode("latin1"))[0]


def s(fid, val, lv=None, ptr=None):
    m = {"Id": fid, "Type": 3, "Value": val}
    if lv is not None:
        m["Level"] = lv
    if ptr is not None:
        m["Pointer"] = ptr
    return m


def n(fid, val, lv=None, ptr=None):
    m = {"Id": fid, "Value": val}
    if lv is not None:
        m["Level"] = lv
    if ptr is not None:
        m["Pointer"] = ptr
    return m


def f1(fid, val, lv=None, ptr=None):
    m = {"Id": fid, "Type": 1, "Value": val}
    if lv is not None:
        m["Level"] = lv
    if ptr is not None:
        m["Pointer"] = ptr
    return m


def f2(fid, val, lv=None, ptr=None):
    m = {"Id": fid, "Type": 2, "Value": val}
    if lv is not None:
        m["Level"] = lv
    if ptr is not None:
        m["Pointer"] = ptr
    return m


def rewrite_json_file(path, fn):
    raw = open(path, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    data = json.loads(text)
    if fn(data):
        out = json.dumps(data, indent=2, ensure_ascii=False) + ("\n" if text.endswith("\n") else "")
        with open(path, "w", encoding="utf-8-sig" if bom else "utf-8", newline="\n") as f:
            f.write(out)


# ------------------------------------------------------------------ 1. Uldum Titan Constructs (2x stronger)
def build_uldum_titans():
    write_new("UnitData", "nZu9", "nsgg", [
        s("unam", "Titan Colossus"),
        s("unsf", "(Uldum Guard)"),
        f1("usca", 2.6),
        f1("ussc", 2.5),
        n("uhpm", 5000),
        f2("uhpr", 1.5),
        n("udef", 10),
        n("ua1b", 105),
        n("ua1d", 3),
        n("ua1s", 8),
        n("ufoo", 0),
        n("ulum", 0),
        n("ulur", 0),
        n("ulev", 10),
        s("uabi", "ACmi,ACtc"),
        s("urac", "creeps"),
        s("utip", "Titan Colossus"),
        s("utub", "An ancient titan sentinel guarding the airways of Uldum. Immune to spells."),
    ], "泰坦巨像")

    write_new("UnitData", "nZua", "narg", [
        s("unam", "Uldum Battle Golem"),
        s("unsf", "(Uldum Guard)"),
        f1("usca", 1.2),
        n("uhpm", 1400),
        f2("uhpr", 0.5),
        n("udef", 6),
        n("ua1b", 44),
        n("ua1d", 2),
        n("ua1s", 4),
        n("ufoo", 0),
        n("ulum", 0),
        n("ulur", 0),
        n("ulev", 6),
        s("uabi", "ACmi"),
        s("urac", "creeps"),
        s("utip", "Uldum Battle Golem"),
        s("utub", "A heavy titan battle golem defending the approaches to Skywall. Immune to spells."),
    ], "奥丹姆战斗傀儡")

    # Swap only the 8 guards in Units/Uldum_TitanGuards.json (leaves Ahn'Qiraj nsgg/narg untouched)
    nsgg_le, narg_le = le("nsgg"), le("narg")
    nzu9_le, nzua_le = le("nZu9"), le("nZua")

    def swap_guards(units):
        changed = False
        for u in units:
            if u.get("TypeId") == nsgg_le:
                u["TypeId"] = nzu9_le
                u["SkinId"] = nzu9_le
                changed = True
            elif u.get("TypeId") == narg_le:
                u["TypeId"] = nzua_le
                u["SkinId"] = nzua_le
                changed = True
        return changed

    rewrite_json_file(os.path.join(MAP, "Units", "Uldum_TitanGuards.json"), swap_guards)


# ------------------------------------------------------------------ 2. Hive'Regal/Hive'Zora + Wailing Caverns vanguard
def build_creeps():
    write_new("UnitData", "nZub", "nano", [
        s("unam", "Regal Broodmother"),
        s("unsf", "(Hive'Regal)"),
        s("umdl", "war3mapImported\\LordKri.mdl"),
        s("uico", BTN + "BTNSilithidColossus.blp"),
        f1("usca", 1.25),
        f1("ussc", 1.8),
        n("uhpm", 2200),
        f2("uhpr", 1.5),
        n("udef", 6),
        n("ua1b", 48),
        n("ua1d", 2),
        n("ua1s", 6),
        n("ulev", 8),
        n("ufoo", 0),
        s("uabi", "ACen,ACtc"),
        s("urac", "creeps"),
        s("utip", "Regal Broodmother"),
        s("utub", "Colossal Silithid matriarch guarding the brood chambers of Hive'Regal."),
    ], "雷戈虫巢母虫")

    write_new("UnitData", "nZuc", "nano", [
        s("unam", "Zora Hive Queen"),
        s("unsf", "(Hive'Zora)"),
        s("umdl", "war3mapImported\\SilithidWasp.mdl"),
        s("uico", BTN + "BTNDuneCrawler.blp"),
        f1("usca", 1.35),
        f1("ussc", 1.8),
        n("uhpm", 2000),
        f2("uhpr", 1.5),
        n("udef", 5),
        n("ua1b", 45),
        n("ua1d", 2),
        n("ua1s", 6),
        n("ua1r", 450),
        f2("uacq", 650.0),
        s("ua1w", "missile"),
        s("ua1m", "Abilities\\Weapons\\ChimaeraAcidMissile\\ChimaeraAcidMissile.mdl"),
        n("ua1z", 1100),
        s("ua1g", "ground,structure,debris,air,item,ward"),
        n("ulev", 8),
        n("ufoo", 0),
        s("uabi", "ACen,ACvs"),
        s("urac", "creeps"),
        s("utip", "Zora Hive Queen"),
        s("utub", "Venom-spitting Silithid hive queen commanding the swarms of Hive'Zora."),
    ], "佐拉虫巢女王")

    write_new("UnitData", "nZud", "edot", [
        s("unam", "Druid of the Fang"),
        s("unsf", "(Wailing Caverns)"),
        s("umdl", "units\\nightelf\\DruidoftheTalon\\DruidoftheTalon"),
        s("uico", BTN + "BTNDruidOfTheTalon.blp"),
        n("uclr", 140),
        n("uclg", 235),
        n("uclb", 130),
        f1("usca", 1.05),
        n("uhpm", 650),
        n("udef", 2),
        n("ua1b", 22),
        n("ulev", 4),
        n("ufoo", 0),
        s("uabi", "ACfa,Aenr"),
        s("urac", "creeps"),
        s("utip", "Druid of the Fang"),
        s("utub", "Corrupted disciple of Naralex spreading Deviate blight from the Wailing Caverns."),
    ], "尖牙德鲁伊")

    write_new("UnitData", "nZue", "nwgs", [
        s("unam", "Deviate Viper"),
        s("unsf", "(Wailing Caverns)"),
        s("umdl", "war3mapImported\\Unit_HydraOneHead.mdl"),
        s("uico", BTN + "BTNSeaSerpent.blp"),
        n("uclr", 130),
        n("uclg", 245),
        n("uclb", 150),
        f1("usca", 0.85),
        n("uhpm", 520),
        n("udef", 2),
        n("ua1b", 18),
        n("ulev", 3),
        n("ufoo", 0),
        s("umvt", "foot"),
        s("uabi", "ACvs"),
        s("urac", "creeps"),
        s("utip", "Deviate Viper"),
        s("utub", "Mutated cavern serpent warped by the Emerald Nightmare inside Wailing Caverns."),
    ], "变异毒蛇")


# ------------------------------------------------------------------ 3. Troll Loa Pacts: Buffs, Row-2 Passives, Hourglass Spellbook
def build_loa_pacts():
    # Custom ring-free status buffs (ftat = "" -> zero aura ring, named status icon)
    buffs = [
        ("BZp0", "BOae", "Pact of Gonk", "BTNRaider.blp", "Blessed by Gonk: +8% movement speed and +5% attack speed."),
        ("BZp1", "BUau", "Pact of the Bear", "BTNBearForm.blp", "Blessed by the Bear Loa: +2 hit points per second regeneration."),
        ("BZp2", "Bakb", "Pact of the Eagle", "BTNWindSerpent.blp", "Blessed by the Eagle Loa: +10% attack speed."),
        ("BZp3", "BEar", "Pact of Bwonsamdi", "BTNSpiritWalker.blp", "Blessed by Bwonsamdi: 30% chance to rise as a fleeting spirit on death."),
        ("BZp4", "Bspo", "Pact of the Drakkari", "BTNFrost.blp", "Chilled by Drakkari frost: movement and attack speed slowed by 10%."),
        ("BZp5", "BHad", "Pact of the Sandfury", "BTNSteelArmor.blp", "Blessed by the Sandfury Loa: +2 bonus armor."),
        ("BZp6", "BUav", "Pact of Hakkar", "BTNVampiricAura.blp", "Blessed by Hakkar: 8% melee lifesteal."),
        ("BZp7", "Bssd", "Pact of the Drakkari", "BTNFrost.blp", "Chilled by Drakkari frost: movement and attack speed slowed by 10%."),
    ]
    for bid, base, name, icon, desc in buffs:
        write_new("BuffData", bid, base, [
            s("fnam", name),
            s("ftip", name),
            s("fube", desc),
            s("fart", BTN + icon),
            s("ftat", ""),
            s("fsat", ""),
        ])

    def loa_unit_abil(oid, base, name, icon, ubs, extra):
        # Row 2 between Patrol (0,1) and Hero Abilities (3,1): abpx=1, abpy=1 (2nd pact auto-shifts to (2,1))
        mods = [
            n("aher", 0),
            n("alev", 1),
            s("anam", name),
            s("ansf", "(Loa Pact)"),
            s("aart", BTN + icon),
            n("abpx", 1),
            n("abpy", 1),
            s("atp1", name, lv=1),
            s("aub1", ubs, lv=1),
        ] + extra
        write_new("AbilityData", oid, base, mods)

    # 0. Gonk: ring-free SCae + BZp0 status buff
    loa_unit_abil("AZdq", "SCae", "Pact of Gonk", "BTNRaider.blp",
                  "Loa of Shapes: increases movement speed by 8% and attack speed by 5%.",
                  [f2("Oae1", 0.08, lv=1, ptr=1), f2("Oae2", 0.05, lv=1, ptr=2),
                   f2("aare", 1.0, lv=1), s("atar", "self", lv=1), s("atat", ""), s("abuf", "BZp0", lv=1)])

    # 1. Bear: ring-free AUau (+2 HP/s regen, 0% MS) + BZp1 status buff
    loa_unit_abil("AZdr", "AUau", "Pact of the Bear", "BTNBearForm.blp",
                  "Amani Bear Loa: regenerates 2 additional hit points per second.",
                  [f2("Uau1", 0.0, lv=1, ptr=1), f2("Uau2", 2.0, lv=1, ptr=2), n("Uau3", 0, lv=1, ptr=3),
                   f2("aare", 1.0, lv=1), s("atar", "self", lv=1), s("atat", ""), s("abuf", "BZp1", lv=1)])

    # 2. Eagle: hidden AIsx (+10% AS) + visible ring-free Aakb (AZdx) showing BZp2 status buff & row-2 icon
    write_new("AbilityData", "AZds", "AIsx", [
        n("aher", 0), n("alev", 1), s("anam", "Pact of the Eagle (Speed)"), s("ansf", "(Loa Pact)"),
        f2("Isx1", 0.10, lv=1, ptr=1),
    ])
    loa_unit_abil("AZdx", "Aakb", "Pact of the Eagle", "BTNWindSerpent.blp",
                  "Amani Eagle Loa: increases attack speed by 10%.",
                  [f2("Akb1", 0.0, lv=1, ptr=1), f2("aare", 1.0, lv=1),
                   s("atar", "self", lv=1), s("atat", ""), s("abuf", "BZp2", lv=1)])

    # 3. Lynx: ACct (10% for 1.5x crit) at row 2 (1,1)
    loa_unit_abil("AZdt", "ACct", "Pact of the Lynx", "BTNTiger.blp",
                  "Amani Lynx Loa: grants a 10% chance on attack to deal 1.5x critical damage.",
                  [f2("Ocr1", 10.0, lv=1, ptr=1), f2("Ocr2", 1.5, lv=1, ptr=2), f2("Ocr3", 0.0, lv=1, ptr=3)])

    # 4. Drakkari: Aspo (10% frost slow) + custom BZp4,BZp7 frost slow buffs at row 2 (1,1)
    loa_unit_abil("AZdu", "Aspo", "Pact of the Drakkari", "BTNFrost.blp",
                  "Drakkari Frost Loa: attacks chill enemies for 3 seconds, slowing movement and attack speed by 10%.",
                  [f2("Spo1", 0.0, lv=1, ptr=1), f2("Spo2", 0.10, lv=1, ptr=2),
                   f2("Spo3", 0.10, lv=1, ptr=3), n("Spo4", 1, lv=1, ptr=4),
                   f2("adur", 3.0, lv=1), f2("ahdu", 2.0, lv=1), s("abuf", "BZp4,BZp7", lv=1)])

    # 5. Sandfury (FIXED!): ring-free ACav (+2 armor, distinct BZp5 buff -> stacks with Devotion & never collides with Vol'jin's A08D!)
    loa_unit_abil("AZdv", "ACav", "Pact of the Sandfury", "BTNSteelArmor.blp",
                  "Sandfury Earth Loa: grants 2 bonus armor.",
                  [f2("Had1", 2.0, lv=1, ptr=1), n("Had2", 0, lv=1, ptr=2),
                   f2("aare", 1.0, lv=1), s("atar", "self", lv=1), s("atat", ""), s("abuf", "BZp5", lv=1)])

    # 6. Hakkar: ring-free ACvp (8% melee lifesteal, distinct BZp6 buff -> visible on status & row 2!)
    loa_unit_abil("AZdw", "ACvp", "Pact of Hakkar", "BTNVampiricAura.blp",
                  "Gurubashi Blood Loa: restores 8% of melee attack damage as hit points.",
                  [f2("Uav1", 0.08, lv=1, ptr=1), f2("aare", 1.0, lv=1),
                   s("atar", "self", lv=1), s("atat", ""), s("abuf", "BZp6", lv=1)])

    # 7. Bwonsamdi: ring-free AEar (0% ranged bonus) + BZp3 status buff & row-2 (1,1) icon
    loa_unit_abil("AZdz", "AEar", "Pact of Bwonsamdi", "BTNSpiritWalker.blp",
                  "Zandalari Loa of Graves: slain non-hero troll units have a 30% chance to rise as a Bwonsamdi Spirit for 8 seconds.",
                  [f2("Ear1", 0.0, lv=1, ptr=1), f2("aare", 1.0, lv=1),
                   s("atar", "self", lv=1), s("atat", ""), s("abuf", "BZp3", lv=1)])

    # Hourglass Spellbook (AZpx at slot (1, 2), 100% free across all factions!) + 8 instant ANcl sub-abilities (AZp0..AZp7)
    sub_specs = [
        ("AZp0", "Pact of Gonk", "BTNRaider.blp", 0, 0, "Q", "bloodlust",
         "Grants all troll units +8% movement speed and +5% attack speed. 5-minute shared switch cooldown."),
        ("AZp1", "Pact of the Bear", "BTNBearForm.blp", 1, 0, "W", "roar",
         "Grants all troll units +2 hit points per second regeneration. Unlocked by conquering Zul'Aman. 5-minute shared switch cooldown."),
        ("AZp2", "Pact of the Eagle", "BTNWindSerpent.blp", 2, 0, "E", "windwalk",
         "Grants all troll units +10% attack speed. Unlocked by conquering Zul'Aman. 5-minute shared switch cooldown."),
        ("AZp3", "Pact of the Lynx", "BTNTiger.blp", 3, 0, "R", "berserk",
         "Grants all troll units a 10% chance for 1.5x critical strikes. Unlocked by conquering Zul'Aman. 5-minute shared switch cooldown."),
        ("AZp4", "Pact of the Drakkari", "BTNFrost.blp", 0, 1, "A", "frostarmor",
         "Grants all troll units frost attacks that slow enemies by 10% for 3 seconds. Unlocked by conquering Zul'Drak. 5-minute shared switch cooldown."),
        ("AZp5", "Pact of the Sandfury", "BTNSteelArmor.blp", 1, 1, "S", "barkskin",
         "Grants all troll units +2 bonus armor. Unlocked by conquering Zul'Farrak. 5-minute shared switch cooldown."),
        ("AZp6", "Pact of Hakkar", "BTNVampiricAura.blp", 2, 1, "D", "frenzy",
         "Grants all troll melee units 8% lifesteal. Unlocked by conquering Zul'Gurub. 5-minute shared switch cooldown."),
        ("AZp7", "Pact of Bwonsamdi", "BTNSpiritWalker.blp", 3, 1, "F", "raisedead",
         "Slain non-hero troll units have a 30% chance to rise as a Bwonsamdi Spirit for 8 seconds. Unlocked by reaching Zandalar. 5-minute shared switch cooldown."),
    ]
    for aid, name, icon, bx, by, hk, order, desc in sub_specs:
        write_new("AbilityData", aid, "ANcl", [
            n("aher", 0),
            n("alev", 1),
            s("anam", name),
            s("ansf", "(Hourglass Loa Pact)"),
            s("aart", BTN + icon),
            n("abpx", bx),
            n("abpy", by),
            s("ahky", hk),
            s("arac", "orc"),
            n("amcs", 0, lv=1),
            f2("acdn", 300.0, lv=1),
            f2("aran", 99999.0, lv=1),
            f2("Ncl1", 0.0, lv=1, ptr=1),
            n("Ncl2", 0, lv=1, ptr=2),
            n("Ncl3", 1, lv=1, ptr=3),
            f2("Ncl4", 0.0, lv=1, ptr=4),
            n("Ncl5", 0, lv=1, ptr=5),
            s("Ncl6", order, lv=1, ptr=6),
            s("atp1", name, lv=1),
            s("aub1", desc, lv=1),
        ])

    write_new("AbilityData", "AZpx", "Aspb", [
        n("aher", 0),
        n("aite", 0),
        n("alev", 1),
        s("anam", "Loa Pacts"),
        s("ansf", "(Troll Hourglass)"),
        s("aart", BTN + "BTNShadowHunter.blp"),
        n("abpx", 1),
        n("abpy", 2),
        s("ahky", "X"),
        s("arac", "orc"),
        s("spb1", ",".join(x[0] for x in sub_specs), lv=1, ptr=1),
        n("spb2", 0, lv=1, ptr=2),
        n("spb3", 8, lv=1, ptr=3),
        n("spb4", 8, lv=1, ptr=4),
        s("spb5", "spellbook", lv=1, ptr=5),
        s("atp1", "Loa Pacts [|cffffcc00X|r]", lv=1),
        s("aub1", "Open the Loa Pacts menu to invoke blessings from conquered troll tribes (5-minute shared switch cooldown). Active pacts also appear in the Powers book.", lv=1),
    ])


# ------------------------------------------------------------------ 4. Unit data fixes (Direhorn, Val'kyr, Satyrnaar)
def build_unit_fixes():
    # Troll Elite Choice fix: Direhorn (eZx0) ureq -> oZx2 (Fortress, matching Boneseers oZxh), fix tooltip limit 8 -> 6
    def fix_direhorn(d):
        set_mod(d, "ureq", "oZx2", typ=3)
        for m in d["Modifications"]:
            if m["Id"] == "utub" and "Can only train 8." in str(m["Value"]):
                m["Value"] = str(m["Value"]).replace("Can only train 8.", "Can only train 6.")
    rewrite(os.path.join(MAP, "UnitData", "eZx0.json"), fix_direhorn)

    # Forsaken Val'kyr gate: must be free of Scourge (RZf0) + Haunted Castle (hZf2); Royal Sepulcrum (uZf8) requires RZf0
    def fix_valkyr(d):
        set_mod(d, "ureq", "RZf0,hZf2", typ=3)
        for m in d["Modifications"]:
            if m["Id"] == "utub" and "Can only train 2 (4) (9)." in str(m["Value"]):
                m["Value"] = str(m["Value"]).replace("Can only train 2 (4) (9).", "Can only train 6.")
    rewrite(os.path.join(MAP, "UnitData", "uZfb.json"), fix_valkyr)
    rewrite(os.path.join(MAP, "UnitData", "uZf8.json"), lambda d: set_mod(d, "ureq", "RZf0", typ=3))

    # Satyrnaar worker/rebuilding fixes: oZs0 trains nZa1, eZa5 clears broken edob req, eZa3 urac -> nightelf
    def fix_satyr_stronghold(d):
        for m in d["Modifications"]:
            if m["Id"] == "utra":
                parts = [x for x in str(m["Value"]).split(",") if x]
                if "nZa1" not in parts:
                    parts.append("nZa1")
                    m["Value"] = ",".join(parts)
                return
    rewrite(os.path.join(MAP, "UnitData", "oZs0.json"), fix_satyr_stronghold)
    rewrite(os.path.join(MAP, "UnitData", "eZa5.json"), lambda d: set_mod(d, "ureq", "", typ=3))
    rewrite(os.path.join(MAP, "UnitData", "eZa3.json"), lambda d: set_mod(d, "urac", "nightelf", typ=3))


# ------------------------------------------------------------------ 5. Preplaced WL unit edits ([SL] listed in WARCRAFT_LEGACIES_UPSTREAM.md)
def build_preplaced_fixes():
    # Scourge Boneyard at (-3360, 22112) CN 1600 -> uzg1 Spirit Tower
    ubon_le, uzg1_le = le("ubon"), le("uzg1")

    def replace_boneyard(units):
        for u in units:
            if u.get("CreationNumber") == 1600 and u.get("TypeId") == ubon_le:
                u["TypeId"] = uzg1_le
                u["SkinId"] = uzg1_le
                return True
        return False

    rewrite_json_file(os.path.join(MAP, "Units", "-3072_22016.json"), replace_boneyard)

    # Southern Ashenvale CP (n08U) CN 2307 at (-10560, 2240): OwnerId 27 (Passive/Invulnerable) -> 24 (Hostile/Attackable)
    n08u_le = le("n08U")

    def open_ashenvale_cp(units):
        for u in units:
            if u.get("CreationNumber") == 2307 and u.get("TypeId") == n08u_le and u.get("OwnerId") != 24:
                u["OwnerId"] = 24
                return True
        return False

    rewrite_json_file(os.path.join(MAP, "Units", "-10240_2048.json"), open_ashenvale_cp)


# ------------------------------------------------------------------ 6. Emit Objects0881.g.cs
def write_cs():
    consts = [
        ("TitanColossus", "nZu9", "Titan Colossus (Uldum guard)"),
        ("UldumBattleGolem", "nZua", "Uldum Battle Golem (Uldum guard)"),
        ("RegalBroodmother", "nZub", "Regal Broodmother (Hive'Regal)"),
        ("ZoraHiveQueen", "nZuc", "Zora Hive Queen (Hive'Zora)"),
        ("DruidOfTheFang", "nZud", "Druid of the Fang (Wailing Caverns vanguard)"),
        ("DeviateViper", "nZue", "Deviate Viper (Wailing Caverns)"),
        ("LoaPactBook", "AZpx", "Loa Pacts Spellbook (Troll Hourglass)"),
        ("LoaCastGonk", "AZp0", "Invoke Pact of Gonk"),
        ("LoaCastBear", "AZp1", "Invoke Pact of the Bear"),
        ("LoaCastEagle", "AZp2", "Invoke Pact of the Eagle"),
        ("LoaCastLynx", "AZp3", "Invoke Pact of the Lynx"),
        ("LoaCastDrakkari", "AZp4", "Invoke Pact of the Drakkari"),
        ("LoaCastSandfury", "AZp5", "Invoke Pact of the Sandfury"),
        ("LoaCastHakkar", "AZp6", "Invoke Pact of Hakkar"),
        ("LoaCastBwonsamdi", "AZp7", "Invoke Pact of Bwonsamdi"),
        ("LoaAbilEagleVisual", "AZdx", "Pact of the Eagle status buff & row-2 icon"),
        ("LoaAbilBwonsamdi", "AZdz", "Pact of Bwonsamdi row-2 icon"),
    ]
    lines = [
        "// <auto-generated>",
        "// Generated by tools/shattered-legacies/content/content_0881.py -- DO NOT EDIT, re-run the generator.",
        "// </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies",
        "{",
        "  internal static class Objects0881",
        "  {",
    ]
    for cname, fid, comment in consts:
        lines.append(f"    internal const int {cname} = {be(fid)}; // {fid} {comment}")
    lines += ["  }", "}", ""]
    with open(OUT_CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


def main():
    build_uldum_titans()
    build_creeps()
    build_loa_pacts()
    build_unit_fixes()
    build_preplaced_fixes()
    write_cs()
    print("content_0881: wrote Uldum titans, Hive/WC creeps, Loa Pact Spellbook & ring-free buffs, unit & preplaced fixes, Objects0881.g.cs")


if __name__ == "__main__":
    main()
