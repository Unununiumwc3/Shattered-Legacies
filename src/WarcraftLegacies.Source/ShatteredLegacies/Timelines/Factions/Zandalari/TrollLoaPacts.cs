using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.88.0: Troll Loa Pacts ("Under one banner"), tuned to ~5%-10% bonuses.
  // Researched at the Great Hall / Stronghold / Fortress (oZx0..oZx2). Darkspear starts with Pact of Gonk unlocked
  // and active. Conquering each tribe (or Zandalar) unlocks its Loa Pact(s). Normally 1 pact is active at once;
  // completing "Council of the Loa" raises the cap to 2 simultaneous pacts.
  internal static class TrollLoaPacts
  {
    private const int PactGonk = 0;
    private const int PactBear = 1;
    private const int PactEagle = 2;
    private const int PactLynx = 3;
    private const int PactDrakkari = 4;
    private const int PactSandfury = 5;
    private const int PactHakkar = 6;
    private const int PactBwonsamdi = 7;

    private static readonly int[] ResIds =
    {
      Objects0880.LoaResGonk,
      Objects0880.LoaResBear,
      Objects0880.LoaResEagle,
      Objects0880.LoaResLynx,
      Objects0880.LoaResDrakkari,
      Objects0880.LoaResSandfury,
      Objects0880.LoaResHakkar,
      Objects0880.LoaResBwonsamdi,
    };

    private static readonly int[] AbilIds =
    {
      Objects0880.LoaAbilGonk,
      Objects0880.LoaAbilBear,
      Objects0880.LoaAbilEagle,
      Objects0880.LoaAbilLynx,
      Objects0880.LoaAbilDrakkari,
      Objects0880.LoaAbilSandfury,
      Objects0880.LoaAbilHakkar,
      0, // Bwonsamdi is death-triggered
    };

    private static readonly string[] Names =
    {
      "Pact of Gonk (+8% speed, +5% attack speed)",
      "Pact of the Bear (+2 HP/s regen)",
      "Pact of the Eagle (+10% attack speed)",
      "Pact of the Lynx (10% for 1.5x crit)",
      "Pact of the Drakkari (-10% frost slow)",
      "Pact of the Sandfury (+2 armor)",
      "Pact of Hakkar (8% melee lifesteal)",
      "Pact of Bwonsamdi (30% spirit on death)",
    };

    private static bool _initialized;
    private static player _owner;
    private static int _maxActive = 1;
    private static readonly bool[] _unlocked = new bool[8];
    private static readonly List<int> _active = new();

    internal static void SetupForPlayer(player p)
    {
      if (_initialized || p == null)
      {
        return;
      }

      _initialized = true;
      _owner = p;
      _maxActive = 1;
      _active.Clear();
      for (var i = 0; i < ResIds.Length; i++)
      {
        _unlocked[i] = i == PactGonk;
        SetPlayerTechMaxAllowed(p, ResIds[i], i == PactGonk ? 10 : 0);
      }

      // Darkspear start with Pact of Gonk active
      _active.Add(PactGonk);

      var resTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(resTrig, p, EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      TriggerAddAction(resTrig, OnResearchFinished);

      var trainTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(trainTrig, p, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerAddAction(trainTrig, () =>
      {
        var u = GetTrainedUnit();
        if (u != null && GetOwningPlayer(u) == _owner)
        {
          ApplyToUnit(u);
        }
      });

      var deathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(deathTrig, p, EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(deathTrig, OnUnitDeath);

      AiApi.Every("troll loa pacts", 5f, SyncAll);
    }

    internal static void UnlockAmani(player p)
    {
      UnlockPact(p, PactBear);
      UnlockPact(p, PactEagle);
      UnlockPact(p, PactLynx);
    }

    internal static void UnlockDrakkari(player p) => UnlockPact(p, PactDrakkari);
    internal static void UnlockSandfury(player p) => UnlockPact(p, PactSandfury);
    internal static void UnlockGurubashi(player p) => UnlockPact(p, PactHakkar);
    internal static void UnlockZandalari(player p) => UnlockPact(p, PactBwonsamdi);

    internal static void EnableCouncilOfTheLoa(player p)
    {
      _maxActive = 2;
      if (p != null)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 18f,
          "|cffffcc00Council of the Loa:|r You may now invoke two Loa Pacts simultaneously at your Great Hall!");
        if (AiApi.IsBot(p) && AiApi.ControlsHourglass(p) && _active.Count < 2)
        {
          BotPickSecondPact();
        }
      }
    }

    private static void UnlockPact(player p, int idx)
    {
      if (idx < 0 || idx >= ResIds.Length || _unlocked[idx])
      {
        return;
      }

      _unlocked[idx] = true;
      if (p != null)
      {
        SetPlayerTechMaxAllowed(p, ResIds[idx], 10);
      }

      // Bot Trolls automatically adopt a second pact once Council of the Loa is active
      if (_owner != null && AiApi.IsBot(_owner) && AiApi.ControlsHourglass(_owner) && _active.Count < _maxActive)
      {
        Activate(idx, announce: false);
      }
    }

    private static void OnResearchFinished()
    {
      if (GetOwningPlayer(GetTriggerUnit()) != _owner)
      {
        return;
      }

      var rid = GetResearched();
      for (var i = 0; i < ResIds.Length; i++)
      {
        if (ResIds[i] == rid)
        {
          Activate(i, announce: true);
          return;
        }
      }
    }

    private static void Activate(int idx, bool announce)
    {
      if (_active.Contains(idx))
      {
        return;
      }

      _active.Add(idx);
      while (_active.Count > _maxActive)
      {
        _active.RemoveAt(0);
      }

      SyncAll();
      if (announce && _owner != null)
      {
        var summary = "";
        for (var i = 0; i < _active.Count; i++)
        {
          summary += (i > 0 ? " + " : "") + Names[_active[i]];
        }

        DisplayTimedTextToPlayer(_owner, 0, 0, 12f, "|cff44ffccActive Loa Pact:|r " + summary);
      }
    }

    private static void BotPickSecondPact()
    {
      int[] pref = { PactEagle, PactSandfury, PactBwonsamdi, PactBear, PactDrakkari, PactHakkar, PactLynx };
      for (var i = 0; i < pref.Length && _active.Count < _maxActive; i++)
      {
        if (_unlocked[pref[i]] && !_active.Contains(pref[i]))
        {
          Activate(pref[i], announce: false);
        }
      }
    }

    private static void SyncAll()
    {
      if (_owner == null || _owner.GetPlayerData().Faction is not ZandalariFaction)
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, _owner, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          ApplyToUnit(u);
        }
      }

      DestroyGroup(g);
    }

    private static void ApplyToUnit(unit u)
    {
      if (IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_PEON) || IsUnitType(u, UNIT_TYPE_SUMMONED))
      {
        return;
      }

      for (var i = 0; i < AbilIds.Length; i++)
      {
        var abil = AbilIds[i];
        if (abil == 0)
        {
          continue;
        }

        var want = _active.Contains(i);
        var has = GetUnitAbilityLevel(u, abil) > 0;
        if (want && !has)
        {
          UnitAddAbility(u, abil);
        }
        else if (!want && has)
        {
          UnitRemoveAbility(u, abil);
        }
      }
    }

    private static void OnUnitDeath()
    {
      if (_owner == null || !_active.Contains(PactBwonsamdi))
      {
        return;
      }

      var dead = GetTriggerUnit();
      if (dead == null || GetOwningPlayer(dead) != _owner)
      {
        return;
      }

      if (IsUnitType(dead, UNIT_TYPE_HERO) || IsUnitType(dead, UNIT_TYPE_STRUCTURE)
          || IsUnitType(dead, UNIT_TYPE_SUMMONED) || IsUnitType(dead, UNIT_TYPE_PEON)
          || GetUnitTypeId(dead) == Objects0880.BwonsamdiSpirit)
      {
        return;
      }

      if (GetRandomInt(1, 100) <= 30)
      {
        var spirit = CreateUnit(_owner, Objects0880.BwonsamdiSpirit, GetUnitX(dead), GetUnitY(dead), GetUnitFacing(dead));
        SetUnitVertexColor(spirit, 110, 230, 255, 145);
        UnitApplyTimedLife(spirit, FourCC("BTLF"), 8f);
      }
    }
  }
}
