"""Test content of the patch 3.0 map (`--variant patch3`): campaign objects, test heroes, item shops.

  python3 tools/shattered-legacies/content/patch3_catalog.py            write everything
  python3 tools/shattered-legacies/content/patch3_catalog.py --import INDEX.json   refresh patch3_objects.tsv first

patch3_objects.tsv (id, kind, name) lists every unit, ability and item that exists only with the game data version
"Forsaken Kingdom", build 3.0.0.24268. Source: the MIT-licensed index of github.com/phmilk/reforged-ts
(packages/reforged-builtins/3.0.0/index.json), read from the game's own data files.
Writes mapdata/WarcraftLegacies/{UnitData,AbilityData}.patch3 and Testing/Patch3Catalog.g.cs. The .patch3 folders are
read only by a build with --variant patch3.
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MAP = ROOT / "mapdata/WarcraftLegacies"
TSV = Path(__file__).with_name("patch3_objects.tsv")
CS = ROOT / "src/WarcraftLegacies.Source/ShatteredLegacies/Testing/Patch3Catalog.g.cs"

# helpers of items and cinematics: no use as a unit of their own
SKIP_UNITS = {"ndum", "oie1", "oie2", "oie3", "oie4", "oimd", "oirf", "iomw"}

INT, REAL, TEXT = None, 2, 3
KEYS = {"Q": (0, 2), "W": (1, 2), "E": (2, 2), "R": (3, 2), "D": (3, 1)}


def be(code):
    return int.from_bytes(code.encode("latin1"), "big")


def field(ident, value, kind=INT, level=None):
    out = {"Id": ident}
    if level is not None:
        out["Level"] = level
    if kind is not None:
        out["Type"] = kind
    out["Value"] = value
    return out


# ---- spells: (copy id, base, key, extra fields) ---------------------------------------------------------------------
def levels(count, ultimate=False):
    """the map's rule: normal skills 4 levels, ultimates 3 levels at hero level 10 / 15 / 20"""
    out = [field("alev", count)]
    if ultimate:
        out += [field("arlv", 10), field("alsk", 5)]
    return out


def per_level(ident, values, kind=REAL):
    return [field(ident, v, kind, i + 1) for i, v in enumerate(values)]


FOUR, ULT = levels(4), levels(3, True)
HEROES = {
    # Garek Bandarion: campaign spells cut to 4 levels, Provoke added
    "UZgk": ("Ugrk", "Deathguard Captain", "Garek Bandarion", "AInv", [
        ("AUsw", "Q", FOUR), ("AUbd", "W", FOUR), ("AUbr", "E", FOUR), ("AHhc", "D", FOUR), ("AUvg", "R", ULT)]),
    # Forsaken Paladin (tavern hero, 3 levels): level 4 and the ultimate's levels 2-3 add reach
    "NZl1": ("Npal", "Forsaken Paladin", "Levi the Steadfast", "AInv", [
        ("ANcp", "Q", FOUR + per_level("aran", [725.0, 750.0, 800.0, 950.0]) + per_level("acdn", [10.0] * 4)
         + per_level("amcs", [90] * 4, INT)),
        ("AHcr", "W", FOUR + per_level("aare", [300.0, 325.0, 350.0, 450.0]) + per_level("acdn", [10.0] * 4)
         + per_level("amcs", [100] * 4, INT)),
        ("AHpa", "E", FOUR + per_level("aare", [900.0, 900.0, 1000.0, 1200.0])),
        ("AHcl", "R", ULT + per_level("aare", [500.0, 650.0, 800.0]) + per_level("acdn", [150.0, 140.0, 130.0])
         + per_level("amcs", [150, 175, 200], INT))]),
    # themed test heroes: every new hero spell once, with the game's own levels and numbers
    "UZt1": ("Hctr", "Test: Tank", "Tank", "AInv", [
        ("AHbd", "Q", []), ("AHgr", "W", []), ("AHch", "E", []), ("AHhc", "D", []), ("AUss", "R", [])]),
    "UZt2": ("Hleo", "Test: Warrior", "Warrior", "AInv", [
        ("AHhs", "Q", []), ("AHsw", "W", []), ("AHhr", "E", []), ("AHes", "D", []), ("AHwc", "R", [])]),
    "UZt3": ("Hjsm", "Test: Light", "Light", "AInv", [
        ("AHsl", "Q", []), ("AHgh", "W", []), ("AHas", "E", []), ("AHsf", "D", []), ("AHal", "R", [])]),
    "UZt4": ("Hctl", "Test: Commander", "Commander", "AInv", [
        ("AHct", "Q", []), ("AHic", "W", []), ("AHnt", "E", []), ("AHss", "D", []), ("AHap", "R", [])]),
    "UZt5": ("Uany", "Test: Ranger", "Ranger", "AInv", [
        ("AUwf", "Q", []), ("AUla", "W", []), ("AUdb", "E", []), ("AUwc", "R", [])]),
    "UZt6": ("Ujsm", "Test: Inquisitor", "Inquisitor", "AInv", [
        ("AHmc", "Q", []), ("AHpb", "W", []), ("AHen", "E", [])]),
    # three heroes with the 3.0 inventory as abilities, instead of the normal one ...
    "HZt1": ("Hmkg", "Explorers' League", "Test Explorer: bag and equipment", "AIni,AEqu,ASde", []),
    "HZt2": ("Hamg", "Explorers' League", "Test Explorer: equipment inventory", "AInx,ASde", []),
    "HZt3": ("Hblm", "Explorers' League", "Test Explorer: bag only", "AIni,ASde", []),
    # ... and one as the campaign does it: normal inventory, bag and equipment come from a backpack ITEM (TestKit30 gives ebua
    # "Anya's Backpack"). It takes one of the six places, five stay free. The way planned for Brann (docs/DESIGN.md 19.16)
    "HZt4": ("Hmkg", "Explorers' League", "Test Explorer: backpack item", "AInv", []),
}

SHOPS = [  # first match wins
    ("Boots", r"boots|greaves|sabatons|sandals|deathwalkers|stormwalkers|march$|greaves"),
    ("Gloves", r"gloves|gauntlets|handguards|handwraps|bracers|bindings|talons|claws"),
    ("Helmets", r"helm|hood|headpiece|headwear|circlet|crown|tiara|\bhat\b|\bcap\b|mask|goggles|visage|insignia|skull"),
    ("Armor", r"armor|chest|breastplate|robes|vestments|plate\b|cuirass|leafguard|rags|outfit|mantle|apron|ribcage|dreadplate|leather|hide"),
    ("Shields", r"shield|buckler|defender|aegis|bulwark|fortress|protector|guardian"),
    ("Rings", r"\bring\b|\bband\b|signet|seal of|gift of|ruby|opal$|energy band"),
    ("Amulets", r"necklace|amulet|pendant|talisman|favor|mark of|totem|eye$|gift$|charm"),
    ("Weapons", r"sword|blade|axe|hammer|mace|dagger|staff|wand|bow|cleaver|club|flail|lance|javelin|rapier|shiv|kris|"
                r"scythe|scepter|warclub|knife|knives|conqueror|judgment|flame$|glaive|quiver|pickaxe|might|jordan|might$|"
                r"kingbreaker|daybreaker|deathwhisper|nightfall|razorice|ravage|plaguewrought|essencium|gravelight|selene|"
                r"soulstealer|zapper|shooter|giantcrusher|screecher|spellblade|reach|edge"),
]


def rows():
    return [line.split("\t") for line in TSV.read_text(encoding="utf-8").splitlines() if line and line[0] != "#"]


def import_index(path):
    objects = json.loads(Path(path).read_text(encoding="utf-8"))["objects"]
    out = ["# id\tkind\tname -- generated by patch3_catalog.py --import; source and licence: see there"]
    for code, o in sorted(objects.items(), key=lambda kv: (kv[1]["kind"], kv[0])):
        if o["kind"] in ("unit", "ability", "item") and o["sets"] and not any("tft" in s for s in o["sets"]):
            out.append(f"{code}\t{o['kind']}\t{o.get('name') or '?'}")
    TSV.write_text("\n".join(out) + "\n", encoding="utf-8")


def write_json(folder, code, base, mods):
    path = MAP / folder / f"{code}.json"
    path.parent.mkdir(exist_ok=True)
    path.write_text(json.dumps({"OldId": base, "NewId": code, "Unk": [0], "Modifications": mods}, indent=2,
                               ensure_ascii=False), encoding="utf-8")


def main(args):
    if args[:1] == ["--import"]:
        import_index(args[1])
    data = rows()
    known = {r[0]: r for r in data}
    taken = {p.stem.lower() for f in ("UnitData", "AbilityData", "ItemData", "UpgradeData", "BuffData", "DoodadData", "DestructableData") for p in (MAP / f).glob("*.json")}
    for old in (MAP / "UnitData.patch3").glob("*.json"):
        old.unlink()
    for old in (MAP / "AbilityData.patch3").glob("AZ4*.json"):
        old.unlink()

    digits = "0123456789abcdefghijklmnopqrstuvwxyz"
    n = 0
    used = set()
    for hero, (base, title, name, inventory, spells) in HEROES.items():
        assert hero.lower() not in taken, hero
        ids = []
        for source, key, extra in spells:
            code = "AZ4" + digits[n]  # AZr? until 0.88.3: AZrf is a buff of ours; a digit has no lower-case twin
            n += 1
            assert code.lower() not in taken, code
            used.add(source)
            x, y = KEYS[key]
            slot = len(ids)
            write_json("AbilityData.patch3", code, source, [
                field("ahky", key, TEXT), field("abpx", x), field("abpy", y),
                field("arhk", key, TEXT), field("arpx", slot % 4), field("arpy", slot // 4)] + extra)
            ids.append(code)
        mods = [field("unam", title, TEXT), field("upro", name, TEXT), field("upru", 1), field("uabi", inventory, TEXT),
                field("ufoo", 0), field("upri", 16)]
        if ids:
            mods.insert(3, field("uhab", ",".join(ids), TEXT))
        write_json("UnitData.patch3", hero, base, mods)
    # the shop: an old base, so it exists in every 3.0 build even if the game refuses the 3.0 data (-testkit 30)
    write_json("UnitData.patch3", "nZt9", "nmrk", [
        field("unam", "Patch 3.0 item shop", TEXT), field("uabi", "Aneu,Asid,Apit,Avul", TEXT), field("umki", "", TEXT),
        field("usei", "", TEXT), field("upat", "", TEXT), field("ubpx", 0), field("ubpy", 0), field("usca", 0.6, 1)])

    # every plain hero spell of the campaign must be on one test hero (the numbered ids are talent versions)
    missing = [r for r in data if r[1] == "ability" and re.match(r"A[HU]..$", r[0]) and r[2] != "?" and not
               r[2].startswith("Item") and r[0] not in used and not re.match(r"A[HU].\d$", r[0])]
    print("hero spells on no test hero:", [(r[0], r[2]) for r in missing])

    groups = {name: [] for name, _ in SHOPS}
    groups["Trinkets"], groups["Other"] = [], []
    for code, kind, name in data:
        if kind != "item":
            continue
        low = name.lower()
        found = next((g for g, rx in SHOPS if re.search(rx, low)), None) if code[0] == "e" else "Other"
        groups[found or "Trinkets"].append((name, code))
    shops, titles, comments = [], [], []
    for g, items in groups.items():
        items.sort()
        pages = [items[i:i + 11] for i in range(0, len(items), 11)]
        for i, page in enumerate(pages):
            shops.append([be(c) for _, c in page])
            titles.append(f"{g} {i + 1}" if len(pages) > 1 else g)
            comments.append(", ".join(c for _, c in page))
    units = [r[0] for r in data if r[1] == "unit" and r[0] not in SKIP_UNITS]
    heroes = [u for u in units if u[0].isupper()] + ["Npal"]
    normal = [u for u in units if not u[0].isupper()]
    casts = ["Afab", "Afhs", "Afuf", "Abdf", "Almf", "Asic", "Apbw", "Atbd", "Atkj", "Asdi", "Asea", "Asfs", "Asif",
             "Assb", "ALmt", "Aacr", "Atff", "Aesq"]
    for c in casts:
        assert c in known, c

    def arr(name, codes):
        return f"    internal static int[] {name} =\n    {{\n" + "\n".join(
            "      " + " ".join(f"{be(c)}," for c in codes[i:i + 6]) + " // " + " ".join(codes[i:i + 6])
            for i in range(0, len(codes), 6)) + "\n    };\n"

    text = ["// <auto-generated> tools/shattered-legacies/content/patch3_catalog.py -- do not edit </auto-generated>",
            "namespace WarcraftLegacies.Source.ShatteredLegacies.Testing", "{",
            "  // 0.88.3: what \"-testkit 30 ...\" creates; the objects exist only in a map built with --variant patch3",
            "  internal static class Patch3Catalog", "  {",
            arr("Heroes", heroes), arr("Units", normal), arr("Themes", [h for h in HEROES if h[:3] in ("UZt",)]),
            arr("Explorers", [h for h in HEROES if h[:3] == "HZt"]), arr("UnitSpells", casts),
            "    internal static string[] ShopNames =\n    {\n" + "\n".join(f'      "{t}",' for t in titles) + "\n    };\n",
            "    internal static int[][] Shops =\n    {\n" + "\n".join(
                f"      new[] {{ {', '.join(map(str, s))} }}, // {t}: {c}" for s, t, c in zip(shops, titles, comments))
            + "\n    };", "  }", "}", ""]
    CS.write_text("\n".join(text), encoding="utf-8")
    print(f"{len(heroes)} heroes, {len(normal)} units, {n} spell copies, {len(shops)} shops, "
          f"{sum(map(len, shops))} items: " + ", ".join(f"{g} {len(i)}" for g, i in groups.items()))


if __name__ == "__main__":
    main(sys.argv[1:])
