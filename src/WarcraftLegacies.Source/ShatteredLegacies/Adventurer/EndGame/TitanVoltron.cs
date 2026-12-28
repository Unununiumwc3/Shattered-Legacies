using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame
{
  // 0.89.0: V0-L7R-0N combat titan transporter.
  // - Empty: speed 0, weapons off, grey tint, "V0-L7R-0N (empty)".
  // - Loaded: speed 230, weapons on, normal/frost tint, 4 abilities + Weapons Online passive.
  // - Two ways in: the cargo hold (Load, object data) and the button "Board or leave" within 400 (0.89.1: he is hidden and
  //   carried along by the script; the titan has the journal too, there he leaves again).
  // - Wreck (hZj6) left on destruction; rebuildable by Brann (200g, 2 Favor, 3+losses turns).
  internal static class TitanVoltron
  {
    internal const float ActiveSpeed = 230f;
    internal const int RebuildGold = 200;
    internal const int RebuildFavor = 2;

    internal static unit Titan;
    internal static unit Wreck;
    internal static bool BrannInside;
    internal static bool FirstDropUsed;
    internal static int TimesDestroyed;
    internal static int RebuildReadyTurn;

    private static AiRepeat _pollTask;
    private static trigger _castTrig;
    private static trigger _deathTrig;
    private static bool _scriptBoarded;

    internal static void Spawn(float x, float y, bool undeadTint)
    {
      AdventurerConfig.EnsureIds();
      if (Titan != null && AdventurerUtil.IsAlive(Titan))
      {
        return;
      }

      var owner = AdventurerState.Owner;
      if (owner == null)
      {
        return;
      }

      Titan = CreateUnit(owner, AdventurerConfig.TitanVoltronId, x, y, 270f);
      BrannInside = false;
      _scriptBoarded = false;
      AddWeapons();
      ApplyEmptyState(undeadTint);
      CommandButtons.OnClick(AdventurerConfig.TitanBoardId, 0, c => BoardOrLeave());

      if (_castTrig == null)
      {
        _castTrig = CreateTrigger();
        TriggerRegisterPlayerUnitEvent(_castTrig, owner, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        TriggerAddAction(_castTrig, () => AiApi.Safe("voltron spell", OnSpellEffect));
      }

      if (_deathTrig == null)
      {
        _deathTrig = CreateTrigger();
        TriggerRegisterPlayerUnitEvent(_deathTrig, owner, EVENT_PLAYER_UNIT_DEATH, null);
        TriggerAddAction(_deathTrig, () =>
        {
          if (GetTriggerUnit() == Titan)
          {
            AdventurerUtil.Defer("voltron died", OnTitanDestroyed);
          }
        });
      }

      _pollTask?.Stop();
      _pollTask = AiApi.Every("brann voltron", 0.25f, PollCargo);
      Tell.Story("V0-L7R-0N Awakens", "A bronze giant rises from the snow of the Storm Peaks. V0-L7R-0N walks for the Explorers' League!");
    }

    internal static void Stop()
    {
      _pollTask?.Stop();
      _pollTask = null;
      if (_scriptBoarded && AdventurerState.Hero != null)
      {
        AdventurerUtil.Show(AdventurerState.Hero);
        _scriptBoarded = false;
      }

      BrannInside = false;
    }

    internal static bool CanBoardOrLeave()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(Titan) || !AdventurerUtil.IsAlive(hero) || AdventurerState.InTransit)
      {
        return false;
      }

      return _scriptBoarded || (!BrannInside && !IsUnitHidden(hero)
        && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), GetUnitX(Titan), GetUnitY(Titan)) <= BoardRange * BoardRange);
    }

    internal static void BoardOrLeave()
    {
      if (!CanBoardOrLeave())
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (_scriptBoarded)
      {
        _scriptBoarded = false;
        AdventurerUtil.Show(hero);
        SetUnitPosition(hero, GetUnitX(Titan) + 120f, GetUnitY(Titan));
        Select(hero);
      }
      else
      {
        Brann.SaddleUp.Dismount();
        _scriptBoarded = true;
        AdventurerUtil.Hide(hero);
        Select(Titan);
      }

      PollCargo();
    }

    private static void Select(unit u)
    {
      if (GetLocalPlayer() == AdventurerState.Owner)
      {
        ClearSelection();
        SelectUnit(u, true);
      }
    }

    private const float BoardRange = 400f;

    // Pure boarding state transition for headless tests (T1)
    internal static bool ComputeLoadedStatePure(bool cargoLoaded, bool scriptBoarded)
    {
      return cargoLoaded || scriptBoarded;
    }

    private static void PollCargo()
    {
      if (Titan == null || !AdventurerUtil.IsAlive(Titan))
      {
        if (Wreck != null && RebuildReadyTurn > 0 && GameTimeManager.Turn >= RebuildReadyTurn)
        {
          var wx = GetUnitX(Wreck);
          var wy = GetUnitY(Wreck);
          RemoveUnit(Wreck);
          Wreck = null;
          RebuildReadyTurn = 0;
          Spawn(wx, wy, AdventurerState.Standing == AdventurerState.StandingUndead);
          if (Titan != null)
          {
            SetUnitState(Titan, UNIT_STATE_LIFE, GetUnitState(Titan, UNIT_STATE_MAX_LIFE) * 0.5f);
          }
        }

        return;
      }

      var hero = AdventurerState.Hero;
      if (_scriptBoarded && hero != null)
      {
        SetUnitX(hero, GetUnitX(Titan)); // he travels along: whoever asks where Brann is finds him here
        SetUnitY(hero, GetUnitY(Titan));
      }

      var loaded = ComputeLoadedStatePure(hero != null && IsUnitLoaded(hero), _scriptBoarded);
      if (loaded != BrannInside)
      {
        BrannInside = loaded;
        if (loaded)
        {
          ApplyLoadedState(AdventurerState.Standing == AdventurerState.StandingUndead);
        }
        else
        {
          ApplyEmptyState(AdventurerState.Standing == AdventurerState.StandingUndead);
        }
      }
    }

    private static void ApplyEmptyState(bool undead)
    {
      if (Titan == null) return;
      BlzSetUnitWeaponBooleanField(Titan, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
      SetUnitMoveSpeed(Titan, 0f);
      SetUnitVertexColor(Titan, 130, 130, 130, 255);
      BlzSetUnitName(Titan, undead ? "V0-L7R-0N, Bound in Ice (empty)" : "V0-L7R-0N (empty)");
      SetWeapons(false);
    }

    // The weapons are his all the time and only switched off while he stands empty: taking them away and giving them back
    // (0.89.0) also reset every cooldown -- in and out was a new salvo.
    private static void AddWeapons()
    {
      UnitAddAbility(Titan, AdventurerConfig.TitanBoardId);
      UnitAddAbility(Titan, AdventurerConfig.TitanWeaponsOnlineId);
      UnitAddAbility(Titan, AdventurerConfig.TitanRocketId);
      UnitAddAbility(Titan, AdventurerConfig.TitanLaserId);
      UnitAddAbility(Titan, AdventurerConfig.TitanMinesId);
      UnitAddAbility(Titan, AdventurerConfig.TitanOrbitalDropId);
      _weaponsOff = false;
    }

    private static bool _weaponsOff;

    private static void SetWeapons(bool on)
    {
      if (_weaponsOff == !on)
      {
        return; // BlzUnitDisableAbility counts: twice off needs twice on
      }

      _weaponsOff = !on;
      BlzUnitDisableAbility(Titan, AdventurerConfig.TitanWeaponsOnlineId, !on, !on);
      BlzUnitDisableAbility(Titan, AdventurerConfig.TitanRocketId, !on, !on);
      BlzUnitDisableAbility(Titan, AdventurerConfig.TitanLaserId, !on, !on);
      BlzUnitDisableAbility(Titan, AdventurerConfig.TitanMinesId, !on, !on);
      BlzUnitDisableAbility(Titan, AdventurerConfig.TitanOrbitalDropId, !on, !on);
    }

    private static void ApplyLoadedState(bool undead)
    {
      if (Titan == null) return;
      BlzSetUnitWeaponBooleanField(Titan, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
      SetUnitMoveSpeed(Titan, ActiveSpeed);
      if (undead) SetUnitVertexColor(Titan, 150, 195, 255, 255);
      else SetUnitVertexColor(Titan, 255, 255, 255, 255);
      BlzSetUnitName(Titan, undead ? "V0-L7R-0N, Bound in Ice" : "V0-L7R-0N (Brann inside)");
      SetWeapons(true);
    }

    private static void OnTitanDestroyed()
    {
      if (Titan == null) return;
      var tx = GetUnitX(Titan);
      var ty = GetUnitY(Titan);
      Titan = null;
      BrannInside = false;
      TimesDestroyed++;

      // Ensure Brann stands alive on the ground with >= 40% HP (B 13.8)
      var hero = AdventurerState.Hero;
      if (hero != null && GetUnitTypeId(hero) != 0)
      {
        if (_scriptBoarded)
        {
          AdventurerUtil.Show(hero);
          _scriptBoarded = false;
        }

        SetUnitPosition(hero, tx + 90f, ty);
        var minHp = GetUnitState(hero, UNIT_STATE_MAX_LIFE) * 0.4f;
        if (GetUnitState(hero, UNIT_STATE_LIFE) < minHp)
        {
          SetUnitState(hero, UNIT_STATE_LIFE, minHp);
        }
      }

      Wreck = CreateUnit(AdventurerState.Owner, AdventurerConfig.TitanWreckId, tx, ty, 270f);
      SetUnitInvulnerable(Wreck, true); // nobody can take the repair away from him
      Tell.Story("V0-L7R-0N Falls", "The great titan collapses in a shower of bronze sparks. Its wreck can still be rebuilt.");
    }

    // 0.89.2: one button on the titan and one in the League Office
    internal static string ButtonTitle() => Wreck != null
      ? (RebuildReadyTurn > 0 ? "" : "Rebuild V0-L7R-0N (" + I2S(RebuildGold) + " gold, " + I2S(RebuildFavor) + " Favor)")
      : CanBoardOrLeave() ? (_scriptBoarded ? "Leave V0-L7R-0N" : "Board V0-L7R-0N") : "";

    internal static void UseButton()
    {
      if (Wreck != null)
      {
        TryRebuildWreck();
      }
      else
      {
        BoardOrLeave();
      }
    }

    internal static bool TryRebuildWreck()
    {
      if (Wreck == null || RebuildReadyTurn > 0 || AdventurerState.Owner == null)
      {
        return false;
      }

      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < RebuildGold || !Favor.Pay(RebuildFavor, "Rebuild V0-L7R-0N"))
      {
        Tell.NoteBrann("Rebuilding V0-L7R-0N needs 200 gold and 2 Favor.");
        return false;
      }

      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, gold - RebuildGold);
      var wait = 3 + TimesDestroyed;
      RebuildReadyTurn = GameTimeManager.Turn + wait;
      Tell.NoteBrann("V0-L7R-0N repairs started. Back online in " + I2S(wait) + " turns at 50% life.");
      return true;
    }

    private static void OnSpellEffect()
    {
      var caster = GetTriggerUnit();
      if (caster == null || caster != Titan || !BrannInside)
      {
        return;
      }

      var abil = GetSpellAbilityId();
      var tx = GetSpellTargetX();
      var ty = GetSpellTargetY();

      if (abil == AdventurerConfig.TitanRocketId)
      {
        var fx = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl", tx, ty);
        AdventurerUtil.After(2.0f, "voltron rocket", () =>
        {
          DestroyEffect(fx);
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl", tx, ty));
          DamageEnemies(tx, ty, 300f, 250f);
        });
      }
      else if (abil == AdventurerConfig.TitanLaserId)
      {
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\Starfall\\StarfallCaster.mdl", GetUnitX(Titan), GetUnitY(Titan)));
        DamageEnemies(tx, ty, 450f, 200f);
      }
      else if (abil == AdventurerConfig.TitanMinesId)
      {
        var bx = GetUnitX(Titan);
        var by = GetUnitY(Titan);
        for (var i = 0; i < 6; i++)
        {
          var a = i * 1.0472f;
          var mx = bx + 220f * Cos(a);
          var my = by + 220f * Sin(a);
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Incinerate\\FireLordDeathExplode.mdl", mx, my));
          DamageEnemies(mx, my, 180f, 150f);
        }
      }
      else if (abil == AdventurerConfig.TitanOrbitalDropId)
      {
        TryOrbitalDrop(tx, ty);
      }
    }

    private static void TryOrbitalDrop(float tx, float ty)
    {
      if (!FirstDropUsed)
      {
        FirstDropUsed = true;
        // First drop is free and targets sworn faction's capital/seat
        if (AdventurerState.SideSlot >= 0)
        {
          var seat = FactionSurvival.SeatCpOf(Player(AdventurerState.SideSlot));
          var cp = seat != 0 ? AiApi.SafeCp(seat) : null;
          if (cp?.Unit != null)
          {
            tx = GetUnitX(cp.Unit);
            ty = GetUnitY(cp.Unit);
          }
        }
      }
      else if (!Favor.Pay(3, "Orbital Drop"))
      {
        return;
      }

      Tell.NoteBrann("Orbital Drop locked in! Landing in 10 seconds...");
      var landX = tx;
      var landY = ty;
      AdventurerUtil.After(10f, "voltron drop", () =>
      {
        if (Titan == null || !AdventurerUtil.IsAlive(Titan)) return;
        SetUnitPosition(Titan, landX, landY);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Demon\\RainOfFire\\RainOfFireTarget.mdl", landX, landY));
        DamageEnemies(landX, landY, 350f, 300f);
        if (GetLocalPlayer() == AdventurerState.Owner)
        {
          PanCameraToTimed(landX, landY, 0.3f);
        }
      });
    }

    private static void DamageEnemies(float x, float y, float radius, float dmg)
    {
      if (Titan == null) return;
      var owner = AdventurerState.Owner;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && IsUnitEnemy(u, owner))
        {
          var mult = IsUnitType(u, UNIT_TYPE_STRUCTURE) ? 0.5f : 1f;
          UnitDamageTarget(Titan, u, dmg * mult, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
        }
      }

      DestroyGroup(g);
    }

    internal static void ResetForTest()
    {
      Stop();
      Titan = null;
      Wreck = null;
      FirstDropUsed = false;
      TimesDestroyed = 0;
      RebuildReadyTurn = 0;
    }
  }
}
