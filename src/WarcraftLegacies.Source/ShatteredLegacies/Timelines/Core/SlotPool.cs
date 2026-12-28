using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.89.0 (5.5 / N96-N97): slot lending around SplitFaction.FreeSlotOrder (P11=10, P14=13).
  // X2: Brann owns P18 (17) and reserves P15 (14) for the Legion impostor. P21/P22 join in a later step.
  // First user: the Forsaken split (ForsakenBetrayal). Short-lived callers (e.g. Nazjatar in 7.4) pass
  // reserveForForsaken: true so the Forsaken can always find a slot while their split can still happen.
  // Release / giving a slot back lands in Stop 3 (7.4) using the N96 per-slot state list in docs/DESIGN.md 19.1.
  internal static class SlotPool
  {
    internal const string RoleForsaken = "Forsaken";
    internal const string RoleNazjatar = "Nazjatar";

    private static string[] _roles = new string[24];
    internal static bool ForsakenPending = true;

    internal static int FreeSlotCount()
    {
      var count = 0;
      var order = SplitFaction.FreeSlotOrder;
      for (var i = 0; i < order.Length; i++)
      {
        if (IsSlotAvailable(order[i]))
        {
          count++;
        }
      }

      return count;
    }

    internal static bool CanLease(bool reserveForForsaken = false)
    {
      var need = reserveForForsaken && ForsakenPending ? 2 : 1;
      return FreeSlotCount() >= need;
    }

    internal static player Lease(string role, bool reserveForForsaken = false)
    {
      if (string.IsNullOrEmpty(role))
      {
        return null;
      }

      if (!CanLease(reserveForForsaken))
      {
        AiApi.LogPin("SlotPool.Lease(" + role + ") refused: free=" + I2S(FreeSlotCount())
                     + " reserveForForsaken=" + (reserveForForsaken ? "1" : "0")
                     + " forsakenPending=" + (ForsakenPending ? "1" : "0"));
        return null;
      }

      var order = SplitFaction.FreeSlotOrder;
      for (var i = 0; i < order.Length; i++)
      {
        var pid = order[i];
        if (!IsSlotAvailable(pid))
        {
          continue;
        }

        _roles[pid] = role;
        if (role == RoleForsaken)
        {
          ForsakenPending = false;
        }

        AiApi.LogPin("SlotPool.Lease(" + role + ") -> P" + I2S(pid + 1) + " (pid " + I2S(pid) + ")");
        return Player(pid);
      }

      return null;
    }

    internal static string RoleOf(player slot) => slot == null ? null : RoleOf(GetPlayerId(slot));

    internal static string RoleOf(int pid) => pid >= 0 && pid < 24 ? _roles[pid] : null;

    internal static bool IsLeased(int pid) => !string.IsNullOrEmpty(RoleOf(pid));

    internal static void MarkForsakenDone()
    {
      if (ForsakenPending)
      {
        ForsakenPending = false;
        AiApi.LogPin("SlotPool: Forsaken split no longer pending");
      }
    }

    // Pure check matching SplitFaction.FindFreeSlot plus pool lease state.
    private static bool IsSlotAvailable(int pid)
    {
      if (pid < 0 || pid >= 24 || !string.IsNullOrEmpty(_roles[pid]))
      {
        return false;
      }

      var s = Player(pid);
      return s.GetPlayerData().Faction == null
             && (GetPlayerSlotState(s) != PLAYER_SLOT_STATE_PLAYING || GetPlayerController(s) == MAP_CONTROL_COMPUTER);
    }

    internal static void ResetForTest()
    {
      for (var i = 0; i < 24; i++)
      {
        _roles[i] = null;
      }

      ForsakenPending = true;
    }
  }
}
