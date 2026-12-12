"""0.83.0 (T2): Parse rolling WLAI_stats_*.txt Preload files into per-game timeseries.csv and append a summary row
to tools/shattered-legacies/ai/measurements.csv.

Usage (repo root):
  python3 tools/shattered-legacies/ai/game_stats.py <path/to/WLAI_stats_*.txt or folder> [--out timeseries.csv] [--winner NAME] [--date YYYY-MM-DD]
  python3 tools/shattered-legacies/ai/game_stats.py --compare <vA> <vB>
"""
import argparse
import csv
import datetime
import glob
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
MEASUREMENTS = os.path.join(HERE, "measurements.csv")

SUMMARY_COLS = [
    "version", "difficulty", "date", "duration_min", "bots", "humans",
    "winner", "winner_min", "max_units", "avg_orders_pm", "avg_sched_ops",
    "avg_food_pct", "avg_bank", "total_kills", "total_ferries", "total_recalls",
]

TS_COLS = [
    "t_sec", "turn", "pid", "faction", "team", "bot", "food_used", "food_cap",
    "cps", "income", "gold", "wood", "units", "buildings", "heroes",
    "kills_u", "kills_h", "kills_b", "lost_u", "lost_h", "lost_b",
    "built", "researched", "casts",
]


def unwrap_preload(path):
    """Strip WC3 PreloadGen wrapper lines and rejoin '  ~' wrapped continuations."""
    raw = []
    for line in open(path, encoding="utf-8-sig", errors="replace"):
        m = re.search(r'call Preload\(\s*"(.*)"\s*\)', line)
        if m:
            txt = m.group(1).replace('\\"', '"').replace("\\\\", "\\")
            if txt.startswith("  ~") and raw:
                raw[-1] += txt[3:]
            else:
                raw.append(txt)
        elif line.startswith(("HEADER ", "SNAP ", "P")):
            raw.append(line.strip())
    return raw


def parse_files(paths):
    header = {"build": "unknown", "diff": "unknown", "bots": 0, "humans": 0}
    snaps = []
    rows = []
    cur_snap = None

    p_re = re.compile(
        r'^P(\d+)\s+fac="([^"]*)"\s+team="([^"]*)"\s+bot=(\d+)\s+food=(\d+)/(\d+)\s+'
        r'cp=(\d+)\s+inc=(\d+)\s+gold=(\d+)\s+wood=(\d+)\s+u=(\d+)\s+b=(\d+)\s+'
        r'heroes=(\S+)\s+kills=(\d+)/(\d+)/(\d+)\s+lost=(\d+)/(\d+)/(\d+)\s+'
        r'built=(\d+)\s+res=(\d+)\s+casts=(\d+)'
    )
    s_re = re.compile(
        r'^SNAP\s+t=(\d+)\s+turn=(\d+)\s+units=(\d+)\s+opm=(\d+)\s+maxops=(\d+)\s+recalls=(\d+)\s+ferries=(\d+)'
    )

    for path in sorted(paths):
        for line in unwrap_preload(path):
            if line.startswith("HEADER "):
                for k, v in re.findall(r"(\w+)=(\S+)", line[7:]):
                    header[k] = v
                continue
            sm = s_re.match(line)
            if sm:
                cur_snap = {
                    "t": int(sm.group(1)), "turn": int(sm.group(2)), "units": int(sm.group(3)),
                    "opm": int(sm.group(4)), "maxops": int(sm.group(5)),
                    "recalls": int(sm.group(6)), "ferries": int(sm.group(7)),
                }
                snaps.append(cur_snap)
                continue
            pm = p_re.match(line)
            if pm and cur_snap is not None:
                rows.append({
                    "t_sec": cur_snap["t"], "turn": cur_snap["turn"],
                    "pid": int(pm.group(1)), "faction": pm.group(2), "team": pm.group(3),
                    "bot": int(pm.group(4)), "food_used": int(pm.group(5)), "food_cap": int(pm.group(6)),
                    "cps": int(pm.group(7)), "income": int(pm.group(8)),
                    "gold": int(pm.group(9)), "wood": int(pm.group(10)),
                    "units": int(pm.group(11)), "buildings": int(pm.group(12)),
                    "heroes": pm.group(13),
                    "kills_u": int(pm.group(14)), "kills_h": int(pm.group(15)), "kills_b": int(pm.group(16)),
                    "lost_u": int(pm.group(17)), "lost_h": int(pm.group(18)), "lost_b": int(pm.group(19)),
                    "built": int(pm.group(20)), "researched": int(pm.group(21)), "casts": int(pm.group(22)),
                })
    return header, snaps, rows


def ensure_measurements():
    if not os.path.exists(MEASUREMENTS):
        with open(MEASUREMENTS, "w", encoding="utf-8", newline="\n") as f:
            csv.writer(f).writerow(SUMMARY_COLS)


def compare_versions(va, vb):
    if not os.path.exists(MEASUREMENTS):
        print("No measurements.csv found yet.")
        return 1
    rows = list(csv.DictReader(open(MEASUREMENTS, encoding="utf-8")))
    ra = [r for r in rows if r["version"] == va]
    rb = [r for r in rows if r["version"] == vb]
    if not ra or not rb:
        print(f"Missing rows: {va} has {len(ra)}, {vb} has {len(rb)}")
        return 1
    diffs = sorted({r["difficulty"] for r in ra} & {r["difficulty"] for r in rb})
    if not diffs:
        print(f"No matching difficulty between {va} and {vb}")
        return 1
    metrics = ["duration_min", "max_units", "avg_orders_pm", "avg_sched_ops",
               "avg_food_pct", "avg_bank", "total_kills", "total_ferries", "total_recalls"]
    for diff in diffs:
        ga = [r for r in ra if r["difficulty"] == diff]
        gb = [r for r in rb if r["difficulty"] == diff]
        print(f"=== Compare {va} (n={len(ga)}) vs {vb} (n={len(gb)}) [difficulty={diff}] ===")
        for m in metrics:
            ma = sum(float(r[m]) for r in ga) / len(ga)
            mb = sum(float(r[m]) for r in gb) / len(gb)
            delta = mb - ma
            print(f"  {m:16s}: {ma:8.1f} -> {mb:8.1f} ({delta:+8.1f})")
    return 0


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("inputs", nargs="*", help="WLAI_stats_*.txt files or directory")
    ap.add_argument("--out", default="timeseries.csv", help="Output per-game timeseries CSV")
    ap.add_argument("--winner", default="-", help="Winning team/faction name")
    ap.add_argument("--winner-min", type=int, default=0, help="Minute winner reached victory")
    ap.add_argument("--date", default=datetime.date.today().isoformat(), help="Date YYYY-MM-DD")
    ap.add_argument("--no-append", action="store_true", help="Do not append to measurements.csv")
    ap.add_argument("--compare", nargs=2, metavar=("VA", "VB"), help="Compare two versions in measurements.csv")
    args = ap.parse_args()

    if args.compare:
        return compare_versions(args.compare[0], args.compare[1])

    paths = []
    for inp in args.inputs:
        if os.path.isdir(inp):
            paths.extend(glob.glob(os.path.join(inp, "WLAI_stats_*.txt")))
        else:
            paths.extend(glob.glob(inp) or [inp])
    if not paths:
        print("No WLAI_stats_*.txt files provided.")
        return 1

    header, snaps, rows = parse_files(paths)
    if not snaps:
        print("No SNAP records found in inputs.")
        return 1

    with open(args.out, "w", encoding="utf-8", newline="\n") as f:
        w = csv.DictWriter(f, fieldnames=TS_COLS)
        w.writeheader()
        w.writerows(rows)
    print(f"wrote {args.out} ({len(rows)} player-minute rows across {len(snaps)} snapshots)")

    last_t = max(s["t"] for s in snaps)
    last_rows = [r for r in rows if r["t_sec"] == last_t]
    food_pcts = [100.0 * r["food_used"] / r["food_cap"] for r in rows if r["food_cap"] > 0 and r["bot"] == 1]
    banks = [r["gold"] for r in rows if r["bot"] == 1]

    summary = {
        "version": header.get("build", "unknown"),
        "difficulty": header.get("diff", "unknown"),
        "date": args.date,
        "duration_min": round(last_t / 60.0, 1),
        "bots": header.get("bots", 0),
        "humans": header.get("humans", 0),
        "winner": args.winner,
        "winner_min": args.winner_min,
        "max_units": max(s["units"] for s in snaps),
        "avg_orders_pm": round(sum(s["opm"] for s in snaps) / len(snaps), 1),
        "avg_sched_ops": round(sum(s["maxops"] for s in snaps) / len(snaps), 1),
        "avg_food_pct": round(sum(food_pcts) / len(food_pcts), 1) if food_pcts else 0.0,
        "avg_bank": round(sum(banks) / len(banks), 1) if banks else 0.0,
        "total_kills": sum(r["kills_u"] + r["kills_h"] + r["kills_b"] for r in last_rows),
        "total_ferries": max(s["ferries"] for s in snaps),
        "total_recalls": max(s["recalls"] for s in snaps),
    }

    if not args.no_append:
        ensure_measurements()
        with open(MEASUREMENTS, "a", encoding="utf-8", newline="\n") as f:
            csv.DictWriter(f, fieldnames=SUMMARY_COLS).writerow(summary)
        print(f"appended summary to {os.path.relpath(MEASUREMENTS, os.getcwd())}: {summary}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
