using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer
{
  /// <summary>
  /// §4.1 Twilight's Hammer — Deepholm Rift &amp; Reforge the Destroyer (troop sacrifice ritual).
  /// 0.81.3 (maintainer): Deepholm is a snake (tools/shattered-legacies/terrain/void_layout_0813.py). The cult's base
  /// lies in the south-west; its only way out runs through the Stonecore, past the ritual circle before Deathwing's
  /// forge -- an army walking out (a bot's too) feeds him: every 12 s the strongest of the cult's units in the circle is
  /// sacrificed (a quarter of its maximum life counts). Deathwing wakes on turn 45 at the earliest (45 minutes); the
  /// sacrifice decides his strength -- he rises with that share of his life (SacrificeGoal = 100 %, at least 10 %).
  /// He has no regeneration, loses 10 life per second while controlled by a player, steals 15 % life on attack, and
  /// dies permanently (DeathwingHealth); he is spell immune and has no inventory (content_0813.py). The rift out of
  /// Deepholm is the quest "Ritual of the Rift" (QuestRitualOfTheRift).
  /// </summary>
  internal static class DeepholmEvent
  {
    private const float ArchX = 19066.375f;
    private const float ArchY = -7316.7227f;
    // void_layout_0813.py: Deathwing in the Stonecore's forge alcove, the circle on the way out of the base
    internal const float ForgeX = -24416f;
    internal const float ForgeY = -970f;
    internal const float RitualX = -25066f;
    internal const float RitualY = -20f;
    private const float RitualRadius = 360f;
    private const float SacrificeCooldown = 12.0f;
    private const float SacrificeGoal = 20000f;  // 25 % of the sacrificed units' maximum life adds up to this = 100 %
    private const float MinimumShare = 0.10f;    // he does not wake below this share
    internal const int AwakenTurn = 45;          // 0.83.0 (I26): turns are 60 s: 45 minutes
    private const float StartHealth = 2000f;

    private static readonly int DormantDeathwingId = FourCC("nZw8");
    private static readonly int LocustAbil = FourCC("Aloc");

    private static bool _started;
    private static bool _riftOpen;
    private static bool _awakened;
    private static bool _buildingsClaimed;
    private static player _twilight;
    private static unit _dormant;
    private static float _cooldown;
    private static float _sacrificed;
    private static texttag _progressTag;
    private static effect _ritualRing;
    private static readonly List<unit> _smiths = new();
    private static readonly List<lightning> _beams = new();
    private static readonly List<effect> _fires = new();
    private static readonly List<unit> _chamberProducers = new();

    internal static bool RiftOpen => _riftOpen;
    internal static bool Awakened => _awakened;

    // The Hour of Twilight woke him over Grim Batol first: the forge goes cold.
    internal static void Cancel()
    {
      if (_awakened)
      {
        return;
      }

      _awakened = true;
      ClearRitual();
      if (_dormant != null)
      {
        RemoveUnit(_dormant);
        _dormant = null;
      }
    }

    private static void ClearRitual()
    {
      if (_progressTag != null)
      {
        DestroyTextTag(_progressTag);
        _progressTag = null;
      }

      if (_ritualRing != null)
      {
        DestroyEffect(_ritualRing);
        _ritualRing = null;
      }

      for (var i = 0; i < _beams.Count; i++) DestroyLightning(_beams[i]);
      _beams.Clear();
      for (var i = 0; i < _fires.Count; i++) DestroyEffect(_fires[i]);
      _fires.Clear();
      for (var i = 0; i < _smiths.Count; i++) RemoveUnit(_smiths[i]);
      _smiths.Clear();
    }

    internal static void Setup(player twilightPlayer)
    {
      if (_started)
      {
        return;
      }

      _started = true;
      _twilight = twilightPlayer;

      PrepareChamber();
      WatchDeepholmCp();

      // the arch in the Highlands flickers until the rift opens
      var step = 0;
      AiRepeat flicker = null;
      flicker = AiApi.Every("deepholm rift", 1.2f, () =>
      {
        if (_riftOpen)
        {
          flicker.Stop();
          return;
        }

        step++;
        var ox = (step % 3 - 1) * 45f;
        var oy = ((step / 3) % 2 == 0 ? 30f : -30f);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\Purge\\PurgeBuffTarget.mdl", ArchX + ox, ArchY + oy));
      });

      // the ritual runs from the start: every army that walks out of the base passes the circle
      AiRepeat rit = null;
      rit = AiApi.Every("deepholm ritual", 1f, () =>
      {
        if (_awakened || _dormant == null || GetUnitTypeId(_dormant) == 0)
        {
          rit.Stop();
          return;
        }

        if (GameTimeManager.Turn >= AwakenTurn && _sacrificed >= SacrificeGoal * MinimumShare)
        {
          AwakenDeathwing();
          return;
        }

        if (_cooldown > 0f)
        {
          _cooldown -= 1f;
          return;
        }

        TrySacrifice();
      });
    }

    private static void PrepareChamber()
    {
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var waiting = Player(26);

      // Deathwing lies chained in the forge: dark as cooling stone, slow, glowing redder as the sacrifice grows
      _dormant = CreateUnit(passive, DormantDeathwingId, ForgeX, ForgeY, 135f);
      SetUnitState(_dormant, UNIT_STATE_LIFE, StartHealth);
      SetUnitInvulnerable(_dormant, true);
      SetUnitTimeScale(_dormant, 0.15f);
      Tint();

      // four cultist casters pour fire into him; fire pillars round the forge
      float[] ox = { -330f, 330f, -300f, 300f };
      float[] oy = { -200f, -200f, 240f, 240f };
      for (var i = 0; i < 4; i++)
      {
        var cx = ForgeX + ox[i];
        var cy = ForgeY + oy[i];
        var c = CreateUnit(passive, TwilightHammerObjects.Cultist, cx, cy, Atan2(ForgeY - cy, ForgeX - cx) * 57.29578f);
        UnitAddAbility(c, LocustAbil);
        SetUnitInvulnerable(c, true);
        SetUnitVertexColor(c, 150, 90, 255, 255);
        SetUnitAnimation(c, "stand work");
        _smiths.Add(c);
        _beams.Add(AddLightningEx("AFOD", true, cx, cy, 70f, ForgeX, ForgeY, 160f));
      }

      for (var i = 0; i < 5; i++)
      {
        var a = i * 1.2566f;
        _fires.Add(AddSpecialEffect("Doodads\\Cinematic\\FirePillarMedium\\FirePillarMedium.mdl",
          ForgeX + 470f * Cos(a), ForgeY + 470f * Sin(a)));
      }

      // the sacrifice circle on the way out of the base
      _ritualRing = AddSpecialEffect("Doodads\\Cinematic\\GlowingRunes\\GlowingRunes4.mdl", RitualX, RitualY);

      // Chamber production buildings handed over while Twilight holds the Deepholm Core CP (its start CP: they stand
      // in the camp)
      var b1 = CreateUnit(waiting, FourCC("oZw4"), -26550f, 200f, 270f);
      var b2 = CreateUnit(waiting, FourCC("oZw7"), -27722f, -1150f, 270f);
      SetUnitInvulnerable(b1, true);
      SetUnitInvulnerable(b2, true);
      _chamberProducers.Add(b1);
      _chamberProducers.Add(b2);

      UpdateProgressTag();
    }

    private static float Share() => _sacrificed / SacrificeGoal > 1f ? 1f : _sacrificed / SacrificeGoal;

    private static void Tint()
    {
      if (_dormant == null)
      {
        return;
      }

      var f = Share();
      SetUnitVertexColor(_dormant, 60 + R2I(195f * f), 45 + R2I(40f * f), 40, 255);
    }

    private static void WatchDeepholmCp()
    {
      AiRepeat t = null;
      t = AiApi.Every("deepholm cp watch", 3f, () =>
      {
        if (_buildingsClaimed || _awakened)
        {
          t.Stop();
          return;
        }

        var cp = AiApi.SafeCp(DungeonObjects.DeepholmCore);
        if (cp != null && cp.Unit != null && GetOwningPlayer(cp.Unit) == _twilight)
        {
          _buildingsClaimed = true;
          t.Stop();
          for (var i = 0; i < _chamberProducers.Count; i++)
          {
            var b = _chamberProducers[i];
            if (GetUnitTypeId(b) != 0)
            {
              SetUnitOwner(b, _twilight, true);
              SetUnitInvulnerable(b, false);
            }
          }

          DisplayTimedTextToPlayer(_twilight, 0, 0, 15f,
            "|cffff6600Deepholm Core held!|r The War Camp and the Dragon Hatchery serve the cult. Every army that leaves "
            + "the base passes the glowing circle before Deathwing: its strongest unit is sacrificed every 12 seconds. "
            + "Deathwing wakes on turn 45 at the earliest -- the more you sacrifice, the stronger he rises.");
        }
      });
    }

    // the quest "Ritual of the Rift": the gate out of Deepholm opens (the world end at the Highlands' arch)
    internal static void OpenRift()
    {
      if (_riftOpen)
      {
        return;
      }

      _riftOpen = true;
      if (VoidDungeons.Deepholm != null)
      {
        VoidDungeons.Deepholm.PlaceEntrance(DungeonObjects.GatewayCircle, ArchX, ArchY, ArchX, ArchY + 260f);
        // Buildings can snap to the placement grid. Both arch doodads share this pivot.
        var entrance = VoidDungeons.Deepholm.Entrance;
        SetUnitX(entrance, ArchX);
        SetUnitY(entrance, ArchY);
        VoidDungeons.Open(VoidDungeons.Deepholm);
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
          "|cffff6600The rift to Deepholm tears open!|r The Twilight's Hammer marches out of the elemental realm, south of the Twilight Citadel -- and within it sleeps Deathwing.");
      }

      PingMinimap(ArchX, ArchY, 6f);
      AiApi.LogPin("Deepholm rift opened on Turn " + I2S(GameTimeManager.Turn) + " (Ritual of the Rift)");
    }

    private static void TrySacrifice()
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, RitualX, RitualY, RitualRadius, null);
      unit best = null;
      var bestHp = 0f;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) != _twilight
            || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
            || IsUnitType(u, UNIT_TYPE_HERO)
            || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitType(u, UNIT_TYPE_PEON)
            || IsUnitType(u, UNIT_TYPE_SUMMONED)
            || IsUnitIllusion(u)
            || GetUnitTypeId(u) == TwilightHammerObjects.Cultist)
        {
          continue;
        }

        var maxHp = GetUnitState(u, UNIT_STATE_MAX_LIFE);
        if (maxHp > bestHp)
        {
          bestHp = maxHp;
          best = u;
        }
      }

      DestroyGroup(g);
      if (best == null)
      {
        return;
      }

      // the victim is torn into Deathwing: a red beam, a burst of blood, a flare on the dragon
      var vx = GetUnitX(best);
      var vy = GetUnitY(best);
      var beam = AddLightningEx("AFOD", true, vx, vy, 60f, ForgeX, ForgeY, 160f);
      var fade = CreateTimer();
      TimerStart(fade, 0.9f, false, () =>
      {
        DestroyLightning(beam);
        DestroyTimer(fade);
      });
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Human\\HumanLargeDeathExplode\\HumanLargeDeathExplode.mdl",
        vx, vy));
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\DeathPact\\DeathPactTarget.mdl", ForgeX, ForgeY));
      KillUnit(best);

      _sacrificed += bestHp * 0.25f;
      HourOfMadness.OnDeepholmSacrifice();
      SetUnitState(_dormant, UNIT_STATE_LIFE, StartHealth + (GetUnitState(_dormant, UNIT_STATE_MAX_LIFE) - StartHealth) * Share());
      _cooldown = SacrificeCooldown;
      Tint();
      UpdateProgressTag();
    }

    // a bar of 20 marks over the forge
    private static void UpdateProgressTag()
    {
      if (_progressTag != null)
      {
        DestroyTextTag(_progressTag);
        _progressTag = null;
      }

      if (_awakened || _dormant == null)
      {
        return;
      }

      var pct = R2I(Share() * 100f);
      var full = pct / 5;
      var bar = "";
      for (var i = 0; i < 20; i++)
      {
        bar += i < full ? "|cffff3300I|r" : "|cff553322I|r";
      }

      _progressTag = CreateTextTag();
      SetTextTagText(_progressTag, "|cffff6600Deathwing|r  " + bar + "  |cffffcc00" + I2S(pct) + "%|r", 0.024f);
      SetTextTagPos(_progressTag, ForgeX - 210f, ForgeY + 160f, 220f);
      SetTextTagPermanent(_progressTag, true);
    }

    private static void AwakenDeathwing()
    {
      _awakened = true;
      var share = Share();
      ClearRitual();
      RemoveUnit(_dormant);
      _dormant = null;

      var dw = CreateUnit(_twilight, TwilightHammerObjects.Deathwing, ForgeX, ForgeY, 270f);
      SetHeroLevel(dw, 10, false);
      SetUnitState(dw, UNIT_STATE_LIFE, GetUnitState(dw, UNIT_STATE_MAX_LIFE) * share);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Doom\\DoomDeath.mdl", ForgeX, ForgeY));
      DeathwingHealth.Watch(dw);
      var fac = _twilight.GetPlayerData().Faction;
      fac?.ModObjectLimit(TwilightHammerObjects.NetherDragon, 4);

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 25f,
          "|cffff3300DEATHWING AWAKENS!|r Reforged in the fires of Deepholm (" + I2S(R2I(share * 100f))
          + "% of his strength), the Destroyer rises to shatter Azeroth -- and the Nether Dragonflight answers his call!");
      }

      PingMinimap(ForgeX, ForgeY, 6f);
      AiApi.LogPin("Deepholm: Deathwing awakened for P" + I2S(GetPlayerId(_twilight)) + " at " + I2S(R2I(share * 100f)) + "%");
    }
  }

  /// <summary>
  /// 0.83.0 (I25): Deathwing loses 10 life per second while player-controlled (his 15% lifesteal AZws keeps him
  /// fighting; neutral Deathwing does not drain) and dies permanently when slain (never revivable at the altar).
  /// </summary>
  internal static class DeathwingHealth
  {
    private const float DrainPerTick = 0.75f; // 0.89.5: 3 HP/s at 0.25s tick (was 2.5f = 10 HP/s, ~4.5 min -> ~15 min lifespan)

    internal static void Watch(unit dw)
    {
      // 0.87.0 (N30): Neutral Hostile heroes often skip EVENT_UNIT_HERO_REVIVABLE; hook EVENT_UNIT_DEATH so
      // AvatarOfSargerasEvent always credits Deathwing's death (both player-owned and 50-min neutral fallback).
      var deathTrig = CreateTrigger();
      TriggerRegisterUnitEvent(deathTrig, dw, EVENT_UNIT_DEATH);
      TriggerAddAction(deathTrig, () =>
      {
        DisableTrigger(deathTrig);
        Events.AvatarOfSargerasEvent.NotifyDeathwingDead();
        var cd = CreateTimer();
        TimerStart(cd, 0f, false, () =>
        {
          PauseTimer(cd);
          DestroyTimer(cd);
          DestroyTrigger(deathTrig);
        });
      });

      // Permanent death: dispose as soon as the hero enters the revivable state (same Reforged-safe pattern as LegendaryHero).
      var revTrig = CreateTrigger();
      TriggerRegisterUnitEvent(revTrig, dw, EVENT_UNIT_HERO_REVIVABLE);
      TriggerAddAction(revTrig, () =>
      {
        DisableTrigger(revTrig);
        var x = GetUnitX(dw);
        var y = GetUnitY(dw);
        var fx = AddSpecialEffect("Abilities\\Spells\\Other\\Doom\\DoomDeath.mdl", x, y);
        BlzSetSpecialEffectScale(fx, 2f);
        DestroyEffect(fx);
        dw.SafeDisposeDeferred();
        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
            "|cffff3300DEATHWING HAS FALLEN!|r The Aspect of Death is shattered and will not rise again.");
        }

        var cleanup = CreateTimer();
        TimerStart(cleanup, 0f, false, () =>
        {
          PauseTimer(cleanup);
          DestroyTimer(cleanup);
          DestroyTrigger(revTrig);
        });
      });

      AiRepeat t = null;
      t = AiApi.Every("deathwing health", 0.25f, () =>
      {
        if (GetUnitTypeId(dw) == 0 || GetUnitState(dw, UNIT_STATE_LIFE) <= 0.405f)
        {
          t.Stop();
          return;
        }

        // Only player-owned Deathwing drains life (neutral Deathwing for N30 does not bleed out alone).
        if (GetPlayerId(GetOwningPlayer(dw)) >= 24)
        {
          return;
        }

        var now = GetUnitState(dw, UNIT_STATE_LIFE);
        var next = now - DrainPerTick;
        if (next <= 0.405f)
        {
          KillUnit(dw);
          t.Stop();
        }
        else
        {
          SetUnitState(dw, UNIT_STATE_LIFE, next);
        }
      });
    }
  }
}
