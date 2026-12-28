using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // Journal chapters of stop 2. 0.89.1: they can be played on their own and stand in F9.
  // - J2: The Two Halves of the Staff (turn 3+): a half in the Badlands, a half in Loch Modan, the vault of Uldaman, then
  //   Ironaya (B1) -> 500 XP. The contract DW-4 is the same work: whoever starts it first, both are done at once.
  // - J3: The Tinker's Distress Call (turn 6+): free Springspindle (N2) from the leper gnomes -> Gadgetzan, 500 XP
  // - J4: Across the Great Sea (turn 9+): 2 Kalimdor digs + 1 Kalimdor workshop -> 700 XP, 3 Favor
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
    internal static bool AlteracGryphonStarted;
    internal static bool AlteracGryphonDone;

    private const float CampX = 8000f;
    private const float CampY = -5650f;
    private const float AlteracPerchX = 11264f;
    private const float AlteracPerchY = 6208f;

    private static Npc _springspindle;
    private static AiRepeat _turnTask;
    private static AiRepeat _placeTask;
    private static JournalQuest _q2;
    private static JournalQuest _q3;
    private static JournalQuest _q4;
    private static JournalQuest _qGryphon;
    private static MarkSet _staff;  // the two halves
    private static MarkSet _vault;  // the door of Uldaman
    private static MarkSet _camp;   // J3
    private static MarkSet _perch;  // Alterac gryphon roost
    private static List<unit> _guards = new();

    internal static void Setup()
    {
      if (_turnTask != null || !AdventurerState.IsHuman)
      {
        return;
      }

      _turnTask = AiApi.Every("brann journal2", 10f, Tick);
      _placeTask = AiApi.Every("brann journal places", 1f, TickPlaces);
    }

    internal static void Stop()
    {
      _turnTask?.Stop();
      _turnTask = null;
      _placeTask?.Stop();
      _placeTask = null;
      _staff?.Remove();
      _staff = null;
      _vault?.Remove();
      _vault = null;
      _perch?.Remove();
      _perch = null;
      EndCamp();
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
        StartStaffHunt();
      }

      if (!AlteracGryphonStarted && !AlteracGryphonDone && !AdventurerState.GryphonUnlocked && turn >= 4)
      {
        StartAlteracGryphon();
      }

      if (!J3Started && turn >= 6)
      {
        StartDistressCall();
      }

      if (!J4Started && turn >= 9)
      {
        J4Started = true;
        _q4 = new JournalQuest("J4: Across the Great Sea", Tell.GetText("j4.open"), "700 XP, 3 Favor.",
          "Complete a dig in Kalimdor (a workshop over there offers one)", "Complete a second dig in Kalimdor",
          "Visit a League Workshop in Kalimdor (Theramore, Gadgetzan, Thunder Bluff or Everlook)");
        Tell.PlayKey(AdventurerState.Owner, "j4.open");
      }
    }

    // J2 at turn 3, or earlier because Ironforge pays for it (DW-4)
    internal static void StartStaffHunt()
    {
      if (J2Started || BossFrame.DefeatedCodes.Contains("B1"))
      {
        return;
      }

      J2Started = true;
      _q2 = new JournalQuest("J2: The Two Halves of the Staff", Tell.GetText("j2.open"), "500 XP and the core of Ironaya.",
        "Find both halves: Badlands and Loch Modan (blue symbols, 5 s each)",
        "Open the vault of Uldaman (5 s at the door, east of the Badlands)", "Beat Ironaya");
      Tell.PlayKey(AdventurerState.Owner, "j2.open");
      _staff = new MarkSet(5f);
      _staff.Add(16576f, -8192f, true);
      _staff.Add(15296f, -6784f, true);
    }

    private static void StartAlteracGryphon()
    {
      AlteracGryphonStarted = true;
      _qGryphon = new JournalQuest("Wings of Alterac",
        "Wildhammer outriders abandoned a mountain roost near Alterac. Reach the perch and claim a gryphon for the Explorers' League (also completes Ironforge's DW-7 contract if active).",
        "Unlocks Brann's flying Gryphon mount (Saddle Up [F]) and 400 XP.",
        "Visit the Wildhammer perch in Alterac Mountains (blue symbol, 5 s without taking damage)", "", "");
      _perch = new MarkSet(5f);
      _perch.Add(AlteracPerchX, AlteracPerchY, true);
    }

    internal static void NoteAlteracGryphonDone()
    {
      if (AlteracGryphonDone)
      {
        return;
      }

      AlteracGryphonStarted = true;
      AlteracGryphonDone = true;
      _perch?.Remove();
      _perch = null;
      _qGryphon?.Finish("The Wildhammer roost in Alterac is secured. Brann's Saddle Up [F] now calls a flying Gryphon!");
    }

    private static void StartDistressCall()
    {
      J3Started = true;
      if (SpringspindleRescued)
      {
        return;
      }

      _q3 = new JournalQuest("J3: The Tinker's Distress Call", Tell.GetText("j3.open"),
        "500 XP, Springspindle Fizzlegear at Gadgetzan.",
        "Free the engineer from the leper gnomes at Gnomeregan (blue symbol, 5 s, damage starts it again)", "", "");
      Tell.PlayKey(AdventurerState.Owner, "j3.open");
      _camp = new MarkSet(5f);
      _camp.Add(CampX, CampY, true);
    }

    private static void TickPlaces()
    {
      if (!AdventurerState.Active)
      {
        return;
      }

      if (_staff != null && _staff.Tick(1f))
      {
        Tell.NoteBrann("Half " + I2S(_staff.DoneCount) + " of 2 of the staff of prehistoria.");
        if (_staff.DoneCount >= 2)
        {
          _staff.Remove();
          _staff = null;
          _q2?.StepDone(0);
          Tell.PlayKey(AdventurerState.Owner, "j2.say");
          _vault = new MarkSet(5f);
          _vault.Add(17400f, -9216f, true);
          Tell.NoteBrann("The staff is whole. The door of Uldaman's vault is marked east of the Badlands.");
        }
      }

      if (_vault != null && _vault.Tick(1f))
      {
        _vault.Remove();
        _vault = null;
        _q2?.StepDone(1);
        BossesStop2.WakeIronaya();
      }

      if (_camp != null)
      {
        TickCamp();
      }

      if (_perch != null && _perch.Tick(1f))
      {
        NoteAlteracGryphonDone();
        if (AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          AddHeroXP(AdventurerState.Hero, 400, true);
        }

        Brann.SaddleUp.UnlockGryphon();
        for (var i = ContractEngine.Active.Count - 1; i >= 0; i--)
        {
          if (ContractEngine.Active[i].Def.Code == "DW-7")
          {
            ContractEngine.Complete(ContractEngine.Active[i]);
          }
        }
      }
    }

    // the guards appear when he comes near: a camp in Ironforge's backyard would be dead long before turn 6
    private static void TickCamp()
    {
      var hero = AdventurerState.Hero;
      if (_guards.Count == 0 && AdventurerUtil.IsAlive(hero)
          && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), CampX, CampY) <= 1400f * 1400f)
      {
        for (var i = 0; i < 5; i++)
        {
          var a = i * 1.256637f;
          _guards.Add(CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.InsurgentRaiderId,
            CampX + 170f * Cos(a), CampY + 170f * Sin(a), 270f));
        }
      }

      if (_guards.Count > 0 && _camp.Tick(1f))
      {
        Tell.PlayKey(AdventurerState.Owner, "j3.say");
        UnlockSpringspindle();
      }
    }

    private static void EndCamp()
    {
      _camp?.Remove();
      _camp = null;
      for (var i = 0; i < _guards.Count; i++)
      {
        if (AdventurerUtil.IsAlive(_guards[i]))
        {
          RemoveUnit(_guards[i]);
        }
      }

      _guards.Clear();
    }

    internal static void NoteIronayaDefeated()
    {
      if (J2Completed || !AdventurerState.IsHuman)
      {
        return;
      }

      J2Started = true;
      J2Completed = true;
      _staff?.Remove();
      _staff = null;
      _vault?.Remove();
      _vault = null;
      _q2?.Finish(Tell.GetText("j2.done"));
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 500, true);
      }

      Tell.PlayKey(AdventurerState.Owner, "j2.done");
    }

    // by J3 itself or by the contract OP-2 (B 11: the prisoners there are the same people)
    internal static void UnlockSpringspindle()
    {
      if (SpringspindleRescued || !AdventurerState.IsHuman)
      {
        return;
      }

      SpringspindleRescued = true;
      J3Started = true;
      J3Completed = true;
      EndCamp();
      _q3?.Finish(Tell.GetText("j3.done"));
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

    internal static bool WantsKalimdorDig => J4Started && !J4Completed && KalimdorDigs < 2;

    internal static void NoteKalimdorDig(string siteName)
    {
      if (!J4Started || J4Completed)
      {
        return;
      }

      if (KalimdorDigs < 2 && IsKalimdorSite(siteName))
      {
        KalimdorDigs++;
        _q4?.StepDone(KalimdorDigs - 1);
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
        _q4?.StepDone(2);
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
      _q4?.Finish(Tell.GetText("j4.done"));
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 700, true);
      }

      Favor.Add(3, "Journal J4");
      Tell.PlayKey(AdventurerState.Owner, "j4.done");
    }

    internal static bool IsKalimdorSite(string name)
    {
      return name == "Eldarath" || name == "Winterspring" || name == "Darkshore"
             || name == "Stonetalon" || name == "Desolace" || name == "Barrens"
             || name == "Dire Maul" || name == "Zul'Farrak" || name == "Tanaris"
             || name == "Uldum" || name == "Silithus";
    }

    internal static void ResetForTest()
    {
      JournalQuest.Open.Clear();
      Stop();
      _q2 = null;
      _q3 = null;
      _q4 = null;
      _qGryphon = null;
      J2Started = false;
      J2Completed = false;
      J3Started = false;
      J3Completed = false;
      SpringspindleRescued = false;
      J4Started = false;
      J4Completed = false;
      KalimdorDigs = 0;
      KalimdorWorkshopVisited = false;
      AlteracGryphonStarted = false;
      AlteracGryphonDone = false;
    }
  }
}
