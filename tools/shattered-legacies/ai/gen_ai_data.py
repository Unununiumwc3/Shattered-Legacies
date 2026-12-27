"""Generates src/WarcraftLegacies.Source/Ai/AiData.g.cs -- hard-coded tables the bot AI reads at runtime:
  Trains       building type -> the unit types it trains (faction units with a category; no heroes, builders, ships)
  AltarHeroes  altar type    -> the hero types it trains
  Requires     unit/hero type -> its requirements ("ureq": researches like "Quest completed: X" or building types)
  HeroSkills   hero type     -> its skills in learning order: auras/passives first, then the rest in map order,
                                the attribute bonus (Aamk) last. 0.83.3: every hero of the map with skills (SL part)
Sources: WL's FactionObjectLimits/*ObjectInfo.cs (who owns what, categories) and mapdata UnitData/AbilityData.
At runtime the AI only checks what is possible NOW (requirements met via GetPlayerTechCount, gold).
0.39.10: the bot's file holds WL's factions only. Buildings of Shattered Legacies factions (SL_BUILDINGS, the Kezan
Enterprise) go to src/WarcraftLegacies.Source/ShatteredLegacies/Bot/SlAiData.g.cs -- only the entries they add or
change -- and ShatteredLegacies/Bot/SlBotSetup hands them to the bot (AiApi.AddProductionData). Together: the same
tables as before.
Re-run after every WL update:   python3 tools/shattered-legacies/ai/gen_ai_data.py      (from the repo root)"""
import os, re, struct, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import unit_scan as us

OUT = os.path.join(us.SRC, "WarcraftLegacies.Source", "Ai", "AiData.g.cs")
SL_OUT = os.path.join(us.SRC, "WarcraftLegacies.Source", "ShatteredLegacies", "Bot", "SlAiData.g.cs")
# Shattered Legacies: buildings of timeline factions that belong to no WL faction (The Kezan Enterprise, 0.39.6/0.39.8)
WORKER_BASES = ("opeo", "hpea", "upeo", "ewsp", "uaco", "nmpe")  # stock workers (base ids)
SL_BUILDINGS = ["oZk0", "oZk1", "oZk2", "oZk3", "oZk4", "oZk6", "oZk7", "hZk1", "oZkj",  # Kezan (0.58, 0.59; no dock oZkc)
                "oZq0", "oZq1", "oZq2", "oZq3", "oZq4", "oZq5",  # Refugee Slave Camps (0.60, kezan_objects.py)
                "oZt0", "oZt1", "oZt3", "oZt5", "oZt7", "oZt9",  # the Ashtongue's temples / purified sites (0.63-0.64)
                "h01Z", "oZw0", "oZw1", "oZw2", "oZw3", "oZw4", "oZw6", "oZw7", "hZw1",  # Twilight halls, altar, production, Citadel (0.89)
                "uZf0", "hZf0", "hZf1", "hZf2", "uZf2", "uZf4", "uZf5", "uZf8", "hZf7",  # 0.55 Forsaken (no harbor uZf7)
                "oZm0", "oZm1", "oZm2", "oZm3", "oZm4", "oZm5", "oZm6",  # 0.80.0 Dragonmaw Clan (no dock oZm7)
                "oZx0", "oZx1", "oZx2", "oZx3", "oZx4", "oZx5", "oZx6", "oZx7",  # 0.80.0 Zandalari (no dock oZxc)
                "nZb0", "nZb1", "nZb2", "nZb3", "nZb4", "nZb6", "hZb0", "nZb7", "nZb8", "nZb9",  # 0.84.0 Nazjatar
                "hZi4", "hZi5", "hZi7", "hZi8", "hZi9",  # 0.86.0 Dark Iron (no buildable halls since 0.83.0 I18, no shipyard hZid)
                "hZiy", "oZu2",  # 0.87.0 the Throne of Thaurissan, the Shrine of Ursoc
                "uZe0", "oZc0", "oZs0", "oZs3", "nZd0", "swSS",
                "eZo0", "eZo1", "eZa2", "eZa4",  # 0.84.0 (N61/N64) Satyrs of Satyrnaar + Sulfuron Spire
                "uZo1", "oZoi", "oZoj", "oZxk", "oZxl",  # 0.88.0 Scourge Acherus + Troll regional barracks
                "obar", "obea", "osld", "oalt", "otal", "o02V", "u01N",  # 0.84.0 WL buildings extended with fork units/heroes
                "e00R", "eate", "h07B", "uaod"]  # 0.87.0/0.88.3: EZa0 Maiev, EZa1 Purged Illidan, HZa2 Archaedas, UZaa Lord Marrowgar
ABIL = os.path.join(us.ROOT, "mapdata", "WarcraftLegacies", "AbilityData")
BUILDING_CATS = {"TownHall", "Keep", "Castle", "GilneasManor", "Shipyard", "Lighthouse", "Farm", "Altar", "Specialist",
                 "SiegeWorkshop", "Barracks", "Research", "Magic", "Tower", "Shop", "Teleport", "FlyingBuilding"}
# auras and passives (base ability ids, incl. creep versions) -> learned first
FIRST = {"AHab", "AHad", "AOae", "AEah", "AEar", "AUau", "AUav", "AEev", "AOcr", "AHbh", "AUts", "ACac", "ACav",
         "ACba", "ACat", "ACua", "ACah", "ACae", "ACev", "ACct", "ACbh", "ACvs", "AOr2", "ANic"}
LAST = {"Aamk"}


def be(c):
    return struct.unpack(">I", c.encode("latin1"))[0]


def base_of(a):
    p = os.path.join(ABIL, a + ".json")
    if os.path.exists(p):
        return json.load(open(p, encoding="utf-8-sig")).get("OldId", a)
    return a


def ids(codes):
    return "new[] { " + ", ".join(str(be(c)) for c in codes) + " }"


def build(infos, extra_buildings):
    trains, altars, requires, skills = {}, {}, {}, {}
    owned_units = set()
    for fac, items in infos.items():
        faction_units, faction_heroes, buildings = set(), set(), []
        for const, v, cats in items:
            c = us.code(v)
            if us.is_research(c):
                continue
            if (cats and cats[0] in BUILDING_CATS) or c in us.VANILLA_TRAINS \
                    or (us.udata(c).get("_base") or "") in us.VANILLA_TRAINS:
                buildings.append(c)
            elif us.is_hero(c):
                faction_heroes.add(c)
            elif cats and cats[0] != "Builder":
                faction_units.add(c)
        owned_units |= faction_units | faction_heroes
        for b in buildings:
            t = us.trains(b) or []
            units = [u for u in t if u in faction_units]
            heroes = [u for u in t if u in faction_heroes]
            if units:
                trains.setdefault(b, [])
                trains[b] += [u for u in units if u not in trains[b]]
            if heroes:
                altars.setdefault(b, [])
                altars[b] += [h for h in heroes if h not in altars[b]]
        # 0.83.0 (I12): Tempest Keep (n05X) is rescued by QuestTempestKeep and not in SunfuryObjectInfo; train n0E7
        if fac == "Sunfury" and "n0E7" in faction_units:
            trains.setdefault("n05X", [])
            if "n0E7" not in trains["n05X"]:
                trains["n05X"].append("n0E7")
    # extra buildings (Shattered Legacies factions): their full train lists (no builders or ships), heroes into AltarHeroes
    shipyards = set()
    for fac, items in infos.items():
        for const, v, cats in items:
            if cats and "Shipyard" in cats:
                shipyards.add(us.code(v))
    for b in extra_buildings:
        if b in shipyards:
            continue
        for u in (us.trains(b) or []):
            base = us.udata(u).get("_base") or u
            # 0.60: workers by type too ("peon" in utyp) -- the Forsaken's Acolyte (base uaco) was trained as an army
            # unit (autopilot built workers, 0.59 playtest)
            if base in WORKER_BASES or "peon" in str(us.udata(u).get("utyp") or "").split(","):
                continue
            # Never train ordinary naval ships in bot production tables
            if us.udata(u).get("umvt") == "float" or us.udata(base).get("umvt") == "float":
                continue
            target = altars if (us.is_hero(u) or us.is_hero(base)) else trains
            target.setdefault(b, [])
            if u not in target[b]:
                target[b].append(u)
            owned_units.add(u)
    if extra_buildings:
        owned_units.add("UZwx")  # Deathwing unlocks through the endgame quest, outside an altar.
        owned_units.add("OZd0")  # 0.83.0 (N23): Orgrim Doomhammer (spawned at Blackrock Encampment)
        # 0.79.0: Sylvanas of the Forsaken (forsaken_heroes.py) -- placed by code, never trained: her skills for the
        # bot (she learned nothing before; now two ultimates, no Attribute Bonus in phases 2 and 3)
        owned_units |= {"UZa1", "UZa2", "UZa3"}
        # 0.87.0 (N30/N8): Avatar of Sargeras & Iso'rath (spawned by script, outside an altar)
        owned_units |= {"UZa7", "UZa9"}
    for c in sorted(owned_units):
        r = us.udata(c).get("ureq")
        if isinstance(r, str) and r.strip():
            reqs = [x.strip() for x in r.split(",") if len(x.strip()) == 4]
            if reqs:
                requires[c] = reqs
        if us.is_hero(c):
            h = us.udata(c).get("uhab")
            if isinstance(h, str) and h.strip():
                skills[c] = order_skills(h)

    # 0.83.3: every other hero of the map with skills (fallback and quest heroes nobody trains at an altar: the
    # Defias, Centaur, Ethereals, Aldor and Old God heroes kept all their skill points in the 0.83.1 game and never cast)
    if extra_buildings:
        for f in sorted(os.listdir(us.MAP)):
            c = f[:-5]
            if not f.endswith(".json") or c in skills or not us.is_hero(c):
                continue
            h = us.udata(c).get("uhab")
            if isinstance(h, str) and h.strip():
                skills[c] = order_skills(h)

    return trains, altars, requires, skills


def order_skills(h):
    abil = [a.strip() for a in h.split(",") if len(a.strip()) == 4]
    first = [a for a in abil if base_of(a) in FIRST]
    last = [a for a in abil if base_of(a) in LAST]
    mid = [a for a in abil if a not in first and a not in last]
    return first + mid + last


def block(name, comment, d):
    lines = [f"    // {comment}", f"    internal static readonly Dictionary<int, int[]> {name} = new()", "    {"]
    for k in sorted(d):
        lines.append(f"      {{ {be(k)}, {ids(d[k])} }}, // {k}: {' '.join(d[k])}")
    lines.append("    };")
    return "\n".join(lines)


def render(namespace, cls, header, tables):
    t, a, r, s = tables
    return f"""// <auto-generated>
{header}
// DO NOT EDIT -- change tools/shattered-legacies/ai/gen_ai_data.py and re-run it.
// </auto-generated>
using System.Collections.Generic;

namespace {namespace}
{{
  internal static class {cls}
  {{
""" + "\n\n".join([
        block("Trains", "building type -> unit types it trains (faction units; no heroes, builders, ships)", t),
        block("AltarHeroes", "altar type -> hero types it trains", a),
        block("Requires", "unit/hero type -> requirements (research or unit type; met = GetPlayerTechCount >= 1)", r),
        block("HeroSkills", "hero type -> skills in learning order (auras/passives first, attribute bonus last)", s),
    ]) + "\n  }\n}\n"


def main():
    consts = us.load_consts()
    infos = us.object_infos(consts)
    wl = build(infos, [])
    full = build(infos, SL_BUILDINGS)
    # SL part = what the extra buildings add or change; merged over the bot's tables at runtime it gives `full`
    sl = tuple({k: v for k, v in f.items() if w.get(k) != v} for w, f in zip(wl, full))
    for w, f, d in zip(wl, full, sl):
        merged = dict(w)
        merged.update(d)
        assert merged == f
    out = render("WarcraftLegacies.Source.Ai", "AiData",
                 "// Generated by tools/shattered-legacies/ai/gen_ai_data.py from WL's FactionObjectLimits/*ObjectInfo.cs and the map data\n"
                 "// (UnitData utra / ureq / uhab, AbilityData). WL factions only.", wl)
    sl_out = render("WarcraftLegacies.Source.ShatteredLegacies.Bot", "SlAiData",
                    "// Generated by tools/shattered-legacies/ai/gen_ai_data.py: production data of Shattered Legacies factions (buildings in\n"
                    "// SL_BUILDINGS). Only the entries they add to or change in Ai/AiData.g.cs; merged at setup\n"
                    "// (ShatteredLegacies/Bot/SlBotSetup -> AiApi.AddProductionData).", sl)
    for path, text in ((OUT, out), (SL_OUT, sl_out)):
        open(path, "w", encoding="utf-8", newline="\n").write("\ufeff" + text)
        print(f"wrote {os.path.relpath(path, us.ROOT)}")
    t, a, r, s = full
    print(f"together: {len(t)} buildings, {len(a)} altars, {len(r)} requirement entries, {len(s)} heroes with skills")


if __name__ == "__main__":
    main()
