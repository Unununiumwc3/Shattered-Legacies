using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Testing
{
  // 0.89.1: "-testkit 30 keep" -- the items somebody picked in the 3.0 test shops, as a list with ids. Every item a test
  // hero buys (or picks up from "-testkit 30 items N") goes on the list by itself, also when he drops it again because
  // his bag is full. The list goes to the screen and into kept_items.txt in the log folder.
  internal static class KeepList
  {
    private const string FileName = "kept_items.txt";
    private const int LinesOnScreen = 12;
    private static List<int> _ids = new();
    private static List<string> _lines = new();
    private static trigger _trig;
    private static player _for;

    // from now on everything `p` buys or picks up is noted (the shop command switches it on)
    internal static void Watch(player p)
    {
      _for = p;
      if (_trig != null)
      {
        return;
      }

      _trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_trig, Player(i), EVENT_PLAYER_UNIT_PICKUP_ITEM, null);
      }

      TriggerRegisterPlayerUnitEvent(_trig, Player(PLAYER_NEUTRAL_PASSIVE), EVENT_PLAYER_UNIT_SELL_ITEM, null);
      TriggerAddAction(_trig, () => AiApi.Safe("testkit keep", OnItem));
    }

    private static void OnItem()
    {
      var sold = GetTriggerEventId() == EVENT_PLAYER_UNIT_SELL_ITEM;
      var it = sold ? GetSoldItem() : GetManipulatedItem();
      var by = sold ? GetBuyingUnit() : GetTriggerUnit();
      if (it != null && by != null && GetOwningPlayer(by) == _for)
      {
        Note(it);
      }
    }

    private static void Note(item it)
    {
      var id = GetItemTypeId(it);
      if (id == 0 || HeroBag.IsBackpackItem(it) || _ids.Contains(id) || ShopOf(id) < 0)
      {
        return;
      }

      _ids.Add(id);
      _lines.Add(MacroTools.Utils.FourCc.GetString(id) + " | " + GetItemName(it) + " | equipment type "
                 + I2S(HeroBag.EquipmentType(it)) + " | level " + I2S(GetItemLevel(it)) + " | shop " + Patch3Catalog.ShopNames[ShopOf(id)]);
      DisplayTimedTextToPlayer(_for, 0, 0, 6, "|cff40ff40kept|r " + GetItemName(it) + " (" + I2S(_ids.Count) + ")");
    }

    private static int ShopOf(int id)
    {
      for (var i = 0; i < Patch3Catalog.Shops.Length; i++)
      {
        for (var k = 0; k < Patch3Catalog.Shops[i].Length; k++)
        {
          if (Patch3Catalog.Shops[i][k] == id)
          {
            return i;
          }
        }
      }

      return -1;
    }

    // what = "" (write the list), "clear", or the id of an item that is taken off again
    internal static void Run(player p, string what)
    {
      if (what == "clear")
      {
        _ids.Clear();
        _lines.Clear();
      }
      else if (what.Length == 4 && _ids.Contains(FourCC(what)))
      {
        var at = _ids.IndexOf(FourCC(what));
        _ids.RemoveAt(at);
        _lines.RemoveAt(at);
      }
      else if (what.Length > 0)
      {
        Say(p, "|cffff6600-testkit 30 keep:|r '" + what + "' is not on the list. Use keep, keep <id> (takes it off) or keep clear.");
        return;
      }

      var from = _lines.Count > LinesOnScreen ? _lines.Count - LinesOnScreen : 0;
      for (var i = from; i < _lines.Count; i++)
      {
        Say(p, _lines[i]);
      }

      var file = new List<string> { "Items kept from -testkit 30 shop (" + I2S(_lines.Count) + ")" };
      file.AddRange(_lines);
      Say(p, "|cffffcc00-testkit 30 keep:|r " + I2S(_lines.Count) + " items -> Documents\\Warcraft III\\CustomMapData\\"
             + AiApi.WriteLogFile(p, file, FileName));
    }

    private static void Say(player p, string text) => DisplayTimedTextToPlayer(p, 0, 0, 30, text);
  }
}
