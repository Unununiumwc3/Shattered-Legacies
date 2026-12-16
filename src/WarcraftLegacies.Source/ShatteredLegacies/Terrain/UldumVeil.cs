using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.85.1 (maintainer, the new layout, docs/TODO.md N79): the Veil of Uldum -- the titans' cloak that hides Uldum from
  /// the outside world. A line of 26 "Veil of Uldum" blockers (BZv0, based on LTrc, a golden shield;
  /// terrain/layout_0851.py places them) from Un'Goro's rim to the sea between Uldum and Tanaris. With Un'Goro's rim
  /// and the hill west of Uldum, Uldum is closed: in only through the veil once it fails (<see cref="FailTurn"/>),
  /// through Un'Goro's south pass once Un'Goro opens (<see cref="UngoroCrater.OpenTurn"/>) and through the aqir tunnel
  /// (<see cref="AqirTunnel"/>, open from the start). The bot's routes treat the veil as a rock group (gen_routes.py).
  /// Flyers are not stopped (no blocker stops air units -- as at every seal).
  /// </summary>
  internal static class UldumVeil
  {
    internal const int FailTurn = 18;

    // the blockers' bounding box (Doodads/Terrain_Layout_0851_Seals.json) + a margin
    private const float MinX = -13094.8f;
    private const float MinY = -17786.6f;
    private const float MaxX = -11464.3f;
    private const float MaxY = -15156.3f;
    private const float Margin = 96f;
    private static readonly int Veil = FourCC("BZv0");

    internal static bool IsOpen { get; private set; }

    internal static void Setup()
    {
      var n = Each(false);
      AiApi.LogPin("veil of uldum: " + I2S(n) + " blockers until turn " + I2S(FailTurn));
      GameTimeManager.RegisterOnTurn(FailTurn, () => AiApi.Safe("veil of uldum fails", Fail), null, "uldum_veil");
    }

    /// <summary>the titans' cloak fails: the veil's blockers die (also the test command)</summary>
    internal static void Fail()
    {
      if (IsOpen)
      {
        return;
      }

      IsOpen = true;
      Each(true);
      RosterSwap.Announce("|cffffcc00The Veil of Uldum fails.|r The titans' cloak no longer hides Uldum -- its gates to " +
                          "Tanaris lie open.");
      AiApi.LogPin("veil of uldum: open");
    }

    private static int Each(bool kill)
    {
      var count = 0;
      var r = Rect(MinX - Margin, MinY - Margin, MaxX + Margin, MaxY + Margin);
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        if (GetDestructableTypeId(d) == Veil && GetDestructableLife(d) > 0f)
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
      return count;
    }
  }
}
