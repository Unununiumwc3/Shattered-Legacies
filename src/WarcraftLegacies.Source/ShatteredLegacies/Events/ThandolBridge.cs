using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.80.4 (TODO C1): the Thandol Span for the Great Alliance. WL blocks it with invulnerable rocks (LTrc, two rows at
  // y -384 and 768, x 15488 - 16000; Regions.BridgeAmbient) and removes them at turn 30 (RockSetup).
  // - Open (20:00 while the Great Alliance stands, and when the truce ends): every rock on it dies.
  // - Seal (the truce): our own invulnerable LTrc at WL's rock spots -- WL's turn-30 removal does not know them. Units
  //   between or on the rows are put down at their side's end first (South Alliance south, everyone else north).
  // The bot's route graph follows the rocks both ways (AiRouteLive.CheckRocks, every 15 s).
  internal static class ThandolBridge
  {
    private static readonly int RockId = FourCC("LTrc");
    // WL's rocks (mapdata/WarcraftLegacies/Doodads): position and variation, all facing 270, scale 1
    private static readonly float[] RockX = { 15488f, 15616f, 15744f, 15872f, 16000f, 15488f, 15616f, 15744f, 15872f, 16000f };
    private static readonly float[] RockY = { -384f, -384f, -384f, -384f, -384f, 768f, 768f, 768f, 768f, 768f };
    private static readonly int[] RockVariation = { 3, 3, 4, 5, 4, 0, 2, 0, 2, 5 };
    private const float SouthX = 15744f;
    private const float SouthY = -800f; // walkable (map_query.py area +-150)
    private const float NorthX = 15744f;
    private const float NorthY = 1200f;

    private static readonly List<destructable> _stones = new();
    internal static bool IsOpen;

    internal static void Open()
    {
      if (IsOpen)
      {
        return;
      }

      IsOpen = true;
      var r = Rect(15232f, -512f, 17856f, 896f); // Regions.BridgeAmbient
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        if (GetDestructableTypeId(d) == RockId && GetDestructableLife(d) > 0f)
        {
          SetDestructableInvulnerable(d, false);
          KillDestructable(d);
        }
      });
      RemoveRect(r);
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
      for (var i = 0; i < RockX.Length; i++)
      {
        var d = CreateDestructable(RockId, RockX[i], RockY[i], 270f, 1f, RockVariation[i]);
        SetDestructableInvulnerable(d, true);
        _stones.Add(d);
      }

      AiApi.LogPin("thandol: the span is sealed for the truce");
    }

    // units of players between or on the two rows: to their side's end of the span
    private static void Evacuate()
    {
      var g = CreateGroup();
      var r = Rect(15360f, -480f, 16128f, 864f);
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
