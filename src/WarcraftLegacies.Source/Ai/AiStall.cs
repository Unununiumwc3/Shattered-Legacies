#pragma warning disable CS0626 // Clock is a CSharp.lua template, not a DLL import
namespace WarcraftLegacies.Source.Ai
{
  // 0.88.3: names what makes the game hang. The scheduler's 0.25-s timer cannot fire while the game hangs, so a long
  // real-time gap between two slots is a freeze: inside a bot / fork task (its name) or outside all of them (one-shot
  // events of the map, the engine loading models). Wall-clock time differs per player: it is only SHOWN and logged,
  // never used for a decision (desync, docs/LESSONS.md rule 14).
  // 0.89.2: a gap outside the tasks is mostly the player: pause, menu, another window (single player stops then). It goes
  // to the log only, with what can be known; on the screen comes only a hang measured INSIDE one of our tasks.
  internal static class AiStall
  {
    private const float GapSeconds = 1f;    // slot to slot beyond the timer's own 0.25 s
    private const float TaskSeconds = 0.25f;
    private const int MaxMessages = 12;
    private static float _slotEnd = -1f;
    private static bool _wasActive = true;
    private static int _messages;

    /// @CSharpLua.Template = "os.clock()"
    internal static extern float Clock();

    internal static void SlotStart()
    {
      if (_slotEnd >= 0f)
      {
        var gap = Clock() - _slotEnd - AiScheduler.SlotSeconds;
        if (gap > GapSeconds)
        {
          Report(gap, "outside the bot tasks (" + (_wasActive && BlzIsLocalClientActive()
            ? "pause, menu, model loading or a map event)" : "the game window was not active: no real freeze)"), false);
        }
      }
    }

    internal static void SlotEnd()
    {
      _wasActive = BlzIsLocalClientActive();
      _slotEnd = Clock();
    }

    internal static void Task(string name, float started)
    {
      var time = Clock() - started;
      if (time > TaskSeconds)
      {
        Report(time, "in task \"" + name + "\"", time > GapSeconds);
      }
    }

    private static void Report(float seconds, string where, bool onScreen)
    {
      if (_messages >= MaxMessages && !onScreen)
      {
        return;
      }

      _messages++;
      var text = (onScreen ? "FREEZE " : "gap ") + R2S(seconds) + " s before slot " + I2S(AiScheduler.SlotNo) + " (game second "
                 + I2S(R2I(AiScheduler.SlotNo * AiScheduler.SlotSeconds)) + "): " + where;
      SimpleBot.LogPin(text);
      if (onScreen && AiDebug.Access != AiDebug.CommandAccess.Off)
      {
        DisplayTimedTextToPlayer(GetLocalPlayer(), 0, 0, 30, "|cffff8040" + text + "|r");
      }
    }
  }
}
