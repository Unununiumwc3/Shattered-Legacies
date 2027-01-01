using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.2: one travel master per dock with a button for each destination (0.89.0: two peasants per route, up to three on the
  // same spot, and a window). The routes, their price and the journey: Routes.cs.
  internal static class TravelMasters
  {
    private const float Reach = 450f;

    private sealed class Dock
    {
      internal string Name;
      internal float X;
      internal float Y;
      internal unit Unit;
      internal effect MarkerFx;
      internal effect HaloFx;
      internal List<int> Route = new();
      internal List<bool> FromA = new();
    }

    private static List<Dock> _docks = new();

    internal static int DockCount => _docks.Count;

    internal static void Setup()
    {
      if (_docks.Count > 0 || !AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      for (var i = 0; i < Routes.RouteCount; i++)
      {
        var r = Routes.GetRoute(i);
        AddWay(r.NameA, r.Ax, r.Ay, i, true);
        AddWay(r.NameB, r.Bx, r.By, i, false);
      }

      for (var i = 0; i < _docks.Count; i++)
      {
        var d = _docks[i];
        // 0.89.5: Place Travel Masters right at the harbor/dock coordinates (slight +110 offset only for non-harbor docks beside a workshop)
        var isHarbor = d.Name == "Menethil Harbour" || d.Name == "Stormwind Harbour"
                       || d.Name == "Theramore" || d.Name == "Boralus";
        var x = isHarbor ? d.X : d.X + 140f;
        var y = d.Y;
        AdventurerUtil.FindWalkable(ref x, ref y);
        d.Unit = CreateUnit(AdventurerState.Owner, AdventurerConfig.DockMasterUnitId, x, y, 270f);
        BlzSetUnitName(d.Unit, "Travel Master (" + d.Name + ")");
        SetUnitInvulnerable(d.Unit, true);
        // 0.89.5: Brann-only light-blue overhead marker + subtle cyan ground ring so Travel Masters are easy to spot!
        var isOwner = GetLocalPlayer() == AdventurerState.Owner;
        d.MarkerFx = AddSpecialEffectTarget(isOwner ? "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl" : "", d.Unit, "overhead");
        BlzSetSpecialEffectScale(d.MarkerFx, 1.8f);
        BlzSetSpecialEffectColor(d.MarkerFx, 80, 210, 255);
        d.HaloFx = AddSpecialEffect(isOwner ? "Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl" : "", x, y);
        BlzSetSpecialEffectScale(d.HaloFx, 1.15f);
        BlzSetSpecialEffectColor(d.HaloFx, 80, 210, 255);
        for (var k = 0; k < d.Route.Count && k < AdventurerConfig.TravelButtonIds.Length; k++)
        {
          CommandButtons.Show(d.Unit, AdventurerConfig.TravelButtonIds[k], true);
        }
      }

      for (var k = 0; k < AdventurerConfig.TravelButtonIds.Length; k++)
      {
        CommandButtons.OnClick(AdventurerConfig.TravelButtonIds[k], k, c => Clicked(c.Building, c.Index));
      }

      CommandButtons.OnSelected(c => Selected(c.Building));
    }

    private static void AddWay(string name, float x, float y, int route, bool fromA)
    {
      Dock dock = null;
      for (var i = 0; i < _docks.Count; i++)
      {
        if (AdventurerUtil.DistSq(_docks[i].X, _docks[i].Y, x, y) < 300f * 300f)
        {
          dock = _docks[i];
        }
      }

      if (dock == null)
      {
        dock = new Dock { Name = name, X = x, Y = y };
        _docks.Add(dock);
      }

      dock.Route.Add(route);
      dock.FromA.Add(fromA);
    }

    internal static void ClearAll()
    {
      for (var i = 0; i < _docks.Count; i++)
      {
        if (_docks[i].MarkerFx != null)
        {
          DestroyEffect(_docks[i].MarkerFx);
          _docks[i].MarkerFx = null;
        }

        if (_docks[i].HaloFx != null)
        {
          DestroyEffect(_docks[i].HaloFx);
          _docks[i].HaloFx = null;
        }

        if (_docks[i].Unit != null && GetUnitTypeId(_docks[i].Unit) != 0)
        {
          RemoveUnit(_docks[i].Unit);
        }
      }

      _docks.Clear();
    }

    private static Dock Find(unit u)
    {
      for (var i = 0; i < _docks.Count; i++)
      {
        if (_docks[i].Unit == u)
        {
          return _docks[i];
        }
      }

      return null;
    }

    private static string WhyNot(Dock d, int k)
    {
      var r = Routes.GetRoute(d.Route[k]);
      if (r.OnlyWhileSpanSealed && ThandolBridge.IsOpen)
      {
        return "The Thandol Span is open. Nobody needs the ledge now.";
      }

      if (!Routes.IsDockOpen(d.FromA[k] ? r.CpA : r.CpB))
      {
        return "Enemies hold this dock.";
      }

      return Routes.IsDockOpen(d.FromA[k] ? r.CpB : r.CpA) ? "" : "Enemies hold the dock over there.";
    }

    private static void Selected(unit u)
    {
      var d = Find(u);
      if (d == null)
      {
        return;
      }

      for (var k = 0; k < d.Route.Count && k < AdventurerConfig.TravelButtonIds.Length; k++)
      {
        var r = Routes.GetRoute(d.Route[k]);
        var cost = Routes.EffectiveCost(r);
        var no = WhyNot(d, k);
        var by = r.Vehicle == Routes.Ship ? "By ship"
          : r.Vehicle == Routes.Gryphon ? "By gryphon"
          : r.Vehicle == Routes.Portal ? "By portal" : "By zeppelin";
        var icon = r.Vehicle == Routes.Ship ? "BTNHumanTransport"
          : r.Vehicle == Routes.Gryphon ? "BTNGryphonRider"
          : r.Vehicle == Routes.Portal ? "BTNMassTeleport" : "BTNGoblinZeppelin";
        CommandButtons.Text(AdventurerConfig.TravelButtonIds[k], k, "Travel to " + (d.FromA[k] ? r.NameB : r.NameA),
          by + ", " + I2S(R2I(r.DurationSec)) + " s.|n|cffffcc00Price:|r " + (cost == 0 ? "free" : I2S(cost) + " Favor")
          + (no == "" ? "" : "|n|n|cffff4040" + no + "|r"), "ReplaceableTextures\\CommandButtons\\" + icon + ".blp");
      }
    }

    private static void Clicked(unit u, int k)
    {
      var d = Find(u);
      if (d == null || k >= d.Route.Count || Routes.Busy)
      {
        return;
      }

      var ux = GetUnitX(d.Unit);
      var uy = GetUnitY(d.Unit);
      if (!AdventurerUtil.HeroWithin(ux, uy, Reach))
      {
        AdventurerUtil.PingForBrann(ux, uy);
        Tell.NoteBrann("Brann has to stand beside the Travel Master (" + d.Name + ").");
        AdventurerUtil.FloatError(d.Unit, "Stand beside the travel master");
        return;
      }

      var no = WhyNot(d, k);
      if (no != "")
      {
        Tell.NoteBrann(no);
        AdventurerUtil.FloatError(d.Unit, no);
        return;
      }

      Routes.StartTravel(Routes.GetRoute(d.Route[k]), d.FromA[k], false);
    }

    internal static void PingNearest()
    {
      var hero = AdventurerState.Hero;
      Dock best = null;
      var bestDist = 1e14f;
      for (var i = 0; i < _docks.Count && AdventurerUtil.IsAlive(hero); i++)
      {
        var d = AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), _docks[i].X, _docks[i].Y);
        if (d < bestDist)
        {
          bestDist = d;
          best = _docks[i];
        }
      }

      if (best != null)
      {
        AdventurerUtil.PingForBrann(best.X, best.Y);
        Tell.NoteBrann("Travel master: " + best.Name + AdventurerUtil.WayFromHero(best.X, best.Y) + ".");
      }
    }

    internal static bool Nearest(float hx, float hy, out float x, out float y)
    {
      x = AdventurerConfig.IronforgeX;
      y = AdventurerConfig.IronforgeY;
      var bestDist = 1e14f;
      var found = false;
      for (var i = 0; i < _docks.Count; i++)
      {
        var d = AdventurerUtil.DistSq(hx, hy, _docks[i].X, _docks[i].Y);
        if (d < bestDist)
        {
          bestDist = d;
          x = _docks[i].X;
          y = _docks[i].Y;
          found = true;
        }
      }

      return found;
    }
  }
}
