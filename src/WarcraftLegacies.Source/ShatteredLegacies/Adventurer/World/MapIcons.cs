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
    private static List<string> _lastKeys = new();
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
      if (!Features.BrannMapIcons || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        DestroyCurrent();
        return;
      }

      var hero = AdventurerUtil.ActiveUnit();
      var hx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : AdventurerConfig.IronforgeX;
      var hy = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : AdventurerConfig.IronforgeY;

      var boardSelected = !PanelOpen && ContractBoard.Building != null
                          && IsUnitSelected(ContractBoard.Building, AdventurerState.Owner);
      var showOffers = PanelOpen || boardSelected;
      var cap = showOffers ? MaxOpen : MaxClosed;

      var wantX = new List<float>();
      var wantY = new List<float>();
      var wantR = new List<int>();
      var wantG = new List<int>();
      var wantB = new List<int>();
      var wantPath = new List<string>();
      var wantKeys = new List<string>();

      // 1 & 2: Active contracts (blue = slot 0, green = slot 1)
      for (var i = 0; i < ContractEngine.Active.Count && i < 2 && wantKeys.Count < cap; i++)
      {
        ContractEngine.Where(ContractEngine.Active[i], out var cx, out var cy);
        QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, cx, cy,
          i == 0 ? 80 : 90, i == 0 ? 200 : 230, i == 0 ? 255 : 90, ObjPath);
      }

      // 3: Boss or insurgency (red; reserve room so closed stays <= 6)
      var redAdded = 0;
      for (var i = 0; i < BossFrame.Active.Count && redAdded < 2 && wantKeys.Count < MaxClosed; i++)
      {
        var b = BossFrame.Active[i];
        if (b.Alive && AdventurerUtil.IsAlive(b.Unit))
        {
          QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, GetUnitX(b.Unit), GetUnitY(b.Unit), 255, 70, 70, ObjPath);
          redAdded++;
        }
      }

      for (var i = 0; i < InsurgencyDirector.Running.Count && redAdded < 2 && wantKeys.Count < MaxClosed; i++)
      {
        var ins = InsurgencyDirector.Running[i];
        if (InsurgencyDirector.WhereWork(ins.Code, hx, hy, out var ix, out var iy))
        {
          QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, ix, iy, 255, 70, 70, ObjPath);
          redAdded++;
        }
      }

      // 4: Active dig (orange; search point before open, site anchor after open)
      if (Dig.HasActive && wantKeys.Count < MaxClosed)
      {
        var dx = Dig.SiteRevealed ? Dig.AnchorX : Dig.SearchX;
        var dy = Dig.SiteRevealed ? Dig.AnchorY : Dig.SearchY;
        QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, dx, dy, 255, 160, 40, ObjPath);
      }

      // 5: Journal objective (yellow; ONLY when 0 active contracts)
      if (ContractEngine.Active.Count == 0 && wantKeys.Count < MaxClosed)
      {
        if (JournalStop2.WhereAnyOpen(hx, hy, out var jx, out var jy))
        {
          QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, jx, jy, 255, 230, 60, ObjPath);
        }
      }

      // 5b: Always show nearest open Workshop (white) when room remains inside MaxClosed!
      if (!showOffers && wantKeys.Count < MaxClosed && Workshops.NearestOpen(hx, hy, out var nwx, out var nwy))
      {
        QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, nwx, nwy, 230, 230, 255, TurnInPath);
      }

      if (showOffers)
      {
        // 6: Up to 5 offers on current page (grey turn-in)
        var offerCount = 0;
        if (VisibleOfferIds.Count > 0)
        {
          for (var i = 0; i < VisibleOfferIds.Count && offerCount < 5 && wantKeys.Count < cap; i++)
          {
            var c = FindPosted(VisibleOfferIds[i]);
            if (c != null)
            {
              QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, c.TargetX, c.TargetY, 170, 170, 170, TurnInPath);
              offerCount++;
            }
          }
        }
        else
        {
          for (var i = 0; i < ContractEngine.Posted.Count && offerCount < 5 && wantKeys.Count < cap; i++)
          {
            var c = ContractEngine.Posted[i];
            QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, c.TargetX, c.TargetY, 170, 170, 170, TurnInPath);
            offerCount++;
          }
        }

        // 7: Nearest open workshop & travel master (white turn-in)
        if (PanelOpen)
        {
          if (wantKeys.Count < cap && Workshops.NearestOpen(hx, hy, out var wx, out var wy))
          {
            QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, wx, wy, 230, 230, 255, TurnInPath);
          }

          if (wantKeys.Count < cap && TravelMasters.Nearest(hx, hy, out var tx, out var ty))
          {
            QueueIcon(wantX, wantY, wantR, wantG, wantB, wantPath, wantKeys, tx, ty, 230, 230, 255, TurnInPath);
          }
        }
      }

      // 0.89.5: Flicker-free diff -- skip destroy/recreate when all icon descriptors match last tick!
      var same = wantKeys.Count == _lastKeys.Count;
      for (var i = 0; same && i < wantKeys.Count; i++)
      {
        if (wantKeys[i] != _lastKeys[i])
        {
          same = false;
        }
      }

      if (same)
      {
        return;
      }

      DestroyCurrent();
      for (var i = 0; i < wantKeys.Count; i++)
      {
        AddIcon(wantX[i], wantY[i], wantR[i], wantG[i], wantB[i], wantPath[i]);
        _lastKeys.Add(wantKeys[i]);
      }
    }

    private static void QueueIcon(List<float> xs, List<float> ys, List<int> rs, List<int> gs, List<int> bs,
      List<string> paths, List<string> keys, float x, float y, int r, int g, int b, string path)
    {
      xs.Add(x);
      ys.Add(y);
      rs.Add(r);
      gs.Add(g);
      bs.Add(b);
      paths.Add(path);
      // Quantize to 64-unit grid so moving bosses don't flicker every second
      keys.Add(I2S(R2I(x / 64f)) + ":" + I2S(R2I(y / 64f)) + ":" + I2S(r) + ":" + I2S(g) + ":" + I2S(b) + ":" + path);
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
      _lastKeys.Clear();
      ActiveIconCount = 0;
    }
  }
}
