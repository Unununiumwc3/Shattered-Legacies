"""The hand-made objects of 0.81.3 (agreed 2026-12-10). Run before timelines/gen_hourglass.py (it lists one of them).

Usage (repo root):  python3 tools/shattered-legacies/content/content_0813.py
Writes mapdata/WarcraftLegacies/{UnitData,AbilityData,UpgradeData}/<id>.json and
src/WarcraftLegacies.Source/ShatteredLegacies/Events/Objects0813.g.cs (the ids as constants).
Ids: ?Zy? -- kept in content_0813_ids.json.

- the Aqir Waystones (invulnerable markers in the Nerubian Tunnels) and "Aqir Roads" (the speed they give Ahn'Qiraj's
  units in their section: +300 move speed, capped by the engine at 522)
- "Reunited Azj'Aqir" (Ahn'Qiraj's quest reward): +10% attack speed and +1 armour on every Ahn'Qiraj unit
- "Portal to Orgrimmar" (the Orcish Horde, at the Hourglass of Fate; its condition is granted by the quest "Reunite the
  Horde" -- hold Dragonmaw Port): opens the portal Dragonmaw Port <-> Orgrimmar
- changed: Deathwing (UZwx: no inventory, spell immune, no regeneration; the dormant nZw8 without the Nether Dragon's
  green tint), the Spider Throne (twice the size), Queen
  Nezar'Azret (a boss: 3000 hit points, Impale and Web besides her aura, Carrion Swarm and spiderlings)
- removed: 0.81.2's "Ritual of the Rift" research (RZx6, RZx7) -- the rift is a quest now
- the Furbolgs: the Timbermaw Wisp (gathers lumber, at most 3), Maul (every furbolg, by code), the Totem Lodge's
  researches (Thick Hide, Ursine Fury, Ancestral Vigor -- abilities given by code), the Claw of Ursoc's bonuses
  (Ursoc's Blessing, Deadwood Corruption, a tribal haste), Nafien's spreading Entangling Roots (and the dummy's copy),
  Ursoc and Ursol (Misha, bigger); the lodge goes into Timbermaw Hold (oZu1: no waygate, trains wisps, researches);
  the Shrine and the Ancestral Totem get a visible model
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, real, merged, mods_of, load, write, MAP, BTN, SEQ, KIND_DIR, fourcc  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Events", "Objects0813.g.cs")
IDS = os.path.join(HERE, "content_0813_ids.json")


class Ids:
    def __init__(self):
        self.ids = json.load(open(IDS, encoding="utf-8")) if os.path.exists(IDS) else {}
        self.used = []

    def get(self, name, first, kind):
        if name not in self.ids:
            taken = {f[:4].lower() for d in KIND_DIR.values() for f in os.listdir(os.path.join(MAP, d))}
            taken |= {v.lower() for v in self.ids.values()}
            self.ids[name] = next(first + "Zy" + c for c in SEQ if (first + "Zy" + c).lower() not in taken)
        self.used.append((name, self.ids[name], kind))
        return self.ids[name]

    def save(self):
        with open(IDS, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(self.ids, indent=2, sort_keys=True) + "\n")


def lvl(fid, value, typ=None):
    m = {"Level": 1, "Pointer": 1, "Id": fid}
    if typ is not None:
        m["Type"] = typ
    m["Value"] = value
    return m


def edit_unit(uid, mods):
    d = load("unit", uid)
    write("unit", uid, d["OldId"], merged(d["Modifications"], mods))


def drop_research(unit, rid):
    d = load("unit", unit)
    if not d:
        return
    out = []
    for m in d["Modifications"]:
        if m["Id"] == "ures":
            parts = [p for p in str(m["Value"]).split(",") if p and p != rid]
            m = dict(m, Value=",".join(parts))
        out.append(m)
    write("unit", unit, d["OldId"], out)


def main():
    ids = Ids()
    I = lambda name, first, kind: ids.get(name, first, kind)

    # ---------------------------------------------------------- the Nerubian Tunnels
    waystone = I("AqirWaystone", "n", "unit")
    write("unit", waystone, "hhou", [
        s("unam", "Aqir Waystone"), s("unsf", "(the Nerubian Tunnels)"),
        s("umdl", "war3mapImported\\Building_NyAlothaObeliskFix.mdl"), real("usca", 0.9),
        s("uico", BTN + "BTNNerubianQueen.blp"), s("upat", "PathTextures\\4x4SimpleSolid.tga"), s("uabi", "Avul"),
        n("ufma", 0), n("ugol", 0), n("ulum", 0), s("urac", "creeps"),
        s("utub", "An aqir road marker from before the Sundering. Once a unit of Ahn'Qiraj reaches it, Ahn'Qiraj's units "
                  "move at double speed in its part of the tunnels.")])
    roads = I("AqirRoads", "A", "ability")
    write("ability", roads, "AIms", [lvl("Imvb", 300), s("anam", "Aqir Roads"), s("ansf", "(Nerubian Tunnels)")])
    haste = I("ReunitedHaste", "A", "ability")
    write("ability", haste, "AIsx", [lvl("Isx1", 0.1, 2), s("anam", "Reunited Azj'Aqir (attack speed)"),
                                     s("ansf", "(Ahn'Qiraj)")])
    guard = I("ReunitedArmor", "A", "ability")
    write("ability", guard, "AId1", [lvl("Idef", 1), s("anam", "Reunited Azj'Aqir (armour)"), s("ansf", "(Ahn'Qiraj)")])

    # ---------------------------------------------------------- the Orgrimmar portal (Orcish Horde)
    portal = I("PortalToOrgrimmar", "R", "upgrade")
    portal_cond = I("PortalToOrgrimmarCondition", "R", "upgrade")
    write("upgrade", portal, "Roch", [
        n("gglb", 100), n("glmb", 0), n("gtib", 45), n("gbpx", 0), n("gbpy", 2), s("greq", portal_cond, 1),
        s("gar1", BTN + "BTNPortal.blp", 1), s("gnsf", "(Hourglass of Fate)", 1),
        s("gnam", "Portal to Orgrimmar", 1), s("gtp1", "Portal to Orgrimmar", 1),
        s("gub1", "The Dragonmaw are brothers again: the old portal at Dragonmaw Port opens onto Orgrimmar, both "
                  "ways.|n|n|cffffcc00Requires the quest Reunite the Horde (hold Dragonmaw Port).|r", 1)])
    write("upgrade", portal_cond, "Roch", [s("gnsf", "(condition)", 1), s("gnam", "Dragonmaw Port held", 1)])

    # ---------------------------------------------------------- the Furbolgs (Timbermaw Hold)
    wisp = I("TimbermawWisp", "n", "unit")
    write("unit", wisp, "ewsp", [
        s("unam", "Timbermaw Wisp"), s("unsf", "(Furbolg)"), s("uabi", "Awha"), s("ubui", ""), n("ugol", 60),
        n("ulum", 0), n("ufoo", 1), s("ureq", ""),
        s("utub", "A spirit of the forest that serves the furbolgs. Gathers lumber from the trees of Timbermaw Hold for "
                  "the Totem Lodge's researches. At most 3.")])
    maul = I("FurbolgMaul", "A", "ability")
    write("ability", maul, "ACbh", [lvl("Hbh1", 15.0, 2), r("Hbh2", 10.0, 1, 2), r("adur", 1.0, 1),
                                    r("ahdu", 1.0, 1), s("anam", "Maul"), s("ansf", "(Furbolg)"),
                                    s("atp1", "Maul", 1),
                                    s("aub1", "Gives a 15% chance to stun the target for 1 second and deal 10 bonus "
                                              "damage.", 1)])
    abil = {}
    for name, base, mods in [
            ("FurbolgThickHide", "AId1", [lvl("Idef", 2)]),
            ("FurbolgUrsineFury", "AIsx", [lvl("Isx1", 0.15, 2)]),
            ("FurbolgAncestralVigor", "AIlf", [lvl("Ilif", 150)]),
            ("ClawUrsocsBlessingArmor", "AId1", [lvl("Idef", 3)]),
            ("ClawUrsocsBlessingRegen", "Arel", [lvl("Ihpr", 3)]),
            ("ClawDeadwoodCorruption", "AItg", [lvl("Iatt", 8)]),
            ("ClawTribalHaste", "AIsx", [lvl("Isx1", 0.1, 2)])]:
        abil[name] = I(name, "A", "ability")
        write("ability", abil[name], base, mods + [s("anam", name), s("ansf", "(Furbolg)")])
    researches = []
    for k, (name, title, gold, lumber, x, icon, text) in enumerate([
            ("ThickHide", "Thick Hide", 50, 100, 0, "BTNThickFur.blp", "Every furbolg gains 2 armour."),
            ("UrsineFury", "Ursine Fury", 75, 150, 1, "BTNBerserkForTrolls.blp",
             "Every furbolg attacks 15% faster."),
            ("AncestralVigor", "Ancestral Vigor", 100, 200, 2, "BTNRegenerate.blp",
             "Every furbolg gains 150 hit points.")]):
        rid = I(name, "R", "upgrade")
        researches.append(rid)
        write("upgrade", rid, "Roch", [
            n("gglb", gold), n("glmb", lumber), n("gtib", 40), n("gbpx", x), n("gbpy", 2), s("greq", "", 1),
            s("gar1", BTN + icon, 1), s("gnsf", "(Totem Lodge of Ursoc)", 1), s("gnam", title, 1),
            s("gtp1", "Research " + title, 1),
            s("gub1", text + "|n|n|cffffcc00Paid in lumber -- the wisps gather it in Timbermaw Hold.|r", 1)])
    # the lodge moves INTO Timbermaw Hold: the tribes' tech building (wisps, researches); the cave is the way in now
    edit_unit("oZu1", [s("uabi", ""), s("utra", wisp), s("ures", ",".join(researches)), real("usca", 1.3),
                       s("utub", "The Totem Lodge of Ursoc, deep in Timbermaw Hold. Trains wisps (at most 3) that "
                                 "gather lumber, and researches the furbolgs' crafts with it. It cannot be destroyed.")])
    # the totems had no model (the doodad's file has variations: Totem0 .. Totem2)
    edit_unit("oZu2", [s("umdl", "buildings\\orc\\TaurenTotem\\TaurenTotem"), real("usca", 0.9)])
    edit_unit("oZu3", [s("umdl", "Doodads\\Barrens\\Props\\TaurenTotem\\TaurenTotem0"), real("usca", 0.7)])
    # Nafien's Entangling Roots: his own copy (the spread to 4 more enemies is code: NafienSpells) and the dummy's
    roots = I("NafienRoots", "A", "ability")
    write("ability", roots, "AEer", [s("anam", "Entangling Roots"), s("ansf", "(Nafien)"),
                                     s("aub1", "Roots the target and up to 4 random enemies near it, dealing damage "
                                               "over time.", 1),
                                     s("aub1", "Roots the target and up to 4 random enemies near it, dealing damage "
                                               "over time.", 2),
                                     s("aub1", "Roots the target and up to 4 random enemies near it, dealing damage "
                                               "over time.", 3)])
    roots_dummy = I("NafienRootsDummy", "A", "ability")
    write("ability", roots_dummy, "AEer", [s("anam", "Entangling Roots (spread)"), s("ansf", "(dummy)")]
          + [n("amcs", 0, k) for k in (1, 2, 3)] + [r("acdn", 0.0, k) for k in (1, 2, 3)]
          + [r("aran", 1500.0, k) for k in (1, 2, 3)])
    d = load("unit", "OZu0")
    hab = [a for a in str(next(m["Value"] for m in d["Modifications"] if m["Id"] == "uhab")).split(",") if a]
    hab = [roots if a == "AEer" else a for a in hab]
    edit_unit("OZu0", [s("uhab", ",".join(hab))])
    # Ursoc and Ursol, the bear gods (the quest "The Bear Gods Awaken"): Misha, much bigger
    for name, title, scale in (("Ursoc", "Ursoc", 2.1), ("Ursol", "Ursol", 1.9)):
        bear = I(name, "n", "unit")
        write("unit", bear, "ngz4", [
            s("unam", title), s("unsf", "(the Bear Gods)"), real("usca", scale), n("uhpm", 4500), n("ua1b", 85),
            n("udef", 6), n("ufoo", 0), n("ugol", 0), n("ulum", 0), s("ureq", ""), n("ulev", 10),
            s("utub", "One of the twin bear gods, woken by the furbolgs with the seeds of Vordrassil.")])

    # ---------------------------------------------------------- changed objects
    d = load("unit", "UZwx")
    abil = [a for a in str(next(m["Value"] for m in d["Modifications"] if m["Id"] == "uabi")).split(",")
            if a and a != "AInv"]
    for req_a in ("ACmi", "AZws", "AZwt"):
        if req_a not in abil:
            abil.append(req_a)
    edit_unit("UZwx", [s("uabi", ",".join(abil)), r("uhpr", 0.0), s("uhrt", "none")])
    # the dormant Deathwing looked green: its base (the Nether Dragon) tints its model 60 / 255 / 0
    edit_unit("nZw8", [n("uclr", 255), n("uclg", 255), n("uclb", 255)])
    edit_unit("nZx0", [real("usca", 3.4), s("upat", "PathTextures\\16x16SimpleSolid.tga")])
    edit_unit("n074", [n("uhpm", 3000), s("uabi", "A0J3,ACca,Assp,ACmp,ACwb,Aspa")])
    for hall in ("oZw0", "oZw1", "oZw2"):
        drop_research(hall, "RZx6")
    for old in ("RZx6", "RZx7"):
        p = os.path.join(MAP, "UpgradeData", old + ".json")
        if os.path.exists(p):
            os.remove(p)

    ids.save()
    lines = ["// <auto-generated> tools/shattered-legacies/content/content_0813.py -- the ids of 0.81.3's objects.",
             "// Do not edit. </auto-generated>",
             "namespace WarcraftLegacies.Source.ShatteredLegacies.Events",
             "{",
             "  internal static class Objects0813",
             "  {"]
    for name, oid, kind in ids.used:
        lines.append("    internal const int %s = %d; // %s (%s)" % (name, fourcc(oid), oid, kind))
    lines += ["  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print("content 0.81.3: " + ", ".join("%s %s" % (oid, name) for name, oid, _ in ids.used))
    return 0


if __name__ == "__main__":
    sys.exit(main())
