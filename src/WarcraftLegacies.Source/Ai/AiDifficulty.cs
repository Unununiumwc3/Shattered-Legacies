namespace WarcraftLegacies.Source.Ai
{
  // 0.35.1: bot strength vote. 49 s into the game every human player gets a dialog (majority wins; a tie goes to the
  // option closest to the default; no vote = the default). Shown only if there are bots.
  // 0.80.5 (TODO C4, maintainer): BOT DIFFICULTY instead of bonus gold alone. The old easiest level (Recruit: bots lose
  // about 50 gold per minute, everything else free) is now the HARDEST; four easier levels below it. The difficulty
  // decides, for bots with perks (not a fair autopilot):
  //   * the gold per production turn (SimpleBot.BotGoldBonus; the -gold* debug commands still override it),
  //   * when the free weapon / armor upgrades come (AiConfig.CombatUpgrades, +1 level every UpgradeEvery s, max 5),
  //   * the free unit / ability researches (AiUpgrades' tech pool: steps = ResearchStart + one per ResearchEvery s
  //     + one per ResearchPerCps CPs captured; the misc researches with the pool),
  //   * free heroes and free revives at the altar (else the bot pays, and saves for a hero).
  // The dialog shows the short names; after the vote one announcement lists what the bots get.
  internal static class AiDifficulty
  {
    private const float ShowAt = 49f; // 0.39.1: the slot of WL's game-mode vote, which is gone (Closed Alliance forced)
    private const float VoteTime = 20f;
    internal const int DefaultLevel = 2;

    //                                          hardest ............................. easiest
    internal static readonly string[] Names = { "Warlord", "Commander", "Veteran", "Soldier", "Recruit" };
    private static readonly int[] Gold = { -13, -13, -19, -25, -25 };                // per production turn (~x4 per min)
    private static readonly int[] UpgradeEvery = { 600, 900, 1200, 1800, 0 };        // s per free combat level; 0 = none
    private static readonly int[] ResearchStart = { 2, 1, 1, 0, 0 };                 // pool steps at once
    private static readonly int[] ResearchEvery = { 120, 240, 300, 600, 0 };         // s per pool step; 0 = no pool
    private static readonly int[] ResearchPerCps = { 1, 2, 3, 0, 0 };                // CPs captured per step; 0 = none
    private static readonly bool[] HeroesFree = { true, true, true, false, false };
    private static readonly bool[] RevivesFree = { true, false, false, false, false };

    internal static int Level = DefaultLevel;

    private static readonly int[] Votes = new int[5];
    private static readonly button[] Buttons = new button[5];
    private static dialog _dialog;
    private static int _voters;
    private static int _cast;
    private static bool _closed;

    internal static string Name => Names[Level];
    internal static bool FreeHeroes => HeroesFree[Level];
    internal static bool FreeRevives => RevivesFree[Level];
    internal static bool FreeResearch => ResearchEvery[Level] > 0;

    // free combat upgrade level at this game time (0 = none yet / never)
    internal static int CombatLevel(float clock)
    {
      var every = UpgradeEvery[Level];
      if (every <= 0)
      {
        return 0;
      }

      var lv = R2I(clock / every);
      return lv > 5 ? 5 : lv;
    }

    // free pool steps unlocked at this game time with this many CPs captured
    internal static int ResearchSteps(float clock, int captures)
    {
      var every = ResearchEvery[Level];
      if (every <= 0)
      {
        return 0;
      }

      var perCps = ResearchPerCps[Level];
      return ResearchStart[Level] + R2I(clock / every) + (perCps > 0 ? captures / perCps : 0);
    }

    public static void Setup()
    {
      SimpleBot.BotGoldBonus = Gold[Level];
      var t = CreateTimer();
      TimerStart(t, ShowAt, false, Show);
    }

    private static void Show()
    {
      if (SimpleBot.BotCount == 0)
      {
        return;
      }

      _dialog = DialogCreate();
      DialogSetMessage(_dialog, "Bot difficulty (hardest first)");
      for (var i = 0; i < Names.Length; i++)
      {
        Buttons[i] = DialogAddButton(_dialog, Names[i] + (i == DefaultLevel ? " (default)" : ""), 0);
      }

      var tr = CreateTrigger();
      TriggerRegisterDialogEvent(tr, _dialog);
      TriggerAddAction(tr, OnClick);
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING && GetPlayerController(p) == MAP_CONTROL_USER)
        {
          DialogDisplay(p, _dialog, true);
          _voters++;
        }
      }

      if (_voters == 0)
      {
        Close();
        return;
      }

      var t = CreateTimer();
      TimerStart(t, VoteTime, false, Close);
    }

    private static void OnClick()
    {
      if (_closed)
      {
        return;
      }

      var b = GetClickedButton();
      for (var i = 0; i < Buttons.Length; i++)
      {
        if (Buttons[i] == b)
        {
          Votes[i]++;
        }
      }

      DialogDisplay(GetTriggerPlayer(), _dialog, false);
      _cast++;
      if (_cast >= _voters)
      {
        Close();
      }
    }

    private static void Close()
    {
      if (_closed)
      {
        return;
      }

      _closed = true;
      var best = DefaultLevel;
      for (var i = 0; i < Votes.Length; i++)
      {
        var di = i > DefaultLevel ? i - DefaultLevel : DefaultLevel - i;
        var db = best > DefaultLevel ? best - DefaultLevel : DefaultLevel - best;
        var closer = di < db;
        if (Votes[i] > Votes[best] || (Votes[i] == Votes[best] && Votes[i] > 0 && closer))
        {
          best = i;
        }
      }

      Level = best;
      SimpleBot.BotGoldBonus = Gold[best];
      var text = "|cff00ffffBot difficulty: " + Names[best] + "|r (" + I2S(Votes[best]) + " of " + I2S(_voters)
                 + " votes). " + Describe();
      for (var i = 0; i < 24; i++)
      {
        if (_dialog != null)
        {
          DialogDisplay(Player(i), _dialog, false);
        }

        DisplayTimedTextToPlayer(Player(i), 0, 0, 30, text);
      }

      SimpleBot.LogPin("bot difficulty vote: " + Names[best] + " (" + I2S(Votes[best]) + "/" + I2S(_voters)
                       + " votes) -> bonus gold " + I2S(Gold[best]));
    }

    // what the bots get at the current level, for the announcement
    internal static string Describe()
    {
      var gold = Gold[Level];
      var s = "Bots get " + I2S(gold) + " gold per production turn (about " + I2S(gold * 4) + " per minute)";
      var every = UpgradeEvery[Level];
      s = s + (every > 0
        ? "; free weapon and armor upgrades: +1 level every " + I2S(every / 60) + " minutes (up to 5)"
        : "; no free weapon or armor upgrades");
      var res = ResearchEvery[Level];
      if (res > 0)
      {
        var perCps = ResearchPerCps[Level];
        s = s + "; free unit and ability researches: " + (ResearchStart[Level] > 0 ? I2S(ResearchStart[Level])
          + " at once, " : "") + "one every " + I2S(res / 60) + " minutes"
          + (perCps > 0 ? " and one per " + I2S(perCps) + " control point(s) captured" : "");
      }
      else
      {
        s = s + "; no free researches";
      }

      return s + "; heroes " + (HeroesFree[Level] ? "free" : "paid") + ", revives "
             + (RevivesFree[Level] ? "free" : "paid") + ".";
    }
  }
}
