using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.MetaBased;
using WarcraftLegacies.Source.Objectives.TurnBased;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.DarkIron;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.84.0 (N64): Fireland Invasion owned by Ahn'Qiraj (Turn 8 research on Temple of Ahn'Qiraj or Turn 15 guaranteed).
  // 0.85.5 (maintainer): WL's Blackrock Ragnaros summoning pedestal stays -- the level-12 boss is back (Ragnaros twice
  // is fine: the invasion comes before anyone reaches level 12). Always launches at
  // Turn 15 even if C'Thun fell earlier, bringing Sulfuron Spire, fire invasion waves, and an uncontrollable marching
  // Ragnaros (0.85.2: the HERO U02K "Lord of the Firelands", Skywall's Ragnaros before 0.84 -- not WL's creep boss N00D;
  // no items since 0.85.5) that attack-moves toward Nordrassil. If Dark Iron deals the killing blow to
  // Ragnaros, Shadowforge unlocks Core Hounds (n0CG) and Fire Wyrms (n0CF) at the Forge (hZi9).
  internal static class FirelandInvasionEvent
  {
    private const float NordrassilX = -9788f;
    private const float NordrassilY = 11040f;
    private const float RagnarosSpawnX = -11136f;
    private const float RagnarosSpawnY = 4736f;

    private static List<unit> _sulfuronUnits = new();
    private static bool _launched;

    // 0.89.1 (EV-3 "Hydraxian Waters"): what Brann's contract changes about the invasion
    internal static bool SmallerWave;
    internal static bool WeakerRagnaros;
    internal static bool LateMarch;
    private const float LateSeconds = 60f;
    private static bool _held; // the march has not begun yet
    internal static bool Launched => _launched;

    private static bool _darkIronRewarded;
    private static unit _ragnarosUnit;
    private static AiRepeat _marchRepeat;
    private static bool _issuingOrder;

    internal static void Setup()
    {
      _sulfuronUnits = Regions.SulfuronSpire.PrepareUnitsForRescue(RescuePreparationMode.HideAll);

      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("fireland invasion setup", Init);
      });
    }

    private static void Init()
    {
      if (FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq))
      {
        aq.AddQuest(new QuestOldGodsFirelandInvasion());
      }

      GameTimeManager.RegisterOnTurn(8, () => AiApi.Safe("fireland turn 8", UnlockEarlyResearch), null, "fireland_turn8");
      GameTimeManager.RegisterOnTurn(15, () => AiApi.Safe("fireland turn 15", EnsureLaunched), null, "fireland_turn15");
    }

    private static void UnlockEarlyResearch()
    {
      if (_launched)
      {
        return;
      }

      if (!FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq) || aq.Player == null)
      {
        return;
      }

      aq.ModObjectLimit(Objects084.ResearchFirelandInvasion, 1);

      if (!AiApi.IsBot(aq.Player))
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, aq.Player, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (UnitAlive(u) && GetUnitTypeId(u) == UNIT_N05A_TEMPLE_OF_AHN_QIRAJ_CTHUN_OTHER)
        {
          AiApi.FreeOrder(aq.Player, u, Objects084.ResearchFirelandInvasion);
          break;
        }
      }

      DestroyGroup(g);
    }

    private static void EnsureLaunched()
    {
      if (_launched)
      {
        return;
      }

      FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq);
      Launch(aq);
    }

    internal static void Launch(Faction aq)
    {
      if (_launched)
      {
        return;
      }

      _launched = true;

      var invader = aq != null && aq.ScoreStatus != ScoreStatus.Defeated && aq.Player != null
        ? aq.Player
        : player.NeutralAggressive;

      if (aq != null && invader != player.NeutralAggressive)
      {
        aq.ModObjectLimit(Objects084.ResearchFirelandInvasion, -Faction.Unlimited);
        aq.ModObjectLimit(UNIT_N0CG_CORE_HOUND_RAGNAROS, 12);
        aq.ModObjectLimit(UNIT_N0CF_FIRE_WYRM_RAGNAROS, 2);
        aq.ModObjectLimit(UPGRADE_RELS_MAGMA_HEART_ELEMENTAL, Faction.Unlimited);
        aq.ModObjectLimit(UPGRADE_RELD_MAGMA_FIRE_ELEMENTAL, Faction.Unlimited);
      }

      // Rescue Sulfuron Spire (swSS)
      for (var i = 0; i < _sulfuronUnits.Count; i++)
      {
        var u = _sulfuronUnits[i];
        if (u != null && u.Alive && u.Owner == player.NeutralPassive)
        {
          u.Rescue(invader);
        }
      }

      // Reset Druids CP levels to 0 (matches WL's Fireland Invasion)
      if (FactionManager.TryGetFactionByName("Druids", out var druids) && druids.Player != null)
      {
        foreach (var cp in druids.Player.GetPlayerData().ControlPoints)
        {
          cp.ControlLevel = 0;
        }
      }

      _held = LateMarch;
      if (_held)
      {
        var hold = CreateTimer();
        TimerStart(hold, LateSeconds, false, () =>
        {
          DestroyTimer(hold);
          _held = false;
          AiApi.Safe("fireland late march", OrderRagnarosMarch);
        });
      }

      // Spawn invasion waves across Hyjal (no Skywall workers)
      var rects = new[]
      {
        Regions.Invasion1, Regions.Invasion2, Regions.Invasion3,
        Regions.Invasion4, Regions.Invasion5, Regions.Invasion6
      };
      for (var i = 0; i < rects.Length; i++)
      {
        var pos = rects[i].GetRandomPoint();
        pos.RemoveDestructablesInRadius(250f);
        var perGroup = SmallerWave ? 2 : 3;
        SpawnWaveGroup(invader, UNIT_N0CG_CORE_HOUND_RAGNAROS, perGroup, pos.X, pos.Y);
        SpawnWaveGroup(invader, UNIT_VSW0_FIRE_ELEMENTAL_SKYWALL, perGroup, pos.X, pos.Y);
      }

      SpawnRagnaros(invader);
      RosterSwap.Announce(
        "|cffff5522The Firelands erupt across Mount Hyjal! Ragnaros marches on Nordrassil to burn the World Tree!|r");
    }

    private static void SpawnWaveGroup(player owner, int unitType, int count, float x, float y)
    {
      for (var i = 0; i < count; i++)
      {
        var u = CreateUnit(owner, unitType, x, y, 90f);
        if (u != null)
        {
          RemoveGuardPosition(u);
          if (!_held)
          {
            IssuePointOrder(u, "attack", NordrassilX, NordrassilY);
            continue;
          }

          var late = CreateTimer();
          TimerStart(late, LateSeconds, false, () =>
          {
            DestroyTimer(late);
            if (UnitAlive(u))
            {
              IssuePointOrder(u, "attack", NordrassilX, NordrassilY);
            }
          });
        }
      }
    }

    // 0.85.2 (maintainer): the invasion's Ragnaros is the HERO that belonged to Skywall (U02K), not the creep boss of WL's
    // pedestal (N00D, AllLegends.Neutral.Ragnaros). 0.85.5: he carries no items and the boss keeps its Sulfuras -- the
    // pedestal stays, so the boss can still be summoned at level 12. His own legend name, so the two never mix.
    private static LegendaryHero? _ragnarosHero;

    private static LegendaryHero RagnarosHero()
    {
      if (_ragnarosHero != null)
      {
        return _ragnarosHero;
      }

      _ragnarosHero = new LegendaryHero("Ragnaros, Lord of the Firelands")
      {
        UnitType = UNIT_U02K_LORD_OF_THE_FIRELANDS_SKYWALL,
        DeathMessage = "Ragnaros, the King of Fire and Lord of the Firelands, has been extinguished.",
        StartingXp = AllLegends.Neutral.Ragnaros.StartingXp
      };
      LegendaryHeroManager.Register(_ragnarosHero);
      return _ragnarosHero;
    }

    private static void SpawnRagnaros(player invader)
    {
      var legend = RagnarosHero();
      legend.PermaDies = true;
      legend.ForceCreate(invader, new Point(RagnarosSpawnX, RagnarosSpawnY), 90f);
      _ragnarosUnit = legend.Unit;
      if (_ragnarosUnit == null)
      {
        return;
      }

      RemoveGuardPosition(_ragnarosUnit);
      if (WeakerRagnaros)
      {
        BlzSetUnitMaxHP(_ragnarosUnit, R2I(BlzGetUnitMaxHP(_ragnarosUnit) * 0.85f));
      }

      DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Other\BreathOfFire\BreathOfFireMissile.mdl",
        RagnarosSpawnX, RagnarosSpawnY));
      OrderRagnarosMarch();

      // Override manual player orders so Ragnaros stays an unstoppable force marching on Nordrassil.
      var ord = CreateTrigger();
      TriggerRegisterUnitEvent(ord, _ragnarosUnit, EVENT_UNIT_ISSUED_POINT_ORDER);
      TriggerRegisterUnitEvent(ord, _ragnarosUnit, EVENT_UNIT_ISSUED_ORDER);
      TriggerRegisterUnitEvent(ord, _ragnarosUnit, EVENT_UNIT_ISSUED_TARGET_ORDER);
      TriggerAddAction(ord, () =>
      {
        if (_issuingOrder || _ragnarosUnit == null || !UnitAlive(_ragnarosUnit))
        {
          return;
        }

        var id = GetIssuedOrderId();
        if (id == OrderId("attack") || id == OrderId("smart") || id == OrderId("move")
          || id == OrderId("stop") || id == OrderId("holdposition") || id == OrderId("patrol"))
        {
          OrderRagnarosMarch();
        }
      });

      var death = CreateTrigger();
      TriggerRegisterUnitEvent(death, _ragnarosUnit, EVENT_UNIT_DEATH);
      TriggerAddAction(death, () => AiApi.Safe("ragnaros death", OnRagnarosDeath));

      _marchRepeat = AiApi.Every("ragnaros march", 2f, TickRagnarosMarch);
    }

    private static void OrderRagnarosMarch()
    {
      if (_ragnarosUnit == null || !UnitAlive(_ragnarosUnit))
      {
        return;
      }

      _issuingOrder = true;
      if (_held)
      {
        IssueImmediateOrder(_ragnarosUnit, "holdposition"); // EV-3: he stands at the spire until the runes are hot again
        _issuingOrder = false;
        return;
      }

      IssuePointOrder(_ragnarosUnit, "attack", NordrassilX, NordrassilY);
      _issuingOrder = false;
    }

    private static void TickRagnarosMarch()
    {
      if (_ragnarosUnit == null || !UnitAlive(_ragnarosUnit))
      {
        _marchRepeat?.Stop();
        _marchRepeat = null;
        return;
      }

      if (GetUnitCurrentOrder(_ragnarosUnit) == 0)
      {
        OrderRagnarosMarch();
      }
    }

    private static void OnRagnarosDeath()
    {
      _marchRepeat?.Stop();
      _marchRepeat = null;

      RosterSwap.Announce("|cffff8844Ragnaros is driven back into the Firelands!|r");

      if (_darkIronRewarded)
      {
        return;
      }

      var killer = GetKillingUnit();
      var kp = killer != null ? GetOwningPlayer(killer) : null;
      var faction = kp != null ? kp.GetPlayerData()?.Faction : null;
      if (faction == null || faction.Name != DarkIronFaction.FactionName)
      {
        return;
      }

      _darkIronRewarded = true;
      faction.ModObjectLimit(UNIT_N0CG_CORE_HOUND_RAGNAROS, 12);
      faction.ModObjectLimit(UNIT_N0CF_FIRE_WYRM_RAGNAROS, 2);
      faction.ModObjectLimit(UPGRADE_RELS_MAGMA_HEART_ELEMENTAL, Faction.Unlimited);
      faction.ModObjectLimit(UPGRADE_RELD_MAGMA_FIRE_ELEMENTAL, Faction.Unlimited);
      RosterSwap.Announce(
        "|cffff6633The Dark Iron have slain the Firelord! Shadowforge can now train Core Hounds and Fire Wyrms at the Forge.|r");
    }
  }

  internal sealed class QuestOldGodsFirelandInvasion : QuestData
  {
    internal QuestOldGodsFirelandInvasion() : base(
      "Fireland Invasion",
      "The Old Gods summon the Firelands to Mount Hyjal. Research Fireland Invasion at the Temple of Ahn'Qiraj from Turn 8 onward, or wait for Turn 15, to unleash Sulfuron Spire and Ragnaros against Nordrassil.",
      @"ReplaceableTextures\CommandButtons\BTNFireLandStrike.blp")
    {
      AddObjective(new ObjectiveTurn(8));
      AddObjective(new ObjectiveEitherOf(
        new ObjectiveResearch(Objects084.ResearchFirelandInvasion, UNIT_N05A_TEMPLE_OF_AHN_QIRAJ_CTHUN_OTHER),
        new ObjectiveTurn(15)));
      Global = true;
    }

    public override string RewardFlavour =>
      "Sulfuron Spire rises in Hyjal and Ragnaros marches upon the World Tree!";

    protected override string RewardDescription =>
      "Gain Sulfuron Spire, Core Hounds and Fire Wyrms, unleash fire elemental waves across Hyjal, reset the Druids' Control Points, and summon Ragnaros to march on Nordrassil";

    protected override void OnComplete(Faction completingFaction) => FirelandInvasionEvent.Launch(completingFaction);
  }
}
