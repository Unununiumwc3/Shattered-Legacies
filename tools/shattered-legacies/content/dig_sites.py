"""Generator for Brann Bronzebeard's dig-site anchors and relic themes (0.89.0, Stop 1).

  python3 tools/shattered-legacies/content/dig_sites.py

Writes src/WarcraftLegacies.Source/ShatteredLegacies/Adventurer/Digs/Anchors.g.cs from the 31 pre-checked dig sites
(6 anchors each = 186 anchors) and 8 relic themes in docs/BRANN_PLAN.md (section 12.6, Appendix B).
"""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "src" / "WarcraftLegacies.Source" / "ShatteredLegacies" / "Adventurer" / "Digs" / "Anchors.g.cs"

# 31 dig sites x 6 pre-checked anchors (Appendix B: walkable +-96, no doodad within 128, no preplaced unit within 350/300)
SITES = [
    ("Badlands", [(15936, -9408), (16576, -8192), (17344, -10304), (14848, -9088), (17536, -8960), (16640, -6976)]),
    ("Loch Modan", [(14656, -7424), (16192, -6720), (15296, -6784), (15168, -3584), (14080, -6336), (13440, -6720)]),
    ("Searing Gorge", [(15744, -8576), (14976, -9600), (15744, -9472), (14976, -6976), (14336, -7680), (12480, -9216)]),
    ("Wetlands", [(14272, -1536), (15488, -2624), (13120, -2112), (14656, -2112), (13696, -960), (14528, -3392)]),
    ("Arathi", [(16640, 1920), (17408, 1600), (14848, 1856), (15936, 768), (18240, 1792), (15808, -448)]),
    ("Alterac", [(11840, 4800), (12864, 6720), (12544, 5824), (11904, 7616), (12416, 5184), (11712, 4160)]),
    ("Plaguelands", [(12352, 9536), (11968, 7936), (12736, 10432), (12736, 7040), (12800, 8896), (13120, 7808)]),
    ("Twilight Highlands", [(21056, -2304), (19712, -2496), (19328, -3520), (19264, -1856), (19136, -2880), (19904, -1024)]),
    ("Westfall", [(8384, -15168), (8640, -16640), (8320, -15872), (6976, -17344), (7872, -16640), (6720, -15872)]),
    ("Duskwood", [(14080, -16064), (10304, -16512), (11584, -14656), (12800, -14656), (10816, -17088), (13696, -16832)]),
    ("Swamp of Sorrows", [(16576, -14720), (16896, -15424), (19136, -15040), (17216, -16704), (16192, -15616), (16896, -14144)]),
    ("Zul'Gurub", [(10944, -18688), (11648, -19072), (12864, -17728), (14208, -18880), (12480, -18432), (13504, -19008)]),
    ("Stranglethorn", [(10176, -21376), (10496, -20096), (13056, -22720), (11840, -20224), (11328, -19648), (11136, -22208)]),
    ("Howling Fjord", [(7296, 15040), (5632, 13440), (5760, 16320), (5504, 14528), (6912, 16000), (4864, 14784)]),
    ("Grizzly Hills", [(5632, 19136), (4928, 19200), (6848, 18944), (6336, 19648), (7424, 17920), (7488, 18624)]),
    ("Storm Peaks", [(2560, 23680), (1792, 23680), (4288, 22720), (1664, 22784), (3072, 22592), (3520, 23552)]),
    ("Dragonblight", [(-1408, 18048), (-448, 16192), (-1920, 16192), (-576, 18688), (-512, 19520), (128, 18112)]),
    ("Borean Tundra", [(-7296, 15168), (-7488, 16704), (-8192, 16512), (-7040, 16000), (-8896, 16704), (-6464, 15616)]),
    ("Suramar", [(-448, 5504), (960, 4992), (-320, 8000), (768, 6784), (-960, 6400), (-1472, 6912)]),
    ("Azsuna", [(-384, 5568), (-2560, 6272), (-2432, 7360), (-960, 6272), (-1472, 5376), (-2880, 4096)]),
    ("Eldarath", [(-8256, 4288), (-7552, 1728), (-9408, 2880), (-8064, 2496), (-7872, 3584), (-8640, 2112)]),
    ("Winterspring", [(-10880, 6464), (-8192, 7360), (-9344, 6592), (-9280, 7488), (-9856, 5760), (-10112, 6720)]),
    ("Darkshore", [(-16448, 7104), (-17536, 5184), (-18048, 7104), (-16576, 6080), (-17472, 4352), (-18496, 8128)]),
    ("Stonetalon", [(-17408, 448), (-17728, -1088), (-18240, 128), (-17344, -704), (-17856, 960), (-18432, -768)]),
    ("Desolace", [(-19840, -4608), (-18368, -4032), (-18944, -2880), (-19584, -3456), (-19456, -5312), (-18240, -2496)]),
    ("Barrens", [(-10816, -4928), (-13312, -3328), (-13248, -6400), (-11776, -5056), (-11968, -3264), (-13440, -5696)]),
    ("Dire Maul", [(-15296, -9216), (-18432, -8832), (-16576, -9664), (-17664, -9984), (-17664, -9280), (-16064, -10112)]),
    ("Zul'Farrak", [(-10368, -14592), (-10240, -13440), (-9728, -14080), (-11392, -15360), (-9152, -14080), (-11072, -14592)]),
    ("Tanaris", [(-9920, -14208), (-10240, -15808), (-9728, -15104), (-9088, -14592), (-11456, -15360), (-12544, -15168)]),
    ("Uldum", [(-13248, -18432), (-14784, -18496), (-14464, -19648), (-13440, -16576), (-14016, -16000), (-14272, -17024)]),
    ("Silithus", [(-15488, -13440), (-17728, -14720), (-15936, -14528), (-16128, -12672), (-17920, -15424), (-18624, -13824)]),
]

THEMES = [
    ("Dwarven", "dwarven", "IZj1", ["Loch Modan", "Badlands", "Searing Gorge", "Wetlands", "Arathi"]),
    ("Troll", "troll", "IZj2", ["Zul'Gurub", "Swamp of Sorrows", "Zul'Farrak", "Stranglethorn", "Tanaris"]),
    ("Kaldorei", "kaldorei", "IZj3", ["Dire Maul", "Darkshore", "Stonetalon", "Winterspring", "Desolace"]),
    ("Vrykul", "vrykul", "IZj4", ["Howling Fjord", "Grizzly Hills", "Storm Peaks", "Dragonblight", "Borean Tundra"]),
    ("Highborne", "highborne", "IZj5", ["Eldarath", "Azsuna", "Suramar", "Dire Maul", "Winterspring"]),
    ("Tol'vir", "tolvir", "IZj6", ["Uldum", "Silithus", "Tanaris", "Zul'Farrak", "Desolace"]),
    ("Lost Kingdoms", "human", "IZj7", ["Alterac", "Arathi", "Plaguelands", "Westfall", "Duskwood"]),
    ("Titan", "titan", "IZj8", ["Badlands", "Uldum", "Storm Peaks", "Twilight Highlands", "Barrens"]),
]


def main():
    site_idx = {name: i for i, (name, _) in enumerate(SITES)}
    for tname, _, _, tlist in THEMES:
        for s in tlist:
            assert s in site_idx, f"Unknown site {s!r} in theme {tname}"

    OUT.parent.mkdir(parents=True, exist_ok=True)
    lines = [
        "// <auto-generated> tools/shattered-legacies/content/dig_sites.py -- do not edit </auto-generated>",
        "namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs",
        "{",
        "  internal static class Anchors",
        "  {",
        f"    internal const int SiteCount = {len(SITES)};",
        "    internal const int AnchorsPerSite = 6;",
        f"    internal const int ThemeCount = {len(THEMES)};",
        "",
        "    internal static string[] SiteNames =",
        "    {",
        "      " + ", ".join(f'"{name}"' for name, _ in SITES),
        "    };",
        "",
        "    internal static float[] AnchorX =",
        "    {",
    ]
    for name, pts in SITES:
        lines.append("      " + ", ".join(f"{x}f" for x, _ in pts) + f", // {name}")
    lines += [
        "    };",
        "",
        "    internal static float[] AnchorY =",
        "    {",
    ]
    for name, pts in SITES:
        lines.append("      " + ", ".join(f"{y}f" for _, y in pts) + f", // {name}")
    lines += [
        "    };",
        "",
        "    internal static string[] ThemeNames =",
        "    {",
        "      " + ", ".join(f'"{t[0]}"' for t in THEMES),
        "    };",
        "",
        "    internal static string[] ThemeKeys =",
        "    {",
        "      " + ", ".join(f'"{t[1]}"' for t in THEMES),
        "    };",
        "",
        "    internal static string[] ThemeRelicCodes =",
        "    {",
        "      " + ", ".join(f'"{t[2]}"' for t in THEMES),
        "    };",
        "",
        "    // 5 site indices per theme (ThemeCount * 5)",
        "    internal static int[] ThemeSites =",
        "    {",
    ]
    for tname, _, _, tlist in THEMES:
        idxs = ", ".join(str(site_idx[s]) for s in tlist)
        lines.append(f"      {idxs}, // {tname}")
    lines += [
        "    };",
        "",
        "    internal static int FindSite(string name)",
        "    {",
        "      for (var i = 0; i < SiteNames.Length; i++)",
        "      {",
        "        if (SiteNames[i] == name)",
        "        {",
        "          return i;",
        "        }",
        "      }",
        "",
        "      return -1;",
        "    }",
        "  }",
        "}",
        "",
    ]
    OUT.write_text("\n".join(lines), encoding="utf-8")
    print(f"dig_sites.py: wrote {len(SITES)} sites ({len(SITES) * 6} anchors), {len(THEMES)} themes.")


if __name__ == "__main__":
    main()
