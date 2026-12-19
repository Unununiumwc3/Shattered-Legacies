"""0.86.1 (N56): Stage 4 map object additions -- Crown of the Triumvirate pieces, L'ura boss, Light's Judgment.

Usage (repo root):
  python3 tools/shattered-legacies/content/content_0861.py

Writes:
  ItemData/IZa0.json (+ zhCN)      Crest of Knowledge (+4 Intelligence, dropped by L'ura on Argus)
  ItemData/IZa1.json (+ zhCN)      Sigil of Awakening (+4 Strength, carried by Archimonde / fallback at 19904,-24000)
  ItemData/IZa2.json (+ zhCN)      Eye of Prophecy (+4 Agility, carried by Prophet Velen on spawn)
  UnitData/HZa1.json (+ zhCN)      L'ura (Darkened Naaru Argus boss, cloned cleanly from HZa0, ufoo=0)
  BuffData/BZa0.json               Light's Judgment Starfall beam effect (XEsf, war3mapImported\\HolyLightBeam.mdx)
  AbilityData/AZa5.json            Light's Judgment (1-level item AEsf, aeff=BZa0)
  ItemData/I011.json               iabi updated to "AZa5,A0A1" (A0BF untouched because I00U and IZq1 share it)
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import MAP, rewrite, set_mod, write_new  # noqa: E402


def write_relic_item(oid, name, zh_name, abil, icon, stat_desc, lore_desc):
    mods = [
        {"Id": "iabi", "Type": 3, "Value": abil},
        {"Id": "idrp", "Value": 1},
        {"Id": "igol", "Value": 0},
        {"Id": "ihtp", "Value": 500000},
        {"Id": "ilum", "Value": 0},
        {"Id": "ipaw", "Value": 0},
        {"Id": "iusa", "Value": 0},
        {"Id": "iico", "Type": 3, "Value": icon},
        {"Id": "unam", "Type": 3, "Value": name},
        {"Id": "utip", "Type": 3, "Value": name},
        {"Id": "ides", "Type": 3, "Value": stat_desc},
        {"Id": "utub", "Type": 3, "Value": f"|cffff8c00Triumvirate Relic|r|n{stat_desc}|n|n{lore_desc}|nCombine all three relics on one hero to forge the Crown of the Triumvirate."},
    ]
    write_new("ItemData", oid, "ckng", mods, zh_name)


def write_lura():
    base_hza0 = json.load(open(os.path.join(MAP, "UnitData", "HZa0.json"), encoding="utf-8-sig"))
    drop_ids = {"unam", "upro", "unsf", "utip", "utub", "uawt", "utpr", "uhpm", "ustr", "uint", "uagi",
                "ua1b", "udef", "urac", "ureq", "ufoo"}
    mods = [m for m in base_hza0["Modifications"] if m["Id"] not in drop_ids]
    mods += [
        {"Id": "unam", "Type": 3, "Value": "The Darkened Naaru"},
        {"Id": "upro", "Type": 3, "Value": "L'ura"},
        {"Id": "unsf", "Type": 3, "Value": "(Argus Boss)"},
        {"Id": "utip", "Type": 3, "Value": "L'ura"},
        {"Id": "uawt", "Type": 3, "Value": "Revive L'ura"},
        {"Id": "utpr", "Type": 3, "Value": "Revive L'ura"},
        {"Id": "utub", "Type": 3, "Value": "A naaru abandoned on Argus and consumed by the Void. Guards the Crest of Knowledge in Eredath."},
        {"Id": "uhpm", "Value": 1400},
        {"Id": "ustr", "Value": 45},
        {"Id": "uint", "Value": 65},
        {"Id": "uagi", "Value": 25},
        {"Id": "ua1b", "Value": 75},
        {"Id": "udef", "Value": 6},
        {"Id": "urac", "Type": 3, "Value": "creeps"},
        {"Id": "ureq", "Type": 3, "Value": ""},
        {"Id": "ufoo", "Value": 0},
    ]
    write_new("UnitData", "HZa1", base_hza0["OldId"], mods, "鲁拉")


def write_lights_judgment():
    # BZa0: Starfall falling-beam effect using imported HolyLightBeam.mdx
    buff_mods = [
        {"Id": "fnam", "Type": 3, "Value": "Light's Judgment (Effect)"},
        {"Id": "feat", "Type": 3, "Value": "war3mapImported\\HolyLightBeam.mdx"},
        {"Id": "ftat", "Type": 3, "Value": "war3mapImported\\HolyLightBeam.mdx"},
    ]
    write_new("BuffData", "BZa0", "XEsf", buff_mods)

    # AZa5: 1-level item active Starfall (AEsf) calling down Light's Judgment beams
    abil_mods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 1},
        {"Id": "aite", "Value": 1},
        {"Id": "anam", "Type": 3, "Value": "Light's Judgment"},
        {"Id": "ansf", "Type": 3, "Value": "(Crown of the Triumvirate)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNHolyBolt.blp"},
        {"Level": 1, "Id": "aare", "Type": 2, "Value": 750},
        {"Level": 1, "Id": "acdn", "Type": 2, "Value": 120},
        {"Level": 1, "Id": "adur", "Type": 2, "Value": 12},
        {"Level": 1, "Id": "ahdu", "Type": 2, "Value": 12},
        {"Level": 1, "Id": "amcs", "Value": 0},
        {"Level": 1, "Pointer": 1, "Id": "Esf1", "Type": 2, "Value": 80},
        {"Level": 1, "Pointer": 2, "Id": "Esf2", "Type": 2, "Value": 1.5},
        {"Level": 1, "Pointer": 3, "Id": "Esf3", "Type": 2, "Value": 0},
        {"Level": 1, "Id": "aeff", "Type": 3, "Value": "BZa0"},
        {"Level": 1, "Id": "atar", "Type": 3, "Value": "air,enemies,ground,neutral,organic,vulnerable"},
        {"Level": 1, "Id": "atp1", "Type": 3, "Value": "Light's Judgment"},
        {"Level": 1, "Id": "aub1", "Type": 3, "Value": "Calls down beams of sacred light on nearby enemies every 1.5 seconds for 12 seconds, dealing 80 damage per wave."},
    ]
    write_new("AbilityData", "AZa5", "AEsf", abil_mods)


def update_crown_item():
    # Update I011 iabi to AZa5,A0A1; leave A0BF completely untouched because I00U and IZq1 share it.
    def fn(d):
        set_mod(d, "iabi", "AZa5,A0A1", 3)
        set_mod(d, "ides", "Increases Strength, Agility and Intelligence and can cast Light's Judgment.", 3)
        set_mod(
            d,
            "utub",
            "|cffff8c00Artifact|r|nIncreases Strength, Agility and Intelligence by <A0A1,DataA1>. "
            "Can be used to cast Light's Judgment, calling down beams of sacred light on nearby enemies "
            "for <AZa5,Dur1> seconds.|n|cffffcc00Lore|r|n|cffffdeadForged from the three relics of the "
            "Triumvirate: the Crest of Knowledge, the Sigil of Awakening, and the Eye of Prophecy.|r",
            3,
        )
    rewrite(os.path.join(MAP, "ItemData", "I011.json"), fn)


def main():
    write_relic_item(
        "IZa0",
        "Crest of Knowledge",
        "知识之冠",
        "AIi4",
        "ReplaceableTextures\\CommandButtons\\BTNMagicalCrystal.blp",
        "Increases Intelligence by 4.",
        "Once worn by Kil'jaeden before the fall of Argus, now guarded by the darkened naaru L'ura in Eredath.",
    )
    write_relic_item(
        "IZa1",
        "Sigil of Awakening",
        "觉醒徽记",
        "AIs4",
        "ReplaceableTextures\\CommandButtons\\BTNRunedBracers.blp",
        "Increases Strength by 4.",
        "Carried by Archimonde the Defiler into Azeroth.",
    )
    write_relic_item(
        "IZa2",
        "Eye of Prophecy",
        "预言之眼",
        "AIa4",
        "ReplaceableTextures\\CommandButtons\\BTNCrystalBall.blp",
        "Increases Agility by 4.",
        "Borne by Prophet Velen across twenty-five thousand years of exile.",
    )
    write_lura()
    write_lights_judgment()
    update_crown_item()
    print("content_0861: wrote IZa0-IZa2, HZa1 (L'ura), BZa0, AZa5, and updated I011")


if __name__ == "__main__":
    main()
