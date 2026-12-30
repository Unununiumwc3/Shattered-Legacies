using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.2: Brann's 6x3 Talent Tree state, level-up point grants, automatic Relic Savant (Lv 3/7/11/15),
  // Patch 3.0 native talent sync, League Panel fallback picker, and Ironforge Smith reset (150g).
  internal static class BrannTalents
  {
    internal const int ResetGoldCost = 150;

    internal static int[] Chosen = { -1, -1, -1, -1, -1, -1 }; // 0..2 per row, -1 = unpicked
    internal static int EarnedPoints;
    internal static int BossBonusPoints;
    internal static int LastProcessedLevel = 1;
    internal static bool NativePointsGranted;

    private static trigger _levelTrig;
    private static AiRepeat _syncTask;
    private static bool _appliedGritArmor;
    private static bool[] _appliedStats = new bool[BrannTalentDefs.Count];
    private static bool _presBear;
    private static bool _presDevilsaur;
    private static bool _presGlibb;
    private static bool _presClockwork;

    internal static void Setup()
    {
      if (_levelTrig != null || AdventurerState.Owner == null)
      {
        return;
      }

      BrannTalentDefs.EnsureIds();
      _levelTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_levelTrig, AdventurerState.Owner, EVENT_PLAYER_HERO_LEVEL, null);
      TriggerAddAction(_levelTrig, () => AiApi.Safe("brann talent lvl", OnHeroLevelUp));
      _syncTask = AiApi.Every("brann talent sync", 1f, TickSync);
      BrannTalentHooks.Setup();
    }

    internal static void Stop()
    {
      _syncTask?.Stop();
      _syncTask = null;
      BrannTalentHooks.Stop();
    }

    internal static bool Has(int talentIndex)
    {
      if (talentIndex < 0 || talentIndex >= BrannTalentDefs.Count)
      {
        return false;
      }

      var row = talentIndex / BrannTalentDefs.Cols;
      var col = talentIndex % BrannTalentDefs.Cols;
      return Chosen[row] == col;
    }

    internal static int SpentPoints()
    {
      var n = 0;
      for (var r = 0; r < BrannTalentDefs.Rows; r++)
      {
        if (Chosen[r] >= 0) n++;
      }

      return n;
    }

    internal static int UnspentPoints()
    {
      var u = EarnedPoints - SpentPoints();
      return u > 0 ? u : 0;
    }

    internal static bool IsRowUnlocked(int row)
    {
      if (row < 0 || row >= BrannTalentDefs.Rows) return false;
      if (EarnedPoints > row) return true;
      var hero = AdventurerState.Hero;
      var lvl = hero != null && GetUnitTypeId(hero) != 0 ? GetHeroLevel(hero) : LastProcessedLevel;
      return lvl >= BrannTalentDefs.UnlockLevels[row];
    }

    internal static bool IsBossArmored(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return false;
      }

      if (BossFrame.FindByUnit(u) != null)
      {
        return true;
      }

      BrannTalentDefs.EnsureIds();
      var tid = GetUnitTypeId(u);
      for (var i = 0; i < BrannTalentDefs.WorldBossTypeIds.Length; i++)
      {
        if (BrannTalentDefs.WorldBossTypeIds[i] == tid)
        {
          return true;
        }
      }

      return false;
    }

    internal static bool IsBossArmoredType(int unitTypeId)
    {
      BrannTalentDefs.EnsureIds();
      for (var i = 0; i < BrannTalentDefs.WorldBossTypeIds.Length; i++)
      {
        if (BrannTalentDefs.WorldBossTypeIds[i] == unitTypeId)
        {
          return true;
        }
      }

      return unitTypeId == AdventurerConfig.BossIronayaId
             || unitTypeId == AdventurerConfig.BossStitchesId
             || unitTypeId == AdventurerConfig.BossThermapluggId
             || unitTypeId == AdventurerConfig.BossImmoltharId
             || unitTypeId == AdventurerConfig.BossSivaraId
             || unitTypeId == AdventurerConfig.BossBehemothId
             || unitTypeId == AdventurerConfig.BossSjonnirId;
    }

    // Pure level milestone helper (shared by live hero level-up and headless tests)
    internal static int ComputeSavantRankForLevel(int level)
    {
      var rank = 0;
      for (var i = 0; i < BrannTalentDefs.SavantLevels.Length; i++)
      {
        if (level >= BrannTalentDefs.SavantLevels[i]) rank++;
      }

      return rank;
    }

    internal static int ComputePointsForLevel(int level)
    {
      var pts = 0;
      for (var i = 0; i < BrannTalentDefs.UnlockLevels.Length; i++)
      {
        if (level >= BrannTalentDefs.UnlockLevels[i]) pts++;
      }

      return pts;
    }

    internal static void SyncForLevel(unit hero, int newLevel)
    {
      if (newLevel <= LastProcessedLevel)
      {
        return;
      }

      var prevSavant = AdventurerState.RelicSavantRank;
      var nextSavant = ComputeSavantRankForLevel(newLevel);
      if (nextSavant > prevSavant)
      {
        var delta = nextSavant - prevSavant;
        AdventurerState.RelicSavantRank = nextSavant;
        if (hero != null && GetUnitTypeId(hero) != 0)
        {
          var sp = GetHeroSkillPoints(hero);
          var take = delta > sp ? sp : delta;
          if (take > 0)
          {
            UnitModifySkillPoints(hero, -take);
          }

          if (AdventurerState.IsHuman)
          {
            AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero),
              "Relic Savant " + I2S(nextSavant), 130, 220, 255, 2.5f);
          }
        }
      }

      var nextPts = ComputePointsForLevel(newLevel) + BossBonusPoints;
      if (nextPts > BrannTalentDefs.Rows)
      {
        nextPts = BrannTalentDefs.Rows;
      }

      if (nextPts > EarnedPoints)
      {
        var gained = nextPts - EarnedPoints;
        EarnedPoints = nextPts;
        GrantPointsToHero(hero, gained, "Talent point unlocked (" + I2S(UnspentPoints()) + " available)! Pick a talent in your Backpack or Explorers' League -> Talents.");
      }

      LastProcessedLevel = newLevel;
      LeaguePanel.Refresh();
    }

    // Defeating a boss accelerates Brann's talent progression (+1 early point, capped at 6 total rows).
    internal static void GrantBossBonusPoint(unit hero, string bossName)
    {
      BossBonusPoints++;
      if (EarnedPoints >= BrannTalentDefs.Rows)
      {
        return;
      }

      EarnedPoints++;
      GrantPointsToHero(hero, 1, bossName + " defeated: +1 early Talent point (" + I2S(UnspentPoints()) + " available)!");
      LeaguePanel.Refresh();
    }

    private static void GrantPointsToHero(unit hero, int gained, string msg)
    {
      if (AdventurerState.IsHuman)
      {
        if (HeroBag.IsPatch3 && hero != null && GetUnitTypeId(hero) != 0)
        {
          for (var k = 0; k < gained; k++)
          {
            if (HeroBag.GrantTalentPoint(hero))
            {
              NativePointsGranted = true;
            }
          }
        }

        Tell.NoteBrann(msg);
      }
      else
      {
        ApplyBotPicks(hero);
      }
    }

    private static void OnHeroLevelUp()
    {
      var u = GetTriggerUnit();
      if (u == null || u != AdventurerState.Hero)
      {
        return;
      }

      SyncForLevel(u, GetHeroLevel(u));
    }

    internal static void ApplyBotPicks(unit hero)
    {
      for (var r = 0; r < BrannTalentDefs.Rows; r++)
      {
        if (Chosen[r] < 0 && IsRowUnlocked(r) && UnspentPoints() > 0)
        {
          Pick(hero, r, BrannTalentDefs.BotPicks[r], false);
        }
      }
    }

    // Pick a talent via League Panel, testkit, bot, or engine sync.
    internal static bool Pick(unit hero, int row, int col, bool announce = true)
    {
      if (row < 0 || row >= BrannTalentDefs.Rows || col < 0 || col >= BrannTalentDefs.Cols)
      {
        return false;
      }

      if (Chosen[row] >= 0)
      {
        return false;
      }

      if (UnspentPoints() <= 0)
      {
        return false;
      }

      Chosen[row] = col;
      ReapplyStaticStats(hero);
      if (announce && AdventurerState.IsHuman)
      {
        var idx = row * BrannTalentDefs.Cols + col;
        Tell.NoteBrann("Talent learned: " + BrannTalentDefs.Names[idx] + " - " + BrannTalentDefs.ShortTips[idx]);
      }

      LeaguePanel.Refresh();
      return true;
    }

    // Keeps level milestones in sync and polls native Patch 3.0 talent abilities (AZ80..AZ8h)
    // in case the player picked directly inside the 3.0 Backpack's Talent Tree tab.
    private static void TickSync()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerState.Active || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      var curLvl = GetHeroLevel(hero);
      if (curLvl > LastProcessedLevel)
      {
        SyncForLevel(hero, curLvl);
      }

      if (!HeroBag.IsPatch3)
      {
        return;
      }

      BrannTalentDefs.EnsureIds();
      var changed = false;
      for (var r = 0; r < BrannTalentDefs.Rows; r++)
      {
        if (Chosen[r] >= 0) continue;
        for (var c = 0; c < BrannTalentDefs.Cols; c++)
        {
          var idx = r * BrannTalentDefs.Cols + c;
          if (GetUnitAbilityLevel(hero, BrannTalentDefs.AbilIds[idx]) > 0)
          {
            Chosen[r] = c;
            changed = true;
            if (AdventurerState.IsHuman)
            {
              Tell.NoteBrann("Talent learned: " + BrannTalentDefs.Names[idx] + " - " + BrannTalentDefs.ShortTips[idx]);
            }

            break;
          }
        }
      }

      if (changed)
      {
        ReapplyStaticStats(hero);
        LeaguePanel.Refresh();
      }

      SyncCompanionPresence(hero);
    }

    internal static void SyncCompanionPresence(unit hero)
    {
      if (!HeroBag.IsPatch3 || hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      BrannTalentDefs.EnsureIds();
      AdventurerConfig.EnsureIds();
      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var r2 = 900f * 900f;
      var w1 = AdventurerState.WatcherUnit;
      var w2 = AdventurerState.WatcherUnit2;

      var wantBear = AdventurerUtil.IsAlive(w1) && AdventurerUtil.DistSq(hx, hy, GetUnitX(w1), GetUnitY(w1)) <= r2;
      var w2Near = AdventurerUtil.IsAlive(w2) && AdventurerUtil.DistSq(hx, hy, GetUnitX(w2), GetUnitY(w2)) <= r2;
      var w2Type = w2Near ? GetUnitTypeId(w2) : 0;
      var wantDino = w2Type == AdventurerConfig.DevilsaurUnitId;
      var wantGlibb = w2Type == AdventurerConfig.GlibbUnitId;
      var wantClock = w2Type == AdventurerConfig.ClockworkUnitId;

      if (wantBear != _presBear)
      {
        if (wantBear) UnitAddAbility(hero, BrannTalentDefs.PresenceBearId);
        else UnitRemoveAbility(hero, BrannTalentDefs.PresenceBearId);
        _presBear = wantBear;
      }

      if (wantDino != _presDevilsaur)
      {
        if (wantDino) UnitAddAbility(hero, BrannTalentDefs.PresenceDevilsaurId);
        else UnitRemoveAbility(hero, BrannTalentDefs.PresenceDevilsaurId);
        _presDevilsaur = wantDino;
      }

      if (wantGlibb != _presGlibb)
      {
        if (wantGlibb) UnitAddAbility(hero, BrannTalentDefs.PresenceGlibbId);
        else UnitRemoveAbility(hero, BrannTalentDefs.PresenceGlibbId);
        _presGlibb = wantGlibb;
      }

      if (wantClock != _presClockwork)
      {
        if (wantClock) UnitAddAbility(hero, BrannTalentDefs.PresenceClockworkId);
        else UnitRemoveAbility(hero, BrannTalentDefs.PresenceClockworkId);
        _presClockwork = wantClock;
      }
    }

    internal static void ReapplyStaticStats(unit hero)
    {
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      // Dwarven Grit: +6 Armor applied symmetrically
      var wantArmor = Has(BrannTalentDefs.DwarvenGrit);
      if (wantArmor != _appliedGritArmor)
      {
        var cur = BlzGetUnitRealField(hero, UNIT_RF_DEFENSE);
        BlzSetUnitRealField(hero, UNIT_RF_DEFENSE, cur + (wantArmor ? 6f : -6f));
        _appliedGritArmor = wantArmor;
      }

      // Modest native Patch 3.0 secondary stat passives (100% distinct IDs per talent, reflected in ASde)
      if (HeroBag.IsPatch3)
      {
        BrannTalentDefs.EnsureIds();
        for (var i = 0; i < BrannTalentDefs.Count; i++)
        {
          var want = Has(i);
          if (want == _appliedStats[i]) continue;
          var idA = BrannTalentDefs.StatIdsA[i];
          var idB = BrannTalentDefs.StatIdsB[i];
          if (want)
          {
            if (idA != 0) UnitAddAbility(hero, idA);
            if (idB != 0) UnitAddAbility(hero, idB);
          }
          else
          {
            if (idA != 0) UnitRemoveAbility(hero, idA);
            if (idB != 0) UnitRemoveAbility(hero, idB);
          }

          _appliedStats[i] = want;
        }
      }

      // Trailblazer move speed flows through SaddleUp.FootMoveSpeed
      if (!AdventurerState.Mounted && AdventurerUtil.IsAlive(hero))
      {
        SetUnitMoveSpeed(hero, SaddleUp.FootMoveSpeed(hero));
      }

      // League Quartermaster increases Field Flask max sips to 5
      Loadout.RefillFieldFlask(hero, false);
    }

    internal static bool ResetAll(unit hero, bool chargeGold)
    {
      if (SpentPoints() == 0)
      {
        return false;
      }

      if (chargeGold && AdventurerState.Owner != null)
      {
        var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
        if (gold < ResetGoldCost)
        {
          if (AdventurerUtil.IsAlive(hero))
          {
            AdventurerUtil.FloatError(hero, "Needs " + I2S(ResetGoldCost) + "g");
          }

          return false;
        }

        SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, gold - ResetGoldCost);
      }

      BrannTalentDefs.EnsureIds();
      if (hero != null && GetUnitTypeId(hero) != 0 && HeroBag.IsPatch3)
      {
        HeroBag.ResetTalents(hero);
      }

      for (var r = 0; r < BrannTalentDefs.Rows; r++)
      {
        if (Chosen[r] >= 0 && hero != null && GetUnitTypeId(hero) != 0 && HeroBag.IsPatch3)
        {
          var idx = r * BrannTalentDefs.Cols + Chosen[r];
          UnitRemoveAbility(hero, BrannTalentDefs.AbilIds[idx]);
        }

        Chosen[r] = -1;
      }

      BrannTalentHooks.ResetRuntimeState();
      ReapplyStaticStats(hero);
      EquipEffects.Reapply(hero);
      if (AdventurerState.BeaconUnit != null && GetUnitTypeId(AdventurerState.BeaconUnit) != 0)
      {
        UnitRemoveAbility(AdventurerState.BeaconUnit, AdventurerConfig.BannerAuraAbilId);
      }

      if (AdventurerState.IsHuman)
      {
        Tell.NoteBrann("Talents reset! " + I2S(UnspentPoints()) + " point(s) ready to spend in Explorers' League -> Talents.");
      }

      LeaguePanel.Refresh();
      return true;
    }

    internal static float MoveSpeedBonus() => Has(BrannTalentDefs.Trailblazer) ? 30f : 0f;
    internal static float MountChannelReduction() => Has(BrannTalentDefs.Trailblazer) ? 1f : 0f;
    internal static float MountCooldownSec() => Has(BrannTalentDefs.Trailblazer) ? 4f : 8f;
    internal static float DismountDamageFloor() => Has(BrannTalentDefs.Trailblazer) ? 40f : 0f;
    internal static float TravelSpeedFactor() => Has(BrannTalentDefs.LeagueQuartermaster) ? 0.60f : 1f;
    internal static int ContractBonusFavor() => Has(BrannTalentDefs.LeagueQuartermaster) ? 1 : 0;
    internal static int FieldFlaskMaxSips() => Has(BrannTalentDefs.LeagueQuartermaster) ? 5 : 3;
    internal static float FieldFlaskHealTotal() => Has(BrannTalentDefs.LeagueQuartermaster) ? 250f : 200f;
    internal static float FieldFlaskManaTotal() => Has(BrannTalentDefs.LeagueQuartermaster) ? 75f : 60f;
    internal static float SurveyCooldownScale() => Has(BrannTalentDefs.MasterArchaeologist) ? 0.5f : 1f;
    internal static float DigGlitterBase() => Has(BrannTalentDefs.MasterArchaeologist) ? 550f : 300f;
    internal static int DigBonusRelicChancePct() => Has(BrannTalentDefs.MasterArchaeologist) ? 30 : 0;
    internal static float DigXpMult() => Has(BrannTalentDefs.MasterArchaeologist) ? 1.5f : 1f;
    internal static float WeakPointDurationSec() => Has(BrannTalentDefs.WeakPointSavant) ? 7.0f : BossConfig.WeakPointDurationSec;
    internal static float WeakPointBrannPct() => Has(BrannTalentDefs.WeakPointSavant) ? 0.08f : BossConfig.WeakPointBrannPct;
    internal static float WeakPointAllyBonus() => Has(BrannTalentDefs.WeakPointSavant) ? 1.50f : BossConfig.WeakPointAllyBonus;
    internal static float WatcherDurationBase() => Has(BrannTalentDefs.AncientVigil) ? 70f : AdventurerConfig.WatcherDuration;
    internal static float WatcherHpMult() => Has(BrannTalentDefs.RunedCarapace) ? 1.45f : 1.0f;
    internal static float BossTelegraphTakenFactor() => Has(BrannTalentDefs.DwarvenGrit) ? 0.75f : 1.0f;
    internal static float WatcherBossAoeFactor() => Has(BrannTalentDefs.RunedCarapace) ? 0.60f : 1.0f;

    internal static void ResetForTest()
    {
      Stop();
      for (var r = 0; r < BrannTalentDefs.Rows; r++)
      {
        Chosen[r] = -1;
      }

      EarnedPoints = 0;
      BossBonusPoints = 0;
      LastProcessedLevel = 1;
      NativePointsGranted = false;
      _appliedGritArmor = false;
      for (var i = 0; i < _appliedStats.Length; i++)
      {
        _appliedStats[i] = false;
      }

      _presBear = false;
      _presDevilsaur = false;
      _presGlibb = false;
      _presClockwork = false;
      BrannTalentHooks.ResetRuntimeState();
    }
  }
}
