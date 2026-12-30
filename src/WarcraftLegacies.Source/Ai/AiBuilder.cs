using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Shared;

namespace WarcraftLegacies.Source.Ai
{
  // Regular bot construction. Never creates a building: the worker issues a real Warcraft III build order.
  // Projects reserve their workers, types and sites until completion or failure.
  // PlaceProduction / the old starter kit are historical and no longer run on the scheduler.
  internal sealed class AiBuildProject
  {
    internal unit Worker;
    internal int Type;
    internal float X;
    internal float Y;
    internal float OrderedAt;
    internal bool NewBase; // only the forward town hall creates a new base
    internal unit Building;
    internal float StartedAt;
    internal bool Subsidized;
    internal int TravelGold;
    internal int TravelLumber;
  }

  internal sealed class AiBuildBase
  {
    internal float X;
    internal float Y;
    internal float CreatedAt;
  }

  internal sealed class AiBuildCandidates
  {
    internal float AnchorX;
    internal float AnchorY;
    internal bool AnchorFailed;
    internal int Component;
    internal int HalfWidth;
    internal bool NeedsBuildable; // 0.88.3: this type may not stand on walkable but unbuildable ground
    internal bool Shore;
    internal bool Searching; // 0.88.3: no site YET -- never a reason to leave the home
    internal readonly List<float> X = new();
    internal readonly List<float> Y = new();
  }

  internal sealed class AiBuildState
  {
    internal Faction CurrentFaction;
    internal unit Upgrading;
    internal int MorphFrom;
    internal unit DrainForUpgrade;
    internal float DrainUntil;
    internal bool HasWorkers;
    internal int CancelGold;
    internal int CancelWood;
    internal player Owner;
    internal string Faction = "";
    internal bool HomeSet;
    internal int HallType; // observed native town-hall type; survives hall loss, reset at faction change
    internal float HomeX;
    internal float HomeY;
    internal float NextPlan;
    internal readonly List<float> BadX = new();
    internal readonly List<float> BadY = new();
    internal readonly List<float> BadUntil = new();
    internal readonly List<AiBuildProject> Projects = new();
    internal readonly Dictionary<int, AiBuildCandidates> Anchors = new(); // walking component -> cached anchor per visit
    // 0.85.7 (N86d): overflow anchor when the home pocket is full (120 s cooldown). 0.88.3: per component AND
    // footprint (OverflowKey) -- a full home for barracks sent the farms away too.
    internal readonly Dictionary<int, AiBuildCandidates> OverflowAnchors = new();
    internal readonly Dictionary<int, float> OverflowUntil = new();
    internal readonly List<AiBuildCandidates> Sites = new();
    internal float SitesAt = -1000f;
    internal int SearchPhase;
    internal int OrdersThisVisit;
    internal int ProbesThisVisit;
    internal readonly List<AiBuildScan> Scans = new(); // 0.88.3: AiBuildGrid's searches, kept over visits
    internal int TilesThisVisit;
    internal int ChecksThisVisit;
    internal float HomeUnsafeSince = -1f;
    internal bool Established;
    internal bool Shore;
    internal string Blocked = "";
    internal readonly List<AiBuildBase> Forward = new();
    internal readonly Dictionary<int, float> UnbuildableUntil = new();
    internal float NextExpansion;
    internal string LastReason = "";
    internal float NextReasonLog;
    internal string LastBuildFailure = "";
  }

  internal static class AiBuilder
  {
    private const float PlanInterval = 12f; // per bot, not per scheduler tick
    private const float ProjectTimeout = 120f; // long journeys get a chance; cancelled idle orders fail early
    private const float ConstructionTimeout = 600f; // or to finish after start
    private const float RejectedCooldown = 30f;
    private const float OverflowCooldown = 120f; // 0.85.7 (N86d): keep fallback anchor for 120 s when home pocket is full
    private const int WantedWorkers = 2;
    private const int TargetProducers = 2;
    private const int FarmHeadroom = 12;
    private const int ExpandCps1 = 10;
    private const int ExpandCps2 = 20;
    private const int ForwardProducers = 2;
    private const float ExpansionInterval = 180f;
    private const int MaxBases = 3;             // including the original HQ, NOT three extra bases
    private static readonly AiBuildState[] States = new AiBuildState[24];
    private static readonly UnitCategory[] ProducerCats =
    {
      UnitCategory.Barracks, UnitCategory.Magic, UnitCategory.SiegeWorkshop,
      UnitCategory.Specialist, UnitCategory.FlyingBuilding,
    };
    internal static int SiteProbes;
    internal static int BuildOrders;
    private static int _cursor;
    private static readonly List<player> Ready = new();
    private static bool _serveReady;

    internal static void Setup()
    {
      // Native construction events are authoritative: an accepted order is not a finished building.
      // Register once, for all slots, including later faction takeovers.
      var begun = CreateTrigger();
      var finished = CreateTrigger();
      var cancelled = CreateTrigger();
      var changed = CreateTrigger();
      var acquired = CreateTrigger();
      var trained = CreateTrigger();
      var starting = CreateTrigger();
      var unqueued = CreateTrigger();
      var revived = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        TriggerRegisterPlayerUnitEvent(acquired, p, EVENT_PLAYER_UNIT_CHANGE_OWNER, null);
        TriggerRegisterPlayerUnitEvent(starting, p, EVENT_PLAYER_UNIT_TRAIN_START, null);
        TriggerRegisterPlayerUnitEvent(revived, p, EVENT_PLAYER_HERO_REVIVE_START, null);
        TriggerRegisterPlayerUnitEvent(unqueued, p, EVENT_PLAYER_UNIT_TRAIN_CANCEL, null);
        TriggerRegisterPlayerUnitEvent(revived, p, EVENT_PLAYER_HERO_REVIVE_FINISH, null);
        TriggerRegisterPlayerUnitEvent(revived, p, EVENT_PLAYER_HERO_REVIVE_CANCEL, null);
        TriggerRegisterPlayerUnitEvent(trained, p, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
        TriggerRegisterPlayerUnitEvent(changed, p, EVENT_PLAYER_UNIT_UPGRADE_CANCEL, null);
        TriggerRegisterPlayerUnitEvent(changed, p, EVENT_PLAYER_UNIT_UPGRADE_FINISH, null);
        TriggerRegisterPlayerUnitEvent(changed, p, EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
        TriggerRegisterPlayerUnitEvent(changed, p, EVENT_PLAYER_HERO_REVIVABLE, null);
        TriggerRegisterPlayerUnitEvent(begun, p, EVENT_PLAYER_UNIT_CONSTRUCT_START, null);
        TriggerRegisterPlayerUnitEvent(finished, p, EVENT_PLAYER_UNIT_CONSTRUCT_FINISH, null);
        TriggerRegisterPlayerUnitEvent(cancelled, p, EVENT_PLAYER_UNIT_CONSTRUCT_CANCEL, null);
      }
      TriggerAddAction(acquired, () =>
      {
        var u = GetTriggerUnit();
        var owner = GetOwningPlayer(u);
        var id = GetPlayerId(owner);
        // Ignore Control Point captures (which happen constantly) -- only re-anchor home when a Town Hall is acquired.
        if (id >= 0 && id < States.Length && States[id] != null
            && IsUnitType(u, UNIT_TYPE_STRUCTURE)
            && !ControlPointManager.Instance.UnitIsControlPoint(u))
        {
          // 0.88.3: a quest reward far away (The Great Forge) no longer moves a home whose own hall still stands.
          if (IsUnitType(u, UNIT_TYPE_TOWNHALL) && !HomeHallStands(owner, States[id]))
          {
            States[id].HomeSet = false;
          }

          Request(owner);
        }
      });
      TriggerAddAction(starting, () => AiAltars.HeroEvent(GetTriggerPlayer(), GetTrainedUnitType(), true, false));
      TriggerAddAction(unqueued, () =>
      {
        AiStats.Dequeue(GetTriggerUnit(), GetTrainedUnitType());
        AiAltars.HeroEvent(GetTriggerPlayer(), GetTrainedUnitType(), false, false);
      });
      TriggerAddAction(revived, () =>
      {
        var hero = GetRevivingUnit();
        if (hero != null)
        {
          AiAltars.HeroEvent(GetOwningPlayer(hero), GetUnitTypeId(hero),
            GetTriggerEventId() == EVENT_PLAYER_HERO_REVIVE_START, GetTriggerEventId() == EVENT_PLAYER_HERO_REVIVE_FINISH);
        }
      });
      TriggerAddAction(trained, () =>
      {
        var u = GetTrainedUnit();
        if (IsUnitType(u, UNIT_TYPE_HERO))
        {
          AiAltars.HeroEvent(GetOwningPlayer(u), GetUnitTypeId(u), false, true);
          Request(GetOwningPlayer(u));
        }
        else if (AiBuildData.Menus.ContainsKey(GetUnitTypeId(u)))
        {
          Request(GetOwningPlayer(u));
        }
      });
      TriggerAddAction(changed, () => Request(GetTriggerPlayer()));
      TriggerAddAction(begun, OnConstructionStart);
      TriggerAddAction(finished, OnConstructionFinish);
      TriggerAddAction(cancelled, OnConstructionCancel);

      // One service per half-second. Alternate pending event work with the fair round-robin.
      // Kept separate from the faster production/combat slot where possible.
      AiScheduler.Add("builder", 2, 1, Tick, true);
    }

    private static bool HomeHallStands(player p, AiBuildState s)
    {
      if (!s.HomeSet)
      {
        return false;
      }
      var types = new List<int>();
      types.Add(s.HallType);
      return AiBuildSites.AnyHallNear(p, types, s.HomeX, s.HomeY, 1900f) != null;
    }

    private static int OverflowKey(int comp, int halfWidth, bool strict) => comp * 1024 + halfWidth + (strict ? 1 : 0);

    private static AiBuildProject ProjectForEvent(unit building, out AiBuildState state)
    {
      state = null;
      if (building == null)
      {
        return null;
      }
      var id = GetPlayerId(GetOwningPlayer(building));
      if (id < 0 || id >= States.Length || States[id] == null)
      {
        return null;
      }
      state = States[id];
      for (var i = 0; i < state.Projects.Count; i++)
      {
        var pr = state.Projects[i];
        if (pr.Building == building)
        {
          return pr;
        }
        if (pr.Building == null && pr.Type == GetUnitTypeId(building))
        {
          var dx = pr.X - GetUnitX(building);
          var dy = pr.Y - GetUnitY(building);
          if (dx * dx + dy * dy <= 128f * 128f)
          {
            return pr;
          }
        }
      }
      return null;
    }

    private static void OnConstructionStart()
    {
      var building = GetConstructingStructure();
      var pr = ProjectForEvent(building, out var state);
      if (pr != null && pr.Building == null)
      {
        Started(pr, building);
        Request(state.Owner);
        SimpleBot.Log("builder: " + state.Faction + " started " + GetObjectName(pr.Type));
      }
    }

    private static void Started(AiBuildProject pr, unit building)
    {
      pr.Building = building;
      pr.StartedAt = SimpleBot.Clock;
      // WC3 has now charged any resources left for arrival.
      pr.TravelGold = 0;
      pr.TravelLumber = 0;
    }

    internal static int Reserved(player p, bool gold)
    {
      var s = States[GetPlayerId(p)];
      if (s == null)
      {
        return 0;
      }
      var amount = gold ? s.CancelGold : s.CancelWood;
      for (var i = 0; i < s.Projects.Count; i++)
      {
        amount += gold ? s.Projects[i].TravelGold : s.Projects[i].TravelLumber;
      }
      return amount;
    }

    internal static bool CanBuy(player p, int type)
    {
      return GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) - Reserved(p, true) >= GetUnitGoldCost(type)
          && GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) - Reserved(p, false) >= GetUnitWoodCost(type);
    }

    internal static bool NeedsUpgradeQueue(player p, unit building)
    {
      var s = States[GetPlayerId(p)];
      return s != null && s.DrainForUpgrade == building && SimpleBot.Clock < s.DrainUntil;
    }

    internal static bool NeedsHallQueue(player p, unit hall)
    {
      var s = States[GetPlayerId(p)];
      return s == null || !s.HasWorkers || AiBuildPlan.NextHallTier(p, hall) != 0;
    }

    // 0.88.1: Any structure that trains a faction's builder (e.g. non-townhall strongholds) yields its queue when the bot has 0 workers.
    internal static bool NeedsWorkerQueue(player p, int buildingType)
    {
      var s = States[GetPlayerId(p)];
      if (s != null && s.HasWorkers)
      {
        return false;
      }

      if (!AiBuildData.Products.TryGetValue(buildingType, out var menu))
      {
        return false;
      }

      var fac = p.GetPlayerData().Faction;
      if (fac == null)
      {
        return false;
      }

      var builders = new List<int>();
      AiProduction.AddCategory(fac, UnitCategory.Builder, builders);
      for (var i = 0; i < builders.Count; i++)
      {
        if (System.Array.IndexOf(menu, builders[i]) >= 0)
        {
          return true;
        }
      }

      return false;
    }

    private static void CollectCancelRefund(AiBuildState s)
    {
      // The map refunds 100% on native construction cancellation. Collect on the
      // next visit, after the engine has credited it, independently of event ordering.
      if (s.CancelGold != 0 || s.CancelWood != 0)
      {
        var p = s.Owner;
        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) - s.CancelGold);
        SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) - s.CancelWood);
        s.CancelGold = 0;
        s.CancelWood = 0;
      }
    }

    private static void ReleaseTravelFunds(player p, AiBuildProject pr)
    {
      if (pr.TravelGold != 0 || pr.TravelLumber != 0)
      {
        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) - pr.TravelGold);
        SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) - pr.TravelLumber);
        pr.TravelGold = 0;
        pr.TravelLumber = 0;
      }
    }

    private static void OnConstructionFinish()
    {
      var building = GetConstructedStructure();
      Request(GetOwningPlayer(building));
      var pr = ProjectForEvent(building, out var s);
      if (pr == null)
      {
        return;
      }
      s.Established = true;
      if (pr.NewBase)
      {
        var b = new AiBuildBase();
        b.X = GetUnitX(building);
        b.Y = GetUnitY(building);
        b.CreatedAt = SimpleBot.Clock;
        s.Forward.Add(b);
      }
      SimpleBot.Log("builder: " + s.Faction + " completed " + GetObjectName(pr.Type)); // 0.91.0: event log, not pinned (filled PINNED by 4 min)
      s.Projects.Remove(pr);
      var soon = SimpleBot.Clock + 4f;
      if (s.NextPlan > soon)
      {
        s.NextPlan = soon;
      }
    }

    private static void OnConstructionCancel()
    {
      var building = GetCancelledStructure();
      var pr = ProjectForEvent(building, out var s);
      if (pr != null)
      {
        if (pr.Subsidized && pr.Building != null)
        {
          s.CancelGold += GetUnitGoldCost(pr.Type);
          s.CancelWood += GetUnitWoodCost(pr.Type);
        }
        Failed(s, pr, "cancelled");
      }
    }

    // A late faction requests an early evaluation, instead of receiving a magically completed barracks.
    internal static void Request(player p)
    {
      var id = GetPlayerId(p);
      if (id >= 0 && id < States.Length && States[id] != null && SimpleBot.IsBot(p) && SimpleBot.ControlsProduction(p))
      {
        // Respect a 6s throttle instead of resetting NextPlan = 0 on every event burst.
        var earliest = SimpleBot.Clock + 6f;
        if (States[id].NextPlan > earliest)
        {
          States[id].NextPlan = earliest;
        }

        if (!Ready.Contains(p))
        {
          Ready.Add(p);
        }
      }
    }

    private static void OnQuestChanged(FactionQuestProgressChangedEventArgs change)
    {
      if (change.Faction.Player != null)
      {
        Request(change.Faction.Player);
      }
    }

    private static void ResetProjects(AiBuildState s)
    {
      while (s.Projects.Count > 0)
      {
        var pr = s.Projects[0];
        s.Projects.RemoveAt(0);
        if (pr.Building == null)
        {
          if (Alive(pr.Worker, s.Owner))
          {
            IssueImmediateOrder(pr.Worker, "stop");
          }
          ReleaseTravelFunds(s.Owner, pr);
        }
      }
    }

    internal static void Release(player p)
    {
      var id = GetPlayerId(p);
      var s = States[id];
      if (s != null)
      {
        ResetProjects(s);
        CollectCancelRefund(s);
        if (s.CurrentFaction != null)
        {
          s.CurrentFaction.QuestProgressChanged -= OnQuestChanged;
        }
        States[id] = null;
      }
      Ready.Remove(p);
    }

    private static void Tick()
    {
      if (SimpleBot.BotBreak || !SimpleBot.ProdOn || SimpleBot.Bots.Count == 0)
      {
        return;
      }
      if (_cursor >= SimpleBot.Bots.Count)
      {
        _cursor = 0;
      }
      player p;
      _serveReady = !_serveReady;
      if (_serveReady && Ready.Count > 0)
      {
        p = Ready[0];
        Ready.RemoveAt(0);
        if (!SimpleBot.IsBot(p))
        {
          return;
        }
      }
      else
      {
        p = SimpleBot.Bots[_cursor++];
        Ready.Remove(p);
      }
      var id = GetPlayerId(p);
      var fac = p.GetPlayerData().Faction;
      if (id < 0 || id >= 24 || fac == null || !SimpleBot.ControlsProduction(p))
      {
        return;
      }
      var s = States[id];
      if (s == null)
      {
        s = new AiBuildState();
        s.Owner = p;
        States[id] = s;
      }
      CollectCancelRefund(s);
      if (s.CurrentFaction != fac || s.Faction != fac.Name)
      {
        // A fallback/split can reuse a player slot. Cancel the old faction's outstanding order.
        ResetProjects(s);
        if (s.CurrentFaction != null)
        {
          s.CurrentFaction.QuestProgressChanged -= OnQuestChanged;
        }
        s.CurrentFaction = fac;
        fac.QuestProgressChanged += OnQuestChanged;
        s.Upgrading = null;
        s.DrainForUpgrade = null;
        s.Faction = fac.Name;
        s.Forward.Clear();
        s.UnbuildableUntil.Clear();
        s.HomeSet = false;
        s.Sites.Clear();
        s.Scans.Clear();
        s.OverflowAnchors.Clear();
        s.OverflowUntil.Clear();
        s.HomeUnsafeSince = -1f;
        s.SitesAt = -1000f;
        s.Established = false;
        s.HallType = 0;
        s.BadX.Clear();
        s.BadY.Clear();
        s.BadUntil.Clear();
        s.NextPlan = 0f;
        s.NextExpansion = 0f;
        s.LastReason = "";
        s.NextReasonLog = 0f;
        s.LastBuildFailure = "";
      }
      for (var i = s.Projects.Count - 1; i >= 0; i--)
      {
        CheckProject(p, s, s.Projects[i]);
      }
      if (SimpleBot.Clock < s.NextPlan)
      {
        return;
      }
      s.NextPlan = SimpleBot.Clock + PlanInterval;
      if (!s.HomeSet || SimpleBot.Clock - s.SitesAt >= 30f)
      {
        s.Sites.Clear();
        s.SitesAt = SimpleBot.Clock;
      }
      s.Anchors.Clear();
      s.ProbesThisVisit = 0;
      s.TilesThisVisit = 0;
      s.ChecksThisVisit = 0;
      s.OrdersThisVisit = 0;
      s.Blocked = "";
      s.SearchPhase = (s.SearchPhase + 1) % 16;
      Evaluate(p, fac, s);
    }

    private static void CheckProject(player p, AiBuildState s, AiBuildProject pr)
    {
      if (pr.Building == null)
      {
        // Fallback for a build that started before its trigger callback was observed.
        var building = AiBuildSites.StructureNear(p, pr.Type, pr.X, pr.Y, 128f);
        if (building != null)
        {
          Started(pr, building);
        }
        else if (!Alive(pr.Worker, p))
        {
          Failed(s, pr, "worker missing");
        }
        else if (SimpleBot.Clock - pr.OrderedAt >= 8f && !IsUnitPaused(pr.Worker) && GetUnitCurrentOrder(pr.Worker) == 0)
        {
          // Warcraft III can return 'accepted' and drop an impossible build order on the next frame.
          Failed(s, pr, "worker idle before construction");
        }
        else if (SimpleBot.Clock - pr.OrderedAt > ProjectTimeout)
        {
          Failed(s, pr, "never started / unreachable site");
        }
        return;
      }
      if (!Alive(pr.Building, p) || SimpleBot.Clock - pr.StartedAt > ConstructionTimeout)
      {
        Failed(s, pr, "building destroyed / construction timed out");
      }
      // Otherwise wait for EVENT_PLAYER_UNIT_CONSTRUCT_FINISH; do not re-order a busy worker.
    }

    private static void RecordBadSite(AiBuildState s, float x, float y, float ttl)
    {
      for (var i = s.BadUntil.Count - 1; i >= 0; i--)
      {
        if (SimpleBot.Clock >= s.BadUntil[i])
        {
          s.BadX.RemoveAt(i);
          s.BadY.RemoveAt(i);
          s.BadUntil.RemoveAt(i);
        }
      }
      if (s.BadX.Count >= 32)
      {
        s.BadX.RemoveAt(0);
        s.BadY.RemoveAt(0);
        s.BadUntil.RemoveAt(0);
      }
      s.BadX.Add(x);
      s.BadY.Add(y);
      s.BadUntil.Add(SimpleBot.Clock + ttl);
    }

    private static void Failed(AiBuildState s, AiBuildProject pr, string why)
    {
      if (pr.Building == null && Alive(pr.Worker, s.Owner) && why == "never started / unreachable site")
      {
        IssueImmediateOrder(pr.Worker, "stop");
      }
      // 0.88.2: remember up to 32 (0.88.3; was 12) failed build coordinates for 60 s and purge cached sites so the next build
      // never re-picks the exact same broken tile.
      RecordBadSite(s, pr.X, pr.Y, 60f);
      if (why == "worker idle before construction" || why == "never started / unreachable site")
      {
        s.Sites.Clear();
      }
      if (why == "worker idle before construction")
      {
        // Short cooldown (10 s) so a single bad site does not stall critical buildings like the Altar for 30+ s.
        s.UnbuildableUntil[pr.Type] = SimpleBot.Clock + 10f;
      }
      var p = s.Owner;
      ReleaseTravelFunds(p, pr);
      SimpleBot.Log("builder: " + s.Faction + " hall=" + GetObjectName(s.HallType) + " gold=" +
        I2S(GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD)) + " wood=" + I2S(GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER)));
      Request(p);
      SimpleBot.Log("builder: " + s.Faction + " retry " + GetObjectName(pr.Type) + " (" + why + ")");
      s.Projects.Remove(pr);
      var retryAt = SimpleBot.Clock + 6f;
      if (s.NextPlan > retryAt)
      {
        s.NextPlan = retryAt;
      }
    }

    private static void Explain(player p, AiBuildState s, string reason)
    {
      if (reason == s.LastReason && SimpleBot.Clock < s.NextReasonLog)
      {
        return;
      }
      s.LastReason = reason;
      s.NextReasonLog = SimpleBot.Clock + 180f;
      SimpleBot.Log("builder: " + SimpleBot.FacName(p) + " idle: " + reason);
    }

    private static bool Alive(unit u, player p)
    {
      return u != null && GetUnitTypeId(u) != 0 && GetOwningPlayer(u) == p
             && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;
    }

    private static void Evaluate(player p, Faction fac, AiBuildState s)
    {
      var builderTypes = new List<int>();
      AiProduction.AddCategory(fac, UnitCategory.Builder, builderTypes);
      // Scourge also categorizes lumber ghouls as builders; they cannot construct.
      for (var i = builderTypes.Count - 1; i >= 0; i--)
      {
        if (!AiBuildData.Menus.ContainsKey(builderTypes[i]) || p.GetPlayerData().GetObjectLimit(builderTypes[i]) <= 0)
        {
          builderTypes.RemoveAt(i);
        }
      }
      // Do not return here: some custom factions have native peon-flagged workers but no
      // corresponding Builder category. Scan recognizes those workers as a fallback.
      var workers = new List<unit>();
      var halls = new List<unit>();
      var hallTypes = new List<int>();
      // Faction categories are the fallback if the starting HQ was already destroyed.
      AiProduction.AddCategory(fac, UnitCategory.TownHall, hallTypes);
      AiProduction.AddCategory(fac, UnitCategory.Keep, hallTypes);
      AiProduction.AddCategory(fac, UnitCategory.Castle, hallTypes);
      if (s.HallType != 0 && !AiProduction.ListHas(hallTypes, s.HallType))
      {
        hallTypes.Add(s.HallType);
      }
      var altars = new List<unit>();
      var structures = new List<unit>();
      Scan(p, builderTypes, hallTypes, workers, halls, altars, structures);
      s.HasWorkers = workers.Count > 0;
      // WC3's town-hall flag is authoritative. Remember its actual rawcode even after it is lost;
      // a faction with no observed hall cannot safely guess a buildable hall from upgrade categories.
      if (halls.Count > 0)
      {
        s.HallType = GetUnitTypeId(halls[0]);
        if (!AiProduction.ListHas(hallTypes, s.HallType))
        {
          hallTypes.Add(s.HallType);
        }
      }
      if (!s.HomeSet)
      {
        var initial = workers.Count > 0 ? workers[0] : (halls.Count > 0 ? halls[0] : null);
        if (initial != null)
        {
          // 0.88.3: the hall next to the first worker, not the spot where that worker happened to stand.
          var nearest = 2500f * 2500f;
          var center = initial;
          for (var h = 0; h < halls.Count; h++)
          {
            var dx = GetUnitX(halls[h]) - GetUnitX(initial);
            var dy = GetUnitY(halls[h]) - GetUnitY(initial);
            if (dx * dx + dy * dy < nearest)
            {
              nearest = dx * dx + dy * dy;
              center = halls[h];
            }
          }
          s.HomeX = GetUnitX(center);
          s.HomeY = GetUnitY(center);
        }
        else
        {
          var start = GetPlayerStartLocation(p);
          s.HomeX = GetStartLocationX(start);
          s.HomeY = GetStartLocationY(start);
        }
        s.HomeSet = initial != null;
      }
      if (SimpleBot.HasPerks(p))
      {
        if (workers.Count >= WantedWorkers)
        {
          var local = 0;
          var nearest = -1f;
          for (var h = 0; h < halls.Count; h++)
          {
            var dx = GetUnitX(halls[h]) - s.HomeX;
            var dy = GetUnitY(halls[h]) - s.HomeY;
            var dist = dx * dx + dy * dy;
            if (nearest < 0f || dist < nearest)
            {
              nearest = dist;
              local = h;
            }
          }
          if (halls.Count > 0)
          {
            s.HallType = GetUnitTypeId(halls[local]);
          }
          for (var i = 0; i < halls.Count; i++)
          {
            if (AiBuildPlan.UpgradeHall(p, halls[(local + i) % halls.Count]))
            {
              break;
            }
          }
        }
        for (var i = 0; i < altars.Count; i++)
        {
          AiAltars.TrainHeroes(altars[i], fac, p);
        }
      }
      if (workers.Count == 0 && builderTypes.Count == 0)
      {
        Explain(p, s, "no Builder category and no native worker found");
        return;
      }
      if (s.Projects.Count >= WantedWorkers)
      {
        return;
      }
      s.Shore = false;
      var trained = false;
      if (workers.Count < WantedWorkers)
      {
        trained = TrainWorker(p, builderTypes, structures);
      }
      if (workers.Count == 0 && s.Projects.Count == 0)
      {
        Explain(p, s, trained ? "no worker; town hall training/queued" : "no worker; no accepted train order");
        return;
      }
      for (var i = 0; i < s.Projects.Count; i++)
      {
        workers.Remove(s.Projects[i].Worker);
      }
      if (workers.Count == 0)
      {
        return;
      }
      // Enumeration order can put a distant worker ahead of one standing at the HQ.
      // Give the local worker the first attempt, but retain workers with different build menus.
      var closest = 0;
      var bestDistance = -1f;
      for (var i = 0; i < workers.Count; i++)
      {
        var dx = GetUnitX(workers[i]) - s.HomeX;
        var dy = GetUnitY(workers[i]) - s.HomeY;
        var distance = dx * dx + dy * dy;
        if (bestDistance < 0f || distance < bestDistance)
        {
          closest = i;
          bestDistance = distance;
        }
      }
      var first = workers[0];
      workers[0] = workers[closest];
      workers[closest] = first;
      // No buildable hall is present in some factions. Do not invent one.
      var localHallMissing = !s.Established && AiBuildSites.AnyHallNear(p, hallTypes, s.HomeX, s.HomeY, 1900f) == null;
      if ((halls.Count == 0 || localHallMissing) && hallTypes.Count > 0)
      {
        for (var i = 0; i < hallTypes.Count; i++)
        {
          if (Build(p, s, workers, hallTypes, hallTypes[i], false, false, 0f, 0f))
          {
            return;
          }
        }
        Explain(p, s, "no town hall; " + s.LastBuildFailure);
        // Other producers may still be recoverable if this faction cannot reconstruct a hall.
      }
      // C7 build order:
      // 1) 1st Barracks (never starved by farms/utility)
      // 2) On-demand Farms up to FoodCapCeiling (removes hard 6-farm cap and upgraded-farm loops)
      // 3) Altar (1x) so heroes stay trainable/revivable
      // 4) Unit-producing military buildings x2 each (Barracks first, then Magic/Siege/Specialist/Flying),
      //    building missing buildable prerequisites immediately
      // 5) Every other buildable non-shipyard building x1 (Research, Shop, Tower, etc.)
      // 6) Expand with forward Town Halls
      var shipyards = new List<int>();
      var farmTypes = new List<int>();
      var towerTypes = new List<int>();
      var altarTypes = new List<int>();
      var barracksTypes = new List<int>();
      AiProduction.AddCategory(fac, UnitCategory.Shipyard, shipyards);
      AiProduction.AddCategory(fac, UnitCategory.Farm, farmTypes);
      AiProduction.AddCategory(fac, UnitCategory.Tower, towerTypes);
      AiProduction.AddCategory(fac, UnitCategory.Altar, altarTypes);
      AiProduction.AddCategory(fac, UnitCategory.Barracks, barracksTypes);
      var all = ProductionTypes(fac);
      var military = AiBuildPlan.MilitaryBuildings(p, workers, all, hallTypes, altarTypes, shipyards);

      // Step 1: 1st Barracks before farms or utility buildings
      if (TryBuildFirstBarracks(p, s, workers, hallTypes, barracksTypes))
      {
        return;
      }

      // Step 2: On-demand farm when food headroom drops below FarmHeadroom and still under ceiling
      if (TryBuildFarmIfNeeded(p, s, workers, hallTypes, farmTypes, towerTypes))
      {
        return;
      }

      // Step 3: Altar (1x) early so heroes train/revive and destroyed altars are rebuilt
      if (altars.Count == 0 && TryBuildCategoryOnce(p, s, workers, hallTypes, altarTypes))
      {
        return;
      }

      // Step 4: Every unit-producing military building up to TargetProducers (2), Barracks first
      var missing = 0;
      for (var wanted = 1; wanted <= TargetProducers; wanted++)
      {
        for (var i = 0; i < military.Count; i++)
        {
          var type = military[i];
          if (AiBuildPlan.FamilyCount(p, type) >= wanted || p.GetPlayerData().GetObjectLimit(type) < wanted)
          {
            continue;
          }
          if (TryBuildOrUnblock(p, s, workers, hallTypes, type))
          {
            return;
          }
          missing++;
          if (s.OrdersThisVisit >= 8)
          {
            return;
          }
        }
        if (SimpleBot.HasPerks(p) && AiBuildPlan.UpgradeForCoverage(p, s, structures, hallTypes, wanted))
        {
          return;
        }
      }

      // Step 5: Every other buildable non-shipyard building once (Research, Shop, Tower, Waygate, etc.)
      var others = AiBuildPlan.OtherBuildings(p, workers, military, hallTypes, farmTypes, altarTypes, shipyards, fac);
      for (var i = 0; i < others.Count; i++)
      {
        var type = others[i];
        if (AiBuildPlan.FamilyCount(p, type) >= 1)
        {
          continue;
        }
        if (TryBuildOrUnblock(p, s, workers, hallTypes, type))
        {
          return;
        }
        missing++;
        if (s.OrdersThisVisit >= 8)
        {
          return;
        }
      }
      s.Shore = false;
      if (missing > 0)
      {
        Explain(p, s, "hall " + GetObjectName(s.HallType) + "; " +
          (s.Blocked != "" ? s.Blocked : s.LastBuildFailure));
      }
      if (s.Projects.Count > 0)
      {
        return; // serialize expansion planning so hall and local producer caps include completions
      }
      if (!SimpleBot.HasPerks(p) || hallTypes.Count == 0 || all.Count == 0)
      {
        if (missing == 0)
        {
          Explain(p, s, all.Count == 0 ? "no production types in faction+AiData" :
            "production satisfied; no perk-based expansion");
        }
        return; // fair autopilot performs recovery, but not free, CP-triggered bonus expansion
      }
      for (var i = s.Forward.Count - 1; i >= 0; i--)
      {
        var b = s.Forward[i];
        if (AiBuildSites.AnyHallNear(p, hallTypes, b.X, b.Y, 750f) == null)
        {
          s.Forward.RemoveAt(i);
        }
      }
      // Finish existing forward bases before opening another. Two producers TOTAL per base, not per type.
      for (var i = 0; i < s.Forward.Count; i++)
      {
        var b = s.Forward[i];
        if (SimpleBot.Clock - b.CreatedAt < 45f)
        {
          continue; // let the town hall begin construction first
        }
        var amount = AiBuildSites.ProducerCountNear(p, all, b.X, b.Y, 2600f);
        if (amount < ForwardProducers)
        {
          // Try all types, not just one which this faction's workers may be unable to construct.
          for (var k = 0; k < all.Count; k++)
          {
            if (Build(p, s, workers, hallTypes, all[(amount + k) % all.Count], false, true, b.X, b.Y))
            {
              return;
            }
          }
          return;
        }
      }
      var ownedCps = p.GetPlayerData().ControlPoints.Count;
      var wantedBases = ownedCps >= ExpandCps2 ? 3 : (ownedCps >= ExpandCps1 ? 2 : 1);
      if (wantedBases > MaxBases)
      {
        wantedBases = MaxBases;
      }
      if (1 + s.Forward.Count >= wantedBases)
      {
        if (missing == 0)
        {
          Explain(p, s, "production satisfied; hall count " + I2S(halls.Count) +
            "/" + I2S(wantedBases) + " at " + I2S(ownedCps) + " CPs");
        }
        return;
      }
      if (SimpleBot.Clock < s.NextExpansion)
      {
        return;
      }
      s.NextExpansion = SimpleBot.Clock + ExpansionInterval;
      // AiRoutes.StagePoint: last friendly node on the attack route. Own/allied CP ~two walk edges back.
      if (AiBuildSites.ForwardAnchor(p, hallTypes, workers, s.Forward, out var fx, out var fy))
      {
        if (!Build(p, s, workers, hallTypes, Cheapest(hallTypes), true, true, fx, fy))
        {
          Explain(p, s, "forward hall blocked; " + s.LastBuildFailure);
        }
      }
      else
      {
        Explain(p, s, "no reachable safe forward CP");
      }
    }

    private static void Scan(player p, List<int> builderTypes, List<int> hallTypes, List<unit> workers, List<unit> halls, List<unit> altars, List<unit> structures)
    {
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        SimpleBot.ProdOps++;
        if (!Alive(u, p))
        {
          continue;
        }
        if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          structures.Add(u);
        }
        if (!IsUnitType(u, UNIT_TYPE_STRUCTURE) && AiBuildData.Menus.ContainsKey(GetUnitTypeId(u)) &&
            (AiProduction.ListHas(builderTypes, GetUnitTypeId(u)) || IsUnitType(u, UNIT_TYPE_PEON)))
        {
          workers.Add(u);
        }
        else if (IsUnitType(u, UNIT_TYPE_TOWNHALL) || AiProduction.ListHas(hallTypes, GetUnitTypeId(u)))
        {
          halls.Add(u);
        }
        else if (AiData.AltarHeroes.ContainsKey(GetUnitTypeId(u)) || GetUnitAbilityLevel(u, FourCC("Arev")) > 0)
        {
          altars.Add(u);
        }
      }
      DestroyGroup(g);
    }

    private static bool TrainWorker(player p, List<int> types, List<unit> halls)
    {
      var busyHall = false;
      for (var h = 0; h < halls.Count; h++)
      {
        if (!AiBuildData.Products.TryGetValue(GetUnitTypeId(halls[h]), out var menu))
        {
          continue;
        }
        var trainsWorker = false;
        for (var i = 0; i < types.Count; i++)
        {
          if (System.Array.IndexOf(menu, types[i]) >= 0)
          {
            trainsWorker = true;
            break;
          }
        }
        if (!trainsWorker)
        {
          continue;
        }
        // Never overwrite an active training / upgrade order.
        if (GetUnitCurrentOrder(halls[h]) != 0)
        {
          busyHall = true;
          continue; // another hall may be idle
        }
        for (var i = 0; i < types.Count; i++)
        {
          var accepted = SimpleBot.HasPerks(p) ? AiTech.FreeOrder(p, halls[h], types[i])
                        : IssueImmediateOrderById(halls[h], types[i]);
          if (accepted)
          {
            SimpleBot.Log("builder: " + SimpleBot.FacName(p) + " training " + GetObjectName(types[i]));
            return true;
          }
        }
      }
      return busyHall;
    }

    private static List<int> ProductionTypes(Faction f)
    {
      var types = new List<int>();
      for (var c = 0; c < ProducerCats.Length; c++)
      {
        var cat = new List<int>();
        AiProduction.AddCategory(f, ProducerCats[c], cat);
        for (var i = 0; i < cat.Count; i++)
        {
          if (AiData.Trains.ContainsKey(cat[i]) && !AiProduction.ListHas(types, cat[i]))
          {
            types.Add(cat[i]);
          }
        }
      }
      return types;
    }

    private static bool TryBuildOrUnblock(player p, AiBuildState s, List<unit> workers, List<int> hallTypes, int type)
    {
      s.Shore = false;
      var req = AiBuildPlan.Missing(p, type);
      if (req != 0 && !AiProduction.ListHas(hallTypes, req) && AiBuildPlan.OnAnyMenu(workers, req)
          && p.GetPlayerData().GetObjectLimit(req) > 0 && AiBuildPlan.FamilyCount(p, req) == 0)
      {
        if (Build(p, s, workers, hallTypes, req, false, false, 0f, 0f))
        {
          return true;
        }
      }
      return Build(p, s, workers, hallTypes, type, false, false, 0f, 0f);
    }

    private static bool TryBuildFirstBarracks(player p, AiBuildState s, List<unit> workers, List<int> hallTypes,
      List<int> barracksTypes)
    {
      for (var i = 0; i < barracksTypes.Count; i++)
      {
        var bt = barracksTypes[i];
        if (!AiBuildPlan.OnAnyMenu(workers, bt) || p.GetPlayerData().GetObjectLimit(bt) <= 0)
        {
          continue;
        }
        if (AiBuildPlan.FamilyCount(p, bt) >= 1)
        {
          return false;
        }
        return TryBuildOrUnblock(p, s, workers, hallTypes, bt);
      }
      return false;
    }

    private static bool TryBuildFarmIfNeeded(player p, AiBuildState s, List<unit> workers, List<int> hallTypes,
      List<int> farmTypes, List<int> towerTypes)
    {
      var foodCap = GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_CAP);
      var foodCeiling = GetPlayerState(p, PLAYER_STATE_FOOD_CAP_CEILING);
      var foodUsed = GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_USED);
      if (foodCeiling <= 0 || foodCap >= foodCeiling || foodCap - foodUsed >= FarmHeadroom)
      {
        return false;
      }
      for (var k = 0; k < s.Projects.Count; k++)
      {
        if (AiProduction.ListHas(farmTypes, s.Projects[k].Type))
        {
          return false; // one farm project at a time
        }
      }
      for (var fi = 0; fi < farmTypes.Count; fi++)
      {
        var ftype = farmTypes[fi];
        // 0.85.6 (N45): allow Tower+Farm hybrids (e.g. Ahn'Qiraj Pillar of C'thun n071); OnAnyMenu already filters non-buildable upgraded towers.
        if (!AiBuildPlan.OnAnyMenu(workers, ftype))
        {
          continue;
        }
        var flimit = p.GetPlayerData().GetObjectLimit(ftype);
        if (flimit <= 0 || AiBuildPlan.FamilyCount(p, ftype) >= flimit)
        {
          continue;
        }
        if (Build(p, s, workers, hallTypes, ftype, false, false, 0f, 0f))
        {
          return true;
        }
      }
      return false;
    }

    private static bool TryBuildCategoryOnce(player p, AiBuildState s, List<unit> workers, List<int> hallTypes,
      List<int> catTypes)
    {
      for (var i = 0; i < catTypes.Count; i++)
      {
        var t = catTypes[i];
        if (!AiBuildPlan.OnAnyMenu(workers, t) || p.GetPlayerData().GetObjectLimit(t) <= 0
            || AiBuildPlan.FamilyCount(p, t) >= 1)
        {
          continue;
        }
        if (TryBuildOrUnblock(p, s, workers, hallTypes, t))
        {
          return true;
        }
      }
      return false;
    }

    internal static string DumpSummary(player p)
    {
      var id = GetPlayerId(p);
      var s = id >= 0 && id < States.Length ? States[id] : null;
      if (s == null)
      {
        return "";
      }
      var info = "buildProj=" + I2S(s.Projects.Count);
      if (s.LastBuildFailure != "")
      {
        info = info + " buildFail=(" + s.LastBuildFailure + ")";
      }
      return info;
    }

    private static int Cheapest(List<int> types)
    {
      var best = 0;
      for (var i = 0; i < types.Count; i++)
      {
        if (best == 0 || GetUnitGoldCost(types[i]) < GetUnitGoldCost(best))
        {
          best = types[i];
        }
      }
      return best;
    }

    private static bool Build(player p, AiBuildState s, List<unit> workers, List<int> hallTypes, int type, bool expansion,
      bool fixedAnchor, float fixedX, float fixedY)
    {
      s.LastBuildFailure = "";
      var need = AiBuildPlan.Missing(p, type);
      if (need != 0)
      {
        s.Blocked = GetObjectName(type) + " needs " + GetObjectName(need);
        s.LastBuildFailure = s.Blocked;
        return false;
      }
      if (type == 0 || p.GetPlayerData().GetObjectLimit(type) <= 0)
      {
        s.LastBuildFailure = "unknown building type";
        return false;
      }
      if (s.UnbuildableUntil.ContainsKey(type) && SimpleBot.Clock < s.UnbuildableUntil[type])
      {
        s.LastBuildFailure = GetObjectName(type) + " on cooldown";
        return false;
      }
      for (var i = 0; i < s.Projects.Count; i++)
      {
        if (s.Projects[i].Type == type
            || (AiProduction.ListHas(hallTypes, type) && AiProduction.ListHas(hallTypes, s.Projects[i].Type)))
        {
          s.LastBuildFailure = GetObjectName(type) + " already ordered";
          return false;
        }
      }
      var sawWorker = false;
      var sawAnchor = false;
      var sawSite = false;
      var searching = false;
      var halfWidth = AiBuildSites.HalfWidth(type);
      var strict = AiBuildData.NeedsBuildable.Contains(type);
      var rejectedOrders = 0;
      // Try each worker; a worker may have been carried across a sea or may have a different build menu.
      for (var w = 0; w < workers.Count; w++)
      {
        var worker = workers[w];
        if (!AiBuildPlan.OnMenu(worker, type))
        {
          continue;
        }
        sawWorker = true;
        var comp = AiRouteLive.CompAt(GetUnitX(worker), GetUnitY(worker));
        var overflow = OverflowKey(comp, halfWidth, strict);
        float ax = fixedX, ay = fixedY;
        if (fixedAnchor)
        {
          if (comp != AiRouteLive.CompAt(ax, ay))
          {
            continue;
          }
        }
        else
        {
          AiBuildCandidates anchor;
          if (s.Anchors.ContainsKey(comp))
          {
            anchor = s.Anchors[comp];
          }
          else
          {
            anchor = new AiBuildCandidates();
            if (AiBuildSites.HomeAnchor(p, s, hallTypes, s.HomeX, s.HomeY, worker, out ax, out ay))
            {
              anchor.AnchorX = ax;
              anchor.AnchorY = ay;
            }
            else
            {
              // Store a non-null sentinel because CSharp.lua drops dictionary keys assigned null.
              anchor.AnchorFailed = true;
            }
            s.Anchors[comp] = anchor;
          }
          if (anchor.AnchorFailed)
          {
            continue;
          }
          ax = anchor.AnchorX;
          ay = anchor.AnchorY;
          if (s.OverflowAnchors.ContainsKey(overflow) && s.OverflowUntil.ContainsKey(overflow)
              && SimpleBot.Clock < s.OverflowUntil[overflow] && !s.OverflowAnchors[overflow].AnchorFailed)
          {
            ax = s.OverflowAnchors[overflow].AnchorX;
            ay = s.OverflowAnchors[overflow].AnchorY;
          }
        }
        sawAnchor = true;
        // Retry distinct sites immediately for a rejected worker order; do not require a second worker.
        for (var pass = 0; pass < 2; pass++)
        {
          AiBuildCandidates sites = null;
          for (var k = 0; k < s.Sites.Count; k++)
          {
            var cached = s.Sites[k];
            if (cached.AnchorX == ax && cached.AnchorY == ay && cached.Component == comp && cached.Shore == s.Shore
                && cached.HalfWidth == halfWidth && cached.NeedsBuildable == strict)
            {
              sites = cached;
              break;
            }
          }
          // 0.88.3: the first building of a tight home covers all cached sites -- search again instead of leaving.
          if (sites != null && !AiBuildSites.Prune(s, sites))
          {
            s.Sites.Remove(sites);
            sites = null;
          }
          if (sites == null)
          {
            sites = new AiBuildCandidates();
            sites.AnchorX = ax;
            sites.AnchorY = ay;
            sites.Component = comp;
            sites.Shore = s.Shore;
            sites.HalfWidth = halfWidth;
            sites.NeedsBuildable = strict;
            AiBuildSites.FindSites(p, s, sites);
            if (sites.X.Count > 0)
            {
              s.Sites.Add(sites);
            }
          }
          for (var attempt = 0; attempt < sites.X.Count && s.OrdersThisVisit < 8; attempt++)
          {
            var x = sites.X[attempt];
            var y = sites.Y[attempt];
            if (AiBuildSites.IsBadSite(s, x, y) || !AiBuildSites.StructureClear(x, y, halfWidth))
            {
              sites.X.RemoveAt(attempt);
              sites.Y.RemoveAt(attempt);
              attempt--;
              continue;
            }
            if (AiBuildSites.OverlapsProject(s, x, y, halfWidth))
            {
              continue;
            }
            sawSite = true;
            // The grant covers the order and any outstanding cost at the site.
            var gold = GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD);
            var lumber = GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER);
            var bonus = SimpleBot.HasPerks(p);
            var costGold = GetUnitGoldCost(type);
            var costLumber = GetUnitWoodCost(type);
            if (bonus)
            {
              SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, gold + costGold);
              SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, lumber + costLumber);
            }
            s.OrdersThisVisit++;
            BuildOrders++;
            SimpleBot.ProdOps++;
            var pr = new AiBuildProject();
            pr.Worker = worker;
            pr.Type = type;
            pr.X = x;
            pr.Y = y;
            pr.OrderedAt = SimpleBot.Clock;
            pr.NewBase = expansion;
            pr.Subsidized = bonus;
            s.Projects.Add(pr);
            var accepted = IssueBuildOrderById(worker, type, x, y);
            // For accepted orders keep exactly the uncharged subsidy until start.
            // Observe gold and lumber independently (either cost can be zero).
            var heldGold = bonus ? GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) - gold : 0;
            var heldWood = bonus ? GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) - lumber : 0;
            if (bonus && !accepted)
            {
              SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, gold);
              SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, lumber);
            }
            if (!accepted)
            {
              s.Projects.Remove(pr);
              rejectedOrders++;
              // 0.88.3: with the money there, WC3 refuses the PLACE (trees and invisible blockers are not in
              // IsTerrainPathable) -- do not offer the same tile again next visit.
              if (bonus || CanBuy(p, type))
              {
                RecordBadSite(s, x, y, 120f);
              }
              continue;
            }
            if (pr.Building == null)
            {
              pr.TravelGold = heldGold;
              pr.TravelLumber = heldWood;
            }
            Request(p);
            SimpleBot.Log("builder: " + SimpleBot.FacName(p) + " ordered " + GetObjectName(type)
                             + (fixedAnchor ? " forward" : " local") + " at " + I2S(R2I(x)) + "," + I2S(R2I(y)));
            return true;
          }

          // 0.85.7 (N86d): primary anchor pocket is full -> try a secondary reachable safe CP anchor (120 s cooldown).
          // 0.88.3: only after the whole home was searched (AiBuildGrid) and no site is merely busy or was refused now.
          if (sites.Searching)
          {
            searching = true;
            break;
          }
          if (pass == 0 && !fixedAnchor && s.OrdersThisVisit < 8 && sites.X.Count == 0 && rejectedOrders == 0
              && (!s.OverflowUntil.ContainsKey(overflow) || SimpleBot.Clock >= s.OverflowUntil[overflow]))
          {
            var ov = new AiBuildCandidates();
            if (AiBuildSites.FallbackAnchor(p, comp, ax, ay, out var fx, out var fy))
            {
              ov.AnchorX = fx;
              ov.AnchorY = fy;
              s.OverflowAnchors[overflow] = ov;
              s.OverflowUntil[overflow] = SimpleBot.Clock + OverflowCooldown;
              ax = fx;
              ay = fy;
              SimpleBot.Log("builder: " + SimpleBot.FacName(p) + " home full for " + GetObjectName(type) + " -> overflow anchor "
                            + I2S(R2I(ax)) + "," + I2S(R2I(ay)));
              continue;
            }
            ov.AnchorFailed = true;
            s.OverflowAnchors[overflow] = ov;
            s.OverflowUntil[overflow] = SimpleBot.Clock + OverflowCooldown;
          }
          break;
        }
      }
      // A map-owned neutral structure near the HQ used to make Safe() reject every site.
      // Do not blacklist a building type when the underlying problem was simply the location.
      if (rejectedOrders > 0)
      {
        s.LastBuildFailure = GetObjectName(type) + " order rejected by WC3 (" + I2S(rejectedOrders) + ")";
        s.UnbuildableUntil[type] = SimpleBot.Clock + RejectedCooldown;
      }
      else if (!sawWorker)
      {
        s.LastBuildFailure = "no current worker menu for " + GetObjectName(type);
      }
      else if (!sawAnchor)
      {
        s.LastBuildFailure = "no reachable safe HQ/CP anchor for " + GetObjectName(type);
      }
      else if (searching)
      {
        s.LastBuildFailure = "searching home for " + GetObjectName(type);
      }
      else if (!sawSite)
      {
        s.LastBuildFailure = "no open placement for " + GetObjectName(type);
      }
      return false;
    }
  }
}
