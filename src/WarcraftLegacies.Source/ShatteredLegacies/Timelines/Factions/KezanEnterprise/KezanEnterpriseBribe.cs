using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise
{
  /// <summary>
  /// 0.83.0 (N15): Kezan Enterprise hero ability "Bribe" (AZq7, Faerie Fire base).
  /// Pays 10x the target enemy non-hero/non-structure/non-summon/non-illusion unit's gold cost to buy it permanently.
  /// Dynamically added to Katherine Proudmoore (H05L) while owned by Kezan so Kul Tiras is unaffected.
  /// 0.83.1: demi-heroes and tax mules cannot be bribed.
  /// </summary>
  internal static class KezanEnterpriseBribe
  {
    internal static int BribeAbility = FourCC("AZq7");
    private const int CostMultiplier = 10;
    private const float NoticeCooldown = 6f;

    private static player _owner;
    private static bool _started;
    private static float _lastNotice;

    internal static void Start(player kezan)
    {
      _owner = kezan;
      GrantToKatherine(kezan);

      if (_started)
      {
        return;
      }

      _started = true;

      // Re-grant to Katherine if revived under Kezan (and turn autocast on for bot Kezan)
      var revTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(revTrig, kezan, EVENT_PLAYER_HERO_REVIVE_FINISH, null);
      TriggerRegisterPlayerUnitEvent(revTrig, kezan, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerAddAction(revTrig, () =>
      {
        var u = GetRevivingUnit();
        if (u == null) u = GetTrainedUnit();
        if (u == null || GetOwningPlayer(u) != _owner)
        {
          return;
        }

        if (GetUnitTypeId(u) == UNIT_H05L_LADY_OF_HOUSE_PROUDMOORE_KULTIRAS)
        {
          EnsureBribe(u, AiApi.IsBot(_owner));
        }
        else if (AiApi.IsBot(_owner) && GetUnitAbilityLevel(u, BribeAbility) > 0)
        {
          IssueImmediateOrder(u, "faeriefireon");
        }
      });

      // Validate on SPELL_CHANNEL: stop invalid or unaffordable casts before cooldown is spent
      var chanTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(chanTrig, kezan, EVENT_PLAYER_UNIT_SPELL_CHANNEL, null);
      TriggerAddAction(chanTrig, OnChannel);

      // Execute purchase on SPELL_EFFECT
      var effTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(effTrig, kezan, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      TriggerAddAction(effTrig, OnEffect);
    }

    private static void GrantToKatherine(player kezan)
    {
      var bot = AiApi.IsBot(kezan);
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, kezan, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == UNIT_H05L_LADY_OF_HOUSE_PROUDMOORE_KULTIRAS)
        {
          EnsureBribe(u, bot);
        }
        else if (bot && GetUnitAbilityLevel(u, BribeAbility) > 0)
        {
          IssueImmediateOrder(u, "faeriefireon");
        }
      }

      DestroyGroup(g);
    }

    private static void EnsureBribe(unit hero, bool autocast)
    {
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      if (GetUnitAbilityLevel(hero, BribeAbility) == 0)
      {
        UnitAddAbility(hero, BribeAbility);
        UnitMakeAbilityPermanent(hero, true, BribeAbility);
      }

      if (autocast)
      {
        IssueImmediateOrder(hero, "faeriefireon");
      }
    }

    private static int PriceOf(unit target, player owner)
    {
      if (target == null || GetUnitTypeId(target) == 0 || GetUnitState(target, UNIT_STATE_LIFE) <= 0.405f)
      {
        return -1;
      }

      if (!IsUnitEnemy(target, owner)
          || IsUnitType(target, UNIT_TYPE_HERO)
          || IsUnitType(target, UNIT_TYPE_STRUCTURE)
          || IsUnitType(target, UNIT_TYPE_SUMMONED)
          || IsUnitIllusion(target))
      {
        return -1;
      }

      if (IsProtected(target))
      {
        return -1;
      }

      var baseCost = GetUnitGoldCost(GetUnitTypeId(target));
      return baseCost > 0 ? baseCost * CostMultiplier : -1;
    }

    // 0.83.1 (maintainer): no demi-heroes (Kazzak, Xavius, Turalyon, Sapphiron -- any unit its owner may have only one
    // of and that costs no food) and no tax mules (the Great Alliance's convoys and the replacement mules)
    private static readonly int[] Unbribable =
    {
      FourCC("n05T"), FourCC("nZq0"), FourCC("hZd0"), UNIT_UBDD_SAPPHIRON_SCOURGE_DEMI, UNIT_UBDR_SAPPHIRON_CREEP,
      FourCC("nZg0"), FourCC("nZu0"),
    };

    private static bool IsProtected(unit target)
    {
      var t = GetUnitTypeId(target);
      for (var i = 0; i < Unbribable.Length; i++)
      {
        if (Unbribable[i] == t)
        {
          return true;
        }
      }

      var owner = GetOwningPlayer(target);
      if (GetFoodUsed(t) == 0 && GetPlayerId(owner) < 24 && owner.GetPlayerData().GetObjectLimit(t) == 1)
      {
        return true; // a demi-hero of a faction
      }

      return false;
    }

    private static void OnChannel()
    {
      if (GetSpellAbilityId() != BribeAbility)
      {
        return;
      }

      var caster = GetTriggerUnit();
      var target = GetSpellTargetUnit();
      var owner = GetOwningPlayer(caster);
      var price = PriceOf(target, owner);
      if (price <= 0)
      {
        IssueImmediateOrder(caster, "stop");
        Notify(owner, "|cffffcc00Bribe:|r Only non-hero, non-summoned enemy units with a gold cost can be bribed -- no demi-heroes or tax mules.");
        return;
      }

      var gold = GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < price)
      {
        IssueImmediateOrder(caster, "stop");
        // Turn off autocast when broke so the hero does not stutter instead of attacking
        IssueImmediateOrder(caster, "faeriefireoff");
        Notify(owner, "|cffffcc00Bribe:|r Need " + I2S(price) + " gold (have " + I2S(gold) + ") -- autocast turned off.");
      }
    }

    private static void OnEffect()
    {
      if (GetSpellAbilityId() != BribeAbility)
      {
        return;
      }

      var caster = GetTriggerUnit();
      var target = GetSpellTargetUnit();
      var owner = GetOwningPlayer(caster);
      var price = PriceOf(target, owner);
      if (price <= 0)
      {
        return;
      }

      var gold = GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < price)
      {
        return;
      }

      SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD, gold - price);
      SetUnitOwner(target, owner, true);
      IssueImmediateOrder(target, "stop");

      var x = GetUnitX(target);
      var y = GetUnitY(target);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Transmute\\PileofGold.mdl", x, y));

      var tt = CreateTextTag();
      SetTextTagText(tt, "|cffffcc00-" + I2S(price) + "g|r", 0.024f);
      SetTextTagPos(tt, x - 20f, y, 50f);
      SetTextTagVelocity(tt, 0f, 0.03f);
      SetTextTagPermanent(tt, false);
      SetTextTagLifespan(tt, 2.0f);
      SetTextTagFadepoint(tt, 1.2f);
    }

    private static void Notify(player owner, string msg)
    {
      if (AiApi.IsBot(owner))
      {
        return;
      }

      var now = GameTimeManager.Turn * 60f + (60f - GameTimeManager.TurnTimeRemaining);
      if (now - _lastNotice < NoticeCooldown)
      {
        return;
      }

      _lastNotice = now;
      DisplayTimedTextToPlayer(owner, 0, 0, 5f, msg);
    }
  }
}
