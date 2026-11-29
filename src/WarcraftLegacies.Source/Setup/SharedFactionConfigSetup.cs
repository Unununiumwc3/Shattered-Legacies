using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Shared;

namespace WarcraftLegacies.Source.Setup;

/// <summary>
/// Responsible for registering all researches shared by all <see cref="Faction"/>s.
/// </summary>
public static class SharedFactionConfigSetup
{
  /// <summary>
  /// Adds to the <see cref="Faction"/> any globally shared object limits, like basic attack and defense researches.
  /// </summary>
  public static void AddSharedFactionConfig(Faction faction)
  {
    faction.ModObjectLimit(UPGRADE_RHME_COPPER_FORGED_WEAPONRY_UNIVERSAL_UPGRADE, 8);
    faction.ModObjectLimit(UPGRADE_RHAR_COPPER_ARMOR_PLATING_UNIVERSAL_UPGRADE, 8);
    faction.ModObjectLimit(UPGRADE_R04R_NAVIGATION_UNIVERSAL_UPGRADE, Faction.Unlimited);
    faction.ModObjectLimit(UPGRADE_R09X_FLIGHT_UNIVERSAL_UPGRADE, Faction.Unlimited);
    faction.ModObjectLimit(UPGRADE_R00C_IMPROVED_CANNONS_UNIVERSAL_UPGRADE, Faction.Unlimited);
    faction.ModObjectLimit(UPGRADE_R006_FORTIFIED_HULLS_UNIVERSAL_UPGRADE, Faction.Unlimited);

    // Shared farm cap: 6 farms max for standard factions (3 for Sunfury/Kael's Arboretums).
    // Exclude structures also tagged as Tower (e.g. Scourge Ziggurat towers, AQ Pillars).
    if (faction.TryGetObjectByCategory(UnitCategory.Farm, out var farms) && farms != null)
    {
      var towerSet = new HashSet<int>();
      if (faction.TryGetObjectByCategory(UnitCategory.Tower, out var towers) && towers != null)
      {
        for (var i = 0; i < towers.Count; i++)
        {
          towerSet.Add(towers[i]);
        }
      }

      for (var i = 0; i < farms.Count; i++)
      {
        var farmId = farms[i];
        if (towerSet.Contains(farmId))
        {
          continue;
        }

        var cap = farmId == UNIT_H0C7_ARBORETUM_SUNFURY_FARM ? 3 : 6;
        faction.SetObjectLimit(farmId, cap);
      }
    }
  }
}
