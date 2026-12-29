using MacroTools.Factions;
using MacroTools.Quests;
using WCSharp.Shared.Data;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0 / 0.89.2: Light-blue minimap objective for Brann contracts (delegated to MapIcons when BrannMapIcons is on).
  internal sealed class ContractStepObjective : Objective
  {
    internal ContractStepObjective(string desc, float x, float y, bool showPos)
    {
      Description = desc;
      IconRed = 80;
      IconGreen = 200;
      IconBlue = 255;
      if (showPos && !Features.BrannMapIcons)
      {
        Position = new Point(x, y);
        DisplaysPosition = true;
      }
    }

    // the first step after the meeting: from now on the places of the work have their own symbols (MarkSet)
    internal void SetText(string desc)
    {
      Description = desc;
      if (DisplaysPosition)
      {
        HideMarker();
      }
    }

    internal void MarkDone()
    {
      Progress = QuestProgress.Complete;
    }

    internal void MarkFailed()
    {
      Progress = QuestProgress.Failed;
    }
  }

  // 0.89.0: Dynamic contract quest in F9 with running number "No. N" (P13).
  // Switched off via SetEnabled(false) when finished so F9 stays readable after 15+ contracts.
  internal sealed class ContractQuest : QuestData
  {
    internal ContractStepObjective StepObj;
    private readonly string _rewardDesc;

    internal ContractQuest(int number, string title, string flavour, string rewardDesc,
      string stepText, float x, float y, bool showPos)
      : base("No. " + I2S(number) + ": " + title, flavour, @"ReplaceableTextures\CommandButtons\BTNSpy.blp")
    {
      _rewardDesc = rewardDesc;
      IsFactionQuest = false;
      StepObj = new ContractStepObjective(stepText, x, y, showPos);
      AddObjective(StepObj);
    }

    protected override string RewardDescription => _rewardDesc;

    internal void UpdateStep(string text)
    {
      StepObj?.SetText(text);
    }

    internal void Finish(bool completed)
    {
      if (StepObj != null)
      {
        if (completed)
        {
          StepObj.MarkDone();
        }
        else
        {
          StepObj.MarkFailed();
        }
      }

      Progress = completed ? QuestProgress.Complete : QuestProgress.Failed;
      this.SetEnabled(false);
    }
  }
}
