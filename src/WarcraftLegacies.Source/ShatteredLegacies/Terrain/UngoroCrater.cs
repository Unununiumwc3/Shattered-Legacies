using MacroTools.DummyCasters;
using MacroTools.GameTime;
using MacroTools.Utils;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WCSharp.Effects;
using WCSharp.Missiles;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.85.1 (maintainer, the new layout, docs/TODO.md N78): Un'Goro Crater is closed at the start. Its own wall of
  /// trees and rocks runs round it (0.85.2: terrain/layout_0852.py closed the wall's gaps with the crater's trees --
  /// the 0.85.1 rock rim is gone); its three passes -- north (Spinebark Grove),
  /// south-east (Tanaris) and south (Uldum) -- are sealed by five invulnerable rocks (LTrc) each. While it is closed the
  /// crater's own volcano (the doodad D05Q "Blackrock Volcano", the map's asset, size unchanged) erupts: lava boulders
  /// fly from it to random spots, the spread growing from the cone until it covers the crater floor. At
  /// <see cref="OpenTurn"/> the eruption weakens: the rocks die (the bot's routes follow them: gen_routes.py makes them
  /// rock groups) and a lasting hazard stays -- every few seconds one boulder hits a random spot of the crater.
  /// 0.85.3 (maintainer N78): the boulders hurt from the beginning (before: show only while closed) -- a natural
  /// defence both ways, which the bot does NOT avoid. They hurt every unit that is not magic immune (no structures):
  /// the crater's own creeps are magic immune fire elementals since 0.85.3 (content/fixes_0853.py: Ember, Fire and
  /// Magma Elementals, the imported fire elemental model in three sizes), so the volcano spares its guards.
  /// </summary>
  internal static class UngoroCrater
  {
    internal const int OpenTurn = 20; // 0.85.2 (maintainer): not before turn 20 (0.85.1: 12)

    // the volcano doodad's spot (Doodads/-13312_-13312.json) -- the eruption starts here
    internal const float VolcanoX = -13690.764f;
    internal const float VolcanoY = -13709.771f;

    // the crater floor inside the rim (layout_0851.py: ellipse centre / radii minus the rim's width)
    private const float CentreX = -13760f;
    private const float CentreY = -13580f;
    private const float FloorRX = 1300f - 330f;
    private const float FloorRY = 1700f - 330f;

    // the four passes (rim_point(angle, -165)): north, south-east, south, and (0.86.0 N85) west -- five rocks each
    private static readonly float[] PassX = { -14053.8f, -12890.5f, -13562.9f, -14895.0f };
    private static readonly float[] PassY = { -12146.3f, -14534.0f, -15041.7f, -13580.0f };
    private const float PassReach = 360f;
    private static readonly int Rock = FourCC("LTrc");
    private static readonly int VolcanoStunId = FourCC("AZh0"); // 0.86.0 (N78): base ACtb, order creepthunderbolt

    private const string BoulderModel = @"Abilities\Spells\Other\Volcano\VolcanoMissile.mdl";
    private const string ImpactModel = @"Abilities\Spells\Other\Volcano\VolcanoDeath.mdl";
    private const float Tick = 0.5f;
    private const float SpreadStart = 150f;   // reach of the first boulders around the cone
    private const float SpreadFull = 1500f;   // the whole floor
    private const float SpreadGrowth = 6f;    // per tick: the full crater after ~2 minutes
    private const int HazardEvery = 8;        // ticks between two boulders once open (4 s)
    private const float HazardDamage = 120f;
    private const float HazardRadius = 180f;

    internal static bool IsOpen { get; private set; }
    private static float _spread = SpreadStart;
    private static int _ticks;
    private static unit? _stunCaster;
    private static int _ev7Mode;        // 0=normal, 1=Wrath (200 dmg, 260 rad, 3s), 2=Sleep (0 dmg)
    private static int _ev7UntilTurn;

    // 0.89.0 (EV-7 Heart of the Volcano): switches Un'Goro eruption intensity for 10 turns
    internal static void SetContractMode(int mode, int turns)
    {
      _ev7Mode = mode;
      _ev7UntilTurn = GameTimeManager.Turn + turns;
    }

    internal static void Setup()
    {
      _stunCaster = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), DummyCasterManager.UnitTypeId, VolcanoX, VolcanoY, 0f);
      SetUnitInvulnerable(_stunCaster, true);
      ShowUnit(_stunCaster, false);
      var n = EachRock(false);
      AiApi.LogPin("un'goro: " + I2S(n) + " rocks seal the crater until turn " + I2S(OpenTurn));
      AiApi.Every("un'goro eruption", Tick, OnTick);
      GameTimeManager.RegisterOnTurn(OpenTurn, () => AiApi.Safe("un'goro opens", Open), null, "ungoro_open");
    }

    /// <summary>the eruption weakens: the passes open, the hazard stays (also the test command)</summary>
    internal static void Open()
    {
      if (IsOpen)
      {
        return;
      }

      IsOpen = true;
      EachRock(true);
      RosterSwap.Announce("|cffff8000The eruption in Un'Goro Crater is weakening.|r Rockfalls have cleared its passes " +
                          "-- but the volcano still hurls boulders into the crater.");
      AiApi.LogPin("un'goro: open");
    }

    private static int EachRock(bool kill)
    {
      var count = 0;
      for (var i = 0; i < PassX.Length; i++)
      {
        var r = Rect(PassX[i] - PassReach, PassY[i] - PassReach, PassX[i] + PassReach, PassY[i] + PassReach);
        EnumDestructablesInRect(r, null, () =>
        {
          var d = GetEnumDestructable();
          if (GetDestructableTypeId(d) == Rock && GetDestructableLife(d) > 0f)
          {
            SetDestructableInvulnerable(d, !kill);
            if (kill)
            {
              KillDestructable(d);
            }

            count++;
          }
        });
        RemoveRect(r);
      }

      return count;
    }

    private static void OnTick()
    {
      _ticks++;
      if (!IsOpen)
      {
        if (_spread < SpreadFull)
        {
          _spread += SpreadGrowth;
        }

        Launch(true);
        if (_ticks % 3 == 0)
        {
          Launch(true);
        }

        return;
      }

      if (_ev7Mode != 0 && GameTimeManager.Turn >= _ev7UntilTurn)
      {
        _ev7Mode = 0;
      }

      if (_ev7Mode == 2)
      {
        return; // EV-7 Sleep: eruption stops
      }

      var every = _ev7Mode == 1 ? 6 : HazardEvery; // EV-7 Wrath: every 3 s (6 ticks) instead of 4 s (8 ticks)
      if (_ticks % every == 0)
      {
        Launch(true);
      }
    }

    // one boulder from the cone to a random spot on the floor within the current spread
    private static void Launch(bool harmful)
    {
      var reach = IsOpen ? SpreadFull : _spread;
      float x = VolcanoX, y = VolcanoY;
      for (var attempt = 0; attempt < 6; attempt++)
      {
        var a = GetRandomReal(0f, 6.2832f);
        var d = reach * SquareRoot(GetRandomReal(0.02f, 1f));
        var tx = VolcanoX + d * Cos(a);
        var ty = VolcanoY + d * Sin(a);
        var nx = (tx - CentreX) / FloorRX;
        var ny = (ty - CentreY) / FloorRY;
        if (nx * nx + ny * ny <= 1f)
        {
          x = tx;
          y = ty;
          break;
        }
      }

      MissileSystem.Add(new VolcanoBoulder(Player(PLAYER_NEUTRAL_PASSIVE), VolcanoX, VolcanoY, x, y)
      {
        Harmful = harmful,
        EffectString = BoulderModel,
        EffectScale = IsOpen ? 1.4f : 1.0f,
        Speed = 700f,
        Arc = 0.35f,
        CasterLaunchZ = 350f,
        TargetImpactZ = 0f,
        CollisionRadius = 0
      });
    }

    private sealed class VolcanoBoulder : BasicMissile
    {
      internal bool Harmful { get; init; }

      internal VolcanoBoulder(player owner, float x, float y, float targetX, float targetY)
        : base(owner, x, y, targetX, targetY)
      {
      }

      public override void OnImpact()
      {
        var boom = effect.Create(ImpactModel, MissileX, MissileY);
        EffectSystem.Add(boom, 2f);
        if (!Harmful)
        {
          return;
        }

        var rad = _ev7Mode == 1 ? 260f : HazardRadius;
        var dmg = _ev7Mode == 1 ? 200f : HazardDamage;
        foreach (var u in GlobalGroup.EnumUnitsInRange(MissileX, MissileY, rad))
        {
          if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE) ||
              BlzIsUnitInvulnerable(u) || IsUnitType(u, UNIT_TYPE_MAGIC_IMMUNE))
          {
            continue;
          }

          // life below 0.405 kills (no bounty: the volcano is nobody's)
          var life = GetUnitState(u, UNIT_STATE_LIFE) - dmg;
          SetUnitState(u, UNIT_STATE_LIFE, life > 0f ? life : 0f);
          // 0.86.0 (N78): stun surviving victims briefly (1.25 s unit / 0.75 s hero) via AZh0 dummy cast
          if (life > 0.405f && _stunCaster != null)
          {
            DummyCasterManager.GetGlobalDummyCaster().CastUnit(
              _stunCaster, VolcanoStunId, ORDER_CREEP_THUNDERBOLT, 1, u, DummyCastOriginType.Target);
          }
        }
      }
    }
  }
}
