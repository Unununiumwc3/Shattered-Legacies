"""0.85.5 (maintainer's playtest of 0.85.4, 2026-12-17): object data.

Usage (repo root):  python3 tools/shattered-legacies/content/fixes_0855.py      (idempotent)

1. nZh4 "Chained Illidan" -- the prisoner of the Black Temple (Events/ChainedIllidanEvent.cs): appears when the Black
   Temple falls, pinned between four dark pillars by the Aerial Shackles' lightning, like chained Magtheridon (nZa5,
   whose data it copies: no movement, no food, no bounty, invulnerable). The stock evil Illidan's model.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import fixes_0853 as F  # noqa: E402


def main():
    F.write_new("UnitData", "nZh4", "nbal", [
        {"Id": "unam", "Type": 3, "Value": "Chained Illidan"},
        {"Id": "unsf", "Type": 3, "Value": "(Black Temple)"},
        {"Id": "utub", "Type": 3, "Value": "Illidan Stormrage, the Betrayer, held in fel shackles in the ruins of his "
                                           "Black Temple. (TODO N19: the Druids may purge him, Maiev may take his "
                                           "power.)"},
        {"Id": "umdl", "Type": 3, "Value": "units\\nightelf\\EvilIllidan\\EvilIllidan"},
        {"Id": "uico", "Type": 3, "Value": "ReplaceableTextures\\CommandButtons\\BTNEvilIllidan.blp"},
        {"Id": "usca", "Type": 1, "Value": 1.1},
        {"Id": "ussc", "Type": 1, "Value": 2.0},
        {"Id": "uabi", "Type": 3, "Value": "Avul"},
        {"Id": "umvt", "Type": 3, "Value": ""},
        {"Id": "umvs", "Value": 0},
        {"Id": "uaen", "Value": 0},
        {"Id": "ufoo", "Value": 0},
        {"Id": "ugol", "Value": 0},
        {"Id": "ulum", "Value": 0},
        {"Id": "uhpm", "Value": 5000},
    ], "被锁链束缚的伊利丹")
    print("fixes_0855: nZh4 Chained Illidan written")


if __name__ == "__main__":
    main()
