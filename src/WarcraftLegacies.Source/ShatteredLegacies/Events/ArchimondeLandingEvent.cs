using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.89.2 (N88, DESIGN.md 19.11): When "Under the Burning Sky" completes, Archimonde and the Twisting Nether's
  /// non-structure army land at Satyrnaar (-14144, 6848) in staggered batches of 20 units every 0.25 s.
  /// Buildings remain on Argus and the ritual Demon Portals stay open.
  /// </summary>
  internal static class ArchimondeLandingEvent
  {
    private const float LandX = -14144f;
    private const float LandY = 6848f;
    private const int BatchSize = 20;
    private const float Spread = 240f;
    private const string FxArrive = "Abilities\\Spells\\Demon\\DarkPortal\\DarkPortalTarget.mdl";

    private static readonly List<unit> Queue = new();
    private static int _cursor;
    private static int _cliff;
    private static AiRepeat _mover;

    internal static void LandAtSatyrnaar(player? legionPlayer, List<unit> rescuedUnits)
    {
      if (legionPlayer == null || rescuedUnits == null || rescuedUnits.Count == 0)
      {
        return;
      }

      Queue.Clear();
      _cursor = 0;
      _cliff = GetTerrainCliffLevel(LandX, LandY);

      unit archimonde = null;
      for (var i = 0; i < rescuedUnits.Count; i++)
      {
        var u = rescuedUnits[i];
        if (u == null || GetUnitTypeId(u) == 0 || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        if (GetUnitTypeId(u) == UNIT_UWAR_THE_DEFILER_LEGION)
        {
          archimonde = u;
        }
        else
        {
          Queue.Add(u);
        }
      }

      if (archimonde != null)
      {
        Queue.Insert(0, archimonde);
      }

      if (Queue.Count == 0)
      {
        return;
      }

      PingMinimap(LandX, LandY, 6f);
      RosterSwap.Announce(
        "|cffff4422Archimonde and the host of the Twisting Nether descend upon Satyrnaar in Ashenvale!|r");
      AiApi.LogPin("N88: landing " + I2S(Queue.Count) + " Twisting Nether units at Satyrnaar (-14144, 6848)");

      MoveBatch();
      if (_cursor < Queue.Count)
      {
        _mover?.Stop();
        _mover = AiApi.Every("archimonde landing", 0.25f, MoveBatch);
      }
    }

    private static void MoveBatch()
    {
      var moved = 0;
      while (_cursor < Queue.Count && moved < BatchSize)
      {
        var u = Queue[_cursor];
        _cursor++;
        if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var isArchimonde = GetUnitTypeId(u) == UNIT_UWAR_THE_DEFILER_LEGION;
        var x = isArchimonde ? LandX : LandX + GetRandomReal(-Spread, Spread);
        var y = isArchimonde ? LandY : LandY + GetRandomReal(-Spread, Spread);
        if (IsTerrainPathable(x, y, PATHING_TYPE_WALKABILITY) || GetTerrainCliffLevel(x, y) != _cliff)
        {
          x = LandX;
          y = LandY;
        }

        SetUnitPosition(u, x, y);
        if (GetTerrainCliffLevel(GetUnitX(u), GetUnitY(u)) != _cliff)
        {
          SetUnitPosition(u, LandX, LandY);
        }

        if (isArchimonde || moved < 4)
        {
          DestroyEffect(AddSpecialEffectTarget(FxArrive, u, "origin"));
        }

        moved++;
      }

      if (_cursor >= Queue.Count)
      {
        Queue.Clear();
        _mover?.Stop();
        _mover = null;
      }
    }
  }
}
