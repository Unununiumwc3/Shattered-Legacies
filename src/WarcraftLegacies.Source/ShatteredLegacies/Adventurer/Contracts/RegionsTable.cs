using System.Collections.Generic;
using MacroTools.ControlPoints;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Maps all 204 map Control Points into the 8 contract regions of BRANN_PLAN.md 4.5 & Appendix A.
  // Region 0 = Own Zone (Argus, Deepholm, Ahn'Qiraj, Ny'alotha, Void Dungeons, Trading Posts -- never Regional Contracts).
  internal static class RegionsTable
  {
    internal const int OwnZone = 0;
    internal const int NorthKalimdor = 1;
    internal const int SouthKalimdor = 2;
    internal const int NorthAlliance = 3;
    internal const int SouthAlliance = 4;
    internal const int TheIslands = 5;
    internal const int Northrend = 6;
    internal const int Nerubian = 7;
    internal const int Outland = 8;

    internal static string[] Names =
    {
      "Own Zone",
      "North Kalimdor",
      "South Kalimdor",
      "North Alliance",
      "South Alliance",
      "The Islands",
      "Northrend",
      "Nerubian Kingdom",
      "Outland"
    };

    private static Dictionary<string, int> _byName;

    internal static void EnsureLoaded()
    {
      if (_byName != null)
      {
        return;
      }

      _byName = new Dictionary<string, int>();
      AddAll(NorthKalimdor, new[]
      {
        "Nordrassil", "Northern Ashenvale", "Astranaar", "Azshara Coast", "Stonetalon Peak", "Winterspring",
        "Moonglade", "Darkshore", "Windshear Crossing", "Grove of the Ancients", "Felwood", "Southern Ashenvale",
        "Auberdine", "Eldarath", "Ascendant's Rise", "Shrine to Malorne", "Sulfuron Spire"
      });
      AddAll(SouthKalimdor, new[]
      {
        "Northern Barrens", "Desolace", "Tanaris", "Stoneyard", "Stonemaul", "Un'Goro Crater", "Thousand Needles",
        "Feralas", "Southern Barrens", "Ruins of Ahn'Qiraj", "Echo Isles", "Thunderbluff", "Durotar", "Silithus",
        "Gadgetzan", "Feathermoon", "Dire Maul", "Orgrimmar Outskirts", "Zul'Farrak", "Mulgore", "Ratchet",
        "Dustwallow Marsh", "Uldum", "Lost City of the Tol'vir", "Shimmering Flats", "Theramore Isle",
        "Spinebark Grove", "Throne of the Four Winds", "The Vortex Pinnacle", "Spitescale Cove"
      });
      AddAll(NorthAlliance, new[]
      {
        "Quel'Danas", "Silvermoon", "Eversong Woods", "Tranquillien", "Zul'Aman", "Stratholme", "Hearthglen",
        "Havenshire", "Corin's Crossing", "Andorhal", "Caer Darrow", "Tyr's Hand", "Brill", "Tirisfal Glades",
        "Lordaeron City", "Silverpine Forest", "Dalaran", "Alterac Mountains", "Strahnbrad", "Durnholde",
        "Southshore", "Hinterlands", "Jintha'Alor", "Arathi Highlands", "Stromgarde", "Keel Harbor",
        "Gilneas City", "Tempest Reach", "Duskhaven", "Blackwald"
      });
      AddAll(SouthAlliance, new[]
      {
        "Dun Modr", "Wetlands", "Menethil Harbour", "Ironforge", "Gnomeregan", "Loch Modan", "Dun Morogh",
        "Northern Highlands", "Dragonmaw Port", "Grim Batol", "Southern Highlands", "Highbank", "Searing Gorge",
        "Northern Badlands", "Fuselight", "Blackrock Depths", "Burning Steppes", "Redridge Mountains",
        "Stormwind City", "Elwynn Forest", "Westfall", "Duskwood", "Deadwind Pass", "Swamp of Sorrows",
        "Nethergarde Keep", "Blasted Lands", "Western Stranglethorn", "Zul'Gurub", "Stranglethorn",
        "Booty Bay", "Jaguero Isle"
      });
      AddAll(TheIslands, new[]
      {
        "Stormsong Valley", "Boralus", "Drustvar", "Tiragarde Sound", "Balor", "Kezan", "Nazmir", "Zuldazar",
        "Tel'Abim", "Azsuna", "Val'sharah", "Stormheim", "Suramar", "Tomb of Sargeras", "Maelstrom", "The Abyss",
        "Zin-Azshari", "Tol Barad", "Teldrassil", "Azuremyst Isle", "Silvermyst Island", "Alcaz Isle",
        "Ranazjar Isle", "Isle of Dread"
      });
      AddAll(Northrend, new[]
      {
        "Icecrown Citadel", "Icecrown Glacier", "Mord'rethar", "Mord\u2019rethar", "Sholazar Basin",
        "Crystalsong Forest", "En'Kilah", "The Nexus", "Dragonblight", "Borean Tundra", "Storm Peaks",
        "Zul'Drak", "Drak'Tharon Keep", "Grizzly Hills", "Venture Bay", "Howling Fjords", "Scarlet Harbour"
      });
      AddAll(Nerubian, new[]
      {
        "Azjol-Nerub", "The Gilded Gate", "The Brood Pit", "Hadronox's Lair", "Ruins of Azj'Aqir", "Kith'ix's Delve"
      });
      AddAll(Outland, new[]
      {
        "Hellfire Peninsula", "Nagrand", "Shattrath City", "Halaar", "Kil'sorrow Fortress", "Farahlon",
        "Area 52", "Netherstorm", "Blade's Edge Mountains", "Terokkar Forest", "Black Temple", "Shadowmoon Valley",
        "West-Zangarmarsh", "East-Zangarmarsh", "Warden's Cage", "Altar of Shatar"
      });
    }

    private static void AddAll(int region, string[] names)
    {
      for (var i = 0; i < names.Length; i++)
      {
        _byName[names[i]] = region;
      }
    }

    internal static int RegionOfName(string cpName)
    {
      if (string.IsNullOrEmpty(cpName))
      {
        return OwnZone;
      }

      EnsureLoaded();
      var key = cpName.Trim();
      return _byName.TryGetValue(key, out var r) ? r : OwnZone;
    }

    internal static int RegionOf(ControlPoint cp)
    {
      return cp == null ? OwnZone : RegionOfName(cp.Name);
    }

    internal static string RegionName(int region)
    {
      return region >= 0 && region < Names.Length ? Names[region] : "Unknown";
    }
  }
}
