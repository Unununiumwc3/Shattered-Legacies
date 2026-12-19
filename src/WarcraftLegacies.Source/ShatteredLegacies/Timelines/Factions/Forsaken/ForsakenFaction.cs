using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Shared;
using WarcraftLegacies.Shared.ShatteredLegacies;
using WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken.Quests;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken
{
  // 0.54: the first faction of the fork's own (template: WL's ScarletCrusadeFaction). Arrives by Quel'thalas'
  // betrayal (ForsakenBetrayal). Object limits: WarcraftLegacies.Shared/ShatteredLegacies/FactionObjectLimits/.
  // 0.55: the 24p Forsaken tech tree (import_24p.py) and two quests -- "Free Will" (Sylvanas level 6: the Dark Ranger,
  // off the Scourge's team) and "The Throne of Lordaeron" (Lordaeron City: the Undercity, Queen of the Forsaken).
  public sealed class ForsakenFaction : Faction
  {
    public ForsakenFaction()
      : base(ForsakenConfig.Name, playercolor.Lavender, @"ReplaceableTextures\CommandButtons\BTNBanshee.blp")
    {
      TraditionalTeam = TeamSetup.Legion; // the Lich King's team until they break free (D4)
      ControlPointDefenderUnitTypeId = UNIT_U028_CONTROL_POINT_DEFENDER_SCOURGE;
      Nicknames = new List<string> { "forsaken", "fs" };
      ProcessObjectInfo(ForsakenObjectInfo.GetAllObjectLimits());
      // 0.81.4 (N5): the Undertakers -- none until "Plague Research" first pays (ForsakenUndertaker.Unlock)
      // 0.82.0 (N14): Vengeance Landing unique starting HQ (limit 0: preplaced, not buildable)
      ProcessObjectInfo(new List<ObjectInfo>
      {
        new(Events.Objects0814.ForsakenUndertaker, 0, UnitCategory.Builder),
        // 0.85.6 (I33, BALANCE): Vengeance Landing cannot upgrade to Grim Estate (hZf1); tag as Specialist so bots build Dark Mansion (hZf0).
        new(Events.Objects0820.VengeanceLanding, 0, UnitCategory.Specialist),
        // 0.84.0 (N69): Varimathras starts trainable at the Altar of the Queen (defects to Legion if D21 is refused)
        new(SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN, 1, new List<UnitCategory> { UnitCategory.Fighter, UnitCategory.Support }),
      });
    }

    public override void OnRegistered()
    {
      var rise = new QuestForsakenRise();
      AddQuest(rise);
      StartingQuest = rise;
      var freeWill = new QuestForsakenFreeWill();
      AddQuest(freeWill);
      AddQuest(new QuestForsakenThrone(freeWill));
      AddQuest(new QuestPlagueResearch());
      SharedFactionConfigSetup.AddSharedFactionConfig(this);
    }
  }
}
