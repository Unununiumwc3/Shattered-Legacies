using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.5: Satchel [V] -- Feign Death.
  // Brann drops onto the floor in his "death" animation (immovable, attack-locked, invulnerable, drops nearby aggro)
  // for up to 15 seconds so he can hide from pursuing armies. Press Stop or Feign Death again (after 1.5 s) to stand up.
  internal static class FeignDeath
  {
    internal const float MaxDurationSec = 15f;
    private const float EarlyWakeMinSec = 1.5f;
    private const float AggroDropRadius = 900f;

    internal static bool Active;
    private static float _elapsed;
    private static float _savedPropWindow;
    private static float _savedMoveSpeed;
    private static int _abunId;
    private static AiRepeat _tickTask;
    private static trigger _orderTrig;

    internal static void Toggle(unit hero)
    {
      if (hero == null || hero != AdventurerState.Hero || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (Active)
      {
        if (_elapsed >= EarlyWakeMinSec)
        {
          Wake(hero, false);
        }

        return;
      }

      if (BossFrame.IsInAnyBossArena(GetUnitX(hero), GetUnitY(hero)))
      {
        AdventurerUtil.FloatError(hero, "Cannot Feign Death in a boss arena");
        AdventurerUtil.Defer("brann feign refund", () =>
        {
          if (AdventurerUtil.IsAlive(hero))
          {
            BlzEndUnitAbilityCooldown(hero, AdventurerConfig.FeignDeathAbilId);
          }
        });
        return;
      }

      Start(hero);
    }

    private static void Start(unit hero)
    {
      if (_abunId == 0)
      {
        _abunId = FourCC("Abun");
      }

      SaddleUp.DismountWithoutCooldown();
      Active = true;
      _elapsed = 0f;
      _savedPropWindow = GetUnitDefaultPropWindow(hero);
      _savedMoveSpeed = GetUnitMoveSpeed(hero);
      if (_savedMoveSpeed < 100f)
      {
        _savedMoveSpeed = AdventurerConfig.BaseSpeed;
      }

      IssueImmediateOrder(hero, "stop");
      SetUnitPropWindow(hero, 0f);
      SetUnitMoveSpeed(hero, 0f);
      UnitAddAbility(hero, _abunId);
      SetUnitInvulnerable(hero, true);
      SetUnitVertexColor(hero, 185, 180, 175, 215);
      SetUnitAnimation(hero, "death");
      QueueUnitAnimation(hero, "death");
      DropNearbyAggro(hero);

      AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Feign Death! (Press Stop to stand up)", 200, 215, 235, 2.2f);
      Tell.NoteBrann("Feigning death for up to 15 s (immovable & invulnerable). Issue Stop after 1.5 s to stand up.");

      if (_orderTrig == null)
      {
        _orderTrig = CreateTrigger();
        TriggerRegisterUnitEvent(_orderTrig, hero, EVENT_UNIT_ISSUED_ORDER);
        TriggerAddAction(_orderTrig, () => AiApi.Safe("brann feign order", () =>
        {
          if (!Active || _elapsed < EarlyWakeMinSec)
          {
            return;
          }

          var ord = GetIssuedOrderId();
          if (ord == OrderId("stop") || ord == OrderId("holdposition"))
          {
            Wake(AdventurerState.Hero, false);
          }
        }));
      }

      _tickTask?.Stop();
      _tickTask = AiApi.Every("brann feign death", 0.5f, () =>
      {
        if (!Active)
        {
          _tickTask?.Stop();
          _tickTask = null;
          return;
        }

        var h = AdventurerState.Hero;
        if (!AdventurerUtil.IsAlive(h))
        {
          Wake(h, true);
          return;
        }

        _elapsed += 0.5f;
        if (_elapsed >= MaxDurationSec)
        {
          Wake(h, false);
          return;
        }

        SetUnitMoveSpeed(h, 0f);
        SetUnitPropWindow(h, 0f);
      });
    }

    internal static void Wake(unit hero, bool silent)
    {
      if (!Active)
      {
        return;
      }

      Active = false;
      _tickTask?.Stop();
      _tickTask = null;

      if (hero != null && GetUnitTypeId(hero) != 0)
      {
        if (_abunId != 0)
        {
          UnitRemoveAbility(hero, _abunId);
        }

        SetUnitInvulnerable(hero, false);
        SetUnitPropWindow(hero, _savedPropWindow > 0f ? _savedPropWindow : GetUnitDefaultPropWindow(hero));
        SetUnitMoveSpeed(hero, _savedMoveSpeed > 100f ? _savedMoveSpeed : GetUnitDefaultMoveSpeed(hero));
        SetUnitVertexColor(hero, 255, 255, 255, 255);
        SetUnitAnimation(hero, "stand");
        if (!silent && AdventurerUtil.IsAlive(hero))
        {
          AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Back on his feet!", 220, 240, 160, 1.8f);
        }
      }
    }

    internal static void StopAll()
    {
      Wake(AdventurerState.Hero, true);
      if (_orderTrig != null)
      {
        DestroyTrigger(_orderTrig);
        _orderTrig = null;
      }
    }

    private static void DropNearbyAggro(unit hero)
    {
      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, hx, hy, AggroDropRadius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && IsUnitEnemy(u, AdventurerState.Owner) && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          IssueImmediateOrder(u, "stop");
        }
      }

      DestroyGroup(g);
    }
  }
}
