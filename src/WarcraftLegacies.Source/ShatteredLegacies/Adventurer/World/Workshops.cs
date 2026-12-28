using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: All 13 League workshops & inns.
  // Visiting sets Brann's revival hearth. Selecting within 450 opens the workshop service dialog (Dig / Odd Job / Smith).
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
      internal bool Closed;
      internal bool Visited;
    }

    private static List<WorkshopEntry> _entries = new();
    private static trigger _selectTrig;
    private static trigger _buyTrig;
    private static dialog _dialog;
    private static trigger _dlgTrig;
    private static button _btnDig;
    private static button _btnOddJob;
    private static button _btnSmith;
    private static button _btnClose;
    private static WorkshopEntry _dialogWorkshop;
    private static AiRepeat _tickTask;

    internal static void Setup()
    {
      if (!AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      // Original 4 (Stop 1)
      Add("Ironforge", 11232f, -4736f, UNIT_N015_IRONFORGE, "ws.ironforge");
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

      _selectTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_selectTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SELECTED, null);
      TriggerAddAction(_selectTrig, () => AiApi.Safe("brann workshop select", OnSelected));

      _buyTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_buyTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_PICKUP_ITEM, null);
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

    private static void Add(string name, float x, float y, int cpId, string lineKey)
    {
      var u = CreateUnit(AdventurerState.Owner, AdventurerConfig.WorkshopUnitId, x, y, 270f);
      BlzSetUnitName(u, "League Workshop (" + name + ")");
      SetUnitInvulnerable(u, true);
      _entries.Add(new WorkshopEntry
      {
        Name = name,
        X = x,
        Y = y,
        CpId = cpId,
        LineKey = lineKey,
        Unit = u
      });
    }

    internal static void ClearAll()
    {
      CloseDialog();
      _tickTask?.Stop();
      _tickTask = null;
      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        if (e.Unit != null && GetUnitTypeId(e.Unit) != 0)
        {
          RemoveUnit(e.Unit);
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

      var hero = AdventurerState.Hero;
      var heroAlive = AdventurerUtil.IsAlive(hero) && !IsUnitHidden(hero);
      var hx = heroAlive ? GetUnitX(hero) : 0f;
      var hy = heroAlive ? GetUnitY(hero) : 0f;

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
        }
        else if (!shouldClose && e.Closed)
        {
          e.Closed = false;
          AdventurerUtil.Show(e.Unit);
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
            Tell.NoteBrann("Revival hearth set to " + e.Name + " Workshop.");
          }

          if (!e.Visited)
          {
            e.Visited = true;
            Tell.PlayKey(AdventurerState.Owner, e.LineKey);
          }

          JournalJ1.NoteWorkshopVisited(e.Name);
          JournalStop2.NoteKalimdorWorkshop(e.Name);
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
      var hero = GetTriggerUnit();
      if (hero != AdventurerState.Hero)
      {
        return;
      }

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

    private static void OnSelected()
    {
      var u = GetTriggerUnit();
      var hero = AdventurerState.Hero;
      if (u == null || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      for (var i = 0; i < _entries.Count; i++)
      {
        var e = _entries[i];
        if (e.Unit != u || e.Closed)
        {
          continue;
        }

        if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), e.X, e.Y) <= 450f * 450f)
        {
          OpenDialog(e);
        }

        return;
      }
    }

    private static void OpenDialog(WorkshopEntry e)
    {
      CloseDialog();
      _dialogWorkshop = e;
      _dialog = DialogCreate();
      DialogSetMessage(_dialog, e.Name + " Workshop");
      _btnDig = DialogAddButton(_dialog, Dig.HasActive ? "Current Dig Status" : "Start a Dig Hunt", 0);
      _btnOddJob = DialogAddButton(_dialog, OddJobs.HasActive ? "Current Odd Job Status" : "Take Odd Job (1 Favor, 15g)", 0);
      _btnSmith = DialogAddButton(_dialog, "Equipment Smith (3.0 Forge)", 0);
      _btnClose = DialogAddButton(_dialog, "Close", 27);

      _dlgTrig = CreateTrigger();
      TriggerRegisterDialogEvent(_dlgTrig, _dialog);
      TriggerAddAction(_dlgTrig, () => AiApi.Safe("brann workshop dialog", () =>
      {
        var clicked = GetClickedButton();
        var ws = _dialogWorkshop;
        CloseDialog();
        if (clicked == _btnDig)
        {
          if (Dig.HasActive) Dig.ReportStatus();
          else Dig.StartNextDig();
        }
        else if (clicked == _btnOddJob)
        {
          if (OddJobs.HasActive) OddJobs.ReportStatus();
          else OddJobs.Start();
        }
        else if (clicked == _btnSmith && ws != null)
        {
          Smith.OpenMenu(ws.Name, IsWorkshopClosed("Ironforge"));
        }
      }));

      DialogDisplay(AdventurerState.Owner, _dialog, true);
    }

    private static void CloseDialog()
    {
      if (_dialog != null)
      {
        if (AdventurerState.Owner != null)
        {
          DialogDisplay(AdventurerState.Owner, _dialog, false);
        }

        DialogClear(_dialog);
        DialogDestroy(_dialog);
        _dialog = null;
      }

      if (_dlgTrig != null)
      {
        DestroyTrigger(_dlgTrig);
        _dlgTrig = null;
      }
    }
  }
}
