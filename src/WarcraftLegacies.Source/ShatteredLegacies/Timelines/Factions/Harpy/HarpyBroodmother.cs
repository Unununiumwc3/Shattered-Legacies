using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Harpy
{
  // Autonomous corpse-scavenging and brood-feeding system for the Stonetalon Harpies (modeled after KezanEnterpriseTrade).
  // - Small, unselectable flying scavengers (HarpyObjects.Scavenger, Locust + Invulnerable) patrol around the Broodmother.
  // - Whenever a biological, non-hero, non-structure, non-harpy unit dies within the local hunting grounds, its corpse is
  //   tracked once. An idle scavenger claims the nearest available corpse, flies out, consumes/removes it on pickup, and
  //   visibly carries a corpse model back to the Broodmother.
  // - The Broodmother's mana bar shows feeding progress (100 mana per delivery; 2 deliveries = 200 = 1 new harpy).
  // - Each hatched harpy joins the Harpy faction's own army beside the Broodmother, fighting for whoever holds her.
  internal static class HarpyBroodmother
  {
    private const int ScavengerCount = 5;
    private const int DeliveriesPerHarpy = 2;
    private const float ManaPerDelivery = 100f;
    private const float HuntingRadius = 5000f;
    private const float CorpseLifetime = 75f;
    private const float PickupReach = 150f;
    private const float DropReach = 200f;
    private const float TickEvery = 0.75f;
    private const float MaxLegTime = 35f;
    private const int MaxBroodHarpies = 24;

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

    internal static player Owner;
    internal static unit Brood;
    internal static float Clock;
    internal static int Deliveries;
    internal static int Hatched;

    internal static List<unit> Scavengers = new();
    internal static List<int> States = new();
    internal static List<Corpse> Targets = new();
    internal static List<effect> CarryFx = new();
    internal static List<float> LegStart = new();
    internal static List<Corpse> Corpses = new();
    internal static List<unit> BroodHarpies = new();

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
      Hatched = 0;
      BlzSetUnitMaxMana(Brood, DeliveriesPerHarpy * R2I(ManaPerDelivery));
      SetUnitState(Brood, UNIT_STATE_MANA, 0f);

      SpawnScavengers();

      var death = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(death, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(death, () => AiApi.Safe("harpy brood death", OnUnitDeath));

      var tick = CreateTimer();
      TimerStart(tick, TickEvery, true, () => AiApi.Safe("harpy brood tick", Tick));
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
      var dx = x - GetUnitX(Brood);
      var dy = y - GetUnitY(Brood);
      if (dx * dx + dy * dy > HuntingRadius * HuntingRadius)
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
      if (Owner == null || !Alive(Brood))
      {
        return;
      }

      PruneCorpses();
      TryHatchPending();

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
      var corpse = NearestFreeCorpse(GetUnitX(u), GetUnitY(u));
      if (corpse != null)
      {
        corpse.ClaimedBy = i;
        Targets[i] = corpse;
        States[i] = StateSeeking;
        LegStart[i] = Clock;
        IssuePointOrderById(u, ORDER_MOVE, corpse.X, corpse.Y);
        return;
      }

      // Perch near the Broodmother when idle and no corpses are available
      var dx = GetUnitX(u) - bx;
      var dy = GetUnitY(u) - by;
      if (dx * dx + dy * dy > 320f * 320f && GetUnitCurrentOrder(u) == 0)
      {
        var angle = 6.2832f * i / ScavengerCount;
        IssuePointOrderById(u, ORDER_MOVE, bx + 160f * Cos(angle), by + 160f * Sin(angle));
      }
    }

    private static void TickSeeking(int i, unit u, float bx, float by)
    {
      var target = Targets[i];
      if (!CorpseValid(target))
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

      if (GetUnitCurrentOrder(u) == 0)
      {
        IssuePointOrderById(u, ORDER_MOVE, bx, by);
      }
    }

    private static void DeliverCorpse(int i, float bx, float by)
    {
      DropCarryEffect(i);
      DestroyEffect(AddSpecialEffect(FeedEffect, bx, by));
      States[i] = StateIdle;
      LegStart[i] = Clock;

      if (Deliveries < DeliveriesPerHarpy)
      {
        Deliveries++;
        SetUnitState(Brood, UNIT_STATE_MANA, Deliveries * ManaPerDelivery);
        if (Deliveries < DeliveriesPerHarpy)
        {
          Tag(Brood, "Fed (" + I2S(Deliveries) + "/" + I2S(DeliveriesPerHarpy) + ")", 200, 140, 255);
        }
      }

      TryHatchPending();
    }

    private static void TryHatchPending()
    {
      if (Deliveries < DeliveriesPerHarpy || !Alive(Brood))
      {
        return;
      }

      for (var i = BroodHarpies.Count - 1; i >= 0; i--)
      {
        if (!Alive(BroodHarpies[i]))
        {
          BroodHarpies.RemoveAt(i);
        }
      }

      if (BroodHarpies.Count >= MaxBroodHarpies)
      {
        SetUnitState(Brood, UNIT_STATE_MANA, DeliveriesPerHarpy * ManaPerDelivery);
        return;
      }

      Deliveries = 0;
      SetUnitState(Brood, UNIT_STATE_MANA, 0f);

      var idx = Hatched % BroodRoster.Length;
      var sx = GetUnitX(Brood) + GetRandomReal(-140f, 140f);
      var sy = GetUnitY(Brood) - 220f;
      var harpy = CreateUnit(Owner, BroodRoster[idx], sx, sy, 270f);
      BroodHarpies.Add(harpy);
      Hatched++;
      DestroyEffect(AddSpecialEffect(HatchEffect, sx, sy));
      Tag(Brood, "+1 " + BroodNames[idx], 170, 255, 170);
    }

    private static Corpse NearestFreeCorpse(float x, float y)
    {
      Corpse best = null;
      var bestDist = float.MaxValue;
      for (var i = 0; i < Corpses.Count; i++)
      {
        var c = Corpses[i];
        if (!CorpseValid(c) || c.ClaimedBy >= 0)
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
