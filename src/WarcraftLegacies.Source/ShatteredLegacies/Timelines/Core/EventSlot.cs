using System;
using MacroTools.ControlPoints;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.89.5: Merged non-bot scripted-events slot on P22 (index 21, lobby slot "NPC Events").
  // Owns short-lived scripted non-faction actors (Tauren Kodo Caravan, Brann Legion Impostor, future events) so they
  // share one dedicated computer slot instead of burning separate player slots. Always reserved out of bot AI via
  // AiApi.ReserveSlot(SlotPid). Renames P22 dynamically in-game per active event and restores "NPC Events" + neutral
  // alliances on release.
  internal static class EventSlot
  {
    internal const int SlotPid = 21; // P22 in 1-based lobby numbering ("NPC Events")
    internal const string DefaultName = "NPC Events";

    private static readonly alliancetype[] AllAlliances =
    {
      ALLIANCE_PASSIVE, ALLIANCE_HELP_REQUEST, ALLIANCE_HELP_RESPONSE, ALLIANCE_SHARED_XP, ALLIANCE_SHARED_SPELLS,
      ALLIANCE_SHARED_VISION, ALLIANCE_SHARED_CONTROL, ALLIANCE_SHARED_ADVANCED_CONTROL,
    };

    internal static string ActiveEvent = "";
    internal static bool IsBusy => ActiveEvent != "";
    internal static player Slot => Player(SlotPid);

    /// <summary>
    /// Acquires P22 for a scripted event. Returns null if another event currently holds P22.
    /// Resets all P0..P23 alliances first, renames P22 to <paramref name="eventName"/>, registers as non-capturing
    /// if requested, and invokes <paramref name="setupAlliances"/> to configure event-specific alliances.
    /// </summary>
    internal static player Acquire(string eventName, bool nonCapturing, Action<player> setupAlliances)
    {
      if (string.IsNullOrEmpty(eventName))
      {
        return null;
      }

      if (IsBusy && ActiveEvent != eventName)
      {
        AiApi.LogPin("EventSlot.Acquire(" + eventName + ") busy: held by " + ActiveEvent);
        return null;
      }

      var slot = Slot;
      ActiveEvent = eventName;
      ResetAlliances(slot, false);
      SetPlayerName(slot, eventName);
      if (nonCapturing)
      {
        ControlPointManager.Instance.NonCapturingPlayers.Add(slot);
      }

      if (setupAlliances != null)
      {
        setupAlliances(slot);
      }

      AiApi.LogPin("EventSlot.Acquire(" + eventName + ") -> P22 (pid 21)");
      return slot;
    }

    /// <summary>
    /// Releases P22 after an event finishes: removes any leftover units owned by P22, unregisters from
    /// NonCapturingPlayers, resets alliances to neutral passive, and restores the slot name to "NPC Events".
    /// </summary>
    internal static void Release(string eventName)
    {
      if (!IsBusy)
      {
        return;
      }

      if (!string.IsNullOrEmpty(eventName) && ActiveEvent != eventName)
      {
        AiApi.LogPin("EventSlot.Release(" + eventName + ") ignored: currently held by " + ActiveEvent);
        return;
      }

      var old = ActiveEvent;
      var slot = Slot;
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
      ControlPointManager.Instance.NonCapturingPlayers.Remove(slot);
      ResetAlliances(slot, true);
      SetPlayerName(slot, DefaultName);
      ActiveEvent = "";
      AiApi.LogPin("EventSlot.Release(" + old + ") -> P22 FREE");
    }

    internal static string DebugStatus()
    {
      return "P22(NPC Events)=" + (IsBusy ? ActiveEvent : "free");
    }

    private static void ResetAlliances(player slot, bool passive)
    {
      for (var i = 0; i < 24; i++)
      {
        if (i == SlotPid)
        {
          continue;
        }

        var other = Player(i);
        for (var a = 0; a < AllAlliances.Length; a++)
        {
          var val = passive && AllAlliances[a] == ALLIANCE_PASSIVE;
          SetPlayerAlliance(slot, other, AllAlliances[a], val);
          SetPlayerAlliance(other, slot, AllAlliances[a], val);
        }
      }
    }
  }
}
