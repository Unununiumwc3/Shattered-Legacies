using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.88.0 / 0.88.2: Conquest of the Four Troll Tribes.
  // Each conquered troll city grants its quest-completed tech (RZbo..RZbr), unlocking 2 exclusive stock-model tribe
  // units (trained at that city's grand preplaced building AND at the buildable Loa Shrine oZa2) plus 1 tribe
  // demi-hero (limit 1, trainable at the grand regional building & Altar of the Loa), and unlocks its Loa Pact(s).
  internal static class TrollTribes
  {
    private static bool _amaniDone;
    private static bool _drakkariDone;
    private static bool _sandfuryDone;
    private static bool _gurubashiDone;

    internal static void LockAll(Faction fac)
    {
      // Legacy regional shacks kept disabled (0.88.2: trained at grand regional buildings + buildable Loa Shrine oZa2)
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
      UnlockTribe(fac, UNIT_N01V_ZUL_AMAN, FourCC("o00Q"), Objects0882.QuestAmani,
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
      UnlockTribe(fac, UNIT_N00H_ZUL_DRAK, FourCC("o00N"), Objects0882.QuestDrakkari,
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
      UnlockTribe(fac, UNIT_N092_ZUL_FARRAK, FourCC("o00K"), Objects0882.QuestSandfury,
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
      UnlockTribe(fac, UNIT_N00W_ZUL_GURUB, FourCC("o018"), Objects0882.QuestGurubashi,
        Objects0880.GurubashiBerserker, Objects0880.HakkariBloodPriest, Objects0880.TrollJindo,
        "Gurubashi", "Jin'do the Hexxer");
      TrollLoaPacts.UnlockGurubashi(fac.Player);
    }

    private static void UnlockTribe(Faction fac, int cpType, int grandBuildingType, int questTechId,
      int unitA, int unitB, int demiHero, string tribeName, string championName)
    {
      var p = fac.Player;
      if (p == null)
      {
        return;
      }

      SetPlayerTechResearched(p, questTechId, 1);
      fac.SetObjectLimit(unitA, 200);
      fac.SetObjectLimit(unitB, 200);
      fac.SetObjectLimit(demiHero, 1);

      var cp = AiApi.SafeCp(cpType);
      if (cp != null && cp.Unit != null)
      {
        var cx = GetUnitX(cp.Unit);
        var cy = GetUnitY(cp.Unit);
        ClaimGrandBuilding(p, grandBuildingType, cx, cy);
        FactionSurvival.FindOpenSpot(cx, cy, out var bx, out var by);
        CreateUnit(p, demiHero, bx, by, 270f);
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 16f,
          "|cffffcc00The " + tribeName + " tribe rallies to the trolls!|r " + championName
          + " and their tribal warriors can now be trained at their temple and at any Loa Shrine.");
      }

      AiApi.LogPin("Trolls unlocked tribe: " + tribeName + " (" + championName + ")");
    }

    // Transfer the preplaced regional monument (Shrine of Ula-Tek, Gundrak, Grand Pyramid, Shrine of Zul'Gurub)
    // to the trolls if it is still neutral when the city quest completes.
    private static void ClaimGrandBuilding(player p, int buildingType, float cx, float cy)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, 1800f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == buildingType && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
            && GetPlayerId(GetOwningPlayer(u)) >= 24)
        {
          AiApi.GiveUnit(u, p);
          SetUnitInvulnerable(u, false);
        }
      }

      DestroyGroup(g);
    }
  }
}
