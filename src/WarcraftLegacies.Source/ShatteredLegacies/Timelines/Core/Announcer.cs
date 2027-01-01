using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.88.1: Centralized story announcer + F9 "World Chronicle" archive.
  // - Records every major story/fallback/conquest event into an optional right-side F9 quest ("World Chronicle")
  //   with newest entries at the top and clean [Turn N] headers so players never miss the lore.
  // - Flushes at most 1 queued screen banner every 3 seconds (11 s duration instead of 18-25 s) so simultaneous
  //   fallback/quest bursts never blanket the viewport.
  // - Honors -questtext off / -text off (PlayerSettings.ShowQuestText) locally on display: full lore when ON,
  //   crisp 1-line headline when OFF (zero desync).
  internal static class Announcer
  {
    private const float FlushEvery = 3f;
    private const float DefaultDuration = 11f;
    private const int MaxPending = 12;
    private const int MaxChronicleChars = 3400;

    private sealed class Entry
    {
      internal string Headline;
      internal string Full;
      internal float Duration;
    }

    private static quest _chronicle;
    private static readonly List<string> ChronicleEntries = new();
    private static readonly List<Entry> Queue = new();
    private static string _lastText = "";
    private static float _lastAt = -99f;
    private static float _clock;

    internal static void Setup()
    {
      // 0.89.5: Create World Chronicle synchronously in ShatteredLegaciesSetup (before SharedQuestSetup & InfoQuests)
      // so it is guaranteed to appear as the #1 entry under Shared Quests in F9!
      AiApi.Safe("world chronicle init", CreateChronicleQuest);
      AiApi.Every("announcer", FlushEvery, Flush);
    }

    private static void CreateChronicleQuest()
    {
      if (_chronicle != null)
      {
        return;
      }

      _chronicle = quest.Create();
      _chronicle.SetTitle("World Chronicle");
      _chronicle.SetIcon(@"ReplaceableTextures\CommandButtons\BTNManual.blp");
      _chronicle.IsRequired = false;
      _chronicle.IsEnabled = true;
      RebuildChronicle();
    }

    internal static void Story(string fullText, string headline = null, float duration = DefaultDuration)
    {
      if (string.IsNullOrEmpty(fullText))
      {
        return;
      }

      // Deduplicate identical text submitted in the same burst window
      if (fullText == _lastText && _clock - _lastAt < 10f)
      {
        return;
      }

      _lastText = fullText;
      _lastAt = _clock;

      RecordChronicle(fullText);

      if (Queue.Count >= MaxPending)
      {
        Queue.RemoveAt(0);
      }

      Queue.Add(new Entry
      {
        Headline = string.IsNullOrEmpty(headline) ? ExtractHeadline(fullText) : headline,
        Full = fullText,
        Duration = duration > 0f ? duration : DefaultDuration,
      });

      // If idle (no recent banner within FlushEvery), show immediately instead of making players wait 3s
      if (Queue.Count == 1 && _clock - _lastFlushAt >= FlushEvery)
      {
        FlushNow();
      }
    }

    private static float _lastFlushAt = -10f;

    private static void Flush()
    {
      _clock += FlushEvery;
      if (Queue.Count > 0)
      {
        FlushNow();
      }
    }

    private static void FlushNow()
    {
      if (Queue.Count == 0)
      {
        return;
      }

      var item = Queue[0];
      Queue.RemoveAt(0);
      _lastFlushAt = _clock;

      // Display-only local preference check (-questtext off / -text off): zero synced state
      var lp = player.LocalPlayer;
      var showFull = lp == null || lp.GetPlayerSettings().ShowQuestText;
      var text = showFull ? item.Full : item.Headline;
      DisplayTimedTextToPlayer(lp, 0, 0, item.Duration, text);
    }

    private static void RecordChronicle(string text)
    {
      var turn = GameTimeManager.Turn;
      var turnLabel = turn > 0 ? "Turn " + I2S(turn) : "Start";
      ChronicleEntries.Insert(0, "|cffffcc00[" + turnLabel + "]|r " + text);
      RebuildChronicle();
    }

    private static void RebuildChronicle()
    {
      if (_chronicle == null)
      {
        return;
      }

      var header = "|cffffcc00World Chronicle|r\n|cffaaaaaaArchive of major turning points and world events. Tip: type -questtext off for 1-line chat banners.|r\n\n";
      if (ChronicleEntries.Count == 0)
      {
        _chronicle.SetDescription(header + "No major world events recorded yet.");
        return;
      }

      var body = header;
      for (var i = 0; i < ChronicleEntries.Count; i++)
      {
        var chunk = ChronicleEntries[i] + "\n\n";
        if (body.Length + chunk.Length > MaxChronicleChars)
        {
          while (ChronicleEntries.Count > i)
          {
            ChronicleEntries.RemoveAt(ChronicleEntries.Count - 1);
          }

          break;
        }

        body += chunk;
      }

      _chronicle.SetDescription(body);
    }

    // Extracts a clean 1-line headline (first sentence, preserving closing |r) for -questtext off mode
    private static string ExtractHeadline(string text)
    {
      var len = text.Length;
      if (len <= 110)
      {
        return text;
      }

      // Look for first sentence boundary after color prefix (usually ends with "|r" or "." / "!")
      var cut = -1;
      for (var i = 12; i < len && i < 120; i++)
      {
        var ch = text[i];
        if (ch == '!' || ch == '.')
        {
          // Include trailing "|r" if immediately after punctuation
          if (i + 2 < len && text[i + 1] == '|' && text[i + 2] == 'r')
          {
            cut = i + 3;
          }
          else
          {
            cut = i + 1;
          }

          break;
        }
      }

      if (cut > 0)
      {
        return text.Substring(0, cut);
      }

      return text.Substring(0, 108) + "...|r";
    }
  }
}
