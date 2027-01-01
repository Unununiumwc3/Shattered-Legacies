using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses
{
  // 0.89.5: The Curator (nZ58) -- Anti-Physical Void Vault Boss showcasing the variable-choke Blunderbuss!
  // - 90% Physical Damage Reduction (enforced in DamageRules.cs); +40% vulnerable to magical Blunderbuss [Q].
  // - Spawns orbiting Astral Flares (nZ59) that physically intercept Blunderbuss lines ("Blocked!").
  //   Brann must clear a gap (Close Wide Buckshot / Trap) OR ricochet a Long Thin Slug off the Void Vault walls!
  // - Also fires wall-bouncing Arcane Bolts off the arena walls.
  // - Reward: Curator's Arcane Core (IZjl) + Ricochet Rounds unlocked (+1 wall bounce) + Patron Arcane Boon!
  internal static class BossCurator
  {
    internal static bool IsActive;
    internal static bool Defeated;
    internal static unit BossUnit;

    private static List<unit> _flares = new();
    private static float _orbitAngle;
    private static float _nextFlareAt;
    private static float _nextBoltAt;
    private static AiRepeat _tickTask;

    internal static void StartEncounter()
    {
      StopEncounter();
      AdventurerConfig.EnsureIds();
      BossUnit = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.BossCuratorId,
        BrannArena.CenterX, BrannArena.CenterY + 260f, 270f);
      if (BossUnit == null)
      {
        return;
      }

      IsActive = true;
      _orbitAngle = 0f;
      _nextFlareAt = AdventurerState.Clock + 2f;
      _nextBoltAt = AdventurerState.Clock + 6f;
      SpawnFlareRing(4);

      Tell.NoteBrann("|cff88ccffThe Curator awakens!|r 90% Physical Resistance -- clear orbiting Astral Flares or ricochet Blunderbuss [Q] off the vault walls!");
      _tickTask = AiApi.Every("brann curator", 0.5f, Tick);
    }

    internal static void StopEncounter()
    {
      IsActive = false;
      _tickTask?.Stop();
      _tickTask = null;
      for (var i = 0; i < _flares.Count; i++)
      {
        var f = _flares[i];
        if (f != null && GetUnitTypeId(f) != 0) RemoveUnit(f);
      }

      _flares.Clear();
      if (BossUnit != null && GetUnitTypeId(BossUnit) != 0)
      {
        RemoveUnit(BossUnit);
      }

      BossUnit = null;
    }

    private static void Tick()
    {
      if (!IsActive) return;

      if (!AdventurerUtil.IsAlive(BossUnit))
      {
        OnVictory();
        return;
      }

      var now = AdventurerState.Clock;
      var bx = GetUnitX(BossUnit);
      var by = GetUnitY(BossUnit);

      // Keep living Astral Flares orbiting around The Curator to shield firing lines
      _orbitAngle += 0.35f;
      var aliveCount = 0;
      for (var i = _flares.Count - 1; i >= 0; i--)
      {
        var f = _flares[i];
        if (!AdventurerUtil.IsAlive(f))
        {
          _flares.RemoveAt(i);
          continue;
        }

        aliveCount++;
      }

      for (var i = 0; i < _flares.Count; i++)
      {
        var a = _orbitAngle + i * (6.283185f / (_flares.Count > 0 ? _flares.Count : 1));
        var ox = bx + 245f * Cos(a);
        var oy = by + 245f * Sin(a);
        IssuePointOrder(_flares[i], "move", ox, oy);
      }

      // Respawn Astral Flares every 12 s (up to 5 max)
      if (now >= _nextFlareAt && aliveCount < 5)
      {
        _nextFlareAt = now + 12f;
        var add = 5 - aliveCount;
        if (add > 2) add = 2;
        SpawnFlareRing(add);
        AdventurerUtil.FloatText(bx, by, "Astral Flares summoned!", 140, 210, 255, 1.8f);
      }

      // Fire a wall-bouncing Arcane Bolt toward Brann every 7 s
      if (now >= _nextBoltAt && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        _nextBoltAt = now + 7.5f;
        FireMirrorBolt(bx, by, GetUnitX(AdventurerState.Hero), GetUnitY(AdventurerState.Hero));
      }
    }

    private static void SpawnFlareRing(int count)
    {
      if (!AdventurerUtil.IsAlive(BossUnit)) return;
      var bx = GetUnitX(BossUnit);
      var by = GetUnitY(BossUnit);
      for (var i = 0; i < count; i++)
      {
        var a = _orbitAngle + i * (6.283185f / count);
        var fx = bx + 245f * Cos(a);
        var fy = by + 245f * Sin(a);
        var flare = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.AstralFlareId, fx, fy, 270f);
        if (flare != null)
        {
          _flares.Add(flare);
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Feedback\\SpellBreakerAttack.mdl", fx, fy));
        }
      }
    }

    private static void FireMirrorBolt(float sx, float sy, float tx, float ty)
    {
      var ang = Atan2(ty - sy, tx - sx);
      var px = sx;
      var py = sy;
      var bounces = 2;
      var fx = AddSpecialEffect("Abilities\\Weapons\\AncestralGuardianMissile\\AncestralGuardianMissile.mdl", px, py);
      BlzSetSpecialEffectScale(fx, 1.35f);
      var step = 0;
      // Sub-0.25s boss bolt motion timer (0.04 s, max 1.6 s)
      var pt = CreateTimer();
      TimerStart(pt, 0.04f, true, () =>
      {
        step++;
        var nx = px + 36f * Cos(ang);
        var ny = py + 36f * Sin(ang);
        if (bounces > 0 && BrannArena.TryReflect(px, py, ref nx, ref ny, ref ang))
        {
          bounces--;
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Feedback\\SpellBreakerAttack.mdl", nx, ny));
        }

        px = nx;
        py = ny;
        BlzSetSpecialEffectX(fx, px);
        BlzSetSpecialEffectY(fx, py);

        var hero = AdventurerState.Hero;
        var hit = IsActive && AdventurerUtil.IsAlive(hero)
                  && AdventurerUtil.DistSq(px, py, GetUnitX(hero), GetUnitY(hero)) <= 85f * 85f;
        if (hit || !IsActive || step >= 40)
        {
          PauseTimer(pt);
          DestroyTimer(pt);
          DestroyEffect(fx);
          if (hit && AdventurerUtil.IsAlive(BossUnit))
          {
            UnitDamageTarget(BossUnit, hero, 95f, false, false, ATTACK_TYPE_NORMAL, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
            AdventurerUtil.FloatText(px, py, "Arcane Ricochet!", 160, 190, 255, 1.4f);
          }
        }
      });
    }

    private static void OnVictory()
    {
      Defeated = true;
      IsActive = false;
      _tickTask?.Stop();
      _tickTask = null;
      for (var i = 0; i < _flares.Count; i++)
      {
        var f = _flares[i];
        if (f != null && GetUnitTypeId(f) != 0) RemoveUnit(f);
      }

      _flares.Clear();
      BossUnit = null;

      BlunderbussLine.RicochetUnlocked = true;
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        var core = UnitAddItemById(AdventurerState.Hero, AdventurerConfig.CoreCuratorId);
        if (core == null)
        {
          CreateItem(AdventurerConfig.CoreCuratorId, BrannArena.CenterX, BrannArena.CenterY);
        }

        AddHeroXP(AdventurerState.Hero, 1400, true);
      }

      World.Favor.Add(5, "The Curator defeated");
      Cue.Play(Cue.ContractDone, AdventurerState.Owner);
      Tell.NoteBrann("|cffffcc00The Curator is defeated!|r Awarded Curator's Arcane Core + Ricochet Rounds (+1 Vault bounce, +5 Favor). Step on the south Exit Rune to leave!");
    }
  }
}
