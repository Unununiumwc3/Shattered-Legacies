"""Generator for Brann's 14-Workshop Regional Component Shops, 14 Direct Favor Active 3.0 Items,
8-Smith Visual Recipe Crafting System (78 Recipes), PIL scroll-badged recipe .blp icons,
RecipeData.g.cs, and docs/BRANN_ITEMS.md (complete 398-item Slot-Categorized Abilities Catalog).

  python3 tools/shattered-legacies/content/brann_recipes.py

Writes:
  - mapdata/WarcraftLegacies/ItemData.patch3/{IZr0..IZrz, IZs0..IZsz, IZt0..IZt5}.json (78 Recipe items, iusa=0)
  - mapdata/WarcraftLegacies/Imports/ReplaceableTextures/CommandButtons/BTNRecipe_<out>.blp (78 icons)
  - mapdata/WarcraftLegacies/Imports/ReplaceableTextures/CommandButtonsDisabled/DISBTNRecipe_<out>.blp (78 icons)
  - src/WarcraftLegacies.Source/ShatteredLegacies/Adventurer/Equipment/RecipeData.g.cs
  - docs/BRANN_ITEMS.md
"""
import json
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
MAP = ROOT / "mapdata" / "WarcraftLegacies"
P3_DIR = MAP / "ItemData.patch3"
TSV = ROOT / "tools" / "shattered-legacies" / "content" / "patch3_objects.tsv"
CS_OUT = ROOT / "src" / "WarcraftLegacies.Source" / "ShatteredLegacies" / "Adventurer" / "Equipment" / "RecipeData.g.cs"
MD_OUT = ROOT / "docs" / "BRANN_ITEMS.md"
IMP_BTN = MAP / "Imports" / "ReplaceableTextures" / "CommandButtons"
IMP_DIS = MAP / "Imports" / "ReplaceableTextures" / "CommandButtonsDisabled"
SRC_BTN = Path("/run/sandbox/source/mapdata/WarcraftLegacies/Imports/ReplaceableTextures/CommandButtons")
OUTBOX_PREVIEW = Path("/home/agent/outbox/BrannRecipeIconsPreview.png")

sys.path.insert(0, str(ROOT / "tools" / "shattered-legacies" / "models"))
from wc3_hd2sd import write_blp  # noqa: E402
from wc3_preview import blp as read_blp  # noqa: E402

INT, REAL, UNREAL, TEXT = None, 1, 2, 3


def field(fid, val, ftype=INT):
    out = {"Id": fid}
    if ftype is not None:
        out["Type"] = ftype
    out["Value"] = val
    return out


def fourcc(code):
    return int.from_bytes(code.encode("latin1"), "big")


# Curated accurate mapping of Patch 3.0 named abilities (from patch3_objects.tsv) to exact item IDs
P3_ABILITIES = {
    "easb": "Passive: Arcane Spellblade (`Aasb` — Spell Power + Attack Damage)",
    "ebfh": "On Attack: Frost Lifesteal / Heal (`Abfa`, `Abfh`)",
    "einf": "On Attack: Rain of Fire proc (`Ain1`, `Ain2`)",
    "ech2": "On Attack: Crimson Heart Damage + Heal (`Ach3`–`Ach6`)",
    "ebr2": "Proc: Brimstone Slash (`Abr2`, `Abz2`)",
    "ecbr": "On Attack: Frost Nova proc (`Acrx`, `Acrz`)",
    "epdb": "On Attack: Flame Strike proc (`ADBa`, `ADBf`)",
    "eege": "Multi-Elemental Procs: Blizzard, Chain Lightning, Crushing Wave, Rain of Fire & Summon (`Aes1`–`Aes9`)",
    "egzx": "On Attack: Forked Lightning proc (`AGZa`, `AGZf`)",
    "egef": "On Attack: Gravelight DoT + Main & Side Flame Swarm (`Agr1`–`Agr5`)",
    "ehsh": "On Attack: Holy Heal proc (`Ahsa`, `Ahsh`)",
    "ehtk": "Active/Proc: Handful of Throwing Knives (`Ahtk`)",
    "ehtc": "On Attack: High Templar Heal (`AHTh`, `AHTq`)",
    "ehtf": "Passive: High Templar Incinerate (`AHTf`)",
    "ehtj": "On Attack: High Templar Shockwave (`AHTj`, `AHTs`)",
    "ephf": "On Attack: Huge Flail War Stomp (`Ahf1`, `Ahf2`)",
    "ekmg": "On Attack: Kaldorei Moonglaive Summon (`Akma`, `Akms`)",
    "eske": "Passive: Kris Incinerate (`AIki`)",
    "elod": "On Attack: Lance of the Dawn proc (`ALDa`)",
    "elfp": "Proc: Lance of the Frozen Phoenix (`Alfp`)",
    "elfq": "Active/Summon: Summon Forsaken Rangers (`Alfq`)",
    "eoms": "On Attack: Malachite Curse Orb (`Amsc`, `Amso`)",
    "epmm": "On Attack: Monastery Mace Heal (`Amm1`, `Amm2`)",
    "ewbl": "Proc: Mordo's Club smash (`Amcx`)",
    "epow": "Passive: Ogre Warclub Heavy Stats (`AIow`)",
    "epbs": "Passive: Plaguebearer Disease (`Apbs`)",
    "epwb": "On Attack: Plaguewrought Poison + Carrion Swarm (`Apwa`, `Apwp`, `Apws`)",
    "erhw": "On Attack: Razorice Breath of Fire + Frost procs (`Ari1`–`Ari4`)",
    "esod": "On Spellcast: Scepter of Darkness Summon (`Asdd`, `Asdx`)",
    "esof": "Passive Aura: Scythe of Frost Aura (`Asof`)",
    "egse": "On Spellcast: Selene Starfall (`Ass1`, `Ass2`)",
    "epss": "On Attack: Soulstealer Mana Drain (`Asr1`, `Asr2`)",
    "ech1": "On Spellcast: Staff of Crimson Heart Thunder Clap (`Ach1`, `Ach2`)",
    "epsg": "On Attack: Sword of the Ghostlands HoT (`Asga`, `Asgh`)",
    "escr": "On Attack: The Screecher HoT + Spell Crit (`Ats1`, `Ats2`)",
    "eptr": "On Attack: Thornguard Rapier Rejuvenation (`Atra`, `Atrr`)",
    "ezgc": "On Attack: Zandalari Giantcrusher War Stomp (`Azgw`, `Azgx`)",
    "eops": "Passive Aura: Phalanx Defense Aura (`Apsq`)",
    "epsh": "On Attack: Protector of the Silver Hand Stun (`Apsx`, `Apsz`)",
    "eosc": "On Attack: Scarlet Shield Heal (`Asca`, `Asch`)",
    "espb": "Passive: Spell Shield / Magic Block",
    "esot": "Passive: Heavy Armor + Spell/Stun Resistance",
    "elae": "Passive: Balanced Armor + Spell Block",
    "etif": "Passive: Fortress Armor + Hardened Skin Block",
    "ebr1": "Proc: Brimstone Spell (`Abr1`, `Abz1`)",
    "ebcs": "Passive Aura: Aura of Twisted Bones (`Abcs`)",
    "edrh": "On Spellcast: Dark Ranger's Hood proc (`AFRy`)",
    "ehhi": "Proc: High Inquisitor Smite/Aura (`Ahhi`)",
    "ehcc": "On Attack/Spellcast: Cenarion Circle Heal (`Ace1`–`Ace3`)",
    "ehrl": "On Spellcast: Helm of the Rimelord Thunder Clap (`Ahrx`, `Ahrz`)",
    "ehtv": "On Attack: High Templar Inner Fire (`AHTi`, `AHTv`)",
    "eicc": "On Attack: Icecrown Ring Frost Nova (`Aic1`, `Aic2`)",
    "etkt": "Proc: Tiara of the Kirin Tor Mana/Arcane (`Atkt`)",
    "elhp": "Passive: Precision Crit Bonus (`Alhp`)",
    "eaor": "On Attack: Armor of Reanimation Summon (`Aar1`, `Aar2`)",
    "earr": "On Hit/Attack: Robes of Revenge counter (`Arr1`)",
    "esa1": "On Spellcast: Sanctified Heal + Immolation (`Asc1`, `Asc2`, `Asci`)",
    "evsk": "On Spellcast: Storm King Move Speed Surge (`Ask1`, `Ask2`)",
    "evow": "On Spellcast: Wavespeaker Heal (`Avm1`, `Avm2`)",
    "esib": "Proc: Wildhammer Chain Lightning (`Asx1`)",
    "egat": "On Attack: Aviana's Talons Mana + Dual Attack procs (`Aat1`–`Aat3`)",
    "eboh": "On Attack: Bindings of Helya Crushing Wave (`Abh1`, `Abh2`)",
    "ebom": "On Attack: Ogre Magi Chain Lightning + Healing Wave (`Aomc`, `Aomh`, `Aomx`, `Aomz`)",
    "ecmg": "Active/Proc: Chronomaster Ally Haste / Enemy Slow (`ACGa`, `ACGe`)",
    "edrb": "On Attack: Dark Ranger's Bracers proc (`AFRx`)",
    "eggn": "On Attack: Gloves of Necromancy Summon (`Agn1`, `Agn2`)",
    "egfw": "On Attack: Flamewalker Carrion Swarm (`Afm1`, `Afm2`)",
    "eggp": "On Spellcast: Gloves of the Phoenix Damage Surge (`Agpa`, `Agpd`)",
    "esa2": "On Attack: Sanctified Gauntlets Impale (`Asg1`, `Asg2`)",
    "eboi": "On Attack: Icewalker Breath of Frost (`Abi1`, `Abi2`)",
    "edbb": "On Attack: Deathbringer Parasite (`Adb1`, `Adb2`)",
    "ebnp": "On Attack/Spell: Necromancer's Plaguegreaves (`AInp`, `Apl1`, `Apl2`)",
    "ebsw": "On Spellcast: Stormwalkers Thunder Clap (`Asw1`, `Asw2`)",
    "ebsm": "On Attack: Skeletal Mage Frost Nova Orb (`Asmn`, `Asmo`)",
    "ecgr": "Passive: Cursed Golden Ring High Crit (`Acgr`)",
    "erdr": "Passive: Diamond Ring Cooldown Reduction (`Ardr`)",
    "eres": "On Attack: Earthen Signet War Stomp (`Aesa`, `Aesw`)",
    "ergg": "Passive: Gift of Greed Pillage (`Aggp`)",
    "ergp": "Debuff/Proc: Curse of Pride (`Aggx`)",
    "ergs": "On Attack: Gift of Sloth Slow (`Aggs`)",
    "ergw": "On Attack: Gift of Wrath Bloodlust (`Agga`, `Aggw`)",
    "ehfi": "On Attack: Ring of Holy Fire Immolation + Forked Lightning (`Arf1`–`Arf3`)",
    "erfl": "On Attack: Ring of the Firelands Flame/Crush (`Arfa`, `Arfc`)",
    "ersd": "Passive: Signet of Decay (`AIsd`)",
    "eagt": "Active/Aura: Agitating Totem (`Aagt`)",
    "egns": "On Spellcast: Golden Necklace Heal (`Agnh`, `Agns`)",
    "etmp": "Proc: Mark of the Phoenix Breath of Fire (`Ampb`)",
    "eton": "On Attack: Talisman of Nightmares Curse Orb (`Atno`, `Atns`)",
    "etom": "On Attack: Totem of Ogre Magi Bloodlust + Summon (`Aoma`, `Aomb`, `Aoms`)",
    "eash": "Passive: Heavy Damage / -20% AS (`AASh`)",
    "eymo": "On Attack: Borelgore Attack proc (`Abx1`)",
    "etbs": "Active/Proc: Bottled Storm Chain Lightning (`Abos`, `Abs1`, `Abs2`)",
    "edbl": "Active/Proc: Deathbloom Leaves (`Adbl`)",
    "edbw": "Proc: Deepsea Bag Crushing Wave (`Adbw`)",
    "edbs": "On Attack: Bloodstone Heal (`Avs1`, `Avs2`)",
    "efoa": "Active/Proc: Flame of Al'ar Fire Wave (`Afoa`)",
    "effl": "Active/Proc: Forgotten Frost Lotus (`Affl`)",
    "egsh": "Active/Proc: Glacial Shard Frost burst (`Agsh`)",
    "erhf": "On Attack: Heart of the Firelord Breath of Fire Orb (`Ahfb`, `Ahfo`)",
    "ehls": "On Spellcast: Horn of Lost Spirits Heal (`Avb1`, `Avb2`)",
    "eslo": "Active/Proc: Lich Orb Frost Nova (`AIlo`)",
    "etmb": "Active/Proc: Mana Bauble (`Atmb`)",
    "emof": "Active/Summon: Summon Deathguards (`Amfs`)",
    "emrw": "Passive: High Stats / -50% Mana Regen (`AMRw`)",
    "enmi": "Active/Proc: Nevermelting Ice (`Anmi`)",
    "espn": "On Attack: Poison Nettle Entangling Roots (`Apna`, `Apne`)",
    "eplr": "On Attack: Portable Lightning Rod Chain Lightning (`Alra`, `Alrc`)",
    "erof": "Active/Proc: Rune of Fire (`Arof`)",
    "eshc": "Active/Proc: Shepherd's Curse (`Ashc`)",
    "ersk": "On Attack: Tome of Azjol-Nerub Summon Spiderkind (`Aska`, `Asks`)",
}

# 14 Direct Favor Active 3.0 Items (1 per Workshop, NO recipe needed!)
DIRECT_ACTIVES = {
    "Ironforge":     ("IZ1p", "Trinkets", 2, 100, "Active [D]: Breaks 1 Boss Shield pip within 700 (45s CD) + Passive +3% Spell Amp"),
    "Stormwind":     ("IZ1r", "Trinkets", 2, 100, "Active [D]: Turns up to 6 nearby OTHER allied units invisible for 45s (never Brann, not structures; breaks on attack/cast, 90s CD) + Passive +3% Spell Resist"),
    "Thorium Point": ("IZ1x", "Weapons",  2, 120, "Active [D]: Cleanses Brann & companions (35s CD) + Passive +10 Attack Damage, +3% Spell Resist"),
    "Dalaran":       ("eslo", "Trinkets", 2, 120, "Active [D]: Lich Orb Frost Nova burst (30s CD, 160 Hero dmg + chill) + Passive Int/Spell Power"),
    "Aerie Peak":    ("IZ1v", "Boots",    2, 120, "Active [D]: Short 350 dash forward through beams (40s CD) + Passive +25 MS, +5% Resolve"),
    "Silvermoon":    ("efoa", "Trinkets", 2, 120, "Active [D]: Flame of Al'ar phoenix fire wave (45s CD, 200 Hero dmg + burn) + Passive Spell Amp"),
    "Boralus":       ("IZ1w", "Offhand/Shield", 2, 120, "Active [D]: Heals Brann & companions 25% + 250 personal light aura (45s CD)"),
    "Thunder Bluff": ("IZ1o", "Trinkets", 2, 100, "Active [D]: Stoneform -50% damage taken for 3.5s (cannot attack, 60s CD) + Passive +5% Resolve"),
    "Gadgetzan":     ("IZ1n", "Trinkets", 1, 80,  "Active [D]: Gnomish Net roots non-hero enemy 2.5s (45s CD) + Passive +2% Ability Speed"),
    "Booty Bay":     ("IZ1m", "Trinkets", 1, 80,  "Active [D]: Flash Powder blinds enemies within 250 for 1.5s (60s CD) + Passive +2% Evasion"),
    "Theramore":     ("IZ1q", "Trinkets", 1, 80,  "Active [D]: Signal Flare reveals 1100 area with True Sight for 12s (60s CD) + Passive +2% Crit"),
    "Everlook":      ("IZ1s", "Trinkets", 1, 80,  "Active [D]: Lucky Compass reveals exact dig spot on next Survey (150s CD) + Passive +2% Mana Efficiency"),
    "Howling Fjord": ("IZ1u", "Offhand/Shield", 2, 120, "Active [D]: Flail of the Deep 180 AoE creep smash (30s CD) + Passive +8 Dmg, +3% Lifesteal"),
    "Area 52":       ("etbs", "Trinkets", 2, 120, "Active [D]: Bottled Storm Chain Lightning across 5 enemies (40s CD, 175 Hero dmg) + Passive AS"),
}

WORKSHOPS = {
    "Ironforge": {
        "theme": "Dwarf / Explorer Starter Hub (keeps starter potion/mana/boots + basic guard gear)",
        "smith": "Ironforge Smith (Titan, Signature & Balanced Recipes)",
        "items": [
            ("ecgh", "Helmets", "Basic +Armor/+HP starter helm"),
            ("ecgc", "Armor", "Basic +Armor/+HP starter chest"),
            ("ecgb", "Boots", "Basic +MS/+Armor starter boots"),
            ("eocs", "Offhand/Shield", "Basic +Armor/+Block starter shield"),
            ("epgd", "Offhand/Shield", "Basic Offhand Dagger (+AS/+Dmg — dual-wield with gun!)"),
        ],
    },
    "Stormwind": {
        "theme": "Alliance Capital / Spycraft, Knightly Arms & Valor (14th Workshop)",
        "smith": "None (Capital Component & Ally-Invis Outpost)",
        "items": [
            ("epgl", "Weapons", "Basic +Attack Damage longsword"),
            ("elvl", "Helmets", "Basic +Str/+Morale captain helmet"),
            ("ews1", "Armor", "Basic +Armor/+HP steel plate"),
            ("esls", "Offhand/Shield", "Basic +Armor/+HP alliance shield"),
            ("elbp", "Rings", "Basic +Armor/+Holy paladin band"),
            ("ecab", "Boots", "Basic +MS/+All-Stats citrine boots"),
            ("ebtb", "Boots", "Basic +MS/+Cooldown tactician boots"),
        ],
    },
    "Thorium Point": {
        "theme": "Blackrock / Dark Iron / Fire & Heavy Forge",
        "smith": "Thorium Point Smith (Fire, Dark Iron & Heavy Weapon Recipes)",
        "items": [
            ("eaba", "Armor", "Basic +Armor/+Fire Resist blacksmith apron"),
            ("epqp", "Weapons", "Basic +Damage/+Siege pickaxe"),
            ("ebr1", "Helmets", "Basic +Str/+Armor; Proc: Brimstone Spell (`Abr1`)"),
            ("ebrp", "Armor", "Basic +Str/+Armor steel plate"),
            ("edih", "Helmets", "Basic +Fire-Resist/+Str dark iron helm"),
            ("edig", "Gloves", "Basic +Fire/+Damage dark iron gauntlets"),
            ("edib", "Armor", "Basic +Fire-Resist/+Armor breastplate"),
            ("edif", "Boots", "Basic +MS/+Str dark iron greaves"),
        ],
    },
    "Dalaran": {
        "theme": "Kirin Tor / Arcane, Intelligence & Mana",
        "smith": "Dalaran Smith (Arcane, Staff, Robe & Caster Recipes)",
        "items": [
            ("eccc", "Helmets", "Basic +Int/+Mana Regen circlet"),
            ("ecnr", "Armor", "Basic +Int/+Mana novice robes"),
            ("efsh", "Gloves", "Basic +Spell Power/+Mana handwraps"),
            ("ewoa", "Weapons", "Basic +Int/+Spell wand"),
            ("epmw", "Weapons", "Basic +Arcane/+Mana wand"),
            ("etmb", "Trinkets", "Basic +Mana/+Regen; Proc: Mana Bauble (`Atmb`)"),
            ("ereb", "Rings", "Basic +Mana/+Spell Regen band"),
            ("etmi", "Amulets", "Basic +Int/+Ability Speed talisman"),
        ],
    },
    "Aerie Peak": {
        "theme": "Wildhammer / Wind, Movement Speed & Ranger Agility",
        "smith": "Aerie Peak Smith (Boots, Speed, Ranger & Storm Recipes)",
        "items": [
            ("ebws", "Boots", "Basic +Movement Speed sandals"),
            ("ewtb", "Boots", "Basic +MS/+Agility thief boots"),
            ("ebwg", "Boots", "Basic +MS/+Stamina greaves"),
            ("eclg", "Gloves", "Basic +Agility/+Attack Speed gloves"),
            ("efrg", "Gloves", "Basic +Ranged/+Agility gloves"),
            ("esib", "Armor", "Basic +Agi; Proc: Wildhammer Chain Lightning (`Asx1`)"),
            ("ehtk", "Offhand/Shield", "Basic Offhand Throwing Knives (`Ahtk` — dual-wield!)"),
            ("eaaa", "Amulets", "Basic +Agi/+Range amulet"),
        ],
    },
    "Silvermoon": {
        "theme": "Sin'dorei / Precision, Spellblade, Rings & Amulets",
        "smith": "Silvermoon Smith (Rings, Amulets, Spellblades & Phoenix Recipes)",
        "items": [
            ("elhp", "Helmets", "Basic +Crit Precision (`Alhp`)"),
            ("edsh", "Helmets", "Basic +Spell-Resist/+Armor helm"),
            ("emoh", "Armor", "Basic +Int/+Spell Power mantle"),
            ("ebsd", "Rings", "Basic +Spell/+Crit Sin'dorei band"),
            ("ejjr", "Rings", "Basic +Agi/+Crit jade ring"),
            ("eprm", "Rings", "Basic +Spell Power primal ring"),
            ("erdr", "Rings", "Basic +All-Stats + Cooldown Reduction (`Ardr`)"),
            ("eiep", "Amulets", "Basic +Mana/+Spell-Crit pendant"),
        ],
    },
    "Boralus": {
        "theme": "Kul Tiras / Naval, Shields & Tidecraft",
        "smith": "Boralus Smith (Shields, Frost-Naval & Cleave Recipes)",
        "items": [
            ("ehph", "Helmets", "Basic +Agi/+Gold-find pirate hat"),
            ("ehgh", "Helmets", "Basic +Str/+Agi Gilnean headpiece"),
            ("evow", "Armor", "Basic +Spell; On Spellcast: Wavespeaker Heal (`Avm1`/`Avm2`)"),
            ("eops", "Offhand/Shield", "Basic Shield; Passive Aura: Phalanx Defense Aura (`Apsq`)"),
            ("eoid", "Offhand/Shield", "Basic +Heavy Armor/+HP Dwarf shield"),
            ("epgb", "Weapons", "Basic +Damage/+Cleave Gilnean battleaxe"),
            ("ehol", "Trinkets", "Basic +HP/+Mana tide trinket"),
            ("edbw", "Trinkets", "Basic Tide Bag; Proc: Crushing Wave (`Adbw`)"),
        ],
    },
    "Thunder Bluff": {
        "theme": "Tauren / Earth, Vitality, Strength & Nature",
        "smith": "Thunder Bluff Smith (Chestplates, Vitality & Nature Recipes)",
        "items": [
            ("efla", "Armor", "Basic +HP/+Agility leather armor"),
            ("egwh", "Armor", "Basic +HP/+Str hide armor"),
            ("ebtv", "Armor", "Basic +Thorns/+HP nature vestments"),
            ("ecdl", "Armor", "Basic +Regen/+HP druidic leafguard"),
            ("eame", "Amulets", "Basic +HP/+Str endurance amulet"),
            ("ecav", "Amulets", "Basic +Max HP vitality amulet"),
            ("ersf", "Rings", "Basic +Armor/+Resolve fortitude ring"),
            ("eres", "Rings", "Basic +Str; On Attack: Earthen War Stomp (`Aesa`/`Aesw`)"),
        ],
    },
    "Gadgetzan": {
        "theme": "Goblin / Engineering, Attack Speed, Goggles & Lightning",
        "smith": "Gadgetzan Smith (Goggles, Attack-Speed Gloves & Gadget Recipes)",
        "items": [
            ("eeh1", "Helmets", "Basic +Vision/+Crit goggles"),
            ("ekmh", "Helmets", "Basic +Utility/+Armor mining helm"),
            ("escs", "Weapons", "Basic Ranged Gun (+AS/+Spell Crit `ASCs`)"),
            ("erbg", "Gloves", "Basic +Attack Speed/+Str gauntlets"),
            ("eigg", "Gloves", "Basic +Attack Speed/+Damage gauntlets"),
            ("espg", "Gloves", "Basic +Crit/+Bash gauntlets"),
            ("esla", "Offhand/Shield", "Basic Offhand Saw-Arm (+Attack Speed/+Cleave)"),
            ("eplr", "Trinkets", "Basic +AS; On Attack: Chain Lightning (`Alra`/`Alrc`)"),
        ],
    },
    "Booty Bay": {
        "theme": "Stranglethorn / Rogue, Evasion, Lifesteal & Crit (No Smith)",
        "smith": "None (Component Port)",
        "items": [
            ("ehbm", "Helmets", "Basic +Crit/+Stealth bandit mask"),
            ("ecap", "Helmets", "Basic cheap +Agility cap"),
            ("ewao", "Armor", "Basic +MS/+All-Stats explorer outfit"),
            ("eclc", "Armor", "Basic +Agi/+Evasion chestpiece"),
            ("eglc", "Gloves", "Basic +Agi/+Attack Speed gloves"),
            ("ebsk", "Offhand/Shield", "Basic Offhand Knife (+Crit/+Bleed — dual-wield!)"),
            ("esfs", "Offhand/Shield", "Basic Offhand Shiv (+AS/+Lifesteal — dual-wield!)"),
            ("eroe", "Rings", "Basic +Evasion/+Agi ring"),
        ],
    },
    "Theramore": {
        "theme": "Alliance Port / Holy Light, Wards, Healing & Cleansing (No Smith)",
        "smith": "None (Component Port)",
        "items": [
            ("erlr", "Rings", "Basic +HP Regen restoration ring"),
            ("ecrr", "Rings", "Basic +Stronger HP Regen ring"),
            ("egns", "Amulets", "Basic +Mana; On Spellcast: Golden Necklace Heal (`Agnh`/`Agns`)"),
            ("espb", "Offhand/Shield", "Basic +Spell-Resist/+Magic Block buckler"),
            ("epmm", "Weapons", "Basic +Holy; On Attack: Monastery Mace Heal (`Amm1`/`Amm2`)"),
            ("eagt", "Amulets", "Basic Totem; Active/Aura: Agitating Totem (`Aagt`)"),
            ("ebtf", "Amulets", "Basic +Healing/+Resolve Alicia's Favor"),
        ],
    },
    "Everlook": {
        "theme": "Winterspring / Frost, Ice, Slow & Precision (Workshop Forge)",
        "smith": "Workshop Forge (Frostbite Rounds)",
        "items": [
            ("eboi", "Boots", "Basic +MS; On Attack: Breath of Frost (`Abi1`/`Abi2`)"),
            ("ehmc", "Helmets", "Basic +Int/+Moonlight circlet"),
            ("egsh", "Trinkets", "Basic +Frost; Proc: Glacial Shard (`Agsh`)"),
            ("effl", "Trinkets", "Basic +Mana; Proc: Forgotten Frost Lotus (`Affl`)"),
            ("enmi", "Trinkets", "Basic +Frost; Proc: Nevermelting Ice (`Anmi`)"),
            ("etnw", "Amulets", "Basic +MS/+Frost wind talisman"),
            ("epcs", "Weapons", "Basic +Magic-Damage crystal sword"),
        ],
    },
    "Howling Fjord": {
        "theme": "Northrend / Vrykul, Heavy Melee, Cleave & Brutality (Workshop Forge)",
        "smith": "Workshop Forge (Flail of the Deep)",
        "items": [
            ("eabh", "Helmets", "Basic +Str/+Armor bronze helm"),
            ("ebhb", "Boots", "Basic +Armor/+Resolve heavyduty boots"),
            ("erog", "Gloves", "Basic +Str/+Damage ogre gauntlets"),
            ("ephf", "Weapons", "Basic +Heavy Dmg; On Attack: War Stomp (`Ahf1`/`Ahf2`)"),
            ("epow", "Weapons", "Basic +Heavy Str/Stats (`AIow`)"),
            ("ebut", "Weapons", "Basic +Heavy Cleave/+Bleed cleaver"),
            ("ecss", "Weapons", "Basic +Reliable Damage steel sword"),
            ("erhe", "Weapons", "Basic +Crit/+Damage honed blade"),
        ],
    },
    "Area 52": {
        "theme": "Outland / Nether-Tech, Shadow, Death & Spell-Leech (Rotating Stock)",
        "smith": "None (Exotic Outland Outpost)",
        "items": [
            ("efhm", "Helmets", "Basic +Spell-Resist/+Mana-Burn hood"),
            ("edsm", "Armor", "Basic +Shadow/+Spell Power mantle"),
            ("eofs", "Helmets", "Basic +Shadow/+Lifesteal skull"),
            ("eobb", "Offhand/Shield", "Basic +Shadow/+Armor bone buckler"),
            ("esbs", "Weapons", "Basic +Shadow/+Necro bone staff"),
            ("elbc", "Offhand/Shield", "Basic Offhand Cultist Blade (+Shadow/+Crit — dual-wield!)"),
            ("etoo", "Trinkets", "Basic +Shadow/+Spell-Vamp twilight orb"),
            ("etow", "Amulets", "Basic +Resolve/+Spell-Resist talisman"),
        ],
    },
}

RECIPES = [
    # --- IRONFORGE SMITH (10 recipes) ---
    ("Ironforge", "IZ17", "Helmets", "2-Item (Relic)", 2, 120, ["eeh1", "eccc"], "Head (Relic): +6 Int, +3% Ability Speed, Survey CD -1s"),
    ("Ironforge", "IZ18", "Armor", "2-Item (Relic)", 2, 120, ["ecgc", "egwh"], "Chest (Relic): +200 HP, +1 Armor, +3% Spell Resist"),
    ("Ironforge", "IZ19", "Gloves", "2-Item (Relic)", 2, 120, ["eigg", "eclg"], "Gloves (Relic): +12% AS, +3% Crit, channels/runes 1s faster"),
    ("Ironforge", "IZ1a", "Boots", "2-Item (Relic)", 2, 120, ["ecgb", "ebwg"], "Boots (Relic): +25 MS, +5% Resolve, Saddle Up in 2s"),
    ("Ironforge", "IZ1b", "Rings", "2-Item (Relic)", 2, 120, ["erdr", "elbp"], "Ring (Relic): +2 All Stats, +3% Spell Amp"),
    ("Ironforge", "IZ1c", "Weapons", "2-Item (Relic)", 2, 120, ["escs", "epqp"], "Primary Gun (Relic): +12 Dmg, +50 Range, +5% Crit Damage"),
    ("Ironforge", "IZ1d", "Offhand/Shield", "2-Item (Relic)", 2, 120, ["epgd", "ebsk"], "Offhand Claw (Relic): +6 Dmg, +4% Mana Efficiency, Dig takes 1s"),
    ("Ironforge", "eptk", "Weapons", "4-Item (Titan)", 4, 260, ["epgl", "ebrp", "erhe", "erdr"], "Legendary Greatsword: high Attack Damage + All Stats + Crit"),
    ("Ironforge", "etif", "Offhand/Shield", "4-Item (Titan)", 4, 260, ["eocs", "eops", "ews1", "edib"], "Legendary Fortress Shield: massive Armor + Hardened Skin Block + Resolve"),
    ("Ironforge", "ecrm", "Helmets", "4-Item (Titan)", 4, 260, ["ecgh", "elvl", "eabh", "erdr"], "Legendary Monarch Crown: high All Stats + Armor + Resolve"),
    # --- THORIUM POINT SMITH (10 recipes) ---
    ("Thorium Point", "einf", "Weapons", "2-Item", 1, 90, ["epgl", "edig"], "On Attack: Rain of Fire (`Ain1`/`Ain2`) + Attack Damage"),
    ("Thorium Point", "erfl", "Rings", "2-Item", 1, 90, ["edih", "eprm"], "On Attack: Firelands Flame/Crush (`Arfa`/`Arfc`) + Spell Power"),
    ("Thorium Point", "erof", "Trinkets", "2-Item", 1, 90, ["eaba", "etmb"], "Proc: Rune of Fire (`Arof`) + Fire/Spell Power"),
    ("Thorium Point", "ecba", "Weapons", "2-Item", 1, 90, ["epqp", "epow"], "Heavy Battleaxe: high Str + heavy Attack Damage"),
    ("Thorium Point", "epsc", "Weapons", "2-Item", 1, 90, ["ebut", "epqp"], "Heavy Cleaver: Attack Damage + Armor Corrupt"),
    ("Thorium Point", "ebr2", "Weapons", "3-Item", 2, 160, ["ebrp", "erhe", "eigg"], "Proc: Brimstone Slash (`Abr2`/`Abz2`) + High Damage + Crit + AS"),
    ("Thorium Point", "ebos", "Boots", "3-Item", 2, 160, ["edif", "ebhb", "eame"], "Heavy Boots: +MS + Str + Armor + Resolve"),
    ("Thorium Point", "eodp", "Armor", "3-Item", 2, 160, ["edib", "ebrp", "ecav"], "Heavy Dreadplate: massive Armor + HP + Str"),
    ("Thorium Point", "erhf", "Trinkets", "3-Item", 2, 160, ["edih", "ebr1", "ehol"], "On Attack: Heart of Firelord Breath of Fire Orb (`Ahfb`/`Ahfo`) + HP"),
    ("Thorium Point", "egef", "Weapons", "4-Item (Titan)", 4, 260, ["edig", "epmm", "erhe", "enmi"], "On Attack: Gravelight DoT + Main & Side Flame Swarm (`Agr1`–`Agr5`)"),
    # --- DALARAN SMITH (10 recipes) ---
    ("Dalaran", "etkt", "Helmets", "2-Item", 1, 90, ["eccc", "ehmc"], "Proc: Tiara of Kirin Tor (`Atkt`) + Int + Mana Regen"),
    ("Dalaran", "erkt", "Armor", "2-Item", 1, 90, ["ecnr", "emoh"], "Caster Robes: +Int + Spell Amp + Mana Regen"),
    ("Dalaran", "edsr", "Armor", "2-Item", 1, 90, ["ecnr", "evow"], "Battle-Caster Robes: +Spell Power + Armor + Spell Resist"),
    ("Dalaran", "egos", "Gloves", "2-Item", 1, 90, ["efsh", "eprm"], "Caster Gloves: +Spell Amp + Ability Speed"),
    ("Dalaran", "ewob", "Weapons", "2-Item", 1, 90, ["ewoa", "epgl"], "Hybrid Wand: +Spell Power + Attack Damage"),
    ("Dalaran", "ergm", "Rings", "2-Item", 1, 90, ["ereb", "egns"], "Mana Ring: +Mana Efficiency + Mana Regen"),
    ("Dalaran", "errw", "Rings", "3-Item", 2, 160, ["ereb", "etmi", "eprm"], "Caster Ring: +Int + Spell Amp + Spell Vamp"),
    ("Dalaran", "edds", "Weapons", "3-Item", 2, 160, ["ewoa", "epcs", "erdr"], "Arcane Staff: high Int + Spell Amp + Cooldown Reduction"),
    ("Dalaran", "epsj", "Weapons", "3-Item", 2, 160, ["epmw", "esbs", "eiep"], "Classic Staff of Jordan: high Spell Amp + Mana + Int"),
    ("Dalaran", "eege", "Weapons", "4-Item (Titan)", 4, 260, ["ewoa", "egsh", "eplr", "eres"], "Multi-Elemental: Blizzard, Chain Lightning, Crushing Wave, Rain of Fire & Summon (`Aes1`–`Aes9`)"),
    # --- AERIE PEAK SMITH (9 recipes) ---
    ("Aerie Peak", "ebsw", "Boots", "2-Item", 1, 90, ["ebwg", "eplr"], "On Spellcast: Stormwalkers Thunder Clap (`Asw1`/`Asw2`) + MS + AS"),
    ("Aerie Peak", "ebdg", "Boots", "2-Item", 1, 90, ["ewtb", "esfs"], "Speed Boots: +MS + Attack Speed + Crit"),
    ("Aerie Peak", "ehtm", "Boots", "3-Item", 2, 160, ["ebwg", "ews1", "elbp"], "Templar Boots: +MS + Armor + Resolve"),
    ("Aerie Peak", "evsk", "Armor", "3-Item", 2, 160, ["esib", "eplr", "etnw"], "On Spellcast: Storm King Move Speed Surge (`Ask1`/`Ask2`) + Agi"),
    ("Aerie Peak", "egat", "Gloves", "3-Item", 2, 160, ["efrg", "eclg", "ebsk"], "On Attack: Aviana's Talons Mana + Dual Attack procs (`Aat1`–`Aat3`) + AS"),
    ("Aerie Peak", "ekmg", "Weapons", "3-Item", 2, 160, ["ehtk", "ehmc", "epcs"], "On Attack: Kaldorei Moonglaive Summon (`Akma`/`Akms`) + Agi"),
    ("Aerie Peak", "elfq", "Offhand/Shield", "2-Item", 1, 90, ["ehtk", "ebsk"], "Active/Summon: Summon Forsaken Rangers (`Alfq`) + Offhand Ranged/Crit"),
    ("Aerie Peak", "epdb", "Weapons", "3-Item", 2, 160, ["epgl", "epmm", "eaaa"], "On Attack: Daybreaker Flame Strike (`ADBa`/`ADBf`) + Dmg"),
    ("Aerie Peak", "egse", "Weapons", "4-Item (Titan)", 4, 260, ["eaaa", "ehmc", "egns", "etnw"], "On Spellcast: Selene Starfall (`Ass1`/`Ass2`) + top Lunar stats"),
    # --- SILVERMOON SMITH (9 recipes) ---
    ("Silvermoon", "easb", "Weapons", "2-Item", 1, 90, ["epgl", "ewoa"], "Passive: Arcane Spellblade (`Aasb`) + Attack Dmg + Spell Power"),
    ("Silvermoon", "epac", "Weapons", "2-Item", 1, 90, ["epgb", "epmw"], "Hybrid Cleaver: Cleave + Arcane Spell Damage"),
    ("Silvermoon", "esbt", "Helmets", "2-Item", 1, 90, ["edsh", "eccc"], "Anti-Mage Circlet: +Spell Resist + Int + Mana"),
    ("Silvermoon", "ersn", "Amulets", "2-Item", 1, 90, ["edsh", "espb"], "Anti-Mage Amulet: +Spell Resist + Spell Shield"),
    ("Silvermoon", "ersm", "Rings", "2-Item", 1, 90, ["eprm", "elbp"], "Holy-Arcane Ring: +Spell Amp + Healing/Armor"),
    ("Silvermoon", "ehfi", "Rings", "2-Item", 1, 90, ["ebsd", "edig"], "On Attack: Holy Fire Immolation + Forked Lightning (`Arf1`–`Arf3`)"),
    ("Silvermoon", "etmp", "Amulets", "3-Item", 2, 160, ["eiep", "ebsd", "eaba"], "Proc: Mark of the Phoenix Breath of Fire (`Ampb`) + Spell Power"),
    ("Silvermoon", "eggp", "Gloves", "3-Item", 2, 160, ["efsh", "edig", "ebsd"], "On Spellcast: Gloves of the Phoenix Damage Surge (`Agpa`/`Agpd`)"),
    ("Silvermoon", "elfp", "Weapons", "4-Item (Titan)", 4, 260, ["ebsd", "enmi", "epcs", "ehtk"], "Proc: Lance of the Frozen Phoenix (`Alfp`) + Fire/Frost hybrid dmg"),
    # --- BORALUS SMITH (10 recipes) ---
    ("Boralus", "edis", "Offhand/Shield", "2-Item", 1, 90, ["eoid", "edib"], "Heavy Shield: +Armor + Fire/Spell Resist"),
    ("Boralus", "elae", "Offhand/Shield", "2-Item", 1, 90, ["eops", "espb"], "Aegis Shield: +Armor + Spell Block"),
    ("Boralus", "epsh", "Offhand/Shield", "3-Item", 2, 160, ["esls", "eops", "elbp"], "On Attack: Protector of the Silver Hand Stun (`Apsx`/`Apsz`) + Armor/HP"),
    ("Boralus", "esot", "Offhand/Shield", "3-Item", 2, 160, ["eoid", "ersf", "espb"], "Titan Shield: +Armor + Resolve + Spell Resist"),
    ("Boralus", "ehrl", "Helmets", "2-Item", 1, 90, ["eabh", "egsh"], "On Spellcast: Helm of Rimelord Thunder Clap (`Ahrx`/`Ahrz`)"),
    ("Boralus", "eicd", "Trinkets", "2-Item", 1, 90, ["enmi", "erdr"], "Frost Diamond: +Frost Crit + All-Stats"),
    ("Boralus", "ebfh", "Weapons", "3-Item", 2, 160, ["ecss", "egsh", "esfs"], "On Attack: Blade of Frozen Hunger Heal (`Abfa`/`Abfh`) + Frost"),
    ("Boralus", "esof", "Weapons", "3-Item", 2, 160, ["epgb", "enmi", "esbs"], "Passive Aura: Scythe of Frost Aura (`Asof`) + Cleave"),
    ("Boralus", "ecbr", "Weapons", "3-Item", 2, 160, ["epcs", "egsh", "eaaa"], "On Attack: Coldbringer's Reach Frost Nova (`Acrx`/`Acrz`)"),
    ("Boralus", "erhw", "Weapons", "4-Item (Titan)", 4, 260, ["epcs", "enmi", "egsh", "erhe"], "On Attack: Razorice Breath of Fire + Frost Procs (`Ari1`–`Ari4`)"),
    # --- THUNDER BLUFF SMITH (10 recipes) ---
    ("Thunder Bluff", "erug", "Amulets", "2-Item", 1, 90, ["ecav", "erog"], "Ursoc's Gift: high Max HP + Strength + Bear synergy"),
    ("Thunder Bluff", "ehcc", "Helmets", "2-Item", 1, 90, ["ecdl", "ehmc"], "On Attack/Spellcast: Cenarion Circle Heal (`Ace1`–`Ace3`)"),
    ("Thunder Bluff", "egow", "Rings", "2-Item", 1, 90, ["eres", "ejjr"], "Nature Ring: +All Stats + HP Regen"),
    ("Thunder Bluff", "erad", "Rings", "3-Item", 2, 160, ["eres", "ecrr", "eprm"], "Archdruid Ring: +Int + HP/Mana Regen + Spell Amp"),
    ("Thunder Bluff", "ersg", "Rings", "2-Item", 1, 90, ["ersf", "erlr"], "Sacred Grove Ring: +Armor + HP Regen"),
    ("Thunder Bluff", "ehig", "Helmets", "3-Item", 2, 160, ["eabh", "ersf", "eoid"], "Tank Helm: +Armor + HP + Resolve"),
    ("Thunder Bluff", "ecig", "Armor", "3-Item", 2, 160, ["egwh", "ews1", "ecav"], "Tank Chestplate: massive HP + Armor + Regen"),
    ("Thunder Bluff", "esa1", "Armor", "3-Item", 2, 160, ["ews1", "ebtv", "egns"], "On Spellcast: Sanctified Heal + Immolation (`Asc1`/`Asc2`/`Asci`)"),
    ("Thunder Bluff", "edac", "Armor", "3-Item", 2, 160, ["ecgc", "erdr", "ebrp"], "Diamond Chestplate: high Armor + All-Stats + CDR"),
    ("Thunder Bluff", "ezgc", "Weapons", "4-Item (Titan)", 4, 260, ["epow", "ephf", "eame", "eres"], "On Attack: Zandalari Giantcrusher War Stomp (`Azgw`/`Azgx`) + Str"),
    # --- GADGETZAN SMITH (10 recipes) ---
    ("Gadgetzan", "eeh2", "Helmets", "2-Item", 1, 90, ["eeh1", "eccc"], "Engineering Goggles Mk II: +Crit + Int + Vision"),
    ("Gadgetzan", "eeh3", "Helmets", "3-Item", 2, 160, ["eeh1", "erdr", "ereb"], "Master Engineering Goggles: +Crit + Ability Speed + True Sight"),
    ("Gadgetzan", "egzx", "Weapons", "3-Item", 2, 160, ["escs", "eplr", "ereb"], "On Attack: Gnomish Zapper Forked Lightning (`AGZa`/`AGZf`) — ideal Brann gun!"),
    ("Gadgetzan", "eguv", "Gloves", "3-Item", 2, 160, ["eigg", "esfs", "ecrr"], "Vampiric Gloves: +Attack Speed + Lifesteal + Regen"),
    ("Gadgetzan", "ecmg", "Gloves", "3-Item", 2, 160, ["erbg", "etmi", "eplr"], "Active/Proc: Chronomaster Ally Haste / Enemy Slow (`ACGa`/`ACGe`) + AS"),
    ("Gadgetzan", "egop", "Gloves", "3-Item", 2, 160, ["eigg", "eglc", "erdr"], "Perfection Gloves: +Attack Speed + All-Stats + Crit"),
    ("Gadgetzan", "eroa", "Rings", "2-Item", 1, 90, ["eroe", "epgd"], "Assassin Ring: +Crit + Attack Speed + Agi"),
    ("Gadgetzan", "erfa", "Rings", "2-Item", 1, 90, ["ehph", "ewao"], "Adventurer Ring: +MS + Gold/Luck + All-Stats"),
    ("Gadgetzan", "ecof", "Trinkets", "3-Item", 2, 160, ["etmi", "etoo", "esla"], "Cooldown Trinket: +Ability Speed + Crit + AS"),
    ("Gadgetzan", "erho", "Weapons", "4-Item (Titan)", 4, 260, ["ebut", "elbc", "espg", "etoo"], "Legendary Destroyer: +Crit + Lifesteal + Cleave + Attack Damage"),
]

BRANN_OTHER = {
    "IZ10": ("Helmets", "Legacy Field Starter", "Ironforge (legacy)", "Head (Field): +3 Intelligence"),
    "IZ11": ("Armor", "Legacy Field Starter", "Ironforge (legacy)", "Chest (Field): +100 Life"),
    "IZ12": ("Gloves", "Legacy Field Starter", "Ironforge (legacy)", "Gloves (Field): +8% Attack Speed"),
    "IZ13": ("Boots", "Legacy Field Starter", "Ironforge (legacy)", "Boots (Field): +15 Move Speed"),
    "IZ14": ("Rings", "Legacy Field Starter", "Ironforge (legacy)", "Ring (Field): +1 All Attributes"),
    "IZ15": ("Weapons", "Legacy Field Starter", "Ironforge (legacy)", "Primary Gun (Field): +5 Attack Damage"),
    "IZ16": ("Offhand/Shield", "Legacy Field Starter", "Ironforge (legacy)", "Offhand Claw (Field): +3 Attack Damage"),
    "IZ1e": ("Helmets", "Titan Upgrade (Boss Core)", "Ironforge Smith (from IZ17 + Core + 4F)", "Head (Titan): +10 Int, +6% Ability Speed, +4% Spell Crit, True Sight & reveals traps/doors within 600"),
    "IZ1f": ("Armor", "Titan Upgrade (Boss Core)", "Ironforge Smith (from IZ18 + Core + 4F)", "Chest (Titan): +350 HP, +2 Armor, +7% Spell Resist, -15% Boss spell damage"),
    "IZ1g": ("Gloves", "Titan Upgrade (Boss Core)", "Ironforge Smith (from IZ19 + Core + 4F)", "Gloves (Titan): +18% AS, +6% Crit, all channels 25% faster"),
    "IZ1h": ("Boots", "Titan Upgrade (Boss Core)", "Ironforge Smith (from IZ1a + Core + 4F)", "Boots (Titan): +35 MS, +8% Resolve, immune to cold/mud slow"),
    "IZ1i": ("Rings", "Titan Upgrade (Boss Core)", "Ironforge Smith (from IZ1b + Core + 4F)", "Ring (Titan): +4 All Stats, +6% Spell Amp, +3% Spell Vamp"),
    "IZ1j": ("Weapons", "Titan Upgrade (Boss Core)", "Ironforge Smith (from IZ1c + Core + 4F)", "Primary Gun (Titan): +22 Dmg, +100 Range, +10% Crit Damage"),
    "IZ1k": ("Offhand/Shield", "Titan Upgrade (Boss Core)", "Ironforge Smith (from IZ1d + Core + 4F)", "Offhand Claw (Titan, Active [D]): +10 Dmg, +7% Mana Efficiency, once per boss breaks 1 Shield pip"),
    "IZ1t": ("Rings", "Workshop Forge Specialty", "Everlook Workshop Forge (2F / 120g)", "Ring (Relic): +3% Spell Vamp; shots slow enemies by 30% for 3s"),
}

NEVER_PAIR = {
    "ebua": ("Never-Pair (Backpack)", "Patch 3.0 30-slot bag carrier (Brann starter bag)"),
    "ebac": ("Never-Pair (Backpack)", "Patch 3.0 bag carrier"),
    "ebhg": ("Never-Pair (Backpack)", "Campaign hero backpack (Garek)"),
    "ebug": ("Never-Pair (Backpack)", "Campaign hero backpack (Garek)"),
    "ebhi": ("Never-Pair (Backpack)", "Campaign hero backpack (Ilastar)"),
    "ebhl": ("Never-Pair (Backpack)", "Campaign hero backpack (Landen)"),
    "ebul": ("Never-Pair (Backpack)", "Campaign hero backpack (Leonid)"),
    "puhe": ("Never-Pair (Consumable)", "Single-use Potion of Ultimate Healing"),
    "puma": ("Never-Pair (Consumable)", "Single-use Potion of Ultimate Mana"),
    "ccec": ("Never-Pair (Consumable)", "Consumable Elixir of Cunning (`Acec`)"),
    "cegi": ("Never-Pair (Consumable)", "Consumable Elixir of Greater Intelligence (`Acgi`)"),
    "celi": ("Never-Pair (Consumable)", "Consumable Elixir of Lesser Intelligence (`Acli`)"),
    "ccem": ("Never-Pair (Consumable)", "Consumable Elixir of Monster Hunter (`Acem`)"),
    "cese": ("Never-Pair (Consumable)", "Consumable Experimental Serum"),
    "cexp": ("Never-Pair (Consumable)", "Consumable Explosive Barrel"),
    "glxb": ("Never-Pair (Consumable)", "Consumable Glix's Bomb (`Aglx`)"),
    "etrb": ("Never-Pair (Consumable)", "Consumable Restorative Balm (`Arba`)"),
    "epoa": ("Never-Pair (Consumable)", "Consumable Suspicious Concoction"),
    "eefr": ("Never-Pair (Consumable)", "Endless Flask (`Aefr` — clashes with Brann's Field Flask)"),
    "ctoa": ("Never-Pair (Tome)", "Permanent +Agility Tome"),
    "ctoi": ("Never-Pair (Tome)", "Permanent +Intelligence Tome"),
    "ctos": ("Never-Pair (Tome)", "Permanent +Strength Tome"),
    "ttal": ("Never-Pair (Tome)", "Tome of Talent (grants Brann talent points internally)"),
    "ckdk": ("Never-Pair (Key/Quest)", "Campaign Dungeon Key"),
    "ckcm": ("Never-Pair (Key/Quest)", "Campaign Key to Chamber of Mysteries"),
    "cmag": ("Never-Pair (Key/Quest)", "Campaign Magical Key"),
    "cprk": ("Never-Pair (Key/Quest)", "Campaign Prison Key"),
    "cabl": ("Never-Pair (Key/Quest)", "Campaign quest prop (Bandit Lord's Limbs)"),
    "cbmv": ("Never-Pair (Key/Quest)", "Campaign quest prop (Broodmother Venom)"),
    "cccg": ("Never-Pair (Key/Quest)", "Campaign quest prop (Captured Ghoul)"),
    "cccm": ("Never-Pair (Key/Quest)", "Campaign quest prop (`Accm` Consecrated Mixture)"),
    "cdhb": ("Never-Pair (Key/Quest)", "Campaign quest prop (Darkhound Blood)"),
    "cagh": ("Never-Pair (Key/Quest)", "Campaign quest prop (Garithos's Head)"),
    "clom": ("Never-Pair (Key/Quest)", "Campaign quest prop (Lump of Meat)"),
    "cptz": ("Never-Pair (Key/Quest)", "Campaign quest prop (Paladin's Torso)"),
    "cpor": ("Never-Pair (Key/Quest)", "Campaign quest prop (Portal Orb)"),
    "ctat": ("Never-Pair (Key/Quest)", "Campaign quest prop (The Artifact)"),
    "ccvw": ("Never-Pair (Key/Quest)", "Campaign quest prop (Valve Wheel)"),
    "cvdt": ("Never-Pair (Key/Quest)", "Campaign joke/quest prop (Very Very Deep Thoughts)"),
    "cvpe": ("Never-Pair (Key/Quest)", "Campaign quest prop (Vial of Plague Essence)"),
    "cvvb": ("Never-Pair (Key/Quest)", "Campaign quest prop (Vial of Vampire Bat Blood)"),
    "cvfs": ("Never-Pair (Key/Quest)", "Campaign quest prop (Vile Fin Scale)"),
    "peou": ("Never-Pair (Key/Quest)", "Campaign quest material (Essence of Undeath)"),
    "epws": ("Never-Pair (Joke Prop)", "Novelty Painted Wooden Sword"),
    "emcg": ("Never-Pair (Joke Prop)", "Novelty Murloc Costume Gloves"),
    "eauc": ("Never-Pair (Joke Prop)", "Novelty Untakable Candle"),
}

SHOPS_RX = [
    ("Boots", r"boots|greaves|sabatons|sandals|deathwalkers|stormwalkers|march$"),
    ("Gloves", r"gloves|gauntlets|handguards|handwraps|bracers|bindings|talons|claws"),
    ("Helmets", r"helm|hood|headpiece|headwear|circlet|crown|tiara|\bhat\b|\bcap\b|mask|goggles|visage|insignia|skull"),
    ("Armor", r"armor|chest|breastplate|robes|vestments|plate\b|cuirass|leafguard|rags|outfit|mantle|apron|ribcage|dreadplate|leather|hide"),
    ("Offhand/Shield", r"shield|buckler|defender|aegis|bulwark|fortress|protector|guardian|claw|quiver|lantern|knife|shiv|dagger"),
    ("Rings", r"\bring\b|\bband\b|signet|seal of|gift of|ruby|opal$|energy band"),
    ("Amulets", r"necklace|amulet|pendant|talisman|favor|mark of|totem|eye$|gift$|charm"),
    ("Weapons", r"sword|blade|axe|hammer|mace|staff|wand|bow|cleaver|club|flail|lance|javelin|rapier|kris|"
                r"scythe|scepter|warclub|knives|conqueror|judgment|flame$|glaive|pickaxe|might|jordan|"
                r"kingbreaker|daybreaker|deathwhisper|nightfall|razorice|ravage|plaguewrought|essencium|gravelight|selene|"
                r"soulstealer|zapper|shooter|giantcrusher|screecher|spellblade|reach|edge"),
]


def guess_slot(code, name):
    low = name.lower()
    for g, rx in SHOPS_RX:
        if re.search(rx, low):
            return g
    return "Trinkets"


def recipe_id_for_index(idx):
    digits = "0123456789abcdefghijklmnopqrstuvwxyz"
    prefixes = ["IZr", "IZs", "IZt"]
    return prefixes[idx // 36] + digits[idx % 36]


def basic_voucher_id(idx):
    digits = "0123456789abcdefghijklmnopqrstuvwxyz"
    prefixes = ["IZ2", "IZ3", "IZ4"]
    return prefixes[idx // 36] + digits[idx % 36]


def active_voucher_id(idx):
    digits = "0123456789abcdefghijklmnopqrstuvwxyz"
    return "IZ5" + digits[idx]


VOUCHER_SLOT_ICONS = {
    "Weapons": "ReplaceableTextures\\CommandButtons\\BTNSteelMelee.blp",
    "Offhand/Shield": "ReplaceableTextures\\CommandButtons\\BTNSteelArmor.blp",
    "Helmets": "ReplaceableTextures\\CommandButtons\\BTNHelmOfValor.blp",
    "Armor": "ReplaceableTextures\\CommandButtons\\BTNThoriumArmor.blp",
    "Gloves": "ReplaceableTextures\\CommandButtons\\BTNGloves.blp",
    "Boots": "ReplaceableTextures\\CommandButtons\\BTNBootsOfSpeed.blp",
    "Rings": "ReplaceableTextures\\CommandButtons\\BTNRingGreen.blp",
    "Amulets": "ReplaceableTextures\\CommandButtons\\BTNAmulet.blp",
    "Trinkets": "ReplaceableTextures\\CommandButtons\\BTNCrystalBall.blp",
}

VOUCHER_NAME_ICONS = [
    ("dagger", "ReplaceableTextures\\CommandButtons\\BTNDaggerOfEscape.blp"),
    ("knife", "ReplaceableTextures\\CommandButtons\\BTNDaggerOfEscape.blp"),
    ("knives", "ReplaceableTextures\\CommandButtons\\BTNDaggerOfEscape.blp"),
    ("shiv", "ReplaceableTextures\\CommandButtons\\BTNDaggerOfEscape.blp"),
    ("claw", "ReplaceableTextures\\CommandButtons\\BTNClawsOfAttack.blp"),
    ("wand", "ReplaceableTextures\\CommandButtons\\BTNWandOfCyclone.blp"),
    ("staff", "ReplaceableTextures\\CommandButtons\\BTNStaffOfSanctuary.blp"),
    ("axe", "ReplaceableTextures\\CommandButtons\\BTNOrcMeleeUpOne.blp"),
    ("cleaver", "ReplaceableTextures\\CommandButtons\\BTNOrcMeleeUpTwo.blp"),
    ("pickaxe", "ReplaceableTextures\\CommandButtons\\BTNThoriumMelee.blp"),
    ("flail", "ReplaceableTextures\\CommandButtons\\BTNThoriumMelee.blp"),
    ("mace", "ReplaceableTextures\\CommandButtons\\BTNHammer.blp"),
    ("club", "ReplaceableTextures\\CommandButtons\\BTNHammer.blp"),
    ("shield", "ReplaceableTextures\\CommandButtons\\BTNDefend.blp"),
    ("buckler", "ReplaceableTextures\\CommandButtons\\BTNDefend.blp"),
    ("robe", "ReplaceableTextures\\CommandButtons\\BTNRobeOfTheMagi.blp"),
    ("mantle", "ReplaceableTextures\\CommandButtons\\BTNMantleOfIntelligence.blp"),
    ("circlet", "ReplaceableTextures\\CommandButtons\\BTNCirclet.blp"),
    ("hood", "ReplaceableTextures\\CommandButtons\\BTNCloak.blp"),
    ("goggles", "ReplaceableTextures\\CommandButtons\\BTNEngineeringUpgrade.blp"),
    ("skull", "ReplaceableTextures\\CommandButtons\\BTNGuldanSkull.blp"),
    ("frost", "ReplaceableTextures\\CommandButtons\\BTNOrbOfFrost.blp"),
    ("ice", "ReplaceableTextures\\CommandButtons\\BTNOrbOfFrost.blp"),
    ("glacial", "ReplaceableTextures\\CommandButtons\\BTNOrbOfFrost.blp"),
    ("fire", "ReplaceableTextures\\CommandButtons\\BTNOrbOfFire.blp"),
    ("flame", "ReplaceableTextures\\CommandButtons\\BTNOrbOfFire.blp"),
    ("lightning", "ReplaceableTextures\\CommandButtons\\BTNOrbOfLightning.blp"),
    ("storm", "ReplaceableTextures\\CommandButtons\\BTNOrbOfLightning.blp"),
    ("shadow", "ReplaceableTextures\\CommandButtons\\BTNOrbOfDarkness.blp"),
    ("twilight", "ReplaceableTextures\\CommandButtons\\BTNOrbOfDarkness.blp"),
    ("orb", "ReplaceableTextures\\CommandButtons\\BTNOrbOfFrost.blp"),
]


def pick_voucher_icon(code, name, slot):
    p = P3_DIR / f"{code}.json"
    if p.exists():
        try:
            d = json.loads(p.read_text(encoding="utf-8"))
            ic = next((m.get("Value") for m in d.get("Modifications", []) if m.get("Id") == "iico"), None)
            if ic:
                return ic
        except Exception:
            pass
    low = name.lower()
    for kw, ic in VOUCHER_NAME_ICONS:
        if kw in low:
            return ic
    return VOUCHER_SLOT_ICONS.get(slot, "ReplaceableTextures\\CommandButtons\\BTNCrystalBall.blp")


# Match a thematic real .blp source icon from /run/sandbox/source for each crafted recipe
SLOT_KEYWORDS = {
    "Weapons": ["sword", "blade", "axe", "hammer", "staff", "gun", "rifle", "blunderbuss", "mace", "glaive", "wand", "scythe"],
    "Offhand/Shield": ["shield", "claw", "dagger", "buckler", "aegis", "quiver", "lantern", "defender"],
    "Helmets": ["helm", "crown", "hood", "goggles", "tiara", "circlet", "mask", "hat"],
    "Armor": ["armor", "plate", "robe", "vest", "coat", "chest", "mantle", "mail"],
    "Gloves": ["glove", "gauntlet", "bracer", "hand", "talon"],
    "Boots": ["boot", "greave", "sandal", "sabaton"],
    "Rings": ["ring", "signet", "band", "seal", "gem"],
    "Amulets": ["amulet", "neck", "pendant", "talisman", "totem", "medallion"],
    "Trinkets": ["orb", "gem", "fire", "ice", "storm", "heart", "rune", "crystal"],
}


def pick_base_icon_path(name, slot, all_src_icons, used_fallback_idx):
    low = name.lower()
    # Try matching strong keywords from item name first
    tokens = [t for t in re.findall(r"[a-z]{4,}", low) if t not in ("from", "with", "that", "into", "item", "relic", "titan")]
    for tok in tokens:
        for stem_low, p in all_src_icons:
            if tok in stem_low:
                return p
    # Otherwise pick distinct icon matching slot keywords
    kws = SLOT_KEYWORDS.get(slot, ["item"])
    slot_pool = [p for stem_low, p in all_src_icons if any(k in stem_low for k in kws)]
    if slot_pool:
        return slot_pool[used_fallback_idx % len(slot_pool)]
    return all_src_icons[used_fallback_idx % len(all_src_icons)][1]


def load_icon_rgb(path):
    try:
        arr = read_blp(path)
        rgb = np.clip(arr[..., :3] * 255.0, 0, 255).astype(np.uint8)
        im = Image.fromarray(rgb, mode="RGB").resize((64, 64), Image.LANCZOS)
        return im
    except Exception:
        im = Image.new("RGB", (64, 64), (72, 54, 38))
        return im


def apply_recipe_badge(im):
    """Add an unmistakable gilded parchment border + golden Scroll corner badge so Recipes look distinct at a glance."""
    out = im.copy()
    d = ImageDraw.Draw(out)
    # 1) Warm golden parchment frame (4 px)
    d.rectangle([0, 0, 63, 63], outline=(110, 74, 24), width=1)
    d.rectangle([1, 1, 62, 62], outline=(245, 206, 98), width=2)
    d.rectangle([3, 3, 60, 60], outline=(140, 96, 32), width=1)
    # 2) Top-left small golden corner bracket
    d.rectangle([3, 3, 12, 5], fill=(255, 224, 120))
    d.rectangle([3, 3, 5, 12], fill=(255, 224, 120))
    # 3) Bottom-right crisp Scroll Badge (24x24 dark backing + cream parchment scroll + ink lines)
    d.rectangle([38, 38, 61, 61], fill=(32, 22, 12), outline=(245, 206, 98), width=1)
    # Parchment scroll body
    d.rectangle([42, 41, 57, 58], fill=(238, 214, 152), outline=(120, 82, 32), width=1)
    # Top & bottom scroll rollers
    d.rectangle([40, 40, 59, 43], fill=(212, 174, 92), outline=(92, 60, 20), width=1)
    d.rectangle([40, 56, 59, 59], fill=(212, 174, 92), outline=(92, 60, 20), width=1)
    # Ink writing lines on the scroll
    d.line([45, 46, 54, 46], fill=(95, 58, 22), width=1)
    d.line([45, 49, 54, 49], fill=(95, 58, 22), width=1)
    d.line([45, 52, 52, 52], fill=(160, 48, 30), width=1)
    return out


def make_disbtn(im):
    arr = np.asarray(im, dtype=np.float32) * 0.42
    # Darken outer border slightly like stock WC3 DISBTN icons
    arr[:4, :] *= 0.4
    arr[-4:, :] *= 0.4
    arr[:, :4] *= 0.4
    arr[:, -4:] *= 0.4
    return np.clip(arr, 0, 255).astype(np.uint8)


def esc_cs(s):
    return s.replace("\\", "\\\\").replace('"', '\\"')


def main():
    rows = [l.split("\t") for l in TSV.read_text(encoding="utf-8").splitlines() if l and l[0] != "#"]
    patch3 = {r[0]: r[2] for r in rows if r[1] == "item"}
    brann = {}
    for p in sorted(P3_DIR.glob("IZ1*.json")):
        d = json.loads(p.read_text(encoding="utf-8"))
        name = next((m.get("Value") for m in d.get("Modifications", []) if m.get("Id") == "unam"), "?")
        brann[p.stem] = name
    all_items = {**patch3, **brann}

    active_to_ws = {v[0]: ws for ws, v in DIRECT_ACTIVES.items()}
    basic_to_ws = {}
    basic_desc = {}
    basic_slot = {}
    for ws, info in WORKSHOPS.items():
        used = len(info["items"]) + 1 + (3 if ws == "Ironforge" else 0)
        assert used <= 9, f"{ws} exceeds 9 slots: {used}"
        for code, slot, desc in info["items"]:
            assert code in patch3, f"Unknown basic code {code}"
            assert code not in basic_to_ws, f"Duplicate basic code {code}"
            assert code not in active_to_ws, f"Collision basic & active {code}"
            basic_to_ws[code] = ws
            basic_desc[code] = desc
            basic_slot[code] = slot

    # Verify all 78 recipes & collect readable source icons (skip unreadable BLPs so no flat brown fallbacks happen)
    all_src_icons = []
    if SRC_BTN.exists():
        for p in sorted(SRC_BTN.glob("BTN*.blp")):
            if p.stat().st_size > 200 and not p.name.startswith("BTNRecipe_"):
                try:
                    read_blp(p)
                except Exception:
                    continue
                all_src_icons.append((p.stem.lower(), p))

    IMP_BTN.mkdir(parents=True, exist_ok=True)
    IMP_DIS.mkdir(parents=True, exist_ok=True)
    # Remove any stale generated recipe or workshop voucher JSONs
    for pref in ("IZr", "IZs", "IZt", "IZ2", "IZ3", "IZ4", "IZ5"):
        for old in P3_DIR.glob(f"{pref}*.json"):
            old.unlink()

    # Pre-index which Smith recipes use each basic component for clear workshop tooltips
    used_in_recipes = {}
    for smith, out_c, slot, tier, fav, gold, ins, note in RECIPES:
        for ic in ins:
            used_in_recipes.setdefault(ic, []).append(f"{all_items[out_c]} ({smith})")

    # Generate inert rag1 shop vouchers for all 106 basic components (IZ20..IZ4x) and 14 Direct Actives (IZ50..IZ5d).
    # Patch 3.0 raw e* items fail to deliver reliably via AddItemToStock on a shop, while OldId="rag1" items (like the
    # 78 working Smith recipes) sell cleanly every time and are immediately swapped for CreateItem(realId) in RecipeEngine.
    basic_vouchers = {}   # real code -> (voucher_id, gold)
    active_vouchers = {}  # ws -> voucher_id
    b_idx = 0
    for ws_idx, (ws, info) in enumerate(WORKSHOPS.items()):
        # 1) Direct Favor Active voucher (IZ50..IZ5d)
        ac, a_slot, a_fav, a_gold, a_desc = DIRECT_ACTIVES[ws]
        av_id = active_voucher_id(ws_idx)
        active_vouchers[ws] = av_id
        a_name = all_items[ac]
        a_icon = pick_voucher_icon(ac, a_name, a_slot)
        a_tip = (
            f"|cffffcc00Direct Active ({a_slot})|r -- Costs |cffffd040{a_fav} Favor|r + {a_gold} gold.|n"
            f"{a_desc.replace('`', '')}|n|n"
            f"Equips automatically on purchase (no recipe needed)."
        )
        a_obj = {
            "OldId": "rag1",
            "NewId": av_id,
            "Unk": [0],
            "Modifications": [
                field("unam", a_name, TEXT),
                field("iabi", "", TEXT),
                field("igol", a_gold), field("ilum", 0),
                field("iusa", 0), field("ipow", 0), field("isel", 1),
                field("iper", 0), field("idro", 1), field("ipaw", 1),
                field("isst", 1), field("isto", 1), field("istr", 5),
                field("iico", a_icon, TEXT),
                field("utip", f"|cffffcc00{a_name}|r ({a_fav} Favor)", TEXT),
                field("utub", a_tip, TEXT),
            ],
        }
        (P3_DIR / f"{av_id}.json").write_text(json.dumps(a_obj, indent=2, ensure_ascii=False), encoding="utf-8")

        # 2) Basic component vouchers (IZ20..IZ4x)
        for code, b_slot, b_desc in info["items"]:
            bv_id = basic_voucher_id(b_idx)
            b_idx += 1
            b_gold = 80 if ("Proc:" in b_desc or "On Attack:" in b_desc or "On Spellcast:" in b_desc or "Aura:" in b_desc) else 60
            basic_vouchers[code] = (bv_id, b_gold)
            b_name = all_items[code]
            b_icon = pick_voucher_icon(code, b_name, b_slot)
            rec_list = used_in_recipes.get(code, [])
            rec_line = ("|n|n|cffffcc00Used in Smith Recipes:|r|n  - " + "|n  - ".join(rec_list[:5])) if rec_list else ""
            if len(rec_list) > 5:
                rec_line += f"|n  ...and {len(rec_list) - 5} more"
            b_tip = (
                f"|cff80d8ffBasic Component ({b_slot})|r -- {b_gold} gold (0 Favor).|n"
                f"{b_desc.replace('`', '')}{rec_line}"
            )
            b_obj = {
                "OldId": "rag1",
                "NewId": bv_id,
                "Unk": [0],
                "Modifications": [
                    field("unam", b_name, TEXT),
                    field("iabi", "", TEXT),
                    field("igol", b_gold), field("ilum", 0),
                    field("iusa", 0), field("ipow", 0), field("isel", 1),
                    field("iper", 0), field("idro", 1), field("ipaw", 1),
                    field("isst", 1), field("isto", 1), field("istr", 5),
                    field("iico", b_icon, TEXT),
                    field("utip", f"Buy {b_name}", TEXT),
                    field("utub", b_tip, TEXT),
                ],
            }
            (P3_DIR / f"{bv_id}.json").write_text(json.dumps(b_obj, indent=2, ensure_ascii=False), encoding="utf-8")

    crafted_info = {}
    recipe_records = []
    preview_tiles = []

    for idx, (smith, out_c, slot, tier, fav, gold, ins, note) in enumerate(RECIPES):
        assert out_c in all_items, f"Unknown recipe output {out_c}"
        assert out_c not in basic_to_ws and out_c not in active_to_ws
        assert out_c not in crafted_info
        ws_set = {basic_to_ws[ic] for ic in ins}
        assert len(ws_set) >= 2, f"Recipe {out_c} uses only 1 workshop: {ws_set}"
        rec_id = recipe_id_for_index(idx)
        out_name = all_items[out_c]
        crafted_info[out_c] = (smith, slot, tier, fav, gold, ins, note, rec_id)

        # Generate scroll-badged BTN + DISBTN BLP icons
        icon_name = f"BTNRecipe_{out_c}.blp"
        dis_name = f"DISBTNRecipe_{out_c}.blp"
        if all_src_icons:
            src_p = pick_base_icon_path(out_name, slot, all_src_icons, idx)
            base_im = load_icon_rgb(src_p)
        else:
            base_im = Image.new("RGB", (64, 64), (80, 60, 40))
        badged = apply_recipe_badge(base_im)
        btn_path = IMP_BTN / icon_name
        dis_path = IMP_DIS / dis_name
        write_blp(btn_path, np.asarray(badged, dtype=np.float32) / 255.0)
        write_blp(dis_path, make_disbtn(badged).astype(np.float32) / 255.0)
        # Round-trip verify BLP brightness so uint8/float clipping can never whiten icons again!
        rt = read_blp(btn_path)
        rt_mean = float(rt[..., :3].mean())
        assert 0.05 < rt_mean < 0.85, f"BLP {icon_name} brightness out of range: {rt_mean:.3f}"
        if len(preview_tiles) < 24:
            preview_tiles.append(Image.fromarray(np.clip(rt[..., :3] * 255.0, 0, 255).astype(np.uint8), mode="RGB"))

        # Build Recipe item JSON (OldId="rag1", passive inert scroll, iusa=0, no '<digit' tags!)
        comp_lines = "|n".join(f"  - {all_items[ic]} ({basic_to_ws[ic]})" for ic in ins)
        tip = (
            f"|cffffcc00Recipe ({tier})|r -- Costs |cffffd040{fav} Favor|r + {gold} gold.|n"
            f"|cff80d8ffResult:|r {out_name} ({slot})|n"
            f"{note.replace('`', '')}|n|n"
            f"|cffffcc00Requires Components (from {len(ws_set)} Workshops):|r|n"
            f"{comp_lines}|n|n"
            f"Auto-forges immediately when you carry all components (or hold in bag to forge on final pickup)."
        )
        obj = {
            "OldId": "rag1",
            "NewId": rec_id,
            "Unk": [0],
            "Modifications": [
                field("unam", f"Recipe: {out_name}", TEXT),
                field("iabi", "", TEXT),
                field("igol", gold), field("ilum", 0),
                field("iusa", 0), field("ipow", 0), field("isel", 1),
                field("iper", 0), field("idro", 1), field("ipaw", 1),
                field("isst", 1), field("isto", 1), field("istr", 5),
                field("iico", f"ReplaceableTextures\\CommandButtons\\{icon_name}", TEXT),
                field("utip", f"|cffffcc00Recipe:|r {out_name} ({fav} Favor)", TEXT),
                field("utub", tip, TEXT),
            ],
        }
        (P3_DIR / f"{rec_id}.json").write_text(json.dumps(obj, indent=2, ensure_ascii=False), encoding="utf-8")
        recipe_records.append((smith, rec_id, out_c, out_name, fav, gold, ins))

    # Save 6x4 preview mosaic of generated scroll-badged recipe icons to /home/agent/outbox
    if preview_tiles:
        OUTBOX_PREVIEW.parent.mkdir(parents=True, exist_ok=True)
        cols, rows_n = 6, 4
        sheet = Image.new("RGB", (cols * 68 + 4, rows_n * 68 + 4), (24, 20, 18))
        for i, im in enumerate(preview_tiles[: cols * rows_n]):
            sheet.paste(im, (4 + (i % cols) * 68, 4 + (i // cols) * 68))
        sheet.save(OUTBOX_PREVIEW)

    # Emit compact C# RecipeData.g.cs (low static field count for CSharp.lua!)
    ws_names = list(WORKSHOPS.keys())
    ws_basics = []
    ws_basic_vouchers = []
    ws_basic_golds = []
    ws_act_ids = []
    ws_act_vouchers = []
    ws_act_fav = []
    ws_act_gold = []
    for ws in ws_names:
        b_codes = [c for c, _, _ in WORKSHOPS[ws]["items"]]
        ws_basics.append(",".join(b_codes))
        ws_basic_vouchers.append(",".join(basic_vouchers[c][0] for c in b_codes))
        ws_basic_golds.append(",".join(str(basic_vouchers[c][1]) for c in b_codes))
        ac, _, af, ag, _ = DIRECT_ACTIVES[ws]
        ws_act_ids.append(ac)
        ws_act_vouchers.append(active_vouchers[ws])
        ws_act_fav.append(af)
        ws_act_gold.append(ag)

    cs = [
        "// <auto-generated> tools/shattered-legacies/content/brann_recipes.py -- do not edit </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment",
        "{",
        "  // 0.89.5: Compact runtime catalog for 14 Workshops (106 basic items + 14 direct Favor actives, rag1 vouchers) and 8 Smiths (78 recipes).",
        "  internal static class RecipeData",
        "  {",
        "    internal static string[] WorkshopNames = {",
        "      " + ", ".join(f'"{esc_cs(w)}"' for w in ws_names),
        "    };",
        "    internal static string[] WorkshopBasicCsv = {",
        "      " + ", ".join(f'"{esc_cs(s)}"' for s in ws_basics),
        "    };",
        "    internal static string[] WorkshopBasicVoucherCsv = {",
        "      " + ", ".join(f'"{esc_cs(s)}"' for s in ws_basic_vouchers),
        "    };",
        "    internal static string[] WorkshopBasicGoldCsv = {",
        "      " + ", ".join(f'"{esc_cs(s)}"' for s in ws_basic_golds),
        "    };",
        "    internal static string[] WorkshopActiveId = {",
        "      " + ", ".join(f'"{esc_cs(s)}"' for s in ws_act_ids),
        "    };",
        "    internal static string[] WorkshopActiveVoucherId = {",
        "      " + ", ".join(f'"{esc_cs(s)}"' for s in ws_act_vouchers),
        "    };",
        "    internal static int[] WorkshopActiveFavor = { " + ", ".join(str(x) for x in ws_act_fav) + " };",
        "    internal static int[] WorkshopActiveGold = { " + ", ".join(str(x) for x in ws_act_gold) + " };",
        "",
        "    // Parallel arrays for all 78 Smith Recipes",
        "    internal static string[] RecipeSmith = {",
        *[f'      "{esc_cs(r[0])}",' for r in recipe_records],
        "    };",
        "    internal static string[] RecipeItemId = {",
        *[f'      "{r[1]}",' for r in recipe_records],
        "    };",
        "    internal static string[] RecipeOutId = {",
        *[f'      "{r[2]}",' for r in recipe_records],
        "    };",
        "    internal static string[] RecipeOutName = {",
        *[f'      "{esc_cs(r[3])}",' for r in recipe_records],
        "    };",
        "    internal static int[] RecipeFavor = { " + ", ".join(str(r[4]) for r in recipe_records) + " };",
        "    internal static int[] RecipeGold = { " + ", ".join(str(r[5]) for r in recipe_records) + " };",
        "    internal static string[] RecipeInputsCsv = {",
        *[f'      "{",".join(r[6])}",' for r in recipe_records],
        "    };",
        "    internal static string[] RecipeInputsDesc = {",
        *[f'      "{esc_cs(", ".join(all_items[ic] + " (" + basic_to_ws[ic] + ")" for ic in r[6]))}",' for r in recipe_records],
        "    };",
        "  }",
        "}",
        "",
    ]
    CS_OUT.write_text("\n".join(cs), encoding="utf-8")

    # Emit docs/BRANN_ITEMS.md (Complete 398-item Slot-Categorized Abilities Catalog)
    accounted = set(basic_to_ws) | set(active_to_ws) | set(crafted_info) | set(BRANN_OTHER) | set(NEVER_PAIR)
    unpaired = sorted(set(all_items) - accounted, key=lambda c: (all_items[c], c))
    assert len(accounted) + len(unpaired) == len(all_items)

    md = [
        "# Brann Bronzebeard & Explorers' League -- Complete Patch 3.0 Item, Workshop & Smith Recipe Catalog",
        "",
        "Generated by `tools/shattered-legacies/content/brann_recipes.py` (do not edit by hand).",
        "",
        "## Patch 3.0 Equipment Slots (`common.j`)",
        "- **9 fixed engine slots**: `Head (0)`, `Chest (1)`, `Gloves (2)`, `Boots (3)`, `Ring 1 (4)`, `Ring 2 (5)`, **`Primary (6)`**, **`Offhand (7)`**, `Trinket (8)`.",
        "- **Offhand Dual-Wield**: Slot 7 (`Offhand`) accepts **BOTH Offhand Weapons (Daggers, Knives, Claws, Throwing Knives, Shortblades, Flails, Lanterns) AND Shields**, allowing Brann to dual-wield Gun + Knife/Claw while keeping Shields and Caster/Wand items intact for alternate builds and future heroes.",
        "",
        "## 1. 14 Workshops Overview & Slot Budget",
        "- **14 Workshops** (including **Stormwind** at `(9856, -10496)`): `11` item slots minus `Dig` & `Odd Job` = **9 usable slots** (`1` Direct Favor Active 3.0 Item + `7–8` Gold-only Basic Components; Ironforge keeps `phea`, `pman`, `bspd` + 5 basics + 1 Active).",
        "",
        "| # | Workshop | Regional Theme | Slots | Direct Active Item (Favor, No Recipe) | Basic Components (Gold Only, 0 Favor) |",
        "|---|---|---|---|---|---|",
    ]
    for idx, (ws, info) in enumerate(WORKSHOPS.items(), 1):
        ac, _, af, ag, _ = DIRECT_ACTIVES[ws]
        used = len(info["items"]) + 1 + (3 if ws == "Ironforge" else 0)
        basics = ", ".join(f"`{c}` {all_items[c]}" for c, _, _ in info["items"])
        if ws == "Ironforge":
            basics = "`phea`, `pman`, `bspd`, " + basics
        md.append(f"| {idx} | **{ws}** | {info['theme']} | {used}/9 | **`{ac}` {all_items[ac]}** ({af}F/{ag}g) | {basics} |")

    md += [
        "",
        "## 2. 14 Direct Active 3.0 Ability Items (1 per Workshop -- Favor Only, No Recipe)",
        "",
        "| Workshop | ID | Item Name | Slot | Cost | Active Ability & Passive 3.0 Stat |",
        "|---|---|---|---|---|---|",
    ]
    for ws, (c, sl, fav, gold, desc) in DIRECT_ACTIVES.items():
        md.append(f"| **{ws}** | `{c}` | **{all_items[c]}** | {sl} | {fav}F / {gold}g | {desc} |")

    md += [
        "",
        f"## 3. Master Smith Recipe Table ({len(RECIPES)} Recipes across 8 Smiths -- All Require >=2 Workshops + Favor)",
        "",
        "| Smith | Recipe ID | Tier | Cost | Output Item (`ID`) | Slot | Abilities & Effects | Required Basic Components (Workshop) |",
        "|---|---|---|---|---|---|---|---|",
    ]
    for idx, (smith, out_c, slot, tier, fav, gold, ins, note) in enumerate(RECIPES):
        rec_id = recipe_id_for_index(idx)
        in_str = " + ".join(f"`{ic}` {all_items[ic]} (*{basic_to_ws[ic]}*)" for ic in ins)
        md.append(f"| {smith} | `{rec_id}` | {tier} | {fav}F/{gold}g | **{all_items[out_c]}** (`{out_c}`) | {slot} | {note} | {in_str} |")

    md += [
        "",
        f"## 4. Complete {len(all_items)}-Item Master Catalog by Slot Category",
        "",
    ]
    slot_order = ["Weapons", "Offhand/Shield", "Helmets", "Armor", "Gloves", "Boots", "Rings", "Amulets", "Trinkets"]
    cat_rows = {s: [] for s in slot_order}
    for c, name in sorted(all_items.items(), key=lambda kv: (kv[1], kv[0])):
        if c in NEVER_PAIR:
            continue
        if c in active_to_ws:
            ws = active_to_ws[c]
            _, sl, fav, gold, desc = DIRECT_ACTIVES[ws]
            cat_rows[sl].append((c, name, "Direct Active", f"{ws} ({fav}F/{gold}g)", desc))
        elif c in basic_to_ws:
            ws = basic_to_ws[c]
            cat_rows[basic_slot[c]].append((c, name, "Basic Component", f"{ws} (Gold only)", basic_desc[c]))
        elif c in crafted_info:
            smith, sl, tier, fav, gold, ins, note, rec_id = crafted_info[c]
            cat_rows[sl].append((c, name, f"Recipe ({tier})", f"{smith} Smith (`{rec_id}`, {fav}F/{gold}g)", note))
        elif c in BRANN_OTHER:
            sl, role, src, desc = BRANN_OTHER[c]
            cat_rows[sl].append((c, name, role, src, desc))
        else:
            sl = guess_slot(c, name)
            ab = P3_ABILITIES.get(c, "Passive Patch 3.0 stats (no named proc in `patch3_objects.tsv`)")
            cat_rows[sl].append((c, name, "Unpaired", "-- (future recipe / loot)", ab))

    for sl in slot_order:
        lst = cat_rows[sl]
        title = "Weapons (Primary -- Slot 6)" if sl == "Weapons" else ("Offhand Weapons & Shields (Slot 7 -- Dual-Wield & Shields)" if sl == "Offhand/Shield" else sl)
        md.append(f"### {title} ({len(lst)} items)")
        md.append("")
        md.append("| ID | Name | Role | Source | Abilities & Effects |")
        md.append("|---|---|---|---|---|")
        for c, name, role, src, ab in lst:
            md.append(f"| `{c}` | {name} | {role} | {src} | {ab} |")
        md.append("")

    md += [
        f"### Never-Pair Items ({len(NEVER_PAIR)} Patch 3.0 Items + 5 Boss Cores)",
        "",
        "| ID | Name | Category | Reason / Effect |",
        "|---|---|---|---|",
    ]
    for c, (cat, reason) in sorted(NEVER_PAIR.items(), key=lambda kv: (kv[1][0], all_items[kv[0]])):
        md.append(f"| `{c}` | {all_items[c]} | {cat} | {reason} |")
    md.append("| `IZjb`–`IZjh` | 5 Boss Cores (Ironaya, Stitches, Thermaplugg, Behemoth, Immol'thar) | Boss Cores | Earned from Brann bosses; consumed directly by Ironforge Titan upgrades |")
    md.append("")

    MD_OUT.write_text("\n".join(md), encoding="utf-8")
    print(f"brann_recipes.py: wrote {len(recipe_records)} recipes + {len(recipe_records)*2} BLP icons, RecipeData.g.cs, and docs/BRANN_ITEMS.md ({len(all_items)} items).")


if __name__ == "__main__":
    main()
