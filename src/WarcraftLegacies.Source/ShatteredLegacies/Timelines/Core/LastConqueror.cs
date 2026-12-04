using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.PreplacedWidgets;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.85.0: who beat a faction -- the LAST player (slots 0-23) to kill or take one of its HQ units, by unit type: a
  // preplaced building (Stormwind Keep, Thunder Bluff) or a hero that is created later (N'Zoth). The new fallbacks swear
  // their first oath to him (Core/Conquest.cs).
  // Consolidated onto ONE shared 24-player death trigger (replaces 7+ separate global death triggers).
  internal static class LastConqueror
  {
    private static readonly Dictionary<string, player> _by = new();
    private static readonly Dictionary<int, List<string>> _watched = new();
    private static trigger _deathTrig;

    internal static player Of(string factionName) => _by.TryGetValue(factionName, out var p) ? p : null;

    private static void EnsureDeathTrigger()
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
      if (!_watched.TryGetValue(GetUnitTypeId(dead), out var factions))
      {
        return;
      }

      var killer = GetKillingUnit();
      if (killer == null)
      {
        return;
      }

      var killerOwner = GetOwningPlayer(killer);
      var deadOwner = GetOwningPlayer(dead);
      if (GetPlayerId(killerOwner) >= 24 || killerOwner == deadOwner)
      {
        return;
      }

      var deadFaction = deadOwner.GetPlayerData().Faction?.Name;
      for (var i = 0; i < factions.Count; i++)
      {
        var fac = factions[i];
        if (deadFaction == fac)
        {
          _by[fac] = killerOwner;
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
          if (GetPlayerId(owner) < 24 && GetChangingUnitPrevOwner().GetPlayerData().Faction?.Name == factionName)
          {
            _by[factionName] = owner;
          }
        });
      }
    }
  }
}
