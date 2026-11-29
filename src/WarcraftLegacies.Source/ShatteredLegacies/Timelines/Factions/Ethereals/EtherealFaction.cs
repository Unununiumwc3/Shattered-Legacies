using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Localization;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals
{
  /// <summary>
  /// §4.3 The Ethereals — Fel Horde's confirmed fallback at Aeris Landing near Oshu'gun.
  /// Remains named "Ethereals" (Consortium vs Protectorate path quests deferred in TODO.md).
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
        "You are playing as {faction}.\n\nRogue Ethereum traders have established Aeris Landing beside Oshu'gun. "
        + "Your crystal caravans trade with Halaa and Shattrath, enriching both you and whoever controls those cities. "
        + "You serve whoever holds Oshu'gun.",
        ("{faction}", $"{PrefixCol}{Loc.Get("the Ethereals")}|r"));
    }

    public override void OnRegistered()
    {
      SharedFactionConfigSetup.AddSharedFactionConfig(this);
    }
  }
}
