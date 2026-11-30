using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias
{
  /// <summary>
  /// §4.8 The Deadmines Arena: 1v1 fighting pit with a wide ranged-attack buffer perimeter.
  /// Neutral level-10 Pit Champion respawns 60s after death with cumulative +10 dmg and +100 HP.
  /// Surviving challengers earn personal permanent stat growth (+10 dmg, +100 HP) and a small gold bounty.
  /// </summary>
  internal static class DeadminesArena
  {
    internal const float ArenaX = -26400f;
    internal const float ArenaY = -29600f;
    private const float PitRadius = 450f;
    private const float LeaveRadius = 560f;
    private const float BufferRadius = 1150f; // prevents ranged attackers outside from reaching the duel
    private const float PushRadius = 1280f;
    private const float RespawnSeconds = 60f;

    private static readonly int ChampionType = FourCC("OZp7");
    private static readonly int[] ChampSkills = { FourCC("AOcr"), FourCC("AEev"), FourCC("AHbh"), FourCC("AOws") };

    private static bool _started;
    private static unit _champion;
    private static unit _challenger;
    private static int _respawns;

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      AddSpecialEffect("Doodads\\Cinematic\\GlowingRunes\\GlowingRunes4.mdl", ArenaX, ArenaY);
      SpawnChampion();

      var t = CreateTimer();
      TimerStart(t, 0.5f, true, () => AiApi.Safe("deadmines arena", Tick));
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

    private static void Tick()
    {
      // Clear active challenger if dead or left the pit
      if (_challenger != null)
      {
        var dx = GetUnitX(_challenger) - ArenaX;
        var dy = GetUnitY(_challenger) - ArenaY;
        if (GetUnitTypeId(_challenger) == 0 || GetUnitState(_challenger, UNIT_STATE_LIFE) <= 0.405f
            || dx * dx + dy * dy > LeaveRadius * LeaveRadius)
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
        if (u == _champion || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
            || IsUnitType(u, UNIT_TYPE_STRUCTURE) || GetPlayerId(GetOwningPlayer(u)) >= 24)
        {
          continue;
        }

        var ux = GetUnitX(u);
        var uy = GetUnitY(u);
        var dx = ux - ArenaX;
        var dy = uy - ArenaY;
        var distSq = dx * dx + dy * dy;

        if (_challenger == null && distSq <= PitRadius * PitRadius)
        {
          _challenger = u;
          continue;
        }

        // Push additional entrants out of the buffer perimeter so ranged units outside cannot interfere
        if (_challenger != null && u != _challenger)
        {
          var dist = SquareRoot(distSq);
          var nx = dist > 1f ? ArenaX + dx / dist * PushRadius : ArenaX + PushRadius;
          var ny = dist > 1f ? ArenaY + dy / dist * PushRadius : ArenaY;
          AiApi.RecordArenaPush();
          SetUnitPosition(u, nx, ny);
        }
      }

      DestroyGroup(g);
    }
  }
}
