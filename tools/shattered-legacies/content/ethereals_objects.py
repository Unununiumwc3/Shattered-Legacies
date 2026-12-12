"""0.83.0 (N13): The Ethereals' hand-made objects, unit limits, and generated constants.

Usage (repo root):  python3 tools/shattered-legacies/content/ethereals_objects.py

Writes:
  mapdata/WarcraftLegacies/UnitData/{oZc0,nZc0..nZc7}.json + fixes nZe0, HZe0, UZe5
  mapdata/WarcraftLegacies/AbilityData/{AZc0..AZc5}.json
  mapdata/WarcraftLegacies/ItemData/IZc0.json
  src/WarcraftLegacies.Source/ShatteredLegacies/Timelines/Factions/Ethereals/EtherealObjects.g.cs
  src/WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/EtherealObjectInfo.cs
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, real, merged, load, write, MAP, BTN, fourcc  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC = os.path.join(ROOT, "src")
OBJ_CS = os.path.join(SRC, "WarcraftLegacies.Source", "ShatteredLegacies", "Timelines", "Factions", "Ethereals",
                      "EtherealObjects.g.cs")
INFO_CS = os.path.join(SRC, "WarcraftLegacies.Shared", "ShatteredLegacies", "FactionObjectLimits",
                       "EtherealObjectInfo.cs")


def lvl(fid, value, typ=None, pointer=1):
    m = {"Level": 1, "Pointer": pointer, "Id": fid}
    if typ is not None:
        m["Type"] = typ
    m["Value"] = value
    return m


def edit_unit(uid, mods):
    d = load("unit", uid)
    write("unit", uid, d["OldId"], merged(d["Modifications"], mods))


def main():
    # ------------------------------------------------------------------ Abilities
    # AZc0: Phase Shift (Shocktrooper)
    write("ability", "AZc0", "Apsh", [
        r("acdn", 7.0, 1), r("adur", 1.75, 1), r("ahdu", 1.75, 1), n("amcs", 0, 1),
        s("anam", "Phase Shift"), s("ansf", "(Ethereals)"), s("ahky", "Q"), s("auhk", "Q"),
        n("abpx", 0), n("abpy", 2),
        s("aart", BTN + "BTNPhaseShiftOn.blp"),
        s("atp1", "Phase Shift", 1),
        s("aub1", "Shifts briefly into the Twisting Nether whenever struck, avoiding incoming attacks for 1.75 seconds.", 1),
    ])

    # AZc1: Nether Walk (Nexus Stalker, unit-base ANwk with areq cleared)
    write("ability", "AZc1", "ANwk", [
        n("aher", 0), n("alev", 1), s("areq", ""),
        r("acdn", 30.0, 1), n("amcs", 50, 1), r("adur", 10.0, 1), r("ahdu", 10.0, 1),
        lvl("Owk1", 0.30, 2, 1), lvl("Owk2", 0.25, 2, 2), lvl("Owk3", 45.0, 2, 3),
        s("anam", "Nether Walk"), s("ansf", "(Ethereals)"), s("ahky", "W"),
        n("abpx", 0), n("abpy", 2),
        s("aart", BTN + "BTNWindWalkOn.blp"),
        s("atp1", "Nether Walk", 1),
        s("aub1", "Steps into the void for 10 seconds, becoming invisible and moving 25% faster. Breaking stealth deals 45 bonus damage.", 1),
    ])

    # AZc2: Soul Ledger (dummy passive icon on Ethereal Soul-Trader; bounty paid by EtherealSoulTrader.cs)
    write("ability", "AZc2", "ACvp", [
        r("aare", 0.0, 1), s("abuf", "", 1), lvl("Uav1", 0.0, 2, 1), s("atar", "self", 1),
        s("atat", ""), s("ata0", ""),
        s("aart", BTN + "BTNTransmute.blp"), n("abpx", 0), n("abpy", 2),
        s("anam", "Soul Ledger"), s("ansf", "(Ethereals)"),
        s("atp1", "Soul Ledger", 1),
        s("aub1", "Harvests lingering essence from fallen foes within 700 range: pays 10 gold per enemy unit and 50 gold per enemy hero (+20% after The Consortium's Ledger).", 1),
    ])

    # AZc3: Summon Mana Wraith (Arcane Annihilator, unit-base ACsf with areq cleared)
    write("ability", "AZc3", "ACsf", [
        n("achd", 0), s("areq", ""),
        r("acdn", 35.0, 1), n("amcs", 100, 1), r("adur", 45.0, 1), r("ahdu", 45.0, 1),
        s("Osf1", "nZc4", 1), lvl("Osf2", 1, None, 2),
        s("aart", BTN + "BTNEtherealFormOn.blp"), n("abpx", 0), n("abpy", 2), s("ahky", "Q"),
        s("anam", "Summon Mana Wraith"), s("ansf", "(Ethereals)"),
        s("atp1", "Summon Mana Wraith", 1),
        s("aub1", "Tears open a miniature rift to summon a Mana Wraith for 45 seconds. Attacks land and air units.", 1),
    ])

    # AZc4 / AZc5: Item bonuses for Heart of Dimensius (IZc0)
    write("ability", "AZc4", "AIx5", [
        lvl("Iagi", 10, None, 1), lvl("Iint", 10, None, 2), lvl("Istr", 10, None, 3),
        s("anam", "Heart of Dimensius (Stats)"), s("ansf", "(Ethereals)"),
    ])
    write("ability", "AZc5", "AId1", [
        lvl("Idef", 4, None, 1),
        s("anam", "Heart of Dimensius (Armor)"), s("ansf", "(Ethereals)"),
    ])

    # ------------------------------------------------------------------ Item
    write("item", "IZc0", "ckng", [
        s("unam", "Heart of Dimensius"),
        s("utip", "Heart of Dimensius"),
        s("utub", "A pulsing void core ripped from Dimensius the All-Devouring. Grants +10 to all attributes and +4 armor to the bearer."),
        s("ides", "Grants +10 to all attributes and +4 armor."),
        s("iico", BTN + "BTNEtherealFormOn.blp"),
        s("iabi", "AZc4,AZc5"),
        n("iusa", 0), n("igol", 0), n("ilum", 0), n("idrp", 1), n("isel", 0), n("ipaw", 0),
    ])

    # ------------------------------------------------------------------ Fix existing Ethereal units
    # nZe0: clear Peasant ubui so it does not pollute SlBuildData.g.cs
    edit_unit("nZe0", [s("ubui", "")])
    # HZe0: Nexus-Prince Haramad (clear Twilight ureq RZw9 + Ignacious tooltips)
    edit_unit("HZe0", [
        s("ureq", ""), n("ufoo", 0),
        s("utip", "Summon Nexus-Prince Haramad"),
        s("uawt", "Revive Nexus-Prince Haramad"),
        s("utpr", "Revive Nexus-Prince Haramad"),
        s("utub", "Cunning Ethereal prince of the Consortium. Learns Blast of Fire, Ritual of Fire, Diligence Aura, and Burning Vengeance.|n|n|cffffcc00Attacks land units.|r"),
    ])
    # UZe5: Protectorate Commander Ameer (clear Twilight ureq RZwa + Feludius tooltips)
    edit_unit("UZe5", [
        s("ureq", ""), n("ufoo", 0),
        s("utip", "Summon Commander Ameer"),
        s("uawt", "Revive Commander Ameer"),
        s("utpr", "Revive Commander Ameer"),
        s("utub", "Arcane commander of the Ethereal Protectorate. Learns Blizzard, Frost Bite, Chilling Aura, and Living Tornado.|n|n|cffffcc00Attacks land and air units.|r"),
    ])

    # ------------------------------------------------------------------ Units & Buildings
    # oZc0: Aeris Nexus (invulnerable HQ + Altar + Barracks)
    write("unit", "oZc0", "hcas", [
        s("unam", "Aeris Nexus"), s("unsf", "(Ethereals)"),
        s("umdl", "war3mapImported\\DraeneiArcaneSanctum.mdl"),
        s("uico", BTN + "BTNDraeneiArcaneSanctum.blp"),
        real("usca", 1.15), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        s("upat", "PathTextures\\8x8SimpleSolid.tga"),
        s("uabi", "Avul,Arev"),
        s("utra", "nZc0,nZc1,nZc2,nZc3"),
        s("ures", ""), s("uupt", ""), s("ureq", ""),
        n("uhpm", 3000), n("udef", 10), n("ufma", 100), n("ugol", 0), n("ulum", 0),
        s("urac", "other"),
        s("utub", "The Ethereals' dimensional hub at Aeris Landing. Trains the Consortium's Netherstorm forces, revives fallen heroes, and provides 100 food. Cannot be destroyed."),
    ])

    # nZc0: Ethereum Shocktrooper (melee bruiser with Phase Shift, 2 food, limit 24)
    write("unit", "nZc0", "hfoo", [
        s("unam", "Ethereum Shocktrooper"), s("unsf", "(Ethereals)"),
        s("umdl", "war3mapImported\\DreadRevenant.mdl"),
        s("uico", BTN + "BTNFireMetalRevenant.blp"),
        real("usca", 0.90), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        n("uhpm", 580), n("ua1b", 26), n("ua1d", 2), n("ua1s", 5), r("ua1c", 1.45),
        n("udef", 4), s("udty", "medium"), n("umvs", 290),
        n("ufoo", 2), n("ugol", 24), n("ulum", 0), n("ubld", 10),
        s("uabi", "AZc0"), s("udaa", "AZc0"), s("ureq", ""),
        n("ubpx", 0), n("ubpy", 0), s("uhot", "Q"),
        s("utip", "Train Ethereum Shocktrooper"),
        s("utub", "Heavy melee vanguard wrapped in arcane bandages. Uses Phase Shift to evade incoming strikes.|n|n|cffffcc00Attacks land units.|r"),
    ])

    # nZc1: Nexus Stalker (stealth hunter with Nether Walk, 2 food, limit 12)
    write("unit", "nZc1", "espv", [
        s("unam", "Nexus Stalker"), s("unsf", "(Ethereals)"),
        s("uico", BTN + "BTNSpiritOfVengeance.blp"),
        real("usca", 0.95), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        n("uhpm", 460), n("umpm", 200), n("umpi", 120), r("umpr", 1.5),
        n("ua1b", 32), n("ua1d", 2), n("ua1s", 6), r("ua1c", 1.35), n("ua1r", 450),
        s("ua1g", "air,debris,ground,item,structure,ward"),
        n("udef", 2), s("udty", "small"), n("umvs", 310),
        n("ufoo", 2), n("ugol", 30), n("ulum", 0), n("ubld", 12),
        s("uabi", "AZc1"), s("ureq", ""),
        n("ubpx", 1), n("ubpy", 0), s("uhot", "W"),
        s("utip", "Train Nexus Stalker"),
        s("utub", "Ranged void assassin able to slip into Nether Walk and ambush key targets.|n|n|cffffcc00Attacks land and air units.|r"),
    ])

    # nZc2: Ethereal Soul-Trader (ranged support with Soul Ledger bounty passive, 2 food, limit 8)
    write("unit", "nZc2", "ospw", [
        s("unam", "Ethereal Soul-Trader"), s("unsf", "(Ethereals)"),
        s("uico", BTN + "BTNSpiritWalker.blp"),
        real("usca", 0.95), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        n("uhpm", 500), n("umpm", 300), n("umpi", 150), r("umpr", 1.5),
        n("ua1b", 18), n("ua1d", 2), n("ua1s", 4), r("ua1c", 1.75), n("ua1r", 500),
        s("ua1g", "air,debris,ground,item,structure,ward"),
        n("udef", 1), s("udty", "small"), n("umvs", 280),
        n("ufoo", 2), n("ugol", 35), n("ulum", 0), n("ubld", 14),
        s("uabi", "AZc2,Adch"), s("ureq", ""),
        n("ubpx", 2), n("ubpy", 0), s("uhot", "E"),
        s("utip", "Train Ethereal Soul-Trader"),
        s("utub", "Consortium broker who harvests gold from nearby enemy deaths (Soul Ledger) and dispels enemy magic.|n|n|cffffcc00Attacks land and air units.|r"),
    ])

    # nZc3: Arcane Annihilator (heavy siege construct, summons Mana Wraiths, 4 food, limit 6 -> 8)
    write("unit", "nZc3", "hrif", [
        s("unam", "Arcane Annihilator"), s("unsf", "(Ethereals)"),
        s("umdl", "war3mapImported\\Bloodelf_Arcane_Annihilator_V2.mdl"),
        s("uico", BTN + "BTNBloodelf_Arcane_Annihilator.blp"),
        real("usca", 1.05), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        n("uhpm", 1050), n("umpm", 300), n("umpi", 200), r("umpr", 1.5),
        n("ua1b", 48), n("ua1d", 2), n("ua1s", 8), r("ua1c", 2.0), n("ua1r", 650),
        s("ua1t", "siege"), s("ua1g", "debris,ground,item,structure,ward"),
        s("ua1m", "Abilities\\Weapons\\FaerieDragonMissile\\FaerieDragonMissile.mdl"),
        n("udef", 6), s("udty", "large"), n("umvs", 250),
        n("ufoo", 4), n("ugol", 65), n("ulum", 0), n("ubld", 20),
        s("uabi", "AZc3"), s("ureq", ""),
        n("ubpx", 3), n("ubpy", 0), s("uhot", "R"),
        s("utip", "Train Arcane Annihilator"),
        s("utub", "Towering arcane construct with siege blasts and the power to summon Mana Wraiths from the void.|n|n|cffffcc00Attacks land units and structures.|r"),
    ])

    # nZc4: Mana Wraith (summoned by Arcane Annihilator, 0 food)
    write("unit", "nZc4", "nvdl", [
        s("unam", "Mana Wraith"), s("unsf", "(Ethereals Summon)"),
        real("usca", 0.90), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        n("uhpm", 420), n("ua1b", 22), n("ua1d", 2), n("ua1s", 5), r("ua1c", 1.5), n("ua1r", 450),
        s("ua1g", "air,debris,ground,item,structure,ward"),
        n("udef", 2), n("umvs", 290), n("ufoo", 0), n("ugol", 0), n("ulum", 0),
        s("uabi", ""), s("ureq", ""),
        s("utub", "Summoned void apparition bound to the Arcane Annihilator."),
    ])

    # nZc5: Netherstorm Stasis Chamber (quest target building, 3 placed in Netherstorm)
    write("unit", "nZc5", "hhou", [
        s("unam", "Stasis Chamber"), s("unsf", "(Ethereals Quest)"),
        s("umdl", "war3mapImported\\BlackEmpireSiphoningCrystal.mdl"),
        s("uico", BTN + "BTNBlackEmpireSiphoningCrystal.blp"),
        real("usca", 1.1), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        s("upat", "PathTextures\\4x4SimpleSolid.tga"),
        s("uabi", "Avul"),
        n("uhpm", 1500), n("udef", 5), n("ufma", 0), n("ugol", 0), n("ulum", 0),
        s("urac", "creeps"),
        s("utub", "An ancient Ethereum stasis vault in Netherstorm. Bring an Ethereal hero close to breach it and free the specimen within."),
    ])

    # nZc6: Dimensius the All-Devouring (Neutral Hostile Void Lord boss at 1900, -21200)
    write("unit", "nZc6", "nvde", [
        s("unam", "Dimensius the All-Devouring"), s("unsf", "(Ethereals Boss)"),
        s("umdl", "war3mapImported\\VoidWalkerSol.mdl"),
        s("uico", BTN + "BTNEtherealFormOn.blp"),
        real("usca", 2.0), n("uclr", 140), n("uclg", 80), n("uclb", 255),
        n("uhpm", 12000), n("umpm", 1000), n("umpi", 1000), r("umpr", 4.0),
        n("ua1b", 95), n("ua1d", 2), n("ua1s", 12), r("ua1c", 1.7), n("ua1r", 500),
        s("ua1t", "chaos"), s("ua1g", "air,debris,ground,item,structure,ward"),
        n("udef", 10), s("udty", "hero"), n("umvs", 240), n("ulev", 10),
        n("ufoo", 0), n("ugol", 0), n("ulum", 0), n("ubba", 0),
        s("uabi", "ACrk,ACcl,ACfr"),
        s("utub", "The Void Lord who consumed K'aresh. Slay him to claim the Heart of Dimensius and avenge the Ethereal homeworld."),
    ])

    # nZc7: Obsidian Sphinx (elite specimen freed from Stasis Chamber 3)
    write("unit", "nZc7", "nvdg", [
        s("unam", "Obsidian Sphinx"), s("unsf", "(Ethereals Stasis)"),
        s("umdl", "war3mapImported\\ObsidianSphinx.mdl"),
        s("uico", BTN + "BTNDestroyer.blp"),
        real("usca", 1.2), n("uclr", 170), n("uclg", 140), n("uclb", 255),
        n("uhpm", 1600), n("ua1b", 55), n("ua1d", 2), n("ua1s", 8), r("ua1c", 1.6), n("ua1r", 450),
        s("ua1g", "air,debris,ground,item,structure,ward"),
        n("udef", 6), n("umvs", 300), s("umvt", "fly"), s("utar", "air"),
        n("ufoo", 0), n("ugol", 0), n("ulum", 0), s("uabi", "ACmi"), s("ureq", ""),
        s("utub", "A spell-immune arcane guardian freed from an Ethereum stasis chamber."),
    ])

    # ------------------------------------------------------------------ C# constants
    consts = [
        ("AerisNexus", "oZc0", "building HQ/altar/barracks"),
        ("Shocktrooper", "nZc0", "melee unit"),
        ("NexusStalker", "nZc1", "stealth ranged unit"),
        ("SoulTrader", "nZc2", "support bounty unit"),
        ("ArcaneAnnihilator", "nZc3", "siege summoner unit"),
        ("ManaWraith", "nZc4", "summoned unit"),
        ("StasisChamber", "nZc5", "quest chamber"),
        ("Dimensius", "nZc6", "Void Lord boss"),
        ("ObsidianSphinx", "nZc7", "stasis elite reward"),
        ("CrystalTrader", "nZe0", "caravan unit"),
        ("Haramad", "HZe0", "hero"),
        ("Ameer", "UZe5", "hero"),
        ("ShardGolem", "nZe2", "stasis elite reward"),
        ("NetherDrake", "nZe4", "stasis elite reward"),
        ("HeartOfDimensius", "IZc0", "item"),
    ]
    lines = [
        "// <auto-generated> tools/shattered-legacies/content/ethereals_objects.py (N13).",
        "// Do not edit. </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals",
        "{",
        "  internal static class EtherealObjects",
        "  {",
    ]
    for name, oid, desc in consts:
        lines.append(f"    internal const int {name} = {fourcc(oid)}; // {oid} ({desc})")
    lines += ["  }", "}", ""]
    with open(OBJ_CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))

    # ------------------------------------------------------------------ EtherealObjectInfo.cs
    info_lines = [
        "// <auto-generated> tools/shattered-legacies/content/ethereals_objects.py (N13).",
        "// Do not edit. </auto-generated>",
        "using MacroTools.Shared;",
        "using static MacroTools.Shared.UnitCategory;",
        "",
        "namespace WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits",
        "{",
        "  public static class EtherealObjectInfo",
        "  {",
        "    public static IEnumerable<ObjectInfo> GetAllObjectLimits()",
        "    {",
        f"      yield return new({fourcc('oZc0')}, 1); // oZc0 Aeris Nexus",
        f"      yield return new({fourcc('nZc0')}, 24, Fighter); // nZc0 Ethereum Shocktrooper",
        f"      yield return new({fourcc('nZc1')}, 12, Marksman); // nZc1 Nexus Stalker",
        f"      yield return new({fourcc('nZc2')}, 8, Support); // nZc2 Ethereal Soul-Trader",
        f"      yield return new({fourcc('nZc3')}, 6, Siege); // nZc3 Arcane Annihilator",
        f"      yield return new({fourcc('HZe0')}, 1); // HZe0 Nexus-Prince Haramad",
        f"      yield return new({fourcc('UZe5')}, 1); // UZe5 Protectorate Commander Ameer",
        "    }",
        "  }",
        "}",
        "",
    ]
    with open(INFO_CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(info_lines))

    print("ethereals_objects.py: wrote oZc0, nZc0..nZc7, AZc0..AZc5, IZc0, fixed nZe0/HZe0/UZe5, wrote .g.cs & ObjectInfo")
    return 0


if __name__ == "__main__":
    sys.exit(main())
