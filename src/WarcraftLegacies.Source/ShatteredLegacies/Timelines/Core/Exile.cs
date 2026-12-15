using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Legends;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  internal sealed class ExiledHero
  {
    internal player Owner;
    internal string Key;
    internal int UnitTypeId;
    internal int Xp;
    internal List<int> ItemTypes = new();
    internal LegendaryHero Legend;
    internal bool Active;
  }

  // 0.84.0 (N66, DESIGN "Timelines" 16): stores a good leader in exile (unit type, XP, items) when a faction turns dark
  // and restores them revived when a good team conquers the faction. Supports multi-phase heroes (e.g. Sylvanas).
  internal static class Exile
  {
    private static readonly List<ExiledHero> Stored = new();

    internal static bool IsExiled(player p, string key) => Find(p, key) != null;

    internal static ExiledHero Find(player p, string key)
    {
      for (var i = 0; i < Stored.Count; i++)
      {
        var e = Stored[i];
        if (e.Active && e.Owner == p && e.Key == key)
        {
          return e;
        }
      }

      return null;
    }

    internal static void Store(player p, string key, int heroType, LegendaryHero legend = null)
    {
      if (Find(p, key) != null)
      {
        return;
      }

      var entry = new ExiledHero
      {
        Owner = p,
        Key = key,
        UnitTypeId = heroType,
        Legend = legend,
        Active = true
      };

      unit u = legend?.Unit;
      if (u == null || GetUnitTypeId(u) == 0 || GetOwningPlayer(u) != p)
      {
        u = FindUnitOfType(p, heroType);
      }

      if (u != null && GetUnitTypeId(u) != 0)
      {
        entry.UnitTypeId = GetUnitTypeId(u);
        entry.Xp = GetHeroXP(u);
        for (var s = 0; s < 6; s++)
        {
          var it = UnitItemInSlot(u, s);
          if (it != null)
          {
            entry.ItemTypes.Add(GetItemTypeId(it));
            UnitRemoveItemFromSlot(u, s);
            RemoveItem(it);
          }
        }

        RemoveUnit(u);
      }

      var fac = p.GetPlayerData().Faction;
      if (fac != null)
      {
        fac.SetObjectLimit(entry.UnitTypeId, 0);
      }

      Stored.Add(entry);
    }

    internal static unit Restore(player p, string key, float x, float y)
    {
      var entry = Find(p, key);
      if (entry == null)
      {
        return null;
      }

      entry.Active = false;
      var fac = p.GetPlayerData().Faction;
      if (fac != null)
      {
        fac.SetObjectLimit(entry.UnitTypeId, 1);
      }

      unit revived;
      if (entry.Legend != null)
      {
        entry.Legend.UnitType = entry.UnitTypeId;
        entry.Legend.ForceCreate(p, new Point(x, y), 270f);
        revived = entry.Legend.Unit;
      }
      else
      {
        revived = CreateUnit(p, entry.UnitTypeId, x, y, 270f);
      }

      if (revived != null)
      {
        if (entry.Xp > GetHeroXP(revived))
        {
          SetHeroXP(revived, entry.Xp, false);
        }

        for (var i = 0; i < entry.ItemTypes.Count; i++)
        {
          UnitAddItemById(revived, entry.ItemTypes[i]);
        }
      }

      return revived;
    }

    private static unit FindUnitOfType(player p, int typeId)
    {
      unit found = null;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == typeId)
        {
          found = u;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }
  }
}
