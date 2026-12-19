"""0.85.6 (Stage 1): map data fixes -- Nazjatar food/tech, Defias food, broken model paths.

Usage (repo root):  python3 tools/shattered-legacies/content/content_0856.py      (idempotent)

Run AFTER existing content scripts (fixes_0855.py, minor_factions.py, import_24p.py); never re-run older passes alone.
1. I33 (BALANCE): nZb0 Temple of Azshara ufma = 20; nZb2 Monument of Currents udep = "nZb0".
2. N45 (BALANCE): nZt2 Defias Hideout ufma = 60.
3. Model path fixes:
   - nZh4 (Chained Illidan): units\\nightelf\\EvilIllidan\\IllidanEvil
   - HZg2 (Lich King Garithos): units\\undead\\EvilArthas\\UndeadArthas
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import fixes_0853 as F  # noqa: E402


def main():
    changed = 0
    edits = [
        ("nZb0", lambda d: F.set_mod(d, "ufma", 20)),
        ("nZb2", lambda d: F.set_mod(d, "udep", "nZb0", 3)),
        ("nZt2", lambda d: F.set_mod(d, "ufma", 60)),
        ("nZh4", lambda d: F.set_mod(d, "umdl", "units\\nightelf\\EvilIllidan\\IllidanEvil", 3)),
        ("HZg2", lambda d: F.set_mod(d, "umdl", "units\\undead\\EvilArthas\\UndeadArthas", 3)),
    ]
    for oid, fn in edits:
        path = os.path.join(F.MAP, "UnitData", oid + ".json")
        if F.rewrite(path, fn):
            changed += 1
    print(f"content_0856: updated {changed} UnitData file(s)")


if __name__ == "__main__":
    main()
