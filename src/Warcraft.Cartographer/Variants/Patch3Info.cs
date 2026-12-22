using System.Text;
using War3Net.Build.Extensions;
using War3Net.Build.Info;

namespace Warcraft.Cartographer.Variants;

/// <summary>
/// [SL] 0.88.3: writes war3map.w3i in the format of patch 3.0 (39) with the game data version "Forsaken Kingdom".
/// <para>
/// War3Net 6.0.3 only knows format 33. Newer packages bring another C# to Lua compiler with them, which would change
/// the normal map too, so the format 33 bytes are copied and the new fields put in between. Order and default values
/// were checked against a map saved by the 3.0 World Editor (build 24268).
/// </para>
/// </summary>
public static class Patch3Info
{
  private const int SourceFormat = 33;
  private const int TargetFormat = 39;
  private const int EditorVersion = 7000;
  private const int ForsakenKingdom = 2;
  private const int DefaultHud = 128;

  public static byte[] Write(MapInfo info)
  {
    using var source = new MemoryStream();
    using (var infoWriter = new BinaryWriter(source, new UTF8Encoding(false), true))
    {
      infoWriter.Write(info);
    }

    return Convert(source.ToArray());
  }

  public static byte[] Convert(byte[] format33)
  {
    using var output = new MemoryStream();
    using var writer = new BinaryWriter(output);
    var position = 0;

    int ReadInt()
    {
      var value = BitConverter.ToInt32(format33, position);
      position += 4;
      return value;
    }

    void Copy(int bytes)
    {
      writer.Write(format33, position, bytes);
      position += bytes;
    }

    void CopyStrings(int count)
    {
      for (var i = 0; i < count; i++)
      {
        Copy(Array.IndexOf(format33, (byte)0, position) - position + 1);
      }
    }

    var format = ReadInt();
    if (format != SourceFormat)
    {
      throw new InvalidOperationException($"The patch 3.0 variant expects war3map.w3i format {SourceFormat}, found {format}.");
    }

    writer.Write(TargetFormat);
    Copy(4); // map version
    position += 4 + 16;
    writer.Write(EditorVersion);
    writer.Write(3); // game version 3.0.0.24268
    writer.Write(0);
    writer.Write(0);
    writer.Write(24268);
    CopyStrings(4); // name, author, description, recommended players
    Copy(32 + 16 + 8 + 4 + 1); // camera bounds, complements, size, flags, tileset
    Copy(4); // loading screen number
    writer.Write(DefaultHud);
    CopyStrings(4); // loading screen
    Copy(4); // game data set
    CopyStrings(4); // prologue
    Copy(4 + 12 + 4); // fog
    writer.Write(0f); // fog height start, end
    writer.Write(0f);
    writer.Write(10000f); // linear fog start, end
    writer.Write(10000f);
    writer.Write(1f); // fog opacity
    writer.Write(0); // fog over the sky
    Copy(4); // weather
    CopyStrings(1); // sound environment
    Copy(1 + 4 + 4 + 4); // light, water color, script language, supported modes
    position += 4;
    writer.Write(ForsakenKingdom);
    Copy(12); // camera zoom
    foreach (var water in new[] { 0, 100, 10, 0, 50, 20, 100, 0, 100 }) // HD water; the 8th value is its color
    {
      writer.Write(water);
    }

    writer.Write(-1); // minimap color of transparent tiles: white

    var players = BitConverter.ToInt32(format33, position);
    Copy(4);
    for (var i = 0; i < players; i++)
    {
      Copy(8); // id, controller
      var race = BitConverter.ToInt32(format33, position);
      Copy(4);
      writer.Write(race switch { 1 => 1, 2 => 2, 3 => 8, 4 => 4, _ => 64 }); // interface of the race
      Copy(4); // flags
      CopyStrings(1);
      Copy(8 + 16); // start position, ally and enemy priorities
    }

    Copy(format33.Length - position);
    writer.Flush();
    return output.ToArray();
  }
}
