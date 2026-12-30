"""0.88.0: Map objects for Iso'rath tuning, Wailing Caverns (Mutanus, Naralex, Fang of the Dreamer),
Scourge Acherus & 4 Death Knight demi-heroes, Troll regional barracks / tribe units / demi-heroes / 8 Loa Pacts /
Zalazane / Bwonsamdi Spirit, and Bilgewater Ratchet Trading Post.

Usage (repo root):
  python3 tools/shattered-legacies/content/content_0880.py

Writes:
  mapdata/WarcraftLegacies/{UnitData,AbilityData,UpgradeData,ItemData}/... (+ .zhCN)
  src/WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/ZandalariObjectInfo.cs (0.88.0 block)
  src/WarcraftLegacies.Source/ShatteredLegacies/Objects0880.g.cs
"""
import json
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import MAP, ROOT, rewrite, set_mod, write_new  # noqa: E402

BTN = "ReplaceableTextures\\CommandButtons\\"
OUT_CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Objects0880.g.cs")
ZAND_INFO = os.path.join(ROOT, "src", "WarcraftLegacies.Shared", "ShatteredLegacies",
                         "FactionObjectLimits", "ZandalariObjectInfo.cs")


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


def unit_abil(oid, base, name, suffix, icon, bx, by, hotkey, tip, ubs, extra):
    mods = [
        n("aher", 0),
        n("alev", 1),
        s("anam", name),
        s("ansf", suffix),
        s("aart", BTN + icon),
        n("abpx", bx),
        n("abpy", by),
        s("ahky", hotkey),
        s("atp1", tip, lv=1),
        s("aub1", ubs, lv=1),
    ] + extra
    write_new("AbilityData", oid, base, mods)


def passive_loa_abil(oid, base, name, icon, ubs, extra):
    mods = [
        n("aher", 0),
        n("alev", 1),
        s("anam", name),
        s("ansf", "(Loa Pact)"),
        s("aart", BTN + icon),
        n("abpx", 3),
        n("abpy", 1),
        s("atp1", name, lv=1),
        s("aub1", ubs, lv=1),
    ] + extra
    write_new("AbilityData", oid, base, mods)


def demi_hero(oid, base, name, suffix, model, icon, tint, scale, hp, armor, dmg, rng, acq,
              atk_t, missile, spd, abis, gold, tip, ubs, zh, bx=None, by=0, hotkey=None):
    mods = [
        s("unam", name),
        s("unsf", suffix),
        s("umdl", model),
        s("uico", BTN + icon),
        f1("usca", scale),
        f1("ussc", max(1.3, scale * 1.15)),
        n("uclr", tint[0]),
        n("uclg", tint[1]),
        n("uclb", tint[2]),
        n("uhpm", hp),
        f2("uhpr", 2.0),
        n("umpm", 450),
        n("umpi", 300),
        f2("umpr", 1.8),
        n("udef", armor),
        s("udty", "hero"),
        n("ua1b", dmg),
        n("ua1d", 2),
        n("ua1s", 6),
        f2("ua1c", 1.65),
        n("ua1r", rng),
        f2("uacq", acq),
        s("ua1t", "hero"),
        s("ua1w", atk_t),
        s("ua1g", "ground,structure,debris,air,item,ward" if rng > 200 else "ground,structure,debris,item,ward"),
        n("umvs", spd),
        n("ufoo", 0),
        n("ugol", gold),
        n("ulum", 0),
        n("ubld", 25),
        n("ulev", 6),
        s("uabi", abis),
        s("ureq", ""),
        s("utip", tip),
        s("utub", ubs),
    ]
    if bx is not None:
        mods += [n("ubpx", bx), n("ubpy", by)]
    if hotkey:
        mods.append(s("uhot", hotkey))
    if missile:
        mods.append(s("ua1m", missile))
        mods.append(n("ua1z", 1100))
    write_new("UnitData", oid, base, mods, zh)


# ------------------------------------------------------------------ 1. Iso'rath tuning (Item J)
def build_isorath_tuning():
    p = os.path.join(MAP, "UnitData", "UZa9.json")
    def fn(d):
        set_mod(d, "unam", "Iso'rath", typ=3)
        set_mod(d, "ua1c", 4.5, typ=2)
        set_mod(d, "ua1b", 55)
    rewrite(p, fn)


# ------------------------------------------------------------------ 2. Wailing Caverns (Mutanus, Naralex, Fang)
def build_wailing_caverns():
    # nZu7: Mutanus the Devourer
    write_new("UnitData", "nZu7", "nmrr", [
        s("unam", "Mutanus the Devourer"),
        s("unsf", "(Wailing Caverns Boss)"),
        s("umdl", "units\\creeps\\MurlocMutant\\MurlocMutant"),
        s("uico", BTN + "BTNMurlocMutant.blp"),
        f1("usca", 2.0),
        f1("ussc", 2.2),
        n("uclr", 155),
        n("uclg", 230),
        n("uclb", 145),
        n("uhpm", 3600),
        f2("uhpr", 3.0),
        n("umpm", 400),
        n("umpi", 400),
        f2("umpr", 1.5),
        n("udef", 8),
        s("udty", "hero"),
        n("ua1b", 70),
        n("ua1d", 2),
        n("ua1s", 8),
        f2("ua1c", 1.7),
        s("ua1t", "chaos"),
        n("umvs", 285),
        n("ulev", 10),
        n("ufoo", 0),
        s("uabi", "ACtc,ACbh,ACct"),
        s("urac", "creeps"),
        s("utip", "Mutanus the Devourer"),
        s("utub", "A nightmare-warped murloc horror consuming Naralex's Emerald Dream inside the Wailing Caverns. Drops the Fang of the Dreamer."),
    ], "吞噬者穆坦努斯")

    # nZu8: Naralex (sleeping druid in Naralex's Sanctum)
    write_new("UnitData", "nZu8", "edot", [
        s("unam", "Naralex"),
        s("unsf", "(Wailing Caverns)"),
        s("umdl", "units\\nightelf\\DruidoftheTalon\\DruidoftheTalon"),
        s("uico", BTN + "BTNDruidOfTheTalon.blp"),
        f1("usca", 1.3),
        n("uhpm", 1200),
        n("umvs", 0),
        n("ufoo", 0),
        s("uabi", "Avul"),
        s("urac", "nightelf"),
        s("utip", "Naralex"),
        s("utub", "Archdruid of the Fang, trapped in an Emerald Nightmare within the Wailing Caverns."),
    ], "纳拉雷克斯")

    # IZa4: Fang of the Dreamer (+4 all stats, +2 HP/s regen)
    write_new("ItemData", "IZa4", "ckng", [
        s("iabi", "AIx4,Arel"),
        n("idrp", 1),
        n("igol", 0),
        n("ihtp", 500000),
        n("ilum", 0),
        n("ipaw", 0),
        n("iusa", 0),
        s("iico", BTN + "BTNAmuletOftheWild.blp"),
        s("unam", "Fang of the Dreamer"),
        s("utip", "Fang of the Dreamer"),
        s("ides", "Increases all attributes by 4 and hit point regeneration by 2 per second."),
        s("utub", "|cffff8c00Artifact|r|nIncreases Strength, Agility, and Intelligence by 4 and grants +2 hit points per second regeneration.|n|cffffcc00Lore|r|n|cffffdeadWrested from the nightmare beast Mutanus inside the Wailing Caverns.|r"),
    ], "梦境之牙")


# ------------------------------------------------------------------ 3. Scourge Acherus uZo1 + 4 DK Demi-Heroes uZo2..uZo5
def build_scourge_dks():
    # Thassarian (Frost): Frost Nova AZd2, Frost Armor AZd3, Chilling Presence AZd4
    unit_abil("AZd2", "ACfn", "Frost Nova", "(Thassarian)", "BTNGlacier.blp", 0, 2, "Q",
              "Frost Nova [|cffffcc00Q|r]",
              "Blasts an enemy unit with frost for 125 target damage and 100 area damage, chilling nearby foes for 4 seconds.",
              [f2("Ufn1", 100.0, lv=1, ptr=1), f2("Ufn2", 125.0, lv=1, ptr=2), f2("Ufn5", 600.0, lv=1, ptr=5),
               f2("acdn", 9.0, lv=1), n("amcs", 110, lv=1), f2("adur", 4.0, lv=1), f2("ahdu", 2.5, lv=1),
               f2("aare", 220.0, lv=1), f2("aran", 700.0, lv=1)])
    unit_abil("AZd3", "AUfu", "Frost Armor", "(Thassarian)", "BTNFrostArmor.blp", 1, 2, "W",
              "Frost Armor [|cffffcc00W|r]",
              "Encases a friendly unit in frost for 45 seconds, adding 6 armor and slowing melee attackers for 4 seconds.",
              [f2("Ufa1", 45.0, lv=1, ptr=1), f2("Ufa2", 6.0, lv=1, ptr=2),
               f2("acdn", 4.0, lv=1), n("amcs", 40, lv=1), f2("adur", 4.0, lv=1), f2("ahdu", 2.5, lv=1),
               f2("aran", 800.0, lv=1)])
    unit_abil("AZd4", "Aasl", "Chilling Presence", "(Thassarian)", "BTNFrostBolt.blp", 2, 2, "E",
              "Chilling Presence",
              "Radiates bitter Icecrown cold, slowing nearby enemy movement speed by 20% and attack speed by 10%.",
              [f2("Slo1", -0.20, lv=1, ptr=1), f2("Slo2", -0.10, lv=1, ptr=2), n("Slo3", 0, lv=1, ptr=3),
               f2("aare", 450.0, lv=1), s("atar", "air,enemies,ground,organic", lv=1)])

    # Koltira Deathweaver (Unholy): Death Coil AZd5, Unholy Aura AZd6, Raise Dead AZd7
    unit_abil("AZd5", "ACdc", "Death Coil", "(Koltira)", "BTNDeathCoil.blp", 0, 2, "Q",
              "Death Coil [|cffffcc00Q|r]",
              "Launches a coil of unholy energy that deals 325 damage to an enemy living unit or heals a friendly undead unit.",
              [f2("Udc1", 325.0, lv=1, ptr=1), f2("acdn", 7.0, lv=1), n("amcs", 75, lv=1), f2("aran", 800.0, lv=1)])
    unit_abil("AZd6", "ACua", "Unholy Aura", "(Koltira)", "BTNUnholyAura.blp", 1, 2, "W",
              "Unholy Aura",
              "Increases nearby friendly units' movement speed by 15% and hit point regeneration by 1.5 per second.",
              [f2("Uau1", 0.15, lv=1, ptr=1), f2("Uau2", 1.5, lv=1, ptr=2), n("Uau3", 0, lv=1, ptr=3),
               f2("aare", 750.0, lv=1)])
    unit_abil("AZd7", "ACrd", "Raise Dead", "(Koltira)", "BTNRaiseDead.blp", 2, 2, "E",
              "Raise Dead [|cffffcc00E|r]",
              "Raises 2 Skeletal Warriors from a nearby corpse to fight for 40 seconds.",
              [n("Rai1", 2, lv=1, ptr=1), n("Rai2", 0, lv=1, ptr=2), s("Rai3", "uske", lv=1),
               s("Rai4", "uske", lv=1), s("Raiu", "uske", lv=1), f2("acdn", 10.0, lv=1), n("amcs", 75, lv=1),
               f2("adur", 40.0, lv=1), f2("ahdu", 40.0, lv=1), f2("aran", 800.0, lv=1)])

    # Thoras Trollbane (Plate): Taunt AZd8, Spiked Carapace AZd9, Devotion Aura AZda
    unit_abil("AZd8", "Atau", "Taunt", "(Thoras)", "BTNTaunt.blp", 0, 2, "Q",
              "Taunt [|cffffcc00Q|r]",
              "Forces up to 10 nearby enemy units to attack Thoras Trollbane.",
              [n("Tau1", 10, lv=1, ptr=1), n("Tau2", 0, lv=1, ptr=2), n("Tau3", 0, lv=1, ptr=3),
               n("Tau4", 1, lv=1, ptr=4), f2("Tau5", 3.0, lv=1, ptr=5),
               f2("acdn", 14.0, lv=1), n("amcs", 0, lv=1), f2("aare", 450.0, lv=1)])
    unit_abil("AZd9", "AUts", "Spiked Carapace", "(Thoras)", "BTNThornShield.blp", 1, 2, "W",
              "Spiked Carapace",
              "Reinforces Thoras's runeblade plate, granting 5 bonus armor and returning 25% of melee damage to attackers.",
              [f2("Uts1", 0.25, lv=1, ptr=1), f2("Uts2", 1.0, lv=1, ptr=2), f2("Uts3", 5.0, lv=1, ptr=3)])
    unit_abil("AZda", "ACav", "Devotion Aura", "(Thoras)", "BTNDevotion.blp", 2, 2, "E",
              "Devotion Aura",
              "Grants 3 bonus armor to nearby friendly units.",
              [f2("Had1", 3.0, lv=1, ptr=1), n("Had2", 0, lv=1, ptr=2), f2("aare", 750.0, lv=1)])

    # Nazgrim (Blood): Life Drain AZdb, Vampiric Aura AZdc, Blood Fury AZdd (self-only Bloodlust)
    unit_abil("AZdb", "ANdr", "Life Drain", "(Nazgrim)", "BTNLifeDrain.blp", 0, 2, "Q",
              "Life Drain [|cffffcc00Q|r]",
              "Channels blood magic to drain 45 hit points per second from a target enemy for 6 seconds.",
              [f2("Ndr1", 45.0, lv=1, ptr=1), f2("Ndr2", 0.0, lv=1, ptr=2), f2("Ndr3", 0.25, lv=1, ptr=3),
               f2("Ndr4", 0.0, lv=1, ptr=4), f2("Ndr5", 0.0, lv=1, ptr=5),
               f2("Ndr6", 0.0, lv=1, ptr=6), f2("Ndr7", 0.0, lv=1, ptr=7),
               f2("Ndr8", 0.0, lv=1, ptr=8), f2("Ndr9", 0.0, lv=1, ptr=9),
               f2("acdn", 12.0, lv=1), n("amcs", 75, lv=1), f2("adur", 6.0, lv=1), f2("ahdu", 6.0, lv=1),
               f2("aran", 600.0, lv=1)])
    unit_abil("AZdc", "ACvp", "Vampiric Aura", "(Nazgrim)", "BTNVampiricAura.blp", 1, 2, "W",
              "Vampiric Aura",
              "Nearby friendly melee units recover 20% of their attack damage as hit points.",
              [f2("Uav1", 0.20, lv=1, ptr=1), f2("aare", 750.0, lv=1)])
    unit_abil("AZdd", "Ablo", "Blood Fury", "(Nazgrim)", "BTNBloodLust.blp", 2, 2, "E",
              "Blood Fury [|cffffcc00E|r]",
              "Surges with bloodlust for 30 seconds, increasing Nazgrim's own attack speed by 40% and movement speed by 20%.",
              [f2("Blo1", 0.40, lv=1, ptr=1), f2("Blo2", 0.20, lv=1, ptr=2), f2("Blo3", 0.15, lv=1, ptr=3),
               s("atar", "self", lv=1), f2("acdn", 18.0, lv=1), n("amcs", 50, lv=1),
               f2("adur", 30.0, lv=1), f2("ahdu", 30.0, lv=1)])

    # uZo1: Scourge Acherus: The Ebon Hold (trains demi-heroes uZo2..uZo5)
    write_new("UnitData", "uZo1", "uaod", [
        s("unam", "Acherus: The Ebon Hold"),
        s("unsf", "(Scourge)"),
        s("utra", "uZo2,uZo3,uZo4,uZo5"),
        s("ures", ""),
        s("uabi", ""),
        n("ufma", 0),
        n("ugol", 0),
        n("ulum", 0),
        f1("usca", 1.2),
        s("upap", "unwalkable"),
        s("utub", "The floating necropolis of the Lich King's death knights. Trains Thassarian and unlocks Koltira, Thoras, and Nazgrim through Scourge war deeds."),
    ], "阿彻鲁斯：黑锋要塞")

    dk_mdl = "units\\undead\\HeroDeathKnight\\HeroDeathKnight"
    demi_hero("uZo2", "uabo", "Thassarian", "(Scourge Death Knight)", dk_mdl, "BTNHeroDeathKnight.blp",
              (170, 210, 255), 1.05, 1950, 6, 48, 128, 600.0, "normal", "", 305, "AZd2,AZd3,AZd4", 150,
              "Train Thassarian [|cffffcc00Q|r]",
              "Frost Death Knight champion of Acherus. Wields Frost Nova, Frost Armor, and Chilling Presence. Limit 1.",
              "萨萨里安", bx=0, by=0, hotkey="Q")
    demi_hero("uZo3", "uabo", "Koltira Deathweaver", "(Scourge Death Knight)", dk_mdl, "BTNDeathPact.blp",
              (140, 255, 140), 1.05, 1900, 6, 46, 128, 600.0, "normal", "", 305, "AZd5,AZd6,AZd7", 150,
              "Train Koltira Deathweaver [|cffffcc00W|r]",
              "Unholy Death Knight raised at the Scarlet Enclave. Wields Death Coil, Unholy Aura, and Raise Dead. Limit 1.",
              "库尔迪拉·织亡者", bx=1, by=0, hotkey="W")
    demi_hero("uZo4", "uabo", "Thoras Trollbane", "(Scourge Death Knight)", dk_mdl, "BTNArthas.blp",
              (200, 200, 200), 1.12, 2200, 8, 50, 128, 600.0, "normal", "", 300, "AZd8,AZd9,AZda", 150,
              "Train Thoras Trollbane [|cffffcc00E|r]",
              "Fallen king of Stromgarde clad in runed plate. Wields Taunt, Spiked Carapace, and Devotion Aura. Limit 1.",
              "索拉斯·托尔贝恩", bx=2, by=0, hotkey="E")
    demi_hero("uZo5", "uabo", "Nazgrim", "(Scourge Death Knight)", "war3mapImported\\DeathSeerV1_03.mdl",
              "BTNChaosWarlord.blp", (255, 220, 220), 1.22, 2100, 7, 54, 128, 600.0, "normal", "", 305,
              "AZdb,AZdc,AZdd", 150, "Train Nazgrim [|cffffcc00R|r]",
              "Fallen Horde general reborn in blood magic. Wields Life Drain, Vampiric Aura, and Blood Fury. Limit 1.",
              "纳兹戈林", bx=3, by=0, hotkey="R")


# ------------------------------------------------------------------ 4. Troll Rework: Barracks, Units, Demi-Heroes, Loa Pacts
def build_troll_rework():
    # 4 Unbuildable Regional Barracks (oZoi, oZoj, oZxk, oZxl)
    barracks = [
        ("oZoi", "Amani War Hall", "(Zul'Aman)", "buildings\\other\\ForestTrollHut1\\ForestTrollHut1.mdl",
         "BTNForestTrollHut1.blp", (255, 255, 255), 1.35, "oZxm,oZxn,oZxu",
         "Regional Amani barracks in Zul'Aman. Trains Amani Berserkers, Amani Shadow Priests, and Zul'jin.", "阿曼尼战争大厅"),
        ("oZoj", "Drakkari Shrine", "(Zul'Drak)", "war3mapImported\\SpiritLodgeGurubashiV1_01.mdl",
         "BTNSpiritLodge.blp", (170, 220, 255), 1.1, "oZxo,oZxp,oZxv",
         "Regional Drakkari barracks in Zul'Drak. Trains Ice Troll Berserkers, Ice Troll Priests, and Drakuru.", "达卡莱圣坛"),
        ("oZxk", "Sandfury Outpost", "(Zul'Farrak)", "war3mapImported\\BarracksGurubashiV1_01.mdl",
         "BTNBarracks.blp", (255, 225, 165), 1.1, "oZxq,oZxr,oZxw",
         "Regional Sandfury barracks in Zul'Farrak. Trains Sandfury Axe Throwers, Sandfury Soul Eaters, and Ukorz Sandscalp.", "沙怒前哨"),
        ("oZxl", "Gurubashi Temple", "(Zul'Gurub)", "war3mapImported\\BarracksGurubashiV1_01.mdl",
         "BTNBarracks.blp", (205, 255, 185), 1.15, "oZxs,oZxt,oZxx",
         "Regional Gurubashi barracks in Zul'Gurub. Trains Gurubashi Berserkers, Hakkari Blood Priests, and Jin'do the Hexxer.", "古拉巴什神庙"),
    ]
    for oid, name, suf, mdl, icon, tint, sc, utra, ubs, zh in barracks:
        write_new("UnitData", oid, "obar", [
            s("unam", name),
            s("unsf", suf),
            s("umdl", mdl),
            s("uico", BTN + icon),
            f1("usca", sc),
            n("uclr", tint[0]),
            n("uclg", tint[1]),
            n("uclb", tint[2]),
            n("uhpm", 1800),
            n("udef", 5),
            n("ugol", 0),
            n("ulum", 0),
            n("ufoo", 0),
            s("utra", utra),
            s("ures", ""),
            s("uabi", ""),
            s("urac", "orc"),
            s("upap", "unwalkable"),
            s("utip", name),
            s("utub", ubs),
        ], zh)

    # 8 Exclusive Tribe Units (oZxm..oZxt)
    tribe_units = [
        ("oZxm", "nftb", "Amani Berserker", "(Amani)", "units\\creeps\\ForestTroll\\ForestTroll",
         "BTNForestTroll.blp", (255, 255, 255), 1.05, 680, 2, 28, 450, "Absk", 24, 2, 0, 0,
         "Train Amani Berserker", "Fierce forest troll axe thrower trained only at Zul'Aman. Can trigger Berserk.", "阿曼尼狂战士"),
        ("oZxn", "nfsp", "Amani Shadow Priest", "(Amani)", "units\\creeps\\ForestTrollShadowPriest\\ForestTrollShadowPriest",
         "BTNForestTrollShadowPriest.blp", (255, 255, 255), 1.05, 480, 1, 16, 550, "Ahea,ACcs", 24, 2, 1, 0,
         "Train Amani Shadow Priest", "Amani mystic trained only at Zul'Aman. Casts Heal and Curse.", "阿曼尼暗影牧师"),
        ("oZxo", "nits", "Ice Troll Berserker", "(Drakkari)", "units\\creeps\\IceTroll\\IceTroll",
         "BTNIceTrollBeserker.blp", (255, 255, 255), 1.05, 700, 2, 29, 450, "ACcw", 25, 2, 0, 0,
         "Train Ice Troll Berserker", "Hardy Northrend axe thrower trained only at Zul'Drak. Launches chilling Cold Arrows.", "冰巨魔狂战士"),
        ("oZxp", "nitp", "Ice Troll Priest", "(Drakkari)", "units\\creeps\\IceTrollShadowPriest\\IceTrollShadowPriest",
         "BTNIceTrollShadowPriest.blp", (255, 255, 255), 1.05, 480, 1, 16, 550, "Ahea,ACfu", 24, 2, 1, 0,
         "Train Ice Troll Priest", "Drakkari frost priest trained only at Zul'Drak. Casts Heal and Frost Armor.", "冰巨魔牧师"),
        ("oZxq", "ndtb", "Sandfury Axe Thrower", "(Sandfury)", "units\\creeps\\DarkTroll\\DarkTroll",
         "BTNDarkTroll.blp", (255, 235, 195), 1.05, 660, 2, 30, 500, "ACen", 24, 2, 0, 0,
         "Train Sandfury Axe Thrower", "Desert troll hunter trained only at Zul'Farrak. Can Ensnare enemies.", "沙怒掷斧手"),
        ("oZxr", "ndtp", "Sandfury Soul Eater", "(Sandfury)", "units\\creeps\\DarkTrollShadowPriest\\DarkTrollShadowPriest",
         "BTNDarkTrollShadowPriest.blp", (255, 230, 190), 1.05, 500, 1, 18, 550, "ACdr,ACcs", 25, 2, 1, 0,
         "Train Sandfury Soul Eater", "Dark desert caster trained only at Zul'Farrak. Casts Life Drain and Curse.", "沙怒噬魂者"),
        ("oZxs", "otbk", "Gurubashi Berserker", "(Gurubashi)", "units\\orc\\HeadHunter\\HeadHunter",
         "BTNHeadHunterBerserker.blp", (190, 240, 170), 1.1, 720, 3, 30, 450, "Absk", 26, 2, 0, 0,
         "Train Gurubashi Berserker", "Jungle veteran trained only at Zul'Gurub. Strikes swiftly with Berserk.", "古拉巴什狂战士"),
        ("oZxt", "nfsh", "Hakkari Blood Priest", "(Gurubashi)", "units\\creeps\\ForestTrollShadowPriest\\ForestTrollShadowPriest",
         "BTNForestTrollShadowPriest.blp", (255, 155, 155), 1.1, 520, 1, 19, 550, "Ablo,Ahea", 26, 2, 1, 0,
         "Train Hakkari Blood Priest", "Blood-sworn Gurubashi priest trained only at Zul'Gurub. Casts Bloodlust and Heal.", "哈卡莱鲜血牧师"),
    ]
    for oid, base, name, suf, mdl, icon, tint, sc, hp, armor, dmg, rng, abis, gold, food, bx, by, tip, ubs, zh in tribe_units:
        write_new("UnitData", oid, base, [
            s("unam", name),
            s("unsf", suf),
            s("umdl", mdl),
            s("uico", BTN + icon),
            f1("usca", sc),
            n("uclr", tint[0]),
            n("uclg", tint[1]),
            n("uclb", tint[2]),
            n("uhpm", hp),
            n("udef", armor),
            n("ua1b", dmg),
            n("ua1r", rng),
            f2("uacq", max(600.0, float(rng + 150))),
            n("ugol", gold),
            n("ulum", 0),
            n("ufoo", food),
            n("ubld", 14),
            n("ubpx", bx),
            n("ubpy", by),
            s("uabi", abis),
            s("ureq", ""),
            s("urac", "orc"),
            s("utip", tip),
            s("utub", ubs),
        ], zh)

    # 4 Tribe Demi-Hero Abilities (AZde..AZdp)
    # Zul'jin (Amani)
    unit_abil("AZde", "Ablo", "Amani Fury", "(Zul'jin)", "BTNBloodLust.blp", 0, 2, "Q",
              "Amani Fury [|cffffcc00Q|r]",
              "Enrages Zul'jin for 25 seconds, increasing his own attack speed by 35% and movement speed by 15%.",
              [f2("Blo1", 0.35, lv=1, ptr=1), f2("Blo2", 0.15, lv=1, ptr=2), f2("Blo3", 0.12, lv=1, ptr=3),
               s("atar", "self", lv=1), f2("acdn", 18.0, lv=1), n("amcs", 45, lv=1),
               f2("adur", 25.0, lv=1), f2("ahdu", 25.0, lv=1)])
    unit_abil("AZdf", "ACct", "Severing Throw", "(Zul'jin)", "BTNCriticalStrike.blp", 1, 2, "W",
              "Severing Throw",
              "Gives Zul'jin a 20% chance on attack to deal 2.2x damage.",
              [f2("Ocr1", 20.0, lv=1, ptr=1), f2("Ocr2", 2.2, lv=1, ptr=2), f2("Ocr3", 0.0, lv=1, ptr=3)])
    unit_abil("AZdg", "ACsh", "Whirling Axes", "(Zul'jin)", "BTNShockWave.blp", 2, 2, "E",
              "Whirling Axes [|cffffcc00E|r]",
              "Hurls twin spinning axes in a line, dealing 180 damage to all enemy ground units struck.",
              [f2("Osh1", 180.0, lv=1, ptr=1), f2("Osh2", 1800.0, lv=1, ptr=2),
               f2("Osh3", 800.0, lv=1, ptr=3), f2("Osh4", 150.0, lv=1, ptr=4),
               f2("acdn", 10.0, lv=1), n("amcs", 90, lv=1), f2("aran", 700.0, lv=1)])

    # Drakuru (Drakkari)
    unit_abil("AZdh", "ACfn", "Blighted Frost Nova", "(Drakuru)", "BTNGlacier.blp", 0, 2, "Q",
              "Blighted Frost Nova [|cffffcc00Q|r]",
              "Blasts a target enemy for 110 damage and 90 area frost damage, slowing nearby enemies for 4 seconds.",
              [f2("Ufn1", 90.0, lv=1, ptr=1), f2("Ufn2", 110.0, lv=1, ptr=2), f2("Ufn5", 540.0, lv=1, ptr=5),
               f2("acdn", 10.0, lv=1), n("amcs", 100, lv=1), f2("adur", 4.0, lv=1), f2("ahdu", 2.5, lv=1),
               f2("aare", 220.0, lv=1), f2("aran", 700.0, lv=1)])
    unit_abil("AZdi", "ACdc", "Drakkari Death Coil", "(Drakuru)", "BTNDeathCoil.blp", 1, 2, "W",
              "Drakkari Death Coil [|cffffcc00W|r]",
              "Fires a bolt of necrotic frost dealing 280 damage to an enemy or healing a friendly undead target.",
              [f2("Udc1", 280.0, lv=1, ptr=1), f2("acdn", 8.0, lv=1), n("amcs", 75, lv=1), f2("aran", 750.0, lv=1)])
    unit_abil("AZdj", "AUfu", "Chill of Zul'Drak", "(Drakuru)", "BTNFrostArmor.blp", 2, 2, "E",
              "Chill of Zul'Drak [|cffffcc00E|r]",
              "Wards an ally in ice for 40 seconds, granting 5 armor and chilling melee attackers.",
              [f2("Ufa1", 40.0, lv=1, ptr=1), f2("Ufa2", 5.0, lv=1, ptr=2),
               f2("acdn", 4.0, lv=1), n("amcs", 40, lv=1), f2("adur", 4.0, lv=1), f2("ahdu", 2.5, lv=1),
               f2("aran", 750.0, lv=1)])

    # Ukorz Sandscalp (Sandfury)
    unit_abil("AZdk", "ACtc", "Sandstorm Clap", "(Ukorz)", "BTNThunderClap.blp", 0, 2, "Q",
              "Sandstorm Clap [|cffffcc00Q|r]",
              "Slams the desert floor, dealing 140 damage and slowing nearby enemies by 35% for 4 seconds.",
              [f2("Ctc1", 140.0, lv=1, ptr=1), f2("Ctc2", 0.0, lv=1, ptr=2),
               f2("Ctc3", 0.35, lv=1, ptr=3), f2("Ctc4", 0.35, lv=1, ptr=4),
               f2("acdn", 10.0, lv=1), n("amcs", 80, lv=1), f2("adur", 4.0, lv=1), f2("ahdu", 2.0, lv=1),
               f2("aare", 300.0, lv=1)])
    unit_abil("AZdl", "ACav", "Desert Resilience", "(Ukorz)", "BTNDevotion.blp", 1, 2, "W",
              "Desert Resilience",
              "Grants 3 bonus armor to nearby allied units.",
              [f2("Had1", 3.0, lv=1, ptr=1), n("Had2", 0, lv=1, ptr=2), f2("aare", 700.0, lv=1)])
    unit_abil("AZdm", "ACbh", "Crushing Blow", "(Ukorz)", "BTNBash.blp", 2, 2, "E",
              "Crushing Blow",
              "Gives a 20% chance on attack to deal 35 bonus damage and stun the target for 1.5 seconds.",
              [f2("Hbh1", 20.0, lv=1, ptr=1), f2("Hbh2", 0.0, lv=1, ptr=2), f2("Hbh3", 35.0, lv=1, ptr=3),
               f2("adur", 1.5, lv=1), f2("ahdu", 1.0, lv=1)])

    # Jin'do the Hexxer (Gurubashi)
    unit_abil("AZdn", "AChx", "Hex", "(Jin'do)", "BTNHex.blp", 0, 2, "Q",
              "Hex [|cffffcc00Q|r]",
              "Transforms an enemy unit into a helpless critter for 6 seconds (3 seconds on heroes).",
              [n("Ply1", 99, lv=1, ptr=1), f2("acdn", 14.0, lv=1), n("amcs", 85, lv=1),
               f2("adur", 6.0, lv=1), f2("ahdu", 3.0, lv=1), f2("aran", 700.0, lv=1)])
    unit_abil("AZdo", "AChw", "Healing Ward", "(Jin'do)", "BTNHealingWard.blp", 1, 2, "W",
              "Healing Ward [|cffffcc00W|r]",
              "Summons an immovable voodoo ward that restores nearby allies' hit points for 25 seconds.",
              [s("hwdu", "ohwd", lv=1), f2("acdn", 25.0, lv=1), n("amcs", 110, lv=1),
               f2("adur", 25.0, lv=1), f2("ahdu", 25.0, lv=1), f2("aran", 500.0, lv=1)])
    unit_abil("AZdp", "ACcl", "Shadow Bolt", "(Jin'do)", "BTNChainLightning.blp", 2, 2, "E",
              "Shadow Bolt [|cffffcc00E|r]",
              "Unleashes a dark lightning bolt dealing 140 damage and leaping across up to 4 enemy targets.",
              [f2("Ocl1", 140.0, lv=1, ptr=1), n("Ocl2", 4, lv=1, ptr=2), f2("Ocl3", 0.20, lv=1, ptr=3),
               f2("acdn", 11.0, lv=1), n("amcs", 95, lv=1), f2("aran", 700.0, lv=1)])

    # 4 Tribe Demi-Heroes (oZxu..oZxx)
    axe_m = "Abilities\\Weapons\\TrollAxeMissile\\TrollAxeMissile.mdl"
    shadow_m = "Abilities\\Weapons\\WitchDoctorMissile\\WitchDoctorMissile.mdl"
    demi_hero("oZxu", "nftb", "Zul'jin", "(Amani Champion)", "Zuljin_OneArmed.mdl",
              "BTNForestTrollTrapper.blp", (255, 255, 255), 1.25, 1950, 6, 52, 450, 650.0, "missile", axe_m, 310,
              "AZde,AZdf,AZdg", 150, "Train Zul'jin",
              "Legendary warlord of the Amani tribe, trained at Zul'Aman. Wields Amani Fury, Severing Throw, and Whirling Axes. Limit 1.",
              "祖尔金")
    demi_hero("oZxv", "nitp", "Drakuru", "(Drakkari Champion)", "units\\creeps\\IceTrollShadowPriest\\IceTrollShadowPriest.mdl",
              "BTNIceTrollShadowPriest.blp", (200, 235, 255), 1.3, 1850, 6, 44, 550, 700.0, "missile", shadow_m, 295,
              "AZdh,AZdi,AZdj", 150, "Train Drakuru",
              "Cunning ice troll champion of Zul'Drak. Wields Blighted Frost Nova, Drakkari Death Coil, and Chill of Zul'Drak. Limit 1.",
              "达库鲁")
    demi_hero("oZxw", "ndtb", "Ukorz Sandscalp", "(Sandfury Champion)", "units\\creeps\\DarkTroll\\DarkTroll.mdl",
              "BTNDarkTroll.blp", (255, 225, 185), 1.35, 2050, 7, 50, 128, 600.0, "normal", "", 300,
              "AZdk,AZdl,AZdm", 150, "Train Ukorz Sandscalp",
              "Sandfury chieftain of Zul'Farrak. Wields Sandstorm Clap, Desert Resilience, and Crushing Blow. Limit 1.",
              "乌克兹·沙顶")
    demi_hero("oZxx", "nfsh", "Jin'do the Hexxer", "(Gurubashi Champion)", "Troll MageMask.mdl",
              "BTNShadowHunter.blp", (255, 255, 255), 1.28, 1850, 5, 42, 550, 700.0, "missile", shadow_m, 295,
              "AZdn,AZdo,AZdp", 150, "Train Jin'do the Hexxer",
              "High hexxer of Zul'Gurub. Wields Hex, Healing Ward, and Shadow Bolt. Limit 1.",
              "妖术师金度")

    # Supporting Troll units: Bwonsamdi Spirit oZxy + Zalazane oZxz
    write_new("UnitData", "oZxy", "uske", [
        s("unam", "Bwonsamdi Spirit"),
        s("unsf", "(Loa Pact)"),
        s("umdl", "units\\orc\\SpiritWalker\\SpiritWalker"),
        s("uico", BTN + "BTNSpiritWalker.blp"),
        f1("usca", 0.9),
        n("uclr", 110),
        n("uclg", 230),
        n("uclb", 255),
        n("uhpm", 260),
        n("udef", 1),
        n("ua1b", 18),
        n("umvs", 300),
        n("ufoo", 0),
        n("ugol", 0),
        s("uabi", ""),
        s("urac", "orc"),
        s("utip", "Bwonsamdi Spirit"),
        s("utub", "A fleeting troll shade summoned by the Pact of Bwonsamdi to fight briefly after death."),
    ], "邦桑迪之灵")

    write_new("UnitData", "oZxz", "odoc", [
        s("unam", "Zalazane"),
        s("unsf", "(Echo Isles Boss)"),
        s("umdl", "units\\creeps\\DarkTrollShadowPriest\\DarkTrollShadowPriest"),
        s("uico", BTN + "BTNWitchDoctor.blp"),
        f1("usca", 1.55),
        f1("ussc", 1.7),
        n("uclr", 155),
        n("uclg", 130),
        n("uclb", 225),
        n("uhpm", 1450),
        f2("uhpr", 2.0),
        n("umpm", 400),
        n("umpi", 400),
        f2("umpr", 1.5),
        n("udef", 4),
        s("udty", "hero"),
        n("ua1b", 38),
        n("ua1r", 550),
        n("ulev", 6),
        n("ufoo", 0),
        s("uabi", "AChx,ACcs,AChw"),
        s("urac", "creeps"),
        s("utip", "Zalazane"),
        s("utub", "Mad Darkspear witch doctor who enslaved the Echo Isles with dark voodoo."),
    ], "扎拉赞恩")

    # 7 Passive Loa Pact Unit Buff Abilities (AZdq..AZdw) -- tuned to ~5%-10% power
    passive_loa_abil("AZdq", "SCae", "Pact of Gonk", "BTNRaider.blp",
                     "Loa of Shapes: increases movement speed by 8% and attack speed by 5%.",
                     [f2("Oae1", 0.08, lv=1, ptr=1), f2("Oae2", 0.05, lv=1, ptr=2),
                      f2("aare", 1.0, lv=1), s("atar", "self", lv=1)])
    passive_loa_abil("AZdr", "Arel", "Pact of the Bear", "BTNBearForm.blp",
                     "Amani Bear Loa: regenerates 2 additional hit points per second.",
                     [n("Ihpr", 2, lv=1, ptr=1)])
    passive_loa_abil("AZds", "AIsx", "Pact of the Eagle", "BTNWindSerpent.blp",
                     "Amani Eagle Loa: increases attack speed by 10%.",
                     [f2("Isx1", 0.10, lv=1, ptr=1)])
    passive_loa_abil("AZdt", "ACct", "Pact of the Lynx", "BTNProwl.blp",
                     "Amani Lynx Loa: grants a 10% chance on attack to deal 1.5x critical damage.",
                     [f2("Ocr1", 10.0, lv=1, ptr=1), f2("Ocr2", 1.5, lv=1, ptr=2), f2("Ocr3", 0.0, lv=1, ptr=3)])
    passive_loa_abil("AZdu", "Aspo", "Pact of the Drakkari", "BTNFrost.blp",
                     "Drakkari Frost Loa: attacks chill enemies for 3 seconds, slowing movement and attack speed by 10%.",
                     [f2("Spo1", 0.0, lv=1, ptr=1), f2("Spo2", 0.10, lv=1, ptr=2),
                      f2("Spo3", 0.10, lv=1, ptr=3), n("Spo4", 1, lv=1, ptr=4),
                      f2("adur", 3.0, lv=1), f2("ahdu", 2.0, lv=1)])
    passive_loa_abil("AZdv", "AId1", "Pact of the Sandfury", "BTNSteelArmor.blp",
                     "Sandfury Earth Loa: grants 2 bonus armor.",
                     [n("Idef", 2, lv=1, ptr=1)])
    passive_loa_abil("AZdw", "AIva", "Pact of Hakkar", "BTNVampiricAura.blp",
                     "Gurubashi Blood Loa: restores 8% of melee attack damage as hit points.",
                     [f2("Ivam", 0.08, lv=1, ptr=1)])

    # 8 Loa Pact Researches (RZbf..RZbm), glvl=10 so players can switch pacts freely at Great Hall oZx0..oZx2
    pacts = [
        ("RZbf", "Pact of Gonk", "BTNRaider.blp", 0, 1, "Q",
         "Invoke Pact of Gonk (Darkspear)",
         "Grants all troll units +8% movement speed and +5% attack speed. Only 1 Loa Pact may be active at once (2 after Council of the Loa).",
         "贡克契约"),
        ("RZbg", "Pact of the Bear", "BTNBearForm.blp", 1, 1, "W",
         "Invoke Pact of the Bear (Amani)",
         "Grants all troll units +2 hit points per second regeneration. Unlocked by conquering Zul'Aman.",
         "熊灵契约"),
        ("RZbh", "Pact of the Eagle", "BTNWindSerpent.blp", 2, 1, "E",
         "Invoke Pact of the Eagle (Amani)",
         "Grants all troll units +10% attack speed. Unlocked by conquering Zul'Aman.",
         "鹰灵契约"),
        ("RZbi", "Pact of the Lynx", "BTNProwl.blp", 3, 0, "R",
         "Invoke Pact of the Lynx (Amani)",
         "Grants all troll units a 10% chance to strike for 1.5x critical damage. Unlocked by conquering Zul'Aman.",
         "山猫契约"),
        ("RZbj", "Pact of the Drakkari", "BTNFrost.blp", 0, 2, "A",
         "Invoke Pact of the Drakkari (Zul'Drak)",
         "Grants all troll units frost attacks that slow enemy movement and attack speed by 10% for 3 seconds. Unlocked by conquering Zul'Drak.",
         "达卡莱契约"),
        ("RZbk", "Pact of the Sandfury", "BTNSteelArmor.blp", 1, 2, "S",
         "Invoke Pact of the Sandfury (Zul'Farrak)",
         "Grants all troll units +2 bonus armor. Unlocked by conquering Zul'Farrak.",
         "沙怒契约"),
        ("RZbl", "Pact of Hakkar", "BTNVampiricAura.blp", 2, 2, "D",
         "Invoke Pact of Hakkar (Zul'Gurub)",
         "Grants all troll melee units 8% lifesteal. Unlocked by conquering Zul'Gurub.",
         "哈卡契约"),
        ("RZbm", "Pact of Bwonsamdi", "BTNSpiritWalker.blp", 3, 2, "F",
         "Invoke Pact of Bwonsamdi (Zandalari)",
         "Slain non-hero troll units have a 30% chance to rise as a fleeting Bwonsamdi Spirit for 8 seconds. Unlocked by reaching Zandalar.",
         "邦桑迪契约"),
    ]
    levels = 10
    for rid, name, icon, bx, by, hk, tip, ubs, zh in pacts:
        mods = [
            n("gglb", 25),
            n("gglm", 0),
            n("glmb", 0),
            n("glmm", 0),
            n("glvl", levels),
            n("gtib", 5),
            n("gtim", 0),
            s("gef1", ""),
            s("gcls", ""),
            n("gbpx", bx),
            n("gbpy", by),
        ]
        for lv in range(1, levels + 1):
            mods.append(s("gar1", BTN + icon, lv=lv))
            mods.append(s("ghk1", hk, lv=lv))
            mods.append(s("gnam", name, lv=lv))
            mods.append(s("gtp1", tip, lv=lv))
            mods.append(s("gub1", ubs, lv=lv))
            mods.append(s("gnsf", "(Loa Pact)", lv=lv))
            mods.append(s("greq", "", lv=lv))
        write_new("UpgradeData", rid, "Rhar", mods, zh)

    # 0.88.1: Loa Pacts moved onto the Hourglass Spellbook (content_0881.py); keep Great Hall ures clean for Boneseers & upgrades
    for hall in ("oZx0", "oZx1", "oZx2"):
        rewrite(os.path.join(MAP, "UnitData", hall + ".json"), lambda d: set_mod(d, "ures", "", typ=3))

    # Clear RZa3 requirement on Raptor Rider (hZx1) -- now unlocked early by Bloodtalon Shore in Rebuild the Echo Isles
    rewrite(os.path.join(MAP, "UnitData", "hZx1.json"), lambda d: set_mod(d, "ureq", "", typ=3))

    # Quest Completed: Visions of the Dark Prophet (RZbn) -> gates Zul (OZxj) at Altar of the Loa
    write_new("UpgradeData", "RZbn", "Roch", [
        n("glvl", 1),
        n("gglb", 0),
        n("glmb", 0),
        n("gtib", 0),
        s("gnam", "Quest Completed: Visions of the Dark Prophet", lv=1),
        s("gnsf", "(Condition)", lv=1),
    ])
    rewrite(os.path.join(MAP, "UnitData", "OZxj.json"), lambda d: set_mod(d, "ureq", "RZbn", typ=3))

    # Rename RZx0 to match renamed quest "Council of the Loa" (RuntimeIntegrityChecker.CheckQuestResearchNames)
    rewrite(os.path.join(MAP, "UpgradeData", "RZx0.json"),
            lambda d: set_mod(d, "gnam", "Quest Completed: Council of the Loa", typ=3, level=1))

    # Update ZandalariObjectInfo.cs idempotently with 0.88.0 limits
    src = open(ZAND_INFO, encoding="utf-8").read()
    marker = "      // 0.88.0: Troll regional barracks, tribe units, demi-heroes, and Loa Pacts"
    block_lines = [
        marker,
        f"      yield return new({be('oZoi')}, 1, Barracks); // oZoi Amani War Hall",
        f"      yield return new({be('oZoj')}, 1, Barracks); // oZoj Drakkari Shrine",
        f"      yield return new({be('oZxk')}, 1, Barracks); // oZxk Sandfury Outpost",
        f"      yield return new({be('oZxl')}, 1, Barracks); // oZxl Gurubashi Temple",
        f"      yield return new({be('oZxm')}, 200, Marksman); // oZxm Amani Berserker",
        f"      yield return new({be('oZxn')}, 200, Support); // oZxn Amani Shadow Priest",
        f"      yield return new({be('oZxo')}, 200, Marksman); // oZxo Ice Troll Berserker",
        f"      yield return new({be('oZxp')}, 200, Support); // oZxp Ice Troll Priest",
        f"      yield return new({be('oZxq')}, 200, Marksman); // oZxq Sandfury Axe Thrower",
        f"      yield return new({be('oZxr')}, 200, Support); // oZxr Sandfury Soul Eater",
        f"      yield return new({be('oZxs')}, 200, Marksman); // oZxs Gurubashi Berserker",
        f"      yield return new({be('oZxt')}, 200, Support); // oZxt Hakkari Blood Priest",
        f"      yield return new({be('oZxu')}, 1, Elite); // oZxu Zul'jin",
        f"      yield return new({be('oZxv')}, 1, Elite); // oZxv Drakuru",
        f"      yield return new({be('oZxw')}, 1, Elite); // oZxw Ukorz Sandscalp",
        f"      yield return new({be('oZxx')}, 1, Elite); // oZxx Jin'do the Hexxer",
        f"      yield return new({be('RZbn')}, 1); // RZbn Quest Completed: Visions of the Dark Prophet",
    ]
    for rid, name, *_ in pacts:
        block_lines.append(f"      yield return new({be(rid)}, 10); // {rid} {name}")
    block = "\n".join(block_lines) + "\n"
    if marker in src:
        idx = src.index(marker)
        end = src.index("    }\n  }\n}", idx)
        src = src[:idx] + block + src[end:]
    else:
        tail = "    }\n  }\n}"
        idx = src.rindex(tail)
        src = src[:idx] + block + src[idx:]
    with open(ZAND_INFO, "w", encoding="utf-8", newline="\n") as f:
        f.write(src)


# ------------------------------------------------------------------ 5. Bilgewater Ratchet Trading Post oZo1
def build_bilgewater():
    write_new("UnitData", "oZo1", "ovln", [
        s("unam", "Ratchet Trading Post"),
        s("unsf", "(Bilgewater Cartel)"),
        s("umdl", "buildings\\other\\Merchant\\Merchant"),
        s("uico", BTN + "BTNGoblinShipyard.blp"),
        f1("usca", 1.1),
        n("uhpm", 1600),
        n("udef", 5),
        n("ugol", 0),
        n("ulum", 0),
        n("ufoo", 0),
        s("umki", ""),
        s("uabi", ""),
        s("urac", "orc"),
        s("upap", "unwalkable"),
        s("utip", "Ratchet Trading Post"),
        s("utub", "A Bilgewater trading post on the Kalimdor coast. Oil Tankers may unload and sell their oil cargo directly here for gold."),
    ], "棘齿城贸易站")


# ------------------------------------------------------------------ 6. Emit Objects0880.g.cs
def write_cs():
    consts = [
        # Wailing Caverns
        ("Mutanus", "nZu7", "Mutanus the Devourer"),
        ("Naralex", "nZu8", "Naralex"),
        ("FangOfTheDreamer", "IZa4", "Fang of the Dreamer"),
        # Scourge Acherus + 4 DK Demi-Heroes
        ("ScourgeAcherus", "uZo1", "Acherus: The Ebon Hold (Scourge)"),
        ("DkThassarian", "uZo2", "Thassarian (Scourge DK demi-hero)"),
        ("DkKoltira", "uZo3", "Koltira Deathweaver (Scourge DK demi-hero)"),
        ("DkThoras", "uZo4", "Thoras Trollbane (Scourge DK demi-hero)"),
        ("DkNazgrim", "uZo5", "Nazgrim (Scourge DK demi-hero)"),
        # Troll regional barracks
        ("AmaniBarracks", "oZoi", "Amani War Hall"),
        ("DrakkariBarracks", "oZoj", "Drakkari Shrine"),
        ("SandfuryBarracks", "oZxk", "Sandfury Outpost"),
        ("GurubashiBarracks", "oZxl", "Gurubashi Temple"),
        # Troll tribe units
        ("AmaniBerserker", "oZxm", "Amani Berserker"),
        ("AmaniShadowPriest", "oZxn", "Amani Shadow Priest"),
        ("IceTrollBerserker", "oZxo", "Ice Troll Berserker"),
        ("IceTrollPriest", "oZxp", "Ice Troll Priest"),
        ("SandfuryAxeThrower", "oZxq", "Sandfury Axe Thrower"),
        ("SandfurySoulEater", "oZxr", "Sandfury Soul Eater"),
        ("GurubashiBerserker", "oZxs", "Gurubashi Berserker"),
        ("HakkariBloodPriest", "oZxt", "Hakkari Blood Priest"),
        # Troll tribe demi-heroes + support
        ("TrollZuljin", "oZxu", "Zul'jin (Amani demi-hero)"),
        ("TrollDrakuru", "oZxv", "Drakuru (Drakkari demi-hero)"),
        ("TrollUkorz", "oZxw", "Ukorz Sandscalp (Sandfury demi-hero)"),
        ("TrollJindo", "oZxx", "Jin'do the Hexxer (Gurubashi demi-hero)"),
        ("BwonsamdiSpirit", "oZxy", "Bwonsamdi Spirit"),
        ("Zalazane", "oZxz", "Zalazane (Echo Isles boss)"),
        # Loa Pact passive unit abilities
        ("LoaAbilGonk", "AZdq", "Pact of Gonk passive"),
        ("LoaAbilBear", "AZdr", "Pact of the Bear passive"),
        ("LoaAbilEagle", "AZds", "Pact of the Eagle passive"),
        ("LoaAbilLynx", "AZdt", "Pact of the Lynx passive"),
        ("LoaAbilDrakkari", "AZdu", "Pact of the Drakkari passive"),
        ("LoaAbilSandfury", "AZdv", "Pact of the Sandfury passive"),
        ("LoaAbilHakkar", "AZdw", "Pact of Hakkar passive"),
        # Loa Pact researches
        ("LoaResGonk", "RZbf", "Pact of Gonk research"),
        ("LoaResBear", "RZbg", "Pact of the Bear research"),
        ("LoaResEagle", "RZbh", "Pact of the Eagle research"),
        ("LoaResLynx", "RZbi", "Pact of the Lynx research"),
        ("LoaResDrakkari", "RZbj", "Pact of the Drakkari research"),
        ("LoaResSandfury", "RZbk", "Pact of the Sandfury research"),
        ("LoaResHakkar", "RZbl", "Pact of Hakkar research"),
        ("LoaResBwonsamdi", "RZbm", "Pact of Bwonsamdi research"),
        ("QuestVisionsOfZul", "RZbn", "Quest Completed: Visions of the Dark Prophet"),
        # Bilgewater Ratchet Trading Post
        ("RatchetTradingPost", "oZo1", "Ratchet Trading Post"),
    ]
    lines = [
        "// <auto-generated>",
        "// Generated by tools/shattered-legacies/content/content_0880.py -- DO NOT EDIT, re-run the generator.",
        "// </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies",
        "{",
        "  internal static class Objects0880",
        "  {",
    ]
    for cname, fid, comment in consts:
        lines.append(f"    internal const int {cname} = {be(fid)}; // {fid} {comment}")
    lines += ["  }", "}", ""]
    with open(OUT_CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


def main():
    build_isorath_tuning()
    build_wailing_caverns()
    build_scourge_dks()
    build_troll_rework()
    build_bilgewater()
    write_cs()
    print("content_0880: wrote Iso'rath tuning, Wailing Caverns, Scourge DKs, Troll rework, Ratchet Trading Post, Objects0880.g.cs")


if __name__ == "__main__":
    main()
