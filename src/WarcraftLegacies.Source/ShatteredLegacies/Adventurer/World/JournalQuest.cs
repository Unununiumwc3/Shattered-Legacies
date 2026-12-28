using System.Collections.Generic;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.1: one chapter of Brann's Journal in the F9 log. The quest exists on EVERY client (a handle that only one client
  // has can break the game for all: 0.89.0 did that with J1) and is switched on only for Brann.
  internal sealed class JournalQuest
  {
    private quest _quest;
    private List<questitem> _steps = new();

    internal JournalQuest(string title, string text, string reward, string stepA, string stepB, string stepC)
    {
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
    }

    internal void StepDone(int i)
    {
      if (i < _steps.Count)
      {
        QuestItemSetCompleted(_steps[i], true);
      }
    }

    internal void Finish(string text)
    {
      for (var i = 0; i < _steps.Count; i++)
      {
        QuestItemSetCompleted(_steps[i], true);
      }

      QuestSetDescription(_quest, text);
      QuestSetCompleted(_quest, true);
    }
  }
}
