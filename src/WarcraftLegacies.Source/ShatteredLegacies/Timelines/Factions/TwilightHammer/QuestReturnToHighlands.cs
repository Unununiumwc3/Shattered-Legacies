using MacroTools.Factions;
using MacroTools.Quests;
using MacroTools.ControlPoints;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;

// 0.81.2 (maintainer): the cult starts in Deepholm (TwilightStart); the Twilight Citadel waits in the Southern
// Highlands, invulnerable, until the cult retakes the Highlands' control point.
internal sealed class QuestReturnToHighlands : QuestData
{
  internal QuestReturnToHighlands() : base("Return to the Highlands",
    "Out of Deepholm, the cult must take back the Southern Highlands. Capture its control point for your team to reclaim the Twilight Citadel.",
    @"ReplaceableTextures\CommandButtons\BTNChogall.blp")
  {
    AddObjective(new HoldHighlands());
  }

  protected override string RewardDescription =>
    "Reclaim the Twilight Citadel (it trains your Battlemasters) and the gate of the northern pass.";

  protected override void OnComplete(Faction faction)
  {
    if (faction.Player != null)
    {
      TwilightStart.ReturnToHighlands(faction.Player);
    }
  }

  private sealed class HoldHighlands : Objective
  {
    internal HoldHighlands()
    {
      SetDescription("Your team holds the Southern Highlands control point");
      var point = ControlPointManager.Instance.GetFromUnitType(UNIT_N09F_SOUTHERN_HIGHLANDS);
      TargetWidget = point.Unit;
      Position = new(point.Unit.X, point.Unit.Y);
      DisplaysPosition = true;
    }

    public override void OnAdd(Faction faction)
    {
      var point = ControlPointManager.Instance.GetFromUnitType(UNIT_N09F_SOUTHERN_HIGHLANDS);
      void Refresh()
      {
        Progress = IsPlayerOnSameTeamAsAnyEligibleFaction(point.Owner)
          ? QuestProgress.Complete : QuestProgress.Incomplete;
      }

      point.OwnerAllianceChanged += _ => Refresh();
      var firstCheck = CreateTimer();
      TimerStart(firstCheck, 0f, false, () =>
      {
        DestroyTimer(firstCheck);
        Refresh();
      });
    }
  }
}
