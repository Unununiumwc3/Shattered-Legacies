using War3Net.Build;
using War3Net.Build.Object;
using Warcraft.Cartographer.Json;

namespace Warcraft.Cartographer.Variants;

/// <summary>
/// [SL] 0.88.3 / 0.89.0: adds the units, abilities, items and buffs of mapdata/&lt;map&gt;/{UnitData,AbilityData,ItemData,BuffData}.patch3
/// to a map. Missing folders are skipped cleanly. Runs AFTER the object data migrations: they look every field up in
/// War3Api.Object, whose data is older than 3.0.
/// </summary>
public static class Patch3Data
{
  public const string Name = "patch3";
  public const string TitleSuffix = " [3.0]";

  public static void Add(Map map, string? unitDirectory, string? abilityDirectory,
    string? itemDirectory = null, string? buffDirectory = null)
  {
    var units = Files(unitDirectory).Select(JsonHelper.Deserialize<SimpleObjectModification>).ToList();
    var abilities = Files(abilityDirectory).Select(JsonHelper.Deserialize<LevelObjectModification>).ToList();
    var items = Files(itemDirectory).Select(JsonHelper.Deserialize<SimpleObjectModification>).ToList();
    var buffs = Files(buffDirectory).Select(JsonHelper.Deserialize<SimpleObjectModification>).ToList();

    if (units.Count > 0)
    {
      map.UnitObjectData ??= new UnitObjectData(ObjectDataFormatVersion.v3);
      foreach (var u in units)
      {
        (u.NewId == 0 ? map.UnitObjectData.BaseUnits : map.UnitObjectData.NewUnits).Add(u);
      }
    }

    if (abilities.Count > 0)
    {
      map.AbilityObjectData ??= new AbilityObjectData(ObjectDataFormatVersion.v3);
      foreach (var a in abilities)
      {
        (a.NewId == 0 ? map.AbilityObjectData.BaseAbilities : map.AbilityObjectData.NewAbilities).Add(a);
      }
    }

    if (items.Count > 0)
    {
      map.ItemObjectData ??= new ItemObjectData(ObjectDataFormatVersion.v3);
      foreach (var it in items)
      {
        (it.NewId == 0 ? map.ItemObjectData.BaseItems : map.ItemObjectData.NewItems).Add(it);
      }
    }

    if (buffs.Count > 0)
    {
      map.BuffObjectData ??= new BuffObjectData(ObjectDataFormatVersion.v3);
      foreach (var b in buffs)
      {
        (b.NewId == 0 ? map.BuffObjectData.BaseBuffs : map.BuffObjectData.NewBuffs).Add(b);
      }
    }

    Console.WriteLine($"Added {units.Count} units, {abilities.Count} abilities, {items.Count} items and {buffs.Count} buffs of the patch 3.0 variant.");
  }

  private static IEnumerable<string> Files(string? directory) =>
    string.IsNullOrEmpty(directory) || !Directory.Exists(directory)
      ? Enumerable.Empty<string>()
      : Directory.EnumerateFiles(directory, "*.json").OrderBy(file => file, StringComparer.Ordinal);
}
