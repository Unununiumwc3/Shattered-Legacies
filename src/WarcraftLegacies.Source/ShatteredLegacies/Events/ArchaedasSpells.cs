using System.Collections.Generic;
using MacroTools.DummyCasters;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.87.0 (N48 Archaedas): Runtime spell handlers for Archaedas (HZa2):
  ///   - Q AZac Awaken the Watchers: summons 1/2/2/3 Stone Watchers (nZa8, 45 s timed life).
  ///   - W AZad Bouncing Boulder: bounces across 2/3/4/5 enemies, damaging and stunning with AZh0 (ORDER_CREEP_THUNDERBOLT).
  ///   - R AZaf Shatter + AZag Reform: passive hero base (AEev 0% evasion) so engine Reincarnation cannot double-fire.
  ///     On fatal post-armor blow (EVENT_PLAYER_UNIT_DAMAGED, 120 s cd), hides Archaedas and spawns 2/3/4 Earthen
  ///     Fragments (nZa7); fragments can reform manually after 5 s via Reform (AZag) or automatically after 15 s.
  ///   - Z AZah Earthmeld: 8 s invulnerable stone-walk (30% slower, walks through units via Aeth, cannot attack or cast)
  ///     healing 30 HP/s (240 HP total).
  /// </summary>
  internal static class ArchaedasSpells
  {
    internal static readonly int AwakenId = FourCC("AZac");
    internal static readonly int BoulderId = FourCC("AZad");
    internal static readonly int ShatterId = FourCC("AZaf");
    internal static readonly int ReformId = FourCC("AZag");
    internal static readonly int EarthmeldId = FourCC("AZah");
    private static readonly int BoulderStunId = FourCC("AZh0"); // ACtb -> ORDER_CREEP_THUNDERBOLT
    private static readonly int FragmentId = FourCC("nZa7");
    private static readonly int WatcherId = FourCC("nZa8");
    private static readonly int TimedLifeBuff = FourCC("BTLF");
    private static readonly int GhostVisibleId = FourCC("Aeth");
    private static readonly int BurrowCargoId = FourCC("Abun"); // Disables attacks cleanly in WC3 engine

    private const float ShatterCooldown = 120f;
    private const float FragmentMinAge = 5f;
    private const float ReformAutoTime = 15f;
    private const float EarthmeldDuration = 8f;
    private const float EarthmeldSlowFactor = 0.7f;
    private const float EarthmeldHealPerTick = 15f; // 30 HP/s at 0.5 s ticks = 240 HP over 8 s

    private static float _clock;
    private static float _shatterReadyAt;
    private static bool _shattered;
    private static bool _earthmelded;
    private static unit? _shatteredHero;
    private static float _shatterStart;
    private static readonly List<unit> Fragments = new();
    private static AiRepeat? _shatterWatch;

    internal static void Setup()
    {
      AiApi.Every("archaedas clock", 1f, () => _clock += 1f);

      var castTrig = CreateTrigger();
      var dmgTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        TriggerRegisterPlayerUnitEvent(castTrig, p, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        // N108: EVENT_PLAYER_UNIT_DAMAGED compares final post-armor damage against remaining life
        TriggerRegisterPlayerUnitEvent(dmgTrig, p, EVENT_PLAYER_UNIT_DAMAGED, null);
      }

      TriggerAddAction(castTrig, () =>
      {
        var id = GetSpellAbilityId();
        if (id == AwakenId)
        {
          AiApi.Safe("archaedas awaken", OnAwaken);
        }
        else if (id == BoulderId)
        {
          AiApi.Safe("archaedas boulder", OnBoulder);
        }
        else if (id == EarthmeldId)
        {
          AiApi.Safe("archaedas earthmeld", OnEarthmeld);
        }
        else if (id == ReformId)
        {
          AiApi.Safe("archaedas reform", OnFragmentReformCast);
        }
      });

      TriggerAddAction(dmgTrig, () =>
      {
        var victim = BlzGetEventDamageTarget();
        if (victim == null || GetUnitTypeId(victim) != ArchaedasEvent.ArchaedasId)
        {
          return;
        }

        if (_shattered || _clock < _shatterReadyAt)
        {
          return;
        }

        var lvl = GetUnitAbilityLevel(victim, ShatterId);
        if (lvl <= 0)
        {
          return;
        }

        var dmg = GetEventDamage();
        var life = GetUnitState(victim, UNIT_STATE_LIFE);
        if (dmg + 1f < life)
        {
          return;
        }

        BlzSetEventDamage(0f);
        AiApi.Safe("archaedas shatter", () => BeginShatter(victim, lvl));
      });
    }

    private static void OnAwaken()
    {
      var caster = GetTriggerUnit();
      var lvl = GetUnitAbilityLevel(caster, AwakenId);
      if (lvl <= 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var count = lvl == 1 ? 1 : (lvl <= 3 ? 2 : 3);
      var bonusHp = lvl >= 3 ? 150 : 0;

      for (var i = 0; i < count; i++)
      {
        var ang = i * (6.28318f / count);
        var sx = cx + 140f * Cos(ang);
        var sy = cy + 140f * Sin(ang);
        var w = CreateUnit(owner, WatcherId, sx, sy, ang * 57.3f);
        if (bonusHp > 0)
        {
          BlzSetUnitMaxHP(w, BlzGetUnitMaxHP(w) + bonusHp);
          SetUnitState(w, UNIT_STATE_LIFE, GetUnitState(w, UNIT_STATE_MAX_LIFE));
        }

        UnitApplyTimedLife(w, TimedLifeBuff, 45f);
        DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", sx, sy));
      }
    }

    private static void OnBoulder()
    {
      var caster = GetTriggerUnit();
      var target = GetSpellTargetUnit();
      var lvl = GetUnitAbilityLevel(caster, BoulderId);
      if (caster == null || target == null || lvl <= 0)
      {
        return;
      }

      var maxBounces = 1 + lvl;          // 2 / 3 / 4 / 5
      var dmg = 40f + 50f * lvl;         // 90 / 140 / 190 / 240
      var hit = new HashSet<unit>();
      BounceStep(caster, target, dmg, maxBounces, hit);
    }

    private static void BounceStep(unit caster, unit target, float dmg, int remaining, HashSet<unit> hit)
    {
      if (caster == null || target == null || GetUnitTypeId(target) == 0 || GetUnitState(target, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      hit.Add(target);
      var tx = GetUnitX(target);
      var ty = GetUnitY(target);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", tx, ty));
      if (!IsUnitType(target, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(target))
      {
        UnitDamageTarget(caster, target, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
        if (GetUnitState(target, UNIT_STATE_LIFE) > 0.405f)
        {
          DummyCasterManager.GetGlobalDummyCaster().CastUnit(
            caster, BoulderStunId, ORDER_CREEP_THUNDERBOLT, 1, target, DummyCastOriginType.Target);
        }
      }

      if (remaining <= 1)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      unit? next = null;
      var bestDistSq = 450f * 450f;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, tx, ty, 450f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (hit.Contains(u) || !IsUnitEnemy(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(u))
        {
          continue;
        }

        var dx = GetUnitX(u) - tx;
        var dy = GetUnitY(u) - ty;
        var d2 = dx * dx + dy * dy;
        if (d2 < bestDistSq)
        {
          bestDistSq = d2;
          next = u;
        }
      }

      DestroyGroup(g);
      if (next == null)
      {
        return;
      }

      var nextTarget = next;
      var t = CreateTimer();
      TimerStart(t, 0.25f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("archaedas boulder bounce", () => BounceStep(caster, nextTarget, dmg, remaining - 1, hit));
      });
    }

    // 0.89.5: 8 s invulnerable stone-walk (30% slower, walks through units via Aeth, cannot attack via Abun,
    // heals 30 HP/s = 240 HP total). Never disables its own ANcl ability synchronously inside SPELL_EFFECT.
    private static void OnEarthmeld()
    {
      var caster = GetTriggerUnit();
      if (caster == null || GetUnitTypeId(caster) != ArchaedasEvent.ArchaedasId || _earthmelded)
      {
        return;
      }

      _earthmelded = true;
      var baseSpeed = GetUnitDefaultMoveSpeed(caster);
      SetUnitInvulnerable(caster, true);
      UnitAddAbility(caster, GhostVisibleId);
      UnitAddAbility(caster, BurrowCargoId);
      SetUnitMoveSpeed(caster, baseSpeed * EarthmeldSlowFactor);
      SetUnitVertexColor(caster, 140, 140, 140, 150);
      var stoneFx = AddSpecialEffectTarget("Abilities\\Spells\\Undead\\FreezingBreath\\FreezingBreathTargetArt.mdl", caster, "origin");
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl",
        GetUnitX(caster), GetUnitY(caster)));
      var tt = CreateTextTag();
      SetTextTagText(tt, "|cffccccccEarthmeld!|r", 0.024f);
      SetTextTagPos(tt, GetUnitX(caster) - 40f, GetUnitY(caster), 90f);
      SetTextTagVelocity(tt, 0f, 0.03f);
      SetTextTagPermanent(tt, false);
      SetTextTagLifespan(tt, 2.0f);
      SetTextTagFadepoint(tt, 1.2f);

      // Defer disabling sibling spells out of SPELL_EFFECT so WC3 finishes Earthmeld's cast & 35 s cooldown cleanly.
      var defer = CreateTimer();
      TimerStart(defer, 0f, false, () =>
      {
        PauseTimer(defer);
        DestroyTimer(defer);
        if (_earthmelded && caster != null && GetUnitTypeId(caster) != 0)
        {
          BlzUnitDisableAbility(caster, AwakenId, true, false);
          BlzUnitDisableAbility(caster, BoulderId, true, false);
        }
      });

      var ticks = 0;
      var maxTicks = R2I(EarthmeldDuration * 2f); // 16 ticks = 8 s
      AiRepeat? poll = null;
      poll = AiApi.Every("archaedas earthmeld", 0.5f, () =>
      {
        ticks++;
        if (caster == null || GetUnitTypeId(caster) == 0 || GetUnitState(caster, UNIT_STATE_LIFE) <= 0.405f || _shattered)
        {
          _earthmelded = false;
          poll?.Stop();
          DestroyEffect(stoneFx);
          if (caster != null && GetUnitTypeId(caster) != 0)
          {
            SetUnitVertexColor(caster, 255, 255, 255, 255);
            UnitRemoveAbility(caster, GhostVisibleId);
            UnitRemoveAbility(caster, BurrowCargoId);
            SetUnitMoveSpeed(caster, baseSpeed);
            BlzUnitDisableAbility(caster, AwakenId, false, false);
            BlzUnitDisableAbility(caster, BoulderId, false, false);
            if (!_shattered)
            {
              SetUnitInvulnerable(caster, false);
            }
          }

          return;
        }

        var maxHp = GetUnitState(caster, UNIT_STATE_MAX_LIFE);
        var next = GetUnitState(caster, UNIT_STATE_LIFE) + EarthmeldHealPerTick;
        SetUnitState(caster, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);

        if (ticks >= maxTicks)
        {
          _earthmelded = false;
          poll?.Stop();
          DestroyEffect(stoneFx);
          SetUnitVertexColor(caster, 255, 255, 255, 255);
          UnitRemoveAbility(caster, GhostVisibleId);
          UnitRemoveAbility(caster, BurrowCargoId);
          SetUnitMoveSpeed(caster, baseSpeed);
          BlzUnitDisableAbility(caster, AwakenId, false, false);
          BlzUnitDisableAbility(caster, BoulderId, false, false);
          SetUnitInvulnerable(caster, false);
          DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl",
            GetUnitX(caster), GetUnitY(caster)));
        }
      });
    }

    private static void BeginShatter(unit hero, int lvl)
    {
      _shattered = true;
      _shatteredHero = hero;
      _shatterStart = _clock;
      _shatterReadyAt = _clock + ShatterCooldown;
      Fragments.Clear();

      var owner = GetOwningPlayer(hero);
      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      SetUnitState(hero, UNIT_STATE_LIFE, 1f);
      SetUnitInvulnerable(hero, true);
      PauseUnit(hero, true);
      ShowUnit(hero, false);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", hx, hy));

      var count = 1 + lvl; // 2 / 3 / 4 fragments
      for (var i = 0; i < count; i++)
      {
        var ang = i * (6.28318f / count);
        var fx = hx + 120f * Cos(ang);
        var fy = hy + 120f * Sin(ang);
        var f = CreateUnit(owner, FragmentId, fx, fy, ang * 57.3f);
        // Fragments younger than 10 s cannot split again and have no Earthmeld
        Fragments.Add(f);
      }

      _shatterWatch = AiApi.Every("archaedas shatter watch", 0.5f, WatchShatter);
    }

    private static void OnFragmentReformCast()
    {
      var caster = GetTriggerUnit();
      if (!_shattered || caster == null || GetUnitTypeId(caster) != FragmentId)
      {
        return;
      }

      if (_clock - _shatterStart < FragmentMinAge)
      {
        return;
      }

      CompleteReform();
    }

    private static void WatchShatter()
    {
      if (!_shattered || _shatteredHero == null)
      {
        _shatterWatch?.Stop();
        _shatterWatch = null;
        return;
      }

      var alive = 0;
      for (var i = Fragments.Count - 1; i >= 0; i--)
      {
        var f = Fragments[i];
        if (f == null || GetUnitTypeId(f) == 0 || GetUnitState(f, UNIT_STATE_LIFE) <= 0.405f)
        {
          Fragments.RemoveAt(i);
        }
        else
        {
          alive++;
        }
      }

      if (alive == 0)
      {
        // All fragments slain -> Archaedas actually dies (can be revived at Altar of Fortitude)
        var hero = _shatteredHero;
        _shattered = false;
        _shatteredHero = null;
        _shatterWatch?.Stop();
        _shatterWatch = null;
        ShowUnit(hero, true);
        PauseUnit(hero, false);
        SetUnitInvulnerable(hero, false);
        SetUnitState(hero, UNIT_STATE_LIFE, 0f);
        return;
      }

      if (_clock - _shatterStart >= ReformAutoTime)
      {
        CompleteReform();
      }
    }

    private static void CompleteReform()
    {
      if (!_shattered || _shatteredHero == null)
      {
        return;
      }

      var hero = _shatteredHero;
      _shattered = false;
      _shatteredHero = null;
      _shatterWatch?.Stop();
      _shatterWatch = null;

      var sx = 0f;
      var sy = 0f;
      var hpSum = 0f;
      var maxSum = 0f;
      var cnt = 0;
      for (var i = 0; i < Fragments.Count; i++)
      {
        var f = Fragments[i];
        if (f != null && GetUnitTypeId(f) != 0 && GetUnitState(f, UNIT_STATE_LIFE) > 0.405f)
        {
          sx += GetUnitX(f);
          sy += GetUnitY(f);
          hpSum += GetUnitState(f, UNIT_STATE_LIFE);
          maxSum += GetUnitState(f, UNIT_STATE_MAX_LIFE);
          cnt++;
          RemoveUnit(f);
        }
      }

      Fragments.Clear();
      var rx = cnt > 0 ? sx / cnt : GetUnitX(hero);
      var ry = cnt > 0 ? sy / cnt : GetUnitY(hero);
      var share = maxSum > 0f ? hpSum / maxSum : 0.5f;
      if (share < 0.25f)
      {
        share = 0.25f;
      }

      ShowUnit(hero, true);
      SetUnitPosition(hero, rx, ry);
      PauseUnit(hero, false);
      SetUnitInvulnerable(hero, false);
      SetUnitState(hero, UNIT_STATE_LIFE, GetUnitState(hero, UNIT_STATE_MAX_LIFE) * share);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", rx, ry));
    }
  }
}
