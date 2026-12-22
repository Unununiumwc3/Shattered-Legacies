using War3Net.Build;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.IO.Mpq;

namespace Warcraft.Cartographer.Variants;

/// <summary>
/// [SL] 0.88.3: packs a map whose war3map.w3i is in the 3.0 format (<see cref="Patch3Info"/>).
/// </summary>
public sealed class Patch3MapBuilder(Map map) : MapBuilder(map)
{
  /// <summary>
  /// Replaces <see cref="MapBuilder.Build(string, MpqArchiveCreateOptions)"/>, which would read the 3.0 file again
  /// with a reader that does not know its format.
  /// </summary>
  public void BuildPatch3(string path, MpqArchiveCreateOptions createOptions) =>
    CreateArchiveBuilder().SaveMapWithPreArchiveData(path, createOptions, Map.Info!);

  protected override MpqArchiveBuilder CreateArchiveBuilder()
  {
    var info = Map.Info ?? throw new InvalidOperationException("The map has no Info.json.");
    var normalInfoName = MpqHash.GetHashedFileName(MapInfo.FileName);
    var archive = new MpqArchiveBuilder();
    // The normal header file is filtered out here: without Map.Info the script would silently be left out, too.
    foreach (var file in base.CreateArchiveBuilder().ModifiedFiles.Where(file => file.Name != normalInfoName))
    {
      archive.AddFile(file);
    }

    archive.AddFile(MpqFile.New(new MemoryStream(Patch3Info.Write(info)), MapInfo.FileName));
    return archive;
  }
}
