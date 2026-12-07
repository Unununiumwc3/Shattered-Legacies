"""Generates src/WarcraftLegacies.Source/Ai/AiUpgradeReqs.g.cs and checks the bot's free research lists.

The bot's free researches (Ai/AiUpgrades.cs: ByFaction, Extra, MiscAll) are granted with SetPlayerTechResearched,
which skips WC3's requirement check and fires no "research finished" event. This script
  * writes every pool research's requirements per level (map data "greq" / "grqc", else the stock base upgrade's)
    to AiUpgradeReqs.g.cs -- AiTech grants a level only when the requirements of that level and the ones below are
    met (GetPlayerTechCount, like AiBuildPlan.Missing). A requirement that only a script sets (a turn condition
    such as "Turn 6 has passed") is checked there too;
  * fails when ByFaction / Extra holds a research that a quest sets (a research a quest class names and no building
    offers: "Quest Completed: ...", a quest reward), asks for (ObjectiveResearch -- a free one would block the
    quest: no event, and it cannot be researched again) or gates (a requirement that a quest sets), or one that is
    also an event research / never granted (the pool skips those). MiscAll goes to every bot: a research a quest
    asks for must be in NeverGrantTo for that quest's faction (folder Factions/<folder> -> its *Faction.cs name).
    AiUpgrades.Events orders such researches through WC3, which checks the requirements and fires the event.

  python3 tools/shattered-legacies/ai/gen_upgrade_reqs.py           write the file, report problems
  python3 tools/shattered-legacies/ai/gen_upgrade_reqs.py --check   fail if the file is stale or a list is wrong
Run from the repo root. Needs mapdata/WarcraftLegacies/UpgradeData and UnitData, src/War3Api.Object, the quest
classes under src/WarcraftLegacies.Source and WarcraftLegacies.Shared/*.g.cs.

Notes (no failure): a requirement set by script; a requirement that does not exist (never granted); a level the
map does not set whose stock data is unknown -- the generated War3Api loader holds the stock requirement of level 1
only, so such a level (e.g. Rnsw level 2) is treated as having no requirement of its own.
"""
import glob
import json
import os
import re
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import unit_scan as us  # noqa: E402

ROOT = us.ROOT
SOURCE = os.path.join(us.SRC, "WarcraftLegacies.Source")
AI_UPGRADES = os.path.join(SOURCE, "Ai", "AiUpgrades.cs")
OUT = os.path.join(SOURCE, "Ai", "AiUpgradeReqs.g.cs")
UPGRADES = os.path.join(ROOT, "mapdata", "WarcraftLegacies", "UpgradeData")
STOCK = os.path.join(us.SRC, "War3Api.Object", "Generated", "1.36.0.20257")
MAX_LEVEL = 3  # AiTech.TechStepsFor grants levels 1-3


def code(v):
    return struct.pack(">I", v & 0xFFFFFFFF).decode("latin1")


def be(c):
    return struct.unpack(">i", c.encode("latin1"))[0]


def split(v):
    return [x.strip() for x in str(v or "").split(",") if len(x.strip()) == 4]


def list_block(src, name):
    start = src.index(name)
    return src[start:src.index("\n  };", start)]


def read_pools():
    """(research -> [(list, faction, comment)], max levels, event ids, never-grant ids, never-grant per faction)"""
    src = open(AI_UPGRADES, encoding="utf-8-sig").read()
    pool = {}
    for name in ("ByFaction", "Extra"):
        block = list_block(src, "Dictionary<string, List<int>> " + name)
        for fac, body in re.findall(r'\{ "([^"]+)", new List<int>\s*\{(.*?)\}\s*\}', block, re.S):
            for value, comment in re.findall(r"(-?\d+), // (.*)", body):
                pool.setdefault(code(int(value)), []).append((name, fac, comment.strip()))
    for value, comment in re.findall(r"(-?\d+), // (.*)", list_block(src, "List<int> MiscAll")):
        pool.setdefault(code(int(value)), []).append(("MiscAll", "*", comment.strip()))
    max_block = list_block(src, "Dictionary<int, int> MaxLevel")
    levels = {code(int(k)): int(v) for k, v in re.findall(r"\{ (-?\d+), (\d+) \}", max_block)}
    event_block = list_block(src, "List<EventResearch> Events")
    events = {code(int(v)) for v in re.findall(r"new EventResearch\((-?\d+),", event_block)}
    consts = us.load_consts()
    for name in re.findall(r"new EventResearch\((UPGRADE_\w+),", event_block):
        events.add(code(consts[name]))
    never = {code(int(v)) for v in re.findall(r"(-?\d+), //", list_block(src, "HashSet<int> NeverGrant ="))}
    never_to = {}
    for fac, body in re.findall(r'\{ "([^"]+)", new HashSet<int>\s*\{(.*?)\}\s*\}',
                                list_block(src, "Dictionary<string, HashSet<int>> NeverGrantTo"), re.S):
        never_to[fac] = {code(int(v)) for v in re.findall(r"(-?\d+),", body)}
    return pool, levels, events, never, never_to


def stock_tables():
    """stock upgrades: code -> (levels, level-1 requirements); stock units: code -> researches"""
    enum = open(os.path.join(STOCK, "Enums", "UpgradeType.cs")).read()
    names = {n: int(v).to_bytes(4, "little").decode("latin1")
             for n, v in re.findall(r"^\s*(\w+) = (\d+),?", enum, re.M)}
    upgrades = {}
    loader = open(os.path.join(STOCK, "UpgradeLoader.cs")).read()
    for name, body in re.findall(r"new Upgrade\(UpgradeType\.(\w+), db\);(.*?)return upgrade;", loader, re.S):
        lv = re.search(r"upgrade\.StatsLevels = (\d+);", body)
        req = re.search(r'upgrade\.TechtreeRequirementsRaw\[1\] = "(.*?)";', body)
        cnt = re.search(r'upgrade\.TechtreeRequirementsLevelsRaw\[1\] = "(.*?)";', body)
        upgrades[names[name]] = (int(lv.group(1)) if lv else 1, req.group(1) if req else "",
                                 cnt.group(1) if cnt else "")
    enum = open(os.path.join(STOCK, "Enums", "UnitType.cs")).read()
    names = {n: int(v).to_bytes(4, "little").decode("latin1")
             for n, v in re.findall(r"^\s*(\w+) = (\d+),?", enum, re.M)}
    units = {}
    loader = open(os.path.join(STOCK, "UnitLoader.cs")).read()
    for name, body in re.findall(r"var unit = new Unit\(UnitType\.(\w+), db\);(.*?)return unit;", loader, re.S):
        res = re.search(r'unit\.TechtreeResearchesAvailableRaw = "(.*?)";', body)
        units[names[name]] = split(res.group(1)) if res else []
    return upgrades, units


def map_upgrade(c):
    path = os.path.join(UPGRADES, c + ".json")
    if not os.path.exists(path):
        return None, {}
    data = json.load(open(path, encoding="utf-8-sig"))
    return data.get("OldId"), {(m["Id"], m.get("Level", 0)): m.get("Value") for m in data["Modifications"]}


def researchable(stock_units):
    """every research some unit type offers (map value, else the stock base's)"""
    out = set()
    for path in glob.glob(os.path.join(us.MAP, "*.json")):
        data = us.udata(os.path.basename(path)[:-5])
        if "ures" in data:
            out |= set(split(data["ures"]))
        else:
            out |= set(stock_units.get(data.get("_base") or "", []))
    for c, res in stock_units.items():
        if not os.path.exists(os.path.join(us.MAP, c + ".json")):
            out |= set(res)
    return out


def faction_folders():
    """Factions/<folder> -> faction name (the base("...") of the folder's *Faction.cs)"""
    out = {}
    for path in glob.glob(os.path.join(SOURCE, "Factions", "*", "*Faction.cs")):
        match = re.search(r'base\(\s*"([^"]+)"', open(path, encoding="utf-8-sig").read())
        if match:
            out.setdefault(os.path.basename(os.path.dirname(path)), match.group(1))
    return out


def quest_researches(consts):
    """(research code -> {faction: file} for every research a quest class names -- its marker, a reward, an objective,
    an unlocked limit; research code -> {faction: file} for the researches a quest objective asks for). Faction "*" =
    a quest outside Factions/<folder>."""
    folders = faction_folders()
    named, objectives = {}, {}
    for path in glob.glob(os.path.join(SOURCE, "**", "*.cs"), recursive=True):
        text = open(path, encoding="utf-8-sig").read()
        if not re.search(r":\s*QuestData\b", text):
            continue
        rel = os.path.relpath(path, SOURCE)
        parts = rel.split(os.sep)
        faction = folders.get(parts[1], "*") if parts[0] == "Factions" and len(parts) > 2 else "*"
        local = {n: v for n, v in re.findall(r"\bconst int (\w+) = (UPGRADE_\w+);", text)}
        for n in re.findall(r"\b(UPGRADE_\w+)", text) + re.findall(r'FourCC\("(R\w{3})"\)', text):
            c = code(consts[n]) if n in consts else n if len(n) == 4 else None
            if c:
                named.setdefault(c, {}).setdefault(faction, rel)
        for n in re.findall(r"ObjectiveResearch\(\s*(\w+)", text):
            n = local.get(n, n)
            if n in consts:
                objectives.setdefault(code(consts[n]), {}).setdefault(faction, rel)
    return named, objectives


def is_upgrade(c, stock_upgrades):
    return c in stock_upgrades or os.path.exists(os.path.join(UPGRADES, c + ".json"))


def is_unit(c, stock_units):
    return c in stock_units or os.path.exists(os.path.join(us.MAP, c + ".json"))


def describe(table, c, what):
    return what + " (" + ", ".join(sorted(set(table[c].values()))) + ")"


def analyse():
    pool, max_levels, events, never, never_to = read_pools()
    stock_upgrades, stock_units = stock_tables()
    offered = researchable(stock_units)
    named, objectives = quest_researches(us.load_consts())

    def marker(r):  # set by a quest's script only: "Quest Completed: ...", a quest reward, a quest condition
        return r in named and r not in offered

    tables = {lv: {} for lv in range(1, MAX_LEVEL + 1)}
    errors, notes = [], []
    for c in sorted(pool):
        where = ", ".join(sorted({f"{lst} {fac}" for lst, fac, _ in pool[c]}))
        label = f"{c} {pool[c][0][2]} [{where}]"
        shared = all(lst == "MiscAll" for lst, _, _ in pool[c])
        if not shared and (c in events or c in never):  # MiscAll is not filtered by Events / NeverGrant
            errors.append(f"{label}: in Events / NeverGrant -- the pool skips it; remove it from the list")
            continue
        if marker(c):
            errors.append(f"{label}: {describe(named, c, 'set by a quest')} -- remove it from the list")
            continue
        if c in objectives:
            if not shared:
                errors.append(f"{label}: {describe(objectives, c, 'a quest objective')} -- remove it from the list")
                continue
            # MiscAll goes to every bot: exclude the factions whose quests ask for it (NeverGrantTo)
            missing = sorted(f for f in objectives[c] if c not in never_to.get(f, set()))
            if missing:
                errors.append(f"{label}: {describe(objectives, c, 'a quest objective')} -- add it to NeverGrantTo for "
                              + ", ".join(missing))
        base, data = map_upgrade(c)
        stock = stock_upgrades.get(base or c, (1, "", ""))
        top = max_levels.get(c, 1)
        for lv in range(1, top + 1):
            if ("greq", lv) in data:
                reqs, counts = split(data[("greq", lv)]), str(data.get(("grqc", lv)) or "").split(",")
            elif lv == 1:
                reqs, counts = split(stock[1]), str(stock[2]).split(",")
            else:
                if lv <= stock[0]:
                    notes.append(f"{label}: stock level {lv} of {base or c} unknown -- no requirement assumed")
                reqs, counts = [], []
            entries = []
            for i, r in enumerate(reqs):
                count = int(counts[i]) if i < len(counts) and counts[i].strip().isdigit() else 1
                if marker(r):
                    errors.append(f"{label}: level {lv} needs {r}, {describe(named, r, 'set by a quest')}"
                                  " -- remove it from the list")
                elif is_upgrade(r, stock_upgrades):
                    if r not in offered:
                        notes.append(f"{label}: level {lv} needs {r}, a condition set by script -- checked at runtime")
                elif not is_unit(r, stock_units):
                    notes.append(f"{label}: level {lv} needs {r}, which does not exist -- never granted")
                entries.extend([r] * max(1, count))
            if entries:
                tables[lv][c] = entries
    return tables, errors, notes


def render(tables):
    lines = ["// <auto-generated>",
             "// Requirements of the bot's free researches (AiUpgrades ByFaction / Extra / MiscAll), per level,",
             "// from the map's upgrade data (else the stock base upgrade's).",
             "// A research id repeated N times = N units or level N.",
             "// DO NOT EDIT -- change tools/shattered-legacies/ai/gen_upgrade_reqs.py and re-run it.",
             "// </auto-generated>",
             "using System.Collections.Generic;",
             "",
             "namespace WarcraftLegacies.Source.Ai",
             "{",
             "  internal static class AiUpgradeReqs",
             "  {"]
    blocks = []
    for lv in sorted(tables):
        rows = [f"    // level {lv}", f"    internal static readonly Dictionary<int, int[]> Level{lv} = new()", "    {"]
        for c in sorted(tables[lv]):
            reqs = tables[lv][c]
            values = ", ".join(str(be(r)) for r in reqs)
            rows.append(f"      {{ {be(c)}, new[] {{ {values} }} }}, // {c}: {' '.join(reqs)}")
        rows.append("    };")
        blocks.append("\n".join(rows))
    return "\n".join(lines) + "\n" + "\n\n".join(blocks) + "\n  }\n}\n"


def main(argv):
    if not os.path.isdir(UPGRADES) or not os.path.isdir(us.MAP):
        raise SystemExit("Include mapdata/WarcraftLegacies/UpgradeData and UnitData in the checkout")
    tables, errors, notes = analyse()
    text = render(tables)
    for n in notes:
        print("note: " + n)
    for e in errors:
        print("ERROR: " + e)
    if "--check" in argv:
        current = open(OUT, encoding="utf-8").read() if os.path.exists(OUT) else ""
        if current != text:
            errors.append("stale")
            print("ERROR: " + os.path.relpath(OUT, ROOT) + " is stale -- re-run gen_upgrade_reqs.py")
    else:
        with open(OUT, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    count = sum(len(t) for t in tables.values())
    print(f"{count} research levels with requirements, {len(errors)} error(s).")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
