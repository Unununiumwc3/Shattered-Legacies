using MacroTools.Extensions;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals
{
  /// <summary>
  /// 0.83.0 (N13): Ethereal Soul-Trader passive ("Soul Ledger") + permanent cosmetic Ethereal translucency
  /// on all trained/summoned Ethereal units.
  /// </summary>
  internal static class EtherealSoulTrader
  {
    private const float BountyRadius = 700f;
    private const int UnitGold = 10;
    private const int HeroGold = 50;

    internal static bool LedgerCompleted;
    private static player _owner;
    private static bool _started;

    internal static void ApplyTint(unit u)
    {
      if (u != null && GetUnitTypeId(u) != 0)
      {
        SetUnitVertexColor(u, 170, 140, 255, 135);
      }
    }

    internal static void Start(player ethereals)
    {
      _owner = ethereals;
      if (_started)
      {
        return;
      }

      _started = true;

      // Apply cosmetic Ethereal tint to every unit trained, summoned, or revived by the Ethereals
      var tintTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(tintTrig, ethereals, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerRegisterPlayerUnitEvent(tintTrig, ethereals, EVENT_PLAYER_UNIT_SUMMON, null);
      TriggerRegisterPlayerUnitEvent(tintTrig, ethereals, EVENT_PLAYER_HERO_REVIVE_FINISH, null);
      TriggerAddAction(tintTrig, () =>
      {
        var u = GetTrainedUnit();
        if (u == null) u = GetSummonedUnit();
        if (u == null) u = GetRevivingUnit();
        ApplyTint(u);
      });

      // Soul Ledger: enemy non-summoned deaths within 700 of a living Soul-Trader award gold
      var deathTrig = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(deathTrig, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(deathTrig, () =>
      {
        if (_owner == null || _owner.GetPlayerData().Faction?.Name != EtherealFaction.FactionName)
        {
          return;
        }

        var dead = GetTriggerUnit();
        if (dead == null || IsUnitType(dead, UNIT_TYPE_STRUCTURE) || IsUnitType(dead, UNIT_TYPE_SUMMONED)
            || IsUnitIllusion(dead) || !IsUnitEnemy(dead, _owner))
        {
          return;
        }

        var x = GetUnitX(dead);
        var y = GetUnitY(dead);
        if (!HasSoulTraderNear(_owner, x, y))
        {
          return;
        }

        var baseGold = IsUnitType(dead, UNIT_TYPE_HERO) ? HeroGold : UnitGold;
        var gold = LedgerCompleted ? (baseGold * 12) / 10 : baseGold;
        SetPlayerState(_owner, PLAYER_STATE_RESOURCE_GOLD,
          GetPlayerState(_owner, PLAYER_STATE_RESOURCE_GOLD) + gold);
        FloatGold(x, y, gold);
      });
    }

    private static bool HasSoulTraderNear(player owner, float x, float y)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, BountyRadius, null);
      var found = false;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == owner
            && GetUnitTypeId(u) == EtherealObjects.SoulTrader
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }

    private static void FloatGold(float x, float y, int gold)
    {
      var tt = CreateTextTag();
      SetTextTagText(tt, "|cffffcc00+" + I2S(gold) + "g|r", 0.022f);
      SetTextTagPos(tt, x - 16f, y, 40f);
      SetTextTagVelocity(tt, 0f, 0.03f);
      SetTextTagPermanent(tt, false);
      SetTextTagLifespan(tt, 1.8f);
      SetTextTagFadepoint(tt, 1.0f);
    }
  }
}
