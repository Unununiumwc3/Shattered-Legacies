"""Generator for Brann Bronzebeard's map objects (?Zj?) and story line tables (0.89.0, Stop 1).

  python3 tools/shattered-legacies/content/adventurer.py

Writes:
  - mapdata/WarcraftLegacies/UnitData/{HZj0,hZj7,hZja,hZjb,hZjg,hZjh,eZj1,nZjk,nZjm,hZjt,nZju}.json
  - mapdata/WarcraftLegacies/AbilityData/{AZj0..AZji, AZ50..AZ69}.json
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


def write_stock_override(folder, code, mods):
    """In-place modification of a stock object (NewId omitted -> BaseAbilities/BaseItems in War3Net)."""
    path = MAP / folder / f"{code}.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    obj = {"OldId": code, "Unk": [0], "Modifications": mods}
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

    # AZj2: Relic Savant (kept as hidden reference; auto-ranks at L3/7/11/15 via BrannTalents, no hero skill button)
    write_obj("AbilityData", "AZj2", "AEev", [
        field("aher", 0), field("alev", 4),
        field("anam", "Relic Savant", TEXT), field("ansf", "(Brann Innate)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNElunesBlessing.blp", TEXT),
        field("abpx", 0), field("abpy", -11),
        *per_level("Eev1", [0.0] * 4, UNREAL, 1),
        *per_level("atp1", [f"Relic Savant - Rank {i}" for i in range(1, 5)], TEXT),
        *per_level("aub1", [
            f"Innate (auto-ranks at Lv 3/7/11/15): deals +{d}% damage to creeps, constructs and bosses and takes {r}% less damage from them."
            for d, r in ((10, 3), (14, 5), (17, 8), (20, 10))
        ], TEXT),
    ])

    # AZj3: R -- Awaken Titan Watcher (hero ANcl, 3 levels at 6 / 12 / 18)
    write_obj("AbilityData", "AZj3", "ANcl", [
        field("aher", 1), field("alev", 3), field("arlv", 6), field("alsk", 6),
        field("anam", "Awaken Titan Watcher", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNDwarfGolem.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNDwarfGolem.blp", TEXT),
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

    # AZj4: Surveyor's Kit item ability (aite=1, instant ANcl on IZj9; frees D for active gear)
    write_obj("AbilityData", "AZj4", "ANcl", [
        field("aher", 0), field("aite", 1), field("alev", 1),
        field("anam", "Survey", TEXT), field("ansf", "(Surveyor's Kit)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNRevealingLightnewalt.blp", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "farsight", TEXT, 1, 6),
        field("acdn", 3.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Surveyor's Kit", TEXT, 1),
        field("aub1", "Plants a surveyor's tripod pointing toward the active dig site or boundary stone (works while mounted). Far (over 1400), Warmer (600-1400), Hot (under 600), or digs within 150.", TEXT, 1),
    ])

    # AZjm: Explorer's Field Flask item ability (aite=1, instant ANcl on IZjg, 200 HP + 60 Mana over 10 s, breaks on hit)
    write_obj("AbilityData", "AZjm", "ANcl", [
        field("aher", 0), field("aite", 1), field("alev", 1),
        field("anam", "Field Flask", TEXT), field("ansf", "(Brann Flask)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNPotionOfRestoration.blp", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "replenish", TEXT, 1, 6),
        field("acdn", 12.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Drink Field Flask", TEXT, 1),
        field("aub1", "Restores 200 life and 60 mana over 10 s (250 life / 75 mana with League Quartermaster). Taking damage interrupts the sip. Refills at any League Workshop.", TEXT, 1),
    ])

    # AZjn: Watcher Provoke (ANta Taunt for Ancient Vigil talent; forces creeps within 500 to attack Watcher)
    write_obj("AbilityData", "AZjn", "ANta", [
        field("aher", 0), field("alev", 1),
        field("anam", "Watcher Provoke", TEXT), field("ansf", "(Brann Talent)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNTaunt.blp", TEXT),
        field("abpx", 0), field("abpy", -11),
        field("acdn", 8.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("aare", 500.0, UNREAL, 1),
        field("atar", "enemies,ground,neutral", TEXT, 1),
        field("atp1", "Provoke", TEXT, 1),
        field("aub1", "Forces nearby neutral creeps within 500 to attack the Titan Watcher.", TEXT, 1),
    ])

    # AZjo: Explorer's Banner Aura (AOae Endurance Aura on Beacon: +15% ally attack speed in Beacon light)
    write_obj("AbilityData", "AZjo", "AOae", [
        field("aher", 0), field("alev", 1),
        field("anam", "Explorer's Banner", TEXT), field("ansf", "(Brann Talent)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNCommand.blp", TEXT),
        field("abpx", 0), field("abpy", -11),
        field("Oae1", 0.0, UNREAL, 1, 1),
        field("Oae2", 0.15, UNREAL, 1, 2),
        field("aare", 650.0, UNREAL, 1),
        field("atar", "air,ground,friend,self,vuln,invu", TEXT, 1),
        field("atp1", "Explorer's Banner", TEXT, 1),
        field("aub1", "Allies in the Beacon's light attack 15% faster and deal bonus damage to Bosses (+25%), creeps (+10%) and enemies (+6%).", TEXT, 1),
    ])

    # AZj5: F -- Saddle Up (innate unit ANcl, 1 level, instant -> scripted 3 s channel + mount).
    write_obj("AbilityData", "AZj5", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Saddle Up", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNBrannRam.blp", TEXT),
        field("abpx", 1), field("abpy", 1), field("ahky", "F", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "berserk", TEXT, 1, 6),
        field("acdn", 0.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Saddle Up [|cffffcc00F|r]", TEXT, 1),
        field("aub1", "After a 3-second mount channel, Brann rides his ram at 400 speed until he attacks, casts or takes damage (8 s cooldown after dismounting, 1 s if interrupted). Not usable in dungeons or boss arenas.", TEXT, 1),
    ])

    # AZjj: F -- Land (on Brann's Gryphon hZj9, unit ANcl, 1 level, instant)
    write_obj("AbilityData", "AZjj", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Land", TEXT), field("ansf", "(Brann Gryphon)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNBrannGryphon.blp", TEXT),
        field("abpx", 1), field("abpy", 1), field("ahky", "F", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "unimmolation", TEXT, 1, 6),
        field("acdn", 0.5, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Land [|cffffcc00F|r]", TEXT, 1),
        field("aub1", "Lands Brann Bronzebeard on clear walkable ground (8 s cooldown before mounting again).", TEXT, 1),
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

    # AZjk: Brann-side Recall [W] (hidden while AZj1 is off cooldown; shown in slot (1,2) while Beacon burns & AZj1 on CD)
    write_obj("AbilityData", "AZjk", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Recall to Beacon", TEXT), field("ansf", "(Brann W)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNMassTeleport.blp", TEXT),
        field("abpx", 1), field("abpy", 2), field("ahky", "W", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "blink", TEXT, 1, 6),
        field("acdn", 0.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Recall to Beacon [|cffffcc00W|r]", TEXT, 1),
        field("aub1", "Channels 4 s to teleport Brann back to his active Expedition Beacon (up to 3000 range). Any damage cancels it.", TEXT, 1),
    ])

    # AZjl: Brann-side Titan Slam [R] (hidden when Watcher absent/used; shown in slot (3,2) while Watcher lives & Slam unused)
    write_obj("AbilityData", "AZjl", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Titan Slam", TEXT), field("ansf", "(Brann R)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNThunderClap.blp", TEXT),
        field("abpx", 3), field("abpy", 2), field("ahky", "R", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "roar", TEXT, 1, 6),
        field("acdn", 0.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Titan Slam [|cffffcc00R|r]", TEXT, 1),
        field("aub1", "Commands your Titan Watcher to slam the ground, removing 1 Break Bar pip (2 with Titan collection) or stunning nearby creeps.", TEXT, 1),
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

    # AZja: Commission the Explorers' League (Hourglass button (3, 1), instant ANcl)
    write_obj("AbilityData", "AZja", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Commission the Explorers' League", TEXT), field("ansf", "(Hourglass)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", TEXT),
        field("abpx", 3), field("abpy", 1), field("ahky", "X", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "cloudoffog", TEXT, 1, 6),
        field("acdn", 1.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Commission the Explorers' League [|cffffcc00X|r]", TEXT, 1),
        field("aub1", "Opens the Explorers' League contract board to hire Brann Bronzebeard for regional, open or event work.", TEXT, 1),
    ])

    # AZjc: Cloak of Shadows item active (instant ANcl, item ability aite=1, hides up to 6 non-combat units for 45 s)
    write_obj("AbilityData", "AZjc", "ANcl", [
        field("aher", 0), field("aite", 1), field("alev", 1),
        field("anam", "Cloak of Shadows", TEXT), field("ansf", "(Brann Gadget)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNCloakOfFlames.blp", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "invisibility", TEXT, 1, 6),
        field("acdn", 45.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Cloak of Shadows", TEXT, 1),
        field("aub1", "Shrouds up to 6 nearby non-combat units (mules, workers, companions) within 400 in invisibility for 45 seconds. Never hides Brann or heroes.", TEXT, 1),
    ])

    # Stop 3 abilities: V0-L7R-0N (AZjd..AZjh) + Hunter Rumours (AZji)
    # AZjd: Weapons Online (passive info icon showing damage/range/armor while Brann is inside V0-L7R-0N)
    write_obj("AbilityData", "AZjd", "Aamk", [
        field("aher", 0), field("alev", 1),
        field("anam", "Weapons Online", TEXT), field("ansf", "(V0-L7R-0N)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNSteamTank.blp", TEXT),
        field("abpx", 0), field("abpy", 1),
        field("Istr", 0, INT, 1, 1), field("Iagi", 0, INT, 1, 2), field("Iint", 0, INT, 1, 3),
        field("atp1", "Weapons Online (Brann Inside)", TEXT, 1),
        field("aub1", "V0-L7R-0N's cannons are online: 180 Chaos splash damage, 600 range, 8 Boss armor, 230 move speed.", TEXT, 1),
    ])

    # AZje: Rocket Strike (point target, 14 s cd, 300 radius, 2.0 s delay, 250 dmg)
    write_obj("AbilityData", "AZje", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Rocket Strike", TEXT), field("ansf", "(V0-L7R-0N)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNClusterRockets.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 2, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "clusterrockets", TEXT, 1, 6),
        field("acdn", 14.0, UNREAL, 1), field("amcs", 0, INT, 1), field("aran", 900.0, UNREAL, 1),
        field("atp1", "Rocket Strike [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Fires a delayed salvo at target area (300 radius, 2.0 s warning, 250 damage).", TEXT, 1),
    ])

    # AZjf: Laser Barrage (point target, 35 s cd, 120 deg sweep for 3 s, 100 dmg/contact)
    write_obj("AbilityData", "AZjf", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Laser Barrage", TEXT), field("ansf", "(V0-L7R-0N)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNStarfall.blp", TEXT),
        field("abpx", 1), field("abpy", 2), field("ahky", "W", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 2, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "shockwave", TEXT, 1, 6),
        field("acdn", 35.0, UNREAL, 1), field("amcs", 0, INT, 1), field("aran", 700.0, UNREAL, 1),
        field("atp1", "Laser Barrage [|cffffcc00W|r]", TEXT, 1),
        field("aub1", "Sweeps a titan beam through 120 degrees over 3 seconds, dealing 100 damage per contact.", TEXT, 1),
    ])

    # AZjg: Proximity Mines (instant, 30 s cd, 6 mines around titan, 150 dmg each)
    write_obj("AbilityData", "AZjg", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Proximity Mines", TEXT), field("ansf", "(V0-L7R-0N)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNGoblinLandMine.blp", TEXT),
        field("abpx", 2), field("abpy", 2), field("ahky", "E", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "stasistrap", TEXT, 1, 6),
        field("acdn", 30.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Proximity Mines [|cffffcc00E|r]", TEXT, 1),
        field("aub1", "Deploys 5 visible proximity mines around V0-L7R-0N for 60 seconds (150 damage each on detonation).", TEXT, 1),
    ])

    # AZjh: Orbital Drop (point target, 600 s cd, 10 s channel, 3 Favor after first free drop)
    write_obj("AbilityData", "AZjh", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Orbital Drop", TEXT), field("ansf", "(V0-L7R-0N)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNInfernalFlameCannon.blp", TEXT),
        field("abpx", 3), field("abpy", 2), field("ahky", "R", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 2, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "massteleport", TEXT, 1, 6),
        field("acdn", 600.0, UNREAL, 1), field("amcs", 0, INT, 1), field("aran", 99999.0, UNREAL, 1),
        field("atp1", "Orbital Drop [|cffffcc00R|r]", TEXT, 1),
        field("aub1", "Channels 10 s (first drop free to sworn capital, then 3 Favor) to drop V0-L7R-0N onto a friendly CP or capital.", TEXT, 1),
    ])

    # AZji: Rumours (Hourglass (3, 1) button for evil hunters: 30 gold, 3 turns cd, reveals Brann's region)
    write_obj("AbilityData", "AZji", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Rumours of the Dwarf", TEXT), field("ansf", "(Hourglass Hunter)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", TEXT),
        field("abpx", 3), field("abpy", 1), field("ahky", "X", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "farsight", TEXT, 1, 6),
        field("acdn", 180.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Rumours of the Dwarf [|cffffcc00X|r]", TEXT, 1),
        field("aub1", "Pay 30 gold (once per 3 turns) to learn which region Brann Bronzebeard was last seen in.", TEXT, 1),
    ])


# 0.89.2: the buttons of Brann's buildings. Each is an instant Channel with an order of its own (two Channels with the same
# order on one unit: a click casts the wrong one). Names, texts and pictures are set by the code (Brann/CommandButtons.cs).
GRID_KEYS = ["QWER", "ASDF", "ZXCV"]
BUTTON_ORDERS = [
    "avatar", "battleroar", "berserk", "divineshield", "fanofknives",
    "frenzy", "howlofterror", "immolation", "manashieldon", "metamorphosis",
    "mirrorimage", "replenish", "resurrection", "roar", "spiritwolf",
    "starfall", "stomp", "taunt", "thunderclap", "tranquility",
]


def button(code, name, x, y, order, icon="BTNScroll"):
    key = GRID_KEYS[y][x]
    write_obj("AbilityData", code, "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", name, TEXT), field("ansf", "(Brann button)", TEXT),
        field("aart", f"ReplaceableTextures\\CommandButtons\\{icon}.blp", TEXT),
        field("abpx", x), field("abpy", y), field("ahky", key, TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", BUTTON_ORDERS[order], TEXT, 1, 6),
        field("acdn", 0.5, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", name, TEXT, 1), field("aub1", name, TEXT, 1),
    ])


def write_buttons():
    # Contract Board: twelve places (Contracts/ContractBoard.cs says whose place is where)
    for i, c in enumerate("0123456789ab"):
        button(f"AZ5{c}", f"Contract {i + 1}", i % 4, i // 4, i)
    # League Office (World/LeagueOffice.cs)
    office = [
        ("c", "Job 1", 0, 0, "BTNScrollOfProtection"), ("d", "Job 2", 1, 0, "BTNScrollOfProtection"),
        ("e", "Give up job 1", 2, 0, "BTNCancel"), ("f", "Give up job 2", 3, 0, "BTNCancel"),
        ("g", "Where do I dig?", 0, 1, "BTNGatherGold"), ("h", "Nearest workshop", 1, 1, "BTNDwarvenTreasury"),
        ("i", "Nearest travel master", 2, 1, "BTNGryphonRider"),
        ("j", "Choice 1", 0, 1, "BTNScroll"), ("k", "Choice 2", 1, 1, "BTNScroll"), ("l", "Choice 3", 2, 1, "BTNScroll"),
        ("m", "Gadget 1", 0, 2, "BTNEngineeringUpgrade"), ("n", "Gadget 2", 1, 2, "BTNEngineeringUpgrade"),
        ("o", "Keeper's Map", 2, 2, "BTNSpy"), ("p", "V0-L7R-0N", 3, 2, "BTNSteamTank"),
    ]
    for i, (c, name, x, y, icon) in enumerate(office):
        button(f"AZ5{c}", name, x, y, i, icon)
    # travel master, workshop, talk, titan
    for i, c in enumerate("qrs"):
        button(f"AZ5{c}", f"Travel {i + 1}", i, 0, i, "BTNGryphonRider")
    button("AZ5t", "Dig", 2, 2, 3, "BTNGatherGold")
    button("AZ5u", "Odd Job", 3, 2, 4, "BTNSpy")
    button("AZ5v", "Forge Specialty", 1, 2, 18, "BTNThoriumMelee")
    button("AZ68", "Talk", 0, 0, 5, "BTNScroll")
    button("AZ69", "Board or leave V0-L7R-0N", 3, 1, 6, "BTNLoad")
    # smith: eight offers (Equipment/Smith.cs)
    for i in range(8):
        button(f"AZ6{i}", f"Smith {i + 1}", i % 4, i // 4, i, "BTNThoriumMelee")


# 0.89.2: people that only stand there are buildings with a unit's model: no idle-worker button, no attack, no place on the
# ground taken, hidden on the minimap (uhom=1, D3), and their buttons stand alone in the command card
NPC_BUILDING = [
    field("upat", "", TEXT), field("uubs", "", TEXT), field("ushu", "Shadow", TEXT), field("ushb", "", TEXT),
    field("umki", "", TEXT), field("usei", "", TEXT), field("useu", "", TEXT), field("unbm", 0), field("uhom", 1),
]


def write_units():
    # HZj0: Brann Bronzebeard
    write_obj("UnitData", "HZj0", "Hvwd", [
        field("unam", "High Explorer", TEXT),
        field("upro", "Brann Bronzebeard", TEXT),
        field("upru", 1),
        field("unsf", "(Explorers' League)", TEXT),
        field("urac", "human", TEXT),
        field("upri", 18),
        field("ufoo", 0),
        field("upra", "INT", TEXT),
        field("uhpm", 275),
        field("ustr", 19), field("ustp", 1.9, UNREAL),
        field("uagi", 17), field("uagp", 1.5, UNREAL),
        field("uint", 24), field("uinp", 2.9, UNREAL),
        field("uaen", 3),
        field("ua1t", "hero", TEXT),
        field("ua1b", 20), field("ua1d", 1), field("ua1s", 6),
        field("ua1c", 1.9, UNREAL), field("ua1r", 650), field("uacq", 700.0, UNREAL),
        field("ua1g", "ground,air,debris,item,ward", TEXT),
        field("ua1w", "instant", TEXT),
        field("ua1m", "Abilities\\Weapons\\Rifle\\RifleImpact.mdl", TEXT),
        field("uma1", 0.0, UNREAL), field("udp1", 0.17, UNREAL), field("ubs1", 0.5, UNREAL),
        field("ua2t", "siege", TEXT),
        field("ua2b", 28), field("ua2d", 1), field("ua2s", 8),
        field("ua2c", 1.7, UNREAL), field("ua2r", 128),
        field("ua2g", "structure,tree,wall", TEXT),
        field("ua2w", "normal", TEXT),
        field("ua2m", "", TEXT),
        field("uma2", 0.0, UNREAL), field("udp2", 0.35, UNREAL), field("ubs2", 0.55, UNREAL),
        field("ucs2", "MetalHeavySlice", TEXT),
        field("umvs", 255), field("uwal", 255.0, REAL), field("urun", 255.0, REAL), field("ucol", 16.0, UNREAL),
        field("usid", 1200), field("usin", 900),
        field("uabi", "AInv,AZj5,AZjk,AZjl", TEXT),
        field("uhab", "AZj0,AZj1,AZj3,Aamk", TEXT),
        field("umdl", "war3mapImported\\BrahnBronzebeard.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("ussi", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("usnd", "Rifleman", TEXT),
        field("usca", 0.9, REAL), field("ussc", 1.1, REAL),
        field("utip", "Brann Bronzebeard", TEXT),
        field("uawt", "Revive Brann Bronzebeard", TEXT),
        field("utpr", "Revive Brann Bronzebeard", TEXT),
        field("utub", "Intelligence explorer and mercenary of the Explorers' League. Fires his Blunderbuss (Hero) at foes and swings his Dwarven Axe (Siege) against structures and walls. Can learn Concussive Blunderbuss, Expedition Beacon and Awaken Titan Watcher. Relic Savant grows automatically at levels 3, 7, 11 and 15.", TEXT),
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

    # hZjb: League Workshop (invulnerable, sight 400, collision 16). 0.89.2: Aall + Apit like every shop of this map: with
    # Apit alone the shop never finds a customer (no arrow over the hero, nothing can be bought). Ten items + the
    # buttons Dig and Odd Job; the smith has a stall of his own (hZ52).
    write_obj("UnitData", "hZjb", "nmrk", [
        field("unam", "League Workshop", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 1000), field("uaen", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("upat", "", TEXT), field("uubs", "", TEXT), field("umvs", 0),
        field("unbm", 0), field("uhom", 1),
        field("uabi", "Aall,Apit,Asid,Avul,AZ5t,AZ5u,AZ5v", TEXT),
        field("umki", "phea,pman,bspd", TEXT),
        field("umdl", "buildings\\human\\ArcaneVault\\ArcaneVault.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNDwarvenTreasury.blp", TEXT),
        field("usca", 0.6, REAL), field("ussc", 1.2, REAL),
        field("utub", "Explorers' League workshop and inn. Sells supplies, starts digs, offers Odd Jobs and is the place where Brann wakes up after a defeat (the last one he visited).", TEXT),
    ])

    # hZjg: Travel Master, one per dock (0.89.2: a building with a villager's model; as peasants the masters and all NPCs were
    # counted as idle workers). His destinations are the buttons AZ5q-AZ5s, texts set by World/Routes.cs
    write_obj("UnitData", "hZjg", "nmrk", [
        field("unam", "Travel Master", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul", TEXT), *NPC_BUILDING, field("ussc", 1.2, REAL),
        field("umdl", "units\\critters\\VillagerMan\\VillagerMan.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNVillagerMan.blp", TEXT),
        field("utub", "Arranges passage by ship, gryphon or zeppelin for Favor: one button for each destination.", TEXT),
    ])

    # hZjh: Survey / Boundary Stone / Dig Marker prop
    write_obj("UnitData", "hZjh", "oeye", [
        field("unam", "Survey Marker", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 200), field("uaen", 0), field("ucol", 0.0, UNREAL),
        field("usid", 200), field("usin", 200),
        field("utar", "ground", TEXT),
        field("uabi", "Avul,Aeth", TEXT),
        field("umdl", "Objects\\InventoryItems\\TreasureChest\\treasurechest.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", TEXT),
    ])

    # eZj1: High Explorer Magellas (N1, DwarvenPaladin.mdl, invulnerable, no food, no attack, sight 400)
    write_obj("UnitData", "eZj1", "nmrk", [
        field("unam", "High Explorer Magellas", TEXT), field("unsf", "(Explorers' League)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul,AZ68", TEXT), *NPC_BUILDING, field("ussc", 1.2, REAL),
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

    # ---- Stop 2 Bosses (Divine = Boss armor, 0 armor points, Tier I = 20000 HP, 90 dmg) ----
    # nZjn: B1 Ironaya (Uldaman, GolemStatue scale 1.8)
    write_obj("UnitData", "nZjn", "ngst", [
        field("unam", "Ironaya", TEXT), field("unsf", "(Boss B1)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("udty", "divine", TEXT), field("udef", 0),
        field("uhpm", 20000), field("ua1b", 90), field("ua1c", 1.8, UNREAL),
        field("umvs", 230), field("uabi", "", TEXT),
        field("umdl", "units\\creeps\\GolemStatue\\GolemStatue", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp", TEXT),
        field("uclr", 255), field("uclg", 220), field("uclb", 120),
        field("usca", 1.6, REAL),
        field("utub", "Titan guardian of the Uldaman map chamber. Boss armor (takes half damage from armies, full from heroes).", TEXT),
    ])

    # nZjo: B2 Stitches (Duskwood IN-3, Abomination scale 1.6, speed 60)
    write_obj("UnitData", "nZjo", "uabo", [
        field("unam", "Stitches", TEXT), field("unsf", "(Boss B2)", TEXT),
        field("urac", "undead", TEXT), field("ufoo", 0),
        field("udty", "divine", TEXT), field("udef", 0),
        field("uhpm", 20000), field("ua1b", 90), field("ua1c", 1.9, UNREAL),
        field("umvs", 150), field("uabi", "", TEXT),
        field("usca", 1.6, REAL),
        field("utub", "The hermit's terrifying abomination marching on Darkshire. Boss armor.", TEXT),
    ])

    # nZjp: B3 Mekgineer Thermaplugg (Gnomeregan IN-7 / DW-5, Tinker Robot / Gyrocopter scale 1.5)
    write_obj("UnitData", "nZjp", "ngir", [
        field("unam", "Mekgineer Thermaplugg", TEXT), field("unsf", "(Boss B3)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("udty", "divine", TEXT), field("udef", 0),
        field("uhpm", 20000), field("ua1b", 90), field("ua1c", 1.8, UNREAL),
        field("umvs", 240), field("uabi", "", TEXT),
        field("usca", 1.5, REAL),
        field("utub", "Usurper of Gnomeregan commanding six bomb chutes. Boss armor.", TEXT),
    ])

    # nZjq: Insurgent Raider (B 6.1 median: 1000 HP, 20 dps)
    write_obj("UnitData", "nZjq", "nban", [
        field("unam", "Insurgent Raider", TEXT), field("unsf", "(Insurgency)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 1000), field("ua1b", 28), field("ua1c", 1.4, UNREAL),
        field("udef", 2), field("uabi", "", TEXT),
    ])

    # nZjr: Walking Bomb (B3 Thermaplugg chute spawn)
    write_obj("UnitData", "nZjr", "ncgb", [
        field("unam", "Walking Bomb", TEXT), field("unsf", "(Thermaplugg)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 280), field("ua1b", 12), field("umvs", 240),
        field("uabi", "", TEXT),
    ])

    # nZjs: Supply Wagon (TH-2, 700 HP, neutral)
    write_obj("UnitData", "nZjs", "hmtt", [
        field("unam", "Supply Wagon", TEXT), field("unsf", "(TH-2)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 700), field("udef", 2), field("uaen", 0),
        field("umvs", 210), field("uabi", "", TEXT),
        field("umdl", "units\\critters\\PackHorse\\PackHorse.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNChestOfGold.blp", TEXT),
        field("usca", 1.1, REAL),
    ])

    # hZjw: Ward Stone (TH-3, 0.89.1). Not invulnerable: the besiegers are meant to break it; a target like any ground unit
    write_obj("UnitData", "hZjw", "oeye", [
        field("unam", "Ward Stone", TEXT), field("unsf", "(TH-3)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 600), field("udef", 2), field("uaen", 0), field("ucol", 16.0, UNREAL),
        field("usid", 400), field("usin", 400), field("utar", "ground", TEXT),
        field("uabi", "", TEXT),
        field("umdl", "units\\orc\\StasisTotem\\StasisTotem.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNStasisTrap.blp", TEXT),
        field("usca", 1.6, REAL),
        field("utub", "Three of these, burning at the same time, take a quarter off every blow against the seat.", TEXT),
    ])

    # nZj3: Infected Matriarch (EV-5, 0.89.1)
    write_obj("UnitData", "nZj3", "nqbh", [
        field("unam", "Infected Matriarch", TEXT), field("unsf", "(EV-5)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 1400), field("ua1b", 34), field("udef", 3),
        field("uabi", "", TEXT), field("usca", 1.4, REAL),
        field("uclr", 170), field("uclg", 255), field("uclb", 150),
        field("utub", "The plague began in her litter. She does not leave it.", TEXT),
    ])

    # nZjv / nZ50: Regional Militia (Liberation, TH-1). 0.89.2: fighters of their own, no worker unit; Slot/RegionalMilitia.cs
    # gives them the look of the faction's own workers. nZ50 = the same with a bow, for the Night Elves (a wisp cannot fight).
    write_obj("UnitData", "nZjv", "hfoo", [
        field("unam", "Regional Militia", TEXT), field("unsf", "(League)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0), field("ureq", "", TEXT), field("upgr", "", TEXT),
        field("uhpm", 420), field("ua1b", 16), field("udef", 2),
        field("uabi", "", TEXT), field("utyp", "", TEXT),
        field("umdl", "units\\human\\Militia\\Militia.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNMilitia.blp", TEXT),
        field("utub", "Took up arms when Brann freed the region. Goes home after a while.", TEXT),
    ])
    write_obj("UnitData", "nZ50", "earc", [
        field("unam", "Regional Militia", TEXT), field("unsf", "(League, bow)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0), field("ureq", "", TEXT), field("upgr", "", TEXT),
        field("uhpm", 340), field("ua1b", 16), field("udef", 1),
        field("uabi", "", TEXT), field("utyp", "", TEXT),
        field("utub", "Took up arms when Brann freed the region. Goes home after a while.", TEXT),
    ])

    # hZ50 / hZ51 / hZ52: Contract Board, League Office (beside the Hourglasses) and the smith's stall at every workshop
    write_obj("UnitData", "hZ50", "nmrk", [
        field("unam", "Contract Board", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0), field("uhpm", 1000), field("uaen", 0),
        field("usid", 400), field("usin", 400), field("uabi", "Avul", TEXT), *NPC_BUILDING,
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSpellBookBLS.blp", TEXT),
        field("usca", 0.45, REAL), field("ussc", 2.5, REAL),
        field("utub", "One button for every faction that has work for Brann. Reading: hold the mouse over a button. Accepting: click it.", TEXT),
    ])
    write_obj("UnitData", "hZ51", "nmrk", [
        field("unam", "League Office", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0), field("uhpm", 1000), field("uaen", 0),
        field("usid", 400), field("usin", 400), field("uabi", "Avul", TEXT), *NPC_BUILDING,
        field("umdl", "buildings\\human\\ArcaneVault\\ArcaneVault.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNArcaneVault.blp", TEXT),
        field("usca", 0.6, REAL), field("ussc", 2.5, REAL),
        field("utub", "Brann's running jobs, a finder for digs, workshops and travel masters, and his gadgets.", TEXT),
    ])
    write_obj("UnitData", "hZ52", "nmrk", [
        field("unam", "League Smith", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0), field("uhpm", 500), field("uaen", 0),
        field("usid", 200), field("usin", 200), field("ucol", 16.0, UNREAL), field("uabi", "Avul", TEXT), *NPC_BUILDING,
        field("umdl", "Units\\Creeps\\HeroTinker\\HeroTinker.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroTinker.blp", TEXT),
        field("usca", 0.7, REAL), field("ussc", 1.2, REAL),
        field("utub", "Forges and upgrades equipment and buys spare relics. A button for everything he can do with what Brann carries.", TEXT),
    ])

    # eZj2: Springspindle Fizzlegear (N2, Unit_DwarfEngineer.mdl)
    write_obj("UnitData", "eZj2", "nmrk", [
        field("unam", "Springspindle Fizzlegear", TEXT), field("unsf", "(Explorers' League)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul,AZ68", TEXT), *NPC_BUILDING, field("ussc", 1.2, REAL),
        field("umdl", "Units\\Creeps\\HeroTinker\\HeroTinker.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroTinker.blp", TEXT),
        field("usca", 0.7, REAL),
        field("utub", "Explorers' League engineer. Crafts tier II and III gadgets in Gadgetzan once rescued.", TEXT),
    ])

    # eZj3: Contract Witness (N11, villager renamed per contract)
    write_obj("UnitData", "eZj3", "nmrk", [
        field("unam", "Local Witness", TEXT), field("unsf", "(Contract)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 400), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul,AZ68", TEXT), *NPC_BUILDING, field("ussc", 1.2, REAL),
        field("umdl", "units\\critters\\VillagerMan\\VillagerMan.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNVillagerMan.blp", TEXT),
    ])

    # Stop 3 units: V0-L7R-0N (hZj5), Wreck (hZj6), Undead Brann skin (HZj3), Legion Impostor (HZj4),
    # Custodian (eZj4), Purifier (eZj5), Krastinov (eZj6), Obelisk Scout (eZj7), Sivara (nZjw), Behemoth (nZjx), Sjonnir (nZjy)
    write_obj("UnitData", "hZj5", "hmtt", [
        field("unam", "V0-L7R-0N (empty)", TEXT), field("unsf", "(Titan)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 9000), field("udef", 8), field("udty", "divine", TEXT),
        field("ua1b", 180), field("ua1d", 1), field("ua1s", 1), field("ua1c", 1.6, UNREAL),
        field("ua1r", 600), field("ua1t", "chaos", TEXT), field("ua1g", "ground,structure,debris,air", TEXT),
        field("umvs", 230), field("ucol", 64.0, UNREAL),
        field("usid", 1200), field("usin", 900),
        field("uabi", "AZe2,Achd,Aloa,Adro", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSteamTank.blp", TEXT),
        field("usca", 1.6, REAL),
        field("utub", "Mimiron's ancient combat titan. Requires Brann Bronzebeard aboard to move and fire.", TEXT),
    ])

    write_obj("UnitData", "hZj6", "hmtt", [
        field("unam", "Wreck of V0-L7R-0N", TEXT), field("unsf", "(Titan Wreck)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 1000), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 48.0, UNREAL),
        field("uabi", "Avul", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSteamTank.blp", TEXT),
        field("uclr", 120), field("uclg", 120), field("uclb", 120),
        field("usca", 1.5, REAL),
    ])

    write_obj("UnitData", "HZj1", "Hvwd", [
        field("unam", "High Explorer", TEXT), field("upro", "Brann Bronzebeard", TEXT),
        field("upru", 1), field("unsf", "(Mounted Skin)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 275), field("umvs", 400),
        field("uabi", "AInv,AZj5,AZjk,AZjl", TEXT), field("uhab", "AZj0,AZj1,AZj3,Aamk", TEXT),
        field("umdl", "war3mapImported\\BrannRam.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNBrannRam.blp", TEXT),
        field("ussi", "ReplaceableTextures\\CommandButtons\\BTNBrannRam.blp", TEXT),
        field("usnd", "Rifleman", TEXT),
        field("usca", 0.9, REAL), field("ussc", 1.1, REAL),
    ])

    write_obj("UnitData", "hZj9", "hgry", [
        field("unam", "Brann Bronzebeard", TEXT), field("unsf", "(Gryphon)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 650), field("udef", 5), field("umvs", 440),
        field("umvt", "fly", TEXT), field("umvh", 160.0, UNREAL), field("umvf", 160.0, UNREAL),
        field("utar", "air", TEXT), field("ucol", 16.0, UNREAL),
        field("usid", 1200), field("usin", 900),
        field("uaen", 1), field("ua1t", "hero", TEXT),
        field("ua1b", 42), field("ua1d", 2), field("ua1s", 8),
        field("ua1c", 1.55, UNREAL), field("ua1r", 550), field("uacq", 650.0, UNREAL),
        field("ua1g", "air", TEXT),
        field("ua1w", "missile", TEXT),
        field("ua1m", "Abilities\\Weapons\\GryphonRiderMissile\\GryphonRiderMissile.mdl", TEXT),
        field("uma1", 900.0, UNREAL), field("udp1", 0.3, UNREAL), field("ubs1", 0.5, UNREAL),
        field("uabi", "AZjj", TEXT),
        field("umdl", "war3mapImported\\BrannGryphon.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNBrannGryphon.blp", TEXT),
        field("ussi", "ReplaceableTextures\\CommandButtons\\BTNBrannGryphon.blp", TEXT),
        field("usnd", "GryphonRider", TEXT),
        field("usca", 1.05, REAL), field("ussc", 1.2, REAL),
        field("utub", "Brann Bronzebeard riding a Wildhammer gryphon. Flies over units and trees (still bound by map flight barriers) with a strong stormhammer throw that scales with Brann's level. Can only attack flying enemies (cannot attack ground units). Use Land [F] on walkable ground to dismount.", TEXT),
    ])

    write_obj("UnitData", "HZj3", "Hvwd", [
        field("unam", "Risen Explorer", TEXT), field("upro", "Brann Bronzebeard, Risen", TEXT),
        field("upru", 1), field("unsf", "(Undead Skin)", TEXT),
        field("urac", "undead", TEXT), field("ufoo", 0),
        field("uhpm", 275), field("umvs", 255), field("uwal", 255.0, REAL), field("urun", 255.0, REAL),
        field("uabi", "AInv,AZj5,AZjk,AZjl", TEXT), field("uhab", "AZj0,AZj1,AZj3,Aamk", TEXT),
        field("umdl", "war3mapImported\\BrahnBronzebeard.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("ussi", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("usnd", "Rifleman", TEXT),
        field("uclr", 135), field("uclg", 165), field("uclb", 185),
        field("usca", 0.9, REAL),
    ])

    write_obj("UnitData", "HZj4", "Hvwd", [
        field("unam", "High Explorer", TEXT), field("upro", "Brann Bronzebeard", TEXT),
        field("upru", 1), field("unsf", "(Legion Impostor)", TEXT),
        field("urac", "demon", TEXT), field("ufoo", 0),
        field("uhpm", 600), field("ua1b", 40), field("umvs", 270),
        field("uabi", "", TEXT), field("uhab", "", TEXT),
        field("umdl", "war3mapImported\\BrahnBronzebeard.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("ussi", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("usca", 0.9, REAL),
    ])

    write_obj("UnitData", "eZj4", "ncgb", [
        field("unam", "The Custodian", TEXT), field("unsf", "(Mimiron's Tomb)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul,AZ68", TEXT),
        field("uclr", 180), field("uclg", 180), field("uclb", 180),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNClockWerkGoblin.blp", TEXT),
    ])

    write_obj("UnitData", "eZj5", "nmrk", [
        field("unam", "Purification Keeper", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul,AZ68", TEXT), *NPC_BUILDING, field("ussc", 1.2, REAL),
        field("umdl", "units\\human\\Priest\\Priest.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNPriest.blp", TEXT),
    ])

    write_obj("UnitData", "eZj6", "unec", [
        field("unam", "Doctor Krastinov", TEXT), field("unsf", "(The Butcher)", TEXT),
        field("urac", "undead", TEXT), field("ufoo", 0),
        field("uhpm", 3000), field("udef", 4), field("ua1b", 45), field("umvs", 220),
        field("usid", 900), field("usin", 900),
        field("uabi", "", TEXT),
        field("umdl", "units\\undead\\Necromancer\\Necromancer.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNNecromancer.blp", TEXT),
        field("usca", 1.35, REAL),
    ])

    write_obj("UnitData", "eZj7", "nmrk", [
        field("unam", "League Scout", TEXT), field("unsf", "(Obelisk)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 400), field("uaen", 0), field("umvs", 0),
        field("usid", 400), field("usin", 400), field("ucol", 16.0, UNREAL),
        field("uabi", "Avul,AZ68", TEXT), *NPC_BUILDING, field("ussc", 1.2, REAL),
        field("umdl", "units\\human\\Rifleman\\Rifleman.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNRifleman.blp", TEXT),
    ])

    write_obj("UnitData", "nZjw", "nnsw", [
        field("unam", "Commander Sivara", TEXT), field("unsf", "(Boss B11a)", TEXT),
        field("urac", "naga", TEXT), field("ufoo", 0),
        field("uhpm", 50000), field("udef", 0), field("udty", "divine", TEXT),
        field("ua1b", 180), field("ua1c", 1.8, UNREAL), field("umvs", 260),
        field("usid", 1200), field("usin", 900),
        field("uabi", "", TEXT),
        field("umdl", "units\\naga\\NagaSiren\\NagaSiren.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSeaWitch.blp", TEXT),
        field("usca", 1.55, REAL),
    ])

    write_obj("UnitData", "nZjx", "nsel", [
        field("unam", "Blackwater Behemoth", TEXT), field("unsf", "(Boss B11b)", TEXT),
        field("urac", "naga", TEXT), field("ufoo", 0),
        field("uhpm", 75000), field("udef", 0), field("udty", "divine", TEXT),
        field("ua1b", 240), field("ua1c", 2.0, UNREAL), field("umvs", 220),
        field("usid", 1200), field("usin", 900),
        field("uabi", "", TEXT),
        field("umdl", "units\\creeps\\SeaElemental\\SeaElemental.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSeaElemental.blp", TEXT),
        field("usca", 1.9, REAL),
    ])

    write_obj("UnitData", "nZjy", "ngst", [
        field("unam", "Sjonnir the Ironshaper", TEXT), field("unsf", "(Boss B12)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 75000), field("udef", 0), field("udty", "divine", TEXT),
        field("ua1b", 240), field("ua1c", 1.8, UNREAL), field("umvs", 250),
        field("usid", 1200), field("usin", 900),
        field("uabi", "", TEXT),
        field("umdl", "units\\human\\HeroMountainKing\\HeroMountainKing.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroMountainKing.blp", TEXT),
        field("uclr", 110), field("uclg", 110), field("uclb", 130),
        field("usca", 1.7, REAL),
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

    # IZja: Cloak of Shadows (classic item with 5 charges, works in both normal and 3.0 maps, EV-4 default)
    write_obj("ItemData", "IZja", "sreg", [
        field("unam", "Cloak of Shadows", TEXT),
        field("iabi", "AZjc", TEXT),
        field("icid", "AIvi", TEXT),
        field("igol", 120), field("ilum", 0),
        field("iuse", 5), field("iusa", 1), field("iper", 1), field("idro", 0), field("ipaw", 0),
        field("iico", "ReplaceableTextures\\CommandButtons\\BTNCloakOfFlames.blp", TEXT),
        field("utip", "Cloak of Shadows", TEXT),
        field("utub", "Hides up to 6 friendly non-combat units (mules, workers, companions) within 400 for 45 seconds. 5 charges.", TEXT),
    ])

    # IZjb..IZjf: Boss Cores & Tidestone Key (undroppable, iusa=0, only Brann can pick up)
    cores = [
        ("IZjb", "Lens of the Makers", "Boss core dropped by Ironaya. Used at the Ironforge great forge to craft a Titan item."),
        ("IZjc", "Stitched Heart", "Boss core dropped by Stitches. Used at the Ironforge great forge to craft a Titan item."),
        ("IZjd", "Pocket Reactor", "Boss core dropped by Mekgineer Thermaplugg. Used at the Ironforge great forge to craft a Titan item."),
        ("IZje", "Tidestone of Golganneth", "Key item dropped by Commander Sivara. Unlocks the diving bell into dormant Nazjatar for Brann alone."),
        ("IZjf", "Abyssal Pearl", "Boss core dropped by the Blackwater Behemoth. Strongest core for the Ironforge great forge."),
    ]
    for code, name, tip in cores:
        write_obj("ItemData", code, "ches", [
            field("unam", name, TEXT),
            field("iabi", "", TEXT),
            field("igol", 0), field("ilum", 0),
            field("iusa", 0), field("idro", 0), field("ipaw", 0), field("iper", 0),
            field("iico", "ReplaceableTextures\\CommandButtons\\BTNGem.blp", TEXT),
            field("utip", name, TEXT),
            field("utub", tip, TEXT),
        ])


    # IZj9: Surveyor's Kit (unlosable starter item in slot 2; replaces D Survey button, no charges)
    write_obj("ItemData", "IZj9", "sreg", [
        field("unam", "Surveyor's Kit", TEXT),
        field("iabi", "AZj4", TEXT),
        field("icid", "AIfs", TEXT),
        field("igol", 0), field("ilum", 0),
        field("iuse", 0), field("iusa", 1), field("iper", 0), field("idro", 0), field("ipaw", 0),
        field("iico", "ReplaceableTextures\\CommandButtons\\BTNRevealingLightnewalt.blp", TEXT),
        field("utip", "Surveyor's Kit", TEXT),
        field("utub", "Unlosable Explorers' League surveying tripod (no charges). Far (over 1400), Warmer (600-1400), Hot (under 600), or digs within 150. Works while mounted.", TEXT),
    ])

    # IZjg: Explorer's Field Flask (unlosable starter item in slot 3; 3 sips, refills at any League Workshop)
    write_obj("ItemData", "IZjg", "sreg", [
        field("unam", "Field Flask", TEXT),
        field("iabi", "AZjm", TEXT),
        field("icid", "AIrl", TEXT),
        field("igol", 0), field("ilum", 0),
        field("iuse", 3), field("iusa", 1), field("iper", 0), field("idro", 0), field("ipaw", 0),
        field("iico", "ReplaceableTextures\\CommandButtons\\BTNPotionOfRestoration.blp", TEXT),
        field("utip", "Field Flask", TEXT),
        field("utub", "Unlosable dwarven canteen (3 sips, or 5 with League Quartermaster). Restores 200 life and 60 mana over 10 s. Taking damage interrupts the sip. Refills at any League Workshop.", TEXT),
    ])

    # Retire old IZ70..IZ7b bag proxy items (replaced by direct E/D command-bar abilities AZ70..AZ7c)
    for old_proxy in (MAP / "ItemData").glob("IZ7*.json"):
        old_proxy.unlink()

    # AZ70..AZ7c: command-bar unit abilities (aite=0, aher=0) dynamically added/removed on E (trinkets) and D (gear)
    # (suffix, slot_key, x, y, name, cd, icon, order, tip)
    actives = [
        ("0", "D", 2, 1, "Claw of Ironaya", 60.0, "BTNClawsOfAttack", "banish", "Gear [D]: Removes 1 Break Bar pip from a nearby boss (once per boss)."),
        ("1", "E", 2, 2, "Flash Powder", 60.0, "BTNFlare", "cripple", "Trinket [E]: Enemies within 250 cannot attack for 1.25 s."),
        ("2", "E", 2, 2, "Gnomish Net", 45.0, "BTNEnsnare", "ensnare", "Trinket [E]: Roots nearest non-hero enemy within 600 for 2.5 s."),
        ("3", "E", 2, 2, "Stoneform Charm", 60.0, "BTNStoneForm", "howlofterror", "Trinket [E]: Takes 50% less damage for 3.5 s, cannot attack."),
        ("4", "E", 2, 2, "Titan Key", 45.0, "BTNChestOfGold", "innerfire", "Trinket [E]: Removes 1 Break Bar pip from a boss within 700 (no cooldown if none nearby)."),
        ("5", "E", 2, 2, "Signal Flare", 60.0, "BTNSpy", "faeriefire", "Trinket [E]: Reveals 1100 radius with True Sight for 12 s."),
        ("6", "E", 2, 2, "Cloak of Shadows", 90.0, "BTNCloakOfFlames", "windwalk", "Trinket [E]: Hides up to 6 friendly non-combat units within 400 for 45 s."),
        ("7", "E", 2, 2, "Lucky Compass", 180.0, "BTNRevealingLightnewalt", "manaflareon", "Trinket [E]: Next Survey reveals the exact dig spot."),
        ("8", "D", 2, 1, "Flail of the Deep", 30.0, "BTNThunderClap", "fanofknives", "Gear [D]: Deals 180 damage to creeps within 250."),
        ("9", "D", 2, 1, "Battering Boots", 40.0, "BTNBootsOfSpeed", "shockwave", "Gear [D]: Dashes 350 forward along Brann's facing."),
        ("a", "D", 2, 1, "Lantern of the Deep", 45.0, "BTNHolyBolt", "heal", "Gear [D]: Heals Brann and his Titan Watcher(s) by 25% max life."),
        ("b", "D", 2, 1, "Purging Torch", 35.0, "BTNDispelMagic", "purge", "Gear [D]: Removes harmful effects from Brann and his Titan Watcher(s)."),
        ("c", "E", 2, 2, "Weathered Flash Powder", 60.0, "BTNFlare", "curse", "Starter Trinket [E]: Enemies within 250 cannot attack for 0.9 s. Replaced by any forged trinket."),
    ]
    for suf, key, bx, by, name, cd, icon, order, tip in actives:
        aid = f"AZ7{suf}"
        write_obj("AbilityData", aid, "ANcl", [
            field("aher", 0), field("aite", 0), field("alev", 1),
            field("anam", name, TEXT), field("ansf", f"(Brann {key})", TEXT),
            field("aart", f"ReplaceableTextures\\CommandButtons\\{icon}.blp", TEXT),
            field("abpx", bx), field("abpy", by), field("ahky", key, TEXT),
            field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
            field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
            field("Ncl5", 0, INT, 1, 5), field("Ncl6", order, TEXT, 1, 6),
            field("acdn", cd, UNREAL, 1), field("amcs", 0, INT, 1),
            field("atp1", f"{name} [|cffffcc00{key}|r]", TEXT, 1), field("aub1", tip, TEXT, 1),
        ])


def write_patch3_talents():
    """Brann's Patch 3.0 Backpack (IZ1z), Talent Tree (AZ8t), and 18 Talent abilities (AZ80..AZ8h)."""
    p3_abil = MAP / "AbilityData.patch3"
    p3_abil.mkdir(parents=True, exist_ok=True)
    for old in p3_abil.glob("AZ8*.json"):
        old.unlink()

    # 18 talents in 6 rows x 3 cols: (code, base, icon, name, tip)
    # Direct classic/stock icons verified in SD mode (no green squares).
    # Bases: passive dummy (AEev 0%) so BrannTalents/BrannTalentHooks owns exact Boss/Creep/Player scaling symmetrically
    # across both Patch 3.0 native talent window and League Panel Talents tab.
    talents = [
        # Row 1 (Lv 6): Opening Moves
        ("AZ80", "AEev", "ReplaceableTextures\\CommandButtons\\BTNDwarvenLongRifle.blp", "Rain of Lead",
         "Attacks reduce Concussive Blunderbuss [Q] cooldown by 0.75 s (0.5 s vs players). Q deals +300 bonus Hero damage vs Bosses/Break Bars/Weak Points (+100 vs creeps, +40 vs players)."),
        ("AZ81", "AEev", "ReplaceableTextures\\CommandButtons\\BTNHumanArmorUpThree.blp", "Dwarven Grit",
         "+6 Armor. Reduces damage from boss telegraphs, beams and traps by 25%, creep attacks by 10%, and player attacks by 5%."),
        ("AZ82", "AEev", "ReplaceableTextures\\CommandButtons\\BTNRockGolem.blp", "Ancient Vigil",
         "Titan Watcher lasts 70 s (up from 40 s) and casts Provoke every 8 s, forcing neutral creeps and bosses within 500 to attack it."),
        # Row 2 (Lv 8): Boss-Hunter's Craft
        ("AZ83", "AEev", "ReplaceableTextures\\CommandButtons\\BTNCriticalStrike.blp", "Crack the Shell",
         "+40% damage vs Boss armor (+15% vs creeps, +8% vs players). Every 4th shot shatters for 3% max HP vs Bosses (max 900), +90 vs creeps, or +45 vs players."),
        ("AZ84", "AEev", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", "Weak Point Savant",
         "Weak Points last +3 s (7 s), Brann's burst rises to 8% max HP, and allies deal +50%. Q also marks targets Exposed for 4 s (+15% damage vs creeps, +8% vs players)."),
        ("AZ85", "AEev", "ReplaceableTextures\\CommandButtons\\BTNThoriumArmor.blp", "Runed Carapace",
         "Titan Watcher gains +45% HP, takes 40% less damage from boss beams/AoE, and reflects 35% melee damage back to bosses/creeps (15% to players)."),
        # Row 3 (Lv 10): Expedition Mastery
        ("AZ86", "AEev", "ReplaceableTextures\\CommandButtons\\BTNRevealingLightnewalt.blp", "Master Archaeologist",
         "Surveyor's Kit cooldown halved (1.5 s, or 1.0 s with Goggles), passive glitter from 550 (+300 Kaldorei), 30% chance of a second relic per dig, and +50% dig XP."),
        ("AZ87", "AEev", "ReplaceableTextures\\CommandButtons\\BTNPotionOfRestoration.blp", "League Quartermaster",
         "Contracts award +1 bonus Favor, travel routes are 40% faster, and Field Flask holds 5 stronger sips (250 HP / 75 Mana) and refills beside your Beacon."),
        ("AZ88", "AEev", "ReplaceableTextures\\CommandButtons\\BTNBootsOfSpeed.blp", "Trailblazer",
         "+30 base move speed, Saddle Up channel -1 s (min 1 s), mount cooldown halved (4 s), and hits below 40 damage do not dismount Brann."),
        # Row 4 (Lv 12): Under Fire
        ("AZ89", "AEev", "ReplaceableTextures\\CommandButtons\\BTNTrueShot.blp", "Rhythmic Volley",
         "Consecutive attacks on the same target grant +8% attack speed (max +40%, half vs players) and +10% Boss damage (+4% creeps, +2% players) per stack up to 5 stacks."),
        ("AZ8a", "AEev", "ReplaceableTextures\\CommandButtons\\BTNRegenerate.blp", "Explorer's Resilience",
         "Below 40% HP triggers Second Wind (heals 28% max HP over 6 s, cleanses slows, 65 s ICD). Also lifesteals 12% of damage vs Bosses, 10% vs creeps, and 4% vs players."),
        ("AZ8b", "AEev", "ReplaceableTextures\\CommandButtons\\BTNDwarfGolem.blp", "Twin Watchers",
         "Awaken Titan Watcher summons 2 Watchers, each with 70% HP and 70% damage. Both block boss beams, and only the first Slam strips Break Bar pips."),
        # Row 5 (Lv 14): Veteran's Edge
        ("AZ8c", "AEev", "ReplaceableTextures\\CommandButtons\\BTNMarksmanship.blp", "Marksmanship",
         "20% chance on attacks to fire a Vital Shot dealing 2.75x damage vs Bosses, 2.0x vs creeps, and 1.35x vs player units and heroes."),
        ("AZ8d", "AEev", "ReplaceableTextures\\CommandButtons\\BTNEvasion.blp", "Heightened Reflexes",
         "18% Evasion vs physical attacks. Dodging makes your next Q within 5 s cost 0 mana, deal +40% damage vs Bosses/creeps (+15% vs players), and stun creeps +0.6 s (heroes +0.15 s)."),
        ("AZ8e", "AEev", "ReplaceableTextures\\CommandButtons\\BTNDefend.blp", "Aegis of the Keepers",
         "Within 650 of a living Watcher, 35% of damage to Brann redirects to the Watcher. When a Watcher expires or falls, a Titan Pulse heals Brann and nearby allies for 20% max HP."),
        # Row 6 (Lv 16): Heart of the Alliance
        ("AZ8f", "AEev", "ReplaceableTextures\\CommandButtons\\BTNHolyBolt.blp", "Field Hospital",
         "Expedition Beacon heals up to 16 allies at +60% rate, and continues healing during combat (half rate in PvE/boss fights, quarter rate in PvP)."),
        ("AZ8g", "AEev", "ReplaceableTextures\\CommandButtons\\BTNCommand.blp", "Explorer's Banner",
         "Allies in Beacon light gain +15% attack speed and deal +25% damage vs Boss armor (+10% vs creeps, +6% vs players)."),
        ("AZ8h", "AEev", "ReplaceableTextures\\CommandButtons\\BTNMassTeleport.blp", "Leave No Dwarf Behind",
         "Beacon Recall [W] brings up to 5 nearby allied units (within 400) with Brann, cuts channel to 2.5 s, and grants +20% speed for 2 s on arrival."),
    ]
    for code, base, icon, name, tip in talents:
        write_obj("AbilityData.patch3", code, base, [
            field("aher", 0), field("alev", 1),
            field("anam", name, TEXT), field("ansf", "(Brann Talent)", TEXT),
            field("aart", icon, TEXT),
            field("abpx", 0), field("abpy", -11),
            field("Eev1", 0.0, UNREAL, 1, 1),
            field("atp1", name, TEXT, 1),
            field("aub1", tip, TEXT, 1),
        ])

    # Keep stock ebua backpack untouched (working 3.0 30-slot inventory + 9 equipment slots),
    # and override stock ATua (the talent tree inside ebua) in-place with Brann's 6x3 Explorers' League talents.
    rows_str = [
        "AZ80,AZ81,AZ82",
        "AZ83,AZ84,AZ85",
        "AZ86,AZ87,AZ88",
        "AZ89,AZ8a,AZ8b",
        "AZ8c,AZ8d,AZ8e",
        "AZ8f,AZ8g,AZ8h",
    ]
    write_stock_override("AbilityData.patch3", "ATua", [
        field("aher", 0), field("alev", 6),
        field("anam", "Explorers' League Talents", TEXT), field("ansf", "(Brann)", TEXT),
        # Official Patch 3.0.1 ATal Talent Tier Abilities field is 'aabi' (Pointer=0, Level=1..6, Type=3 string).
        *per_level("aabi", rows_str, TEXT),
    ])
    for stale in (MAP / "ItemData.patch3" / "IZ1z.json", p3_abil / "AZ8t.json"):
        if stale.exists():
            stale.unlink()
    return len(talents)


def write_patch3_items():
    """6.3: Brann's Patch 3.0 equipment items in ItemData.patch3 (X16: IZ10..IZ1k, NEVER sets iusa=1)."""
    # Clear old generated IZ1* files in ItemData.patch3
    p3_dir = MAP / "ItemData.patch3"
    p3_dir.mkdir(parents=True, exist_ok=True)
    for old in p3_dir.glob("IZ1*.json"):
        old.unlink()

    # (code, 3.0 base item from patch3_objects.tsv, name, tooltip)
    # Bases chosen per equipment slot from patch3_objects.tsv so WC3 3.0 equips them in the right slot.
    # None of these set iusa (check_json.py enforces iusa==0 on every ItemData.patch3 item).
    equip_items = [
        # 8 Field items (tier 1)
        ("IZ10", "eeh1", "Miner's Goggles (Field)", "Head (Field): +3 Intelligence."),
        ("IZ11", "ebtv", "Expedition Coat (Field)", "Chest (Field): +100 Life."),
        ("IZ12", "eclg", "Rune-Reader's Gloves (Field)", "Gloves (Field): +8% Attack Speed."),
        ("IZ13", "ebhb", "Ram-Leather Boots (Field)", "Boots (Field): +15 Move Speed."),
        ("IZ14", "ecrr", "League Band (Field)", "Ring (Field): +1 All Attributes."),
        ("IZ15", "ephf", "Scoped Blunderbuss (Field)", "Primary (Field): +5 Attack Damage."),
        ("IZ16", "efgc", "Excavator's Claw (Field)", "Offhand (Field): +3 Attack Damage."),
        # 7 Relic items (tier 2)
        ("IZ17", "eeh2", "Miner's Goggles (Relic)", "Head (Relic): +6 Intelligence, Survey cooldown -1 s."),
        ("IZ18", "ebtv", "Expedition Coat (Relic)", "Chest (Relic): +200 Life, +1 Armor."),
        ("IZ19", "efrg", "Rune-Reader's Gloves (Relic)", "Gloves (Relic): +12% Attack Speed, runes and marks 1 s faster."),
        ("IZ1a", "ebof", "Ram-Leather Boots (Relic)", "Boots (Relic): +25 Move Speed, Saddle Up in 2 s."),
        ("IZ1b", "eres", "League Band (Relic)", "Ring (Relic): +2 All Attributes."),
        ("IZ1c", "ephf", "Scoped Blunderbuss (Relic)", "Primary (Relic): +12 Attack Damage, +50 Range."),
        ("IZ1d", "epfc", "Excavator's Claw (Relic)", "Offhand (Relic): +6 Attack Damage, digging takes 1 s."),
        # 7 Titan items (tier 3, max 3 equipped)
        ("IZ1e", "eeh3", "Eye of the Makers (Titan)", "Head (Titan): +10 Intelligence, reveals traps and hidden doors within 600."),
        ("IZ1f", "ebtv", "Mithril Longcoat (Titan)", "Chest (Titan): +350 Life, +2 Armor, 15% less boss cast damage."),
        ("IZ1g", "ecmg", "Hands of the Earthen (Titan)", "Gloves (Titan): +18% Attack Speed, all channels 25% faster."),
        ("IZ1h", "eboi", "Ley-Walker's Boots (Titan)", "Boots (Titan): +35 Move Speed, immune to cold/mud slow."),
        ("IZ1i", "ersb", "Signet of the Three Brothers (Titan)", "Ring (Titan): +4 All Attributes."),
        ("IZ1j", "ephf", "Titan-Bored Blunderbuss (Titan)", "Primary (Titan): +22 Attack Damage, +100 Range."),
        ("IZ1k", "epfc", "Claw of Ironaya (Titan)", "Offhand (Titan): +10 Attack Damage, once per boss removes 1 Break Bar pip."),
        # 7 Trinkets (active gadgets, max 2 active items equipped -- triggered via Field Journal / Gadget bar, iusa=0)
        ("IZ1m", "eigc", "Flash Powder", "Trinket (Active): Enemies within 250 miss for 1.0-1.5 s (60 s cd)."),
        ("IZ1n", "eigc", "Gnomish Net", "Trinket (Active): Roots a non-hero unit for 2-3 s (45 s cd)."),
        ("IZ1o", "eigc", "Stoneform Charm", "Trinket (Active): Takes 50% less damage for 3-4 s, cannot attack (60 s cd)."),
        ("IZ1p", "eigc", "Titan Key", "Trinket (Active): Removes 1 Break Bar pip from target boss (45-35 s cd)."),
        ("IZ1q", "eigc", "Signal Flare", "Trinket (Active): Reveals 900-1300 area with True Sight for 12 s (60 s cd)."),
        ("IZ1r", "eigc", "Cloak of Shadows (Trinket)", "Trinket (Active): Hides up to 6 non-combat units within 400 for 45 s (90-70 s cd)."),
        ("IZ1s", "eigc", "Lucky Compass", "Trinket (Active): Next Survey reveals the exact spot (180-120 s cd)."),
        # 5 Forsaken Kingdom specialty items (Relic tier, active/passive, iusa=0; no random stun like erfl)
        ("IZ1t", "eicc", "Frostbite Rounds", "Ring (Relic): Shots slow enemies by 30% for 3 s."),
        ("IZ1u", "epfc", "Flail of the Deep", "Offhand (Relic, Active [D]): Hits creeps within 250 (no Break Bar pip)."),
        ("IZ1v", "eboi", "Battering Boots", "Boots (Relic, Active [D]): Dashes 350 forward in a line (40 s cd)."),
        ("IZ1w", "efgc", "Lantern of the Deep", "Offhand (Relic, Active [D]): Healing pulse + 250 personal light."),
        ("IZ1x", "ephf", "Purging Torch", "Primary (Relic, Active [D]): Removes harmful effects from Brann and Watcher."),
        # Starter trinket (equipped on E at game start, replaced by any forged trinket)
        ("IZ1y", "eigc", "Weathered Flash Powder", "Starter Trinket (Active [E]): Enemies within 250 cannot attack for 0.9 s (60 s cd)."),
    ]
    for code, base, name, tip in equip_items:
        write_obj("ItemData.patch3", code, base, [
            field("unam", name, TEXT),
            field("iabi", "", TEXT),
            field("igol", 0), field("ilum", 0),
            field("iusa", 0), field("idro", 0), field("ipaw", 0), field("iper", 0),
            field("utip", name, TEXT),
            field("utub", tip, TEXT),
        ])
    return len(equip_items)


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
    write_buttons()
    write_units()
    write_items()
    p3_count = write_patch3_items()
    t_count = write_patch3_talents()
    generate_lines()
    print(f"adventurer.py: wrote {p3_count} patch3 equipment items and {t_count} patch3 talents (stock ebua backpack).")


if __name__ == "__main__":
    main()
