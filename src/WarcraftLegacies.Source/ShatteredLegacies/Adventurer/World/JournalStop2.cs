using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: Stop 2 Journal Chapters (BRANN_PLAN.md 13.6, 17.4, step 3 & 4):
  // - J2: The Two Halves of the Staff (turn 3+, Badlands & Loch Modan -> Ironaya B1 -> 500 XP)
  // - J3: The Tinker's Distress Call (turn 6+, rescue Springspindle Fizzlegear N2 -> Gadgetzan, 500 XP)
  // - J4: Across the Great Sea (turn 9+, 2 Kalimdor digs + 1 Kalimdor workshop -> 700 XP, 3 Favor)
  internal static class JournalStop2
  {
    internal static bool J2Started;
    internal static bool J2Completed;
    internal static bool J3Started;
    internal static bool J3Completed;
    internal static bool SpringspindleRescued;
    internal static bool J4Started;
    internal static bool J4Completed;
    internal static int KalimdorDigs;
    internal static bool KalimdorWorkshopVisited;

    private static Npc _springspindle;
    private static AiRepeat _turnTask;

    internal static void Setup()
    {
      if (_turnTask != null || !AdventurerState.IsHuman)
      {
        return;
      }

      _turnTask = AiApi.Every("brann journal2", 10f, Tick);
    }

    internal static void Stop()
    {
      _turnTask?.Stop();
      _turnTask = null;
      if (_springspindle != null)
      {
        NpcManager.Remove(_springspindle);
        _springspindle = null;
      }
    }

    private static void Tick()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var turn = GameTimeManager.Turn;
      if (!J2Started && turn >= 3)
      {
        J2Started = true;
        Tell.PlayKey(AdventurerState.Owner, "j2.open");
      }

      if (!J3Started && turn >= 6)
      {
        J3Started = true;
        Tell.PlayKey(AdventurerState.Owner, "j3.open");
      }

      if (!J4Started && turn >= 9)
      {
        J4Started = true;
        Tell.PlayKey(AdventurerState.Owner, "j4.open");
      }
    }

    internal static void NoteIronayaDefeated()
    {
      if (J2Completed || !AdventurerState.IsHuman)
      {
        return;
      }

      J2Started = true;
      J2Completed = true;
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 500, true);
      }

      Tell.PlayKey(AdventurerState.Owner, "j2.done");
    }

    internal static void UnlockSpringspindle()
    {
      if (SpringspindleRescued || !AdventurerState.IsHuman)
      {
        return;
      }

      SpringspindleRescued = true;
      J3Started = true;
      J3Completed = true;
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 500, true);
      }

      AdventurerConfig.EnsureIds();
      _springspindle = NpcManager.Spawn(
        "n2",
        "Springspindle Fizzlegear",
        AdventurerConfig.SpringspindleUnitId,
        -8800f,
        -13376f,
        "n2.gadgetzan",
        true,
        null,
        null);

      Tell.PlayKey(AdventurerState.Owner, "j3.done");
    }

    internal static void NoteKalimdorDig(string siteName)
    {
      if (!J4Started || J4Completed)
      {
        return;
      }

      if (IsKalimdorSite(siteName))
      {
        KalimdorDigs++;
        CheckJ4();
      }
    }

    internal static void NoteKalimdorWorkshop(string workshopName)
    {
      if (!J4Started || J4Completed)
      {
        return;
      }

      if (workshopName == "Gadgetzan" || workshopName == "Theramore"
          || workshopName == "Thunder Bluff" || workshopName == "Everlook")
      {
        KalimdorWorkshopVisited = true;
        CheckJ4();
      }
    }

    private static void CheckJ4()
    {
      if (J4Completed || KalimdorDigs < 2 || !KalimdorWorkshopVisited)
      {
        return;
      }

      J4Completed = true;
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 700, true);
      }

      Favor.Add(3, "Journal J4");
      Tell.PlayKey(AdventurerState.Owner, "j4.done");
    }

    private static bool IsKalimdorSite(string name)
    {
      return name == "Eldarath" || name == "Winterspring" || name == "Darkshore"
             || name == "Stonetalon" || name == "Desolace" || name == "Barrens"
             || name == "Dire Maul" || name == "Zul'Farrak" || name == "Tanaris"
             || name == "Uldum" || name == "Silithus";
    }

    internal static void ResetForTest()
    {
      Stop();
      J2Started = false;
      J2Completed = false;
      J3Started = false;
      J3Completed = false;
      SpringspindleRescued = false;
      J4Started = false;
      J4Completed = false;
      KalimdorDigs = 0;
      KalimdorWorkshopVisited = false;
    }
  }
}
