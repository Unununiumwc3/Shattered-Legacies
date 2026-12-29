using System;
using MacroTools.Localization;

namespace MacroTools.GameTime;

public static class GameTimeDialog
{
  private static timerdialog? _timerDialog;

  /// <summary>[SL] (0.89.2): player whose top-center Turn timer dialog stays hidden (shown in BrannTracker instead so it never covers the 3.0 window).</summary>
  public static player? HiddenForPlayer { get; set; }

  /// <summary>
  /// Creates the game time dialog and registers it with the turn manager.
  /// </summary>
  /// <exception cref="InvalidOperationException">
  /// Thrown if the dialog has already been initialized.
  /// </exception>
  /// <remarks>
  /// The dialog display is delayed to avoid conflicts with the multiboard initialization.
  /// </remarks>
  public static void Setup()
  {
    if (_timerDialog != null)
    {
      throw new InvalidOperationException("The game time dialog has already been initialized.");
    }

    _timerDialog = GameTimeManager.CreateDialog();

    // This must be after the Multiboard is shown or the Multiboard will break.
    var delayedDisplayTimer = timer.Create();
    delayedDisplayTimer.Start(2, false, () =>
    {
      if (HiddenForPlayer == null || GetLocalPlayer() != HiddenForPlayer)
      {
        _timerDialog.IsDisplayed = true;
      }

      UpdateTitle();
      delayedDisplayTimer.Dispose();
    });
  }

  internal static void UpdateTitle()
  {
    if (_timerDialog != null)
    {
      _timerDialog.SetTitle(GameTimeManager.Turn == 0
        ? Loc.Get("Game starts in:")
        : Loc.Get("Turn {turn}").Replace("{turn}", I2S(GameTimeManager.Turn)));
    }
  }
}
