using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Researches;
using WarcraftLegacies.Shared.FactionObjectLimits;
using WarcraftLegacies.Source.Factions.Skywall.Powers;
using WarcraftLegacies.Source.Factions.Skywall.Quests;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.Shared.Researches;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.Factions.Skywall;

public sealed class SkywallFaction : Faction
{
  /// <inheritdoc />
  public SkywallFaction() : base("Skywall", playercolor.LightGray,
    @"ReplaceableTextures\CommandButtons\BTNFrostRevenant2.blp")
  {
    ControlPointDefenderUnitTypeId = UNIT_NECP_CONTROL_POINT_DEFENDER_SKYWALL_TOWER;
    // [SL] (0.84.0, N74): Skywall is Ahn'Qiraj's conquered fallback, not a Horde start faction.
    TraditionalTeam = null;
    StartingGold = new StartingGold
    {
      Instant = 200,
      Income = 100,
      Turns = 10
    };
    IntroText = () => Loc.Format(
      // [SL] (0.84.0, N74): updated from stale Thunder Bluff text to Vortex Pinnacle / Ahn'Qiraj fallback.
      "You are playing as the {faction}.\n\nYou hold the Lost City of the Tol'vir and the Vortex Pinnacle. Secure Uldum to unlock Al'Akir. You serve whoever holds the Vortex Pinnacle.",
      ("{faction}", $"{PrefixCol}{Loc.Get("Elementals of Skywall")}|r"));

    Nicknames = new List<string>
    {
      "sky",
      "skywall",
      "ele",
      "eles",
      "elemental",
      "elementals"
      // [SL] 0.84.0 (N63): Ragnaros nicknames removed with Firelands split.
    };
    ProcessObjectInfo(SkywallObjectInfo.GetAllObjectLimits());
  }

  /// <inheritdoc />
  public override void OnRegistered()
  {
    RegisterResearches();
    SkywallTraits.Setup();
    SkywallSpells.Setup();
    RegisterQuests();
    // The original Fireland Invasion also rewards Ahn'Qiraj. Park it for this Horde arrival.
    SharedFactionConfigSetup.AddSharedFactionConfig(this);
  }

  private void RegisterQuests()
  {
    var newQuest = AddQuest(new QuestVortexPinnacle(Regions.Tempest_Rain));
    StartingQuest = newQuest;
    AddQuest(new QuestEmissary());
    AddQuest(new QuestThroneWind(Regions.ThroneoftheFourWind));
    // Shimmering Flats is the Tauren opening camp in the western campaign.
    AddQuest(new QuestSubduing());
    AddQuest(new QuestKillDruids(AllLegends.Druids.Nordrassil));
  }

  // [SL] 0.84.0 (N64): Fireland Invasion moved to Events/FirelandInvasionEvent (owned by Ahn'Qiraj).

  private static void RegisterResearches()
  {
    ResearchManager.Register(new PowerResearch(UPGRADE_RELT_WINDFORGING_SKYWALL, 100,
      new Windforging(UNIT_O01I_ANIMATED_ARMOR_SKYWALL, 0.25f, new Point(-10396.5f, -20963.6f), "the Vortex Pinnacle", Regions.ElementalRealm)
      {
        IconName = "ItemForging",
        Name = Loc.Get("Windforging"),
      }));
  }
}
