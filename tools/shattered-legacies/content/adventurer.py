"""Generator for Brann Bronzebeard's map objects (?Zj?) and story line tables (0.89.0, Stop 1).

  python3 tools/shattered-legacies/content/adventurer.py

Writes:
  - mapdata/WarcraftLegacies/UnitData/{HZj0,hZj7,hZja,hZjb,hZjg,hZjh,eZj1,nZjk,nZjm,hZjt,nZju}.json
  - mapdata/WarcraftLegacies/AbilityData/{AZj0..AZj9}.json
  - mapdata/WarcraftLegacies/ItemData/{IZj0..IZj8}.json
  - src/WarcraftLegacies.Source/ShatteredLegacies/Adventurer/Story/LinesCore.g.cs

All hero skills use hero-ability bases (ANcl / AEev) with every field set on every level.
All heroes have ufoo = 0; no equipment items set iusa.
"""
import json
import os
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MAP = ROOT / "mapdata" / "WarcraftLegacies"
TSV = ROOT / "src" / "WarcraftLegacies.Source" / "ShatteredLegacies" / "Content" / "brann_lines.tsv"
LINES_CS = ROOT / "src" / "WarcraftLegacies.Source" / "ShatteredLegacies" / "Adventurer" / "Story" / "LinesCore.g.cs"

INT, REAL, UNREAL, TEXT = None, 1, 2, 3

CHANNEL_LIMITS = {
    "Say": 180,
    "Page": 360,
    "Note": 160,
    "Alarm": 160,
    "Story": 240,
}


def field(fid, val, ftype=INT, level=None, pointer=None):
    out = {"Id": fid}
    if level is not None:
        out["Level"] = level
    if pointer is not None:
        out["Pointer"] = pointer
    if ftype is not None:
        out["Type"] = ftype
    out["Value"] = val
    return out


def per_level(fid, vals, ftype=UNREAL, pointer=None):
    return [field(fid, v, ftype, i + 1, pointer) for i, v in enumerate(vals)]


def dumps_war3(obj):
    s = json.dumps(obj, indent=2, ensure_ascii=False)
    for ch, esc in (("\u0027", "\\u0027"), ("<", "\\u003c"), (">", "\\u003e"), ("&", "\\u0026"), ("+", "\\u002b")):
        pass
    # Keep standard readable JSON (matches content_0870.py / content_marrowgar.py)
    return s


def write_obj(folder, code, base, mods):
    path = MAP / folder / f"{code}.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    obj = {"OldId": base, "NewId": code, "Unk": [0], "Modifications": mods}
    path.write_text(dumps_war3(obj), encoding="utf-8")


def write_abilities():
    # AZj0: Q -- Concussive Blunderbuss (hero ANcl, 4 levels, unit target)
    write_obj("AbilityData", "AZj0", "ANcl", [
        field("aher", 1), field("alev", 4), field("arlv", 1), field("alsk", 2),
        field("anam", "Concussive Blunderbuss", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNDwarvenLongRifle.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNDwarvenLongRifle.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("arpx", 0), field("arpy", 0),
        field("ahky", "Q", TEXT), field("arhk", "Q", TEXT),
        field("aret", "Learn Concussive Blunderbuss - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Fires a heavy concussive blast at a target, dealing Hero damage and briefly stunning it (0.4 s units, 0.25 s heroes). Interrupts channels and breaks 1 Break Bar pip or strikes a boss Weak Point.|n|n|cffffcc00Level 1|r - 100 damage, 7.5 s cooldown.|n|cffffcc00Level 2|r - 160 damage, 7 s cooldown.|n|cffffcc00Level 3|r - 220 damage, 6.5 s cooldown.|n|cffffcc00Level 4|r - 280 damage, 6 s cooldown.", TEXT),
        *per_level("Ncl1", [0.0] * 4, UNREAL, 1),
        *per_level("Ncl2", [1] * 4, INT, 2),       # unit target
        *per_level("Ncl3", [1] * 4, INT, 3),       # visible
        *per_level("Ncl4", [0.0] * 4, UNREAL, 4),
        *per_level("Ncl5", [0] * 4, INT, 5),
        *per_level("Ncl6", ["thunderbolt"] * 4, TEXT, 6),
        *per_level("atar", ["enemies,ground,air,organic,mechanical,neutral"] * 4, TEXT),
        *per_level("acas", [0.2] * 4, UNREAL),
        *per_level("aran", [650.0] * 4, UNREAL),
        *per_level("acdn", [7.5, 7.0, 6.5, 6.0], UNREAL),
        *per_level("amcs", [25, 30, 35, 40], INT),
        *per_level("atp1", [f"Concussive Blunderbuss - [|cffffcc00Level {i}|r]" for i in range(1, 5)], TEXT),
        *per_level("aub1", [
            f"Fires a concussive shot dealing {d} Hero damage and stunning for 0.4 s (0.25 s on heroes). Removes 1 Break Bar pip on bosses."
            for d in (100, 160, 220, 280)
        ], TEXT),
    ])

    # AZj1: W -- Expedition Beacon (hero ANcl, 4 levels, point target)
    write_obj("AbilityData", "AZj1", "ANcl", [
        field("aher", 1), field("alev", 4), field("arlv", 1), field("alsk", 2),
        field("anam", "Expedition Beacon", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNFlare.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNFlare.blp", TEXT),
        field("abpx", 1), field("abpy", 2), field("arpx", 1), field("arpy", 0),
        field("ahky", "W", TEXT), field("arhk", "W", TEXT),
        field("aret", "Learn Expedition Beacon - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Plants a shining League Beacon with True Sight that reveals hidden runes and Unseen foes, and heals Brann and up to 8 allied units out of combat. Brann can recall to his Beacon from within 3000 range.|n|n|cffffcc00Level 1|r - 500 radius, 60 s, 1.0% HP/s.|n|cffffcc00Level 2|r - 550 radius, 75 s, 1.5% HP/s.|n|cffffcc00Level 3|r - 600 radius, 90 s, 2.0% HP/s.|n|cffffcc00Level 4|r - 650 radius, 105 s, 2.5% HP/s.", TEXT),
        *per_level("Ncl1", [0.0] * 4, UNREAL, 1),
        *per_level("Ncl2", [2] * 4, INT, 2),       # point target
        *per_level("Ncl3", [1] * 4, INT, 3),
        *per_level("Ncl4", [0.0] * 4, UNREAL, 4),
        *per_level("Ncl5", [0] * 4, INT, 5),
        *per_level("Ncl6", ["ward"] * 4, TEXT, 6),
        *per_level("aran", [400.0] * 4, UNREAL),
        *per_level("aare", [500.0, 550.0, 600.0, 650.0], UNREAL),
        *per_level("acdn", [60.0] * 4, UNREAL),
        *per_level("amcs", [75] * 4, INT),
        *per_level("atp1", [f"Expedition Beacon - [|cffffcc00Level {i}|r]" for i in range(1, 5)], TEXT),
        *per_level("aub1", [
            f"Places a Beacon ({r} radius, {t} s) granting True Sight, Light of the League, and {h}% HP/s out-of-combat healing to Brann and up to 8 client units."
            for r, t, h in ((500, 60, "1.0"), (550, 75, "1.5"), (600, 90, "2.0"), (650, 105, "2.5"))
        ], TEXT),
    ])

    # AZj2: E -- Relic Savant (hero AEev passive with 0% evasion, 4 levels, pure scripted PvE bonus)
    write_obj("AbilityData", "AZj2", "AEev", [
        field("aher", 1), field("alev", 4), field("arlv", 1), field("alsk", 2),
        field("anam", "Relic Savant", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNElunesBlessing.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNElunesBlessing.blp", TEXT),
        field("abpx", 2), field("abpy", 2), field("arpx", 2), field("arpy", 0),
        field("ahky", "E", TEXT), field("arhk", "E", TEXT),
        field("aret", "Learn Relic Savant - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Brann deals bonus damage to creeps, constructs and bosses and takes reduced damage from them. Has no effect against player units. Each completed relic collection adds +1% to both (up to +8%).|n|n|cffffcc00Level 1|r - +16% damage, -5% taken.|n|cffffcc00Level 2|r - +24% damage, -10% taken.|n|cffffcc00Level 3|r - +32% damage, -15% taken.|n|cffffcc00Level 4|r - +40% damage, -20% taken.", TEXT),
        *per_level("Eev1", [0.0] * 4, UNREAL, 1),
        *per_level("atp1", [f"Relic Savant - [|cffffcc00Level {i}|r]" for i in range(1, 5)], TEXT),
        *per_level("aub1", [
            f"Deals +{d}% damage to creeps, constructs and bosses and takes {r}% less damage from them. No effect against player units."
            for d, r in ((16, 5), (24, 10), (32, 15), (40, 20))
        ], TEXT),
    ])

    # AZj3: R -- Awaken Titan Watcher (hero ANcl, 3 levels at 6 / 12 / 18)
    write_obj("AbilityData", "AZj3", "ANcl", [
        field("aher", 1), field("alev", 3), field("arlv", 6), field("alsk", 6),
        field("anam", "Awaken Titan Watcher", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp", TEXT),
        field("abpx", 3), field("abpy", 2), field("arpx", 3), field("arpy", 0),
        field("ahky", "R", TEXT), field("arhk", "R", TEXT),
        field("aret", "Learn Awaken Titan Watcher - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Awakens a Titan Watcher for 40 seconds that blocks boss beams behind it and can cast Slam once to break a Break Bar pip or stun creeps. Deals 50% damage to player units and none to structures.|n|n|cffffcc00Level 1|r - 1200 HP, 30 damage, 150 s cooldown.|n|cffffcc00Level 2|r - 2000 HP, 45 damage, 135 s cooldown.|n|cffffcc00Level 3|r - 2800 HP, 60 damage, 120 s cooldown.", TEXT),
        *per_level("Ncl1", [0.0] * 3, UNREAL, 1),
        *per_level("Ncl2", [2] * 3, INT, 2),       # point target
        *per_level("Ncl3", [1] * 3, INT, 3),
        *per_level("Ncl4", [0.0] * 3, UNREAL, 4),
        *per_level("Ncl5", [0] * 3, INT, 5),
        *per_level("Ncl6", ["summongrizzly"] * 3, TEXT, 6),
        *per_level("aran", [500.0] * 3, UNREAL),
        *per_level("acdn", [150.0, 135.0, 120.0], UNREAL),
        *per_level("amcs", [100, 125, 150], INT),
        *per_level("atp1", [f"Awaken Titan Watcher - [|cffffcc00Level {i}|r]" for i in range(1, 4)], TEXT),
        *per_level("aub1", [
            f"Summons a Titan Watcher ({hp} HP, {dmg} damage) for 40 seconds. Blocks boss beams behind it and can Slam once."
            for hp, dmg in ((1200, 30), (2000, 45), (2800, 60))
        ], TEXT),
    ])

    # AZj4: D -- Survey (innate unit ANcl, 1 level, instant)
    write_obj("AbilityData", "AZj4", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Survey", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", TEXT),
        field("abpx", 2), field("abpy", 1), field("ahky", "D", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "farsight", TEXT, 1, 6),
        field("acdn", 6.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Survey [|cffffcc00D|r]", TEXT, 1),
        field("aub1", "Plants a surveyor's tripod pointing toward the active dig site or boundary stone. Red (>1400), yellow (600-1400), green (<600), or digs when within 150.", TEXT, 1),
    ])

    # AZj5: F -- Saddle Up (innate unit ANcl, 1 level, instant -> scripted 3 s channel + speed 400)
    write_obj("AbilityData", "AZj5", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Saddle Up", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNGryphonRider.blp", TEXT),
        field("abpx", 3), field("abpy", 1), field("ahky", "F", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "berserk", TEXT, 1, 6),
        field("acdn", 15.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Saddle Up [|cffffcc00F|r]", TEXT, 1),
        field("aub1", "After a 3-second mount channel, Brann rides his ram at 400 speed until he attacks, casts or takes damage (15 s cooldown after dismounting). Not usable in dungeons or boss arenas.", TEXT, 1),
    ])

    # AZj6: Watcher Slam (unit ANcl, 1 level, instant)
    write_obj("AbilityData", "AZj6", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Titan Slam", TEXT), field("ansf", "(Titan Watcher)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNThunderClap.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "stomp", TEXT, 1, 6),
        field("acdn", 45.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Titan Slam [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Once per summon, slams the ground to remove 1 Break Bar pip from a nearby boss or stun nearby creeps for 1 second.", TEXT, 1),
    ])

    # AZj7: Beacon Recall (on Expedition Beacon hZj7, unit ANcl, 1 level, instant)
    write_obj("AbilityData", "AZj7", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Recall Brann", TEXT), field("ansf", "(Expedition Beacon)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNMassTeleport.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "massteleport", TEXT, 1, 6),
        field("acdn", 10.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Recall Brann [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Begins a 4-second channel that recalls Brann to this Beacon from up to 3000 range. Any damage cancels the recall.", TEXT, 1),
    ])

    # AZj8: Blunderbuss Stun Dummy (ACtb Creep Thunder Bolt, 2 levels: L1 = 0.4s unit, L2 = 0.25s hero)
    write_obj("AbilityData", "AZj8", "ACtb", [
        field("aher", 0), field("alev", 2),
        field("anam", "Concussive Stun", TEXT), field("ansf", "(Brann Dummy)", TEXT),
        *per_level("Ctb1", [0.0, 0.0], UNREAL, 1),
        *per_level("adur", [0.4, 0.25], UNREAL),
        *per_level("ahdu", [0.25, 0.25], UNREAL),
        *per_level("amcs", [0, 0], INT),
        *per_level("acdn", [0.0, 0.0], UNREAL),
        *per_level("aran", [9999.0, 9999.0], UNREAL),
        *per_level("atar", ["ground,air,enemy,neutral,organic,mechanical"] * 2, TEXT),
    ])

    # AZj9: Watcher Slam Stun Dummy (ACtb, 1 level: 1.0s creep, 0.25s hero)
    write_obj("AbilityData", "AZj9", "ACtb", [
        field("aher", 0), field("alev", 1),
        field("anam", "Watcher Slam Stun", TEXT), field("ansf", "(Brann Dummy)", TEXT),
        field("Ctb1", 0.0, UNREAL, 1, 1),
        field("adur", 1.0, UNREAL, 1),
        field("ahdu", 0.25, UNREAL, 1),
        field("amcs", 0, INT, 1),
        field("acdn", 0.0, UNREAL, 1),
        field("aran", 9999.0, UNREAL, 1),
        field("atar", "ground,air,enemy,neutral,organic,mechanical", TEXT, 1),
    ])


def write_units():
    # HZj0: Brann Bronzebeard (base Hvwd; values from BRANN_PLAN.md 9.1; ufoo=0)
    write_obj("UnitData", "HZj0", "Hvwd", [
        field("unam", "High Explorer", TEXT),
        field("upro", "Brann Bronzebeard", TEXT),
        field("upru", 1),
        field("unsf", "(Explorers' League)", TEXT),
        field("urac", "human", TEXT),
        field("upri", 18),
        field("ufoo", 0),
        field("uhpm", 275),
        field("ustr", 19), field("ustp", 1.9, UNREAL),
        field("uagi", 17), field("uagp", 1.5, UNREAL),
        field("uint", 24), field("uinp", 2.9, UNREAL),
        field("ua1b", 20), field("ua1d", 1), field("ua1s", 6),
        field("ua1c", 1.9, UNREAL), field("ua1r", 650), field("uacq", 700.0, UNREAL),
        field("ua1g", "ground,structure,debris,air,item,ward", TEXT),
        field("ua1w", "instant", TEXT),
        field("ua1m", "Abilities\\Weapons\\Rifle\\RifleImpact.mdl", TEXT),
        field("uma1", 0.0, UNREAL), field("udp1", 0.17, UNREAL), field("ubs1", 0.5, UNREAL),
        field("umvs", 255), field("ucol", 16.0, UNREAL),
        field("usid", 1200), field("usin", 900),
        field("uabi", "AInv,AZj4,AZj5", TEXT),
        field("uhab", "AZj0,AZj1,AZj2,AZj3,Aamk", TEXT),
        field("umdl", "units\\human\\Rifleman\\Rifleman.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNRifleman.blp", TEXT),
        field("ussi", "ReplaceableTextures\\CommandButtons\\BTNRifleman.blp", TEXT),
        field("usnd", "Rifleman", TEXT),
        field("usca", 1.15, REAL), field("ussc", 1.1, REAL),
        field("utip", "Brann Bronzebeard", TEXT),
        field("uawt", "Revive Brann Bronzebeard", TEXT),
        field("utpr", "Revive Brann Bronzebeard", TEXT),
        field("utub", "Intelligence explorer and mercenary of the Explorers' League. Can learn Concussive Blunderbuss, Expedition Beacon, Relic Savant and Awaken Titan Watcher.", TEXT),
    ])

    # hZj7: Expedition Beacon (ward, 300 HP, True Sight, Recall)
    write_obj("UnitData", "hZj7", "oeye", [
        field("unam", "Expedition Beacon", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 300), field("udef", 2), field("uaen", 0),
        field("usid", 500), field("usin", 500), field("ucol", 0.0, UNREAL),
        field("uabi", "Adt1,Aeth,AZj7", TEXT),
        field("umdl", "units\\orc\\WatcherWard\\WatcherWard.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNFlare.blp", TEXT),
        field("usca", 1.1, REAL),
        field("utub", "Shining League Beacon granting True Sight, Light of the League, and out-of-combat healing. Use Recall Brann to return here.", TEXT),
    ])

    # hZja: Titan Watcher (Brann's own unit type per B 9.2)
    write_obj("UnitData", "hZja", "ngst", [
        field("unam", "Titan Watcher", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 1200), field("ua1b", 30), field("udef", 5),
        field("usid", 600), field("usin", 600), field("umvs", 270),
        field("uabi", "AZj6", TEXT),
        field("umdl", "units\\creeps\\GolemStatue\\GolemStatue", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp", TEXT),
        field("usca", 0.9, REAL),
        field("utub", "An awakened Titan construct. Blocks boss beams behind it and can cast Titan Slam once per summon.", TEXT),
    ])

    # hZjb: League Workshop (sells only to Brann: Apit without Aall, invulnerable, sight 400, collision 16)
    write_obj("UnitData", "hZjb", "nmrk", [
        field("unam", "League Workshop", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 1000), field("uaen", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("upat", "", TEXT), field("uubs", "", TEXT), field("umvs", 0),
        field("uabi", "Apit,Avul", TEXT),
        field("umki", "phea,pman,sreg,stwp,hslv,bspd,rwiz,ciri,brac,rde3,rag1", TEXT),
        field("umdl", "war3mapImported\\DwarvenPaladin.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNDwarvenTreasury.blp", TEXT),
        field("usca", 1.0, REAL), field("ussc", 1.2, REAL),
        field("utub", "Explorers' League workshop and inn. Sells supplies to Brann, sets his revival hearth, and offers Odd Jobs.", TEXT),
    ])

    # hZjg: Dock Master / Route Master (invulnerable NPC, sight 400, collision 16)
    write_obj("UnitData", "hZjg", "hpea", [
        field("unam", "Route Master", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul", TEXT), field("ubui", "", TEXT),
        field("umdl", "units\\critters\\VillagerMan\\VillagerMan.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNVillagerMan.blp", TEXT),
        field("utub", "Arranges Explorers' League passage along Azeroth's travel routes for Favor.", TEXT),
    ])

    # hZjh: Survey / Boundary Stone / Dig Marker prop
    write_obj("UnitData", "hZjh", "oeye", [
        field("unam", "Survey Marker", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 200), field("uaen", 0), field("ucol", 0.0, UNREAL),
        field("usid", 200), field("usin", 200),
        field("uabi", "Avul,Aeth", TEXT),
        field("umdl", "Objects\\InventoryItems\\TreasureChest\\treasurechest.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", TEXT),
    ])

    # eZj1: High Explorer Magellas (N1, DwarvenPaladin.mdl, invulnerable, no food, no attack, sight 400)
    write_obj("UnitData", "eZj1", "hpea", [
        field("unam", "High Explorer Magellas", TEXT), field("unsf", "(Explorers' League)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul", TEXT), field("ubui", "", TEXT),
        field("umdl", "war3mapImported\\DwarvenPaladin.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroMountainKing.blp", TEXT),
        field("usca", 1.1, REAL),
        field("utub", "Head of the Explorers' League in Ironforge.", TEXT),
    ])

    # nZjk: Sleeping Dig Guardian (dig site guardian, 1-pip Break Bar)
    write_obj("UnitData", "nZjk", "ngst", [
        field("unam", "Sleeping Guardian", TEXT), field("unsf", "(Dig Site)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 1400), field("ua1b", 36), field("udef", 3),
        field("uabi", "", TEXT),
        field("umdl", "units\\creeps\\GolemStatue\\GolemStatue", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp", TEXT),
        field("usca", 1.0, REAL),
    ])

    # nZjm: Dig Site Marauder (dig site guard)
    write_obj("UnitData", "nZjm", "nban", [
        field("unam", "Ruins Stalker", TEXT), field("unsf", "(Dig Site)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 450), field("ua1b", 16), field("udef", 1),
        field("uabi", "", TEXT),
    ])

    # hZjt: Test Transporter (-testkit bt1, hero-only cargo hold AZe2, capacity 1)
    write_obj("UnitData", "hZjt", "hmtt", [
        field("unam", "Test Titan Chassis", TEXT), field("unsf", "(bt1)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 2000), field("ua1b", 120), field("udef", 6),
        field("umvs", 230), field("ucar", 1),
        field("uabi", "AZe2", TEXT),
        field("utub", "Test transporter for -testkit bt1 (weapons enabled only while a hero is aboard).", TEXT),
    ])

    # nZju: Test Unseen (-testkit bt3, Agho + Apiv)
    write_obj("UnitData", "nZju", "nban", [
        field("unam", "Unseen Stalker", TEXT), field("unsf", "(bt3)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 600), field("ua1b", 25), field("udef", 1),
        field("uabi", "Agho,Apiv", TEXT),
        field("utub", "Test Unseen attacker for -testkit bt3 (Ghost + Permanent Invisibility).", TEXT),
    ])


def write_items():
    # IZj0: Excavator's Claw (J1 reward: classic item, +3 damage, iusa=0)
    write_obj("ItemData", "IZj0", "rat6", [
        field("unam", "Excavator's Claw", TEXT),
        field("iabi", "AItg", TEXT),
        field("igol", 80), field("ilum", 0),
        field("iusa", 0), field("idro", 0), field("ipaw", 0),
        field("iico", "ReplaceableTextures\\CommandButtons\\BTNClawsOfAttack.blp", TEXT),
        field("utip", "Excavator's Claw", TEXT),
        field("utub", "A reinforced dwarven digging claw awarded by the Explorers' League. Grants bonus attack damage.", TEXT),
    ])

    # IZj1..IZj8: 8 theme relics (sellable for 40 gold -> igol=80, pawn=50%, iusa=0)
    relics = [
        ("IZj1", "Dwarven Relic", "An ancient Khaz Modan stone tablet. Counts toward the Dwarven collection. Spare relics sell for 40 gold."),
        ("IZj2", "Troll Relic", "A carved serpent idol from an old troll empire. Counts toward the Troll collection. Spare relics sell for 40 gold."),
        ("IZj3", "Kaldorei Relic", "A moon-etched silver shard. Counts toward the Kaldorei collection. Spare relics sell for 40 gold."),
        ("IZj4", "Vrykul Relic", "A rune-carved iron clasp from Northrend. Counts toward the Vrykul collection. Spare relics sell for 40 gold."),
        ("IZj5", "Highborne Relic", "An arcane mosaic shard from before the Sundering. Counts toward the Highborne collection. Spare relics sell for 40 gold."),
        ("IZj6", "Tol'vir Relic", "A gilded desert seal from Uldum. Counts toward the Tol'vir collection. Spare relics sell for 40 gold."),
        ("IZj7", "Lost Kingdoms Relic", "A weathered crest of the Seven Kingdoms. Counts toward the Lost Kingdoms collection. Spare relics sell for 40 gold."),
        ("IZj8", "Titan Relic", "A humming geometric fragment cut by the Keepers. Counts toward the Titan collection. Spare relics sell for 40 gold."),
    ]
    for code, name, tip in relics:
        write_obj("ItemData", code, "ches", [
            field("unam", name, TEXT),
            field("iabi", "", TEXT),
            field("igol", 80), field("ilum", 0),
            field("iusa", 0), field("idro", 1), field("ipaw", 1), field("iper", 0),
            field("iico", "ReplaceableTextures\\CommandButtons\\BTNChestOfGold.blp", TEXT),
            field("utip", name, TEXT),
            field("utub", tip, TEXT),
        ])


def esc_cs(s):
    return s.replace("\\", "\\\\").replace('"', '\\"')


def generate_lines():
    rows = []
    errors = []
    for lineno, raw in enumerate(TSV.read_text(encoding="utf-8").splitlines(), 1):
        if not raw or raw.startswith("#"):
            continue
        parts = raw.split("\t")
        if len(parts) != 5:
            errors.append(f"line {lineno}: expected 5 columns, got {len(parts)}")
            continue
        key, speaker, channel, audience, text = parts
        limit = CHANNEL_LIMITS.get(channel)
        if limit is None:
            errors.append(f"line {lineno} ({key}): unknown channel {channel!r}")
        elif len(text) > limit:
            errors.append(f"line {lineno} ({key}): text length {len(text)} > {limit} for {channel}")
        rows.append((key, speaker, channel, audience, text))
    if errors:
        for e in errors:
            print("ERROR:", e)
        sys.exit(1)

    LINES_CS.parent.mkdir(parents=True, exist_ok=True)
    out = [
        "// <auto-generated> tools/shattered-legacies/content/adventurer.py -- do not edit </auto-generated>",
        "using System.Collections.Generic;",
        "",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story",
        "{",
        "  internal sealed class LineEntry",
        "  {",
        "    internal string Key;",
        "    internal string Speaker;",
        "    internal string Channel;",
        "    internal string Audience;",
        "    internal string Text;",
        "  }",
        "",
        "  internal static class LinesCore",
        "  {",
        "    internal static Dictionary<string, LineEntry> All;",
        "",
        "    internal static void EnsureLoaded()",
        "    {",
        "      if (All != null)",
        "      {",
        "        return;",
        "      }",
        "",
        "      All = new Dictionary<string, LineEntry>();",
    ]
    for key, speaker, channel, audience, text in rows:
        out.append(
            f'      Add("{esc_cs(key)}", "{esc_cs(speaker)}", "{esc_cs(channel)}", "{esc_cs(audience)}", "{esc_cs(text)}");'
        )
    out += [
        "    }",
        "",
        "    private static void Add(string key, string speaker, string channel, string audience, string text)",
        "    {",
        "      All[key] = new LineEntry { Key = key, Speaker = speaker, Channel = channel, Audience = audience, Text = text };",
        "    }",
        "  }",
        "}",
        "",
    ]
    LINES_CS.write_text("\n".join(out), encoding="utf-8")
    print(f"adventurer.py: wrote 10 abilities, 11 units, 9 items, {len(rows)} story lines.")


def main():
    write_abilities()
    write_units()
    write_items()
    generate_lines()


if __name__ == "__main__":
    main()
