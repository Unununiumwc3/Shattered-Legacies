using MacroTools.UserInterface.Frames;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame
{
  // 0.89.5: Real visual Heroes III-style Keeper's Map UI (-testkit bt4 [0..3] & League Office / Panel).
  // Shows the actual world minimap (war3mapMap.blp) behind a 4x4 grid of 16 opaque parchment puzzle tiles that peel
  // away as Obelisks are read (0 -> 5 -> 11 -> 16), revealing the golden X at (KeyX, KeyY).
  internal static class KeepersMapUi
  {
    private const float WinW = 0.34f;
    private const float WinH = 0.36f;
    private const float MapSize = 0.25f;
    private const float MapOffX = 0.045f;
    private const float MapOffY = -0.046f;
    private const int Grid = 4;

    // World coordinate bounds matching WarcraftLegacies map extents
    private const float MinX = -32768f;
    private const float MaxX = 32768f;
    private const float MinY = -32768f;
    private const float MaxY = 32768f;

    // Scrambled puzzle peel order (4x4 = 16 tiles) so pieces peel naturally like Heroes III Grail search
    private static int[] PeelOrder = { 5, 10, 2, 13, 7, 8, 1, 14, 4, 11, 0, 15, 3, 12, 6, 9 };

    internal static bool IsOpen;
    internal static bool Built;
    private static int _nextCtx = 420;
    private static int _previewOverride = -1; // -1 = live ObelisksRead; 0..3 = -testkit bt4 preview

    private static Frame _root;
    private static TextFrame _title;
    private static TextFrame _status;
    private static Frame _mapImg;
    private static Frame[] _tiles = new Frame[16];
    private static TextFrame _keyMark;
    private static Button _pingBtn;
    private static Button _digBtn;
    private static Button _closeBtn;

    internal static void Setup()
    {
      if (Built)
      {
        return;
      }

      var t = CreateTimer();
      TimerStart(t, 2.8f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("keepers map build", Build);
      });
    }

    internal static void Build()
    {
      if (Built)
      {
        return;
      }

      Built = true;
      var ui = originframetype.GameUI.GetOriginFrame(0);
      _root = new Frame("ArtifactMenuBackdrop", ui, 15, _nextCtx++) { Width = WinW, Height = WinH, Visible = false };
      _root.SetAbsPoint(framepointtype.Center, 0.40f, 0.37f);
      _root.ReapplySize();

      _title = MakeText(_root, 0.012f, -0.012f, WinW - 0.050f, 0.018f);
      _status = MakeText(_root, 0.012f, -0.028f, WinW - 0.024f, 0.015f);
      _closeBtn = MakeBtn(_root, WinW - 0.032f, -0.008f, 0.024f, 0.018f, "X", p => OnClick(p, Close));

      _mapImg = new Frame("BACKDROP", "KeepersMapImg", _root, "")
      {
        Width = MapSize,
        Height = MapSize,
        Texture = "war3mapMap.blp",
        Visible = true
      };
      _mapImg.SetPoint(framepointtype.TopLeft, _root, framepointtype.TopLeft, MapOffX, MapOffY);
      _mapImg.ReapplySize();

      var tileSize = MapSize / Grid;
      for (var i = 0; i < 16; i++)
      {
        var r = i / Grid;
        var c = i % Grid;
        var tile = new Frame("BACKDROP", "KeepersMapTile_" + I2S(i), _mapImg, "")
        {
          Width = tileSize + 0.001f,
          Height = tileSize + 0.001f,
          Texture = "UI\\Widgets\\EscMenu\\Human\\human-options-menu-background.blp",
          Visible = true
        };
        tile.SetPoint(framepointtype.TopLeft, _mapImg, framepointtype.TopLeft, c * tileSize, -r * tileSize);
        tile.ReapplySize();
        _tiles[i] = tile;
      }

      _keyMark = new TextFrame("ArtifactItemOwnerText", _mapImg, 0, _nextCtx++)
      {
        Width = 0.020f,
        Height = 0.020f,
        Text = "|cffffd020X|r",
        Visible = false
      };
      _keyMark.SetPoint(framepointtype.Center, _mapImg, framepointtype.TopLeft, MapSize * 0.5f, -MapSize * 0.5f);
      _keyMark.IgnoreMouse();

      _pingBtn = MakeBtn(_root, 0.020f, -WinH + 0.034f, 0.100f, 0.022f, "Ping Area", p => OnClick(p, PingArea));
      _digBtn = MakeBtn(_root, 0.130f, -WinH + 0.034f, 0.110f, 0.022f, "Dig for Key", p => OnClick(p, () =>
      {
        Close();
        ObelisksAndKey.DigForKeyNow();
      }));
      MakeBtn(_root, 0.250f, -WinH + 0.034f, 0.070f, 0.022f, "Close", p => OnClick(p, Close));
    }

    internal static void OpenFor(player viewer, int previewObelisks = -1)
    {
      if (!Built)
      {
        Build();
      }

      _previewOverride = previewObelisks;
      IsOpen = true;
      RefreshFor(viewer);
      if (_root != null && GetLocalPlayer() == viewer)
      {
        _root.Visible = true;
      }
    }

    internal static void Close()
    {
      IsOpen = false;
      _previewOverride = -1;
      if (_root != null)
      {
        _root.Visible = false;
      }
    }

    internal static void RefreshFor(player viewer)
    {
      if (!Built || _root == null)
      {
        return;
      }

      var obRead = _previewOverride >= 0 ? _previewOverride : ObelisksAndKey.ObelisksRead;
      var revealed = ObelisksAndKey.OpenTilesCount(obRead);
      var kx = ObelisksAndKey.KeyX;
      var ky = ObelisksAndKey.KeyY;
      var siteName = ObelisksAndKey.KeySiteName;
      if (kx == 0f && ky == 0f)
      {
        kx = 11232f;
        ky = -4736f;
        siteName = "Loch Modan (Preview)";
      }

      if (GetLocalPlayer() != viewer)
      {
        return;
      }

      _title.Text = "|cffffcc00Keeper's Map|r  (" + I2S(obRead) + " / " + I2S(ObelisksAndKey.TotalObelisks) + " Obelisks, "
                    + I2S(revealed) + "/16 tiles uncovered)";
      if (ObelisksAndKey.HasKey && _previewOverride < 0)
      {
        _status.Text = "|cff60ff60Mimiron's Key found! Bring it to Mimiron's Tomb in Storm Peaks.|r";
      }
      else if (obRead >= ObelisksAndKey.TotalObelisks)
      {
        _status.Text = "|cffffd040Key location revealed: " + siteName + " (golden X). Stand near it and Dig!|r";
      }
      else if (obRead >= 2)
      {
        _status.Text = "Region emerging: near " + siteName + ". Read 1 more Obelisk for the exact X.";
      }
      else
      {
        _status.Text = "Find and stand beside the 3 League Obelisk Scouts for 8 s each to uncover the map.";
      }

      var uncovered = new bool[16];
      for (var k = 0; k < revealed && k < PeelOrder.Length; k++)
      {
        uncovered[PeelOrder[k]] = true;
      }

      for (var i = 0; i < 16; i++)
      {
        _tiles[i].Visible = !uncovered[i];
      }

      // Position golden X at normalized world coordinate inside war3mapMap.blp
      var nx = (kx - MinX) / (MaxX - MinX);
      var ny = (ky - MinY) / (MaxY - MinY);
      if (nx < 0.04f) nx = 0.04f;
      if (nx > 0.96f) nx = 0.96f;
      if (ny < 0.04f) ny = 0.04f;
      if (ny > 0.96f) ny = 0.96f;
      _keyMark.ClearAllPoints();
      _keyMark.SetPoint(framepointtype.Center, _mapImg, framepointtype.TopLeft, nx * MapSize, -(1f - ny) * MapSize);
      _keyMark.ReapplySize();
      _keyMark.Visible = obRead >= ObelisksAndKey.TotalObelisks;
      _pingBtn.Visible = obRead >= 2;
      _digBtn.Visible = _previewOverride < 0 && !ObelisksAndKey.HasKey && obRead >= 1;
    }

    private static void PingArea()
    {
      var kx = ObelisksAndKey.KeyX != 0f || ObelisksAndKey.KeyY != 0f ? ObelisksAndKey.KeyX : 11232f;
      var ky = ObelisksAndKey.KeyX != 0f || ObelisksAndKey.KeyY != 0f ? ObelisksAndKey.KeyY : -4736f;
      PingMinimap(kx, ky, 6f);
      Tell.NoteBrann("Pinged Keeper's Map target area on your minimap.");
    }

    private static void OnClick(player p, System.Action act)
    {
      if (p == null) return;
      AiApi.Safe("keepers map click", act);
    }

    private static TextFrame MakeText(Frame parent, float ox, float oy, float w, float h)
    {
      var t = new TextFrame("ArtifactItemOwnerText", parent, 0, _nextCtx++) { Width = w, Height = h, Text = "", Visible = true };
      t.SetPoint(framepointtype.TopLeft, parent, framepointtype.TopLeft, ox, oy);
      t.IgnoreMouse();
      return t;
    }

    private static Button MakeBtn(Frame parent, float ox, float oy, float w, float h, string text, OnClickAction onClick)
    {
      var b = new Button("ScriptDialogButton", parent, 0, _nextCtx++) { Width = w, Height = h, Text = text, Visible = true, OnClick = onClick };
      b.SetPoint(framepointtype.TopLeft, parent, framepointtype.TopLeft, ox, oy);
      return b;
    }
  }
}
