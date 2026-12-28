using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.89.2 (N89, DESIGN.md 19.11):
  /// - Bot Archimonde: below 40% HP with nearby enemies, automatically recalls up to 48 Legion units beside him
  ///   (5 s warning, cliff-safe landing) every 4 minutes.
  /// - Human Legion: active Emergency Recall button on Archimonde (240 s CD) and Recall Legion button on the
  ///   Legion Stronghold (u00G, 180 s CD).
  /// </summary>
  internal static class ArchimondeRecallEvent
  {
    private const float BotThreshold = 0.40f;
    private const float BotCooldown = 240f;
    private const float EnemyRadius = 1500f;
    private const int MaxRecallUnits = 48;

    private static float _clock;
    private static float _botNextAt;

    internal static void Setup()
    {
      var trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(trig, Player(i), EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      }

      TriggerAddAction(trig, OnSpellEffect);
      AiApi.Every("archimonde recall", 2f, TickBot);
    }

    private static void OnSpellEffect()
    {
      var ab = GetSpellAbilityId();
      if (ab != Objects0893.ArchimondeRecall && ab != Objects0893.StrongholdRecall)
      {
        return;
      }

      AiApi.Safe("archimonde recall cast", () =>
      {
        var caster = GetTriggerUnit();
        var owner = GetOwningPlayer(caster);
        if (caster == null || owner == null)
        {
          return;
        }

        var isArchi = ab == Objects0893.ArchimondeRecall;
        var text = isArchi
          ? "|cffff4422Archimonde|r |cffffcc00summons the Burning Legion|r to his side!"
          : "|cffff4422The Burning Legion|r |cffffcc00recalls its armies|r to defend the Legion Stronghold!";
        var n = AiApi.RecallArmyToUnit(owner, caster, MaxRecallUnits, false, text);
        if (n == 0)
        {
          DisplayTimedTextToPlayer(owner, 0, 0, 8f,
            "|cffffcc00No distant Legion troops were available to recall.|r");
        }
      });
    }

    private static void TickBot()
    {
      _clock += 2f;
      if (_clock < _botNextAt)
      {
        return;
      }

      var archi = AllLegends.Legion?.Archimonde?.Unit;
      if (archi == null || GetUnitTypeId(archi) == 0 || IsUnitHidden(archi))
      {
        return;
      }

      var life = GetUnitState(archi, UNIT_STATE_LIFE);
      var max = GetUnitState(archi, UNIT_STATE_MAX_LIFE);
      if (life <= 0.405f || max <= 0f || life >= max * BotThreshold)
      {
        return;
      }

      var owner = GetOwningPlayer(archi);
      if (owner == null || !AiApi.IsBot(owner))
      {
        return;
      }

      if (!HasNearbyEnemy(owner, GetUnitX(archi), GetUnitY(archi)))
      {
        return;
      }

      var moved = AiApi.RecallArmyToUnit(owner, archi, MaxRecallUnits, true,
        "|cffff4422Archimonde|r |cffffcc00summons the Burning Legion|r to his side!");
      if (moved > 0)
      {
        _botNextAt = _clock + BotCooldown;
      }
    }

    private static bool HasNearbyEnemy(player p, float x, float y)
    {
      var found = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, EnemyRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var o = GetOwningPlayer(u);
        if (o != null && GetPlayerId(o) < 24 && IsPlayerEnemy(o, p))
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }
  }
}
