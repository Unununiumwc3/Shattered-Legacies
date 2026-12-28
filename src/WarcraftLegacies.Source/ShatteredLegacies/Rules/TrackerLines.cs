using System.Collections.Generic;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.89.2: what ONE player reads in his tracker (TrackerPanel). A provider (ScoreboardLines.Add) is asked for each human
  // player and adds only what concerns this player: the tax for the Alliance, the oil for the Cartel, his work for Brann.
  internal sealed class TrackerLines
  {
    internal const int CharsPerRow = 35;

    internal string Title = "Realm Tracker";
    internal readonly List<string> Left = new();
    internal readonly List<string> Right = new();
    internal readonly List<int> Rows = new(); // rows of the scoreboard's height this entry takes

    // "Mules ............ 3 / 6"
    internal void Pair(string label, string value)
    {
      Left.Add(label);
      Right.Add(value);
      Rows.Add(1);
    }

    // a heading like the scoreboard's team rows
    internal void Head(string text)
    {
      Left.Add("|cffffcc00" + text + "|r");
      Right.Add("");
      Rows.Add(1);
    }

    // a sentence over the whole width; plain text (color codes would count as letters)
    internal void Sentence(string text)
    {
      Left.Add(text);
      Right.Add("");
      Rows.Add((StringLength(text) - 1) / CharsPerRow + 1);
    }
  }
}
