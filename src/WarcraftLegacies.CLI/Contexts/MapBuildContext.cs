using System;
using Warcraft.Cartographer.Deserialization;
using Warcraft.Cartographer.Variants;
using WarcraftLegacies.CLI.Migrations;
using WarcraftLegacies.CLI.Settings;

namespace WarcraftLegacies.CLI.Contexts;

internal sealed class MapBuildContext : MapCommandContext
{
  private readonly IncludeFromMap _include;

  public AdvancedMapBuilderOptions AdvancedMapBuilderOptions { get; }

  public MapOutputKind OutputKind { get; set; }

  public MapBuildContext(string mapName, IncludeFromMap include, bool deleteDestination) : base(mapName, include, deleteDestination)
  {
    AdvancedMapBuilderOptions = DefaultOptionsFactory.CreateAdvancedMapBuilderOptions(Paths);
    AdvancedMapBuilderOptions.DeleteDestination = deleteDestination;
    AdvancedMapBuilderOptions.ShouldTranspile = include.HasFlag(IncludeFromMap.Script);

    _include = include;
  }

  public override void Execute()
  {
    // Built here rather than in the constructor so that --locale, which the command applies after construction,
    // is already known.
    ApplyLocale();
    if (Locale is not null)
    {
      var output = AdvancedMapBuilderOptions.PublishedMapPath;
      AdvancedMapBuilderOptions.PublishedMapPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(output)!,
        System.IO.Path.GetFileNameWithoutExtension(output) + "-" + Locale + System.IO.Path.GetExtension(output));
    }

    ApplyVariant();

    AdvancedMapBuilderOptions.MapMigrations = MapMigrationProvider.GetMapMigrations();

    var mapConverterOptions = DefaultOptionsFactory.CreateMapDataToMapConverterOptions(Paths, Locale);
    mapConverterOptions.IncludeFromMap = _include;

    var converter = new MapDataToMapConverter(mapConverterOptions);
    var builder = new AdvancedMapBuilder(AdvancedMapBuilderOptions);

    if (Locale is not null)
    {
      Console.WriteLine($"Building from the '{Locale}' map data overlay.");
    }

    switch (OutputKind)
    {
      case MapOutputKind.Directory:
        {
          var (map, directories) = converter.ConvertToMapAndAdditionalFiles();
          builder.SaveMapDirectory(map, directories);
          break;
        }

      case MapOutputKind.File:
        {
          var (map, directories) = converter.ConvertToMapAndAdditionalFileDirectories();
          builder.PublishMapArchive(map, directories);
          break;
        }

      default:
        throw new ArgumentOutOfRangeException($"Unsupported output kind: {OutputKind}");
    }
  }

  // [SL] 0.88.3; 0.89.2: the 3.0 map is the default and has the plain file name, the other one ends in "-classic"
  private void ApplyVariant()
  {
    var data = Paths.MapDataPathOptions;
    var hasPatch3 = System.IO.Directory.Exists(data.UnitDataPath + "." + Patch3Data.Name);
    var variant = Variant ?? (hasPatch3 ? Patch3Data.Name : ClassicVariant);
    if (variant == ClassicVariant)
    {
      if (hasPatch3)
      {
        var output = AdvancedMapBuilderOptions.PublishedMapPath;
        AdvancedMapBuilderOptions.PublishedMapPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(output)!,
          System.IO.Path.GetFileNameWithoutExtension(output) + "-" + variant + System.IO.Path.GetExtension(output));
        AdvancedMapBuilderOptions.TitleSuffix = " [classic]";
        Console.WriteLine("Building the classic variant (without the game data of patch 3.0).");
      }

      return;
    }

    if (variant != Patch3Data.Name || !hasPatch3)
    {
      throw new ArgumentException($"Unknown variant '{variant}' for this map. Known: {Patch3Data.Name}, {ClassicVariant}.");
    }

    AdvancedMapBuilderOptions.Patch3UnitDataPath = data.UnitDataPath + "." + variant;
    AdvancedMapBuilderOptions.Patch3AbilityDataPath = data.AbilityDataPath + "." + variant;
    AdvancedMapBuilderOptions.Patch3ItemDataPath = data.ItemDataPath + "." + variant;
    AdvancedMapBuilderOptions.Patch3BuffDataPath = data.BuffDataPath + "." + variant;
    Console.WriteLine("Building with the game data of patch 3.0 (Forsaken Kingdom); without it: --variant classic.");
  }

  private const string ClassicVariant = "classic";
}

internal enum MapOutputKind
{
  Directory,
  File
}
