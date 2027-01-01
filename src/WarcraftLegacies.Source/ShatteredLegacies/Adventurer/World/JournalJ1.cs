using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: Journal Chapter J1 -- "A Map with Holes in It".
  // Tutorial chapter started by Magellas (N1): one dig in Loch Modan, visit/use the Ironforge workshop, ride once.
  // Reward: 300 XP, 2 Favor, Excavator's Claw (IZj0).
  internal static class JournalJ1
  {
    internal static bool Started;
    internal static bool Completed;
    internal static bool DidLochModanDig;
    internal static bool DidWorkshop;
    internal static bool DidRide;

    private static JournalQuest _quest;

    internal static void EnsureStarted()
    {
      if (Started || !AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      Started = true;
      _quest = new JournalQuest("J1: A Map with Holes in It", Tell.GetText("j1.open"),
        "300 XP, 2 Favor, Excavator's Claw.",
        "Complete the dig in Loch Modan (Satchel [T] -> Survey [E], then Dig [R])",
        "Visit the League Smith in Ironforge",
        "Ride once with Satchel [T] -> Saddle Up [Z]");

      if (!Dig.HasActive)
      {
        Dig.StartDigBySiteName("Loch Modan");
      }
    }

    // the workshop offers this dig first while the chapter needs it
    internal static bool WantsLochModan => Started && !Completed && !DidLochModanDig;

    internal static void NoteDigCompleted(string siteName)
    {
      if (!Started || Completed || DidLochModanDig)
      {
        return;
      }

      if (siteName == "Loch Modan")
      {
        DidLochModanDig = true;
        _quest?.StepDone(0);
        Tell.Hint("Show your relic to the smith in Ironforge.");
        CheckDone();
      }
    }

    internal static void NoteIronforgeSmithVisited()
    {
      if (!Started || Completed || DidWorkshop || !DidLochModanDig)
      {
        return;
      }

      DidWorkshop = true;
      _quest?.StepDone(1);
      Tell.Hint("Try Explorer's Satchel [T] -> Saddle Up [Z] to ride at 400 speed.");
      CheckDone();
    }

    // Kept for callers that report visiting a workshop (does NOT auto-complete J1 step 2 on spawn!)
    internal static void NoteWorkshopVisited(string workshopName)
    {
      if (workshopName == "Ironforge" && DidLochModanDig)
      {
        NoteIronforgeSmithVisited();
      }
    }

    internal static void NoteMounted()
    {
      if (!Started || Completed || DidRide)
      {
        return;
      }

      DidRide = true;
      _quest?.StepDone(2);
      CheckDone();
    }

    private static void CheckDone()
    {
      if (!Started || Completed || !DidLochModanDig || !DidWorkshop || !DidRide)
      {
        return;
      }

      Completed = true;
      _quest?.Finish(Tell.GetText("j1.done"));

      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero))
      {
        AddHeroXP(hero, 300, true);
        UnitAddItemById(hero, AdventurerConfig.ClawItemId);
      }

      Favor.Add(2, "Journal J1");
      Tell.PlayKey(AdventurerState.Owner, "j1.done");
    }

    internal static void ResetForTest()
    {
      JournalQuest.Open.Clear();
      Started = false;
      Completed = false;
      DidLochModanDig = false;
      DidWorkshop = false;
      DidRide = false;
      _quest = null;
    }
  }
}
