using System.Collections.Generic;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Pure gold escrow ledger for Brann contracts (BRANN_PLAN.md 4.1, 4.3, PLAN_0.89 6.1).
  // Guarantees exact gold conservation across all four contract ends (Complete, Failed, Abandoned, Void)
  // plus Posted -> Expired. Every deposit matches exactly one settlement.
  internal static class Escrow
  {
    internal sealed class Entry
    {
      internal int Id;
      internal int ClientSlot;
      internal int ClientPaid;   // exact gold deducted from client (after Aid Ledger modifier)
      internal int BaseFee;      // fixed fee Brann earns on Complete (60 / 120 / 200)
      internal bool Settled;
    }

    internal static Dictionary<int, Entry> Entries = new();
    internal static int TotalDeposited;
    internal static int TotalPaidToBrann;
    internal static int TotalRefundedToClients;
    internal static int TotalLeagueDelta; // Aid Ledger surcharge (+) or subsidy (-)

    internal static bool Deposit(int contractId, int clientSlot, int clientPaid, int baseFee)
    {
      if (clientPaid < 0 || baseFee < 0 || Entries.ContainsKey(contractId))
      {
        return false;
      }

      Entries[contractId] = new Entry
      {
        Id = contractId,
        ClientSlot = clientSlot,
        ClientPaid = clientPaid,
        BaseFee = baseFee,
        Settled = false
      };
      TotalDeposited += clientPaid;
      return true;
    }

    // Complete: Brann receives baseFee; difference (clientPaid - baseFee) goes to/from the League (B 15.2).
    internal static int SettleComplete(int contractId, out int clientRefund)
    {
      clientRefund = 0;
      if (!Entries.TryGetValue(contractId, out var e) || e.Settled)
      {
        return 0;
      }

      e.Settled = true;
      TotalPaidToBrann += e.BaseFee;
      TotalLeagueDelta += e.ClientPaid - e.BaseFee;
      return e.BaseFee;
    }

    // Failed: client gets 50% of what they paid back; remainder absorbed by League; Brann gets 0 gold.
    internal static int SettleFailed(int contractId)
    {
      if (!Entries.TryGetValue(contractId, out var e) || e.Settled)
      {
        return 0;
      }

      e.Settled = true;
      var refund = e.ClientPaid / 2;
      TotalRefundedToClients += refund;
      TotalLeagueDelta += e.ClientPaid - refund;
      return refund;
    }

    // Abandoned / Void / Expired: client receives 100% of what they paid back; Brann gets 0 gold.
    internal static int SettleFullRefund(int contractId)
    {
      if (!Entries.TryGetValue(contractId, out var e) || e.Settled)
      {
        return 0;
      }

      e.Settled = true;
      TotalRefundedToClients += e.ClientPaid;
      return e.ClientPaid;
    }

    internal static int HeldAmount()
    {
      var sum = 0;
      foreach (var kv in Entries)
      {
        if (!kv.Value.Settled)
        {
          sum += kv.Value.ClientPaid;
        }
      }

      return sum;
    }

    // Conservation invariant: TotalDeposited == HeldAmount() + TotalPaidToBrann + TotalRefundedToClients + TotalLeagueDelta
    internal static bool IsBalanced()
    {
      return TotalDeposited == HeldAmount() + TotalPaidToBrann + TotalRefundedToClients + TotalLeagueDelta;
    }

    internal static void ResetForTest()
    {
      Entries.Clear();
      TotalDeposited = 0;
      TotalPaidToBrann = 0;
      TotalRefundedToClients = 0;
      TotalLeagueDelta = 0;
    }
  }
}
