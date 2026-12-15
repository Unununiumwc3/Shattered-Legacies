using System.Diagnostics.CodeAnalysis;
using MacroTools.Shared;
using WarcraftLegacies.Shared.FactionObjectLimits;

namespace WarcraftLegacies.Shared;

/// <summary>
/// Provides access to collated, manually configured object information.
/// </summary>
public sealed class ObjectInfoRepository
{
  private readonly Dictionary<int, ObjectInfo> _byObjectId = new();
  private readonly List<ObjectInfo> _all = new();

  /// <summary>
  /// Initializes a new instance of the <see cref="ObjectInfoRepository"/> class.
  /// </summary>
  public ObjectInfoRepository()
  {
    AddFactionObjectInfo(AhnqirajObjectInfo.GetAllObjectInfos());
    AddFactionObjectInfo(BlackEmpireObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(DalaranObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(DraeneiObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(DruidsObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(FelHordeObjectInfo.GetAllObjectInfos());
    AddFactionObjectInfo(OrcishHordeObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(TaurenTribesObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(FrostwolfObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(GilneasObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(IllidariObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(IronforgeObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(KultirasObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(LegionObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(LordaeronObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(QuelthalasObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(ScarletCrusadeObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.ForsakenObjectInfo.GetAllObjectLimits()); // [SL] (0.54)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.TwilightHammerObjectInfo.GetAllObjectLimits()); // [SL]
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.KezanEnterpriseObjectInfo.GetAllObjectLimits()); // [SL] (0.58)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.KezanSlaveCampsObjectInfo.GetAllObjectLimits()); // [SL] (0.60)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.AshtongueObjectInfo.GetAllObjectLimits()); // [SL] (0.63)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.DragonmawObjectInfo.GetAllObjectLimits()); // [SL] (0.80)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.ZandalariObjectInfo.GetAllObjectLimits()); // [SL] (0.80)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.NazjatarObjectInfo.GetAllObjectLimits()); // [SL] (0.84)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.DefiasObjectInfo.GetAllObjectLimits()); // [SL] (0.85)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.CentaurObjectInfo.GetAllObjectLimits()); // [SL] (0.85)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.DarkIronObjectInfo.GetAllObjectLimits()); // [SL] (0.86)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.DarkIronForcesObjectInfo.GetAllObjectLimits()); // [SL] (0.87)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.FurbolgObjectInfo.GetAllObjectLimits()); // [SL] (0.86)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.EbonBladeObjectInfo.GetAllObjectLimits()); // [SL] (0.80)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.EtherealObjectInfo.GetAllObjectLimits()); // [SL] (0.83.0, N13)
    AddFactionObjectInfo(ShatteredLegacies.FactionObjectLimits.SatyrObjectInfo.GetAllObjectLimits()); // [SL] (0.84.0, N61)
    AddFactionObjectInfo(ScourgeObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(SentinelsObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(SkywallObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(StormwindObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(SunfuryObjectInfo.GetAllObjectLimits());
    AddFactionObjectInfo(WarsongObjectInfo.GetAllObjectLimits());
  }

  /// <summary>
  /// Gets all object information from every single faction.
  /// </summary>
  public List<ObjectInfo> GetAllObjectInfo() => _all;

  /// <summary>
  /// Gets the object information for a specific object type.
  /// </summary>
  public bool TryGetObjectInfo(int objectTypeId, [NotNullWhen(true)] out ObjectInfo? objectLimit)
  {
    objectLimit = _byObjectId.TryGetValue(objectTypeId, out var value) ? value : null;
    return value != null;
  }

  private void AddFactionObjectInfo(IEnumerable<ObjectInfo> factionObjectLimits)
  {
    foreach (var (objectTypeId, objectInfo) in factionObjectLimits)
    {
      if (_byObjectId.TryAdd(objectTypeId, objectInfo))
      {
        _all.Add(objectInfo);
      }
    }
  }
}
