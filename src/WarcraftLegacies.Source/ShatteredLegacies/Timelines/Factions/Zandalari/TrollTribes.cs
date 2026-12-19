using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.88.0: Conquest of the Four Troll Tribes.
  // Each conquered troll city places an unbuildable regional barracks at that city training 2 exclusive stock-model
  // tribe units + 1 tribe demi-hero (limit 1, non-hero ~1850-2050 HP), and unlocks that tribe's Loa Pact(s).
  internal static class TrollTribes
  {
    private static bool _amaniDone;
    private static bool _drakkariDone;
    private static bool _sandfuryDone;
    private static bool _gurubashiDone;

    internal static void LockAll(Faction fac)
    {
      // Regional barracks (placed by code, never built by workers)
      fac.SetObjectLimit(Objects0880.AmaniBarracks, 0);
      fac.SetObjectLimit(Objects0880.DrakkariBarracks, 0);
      fac.SetObjectLimit(Objects0880.SandfuryBarracks, 0);
      fac.SetObjectLimit(Objects0880.GurubashiBarracks, 0);
      // Exclusive tribe units
      fac.SetObjectLimit(Objects0880.AmaniBerserker, 0);
      fac.SetObjectLimit(Objects0880.AmaniShadowPriest, 0);
      fac.SetObjectLimit(Objects0880.IceTrollBerserker, 0);
      fac.SetObjectLimit(Objects0880.IceTrollPriest, 0);
      fac.SetObjectLimit(Objects0880.SandfuryAxeThrower, 0);
      fac.SetObjectLimit(Objects0880.SandfurySoulEater, 0);
      fac.SetObjectLimit(Objects0880.GurubashiBerserker, 0);
      fac.SetObjectLimit(Objects0880.HakkariBloodPriest, 0);
      // Tribe demi-heroes (limit 1 each once unlocked)
      fac.SetObjectLimit(Objects0880.TrollZuljin, 0);
      fac.SetObjectLimit(Objects0880.TrollDrakuru, 0);
      fac.SetObjectLimit(Objects0880.TrollUkorz, 0);
      fac.SetObjectLimit(Objects0880.TrollJindo, 0);
    }

    internal static void UnlockAmani(Faction fac)
    {
      if (_amaniDone || fac?.Player == null)
      {
        return;
      }

      _amaniDone = true;
      UnlockTribe(fac, UNIT_N01V_ZUL_AMAN, Objects0880.AmaniBarracks,
        Objects0880.AmaniBerserker, Objects0880.AmaniShadowPriest, Objects0880.TrollZuljin,
        "Amani", "Zul'jin");
      TrollLoaPacts.UnlockAmani(fac.Player);
    }

    internal static void UnlockDrakkari(Faction fac)
    {
      if (_drakkariDone || fac?.Player == null)
      {
        return;
      }

      _drakkariDone = true;
      UnlockTribe(fac, UNIT_N00H_ZUL_DRAK, Objects0880.DrakkariBarracks,
        Objects0880.IceTrollBerserker, Objects0880.IceTrollPriest, Objects0880.TrollDrakuru,
        "Drakkari", "Drakuru");
      TrollLoaPacts.UnlockDrakkari(fac.Player);
    }

    internal static void UnlockSandfury(Faction fac)
    {
      if (_sandfuryDone || fac?.Player == null)
      {
        return;
      }

      _sandfuryDone = true;
      UnlockTribe(fac, UNIT_N092_ZUL_FARRAK, Objects0880.SandfuryBarracks,
        Objects0880.SandfuryAxeThrower, Objects0880.SandfurySoulEater, Objects0880.TrollUkorz,
        "Sandfury", "Ukorz Sandscalp");
      TrollLoaPacts.UnlockSandfury(fac.Player);
    }

    internal static void UnlockGurubashi(Faction fac)
    {
      if (_gurubashiDone || fac?.Player == null)
      {
        return;
      }

      _gurubashiDone = true;
      UnlockTribe(fac, UNIT_N00W_ZUL_GURUB, Objects0880.GurubashiBarracks,
        Objects0880.GurubashiBerserker, Objects0880.HakkariBloodPriest, Objects0880.TrollJindo,
        "Gurubashi", "Jin'do the Hexxer");
      TrollLoaPacts.UnlockGurubashi(fac.Player);
    }

    private static void UnlockTribe(Faction fac, int cpType, int barracksType,
      int unitA, int unitB, int demiHero, string tribeName, string championName)
    {
      var p = fac.Player;
      if (p == null)
      {
        return;
      }

      fac.SetObjectLimit(barracksType, 1);
      fac.SetObjectLimit(unitA, 200);
      fac.SetObjectLimit(unitB, 200);
      fac.SetObjectLimit(demiHero, 1);

      var cp = AiApi.SafeCp(cpType);
      if (cp != null && cp.Unit != null)
      {
        var cx = GetUnitX(cp.Unit);
        var cy = GetUnitY(cp.Unit);
        FactionSurvival.FindOpenSpot(cx, cy, out var bx, out var by);
        CreateUnit(p, barracksType, bx, by, 270f);
        CreateUnit(p, demiHero, bx + 128f, by - 96f, 270f);
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 16f,
          "|cffffcc00The " + tribeName + " tribe rallies to the trolls!|r " + championName
          + " and their regional barracks stand ready.");
      }

      AiApi.LogPin("Trolls unlocked tribe: " + tribeName + " (" + championName + ")");
    }
  }
}
