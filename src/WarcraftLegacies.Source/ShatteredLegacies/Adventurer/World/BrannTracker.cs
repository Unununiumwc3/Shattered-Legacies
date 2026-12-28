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
      TrackerPanel.AddButton(AdventurerState.Owner, "Contracts", () => CommandButtons.OpenCard(ContractBoard.Building));
      TrackerPanel.AddButton(AdventurerState.Owner, "Office", () => CommandButtons.OpenCard(LeagueOffice.Building));
      AdventurerUtil.After(25f, "brann tracker hint", () => Tell.NoteBrann(
        "Top right is your tracker: what to do next, and two buttons for your Contract Board and your League Office."));
    }

    private static void Lines(player reader, TrackerLines lines)
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      if (reader == AdventurerState.Owner)
      {
        TrackerPanel.SetButtonText(0, "Contracts (" + I2S(ContractEngine.Posted.Count) + ")");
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
      lines.Pair("Favor", I2S(Favor.Get()) + " / " + I2S(AdventurerConfig.FavorCap));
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
