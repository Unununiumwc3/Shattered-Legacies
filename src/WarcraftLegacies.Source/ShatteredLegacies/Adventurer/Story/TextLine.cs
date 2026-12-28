using MacroTools.Dialogues;
using MacroTools.Extensions;
using MacroTools.Localization;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story
{
  // 0.89.0: caption-only IHasPlayableDialogue without a sound file (BRANN_PLAN.md 17.1).
  // Integrates with QueueDialogue so two speakers never overlap and respects -captions off.
  internal sealed class TextLine : IHasPlayableDialogue
  {
    private readonly string _speaker;
    private readonly string _caption;

    public float Length { get; }

    internal TextLine(string speaker, string caption)
    {
      _speaker = speaker ?? "";
      _caption = caption ?? "";
      Length = 2f + 0.055f * _caption.Length;
    }

    public void Play(player whichPlayer)
    {
      if (whichPlayer == null)
      {
        return;
      }

      if (whichPlayer.GetPlayerSettings().ShowCaptions)
      {
        whichPlayer.DisplayTextTo("|cffffcc00" + Loc.Get(_speaker) + ":|r " + Loc.Get(_caption));
      }
    }
  }
}
