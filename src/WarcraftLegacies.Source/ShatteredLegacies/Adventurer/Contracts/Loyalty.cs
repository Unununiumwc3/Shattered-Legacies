using MacroTools.Extensions;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Weighted loyalty counter:
  // Default weights stored in half-points so integer math stays exact:
  // Normal contracts: S=1.0 (2), M=2.0 (4), L=3.0 (6). Ironforge DW commissions: half weight (S=0.5 (1), M=1.0 (2), L=1.5 (3)).
  // Scoreboard line: "Explorers' League: Quel'thalas 3, Ironforge 1.5" or "Explorers' League: Sworn to Quel'thalas".
  internal static class Loyalty
  {
    internal static int[] NormalWeightsHalfPts = { 2, 4, 6 }; // S=1, M=2, L=3 (x2)
    internal static int[] DwarvenWeightsHalfPts = { 1, 2, 3 }; // Ironforge commissions = half (x2)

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

    internal static int ComputeWeightHalfPts(int size, bool isDwarvenCommission)
    {
      var idx = size < 0 ? 0 : (size > 2 ? 2 : size);
      return isDwarvenCommission ? DwarvenWeightsHalfPts[idx] : NormalWeightsHalfPts[idx];
    }

    internal static void RecordContractComplete(int clientSlot, int size, bool isDwarvenCommission)
    {
      if (clientSlot < 0 || clientSlot >= 24)
      {
        return;
      }

      AdventurerState.Points[clientSlot] += ComputeWeightHalfPts(size, isDwarvenCommission);
    }

    internal static string FormatScoreboardLine()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return null;
      }

      if (AdventurerState.SideSlot >= 0)
      {
        var sworn = Player(AdventurerState.SideSlot).GetPlayerData().Faction?.Name ?? ("P" + I2S(AdventurerState.SideSlot + 1));
        return "Explorers' League: Sworn to " + sworn;
      }

      var parts = "";
      for (var i = 0; i < 24; i++)
      {
        var hp = AdventurerState.Points[i];
        if (hp <= 0)
        {
          continue;
        }

        var fac = Player(i).GetPlayerData().Faction;
        var name = fac != null ? fac.Name : ("P" + I2S(i + 1));
        var val = (hp % 2 == 0) ? I2S(hp / 2) : (I2S(hp / 2) + ".5");
        parts += (parts.Length > 0 ? ", " : "") + name + " " + val;
      }

      return parts.Length > 0 ? "Explorers' League: " + parts : null;
    }
  }
}
