using War3Net.Build;
using War3Net.Build.Object;
using Warcraft.Cartographer.Json;

namespace Warcraft.Cartographer.Variants;

/// <summary>
/// [SL] 0.88.3: adds the units and abilities of mapdata/&lt;map&gt;/UnitData.patch3 and AbilityData.patch3 to a map. It runs AFTER the object data
/// migrations: they look every field up in War3Api.Object, whose data is older than 3.0.
/// </summary>
public static class Patch3Data
{
  public const string Name = "patch3";
  public const string TitleSuffix = " [3.0]";

  public static void Add(Map map, string unitDirectory, string abilityDirectory)
  {
    var units = Files(unitDirectory).Select(JsonHelper.Deserialize<SimpleObjectModification>).ToList();
    var abilities = Files(abilityDirectory).Select(JsonHelper.Deserialize<LevelObjectModification>).ToList();
    map.UnitObjectData!.NewUnits.AddRange(units);
    map.AbilityObjectData!.NewAbilities.AddRange(abilities);
    Console.WriteLine($"Added {units.Count} units and {abilities.Count} abilities of the patch 3.0 variant.");
  }

  private static IEnumerable<string> Files(string directory) =>
    Directory.EnumerateFiles(directory, "*.json").OrderBy(file => file, StringComparer.Ordinal);
}
