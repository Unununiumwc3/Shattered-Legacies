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

  // [SL] 0.88.3
  private void ApplyVariant()
  {
    if (Variant is null)
    {
      return;
    }

    if (Variant != Patch3Data.Name)
    {
      throw new ArgumentException($"Unknown variant '{Variant}'. Known: {Patch3Data.Name}.");
    }

    var output = AdvancedMapBuilderOptions.PublishedMapPath;
    AdvancedMapBuilderOptions.PublishedMapPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(output)!,
      System.IO.Path.GetFileNameWithoutExtension(output) + "-" + Variant + System.IO.Path.GetExtension(output));
    AdvancedMapBuilderOptions.Patch3UnitDataPath = Paths.MapDataPathOptions.UnitDataPath + "." + Variant;
    AdvancedMapBuilderOptions.Patch3AbilityDataPath = Paths.MapDataPathOptions.AbilityDataPath + "." + Variant;
    AdvancedMapBuilderOptions.Patch3ItemDataPath = Paths.MapDataPathOptions.ItemDataPath + "." + Variant;
    AdvancedMapBuilderOptions.Patch3BuffDataPath = Paths.MapDataPathOptions.BuffDataPath + "." + Variant;
    Console.WriteLine("Building the patch 3.0 variant (game data version Forsaken Kingdom).");
  }
}

internal enum MapOutputKind
{
  Directory,
  File
}
