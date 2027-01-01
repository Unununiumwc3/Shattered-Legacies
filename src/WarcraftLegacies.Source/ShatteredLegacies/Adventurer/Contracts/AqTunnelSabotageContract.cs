using System.Collections.Generic;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.5: OP-10 -- "Collapse the Shaft" (Ahn'Qiraj Tunnel Sabotage Whack-a-Burrower Minigame).
  // - 6 Sand Burrow Vents ring a southern Kalimdor seismic fault.
  // - Aqir Dune Burrowers (nZ56) rumble for 0.8 s then pop up briefly (1.5 s).
  // - Steel Trap [E] SNARES & PINS a surfacing burrower for 4.0 s ("TRAPPED! BLAST WITH [Q]!") so Blunderbuss [Q]
  //   shatters it cleanly in 1 shot; unpinned burrowers take half damage and duck back underground quickly.
  // - Win (6 shattered): delays Ahn'Qiraj's Sundered Tunnels by +5 minutes (+300 s), raises client frontier CP +1 level,
  //   and gives Brann Tempered Trap Springs (5 min) + 1 Tol'vir/Titan Relic.
  // - Fail (if accepted & arrived): Ahn'Qiraj shaves -3 minutes (-180 s) off the tunnel timer + gains 150 gold!
  internal static class AqTunnelSabotageContract
  {
    private const int MoundCount = 6;
    private const int TargetScore = 6;
    private const float RoundSeconds = 75f;
    private const float RingRadius = 460f;

    private static ContractInstance _active;
    private static float[] _mx = new float[MoundCount];
    private static float[] _my = new float[MoundCount];
    private static List<effect> _moundFx = new();

    private static int _score;
    private static int _goal = TargetScore;
    private static float _roundEndsAt;
    private static int _phase; // 0=idle, 1=rumble, 2=up
    private static float _phaseEndsAt;
    private static int _curMound = -1;
    private static unit _burrower;
    private static bool _trapped;
    private static AiRepeat _fastTask;

    internal static bool IsActiveBurrower(unit u) => u != null && _burrower == u;

    internal static bool HasActiveNear(unit hero)
    {
      if (_active == null || !AdventurerUtil.IsAlive(hero)) return false;
      return AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), _active.TargetX, _active.TargetY) <= 1100f * 1100f;
    }

    internal static bool Prepare(ContractInstance c)
    {
      if (!AqTunnelExcavation.IsSealed)
      {
        return false;
      }

      var site = Anchors.FindSite(GetRandomInt(0, 1) == 0 ? "Tanaris" : "Silithus");
      if (site < 0) site = 28;
      c.Site = Anchors.SiteNames[site];
      c.TargetX = ContractSites.AnchorX(site, 0);
      c.TargetY = ContractSites.AnchorY(site, 0);
      AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY);
      return true;
    }

    internal static void Start(ContractInstance c)
    {
      Cleanup(c);
      _active = c;
      _score = 0;
      _goal = c.Twist == ContractInstance.TwistElite ? TargetScore + 2 : TargetScore;
      _phase = 0;
      _curMound = -1;
      c.Step("Go to " + c.Site + " fault line: trap Dune Burrowers with [E] and blast them with [Q] (0 of " + I2S(_goal) + ")");
    }

    internal static void Tick(ContractInstance c)
    {
      if (_active != c) return;
      if (!AqTunnelExcavation.IsSealed)
      {
        ContractEngine.VoidWithRefund(c, "The Sundered Tunnels already breached.");
        return;
      }

      if (!c.Arrived)
      {
        if (!AdventurerUtil.HeroWithin(c.TargetX, c.TargetY, 950f))
        {
          return;
        }

        c.Arrived = true;
        c.HasMadeProgress = true;
        SetupMounds(c);
        var dur = c.Twist == ContractInstance.TwistRush ? 55f : RoundSeconds;
        _roundEndsAt = AdventurerState.Clock + dur;
        _phase = 0;
        _phaseEndsAt = AdventurerState.Clock + 1.0f;
        Tell.NoteBrann("Six Aqir burrow vents! Drop Steel Traps [E] on rumbling vents to pin the worms, then blast them with Blunderbuss [Q]!");
        _fastTask = AiApi.Every("brann aq mole", 0.25f, FastTick);
      }
    }

    internal static void OnTrapSnap(unit burrower)
    {
      if (_active == null || burrower != _burrower || !AdventurerUtil.IsAlive(burrower))
      {
        return;
      }

      _trapped = true;
      _phaseEndsAt = AdventurerState.Clock + 4.0f;
      var x = GetUnitX(burrower);
      var y = GetUnitY(burrower);
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Human\\HumanBlood\\HumanBloodRifleman.mdl", x, y));
      AdventurerUtil.FloatText(x, y, "TRAPPED! BLAST WITH [Q]!", 255, 180, 50, 2.2f);
      Cue.Play(Cue.BarHit, AdventurerState.Owner);
    }

    internal static void OnBlunderbussHit(unit caster, unit burrower, float dmg)
    {
      if (_active == null || burrower != _burrower || !AdventurerUtil.IsAlive(burrower))
      {
        return;
      }

      var x = GetUnitX(burrower);
      var y = GetUnitY(burrower);
      if (_trapped)
      {
        ShatterBurrower(x, y);
        return;
      }

      // Unpinned burrower has thick sand carapace (takes half damage and needs 2 quick shots unless trapped)
      var eff = dmg * 0.5f;
      var hp = GetUnitState(burrower, UNIT_STATE_LIFE);
      if (hp - eff <= 1f)
      {
        ShatterBurrower(x, y);
      }
      else
      {
        SetUnitState(burrower, UNIT_STATE_LIFE, hp - eff);
        AdventurerUtil.FloatText(x, y, "Glanced! Pin with Trap [E]!", 255, 160, 90, 1.5f);
      }
    }

    private static void ShatterBurrower(float x, float y)
    {
      RemoveBurrower();
      _score++;
      _phase = 0;
      _phaseEndsAt = AdventurerState.Clock + 0.75f;
      DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Other\\NeutralBuildingExplosion\\NeutralBuildingExplosion.mdl", x, y));
      AdventurerUtil.FloatText(x, y, "SHAFT COLLAPSED! (" + I2S(_score) + "/" + I2S(_goal) + ")", 120, 255, 120, 2.0f);
      Cue.Play(Cue.StepDone, AdventurerState.Owner);

      if (_active != null)
      {
        _active.Step("Collapse the Aqir shafts (" + I2S(_score) + " of " + I2S(_goal) + ")");
        if (_score >= _goal)
        {
          ContractEngine.Complete(_active);
        }
      }
    }

    private static void FastTick()
    {
      if (_active == null || !_active.Arrived)
      {
        _fastTask?.Stop();
        _fastTask = null;
        return;
      }

      var now = AdventurerState.Clock;
      var rem = _roundEndsAt - now;
      if (rem <= 0f)
      {
        OnSabotageFailed(_active);
        return;
      }

      if (_phase == 0 && now >= _phaseEndsAt)
      {
        // Pick next mound (never same twice in a row)
        var next = GetRandomInt(0, MoundCount - 1);
        if (next == _curMound) next = (next + 1) % MoundCount;
        _curMound = next;
        _phase = 1;
        _phaseEndsAt = now + 0.85f;
        var dust = AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", _mx[next], _my[next]);
        BlzSetSpecialEffectScale(dust, 1.25f);
        DestroyEffect(dust);
        AdventurerUtil.FloatText(_mx[next], _my[next], "RUMBLE...", 255, 210, 90, 0.9f);
      }
      else if (_phase == 1 && now >= _phaseEndsAt)
      {
        AdventurerConfig.EnsureIds();
        _trapped = false;
        _phase = 2;
        var upTime = 1.6f - _score * 0.06f;
        if (upTime < 1.15f) upTime = 1.15f;
        _phaseEndsAt = now + upTime;
        _burrower = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.DuneBurrowerId,
          _mx[_curMound], _my[_curMound], 270f);
        if (_burrower != null)
        {
          SetUnitAnimation(_burrower, "birth");
          AdventurerUtil.FloatText(_mx[_curMound], _my[_curMound], "*SKREE!*", 255, 130, 70, 1.1f);
        }
      }
      else if (_phase == 2)
      {
        if (!AdventurerUtil.IsAlive(_burrower))
        {
          _phase = 0;
          _phaseEndsAt = now + 0.7f;
          _burrower = null;
        }
        else if (now >= _phaseEndsAt)
        {
          var bx = GetUnitX(_burrower);
          var by = GetUnitY(_burrower);
          DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl", bx, by));
          AdventurerUtil.FloatText(bx, by, "Escaped!", 220, 160, 120, 1.1f);
          RemoveBurrower();
          _phase = 0;
          _phaseEndsAt = now + 0.7f;
        }
      }

      _active.Step("Trap [E] & blast [Q] Burrowers (" + I2S(_score) + " of " + I2S(_goal) + ", " + I2S(R2I(rem)) + " s)");
    }

    private static void OnSabotageFailed(ContractInstance c)
    {
      // Penalty: Ahn'Qiraj maps a shortcut (-3 min off Sundered Tunnels + 150 gold!)
      AqTunnelExcavation.ApplyBrannDelay(-180f,
        "|cffff4444Brann's tunnel sabotage failed!|r Ahn'Qiraj's scouts mapped a shortcut (-3 min to breach)!");
      if (FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq) && aq.Player != null)
      {
        SetPlayerState(aq.Player, PLAYER_STATE_RESOURCE_GOLD,
          GetPlayerState(aq.Player, PLAYER_STATE_RESOURCE_GOLD) + 150);
      }

      ContractEngine.Fail(c, "Too many Dune Burrowers escaped! Ahn'Qiraj accelerated its tunnel breach by 3 minutes.");
    }

    internal static bool Reward(ContractInstance c, player client)
    {
      if (c.Def.Code != "OP-10") return false;

      // Strategic reward: +5 minutes delay to AQ's Sundered Tunnels!
      AqTunnelExcavation.ApplyBrannDelay(300f,
        "|cff66ddffBrann collapsed an Aqir excavation shaft!|r Ahn'Qiraj's Sundered Tunnels are delayed by 5 minutes.");

      // Client reward: frontier CP +1 level + 100g salvage
      var cp = ContractSites.NearestCp(c.TargetX, c.TargetY, x => x.Owner == client);
      if (cp == null) cp = ContractSites.SeatOf(client);
      if (cp != null)
      {
        ContractEffects.RaiseControl(client, 1.0f, 1);
      }

      // Brann reward: Tempered Trap Springs (5 min faster trap arming) + 1 Tol'vir/Titan Relic!
      BrannAirStrike.TemperedSpringsUntil = AdventurerState.Clock + 300f;
      Relics.Award(GetRandomInt(0, 1) == 0 ? 5 : 7); // Tol'vir or Titan relic
      Tell.NoteBrann("Salvage Boon: Tempered Trap Springs active for 5 minutes + 1 Relic awarded!");
      return true;
    }

    internal static void Cleanup(ContractInstance c)
    {
      if (_active != c && c != null) return;
      _fastTask?.Stop();
      _fastTask = null;
      RemoveBurrower();
      for (var i = 0; i < _moundFx.Count; i++) DestroyEffect(_moundFx[i]);
      _moundFx.Clear();
      _active = null;
    }

    private static void SetupMounds(ContractInstance c)
    {
      for (var i = 0; i < MoundCount; i++)
      {
        var a = i * (6.283185f / MoundCount);
        var x = c.TargetX + RingRadius * Cos(a);
        var y = c.TargetY + RingRadius * Sin(a);
        AdventurerUtil.FindWalkable(ref x, ref y);
        _mx[i] = x;
        _my[i] = y;
        var fx = AddSpecialEffect("Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl", x, y);
        BlzSetSpecialEffectScale(fx, 1.1f);
        _moundFx.Add(fx);
      }
    }

    private static void RemoveBurrower()
    {
      if (_burrower != null && GetUnitTypeId(_burrower) != 0)
      {
        var dead = _burrower;
        _burrower = null;
        AdventurerUtil.Defer("aq burrower rm", () =>
        {
          if (dead != null && GetUnitTypeId(dead) != 0) RemoveUnit(dead);
        });
      }
      else
      {
        _burrower = null;
      }

      _trapped = false;
    }
  }
}
