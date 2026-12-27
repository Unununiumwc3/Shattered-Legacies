using MacroTools.Extensions;
using MacroTools.UserInterface;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.80.5 (TODO C4, maintainer): THE FOOD CAP COMES FROM CONTROL POINTS.
  //   cap = max(Minimum, flat + per CP x held CPs), at most the faction's food maximum (WL's FoodMaximum: 200, 250 for
  //   the Legion / Scourge / Fel Horde ..., 60 for the Centaur).
  // 0.88.3 (N90, DESIGN "Timelines" 19.8): bots by the voted difficulty, humans 60 + 4 (was 50 + 5 for everyone). Before
  // the vote is over the default level counts. A human's bot after he left counts as a bot.
  // Food buildings (and the CPs' own +3 food) are still needed -- but only up to that cap: the cap is WC3's food
  // ceiling (PLAYER_STATE_FOOD_CAP_CEILING), set every 2 s (WL's Faction sets it to FoodMaximum when a faction
  // arrives; the next pass corrects it). The scoreboard's food column shows it ([SL] FactionMultiboard.FoodCap); every
  // CP's tooltip names the rule (tools/shattered-legacies/content/cp_food_tooltips.py). Heroes cost no food
  // (tools/shattered-legacies/content/hero_food.py).
  internal static class FoodCap
  {
    internal const int Minimum = 40;
    internal const int Base = 60; // humans; the CP tooltips name these two (food_rules.py)
    internal const int PerCp = 4;
    internal const float Every = 2f;

    //                                           Warlord, Commander, Veteran, Soldier, Recruit
    private static readonly int[] BotBase = { 60, 55, 45, 35, 25 };
    private static readonly int[] BotPerCp = { 3, 3, 3, 2, 2 };

    private static readonly int[] _shown = new int[24];

    internal static void Setup()
    {
      FactionMultiboard.FoodCap = Cap;
      AiApi.SetDifficultyNote(Note);
      AiApi.Every("food cap", Every, ApplyAll);
    }

    // the end of the text after the difficulty vote
    private static string Note()
    {
      var level = AiApi.DifficultyLevel;
      return "Food cap: bots " + I2S(BotBase[level]) + " + " + I2S(BotPerCp[level]) + " per control point (at least "
             + I2S(Minimum) + "), players " + I2S(Base) + " + " + I2S(PerCp) + ".";
    }

    private static bool IsHuman(player p)
    {
      return GetPlayerController(p) == MAP_CONTROL_USER && GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING;
    }

    internal static int Cap(player p)
    {
      var data = p.GetPlayerData();
      var human = IsHuman(p);
      var flat = human ? Base : BotBase[AiApi.DifficultyLevel];
      var perCp = human ? PerCp : BotPerCp[AiApi.DifficultyLevel];
      var cap = flat + perCp * data.ControlPoints.Count;
      if (cap < Minimum)
      {
        cap = Minimum;
      }

      var max = data.Faction?.FoodMaximum ?? 0;
      return max > 0 && cap > max ? max : cap;
    }

    private static void ApplyAll()
    {
      var changed = false;
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (p.GetPlayerData().Faction == null)
        {
          continue;
        }

        var cap = Cap(p);
        if (GetPlayerState(p, PLAYER_STATE_FOOD_CAP_CEILING) != cap)
        {
          SetPlayerState(p, PLAYER_STATE_FOOD_CAP_CEILING, cap);
        }

        if (_shown[i] != cap)
        {
          _shown[i] = cap;
          changed = true;
        }
      }

      if (changed)
      {
        FactionMultiboard.RefreshFactionRows();
      }
    }
  }
}
