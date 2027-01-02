using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.5: OP-9 -- "Undercity Drain Purge" (Undercity Sewer Entrance + Plague Rat Infestation).
  // - Places the exterior Undercity Sewer Entrance directly at the stock DOsv Sewer Vent west of Capital City
  //   (6080, 8480, right in front of DOsv at 5984, 8480) linked to Undercity's north-west iron gate DZv1
  //   (-12846, -28366) per DESIGN.md 19.4, visible in all games and usable by Brann BEFORE Forsaken cultivate Undercity.
  // - Surface sewer exit leaks Plague Rats (nZ53, AZ7p Pestilence) into Tirisfal; inside dormant Undercity sit
  //   4 hidden Plague Rat Nests (nZ52) that periodically spawn rats until Brann finds and burns them out.
  // - Reward: Apothecary Antitoxin (+40% Poison/Magic resistance & heal for client's heroes for 5 min + 100g)
  //   & Brann Field Flask refill + Sewer Antitoxin Boon (50% Poison DR).
  internal static class RatInfestationContract
  {
    internal const float SewerOuterX = 6080f;
    internal const float SewerOuterY = 8480f;
    internal const float SewerInnerX = -12846f;
    internal const float SewerInnerY = -28366f;
    internal const float SewerInnerArriveX = -12640f;
    internal const float SewerInnerArriveY = -28600f;

    private const int MaxLivingRats = 14;
    private static float[] _nestX = { -12600f, -11200f, -11350f, -12900f };
    private static float[] _nestY = { -29600f, -29500f, -30850f, -30800f };

    internal static float BrannPoisonDrUntil;

    private static ContractInstance _active;
    private static unit _outerGate;
    private static unit _innerGate;
    private static bool _brannInside;
    private static List<unit> _nests = new();
    private static List<bool> _nestFound = new();
    private static List<effect> _nestFx = new();
    private static List<unit> _rats = new();
    private static float _nextWaveAt;
    private static float _portalCooldownUntil;
    private static trigger _ratDeathTrig;
    private static AiRepeat _portalTask;

    internal static bool IsInsideDormantUndercity => _brannInside;

    internal static void EnsureSewerGates()
    {
      if (_outerGate != null && GetUnitTypeId(_outerGate) != 0)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      _outerGate = CreateUnit(passive, DungeonObjects.UndercityGate, SewerOuterX, SewerOuterY, 0f);
      if (_outerGate != null)
      {
        SetUnitInvulnerable(_outerGate, true);
        SetUnitScale(_outerGate, 0.85f, 0.85f, 0.85f);
        BlzSetUnitName(_outerGate, "Undercity Sewer Entrance");
      }

      _innerGate = CreateUnit(passive, DungeonObjects.UndercityGate, SewerInnerX, SewerInnerY, 270f);
      if (_innerGate != null)
      {
        SetUnitInvulnerable(_innerGate, true);
      }

      if (_portalTask == null)
      {
        _portalTask = AiApi.Every("brann uc sewer", 0.5f, TickSewerPortal);
      }
    }

    internal static bool Prepare(ContractInstance c)
    {
      // Only while Undercity is still dormant (not yet cultivated by the Forsaken)
      if (ForsakenUndercity.Square != null && ForsakenUndercity.Square.IsOpen)
      {
        return false;
      }

      EnsureSewerGates();
      c.TargetX = SewerOuterX;
      c.TargetY = SewerOuterY;
      return true;
    }

    internal static void Start(ContractInstance c)
    {
      Cleanup(c);
      EnsureSewerGates();
      EnsureRatDeathHook();
      _active = c;
      _nextWaveAt = AdventurerState.Clock + 2f;
      c.Step("Go to the Undercity Sewer Entrance west of Capital City (6080, 8480) and purge 4 Rat Nests inside");
    }

    internal static void Tick(ContractInstance c)
    {
      if (_active != c) return;

      // Safety eviction if Forsaken cultivate Undercity mid-contract
      if (ForsakenUndercity.Square != null && ForsakenUndercity.Square.IsOpen)
      {
        EvictBrann();
        ContractEngine.VoidWithRefund(c, "The Forsaken claimed the Undercity! You scrambled out of the sewer.");
        return;
      }

      if (!c.Arrived)
      {
        if (!AdventurerUtil.HeroWithin(SewerOuterX, SewerOuterY, 1200f))
        {
          return;
        }

        c.Arrived = true;
        c.HasMadeProgress = true;
        SpawnNests();
        SpawnSurfaceRats(4);
        Tell.NoteBrann("Plague Rats are pouring from the Sewer Grate! Step onto the grate to enter dormant Undercity and find all 4 Rat Nests.");
      }

      // Check nest discovery (within 550 of Brann) and count living nests/rats
      var hero = AdventurerState.Hero;
      var hx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : 0f;
      var hy = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : 0f;
      var nestsAlive = 0;
      for (var i = 0; i < _nests.Count; i++)
      {
        var n = _nests[i];
        if (!AdventurerUtil.IsAlive(n))
        {
          if (i < _nestFx.Count && _nestFx[i] != null)
          {
            DestroyEffect(_nestFx[i]);
            _nestFx[i] = null;
          }

          continue;
        }

        nestsAlive++;
        if (!_nestFound[i] && AdventurerUtil.DistSq(hx, hy, GetUnitX(n), GetUnitY(n)) <= 580f * 580f)
        {
          _nestFound[i] = true;
          AdventurerUtil.FloatText(GetUnitX(n), GetUnitY(n), "Plague Rat Nest!", 140, 255, 110, 2.0f);
          AdventurerUtil.PingForBrann(GetUnitX(n), GetUnitY(n));
        }
      }

      var ratsAlive = PruneAndCountRats();

      // Periodic rat spawns from surviving nests + surface sewer exit
      if (nestsAlive > 0 && AdventurerState.Clock >= _nextWaveAt)
      {
        _nextWaveAt = AdventurerState.Clock + 8.5f;
        if (ratsAlive < MaxLivingRats)
        {
          if (_brannInside)
          {
            for (var i = 0; i < _nests.Count && ratsAlive < MaxLivingRats; i++)
            {
              if (!AdventurerUtil.IsAlive(_nests[i])) continue;
              SpawnRatAt(GetUnitX(_nests[i]) + 80f, GetUnitY(_nests[i]), hx, hy);
              ratsAlive++;
            }
          }
          else
          {
            SpawnSurfaceRats(2);
          }
        }
      }

      c.Step("Undercity Sewers: destroy " + I2S(nestsAlive) + " Rat Nests, clear " + I2S(ratsAlive) + " Plague Rats");
      if (nestsAlive == 0 && ratsAlive == 0)
      {
        EvictBrann();
        ContractEngine.Complete(c);
      }
    }

    internal static bool Reward(ContractInstance c, player client)
    {
      if (c.Def.Code != "OP-9") return false;

      // Client reward: Apothecary Antitoxin (+100g + full heal & temporary aura for client's heroes)
      AdventurerUtil.AddGold(client, 100);
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, client, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && IsUnitType(u, UNIT_TYPE_HERO))
        {
          SetUnitState(u, UNIT_STATE_LIFE, GetUnitState(u, UNIT_STATE_MAX_LIFE));
          DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Items\\AIre\\AIreTarget.mdl", u, "origin"));
        }
      }

      DestroyGroup(g);

      // Brann reward: Field Flask refill + 5 min 50% Poison DR
      BrannPoisonDrUntil = AdventurerState.Clock + 300f;
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        Equipment.Loadout.RefillFieldFlask(AdventurerState.Hero, true);
      }

      Tell.NoteBrann("Apothecary Antitoxin: Field Flask refilled and 50% Poison DR active for 5 minutes!");
      return true;
    }

    internal static void Cleanup(ContractInstance c)
    {
      if (_active != c && c != null) return;
      EvictBrann();
      for (var i = 0; i < _nests.Count; i++)
      {
        if (_nests[i] != null && GetUnitTypeId(_nests[i]) != 0) RemoveUnit(_nests[i]);
      }

      _nests.Clear();
      _nestFound.Clear();
      for (var i = 0; i < _nestFx.Count; i++)
      {
        if (_nestFx[i] != null) DestroyEffect(_nestFx[i]);
      }

      _nestFx.Clear();
      for (var i = 0; i < _rats.Count; i++)
      {
        if (_rats[i] != null && GetUnitTypeId(_rats[i]) != 0) RemoveUnit(_rats[i]);
      }

      _rats.Clear();
      _active = null;
    }

    private static void TickSewerPortal()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman) return;
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        _brannInside = false;
        return;
      }

      if (AdventurerState.Clock < _portalCooldownUntil) return;
      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);

      // Allow Brann through the Sewer Grate while OP-9 is active (or while dormant after completing OP-9)
      // Brann can use the Sewer Entrance anytime BEFORE Forsaken cultivate Undercity (not just while OP-9 is active)
      var canUse = ForsakenUndercity.Square == null || !ForsakenUndercity.Square.IsOpen;
      if (!_brannInside && canUse && AdventurerUtil.DistSq(hx, hy, SewerOuterX, SewerOuterY) <= 150f * 150f)
      {
        _portalCooldownUntil = AdventurerState.Clock + 2.5f;
        _brannInside = true;
        AdventurerState.InArenaOrDungeon = true;
        Brann.SaddleUp.DismountWithoutCooldown();
        SetUnitPosition(hero, SewerInnerArriveX, SewerInnerArriveY);
        MoveCompanion(SewerInnerArriveX + 90f, SewerInnerArriveY);
        if (GetLocalPlayer() == AdventurerState.Owner) PanCameraToTimed(SewerInnerArriveX, SewerInnerArriveY, 0.3f);
        Tell.NoteBrann("Entered dormant Undercity via the Sewer Grate. Track down all 4 Rat Nests!");
      }
      else if (_brannInside && AdventurerUtil.DistSq(hx, hy, SewerInnerX, SewerInnerY) <= 220f * 220f)
      {
        _portalCooldownUntil = AdventurerState.Clock + 2.5f;
        EvictBrann();
      }
    }

    private static void EvictBrann()
    {
      if (!_brannInside) return;
      _brannInside = false;
      AdventurerState.InArenaOrDungeon = false;
      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero))
      {
        SetUnitPosition(hero, SewerOuterX + 180f, SewerOuterY);
        MoveCompanion(SewerOuterX + 240f, SewerOuterY);
        if (GetLocalPlayer() == AdventurerState.Owner) PanCameraToTimed(SewerOuterX, SewerOuterY, 0.3f);
      }
    }

    private static void MoveCompanion(float x, float y)
    {
      if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit)) SetUnitPosition(AdventurerState.WatcherUnit, x, y);
      if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit2)) SetUnitPosition(AdventurerState.WatcherUnit2, x - 120f, y);
    }

    private static void SpawnNests()
    {
      AdventurerConfig.EnsureIds();
      for (var i = 0; i < _nestX.Length; i++)
      {
        var nx = _nestX[i];
        var ny = _nestY[i];
        var u = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.RatNestId, nx, ny, 270f);
        if (u == null) continue;
        _nests.Add(u);
        _nestFound.Add(false);
        _nestFx.Add(AddSpecialEffect("Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudCaster.mdl", nx, ny));
      }
    }

    private static void SpawnSurfaceRats(int count)
    {
      for (var i = 0; i < count; i++)
      {
        SpawnRatAt(SewerOuterX + GetRandomReal(-120f, 120f), SewerOuterY + GetRandomReal(-120f, 120f),
          SewerOuterX + 260f, SewerOuterY);
      }
    }

    private static void SpawnRatAt(float x, float y, float tx, float ty)
    {
      AdventurerConfig.EnsureIds();
      var r = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.PlagueRatId, x, y, 270f);
      if (r == null) return;
      _rats.Add(r);
      IssuePointOrder(r, "attack", tx, ty);
    }

    private static int PruneAndCountRats()
    {
      var n = 0;
      for (var i = _rats.Count - 1; i >= 0; i--)
      {
        if (!AdventurerUtil.IsAlive(_rats[i])) _rats.RemoveAt(i);
        else n++;
      }

      return n;
    }

    private static void EnsureRatDeathHook()
    {
      if (_ratDeathTrig != null) return;
      _ratDeathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_ratDeathTrig, Player(PLAYER_NEUTRAL_AGGRESSIVE), EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(_ratDeathTrig, () => AiApi.Safe("plague rat death", OnRatDied));
    }

    private static void OnRatDied()
    {
      var dead = GetTriggerUnit();
      if (dead == null || GetUnitTypeId(dead) != AdventurerConfig.PlagueRatId) return;

      // Death Pestilence Cloud: 2 s green haze damaging nearby melee units (rewards ranged Blunderbuss!)
      var rx = GetUnitX(dead);
      var ry = GetUnitY(dead);
      var fx = AddSpecialEffect("Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudCaster.mdl", rx, ry);
      var ticks = 0;
      AiRepeat cloud = null;
      cloud = AiApi.Every("rat pestilence cloud", 0.5f, () =>
      {
        ticks++;
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, rx, ry, 165f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (!AdventurerUtil.IsAlive(u) || IsUnitType(u, UNIT_TYPE_STRUCTURE) || BlzIsUnitInvulnerable(u)) continue;
          if (GetOwningPlayer(u) == AdventurerState.Owner)
          {
            var dmg = AdventurerState.Clock < BrannPoisonDrUntil ? 2f : 4f;
            UnitDamageTarget(u, u, dmg, false, false, ATTACK_TYPE_NORMAL, DAMAGE_TYPE_POISON, WEAPON_TYPE_WHOKNOWS);
          }
        }

        DestroyGroup(g);
        if (ticks >= 4)
        {
          cloud?.Stop();
          DestroyEffect(fx);
        }
      });
    }
  }
}
