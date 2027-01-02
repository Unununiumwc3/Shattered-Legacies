using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons
{
  // 0.89.0: Awakened Nazjatar as a real temporary bot faction (switch Features.NazjatarBot).
  // - Wakes on the 3rd bell (or -nagawake): leases a slot via SlotPool.Lease(RoleNazjatar, reserveForForsaken: true),
  //   solo hostile team ("Awakened Nazjatar", hostile to ALL players good & evil, no vassal, no refugee camp, not counted
  //   for TeamVictory), calls shared NazjatarFallback.GrantBaseAndArmy(slot), starts bot via AiApi.TakeOver(slot).
  // - Falls back to coastal landings if Features.NazjatarBot is false or no pool slot is free.
  // - Going home (tide gate closed, Behemoth dead, 12 turns elapsed, Black Empire fallback arriving, or -nagahome):
  //   announces, stops bot, removes units, returns CPs to Neutral Hostile, rebuilds dormant base, restores creeps,
  //   closes gates via VoidDungeons.Close(Nazjatar), and releases slot via SlotPool.Release(slot, _soloTeam).
  internal static class NazjatarAlarmBot
  {
    internal const int MaxAwakeTurns = 12;

    internal static bool IsAwake;
    internal static bool LandingsActive;
    internal static player LeasedSlot;
    internal static int WakeCount;
    internal static int HomeCount;

    private static Team _soloTeam;
    private static int _wokeAtTurn;
    private static int _lastLandingTurn;
    private static int _coastIdx;
    private static AiRepeat _watchTask;
    private static bool _cmdsRegistered;

    private static float[] _coastX = { 10432f, -6784f, 5088f, -10880f, 6528f, -16448f };
    private static float[] _coastY = { -22272f, -9376f, -7584f, -4032f, 14848f, 7104f };

    internal static void Setup()
    {
      if (_cmdsRegistered)
      {
        return;
      }

      _cmdsRegistered = true;
      AiApi.RegisterDebugCommand("-nagawake", () => AiApi.Safe("nagawake cmd", () =>
      {
        var p = GetTriggerPlayer();
        var ok = Wake(true);
        DisplayTimedTextToPlayer(p, 0, 0, 12, ok
          ? "|cffffcc00-nagawake:|r " + (LeasedSlot != null
            ? "Awakened Nazjatar plays on slot P" + I2S(GetPlayerId(LeasedSlot) + 1) + "."
            : "no slot free -- coastal landings instead.")
          : "|cffff6600-nagawake:|r could not wake (already awake, permanent fallback active, or no slot free).");
      }));

      AiApi.RegisterDebugCommand("-nagahome", () => AiApi.Safe("nagahome cmd", () =>
      {
        var p = GetTriggerPlayer();
        if (!IsAwake && !LandingsActive)
        {
          DisplayTimedTextToPlayer(p, 0, 0, 12, "|cffff6600-nagahome:|r Nazjatar is not awake.");
          return;
        }

        var ok = GoHomeNow("Recalled by -nagahome.");
        DisplayTimedTextToPlayer(p, 0, 0, 12, ok
          ? "|cffffcc00-nagahome:|r Nazjatar returned home cleanly. Free pool slots: " + I2S(SlotPool.FreeSlotCount()) + "."
          : "|cffff6600-nagahome:|r Nazjatar withdrew, but SlotPool release failed (" + SlotPool.LastReleaseError + ").");
      }));

      AiApi.RegisterDebugCommand("-slotpool", () => AiApi.Safe("slotpool cmd", () =>
      {
        DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 15, "|cffffcc00-slotpool:|r " + SlotPool.DebugSummary());
      }));
    }

    internal static void WakeFromThirdBell()
    {
      Wake(false);
    }

    internal static bool Wake(bool forceDebug)
    {
      if (IsAwake || LandingsActive || NazjatarFallback.IsPermanentFallbackActive)
      {
        return false;
      }

      _wokeAtTurn = GameTimeManager.Turn;
      BrannDungeons.ResetLevers();

      // -nagawake tries the bot even while the switch is off: that is what the command is for
      if ((Features.NazjatarBot || forceDebug) && SlotPool.CanLease(reserveForForsaken: true))
      {
        var slot = SlotPool.Lease(SlotPool.RoleNazjatar, reserveForForsaken: true,
          onPreempt: () => GoHomeNow("Preempted by priority faction split."));
        if (slot != null)
        {
          LeasedSlot = slot;
          IsAwake = true;
          WakeCount++;

          _soloTeam = new Team("Awakened Nazjatar");
          FactionManager.Register(_soloTeam);

          // the order of SplitFaction: player first, then the registration (its quests need a player), then the bot
          var nagaFac = new NazjatarFaction();
          slot.GetPlayerData().SetTeam(_soloTeam);
          slot.GetPlayerData().Faction = nagaFac;
          SwapFaction.NameSlot(slot, nagaFac);
          SplitFaction.UnallyOutsideTeam(slot); // hostile to everybody
          SetPlayerState(slot, PLAYER_STATE_RESOURCE_GOLD, 600);
          SetPlayerState(slot, PLAYER_STATE_RESOURCE_LUMBER, 0);

          SwapFaction.RegisterArriving(nagaFac);
          BrannDungeons.HideNazjatarCreeps();
          NazjatarFallback.GrantBaseAndArmy(slot);
          if (!AiApi.TakeOver(slot))
          {
            AiApi.LogPin("NazjatarAlarmBot: the bot could not take over P" + I2S(GetPlayerId(slot) + 1));
          }

          Tell.Story("Azshara is Awake", "Three bells ring under the sea, and Queen Azshara opens her eyes. Nazjatar marches against every coast!");
          StartWatch();
          AiApi.LogPin("NazjatarAlarmBot WAKE #" + I2S(WakeCount) + " on P" + I2S(GetPlayerId(slot) + 1));
          return true;
        }
      }

      // Fallback when Features.NazjatarBot is false or no pool slot is available: coastal landings
      LandingsActive = true;
      _lastLandingTurn = _wokeAtTurn - 2;
      Tell.Story("Azshara is Awake", "Three bells ring under the sea. Naga raiders strike every coast of Azeroth!");
      StartWatch();
      AiApi.LogPin("NazjatarAlarmBot fallback coastal landings started");
      return true;
    }

    internal static bool GoHomeNow(string reason)
    {
      if (!IsAwake && !LandingsActive)
      {
        return false;
      }

      _watchTask?.Stop();
      _watchTask = null;

      if (IsAwake && LeasedSlot != null)
      {
        var slot = LeasedSlot;
        var team = _soloTeam;
        LeasedSlot = null;
        _soloTeam = null;
        IsAwake = false;

        var released = SlotPool.Release(slot, team);
        BrannDungeons.SendEverybodyOut();
        NazjatarFallback.RebuildDormantBase();
        BrannDungeons.RestoreNazjatarCreeps();
        VoidDungeons.Close(VoidDungeons.Nazjatar);
        HomeCount++;

        Tell.Story("The Tide Gate is Shut", "The tide gate of Nazjatar is sealed once more. The naga host withdraws beneath the waves.");
        AiApi.LogPin("NazjatarAlarmBot HOME #" + I2S(HomeCount) + " released=" + (released ? "1" : "0") + " (" + reason + ")");
        return released;
      }

      LandingsActive = false;
      HomeCount++;
      Tell.Story("The Tide Gate is Shut", "The tide gate of Nazjatar is sealed once more. The coastal landings end.");
      AiApi.LogPin("NazjatarAlarmBot landings ended (" + reason + ")");
      return true;
    }

    private static void StartWatch()
    {
      _watchTask?.Stop();
      _watchTask = AiApi.Every("nazjatar alarm watch", 15f, TickWatch);
    }

    private static void TickWatch()
    {
      if (!IsAwake && !LandingsActive)
      {
        _watchTask?.Stop();
        _watchTask = null;
        return;
      }

      var turn = GameTimeManager.Turn;
      if (turn - _wokeAtTurn >= MaxAwakeTurns)
      {
        GoHomeNow("12 turns elapsed");
        return;
      }

      if (LandingsActive && turn - _lastLandingTurn >= 2)
      {
        _lastLandingTurn = turn;
        var cx = _coastX[_coastIdx % _coastX.Length];
        var cy = _coastY[_coastIdx % _coastY.Length];
        _coastIdx++;
        var cp = ContractSites.NearestCp(cx, cy, c => GetPlayerId(c.Owner) < 24);
        for (var i = 0; i < 8; i++)
        {
          var u = AdventurerUtil.SpawnRoamer(FourCC("nmyr"), cx + (i % 4) * 70f, cy + (i / 4) * 70f, 270f);
          UnitApplyTimedLife(u, AdventurerConfig.TimedLifeBuffId, 120f);
          if (cp != null)
          {
            IssuePointOrder(u, "attack", GetUnitX(cp.Unit), GetUnitY(cp.Unit));
          }
        }
      }
    }

    internal static void ResetForTest()
    {
      _watchTask?.Stop();
      _watchTask = null;
      IsAwake = false;
      LandingsActive = false;
      LeasedSlot = null;
      _soloTeam = null;
      WakeCount = 0;
      HomeCount = 0;
      _wokeAtTurn = 0;
    }
  }
}
