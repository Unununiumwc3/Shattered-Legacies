"""0.83.0 (N18/N27, N36, N37, N38): Satyrnaar & satyrs, Zuldazar/Kezan recall capitals, Grizzlemaw stump & snow
furbolgs, and Ahn'Qiraj's 90s Sundered Tunnels dig research.

Usage (repo root):  python3 tools/shattered-legacies/content/content_0830.py

Writes:
  N18/N27: oZs0 (Satyrnaar), nZs0..nZs4 (satyrs), edits nZq0 (Xavius demi-hero)
  N36:     oZs1 (Atal'Dazar, Temple of the Loa), oZs2 (Kaja'mite Works), AZs7/BZs2, AZs8/BZs3
  N37:     oZs3 (Grizzlemaw stump), nZs5 (Grizzlemaw Snow Furbolg), AZs9/AZsa (Ursoc's Den crafts)
  N38:     RZo2 (Dig the Sundered Tunnels, 90s), RZo3 (condition); appends RZo2 to u020, u021, u022, n05A
  C#:      src/WarcraftLegacies.Source/ShatteredLegacies/Events/Objects0830.g.cs
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, real, merged, load, write, MAP, BTN, fourcc  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Events", "Objects0830.g.cs")


def lvl(fid, value, typ=None, pointer=1):
    m = {"Level": 1, "Pointer": pointer, "Id": fid}
    if typ is not None:
        m["Type"] = typ
    m["Value"] = value
    return m


def edit_unit(uid, mods, preserve_bom=False):
    path = os.path.join(MAP, "UnitData", uid + ".json")
    had_bom = preserve_bom and open(path, "rb").read(3) == b"\xef\xbb\xbf"
    d = load("unit", uid)
    out_data = {"OldId": d["OldId"], "Unk": d.get("Unk", [0]), "Modifications": merged(d["Modifications"], mods)}
    if "NewId" in d:
        out_data["NewId"] = d["NewId"]
    enc = "utf-8-sig" if had_bom else "utf-8"
    with open(path, "w", encoding=enc, newline="\n") as f:
        f.write(json.dumps(out_data, indent=2, ensure_ascii=False))


def append_research(uid, rid):
    path = os.path.join(MAP, "UnitData", uid + ".json")
    had_bom = open(path, "rb").read(3) == b"\xef\xbb\xbf"
    d = load("unit", uid)
    mods = list(d["Modifications"])
    cur = next((m["Value"] for m in mods if m["Id"] == "ures"), "")
    parts = [p for p in str(cur).split(",") if p]
    if rid not in parts:
        parts.append(rid)
    mods = [m for m in mods if m["Id"] != "ures"] + [s("ures", ",".join(parts))]
    out_data = {"OldId": d["OldId"], "Unk": d.get("Unk", [0]), "Modifications": mods}
    if "NewId" in d:
        out_data["NewId"] = d["NewId"]
    enc = "utf-8-sig" if had_bom else "utf-8"
    with open(path, "w", encoding=enc, newline="\n") as f:
        f.write(json.dumps(out_data, indent=2, ensure_ascii=False))


def main():
    # ------------------------------------------------------------------ N18 / N27: Satyrnaar & Satyrs
    write("unit", "nZs0", "nsty", [
        s("unam", "Satyr Trickster"), s("unsf", "(Satyrnaar)"),
        n("uhpm", 420), n("ua1b", 20), n("udef", 2), n("umvs", 300),
        n("ufoo", 1), n("ugol", 16), n("ulum", 0), n("ubld", 8),
        s("uabi", "ACpu"), s("ureq", ""),
        n("ubpx", 0), n("ubpy", 0), s("uhot", "Q"),
        s("utip", "Train Satyr Trickster"),
        s("utub", "Nimble satyr skirmisher that can Purge enemies.|n|n|cffffcc00Attacks land units.|r"),
    ])
    write("unit", "nZs1", "nsts", [
        s("unam", "Satyr Shadowdancer"), s("unsf", "(Satyrnaar)"),
        n("uhpm", 520), n("ua1b", 28), n("udef", 3), n("umvs", 310),
        n("ufoo", 2), n("ugol", 24), n("ulum", 0), n("ubld", 10),
        s("uabi", "ACcs,Ashm"), s("ureq", ""),
        n("ubpx", 1), n("ubpy", 0), s("uhot", "W"),
        s("utip", "Train Satyr Shadowdancer"),
        s("utub", "Cunning satyr assassin armed with Curse and Shadow Meld.|n|n|cffffcc00Attacks land units.|r"),
    ])
    write("unit", "nZs2", "nstl", [
        s("unam", "Satyr Soulstealer"), s("unsf", "(Satyrnaar)"),
        n("uhpm", 620), n("ua1b", 32), n("udef", 4), n("umvs", 300),
        n("ufoo", 2), n("ugol", 32), n("ulum", 0), n("ubld", 12),
        s("uabi", "ACm2,ACrn"), s("ureq", ""),
        n("ubpx", 2), n("ubpy", 0), s("uhot", "E"),
        s("utip", "Train Satyr Soulstealer"),
        s("utub", "Vicious satyr adept at draining mana and raising the dead.|n|n|cffffcc00Attacks land units.|r"),
    ])
    write("unit", "nZs3", "nsth", [
        s("unam", "Satyr Hellcaller"), s("unsf", "(Satyrnaar)"),
        n("uhpm", 820), n("ua1b", 40), n("udef", 5), n("umvs", 290),
        n("ufoo", 3), n("ugol", 46), n("ulum", 0), n("ubld", 16),
        s("uabi", "ACua,ACbf"), s("ureq", ""),
        n("ubpx", 0), n("ubpy", 1), s("uhot", "A"),
        s("utip", "Train Satyr Hellcaller"),
        s("utub", "Towering satyr warlord radiating Unholy Aura and summoning fel flames.|n|n|cffffcc00Attacks land units.|r"),
    ])
    write("unit", "nZs4", "nsth", [
        s("unam", "Satyr Shadowmancer"), s("unsf", "(Satyrnaar Elite)"),
        s("umdl", "war3mapImported\\SatyrShadowmancer_V3_5.mdl"),
        s("uico", BTN + "BTNSatyrTrickster.blp"),
        real("usca", 1.15),
        n("uhpm", 780), n("umpm", 450), n("umpi", 300), r("umpr", 2.0),
        n("ua1b", 44), n("ua1r", 550), s("ua1w", "missile"),
        s("ua1m", "Abilities\\Weapons\\NecromancerMissile\\NecromancerMissile.mdl"),
        s("ua1g", "air,debris,ground,item,structure,ward"),
        n("udef", 4), n("umvs", 285),
        n("ufoo", 3), n("ugol", 54), n("ulum", 0), n("ubld", 18),
        s("uabi", "ACca,ACdc"), s("ureq", ""),
        n("ubpx", 1), n("ubpy", 1), s("uhot", "S"),
        s("utip", "Train Satyr Shadowmancer"),
        s("utub", "Elite Nightmare sorcerer hurling shadow bolts, Carrion Swarm, and Death Coil.|n|n|cffffcc00Attacks land and air units.|r"),
    ])

    # Xavius (nZq0 from content_088.py): revivable demi-hero (like Kazzak) trained at Satyrnaar
    edit_unit("nZq0", [
        n("ugol", 100), n("ubld", 60), n("ufoo", 0), s("udty", "hero"),
        n("ubpx", 3), n("ubpy", 1), s("uhot", "X"), s("ureq", ""),
        s("utip", "Summon Xavius"),
        s("utub", "The first satyr and Lord of the Nightmare. A powerful demi-hero who cannot level, but can be re-summoned at Satyrnaar if slain.|n|n|cffffcc00Attacks land units.|r"),
    ])

    # oZs0: Satyrnaar (Neutral Passive & invulnerable at start; becomes destructible when claimed by Legion or Black Empire)
    # utra lists both Legion worker (u00D) and Black Empire worker (n0B5) -- each faction's own limits expose only its own worker!
    write("unit", "oZs0", "obar", [
        s("unam", "Satyrnaar"), s("unsf", "(Ashenvale)"),
        s("umdl", "war3mapImported\\ShrineRuinsV1_01.mdl"),
        s("uico", BTN + "BTNSatyrTrickster.blp"),
        real("usca", 1.25),
        s("upat", "PathTextures\\8x8SimpleSolid.tga"),
        s("uabi", "Avul"),
        s("utra", "u00D,n0B5,nZs0,nZs1,nZs2,nZs3,nZs4,nZq0"),
        s("ures", ""), s("uupt", ""), s("ureq", ""),
        n("uhpm", 3500), n("udef", 8), n("ufma", 20), n("ugol", 0), n("ulum", 0),
        s("urac", "demon"),
        s("utub", "Ancient satyr stronghold in eastern Ashenvale. Claimed by the Burning Legion (or the Black Empire if the Legion falls) to muster satyrs, workers, and Lord Xavius."),
    ])

    # ------------------------------------------------------------------ N36: Zuldazar & Kezan Recall Capitals
    # BZs2 + AZs7: Blessing of the Loa (ACua creep Unholy Aura: +10% move speed in 1000 AoE)
    write("buff", "BZs2", "BUau", [
        s("ftip", "Blessing of the Loa"),
        s("fube", "This unit is blessed by Atal'Dazar; movement speed is increased by 10%."),
        s("fart", BTN + "BTNShadowHunter.blp"),
    ])
    write("ability", "AZs7", "ACua", [
        n("aher", 0), n("alev", 1), s("areq", ""),
        r("aare", 1000.0, 1), s("abuf", "BZs2", 1),
        lvl("Uau1", 0.10, 2, 1), lvl("Uau2", 0.0, 2, 2),
        s("atar", "air,ground,friend,self,vuln,invu", 1),
        s("aart", BTN + "BTNShadowHunter.blp"), n("abpx", 0), n("abpy", 2),
        s("anam", "Blessing of the Loa"), s("ansf", "(Atal'Dazar)"),
        s("atp1", "Blessing of the Loa", 1),
        s("aub1", "Increases movement speed of nearby friendly units within 1000 range by 10%.", 1),
    ])
    write("unit", "oZs1", "hcas", [
        s("unam", "Atal'Dazar, Temple of the Loa"), s("unsf", "(Zuldazar)"),
        s("umdl", "Doodads\\Ruins\\Structures\\RuinsBuilding\\RuinsBuilding1.mdl"),
        s("uico", BTN + "BTNShadowHunter.blp"),
        real("usca", 1.6),
        s("upat", "PathTextures\\8x8SimpleSolid.tga"),
        s("uabi", "AZs7"),
        s("utra", ""), s("ures", ""), s("uupt", ""), s("ureq", ""),
        n("uhpm", 4000), n("udef", 10), n("ufma", 0), n("ugol", 0), n("ulum", 0),
        s("urac", "orc"),
        s("utub", "The golden ziggurat of Zuldazar. Conquerable capital: its holder may recall armies here and gains Blessing of the Loa (+10% movement speed nearby)."),
    ])

    # BZs3 + AZs8: Kaja'mite Rush (SCae creep Endurance Aura: +10% attack speed in 1000 AoE)
    write("buff", "BZs3", "BOae", [
        s("ftip", "Kaja'mite Rush"),
        s("fube", "This unit is energized by the Kaja'mite Works; attack speed is increased by 10%."),
        s("fart", BTN + "BTNEngineeringUpgrade.blp"),
    ])
    write("ability", "AZs8", "SCae", [
        n("aher", 0), n("alev", 1), s("areq", ""), s("arqa", ""),
        r("aare", 1000.0, 1), s("abuf", "BZs3", 1),
        lvl("Oae1", 0.0, 2, 1), lvl("Oae2", 0.10, 2, 2),
        s("atar", "air,ground,friend,self,vuln,invu", 1),
        s("aart", BTN + "BTNEngineeringUpgrade.blp"), n("abpx", 0), n("abpy", 2),
        s("anam", "Kaja'mite Rush"), s("ansf", "(Kaja'mite Works)"),
        s("atp1", "Kaja'mite Rush", 1),
        s("aub1", "Increases attack speed of nearby friendly units within 1000 range by 10%.", 1),
    ])
    write("unit", "oZs2", "hcas", [
        s("unam", "Kaja'mite Works"), s("unsf", "(Kezan)"),
        s("umdl", "Units\\Creeps\\HeroTinkerFactory\\HeroTinkerFactory.mdl"),
        s("uico", BTN + "BTNEngineeringUpgrade.blp"),
        real("usca", 1.25),
        s("upat", "PathTextures\\8x8SimpleSolid.tga"),
        s("uabi", "AZs8"),
        s("utra", ""), s("ures", ""), s("uupt", ""), s("ureq", ""),
        n("uhpm", 4000), n("udef", 10), n("ufma", 0), n("ugol", 0), n("ulum", 0),
        s("urac", "orc"),
        s("utub", "A bustling goblin kaja'mite foundry on Kezan. Conquerable capital: its holder may recall armies here and gains Kaja'mite Rush (+10% attack speed nearby)."),
    ])

    # ------------------------------------------------------------------ N37: Grizzlemaw Stump & Snow Furbolg
    write("unit", "nZs5", "nfpu", [
        s("unam", "Grizzlemaw Snow Furbolg"), s("unsf", "(Furbolg)"),
        real("usca", 1.1),
        n("uhpm", 820), n("ua1b", 36), n("ua1d", 2), n("ua1s", 6), r("ua1c", 1.45),
        n("udef", 4), n("umvs", 290),
        n("ufoo", 2), n("ugol", 32), n("ulum", 0), n("ubld", 16),
        s("uabi", "ACfa"), s("udaa", "ACfa"), s("ureq", ""),
        n("ubpx", 0), n("ubpy", 0), s("uhot", "Q"),
        s("utip", "Train Grizzlemaw Snow Furbolg"),
        s("utub", "Massive polar furbolg of the Grizzly Hills armed with Frost Armor. Strengthened by World Trees, the Totem Lodge's crafts, and the Claw of Ursoc.|n|n|cffffcc00Attacks land units.|r"),
    ])
    # oZs3: Grizzlemaw (upat = "" so QuestAndrassil at 5216, 18608 is never blocked!)
    write("unit", "oZs3", "obar", [
        s("unam", "Grizzlemaw"), s("unsf", "(Grizzly Hills)"),
        s("umdl", "war3mapImported\\Tree_HugeStump.mdl"),
        s("uico", BTN + "BTNFurbolgElder.blp"),
        real("usca", 5.0),
        s("upat", ""),
        s("uabi", "Avul"),
        s("utra", "nZs5"), s("ures", ""), s("uupt", ""), s("ureq", ""),
        n("uhpm", 4000), n("udef", 10), n("ufma", 0), n("ugol", 0), n("ulum", 0),
        s("urac", "creeps"),
        s("utub", "The hollowed stump of the fallen World Tree Vordrassil. Bring the Claw of Ursoc here to awaken the Grizzlemaw tribes and train Snow Furbolgs."),
    ])
    write("ability", "AZs9", "AId1", [
        lvl("Idef", 1), s("anam", "Ursoc's Den (Armor)"), s("ansf", "(Furbolg)"),
    ])
    write("ability", "AZsa", "ACrk", [
        s("anam", "Ursoc's Den (Frost Hardened)"), s("ansf", "(Furbolg)"),
    ])

    # ------------------------------------------------------------------ N38: Ahn'Qiraj 90s Tunnel Dig Research
    write("upgrade", "RZo3", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0),
        s("gnam", "War of the Shifting Sands completed", 1),
        s("gnsf", "(Condition)", 1),
    ])
    write("upgrade", "RZo2", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0), n("gtib", 90),
        n("gbpx", 2), n("gbpy", 1),
        s("greq", "RZo3", 1),
        s("gar1", BTN + "BTNNerubianQueen.blp", 1),
        s("gnsf", "(Ahn'Qiraj)", 1),
        s("gnam", "Dig the Sundered Tunnels", 1),
        s("gtp1", "Dig the Sundered Tunnels", 1),
        s("ghk1", "D", 1),
        s("gub1", "Orders the qiraji swarm to tunnel through the sealed west wall of Ahn'Qiraj (90 seconds), opening the ancient Nerubian Tunnels all the way to Azjol-Nerub.|n|n|cffffcc00Requires War of the Shifting Sands.|r", 1),
    ])
    for hall in ("u020", "u021", "u022", "n05A"):
        append_research(hall, "RZo2")

    # ------------------------------------------------------------------ C# Constants
    consts = [
        ("Satyrnaar", "oZs0", "N18/N27 building"),
        ("SatyrTrickster", "nZs0", "N18/N27 unit"),
        ("SatyrShadowdancer", "nZs1", "N18/N27 unit"),
        ("SatyrSoulstealer", "nZs2", "N18/N27 unit"),
        ("SatyrHellcaller", "nZs3", "N18/N27 unit"),
        ("SatyrShadowmancer", "nZs4", "N18/N27 elite unit"),
        ("AtalDazar", "oZs1", "N36 Zuldazar recall capital"),
        ("KajamiteWorks", "oZs2", "N36 Kezan recall capital"),
        ("Grizzlemaw", "oZs3", "N37 Northrend stump"),
        ("SnowFurbolg", "nZs5", "N37 polar furbolg unit"),
        ("UrsocsDenArmor", "AZs9", "N37 craft +1 armor"),
        ("UrsocsDenResist", "AZsa", "N37 craft resistant skin"),
        ("DigSunderedTunnels", "RZo2", "N38 AQ 90s research"),
        ("DigSunderedTunnelsCond", "RZo3", "N38 condition research"),
    ]
    lines = [
        "// <auto-generated> tools/shattered-legacies/content/content_0830.py (N18/N27, N36, N37, N38).",
        "// Do not edit. </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Events",
        "{",
        "  internal static class Objects0830",
        "  {",
    ]
    for name, oid, desc in consts:
        lines.append(f"    internal const int {name} = {fourcc(oid)}; // {oid} ({desc})")
    lines += ["  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))

    print("content_0830.py: wrote Satyrnaar/satyrs, Atal'Dazar/Kaja'mite Works, Grizzlemaw/Snow Furbolg, AQ Dig RZo2/RZo3 + Objects0830.g.cs")
    return 0


if __name__ == "__main__":
    sys.exit(main())
