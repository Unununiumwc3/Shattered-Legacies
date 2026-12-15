using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs
{
  // 0.84.0 (N61): Sentinels fallback -- the Satyrs of Satyrnaar.
  // Master-neutral quests: reach Shaladrassil on the Broken Isles (unlocks Corrupted Ents) and corrupt living forests
  // with Xavius's Corrupting Presence (100 corrupted trees = 10 lumber).
  public sealed class SatyrFaction : Faction
  {
    public SatyrFaction()
      : base(SatyrConfig.Name, playercolor.Mint, @"ReplaceableTextures\CommandButtons\BTNHeroXaviusSatyr.blp")
    {
      ControlPointDefenderUnitTypeId = UNIT_E01Y_CONTROL_POINT_DEFENDER_DRUIDS;
      Nicknames = new List<string> { "satyrs", "satyr", "satyrnaar", "xavius" };
      IntroText = () => Loc.Format(
        "You are playing as {faction}.\n\nWith the Sentinels broken, Xavius and the satyrs surge out of Satyrnaar. "
        + "You serve whoever holds the control point before Satyrnaar. Turn Xavius's Corrupting Presence on to blight "
        + "living forests for lumber, and reach Shaladrassil on the Broken Isles to awaken Corrupted Ents.",
        ("{faction}", $"{PrefixCol}{Loc.Get("the Satyrs of Satyrnaar")}|r"));
      ProcessObjectInfo(SatyrObjectInfo.GetAllObjectLimits());
    }

    public override void OnRegistered()
    {
      SharedFactionConfigSetup.AddSharedFactionConfig(this);
      var shal = AddQuest(new QuestShaladrassil());
      StartingQuest = shal;
    }
  }

  internal sealed class QuestShaladrassil : QuestData
  {
    internal QuestShaladrassil()
      : base("Blight of Shaladrassil",
        "The Nightmare reaches across the sea to Shaladrassil on the Broken Isles. Bring any satyr unit to the Broken Isles to awaken the Corrupted Ents.",
        @"ReplaceableTextures\CommandButtons\BTNCorruptedEnt.blp")
    {
      AddObjective(new ObjectiveAnyUnitInRect(Regions.BrokenIslesA, "Shaladrassil (Broken Isles)", false));
      ResearchId = Objects084.QuestShaladrassil;
    }

    public override string RewardFlavour =>
      "Shaladrassil's roots twist with Nightmare magic. Corrupted Ents tear themselves free of the soil to fight for Satyrnaar.";

    protected override string RewardDescription =>
      "Unlocks Corrupted Ents at the Corrupted Ancient of War";

    protected override void OnComplete(Faction whichFaction)
    {
      if (whichFaction.Player != null)
      {
        SetPlayerTechResearched(whichFaction.Player, Objects084.QuestShaladrassil, 1);
      }
    }
  }
}
