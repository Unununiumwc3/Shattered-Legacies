using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Localization;
using WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals.Quests;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals
{
  /// <summary>
  /// 0.83.0 (N13): The Ethereals — Fel Horde's fallback at Aeris Landing near Oshu'gun.
  /// Indestructible Aeris Nexus (HQ + Altar + Barracks), 5-unit Netherstorm roster, crystal caravans, and 3 quests.
  /// </summary>
  public sealed class EtherealFaction : Faction
  {
    internal const string FactionName = "Ethereals";

    public EtherealFaction()
      : base(FactionName, playercolor.Violet, @"ReplaceableTextures\CommandButtons\BTNEtherealFormOn.blp")
    {
      ControlPointDefenderUnitTypeId = UNIT_N0BB_CONTROL_POINT_DEFENDER_ILLIDARI_TOWER;
      Nicknames = new List<string> { "ethereals", "ethereal", "consortium", "protectorate", "oshugun" };
      IntroText = () => Loc.Format(
        "You are playing as {faction}.\n\nRogue Consortium traders have raised the Aeris Nexus beside Oshu'gun. "
        + "Train Ethereum Shocktroopers, Nexus Stalkers, Soul-Traders, and Arcane Annihilators from the Nexus while "
        + "your crystal caravans trade with Halaa and Shattrath. Breach the Stasis Chambers in Netherstorm, slay "
        + "Dimensius the All-Devouring, and serve whoever holds Oshu'gun.",
        ("{faction}", $"{PrefixCol}{Loc.Get("the Ethereals")}|r"));
      ProcessObjectInfo(EtherealObjectInfo.GetAllObjectLimits());
    }

    public override void OnRegistered()
    {
      StartingQuest = AddQuest(new QuestConsortiumLedger());
      AddQuest(new QuestStasisChambers());
      AddQuest(new QuestDimensius());
      SharedFactionConfigSetup.AddSharedFactionConfig(this);
    }
  }
}
