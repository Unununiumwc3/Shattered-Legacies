"""0.87.1 (Stage 6 / TODO N51): Rewrite semicolons in fork object tooltips into short sentences.

Updates the fork ?Z[a-z]? JSON files whose generators are old content scripts (not re-run alone per LESSONS rule 22)
or whose tooltips were imported from the 24p map. Idempotent: safe to re-run.

Usage (repo root):
  python3 tools/shattered-legacies/content/content_0871.py
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import MAP, rewrite  # noqa: E402

# Exact (folder, oid, field_id) -> list of (old_substring, new_substring) replacements.
SUBS = {
    ("AbilityData", "AZbh", "aub1"): [
        ("waves of healing spores; each wave heals", "waves of healing spores. Each wave heals"),
    ],
    ("AbilityData", "AZfu", "arut"): [
        (
            "Decreases armor; deals high damage over time to the primary target; deals slightly less damage over time to nearby targets.",
            "Decreases armor, deals high damage over time to the primary target, and deals slightly less damage over time to nearby targets.",
        ),
    ],
    ("AbilityData", "AZfu", "aub1"): [
        (
            "Decreases armor by <AZfu,DataC1>; deals <AZfu,DataD1> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZfu,DataC1>. Deals <AZfu,DataD1> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZfu,DataC2>; deals <AZfu,DataD2> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZfu,DataC2>. Deals <AZfu,DataD2> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZfu,DataC3>; deals <AZfu,DataD3> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZfu,DataC3>. Deals <AZfu,DataD3> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZfu,DataC4>; deals <AZfu,DataD4> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZfu,DataC4>. Deals <AZfu,DataD4> damage per second to the primary target and slightly less to nearby targets.",
        ),
    ],
    ("AbilityData", "AZkk", "arut"): [
        ("Increases armor and Strength; enhances Demolish.", "Increases armor and Strength, and enhances Demolish."),
    ],
    ("AbilityData", "AZkx", "aub1"): [
        (
            "Decreases armor by <A09D,DataC1>; deals 20 damage per second to the primary target; deals 6 damage to nearby targets.",
            "Decreases armor by <A09D,DataC1>. Deals 20 damage per second to the primary target and 6 damage to nearby targets.",
        ),
    ],
    ("AbilityData", "AZo2", "aub1"): [
        (
            "(The Blood of Mannoroth); afterwards a hero who channels",
            "(The Blood of Mannoroth). Afterwards, a hero who channels",
        ),
    ],
    ("AbilityData", "AZu0", "arut"): [
        ("Only one totem can exist at a time; recasting relocates it.", "Only one totem can exist at a time. Recasting relocates it."),
    ],
    ("AbilityData", "AZzd", "arut"): [
        (
            "Decreases armor by <AZzd,DataC1>; deals <AZzd,DataD1> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC1>. Deals <AZzd,DataD1> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZzd,DataC2>; deals <AZzd,DataD2> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC2>. Deals <AZzd,DataD2> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZzd,DataC3>; deals <AZzd,DataD3> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC3>. Deals <AZzd,DataD3> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZzd,DataC4>; deals <AZzd,DataD4> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC4>. Deals <AZzd,DataD4> damage per second to the primary target and slightly less to nearby targets.",
        ),
    ],
    ("AbilityData", "AZzd", "aub1"): [
        (
            "Decreases armor by <AZzd,DataC1>; deals <AZzd,DataD1> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC1>. Deals <AZzd,DataD1> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZzd,DataC2>; deals <AZzd,DataD2> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC2>. Deals <AZzd,DataD2> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZzd,DataC3>; deals <AZzd,DataD3> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC3>. Deals <AZzd,DataD3> damage per second to the primary target and slightly less to nearby targets.",
        ),
        (
            "Decreases armor by <AZzd,DataC4>; deals <AZzd,DataD4> damage per second to the primary target; deals slightly less damage to nearby targets.",
            "Decreases armor by <AZzd,DataC4>. Deals <AZzd,DataD4> damage per second to the primary target and slightly less to nearby targets.",
        ),
    ],
    # Buffs
    ("BuffData", "BZb1", "fube"): [("Death Domain; its movement speed temporarily reduced.", "Death Domain. Its movement speed is temporarily reduced.")],
    ("BuffData", "BZb2", "fube"): [("The Tidal Aura; its hit point", "The Tidal Aura. Its hit point")],
    ("BuffData", "BZd0", "fube"): [("Mannoroth's presence; attack damage", "Mannoroth's presence. Attack damage")],
    ("BuffData", "BZd1", "fube"): [("Blackrock Encampment; attack speed", "Blackrock Encampment. Attack speed")],
    ("BuffData", "BZf0", "fube"): [("Regeneration; it is healing", "Regeneration. It is healing")],
    ("BuffData", "BZf1", "fube"): [("Death Aura; it has significally decreased armor.", "Death Aura. Its armor is significantly decreased.")],
    ("BuffData", "BZq0", "fube"): [("zombie plague; it slowly takes damage", "zombie plague. It slowly takes damage")],
    ("BuffData", "BZs2", "fube"): [("Atal'Dazar; movement speed", "Atal'Dazar. Movement speed")],
    ("BuffData", "BZs3", "fube"): [("Kaja'mite Works; attack speed", "Kaja'mite Works. Attack speed")],
    ("BuffData", "BZw0", "fube"): [("Regeneration; it is healing", "Regeneration. It is healing")],
    ("BuffData", "BZy0", "fube"): [("Renewal; it is healing", "Renewal. It is healing")],
    ("BuffData", "BZy1", "fube"): [("Renewal; it is healing", "Renewal. It is healing")],
    ("BuffData", "BZz0", "fube"): [("Will of the Emperor; it has increased armor.", "Will of the Emperor. It has increased armor.")],
    ("BuffData", "BZz1", "fube"): [("Blazing Aura; it has decreased movement speed and is taking periodic Fire damage.", "Blazing Aura. It has decreased movement speed and takes periodic Fire damage.")],
    ("BuffData", "BZz2", "fube"): [("protection of Ragnaros; it is invulnerable.", "protection of Ragnaros. It is invulnerable.")],
    # Items
    ("ItemData", "IZq0", "ides"): [("Increases Strength; attacks can bash.", "Increases Strength, and attacks can bash.")],
    ("ItemData", "IZq0", "utub"): [("Increases Strength by 10; attacks can bash.", "Increases Strength by 10, and attacks can bash.")],
    ("ItemData", "IZq1", "ides"): [("Increases Intelligence; heals.", "Increases Intelligence and heals.")],
    ("ItemData", "IZq2", "ides"): [("Increases all attributes; heals.", "Increases all attributes and heals.")],
    ("ItemData", "IZq3", "ides"): [("Increases Strength; nearby allies deal more damage.", "Increases Strength. Nearby allies deal more damage.")],
    ("ItemData", "IZq3", "utub"): [("Increases Strength by 10; nearby friendly units deal more damage.", "Increases Strength by 10. Nearby friendly units deal more damage.")],
    # Units (matching updated generators)
    ("UnitData", "HZp6", "utub"): [
        ("took his lands; the Brotherhood", "took his lands. The Brotherhood"),
        ("Devotion Aura, Hex; ultimate Charm.", "Devotion Aura, Hex. Ultimate: Charm."),
    ],
    ("UnitData", "OZp5", "utub"): [("Critical Strike; ultimate Mirror Image.", "Critical Strike. Ultimate: Mirror Image.")],
    ("UnitData", "OZl0", "utub"): [("Critical Strike; ultimate Reincarnation.", "Critical Strike. Ultimate: Reincarnation.")],
    ("UnitData", "OZl1", "utub"): [("Black Arrow; ultimate Stampede.", "Black Arrow. Ultimate: Stampede.")],
    ("UnitData", "OZl2", "utub"): [("Howl of Terror; ultimate Big Bad Voodoo.", "Howl of Terror. Ultimate: Big Bad Voodoo.")],
    ("UnitData", "OZl3", "utub"): [("Cleaving Attack; ultimate Avatar.", "Cleaving Attack. Ultimate: Avatar.")],
    ("UnitData", "OZl4", "utub"): [("Serpent Ward; ultimate Earthquake.", "Serpent Ward. Ultimate: Earthquake.")],
    ("UnitData", "UZe1", "utub"): [("Death Coil; ultimate Death and Decay.", "Death Coil. Ultimate: Death and Decay.")],
    ("UnitData", "UZe2", "utub"): [("Death Pact; ultimate Locust Swarm.", "Death Pact. Ultimate: Locust Swarm.")],
    ("UnitData", "UZe3", "utub"): [("Vampiric Aura; ultimate Bladestorm.", "Vampiric Aura. Ultimate: Bladestorm.")],
    ("UnitData", "UZe4", "utub"): [("Endurance Aura; ultimate Avatar.", "Endurance Aura. Ultimate: Avatar.")],
    ("UnitData", "nZa6", "utub"): [("temptations from afar; departs if", "temptations from afar. Departs if")],
    ("UnitData", "nZx0", "utub"): [("Trains nerubians for its master; provides 10 food.", "Trains nerubians for its master and provides 10 food.")],
    ("UnitData", "oZt0", "utub"): [("Trains the Ashtongue; the purified draenei sites train more.", "Trains the Ashtongue. The purified draenei sites train more.")],
    ("UnitData", "oZt3", "utub"): [("Trains Luminarchs and Vindicators; researches weapons", "Trains Luminarchs and Vindicators. Researches weapons")],
    ("UnitData", "oZt9", "utub"): [("Trains Elementalists; researches their training.", "Trains Elementalists and researches their training.")],
    ("UnitData", "oZu2", "utub"): [("Revives the Totem-Keeper; it cannot be destroyed.", "Revives the Totem-Keeper. It cannot be destroyed.")],
    ("UnitData", "uZe0", "utub"): [("Revives its death knights; it cannot be destroyed.", "Revives its death knights. It cannot be destroyed.")],
}

REFUGEE_OIDS = [
    "eZrj", "eZrk", "hZr0", "hZr1", "hZr4", "hZrb", "hZrc", "hZrd", "hZrf", "hZrg",
    "nZr2", "nZr3", "nZr9", "nZrh", "nZri", "oZr6", "oZr7", "oZr9", "oZra",
]
CAMP_OIDS = ["oZq0", "oZq1", "oZq2", "oZq3", "oZq4", "oZq5"]

for oid in REFUGEE_OIDS:
    SUBS[("UnitData", oid, "utub")] = [
        ("Only once ", "Available only once "),
        (" has fallen (defeated, or its fallback); the camp's stock refills over time.",
         " has fallen (defeated or fallback). The camp's stock refills over time."),
    ]
for oid in CAMP_OIDS:
    SUBS[("UnitData", oid, "utub")] = [
        (" buys them here; every sale pays the Bilgewater Cartel.",
         " buys them here. Every sale pays the Bilgewater Cartel."),
    ]


def main():
    by_obj = {}
    for (folder, oid, fid), pairs in SUBS.items():
        by_obj.setdefault((folder, oid), []).append((fid, pairs))

    changed = 0
    for (folder, oid), rules in sorted(by_obj.items()):
        def _edit(d, rules=rules):
            hit = False
            for m in d.get("Modifications", []):
                val = m.get("Value")
                if not isinstance(val, str):
                    continue
                for fid, pairs in rules:
                    if m.get("Id") != fid:
                        continue
                    new_val = val
                    for old, new in pairs:
                        if old in new_val:
                            new_val = new_val.replace(old, new)
                    if new_val != val:
                        m["Value"] = new_val
                        hit = True
            return hit

        path = os.path.join(MAP, folder, oid + ".json")
        if rewrite(path, _edit):
            changed += 1

    print(f"content_0871: updated {changed} fork object JSON files")


if __name__ == "__main__":
    main()
