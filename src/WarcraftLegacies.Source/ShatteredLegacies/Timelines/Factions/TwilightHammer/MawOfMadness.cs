using System.Collections.Generic;
using MacroTools.Artifacts;
using MacroTools.DummyCasters;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer
{
  /// <summary>
  /// 0.87.0 (N8): Iso'rath, the Maw of Madness (UZa9) -- immovable hero owned by Twilight's Hammer beneath Twilight
  /// Highlands at (20032, -448), 4100 attack and spell range (BALANCE) reaching Grim Batol.
  ///   - Amov removed, umvs=0, non-army unit type, ua1g=ground,enemy,nonancient (spares air ogres & CPs).
  ///   - Neutral Hostile auto-acquire guard stops Iso'rath from farming neutral camps within 4100 range.
  ///   - Three 4100-range point abilities: Q Tentacle Slam (AZak), W Nightmare (AZal -> AZan sleep),
  ///     E Digestive Acid (AZam, POINT order "blizzard", never "acidbomb").
  ///   - Drives bot casting directly via AiApi.Every (AiSpells caps cast range at 1200).
  ///   - On death, drops the Heart of Iso'rath (IZa3) at verified walkable (20032, -900); attacks by any bearer have
  ///     a 15% chance to drive a non-hero enemy mad for 5 s, ordering it to attack its nearest ally (no ownership swap).
  /// </summary>
  internal static class MawOfMadness
  {
    private const float MawX = 20032f;
    private const float MawY = -448f;
    // Verified map_query.py area +-128 walkable=True (Maw itself sits on cliff niche 20032,-448)
    private const float HeartDropX = 20032f;
    private const float HeartDropY = -900f;
    private const float CastRange = 4100f;
    private const float SlamWarnDelay = 1.5f;
    private const float SlamRadius = 240f;
    private const float TentacleDuration = 18f;

    internal static readonly int IsorathId = FourCC("UZa9");
    internal static readonly int HeartItemId = FourCC("IZa3");
    internal static readonly int TentacleSlamId = FourCC("AZak");
    internal static readonly int NightmareId = FourCC("AZal");
    internal static readonly int DigestiveAcidId = FourCC("AZam");
    private static readonly int NightmareSleepId = FourCC("AZan"); // ACsl -> ORDER_SLEEP
    private static readonly int TentacleUnitId = FourCC("n04E");
    private static readonly int TimedLifeBuff = FourCC("BTLF");
    private static readonly int MoveAbilityId = FourCC("Amov");

    private static unit? _maw;
    private static bool _wired;
    private static AiRepeat? _botTask;
    private static readonly HashSet<unit> MadUnits = new();

    internal static void Setup(player twilightPlayer)
    {
      WireHandlers();
      if (_maw != null)
      {
        return;
      }

      _maw = CreateUnit(twilightPlayer, IsorathId, MawX, MawY, 294.09f);
      SetHeroLevel(_maw, 10, false);
      SetUnitMoveSpeed(_maw, 0f);
      UnitRemoveAbility(_maw, MoveAbilityId);
      SetUnitX(_maw, MawX);
      SetUnitY(_maw, MawY);

      // Learn skills immediately so human & bot Iso'rath can cast across 4100 range
      for (var k = 0; k < 3; k++)
      {
        SelectHeroSkill(_maw, TentacleSlamId);
        SelectHeroSkill(_maw, NightmareId);
        SelectHeroSkill(_maw, DigestiveAcidId);
      }

      SelectHeroSkill(_maw, TentacleSlamId);

      // Neutral Hostile auto-acquire guard: stop Iso'rath if it ever targets a Neutral Hostile creep
      var guardTrig = CreateTrigger();
      TriggerRegisterUnitEvent(guardTrig, _maw, EVENT_UNIT_ISSUED_TARGET_ORDER);
      TriggerAddAction(guardTrig, () =>
      {
        var tgt = GetOrderTargetUnit();
        if (tgt != null && GetOwningPlayer(tgt) == Player(PLAYER_NEUTRAL_AGGRESSIVE))
        {
          IssueImmediateOrder(_maw, "stop");
        }
      });

      // Death drop: Heart of Iso'rath (IZa3) on walkable ground south of the Maw
      var deathTrig = CreateTrigger();
      TriggerRegisterUnitEvent(deathTrig, _maw, EVENT_UNIT_DEATH);
      TriggerAddAction(deathTrig, () => AiApi.Safe("isorath death drop", OnIsorathDeath));

      _botTask = AiApi.Every("isorath bot cast", 2f, () => TickBotCast(twilightPlayer));
      AiApi.LogPin("Iso'rath (UZa9) anchored at 20032,-448 for P" + I2S(GetPlayerId(twilightPlayer)));
    }

    private static void WireHandlers()
    {
      if (_wired)
      {
        return;
      }

      _wired = true;
      var spellTrig = CreateTrigger();
      var atkTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        TriggerRegisterPlayerUnitEvent(spellTrig, p, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        TriggerRegisterPlayerUnitEvent(atkTrig, p, EVENT_PLAYER_UNIT_DAMAGING, null);
      }

      TriggerAddAction(spellTrig, () =>
      {
        var id = GetSpellAbilityId();
        if (id == TentacleSlamId)
        {
          var caster = GetTriggerUnit();
          var lvl = GetUnitAbilityLevel(caster, TentacleSlamId);
          var tx = GetSpellTargetX();
          var ty = GetSpellTargetY();
          AiApi.Safe("isorath tentacle slam", () => LaunchTentacleSlam(caster, lvl, tx, ty));
        }
        else if (id == NightmareId)
        {
          var caster = GetTriggerUnit();
          var lvl = GetUnitAbilityLevel(caster, NightmareId);
          var tx = GetSpellTargetX();
          var ty = GetSpellTargetY();
          AiApi.Safe("isorath nightmare", () => CastNightmare(caster, lvl, tx, ty));
        }
        else if (id == DigestiveAcidId)
        {
          var caster = GetTriggerUnit();
          var lvl = GetUnitAbilityLevel(caster, DigestiveAcidId);
          var tx = GetSpellTargetX();
          var ty = GetSpellTargetY();
          AiApi.Safe("isorath digestive acid", () => CastDigestiveAcid(caster, lvl, tx, ty));
        }
      });

      TriggerAddAction(atkTrig, () =>
      {
        if (!BlzGetEventIsAttack())
        {
          return;
        }

        var attacker = GetEventDamageSource();
        var victim = BlzGetEventDamageTarget();
        if (attacker == null || victim == null || !IsUnitType(attacker, UNIT_TYPE_HERO))
        {
          return;
        }

        if (!CarriesHeart(attacker))
        {
          return;
        }

        AiApi.Safe("heart of isorath proc", () => TryMadnessProc(victim));
      });
    }

    private static void OnIsorathDeath()
    {
      _botTask?.Stop();
      _botTask = null;
      var heart = item.Create(HeartItemId, HeartDropX, HeartDropY);
      var art = new Artifact(heart);
      ArtifactManager.Register(art);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\DarkRitual\\DarkRitualTarget.mdl", HeartDropX, HeartDropY));
      PingMinimap(HeartDropX, HeartDropY, 5f);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 16f,
          "|cffff66ffIso'rath, the Maw of Madness, has been slain!|r The Heart of Iso'rath lies south of its ruined pit.");
      }

      AiApi.LogPin("Iso'rath slain: Heart of Iso'rath (IZa3) dropped at 20032,-900");
    }

    private static void TickBotCast(player owner)
    {
      if (_maw == null || GetUnitTypeId(_maw) == 0 || GetUnitState(_maw, UNIT_STATE_LIFE) <= 0.405f)
      {
        _botTask?.Stop();
        _botTask = null;
        return;
      }

      if (!AiApi.IsBot(owner) || !AiApi.ControlsHourglass(owner))
      {
        return;
      }

      // Find an enemy player (never Neutral Hostile!) ground cluster within 4100 range
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, MawX, MawY, CastRange, null);
      unit? bestTarget = null;
      var bestScore = 0;
      var candidates = new List<unit>();
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var up = GetOwningPlayer(u);
        if (GetPlayerId(up) >= 24 || !IsUnitEnemy(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitType(u, UNIT_TYPE_FLYING) || IsUnitHidden(u) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        candidates.Add(u);
        if (candidates.Count >= 32)
        {
          break;
        }
      }

      DestroyGroup(g);
      if (candidates.Count == 0)
      {
        return;
      }

      var r2 = 360f * 360f;
      for (var i = 0; i < candidates.Count; i++)
      {
        var xi = GetUnitX(candidates[i]);
        var yi = GetUnitY(candidates[i]);
        var score = 0;
        for (var j = 0; j < candidates.Count; j++)
        {
          var dx = GetUnitX(candidates[j]) - xi;
          var dy = GetUnitY(candidates[j]) - yi;
          if (dx * dx + dy * dy <= r2)
          {
            score += IsUnitType(candidates[j], UNIT_TYPE_HERO) ? 3 : 1;
          }
        }

        if (score > bestScore)
        {
          bestScore = score;
          bestTarget = candidates[i];
        }
      }

      if (bestTarget == null || bestScore < 2)
      {
        return;
      }

      var tx = GetUnitX(bestTarget);
      var ty = GetUnitY(bestTarget);
      // Order one of Iso'rath's three 4100-range point spells (blizzard = Digestive Acid, flamestrike = Tentacle Slam, monsoon = Nightmare)
      if (!IssuePointOrder(_maw, "flamestrike", tx, ty))
      {
        if (!IssuePointOrder(_maw, "blizzard", tx, ty))
        {
          IssuePointOrder(_maw, "monsoon", tx, ty);
        }
      }
    }

    private static void LaunchTentacleSlam(unit caster, int level, float tx, float ty)
    {
      if (level <= 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      var dmg = 60f + 50f * level; // 110 / 160 / 210 / 260
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\DeathCoil\\DeathCoilSpecialArt.mdl", GetUnitX(caster), GetUnitY(caster)));
      var warn = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl", tx, ty);

      var delay = CreateTimer();
      TimerStart(delay, SlamWarnDelay, false, () =>
      {
        DestroyTimer(delay);
        DestroyEffect(warn);
        AiApi.Safe("isorath slam impact", () =>
        {
          if (caster == null || GetUnitState(caster, UNIT_STATE_LIFE) <= 0.405f)
          {
            return;
          }

          DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", tx, ty));
          var g = CreateGroup();
          GroupEnumUnitsInRange(g, tx, ty, SlamRadius, null);
          unit u;
          while ((u = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, u);
            if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
                && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(u)
                && IsUnitEnemy(u, owner) && GetPlayerId(GetOwningPlayer(u)) < 24)
            {
              UnitDamageTarget(caster, u, dmg, false, false, ATTACK_TYPE_MAGIC, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
            }
          }

          DestroyGroup(g);
          var tentacle = CreateUnit(owner, TentacleUnitId, tx, ty, 270f);
          UnitApplyTimedLife(tentacle, TimedLifeBuff, TentacleDuration);
        });
      });
    }

    private static void CastNightmare(unit caster, int level, float tx, float ty)
    {
      if (level <= 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\DarkRitual\\DarkRitualTarget.mdl", tx, ty));
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, tx, ty, 350f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
            && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(u)
            && IsUnitEnemy(u, owner) && GetPlayerId(GetOwningPlayer(u)) < 24)
        {
          DummyCasterManager.GetGlobalDummyCaster().CastUnit(
            caster, NightmareSleepId, ORDER_SLEEP, level, u, DummyCastOriginType.Target);
        }
      }

      DestroyGroup(g);
    }

    private static void CastDigestiveAcid(unit caster, int level, float tx, float ty)
    {
      if (level <= 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      var dps = 15f + 15f * level; // 30 / 45 / 60 / 75 per second for 8 s
      var ticksLeft = 8;
      var poolFx = AddSpecialEffect("Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudCaster.mdl", tx, ty);
      AiRepeat? task = null;
      task = AiApi.Every("isorath acid pool", 1f, () =>
      {
        ticksLeft--;
        if (ticksLeft < 0 || caster == null || GetUnitTypeId(caster) == 0)
        {
          DestroyEffect(poolFx);
          task?.Stop();
          return;
        }

        var g = CreateGroup();
        GroupEnumUnitsInRange(g, tx, ty, 420f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
              && !IsUnitType(u, UNIT_TYPE_FLYING) && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE)
              && !BlzIsUnitInvulnerable(u) && IsUnitEnemy(u, owner) && GetPlayerId(GetOwningPlayer(u)) < 24)
          {
            UnitDamageTarget(caster, u, dps, false, false, ATTACK_TYPE_MAGIC, DAMAGE_TYPE_ACID, WEAPON_TYPE_WHOKNOWS);
          }
        }

        DestroyGroup(g);
      });
    }

    private static bool CarriesHeart(unit hero)
    {
      for (var s = 0; s < 6; s++)
      {
        var it = UnitItemInSlot(hero, s);
        if (it != null && GetItemTypeId(it) == HeartItemId)
        {
          return true;
        }
      }

      return false;
    }

    // Heart of Iso'rath default: 15% chance on non-hero enemy to order it to attack its nearest ally for 5 s (NO ownership change)
    private static void TryMadnessProc(unit victim)
    {
      if (MadUnits.Contains(victim) || IsUnitType(victim, UNIT_TYPE_HERO) || IsUnitType(victim, UNIT_TYPE_STRUCTURE)
          || IsUnitType(victim, UNIT_TYPE_MAGIC_IMMUNE) || BlzIsUnitInvulnerable(victim)
          || GetUnitState(victim, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      if (GetRandomInt(1, 100) > 15)
      {
        return;
      }

      MadUnits.Add(victim);
      var fx = AddSpecialEffectTarget("Abilities\\Spells\\Other\\HowlOfTerror\\HowlTarget.mdl", victim, "overhead");
      var ticksLeft = 10; // 10 x 0.5 s = 5 s
      AiRepeat? task = null;
      task = AiApi.Every("heart madness", 0.5f, () =>
      {
        ticksLeft--;
        if (ticksLeft < 0 || victim == null || GetUnitTypeId(victim) == 0 || GetUnitState(victim, UNIT_STATE_LIFE) <= 0.405f)
        {
          DestroyEffect(fx);
          MadUnits.Remove(victim);
          task?.Stop();
          return;
        }

        var ally = FindNearestAlly(victim);
        if (ally != null)
        {
          IssueTargetOrder(victim, "attack", ally);
        }
      });
    }

    private static unit? FindNearestAlly(unit victim)
    {
      var owner = GetOwningPlayer(victim);
      var vx = GetUnitX(victim);
      var vy = GetUnitY(victim);
      unit? best = null;
      var bestD2 = 900f * 900f;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, vx, vy, 900f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (u == victim || !IsUnitAlly(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(u))
        {
          continue;
        }

        var dx = GetUnitX(u) - vx;
        var dy = GetUnitY(u) - vy;
        var d2 = dx * dx + dy * dy;
        if (d2 < bestD2)
        {
          bestD2 = d2;
          best = u;
        }
      }

      DestroyGroup(g);
      return best;
    }
  }
}
