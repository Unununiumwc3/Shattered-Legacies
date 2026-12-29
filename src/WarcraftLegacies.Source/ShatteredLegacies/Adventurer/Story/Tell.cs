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

    // 0.89.2: Brann's notes come one after the other (NoteGap), the same line not twice, at most four wait: ten lines at once
    // covered half the screen. What must be read NOW (a boss casts, an ambush) goes through Now().
    private const float NoteGap = 2.5f;
    private const float HintGap = 20.0f;
    private const int MaxWaiting = 4;
    private static List<string> _notes = new();
    private static List<string> _hints = new();
    private static float _noteRest;
    private static float _hintRest;
    private static string _lastNote = "";

    // Section 8: non-urgent hints wait until the last hint is 20 s old, and never arrive in combat (hit within 10 s)
    internal static void Hint(string text)
    {
      if (!AdventurerState.IsHuman || AdventurerState.Owner == null || string.IsNullOrEmpty(text))
      {
        return;
      }

      var inCombat = Brann.BrannSpells.LastHeroHit >= 0f && AdventurerState.Clock - Brann.BrannSpells.LastHeroHit < 10f;
      if (_hintRest <= 0f && !inCombat && _hints.Count == 0)
      {
        ShowHint(text);
      }
      else if (!_hints.Contains(text))
      {
        if (_hints.Count >= MaxWaiting) _hints.RemoveAt(0);
        _hints.Add(text);
      }
    }

    private static void ShowHint(string text)
    {
      _hintRest = HintGap;
      DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 10f, "|cffffe080" + Loc.Get(text) + "|r");
    }

    internal static void NoteBrann(string text)
    {
      if (!AdventurerState.IsHuman || AdventurerState.Owner == null || string.IsNullOrEmpty(text))
      {
        return;
      }

      if (_noteRest <= 0f && _notes.Count == 0)
      {
        ShowNote(text);
      }
      else if (text != _lastNote && !_notes.Contains(text))
      {
        if (_notes.Count >= MaxWaiting)
        {
          _notes.RemoveAt(0); // the oldest says the least
        }

        _notes.Add(text);
      }
    }

    internal static void Now(string text)
    {
      if (AdventurerState.IsHuman && AdventurerState.Owner != null)
      {
        DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 5f, "|cffffcc00" + Loc.Get(text) + "|r");
      }
    }

    private static void ShowNote(string text)
    {
      _lastNote = text;
      _noteRest = NoteGap;
      DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 8f, "|cff88ccff" + Loc.Get(text) + "|r");
    }

    internal static void TickNotes(float dt)
    {
      if (_noteRest > 0f)
      {
        _noteRest -= dt;
      }

      if (_noteRest <= 0f)
      {
        _lastNote = "";
        if (_notes.Count > 0 && AdventurerState.Owner != null)
        {
          var next = _notes[0];
          _notes.RemoveAt(0);
          ShowNote(next);
        }
      }

      if (_hintRest > 0f)
      {
        _hintRest -= dt;
      }

      if (_hintRest <= 0f && _hints.Count > 0 && AdventurerState.Owner != null)
      {
        var inCombat = Brann.BrannSpells.LastHeroHit >= 0f && AdventurerState.Clock - Brann.BrannSpells.LastHeroHit < 10f;
        if (!inCombat)
        {
          var next = _hints[0];
          _hints.RemoveAt(0);
          ShowHint(next);
        }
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
