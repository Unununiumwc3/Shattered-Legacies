using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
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

    // B6: moved to open ground 1,100 away from Thermaplugg (verified walkable in PathingMap.json)
    internal const float CampX = 8612f;
    internal const float CampY = -4640f;
    internal const float AlteracPerchX = 11264f;
    internal const float AlteracPerchY = 6208f;
    private static bool _oathReminderSent;
    private static bool _j2LongMode;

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
    private static List<unit> _perchHarpies = new();
    private static bool _perchHarpiesSpawned;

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
      AdventurerUtil.SendAway(_perchHarpies);
      _perchHarpiesSpawned = false;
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
      var hero = AdventurerState.Hero;
      var lvl = hero != null && GetUnitTypeId(hero) != 0 ? GetHeroLevel(hero) : 1;

      // B5: J2 triggers at hero level 5 (was turn 3 at level ~2)
      if (!J2Started && lvl >= 5)
      {
        StartStaffHunt();
      }

      // Section 8: Wings of Alterac at turn 5 (same work as DW-7)
      if (!AlteracGryphonStarted && !AlteracGryphonDone && !AdventurerState.GryphonUnlocked && turn >= 5)
      {
        StartAlteracGryphon();
      }

      // B6: J3 triggers after J2 is done AND only when neither IN-7 nor DW-5 is running
      if (!J3Started && J2Completed
          && !InsurgencyDirector.IsActive("IN-7")
          && !ContractEngine.IsRunning("IN-7")
          && !ContractEngine.IsRunning("DW-5"))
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

      // Section 8: turn 25 Oath reminder with current standing
      if (!_oathReminderSent && turn >= 25 && AdventurerState.SwornTeam == null)
      {
        _oathReminderSent = true;
        Tell.Hint("From turn 30 you may choose a side. Standing: " + Loyalty.FormatStandingShort(3));
      }
    }

    // J2: simple mode = touch Uldaman vault directly + beat Ironaya; long mode = 2 staff halves first
    internal static void StartStaffHunt(bool longMode = false)
    {
      if (J2Started || BossFrame.DefeatedCodes.Contains("B1"))
      {
        return;
      }

      J2Started = true;
      _j2LongMode = longMode;
      if (longMode)
      {
        _q2 = new JournalQuest("J2: The Two Halves of the Staff", Tell.GetText("j2.open"), "500 XP and the core of Ironaya.",
          "Find both halves: Badlands and Loch Modan (5 s each)",
          "Open the vault of Uldaman (east of the Badlands)", "Beat Ironaya");
        Tell.PlayKey(AdventurerState.Owner, "j2.open");
        _staff = new MarkSet(5f);
        _staff.Add(16576f, -8192f, true);
        _staff.Add(15296f, -6784f, true);
      }
      else
      {
        _q2 = new JournalQuest("J2: The Vault of Uldaman", Tell.GetText("j2.open"), "500 XP and the core of Ironaya.",
          "Touch the vault door of Uldaman (17400, -9216)", "Beat Ironaya", "");
        Tell.PlayKey(AdventurerState.Owner, "j2.open");
        _vault = MarkSet.Touch();
        _vault.Add(17400f, -9216f, true);
      }
    }

    internal static void EnsureAlteracGryphonStarted()
    {
      if (!AlteracGryphonStarted && !AlteracGryphonDone && !AdventurerState.GryphonUnlocked)
      {
        StartAlteracGryphon();
      }
    }

    internal static bool WhereStaffOrVault(float hx, float hy, out float x, out float y)
    {
      x = 17400f;
      y = -9216f;
      var best = 1e14f;
      var found = false;
      var sets = new[] { _staff, _vault };
      for (var s = 0; s < sets.Length; s++)
      {
        var m = sets[s];
        if (m == null)
        {
          continue;
        }

        for (var i = 0; i < m.X.Count; i++)
        {
          if (!m.Done[i])
          {
            var d = AdventurerUtil.DistSq(hx, hy, m.X[i], m.Y[i]);
            if (d < best)
            {
              best = d;
              x = m.X[i];
              y = m.Y[i];
              found = true;
            }
          }
        }
      }

      return found;
    }

    internal static bool WhereAnyOpen(float hx, float hy, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      var best = 1e14f;
      var found = false;
      var sets = new[] { _staff, _vault, _camp, _perch };
      for (var s = 0; s < sets.Length; s++)
      {
        var m = sets[s];
        if (m == null)
        {
          continue;
        }

        for (var i = 0; i < m.X.Count; i++)
        {
          if (!m.Done[i])
          {
            var d = AdventurerUtil.DistSq(hx, hy, m.X[i], m.Y[i]);
            if (d < best)
            {
              best = d;
              x = m.X[i];
              y = m.Y[i];
              found = true;
            }
          }
        }
      }

      return found;
    }

    private static void StartAlteracGryphon()
    {
      AlteracGryphonStarted = true;
      _perchHarpiesSpawned = false;
      _qGryphon = new JournalQuest("Wings of Alterac",
        "Wildhammer outriders abandoned a mountain roost near Alterac. Hold the perch for 15 s against 3 harpies (also completes DW-7).",
        "Unlocks Brann's flying Gryphon mount (Ram / Gryphon switch) and 400 XP.",
        "Hold the Wildhammer perch in Alterac Mountains for 15 s against 3 harpies", "", "");
      _perch = MarkSet.Hold(15f);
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
      AdventurerUtil.SendAway(_perchHarpies);
      _qGryphon?.Finish("The Wildhammer roost in Alterac is secured. Brann can now switch between Ram and Gryphon!");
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
        _q2?.StepDone(_j2LongMode ? 1 : 0);
        BossesStop2.WakeIronaya();
      }

      if (_camp != null)
      {
        TickCamp();
      }

      if (_perch != null)
      {
        if (!_perchHarpiesSpawned && AdventurerUtil.HeroWithin(AlteracPerchX, AlteracPerchY, 1200f))
        {
          _perchHarpiesSpawned = true;
          for (var i = 0; i < 3; i++)
          {
            var a = i * 2.094395f;
            var h = Foes.SpawnGuard(AlteracPerchX + 350f * Cos(a), AlteracPerchY + 350f * Sin(a), false, false, FourCC("nhar"));
            if (h != null) _perchHarpies.Add(h);
          }
        }

        if (_perch.Tick(1f))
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
    }

    // the guards appear when he comes near: a camp in Ironforge's backyard would be dead long before turn 6
    private static void TickCamp()
    {
      var hero = AdventurerState.Hero;
      if (_guards.Count == 0 && AdventurerUtil.IsAlive(hero)
          && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), CampX, CampY) <= 1200f * 1200f)
      {
        var count = Foes.GuardCountNear(CampX, CampY, 3);
        for (var i = 0; i < count; i++)
        {
          var a = i * (6.283185f / count);
          var g = Foes.SpawnGuard(CampX + 190f * Cos(a), CampY + 190f * Sin(a), false, false, FourCC("ncgb"));
          if (g != null) _guards.Add(g);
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
      // D11: living guards flee for 5 s and fade; dead stay as corpses
      AdventurerUtil.SendAway(_guards);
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
      _oathReminderSent = false;
    }
  }
}
