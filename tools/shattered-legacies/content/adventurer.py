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
    if folder.startswith("AbilityData") and base == "ANcl":
        present = {m.get("Id") for m in mods}
        extra = []
        for art_id in ("acat", "atat", "aeat"):
            if art_id not in present:
                extra.append(field(art_id, "", TEXT))
        if extra:
            mods = list(mods) + extra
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
    # AZj0: Q -- Concussive Blunderbuss (hero ANcl, 4 levels, free-aim point target with distance-scaled choke)
    write_obj("AbilityData", "AZj0", "ANcl", [
        field("aher", 1), field("alev", 4), field("arlv", 1), field("alsk", 2),
        field("anam", "Concussive Blunderbuss", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNExplosiveShot.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNExplosiveShot.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("arpx", 0), field("arpy", 0),
        field("ahky", "Q", TEXT), field("arhk", "Q", TEXT),
        field("aret", "Learn Concussive Blunderbuss - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Fires a free-aim magical buckshot blast in the chosen direction. Spread scales with click distance: click close for a wide short-range fan (115% dmg), mid-range for a balanced cone (100% front / 55% behind), or far for a tight long-range slug (900 range). Front targets take full damage and a brief stun while targets behind take reduced piercing damage. Hits ground and air, shatters 1 Boss Shield pip, and can ricochet off Void Vault walls.|n|cffffcc00Level 1|r - 100 damage, 7.5 s cooldown.|n|cffffcc00Level 2|r - 160 damage, 7 s cooldown.|n|cffffcc00Level 3|r - 220 damage, 6.5 s cooldown.|n|cffffcc00Level 4|r - 280 damage, 6 s cooldown.", TEXT),
        *per_level("Ncl1", [0.0] * 4, UNREAL, 1),
        *per_level("Ncl2", [2] * 4, INT, 2),       # point target (cast anywhere without needing a unit)
        *per_level("Ncl3", [1] * 4, INT, 3),       # visible
        *per_level("Ncl4", [0.0] * 4, UNREAL, 4),
        *per_level("Ncl5", [0] * 4, INT, 5),
        *per_level("Ncl6", ["carrionswarm"] * 4, TEXT, 6),
        *per_level("atar", ["enemies,ground,air,organic,mechanical,neutral"] * 4, TEXT),
        *per_level("acas", [0.18] * 4, UNREAL),
        *per_level("aran", [900.0] * 4, UNREAL),
        *per_level("acdn", [7.5, 7.0, 6.5, 6.0], UNREAL),
        *per_level("amcs", [25, 30, 35, 40], INT),
        *per_level("atp1", [f"Concussive Blunderbuss - [|cffffcc00Level {i}|r]" for i in range(1, 5)], TEXT),
        *per_level("aub1", [
            f"Fires a free-aim magical buckshot blast dealing {d} base damage to front targets (+stun) and reduced piercing damage behind. Click close = wide short blast, mid = balanced cone, far = thin 900-range slug."
            for d in (100, 160, 220, 280)
        ], TEXT),
    ])

    # AZ7o: Eat Bird Flesh (item instant small heal, 150 HP, independent cooldown)
    write_obj("AbilityData", "AZ7o", "AIh1", [
        field("aher", 0), field("aite", 1), field("alev", 1),
        field("anam", "Eat Bird Flesh", TEXT), field("ansf", "(Brann Item)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNMonsterLure.blp", TEXT),
        field("Ihp2", 150, INT, 1, 1),
        field("acdn", 4.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Eat Bird Flesh", TEXT, 1),
        field("aub1", "Restores 150 hit points immediately.", TEXT, 1),
    ])

    # AZ7p: Rat Pestilence (Aap3 creep Disease Cloud, 5 DPS in 150 radius for 2 s)
    write_obj("AbilityData", "AZ7p", "Aap3", [
        field("aher", 0), field("alev", 1), field("arac", "creeps", TEXT),
        field("anam", "Sewer Pestilence", TEXT), field("ansf", "(Plague Rat)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNPlagueCloud.blp", TEXT),
        field("Apl1", 2.0, UNREAL, 1, 1),
        field("Apl2", 5.0, UNREAL, 1, 2),
        field("Apl3", 0.0, UNREAL, 1, 3),
        field("aare", 150.0, UNREAL, 1),
        field("atar", "ground,enemies,organic", TEXT, 1),
        field("atp1", "Sewer Pestilence", TEXT, 1),
        field("aub1", "Carries a foul plague haze dealing 5 damage per second to nearby living enemies.", TEXT, 1),
    ])

    # AZj1: W -- Flash Powder (hero ANsi AoE Disarm, 4 levels, same native disarm base as A06U Mind Confusion)
    write_obj("AbilityData", "AZj1", "ANsi", [
        field("aher", 1), field("alev", 4), field("arlv", 1), field("alsk", 2),
        field("arac", "human", TEXT),
        field("anam", "Flash Powder", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNFlash.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNFlash.blp", TEXT),
        field("aeat", "war3mapImported\\WhiteChakraExplosion.mdl", TEXT),
        field("abpx", 1), field("abpy", 2), field("arpx", 1), field("arpy", 0),
        field("ahky", "W", TEXT), field("arhk", "W", TEXT),
        field("aret", "Learn Flash Powder - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Hurls an alchemical flashbomb that blinds enemies in the target area, stopping them from attacking. Bosses take a 3 s -25% damage flash debuff.|n|cffffcc00Level 1|r - 200 AoE, 2.5 s (1.5 s heroes), 16 s CD.|n|cffffcc00Level 2|r - 240 AoE, 3.25 s (2.0 s heroes), 15 s CD.|n|cffffcc00Level 3|r - 280 AoE, 4.0 s (2.5 s heroes), 14 s CD.|n|cffffcc00Level 4|r - 320 AoE, 4.75 s (3.0 s heroes), 13 s CD.", TEXT),
        *per_level("Nsi1", [3, 3, 3, 3], INT, 1),  # 1=Melee + 2=Ranged -> disables attacks
        *per_level("abuf", ["B00S"] * 4, TEXT),
        *per_level("aare", [200.0, 240.0, 280.0, 320.0], UNREAL),
        *per_level("adur", [2.5, 3.25, 4.0, 4.75], UNREAL),
        *per_level("ahdu", [1.5, 2.0, 2.5, 3.0], UNREAL),
        *per_level("aran", [600.0] * 4, UNREAL),
        *per_level("acdn", [16.0, 15.0, 14.0, 13.0], UNREAL),
        *per_level("amcs", [60, 65, 70, 75], INT),
        *per_level("atp1", [f"Flash Powder - [|cffffcc00Level {i}|r]" for i in range(1, 5)], TEXT),
        *per_level("aub1", [
            f"Blinds enemies in {r} AoE, stopping them from attacking for {d} s ({hd} s heroes). Bosses deal 25% less damage for 3 s."
            for r, d, hd in ((200, "2.5", "1.5"), (240, "3.25", "2.0"), (280, "4.0", "2.5"), (320, "4.75", "3.0"))
        ], TEXT),
    ])

    # AZjt: E -- Steel Trap (hero ANcl, 4 levels, point target -> places Crystal Beartrap that snaps + bleeds 6 s)
    write_obj("AbilityData", "AZjt", "ANcl", [
        field("aher", 1), field("alev", 4), field("arlv", 1), field("alsk", 2),
        field("anam", "Steel Trap", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNTrap_of_Ice.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNTrap_of_Ice.blp", TEXT),
        field("abpx", 2), field("abpy", 2), field("arpx", 2), field("arpy", 0),
        field("ahky", "E", TEXT), field("arhk", "E", TEXT),
        field("aret", "Learn Steel Trap - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Tosses a mechanical bear trap that arms after 0.75 s (lasts 45 s, max 2 active, 3 with Serrated Traps). Snaps shut on approaching enemies for burst Hero damage, a 6 s Bleed DoT (50% vs players), and a 30% slow.|n|cffffcc00Level 1|r - 60 burst + 20/s bleed (180 total).|n|cffffcc00Level 2|r - 100 burst + 35/s bleed (310 total).|n|cffffcc00Level 3|r - 140 burst + 50/s bleed (440 total).|n|cffffcc00Level 4|r - 180 burst + 65/s bleed (570 total).", TEXT),
        *per_level("Ncl1", [0.0] * 4, UNREAL, 1),
        *per_level("Ncl2", [2] * 4, INT, 2),       # point target
        *per_level("Ncl3", [1] * 4, INT, 3),
        *per_level("Ncl4", [0.0] * 4, UNREAL, 4),
        *per_level("Ncl5", [0] * 4, INT, 5),
        *per_level("Ncl6", ["web"] * 4, TEXT, 6),
        *per_level("aran", [550.0] * 4, UNREAL),
        *per_level("acdn", [14.0, 13.0, 12.0, 11.0], UNREAL),
        *per_level("amcs", [55, 60, 65, 70], INT),
        *per_level("atp1", [f"Steel Trap - [|cffffcc00Level {i}|r]" for i in range(1, 5)], TEXT),
        *per_level("aub1", [
            f"Places a mechanical trap that snaps for {b} Hero damage, bleeds {dot}/s for 6 s, and slows by 30% for 3 s (max 2 traps)."
            for b, dot in ((60, 20), (100, 35), (140, 50), (180, 65))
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

    # AZj3: R -- Gyrocopter Air Strike (hero ANcl, 3 levels at 6 / 12 / 18)
    write_obj("AbilityData", "AZj3", "ANcl", [
        field("aher", 1), field("alev", 3), field("arlv", 6), field("alsk", 6),
        field("anam", "Gyrocopter Air Strike", TEXT), field("ansf", "(Brann)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNBombardment.blp", TEXT),
        field("arar", "ReplaceableTextures\\CommandButtons\\BTNBombardment.blp", TEXT),
        field("abpx", 3), field("abpy", 2), field("arpx", 3), field("arpy", 0),
        field("ahky", "R", TEXT), field("arhk", "R", TEXT),
        field("aret", "Learn Gyrocopter Air Strike - [|cffffcc00Level %d|r]", TEXT),
        field("arut", "Signals a squadron of 5 Ironforge Gyrocopters in parallel lines after a 5 s warning (dodgeable). Carpets the 420-radius zone with mortar shells for 3 s (50% dmg vs players, 0 vs structures, breaks Boss Shield pips).|n|cffffcc00Level 1|r - 600 total carpet bomb dmg (150 s CD).|n|cffffcc00Level 2|r - 900 dmg + Centerpiece Stun Bomb (+180 dmg, 2.5 s / 1.5 s hero stun, +1 shield pip, 135 s CD).|n|cffffcc00Level 3|r - 1200 dmg + Stun Bomb (+260 dmg) + 8 s burning Napalm (60/s creeps, 30/s players AND allies, 120 s CD).", TEXT),
        *per_level("Ncl1", [0.0] * 3, UNREAL, 1),
        *per_level("Ncl2", [2] * 3, INT, 2),       # point target
        *per_level("Ncl3", [3] * 3, INT, 3),       # visible + targeting circle
        *per_level("Ncl4", [0.0] * 3, UNREAL, 4),
        *per_level("Ncl5", [0] * 3, INT, 5),
        *per_level("Ncl6", ["clusterrockets"] * 3, TEXT, 6),
        *per_level("aare", [420.0] * 3, UNREAL),
        *per_level("aran", [900.0] * 3, UNREAL),
        *per_level("acdn", [150.0, 135.0, 120.0], UNREAL),
        *per_level("amcs", [125, 150, 175], INT),
        *per_level("atp1", [f"Gyrocopter Air Strike - [|cffffcc00Level {i}|r]" for i in range(1, 4)], TEXT),
        *per_level("aub1", [
            "5 s warning, then 5 Gyrocopters carpet-bomb 420 AoE for 3 s (600 total dmg vs creeps/bosses, 50% vs players).",
            "5 s warning, then 5 Gyrocopters carpet-bomb (900 dmg) and drop a Centerpiece Stun Bomb (+180 dmg, 2.5 s / 1.5 s hero stun).",
            "5 s warning, then carpet-bomb (1200 dmg), Stun Bomb (+260 dmg), and 8 s burning Napalm (burns enemies AND allies).",
        ], TEXT),
    ])

    # AZju: Air Strike Stun Dummy (ACtb: 2.5 s creep / 1.5 s hero stun, 0 dmg, 99999 range)
    write_obj("AbilityData", "AZju", "ACtb", [
        field("aher", 0), field("alev", 1),
        field("anam", "Air Strike Stun", TEXT), field("ansf", "(Brann Dummy)", TEXT),
        field("Ctb1", 0.0, UNREAL, 1, 1),
        field("adur", 2.5, UNREAL, 1),
        field("ahdu", 1.5, UNREAL, 1),
        field("aran", 99999.0, UNREAL, 1),
        field("acdn", 0.0, UNREAL, 1),
        field("amcs", 0, INT, 1),
        field("atar", "ground,air,enemy,neutral,organic,mechanical", TEXT, 1),
    ])

    # AZsb: T -- Explorer's Satchel (Aspb Spellbook holding all utility & companion abilities)
    write_obj("AbilityData", "AZsb", "Aspb", [
        field("aher", 0), field("aite", 0), field("alev", 1),
        field("arac", "human", TEXT),
        field("anam", "Explorer's Satchel", TEXT), field("ansf", "(Brann T)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTN_cr_BagLEFT.blp", TEXT),
        field("abpx", 2), field("abpy", 1), field("ahky", "T", TEXT),
        field("spb1", "AZjw,AZjl,AZjx,AZjk,AZj4,AZjy,AZj5,AZjz,AZ7m,AZ7n", TEXT, 1, 1),
        field("spb2", 0, INT, 1, 2),
        field("spb3", 10, INT, 1, 3),
        field("spb4", 10, INT, 1, 4),
        field("spb5", "submerge", TEXT, 1, 5),
        field("atp1", "Explorer's Satchel [|cffffcc00T|r]", TEXT, 1),
        field("aub1", "Opens Brann's field kit: Call Bear [Q], Beacon [W], Survey [E], Dig Here [R], Saddle Up [Z], Switch Mount [X], Keeper's Map [C], and Feign Death [V].", TEXT, 1),
    ])

    # AZjw: Satchel Q -- Call Bronzebeard's Bear (innate Lv 1+, auto-scales at Lv 1 / 6 / 12 / 18)
    write_obj("AbilityData", "AZjw", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Call Bronzebeard's Bear", TEXT), field("ansf", "(Satchel Q)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNGrizzlyBear.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 2, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "summongrizzly", TEXT, 1, 6),
        field("aran", 500.0, UNREAL, 1),
        field("acdn", 90.0, UNREAL, 1), field("amcs", 75, INT, 1),
        field("atp1", "Call Bronzebeard's Bear [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Calls Bronzebeard's Brown Bear for 40 s (auto-scales HP, damage, armor and size at Hero Lv 1 / 6 / 12 / 18). Tanks, blocks boss beams, casts Bear Stomp, and unlocks Thick Dwarven Hide (Lv 6) and Earthshaker Slam (Lv 12).", TEXT, 1),
    ])

    # AZjx: Satchel W -- Expedition Beacon (innate Lv 1+, auto-scales at Hero Lv 1 / 5 / 10 / 15)
    write_obj("AbilityData", "AZjx", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Expedition Beacon", TEXT), field("ansf", "(Satchel W)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNRevealingLightnewalt.blp", TEXT),
        field("abpx", 1), field("abpy", 2), field("ahky", "W", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 2, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "sentryward", TEXT, 1, 6),
        field("aran", 600.0, UNREAL, 1),
        field("acdn", 45.0, UNREAL, 1), field("amcs", 50, INT, 1),
        field("atp1", "Expedition Beacon [|cffffcc00W|r]", TEXT, 1),
        field("aub1", "Plants a shining dwarven lantern Beacon (scales at Hero Lv 1 / 5 / 10 / 15: 500-650 radius, 60-105 s, 1.0-2.5%/s out-of-combat healing, True Sight, and Recall).", TEXT, 1),
    ])

    # AZj4: Satchel E -- Survey (unit ANcl, instant compass trail without Flare beams)
    write_obj("AbilityData", "AZj4", "ANcl", [
        field("aher", 0), field("aite", 0), field("alev", 1),
        field("anam", "Survey", TEXT), field("ansf", "(Satchel E)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", TEXT),
        field("abpx", 2), field("abpy", 2), field("ahky", "E", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "farsight", TEXT, 1, 6),
        field("acdn", 3.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Survey [|cffffcc00E|r]", TEXT, 1),
        field("aub1", "Sends golden compass lights toward the active dig site or boundary stone (works while mounted). Far (over 1400), Warmer (600-1400), Hot (under 600), or digs within 150.", TEXT, 1),
    ])

    # AZjy: Satchel R -- Dig Here (dedicated dig button)
    write_obj("AbilityData", "AZjy", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Dig Here", TEXT), field("ansf", "(Satchel R)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNGoblinMiner.blp", TEXT),
        field("abpx", 3), field("abpy", 2), field("ahky", "R", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "harvest", TEXT, 1, 6),
        field("acdn", 1.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Dig Here [|cffffcc00R|r]", TEXT, 1),
        field("aub1", "Excavates the ground at Brann's feet when near an active dig site, boundary stone, or Mimiron's Key (reports remaining distance if farther).", TEXT, 1),
    ])

    # AZjz: Satchel X -- Switch Mount (Ram <-> Gryphon)
    write_obj("AbilityData", "AZjz", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Switch Mount", TEXT), field("ansf", "(Satchel X)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNGryphonRider.blp", TEXT),
        field("abpx", 1), field("abpy", 1), field("ahky", "X", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "defend", TEXT, 1, 6),
        field("acdn", 0.5, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Switch Mount [|cffffcc00X|r]", TEXT, 1),
        field("aub1", "Toggles Saddle Up between your Ironforge Ram and Wildhammer Gryphon (once unlocked via Wings of Alterac).", TEXT, 1),
    ])

    # AZ7m: Satchel C -- Keeper's Map (opens the Heroes III-style 4x4 Obelisk / Key map window)
    write_obj("AbilityData", "AZ7m", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Keeper's Map", TEXT), field("ansf", "(Satchel C)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", TEXT),
        field("abpx", 2), field("abpy", 1), field("ahky", "C", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "reveal", TEXT, 1, 6),
        field("acdn", 0.5, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Keeper's Map [|cffffcc00C|r]", TEXT, 1),
        field("aub1", "Opens the 4x4 Keeper's Map puzzle showing uncovered tiles from Titan Obelisks, the area to search for Mimiron's Key, and quick Ping / Dig controls.", TEXT, 1),
    ])

    # AZ7n: Satchel V -- Feign Death (drop to the floor in death pose, immovable & invulnerable, up to 15 s)
    write_obj("AbilityData", "AZ7n", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Feign Death", TEXT), field("ansf", "(Satchel V)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNAnimateDead.blp", TEXT),
        field("abpx", 3), field("abpy", 1), field("ahky", "V", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "unburrow", TEXT, 1, 6),
        field("acdn", 45.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Feign Death [|cffffcc00V|r]", TEXT, 1),
        field("aub1", "Brann collapses onto the floor pretending to be dead for up to 15 seconds: immovable, invulnerable, and nearby enemies drop target. Press Stop or Feign Death again (after 1.5 s) to stand up early. Disabled in boss arenas.", TEXT, 1),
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

    # AZjn: Bear Taunt (ANta active on Bronzebeard's Bear from Level 1; forces nearby enemies within 500 to attack the Bear)
    write_obj("AbilityData", "AZjn", "ANta", [
        field("aher", 0), field("alev", 1),
        field("anam", "Bear Taunt", TEXT), field("ansf", "(Bronzebeard's Bear)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNTaunt.blp", TEXT),
        field("abpx", 1), field("abpy", 2), field("ahky", "W", TEXT),
        field("acdn", 12.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("aare", 500.0, UNREAL, 1),
        field("atar", "enemies,ground,neutral", TEXT, 1),
        field("atp1", "Bear Taunt [|cffffcc00W|r]", TEXT, 1),
        field("aub1", "Roars to force nearby enemies within 500 to attack Bronzebeard's Bear.", TEXT, 1),
    ])

    # AZjq: Wild Regeneration (Bear Lv 1 self-heal, instant ANcl -> scripted 20% max HP heal over 6 s)
    write_obj("AbilityData", "AZjq", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Wild Regeneration", TEXT), field("ansf", "(Bronzebeard's Bear)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNRegenerate.blp", TEXT),
        field("abpx", 2), field("abpy", 2), field("ahky", "E", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "barkskin", TEXT, 1, 6),
        field("acdn", 18.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Wild Regeneration [|cffffcc00E|r]", TEXT, 1),
        field("aub1", "Draws on primal ursine vigor, regenerating 20% of Bronzebeard's Bear's maximum life over 6 seconds.", TEXT, 1),
    ])

    # AZjr: Thick Dwarven Hide (Bear Lv 2 passive Assk Hardened Skin: -18 flat attack damage, min 4)
    write_obj("AbilityData", "AZjr", "Assk", [
        field("aher", 0), field("alev", 1),
        field("arac", "human", TEXT), field("areq", "", TEXT),
        field("anam", "Thick Dwarven Hide", TEXT), field("ansf", "(Bronzebeard's Bear Lv 2)", TEXT),
        field("aart", "ReplaceableTextures\\PassiveButtons\\PASBTNHardenedSkin.blp", TEXT),
        field("abpx", 3), field("abpy", 2),
        field("Ssk1", 100.0, UNREAL, 1, 1),
        field("Ssk2", 4.0, UNREAL, 1, 2),
        field("Ssk3", 18.0, UNREAL, 1, 3),
        field("atp1", "Thick Dwarven Hide", TEXT, 1),
        field("aub1", "Unlocked at Level 2: reduces all incoming attack damage by 18 (to a minimum of 4).", TEXT, 1),
    ])

    # AZjs: Earthshaker Slam (Bear Lv 3 active Awrs War Stomp: 125 dmg + 2.5 s creep / 1.0 s hero stun in 300 AoE)
    write_obj("AbilityData", "AZjs", "Awrs", [
        field("aher", 0), field("alev", 1),
        field("arac", "human", TEXT),
        field("anam", "Earthshaker Slam", TEXT), field("ansf", "(Bronzebeard's Bear Lv 3)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNNEBearRage.blp", TEXT),
        field("abpx", 0), field("abpy", 1), field("ahky", "A", TEXT),
        field("Wrs1", 125.0, UNREAL, 1, 1),
        field("aare", 300.0, UNREAL, 1),
        field("adur", 2.5, UNREAL, 1),
        field("ahdu", 1.0, UNREAL, 1),
        field("acdn", 16.0, UNREAL, 1),
        field("amcs", 0, INT, 1),
        field("atar", "ground,enemy,neutral,organic,mechanical", TEXT, 1),
        field("atp1", "Earthshaker Slam [|cffffcc00A|r]", TEXT, 1),
        field("aub1", "Unlocked at Level 3: slams the earth for 125 damage, stunning nearby creeps for 2.5 s (1.0 s vs heroes).", TEXT, 1),
    ])

    # AZjp: Companion Slow Dummy (Aslo: 30% MS/AS slow for 4 s / 2.5 s heroes; Clockwork Static Field & Bond Stomp slow)
    write_obj("AbilityData", "AZjp", "Aslo", [
        field("aher", 0), field("alev", 1),
        field("anam", "Companion Slow", TEXT), field("ansf", "(Brann Dummy)", TEXT),
        field("Slo1", 0.30, UNREAL, 1, 1),
        field("Slo2", 0.30, UNREAL, 1, 2),
        field("adur", 4.0, UNREAL, 1),
        field("ahdu", 2.5, UNREAL, 1),
        field("aran", 99999.0, UNREAL, 1),
        field("acdn", 0.0, UNREAL, 1),
        field("amcs", 0, INT, 1),
        field("atar", "air,ground,enemy,neutral,organic,mechanical", TEXT, 1),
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

    # AZj5: Satchel Z -- Saddle Up (moved off A so it never clashes with Attack Move!)
    write_obj("AbilityData", "AZj5", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Saddle Up", TEXT), field("ansf", "(Satchel Z)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNOrcRam.blp", TEXT),
        field("abpx", 0), field("abpy", 1), field("ahky", "Z", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "berserk", TEXT, 1, 6),
        field("acdn", 0.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Saddle Up: Ram [|cffffcc00Z|r]", TEXT, 1),
        field("aub1", "After a 3-second mount channel, Brann rides his ram at 400 speed until he attacks, casts or takes damage (8 s cooldown after dismounting, 1 s if interrupted). Not usable in dungeons or boss arenas.", TEXT, 1),
    ])

    # AZjj: Q -- Land (on Brann's Gryphon hZj9, unit ANcl, 1 level, instant)
    write_obj("AbilityData", "AZjj", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Land", TEXT), field("ansf", "(Brann Gryphon)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNGryphonUp.BLP", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "unimmolation", TEXT, 1, 6),
        field("acdn", 0.5, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Land [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Lands Brann Bronzebeard on clear walkable ground (8 s cooldown before mounting again).", TEXT, 1),
    ])

    # AZj6: Bear Stomp (unit ANcl, 1 level, instant)
    write_obj("AbilityData", "AZj6", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Bear Stomp", TEXT), field("ansf", "(Brann Companion)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNNEBearRage.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "thunderclap", TEXT, 1, 6),
        field("acdn", 45.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Bear Stomp [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Once per summon, stomps the ground to remove 1 Break Bar pip from a nearby boss or stun nearby creeps for 1 second.", TEXT, 1),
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

    # AZjl: Satchel Q -- Bear Stomp (hidden when companion absent/used; shown in Satchel slot (0,2) while alive & Stomp unused)
    write_obj("AbilityData", "AZjl", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Bear Stomp", TEXT), field("ansf", "(Satchel Q)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNNEBearRage.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "roar", TEXT, 1, 6),
        field("acdn", 0.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Bear Stomp [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Commands Bronzebeard's Bear to stomp, shattering 1 Boss Shield pip (2 with Titan collection) or stunning nearby creeps. Also triggers your Row-4 specialist's bonus effect.", TEXT, 1),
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
    button("AZ68", "Talk", 0, 2, 5, "BTNScroll")
    button("AZ69", "Board or leave V0-L7R-0N", 3, 1, 6, "BTNLoad")
    # smith: eight offers (Equipment/Smith.cs)
    for i in range(8):
        button(f"AZ6{i}", f"Smith {i + 1}", i % 4, i // 4, i, "BTNThoriumMelee")

    # 0.89.5: Specialist companion pet abilities (unique Q actives + W passives; Bear Stomp AZj6 is Bear-only!)
    write_obj("AbilityData", "AZ7g", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Primal Bite", TEXT), field("ansf", "(Devilsaur)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNCannibalize.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "roar", TEXT, 1, 6),
        field("acdn", 12.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Primal Bite [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Unleashes a savage AoE chomp around the Devilsaur, dealing 2x attack damage to enemies within 280.", TEXT, 1),
    ])
    write_obj("AbilityData", "AZ7h", "AIsr", [
        field("aher", 0), field("alev", 1),
        field("anam", "Savage Rend", TEXT), field("ansf", "(Devilsaur)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtonsDisabled\\DISBTNCriticalStrike.blp", TEXT),
        field("abpx", 1), field("abpy", 2),
        field("Isr1", 0.0, UNREAL, 1, 1),
        field("atp1", "Savage Rend (Passive)", TEXT, 1),
        field("aub1", "The Devilsaur's bites tear armor, marking targets Exposed (+15% PvE / +8% PvP damage taken for 4 s).", TEXT, 1),
    ])
    write_obj("AbilityData", "AZ7i", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "Wild Cheer", TEXT), field("ansf", "(Glibb)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNRejuvenation.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "tranquility", TEXT, 1, 6),
        field("acdn", 15.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "Wild Cheer [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Instantly heals Brann and nearby allies within 500 for 10% max HP and cleanses negative buffs.", TEXT, 1),
    ])
    write_obj("AbilityData", "AZ7j", "AIsr", [
        field("aher", 0), field("alev", 1),
        field("anam", "Banana Balm", TEXT), field("ansf", "(Glibb)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\PASBTNRegenerate.blp", TEXT),
        field("abpx", 1), field("abpy", 2),
        field("Isr1", 0.0, UNREAL, 1, 1),
        field("atp1", "Banana Balm (Passive)", TEXT, 1),
        field("aub1", "Every 3 s heals Brann and nearby allies within 500 for 4% max HP, cleansing negative buffs every 9 s.", TEXT, 1),
    ])
    write_obj("AbilityData", "AZ7k", "ANcl", [
        field("aher", 0), field("alev", 1),
        field("anam", "EMP Shock", TEXT), field("ansf", "(Clockwork Guardian)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\BTNMonsoon.blp", TEXT),
        field("abpx", 0), field("abpy", 2), field("ahky", "Q", TEXT),
        field("Ncl1", 0.0, UNREAL, 1, 1), field("Ncl2", 0, INT, 1, 2),
        field("Ncl3", 1, INT, 1, 3), field("Ncl4", 0.0, UNREAL, 1, 4),
        field("Ncl5", 0, INT, 1, 5), field("Ncl6", "thunderclap", TEXT, 1, 6),
        field("acdn", 16.0, UNREAL, 1), field("amcs", 0, INT, 1),
        field("atp1", "EMP Shock [|cffffcc00Q|r]", TEXT, 1),
        field("aub1", "Emits an electromagnetic shockwave within 350, burning 75 mana from enemies and stunning creeps.", TEXT, 1),
    ])
    write_obj("AbilityData", "AZ7l", "AIsr", [
        field("aher", 0), field("alev", 1),
        field("anam", "Static Field", TEXT), field("ansf", "(Clockwork Guardian)", TEXT),
        field("aart", "ReplaceableTextures\\CommandButtons\\PASBTNStormHammer.blp", TEXT),
        field("abpx", 1), field("abpy", 2),
        field("Isr1", 0.0, UNREAL, 1, 1),
        field("atp1", "Static Field (Passive)", TEXT, 1),
        field("aub1", "Every 6 s slows up to 6 nearby enemies within 400 by 30% movement and attack speed.", TEXT, 1),
    ])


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
        field("uabi", "AInv,AZsb", TEXT),
        field("uhab", "AZj0,AZj1,AZjt,AZj3,Aamk", TEXT),
        field("umdl", "war3mapImported\\BrahnBronzebeard.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("ussi", "ReplaceableTextures\\CommandButtons\\BTNHeroBrahnBronzebeard.blp", TEXT),
        field("usnd", "Rifleman", TEXT),
        field("usca", 0.9, REAL), field("ussc", 1.1, REAL),
        field("utip", "Brann Bronzebeard", TEXT),
        field("uawt", "Revive Brann Bronzebeard", TEXT),
        field("utpr", "Revive Brann Bronzebeard", TEXT),
        field("utub", "Intelligence explorer and mercenary of the Explorers' League. Fires his Blunderbuss (Hero) at foes and swings his Dwarven Axe (Siege) against structures. Can learn Concussive Blunderbuss, Flash Powder, Steel Trap and Gyrocopter Air Strike, and carries Explorer's Satchel [T].", TEXT),
    ])

    # hZj7: Expedition Beacon (glowing dwarven lantern, 300 HP, True Sight, Recall)
    write_obj("UnitData", "hZj7", "oeye", [
        field("unam", "Expedition Beacon", TEXT), field("unsf", "(Brann)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 300), field("udef", 2), field("uaen", 0),
        field("usid", 500), field("usin", 500), field("ucol", 0.0, UNREAL),
        field("uabi", "Adt1,Aeth,AZj7", TEXT),
        field("umdl", "war3mapImported\\PostLanternNOGLOW.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNRevealingLightnewalt.blp", TEXT),
        field("usca", 1.35, REAL),
        field("utub", "Shining dwarven League Beacon granting True Sight, Light of the League, and out-of-combat healing. Use Recall Brann to return here.", TEXT),
    ])

    # hZjp: Air Strike Gyrocopter (flying invulnerable Locust plane for R Gyrocopter Air Strike)
    write_obj("UnitData", "hZjp", "hgyr", [
        field("unam", "Ironforge Gyrocopter", TEXT), field("unsf", "(Air Strike)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 500), field("uaen", 0), field("umvs", 480),
        field("umvt", "fly", TEXT), field("umvh", 260.0, UNREAL), field("umvf", 260.0, UNREAL),
        field("ucol", 0.0, UNREAL), field("usid", 400), field("usin", 400),
        field("uabi", "Avul,Aloc", TEXT),
        field("umdl", "units\\human\\Gyrocopter\\Gyrocopter", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNFlyingMachine.blp", TEXT),
        field("usca", 1.05, REAL),
    ])

    # hZjq: Steel Trap (E mechanical bear trap prop)
    write_obj("UnitData", "hZjq", "oeye", [
        field("unam", "Steel Trap", TEXT), field("unsf", "(Brann E)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 200), field("uaen", 0), field("ucol", 0.0, UNREAL),
        field("usid", 200), field("usin", 200),
        field("utar", "ground", TEXT),
        field("uabi", "Avul,Aloc", TEXT),
        field("umdl", "war3mapImported\\Crystal Beartrap SD.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNTrap_of_Ice.blp", TEXT),
        field("usca", 0.85, REAL),
    ])

    # hZjr: Arcane Pylon (B4 Immol'thar prison pillar: 900 HP, Normal armor, tethered to Immol'thar)
    write_obj("UnitData", "hZjr", "oeye", [
        field("unam", "Arcane Pylon", TEXT), field("unsf", "(Immol'thar)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 900), field("udef", 2), field("udty", "normal", TEXT),
        field("uaen", 0), field("ucol", 32.0, UNREAL),
        field("usid", 400), field("usin", 400),
        field("utar", "ground", TEXT),
        field("uabi", "", TEXT),
        field("umdl", "war3mapImported\\NerubianZiggurat.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNPowerGenerator.blp", TEXT),
        field("usca", 0.85, REAL),
        field("utub", "Channels arcane power to shield Immol'thar. Destroy all 4 Arcane Pylons to make Immol'thar vulnerable!", TEXT),
    ])

    # hZja: Titan Watcher (Brann's own unit type per B 9.2)
    # hZja: Bronzebeard's Brown Bear (Tank Ultimate; scales HP, dmg, armor, model size and abilities with R level 1/2/3)
    write_obj("UnitData", "hZja", "ngz1", [
        field("unam", "Bronzebeard's Brown Bear", TEXT), field("unsf", "(Brann Tank)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 1200), field("ua1b", 30), field("udef", 5),
        field("usid", 600), field("usin", 600), field("umvs", 285),
        field("uabi", "AZj6,AZjn,AZjq,AZjr,AZjs", TEXT),
        field("umdl", "units\\creeps\\GrizzlyBear\\GrizzlyBear", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNGrizzlyBear.blp", TEXT),
        field("usnd", "GrizzlyBear", TEXT),
        field("usca", 1.0, REAL),
        field("utub", "The Bronzebeard family grizzly bear. Tanks, blocks boss beams, and unlocks Bear Taunt, Wild Regeneration, Thick Dwarven Hide (Lv 6) and Earthshaker Slam (Lv 12).", TEXT),
    ])

    # hZjm: Clockwork Guardian (Row 4 Col 3 Utility/Control specialist alongside the Bear)
    write_obj("UnitData", "hZjm", "ngst", [
        field("unam", "Clockwork Guardian", TEXT), field("unsf", "(Brann Utility)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 900), field("ua1b", 22), field("udef", 9),
        field("usid", 800), field("usin", 800), field("umvs", 275),
        field("uabi", "Adt1,AZ7k,AZ7l", TEXT),
        field("umdl", "war3mapImported\\Unit_DwarfGolem.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNDwarfGolem.blp", TEXT),
        field("usca", 0.85, REAL),
        field("utub", "Dwarven utility construct summoned alongside Bronzebeard's Bear. Reveals invisible units (True Sight), blocks boss beams, slows enemies with Static Field, and casts EMP Shock [Q].", TEXT),
    ])

    # hZjn: Devilsaur (Row 4 Col 1 Damage specialist hatched from Brann's Epic Egg alongside the Bear)
    write_obj("UnitData", "hZjn", "ngst", [
        field("unam", "Devilsaur", TEXT), field("unsf", "(Brann Epic Egg)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 660), field("ua1b", 35), field("ua1c", 1.25, UNREAL), field("udef", 3),
        field("usid", 700), field("usin", 700), field("umvs", 315),
        field("uabi", "AZ7g,AZ7h", TEXT),
        field("umdl", "war3mapImported\\DireHornGreen.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHatchingEgg.blp", TEXT),
        field("usnd", "KotoBeastNoRider", TEXT),
        field("usca", 0.85, REAL),
        field("utub", "Hatched from Brann's Epic Egg alongside Bronzebeard's Bear. Fast high-damage bruiser whose bites inflict Savage Rend (+15% PvE / +8% PvP damage taken) and casts Primal Bite [Q].", TEXT),
    ])

    # hZjo: Glibb (Row 4 Col 2 Heal/Support specialist ape alongside the Bear)
    write_obj("UnitData", "hZjo", "nsqt", [
        field("unam", "Glibb", TEXT), field("unsf", "(Brann Support)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uhpm", 720), field("ua1b", 18), field("ua1c", 1.45, UNREAL), field("udef", 4),
        field("ua1r", 400), field("uacq", 550.0, UNREAL),
        field("ua1w", "missile", TEXT),
        field("ua1m", "Abilities\\Weapons\\RockBoltMissile\\RockBoltMissile.mdl", TEXT),
        field("uma1", 900.0, UNREAL),
        field("ua1g", "ground,air,debris", TEXT),
        field("usid", 800), field("usin", 800), field("umvs", 310),
        field("uabi", "AZ7i,AZ7j", TEXT),
        field("umdl", "units\\creeps\\Sasquatch\\Sasquatch", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSasquatch.blp", TEXT),
        field("usnd", "Wendigo", TEXT),
        field("usca", 0.70, REAL),
        field("utub", "Brann's loyal pet ape summoned alongside Bronzebeard's Bear. Throws rocks from range, heals Brann and nearby allies with Banana Balm every 3 s (cleansing every 9 s), and casts Wild Cheer [Q].", TEXT),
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
        field("umki", "", TEXT),
        field("usei", "", TEXT),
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

    # ---- Stop 2 Bosses (Divine = Boss armor, 0 armor points; towering unique 24p models) ----
    # nZjn: B1 Ironaya (Uldaman, 24p Infernal FerSZ Storm/Rock Golem scale 2.15)
    write_obj("UnitData", "nZjn", "ngst", [
        field("unam", "Ironaya", TEXT), field("unsf", "(Boss B1)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("udty", "divine", TEXT), field("udef", 0),
        field("uhpm", 20000), field("ua1b", 90), field("ua1c", 1.8, UNREAL),
        field("umvs", 230), field("uabi", "", TEXT),
        field("umdl", "Infernal FerSZ.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTN_CR_SEGGOLEM.blp", TEXT),
        field("uclr", 255), field("uclg", 225), field("uclb", 140),
        field("usca", 2.15, REAL), field("ussc", 3.2, REAL),
        field("utub", "Titan guardian of the Uldaman map chamber. Boss armor (takes half damage from armies, full from heroes).", TEXT),
    ])

    # nZjo: B2 Stitches (Duskwood IN-3, 24p StygianHulkV2 scale 2.15)
    write_obj("UnitData", "nZjo", "uabo", [
        field("unam", "Stitches", TEXT), field("unsf", "(Boss B2)", TEXT),
        field("urac", "undead", TEXT), field("ufoo", 0),
        field("udty", "divine", TEXT), field("udef", 0),
        field("uhpm", 20000), field("ua1b", 90), field("ua1c", 1.9, UNREAL),
        field("umvs", 150), field("uabi", "", TEXT),
        field("umdl", "war3mapImported\\StygianHulkV2.mdl", TEXT),
        field("usca", 2.15, REAL), field("ussc", 3.2, REAL),
        field("utub", "The hermit's terrifying abomination marching on Darkshire. Boss armor.", TEXT),
    ])

    # nZjp: B3 Mekgineer Thermaplugg (Gnomeregan IN-7 / DW-5, gilded Unit_DarkIronGolem scale 2.20)
    write_obj("UnitData", "nZjp", "ngir", [
        field("unam", "Mekgineer Thermaplugg", TEXT), field("unsf", "(Boss B3)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("udty", "divine", TEXT), field("udef", 0),
        field("uhpm", 20000), field("ua1b", 90), field("ua1c", 1.8, UNREAL),
        field("umvs", 240), field("uabi", "", TEXT),
        field("umdl", "war3mapImported\\Unit_DarkIronGolem.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNMechanism.blp", TEXT),
        field("uclr", 255), field("uclg", 210), field("uclb", 120),
        field("usca", 2.20, REAL), field("ussc", 3.2, REAL),
        field("utub", "Usurper of Gnomeregan commanding six bomb chutes. Boss armor.", TEXT),
    ])

    # nZjz: B4 Immol'thar (Dire Maul, 24p Doomlord.mdx scale 2.35; invulnerable while any Arcane Pylon stands)
    write_obj("UnitData", "nZjz", "npfl", [
        field("unam", "Immol'thar", TEXT), field("unsf", "(Boss B4)", TEXT),
        field("urac", "demon", TEXT), field("ufoo", 0),
        field("udty", "divine", TEXT), field("udef", 0),
        field("uhpm", 32000), field("ua1b", 130), field("ua1c", 1.9, UNREAL),
        field("umvs", 250), field("uabi", "", TEXT),
        field("umdl", "war3mapImported\\Doomlord.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNDoomlord.blp", TEXT),
        field("usca", 2.35, REAL), field("ussc", 3.6, REAL),
        field("utub", "Ancient void-hound imprisoned in Dire Maul behind four Arcane Pylons. Indestructible while any Pylon stands. Boss armor.", TEXT),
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
        field("usid", 200), field("usin", 200), field("ucol", 16.0, UNREAL),
        field("upat", "", TEXT), field("uubs", "", TEXT), field("umvs", 0),
        field("unbm", 0), field("uhom", 1),
        field("uabi", "Aall,Apit,Asid,Avul", TEXT),
        field("umki", "", TEXT), field("usei", "", TEXT),
        field("umdl", "Units\\Creeps\\HeroTinker\\HeroTinker.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHeroTinker.blp", TEXT),
        field("usca", 0.7, REAL), field("ussc", 1.2, REAL),
        field("utub", "Recipe Master Smith. Sells scroll-badged Recipes (Favor + Gold) combining basic gear from multiple Workshops into powerful Patch 3.0 equipment, and resets talents or buys spare relics.", TEXT),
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
        field("uabi", "AInv,AZsb", TEXT), field("uhab", "AZj0,AZj1,AZjt,AZj3,Aamk", TEXT),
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
        field("uabi", "AInv,AZsb", TEXT), field("uhab", "AZj0,AZj1,AZjt,AZj3,Aamk", TEXT),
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
        field("umdl", "units\\naga\\HeroNagaSeaWitch\\HeroNagaSeaWitch.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSeaWitch.blp", TEXT),
        field("uclr", 180), field("uclg", 210), field("uclb", 255),
        field("usca", 2.10, REAL), field("ussc", 3.2, REAL),
    ])

    write_obj("UnitData", "nZjx", "nsel", [
        field("unam", "Blackwater Behemoth", TEXT), field("unsf", "(Boss B11b)", TEXT),
        field("urac", "naga", TEXT), field("ufoo", 0),
        field("uhpm", 75000), field("udef", 0), field("udty", "divine", TEXT),
        field("ua1b", 240), field("ua1c", 2.0, UNREAL), field("umvs", 220),
        field("usid", 1200), field("usin", 900),
        field("uabi", "", TEXT),
        field("umdl", "war3mapImported\\SkyHydra.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNTriclyde.blp", TEXT),
        field("usca", 2.35, REAL), field("ussc", 3.6, REAL),
    ])

    write_obj("UnitData", "nZjy", "ngst", [
        field("unam", "Sjonnir the Ironshaper", TEXT), field("unsf", "(Boss B12)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 75000), field("udef", 0), field("udty", "divine", TEXT),
        field("ua1b", 240), field("ua1c", 1.8, UNREAL), field("umvs", 250),
        field("usid", 1200), field("usin", 900),
        field("uabi", "", TEXT),
        field("umdl", "Thane_BoneHorn.mdl", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNHodir.blp", TEXT),
        field("uclr", 155), field("uclg", 170), field("uclb", 195),
        field("usca", 2.25, REAL), field("ussc", 3.4, REAL),
    ])

    # 0.89.5: Minigame & Void Arena units (nZ51..nZ59, hZ53)
    write_obj("UnitData", "nZ51", "nalb", [
        field("unam", "Wild Raven", TEXT), field("unsf", "(Kalimdor Flock)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 140), field("udef", 0), field("udty", "none", TEXT),
        field("umvt", "fly", TEXT), field("umvh", 140.0, UNREAL), field("umvf", 140.0, UNREAL),
        field("umvs", 270), field("uaen", 0), field("uabi", "Awan", TEXT),
        field("umdl", "war3mapImported\\Raven.mdx", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNRavenForm.blp", TEXT),
        field("usca", 1.15, REAL), field("ussc", 1.45, REAL),
    ])

    write_obj("UnitData", "nZ57", "nalb", [
        field("unam", "Harbor Albatross", TEXT), field("unsf", "(EK Flock)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 140), field("udef", 0), field("udty", "none", TEXT),
        field("umvt", "fly", TEXT), field("umvh", 140.0, UNREAL), field("umvf", 140.0, UNREAL),
        field("umvs", 265), field("uaen", 0), field("uabi", "Awan", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNSeagull.blp", TEXT),
        field("usca", 1.15, REAL), field("ussc", 1.45, REAL),
    ])

    write_obj("UnitData", "nZ52", "nhns", [
        field("unam", "Plague Rat Nest", TEXT), field("unsf", "(Undercity Sewer)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("ubdg", 0), field("uhpm", 520), field("udef", 1), field("udty", "small", TEXT),
        field("umvs", 0), field("uaen", 0), field("uabi", "", TEXT),
        field("uclr", 105), field("uclg", 130), field("uclb", 95),
        field("usca", 0.65, REAL), field("ussc", 1.6, REAL),
    ])

    write_obj("UnitData", "nZ53", "nrat", [
        field("unam", "Plague Rat", TEXT), field("unsf", "(Undercity Sewer)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 85), field("udef", 0), field("udty", "none", TEXT),
        field("umvs", 305), field("uaen", 1), field("ua1b", 9), field("ua1d", 1), field("ua1s", 4),
        field("ua1c", 1.2, UNREAL), field("ua1r", 90), field("uacq", 600.0, UNREAL),
        field("ua1g", "ground", TEXT), field("ua1t", "normal", TEXT),
        field("uabi", "AZ7p", TEXT),
        field("uclr", 165), field("uclg", 225), field("uclb", 140),
        field("usca", 1.45, REAL), field("ussc", 1.05, REAL),
    ])

    write_obj("UnitData", "nZ56", "ndwm", [
        field("unam", "Aqir Dune Burrower", TEXT), field("unsf", "(Tunnel Scout)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 240), field("udef", 2), field("udty", "medium", TEXT),
        field("umvs", 0), field("uaen", 0), field("uabi", "", TEXT),
        field("usca", 1.35, REAL), field("ussc", 1.5, REAL),
    ])

    # nZ58: The Curator (Anti-Physical Arcane Construct Boss inside Brann's Void Quest Arena)
    write_obj("UnitData", "nZ58", "ngst", [
        field("unam", "The Curator", TEXT), field("unsf", "(Void Vault Boss)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 5200), field("udef", 8), field("udty", "hero", TEXT),
        field("ua1b", 55), field("ua1d", 2), field("ua1s", 8), field("ua1c", 1.75, UNREAL),
        field("ua1r", 550), field("ua1t", "magic", TEXT), field("ua1w", "missile", TEXT),
        field("ua1m", "Abilities\\Weapons\\AncestralGuardianMissile\\AncestralGuardianMissile.mdl", TEXT),
        field("uma1", 900.0, UNREAL), field("umvs", 220),
        field("usid", 1400), field("usin", 1200),
        field("uabi", "", TEXT),
        field("uico", "ReplaceableTextures\\CommandButtons\\BTNStoneGolem.blp", TEXT),
        field("uclr", 130), field("uclg", 180), field("uclb", 255),
        field("usca", 1.85, REAL), field("ussc", 2.8, REAL),
    ])

    # nZ59: Astral Flare (orbiting Blunderbuss-blocking minion spawned by The Curator)
    write_obj("UnitData", "nZ59", "ewsp", [
        field("unam", "Astral Flare", TEXT), field("unsf", "(Curator Shield)", TEXT),
        field("urac", "creeps", TEXT), field("ufoo", 0),
        field("uhpm", 170), field("udef", 0), field("udty", "none", TEXT),
        field("umvs", 290), field("uaen", 1), field("ua1b", 14), field("ua1d", 1), field("ua1s", 4),
        field("ua1c", 1.5, UNREAL), field("ua1r", 350), field("ua1t", "magic", TEXT),
        field("ua1w", "missile", TEXT),
        field("ua1m", "Abilities\\Weapons\\FaerieDragonMissile\\FaerieDragonMissile.mdl", TEXT),
        field("uma1", 900.0, UNREAL), field("uabi", "", TEXT),
        field("uclr", 140), field("uclg", 210), field("uclb", 255),
        field("usca", 1.15, REAL), field("ussc", 1.2, REAL),
    ])

    # hZ53: Vault Portal / Exit Rune (invulnerable Circle of Power for Brann's Void Arena)
    write_obj("UnitData", "hZ53", "ncop", [
        field("unam", "Vault Exit Rune", TEXT), field("unsf", "(Brann Void Arena)", TEXT),
        field("urac", "human", TEXT), field("ufoo", 0),
        field("uabi", "Avul", TEXT), field("usca", 0.9, REAL), field("ussc", 1.8, REAL),
        field("uclr", 110), field("uclg", 210), field("uclb", 255),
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
        field("utub", "Hides up to 6 nearby allied units (never Brann, not structures) within 400 for 45 seconds. Breaks on attack or cast. 5 charges.", TEXT),
    ])

    # IZjb..IZjf: Boss Cores & Tidestone Key (undroppable, iusa=0, only Brann can pick up)
    cores = [
        ("IZjb", "Lens of the Makers", "Boss core dropped by Ironaya. Used at the Ironforge great forge to craft a Titan item."),
        ("IZjc", "Stitched Heart", "Boss core dropped by Stitches. Used at the Ironforge great forge to craft a Titan item."),
        ("IZjd", "Pocket Reactor", "Boss core dropped by Mekgineer Thermaplugg. Used at the Ironforge great forge to craft a Titan item."),
        ("IZje", "Tidestone of Golganneth", "Key item dropped by Commander Sivara. Unlocks the diving bell into dormant Nazjatar for Brann alone."),
        ("IZjf", "Abyssal Pearl", "Boss core dropped by the Blackwater Behemoth. Strongest core for the Ironforge great forge."),
        ("IZjh", "Eye of Immol'thar", "Arcane demon core dropped by Immol'thar in Dire Maul. Used at the Ironforge great forge to craft any Titan item."),
        ("IZjl", "Curator's Arcane Core", "Arcane construct core dropped by The Curator in Brann's Void Vault. Used at the Ironforge great forge to craft any Titan item."),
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

    # Retire old IZj9 (Surveyor's Kit now lives in T Explorer's Satchel)
    old_kit = MAP / "ItemData" / "IZj9.json"
    if old_kit.exists():
        old_kit.unlink()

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

    # IZji: Bird Flesh (0.89.5: stackable up to 10 charges; usable as small 150 HP potion or sold for 12g per piece)
    write_obj("ItemData", "IZji", "phea", [
        field("unam", "Bird Flesh", TEXT),
        field("iabi", "AZ7o", TEXT),
        field("icid", "AIh1", TEXT),
        field("igol", 24), field("ilum", 0),
        field("iuse", 1), field("iusa", 1), field("iper", 1), field("idro", 1), field("ipaw", 1),
        field("iico", "ReplaceableTextures\\CommandButtons\\BTNMonsterLure.blp", TEXT),
        field("utip", "Bird Flesh", TEXT),
        field("utub", "Fresh wild fowl downed by Brann. Stacks up to 10 charges. Eat to restore 150 life, or sell at any shop for 12 gold per piece.", TEXT),
    ])

    # IZjj / IZjk: Physical courier / harbor quest drops (deliver to client, or rival hero steals & sells for 250g!)
    write_obj("ItemData", "IZjj", "ches", [
        field("unam", "Coded Courier Dispatch", TEXT),
        field("iabi", "", TEXT),
        field("igol", 500), field("ilum", 0),
        field("iusa", 0), field("idro", 1), field("ipaw", 1), field("iper", 0),
        field("iico", "ReplaceableTextures\\CommandButtons\\BTNScroll.blp", TEXT),
        field("utip", "Coded Courier Dispatch", TEXT),
        field("utub", "Intercepted enemy war cipher recovered from a Kalimdor courier raven. Deliver to the hiring faction -- or any rival hero can fence it at a shop for 250 gold!", TEXT),
    ])

    write_obj("ItemData", "IZjk", "ches", [
        field("unam", "Harbor Master's Seal", TEXT),
        field("iabi", "", TEXT),
        field("igol", 500), field("ilum", 0),
        field("iusa", 0), field("idro", 1), field("ipaw", 1), field("iper", 0),
        field("iico", "ReplaceableTextures\\CommandButtons\\BTNRingLionHead.blp", TEXT),
        field("utip", "Harbor Master's Seal", TEXT),
        field("utub", "Swallowed customs seal recovered from a coastal albatross. Deliver to the hiring faction -- or any rival hero can fence it at a shop for 250 gold!", TEXT),
    ])

    # Retire old IZ70..IZ7b bag proxy items and AZ7c starter Flash Powder (Flash Powder is now W Hero Skill)
    for old_proxy in (MAP / "ItemData").glob("IZ7*.json"):
        old_proxy.unlink()
    old_az7c = MAP / "AbilityData" / "AZ7c.json"
    if old_az7c.exists():
        old_az7c.unlink()

    # AZ70..AZ7b: command-bar unit abilities (aite=0, aher=0) unified on D (1,1) for equipped 3.0 active gear & trinkets
    # (suffix, slot_key, x, y, name, cd, icon, order, tip)
    actives = [
        ("0", "D", 1, 1, "Claw of Ironaya", 60.0, "BTNClawsOfAttack", "banish", "Active [D]: Shatters 1 Boss Shield pip from a nearby boss (once per boss)."),
        ("1", "D", 1, 1, "Flash Powder", 60.0, "BTNSparkFlare", "cripple", "Active [D]: Enemies within 250 cannot attack for 1.25 s."),
        ("2", "D", 1, 1, "Gnomish Net", 45.0, "BTNEnsnare", "ensnare", "Active [D]: Roots nearest non-hero enemy within 600 for 2.5 s."),
        ("3", "D", 1, 1, "Stoneform Charm", 60.0, "BTNStoneForm", "howlofterror", "Active [D]: Takes 50% less damage for 3.5 s, cannot attack."),
        ("4", "D", 1, 1, "Titan Key", 45.0, "BTNChestOfGold", "innerfire", "Active [D]: Shatters 1 Boss Shield pip from a boss within 700 (refunds cooldown if none nearby)."),
        ("5", "D", 1, 1, "Signal Flare", 60.0, "BTNSpy", "faeriefire", "Active [D]: Reveals 1100 radius with True Sight for 12 s."),
        ("6", "D", 1, 1, "Cloak of Shadows", 90.0, "BTNCloakOfFlames", "windwalk", "Active [D]: Turns up to 6 nearby OTHER allied units invisible for 45 s (never Brann, not structures; breaks on attack or cast)."),
        ("7", "D", 1, 1, "Lucky Compass", 180.0, "BTNRevealingLightnewalt", "manaflareon", "Active [D]: Next Survey reveals the exact dig spot."),
        ("8", "D", 1, 1, "Flail of the Deep", 30.0, "BTNThunderClap", "fanofknives", "Active [D]: Deals 180 damage to creeps within 250."),
        ("9", "D", 1, 1, "Battering Boots", 40.0, "BTNBootsOfSpeed", "shockwave", "Active [D]: Dashes 350 forward along Brann's facing."),
        ("a", "D", 1, 1, "Lantern of the Deep", 45.0, "BTNHolyBolt", "heal", "Active [D]: Heals Brann and his companions by 25% max life."),
        ("b", "D", 1, 1, "Purging Torch", 35.0, "BTNDispelMagic", "purge", "Active [D]: Removes harmful effects from Brann and his companions."),
        ("d", "D", 1, 1, "Lich Orb", 30.0, "BTNFrostBolt", "frostnova", "Active [D]: Blasts nearby enemies within 320 with a Frost Nova burst (160 Hero dmg + 3 s chill)."),
        ("e", "D", 1, 1, "Flame of Al'ar", 45.0, "BTNFireForTheCannon", "breathoffire", "Active [D]: Unleashes a fiery phoenix wave within 380 (200 Hero dmg + 4 s burn)."),
        ("f", "D", 1, 1, "Bottled Storm", 40.0, "BTNChainLightning", "chainlightning", "Active [D]: Unleashes storm lightning across up to 5 enemies within 500 (175 Hero dmg each)."),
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
    # Direct classic/stock + existing map/24p icons verified in SD mode (no green squares).
    # Bases: passive dummy (AEev 0%) so BrannTalents/BrannTalentHooks owns exact Boss/Creep/Player scaling symmetrically
    # across both Patch 3.0 native talent window and League Panel Talents tab, plus modest native 3.0 secondary stats.
    talents = [
        # Row 1 (Lv 3): Opening Moves
        ("AZ80", "AEev", "ReplaceableTextures\\CommandButtons\\BTNExplosiveShot.blp", "Rain of Lead",
         "|cffffcc00+3% Ability Speed.|r|nAttacks cut Concussive Blunderbuss [Q] cooldown by 0.75 s (0.5 s vs players).|nQ deals +300 Hero dmg vs Bosses (+100 creeps, +40 players)."),
        ("AZ81", "AEev", "ReplaceableTextures\\CommandButtons\\BTNHumanArmorUpThree.blp", "Dwarven Grit",
         "|cffffcc00+6 Armor, +6% Resolve, +3% Spell Resistance.|r|nReduces boss telegraph/beam/trap dmg by 25%, creep attacks by 10%, and player attacks by 5%."),
        ("AZ82", "AEev", "ReplaceableTextures\\CommandButtons\\BTNNEBearRage.blp", "Bronzebeard's Bond",
         "|cffffcc00+4% Spell Resistance.|r|nBronzebeard's Bear lasts 70 s (up from 40 s) and moves 15% faster.|nAuto-Provokes nearby foes every 8 s and Bear Stomp slows by 30% for 4 s."),
        # Row 2 (Lv 6): Boss-Hunter's Craft
        ("AZ83", "AEev", "ReplaceableTextures\\CommandButtons\\BTNTrap_of_Ice.blp", "Serrated Traps",
         "|cffffcc00+5% Critical Damage.|r|n+40% Boss / +15% creep / +8% player dmg; 4th shot shatters (3% Boss HP max 900, +90/+45).|nSteel Trap [E] allows 3 active traps and bleeds +35% harder."),
        ("AZ84", "AEev", "ReplaceableTextures\\CommandButtons\\BTNFlash.blp", "Blinding Flash",
         "|cffffcc00+3% Spell Amp.|r|nWeak Points last +3 s (8% Brann burst, +50% allies).|nBlunderbuss [Q] and Flash Powder [W] mark foes Exposed (+15% PvE / +8% PvP dmg taken for 4 s)."),
        ("AZ85", "AEev", "ReplaceableTextures\\CommandButtons\\BTNThoriumArmor.blp", "Runed Hide",
         "|cffffcc00+5% Spell Resistance.|r|nBronzebeard's Bear gains +45% HP and takes 40% less boss beam/AoE dmg.|nReflects 35% melee damage to bosses/creeps (15% to players)."),
        # Row 3 (Lv 9): Expedition Mastery
        ("AZ86", "AEev", "ReplaceableTextures\\CommandButtons\\BTNSpy.blp", "Master Archaeologist",
         "|cffffcc00+4% Mana Efficiency.|r|nSurvey cooldown halved (1.5 s, or 1.0 s with Goggles) and passive glitter from 550 (+300 Kaldorei).|n30% chance of a second relic per dig and +50% dig XP."),
        ("AZ87", "AEev", "ReplaceableTextures\\CommandButtons\\BTNPotionOfRestoration.blp", "League Quartermaster",
         "|cffffcc00+4% Ability Speed.|r|nContracts award +1 bonus Favor and travel routes are 40% faster.|nField Flask holds 5 stronger sips (250 HP / 75 Mana) and refills beside your Beacon."),
        ("AZ88", "AEev", "ReplaceableTextures\\CommandButtons\\BTNOrcRam.blp", "Trailblazer",
         "|cffffcc00+8% Resolve, +30 Move Speed.|r|nSaddle Up channel -1 s (min 1 s) and mount cooldown halved (4 s).|nHits under 40 damage do not dismount Brann."),
        # Row 4 (Lv 12): Companion Specialists (Mutually Exclusive — fight alongside Bronzebeard's Bear!)
        ("AZ89", "AEev", "ReplaceableTextures\\CommandButtons\\BTNHatchingEgg.blp", "Brann's Epic Egg",
         "|cffffcc00+4% Critical Chance.|r|nConsecutive hits stack +8% AS & +10% Boss (+4% creep / +2% player) dmg (max 5).|nCalling your Bear also hatches a Devilsaur [Damage] with Savage Rend and Primal Bite."),
        ("AZ8a", "AEev", "ReplaceableTextures\\CommandButtons\\BTNHealCannon.blp", "Glibb, Loyal Ape",
         "|cffffcc00+3% Spell Vamp, +3% Lifesteal.|r|nSecond Wind below 40% HP (28% heal + cleanse, 65 s ICD) + PvE/PvP lifesteal.|nCalling your Bear also summons Glibb [Heal/Support] (4% AoE heal/3 s, cleanse, Wild Cheer)."),
        ("AZ8b", "AEev", "ReplaceableTextures\\CommandButtons\\BTNDwarfGolem.blp", "Clockwork Guardian",
         "|cffffcc00+5% Ability Speed, +6% Mana Efficiency.|r|nCalling your Bear also summons a Clockwork Guardian [Utility] with True Sight and a 2nd beam blocker.|nPulses 30% Static Field slow every 6 s and casts EMP Shock [Q]."),
        # Row 5 (Lv 15): Veteran's Edge
        ("AZ8c", "AEev", "ReplaceableTextures\\CommandButtons\\BTNMarksmanship.blp", "Marksmanship",
         "|cffffcc00+6% Critical Chance, +4% Spell Crit.|r|n20% chance on attacks to fire a Vital Shot dealing 2.75x vs Bosses, 2.0x vs creeps, and 1.35x vs player units."),
        ("AZ8d", "AEev", "ReplaceableTextures\\CommandButtons\\BTNEvasion.blp", "Heightened Reflexes",
         "|cffffcc00+4% Evasion, +3% Attack Speed.|r|n18% dodge vs physical attacks.|nDodging makes your next Q within 5 s cost 0 mana, deal +40% PvE (+15% PvP) dmg, and stun longer."),
        ("AZ8e", "AEev", "ReplaceableTextures\\CommandButtons\\BTNDefend.blp", "Loyal Protector",
         "|cffffcc00+7% Spell Resistance.|r|nWithin 650 of a living companion, 35% of damage to Brann redirects to it.|nWhen a companion falls or expires, allies within 550 heal for 20% max HP."),
        # Row 6 (Lv 18): Heart of the Alliance
        ("AZ8f", "AEev", "ReplaceableTextures\\CommandButtons\\BTNHolyBolt.blp", "Field Hospital",
         "|cffffcc00+5% Spell Amp, +4% Spell Vamp.|r|nExpedition Beacon heals up to 16 allies at +60% rate.|nContinues healing during combat (half rate in PvE/boss fights, quarter rate in PvP)."),
        ("AZ8g", "AEev", "ReplaceableTextures\\CommandButtons\\BTNBombardment.blp", "Sky-Captain's Salvo",
         "|cffffcc00+6% Attack Speed, +4% Spell Amp.|r|nAllies in Beacon light gain +15% AS and +25% Boss / +10% creep / +6% player dmg.|nGyrocopter Air Strike [R] delay drops from 5 s to 3.5 s with +25% carpet bomb damage."),
        ("AZ8h", "AEev", "ReplaceableTextures\\CommandButtons\\BTNMassTeleport.blp", "Leave No Dwarf Behind",
         "|cffffcc00+6% Ability Speed, +10% Resolve.|r|nBeacon Recall brings up to 5 nearby allied units (within 400) with Brann.|nCuts channel to 2.5 s and grants +20% move speed for 2 s on arrival."),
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

    # (code, 3.0 base item from patch3_objects.tsv, name, tooltip, passive 3.0 stat iabi)
    # Bases chosen per equipment slot from patch3_objects.tsv so WC3 3.0 equips them in the right slot.
    # None of these set iusa (check_json.py enforces iusa==0 on every ItemData.patch3 item).
    equip_items = [
        # 7 Field items (tier 1)
        ("IZ10", "eeh1", "Miner's Goggles (Field)", "Head (Field): +3 Intelligence.", ""),
        ("IZ11", "ebtv", "Expedition Coat (Field)", "Chest (Field): +100 Life.", ""),
        ("IZ12", "eclg", "Rune-Reader's Gloves (Field)", "Gloves (Field): +8% Attack Speed.", ""),
        ("IZ13", "ebhb", "Ram-Leather Boots (Field)", "Boots (Field): +15 Move Speed.", ""),
        ("IZ14", "ecrr", "League Band (Field)", "Ring (Field): +1 All Attributes.", ""),
        ("IZ15", "ephf", "Scoped Blunderbuss (Field)", "Primary (Field): +5 Attack Damage.", ""),
        ("IZ16", "efgc", "Excavator's Claw (Field)", "Offhand (Field): +3 Attack Damage.", ""),
        # 7 Relic items (tier 2) -- modest Patch 3.0 secondary stats
        ("IZ17", "eeh2", "Miner's Goggles (Relic)", "Head (Relic): +6 Intelligence, +3% Ability Speed, Survey cooldown -1 s.", "ACDw"),
        ("IZ18", "ebtv", "Expedition Coat (Relic)", "Chest (Relic): +200 Life, +1 Armor, +3% Spell Resistance.", "ASRw"),
        ("IZ19", "efrg", "Rune-Reader's Gloves (Relic)", "Gloves (Relic): +12% Attack Speed, +3% Critical Chance, runes and marks 1 s faster.", "ACSe"),
        ("IZ1a", "ebof", "Ram-Leather Boots (Relic)", "Boots (Relic): +25 Move Speed, +5% Resolve, Saddle Up in 2 s.", "AIR5"),
        ("IZ1b", "eres", "League Band (Relic)", "Ring (Relic): +2 All Attributes, +3% Spell Amp.", "AAPe"),
        ("IZ1c", "ephf", "Scoped Blunderbuss (Relic)", "Primary (Relic): +12 Attack Damage, +50 Range, +5% Critical Damage.", "ACXq"),
        ("IZ1d", "epfc", "Excavator's Claw (Relic)", "Offhand (Relic): +6 Attack Damage, +4% Mana Efficiency, digging takes 1 s.", "AMEr"),
        # 7 Titan items (tier 3, max 3 equipped) -- stronger modest Patch 3.0 secondary stats
        ("IZ1e", "eeh3", "Eye of the Makers (Titan)", "Head (Titan): +10 Intelligence, +6% Ability Speed, +4% Spell Crit, reveals traps and hidden doors within 600.", "ACDu,ASCu"),
        ("IZ1f", "ebtv", "Mithril Longcoat (Titan)", "Chest (Titan): +350 Life, +2 Armor, +7% Spell Resistance, 15% less boss cast damage.", "ASRq"),
        ("IZ1g", "ecmg", "Hands of the Earthen (Titan)", "Gloves (Titan): +18% Attack Speed, +6% Critical Chance, all channels 25% faster.", "ACSj"),
        ("IZ1h", "eboi", "Ley-Walker's Boots (Titan)", "Boots (Titan): +35 Move Speed, +8% Resolve, immune to cold/mud slow.", "AIRw"),
        ("IZ1i", "ersb", "Signet of the Three Brothers (Titan)", "Ring (Titan): +4 All Attributes, +6% Spell Amp, +3% Spell Vamp.", "AAPo,ASVr"),
        ("IZ1j", "ephf", "Titan-Bored Blunderbuss (Titan)", "Primary (Titan): +22 Attack Damage, +100 Range, +10% Critical Damage.", "ACXe"),
        ("IZ1k", "epfc", "Claw of Ironaya (Titan)", "Offhand (Titan): +10 Attack Damage, +7% Mana Efficiency, once per boss removes 1 Break Bar pip.", "AMEq"),
        # 7 Trinkets (Direct Workshop Active 3.0 items -- Favor + Gold, NO recipe; iusa=0, triggered via D command-bar!)
        ("IZ1m", "eigc", "Flash Powder", "Trinket (Active [D], 1 Favor): +2% Evasion. Blinds enemies within 250 for 1.5 s (60 s cd).", "AIEq"),
        ("IZ1n", "eigc", "Gnomish Net", "Trinket (Active [D], 1 Favor): +2% Ability Speed. Roots a non-hero unit for 2.5 s (45 s cd).", "ACDp"),
        ("IZ1o", "eigc", "Stoneform Charm", "Trinket (Active [D], 2 Favor): +5% Resolve. Takes 50% less damage for 3.5 s, cannot attack (60 s cd).", "AIR5"),
        ("IZ1p", "eigc", "Titan Key", "Trinket (Active [D], 2 Favor): +3% Spell Amp. Shatters 1 Boss Shield pip within 700 (45 s cd).", "AAPe"),
        ("IZ1q", "eigc", "Signal Flare", "Trinket (Active [D], 1 Favor): +2% Critical Chance. Reveals 1100 area with True Sight for 12 s (60 s cd).", "ACSr"),
        ("IZ1r", "eigc", "Cloak of Shadows (Trinket)", "Trinket (Active [D], 2 Favor): +3% Spell Resistance. Turns up to 6 nearby OTHER allied units invisible for 45 s (never Brann, not structures; breaks on attack/cast, 90 s cd).", "ASRw"),
        ("IZ1s", "eigc", "Lucky Compass", "Trinket (Active [D], 1 Favor): +2% Mana Efficiency. Next Survey reveals the exact spot (150 s cd).", "AImq"),
        # 5 Forsaken Kingdom specialty items (Relic tier, active/passive, iusa=0; Direct Workshop buys for Favor + Gold)
        ("IZ1t", "eicc", "Frostbite Rounds", "Ring (Relic): +3% Spell Vamp. Shots slow enemies by 30% for 3 s.", "ASVr"),
        ("IZ1u", "epfc", "Flail of the Deep", "Offhand (Relic, Active [D], 2 Favor): +8 Damage, +3% Lifesteal. Smashes creeps within 250 (30 s cd).", "ALs3"),
        ("IZ1v", "eboi", "Battering Boots", "Boots (Relic, Active [D], 2 Favor): +25 MS, +5% Resolve. Dashes 350 forward along facing (40 s cd).", "AIR5"),
        ("IZ1w", "efgc", "Lantern of the Deep", "Offhand (Relic, Active [D], 2 Favor): +2% Spell Vamp. Heals Brann & companions 25% + 250 personal light (45 s cd).", "ASVw"),
        ("IZ1x", "ephf", "Purging Torch", "Primary (Relic, Active [D], 2 Favor): +10 Damage, +3% Spell Resistance. Cleanses Brann & companions (35 s cd).", "ASRw"),
    ]
    direct_gold = {
        "IZ1m": 80, "IZ1n": 80, "IZ1q": 80, "IZ1s": 80,
        "IZ1o": 100, "IZ1p": 100, "IZ1r": 100,
        "IZ1u": 120, "IZ1v": 120, "IZ1w": 120, "IZ1x": 120,
    }
    direct_icons = {
        "IZ1m": "ReplaceableTextures\\CommandButtons\\BTNFlash.blp",
        "IZ1n": "ReplaceableTextures\\CommandButtons\\BTNEnsnare.blp",
        "IZ1o": "ReplaceableTextures\\CommandButtons\\BTNStoneForm.blp",
        "IZ1p": "ReplaceableTextures\\CommandButtons\\BTNGlyph.blp",
        "IZ1q": "ReplaceableTextures\\CommandButtons\\BTNFlare.blp",
        "IZ1r": "ReplaceableTextures\\CommandButtons\\BTNCloakOfFlames.blp",
        "IZ1s": "ReplaceableTextures\\CommandButtons\\BTNSpy.blp",
    }
    for code, base, name, tip, iabi in equip_items:
        gold = direct_gold.get(code, 0)
        mods = [
            field("unam", name, TEXT),
            field("iabi", iabi, TEXT),
            field("igol", gold), field("ilum", 0),
            field("iusa", 0), field("ipow", 0), field("isel", 1),
            field("idro", 0), field("ipaw", 0), field("iper", 0),
            field("utip", name, TEXT),
            field("utub", tip, TEXT),
        ]
        if code in direct_icons:
            mods.append(field("iico", direct_icons[code], TEXT))
        if gold > 0:
            mods += [field("isst", 1), field("isto", 1), field("istr", 5)]
        write_obj("ItemData.patch3", code, base, mods)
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
