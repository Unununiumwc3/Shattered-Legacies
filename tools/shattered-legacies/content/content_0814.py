"""0.81.4 (maintainer): the new and changed objects of the round. Idempotent: run again after editing.

- C3, the Defias and the Deadmines:
  - Plunder (the fork's own, replaces WC3's Pillage on every Defias unit and hero): a passive with its own icon; the
    gold is code (Timelines/Factions/Defias/DefiasPlunder.cs: half the damage to buildings, a tenth of the damage to
    enemy units);
  - four bandit types with two active abilities each (one a snare): the Enforcer (melee: Throw Net, Brutal Stomp), the
    Assassin (ranged: Hamstring, Poisoned Blade), the new Defias Conjurer (caster: Shackle, Fire Bolt) and the new
    Defias Demolitionist (saboteur: Smoke Bomb, Kaboom!) -- mana for the two old ones;
  - the Deadmines' buildings: the Defias Hideout (the turn's bandits muster there) and the Smugglers' Den (the
    Conjurer and the Demolitionist muster there; a cheap shop -- common items only).
- N5, the Forsaken Undertaker: a corpse looter (the Zombie, tinted), trained at the Graveyard once "Plague Research"
  first pays; its passive "Loot the Dead" is code (Timelines/Factions/Forsaken/ForsakenUndertaker.cs).

Writes the map data (UnitData / AbilityData) and src/.../ShatteredLegacies/Events/Objects0814.g.cs.
Ids: ?Zt? -- kept in content_0814_ids.json.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, real, merged, load, write, MAP, BTN, SEQ, KIND_DIR  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Events", "Objects0814.g.cs")
IDS = os.path.join(HERE, "content_0814_ids.json")


class Ids:
    def __init__(self):
        self.ids = json.load(open(IDS, encoding="utf-8")) if os.path.exists(IDS) else {}
        self.used = []

    def get(self, name, first, kind):
        if name not in self.ids:
            taken = {f[:4].lower() for d in KIND_DIR.values() for f in os.listdir(os.path.join(MAP, d))}
            taken |= {v.lower() for v in self.ids.values()}
            self.ids[name] = next(first + "Zt" + c for c in SEQ if (first + "Zt" + c).lower() not in taken)
        self.used.append((name, self.ids[name], kind))
        return self.ids[name]

    def save(self):
        with open(IDS, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(self.ids, indent=2, sort_keys=True) + "\n")


# 0.85.3 (maintainer): the Conjurer's spells are random -- Plunder plus a pool of ten (Shackle, Fire Bolt and these
# eight stock creep spells); ConjurerSpells.cs keeps two of the ten per Conjurer (fixes_0853.py writes the same list)
CONJURER_EXTRA = ["ACff", "ACbl", "ACif", "Anh1", "ACpu", "ACpy", "ACrj", "ACfn"]

def lvl(fid, value, typ=None, ptr=1):
    m = {"Level": 1, "Pointer": ptr, "Id": fid}
    if typ is not None:
        m["Type"] = typ
    m["Value"] = value
    return m


def unit_mods(uid):
    d = load("unit", uid)
    return d["OldId"], d["Modifications"]


def edit_unit(uid, mods):
    base, old = unit_mods(uid)
    write("unit", uid, base, merged(old, mods))


def abilities_of(uid):
    _, mods = unit_mods(uid)
    v = next((m["Value"] for m in mods if m["Id"] == "uabi"), "")
    return [a for a in str(v).split(",") if a]


PILLAGE = "Asal"


def main():
    I = Ids()

    def ability(name, base, title, x, y, hotkey, tip, extra=()):
        aid = I.get(name, "A", "ability")
        write("ability", aid, base, [
            s("anam", title), s("ansf", "(Shattered Legacies 0.81.4)"), n("abpx", x), n("abpy", y),
            s("ahky", hotkey), s("atp1", title + " [|cffffcc00" + hotkey + "|r]", 1), s("aub1", tip, 1)]
            + list(extra))
        return aid

    # ---------------------------------------------------------------- C3: the Defias
    plunder = I.get("Plunder", "A", "ability")
    write("ability", plunder, "ACev", [
        lvl("Eev1", 0.0, 2), s("anam", "Plunder"), s("ansf", "(Defias)"), n("abpx", 3), n("abpy", 2),
        s("aart", BTN + "BTNPillage.blp"), s("atp1", "Plunder", 1),
        s("aub1", "Every blow fills the Brotherhood's purse: half of the damage dealt to buildings and a tenth of the "
                  "damage dealt to enemy units becomes gold.", 1)])
    net = ability("DefiasNet", "ACen", "Throw Net", 0, 2, "Q",
                  "Throws a weighted net that pins an enemy unit to the ground (air units are pulled down).")
    stomp = ability("DefiasStomp", "Awrs", "Brutal Stomp", 1, 2, "W",
                    "Stamps the mine's floor, stunning and damaging nearby enemy ground units.")
    hamstring = ability("DefiasHamstring", "ACcr", "Hamstring", 0, 2, "Q",
                        "Cuts an enemy's tendons: it moves and attacks much slower for a while.")
    blade = ability("DefiasBlade", "ACss", "Poisoned Blade", 1, 2, "W",
                    "Throws a poisoned dagger that deals damage at once and over time, and slows the target.")
    shackle = ability("DefiasShackle", "ACsw", "Shackle", 0, 2, "Q",
                      "A bandit-mage's curse that slows an enemy unit's movement and attacks.")
    firebolt = ability("DefiasFireBolt", "ACfb", "Fire Bolt", 1, 2, "W",
                       "Hurls a bolt of fire that damages and stuns an enemy unit.")
    smoke = ability("DefiasSmoke", "ACtc", "Smoke Bomb", 0, 2, "Q",
                    "Throws a smoking powder keg: nearby enemy ground units are damaged and slowed.")
    kaboom = ability("DefiasKaboom", "Asds", "Kaboom!", 1, 2, "W",
                     "Lights the fuse: the Demolitionist blows himself up, damaging units and buildings nearby.")

    conjurer = I.get("DefiasConjurer", "n", "unit")
    write("unit", conjurer, "nwzr", [
        s("unam", "Defias Conjurer"), s("unsf", "(Defias)"), s("uabi", ",".join([plunder, shackle, firebolt] + CONJURER_EXTRA)),
        n("ufoo", 2), n("ugol", 0), n("ulum", 0), s("ureq", ""), n("umpm", 300), n("umpi", 200),
        s("utub", "A bandit-mage of the Brotherhood. Slows and burns the enemy. Musters at the Smugglers' Den.")])
    demo = I.get("DefiasDemolitionist", "n", "unit")
    write("unit", demo, "ngsp", [
        s("unam", "Defias Demolitionist"), s("unsf", "(Defias)"), s("uabi", ",".join([smoke, kaboom, plunder])),
        n("ufoo", 2), n("ugol", 0), n("ulum", 0), s("ureq", ""), n("umpm", 150), n("umpi", 150),
        r("umpr", 0.75),
        s("utub", "A goblin sapper of the Deadmines' crews, in the Brotherhood's pay. Smoke and powder. Musters at the "
                  "Smugglers' Den.")])

    def replace_pillage(uid, add=()):
        abil = [plunder if a == PILLAGE else a for a in abilities_of(uid)]
        if plunder not in abil:
            abil.append(plunder)
        for a in add:
            if a not in abil:
                abil.insert(0, a)
        return s("uabi", ",".join(abil))

    edit_unit("nZp4", [replace_pillage("nZp4", [stomp, net]), n("umpm", 150), n("umpi", 150), r("umpr", 0.75)])
    edit_unit("nZp3", [replace_pillage("nZp3", [blade, hamstring]), n("umpm", 150), n("umpi", 150),
                       r("umpr", 0.75)])
    for uid in ("nZp0", "nZp1", "nZp2", "OZp5", "HZp6", "EZn0"):
        if load("unit", uid):
            edit_unit(uid, [replace_pillage(uid)])

    hideout = I.get("DefiasHideout", "n", "unit")
    write("unit", hideout, "nmer", [
        s("unam", "Defias Hideout"), s("unsf", "(Defias)"), s("uabi", "Avul"), s("usei", ""), s("useu", ""),
        n("ufoo", 0), n("ufma", 0), real("usca", 1.1),
        s("utub", "The Brotherhood's hideout in the Deadmines. The turn's bandits muster here.")])
    den = I.get("SmugglersDen", "n", "unit")
    write("unit", den, "hvlt", [
        s("unam", "Smugglers' Den"), s("unsf", "(Defias)"), s("uabi", "Aall,Apit"),
        s("umki", "rat3,rde1,rlif,bspd,rag1,clsd,phea,pman"),
        s("umdl", "war3mapImported\\MerchantGoblinAlternateV1_02.mdl"), real("usca", 1.0), s("ureq", ""),
        s("utub", "Smuggled goods, cheap -- nothing special. The Brotherhood's Conjurers and Demolitionists muster "
                  "here.")])

    # ---------------------------------------------------------------- N5: the Forsaken Undertaker
    loot = I.get("LootTheDead", "A", "ability")
    write("ability", loot, "ACev", [
        lvl("Eev1", 0.0, 2), s("anam", "Loot the Dead"), s("ansf", "(Forsaken Undertaker)"), n("abpx", 3), n("abpy", 2),
        s("aart", BTN + "BTNCannibalize.blp"), s("atp1", "Loot the Dead", 1),
        s("aub1", "Every 5 seconds the Undertaker strips a corpse within 300 for 10 gold. All Undertakers together "
                  "make at most 150 gold a minute.", 1)])
    undertaker = I.get("ForsakenUndertaker", "u", "unit")
    write("unit", undertaker, "nzom", [
        s("unam", "Forsaken Undertaker"), s("unsf", "(Forsaken)"), s("uabi", loot), s("urac", "undead"),
        n("ugol", 35), n("ulum", 0), n("ufoo", 1), n("ubpx", 2), n("ubpy", 1), s("ureq", ""), n("uhpm", 300),
        n("uclr", 170), n("uclg", 160), n("uclb", 210), real("usca", 0.95), s("uhot", "U"),
        s("uico", BTN + "BTNZombie.blp"), s("utip", "Train Forsaken |cffffcc00U|rndertaker"),
        s("utub", "The Royal Apothecary Society's undertakers strip the battlefield's dead for coin. Loot the Dead: "
                  "every 5 seconds a corpse nearby becomes 10 gold (all Undertakers together: at most 150 gold a "
                  "minute). At most 3.")])
    grave = abilities_of("uZf3")  # noqa: F841 (the Graveyard keeps its abilities)
    base, mods = unit_mods("uZf3")
    tra = next((m["Value"] for m in mods if m["Id"] == "utra"), "")
    tra = [t for t in str(tra).split(",") if t]
    if undertaker not in tra:
        tra.append(undertaker)
    edit_unit("uZf3", [s("utra", ",".join(tra))])

    I.save()
    lines = ["// <auto-generated> tools/shattered-legacies/content/content_0814.py. Do not edit. </auto-generated>",
             "namespace WarcraftLegacies.Source.ShatteredLegacies.Events", "{", "  internal static class Objects0814",
             "  {"]
    for name, oid, kind in I.used:
        lines.append(f"    internal const int {name} = {int.from_bytes(oid.encode('latin1'), 'big')}; // {oid}")
    lines += ["  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print("content_0814: " + ", ".join(f"{name} {oid}" for name, oid, _ in I.used))


if __name__ == "__main__":
    main()
