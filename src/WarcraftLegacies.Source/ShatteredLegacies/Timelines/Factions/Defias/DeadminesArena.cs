using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias
{
  /// <summary>
  /// §4.8 The Deadmines Arena: a 1v1 fighting pit in the Deadmines' south-west.
  /// 0.81.4 (C3, maintainer): a real enclosure -- village fences (map doodads, tools/shattered-legacies/terrain/
  /// void_layout_0814.py) on the north, south and east, the map's edge on the west, one small gap in the east fence
  /// as the entrance. Brutus (the Pit Champion) stands by the west hill. The zone is everything inside the fences:
  /// the first eligible unit in it is the challenger, every other unit is pushed out through the gap (checked every
  /// 0.25 s), and damage from outside the zone does not reach Brutus. Below half his life he flies into a frenzy
  /// (Bloodlust, once per life).
  /// Neutral level-10 Pit Champion respawns 60s after death with cumulative +10 dmg and +100 HP.
  /// Surviving challengers earn personal permanent stat growth (+10 dmg, +100 HP).
  /// </summary>
  internal static class DeadminesArena
  {
    // void_layout_0814.py: ZONE (inside the fences) and GAP (the entrance in the east fence)
    internal const float ArenaX = -28352f;
    internal const float ArenaY = 18080f;
    private const float ZoneMinX = -28640f;
    private const float ZoneMaxX = -27424f;
    private const float ZoneMinY = 17600f;
    private const float ZoneMaxY = 18560f;
    private const float PushExitX = -27232f;  // outside the gap
    private const float FallbackExitX = -27168f;
    private const float FallbackExitY = 18096f;
    private const float PushCooldown = 1f;
    private const float RespawnSeconds = 60f;
    private const float Tick = 0.25f;
    private static readonly int Frenzy = FourCC("ACbl");

    private static readonly int ChampionType = FourCC("OZp7");
    private static readonly int LocustAbility = FourCC("Aloc");
    private static readonly int[] ChampSkills = { FourCC("AOcr"), FourCC("AEev"), FourCC("AHbh"), FourCC("AOws") };

    private static bool _started;
    private static unit _champion;
    private static unit _challenger;
    private static bool _frenzied;
    private const float ScanRadius = 800f; // covers the whole zone (1216 x 960) from its middle
    private static int _respawns;
    private static float _clock;
    private static readonly Dictionary<unit, float> _pushUntil = new();
    private static readonly List<unit> _stale = new();

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      AddSpecialEffect("Doodads\\Cinematic\\GlowingRunes\\GlowingRunes4.mdl", ArenaX + 180f, ArenaY);
      SpawnChampion();

      AiApi.Every("deadmines arena", Tick, OnTick);
    }

    private static void SpawnChampion()
    {
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      _champion = CreateUnit(hostile, ChampionType, ArenaX, ArenaY, 0f);
      SetHeroLevel(_champion, 10, false);
      UnitAddAbility(_champion, Frenzy); // C3: his frenzy (Bloodlust; also cast by code below half his life)
      _frenzied = false;
      var champ = _champion;
      var hit = CreateTrigger();
      TriggerRegisterUnitEvent(hit, champ, EVENT_UNIT_DAMAGING);
      TriggerAddAction(hit, () =>
      {
        var src = GetEventDamageSource();
        if (src != null && !InZone(GetUnitX(src), GetUnitY(src)))
        {
          BlzSetEventDamage(0f); // C3: no damage from outside the fences
        }
      });
      for (var i = 0; i < ChampSkills.Length; i++)
      {
        for (var l = 0; l < 3; l++)
        {
          SelectHeroSkill(_champion, ChampSkills[i]);
        }
      }

      // Apply cumulative scaling (+10 dmg, +100 HP per previous death)
      if (_respawns > 0)
      {
        BlzSetUnitBaseDamage(_champion, BlzGetUnitBaseDamage(_champion, 0) + 10 * _respawns, 0);
        var newMax = BlzGetUnitMaxHP(_champion) + 100 * _respawns;
        BlzSetUnitMaxHP(_champion, newMax);
        SetUnitState(_champion, UNIT_STATE_LIFE, newMax);
      }

      var death = CreateTrigger();
      TriggerRegisterUnitEvent(death, _champion, EVENT_UNIT_DEATH);
      TriggerAddAction(death, () => AiApi.Safe("arena champ death", () =>
      {
        MacroTools.Extensions.UnitExtensions.SafeDestroyTrigger(death);
        MacroTools.Extensions.UnitExtensions.SafeDestroyTrigger(hit);
        var killer = GetKillingUnit();
        var winner = (_challenger != null && GetUnitState(_challenger, UNIT_STATE_LIFE) > 0.405f) ? _challenger : killer;
        if (winner != null && GetUnitTypeId(winner) != 0 && GetUnitState(winner, UNIT_STATE_LIFE) > 0.405f)
        {
          // Personal arena glory reward (separate from faction-wide quest progress)
          BlzSetUnitBaseDamage(winner, BlzGetUnitBaseDamage(winner, 0) + 10, 0);
          var wMax = BlzGetUnitMaxHP(winner) + 100;
          BlzSetUnitMaxHP(winner, wMax);
          SetUnitState(winner, UNIT_STATE_LIFE, GetUnitState(winner, UNIT_STATE_LIFE) + 100f);
          DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\Other\Levelup\Levelupcaster.mdx", winner, "origin"));
          var wp = GetOwningPlayer(winner);
          DisplayTimedTextToPlayer(wp, 0, 0, 10f,
            "|cffffcc00Arena Victory!|r " + GetUnitName(winner) + " grows stronger (+10 damage, +100 max HP)!");
        }

        _champion = null;
        _challenger = null;
        _respawns++;
        var wait = CreateTimer();
        TimerStart(wait, RespawnSeconds, false, () =>
        {
          DestroyTimer(wait);
          AiApi.Safe("arena respawn", SpawnChampion);
        });
      }));
    }

    private static bool IsEligibleUnit(unit u)
    {
      return u != _champion
             && GetUnitTypeId(u) != 0
             && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
             && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
             && !IsUnitType(u, UNIT_TYPE_SUMMONED)
             && !IsUnitType(u, UNIT_TYPE_FLYING)
             && !IsUnitIllusion(u)
             && !BlzIsUnitInvulnerable(u)
             && GetUnitAbilityLevel(u, LocustAbility) == 0
             && GetUnitMoveSpeed(u) > 1f
             && GetPlayerId(GetOwningPlayer(u)) < 24;
    }

    private static bool InZone(float ux, float uy)
    {
      return ux >= ZoneMinX && ux <= ZoneMaxX && uy >= ZoneMinY && uy <= ZoneMaxY;
    }

    private static readonly float[] ExitYOffsets = { 0f, 96f, -96f, 192f, -192f };

    private static void FindWalkablePushPoint(out float outX, out float outY)
    {
      for (var step = 0; step < 3; step++)
      {
        var nx = PushExitX + step * 96f;
        for (var i = 0; i < ExitYOffsets.Length; i++)
        {
          var ny = FallbackExitY + ExitYOffsets[i];
          if (!IsTerrainPathable(nx, ny, PATHING_TYPE_WALKABILITY))
          {
            outX = nx;
            outY = ny;
            return;
          }
        }
      }

      outX = FallbackExitX;
      outY = FallbackExitY;
    }

    private static void OnTick()
    {
      _clock += Tick;

      // Lazily prune expired cooldown entries
      if (_pushUntil.Count > 32)
      {
        _stale.Clear();
        foreach (var kv in _pushUntil)
        {
          if (_clock >= kv.Value || GetUnitTypeId(kv.Key) == 0)
          {
            _stale.Add(kv.Key);
          }
        }

        for (var i = 0; i < _stale.Count; i++)
        {
          _pushUntil.Remove(_stale[i]);
        }
      }

      // If champion is dead / respawning, nobody is dueling and no units are pushed
      var champAlive = _champion != null && GetUnitTypeId(_champion) != 0 && GetUnitState(_champion, UNIT_STATE_LIFE) > 0.405f;
      if (!champAlive)
      {
        _challenger = null;
        return;
      }

      // the frenzy: below half his life, once per life
      if (!_frenzied && GetUnitState(_champion, UNIT_STATE_LIFE) < 0.5f * GetUnitState(_champion, UNIT_STATE_MAX_LIFE))
      {
        _frenzied = true;
        IssueTargetOrder(_champion, "bloodlust", _champion);
        DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\Orc\Bloodlust\BloodlustTarget.mdl", _champion, "overhead"));
      }

      // Clear active challenger if dead or left the zone
      if (_challenger != null && (!IsEligibleUnit(_challenger) || !InZone(GetUnitX(_challenger), GetUnitY(_challenger))))
      {
        _challenger = null;
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, (ZoneMinX + ZoneMaxX) / 2f, (ZoneMinY + ZoneMaxY) / 2f, ScanRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsEligibleUnit(u) || !InZone(GetUnitX(u), GetUnitY(u)))
        {
          continue;
        }

        if (_challenger == null)
        {
          _challenger = u;
          continue;
        }

        // C3: one against one -- everyone else goes out through the gap
        if (u != _challenger)
        {
          if (_pushUntil.TryGetValue(u, out var until) && _clock < until)
          {
            continue;
          }

          _pushUntil[u] = _clock + PushCooldown;
          FindWalkablePushPoint(out var nx, out var ny);
          AiApi.RecordArenaPush();
          SetUnitPosition(u, nx, ny);
        }
      }

      DestroyGroup(g);
    }
  }
}
