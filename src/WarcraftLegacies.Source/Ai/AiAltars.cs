using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;

namespace WarcraftLegacies.Source.Ai
{
  internal static class AiAltars
  {
    private sealed class AltarJob
    {
      internal unit Altar;
      internal int Type;
      internal float Issued;
      internal bool Started;
    }

    private static readonly List<AltarJob>[] HeroJobs = new List<AltarJob>[24];
    private static readonly int[] ReviveCursor = new int[24];
    internal static readonly int[] HeroAccepted = new int[24];
    internal static readonly int[] HeroStarted = new int[24];
    internal static readonly int[] HeroFinished = new int[24];
    internal static readonly int[] HeroCancelled = new int[24];
    internal static readonly int[] HeroExpired = new int[24];
    internal static readonly int[] HeroRefused = new int[24];
    internal static readonly int[] AltarCount = new int[24];
    internal static readonly int[] FoodNeeded = new int[24];

    // only for TRAINING a hero that costs food: a revive needs none (the dead hero's food stays counted), and the
    // heroes of this map cost none (0.83.3: a bot over its food cap -- the Defias at 60/12 -- read "waiting for food"
    // for its 0-food heroes)
    private static void ReserveMissingFood(player p, int type)
    {
      var needed = GetFoodUsed(type);
      if (needed <= 0)
      {
        return;
      }

      var free = GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_CAP) - GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_USED);
      if (free >= needed)
      {
        return;
      }
      var pid = GetPlayerId(p);
      if (needed > FoodNeeded[pid])
      {
        FoodNeeded[pid] = needed;
      }
      AltarReason[pid] = "waiting for food: " + GetObjectName(type);
    }

    private static readonly int[] UnstartedType = new int[24];
    internal static readonly string[] AltarReason = new string[24];

    internal static void HeroEvent(player p, int type, bool started, bool finished)
    {
      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24 || HeroJobs[pid] == null)
      {
        return;
      }
      var jobs = HeroJobs[pid];
      for (var i = 0; i < jobs.Count; i++)
      {
        if (jobs[i].Type != type)
        {
          continue;
        }
        if (started)
        {
          jobs[i].Started = true;
          HeroStarted[pid]++;
        }
        else
        {
          if (finished)
          {
            HeroFinished[pid]++;
          }
          else
          {
            HeroCancelled[pid]++;
          }
          AltarReason[pid] = (finished ? "finished " : "cancelled ") + GetObjectName(type);
          SimpleBot.Log("altar: " + SimpleBot.FacName(p) + " " + AltarReason[pid]);
          jobs.RemoveAt(i);
          AiBuilder.Request(p);
        }
        return;
      }
    }

    private static bool AltarReserved(player p, unit altar, int type)
    {
      var pid = GetPlayerId(p);
      var jobs = HeroJobs[pid];
      if (jobs == null)
      {
        return false;
      }
      var reserved = false;
      for (var i = jobs.Count - 1; i >= 0; i--)
      {
        var job = jobs[i];
        // Builder and production can visit the same altar before WC3 exposes a current order.
        // Native start owns the slot through finish/cancel, including high-level (180s) revivals.
        var age = SimpleBot.Clock - job.Issued;
        if (GetUnitTypeId(job.Altar) == 0 || GetOwningPlayer(job.Altar) != p
            || GetUnitState(job.Altar, UNIT_STATE_LIFE) <= 0.405f
            || age > 210f || (!job.Started && age > 8f && GetUnitCurrentOrder(job.Altar) == 0))
        {
          if (!job.Started)
          {
            UnstartedType[pid] = job.Type;
          }
          HeroExpired[pid]++;
          jobs.RemoveAt(i);
        }
        else if (job.Altar == altar || job.Type == type)
        {
          reserved = true;
        }
      }
      return reserved;
    }

    // 0.83.3: drop the jobs of dead / lost altars and expired ones. Only TrainHeroes (a LIVING altar) pruned them, so a
    // bot whose altar fell kept "reviving" for the rest of the game (Defias 2732 s, Centaur 2506 s in the 0.83.1 dump).
    // AiHeroRevive calls it every 5 s.
    internal static void Prune(player p)
    {
      var pid = GetPlayerId(p);
      if (pid >= 0 && pid < 24 && HeroJobs[pid] != null && HeroJobs[pid].Count > 0)
      {
        AltarReserved(p, null, 0);
      }
    }

    // 0.83.1: an altar is reviving (or about to start reviving) this hero type -- AiHeroRevive waits for it
    internal static bool ReviveInProgress(player p, int type)
    {
      var pid = GetPlayerId(p);
      var jobs = pid >= 0 && pid < 24 ? HeroJobs[pid] : null;
      if (jobs == null)
      {
        return false;
      }

      for (var i = 0; i < jobs.Count; i++)
      {
        var job = jobs[i];
        if (job.Type == type && GetUnitTypeId(job.Altar) != 0 && GetUnitState(job.Altar, UNIT_STATE_LIFE) > 0.405f
            && SimpleBot.Clock - job.Issued <= 210f && (job.Started || SimpleBot.Clock - job.Issued <= 8f))
        {
          return true;
        }
      }

      return false;
    }

    // Per-tick hero scan cache (eliminates 2x full GroupEnumUnitsOfPlayer per altar -> max 1 scan per tick)
    // and per-(altar, heroType) 30s refusal backoff (eliminates thousands of repeated refused FreeOrders).
    private static int _scanPid = -1;
    private static float _scanAt = -1f;
    private static readonly HashSet<int> _scanOwned = new();
    private static readonly List<unit> _scanDeadNonLegends = new();
    private static readonly Dictionary<unit, Dictionary<int, float>> _refuseUntil = new();

    private static void EnsureHeroScan(player p)
    {
      var pid = GetPlayerId(p);
      if (_scanPid == pid && _scanAt == SimpleBot.Clock)
      {
        return;
      }

      _scanPid = pid;
      _scanAt = SimpleBot.Clock;
      _scanOwned.Clear();
      _scanDeadNonLegends.Clear();
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        SimpleBot.ProdOps++;
        var t = GetUnitTypeId(u);
        if (t != 0 && IsUnitType(u, UNIT_TYPE_HERO))
        {
          _scanOwned.Add(t);
          if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f && !IsLegend(u))
          {
            _scanDeadNonLegends.Add(u);
          }
        }
      }

      DestroyGroup(g);
    }

    private static bool IsRefused(unit altar, int type)
    {
      return _refuseUntil.TryGetValue(altar, out var map) && map.TryGetValue(type, out var until) && SimpleBot.Clock < until;
    }

    private static void NoteRefused(unit altar, int type)
    {
      if (!_refuseUntil.TryGetValue(altar, out var map))
      {
        map = new Dictionary<int, float>();
        _refuseUntil[altar] = map;
      }

      map[type] = SimpleBot.Clock + 30f;
    }

    private static bool OrderHero(player p, unit altar, int type, unit hero)
    {
      if (IsRefused(altar, type))
      {
        return false;
      }

      var pid = GetPlayerId(p);
      if (HeroJobs[pid] == null)
      {
        HeroJobs[pid] = new List<AltarJob>();
      }
      var job = new AltarJob { Altar = altar, Type = type, Issued = SimpleBot.Clock };
      HeroJobs[pid].Add(job); // register before the native, which may emit START synchronously
      var order = hero == null ? type : 852039;
      var accepted = SimpleBot.HasPerks(p) ? AiTech.FreeOrder(p, altar, order, hero)
        : hero == null ? IssueImmediateOrderById(altar, order) : IssueTargetOrderById(altar, order, hero);
      if (!accepted)
      {
        HeroJobs[pid].Remove(job);
        HeroRefused[pid]++;
        NoteRefused(altar, type);
        AltarReason[pid] = "WC3 refused " + GetObjectName(type);
        return false;
      }
      HeroAccepted[pid]++;
      AltarReason[pid] = (hero == null ? "training " : "reviving ") + GetObjectName(type);
      SimpleBot.Log("altar: " + SimpleBot.FacName(p) + " " + AltarReason[pid]);
      return true;
    }

    internal static bool TrainHeroes(unit altar, Faction faction, player p)
    {
      if (!SimpleBot.ControlsHeroes(p))
      {
        return false; // 0.85.7 (N49): -autopilot -noheroes keeps hero training & reviving manual
      }
      // 0.74.0: no "altar busy" test any more -- an altar that also trains units or researches (the Ashtongue's
      // Temple of the Deathsworn / Karabor, capitals with a revive ability) was never idle, so its heroes were never
      // revived. WC3 queues the order behind what the altar is doing; one hero job per altar at a time (AltarReserved).
      if (GetUnitState(altar, UNIT_STATE_LIFE) <= 0.405f || AltarReserved(p, altar, 0))
      {
        return false;
      }
      var pid = GetPlayerId(p);
      // 0.74.0: dead heroes first, always. The old turn-taking (a recruit after each revive) let a hero the bot was
      // SAVING for block the revive for good: the candidate loop below returns before the revive at its end
      // (autopilot with one altar: the hero never came back).
      EnsureHeroScan(p);
      if (TryReviveAtAltar(p, altar))
      {
        return false;
      }
      var owned = _scanOwned; // 0.81.0 (cached per tick)
      var cand = new List<int>();
      if (AiConfig.Heroes.ContainsKey(faction.Name))
      {
        var ids = AiConfig.Heroes[faction.Name];
        for (var i = 0; i < ids.Count; i++)
        {
          cand.Add(ids[i]);
        }
      }

      var atid = GetUnitTypeId(altar);
      if (AiData.AltarHeroes.ContainsKey(atid))
      {
        var more = AiData.AltarHeroes[atid];
        for (var i = 0; i < more.Length; i++)
        {
          if (!AiProduction.ListHas(cand, more[i]))
          {
            cand.Add(more[i]);
          }
        }
      }

      // A repeatedly accepted order which never starts must leave room for another available hero.
      if (cand.Remove(UnstartedType[pid]))
      {
        cand.Add(UnstartedType[pid]);
      }
      for (var i = 0; i < cand.Count; i++)
      {
        var hid = cand[i];
        if (SimpleBot.PermaDead.Contains(hid))
        {
          continue; // v28: died permanently (e.g. Cenarius) -- WL would adopt a re-trained copy, so never train it
        }

        if (p.GetPlayerData().GetObjectLimit(hid) <= 0 || AltarReserved(p, null, hid) || HaveHero(p, hid, owned) || !AiProduction.RequirementsMet(p, hid))
        {
          continue; // already alive, or still locked (quest not done)
        }

        var perks = SimpleBot.HasPerks(p);
        if (OrderHero(p, altar, hid, null))
        {
          return false;
        }

        if (AiData.AltarHeroes.ContainsKey(atid))
        {
          var menu = AiData.AltarHeroes[atid];
          for (var k = 0; k < menu.Length; k++)
          {
            if (menu[k] == hid)
            {
              ReserveMissingFood(p, hid);
              break;
            }
          }
        }
        if (!perks && GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) < GetUnitGoldCost(hid))
        {
          return true; // available but too expensive right now -> save
        }

      }

      return false;
    }

    internal static void Dump(List<string> lines, player p, Faction faction)
    {
      var pid = GetPlayerId(p);
      var jobs = HeroJobs[pid];
      if (jobs != null)
      {
        foreach (var job in jobs)
        {
          lines.Add("  altar job " + GetObjectName(job.Type) + " age=" + I2S(R2I(SimpleBot.Clock - job.Issued))
            + "s started=" + (job.Started ? "yes" : "no") + " building=" + GetUnitName(job.Altar));
        }
      }
      if (!AiConfig.Heroes.ContainsKey(faction.Name))
      {
        return;
      }
      var owned = OwnedHeroTypes(p); // 0.81.0
      foreach (var type in AiConfig.Heroes[faction.Name])
      {
        if (HaveHero(p, type, owned) || SimpleBot.PermaDead.Contains(type))
        {
          continue;
        }
        var why = p.GetPlayerData().GetObjectLimit(type) <= 0 ? "disabled"
          : !AiProduction.RequirementsMet(p, type) ? "missing prerequisite"
          : AltarCount[pid] == 0 ? "no altar" : "unlocked";
        lines.Add("  missing hero " + GetObjectName(type) + " " + why);
      }
    }

    // 0.81.0: hero types the player owns as UNITS, alive or dead (waiting for a revive) -- the fork's heroes (Twilight,
    // Kezan, the Forsaken's apothecaries, Dragonmaw, Zandalari, Ebon Blade ...) are no legends: the legend check alone
    // missed them, so the bot ordered a living or dead hero again and again ("WC3 refused", hundreds of times) and never
    // revived a dead one.
    private static HashSet<int> OwnedHeroTypes(player p)
    {
      var set = new HashSet<int>();
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_HERO) && GetUnitTypeId(u) != 0)
        {
          set.Add(GetUnitTypeId(u));
        }
      }

      DestroyGroup(g);
      return set;
    }

    // a phase of the same hero counts (AiConfig.HeroFamilies: Sylvanas' three forms)
    internal static bool OwnsFamily(HashSet<int> owned, int heroType)
    {
      if (owned.Contains(heroType))
      {
        return true;
      }

      for (var f = 0; f < AiConfig.HeroFamilies.Count; f++)
      {
        var fam = AiConfig.HeroFamilies[f];
        var member = false;
        for (var i = 0; i < fam.Length; i++)
        {
          member = member || fam[i] == heroType;
        }

        for (var i = 0; member && i < fam.Length; i++)
        {
          if (owned.Contains(fam[i]))
          {
            return true;
          }
        }
      }

      return false;
    }

    private static bool HaveHero(player p, int heroType, HashSet<int> owned)
    {
      return OwnsFamily(owned, heroType) || HaveHero(p, heroType);
    }

    private static bool HaveHero(player p, int heroType)
    {
      // 0.37: a later form of the same legend counts too (AiConfig.HeroForms: Arthas UEAR -> N023 after "The
      // Ascension"), otherwise the bot would train the first form again
      var later = AiConfig.HeroForms.ContainsKey(heroType) ? AiConfig.HeroForms[heroType] : 0;
      var all = LegendaryHeroManager.GetAll();
      for (var i = 0; i < all.Count; i++)
      {
        var hu = all[i].Unit;
        if (hu == null || GetOwningPlayer(hu) != p || GetUnitTypeId(hu) == 0)
        {
          continue;
        }
        var actual = GetUnitTypeId(hu);
        var registered = all[i].UnitType;
        if (actual == heroType || registered == heroType || (later != 0 && (actual == later || registered == later)))
        {
          return true;
        }
      }

      return false;
    }

    private static bool TryReviveAtAltar(player p, unit altar)
    {
      var heroes = LegendaryHeroManager.GetAll();
      var pid = GetPlayerId(p);
      for (var offset = 0; offset < heroes.Count; offset++)
      {
        var i = (ReviveCursor[pid] + offset) % heroes.Count;
        var hero = heroes[i].Unit;
        var hut = hero != null ? GetUnitTypeId(hero) : 0;
        if (hero == null || hut == 0 || GetOwningPlayer(hero) != p
            || GetUnitState(hero, UNIT_STATE_LIFE) > 0.405f || IsUnitType(hero, UNIT_TYPE_SUMMONED)
            || GetUnitAbilityLevel(hero, SimpleBot.PermaDiesMarker) > 0
            || SimpleBot.PermaDead.Contains(heroes[i].UnitType) || SimpleBot.PermaDead.Contains(hut)
            || AltarReserved(p, null, hut))
        {
          continue;
        }
        if (OrderHero(p, altar, hut, hero))
        {
          ReviveCursor[pid] = i + 1;
          return true;
        }
      }

      // 0.81.0: dead heroes that are no legends (the fork's factions): revived from per-tick cached scan
      unit dead = null;
      for (var i = 0; i < _scanDeadNonLegends.Count; i++)
      {
        var u = _scanDeadNonLegends[i];
        var ut = GetUnitTypeId(u);
        if (ut != 0 && GetOwningPlayer(u) == p && GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
            && !IsUnitType(u, UNIT_TYPE_SUMMONED)
            && GetUnitAbilityLevel(u, SimpleBot.PermaDiesMarker) == 0 && !SimpleBot.PermaDead.Contains(ut)
            && !AltarReserved(p, null, ut))
        {
          dead = u;
          break;
        }
      }

      if (dead != null)
      {
        if (OrderHero(p, altar, GetUnitTypeId(dead), dead))
        {
          return true;
        }
      }

      return false;
    }

    private static bool IsLegend(unit u)
    {
      var all = LegendaryHeroManager.GetAll();
      for (var i = 0; i < all.Count; i++)
      {
        if (all[i].Unit == u)
        {
          return true;
        }
      }

      return false;
    }
  }
}
