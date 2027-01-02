"""0.87.0 (Stage 5): Map objects for N19 (Maiev/Illidan), N20 (Scourge Flying Citadels), N30 (Avatar of Sargeras),
N48 (Archaedas), and N8 (Iso'rath + flying Northern Highlands ogres + Heart of Iso'rath).

Usage (repo root):
  python3 tools/shattered-legacies/content/content_0870.py
"""
import json
import math
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import MAP, rewrite, set_mod, write_new  # noqa: E402


def leveled(fid, vals, typ=None, ptr=None):
    out = []
    for i, v in enumerate(vals, start=1):
        m = {"Level": i, "Id": fid, "Value": v}
        if ptr is not None:
            m["Pointer"] = ptr
        if typ is not None:
            m["Type"] = typ
        out.append(m)
    return out


def channel_abil(oid, name, suffix, icon, hero, levels, bx, by, rbx, rby, hotkey,
                 ncl1, ncl2, ncl3, ncl6, acdn, amcs, aran, aare,
                 tips, ubs, ret=None, rut=None, arlv=None, alsk=None, atar=None):
    mods = [
        {"Id": "aher", "Value": 1 if hero else 0},
        {"Id": "alev", "Value": levels},
        {"Id": "anam", "Type": 3, "Value": name},
        {"Id": "ansf", "Type": 3, "Value": suffix},
        {"Id": "aart", "Type": 3, "Value": icon},
        {"Id": "abpx", "Value": bx},
        {"Id": "abpy", "Value": by},
        {"Id": "ahky", "Type": 3, "Value": hotkey},
    ]
    if hero:
        mods += [
            {"Id": "arar", "Type": 3, "Value": icon},
            {"Id": "arpx", "Value": rbx},
            {"Id": "arpy", "Value": rby},
            {"Id": "arhk", "Type": 3, "Value": hotkey},
        ]
        if ret:
            mods.append({"Id": "aret", "Type": 3, "Value": ret})
        if rut:
            mods.append({"Id": "arut", "Type": 3, "Value": rut})
        if arlv is not None:
            mods.append({"Id": "arlv", "Value": arlv})
        if alsk is not None:
            mods.append({"Id": "alsk", "Value": alsk})
    mods += leveled("Ncl1", [ncl1] * levels, typ=2, ptr=1)
    mods += leveled("Ncl2", [ncl2] * levels, ptr=2)
    mods += leveled("Ncl3", [ncl3] * levels, ptr=3)
    mods += leveled("Ncl4", [0.0] * levels, typ=2, ptr=4)
    mods += leveled("Ncl5", [0] * levels, ptr=5)
    mods += leveled("Ncl6", [ncl6] * levels, typ=3, ptr=6)
    mods += [
        {"Id": "acat", "Type": 3, "Value": ""},
        {"Id": "atat", "Type": 3, "Value": ""},
        {"Id": "aeat", "Type": 3, "Value": ""},
    ]
    mods += leveled("acdn", acdn, typ=2)
    mods += leveled("amcs", amcs)
    mods += leveled("aran", aran, typ=2)
    mods += leveled("aare", aare, typ=2)
    if atar:
        mods += leveled("atar", [atar] * levels, typ=3)
    mods += leveled("atp1", tips, typ=3)
    mods += leveled("aub1", ubs, typ=3)
    write_new("AbilityData", oid, "ANcl", mods)


def add_utra(unit_id, hero_id):
    def fn(d):
        for m in d["Modifications"]:
            if m["Id"] == "utra":
                parts = [x for x in str(m["Value"]).split(",") if x]
                if hero_id not in parts:
                    m["Value"] = ",".join(parts + [hero_id])
                return
        d["Modifications"].append({"Id": "utra", "Type": 3, "Value": hero_id})
    rewrite(os.path.join(MAP, "UnitData", unit_id + ".json"), fn)


# ------------------------------------------------------------------ 26 (N19): Maiev EZa0 + Purged Illidan EZa1 + Penance AZaj
def build_n19():
    # EZa0: Half-Demon Maiev (cloned from Ewrd; keeps Ewrd's exact 0-error button layout)
    ewrd = json.load(open(os.path.join(MAP, "UnitData", "Ewrd.json"), encoding="utf-8-sig"))
    drop = {"unam", "upro", "unsf", "umdl", "uico", "ua1t", "ua1b", "uagi", "uhpm", "ufoo", "uclr", "uclg", "uclb",
            "utip", "utub", "uawt", "utpr", "ussi"}
    mods = [m for m in ewrd["Modifications"] if m["Id"] not in drop]
    mods += [
        {"Id": "unam", "Type": 3, "Value": "Avatar of Vengeance"},
        {"Id": "upro", "Type": 3, "Value": "Maiev Shadowsong"},
        {"Id": "unsf", "Type": 3, "Value": "(Half-Demon)"},
        {"Id": "umdl", "Type": 3, "Value": "units\\nightelf\\SpiritOfVengeance\\SpiritOfVengeance"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNSpiritOfVengeance.blp"},
        {"Id": "ussi", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNSpiritOfVengeance.blp"},
        {"Id": "ua1t", "Type": 3, "Value": "chaos"},
        {"Id": "ua1b", "Value": 40},
        {"Id": "uagi", "Value": 30},
        {"Id": "uhpm", "Value": 350},
        {"Id": "ufoo", "Value": 0},
        {"Id": "uclr", "Value": 175},
        {"Id": "uclg", "Value": 120},
        {"Id": "uclb", "Value": 210},
        {"Id": "utip", "Type": 3, "Value": "Summon Avatar of Vengeance"},
        {"Id": "uawt", "Type": 3, "Value": "Revive Avatar of Vengeance"},
        {"Id": "utpr", "Type": 3, "Value": "Revive Avatar of Vengeance"},
        {"Id": "utub", "Type": 3, "Value": "Maiev infused with Illidan's fel power. Strikes with Chaos damage while keeping all of her Warden abilities."},
    ]
    write_new("UnitData", "EZa0", ewrd["OldId"], mods, "复仇化身玛维")
    add_utra("e00R", "EZa0")

    # AZaj: Penance (Purged Illidan's ultimate replacing Metamorphosis AEvi, free button slot (1,2)/(1,0))
    channel_abil(
        "AZaj", "Penance", "(Purged Illidan)",
        "ReplaceableTextures\\CommandButtons\\BTNHolyBolt.blp",
        hero=True, levels=3, bx=1, by=2, rbx=1, rby=0, hotkey="R",
        ncl1=0, ncl2=0, ncl3=1, ncl6="roar",
        acdn=[60, 55, 50], amcs=[125, 140, 155], aran=[500, 500, 500], aare=[500, 500, 500],
        tips=[f"Penance - [|cffffcc00Level {i}|r]" for i in range(1, 4)],
        ubs=[
            "Unleashes a wave of purified arcane light around Illidan, healing nearby allies for 200 hit points and dealing 150 damage to nearby enemies.",
            "Unleashes a wave of purified arcane light around Illidan, healing nearby allies for 350 hit points and dealing 250 damage to nearby enemies.",
            "Unleashes a wave of purified arcane light around Illidan, healing nearby allies for 500 hit points and dealing 350 damage to nearby enemies.",
        ],
        ret="Learn Penance - [|cffffcc00Level %d|r]",
        rut="Releases purified arcane light around Illidan, healing nearby allies and damaging nearby enemies.|n|n|cffffcc00Level 1|r - 200 heal, 150 damage.|n|cffffcc00Level 2|r - 350 heal, 250 damage.|n|cffffcc00Level 3|r - 500 heal, 350 damage.",
        arlv=6, alsk=3,
    )

    # EZa1: Purged Illidan (cloned from Eevi with pre-demon model and Penance AZaj)
    eevi = json.load(open(os.path.join(MAP, "UnitData", "Eevi.json"), encoding="utf-8-sig"))
    drop_i = {"unam", "upro", "unsf", "umdl", "uico", "ussi", "uhab", "ufoo", "utip", "utub", "uawt", "utpr", "ureq"}
    imods = [m for m in eevi["Modifications"] if m["Id"] not in drop_i]
    imods += [
        {"Id": "unam", "Type": 3, "Value": "Redeemed Hunter"},
        {"Id": "upro", "Type": 3, "Value": "Illidan Stormrage"},
        {"Id": "unsf", "Type": 3, "Value": "(Purged)"},
        {"Id": "umdl", "Type": 3, "Value": "Units\\NightElf\\HeroDemonHunter\\HeroDemonHunter"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNHeroDemonHunter.blp"},
        {"Id": "ussi", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNHeroDemonHunter.blp"},
        {"Id": "uhab", "Type": 3, "Value": "Aygf,ZBL6,ZBEV,AZaj,Aamk"},
        {"Id": "ufoo", "Value": 0},
        {"Id": "ureq", "Type": 3, "Value": ""},
        {"Id": "utip", "Type": 3, "Value": "Summon Redeemed Illidan"},
        {"Id": "uawt", "Type": 3, "Value": "Revive Redeemed Illidan"},
        {"Id": "utpr", "Type": 3, "Value": "Revive Redeemed Illidan"},
        {"Id": "utub", "Type": 3, "Value": "Illidan Stormrage cleansed of demonic corruption by the Druids. Wields Penance in place of Metamorphosis."},
    ]
    write_new("UnitData", "EZa1", eevi["OldId"], imods, "净化后的伊利丹")
    add_utra("eate", "EZa1")


# ------------------------------------------------------------------ 27 (N20): Scourge Flying Citadels uZa0 + Summon Zombies AZa6
def build_n20():
    # AZa6: Summon Zombies (AOsf base -> gen_spells.py SUMMON_BASES casts automatically for bots, + 30s cd)
    zmods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 1},
        {"Id": "anam", "Type": 3, "Value": "Summon Zombies"},
        {"Id": "ansf", "Type": 3, "Value": "(Flying Citadel)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNZombie.blp"},
        {"Id": "abpx", "Value": 3},
        {"Id": "abpy", "Value": 2},
        {"Id": "ahky", "Type": 3, "Value": "Z"},
        {"Level": 1, "Id": "amcs", "Value": 0},
        {"Level": 1, "Id": "acdn", "Type": 2, "Value": 30},
        {"Level": 1, "Id": "adur", "Type": 2, "Value": 60},
        {"Level": 1, "Id": "ahdu", "Type": 2, "Value": 60},
        {"Level": 1, "Id": "Osf1", "Type": 3, "Value": "nzom"},
        {"Level": 1, "Pointer": 2, "Id": "Osf2", "Value": 4},
        {"Level": 1, "Id": "atp1", "Type": 3, "Value": "Summon Zombies"},
        {"Level": 1, "Id": "aub1", "Type": 3, "Value": "Raises 4 Zombies beneath the necropolis for 60 seconds."},
    ]
    write_new("AbilityData", "AZa6", "AOsf", zmods)

    # uZa0: Scourge Flying Citadel (shared unit type for Naxxramas, Naxxanar, Kolramas -- immobile, airborne)
    uzq0 = json.load(open(os.path.join(MAP, "UnitData", "uZq0.json"), encoding="utf-8-sig"))
    drop_c = {"unam", "unsf", "umvs", "uabi", "uhpm", "udef", "ua1b", "ua1r", "ufoo", "utub", "utip", "umvh", "umvf"}
    cmods = [m for m in uzq0["Modifications"] if m["Id"] not in drop_c]
    cmods += [
        {"Id": "unam", "Type": 3, "Value": "Scourge Necropolis"},
        {"Id": "unsf", "Type": 3, "Value": "(Flying Citadel)"},
        {"Id": "umvs", "Value": 0},
        {"Id": "umvh", "Type": 2, "Value": 260},
        {"Id": "umvf", "Type": 2, "Value": 260},
        {"Id": "uabi", "Type": 3, "Value": "AZq3,AZq4,AZq5,AZe4,AZa6"},
        {"Id": "uhpm", "Value": 5500},
        {"Id": "udef", "Value": 10},
        {"Id": "ua1b", "Value": 65},
        {"Id": "ua1r", "Value": 800},
        {"Id": "ufoo", "Value": 0},
        {"Id": "utip", "Type": 3, "Value": "Scourge Flying Citadel"},
        {"Id": "utub", "Type": 3, "Value": "An immobile flying Scourge necropolis hovering above enemy lands. Unleashes Remorseless Winter, Army of the Dead, Death's Advance, Death Coil volleys, and Summon Zombies."},
    ]
    write_new("UnitData", "uZa0", uzq0["OldId"], cmods, "天灾浮空堡垒")


# ------------------------------------------------------------------ 28 (N30): Avatar of Sargeras UZa7 + 3 Ultimates
def build_n30():
    # AZa7: Meteor Starfall (instant ANcl, 3 levels arlv=1 alsk=2, button (0,2)/(0,0))
    channel_abil(
        "AZa7", "Meteor Starfall", "(Avatar of Sargeras)",
        "ReplaceableTextures\\CommandButtons\\BTNStarfall.blp",
        hero=True, levels=3, bx=0, by=2, rbx=0, rby=0, hotkey="Q",
        ncl1=0, ncl2=0, ncl3=1, ncl6="starfall",
        acdn=[75, 70, 65], amcs=[150, 175, 200], aran=[1000, 1100, 1200], aare=[1000, 1100, 1200],
        tips=[f"Meteor Starfall - [|cffffcc00Level {i}|r]" for i in range(1, 4)],
        ubs=[
            "Calls down a moving storm of fel meteors around the Avatar for 30 seconds without channeling, dealing 120 damage per impact in a 1000 radius.",
            "Calls down a moving storm of fel meteors around the Avatar for 30 seconds without channeling, dealing 180 damage per impact in a 1100 radius.",
            "Calls down a moving storm of fel meteors around the Avatar for 30 seconds without channeling, dealing 240 damage per impact in a 1200 radius.",
        ],
        ret="Learn Meteor Starfall - [|cffffcc00Level %d|r]",
        rut="Calls down an unchanneled 30-second storm of fel meteors that follows the Avatar of Sargeras.|n|n|cffffcc00Level 1|r - 120 damage, 1000 radius.|n|cffffcc00Level 2|r - 180 damage, 1100 radius.|n|cffffcc00Level 3|r - 240 damage, 1200 radius.",
        arlv=1, alsk=2,
    )

    # AZa9: Volcano dummy (unit ability based on ANvc, 3 levels)
    vmods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 3},
        {"Id": "anam", "Type": 3, "Value": "Sargeras Volcano"},
        {"Id": "ansf", "Type": 3, "Value": "(Dummy)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNVolcano.blp"},
    ]
    vmods += leveled("amcs", [0, 0, 0])
    vmods += leveled("acdn", [0, 0, 0], typ=2)
    vmods += leveled("aran", [9999, 9999, 9999], typ=2)
    vmods += leveled("aare", [500, 550, 600], typ=2)
    vmods += leveled("adur", [2.0, 2.0, 2.0], typ=2)
    vmods += leveled("ahdu", [1.0, 1.0, 1.0], typ=2)
    vmods += leveled("abuf", ["BNvc,BNva"] * 3, typ=3)
    vmods += leveled("aeff", ["XNvc"] * 3, typ=3)
    vmods += leveled("Nvc1", [3, 3, 3], ptr=1)
    vmods += leveled("Nvc2", [6, 6, 6], ptr=2)
    vmods += leveled("Nvc3", [2.0, 2.0, 2.0], typ=2, ptr=3)
    vmods += leveled("Nvc4", [2.5, 2.5, 2.5], typ=2, ptr=4)
    vmods += leveled("Nvc5", [100.0, 140.0, 180.0], typ=2, ptr=5)
    vmods += leveled("Nvc6", [0.5, 0.5, 0.5], typ=2, ptr=6)
    write_new("AbilityData", "AZa9", "ANvc", vmods)

    # AZa8: Cataclysmic Eruption (channeled 12s ANcl spawning 4 volcanoes N/S/E/W at 500u, button (1,2)/(1,0))
    channel_abil(
        "AZa8", "Cataclysmic Eruption", "(Avatar of Sargeras)",
        "ReplaceableTextures\\CommandButtons\\BTNVolcano.blp",
        hero=True, levels=3, bx=1, by=2, rbx=1, rby=0, hotkey="W",
        ncl1=12, ncl2=0, ncl3=1, ncl6="tranquility",
        acdn=[90, 85, 80], amcs=[200, 225, 250], aran=[900, 950, 1000], aare=[900, 950, 1000],
        tips=[f"Cataclysmic Eruption - [|cffffcc00Level {i}|r]" for i in range(1, 4)],
        ubs=[
            "Channels for 12 seconds to raise four erupting volcanoes north, south, east, and west of the Avatar, hurling molten boulders for 100 damage.",
            "Channels for 12 seconds to raise four erupting volcanoes north, south, east, and west of the Avatar, hurling molten boulders for 140 damage.",
            "Channels for 12 seconds to raise four erupting volcanoes north, south, east, and west of the Avatar, hurling molten boulders for 180 damage.",
        ],
        ret="Learn Cataclysmic Eruption - [|cffffcc00Level %d|r]",
        rut="Channels to raise four volcanoes around the Avatar of Sargeras, battering nearby enemies and structures.|n|n|cffffcc00Level 1|r - 100 damage per wave.|n|cffffcc00Level 2|r - 140 damage per wave.|n|cffffcc00Level 3|r - 180 damage per wave.",
        arlv=1, alsk=2,
    )

    # AZaa: Super Rain of Chaos (Option A default, hero ANrc, 3 levels arlv=1 alsk=2, 3/4/5 Fel Infernals, button (2,2)/(2,0))
    rmods = [
        {"Id": "aher", "Value": 1},
        {"Id": "alev", "Value": 3},
        {"Id": "arlv", "Value": 1},
        {"Id": "alsk", "Value": 2},
        {"Id": "anam", "Type": 3, "Value": "Super Rain of Chaos"},
        {"Id": "ansf", "Type": 3, "Value": "(Avatar of Sargeras)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNInfernal.blp"},
        {"Id": "arar", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNInfernal.blp"},
        {"Id": "abpx", "Value": 2},
        {"Id": "abpy", "Value": 2},
        {"Id": "arpx", "Value": 2},
        {"Id": "arpy", "Value": 0},
        {"Id": "ahky", "Type": 3, "Value": "E"},
        {"Id": "arhk", "Type": 3, "Value": "E"},
        {"Id": "aret", "Type": 3, "Value": "Learn Super Rain of Chaos - [|cffffcc00Level %d|r]"},
        {"Id": "arut", "Type": 3, "Value": "Calls down a massive barrage of burning meteors, summoning Fel Infernals across a huge area.|n|n|cffffcc00Level 1|r - 3 Infernals, 1100 radius.|n|cffffcc00Level 2|r - 4 Infernals, 1250 radius.|n|cffffcc00Level 3|r - 5 Infernals, 1400 radius."},
    ]
    rmods += leveled("Nrc1", ["AUin", "AUin", "AUin"], typ=3, ptr=1)
    rmods += leveled("Nrc2", [3, 4, 5], ptr=2)
    rmods += leveled("aare", [1100, 1250, 1400], typ=2)
    rmods += leveled("aran", [1000, 1000, 1000], typ=2)
    rmods += leveled("acdn", [120, 110, 100], typ=2)
    rmods += leveled("amcs", [200, 225, 250])
    rmods += leveled("atp1", [f"Super Rain of Chaos - [|cffffcc00Level {i}|r]" for i in range(1, 4)], typ=3)
    rmods += leveled("aub1", [
        "Rains meteors across a 1100 radius, summoning 3 Fel Infernals to crush the enemies of the Legion.",
        "Rains meteors across a 1250 radius, summoning 4 Fel Infernals to crush the enemies of the Legion.",
        "Rains meteors across a 1400 radius, summoning 5 Fel Infernals to crush the enemies of the Legion.",
    ], typ=3)
    write_new("AbilityData", "AZaa", "ANrc", rmods)

    # UZa7: Avatar of Sargeras (amphibious DoomGuard 6.0x scale, ucol=32, 3 ultimates only)
    smods = [
        {"Id": "unam", "Type": 3, "Value": "Avatar of Sargeras"},
        {"Id": "upro", "Type": 3, "Value": "Sargeras"},
        {"Id": "unsf", "Type": 3, "Value": "(Legion)"},
        {"Id": "umdl", "Type": 3, "Value": "units\\demon\\DoomGuard\\DoomGuard"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNDoomGuard.blp"},
        {"Id": "ussi", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNDoomGuard.blp"},
        {"Id": "usca", "Type": 1, "Value": 6.0},
        {"Id": "ussc", "Type": 1, "Value": 3.5},
        {"Id": "ucol", "Type": 2, "Value": 32},
        {"Id": "umvt", "Type": 3, "Value": "amph"},
        {"Id": "umvs", "Value": 270},
        {"Id": "uclr", "Value": 45},
        {"Id": "uclg", "Value": 35},
        {"Id": "uclb", "Value": 65},
        {"Id": "uhpm", "Value": 6000},
        {"Id": "umpm", "Value": 1200},
        {"Id": "umpi", "Value": 1200},
        {"Id": "ustr", "Value": 90},
        {"Id": "uagi", "Value": 40},
        {"Id": "uint", "Value": 80},
        {"Id": "ustp", "Type": 2, "Value": 5.0},
        {"Id": "uagp", "Type": 2, "Value": 2.0},
        {"Id": "uinp", "Type": 2, "Value": 4.0},
        {"Id": "ua1t", "Type": 3, "Value": "chaos"},
        {"Id": "ua1b", "Value": 220},
        {"Id": "ua1d", "Value": 2},
        {"Id": "ua1s", "Value": 25},
        {"Id": "udef", "Value": 12},
        {"Id": "ufoo", "Value": 0},
        {"Id": "uhab", "Type": 3, "Value": "AZa7,AZa8,AZaa"},
        {"Id": "uabi", "Type": 3, "Value": "AInv"},
        {"Id": "urac", "Type": 3, "Value": "demon"},
        {"Id": "utip", "Type": 3, "Value": "Avatar of Sargeras"},
        {"Id": "utub", "Type": 3, "Value": "The Dark Titan's colossal vessel, forged when the Old Gods and Deathwing lie broken. Walks across both land and deep sea and wields three catastrophic ultimates. Dies permanently if slain."},
    ]
    write_new("UnitData", "UZa7", "Uwar", smods, "萨格拉斯的化身")


# ------------------------------------------------------------------ 29 (N48 Archaedas): HZa2 + kit + units
def build_n48_archaedas():
    # AZac: Q Awaken the Watchers (hero instant ANcl, 4 lvls, button (0,2)/(0,0))
    channel_abil(
        "AZac", "Awaken the Watchers", "(Archaedas)",
        "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp",
        hero=True, levels=4, bx=0, by=2, rbx=0, rby=0, hotkey="Q",
        ncl1=0, ncl2=0, ncl3=1, ncl6="spiritwolf",
        acdn=[35, 35, 35, 35], amcs=[90, 105, 120, 135], aran=[500, 500, 500, 500], aare=[400, 400, 400, 400],
        tips=[f"Awaken the Watchers - [|cffffcc00Level {i}|r]" for i in range(1, 5)],
        ubs=[
            "Awakens 1 Stone Watcher beside Archaedas for 45 seconds.",
            "Awakens 2 Stone Watchers beside Archaedas for 45 seconds.",
            "Awakens 2 stronger Stone Watchers beside Archaedas for 45 seconds.",
            "Awakens 3 Stone Watchers beside Archaedas for 45 seconds.",
        ],
        ret="Learn Awaken the Watchers - [|cffffcc00Level %d|r]",
        rut="Calls ancient titan Stone Watchers from the earth to fight beside Archaedas for 45 seconds.|n|n|cffffcc00Level 1|r - 1 Stone Watcher.|n|cffffcc00Level 2|r - 2 Stone Watchers.|n|cffffcc00Level 3|r - 2 empowered Stone Watchers.|n|cffffcc00Level 4|r - 3 Stone Watchers.",
    )

    # AZad: W Bouncing Boulder (hero unit-target ANcl, 4 lvls, button (1,2)/(1,0))
    channel_abil(
        "AZad", "Bouncing Boulder", "(Archaedas)",
        "ReplaceableTextures\\CommandButtons\\BTNGolemStormBolt.blp",
        hero=True, levels=4, bx=1, by=2, rbx=1, rby=0, hotkey="W",
        ncl1=0, ncl2=1, ncl3=1, ncl6="chainlightning",
        acdn=[12, 12, 11, 10], amcs=[80, 90, 100, 110], aran=[650, 650, 650, 650], aare=[450, 450, 450, 450],
        tips=[f"Bouncing Boulder - [|cffffcc00Level {i}|r]" for i in range(1, 5)],
        ubs=[
            "Hurls a stone boulder that bounces across up to 2 enemies, dealing 90 damage and briefly stunning each target.",
            "Hurls a stone boulder that bounces across up to 3 enemies, dealing 140 damage and briefly stunning each target.",
            "Hurls a stone boulder that bounces across up to 4 enemies, dealing 190 damage and briefly stunning each target.",
            "Hurls a stone boulder that bounces across up to 5 enemies, dealing 240 damage and briefly stunning each target.",
        ],
        ret="Learn Bouncing Boulder - [|cffffcc00Level %d|r]",
        rut="Hurls a heavy stone that leaps between nearby enemies, damaging and stunning each target.|n|n|cffffcc00Level 1|r - 2 targets, 90 damage.|n|cffffcc00Level 2|r - 3 targets, 140 damage.|n|cffffcc00Level 3|r - 4 targets, 190 damage.|n|cffffcc00Level 4|r - 5 targets, 240 damage.",
        atar="air,enemies,ground,neutral,organic,vulnerable",
    )

    # AZae: E Granite Skin (hero passive AUts, 4 lvls, button (2,2)/(2,0))
    gmods = [
        {"Id": "aher", "Value": 1},
        {"Id": "alev", "Value": 4},
        {"Id": "anam", "Type": 3, "Value": "Granite Skin"},
        {"Id": "ansf", "Type": 3, "Value": "(Archaedas)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\PassiveButtons\\PASBTNHardenedSkin.blp"},
        {"Id": "arar", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNHardenedSkin.blp"},
        {"Id": "abpx", "Value": 2},
        {"Id": "abpy", "Value": 2},
        {"Id": "arpx", "Value": 2},
        {"Id": "arpy", "Value": 0},
        {"Id": "ahky", "Type": 3, "Value": "E"},
        {"Id": "arhk", "Type": 3, "Value": "E"},
        {"Id": "aret", "Type": 3, "Value": "Learn Granite Skin - [|cffffcc00Level %d|r]"},
        {"Id": "arut", "Type": 3, "Value": "Hardens Archaedas's stone carapace, granting bonus armor and reflecting melee attack damage.|n|n|cffffcc00Level 1|r - +3 armor, 15% return.|n|cffffcc00Level 2|r - +6 armor, 25% return.|n|cffffcc00Level 3|r - +9 armor, 35% return.|n|cffffcc00Level 4|r - +12 armor, 45% return."},
    ]
    gmods += leveled("Uts1", [0.15, 0.25, 0.35, 0.45], typ=2, ptr=1)
    gmods += leveled("Uts2", [0.0, 0.0, 0.0, 0.0], typ=2, ptr=2)
    gmods += leveled("Uts3", [3, 6, 9, 12], ptr=3)
    gmods += leveled("atp1", [f"Granite Skin - [|cffffcc00Level {i}|r]" for i in range(1, 5)], typ=3)
    gmods += leveled("aub1", [
        "Hardens Archaedas's granite hide, granting 3 bonus armor and returning 15% of melee damage to attackers.",
        "Hardens Archaedas's granite hide, granting 6 bonus armor and returning 25% of melee damage to attackers.",
        "Hardens Archaedas's granite hide, granting 9 bonus armor and returning 35% of melee damage to attackers.",
        "Hardens Archaedas's granite hide, granting 12 bonus armor and returning 45% of melee damage to attackers.",
    ], typ=3)
    write_new("AbilityData", "AZae", "AUts", gmods)

    # AZaf: R Shatter (hero AOre Reincarnation base, 3 lvls arlv=6 alsk=3, 120s cd, button (3,2)/(3,0))
    shmods = [
        {"Id": "aher", "Value": 1},
        {"Id": "alev", "Value": 3},
        {"Id": "arlv", "Value": 6},
        {"Id": "alsk", "Value": 3},
        {"Id": "anam", "Type": 3, "Value": "Shatter"},
        {"Id": "ansf", "Type": 3, "Value": "(Archaedas)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNEarthquake.blp"},
        {"Id": "arar", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNEarthquake.blp"},
        {"Id": "abpx", "Value": 3},
        {"Id": "abpy", "Value": 2},
        {"Id": "arpx", "Value": 3},
        {"Id": "arpy", "Value": 0},
        {"Id": "ahky", "Type": 3, "Value": "R"},
        {"Id": "arhk", "Type": 3, "Value": "R"},
        {"Id": "aret", "Type": 3, "Value": "Learn Shatter - [|cffffcc00Level %d|r]"},
        {"Id": "arut", "Type": 3, "Value": "When Archaedas would fall, he shatters into Earthen Fragments (120 second cooldown). Surviving fragments reform Archaedas after 12 seconds or when casting Reform.|n|n|cffffcc00Level 1|r - 2 fragments.|n|cffffcc00Level 2|r - 3 fragments.|n|cffffcc00Level 3|r - 4 fragments."},
    ]
    shmods += leveled("acdn", [120, 120, 120], typ=2)
    shmods += leveled("Ore1", [2.0, 2.0, 2.0], typ=2, ptr=1)
    shmods += leveled("atp1", [f"Shatter - [|cffffcc00Level {i}|r]" for i in range(1, 4)], typ=3)
    shmods += leveled("aub1", [
        "When fatally struck, Archaedas shatters into 2 Earthen Fragments that can reform him (120 second cooldown).",
        "When fatally struck, Archaedas shatters into 3 Earthen Fragments that can reform him (120 second cooldown).",
        "When fatally struck, Archaedas shatters into 4 Earthen Fragments that can reform him (120 second cooldown).",
    ], typ=3)
    write_new("AbilityData", "AZaf", "AOre", shmods)

    # AZag: Reform (unit autocast based on Ahea -> gen_spells.py AUTOCAST turns it on for bots!)
    refmods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 1},
        {"Id": "anam", "Type": 3, "Value": "Reform"},
        {"Id": "ansf", "Type": 3, "Value": "(Earthen Fragment)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp"},
        {"Id": "abpx", "Value": 0},
        {"Id": "abpy", "Value": 2},
        {"Id": "ahky", "Type": 3, "Value": "Q"},
        {"Level": 1, "Id": "amcs", "Value": 0},
        {"Level": 1, "Id": "acdn", "Type": 2, "Value": 12},
        {"Level": 1, "Id": "aran", "Type": 2, "Value": 600},
        {"Level": 1, "Pointer": 1, "Id": "Hea1", "Type": 2, "Value": 50},
        {"Level": 1, "Id": "atp1", "Type": 3, "Value": "Reform"},
        {"Level": 1, "Id": "aub1", "Type": 3, "Value": "Reassembles surviving Earthen Fragments back into Archaedas once they have stabilized for 10 seconds."},
    ]
    write_new("AbilityData", "AZag", "Ahea", refmods)

    # AZah: D Earthmeld (native ACds Divine Shield Creep base: 8 s invulnerable stone-walk, button (1,1) hotkey D)
    write_new("AbilityData", "AZah", "ACds", [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 1},
        {"Id": "arac", "Type": 3, "Value": "human"},
        {"Id": "anam", "Type": 3, "Value": "Earthmeld"},
        {"Id": "ansf", "Type": 3, "Value": "(Archaedas)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNStoneForm.blp"},
        {"Id": "abpx", "Value": 1},
        {"Id": "abpy", "Value": 1},
        {"Id": "ahky", "Type": 3, "Value": "D"},
        {"Id": "acat", "Type": 3, "Value": ""},
        {"Level": 1, "Id": "acdn", "Type": 2, "Value": 35},
        {"Level": 1, "Id": "amcs", "Value": 50},
        {"Level": 1, "Id": "adur", "Type": 2, "Value": 8.0},
        {"Level": 1, "Id": "ahdu", "Type": 2, "Value": 8.0},
        {"Level": 1, "Id": "atp1", "Type": 3, "Value": "Earthmeld [|cffffcc00D|r]"},
        {"Level": 1, "Id": "aub1", "Type": 3, "Value": "Archaedas sinks into living stone for 8 seconds, becoming invulnerable, walking through units at 70% speed, and regenerating 30 hit points per second (240 HP total)."},
    ])

    # nZa7: Earthen Fragment (no Earthmeld; carries autocast Reform AZag)
    write_new("UnitData", "nZa7", "ngrk", [
        {"Id": "unam", "Type": 3, "Value": "Earthen Fragment"},
        {"Id": "unsf", "Type": 3, "Value": "(Archaedas)"},
        {"Id": "umdl", "Type": 3, "Value": "units\\creeps\\GolemStatue\\GolemStatue"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp"},
        {"Id": "usca", "Type": 1, "Value": 0.72},
        {"Id": "uhpm", "Value": 650},
        {"Id": "ua1b", "Value": 28},
        {"Id": "udef", "Value": 4},
        {"Id": "ufoo", "Value": 0},
        {"Id": "uabi", "Type": 3, "Value": "AZag"},
        {"Id": "urac", "Type": 3, "Value": "human"},
        {"Id": "utub", "Type": 3, "Value": "A living fragment of Archaedas. Cannot split again while younger than 10 seconds and reforms Archaedas once stabilized."},
    ], "土灵碎片")

    # nZa8: Stone Watcher (summoned by Awaken the Watchers)
    write_new("UnitData", "nZa8", "ngst", [
        {"Id": "unam", "Type": 3, "Value": "Stone Watcher"},
        {"Id": "unsf", "Type": 3, "Value": "(Archaedas)"},
        {"Id": "umdl", "Type": 3, "Value": "units\\creeps\\GolemStatue\\GolemStatue"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp"},
        {"Id": "usca", "Type": 1, "Value": 0.85},
        {"Id": "uhpm", "Value": 550},
        {"Id": "ua1b", "Value": 24},
        {"Id": "udef", "Value": 4},
        {"Id": "ufoo", "Value": 0},
        {"Id": "uabi", "Type": 3, "Value": ""},
        {"Id": "urac", "Type": 3, "Value": "human"},
        {"Id": "utub", "Type": 3, "Value": "An ancient Uldaman construct awakened by Archaedas."},
    ], "岩石守望者")

    # nZa9: Discs of Norgannon Shrine (Neutral Passive near Uldaman n02M)
    write_new("UnitData", "nZa9", "ncop", [
        {"Id": "unam", "Type": 3, "Value": "Discs of Norgannon"},
        {"Id": "unsf", "Type": 3, "Value": "(Uldaman Shrine)"},
        {"Id": "umdl", "Type": 3, "Value": "Doodads\\Ruins\\Props\\RuinsObelisk\\RuinsObelisk"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNGolemStormBolt.blp"},
        {"Id": "usca", "Type": 1, "Value": 1.35},
        {"Id": "uabi", "Type": 3, "Value": "Avul"},
        {"Id": "uaen", "Value": 0},
        {"Id": "utyp", "Type": 3, "Value": "mechanical"},
        {"Id": "ufoo", "Value": 0},
        {"Id": "utub", "Type": 3, "Value": "Ancient titan archive in the Northern Badlands. Bring an Ironforge hero here to awaken Archaedas."},
    ], "诺甘农圆盘")

    # HZa2: Archaedas (Ironforge Titan Watcher hero, GolemStatue model, 0 button collisions)
    write_new("UnitData", "HZa2", "Hmkg", [
        {"Id": "unam", "Type": 3, "Value": "Ancient Stone Watcher"},
        {"Id": "upro", "Type": 3, "Value": "Archaedas"},
        {"Id": "unsf", "Type": 3, "Value": "(Ironforge)"},
        {"Id": "umdl", "Type": 3, "Value": "units\\creeps\\GolemStatue\\GolemStatue"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNGolemStormBolt.blp"},
        {"Id": "ussi", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNGolemStormBolt.blp"},
        {"Id": "usca", "Type": 1, "Value": 1.25},
        {"Id": "uhpm", "Value": 300},
        {"Id": "ustr", "Value": 32},
        {"Id": "uagi", "Value": 14},
        {"Id": "uint", "Value": 20},
        {"Id": "ustp", "Type": 2, "Value": 3.4},
        {"Id": "uagp", "Type": 2, "Value": 1.2},
        {"Id": "uinp", "Type": 2, "Value": 1.8},
        {"Id": "ua1b", "Value": 34},
        {"Id": "udef", "Value": 5},
        {"Id": "ufoo", "Value": 0},
        {"Id": "ureq", "Type": 3, "Value": ""},
        {"Id": "uhab", "Type": 3, "Value": "AZac,AZad,AZae,AZaf,Aamk"},
        {"Id": "uabi", "Type": 3, "Value": "AInv,AZah"},
        {"Id": "urac", "Type": 3, "Value": "human"},
        {"Id": "utip", "Type": 3, "Value": "Summon Archaedas"},
        {"Id": "uawt", "Type": 3, "Value": "Revive Archaedas"},
        {"Id": "utpr", "Type": 3, "Value": "Revive Archaedas"},
        {"Id": "utub", "Type": 3, "Value": "Titan keeper of Uldaman who awakens to aid Ironforge against the Old Gods. Can learn Awaken the Watchers, Bouncing Boulder, Granite Skin, and Shatter, and sinks into stone with Earthmeld."},
    ], "阿扎达斯")
    add_utra("h07B", "HZa2")


# ------------------------------------------------------------------ 30 (N8 Iso'rath): UZa9 + kit + Heart IZa3 + flying ogres
def build_n8_isorath():
    # AZan: Nightmare Sleep dummy (ACsl, 4 lvls, order "sleep")
    slmods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 4},
        {"Id": "anam", "Type": 3, "Value": "Nightmare Sleep"},
        {"Id": "ansf", "Type": 3, "Value": "(Iso'rath Dummy)"},
    ]
    slmods += leveled("amcs", [0, 0, 0, 0])
    slmods += leveled("acdn", [0, 0, 0, 0], typ=2)
    slmods += leveled("aran", [99999, 99999, 99999, 99999], typ=2)
    slmods += leveled("adur", [4.0, 5.0, 6.0, 7.0], typ=2)
    slmods += leveled("ahdu", [2.5, 3.0, 3.5, 4.0], typ=2)
    slmods += leveled("Usl1", [1.0, 1.0, 1.0, 1.0], typ=2, ptr=1)
    slmods += leveled("atar", ["air,enemies,ground,neutral,organic,vulnerable"] * 4, typ=3)
    write_new("AbilityData", "AZan", "ACsl", slmods)

    # AZak: Q Tentacle Slam (hero point ANcl, 4100 range, order "flamestrike", button (0,2)/(0,0))
    channel_abil(
        "AZak", "Tentacle Slam", "(Iso'rath)",
        "ReplaceableTextures\\CommandButtons\\BTNForgottenOne.blp",
        hero=True, levels=4, bx=0, by=2, rbx=0, rby=0, hotkey="Q",
        ncl1=0, ncl2=2, ncl3=3, ncl6="flamestrike",
        acdn=[16, 14, 12, 10], amcs=[90, 100, 110, 120], aran=[4100, 4100, 4100, 4100], aare=[240, 240, 240, 240],
        tips=[f"Tentacle Slam - [|cffffcc00Level {i}|r]" for i in range(1, 5)],
        ubs=[
            "After a brief warning, erupts a tentacle anywhere within 4100 range, dealing 110 damage in a 240 radius and spawning a Forgotten One Tentacle for 18 seconds.",
            "After a brief warning, erupts a tentacle anywhere within 4100 range, dealing 160 damage in a 240 radius and spawning a Forgotten One Tentacle for 18 seconds.",
            "After a brief warning, erupts a tentacle anywhere within 4100 range, dealing 210 damage in a 240 radius and spawning a Forgotten One Tentacle for 18 seconds.",
            "After a brief warning, erupts a tentacle anywhere within 4100 range, dealing 260 damage in a 240 radius and spawning a Forgotten One Tentacle for 18 seconds.",
        ],
        ret="Learn Tentacle Slam - [|cffffcc00Level %d|r]",
        rut="Slams the earth at extreme range (4100), damaging enemies and summoning a tentacle.|n|n|cffffcc00Level 1|r - 110 damage.|n|cffffcc00Level 2|r - 160 damage.|n|cffffcc00Level 3|r - 210 damage.|n|cffffcc00Level 4|r - 260 damage.",
    )

    # AZal: W Nightmare (hero point ANcl, 4100 range, order "monsoon", button (1,2)/(1,0))
    channel_abil(
        "AZal", "Nightmare", "(Iso'rath)",
        "ReplaceableTextures\\CommandButtons\\BTNSleep.blp",
        hero=True, levels=4, bx=1, by=2, rbx=1, rby=0, hotkey="W",
        ncl1=0, ncl2=2, ncl3=3, ncl6="monsoon",
        acdn=[24, 22, 20, 18], amcs=[100, 115, 130, 145], aran=[4100, 4100, 4100, 4100], aare=[350, 350, 350, 350],
        tips=[f"Nightmare - [|cffffcc00Level {i}|r]" for i in range(1, 5)],
        ubs=[
            "Plunges enemy units within a 350 radius into a waking nightmare, putting them to sleep for 4 seconds (2.5 seconds on heroes).",
            "Plunges enemy units within a 350 radius into a waking nightmare, putting them to sleep for 5 seconds (3 seconds on heroes).",
            "Plunges enemy units within a 350 radius into a waking nightmare, putting them to sleep for 6 seconds (3.5 seconds on heroes).",
            "Plunges enemy units within a 350 radius into a waking nightmare, putting them to sleep for 7 seconds (4 seconds on heroes).",
        ],
        ret="Learn Nightmare - [|cffffcc00Level %d|r]",
        rut="Puts enemy units in a distant target area (4100 range) to sleep.|n|n|cffffcc00Level 1|r - 4 seconds.|n|cffffcc00Level 2|r - 5 seconds.|n|cffffcc00Level 3|r - 6 seconds.|n|cffffcc00Level 4|r - 7 seconds.",
    )

    # AZam: E Digestive Acid (hero POINT ANcl, 4100 range, order "blizzard" -- NOT "acidbomb"!, button (2,2)/(2,0))
    channel_abil(
        "AZam", "Digestive Acid", "(Iso'rath)",
        "ReplaceableTextures\\CommandButtons\\BTNDoom.blp",
        hero=True, levels=4, bx=2, by=2, rbx=2, rby=0, hotkey="E",
        ncl1=0, ncl2=2, ncl3=3, ncl6="blizzard",
        acdn=[22, 20, 18, 16], amcs=[110, 125, 140, 155], aran=[4100, 4100, 4100, 4100], aare=[420, 420, 420, 420],
        tips=[f"Digestive Acid - [|cffffcc00Level {i}|r]" for i in range(1, 5)],
        ubs=[
            "Floods a 420-radius area within 4100 range with corrosive bile for 8 seconds, dealing 30 damage per second to enemy ground units.",
            "Floods a 420-radius area within 4100 range with corrosive bile for 8 seconds, dealing 45 damage per second to enemy ground units.",
            "Floods a 420-radius area within 4100 range with corrosive bile for 8 seconds, dealing 60 damage per second to enemy ground units.",
            "Floods a 420-radius area within 4100 range with corrosive bile for 8 seconds, dealing 75 damage per second to enemy ground units.",
        ],
        ret="Learn Digestive Acid - [|cffffcc00Level %d|r]",
        rut="Bathes a distant area (4100 range) in corrosive digestive bile for 8 seconds.|n|n|cffffcc00Level 1|r - 30 damage per second.|n|cffffcc00Level 2|r - 45 damage per second.|n|cffffcc00Level 3|r - 60 damage per second.|n|cffffcc00Level 4|r - 75 damage per second.",
    )

    # UZa9: Iso'rath (immovable hero, 4100 range, ground/enemy/nonancient only -- no air, no ancient CPs)
    write_new("UnitData", "UZa9", "Uwar", [
        {"Id": "unam", "Type": 3, "Value": "Iso'rath"},
        {"Id": "upro", "Type": 3, "Value": "Iso'rath"},
        {"Id": "unsf", "Type": 3, "Value": "(Twilight's Hammer)"},
        {"Id": "umdl", "Type": 3, "Value": "Units\\Creeps\\ForgottenOne\\ForgottenOne"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNForgottenOne.blp"},
        {"Id": "ussi", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNForgottenOne.blp"},
        {"Id": "usca", "Type": 1, "Value": 1.8},
        {"Id": "ussc", "Type": 1, "Value": 3.0},
        {"Id": "ubdg", "Value": 0},
        {"Id": "umvs", "Value": 0},
        {"Id": "umvt", "Type": 3, "Value": ""},
        {"Id": "ua1r", "Value": 4100},
        {"Id": "uacq", "Type": 2, "Value": 4100},
        {"Id": "ua1g", "Type": 3, "Value": "ground,enemy,nonancient"},
        {"Id": "ua1b", "Value": 55},
        {"Id": "ua1c", "Type": 2, "Value": 4.5},
        {"Id": "ua1m", "Type": 3, "Value": "Abilities\\Spells\\Undead\\DeathCoil\\DeathCoilMissile.mdl"},
        {"Id": "ua1z", "Value": 1400},
        {"Id": "uhpm", "Value": 7500},
        {"Id": "umpm", "Value": 1000},
        {"Id": "umpi", "Value": 1000},
        {"Id": "udef", "Value": 8},
        {"Id": "ustr", "Value": 80},
        {"Id": "uagi", "Value": 10},
        {"Id": "uint", "Value": 90},
        {"Id": "ufoo", "Value": 0},
        {"Id": "uhab", "Type": 3, "Value": "AZak,AZal,AZam,Aamk"},
        {"Id": "uabi", "Type": 3, "Value": "AInv"},
        {"Id": "urac", "Type": 3, "Value": "creeps"},
        {"Id": "utip", "Type": 3, "Value": "Iso'rath"},
        {"Id": "utub", "Type": 3, "Value": "An immense Old God maw anchored beneath the Twilight Highlands. Strikes ground foes across 4100 range with Tentacle Slam, Nightmare, and Digestive Acid. Drops the Heart of Iso'rath when slain."},
    ], "伊索拉斯")

    # IZa3: Heart of Iso'rath (+5 all stats AIx5 + 15% madness proc ordering non-hero victim to attack nearest ally for 5 s)
    write_new("ItemData", "IZa3", "ckng", [
        {"Id": "iabi", "Type": 3, "Value": "AIx5"},
        {"Id": "idrp", "Value": 1},
        {"Id": "igol", "Value": 0},
        {"Id": "ihtp", "Value": 500000},
        {"Id": "ilum", "Value": 0},
        {"Id": "ipaw", "Value": 0},
        {"Id": "iusa", "Value": 0},
        {"Id": "iico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNHeartOfAszune.blp"},
        {"Id": "unam", "Type": 3, "Value": "Heart of Iso'rath"},
        {"Id": "utip", "Type": 3, "Value": "Heart of Iso'rath"},
        {"Id": "ides", "Type": 3, "Value": "Increases all attributes by 5 and has a 15% chance on attack to drive non-hero enemies mad for 5 seconds."},
        {"Id": "utub", "Type": 3, "Value": "|cffff8c00Artifact|r|nIncreases Strength, Agility, and Intelligence by 5. Attacks have a 15% chance to drive a non-hero enemy mad for 5 seconds, forcing it to attack its nearest ally.|n|cffffcc00Lore|r|n|cffffdeadCarved from the still-beating core of the Maw of Madness beneath Twilight Highlands.|r"},
    ], "伊索拉斯之心")

    # Flying copies of Northern Highlands ogres (nogl -> nZaa, nogr -> nZab, nomg -> nZac)
    ogre_map = [
        ("nogl", "nZaa", "Ogre Lord (Airborne)", "浮空食人魔领主"),
        ("nogr", "nZab", "Ogre Warrior (Airborne)", "浮空食人魔战士"),
        ("nomg", "nZac", "Ogre Magi (Airborne)", "浮空食人魔法师"),
    ]
    for base, nid, name, zh in ogre_map:
        write_new("UnitData", nid, base, [
            {"Id": "unam", "Type": 3, "Value": name},
            {"Id": "unsf", "Type": 3, "Value": "(Northern Highlands)"},
            {"Id": "umvt", "Type": 3, "Value": "fly"},
            {"Id": "umvh", "Type": 2, "Value": 140},
            {"Id": "umvf", "Type": 2, "Value": 140},
            {"Id": "utar", "Type": 3, "Value": "air"},
        ], zh)

    # Convert ONLY the Northern Highlands ogre camp near (20032, -1664)
    swap = {struct.unpack("<I", b.encode("latin1"))[0]: struct.unpack("<I", n.encode("latin1"))[0]
            for b, n, _, _ in ogre_map}
    converted = 0
    for fn in ("19968_-1024.json", "19968_-1536.json"):
        p = os.path.join(MAP, "Units", fn)
        if not os.path.exists(p):
            continue
        def fix(items):
            nonlocal converted
            for o in items:
                q = o["Position"]
                if o.get("OwnerId") == 24 and math.hypot(q["X"] - 20032, q["Y"] - (-1664)) < 500:
                    new_id = swap.get(o["TypeId"])
                    if new_id:
                        o["TypeId"] = new_id
                        o["SkinId"] = new_id
                        converted += 1
        rewrite(p, fix)
    return converted


def main():
    build_n19()
    build_n20()
    build_n30()
    build_n48_archaedas()
    ogres = build_n8_isorath()
    print(f"content_0870: wrote N19/N20/N30/N48/N8 objects; converted {ogres} Northern Highlands ogres to flyers")


if __name__ == "__main__":
    main()
