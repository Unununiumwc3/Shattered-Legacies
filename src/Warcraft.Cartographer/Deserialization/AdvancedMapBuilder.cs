using System.Diagnostics;
using System.Text;
using CSharpLua;
using Microsoft.CodeAnalysis;
using War3Net.Build;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.IO.Mpq;
using Warcraft.Cartographer.Extensions;
using Warcraft.Cartographer.IO;
using Warcraft.Cartographer.Paths;
using Warcraft.Cartographer.Variants;
using CoreSystemProvider = CSharpLua.CoreSystem.CoreSystemProvider;

namespace Warcraft.Cartographer.Deserialization;

/// <summary>
/// Builds a Warcraft 3 map based on inputs.
/// </summary>
public sealed class AdvancedMapBuilder(AdvancedMapBuilderOptions options)
{
  private const string GraphicsApi = "Direct3D9";

  private bool IsPatch3 => options.Patch3UnitDataPath is not null; // [SL] 0.88.3: --variant patch3

  /// <summary>
  /// Builds a Warcraft 3 map based on the provided inputs and saves it as an MPQ archive to the published maps directory.
  /// </summary>
  public void PublishMapArchive(Map map, IEnumerable<DirectoryEnumerationOptions> additionalFileDirectories)
  {
    SupplementMap(map);

    var mapBuilder = IsPatch3 ? new Patch3MapBuilder(map) : new MapBuilder(map); // [SL] 0.88.3

    foreach (var additionalFileDirectory in additionalFileDirectories)
    {
      AddFiles(mapBuilder, additionalFileDirectory.Path, additionalFileDirectory.SearchPattern ?? "*");
    }

    var archiveCreateOptions = new MpqArchiveCreateOptions
    {
      BlockSize = 3,
      AttributesCreateMode = MpqFileCreateMode.Overwrite,
      ListFileCreateMode = MpqFileCreateMode.Overwrite
    };

    if (mapBuilder is Patch3MapBuilder patch3Builder)
    {
      patch3Builder.BuildPatch3(options.PublishedMapPath, archiveCreateOptions);
    }
    else
    {
      mapBuilder.Build(options.PublishedMapPath, archiveCreateOptions);
    }

    Console.WriteLine($"Published map archive to {Path.GetFullPath(options.PublishedMapPath)}.");
  }

  /// <summary>
  /// [SL] 0.89.3: <see cref="MapBuilder"/> names the files with the separator of the operating system. Warcraft 3 only finds
  /// imports whose name has a backslash, so a map built on Mac or Linux had none of its models, textures and icons.
  /// </summary>
  private static void AddFiles(MapBuilder mapBuilder, string directory, string searchPattern)
  {
    mapBuilder.AddFiles(directory, searchPattern, SearchOption.TopDirectoryOnly);
    foreach (var file in Directory.EnumerateFiles(directory, searchPattern, SearchOption.AllDirectories))
    {
      var name = Path.GetRelativePath(directory, file).Replace(Path.DirectorySeparatorChar, '\\');
      if (name.Contains('\\'))
      {
        mapBuilder.AddFiles(MpqFile.New(File.OpenRead(file), name));
      }
    }
  }

  /// <summary>
  /// Builds a Warcraft 3 map based on the provided inputs and saves it as a directory.
  /// <para>If doing so would cause an existing map to be overwritten, the destination is moved to the backups folder first.</para>
  /// </summary>
  public void SaveMapDirectory(Map map, IEnumerable<PathData> additionalFiles)
  {
    SupplementMap(map);

    if (options.DeleteDestination)
    {
      DeleteOutputDirectory();
    }

    map.BuildDirectory(options.W3XFolderPath, additionalFiles);
    if (IsPatch3 && map.Info != null)
    {
      File.WriteAllBytes(Path.Combine(options.W3XFolderPath, MapInfo.FileName), Patch3Info.Write(map.Info));
    }

    Console.WriteLine($"Exported map folder to {Path.GetFullPath(options.W3XFolderPath)}.");
    if (options.ShouldLaunch)
    {
      LaunchGame(options.Warcraft3ExecutablePath, options.W3XFolderPath);
    }
  }

  /// <summary>
  /// Conditionally adds C# code, a map title, and/or a testing player slot depending on options setup.
  /// </summary>
  private void SupplementMap(Map map)
  {
    if (options.ShouldSetVersion)
    {
      SetMapTitles(map, options.Version);
    }

    if (options.ShouldLaunch && options.TestingPlayerSlot != 0)
    {
      SetTestPlayerSlot(map, options.TestingPlayerSlot);
    }

    if (options.ShouldTranspile)
    {
      AddCSharpCode(map);
    }

    if (options.ShouldMigrate)
    {
      ApplyMigrations(map);
    }

    if (map.Info != null)
    {
      map.Info.MapName += options.TitleSuffix; // [SL] 0.89.2: " [classic]" for the map without 3.0 data
    }

    if (IsPatch3)
    {
      Patch3Data.Add(map, options.Patch3UnitDataPath, options.Patch3AbilityDataPath,
        options.Patch3ItemDataPath, options.Patch3BuffDataPath);
    }
  }

  private void ApplyMigrations(Map map)
  {
    Console.WriteLine("Applying object data migrations...");
    var timer = new Stopwatch();
    timer.Start();

    var objectDatabase = map.GetObjectDatabaseFromMap();
    foreach (var migration in options.MapMigrations)
    {
      migration.Migrate(map, objectDatabase);
    }

    map.UnitObjectData!.FixUnkValues();

    timer.Stop();
    Console.WriteLine($"Completed object data migrations in {timer.Elapsed.Milliseconds} milliseconds.");
  }

  private static void SetMapTitles(Map map, string version)
  {
    if (map.Info == null)
    {
      return;
    }

    // [SL] (0.39.9): use the titles from Info.json and append the version, instead of a hardcoded map name.
    map.Info.MapName = WithVersion(map.Info.MapName, version);
    map.Info.LoadingScreenTitle = WithVersion(map.Info.LoadingScreenTitle, version);
  }

  private static string WithVersion(string? title, string version)
  {
    if (string.IsNullOrEmpty(title))
    {
      return version;
    }

    return title.EndsWith(version, StringComparison.Ordinal) ? title : $"{title} {version}";
  }

  /// <summary>
  ///   Makes all players prior to the given player slot computers,
  ///   so that the given player slot is what the tester will play as when the map is launched.
  /// </summary>
  private static void SetTestPlayerSlot(Map map, int playerSlot)
  {
    if (map.Info == null)
    {
      return;
    }

    foreach (var player in map.Info.Players)
    {
      if (player.Id < playerSlot && player.Id != playerSlot && player.Controller != PlayerController.None)
      {
        player.Controller = PlayerController.Computer;
      }
    }
  }

  public void AddCSharpCode(Map map)
  {
    var compiler = new Compiler(options.CsProjPath, options.ScriptArtifactPath, string.Empty, null!,
      "War3Api.*;WCSharp.*;MacroTools.*;MacroTools.Shared.*;WarcraftLegacies.Shared.*", "", null!, false, null,
      string.Empty)
    {
      IsExportMetadata = true,
      IsModule = false,
      IsInlineSimpleProperty = false,
      IsPreventDebugObject = true,
      IsCommentsDisabled = true
    };

    // Collect required paths and compile
    var coreSystemFiles = CoreSystemProvider.GetCoreSystemFiles()
      .Distinct()
      .ToList();

    // Replace War3Net's Common.lua with WCSharp's, since WCSharp defines its own API.
    coreSystemFiles.Replace(Path.Combine("./CoreSystem", "Common.lua"), "./Lua/WCSharp.lua");

    // Override War3Net's System.traceback with WCSharp's DebugUtils implementation, since CSharpLua's
    // CoreSystem stubs it to "" (Warcraft 3's Lua build has no debug library).
    coreSystemFiles.Add("./Lua/Traceback.lua");

    // [SL] Freeze hunt: the re-entry guard has to run before any other code of war3map.lua, so it wraps the natives
    // before anything copies them. It logs how deeply engine callbacks nest (WLAI_reentry.txt) and cuts runaway
    // chains. SL_REENTRY_GUARD=0 builds without it. See tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md.
    if (Environment.GetEnvironmentVariable("SL_REENTRY_GUARD") != "0")
    {
      coreSystemFiles.Insert(0, "./Lua/ReentryGuard.lua");
    }

    const string blizzardJ = "../../../../../build/blizzard.j";
    const string commonJ = "../../../../../build/common.j";
    var mapScriptBuilder = new MapScriptBuilder();
    mapScriptBuilder.SetDefaultOptionsForCSharpLua();
    mapScriptBuilder.ForceGenerateGlobalDestructableVariable = false;

    var compileResult = map.CompileScript(compiler, mapScriptBuilder, coreSystemFiles, blizzardJ, commonJ);

    // If compilation failed, output an error
    if (!compileResult.Success)
    {
      throw new Exception(compileResult.Diagnostics.First(x => x.Severity == DiagnosticSeverity.Error).GetMessage());
    }

    // Update war3map.lua so you can inspect the generated Lua code easily
    Directory.CreateDirectory(options.ScriptArtifactPath);
    File.WriteAllText(Path.Combine(options.ScriptArtifactPath, PathConventions.MapData.Script), map.Script);
  }

  private void DeleteOutputDirectory()
  {
    if (!Directory.Exists(options.W3XFolderPath))
    {
      return;
    }

    if (options.ShouldBackup)
    {
      BackupFiles(options.BackupPath, options.W3XFolderPath);
    }

    Directory.Delete(options.W3XFolderPath, true);
  }

  private static void BackupFiles(string backupDirectory, string mapPath)
  {
    if (File.Exists(mapPath))
    {
      Directory.CreateDirectory(backupDirectory);
      var backupName = $"{Path.GetFileNameWithoutExtension(mapPath)}-{DateTime.Now:yyyyMMdd_HHmmss}.w3x";
      File.Copy(mapPath, Path.Combine(backupDirectory, backupName));
    }

    if (Directory.Exists(mapPath))
    {
      Directory.CreateDirectory(backupDirectory);
      var backupName = $"{Path.GetFileNameWithoutExtension(mapPath)}-{DateTime.Now:yyyyMMdd_HHmmss}.w3x";
      DirectoryUtils.CopyDirectory(mapPath, Path.Combine(backupDirectory, backupName), true);
    }
  }

  private static void LaunchGame(string warcraft3ExecutablePath, string mapFilePath)
  {
    if (File.Exists(warcraft3ExecutablePath))
    {
      Console.WriteLine("Launching map in Warcraft 3...");
      var commandLineArgs = new StringBuilder();
      var fileVersion = FileVersionInfo.GetVersionInfo(warcraft3ExecutablePath).FileVersion;
      var isReforged = fileVersion != null && Version.Parse(fileVersion) >= new Version(1, 32);
      commandLineArgs.Append(isReforged ? " -launch" : $" -graphicsapi {GraphicsApi}");

      commandLineArgs.Append(" -nowfpause");

      var absoluteMapPath = new FileInfo(mapFilePath).FullName;
      commandLineArgs.Append($" -loadfile \"{absoluteMapPath}\"");

      Process.Start(warcraft3ExecutablePath, commandLineArgs.ToString());
    }
    else
    {
      throw new InvalidOperationException(
        "Please set Warcraft3ExecutablePath in WarcraftLegacies.CLI/appsettings.json to the path of your Warcraft III executable.");
    }
  }
}
