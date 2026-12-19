"""0.83.1 (maintainer's 0.83.0 playtest): object data fixes.

Usage (repo root):  python3 tools/shattered-legacies/content/content_0831.py   (idempotent)

Writes:
  oZs1 / oZs2 (Atal'Dazar, Kaja'mite Works): no pathing texture (upat "") -- like the doodads they replace, so
      CreateUnit does not push them off their spot (RecallCapitalsEvent.cs)
  hZk1 (Kezan Oil Supply): also trains the Kezan Builder (oZke) -- a Kezan fallback without a builder had no way to
      get one
  AZo2 (Fountain of Blood, info only; base ACrk like AZsa): what the Fountain of Blood does; added to nbfl (WL's
      Fountain of Blood unit)
  AZq7 (Bribe): the tooltip names demi-heroes and tax mules as not bribable (KezanEnterpriseBribe.cs)
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from content_088 import s, n, load, write, MAP, BTN  # noqa: E402

FOUNTAIN_TIP = (
    "The spring Mannoroth's blood poisoned. Neutral Hostile until someone brings it down and takes it.|n"
    "|cffffcc00Fel Horde:|r a hero who drinks here gives every Fel Horde unit +4 attack damage (The Blood of "
    "Mannoroth). Afterwards, a hero who channels here for 3 minutes raises Mannoroth for the Fel Horde (Awaken the "
    "Destroyer).|n"
    "|cffffcc00Warsong:|r holding the fountain completes The Blood of Mannoroth.|n"
    "|cffffcc00Orcish Horde:|r Grom, near the fountain, can slay Mannoroth here to break the blood pact."
)

BRIBE_TIP = ("Pays 10 times the target enemy unit's gold cost to buy its allegiance permanently. Cannot target heroes, "
             "demi-heroes, tax mules, structures, summons, or illusions.|n|n|cffffcc00Cooldown:|r 25 seconds.")


def edit_ability(aid, mods):
    edit_unit(aid, mods, "ability", "AbilityData")


def edit_unit(uid, mods, kind="unit", folder="UnitData"):
    path = os.path.join(MAP, folder, uid + ".json")
    had_bom = open(path, "rb").read(3) == b"\xef\xbb\xbf"
    d = load(kind, uid)
    out_mods = list(d["Modifications"])
    for m in mods:  # in place, so the file's order stays (merged() would move the field to the end)
        key = (m["Id"], m.get("Level"))
        idx = next((i for i, o in enumerate(out_mods) if (o["Id"], o.get("Level")) == key), -1)
        if idx >= 0:
            out_mods[idx] = dict(out_mods[idx], Value=m["Value"])
        else:
            out_mods.append(m)
    out = dict(d)  # the file's key order
    out["Modifications"] = out_mods
    with open(path, "w", encoding="utf-8-sig" if had_bom else "utf-8", newline="\n") as f:
        f.write(json.dumps(out, indent=2, ensure_ascii=False))


def append_list(uid, fid, code):
    d = load("unit", uid)
    cur = next((m["Value"] for m in d["Modifications"] if m["Id"] == fid), "")
    parts = [p for p in str(cur).split(",") if p]
    if code not in parts:
        parts.append(code)
    edit_unit(uid, [s(fid, ",".join(parts))])


def main():
    edit_unit("oZs1", [s("upat", "")])
    edit_unit("oZs2", [s("upat", "")])
    append_list("hZk1", "utra", "oZke")
    write("ability", "AZo2", "ACrk", [
        s("aart", BTN + "BTNPitLord.blp"), n("abpx", 0), n("abpy", 2),
        s("anam", "Fountain of Blood"), s("ansf", "(info)"),
        s("atp1", "Fountain of Blood", 1),
        s("aub1", FOUNTAIN_TIP, 1),
    ])
    append_list("nbfl", "uabi", "AZo2")
    edit_ability("AZq7", [s("aub1", BRIBE_TIP, 1)])
    print("content_0831: oZs1/oZs2 upat, hZk1 trains oZke, AZo2 on nbfl, AZq7 tooltip")
    return 0


if __name__ == "__main__":
    sys.exit(main())
