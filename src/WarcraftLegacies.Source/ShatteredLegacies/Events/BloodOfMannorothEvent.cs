using MacroTools.Factions;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives;
using WarcraftLegacies.Source.Objectives.QuestBased;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N21): Fel Horde quests at the Fountain of Blood (-10816, 2688):
  ///   1. Drink the Blood of Mannoroth -> researches RZo4 (+4 flat damage via ratx across all Fel Horde units/heroes).
  ///   2. Revive Mannoroth (3-minute hero channel at the Fountain; retryable, no enemy reward for interrupting) ->
  ///      revives preplaced Mannoroth (Nman) at 1.5x scale (1.8) with Aura of the Destroyer (AZd0, 4000 AoE Command Aura)
  ///      and grants limit 1 so he can revive at the Fel Horde Altar of Domination (o02V).
  /// </summary>
  internal static class BloodOfMannorothEvent
  {
    internal const float FountainX = -10816f;
    internal const float FountainY = 2688f;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("blood of mannoroth setup", () =>
        {
          // 0.83.1 (maintainer): the corrupted well is Neutral Hostile (it was Neutral Passive); its ability AZo2
          // (content_0831.py) says what it does
          var fountain = AllLegends.Neutral.FountainOfBlood?.Unit;
          if (fountain != null && GetOwningPlayer(fountain) == Player(PLAYER_NEUTRAL_PASSIVE))
          {
            SetUnitOwner(fountain, Player(PLAYER_NEUTRAL_AGGRESSIVE), true);
          }

          if (FactionManager.TryGetFactionByName("Fel Horde", out var fel))
          {
            var drink = fel.AddQuest(new QuestBloodOfMannoroth());
            fel.AddQuest(new QuestReviveMannoroth(drink));
          }
        });
      });
    }

    internal static unit FindLivingHeroNear(player p, float x, float y, float radius)
    {
      if (p == null)
      {
        return null;
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit found = null;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (found == null && GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO)
            && !IsUnitIllusion(u) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          found = u;
        }
      }

      DestroyGroup(g);
      return found;
    }

    internal static void ReviveMannorothFor(Faction felHorde)
    {
      var p = felHorde?.Player;
      if (p == null)
      {
        return;
      }

      felHorde.ModObjectLimit(UNIT_NMAN_MANNOROTH_THE_DESTROYER_WARSONG_BLOODPACT, 1);

      unit nman = null;
      if (AllPreplacedWidgets.Units.TryGetAll(UNIT_NMAN_MANNOROTH_THE_DESTROYER_WARSONG_BLOODPACT, out var all)
          && all.Count > 0)
      {
        nman = all[0];
      }

      // 0.83.1 (maintainer's playtest: the channel completed, no Mannoroth): WL's Break the Blood Pact hides the
      // preplaced Mannoroth and stuns him with BlzPauseUnitEx (a counter PauseUnit does not undo) -- he was handed
      // over hidden-then-shown but still stunned. Release that pause; a dead one (a Neutral hero ReviveHero may
      // refuse) is replaced by a new Mannoroth.
      if (nman != null && GetUnitTypeId(nman) != 0 && GetUnitState(nman, UNIT_STATE_LIFE) > 0.405f)
      {
        if (IsUnitHidden(nman))
        {
          BlzPauseUnitEx(nman, false);
        }

        SetUnitOwner(nman, p, true);
        ShowUnit(nman, true);
        PauseUnit(nman, false);
        SetUnitInvulnerable(nman, false);
        SetUnitPosition(nman, FountainX, FountainY - 180f);
        SetUnitState(nman, UNIT_STATE_LIFE, GetUnitState(nman, UNIT_STATE_MAX_LIFE));
        SetUnitState(nman, UNIT_STATE_MANA, GetUnitState(nman, UNIT_STATE_MAX_MANA));
        IssueImmediateOrder(nman, "stop");
      }
      else
      {
        if (nman != null && GetUnitTypeId(nman) != 0)
        {
          RemoveUnit(nman);
        }

        nman = CreateUnit(p, UNIT_NMAN_MANNOROTH_THE_DESTROYER_WARSONG_BLOODPACT, FountainX, FountainY - 180f, 270f);
      }

      if (GetHeroLevel(nman) < 10)
      {
        SetHeroLevel(nman, 10, false);
      }

      SetUnitScale(nman, 1.8f, 1.8f, 1.8f); // 1.5x of 1.2 base scale
      if (GetUnitAbilityLevel(nman, Objects0840.AuraOfTheDestroyer) == 0)
      {
        UnitAddAbility(nman, Objects0840.AuraOfTheDestroyer);
        UnitMakeAbilityPermanent(nman, true, Objects0840.AuraOfTheDestroyer);
      }

      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Doom\\DoomDeath.mdl", FountainX, FountainY - 180f));
      PingMinimap(FountainX, FountainY, 6f);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
          "|cffff3300MANNOROTH THE DESTROYER RISES!|r Reborn from the Fountain of Blood, the Pit Lord leads the Fel Horde with his Aura of the Destroyer!");
      }

      AiApi.LogPin("Blood of Mannoroth: Mannoroth revived for Fel Horde (P" + I2S(GetPlayerId(p)) + ")");
    }
  }

  internal sealed class QuestBloodOfMannoroth : QuestData
  {
    internal QuestBloodOfMannoroth() : base("The Blood of Mannoroth",
      "The Fountain of Blood still pulses in the depths of Ashenvale. Bring any Fel Horde hero to drink from the "
      + "cursed spring and infuse your entire horde with demonic fury.",
      @"ReplaceableTextures\CommandButtons\BTNPitLord.blp")
    {
      AddObjective(new ObjectiveDrinkBlood());
    }

    protected override string RewardDescription =>
      "All Fel Horde units and heroes permanently gain +4 attack damage (Blood of Mannoroth)";

    protected override void OnComplete(Faction completingFaction)
    {
      var p = completingFaction.Player;
      if (p == null)
      {
        return;
      }

      SetPlayerTechResearched(p, Objects0840.BloodOfMannoroth, 1);
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Human\\HumanLargeDeathExplode\\HumanLargeDeathExplode.mdl",
        BloodOfMannorothEvent.FountainX, BloodOfMannorothEvent.FountainY));
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 16f,
          "|cffff3300The Fel Horde drinks the Blood of Mannoroth!|r Every Fel Horde warrior gains +4 attack damage.");
      }

      AiApi.LogPin("Blood of Mannoroth: Fel Horde drank at Fountain of Blood (+4 damage RZo4)");
    }

    private sealed class ObjectiveDrinkBlood : Objective, IObjectiveVisit
    {
      private readonly rect _rect;

      public rect VisitRect => _rect;
      public MacroTools.Legends.Legend VisitLegend => null;
      public int VisitUnitType => 0;
      public int VisitMinLevel => 0;
      public bool VisitHeroOnly => true;

      internal ObjectiveDrinkBlood()
      {
        SetDescription("Bring any Fel Horde hero to the Fountain of Blood in Ashenvale");
        Position = new Point(BloodOfMannorothEvent.FountainX, BloodOfMannorothEvent.FountainY);
        DisplaysPosition = true;
        _rect = Rect(BloodOfMannorothEvent.FountainX - 250f, BloodOfMannorothEvent.FountainY - 250f,
          BloodOfMannorothEvent.FountainX + 250f, BloodOfMannorothEvent.FountainY + 250f);
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat poll = null;
        poll = AiApi.Every("drink blood of mannoroth", 1.5f, () =>
        {
          var p = faction.Player;
          if (Progress == QuestProgress.Complete || p == null)
          {
            poll.Stop();
            return;
          }

          if (BloodOfMannorothEvent.FindLivingHeroNear(p, BloodOfMannorothEvent.FountainX, BloodOfMannorothEvent.FountainY, 400f) != null)
          {
            Progress = QuestProgress.Complete;
            poll.Stop();
          }
        });
      }
    }
  }

  internal sealed class QuestReviveMannoroth : QuestData
  {
    internal QuestReviveMannoroth(QuestData drinkQuest) : base("Awaken the Destroyer",
      "With Mannoroth's blood coursing through your warriors, a Fel Horde hero may channel a dark ritual at the "
      + "Fountain of Blood for three minutes to bind Mannoroth's soul back to flesh.",
      @"ReplaceableTextures\CommandButtons\BTNPitLord.blp")
    {
      Global = true;
      AddObjective(new ObjectiveQuestComplete(drinkQuest));
      AddObjective(new ObjectiveChannelFountain(drinkQuest));
    }

    protected override string RewardDescription =>
      "Mannoroth the Destroyer rises at 1.5x size with Aura of the Destroyer (+15% melee & ranged damage in 4000 range) "
      + "and can be revived at your Altar of Domination if slain";

    protected override void OnComplete(Faction completingFaction)
    {
      BloodOfMannorothEvent.ReviveMannorothFor(completingFaction);
    }

    private sealed class ObjectiveChannelFountain : Objective, IObjectiveVisit
    {
      private const float Radius = 360f;
      private const int Needed = 180;

      private readonly QuestData _drink;
      private readonly rect _rect;
      private int _held;
      private effect _fx;
      private lightning _beam;
      private texttag _tag;
      private unit _channeler;

      public rect VisitRect => _rect;
      public MacroTools.Legends.Legend VisitLegend => null;
      public int VisitUnitType => 0;
      public int VisitMinLevel => 0;
      public bool VisitHeroOnly => true;

      internal ObjectiveChannelFountain(QuestData drink)
      {
        _drink = drink;
        SetDescription("Channel at the Fountain of Blood with any Fel Horde hero for 3 minutes (0/180s)");
        Position = new Point(BloodOfMannorothEvent.FountainX, BloodOfMannorothEvent.FountainY);
        DisplaysPosition = true;
        _rect = Rect(BloodOfMannorothEvent.FountainX - 200f, BloodOfMannorothEvent.FountainY - 200f,
          BloodOfMannorothEvent.FountainX + 200f, BloodOfMannorothEvent.FountainY + 200f);
      }

      private void ClearVisuals()
      {
        if (_fx != null) { DestroyEffect(_fx); _fx = null; }
        if (_beam != null) { DestroyLightning(_beam); _beam = null; }
        if (_tag != null) { DestroyTextTag(_tag); _tag = null; }
        _channeler = null;
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat poll = null;
        poll = AiApi.Every("revive mannoroth channel", 1f, () =>
        {
          var p = faction.Player;
          if (Progress == QuestProgress.Complete || p == null)
          {
            ClearVisuals();
            poll.Stop();
            return;
          }

          if (_drink.Progress != QuestProgress.Complete)
          {
            return;
          }

          var hero = BloodOfMannorothEvent.FindLivingHeroNear(p, BloodOfMannorothEvent.FountainX, BloodOfMannorothEvent.FountainY, Radius);
          if (hero == null)
          {
            if (_held > 0)
            {
              _held = 0;
              SetDescription("Channel at the Fountain of Blood with any Fel Horde hero for 3 minutes (0/180s)");
            }

            ClearVisuals();
            return;
          }

          _held++;
          if (_fx == null || _channeler != hero)
          {
            ClearVisuals();
            _channeler = hero;
            _fx = AddSpecialEffectTarget("Abilities\\Spells\\Undead\\DarkSummoning\\DarkSummonTarget.mdl", hero, "origin");
            _beam = AddLightningEx("AFOD", true, GetUnitX(hero), GetUnitY(hero), 80f,
              BloodOfMannorothEvent.FountainX, BloodOfMannorothEvent.FountainY, 160f);
            SetUnitAnimation(hero, "channel");
          }
          else if (_beam != null)
          {
            MoveLightningEx(_beam, true, GetUnitX(hero), GetUnitY(hero), 80f,
              BloodOfMannorothEvent.FountainX, BloodOfMannorothEvent.FountainY, 160f);
          }

          if (_tag == null)
          {
            _tag = CreateTextTag();
            SetTextTagPermanent(_tag, true);
          }

          SetTextTagText(_tag, "|cffff4422Reviving Mannoroth: " + I2S(Needed - _held) + "s|r", 0.024f);
          SetTextTagPos(_tag, BloodOfMannorothEvent.FountainX - 110f, BloodOfMannorothEvent.FountainY + 100f, 140f);
          SetDescription("Channel at the Fountain of Blood with any Fel Horde hero for 3 minutes ({n}/180s)",
            ("{n}", I2S(_held > Needed ? Needed : _held)));

          if (_held >= Needed)
          {
            ClearVisuals();
            Progress = QuestProgress.Complete;
            poll.Stop();
          }
        });
      }
    }
  }
}
