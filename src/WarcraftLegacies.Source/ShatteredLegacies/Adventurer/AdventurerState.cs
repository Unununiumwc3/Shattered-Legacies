using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: shared state for Brann Bronzebeard.
  // All fields are internal static without readonly (CSharp.lua limit rule, LESSONS 7).
  internal static class AdventurerState
  {
    internal const int StandingNeutral = 0;
    internal const int StandingUndead = 1;
    internal const int StandingJoined = 2;

    internal static bool Active;
    internal static bool IsHuman;
    internal static player Owner;
    internal static unit Hero;

    internal static int Standing;
    internal static int SideSlot = -1;
    internal static bool[] HostileTo = new bool[24];
    internal static int[] Points = new int[24];

    internal static int KillsByScourge;
    internal static int Corruption;
    internal static int ProtectedUntilTurn;

    // Revival hearth (last visited workshop; starts at Ironforge)
    internal static float LastWorkshopX = AdventurerConfig.IronforgeX;
    internal static float LastWorkshopY = AdventurerConfig.IronforgeY;
    internal static string LastWorkshopName = "Ironforge";
    internal static bool Reviving;

    // Active kit state
    internal static unit BeaconUnit;
    internal static int BeaconLevel;
    internal static float BeaconExpiresAt;
    internal static unit WatcherUnit;
    internal static bool WatcherSlamUsed;
    internal static bool Mounted;
    internal static bool GryphonUnlocked;
    internal static unit GryphonUnit;
    internal static bool InTransit;
    internal static bool InArenaOrDungeon;
    internal static float Clock;

    // World & progression tracking
    internal static int DigsCompleted;
    internal static int OddJobsCompleted;
    internal static int CollectionsCompleted;
    internal static int LastSiteIndex = -1;
    internal static int LastSiteType = -1;

    // Dump telemetry (B step 1)
    internal static int Deaths;
    internal static float DistanceWalked;
    internal static float LastPosX;
    internal static float LastPosY;
    internal static bool HasLastPos;
    internal static List<string> Killers = new();

    internal static bool IsSlotPlayingInLobby()
    {
      if (!Features.Brann)
      {
        return false;
      }

      var p = Player(AdventurerConfig.BrannSlot);
      return GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING;
    }

    internal static bool IsHumanInLobby()
    {
      if (!Features.Brann)
      {
        return false;
      }

      var p = Player(AdventurerConfig.BrannSlot);
      return GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING
             && GetPlayerController(p) == MAP_CONTROL_USER;
    }

    internal static void Reset()
    {
      Active = false;
      IsHuman = false;
      Owner = null;
      Hero = null;
      Standing = StandingNeutral;
      SideSlot = -1;
      for (var i = 0; i < 24; i++)
      {
        HostileTo[i] = false;
        Points[i] = 0;
      }

      KillsByScourge = 0;
      Corruption = 0;
      ProtectedUntilTurn = 0;
      LastWorkshopX = AdventurerConfig.IronforgeX;
      LastWorkshopY = AdventurerConfig.IronforgeY;
      LastWorkshopName = "Ironforge";
      Reviving = false;
      BeaconUnit = null;
      BeaconLevel = 0;
      BeaconExpiresAt = 0f;
      WatcherUnit = null;
      WatcherSlamUsed = false;
      Mounted = false;
      GryphonUnlocked = false;
      GryphonUnit = null;
      InTransit = false;
      InArenaOrDungeon = false;
      Clock = 0f;
      DigsCompleted = 0;
      OddJobsCompleted = 0;
      CollectionsCompleted = 0;
      LastSiteIndex = -1;
      LastSiteType = -1;
      Deaths = 0;
      DistanceWalked = 0f;
      LastPosX = 0f;
      LastPosY = 0f;
      HasLastPos = false;
      Killers.Clear();
    }
  }
}
