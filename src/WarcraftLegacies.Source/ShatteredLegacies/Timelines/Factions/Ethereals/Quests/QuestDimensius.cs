using MacroTools.Factions;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals.Quests
{
  /// <summary>
  /// 0.83.0 (N13): Neutral Hostile Void Lord boss Dimensius at (1900, -21200). Slaying him drops the Heart of
  /// Dimensius (IZc0), empowers Haramad & Ameer (+10 all stats), and awards +2500 gold.
  /// </summary>
  internal sealed class QuestDimensius : QuestData
  {
    private const float BossX = 1900f;
    private const float BossY = -21200f;
    private const int GoldReward = 2500;

    internal QuestDimensius() : base("Dimensius the All-Devouring",
      "The Void Lord that devoured K'aresh has manifested in the eastern reaches of Netherstorm. Destroy Dimensius "
      + "to avenge your homeworld and claim his volatile void core.",
      @"ReplaceableTextures\CommandButtons\BTNEtherealFormOn.blp")
    {
      Global = true;
      AddObjective(new ObjectiveSlayDimensius());
    }

    protected override string RewardDescription =>
      "Haramad and Ameer gain +10 to all attributes, Dimensius drops the Heart of Dimensius (+10 all stats, +4 armor), "
      + "and the Consortium claims 2500 gold";

    protected override void OnComplete(Faction completingFaction)
    {
      var p = completingFaction.Player;
      if (p == null)
      {
        return;
      }

      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD,
        GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + GoldReward);

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var id = GetUnitTypeId(u);
        if (id == EtherealObjects.Haramad || id == EtherealObjects.Ameer)
        {
          SetHeroStr(u, GetHeroStr(u, false) + 10, true);
          SetHeroAgi(u, GetHeroAgi(u, false) + 10, true);
          SetHeroInt(u, GetHeroInt(u, false) + 10, true);
          DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\NightElf\\ManaBurn\\ManaBurnTarget.mdl", u, "origin"));
        }
      }

      DestroyGroup(g);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cffaa88ffDimensius the All-Devouring has been slain!|r K'aresh is avenged -- the Ethereals claim his void core and 2500 gold.");
      }
    }

    private sealed class ObjectiveSlayDimensius : Objective
    {
      internal ObjectiveSlayDimensius()
      {
        SetDescription("Slay Dimensius the All-Devouring in Netherstorm");
        Position = new(BossX, BossY);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        var boss = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), EtherealObjects.Dimensius, BossX, BossY, 270f);
        SetUnitVertexColor(boss, 150, 90, 255, 220);

        var trig = CreateTrigger();
        TriggerRegisterUnitEvent(trig, boss, EVENT_UNIT_DEATH);
        TriggerAddAction(trig, () =>
        {
          DisableTrigger(trig);
          CreateItem(EtherealObjects.HeartOfDimensius, GetUnitX(boss), GetUnitY(boss));
          Progress = QuestProgress.Complete;
          var cleanup = CreateTimer();
          TimerStart(cleanup, 0f, false, () =>
          {
            PauseTimer(cleanup);
            DestroyTimer(cleanup);
            DestroyTrigger(trig);
          });
        });
      }
    }
  }
}
