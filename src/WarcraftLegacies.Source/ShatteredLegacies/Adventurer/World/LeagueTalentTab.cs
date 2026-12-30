using MacroTools.UserInterface.Frames;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.2: Talents tab inside LeaguePanel (works in both --variant classic and --variant patch3,
  // sharing the exact same BrannTalents state & effects as the native Patch 3.0 Talent window).
  // Kept in its own class to stay well within CSharp.lua local limits (LESSONS 7).
  internal static class LeagueTalentTab
  {
    private static TextFrame[] _rowLbl = new TextFrame[BrannTalentDefs.Rows];
    private static Button[] _btns = new Button[BrannTalentDefs.Count];
    private static TextFrame _info;
    private static int _selectedIdx = -1;

    internal static void Build(Frame root)
    {
      for (var r = 0; r < BrannTalentDefs.Rows; r++)
      {
        var y = -0.028f - r * 0.039f;
        var lbl = new TextFrame("ArtifactItemOwnerText", root, 0, 300 + r) { Width = 0.374f, Height = 0.013f, Text = "", Visible = false };
        lbl.SetPoint(framepointtype.TopLeft, root, framepointtype.TopLeft, 0.008f, y);
        lbl.IgnoreMouse();
        _rowLbl[r] = lbl;

        for (var c = 0; c < BrannTalentDefs.Cols; c++)
        {
          var idx = r * BrannTalentDefs.Cols + c;
          var row = r;
          var col = c;
          var b = new Button("ScriptDialogButton", root, 0, 310 + idx)
          {
            Width = 0.122f,
            Height = 0.022f,
            Text = BrannTalentDefs.Names[idx],
            Visible = false,
            OnClick = p => OnTalentClick(p, row, col)
          };
          b.SetPoint(framepointtype.TopLeft, root, framepointtype.TopLeft, 0.008f + c * 0.125f, y - 0.014f);
          _btns[idx] = b;
        }
      }

      _info = new TextFrame("ArtifactItemOwnerText", root, 0, 350) { Width = 0.374f, Height = 0.048f, Text = "", Visible = false };
      _info.SetPoint(framepointtype.TopLeft, root, framepointtype.TopLeft, 0.008f, -0.266f);
      _info.IgnoreMouse();
    }

    internal static void ReleaseFocus()
    {
      for (var i = 0; i < _btns.Length; i++)
      {
        _btns[i]?.ReleaseFocus();
      }
    }

    internal static void SetVisible(bool show)
    {
      for (var r = 0; r < _rowLbl.Length; r++)
      {
        if (_rowLbl[r] != null) _rowLbl[r].Visible = show;
      }

      for (var i = 0; i < _btns.Length; i++)
      {
        if (_btns[i] != null) _btns[i].Visible = show;
      }

      if (_info != null) _info.Visible = show;
    }

    internal static void RefreshLocal()
    {
      var pts = BrannTalents.UnspentPoints();
      for (var r = 0; r < BrannTalentDefs.Rows; r++)
      {
        var unlocked = BrannTalents.IsRowUnlocked(r);
        var picked = BrannTalents.Chosen[r];
        var tag = picked >= 0 ? " |cff60ff60[Learned]|r"
          : unlocked ? (pts > 0 ? " |cffffcc00[Pick 1]|r" : " |cffaaaaaa[Unlocked]|r")
          : " |cff888888[Locked]|r";
        _rowLbl[r].Text = "|cffffcc00" + BrannTalentDefs.RowTitles[r] + "|r" + tag;

        for (var c = 0; c < BrannTalentDefs.Cols; c++)
        {
          var idx = r * BrannTalentDefs.Cols + c;
          var name = BrannTalentDefs.Names[idx];
          if (name.Length > 18) name = name.Substring(0, 17) + ".";

          if (picked == c)
          {
            _btns[idx].Text = "|cff60ff60* " + name + "|r";
          }
          else if (picked >= 0)
          {
            _btns[idx].Text = "|cff666666" + name + "|r";
          }
          else if (_selectedIdx == idx && unlocked && pts > 0)
          {
            _btns[idx].Text = "|cffffcc00> Learn!|r";
          }
          else if (unlocked && pts > 0)
          {
            _btns[idx].Text = "|cffffffff" + name + "|r";
          }
          else
          {
            _btns[idx].Text = "|cff999999" + name + "|r";
          }
        }
      }

      if (_selectedIdx >= 0 && _selectedIdx < BrannTalentDefs.Count)
      {
        var sr = _selectedIdx / BrannTalentDefs.Cols;
        var sc = _selectedIdx % BrannTalentDefs.Cols;
        var canLearn = BrannTalents.Chosen[sr] < 0 && BrannTalents.IsRowUnlocked(sr) && pts > 0;
        _info.Text = "|cffffcc00" + BrannTalentDefs.Names[_selectedIdx] + ":|r " + BrannTalentDefs.ShortTips[_selectedIdx]
                     + (canLearn ? "|n|cff60ff60Click the button again to learn.|r"
                       : BrannTalents.Chosen[sr] == sc ? "|n|cff60ff60Learned.|r" : "");
      }
      else
      {
        _info.Text = "|cffffcc00Points available: " + I2S(pts)
                     + "|r  (Relic Savant Rank " + I2S(AdventurerState.RelicSavantRank)
                     + "/4, auto at Lv 3/7/11/15)|nClick any talent to read it, click again to learn. Reset at Ironforge Smith (150g).";
      }
    }

    private static void OnTalentClick(player p, int row, int col)
    {
      if (GetLocalPlayer() == p)
      {
        ReleaseFocus();
      }

      if (p != AdventurerState.Owner)
      {
        return;
      }

      AiApi.Safe("league talent click", () =>
      {
        var idx = row * BrannTalentDefs.Cols + col;
        if (BrannTalents.Chosen[row] < 0 && BrannTalents.IsRowUnlocked(row)
            && BrannTalents.UnspentPoints() > 0 && _selectedIdx == idx)
        {
          BrannTalents.Pick(AdventurerState.Hero, row, col, true);
          _selectedIdx = -1;
        }
        else
        {
          _selectedIdx = idx;
          LeaguePanel.Refresh();
        }
      });
    }
  }
}
