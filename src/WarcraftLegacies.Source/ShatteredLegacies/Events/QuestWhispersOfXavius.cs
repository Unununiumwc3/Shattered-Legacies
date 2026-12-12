using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N18): Burning Legion quest to claim Satyrnaar in Ashenvale (either a Legion hero visits Satyrnaar while
  /// holding a Kalimdor CP, OR the Legion summon completes).
  /// </summary>
  internal sealed class QuestWhispersOfXavius : QuestData
  {
    internal QuestWhispersOfXavius() : base("Whispers of Xavius",
      "Deep in eastern Ashenvale, Lord Xavius and his satyr covens await the return of their demonic masters. "
      + "Bring a Legion hero to Satyrnaar while holding a foothold in Kalimdor -- or complete the Burning Legion's "
      + "summon -- to open a Kalimdor front.",
      @"ReplaceableTextures\CommandButtons\BTNHeroXaviusSatyr.blp")
    {
      Global = true;
      AddObjective(new ObjectiveClaimSatyrnaar());
    }

    protected override string RewardDescription =>
      "Gain Satyrnaar in Ashenvale (trains Legion Heralds, Satyrs, and demi-hero Xavius; serves as a recall anchor in Kalimdor)";

    protected override void OnComplete(Faction completingFaction)
    {
      SatyrnaarEvent.Claim(completingFaction);
    }

    private sealed class ObjectiveClaimSatyrnaar : Objective
    {
      internal ObjectiveClaimSatyrnaar()
      {
        SetDescription("Bring a Legion hero to Satyrnaar while holding a Kalimdor Control Point, or summon the Burning Legion");
        Position = new(SatyrnaarEvent.SatyrX, SatyrnaarEvent.SatyrY);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat poll = null;
        poll = AiApi.Every("whispers of xavius", 2f, () =>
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

          if (AiApi.LegionSummoned() || (SatyrnaarEvent.HasHeroInSatyrCamp(p) && SatyrnaarEvent.HoldsKalimdorCp(p)))
          {
            Progress = QuestProgress.Complete;
            poll.Stop();
          }
        });
      }
    }
  }
}
