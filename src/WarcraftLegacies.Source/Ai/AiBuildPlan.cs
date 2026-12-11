using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Shared;

namespace WarcraftLegacies.Source.Ai
{
  internal static class AiBuildPlan
  {
    internal static bool OnMenu(unit worker, int type)
    {
      if (AiBuildData.Menus.ContainsKey(GetUnitTypeId(worker)))
      {
        var menu = AiBuildData.Menus[GetUnitTypeId(worker)];
        for (var i = 0; i < menu.Length; i++)
        {
          if (menu[i] == type)
          {
            return true;
          }
        }
      }
      return false;
    }

    internal static bool OnAnyMenu(List<unit> workers, int type)
    {
      for (var w = 0; w < workers.Count; w++)
      {
        if (OnMenu(workers[w], type))
        {
          return true;
        }
      }
      return false;
    }

    // Count a structure type together with all of its upgraded forms so upgrading farms/towers/halls never loops.
    internal static int FamilyCount(player p, int type)
    {
      var seen = new List<int>();
      seen.Add(type);
      var total = 0;
      for (var i = 0; i < seen.Count; i++)
      {
        var cur = seen[i];
        total += GetPlayerTechCount(p, cur, true);
        if (AiBuildData.Upgrades.ContainsKey(cur))
        {
          var next = AiBuildData.Upgrades[cur];
          for (var k = 0; k < next.Length; k++)
          {
            if (!seen.Contains(next[k]))
            {
              seen.Add(next[k]);
            }
          }
        }
        if (AiUpgrades.BuildingUpgrades.ContainsKey(cur))
        {
          var more = AiUpgrades.BuildingUpgrades[cur];
          for (var k = 0; k < more.Count; k++)
          {
            if (!seen.Contains(more[k]))
            {
              seen.Add(more[k]);
            }
          }
        }
      }
      var loose = GetPlayerTechCount(p, type, false);
      return loose > total ? loose : total;
    }

    // Specific-only=false includes WC3's dependency equivalents and upgraded halls.
    internal static int Missing(player p, int type)
    {
      if (AiBuildData.Required.ContainsKey(type))
      {
        var requirements = AiBuildData.Required[type];
        for (var i = 0; i < requirements.Length; i++)
        {
          var required = requirements[i];
          var count = 1;
          while (i + 1 < requirements.Length && requirements[i + 1] == required)
          {
            i++;
            count++;
          }
          if (GetPlayerTechCount(p, required, false) < count)
          {
            return required;
          }
        }
      }
      return 0;
    }

    // C7: buildable non-shipyard military producers on worker menus, preserving category priority (Barracks first).
    internal static List<int> MilitaryBuildings(player p, List<unit> workers, List<int> military, List<int> hallTypes,
      List<int> altarTypes, List<int> shipyards)
    {
      var types = new List<int>();
      for (var i = 0; i < military.Count; i++)
      {
        var t = military[i];
        if (!types.Contains(t) && !AiProduction.ListHas(shipyards, t) && !AiProduction.IsShipyardType(t)
            && OnAnyMenu(workers, t) && p.GetPlayerData().GetObjectLimit(t) > 0)
        {
          types.Add(t);
        }
      }
      // Safety net: any other non-hall/non-altar/non-shipyard menu building that trains combat units.
      for (var w = 0; w < workers.Count; w++)
      {
        var wt = GetUnitTypeId(workers[w]);
        if (!AiBuildData.Menus.ContainsKey(wt))
        {
          continue;
        }
        var menu = AiBuildData.Menus[wt];
        for (var i = 0; i < menu.Length; i++)
        {
          var t = menu[i];
          if (types.Contains(t) || AiProduction.ListHas(hallTypes, t) || AiProduction.ListHas(altarTypes, t)
              || AiProduction.ListHas(shipyards, t) || AiProduction.IsShipyardType(t)
              || p.GetPlayerData().GetObjectLimit(t) <= 0 || !AiData.Trains.ContainsKey(t))
          {
            continue;
          }
          types.Add(t);
        }
      }
      return types;
    }

    // C7: every other buildable non-shipyard structure (Research, Shop, Tower, Waygate, etc.) built once each.
    internal static List<int> OtherBuildings(player p, List<unit> workers, List<int> military, List<int> hallTypes,
      List<int> farmTypes, List<int> altarTypes, List<int> shipyards, Faction faction)
    {
      var types = new List<int>();
      var research = new List<int>();
      AiProduction.AddCategory(faction, UnitCategory.Research, research);
      for (var i = 0; i < research.Count; i++)
      {
        var t = research[i];
        if (!types.Contains(t) && !AiProduction.ListHas(shipyards, t) && !AiProduction.IsShipyardType(t)
            && !AiProduction.ListHas(military, t) && !AiProduction.ListHas(hallTypes, t)
            && !AiProduction.ListHas(farmTypes, t) && !AiProduction.ListHas(altarTypes, t)
            && OnAnyMenu(workers, t) && p.GetPlayerData().GetObjectLimit(t) > 0)
        {
          types.Add(t);
        }
      }
      for (var w = 0; w < workers.Count; w++)
      {
        var wt = GetUnitTypeId(workers[w]);
        if (!AiBuildData.Menus.ContainsKey(wt))
        {
          continue;
        }
        var menu = AiBuildData.Menus[wt];
        for (var i = 0; i < menu.Length; i++)
        {
          var t = menu[i];
          if (types.Contains(t) || AiProduction.ListHas(military, t) || AiProduction.ListHas(hallTypes, t)
              || AiProduction.ListHas(farmTypes, t) || AiProduction.ListHas(altarTypes, t)
              || AiProduction.ListHas(shipyards, t) || AiProduction.IsShipyardType(t)
              || p.GetPlayerData().GetObjectLimit(t) <= 0)
          {
            continue;
          }
          types.Add(t);
        }
      }
      return types;
    }

    internal static int NextHallTier(player p, unit hall)
    {
      if (!AiBuildData.Upgrades.ContainsKey(GetUnitTypeId(hall)))
      {
        return 0;
      }
      var options = AiBuildData.Upgrades[GetUnitTypeId(hall)];
      for (var i = 0; i < options.Length; i++)
      {
        var type = options[i];
        if (p.GetPlayerData().GetObjectLimit(type) > 0 && Missing(p, type) == 0)
        {
          return type;
        }
      }
      return 0;
    }

    internal static bool UpgradeHall(player p, unit hall)
    {
      var target = NextHallTier(p, hall);
      if (target == 0 || GetUnitCurrentOrder(hall) != 0 || !AiTech.FreeOrder(p, hall, target))
      {
        return false;
      }
      SimpleBot.Log("builder: " + SimpleBot.FacName(p) + " upgrading " + GetUnitName(hall) + " to " + GetObjectName(target));
      return true;
    }

    internal static bool UpgradeForCoverage(player p, AiBuildState s, List<unit> buildings, List<int> halls, int wanted)
    {
      if (s.Upgrading != null && GetUnitTypeId(s.Upgrading) == s.MorphFrom &&
          GetUnitState(s.Upgrading, UNIT_STATE_LIFE) > 0.405f && GetUnitCurrentOrder(s.Upgrading) != 0)
      {
        return true; // wait for the morph before making a second copy
      }
      s.Upgrading = null;
      for (var i = 0; i < buildings.Count; i++)
      {
        var source = buildings[i];
        var from = GetUnitTypeId(source);
        // Only ordinary upgrade paths. Scripted, timed and quest transformations have their own handlers.
        if (halls.Contains(from) || IsUnitType(source, UNIT_TYPE_TOWNHALL)
            || !AiUpgrades.BuildingUpgrades.ContainsKey(from))
        {
          continue;
        }
        var options = AiUpgrades.BuildingUpgrades[from];
        for (var k = 0; k < options.Count; k++)
        {
          var target = options[k];
          if (p.GetPlayerData().GetObjectLimit(target) < wanted || GetPlayerTechCount(p, target, true) >= wanted
              || (wanted == 2 && !AiBuildData.Products.ContainsKey(target)) || Missing(p, target) != 0)
          {
            continue;
          }
          if (GetUnitCurrentOrder(source) != 0)
          {
            // Give one eligible building time to finish training so its upgrade can take the queue.
            if (s.DrainForUpgrade == source || s.DrainForUpgrade == null || SimpleBot.Clock >= s.DrainUntil)
            {
              s.DrainForUpgrade = source;
              s.DrainUntil = SimpleBot.Clock + 45f;
            }
            continue;
          }
          if (AiTech.FreeOrder(p, source, target))
          {
            s.DrainForUpgrade = null;
            s.Upgrading = source;
            s.MorphFrom = from;
            SimpleBot.Log("builder: " + s.Faction + " upgrading " + GetUnitName(source) + " to " + GetObjectName(target));
            return true;
          }
        }
      }
      return false;
    }
  }
}
