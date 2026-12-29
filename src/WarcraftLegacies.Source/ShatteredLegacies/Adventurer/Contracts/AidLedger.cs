using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.2 (E6): Aid Ledger per CLIENT FACTION (not per team), so six Great Alliance kingdoms do not share one
  // account and a Great Alliance break or team rename never wipes history.
  internal static class AidLedger
  {
    internal const int WindowTurns = 20;

    internal sealed class Entry
    {
      internal string ClientName;
      internal int Turn;
      internal int Av;
    }

    internal static List<Entry> Records = new();

    internal static void Record(player beneficiary, int av)
    {
      if (beneficiary == null || av <= 0)
      {
        return;
      }

      var fac = beneficiary.GetPlayerData().Faction;
      var name = fac != null ? fac.Name : ("P" + I2S(GetPlayerId(beneficiary) + 1));
      RecordForClient(name, GameTimeManager.Turn, av);
    }

    internal static void RecordForClient(string clientName, int turn, int av)
    {
      if (string.IsNullOrEmpty(clientName) || av <= 0)
      {
        return;
      }

      Records.Add(new Entry { ClientName = clientName, Turn = turn, Av = av });
    }

    internal static int ClientAv(string clientName, int currentTurn)
    {
      var cutoff = currentTurn - WindowTurns;
      var sum = 0;
      for (var i = 0; i < Records.Count; i++)
      {
        var r = Records[i];
        if (r.Turn >= cutoff && r.ClientName == clientName)
        {
          sum += r.Av;
        }
      }

      return sum;
    }

    // Pure fee modifier calculation: 75, 100, 125, or 150. Sets blocksLarge = true when delta > 400.
    internal static int FeePercentPure(int clientAv, float avgGoodClientAv, out bool blocksLarge)
    {
      var delta = clientAv - avgGoodClientAv;
      if (delta > 400f)
      {
        blocksLarge = true;
        return 150;
      }

      blocksLarge = false;
      if (delta >= 200f)
      {
        return 125;
      }

      if (delta < -200f)
      {
        return 75;
      }

      return 100;
    }

    internal static int AdjustedFee(player client, int baseFee, out bool blocksLarge)
    {
      blocksLarge = false;
      if (client == null)
      {
        return baseFee;
      }

      var fac = client.GetPlayerData().Faction;
      var clientName = fac != null ? fac.Name : ("P" + I2S(GetPlayerId(client) + 1));
      var turn = GameTimeManager.Turn;
      var goodClients = new List<string>();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!Diplomacy.MayHire(p))
        {
          continue;
        }

        var f = p.GetPlayerData().Faction;
        var n = f != null ? f.Name : ("P" + I2S(i + 1));
        if (!goodClients.Contains(n))
        {
          goodClients.Add(n);
        }
      }

      if (goodClients.Count == 0)
      {
        return baseFee;
      }

      var total = 0;
      for (var i = 0; i < goodClients.Count; i++)
      {
        total += ClientAv(goodClients[i], turn);
      }

      var avg = total / (float)goodClients.Count;
      var pct = FeePercentPure(ClientAv(clientName, turn), avg, out blocksLarge);
      return (baseFee * pct) / 100;
    }

    internal static void ResetForTest()
    {
      Records.Clear();
    }
  }
}
