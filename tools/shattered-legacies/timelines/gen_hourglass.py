"""Hourglass of Fate: writes its map data and the matching C# constants.

Usage (repo root):  python3 tools/shattered-legacies/timelines/gen_hourglass.py
Writes
  mapdata/WarcraftLegacies/UnitData/nZh0.json        the Hourglass of Fate (building, one per player slot, by code)
  mapdata/WarcraftLegacies/UpgradeData/RZd1..RZdH    one DECISION research per turning point (researched at the Hourglass)
  mapdata/WarcraftLegacies/UpgradeData/RZc1..RZcH    one CONDITION tech per turning point (a dummy, granted by code when
                                                      the trigger fired; the decision requires it -> greyed out until then)
  src/WarcraftLegacies.Source/ShatteredLegacies/Timelines/Core/HourglassData.g.cs   the ids as C# constants
Edit TURNING_POINTS (and the building below), then re-run. Ids follow the fork's ID rule (second character Z, third
a lowercase letter -- docs/WARCRAFT_LEGACIES_UPSTREAM.md).
"""
import json
import os
import struct

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
CS = os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies", "Timelines", "Core", "HourglassData.g.cs")

BUILDING = "nZh0"
WL_RESEARCHES = ["R0XZ"]  # WL's own turning-point researches on the Hourglass (Scarlet Crusade; Theramore is now a Timeline fallback)
ICONS = "ReplaceableTextures\\CommandButtons\\"
# 0.88.2: bottom-to-top Hourglass layout (row 2 y=2 first, then row 1 y=1, then row 0 y=0).
# Default primary turning point is (0, 2); secondary turning points on the same faction use (1, 2).
# 0.89.0: (2, 0) and (3, 0) belong to the Fel Horde's Demon Gates; (3, 1) is free and used by Brann's
# Explorers' League commission ability (AZja, added dynamically when Brann is active).
BUTTONS = {"Forsaken": (1, 2), "LordaeronScarletHarbour": (1, 2), "HourOfMadness": (1, 2)}

# 0.88.0 (maintainer): ELITE CHOICES. WL's own (one of two elite types per faction, ResearchManager.RegisterIncompatibleSet)
# are also researched at the Hourglass -- the same research, so the lock is the same:
WL_ELITE = ["RV01", "RV02", "RK01", "RK02", "RT01", "RT02", "RZ03", "RZo1", "ZB24", "ZB74", "ZBHS", "ZBML", "TP28",
            "TP29"]
# ... and a new one for every faction with two elite-tier units: a faction can only have ONE elite unit, the other is
# locked (Events/EliteChoices.cs holds the units). key, choice A (title, icon), choice B (title, icon). Buttons (2, 2) and
# (3, 2); open from turn 10 (the condition RZe0, granted by code).
ELITE_CONDITION = "RZe0"
# 0.88.0: other researches on the Hourglass (content_088.py + Garithos Frozen Throne choices)
EXTRA = ["RZq2", "RZgX", "RZgY", "RZx8", "RZy6"]  # 0.81.2: RZx8 Fell the Ashenvale Line; 0.81.3: RZy6 Portal to Orgrimmar
# 0.80.4 (TODO C1): the southern kingdoms' vote to leave the Great Alliance (Events/GreatAlliance.cs limits it to
# Stormwind, Ironforge and Kul Tiras while the alliance stands). Button (3, 0): free on their Hourglasses.
LEAVE_ALLIANCE = "RZa1"
LEAVE_ALLIANCE_TEXT = ("Your kingdom votes to leave the Great Alliance. It breaks only when every southern kingdom still "
                       "in it (Stormwind, Ironforge, Kul Tiras) has voted. A truce follows -- 25 minutes before minute 30, "
                       "or 20 minutes from minute 30 on -- without shared vision, the Thandol Span sealed. "
                       "When it ends, North and South are at war. The vote cannot be taken back.")
# 0.83.0 (N22): Late-game diplomatic accords at button (2, 1) (Events/DiplomaticAccords.cs)
KALDOREI_ACCORD = ("RZdM", "RZcM", "Join the Kaldorei Accord",
                   "Vote to unite the South Alliance and the Night Elves under the Kaldorei Accord. Forms once every "
                   "living member of both sides has voted (requires minute 50 and the Great Alliance dissolved). "
                   "Once joined, no member may leave.",
                   "Minute 50 and the Great Alliance dissolved", "BTNTyrande")
FORM_THE_HORDE = ("RZdN", "RZcN", "Form the Horde",
                  "Vote to unite the Orcish Horde, Tauren Tribes, Trolls, free Forsaken, and Sunfury into one Horde. "
                  "Forms once at least three eligible members (including all living core Horde) have voted. "
                  "Once joined, no member may leave.",
                  "Free Forsaken or Sunfury present", "BTNThrall")
# 0.87.0 (N20): Scourge Flying Citadels research at button (2, 0) (Events/ScourgeFlyingCitadels.cs; hidden for non-Scourge in EliteChoices)
SCOURGE_CITADELS = ("RZas", "RZat", "Launch the Flying Citadels",
                    "Deploy Naxxramas over Duskwood, followed by Naxxanar over Loch Modan and Kolramas over Drustvar "
                    "8 minutes apart. Requires Dalaran and Lordaeron to have used their fallbacks.",
                    "Dalaran and Lordaeron have used their fallbacks", "BTNNecropolis")
# 0.88.0 / 0.88.1: Theramore mutually exclusive Hourglass pivots (DalaranFallback.cs; hidden for non-Dalaran in EliteChoices)
HYJAL_COALITION = ("RZau", "RZav", "Hyjal Coalition",
                   "Leave North Alliance or the Great Alliance and join the Druids' team to prepare for the Battle of "
                   "Mount Hyjal against the Burning Legion. Available for unconquered Theramore while the Druids stand "
                   "with the good factions. Locks Pact of Theramore.",
                   "Theramore unconquered and good Druids still exist", "BTNKeeperOfTheGrove")
PACT_OF_THERAMORE = ("RZaw", "RZax", "Pact of Theramore",
                     "Leave North Alliance or the Great Alliance and join the Orcish Horde's team to defend Kalimdor "
                     "together. Available for unconquered Theramore while the Orcs remain unconquered and free of evil "
                     "corruption. Locks Hyjal Coalition.",
                     "Theramore unconquered and good Orcs still exist", "BTNThrall")

# 0.88.3 (N93): the Fel Horde's Demon Gates (Events/DemonGates.cs; hidden for everyone else in EliteChoices). Each research
# moves its gate line on to the next demon; the code gives the condition back after 3 minutes, so it can be used again.
DEMON_GATES = [
    ("DemonGateHounds", "RZay", "RZaz", (2, 0), "Attune the Hound Gates",
     "The upgraded hound gates summon the next kind of demon from now on: Fel Hound Pack, Felguard, Pit Fiend, and from the "
     "start again. Demons already in the field stay and still count towards each gate's limit. Can be used again after 3 "
     "minutes.",
     "An upgraded hound gate, 3 minutes after the last change", "BTNFelHound"),
    ("DemonGateVoid", "RZ70", "RZ71", (1, 0), "Attune the Void Gate",
     "The upgraded void gate summons the next kind of demon from now on: Voidlord, Terrorguard, Nether Drake (once Flight is "
     "researched), and from the start again. Demons already in the field stay and still count towards the gate's limit. Can "
     "be used again after 3 minutes.",
     "The upgraded void gate, 3 minutes after the last change", "BTNVoidWalker"),
]

# 0.89.5: Human-only Autopilot Controls Spellbook (AZr0 at (3, 0), distinct spb5="unrobogoblin" so it never clashes with
# Zandalari's Loa Pacts AZpx which uses "spellbook") and 6 instant ANcl toggle buttons (AZr1..AZr6).
AUTOPILOT_BOOK = "AZr0"
AUTOPILOT_TOGGLES = [
    ("AutopilotUnits", "AZr1", (0, 0), "Q", "roar", "BTNFootman",
     "Autopilot: Units",
     "Toggle AI control over your regular army units (movement, attacks, defense, ferries, and portals). Uses no bot bonuses."),
    ("AutopilotSpells", "AZr2", (1, 0), "W", "battleroar", "BTNSpellConcentratedSigils",
     "Autopilot: Spells & Abilities",
     "Toggle AI spellcasting and autocast for your units and heroes during sustained fights. Works even when Units autopilot is off."),
    ("AutopilotHourglass", "AZr3", (2, 0), "E", "taunt", "BTNTimeEclipse3",
     "Autopilot: Hourglass Abilities",
     "Toggle AI decisions at the Hourglass of Fate (fallbacks, elite choices, accords, votes, temptations, and Loa pacts). Pays your own gold."),
    ("AutopilotHeroes", "AZr4", (0, 1), "A", "howlofterror", "BTNHeroPaladin",
     "Autopilot: Heroes",
     "Toggle AI control over your heroes (movement, altar training and revives using your own gold, skill learning, retreat, and item pickup)."),
    ("AutopilotProduction", "AZr5", (1, 1), "S", "fanofknives", "BTNHumanBarracks",
     "Autopilot: Unit Production",
     "Toggle AI training of army units and workers plus fair building recovery. Always spends your own gold, lumber, and food -- never free."),
    ("AutopilotToggleAll", "AZr6", (2, 1), "D", "whirlwind", "BTNMechanism",
     "Autopilot: Toggle All",
     "Quick switch: enables all 5 fair autopilot systems if any are off, or turns everything off to return full manual control."),
]

# 0.84.0 (N67/N68/N69): Legion Temptation offers (buttons (0,1), (1,1), (2,1), cost 500g) & target Accept/Refuse pairs
# (buttons (0,1) Accept, (1,1) Refuse). All use free RZa7..RZar ids.
TEMPT_OFFERS = [
    ("OfferOrcs", "RZa7", "RZa8", (0, 1), 500, "Tempt: Whispers to the Horde",
     "Spend 500 gold to offer the Orcish Horde demonic power (Burning Blade) once they have felled the Ashenvale "
     "forest line. Can only be offered once. Uses the Burning Legion's temptation slot while pending or accepted. "
     "If they refuse, the slot reopens.",
     "Orcs felled the Ashenvale forest line & Legion temptation slot free", "BTNChaosGrunt"),
    ("OfferForsaken", "RZa9", "RZaa", (1, 1), 500, "Tempt: Varimathras' Envoy",
     "Spend 500 gold to activate Varimathras' coup once the free Forsaken control the Undercity. Can only be offered "
     "once. Uses the Burning Legion's temptation slot while pending or accepted. If they refuse, Varimathras defects "
     "to the Legion.",
     "Free Forsaken control Undercity & Legion temptation slot free", "BTNHeroDreadLord"),
    ("OfferScarlet", "RZab", "RZac", (2, 1), 500, "Tempt: The Grand Crusader's Mask",
     "Spend 500 gold to unmask Balnazzar inside the free Scarlet Crusade once Tyr's Hand has fallen. Can only be "
     "offered once. Uses the Burning Legion's temptation slot while pending or accepted. If they refuse, Saiden "
     "Dathrohan is purged.",
     "Tyr's Hand has fallen & free Scarlet Crusade present & Legion slot free", "BTNDivine_Reckoning_Icon"),
]

TEMPT_CHOICES = [
    ("D18Orcs", "RZad", "RZae", "RZaf",
     "Accept: Embrace the Burning Blade",
     "Join the Burning Legion's team and break your old alliances. The Tauren and Trolls will face their own crossroads.",
     "Refuse: Defy the Legion",
     "Reject Kil'jaeden's whispers and remain true to the Horde.",
     "Legion temptation received (90s)", "BTNChaosGrunt", "BTNThrall"),
    ("D19Tauren", "RZag", "RZah", "RZai",
     "Accept: Heed Cenarius' Call",
     "Join the Night Elves' team to stand against the demonic Horde.",
     "Refuse: Stand Alone",
     "Refuse the Night Elves' offer and hold your own banner.",
     "Cenarius' call received (90s)", "BTNKeeperOfTheGrove", "BTNHeroTaurenChieftain"),
    ("D20Trolls", "RZaj", "RZak", "RZal",
     "Accept: Answer N'Zoth's Call",
     "Join the Old Gods' team. Vol'jin goes into exile while Zul leads and unlocks the Hakkar summoning ritual at Zul'Gurub.",
     "Refuse: Vol'jin Warchief",
     "Reject the Old Gods! Vol'jin is empowered as Warchief and rallies the Horde.",
     "Old Gods' whispers received (90s)", "BTNFacelessOne", "BTNShadowHunter"),
    ("D21Forsaken", "RZam", "RZan", "RZao",
     "Accept: Varimathras' Coup",
     "Join the Burning Legion under Varimathras while Sylvanas flees into exile (restored if a good power liberates your seat).",
     "Refuse: Purge the Dreadlord",
     "Reject the coup and drive Varimathras back to the Burning Legion.",
     "Varimathras' ultimatum received (90s)", "BTNHeroDreadLord", "BTNBanshee"),
    ("D22Scarlet", "RZap", "RZaq", "RZar",
     "Accept: Embrace Balnazzar",
     "Saiden Dathrohan sheds his disguise as Balnazzar and brings the Scarlet Crusade into the Burning Legion.",
     "Refuse: Purge the Impostor",
     "Expose and slay Saiden Dathrohan permanently, keeping the Crusade free.",
     "Balnazzar's revelation received (90s)", "BTNHeroDreadLord", "BTNDivine_Reckoning_Icon"),
]
ELITE = [
    ("Stormwind", ("Stormwind Champions", "BTNTheCaptain"), ("Conjurers", "BTNSorceress")),
    ("Lordaeron", ("Paladins", "BTNHeroPaladin"), ("Pegasus Knights", "BTNGryphonRider")),
    ("Dalaran", ("Kirin Tor (Teleportation)", "BTNKirinTor"), ("Blue Dragons (+200 Caster Mana)", "BTNAzureDragon")),
    ("Quelthalas", ("Farstriders", "BTNHighElvenArcher"), ("Blood Mages", "BTNBloodElfSupplyWagon")),
    ("Kultiras", ("Musketeers", "BTNRifleman"), ("Sea Giants", "BTNSeaGiant")),
    ("Gilneas", ("Greyguards", "BTNDireWolf"), ("Worgen Shamans", "BTNTimberWolf")),
    ("Scarlet", ("Templars", "BTNArthas"), ("Bishops of the Light", "BTNPriest")),
    ("Sunfury", ("Bloodwarders", "BTNBloodElfPriest"), ("Warlocks", "BTNBloodElfSorceress")),
    ("Draenei", ("Vindicators", "BTNDranaiAkama"), ("Elekk Knights", "BTNDranaiMage")),
    ("Legion", ("Dreadlords", "BTNHeroDreadLord"), ("Doom Lords", "BTNDoomGuard")),
    ("FelHorde", ("Executioners", "BTNChaosGrunt"), ("Fel Death Knights", "BTNChaosWarlord")),
    ("Illidari", ("Royal Guards", "BTNNagaMyrmidonRoyalGuard"), ("Sea Witches", "BTNNagaSeaWitch")),
    ("BlackEmpire", ("Reapers", "BTNFacelessOne"), ("Heralds", "BTNFacelessOneTrickster")),
    ("Skywall", ("Elemental Lords", "BTNStormEarth&Fire"), ("Tidal Lords", "BTNSeaElemental")),
    ("Nazjatar", ("Immortal Guardians", "BTNNagaMyrmidonRoyalGuard"), ("Naga Sea Witches", "BTNNagaSeaWitch")),
    ("Ashtongue", ("Vindicators", "BTNDranaiAkama"), ("Seers", "BTNDraeneiSeer")),
    ("Zandalari", ("Boneseers", "BTNShadowHunter"), ("Direhorns", "BTNKotoBeast")),
    ("Forsaken", ("Elder Banshees", "BTNBanshee"), ("Val'kyr", "BTNValkyr")),
    ("Kezan", ("Armored Division (+Tank Cap)", "BTNHeroTinker"), ("Oil Armada (+Oil Ship Cap)", "BTNGoblinZeppelin")),
    ("Twilight", ("Battlemasters", "BTNChaosBlademaster"), ("Orcish Death Knights", "BTNHeroDeathKnight")),
    ("DarkIron", ("Iron Constructs (Tanky Mech)", "BTNSteamTank"), ("Anvilrage Might (Stronger Living)", "BTNHeroMountainKing")),
]


def elite_id(i, b):
    return ("RZe", "RZg")[b] + "123456789abcdefghijklmnopqrstuvwxyz"[i]  # A: RZe1.., B: RZg1..


def elite_research(i, b):
    key, a, bb = ELITE[i]
    title, icon = (a, bb)[b]
    other = (bb, a)[b][0]
    if key == "Zandalari":
        text = (f"Raise your {title} cap from 6 to 10. Both {title} and {other} remain trainable (the other stays "
                f"at cap 6) -- the choice cannot be undone.")
    else:
        cap = 4 if key in ("FelHorde", "Illidari") else 6  # 0.88.3 (N92): Outland's 75-gold elites 6 -> 4
        text = (f"Your faction can field only one elite unit: {title} ({cap}). {other} can no longer be trained -- the "
                f"choice cannot be undone.")
    mods = [mod("gglb", 0), mod("glmb", 0), mod("gtib", 30), mod("gbpx", 2 + b), mod("gbpy", 2),
            mod("greq", ELITE_CONDITION, 1, 3), mod("gar1", ICONS + icon + ".blp", 1, 3),
            mod("gnsf", "(elite choice)", 1, 3), mod("gnam", "Elite: " + title, 1, 3),
            mod("gtp1", "Elite: " + title, 1, 3), mod("gub1", text, 1, 3)]
    return {"OldId": "Roch", "NewId": elite_id(i, b), "Unk": [0], "Modifications": mods}

# key (C# name), WL faction name, decision id, condition id, button title, extended tooltip, condition text, icon
TURNING_POINTS = [
    ("Quelthalas", "Quel'thalas", "RZd1", "RZc1", "Fallback: Sunfury",
     "Kael'thas leads the survivors of Quel'thalas to Netherstorm and joins the Outland forces (Illidari and Fel Horde): "
     "a second start as WL's Sunfury faction, bound to whoever later conquers Netherstorm. Everything left in "
     "Quel'thalas is lost.",
     "Silvermoon Palace lost", "BTNHeroBloodElfPrince"),
    ("Forsaken", "Quel'thalas", "RZdI", "RZcI", "Betrayal: Forsaken",
     "Sylvanas' spirit rises as a banshee and breaks away: you play the Forsaken at Vengeance Landing in the Howling "
     "Fjord, enslaved to the Scourge, while Quel'thalas fights on in another slot under the AI.",
     "Sylvanas Windrunner slain by the Scourge", "BTNBanshee"),
    # 0.82.0 (C11/I13) / 0.88.1: Dalaran soft fallback to Theramore when the Violet Citadel falls (renamed Theramore)
    ("Dalaran", "Dalaran", "RZd2", "RZc2", "Fallback: Theramore",
     "Dalaran has fallen: the survivors regroup at Theramore in Kalimdor under Jaina Proudmoore and become Theramore. "
     "You keep your current team until Theramore Isle falls, and unlock the choice between Pact of Theramore (good "
     "Orcs) or Hyjal Coalition (good Druids).",
     "The Violet Citadel is lost", "BTNJaina"),
    ("Stormwind", "Stormwind", "RZd3", "RZc3", "Fallback: Defias Brotherhood",
     "The red masks come out of the Deadmines: you play the Defias Brotherhood -- Dunco Ratsbon and Count "
     "Clessington, bandits that pillage what they strike, recruits every turn -- sworn to whoever broke Stormwind, then "
     "to whoever holds the Deadmines. Everything left in Stormwind is lost.", "Stormwind Keep lost",
     "BTNBanditLord"),
    # 0.84.0 (N62): Lordaeron keeps only the Scarlet Crusade -- guaranteed at Scarlet Harbour if Tyr's Hand fell before R0XZ
    ("LordaeronScarletHarbour", "Lordaeron", "RZdP", "RZcP", "Fallback: Scarlet Crusade (Scarlet Harbour)",
     "Tyr's Hand, Capital Palace, and Stratholme Castle have fallen before the Crusade could muster at Tyr's Hand. "
     "The surviving zealots sail to Scarlet Harbour and raise the Crimson Cathedral under Grand Crusader Saiden "
     "Dathrohan. Everything left in Lordaeron is lost.",
     "Tyr's Hand, Capital Palace, and Stratholme Castle all lost without Scarlet Crusade research",
     "BTNDivine_Reckoning_Icon"),
    ("Ironforge", "Ironforge", "RZd4", "RZc4", "Fallback: Dark Iron of Shadowforge",
     "A Dark Iron force tunnels up to claim the Great Anvil: you play the Dark Iron -- Anvilrage guards, bear riders, "
     "magma tanks and golems, Dagran Thaurissan on his throne, Shadowforge opens -- sworn to whoever holds the Throne "
     "Room. The Siege Foundry's holder gets the Mercenary Charter. They cannot be defeated.", "The Great Forge lost",
     "BTNHeroMountainKing"),
    ("Kultiras", "Kul'tiras", "RZd5", "RZc5", "Fallback: Gilneas",
     "When Boralus burns, King Genn Greymane opens his harbour to the Kul Tiran fleet: you play the Kingdom of Gilneas "
     "behind the Greymane Wall on Kul Tiras's team until someone takes Gilneas City. Old holdings pass to Stormwind if "
     "allied.", "Boralus Keep lost", "BTNGreymane"),
    ("Druids", "Druids", "RZd6", "RZc6", "Fallback: Furbolgs",
     "The furbolg tribes gather in Timbermaw Hold and drop the Claw of Ursoc near Nordrassil: you play the Furbolgs "
     "-- Nafien, Timbermaw Hold, warriors every turn, more and stronger for every world tree your side holds -- sworn "
     "to whoever conquered Nordrassil and whoever bears the Claw of Ursoc. They cannot be defeated.",
     "Nordrassil and Cenarion Hold lost", "BTNFurbolgElder"),
    ("Sentinels", "Sentinels", "RZd7", "RZc7", "Fallback: Satyrnaar",
     "With the Sentinels broken, Xavius and the satyrs surge out of Satyrnaar: you play Satyrnaar, "
     "sworn to whoever holds the control point before Satyrnaar. Corrupt forests for lumber and reach Shaladrassil.",
     "Auberdine and Feathermoon Stronghold lost", "BTNHeroXaviusSatyr"),
    # 0.82.0 (N10): Twilight's Hammer one-time Hour of Madness decision (reuses free RZd8 / RZc8)
    ("HourOfMadness", "Twillight", "RZd8", "RZc8", "The Hour of Madness",
     "Unleash a wave of madness from the Twilight Citadel: 10% of all non-hero units within range (out to Dalaran / "
     "the Dark Portal) turn Neutral Hostile for good -- including your own. One-time.",
     "Deathwing awake, Grim Batol held, 3 Whispering Obelisks charged", "BTNFacelessOne"),
    ("OrcishHorde", "Orcish Horde", "RZd9", "RZc9", "Fallback: Bilgewater Cartel",
     "With Orgrimmar fallen, Gazlowe and the Bilgewater Cartel launch their island trade empire from Kezan: you play "
     "the Bilgewater Cartel on Kezan, sworn to whoever broke the Orcs, then to whoever holds Kezan.",
     "Orgrimmar lost", "BTNHeroTinker"),
    ("Trolls", "Darkspear Tribe", "RZdQ", "RZcQ", "Fallback: Zandalar",
     "If your mainland halls fall, regroup across the South Seas in Zuldazar. You keep your Troll faction and hold "
     "Zandalar as your last seat.", "Mainland troll halls lost", "BTNHeadHunterBerserker"),
    ("Tauren", "Tauren Tribes", "RZdA", "RZcA", "Fallback: Centaur Khans",
     "Whoever broke the Tauren is the Apex Predator of the plains: the centaur swear the Blood-Oath of the Hunt. You "
     "play the Centaur Khans -- warriors every turn at the camp by Thunder Bluff, four more khans to win -- sworn to "
     "whoever holds Thunder Bluff. They cannot be defeated.",
     "Thunder Bluff lost",
     "BTNCentaurKhan"),
    ("Scourge", "Scourge", "RZdB", "RZcB", "Fallback: Knights of the Ebon Blade",
     "Icecrown Citadel has fallen: the Lich King's hold breaks and his death knights are free. You play the Knights of "
     "the Ebon Blade -- Thassarian, Koltira, Nazgrim and Thoras Trollbane -- with Acherus near Icecrown, sworn to "
     "Icecrown Citadel's conqueror. The rest of the Scourge is lost.",
     "Icecrown Citadel is conquered", "BTNHeroDeathKnight"),
    ("Legion", "Legion", "RZdC", "RZcC", "Fallback: Draenei",
     "The Legion beaten on Azeroth: the Exodar wakes. You play the Draenei with Prophet Velen, sworn to whoever beat "
     "the Legion -- even an old enemy -- then to whoever holds the Exodar's bridge. The ship lands near your conqueror. "
     "\"The Dimensional Ship\" makes it fly. The rest of the Legion is lost.", "Legion Stronghold lost",
     "BTNBOSSVelen"),
    # 0.89.0 (maintainer): the Dragonmaw are Twilight's fallback now; the Fel Horde gets the Consortium (later)
    ("FelHorde", "Fel Horde", "RZdD", "RZcD", "Fallback: Ethereals",
     "Rogue Ethereum traders establish Aeris Landing beside Oshu'gun: you play the Ethereals, dispatching crystal "
     "caravans to Halaa and Shattrath and serving whoever holds Oshu'gun.", "Kil'sorrow Fortress destroyed",
     "BTNEtherealFormOn"),
    ("Twilight", "Twillight", "RZdK", "RZcK", "Fallback: Dragonmaw",
     "Cho'gall is dead and Grim Batol is lost: the Dragonmaw throw off the cult. You play the Dragonmaw Clan at "
     "Dragonmaw Port with Nek'rosh Skullcrusher and the red dragons, sworn to whoever holds the port. Everything else "
     "of the cult is lost.", "Grim Batol and the first Great Hall lost, Cho'gall not alive", "BTNRedDragon"),
    ("Illidari", "Illidan", "RZdE", "RZcE", "Fallback: Ashtongue Deathsworn",
     "The Black Temple has fallen and Illidan is gone. Akama and the Ashtongue Deathsworn rise from its ruins, sworn "
     "to whoever holds the Black Temple's CP: purify Telredor, Halaar, Shattrath and Oshu'gun and restore Karabor to "
     "the Light.", "Black Temple destroyed", "BTNDranaiAkama"),
    ("BlackEmpire", "Black Empire", "RZdG", "RZcG", "Fallback: Naga of Azshara",
     "With N'Zoth broken, Queen Azshara looks for new ways and new allies: you play the Naga of Azshara in Nazjatar, "
     "sworn to N'Zoth's slayer -- then to whoever holds the Eternal Palace. Everything else of the Black Empire is lost.",
     "N'Zoth lost", "BTNNagaSummoner"),
    ("Ahnqiraj", "Ahn'qiraj", "RZdH", "RZcH", "Fallback: Skywall",
     "With C'Thun fallen the storm lords claim the Lost City and the Vortex Pinnacle: you play Skywall, sworn to "
     "C'Thun's slayer, then to whoever holds the Vortex Pinnacle. Skywall cannot be defeated. Ahn'Qiraj is lost.",
     "C'Thun lost", "BTNHeroAvatarOfFlame"),
]


def be(code):
    return struct.unpack(">i", code.encode("latin1"))[0]


def mod(fid, value, level=None, typ=None):
    m = {}
    if level is not None:
        m["Level"] = level
    m["Id"] = fid
    if typ is not None:
        m["Type"] = typ
    m["Value"] = value
    return m


def write(path, data):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(data, indent=2, ensure_ascii=False))


def building():
    tempt_ids = [o[1] for o in TEMPT_OFFERS] + [c[1] for c in TEMPT_CHOICES] + [c[2] for c in TEMPT_CHOICES]
    ures = ",".join([t[2] for t in TURNING_POINTS] + WL_RESEARCHES + WL_ELITE + EXTRA
                    + [LEAVE_ALLIANCE, KALDOREI_ACCORD[0], FORM_THE_HORDE[0], SCOURGE_CITADELS[0],
                       HYJAL_COALITION[0], PACT_OF_THERAMORE[0]]
                    + [g[1] for g in DEMON_GATES]
                    + tempt_ids
                    + [elite_id(i, b) for i in range(len(ELITE)) for b in (0, 1)])
    # 0.88.2: utyp="mechanical" (not "ancient,sapper") so ControlPointMapMigration never re-enables uaen=1 / attack buttons.
    mods = [mod("uabi", "Avul", typ=3), mod("ucol", 0, typ=2), mod("uhos", 1), mod("uhpm", 5000),
            mod("uhrt", "always", typ=3), mod("utyp", "mechanical", typ=3), mod("uaen", 0),
            mod("urac", "creeps", typ=3), mod("upat", "PathTextures\\4x4SimpleSolid.tga", typ=3),
            mod("unam", "Hourglass of Fate", typ=3), mod("unsf", "(Shattered Legacies)", typ=3),
            mod("ures", ures, typ=3), mod("ussc", 1.5, typ=1)]
    return {"OldId": "ncop", "NewId": BUILDING, "Unk": [0], "Modifications": mods}


def decision(t):
    key, _, rid, cid, title, text, cond, icon = t
    bx, by = BUTTONS.get(key, (0, 2))
    mods = [mod("gglb", 0), mod("glmb", 0), mod("gtib", 5), mod("gbpx", bx), mod("gbpy", by),
            mod("greq", cid, 1, 3), mod("gar1", ICONS + icon + ".blp", 1, 3), mod("gnsf", "(Hourglass of Fate)", 1, 3),
            mod("gnam", title, 1, 3), mod("gtp1", title, 1, 3), mod("gub1", text, 1, 3)]
    return {"OldId": "Roch", "NewId": rid, "Unk": [0], "Modifications": mods}


def leave_alliance():
    title = "Leave the Great Alliance"
    mods = [mod("gglb", 0), mod("glmb", 0), mod("gtib", 5), mod("gbpx", 1), mod("gbpy", 2),
            mod("gar1", ICONS + "BTNHumanCaptureFlag.blp", 1, 3), mod("gnsf", "(Hourglass of Fate)", 1, 3),
            mod("gnam", title, 1, 3), mod("gtp1", title, 1, 3), mod("gub1", LEAVE_ALLIANCE_TEXT, 1, 3)]
    return {"OldId": "Roch", "NewId": LEAVE_ALLIANCE, "Unk": [0], "Modifications": mods}


def accord_research(spec, bx=2, by=1):
    rid, cid, title, text, cond, icon = spec
    d_mods = [mod("gglb", 0), mod("glmb", 0), mod("gtib", 5), mod("gbpx", bx), mod("gbpy", by),
              mod("greq", cid, 1, 3), mod("gar1", ICONS + icon + ".blp", 1, 3), mod("gnsf", "(Hourglass of Fate)", 1, 3),
              mod("gnam", title, 1, 3), mod("gtp1", title, 1, 3), mod("gub1", text, 1, 3)]
    c_mods = [mod("gnsf", "(Hourglass condition)", 1, 3), mod("gnam", cond, 1, 3)]
    return ({"OldId": "Roch", "NewId": rid, "Unk": [0], "Modifications": d_mods},
            {"OldId": "Roch", "NewId": cid, "Unk": [0], "Modifications": c_mods})


def tempt_offer_research(spec):
    _, rid, cid, (bx, by), gold, title, text, cond, icon = spec
    d_mods = [mod("gglb", gold), mod("glmb", 0), mod("gtib", 2), mod("gbpx", bx), mod("gbpy", by),
              mod("greq", cid, 1, 3), mod("gar1", ICONS + icon + ".blp", 1, 3), mod("gnsf", "(Temptation)", 1, 3),
              mod("gnam", title, 1, 3), mod("gtp1", title, 1, 3), mod("gub1", text, 1, 3)]
    c_mods = [mod("gnsf", "(Temptation condition)", 1, 3), mod("gnam", cond, 1, 3)]
    return ({"OldId": "Roch", "NewId": rid, "Unk": [0], "Modifications": d_mods},
            {"OldId": "Roch", "NewId": cid, "Unk": [0], "Modifications": c_mods})


def tempt_choice_researches(spec):
    _, acc_id, ref_id, cid, acc_title, acc_text, ref_title, ref_text, cond, acc_icon, ref_icon = spec
    a_mods = [mod("gglb", 0), mod("glmb", 0), mod("gtib", 2), mod("gbpx", 0), mod("gbpy", 1),
              mod("greq", cid, 1, 3), mod("gar1", ICONS + acc_icon + ".blp", 1, 3), mod("gnsf", "(Temptation)", 1, 3),
              mod("gnam", acc_title, 1, 3), mod("gtp1", acc_title, 1, 3), mod("gub1", acc_text, 1, 3)]
    r_mods = [mod("gglb", 0), mod("glmb", 0), mod("gtib", 2), mod("gbpx", 1), mod("gbpy", 1),
              mod("greq", cid, 1, 3), mod("gar1", ICONS + ref_icon + ".blp", 1, 3), mod("gnsf", "(Temptation)", 1, 3),
              mod("gnam", ref_title, 1, 3), mod("gtp1", ref_title, 1, 3), mod("gub1", ref_text, 1, 3)]
    c_mods = [mod("gnsf", "(Temptation condition)", 1, 3), mod("gnam", cond, 1, 3)]
    return ({"OldId": "Roch", "NewId": acc_id, "Unk": [0], "Modifications": a_mods},
            {"OldId": "Roch", "NewId": ref_id, "Unk": [0], "Modifications": r_mods},
            {"OldId": "Roch", "NewId": cid, "Unk": [0], "Modifications": c_mods})


def condition(t):
    cid, cond = t[3], t[6]
    return {"OldId": "Roch", "NewId": cid, "Unk": [0],
            "Modifications": [mod("gnsf", "(Hourglass condition)", 1, 3), mod("gnam", cond, 1, 3)]}


def autopilot_book():
    spb1 = ",".join(t[1] for t in AUTOPILOT_TOGGLES)
    count = len(AUTOPILOT_TOGGLES)
    mods = [
        mod("aher", 0), mod("aite", 0), mod("alev", 1),
        mod("anam", "Autopilot Controls", typ=3),
        mod("ansf", "(Hourglass Autopilot)", typ=3),
        mod("aart", ICONS + "BTNAutoRepairBots.blp", typ=3),
        mod("abpx", 3), mod("abpy", 0), mod("ahky", "R", typ=3),
        mod("arac", "human", typ=3),
        {"Id": "spb1", "Type": 3, "Value": spb1, "Level": 1, "Pointer": 1},
        {"Id": "spb2", "Value": 0, "Level": 1, "Pointer": 2},
        {"Id": "spb3", "Value": count, "Level": 1, "Pointer": 3},
        {"Id": "spb4", "Value": count, "Level": 1, "Pointer": 4},
        {"Id": "spb5", "Type": 3, "Value": "unrobogoblin", "Level": 1, "Pointer": 5},
        mod("atp1", "Autopilot Controls [|cffffcc00R|r]", 1, 3),
        mod("aub1", "Open the fair Autopilot submenu to toggle AI control independently for Units, Spells, Hourglass, "
                    "Heroes, and Unit Production. Always uses your own gold, lumber, and food (no bot bonuses).", 1, 3),
    ]
    return {"OldId": "Aspb", "NewId": AUTOPILOT_BOOK, "Unk": [0], "Modifications": mods}


def autopilot_toggle(spec):
    _, aid, (bx, by), key, order, icon, title, tip = spec
    mods = [
        mod("aher", 0), mod("aite", 0), mod("alev", 1),
        mod("anam", title, typ=3),
        mod("ansf", "(Hourglass Autopilot)", typ=3),
        mod("aart", ICONS + icon + ".blp", typ=3),
        mod("abpx", bx), mod("abpy", by), mod("ahky", key, typ=3),
        {"Id": "Ncl1", "Level": 1, "Pointer": 1, "Type": 2, "Value": 0.0},
        {"Id": "Ncl2", "Level": 1, "Pointer": 2, "Value": 0},
        {"Id": "Ncl3", "Level": 1, "Pointer": 3, "Value": 1},
        {"Id": "Ncl4", "Level": 1, "Pointer": 4, "Type": 2, "Value": 0.0},
        {"Id": "Ncl5", "Level": 1, "Pointer": 5, "Value": 0},
        {"Id": "Ncl6", "Level": 1, "Pointer": 6, "Type": 3, "Value": order},
        mod("acdn", 0.25, 1, 2), mod("amcs", 0, 1),
        mod("atp1", f"{title} [|cffffcc00{key}|r]", 1, 3),
        mod("aub1", tip, 1, 3),
    ]
    return {"OldId": "ANcl", "NewId": aid, "Unk": [0], "Modifications": mods}


def constants():
    lines = ["// <auto-generated> tools/shattered-legacies/timelines/gen_hourglass.py -- the Hourglass of Fate's object ids",
             "// (map data written by the same script). Do not edit. </auto-generated>",
             "namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core",
             "{",
             "  internal static class HourglassData",
             "  {",
             f"    internal const int BuildingType = {be(BUILDING)}; // {BUILDING} Hourglass of Fate",
             "",
             "    // decision research (researched at the Hourglass) and condition tech (granted when the trigger fired)"]
    for key, fac, rid, cid, title, *_ in TURNING_POINTS:
        lines.append(f"    internal const int Decision{key} = {be(rid)}; // {rid} {title}")
        lines.append(f"    internal const int Condition{key} = {be(cid)}; // {cid}")
    lines.append("")
    lines.append("    // every research the Hourglass lists (decisions + WL's own), for the per-player limits")
    ids = ", ".join(str(be(t[2])) for t in TURNING_POINTS)
    wl = ", ".join(str(be(w)) for w in WL_RESEARCHES)
    lines.append(f"    internal static int[] Decisions = {{ {ids} }};")
    lines.append(f"    internal static int[] WlResearches = {{ {wl} }}; // {', '.join(WL_RESEARCHES)}")
    lines.append("")
    lines.append("    // 0.88.0: the elite choices (choice A, choice B per faction key) and their condition (turn 10)")
    lines.append(f"    internal const int EliteCondition = {be(ELITE_CONDITION)}; // {ELITE_CONDITION}")
    lines.append(f"    internal const int LeaveGreatAlliance = {be(LEAVE_ALLIANCE)}; // {LEAVE_ALLIANCE} (0.80.4)")
    lines.append(f"    internal const int KaldoreiAccord = {be(KALDOREI_ACCORD[0])}; // {KALDOREI_ACCORD[0]} (0.83.0 N22)")
    lines.append(f"    internal const int KaldoreiAccordCond = {be(KALDOREI_ACCORD[1])}; // {KALDOREI_ACCORD[1]}")
    lines.append(f"    internal const int FormTheHorde = {be(FORM_THE_HORDE[0])}; // {FORM_THE_HORDE[0]} (0.83.0 N22)")
    lines.append(f"    internal const int FormTheHordeCond = {be(FORM_THE_HORDE[1])}; // {FORM_THE_HORDE[1]}")
    lines.append(f"    internal const int ScourgeCitadels = {be(SCOURGE_CITADELS[0])}; // {SCOURGE_CITADELS[0]} (0.87.0 N20)")
    lines.append(f"    internal const int ScourgeCitadelsCond = {be(SCOURGE_CITADELS[1])}; // {SCOURGE_CITADELS[1]}")
    lines.append(f"    internal const int HyjalCoalition = {be(HYJAL_COALITION[0])}; // {HYJAL_COALITION[0]} (0.88.0)")
    lines.append(f"    internal const int HyjalCoalitionCond = {be(HYJAL_COALITION[1])}; // {HYJAL_COALITION[1]}")
    lines.append(f"    internal const int PactOfTheramore = {be(PACT_OF_THERAMORE[0])}; // {PACT_OF_THERAMORE[0]} (0.88.1)")
    lines.append(f"    internal const int PactOfTheramoreCond = {be(PACT_OF_THERAMORE[1])}; // {PACT_OF_THERAMORE[1]}")
    for key, rid, cid, *_ in DEMON_GATES:
        lines.append(f"    internal const int {key} = {be(rid)}; // {rid} (0.88.3 N93)")
        lines.append(f"    internal const int {key}Cond = {be(cid)}; // {cid}")
    for i, (key, a, b) in enumerate(ELITE):
        lines.append(f"    internal const int Elite{key}A = {be(elite_id(i, 0))}; // {elite_id(i, 0)} {a[0]}")
        lines.append(f"    internal const int Elite{key}B = {be(elite_id(i, 1))}; // {elite_id(i, 1)} {b[0]}")
    lines.append("")
    lines.append("    // 0.84.0 (N67/N68/N69): Legion temptation offers & target Accept/Refuse pairs")
    for key, rid, cid, *_ in TEMPT_OFFERS:
        lines.append(f"    internal const int Tempt{key} = {be(rid)}; // {rid}")
        lines.append(f"    internal const int Tempt{key}Cond = {be(cid)}; // {cid}")
    for key, acc_id, ref_id, cid, *_ in TEMPT_CHOICES:
        lines.append(f"    internal const int Tempt{key}Accept = {be(acc_id)}; // {acc_id}")
        lines.append(f"    internal const int Tempt{key}Refuse = {be(ref_id)}; // {ref_id}")
        lines.append(f"    internal const int Tempt{key}Cond = {be(cid)}; // {cid}")
    all_tempt = [o[1] for o in TEMPT_OFFERS] + [c[1] for c in TEMPT_CHOICES] + [c[2] for c in TEMPT_CHOICES]
    lines.append("    internal static int[] TemptResearches = { " + ", ".join(str(be(x)) for x in all_tempt) + " };")
    lines.append("")
    lines.append("    // 0.89.5: Human-only Hourglass Autopilot Spellbook (AZr0) and 6 instant toggle abilities (AZr1..AZr6)")
    lines.append(f"    internal const int AutopilotBook = {be(AUTOPILOT_BOOK)}; // {AUTOPILOT_BOOK}")
    for key, aid, *_ in AUTOPILOT_TOGGLES:
        lines.append(f"    internal const int {key} = {be(aid)}; // {aid}")
    lines += ["  }", "}", ""]
    with open(CS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


def main():
    write(os.path.join(MAP, "UnitData", BUILDING + ".json"), building())
    for t in TURNING_POINTS:
        write(os.path.join(MAP, "UpgradeData", t[2] + ".json"), decision(t))
        write(os.path.join(MAP, "UpgradeData", t[3] + ".json"), condition(t))
    for i in range(len(ELITE)):
        for b in (0, 1):
            write(os.path.join(MAP, "UpgradeData", elite_id(i, b) + ".json"), elite_research(i, b))
    write(os.path.join(MAP, "UpgradeData", LEAVE_ALLIANCE + ".json"), leave_alliance())
    for spec in (KALDOREI_ACCORD, FORM_THE_HORDE):
        d_json, c_json = accord_research(spec)
        write(os.path.join(MAP, "UpgradeData", spec[0] + ".json"), d_json)
        write(os.path.join(MAP, "UpgradeData", spec[1] + ".json"), c_json)
    d_sc, c_sc = accord_research(SCOURGE_CITADELS, bx=1, by=2)
    write(os.path.join(MAP, "UpgradeData", SCOURGE_CITADELS[0] + ".json"), d_sc)
    write(os.path.join(MAP, "UpgradeData", SCOURGE_CITADELS[1] + ".json"), c_sc)
    d_hc, c_hc = accord_research(HYJAL_COALITION, bx=1, by=2)
    write(os.path.join(MAP, "UpgradeData", HYJAL_COALITION[0] + ".json"), d_hc)
    write(os.path.join(MAP, "UpgradeData", HYJAL_COALITION[1] + ".json"), c_hc)
    d_pt, c_pt = accord_research(PACT_OF_THERAMORE, bx=0, by=1)
    write(os.path.join(MAP, "UpgradeData", PACT_OF_THERAMORE[0] + ".json"), d_pt)
    write(os.path.join(MAP, "UpgradeData", PACT_OF_THERAMORE[1] + ".json"), c_pt)
    for _, rid, cid, (bx, by), title, text, cond, icon in DEMON_GATES:
        d_json, c_json = accord_research((rid, cid, title, text, cond, icon), bx=bx, by=by)
        write(os.path.join(MAP, "UpgradeData", rid + ".json"), d_json)
        write(os.path.join(MAP, "UpgradeData", cid + ".json"), c_json)
    for spec in TEMPT_OFFERS:
        d_json, c_json = tempt_offer_research(spec)
        write(os.path.join(MAP, "UpgradeData", spec[1] + ".json"), d_json)
        write(os.path.join(MAP, "UpgradeData", spec[2] + ".json"), c_json)
    for spec in TEMPT_CHOICES:
        a_json, r_json, c_json = tempt_choice_researches(spec)
        write(os.path.join(MAP, "UpgradeData", spec[1] + ".json"), a_json)
        write(os.path.join(MAP, "UpgradeData", spec[2] + ".json"), r_json)
        write(os.path.join(MAP, "UpgradeData", spec[3] + ".json"), c_json)
    write(os.path.join(MAP, "UpgradeData", ELITE_CONDITION + ".json"),
          {"OldId": "Roch", "NewId": ELITE_CONDITION, "Unk": [0],
           "Modifications": [mod("gnsf", "(Hourglass condition)", 1, 3), mod("gnam", "Turn 10", 1, 3)]})
    write(os.path.join(MAP, "AbilityData", AUTOPILOT_BOOK + ".json"), autopilot_book())
    for spec in AUTOPILOT_TOGGLES:
        write(os.path.join(MAP, "AbilityData", spec[1] + ".json"), autopilot_toggle(spec))
    constants()
    print(f"{2 * len(ELITE)} elite choices; ", end="")
    print(f"wrote {BUILDING}, {len(TURNING_POINTS)} decisions, {len(TURNING_POINTS)} conditions, HourglassData.g.cs")


if __name__ == "__main__":
    main()
