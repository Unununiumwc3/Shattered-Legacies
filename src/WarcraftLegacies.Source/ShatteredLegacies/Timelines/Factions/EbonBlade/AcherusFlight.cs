using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade
{
  // 0.88.0+ (maintainer): ACHERUS FLIES. Once all four death knights are alive and level 10 together, "The Ebon Hold
  // Rises" unlocks permanently (a later death does not revoke it). Four non-selectable cultists visually channel around
  // Acherus during the 60s research. On completion, Acherus rises with 4 cargo slots, Remorseless Winter, Army of the
  // Dead, Death's Advance, and a Land/Take Flight (Root/Uproot) mode with a 3-target 100-dmg Death Coil volley attack.
  internal static class AcherusFlight
  {
    private const int Level = 10;
    private const float Mend = 60f;
    private const float Revive = 60f;
    private static readonly int LandToggleAbil = FourCC("AZe3");
    private static readonly int VolleyAbil = FourCC("AZe4");
    private static readonly int CultistType = FourCC("uaco");
    private static readonly int LocustAbil = FourCC("Aloc");

    private static unit _flyer;
    private static bool _burning;
    private static bool _rooted;
    private static bool _unlocked;
    private static float _homeX = -2081f;
    private static float _homeY = 18418f;
    private static readonly List<unit> _cultists = new();
    private static readonly List<lightning> _beams = new();

    internal static bool IsUnlocked => _unlocked;
    internal static bool HasRisen => _flyer != null;

    internal static void Start(player p, unit hold)
    {
      _homeX = GetUnitX(hold);
      _homeY = GetUnitY(hold);

      var t = CreateTimer();
      TimerStart(t, 5f, true, () => AiApi.Safe("acherus rises", () =>
      {
        if (_flyer != null || GetUnitTypeId(hold) == 0)
        {
          return;
        }

        if (!_unlocked && AllKnightsReady(p))
        {
          _unlocked = true;
          SetPlayerTechResearched(p, Objects088.EbonHoldRisesCondition, 1);
          DisplayTimedTextToPlayer(p, 0, 0, 15, "|cffffcc00The four Deathlords are ready.|r Acherus can rise: "
            + "research The Ebon Hold Rises at Acherus.");
        }

        if (AiApi.IsBot(p) && _unlocked)
        {
          AiApi.FreeOrder(p, hold, Objects088.EbonHoldRises);
        }
      }));

      // Visual channeling cultists during the 1-minute research
      var startTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(startTrig, p, EVENT_PLAYER_UNIT_RESEARCH_START, null);
      TriggerAddAction(startTrig, () =>
      {
        if (GetResearched() == Objects088.EbonHoldRises)
        {
          AiApi.Safe("acherus ritual start", () => SpawnCultists(GetTriggerUnit()));
        }
      });

      var cancelTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(cancelTrig, p, EVENT_PLAYER_UNIT_RESEARCH_CANCEL, null);
      TriggerAddAction(cancelTrig, () =>
      {
        if (GetResearched() == Objects088.EbonHoldRises)
        {
          AiApi.Safe("acherus ritual cancel", ClearCultists);
        }
      });

      var done = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(done, p, EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      TriggerAddAction(done, () =>
      {
        if (GetResearched() == Objects088.EbonHoldRises && _flyer == null)
        {
          AiApi.Safe("acherus lift", () =>
          {
            ClearCultists();
            Rise(p, GetTriggerUnit());
          });
        }
      });
    }

    private static void SpawnCultists(unit hold)
    {
      ClearCultists();
      if (hold == null || GetUnitTypeId(hold) == 0)
      {
        return;
      }

      var hx = GetUnitX(hold);
      var hy = GetUnitY(hold);
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      float[] ox = { -280f, 280f, -280f, 280f };
      float[] oy = { -240f, -240f, 240f, 240f };
      for (var i = 0; i < 4; i++)
      {
        var cx = hx + ox[i];
        var cy = hy + oy[i];
        var angle = Atan2(hy - cy, hx - cx) * 57.29578f;
        var c = CreateUnit(passive, CultistType, cx, cy, angle);
        UnitAddAbility(c, LocustAbil);
        SetUnitInvulnerable(c, true);
        PauseUnit(c, true);
        SetUnitAnimation(c, "channel");
        _cultists.Add(c);
        _beams.Add(AddLightningEx("DRAB", true, cx, cy, 80f, hx, hy, 220f));
      }
    }

    private static void ClearCultists()
    {
      for (var i = 0; i < _beams.Count; i++)
      {
        DestroyLightning(_beams[i]);
      }
      _beams.Clear();

      for (var i = 0; i < _cultists.Count; i++)
      {
        RemoveUnit(_cultists[i]);
      }
      _cultists.Clear();
    }

    internal static int ReadyKnightCount(player p)
    {
      var ready = 0;
      for (var i = 0; i < EbonBladeFallback.Heroes.Length; i++)
      {
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        unit u;
        var found = false;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (!found && GetUnitTypeId(u) == EbonBladeFallback.Heroes[i] && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
              && GetHeroLevel(u) >= Level)
          {
            found = true;
          }
        }

        DestroyGroup(g);
        if (found)
        {
          ready++;
        }
      }

      return ready;
    }

    private static bool AllKnightsReady(player p) => ReadyKnightCount(p) == EbonBladeFallback.Heroes.Length;

    private static void Rise(player p, unit hold)
    {
      var x = GetUnitX(hold);
      var y = GetUnitY(hold);
      var share = GetUnitState(hold, UNIT_STATE_LIFE) / GetUnitState(hold, UNIT_STATE_MAX_LIFE);
      RemoveUnit(hold);
      _flyer = CreateUnit(p, Objects088.AcherusFlying, x, y, 270f);
      UnitAddAbility(_flyer, Objects088.RemorselessWinter);
      UnitAddAbility(_flyer, Objects088.ArmyOfTheDead);
      UnitAddAbility(_flyer, Objects088.DeathsAdvance);
      BlzSetUnitWeaponBooleanField(_flyer, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false); // disabled while airborne
      SetUnitState(_flyer, UNIT_STATE_LIFE, GetUnitState(_flyer, UNIT_STATE_MAX_LIFE) * (share > 0.05f ? share : 1f));
      Undying(_flyer);
      SetupRootToggle(_flyer);
      Revival(p);
      StartBotRelocation(p);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20, "|cffffcc00Acherus rises!|r Four Deathlords channel their "
          + "will into the necropolis, and the Ebon Hold lifts into the sky.");
      }

      PingMinimap(x, y, 5f);
      AiApi.LogPin("Ebon Blade: Acherus flies");
    }

    private static void SetupRootToggle(unit flyer)
    {
      var t = CreateTrigger();
      TriggerRegisterUnitEvent(t, flyer, EVENT_UNIT_SPELL_EFFECT);
      TriggerAddAction(t, () =>
      {
        if (GetSpellAbilityId() != LandToggleAbil || _burning)
        {
          return;
        }

        AiApi.Safe("acherus root toggle", () => SetRooted(flyer, !_rooted));
      });
    }

    private static void SetRooted(unit flyer, bool root)
    {
      if (root == _rooted)
      {
        return;
      }

      if (root)
      {
        var fx = GetUnitX(flyer);
        var fy = GetUnitY(flyer);
        if (IsTerrainPathable(fx, fy, PATHING_TYPE_WALKABILITY))
        {
          DisplayTimedTextToPlayer(GetOwningPlayer(flyer), 0, 0, 6f,
            "|cffffcc00Acherus cannot land here — move over valid ground first.|r");
          return;
        }

        _rooted = true;
        SetUnitFlyHeight(flyer, 0f, 180f);
        SetUnitMoveSpeed(flyer, 0f);
        BlzSetUnitWeaponBooleanField(flyer, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
        UnitAddAbility(flyer, VolleyAbil);
      }
      else
      {
        _rooted = false;
        UnitRemoveAbility(flyer, VolleyAbil);
        BlzSetUnitWeaponBooleanField(flyer, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
        SetUnitMoveSpeed(flyer, 180f);
        SetUnitFlyHeight(flyer, 360f, 180f);
      }
    }

    // Simple periodic bot relocation to a friendly CP near the active front (or safe friendly CP)
    private static void StartBotRelocation(player p)
    {
      var t = CreateTimer();
      TimerStart(t, 35f, true, () => AiApi.Safe("acherus bot move", () =>
      {
        if (!AiApi.IsBot(p) || _flyer == null || _burning || GetUnitTypeId(_flyer) == 0)
        {
          return;
        }

        var cps = ControlPointManager.Instance.GetAllControlPoints();
        unit best = null;
        var bestScore = -1e9f;
        var fx = GetUnitX(_flyer);
        var fy = GetUnitY(_flyer);
        for (var i = 0; i < cps.Count; i++)
        {
          var u = cps[i].Unit;
          if (u == null)
          {
            continue;
          }

          var owner = GetOwningPlayer(u);
          if (owner != p && !IsPlayerAlly(owner, p))
          {
            continue;
          }

          var cx = GetUnitX(u);
          var cy = GetUnitY(u);
          if (IsTerrainPathable(cx, cy, PATHING_TYPE_WALKABILITY))
          {
            continue;
          }

          // Prefer friendly CPs that are reasonably close and not deep inside hostile concentrations
          var dist = SquareRoot((cx - fx) * (cx - fx) + (cy - fy) * (cy - fy));
          var score = -dist * 0.25f + (owner == p ? 500f : 0f);
          if (score > bestScore)
          {
            bestScore = score;
            best = u;
          }
        }

        if (best == null)
        {
          return;
        }

        var tx = GetUnitX(best);
        var ty = GetUnitY(best);
        var dSq = (tx - fx) * (tx - fx) + (ty - fy) * (ty - fy);
        if (dSq > 1200f * 1200f)
        {
          if (_rooted)
          {
            SetRooted(_flyer, false);
          }
          IssuePointOrder(_flyer, "move", tx, ty);
        }
        else if (!_rooted && !IsTerrainPathable(fx, fy, PATHING_TYPE_WALKABILITY))
        {
          SetRooted(_flyer, true);
        }
      }));
    }

    // 0 life: it burns, hangs still and invulnerable, mends to full in 60 s (handles both flying and landed forms)
    private static void Undying(unit flyer)
    {
      var hit = trigger.Create();
      hit.RegisterUnitEvent(flyer, unitevent.Damaged);
      hit.AddAction(() =>
      {
        if (_burning || @event.Damage + 1 < flyer.Life)
        {
          if (_burning)
          {
            @event.Damage = 0;
          }

          return;
        }

        @event.Damage = 0;
        _burning = true;
        flyer.Life = 1;
        SetUnitInvulnerable(flyer, true);
        PauseUnit(flyer, true);
        var fire = AddSpecialEffectTarget("Environment\\LargeBuildingFire\\LargeBuildingFire1.mdl", flyer, "origin");
        var step = GetUnitState(flyer, UNIT_STATE_MAX_LIFE) / Mend;
        var ticks = 0;
        var t = CreateTimer();
        TimerStart(t, 1f, true, () =>
        {
          ticks++;
          SetUnitState(flyer, UNIT_STATE_LIFE, GetUnitState(flyer, UNIT_STATE_LIFE) + step);
          if (ticks < Mend)
          {
            return;
          }

          DestroyTimer(t);
          DestroyEffect(fire);
          PauseUnit(flyer, false);
          SetUnitInvulnerable(flyer, false);
          SetUnitState(flyer, UNIT_STATE_LIFE, GetUnitState(flyer, UNIT_STATE_MAX_LIFE));
          _burning = false;
        });
      });
    }

    // Find nearest walkable land position so revived heroes never spawn over inaccessible water
    private static void SafeLandNear(float x, float y, out float sx, out float sy)
    {
      if (!IsTerrainPathable(x, y - 200f, PATHING_TYPE_WALKABILITY))
      {
        sx = x;
        sy = y - 200f;
        return;
      }

      for (var r = 200f; r <= 2400f; r += 200f)
      {
        for (var a = 0; a < 12; a++)
        {
          var ang = a * (3.14159265f / 6f);
          var cx = x + r * Cos(ang);
          var cy = y + r * Sin(ang);
          if (!IsTerrainPathable(cx, cy, PATHING_TYPE_WALKABILITY))
          {
            sx = cx;
            sy = cy;
            return;
          }
        }
      }

      sx = _homeX;
      sy = _homeY;
    }

    // its death knights come back at Acherus, on safe land
    private static void Revival(player p)
    {
      var t = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(t, () =>
      {
        var hero = GetTriggerUnit();
        if (!IsUnitType(hero, UNIT_TYPE_HERO))
        {
          return;
        }

        var wait = CreateTimer();
        TimerStart(wait, Revive, false, () =>
        {
          DestroyTimer(wait);
          if (GetUnitTypeId(hero) != 0 && GetUnitState(hero, UNIT_STATE_LIFE) <= 0.405f && GetOwningPlayer(hero) == p
              && _flyer != null)
          {
            SafeLandNear(GetUnitX(_flyer), GetUnitY(_flyer), out var rx, out var ry);
            ReviveHero(hero, rx, ry, true);
          }
        });
      });
    }
  }

  internal sealed class QuestEbonHoldRises : QuestData
  {
    internal QuestEbonHoldRises() : base("The Ebon Hold Rises",
      "Once all four Deathlords of the Ebon Blade reach level 10 together, they can channel the dark energies of Acherus and lift the necropolis into the sky.",
      @"ReplaceableTextures\CommandButtons\BTNBlackCitadel.blp")
    {
      AddObjective(new ObjectiveEbonHoldLevel());
      AddObjective(new ObjectiveEbonHoldRisen());
    }

    public override string RewardFlavour =>
      "With the four Deathlords empowered, Acherus tears free of the frozen earth and ascends as a flying dread citadel.";

    protected override string RewardDescription =>
      "Acherus becomes a flying necropolis with 4 cargo slots, Land/Take Flight (3-target Death Coil volley when rooted), Remorseless Winter, Army of the Dead, and Death's Advance.";
  }

  internal sealed class ObjectiveEbonHoldLevel : Objective
  {
    internal ObjectiveEbonHoldLevel()
    {
      SetDescription("All four Deathlords reach level 10 together (0/4)");
      var t = CreateTimer();
      TimerStart(t, 5f, true, () => AiApi.Safe("ebon hold quest lvl", () =>
      {
        if (Progress == QuestProgress.Complete)
        {
          return;
        }

        if (AcherusFlight.IsUnlocked)
        {
          SetDescription("All four Deathlords reach level 10 together (4/4)");
          Progress = QuestProgress.Complete;
          return;
        }

        foreach (var f in EligibleFactions)
        {
          if (f.Player != null)
          {
            var count = AcherusFlight.ReadyKnightCount(f.Player);
            SetDescription("All four Deathlords reach level 10 together (" + I2S(count) + "/4)");
          }
        }
      }));
    }
  }

  internal sealed class ObjectiveEbonHoldRisen : Objective
  {
    internal ObjectiveEbonHoldRisen()
    {
      SetDescription("Research The Ebon Hold Rises at Acherus");
      var t = CreateTimer();
      TimerStart(t, 3f, true, () => AiApi.Safe("ebon hold quest rise", () =>
      {
        if (Progress == QuestProgress.Complete)
        {
          return;
        }

        if (AcherusFlight.HasRisen)
        {
          Progress = QuestProgress.Complete;
        }
      }));
    }
  }
}
