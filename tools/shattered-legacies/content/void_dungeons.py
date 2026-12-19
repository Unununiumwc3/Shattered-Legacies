"""Control points of the void-area dungeons (0.83.0, FEATURES.md "Void dungeons") -- and, since 0.85.1, the CPs of
the new layout (terrain/layout_0851.py: Ahn'Qiraj's hives, Spitescale Cove, Tel'Abim, Vault of Y'Shaarj, Twilight Base
Camp).

  python3 tools/shattered-legacies/content/void_dungeons.py          writes the files below
  python3 tools/shattered-legacies/content/void_dungeons.py --check  reports only

Writes
  mapdata/WarcraftLegacies/UnitData/nZv*.json          one CP type per CP (WL's CP: stock ncop, the name is the type's
                                                       name, the income comes from its marker ability A0LO .. A0NT)
  mapdata/WarcraftLegacies/UnitData.zhCN/nZv*.json     the Chinese name
  mapdata/WarcraftLegacies/UnitData/nZvb..nZvd.json    0.84: the dungeons' waygates (circle, gold mine, Undercity gate)
  mapdata/WarcraftLegacies/Units/Dungeon_ControlPoints.json   the CPs, preplaced, Neutral Hostile (WL's
                                                       ControlPointSetup registers every preplaced CP; the bot's
                                                       gen_routes.py makes them route nodes)
  src/WarcraftLegacies.Source/ShatteredLegacies/Dungeons/DungeonObjects.g.cs   the type ids for the code
Rerun gen_routes.py after a change (the CPs are route nodes).
"""
import json
import os
import struct
import sys
import glob

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from food_rules import CP_TEXT  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
OUT_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Dungeons", "DungeonObjects.g.cs")
UNITS = os.path.join(MAP, "Units", "Dungeon_ControlPoints.json")

AZJOL_SEAT = (-19968, -26432)  # 0.86.0 (I31): centered in front of the Spider Throne (AzjolNerub.cs)
MARKER = {10: "A0LO", 15: "A0MW", 20: "A0NR", 25: "A0NU", 30: "A0NS", 50: "A0NT"}  # income -> marker ability

# 0.84: the dungeons' waygates (stock Waygate with another model; the code places them, Core/Effects/Instance.cs):
# id, constant, name, Chinese name, model, model scale
GATES = [
    ("nZvb", "GatewayCircle", "Gateway", "传送门", "war3mapImported\\Effect_Gateway_White.mdl", 2.0),
    ("nZvc", "DeadminesEntrance", "The Deadmines", "死亡矿井", "buildings\\other\\GoldMine\\GoldMine.mdl", 1.0),
    ("nZvd", "UndercityGate", "Gate of the Undercity", "幽暗城大门", "Doodads\\LordaeronSummer\\Terrain\\IronGate\\IronGate.mdl",
     0.9),
    # 0.87: the Exodar itself -- the ship is the waygate into its own interior (Factions/Draenei/ExodarShip.cs)
    ("nZvf", "ExodarShip", "The Exodar", "埃索达", "war3mapImported\\Unit_Exodar.mdl", 0.32),
    # 0.81.3: a door's gate -- glowing runes on the ground in front of a door doodad (Azjol-Nerub's two doors)
    ("nZvr", "RuneDoor", "Door", "门", "Doodads\\Cinematic\\GlowingRunes\\GlowingRunes6.mdl", 1.2),
    # 0.81.3 / 0.88.1: Timbermaw Hold's way in -- halved scale (0.65) and tucked north into the hill
    ("nZvs", "TimbermawCave", "Timbermaw Hold", "木喉要塞", "war3mapImported\\Prop_Cave 2.mdl", 0.65),
    # 0.85.1 (maintainer): the aqir tunnel -- a short portal pair through the hill between Ahn'Qiraj and Uldum
    # (Terrain/AqirTunnel.cs places both ends; the hill itself is unchanged)
    # 0.85.5 (maintainer): the ends ARE the map's own assets, like WL's Grim Batol Tunnels -- the crater ramp on the
    # hill's west face (Silithus; stock BRcr variation 1) and the cave in its east face (Uldum; doodad D02O). The two
    # doodads go (terrain/layout_0855.py) and the gates take their models, spots and facings.
    # 0.88.1: left Aqir Tunnel crater (nZvu) and Wailing Caverns cave (nZu2) halved in size
    ("nZvu", "AqirTunnel", "Aqir Tunnel", "阿基尔隧道", "Doodads\\Barrens\\Rocks\\Crator\\Crator1.mdl", 1.1),
    ("nZu1", "AqirTunnelCave", "Aqir Tunnel", "阿基尔隧道", "war3mapImported\\Prop_Cave 2.mdl", 1.4),
    # 0.88.0 / 0.88.1: Wailing Caverns entrance cave near Durotar CP (replaces D02O CN 15757 + D04M CN 3958)
    ("nZu2", "WailingCavernsCave", "Wailing Caverns", "哀嚎洞穴", "war3mapImported\\Prop_Cave 2.mdl", 0.5),
]

# id, constant, name, Chinese name, income, x, y (the 24p map's CP spots where it had one, moved with its dungeon)
CPS = [
    ("nZv0", "Undercity", "Undercity", "幽暗城", 20, -12035, -30167),  # maintainer's spot (0.81.2: 2432 east, 0.81.3: 1536)
    ("nZv1", "EternalPalace", "Eternal Palace", "永恒王宫", 25, 10432, -31040),  # 24p n05Q "Nazjatar"
    ("nZv2", "HeartOfAzeroth", "Heart of Azeroth", "艾泽拉斯之心", 30, 13632, -28928),  # 24p n0A0
    ("nZv3", "LightlessCavern", "Lightless Cavern", "无光洞穴", 15, 16448, -29376),  # 24p n05W
    ("nZv4", "GishanCavern", "Gishan Cavern", "吉山洞穴", 10, 12352, -27392),     # 24p n04E
    # 0.84 (maintainer): the dungeon IS Shadowforge City (its surface building is the entrance) -- its districts
    # 0.86 (maintainer): the Dark Iron's Mercenary Charter -- their Treasury and Siege Foundry (the seat)
    ("nZv5", "DarkIronTreasury", "Dark Iron Treasury", "黑铁宝库", 20, -18432, 22784),  # 24p n0AA "Blackrock Depths"
    ("nZv6", "SiegeFoundry", "Siege Foundry", "攻城铸造厂", 15, -19328, 23936),      # 24p n00P "Molten Core"
    # 0.87 (maintainer): the throne by it is the Dark Iron HQ -- the Throne Room is their seat (was Tavern District)
    ("nZv7", "ThroneRoom", "Throne Room", "王座厅", 10, -15232, 23360),             # 24p n00O "Blackrock Spire"
    # 0.81.2: the Deadmines moved to the north-west corner (terrain/void_layout_0812.py)
    ("nZv8", "Deadmines", "The Deadmines", "死亡矿井", 20, -26176, 21120),       # 24p n078 "Temple of Ahn'Qiraj"
    ("nZv9", "GoblinFoundry", "Goblin Foundry", "地精铸造厂", 10, -28080, 19744),
    ("nZva", "IroncladCove", "Ironclad Cove", "铁甲湾", 15, -25360, 17824),
    # 0.87 (maintainer): the Furbolgs' den behind the Totem Lodge (a Felwood glade copied into the void)
    ("nZve", "TimbermawHold", "Timbermaw Hold", "木喉要塞", 10, -22316, 13560),
    # 0.81.0 Deepholm (by hand until 0.81.2); 0.81.2 (maintainer): the Twilight's Hammer's start CP, Deepholm rebuilt
    # 0.81.3 (maintainer): Deepholm a snake (terrain/void_layout_0813.py) -- the Core in the base, the hills on the ridges
    ("nZvg", "DeepholmCore", "Deepholm Core", "深岩之洲核心", 20, -27116, 180),
    ("nZvh", "TherazanesThrone", "Therazane's Throne", "塞拉赞恩王座", 15, -25266, 4480),
    ("nZvi", "MastersGate", "Masters' Gate", "大师之门", 15, -26926, 5980),
    ("nZvj", "LorthunasGate", "Lorthuna's Gate", "洛苏纳之门", 15, -27636, 8330),  # the Ritual of the Rift needs it
    # 0.81.2: the Nerubian Tunnels (Ahn'Qiraj -> Azjol-Nerub)
    ("nZvk", "KithixsDelve", "Kith'ix's Delve", "基希克斯洞穴", 10, -26620, -17916),
    ("nZvl", "RuinsOfAzjAqir", "Ruins of Azj'Aqir", "阿兹阿基尔废墟", 15, -27050, -25500),
    ("nZvm", "GildedGate", "The Gilded Gate", "镀金之门", 10, -25150, -31250),
    # 0.81.2: Azjol-Nerub (the Spider Kingdom's seat in front of its HQ)
    ("nZvn", "AzjolNerub", "Azjol-Nerub", "艾卓-尼鲁布", 30, AZJOL_SEAT[0], AZJOL_SEAT[1]),
    ("nZvo", "BroodPit", "The Brood Pit", "育雏深坑", 15, -21916, -29716),
    ("nZvp", "HadronoxsLair", "Hadronox's Lair", "哈多诺克斯之巢", 15, -17520, -30252),
    # 0.81.2: the Scarlet island off Northrend
    ("nZvq", "ScarletHarbour", "Scarlet Harbour", "血色港口", 15, -10116, 21912),
    # 0.83.0 (N41): Legion Stronghold CP on Argus (0.86.1 N52: worth 20 gold, won early via QuestLegionStronghold)
    ("nZvt", "LegionStronghold", "Legion Stronghold", "军团要塞", 20, 19904, -24000),
    # 0.85.1 (maintainer): the new layout (terrain/layout_0851.py) -- Ahn'Qiraj's new land south of the Temple, the
    # Echo Isles cluster, Tel'Abim (not dungeons, but one list of the fork's CPs is simpler)
    ("nZvv", "HiveRegal", "Hive'Regal", "雷戈虫巢", 15, -23040, -21632),
    ("nZvw", "HiveZora", "Hive'Zora", "佐拉虫巢", 15, -21120, -22528),
    # round 2 (maintainer): the Echo Isles spread out, Tel'Abim moved north (the hub to Alcaz Isle / Kezan / Zandalar)
    ("nZvx", "SpitescaleCove", "Spitescale Cove", "碎鳞海湾", 10, -5496, -3288),
    ("nZvy", "TelAbim", "Tel'Abim", "泰拉比姆", 10, -4288, -10304),
    # round 2 (maintainer): two area nodes of the graph get their own CP -- the Black Empire's new land (node 267,
    # moved west) and the plateau south of Twilight Landing (node 745). Names: lore spirit, not lore places.
    ("nZvz", "VaultOfYShaarj", "Vault of Y'Shaarj", "亚煞极宝库", 10, -25600, -11550),
    ("nZh9", "TwilightBaseCamp", "Twilight Base Camp", "暮光营地", 10, -22416, -13712),
    # 0.85.3 (maintainer): Theramore needs a CP -- in the town, clear of its preplaced buildings
    ("nZh8", "TheramoreIsle", "Theramore Isle", "塞拉摩岛", 10, -7036, -9308),
    # 0.86.0 (N86a): The Nexus CP (Coldarra, Northrend)
    ("nZh3", "TheNexus", "The Nexus", "魔枢", 15, -9600, 17408),
    # 0.88.0 / 0.88.1: Sulfuron Spire CP (west/left of swSS) + expanded Wailing Caverns 3 spread-out CPs
    ("nZu3", "SulfuronSpire", "Sulfuron Spire", "萨弗隆尖塔", 15, -11648, 4736),
    ("nZu4", "CavernOfMists", "Cavern of Mists", "迷雾洞穴", 10, -22272, 17408),
    ("nZu5", "CragOfTheEverliving", "Crag of the Everliving", "永生峭壁", 15, -22656, 22912),
    ("nZu6", "NaralexsSanctum", "Naralex's Sanctum", "纳拉雷克斯圣所", 15, -20224, 18560),
]


# 0.87: the Exodar's helm -- "Set Course" on WL's Dimensional Generator (n00E, inside the ship): a channel aimed at any
# point; the ship flies to the landing spot nearest to it (ExodarShip.cs). Needs "The Dimensional Ship" (R09A, like the
# generator's portals); 5 minutes cooldown.
SET_COURSE = "AZv0"
GENERATOR = "n00E"


def set_course():
    mods = [
        {"Id": "anam", "Type": 3, "Value": "Set Course"},
        {"Id": "ansf", "Type": 3, "Value": "(Exodar)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNStaffOfTeleportation.blp"},
        {"Id": "ahky", "Type": 3, "Value": "S"},
        {"Id": "aher", "Value": 0}, {"Id": "alev", "Value": 1}, {"Id": "areq", "Type": 3, "Value": "R09A"},
        {"Id": "arac", "Type": 3, "Value": "orc"},
        {"Id": "abpx", "Value": 0}, {"Id": "abpy", "Value": 2},
        {"Id": "aran", "Level": 1, "Type": 2, "Value": 99999},
        {"Id": "acdn", "Level": 1, "Type": 2, "Value": 300},
        {"Id": "Ncl1", "Level": 1, "Type": 2, "Value": 0},
        {"Id": "Ncl2", "Level": 1, "Value": 0},
        {"Id": "Ncl3", "Level": 1, "Value": 1},
        {"Id": "Ncl5", "Level": 1, "Value": 0},
        {"Id": "Ncl6", "Level": 1, "Type": 3, "Value": "blizzard"},
        {"Id": "atp1", "Level": 1, "Type": 3, "Value": "Set Course"},
        {"Id": "aub1", "Level": 1, "Type": 3,
         "Value": "Opens the dimensional navigation chart to set course for one of 9 named regions across Azeroth and Outland. Requires holding the Exodar bridge."},
    ]
    return {"OldId": "ANcl", "NewId": SET_COURSE, "Unk": [0], "Modifications": mods}


def add_to_generator():
    """WL's Dimensional Generator gets Set Course (a [SL] change of WL's object, idempotent)"""
    path = os.path.join(MAP, "UnitData", GENERATOR + ".json")
    d = json.load(open(path, encoding="utf-8-sig"))
    for m in d["Modifications"]:
        if m["Id"] == "uabi":
            parts = [t for t in str(m["Value"]).split(",") if t]
            if SET_COURSE not in parts:
                m["Value"] = ",".join(parts + [SET_COURSE])
    with open(path, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, indent=2, ensure_ascii=False))


def merged_save(path, data):
    """0.81.2: an object file the script owns keeps the fields other scripts or hands added (the script's own win)"""
    if os.path.exists(path):
        old = json.load(open(path, encoding="utf-8-sig"))
        key = lambda m: (m["Id"], m.get("Level"), m.get("Variation"))
        own = {key(m) for m in data["Modifications"]}
        data = dict(data)
        data["Modifications"] = data["Modifications"] + [m for m in old.get("Modifications", []) if key(m) not in own]
    save(path, data)


def save(path, data):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        f.write(json.dumps(data, indent=2, ensure_ascii=False))


def le(code):
    return struct.unpack("<I", code.encode("latin1"))[0]


def be(code):
    return struct.unpack(">I", code.encode("latin1"))[0]


def unit_type(code, name, income):
    # WL's neutral CP (e.g. n024 "Blackrock Depths"), field for field
    return {
        "OldId": "ncop", "NewId": code, "Unk": [0],
        "Modifications": [
            {"Id": "uabi", "Type": 3, "Value": MARKER[income]},
            {"Id": "ucol", "Type": 2, "Value": 0},
            {"Id": "uhos", "Value": 1},
            {"Id": "uhpm", "Value": 5000},
            {"Id": "uhrt", "Type": 3, "Value": "always"},
            {"Id": "utyp", "Type": 3, "Value": "ancient,sapper"},
            {"Id": "upat", "Type": 3, "Value": "PathTextures\\4x4SimpleSolid.tga"},
            {"Id": "ua1b", "Value": -1},
            {"Id": "ua1d", "Value": 1},
            {"Id": "ua1s", "Value": 1},
            {"Id": "uaen", "Value": 1},
            {"Id": "ua1r", "Value": 900},
            {"Id": "uacq", "Type": 2, "Value": 900},
            {"Id": "ua1g", "Type": 3, "Value": "bridge"},
            {"Id": "urac", "Type": 3, "Value": "creeps"},
            {"Id": "unam", "Type": 3, "Value": name},
            {"Id": "ussc", "Type": 1, "Value": 1.5},
            {"Id": "ufma", "Value": 3},
            {"Id": "utub", "Value": CP_TEXT, "Type": 3},
        ],
    }


def gate_type(code, name, model, scale):
    return {
        "OldId": "nwgt", "NewId": code, "Unk": [0],
        "Modifications": [
            {"Id": "umdl", "Type": 3, "Value": model},
            {"Id": "unam", "Type": 3, "Value": name},
            {"Id": "usca", "Type": 1, "Value": scale},
        ],
    }


def zh(code, name):
    return {"OldId": "ncop", "Unk": [0], "Modifications": [{"Id": "unam", "Type": 3, "Value": name}], "NewId": code}


def placed(code, x, y, number):
    return {
        "TypeId": le(code), "Variation": 0, "Position": {"X": x, "Y": y, "Z": 0}, "Rotation": 4.712389,
        "Scale": {"X": 1, "Y": 1, "Z": 1}, "SkinId": le(code), "Flags": 2, "OwnerId": 24, "Unk1": 0, "Unk2": 0,
        "HP": -1, "MP": -1, "MapItemTableId": -1, "ItemTableSets": [], "GoldAmount": 0, "TargetAcquisition": -1,
        "HeroLevel": 1, "HeroStrength": 0, "HeroAgility": 0, "HeroIntelligence": 0, "InventoryData": [],
        "AbilityData": [], "RandomDataMode": -1, "CustomPlayerColorId": -1, "WaygateDestinationRegionId": -1,
        "CreationNumber": number,
    }


def main(check):
    sys.path.insert(0, os.path.join(ROOT, "tools", "shattered-legacies", "ai"))
    import map_query
    problems = []
    for code, _, name, _, income, x, y in CPS:
        if not map_query.area_walkable(x, y, 96):
            problems.append("%s %s: no open ground at %d, %d" % (code, name, x, y))
        if income not in MARKER:
            problems.append("%s: no marker for income %d" % (code, income))
    ours = []
    for f in glob.glob(os.path.join(MAP, "Units", "*.json")):
        if os.path.abspath(f) != os.path.abspath(UNITS):
            ours.extend(json.load(open(f, encoding="utf-8")))
    taken = {u["TypeId"] for u in ours}
    for code, *_ in CPS:
        if le(code) in taken:
            problems.append("%s is preplaced elsewhere" % code)
    print("void-dungeon CPs: %d" % len(CPS))
    for p in problems:
        print("  PROBLEM: " + p)
    if problems or check:
        return 1 if problems else 0

    # 0.81.2: a CP keeps its creation number (new ones get the next free numbers)
    earlier = {u["TypeId"]: u["CreationNumber"] for u in json.load(open(UNITS, encoding="utf-8"))} \
        if os.path.exists(UNITS) else {}
    start = max([u["CreationNumber"] for u in ours] + list(earlier.values())) + 1
    units = []
    for code, const, name, cn, income, x, y in CPS:
        merged_save(os.path.join(MAP, "UnitData", code + ".json"), unit_type(code, name, income))
        merged_save(os.path.join(MAP, "UnitData.zhCN", code + ".json"), zh(code, cn))
        number = earlier.get(le(code))
        if number is None:
            number = start
            start += 1
        units.append(placed(code, x, y, number))
    save(UNITS, units)
    for code, _, name, cn, model, scale in GATES:
        merged_save(os.path.join(MAP, "UnitData", code + ".json"), gate_type(code, name, model, scale))
        zg = zh(code, cn)
        zg["OldId"] = "nwgt"
        merged_save(os.path.join(MAP, "UnitData.zhCN", code + ".json"), zg)
    merged_save(os.path.join(MAP, "AbilityData", SET_COURSE + ".json"), set_course())
    add_to_generator()
    lines = [
        "// <auto-generated>",
        "// Generated by tools/shattered-legacies/content/void_dungeons.py -- DO NOT EDIT, re-run the generator.",
        "// </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Dungeons",
        "{",
        "  // the control points of the void-area dungeons (docs/FEATURES.md, void dungeons): preplaced, Neutral Hostile",
        "  internal static class DungeonObjects",
        "  {",
    ]
    for code, const, name, _, income, x, y in CPS:
        lines.append("    internal const int %s = %d; // %s \"%s\", %d gold, %d, %d" % (const, be(code), code, name, income,
                                                                                    x, y))
    lines.append("")
    lines.append("    // 0.87: the Exodar's Set Course (on the Dimensional Generator)")
    lines.append("    internal const int SetCourse = %d; // %s" % (be(SET_COURSE), SET_COURSE))
    lines.append("")
    lines.append("    // the waygates (stock Waygate, another model)")
    for code, const, name, _, model, scale in GATES:
        lines.append("    internal const int %s = %d; // %s \"%s\"" % (const, be(code), code, name))
    lines += ["  }", "}", ""]
    os.makedirs(os.path.dirname(OUT_CS), exist_ok=True)
    with open(OUT_CS, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print("  written: UnitData/nZv*.json (+ zhCN), Units/Dungeon_ControlPoints.json, Dungeons/DungeonObjects.g.cs")
    return 0


if __name__ == "__main__":
    sys.exit(main("--check" in sys.argv))
