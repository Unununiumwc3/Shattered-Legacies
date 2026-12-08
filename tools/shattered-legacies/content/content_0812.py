"""The hand-made objects of 0.81.2 (agreed 2026-12-08). Run before timelines/gen_hourglass.py (it lists one of them).

Usage (repo root):  python3 tools/shattered-legacies/content/content_0812.py
Writes
  mapdata/WarcraftLegacies/{UnitData,UpgradeData}/<id>.json   the objects below
  mapdata/WarcraftLegacies/UnitData/oZw0..oZw2.json             the Twilight's Hammer's halls research the Ritual
  src/WarcraftLegacies.Source/ShatteredLegacies/Events/Objects0812.g.cs   the ids as constants

Ids: ?Zx? -- kept in content_0812_ids.json (a new name gets the next free id, never one an object file already has).
- Ritual of the Rift (the Twilight's Hammer, at their Great Hall / Stronghold / Fortress): opens the rift out of Deepholm;
  its condition "Lorthuna's Gate held" is granted by code (Timelines/Factions/TwilightHammer/DeepholmEvent.cs)
- Fell the Ashenvale Line (the Orcish Horde, at the Hourglass of Fate): cuts a gap into the forest line; its condition
  "Mannoroth is slain" is granted by code (ShatteredLegacies/Terrain/ForestLine.cs)
- the Spider Throne of Azjol-Nerub (the nerubians' seat, a building that trains nerubians for its owner; the Scourge
  win it in "War of the Spider", Ahn'Qiraj in "Reclaim Azjol-Nerub": ShatteredLegacies/Dungeons/AzjolNerub.cs)
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, real, merged, mods_of, load, write, MAP, BTN, SEQ, KIND_DIR, fourcc  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Events", "Objects0812.g.cs")
IDS = os.path.join(HERE, "content_0812_ids.json")
HALLS = ["oZw0", "oZw1", "oZw2"]
NERUBIANS = ["nnwa", "nnwl", "nnwr", "nnws"]


class Ids:
    def __init__(self):
        self.ids = json.load(open(IDS, encoding="utf-8")) if os.path.exists(IDS) else {}
        self.used = []

    def get(self, name, first, kind):
        if name not in self.ids:
            taken = {f[:4].lower() for d in KIND_DIR.values() for f in os.listdir(os.path.join(MAP, d))}
            taken |= {v.lower() for v in self.ids.values()}
            self.ids[name] = next(first + "Zx" + c for c in SEQ if (first + "Zx" + c).lower() not in taken)
        self.used.append((name, self.ids[name], kind))
        return self.ids[name]

    def save(self):
        with open(IDS, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(self.ids, indent=2, sort_keys=True) + "\n")


def add_research(unit, rid):
    d = load("unit", unit)
    ures = next((m["Value"] for m in d["Modifications"] if m["Id"] == "ures"), "")
    parts = [p for p in str(ures).split(",") if p]
    if rid not in parts:
        write("unit", unit, d["OldId"], merged(d["Modifications"], [s("ures", ",".join(parts + [rid]))]))


def main():
    ids = Ids()
    I = lambda name, first, kind: ids.get(name, first, kind)

    # ------------------------------------------------------------ the Ritual of the Rift (Twilight's Hammer)
    rift = I("RitualOfTheRift", "R", "upgrade")
    rift_cond = I("RitualOfTheRiftCondition", "R", "upgrade")
    write("upgrade", rift, "Roch", [
        n("gglb", 150), n("glmb", 100), n("gtib", 60), n("gbpx", 3), n("gbpy", 1), s("greq", rift_cond, 1),
        s("gar1", BTN + "BTNDarkRitual.blp", 1), s("gnsf", "(Twilight's Hammer)", 1),
        s("gnam", "Ritual of the Rift", 1), s("gtp1", "Ritual of the Rift", 1),
        s("gub1", "The cult's shamans tear the veil between Deepholm and the Twilight Highlands: the rift south of "
                  "the Twilight Citadel opens, for friend and foe alike -- and the ritual that reforges Deathwing "
                  "can begin.|n|n|cffffcc00Requires Lorthuna's Gate (the control point by Deepholm's exit).|r", 1)])
    write("upgrade", rift_cond, "Roch", [s("gnsf", "(condition)", 1), s("gnam", "Lorthuna's Gate held", 1)])
    for hall in HALLS:
        add_research(hall, rift)

    # ------------------------------------------------------------ Fell the Ashenvale Line (Orcish Horde)
    fell = I("FellTheAshenvaleLine", "R", "upgrade")
    fell_cond = I("FellTheAshenvaleLineCondition", "R", "upgrade")
    write("upgrade", fell, "Roch", [
        n("gglb", 0), n("glmb", 0), n("gtib", 30), n("gbpx", 3), n("gbpy", 1), s("greq", fell_cond, 1),
        s("gar1", BTN + "BTNHumanLumberUpgrade2.blp", 1), s("gnsf", "(Hourglass of Fate)", 1),
        s("gnam", "Fell the Ashenvale Line", 1), s("gtp1", "Fell the Ashenvale Line", 1),
        s("gub1", "Freed from the blood curse, the Warsong take their axes to the ancient trees: a gap opens in the "
                  "middle of the forest line south of Astranaar, wide enough for an army.|n|n"
                  "|cffffcc00Requires Mannoroth to be slain.|r", 1)])
    write("upgrade", fell_cond, "Roch", [s("gnsf", "(condition)", 1), s("gnam", "Mannoroth is slain", 1)])

    # ------------------------------------------------------------ the Spider Throne of Azjol-Nerub
    throne = I("SpiderThrone", "n", "unit")
    write("unit", throne, "usep", merged(mods_of("unit", "usep"), [
        s("unam", "Spider Throne of Azjol-Nerub"), s("unsf", "(Azjol-Nerub)"),
        s("umdl", "buildings\\other\\NerubianZiggurat\\NerubianZiggurat.mdl"), real("usca", 1.7),
        s("uico", BTN + "BTNNerubianQueen.blp"), s("upat", "PathTextures\\8x8SimpleSolid.tga"), n("uhpm", 4500),
        n("udef", 5), s("utra", ",".join(NERUBIANS)), s("ures", ""), s("ureq", ""), n("ugol", 0),
        n("ulum", 0), n("ubld", 1), n("ufma", 10), s("urac", "creeps"), n("upoi", 1),
        s("utub", "The seat of the Spider Kingdom. Trains nerubians for its master; provides 10 food.|n|n"
                  "|cffffcc00The Scourge win it in War of the Spider, Ahn'Qiraj in Reclaim Azjol-Nerub.|r")]))

    ids.save()
    lines = ["// <auto-generated> tools/shattered-legacies/content/content_0812.py -- the ids of 0.81.2's objects.",
             "// Do not edit. </auto-generated>",
             "namespace WarcraftLegacies.Source.ShatteredLegacies.Events",
             "{",
             "  internal static class Objects0812",
             "  {"]
    for name, oid, kind in ids.used:
        lines.append("    internal const int %s = %d; // %s (%s)" % (name, fourcc(oid), oid, kind))
    lines += ["", "    // the nerubians the Spider Throne trains (stock creeps) and their limits for its owner",
              "    internal static readonly int[] Nerubians = { %s };" % ", ".join(
                  "%d /* %s */" % (fourcc(c), c) for c in NERUBIANS),
              "    internal static readonly int[] NerubianLimits = { 12, 6, 4, 4 };", "  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print("content 0.81.2: " + ", ".join("%s %s" % (oid, name) for name, oid, _ in ids.used))
    return 0


if __name__ == "__main__":
    sys.exit(main())
