using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using MacroTools.Localization;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story
{
  // 0.89.0: single story output channel for Brann.
  // Enforces audience rules, 60 s per-kind alarm cooldown, and max 1 Brann Story per turn (G38).
  internal static class Tell
  {
    private static Dictionary<string, float> _lastAlarm = new();
    private static int _lastStoryTurn = -99;
    private static List<string> _waitingHead = new();
    private static List<string> _waitingText = new();

    internal static void Say(player to, string speaker, string text)
    {
      if (to == null || string.IsNullOrEmpty(text))
      {
        return;
      }

      to.QueueDialogue(new TextLine(speaker, text));
    }

    internal static void SayBrann(string speaker, string text)
    {
      if (AdventurerState.IsHuman && AdventurerState.Owner != null)
      {
        Say(AdventurerState.Owner, speaker, text);
      }
    }

    internal static void Note(player to, string text)
    {
      if (to == null || string.IsNullOrEmpty(text))
      {
        return;
      }

      DisplayTimedTextToPlayer(to, 0, 0, 12f, "|cff88ccff" + Loc.Get(text) + "|r");
    }

    internal static void NoteBrann(string text)
    {
      if (AdventurerState.IsHuman && AdventurerState.Owner != null)
      {
        Note(AdventurerState.Owner, text);
      }
    }

    internal static void Alarm(player to, string kind, string text, bool ping = false, float px = 0f, float py = 0f)
    {
      if (to == null || string.IsNullOrEmpty(text))
      {
        return;
      }

      var key = I2S(GetPlayerId(to)) + ":" + (kind ?? "");
      if (_lastAlarm.TryGetValue(key, out var at) && AdventurerState.Clock - at < 60f)
      {
        return;
      }

      _lastAlarm[key] = AdventurerState.Clock;
      DisplayTimedTextToPlayer(to, 0, 0, 12f, "|cffffcc00" + Loc.Get(text) + "|r");
      if (ping && GetLocalPlayer() == to)
      {
        PingMinimap(px, py, 5f);
      }
    }

    internal static void Story(string headline, string fullText)
    {
      // G38: at most one Brann Story line per turn. 0.89.1: a second one waits (it was lost: the tomb, the titan and the
      // side he picks come in the same moment), at most three wait.
      var turn = GameTimeManager.Turn;
      if (turn == _lastStoryTurn)
      {
        if (_waitingHead.Count < 3)
        {
          _waitingHead.Add(headline);
          _waitingText.Add(fullText);
        }

        return;
      }

      _lastStoryTurn = turn;
      Announcer.Story("|cffffcc00" + Loc.Get(headline) + ":|r " + Loc.Get(fullText), "|cffffcc00" + Loc.Get(headline) + "|r");
    }

    internal static void PlayWaitingStory()
    {
      if (_waitingHead.Count == 0 || GameTimeManager.Turn == _lastStoryTurn)
      {
        return;
      }

      var head = _waitingHead[0];
      var text = _waitingText[0];
      _waitingHead.RemoveAt(0);
      _waitingText.RemoveAt(0);
      Story(head, text);
    }

    internal static bool PlayKey(player to, string key)
    {
      LinesCore.EnsureLoaded();
      if (!LinesCore.All.TryGetValue(key, out var entry))
      {
        return false;
      }

      if (entry.Channel == "Say")
      {
        Say(to, entry.Speaker, entry.Text);
      }
      else if (entry.Channel == "Note")
      {
        Note(to, entry.Text);
      }
      else if (entry.Channel == "Alarm")
      {
        Alarm(to, key, entry.Text);
      }
      else if (entry.Channel == "Story")
      {
        Story(entry.Speaker, entry.Text);
      }
      else
      {
        DisplayTimedTextToPlayer(to, 0, 0, 14f, "|cffffcc00[" + Loc.Get(entry.Speaker) + "]|r " + Loc.Get(entry.Text));
      }

      return true;
    }

    internal static string GetText(string key)
    {
      LinesCore.EnsureLoaded();
      return LinesCore.All.TryGetValue(key, out var e) ? e.Text : "";
    }
  }
}
