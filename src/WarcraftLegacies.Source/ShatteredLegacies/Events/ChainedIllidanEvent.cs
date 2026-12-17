using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.85.5 (maintainer: "I can't find chained Illidan when the Black Temple falls -- there is room slightly south of the
  /// Black Temple's CP"): when the Black Temple (o00F) is destroyed, Illidan appears chained in that room -- pinned
  /// between four dark pillars (terrain/layout_0855.py) by the Aerial Shackles' lightning, like chained Magtheridon. The
  /// Illidari fallback still takes the hero for good (IllidariFallback: "Illidan is gone for good" -- he is here).
  /// Freeing him (the Druids purge him, Maiev takes his power) is still TODO N19.
  /// </summary>
  internal static class ChainedIllidanEvent
  {
    internal const float SpotX = 7116f;          // terrain/layout_0855.py: ILLIDAN
    internal const float SpotY = -30624f;
    private const float PillarOffset = 180f;     // terrain/layout_0855.py: the pillars stand at the spot +-180, +-180
    private const float PillarTopZ = 250f;
    private const float BodyZ = 110f;
    private static readonly List<lightning> Shackles = new();
    private static unit? _chained;

    internal static void Setup()
    {
      // after the legends have their units (the Black Temple is a capital legend)
      var t = CreateTimer();
      TimerStart(t, 2f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("chained illidan setup", Watch);
      });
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

      PingMinimap(SpotX, SpotY, 4f);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 12f,
          "|cff55ff55The Black Temple has fallen.|r Illidan Stormrage lies in fel shackles among its ruins.");
      }

      AiApi.LogPin("chained Illidan at the Black Temple");
    }
  }
}
