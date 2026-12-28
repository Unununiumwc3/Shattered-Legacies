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
  // 0.89.0: Control Point liberation (BRANN_PLAN.md 2.4, G1, G2).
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

    // Pure 5-step priority resolver for headless testing (B 2.4)
    // Order: (1) active contract client if CP in region, (2) last good owner, (3) nearest good CP not on leading team,
    // (4) Ironforge if alive, (5) Neutral Hostile (-1). Sworn Brann always hands to swornSlot.
    internal static int ResolveOwnerSlotPure(int swornSlot, int activeClientSlot, bool cpInContractRegion,
      int lastGoodSlot, bool lastGoodAlive, int nearestNonLeadGoodSlot, int ironforgeSlot)
    {
      if (swornSlot >= 0)
      {
        return swornSlot;
      }

      if (activeClientSlot >= 0 && cpInContractRegion)
      {
        return activeClientSlot;
      }

      if (lastGoodSlot >= 0 && lastGoodAlive)
      {
        return lastGoodSlot;
      }

      if (nearestNonLeadGoodSlot >= 0)
      {
        return nearestNonLeadGoodSlot;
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

      return DamageFactorFor(true, GameTimeManager.Turn, NextAllowedTurn);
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
      var leadTeam = Distress.LeadingTeam();
      var nearestGood = FindNearestGoodNonLeading(cp, leadTeam);
      var ifSlot = FindIronforgeSlot();

      var chosen = ResolveOwnerSlotPure(
        AdventurerState.SideSlot,
        activeClient,
        activeClient >= 0,
        lastGood,
        lastGoodOk,
        nearestGood,
        ifSlot);

      var recipient = chosen >= 0 ? Player(chosen) : Player(PLAYER_NEUTRAL_AGGRESSIVE);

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
      for (var i = 0; i < MilitiaCount; i++)
      {
        var angle = i * 1.570796f;
        var mx = x + 160f * Cos(angle);
        var my = y + 160f * Sin(angle);
        var m = CreateUnit(recipient, AdventurerConfig.MilitiaUnitId, mx, my, 270f);
        UnitApplyTimedLife(m, AdventurerConfig.TimedLifeBuffId, MilitiaDuration);
      }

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
        Tell.Note(recipient, "Brann Bronzebeard liberated " + cpName + " in your name. Four League militia hold the ground.");
        Tell.NoteBrann("Liberated " + cpName + " (+40 gold, +1 Favor). Next liberation in " + I2S(CooldownTurns) + " turns.");
      }
      else
      {
        Tell.NoteBrann("Liberated " + cpName + " for the locals (+40 gold, +1 Favor). Next liberation in " + I2S(CooldownTurns) + " turns.");
      }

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

    private static int FindNearestGoodNonLeading(ControlPoint target, Team leadingTeam)
    {
      var tx = GetUnitX(target.Unit);
      var ty = GetUnitY(target.Unit);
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
        if (pid < 0 || pid >= 24 || !Diplomacy.MayHire(owner))
        {
          continue;
        }

        var team = owner.GetPlayerData().Team;
        if (leadingTeam != null && team == leadingTeam)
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

      return bestSlot;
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
