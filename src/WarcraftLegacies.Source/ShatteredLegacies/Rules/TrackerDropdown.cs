using System;
using System.Collections.Generic;
using MacroTools.UserInterface.Frames;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.88.1: Dedicated collapsible "Realm Trackers" dropdown box (native BlzFrame UI, top-right beside the scoreboard)
  // holding special faction/world trackers (Great Alliance Imperial Tax, Bilgewater Cartel oil/trade/goal, Satyrnaar
  // corrupted trees, etc.) so FactionMultiboard stays clean and never flickers when trackers appear or vanish.
  // All frames are created synchronously for every client; only local visibility toggles inside LocalPlayer (desync-safe).
  internal static class TrackerDropdown
  {
    private const float BarWidth = 0.155f;
    private const float BarHeight = 0.024f;
    private const float PanelWidth = 0.235f;
    private const float AnchorX = 0.625f;
    private const float AnchorY = 0.562f;

    private static readonly List<Func<string>> Providers = new();
    private static Button _toggle;
    private static Frame _panel;
    private static TextFrame _body;
    private static bool _built;
    private static bool _hasContent;
    private static readonly bool[] Expanded = new bool[24];

    internal static void Setup()
    {
      for (var i = 0; i < 24; i++)
      {
        Expanded[i] = true;
      }

      // Build after BookSetup / SpecialMenuManager has loaded ArtifactSystem.toc & framedef.toc
      var t = CreateTimer();
      TimerStart(t, 2.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("tracker dropdown init", BuildUi);
      });

      AiApi.Every("realm trackers", 2f, Refresh);
    }

    internal static void Add(Func<string> provider)
    {
      if (provider != null)
      {
        Providers.Add(provider);
      }
    }

    private static void BuildUi()
    {
      if (_built)
      {
        return;
      }

      _built = true;
      var gameUi = originframetype.GameUI.GetOriginFrame(0);
      _toggle = new Button("ScriptDialogButton", gameUi, 0)
      {
        Width = BarWidth,
        Height = BarHeight,
        Text = "|cffffcc00Realm Trackers|r [^]",
        Visible = false,
        OnClick = OnToggleClick,
      };
      _toggle.SetAbsPoint(framepointtype.TopRight, AnchorX, AnchorY);

      _panel = new Frame("ArtifactMenuBackdrop", gameUi, 0)
      {
        Width = PanelWidth,
        Height = 0.06f,
        Visible = false,
      };
      _panel.SetPoint(framepointtype.TopRight, _toggle, framepointtype.BottomRight, 0f, 0.002f);

      _body = new TextFrame("ArtifactItemOwnerText", _panel, 0)
      {
        Text = "",
      };
      _body.SetPoint(framepointtype.TopLeft, _panel, framepointtype.TopLeft, 0.012f, -0.010f);
      _body.SetPoint(framepointtype.BottomRight, _panel, framepointtype.BottomRight, -0.012f, 0.010f);

      Refresh();
    }

    private static void OnToggleClick(player triggerPlayer)
    {
      if (triggerPlayer == null)
      {
        return;
      }

      var pid = GetPlayerId(triggerPlayer);
      if (pid < 0 || pid >= 24)
      {
        return;
      }

      Expanded[pid] = !Expanded[pid];
      if (triggerPlayer == player.LocalPlayer)
      {
        ApplyLocalVisibility(pid);
      }
    }

    private static void Refresh()
    {
      if (!_built || _toggle == null || _panel == null || _body == null)
      {
        return;
      }

      var lines = new List<string>();
      for (var i = 0; i < Providers.Count; i++)
      {
        var line = Providers[i]();
        if (!string.IsNullOrEmpty(line))
        {
          lines.Add(line);
        }
      }

      _hasContent = lines.Count > 0;
      if (!_hasContent)
      {
        _toggle.Visible = false;
        _panel.Visible = false;
        return;
      }

      var combined = "";
      for (var i = 0; i < lines.Count; i++)
      {
        combined += (i > 0 ? "|n" : "") + lines[i];
      }

      _body.Text = combined;
      _panel.Height = 0.026f + 0.018f * lines.Count;

      var localPid = GetPlayerId(player.LocalPlayer);
      if (localPid >= 0 && localPid < 24)
      {
        ApplyLocalVisibility(localPid);
      }
    }

    private static void ApplyLocalVisibility(int localPid)
    {
      if (!_built || _toggle == null || _panel == null)
      {
        return;
      }

      _toggle.Visible = _hasContent;
      var open = _hasContent && Expanded[localPid];
      _panel.Visible = open;
      _toggle.Text = open ? "|cffffcc00Realm Trackers|r [^]" : "|cffffcc00Realm Trackers|r [v]";
    }
  }
}
