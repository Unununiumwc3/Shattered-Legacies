using System.Collections.Generic;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.1: one chapter of Brann's Journal in the F9 log. The quest exists on EVERY client (a handle that only one client
  // has can break the game for all: 0.89.0 did that with J1) and is switched on only for Brann.
  // 0.89.2: Open = the chapters he can work on, for the tracker.
  internal sealed class JournalQuest
  {
    internal static List<JournalQuest> Open = new();

    internal string Title;
    private quest _quest;
    private List<questitem> _steps = new();
    private List<string> _texts = new();
    private List<bool> _done = new();

    internal JournalQuest(string title, string text, string reward, string stepA, string stepB, string stepC)
    {
      Title = title;
      Open.Add(this);
      _quest = CreateQuest();
      QuestSetTitle(_quest, title);
      QuestSetIconPath(_quest, @"ReplaceableTextures\CommandButtons\BTNSpy.blp");
      QuestSetRequired(_quest, true);
      QuestSetDescription(_quest, text + "\n\n|cffffcc00Reward:|r " + reward);
      AddStep(stepA);
      AddStep(stepB);
      AddStep(stepC);
      QuestSetEnabled(_quest, GetLocalPlayer() == AdventurerState.Owner);
    }

    private void AddStep(string text)
    {
      if (string.IsNullOrEmpty(text))
      {
        return;
      }

      var item = QuestCreateItem(_quest);
      QuestItemSetDescription(item, text);
      _steps.Add(item);
      _texts.Add(text);
      _done.Add(false);
    }

    internal string NextStep()
    {
      for (var i = 0; i < _texts.Count; i++)
      {
        if (!_done[i])
        {
          return _texts[i];
        }
      }

      return "";
    }

    internal void StepDone(int i)
    {
      if (i < _steps.Count)
      {
        _done[i] = true;
        QuestItemSetCompleted(_steps[i], true);
      }
    }

    internal void Finish(string text)
    {
      Open.Remove(this);
      for (var i = 0; i < _steps.Count; i++)
      {
        QuestItemSetCompleted(_steps[i], true);
      }

      QuestSetDescription(_quest, text);
      QuestSetCompleted(_quest, true);
    }
  }
}
