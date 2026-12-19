using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N27, 2026-12-12 decision): Unlocked ONLY after the Legion has used its Draenei fallback while Satyrnaar
  /// remains unclaimed. Black Empire hero at Satyrnaar + any Kalimdor CP claims Satyrnaar, satyrs, and Xavius.
  /// </summary>
  internal sealed class QuestXaviusNewMaster : QuestData
  {
    internal QuestXaviusNewMaster() : base("Xavius's New Master",
      "With the Burning Legion broken, Lord Xavius turns to the Old Gods of the Emerald Nightmare. Bring a Black "
      + "Empire hero to Satyrnaar while holding a Control Point in Kalimdor to bind the satyr covens to N'Zoth.",
      @"ReplaceableTextures\CommandButtons\BTNHeroXaviusSatyr.blp")
    {
      Global = true;
      AddObjective(new ObjectiveBlackEmpireSatyrnaar());
    }

    protected override string RewardDescription =>
      "Gain Satyrnaar in Ashenvale (trains Scavengers, Satyrs, and demi-hero Xavius, and serves as a recall anchor in Kalimdor)";

    protected override void OnComplete(Faction completingFaction)
    {
      SatyrnaarEvent.Claim(completingFaction);
    }

    private sealed class ObjectiveBlackEmpireSatyrnaar : Objective
    {
      internal ObjectiveBlackEmpireSatyrnaar()
      {
        SetDescription("Bring a Black Empire hero to Satyrnaar while holding a Kalimdor Control Point");
        Position = new(SatyrnaarEvent.SatyrX, SatyrnaarEvent.SatyrY);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat poll = null;
        poll = AiApi.Every("xavius new master", 2f, () =>
        {
          if (Progress != QuestProgress.Incomplete)
          {
            poll.Stop();
            return;
          }

          if (SatyrnaarEvent.Claimed)
          {
            Progress = QuestProgress.Failed;
            poll.Stop();
            return;
          }

          var p = faction.Player;
          if (p == null)
          {
            return;
          }

          if (SatyrnaarEvent.HasHeroInSatyrCamp(p) && SatyrnaarEvent.HoldsKalimdorCp(p))
          {
            Progress = QuestProgress.Complete;
            poll.Stop();
          }
        });
      }
    }
  }
}
