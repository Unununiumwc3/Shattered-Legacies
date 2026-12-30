using MacroTools.GameTime;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.2: Brann's tracker answers "what do I do now?": his jobs with the next step, the dig, the Journal, what waits on the
  // Contract Board -- and two buttons that open the board and the office from anywhere. A client reads what became of HIS
  // contract.
  internal static class BrannTracker
  {
    private static bool _ready;

    internal static void Setup()
    {
      if (_ready)
      {
        return;
      }

      _ready = true;
      ScoreboardLines.Add(Lines);
      TrackerPanel.AddButton(AdventurerState.Owner, "Explorers' League (0)", OnPrimaryButton);
      TrackerPanel.AddButton(AdventurerState.Owner, "Office", () => CommandButtons.OpenCard(LeagueOffice.Building));
      SyncButtons();
      AdventurerUtil.After(25f, "brann tracker hint", () => Tell.Hint(
        LeaguePanel.UseNewPanel
          ? "Top left under Allies is your Briefing button: click it for League status, or type -panel to open the desk directly."
          : "Top left under Allies is your Briefing button: what to do next, and buttons for your Contract Board and League Office."));
    }

    private static void OnPrimaryButton()
    {
      if (LeaguePanel.UseNewPanel)
      {
        LeaguePanel.Toggle();
      }
      else
      {
        CommandButtons.OpenCard(ContractBoard.Building);
      }
    }

    internal static void SyncButtons()
    {
      var n = ContractEngine.Posted.Count;
      TrackerPanel.SetButtonText(0, LeaguePanel.UseNewPanel
        ? "Explorers' League (" + I2S(n) + ")"
        : "Contracts (" + I2S(n) + ")");
      TrackerPanel.SetSingleWideButton(LeaguePanel.UseNewPanel && !Features.BrannEndGame);
    }

    private static void Lines(player reader, TrackerLines lines)
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      if (reader == AdventurerState.Owner)
      {
        var n = ContractEngine.Posted.Count;
        TrackerPanel.SetButtonText(0, LeaguePanel.UseNewPanel
          ? "Explorers' League (" + I2S(n) + ")"
          : "Contracts (" + I2S(n) + ")");
        ForBrann(lines);
      }
      else
      {
        ForClient(GetPlayerId(reader), lines);
      }
    }

    private static void ForBrann(TrackerLines lines)
    {
      lines.Title = "Explorers' League";
      var turnSec = R2I(GameTimeManager.TurnTimeRemaining);
      if (turnSec < 0) turnSec = 0;
      lines.Pair("Turn " + I2S(GameTimeManager.Turn), FormatClock(turnSec));
      if (Events.GreatAlliance.InTruce)
      {
        lines.Pair("Truce", FormatClock(R2I(Events.GreatAlliance.TruceSecondsLeft)));
      }

      lines.Pair("Favor", I2S(Favor.Get()) + " / " + I2S(AdventurerConfig.FavorCap));
      var pts = BrannTalents.UnspentPoints();
      if (pts > 0)
      {
        lines.Pair("|cffffcc00Talents|r", "|cff60ff60" + I2S(pts) + " point(s)|r");
      }
      if (AdventurerState.InTransit && Routes.TravelSecondsLeft > 0)
      {
        lines.Sentence("Travelling to " + Routes.TravelDestName + " (" + I2S(Routes.TravelSecondsLeft) + " s, Esc frees camera).");
      }

      if (AdventurerState.Reviving && Revival.SecondsLeft > 0)
      {
        lines.Sentence("You have fallen. You wake up in " + AdventurerState.LastWorkshopName + " in " + I2S(Revival.SecondsLeft) + " s.");
      }

      for (var i = 0; i < ContractEngine.Active.Count; i++)
      {
        var c = ContractEngine.Active[i];
        lines.Head(c.Def.Title);
        lines.Pair(AdventurerUtil.FactionName(c.ClientSlot), ContractBoard.Turns(c.DeadlineTurn - GameTimeManager.Turn));
        lines.Sentence(c.StepText);
      }

      var waiting = ContractBoard.MostUrgent();
      if (ContractEngine.Active.Count == 0)
      {
        lines.Head("Next");
        lines.Sentence(waiting != null ? "Take a contract. First to go: " + waiting.Def.Title + "."
          : Dig.HasActive ? "No contract is open. Do your dig." : "No contract is open. Start a dig at a workshop.");
      }

      if (Dig.HasActive)
      {
        lines.Pair("Dig", Anchors.SiteNames[Dig.SiteIndex]);
        lines.Sentence(Dig.SiteRevealed
          ? "Site active: " + Dig.TypeName(Dig.SiteType)
          : "Go to orange marker -> Satchel [T] -> Survey [E], then Dig [R].");
      }

      if (OddJobs.HasActive)
      {
        lines.Pair("Boundary stones", I2S(OddJobs.FoundStones) + " / " + I2S(OddJobs.TotalStones));
      }

      if (JournalQuest.Open.Count > 0 && ContractEngine.Active.Count < 2)
      {
        lines.Head(JournalQuest.Open[0].Title);
        lines.Sentence(JournalQuest.Open[0].NextStep());
      }

      if (Relics.TotalStock() + Loadout.CoreCount() > 0)
      {
        lines.Pair("Relics / boss cores", I2S(Relics.TotalStock()) + " / " + I2S(Loadout.CoreCount()));
      }
    }

    private static string FormatClock(int sec)
    {
      if (sec < 0) sec = 0;
      var m = sec / 60;
      var s = sec - m * 60;
      return I2S(m) + ":" + (s < 10 ? "0" : "") + I2S(s);
    }

    private static void ForClient(int pid, TrackerLines lines)
    {
      for (var i = 0; i < ContractEngine.Posted.Count; i++)
      {
        var c = ContractEngine.Posted[i];
        if (c.ClientSlot == pid)
        {
          lines.Head("Your contract: " + c.Def.Title);
          lines.Pair("On Brann's board", ContractBoard.Turns(ContractBoard.TurnsOpen(c)));
        }
      }

      for (var i = 0; i < ContractEngine.Active.Count; i++)
      {
        var c = ContractEngine.Active[i];
        if (c.ClientSlot == pid)
        {
          lines.Head("Your contract: " + c.Def.Title);
          lines.Pair("Brann works on it", ContractBoard.Turns(c.DeadlineTurn - GameTimeManager.Turn));
        }
      }
    }
  }
}
