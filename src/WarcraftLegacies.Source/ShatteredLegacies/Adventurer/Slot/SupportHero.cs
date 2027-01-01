using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot
{
  // 0.89.0: Support hero mode when a bot plays Brann or a human leaves.
  // Follows Ironforge's strongest living hero (or nearest good hero if Ironforge fell/became Dark Iron),
  // casts Blunderbuss/Beacon/Watcher, retreats below 35% HP, and gets 1 shop item every 8 turns.
  internal static class SupportHero
  {
    private static bool _running;
    private static int _lastGearTurn;
    private static AiRepeat _escortTask;
    private static AiRepeat _combatTask;
    private static int[] _gearItems;

    internal static void Start()
    {
      if (_running || !AdventurerState.Active || AdventurerState.Owner == null)
      {
        return;
      }

      _running = true;
      _gearItems = new[] { FourCC("bspd"), FourCC("rwiz"), FourCC("ciri"), FourCC("brac"), FourCC("rde3"), FourCC("rag1") };
      AiApi.RegisterHeroOnlyFaction(BrannFaction.FactionName);
      RegisterEscortTarget();
      _escortTask = AiApi.Every("brann escort", 5f, RegisterEscortTarget);
      _combatTask = AiApi.Every("brann support", 2f, CombatTick);
      AiApi.LogPin("brann support hero active (P" + I2S(GetPlayerId(AdventurerState.Owner) + 1) + ")");
    }

    // Called from PlayerLeaves BEFORE AiAutopilot.TakeOverLeaver (B 2.7, P16).
    internal static bool TakeOver(player leaving)
    {
      if (!AdventurerState.Active || leaving == null || leaving != AdventurerState.Owner)
      {
        return false;
      }

      AdventurerState.IsHuman = false;
      ContractEngine.StopAndVoidAll();
      InsurgencyDirector.DropPlaces();
      JournalStop2.Stop();
      HuntDirector.Stop();
      BrannDungeons.Stop();
      BrannArena.Stop();
      ObelisksAndKey.Stop();
      Oath.Stop();
      TombAndSide.Stop();
      TitanVoltron.Stop();
      BossFrame.StopAll();
      BossImmolthar.Stop();
      Brann.BrannAirStrike.Stop();
      Loadout.Stop();
      Gadgets.Stop();
      var wasDead = AdventurerState.Reviving;
      Revival.CancelPending();
      if (wasDead && AdventurerState.Hero != null)
      {
        Revival.CompleteRevive(AdventurerState.Hero);
      }

      Cast.ClearAll();
      Workshops.ClearAll();
      TravelMasters.ClearAll();
      Routes.ClearAll();
      Dig.StopTask();
      OddJobs.CancelActive();
      ContractBoard.Stop();
      LeagueOffice.Stop();
      LeaguePanel.Stop();
      MapIcons.ClearAll();
      Brann.BrannTalents.ApplyBotPicks(AdventurerState.Hero);
      Start();
      AiApi.LogPin("brann human left -> switched to support hero");
      return true;
    }

    internal static void RegisterEscortTarget()
    {
      if (!AdventurerState.Active || AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      // P15: AiMissions.EscortTarget clears on death, so re-register every 5 s
      AiApi.RegisterEscort(AdventurerState.Owner, FindEscortTarget);
    }

    internal static unit FindEscortTarget(player brannOwner)
    {
      // Correction D: if sworn/undead, follow the strongest living hero on SwornTeam
      if (Diplomacy.IsSworn && AdventurerState.SwornTeam != null)
      {
        unit bestSworn = null;
        var bestLvl = -1;
        for (var i = 0; i < 24; i++)
        {
          if (i == AdventurerConfig.BrannSlot)
          {
            continue;
          }

          var p = Player(i);
          if (p.GetPlayerData().Team != AdventurerState.SwornTeam)
          {
            continue;
          }

          var h = BestHeroOf(p);
          if (h != null && GetHeroLevel(h) > bestLvl)
          {
            bestLvl = GetHeroLevel(h);
            bestSworn = h;
          }
        }

        if (bestSworn != null)
        {
          return bestSworn;
        }
      }

      // Otherwise Ironforge first if alive and not Dark Iron
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (Diplomacy.IsIronforgeAlive(p))
        {
          var h = BestHeroOf(p);
          if (h != null)
          {
            return h;
          }
        }
      }

      // Fallback: nearest good faction hero
      var hero = AdventurerState.Hero;
      var hx = hero != null ? GetUnitX(hero) : AdventurerConfig.IronforgeX;
      var hy = hero != null ? GetUnitY(hero) : AdventurerConfig.IronforgeY;
      unit best = null;
      var bestDist = 1e12f;
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!Diplomacy.MayHire(p))
        {
          continue;
        }

        var cand = BestHeroOf(p);
        if (cand == null)
        {
          continue;
        }

        var d = AdventurerUtil.DistSq(hx, hy, GetUnitX(cand), GetUnitY(cand));
        if (d < bestDist)
        {
          bestDist = d;
          best = cand;
        }
      }

      return best;
    }

    private static bool HasFreeSlot(unit hero)
    {
      for (var i = 0; i < UnitInventorySize(hero); i++)
      {
        if (UnitItemInSlot(hero, i) == null)
        {
          return true;
        }
      }

      return false;
    }

    private static unit BestHeroOf(player p)
    {
      if (p == null)
      {
        return null;
      }

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit best = null;
      var bestLvl = -1;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsUnitType(u, UNIT_TYPE_HERO) || !AdventurerUtil.IsAlive(u) || IsUnitHidden(u))
        {
          continue;
        }

        if (GetUnitMoveSpeed(u) <= 1f)
        {
          continue;
        }

        var lvl = GetHeroLevel(u);
        if (lvl > bestLvl)
        {
          bestLvl = lvl;
          best = u;
        }
      }

      DestroyGroup(g);
      return best;
    }

    private static void CombatTick()
    {
      if (!AdventurerState.Active || AdventurerState.IsHuman)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        return;
      }

      Brann.BrannTalents.SyncForLevel(hero, GetHeroLevel(hero));
      if (Brann.BrannTalents.UnspentPoints() > 0)
      {
        Brann.BrannTalents.ApplyBotPicks(hero);
      }

      // One Field shop item every 8 turns (B 2.7)
      var turn = GameTimeManager.Turn;
      if (turn >= 8 && turn - _lastGearTurn >= 8 && _gearItems != null && _gearItems.Length > 0)
      {
        var idx = (_lastGearTurn / 8) % _gearItems.Length;
        _lastGearTurn = turn;
        if (HasFreeSlot(hero)) // a full pack would only litter the ground
        {
          UnitAddItemById(hero, _gearItems[idx]);
        }
      }

      var maxHp = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
      if (maxHp > 0f && GetUnitState(hero, UNIT_STATE_LIFE) / maxHp < 0.35f)
      {
        var rx = AdventurerState.LastWorkshopX;
        var ry = AdventurerState.LastWorkshopY;
        var place = AdventurerState.LastWorkshopName;
        Workshops.FindHearth(ref rx, ref ry, ref place);
        IssuePointOrder(hero, "move", rx, ry);
        return;
      }

      // Scan nearby enemies within 700
      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var owner = AdventurerState.Owner;
      var enemies = 0;
      unit priorityTarget = null;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, hx, hy, 700f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || IsUnitHidden(u) || !IsUnitEnemy(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        enemies++;
        if (priorityTarget == null || IsUnitType(u, UNIT_TYPE_HERO))
        {
          priorityTarget = u;
        }
      }

      DestroyGroup(g);

      var castStrike = enemies >= 8 && priorityTarget != null
                       && GetUnitAbilityLevel(hero, AdventurerConfig.AirStrikeAbilId) > 0
                       && IssuePointOrder(hero, "clusterrockets", GetUnitX(priorityTarget), GetUnitY(priorityTarget));
      var castBear = !castStrike && enemies >= 6 && !AdventurerUtil.IsAlive(AdventurerState.WatcherUnit)
                     && IssuePointOrder(hero, "summongrizzly", hx + 120f, hy);
      var castFlash = !castStrike && !castBear && enemies >= 3 && priorityTarget != null
                      && GetUnitAbilityLevel(hero, AdventurerConfig.FlashPowderAbilId) > 0
                      && IssuePointOrder(hero, "silence", GetUnitX(priorityTarget), GetUnitY(priorityTarget));
      var castTrap = !castStrike && !castBear && !castFlash && priorityTarget != null
                     && GetUnitAbilityLevel(hero, AdventurerConfig.SteelTrapAbilId) > 0
                     && IssuePointOrder(hero, "web", GetUnitX(priorityTarget), GetUnitY(priorityTarget));
      if (!castStrike && !castBear && !castFlash && !castTrap && priorityTarget != null
          && GetUnitAbilityLevel(hero, AdventurerConfig.BlunderbussId) > 0)
      {
        IssuePointOrder(hero, "carrionswarm", GetUnitX(priorityTarget), GetUnitY(priorityTarget));
      }
      else if (enemies == 0 && !AdventurerUtil.IsAlive(AdventurerState.BeaconUnit))
      {
        IssuePointOrder(hero, "sentryward", hx, hy);
      }
    }
  }
}
