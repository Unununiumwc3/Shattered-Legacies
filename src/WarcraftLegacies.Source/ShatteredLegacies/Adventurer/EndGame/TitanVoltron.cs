using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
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

    internal const int MineCount = 5;
    internal const float MineDurationSec = 60f;
    internal const float MineTriggerRadius = 160f;
    internal const float MineBlastRadius = 180f;
    internal const float MineDamage = 150f;
    internal const float LaserDurationSec = 3.0f;
    internal const float LaserLength = 700f;
    internal const float OrbitalChannelSec = 10.0f;

    internal sealed class Mine
    {
      internal float X;
      internal float Y;
      internal float ExpiresAt;
      internal effect Fx;
    }

    internal static List<Mine> ActiveMines = new();
    internal static bool LaserActive;
    internal static bool OrbitalChannelling;

    private static AiRepeat _pollTask;
    private static trigger _castTrig;
    private static trigger _deathTrig;
    private static bool _scriptBoarded;
    private static timer _laserTimer;
    private static effect[] _laserFx = new effect[4];
    private static float _laserAngle;
    private static float _laserElapsed;
    private static Dictionary<unit, float> _laserLastHit = new();
    private static float _dropStartX;
    private static float _dropStartY;
    private static float _dropLandX;
    private static float _dropLandY;
    private static float _dropEndAt;
    private static int _dropPaidFavor;
    private static effect _dropWarnFx;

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
      StopLaser();
      CancelOrbitalDrop(false);
      ClearMines();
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
      TickMines();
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
          StopLaser();
          CancelOrbitalDrop(true);
          ApplyEmptyState(AdventurerState.Standing == AdventurerState.StandingUndead);
        }
      }

      TickOrbitalDrop();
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
      StopLaser();
      CancelOrbitalDrop(false);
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
        StartLaserBarrage(tx, ty);
      }
      else if (abil == AdventurerConfig.TitanMinesId)
      {
        DeployProximityMines();
      }
      else if (abil == AdventurerConfig.TitanOrbitalDropId)
      {
        TryOrbitalDrop(tx, ty);
      }
    }

    // Section 10: Laser Barrage = 3 s sweep in a line across 120 deg (own 0.1 s timer, cleanly stopped)
    internal static void StartLaserBarrage(float tx, float ty)
    {
      if (Titan == null || !AdventurerUtil.IsAlive(Titan)) return;
      StopLaser();
      var bx = GetUnitX(Titan);
      var by = GetUnitY(Titan);
      var center = Atan2(ty - by, tx - bx);
      _laserAngle = center - 1.0472f; // start -60 deg, sweep +120 deg over 3 s (0.6981 rad/s)
      _laserElapsed = 0f;
      _laserLastHit.Clear();
      LaserActive = true;

      for (var k = 0; k < 4; k++)
      {
        _laserFx[k] = AddSpecialEffect("Abilities\\Weapons\\PhoenixMissile\\Phoenix_Missile.mdl", bx, by);
      }

      _laserTimer = CreateTimer();
      TimerStart(_laserTimer, 0.10f, true, () => AiApi.Safe("voltron laser", TickLaser));
    }

    private static void TickLaser()
    {
      if (!LaserActive || Titan == null || !AdventurerUtil.IsAlive(Titan) || !BrannInside)
      {
        StopLaser();
        return;
      }

      _laserElapsed += 0.10f;
      if (_laserElapsed >= LaserDurationSec)
      {
        StopLaser();
        return;
      }

      _laserAngle += 0.069813f; // 40 deg/s * 0.1 s = 120 deg in 3.0 s
      var bx = GetUnitX(Titan);
      var by = GetUnitY(Titan);
      var dx = Cos(_laserAngle);
      var dy = Sin(_laserAngle);

      for (var k = 0; k < 4; k++)
      {
        if (_laserFx[k] != null)
        {
          var dist = LaserLength * (k + 1) * 0.25f;
          BlzSetSpecialEffectPosition(_laserFx[k], bx + dx * dist, by + dy * dist, 75f);
        }
      }

      var owner = AdventurerState.Owner;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, bx, by, LaserLength, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || !IsUnitEnemy(u, owner)) continue;
        var vx = GetUnitX(u) - bx;
        var vy = GetUnitY(u) - by;
        var proj = vx * dx + vy * dy;
        if (proj < 0f || proj > LaserLength) continue;
        var perp = vx * dy - vy * dx;
        if (perp < 0f) perp = -perp;
        if (perp > 90f) continue;
        if (_laserLastHit.TryGetValue(u, out var last) && _laserElapsed - last < 0.6f) continue;
        _laserLastHit[u] = _laserElapsed;
        var mult = IsUnitType(u, UNIT_TYPE_STRUCTURE) ? 0.5f : 1f;
        UnitDamageTarget(Titan, u, 100f * mult, false, false, ATTACK_TYPE_CHAOS, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
      }

      DestroyGroup(g);
    }

    internal static void StopLaser()
    {
      LaserActive = false;
      if (_laserTimer != null)
      {
        PauseTimer(_laserTimer);
        DestroyTimer(_laserTimer);
        _laserTimer = null;
      }

      for (var k = 0; k < _laserFx.Length; k++)
      {
        if (_laserFx[k] != null)
        {
          DestroyEffect(_laserFx[k]);
          _laserFx[k] = null;
        }
      }

      _laserLastHit.Clear();
    }

    // Section 10: Proximity Mines = 5 visible mines lasting 60 s, detonate on enemy within 160 for 150 AoE dmg
    internal static void DeployProximityMines()
    {
      if (Titan == null || !AdventurerUtil.IsAlive(Titan)) return;
      var bx = GetUnitX(Titan);
      var by = GetUnitY(Titan);
      for (var i = 0; i < MineCount; i++)
      {
        var a = i * (6.283185f / MineCount);
        var mx = bx + 220f * Cos(a);
        var my = by + 220f * Sin(a);
        ActiveMines.Add(new Mine
        {
          X = mx,
          Y = my,
          ExpiresAt = AdventurerState.Clock + MineDurationSec,
          Fx = AddSpecialEffect("Abilities\\Spells\\Orc\\StasisTrap\\StasisTotemTarget.mdl", mx, my)
        });
      }
    }

    internal static void TickMines()
    {
      if (ActiveMines.Count == 0 || AdventurerState.Owner == null) return;
      var owner = AdventurerState.Owner;
      for (var i = ActiveMines.Count - 1; i >= 0; i--)
      {
        var m = ActiveMines[i];
        if (AdventurerState.Clock >= m.ExpiresAt)
        {
          if (m.Fx != null) DestroyEffect(m.Fx);
          ActiveMines.RemoveAt(i);
          continue;
        }

        var triggered = false;
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, m.X, m.Y, MineTriggerRadius, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && IsUnitEnemy(u, owner))
          {
            triggered = true;
            break;
          }
        }

        DestroyGroup(g);
        if (triggered)
        {
          if (m.Fx != null) DestroyEffect(m.Fx);
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Incinerate\\FireLordDeathExplode.mdl", m.X, m.Y));
          DamageEnemies(m.X, m.Y, MineBlastRadius, MineDamage);
          ActiveMines.RemoveAt(i);
        }
      }
    }

    internal static void ClearMines()
    {
      for (var i = 0; i < ActiveMines.Count; i++)
      {
        if (ActiveMines[i].Fx != null) DestroyEffect(ActiveMines[i].Fx);
      }

      ActiveMines.Clear();
    }

    internal static bool IsFriendlyCpPoint(float tx, float ty)
    {
      var owner = AdventurerState.Owner;
      var all = ControlPointManager.Instance.GetAllControlPoints();
      for (var i = 0; i < all.Count; i++)
      {
        var cp = all[i];
        if (cp?.Unit == null) continue;
        if (AdventurerUtil.DistSq(tx, ty, GetUnitX(cp.Unit), GetUnitY(cp.Unit)) > 700f * 700f) continue;
        var holder = GetOwningPlayer(cp.Unit);
        if (holder == owner || (AdventurerState.SwornTeam != null && holder.GetPlayerData().Team == AdventurerState.SwornTeam)
            || (GetPlayerId(holder) < 24 && IsPlayerAlly(holder, owner)))
        {
          return true;
        }
      }

      return false;
    }

    // Section 10: Orbital Drop = 10 s channel, ONLY onto a friendly control point (also on 2nd+ drops!)
    internal static bool TryOrbitalDrop(float tx, float ty)
    {
      if (Titan == null || !AdventurerUtil.IsAlive(Titan) || !BrannInside || OrbitalChannelling)
      {
        return false;
      }

      var paid = 0;
      if (!FirstDropUsed)
      {
        // Correction D: first drop is free and targets a seat CP of Brann's SwornTeam
        var foundSeat = false;
        if (AdventurerState.SwornTeam != null)
        {
          for (var i = 0; i < 24; i++)
          {
            if (i == AdventurerConfig.BrannSlot) continue;
            var p = Player(i);
            if (p.GetPlayerData().Team != AdventurerState.SwornTeam) continue;
            var seat = FactionSurvival.SeatCpOf(p);
            var cp = seat != 0 ? AiApi.SafeCp(seat) : null;
            if (cp?.Unit != null && cp.Owner != null && cp.Owner.GetPlayerData().Team == AdventurerState.SwornTeam)
            {
              tx = GetUnitX(cp.Unit);
              ty = GetUnitY(cp.Unit);
              foundSeat = true;
              break;
            }
          }
        }

        if (!foundSeat && !IsFriendlyCpPoint(tx, ty))
        {
          AdventurerUtil.Defer("brann titan drop cd", () =>
          {
            if (AdventurerUtil.IsAlive(Titan)) BlzEndUnitAbilityCooldown(Titan, AdventurerConfig.TitanOrbitalDropId);
          });
          AdventurerUtil.FloatError(Titan, "Target a friendly control point");
          return false;
        }
      }
      else
      {
        if (!IsFriendlyCpPoint(tx, ty))
        {
          AdventurerUtil.Defer("brann titan drop cd", () =>
          {
            if (AdventurerUtil.IsAlive(Titan)) BlzEndUnitAbilityCooldown(Titan, AdventurerConfig.TitanOrbitalDropId);
          });
          AdventurerUtil.FloatError(Titan, "Target a friendly control point");
          return false;
        }

        if (!Favor.Pay(3, "Orbital Drop"))
        {
          AdventurerUtil.Defer("brann titan drop cd", () =>
          {
            if (AdventurerUtil.IsAlive(Titan)) BlzEndUnitAbilityCooldown(Titan, AdventurerConfig.TitanOrbitalDropId);
          });
          AdventurerUtil.FloatError(Titan, "Needs 3 Favor");
          return false;
        }

        paid = 3;
      }

      OrbitalChannelling = true;
      _dropStartX = GetUnitX(Titan);
      _dropStartY = GetUnitY(Titan);
      _dropLandX = tx;
      _dropLandY = ty;
      _dropEndAt = AdventurerState.Clock + OrbitalChannelSec;
      _dropPaidFavor = paid;
      _dropWarnFx = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl", tx, ty);
      Tell.NoteBrann("Orbital Drop channelling (10 s) -- hold position!");
      return true;
    }

    private static void TickOrbitalDrop()
    {
      if (!OrbitalChannelling) return;
      if (Titan == null || !AdventurerUtil.IsAlive(Titan) || !BrannInside)
      {
        CancelOrbitalDrop(true);
        return;
      }

      if (AdventurerUtil.DistSq(GetUnitX(Titan), GetUnitY(Titan), _dropStartX, _dropStartY) > 64f * 64f)
      {
        CancelOrbitalDrop(true);
        AdventurerUtil.FloatError(Titan, "Orbital Drop cancelled");
        return;
      }

      if (AdventurerState.Clock < _dropEndAt) return;

      OrbitalChannelling = false;
      FirstDropUsed = true;
      _dropPaidFavor = 0;
      if (_dropWarnFx != null)
      {
        DestroyEffect(_dropWarnFx);
        _dropWarnFx = null;
      }

      SetUnitPosition(Titan, _dropLandX, _dropLandY);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Demon\\RainOfFire\\RainOfFireTarget.mdl", _dropLandX, _dropLandY));
      DamageEnemies(_dropLandX, _dropLandY, 350f, 300f);
      if (GetLocalPlayer() == AdventurerState.Owner)
      {
        PanCameraToTimed(_dropLandX, _dropLandY, 0.3f);
      }
    }

    private static void CancelOrbitalDrop(bool refund)
    {
      if (!OrbitalChannelling) return;
      OrbitalChannelling = false;
      if (_dropWarnFx != null)
      {
        DestroyEffect(_dropWarnFx);
        _dropWarnFx = null;
      }

      if (refund && _dropPaidFavor > 0)
      {
        Favor.Add(_dropPaidFavor, "Orbital Drop refund");
        _dropPaidFavor = 0;
      }

      if (refund && Titan != null && AdventurerUtil.IsAlive(Titan))
      {
        BlzEndUnitAbilityCooldown(Titan, AdventurerConfig.TitanOrbitalDropId);
      }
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
