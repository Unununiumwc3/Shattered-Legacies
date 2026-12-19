using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise
{
  // 0.84.0 / 0.88.0: Orcish Horde -> BILGEWATER CARTEL.
  // - Trigger: Orgrimmar (o01B) lost, or 60 s with 0 halls & 0 CPs if Orcs never built Orgrimmar.
  // - Start: full Kezan island base immediately (Trading Center, Oil Supply, docks, Oil Refinery, Altar, Gazlowe,
  //   builders) -- NO mainland refinery. Ratchet becomes a later quest ("Return to Ratchet") granting a Kalimdor
  //   trading post where Oil Tankers can also sell oil directly for gold.
  // - Conquest: starts on whoever broke the Orcish Horde (never an ally on the Horde's old team), and stays tied
  //   to the Kezan CP (n04Z) thereafter (must land on Kezan to take them over).
  // - Roster swap (N66): Gazlowe (good master) <-> Trade Prince Gallywix (evil master), name + model skin swap.
  internal static class BilgewaterFallback
  {
    internal const float RatchetPostX = -10048f; // verified walkable Kalimdor coast beside Ratchet
    internal const float RatchetPostY = -4288f;

    private const string GallywixText =
      "|cffff5555Gazlowe is bought out.|r Trade Prince Gallywix now runs the Cartel -- and the new masters pay well.";
    private const string GazloweText =
      "|cffffcc00Gallywix's ledger burns.|r Gazlowe takes the Cartel back.";

    private static List<unit> _kezanUnits = new();
    private static bool _kezanUnlocked;
    private static bool _ratchetOpened;
    private static bool _prepared;

    internal static void Prepare()
    {
      if (_prepared)
      {
        return;
      }

      _prepared = true;
      _kezanUnits = StartArea.Prepare(Regions.KezanUnlock, RescuePreparationMode.HideNonStructures);
      LastConqueror.Watch(UNIT_O01B_ORGRIMMAR_WARSONG, "Orcish Horde");
      KezanEnterpriseGoal.Setup();
      KezanEnterpriseSlaveCamps.Setup();
      OrcishHordeRatchet.Setup();
    }

    internal static void Run(player p, TurningPointDef def)
    {
      OrcishHordeRatchet.StopTrade();
      var oldTeam = p.GetPlayerData().Team;
      var keep = new List<unit>();
      var hourglass = Hourglass.Get(GetPlayerId(p));
      if (hourglass != null)
      {
        keep.Add(hourglass);
      }

      // Master is whoever broke Orgrimmar or the last Orcish hall/CP (never an ally on the old team).
      var conqueror = LastConqueror.ResolveMaster(p, "Orcish Horde", oldTeam, UNIT_N04Z_KEZAN);

      var cartel = new KezanEnterpriseFaction();
      SwapFaction.Run(p, cartel);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);

      // Start immediately on Kezan with full island base (Trading Center, Oil Supply, docks, Altar, Oil Refinery)
      StartCps.Force(p, UNIT_N04Z_KEZAN);
      UnlockKezanBase(p);
      Spawn.Buildings(p, KezanEnterpriseConfig.StartX, KezanEnterpriseConfig.StartY, KezanEnterpriseConfig.StartBuildings);
      Spawn.Units(p, KezanEnterpriseConfig.UnitsX, KezanEnterpriseConfig.UnitsY, KezanEnterpriseConfig.StartUnits);

      var evilNow = conqueror != null && Alignment.IsEvil(conqueror);
      var leader = CreateUnit(p, KezanEnterpriseObjects.Gazlowe,
        KezanEnterpriseConfig.UnitsX + 128f, KezanEnterpriseConfig.UnitsY - 96f, 270f);
      if (evilNow)
      {
        BlzSetHeroProperName(leader, "Trade Prince Gallywix");
        var u = leader;
        TimelineSystem.Later(() => RosterSwap.ApplySkinNow(u, KezanEnterpriseObjects.Gallywix));
      }

      // Join conqueror's team now; afterwards tied to Kezan CP (n04Z)
      Conquest.Register(p, UNIT_N04Z_KEZAN, conqueror);
      RosterSwap.RegisterNameSwap(p, KezanEnterpriseObjects.Gazlowe, "Gazlowe", "Trade Prince Gallywix");
      RosterSwap.RegisterSkinSwap(p, KezanEnterpriseObjects.Gazlowe, KezanEnterpriseObjects.Gazlowe, KezanEnterpriseObjects.Gallywix);
      Conquest.OnAlignmentChanged(p, (_, vassal, evil) =>
      {
        RosterSwap.ApplyAlignment(vassal, evil);
        RosterSwap.Announce(evil ? GallywixText : GazloweText);
      }, fireIfEvilNow: false);

      KezanEnterpriseOil.Start(p);
      KezanEnterpriseBombers.Start(p);
      KezanEnterpriseTrade.Start(p);
      KezanEnterpriseBribe.Start(p);
      KezanEnterpriseBot.Start(p);
      KezanEnterpriseSlaveCamps.Start(p);

      p.RepositionCamera(new Point(KezanEnterpriseConfig.StartX, KezanEnterpriseConfig.StartY));
      AiApi.LogPin("Orcish Horde fallback -> Bilgewater Cartel on Kezan"
        + (conqueror != null ? ", conqueror P" + I2S(GetPlayerId(conqueror)) : ", no conqueror"));
    }

    internal static void UnlockKezanBase(player p)
    {
      if (_kezanUnlocked || p == null)
      {
        return;
      }

      _kezanUnlocked = true;
      var fac = p.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      StartArea.Take(p, _kezanUnits, fac, KezanEnterpriseObjects.MainEquivalents);
      Indestructible(p);
      AiApi.LogPin("Bilgewater Cartel took control of Kezan base");
    }

    internal static void OpenRatchetTradingPost(player p)
    {
      if (_ratchetOpened || p == null)
      {
        return;
      }

      _ratchetOpened = true;
      var post = CreateUnit(p, Objects0880.RatchetTradingPost, RatchetPostX, RatchetPostY, 270f);
      KezanEnterpriseTrade.RatchetPost = post;
      DisplayTimedTextToPlayer(p, 0, 0, 18f,
        "|cffffcc00Ratchet Trading Post opened!|r Your Oil Tankers can now sell oil directly at Ratchet for gold.");
      AiApi.LogPin("Bilgewater Cartel opened Ratchet Trading Post at (-10048, -4288)");
    }

    private static void Indestructible(player p)
    {
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var t = GetUnitTypeId(u);
        if (t == KezanEnterpriseObjects.TradingCenter || t == KezanEnterpriseObjects.OilSupply)
        {
          SetUnitInvulnerable(u, true);
        }
      }

      DestroyGroup(g);
    }
  }
}
