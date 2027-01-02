using System;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.89.5: Hidden 3-slot dynamic pool around SplitFaction.FreeSlotOrder (P11=10, P14=13, P21=20).
  // None of these pool slots appear in the lobby (Info.json Force 6 "NPC" keeps them out of Force 0 alliances).
  // - Permanent leases (e.g. ForsakenBetrayal) are protected by reserveForForsaken: true AND automatic preemption:
  //   if all 3 pool slots are ever busy when a permanent lease arrives, SlotPool calls the registered onPreempt
  //   callback on a temporary lease (e.g. NazjatarAlarmBot) to free a slot immediately.
  // - Temporary leases (e.g. Awakened Nazjatar) register an onPreempt callback and release back to free via Release().
  internal static class SlotPool
  {
    internal const string RoleForsaken = "Forsaken";
    internal const string RoleNazjatar = "Nazjatar";

    private static string[] _roles = new string[24];
    private static Action[] _preempt = new Action[24];
    private static bool _preempting;
    internal static bool ForsakenPending = true;
    internal static string LastReleaseError = "";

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

    internal static player Lease(string role, bool reserveForForsaken = false, Action onPreempt = null)
    {
      if (string.IsNullOrEmpty(role))
      {
        return null;
      }

      // Permanent / priority callers (reserveForForsaken == false) preempt a temporary lease if all pool slots are busy.
      if (!CanLease(reserveForForsaken) && !reserveForForsaken && !_preempting)
      {
        TryPreemptTemporary(role);
      }

      if (!CanLease(reserveForForsaken))
      {
        AiApi.LogPin("SlotPool.Lease(" + role + ") refused: free=" + I2S(FreeSlotCount())
                     + " reserveForForsaken=" + (reserveForForsaken ? "1" : "0")
                     + " forsakenPending=" + (ForsakenPending ? "1" : "0")
                     + " [" + DebugSummary() + "]");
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
        _preempt[pid] = onPreempt;
        if (role == RoleForsaken)
        {
          ForsakenPending = false;
        }

        AiApi.LogPin("SlotPool.Lease(" + role + ") -> P" + I2S(pid + 1) + " (pid " + I2S(pid) + ")");
        return Player(pid);
      }

      return null;
    }

    private static void TryPreemptTemporary(string incomingRole)
    {
      _preempting = true;
      var order = SplitFaction.FreeSlotOrder;
      for (var i = 0; i < order.Length; i++)
      {
        var pid = order[i];
        var cb = _preempt[pid];
        if (cb != null && !string.IsNullOrEmpty(_roles[pid]))
        {
          var victim = _roles[pid];
          AiApi.LogPin("SlotPool: preempting " + victim + " on P" + I2S(pid + 1) + " for " + incomingRole);
          cb();
          if (FreeSlotCount() > 0)
          {
            break;
          }
        }
      }

      _preempting = false;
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

    internal static string DebugSummary()
    {
      var s = "";
      var order = SplitFaction.FreeSlotOrder;
      for (var i = 0; i < order.Length; i++)
      {
        var pid = order[i];
        var p = Player(pid);
        var role = string.IsNullOrEmpty(_roles[pid]) ? "free" : _roles[pid];
        var fac = p.GetPlayerData().Faction?.Name ?? "-";
        var units = CountUnitsOf(p);
        if (s != "")
        {
          s += " | ";
        }

        s += "P" + I2S(pid + 1) + ":" + role + "(fac=" + fac + ",u=" + I2S(units) + ",bot=" + (AiApi.IsBot(p) ? "1" : "0") + ")";
      }

      s += " | " + EventSlot.DebugStatus();
      s += " | forsakenPending=" + (ForsakenPending ? "1" : "0");
      return s;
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

    // 0.89.5: releases a leased slot back to the pool ONLY after verifying:
    // no living units, no control points, no faction, no team, no bot. Never calls Faction.Defeat() (removes player).
    internal static bool Release(player slot, Team tempTeam = null)
    {
      LastReleaseError = "";
      if (slot == null)
      {
        LastReleaseError = "null slot";
        return false;
      }

      var pid = GetPlayerId(slot);
      if (pid < 0 || pid >= 24)
      {
        LastReleaseError = "invalid pid " + I2S(pid);
        return false;
      }

      // 1. Stop bot, clear bot state, and remove any Hourglass owned by this slot so Watch() cannot respawn it
      AiApi.StopBot(slot);
      AiApi.ResetOnSwap(slot);
      Hourglass.Remove(slot);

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

      if (pd.ControlPoints.Count == 0 && pd.BaseIncome != 0)
      {
        pd.BaseIncome = 0;
      }

      SetPlayerState(slot, PLAYER_STATE_RESOURCE_GOLD, 0);
      SetPlayerState(slot, PLAYER_STATE_RESOURCE_LUMBER, 0);
      SetPlayerName(slot, "NPC");

      // 5. Post-check: free ONLY if no living units, no CPs, no faction, no team, no bot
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
        _preempt[pid] = null;
        AiApi.LogPin("SlotPool.Release(" + oldRole + ") -> P" + I2S(pid + 1) + " FREE");
      }
      else
      {
        LastReleaseError = "P" + I2S(pid + 1)
                           + " units=" + I2S(remainingUnits)
                           + " cps=" + I2S(pd.ControlPoints.Count)
                           + " fac=" + (pd.Faction != null ? "1" : "0")
                           + " team=" + (pd.Team != null ? "1" : "0")
                           + " bot=" + (AiApi.IsBot(slot) ? "1" : "0");
        AiApi.LogPin("SlotPool.Release FAILED post-check on " + LastReleaseError);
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
        if (GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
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
        _preempt[i] = null;
      }

      _preempting = false;
      ForsakenPending = true;
      LastReleaseError = "";
    }
  }
}
