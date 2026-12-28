"""The map data of the food rule (0.80.5, TODO C4; the rule itself: ShatteredLegacies/Rules/FoodCap.cs).

  * Heroes cost no food: every hero (a unit id starting with a capital letter -- WC3's own hero rule) in
    mapdata/WarcraftLegacies/UnitData gets "ufoo" = 0.
  * Every control point's tooltip names the rule for players: the older texts become CP_TEXT.

  python3 tools/shattered-legacies/content/food_rules.py           apply (idempotent)
  python3 tools/shattered-legacies/content/food_rules.py --check   fail if a hero costs food or a CP has the old text

Run from the repo root -- and after every generator that writes hero files (import_24p.py, forsaken_heroes.py, the
faction scripts): they write a hero without "ufoo". Edits are textual, so the files keep their formatting.
Keep CP_TEXT in step with FoodCap.Base / PerCp.
"""
import glob
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
UNITS = os.path.join(ROOT, "mapdata", "WarcraftLegacies", "UnitData")
OLD_CP_TEXTS = (  # WL's own, then ours before 0.88.3
    "|cffffcc00Provides +3 food while held.|r",
    "|cffffcc00Provides +3 food while held, and raises your food cap by 5.|r|nFood cap: 50 + 5 per control "
    "point you hold, at most your faction's food maximum. Farms and other food buildings still provide the "
    "food -- up to that cap.")
CP_TEXT = ("|cffffcc00Provides +3 food while held, and raises your food cap by 4.|r|nFood cap: 60 + 4 per control "
           "point you hold, at most your faction's food maximum (bots: less, depending on their difficulty). Farms and "
           "other food buildings still provide the food -- up to that cap.")


def mods(data):
    return {m["Id"]: m.get("Value") for m in data.get("Modifications", [])}


def set_food_zero(text):
    """the file's text with "ufoo" = 0 (replaced or added before the end of the Modifications array)"""
    if re.search(r'"Id": "ufoo",', text):
        return re.sub(r'("Id": "ufoo",\s*(?:"Type": \d+,\s*)?"Value": )-?[\d.]+', r"\g<1>0", text, count=1)
    start = text.index('"Modifications": [')
    end = text.index("\n  ]", start)
    block = text[start:end]
    entry = '\n    {\n      "Id": "ufoo",\n      "Value": 0\n    }'
    if block.rstrip().endswith("["):
        return text[:end] + entry + text[end:]
    return text[:end] + "," + entry + text[end:]


def main(argv):
    check = "--check" in argv
    problems, heroes, cps = [], 0, 0
    unit_paths = sorted(glob.glob(os.path.join(UNITS, "*.json"))) + sorted(glob.glob(os.path.join(UNITS + ".patch3", "*.json")))
    for path in unit_paths:
        code = os.path.basename(path)[:-5]
        raw = open(path, encoding="utf-8").read()
        text = raw
        data = json.loads(text)
        m = mods(data)
        if code[0].isupper() and m.get("ufoo") != 0:
            heroes += 1
            if check:
                problems.append(f"{code}: hero costs food ({m.get('ufoo', 'stock')})")
            else:
                text = set_food_zero(text)
        if m.get("utub") in OLD_CP_TEXTS:
            cps += 1
            if check:
                problems.append(f"{code}: CP tooltip without the food cap rule")
            else:
                text = text.replace(json.dumps(m["utub"], ensure_ascii=False), json.dumps(CP_TEXT, ensure_ascii=False))
        if text != raw:
            json.loads(text)  # still valid
            with open(path, "w", encoding="utf-8", newline="\n") as f:
                f.write(text)
    for p in problems:
        print("ERROR: " + p)
    print(f"food rules: {heroes} hero(es) {'with food' if check else 'set to 0 food'}, {cps} CP tooltip(s) "
          f"{'old' if check else 'rewritten'}.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
