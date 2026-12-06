using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WCSharp.Api.Enums;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias
{
  /// <summary>
  /// §4.8 Defias Shared Experience: each completed Defias quest unlocks extra troop abilities and raises the
  /// demi-hero promotion chance (+25% per quest; 100% once all 4 Defias quests are complete, with random names).
  /// </summary>
  public sealed class DefiasExperiencePower : Power
  {
    internal static DefiasExperiencePower Active { get; private set; }
    private const int TotalQuests = 4;
    private static readonly int CritAbil = FourCC("ACct");
    private static readonly int EvasionAbil = FourCC("ACev");
    private static readonly int BashAbil = FourCC("ACbh");
    private static readonly int InvAbil = FourCC("AInv");

    private static readonly string[] FirstNames =
    {
      "Redmask", "Blackwater", "Cutthroat", "Ironjaw", "Gutter", "Shadow", "Dusk", "Stonemason", "Ragged", "Viper",
      "Scarred", "Grim", "Sly", "Cinder", "Hollow", "Westfall"
    };

    private static readonly string[] LastNames =
    {
      "Vance", "Garret", "Mara", "Brik", "Kaelen", "Corvin", "Tessa", "Dorn", "Ricks", "Sloan",
      "Fenn", "Orin", "Bram", "Vex", "Harrow", "Mire"
    };

    private int _completed;
    private trigger _trainTrig;

    public DefiasExperiencePower()
    {
      Name = "Brotherhood Experience";
      IconName = "BanditLord";
      UpdateDescription();
    }

    public override void OnAdd(player whichPlayer)
    {
      Active = this;
      _trainTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_trainTrig, whichPlayer, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerAddAction(_trainTrig, () => AiApi.Safe("defias train exp", () => OnUnitSpawned(GetTrainedUnit())));
    }

    public override void OnRemove(player whichPlayer)
    {
      if (Active == this)
      {
        Active = null;
      }

      if (_trainTrig != null)
      {
        DestroyTrigger(_trainTrig);
        _trainTrig = null;
      }
    }

    internal void Advance(player p)
    {
      if (_completed < TotalQuests)
      {
        _completed++;
        UpdateDescription();
        // Also grant newly unlocked abilities to existing Defias troops
        if (p != null)
        {
          var g = CreateGroup();
          GroupEnumUnitsOfPlayer(g, p, null);
          unit u;
          while ((u = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, u);
            if (!IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !IsUnitType(u, UNIT_TYPE_PEON))
            {
              ApplyQuestAbilities(u);
            }
          }
          DestroyGroup(g);
        }
      }
    }

    private void UpdateDescription()
    {
      var pct = _completed >= TotalQuests ? 100 : _completed * 25;
      Description = "Completed Defias quests: " + I2S(_completed) + "/" + I2S(TotalQuests)
                    + ". Newly spawned Defias troops have a " + I2S(pct)
                    + "% chance to become named demi-heroes and gain unlocked Brotherhood combat abilities.";
    }

    internal void OnUnitSpawned(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0 || IsUnitType(u, UNIT_TYPE_HERO)
          || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_PEON))
      {
        return;
      }

      ApplyQuestAbilities(u);
      var chance = _completed >= TotalQuests ? 1.0f : _completed * 0.25f;
      if (chance <= 0f || GetRandomReal(0f, 1f) > chance)
      {
        return;
      }

      PromoteToDemiHero(u);
    }

    private void ApplyQuestAbilities(unit u)
    {
      if (_completed >= 1 && GetUnitAbilityLevel(u, CritAbil) == 0)
      {
        UnitAddAbility(u, CritAbil);
      }

      if (_completed >= 2 && GetUnitAbilityLevel(u, EvasionAbil) == 0)
      {
        UnitAddAbility(u, EvasionAbil);
      }

      if (_completed >= 3 && GetUnitAbilityLevel(u, BashAbil) == 0)
      {
        UnitAddAbility(u, BashAbil);
      }
    }

    private static void PromoteToDemiHero(unit u)
    {
      DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\Other\Levelup\Levelupcaster.mdx", u, "origin"));
      u.MultiplyBaseDamage(1.45f, 0);
      u.MultiplyBaseDamage(1.45f, 1);
      u.MultiplyMaxHitpoints(1.45f);
      u.DefenseType = DefenseType.Hero;
      if (u.AttackAttackType1 != AttackType.Siege)
      {
        u.AttackAttackType1 = AttackType.Hero;
      }

      UnitAddAbility(u, ABILITY_A0GK_HERO_GLOW_ORIGIN);
      UnitAddAbility(u, InvAbil);
      var name = FirstNames[GetRandomInt(0, FirstNames.Length - 1)] + " " + LastNames[GetRandomInt(0, LastNames.Length - 1)];
      BlzSetUnitName(u, name);
    }
  }
}
