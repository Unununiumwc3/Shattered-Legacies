"""0.84.0 Timeline Direction objects generator (N58, N59, N61, N62, N64, N65, N66, N67, N69, N70, N72).

Usage (repo root):  python3 tools/shattered-legacies/content/timelines_084.py

Every new object uses the free ?Za? namespace (Z second, lowercase 'a' third).
Writes JSON files into mapdata/WarcraftLegacies/{UnitData,AbilityData,UpgradeData}/
and emits src/WarcraftLegacies.Source/ShatteredLegacies/Timelines/Core/Objects084.g.cs.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, merged, load, write, MAP, BTN, fourcc  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Timelines", "Core", "Objects084.g.cs")
MAP24 = os.path.join(ROOT, "mapdata", "WarcraftLegacies24p")


def clone_unit(src_id, new_id, override_mods, drop_fields=()):
    d = load("unit", src_id)
    base_mods = [m for m in d["Modifications"] if m["Id"] not in drop_fields]
    write("unit", new_id, d["OldId"], merged(base_mods, override_mods))


def set_csv_field(uid, field, transform, default_val=""):
    """Read UnitData/<uid>.json, apply transform(list[str]) -> list[str] on a CSV field, preserving BOM."""
    path = os.path.join(MAP, "UnitData", uid + ".json")
    had_bom = open(path, "rb").read(3) == b"\xef\xbb\xbf"
    d = load("unit", uid)
    mods = list(d["Modifications"])
    cur = next((m["Value"] for m in mods if m["Id"] == field), default_val)
    parts = [p for p in str(cur).split(",") if p]
    new_parts = transform(parts)
    mods = [m for m in mods if m["Id"] != field] + [s(field, ",".join(new_parts))]
    out_data = {"OldId": d["OldId"], "Unk": d.get("Unk", [0]), "Modifications": mods}
    if "NewId" in d:
        out_data["NewId"] = d["NewId"]
    enc = "utf-8-sig" if had_bom else "utf-8"
    with open(path, "w", encoding=enc, newline="\n") as f:
        f.write(json.dumps(out_data, indent=2, ensure_ascii=False))


def patch_unit(uid, extra_mods):
    """Patch fields on an existing UnitData/<uid>.json in place, preserving BOM."""
    path = os.path.join(MAP, "UnitData", uid + ".json")
    had_bom = open(path, "rb").read(3) == b"\xef\xbb\xbf"
    d = load("unit", uid)
    out_data = {"OldId": d["OldId"], "Unk": d.get("Unk", [0]), "Modifications": merged(d["Modifications"], extra_mods)}
    if "NewId" in d:
        out_data["NewId"] = d["NewId"]
    enc = "utf-8-sig" if had_bom else "utf-8"
    with open(path, "w", encoding=enc, newline="\n") as f:
        f.write(json.dumps(out_data, indent=2, ensure_ascii=False))


def build_n66(ids):
    # HZa0: Darkened Naaru (evil-master swap for Draenei's H09M "The Naaru", pure hero-ability bases -- NO A033)
    clone_unit("H09M", "HZa0", [
        s("unam", "The Darkened Naaru"),
        s("upro", "M'uru"),
        s("unsf", "(Draenei Evil)"),
        s("utip", "Summon Darkened Naaru"),
        s("utub", "A naaru whose light has guttered into void. Commands dark waves, unholy vigor and decay."),
        s("uico", BTN + "BTNOrbOfDarkness.blp"),
        n("uclr", 95), n("uclg", 55), n("uclb", 155),
        n("ufoo", 0),
        s("uhab", "AUcs,AUsl,AUav,AUdd,Aamk"),
        s("uabi", "AInv"),
        s("ureq", "R09A"),
    ])
    ids["DarkenedNaaru"] = "HZa0"


def build_n62(ids):
    # UZa4: Balnazzar (evil-master real hero swap for Scarlet Crusade's H08G Saiden Dathrohan, pure hero-ability bases)
    clone_unit("H08G", "UZa4", [
        s("unam", "Dreadlord"),
        s("upro", "Balnazzar"),
        s("unsf", "(Scarlet Evil)"),
        s("utip", "Summon Balnazzar"),
        s("utub", "Grand Crusader Dathrohan's mask slips, revealing the Nathrezim lord Balnazzar."),
        s("umdl", "war3mapImported\\Team Coloured Nathrezim.mdl"),
        s("uico", BTN + "BTNHeroDreadLord.blp"),
        s("urac", "undead"),
        n("ufoo", 0),
        s("uhab", "AUcs,AUsl,AUav,AUin,Aamk"),
        s("uabi", "AInv"),
        n("upri", 10),
    ])
    ids["Balnazzar"] = "UZa4"


def build_n58(ids):
    # Orcish Horde goblin replacements for trolls (N58): clean ?Za? copies without Kezan building/oil requirements
    # hZa0: Orc Gunner (clone of hZk2, ureq -> ofor instead of oZk5)
    clone_unit("hZk2", "hZa0", [
        s("unsf", "(Orcish Horde)"),
        s("ureq", "ofor"),
    ])
    ids["OrcGunner"] = "hZa0"

    # hZa1: Orc War Zeppelin (clone of hZk5, drops AZk3 Oil Unit, ureq -> ofrt,R09X)
    clone_unit("hZk5", "hZa1", [
        s("unsf", "(Orcish Horde)"),
        s("uabi", "A0OA,Agyv,Aflk,Agyb"),
        s("ureq", "ofrt,R09X"),
    ])
    ids["OrcWarZeppelin"] = "hZa1"

    # RZa2: Condition tech for Orc Ratchet Outpost quest (unlocks Orc Gazlowe NZa0)
    write("upgrade", "RZa2", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0), n("gtib", 0),
        s("gnam", "Quest Completed: Ratchet Outpost", 1),
        s("gnsf", "(Condition)", 1),
    ])
    ids["QuestRatchetOutpost"] = "RZa2"

    # NZa0: Orc Gazlowe (clone of NZk3, drops AZk3 Oil Unit & AZq7 Bribe, restores mana regen, ureq -> RZa2)
    clone_unit("NZk3", "NZa0", [
        s("unsf", "(Orcish Horde)"),
        s("uabi", "AInv"),
        r("umpr", 1.5),
        n("ufoo", 0),
        s("ureq", "RZa2"),
    ])
    ids["OrcGazlowe"] = "NZa0"

    # oZa0: Orc Goblin Shop (clone of oZkb, drops ureq oZk0)
    clone_unit("oZkb", "oZa0", [
        s("unam", "Goblin Market"),
        s("unsf", "(Orcish Horde)"),
        s("ureq", ""),
    ])
    ids["OrcGoblinShop"] = "oZa0"

    # nZa0: Ratchet <-> Kezan Trade Zeppelin (clone of nZk5, vulnerable / shootable down, no oil platform req)
    clone_unit("nZk5", "nZa0", [
        s("unam", "Kezan Trade Zeppelin"),
        s("unsf", "(Orcish Horde)"),
        s("uabi", ""),
        s("ureq", ""),
        n("uhpm", 700),
        n("udef", 2),
        n("umvs", 200),
        n("ufoo", 0),
        s("utar", "air"),
    ])
    ids["RatchetTradeZeppelin"] = "nZa0"

    # Swap Orc building train/research/build menus: trolls -> goblins
    def swap_item(old, new):
        def fn(parts):
            out = [new if p == old else p for p in parts]
            if new and new not in out:
                out.append(new)
            return out
        return fn

    set_csv_field("obar", "utra", swap_item("ohun", "hZa0"))
    set_csv_field("osld", "utra", swap_item("odoc", "oZkg"))
    set_csv_field("osld", "ures", swap_item("Rowd", "RZk1"))
    set_csv_field("obea", "utra", swap_item("otbr", "hZa1"))
    set_csv_field("obea", "ures", lambda parts: [p for p in parts if p not in ("RZ05", "Rovs")])
    set_csv_field("oalt", "utra", lambda parts: parts if "NZa0" in parts else parts + ["NZa0"])
    set_csv_field("opeo", "ubui", swap_item("ovln", "oZa0"))


def build_n59_n72(ids):
    # AZa0: Corrupted Lightning (Hakkar skill from 24p A0QJ, clean 3-level ANfl hero ability)
    a0qj = json.load(open(os.path.join(MAP24, "AbilityData", "A0QJ.json"), encoding="utf-8-sig"))
    mods = [m for m in a0qj["Modifications"] if m.get("Level", 0) <= 3]
    mods = merged(mods, [
        n("alev", 3),
        {"Level": 1, "Pointer": 2, "Id": "Ocl2", "Value": 3},
        {"Level": 1, "Id": "acdn", "Type": 2, "Value": 45.0},
        {"Level": 2, "Id": "acdn", "Type": 2, "Value": 45.0},
        {"Level": 3, "Id": "acdn", "Type": 2, "Value": 45.0},
    ])
    write("ability", "AZa0", a0qj["OldId"], mods)
    ids["CorruptedLightning"] = "AZa0"

    # UZa5: Hakkar, the Soulflayer (from 24p U023, Hero_Executus.mdl already imported, scaled up, ufoo=0)
    u023 = json.load(open(os.path.join(MAP24, "UnitData", "U023.json"), encoding="utf-8-sig"))
    h_mods = merged(u023["Modifications"], [
        s("uhab", "A0QK,AZa0,AUav,AUim,Aamk"),
        s("unsf", "(Trolls - Zul's Path)"),
        {"Id": "usca", "Type": 1, "Value": 3.2},
        n("ufoo", 0),
        n("ugol", 100),
        n("uhpm", 900),
        n("ua1b", 48),
    ])
    write("unit", "UZa5", u023["OldId"], h_mods)
    ids["Hakkar"] = "UZa5"

    # RZa3: Condition tech for "The Zandalari Envoy" (gates Rastakhan & Zandalar dinosaurs)
    write("upgrade", "RZa3", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0), n("gtib", 0),
        s("gnam", "Quest Completed: The Zandalari Envoy", 1),
        s("gnsf", "(Condition)", 1),
    ])
    ids["QuestZandalariEnvoy"] = "RZa3"

    # Gate Rastakhan (OZxi) & Raptor Rider (hZx1) behind Zandalar envoy quest; add troll units to Zandalari buildings
    set_csv_field("OZxi", "ureq", lambda _: ["RZa3"])
    set_csv_field("hZx1", "ureq", lambda parts: parts if "RZa3" in parts else parts + ["RZa3"])
    set_csv_field("oZx3", "utra", lambda parts: [x for x in ["Orkn", "MD25", "OZxi", "OZxj"] if True])
    set_csv_field("oZx4", "utra", lambda parts: parts if "ohun" in parts else parts + ["ohun"])
    set_csv_field("oZx6", "utra", lambda parts: parts if "odoc" in parts else parts + ["odoc"])
    set_csv_field("oZx6", "ures", lambda parts: parts if "Rowd" in parts else parts + ["Rowd"])
    set_csv_field("oZx7", "utra", lambda parts: parts if "otbr" in parts else parts + ["otbr"])
    set_csv_field("oZx7", "ures", lambda parts: list(dict.fromkeys(parts + ["Rovs", "RZ05"])))

    # N72: RZa4 + OZa0 Mok'Morokk (Tauren Tribes ogre hero replacing Rokhan)
    write("upgrade", "RZa4", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0), n("gtib", 0),
        s("gnam", "Quest Completed: Stonemaul Champion", 1),
        s("gnsf", "(Condition)", 1),
    ])
    ids["QuestStonemaulChampion"] = "RZa4"

    write("unit", "OZa0", "Otch", [
        s("unam", "Stonemaul Warlord"),
        s("upro", "Mok'Morokk"),
        s("unsf", "(Tauren Tribes)"),
        s("utip", "Summon Stonemaul Warlord"),
        s("utub", "A towering ogre warlord of the Stonemaul clan who fights beside the Tauren. Can learn Shockwave, Thunder Clap, Endurance Aura and Reincarnation."),
        s("umdl", "units\\creeps\\OgreOneHeadedArmored\\OgreOneHeadedArmored"),
        s("uico", BTN + "BTNArmoredOge.blp"),
        {"Id": "usca", "Type": 1, "Value": 1.3},
        {"Id": "ussc", "Type": 1, "Value": 1.6},
        s("upra", "STR"),
        n("ustr", 28), r("ustp", 3.4), n("uagi", 12), r("uagp", 1.2), n("uint", 14), r("uinp", 1.4),
        n("uhpm", 450), n("ua1b", 28), n("udef", 4), n("umvs", 290),
        n("ugol", 100), n("ulum", 0), n("ufoo", 0),
        s("ureq", "RZa4"),
        s("uhab", "AOsh,AHtc,AOae,AOre,Aamk"),
        s("uabi", "AInv"),
    ])
    ids["MokMorokk"] = "OZa0"

    # Replace MD25 (Rokhan) with OZa0 (Mok'Morokk) at Tauren Altar of the Ancestors (otal)
    set_csv_field("otal", "utra", lambda parts: ["OZa0" if p == "MD25" else p for p in parts])


def build_n61(ids):
    # 0.84.0 (N61): Sentinels -> Satyrs of Satyrnaar (stock corrupted NE buildings, Dire Maul satyr lords, Xavius HZn0)
    # Buildings (zero lumber cost, ?Za? copies so preplaced creep nctl/ncaw/ncap stay untouched)
    write("unit", "eZa0", "nctl", [
        s("unam", "Corrupted Tree of Life"), s("unsf", "(Satyrs T1)"),
        s("uupt", "eZa1"), s("utra", "nZa1"), s("ures", ""), s("uabi", "Aeat,Aro1,Atol"),
        n("ugol", 100), n("ulum", 0), n("ulur", 0), n("ufma", 15), n("uhpm", 1600),
        s("uico", BTN + "BTNCorruptedTreeOfLife.blp"),
        s("utip", "Build Corrupted Tree of Life"),
        s("utub", "Primary satyr hall. Trains Corrupted Wisps and upgrades to Corrupted Tree of Ages."),
    ])
    ids["SatyrTreeOfLife"] = "eZa0"

    write("unit", "eZa1", "ncta", [
        s("unam", "Corrupted Tree of Ages"), s("unsf", "(Satyrs T2)"),
        s("uupt", "eZa2"), s("utra", "nZa1"), s("ures", ""), s("uabi", "Aeat,Aro1,Atol"),
        n("ugol", 120), n("ulum", 0), n("ulur", 0), n("ufma", 15), n("uhpm", 2100),
        s("uico", BTN + "BTNCorruptedTreeOfAges.blp"),
        s("utip", "Upgrade to Corrupted Tree of Ages"),
        s("utub", "Upgraded satyr hall. Unlocks stronger satyr units and upgrades to Corrupted Tree of Eternity."),
    ])
    ids["SatyrTreeOfAges"] = "eZa1"

    write("unit", "eZa2", "ncte", [
        s("unam", "Corrupted Tree of Eternity"), s("unsf", "(Satyrs T3)"),
        s("uupt", ""), s("utra", "nZa1"), s("ures", ""), s("uabi", "Aeat,Aro1,Atol"),
        n("ugol", 140), n("ulum", 0), n("ulur", 0), n("ufma", 15), n("uhpm", 2600),
        s("uico", BTN + "BTNCorruptedTreeOfEternity.blp"),
        s("utip", "Upgrade to Corrupted Tree of Eternity"),
        s("utub", "Final satyr stronghold."),
    ])
    ids["SatyrTreeOfEternity"] = "eZa2"

    write("unit", "eZa3", "ncmw", [
        s("unam", "Corrupted Moon Well"), s("unsf", "(Satyrs Farm)"),
        n("ugol", 20), n("ulum", 0), n("ulur", 0), n("ufma", 10), n("uhpm", 650),
        s("uico", BTN + "BTNCorruptedMoonWell.blp"),
        s("utip", "Build Corrupted Moon Well"),
        s("utub", "Provides food and replenishes the life and mana of nearby satyrs."),
    ])
    ids["SatyrMoonWell"] = "eZa3"

    write("unit", "eZa4", "ncaw", [
        s("unam", "Corrupted Ancient of War"), s("unsf", "(Satyrs Barracks)"),
        s("utra", "nZs0,nZs1,nZs2,nZs3,nZs4,nZa2"), s("ures", "Rhme,Rhar"), s("uabi", "Aeat,Aro1"),
        n("ugol", 40), n("ulum", 0), n("ulur", 0), n("uhpm", 1000),
        s("uico", BTN + "BTNCorruptedAncientOfWar.blp"),
        s("utip", "Build Corrupted Ancient of War"),
        s("utub", "Trains satyr warriors, casters and Corrupted Ents."),
    ])
    ids["SatyrAncientOfWar"] = "eZa4"

    write("unit", "eZa5", "ncap", [
        s("unam", "Corrupted Ancient Protector"), s("unsf", "(Satyrs Tower)"),
        s("uupt", ""), s("uabi", "Aeat,Aro2"),
        n("ugol", 25), n("ulum", 0), n("ulur", 0), n("uhpm", 900),
        s("uico", BTN + "BTNCorruptedAncientProtector.blp"),
        s("utip", "Build Corrupted Ancient Protector"),
        s("utub", "Defensive corrupted ancient that hurls boulders at approaching enemies."),
    ])
    ids["SatyrProtector"] = "eZa5"

    # Worker & Shaladrassil quest unit
    write("unit", "nZa1", "ewsp", [
        s("unam", "Corrupted Wisp"), s("unsf", "(Satyrs Worker)"),
        s("umdl", "units\\creeps\\CorruptedEnt\\CorruptedEnt"),
        s("uico", BTN + "BTNCorruptedEnt.blp"),
        {"Id": "usca", "Type": 1, "Value": 0.65},
        s("ubui", "eZa0,eZa3,eZa4,eZa5"),
        s("uabi", "Aren,Awha"),
        n("ugol", 12), n("ulum", 0), n("ulur", 0), n("ufoo", 1), n("uhpm", 180),
        s("utip", "Train Corrupted Wisp"),
        s("utub", "Twisted forest spirit that grows corrupted satyr buildings."),
    ])
    ids["SatyrWorker"] = "nZa1"

    write("upgrade", "RZa5", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0), n("gtib", 0),
        s("gnam", "Quest Completed: Shaladrassil Corrupted", 1),
        s("gnsf", "(Condition)", 1),
    ])
    ids["QuestShaladrassil"] = "RZa5"

    write("unit", "nZa2", "nenc", [
        s("unam", "Corrupted Ent"), s("unsf", "(Satyrs)"),
        s("ureq", "RZa5"),
        n("ugol", 28), n("ulum", 0), n("ulur", 0), n("ufoo", 2),
        n("uhpm", 700), n("ua1b", 28), n("udef", 3),
        s("utip", "Train Corrupted Ent"),
        s("utub", "A heavy Nightmare-twisted treant unlocked by reaching Shaladrassil."),
    ])
    ids["CorruptedEnt"] = "nZa2"

    # Xavius abilities: AZa1 Corrupting Presence (code-driven toggle, stock ACim Immolation base, 1-s interval so never 0-s!) + AZa2 Corrupt Teldrassil
    write("ability", "AZa1", "ACim", [
        n("aher", 0), n("alev", 1), s("areq", ""),
        n("amcs", 0, 1), r("acdn", 4.0, 1), r("adur", 1.0, 1), r("ahdu", 1.0, 1),
        {"Level": 1, "Pointer": 1, "Id": "Eim1", "Type": 2, "Value": 0.0},
        {"Level": 1, "Pointer": 2, "Id": "Eim2", "Type": 2, "Value": 0.0},
        {"Level": 1, "Pointer": 3, "Id": "Eim3", "Type": 2, "Value": 0.0},
        s("anam", "Corrupting Presence"), s("ansf", "(Xavius)"),
        s("aart", BTN + "BTNCorruptedTreeOfLife.blp"),
        s("auar", BTN + "BTNCorruptedTreeOfLife.blp"),
        s("atp1", "Activate Corrupting Presence", 1),
        s("aut1", "Deactivate Corrupting Presence", 1),
        s("aub1", "While active, Xavius corrupts living forest trees around him and turns the earth demonic. Every 100 corrupted trees grant 10 lumber.", 1),
        s("auu1", "Stop corrupting nearby forest trees.", 1),
        n("abpx", 0), n("abpy", 1),
    ])
    ids["CorruptingPresence"] = "AZa1"

    write("ability", "AZa2", "ANcl", [
        n("aher", 0), n("alev", 1), s("areq", ""),
        n("amcs", 100, 1), r("acdn", 180.0, 1), r("adur", 15.0, 1), r("ahdu", 15.0, 1),
        {"Level": 1, "Pointer": 1, "Id": "Ncl1", "Type": 2, "Value": 15.0},
        {"Level": 1, "Pointer": 2, "Id": "Ncl2", "Value": 0},
        {"Level": 1, "Pointer": 3, "Id": "Ncl3", "Value": 1},
        {"Level": 1, "Pointer": 5, "Id": "Ncl5", "Value": 0},
        {"Level": 1, "Pointer": 6, "Id": "Ncl6", "Type": 3, "Value": "starfall"},
        s("anam", "Corrupt Teldrassil"), s("ansf", "(Xavius)"),
        s("aart", BTN + "BTNStarfall.blp"),
        s("atp1", "Corrupt Teldrassil", 1),
        s("aub1", "Channel on Teldrassil to corrupt its ancient woods in one dark wave for a burst of lumber.", 1),
        n("abpx", 1), n("abpy", 1),
    ])
    ids["CorruptTeldrassil"] = "AZa2"

    # Update HZn0 Xavius: carry AZa1 + AZa2 alongside AInv, unsf "(Satyrs)"
    set_csv_field("HZn0", "uabi", lambda parts: list(dict.fromkeys(parts + ["AZa1", "AZa2"])))

    # Two Dire Maul East satyr lords (pure stock hero-ability bases, ufoo=0; NO Peroth'arn)
    write("unit", "OZa1", "Obla", [
        s("unam", "Wildshaper of Dire Maul"),
        s("upro", "Alzzin the Wildshaper"),
        s("unsf", "(Satyrs)"),
        s("utip", "Summon Alzzin the Wildshaper"),
        s("utub", "A satyr lord of Dire Maul who twists druidic magic into corruption. Can learn Entangling Roots, Force of Nature, Critical Strike and Inferno."),
        s("umdl", "war3mapImported\\SatyrShadowmancer_V3_5.mdl"),
        s("uico", BTN + "BTNSatyrTrickster.blp"),
        {"Id": "usca", "Type": 1, "Value": 1.35},
        {"Id": "ussc", "Type": 1, "Value": 1.5},
        s("upra", "AGI"),
        n("ustr", 20), r("ustp", 2.2), n("uagi", 26), r("uagp", 3.1), n("uint", 20), r("uinp", 2.1),
        n("uhpm", 350), n("ua1b", 24), n("udef", 4), n("umvs", 310),
        n("ugol", 100), n("ulum", 0), n("ufoo", 0),
        s("uhab", "AEer,AEfn,AOcr,AUin,Aamk"),
        s("uabi", "AInv"),
    ])
    ids["Alzzin"] = "OZa1"

    write("unit", "UZa6", "Ulic", [
        s("unam", "Shadowcaller of Dire Maul"),
        s("upro", "Zevrim Thornhoof"),
        s("unsf", "(Satyrs)"),
        s("utip", "Summon Zevrim Thornhoof"),
        s("utub", "A satyr warlock of Dire Maul who drains the vitality of living forests. Can learn Carrion Swarm, Frost Armor, Life Drain and Death and Decay."),
        s("umdl", "units\\creeps\\satyrhellcaller\\satyrhellcaller"),
        s("uico", BTN + "BTNSatyr.blp"),
        {"Id": "usca", "Type": 1, "Value": 1.4},
        {"Id": "ussc", "Type": 1, "Value": 1.5},
        s("upra", "INT"),
        n("ustr", 18), r("ustp", 2.0), n("uagi", 16), r("uagp", 1.7), n("uint", 28), r("uinp", 3.3),
        n("uhpm", 300), n("ua1b", 22), n("udef", 3), n("umvs", 300),
        n("ugol", 100), n("ulum", 0), n("ufoo", 0),
        s("uhab", "AUcs,AUfu,ANdr,AUdd,Aamk"),
        s("uabi", "AInv"),
    ])
    ids["Zevrim"] = "UZa6"

    # Satyrnaar (oZs0) acts as the Satyrs' Hero Altar too (other holders have hero limits = 0)
    set_csv_field("oZs0", "utra", lambda parts: list(dict.fromkeys(parts + ["HZn0", "OZa1", "UZa6"])))


def build_n63_n64(ids):
    # N63: Firelands content leaves Skywall (remove sELF Magma Complex from Shaper ubui, U02K from Altar of Elements)
    set_csv_field("ls05", "ubui", lambda parts: [p for p in parts if p != "sELF"])
    set_csv_field("n078", "utra", lambda parts: [p for p in parts if p != "U02K"])

    # N64: Sulfuron Spire trains Core Hounds & Fire Wyrms + researches RELS/RELD for the Old Gods invader
    set_csv_field("swSS", "utra", lambda parts: list(dict.fromkeys(parts + ["n0CG", "n0CF"])))
    set_csv_field("swSS", "ures", lambda parts: list(dict.fromkeys(parts + ["RELS", "RELD"])))

    # N64: Dark Iron Workshop (hZi9) can train Core Hounds & Fire Wyrms once Dark Iron slays Ragnaros (limit 0 until then)
    set_csv_field("hZi9", "utra", lambda parts: list(dict.fromkeys(parts + ["n0CG", "n0CF"])))

    # N64: RZa6 Fireland Invasion research on Temple of Ahn'Qiraj (n05A), available Turn 8 (auto Turn 15)
    write("upgrade", "RZa6", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0), n("gtib", 10),
        s("gnam", "Fireland Invasion", 1),
        s("gnsf", "(Ahn'Qiraj)", 1),
        s("gar1", BTN + "BTNFireLandStrike.blp", 1),
        s("gtp1", "Unleash the Fireland Invasion", 1),
        s("gub1", "Awakens the Sulfuron Spire in Mount Hyjal and unleashes Ragnaros and the Firelands army toward Nordrassil. Triggers automatically at Turn 15.", 1),
    ])
    ids["ResearchFirelandInvasion"] = "RZa6"
    set_csv_field("n05A", "ures", lambda parts: parts if "RZa6" in parts else parts + ["RZa6"])

    # N64: N00D Ragnaros marches from Sulfuron Spire to Nordrassil (WL had umvt="" and umvs=0)
    patch_unit("N00D", [s("umvt", "foot"), n("umvs", 230), r("ucol", 32.0)])


def build_n65(ids):
    # AZa3: Awaken Dimensius (clone of LLLN Yogg-Saron prison ANcl spell)
    d = load("ability", "LLLN")
    write("ability", "AZa3", d["OldId"], merged(d["Modifications"], [
        s("aart", BTN + "BTNEtherealFormOn.blp"),
        s("anam", "Awaken Dimensius"),
        s("atp1", "Awaken Dimensius", 1),
        s("aub1", "Shatter the Void Rift to summon Dimensius the All-Devouring into Netherstorm.", 1),
    ]))
    ids["AwakenDimensius"] = "AZa3"

    # nZa3: Void Rift (clone of yLL4 Yogg-Saron's Prison, triggers Dimensius boss spawn)
    clone_unit("yLL4", "nZa3", [
        s("uabi", "AZa3"),
        s("unam", "Void Rift"),
        s("unsf", "(Dimensius)"),
        s("uico", BTN + "BTNEtherealFormOn.blp"),
        n("uclr", 140), n("uclg", 80), n("uclb", 255),
    ])
    ids["VoidRift"] = "nZa3"

    # nZa4: Aeris Trading Post (neutral invulnerable outpost at Aeris Landing before Fel Horde falls)
    clone_unit("oZc0", "nZa4", [
        s("unam", "Aeris Trading Post"),
        s("unsf", "(Consortium)"),
        s("uabi", "Avul"),
        s("utra", ""),
        n("ufma", 0),
        s("utub", "The Ethereal Consortium's outpost at Aeris Landing. Slay Dimensius, hold Halaa, and send a hero here to win the Consortium's Contract."),
    ])
    ids["AerisTradingPost"] = "nZa4"

    # N65: Buff nZc6 Dimensius to a Yogg-Saron / Ragnaros-tier raid boss with 4 working void abilities
    patch_unit("nZc6", [
        n("uhpm", 22000), r("uhpr", 20.0), s("uhrt", "always"),
        n("udef", 16), n("ua1b", 220), n("ua1d", 4), n("ua1s", 25), r("ua1c", 1.6), n("ua1r", 550),
        n("ulev", 15), {"Id": "usca", "Type": 1, "Value": 2.4},
        s("uabi", "ACrk,ACcl,ACca,A0OL,A0XL"),
    ])


def build_n70(ids):
    # nZa5: Chained Magtheridon decor at the Black Citadel (n055)
    write("unit", "nZa5", "nbal", [
        s("unam", "Chained Magtheridon"),
        s("unsf", "(Black Citadel)"),
        s("utub", "The Pit Lord Magtheridon lies bound in fel chains beneath the Black Citadel. A Legion hero may channel beside him to shatter his chains and free him."),
        s("umdl", "units\\demon\\HeroPitLord\\HeroPitLord"),
        s("uico", BTN + "BTNPitLord.blp"),
        {"Id": "usca", "Type": 1, "Value": 1.25},
        {"Id": "ussc", "Type": 1, "Value": 2.4},
        n("uclr", 160), n("uclg", 110), n("uclb", 110),
        s("uabi", "Avul"),
        s("umvt", ""), n("umvs", 0), n("uaen", 0), n("ufoo", 0),
        n("ugol", 0), n("ulum", 0), n("uhpm", 5000),
    ])
    ids["ChainedMagtheridon"] = "nZa5"

    # OZa2: Warbringer O'mrogg (Fel Horde Citadel hero replacing Magtheridon; pure hero-ability bases)
    write("unit", "OZa2", "Otch", [
        s("unam", "Warbringer of the Shattered Halls"),
        s("upro", "Warbringer O'mrogg"),
        s("unsf", "(Fel)"),
        s("utip", "Summon Warbringer O'mrogg"),
        s("utub", "A ferocious two-headed fel ogre warlord of the Shattered Halls. Can learn Shockwave, Howl of Terror, Cleaving Attack and Reincarnation."),
        s("umdl", "units\\creeps\\OgreLord\\OgreLord"),
        s("uico", BTN + "BTNOgreLord.blp"),
        {"Id": "usca", "Type": 1, "Value": 1.35},
        {"Id": "ussc", "Type": 1, "Value": 1.8},
        n("uclr", 210), n("uclg", 90), n("uclb", 90),
        s("upra", "STR"),
        n("ustr", 32), r("ustp", 3.6), n("uagi", 18), r("uagp", 1.5), n("uint", 16), r("uinp", 1.7),
        n("uhpm", 650), n("ua1b", 40), n("udef", 4), n("umvs", 270),
        n("ugol", 100), n("ulum", 0), n("ufoo", 0), n("ubpx", 1),
        s("ureq", "R00P"),
        s("uhab", "AOsh,ANht,ANca,AOre,Aamk"),
        s("uabi", "AInv"),
    ])
    ids["WarbringerOmrogg"] = "OZa2"

    # Swap Nmag -> OZa2 on Fel Horde's Altar of Domination (o02V); move Nmag to Legion's Altar of Destruction (u01N)
    set_csv_field("o02V", "utra", lambda parts: [("OZa2" if p == "Nmag" else p) for p in parts])
    set_csv_field("u01N", "utra", lambda parts: parts if "Nmag" in parts else parts + ["Nmag"])
    patch_unit("Nmag", [s("ureq", ""), s("unsf", "(Legion)"), n("ubpx", 3), n("ubpy", 0)])


def build_n67_n69(ids):
    # nZa6: Immovable Kil'jaeden on Argus (lore/presence unit directing Legion's temptation slot; disappears if Sunfury summons U004)
    write("unit", "nZa6", "nbal", [
        s("unam", "Kil'jaeden the Deceiver"),
        s("unsf", "(Argus)"),
        s("utub", "Commander of the Burning Legion on Argus. Directs the Legion's temptations from afar; departs if Sunfury summons him to Azeroth."),
        s("umdl", "units\\demon\\Kiljaeden\\Kiljaeden.mdl"),
        s("uico", BTN + "BTNKiljaedin.blp"),
        {"Id": "usca", "Type": 1, "Value": 2.0},
        {"Id": "ussc", "Type": 1, "Value": 3.0},
        s("uabi", "Avul"),
        s("umvt", ""), n("umvs", 0), n("uaen", 0), n("ufoo", 0),
        n("ugol", 0), n("ulum", 0), n("uhpm", 5000),
    ])
    ids["ArgusKiljaeden"] = "nZa6"

    # UZa8: Varimathras (Forsaken Dreadlord hero; defects to Legion if Forsaken refuse D21 coup; pure hero bases)
    write("unit", "UZa8", "Udre", [
        s("unam", "Nathrezim Strategist"),
        s("upro", "Varimathras"),
        s("unsf", "(Forsaken)"),
        s("utip", "Summon Varimathras"),
        s("utub", "A cunning Dreadlord bound to the Forsaken -- or awaiting the Burning Legion's signal. Can learn Carrion Swarm, Sleep, Vampiric Aura and Inferno."),
        s("umdl", "units\\undead\\Tichondrius\\Tichondrius"),
        s("uico", BTN + "BTNHeroDreadLord.blp"),
        {"Id": "usca", "Type": 1, "Value": 1.1},
        {"Id": "ussc", "Type": 1, "Value": 1.5},
        s("upra", "INT"),
        n("ustr", 22), r("ustp", 2.6), n("uagi", 18), r("uagp", 1.6), n("uint", 24), r("uinp", 2.8),
        n("uhpm", 450), n("ua1b", 28), n("udef", 4), n("umvs", 290),
        n("ugol", 100), n("ulum", 0), n("ufoo", 0), n("ubpx", 3), n("ubpy", 1),
        s("uhab", "AUcs,AUsl,AUav,AUin,Aamk"),
        s("uabi", "AInv"),
    ])
    ids["Varimathras"] = "UZa8"

    # Trainable at Forsaken Altar of the Queen (uZf0) and Legion Altar of Destruction (u01N; limit 0 on Legion until defection)
    set_csv_field("uZf0", "utra", lambda parts: parts if "UZa8" in parts else parts + ["UZa8"])
    # 0.85.3 (maintainer): Varimathras is the Forsaken's -- NOT on the Legion's Altar of Destruction (he reaches the
    # Legion only when the Forsaken refuse D21: TemptationChains.ApplyForsakenRefuse creates him there)
    set_csv_field("u01N", "utra", lambda parts: [p for p in parts if p != "UZa8"])


def build_followup(ids):
    # C6 / N48: AZa4 Unload Flyers (dynamic point-target ANcl ability added to naval transports while carrying
    # script-boarded flyers; button (2,1) is free on all 7 naval ships; order "clusterrockets" never clashes with Sdro)
    write("ability", "AZa4", "ANcl", [
        n("aher", 0), n("alev", 1), s("areq", ""), s("arac", "other"),
        n("amcs", 0, 1), r("acdn", 0.5, 1), r("aran", 500.0, 1),
        {"Level": 1, "Pointer": 1, "Id": "Ncl1", "Type": 2, "Value": 0.01},
        {"Level": 1, "Pointer": 2, "Id": "Ncl2", "Value": 2},
        {"Level": 1, "Pointer": 3, "Id": "Ncl3", "Value": 1},
        {"Level": 1, "Pointer": 4, "Id": "Ncl4", "Type": 2, "Value": 0.01},
        {"Level": 1, "Pointer": 5, "Id": "Ncl5", "Value": 0},
        {"Level": 1, "Pointer": 6, "Id": "Ncl6", "Type": 3, "Value": "clusterrockets"},
        s("aart", BTN + "BTNUnload.blp"),
        n("abpx", 2), n("abpy", 1), s("ahky", "E"),
        s("anam", "Unload Flyers"),
        s("atp1", "Unload Flyers [|cffffcc00E|r]", 1),
        s("aub1", "Disembarks all flying units carried aboard this transport onto the target shoreline.", 1),
        s("aani", ""), s("acat", ""), s("acap", ""), s("aeat", ""), s("atat", ""), s("ata0", ""),
    ])
    ids["UnloadFlyers"] = "AZa4"

    # N68 (D18 Burning Blade): OZa3 Neeru Fireblade (permanent replacement for Thrall when Orcish Horde joins Legion)
    write("unit", "OZa3", "Othr", [
        s("unam", "Master of the Burning Blade"),
        s("upro", "Neeru Fireblade"),
        s("unsf", "(Orcish Horde - D18)"),
        s("utip", "Summon Neeru Fireblade"),
        s("uawt", "Revive Neeru Fireblade"),
        s("utpr", "Revive Neeru Fireblade"),
        s("utub", "Master of the Burning Blade warlock coven in Orgrimmar. Can learn Rain of Fire, Howl of Terror, Life Drain and Inferno."),
        s("umdl", "units\\orc\\OrcWarlockGuldan\\OrcWarlockGuldan.mdl"),
        s("uico", BTN + "BTNChaosWarlock.blp"),
        {"Id": "usca", "Type": 1, "Value": 1.15},
        n("uclr", 255), n("uclg", 120), n("uclb", 95),
        s("upra", "INT"),
        n("ustr", 21), r("ustp", 2.2), n("uagi", 23), r("uagp", 1.7), n("uint", 25), r("uinp", 3.1),
        n("uhpm", 200), n("umvs", 285), n("udef", 3),
        s("ua1w", "missile"), n("ua1r", 550),
        s("ua1m", "Abilities\\Weapons\\FireBallMissile\\FireBallMissile.mdl"),
        n("ua1b", 26), n("ua1d", 2), n("ua1s", 6),
        n("ugol", 100), n("ulum", 0), n("ufoo", 0),
        n("ubpx", 0), n("ubpy", 0), s("uhot", "Q"),
        s("uhab", "ANrf,ANht,ANdr,AUin,Aamk"),
        s("uabi", "AInv"),
    ])
    ids["NeeruFireblade"] = "OZa3"

    # Add OZa3 to Orcish Horde Altar of Storms (limit 0 until D18 Accepted, when Othr drops to 0 and OZa3 rises to 1)
    set_csv_field("oalt", "utra", lambda parts: parts if "OZa3" in parts else parts + ["OZa3"])


def emit_cs(ids):
    lines = [
        "// GENERATED by tools/shattered-legacies/content/timelines_084.py -- do not edit by hand.",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core",
        "{",
        "  internal static class Objects084",
        "  {",
    ]
    for name, code in ids.items():
        lines.append(f"    internal const int {name} = {fourcc(code)}; // {code}")
    lines += ["  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


def main():
    ids = {}
    build_n66(ids)
    build_n62(ids)
    build_n58(ids)
    build_n59_n72(ids)
    build_n61(ids)
    build_n63_n64(ids)
    build_n65(ids)
    build_n70(ids)
    build_n67_n69(ids)
    build_followup(ids)
    emit_cs(ids)
    print(f"timelines_084: wrote {len(ids)} objects -> {os.path.relpath(CS, ROOT)}")


if __name__ == "__main__":
    main()
