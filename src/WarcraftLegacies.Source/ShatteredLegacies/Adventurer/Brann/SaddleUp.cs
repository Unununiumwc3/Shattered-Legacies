using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.0 / 0.89.2: F -- Saddle Up.
  // - Ground mount: 3 s channel, cartoon puff VFX, BlzSetUnitSkin to HZj1 (Hero Dwarven Rider), speed 400,
  //   dismounts on attack/cast/damage with deferred BlzSetUnitSkin restore (HZj3 if Undead, else HZj0).
  // - Gryphon mount (unlocked via DW-7 Wings of Alterac): 3 s channel, air puff VFX, real flying unit hZj9
  //   (stock Gryphon Rider model, Brann's name, light normal attack) carrying Brann hidden as in TitanVoltron.cs.
  //   Lands only on clear walkable ground (Land [F]); if killed in flight, Brann survives on nearest walkable ground.
  internal static class SaddleUp
  {
    private const string GroundPuffFx = "Abilities\\Spells\\Human\\Polymorph\\PolyMorphDoneGround.mdl";
    private const string AirPuffFx = "Abilities\\Spells\\Human\\Polymorph\\PolyMorphDoneAir.mdl";
    private const string SmokePuffFx = "Abilities\\Spells\\Orc\\MirrorImage\\MirrorImageCaster.mdl";

    private static bool _channelling;
    private static float _channelStartX;
    private static float _channelStartY;
    private static float _cooldownUntil;
    private static trigger _attackTrig;
    private static trigger _orderTrig;
    private static trigger _deathTrig;
    private static AiRepeat _gryphonSyncTask;

    internal static void Setup()
    {
      if (_attackTrig != null || AdventurerState.Owner == null)
      {
        return;
      }

      // A6: EVENT_PLAYER_UNIT_ATTACKED fires on the VICTIM's owner, so listen on all players and check GetAttacker()
      _attackTrig = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(_attackTrig, Player(i), EVENT_PLAYER_UNIT_ATTACKED, null);
      }

      TriggerAddAction(_attackTrig, () =>
      {
        var attacker = GetAttacker();
        if (attacker != AdventurerState.Hero)
        {
          return;
        }

        var victim = GetTriggerUnit();
        BrannAnim.NoteOwnAttack();
        if (victim != null)
        {
          BrannAnim.OnAttackTarget(attacker, victim);
        }

        Dismount();
      });

      _orderTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_orderTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, null);
      TriggerAddAction(_orderTrig, () =>
      {
        var u = GetTriggerUnit();
        if (u != AdventurerState.Hero)
        {
          return;
        }

        var ord = GetIssuedOrderId();
        var target = GetOrderTargetUnit();
        if (target == null)
        {
          return;
        }

        if (ord == OrderId("attack")
            || (ord == OrderId("smart") && IsUnitEnemy(target, AdventurerState.Owner)))
        {
          BrannAnim.NoteOwnAttack();
          BrannAnim.OnAttackTarget(u, target);
          Dismount();
        }
      });

      _deathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_deathTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(_deathTrig, () =>
      {
        var dead = GetTriggerUnit();
        if (dead != null && dead == AdventurerState.GryphonUnit)
        {
          AdventurerUtil.Defer("brann gryphon died", OnGryphonDied);
        }
      });
    }

    internal static void Stop()
    {
      _channelling = false;
      BrannAnim.StopAll();
      _gryphonSyncTask?.Stop();
      _gryphonSyncTask = null;
      if (AdventurerState.GryphonUnit != null)
      {
        ForceLandGryphon(true);
      }
      else if (AdventurerState.Mounted)
      {
        Dismount();
      }
    }

    internal static int FootSkinId()
    {
      AdventurerConfig.EnsureIds();
      return AdventurerState.Standing == AdventurerState.StandingUndead
        ? AdventurerConfig.UndeadBrannId
        : AdventurerConfig.BrannHeroId;
    }

    internal static void PlayPuff(float x, float y, bool air)
    {
      DestroyEffect(AddSpecialEffect(air ? AirPuffFx : GroundPuffFx, x, y));
      DestroyEffect(AddSpecialEffect(SmokePuffFx, x, y));
    }

    internal static void CancelChannel()
    {
      if (_channelling)
      {
        _channelling = false;
        BrannAnim.StopChannel("saddle");
        // A7: an interrupted mount attempt costs 1 s, not the full dismount cooldown
        StartCooldown(1f);
      }
    }

    internal static void StartCooldown(float seconds)
    {
      _cooldownUntil = AdventurerState.Clock + seconds;
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AdventurerConfig.EnsureIds();
        BlzStartUnitAbilityCooldown(AdventurerState.Hero, AdventurerConfig.SaddleUpId, seconds);
      }
    }

    internal static void UnlockGryphon()
    {
      if (AdventurerState.GryphonUnlocked)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      AdventurerState.GryphonUnlocked = true;
      AdventurerState.UseGryphonMount = true;
      RefreshMountTooltip();
      Tell.PlayKey(AdventurerState.Owner, "mount.gryphon");
      Tell.NoteBrann("Gryphon mount unlocked! Switch between Ram and Gryphon in your League panel or Office.");
    }

    internal static void RefreshMountTooltip()
    {
      AdventurerConfig.EnsureIds();
      var gryph = AdventurerState.GryphonUnlocked && AdventurerState.UseGryphonMount;
      BlzSetAbilityIcon(AdventurerConfig.SaddleUpId, gryph
        ? "ReplaceableTextures\\CommandButtons\\BTNGryphonUp.BLP"
        : "ReplaceableTextures\\CommandButtons\\BTNOrcRam.blp");
      BlzSetAbilityTooltip(AdventurerConfig.SaddleUpId,
        gryph ? "Saddle Up: Gryphon [|cffffcc00A|r]" : "Saddle Up: Ram [|cffffcc00A|r]", 0);
      var cdText = I2S(R2I(BrannTalents.MountCooldownSec()));
      BlzSetAbilityExtendedTooltip(AdventurerConfig.SaddleUpId, gryph
        ? "After a channel, Brann takes flight on his Wildhammer gryphon at 440 speed (" + cdText + " s cooldown after landing). Use Switch Mount [S] inside Explorer's Satchel to swap."
        : "After a channel, Brann rides his Ironforge ram at 400 speed until he attacks, casts or takes damage (" + cdText + " s cooldown after dismounting, 1 s if interrupted).",
        0);
    }

    internal static void Cast(unit hero)
    {
      if (hero == null || hero != AdventurerState.Hero)
      {
        return;
      }

      if (AdventurerState.InArenaOrDungeon)
      {
        if (AdventurerState.IsHuman)
        {
          AdventurerUtil.FloatError(hero, "Cannot mount here");
        }

        return;
      }

      if (AdventurerState.Mounted)
      {
        Dismount();
        return;
      }

      if (AdventurerState.Clock < _cooldownUntil)
      {
        if (AdventurerState.IsHuman)
        {
          var rem = R2I(_cooldownUntil - AdventurerState.Clock + 0.9f);
          AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Ready in " + I2S(rem) + " s", 255, 200, 80);
        }

        return;
      }

      if (_channelling)
      {
        return;
      }

      _channelling = true;
      _channelStartX = GetUnitX(hero);
      _channelStartY = GetUnitY(hero);
      IssueImmediateOrder(hero, "stop");
      BrannAnim.StartChannel(hero, "saddle");
      var mountSec = Equipment.EquipEffects.MountChannelSec();
      if (AdventurerState.IsHuman)
      {
        DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 4,
          AdventurerState.GryphonUnlocked && AdventurerState.UseGryphonMount
            ? "|cff66ccffCalling gryphon (" + I2S(R2I(mountSec)) + " s)...|r"
            : "|cff66ccffMounting up (" + I2S(R2I(mountSec)) + " s)...|r");
      }

      AdventurerUtil.After(mountSec, "brann saddle up", () =>
      {
        BrannAnim.StopChannel("saddle");
        if (!_channelling || !AdventurerUtil.IsAlive(hero) || AdventurerState.InArenaOrDungeon)
        {
          _channelling = false;
          return;
        }

        _channelling = false;
        if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), _channelStartX, _channelStartY) > 64f * 64f)
        {
          StartCooldown(1f);
          return;
        }

        if (AdventurerState.GryphonUnlocked && AdventurerState.UseGryphonMount)
        {
          MountGryphon(hero);
        }
        else
        {
          ApplyGroundMounted(hero);
        }

        World.JournalJ1.NoteMounted();
      });
    }

    private static void ApplyGroundMounted(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      AdventurerState.Mounted = true;
      SetUnitMoveSpeed(hero, AdventurerConfig.SaddleSpeed * World.Waystations.MountSpeedFactor());
      PlayPuff(GetUnitX(hero), GetUnitY(hero), false);
      // Clear foot blunderbuss "alternate" tag so BrannRam.mdx plays its native Stand/Walk/Attack animations cleanly
      AddUnitAnimationProperties(hero, "alternate", false);
      BlzSetUnitSkin(hero, AdventurerConfig.MountedBrannId);
      Equipment.Gadgets.SyncCommandBar(hero);
    }

    private static void MountGryphon(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero) || AdventurerState.Owner == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      var x = GetUnitX(hero);
      var y = GetUnitY(hero);
      var facing = GetUnitFacing(hero);
      PlayPuff(x, y, true);

      var g = CreateUnit(AdventurerState.Owner, AdventurerConfig.GryphonMountId, x, y, facing);
      var undead = AdventurerState.Standing == AdventurerState.StandingUndead;
      BlzSetUnitName(g, undead ? "Brann Bronzebeard, Risen" : "Brann Bronzebeard");
      if (undead)
      {
        SetUnitVertexColor(g, 135, 165, 185, 255);
      }

      // 0.89.5: scale Gryphon Brann's air-only anti-flyer combat stats gently with Brann's hero level
      var lvl = GetHeroLevel(hero);
      if (lvl > 1)
      {
        var extra = lvl - 1;
        BlzSetUnitBaseDamage(g, 42 + extra * 3, 0);
        var maxHp = 650 + extra * 25;
        BlzSetUnitMaxHP(g, maxHp);
        SetUnitState(g, UNIT_STATE_LIFE, maxHp);
      }

      AdventurerState.Mounted = true;
      AdventurerState.GryphonUnit = g;
      AdventurerUtil.Hide(hero);
      SelectLocal(g);

      _gryphonSyncTask?.Stop();
      _gryphonSyncTask = AiApi.Every("brann gryphon", 0.25f, SyncGryphon);
    }

    private static void SyncGryphon()
    {
      var g = AdventurerState.GryphonUnit;
      var hero = AdventurerState.Hero;
      if (g == null)
      {
        _gryphonSyncTask?.Stop();
        _gryphonSyncTask = null;
        return;
      }

      if (!AdventurerUtil.IsAlive(g))
      {
        OnGryphonDied();
        return;
      }

      if (hero != null && GetUnitTypeId(hero) != 0)
      {
        SetUnitX(hero, GetUnitX(g));
        SetUnitY(hero, GetUnitY(g));
      }
    }

    internal static void TryLandGryphon(unit caster)
    {
      var g = AdventurerState.GryphonUnit;
      if (g == null || caster != g)
      {
        return;
      }

      var gx = GetUnitX(g);
      var gy = GetUnitY(g);
      if (!AdventurerUtil.IsClearWalkable(gx, gy))
      {
        if (AdventurerState.IsHuman)
        {
          DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 4, "|cffffcc00Cannot land here. Move over clear walkable ground.|r");
        }

        return;
      }

      AdventurerUtil.Defer("brann gryphon land", () => ForceLandGryphon(false));
    }

    private static void ForceLandGryphon(bool findNearestWalkable)
    {
      var g = AdventurerState.GryphonUnit;
      AdventurerState.GryphonUnit = null;
      AdventurerState.Mounted = false;
      _channelling = false;
      _gryphonSyncTask?.Stop();
      _gryphonSyncTask = null;
      StartCooldown(BrannTalents.MountCooldownSec());

      var hero = AdventurerState.Hero;
      var lx = g != null && GetUnitTypeId(g) != 0 ? GetUnitX(g) : (hero != null ? GetUnitX(hero) : AdventurerConfig.IronforgeX);
      var ly = g != null && GetUnitTypeId(g) != 0 ? GetUnitY(g) : (hero != null ? GetUnitY(hero) : AdventurerConfig.IronforgeY);
      var facing = g != null && GetUnitTypeId(g) != 0 ? GetUnitFacing(g) : 270f;

      if (g != null && GetUnitTypeId(g) != 0)
      {
        RemoveUnit(g);
      }

      if (findNearestWalkable || !AdventurerUtil.IsClearWalkable(lx, ly))
      {
        if (!AdventurerUtil.FindWalkable(ref lx, ref ly))
        {
          lx = AdventurerState.LastWorkshopX;
          ly = AdventurerState.LastWorkshopY;
          var place = AdventurerState.LastWorkshopName;
          World.Workshops.FindHearth(ref lx, ref ly, ref place);
          if (AdventurerState.IsHuman)
          {
            Tell.NoteBrann("No land below — returned safely to " + place + ".");
          }
        }
      }

      PlayPuff(lx, ly, true);
      if (hero != null && GetUnitTypeId(hero) != 0)
      {
        AdventurerUtil.Show(hero);
        SetUnitPosition(hero, lx, ly);
        SetUnitFacing(hero, facing);
        if (AdventurerUtil.IsAlive(hero))
        {
          SetUnitMoveSpeed(hero, FootMoveSpeed(hero));
          BrannAnim.ApplyDefaultStance(hero);
          Equipment.Gadgets.SyncCommandBar(hero);
        }

        SelectLocal(hero);
      }
    }

    private static void OnGryphonDied()
    {
      if (AdventurerState.GryphonUnit == null)
      {
        return;
      }

      ForceLandGryphon(true);
      if (AdventurerState.IsHuman)
      {
        Tell.NoteBrann("Your gryphon went down, but you made it to solid ground alive!");
      }
    }

    internal static void OnHeroDamaged(float dmg = 999f)
    {
      if (dmg > 0f && dmg < BrannTalents.DismountDamageFloor())
      {
        return; // Trailblazer: chip hits below 40 damage do not dismount Brann
      }

      CancelChannel();
      if (AdventurerState.Mounted && AdventurerState.GryphonUnit == null)
      {
        Dismount();
      }
    }

    internal static float FootMoveSpeed(unit hero)
    {
      var baseSpd = hero != null ? GetUnitDefaultMoveSpeed(hero) : AdventurerConfig.BaseSpeed;
      return baseSpd + Digs.Relics.SpeedBonus() + Equipment.EquipEffects.SpeedBonus() + BrannTalents.MoveSpeedBonus();
    }

    internal static void DismountWithoutCooldown()
    {
      CancelChannel();
      if (AdventurerState.GryphonUnit != null)
      {
        AdventurerUtil.Defer("brann gryphon dig dismount", () =>
        {
          ForceLandGryphon(true);
          _cooldownUntil = 0f;
        });
        return;
      }

      if (!AdventurerState.Mounted)
      {
        return;
      }

      AdventurerState.Mounted = false;
      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero))
      {
        SetUnitMoveSpeed(hero, FootMoveSpeed(hero));
        RestoreFootSkinDeferred(hero);
      }
    }

    internal static void Dismount()
    {
      CancelChannel();
      if (AdventurerState.GryphonUnit != null)
      {
        AdventurerUtil.Defer("brann gryphon dismount", () => ForceLandGryphon(true));
        return;
      }

      if (!AdventurerState.Mounted)
      {
        return;
      }

      AdventurerState.Mounted = false;
      StartCooldown(BrannTalents.MountCooldownSec());
      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero))
      {
        SetUnitMoveSpeed(hero, FootMoveSpeed(hero));
        RestoreFootSkinDeferred(hero);
      }
    }

    // Never swap skins synchronously inside a damage/order event or on a dead unit (VengeanceBuff.cs, LESSONS 4).
    internal static void RestoreFootSkinDeferred(unit hero)
    {
      if (hero == null)
      {
        return;
      }

      AdventurerUtil.Defer("brann dismount skin", () =>
      {
        if (!AdventurerState.Mounted && AdventurerUtil.IsAlive(hero))
        {
          PlayPuff(GetUnitX(hero), GetUnitY(hero), false);
          BlzSetUnitSkin(hero, FootSkinId());
          BrannAnim.ApplyDefaultStance(hero);
          Equipment.Gadgets.SyncCommandBar(hero);
        }
      });
    }

    private static void SelectLocal(unit u)
    {
      if (u != null && GetLocalPlayer() == AdventurerState.Owner)
      {
        ClearSelection();
        SelectUnit(u, true);
      }
    }

    // Instant toggle for -testkit mount / -testkit gryphon.
    internal static void SetMountedForTest(unit hero, bool mounted, bool useGryphon)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      CancelChannel();
      _cooldownUntil = 0f;
      if (useGryphon && hero == AdventurerState.Hero)
      {
        UnlockGryphon();
        if (mounted)
        {
          if (AdventurerState.GryphonUnit == null)
          {
            if (AdventurerState.Mounted)
            {
              AdventurerState.Mounted = false;
              BlzSetUnitSkin(hero, FootSkinId());
            }

            MountGryphon(hero);
          }
        }
        else if (AdventurerState.GryphonUnit != null)
        {
          ForceLandGryphon(true);
        }

        return;
      }

      if (hero == AdventurerState.Hero)
      {
        if (AdventurerState.GryphonUnit != null)
        {
          ForceLandGryphon(true);
        }

        AdventurerState.Mounted = mounted;
      }

      SetUnitMoveSpeed(hero, mounted ? AdventurerConfig.SaddleSpeed * World.Waystations.MountSpeedFactor() : GetUnitDefaultMoveSpeed(hero));
      var wantSkin = mounted ? AdventurerConfig.MountedBrannId : FootSkinId();
      AdventurerUtil.Defer("brann test mount skin", () =>
      {
        if (AdventurerUtil.IsAlive(hero))
        {
          PlayPuff(GetUnitX(hero), GetUnitY(hero), false);
          BlzSetUnitSkin(hero, wantSkin);
          if (!mounted)
          {
            BrannAnim.ApplyDefaultStance(hero);
          }
        }
      });
    }
  }
}
