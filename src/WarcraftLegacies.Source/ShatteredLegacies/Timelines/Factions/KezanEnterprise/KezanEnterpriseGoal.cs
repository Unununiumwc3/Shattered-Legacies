using MacroTools.Quests;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise.Quests;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise
{
  // 0.58 (maintainer), 0.89.2 only for the Cartel's own player: goal, oil and trade beside the scoreboard while it plays.
  internal static class KezanEnterpriseGoal
  {
    internal static QuestTradePrincesFortune Quest;

    // map setup: the lines are registered once; they stay empty until the Enterprise plays
    internal static void Setup()
    {
      ScoreboardLines.Add(Lines);
    }

    private static bool Playing()
    {
      if (Quest == null || KezanEnterpriseOil.Owner == null)
      {
        return false;
      }

      var fac = Quest.Gold.EligibleFactions.Count > 0 ? Quest.Gold.EligibleFactions[0] : null;
      return fac != null && fac.Player != null && fac.ScoreStatus != MacroTools.Factions.ScoreStatus.Defeated;
    }

    private static void Lines(player reader, TrackerLines lines)
    {
      if (!Playing() || reader != KezanEnterpriseOil.Owner)
      {
        return;
      }

      lines.Head("Bilgewater Cartel");
      lines.Pair("Goal", Quest.Progress == QuestProgress.Complete ? "reached"
        : I2S(Quest.Gold.Gold()) + " / " + I2S(Quest.Gold.Amount));
      lines.Pair("Oil", I2S(KezanEnterpriseOil.Oil()) + " (+" + I2S(KezanEnterpriseOil.OilRate) + "/min)");
      lines.Pair("Earned by trade", I2S(KezanEnterpriseTrade.Earned) + " gold");
    }
  }
}
