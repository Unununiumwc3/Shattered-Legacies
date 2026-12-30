using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias
{
  // 0.88.0 (maintainer): EDWIN VANCLEEF for 1,500 gold pillaged. Stormwind's nobles never paid the stonemasons who
  // rebuilt their city; every coin the Brotherhood pillages is a coin of the old debt.
  // 0.81.4 (C3, I7): counted from Plunder itself (DefiasPlunder: every coin it pays, from buildings AND units). Before,
  // the quest guessed WC3's Pillage from the damage dealt to buildings (half of it), which is why it "worked".
  internal sealed class QuestStonemasonsDue : QuestData
  {
    private const int Gold = 1500;
    private readonly ObjectiveCounter _pillaged;
    private System.Action<DefiasPlunder.PlunderEvent> _onPlunder;

    internal QuestStonemasonsDue() : base("The Stonemasons' Due",
      "The House of Nobles never paid the stonemasons who rebuilt Stormwind. Edwin VanCleef has not forgotten -- "
      + "pillage enough of what the nobles owe and the Defias Kingpin comes to collect the rest himself.",
      @"ReplaceableTextures\CommandButtons\BTNDarkSoldier2.blp")
    {
      _pillaged = new ObjectiveCounter("Gold plundered", Gold);
      AddObjective(_pillaged);
      _onPlunder = ev =>
      {
        if (Progress == QuestProgress.Complete || Progress == QuestProgress.Failed)
        {
          Unsubscribe();
          return;
        }

        if (Player(ev.PlayerId).GetPlayerData().Faction?.Name == DefiasFaction.FactionName)
        {
          _pillaged.Add(ev.Gold);
        }
      };
      DefiasPlunder.Plundered += _onPlunder;
    }

    private void Unsubscribe()
    {
      if (_onPlunder != null)
      {
        DefiasPlunder.Plundered -= _onPlunder;
        _onPlunder = null;
      }
    }

    protected override string RewardDescription => "Edwin VanCleef, the Defias Kingpin, joins you and +25% Brotherhood demi-hero chance";

    public override string RewardFlavour =>
      "The debt is paid in Stormwind's own gold. Edwin VanCleef steps out of the Deadmines' shadows to lead his "
      + "Brotherhood himself.";

    protected override void OnComplete(Faction whichFaction)
    {
      Unsubscribe();
      var p = whichFaction.Player;
      if (p == null)
      {
        return;
      }

      var x = DefiasFallback.StartX;
      var y = DefiasFallback.StartY;
      var edwin = CreateUnit(p, Objects088.VanCleef, x, y, 270f);
      SetHeroLevel(edwin, 6, false);
      DefiasExperiencePower.Active?.Advance(p);
      AiApi.LogPin("Defias: Edwin VanCleef joins P" + I2S(GetPlayerId(p)));
    }
  }
}
