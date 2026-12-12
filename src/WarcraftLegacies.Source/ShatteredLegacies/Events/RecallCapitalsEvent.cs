using MacroTools.Legends;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N36): Conquerable recall capitals on Zuldazar ("Atal'Dazar, Temple of the Loa", oZs1) and Kezan
  /// ("Kaja'mite Works", oZs2). Spawned on a 1.5s timer inside EventsSetup (AFTER TimelineSetup / StartArea.Prepare)
  /// so neutral start-area sweeps never touch them. Registered as capturable Capitals so AiRecall automatically
  /// anchors on them whenever owned by any player.
  /// </summary>
  internal static class RecallCapitalsEvent
  {
    private const float AtalDazarX = -5015.2f;
    private const float AtalDazarY = -15083.2f;
    private const float KajamiteX = -2110.2f;
    private const float KajamiteY = -7326.3f;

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
          var passive = Player(PLAYER_NEUTRAL_PASSIVE);

          var atalUnit = CreateUnit(passive, Objects0830.AtalDazar, AtalDazarX, AtalDazarY, 270f);
          AtalDazar = new Capital
          {
            Unit = atalUnit,
            Capturable = true,
          };
          CapitalManager.Register(AtalDazar);

          var kajaUnit = CreateUnit(passive, Objects0830.KajamiteWorks, KajamiteX, KajamiteY, 270f);
          KajamiteWorks = new Capital
          {
            Unit = kajaUnit,
            Capturable = true,
          };
          CapitalManager.Register(KajamiteWorks);
        });
      });
    }
  }
}
