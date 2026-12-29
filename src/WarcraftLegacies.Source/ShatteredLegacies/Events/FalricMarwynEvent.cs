using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Scourge.Quests;
using WarcraftLegacies.Source.Objectives.QuestBased;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.89.2: Captains Falric and Marwyn across Arthas's timelines.
  /// - Lordaeron (Hart/Harf): A056 "Call the Captains" summons Captain Falric and Captain Marwyn for 60 s.
  ///   Level 1-4 unlocks 0/1/2/3 abilities on Captains (+100 HP, +4 dmg per level). Once Arthas becomes High King
  ///   (Harf), they promote to Royal Commanders (+20% HP/dmg and 1/2/3/4 unlocked abilities).
  /// - Scourge / Lich King: Quest "Lords of Reflection" restores 250 max mana on the Frozen Throne and grants a
  ///   100-mana active ability summoning Risen Lords Falric and Marwyn (full 4-ability kit) for 60 s.
  /// </summary>
  internal static class FalricMarwynEvent
  {
    private const float SummonDuration = 60f;
    private const int ThroneMaxMana = 250;
    private const float ThroneStartMana = 150f;
    private const float ThroneManaRegenPerSec = 2.0f;
    private const float ThroneSummonMana = 100f;
    private const float ThroneCooldown = 90f;
    private const string FxLight = "Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl";
    private const string FxDark = "Abilities\\Spells\\Undead\\DarkSummoning\\DarkSummonTarget.mdl";

    private static bool _reflectionUnlocked;
    private static float _botClock;
    private static float _botNextCast;
    private static AiRepeat _throneTick;
    private static unit[] _livingFalric = new unit[24];
    private static unit[] _livingMarwyn = new unit[24];

    internal static void Setup()
    {
      var trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(trig, Player(i), EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      }

      TriggerAddAction(trig, OnSpellEffect);

      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("falric marwyn quest setup", AttachScourgeQuest);
      });
    }

    private static void AttachScourgeQuest()
    {
      if (!FactionManager.TryGetFactionByName("Scourge", out var scourge))
      {
        return;
      }

      var asc = scourge.GetQuestByType<QuestLichKingArthas>();
      scourge.AddQuest(new QuestLordsOfReflection(asc));
    }

    private static void OnSpellEffect()
    {
      var ab = GetSpellAbilityId();
      var caster = GetTriggerUnit();
      if (ab == ABILITY_A056_CALL_ROYAL_GUARD_ARTHAS)
      {
        AiApi.Safe("call the captains", () => CastCallCaptains(caster));
      }
      else if (ab == Objects0893.SummonLordsOfReflection)
      {
        AiApi.Safe("summon lords of reflection", () => CastThroneSummon(caster));
      }
    }

    private static void DismissCaptain(unit prev)
    {
      if (prev != null && GetUnitTypeId(prev) != 0 && GetUnitState(prev, UNIT_STATE_LIFE) > 0.405f)
      {
        // A13 / LESSONS 4: dismiss safely without synchronous RemoveUnit inside SPELL_EFFECT
        UnitApplyTimedLife(prev, FourCC("BTLF"), 0.01f);
      }
    }

    private static void CastCallCaptains(unit caster)
    {
      if (caster == null || GetUnitTypeId(caster) == 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      var pid = GetPlayerId(owner);
      if (pid >= 0 && pid < 24)
      {
        DismissCaptain(_livingFalric[pid]);
        DismissCaptain(_livingMarwyn[pid]);
      }

      var level = GetUnitAbilityLevel(caster, ABILITY_A056_CALL_ROYAL_GUARD_ARTHAS);
      if (level < 1)
      {
        level = 1;
      }

      var promoted = GetUnitTypeId(caster) == UNIT_HARF_HIGH_KING_LORDAERON_HIGH_KING;
      var x = GetUnitX(caster);
      var y = GetUnitY(caster);
      var face = GetUnitFacing(caster);

      var falric = SpawnLivingCaptain(owner, Objects0893.CaptainFalric, x - 75f, y, face, level, promoted, true);
      var marwyn = SpawnLivingCaptain(owner, Objects0893.CaptainMarwyn, x + 75f, y, face, level, promoted, false);
      if (pid >= 0 && pid < 24)
      {
        _livingFalric[pid] = falric;
        _livingMarwyn[pid] = marwyn;
      }
    }

    private static unit SpawnLivingCaptain(player owner, int unitType, float x, float y, float face,
      int level, bool promoted, bool isFalric)
    {
      var u = CreateUnit(owner, unitType, x, y, face);
      UnitApplyTimedLife(u, FourCC("BTLF"), SummonDuration);
      DestroyEffect(AddSpecialEffectTarget(FxLight, u, "origin"));

      var baseHp = BlzGetUnitMaxHP(u) + (level - 1) * 100;
      var baseDmg = BlzGetUnitBaseDamage(u, 0) + (level - 1) * 4;
      if (promoted)
      {
        baseHp = baseHp * 120 / 100;
        baseDmg = baseDmg * 120 / 100;
        BlzSetUnitName(u, isFalric ? "Royal Commander Falric" : "Royal Commander Marwyn");
      }

      BlzSetUnitMaxHP(u, baseHp);
      SetUnitState(u, UNIT_STATE_LIFE, baseHp);
      BlzSetUnitBaseDamage(u, baseDmg, 0);

      // Captain: L1=0, L2=1, L3=2, L4=3 abilities (2 passive + 1 active)
      // Royal Commander: L1=1, L2=2, L3=3, L4=4 abilities (2 passive + 2 active)
      var unlock = promoted ? level : level - 1;
      if (isFalric)
      {
        if (unlock >= 1) UnitAddAbility(u, Objects0893.FalricPlating);
        if (unlock >= 2) UnitAddAbility(u, Objects0893.FalricBulwark);
        if (unlock >= 3) UnitAddAbility(u, Objects0893.FalricSlam);
        if (unlock >= 4) UnitAddAbility(u, Objects0893.FalricTaunt);
      }
      else
      {
        if (unlock >= 1) UnitAddAbility(u, Objects0893.MarwynCleave);
        if (unlock >= 2) UnitAddAbility(u, Objects0893.MarwynPrecision);
        if (unlock >= 3) UnitAddAbility(u, Objects0893.MarwynRoar);
        if (unlock >= 4) UnitAddAbility(u, Objects0893.MarwynStrike);
      }

      return u;
    }

    internal static void UnlockLordsOfReflection(Faction scourge)
    {
      if (_reflectionUnlocked)
      {
        return;
      }

      _reflectionUnlocked = true;
      var throne = AllLegends.Scourge?.TheFrozenThrone?.Unit;
      if (throne != null && GetUnitTypeId(throne) != 0 && GetUnitState(throne, UNIT_STATE_LIFE) > 0.405f)
      {
        BlzSetUnitMaxMana(throne, ThroneMaxMana);
        SetUnitState(throne, UNIT_STATE_MANA, ThroneStartMana);
        UnitAddAbility(throne, Objects0893.SummonLordsOfReflection);
      }

      RosterSwap.Announce(
        "|cff66ccffThe Frozen Throne awakens the Lords of Reflection!|r Risen Falric and Marwyn may now be summoned from the Frozen Throne for 100 mana.");
      AiApi.LogPin("Scourge completed Lords of Reflection -> Frozen Throne summon unlocked");

      _throneTick?.Stop();
      _throneTick = AiApi.Every("lords of reflection throne", 2f, TickThrone);
    }

    private static void TickThrone()
    {
      _botClock += 2f;
      var throne = AllLegends.Scourge?.TheFrozenThrone?.Unit;
      if (throne == null || GetUnitTypeId(throne) == 0 || GetUnitState(throne, UNIT_STATE_LIFE) <= 0.405f)
      {
        _throneTick?.Stop();
        _throneTick = null;
        return;
      }

      // Ensure mana regenerates cleanly after Vacate() zeroed MaxMana
      if (BlzGetUnitMaxMana(throne) < ThroneMaxMana)
      {
        BlzSetUnitMaxMana(throne, ThroneMaxMana);
      }

      var mana = GetUnitState(throne, UNIT_STATE_MANA);
      if (mana < ThroneMaxMana)
      {
        var next = mana + ThroneManaRegenPerSec * 2f;
        SetUnitState(throne, UNIT_STATE_MANA, next > ThroneMaxMana ? ThroneMaxMana : next);
      }

      var owner = GetOwningPlayer(throne);
      if (owner == null || !AiApi.IsBot(owner) || _botClock < _botNextCast || GetUnitState(throne, UNIT_STATE_MANA) < ThroneSummonMana)
      {
        return;
      }

      if (HasNearbyEnemy(owner, GetUnitX(throne), GetUnitY(throne), 2400f))
      {
        IssueImmediateOrder(throne, "battleroar");
        _botNextCast = _botClock + ThroneCooldown;
      }
    }

    private static void CastThroneSummon(unit throne)
    {
      if (throne == null || GetUnitTypeId(throne) == 0)
      {
        return;
      }

      var owner = GetOwningPlayer(throne);
      var sx = GetUnitX(throne);
      var sy = GetUnitY(throne) - 360f;
      var falric = CreateUnit(owner, Objects0893.RisenFalric, sx - 90f, sy, 270f);
      var marwyn = CreateUnit(owner, Objects0893.RisenMarwyn, sx + 90f, sy, 270f);
      UnitApplyTimedLife(falric, FourCC("BTLF"), SummonDuration);
      UnitApplyTimedLife(marwyn, FourCC("BTLF"), SummonDuration);
      DestroyEffect(AddSpecialEffectTarget(FxDark, falric, "origin"));
      DestroyEffect(AddSpecialEffectTarget(FxDark, marwyn, "origin"));
    }

    private static bool HasNearbyEnemy(player p, float x, float y, float radius)
    {
      var found = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var o = GetOwningPlayer(u);
        if (o != null && GetPlayerId(o) < 24 && IsPlayerEnemy(o, p))
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }

    private sealed class ObjectiveLichKingDominion : Objective
    {
      private AiRepeat _poll;

      internal ObjectiveLichKingDominion()
      {
        Description = "Destroy Capital Palace or reach Level 13 with the Lich King";
      }

      public override void OnAdd(Faction whichFaction)
      {
        _poll = AiApi.Every("lords of reflection obj", 3f, () =>
        {
          if (Progress == QuestProgress.Complete)
          {
            _poll?.Stop();
            _poll = null;
            return;
          }

          var cap = AllLegends.Lordaeron?.CapitalPalace?.Unit;
          var capDead = cap == null || GetUnitTypeId(cap) == 0 || GetUnitState(cap, UNIT_STATE_LIFE) <= 0.405f;
          var lk = AllLegends.Scourge?.Arthas?.Unit;
          var lkHigh = lk != null && GetUnitTypeId(lk) == UNIT_N023_LORD_OF_THE_SCOURGE_SCOURGE
                       && GetHeroLevel(lk) >= 13;
          if (capDead || lkHigh)
          {
            Progress = QuestProgress.Complete;
            _poll?.Stop();
            _poll = null;
          }
        });
      }
    }

    private sealed class QuestLordsOfReflection : QuestData
    {
      internal QuestLordsOfReflection(QuestData? ascensionQuest) : base("Lords of Reflection",
        "Captains Falric and Marwyn followed Prince Arthas to Northrend and into damnation. Once the Lich King ascends the Frozen Throne and Lordaeron's capital falls, he may summon his fallen captains from the Throne itself.",
        @"ReplaceableTextures\CommandButtons\BTNDarionDeathKnight.blp")
      {
        if (ascensionQuest != null)
        {
          AddObjective(new ObjectiveQuestComplete(ascensionQuest));
        }

        AddObjective(new ObjectiveLichKingDominion());
      }

      public override string RewardFlavour =>
        "Despair... so delicious. Risen Lords Falric and Marwyn answer the Frozen Throne's call once more.";

      protected override string RewardDescription =>
        "Restores 250 mana to the Frozen Throne and unlocks Summon Lords of Reflection (100 mana, summons Risen Falric and Marwyn for 60 seconds)";

      protected override void OnComplete(Faction completingFaction) =>
        FalricMarwynEvent.UnlockLordsOfReflection(completingFaction);
    }
  }
}
