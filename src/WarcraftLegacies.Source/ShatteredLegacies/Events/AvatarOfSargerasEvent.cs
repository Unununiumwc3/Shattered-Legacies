using System.Collections.Generic;
using MacroTools.DummyCasters;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.87.0 (N30): The Avatar of Sargeras (UZa7, amphibious 6.0x DoomGuard with 3 ultimates).
  ///   - Tracks deaths of Deathwing, C'Thun, N'Zoth, and Yogg-Saron (by anyone, including deaths before summon).
  ///   - At 50 minutes (3000 s), if Deathwing has not died and does not exist, spawns Neutral Hostile Deathwing at
  ///     Grim Batol (17344, -3456) watched by DeathwingHealth (no self-drain for P24).
  ///   - Legion quest "The Avatar of Sargeras": once all 4 bosses are dead, a Legion hero holding the Eye of Sargeras
  ///     (I003) channels 3 minutes (180 s) at the Tomb of Sargeras (-64, 10560) to raise UZa7 (permanent death).
  ///   - Drives Meteor Starfall (AZa7, 30 s unchanneled moving storm) and Cataclysmic Eruption (AZa8 -> 4x AZa9
  ///     volcano dummies cleaned on SPELL_ENDCAST).
  /// </summary>
  internal static class AvatarOfSargerasEvent
  {
    internal static readonly int AvatarId = FourCC("UZa7");
    internal static readonly int MeteorStarfallId = FourCC("AZa7");
    internal static readonly int CataclysmId = FourCC("AZa8");
    internal static readonly int VolcanoDummyAbilId = FourCC("AZa9");

    private const float TombX = -64f;
    private const float TombY = 10560f;
    private const float DeathwingX = 17344f;
    private const float DeathwingY = -3456f;
    private const float NeutralDeathwingSeconds = 3000f; // 50 minutes
    private const int ChannelSeconds = 180;              // 3 minutes
    private const string BotGoalKey = "n30_avatar_tomb";

    private static readonly bool[] BossDead = new bool[4]; // 0=Deathwing, 1=C'Thun, 2=N'Zoth, 3=Yogg-Saron
    private static readonly List<unit> VolcanoDummies = new();
    private static unit? _volcanoCaster;
    private static bool _neutralDeathwingSpawned;

    internal static int DeadBossCount
    {
      get
      {
        var c = 0;
        for (var i = 0; i < 4; i++)
        {
          if (BossDead[i])
          {
            c++;
          }
        }

        return c;
      }
    }

    internal static void NotifyDeathwingDead()
    {
      if (!BossDead[0])
      {
        BossDead[0] = true;
        AiApi.LogPin("avatar of sargeras tracker: Deathwing slain (" + I2S(DeadBossCount) + "/4)");
      }
    }

    internal static void Setup()
    {
      // Spell handlers for AZa7 (Meteor Starfall) and AZa8 (Cataclysmic Eruption)
      var castTrig = CreateTrigger();
      var endTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var pl = Player(i);
        TriggerRegisterPlayerUnitEvent(castTrig, pl, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
        TriggerRegisterPlayerUnitEvent(endTrig, pl, EVENT_PLAYER_UNIT_SPELL_ENDCAST, null);
      }

      TriggerAddAction(castTrig, () =>
      {
        var id = GetSpellAbilityId();
        if (id == MeteorStarfallId)
        {
          var caster = GetTriggerUnit();
          var lvl = GetUnitAbilityLevel(caster, MeteorStarfallId);
          AiApi.Safe("avatar meteor starfall", () => StartMeteorStarfall(caster, lvl));
        }
        else if (id == CataclysmId)
        {
          var caster = GetTriggerUnit();
          var lvl = GetUnitAbilityLevel(caster, CataclysmId);
          AiApi.Safe("avatar cataclysm", () => StartCataclysm(caster, lvl));
        }
      });

      TriggerAddAction(endTrig, () =>
      {
        if (GetSpellAbilityId() == CataclysmId && GetTriggerUnit() == _volcanoCaster)
        {
          AiApi.Safe("avatar cataclysm cleanup", CleanupVolcanoes);
        }
      });

      // Track boss deaths + attach quest to Legion after setup
      var t = CreateTimer();
      TimerStart(t, 2f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("avatar sargeras setup", StartTracking);
      });

      // 50-minute Neutral Hostile Deathwing fallback
      var dwTimer = CreateTimer();
      TimerStart(dwTimer, NeutralDeathwingSeconds, false, () =>
      {
        DestroyTimer(dwTimer);
        AiApi.Safe("neutral deathwing fallback", TrySpawnNeutralDeathwing);
      });
    }

    private static void StartTracking()
    {
      WatchLegend(AllLegends.Ahnqiraj.Cthun, 1, "C'Thun");
      WatchLegend(AllLegends.BlackE.Nzoth, 2, "N'Zoth");
      WatchLegend(AllLegends.Neutral.YoggSaron, 3, "Yogg-Saron");

      if (FactionManager.TryGetFactionByName("Legion", out var legion))
      {
        legion.AddQuest(new QuestAvatarOfSargeras());
      }
    }

    private static void WatchLegend(LegendaryHero legend, int slot, string name)
    {
      if (legend == null)
      {
        return;
      }

      legend.Died += e =>
      {
        if (e.Permanent && !BossDead[slot])
        {
          BossDead[slot] = true;
          AiApi.LogPin("avatar of sargeras tracker: " + name + " destroyed (" + I2S(DeadBossCount) + "/4)");
        }
      };

      // Also track direct death for permanent-death bosses (C'Thun, N'Zoth, Yogg-Saron) as a safety backup
      if (legend.Unit != null)
      {
        var trig = CreateTrigger();
        TriggerRegisterUnitEvent(trig, legend.Unit, EVENT_UNIT_DEATH);
        TriggerAddAction(trig, () =>
        {
          if ((slot == 1 || slot == 2 || slot == 3) && !BossDead[slot])
          {
            BossDead[slot] = true;
            AiApi.LogPin("avatar of sargeras tracker: " + name + " destroyed (" + I2S(DeadBossCount) + "/4)");
          }
        });
      }
    }

    private static void TrySpawnNeutralDeathwing()
    {
      if (BossDead[0] || _neutralDeathwingSpawned || HasLivingDeathwing())
      {
        return;
      }

      _neutralDeathwingSpawned = true;
      // 0.88.0: cancel Twilight's Deepholm ritual & block QuestHourOfTwilight from spawning a second Deathwing
      DeepholmEvent.Cancel();
      QuestHourOfTwilight.DeathwingSummoned = true;
      var dw = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), TwilightHammerObjects.Deathwing, DeathwingX, DeathwingY, 270f);
      SetHeroLevel(dw, 15, false);
      DeathwingHealth.Watch(dw);
      PingMinimap(DeathwingX, DeathwingY, 6f);
      Announce("|cffff3300Deathwing bursts forth over Grim Batol!|r Unbound by the Twilight's Hammer, the Worldbreaker awaits any challenger.");
      AiApi.LogPin("avatar of sargeras: 50-min Neutral Hostile Deathwing spawned at 17344,-3456");
    }

    private static bool HasLivingDeathwing()
    {
      var found = false;
      for (var i = 0; i < 25; i++)
      {
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, Player(i), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetUnitTypeId(u) == TwilightHammerObjects.Deathwing && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
          {
            found = true;
            break;
          }
        }

        DestroyGroup(g);
        if (found)
        {
          break;
        }
      }

      return found;
    }

    private static void StartMeteorStarfall(unit caster, int level)
    {
      if (level <= 0)
      {
        return;
      }

      var radius = 900f + 100f * level; // 1000 / 1100 / 1200
      var dmg = 60f + 60f * level;      // 120 / 180 / 240
      var ticksLeft = 20;               // 20 x 1.5 s = 30 s
      AiRepeat? task = null;
      task = AiApi.Every("avatar meteor storm", 1.5f, () =>
      {
        ticksLeft--;
        if (ticksLeft < 0 || caster == null || GetUnitTypeId(caster) == 0 || GetUnitState(caster, UNIT_STATE_LIFE) <= 0.405f)
        {
          task?.Stop();
          return;
        }

        var owner = GetOwningPlayer(caster);
        var cx = GetUnitX(caster);
        var cy = GetUnitY(caster);
        var hits = 0;
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, cx, cy, radius, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (hits >= 6)
          {
            break;
          }

          if (IsUnitEnemy(u, owner) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
              && !IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE) && !BlzIsUnitInvulnerable(u))
          {
            hits++;
            DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Demon\\RainOfFire\\RainOfFireTarget.mdl", GetUnitX(u), GetUnitY(u)));
            UnitDamageTarget(caster, u, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
          }
        }

        DestroyGroup(g);
      });
    }

    private static void StartCataclysm(unit caster, int level)
    {
      CleanupVolcanoes();
      if (level <= 0)
      {
        return;
      }

      _volcanoCaster = caster;
      var owner = GetOwningPlayer(caster);
      var cx = GetUnitX(caster);
      var cy = GetUnitY(caster);
      float[] ox = { 0f, 0f, 500f, -500f };
      float[] oy = { 500f, -500f, 0f, 0f };
      for (var i = 0; i < 4; i++)
      {
        var vx = cx + ox[i];
        var vy = cy + oy[i];
        var d = CreateUnit(owner, DummyCasterManager.UnitTypeId, vx, vy, 270f);
        SetUnitX(d, vx);
        SetUnitY(d, vy);
        UnitAddAbility(d, VolcanoDummyAbilId);
        SetUnitAbilityLevel(d, VolcanoDummyAbilId, level);
        IssuePointOrder(d, "volcano", vx, vy);
        VolcanoDummies.Add(d);
      }
    }

    private static void CleanupVolcanoes()
    {
      for (var i = 0; i < VolcanoDummies.Count; i++)
      {
        var d = VolcanoDummies[i];
        if (d != null && GetUnitTypeId(d) != 0)
        {
          IssueImmediateOrder(d, "stop");
          d.SafeDisposeDeferred();
        }
      }

      VolcanoDummies.Clear();
      _volcanoCaster = null;
    }

    internal static void SpawnAvatar(player p)
    {
      var av = CreateUnit(p, AvatarId, TombX, TombY, 270f);
      SetHeroLevel(av, 10, false);
      SetUnitVertexColor(av, 45, 35, 65, 220);

      // Permanent death handler
      var revTrig = CreateTrigger();
      TriggerRegisterUnitEvent(revTrig, av, EVENT_UNIT_HERO_REVIVABLE);
      TriggerAddAction(revTrig, () =>
      {
        DisableTrigger(revTrig);
        CleanupVolcanoes();
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Doom\\DoomDeath.mdl", GetUnitX(av), GetUnitY(av)));
        av.SafeDisposeDeferred();
        Announce("|cffff3300The Avatar of Sargeras has been shattered!|r The Dark Titan's vessel will not rise again.");
      });

      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Demon\\DarkPortal\\DarkPortalTarget.mdl", TombX, TombY));
      PingMinimap(TombX, TombY, 6f);
      Announce("|cffff3300THE AVATAR OF SARGERAS AWAKENS!|r With the Old Gods and Deathwing broken, the Legion raises the Dark Titan's colossal vessel at the Tomb of Sargeras.");
      AiApi.LogPin("avatar of sargeras: spawned UZa7 for P" + I2S(GetPlayerId(p)));
    }

    private static void Announce(string msg)
    {
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f, msg);
      }
    }

    private sealed class QuestAvatarOfSargeras : QuestData
    {
      internal QuestAvatarOfSargeras() : base("The Avatar of Sargeras",
        "The Burning Crusade exists to purge the void from Azeroth. Once Deathwing, C'Thun, N'Zoth, and Yogg-Saron "
        + "have all been destroyed, bring the Eye of Sargeras to the Tomb of Sargeras and channel for 3 minutes to "
        + "awaken the Dark Titan's colossal Avatar.",
        @"ReplaceableTextures\CommandButtons\BTNDoomGuard.blp")
      {
        AddObjective(new ObjectiveFourBossesDead());
        AddObjective(new ObjectiveTombRitual());
      }

      public override string RewardFlavour =>
        "The seals of the Tomb shatter as the Avatar of Sargeras steps forth across land and sea.";

      protected override string RewardDescription =>
        "Summon the Avatar of Sargeras, an amphibious titan hero with three catastrophic ultimates. Dies permanently if slain";

      protected override void OnComplete(Faction completingFaction)
      {
        if (completingFaction.Player != null)
        {
          AiApi.ClearGoal(completingFaction.Player, BotGoalKey);
          AvatarOfSargerasEvent.SpawnAvatar(completingFaction.Player);
        }
      }
    }

    private sealed class ObjectiveFourBossesDead : Objective
    {
      private AiRepeat? _poll;

      internal ObjectiveFourBossesDead()
      {
        SetDescription("Deathwing, C'Thun, N'Zoth, and Yogg-Saron are destroyed (0/4)");
        _poll = AiApi.Every("avatar 4 boss obj", 3f, () =>
        {
          if (Progress == QuestProgress.Complete)
          {
            _poll?.Stop();
            _poll = null;
            return;
          }

          var n = DeadBossCount;
          SetDescription("Deathwing, C'Thun, N'Zoth, and Yogg-Saron are destroyed ({n}/4)", ("{n}", I2S(n)));
          if (n >= 4)
          {
            Progress = QuestProgress.Complete;
            _poll?.Stop();
            _poll = null;
          }
        });
      }
    }

    private sealed class ObjectiveTombRitual : Objective, IObjectiveVisit
    {
      private readonly rect _rect;
      private int _held;
      private effect? _fx;
      private lightning? _beam;
      private texttag? _tag;
      private AiRepeat? _poll;

      public rect VisitRect => _rect;
      public Legend? VisitLegend => null;
      public int VisitUnitType => 0;
      public int VisitMinLevel => 0;
      public bool VisitHeroOnly => true;

      internal ObjectiveTombRitual()
      {
        _rect = Rect(TombX - 250f, TombY - 250f, TombX + 250f, TombY + 250f);
        SetDescription("Channel at the Tomb of Sargeras with the Eye of Sargeras for 3 minutes (0/180 s)");
        Position = new Point(TombX, TombY);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        _poll = AiApi.Every("avatar tomb ritual", 1f, () => Tick(faction));
      }

      private void ClearVisuals()
      {
        if (_fx != null)
        {
          DestroyEffect(_fx);
          _fx = null;
        }

        if (_beam != null)
        {
          DestroyLightning(_beam);
          _beam = null;
        }

        if (_tag != null)
        {
          DestroyTextTag(_tag);
          _tag = null;
        }
      }

      private void Tick(Faction faction)
      {
        var p = faction.Player;
        if (Progress == QuestProgress.Complete || p == null)
        {
          ClearVisuals();
          _poll?.Stop();
          _poll = null;
          return;
        }

        if (DeadBossCount < 4)
        {
          return;
        }

        // Bot guide: once 4 bosses are dead and Legion holds Eye of Sargeras, guide army/hero to Tomb
        if (AiApi.IsBot(p) && HasEyeHolder(p))
        {
          AiApi.SetPointGoal(p, BotGoalKey, AiApi.GoalHoldPoint, TombX, TombY, AiApi.PriorityHigh, 15f, 450f, false);
        }

        var bearer = FindEyeBearerNearTomb(p);
        if (bearer == null)
        {
          if (_held > 0)
          {
            _held = 0;
            SetDescription("Channel at the Tomb of Sargeras with the Eye of Sargeras for 3 minutes (0/180 s)");
          }

          ClearVisuals();
          return;
        }

        _held++;
        var ux = GetUnitX(bearer);
        var uy = GetUnitY(bearer);
        if (_fx == null)
        {
          _fx = AddSpecialEffectTarget("Abilities\\Spells\\Demon\\DarkPortal\\DarkPortalTarget.mdl", bearer, "origin");
          _beam = AddLightningEx("DRAB", true, ux, uy, 90f, TombX, TombY, 200f);
          SetUnitAnimation(bearer, "channel");
        }
        else if (_beam != null)
        {
          MoveLightningEx(_beam, true, ux, uy, 90f, TombX, TombY, 200f);
        }

        if (_tag == null)
        {
          _tag = CreateTextTag();
          SetTextTagPermanent(_tag, true);
        }

        var rem = ChannelSeconds - _held;
        SetTextTagText(_tag, "|cffff4400Summoning Avatar of Sargeras: " + I2S(rem > 0 ? rem : 0) + "s|r", 0.025f);
        SetTextTagPos(_tag, TombX - 120f, TombY, 160f);
        SetDescription("Channel at the Tomb of Sargeras with the Eye of Sargeras for 3 minutes ({n}/180 s)", ("{n}", I2S(_held)));

        if (_held >= ChannelSeconds)
        {
          ClearVisuals();
          Progress = QuestProgress.Complete;
          _poll?.Stop();
          _poll = null;
        }
      }

      private static bool CarriesEye(unit u)
      {
        for (var s = 0; s < 6; s++)
        {
          var it = UnitItemInSlot(u, s);
          if (it != null && GetItemTypeId(it) == ITEM_I003_EYE_OF_SARGERAS)
          {
            return true;
          }
        }

        return false;
      }

      private static bool HasEyeHolder(player p)
      {
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        var ok = false;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (IsUnitType(u, UNIT_TYPE_HERO) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && CarriesEye(u))
          {
            ok = true;
            break;
          }
        }

        DestroyGroup(g);
        return ok;
      }

      private static unit? FindEyeBearerNearTomb(player p)
      {
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, TombX, TombY, 500f, null);
        unit? found = null;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitIllusion(u)
              && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && CarriesEye(u))
          {
            found = u;
            break;
          }
        }

        DestroyGroup(g);
        return found;
      }
    }
  }
}
