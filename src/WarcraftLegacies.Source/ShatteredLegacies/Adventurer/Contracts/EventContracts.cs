using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.FelHorde.Quests;
using WarcraftLegacies.Source.Factions.Scourge.Quests;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.1: the event contracts (EV). The event always happens; Brann changes ONE detail of it. When the work is done he
  // picks the finding (EV-7: the client picks); a finding marked (+) costs 3 Favor. If the event starts first, the
  // contract is void with a full refund. EV-4 (the tax convoy) lives in ContractEngine and GreatAllianceTaxation.
  internal static class EventContracts
  {
    private const int StrongFavor = 3;
    private const float ChoiceSeconds = 90f;
    private const float WaterSeconds = 90f;

    // the last turn at which a contract can still be posted, so that there is time to do it
    internal static bool InWindow(string code, int turn)
    {
      if (code == "EV-1")
      {
        return turn >= 3 && turn <= 8 && !QuestPlague.Unleashed;
      }

      if (code == "EV-2")
      {
        return turn >= 3 && turn <= 8 && !QuestDarkPortal.Opened;
      }

      if (code == "EV-3")
      {
        return turn >= 4 && turn <= 12 && !FirelandInvasionEvent.Launched;
      }

      if (code == "EV-5")
      {
        return QuilboarPlague.Looming;
      }

      if (code == "EV-6")
      {
        return turn >= 10 && !UldumVeil.IsOpen;
      }

      return code == "EV-7" ? UngoroCrater.IsOpen && turn <= 45 : code == "EV-8" && turn >= 10;
    }

    // the event has begun without him
    private static bool Missed(string code)
    {
      return (code == "EV-1" && QuestPlague.Unleashed) || (code == "EV-2" && QuestDarkPortal.Opened)
             || (code == "EV-3" && FirelandInvasionEvent.Launched) || (code == "EV-5" && QuilboarPlague.Started)
             || (code == "EV-6" && UldumVeil.IsOpen);
    }

    internal static bool Prepare(ContractInstance c)
    {
      var code = c.Def.Code;
      if (code == "EV-1")
      {
        c.TargetX = 12352f;
        c.TargetY = 9400f;
      }
      else if (code == "EV-2")
      {
        c.TargetX = 16896f;
        c.TargetY = -14144f;
      }
      else if (code == "EV-3")
      {
        c.TargetX = -8064f;
        c.TargetY = 2496f;
      }
      else if (code == "EV-5")
      {
        c.TargetX = -13440f;
        c.TargetY = -5696f;
      }
      else if (code == "EV-6")
      {
        c.TargetX = -14784f;
        c.TargetY = -18496f;
      }
      else if (code == "EV-7")
      {
        c.TargetX = -12544f;
        c.TargetY = -15168f;
      }
      else if (code == "EV-8")
      {
        c.TargetX = -14784f;
        c.TargetY = -18000f;
        AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY);
      }
      else if (code == "EV-4")
      {
        c.TargetX = c.Def.AnchorX;
        c.TargetY = c.Def.AnchorY;
      }
      else
      {
        return false;
      }

      return true;
    }

    internal static void Start(ContractInstance c)
    {
      var code = c.Def.Code;
      if (code == "EV-1")
      {
        c.Marks = c.LongMode ? new MarkSet(5f) : MarkSet.Touch();
        c.Marks.Add(12736f, 10432f, false);
        c.Marks.Add(11968f, 7936f, false);
        c.Marks.Add(13120f, 7808f, false);
        c.Step("Touch 3 cult ledgers in the Plaguelands (0 of 3)");
      }
      else if (code == "EV-2")
      {
        if (c.LongMode)
        {
          c.Marks = new MarkSet(8f);
          c.Marks.Add(16192f, -15616f, false);
          c.Marks.Add(17296f, -18004f, false);
          c.Marks.Add(17600f, -18700f, false);
          c.Step("Restore 3 rune stones in the Swamp and Blasted Lands (0 of 3)");
        }
        else
        {
          c.Marks = MarkSet.Hold(20f);
          c.Marks.Add(16192f, -15616f, false);
          c.Step("Hold Khadgar's Seal (16192, -15616) for 20 s");
        }
      }
      else if (code == "EV-3")
      {
        if (c.LongMode)
        {
          FetchWater(c);
        }
        else
        {
          c.Marks = MarkSet.Shoot(2);
          c.Marks.Add(-11140f, 4296f, true);
          c.Marks.Add(-11704f, 4732f, true);
          c.Marks.Add(-10704f, 4360f, true);
          c.Step("Shoot 3 runes at Sulfuron Spire with [Q] (0 of 3)");
        }
      }
      else if (code == "EV-5")
      {
        c.Step("Slay 3 infected matriarchs at Razorfen Downs (0 of 3)");
      }
      else if (code == "EV-6")
      {
        c.Step("Slay 3 titan constructs in Uldum (0 of 3)");
      }
      else if (code == "EV-7")
      {
        c.Marks = MarkSet.Quietly(c.LongMode ? 6f : 3f);
        c.Marks.Add(-13170f, -13709f, true);
        c.Marks.Add(-13950f, -13172f, true);
        c.Marks.Add(-13950f, -14246f, true);
        c.Step("Read 3 vents in Un'Goro while boulders fall (0 of 3, " + (c.LongMode ? "6" : "3") + " s each)");
      }
      else if (code == "EV-8")
      {
        c.Marks = c.LongMode ? new MarkSet(4f) { Radius = 170f } : MarkSet.Touch();
        c.Marks.Add(-14860f, -17278f, true);
        c.Marks.Add(-14700f, -17600f, true);
        c.Marks.Add(-14900f, -17700f, true);
        c.Step("Touch 3 charge spots at the aqir tunnel (0 of 3)");
      }
      else if (code == "EV-4")
      {
        c.Step("Escort 4 of 5 tax mules to Dalaran");
      }
    }

    internal static void Tick(ContractInstance c, float dt)
    {
      var code = c.Def.Code;
      if (c.GoalReached)
      {
        TickChoice(c);
        return;
      }

      if (code == "EV-4")
      {
        return; // the convoy reports by itself
      }

      if (Missed(code))
      {
        Tell.NoteBrann("Too late: it has begun without you. The fee goes back, nothing is lost.");
        ContractEngine.EndContract(c, ContractStatus.Void);
        return;
      }

      // Correction B: arrival-gated enemy spawns for EV-1, EV-2, EV-5, EV-6
      if (code == "EV-1" && !c.Arrived && c.Marks != null && NearAnyMark(c.Marks, Foes.SpawnDist))
      {
        c.Arrived = true;
        Guards(c, 1, FourCC("uaco"));
      }
      else if (code == "EV-2" && c.Marks != null)
      {
        if (!c.Arrived && NearAnyMark(c.Marks, Foes.SpawnDist))
        {
          c.Arrived = true;
          c.StageAt = AdventurerState.Clock;
          SpawnSealWave(c, 3);
        }

        if (c.Arrived && !c.LongMode && !c.Wave2Spawned && AdventurerState.Clock - c.StageAt >= 10f)
        {
          c.Wave2Spawned = true;
          SpawnSealWave(c, 3);
        }
      }
      else if (code == "EV-5")
      {
        if (!c.Arrived && AdventurerUtil.HeroWithin(-12800f, -8100f, Foes.SpawnDist))
        {
          c.Arrived = true;
          StartMatriarchs(c);
        }

        if (c.Arrived)
        {
          TickMatriarchs(c);
        }

        return;
      }
      else if (code == "EV-6")
      {
        if (!c.Arrived && AdventurerUtil.HeroWithin(-13600f, -18200f, Foes.SpawnDist))
        {
          c.Arrived = true;
          StartConstructs(c);
        }

        if (c.Arrived)
        {
          TickConstructs(c, dt);
        }

        return;
      }

      if (code == "EV-8" && c.Stage == 1)
      {
        if (AdventurerState.Clock >= c.StageAt)
        {
          DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Other\\NeutralBuildingExplosion\\NeutralBuildingExplosion.mdl",
            AqirTunnel.EastX, AqirTunnel.EastY));
          ContractEngine.Complete(c);
        }

        return;
      }

      if (code == "EV-3" && !c.LongMode)
      {
        c.Marks.Tick(dt);
        if (c.Marks.DoneCount != c.Progress)
        {
          c.Progress = c.Marks.DoneCount;
          c.Step("Shoot 3 runes at Sulfuron Spire (" + I2S(c.Progress) + " of 3)");
          GoalIf(c, c.Progress >= 3);
        }

        return;
      }

      if (code == "EV-3" && c.Stage == 1)
      {
        c.Seconds -= dt;
        if (c.Seconds <= 0f)
        {
          Tell.NoteBrann("The water has dried up. Fetch new water in Eldarath.");
          c.Progress += c.Marks.DoneCount;
          FetchWater(c);
          return;
        }
      }

      if (c.Marks == null || !c.Marks.Tick(dt))
      {
        return;
      }

      if (code == "EV-1")
      {
        LedgerFound(c);
      }
      else if (code == "EV-2")
      {
        var need = c.LongMode ? 3 : 1;
        c.Step(c.LongMode
          ? "Restore 3 rune stones (" + I2S(c.Marks.DoneCount) + " of 3)"
          : "Khadgar's Seal held!");
        GoalIf(c, c.Marks.DoneCount >= need);
      }
      else if (code == "EV-3")
      {
        WaterStep(c);
      }
      else if (code == "EV-7")
      {
        c.Step("Read 3 vents in Un'Goro (" + I2S(c.Marks.DoneCount) + " of 3)");
        GoalIf(c, c.Marks.DoneCount >= 3);
      }
      else if (code == "EV-8")
      {
        c.Step("Charges placed (" + I2S(c.Marks.DoneCount) + " of 3)");
        if (c.Marks.DoneCount >= 3)
        {
          var fuse = c.LongMode ? 60f : 10f;
          c.Stage = 1;
          c.StageAt = AdventurerState.Clock + fuse;
          c.Step("Charges detonate in " + I2S(R2I(fuse)) + " s!");
          Compensate("Ahn'qiraj", 0, "Charges burn at the Uldum mouth of the aqir tunnel!");
        }
      }
    }

    private static bool NearAnyMark(MarkSet m, float range)
    {
      for (var i = 0; i < m.X.Count; i++)
      {
        if (AdventurerUtil.HeroWithin(m.X[i], m.Y[i], range))
        {
          return true;
        }
      }

      return false;
    }

    private static void GoalIf(ContractInstance c, bool reached)
    {
      if (reached)
      {
        ReachGoal(c);
      }
    }

    // E7: level-scaled guards via Foes.cs (plus optional Elite captain & Night sleep)
    private static void Guards(ContractInstance c, int each, int skinId)
    {
      var sleep = c.Twist == ContractInstance.TwistNight;
      for (var i = 0; i < c.Marks.X.Count; i++)
      {
        for (var k = 0; k < each; k++)
        {
          var g = Foes.SpawnGuard(c.Marks.X[i] + 190f + 70f * k, c.Marks.Y[i] + 120f, false, sleep, skinId);
          if (g != null) c.Spawns.Add(g);
        }
      }

      if (c.Twist == ContractInstance.TwistElite && c.Marks.X.Count > 0)
      {
        var cap = Foes.SpawnCaptain(c.Marks.X[0] + 240f, c.Marks.Y[0], sleep, skinId);
        if (cap != null) c.Spawns.Add(cap);
      }
    }

    private static void SpawnSealWave(ContractInstance c, int count)
    {
      var sleep = c.Twist == ContractInstance.TwistNight;
      for (var i = 0; i < count; i++)
      {
        var a = i * 2.094395f;
        var g = Foes.SpawnGuard(16192f + 360f * Cos(a), -15616f + 360f * Sin(a), false, sleep, 0);
        if (g != null) c.Spawns.Add(g);
      }
    }

    // ---- EV-1, EV-3, EV-5, EV-6 -----------------------------------------------------------------------------------------

    private static void LedgerFound(ContractInstance c)
    {
      if (c.Stage == 1)
      {
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl", 9400f, 9300f));
        ReachGoal(c);
        return;
      }

      c.Step("Touch 3 cult ledgers in the Plaguelands (" + I2S(c.Marks.DoneCount) + " of 3)");
      if (c.Marks.DoneCount >= 3)
      {
        if (!c.LongMode)
        {
          ReachGoal(c);
          return;
        }

        c.Stage = 1;
        c.Marks.Add(9400f, 9300f, true);
        c.Step("The ledgers name a store in Tirisfal. Burn it (5 s)");
      }
    }

    private static void FetchWater(ContractInstance c)
    {
      c.Marks?.Remove();
      c.Stage = 0;
      c.Marks = new MarkSet(4f);
      c.Marks.Add(-8256f, 4288f, false);
      c.Step("Draw water in Eldarath (4 s). Runes cooled: " + I2S(c.Progress) + " of 3");
    }

    private static void WaterStep(ContractInstance c)
    {
      if (c.Stage == 0)
      {
        c.Marks.Remove();
        c.Stage = 1;
        c.Seconds = WaterSeconds;
        c.Marks = new MarkSet(4f) { Radius = 200f };
        float[] rx = { -11140f, -11704f, -10704f };
        float[] ry = { 4296f, 4732f, 4360f };
        for (var i = c.Progress; i < 3; i++)
        {
          c.Marks.Add(rx[i], ry[i], true);
        }

        c.Step("Pour the water over the runes of Sulfuron Spire within 90 s. Runes cooled: " + I2S(c.Progress) + " of 3");
        return;
      }

      c.Step("Pour the water over the runes of Sulfuron Spire. Runes cooled: " + I2S(c.Progress + c.Marks.DoneCount) + " of 3");
      GoalIf(c, c.Progress + c.Marks.DoneCount >= 3);
    }

    private static void StartMatriarchs(ContractInstance c)
    {
      float[] mx = { -13251f, -12125f, -12807f };
      float[] my = { -7857f, -7884f, -8845f };
      var sleep = c.Twist == ContractInstance.TwistNight;
      for (var i = 0; i < 3; i++)
      {
        var cap = Foes.SpawnCaptain(mx[i], my[i], sleep, FourCC("nqbh"));
        if (cap != null) c.Targets.Add(cap);
        c.PingBrann(mx[i], my[i]);
      }

      c.Step("Slay 3 matriarchs at Razorfen Downs (0 of 3)");
    }

    private static void TickMatriarchs(ContractInstance c)
    {
      var dead = 0;
      for (var i = 0; i < c.Targets.Count; i++)
      {
        if (!AdventurerUtil.IsAlive(c.Targets[i]))
        {
          dead++;
        }
      }

      if (dead != c.Progress)
      {
        c.Progress = dead;
        c.Step("Slay 3 matriarchs at Razorfen Downs (" + I2S(dead) + " of 3)");
      }

      GoalIf(c, dead >= 3);
    }

    private static void StartConstructs(ContractInstance c)
    {
      float[] cx = { -13248f, -14464f, -13440f };
      float[] cy = { -18432f, -19648f, -16576f };
      var sleep = c.Twist == ContractInstance.TwistNight;
      for (var i = 0; i < 3; i++)
      {
        var cap = Foes.SpawnCaptain(cx[i], cy[i], sleep, AdventurerConfig.GuardianUnitId);
        if (cap != null) c.Targets.Add(cap);
      }

      c.Step("Slay 3 titan constructs in Uldum (0 of 3)");
    }

    private static void TickConstructs(ContractInstance c, float dt)
    {
      if (c.Stage == 1 && c.Marks != null)
      {
        if (c.Marks.Tick(dt))
        {
          ReachGoal(c);
        }

        return;
      }

      var dead = 0;
      for (var i = 0; i < c.Targets.Count; i++)
      {
        if (!AdventurerUtil.IsAlive(c.Targets[i]))
        {
          dead++;
        }
      }

      if (dead != c.Progress)
      {
        c.Progress = dead;
        c.Step("Slay 3 titan constructs in Uldum (" + I2S(dead) + " of 3)");
      }

      if (dead >= 3)
      {
        if (!c.LongMode)
        {
          ReachGoal(c);
          return;
        }

        c.Stage = 1;
        c.Marks = new MarkSet(5f) { Radius = 420f };
        c.Marks.Add(-16320f, -20700f, true);
        c.Step("Deliver the cores to the Throne of the Four Winds");
      }
    }

    // ---- the finding ----------------------------------------------------------------------------------------------------

    private static void ReachGoal(ContractInstance c)
    {
      c.GoalReached = true;
      c.StageAt = AdventurerState.Clock + ChoiceSeconds;
      if (c.Def.Code == "EV-7")
      {
        var client = Player(c.ClientSlot);
        if (AiApi.IsBot(client))
        {
          // who holds the crater wants to walk through it, everybody else wants it to burn
          var cp = AiApi.SafeCp(UNIT_N025_UN_GORO_CRATER);
          Pick(c, cp?.Unit != null && cp.Owner == client ? 1 : 0);
          return;
        }

        // B9: client makes the EV-7 choice, not Brann
        var who = AdventurerUtil.FactionName(c.ClientSlot);
        c.Step(who + " now decides (" + I2S(R2I(ChoiceSeconds)) + " s)");
        Tell.NoteBrann("\"" + c.Def.Title + "\": " + who + " now decides (" + I2S(R2I(ChoiceSeconds)) + " s).");
        ShowChoice(c);
        return;
      }

      c.Step("Choose what you do with what you found (League Office)");
      ShowChoice(c);
      if (c.Finding < 0)
      {
        Tell.NoteBrann("\"" + c.Def.Title + "\": choose what your finding does ("
                       + I2S(R2I(ChoiceSeconds)) + " s).");
        LeagueOffice.Refresh();
      }
    }

    // 0.89.2: the finding that waits for BRANN's choice (EV-7 is the client's), null = none
    internal static ContractInstance OpenChoice()
    {
      for (var i = 0; i < ContractEngine.Active.Count; i++)
      {
        var c = ContractEngine.Active[i];
        if (c.GoalReached && c.Finding < 0 && c.Def.Code != "EV-7")
        {
          return c;
        }
      }

      return null;
    }

    internal static int ChoiceCount(ContractInstance c) => c == null ? 0 : Findings(c.Def.Code).Count;

    internal static string ChoiceText(ContractInstance c, int i)
    {
      var opts = Findings(c.Def.Code);
      if (i < 0 || i >= opts.Count)
      {
        return "";
      }

      return opts[i].FavorCost > 0
        ? "Costs " + I2S(opts[i].FavorCost) + " Favor: " + opts[i].Text
        : opts[i].Text;
    }

    internal static int ChoiceCost(ContractInstance c, int i)
    {
      var opts = Findings(c.Def.Code);
      return i >= 0 && i < opts.Count ? opts[i].FavorCost : 0;
    }

    internal static void Choose(int i)
    {
      var c = OpenChoice();
      if (c != null)
      {
        Pick(c, i);
      }
    }

    private sealed class ChoiceOption
    {
      internal string Text;
      internal int FavorCost;
    }

    private static void ShowChoice(ContractInstance c)
    {
      if (!c.GoalReached || c.Finding >= 0)
      {
        return;
      }

      var opts = Findings(c.Def.Code);
      if (opts.Count == 1)
      {
        Pick(c, 0);
        return;
      }

      if (c.Def.Code == "EV-7")
      {
        var labels = new List<string>();
        for (var i = 0; i < opts.Count; i++)
        {
          labels.Add(ChoiceText(c, i));
        }

        MenuDialog.Show(Player(c.ClientSlot), c.Def.Title + ": choose one", labels, i => Pick(c, i));
      }
    }

    private static void TickChoice(ContractInstance c)
    {
      if (Missed(c.Def.Code) || AdventurerState.Clock >= c.StageAt)
      {
        Pick(c, 0); // nobody chose: the first finding
      }
    }

    // B8: structured Favor cost instead of parsing "(+3 Favor)" from the display text
    private static List<ChoiceOption> Findings(string code)
    {
      var l = new List<ChoiceOption>();
      if (code == "EV-1")
      {
        l.Add(new ChoiceOption { Text = "Warn 2 of the 7 plague sites: no army rises there" });
        l.Add(new ChoiceOption { Text = "Block the Scourge's landing at Scholomance", FavorCost = StrongFavor });
        l.Add(new ChoiceOption { Text = "Save Lordaeron's control points: half their level stays" });
      }
      else if (code == "EV-2")
      {
        l.Add(new ChoiceOption { Text = "The Dark Portal opens 1 turn later" });
        l.Add(new ChoiceOption { Text = "The Dark Portal opens 2 turns later", FavorCost = StrongFavor });
        l.Add(new ChoiceOption { Text = "One Demon Gate stays shut for 4 turns" });
      }
      else if (code == "EV-3")
      {
        l.Add(new ChoiceOption { Text = "The first wave is one third smaller" });
        l.Add(new ChoiceOption { Text = "Ragnaros comes with 15% less life", FavorCost = StrongFavor });
        l.Add(new ChoiceOption { Text = "The march begins 1 turn later" });
      }
      else if (code == "EV-5")
      {
        l.Add(new ChoiceOption { Text = "4 boar bands instead of 6" });
        l.Add(new ChoiceOption { Text = "The boars start 90 s later, and you know where they go" });
      }
      else if (code == "EV-6")
      {
        l.Add(new ChoiceOption { Text = "Repair: the constructs get +50% life, +30% damage" });
        l.Add(new ChoiceOption { Text = "Reawaken: the same, and one Colossus rises again", FavorCost = StrongFavor });
      }
      else if (code == "EV-7")
      {
        l.Add(new ChoiceOption { Text = "Wrath: more and stronger boulders for 10 turns" });
        l.Add(new ChoiceOption { Text = "Sleep: no boulders for 10 turns" });
      }
      else
      {
        l.Add(new ChoiceOption { Text = "" });
      }

      return l;
    }

    internal static void Pick(ContractInstance c, int i)
    {
      if (c.Finding >= 0 || c.Status != ContractStatus.Active)
      {
        return;
      }

      var opts = Findings(c.Def.Code);
      if (i < 0 || i >= opts.Count)
      {
        return;
      }

      if (opts[i].FavorCost > 0 && !Favor.Pay(opts[i].FavorCost, c.Def.Title))
      {
        return; // not enough Favor: the choice stays open
      }

      c.Finding = i;
      ContractEngine.Complete(c);
    }

    internal static bool Reward(ContractInstance c)
    {
      var code = c.Def.Code;
      var f = c.Finding;
      if (code == "EV-1")
      {
        QuestPlague.SparedSites = f == 0 ? 2 : QuestPlague.SparedSites;
        QuestPlague.ScholomanceBlocked = QuestPlague.ScholomanceBlocked || f == 1;
        QuestPlague.HalfControlLevels = QuestPlague.HalfControlLevels || f == 2;
        Compensate("Scourge", 100, "The League has found a ledger of the Cult. The Plague will come, but one thing will go wrong.");
      }
      else if (code == "EV-2")
      {
        if (f == 2)
        {
          DemonGates.SealOneGate(4);
        }
        else
        {
          QuestDarkPortal.SealedTurns = f == 0 ? 1 : 2;
        }

        Compensate("Fel Horde", f == 2 ? 100 : f == 0 ? 75 : 150, "Somebody has strengthened Khadgar's seal. The Portal will feel it.");
      }
      else if (code == "EV-3")
      {
        FirelandInvasionEvent.SmallerWave = FirelandInvasionEvent.SmallerWave || f == 0;
        FirelandInvasionEvent.WeakerRagnaros = FirelandInvasionEvent.WeakerRagnaros || f == 1;
        FirelandInvasionEvent.LateMarch = FirelandInvasionEvent.LateMarch || f == 2;
        Compensate("Ahn'qiraj", 100, "The runes of Sulfuron Spire have been cooled. The Firelands will come weaker.");
      }
      else if (code == "EV-4")
      {
        GreatAllianceTaxation.SuppressNextAmbush = true;
        ContractCatalogue.LastEv4Window = GameTimeManager.Turn / 10;
        return true; // no big event
      }
      else if (code == "EV-5")
      {
        QuilboarPlague.SparedBands = f == 0 ? 2 : 0;
        QuilboarPlague.LateBoars = f == 1;
        Compensate("Scourge", 100, "The sick matriarchs of Razorfen Downs are burned. Fewer boars will march, or later.");
      }
      else if (code == "EV-6")
      {
        UldumVeil.StrengthenConstructs(f == 1);
        Compensate("Ahn'qiraj", 100, "The titan constructs of Uldum stand straighter than before.");
      }
      else if (code == "EV-7")
      {
        UngoroCrater.SetContractMode(f == 0 ? 1 : 2, 10);
      }
      else if (code == "EV-8")
      {
        AqirTunnel.CloseForTurns(4);
        ContractCatalogue.LastEv8Turn = GameTimeManager.Turn;
        return true; // no big event
      }
      else
      {
        return false;
      }

      ContractCatalogue.MajorEventsDone++;
      return true;
    }

    // the owner of the event is told at once and paid
    private static void Compensate(string factionName, int gold, string text)
    {
      if (!FactionManager.TryGetFactionByName(factionName, out var f) || f?.Player == null)
      {
        return;
      }

      AdventurerUtil.AddGold(f.Player, gold);
      Tell.Note(f.Player, text + (gold > 0 ? " (+" + I2S(gold) + " gold)" : ""));
    }
  }
}
