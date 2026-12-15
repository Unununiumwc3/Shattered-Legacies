using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.GameLogic;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals;
using WCSharp.Events;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.84.0 (N65): Ethereals' Aeris Trading Post (nZa4) and Netherstorm Void Rift (nZa3) are live from map start.
  // Any faction with a level-12 hero can unlock and shatter the Void Rift to summon Dimensius the All-Devouring
  // (Yogg-Saron-tier raid boss, drops Heart of Dimensius IZc0). Once Dimensius falls, whoever holds Halaa and sends
  // a hero to Aeris Landing wins The Consortium's Contract -- raidable crystal caravans running to Halaa & Shattrath
  // until Fel Horde falls and the Ethereals take over the hub.
  internal static class ConsortiumContractEvent
  {
    internal const float BossX = 1900f;
    internal const float BossY = -21200f;

    internal static bool DimensiusSpawned;
    internal static bool DimensiusSlain;
    internal static unit DimensiusUnit;

    private static readonly List<Objective> DeathObjectives = new();
    private static unit _tradingPost;
    private static unit _voidRift;
    private static bool _contractClaimed;
    private static ObjectiveAt _contractObj;
    private static AiRepeat _contractWatch;
    private static player _botGuided;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("consortium contract setup", Init);
      });
    }

    internal static void RegisterDeathObjective(Objective obj)
    {
      if (DimensiusSlain)
      {
        obj.Progress = QuestProgress.Complete;
        return;
      }

      DeathObjectives.Add(obj);
    }

    internal static void RemoveTradingPost()
    {
      if (_tradingPost != null && GetUnitTypeId(_tradingPost) != 0)
      {
        RemoveUnit(_tradingPost);
        _tradingPost = null;
      }

      StopContractWatch();
    }

    private static void Init()
    {
      _tradingPost = CreateUnit(player.NeutralPassive, Objects084.AerisTradingPost,
        EtherealFallback.CampX, EtherealFallback.CampY, 270f);
      SetUnitInvulnerable(_tradingPost, true);

      _voidRift = CreateUnit(player.NeutralPassive, Objects084.VoidRift, BossX, BossY, 270f);
      _voidRift.MakeCapturable();
      SetUnitInvulnerable(_voidRift, true);

      SharedQuestRepository.RegisterQuest(new QuestVoidRift(_voidRift));

      _contractObj = new ObjectiveAt(
        "Slay Dimensius, hold Halaa, and bring a hero to the Aeris Trading Post",
        EtherealFallback.CampX, EtherealFallback.CampY);
      SharedQuestRepository.RegisterQuest(new QuestConsortiumContract(_contractObj));

      PlayerUnitEvents.Register(UnitEvent.SpellEffect, OnAwakenSpell, _voidRift);
      _contractWatch = AiApi.Every("consortium contract", 2f, TickContractWatch);
    }

    private static void OnAwakenSpell()
    {
      AiApi.Safe("awaken dimensius", SummonDimensius);
    }

    internal static void SummonDimensius()
    {
      if (DimensiusSpawned)
      {
        return;
      }

      DimensiusSpawned = true;
      if (_voidRift != null && GetUnitTypeId(_voidRift) != 0)
      {
        KillUnit(_voidRift);
      }

      DimensiusUnit = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), EtherealObjects.Dimensius, BossX, BossY, 270f);
      SetUnitVertexColor(DimensiusUnit, 150, 90, 255, 220);
      DestroyEffect(AddSpecialEffect(@"Abilities\Spells\NightElf\ManaBurn\ManaBurnTarget.mdl", BossX, BossY));

      var death = CreateTrigger();
      TriggerRegisterUnitEvent(death, DimensiusUnit, EVENT_UNIT_DEATH);
      TriggerAddAction(death, () => AiApi.Safe("dimensius death", OnDimensiusDeath));

      RosterSwap.Announce(
        "|cffaa88ffDimensius the All-Devouring tears into Netherstorm!|r Slay the Void Lord to claim the Heart of Dimensius and open the Consortium's Contract.");
      AiApi.LogPin("Dimensius summoned at Netherstorm Void Rift");
    }

    private static void OnDimensiusDeath()
    {
      if (DimensiusSlain)
      {
        return;
      }

      DimensiusSlain = true;
      if (DimensiusUnit != null)
      {
        CreateItem(EtherealObjects.HeartOfDimensius, GetUnitX(DimensiusUnit), GetUnitY(DimensiusUnit));
      }

      for (var i = 0; i < DeathObjectives.Count; i++)
      {
        DeathObjectives[i].Progress = QuestProgress.Complete;
      }

      DeathObjectives.Clear();

      if (!EtherealFallback.Active)
      {
        RosterSwap.Announce(
          "|cffaa88ffDimensius the All-Devouring has been slain!|r Hold Halaa and bring a hero to the Aeris Trading Post to claim the Consortium's Contract.");
      }

      AiApi.LogPin("Dimensius slain");
    }

    private static void TickContractWatch()
    {
      if (_contractClaimed || EtherealFallback.Active)
      {
        StopContractWatch();
        return;
      }

      if (!DimensiusSlain)
      {
        return;
      }

      var halaa = AiApi.SafeCp(UNIT_N0CV_HALAAR);
      var owner = halaa?.Owner;
      if (owner == null || GetPlayerId(owner) >= 24)
      {
        ClearBotGoal();
        return;
      }

      // Guide a bot holding Halaa to send a hero to Aeris Trading Post to sign the contract.
      if (AiApi.IsBot(owner) && _botGuided != owner)
      {
        ClearBotGoal();
        _botGuided = owner;
        AiApi.SetPointGoal(owner, "consortium_contract", AiApi.GoalHoldPoint,
          EtherealFallback.CampX, EtherealFallback.CampY, AiApi.PriorityHigh, 45f, 450f, false, true);
      }

      if (!HasHeroNear(owner, EtherealFallback.CampX, EtherealFallback.CampY, 650f))
      {
        return;
      }

      _contractClaimed = true;
      ClearBotGoal();
      StopContractWatch();
      _contractObj?.Complete();
      EtherealFallback.StartContractTrade(owner);

      var facName = owner.GetPlayerData().Faction?.Name ?? GetPlayerName(owner);
      RosterSwap.Announce(
        "|cffaa88ff" + facName + " has signed the Consortium's Contract!|r Raidable Ethereal caravans now run from Aeris Landing to Halaa and Shattrath while they hold Halaa.");
      AiApi.LogPin("Consortium's Contract claimed by P" + I2S(GetPlayerId(owner)) + " (" + facName + ")");
    }

    private static bool HasHeroNear(player p, float x, float y, float radius)
    {
      var found = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO) && UnitAlive(u))
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }

    private static void ClearBotGoal()
    {
      if (_botGuided != null)
      {
        AiApi.ClearGoal(_botGuided, "consortium_contract");
        _botGuided = null;
      }
    }

    private static void StopContractWatch()
    {
      ClearBotGoal();
      _contractWatch?.Stop();
      _contractWatch = null;
    }

    private sealed class QuestVoidRift : QuestData
    {
      private readonly unit _rift;
      private readonly ObjectiveHeroWithLevelInRect _heroInRect;

      internal QuestVoidRift(unit rift) : base("The Void Rift",
        "A volatile tear in Netherstorm pulses with the hunger of Dimensius the All-Devouring. Bring a level 12 hero to unlock the Void Rift and call forth the Void Lord.",
        @"ReplaceableTextures\CommandButtons\BTNEtherealFormOn.blp")
      {
        _rift = rift;
        var rect = new Rectangle(BossX - 550f, BossY - 550f, BossX + 550f, BossY + 550f);
        _heroInRect = new ObjectiveHeroWithLevelInRect(12, rect, "the Void Rift in Netherstorm");
        AddObjective(_heroInRect);
        IsFactionQuest = false;
      }

      protected override string RewardDescription =>
        "Take control of the Void Rift to awaken Dimensius the All-Devouring; slaying him drops the Heart of Dimensius and unlocks the Consortium's Contract";

      protected override void OnComplete(Faction completingFaction)
      {
        if (DimensiusSpawned || _rift == null || GetUnitTypeId(_rift) == 0)
        {
          return;
        }

        var owner = _heroInRect.CompletingUnit != null
          ? _heroInRect.CompletingUnit.Owner
          : completingFaction.Player;
        if (owner == null)
        {
          return;
        }

        _rift.SetOwner(owner);
        _rift.IsInvulnerable = false;

        if (AiApi.IsBot(owner))
        {
          IssueImmediateOrder(_rift, "selfdestruct");
        }
      }
    }

    private sealed class QuestConsortiumContract : QuestData
    {
      internal QuestConsortiumContract(ObjectiveAt obj) : base("The Consortium's Contract",
        "The Ethereal Consortium at Aeris Landing seeks a patron strong enough to break Dimensius and secure Halaa. Clear the Void Lord, hold Halaa, and send a hero to the Aeris Trading Post before Fel Horde falls.",
        @"ReplaceableTextures\CommandButtons\BTNTransmute.blp")
      {
        AddObjective(obj);
        IsFactionQuest = false;
      }

      protected override string RewardDescription =>
        "Operate the Consortium's raidable crystal caravans from Aeris Landing to Halaa and Shattrath while you hold Halaa (until the Ethereals arrive)";
    }
  }
}
