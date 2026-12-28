using MacroTools.Extensions;
using MacroTools.Factions;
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

    // 0.89.0 (7.4): releases a leased slot back to the pool ONLY after verifying:
    // no units, no control points, no faction, no team, no bot. Never calls Faction.Defeat() (removes player).
    internal static bool Release(player slot, Team tempTeam = null)
    {
      if (slot == null)
      {
        return false;
      }

      var pid = GetPlayerId(slot);
      if (pid < 0 || pid >= 24)
      {
        return false;
      }

      // 1. Stop bot & clear bot state
      AiApi.StopBot(slot);
      AiApi.ResetOnSwap(slot);

      // 2. Hand any CPs held by this slot to Neutral Hostile
      var pd = slot.GetPlayerData();
      var nh = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var cps = new System.Collections.Generic.List<MacroTools.ControlPoints.ControlPoint>(pd.ControlPoints);
      for (var i = 0; i < cps.Count; i++)
      {
        if (cps[i]?.Unit != null)
        {
          SetUnitOwner(cps[i].Unit, nh, true);
        }
      }

      // 3. Remove all remaining units of this slot
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, slot, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) != 0)
        {
          RemoveUnit(u);
        }
      }

      DestroyGroup(g);

      // 4. Take faction, team and name off the slot (and unregister faction/tempTeam so future wakes reuse cleanly)
      var oldFac = pd.Faction;
      if (oldFac != null)
      {
        pd.Faction = null;
        FactionManager.Unregister(oldFac);
      }

      pd.SetTeam(null);
      if (tempTeam != null)
      {
        FactionManager.Unregister(tempTeam);
      }

      SetPlayerState(slot, PLAYER_STATE_RESOURCE_GOLD, 0);
      SetPlayerState(slot, PLAYER_STATE_RESOURCE_LUMBER, 0);
      SetPlayerName(slot, "NPC");

      // 5. Post-check: free ONLY if no units, no CPs, no faction, no team, no bot
      var remainingUnits = CountUnitsOf(slot);
      var clean = remainingUnits == 0
                  && pd.ControlPoints.Count == 0
                  && pd.Faction == null
                  && pd.Team == null
                  && !AiApi.IsBot(slot);

      if (clean)
      {
        var oldRole = _roles[pid] ?? "";
        _roles[pid] = null;
        AiApi.LogPin("SlotPool.Release(" + oldRole + ") -> P" + I2S(pid + 1) + " FREE");
      }
      else
      {
        AiApi.LogPin("SlotPool.Release FAILED post-check on P" + I2S(pid + 1)
                     + " units=" + I2S(remainingUnits)
                     + " cps=" + I2S(pd.ControlPoints.Count)
                     + " fac=" + (pd.Faction != null ? "1" : "0")
                     + " team=" + (pd.Team != null ? "1" : "0")
                     + " bot=" + (AiApi.IsBot(slot) ? "1" : "0"));
      }

      return clean;
    }

    private static int CountUnitsOf(player slot)
    {
      var count = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, slot, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) != 0)
        {
          count++;
        }
      }

      DestroyGroup(g);
      return count;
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
