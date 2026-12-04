using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias
{
  /// <summary>
  /// §4.8 The Deadmines Arena: 1v1 fighting pit located in the NE dead-end chamber of the Deadmines,
  /// away from all control points and army transit routes, marked by a non-blocking visual fence ring.
  /// Neutral level-10 Pit Champion respawns 60s after death with cumulative +10 dmg and +100 HP.
  /// Surviving challengers earn personal permanent stat growth (+10 dmg, +100 HP).
  /// </summary>
  internal static class DeadminesArena
  {
    // Relocated to NE dead-end chamber: 100% walkable out to r=850, ~3000+ units from nearest CP and off all routes.
    internal const float ArenaX = -25450f;
    internal const float ArenaY = -24100f;
    private const float FallbackExitX = -26050f;
    private const float FallbackExitY = -24700f;
    private const float PitRadius = 350f;
    private const float LeaveRadius = 460f;
    private const float BufferRadius = 750f;
    private const float PushRadius = 850f;
    private const float PushCooldown = 2f;
    private const float RespawnSeconds = 60f;
    private const int FenceSegments = 20;
    private const string FenceModel = "Doodads\\Village\\Props\\Village_Fencelong\\Village_Fencelong.mdl";

    private static readonly int ChampionType = FourCC("OZp7");
    private static readonly int LocustAbility = FourCC("Aloc");
    private static readonly int[] ChampSkills = { FourCC("AOcr"), FourCC("AEev"), FourCC("AHbh"), FourCC("AOws") };
    private static readonly float[] SweepAngles = { 0f, 0.5236f, -0.5236f, 1.0472f, -1.0472f, 1.5708f, -1.5708f, 2.0944f, -2.0944f, 2.618f, -2.618f, 3.1416f };

    private static bool _started;
    private static unit _champion;
    private static unit _challenger;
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
      AddSpecialEffect("Doodads\\Cinematic\\GlowingRunes\\GlowingRunes4.mdl", ArenaX, ArenaY);
      SpawnFenceRing();
      SpawnChampion();

      AiApi.Every("deadmines arena", 0.5f, Tick);
    }

    // Non-blocking visual boundary around BufferRadius so players can see the pushout perimeter without pathing impact.
    private static void SpawnFenceRing()
    {
      const float twoPi = 6.2831853f;
      for (var i = 0; i < FenceSegments; i++)
      {
        var angle = twoPi * i / FenceSegments;
        var fx = ArenaX + Cos(angle) * BufferRadius;
        var fy = ArenaY + Sin(angle) * BufferRadius;
        if (IsTerrainPathable(fx, fy, PATHING_TYPE_WALKABILITY))
        {
          continue;
        }

        var eff = AddSpecialEffect(FenceModel, fx, fy);
        BlzSetSpecialEffectYaw(eff, angle + 1.5707963f);
        BlzSetSpecialEffectScale(eff, 0.9f);
      }
    }

    private static void SpawnChampion()
    {
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      _champion = CreateUnit(hostile, ChampionType, ArenaX, ArenaY, 270f);
      SetHeroLevel(_champion, 10, false);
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
        DestroyTrigger(death);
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

    private static void FindWalkablePushPoint(float dx, float dy, out float outX, out float outY)
    {
      var baseAngle = (dx * dx + dy * dy > 1f) ? Atan2(dy, dx) : Atan2(FallbackExitY - ArenaY, FallbackExitX - ArenaX);
      for (var i = 0; i < SweepAngles.Length; i++)
      {
        var a = baseAngle + SweepAngles[i];
        var nx = ArenaX + Cos(a) * PushRadius;
        var ny = ArenaY + Sin(a) * PushRadius;
        if (!IsTerrainPathable(nx, ny, PATHING_TYPE_WALKABILITY))
        {
          outX = nx;
          outY = ny;
          return;
        }
      }

      outX = FallbackExitX;
      outY = FallbackExitY;
    }

    private static void Tick()
    {
      _clock += 0.5f;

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

      // Clear active challenger if dead or left the pit
      if (_challenger != null)
      {
        var cdx = GetUnitX(_challenger) - ArenaX;
        var cdy = GetUnitY(_challenger) - ArenaY;
        if (!IsEligibleUnit(_challenger) || cdx * cdx + cdy * cdy > LeaveRadius * LeaveRadius)
        {
          _challenger = null;
        }
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, ArenaX, ArenaY, BufferRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsEligibleUnit(u))
        {
          continue;
        }

        var dx = GetUnitX(u) - ArenaX;
        var dy = GetUnitY(u) - ArenaY;
        var distSq = dx * dx + dy * dy;

        if (_challenger == null && distSq <= PitRadius * PitRadius)
        {
          _challenger = u;
          continue;
        }

        // Push additional entrants out of the buffer perimeter only while a real duel is in progress
        if (_challenger != null && u != _challenger)
        {
          if (_pushUntil.TryGetValue(u, out var until) && _clock < until)
          {
            continue;
          }

          _pushUntil[u] = _clock + PushCooldown;
          FindWalkablePushPoint(dx, dy, out var nx, out var ny);
          AiApi.RecordArenaPush();
          SetUnitPosition(u, nx, ny);
        }
      }

      DestroyGroup(g);
    }
  }
}
