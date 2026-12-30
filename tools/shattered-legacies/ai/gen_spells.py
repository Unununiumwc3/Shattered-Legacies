"""Generates the bot's spell tables (0.70.0, AiSpells):
  src/WarcraftLegacies.Source/Ai/AiSpells.g.cs                      WL's Channel abilities (class AiSpellData)
  src/WarcraftLegacies.Source/ShatteredLegacies/Bot/SlAiSpells.g.cs  abilities only fork units carry (SlAiSpells;
                                                                    handed to the bot by SlBotSetup -> AiApi.AddSpellData)
  src/WarcraftLegacies.Source/Ai/AiAutocast.g.cs                    0.71.0: every autocast ability units carry and the
                                                                    order that switches it on (AiAutocastData, AUTOCAST)
0.71.0: spell_rules.txt may also list item-based no-target abilities (base AI..., no order string): order "" -> the
bot orders them by their ability id. A point / no-target Channel spell with a stock unit-target order is a PROBLEM.
Why only Channel (ANcl): WC3's computer AI casts abilities by their BASE ability -- a custom spell built on a stock
ability (Storm Bolt, Blizzard, ...) is already cast by the engine. Channel is a dummy the engine never casts; the bot
orders it with the order string from the ability's data (Ncl6, the only order string WC3 lets a map change).

Sources: mapdata AbilityData (Channel data, defaults from WC3 1.36), UnitData (uabi / uhab: who carries what),
WL's FactionObjectLimits (WL units) and the fork's (fork units), the C# source (is a Spell registered for the id?),
War3Api's AbilityLoader (stock order strings: two abilities of one unit with the same order clash), and the reviewed
rules in tools/shattered-legacies/ai/spell_rules.txt (kind, enemy / ally, area -- every carried Channel ability
needs a row; unlisted ones are never cast).

  python3 tools/shattered-legacies/ai/gen_spells.py           (from the repo root)
  python3 tools/shattered-legacies/ai/gen_spells.py --check   only report, write nothing (exit 1 on a problem)"""
import glob, json, os, re, struct, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import unit_scan  # noqa: E402 (is_hero)

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
SRC = os.path.join(ROOT, "src")
MAPD = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
RULES = os.path.join(HERE, "spell_rules.txt")
OUT = os.path.join(SRC, "WarcraftLegacies.Source", "Ai", "AiSpells.g.cs")
SL_OUT = os.path.join(SRC, "WarcraftLegacies.Source", "ShatteredLegacies", "Bot", "SlAiSpells.g.cs")
AC_OUT = os.path.join(SRC, "WarcraftLegacies.Source", "Ai", "AiAutocast.g.cs")
UNIT_LOADER = os.path.join(SRC, "War3Api.Object", "Generated", "1.36.0.20257", "UnitLoader.cs")
UNIT_ENUM = os.path.join(SRC, "War3Api.Object", "Generated", "1.36.0.20257", "Enums", "UnitType.cs")
LOADER = os.path.join(SRC, "War3Api.Object", "Generated", "1.36.0.20257", "AbilityLoader.cs")
ENUM = os.path.join(SRC, "War3Api.Object", "Generated", "1.36.0.20257", "Enums", "AbilityType.cs")

# 0.71.0: autocast abilities by base -> the order that turns autocast ON (computer players without a melee AI
# script never switch it on). Written by hand: War3Api's data leaves several "on" orders empty (bloodlust, cold
# arrows, faerie fire). Not here on purpose: toggles and forms (immolation, defend, divine shield, burrow, root,
# bear / raven / sphinx form, ...), mana shield (a toggle, not autocast), repair (workers), and Unstable
# Concoction (the unit blows itself up).
AUTOCAST = {
    "Ahea": "healon", "Anhe": "healon", "Anh1": "healon", "Anh2": "healon",
    "Ainf": "innerfireon", "ACif": "innerfireon",
    "Aslo": "slowon", "ACsw": "slowon",
    "Acrs": "curseon", "ACcs": "curseon",
    "Aadm": "autodispelon", "Andm": "autodispelon", "ACdm": "autodispelon", "ACd2": "autodispelon",
    "Arai": "raisedeadon", "ACrd": "raisedeadon",
    "AUfu": "frostarmoron", "ACf2": "frostarmoron", "ACfu": "frostarmoron",
    "ANba": "blackarrowon", "ACbk": "blackarrowon",
    "ANpa": "parasiteon", "ACpa": "parasiteon",
    "Aren": "renewon",
    "Arpb": "replenishon", "Arpl": "replenishlifeon", "Arpm": "replenishmanaon",
    "Arst": "restorationon",
    "Asps": "spellstealon",
    "Aweb": "webon", "ACwb": "webon",
    "Apsh": "phaseshifton",
    "AUcb": "carrionscarabson",
    "Avng": "vengeanceon",
    "AEpa": "poisonarrows",
    "AHfa": "flamingarrows", "ACsa": "flamingarrows",
    "AHca": "coldarrows", "ACcw": "coldarrows", "ANfa": "coldarrows",
    "Ablo": "bloodluston", "ACbl": "bloodluston", "ACbb": "bloodluston",
    "Afae": "faeriefireon", "Afa2": "faeriefireon", "ACff": "faeriefireon",
}

KINDS = {"unit": 1, "point": 2, "instant": 3}
WHO = {"enemy": 1, "ally": 2, "self": 3}
FLAGS = {"mana": 1, "hurt": 2}
GROUND, ORGANIC = 4, 8  # from the ability's targets allowed (atar, level 1): no "air" -> ground only; "organic"

# 0.89.5: Active combat spells built on stock WC3 bases -> (kind, who, min_worth, radius, flags).
# Previously gen_spells.py only exported Channel (ANcl) + 6 non-hero summon bases, leaving ~400+ stock-based combat
# spells uncast on human Autopilot slots (where WC3's native computer AI never runs) and inconsistently cast on bots.
# Passives (Bash/Demolish/Auras), morphs, teleports, invisibility, and autocast bases (AUTOCAST above) are excluded.
# `atar` overrides enemy/ally direction when a mapmaker repurposed a heal base for damage (or vice versa), and
# spell_rules.txt overrides always take precedence.
STOCK_SPELLS = {
    # Point-target AoE damage / debuff (Blizzard-style cluster targeting inside cast range)
    "AHbz": ("point", "enemy", 3, 0, 0),    # Blizzard
    "ACbz": ("point", "enemy", 3, 0, 0),    # Creep Blizzard
    "AHfs": ("point", "enemy", 3, 0, 0),    # Flame Strike
    "ANrf": ("point", "enemy", 3, 0, 0),    # Rain of Fire
    "ACrf": ("point", "enemy", 3, 0, 0),    # Creep Rain of Fire
    "AUdd": ("point", "enemy", 3, 0, 0),    # Death and Decay
    "ANcs": ("point", "enemy", 3, 0, 0),    # Cluster Rockets
    "ANin": ("point", "enemy", 3, 0, 0),    # Inferno / Meteor
    "ANsi": ("point", "enemy", 3, 0, 0),    # Silence
    "ACsi": ("point", "enemy", 3, 0, 0),    # Creep Silence
    "ANmo": ("point", "enemy", 3, 0, 0),    # Monsoon
    "ACmo": ("point", "enemy", 3, 0, 0),    # Creep Monsoon
    "AEeq": ("point", "enemy", 3, 0, 0),    # Earthquake
    "ANvc": ("point", "enemy", 3, 0, 0),    # Volcano
    "ANst": ("point", "enemy", 3, 0, 0),    # Stampede
    "AOsh": ("point", "enemy", 2, 220, 0),  # Shockwave
    "ACsh": ("point", "enemy", 2, 220, 0),  # Creep Shockwave
    "AUcs": ("point", "enemy", 2, 250, 0),  # Carrion Swarm
    "ACcv": ("point", "enemy", 2, 250, 0),  # Creep Carrion Swarm
    "ANcf": ("point", "enemy", 2, 250, 0),  # Breath of Fire
    "ACbf": ("point", "enemy", 2, 250, 0),  # Breath of Frost
    "AUim": ("point", "enemy", 2, 220, 0),  # Impale
    "ACim": ("point", "enemy", 2, 220, 0),  # Creep Impale
    "ANdh": ("point", "enemy", 2, 0, 0),    # Drunken Haze
    "Adis": ("point", "enemy", 3, 0, 0),    # Dispel Magic
    "Asta": ("point", "enemy", 2, 0, 0),    # Stasis Trap
    "ANto": ("point", "enemy", 2, 0, 0),    # Tornado
    "AOsw": ("point", "enemy", 2, 300, 0),  # Serpent Ward / Totem
    # Point-target AoE heal / support (auto-flips to enemy if atar targets enemies)
    "ANhs": ("point", "ally", 2, 0, FLAGS["hurt"]),  # Healing Spray
    "Ahwd": ("point", "ally", 2, 350, FLAGS["hurt"]),  # Healing Ward
    # Single-target enemy (first valid target already in cast range)
    "AHtb": ("unit", "enemy", 1, 0, 0),     # Storm Bolt
    "ACtb": ("unit", "enemy", 1, 0, 0),     # Hurl Boulder
    "AUfn": ("unit", "enemy", 1, 0, 0),     # Frost Nova
    "ACfn": ("unit", "enemy", 1, 0, 0),     # Creep Frost Nova
    "AOcl": ("unit", "enemy", 1, 0, 0),     # Chain Lightning
    "ACcl": ("unit", "enemy", 1, 0, 0),     # Creep Chain Lightning
    "ANfl": ("unit", "enemy", 1, 0, 0),     # Forked Lightning
    "AEer": ("unit", "enemy", 1, 0, 0),     # Entangling Roots
    "Aens": ("unit", "enemy", 1, 0, 0),     # Ensnare
    "ACen": ("unit", "enemy", 1, 0, 0),     # Creep Ensnare
    "ANdo": ("unit", "enemy", 1, 0, 0),     # Doom
    "AOhx": ("unit", "enemy", 1, 0, 0),     # Hex
    "AChx": ("unit", "enemy", 1, 0, 0),     # Creep Hex
    "Aply": ("unit", "enemy", 1, 0, 0),     # Polymorph
    "ACpy": ("unit", "enemy", 1, 0, 0),     # Creep Polymorph
    "Acyc": ("unit", "enemy", 1, 0, 0),     # Cyclone
    "ACcy": ("unit", "enemy", 1, 0, 0),     # Creep Cyclone
    "AHbn": ("unit", "enemy", 1, 0, 0),     # Banish
    "Acri": ("unit", "enemy", 1, 0, 0),     # Cripple
    "ACcr": ("unit", "enemy", 1, 0, 0),     # Creep Cripple
    "Apg2": ("unit", "enemy", 1, 0, 0),     # Purge
    "Aprg": ("unit", "enemy", 1, 0, 0),     # Purge (unit)
    "ACpu": ("unit", "enemy", 1, 0, 0),     # Creep Purge
    "AEsh": ("unit", "enemy", 1, 0, 0),     # Shadow Strike
    "ACss": ("unit", "enemy", 1, 0, 0),     # Creep Shadow Strike
    "Amls": ("unit", "enemy", 1, 0, 0),     # Aerial Shackles
    "ANab": ("unit", "enemy", 1, 0, 0),     # Acid Bomb
    "ANso": ("unit", "enemy", 1, 0, 0),     # Soul Burn
    "AEmb": ("unit", "enemy", 1, 0, FLAGS["mana"]),  # Mana Burn
    "ACmb": ("unit", "enemy", 1, 0, FLAGS["mana"]),  # Creep Mana Burn
    "AUsl": ("unit", "enemy", 1, 0, 0),     # Sleep
    "ACsl": ("unit", "enemy", 1, 0, 0),     # Creep Sleep
    "AUdc": ("unit", "enemy", 1, 0, 0),     # Death Coil
    "ACdc": ("unit", "enemy", 1, 0, 0),     # Creep Death Coil
    "ANfd": ("unit", "enemy", 1, 0, 0),     # Finger of Death
    "ACfd": ("unit", "enemy", 1, 0, 0),     # Finger of Pain
    "ANdr": ("unit", "enemy", 1, 0, 0),     # Life Drain
    "ACdr": ("unit", "enemy", 1, 0, 0),     # Creep Life Drain
    "ACfb": ("unit", "enemy", 1, 0, 0),     # Firebolt
    "ANfb": ("unit", "enemy", 1, 0, 0),     # Hero Firebolt
    # Single-target ally (first valid ally in cast range; hurt flag for heals)
    "AHhb": ("unit", "ally", 1, 0, FLAGS["hurt"]),  # Holy Bolt
    "AOhw": ("unit", "ally", 1, 0, FLAGS["hurt"]),  # Healing Wave
    "ANhw": ("unit", "ally", 1, 0, FLAGS["hurt"]),  # Neutral Healing Wave
    "AEre": ("unit", "ally", 1, 0, FLAGS["hurt"]),  # Rejuvenation
    "ACr2": ("unit", "ally", 1, 0, FLAGS["hurt"]),  # Creep Rejuvenation
    "Aspl": ("unit", "ally", 1, 0, 0),      # Spirit Link
    "Aams": ("unit", "ally", 1, 0, 0),      # Anti-Magic Shell
    "Aam2": ("unit", "ally", 1, 0, 0),      # Anti-Magic Shell (matrix)
    "Alsh": ("unit", "ally", 1, 0, 0),      # Lightning Shield
    "ACls": ("unit", "ally", 1, 0, 0),      # Creep Lightning Shield
    "AUhf": ("unit", "ally", 1, 0, 0),      # Unholy Frenzy
    "ACuf": ("unit", "ally", 1, 0, 0),      # Creep Unholy Frenzy
    # Instant / no-target combat buffs, PBAoE, and summons
    "Absk": ("instant", "self", 2, 700, 0),    # Berserk
    "Afzy": ("instant", "self", 2, 700, 0),    # Frenzy
    "Aroa": ("instant", "ally", 3, 500, 0),    # Roar
    "ACro": ("instant", "ally", 3, 500, 0),    # Creep Roar
    "ANbr": ("instant", "ally", 3, 500, 0),    # Battle Roar
    "AEfk": ("instant", "enemy", 2, 450, 0),   # Fan of Knives
    "ACfk": ("instant", "enemy", 2, 450, 0),   # Creep Fan of Knives
    "AHtc": ("instant", "enemy", 2, 350, 0),   # Thunder Clap
    "ACtc": ("instant", "enemy", 2, 350, 0),   # Creep Thunder Clap
    "AOws": ("instant", "enemy", 2, 350, 0),   # War Stomp
    "ACws": ("instant", "enemy", 2, 350, 0),   # Creep War Stomp
    "Atau": ("instant", "enemy", 2, 450, 0),   # Taunt
    "ANta": ("instant", "enemy", 2, 450, 0),   # Neutral Taunt
    "Acht": ("instant", "enemy", 3, 550, 0),   # Creep Howl of Terror
    "ANht": ("instant", "enemy", 3, 550, 0),   # Howl of Terror
    "AOww": ("instant", "enemy", 3, 300, 0),   # Bladestorm / Whirlwind
    "AOmi": ("instant", "self", 2, 700, 0),    # Mirror Image
    "ACmi": ("instant", "self", 2, 700, 0),    # Creep Mirror Image
    "ANav": ("instant", "self", 3, 700, 0),    # Neutral Avatar
    "AHav": ("instant", "self", 3, 700, 0),    # Avatar
    "AHds": ("instant", "self", 1, 700, FLAGS["hurt"]),  # Divine Shield
    "AEsf": ("instant", "enemy", 4, 750, 0),   # Starfall
    "AEtq": ("instant", "ally", 3, 750, FLAGS["hurt"]),  # Tranquility
    "AUls": ("instant", "enemy", 3, 700, 0),   # Locust Swarm
    "AHre": ("instant", "self", 3, 800, 0),    # Resurrection
    "ACad": ("instant", "self", 3, 800, 0),    # Creep Animate Dead
    "AUan": ("instant", "self", 3, 800, 0),    # Animate Dead
    # Summons (heroes AND army units -- covers Water Elemental, Feral Spirit, Bears, Quillbeasts, Hawks, etc.)
    "AOsf": ("instant", "self", 2, 900, 0),    # Feral Spirit
    "ACsf": ("instant", "self", 2, 900, 0),    # Creep Feral Spirit
    "Arsg": ("instant", "self", 2, 900, 0),    # Summon Bear / Misha
    "AHwe": ("instant", "self", 2, 900, 0),    # Summon Water Elemental
    "ACwe": ("instant", "self", 2, 900, 0),    # Creep Water Elemental
    "ANsg": ("instant", "self", 2, 900, 0),    # Summon Bear (Beastmaster)
    "ANsq": ("instant", "self", 2, 900, 0),    # Summon Quillbeast
    "ANsw": ("instant", "self", 2, 900, 0),    # Summon Hawk
}

STOCK_SKIP_WORDS = ("cancel", "portal", "teleport", "blink", "unload", "survey", "talk", "recall", "dismiss", "dismount")

# Legacy alias retained for spell_rules.txt skip validation
SUMMON_BASES = {"AOsf", "ACsf", "Arsg", "AHwe", "ACwe", "ANsg", "ANsq", "ANsw"}

# Channel defaults (WC3 1.36, War3Api LoadIllidanChannel): target type 0, order "channel", range 500, area 0
CHANNEL_DEFAULT = {"Ncl2": 0, "Ncl6": "channel", "aran": 500.0, "aare": 0.0}
# 0.71.0: order strings of stock UNIT-target spells. WC3 checks a script order against the stock spell that owns
# the order string: a point / no-target Channel ability with one of these is refused for every order (Muradin's
# Stormbolt "thunderbolt": 0 casts / 9 refused in the 0.70.3 playtest). Such a Channel ability needs another Ncl6.
UNIT_ORDERS = {"thunderbolt", "creepthunderbolt", "slow", "darkconversion", "firebolt", "hex", "polymorph",
               "entanglingroots", "frostnova", "deathcoil", "manaburn", "holybolt", "drain", "charm",
               "chainlightning", "forkedlightning", "shadowstrike", "banish", "doom", "faeriefire", "cripple",
               "curse", "purge", "sleep", "frostarmor", "innerfire", "bloodlust", "heal", "rejuvenation",
               "acidbomb"}
# 0.72.0: order strings of stock NO-target spells -- a point Channel spell with one is treated the same (not proven
# refused, but the unit-target case was; the 0.72.0 kits got point orders instead: blizzard, earthquake, monsoon)
NOTARGET_ORDERS = {"tranquility", "roar", "thunderclap", "stomp", "starfall", "howlofterror", "berserk", "windwalk",
                   "immolation", "divineshield", "avatar", "metamorphosis", "fanofknives", "mirrorimage", "bladestorm",
                   "battleroar", "manashieldon"}
# target type (Ncl2) each kind accepts: 0 no target, 1 unit, 2 point, 3 unit or point
NCL2_OK = {"unit": (1, 3), "point": (2, 3), "instant": (0,)}


def be(c):
    return struct.unpack(">I", c.encode("latin1"))[0]


def load_json(path):
    return json.load(open(path, encoding="utf-8-sig"))


def abilities():
    out = {}
    for f in glob.glob(os.path.join(MAPD, "AbilityData", "*.json")):
        out[os.path.basename(f)[:-5]] = load_json(f)
    return out


def field(d, key, level=1):
    """value of a (levelled) field: the entry for `level`, else a level-less entry, else None"""
    plain = None
    for m in d.get("Modifications", []):
        if m["Id"] != key:
            continue
        lv = m.get("Level", 0)
        if lv == level:
            return m["Value"]
        if lv == 0:
            plain = m["Value"]
    return plain


def levels(d):
    v = field(d, "alev")
    return int(v) if v else 3


HERO_SKILLS = set()  # abilities some hero learns (uhab): every level counts; unit abilities only use level 1


def carriers():
    """ability id -> [(unit id, unit name)] from uabi / uhab"""
    out = {}
    for f in sorted(glob.glob(os.path.join(MAPD, "UnitData", "*.json"))):
        d = load_json(f)
        uid = os.path.basename(f)[:-5]
        name = ""
        for m in d.get("Modifications", []):
            if m["Id"] == "unam":
                name = m["Value"]
        for m in d.get("Modifications", []):
            if m["Id"] in ("uabi", "uhab"):
                for a in str(m["Value"]).split(","):
                    a = a.strip()
                    if len(a) == 4:
                        if m["Id"] == "uhab":
                            HERO_SKILLS.add(a)
                        out.setdefault(a, [])
                        if (uid, name) not in out[a]:
                            out[a].append((uid, name))
    return out


def stock_orders():
    """stock ability code -> its order string (War3Api's AbilityLoader: TextOrderStringUseTurnOnRaw)"""
    names = {name: code for code, name in re.findall(r"\('(\w{4})'\)\.</summary>\s*(\w+) =",
                                                     open(ENUM, encoding="utf-8-sig").read())}
    out = {}
    text = open(LOADER, encoding="utf-8-sig").read()
    for m in re.finditer(r"protected virtual \w+ Load(\w+)\(ObjectDatabaseBase db\)\s*\{(.*?)\n        \}", text, re.S):
        code = names.get(m.group(1))
        o = re.search(r'TextOrderStringUseTurnOnRaw = "([^"]*)"', m.group(2))
        if code and o and o.group(1):
            out[code] = o.group(1)
    return out


def stock_unit_abilities():
    """stock unit code -> (normal abilities, hero skills) from War3Api's UnitLoader (the defaults a map keeps
    unless it changes uabi / uhab)"""
    names = {name: code for code, name in re.findall(r"\('(\w{4})'\)\.</summary>\s*(\w+) =",
                                                     open(UNIT_ENUM, encoding="utf-8-sig").read())}
    out = {}
    text = open(UNIT_LOADER, encoding="utf-8-sig").read()
    for m in re.finditer(r"protected virtual \w+ Load(\w+)\(ObjectDatabaseBase db\)\s*\{(.*?)\n        \}", text, re.S):
        code = names.get(m.group(1))
        if not code:
            continue
        lists = []
        for key in ("AbilitiesNormalRaw", "AbilitiesHeroRaw"):
            o = re.search(r'unit\.' + key + r' = "([^"]*)"', m.group(2))
            lists.append([a.strip() for a in (o.group(1) if o else "").split(",") if len(a.strip()) == 4])
        out[code] = tuple(lists)
    return out


def all_unit_abilities():
    """every unit type of the map (stock and custom) -> abilities it carries (uabi + uhab, stock defaults where
    the map leaves the field unchanged)"""
    stock = stock_unit_abilities()
    out = {u: n + h for u, (n, h) in stock.items()}
    for f in glob.glob(os.path.join(MAPD, "UnitData", "*.json")):
        d = load_json(f)
        uid = os.path.basename(f)[:-5]
        n, h = stock.get(d.get("OldId", uid), ([], []))
        for m in d.get("Modifications", []):
            vals = [a.strip() for a in str(m["Value"]).split(",") if len(a.strip()) == 4]
            if m["Id"] == "uabi":
                n = vals
            elif m["Id"] == "uhab":
                h = vals
        out[uid] = n + h
    return out


def autocast_table(ab):
    """rows (ability id, on-order, [unit types]) for every autocast ability some unit type carries"""
    per_unit = all_unit_abilities()
    order = {}
    for a, base in AUTOCAST.items():
        order[a] = base
    for a, d in ab.items():
        base = d.get("OldId", a)
        if base in AUTOCAST:
            order[a] = AUTOCAST[base]
    rows = {}
    for uid in sorted(per_unit):
        for a in per_unit[uid]:
            if a in order:
                rows.setdefault(a, []).append(uid)
    return [(a, order[a], rows[a]) for a in sorted(rows)]


def object_units(folder):
    """unit ids listed in the FactionObjectLimits of a folder (big-endian constants -> ids)"""
    consts = {}
    for f in glob.glob(os.path.join(SRC, "WarcraftLegacies.Shared", "**", "*.g.cs"), recursive=True):
        for name, val in re.findall(r"public const int (\w+) = (-?\d+);", open(f, encoding="utf-8-sig").read()):
            consts[name] = int(val)
    units = set()
    for f in glob.glob(os.path.join(folder, "*.cs")):
        s = open(f, encoding="utf-8-sig").read()
        for name in re.findall(r"yield return new\(\s*(-?\w+)", s):
            val = int(name) if re.fullmatch(r"-?\d+", name) else consts.get(name)
            if val is not None:
                units.add(struct.pack(">I", val & 0xFFFFFFFF).decode("latin1"))
    return units


def code_refs():
    """ability ids that some C# outside Ai/ references (a registered Spell or another use)"""
    text = []
    for f in glob.glob(os.path.join(SRC, "**", "*.cs"), recursive=True):
        n = f.replace("\\", "/")
        if "/Ai/" in n or n.endswith(".g.cs") or "/War3Api.Object/" in n:
            continue
        text.append(open(f, encoding="utf-8-sig", errors="replace").read())
    return "\n".join(text)


def read_rules():
    rows = {}
    for ln, line in enumerate(open(RULES, encoding="utf-8"), 1):
        line = line.rstrip("\n")
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        p = line.split(None, 6)
        if len(p) < 6:
            raise SystemExit(f"spell_rules.txt:{ln}: needs id kind who min radius flags [note]")
        aid, kind, who, mn, rad, flags = p[:6]
        note = p[6] if len(p) > 6 else ""
        if kind not in KINDS and kind != "skip":
            raise SystemExit(f"spell_rules.txt:{ln}: unknown kind {kind}")
        if kind != "skip" and who not in WHO:
            raise SystemExit(f"spell_rules.txt:{ln}: unknown who {who}")
        if aid in rows:
            raise SystemExit(f"spell_rules.txt:{ln}: {aid} listed twice")
        fl = 0
        if flags != "-":
            for x in flags.split(","):
                if x not in FLAGS:
                    raise SystemExit(f"spell_rules.txt:{ln}: unknown flag {x}")
                fl |= FLAGS[x]
        rows[aid] = dict(kind=kind, who=who, min=0 if mn == "-" else int(mn), radius=0 if rad == "-" else int(rad),
                         flags=fl, note=note)
    return rows


def main():
    check_only = "--check" in sys.argv
    ab = abilities()
    carry = carriers()
    per_unit = all_unit_abilities()  # 0.71.0: with stock defaults (clash check)
    stock = stock_orders()
    rules = read_rules()
    refs = code_refs()
    wl_units = object_units(os.path.join(SRC, "WarcraftLegacies.Shared", "FactionObjectLimits"))
    sl_units = object_units(os.path.join(SRC, "WarcraftLegacies.Shared", "ShatteredLegacies", "FactionObjectLimits"))
    problems, notes = [], []

    def order_of(a):
        d = ab.get(a)
        base = d.get("OldId", a) if d else a
        if base == "ANcl":
            return str(field(d, "Ncl6") or CHANNEL_DEFAULT["Ncl6"])
        return stock.get(base, "")

    channel = sorted(a for a, d in ab.items() if d.get("OldId") == "ANcl" and a in carry)
    for a in channel:
        if a not in rules:
            problems.append(f"{a} ({field(ab[a], 'anam')}) is carried by {', '.join(u for u, _ in carry[a][:3])} "
                            f"but has no row in spell_rules.txt -- never cast until reviewed")
    # 0.71.0: item-based unit abilities (base AI..., no order string: ordered by their id) may have a row too --
    # no-target ones only (Storming Brew, Emergency Repairs, ...)
    items = sorted(a for a in rules if a in ab and ab[a].get("OldId", "").startswith("AI") and a in carry)
    for a in sorted(rules):
        if a in ab and ab[a].get("OldId") in STOCK_SPELLS:
            continue  # 0.89.5: explicit override or skip for a stock-based combat spell
        if a in STOCK_SPELLS:
            continue
        if a not in ab or (ab[a].get("OldId") != "ANcl" and not ab[a].get("OldId", "").startswith("AI")):
            problems.append(f"spell_rules.txt lists {a}, which is not a Channel, stock-combat, or item-based ability of the map")
        elif a not in carry:
            notes.append(f"{a}: listed, but no unit carries it")

    def tech_req(d):
        raw = str(field(d, "areq") or "").strip()
        if not raw:
            return 0, 0
        first = raw.split(",")[0].strip()
        if len(first) != 4:
            return 0, 0
        lvl_raw = str(field(d, "arqa") or "").strip()
        lvl = 1
        if lvl_raw:
            try:
                lvl = int(lvl_raw.split(",")[0].strip())
            except ValueError:
                lvl = 1
        return be(first), max(1, lvl)

    wl, sl = [], []
    for a in channel + items:
        r = rules.get(a)
        if r is None or r["kind"] == "skip":
            continue
        d = ab[a]
        name = str(field(d, "anam") or a)
        if a in items:
            if r["kind"] != "instant":
                problems.append(f"{a} {name}: item-based abilities are no-target only (rule says {r['kind']}) -- not cast")
                continue
            units = [u for u, _ in carry[a]]
            fork_only = all((u in sl_units or (len(u) == 4 and u[1] == "Z" and u[2].islower())) and u not in wl_units for u in units)
            req_id, req_lvl = tech_req(d)
            row = (a, KINDS["instant"], WHO[r["who"]], r["min"], r["radius"], r["flags"], "",
                   f"{name} -- instant {r['who']} (item-based {d.get('OldId')}); on {' '.join(units[:4])}"
                   f"{' ...' if len(units) > 4 else ''}", units, req_id, req_lvl)
            (sl if fork_only else wl).append(row)
            continue
        orders = {str(field(d, "Ncl6", lv) or CHANNEL_DEFAULT["Ncl6"]) for lv in range(1, (levels(d) if a in HERO_SKILLS else 1) + 1)}
        if len(orders) > 1:
            problems.append(f"{a} {name}: the order string changes with the level ({sorted(orders)}) -- not cast")
            continue
        order = orders.pop()
        ncl2 = field(d, "Ncl2")
        ncl2 = CHANNEL_DEFAULT["Ncl2"] if ncl2 is None else int(ncl2)
        if ncl2 not in NCL2_OK[r["kind"]]:
            problems.append(f"{a} {name}: rule says {r['kind']} but the target type (Ncl2) is {ncl2} -- not cast")
            continue
        if r["kind"] == "point" and order in NOTARGET_ORDERS:
            problems.append(f"{a} {name}: point spell with the no-target order \"{order}\" -- give Ncl6 a point order -- not cast")
            continue
        if r["kind"] != "unit" and order in UNIT_ORDERS:
            problems.append(f"{a} {name}: {r['kind']} spell with the unit-target order \"{order}\" -- WC3 refuses "
                            f"it; give Ncl6 a point / no-target order -- not cast")
            continue
        U = a.upper()
        # 0.91.0: FourCC("AZu1") counts too (NafienSpells)
        if not re.search(r"ABILITY_" + U + r"_\w+", refs) and str(be(a)) not in refs and f'FourCC("{a}")' not in refs:
            problems.append(f"{a} {name}: rule says {r['kind']} but no C# outside Ai/ uses it (no effect?) -- not cast")
            continue
        clash = []
        for uid, _ in carry[a]:
            for other in per_unit.get(uid, []):
                if other != a and order_of(other) == order:
                    clash.append(f"{uid}:{other}")
        if clash:
            problems.append(f"{a} {name}: order \"{order}\" also used by {', '.join(clash)} -- not cast")
            continue
        units = [u for u, _ in carry[a]]
        fork_only = all((u in sl_units or (len(u) == 4 and u[1] == "Z" and u[2].islower())) and u not in wl_units for u in units)
        flags = r["flags"]
        atar = [x.strip() for x in str(field(d, "atar") or "").split(",") if x.strip()]
        if r["kind"] == "unit" and atar:
            if "air" not in atar:
                flags |= GROUND
            if "organic" in atar:
                flags |= ORGANIC
        req_id, req_lvl = tech_req(d)
        row = (a, KINDS[r["kind"]], WHO[r["who"]], r["min"], r["radius"], flags, order,
               f"{name} -- {r['kind']} {r['who']}; on {' '.join(units[:4])}{' ...' if len(units) > 4 else ''}",
               units, req_id, req_lvl)
        (sl if fork_only else wl).append(row)

    # 0.89.5: active combat spells built on stock WC3 bases (heroes AND army units; excludes buildings & locust dummies).
    # Covers both real bots (including spells WC3's native AI skips) and human Autopilot (where WC3 AI never runs).
    non_combat_units = set()
    for f in glob.glob(os.path.join(MAPD, "UnitData", "*.json")):
        ud = load_json(f)
        uid = os.path.basename(f)[:-5]
        umods = {m["Id"]: m.get("Value") for m in ud.get("Modifications", [])}
        if umods.get("ubdg") == 1 or "Aloc" in str(umods.get("uabi", "")):
            non_combat_units.add(uid)

    # Also include stock units carrying unmodified stock combat spells via per_unit
    all_carry_units = {}
    for uid in sorted(per_unit):
        if uid in non_combat_units:
            continue
        for a in per_unit[uid]:
            all_carry_units.setdefault(a, []).append(uid)

    seen_ids = {r[0] for r in wl} | {r[0] for r in sl}
    stock_added = 0
    for a in sorted(all_carry_units):
        if a in seen_ids:
            continue
        d = ab.get(a)
        base = d.get("OldId", a) if d else a
        if base not in STOCK_SPELLS:
            continue
        r_override = rules.get(a)
        if r_override and r_override["kind"] == "skip":
            continue
        name = str(field(d, "anam") or a) if d else a
        low = name.lower()
        if not r_override and any(w in low for w in STOCK_SKIP_WORDS):
            continue
        order = stock.get(base, "")
        if not order:
            continue
        # Only include non-clashing carrier units (skip any unit that has another ability with the same stock order)
        units = []
        for uid in all_carry_units[a]:
            if any(other != a and order_of(other) == order for other in per_unit.get(uid, [])):
                continue
            units.append(uid)
        if not units:
            continue
        if r_override:
            kind_s, who_s, mn, rad, flags = (
                r_override["kind"], r_override["who"], r_override["min"], r_override["radius"], r_override["flags"]
            )
        else:
            kind_s, who_s, mn, rad, flags = STOCK_SPELLS[base]
            # Auto-adjust ally/enemy when custom ability repurposed a stock base (e.g. ANhs Rocket Bombardment)
            atar_raw = str(field(d, "atar") or "") if d else ""
            atar = [x.strip().lower() for x in atar_raw.split(",") if x.strip()]
            if atar and kind_s in ("unit", "point"):
                has_enemy = "enemy" in atar or "enemies" in atar
                has_friend = "friend" in atar or "ally" in atar or "allies" in atar
                if has_enemy and not has_friend and who_s == "ally":
                    who_s = "enemy"
                    flags &= ~FLAGS["hurt"]
                elif has_friend and not has_enemy and who_s == "enemy":
                    who_s = "ally"
            if kind_s == "unit" and atar:
                if "air" not in atar:
                    flags |= GROUND
                if "organic" in atar:
                    flags |= ORGANIC
        fork_only = all((u in sl_units or (len(u) == 4 and u[1] == "Z" and u[2].islower())) and u not in wl_units for u in units)
        req_id, req_lvl = tech_req(d) if d else (0, 0)
        row = (a, KINDS[kind_s], WHO[who_s], mn, rad, flags, order,
               f"{name} -- {kind_s} {who_s} ({base}); on {' '.join(units[:4])}{' ...' if len(units) > 4 else ''}",
               units, req_id, req_lvl)
        (sl if fork_only else wl).append(row)
        stock_added += 1

    for n in notes:
        print("note:", n)
    for p in problems:
        print("PROBLEM:", p)
    print(f"{len(channel)} carried Channel abilities + {len(items)} item-based + {stock_added} stock-based: "
          f"{len(wl)} cast by the bot (WL), {len(sl)} (fork), "
          f"{sum(1 for a in channel if rules.get(a, {}).get('kind') == 'skip')} skipped by rule")
    if check_only:
        sys.exit(1 if problems else 0)

    def render(namespace, cls, header, rows):
        def arr(t, vals):
            if not vals:
                return "new " + t + "[0]"
            per = 6 if t == "string" else 10
            chunks = [", ".join(vals[i:i + per]) for i in range(0, len(vals), per)]
            return "new " + t + "[]\n    {\n      " + ",\n      ".join(chunks) + ",\n    }"

        lines = [f"  //   {i:2d} {r[0]} {r[7]}" for i, r in enumerate(rows)] or ["  //   (none)"]
        return ("// <auto-generated>\n" + header + "\n"
                "// DO NOT EDIT -- change tools/shattered-legacies/ai/spell_rules.txt and re-run gen_spells.py.\n"
                "// </auto-generated>\n"
                f"namespace {namespace}\n{{\n"
                "  // One column per array, one row per ability:\n" + "\n".join(lines) + "\n"
                f"  internal static class {cls}\n  {{\n"
                "    // ability id\n"
                f"    internal static int[] Id = {arr('int', [str(be(r[0])) for r in rows])};\n\n"
                "    // 1 = unit target, 2 = point target, 3 = no target\n"
                f"    internal static int[] Kind = {arr('int', [str(r[1]) for r in rows])};\n\n"
                "    // 1 = enemy, 2 = ally, 3 = self\n"
                f"    internal static int[] Who = {arr('int', [str(r[2]) for r in rows])};\n\n"
                "    // least worth inside the area (unit 1, hero 3); 0 = default\n"
                f"    internal static int[] Min = {arr('int', [str(r[3]) for r in rows])};\n\n"
                "    // area used to count targets; 0 = the ability's own area of effect\n"
                f"    internal static int[] Radius = {arr('int', [str(r[4]) for r in rows])};\n\n"
                "    // 1 = prefer targets with mana, 2 = ally target only below 70 % life, 4 = ground targets only,\n"
                "    // 8 = organic targets only (4 / 8 from the ability's targets allowed)\n"
                f"    internal static int[] Flags = {arr('int', [str(r[5]) for r in rows])};\n\n"
                "    // order string (Channel: Ncl6); \"\" = item-based, ordered by the ability id\n"
                f"    internal static string[] Order = {arr('string', [json.dumps(r[6]) for r in rows])};\n\n"
                "    // who carries what: unit type -> row (one entry per pair)\n"
                f"    internal static int[] CarrierType = {arr('int', [str(be(u)) for r in rows for u in r[8]])};\n\n"
                f"    internal static int[] CarrierRow = {arr('int', [str(i) for i, r in enumerate(rows) for u in r[8]])};\n\n"
                "    // 0.88.2: required tech (areq) and level (arqa); 0 = no tech requirement\n"
                f"    internal static int[] ReqId = {arr('int', [str(r[9]) for r in rows])};\n\n"
                f"    internal static int[] ReqLvl = {arr('int', [str(r[10]) for r in rows])};\n"
                "  }\n}\n")

    out = render("WarcraftLegacies.Source.Ai", "AiSpellData",
                 "// Generated by tools/shattered-legacies/ai/gen_spells.py from the map data (Channel abilities units carry)\n"
                 "// and spell_rules.txt (reviewed). WL's abilities only; read by AiSpells.", wl)
    sl_out = render("WarcraftLegacies.Source.ShatteredLegacies.Bot", "SlAiSpells",
                    "// Generated by tools/shattered-legacies/ai/gen_spells.py: Channel abilities that only Shattered Legacies\n"
                    "// units carry. Handed to the bot at setup (SlBotSetup -> AiApi.AddSpellData).", sl)
    ac = autocast_table(ab)

    def arr_ac(t, vals):
        per = 6 if t == "string" else 10
        chunks = [", ".join(vals[i:i + per]) for i in range(0, len(vals), per)]
        return "new " + t + "[]\n    {\n      " + ",\n      ".join(chunks) + ",\n    }"

    ac_lines = [f"  //   {i:3d} {a} {o} -- {str(field(ab[a], 'anam') or '') if a in ab else 'stock'}; "
                f"on {' '.join(us[:4])}{' ...' if len(us) > 4 else ''}" for i, (a, o, us) in enumerate(ac)]
    ac_out = ("// <auto-generated>\n"
              "// Generated by tools/shattered-legacies/ai/gen_spells.py (0.71.0) from the map data: every autocast\n"
              "// ability a unit type carries (custom ones by their base) and the order that turns autocast on.\n"
              "// Read by AiAutocast. DO NOT EDIT -- change AUTOCAST in gen_spells.py and re-run it.\n"
              "// </auto-generated>\n"
              "namespace WarcraftLegacies.Source.Ai\n{\n"
              "  // One column per array, one row per ability:\n" + "\n".join(ac_lines) + "\n"
              "  internal static class AiAutocastData\n  {\n"
              "    // ability id\n"
              f"    internal static int[] Id = {arr_ac('int', [str(be(a)) for a, _, _ in ac])};\n\n"
              "    // order string that turns autocast on\n"
              f"    internal static string[] Order = {arr_ac('string', [json.dumps(o) for _, o, _ in ac])};\n\n"
              "    // who carries what: unit type -> row (one entry per pair)\n"
              f"    internal static int[] CarrierType = {arr_ac('int', [str(be(u)) for _, _, us in ac for u in us])};\n\n"
              f"    internal static int[] CarrierRow = {arr_ac('int', [str(i) for i, (_, _, us) in enumerate(ac) for u in us])};\n"
              "  }\n}\n")
    print(f"{len(ac)} autocast abilities on {len({u for _, _, us in ac for u in us})} unit types")
    for path, text in ((OUT, out), (SL_OUT, sl_out), (AC_OUT, ac_out)):
        open(path, "w", encoding="utf-8", newline="\n").write(text)
        print(f"wrote {os.path.relpath(path, ROOT)}")


if __name__ == "__main__":
    main()
