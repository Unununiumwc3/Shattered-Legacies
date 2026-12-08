using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer
{
  /// <summary>
  /// §4.1 Twilight's Hammer — Deepholm Rift (Turn 15) &amp; Reforge the Destroyer (5-minute troop sacrifice ritual).
  /// </summary>
  internal static class DeepholmEvent
  {
    private const int OpenTurn = 15;
    private const float ArchX = 19066.375f;
    private const float ArchY = -7316.7227f;
    // 0.81.0: Deepholm moved west of Kalimdor (tools/shattered-legacies/terrain/terrain_081.py) -- the Stonecore
    private const float ForgeX = -26304f;
    private const float ForgeY = -320f;
    private const float RitualX = -26304f;
    private const float RitualY = -620f;
    private const float RitualRadius = 360f;
    private const float SacrificeCooldown = 12.0f; // 25 intervals x 12s = 300s (~5 min) for fastest legal mix (6 Battlemasters + 20 Dragonspawn)
    private const float TargetHealth = 12000f;
    private const float StartHealth = 2000f; // 10,000 HP short of full health

    private static readonly int DormantDeathwingId = FourCC("nZw8");
    private static readonly int LocustAbil = FourCC("Aloc");

    private static bool _started;
    private static bool _riftOpen;
    private static bool _awakened;
    private static bool _buildingsClaimed;
    private static player _twilight;
    private static unit _dormant;
    private static float _cooldown;
    private static texttag _progressTag;
    private static effect _ritualRing;
    private static readonly List<unit> _smiths = new();
    private static readonly List<lightning> _beams = new();
    private static readonly List<unit> _chamberProducers = new();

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

      // Phase 1: flicker staggered Purge animations at the arch until Turn 15, then open Deepholm
      var step = 0;
      AiRepeat flicker = null;
      flicker = AiApi.Every("deepholm rift", 1.2f, () =>
      {
        if (_riftOpen)
        {
          flicker.Stop();
          return;
        }

        if (GameTimeManager.Turn >= OpenTurn)
        {
          flicker.Stop();
          OpenRift();
          return;
        }

        step++;
        var ox = (step % 3 - 1) * 45f;
        var oy = ((step / 3) % 2 == 0 ? 30f : -30f);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\Purge\\PurgeBuffTarget.mdl", ArchX + ox, ArchY + oy));
      });
    }

    private static void PrepareChamber()
    {
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var waiting = Player(26);

      _dormant = CreateUnit(passive, DormantDeathwingId, ForgeX, ForgeY, 270f);
      SetUnitState(_dormant, UNIT_STATE_LIFE, StartHealth);
      SetUnitInvulnerable(_dormant, true);

      // 4 cultist smiths visibly channeling around dormant Deathwing
      float[] ox = { -260f, 260f, -220f, 220f };
      float[] oy = { -160f, -160f, 180f, 180f };
      for (var i = 0; i < 4; i++)
      {
        var cx = ForgeX + ox[i];
        var cy = ForgeY + oy[i];
        var c = CreateUnit(passive, TwilightHammerObjects.Cultist, cx, cy, Atan2(ForgeY - cy, ForgeX - cx) * 57.29578f);
        UnitAddAbility(c, LocustAbil);
        SetUnitInvulnerable(c, true);
        // The Flagellant model loops Stand Work while the ritual beam is active.
        SetUnitAnimation(c, "stand work");
        _smiths.Add(c);
        _beams.Add(AddLightningEx("DRAB", true, cx, cy, 70f, ForgeX, ForgeY, 200f));
      }

      // Visibly marked ritual sacrifice area
      _ritualRing = AddSpecialEffect("Doodads\\Cinematic\\GlowingRunes\\GlowingRunes4.mdl", RitualX, RitualY);

      // Chamber production buildings handed over when Twilight captures Deepholm Core CP
      var b1 = CreateUnit(waiting, FourCC("oZw4"), -27500f, -17200f, 270f);
      var b2 = CreateUnit(waiting, FourCC("oZw7"), -26380f, -17200f, 270f);
      SetUnitInvulnerable(b1, true);
      SetUnitInvulnerable(b2, true);
      _chamberProducers.Add(b1);
      _chamberProducers.Add(b2);

      UpdateProgressTag();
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
              IssuePointOrder(b, "setrally", RitualX, RitualY);
            }
          }

          DisplayTimedTextToPlayer(_twilight, 0, 0, 15f,
            "|cffff6600Deepholm Core secured!|r Rally Twilight combat troops into the glowing ritual circle before Deathwing to reforge the Destroyer.");
        }
      });
    }

    private static void OpenRift()
    {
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
          "|cffff6600The rift to Deepholm tears open!|r South of the Twilight Citadel, the elemental realm awaits — and within it sleeps Deathwing.");
      }

      PingMinimap(ArchX, ArchY, 6f);
      AiApi.LogPin("Deepholm rift opened on Turn " + I2S(GameTimeManager.Turn));

      // Start the 1s sacrifice ritual tick
      AiRepeat rit = null;
      rit = AiApi.Every("deepholm ritual", 1f, () =>
      {
        if (_awakened || _dormant == null || GetUnitTypeId(_dormant) == 0)
        {
          rit.Stop();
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

      var restore = bestHp * 0.25f;
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\UndeadDissipate\\UndeadDissipate.mdl",
        GetUnitX(best), GetUnitY(best)));
      KillUnit(best);

      var cur = GetUnitState(_dormant, UNIT_STATE_LIFE);
      var next = cur + restore;
      if (next >= TargetHealth)
      {
        AwakenDeathwing();
        return;
      }

      SetUnitState(_dormant, UNIT_STATE_LIFE, next);
      _cooldown = SacrificeCooldown;
      UpdateProgressTag();
    }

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

      var restored = R2I(GetUnitState(_dormant, UNIT_STATE_LIFE) - StartHealth);
      if (restored < 0) restored = 0;
      _progressTag = CreateTextTag();
      SetTextTagText(_progressTag, "|cffff6600Reforging Deathwing: " + I2S(restored) + " / 10000 HP|r", 0.025f);
      SetTextTagPos(_progressTag, ForgeX - 160f, ForgeY + 120f, 160f);
      SetTextTagPermanent(_progressTag, true);
    }

    private static void AwakenDeathwing()
    {
      _awakened = true;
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
      for (var i = 0; i < _smiths.Count; i++) RemoveUnit(_smiths[i]);
      _smiths.Clear();

      RemoveUnit(_dormant);
      _dormant = null;

      var dw = CreateUnit(_twilight, TwilightHammerObjects.Deathwing, ForgeX, ForgeY, 270f);
      SetHeroLevel(dw, 10, false);
      var fac = _twilight.GetPlayerData().Faction;
      fac?.ModObjectLimit(TwilightHammerObjects.NetherDragon, 4);

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 25f,
          "|cffff3300DEATHWING AWAKENS!|r Reforged in the fires of Deepholm, the Destroyer rises to shatter Azeroth — and the Nether Dragonflight answers his call!");
      }

      PingMinimap(ForgeX, ForgeY, 6f);
      AiApi.LogPin("Deepholm: Deathwing awakened for P" + I2S(GetPlayerId(_twilight)));
    }
  }
}
