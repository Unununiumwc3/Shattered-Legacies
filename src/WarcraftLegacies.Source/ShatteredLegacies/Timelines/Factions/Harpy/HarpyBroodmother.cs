using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Harpy
{
  // Autonomous corpse-scavenging and egg-laying system for the Stonetalon Harpies (modeled after KezanEnterpriseTrade).
  // - Small, unselectable flying scavengers (HarpyObjects.Scavenger, Locust + Invulnerable) patrol around the movable
  //   Broodmother wagon (owned and moved by whoever currently holds her).
  // - Whenever a biological, non-hero, non-structure, non-harpy unit dies within 1500 range of the Broodmother, its
  //   corpse is tracked once. An idle scavenger claims the nearest in-range corpse, consumes it on pickup, and carries
  //   a corpse model back to the Broodmother's live position.
  // - The Broodmother's mana bar shows feeding progress (100 mana per delivery; 3 deliveries = 300 = 1 Harpy Egg).
  // - Eggs spawn near the Broodmother (reserving 2 food) and auto-hatch into harpies after 15 seconds unless killed.
  // - Production pauses whenever the Harpy faction reaches 60 food.
  // - Also applies aesthetic-only ghostly translucency to Harpy Spiritweavers (nZj9) so they look ethereal while attacking.
  internal static class HarpyBroodmother
  {
    private const int ScavengerCount = 5;
    private const int DeliveriesPerEgg = 3;
    private const float ManaPerDelivery = 100f;
    private const float HuntingRadius = 1500f;
    private const float CorpseLifetime = 75f;
    private const float PickupReach = 150f;
    private const float DropReach = 200f;
    private const float TickEvery = 0.75f;
    private const float MaxLegTime = 35f;
    private const float EggHatchTime = 15f;
    private const float EggRadius = 175f;
    private const int EggFoodCost = 2;

    private const int StateIdle = 0;
    private const int StateSeeking = 1;
    private const int StateReturning = 2;

    private const string CarryModel = @"Abilities\Weapons\MeatwagonMissile\MeatwagonMissile.mdl";
    private const string PickupEffect = @"Objects\Spawnmodels\Human\HumanBlood\HumanBloodPeasant.mdl";
    private const string FeedEffect = @"Objects\Spawnmodels\Undead\UndeadBlood\UndeadBloodGhoul.mdl";
    private const string HatchEffect = @"Abilities\Spells\Undead\AnimateDead\AnimateDeadTarget.mdl";

    internal sealed class Corpse
    {
      internal unit Unit;
      internal float X;
      internal float Y;
      internal float DeathTime;
      internal int ClaimedBy;
      internal bool Consumed;
    }

    internal sealed class Egg
    {
      internal unit Unit;
      internal int UnitType;
      internal string UnitName;
      internal float LayTime;
    }

    internal static player Owner;
    internal static unit Brood;
    internal static float Clock;
    internal static int Deliveries;
    internal static int EggsLaid;
    internal static int Hatched;

    internal static List<unit> Scavengers = new();
    internal static List<int> States = new();
    internal static List<Corpse> Targets = new();
    internal static List<effect> CarryFx = new();
    internal static List<float> LegStart = new();
    internal static List<Corpse> Corpses = new();
    internal static List<Egg> Eggs = new();

    private static readonly int[] BroodRoster =
    {
      HarpyObjects.Scout,
      HarpyObjects.Rogue,
      HarpyObjects.Windwitch,
      HarpyObjects.Spiritweaver
    };

    private static readonly string[] BroodNames =
    {
      "Harpy Scout",
      "Harpy Rogue",
      "Harpy Windwitch",
      "Harpy Spiritweaver"
    };

    internal static void Start(player owner, unit broodmother)
    {
      if (Owner != null || owner == null || broodmother == null)
      {
        return;
      }

      Owner = owner;
      Brood = broodmother;
      Deliveries = 0;
      EggsLaid = 0;
      Hatched = 0;
      BlzSetUnitMaxMana(Brood, DeliveriesPerEgg * R2I(ManaPerDelivery));
      SetUnitState(Brood, UNIT_STATE_MANA, 0f);

      StyleExistingSpiritweavers();
      SpawnScavengers();

      var train = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(train, Owner, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerAddAction(train, () => AiApi.Safe("harpy style trained", () => StyleSpiritweaver(GetTrainedUnit())));

      var death = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(death, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(death, () => AiApi.Safe("harpy brood death", OnUnitDeath));

      AiApi.Every("harpy brood tick", TickEvery, Tick);
    }

    internal static void StyleSpiritweaver(unit u)
    {
      if (u != null && GetUnitTypeId(u) == HarpyObjects.Spiritweaver)
      {
        SetUnitVertexColor(u, 145, 205, 255, 135);
      }
    }

    private static void StyleExistingSpiritweavers()
    {
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, Owner, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        StyleSpiritweaver(u);
      }

      DestroyGroup(g);
    }

    private static void SpawnScavengers()
    {
      var bx = GetUnitX(Brood);
      var by = GetUnitY(Brood);
      for (var i = 0; i < ScavengerCount; i++)
      {
        var angle = 6.2832f * i / ScavengerCount;
        var sx = bx + 160f * Cos(angle);
        var sy = by + 160f * Sin(angle);
        var u = CreateUnit(Owner, HarpyObjects.Scavenger, sx, sy, 270f);
        Scavengers.Add(u);
        States.Add(StateIdle);
        Targets.Add(null);
        CarryFx.Add(null);
        LegStart.Add(Clock);
      }
    }

    private static bool Alive(unit u) =>
      u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;

    private static player CurrentOwner()
    {
      if (!Alive(Brood))
      {
        return null;
      }

      var p = GetOwningPlayer(Brood);
      if (p == null || GetPlayerId(p) >= 24)
      {
        return null;
      }

      if (p != Owner)
      {
        Owner = p;
        for (var i = 0; i < Scavengers.Count; i++)
        {
          if (Alive(Scavengers[i]))
          {
            SetUnitOwner(Scavengers[i], Owner, true);
          }
        }
      }

      return Owner;
    }

    private static bool CanFitEgg()
    {
      var p = CurrentOwner();
      if (p == null)
      {
        return false;
      }

      var cap = GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_CAP);
      var ceiling = GetPlayerState(p, PLAYER_STATE_FOOD_CAP_CEILING);
      if (ceiling > 0 && cap > ceiling)
      {
        cap = ceiling;
      }

      return GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_USED) + EggFoodCost <= cap;
    }

    private static bool WithinHuntingRange(float x, float y, float bx, float by)
    {
      var dx = x - bx;
      var dy = y - by;
      return dx * dx + dy * dy <= HuntingRadius * HuntingRadius;
    }

    private static bool CorpseValid(Corpse c) =>
      c != null && !c.Consumed && c.Unit != null && GetUnitTypeId(c.Unit) != 0
      && Clock - c.DeathTime <= CorpseLifetime;

    private static void OnUnitDeath()
    {
      if (!Alive(Brood) || Owner == null)
      {
        return;
      }

      var u = GetTriggerUnit();
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      var type = GetUnitTypeId(u);
      if (type == HarpyObjects.Scavenger
          || type == HarpyObjects.Egg
          || type == Objects088.Broodmother
          || GetOwningPlayer(u) == Owner
          || IsUnitType(u, UNIT_TYPE_STRUCTURE)
          || IsUnitType(u, UNIT_TYPE_MECHANICAL)
          || IsUnitType(u, UNIT_TYPE_HERO)
          || IsUnitType(u, UNIT_TYPE_SUMMONED)
          || IsUnitIllusion(u))
      {
        return;
      }

      var x = GetUnitX(u);
      var y = GetUnitY(u);
      if (!WithinHuntingRange(x, y, GetUnitX(Brood), GetUnitY(Brood)))
      {
        return;
      }

      Corpses.Add(new Corpse
      {
        Unit = u,
        X = x,
        Y = y,
        DeathTime = Clock,
        ClaimedBy = -1,
        Consumed = false
      });
    }

    private static void Tick()
    {
      Clock += TickEvery;
      if (CurrentOwner() == null || !Alive(Brood))
      {
        return;
      }

      TickEggs();
      PruneCorpses();
      TryLayEgg();

      var bx = GetUnitX(Brood);
      var by = GetUnitY(Brood);

      for (var i = 0; i < Scavengers.Count; i++)
      {
        var u = Scavengers[i];
        if (!Alive(u))
        {
          DropCarryEffect(i);
          ReleaseTarget(i);
          u = CreateUnit(Owner, HarpyObjects.Scavenger, bx, by, 270f);
          Scavengers[i] = u;
          States[i] = StateIdle;
          LegStart[i] = Clock;
        }

        var state = States[i];
        if (state == StateSeeking)
        {
          TickSeeking(i, u, bx, by);
        }
        else if (state == StateReturning)
        {
          TickReturning(i, u, bx, by);
        }
        else
        {
          TickIdle(i, u, bx, by);
        }
      }
    }

    private static void TickEggs()
    {
      for (var i = Eggs.Count - 1; i >= 0; i--)
      {
        var egg = Eggs[i];
        if (!Alive(egg.Unit))
        {
          Eggs.RemoveAt(i);
          continue;
        }

        var elapsed = Clock - egg.LayTime;
        if (elapsed >= EggHatchTime)
        {
          var ex = GetUnitX(egg.Unit);
          var ey = GetUnitY(egg.Unit);
          RemoveUnit(egg.Unit);
          var harpy = CreateUnit(Owner, egg.UnitType, ex, ey, 270f);
          StyleSpiritweaver(harpy);
          Hatched++;
          DestroyEffect(AddSpecialEffect(HatchEffect, ex, ey));
          Tag(harpy, "+1 " + egg.UnitName, 170, 255, 170);
          Eggs.RemoveAt(i);
        }
        else
        {
          SetUnitState(egg.Unit, UNIT_STATE_MANA, elapsed);
        }
      }
    }

    private static void PruneCorpses()
    {
      for (var i = Corpses.Count - 1; i >= 0; i--)
      {
        if (!CorpseValid(Corpses[i]))
        {
          Corpses.RemoveAt(i);
        }
      }
    }

    private static void TickIdle(int i, unit u, float bx, float by)
    {
      if (Deliveries < DeliveriesPerEgg || CanFitEgg())
      {
        var corpse = NearestFreeCorpse(GetUnitX(u), GetUnitY(u), bx, by);
        if (corpse != null)
        {
          corpse.ClaimedBy = i;
          Targets[i] = corpse;
          States[i] = StateSeeking;
          LegStart[i] = Clock;
          IssuePointOrderById(u, ORDER_MOVE, corpse.X, corpse.Y);
          return;
        }
      }

      // Perch near the Broodmother when idle, capped, or when no corpses are in range
      var dx = GetUnitX(u) - bx;
      var dy = GetUnitY(u) - by;
      if (dx * dx + dy * dy > 320f * 320f)
      {
        var angle = 6.2832f * i / ScavengerCount;
        IssuePointOrderById(u, ORDER_MOVE, bx + 160f * Cos(angle), by + 160f * Sin(angle));
      }
    }

    private static void TickSeeking(int i, unit u, float bx, float by)
    {
      var target = Targets[i];
      if (!CorpseValid(target) || !WithinHuntingRange(target.X, target.Y, bx, by))
      {
        ReleaseTarget(i);
        States[i] = StateIdle;
        TickIdle(i, u, bx, by);
        return;
      }

      var dx = GetUnitX(u) - target.X;
      var dy = GetUnitY(u) - target.Y;
      var distSq = dx * dx + dy * dy;
      if (distSq <= PickupReach * PickupReach)
      {
        PickupCorpse(i, u, target, bx, by);
        return;
      }

      if (Clock - LegStart[i] > MaxLegTime)
      {
        ReleaseTarget(i);
        States[i] = StateIdle;
        return;
      }

      if (GetUnitCurrentOrder(u) == 0)
      {
        IssuePointOrderById(u, ORDER_MOVE, target.X, target.Y);
      }
    }

    private static void PickupCorpse(int i, unit u, Corpse corpse, float bx, float by)
    {
      corpse.Consumed = true;
      corpse.ClaimedBy = -1;
      Targets[i] = null;
      DestroyEffect(AddSpecialEffect(PickupEffect, corpse.X, corpse.Y));
      if (corpse.Unit != null && GetUnitTypeId(corpse.Unit) != 0)
      {
        RemoveUnit(corpse.Unit);
      }

      DropCarryEffect(i);
      CarryFx[i] = AddSpecialEffectTarget(CarryModel, u, "origin");
      States[i] = StateReturning;
      LegStart[i] = Clock;
      IssuePointOrderById(u, ORDER_MOVE, bx, by);
    }

    private static void TickReturning(int i, unit u, float bx, float by)
    {
      var dx = GetUnitX(u) - bx;
      var dy = GetUnitY(u) - by;
      var distSq = dx * dx + dy * dy;
      if (distSq <= DropReach * DropReach || Clock - LegStart[i] > MaxLegTime)
      {
        DeliverCorpse(i, bx, by);
        return;
      }

      // Continuously track the Broodmother in case her keeper is moving her
      IssuePointOrderById(u, ORDER_MOVE, bx, by);
    }

    private static void DeliverCorpse(int i, float bx, float by)
    {
      DropCarryEffect(i);
      DestroyEffect(AddSpecialEffect(FeedEffect, bx, by));
      States[i] = StateIdle;
      LegStart[i] = Clock;

      if (Deliveries < DeliveriesPerEgg)
      {
        Deliveries++;
        SetUnitState(Brood, UNIT_STATE_MANA, Deliveries * ManaPerDelivery);
        if (Deliveries < DeliveriesPerEgg)
        {
          Tag(Brood, "Fed (" + I2S(Deliveries) + "/" + I2S(DeliveriesPerEgg) + ")", 200, 140, 255);
        }
      }

      TryLayEgg();
    }

    private static void TryLayEgg()
    {
      if (Deliveries < DeliveriesPerEgg || !Alive(Brood))
      {
        return;
      }

      if (!CanFitEgg())
      {
        SetUnitState(Brood, UNIT_STATE_MANA, DeliveriesPerEgg * ManaPerDelivery);
        return;
      }

      Deliveries = 0;
      SetUnitState(Brood, UNIT_STATE_MANA, 0f);

      var idx = EggsLaid % BroodRoster.Length;
      var angle = 2.39996f * EggsLaid;
      var ex = GetUnitX(Brood) + EggRadius * Cos(angle);
      var ey = GetUnitY(Brood) + EggRadius * Sin(angle);
      var eggUnit = CreateUnit(Owner, HarpyObjects.Egg, ex, ey, 270f);
      SetUnitState(eggUnit, UNIT_STATE_MANA, 0f);
      Eggs.Add(new Egg
      {
        Unit = eggUnit,
        UnitType = BroodRoster[idx],
        UnitName = BroodNames[idx],
        LayTime = Clock
      });
      EggsLaid++;
      DestroyEffect(AddSpecialEffect(FeedEffect, ex, ey));
      Tag(eggUnit, "Harpy Egg", 220, 200, 255);
    }

    private static Corpse NearestFreeCorpse(float x, float y, float bx, float by)
    {
      Corpse best = null;
      var bestDist = float.MaxValue;
      for (var i = 0; i < Corpses.Count; i++)
      {
        var c = Corpses[i];
        if (!CorpseValid(c) || c.ClaimedBy >= 0 || !WithinHuntingRange(c.X, c.Y, bx, by))
        {
          continue;
        }

        var dx = c.X - x;
        var dy = c.Y - y;
        var d = dx * dx + dy * dy;
        if (d < bestDist)
        {
          bestDist = d;
          best = c;
        }
      }

      return best;
    }

    private static void ReleaseTarget(int i)
    {
      var t = Targets[i];
      if (t != null && t.ClaimedBy == i)
      {
        t.ClaimedBy = -1;
      }

      Targets[i] = null;
    }

    private static void DropCarryEffect(int i)
    {
      if (CarryFx[i] != null)
      {
        DestroyEffect(CarryFx[i]);
        CarryFx[i] = null;
      }
    }

    private static void Tag(unit u, string text, int r, int g, int b)
    {
      var tag = CreateTextTag();
      SetTextTagText(tag, text, 0.023f);
      SetTextTagPos(tag, GetUnitX(u), GetUnitY(u), 96f);
      SetTextTagColor(tag, r, g, b, 255);
      SetTextTagVelocity(tag, 0f, 0.03f);
      SetTextTagPermanent(tag, false);
      SetTextTagLifespan(tag, 2.5f);
      SetTextTagFadepoint(tag, 1.5f);
    }
  }
}
