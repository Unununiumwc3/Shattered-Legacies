"""0.88.2: Bug-fix pass for map data & object definitions:
  1. Remove lumber harvesting & lumber/tree tooltips from non-lumber workers (oZxd, oZke, nZk1, oZmb, oZwe,
     uZf1, nZbe, nZa1, n0B5; Furbolg nZy3 Timbermaw Wisp keeps Awha intentionally).
  2. Fix missing Pact of the Lynx icon (BTNTiger.blp -> verified BTNProwl.blp) on AZdt, AZp3, RZbi.
  3. Fix Dinosaur Pen (oZx7) & Spirit Spire (oZx6) impossible tech requirements (R071/R070 greq o03Z -> oZx2,
     Rowd greq osld -> "" & move to (2,2) hotkey C, RZ05 greq obea -> "" & move to (1,2) hotkey X, Rovs greq obea -> "").
  4. Add Rhme,Rhar to all Troll bonus tribe units (oZxm..oZxt), tribe demi-heroes (oZxu..oZxx), Bwonsamdi Spirit
     (oZxy), Hex Doctor (oZxf), and Haruspex (oZxg).
  5. Troll regional bonus buildings + quest-completed tech gates + buildable Loa Shrine (oZa2):
     - Create RZbo..RZbr ("Quest Completed: The Amani / Drakkari / Sandfury / Gurubashi")
     - Gate oZxm..oZxx behind their city quest tech (ureq = RZbo..RZbr) so other factions see them locked
     - Add tribe units + demi-hero to the 4 big preplaced regional buildings (o00Q, o00N, o00K, o018)
     - Create buildable Loa Shrine (oZa2) training all 8 tribe units, add oZa2 to oZxd.ubui at free slot (3,1)
     - Add the 4 tribe demi-heroes (oZxu..oZxx) to Altar of Loa (oZx3) on row 2
  6. Satyrnaar damage/armor upgrades: add Rhme,Rhar to nZs0..nZs4, nZa2, nZq0 (+ Rhme to eZa5), move ures="Rhme,Rhar"
     from colliding eZa4 onto eZa0/eZa1/eZa2 (Corrupted Tree of Life/Ages/Eternity, shifting nZa1 to (1,0)),
     and place nZa2 at (2,1).
  7. Control Point Defenders (all 20 unit types) + all 10 exclusive CP Defender Multishot (Aroc) abilities:
     add "air" to ua1g / atar so CP towers can attack air units.
  8. Orc Peon (opeo) build menu cleanup: remove duplicate "obea" (fixing 12-entry overflow on 11-slot menu)
     and place Siege Workshop (o05G) at (3,1) to resolve its (1,1) collision with Spirit Lodge (osld).
  9. Troll Elite Choice tooltips: update oZxh & eZx0 utub to reflect cap 6 (10 with Elite Choice).
 10. Hourglass Orc researches (RZy6, RZx8): align bottom-to-top on row 2 ((1,2) and (2,2)).

Usage (repo root):
  python3 tools/shattered-legacies/content/content_0882.py
"""
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import MAP, ROOT, rewrite, set_mod, write_new  # noqa: E402

BTN = "ReplaceableTextures\\CommandButtons\\"
OUT_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Objects0882.g.cs")


def be(code):
    return struct.unpack(">I", code.encode("latin1"))[0]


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


def _csv_mod(d, fid, fn):
    mods = d["Modifications"]
    for m in mods:
        if m.get("Id") == fid:
            cur = [x.strip() for x in str(m.get("Value", "")).split(",") if x.strip()]
            m["Value"] = ",".join(fn(cur))
            return
    mods.append({"Id": fid, "Type": 3, "Value": ",".join(fn([]))})


def _add_csv(d, fid, items):
    def upd(cur):
        out = list(cur)
        for it in items:
            if it not in out:
                out.append(it)
        return out
    _csv_mod(d, fid, upd)


def _rem_csv(d, fid, drop):
    drop_set = set(drop)
    _csv_mod(d, fid, lambda cur: [x for x in cur if x not in drop_set])


# ------------------------------------------------------------------ 1. Strip lumber harvesting from workers
def fix_workers():
    workers = [
        ("oZxd", ["Arlm", "AZx1"],
         "Hard working, back breaking laborer.|n|cfff5962dAbilities:|r Repair|n|n|cffffcc00Attacks land units.|r"),
        ("oZke", ["Arlm", "AZk5"],
         "Hard working, back breaking laborer.|n|cfff5962dAbilities:|r Repair|n|n|cffffcc00Attacks land units.|r"),
        ("nZk1", ["Arlm", "AZka"],
         "Goblin Shredder heavy mechanical combat unit.|n|cfff5962dCan Learn:|r Cleaving Attack|n|n|cffffcc00Attacks land units.|r"),
        ("oZmb", ["Arlm", "AZm2"],
         "Servitor of the Dragonmaw Clan.|n|cfff5962dAbilities:|r Repair|n|n|cffffcc00Attacks land units.|r"),
        ("oZwe", ["Arlm", "AZw3"], None),
        ("uZf1", ["Arlm", "AZf0"],
         "Undead Worker.|n|cfff5962dAbilities:|r Unsummon Building, Restore, Sacrifice|n|n|cffffcc00Attacks land units.|r"),
        ("nZbe", ["Arlm", "AZb1"],
         "Basic Mur'gul worker unit. Can construct buildings and repair structures.|n|n|cffffcc00Attacks land units.|r"),
        ("nZa1", ["Awha"], None),
        ("n0B5", [],
         "Basic worker unit. Can build structures and repair.|n|n|cffffcc00Attacks land units.|r"),
    ]
    for uid, drop_ab, new_utub in workers:
        def fn(d, drop_ab=drop_ab, new_utub=new_utub):
            if drop_ab:
                _rem_csv(d, "uabi", drop_ab)
            for m in d["Modifications"]:
                if m.get("Id") == "ua1g" and "tree" in str(m.get("Value", "")):
                    parts = [p.strip() for p in str(m["Value"]).split(",") if p.strip() and p.strip() != "tree"]
                    m["Value"] = ",".join(parts)
            if new_utub is not None:
                set_mod(d, "utub", new_utub, 3)
        rewrite(os.path.join(MAP, "UnitData", f"{uid}.json"), fn)


# ------------------------------------------------------------------ 2. Pact of the Lynx missing icon
def fix_lynx_icon():
    icon = BTN + "BTNProwl.blp"
    for folder, fid, key in [
        ("AbilityData", "AZdt", "aart"),
        ("AbilityData", "AZp3", "aart"),
    ]:
        rewrite(os.path.join(MAP, folder, f"{fid}.json"), lambda d, key=key: set_mod(d, key, icon, 3))

    def fn_rzbi(d):
        set_mod(d, "gar1", icon, 3)
    rewrite(os.path.join(MAP, "UpgradeData", "RZbi.json"), fn_rzbi)


# ------------------------------------------------------------------ 3. Spirit Spire & Dinosaur Pen tech reqs
def fix_troll_tech_reqs():
    for up in ("R070", "R071"):
        rewrite(os.path.join(MAP, "UpgradeData", f"{up}.json"), lambda d: set_mod(d, "greq", "oZx2", 3, level=2))

    def fn_rowd(d):
        set_mod(d, "greq", "", 3, level=1)
        set_mod(d, "greq", "oZx2", 3, level=2)
        set_mod(d, "gbpx", 2)
        set_mod(d, "gbpy", 2)
        set_mod(d, "ghk1", "C", 3, level=1)
        set_mod(d, "ghk1", "C", 3, level=2)
    rewrite(os.path.join(MAP, "UpgradeData", "Rowd.json"), fn_rowd)

    def fn_rz05(d):
        set_mod(d, "greq", "", 3, level=1)
        set_mod(d, "gbpx", 1)
        set_mod(d, "gbpy", 2)
        set_mod(d, "ghk1", "X", 3, level=1)
    rewrite(os.path.join(MAP, "UpgradeData", "RZ05.json"), fn_rz05)

    rewrite(os.path.join(MAP, "UpgradeData", "Rovs.json"), lambda d: set_mod(d, "greq", "", 3, level=1))


# ------------------------------------------------------------------ 4 & 5. Troll bonus units, quest gates, regional buildings, Loa Shrine
def fix_troll_tribes():
    tribe_quests = [
        ("RZbo", "Quest Completed: The Amani", "BTNForestTrollShadowPriest"),
        ("RZbp", "Quest Completed: The Drakkari", "BTNIceTrollShadowPriest"),
        ("RZbq", "Quest Completed: The Sandfury", "BTNDarkTrollShadowPriest"),
        ("RZbr", "Quest Completed: The Gurubashi", "BTNForestTrollShadowPriest"),
    ]
    for qid, qname, qicon in tribe_quests:
        write_new("UpgradeData", qid, "Roch", [
            n("glvl", 1),
            s("gnam", qname, lv=1),
            s("gar1", BTN + qicon + ".blp", lv=1),
            s("gnsf", "(Trolls)", lv=1),
        ], qname)

    tribe_unit_specs = [
        ("oZxm", "RZbo", 0, 1, "A"),  # Amani Berserker
        ("oZxn", "RZbo", 1, 1, "S"),  # Amani Shadow Priest
        ("oZxo", "RZbp", 2, 1, "D"),  # Ice Troll Berserker
        ("oZxp", "RZbp", 0, 2, "Z"),  # Ice Troll Priest
        ("oZxq", "RZbq", 1, 2, "X"),  # Sandfury Axe Thrower
        ("oZxr", "RZbq", 2, 2, "C"),  # Sandfury Soul Eater
        ("oZxs", "RZbr", 2, 0, "E"),  # Gurubashi Berserker
        ("oZxt", "RZbr", 3, 0, "R"),  # Hakkari Blood Priest
        ("oZxu", "RZbo", 2, 2, "C"),  # Zul'jin (Amani demi-hero)
        ("oZxv", "RZbp", 3, 2, "V"),  # Drakuru (Drakkari demi-hero)
        ("oZxw", "RZbq", 0, 2, "Z"),  # Ukorz Sandscalp (Sandfury demi-hero)
        ("oZxx", "RZbr", 1, 2, "X"),  # Jin'do the Hexxer (Gurubashi demi-hero)
    ]
    for uid, qreq, bx, by, hot in tribe_unit_specs:
        def fn_u(d, qreq=qreq, bx=bx, by=by, hot=hot):
            _add_csv(d, "upgr", ["Rhme", "Rhar"])
            set_mod(d, "ureq", qreq, 3)
            set_mod(d, "ubpx", bx)
            set_mod(d, "ubpy", by)
            set_mod(d, "uhot", hot, 3)
        rewrite(os.path.join(MAP, "UnitData", f"{uid}.json"), fn_u)

    for uid in ("oZxy", "oZxf", "oZxg"):
        rewrite(os.path.join(MAP, "UnitData", f"{uid}.json"), lambda d: _add_csv(d, "upgr", ["Rhme", "Rhar"]))

    regional = [
        ("o00Q", ["oZxm", "oZxn", "oZxu"]),  # Shrine of Ula-Tek (Zul'Aman)
        ("o00N", ["oZxo", "oZxp", "oZxv"]),  # Gundrak (Zul'Drak)
        ("o00K", ["oZxq", "oZxr", "oZxw"]),  # Grand Pyramid of Zul'Farrak
        ("o018", ["oZxs", "oZxt", "oZxx"]),  # Shrine of Zul'Gurub
    ]
    for bid, units in regional:
        rewrite(os.path.join(MAP, "UnitData", f"{bid}.json"), lambda d, units=units: _add_csv(d, "utra", units))

    rewrite(os.path.join(MAP, "UnitData", "oZx3.json"),
            lambda d: _add_csv(d, "utra", ["oZxu", "oZxv", "oZxw", "oZxx"]))

    write_new("UnitData", "oZa2", "obea", [
        s("unam", "Loa Shrine"),
        s("unsf", "(Trolls Tribe Barracks)"),
        s("umdl", "war3mapImported\\ShrineRuinsV1_01.mdl"),
        s("uico", BTN + "BTNRuinsShrine.blp"),
        f1("usca", 0.9),
        f1("ussc", 3.2),
        n("uhpm", 1200),
        n("ugol", 18),
        n("ugor", 15),
        n("ulum", 0),
        n("ulur", 0),
        n("ubld", 30),
        f2("ucol", 0),
        s("upat", "PathTextures\\6x6SimpleSolid.tga"),
        s("upap", "unwalkable"),
        s("uubs", ""),
        s("uabi", ""),
        s("ureq", ""),
        s("ures", ""),
        s("utra", "oZxm,oZxn,oZxo,oZxp,oZxq,oZxr,oZxs,oZxt"),
        n("ubpx", 3),
        n("ubpy", 1),
        s("uhot", "F"),
        s("utip", "Build Loa Shrine"),
        s("utub", "Sacred tribal barracks that trains warriors of every troll tribe you have united (Amani, Drakkari, Sandfury, and Gurubashi)."),
    ], "洛阿神龛")

    rewrite(os.path.join(MAP, "UnitData", "oZxd.json"), lambda d: _add_csv(d, "ubui", ["oZa2"]))

    for uid in ("oZxh", "eZx0"):
        def fn_tip(d):
            for m in d["Modifications"]:
                if m.get("Id") == "utub" and isinstance(m.get("Value"), str):
                    v = m["Value"]
                    if "Can only train 6." in v and "10 with" not in v:
                        m["Value"] = v.replace("Can only train 6.", "Can train up to 6 (10 with Elite Choice).")
        rewrite(os.path.join(MAP, "UnitData", f"{uid}.json"), fn_tip)


# ------------------------------------------------------------------ 6. Satyrnaar damage/armor upgrades
def fix_satyrnaar_upgrades():
    for uid in ("nZs0", "nZs1", "nZs2", "nZs3", "nZs4", "nZa2", "nZq0"):
        rewrite(os.path.join(MAP, "UnitData", f"{uid}.json"), lambda d: _add_csv(d, "upgr", ["Rhme", "Rhar"]))

    rewrite(os.path.join(MAP, "UnitData", "eZa5.json"), lambda d: _add_csv(d, "upgr", ["Rhme"]))

    for bid in ("eZa0", "eZa1", "eZa2"):
        rewrite(os.path.join(MAP, "UnitData", f"{bid}.json"), lambda d: set_mod(d, "ures", "Rhme,Rhar", 3))

    def fn_nza1(d):
        set_mod(d, "ubpx", 1)
        set_mod(d, "ubpy", 0)
        set_mod(d, "uhot", "W", 3)
    rewrite(os.path.join(MAP, "UnitData", "nZa1.json"), fn_nza1)

    rewrite(os.path.join(MAP, "UnitData", "eZa4.json"), lambda d: set_mod(d, "ures", "", 3))

    def fn_nza2(d):
        set_mod(d, "ubpx", 2)
        set_mod(d, "ubpy", 1)
        set_mod(d, "uhot", "D", 3)
    rewrite(os.path.join(MAP, "UnitData", "nZa2.json"), fn_nza2)


# ------------------------------------------------------------------ 7. CP Defenders + Multishot attack air
def fix_cp_towers_air():
    cp_defenders = [
        "e01Y", "h03F", "h03W", "h05X", "h09O", "h09W", "h0AF", "h0AL", "n00N", "n0AA",
        "n0B6", "n0BB", "n0BC", "n0D6", "n0DV", "n0DW", "nECP", "u008", "u01U", "u028",
    ]
    for uid in cp_defenders:
        rewrite(os.path.join(MAP, "UnitData", f"{uid}.json"), lambda d: _add_csv(d, "ua1g", ["air"]))

    multishots = ["A0S8", "A0ZK", "A0ZL", "A0ZM", "A0ZO", "A0ZQ", "A0ZS", "A0ZT", "A0ZV", "A0ZX"]
    for aid in multishots:
        def fn_ms(d):
            for m in d["Modifications"]:
                if m.get("Id") == "atar":
                    parts = [p.strip() for p in str(m.get("Value", "")).split(",") if p.strip()]
                    if "air" not in parts:
                        parts.append("air")
                        m["Value"] = ",".join(parts)
        rewrite(os.path.join(MAP, "AbilityData", f"{aid}.json"), fn_ms)


# ------------------------------------------------------------------ 8. Orc Peon duplicate obea + o05G collision
def fix_orc_build_menu():
    def fn_opeo(d):
        for m in d["Modifications"]:
            if m.get("Id") == "ubui":
                seen = []
                for item in str(m.get("Value", "")).split(","):
                    it = item.strip()
                    if it and it not in seen:
                        seen.append(it)
                m["Value"] = ",".join(seen)
    rewrite(os.path.join(MAP, "UnitData", "opeo.json"), fn_opeo)

    def fn_o05g(d):
        set_mod(d, "ubpx", 3)
        set_mod(d, "ubpy", 1)
    rewrite(os.path.join(MAP, "UnitData", "o05G.json"), fn_o05g)


# ------------------------------------------------------------------ 10. Hourglass Orc researches bottom-to-top
def fix_orc_hourglass_buttons():
    # RZd9 Bilgewater at (0,2), RZy6 Portal to Orgrimmar at (1,2), RZx8 Fell the Ashenvale Line at (2,2)
    def fn_rzy6(d):
        set_mod(d, "gbpx", 1)
        set_mod(d, "gbpy", 2)
    rewrite(os.path.join(MAP, "UpgradeData", "RZy6.json"), fn_rzy6)

    def fn_rzx8(d):
        set_mod(d, "gbpx", 2)
        set_mod(d, "gbpy", 2)
    rewrite(os.path.join(MAP, "UpgradeData", "RZx8.json"), fn_rzx8)


# ------------------------------------------------------------------ C# constants
def write_cs():
    entries = [
        ("LoaShrine", "oZa2", "Loa Shrine (Trolls buildable tribe barracks)"),
        ("QuestAmani", "RZbo", "Quest Completed: The Amani"),
        ("QuestDrakkari", "RZbp", "Quest Completed: The Drakkari"),
        ("QuestSandfury", "RZbq", "Quest Completed: The Sandfury"),
        ("QuestGurubashi", "RZbr", "Quest Completed: The Gurubashi"),
    ]
    lines = [
        "// <auto-generated>",
        "// Generated by tools/shattered-legacies/content/content_0882.py -- DO NOT EDIT, re-run the generator.",
        "// </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies",
        "{",
        "  internal static class Objects0882",
        "  {",
    ]
    for name, code, comment in entries:
        lines.append(f"    internal const int {name} = {be(code)}; // {code} {comment}")
    lines += ["  }", "}", ""]
    with open(OUT_CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


def main():
    fix_workers()
    fix_lynx_icon()
    fix_troll_tech_reqs()
    fix_troll_tribes()
    fix_satyrnaar_upgrades()
    fix_cp_towers_air()
    fix_orc_build_menu()
    fix_orc_hourglass_buttons()
    write_cs()
    print("content_0882.py: done (wrote Objects0882.g.cs and updated map data)")


if __name__ == "__main__":
    main()
