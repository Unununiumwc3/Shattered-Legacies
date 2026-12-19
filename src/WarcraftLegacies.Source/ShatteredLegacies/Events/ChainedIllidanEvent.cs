using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.UnitTraits;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.Shared.UnitTraits.Vengeance;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.85.5 / 0.87.0 (N19): When the Black Temple (o00F) falls, Illidan appears chained at (7116, -30624) between
  /// four dark pillars. Sentinels (Maiev) and Druids (any Druid hero) race to hold within 300u uncontested for 10 s:
  ///   - Sentinels win: Maiev becomes Half-Demon Avatar of Vengeance (EZa0, Chaos attack, keeps levels/skills/items).
  ///   - Druids win: Purged Illidan (EZa1, pre-demon model, Penance AZaj ultimate) joins the Druids.
  /// Both factions' bots receive a hold goal at (7116, -30624) while the race is active.
  /// </summary>
  internal static class ChainedIllidanEvent
  {
    internal const float SpotX = 7116f;
    internal const float SpotY = -30624f;
    private const float PillarOffset = 180f;
    private const float PillarTopZ = 250f;
    private const float BodyZ = 110f;
    private const float RaceRange = 300f;
    private const int RaceSeconds = 10;
    private const string GoalKey = "n19_chained_illidan";

    internal static readonly int HalfDemonMaievId = FourCC("EZa0");
    internal static readonly int PurgedIllidanId = FourCC("EZa1");
    internal static readonly int PenanceId = FourCC("AZaj");

    private static readonly int[] MaievSkills =
    {
      FourCC("YBAV"),
      FourCC("A0FK"),
      FourCC("AEfk"),
      FourCC("A017"),
      FourCC("Aamk"),
    };

    private static readonly List<lightning> Shackles = new();
    private static unit? _chained;
    private static bool _resolved;
    private static int _winnerSide; // 1 = Sentinels, 2 = Druids
    private static int _progress;
    private static lightning? _raceBeam;
    private static texttag? _raceTag;
    private static AiRepeat? _racePoll;

    internal static void Setup()
    {
      // Register Maiev's VengeanceTrait on EZa0 without editing WL's SentinelsTraits.cs
      UnitTypeTraitRegistry.Register(new VengeanceTrait(ABILITY_A017_TAKE_VENGEANCE_SENTINELS_MAIEV)
      {
        AlternateFormId = UNIT_ESPV_AVATAR_OF_VENGEANCE_SENTINELS_MAIEV,
        HitsReviveThreshold = 9,
        HealBase = 900,
        HealLevel = 300,
        BonusDamageBase = 20,
        BonusDamageLevel = 20,
        Duration = 20,
        ReviveEffect = "Heal Blue.mdx"
      }, HalfDemonMaievId);

      // Register Penance (AZaj) spell effect for Purged Illidan
      var penTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(penTrig, Player(i), EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      }

      TriggerAddAction(penTrig, () =>
      {
        if (GetSpellAbilityId() == PenanceId)
        {
          AiApi.Safe("illidan penance", OnPenanceCast);
        }
      });

      var t = CreateTimer();
      TimerStart(t, 2f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("chained illidan setup", Watch);
      });
    }

    private static void OnPenanceCast()
    {
      var caster = GetTriggerUnit();
      var lvl = GetUnitAbilityLevel(caster, PenanceId);
      if (lvl <= 0)
      {
        return;
      }

      var owner = GetOwningPlayer(caster);
      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      var heal = 50f + 150f * lvl;  // 200 / 350 / 500
      var dmg = 50f + 100f * lvl;   // 150 / 250 / 350

      DestroyEffect(AddSpecialEffect("war3mapImported\\HolyLightBeam.mdx", cx, cy));
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, 500f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        if (IsUnitAlly(u, owner))
        {
          var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
          var next = GetUnitState(u, UNIT_STATE_LIFE) + heal;
          SetUnitState(u, UNIT_STATE_LIFE, next < maxHp ? next : maxHp);
          DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl", u, "origin"));
        }
        else if (IsUnitEnemy(u, owner) && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(u))
        {
          UnitDamageTarget(caster, u, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
          DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\NightElf\\Starfall\\StarfallTarget.mdl", u, "origin"));
        }
      }

      DestroyGroup(g);
    }

    private static void Watch()
    {
      var temple = AllLegends.FelHorde.BlackTemple.Unit;
      if (temple == null)
      {
        return;
      }

      var death = CreateTrigger();
      TriggerRegisterUnitEvent(death, temple, EVENT_UNIT_DEATH);
      TriggerAddAction(death, () => AiApi.Safe("chained illidan", Chain));
    }

    private static float GroundZ(float x, float y)
    {
      var loc = Location(x, y);
      var z = GetLocationZ(loc);
      RemoveLocation(loc);
      return z;
    }

    private static void Chain()
    {
      if (_chained != null)
      {
        return;
      }

      var u = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), FourCC("nZh4"), SpotX, SpotY, 270f);
      _chained = u;
      SetUnitInvulnerable(u, true);
      PauseUnit(u, true);
      var body = GroundZ(SpotX, SpotY) + BodyZ;
      for (var i = 0; i < 4; i++)
      {
        var px = SpotX + (i % 2 == 0 ? -PillarOffset : PillarOffset);
        var py = SpotY + (i < 2 ? -PillarOffset : PillarOffset);
        Shackles.Add(AddLightningEx("LEAS", true, px, py, GroundZ(px, py) + PillarTopZ, SpotX, SpotY, body));
      }

      PingMinimap(SpotX, SpotY, 5f);
      Announce("|cff55ff55The Black Temple has fallen.|r Illidan Stormrage lies in fel shackles among its ruins. "
        + "Maiev can claim his power, or a Druid hero can purge his corruption (hold uncontested for 10 seconds).");
      AiApi.LogPin("chained Illidan at the Black Temple -- Maiev/Druid race started");
      _racePoll = AiApi.Every("chained illidan race", 1f, TickRace);
    }

    private static void TickRace()
    {
      if (_resolved || _chained == null)
      {
        _racePoll?.Stop();
        _racePoll = null;
        return;
      }

      var hasSentinels = FactionManager.TryGetFactionByName("Sentinels", out var sentinels) && sentinels.Player != null;
      var hasDruids = FactionManager.TryGetFactionByName("Druids", out var druids) && druids.Player != null;

      // Guide bot Sentinels & Druids toward the chained Illidan spot
      var maiev = AllLegends.Sentinels.Maiev?.Unit;
      var maievAlive = maiev != null && GetUnitTypeId(maiev) != 0 && GetUnitState(maiev, UNIT_STATE_LIFE) > 0.405f;
      if (hasSentinels && maievAlive && AiApi.IsBot(sentinels.Player))
      {
        AiApi.SetPointGoal(sentinels.Player, GoalKey, AiApi.GoalHoldPoint, SpotX, SpotY, AiApi.PriorityNormal, 15f, RaceRange, false);
      }

      if (hasDruids && AiApi.IsBot(druids.Player))
      {
        AiApi.SetPointGoal(druids.Player, GoalKey, AiApi.GoalHoldPoint, SpotX, SpotY, AiApi.PriorityNormal, 15f, RaceRange, false);
      }

      var maievNear = hasSentinels && maievAlive && GetOwningPlayer(maiev) == sentinels.Player
        && DistSq(GetUnitX(maiev), GetUnitY(maiev), SpotX, SpotY) <= RaceRange * RaceRange;
      var druidHero = hasDruids ? FindDruidHeroNear(druids.Player) : null;
      var druidNear = druidHero != null;

      if (maievNear && druidNear)
      {
        ShowTag("|cffffaa00Contested!|r");
        ClearBeam();
        return;
      }

      if (!maievNear && !druidNear)
      {
        _progress = 0;
        _winnerSide = 0;
        ClearRaceVisuals();
        return;
      }

      var side = maievNear ? 1 : 2;
      var actor = maievNear ? maiev : druidHero;
      if (_winnerSide != side)
      {
        _winnerSide = side;
        _progress = 0;
        ClearBeam();
      }

      _progress++;
      var ax = GetUnitX(actor);
      var ay = GetUnitY(actor);
      if (_raceBeam == null)
      {
        _raceBeam = AddLightningEx(side == 1 ? "DRAB" : "DRAM", true, ax, ay, GroundZ(ax, ay) + 80f, SpotX, SpotY, GroundZ(SpotX, SpotY) + BodyZ);
      }
      else
      {
        MoveLightningEx(_raceBeam, true, ax, ay, GroundZ(ax, ay) + 80f, SpotX, SpotY, GroundZ(SpotX, SpotY) + BodyZ);
      }

      var rem = RaceSeconds - _progress;
      ShowTag(side == 1
        ? "|cffaa55ffExtracting Fel Power: " + I2S(rem > 0 ? rem : 0) + "s|r"
        : "|cff66ff99Purging Fel Corruption: " + I2S(rem > 0 ? rem : 0) + "s|r");

      if (_progress < RaceSeconds)
      {
        return;
      }

      _resolved = true;
      _racePoll?.Stop();
      _racePoll = null;
      ClearRaceVisuals();
      ClearShackles();
      if (hasSentinels)
      {
        AiApi.ClearGoal(sentinels.Player, GoalKey);
      }

      if (hasDruids)
      {
        AiApi.ClearGoal(druids.Player, GoalKey);
      }

      if (side == 1)
      {
        AwardMaiev(sentinels, maiev);
      }
      else
      {
        AwardDruids(druids, druidHero);
      }
    }

    private static void AwardMaiev(Faction sentinels, unit maiev)
    {
      var levels = new int[MaievSkills.Length];
      for (var i = 0; i < MaievSkills.Length; i++)
      {
        levels[i] = GetUnitAbilityLevel(maiev, MaievSkills[i]);
      }

      sentinels.SetObjectLimit(UNIT_EWRD_LEADER_OF_THE_WATCHERS_SENTINELS, 0); // 0.88.0: prevent training old Maiev alongside Half-Demon Maiev
      sentinels.ModObjectLimit(HalfDemonMaievId, 1);
      AllLegends.Sentinels.Maiev.UnitType = HalfDemonMaievId;
      var swapped = AllLegends.Sentinels.Maiev.Unit;
      if (swapped != null)
      {
        for (var i = 0; i < MaievSkills.Length; i++)
        {
          for (var k = 0; k < levels[i]; k++)
          {
            SelectHeroSkill(swapped, MaievSkills[i]);
          }
        }

        DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Demon\\DarkPortal\\DarkPortalTarget.mdl", swapped, "origin"));
      }

      Announce("|cffaa55ffMaiev Shadowsong has drained Illidan's fel essence!|r She ascends as the Avatar of Vengeance, striking with Chaos power.");
      AiApi.LogPin("chained Illidan race: Sentinels won (Maiev -> EZa0)");
    }

    private static void AwardDruids(Faction druids, unit druidHero)
    {
      var p = druids.Player;
      if (p == null)
      {
        return;
      }

      druids.ModObjectLimit(PurgedIllidanId, 1);
      var heroLvl = GetHeroLevel(druidHero);
      var lvl = heroLvl > 8 ? heroLvl : 8;
      var illidan = CreateUnit(p, PurgedIllidanId, SpotX, SpotY, 270f);
      SetHeroLevel(illidan, lvl, false);
      DestroyEffect(AddSpecialEffect("war3mapImported\\HolyLightBeam.mdx", SpotX, SpotY));
      Announce("|cff66ff99The Druids have purged the fel corruption from Illidan Stormrage!|r Redeemed at last, he joins the Cenarion Circle wielding Penance.");
      AiApi.LogPin("chained Illidan race: Druids won (Purged Illidan EZa1 lvl " + I2S(lvl) + ")");
    }

    private static unit? FindDruidHeroNear(player p)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, SpotX, SpotY, RaceRange, null);
      unit? found = null;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitIllusion(u)
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          found = u;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }

    private static float DistSq(float x0, float y0, float x1, float y1)
    {
      var dx = x1 - x0;
      var dy = y1 - y0;
      return dx * dx + dy * dy;
    }

    private static void ShowTag(string text)
    {
      if (_raceTag == null)
      {
        _raceTag = CreateTextTag();
        SetTextTagPermanent(_raceTag, true);
      }

      SetTextTagText(_raceTag, text, 0.025f);
      SetTextTagPos(_raceTag, SpotX - 90f, SpotY, 150f);
    }

    private static void ClearBeam()
    {
      if (_raceBeam != null)
      {
        DestroyLightning(_raceBeam);
        _raceBeam = null;
      }
    }

    private static void ClearRaceVisuals()
    {
      ClearBeam();
      if (_raceTag != null)
      {
        DestroyTextTag(_raceTag);
        _raceTag = null;
      }
    }

    private static void ClearShackles()
    {
      for (var i = 0; i < Shackles.Count; i++)
      {
        DestroyLightning(Shackles[i]);
      }

      Shackles.Clear();
      if (_chained != null && GetUnitTypeId(_chained) != 0)
      {
        RemoveUnit(_chained);
        _chained = null;
      }
    }

    private static void Announce(string msg)
    {
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f, msg);
      }
    }
  }
}
