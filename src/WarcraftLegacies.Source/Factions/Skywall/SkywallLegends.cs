using MacroTools.Legends;
using MacroTools.PreplacedWidgets;

namespace WarcraftLegacies.Source.Factions.Skywall;

public sealed class SkywallLegends
{
  public LegendaryHero Ertan { get; }
  public LegendaryHero Aqir { get; }
  // [SL] 0.84.0 (N63): Ragnaros hero removed from Skywall (leads Old Gods Fireland Invasion instead).
  public LegendaryHero Neptulon { get; }
  public Capital Vortex { get; }

  public SkywallLegends()
  {
    Ertan = new LegendaryHero("Ertan")
    {
      UnitType = UNIT_E023_GRAND_VIZIER_SKYWALL,
      StartingXp = 0,
    };

    Aqir = new LegendaryHero("Al'Aqir")
    {
      UnitType = UNIT_U01S_WINDLORD_SKYWALL,
      StartingXp = 1000,
    };

    Neptulon = new LegendaryHero("Neptulon")
    {
      UnitType = UNIT_UELN_THE_TIDEHUNTER_SKYWALL,
      StartingXp = 4000,
    };

    Vortex = new Capital
    {
      Unit = AllPreplacedWidgets.Units.Get(UNIT_NELC_VORTEX_PINNACLE_SKYWALL_T3),
      Capturable = true,
      Essential = true
    };
  }
  public void RegisterLegends()
  {
    LegendaryHeroManager.Register(Ertan);
    LegendaryHeroManager.Register(Aqir);
    LegendaryHeroManager.Register(Neptulon);
    CapitalManager.Register(Vortex);
  }
}
