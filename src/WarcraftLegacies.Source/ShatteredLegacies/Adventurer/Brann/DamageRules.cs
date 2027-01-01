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
      return dst == AdventurerState.Hero || src == AdventurerState.Hero
             || BrannTalentHooks.IsWatcher(src) || BrannTalentHooks.IsWatcher(dst)
             || dst == AdventurerState.BeaconUnit || BrannSpells.WatchesHealing
             || BossFrame.IsBarOpen(dst) // E8 / Correction C: 90% DR on open Break Bar applies to allies too
             || GetUnitTypeId(dst) == AdventurerConfig.BossCuratorId
             || (BrannTalents.Has(BrannTalentDefs.ExplorersBanner) && AdventurerState.BeaconUnit != null && BrannSpells.IsInBeaconLight(GetUnitX(src), GetUnitY(src)))
             || BrannTalentHooks.HasAnyExposed()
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
      if (dmg <= 0f || BrannTalentHooks.ApplyingTalentBonusHit)
      {
        return;
      }

      if (ContractEffects.IsShielded(dst))
      {
        BlzSetEventDamage(dmg * ContractEffects.ShieldFactor); // TH-3: ward stone burns round the seat
        return;
      }

      var srcType = GetUnitTypeId(src);
      var dstType = GetUnitTypeId(dst);
      var isAttack = BlzGetEventIsAttack();
      var barOpen = BossFrame.IsBarOpen(dst);

      // 0.89.5: The Curator (nZ58) has 90% Physical DR; only magical Blunderbuss [Q] / spells deal full (+40%) damage
      if (dstType == AdventurerConfig.BossCuratorId && isAttack)
      {
        BlzSetEventDamage(dmg * 0.10f);
        if (src == AdventurerState.Hero && AdventurerState.IsHuman)
        {
          AdventurerUtil.FloatText(GetUnitX(dst), GetUnitY(dst), "Physical Resisted! Use [Q]!", 150, 200, 255, 1.2f);
        }

        return;
      }

      // E8 / Correction C: boss with open Break Bar takes 90% less damage from EVERY source (still allow Brann procs/dismount!)
      if (barOpen)
      {
        if (src == AdventurerState.Hero)
        {
          Loadout.NoteCombat();
          BrannAnim.NoteOwnAttack();
          BrannAnim.OnAttackTarget(src, dst);
          SaddleUp.Dismount();
          Gadgets.OnBrannHit(dst);
          BrannTalentHooks.OnBrannOutgoingHit(src, dst, dmg * 0.10f, true, false, false, isAttack, out var shatter);
          BlzSetEventDamage((dmg + shatter) * 0.10f);
          return;
        }

        BlzSetEventDamage(dmg * 0.10f);
        return;
      }

      if (dst == AdventurerState.Hero)
      {
        if (BrannTalentHooks.TryDodgeIncoming(dst, isAttack))
        {
          BlzSetEventDamage(0f);
          return;
        }

        BrannSpells.NoteUnitDamaged(dst, src);
        SaddleUp.OnHeroDamaged(dmg);
        HuntDirector.NoteHeroDamagedBy(src);
      }
      else
      {
        // Track combat timestamps for Beacon out-of-combat heal
        BrannSpells.NoteUnitDamaged(dst, src);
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
        var isBoss = BrannTalents.IsBossArmored(dst);
        var lvl = AdventurerState.RelicSavantRank;
        var baseMult = ComputeBrannOutgoing(isPlayer, isHero, isStruct, false, lvl, AdventurerState.CollectionsCompleted);
        var talentMult = BrannTalentHooks.OnBrannOutgoingHit(src, dst, dmg * baseMult, isBoss, isPlayer, isStruct, isAttack, out var flatBonus);
        BlzSetEventDamage(dmg * baseMult * talentMult + flatBonus);
        return;
      }

      if (BrannTalentHooks.IsWatcher(src) && GetOwningPlayer(src) == AdventurerState.Owner)
      {
        var dstOwner = GetPlayerId(GetOwningPlayer(dst));
        var isPlayer = dstOwner >= 0 && dstOwner < 24;
        var isStruct = IsUnitType(dst, UNIT_TYPE_STRUCTURE);
        var wMult = ComputeWatcherOutgoing(isPlayer, isStruct);
        if (!isStruct && wMult > 0f)
        {
          wMult *= BrannTalentHooks.AllyBannerOutgoingMult(src, dst)
                   * BrannTalentHooks.ExposedDamageMult(dst, isPlayer);
          if (isAttack)
          {
            BrannTalentHooks.OnCompanionHit(src, dst);
          }
        }

        BlzSetEventDamage(dmg * wMult);
        return;
      }

      if (BrannTalentHooks.IsWatcher(dst))
      {
        BrannTalentHooks.OnWatcherDamaged(dst, src, dmg, isAttack);
      }

      if (dstType == AdventurerConfig.BrannHeroId && GetOwningPlayer(dst) == AdventurerState.Owner)
      {
        var srcOwner = GetPlayerId(GetOwningPlayer(src));
        var isPlayer = srcOwner >= 0 && srcOwner < 24;
        var lvl = AdventurerState.RelicSavantRank;
        var mult = ComputeBrannIncoming(isPlayer, lvl, AdventurerState.CollectionsCompleted);
        var finalDmg = dmg * mult * BrannTalentHooks.BossFlashedFactor(src);
        if (Gadgets.StoneformActive)
        {
          finalDmg *= 0.5f;
        }

        finalDmg = BrannTalentHooks.OnBrannIncomingDamage(dst, src, finalDmg, isPlayer);
        if (finalDmg < dmg - 0.01f || finalDmg > dmg + 0.01f)
        {
          BlzSetEventDamage(finalDmg);
        }

        return;
      }

      // Allies benefiting from Explorer's Banner (Beacon light) or Weak Point Savant (Exposed)
      if (src != AdventurerState.Hero && !IsUnitType(dst, UNIT_TYPE_STRUCTURE))
      {
        var dstOwner = GetPlayerId(GetOwningPlayer(dst));
        var dstIsPlayer = dstOwner >= 0 && dstOwner < 24;
        var allyMult = BrannTalentHooks.AllyBannerOutgoingMult(src, dst)
                       * BrannTalentHooks.ExposedDamageMult(dst, dstIsPlayer);
        if (allyMult > 1.001f)
        {
          BlzSetEventDamage(dmg * allyMult);
        }
      }
    }
  }
}
