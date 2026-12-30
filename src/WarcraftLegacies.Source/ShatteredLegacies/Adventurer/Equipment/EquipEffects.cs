using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.2 (Section 8): Single source of truth that applies, updates, and symmetrically removes all 33
  // Patch 3.0 equipment effects on Brann. Tracks exact applied deltas so unequipping returns Brann to
  // his exact prior stats and revives never double bonuses.
  internal static class EquipEffects
  {
    private static int _appliedStr;
    private static int _appliedAgi;
    private static int _appliedInt;
    private static int _appliedHp;
    private static float _appliedArmor;
    private static int _appliedDmg;
    private static float _appliedRange;
    private static float _appliedAtkSpd;
    private static float _appliedSpeed;
    private static bool _appliedTrueSight;
    private static float _baseAtkCd;
    private static int _trueSightAbilId;

    internal static void ResetTracking()
    {
      _appliedStr = 0;
      _appliedAgi = 0;
      _appliedInt = 0;
      _appliedHp = 0;
      _appliedArmor = 0f;
      _appliedDmg = 0;
      _appliedRange = 0f;
      _appliedAtkSpd = 0f;
      _appliedSpeed = 0f;
      _appliedTrueSight = false;
      _baseAtkCd = 0f;
    }

    internal static int SpeedBonus() => (int)_appliedSpeed;

    // Goggles (Relic/Titan): Survey cooldown -1 s (3 s -> 2 s); Master Archaeologist halves it
    internal static float SurveyCooldownSec()
    {
      var baseCd = Loadout.IsEquipped("IZ17") || Loadout.IsEquipped("IZ1e") ? 2.0f : 3.0f;
      return baseCd * BrannTalents.SurveyCooldownScale();
    }

    // Eye of the Makers (Titan head): reveals traps and hidden doors within 600
    internal static bool RevealsTraps() => Loadout.IsEquipped("IZ1e");

    // Mithril Longcoat (Titan chest): 15% less damage from boss attacks
    internal static float BossDamageFactor() => Loadout.IsEquipped("IZ1f") ? 0.85f : 1.0f;

    // Rune-Reader's Gloves (Relic): bars/channels 1 s shorter; Hands of the Earthen (Titan): 25% shorter
    internal static float ChannelDuration(float baseSec)
    {
      if (baseSec <= 0f) return baseSec;
      if (Loadout.IsEquipped("IZ1g")) return baseSec * 0.75f;
      if (Loadout.IsEquipped("IZ19"))
      {
        var r = baseSec - 1.0f;
        return r < 1.0f ? 1.0f : r;
      }

      return baseSec;
    }

    // Ram-Leather Boots (Relic/Titan): mounting takes 2 s; Trailblazer reduces by 1 s (min 1 s)
    internal static float MountChannelSec()
    {
      var sec = Loadout.IsEquipped("IZ1a") || Loadout.IsEquipped("IZ1h") ? 2.0f : AdventurerConfig.SaddleChannelSec;
      sec -= BrannTalents.MountChannelReduction();
      return sec < 1.0f ? 1.0f : sec;
    }

    // Ley-Walker's Boots (Titan feet): no slowing by cold or mud
    internal static bool SlowImmune() => Loadout.IsEquipped("IZ1h");

    // Excavator's Claw (Relic/Titan): digging takes 1 s instead of 3 s
    internal static float DigDurationSec() =>
      Loadout.IsEquipped("IZ1d") || Loadout.IsEquipped("IZ1k") ? 1.0f : 3.0f;

    // Lantern of the Deep (Relic offhand): counts as a 250-radius light source around Brann
    internal static bool HasPersonalLight() => Loadout.IsEquipped("IZ1w");

    // Recomputes total bonuses across Loadout.EquippedItemIds and applies exact deltas symmetrically.
    internal static void Reapply(unit hero)
    {
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      EquipCatalog.EnsureLoaded();
      if (_trueSightAbilId == 0)
      {
        _trueSightAbilId = FourCC("Adt1");
      }

      var wantStr = 0;
      var wantAgi = 0;
      var wantInt = 0;
      var wantHp = 0;
      var wantArmor = 0f;
      var wantDmg = 0;
      var wantRange = 0f;
      var wantAtkSpd = 0f;
      var wantSpeed = 0f;
      var wantSight = false;

      for (var s = 0; s < Loadout.EquippedItemIds.Length; s++)
      {
        var id = Loadout.EquippedItemIds[s];
        if (id == 0) continue;
        var def = EquipCatalog.Get(id);
        if (def == null) continue;

        wantStr += def.BonusAll;
        wantAgi += def.BonusAll;
        wantInt += def.BonusAll + def.BonusInt;
        wantHp += def.BonusHp;
        wantArmor += def.BonusArmor;
        wantDmg += def.BonusDmg;
        wantRange += def.BonusRange;
        wantAtkSpd += def.BonusAtkSpd;
        wantSpeed += def.BonusSpeed;
        if (def.IdStr == "IZ1e") wantSight = true;
      }

      if (wantStr != _appliedStr)
      {
        SetHeroStr(hero, GetHeroStr(hero, false) + (wantStr - _appliedStr), true);
        _appliedStr = wantStr;
      }

      if (wantAgi != _appliedAgi)
      {
        SetHeroAgi(hero, GetHeroAgi(hero, false) + (wantAgi - _appliedAgi), true);
        _appliedAgi = wantAgi;
      }

      if (wantInt != _appliedInt)
      {
        SetHeroInt(hero, GetHeroInt(hero, false) + (wantInt - _appliedInt), true);
        _appliedInt = wantInt;
      }

      if (wantHp != _appliedHp)
      {
        var dHp = wantHp - _appliedHp;
        var oldMax = BlzGetUnitMaxHP(hero);
        var pct = oldMax > 0 ? GetUnitState(hero, UNIT_STATE_LIFE) / oldMax : 1f;
        var nextMax = oldMax + dHp;
        if (nextMax < 1) nextMax = 1;
        BlzSetUnitMaxHP(hero, nextMax);
        if (AdventurerUtil.IsAlive(hero))
        {
          var nextCur = nextMax * pct;
          if (nextCur > nextMax) nextCur = nextMax;
          if (nextCur < 1f) nextCur = 1f;
          SetUnitState(hero, UNIT_STATE_LIFE, nextCur);
        }

        _appliedHp = wantHp;
      }

      if (wantArmor != _appliedArmor)
      {
        var cur = BlzGetUnitRealField(hero, UNIT_RF_DEFENSE);
        BlzSetUnitRealField(hero, UNIT_RF_DEFENSE, cur + (wantArmor - _appliedArmor));
        _appliedArmor = wantArmor;
      }

      if (wantDmg != _appliedDmg)
      {
        var cur = BlzGetUnitBaseDamage(hero, 0);
        BlzSetUnitBaseDamage(hero, cur + (wantDmg - _appliedDmg), 0);
        _appliedDmg = wantDmg;
      }

      if (wantRange != _appliedRange)
      {
        var cur = BlzGetUnitWeaponRealField(hero, UNIT_WEAPON_RF_ATTACK_RANGE, 0);
        BlzSetUnitWeaponRealField(hero, UNIT_WEAPON_RF_ATTACK_RANGE, 0, cur + (wantRange - _appliedRange));
        _appliedRange = wantRange;
      }

      wantAtkSpd += BrannTalentHooks.VolleyAttackSpeedBonus();
      if (wantAtkSpd != _appliedAtkSpd)
      {
        if (_baseAtkCd <= 0f)
        {
          _baseAtkCd = BlzGetUnitWeaponRealField(hero, UNIT_WEAPON_RF_ATTACK_BASE_COOLDOWN, 0);
          if (_baseAtkCd <= 0.1f) _baseAtkCd = 1.9f;
        }

        var nextCd = _baseAtkCd / (1f + wantAtkSpd);
        BlzSetUnitWeaponRealField(hero, UNIT_WEAPON_RF_ATTACK_BASE_COOLDOWN, 0, nextCd);
        _appliedAtkSpd = wantAtkSpd;
      }

      if (wantSpeed != _appliedSpeed)
      {
        _appliedSpeed = wantSpeed;
        if (!AdventurerState.Mounted && AdventurerUtil.IsAlive(hero))
        {
          SetUnitMoveSpeed(hero, SaddleUp.FootMoveSpeed(hero));
        }
      }

      if (wantSight != _appliedTrueSight)
      {
        _appliedTrueSight = wantSight;
        if (wantSight) UnitAddAbility(hero, _trueSightAbilId);
        else UnitRemoveAbility(hero, _trueSightAbilId);
      }
    }
  }
}
