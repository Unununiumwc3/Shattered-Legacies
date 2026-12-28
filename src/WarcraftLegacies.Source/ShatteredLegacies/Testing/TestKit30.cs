using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Testing
{
  // 0.88.3: "-testkit 30 <what>" -- everything patch 3.0 added, to look at and to pick from (map built with
  // "--variant patch3"; data: tools/shattered-legacies/content/patch3_catalog.py). Each object carries its id in its
  // name, so a screenshot is enough to say which one.
  internal static class TestKit30
  {
    private const int HeroLevel = 20;
    private const int ItemsPerPage = 40;
    private static List<unit> _units = new();
    private static List<item> _items = new();
    private static int _missing;

    internal static void Run(player p, string what, float x, float y)
    {
      _missing = 0;
      if (what == "heroes")
      {
        Row(p, Patch3Catalog.Heroes, x, y, 7);
      }
      else if (what == "themes")
      {
        Row(p, Patch3Catalog.Themes, x, y, 6);
        Foes(x, y - 700f);
      }
      else if (what == "levi")
      {
        Row(p, new[] { FourCC("NZl1"), FourCC("Npal") }, x, y, 2);
        Foes(x, y - 700f);
      }
      else if (what == "garek")
      {
        Row(p, new[] { FourCC("UZgk"), FourCC("Ugrk") }, x, y, 2);
        Foes(x, y - 700f);
      }
      else if (what == "units")
      {
        Row(p, Patch3Catalog.Units, x, y, 8);
      }
      else if (what == "spells")
      {
        UnitSpells(p, x, y);
        Foes(x, y - 700f);
      }
      else if (what == "explorers")
      {
        Row(p, Patch3Catalog.Explorers, x, y, 4);
        GiveBackpack();
        // one item of every kind to put on
        for (var i = 0; i < Patch3Catalog.Shops.Length; i++)
        {
          Drop(Patch3Catalog.Shops[i][0], x - 500f + 100f * (i % 11), y - 250f - 100f * (i / 11));
        }
      }
      else if (what == "shop")
      {
        Shops(p, x, y);
        KeepList.Watch(p);
        Say(p, "Buy what you like: every item goes on a list. |cffffcc00-testkit 30 keep|r shows it and writes it to a file.");
      }
      else if (what == "keep" || (what.Length > 5 && what.Substring(0, 5) == "keep "))
      {
        KeepList.Run(p, what.Length > 5 ? what.Substring(5) : "");
        return;
      }
      else if (what.Length > 6 && what.Substring(0, 6) == "items ")
      {
        KeepList.Watch(p);
        Items(S2I(what.Substring(6)), x, y);
      }
      else if (what == "foes")
      {
        Foes(x, y);
      }
      else if (what == "clear")
      {
        Clear();
      }
      else
      {
        Help(p);
        return;
      }

      Say(p, "-testkit 30 " + what + (_missing > 0 ? ": " + I2S(_missing) + " objects do not exist here -- see -testkit 30" : ": done"));
    }

    private static void Say(player p, string text)
    {
      DisplayTimedTextToPlayer(p, 0, 0, 30, text);
    }

    // Which map is this? The shop has an old base: it exists in every --variant patch3 map, the 3.0 hero only if the
    // game accepted the 3.0 game data.
    private static void Help(player p)
    {
      var shop = Exists(FourCC("nZt9"));
      var data = Exists(FourCC("Ugrk"));
      Say(p, data && shop ? "|cff40ff403.0 map, 3.0 game data is active.|r"
        : shop ? "|cffff40403.0 map, but the game did NOT load the 3.0 data (header problem) -- please report this line.|r"
        : "|cffffcc00This is the normal map. The 3.0 one is the file ending in -patch3.w3x.|r");
      Say(p, "-testkit 30 heroes / units / themes / levi / garek / spells / explorers / shop / keep / items 1.."
             + I2S((ItemCount() + ItemsPerPage - 1) / ItemsPerPage) + " / foes / clear");
    }

    private static bool Exists(int type)
    {
      var u = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), type, 0f, 0f, 0f);
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return false;
      }

      RemoveUnit(u);
      return true;
    }

    private static void Row(player p, int[] types, float x, float y, int perRow)
    {
      for (var i = 0; i < types.Length; i++)
      {
        Spawn(p, types[i], x + 190f * (i % perRow - (perRow - 1) * 0.5f), y - 220f * (i / perRow));
      }
    }

    private static unit Spawn(player p, int type, float x, float y)
    {
      var u = CreateUnit(p, type, x, y, 270f);
      if (u == null || GetUnitTypeId(u) == 0)
      {
        _missing++;
        return null;
      }

      _units.Add(u);
      var tag = " [" + MacroTools.Utils.FourCc.GetString(type) + "]";
      if (IsUnitType(u, UNIT_TYPE_HERO))
      {
        SetHeroLevel(u, HeroLevel, false);
        BlzSetHeroProperName(u, GetHeroProperName(u) + tag);
      }
      else
      {
        BlzSetUnitName(u, GetUnitName(u) + tag);
      }

      SetUnitState(u, UNIT_STATE_MANA, GetUnitState(u, UNIT_STATE_MAX_MANA));
      return u;
    }

    // the campaign's unit spells, six to a carrier
    private static void UnitSpells(player p, float x, float y)
    {
      unit carrier = null;
      for (var i = 0; i < Patch3Catalog.UnitSpells.Length; i++)
      {
        if (i % 6 == 0)
        {
          carrier = Spawn(p, FourCC("hfoo"), x - 200f + 200f * (i / 6), y);
          BlzSetUnitName(carrier, "Spells " + I2S(i / 6 + 1));
          BlzSetUnitMaxMana(carrier, 2000);
          BlzSetUnitMaxHP(carrier, 2000);
          SetUnitState(carrier, UNIT_STATE_LIFE, 2000f);
          SetUnitState(carrier, UNIT_STATE_MANA, 2000f);
        }

        if (!UnitAddAbility(carrier, Patch3Catalog.UnitSpells[i]))
        {
          _missing++;
        }
      }
    }

    private static void Shops(player p, float x, float y)
    {
      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, 500000);
      SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, 500000);
      for (var i = 0; i < Patch3Catalog.Shops.Length; i++)
      {
        var shop = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), FourCC("nZt9"), x + 230f * (i % 8 - 3.5f), y - 230f * (i / 8), 270f);
        if (shop == null || GetUnitTypeId(shop) == 0)
        {
          _missing++;
          continue;
        }

        _units.Add(shop);
        BlzSetUnitName(shop, Patch3Catalog.ShopNames[i]);
        SetItemTypeSlots(shop, 11);
        var goods = Patch3Catalog.Shops[i];
        for (var k = 0; k < goods.Length; k++)
        {
          AddItemToStock(shop, goods[k], 5, 5);
        }
      }

      Row(p, new[] { FourCC("UZgk"), Patch3Catalog.Explorers[0], Patch3Catalog.Explorers[1] }, x, y + 250f, 3); // customers
    }

    // the campaign's way: the last explorer (HZt4) has the normal inventory, the backpack item in it brings bag and equipment
    private static void GiveBackpack()
    {
      for (var i = 0; i < _units.Count; i++)
      {
        if (GetUnitTypeId(_units[i]) == FourCC("HZt4") && !HeroBag.Give(_units[i]))
        {
          _missing++;
        }
      }
    }

    private static int ItemCount()
    {
      var n = 0;
      for (var i = 0; i < Patch3Catalog.Shops.Length; i++)
      {
        n += Patch3Catalog.Shops[i].Length;
      }

      return n;
    }

    // the same items on the ground, 40 at a time (if a shop does not show one)
    private static void Items(int page, float x, float y)
    {
      var n = 0;
      for (var i = 0; i < Patch3Catalog.Shops.Length; i++)
      {
        for (var k = 0; k < Patch3Catalog.Shops[i].Length; k++)
        {
          var at = n - (page - 1) * ItemsPerPage;
          n++;
          if (at >= 0 && at < ItemsPerPage)
          {
            Drop(Patch3Catalog.Shops[i][k], x - 450f + 100f * (at % 10), y - 100f * (at / 10));
          }
        }
      }
    }

    private static void Drop(int type, float x, float y)
    {
      var it = CreateItem(type, x, y);
      if (it == null || GetItemTypeId(it) == 0)
      {
        _missing++;
        return;
      }

      _items.Add(it);
    }

    private static void Foes(float x, float y)
    {
      for (var i = 0; i < 8; i++)
      {
        var foe = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC(i < 6 ? "hfoo" : "nogm"), x - 280f + 80f * i, y, 90f);
        if (foe != null)
        {
          _units.Add(foe);
        }
      }
    }

    private static void Clear()
    {
      for (var i = 0; i < _units.Count; i++)
      {
        if (GetUnitTypeId(_units[i]) != 0)
        {
          RemoveUnit(_units[i]);
        }
      }

      for (var i = 0; i < _items.Count; i++)
      {
        if (GetItemTypeId(_items[i]) != 0)
        {
          RemoveItem(_items[i]);
        }
      }

      _units.Clear();
      _items.Clear();
    }
  }
}
