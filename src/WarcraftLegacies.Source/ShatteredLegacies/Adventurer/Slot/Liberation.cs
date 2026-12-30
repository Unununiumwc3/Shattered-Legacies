using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot
{
  // 0.89.0: Control Point liberation.
  // Brann never owns a CP. When his attack reduces a CP below capture threshold, ControlPointManager calls
  // ResolveCaptureOwner BEFORE SetOwner so the CP changes owner exactly ONCE.
  // Limit: 0.5x CP damage normally, 0x for 4 turns after liberating a CP.
  internal static class Liberation
  {
    internal const int CooldownTurns = 4;
    internal const int GoldReward = 40;
    internal const int FavorReward = 1;
    internal const int MilitiaCount = 4;
    internal const float MilitiaDuration = 90f;

    internal static int NextAllowedTurn;
    internal static int LiberationsCount;
    internal static Dictionary<int, int> LastGoodOwnerByCp = new(); // cpUnitTypeId -> pid
    private static bool _hooked;
    private static AiRepeat _trackTask;
    private static float _lastCdNoteClock = -10f;

    internal static void Setup()
    {
      if (_hooked)
      {
        return;
      }

      _hooked = true;
      AdventurerConfig.EnsureIds();
      ControlPointManager.CaptureDamageFactor = ComputeDamageFactor;
      ControlPointManager.ResolveCaptureOwner = ResolveOwner;
      SnapshotGoodOwners();
      _trackTask = AiApi.Every("brann cp owners", 5f, SnapshotGoodOwners);
    }

    internal static void Stop()
    {
      _trackTask?.Stop();
      _trackTask = null;
    }

    internal static void ResetForTest()
    {
      Stop();
      NextAllowedTurn = 0;
      LiberationsCount = 0;
      LastGoodOwnerByCp.Clear();
      _hooked = false;
      ControlPointManager.CaptureDamageFactor = null;
      ControlPointManager.ResolveCaptureOwner = null;
    }

    // Pure damage factor helper for headless testing (G2)
    internal static float DamageFactorFor(bool isBrannOwner, int currentTurn, int nextAllowedTurn)
    {
      if (!isBrannOwner)
      {
        return 1f;
      }

      if (currentTurn < nextAllowedTurn)
      {
        return 0f;
      }

      return AdventurerConfig.DmgVsCp;
    }

    // Pure priority resolver for headless testing (0.89.5):
    // Order: (1) active contract client if CP in contract region (ALWAYS wins for CP-conquer contracts!),
    // (2) Sworn Brann's sworn teammate, (3) nearest friendly ally owning closest CP (same landmass first, never skipping
    // leading team!), (4) last good owner if still friendly, (5) Ironforge if alive, (6) Neutral Hostile (-1).
    internal static int ResolveOwnerSlotPure(int swornSlot, int activeClientSlot, bool cpInContractRegion,
      int lastGoodSlot, bool lastGoodAlive, int nearestFriendlySlot, int ironforgeSlot)
    {
      if (activeClientSlot >= 0 && cpInContractRegion)
      {
        return activeClientSlot;
      }

      if (swornSlot >= 0)
      {
        return swornSlot;
      }

      if (nearestFriendlySlot >= 0)
      {
        return nearestFriendlySlot;
      }

      if (lastGoodSlot >= 0 && lastGoodAlive)
      {
        return lastGoodSlot;
      }

      if (ironforgeSlot >= 0)
      {
        return ironforgeSlot;
      }

      return -1;
    }

    private static float ComputeDamageFactor(player attackerOwner, ControlPoint cp)
    {
      if (!AdventurerState.Active || attackerOwner == null || attackerOwner != AdventurerState.Owner)
      {
        return 1f;
      }

      // Dormant dungeon CPs are invulnerable when Brann is inside (G1 / B 8.2)
      if (AdventurerState.InArenaOrDungeon)
      {
        return 0f;
      }

      var factor = DamageFactorFor(true, GameTimeManager.Turn, NextAllowedTurn);
      if (factor <= 0f && AdventurerState.IsHuman && cp != null && cp.Unit != null
          && AdventurerState.Clock - _lastCdNoteClock >= 3f)
      {
        _lastCdNoteClock = AdventurerState.Clock;
        var left = NextAllowedTurn - GameTimeManager.Turn;
        if (left < 1) left = 1;
        // D10: explain the 4-turn liberation cooldown directly over the CP
        AdventurerUtil.FloatText(GetUnitX(cp.Unit), GetUnitY(cp.Unit),
          "Not again for " + I2S(left) + (left == 1 ? " turn" : " turns"), 255, 210, 90);
      }

      return factor;
    }

    private static player ResolveOwner(player attackerOwner, ControlPoint cp)
    {
      if (!AdventurerState.Active || attackerOwner == null || attackerOwner != AdventurerState.Owner)
      {
        return null;
      }

      var cpType = cp.UnitType;
      var cpRegion = RegionsTable.RegionOf(cp);
      var activeClient = ContractEngine.ActiveClientForRegion(cpRegion);
      var lastGood = LastGoodOwnerByCp.TryGetValue(cpType, out var lg) ? lg : -1;
      var lastGoodOk = lastGood >= 0 && Diplomacy.MayHire(Player(lastGood));
      var nearestGood = FindNearestFriendly(cp);
      var ifSlot = FindIronforgeSlot();

      // Correction D: after the Oath (SwornTeam), freed CPs go to the last owner if he is in SwornTeam,
      // otherwise to the nearest living teammate on SwornTeam.
      var swornRecipient = -1;
      if (Diplomacy.IsSworn && AdventurerState.SwornTeam != null)
      {
        if (lastGood >= 0 && lastGoodOk && Player(lastGood).GetPlayerData().Team == AdventurerState.SwornTeam)
        {
          swornRecipient = lastGood;
        }
        else
        {
          swornRecipient = FindNearestOnTeam(cp, AdventurerState.SwornTeam);
        }
      }

      var chosen = ResolveOwnerSlotPure(
        swornRecipient,
        activeClient,
        activeClient >= 0,
        lastGood,
        lastGoodOk,
        nearestGood,
        ifSlot);

      var recipient = chosen >= 0 ? Player(chosen) : Player(PLAYER_NEUTRAL_AGGRESSIVE);

      // Set cooldown synchronously to prevent same-frame double-capture
      NextAllowedTurn = GameTimeManager.Turn + CooldownTurns;

      // Defer side effects (militia, gold, Favor, Aid Ledger, notifications) out of the damage event (LESSONS 4)
      var cpX = GetUnitX(cp.Unit);
      var cpY = GetUnitY(cp.Unit);
      var cpName = cp.Name;
      var cpVal = cp.Value;
      AdventurerUtil.Defer("brann cp liberate", () => OnLiberated(recipient, chosen, cpX, cpY, cpName, cpVal));
      return recipient;
    }

    private static void OnLiberated(player recipient, int recipientSlot, float x, float y, string cpName, int cpValue)
    {
      NextAllowedTurn = GameTimeManager.Turn + CooldownTurns;
      LiberationsCount++;

      // Spawn 4 militia with 90 s timed life for the recipient so the CP is not recaptured in the next second
      RegionalMilitia.Raise(recipient, x, y, MilitiaCount, MilitiaDuration);

      // Reward Brann: 40 gold + 1 Favor
      if (AdventurerState.Owner != null)
      {
        var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
        SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, gold + GoldReward);
        Favor.Add(FavorReward, "Liberated " + cpName);
      }

      if (recipientSlot >= 0)
      {
        AidLedger.Record(recipient, cpValue * 10);
        Cue.Play(Cue.Rescue, recipient);
        Tell.Note(recipient, "Brann Bronzebeard liberated " + cpName + " in your name. Four of the militia hold the ground.");
        Tell.NoteBrann("Freed " + cpName + " for " + AdventurerUtil.FactionName(recipientSlot) + " (+40 gold, +1 Favor, again in " + I2S(CooldownTurns) + " turns).");
      }
      else
      {
        Tell.NoteBrann("Freed " + cpName + " for the locals (+40 gold, +1 Favor, again in " + I2S(CooldownTurns) + " turns).");
      }

      Cue.Play(Cue.Rescue, AdventurerState.Owner);

      AiApi.LogPin("brann liberated CP=" + cpName + " -> P" + I2S(recipientSlot + 1));
    }

    private static void SnapshotGoodOwners()
    {
      var all = ControlPointManager.Instance.GetAllControlPoints();
      for (var i = 0; i < all.Count; i++)
      {
        var cp = all[i];
        if (cp == null || cp.Unit == null)
        {
          continue;
        }

        var owner = cp.Owner;
        var pid = GetPlayerId(owner);
        if (pid >= 0 && pid < 24 && Diplomacy.MayHire(owner))
        {
          LastGoodOwnerByCp[cp.UnitType] = pid;
        }
      }
    }

    // 0.89.5: Closest friendly faction owning the nearest CP (same landmass first, never skipping the leading team).
    private static int FindNearestFriendly(ControlPoint target)
    {
      var tx = GetUnitX(target.Unit);
      var ty = GetUnitY(target.Unit);
      var targetLm = AiApi.Landmass(tx, ty);
      var all = ControlPointManager.Instance.GetAllControlPoints();
      var bestSameSlot = -1;
      var bestSameDist = 1e14f;
      var bestAnySlot = -1;
      var bestAnyDist = 1e14f;

      for (var i = 0; i < all.Count; i++)
      {
        var other = all[i];
        if (other == null || other == target || other.Unit == null)
        {
          continue;
        }

        var owner = other.Owner;
        var pid = GetPlayerId(owner);
        if (pid < 0 || pid >= 24 || pid == AdventurerConfig.BrannSlot || !Diplomacy.MayHire(owner))
        {
          continue;
        }

        var ox = GetUnitX(other.Unit);
        var oy = GetUnitY(other.Unit);
        var d = AdventurerUtil.DistSq(tx, ty, ox, oy);
        if (AiApi.Landmass(ox, oy) == targetLm && d < bestSameDist)
        {
          bestSameDist = d;
          bestSameSlot = pid;
        }

        if (d < bestAnyDist)
        {
          bestAnyDist = d;
          bestAnySlot = pid;
        }
      }

      return bestSameSlot >= 0 ? bestSameSlot : bestAnySlot;
    }

    private static int FindNearestOnTeam(ControlPoint target, Team team)
    {
      if (team == null)
      {
        return -1;
      }

      var tx = target?.Unit != null ? GetUnitX(target.Unit) : AdventurerConfig.IronforgeX;
      var ty = target?.Unit != null ? GetUnitY(target.Unit) : AdventurerConfig.IronforgeY;
      var all = ControlPointManager.Instance.GetAllControlPoints();
      var bestSlot = -1;
      var bestDist = 1e14f;
      for (var i = 0; i < all.Count; i++)
      {
        var other = all[i];
        if (other == null || other == target || other.Unit == null)
        {
          continue;
        }

        var owner = other.Owner;
        var pid = GetPlayerId(owner);
        if (pid < 0 || pid >= 24 || pid == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var fac = owner.GetPlayerData().Faction;
        if (owner.GetPlayerData().Team != team || fac == null || fac.ScoreStatus == ScoreStatus.Defeated)
        {
          continue;
        }

        var d = AdventurerUtil.DistSq(tx, ty, GetUnitX(other.Unit), GetUnitY(other.Unit));
        if (d < bestDist)
        {
          bestDist = d;
          bestSlot = pid;
        }
      }

      if (bestSlot >= 0)
      {
        return bestSlot;
      }

      // Fallback: any undefeated player on the sworn team even if they currently hold 0 CPs
      for (var i = 0; i < 24; i++)
      {
        if (i == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var p = Player(i);
        var fac = p.GetPlayerData().Faction;
        if (p.GetPlayerData().Team == team && fac != null && fac.ScoreStatus != ScoreStatus.Defeated)
        {
          return i;
        }
      }

      return -1;
    }

    private static int FindIronforgeSlot()
    {
      for (var i = 0; i < 24; i++)
      {
        if (Diplomacy.IsIronforgeAlive(Player(i)))
        {
          return i;
        }
      }

      return -1;
    }
  }
}
