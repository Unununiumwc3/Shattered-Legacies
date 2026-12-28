using MacroTools.Extensions;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Loyalty counter (BRANN_PLAN.md 4.1 rule 8, step 3, P11).
  // Every completed contract gives Points[clientSlot] += 1, EXCEPT Ironforge's DW commissions (until Stop 3 weights).
  // Shown as one scoreboard line: "Explorers' League: Quel'thalas 3, Ironforge 2".
  internal static class Loyalty
  {
    private static bool _setup;

    internal static void Setup()
    {
      if (_setup)
      {
        return;
      }

      _setup = true;
      ScoreboardLines.Add(FormatScoreboardLine);
    }

    internal static void RecordContractComplete(int clientSlot, bool isDwarvenCommission)
    {
      if (clientSlot < 0 || clientSlot >= 24 || isDwarvenCommission)
      {
        return;
      }

      AdventurerState.Points[clientSlot]++;
    }

    internal static string FormatScoreboardLine()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return null;
      }

      var parts = "";
      for (var i = 0; i < 24; i++)
      {
        var pts = AdventurerState.Points[i];
        if (pts <= 0)
        {
          continue;
        }

        var fac = Player(i).GetPlayerData().Faction;
        var name = fac != null ? fac.Name : ("P" + I2S(i + 1));
        parts += (parts.Length > 0 ? ", " : "") + name + " " + I2S(pts);
      }

      return parts.Length > 0 ? "Explorers' League: " + parts : null;
    }
  }
}
