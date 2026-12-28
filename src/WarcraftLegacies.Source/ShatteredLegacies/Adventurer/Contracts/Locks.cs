using System.Collections.Generic;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Anti-abuse lock table for Brann contracts (BRANN_PLAN.md 4.1, 4.5, G3-G6).
  // - Max 2 active contracts, max 1 active Regional Contract (G3)
  // - Pair lock (client <-> aggressor, both directions, all regions): 15 turns (G5)
  // - Region lock (everybody): 4 turns (G5)
  // - Client cooldown after completed contract: 10 turns (G6)
  // - Abandoned contract type lock for Brann: 10 turns (4.3)
  // - Contracts against Ironforge are never allowed (rule 6)
  internal static class Locks
  {
    internal const int PairLockTurns = 15;
    internal const int RegionLockTurns = 4;
    internal const int ClientCooldownTurns = 10;
    internal const int AbandonTypeLockTurns = 10;
    internal const int MaxActiveContracts = 2;
    internal const int MaxActiveRegional = 1;

    internal static Dictionary<int, int> PairUntilTurn = new();   // key = min*32 + max
    internal static int[] RegionUntilTurn = new int[10];
    internal static int[] ClientUntilTurn = new int[24];
    internal static Dictionary<string, int> TypeUntilTurn = new(); // contract code -> turn
    internal static Dictionary<int, string> LastSweetenerByClient = new(); // pid -> sweetener id

    internal static int PairKey(int slotA, int slotB)
    {
      return slotA < slotB ? slotA * 32 + slotB : slotB * 32 + slotA;
    }

    internal static bool IsPairLocked(int slotA, int slotB, int turn)
    {
      if (slotA < 0 || slotB < 0)
      {
        return false;
      }

      return PairUntilTurn.TryGetValue(PairKey(slotA, slotB), out var until) && turn < until;
    }

    internal static bool IsRegionLocked(int region, int turn)
    {
      return region > 0 && region < RegionUntilTurn.Length && turn < RegionUntilTurn[region];
    }

    internal static bool IsClientOnCooldown(int clientSlot, int turn)
    {
      return clientSlot >= 0 && clientSlot < 24 && turn < ClientUntilTurn[clientSlot];
    }

    internal static bool IsTypeLocked(string code, int turn)
    {
      return !string.IsNullOrEmpty(code) && TypeUntilTurn.TryGetValue(code, out var until) && turn < until;
    }

    internal static void LockPair(int slotA, int slotB, int turn)
    {
      if (slotA >= 0 && slotB >= 0)
      {
        PairUntilTurn[PairKey(slotA, slotB)] = turn + PairLockTurns;
      }
    }

    internal static void LockRegion(int region, int turn)
    {
      if (region > 0 && region < RegionUntilTurn.Length)
      {
        RegionUntilTurn[region] = turn + RegionLockTurns;
      }
    }

    internal static void LockClient(int clientSlot, int turn)
    {
      if (clientSlot >= 0 && clientSlot < 24)
      {
        ClientUntilTurn[clientSlot] = turn + ClientCooldownTurns;
      }
    }

    internal static void LockAbandonedType(string code, int turn)
    {
      if (!string.IsNullOrEmpty(code))
      {
        TypeUntilTurn[code] = turn + AbandonTypeLockTurns;
      }
    }

    internal static bool CanAcceptNew(int activeCount, int activeRegionalCount, bool isRegional)
    {
      if (activeCount >= MaxActiveContracts)
      {
        return false;
      }

      if (isRegional && activeRegionalCount >= MaxActiveRegional)
      {
        return false;
      }

      return true;
    }

    internal static bool CanUseSweetener(int clientSlot, string sweetenerId)
    {
      if (string.IsNullOrEmpty(sweetenerId) || sweetenerId == "none")
      {
        return true;
      }

      return !LastSweetenerByClient.TryGetValue(clientSlot, out var last) || last != sweetenerId;
    }

    internal static void RecordSweetener(int clientSlot, string sweetenerId)
    {
      if (!string.IsNullOrEmpty(sweetenerId) && sweetenerId != "none")
      {
        LastSweetenerByClient[clientSlot] = sweetenerId;
      }
    }

    internal static void ResetForTest()
    {
      PairUntilTurn.Clear();
      for (var i = 0; i < RegionUntilTurn.Length; i++)
      {
        RegionUntilTurn[i] = 0;
      }

      for (var i = 0; i < ClientUntilTurn.Length; i++)
      {
        ClientUntilTurn[i] = 0;
      }

      TypeUntilTurn.Clear();
      LastSweetenerByClient.Clear();
    }
  }
}
