using MacroTools.Extensions;
using MacroTools.UserInterface;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.80.5 (TODO C4, maintainer): THE FOOD CAP COMES FROM CONTROL POINTS, for everyone (humans and bots alike).
  //   cap = max(Minimum, Base + PerCp x held CPs), at most the faction's food maximum (WL's FoodMaximum: 200, 250 for
  //   the Legion / Scourge / Fel Horde ..., 60 for the Centaur and the Harpies).
  // Food buildings (and the CPs' own +3 food) are still needed -- but only up to that cap: the cap is WC3's food
  // ceiling (PLAYER_STATE_FOOD_CAP_CEILING), set every 2 s (WL's Faction sets it to FoodMaximum when a faction
  // arrives; the next pass corrects it). The scoreboard's food column shows it ([SL] FactionMultiboard.FoodCap); every
  // CP's tooltip names the rule (tools/shattered-legacies/content/cp_food_tooltips.py). Heroes cost no food
  // (tools/shattered-legacies/content/hero_food.py).
  internal static class FoodCap
  {
    internal const int Minimum = 50;
    internal const int Base = 50;
    internal const int PerCp = 5;
    internal const float Every = 2f;

    private static readonly int[] _shown = new int[24];

    internal static void Setup()
    {
      FactionMultiboard.FoodCap = Cap;
      AiApi.Every("food cap", Every, ApplyAll);
    }

    internal static int Cap(player p)
    {
      var data = p.GetPlayerData();
      var cap = Base + PerCp * data.ControlPoints.Count;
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
