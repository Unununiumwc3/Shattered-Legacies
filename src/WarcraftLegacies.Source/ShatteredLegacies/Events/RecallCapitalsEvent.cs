using MacroTools.Legends;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N36): Conquerable recall capitals on Zuldazar ("Atal'Dazar, Temple of the Loa", oZs1) and Kezan
  /// ("Kaja'mite Works", oZs2). Spawned on a 1.5s timer inside EventsSetup (AFTER TimelineSetup / StartArea.Prepare)
  /// so neutral start-area sweeps never touch them. Registered as capturable Capitals so AiRecall automatically
  /// anchors on them whenever owned by any player.
  /// 0.83.1 (maintainer): both start Neutral Hostile and stand EXACTLY where the map's own models stood (the doodads
  /// 0.83.0 removed: ZSrb variation 1 on Zuldazar, D038 on Kezan) with their facing -- a building is moved to the
  /// nearest free spot by CreateUnit, so SetUnitX/Y put it back; no pathing texture (upat ""), like the doodads.
  /// 0.85.5 (maintainer: "the click circle and the asset of Kaja'mite Works are not centred, Atal'Dazar the same"): a
  /// structure moved by SetUnitX/Y off the build grid draws its model on the grid and its selection circle where it was
  /// put. Both are now created on the grid spot nearest the doodad's (32-unit cells) and only put back when CreateUnit
  /// moved them further than one cell; the pin log says how far it moved them.
  /// </summary>
  internal static class RecallCapitalsEvent
  {
    private const float AtalDazarX = -2967.2f;   // 0.85.1: Zandalar moved 2048 east, 512 south (terrain/layout_0851.py)
    private const float AtalDazarY = -15595.2f;
    private const float KajamiteX = -2110.2f;
    private const float KajamiteY = -7326.3f;
    private const float AtalDazarFacing = 3.97f;   // the doodad's 0.0692 rad
    private const float KajamiteFacing = 259.82f;  // the doodad's 4.5347 rad

    internal static Capital AtalDazar;
    internal static Capital KajamiteWorks;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("recall capitals setup", () =>
        {
          var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);

          var atalUnit = Place(hostile, Objects0830.AtalDazar, AtalDazarX, AtalDazarY, AtalDazarFacing);
          AtalDazar = new Capital
          {
            Unit = atalUnit,
            Capturable = true,
          };
          CapitalManager.Register(AtalDazar);

          var kajaUnit = Place(hostile, Objects0830.KajamiteWorks, KajamiteX, KajamiteY, KajamiteFacing);
          KajamiteWorks = new Capital
          {
            Unit = kajaUnit,
            Capturable = true,
          };
          CapitalManager.Register(KajamiteWorks);
        });
      });
    }

    private const float Grid = 32f;

    private static float Snap(float v) => R2I(v / Grid + (v >= 0 ? 0.5f : -0.5f)) * Grid;

    private static unit Place(player owner, int type, float x, float y, float facing)
    {
      var sx = Snap(x);
      var sy = Snap(y);
      var u = CreateUnit(owner, type, sx, sy, facing);
      var dx = GetUnitX(u) - sx;
      var dy = GetUnitY(u) - sy;
      var moved = SquareRoot(dx * dx + dy * dy);
      if (moved > Grid)
      {
        SetUnitX(u, sx);
        SetUnitY(u, sy);
      }

      AiApi.LogPin("recall capital " + GetUnitName(u) + " at " + I2S(R2I(sx)) + "," + I2S(R2I(sy)) + " (CreateUnit moved it "
                   + I2S(R2I(moved)) + ")");
      return u;
    }
  }
}
