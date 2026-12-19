using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.PreplacedWidgets;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.85.0 / 0.88.0: who beat a faction -- the LAST hostile player (slots 0-23, never a teammate) to kill or take one
  // of its HQ units, town halls, or seat CPs. Fallbacks resolve their starting master through ResolveMaster so a
  // fallback always joins whoever broke it, never a holder on its own old team.
  // Consolidated onto ONE shared 24-player death trigger.
  internal static class LastConqueror
  {
    private static readonly Dictionary<string, player> _by = new();
    private static readonly Dictionary<int, player> _lastEnemyBreaker = new();
    private static readonly Dictionary<int, List<string>> _watched = new();
    private static trigger _deathTrig;

    internal static bool IsEnemy(player attacker, player victim)
    {
      if (attacker == null || victim == null || attacker == victim)
      {
        return false;
      }

      if (GetPlayerId(attacker) >= 24 || GetPlayerId(victim) >= 24)
      {
        return false;
      }

      var ta = attacker.GetPlayerData().Team;
      var tv = victim.GetPlayerData().Team;
      return ta == null || tv == null || ta != tv;
    }

    internal static player Of(string factionName) => _by.TryGetValue(factionName, out var p) ? p : null;

    internal static player LastBreakerOf(player victim) =>
      victim != null && _lastEnemyBreaker.TryGetValue(GetPlayerId(victim), out var p) ? p : null;

    internal static void RecordBreaker(player victim, player attacker)
    {
      if (!IsEnemy(attacker, victim))
      {
        return;
      }

      _lastEnemyBreaker[GetPlayerId(victim)] = attacker;
      var fac = victim.GetPlayerData().Faction?.Name;
      if (!string.IsNullOrEmpty(fac))
      {
        _by[fac] = attacker;
      }
    }

    // 0.88.0 (Item A): resolve the conquering master for a fallback. Master is whoever broke the faction, never a
    // player on the faction's own old team (and never the victim itself).
    internal static player ResolveMaster(player victim, string oldFactionName, Team oldTeam, int fallbackSeatCp = 0)
    {
      if (ValidMaster(Of(oldFactionName), victim, oldTeam))
      {
        return Of(oldFactionName);
      }

      if (ValidMaster(LastBreakerOf(victim), victim, oldTeam))
      {
        return LastBreakerOf(victim);
      }

      if (fallbackSeatCp != 0)
      {
        var cp = AiApi.SafeCp(fallbackSeatCp);
        var holder = cp != null && cp.Unit != null ? GetOwningPlayer(cp.Unit) : null;
        if (ValidMaster(holder, victim, oldTeam))
        {
          return holder;
        }
      }

      return null;
    }

    internal static bool ValidMaster(player candidate, player victim, Team oldTeam)
    {
      if (candidate == null || candidate == victim || GetPlayerId(candidate) >= 24)
      {
        return false;
      }

      var candTeam = candidate.GetPlayerData().Team;
      if (oldTeam != null && candTeam == oldTeam)
      {
        return false;
      }

      return true;
    }

    internal static void EnsureDeathTrigger()
    {
      if (_deathTrig != null)
      {
        return;
      }

      _deathTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_deathTrig, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(_deathTrig, OnDeath);
    }

    private static void OnDeath()
    {
      var dead = GetTriggerUnit();
      var killer = GetKillingUnit();
      if (killer == null)
      {
        return;
      }

      var killerOwner = GetOwningPlayer(killer);
      var deadOwner = GetOwningPlayer(dead);
      if (!IsEnemy(killerOwner, deadOwner))
      {
        return;
      }

      var deadType = GetUnitTypeId(dead);
      var deadFaction = deadOwner.GetPlayerData().Faction?.Name;

      // Track last enemy town-hall killer for every faction (covers early no-hall fallbacks like Orcs before Orgrimmar)
      if (IsUnitType(dead, UNIT_TYPE_TOWNHALL))
      {
        _lastEnemyBreaker[GetPlayerId(deadOwner)] = killerOwner;
        if (!string.IsNullOrEmpty(deadFaction))
        {
          _by[deadFaction] = killerOwner;
        }
      }

      if (!_watched.TryGetValue(deadType, out var factions))
      {
        return;
      }

      for (var i = 0; i < factions.Count; i++)
      {
        var fac = factions[i];
        if (deadFaction == fac)
        {
          _by[fac] = killerOwner;
          _lastEnemyBreaker[GetPlayerId(deadOwner)] = killerOwner;
        }
      }
    }

    internal static void Watch(int unitType, string factionName)
    {
      EnsureDeathTrigger();
      if (!_watched.TryGetValue(unitType, out var list))
      {
        list = new List<string>();
        _watched[unitType] = list;
      }

      if (!list.Contains(factionName))
      {
        list.Add(factionName);
      }

      if (!AllPreplacedWidgets.Units.TryGetAll(unitType, out var hqs))
      {
        return;
      }

      for (var i = 0; i < hqs.Count; i++)
      {
        var hq = hqs[i];
        var capture = CreateTrigger();
        TriggerRegisterUnitEvent(capture, hq, EVENT_UNIT_CHANGE_OWNER);
        TriggerAddAction(capture, () =>
        {
          var owner = GetOwningPlayer(hq);
          var prev = GetChangingUnitPrevOwner();
          if (IsEnemy(owner, prev) && prev.GetPlayerData().Faction?.Name == factionName)
          {
            _by[factionName] = owner;
            _lastEnemyBreaker[GetPlayerId(prev)] = owner;
          }
        });
      }
    }
  }
}
