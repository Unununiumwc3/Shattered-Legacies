"""0.86.0 (N78): Stage 3 map object additions -- Un'Goro volcanic boulder stun dummy ability AZh0.

Usage (repo root):
  python3 tools/shattered-legacies/content/content_0860.py
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from fixes_0853 import write_new  # noqa: E402


def write_volcano_stun():
    """AZh0: 1-level unit dummy stun based on ACtb (order 'creepthunderbolt'), 0 damage, 1.25s unit / 0.75s hero."""
    mods = [
        {"Id": "aher", "Value": 0},
        {"Id": "alev", "Value": 1},
        {"Id": "anam", "Type": 3, "Value": "Volcanic Stun"},
        {"Id": "ansf", "Type": 3, "Value": "(Un'Goro Dummy)"},
        {"Id": "amat", "Type": 3, "Value": ""},
        {"Id": "aani", "Type": 3, "Value": ""},
        {"Id": "amsp", "Value": 99999},
        {"Level": 1, "Id": "amcs", "Value": 0},
        {"Level": 1, "Id": "acdn", "Type": 2, "Value": 0},
        {"Level": 1, "Id": "aran", "Type": 2, "Value": 9999},
        {"Level": 1, "Pointer": 1, "Id": "Ctb1", "Type": 2, "Value": 0},
        {"Level": 1, "Id": "adur", "Type": 2, "Value": 1.25},
        {"Level": 1, "Id": "ahdu", "Type": 2, "Value": 0.75},
        {"Level": 1, "Id": "atar", "Type": 3, "Value": "air,ground,vulnerable"},
    ]
    write_new("AbilityData", "AZh0", "ACtb", mods)


def main():
    write_volcano_stun()
    print("content_0860: wrote AbilityData/AZh0.json")


if __name__ == "__main__":
    main()
