using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Shared;
using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Factions.Legion.Quests;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.Ai
{
  // 0.35.2: hero visits (AiConfig.HeroVisits) -- quests that need a hero (of some level) standing at a place, e.g.
  // Yogg-Saron (level 14) or the Fel Horde's "Ash and Smoke" (Shadowmoon Valley). Runs on the wave tick (15 s).
  // A bot sends its best hero when its faction has the quest incomplete, the hero has REALLY reached MinLevel and
  // RequireCpId (if any) is owned. The hero is kept out of army orders (AiState.MissionUnits) until the quest is no
  // longer incomplete, it dies, or 8 min pass (then 5 min pause before the next try).
  // 0.36: a visit can name a specific legend (Hero), wait for the quest's other objectives (LastObjective) and
  // require the hero to stand on the target's landmass already (SameLandmass). A hero already on a mission (another
  // visit, Ragnaros) is never picked. Shared quests (Faction "") send one hero at a time across all bots.
  internal static class AiHeroVisits
  {
    private const float GiveUp = 480f;
    private const float Pause = 300f;
    private const float AtTarget = 250f; // 0.37: within this the hero is "there": no new orders, no give-up

    private static readonly Dictionary<int, unit> _hero = new();   // key: v * 24 + pid (zero string allocations)
    private static readonly Dictionary<int, float> _since = new();
    private static readonly Dictionary<int, float> _pauseUntil = new();
    private static readonly unit[] _bestHeroCache = new unit[24];
    private static readonly float[] _bestHeroAt = new float[24];

    private static unit CachedBestHero(player p, int pid)
    {
      var h = _bestHeroCache[pid];
      if (h != null && SimpleBot.Clock - _bestHeroAt[pid] < 10f
          && GetUnitTypeId(h) != 0 && GetUnitState(h, UNIT_STATE_LIFE) > 0.405f && GetOwningPlayer(h) == p)
      {
        return h;
      }

      h = SimpleBot.BestHero(p);
      _bestHeroCache[pid] = h;
      _bestHeroAt[pid] = SimpleBot.Clock;
      return h;
    }

    // 0.85.7 (N49): release any active visit heroes owned by p when switching to -autopilot -noheroes
    internal static void ReleasePlayerHeroes(player p)
    {
      var pid = GetPlayerId(p);
      var list = AiConfig.HeroVisits;
      for (var v = 0; v < list.Count; v++)
      {
        var key = v * 24 + pid;
        if (_hero.ContainsKey(key) && _hero[key] != null)
        {
          Release(key, _hero[key]);
        }
      }
    }

    public static void RunForBot(int botIndex)
    {
      if (botIndex >= SimpleBot.Bots.Count) return;
      var list = AiConfig.HeroVisits;
      var p = SimpleBot.Bots[botIndex];
      if (!SimpleBot.ControlsHeroes(p))
      {
        ReleasePlayerHeroes(p);
        return;
      }
      var pid = GetPlayerId(p);
      var fac = p.GetPlayerData().Faction;
      var perks = fac != null && SimpleBot.HasPerks(p);
      for (var v = 0; v < list.Count; v++)
      {
        var hv = list[v];
        var key = v * 24 + pid;
        var match = hv.AtBookPedestal
          ? p.GetPlayerData().Team == TeamSetup.Legion
          : (hv.Faction == "" || fac.Name == hv.Faction);
        var q = perks && match
          ? QuestAutoComplete.FindQuest(fac, hv.Quest)
          : null;
        var open = q != null && q.Progress == QuestProgress.Incomplete;
        var hero = _hero.ContainsKey(key) ? _hero[key] : null;
        float hx = hv.X, hy = hv.Y;
        if (hv.AtBookPedestal && (open || hero != null))
        {
          AiRitual.Pedestal(ref hx, ref hy); // 0.50: WL puts the Book in Dalaran OR Gilneas -- where it really is
        }

        if (hero != null)
        {
          var alive = GetUnitTypeId(hero) != 0 && GetUnitState(hero, UNIT_STATE_LIFE) > 0.405f && GetOwningPlayer(hero) == p;
          var dx = GetUnitX(hero) - hx;
          var dy = GetUnitY(hero) - hy;
          var there = dx * dx + dy * dy <= AtTarget * AtTarget;
          // 0.37: never give up while standing at the target (Archimonde's 420 s channel outlasts GiveUp)
          var late = !there && SimpleBot.Clock - _since[key] > GiveUp;
          if (!open || !alive || late)
          {
            Release(key, hero);
            if (late || (open && !alive))
            {
              _pauseUntil[key] = SimpleBot.Clock + Pause; // 0.37: also after "hero lost" (Old Hatreds looped)
            }

            SimpleBot.LogPin(SimpleBot.FacName(p) + ": hero visit '" + hv.Quest + "' "
                             + (!open ? "done" : (!alive ? "hero lost" : "gave up after 8 min")));
            continue;
          }

          if (!there)
          {
            AiRoutes.MoveVia(hero, hx, hy); // 0.37: not when there -- an order breaks a channel (0.50.1: by route)
          }

          if (hv.WithArmy)
          {
            Escort(p, hx, hy); // 0.39.6
          }

          continue;
        }

        if (!open || (_pauseUntil.ContainsKey(key) && SimpleBot.Clock < _pauseUntil[key]))
        {
          continue;
        }

        if (hv.Faction == "" && AnyUnderWay(v))
        {
          continue; // 0.36: shared quest -- another bot's hero is already on the way
        }

        if (hv.RequireCpId != 0 && !OwnsNode(p, hv.RequireCpId, hv.AllyCp))
        {
          continue;
        }

        if (hv.RequireGate != "" && !SimpleBot.GateOpen(hv.RequireGate))
        {
          continue; // 0.39.6: e.g. the Tomb of Sargeras is still closed
        }

        if (hv.WithArmy && !ArmyNear(p, hx, hy))
        {
          continue; // 0.39.6: wait until the army is close
        }

        if (hv.LastObjective && OpenObjectives(q) > 1)
        {
          continue; // 0.36: other objectives (turn, capital, Frozen Throne ...) still open
        }

        var best = hv.Hero != "" ? LegendUnit(p, hv.Hero) : CachedBestHero(p, pid);
        if (best == null || GetHeroLevel(best) < hv.MinLevel || best == SimpleBot._ragHero
            || AiState.MissionUnits.Contains(best))
        {
          continue; // 0.36: never a hero that is already on a mission (another visit, Ragnaros)
        }

        if (hv.SameLandmass)
        {
          var lmT = Geography.Landmass(hx, hy);
          if (lmT < 0 || Geography.Landmass(GetUnitX(best), GetUnitY(best)) != lmT)
          {
            continue;
          }
        }

        _hero[key] = best;
        _since[key] = SimpleBot.Clock;
        AiState.MissionUnits.Add(best);

        AiRoutes.MoveVia(best, hx, hy); // 0.50.1: by route (ferries, portals)
        SimpleBot.LogPin(SimpleBot.FacName(p) + ": hero visit '" + hv.Quest + "' -- sends " + GetUnitName(best)
                         + " (lvl " + I2S(GetHeroLevel(best)) + ")");
      }
    }

    private const float EscortRange = 3500f;

    // 0.39.6: the bot's army anchor (biggest group) is within EscortRange of the target
    private static bool ArmyNear(player p, float x, float y)
    {
      var d = SimpleBot.GetDiag(GetPlayerId(p));
      var dx = d.AnchorX - x;
      var dy = d.AnchorY - y;
      return !d.AnchorIsBase && dx * dx + dy * dy <= EscortRange * EscortRange;
    }

    // 0.39.6: army units near the target attack-move there with the hero (not workers, buildings, mission heroes)
    private static void Escort(player p, float x, float y)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, EscortRange, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
            && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !IsUnitType(u, UNIT_TYPE_PEON)
            && !IsUnitHidden(u) && !IsUnitLoaded(u) && GetUnitMoveSpeed(u) > 1f
            && !AiFerries.InTransit(u) && !AiFerries.IsBoat(u) && !AiRitual.Owns(u) && !AiSpells.Channelling(u)
            && !AiState.MissionUnits.Contains(u) && GetUnitCurrentOrder(u) == 0)
        {
          IssuePointOrder(u, "attack", x, y);
        }
      }

      DestroyGroup(g);
    }

    private static void Release(int key, unit hero)
    {
      if (!AiRitual.Owns(hero)) // 0.49: the Book carrier stays on its mission (the ritual channel must not be broken)
      {
        AiState.MissionUnits.Remove(hero);
      }

      _hero.Remove(key);
    }

    // 0.36: a hero of ANY bot is on this visit (shared quests: one at a time). Checks all 24 slots, so a slot that
    // left the bot list (autopilot off) can't block the visit -- its stale entry is released here.
    private static bool AnyUnderWay(int v)
    {
      for (var i = 0; i < 24; i++)
      {
        var key = v * 24 + i;
        if (!_hero.ContainsKey(key))
        {
          continue;
        }

        if (SimpleBot.IsBot(Player(i)))
        {
          return true;
        }

        Release(key, _hero[key]);
      }

      return false;
    }

    // 0.36: objectives of the quest that are not complete yet
    private static int OpenObjectives(QuestData q)
    {
      var n = 0;
      var objs = q.Objectives;
      for (var i = 0; i < objs.Count; i++)
      {
        if (objs[i].Progress != QuestProgress.Complete)
        {
          n++;
        }
      }

      return n;
    }

    // 0.36: the bot's living, walking unit of the named legend (whatever form it is in), or null
    private static unit LegendUnit(player p, string name)
    {
      var all = LegendaryHeroManager.GetAll();
      for (var i = 0; i < all.Count; i++)
      {
        if (all[i].Name != name)
        {
          continue;
        }

        var u = all[i].Unit;
        if (u != null && GetUnitTypeId(u) != 0 && GetOwningPlayer(u) == p && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
            && GetUnitMoveSpeed(u) > 1f)
        {
          return u;
        }
      }

      return null;
    }

    // 0.36: RequireCpId may name a control point or a capital
    private static bool OwnsNode(player p, int id, bool allyOk)
    {
      var cp = SimpleBot.SafeCp(id);
      if (cp != null)
      {
        if (cp.Unit == null)
        {
          return false;
        }

        var o = GetOwningPlayer(cp.Unit);
        return o == p || (allyOk && GetPlayerId(o) < 24 && IsPlayerAlly(o, p)); // 0.39: ally allowed per visit
      }

      var caps = CapitalManager.GetAll();
      for (var i = 0; i < caps.Count; i++)
      {
        var cu = caps[i].Unit;
        if (caps[i].UnitType == id && cu != null && GetOwningPlayer(cu) == p && GetUnitState(cu, UNIT_STATE_LIFE) > 0.405f)
        {
          return true;
        }
      }

      return false;
    }
  }
}
