namespace WarcraftLegacies.Source.Ai
{
  // 0.35.1: bot strength vote. 49 s into the game every human player gets a dialog (majority wins; a tie goes to the
  // option closest to the default; no vote = the default). Shown only if there are bots.
  // 0.80.5 (TODO C4, maintainer): BOT DIFFICULTY instead of bonus gold alone. The old easiest level (Recruit: bots lose
  // about 50 gold per minute, everything else free) is now the HARDEST; four easier levels below it.
  // 0.80.6 (maintainer): the levels change only the RHYTHM of the free tech -- every level keeps the gold (Gold) and
  // free heroes and revives. The difficulty decides, for bots with perks (not a fair autopilot):
  //   * when the free weapon / armor upgrades come (AiConfig.CombatUpgrades, +1 level every UpgradeEvery s, max 5),
  //   * the free unit / ability researches (AiUpgrades' tech pool: steps = ResearchStart + one per ResearchEvery s
  //     + one per ResearchPerCps CPs captured).
  // The dialog shows the short names; after the vote one announcement lists what the bots get.
  internal static class AiDifficulty
  {
    private const float ShowAt = 49f; // 0.39.1: the slot of WL's game-mode vote, which is gone (Closed Alliance forced)
    private const float VoteTime = 20f;
    internal const int DefaultLevel = 2;

    //                                          hardest ............................. easiest
    internal static readonly string[] Names = { "Warlord", "Commander", "Veteran", "Soldier", "Recruit" };
    private const int Gold = -13;                                                    // per production turn, every level
    private static readonly int[] UpgradeEvery = { 600, 900, 1200, 1500, 1800 };     // s per free combat level
    private static readonly int[] ResearchStart = { 2, 1, 1, 0, 0 };                 // pool steps at once
    private static readonly int[] ResearchEvery = { 120, 180, 240, 360, 480 };       // s per pool step
    private static readonly int[] ResearchPerCps = { 1, 2, 3, 4, 0 };                // CPs captured per step; 0 = none

    internal static int Level = DefaultLevel;

    private static readonly int[] Votes = new int[5];
    private static readonly button[] Buttons = new button[5];
    private static dialog _dialog;
    private static int _voters;
    private static int _cast;
    private static bool _closed;

    internal static string Name => Names[Level];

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
      SimpleBot.BotGoldBonus = Gold;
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
      SimpleBot.BotGoldBonus = Gold;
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
                       + " votes)");
    }

    // what the bots get at the current level, for the announcement
    internal static string Describe()
    {
      var s = "Bots get free heroes and revives; free weapon and armor upgrades: +1 level every "
              + I2S(UpgradeEvery[Level] / 60) + " minutes (up to 5)";
      var perCps = ResearchPerCps[Level];
      s = s + "; free unit and ability researches: " + (ResearchStart[Level] > 0 ? I2S(ResearchStart[Level])
        + " at once, " : "") + "one every " + I2S(ResearchEvery[Level] / 60) + " minutes"
        + (perCps > 0 ? " and one per " + I2S(perCps) + " control point(s) captured" : "");
      return s + ". Bots lose about " + I2S(-Gold * 4) + " gold per minute.";
    }
  }
}
