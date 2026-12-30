using System.Collections.Generic;
using MacroTools.Commands;
using MacroTools.GameTime;
using MacroTools.UserInterface.Frames;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.2 (Section 2): Explorers' League full left-side panel with live -panel switch against legacy buildings.
  // - Position: left side x 0.01..0.40, top 0.5336 (same as tracker), height 0.32 (above command card, 4:3 safe).
  // - All frames (~45) created ONCE on all clients after ArtifactSystem.toc loads; only text & visibility are local.
  // - Never selects units, never pauses, never moves camera except on explicit [Show] (which returns after 2 s).
  // - Closes on Tracker button, [x], or Esc (EVENT_PLAYER_END_CINEMATIC).
  internal static class LeaguePanel
  {
    internal const float LeftX = 0.01f;
    internal const float TopY = 0.5336f;
    internal const float PanelWidth = 0.39f;
    internal const float PanelHeight = 0.32f;
    private const int OffersPerPage = 5;

    internal static bool UseNewPanel = true;
    internal static bool IsOpen;
    internal static bool ShowTalentsTab;
    internal static int Page;
    internal static bool Built;

    private static bool _cmdRegistered;
    private static trigger _escTrig;
    private static AiRepeat _task;
    private static int _nextCtx = 200; // 0.89.5: unique createContext IDs so LeaguePanel never collides with TrackerPanel

    // Frames (all created identically on every client)
    private static Frame _root;
    private static TextFrame _header;
    private static Button _closeBtn;
    private static Button _mountBtn;
    private static Button _talentTabBtn;

    // 2 job rows
    private static TextFrame[] _jobL1 = new TextFrame[2];
    private static TextFrame[] _jobL2 = new TextFrame[2];
    private static Button[] _jobShow = new Button[2];
    private static Button[] _jobGiveUp = new Button[2];
    private static Button[] _choiceBtn = new Button[3];

    // Offers header + pager + 5 offer rows
    private static TextFrame _offerHead;
    private static Button _prevBtn;
    private static Button _nextBtn;
    private static TextFrame[] _offL1 = new TextFrame[OffersPerPage];
    private static TextFrame[] _offL2 = new TextFrame[OffersPerPage];
    private static Button[] _offAcc = new Button[OffersPerPage];
    private static int[] _offIds = new int[OffersPerPage];

    // Dig row + Oath footer
    private static TextFrame _digText;
    private static Button _digShow;
    private static Button _digGiveUp;
    private static TextFrame _oathText;
    private static Button _oathBtn;

    internal static void Setup()
    {
      UseNewPanel = Features.BrannPanel;
      if (!_cmdRegistered)
      {
        _cmdRegistered = true;
        CommandManager.Register(new PanelSwitchCommand());
      }

      if (_escTrig == null && AdventurerState.Owner != null)
      {
        _escTrig = CreateTrigger();
        TriggerRegisterPlayerEvent(_escTrig, AdventurerState.Owner, EVENT_PLAYER_END_CINEMATIC);
        TriggerAddAction(_escTrig, () =>
        {
          if (GetTriggerPlayer() == AdventurerState.Owner && IsOpen)
          {
            SetOpen(false);
          }
          else if (GetTriggerPlayer() == AdventurerState.Owner && Routes.Busy)
          {
            Routes.SkipCameraFollow();
          }
        });
      }

      // Build after SpecialMenuManager loads ArtifactSystem.toc (2.6 s)
      var t = CreateTimer();
      TimerStart(t, 2.6f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("league panel build", Build);
      });

      _task?.Stop();
      _task = AiApi.Every("brann league panel", 1f, Refresh);
    }

    internal static void Stop()
    {
      SetOpen(false);
      _task?.Stop();
      _task = null;
    }

    internal static void Toggle()
    {
      if (!UseNewPanel)
      {
        return;
      }

      SetOpen(!IsOpen);
    }

    internal static void SetOpen(bool open)
    {
      IsOpen = open && UseNewPanel;
      MapIcons.PanelOpen = IsOpen;
      if (_root != null && GetLocalPlayer() == AdventurerState.Owner)
      {
        _root.Visible = IsOpen;
      }

      Refresh();
      MapIcons.Refresh();
    }

    internal static void SwitchMode()
    {
      UseNewPanel = !UseNewPanel;
      if (!UseNewPanel && IsOpen)
      {
        SetOpen(false);
      }

      BrannTracker.SyncButtons();
      MapIcons.Refresh();
    }

    internal static void Build()
    {
      if (Built)
      {
        return;
      }

      Built = true;
      var ui = originframetype.GameUI.GetOriginFrame(0);
      _root = new Frame("ArtifactMenuBackdrop", ui, 10, _nextCtx++) { Width = PanelWidth, Height = PanelHeight, Visible = false };
      _root.SetAbsPoint(framepointtype.TopLeft, LeftX, TopY);
      _root.ReapplySize();

      _header = MakeText(_root, 0.008f, -0.006f, 0.195f, 0.015f);
      _talentTabBtn = MakeBtn(_root, 0.205f, -0.005f, 0.072f, 0.016f, "Talents", p => OnClick(p, ToggleTalentsTab));
      _mountBtn = MakeBtn(_root, 0.280f, -0.005f, 0.075f, 0.016f, "Ram", p => OnClick(p, LeagueDesk.ToggleMount));
      _closeBtn = MakeBtn(_root, 0.358f, -0.005f, 0.024f, 0.016f, "X", p => OnClick(p, () => SetOpen(false)));

      // 2 fixed Job rows
      for (var i = 0; i < 2; i++)
      {
        var idx = i;
        var y = -0.025f - i * 0.036f;
        _jobL1[i] = MakeText(_root, 0.008f, y, 0.374f, 0.014f);
        _jobL2[i] = MakeText(_root, 0.012f, y - 0.015f, 0.245f, 0.014f);
        _jobShow[i] = MakeBtn(_root, 0.262f, y - 0.015f, 0.052f, 0.016f, "Show", p => OnClick(p, () => LeagueDesk.ShowJob(idx)));
        _jobGiveUp[i] = MakeBtn(_root, 0.317f, y - 0.015f, 0.065f, 0.016f, "Give up", p => OnClick(p, () => LeagueDesk.ClickGiveUp(idx)));
      }

      // 3 inline Event choice buttons (also reused for 3 nearest revive workshops while dead)
      for (var i = 0; i < 3; i++)
      {
        var cIdx = i;
        _choiceBtn[i] = MakeBtn(_root, 0.012f + i * 0.123f, -0.042f, 0.120f, 0.017f, "Choice", p => OnClick(p, () => OnChoiceOrRevive(cIdx)));
      }

      // Offers header + pager
      _offerHead = MakeText(_root, 0.008f, -0.100f, 0.295f, 0.014f);
      _prevBtn = MakeBtn(_root, 0.315f, -0.099f, 0.030f, 0.016f, "<", p => OnClick(p, () => { if (Page > 0) Page--; Refresh(); MapIcons.Refresh(); }));
      _nextBtn = MakeBtn(_root, 0.350f, -0.099f, 0.030f, 0.016f, ">", p => OnClick(p, () => { Page++; Refresh(); MapIcons.Refresh(); }));

      // 5 Offer rows
      for (var i = 0; i < OffersPerPage; i++)
      {
        var row = i;
        var y = -0.118f - i * 0.030f;
        _offL1[i] = MakeText(_root, 0.008f, y, 0.374f, 0.013f);
        _offL2[i] = MakeText(_root, 0.012f, y - 0.013f, 0.295f, 0.013f);
        _offAcc[i] = MakeBtn(_root, 0.312f, y - 0.013f, 0.070f, 0.015f, "Accept", p => OnClick(p, () => AcceptRow(row)));
      }

      // Dig row
      _digText = MakeText(_root, 0.008f, -0.273f, 0.250f, 0.014f);
      _digShow = MakeBtn(_root, 0.262f, -0.272f, 0.052f, 0.016f, "Show", p => OnClick(p, LeagueDesk.ShowDigOrWorkshop));
      _digGiveUp = MakeBtn(_root, 0.317f, -0.272f, 0.065f, 0.016f, "Give up", p => OnClick(p, LeagueDesk.GiveUpDig));

      // Oath footer
      _oathText = MakeText(_root, 0.008f, -0.296f, 0.295f, 0.016f);
      _oathBtn = MakeBtn(_root, 0.308f, -0.295f, 0.074f, 0.017f, "Swear", p => OnClick(p, LeagueDesk.ClickSwearOath));

      LeagueTalentTab.Build(_root);
      Refresh();
    }

    internal static void ToggleTalentsTab()
    {
      ShowTalentsTab = !ShowTalentsTab;
      Refresh();
    }

    private static void SetBoardWidgetsVisible(bool show)
    {
      for (var i = 0; i < 2; i++)
      {
        _jobL1[i].Visible = show;
        _jobL2[i].Visible = show;
        if (!show)
        {
          _jobShow[i].Visible = false;
          _jobGiveUp[i].Visible = false;
        }
      }

      if (!show)
      {
        for (var k = 0; k < 3; k++) _choiceBtn[k].Visible = false;
      }

      _offerHead.Visible = show;
      if (!show)
      {
        _prevBtn.Visible = false;
        _nextBtn.Visible = false;
      }

      for (var i = 0; i < OffersPerPage; i++)
      {
        _offL1[i].Visible = show;
        _offL2[i].Visible = show;
        if (!show) _offAcc[i].Visible = false;
      }

      _digText.Visible = show;
      if (!show)
      {
        _digShow.Visible = false;
        _digGiveUp.Visible = false;
      }

      _oathText.Visible = show;
      if (!show) _oathBtn.Visible = false;
    }

    private static List<Workshops.WorkshopEntry> _revivePicks = new();

    private static void OnChoiceOrRevive(int idx)
    {
      if (EventContracts.OpenChoice() != null)
      {
        LeagueDesk.PickChoice(idx);
        return;
      }

      if (AdventurerState.Reviving && idx >= 0 && idx < _revivePicks.Count)
      {
        Workshops.SelectReviveHearth(_revivePicks[idx]);
        Refresh();
      }
    }

    private static void AcceptRow(int row)
    {
      if (row < 0 || row >= OffersPerPage || _offIds[row] <= 0)
      {
        return;
      }

      LeagueDesk.AcceptOffer(_offIds[row]);
    }

    private static TextFrame MakeText(Frame parent, float x, float y, float w, float h)
    {
      var t = new TextFrame("ArtifactItemOwnerText", parent, 0, _nextCtx++) { Width = w, Height = h, Text = "", Visible = true };
      t.SetPoint(framepointtype.TopLeft, parent, framepointtype.TopLeft, x, y);
      t.IgnoreMouse();
      return t;
    }

    private static Button MakeBtn(Frame parent, float x, float y, float w, float h, string text, OnClickAction onClick)
    {
      var b = new Button("ScriptDialogButton", parent, 0, _nextCtx++) { Width = w, Height = h, Text = text, Visible = true, OnClick = onClick };
      b.SetPoint(framepointtype.TopLeft, parent, framepointtype.TopLeft, x, y);
      return b;
    }

    private static void OnClick(player p, System.Action run)
    {
      if (GetLocalPlayer() == p)
      {
        ReleaseAllFocus();
      }

      if (p == AdventurerState.Owner)
      {
        AiApi.Safe("league panel click", run);
      }
    }

    private static void ReleaseAllFocus()
    {
      _closeBtn?.ReleaseFocus();
      _mountBtn?.ReleaseFocus();
      _talentTabBtn?.ReleaseFocus();
      LeagueTalentTab.ReleaseFocus();
      _prevBtn?.ReleaseFocus();
      _nextBtn?.ReleaseFocus();
      _digShow?.ReleaseFocus();
      _digGiveUp?.ReleaseFocus();
      _oathBtn?.ReleaseFocus();
      for (var i = 0; i < 2; i++)
      {
        _jobShow[i]?.ReleaseFocus();
        _jobGiveUp[i]?.ReleaseFocus();
      }

      for (var i = 0; i < 3; i++) _choiceBtn[i]?.ReleaseFocus();
      for (var i = 0; i < OffersPerPage; i++) _offAcc[i]?.ReleaseFocus();
    }

    internal static void Refresh()
    {
      if (!Built || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var offers = LeagueDesk.SortedOffers();
      var totalPages = (offers.Count + OffersPerPage - 1) / OffersPerPage;
      if (totalPages < 1) totalPages = 1;
      if (Page >= totalPages) Page = totalPages - 1;
      if (Page < 0) Page = 0;

      // Sync visible offer IDs for MapIcons (all clients compute identically!)
      MapIcons.VisibleOfferIds.Clear();
      var start = Page * OffersPerPage;
      for (var i = 0; i < OffersPerPage; i++)
      {
        var idx = start + i;
        var c = idx < offers.Count ? offers[idx] : null;
        _offIds[i] = c != null ? c.Id : 0;
        if (c != null)
        {
          MapIcons.VisibleOfferIds.Add(c.Id);
        }
      }

      // Sync revive picks & loyalty standings across ALL clients before local UI rendering (desync prevention!)
      Loyalty.SyncLastTeamNames();
      var choosing = EventContracts.OpenChoice();
      if (AdventurerState.Reviving && choosing == null)
      {
        var hx = AdventurerState.HasLastPos ? AdventurerState.LastPosX : AdventurerState.LastWorkshopX;
        var hy = AdventurerState.HasLastPos ? AdventurerState.LastPosY : AdventurerState.LastWorkshopY;
        _revivePicks = Workshops.NearestOpenList(hx, hy, 3);
      }
      else
      {
        _revivePicks.Clear();
      }

      // Local-only frame text & visibility updates for Brann
      if (GetLocalPlayer() != AdventurerState.Owner)
      {
        return;
      }

      _root.Visible = IsOpen;
      if (!IsOpen)
      {
        return;
      }

      var turn = GameTimeManager.Turn;
      var unspent = Brann.BrannTalents.UnspentPoints();
      var cores = Equipment.Loadout.CoreCount();
      _header.Text = "|cffffcc00Explorers' League|r F:" + I2S(Favor.Get()) + "/" + I2S(AdventurerConfig.FavorCap)
                     + (cores > 0 ? " C:" + I2S(cores) : "") + " T" + I2S(turn);
      _talentTabBtn.Text = ShowTalentsTab ? "Board"
        : (unspent > 0 ? "|cff60ff60Tal(" + I2S(unspent) + ")|r" : "Talents");
      _mountBtn.Visible = AdventurerState.GryphonUnlocked;
      _mountBtn.Text = AdventurerState.UseGryphonMount ? "Gryphon" : "Ram";

      if (ShowTalentsTab)
      {
        SetBoardWidgetsVisible(false);
        LeagueTalentTab.SetVisible(true);
        LeagueTalentTab.RefreshLocal();
        return;
      }

      LeagueTalentTab.SetVisible(false);
      SetBoardWidgetsVisible(true);

      // 2 fixed Job rows
      var choicesShown = false;
      for (var i = 0; i < 2; i++)
      {
        var c = i < ContractEngine.Active.Count ? ContractEngine.Active[i] : null;
        if (c == null)
        {
          _jobL1[i].Text = "|cff888888- free place for a job -|r";
          _jobL2[i].Text = "";
          _jobShow[i].Visible = false;
          _jobGiveUp[i].Visible = false;
          continue;
        }

        var col = i == 0 ? "|cff50c8ff" : "|cff5ae65a";
        var left = c.DeadlineTurn - turn;
        var timeCol = left <= 1 ? "|cffff4040" : "|cffffffff";
        _jobL1[i].Text = col + c.Def.Title + c.TwistSuffix() + "|r  " + LeagueDesk.ClientAndTeam(c.ClientSlot) + "  "
                         + timeCol + ContractBoard.Turns(left) + "|r";

        if (choosing == c)
        {
          choicesShown = true;
          var secs = R2I(c.StageAt - AdventurerState.Clock);
          if (secs < 0) secs = 0;
          _jobL2[i].Text = "";
          _jobShow[i].Visible = false;
          _jobGiveUp[i].Visible = false;
          var cnt = EventContracts.ChoiceCount(c);
          var cy = -0.040f - i * 0.036f;
          for (var k = 0; k < 3; k++)
          {
            _choiceBtn[k].Visible = k < cnt;
            if (k < cnt)
            {
              _choiceBtn[k].Width = 0.120f;
              _choiceBtn[k].ClearAllPoints();
              _choiceBtn[k].SetPoint(framepointtype.TopLeft, _root, framepointtype.TopLeft, 0.010f + k * 0.124f, cy);
              var txt = EventContracts.ChoiceText(c, k);
              if (txt.Length > 26) txt = txt.Substring(0, 26) + "..";
              _choiceBtn[k].Text = txt + " (" + I2S(secs) + "s)";
            }
          }
        }
        else
        {
          _jobL2[i].Text = c.StepText;
          _jobShow[i].Visible = true;
          _jobGiveUp[i].Visible = true;
          if (LeagueDesk.IsConfirmingGiveUp(c.Id))
          {
            _jobGiveUp[i].Text = ContractEngine.AbandonIsFree(c) ? "Sure? Free" : "Sure? -2F";
          }
          else
          {
            _jobGiveUp[i].Text = "Give up";
          }
        }
      }

      if (!choicesShown)
      {
        for (var k = 0; k < 3; k++) _choiceBtn[k].Visible = false;
      }

      // Offers section
      _offerHead.Text = offers.Count == 0
        ? "|cffaaaaaaNo work yet. The kingdoms begin to ask in turn 3|r"
        : "|cffffcc00WORK ON OFFER (" + I2S(offers.Count) + ")|r   " + I2S(Page + 1) + "/" + I2S(totalPages);
      _prevBtn.Visible = totalPages > 1;
      _nextBtn.Visible = totalPages > 1;

      var fullJobs = ContractEngine.Active.Count >= Locks.MaxActiveContracts;
      for (var i = 0; i < OffersPerPage; i++)
      {
        var idx = start + i;
        var c = idx < offers.Count ? offers[idx] : null;
        if (c == null)
        {
          _offL1[i].Text = "";
          _offL2[i].Text = "";
          _offAcc[i].Visible = false;
          continue;
        }

        var help = c.Def.Kind == ContractKind.Regional ? "|cffff5050! |r" : "";
        var openTurns = ContractBoard.TurnsOpen(c);
        var openCol = openTurns <= 1 ? "|cffff4040" : "|cffcccccc";
        _offL1[i].Text = help + "|cffffffff" + c.Def.Title + c.TwistSuffix() + "|r  " + LeagueDesk.ClientAndTeam(c.ClientSlot)
                         + "  " + openCol + ContractBoard.Turns(openTurns) + "|r";

        var size = c.Def.Size;
        var way = LeagueDesk.FormatRideWay(c.TargetX, c.TargetY);
        var needW = LeagueDesk.NeedsBeaconUnlearned(c.Def);
        var pay = I2S(c.BaseFee) + "g " + I2S(ContractSize.Favor(size)) + "F " + I2S(ContractSize.Xp(size)) + "xp";
        _offL2[i].Text = (needW ? "|cffffaa40needs Beacon (W)|r " : LeagueDesk.ShortTask(c) + "  ") + pay + "  " + way;

        _offAcc[i].Visible = true;
        _offAcc[i].Text = fullJobs ? "|cff888888two jobs|r" : "Accept";
      }

      // Dig row (or 3 nearest revive-destination buttons while Brann is dead & no Event choice is open)
      if (AdventurerState.Reviving && !choicesShown)
      {
        _digText.Text = "|cffffcc00REVIVE (" + I2S(Slot.Revival.SecondsLeft) + "s)|r " + AdventurerState.LastWorkshopName;
        _digShow.Visible = false;
        _digGiveUp.Visible = false;
        for (var k = 0; k < 3; k++)
        {
          _choiceBtn[k].Visible = k < _revivePicks.Count;
          if (k < _revivePicks.Count)
          {
            _choiceBtn[k].Width = 0.072f;
            _choiceBtn[k].ClearAllPoints();
            _choiceBtn[k].SetPoint(framepointtype.TopLeft, _root, framepointtype.TopLeft, 0.155f + k * 0.077f, -0.272f);
            _choiceBtn[k].ReapplySize();
            var n = _revivePicks[k].Name;
            if (n.Length > 10) n = n.Substring(0, 10);
            _choiceBtn[k].Text = _revivePicks[k].Name == AdventurerState.LastWorkshopName ? "|cff80ff80" + n + "|r" : n;
          }
        }
      }
      else if (Dig.HasActive)
      {
        _digText.Text = "|cffffa028DIG|r " + Dig.Describe();
        _digShow.Visible = true;
        _digGiveUp.Visible = true;
      }
      else
      {
        _digText.Text = "|cffaaaaaaDIG  No dig. Any workshop starts one|r";
        _digShow.Visible = true;
        _digGiveUp.Visible = false;
      }

      // Oath footer
      if (AdventurerState.SwornTeam != null)
      {
        _oathText.Text = "|cffffcc00THE OATH|r  Sworn to " + AdventurerState.SwornTeam.Name;
        _oathBtn.Visible = false;
      }
      else
      {
        var preview = Oath.PreviewTeam(out _);
        var pName = preview != null ? preview.Name : "Ironforge";
        _oathText.Text = "|cffffcc00OATH|r " + Loyalty.FormatStandingShort(3) + " -> " + LeagueDesk.ShortTeamName(pName);
        var canSwear = Oath.CanSwearManual(out var why);
        _oathBtn.Visible = Features.BrannOath;
        if (!canSwear)
        {
          _oathBtn.Text = "|cff888888" + why + "|r";
        }
        else
        {
          _oathBtn.Text = LeagueDesk.IsConfirmingOath() ? "Sure? Swear" : "Swear (x2)";
        }
      }
    }

    // Headless test accessors (for brann_sim)
    internal static int OfferRowId(int row) => row >= 0 && row < OffersPerPage ? _offIds[row] : 0;
    internal static void ClickAcceptForTest(int row) => AcceptRow(row);
    internal static void ClickGiveUpForTest(int slot) => LeagueDesk.ClickGiveUp(slot);

    private sealed class PanelSwitchCommand : Command
    {
      public override string CommandText => "panel";
      public override ExpectedParameterCount ExpectedParameterCount => new(0, 1);
      public override CommandType Type => CommandType.Normal;
      public override string Description => "Opens or closes the Explorers' League panel ('-panel buildings' switches to legacy buildings).";

      public override string Execute(player commandUser, params string[] parameters)
      {
        if (!AdventurerState.Active || commandUser != AdventurerState.Owner)
        {
          return "Only Brann's player can open the Explorers' League panel.";
        }

        if (parameters.Length > 0)
        {
          var arg = parameters[0].Trim().ToLower();
          if (arg == "buildings" || arg == "legacy" || arg == "switch")
          {
            LeaguePanel.SwitchMode();
            return LeaguePanel.UseNewPanel
              ? "Switched to the Explorers' League panel (type -panel or click the tracker button to open)."
              : "Switched to the legacy Contract Board & League Office buildings.";
          }
        }

        if (!LeaguePanel.UseNewPanel)
        {
          LeaguePanel.UseNewPanel = true;
          BrannTracker.SyncButtons();
        }

        LeaguePanel.SetOpen(!LeaguePanel.IsOpen);
        return LeaguePanel.IsOpen
          ? "Explorers' League panel opened (type -panel or press Esc to close)."
          : "Explorers' League panel closed.";
      }
    }
  }
}
