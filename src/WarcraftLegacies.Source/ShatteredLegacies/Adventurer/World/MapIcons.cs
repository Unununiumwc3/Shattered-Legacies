using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.2 (Section 4, D3): single owner of all minimap icons for Brann.
  // Priority & caps:
  //   1. Contract 1 next place (blue 80,200,255, objective)
  //   2. Contract 2 next place (green 90,230,90, objective)
  //   3. Active boss or insurgency (red 255,70,70, objective)
  //   4. Active dig (orange 255,160,40, objective)
  //   5. Journal objective (yellow 255,230,60, objective -- only when 0 active contracts)
  //   6. Visible offers (grey 170,170,170, turn-in -- ONLY while panel is open or legacy Board selected, max 5)
  //   7. Nearest open workshop & travel master (white 230,230,255, turn-in -- ONLY while panel is open)
  // Hard caps: <= 6 closed, <= 13 open, 0 after Brann leaves (ClearAll).
  internal static class MapIcons
  {
    internal const int MaxClosed = 6;
    internal const int MaxOpen = 13;

    private const string ObjPath = "MinimapQuestObjectivePrimary";
    private const string TurnInPath = "MinimapQuestTurnIn";

    internal static bool PanelOpen;
    internal static List<int> VisibleOfferIds = new();
    internal static int ActiveIconCount;

    private static List<minimapicon> _icons = new();
    private static AiRepeat _task;

    internal static void Setup()
    {
      if (!Features.BrannMapIcons || _task != null)
      {
        return;
      }

      _task = AiApi.Every("brann map icons", 1f, Refresh);
      Refresh();
    }

    internal static void ClearAll()
    {
      _task?.Stop();
      _task = null;
      DestroyCurrent();
      PanelOpen = false;
      VisibleOfferIds.Clear();
    }

    internal static void Refresh()
    {
      DestroyCurrent();
      if (!Features.BrannMapIcons || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var hero = AdventurerUtil.ActiveUnit();
      var hx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : AdventurerConfig.IronforgeX;
      var hy = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : AdventurerConfig.IronforgeY;

      var boardSelected = !PanelOpen && ContractBoard.Building != null
                          && IsUnitSelected(ContractBoard.Building, AdventurerState.Owner);
      var showOffers = PanelOpen || boardSelected;
      var cap = showOffers ? MaxOpen : MaxClosed;

      // 1 & 2: Active contracts (blue = slot 0, green = slot 1)
      for (var i = 0; i < ContractEngine.Active.Count && i < 2 && _icons.Count < cap; i++)
      {
        ContractEngine.Where(ContractEngine.Active[i], out var cx, out var cy);
        if (i == 0)
        {
          AddIcon(cx, cy, 80, 200, 255, ObjPath);
        }
        else
        {
          AddIcon(cx, cy, 90, 230, 90, ObjPath);
        }
      }

      // 3: Boss or insurgency (red; reserve room so closed stays <= 6)
      var redAdded = 0;
      for (var i = 0; i < BossFrame.Active.Count && redAdded < 2 && _icons.Count < MaxClosed; i++)
      {
        var b = BossFrame.Active[i];
        if (b.Alive && AdventurerUtil.IsAlive(b.Unit))
        {
          AddIcon(GetUnitX(b.Unit), GetUnitY(b.Unit), 255, 70, 70, ObjPath);
          redAdded++;
        }
      }

      for (var i = 0; i < InsurgencyDirector.Running.Count && redAdded < 2 && _icons.Count < MaxClosed; i++)
      {
        var ins = InsurgencyDirector.Running[i];
        if (InsurgencyDirector.WhereWork(ins.Code, hx, hy, out var ix, out var iy))
        {
          AddIcon(ix, iy, 255, 70, 70, ObjPath);
          redAdded++;
        }
      }

      // 4: Active dig (orange; search point before open, site anchor after open)
      if (Dig.HasActive && _icons.Count < MaxClosed)
      {
        var dx = Dig.SiteRevealed ? Dig.AnchorX : Dig.SearchX;
        var dy = Dig.SiteRevealed ? Dig.AnchorY : Dig.SearchY;
        AddIcon(dx, dy, 255, 160, 40, ObjPath);
      }

      // 5: Journal objective (yellow; ONLY when 0 active contracts)
      if (ContractEngine.Active.Count == 0 && _icons.Count < MaxClosed)
      {
        if (JournalStop2.WhereAnyOpen(hx, hy, out var jx, out var jy))
        {
          AddIcon(jx, jy, 255, 230, 60, ObjPath);
        }
      }

      if (!showOffers)
      {
        return;
      }

      // 6: Up to 5 offers on current page (grey turn-in)
      var offerCount = 0;
      if (VisibleOfferIds.Count > 0)
      {
        for (var i = 0; i < VisibleOfferIds.Count && offerCount < 5 && _icons.Count < cap; i++)
        {
          var c = FindPosted(VisibleOfferIds[i]);
          if (c != null)
          {
            AddIcon(c.TargetX, c.TargetY, 170, 170, 170, TurnInPath);
            offerCount++;
          }
        }
      }
      else
      {
        for (var i = 0; i < ContractEngine.Posted.Count && offerCount < 5 && _icons.Count < cap; i++)
        {
          var c = ContractEngine.Posted[i];
          AddIcon(c.TargetX, c.TargetY, 170, 170, 170, TurnInPath);
          offerCount++;
        }
      }

      // 7: Nearest open workshop & travel master (white turn-in, only while panel open)
      if (PanelOpen)
      {
        if (_icons.Count < cap && Workshops.NearestOpen(hx, hy, out var wx, out var wy))
        {
          AddIcon(wx, wy, 230, 230, 255, TurnInPath);
        }

        if (_icons.Count < cap && TravelMasters.Nearest(hx, hy, out var tx, out var ty))
        {
          AddIcon(tx, ty, 230, 230, 255, TurnInPath);
        }
      }
    }

    private static ContractInstance FindPosted(int id)
    {
      for (var i = 0; i < ContractEngine.Posted.Count; i++)
      {
        if (ContractEngine.Posted[i].Id == id)
        {
          return ContractEngine.Posted[i];
        }
      }

      return null;
    }

    private static void AddIcon(float x, float y, int r, int g, int b, string path)
    {
      var ic = CreateMinimapIcon(x, y, r, g, b, SkinManagerGetLocalPath(path), FOG_OF_WAR_MASKED);
      SetMinimapIconVisible(ic, GetLocalPlayer() == AdventurerState.Owner);
      _icons.Add(ic);
      ActiveIconCount = _icons.Count;
    }

    private static void DestroyCurrent()
    {
      for (var i = 0; i < _icons.Count; i++)
      {
        if (_icons[i] != null)
        {
          DestroyMinimapIcon(_icons[i]);
        }
      }

      _icons.Clear();
      ActiveIconCount = 0;
    }
  }
}
