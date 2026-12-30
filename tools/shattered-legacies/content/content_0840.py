"""0.83.0 (N21, N23, N25, N26, N29): Faction interaction objects (no N30 Avatar of Sargeras).

Usage (repo root):  python3 tools/shattered-legacies/content/content_0840.py

Writes:
  N21: RZo4 (Blood of Mannoroth +4 flat attack damage via ratx, appended to 36 Fel Horde UnitData JSONs),
       AZd0 / BZd0 (Aura of the Destroyer, ACac Command Aura +15% melee+ranged, 4000 AoE)
  N23: AZd1 / BZd1 (Banner of Alterac, SCae +15% AS, 900 AoE, appended to o02H.json),
       OZd0 (Orgrim Doomhammer, Otch hero base with mountless Thrall Oths model)
  N25: nZd0 (The Void Well, clone of n079 training nZd1), nZd1 (Ren'dorei Void Ranger, clone of nhea)
  N26: hZd0 (High Exarch Turalyon demi-hero, Hpb1 model tinted gold, appended to halt.json utra)
  N29: nZd2 (Red Dragon clone of nZm1 with ureq="", appended to h01Z.json utra),
       nZd3 (Alexstrasza chained decor unit)
  C#:  src/WarcraftLegacies.Source/ShatteredLegacies/Events/Objects0840.g.cs
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, real, merged, load, write, MAP, BTN, fourcc  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Events", "Objects0840.g.cs")

# All 29 Fel Horde combat units/heroes/summons + 7 Horde combat ships receiving Blood of Mannoroth (RZo4)
FEL_HORDE_UNITS = [
    # 13 trainable
    "nbdk", "odkt", "nchw", "nchg", "nchr", "ncpn", "owar", "o01L", "o01O", "u00V", "n058", "nina", "n086",
    # 6 heroes / demi-heroes (including Mannoroth Nman)
    "n05T", "N03D", "Nbbc", "U02D", "Nmag", "Nman",
    # 10 Demon Gate / ability summons
    "n059", "nvdl", "n05B", "o015", "n070", "n088", "o014", "n00O", "n082", "n041",
    # 7 Horde combat ships
    "h0AS", "h0AP", "h0B2", "h0AY", "h0B5", "h0BC", "h0AO",
]


def lvl(fid, value, typ=None, pointer=1):
    m = {"Level": 1, "Pointer": pointer, "Id": fid}
    if typ is not None:
        m["Type"] = typ
    m["Value"] = value
    return m


def append_csv_field(uid, field, item, default_val=""):
    """Append item to a comma-separated UnitData field, preserving BOM/encoding."""
    path = os.path.join(MAP, "UnitData", uid + ".json")
    had_bom = open(path, "rb").read(3) == b"\xef\xbb\xbf"
    d = load("unit", uid)
    mods = list(d["Modifications"])
    cur = next((m["Value"] for m in mods if m["Id"] == field), default_val)
    parts = [p for p in str(cur).split(",") if p]
    if item not in parts:
        parts.append(item)
    mods = [m for m in mods if m["Id"] != field] + [s(field, ",".join(parts))]
    out_data = {"OldId": d["OldId"], "Unk": d.get("Unk", [0]), "Modifications": mods}
    if "NewId" in d:
        out_data["NewId"] = d["NewId"]
    enc = "utf-8-sig" if had_bom else "utf-8"
    with open(path, "w", encoding=enc, newline="\n") as f:
        f.write(json.dumps(out_data, indent=2, ensure_ascii=False))


def clone_unit(src_id, new_id, override_mods, drop_fields=()):
    d = load("unit", src_id)
    base_mods = [m for m in d["Modifications"] if m["Id"] not in drop_fields]
    write("unit", new_id, d["OldId"], merged(base_mods, override_mods))


def main():
    # ------------------------------------------------------------------ N21: Blood of Mannoroth
    # RZo4: +4 flat attack damage via ratx (shows in tooltips, applies to attacks 1 & 2, survives morphs)
    write("upgrade", "RZo4", "Roch", [
        n("glvl", 1), n("gglb", 0), n("glmb", 0), n("gtib", 0),
        s("gef1", "ratx"), r("gba1", 4), n("glob", 0),
        s("gcls", ""), s("grac", "orc"),
        s("gar1", BTN + "BTNPitLord.blp", 1),
        s("gnam", "Blood of Mannoroth", 1),
        s("gnsf", "(Fel Horde)", 1),
        s("gtp1", "Blood of Mannoroth", 1),
        s("gub1", "The Fel Horde has drunk from the Fountain of Blood, permanently granting +4 attack damage to all Fel Horde forces and heroes.", 1),
    ])
    for uid in FEL_HORDE_UNITS:
        append_csv_field(uid, "upgr", "RZo4")

    # BZd0 + AZd0: Aura of the Destroyer (ACac Command Aura: +15% melee & ranged damage in 4000 AoE)
    write("buff", "BZd0", "BOac", [
        s("ftip", "Aura of the Destroyer"),
        s("fube", "This unit is empowered by Mannoroth's presence. Attack damage is increased by 15%."),
        s("fart", BTN + "BTNPitLord.blp"),
    ])
    write("ability", "AZd0", "ACac", [
        n("aher", 0), n("alev", 1), s("areq", ""),
        r("aare", 4000.0, 1), s("abuf", "BZd0", 1),
        lvl("Cac1", 0.15, 2, 1),
        {"Level": 1, "Pointer": 2, "Id": "Cac2", "Value": 1},
        {"Level": 1, "Pointer": 3, "Id": "Cac3", "Value": 1},
        s("atar", "air,ground,friend,self,vuln,invu", 1),
        s("aart", BTN + "BTNPitLord.blp"), n("abpx", 1), n("abpy", 1),
        s("anam", "Aura of the Destroyer"), s("ansf", "(Mannoroth)"),
        s("atp1", "Aura of the Destroyer", 1),
        s("aub1", "Mannoroth's terrifying aura inspires all friendly melee and ranged units within 4000 range, increasing attack damage by 15%.", 1),
    ])

    # ------------------------------------------------------------------ N23: Alterac Blackrock Encampment
    # BZd1 + AZd1: Banner of Alterac (SCae Endurance Aura Creep: +15% AS in 900 AoE on o02H)
    write("buff", "BZd1", "BOae", [
        s("ftip", "Banner of Alterac"),
        s("fube", "This unit rallies beneath the Blackrock Encampment. Attack speed is increased by 15%."),
        s("fart", BTN + "BTNTheDoomhammer.blp"),
    ])
    write("ability", "AZd1", "SCae", [
        n("aher", 0), n("alev", 1), s("areq", ""), s("arqa", ""),
        r("aare", 900.0, 1), s("abuf", "BZd1", 1),
        lvl("Oae1", 0.0, 2, 1), lvl("Oae2", 0.15, 2, 2),
        s("atar", "air,ground,friend,self,vuln,invu", 1),
        s("aart", BTN + "BTNTheDoomhammer.blp"), n("abpx", 0), n("abpy", 2),
        s("anam", "Banner of Alterac"), s("ansf", "(Blackrock Encampment)"),
        s("atp1", "Banner of Alterac", 1),
        s("aub1", "Increases attack speed of nearby friendly units within 900 range by 15%.", 1),
    ])
    append_csv_field("o02H", "uabi", "AZd1", default_val="A0BV")

    # OZd0: Orgrim Doomhammer (hero, Otch Strength base, stock mountless Thrall Oths model)
    write("unit", "OZd0", "Otch", [
        s("unam", "Warchief of the Old Horde"),
        s("upro", "Orgrim Doomhammer"), n("upru", 1),
        s("unsf", "(Orcish Horde)"),
        s("umdl", "units\\orc\\ThrallMountless\\ThrallMountless"),
        s("uico", BTN + "BTNTheDoomhammer.blp"),
        s("ussi", BTN + "BTNTheDoomhammer.blp"),
        real("usca", 1.15),
        s("upra", "STR"),
        n("ustr", 28), r("ustp", 3.4), n("uagi", 16), r("uagp", 1.6), n("uint", 18), r("uinp", 1.8),
        n("uhpm", 700), n("udef", 4), n("ua1b", 28), n("umvs", 280),
        n("ufoo", 0), n("ugol", 100), n("ulum", 0), n("ubld", 55),
        s("uhab", "AOsh,A0WM,AOae,AOre,Aamk"),
        s("uabi", "AInv"), s("ureq", ""), s("upgr", "Rome,Roar"),
        n("ubpx", 3), n("ubpy", 1), s("uhot", "O"),
        s("utip", "Summon Orgrim Doomhammer"),
        s("uawt", "Revive Orgrim Doomhammer"),
        s("utpr", "Revive Orgrim Doomhammer"),
        s("utub", "Legendary Warchief of the Old Horde, reclaimed at the Blackrock Encampment. Learns Shockwave, War Stomp, Endurance Aura, and Reincarnation.|n|n|cffffcc00Attacks land units.|r"),
    ])

    # ------------------------------------------------------------------ N25: Void Sunwell & Ren'dorei
    clone_unit("nhea", "nZd1", [
        s("unam", "Ren'dorei Void Ranger"), s("unsf", "(Black Empire)"),
        n("uclr", 170), n("uclg", 140), n("uclb", 255),
        n("uhpm", 580), n("ua1b", 32), n("ua1r", 550), n("udef", 3), n("umvs", 300),
        n("ufoo", 2), n("ugol", 28), n("ulum", 0), n("ubld", 12),
        s("ureq", ""), s("uabi", "A03H,Aihn"),
        n("ubpx", 0), n("ubpy", 0), s("uhot", "Q"),
        s("utip", "Train Ren'dorei Void Ranger"),
        s("utub", "High elf archer reshaped by the Void Well. Fires void-infused arrows from afar.|n|n|cffffcc00Attacks land and air units.|r"),
    ])
    clone_unit("n079", "nZd0", [
        s("unam", "The Void Well"), s("unsf", "(Black Empire)"),
        n("uclr", 170), n("uclg", 140), n("uclb", 255),
        s("utra", "nZd1"), s("ures", ""), s("uupt", ""), s("ureq", ""),
        s("utub", "The Sunwell twisted by the Black Empire into a fount of Void energy. Trains Ren'dorei Void Rangers (limit 12)."),
    ])

    # ------------------------------------------------------------------ N26: Sons of Lothar (Turalyon demi-hero)
    # 0.89.5: 4 distinct Army of the Light abilities that no other Lordaeron unit or hero has (AZh1..AZh4):
    # Radiant Rebuke (AoE Silence), Blinding Flash (AoE Miss+Slow), Lothar's Resolve (AS/MS Aura), Lightforged Blade (Cleave).
    write("ability", "AZh1", "ANsi", [
        n("aher", 0), n("alev", 1),
        s("anam", "Radiant Rebuke"), s("ansf", "(Turalyon)"),
        s("aart", BTN + "BTNSpell_Holy_SealOfWrath.blp"),
        n("abpx", 0), n("abpy", 2), s("ahky", "Q"), s("arac", "human"),
        {"Level": 1, "Pointer": 1, "Id": "Nsi1", "Value": 0},
        r("aare", 350.0, 1), r("aran", 700.0, 1), r("acdn", 18.0, 1), n("amcs", 75, 1),
        r("adur", 5.0, 1), r("ahdu", 3.0, 1),
        s("atp1", "Radiant Rebuke [|cffffcc00Q|r]", 1),
        s("aub1", "Calls down a searing decree of the Light, silencing enemy casters and heroes in a 350 area for 5 seconds (3 seconds on heroes).", 1),
    ])
    write("ability", "AZh2", "ANdh", [
        n("aher", 0), n("alev", 1),
        s("anam", "Blinding Flash"), s("ansf", "(Turalyon)"),
        s("aart", BTN + "BTNSpell_Holy_FlashHeal.blp"),
        n("abpx", 1), n("abpy", 2), s("ahky", "W"), s("arac", "human"),
        {"Level": 1, "Pointer": 2, "Id": "Nsi2", "Type": 2, "Value": 0.35},
        {"Level": 1, "Pointer": 3, "Id": "Nsi3", "Type": 2, "Value": 0.25},
        r("aare", 275.0, 1), r("aran", 650.0, 1), r("acdn", 16.0, 1), n("amcs", 65, 1),
        r("adur", 6.0, 1), r("ahdu", 3.5, 1),
        s("atp1", "Blinding Flash [|cffffcc00W|r]", 1),
        s("aub1", "Dazzles enemies in a 275 area with radiant light, causing 35% attack miss chance and 25% movement slow for 6 seconds (3.5 seconds on heroes).", 1),
    ])
    write("ability", "AZh3", "AOae", [
        n("aher", 0), n("alev", 1),
        s("anam", "Lothar's Resolve"), s("ansf", "(Turalyon)"),
        s("aart", BTN + "BTNSpell_Holy_AuraOfLight.blp"),
        n("abpx", 2), n("abpy", 2), s("arac", "human"),
        {"Level": 1, "Pointer": 1, "Id": "Oae1", "Type": 2, "Value": 0.10},
        {"Level": 1, "Pointer": 2, "Id": "Oae2", "Type": 2, "Value": 0.15},
        r("aare", 900.0, 1),
        s("atar", "air,ground,friend,self,organic", 1),
        s("atp1", "Lothar's Resolve", 1),
        s("aub1", "Inspires nearby allied units within 900 range, increasing their attack speed by 15% and movement speed by 10%.", 1),
    ])
    write("ability", "AZh4", "ANca", [
        n("aher", 0), n("alev", 1),
        s("anam", "Lightforged Blade"), s("ansf", "(Turalyon)"),
        s("aart", BTN + "BTNPaladinSword.blp"),
        n("abpx", 3), n("abpy", 2), s("arac", "human"),
        {"Level": 1, "Pointer": 1, "Id": "nca1", "Type": 2, "Value": 0.35},
        r("aare", 220.0, 1),
        s("atp1", "Lightforged Blade", 1),
        s("aub1", "Turalyon's Light-forged greatsword cleaves through nearby foes, dealing 35% splash damage in a 220 area.", 1),
    ])

    write("unit", "hZd0", "hkni", [
        s("unam", "High Exarch Turalyon"), s("upro", "Turalyon"), s("unsf", "(Lordaeron Demi-Hero)"),
        s("umdl", "war3mapImported\\LegendaryPaladin.mdl"),
        s("uico", BTN + "BTNHeroPaladin.blp"),
        real("usca", 1.15), n("uclr", 255), n("uclg", 240), n("uclb", 190),
        n("uhpm", 2400), n("umpm", 500), n("umpi", 500), r("umpr", 2.0),
        n("ua1b", 58), n("ua1d", 2), n("ua1s", 10), r("ua1c", 1.4),
        n("udef", 7), s("udty", "hero"), n("umvs", 290), n("ulev", 10),
        n("ufoo", 0), n("ugol", 100), n("ulum", 0), n("ubld", 60),
        s("uabi", "AInv,ACrk,AZh1,AZh2,AZh3,AZh4"), s("ureq", ""), s("upgr", "Rhme,Rhar"),
        n("ubpx", 0), n("ubpy", 1), s("uhot", "T"),
        s("utip", "Revive High Exarch Turalyon"),
        s("utub", "Supreme Commander of the Sons of Lothar, returned from Hellfire Peninsula. Light-forged demi-hero with Radiant Rebuke (AoE Silence), Blinding Flash (AoE Miss & Slow), Lothar's Resolve (Attack/Move Speed Aura), Lightforged Blade (Cleave), and Resistant Skin.|n|n|cffffcc00Attacks land units.|r"),
    ])
    append_csv_field("halt", "utra", "hZd0", default_val="Hlgr,H01J,Huth,Hart")

    # ------------------------------------------------------------------ N29: Grim Batol Red Dragons + Alexstrasza decor
    clone_unit("nZm1", "nZd2", [
        s("unam", "Red Dragon"), s("unsf", "(Grim Batol)"),
        s("ureq", ""),
        n("ufoo", 4), n("ugol", 75), n("ulum", 0), n("ubld", 30),
        n("ubpx", 1), n("ubpy", 0), s("uhot", "D"),
        s("utip", "Train Red Dragon"),
        s("utub", "Mighty dragon of the Red Dragonflight bound beneath Grim Batol. Limit 4 for whoever holds Grim Batol.|n|n|cffffcc00Attacks land and air units.|r"),
    ])
    append_csv_field("h01Z", "utra", "nZd2", default_val="oZwf")

    write("unit", "nZd3", "nrdr", [
        s("unam", "Alexstrasza the Life-Binder"), s("unsf", "(Grim Batol)"),
        real("usca", 1.85),
        s("uabi", "Avul"),
        n("umvs", 0), n("uaen", 0), n("ufoo", 0), n("ugol", 0), n("ulum", 0),
        s("utub", "The Dragonqueen, bound in chains above the halls of Grim Batol."),
    ])

    # ------------------------------------------------------------------ C# Constants
    consts = [
        ("BloodOfMannoroth", "RZo4", "N21 +4 flat damage upgrade"),
        ("AuraOfTheDestroyer", "AZd0", "N21 Mannoroth 4000 AoE Command Aura"),
        ("BannerOfAlterac", "AZd1", "N23 Blackrock Encampment +15% AS aura"),
        ("OrgrimDoomhammer", "OZd0", "N23 Orcish Horde hero"),
        ("VoidWell", "nZd0", "N25 Black Empire corrupted Sunwell"),
        ("Rendorei", "nZd1", "N25 Void Ranger unit"),
        ("Turalyon", "hZd0", "N26 Lordaeron demi-hero"),
        ("GrimBatolRedDragon", "nZd2", "N29 Grim Batol Red Dragon"),
        ("AlexstraszaDecor", "nZd3", "N29 Grim Batol chained decor"),
    ]
    lines = [
        "// <auto-generated> tools/shattered-legacies/content/content_0840.py (N21, N23, N25, N26, N29).",
        "// Do not edit. </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Events",
        "{",
        "  internal static class Objects0840",
        "  {",
    ]
    for name, oid, desc in consts:
        lines.append(f"    internal const int {name} = {fourcc(oid)}; // {oid} ({desc})")
    lines += ["  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))

    print("content_0840.py: wrote RZo4 (+36 Fel Horde units), AZd0/BZd0, AZd1/BZd1 (+o02H), OZd0, nZd0/nZd1, hZd0 (+halt), nZd2/nZd3 (+h01Z), Objects0840.g.cs")
    return 0


if __name__ == "__main__":
    sys.exit(main())
