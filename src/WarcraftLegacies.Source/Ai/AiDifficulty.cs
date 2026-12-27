using MacroTools.Extensions;

namespace WarcraftLegacies.Source.Ai
{
  // 0.35.1: bot strength vote. 49 s into the game every human player gets a dialog (majority wins; a tie goes to the
  // option closest to the default; no vote = the default). Shown only if there are bots.
  // 0.80.5 (TODO C4, maintainer): BOT DIFFICULTY instead of bonus gold alone.
  // 0.82.0 (Difficulty rework): replaces the broken flat -13 gold deduction with a share of CP income paid in
  // AiIncome (bot slots only; human players on autopilot keep 100%). Heroes and revives stay free on every level;
  // ability researches (caster trainings + castable spells first) arrive early even on low levels while combat
  // weapon/armor upgrades and CP income share carry the difficulty curve.
  internal static class AiDifficulty
  {
    private const float ShowAt = 49f; // 0.39.1: the slot of WL's game-mode vote, which is gone (Closed Alliance forced)
    private const float VoteTime = 20f;
    internal const int DefaultLevel = 2;
    private const int MaxCombatLevel = 5;

    //                                          hardest .................................... easiest
    internal static readonly string[] Names = { "Warlord", "Commander", "Veteran", "Soldier", "Recruit" };
    // 0.85.6 (N50): Warlord = 100% bot income, default Veteran = 75%. 0.88.3: Soldier 62.5 -> 60, Recruit 50 -> 40.
    internal static readonly float[] GoldSharePct = { 100.0f, 87.5f, 75.0f, 60.0f, 40.0f };
    internal static readonly int[] CombatIntervalSec = { 300, 450, 600, 750, 900 };
    internal static readonly int[] AbilityStartCount = { 4, 3, 3, 2, 2 };
    internal static readonly int[] AbilityIntervalSec = { 90, 120, 150, 180, 240 };

    internal static int Level = DefaultLevel;
    internal static System.Func<string>? Note; // 0.88.3: a rule of the map for the text after the vote (AiApi.SetDifficultyNote)
    internal static float GoldShareOverridePct = -1f; // -goldN debug command override (-1 = use GoldSharePct[Level])

    private static readonly int[] Votes = new int[5];
    private static readonly button[] Buttons = new button[5];
    private static dialog _dialog;
    private static int _voters;
    private static int _cast;
    private static bool _closed;

    internal static string Name => Names[Level];

    internal static float BaseSharePct()
    {
      return GoldShareOverridePct >= 0f ? GoldShareOverridePct : GoldSharePct[Level];
    }

    internal static string FmtPct(float pct)
    {
      var tenths = R2I(pct * 10f + 0.5f);
      var whole = tenths / 10;
      var frac = tenths - whole * 10;
      return frac == 0 ? I2S(whole) + "%" : I2S(whole) + "." + I2S(frac) + "%";
    }

    internal static string ShareText()
    {
      return FmtPct(BaseSharePct());
    }

    internal static int FactionPct(player p)
    {
      var f = p.GetPlayerData().Faction;
      if (f != null && AiConfig.FactionGoldPct.ContainsKey(f.Name))
      {
        return AiConfig.FactionGoldPct[f.Name];
      }

      return 100;
    }

    // 0.82.0: returns 1.0 for any human player (including a human on autopilot); bot slots receive difficulty x FactionGoldPct.
    internal static float GoldShareFor(player p)
    {
      if (GetPlayerController(p) == MAP_CONTROL_USER && GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING)
      {
        return 1.0f;
      }

      if (!SimpleBot.HasPerks(p))
      {
        return 1.0f;
      }

      return (BaseSharePct() / 100f) * (FactionPct(p) / 100f);
    }

    internal static string GoldShareTag(player p)
    {
      if (GetPlayerController(p) == MAP_CONTROL_USER && GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING)
      {
        return "100%";
      }

      if (!SimpleBot.HasPerks(p))
      {
        return "100%";
      }

      return FmtPct(BaseSharePct()) + "x" + I2S(FactionPct(p)) + "%";
    }

    // free combat upgrade level at this game time (0 = none yet / never)
    internal static int CombatLevel(float clock)
    {
      var every = CombatIntervalSec[Level];
      if (every <= 0)
      {
        return 0;
      }

      var lv = R2I(clock / every);
      return lv > MaxCombatLevel ? MaxCombatLevel : lv;
    }

    // free ability/unit research steps unlocked at this game time
    internal static int ResearchSteps(float clock)
    {
      var every = AbilityIntervalSec[Level];
      if (every <= 0)
      {
        return 0;
      }

      return AbilityStartCount[Level] + R2I(clock / every);
    }

    public static void Setup()
    {
      SimpleBot.BotGoldBonus = 0;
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

      SimpleBot.LogPin("bot difficulty vote: " + Names[best] + " (" + ShareText() + ", "
                       + I2S(Votes[best]) + "/" + I2S(_voters) + " votes)");
    }

    private static string FmtMinutes(int sec)
    {
      var half = (sec * 2) / 60;
      var whole = half / 2;
      return (half - whole * 2) == 1 ? I2S(whole) + ".5" : I2S(whole);
    }

    // what the bots get at the current level, for the announcement
    internal static string Describe()
    {
      return "Bots receive " + ShareText() + " of CP income, free heroes and revives; weapon/armor upgrades: +1 every "
             + FmtMinutes(CombatIntervalSec[Level]) + " min (up to " + I2S(MaxCombatLevel)
             + "); ability researches: " + I2S(AbilityStartCount[Level]) + " at start, +1 every "
             + FmtMinutes(AbilityIntervalSec[Level]) + " min."
             + (Note != null ? " " + Note() : "");
    }
  }
}
