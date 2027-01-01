using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: All 13 League workshops & inns.
  // Visiting sets Brann's revival hearth. Goods, "Dig" and "Odd Job" are buttons of the building (0.89.2, was a window); the
  // smith has a stall of his own beside it (Equipment/Smith.cs).
  // Closes automatically when the town belongs to a hostile/evil faction or a hostile army stands within 900.
  internal static class Workshops
  {
    internal sealed class WorkshopEntry
    {
      internal string Name;
      internal float X;
      internal float Y;
      internal int CpId;
      internal string LineKey;
      internal unit Unit;
      internal unit Smith;
      internal bool Closed;
      internal bool Visited;
    }

    private static List<WorkshopEntry> _entries = new();
    private static trigger _buyTrig;
    private static AiRepeat _tickTask;
    private static int _area52Window = -1;
    private static int _area52StockItem;
    private static string[] _area52Pool = { "evtl", "dust", "prvt", "spsh", "pomn", "clsd", "amrc" };

    internal static void Setup()
    {
      if (!AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      // Original 4 (Stop 1) + Stormwind (0.89.5: 14th Workshop selling Cloak of Shadows directly for Favor)
      Add("Ironforge", 11232f, -4736f, UNIT_N015_IRONFORGE, "ws.ironforge");
      Add("Stormwind", 9856f, -10496f, UNIT_N010_STORMWIND_CITY, "ws.ironforge");
      Add("Dalaran", 8960f, 5312f, UNIT_N01B_DALARAN, "ws.dalaran");
      Add("Booty Bay", 10432f, -22272f, UNIT_N00L_BOOTY_BAY, "ws.bootybay");
      Add("Gadgetzan", -8640f, -13376f, UNIT_N05C_GADGETZAN, "ws.gadgetzan");
      // Remaining 9 (Stop 2 / B 10.5, all verified walkable in PathingMap.json)
      Add("Thorium Point", 14336f, -8320f, UNIT_N02X_SEARING_GORGE, "ws.thorium");
      Add("Aerie Peak", 14272f, 3872f, UNIT_N01A_HINTERLANDS, "ws.aerie");
      Add("Silvermoon", 20576f, 18720f, UNIT_N01O_SILVERMOON, "ws.silvermoon");
      Add("Thunder Bluff", -15424f, -3616f, UNIT_N03M_THUNDERBLUFF, "ws.thunderbluff");
      Add("Theramore", -6784f, -9376f, DungeonObjects.TheramoreIsle, "ws.theramore");
      Add("Everlook", -9600f, 7488f, UNIT_N01X_WINTERSPRING, "ws.everlook");
      Add("Boralus", 5088f, -7584f, UNIT_N01W_BORALUS, "ws.boralus");
      Add("Howling Fjord", 6528f, 14848f, UNIT_N02J_HOWLING_FJORDS, "ws.fjord");
      Add("Area 52", 1152f, -22208f, UNIT_N07Q_AREA_52, "ws.area52");

      CommandButtons.OnClick(AdventurerConfig.DigButtonId, 0, c => Clicked(c.Building, c.Index));
      CommandButtons.OnClick(AdventurerConfig.OddJobButtonId, 1, c => Clicked(c.Building, c.Index));
      CommandButtons.OnClick(AdventurerConfig.WorkshopForgeButtonId, 2, c => Clicked(c.Building, c.Index));
      CommandButtons.OnSelected(c => Selected(c.Building));
      Smith.Setup();

      _buyTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_buyTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_PICKUP_ITEM, null);
      TriggerRegisterPlayerUnitEvent(_buyTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SELL_ITEM, null);
      TriggerAddAction(_buyTrig, () => AiApi.Safe("brann workshop buy", OnItemAcquired));

      _tickTask = AiApi.Every("brann workshops", 1f, Tick);
    }

    internal static bool IsWorkshopClosed(string name)
    {
      for (var i = 0; i < _entries.Count; i++)
      {
        if (_entries[i].Name == name)
        {
          return _entries[i].Closed;
        }
      }

      return false;
    }

    internal static bool IsAtOpenWorkshop(float x, float y)
    {
      for (var i = 0; i < _entries.Count; i++)
      {
        if (!_entries[i].Closed && AdventurerUtil.DistSq(x, y, _entries[i].X, _entries[i].Y) <= 400f * 400f)
        {
          return true;
        }
      }

      return false;
    }

    // 0.89.1: where he wakes up -- the last workshop he visited; if enemies hold it now, the open one nearest to it
    internal static void FindHearth(ref float x, ref float y, ref string name)
    {
      if (_entries.Count == 0 || !IsWorkshopClosed(name))
      {
        return;
      }

      WorkshopEntry best = null;
      var bestDist = 1e14f;
      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        var d = AdventurerUtil.DistSq(x, y, e.X, e.Y);
        if (!e.Closed && d < bestDist)
        {
          bestDist = d;
          best = e;
        }
      }

      if (best != null)
      {
        x = best.X;
        y = best.Y;
        name = best.Name;
      }
    }

    private static bool HasSmith(string name)
    {
      // User Decision #5: 8 Smiths (Ironforge + the 7 Field/Relic master towns)
      return name == "Ironforge" || name == "Dalaran" || name == "Thunder Bluff" || name == "Gadgetzan"
             || name == "Aerie Peak" || name == "Silvermoon" || name == "Thorium Point" || name == "Boralus";
    }

    private static void StockTownGoods(unit shop, string name)
    {
      // 0.89.5: Patch 3.0 Workshops stock regional Gold-only basic components + 1 Direct Favor Active 3.0 Item (RecipeEngine).
      // Ironforge also stocks starter consumables (phea, pman, bspd).
      if (Rules.HeroBag.IsPatch3)
      {
        RecipeEngine.StockWorkshop(shop, name);
        return;
      }

      if (name == "Ironforge")
      {
        AddItemToStock(shop, FourCC("phea"), 1, 1);
        AddItemToStock(shop, FourCC("pman"), 1, 1);
        AddItemToStock(shop, FourCC("bspd"), 1, 1);
      }
      else if (name == "Dalaran") AddItemToStock(shop, FourCC("rwiz"), 1, 1);
      else if (name == "Thunder Bluff") { AddItemToStock(shop, FourCC("ciri"), 1, 1); AddItemToStock(shop, FourCC("prvt"), 1, 1); }
      else if (name == "Gadgetzan") { AddItemToStock(shop, FourCC("brac"), 1, 1); AddItemToStock(shop, FourCC("clsd"), 1, 1); }
      else if (name == "Silvermoon") AddItemToStock(shop, FourCC("rde3"), 1, 1);
      else if (name == "Thorium Point") AddItemToStock(shop, FourCC("I01P"), 1, 1);
      else if (name == "Booty Bay") { AddItemToStock(shop, FourCC("evtl"), 1, 1); AddItemToStock(shop, FourCC("dust"), 1, 1); }
      else if (name == "Theramore") { AddItemToStock(shop, FourCC("spsh"), 1, 1); AddItemToStock(shop, FourCC("pomn"), 1, 1); }
      else if (name == "Everlook") AddItemToStock(shop, FourCC("amrc"), 1, 1);
      else if (name == "Boralus") AddItemToStock(shop, FourCC("rat6"), 1, 1);
    }

    private static void Add(string name, float x, float y, int cpId, string lineKey)
    {
      var u = CreateUnit(AdventurerState.Owner, AdventurerConfig.WorkshopUnitId, x, y, 270f);
      BlzSetUnitName(u, "League Workshop (" + name + ")");
      SetUnitInvulnerable(u, true);
      SetItemTypeSlots(u, 11);
      StockTownGoods(u, name);
      CommandButtons.Show(u, AdventurerConfig.WorkshopForgeButtonId, true);

      unit smith = null;
      if (HasSmith(name))
      {
        var sx = x;
        var sy = y - 200f;
        AdventurerUtil.FindWalkable(ref sx, ref sy);
        smith = CreateUnit(AdventurerState.Owner, AdventurerConfig.SmithUnitId, sx, sy, 270f);
        BlzSetUnitName(smith, "League Smith (" + name + ")");
        SetUnitInvulnerable(smith, true);
        RecipeEngine.StockSmith(smith, name);
      }

      _entries.Add(new WorkshopEntry
      {
        Name = name,
        X = x,
        Y = y,
        CpId = cpId,
        LineKey = lineKey,
        Unit = u,
        Smith = smith
      });
    }

    internal static int SmithCount()
    {
      var n = 0;
      for (var i = 0; i < _entries.Count; i++)
      {
        if (_entries[i].Smith != null) n++;
      }

      return n;
    }

    // Section 9: 3 nearest open workshops for Brann to pick while reviving
    internal static List<WorkshopEntry> NearestOpenList(float hx, float hy, int max)
    {
      var list = new List<WorkshopEntry>();
      for (var i = 0; i < _entries.Count; i++)
      {
        if (!_entries[i].Closed) list.Add(_entries[i]);
      }

      list.Sort((a, b) =>
      {
        var da = AdventurerUtil.DistSq(hx, hy, a.X, a.Y);
        var db = AdventurerUtil.DistSq(hx, hy, b.X, b.Y);
        return da < db ? -1 : (da > db ? 1 : 0);
      });
      while (list.Count > max) list.RemoveAt(list.Count - 1);
      return list;
    }

    internal static void SelectReviveHearth(WorkshopEntry e)
    {
      if (e == null || e.Closed) return;
      AdventurerState.LastWorkshopName = e.Name;
      AdventurerState.LastWorkshopX = e.X;
      AdventurerState.LastWorkshopY = e.Y;
      Tell.NoteBrann("Revive destination set to " + e.Name + ".");
    }

    // the workshop whose smith this is; "" = no smith or closed
    internal static string NameOfSmith(unit smith)
    {
      for (var i = 0; i < _entries.Count; i++)
      {
        if (_entries[i].Smith == smith && !_entries[i].Closed)
        {
          return _entries[i].Name;
        }
      }

      return "";
    }

    internal static void PingNearest()
    {
      var hero = AdventurerState.Hero;
      WorkshopEntry best = null;
      var bestDist = 1e14f;
      for (var i = 0; i < _entries.Count && AdventurerUtil.IsAlive(hero); i++)
      {
        var e = _entries[i];
        var d = AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), e.X, e.Y);
        if (!e.Closed && d < bestDist)
        {
          bestDist = d;
          best = e;
        }
      }

      if (best != null)
      {
        AdventurerUtil.PingForBrann(best.X, best.Y);
        Tell.NoteBrann("League Workshop: " + best.Name + AdventurerUtil.WayFromHero(best.X, best.Y) + ".");
      }
    }

    internal static bool NearestOpen(float hx, float hy, out float x, out float y)
    {
      x = AdventurerConfig.IronforgeX;
      y = AdventurerConfig.IronforgeY;
      var bestDist = 1e14f;
      var found = false;
      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        if (e.Closed)
        {
          continue;
        }

        var d = AdventurerUtil.DistSq(hx, hy, e.X, e.Y);
        if (d < bestDist)
        {
          bestDist = d;
          x = e.X;
          y = e.Y;
          found = true;
        }
      }

      return found;
    }

    internal static void ClearAll()
    {
      _tickTask?.Stop();
      _tickTask = null;
      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        if (e.Unit != null && GetUnitTypeId(e.Unit) != 0)
        {
          RemoveUnit(e.Unit);
        }

        if (e.Smith != null && GetUnitTypeId(e.Smith) != 0)
        {
          RemoveUnit(e.Smith);
        }
      }

      _entries.Clear();
    }

    private static void Tick()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var hero = AdventurerUtil.ActiveUnit();
      var heroAlive = AdventurerUtil.IsAlive(hero) && !IsUnitHidden(hero);
      var hx = heroAlive ? GetUnitX(hero) : 0f;
      var hy = heroAlive ? GetUnitY(hero) : 0f;

      // Area 52 rotates 1 random trinket source item every 10 turns
      var win = GameTimeManager.Turn / 10;
      if (win != _area52Window)
      {
        _area52Window = win;
        for (var i = 0; i < _entries.Count; i++)
        {
          if (_entries[i].Name == "Area 52" && _entries[i].Unit != null)
          {
            if (_area52StockItem != 0) RemoveItemFromStock(_entries[i].Unit, _area52StockItem);
            _area52StockItem = FourCC(_area52Pool[GetRandomInt(0, _area52Pool.Length - 1)]);
            AddItemToStock(_entries[i].Unit, _area52StockItem, 1, 1);
            break;
          }
        }
      }

      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        if (e.Unit == null || GetUnitTypeId(e.Unit) == 0)
        {
          continue;
        }

        var shouldClose = IsTownHostile(e);
        if (shouldClose && !e.Closed)
        {
          e.Closed = true;
          AdventurerUtil.Hide(e.Unit);
          AdventurerUtil.Hide(e.Smith);
        }
        else if (!shouldClose && e.Closed)
        {
          e.Closed = false;
          AdventurerUtil.Show(e.Unit);
          AdventurerUtil.Show(e.Smith);
        }

        if (e.Closed || !heroAlive)
        {
          continue;
        }

        if (AdventurerUtil.DistSq(hx, hy, e.X, e.Y) <= 350f * 350f)
        {
          if (AdventurerState.LastWorkshopName != e.Name)
          {
            AdventurerState.LastWorkshopX = e.X;
            AdventurerState.LastWorkshopY = e.Y;
            AdventurerState.LastWorkshopName = e.Name;
            Tell.NoteBrann("If you fall, you wake up here: " + e.Name + " Workshop.");
          }

          if (!e.Visited)
          {
            e.Visited = true;
            Tell.PlayKey(AdventurerState.Owner, e.LineKey);
          }

          JournalJ1.NoteWorkshopVisited(e.Name);
          JournalStop2.NoteKalimdorWorkshop(e.Name);
          Loadout.RefillFieldFlask(AdventurerState.Hero, true);
        }
      }
    }

    private static bool IsTownHostile(WorkshopEntry e)
    {
      var cp = AiApi.SafeCp(e.CpId);
      if (cp != null && cp.Unit != null)
      {
        var holder = GetOwningPlayer(cp.Unit);
        var pid = GetPlayerId(holder);
        if (pid < 24 && (Diplomacy.Hunts(holder) || AdventurerState.HostileTo[pid]))
        {
          return true;
        }
      }

      var enemies = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, e.X, e.Y, 900f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
            && GetPlayerId(GetOwningPlayer(u)) < 24 && IsUnitEnemy(u, AdventurerState.Owner))
        {
          enemies++;
        }
      }

      DestroyGroup(g);
      return enemies >= 5;
    }

    private static void OnItemAcquired()
    {
      var isSale = GetTriggerEventId() == EVENT_PLAYER_UNIT_SELL_ITEM;
      var hero = isSale ? GetBuyingUnit() : GetTriggerUnit();
      var it = isSale ? GetSoldItem() : GetManipulatedItem();
      if (hero != AdventurerState.Hero || it == null)
      {
        return;
      }

      RecipeEngine.OnHeroPickup(hero, it);

      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        if (!e.Closed && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), e.X, e.Y) <= 500f * 500f)
        {
          JournalJ1.NoteWorkshopVisited(e.Name);
          return;
        }
      }
    }

    private static WorkshopEntry Find(unit u)
    {
      for (var i = 0; i < _entries.Count; i++)
      {
        if (_entries[i].Unit == u)
        {
          return _entries[i];
        }
      }

      return null;
    }

    private static void Selected(unit u)
    {
      var e = Find(u);
      if (e == null)
      {
        return;
      }

      CommandButtons.Text(AdventurerConfig.DigButtonId, 10, Dig.HasActive ? "Your dig" : "Start a dig",
        Dig.HasActive ? Dig.Describe() + "|n|nClick to ping the search area."
          : "The League sends you to a dig site: relics, experience and Favor. Use Explorer's Satchel [T] -> Survey [E] and Dig [R].", "");
      CommandButtons.Text(AdventurerConfig.OddJobButtonId, 11, OddJobs.HasActive ? "Your Odd Job" : "Take an Odd Job",
        OddJobs.HasActive ? OddJobs.Describe() : "Quiet work: find boundary stones with Explorer's Satchel [T] -> Survey [E]. 1 Favor, 15 gold, no fights.", "");

      var specLabel = Smith.SpecialtyLabelForWorkshop(e.Name, out var specTip, out _);
      if (specLabel != "")
      {
        CommandButtons.Show(u, AdventurerConfig.WorkshopForgeButtonId, true);
        CommandButtons.Text(AdventurerConfig.WorkshopForgeButtonId, 9, specLabel, specTip, "");
      }
      else
      {
        var visited = OtherVisitedOpen(e.Name);
        CommandButtons.Show(u, AdventurerConfig.WorkshopForgeButtonId, visited.Count > 0);
        if (visited.Count > 0)
        {
          CommandButtons.Text(AdventurerConfig.WorkshopForgeButtonId, 9,
            "Fast Travel (15g)",
            "Fly by League Gryphon directly to any other visited open Workshop (" + I2S(visited.Count) + " unlocked, 15 gold).", "");
        }
      }
    }

    private static List<WorkshopEntry> OtherVisitedOpen(string excludeName)
    {
      var list = new List<WorkshopEntry>();
      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        if (!e.Closed && e.Visited && e.Name != excludeName)
        {
          list.Add(e);
        }
      }

      return list;
    }

    private static void OpenFastTravelDialog(WorkshopEntry from)
    {
      var dests = OtherVisitedOpen(from.Name);
      if (dests.Count == 0 || !AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AdventurerUtil.FloatError(AdventurerState.Hero, "Visit another workshop first");
        return;
      }

      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < 15)
      {
        AdventurerUtil.FloatError(AdventurerState.Hero, "Needs 15 gold for Fast Travel");
        return;
      }

      var d = DialogCreate();
      DialogSetMessage(d, "League Gryphon Fast Travel (15 gold)");
      var btns = new List<button>();
      var max = dests.Count > 10 ? 10 : dests.Count;
      for (var i = 0; i < max; i++)
      {
        btns.Add(DialogAddButton(d, dests[i].Name, 0));
      }

      DialogAddButton(d, "Cancel", 27);
      var trig = CreateTrigger();
      TriggerRegisterDialogEvent(trig, d);
      TriggerAddAction(trig, () =>
      {
        var clicked = GetClickedButton();
        DialogDisplay(AdventurerState.Owner, d, false);
        DialogClear(d);
        DialogDestroy(d);
        DisableTrigger(trig);
        AdventurerUtil.Defer("brann ft trig rm", () => DestroyTrigger(trig));

        for (var i = 0; i < btns.Count; i++)
        {
          if (clicked == btns[i])
          {
            var dst = dests[i];
            var curG = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
            if (!dst.Closed && curG >= 15 && AdventurerUtil.IsAlive(AdventurerState.Hero)
                && Routes.StartFlight(from.X, from.Y, dst.X, dst.Y, dst.Name))
            {
              SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, curG - 15);
            }

            return;
          }
        }
      });
      DialogDisplay(AdventurerState.Owner, d, true);
    }

    private static void Clicked(unit u, int index)
    {
      var e = Find(u);
      if (e == null || e.Closed)
      {
        return;
      }

      if (index == 0 && Dig.HasActive)
      {
        Dig.PingSearchCircle();
        Dig.ReportStatus();
      }
      else if (index == 1 && OddJobs.HasActive)
      {
        OddJobs.ReportStatus();
      }
      else if (!AdventurerUtil.HeroWithin(e.X, e.Y, 450f))
      {
        AdventurerUtil.PingForBrann(e.X, e.Y);
        AdventurerUtil.FloatError(AdventurerState.Hero, "Stand beside the workshop");
      }
      else if (index == 0)
      {
        Dig.StartNextDig();
      }
      else if (index == 2)
      {
        if (e.Name == "Everlook" || e.Name == "Howling Fjord")
        {
          Smith.ForgeWorkshopSpecialty(AdventurerState.Hero, e.Name);
        }
        else
        {
          OpenFastTravelDialog(e);
        }
      }
      else
      {
        OddJobs.Start();
      }

      Selected(u);
    }
  }
}
