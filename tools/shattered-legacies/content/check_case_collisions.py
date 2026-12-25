"""Check that no two tracked files differ only in upper/lower case.

Windows and macOS keep only one of two such files, and the zhCN build matches overlay file names ignoring case.
Object files are named after the object's id, so `hZa0` and `HZa0` collide: give the new object another id.

Usage (repo root, before a commit; new files must be added with `git add` first):
  python3 tools/shattered-legacies/content/check_case_collisions.py
Exit 1 on findings.
"""
import os
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))


def main():
    out = subprocess.run(["git", "ls-files", "-z"], cwd=ROOT, capture_output=True, check=True).stdout
    paths = [p for p in out.decode("utf-8").split("\0") if p]
    seen = {}
    for path in paths:
        # every parent folder counts too: Foo/a and foo/b collide as folders
        parts = path.split("/")
        for i in range(1, len(parts) + 1):
            part = "/".join(parts[:i])
            seen.setdefault(part.lower(), set()).add(part)
    bad = [sorted(group) for group in seen.values() if len(group) > 1]
    for group in sorted(bad):
        print("COLLISION  " + "  <->  ".join(group))
    print(f"check_case_collisions: {len(paths)} files, {len(bad)} collision(s)")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
