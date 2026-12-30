using System;
using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.UserInterface.Books.Core;
using MacroTools.UserInterface.Frames;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.89.4: 3rd upper-bar special menu ("Briefing") anchored under Allies (F11), matching Artifacts (F7) and Powers.
  // Reuses SpecialMenuManager + ArtifactMenuBackdrop / ArtifactItemBox (zero BoxedText frames, zero HUD overlap).
  // Sync: one BriefingBook is created identically on every client; providers run for every human player; only
  // LauncherButton visibility, open state, page index and card texts are local.
  internal static class TrackerPanel
  {
    internal const int CardsPerPage = 3;
    private const int MaxLinesPerCard = 4;
    internal const float BookWidth = 0.38f;
    internal const float BookHeight = 0.42f;
    internal const float CardWidth = 0.345f;
    internal const float CardHeight = 0.092f;

    private static List<Action<player, TrackerLines>> _providers = new();
    internal static List<Action> _clicks = new();
    internal static List<string> _buttonTexts = new();
    internal static player _buttonsFor;
    internal static bool _singleWideButton;

    private static BriefingBook _book;
    internal static string _localTitle = "Briefing";
    internal static List<string> _secTitles = new();
    internal static List<string> _secBodies = new();
    internal static int _pageIndex;

    internal static void Setup()
    {
      // Register after BookSetup / SpecialMenuManager has loaded ArtifactSystem.toc and framedef.toc
      var t = CreateTimer();
      TimerStart(t, 2.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("briefing init", Build);
      });
      AiApi.Every("realm tracker", 2f, Refresh);
    }

    internal static void Add(Action<player, TrackerLines> provider) => _providers.Add(provider);

    // Up to two action buttons along the bottom of the Briefing window, visible only for one player (Brann).
    internal static void AddButton(player owner, string text, Action run)
    {
      _buttonsFor = owner;
      _clicks.Add(run);
      _buttonTexts.Add(text);
      if (_book != null)
      {
        _book.EnsureActionButtons();
      }
    }

    internal static void SetButtonText(int i, string text)
    {
      if (i >= 0 && i < _buttonTexts.Count)
      {
        _buttonTexts[i] = text;
      }
    }

    internal static void SetSingleWideButton(bool singleWide)
    {
      _singleWideButton = singleWide;
      Refresh();
    }

    private static void Build()
    {
      if (_book != null)
      {
        return;
      }

      _book = new BriefingBook();
      SpecialMenuManager.Register(_book);
      if (_book.LauncherButton != null)
      {
        _book.LauncherButton.Visible = false;
      }

      _book.EnsureActionButtons();
      Refresh();
    }

    private static void Refresh()
    {
      if (_book == null)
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
          BuildSections(lines);
          _book.RenderLocal();
        }
      }
    }

    private static void BuildSections(TrackerLines lines)
    {
      _localTitle = lines.Title != null && lines.Title != "" && lines.Title != "Realm Tracker"
        ? lines.Title
        : "Briefing";
      _secTitles.Clear();
      _secBodies.Clear();

      if (lines.Left.Count == 0)
      {
        return;
      }

      var curTitle = _localTitle;
      var curBody = "";
      var curLines = 0;

      for (var i = 0; i < lines.Left.Count; i++)
      {
        var left = lines.Left[i];
        var right = lines.Right[i];
        var isHead = right == "" && StringLength(left) >= 12
                     && SubString(left, 0, 10) == "|cffffcc00"
                     && SubString(left, StringLength(left) - 2, StringLength(left)) == "|r";

        if (isHead)
        {
          if (curLines > 0)
          {
            _secTitles.Add(curTitle);
            _secBodies.Add(curBody);
            curBody = "";
            curLines = 0;
          }

          curTitle = SubString(left, 10, StringLength(left) - 2);
          continue;
        }

        var rowText = right != "" ? left + ": |cffffcc00" + right + "|r" : left;
        var rowWeight = lines.Rows[i] > 0 ? lines.Rows[i] : 1;
        if (curLines > 0 && curLines + rowWeight > MaxLinesPerCard)
        {
          _secTitles.Add(curTitle);
          _secBodies.Add(curBody);
          curBody = "";
          curLines = 0;
        }

        curBody = curLines == 0 ? rowText : curBody + "|n" + rowText;
        curLines += rowWeight;
      }

      if (curLines > 0)
      {
        _secTitles.Add(curTitle);
        _secBodies.Add(curBody);
      }
    }

    private sealed class BriefingBook : Frame, ISpecialMenu
    {
      private readonly TextFrame _header;
      private readonly TextFrame _pageLabel;
      private readonly Button _exitBtn;
      private readonly Button _prevBtn;
      private readonly Button _nextBtn;
      private readonly Frame[] _cards = new Frame[CardsPerPage];
      private readonly TextFrame[] _cardTitles = new TextFrame[CardsPerPage];
      private readonly TextFrame[] _cardBodies = new TextFrame[CardsPerPage];
      private readonly List<Button> _actionBtns = new();
      private bool _isOpen;

      public framehandle LauncherParent { get; }
      public string Title { get; }
      public Button LauncherButton { get; set; }

      internal BriefingBook() : base("ArtifactMenuBackdrop", originframetype.GameUI.GetOriginFrame(0), 0)
      {
        Width = TrackerPanel.BookWidth;
        Height = TrackerPanel.BookHeight;
        Visible = false;
        SetAbsPoint(framepointtype.Center, 0.40f, 0.35f);

        LauncherParent = framehandle.Get("UpperButtonBarAlliesButton", 0);
        Title = "Briefing";

        _header = new TextFrame("ArtifactMenuTitle", this, 0) { Text = "Briefing" };
        _header.SetPoint(framepointtype.Center, this, framepointtype.Top, 0f, -0.025f);
        AddFrame(_header);

        _pageLabel = new TextFrame("ArtifactMenuTitle", this, 0) { Text = "", Visible = false };
        _pageLabel.SetPoint(framepointtype.Center, this, framepointtype.TopRight, -0.068f, -0.025f);
        AddFrame(_pageLabel);

        _exitBtn = new Button("ScriptDialogButton", this, 0)
        {
          Width = 0.03f,
          Height = 0.03f,
          Text = "×",
          OnClick = Exit
        };
        _exitBtn.SetPoint(framepointtype.Center, this, framepointtype.TopRight, -0.015f, -0.015f);
        AddFrame(_exitBtn);

        _prevBtn = new Button("ScriptDialogButton", this, 0)
        {
          Width = 0.075f,
          Height = 0.030f,
          Text = "Prev",
          Visible = false,
          OnClick = OnPrev
        };
        _prevBtn.SetPoint(framepointtype.BottomLeft, this, framepointtype.BottomLeft, 0.018f, 0.014f);
        AddFrame(_prevBtn);

        _nextBtn = new Button("ScriptDialogButton", this, 0)
        {
          Width = 0.075f,
          Height = 0.030f,
          Text = "Next",
          Visible = false,
          OnClick = OnNext
        };
        _nextBtn.SetPoint(framepointtype.BottomRight, this, framepointtype.BottomRight, -0.018f, 0.014f);
        AddFrame(_nextBtn);

        for (var i = 0; i < TrackerPanel.CardsPerPage; i++)
        {
          var card = new Frame("ArtifactItemBox", this, 0)
          {
            Width = TrackerPanel.CardWidth,
            Height = TrackerPanel.CardHeight,
            Visible = false
          };
          card.SetPoint(framepointtype.Top, this, framepointtype.Top, 0f, -0.052f - i * 0.098f);
          AddFrame(card);
          _cards[i] = card;

          var ct = new TextFrame("ArtifactItemTitle", card, 0)
          {
            Width = TrackerPanel.CardWidth - 0.024f,
            Height = 0.018f,
            Text = ""
          };
          ct.SetPoint(framepointtype.Top, card, framepointtype.Top, 0f, -0.008f);
          ct.IgnoreMouse();
          card.AddFrame(ct);
          _cardTitles[i] = ct;

          var cb = new TextFrame("ArtifactItemOwnerText", card, 0) { Text = "" };
          cb.SetPoint(framepointtype.TopLeft, card, framepointtype.TopLeft, 0.014f, -0.024f);
          cb.SetPoint(framepointtype.BottomRight, card, framepointtype.BottomRight, -0.014f, 0.008f);
          cb.IgnoreMouse();
          card.AddFrame(cb);
          _cardBodies[i] = cb;
        }

        var esc = trigger.Create();
        esc.RegisterSharedKeyEvent(oskeytype.Escape, @event.PlayerMetaKey, false);
        esc.AddAction(() =>
        {
          if (@event.Player == player.LocalPlayer && _isOpen)
          {
            Exit(player.LocalPlayer);
          }
        });
      }

      internal void EnsureActionButtons()
      {
        while (_actionBtns.Count < TrackerPanel._clicks.Count)
        {
          var idx = _actionBtns.Count;
          var btn = new Button("ScriptDialogButton", this, 0)
          {
            Width = 0.145f,
            Height = 0.028f,
            Text = idx < TrackerPanel._buttonTexts.Count ? TrackerPanel._buttonTexts[idx] : "",
            Visible = false,
            OnClick = p => OnActionClick(p, idx)
          };
          btn.SetPoint(framepointtype.Bottom, this, framepointtype.Bottom, idx == 0 ? -0.075f : 0.075f, 0.014f);
          AddFrame(btn);
          _actionBtns.Add(btn);
        }
      }

      public void Open(player triggerPlayer)
      {
        if (triggerPlayer != player.LocalPlayer)
        {
          return;
        }

        _isOpen = true;
        TrackerPanel._pageIndex = 0;
        Visible = true;
        if (LauncherButton != null)
        {
          LauncherButton.Visible = false;
        }

        RenderLocal();
      }

      private void Exit(player triggerPlayer)
      {
        if (triggerPlayer != player.LocalPlayer || !_isOpen)
        {
          return;
        }

        _isOpen = false;
        Visible = false;
        _exitBtn.ReleaseFocus();
        if (LauncherButton != null)
        {
          LauncherButton.Visible = TrackerPanel._secTitles.Count > 0;
        }
      }

      private void OnPrev(player triggerPlayer)
      {
        if (triggerPlayer != player.LocalPlayer)
        {
          return;
        }

        _prevBtn.ReleaseFocus();
        if (TrackerPanel._pageIndex > 0)
        {
          TrackerPanel._pageIndex--;
          RenderLocal();
        }
      }

      private void OnNext(player triggerPlayer)
      {
        if (triggerPlayer != player.LocalPlayer)
        {
          return;
        }

        _nextBtn.ReleaseFocus();
        var pages = TotalPages();
        if (TrackerPanel._pageIndex + 1 < pages)
        {
          TrackerPanel._pageIndex++;
          RenderLocal();
        }
      }

      private void OnActionClick(player triggerPlayer, int idx)
      {
        if (triggerPlayer == player.LocalPlayer)
        {
          if (idx >= 0 && idx < _actionBtns.Count)
          {
            _actionBtns[idx].ReleaseFocus();
          }

          Exit(triggerPlayer);
        }

        if (triggerPlayer == TrackerPanel._buttonsFor && idx >= 0 && idx < TrackerPanel._clicks.Count)
        {
          AiApi.Safe("briefing button", TrackerPanel._clicks[idx]);
        }
      }

      private int TotalPages()
      {
        var count = TrackerPanel._secTitles.Count;
        return count <= 0 ? 1 : (count + TrackerPanel.CardsPerPage - 1) / TrackerPanel.CardsPerPage;
      }

      internal void RenderLocal()
      {
        var hasAny = TrackerPanel._secTitles.Count > 0;
        if (LauncherButton != null)
        {
          LauncherButton.Visible = !_isOpen && hasAny;
        }

        if (!_isOpen)
        {
          return;
        }

        if (!hasAny)
        {
          _isOpen = false;
          Visible = false;
          return;
        }

        var pages = TotalPages();
        if (TrackerPanel._pageIndex >= pages)
        {
          TrackerPanel._pageIndex = pages - 1;
        }

        _header.Text = TrackerPanel._localTitle;
        _pageLabel.Visible = pages > 1;
        if (pages > 1)
        {
          _pageLabel.Text = I2S(TrackerPanel._pageIndex + 1) + " / " + I2S(pages);
        }

        _prevBtn.Visible = TrackerPanel._pageIndex > 0;
        _nextBtn.Visible = TrackerPanel._pageIndex + 1 < pages;

        var start = TrackerPanel._pageIndex * TrackerPanel.CardsPerPage;
        for (var i = 0; i < TrackerPanel.CardsPerPage; i++)
        {
          var idx = start + i;
          var used = idx < TrackerPanel._secTitles.Count;
          _cards[i].Visible = used;
          if (used)
          {
            _cardTitles[i].Text = TrackerPanel._secTitles[idx];
            _cardBodies[i].Text = TrackerPanel._secBodies[idx];
          }
        }

        var showBtns = _actionBtns.Count > 0 && GetLocalPlayer() == TrackerPanel._buttonsFor;
        for (var i = 0; i < _actionBtns.Count; i++)
        {
          var show = showBtns && (!TrackerPanel._singleWideButton || i == 0);
          _actionBtns[i].Visible = show;
          if (show)
          {
            _actionBtns[i].Width = TrackerPanel._singleWideButton ? 0.18f : 0.105f;
            _actionBtns[i].SetPoint(framepointtype.Bottom, this, framepointtype.Bottom,
              TrackerPanel._singleWideButton ? 0f : (i == 0 ? -0.056f : 0.056f), 0.014f);
            if (i < TrackerPanel._buttonTexts.Count)
            {
              _actionBtns[i].Text = TrackerPanel._buttonTexts[i];
            }
          }
        }
      }
    }
  }
}
