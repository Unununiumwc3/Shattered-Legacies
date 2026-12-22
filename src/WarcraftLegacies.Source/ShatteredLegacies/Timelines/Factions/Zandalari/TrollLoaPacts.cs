using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.88.0 / 0.88.1: Troll Loa Pacts ("Under one banner"), tuned to ~5%-10% bonuses.
  // Switched via the "Loa Pacts" Spellbook (AZpx) on the Troll player's Hourglass of Fate with a 5-minute shared
  // cooldown and live dynamic tooltips (Active / Ready / Locked / Cooldown wait time). Active pacts also appear as
  // Powers on the GUI "Powers" button and apply ring-free unit status buffs + row-2 (1,1)/(2,1) passive icons.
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

    private const float SwitchCooldown = 300f; // 5 minutes

    private static readonly int[] CastIds =
    {
      Objects0881.LoaCastGonk,
      Objects0881.LoaCastBear,
      Objects0881.LoaCastEagle,
      Objects0881.LoaCastLynx,
      Objects0881.LoaCastDrakkari,
      Objects0881.LoaCastSandfury,
      Objects0881.LoaCastHakkar,
      Objects0881.LoaCastBwonsamdi,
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
      Objects0881.LoaAbilBwonsamdi,
    };

    // Secondary companion ability for Eagle (AIsx +10% AS + ring-free Aakb status buff & row-2 icon)
    private static readonly int[] ExtraAbilIds =
    {
      0,
      0,
      Objects0881.LoaAbilEagleVisual,
      0,
      0,
      0,
      0,
      0,
    };

    private static readonly string[] ShortNames =
    {
      "Pact of Gonk",
      "Pact of the Bear",
      "Pact of the Eagle",
      "Pact of the Lynx",
      "Pact of the Drakkari",
      "Pact of the Sandfury",
      "Pact of Hakkar",
      "Pact of Bwonsamdi",
    };

    private static readonly string[] IconNames =
    {
      "Raider",
      "BearForm",
      "WindSerpent",
      "Prowl",
      "Frost",
      "SteelArmor",
      "VampiricAura",
      "SpiritWalker",
    };

    private static readonly string[] Descs =
    {
      "Grants all troll units +8% movement speed and +5% attack speed.",
      "Grants all troll units +2 hit points per second regeneration.",
      "Grants all troll units +10% attack speed.",
      "Grants all troll units a 10% chance for 1.5x critical strikes.",
      "Grants all troll units frost attacks that slow enemy movement and attack speed by 10% for 3 seconds.",
      "Grants all troll units +2 bonus armor.",
      "Grants all troll melee units 8% lifesteal.",
      "Slain non-hero troll units have a 30% chance to rise as a Bwonsamdi Spirit for 8 seconds.",
    };

    private static readonly string[] UnlockReqs =
    {
      "",
      "Conquer Zul'Aman",
      "Conquer Zul'Aman",
      "Conquer Zul'Aman",
      "Conquer Zul'Drak",
      "Conquer Zul'Farrak",
      "Conquer Zul'Gurub",
      "Claim Zuldazar",
    };

    private static bool _initialized;
    private static player _owner;
    private static int _maxActive = 1;
    private static float _clock;
    private static float _nextSwitchAt;
    private static readonly bool[] _unlocked = new bool[8];
    private static readonly List<int> _active = new();
    private static readonly LoaPactPower[] _powers = new LoaPactPower[8];

    internal static void SetupForPlayer(player p)
    {
      if (_initialized || p == null)
      {
        return;
      }

      _initialized = true;
      _owner = p;
      _maxActive = 1;
      _clock = 0f;
      _nextSwitchAt = 0f;
      _active.Clear();
      for (var i = 0; i < CastIds.Length; i++)
      {
        _unlocked[i] = i == PactGonk;
        _powers[i] = new LoaPactPower(ShortNames[i], IconNames[i], Descs[i]);
      }

      // Darkspear start with Pact of Gonk active (shown on units and in GUI Powers book)
      _active.Add(PactGonk);
      SyncPowers();
      RefreshTooltips();

      var spellTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(spellTrig, p, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      TriggerAddAction(spellTrig, () => AiApi.Safe("loa pact cast", OnSpellCast));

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

      AiApi.Every("troll loa pacts", 5f, Tick);
    }

    // Called from Hourglass.Refresh / Place / Tick so the Spellbook stays attached strictly to Trolls' Hourglass
    internal static void SyncHourglass(player p)
    {
      if (p == null)
      {
        return;
      }

      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass == null || GetUnitTypeId(glass) == 0)
      {
        return;
      }

      var isTrolls = p.GetPlayerData().Faction is ZandalariFaction;
      var has = GetUnitAbilityLevel(glass, Objects0881.LoaPactBook) > 0;
      if (isTrolls && !has)
      {
        UnitAddAbility(glass, Objects0881.LoaPactBook);
        UnitMakeAbilityPermanent(glass, true, Objects0881.LoaPactBook);
        if (_clock < _nextSwitchAt)
        {
          var rem = _nextSwitchAt - _clock;
          for (var i = 0; i < CastIds.Length; i++)
          {
            BlzStartUnitAbilityCooldown(glass, CastIds[i], rem);
          }
        }
      }
      else if (!isTrolls && has)
      {
        UnitRemoveAbility(glass, Objects0881.LoaPactBook);
      }
    }

    internal static void UnlockAmani(player p)
    {
      UnlockPact(PactBear);
      UnlockPact(PactEagle);
      UnlockPact(PactLynx);
    }

    internal static void UnlockDrakkari(player p) => UnlockPact(PactDrakkari);
    internal static void UnlockSandfury(player p) => UnlockPact(PactSandfury);
    internal static void UnlockGurubashi(player p) => UnlockPact(PactHakkar);
    internal static void UnlockZandalari(player p) => UnlockPact(PactBwonsamdi);

    internal static void EnableCouncilOfTheLoa(player p)
    {
      _maxActive = 2;
      RefreshTooltips();
      if (p != null)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 15f,
          "|cffffcc00Council of the Loa:|r You may now invoke two Loa Pacts simultaneously at your Hourglass of Fate!");
      }
    }

    private static void UnlockPact(int idx)
    {
      if (idx < 0 || idx >= CastIds.Length || _unlocked[idx])
      {
        return;
      }

      _unlocked[idx] = true;
      RefreshTooltips();
    }

    private static void Tick()
    {
      if (_owner == null || _owner.GetPlayerData().Faction is not ZandalariFaction)
      {
        return;
      }

      _clock += 5f;
      SyncHourglass(_owner);
      SyncAll();

      // Update Hourglass tooltips live while cooling down (and once right when cooldown expires)
      if (_nextSwitchAt > 0f && _clock <= _nextSwitchAt + 6f)
      {
        RefreshTooltips();
      }

      // Bot Trolls switch Loa Pacts through the same 5-minute cooldown rule (honoring -nohourglass)
      if (AiApi.IsBot(_owner) && AiApi.ControlsHourglass(_owner) && _clock >= _nextSwitchAt)
      {
        BotConsiderSwitch();
      }
    }

    private static void OnSpellCast()
    {
      var caster = GetTriggerUnit();
      if (caster == null || GetOwningPlayer(caster) != _owner)
      {
        return;
      }

      var abilId = GetSpellAbilityId();
      var idx = -1;
      for (var i = 0; i < CastIds.Length; i++)
      {
        if (CastIds[i] == abilId)
        {
          idx = i;
          break;
        }
      }

      if (idx < 0)
      {
        return;
      }

      if (!_unlocked[idx])
      {
        RestoreCooldown(caster, abilId);
        DisplayTimedTextToPlayer(_owner, 0, 0, 10f,
          "|cffff5555" + ShortNames[idx] + " unavailable:|r " + UnlockReqs[idx] + " first.");
        return;
      }

      if (_active.Contains(idx))
      {
        RestoreCooldown(caster, abilId);
        DisplayTimedTextToPlayer(_owner, 0, 0, 10f,
          "|cffffcc00" + ShortNames[idx] + "|r is already active.");
        return;
      }

      if (_clock < _nextSwitchAt)
      {
        var wait = _nextSwitchAt - _clock;
        BlzStartUnitAbilityCooldown(caster, abilId, wait);
        DisplayTimedTextToPlayer(_owner, 0, 0, 10f,
          "|cffff5555Loa Pacts on cooldown:|r wait " + FormatWait(wait) + " before switching again.");
        return;
      }

      Activate(idx, caster, announce: true);
    }

    private static void RestoreCooldown(unit glass, int abilId)
    {
      if (_clock < _nextSwitchAt)
      {
        BlzStartUnitAbilityCooldown(glass, abilId, _nextSwitchAt - _clock);
      }
      else
      {
        BlzEndUnitAbilityCooldown(glass, abilId);
      }
    }

    private static void Activate(int idx, unit glass, bool announce)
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

      _nextSwitchAt = _clock + SwitchCooldown;
      if (glass == null && _owner != null)
      {
        glass = Hourglass.Get(GetPlayerId(_owner));
      }

      if (glass != null && GetUnitTypeId(glass) != 0)
      {
        for (var i = 0; i < CastIds.Length; i++)
        {
          BlzStartUnitAbilityCooldown(glass, CastIds[i], SwitchCooldown);
        }
      }

      SyncAll();
      SyncPowers();
      RefreshTooltips();

      if (announce && _owner != null)
      {
        var summary = "";
        for (var i = 0; i < _active.Count; i++)
        {
          summary += (i > 0 ? " + " : "") + ShortNames[_active[i]];
        }

        DisplayTimedTextToPlayer(_owner, 0, 0, 12f,
          "|cff44ffccActive Loa Pact:|r " + summary + " (5-minute cooldown before next switch)");
      }

      AiApi.Log("trolls: invoked " + ShortNames[idx]);
    }

    private static void BotConsiderSwitch()
    {
      int[] pref = { PactSandfury, PactEagle, PactBwonsamdi, PactBear, PactDrakkari, PactHakkar, PactLynx };
      if (_active.Count < _maxActive)
      {
        for (var i = 0; i < pref.Length; i++)
        {
          if (_unlocked[pref[i]] && !_active.Contains(pref[i]))
          {
            Activate(pref[i], null, announce: false);
            return;
          }
        }
      }
      else if (_active.Count == 1 && _active[0] == PactGonk)
      {
        // Upgrade off starting Gonk once a strong conquered-tribe pact unlocks
        for (var i = 0; i < 4; i++)
        {
          if (_unlocked[pref[i]])
          {
            Activate(pref[i], null, announce: false);
            return;
          }
        }
      }
    }

    private static void SyncPowers()
    {
      if (_owner == null)
      {
        return;
      }

      var fac = _owner.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      var current = fac.GetAllPowers();
      for (var i = 0; i < _powers.Length; i++)
      {
        var pwr = _powers[i];
        if (pwr == null)
        {
          continue;
        }

        var want = _active.Contains(i);
        var has = false;
        foreach (var cp in current)
        {
          if (cp == pwr)
          {
            has = true;
            break;
          }
        }

        if (want && !has)
        {
          fac.AddPower(pwr);
        }
        else if (!want && has)
        {
          fac.RemovePower(pwr);
        }
      }
    }

    private static void RefreshTooltips()
    {
      var wait = _nextSwitchAt - _clock;
      var cooling = wait > 0.5f;
      var waitText = cooling ? FormatWait(wait) : "";

      for (var i = 0; i < CastIds.Length; i++)
      {
        string tag;
        string status;
        if (_active.Contains(i))
        {
          tag = " |cff44ff88[ACTIVE]|r";
          status = "|cff44ff88Status: Active on all Troll units.|r";
        }
        else if (!_unlocked[i])
        {
          tag = " |cffff5555[LOCKED]|r";
          status = "|cffff5555Status: Unavailable - " + UnlockReqs[i] + " first.|r";
        }
        else if (cooling)
        {
          tag = " |cffffcc00[Wait " + waitText + "]|r";
          status = "|cffffcc00Status: Unavailable - wait " + waitText + " before switching Loa Pacts again.|r";
        }
        else
        {
          tag = " |cff88ddff[READY]|r";
          status = "|cff88ddffStatus: Ready - click to invoke (5-minute switch cooldown).|r";
        }

        BlzSetAbilityTooltip(CastIds[i], ShortNames[i] + tag, 0);
        BlzSetAbilityExtendedTooltip(CastIds[i], status + "|n|n" + Descs[i], 0);
      }
    }

    private static string FormatWait(float seconds)
    {
      var total = R2I(seconds + 0.99f);
      if (total < 1)
      {
        total = 1;
      }

      var mins = total / 60;
      var secs = total - mins * 60;
      if (mins > 0)
      {
        return I2S(mins) + "m " + (secs < 10 ? "0" : "") + I2S(secs) + "s";
      }

      return I2S(secs) + "s";
    }

    private static void SyncAll()
    {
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
        var want = _active.Contains(i);
        ToggleAbil(u, AbilIds[i], want);
        ToggleAbil(u, ExtraAbilIds[i], want);
      }
    }

    private static void ToggleAbil(unit u, int abil, bool want)
    {
      if (abil == 0)
      {
        return;
      }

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

    private sealed class LoaPactPower : Power
    {
      internal LoaPactPower(string name, string iconName, string desc)
      {
        Name = name;
        IconName = iconName;
        Description = desc;
      }
    }
  }
}
