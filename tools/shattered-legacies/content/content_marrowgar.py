"""Lord Marrowgar (Scourge Strength Hero) object data generator.

Creates:
  UZaa  Lord Marrowgar (Guardian of Icecrown, Scourge Strength Hero, Ucrl base)
  AZap  Q: Bone Spike (4-level hero instant ANcl, Ncl6="stomp")
  AZaq  W: Cold Flame (4-level hero instant ANcl, Ncl6="howlofterror")
  AZar  E: Bone Splice (4-level hero passive ANca, nca1=0, C# handles 4-target 115/135/155/175% cleave)
  AZas  Z: Bone Armor (1-level innate passive AUts, +2 armor, 15% melee return, Crypt Lord spikes visual)
  AZat  R: Bone Storm (3-level hero ultimate AOww, native Attack Walk Stand Spin animation)
  AZau  Bone Spike Stun (4-level dummy ACtb stun with shorter hero durations)

Also appends UZaa to Scourge's Altar of Darkness (uaod) utra.

Usage (repo root):
  python3 tools/shattered-legacies/content/content_marrowgar.py
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import MAP, rewrite, write_new  # noqa: E402
from content_0870 import add_utra, channel_abil, leveled  # noqa: E402


def build_marrowgar():
    # AZap: Q Bone Spike (4-level hero instant ANcl, button (0,2)/(0,0), Ncl6="stomp")
    channel_abil(
        "AZap", "Bone Spike", "(Lord Marrowgar)",
        "ReplaceableTextures\\CommandButtons\\BTNFreezeField.blp",
        hero=True, levels=4, bx=0, by=2, rbx=0, rby=0, hotkey="Q",
        ncl1=0, ncl2=0, ncl3=1, ncl6="stomp",
        acdn=[12, 12, 11, 10], amcs=[90, 100, 110, 120],
        aran=[450, 450, 450, 450], aare=[450, 450, 450, 450],
        tips=[f"Bone Spike - [|cffffcc00Level {i}|r]" for i in range(1, 5)],
        ubs=[
            "Erupts jagged bone spikes in all directions within 450 range, dealing 60 damage and stunning enemy land units for 1.0 second (0.5 seconds on heroes).",
            "Erupts jagged bone spikes in all directions within 450 range, dealing 100 damage and stunning enemy land units for 1.35 seconds (0.7 seconds on heroes).",
            "Erupts jagged bone spikes in all directions within 450 range, dealing 140 damage and stunning enemy land units for 1.7 seconds (0.9 seconds on heroes).",
            "Erupts jagged bone spikes in all directions within 450 range, dealing 180 damage and stunning enemy land units for 2.0 seconds (1.1 seconds on heroes).",
        ],
        ret="Learn Bone Spike - [|cffffcc00Level %d|r]",
        rut="Shatters the ground around Lord Marrowgar with a 360-degree ring of bone spikes, damaging and briefly stunning nearby enemy land units.|n|n"
            "|cffffcc00Level 1|r - 60 damage, 1.0s stun (0.5s heroes).|n"
            "|cffffcc00Level 2|r - 100 damage, 1.35s stun (0.7s heroes).|n"
            "|cffffcc00Level 3|r - 140 damage, 1.7s stun (0.9s heroes).|n"
            "|cffffcc00Level 4|r - 180 damage, 2.0s stun (1.1s heroes).",
    )

    # AZau: Bone Spike Stun (4-level dummy ACtb stun, ORDER_CREEP_THUNDERBOLT; shorter durations on heroes)
    stun_mods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 4},
        {"Id": "anam", "Type": 3, "Value": "Bone Spike Stun"},
        {"Id": "ansf", "Type": 3, "Value": "(Marrowgar Dummy)"},
        {"Id": "amat", "Type": 3, "Value": ""},
        {"Id": "aani", "Type": 3, "Value": ""},
        {"Id": "amsp", "Value": 99999},
    ]
    stun_mods += leveled("amcs", [0, 0, 0, 0])
    stun_mods += leveled("acdn", [0, 0, 0, 0], typ=2)
    stun_mods += leveled("aran", [9999, 9999, 9999, 9999], typ=2)
    stun_mods += leveled("Ctb1", [0, 0, 0, 0], typ=2, ptr=1)
    stun_mods += leveled("adur", [1.0, 1.35, 1.7, 2.0], typ=2)
    stun_mods += leveled("ahdu", [0.5, 0.7, 0.9, 1.1], typ=2)
    stun_mods += leveled("atar", ["ground,vulnerable"] * 4, typ=3)
    write_new("AbilityData", "AZau", "ACtb", stun_mods)

    # AZaq: W Cold Flame (4-level hero instant ANcl, button (1,2)/(1,0), Ncl6="howlofterror")
    channel_abil(
        "AZaq", "Cold Flame", "(Lord Marrowgar)",
        "ReplaceableTextures\\CommandButtons\\BTNBlueImmolationOn.blp",
        hero=True, levels=4, bx=1, by=2, rbx=1, rby=0, hotkey="W",
        ncl1=0, ncl2=0, ncl3=1, ncl6="howlofterror",
        acdn=[16, 15, 14, 13], amcs=[100, 115, 130, 145],
        aran=[325, 325, 325, 325], aare=[325, 325, 325, 325],
        tips=[f"Cold Flame - [|cffffcc00Level {i}|r]" for i in range(1, 5)],
        ubs=[
            "Ignites freezing blue flames around Lord Marrowgar (325 radius), healing him for 50 plus 20 per second over 3 seconds while burning nearby enemies for 45 plus 20 per second.",
            "Ignites freezing blue flames around Lord Marrowgar (325 radius), healing him for 80 plus 30 per second over 3 seconds while burning nearby enemies for 75 plus 30 per second.",
            "Ignites freezing blue flames around Lord Marrowgar (325 radius), healing him for 110 plus 40 per second over 3 seconds while burning nearby enemies for 105 plus 40 per second.",
            "Ignites freezing blue flames around Lord Marrowgar (325 radius), healing him for 140 plus 50 per second over 3 seconds while burning nearby enemies for 135 plus 50 per second.",
        ],
        ret="Learn Cold Flame - [|cffffcc00Level %d|r]",
        rut="Engulfs the ground around Lord Marrowgar in cold blue flame, healing himself while searing enemy units in a wide area over 3 seconds.|n|n"
            "|cffffcc00Level 1|r - Heals 110 total, deals 105 total damage.|n"
            "|cffffcc00Level 2|r - Heals 170 total, deals 165 total damage.|n"
            "|cffffcc00Level 3|r - Heals 230 total, deals 225 total damage.|n"
            "|cffffcc00Level 4|r - Heals 290 total, deals 285 total damage.",
    )

    # AZar: E Bone Splice (4-level hero passive ANca, nca1=0 so C# deals exact 115/135/155/175% to <=4 nearby enemies)
    splice_mods = [
        {"Id": "aher", "Value": 1},
        {"Id": "alev", "Value": 4},
        {"Id": "arac", "Type": 3, "Value": "undead"},
        {"Id": "anam", "Type": 3, "Value": "Bone Splice"},
        {"Id": "ansf", "Type": 3, "Value": "(Lord Marrowgar)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNRaiderCleavingAttackPassive.blp"},
        {"Id": "arar", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNRaiderCleavingAttackPassive.blp"},
        {"Id": "abpx", "Value": 2},
        {"Id": "abpy", "Value": 2},
        {"Id": "arpx", "Value": 2},
        {"Id": "arpy", "Value": 0},
        {"Id": "ahky", "Type": 3, "Value": "E"},
        {"Id": "arhk", "Type": 3, "Value": "E"},
        {"Id": "aret", "Type": 3, "Value": "Learn Bone Splice - [|cffffcc00Level %d|r]"},
        {"Id": "arut", "Type": 3, "Value": "Lord Marrowgar's sweeping axe strikes deal 100% damage to his primary target and amplified cleave damage to up to 4 enemy land units within short range (185).|n|n"
                                           "|cffffcc00Level 1|r - 115% damage to up to 4 secondary targets.|n"
                                           "|cffffcc00Level 2|r - 135% damage to up to 4 secondary targets.|n"
                                           "|cffffcc00Level 3|r - 155% damage to up to 4 secondary targets.|n"
                                           "|cffffcc00Level 4|r - 175% damage to up to 4 secondary targets."},
    ]
    splice_mods += leveled("nca1", [0.0, 0.0, 0.0, 0.0], typ=2, ptr=1)
    splice_mods += leveled("aare", [185, 185, 185, 185], typ=2)
    splice_mods += leveled("atp1", [f"Bone Splice - [|cffffcc00Level {i}|r]" for i in range(1, 5)], typ=3)
    splice_mods += leveled("aub1", [
        "Melee attacks deal 100% damage to the primary target and cleave for 115% damage to up to 4 nearby enemy land units within 185 range.",
        "Melee attacks deal 100% damage to the primary target and cleave for 135% damage to up to 4 nearby enemy land units within 185 range.",
        "Melee attacks deal 100% damage to the primary target and cleave for 155% damage to up to 4 nearby enemy land units within 185 range.",
        "Melee attacks deal 100% damage to the primary target and cleave for 175% damage to up to 4 nearby enemy land units within 185 range.",
    ], typ=3)
    write_new("AbilityData", "AZar", "ANca", splice_mods)

    # AZas: Extra innate passive Bone Armor (1-level unit AUts, button (0,1), Crypt Lord spikes animation)
    armor_mods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 1},
        {"Id": "arac", "Type": 3, "Value": "undead"},
        {"Id": "anam", "Type": 3, "Value": "Bone Armor"},
        {"Id": "ansf", "Type": 3, "Value": "(Lord Marrowgar)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNIceShardPassive.blp"},
        {"Id": "abpx", "Value": 0},
        {"Id": "abpy", "Value": 1},
        {"Level": 1, "Pointer": 1, "Id": "Uts1", "Type": 2, "Value": 0.15},
        {"Level": 1, "Pointer": 2, "Id": "Uts2", "Type": 2, "Value": 1.0},
        {"Level": 1, "Pointer": 3, "Id": "Uts3", "Value": 2},
        {"Level": 1, "Id": "atp1", "Type": 3, "Value": "Bone Armor"},
        {"Level": 1, "Id": "aub1", "Type": 3, "Value": "Jagged bones encase Lord Marrowgar, granting 2 bonus armor and returning 15% of melee attack damage to attackers."},
    ]
    write_new("AbilityData", "AZas", "AUts", armor_mods)

    # AZat: R Bone Storm (3-level hero ultimate AOww, button (3,2)/(3,0), native Attack Walk Stand Spin)
    storm_mods = [
        {"Id": "aher", "Value": 1},
        {"Id": "alev", "Value": 3},
        {"Id": "arlv", "Value": 6},
        {"Id": "alsk", "Value": 2},
        {"Id": "arac", "Type": 3, "Value": "undead"},
        {"Id": "anam", "Type": 3, "Value": "Bone Storm"},
        {"Id": "ansf", "Type": 3, "Value": "(Lord Marrowgar)"},
        {"Id": "aart", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNSoulArmor.blp"},
        {"Id": "arar", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNSoulArmor.blp"},
        {"Id": "abpx", "Value": 3},
        {"Id": "abpy", "Value": 2},
        {"Id": "arpx", "Value": 3},
        {"Id": "arpy", "Value": 0},
        {"Id": "ahky", "Type": 3, "Value": "R"},
        {"Id": "arhk", "Type": 3, "Value": "R"},
        {"Id": "aret", "Type": 3, "Value": "Learn Bone Storm - [|cffffcc00Level %d|r]"},
        {"Id": "arut", "Type": 3, "Value": "Lord Marrowgar whirls into a devastating storm of bone and frost, becoming immune to magic and dealing heavy damage per second to nearby enemy land units.|n|n"
                                          "|cffffcc00Level 1|r - 90 damage per second for 5 seconds.|n"
                                          "|cffffcc00Level 2|r - 135 damage per second for 6 seconds.|n"
                                          "|cffffcc00Level 3|r - 180 damage per second for 7 seconds."},
    ]
    storm_mods += leveled("Oww1", [90, 135, 180], typ=2, ptr=1)
    storm_mods += leveled("aare", [240, 240, 240], typ=2)
    storm_mods += leveled("adur", [5.0, 6.0, 7.0], typ=2)
    storm_mods += leveled("ahdu", [5.0, 6.0, 7.0], typ=2)
    storm_mods += leveled("acdn", [75.0, 65.0, 55.0], typ=2)
    storm_mods += leveled("amcs", [150, 150, 150])
    storm_mods += leveled("atar", ["enemies,ground,neutral,organic,structure"] * 3, typ=3)
    storm_mods += leveled("atp1", [f"Bone Storm - [|cffffcc00Level {i}|r]" for i in range(1, 4)], typ=3)
    storm_mods += leveled("aub1", [
        "Whirls into a storm of bone and frost, becoming immune to magic and dealing 90 damage per second to nearby enemy land units for 5 seconds.",
        "Whirls into a storm of bone and frost, becoming immune to magic and dealing 135 damage per second to nearby enemy land units for 6 seconds.",
        "Whirls into a storm of bone and frost, becoming immune to magic and dealing 180 damage per second to nearby enemy land units for 7 seconds.",
    ], typ=3)
    write_new("AbilityData", "AZat", "AOww", storm_mods)

    # UZaa: Lord Marrowgar (Scourge Strength Hero, Ucrl base)
    unit_mods = [
        {"Id": "unam", "Type": 3, "Value": "Guardian of Icecrown"},
        {"Id": "upro", "Type": 3, "Value": "Lord Marrowgar"},
        {"Id": "unsf", "Type": 3, "Value": "(Scourge)"},
        {"Id": "urac", "Type": 3, "Value": "undead"},
        {"Id": "upra", "Type": 3, "Value": "STR"},
        {"Id": "umdl", "Type": 3, "Value": "war3mapImported\\LordMarrowgar.mdl"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNLordMarrowgar.blp"},
        {"Id": "ussi", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNLordMarrowgar.blp"},
        {"Id": "usca", "Type": 1, "Value": 1.0},
        {"Id": "ucol", "Type": 2, "Value": 16},
        {"Id": "ustr", "Value": 28},
        {"Id": "ustp", "Type": 2, "Value": 3.6},
        {"Id": "uagi", "Value": 15},
        {"Id": "uagp", "Type": 2, "Value": 1.4},
        {"Id": "uint", "Value": 17},
        {"Id": "uinp", "Type": 2, "Value": 1.8},
        {"Id": "uhpm", "Value": 200},
        {"Id": "udef", "Value": 3},
        {"Id": "ua1b", "Value": 36},
        {"Id": "ua1c", "Type": 2, "Value": 1.9},
        {"Id": "umvs", "Value": 290},
        {"Id": "uhrt", "Type": 3, "Value": "always"},
        {"Id": "upri", "Value": 16},
        {"Id": "upgr", "Type": 3, "Value": "R01D"},
        {"Id": "ubld", "Value": 13},
        {"Id": "ugol", "Value": 100},
        {"Id": "ulum", "Value": 0},
        {"Id": "ulur", "Value": 0},
        {"Id": "ufoo", "Value": 0},
        {"Id": "ubpx", "Value": 0},
        {"Id": "ubpy", "Value": 1},
        {"Id": "uhot", "Type": 3, "Value": "A"},
        {"Id": "uhab", "Type": 3, "Value": "AZap,AZaq,AZar,AZat,Aamk"},
        {"Id": "uabi", "Type": 3, "Value": "AInv,AZas"},
        {"Id": "utip", "Type": 3, "Value": "Summon Lord Marrowgar"},
        {"Id": "uawt", "Type": 3, "Value": "Revive Lord Marrowgar"},
        {"Id": "utpr", "Type": 3, "Value": "Revive Lord Marrowgar"},
        {"Id": "utub", "Type": 3, "Value": "Colossal skeletal guardian forged from the bones of the fallen. Strength melee Hero with Bone Spike, Cold Flame, Bone Splice, Bone Armor, and Bone Storm."},
    ]
    write_new("UnitData", "UZaa", "Ucrl", unit_mods, "玛洛加尔领主")
    add_utra("uaod", "UZaa")
    print("Generated Lord Marrowgar (UZaa) + abilities (AZap..AZau) and updated uaod.")


if __name__ == "__main__":
    build_marrowgar()
