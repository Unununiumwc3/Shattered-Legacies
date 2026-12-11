using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.80.4 (TODO C1): the Thandol Span for the Great Alliance.
  // 0.82.0 (TODO C12): WL's preplaced bridge rocks are removed from map data and RockSetup ([SL]), so the span is
  // open from the start while the Great Alliance stands (no rocks, no death animation at minute 0). Seal() places two
  // gapless rows of 7 invulnerable LTrc rocks across the full bridge deck (x 15328..16096 at y 0 and 640, covering
  // 15264..16160 over the 15360..16032 walkable width) ONLY during the truce; Open() removes them via RemoveDestructable.
  // gen_routes.py registers those exact truce rock coordinates so AiRouteLive.CheckRocks tracks the span both ways.
  internal static class ThandolBridge
  {
    private static readonly int RockId = FourCC("LTrc");
    private const float SealStartX = 15328f;
    private const float SealStepX = 128f;
    private const int SealCountPerRow = 7;
    private static readonly float[] SealRowY = { 0f, 640f };
    private static readonly int[] SealVariation = { 0, 2, 3, 4, 5, 1, 3 };

    private const float EvacMinX = 15264f;
    private const float EvacMinY = -160f;
    private const float EvacMaxX = 16160f;
    private const float EvacMaxY = 800f;
    private const float SouthX = 15744f;
    private const float SouthY = -800f; // walkable (map_query.py area +-150)
    private const float NorthX = 15744f;
    private const float NorthY = 1200f;

    private static readonly List<destructable> _stones = new();
    internal static bool IsOpen = true;

    internal static void Open()
    {
      if (IsOpen && _stones.Count == 0)
      {
        return;
      }

      IsOpen = true;
      for (var i = 0; i < _stones.Count; i++)
      {
        RemoveDestructable(_stones[i]);
      }

      _stones.Clear();
      AiApi.LogPin("thandol: the span is open");
    }

    internal static void Seal()
    {
      IsOpen = false;
      if (_stones.Count > 0)
      {
        return;
      }

      Evacuate();
      for (var r = 0; r < SealRowY.Length; r++)
      {
        var y = SealRowY[r];
        for (var i = 0; i < SealCountPerRow; i++)
        {
          var x = SealStartX + SealStepX * i;
          var d = CreateDestructable(RockId, x, y, 270f, 1f, SealVariation[(i + r * 3) % SealVariation.Length]);
          SetDestructableInvulnerable(d, true);
          _stones.Add(d);
        }
      }

      AiApi.LogPin("thandol: the span is sealed for the truce (" + I2S(_stones.Count) + " rocks)");
    }

    // units of players between or on the two rows: to their side's end of the span
    private static void Evacuate()
    {
      var g = CreateGroup();
      var r = Rect(EvacMinX, EvacMinY, EvacMaxX, EvacMaxY);
      GroupEnumUnitsInRect(g, r, null);
      RemoveRect(r);
      var list = new List<unit>();
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        list.Add(u);
      }

      DestroyGroup(g);
      for (var i = 0; i < list.Count; i++)
      {
        var v = list[i];
        var owner = GetOwningPlayer(v);
        if (GetPlayerId(owner) >= 24 || IsUnitType(v, UNIT_TYPE_STRUCTURE) || GetUnitState(v, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var south = owner.GetPlayerData().Team == TeamSetup.SouthAlliance;
        SetUnitPosition(v, south ? SouthX : NorthX, south ? SouthY : NorthY);
      }
    }
  }
}
