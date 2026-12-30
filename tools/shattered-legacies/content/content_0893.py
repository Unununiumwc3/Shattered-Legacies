"""0.89.2 follow-up objects:
- Spider Throne of Azjol-Nerub (nZx0): Crypt Lord (Scourge Elite), Nerubian Vizier (Shadow Bolt Volley),
  Nerubian Seer (Abolish Magic), Nerubian Warrior — calibrated to WL costs/stats without touching Neutral Hostile creeps.
- Falric & Marwyn: Living Captains / Royal Commanders (with Direfury's LordaeronMarwyn.mdx) and
  Lich King's Risen Lords of Reflection (with Direfury's EvilMarwyn.mdx) + Frozen Throne 100-mana summon.
- N89 Recall abilities on Archimonde (Uwar) and Legion Stronghold (u00G).
- Minimal WL object fixes: Baron Rivendare (U00A) speed 270 -> 290; A0T5 "Argus Incursion" -> "Argus";
  A056 "Call Royal Guard" -> "Call the Captains" (ANcl, 4 levels); Chained Magtheridon pillars moved to Hellfire Citadel.

Usage (repo root):  python3 tools/shattered-legacies/content/content_0893.py
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(ROOT, "tools", "shattered-legacies", "terrain"))

from content_088 import s, n, r, real, merged, mods_of, load, write, MAP, BTN, SEQ, KIND_DIR, fourcc  # noqa: E402
from terrain_081 import Terrain  # noqa: E402

CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Events", "Objects0893.g.cs")
IDS = os.path.join(HERE, "content_0893_ids.json")

MAG_OLD_SPOT = (5236.0, -30152.0)
MAG_NEW_SPOT = (240.0, -26152.0)
MAG_OFFSET = 200.0


def dumps_war3net(obj):
    out = json.dumps(obj, indent=2, ensure_ascii=False)
    for ch, esc in (("<", "\\u003C"), (">", "\\u003E"), ("&", "\\u0026"), ("'", "\\u0027"), ("+", "\\u002B")):
        out = out.replace(ch, esc)
    return out


def write_wl(kind, oid, data):
    """Write an existing WL file preserving plain UTF-8 (no BOM) and War3Net escapes."""
    path = os.path.join(MAP, KIND_DIR[kind], oid + ".json")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(dumps_war3net(data))


class Ids:
    def __init__(self):
        self.ids = json.load(open(IDS, encoding="utf-8")) if os.path.exists(IDS) else {}
        self.used = []

    def get(self, name, first, kind):
        if name not in self.ids:
            taken = {f[:4].lower() for d in KIND_DIR.values() for f in os.listdir(os.path.join(MAP, d))}
            taken |= {v.lower() for v in self.ids.values()}
            chosen = None
            for third in "abcdefghjkmnpqrstuvwxyz0123456789":
                for fourth in SEQ:
                    cand = first + "Z" + third + fourth
                    if cand.lower() not in taken:
                        chosen = cand
                        break
                if chosen:
                    break
            assert chosen is not None, f"No free ID for {name}"
            self.ids[name] = chosen
        self.used.append((name, self.ids[name], kind))
        return self.ids[name]

    def save(self):
        with open(IDS, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(self.ids, indent=2, sort_keys=True) + "\n")


def set_mod(mods, new_mod):
    key = (new_mod["Id"], new_mod.get("Level"))
    out = [m for m in mods if (m["Id"], m.get("Level")) != key]
    out.append(new_mod)
    return out


def move_magtheridon_pillars():
    dd_path = os.path.join(MAP, "Doodads", "Terrain_Layout_0855.json")
    items = json.load(open(dd_path, encoding="utf-8-sig"))
    terr = Terrain()
    moved = 0
    idx = 0
    for o in items:
        pos = o["Position"]
        # Only move Magtheridon's 4 pillars (near 5236, -30152); leave Illidan's 4 pillars (near 7116, -30624) intact.
        if abs(pos["X"] - MAG_OLD_SPOT[0]) < 350 and abs(pos["Y"] - MAG_OLD_SPOT[1]) < 350:
            nx = MAG_NEW_SPOT[0] + (-MAG_OFFSET if idx % 2 == 0 else MAG_OFFSET)
            ny = MAG_NEW_SPOT[1] + (-MAG_OFFSET if idx < 2 else MAG_OFFSET)
            pos["X"] = nx
            pos["Y"] = ny
            pos["Z"] = round(terr.ground_z(nx, ny), 3)
            idx += 1
            moved += 1
    if moved:
        with open(dd_path, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(items, indent=2))
        print(f"moved {moved} Magtheridon pillars to Hellfire Citadel ({MAG_NEW_SPOT[0]}, {MAG_NEW_SPOT[1]})")
    else:
        # Ensure plain utf-8 without BOM
        raw = open(dd_path, "rb").read()
        if raw.startswith(b"\xef\xbb\xbf"):
            with open(dd_path, "wb") as f:
                f.write(raw[3:])
        print("Magtheridon pillars already moved to Hellfire Citadel")


def make_channel_unit_ability(oid, name, order_id, cooldown, mana, icon, x, y, hotkey, tooltip):
    write("ability", oid, "ANcl", [
        n("aher", 0), n("alev", 1), s("arac", "other"),
        s("anam", name), s("ansf", "(Shattered Legacies)"),
        s("aart", icon), n("abpx", x), n("abpy", y), s("ahky", hotkey),
        s("aani", "spell"),
        r("acdn", float(cooldown), 1), n("amcs", int(mana), 1),
        r("acas", 0.0, 1), r("adur", 0.0, 1), r("ahdu", 0.0, 1),
        r("aare", 0.0, 1), r("aran", 0.0, 1),
        r("Ncl1", 0.0, 1, 1), n("Ncl2", 0, 1, 2), n("Ncl3", 1, 1, 3),
        r("Ncl4", 0.0, 1, 4), n("Ncl5", 0, 1, 5), s("Ncl6", order_id, 1, 6),
        s("atp1", f"{name} [|cffffcc00{hotkey}|r]", 1),
        s("aub1", tooltip, 1),
    ])


def main():
    ids = Ids()
    I = lambda name, first, kind: ids.get(name, first, kind)

    # ============================================================ 1. Spider Throne abilities & units
    ab_impale = I("CryptLordImpale", "A", "ability")
    write("ability", ab_impale, "AUim", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Impale"), s("ansf", "(Crypt Lord Elite)"),
        s("aart", BTN + "BTNImpale.blp"), n("abpx", 0), n("abpy", 2), s("ahky", "Q"),
        r("acdn", 11.0, 1), n("amcs", 80, 1), r("aran", 550.0, 1), r("aare", 250.0, 1),
        r("adur", 2.0, 1), r("ahdu", 1.0, 1),
        r("Uim1", 550.0, 1, 1), r("Uim2", 0.5, 1, 2), r("Uim3", 135.0, 1, 3), r("Uim4", 2.0, 1, 4),
        s("atp1", "Impale [|cffffcc00Q|r]", 1),
        s("aub1", "Slams the ground with massive claws, shooting spiked tendrils in a line that deal 135 damage and stun enemy land units for 2 seconds (1 second on heroes).", 1),
    ])

    ab_carapace = I("CryptLordCarapace", "A", "ability")
    write("ability", ab_carapace, "AUts", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Spiked Carapace"), s("ansf", "(Crypt Lord Elite)"),
        s("aart", BTN + "BTNThornShield.blp"), n("abpx", 1), n("abpy", 2),
        r("Uts1", 0.25, 1, 1), r("Uts2", 1.0, 1, 2), r("Uts3", 4.0, 1, 3),
        s("atp1", "Spiked Carapace", 1),
        s("aub1", "Forms barbed chitinous plates that grant 4 bonus armor and return 25% of melee attack damage to attackers.", 1),
    ])

    ab_sbv = I("ShadowBoltVolley", "A", "ability")
    write("ability", ab_sbv, "AEfk", [
        n("aher", 0), n("alev", 1), s("arac", "creeps"),
        s("anam", "Shadow Bolt Volley"), s("ansf", "(Nerubian Vizier)"),
        s("aart", BTN + "BTNSpell_Shadow_GatherShadows.blp"), n("abpx", 1), n("abpy", 2), s("ahky", "W"),
        s("amat", "Abilities\\Weapons\\BansheeMissile\\BansheeMissile.mdl"),
        r("acdn", 12.0, 1), n("amcs", 75, 1), r("aare", 600.0, 1),
        r("Efk1", 110.0, 1, 1), r("Efk2", 660.0, 1, 2), n("Efk3", 6, 1, 3),
        s("atp1", "Shadow Bolt Volley [|cffffcc00W|r]", 1),
        s("aub1", "Hurls a volley of shadow bolts at up to 6 nearby enemies, dealing 110 magic damage to each target.", 1),
    ])

    ab_seer_web = I("NerubianSeerWeb", "A", "ability")
    write("ability", ab_seer_web, "ACwb", [
        n("aher", 0), n("alev", 1), s("arac", "creeps"),
        s("anam", "Web"), s("ansf", "(Nerubian Seer)"),
        n("abpx", 1), n("abpy", 2), s("ahky", "W"), s("auhk", "W"),
        r("acdn", 60.0, 1), r("adur", 5.0, 1), r("ahdu", 1.0, 1),
        s("atp1", "Web [|cffffcc00W|r]", 1),
    ])

    u_crypt_lord = I("CryptLord", "u", "unit")
    write("unit", u_crypt_lord, "uabo", [
        s("unam", "Crypt Lord"), s("unsf", "(Azjol-Nerub Elite)"),
        s("umdl", "units\\undead\\HeroCryptLord\\HeroCryptLord.mdl"),
        s("uico", BTN + "BTNHeroCryptLord.blp"),
        s("usnd", "HeroCryptLord"),
        real("usca", 0.92), real("ussc", 1.35),
        n("ugol", 75), n("ulum", 0), n("ufoo", 1), n("ubld", 25), n("upoi", 20),
        n("uhpm", 1650), r("uhpr", 1.2), n("umpm", 350), n("umpi", 350), r("umpr", 1.5),
        n("ua1b", 38), n("ua1d", 2), n("ua1s", 5), r("ua1c", 1.7), n("ua1r", 128),
        s("ua1t", "hero"), s("udty", "large"), n("udef", 5), n("umvs", 240),
        r("ucol", 16.0), n("ubpx", 0), n("ubpy", 2), s("uhot", "Q"),
        s("urac", "undead"), s("uhrt", "always"),
        s("uabi", f"{ab_impale},{ab_carapace},Assp,ACrk,Aiun"),
        s("upgr", "Rhme,Rhar,R001,R00Q,Rguv"), s("ureq", ""),
        s("utip", "Train Crypt Lord [|cffffcc00Q|r]"),
        s("utub", "Monstrous Nerubian elite commander. Casts Impale and bears Spiked Carapace, Resistant Skin and Spawn Spiderlings. Attacks land units."),
    ])

    u_vizier = I("NerubianVizier", "n", "unit")
    write("unit", u_vizier, "nnwr", [
        s("unam", "Nerubian Vizier"), s("unsf", "(Azjol-Nerub)"),
        s("umdl", "units\\creeps\\NerubianQueen\\NerubianQueen.mdl"),
        s("uico", BTN + "BTNNerubian Elder.blp"),
        s("usnd", "Nerubian"),
        real("usca", 0.92), real("ussc", 1.15),
        n("ugol", 32), n("ulum", 0), n("ufoo", 1), n("ubld", 14), n("upoi", 12),
        n("uhpm", 950), r("uhpr", 0.8), n("umpm", 400), n("umpi", 400), r("umpr", 1.5),
        n("ua1b", 30), n("ua1d", 2), n("ua1s", 4), r("ua1c", 1.6), n("ua1r", 550),
        s("ua1t", "magic"), s("udty", "medium"), n("udef", 2), n("umvs", 270),
        r("ucol", 12.0), n("ubpx", 1), n("ubpy", 2), s("uhot", "W"),
        s("urac", "creeps"), s("uhrt", "always"),
        s("uabi", f"{ab_sbv},Arai,Acrs"),
        s("upgr", "Rhme,Rhar,R001,R00Q"), s("ureq", ""),
        s("utip", "Train Nerubian Vizier [|cffffcc00W|r]"),
        s("utub", "Noble Nerubian shadowcaster of the Spider Kingdom. Casts Shadow Bolt Volley, Raise Dead and Curse. Attacks land and air units."),
    ])

    u_seer = I("NerubianSeer", "n", "unit")
    write("unit", u_seer, "nnwl", [
        s("unam", "Nerubian Seer"), s("unsf", "(Azjol-Nerub)"),
        s("umdl", "units\\creeps\\NerubianSpiderLord\\NerubianSpiderLord.mdl"),
        s("uico", BTN + "BTNnerubianSpiderLord.blp"),
        s("usnd", "Nerubian"),
        real("usca", 0.90), real("ussc", 1.10),
        n("ugol", 26), n("ulum", 0), n("ufoo", 1), n("ubld", 12), n("upoi", 10),
        n("uhpm", 850), r("uhpr", 0.8), n("umpm", 350), n("umpi", 350), r("umpr", 1.25),
        n("ua1b", 26), n("ua1d", 2), n("ua1s", 4), r("ua1c", 1.6), n("ua1r", 550),
        s("ua1t", "pierce"), s("udty", "medium"), n("udef", 2), n("umvs", 270),
        r("ucol", 12.0), n("ubpx", 2), n("ubpy", 2), s("uhot", "E"),
        s("urac", "creeps"), s("uhrt", "always"),
        s("uabi", f"ACdm,{ab_seer_web},Arai"),
        s("upgr", "Rhme,Rhar,R001,R00Q"), s("ureq", ""),
        s("utip", "Train Nerubian Seer [|cffffcc00E|r]"),
        s("utub", "Nerubian diviner and spellbreaker. Casts Abolish Magic, Web and Raise Dead. Attacks land and air units."),
    ])

    u_warrior = I("NerubianWarrior", "n", "unit")
    write("unit", u_warrior, "nnwa", [
        s("unam", "Nerubian Warrior"), s("unsf", "(Azjol-Nerub)"),
        s("umdl", "units\\creeps\\Nerubian\\Nerubian.mdl"),
        s("uico", BTN + "BTNNerubian.blp"),
        s("usnd", "Nerubian"),
        real("usca", 0.92), real("ussc", 1.0),
        n("ugol", 17), n("ulum", 0), n("ufoo", 1), n("ubld", 8), n("upoi", 8),
        n("uhpm", 780), r("uhpr", 0.8),
        n("ua1b", 27), n("ua1d", 1), n("ua1s", 4), r("ua1c", 1.35), n("ua1r", 100),
        s("ua1t", "normal"), s("udty", "medium"), n("udef", 3), n("umvs", 260),
        r("ucol", 11.0), n("ubpx", 3), n("ubpy", 2), s("uhot", "R"),
        s("urac", "creeps"), s("uhrt", "always"),
        s("uabi", "Assp,Abur"),
        s("upgr", "Rhme,Rhar,R001,R00Q,Rugf"), s("ureq", ""),
        s("utip", "Train Nerubian Warrior [|cffffcc00R|r]"),
        s("utub", "Swift Nerubian vanguard that carries spiderlings into battle and can Burrow. Attacks land units."),
    ])

    # Update Spider Throne nZx0 to train the 4 dedicated units
    throne = load("unit", "nZx0")
    tmods = throne["Modifications"]
    tmods = set_mod(tmods, s("utra", f"{u_crypt_lord},{u_vizier},{u_seer},{u_warrior}"))
    tmods = set_mod(tmods, s("utub",
        "The seat of the Spider Kingdom. Trains Crypt Lords, Nerubian Viziers, Nerubian Seers and Nerubian Warriors and provides 10 food.|n|n|cffffcc00The Scourge win it in War of the Spider, Ahn'Qiraj in Reclaim Azjol-Nerub.|r"))
    write("unit", "nZx0", throne["OldId"], tmods)

    # ============================================================ 2. Falric & Marwyn abilities (living + risen)
    # Living Falric: P1 Stalwart Plating (Assk), P2 First Legion Bulwark (ACav), A1 Shield Slam (ACtc), A2 Defender's Taunt (Atau)
    ab_f_p1 = I("FalricPlating", "A", "ability")
    write("ability", ab_f_p1, "Assk", [
        n("aher", 0), n("alev", 1), s("arac", "human"), s("areq", ""),
        s("anam", "Stalwart Plating"), s("ansf", "(Falric)"),
        s("aart", BTN + "BTNLionShieldUp.blp"), n("abpx", 0), n("abpy", 1),
        r("Ssk1", 100.0, 1, 1), r("Ssk2", 4.0, 1, 2), r("Ssk3", 14.0, 1, 3),
        s("atp1", "Stalwart Plating", 1),
        s("aub1", "Heavy Lordaeron plate reduces all incoming attack damage by 14. Attacks cannot be reduced below 4 damage.", 1),
    ])

    ab_f_p2 = I("FalricBulwark", "A", "ability")
    write("ability", ab_f_p2, "ACav", [
        n("aher", 0), n("alev", 1), s("arac", "human"),
        s("anam", "First Legion Bulwark"), s("ansf", "(Falric)"),
        s("aart", BTN + "BTNShieldOfUnification.blp"), n("abpx", 1), n("abpy", 1),
        r("Had1", 3.0, 1, 1), r("aare", 500.0, 1),
        s("atar", "air,friend,ground,invulnerable,self,vulnerable", 1),
        s("atp1", "First Legion Bulwark", 1),
        s("aub1", "Grants 3 bonus armor to Falric and nearby friendly units.", 1),
    ])

    ab_f_a1 = I("FalricSlam", "A", "ability")
    write("ability", ab_f_a1, "ACtc", [
        n("aher", 0), n("alev", 1), s("arac", "human"),
        s("anam", "Shield Slam"), s("ansf", "(Falric)"),
        s("aart", BTN + "BTNHammerCrush.blp"), n("abpx", 0), n("abpy", 2), s("ahky", "Q"),
        r("acdn", 12.0, 1), n("amcs", 50, 1), r("aare", 300.0, 1),
        r("adur", 4.0, 1), r("ahdu", 2.0, 1),
        r("Ctc1", 120.0, 1, 1), r("Ctc2", 0.0, 1, 2), r("Ctc3", 0.35, 1, 3), r("Ctc4", 0.35, 1, 4),
        s("atp1", "Shield Slam [|cffffcc00Q|r]", 1),
        s("aub1", "Slams the ground, dealing 120 damage to nearby enemy land units and slowing their movement and attack speed by 35% for 4 seconds (2 seconds on heroes).", 1),
    ])

    ab_f_a2 = I("FalricTaunt", "A", "ability")
    write("ability", ab_f_a2, "Atau", [
        n("aher", 0), n("alev", 1), s("arac", "human"),
        s("anam", "Defender's Taunt"), s("ansf", "(Falric)"),
        s("aart", BTN + "BTNTaunt.blp"), n("abpx", 1), n("abpy", 2), s("ahky", "W"),
        r("acdn", 15.0, 1), n("amcs", 0, 1), r("aare", 450.0, 1),
        n("Tau1", 10, 1, 1),
        s("atp1", "Defender's Taunt [|cffffcc00W|r]", 1),
        s("aub1", "Forces up to 10 nearby enemy units to attack Falric.", 1),
    ])

    # Living Marwyn: P1 Executioner's Cleave (ACce), P2 Captain's Precision (ACct), A1 Battle Roar (ACro), A2 Execution Strike (ACtb)
    ab_m_p1 = I("MarwynCleave", "A", "ability")
    write("ability", ab_m_p1, "ACce", [
        n("aher", 0), n("alev", 1), s("arac", "human"),
        s("anam", "Executioner's Cleave"), s("ansf", "(Marwyn)"),
        s("aart", BTN + "BTNCleavingAttack.blp"), n("abpx", 0), n("abpy", 1),
        r("Cca1", 0.30, 1, 1), r("aare", 200.0, 1),
        s("atp1", "Executioner's Cleave", 1),
        s("aub1", "Marwyn's poleaxe strikes splash 30% of his attack damage to nearby enemy units.", 1),
    ])

    ab_m_p2 = I("MarwynPrecision", "A", "ability")
    write("ability", ab_m_p2, "ACct", [
        n("aher", 0), n("alev", 1), s("arac", "human"),
        s("anam", "Captain's Precision"), s("ansf", "(Marwyn)"),
        s("aart", BTN + "BTNCriticalStrike.blp"), n("abpx", 1), n("abpy", 1),
        r("Ocr1", 20.0, 1, 1), r("Ocr2", 2.0, 1, 2), r("Ocr3", 0.0, 1, 3),
        s("atp1", "Captain's Precision", 1),
        s("aub1", "Gives a 20% chance on attack to deal double damage.", 1),
    ])

    ab_m_a1 = I("MarwynRoar", "A", "ability")
    write("ability", ab_m_a1, "ACro", [
        n("aher", 0), n("alev", 1), s("arac", "human"),
        s("anam", "Battle Roar"), s("ansf", "(Marwyn)"),
        s("aart", BTN + "BTNRoar2.blp"), n("abpx", 0), n("abpy", 2), s("ahky", "Q"),
        r("acdn", 25.0, 1), n("amcs", 50, 1), r("aare", 500.0, 1),
        r("adur", 20.0, 1), r("ahdu", 20.0, 1),
        r("Roa1", 0.20, 1, 1), n("Roa2", 0, 1, 2),
        s("atp1", "Battle Roar [|cffffcc00Q|r]", 1),
        s("aub1", "Rallies nearby friendly units, increasing their attack damage by 20% for 20 seconds.", 1),
    ])

    ab_m_a2 = I("MarwynStrike", "A", "ability")
    write("ability", ab_m_a2, "ACtb", [
        n("aher", 0), n("alev", 1), s("arac", "human"),
        s("anam", "Execution Strike"), s("ansf", "(Marwyn)"),
        s("aart", BTN + "BTNHeroStormbolt.blp"), n("abpx", 1), n("abpy", 2), s("ahky", "W"),
        r("acdn", 14.0, 1), n("amcs", 75, 1), r("aran", 500.0, 1),
        r("adur", 2.5, 1), r("ahdu", 1.5, 1),
        r("Ctb1", 200.0, 1, 1),
        s("atp1", "Execution Strike [|cffffcc00W|r]", 1),
        s("aub1", "Hurls a crushing strike at a target enemy, dealing 200 damage and stunning it for 2.5 seconds (1.5 seconds on heroes).", 1),
    ])

    # Risen Falric & Marwyn (Halls of Reflection — same 2 passive + 2 active Royal Commander kit, undead flavor)
    ab_rf_p1 = I("RisenFalricPlating", "A", "ability")
    write("ability", ab_rf_p1, "Assk", [
        n("aher", 0), n("alev", 1), s("arac", "undead"), s("areq", ""),
        s("anam", "Runed Plating"), s("ansf", "(Risen Falric)"),
        s("aart", BTN + "BTNFrostShield.blp"), n("abpx", 0), n("abpy", 1),
        r("Ssk1", 100.0, 1, 1), r("Ssk2", 4.0, 1, 2), r("Ssk3", 14.0, 1, 3),
        s("atp1", "Runed Plating", 1),
        s("aub1", "Saronite plate reduces all incoming attack damage by 14. Attacks cannot be reduced below 4 damage.", 1),
    ])

    ab_rf_p2 = I("RisenFalricBulwark", "A", "ability")
    write("ability", ab_rf_p2, "ACav", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Chilling Bulwark"), s("ansf", "(Risen Falric)"),
        s("aart", BTN + "BTNFrostAura.blp"), n("abpx", 1), n("abpy", 1),
        r("Had1", 3.0, 1, 1), r("aare", 500.0, 1),
        s("atar", "air,friend,ground,invulnerable,self,vulnerable", 1),
        s("atp1", "Chilling Bulwark", 1),
        s("aub1", "Grants 3 bonus armor to Risen Lord Falric and nearby friendly units.", 1),
    ])

    ab_rf_a1 = I("RisenFalricHorror", "A", "ability")
    write("ability", ab_rf_a1, "ACtc", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Defiling Horror"), s("ansf", "(Risen Falric)"),
        s("aart", BTN + "BTNHowlOfTerror.blp"), n("abpx", 0), n("abpy", 2), s("ahky", "Q"),
        r("acdn", 12.0, 1), n("amcs", 50, 1), r("aare", 325.0, 1),
        r("adur", 4.0, 1), r("ahdu", 2.0, 1),
        r("Ctc1", 140.0, 1, 1), r("Ctc2", 0.0, 1, 2), r("Ctc3", 0.35, 1, 3), r("Ctc4", 0.35, 1, 4),
        s("atp1", "Defiling Horror [|cffffcc00Q|r]", 1),
        s("aub1", "Unleashes a shockwave of dread that deals 140 damage to nearby enemies and slows their movement and attack speed by 35% for 4 seconds.", 1),
    ])

    ab_rf_a2 = I("RisenFalricTaunt", "A", "ability")
    write("ability", ab_rf_a2, "Atau", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Undying Taunt"), s("ansf", "(Risen Falric)"),
        s("aart", BTN + "BTNTaunt.blp"), n("abpx", 1), n("abpy", 2), s("ahky", "W"),
        r("acdn", 15.0, 1), n("amcs", 0, 1), r("aare", 450.0, 1),
        n("Tau1", 10, 1, 1),
        s("atp1", "Undying Taunt [|cffffcc00W|r]", 1),
        s("aub1", "Forces up to 10 nearby enemy units to attack Risen Lord Falric.", 1),
    ])

    ab_rm_p1 = I("RisenMarwynCleave", "A", "ability")
    write("ability", ab_rm_p1, "ACce", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Reaper's Cleave"), s("ansf", "(Risen Marwyn)"),
        s("aart", BTN + "BTNCursedScythe.blp"), n("abpx", 0), n("abpy", 1),
        r("Cca1", 0.30, 1, 1), r("aare", 200.0, 1),
        s("atp1", "Reaper's Cleave", 1),
        s("aub1", "Marwyn's cursed scythe splashes 30% of his attack damage to nearby enemies.", 1),
    ])

    ab_rm_p2 = I("RisenMarwynObliterate", "A", "ability")
    write("ability", ab_rm_p2, "ACct", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Obliterate"), s("ansf", "(Risen Marwyn)"),
        s("aart", BTN + "BTNFrostmourne.blp"), n("abpx", 1), n("abpy", 1),
        r("Ocr1", 20.0, 1, 1), r("Ocr2", 2.0, 1, 2), r("Ocr3", 0.0, 1, 3),
        s("atp1", "Obliterate", 1),
        s("aub1", "Gives a 20% chance on attack to deal double damage.", 1),
    ])

    ab_rm_a1 = I("RisenMarwynRoar", "A", "ability")
    write("ability", ab_rm_a1, "ACro", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Corrupted Roar"), s("ansf", "(Risen Marwyn)"),
        s("aart", BTN + "BTNRoar.blp"), n("abpx", 0), n("abpy", 2), s("ahky", "Q"),
        r("acdn", 25.0, 1), n("amcs", 50, 1), r("aare", 500.0, 1),
        r("adur", 20.0, 1), r("ahdu", 20.0, 1),
        r("Roa1", 0.20, 1, 1), n("Roa2", 0, 1, 2),
        s("atp1", "Corrupted Roar [|cffffcc00Q|r]", 1),
        s("aub1", "Empowers nearby Scourge units, increasing their attack damage by 20% for 20 seconds.", 1),
    ])

    ab_rm_a2 = I("RisenMarwynSuffering", "A", "ability")
    write("ability", ab_rm_a2, "ACtb", [
        n("aher", 0), n("alev", 1), s("arac", "undead"),
        s("anam", "Shared Suffering"), s("ansf", "(Risen Marwyn)"),
        s("aart", BTN + "BTNSpell_Shadow_FingerOfDeath.blp"), n("abpx", 1), n("abpy", 2), s("ahky", "W"),
        s("amat", "Abilities\\Weapons\\NecromancerMissile\\NecromancerMissile.mdl"),
        r("acdn", 14.0, 1), n("amcs", 75, 1), r("aran", 550.0, 1),
        r("adur", 2.5, 1), r("ahdu", 1.5, 1),
        r("Ctb1", 220.0, 1, 1),
        s("atp1", "Shared Suffering [|cffffcc00W|r]", 1),
        s("aub1", "Strikes a target enemy with necrotic agony, dealing 220 damage and stunning it for 2.5 seconds (1.5 seconds on heroes).", 1),
    ])

    # Frozen Throne summon ability (100 mana, 90s CD, unlocked by "Lords of Reflection")
    ab_throne_summon = I("SummonLordsOfReflection", "A", "ability")
    make_channel_unit_ability(
        ab_throne_summon, "Summon Lords of Reflection", "battleroar", 90, 100,
        BTN + "BTNDarionDeathKnight.blp", 0, 2, "Q",
        "Summons Risen Lords Falric and Marwyn beside the Frozen Throne for 60 seconds. Both bear their full Halls of Reflection abilities."
    )

    # 4 Captain / Risen Lord units
    u_falric = I("CaptainFalric", "h", "unit")
    write("unit", u_falric, "hcth", [
        s("unam", "Captain Falric"), s("unsf", "(Arthas Summon)"),
        s("umdl", "Royal Paladin.mdl"),
        s("uico", BTN + "BTNCaptainFalric.blp"),
        s("usnd", "Knight"),
        real("usca", 1.12), real("ussc", 1.15),
        n("ugol", 0), n("ulum", 0), n("ufoo", 0), n("ubld", 1), n("upoi", 12),
        n("uhpm", 950), r("uhpr", 1.0), n("umpm", 250), n("umpi", 250), r("umpr", 1.25),
        n("ua1b", 28), n("ua1d", 2), n("ua1s", 4), r("ua1c", 1.5), n("ua1r", 100),
        s("ua1t", "hero"), s("udty", "large"), n("udef", 5), n("umvs", 250),
        r("ucol", 12.0), s("urac", "human"), s("uhrt", "always"),
        s("uabi", "Aihn"), s("upgr", "Rhme,Rhar,Rguv"), s("ureq", ""),
        s("utub", "Arthas's stalwart shield-captain of the First Legion. Unlocks abilities as Call the Captains levels up and promotes to Royal Commander under High King Arthas."),
    ])

    u_marwyn = I("CaptainMarwyn", "h", "unit")
    write("unit", u_marwyn, "hcth", [
        s("unam", "Captain Marwyn"), s("unsf", "(Arthas Summon)"),
        s("umdl", "war3mapImported\\LordaeronMarwyn.mdx"),
        s("uico", BTN + "BTNTheCaptain.blp"),
        s("usnd", "Knight"),
        real("usca", 1.12), real("ussc", 1.15),
        n("ugol", 0), n("ulum", 0), n("ufoo", 0), n("ubld", 1), n("upoi", 12),
        n("uhpm", 850), r("uhpr", 1.0), n("umpm", 250), n("umpi", 250), r("umpr", 1.25),
        n("ua1b", 34), n("ua1d", 2), n("ua1s", 5), r("ua1c", 1.45), n("ua1r", 100),
        s("ua1t", "hero"), s("udty", "large"), n("udef", 3), n("umvs", 260),
        r("ucol", 12.0), s("urac", "human"), s("uhrt", "always"),
        s("uabi", "Aihn"), s("upgr", "Rhme,Rhar,Rguv"), s("ureq", ""),
        s("utub", "Arthas's fierce poleaxe captain of the First Legion. Unlocks abilities as Call the Captains levels up and promotes to Royal Commander under High King Arthas."),
    ])

    u_risen_falric = I("RisenFalric", "u", "unit")
    write("unit", u_risen_falric, "uabo", [
        s("unam", "Risen Lord Falric"), s("unsf", "(Lich King Summon)"),
        s("umdl", "units\\undead\\HeroDeathKnight\\HeroDeathKnight.mdl"),
        s("uico", BTN + "BTNDarionDeathKnight.blp"),
        s("usnd", "HeroDeathKnight"),
        real("usca", 1.05), real("ussc", 1.25),
        n("ugol", 0), n("ulum", 0), n("ufoo", 0), n("ubld", 1), n("upoi", 16),
        n("uhpm", 1550), r("uhpr", 1.5), n("umpm", 350), n("umpi", 350), r("umpr", 1.5),
        n("ua1b", 44), n("ua1d", 2), n("ua1s", 5), r("ua1c", 1.5), n("ua1r", 110),
        s("ua1t", "hero"), s("udty", "large"), n("udef", 6), n("umvs", 270),
        r("ucol", 14.0), s("urac", "undead"), s("uhrt", "always"),
        s("uabi", f"{ab_rf_p1},{ab_rf_p2},{ab_rf_a1},{ab_rf_a2},Aiun"),
        s("upgr", "Rhme,Rhar,R001,R00Q,Rguv"), s("ureq", ""),
        s("utub", "Death Knight guardian of the Halls of Reflection. Bears Runed Plating, Chilling Bulwark, Defiling Horror and Undying Taunt."),
    ])

    u_risen_marwyn = I("RisenMarwyn", "u", "unit")
    write("unit", u_risen_marwyn, "uabo", [
        s("unam", "Risen Lord Marwyn"), s("unsf", "(Lich King Summon)"),
        s("umdl", "war3mapImported\\EvilMarwyn.mdx"),
        s("uico", BTN + "BTNDeathGuard.blp"),
        s("usnd", "HeroDeathKnight"),
        real("usca", 1.15), real("ussc", 1.20),
        n("ugol", 0), n("ulum", 0), n("ufoo", 0), n("ubld", 1), n("upoi", 16),
        n("uhpm", 1400), r("uhpr", 1.5), n("umpm", 350), n("umpi", 350), r("umpr", 1.5),
        n("ua1b", 50), n("ua1d", 2), n("ua1s", 5), r("ua1c", 1.45), n("ua1r", 110),
        s("ua1t", "hero"), s("udty", "large"), n("udef", 4), n("umvs", 270),
        r("ucol", 14.0), s("urac", "undead"), s("uhrt", "always"),
        s("uabi", f"{ab_rm_p1},{ab_rm_p2},{ab_rm_a1},{ab_rm_a2},Aiun"),
        s("upgr", "Rhme,Rhar,R001,R00Q,Rguv"), s("ureq", ""),
        s("utub", "Reaper of the Halls of Reflection. Bears Reaper's Cleave, Obliterate, Corrupted Roar and Shared Suffering."),
    ])

    # ============================================================ 3. N89 Recall abilities (Archimonde + Legion Stronghold)
    ab_archi_recall = I("ArchimondeRecall", "A", "ability")
    make_channel_unit_ability(
        ab_archi_recall, "Emergency Recall", "massteleport", 240, 0,
        BTN + "BTNPortalBlue.blp", 2, 1, "F",
        "After a 5-second warning, teleports up to 48 of your distant Legion troops directly to Archimonde's side."
    )

    ab_stronghold_recall = I("StrongholdRecall", "A", "ability")
    make_channel_unit_ability(
        ab_stronghold_recall, "Recall Legion", "massteleport", 180, 0,
        BTN + "BTNPortalBlue.blp", 2, 1, "R",
        "After a 5-second warning, recalls up to 48 of your distant Legion troops back to defend the Legion Stronghold on Argus."
    )

    # ============================================================ 4. Minimal edits to WL objects (BOM + War3Net escapes)
    # 4a. Baron Rivendare U00A: umvs 270 -> 290
    riv = load("unit", "U00A")
    riv["Modifications"] = set_mod(riv["Modifications"], n("umvs", 290))
    write_wl("unit", "U00A", riv)

    # 4b. N87 A0T5: "Argus Incursion" -> "Argus"
    a0t5 = load("ability", "A0T5")
    a0t5["Modifications"] = set_mod(a0t5["Modifications"],
        s("aub1", "Teleporters will be activated when the Argus quest is completed.", 1))
    write_wl("ability", "A0T5", a0t5)

    # 4c. A056: Call Royal Guard -> Call the Captains (4-level hero ANcl, order spiritwolf)
    a056_mods = [
        n("aher", 1), n("alev", 4), n("arlv", 1), n("alsk", 2), s("arac", "human"),
        s("anam", "Call the Captains"), s("ansf", "(Arthas)"),
        s("aart", BTN + "BTNCaptainFalric.blp"), s("arar", BTN + "BTNCaptainFalric.blp"),
        n("abpx", 1), n("abpy", 2), s("ahky", "W"),
        n("arpx", 1), n("arpy", 0), s("arhk", "W"),
        s("aani", "spell"),
        s("aret", "Learn Call the Captains - [|cffffcc00Level %d|r]"),
        s("arut",
          "Arthas summons Captains Falric and Marwyn to fight beside him for 60 seconds. Leveling this spell unlocks their abilities (0 to 3 as Captains). Upon becoming High King, they promote to Royal Commanders with higher stats and 1 extra unlocked ability at every level (up to 4).|n|n"
          "|cffffcc00Level 1|r - Base stats (Captains: 0 spells / Commanders: 1 passive).|n"
          "|cffffcc00Level 2|r - +100 HP, +4 dmg (Captains: 1 passive / Commanders: 2 passives).|n"
          "|cffffcc00Level 3|r - +200 HP, +8 dmg (Captains: 2 passives / Commanders: 2 passives + 1 active).|n"
          "|cffffcc00Level 4|r - +300 HP, +12 dmg (Captains: 2 passives + 1 active / Commanders: 2 passives + 2 actives)."),
    ]
    cds = [35.0, 30.0, 25.0, 20.0]
    tips = [
        "Calls forth Captains Falric and Marwyn for 60 seconds. Captains start with 0 abilities (Royal Commanders start with 1 passive and bonus stats).",
        "Calls forth Captains Falric and Marwyn (+100 HP, +4 dmg) for 60 seconds. Captains unlock Stalwart Plating and Executioner's Cleave (Royal Commanders also unlock First Legion Bulwark and Captain's Precision).",
        "Calls forth Captains Falric and Marwyn (+200 HP, +8 dmg) for 60 seconds. Captains unlock First Legion Bulwark and Captain's Precision (Royal Commanders also unlock Shield Slam and Battle Roar).",
        "Calls forth Captains Falric and Marwyn (+300 HP, +12 dmg) for 60 seconds. Captains unlock Shield Slam and Battle Roar (Royal Commanders also unlock Defender's Taunt and Execution Strike).",
    ]
    for lv in (1, 2, 3, 4):
        a056_mods += [
            r("acdn", cds[lv - 1], lv), n("amcs", 100, lv),
            r("acas", 0.0, lv), r("adur", 0.0, lv), r("ahdu", 0.0, lv),
            r("aare", 0.0, lv), r("aran", 0.0, lv),
            r("Ncl1", 0.0, lv, 1), n("Ncl2", 0, lv, 2), n("Ncl3", 1, lv, 3),
            r("Ncl4", 0.0, lv, 4), n("Ncl5", 0, lv, 5), s("Ncl6", "spiritwolf", lv, 6),
            s("atp1", f"Call the Captains - [|cffffcc00Level {lv}|r]", lv),
            s("aub1", tips[lv - 1], lv),
        ]
    write_wl("ability", "A056", {"OldId": "ANcl", "NewId": "A056", "Unk": [0], "Modifications": a056_mods})

    # 4d. Add N89 recall abilities to Uwar (Archimonde) and u00G (Legion Stronghold)
    for uid, ab_id in (("Uwar", ab_archi_recall), ("u00G", ab_stronghold_recall)):
        ud = load("unit", uid)
        cur = next((m["Value"] for m in ud["Modifications"] if m["Id"] == "uabi"), "")
        parts = [p for p in str(cur).split(",") if p]
        if ab_id not in parts:
            parts.append(ab_id)
            ud["Modifications"] = set_mod(ud["Modifications"], s("uabi", ",".join(parts)))
            write_wl("unit", uid, ud)

    # 4e. Move Magtheridon's 4 shackle pillars in Terrain_Layout_0855.json to Hellfire Citadel
    move_magtheridon_pillars()

    ids.save()

    # Generate Objects0893.g.cs
    lines = [
        "// <auto-generated> tools/shattered-legacies/content/content_0893.py -- do not edit. </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Events",
        "{",
        "  internal static class Objects0893",
        "  {",
    ]
    for name, oid, kind in ids.used:
        lines.append(f"    internal const int {name} = {fourcc(oid)}; // {oid} ({kind})")
    lines += [
        "",
        "    internal static readonly int[] SpiderThroneUnits = { CryptLord, NerubianVizier, NerubianSeer, NerubianWarrior };",
        "    internal static readonly int[] SpiderThroneLimits = { 4, 4, 4, 12 };",
        "  }",
        "}",
        "",
    ]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print("content_0893: " + ", ".join(f"{oid} {name}" for name, oid, _ in ids.used))
    return 0


if __name__ == "__main__":
    sys.exit(main())
