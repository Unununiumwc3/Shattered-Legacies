"""Three small conquerable fallback factions made from WL's creeps (0.85.0, hand-made, stock skills only).

Usage (repo root):  python3 tools/shattered-legacies/content/minor_factions.py
Writes per faction
  mapdata/WarcraftLegacies/UnitData/<id>.json                                   its units, buildings and heroes
  src/WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/<Name>ObjectInfo.cs   object limits (GENERATED)
  src/WarcraftLegacies.Source/ShatteredLegacies/Timelines/Factions/<Name>/<Name>Objects.g.cs   the ids as constants

The Defias Brotherhood (Stormwind's fallback, ids ?Zp?): WL's bandit creeps as Defias units -- every one with
  Pillage -- and two heroes: Dunco Ratsbon (the cutthroat who wants the loot) and Count Clessington (the noble who
  wants Stormwind's estates). No buildings: recruits come every turn (code).
The Centaur Khans (the Tauren's fallback, ids ?Zl?): five khan heroes, one per clan; the centaur units are WL's creep
  centaurs, given every turn by code (no buildings train them).
The Furbolgs (the Druids' fallback, ids ?Zu?, 0.86): one hero, Nafien, and the Totem Lodge of Ursoc (his altar, the
  HQ); WL's creep furbolgs every turn, more and stronger for each world tree their side holds (code).
The Harpies (the Black Empire's fallback, ids ?Zj?): harpy units with a price, the Harpy Nest and the Harpy Roost
  (WL's preplaced nests at Stonetalon become these), two heroes. No tech.
"""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
SHARED = os.path.join(ROOT, "src", "WarcraftLegacies.Shared", "ShatteredLegacies", "FactionObjectLimits")
FACTIONS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Timelines", "Factions")
BTN = "ReplaceableTextures\\CommandButtons\\"


def s(fid, value):
    return {"Id": fid, "Type": 3, "Value": value}


def n(fid, value):
    return {"Id": fid, "Value": value}


def r(fid, value):
    return {"Id": fid, "Type": 1, "Value": value}


def u(fid, value):
    return {"Id": fid, "Type": 2, "Value": value}


def sl(fid, value, level=1, ptr=None):
    m = {"Level": level}
    if ptr is not None:
        m["Pointer"] = ptr
    m.update({"Id": fid, "Type": 3, "Value": value})
    return m


def nl(fid, value, level=1, ptr=None):
    m = {"Level": level}
    if ptr is not None:
        m["Pointer"] = ptr
    m.update({"Id": fid, "Value": value})
    return m


def ul(fid, value, level=1, ptr=None):
    m = {"Level": level}
    if ptr is not None:
        m["Pointer"] = ptr
    m.update({"Id": fid, "Type": 2, "Value": value})
    return m


def main_mods(base):
    """the main map's changes of a stock unit (WL's creep stats), without the fields we set ourselves"""
    f = os.path.join(MAP, "UnitData", base + ".json")
    return json.load(open(f, encoding="utf-8"))["Modifications"] if os.path.exists(f) else []


def merged(base, mods):
    own = {m["Id"] for m in mods}
    return [m for m in main_mods(base) if m["Id"] not in own] + mods


def write(oid, base, mods):
    with open(os.path.join(MAP, "UnitData", oid + ".json"), "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps({"OldId": base, "NewId": oid, "Unk": [0], "Modifications": mods}, indent=2,
                           ensure_ascii=False))


def write_ability(oid, base, mods):
    with open(os.path.join(MAP, "AbilityData", oid + ".json"), "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps({"OldId": base, "NewId": oid, "Unk": [0], "Modifications": mods}, indent=2,
                           ensure_ascii=False))


def fourcc(code):
    return int.from_bytes(code.encode("latin1"), "big")


def hero(oid, base, title, proper, skills, model, icon, attr, suffix, story, extra=None, scale=1.0):
    mods = [s("unam", title), s("upro", proper), s("uhab", skills + ",Aamk"), s("uabi", "AInv"), s("unsf", suffix),
            n("ugol", 100), n("ulum", 0), s("ureq", ""), s("uico", BTN + icon), s("umdl", model),
            s("uawt", "Revive " + proper), s("utpr", "Revive " + proper), s("utip", "Summon " + proper),
            s("utub", story), s("upra", attr), r("usca", scale)]
    extra = extra or []
    own = {m["Id"] for m in extra}
    write(oid, base, [m for m in mods if m["Id"] not in own] + extra)


# ---------------------------------------------------------------- the Defias Brotherhood
DEFIAS_UNITS = [  # id, stock base, name, category, abilities of the main map's creep (+ Pillage)
    ("nZp0", "nban", "Defias Bandit", "Fighter", "Ashm"),
    ("nZp1", "nbrg", "Defias Brigand", "Marksman", "A0P0,Ashm"),
    ("nZp2", "nrog", "Defias Rogue", "Fighter", "ACct,Ashm"),
    ("nZp3", "nass", "Defias Assassin", "Marksman", "ACvs,Ashm"),
    ("nZp4", "nenf", "Defias Enforcer", "Tank", "A020,ACct,ACev"),
]
DEFIAS_HEROES = [
    ("OZp5", "Obla", "Kingpin of the Defias", "Dunco Ratsbon", "AEfk,AOwk,AOcr,AOmi",
     "units\\creeps\\BanditLord\\BanditLord", "BTNBanditLord.blp", "AGI", "Support",
     "A cutthroat who learned his trade in Westfall's ditches. He wants the loot -- every coin Stormwind's nobles ever "
     "kept from honest men. Fan of Knives, Wind Walk, Critical Strike; ultimate Mirror Image."),
    ("HZp6", "Hamg", "Patron of the Brotherhood", "Count Clessington", "ANsi,AHad,AOhx,ANch",
     "units\\creeps\\HumanMage\\HumanMage", "BTNBanditMage.blp", "INT", "Support",
     "A count without a county. The House of Nobles took his lands; the Brotherhood will take them back -- and every "
     "estate of the men who voted against him. Silence, Devotion Aura, Hex; ultimate Charm."),
]


def defias():
    for oid, base, name, _, abil in DEFIAS_UNITS:
        extra = [s("unam", name), s("unsf", "(Defias)"), s("uabi", abil + ",Asal")]
        if oid == "nZp1":
            extra.append(n("ufoo", 1))
        write(oid, base, merged(base, extra))
    for oid, base, title, proper, skills, model, icon, attr, _, story in DEFIAS_HEROES:
        hero(oid, base, title, proper, skills, model, icon, attr, "(Defias)", story,
             [s("uabi", "AInv,Asal")])
    limits = [(oid, 200, cat, name) for oid, _, name, cat, _ in DEFIAS_UNITS]
    limits += [(h[0], 1, h[8], h[3]) for h in DEFIAS_HEROES]
    consts = [(c, oid) for c, oid in zip(["Bandit", "Brigand", "Rogue", "Assassin", "Enforcer"],
                                         [u[0] for u in DEFIAS_UNITS])]
    consts += [("Ratsbon", "OZp5"), ("Clessington", "HZp6")]
    return "Defias", limits, consts


# ---------------------------------------------------------------- the Centaur Khans
# the five khans (warcraft.wiki.gg "khan": the clans' current khans); the clan's camp is in CentaurFallback.cs
KHANS = [
    ("OZl0", "Khan of the Kolkar", "Khan Leh'Prah", "AOsh,AOws,AOcr,AOre", "STR", "AZl0",
     "The Kolkar ride the Barrens around Thunder Bluff -- the first to swear the Blood-Oath of the Hunt. Innate "
     "Endurance Aura (+10% movement speed, +5% attack speed). Shockwave, War Stomp, Critical Strike; ultimate "
     "Reincarnation."),
    ("OZl1", "Khan of the Galak", "Khan Ablinh", "AEfk,AEev,ANba,ANst", "AGI", "AZl1",
     "The Galak archers of the southern Barrens and the Needles. Innate Trueshot Aura (+10% ranged attack damage). "
     "Fan of Knives, Evasion, Black Arrow; ultimate Stampede."),
    ("OZl2", "Khan of the Maraudine", "Khan Hratha", "AOcl,AOhx,ANht,AOvd", "INT", "AZl2",
     "The Maraudine, sons of Theradras, raid the coast of Durotar. Innate Brilliance Aura (+0.75 mana/sec). Chain "
     "Lightning, Hex, Howl of Terror; ultimate Big Bad Voodoo."),
    ("OZl3", "Khan of the Magram", "Khan Kammah", "AHbh,AHtc,ANca,AHav", "STR", "AZl3",
     "The Magram rule the wastes of Desolace -- the strongest clan, by their own word. Innate Command Aura (+8% "
     "attack damage). Bash, Thunder Clap, Cleaving Attack; ultimate Avatar."),
    ("OZl4", "Khan of the Gelkis", "Khan Shodo", "AEer,AOhw,AOsw,AOeq", "INT", "AZl4",
     "The Gelkis earthcallers keep Theradras' old ways at the edge of Feralas. Innate Thorns Aura (10% melee damage "
     "returned). Entangling Roots, Healing Wave, Serpent Ward; ultimate Earthquake."),
]
KHAN_AURAS = [
    ("AZl0", "SCae", "Endurance Aura",
     "Increases nearby friendly units' movement speed by 10% and attack speed by 5%.",
     [ul("Oae1", 0.10, ptr=1), ul("Oae2", 0.05, ptr=2)]),
    ("AZl1", "ACat", "Trueshot Aura",
     "Increases nearby friendly units' ranged attack damage by 10%.",
     [ul("Ear1", 0.10, ptr=1)]),
    ("AZl2", "ACba", "Brilliance Aura",
     "Gives additional mana regeneration of 0.75 mana per second to nearby friendly units.",
     [ul("Hab1", 0.75, ptr=1)]),
    ("AZl3", "ACac", "Command Aura",
     "Gives 8% extra damage to the attacks of nearby friendly units.",
     [ul("Cac1", 0.08, ptr=1)]),
    ("AZl4", "ACah", "Thorns Aura",
     "Gives nearby friendly units a damage shield that returns 10% of melee attack damage to attackers.",
     [ul("Eah1", 0.10, ptr=1)]),
]
CENTAUR_UNITS = [("ncen", "Fighter"), ("ncea", "Marksman"), ("ncim", "Marksman"), ("ncks", "Support")]


def centaur():
    for aid, base, name, tip, data in KHAN_AURAS:
        write_ability(aid, base, [
            n("aher", 0), n("alev", 1), s("areq", ""), s("arqa", ""), s("arac", "orc"),
            ul("aare", 900.0), n("abpx", 3), n("abpy", 1),
            s("anam", name), s("ansf", "(Centaur Khan)"),
            sl("atp1", name), sl("aub1", tip)] + data)
    write_ability("AZl5", "Ahwd", [
        n("aher", 0), n("alev", 1), s("areq", ""), s("arqa", ""), s("arac", "orc"),
        s("anam", "Healing Ward"), s("ansf", "(Centaur Shaman)"),
        s("aart", BTN + "BTNHealingWard.blp"), n("abpx", 0), n("abpy", 2), s("ahky", "Q"),
        sl("hwdu", "ohwd"), nl("amcs", 150), ul("acdn", 20.0), ul("adur", 25.0), ul("ahdu", 25.0),
        ul("aran", 500.0),
        sl("atp1", "Healing Ward [|cffffcc00Q|r]"),
        sl("aub1", "Summons an immovable ward that heals nearby friendly non-mechanical units for 2% of their max "
                   "hit points per second. Lasts 25 seconds.")])
    write_ability("AZl6", "ANcl", [
        n("aher", 0), n("alev", 1), s("areq", ""), s("arqa", ""), s("arac", "orc"),
        s("anam", "Gale Winds"), s("ansf", "(Centaur Shaman)"),
        s("aart", BTN + "BTNTornado.blp"), n("abpx", 1), n("abpy", 2), s("ahky", "W"),
        s("aani", "spell"), s("acat", ""), s("acap", ""), s("aeat", ""), s("atat", ""),
        ul("aare", 600.0), nl("amcs", 100), ul("acdn", 25.0), ul("adur", 10.0), ul("ahdu", 10.0),
        ul("Ncl1", 0.0, ptr=1), nl("Ncl2", 0, ptr=2), nl("Ncl3", 1, ptr=3), nl("Ncl5", 0, ptr=5),
        sl("Ncl6", "roar", ptr=6),
        sl("atp1", "Gale Winds [|cffffcc00W|r]"),
        sl("aub1", "Calls a rushing wind around the shaman, increasing nearby allied units' movement speed by 30% "
                   "for 10 seconds.")])
    for oid, title, proper, skills, attr, aura, story in KHANS:
        hero(oid, "Otch", title, proper, skills, "units\\creeps\\CentaurKhan\\CentaurKhan", "BTNCentaurKhan.blp",
             attr, "(Centaur)", story, [s("uabi", "AInv," + aura)], scale=1.15)
    write("nZl5", "ncks", merged("ncks", [
        s("unam", "Centaur Shaman"), s("unsf", "(Centaur)"), s("uabi", "AZl5,AZl6"), s("udaa", ""),
        s("ua1t", "magic"), n("ua1b", 22), n("uhpm", 580), n("umpm", 400), n("umpi", 250), u("umpr", 1.25),
        n("ufoo", 3), n("umvs", 350), s("umdl", "units\\creeps\\CentaurKhan\\CentaurKhan"), r("usca", 1.25),
        n("uclr", 145), n("uclg", 215), n("uclb", 255), s("uico", BTN + "BTNSpiritWalker.blp"),
        s("utub", "Ethereal centaur spirit-caller that hurls magic bolts. Casts Healing Ward and Gale Winds.")]))
    write("nZl6", "nct2", merged("nct2", [
        s("unam", "Great Centaur Tent"), s("unsf", "(Centaur)"), r("usca", 1.45), r("ussc", 1.45),
        n("ufma", 60), n("ugol", 0), n("ulum", 0), s("uico", BTN + "BTNCentaurKhan.blp"),
        s("utub", "The great war-tent of a Centaur clan. Provides food, anchors the clan's camp, and cannot be "
                  "destroyed.")]))
    limits = [(k[0], 1, "Support" if k[4] == "INT" else "Tank", k[2]) for k in KHANS]
    limits += [(u_id, 200, cat, u_id) for u_id, cat in CENTAUR_UNITS]
    limits += [("nZl5", 200, "Support", "Centaur Shaman"), ("nZl6", 5, "TownHall", "Great Centaur Tent")]
    consts = list(zip(["LehPrah", "Ablinh", "Hratha", "Kammah", "Shodo"], [k[0] for k in KHANS]))
    consts += list(zip(["Outrunner", "Archer", "Impaler", "Sorcerer"], [u_id for u_id, _ in CENTAUR_UNITS]))  # WL's creeps
    consts += [("Shaman", "nZl5"), ("GreatTent", "nZl6"), ("HealingWard", "AZl5"), ("GaleWinds", "AZl6")]
    return "Centaur", limits, consts


# ---------------------------------------------------------------- the Harpies
HARPY_UNITS = [  # id, stock base, name, category, gold, food, build time
    ("nZj0", "nhar", "Harpy Scout", "Fighter", 120, 2, 20),
    ("nZj1", "nhrr", "Harpy Rogue", "Fighter", 160, 2, 24),
    ("nZj2", "nhrw", "Harpy Windwitch", "Support", 180, 2, 26),
    ("nZj3", "nhrh", "Harpy Storm-hag", "Support", 260, 3, 32),
]
HARPY_HEROES = [
    ("OZj6", "Obla", "Matriarch of the Bloodfeathers", "Serena Bloodfeather", "AEsh,AEev,AOcr,AUls",
     "units\\creeps\\HarpyQueen\\HarpyQueen", "BTNHarpyQueen.blp", "AGI", "Support",
     "Freed from the whispers of the deep, she follows the banner of whoever broke them. Strikes both ground and air "
     "foes in melee. Shadow Strike, Evasion, Critical Strike; ultimate Locust Swarm.",
     2.0, [r("ussc", 1.5), s("ua1g", "air,ground,structure,debris,item,ward"), s("ua1w", "normal"), n("ua1r", 128),
           n("uaen", 1)]),
    ("OZj7", "Ofar", "Storm Witch of the Bloodfury", "Sister Hatelash", "ANfl,ANsi,AUsl,ANto",
     "units\\creeps\\HarpyWitch\\HarpyWitch", "BTNHarpyWitch.blp", "INT", "Support",
     "The winds of Stonetalon answer her shriek. Forked Lightning, Silence, Sleep; ultimate Tornado.",
     1.85, []),
    ("OZja", "Ofar", "Matriarch of the Dry Hills", "Sister Rathtalon", "AEfk,AEar,ANba,ANst",
     "units\\creeps\\Harpy\\Harpy", "BTNHarpy.blp", "AGI", "Support",
     "Huntress of the Barrens' dry hills, rallying the flocks to strike from above. Fan of Knives, Trueshot Aura, "
     "Black Arrow; ultimate Stampede.",
     1.85, [s("ureq", "RZj0")]),
    ("OZjb", "Ofar", "Matriarch of Teldrassil", "Fury Shelda", "AOcl,ANht,AHab,AEsf",
     "units\\creeps\\HarpyWitch\\HarpyWitch", "BTNHarpyWitch.blp", "INT", "Support",
     "A tempest-calling matriarch whose brood haunted Teldrassil's boughs. Chain Lightning, Howl of Terror, "
     "Brilliance Aura; ultimate Starfall.",
     1.85, [s("ureq", "RZj1")]),
]
HARPY_CONDITIONS = [
    ("RZj0", "Quest Completed: Matriarch of the Dry Hills"),
    ("RZj1", "Quest Completed: The Relics of Teldrassil"),
]


def write_upgrade(oid, base, mods):
    with open(os.path.join(MAP, "UpgradeData", oid + ".json"), "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps({"OldId": base, "NewId": oid, "Unk": [0], "Modifications": mods}, indent=2,
                           ensure_ascii=False))


def harpies():
    harpy_extra = {
        "nZj0": [s("uabi", "A03T,ACev"), n("umpm", 150), n("umpi", 150), {"Id": "umpr", "Type": 2, "Value": 1.5},
                 s("utub", "Light flying ranged scout that hurls pin-feathers. Has Evasion and can cast Wind Walk "
                           "to turn invisible and move faster.")],
        "nZj1": [s("uabi", "A05H,A0EH"), s("udaa", "A0EH"),
                 s("utub", "Swift flying ranged raider that hurls poisoned pin-feathers. Has Slow Poison and Frenzy.")],
    }
    for oid, base, name, _, gold, food, bt in HARPY_UNITS:
        write(oid, base, merged(base, [s("unam", name), s("unsf", "(Harpies)"), n("ugol", gold), n("ulum", 0),
                                       n("ufoo", food), n("ubld", bt)] + harpy_extra.get(oid, [])))
    # Unselectable autonomous flying scavenger for the Broodmother (Locust + Invulnerable, like Kezan trade ships)
    write("nZj8", "nhar", merged("nhar", [
        s("unam", "Harpy Scavenger"), s("unsf", "(Harpies)"), s("uabi", "Aloc,Avul"), s("umvt", "fly"),
        {"Id": "umvh", "Type": 2, "Value": 200}, n("umvs", 350), {"Id": "ucol", "Type": 2, "Value": 0},
        s("umdl", "units\\creeps\\Harpy\\Harpy"), r("usca", 0.55), s("uico", BTN + "BTNHarpy.blp"),
        n("uaen", 0), n("ufoo", 0), n("ugol", 0), n("ulum", 0), n("upoi", 0),
        s("utub", "An autonomous harpy scavenger that collects corpses from nearby battles to feed the Broodmother.")]))
    # Spectral caster harpy (aesthetic ethereal look via tint + runtime vertex alpha; attacks normally with magic)
    write("nZj9", "nhrw", merged("nhrw", [
        s("unam", "Harpy Spiritweaver"), s("unsf", "(Harpies)"), s("uabi", "ACcy,ACr2"),
        s("uarm", "Ethereal"), s("ua1t", "magic"), s("ua1g", "air,ground,structure,debris,ward"),
        n("ua1b", 26), n("uhpm", 420), n("umpm", 400), n("umpi", 200),
        s("umdl", "units\\creeps\\HarpyWitch\\HarpyWitch"), r("usca", 1.25),
        n("uclr", 145), n("uclg", 205), n("uclb", 255),
        s("uico", BTN + "BTNEtherealFormOn.blp"),
        n("ugol", 220), n("ulum", 0), n("ufoo", 2), n("ubld", 28),
        s("utub", "Spectral harpy caster shrouded in ethereal mist. Deals magic damage and casts Cyclone "
                  "and Rejuvenation.")]))
    # Vulnerable harpy egg laid by the Broodmother (auto-hatches after 15s unless destroyed)
    write("nZjc", "nchg", [
        s("unam", "Harpy Egg"), s("unsf", "(Harpies)"), s("uabi", ""), s("upgr", ""),
        s("umdl", "Doodads\\Dungeon\\Terrain\\EggSack\\EggSack1.mdl"),
        s("uico", BTN + "BTNHatchingEgg.blp"), r("usca", 0.9), r("ussc", 1.0),
        {"Id": "ucol", "Type": 2, "Value": 16}, n("uhpm", 300), n("udef", 10), s("udty", "large"),
        {"Id": "uhpr", "Type": 2, "Value": 0.0}, n("umpm", 15), n("umpi", 0),
        {"Id": "umpr", "Type": 2, "Value": 0.0}, n("umvs", 0), n("uaen", 0), s("utyp", "ward"),
        n("udea", 0), n("ufoo", 2), n("ugol", 0), n("ulum", 0), n("upoi", 0),
        s("usnd", ""), s("utub", "A harpy egg laid by the Broodmother. Auto-hatches into a harpy after 15 seconds "
                                 "unless destroyed.")])
    for oid, base, title, proper, skills, model, icon, attr, _, story, scale, extra in HARPY_HEROES:
        hero(oid, base, title, proper, skills, model, icon, attr, "(Harpies)", story,
             [s("umvt", "fly"), {"Id": "umvh", "Type": 2, "Value": 240}] + extra, scale=scale)
    for oid, name in HARPY_CONDITIONS:
        write_upgrade(oid, "Roch", [
            {"Level": 1, "Id": "gnam", "Type": 3, "Value": name},
            {"Level": 1, "Id": "gnsf", "Type": 3, "Value": "(Condition)"},
            n("glvl", 1), n("gglb", 0), n("glmb", 0)])
    write("nZj4", "nhns", merged("nhns", [s("unam", "Harpy Nest"), s("unsf", "(Harpies)"),
                                          s("utra", "nZj0,nZj1,nZj2,nZj9"), s("ures", "R09X"),
                                          n("ufma", 10), s("uico", BTN + "BTNHarpyQueen.blp"),
                                          s("utub", "A nest of the Stonetalon harpies. Trains Harpy Scouts, Rogues, "
                                                    "Windwitches and Spiritweavers; researches Flight and provides "
                                                    "food.")]))
    write("nZj5", "nhns", merged("nhns", [s("unam", "Harpy Roost"), s("unsf", "(Harpies)"),
                                          s("utra", "nZj3,OZj6,OZj7,OZja,OZjb"), n("ufma", 20), r("usca", 1.35),
                                          s("uico", BTN + "BTNHarpyQueen.blp"),
                                          s("utub", "The matriarchs' roost. Trains Storm-hags and the harpy heroes, "
                                                    "revives them; provides food.")]))
    limits = [(u[0], 200 if u[0] != "nZj3" else 6, u[3], u[2]) for u in HARPY_UNITS]
    limits += [("nZj8", 12, "Support", "Harpy Scavenger"), ("nZj9", 200, "Support", "Harpy Spiritweaver"),
               ("nZjc", 200, "Support", "Harpy Egg")]
    limits += [("nZj4", 200, "Barracks", "Harpy Nest"), ("nZj5", 1, "Altar", "Harpy Roost")]
    limits += [(h[0], 1, h[8], h[3]) for h in HARPY_HEROES]
    limits += [("R09X", 200, None, "Flight"), ("RZj0", 1, None, "Quest Completed: Matriarch of the Dry Hills"),
               ("RZj1", 1, None, "Quest Completed: The Relics of Teldrassil")]
    consts = list(zip(["Scout", "Rogue", "Windwitch", "StormHag"], [u[0] for u in HARPY_UNITS]))
    consts += [("Scavenger", "nZj8"), ("Spiritweaver", "nZj9"), ("Egg", "nZjc")]
    consts += [("Nest", "nZj4"), ("Roost", "nZj5"), ("Serena", "OZj6"), ("Hatelash", "OZj7"),
               ("Rathtalon", "OZja"), ("Shelda", "OZjb"), ("QuestRathtalon", "RZj0"), ("QuestShelda", "RZj1")]
    return "Harpy", limits, consts


# ---------------------------------------------------------------- the Furbolgs (0.86.0, the Druids' fallback, ?Zu?)
FURBOLG_UNITS = [("nfrl", "Fighter"), ("nfrs", "Support"), ("nfrb", "Marksman"), ("nfrg", "Tank"),
                 ("nfra", "Tank")]


def furbolgs():
    hero("OZu0", "Otch", "Totem-Keeper of the Timbermaw", "Nafien", "ANsg,AEer,AOhw,AEtq",
         "units\\creeps\\FurbolgElder\\FurbolgElder", "BTNFurbolgElder.blp", "STR", "(Furbolg)",
         "Keeper of the Sacred Ancestral Totem. The tribes follow whoever proves worthy of holding it. Summon Bear, "
         "Entangling Roots, Healing Wave; ultimate Tranquility.", scale=1.3)
    # 0.87.0 (maintainer): the lodge is the ENTRANCE of Timbermaw Hold, the furbolgs' den (Dungeons/VoidDungeons): a
    # waygate (Awrp, like Shadowforge City); the Shrine of Ursoc inside is their HQ and altar
    write("oZu1", "oalt", [s("unam", "Totem Lodge of Ursoc"), s("unsf", "(Furbolg)"), s("utra", ""),
                           s("uabi", "Awrp"), n("ufma", 30), n("ugol", 0), n("ulum", 0), r("usca", 1.6),
                           s("umdl", "buildings\\other\\FurbolgHut2\\FurbolgHut2"),
                           s("upat", "PathTextures\\6x6SimpleSolid.tga"), s("uico", BTN + "BTNFurbolgElder.blp"),
                           s("utub", "The way down into Timbermaw Hold, the furbolgs' den. It cannot be destroyed.")])
    write("oZu2", "oalt", [s("unam", "Shrine of Ursoc"), s("unsf", "(Furbolg)"), s("utra", "OZu0"),
                           n("ufma", 30), n("ugol", 0), n("ulum", 0), r("usca", 2.2),
                           s("umdl", "Doodads\\Ashenvale\\Props\\Totem\\Totem"),
                           s("upat", "PathTextures\\4x4SimpleSolid.tga"), s("uico", BTN + "BTNFurbolgElder.blp"),
                           s("utub", "The Sacred Ancestral Totem and the Claw of Ursoc, deep in Timbermaw Hold. "
                                     "Revives the Totem-Keeper; it cannot be destroyed.")])
    limits = [("OZu0", 1, "Support", "Nafien"), ("oZu1", 1, "Specialist", "Totem Lodge of Ursoc"),
              ("oZu2", 1, "Altar", "Shrine of Ursoc")]
    limits += [(u, 200, cat, u) for u, cat in FURBOLG_UNITS]
    consts = [("Nafien", "OZu0"), ("Lodge", "oZu1"), ("Shrine", "oZu2")]
    consts += list(zip(["Furbolg", "Shaman", "Tracker", "Champion", "UrsaWarrior"], [u for u, _ in FURBOLG_UNITS]))
    return "Furbolg", limits, consts


def write_info(name, limits):
    lines = ["// <auto-generated> tools/shattered-legacies/content/minor_factions.py -- object limits of the " + name
             + ".", "// Do not edit. </auto-generated>", "using MacroTools.Shared;",
             "using static MacroTools.Shared.UnitCategory;", "",
             "namespace WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits", "{",
             "  public static class " + name + "ObjectInfo", "  {",
             "    public static IEnumerable<ObjectInfo> GetAllObjectLimits()", "    {"]
    for oid, limit, cat, label in limits:
        if cat is None:
            lines.append("      yield return new(%d, %d); // %s %s" % (fourcc(oid), limit, oid, label))
        else:
            lines.append("      yield return new(%d, %d, %s); // %s %s" % (fourcc(oid), limit, cat, oid, label))
    lines += ["    }", "  }", "}", ""]
    with open(os.path.join(SHARED, name + "ObjectInfo.cs"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


def write_consts(name, consts):
    folder = os.path.join(FACTIONS, name)
    os.makedirs(folder, exist_ok=True)
    lines = ["// <auto-generated> tools/shattered-legacies/content/minor_factions.py -- the " + name
             + " objects. Do not edit. </auto-generated>",
             "namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions." + name, "{",
             "  internal static class " + name + "Objects", "  {"]
    for const, oid in consts:
        lines.append("    internal const int %s = %d; // %s" % (const, fourcc(oid), oid))
    lines += ["  }", "}", ""]
    with open(os.path.join(folder, name + "Objects.g.cs"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


if __name__ == "__main__":
    for make in (defias, centaur, harpies, furbolgs):
        name, limits, consts = make()
        write_info(name, limits)
        write_consts(name, consts)
        print("wrote", name, len(limits), "objects")
