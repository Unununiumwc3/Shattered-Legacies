using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise
{
  // 0.84.0 (N58): Orcish Horde -> BILGEWATER CARTEL (Kezan Enterprise renamed).
  // - Trigger: Orgrimmar (o01B) lost.
  // - Start: Ratchet outpost (default; Kezan itself is won via QuestClaimKezan).
  // - Conquest: conquered vassal serving Orgrimmar's conqueror, then whoever holds Kezan (n04Z). If the Orcs still
  //   held Kezan when Orgrimmar fell, Kezan transfers to Orgrimmar's conqueror (no accidental liberation).
  // - Roster swap (N66): Gazlowe (good master) <-> Trade Prince Gallywix (evil master), name + model skin swap.
  internal static class BilgewaterFallback
  {
    internal const float RatchetStartX = -10400f;
    internal const float RatchetStartY = -3616f;

    private const string GallywixText =
      "|cffff5555Gazlowe is bought out.|r Trade Prince Gallywix now runs the Cartel -- and the new masters pay well.";
    private const string GazloweText =
      "|cffffcc00Gallywix's ledger burns.|r Gazlowe takes the Cartel back.";

    private static List<unit> _kezanUnits = new();
    private static bool _kezanUnlocked;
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
      var keep = new List<unit>();
      var hourglass = Hourglass.Get(GetPlayerId(p));
      if (hourglass != null)
      {
        keep.Add(hourglass);
      }

      var conqueror = LastConqueror.Of("Orcish Horde");
      if (conqueror == p)
      {
        conqueror = null;
      }

      // If Orcs still held Kezan when falling, transfer Kezan to Orgrimmar's conqueror (no accidental liberation).
      var kezanCp = AiApi.SafeCp(UNIT_N04Z_KEZAN);
      if (kezanCp != null && kezanCp.Unit != null && GetOwningPlayer(kezanCp.Unit) == p && conqueror != null)
      {
        SetUnitOwner(kezanCp.Unit, conqueror, true);
      }

      var cartel = new KezanEnterpriseFaction();
      SwapFaction.Run(p, cartel);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);

      // Start at the Ratchet outpost
      StartCps.Force(p, UNIT_N0A6_RATCHET);
      var hall = CreateUnit(p, KezanEnterpriseObjects.GreatHall, RatchetStartX, RatchetStartY, 270f);
      Spawn.Buildings(p, RatchetStartX, RatchetStartY - 300f, KezanEnterpriseConfig.StartBuildings);
      Spawn.Units(p, RatchetStartX + 160f, RatchetStartY - 220f, KezanEnterpriseConfig.StartUnits);

      var evilNow = conqueror != null && Alignment.IsEvil(conqueror);
      var leader = CreateUnit(p, KezanEnterpriseObjects.Gazlowe, RatchetStartX + 200f, RatchetStartY - 120f, 270f);
      if (evilNow)
      {
        BlzSetHeroProperName(leader, "Trade Prince Gallywix");
        var u = leader;
        TimelineSystem.Later(() => RosterSwap.ApplySkinNow(u, KezanEnterpriseObjects.Gallywix));
      }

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

      var cam = hall != null ? new Point(GetUnitX(hall), GetUnitY(hall)) : new Point(RatchetStartX, RatchetStartY);
      p.RepositionCamera(cam);
      AiApi.LogPin("Orcish Horde fallback -> Bilgewater Cartel at Ratchet"
        + (conqueror != null ? ", conqueror P" + I2S(GetPlayerId(conqueror)) : ", no conqueror"));
    }

    internal static void UnlockKezanBase(player p)
    {
      if (_kezanUnlocked)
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
      AiApi.LogPin("Bilgewater Cartel reclaimed Kezan base");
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
