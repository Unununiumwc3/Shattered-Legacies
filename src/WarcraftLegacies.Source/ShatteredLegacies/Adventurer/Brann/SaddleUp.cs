using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.0: F -- Saddle Up (BRANN_PLAN.md 9.2, 10.1: NOT a morph -- changes speed to 400 + attaches effect).
  // 3 s mount channel, then speed 400 until Brann attacks, casts or takes damage. 15 s cooldown after dismounting.
  internal static class SaddleUp
  {
    private static bool _channelling;
    private static float _channelStartX;
    private static float _channelStartY;
    private static float _cooldownUntil;
    private static effect _mountFx;
    private static trigger _attackTrig;

    internal static void Setup()
    {
      if (_attackTrig != null || AdventurerState.Owner == null)
      {
        return;
      }

      _attackTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_attackTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_ATTACKED, null);
      TriggerRegisterPlayerUnitEvent(_attackTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, null);
      TriggerAddAction(_attackTrig, () =>
      {
        var u = GetTriggerUnit();
        if (u != AdventurerState.Hero)
        {
          return;
        }

        var ord = GetIssuedOrderId();
        if (ord == OrderId("attack"))
        {
          Dismount();
        }
      });
    }

    internal static void Cast(unit hero)
    {
      if (hero == null || hero != AdventurerState.Hero)
      {
        return;
      }

      if (AdventurerState.InArenaOrDungeon)
      {
        if (AdventurerState.IsHuman)
        {
          DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 5, "|cffffcc00Cannot Saddle Up inside a dungeon or boss arena.|r");
        }

        return;
      }

      if (AdventurerState.Clock < _cooldownUntil)
      {
        if (AdventurerState.IsHuman)
        {
          var rem = R2I(_cooldownUntil - AdventurerState.Clock);
          DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 5, "|cffffcc00Saddle Up ready in " + I2S(rem) + " s.|r");
        }

        return;
      }

      if (AdventurerState.Mounted)
      {
        Dismount();
        return;
      }

      if (_channelling)
      {
        return;
      }

      _channelling = true;
      _channelStartX = GetUnitX(hero);
      _channelStartY = GetUnitY(hero);
      IssueImmediateOrder(hero, "stop");
      if (AdventurerState.IsHuman)
      {
        DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 4, "|cff66ccffMounting ram (3 s)...|r");
      }

      AdventurerUtil.After(AdventurerConfig.SaddleChannelSec, "brann saddle up", () =>
      {
        if (!_channelling || !AdventurerUtil.IsAlive(hero))
        {
          _channelling = false;
          return;
        }

        _channelling = false;
        if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), _channelStartX, _channelStartY) > 64f * 64f)
        {
          return;
        }

        AdventurerState.Mounted = true;
        SetUnitMoveSpeed(hero, AdventurerConfig.SaddleSpeed);
        if (_mountFx != null)
        {
          DestroyEffect(_mountFx);
        }

        _mountFx = AddSpecialEffectTarget("Abilities\\Spells\\Orc\\Bloodlust\\BloodlustTarget.mdl", hero, "origin");
        World.JournalJ1.NoteMounted();
      });
    }

    internal static void OnHeroDamaged()
    {
      if (_channelling)
      {
        _channelling = false;
      }

      if (AdventurerState.Mounted)
      {
        Dismount();
      }
    }

    internal static void Dismount()
    {
      _channelling = false;
      if (!AdventurerState.Mounted)
      {
        return;
      }

      AdventurerState.Mounted = false;
      _cooldownUntil = AdventurerState.Clock + AdventurerConfig.SaddleCooldownSec;
      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero))
      {
        SetUnitMoveSpeed(hero, GetUnitDefaultMoveSpeed(hero));
      }

      if (_mountFx != null)
      {
        DestroyEffect(_mountFx);
        _mountFx = null;
      }
    }
  }
}
