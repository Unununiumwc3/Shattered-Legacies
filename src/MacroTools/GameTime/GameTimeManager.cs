using System;
using System.ComponentModel;

namespace MacroTools.GameTime;

/// <summary>Counts the elapsed game time, displayed in number of turns passed.</summary>
public static class GameTimeManager
{
  /// <summary>
  /// The duration of a single turn, in seconds.
  /// </summary>
  public const int TurnDuration = 60;

  /// <summary>
  /// Gets the current turn number.
  /// </summary>
  public static int Turn { get; private set; }

  /// <summary>[SL] (0.57.3): while true, callbacks registered for past turns run on the next turn (a faction that
  /// arrives mid-game registers its quests' turn callbacks). Set by Shattered Legacies around such a registration.</summary>
  public static bool ClampPastTurns { get; set; }

  /// <summary>[SL] (0.57.2): seconds left in the current turn (0 before the turn timer starts).</summary>
  public static float TurnTimeRemaining => _turnTimer == null ? 0f : TimerGetRemaining(_turnTimer);

  private static timer? _turnTimer;
  private static readonly TurnScheduler _turnScheduler = new();

  /// <summary>Starts the timers that keeps trac of the game's ticks and turns.</summary>
  public static void Start()
  {
    if (_turnTimer != null)
    {
      throw new InvalidOperationException($"{nameof(GameTimeManager)} has already been initialized.");
    }

    _turnTimer = timer.Create();
    _turnTimer.Start(TurnDuration, true, EndTurn);
  }

  /// <summary>
  /// Creates a <see cref="timerdialog"/> attached to the turn timer.
  /// </summary>
  /// <exception cref="InvalidOperationException">
  /// Thrown if the <see cref="GameTimeManager"/> has not been initialized.
  /// </exception>
  /// <remarks>
  /// <see cref="Start"/> must be called before invoking this method. The returned
  /// dialog reflects the countdown of the current turn, whose duration is defined
  /// by <see cref="TurnDuration"/>.
  /// </remarks>
  public static timerdialog CreateDialog()
  {
    if (_turnTimer == null)
    {
      throw new InvalidOperationException($"{nameof(GameTimeManager)} has not been initialized. Call {nameof(Start)} before creating a timer dialog.");
    }

    return timerdialog.Create(_turnTimer);
  }

  /// <summary>Execute once on the given turn.</summary>
  public static void RegisterOnTurn(int startTurn, Action callback, Func<bool>? condition = null, string diagnosticName = "")
  {
    _turnScheduler.Register(startTurn, callback, startTurn, 1, condition, diagnosticName);
  }

  /// <summary>Execute repeatedly every N turns starting from startTurn, bounded.</summary>
  public static void RegisterOnTurnRange(int startTurn, int endTurn, Action callback, int interval = 1, Func<bool>? condition = null, string diagnosticName = "")
  {
    _turnScheduler.Register(startTurn, callback, endTurn, interval, condition, diagnosticName);
  }

  /// <summary>Execute repeatedly every N turns starting from startTurn, indefinitely.</summary>
  public static void RegisterOnTurnRepeating(int startTurn, Action callback, int interval = 1, Func<bool>? condition = null, string diagnosticName = "")
  {
    _turnScheduler.Register(startTurn, callback, TurnCallback.Infinite, interval, condition, diagnosticName);
  }

  /// <summary>Skips the game forward a number of turns.</summary>
  public static void SkipTurns(int turnSkip)
  {
    for (var i = 0; i < turnSkip; i++)
    {
      EndTurn();
    }
  }

  private static void EndTurn()
  {
    Utils.RuntimeTrace.Enter("turn:" + (Turn + 1));
    try
    {
      Turn++;
      GameTimeDialog.UpdateTitle();
      _turnScheduler.Process(Turn);
    }
    finally { Utils.RuntimeTrace.Exit(); }
  }

  [EditorBrowsable(EditorBrowsableState.Never)]
  internal static void SetTurn(int value)
  {
    Turn = value;
  }

  [EditorBrowsable(EditorBrowsableState.Never)]
  internal static void Reset()
  {
    Turn = 0;
    _turnScheduler.Callbacks.Clear();
  }
}
