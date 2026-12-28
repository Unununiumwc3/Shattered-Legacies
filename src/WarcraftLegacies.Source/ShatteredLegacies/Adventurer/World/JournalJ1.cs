using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: Journal Chapter J1 -- "A Map with Holes in It" (BRANN_PLAN.md 13.6, 17.4).
  // Tutorial chapter started by Magellas (N1): one dig in Loch Modan, visit/use the Ironforge workshop, ride once.
  // Reward: 300 XP, 2 Favor, Excavator's Claw (IZj0).
  internal static class JournalJ1
  {
    internal static bool Started;
    internal static bool Completed;
    internal static bool DidLochModanDig;
    internal static bool DidWorkshop;
    internal static bool DidRide;

    private static quest _quest;
    private static questitem _itemDig;
    private static questitem _itemShop;
    private static questitem _itemRide;

    internal static void EnsureStarted()
    {
      if (Started || !AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      Started = true;
      if (GetLocalPlayer() == AdventurerState.Owner)
      {
        _quest = quest.Create();
        _quest.SetTitle("J1: A Map with Holes in It");
        _quest.SetIcon(@"ReplaceableTextures\CommandButtons\BTNSpy.blp");
        _quest.IsRequired = true;
        _quest.SetDescription(Tell.GetText("j1.open")
          + "\n\n|cffffcc00Reward:|r 300 XP, 2 Favor, Excavator's Claw.");
        _itemDig = QuestCreateItem(_quest);
        QuestItemSetDescription(_itemDig, "Complete a dig in Loch Modan (use Survey [D])");
        _itemShop = QuestCreateItem(_quest);
        QuestItemSetDescription(_itemShop, "Visit the League Workshop in Ironforge");
        _itemRide = QuestCreateItem(_quest);
        QuestItemSetDescription(_itemRide, "Mount up with Saddle Up [F] or take a travel route");
      }

      if (HeroBag.IsPatch3)
      {
        Tell.PlayKey(AdventurerState.Owner, "bag.tip");
      }

      if (!Dig.HasActive)
      {
        Dig.StartDigBySiteName("Loch Modan");
      }
    }

    internal static void NoteDigCompleted(string siteName)
    {
      if (!Started || Completed || DidLochModanDig)
      {
        return;
      }

      if (siteName == "Loch Modan")
      {
        DidLochModanDig = true;
        if (_itemDig != null)
        {
          QuestItemSetCompleted(_itemDig, true);
        }

        CheckDone();
      }
    }

    internal static void NoteWorkshopVisited(string workshopName)
    {
      if (!Started || Completed || DidWorkshop)
      {
        return;
      }

      DidWorkshop = true;
      if (_itemShop != null)
      {
        QuestItemSetCompleted(_itemShop, true);
      }

      CheckDone();
    }

    internal static void NoteMounted()
    {
      if (!Started || Completed || DidRide)
      {
        return;
      }

      DidRide = true;
      if (_itemRide != null)
      {
        QuestItemSetCompleted(_itemRide, true);
      }

      CheckDone();
    }

    private static void CheckDone()
    {
      if (!Started || Completed || !DidLochModanDig || !DidWorkshop || !DidRide)
      {
        return;
      }

      Completed = true;
      if (_quest != null)
      {
        _quest.SetDescription(Tell.GetText("j1.done"));
        QuestSetCompleted(_quest, true);
      }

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
      Started = false;
      Completed = false;
      DidLochModanDig = false;
      DidWorkshop = false;
      DidRide = false;
      _quest = null;
      _itemDig = null;
      _itemShop = null;
      _itemRide = null;
    }
  }
}
