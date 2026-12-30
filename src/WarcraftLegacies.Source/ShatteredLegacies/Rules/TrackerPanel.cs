using System;
using System.Collections.Generic;
using MacroTools.GameTime;
using MacroTools.UserInterface.Frames;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.89.2 (0.88.1: "Realm Trackers" dropdown, covered by the timer windows and the same for everybody): a box in the
  // scoreboard's look, directly left of it and below the timer windows. Every player reads his own lines.
  // Sync: all frames exist on every client and the lines of every human player are computed on every client; only the text,
  // the size and the visibility of the box are local. WC3 shows one multiboard per player, so this cannot be a second one.
  internal static class TrackerPanel
  {
    private const int MaxRows = 14;
    private const float Width = 0.205f;
    private const float Top = 0.488f;            // 0.89.5: cleanly below the TimerDialog band (never overlaps Game starts in / Turn / Truce)
    private const float TitleHeight = 0.0170f;
    private const float RowHeight = 0.0142f;
    private const float Pad = 0.008f;
    private const float ScoreboardWidth = 0.1840f; // with its distance from the edge of the screen

    private static List<Action<player, TrackerLines>> _providers = new();
    private static Frame _title;
    private static TextFrame _titleText;
    private static Button _toggle;
    private static Frame _box;
    private static List<TextFrame> _left = new();
    private static List<TextFrame> _right = new();
    private static List<Button> _buttons = new();
    private static List<Action> _clicks = new();
    private static player _buttonsFor; // the only player who sees the buttons
    private static bool _singleWideButton;
    private static bool[] _closed = new bool[24];
    private static TrackerLines _shown; // the local player's lines
    private static float _right0;

    internal static void Setup()
    {
      // after SpecialMenuManager has loaded ArtifactSystem.toc
      var t = CreateTimer();
      TimerStart(t, 2.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("tracker init", Build);
      });
      AiApi.Every("realm tracker", 2f, Refresh);
    }

    internal static void Add(Action<player, TrackerLines> provider) => _providers.Add(provider);

    // up to two buttons under the lines, for one player only (Brann: Contract Board, League Office)
    internal static void AddButton(player owner, string text, Action run)
    {
      _buttonsFor = owner;
      _clicks.Add(run);
      if (_box != null)
      {
        BuildButton(_clicks.Count - 1);
      }

      _buttonTexts.Add(text);
    }

    private static List<string> _buttonTexts = new();

    private static void Build()
    {
      if (_box != null)
      {
        return;
      }

      var gameUi = originframetype.GameUI.GetOriginFrame(0);
      // 0.89.5: unique createContext IDs (100+) so BoxedText (UseActiveContext) & text rows never collide with each other or LeaguePanel.
      _title = new Frame("BoxedText", gameUi, 0, 100) { Width = Width - TitleHeight - 0.002f, Height = TitleHeight, Visible = false };
      _titleText = new TextFrame("TrackerTitle", _title, 0, 101) { Text = "" };
      _titleText.SetPoint(framepointtype.TopLeft, _title, framepointtype.TopLeft, 0f, 0f);
      _titleText.SetPoint(framepointtype.BottomRight, _title, framepointtype.BottomRight, 0f, 0f);
      _titleText.IgnoreMouse();
      _toggle = new Button("ScriptDialogButton", gameUi, 0, 102)
      {
        Width = TitleHeight + 0.004f,
        Height = TitleHeight,
        Text = "-",
        Visible = false,
        OnClick = OnToggle
      };
      _toggle.SetPoint(framepointtype.TopLeft, _title, framepointtype.TopRight, -0.001f, 0f);

      _box = new Frame("BoxedText", gameUi, 1, 103) { Width = Width, Height = 0.05f, Visible = false };
      _box.SetPoint(framepointtype.TopLeft, _title, framepointtype.BottomLeft, 0f, -0.0015f);
      for (var i = 0; i < MaxRows; i++)
      {
        _left.Add(new TextFrame("TrackerLeft", _box, 0, 110 + i) { Text = "", Visible = false });
        _right.Add(new TextFrame("TrackerRight", _box, 0, 130 + i) { Text = "", Visible = false });
        _left[i].IgnoreMouse();
        _right[i].IgnoreMouse();
      }

      for (var i = 0; i < _clicks.Count; i++)
      {
        BuildButton(i);
      }

      Refresh();
    }

    private static void BuildButton(int i)
    {
      var b = new Button("ScriptDialogButton", _box, 2, 150 + i)
      {
        Width = (Width - 2f * Pad) / 2f,
        Height = 0.021f,
        Visible = false,
        OnClick = p => OnButton(p, i)
      };
      b.SetPoint(framepointtype.BottomLeft, _box, framepointtype.BottomLeft, Pad + i * (Width - 2f * Pad) / 2f, 0.006f);
      _buttons.Add(b);
    }

    private static void OnButton(player p, int i)
    {
      if (GetLocalPlayer() == p)
      {
        _buttons[i].ReleaseFocus();
      }

      if (p == _buttonsFor)
      {
        AiApi.Safe("tracker button", _clicks[i]);
      }
    }

    internal static void SetButtonText(int i, string text)
    {
      if (i < _buttonTexts.Count)
      {
        _buttonTexts[i] = text;
      }
    }

    internal static void SetSingleWideButton(bool singleWide)
    {
      _singleWideButton = singleWide;
      Refresh();
    }

    private static void OnToggle(player p)
    {
      var pid = GetPlayerId(p);
      _closed[pid] = !_closed[pid];
      if (GetLocalPlayer() == p)
      {
        _toggle.ReleaseFocus();
        Draw(pid);
      }
    }

    private static void Refresh()
    {
      if (_box == null)
      {
        return;
      }

      for (var pid = 0; pid < 24; pid++)
      {
        var p = Player(pid);
        if (GetPlayerController(p) != MAP_CONTROL_USER || GetPlayerSlotState(p) != PLAYER_SLOT_STATE_PLAYING)
        {
          continue;
        }

        var lines = new TrackerLines();
        for (var i = 0; i < _providers.Count; i++)
        {
          _providers[i](p, lines);
        }

        if (GetLocalPlayer() == p)
        {
          _shown = lines;
          Draw(pid);
        }
      }
    }

    // ---- local from here on: only positions, texts and visibility -----------------------------------------------------------

    private static void Draw(int pid)
    {
      // 0.89.5: stay hidden during the 60s pre-game countdown ("Game starts in:") so we never overlap pre-game UI.
      var any = GameTimeManager.Turn >= 1 && _shown != null && _shown.Left.Count > 0;
      _title.Visible = any;
      _toggle.Visible = any;
      _box.Visible = any && !_closed[pid];
      if (!any)
      {
        return;
      }

      Place();
      _titleText.Text = _shown.Title;
      _toggle.Text = _closed[pid] ? "+" : "-";
      var y = -Pad;
      for (var i = 0; i < MaxRows; i++)
      {
        var used = i < _shown.Left.Count;
        _left[i].Visible = used;
        _right[i].Visible = used && _shown.Right[i] != "";
        if (!used)
        {
          continue;
        }

        var h = RowHeight * _shown.Rows[i];
        Lay(_left[i], y, h, _shown.Left[i]);
        Lay(_right[i], y, h, _shown.Right[i]);
        y -= h;
      }

      var withButtons = _buttons.Count > 0 && GetLocalPlayer() == _buttonsFor;
      var fullW = Width - 2f * Pad;
      for (var i = 0; i < _buttons.Count; i++)
      {
        var show = withButtons && (!_singleWideButton || i == 0);
        _buttons[i].Visible = show;
        if (show)
        {
          _buttons[i].Width = _singleWideButton ? fullW : fullW / 2f;
          _buttons[i].Text = _buttonTexts[i];
        }
      }

      _box.Height = Pad - y + (withButtons ? 0.024f : 0f);
    }

    private static void Lay(TextFrame f, float y, float height, string text)
    {
      f.Width = Width - 2f * Pad;
      f.Height = height;
      f.SetPoint(framepointtype.TopLeft, _box, framepointtype.TopLeft, Pad, y);
      f.Text = text;
    }

    // The scoreboard hangs on the edge of the SCREEN, frames like this one live in the 4:3 middle of it (x 0 to 0.8): where
    // its left edge is depends on the shape of the window.
    private static void Place()
    {
      var w = BlzGetLocalClientWidth();
      var h = BlzGetLocalClientHeight();
      var side = w > 0 && h > 0 ? (0.6f * w / h - 0.8f) / 2f : 0.1333f;
      var right = 0.8f + (side > 0f ? side : 0f) - ScoreboardWidth - 0.004f;
      right = right > 0.798f ? 0.798f : right;
      if (right != _right0)
      {
        _right0 = right;
        _title.ClearAllPoints();
        _title.SetAbsPoint(framepointtype.TopLeft, right - Width, Top);
        _title.ReapplySize(); // 0.89.5: ClearAllPoints wipes size to (0,0) in WC3 Reforged
        _titleText.ClearAllPoints();
        _titleText.SetPoint(framepointtype.TopLeft, _title, framepointtype.TopLeft, 0f, 0f);
        _titleText.SetPoint(framepointtype.BottomRight, _title, framepointtype.BottomRight, 0f, 0f);
        _toggle.ClearAllPoints();
        _toggle.SetPoint(framepointtype.TopLeft, _title, framepointtype.TopRight, -0.001f, 0f);
        _toggle.ReapplySize();
        _box.ClearAllPoints();
        _box.SetPoint(framepointtype.TopLeft, _title, framepointtype.BottomLeft, 0f, -0.0015f);
        _box.ReapplySize();
      }
    }
  }
}
