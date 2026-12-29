using MacroTools.ControlPoints;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.0: single damage handler for Brann and his Titan Watcher.
  // Pure multiplier helpers allow headless verification without the WC3 engine.
  internal static class DamageRules
  {
    private static trigger _dmgTrig;

    internal static void Setup()
    {
      if (_dmgTrig != null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      _dmgTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_dmgTrig, Player(i), EVENT_PLAYER_UNIT_DAMAGING, null);
      }

      TriggerRegisterPlayerUnitEvent(_dmgTrig, Player(PLAYER_NEUTRAL_AGGRESSIVE), EVENT_PLAYER_UNIT_DAMAGING, null);
      // 0.89.1: this runs for EVERY hit on the map -- first the cheap question whether it is any of our business
      TriggerAddAction(_dmgTrig, () =>
      {
        if (Concerns(GetEventDamageSource(), BlzGetEventDamageTarget()))
        {
          AiApi.Safe("brann damage rules", OnDamaging);
        }
      });
    }

    private static bool Concerns(unit src, unit dst)
    {
      return dst == AdventurerState.Hero || src == AdventurerState.Hero || src == AdventurerState.WatcherUnit
             || dst == AdventurerState.BeaconUnit || BrannSpells.WatchesHealing
             || BossFrame.IsBarOpen(dst) // E8 / Correction C: 90% DR on open Break Bar applies to allies too
             || (ContractEffects.ShieldOwner != null && GetOwningPlayer(dst) == ContractEffects.ShieldOwner);
    }

    internal static float ComputeBrannOutgoing(bool targetIsPlayer, bool targetIsHero, bool targetIsStructure,
      bool targetIsCp, int relicLevel, int collectionsDone)
    {
      if (targetIsCp)
      {
        return AdventurerConfig.DmgVsCp;
      }

      if (targetIsPlayer)
      {
        if (targetIsStructure)
        {
          return AdventurerConfig.DmgVsStructure;
        }

        return targetIsHero ? AdventurerConfig.DmgVsPlayerHero : AdventurerConfig.DmgVsPlayerUnit;
      }

      // PvE: creeps, constructs, bosses -> Relic Savant applies (B 9.2, G10)
      var bonus = 0f;
      if (relicLevel >= 1 && relicLevel <= AdventurerConfig.RelicBonusDmg.Length)
      {
        bonus = AdventurerConfig.RelicBonusDmg[relicLevel - 1];
      }

      var col = collectionsDone > AdventurerConfig.MaxCollectionBonusPct
        ? AdventurerConfig.MaxCollectionBonusPct
        : (collectionsDone < 0 ? 0 : collectionsDone);
      return 1f + bonus + col * 0.01f;
    }

    internal static float ComputeBrannIncoming(bool attackerIsPlayer, int relicLevel, int collectionsDone)
    {
      if (attackerIsPlayer)
      {
        return 1f;
      }

      var red = 0f;
      if (relicLevel >= 1 && relicLevel <= AdventurerConfig.RelicReduceTaken.Length)
      {
        red = AdventurerConfig.RelicReduceTaken[relicLevel - 1];
      }

      var col = collectionsDone > AdventurerConfig.MaxCollectionBonusPct
        ? AdventurerConfig.MaxCollectionBonusPct
        : (collectionsDone < 0 ? 0 : collectionsDone);
      var factor = 1f - red - col * 0.01f;
      return factor < 0.5f ? 0.5f : factor;
    }

    internal static float ComputeWatcherOutgoing(bool targetIsPlayer, bool targetIsStructure)
    {
      if (targetIsStructure)
      {
        return 0f;
      }

      return targetIsPlayer ? AdventurerConfig.WatcherVsPlayerUnit : 1f;
    }

    private static void OnDamaging()
    {
      if (!AdventurerState.Active)
      {
        return;
      }

      var src = GetEventDamageSource();
      var dst = BlzGetEventDamageTarget();
      if (src == null || dst == null)
      {
        return;
      }

      var dmg = GetEventDamage();
      if (dmg <= 0f)
      {
        return;
      }

      if (ContractEffects.IsShielded(dst))
      {
        BlzSetEventDamage(dmg * ContractEffects.ShieldFactor); // TH-3: ward stone burns round the seat
        return;
      }

      // E8 / Correction C: boss with open Break Bar takes 90% less damage from EVERY source (not invulnerable so Q hits)
      if (BossFrame.IsBarOpen(dst))
      {
        BlzSetEventDamage(dmg * 0.10f);
        return;
      }

      var srcType = GetUnitTypeId(src);
      var dstType = GetUnitTypeId(dst);

      // Track combat timestamps for Beacon out-of-combat heal and dismount Saddle Up on damage
      BrannSpells.NoteUnitDamaged(dst);
      if (dst == AdventurerState.Hero)
      {
        SaddleUp.OnHeroDamaged();
        World.LeaguePanel.OnBrannHit();
        HuntDirector.NoteHeroDamagedBy(src);
      }

      if (src == AdventurerState.Hero)
      {
        BrannAnim.NoteOwnAttack();
        BrannAnim.OnAttackTarget(src, dst);
        SaddleUp.Dismount(); // he fights: off the ram (a right-click attack is the order "smart", not "attack")
        Gadgets.OnBrannHit(dst);
      }

      if (srcType == AdventurerConfig.BrannHeroId && GetOwningPlayer(src) == AdventurerState.Owner)
      {
        Loadout.NoteCombat();
        // A14: Weak Point burst is an exact % of boss max HP; never multiply by Relic Savant or collections
        if (BossFrame.ApplyingWeakPointBurst)
        {
          return;
        }

        // D9: TH-2 supply wagons are owned by the aggressor player but take full PvE damage from Brann
        if (dstType == AdventurerConfig.SupplyWagonId)
        {
          return;
        }

        var dstOwner = GetPlayerId(GetOwningPlayer(dst));
        var isPlayer = dstOwner >= 0 && dstOwner < 24;
        if (AiApi.SafeCp(dstType) != null)
        {
          return; // Liberation halves his damage to control points; doing it here too left him a quarter
        }

        var isHero = IsUnitType(dst, UNIT_TYPE_HERO);
        var isStruct = IsUnitType(dst, UNIT_TYPE_STRUCTURE);
        var lvl = GetUnitAbilityLevel(src, AdventurerConfig.RelicSavantId);
        var mult = ComputeBrannOutgoing(isPlayer, isHero, isStruct, false, lvl, AdventurerState.CollectionsCompleted);
        BlzSetEventDamage(dmg * mult);
        return;
      }

      if (srcType == AdventurerConfig.WatcherUnitId && GetOwningPlayer(src) == AdventurerState.Owner)
      {
        var dstOwner = GetPlayerId(GetOwningPlayer(dst));
        var isPlayer = dstOwner >= 0 && dstOwner < 24;
        var isStruct = IsUnitType(dst, UNIT_TYPE_STRUCTURE);
        BlzSetEventDamage(dmg * ComputeWatcherOutgoing(isPlayer, isStruct));
        return;
      }

      if (dstType == AdventurerConfig.BrannHeroId && GetOwningPlayer(dst) == AdventurerState.Owner)
      {
        var srcOwner = GetPlayerId(GetOwningPlayer(src));
        var isPlayer = srcOwner >= 0 && srcOwner < 24;
        var lvl = GetUnitAbilityLevel(dst, AdventurerConfig.RelicSavantId);
        var mult = ComputeBrannIncoming(isPlayer, lvl, AdventurerState.CollectionsCompleted);
        if (mult < 0.999f)
        {
          BlzSetEventDamage(dmg * mult);
        }

        if (Gadgets.StoneformActive)
        {
          BlzSetEventDamage(GetEventDamage() * 0.5f);
        }
      }
    }
  }
}
