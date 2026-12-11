"""0.82.0: new and updated map objects. Idempotent: safe to re-run.

- C12 (Imperial Tax):
  - ReplacementTaxMule (nZu0, cloned from nZg0): 100 gold, 0 food, 2 s build time; added to Stormwind Keep (h00X)
    and Castle (h06N).
  - Removes the 10 preplaced LTrc rocks inside Regions.BridgeAmbient (Thandol Span) from Doodads/*.json so no rocks
    exist at minute 0; ThandolBridge.Seal places gapless rocks only on truce.
- N14 (Forsaken at Vengeance Landing):
  - VengeanceLanding (hZu0, cloned from hZf0 Dark Mansion): unique starting HQ in Howling Fjord that trains Acolytes
    (uZf1) and supplies 10 food; stays indestructible while the Forsaken do not own the Undercity.
- N10 (Twilight's Hammer — The Hour of Madness):
  - WhisperingObelisk (oZu0, base owtw with Ny'alotha Obelisk model): limit 3, built by Twilight Cultists (oZwe);
    build and charge 3 (by sacrifice at Deepholm's circle or holding a CP for 5 turns) to unlock The Hour of Madness.

Writes map data (UnitData, Doodads) and src/.../ShatteredLegacies/Events/Objects0820.g.cs.
Ids: ?Zu? -- kept in content_0820_ids.json.
"""
import json
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, r, real, merged, load, write, MAP, BTN, SEQ, KIND_DIR  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Events", "Objects0820.g.cs")
IDS = os.path.join(HERE, "content_0820_ids.json")

THANDOL_DOODADS = [
    "15360_0.json",
    "15360_1024.json",
    "15872_0.json",
    "15872_1024.json",
]
LTRC_LE = struct.unpack("<I", b"LTrc")[0]


class Ids:
    def __init__(self):
        self.ids = json.load(open(IDS, encoding="utf-8")) if os.path.exists(IDS) else {}
        self.used = []

    def get(self, name, first, kind):
        if name not in self.ids:
            taken = {f[:4].lower() for d in KIND_DIR.values() for f in os.listdir(os.path.join(MAP, d))}
            taken |= {v.lower() for v in self.ids.values()}
            self.ids[name] = next(first + "Zu" + c for c in SEQ if (first + "Zu" + c).lower() not in taken)
        self.used.append((name, self.ids[name], kind))
        return self.ids[name]

    def save(self):
        with open(IDS, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(self.ids, indent=2, sort_keys=True) + "\n")


def edit_unit_preserve_bom(uid, mods):
    path = os.path.join(MAP, "UnitData", uid + ".json")
    raw = open(path, "rb").read()
    has_bom = raw.startswith(b"\xef\xbb\xbf")
    d = json.loads(raw.decode("utf-8-sig"))
    d["Modifications"] = merged(d["Modifications"], mods)
    enc = "utf-8-sig" if has_bom else "utf-8"
    with open(path, "w", encoding=enc, newline="\r\n" if b"\r\n" in raw else "\n") as f:
        json.dump(d, f, indent=2)
        if raw.endswith(b"\n"):
            f.write("\n")


def append_csv_field(uid, field, item):
    d = load("unit", uid)
    cur = next((m["Value"] for m in d["Modifications"] if m["Id"] == field), "")
    vals = [x for x in str(cur).split(",") if x]
    if item not in vals:
        vals.append(item)
    edit_unit_preserve_bom(uid, [s(field, ",".join(vals))])


def remove_thandol_bridge_rocks():
    removed = 0
    for name in THANDOL_DOODADS:
        path = os.path.join(MAP, "Doodads", name)
        if not os.path.exists(path):
            continue
        raw = open(path, "rb").read()
        has_bom = raw.startswith(b"\xef\xbb\xbf")
        items = json.loads(raw.decode("utf-8-sig"))
        kept = []
        for o in items:
            pos = o.get("Position", {})
            x, y = pos.get("X", 0), pos.get("Y", 0)
            if o.get("TypeId") == LTRC_LE and 15232 <= x <= 17856 and -512 <= y <= 896:
                removed += 1
                continue
            kept.append(o)
        if len(kept) != len(items):
            enc = "utf-8-sig" if has_bom else "utf-8"
            with open(path, "w", encoding=enc, newline="\r\n" if b"\r\n" in raw else "\n") as f:
                json.dump(kept, f, indent=2)
                if raw.endswith(b"\n"):
                    f.write("\n")
    return removed


def main():
    I = Ids()

    # ---------------------------------------------------------------- C12: Replacement Tax Mule
    mule = I.get("ReplacementTaxMule", "n", "unit")
    base_mule = load("unit", "nZg0")
    write("unit", mule, base_mule["OldId"], merged(base_mule["Modifications"], [
        s("unam", "Replacement Tax Mule"),
        s("unsf", "(Great Alliance)"),
        n("ugol", 100),
        n("ulum", 0),
        n("ufoo", 0),
        n("ubld", 2),
        n("ubpx", 3),
        n("ubpy", 0),
        s("uhot", "M"),
        s("utip", "Send Replacement Tax |cffffcc00M|rule"),
        s("utub", "Dispatches a replacement Imperial Tax Mule (100 gold) toward Dalaran for the current 10-minute "
                  "delivery window. Available only up to the number of mules still missing."),
    ]))
    append_csv_field("h00X", "utra", mule)  # Stormwind Keep
    append_csv_field("h06N", "utra", mule)  # Stormwind Castle

    removed_rocks = remove_thandol_bridge_rocks()

    # ---------------------------------------------------------------- N14: Vengeance Landing HQ (Forsaken)
    vl = I.get("VengeanceLanding", "h", "unit")
    base_vl = load("unit", "hZf0")
    write("unit", vl, base_vl["OldId"], merged(base_vl["Modifications"], [
        s("unam", "Vengeance Landing"),
        s("unsf", "(Forsaken HQ)"),
        s("utra", "uZf1"),
        s("uupt", ""),
        n("ufma", 10),
        n("uhpm", 5500),
        s("upat", "PathTextures\\8x8SimpleSolid.tga"),
        s("upap", "unwalkable"),
        s("utip", "Vengeance Landing"),
        s("utub", "The Forsaken landing base in the Howling Fjord. Indestructible while the Forsaken do not hold "
                  "the Undercity. Trains Acolytes."),
    ]))

    # ---------------------------------------------------------------- N10: Whispering Obelisk (Twilight's Hammer)
    obelisk = I.get("WhisperingObelisk", "o", "unit")
    write("unit", obelisk, "owtw", [
        s("unam", "Whispering Obelisk"),
        s("unsf", "(Twilight's Hammer)"),
        s("umdl", "war3mapImported\\Building_NyAlothaObeliskFix.mdl"),
        s("uico", BTN + "BTNIceCrownObelisk.blp"),
        real("usca", 1.1),
        n("ugol", 150),
        n("ulum", 0),
        n("ubld", 35),
        n("uhpm", 1200),
        n("udef", 4),
        n("uaen", 0),
        s("uabi", ""),
        s("ureq", ""),
        s("upat", "PathTextures\\4x4SimpleSolid.tga"),
        s("upap", "unwalkable"),
        n("ubpx", 3),
        n("ubpy", 1),
        s("uhot", "O"),
        s("utip", "Build Whispering |cffffcc00O|rbelisk"),
        s("utub", "A dark monolith of the Old Gods (at most 3). Each obelisk charges by sacrifice at Deepholm's "
                  "ritual circle or by holding a control point for 5 turns. Three charged obelisks, Grim Batol, and "
                  "an awakened Deathwing unlock The Hour of Madness at the Hourglass of Fate."),
    ])
    append_csv_field("oZwe", "ubui", obelisk)  # Twilight Cultist

    I.save()
    lines = [
        "// <auto-generated> tools/shattered-legacies/content/content_0820.py. Do not edit. </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Events",
        "{",
        "  internal static class Objects0820",
        "  {",
    ]
    for name, oid, _ in I.used:
        lines.append(f"    internal const int {name} = {int.from_bytes(oid.encode('latin1'), 'big')}; // {oid}")
    lines += ["  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print(f"content_0820: " + ", ".join(f"{name} {oid}" for name, oid, _ in I.used)
          + f" (removed {removed_rocks} Thandol Span bridge rocks)")


if __name__ == "__main__":
    main()
