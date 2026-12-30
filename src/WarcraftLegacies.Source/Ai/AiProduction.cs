using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Shared;
using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Factions.Legion.Quests;
using WarcraftLegacies.Source.Objectives.TurnBased;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0: split out of SimpleBot (no change) -- the production tick: training per building, requirements, the
  // shipyard rule, altars and the hero gold reserve, heroes picking up items.
  internal static class AiProduction
  {
    // 0.83.3: the last production pass per bot -- trainer buildings, units queued, why none (dump: BOTS "prod=")
    internal static readonly int[] Trainers = new int[24];
    internal static readonly int[] Queued = new int[24];
    internal static readonly string[] Why = new string[24];

    // 0.82.0: flat BotGoldBonus removed; bot CP income share is applied directly in AiIncome via AiDifficulty.GoldShareFor.

    internal static bool IsShipyardType(int typeId)
    {
      var all = FactionManager.GetAllFactions();
      if (_shipyardTypes == null || _shipyardFactionCount != all.Count)
      {
        if (_shipyardTypes == null)
        {
          _shipyardTypes = new HashSet<int>
          {
            FourCC("oZkc"), FourCC("uZf7"), FourCC("oZm7"), FourCC("oZxc"), FourCC("hZid"), FourCC("oZw8")
          };
        }
        _shipyardFactionCount = all.Count;
        for (var i = 0; i < all.Count; i++)
        {
          if (all[i].TryGetObjectByCategory(UnitCategory.Shipyard, out var ids) && ids != null)
          {
            for (var j = 0; j < ids.Count; j++)
            {
              _shipyardTypes.Add(ids[j]);
            }
          }
        }
      }
      return _shipyardTypes.Contains(typeId);
    }

    private static HashSet<int> _shipyardTypes;

    private static int _shipyardFactionCount;

    internal static void AddCategory(Faction f, UnitCategory cat, List<int> into)
    {
      if (f.TryGetObjectByCategory(cat, out var ids) && ids != null)
      {
        for (var i = 0; i < ids.Count; i++)
        {
          into.Add(ids[i]);
        }
      }
    }

    internal static bool ListHas(List<int> list, int v)
    {
      for (var i = 0; i < list.Count; i++)
      {
        if (list[i] == v)
        {
          return true;
        }
      }

      return false;
    }

    private static void TrainSome(unit building, List<int> pool)
    {
      for (var i = 0; i < SimpleBot.QueuePerBuilding; i++)
      {
        var type = pool[GetRandomInt(0, pool.Count - 1)];
        if (AiBuilder.CanBuy(GetOwningPlayer(building), type))
        {
          IssueImmediateOrderById(building, type);
        }
      }
    }

    // 0.38: all requirements of a unit/hero type met (AiData.Requires: researches or unit types)
    internal static bool RequirementsMet(player p, int typeId)
    {
      if (!AiData.Requires.ContainsKey(typeId))
      {
        return true;
      }

      var req = AiData.Requires[typeId];
      for (var i = 0; i < req.Length; i++)
      {
        if (GetPlayerTechCount(p, req[i], false) < 1)
        {
          return false;
        }
      }

      return true;
    }

    private static void TrainFromTable(unit building, int[] list, player p, bool noCasters, Dictionary<int, int> counts)
    {
      var pid = GetPlayerId(p);
      var avail = new List<int>();
      for (var i = 0; i < list.Length; i++)
      {
        if (noCasters && p.GetPlayerData().GetObjectLimit(list[i]) >= Faction.Unlimited && AiCaster.IsCaster(list[i]))
        {
          if (pid >= 0 && pid < 24)
          {
            AiCaster.Skipped[pid]++;
          }

          continue;
        }

        if (p.GetPlayerData().GetObjectLimit(list[i]) > 0 && RequirementsMet(p, list[i]))
        {
          avail.Add(list[i]);
        }
      }

      if (avail.Count == 0 && pid >= 0 && pid < 24 && Why[pid] == "")
      {
        Why[pid] = "nothing trainable at " + GetUnitName(building); // object limit 0 or requirements missing
      }

      var queued = 0;
      var tries = 0;
      while (queued < SimpleBot.QueuePerBuilding && avail.Count > 0 && tries < 6)
      {
        tries++;
        var start = GetRandomInt(0, avail.Count - 1);
        var best = -1;
        var bestN = 0;
        var bestLimited = false;
        var bestDemi = false;
        for (var k = 0; k < avail.Count; k++)
        {
          var idx = (start + k) % avail.Count;
          var type = avail[idx];
          var limit = p.GetPlayerData().GetObjectLimit(type);
          var n = counts.ContainsKey(type) ? counts[type] : 0;
          if (n >= limit)
          {
            continue;
          }
          // 0.83.0 (I11): 0-food limit-1 demi-heroes (Kazzak, Sapphiron, Xavius, Turalyon) take top priority
          var demi = limit == 1 && GetFoodUsed(type) == 0;
          var limited = limit < Faction.Unlimited;
          if (best < 0 || (demi && !bestDemi) || (demi == bestDemi && limited && !bestLimited)
              || (demi == bestDemi && limited == bestLimited && n < bestN))
          {
            best = idx;
            bestN = n;
            bestLimited = limited;
            bestDemi = demi;
          }
        }

        if (best < 0)
        {
          break;
        }
        var t = avail[best];
        var canBuy = AiBuilder.CanBuy(p, t);
        if (bestLimited && !canBuy && SimpleBot.Clock >= SimpleBot.NextSavingWindow[pid] && p.GetPlayerData().ControlPoints.Count > 0
            && GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) < GetUnitGoldCost(t)
            && GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) >= GetUnitWoodCost(t)
            && GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_CAP) - GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_USED) >= GetFoodUsed(t))
        {
          SimpleBot.SaveUntil[pid] = SimpleBot.Clock + 12f;
          SimpleBot.NextSavingWindow[pid] = SimpleBot.Clock + 60f;
        }
        if (!bestLimited && SimpleBot.Clock < SimpleBot.SaveUntil[pid])
        {
          return;
        }
        if (canBuy && IssueImmediateOrderById(building, t))
        {
          queued++;
          Queued[pid]++;
          AiStats.Planned(pid, building, t);
          counts[t] = bestN + 1;
        }
        else
        {
          avail.RemoveAt(best); // not possible right now (gold, food, limit) -> try another type
        }
      }
    }

    // 0.83.0 (I11): train 0-food limit-1 demi-heroes (Kazzak, Sapphiron, Xavius, Turalyon) at an idle altar even when food-capped
    private static void TrainDemiOnly(unit building, int[] list, player p, Dictionary<int, int> counts)
    {
      var pid = GetPlayerId(p);
      for (var i = 0; i < list.Length; i++)
      {
        var t = list[i];
        var limit = p.GetPlayerData().GetObjectLimit(t);
        if (limit != 1 || GetFoodUsed(t) > 0)
        {
          continue;
        }
        var n = counts.ContainsKey(t) ? counts[t] : 0;
        if (n >= 1 || !RequirementsMet(p, t))
        {
          continue;
        }
        if (AiBuilder.CanBuy(p, t) && IssueImmediateOrderById(building, t))
        {
          AiStats.Planned(pid, building, t);
          counts[t] = 1;
          return;
        }
      }
    }

    // 0.35.3: the bot's living altar nearest to (x, y), or null
    internal static unit FindAltar(player p, float x, float y)
    {
      var fac = p.GetPlayerData().Faction;
      if (fac == null)
      {
        return null;
      }

      var altarTypes = new List<int>();
      AddCategory(fac, UnitCategory.Altar, altarTypes);
      unit best = null;
      var bestD = 0f;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!altarTypes.Contains(GetUnitTypeId(u)) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
            || BlzIsUnitInvulnerable(u) && IsUnitHidden(u))
        {
          continue;
        }

        var dx = GetUnitX(u) - x;
        var dy = GetUnitY(u) - y;
        var d = dx * dx + dy * dy;
        if (best == null || d < bestD)
        {
          best = u;
          bestD = d;
        }
      }

      DestroyGroup(g);
      return best;
    }

    internal static void OnProductionTick()
    {
      SimpleBot.EnsureLegendHooks();
      if (SimpleBot.BotBreak || !SimpleBot.ProdOn)
      {
        return;
      }

      if (SimpleBot.Bots.Count == 0)
      {
        return;
      }

      if (SimpleBot._prodCursor >= SimpleBot.Bots.Count)
      {
        SimpleBot._prodCursor = 0;
      }

      SimpleBot.ProdOps = 0;
      var start = SimpleBot._prodCursor;
      SimpleBot._prodCursor++;
      for (var b = start; b == start; b++) // v12: exactly one bot per production tick
      {
        var p = SimpleBot.Bots[b];
        var pid0 = GetPlayerId(p);
        var ctrlProd = SimpleBot.ControlsProduction(p);
        var ctrlHeroes = SimpleBot.ControlsHeroes(p);
        var ctrlGlass = SimpleBot.ControlsHourglass(p);
        if (!ctrlProd && !ctrlHeroes && !ctrlGlass)
        {
          continue;
        }

        var perks = SimpleBot.HasPerks(p); // 0.35 / 0.89.5: false for fair autopilot -- no subsidy, no free techs/upgrades
        if (perks)
        {
          // 0.82.0: CP income share is applied in AiIncome (no flat per-service gold penalty).
          var techLvl = AiDifficulty.CombatLevel(SimpleBot._clock);
          for (var ui = 0; ui < AiConfig.CombatUpgrades.Count && techLvl > 0; ui++)
          {
            if (GetPlayerTechCount(p, AiConfig.CombatUpgrades[ui], true) < techLvl)
            {
              SetPlayerTechResearched(p, AiConfig.CombatUpgrades[ui], techLvl);
            }
          }
          // Shared food system (§2.1): bots use the exact same farm + CP food cap as humans (no FoodFloor override).
        }

        var faction = p.GetPlayerData().Faction;
        if (faction == null)
        {
          continue;
        }

        // v33: UNIT/ABILITY pool (casters + abilities, AiUpgrades.ByFaction + Extra): steps unlocked =
        // 2 + one per 2 min + one per CP captured (0.73.0; was 1 + one per 5 min + one per 2 CPs -- casters had
        // their spells at 20+ min). Steps = every upgrade at level 1 first, then level 2, then level 3, so casters
        // reach their higher tiers too.
        var caps = SimpleBot._cpCaptures.ContainsKey(pid0) ? SimpleBot._cpCaptures[pid0] : 0;
        var steps = AiTech.TechStepsFor(faction.Name);
        if (perks && steps.Ids.Count > 0)
        {
          var un = AiDifficulty.ResearchSteps(SimpleBot._clock);
          if (un > steps.Ids.Count)
          {
            un = steps.Ids.Count;
          }

          // 0.80.4: a step is granted only when its requirements are met (AiTech.RequirementsMet); a blocked step
          // does not use up one of the unlocked steps -- it is granted on a later pass, once its requirements are met.
          var granted = 0;
          for (var uk = 0; uk < steps.Ids.Count && granted < un; uk++)
          {
            var techId = steps.Ids[uk];
            var techLevel = steps.Levels[uk];
            if (GetPlayerTechCount(p, techId, true) < techLevel)
            {
              if (!AiTech.RequirementsMet(p, techId, techLevel))
              {
                continue;
              }

              SetPlayerTechResearched(p, techId, techLevel); // later steps raise the same id further
            }

            granted++;
          }
        }

        // v33: BUILDING/MISC pool -- one credit per 2 CPs captured (no timer); spent after the structure scan.
        var bCredits = perks ? caps / 2 - (SimpleBot._bSpent.ContainsKey(pid0) ? SimpleBot._bSpent[pid0] : 0) : 0;
        var hallTypes = new List<int>();
        AddCategory(faction, UnitCategory.TownHall, hallTypes);
        AddCategory(faction, UnitCategory.Keep, hallTypes);
        AddCategory(faction, UnitCategory.Castle, hallTypes);

        var barracks = new List<int>();
        AddCategory(faction, UnitCategory.Barracks, barracks);
        var siegeShops = new List<int>();
        AddCategory(faction, UnitCategory.SiegeWorkshop, siegeShops);
        var magicBuildings = new List<int>();
        AddCategory(faction, UnitCategory.Magic, magicBuildings);
        var flyBuildings = new List<int>();
        AddCategory(faction, UnitCategory.FlyingBuilding, flyBuildings);
        var altars = new List<int>();
        AddCategory(faction, UnitCategory.Altar, altars);

        var fighters = new List<int>();
        AddCategory(faction, UnitCategory.Fighter, fighters);
        AddCategory(faction, UnitCategory.Marksman, fighters);
        var siege = new List<int>();
        AddCategory(faction, UnitCategory.Siege, siege);
        AddCategory(faction, UnitCategory.Tank, siege);
        AddCategory(faction, UnitCategory.Destroyer, siege);
        var support = new List<int>();
        AddCategory(faction, UnitCategory.Support, support);
        var flyers = new List<int>();
        AddCategory(faction, UnitCategory.Flyer, flyers);

        var altarUnits = new List<unit>();
        var trainers = new List<unit>();
        var counts = new Dictionary<int, int>();
        AiStats.CountPending(p, counts);
        var armyFood = 0; // 0.46: for the unit budget (heroes not counted)
        var armyUnits = 0; // 0.46: for the caster cap
        var casterUnits = 0;
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          SimpleBot.ProdOps++;
          if (!IsUnitType(u, UNIT_TYPE_STRUCTURE))
          {
            if (!IsUnitType(u, UNIT_TYPE_HERO) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
            {
              var type = GetUnitTypeId(u);
              counts[type] = (counts.ContainsKey(type) ? counts[type] : 0) + 1;
              if (!IsUnitType(u, UNIT_TYPE_PEON) && !IsUnitType(u, UNIT_TYPE_SUMMONED))
              {
                armyFood = armyFood + GetUnitFoodUsed(u);
                armyUnits++;
                if (AiCaster.Learn(u))
                {
                  casterUnits++;
                }
              }
            }

            continue;
          }

          if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
          {
            continue;
          }
          var tid = GetUnitTypeId(u);
          if (perks || ctrlGlass)
          {
            AiTech.TryEventResearch(p, u, tid); // v32: event researches first (non-Hourglass gated on perks inside)
          }
          if (perks)
          {
            AiTech.TryQuestUpgrade(p, u, tid);  // v34: quest building upgrades (Stormwind's Construction Sites)
          }
          if (ctrlProd)
          {
            AiTech.TryGateUpgrade(p, u, tid);
          }
          // 0.38: collect first, train after the loop -- heroes before units (see below)
          // 0.83.0 (I11): independent `if` so altars / Arev buildings that ALSO train non-hero units (Kazzak at o02V,
          // Sapphiron at uaod, Storm-hag at nZj5, Ashtongue temples oZt0/oZt1) run regular production when idle.
          if (ListHas(altars, tid) || AiData.AltarHeroes.ContainsKey(tid) || GetUnitAbilityLevel(u, FourCC("Arev")) > 0)
          {
            altarUnits.Add(u);
          }
          if (!IsShipyardType(tid) && (AiData.Trains.ContainsKey(tid) || ListHas(barracks, tid) || ListHas(siegeShops, tid)
                   || ListHas(magicBuildings, tid) || ListHas(flyBuildings, tid)))
          {
            trainers.Add(u);
          }
        }

        DestroyGroup(g);

        // 0.38: heroes first. If a hero is available (requirements met) but the gold is short, the bot SAVES this
        // turn (no units). Before, units ate all gold every turn: Quel'thalas never had more than ~110 gold, so
        // Rommath / Lor'themar never came although "The Blood Elves" was done.
        AiAltars.FoodNeeded[pid0] = 0;
        AiAltars.AltarCount[pid0] = altarUnits.Count;
        var saving = false;
        for (var ai = 0; ai < altarUnits.Count; ai++)
        {
          if (AiAltars.TrainHeroes(altarUnits[ai], faction, p))
          {
            saving = true;
          }
        }

        SimpleBot.GetDiag(pid0).Saving = saving;
        // 0.83.3: why a bot with a full bank trains nothing (the Sunfury, 0.83.1 game: 13 500 gold, army 1) -- dump only
        Trainers[pid0] = trainers.Count;
        Queued[pid0] = 0;
        Why[pid0] = saving ? "saving for a hero" : AiAltars.FoodNeeded[pid0] > 0 ? "food for a hero"
          : trainers.Count == 0 ? "no trainer building" : "";
        // 0.46: unit budget per CP (AiBudget) -- bots only; heroes above are not affected
        var capped = perks && !AiBudget.Allows(p, pid0, faction, armyFood);
        if (capped && Why[pid0] == "")
        {
          Why[pid0] = "army budget reached";
        }
        if (!ctrlProd)
        {
          continue;
        }

        for (var ti = 0; ti < trainers.Count && !saving && AiAltars.FoodNeeded[pid0] == 0; ti++)
        {
          var tu = trainers[ti];
          var ttid = GetUnitTypeId(tu);
          var isAltarTrainer = AiData.AltarHeroes.ContainsKey(ttid) || GetUnitAbilityLevel(tu, FourCC("Arev")) > 0;
          if (isAltarTrainer && GetUnitCurrentOrder(tu) != 0)
          {
            continue; // hero training / reviving takes precedence at this altar
          }
          if (capped)
          {
            if (isAltarTrainer && AiData.Trains.ContainsKey(ttid))
            {
              // 0.83.0 (I11): allow 0-food limit-1 demi-heroes even while food-capped
              TrainDemiOnly(tu, AiData.Trains[ttid], p, counts);
            }
            continue;
          }
          if (perks && AiBuilder.NeedsUpgradeQueue(p, tu))
          {
            continue;
          }
          if (perks && ((hallTypes.Contains(ttid) || IsUnitType(tu, UNIT_TYPE_TOWNHALL))
              && AiBuilder.NeedsHallQueue(p, tu) || AiBuilder.NeedsWorkerQueue(p, ttid)))
          {
            continue;
          }
          if (AiData.Trains.ContainsKey(ttid))
          {
            // 0.38: the building's REAL train list; 0.46: no casters while they are 35 % or more of the units
            TrainFromTable(tu, AiData.Trains[ttid], p, perks && AiCaster.TooMany(casterUnits, armyUnits), counts);
          }
          else if (fighters.Count > 0 && ListHas(barracks, ttid))
          {
            TrainSome(tu, fighters); // fallback: buildings without a train list in the map data
          }
          else if (siege.Count > 0 && ListHas(siegeShops, ttid))
          {
            TrainSome(tu, siege);
          }
          else if (support.Count > 0 && ListHas(magicBuildings, ttid))
          {
            TrainSome(tu, support);
          }
          else if (flyers.Count > 0 && ListHas(flyBuildings, ttid))
          {
            TrainSome(tu, flyers);
          }
        }
        if (bCredits > 0)
        {
          AiTech.SpendBuildingCredit(p, pid0);
        }
      }

      if (SimpleBot.ProdOps > SimpleBot.MaxProdOps)
      {
        SimpleBot.MaxProdOps = SimpleBot.ProdOps;
      }
    }

    // v24: heroes auto-claim ground items within 1000 range. Called only for a bot's own heroes during that
    // bot's combat pass (a handful of units, once per ~6.5s) -> no timer, effectively free. One reused rect.
    internal static void HeroGrabItems(unit h)
    {
      if (UnitInventorySize(h) <= 0)
      {
        return;
      }

      if (SimpleBot._itemRect == null)
      {
        SimpleBot._itemRect = Rect(0f, 0f, 1f, 1f);
      }

      var x = GetUnitX(h);
      var y = GetUnitY(h);
      SetRect(SimpleBot._itemRect, x - 1000f, y - 1000f, x + 1000f, y + 1000f);
      SimpleBot._grabHero = h;
      EnumItemsInRect(SimpleBot._itemRect, null, GrabItemEnum);
    }

    private static void GrabItemEnum()
    {
      var it = GetEnumItem();
      if (it == null || SimpleBot._grabHero == null || GetWidgetLife(it) <= 0.405f || IsItemOwned(it))
      {
        return;
      }

      UnitAddItem(SimpleBot._grabHero, it); // fails harmlessly when the inventory is full or the item isn't carriable
    }
  }
}
