using MacroTools.DummyCasters;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.88.3: Runtime spell handlers for Lord Marrowgar (UZaa):
  ///   - Q AZap Bone Spike: instant 360-degree ring of Impale spikes (450 range), dealing 60/100/140/180 magic damage
  ///     and stunning enemy land units via dedicated 4-level dummy AZau (1.0/1.35/1.7/2.0s; heroes 0.5/0.7/0.9/1.1s).
  ///   - W AZaq Cold Flame: instant self-centered blue Flamestrike (325 radius), healing Marrowgar and burning enemy
  ///     units immediately and over 3 seconds via AiApi.Every.
  ///   - E AZar Bone Splice: passive melee cleave dealing 100% to the primary target and 115%/135%/155%/175% to up to
  ///     4 nearest enemy land units within 185 range.
  ///   - Z AZas Bone Armor (AUts) and R AZat Bone Storm (AOww) are native object-data abilities.
  /// </summary>
  internal static class MarrowgarSpells
  {
    internal static int SpikeId = FourCC("AZap");
    internal static int ColdFlameId = FourCC("AZaq");
    internal static int SpliceId = FourCC("AZar");
    internal static int SpikeStunId = FourCC("AZau"); // ACtb -> ORDER_CREEP_THUNDERBOLT

    private const float SpikeRadius = 450f;
    private const float ColdFlameRadius = 325f;
    private const float SpliceRadius = 185f;
    private const int SpliceMaxSecondary = 4;

    private static bool _inSplice;

    internal static void Setup()
    {
      var castTrig = CreateTrigger();
      var dmgTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        TriggerRegisterPlayerUnitEvent(castTrig, p, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        TriggerRegisterPlayerUnitEvent(dmgTrig, p, EVENT_PLAYER_UNIT_DAMAGING, null);
      }

      TriggerAddAction(castTrig, () =>
      {
        var id = GetSpellAbilityId();
        if (id == SpikeId)
        {
          AiApi.Safe("marrowgar bone spike", OnBoneSpike);
        }
        else if (id == ColdFlameId)
        {
          AiApi.Safe("marrowgar cold flame", OnColdFlame);
        }
      });

      TriggerAddAction(dmgTrig, () =>
      {
        if (_inSplice)
        {
          return;
        }

        var attacker = GetEventDamageSource();
        if (attacker == null || GetUnitTypeId(attacker) != MarrowgarEvent.MarrowgarId)
        {
          return;
        }

        if (!BlzGetEventIsAttack())
        {
          return;
        }

        var lvl = GetUnitAbilityLevel(attacker, SpliceId);
        if (lvl <= 0)
        {
          return;
        }

        var dmg = GetEventDamage();
        var primary = BlzGetEventDamageTarget();
        if (dmg <= 0f || primary == null)
        {
          return;
        }

        AiApi.Safe("marrowgar bone splice", () => ApplyBoneSplice(attacker, primary, dmg, lvl));
      });
    }

    private static void OnBoneSpike()
    {
      var caster = GetTriggerUnit();
      var lvl = GetUnitAbilityLevel(caster, SpikeId);
      if (caster == null || lvl <= 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var dmg = 20f + 40f * lvl; // 60 / 100 / 140 / 180

      SetUnitAnimation(caster, "spell slam");
      for (var i = 0; i < 8; i++)
      {
        var ang = i * 0.785398f;
        var ca = Cos(ang);
        var sa = Sin(ang);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\Impale\\ImpaleMissTarget.mdl",
          cx + 180f * ca, cy + 180f * sa));
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\Impale\\ImpaleMissTarget.mdl",
          cx + 360f * ca, cy + 360f * sa));
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, SpikeRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsUnitEnemy(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_FLYING)
            || IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) || BlzIsUnitInvulnerable(u)
            || IsUnitHidden(u) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\Impale\\ImpaleHitTarget.mdl",
          GetUnitX(u), GetUnitY(u)));
        UnitDamageTarget(caster, u, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
        if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          DummyCasterManager.GetGlobalDummyCaster().CastUnit(
            caster, SpikeStunId, ORDER_CREEP_THUNDERBOLT, lvl, u, DummyCastOriginType.Target);
        }
      }

      DestroyGroup(g);
    }

    private static void OnColdFlame()
    {
      var caster = GetTriggerUnit();
      var lvl = GetUnitAbilityLevel(caster, ColdFlameId);
      if (caster == null || lvl <= 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var initHeal = 20f + 30f * lvl;  // 50 / 80 / 110 / 140
      var initDmg = 15f + 30f * lvl;   // 45 / 75 / 105 / 135
      var tickAmt = 10f + 10f * lvl;   // 20 / 30 / 40 / 50 per second for 3s

      var fxBurst = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl", cx, cy);
      BlzSetSpecialEffectColor(fxBurst, 40, 150, 255);
      BlzSetSpecialEffectScale(fxBurst, 1.55f);
      DestroyEffect(fxBurst);

      var fxEmbers = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeEmbers.mdl", cx, cy);
      BlzSetSpecialEffectColor(fxEmbers, 40, 150, 255);
      BlzSetSpecialEffectScale(fxEmbers, 1.55f);

      DestroyEffect(AddSpecialEffect("war3mapImported\\FrostNova.mdx", cx, cy));
      DestroyEffect(AddSpecialEffectTarget("Heal Blue.mdx", caster, "origin"));

      HealCaster(caster, initHeal);
      DamageColdFlameEnemies(caster, owner, cx, cy, initDmg);

      var ticks = 0;
      AiRepeat? poll = null;
      poll = AiApi.Every("marrowgar cold flame", 1f, () =>
      {
        ticks++;
        if (caster != null && GetUnitTypeId(caster) != 0 && GetUnitState(caster, UNIT_STATE_LIFE) > 0.405f)
        {
          HealCaster(caster, tickAmt);
          DamageColdFlameEnemies(caster, owner, cx, cy, tickAmt);
        }

        if (ticks >= 3)
        {
          poll?.Stop();
          DestroyEffect(fxEmbers);
        }
      });
    }

    private static void HealCaster(unit caster, float amount)
    {
      var maxHp = GetUnitState(caster, UNIT_STATE_MAX_LIFE);
      var next = GetUnitState(caster, UNIT_STATE_LIFE) + amount;
      SetUnitState(caster, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
    }

    private static void DamageColdFlameEnemies(unit caster, player owner, float cx, float cy, float dmg)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, ColdFlameRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (u == caster || !IsUnitEnemy(u, owner) || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) || BlzIsUnitInvulnerable(u)
            || IsUnitHidden(u) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        UnitDamageTarget(caster, u, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
      }

      DestroyGroup(g);
    }

    private static void ApplyBoneSplice(unit attacker, unit primary, float baseDmg, int lvl)
    {
      var owner = GetOwningPlayer(attacker);
      var px = GetUnitX(primary);
      var py = GetUnitY(primary);
      var cleaveDmg = baseDmg * (0.95f + 0.20f * lvl); // 115% / 135% / 155% / 175%

      var picked = new unit[SpliceMaxSecondary];
      var pickedDist = new float[SpliceMaxSecondary];
      var count = 0;

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, px, py, SpliceRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (u == primary || u == attacker || !IsUnitEnemy(u, owner)
            || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_FLYING)
            || BlzIsUnitInvulnerable(u) || IsUnitHidden(u) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var dx = GetUnitX(u) - px;
        var dy = GetUnitY(u) - py;
        var d2 = dx * dx + dy * dy;
        if (count < SpliceMaxSecondary)
        {
          picked[count] = u;
          pickedDist[count] = d2;
          count++;
        }
        else
        {
          var worstIdx = 0;
          var worstDist = pickedDist[0];
          for (var i = 1; i < SpliceMaxSecondary; i++)
          {
            if (pickedDist[i] > worstDist)
            {
              worstDist = pickedDist[i];
              worstIdx = i;
            }
          }

          if (d2 < worstDist)
          {
            picked[worstIdx] = u;
            pickedDist[worstIdx] = d2;
          }
        }
      }

      DestroyGroup(g);
      if (count == 0)
      {
        return;
      }

      _inSplice = true;
      for (var i = 0; i < count; i++)
      {
        var sec = picked[i];
        if (sec != null && GetUnitState(sec, UNIT_STATE_LIFE) > 0.405f)
        {
          UnitDamageTarget(attacker, sec, cleaveDmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS);
          DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\UndeadBlood\\UndeadBloodAbomination.mdl",
            GetUnitX(sec), GetUnitY(sec)));
        }
      }

      _inSplice = false;
    }
  }
}
