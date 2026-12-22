using System;
using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Factions.Choices;
using MacroTools.Localization;
using WarcraftLegacies.Shared.FactionObjectLimits;
using WarcraftLegacies.Source.Factions.Druids;
using WarcraftLegacies.Source.Factions.Gilneas.Quests;
using WarcraftLegacies.Source.Factions.Legion;
using WarcraftLegacies.Source.GameLogic;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.Shared.Quests;

namespace WarcraftLegacies.Source.Factions.Gilneas;

public sealed class GilneasFaction : Faction
{
  // [SL] (0.76.0): Gilneas is no longer a pick of the Dalaran slot but Stormwind's fallback (ShatteredLegacies/
  // Timelines/Factions/Gilneas/GilneasFallback.cs). As a fallback it starts in Gilneas itself (the fallback hands the
  // region over), so the pick's start quests (Shadowfang Keep, Southshore, Gilneas City, Dalaran) and the unit
  // replacement in Dalaran's regions are left out, and the Book of Medivh stays Dalaran's.
  private readonly bool _asFallback;

  /// <inheritdoc />
  public GilneasFaction(bool asFallback = false)
    : base("Gilneas", playercolor.Pink, @"ReplaceableTextures\CommandButtons\BTNGreymane.blp")
  {
    _asFallback = asFallback;
    TraditionalTeam = TeamSetup.NorthAlliance;
    StartingGold = new StartingGold
    {
      Instant = 200,
      Income = 100,
      Turns = 10
    };
    ControlPointDefenderUnitTypeId = UNIT_H0AF_CONTROL_POINT_DEFENDER_GILNEAS;
    IntroText = () => Loc.Format(
      "You are playing as the accursed {faction}.\n\nYou start beyond the Greymane Wall at Pyrewood Village;\n\nYou must raise an army and fight back against the feral wolves of Silverpine and the bandit lords of Durnholde that have taken over Southern-Lordaeron.\n\nOnce you have reclaimed Southern-Lordaeron, open Greymane's Gate and march North to assist Lordaeron and Dalaran with the plague, if it's not too late.",
      ("{faction}", $"{PrefixCol}{Loc.Get("Kingdom of Gilneas")}|r"));
    Nicknames = new List<string>
    {
      "gil",
      "giln",
      "worgen",
      "worg",
      "dog",
      "dogs"
    };
    ProcessObjectInfo(GilneasObjectInfo.GetAllObjectLimits());
    if (!asFallback)
    {
      RegisterFactionDependentInitializer<LegionFaction>(RegisterBookOfMedivhQuest);
    }

    RegisterFactionDependentInitializer<DruidsFaction>(RegisterDruidsQuests);
  }

  /// <inheritdoc />
  public override void OnRegistered()
  {
    RegisterObjectLevels();
    if (_asFallback)
    {
      AddQuest(new QuestCrowley());
      AddQuest(new QuestExtractSunwellVial(AllLegends.Quel.Sunwell, Artifacts.SunwellVial));
    }
    else
    {
      ReplaceWithFactionUnits(this);
      RegisterQuests();
    }

    GilneasSpells.Setup();
    SharedFactionConfigSetup.AddSharedFactionConfig(this);
  }

  private void RegisterQuests()
  {
    StartingQuest = AddQuest(new QuestShadowfangKeep(Regions.ShadowfangUnlock));
    AddQuest(new QuestSouthshoregil(Regions.SouthshoreUnlock));
    AddQuest(new QuestGilneasCity(Regions.Gilneas));
    AddQuest(new QuestDalarangilneas(Regions.Dalaran));
    AddQuest(new QuestCrowley());
    AddQuest(new QuestExtractSunwellVial(AllLegends.Quel.Sunwell, Artifacts.SunwellVial));
  }
  private void RegisterObjectLevels()
  {
    ModAbilityAvailability(ABILITY_A0GA_SUMMON_GARRISON_LORDAERON, -1);
    ModAbilityAvailability(ABILITY_A0GD_SUMMON_GARRISON_STORMWIND, -1);
    ModAbilityAvailability(UPGRADE_R0A7_ESCAPE_TO_THERAMORE_DALARAN, -1);
  }

  private static void ReplaceWithFactionUnits(Faction pickedFaction)
  {
    if (pickedFaction == null)
    {
      throw new ArgumentNullException(nameof(pickedFaction), "pickedFaction cannot be null.");
    }

    FactionChoiceDialogPresenter.ReplaceRegionUnitsWithFactionEquivalents(Regions.ShadowfangUnlock, pickedFaction);
    FactionChoiceDialogPresenter.ReplaceRegionUnitsWithFactionEquivalents(Regions.SouthshoreUnlock, pickedFaction);
    FactionChoiceDialogPresenter.ReplaceRegionUnitsWithFactionEquivalents(Regions.Gilneas, pickedFaction);
    FactionChoiceDialogPresenter.ReplaceRegionUnitsWithFactionEquivalents(Regions.Dalaran, pickedFaction);
  }

  private void RegisterBookOfMedivhQuest(LegionFaction legion)
  {
    // [SL] 0.88.2: anyone on the Burning Legion's traditional team (Legion, Scourge, Forsaken) bypasses the level-12 gate.
    SharedQuestRepository.RegisterQuestFactory(faction => new QuestBookOfMedivh(AllLegends.Gilneas.GilneasCastle,
      new NamedRectangle("Gilneas", Regions.BookOfMedivhGilneas), Artifacts.BookOfMedivh,
      faction == legion || faction.TraditionalTeam == WarcraftLegacies.Source.Setup.TeamSetup.Legion, faction == this));
  }

  private void RegisterDruidsQuests(DruidsFaction druids)
  {
    AddQuest(new QuestGoldrinn(AllLegends.Gilneas.Tess, AllLegends.Gilneas.Goldrinn, druids));
  }
}
