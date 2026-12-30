using MacroTools.ControlPoints;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.1: the contracts of a faction in distress (TH-1 to TH-4) and the Scourge's orders (SC-1 to SC-4).
  internal static class RegionalContracts
  {
    private const int WagonsTotal = 6;
    private const int WagonsNeeded = 3;
    private const float WagonEvery = 45f;
    private const float WagonLife = 60f;
    private const float WardHold = 150f;
    private const float WardRelight = 20f;
    private const float LeaveCity = 2500f;

    internal static bool Prepare(ContractInstance c, player client)
    {
      var code = c.Def.Code;
      if (code == "TH-1")
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        if (cp?.Unit == null)
        {
          return false;
        }

        OpenWorkContracts.PlaceBeside(c, GetUnitX(cp.Unit), GetUnitY(cp.Unit), 1700f, client);
        return true;
      }

      if (code == "TH-2")
      {
        return PrepareRoad(c);
      }

      if (code == "TH-3" || code == "TH-4")
      {
        var seat = ContractSites.SeatOf(client);
        if (seat == null)
        {
          return false;
        }

        c.TargetCpTypeId = seat.UnitType;
        if (code == "TH-4")
        {
          c.AggressorSlot = GetPlayerId(seat.Owner) < 24 ? GetPlayerId(seat.Owner) : c.AggressorSlot;
          OpenWorkContracts.PlaceBeside(c, GetUnitX(seat.Unit), GetUnitY(seat.Unit), 2600f, client);
          return true;
        }

        c.TargetX = GetUnitX(seat.Unit) + 300f;
        c.TargetY = GetUnitY(seat.Unit) - 300f;
        AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY);
        return true;
      }

      if (code == "SC-1")
      {
        var site = ContractSites.SiteNear(client, 6);
        c.Site = Digs.Anchors.SiteNames[site];
        c.TargetX = ContractSites.AnchorX(site, 0);
        c.TargetY = ContractSites.AnchorY(site, 0);
        return true;
      }

      if (code == "SC-2" || code == "SC-4")
      {
        var cp = code == "SC-2" ? ContractSites.EnemyCpNear(client, true) : RivalSeat(client);
        if (cp == null)
        {
          return false;
        }

        c.TargetCpTypeId = cp.UnitType;
        OpenWorkContracts.PlaceBeside(c, GetUnitX(cp.Unit), GetUnitY(cp.Unit), 2000f, client);
        return true;
      }

      // SC-3: the cart waits at Andorhal; corpses lie wherever a battle was
      c.TargetX = 12352f;
      c.TargetY = 9536f;
      return code == "SC-3";
    }

    // the nearest seat that a rival still holds himself
    private static ControlPoint RivalSeat(player client)
    {
      if (!ContractSites.HomeOf(client, out var x, out var y))
      {
        return null;
      }

      ControlPoint best = null;
      var bestDist = 1e14f;
      for (var i = 0; i < 24; i++)
      {
        var seat = ContractSites.IsRival(client, Player(i)) ? ContractSites.SeatOf(Player(i)) : null;
        if (seat == null || seat.Owner != Player(i))
        {
          continue;
        }

        var d = AdventurerUtil.DistSq(x, y, GetUnitX(seat.Unit), GetUnitY(seat.Unit));
        if (d < bestDist)
        {
          bestDist = d;
          best = seat;
        }
      }

      return best;
    }

    // the road = from the aggressor's nearest other control point to the one he took
    private static bool PrepareRoad(ContractInstance c)
    {
      var lost = AiApi.SafeCp(c.TargetCpTypeId);
      if (lost?.Unit == null || c.AggressorSlot < 0)
      {
        return false;
      }

      var bx = GetUnitX(lost.Unit);
      var by = GetUnitY(lost.Unit);
      var from = RoadFrom(lost, Player(c.AggressorSlot));
      if (from == null)
      {
        return false;
      }

      c.RoadAx = GetUnitX(from.Unit);
      c.RoadAy = GetUnitY(from.Unit);
      c.RoadBx = bx;
      c.RoadBy = by;
      c.TargetX = (c.RoadAx + bx) * 0.5f;
      c.TargetY = (c.RoadAy + by) * 0.5f;
      if (!AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY)
          || AiApi.Landmass(c.TargetX, c.TargetY) != AiApi.Landmass(bx, by))
      {
        // the middle of the road is a mountain: he meets the witness near the end of it
        OpenWorkContracts.PlaceBeside(c, bx, by, 1700f, Player(c.ClientSlot));
      }

      return true;
    }

    private static ControlPoint RoadFrom(ControlPoint lost, player foe)
    {
      var x = GetUnitX(lost.Unit);
      var y = GetUnitY(lost.Unit);
      return ContractSites.NearestCp(x, y, cp => cp != lost && cp.Owner == foe
        && AiApi.Landmass(GetUnitX(cp.Unit), GetUnitY(cp.Unit)) == AiApi.Landmass(x, y));
    }

    // TH-2 is only offered where wagons can drive at all
    internal static bool HasRoad(int lostCpTypeId, int foeSlot)
    {
      var lost = AiApi.SafeCp(lostCpTypeId);
      return lost?.Unit != null && foeSlot >= 0 && RoadFrom(lost, Player(foeSlot)) != null;
    }

    internal static void Start(ContractInstance c)
    {
      var code = c.Def.Code;
      if (code == "TH-1")
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        // Section 5: Shoot 2 of 3 signal fires (2 pips each, 1150 round lost point)
        c.Marks = MarkSet.Shoot(2);
        for (var i = 0; i < 3; i++)
        {
          var a = i * 2.094395f + 0.6f;
          c.Marks.Add(GetUnitX(cp.Unit) + 1150f * Cos(a), GetUnitY(cp.Unit) + 1150f * Sin(a), true);
        }

        c.Step("Shoot 2 of 3 signal fires round " + cp.Name + " with [Q] (0 of 2)");
        if (AiApi.IsBot(Player(c.ClientSlot)))
        {
          AiApi.SetCpGoal(Player(c.ClientSlot), "brann_th1", c.TargetCpTypeId, AiApi.PriorityHigh, 180f, false);
        }
      }
      else if (code == "TH-2")
      {
        // Correction B: wagons start spawning only when Brann arrives near the supply road
        c.Step("Reach the supply road and destroy 3 of 6 wagons (0 of 3)");
        c.PingBrann(c.RoadAx, c.RoadAy);
      }
      else if (code == "TH-3")
      {
        StartWards(c);
      }
      else if (code == "TH-4")
      {
        StartArchive(c);
      }
      else if (code == "SC-1")
      {
        var site = Digs.Anchors.FindSite(c.Site);
        c.Marks = c.LongMode ? new MarkSet(8f) : MarkSet.Touch();
        for (var i = 1; i <= 3; i++)
        {
          c.Marks.Add(ContractSites.AnchorX(site, i), ContractSites.AnchorY(site, i), false);
        }

        c.Step("Fill 3 wells (0 of 3)");
      }
      else if (code == "SC-2" || code == "SC-4")
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        c.Marks = MarkSet.Quietly(code == "SC-2" ? 6f : 10f, 450f);
        c.Marks.Add(GetUnitX(cp.Unit), GetUnitY(cp.Unit), true);
        c.Step(code == "SC-2" ? "Stand quietly at " + cp.Name + " (6 s)"
          : "Read the archive of " + cp.Name + " (10 s without being hit)");
      }
      else if (code == "SC-3")
      {
        c.Step("Collect 10 corpses: walk over a battlefield (0 of 10)");
      }
    }

    internal static void Tick(ContractInstance c, float dt)
    {
      var code = c.Def.Code;
      if (code == "TH-1")
      {
        TickBanner(c, dt);
      }
      else if (code == "TH-2")
      {
        TickWagons(c);
      }
      else if (code == "TH-3")
      {
        TickWards(c, dt);
      }
      else if (code == "TH-4")
      {
        TickArchive(c, dt);
      }
      else if (code == "SC-1")
      {
        if (c.Marks.Tick(dt))
        {
          c.Step("Poison 3 wells (" + I2S(c.Marks.DoneCount) + " of 3, 8 s each)");
          if (c.Marks.DoneCount >= 3)
          {
            ContractEngine.Complete(c);
          }
        }
      }
      else if (code == "SC-2")
      {
        if (c.Marks.Tick(dt))
        {
          ContractEngine.Complete(c);
        }
      }
      else if (code == "SC-3")
      {
        TickCorpses(c);
      }
      else if (code == "SC-4")
      {
        TickRobbery(c, dt);
      }
    }

    // ---- TH-1: Reclaim the Banner -------------------------------------------------------------------------------------

    private static void TickBanner(ContractInstance c, float dt)
    {
      var cp = AiApi.SafeCp(c.TargetCpTypeId);
      if (cp?.Unit == null)
      {
        return;
      }

      c.Marks.Tick(dt);
      if (c.Marks.DoneCount > c.Progress)
      {
        c.Progress = c.Marks.DoneCount;
        c.HasMadeProgress = true;
        if (c.Progress < 2)
        {
          Warn(c, c.Marks.X[c.Marks.LastDone], c.Marks.Y[c.Marks.LastDone],
            "Brann Bronzebeard is sabotaging your positions at " + cp.Name + "!");
          c.Step("Shoot 2 of 3 signal fires round " + cp.Name + " (1 of 2)");
        }
        else if (c.Progress == 2)
        {
          // Apply all 3 known effects once when 2 signal fires are shot (tower silent 90 s, -5 CP lvl, 8 militia)
          Sabotage(c, cp, 0);
          Sabotage(c, cp, 1);
          Sabotage(c, cp, 2);
          if (!c.LongMode)
          {
            ContractEngine.Complete(c);
            return;
          }

          c.Step("Now " + cp.Name + " must fall to your client (his troops or you)");
        }
      }

      if (c.LongMode && c.Marks.DoneCount >= 2 && cp.Owner == Player(c.ClientSlot))
      {
        ContractEngine.Complete(c);
      }
    }

    private static void Sabotage(ContractInstance c, ControlPoint cp, int which)
    {
      if (which == 0)
      {
        cp.ControlLevel = cp.ControlLevel > 5f ? cp.ControlLevel - 5f : 0f;
        Tell.NoteBrann("Supply cache burned: " + cp.Name + " lost 5 Control Levels.");
      }
      else if (which == 1)
      {
        Tell.NoteBrann(ContractEffects.SilenceTower(cp, 90f) ? "Signal fire put out: the tower of " + cp.Name
          + " holds its fire for 90 s." : "Signal fire put out. The tower stands empty anyway.");
      }
      else
      {
        Slot.RegionalMilitia.Raise(Player(c.ClientSlot), c.Marks.X[which], c.Marks.Y[which], 8, 180f);
        Tell.NoteBrann("Muster horn blown: 8 militia rally to your client.");
      }
    }

    // ---- TH-2: Cut the Supply Line ------------------------------------------------------------------------------------

    private static trigger _wagonDeathTrig;

    private static void EnsureWagonDeathHook()
    {
      if (_wagonDeathTrig != null)
      {
        return;
      }

      _wagonDeathTrig = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(_wagonDeathTrig, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(_wagonDeathTrig, () =>
      {
        var dead = GetTriggerUnit();
        if (dead == null || GetUnitTypeId(dead) != AdventurerConfig.SupplyWagonId)
        {
          return;
        }

        var killer = GetKillingUnit();
        var kOwner = killer != null ? GetOwningPlayer(killer) : null;
        for (var ci = 0; ci < ContractEngine.Active.Count; ci++)
        {
          var c = ContractEngine.Active[ci];
          if (c.Def.Code != "TH-2")
          {
            continue;
          }

          var idx = c.Targets.IndexOf(dead);
          if (idx < 0)
          {
            continue;
          }

          // D9: only kills by Brann or the client (or client's team) count
          var client = Player(c.ClientSlot);
          var clientTeam = client.GetPlayerData().Team;
          var credit = kOwner == AdventurerState.Owner || kOwner == client
                       || (kOwner != null && clientTeam != null && kOwner.GetPlayerData().Team == clientTeam);
          c.Targets.RemoveAt(idx);
          c.TargetUntil.RemoveAt(idx);
          if (credit)
          {
            c.WagonsKilled++;
            c.HasMadeProgress = true;
            c.Step("Destroy 3 of 6 supply wagons (" + I2S(c.WagonsKilled) + " of 3)");
          }
          else
          {
            Tell.NoteBrann("A supply wagon was lost to another army (does not count).");
          }
        }
      });
    }

    private static void TickWagons(ContractInstance c)
    {
      EnsureWagonDeathHook();
      // Correction B: wagons start spawning ONLY when Brann arrives near the road
      if (!c.Arrived)
      {
        if (!AdventurerUtil.HeroWithin(c.RoadAx, c.RoadAy, 1400f)
            && !AdventurerUtil.HeroWithin(c.RoadBx, c.RoadBy, 1400f))
        {
          return;
        }

        c.Arrived = true;
        c.StageAt = AdventurerState.Clock;
      }

      if (c.WagonsSpawned < WagonsTotal && AdventurerState.Clock >= c.StageAt)
      {
        c.WagonsSpawned++;
        c.StageAt = AdventurerState.Clock + 45f; // Section 5: one each 45 s
        // D9: wagons belong to the enemy aggressor player, not Neutral Hostile
        var owner = c.AggressorSlot >= 0 && c.AggressorSlot < 24
          ? Player(c.AggressorSlot)
          : Player(PLAYER_NEUTRAL_AGGRESSIVE);
        var w = CreateUnit(owner, AdventurerConfig.SupplyWagonId, c.RoadAx, c.RoadAy, 0f);
        if (w != null)
        {
          RemoveGuardPosition(w);
          UnitAddSleep(w, false);
          IssuePointOrder(w, "move", c.RoadBx, c.RoadBy);
          c.Targets.Add(w);
          c.TargetUntil.Add(AdventurerState.Clock + WagonLife);
        }

        Tell.NoteBrann("Supply wagon " + I2S(c.WagonsSpawned) + " of " + I2S(WagonsTotal) + " is on the road.");
        c.PingBrann(c.RoadAx, c.RoadAy);
      }

      for (var i = c.Targets.Count - 1; i >= 0; i--)
      {
        var w = c.Targets[i];
        if (!AdventurerUtil.IsAlive(w))
        {
          // Already removed in death trigger if credited; clean up any stale entry
          c.Targets.RemoveAt(i);
          c.TargetUntil.RemoveAt(i);
        }
        else if (AdventurerState.Clock >= c.TargetUntil[i]
                 || AdventurerUtil.DistSq(GetUnitX(w), GetUnitY(w), c.RoadBx, c.RoadBy) < 350f * 350f)
        {
          c.Targets.RemoveAt(i);
          c.TargetUntil.RemoveAt(i);
          RemoveUnit(w);
          Tell.NoteBrann("A supply wagon got through.");
        }
        else
        {
          // Keep issuing move so bot AI cannot divert the wagon off the supply road
          IssuePointOrder(w, "move", c.RoadBx, c.RoadBy);
        }
      }

      if (c.WagonsKilled >= WagonsNeeded)
      {
        ContractEngine.Complete(c);
      }
      else if (c.WagonsSpawned >= WagonsTotal && c.Targets.Count == 0)
      {
        ContractEngine.EndContract(c, ContractStatus.Failed); // too many got through
      }
    }

    // ---- TH-3: Hold the Gate (1 ward stone burns 90 s, 10 s relight; Long: 3 stones, 150 s, 20 s) --------------------

    private static void StartWards(ContractInstance c)
    {
      var seat = AiApi.SafeCp(c.TargetCpTypeId);
      var count = c.LongMode ? 3 : 1;
      c.Marks = c.LongMode ? new MarkSet(5f) { Radius = 220f } : MarkSet.Touch();
      for (var i = 0; i < count; i++)
      {
        var a = i * 2.094395f + 1.570796f;
        c.Marks.Add(GetUnitX(seat.Unit) + 750f * Cos(a), GetUnitY(seat.Unit) + 750f * Sin(a), true);
        c.Targets.Add(null);
        c.TargetUntil.Add(0f);
      }

      c.Step(c.LongMode
        ? "Light the 3 ward stones round " + seat.Name + " (5 s each)"
        : "Touch the ward stone before " + seat.Name + " and keep it burning (90 s)");
    }

    private static void TickWards(ContractInstance c, float dt)
    {
      var client = Player(c.ClientSlot);
      var seat = AiApi.SafeCp(c.TargetCpTypeId);
      if (seat?.Unit == null || seat.Owner != client)
      {
        Tell.NoteBrann("The seat has fallen. There is no gate left to hold.");
        ContractEngine.EndContract(c, ContractStatus.Failed);
        return;
      }

      var needed = c.LongMode ? 3 : 1;
      var holdGoal = c.LongMode ? WardHold : 90f;
      var relightCd = c.LongMode ? WardRelight : 10f;

      for (var i = 0; i < needed; i++)
      {
        if (c.Marks.Done[i] && !AdventurerUtil.IsAlive(c.Targets[i]))
        {
          c.TargetUntil[i] = AdventurerState.Clock + relightCd;
          c.Marks.Reopen(i);
          Tell.NoteBrann("The ward stone broke! Touch it again in " + I2S(R2I(relightCd)) + " s.");
        }
      }

      if (c.Marks.Tick(dt))
      {
        var i = c.Marks.LastDone;
        if (AdventurerState.Clock < c.TargetUntil[i])
        {
          c.Marks.Reopen(i);
          Tell.NoteBrann("The broken stone is still too hot.");
        }
        else
        {
          c.HasMadeProgress = true;
          c.Targets[i] = CreateUnit(client, AdventurerConfig.WardStoneId, c.Marks.X[i], c.Marks.Y[i], 270f);
          if (i == 0)
          {
            Warn(c, c.Marks.X[i], c.Marks.Y[i], "A ward stone burns before " + seat.Name + "!");
          }
        }
      }

      var burning = c.Marks.DoneCount >= needed;
      ContractEffects.ShieldOwner = burning ? client : null;
      ContractEffects.ShieldX = GetUnitX(seat.Unit);
      ContractEffects.ShieldY = GetUnitY(seat.Unit);
      if (burning)
      {
        c.Seconds += dt;
      }

      if (c.Seconds >= holdGoal)
      {
        ContractEngine.Complete(c);
      }
      else if (R2I(AdventurerState.Clock) % 5 == 0)
      {
        c.Step("Ward burning: " + I2S(R2I(c.Seconds)) + " of " + I2S(R2I(holdGoal)) + " s");
      }
    }

    // ---- TH-4: Save the Archives (3 hidden boxes in Beacon, touch 2; Long: return to workshop) -----------------------

    private static void StartArchive(ContractInstance c)
    {
      var seat = AiApi.SafeCp(c.TargetCpTypeId);
      c.Marks = c.LongMode ? new MarkSet(8f) { Hidden = true } : new MarkSet(0f, MarkSet.ModeTouch) { Hidden = true };
      for (var i = 0; i < 3; i++)
      {
        var a = i * 2.094395f + GetRandomReal(0f, 1.6f);
        var d = GetRandomReal(550f, 1100f);
        c.Marks.Add(GetUnitX(seat.Unit) + d * Cos(a), GetUnitY(seat.Unit) + d * Sin(a), true);
      }

      c.PingBrann(GetUnitX(seat.Unit), GetUnitY(seat.Unit));
      c.Step("Touch 2 of 3 boxes within 1,100 of " + seat.Name + " (glow only in Beacon [W])");
    }

    private static void TickArchive(ContractInstance c, float dt)
    {
      var seat = AiApi.SafeCp(c.TargetCpTypeId);
      var hero = AdventurerUtil.ActiveUnit();
      if (seat?.Unit == null || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (c.Marks.DoneCount < 2)
      {
        if (c.Marks.Tick(dt))
        {
          c.HasMadeProgress = true;
          if (c.Marks.DoneCount >= 2 && !c.LongMode)
          {
            ContractEngine.Complete(c);
            return;
          }

          c.Step(c.Marks.DoneCount < 2 ? "Strongbox 1 of 2 open. They are looking for you now"
            : "Bring the books to any League workshop");
          if (c.Marks.DoneCount == 1)
          {
            c.StageAt = AdventurerState.Clock;
          }
        }
      }
      else if (Workshops.IsAtOpenWorkshop(GetUnitX(hero), GetUnitY(hero)))
      {
        ContractEngine.Complete(c);
        return;
      }

      // D8: ping enemy holder (never the client) every 20 s only while visible inside the city
      var holder = seat.Owner;
      if (c.Marks.DoneCount > 0 && AdventurerState.Clock >= c.StageAt && !IsUnitHidden(hero)
          && !IsUnitInvisible(hero, holder) && holder != Player(c.ClientSlot)
          && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), GetUnitX(seat.Unit), GetUnitY(seat.Unit)) < LeaveCity * LeaveCity)
      {
        c.StageAt = AdventurerState.Clock + 20f;
        if (GetPlayerId(holder) < 24)
        {
          Tell.Note(holder, "Somebody is robbing the old library in " + seat.Name + "!");
          if (GetLocalPlayer() == holder)
          {
            PingMinimap(GetUnitX(hero), GetUnitY(hero), 4f);
          }
        }
      }
    }

    // ---- the Scourge's orders -----------------------------------------------------------------------------------------

    private static void TickCorpses(ContractInstance c)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        return;
      }

      var before = c.Progress;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, GetUnitX(hero), GetUnitY(hero), 260f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (c.Progress < 10 && GetUnitTypeId(u) != 0 && !AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_HERO)
            && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !IsUnitType(u, UNIT_TYPE_MECHANICAL)
            && !IsUnitType(u, UNIT_TYPE_SUMMONED))
        {
          c.Progress++;
          RemoveUnit(u);
        }
      }

      DestroyGroup(g);
      if (c.Progress != before)
      {
        c.Step("Collect 10 corpses: walk over a battlefield (" + I2S(c.Progress) + " of 10)");
      }

      if (c.Progress >= 10)
      {
        ContractEngine.Complete(c);
      }
    }

    private static void TickRobbery(ContractInstance c, float dt)
    {
      var hero = AdventurerState.Hero;
      if (c.Stage == 0)
      {
        if (c.Marks.Tick(dt))
        {
          if (!c.LongMode)
          {
            ContractEngine.Complete(c);
            return;
          }

          c.Stage = 1;
          c.Step("Get out of the city (2,000 away)");
          var cp = AiApi.SafeCp(c.TargetCpTypeId);
          if (cp?.Unit != null && GetPlayerId(cp.Owner) < 24)
          {
            Tell.Alarm(cp.Owner, "sc4", "A thief in League colours is in the archive of " + cp.Name + "!", true,
              c.Marks.X[0], c.Marks.Y[0]);
          }
        }

        return;
      }

      if (!AdventurerUtil.IsAlive(hero))
      {
        c.Stage = 0;
        c.Marks.Reopen(0);
        c.Step("They took the books back. Rob the archive again");
      }
      else if (!IsUnitHidden(hero)
               && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), c.Marks.X[0], c.Marks.Y[0]) > 2000f * 2000f)
      {
        ContractEngine.Complete(c);
      }
    }

    // one warning per contract for the named aggressor
    private static void Warn(ContractInstance c, float x, float y, string text)
    {
      if (c.AlertedAggressor || c.AggressorSlot < 0)
      {
        return;
      }

      c.AlertedAggressor = true;
      Tell.Alarm(Player(c.AggressorSlot), "contract_warn", text, true, x, y);
    }

    internal static bool Reward(ContractInstance c, player client)
    {
      var code = c.Def.Code;
      if (code == "TH-2")
      {
        var foe = Player(c.AggressorSlot);
        ContractEffects.StarveArmy(c.RoadBx, c.RoadBy, 4000f, 180f, true, p => p == foe);
      }
      else if (code == "TH-4")
      {
        AdventurerUtil.AddKnowledge(client, 30);
        AdventurerUtil.AddGold(client, 200);
      }
      else if (code == "SC-1")
      {
        for (var i = 0; i < c.Marks.X.Count; i++)
        {
          ContractEffects.StarveArmy(c.Marks.X[i], c.Marks.Y[i], 2500f, 180f, false, p => ContractSites.IsRival(client, p));
        }
      }
      else if (code == "SC-2")
      {
        ContractEffects.SilenceTower(AiApi.SafeCp(c.TargetCpTypeId), 90f);
      }
      else if (code == "SC-3")
      {
        ContractEffects.GiveUnits(client, FourCC("uske"), c.TargetX, c.TargetY, 6, 180f);
      }
      else if (code == "SC-4")
      {
        AdventurerUtil.AddKnowledge(client, 15);
      }
      else
      {
        return code == "TH-1" || code == "TH-3"; // the banner and the held gate are the reward
      }

      return true;
    }
  }
}
