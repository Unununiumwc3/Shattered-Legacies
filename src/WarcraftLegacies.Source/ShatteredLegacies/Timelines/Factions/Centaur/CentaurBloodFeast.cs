using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Centaur
{
  /// <summary>
  /// Blood Feast: each real enemy hero kill credited to the Centaur permanently grants every Centaur hero
  /// +1 to its own primary attribute. Revived and newly joined heroes receive the accumulated total exactly once.
  /// </summary>
  public sealed class BloodFeastPower : Power
  {
    private readonly Dictionary<unit, int> _applied = new();
    private int _kills;
    private trigger _deathTrig;
    private timer _syncTimer;

    public BloodFeastPower()
    {
      Name = "Blood Feast";
      IconName = "CentaurKhan";
      Description = "Each enemy hero slain by the Centaur permanently grants every Centaur hero +1 to their primary attribute.";
    }

    public override void OnAdd(player whichPlayer)
    {
      _deathTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_deathTrig, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(_deathTrig, () => AiApi.Safe("blood feast kill", () =>
      {
        var dead = GetTriggerUnit();
        var killer = GetKillingUnit();
        if (dead == null || killer == null)
        {
          return;
        }

        if (!IsUnitType(dead, UNIT_TYPE_HERO) || IsUnitIllusion(dead))
        {
          return;
        }

        var deadOwner = GetOwningPlayer(dead);
        if (GetPlayerId(deadOwner) >= 24 || !IsPlayerEnemy(deadOwner, whichPlayer))
        {
          return;
        }

        if (GetOwningPlayer(killer) != whichPlayer)
        {
          return;
        }

        _kills++;
        Description = "Each enemy hero slain by the Centaur permanently grants every Centaur hero +1 to their primary attribute. (Current bonus: +" + I2S(_kills) + ")";
        SyncAllHeroes(whichPlayer);
      }));

      // Periodically sync so newly-joined Khans or revived heroes receive the accumulated bonus exactly once
      _syncTimer = CreateTimer();
      TimerStart(_syncTimer, 4f, true, () => AiApi.Safe("blood feast sync", () => SyncAllHeroes(whichPlayer)));
    }

    public override void OnRemove(player whichPlayer)
    {
      if (_deathTrig != null)
      {
        DestroyTrigger(_deathTrig);
        _deathTrig = null;
      }

      if (_syncTimer != null)
      {
        DestroyTimer(_syncTimer);
        _syncTimer = null;
      }
    }

    private void SyncAllHeroes(player p)
    {
      if (_kills <= 0)
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsUnitType(u, UNIT_TYPE_HERO) || IsUnitIllusion(u) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var had = _applied.TryGetValue(u, out var prev) ? prev : 0;
        var delta = _kills - had;
        if (delta <= 0)
        {
          continue;
        }

        ApplyPrimaryAttribute(u, delta);
        _applied[u] = _kills;
      }

      DestroyGroup(g);
    }

    private static void ApplyPrimaryAttribute(unit hero, int delta)
    {
      var tid = GetUnitTypeId(hero);
      if (tid == CentaurObjects.Ablinh) // AGI (OZl1)
      {
        SetHeroAgi(hero, GetHeroAgi(hero, false) + delta, true);
      }
      else if (tid == CentaurObjects.Hratha || tid == CentaurObjects.Shodo) // INT (OZl2, OZl4)
      {
        SetHeroInt(hero, GetHeroInt(hero, false) + delta, true);
      }
      else // STR (OZl0, OZl3, or fallback)
      {
        SetHeroStr(hero, GetHeroStr(hero, false) + delta, true);
      }
    }
  }

  internal sealed class QuestBloodFeast : QuestData
  {
    internal QuestBloodFeast() : base("The Blood Feast",
      "The ancient hunting grounds of Desolace are the cradle of the Centaur clans. Claim Desolace to awaken the Blood Feast — every enemy champion slain thereafter will empower all Khans permanently.",
      @"ReplaceableTextures\CommandButtons\BTNCentaurKhan.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N01Y_DESOLACE));
    }

    public override string RewardFlavour =>
      "The drums of Desolace thunder across the plains. The Blood Feast has begun: every fallen champion feeds the fury of the Khans.";

    protected override string RewardDescription =>
      "Unlocks the Blood Feast faction Power (+1 primary attribute to all Centaur heroes for every enemy hero killed by the Centaur).";

    protected override void OnComplete(Faction whichFaction)
    {
      var power = new BloodFeastPower();
      whichFaction.AddPower(power);
      whichFaction.Player?.DisplayPowerAcquired(power);
    }
  }
}
