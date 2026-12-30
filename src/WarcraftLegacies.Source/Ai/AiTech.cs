using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Shared;
using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Factions.Legion.Quests;

namespace WarcraftLegacies.Source.Ai
{
  // 0.35.0: split out of SimpleBot (AiSystem.cs) -- tech pools, building credits, free/event/quest upgrades and the CP-capture counter that feeds them.
  // Its own class because CSharp.lua turns every static member of a class into a Lua local of one function
  // (limit 200); SimpleBot had outgrown that. Shared state lives in SimpleBot / AiState as internal (not readonly).
  internal static class AiTech
  {

    // ---- v32 tech pool / event researches / CP-capture counting ----------------------------------------------
    // v33: unit/ability tech steps per faction (built once): ByFaction + Extra, minus events / never-grant,
    // deduplicated, then expanded by level (all level 1 -> multi-level ones at 2 -> at 3).
    internal sealed class TechSteps
    {
      public readonly List<int> Ids = new();
      public readonly List<int> Levels = new();
    }

    private static readonly Dictionary<string, TechSteps> _techSteps = new();
    private static HashSet<int> _eventIds;

    internal static TechSteps TechStepsFor(string facName)
    {
      if (_techSteps.ContainsKey(facName))
      {
        return _techSteps[facName];
      }

      if (_eventIds == null)
      {
        _eventIds = new HashSet<int>();
        for (var i = 0; i < AiUpgrades.Events.Count; i++)
        {
          _eventIds.Add(AiUpgrades.Events[i].ResearchId);
        }
      }

      var raw = new List<int>();
      AddPoolIds(raw, AiUpgrades.ByFaction, facName);
      AddPoolIds(raw, AiUpgrades.Extra, facName);
      // 0.82.0: castable unit spells & caster trainings first, passive unit upgrades second.
      var ids = new List<int>();
      for (var i = 0; i < raw.Count; i++)
      {
        if (AiUpgrades.CastableFirst.Contains(raw[i]))
        {
          ids.Add(raw[i]);
        }
      }
      for (var i = 0; i < raw.Count; i++)
      {
        if (!AiUpgrades.CastableFirst.Contains(raw[i]))
        {
          ids.Add(raw[i]);
        }
      }
      var st = new TechSteps();
      for (var lv = 1; lv <= 3; lv++)
      {
        for (var i = 0; i < ids.Count; i++)
        {
          var max = AiUpgrades.MaxLevel.ContainsKey(ids[i]) ? AiUpgrades.MaxLevel[ids[i]] : 1;
          if (lv <= max)
          {
            st.Ids.Add(ids[i]);
            st.Levels.Add(lv);
          }
        }
      }

      _techSteps[facName] = st;
      return st;
    }

    private static void AddPoolIds(List<int> into, Dictionary<string, List<int>> src, string facName)
    {
      if (!src.TryGetValue(facName, out var ups) || ups == null)
      {
        return;
      }

      for (var i = 0; i < ups.Count; i++)
      {
        var id = ups[i];
        if (!_eventIds.Contains(id) && !AiUpgrades.NeverGrant.Contains(id) && !into.Contains(id))
        {
          into.Add(id);
        }
      }
    }
    // 0.80.4: the first MiscAll research the bot lacks, may get (NeverGrantTo) and whose requirements are met; a
    // blocked one (Flight before turn 6) no longer holds up the ones behind it, and no credit is spent on it.
    internal static void SpendBuildingCredit(player p, int pid)
    {
      var spent = SimpleBot._bSpent.ContainsKey(pid) ? SimpleBot._bSpent[pid] : 0;
      var faction = SimpleBot.FacName(p);
      var excluded = AiUpgrades.NeverGrantTo.ContainsKey(faction) ? AiUpgrades.NeverGrantTo[faction] : null;
      for (var mi = 0; mi < AiUpgrades.MiscAll.Count; mi++)
      {
        var id = AiUpgrades.MiscAll[mi];
        if (GetPlayerTechCount(p, id, true) > 0 || (excluded != null && excluded.Contains(id))
            || !RequirementsMet(p, id, 1))
        {
          continue;
        }

        SetPlayerTechResearched(p, id, 1);
        SimpleBot._bSpent[pid] = spent + 1;
        SimpleBot.Log("P" + I2S(pid) + " " + faction + ": misc tech granted (" + I2S(id) + ")");
        return;
      }
    }

    // 0.80.4: may a free research be granted at this level? Its requirements of every level up to this one
    // (AiUpgradeReqs.g.cs, from the map data) must be met -- the check WC3 makes before a player researches it.
    // A requirement repeated N times needs N units of that type or the research at level N.
    internal static bool RequirementsMet(player p, int id, int level)
    {
      for (var lv = 1; lv <= level; lv++)
      {
        var levelReqs = lv == 1 ? AiUpgradeReqs.Level1 : lv == 2 ? AiUpgradeReqs.Level2 : AiUpgradeReqs.Level3;
        if (!levelReqs.ContainsKey(id))
        {
          continue;
        }

        var requirements = levelReqs[id];
        for (var i = 0; i < requirements.Length; i++)
        {
          var required = requirements[i];
          var count = 1;
          while (i + 1 < requirements.Length && requirements[i + 1] == required)
          {
            i++;
            count++;
          }

          if (GetPlayerTechCount(p, required, false) < count)
          {
            return false;
          }
        }
      }

      return true;
    }

    // Issue an order that costs resources for free for perked bots; fair autopilot always pays its own resources.
    internal static bool FreeOrder(player p, unit u, int orderId, unit target = null)
    {
      if (!SimpleBot.HasPerks(p))
      {
        return target == null ? IssueImmediateOrderById(u, orderId) : IssueTargetOrderById(u, orderId, target);
      }

      var gold = GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD);
      var wood = GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER);
      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, gold + 10000);
      SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, wood + 10000);
      var ok = target == null ? IssueImmediateOrderById(u, orderId) : IssueTargetOrderById(u, orderId, target);
      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, gold);
      SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, wood);
      return ok;
    }

    // Event research: if this building researches an event the bot doesn't have yet, order it. WC3 itself refuses
    // the order while the research's requirements aren't met ("only when they can"); once accepted it is free --
    // gold/lumber are topped up for the order and restored right after, so the research costs nothing.
    private static readonly Dictionary<int, float> _eventTried = new(); // key: pid*100 + event index

    internal static void TryEventResearch(player p, unit building, int typeId)
    {
      var evs = AiUpgrades.Events;
      for (var i = 0; i < evs.Count; i++)
      {
        var ev = evs[i];
        if (ev.BuildingId != typeId || SimpleBot._clock < ev.NotBefore || GetPlayerTechCount(p, ev.ResearchId, true) > 0)
        {
          continue;
        }

        if (ev.IsHourglass && !SimpleBot.ControlsHourglass(p))
        {
          continue;
        }

        if (!ev.IsHourglass && !SimpleBot.HasPerks(p))
        {
          continue;
        }

        if (ev.When != null && !ev.When())
        {
          continue; // 0.46.2: e.g. The Scarlet Crusade only after Stratholme fell
        }

        var key = GetPlayerId(p) * 100 + i;
        if (_eventTried.ContainsKey(key) && SimpleBot._clock - _eventTried[key] < 60f)
        {
          continue; // accepted recently (research in progress) or refused recently
        }

        _eventTried[key] = SimpleBot._clock;
        if (FreeOrder(p, building, ev.ResearchId))
        {
          SimpleBot.Log("P" + I2S(GetPlayerId(p)) + " " + SimpleBot.FacName(p) + ": event research ordered (" + I2S(ev.ResearchId) + ")");
        }
      }
    }

    // v34: quest building upgrades -- free, as soon as WC3 accepts (requirements met), retried every 60 s.
    private static readonly Dictionary<unit, float> _questUpTried = new(); // per building (only looked up, never iterated)

    internal static void TryQuestUpgrade(player p, unit building, int typeId)
    {
      if (!AiUpgrades.QuestUpgrades.ContainsKey(typeId))
      {
        return;
      }

      if (_questUpTried.ContainsKey(building) && SimpleBot._clock - _questUpTried[building] < 60f)
      {
        return;
      }

      _questUpTried[building] = SimpleBot._clock;
      if (FreeOrder(p, building, AiUpgrades.QuestUpgrades[typeId]))
      {
        SimpleBot.Log("P" + I2S(GetPlayerId(p)) + " " + SimpleBot.FacName(p) + ": quest upgrade " + GetUnitName(building) + " ordered");
      }
    }
    private static readonly int UnfocusedGate = FourCC("n081");
    private static readonly int[] GateChoice = new int[24];

    private static bool GateAvailable(player p, int target)
    {
      var limit = GetPlayerTechMaxAllowed(p, target);
      return (limit < 0 || GetPlayerTechCount(p, target, true) < limit) && AiBuildPlan.Missing(p, target) == 0;
    }

    internal static void TryGateUpgrade(player p, unit gate, int type)
    {
      if (!AiBuildData.Upgrades.ContainsKey(type) || !AiBuildData.Upgrades.ContainsKey(UnfocusedGate))
      {
        return; // 0.88.3: a map whose gates have no upgrades (they grow by quest)
      }
      var first = type == UnfocusedGate;
      var branches = AiBuildData.Upgrades[UnfocusedGate];
      if (!first && type != branches[0] && type != branches[1])
      {
        return;
      }
      if (GetUnitCurrentOrder(gate) != 0)
      {
        return;
      }

      var pid = GetPlayerId(p);
      var options = AiBuildData.Upgrades[type];
      var bestPrice = -1;
      for (var i = 0; i < options.Length; i++)
      {
        var target = options[i];
        if (!GateAvailable(p, target))
        {
          continue;
        }
        var price = GetUnitGoldCost(target);
        if (price > bestPrice)
        {
          bestPrice = price;
        }
      }
      for (var k = 0; k < options.Length; k++)
      {
        var index = (GateChoice[pid] + k) % options.Length;
        var target = options[index];
        if (GetUnitGoldCost(target) != bestPrice || !GateAvailable(p, target))
        {
          continue;
        }
        if (AiBuilder.CanBuy(p, target) && IssueImmediateOrderById(gate, target))
        {
          GateChoice[pid] = index + 1;
          SimpleBot.Log("gate: " + SimpleBot.FacName(p) + " ordered " + GetObjectName(target)
            + " for " + I2S(bestPrice) + " gold");
          return;
        }
      }
    }

    private static unit _lastCapUnit;
    private static player _lastCapOwner;

    internal static void SetupCaptureCounting()
    {
      var t = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(t, Player(i), EVENT_PLAYER_UNIT_CHANGE_OWNER, null);
      }

      TriggerAddAction(t, OnUnitChangeOwner);
    }

    private static void OnUnitChangeOwner()
    {
      if (SimpleBot._suppressCaptureCount)
      {
        return;
      }

      var u = GetTriggerUnit();
      var owner = GetOwningPlayer(u);
      // 0.83.0 (N36/N18/N23/N33): newly captured/lost capitals invalidate AiRecall's HQ cache immediately
      if (CapitalManager.UnitIsCapital(u))
      {
        AiRecall.Invalidate(GetPlayerId(owner));
        var prev = GetChangingUnitPrevOwner();
        if (prev != null)
        {
          AiRecall.Invalidate(GetPlayerId(prev));
        }
      }
      if (u == _lastCapUnit && owner == _lastCapOwner)
      {
        return;
      }

      if (!ControlPointManager.Instance.UnitIsControlPoint(u))
      {
        return;
      }

      AiRoutes._costVersion++;
      AiRoutes._cpVersion++;
      if (AiFerries.IsPierCp(GetUnitTypeId(u)))
      {
        AiRoutes._pierCpVersion++;
      }
      if (!SimpleBot.IsBot(owner))
      {
        return;
      }

      _lastCapUnit = u;
      _lastCapOwner = owner;
      var pid = GetPlayerId(owner);
      SimpleBot._cpCaptures[pid] = (SimpleBot._cpCaptures.ContainsKey(pid) ? SimpleBot._cpCaptures[pid] : 0) + 1;
    }
  }
}
