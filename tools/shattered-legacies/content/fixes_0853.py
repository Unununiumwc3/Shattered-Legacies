"""0.85.3 (maintainer's playtest notes, 2026-12-16): object data fixes and the Un'Goro fire creeps.

Usage (repo root):  python3 tools/shattered-legacies/content/fixes_0853.py

Idempotent: every step sets a field to its 0.85.3 value (run it again after re-running an importer that overwrites
these objects: import_24p.py, timelines_084.py, content_0814.py). Writes in the map's JSON style (\\u0027 etc.).

1. RZx0 ("Quest Completed: City of Gold", 24p R04W): renamed after the quest that uses it, "The Empire Reborn" --
   the start-up check (RuntimeIntegrityChecker) wants the research's name to contain the quest's title.
2. SNin (Inferno of Mal'Ganis, the Dreadlord of Theramore and Gargok): a hero ability ("aher" 1) -- without the flag
   its level requirement (10, then every 5) did not hold: the ultimate at level 1.
3. u01N (the Legion's Altar of Destruction): no Varimathras (UZa8) -- he is the Forsaken's (timelines_084.py too).
4. nZt0 (Defias Conjurer): Plunder + a pool of ten spells in the data (so the bot's spell tables know all of them);
   Timelines/Factions/Defias/ConjurerSpells.cs keeps two random ones per Conjurer.
5. The Un'Goro fire creeps -- magic immune elementals in three sizes on the imported fire elemental model (the Fire
   Wyrm's): nZh5 Ember Elemental (small), nZh6 Fire Elemental (medium, the stats of the crater's n05E), nZh7 Magma
   Elemental (large). The crater's creeps (inside the floor ellipse of terrain/layout_0851.py) become them: the
   boulders of the eruption (Terrain/UngoroCrater.cs) spare magic immune units, so the crater keeps its guards.
"""
import json
import math
import os
import re
import struct

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")

CONJURER_POOL = ["AZt6", "AZt7", "ACff", "ACbl", "ACif", "Anh1", "ACpu", "ACpy", "ACrj", "ACfn"]
FIRE_MODEL = "war3mapImported\\FireElemental.mdl"
FIRE_ICON = "ReplaceableTextures\\CommandButtons\\BTNFireDragonElemental.blp"
UNGORO = (-13760.0, -13580.0)
FLOOR_R = (1300.0 - 330.0 + 120.0, 1700.0 - 330.0 + 120.0)   # the crater floor (and the wall's inner foot)
# replaced creep -> new elemental
CREEP_MAP = {"efon": "nZh5", "nenc": "nZh5", "nepl": "nZh5", "njg1": "nZh5",
             "nthl": "nZh6", "n05E": "nZh6", "njga": "nZh7"}


def dumps(d):
    s = json.dumps(d, indent=2, ensure_ascii=True)
    s = re.sub(r"\\u([0-9a-f]{4})", lambda m: "\\u" + m.group(1).upper(), s)
    for ch, rep in (("'", "\\u0027"), ("<", "\\u003C"), (">", "\\u003E"), ("&", "\\u0026"), ("+", "\\u002B")):
        s = s.replace(ch, rep)
    return s


def rewrite(path, fn):
    raw = open(path, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    d = json.loads(text)
    fn(d)
    out = dumps(d) + ("\n" if text.endswith("\n") else "")
    if out != text:
        with open(path, "w", encoding="utf-8-sig" if bom else "utf-8", newline="\n") as f:
            f.write(out)
        return True
    return False


def set_mod(d, fid, value, typ=None, level=None):
    """Set a field. With level None it sets the field at EVERY level it has -- a name like gnam is stored with
    "Level": 1 on researches, and a second entry without a level does not win in game (0.85.4: RZx0 kept "City of
    Gold"). Entries without a level that duplicate a leveled one are dropped."""
    mods = d["Modifications"]
    same = [m for m in mods if m["Id"] == fid and (level is None or m.get("Level") == level)]
    if level is None and any(m.get("Level") is not None for m in same):
        for m in [m for m in same if m.get("Level") is None]:
            mods.remove(m)
        same = [m for m in same if m.get("Level") is not None]
    for m in same:
        m["Value"] = value
    if same:
        return
    m = {}
    if level is not None:
        m["Level"] = level
    m["Id"] = fid
    if typ is not None:
        m["Type"] = typ
    m["Value"] = value
    mods.append(m)


def write_new(kind_dir, oid, base, mods, zh_name=None):
    d = {"OldId": base, "NewId": oid, "Unk": [0], "Modifications": mods}
    with open(os.path.join(MAP, kind_dir, oid + ".json"), "w", encoding="utf-8", newline="\n") as f:
        f.write(dumps(d))
    if zh_name:
        z = {"OldId": base, "Unk": [0], "Modifications": [{"Id": "unam", "Type": 3, "Value": zh_name}], "NewId": oid}
        with open(os.path.join(MAP, kind_dir + ".zhCN", oid + ".json"), "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(z, indent=2, ensure_ascii=False))


def mods_of(oid):
    p = os.path.join(MAP, "UnitData", oid + ".json")
    return json.load(open(p, encoding="utf-8-sig"))["Modifications"] if os.path.exists(p) else []


def fire_creeps():
    base_n05e = [m for m in mods_of("n05E") if m["Id"] not in ("unam", "umdl", "usca", "uabi", "uico", "unsf")]

    def common(name, scale, abil, extra):
        return [{"Id": "unam", "Type": 3, "Value": name}, {"Id": "unsf", "Type": 3, "Value": "(Un'Goro)"},
                {"Id": "umdl", "Type": 3, "Value": FIRE_MODEL}, {"Id": "uico", "Type": 3, "Value": FIRE_ICON},
                {"Id": "usca", "Type": 1, "Value": scale}, {"Id": "uabi", "Type": 3, "Value": abil}] + extra
    # small: the stock Lava Spawn's level (nlv3) -- 400 hp
    write_new("UnitData", "nZh5", "nlv3", common("Ember Elemental", 0.75, "ACmi", [
        {"Id": "uhpm", "Value": 450}, {"Id": "uhpr", "Type": 2, "Value": 1.0}, {"Id": "ucol", "Type": 2, "Value": 8}]),
        "余烬元素")
    # medium: the crater's own Fire Elemental (n05E: 825 hp, 28 damage, its fire abilities)
    write_new("UnitData", "nZh6", "nlv1", base_n05e + common("Fire Elemental", 1.0, "ACmi,A089,A0HU", []),
              "火焰元素")
    # large: a heavier elemental, the crater's boss camp
    write_new("UnitData", "nZh7", "nlv2", common("Magma Elemental", 1.4, "ACmi,A089", [
        {"Id": "uhpm", "Value": 1600}, {"Id": "ua1b", "Value": 45}, {"Id": "udef", "Value": 4},
        {"Id": "ucol", "Type": 2, "Value": 16}]), "熔岩元素")


def ungoro_creep(o):
    """the new type for a preplaced Neutral Hostile creep on the crater floor, else None"""
    q = o["Position"]
    typ = struct.pack("<I", o["TypeId"]).decode("latin1")
    if o.get("OwnerId") != 24 or typ not in CREEP_MAP:
        return None
    if math.hypot((q["X"] - UNGORO[0]) / FLOOR_R[0], (q["Y"] - UNGORO[1]) / FLOOR_R[1]) >= 1.0:
        return None
    return int.from_bytes(CREEP_MAP[typ].encode("latin1"), "little")


def replace_ungoro_creeps():
    n = 0
    d = os.path.join(MAP, "Units")
    for f in sorted(os.listdir(d)):
        p = os.path.join(d, f)
        hits = sum(1 for o in json.load(open(p, encoding="utf-8-sig")) if ungoro_creep(o))
        if not hits:   # only files with a replaced creep (the map's float style differs from Python's)
            continue

        def fix(items):
            for o in items:
                new = ungoro_creep(o)
                if new:
                    o["TypeId"] = new
                    o["SkinId"] = new
        rewrite(p, fix)
        n += hits
    return n


def main():
    done = []
    done.append(("RZx0 renamed", rewrite(os.path.join(MAP, "UpgradeData", "RZx0.json"),
                                         lambda d: set_mod(d, "gnam", "Quest Completed: The Empire Reborn", 3))))
    done.append(("SNin hero ability", rewrite(os.path.join(MAP, "AbilityData", "SNin.json"),
                                              lambda d: set_mod(d, "aher", 1))))

    def altar(d):
        for m in d["Modifications"]:
            if m["Id"] == "utra":
                m["Value"] = ",".join(x for x in m["Value"].split(",") if x != "UZa8")
    done.append(("u01N without Varimathras", rewrite(os.path.join(MAP, "UnitData", "u01N.json"), altar)))
    done.append(("nZt0 spell pool", rewrite(os.path.join(MAP, "UnitData", "nZt0.json"),
                                            lambda d: set_mod(d, "uabi", ",".join(["AZt1"] + CONJURER_POOL), 3))))
    fire_creeps()
    done.append(("fire creeps written", True))
    print("fixes_0853:")
    for k, v in done:
        print("  %-28s %s" % (k, "changed" if v else "already"))
    print("  Un'Goro creeps replaced: %d" % replace_ungoro_creeps())


if __name__ == "__main__":
    main()
