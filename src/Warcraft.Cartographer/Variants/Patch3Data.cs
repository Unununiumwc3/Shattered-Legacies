using War3Net.Build;
using War3Net.Build.Object;
using Warcraft.Cartographer.Json;

namespace Warcraft.Cartographer.Variants;

/// <summary>
/// [SL] 0.88.3: adds the units of mapdata/&lt;map&gt;/UnitData.patch3 to a map. It runs AFTER the object data
/// migrations: they look every field up in War3Api.Object, whose data is older than 3.0.
/// </summary>
public static class Patch3Data
{
  public const string Name = "patch3";
  public const string TitleSuffix = " [3.0]";

  public static void AddUnits(Map map, string directory)
  {
    foreach (var file in Directory.EnumerateFiles(directory, "*.json").OrderBy(file => file, StringComparer.Ordinal))
    {
      var unit = JsonHelper.Deserialize<SimpleObjectModification>(file);
      map.UnitObjectData!.NewUnits.Add(unit);
      Console.WriteLine($"Added {Path.GetFileNameWithoutExtension(file)} from {Path.GetFileName(directory)}.");
    }
  }
}
