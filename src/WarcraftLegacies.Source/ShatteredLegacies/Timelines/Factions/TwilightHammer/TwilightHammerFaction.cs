using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using MacroTools.Shared;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.LegendBased;
using WarcraftLegacies.Source.Shared;
using MacroTools.DummyCasters;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WCSharp.Events;
using WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;

public sealed class TwilightHammerFaction : Faction
{
  internal const string FactionName = "Twillight";

  public TwilightHammerFaction()
    : base(FactionName, playercolor.Red, @"ReplaceableTextures\CommandButtons\BTNChogall.blp")
  {
    TraditionalTeam = TeamSetup.OldGods;
    ControlPointDefenderUnitTypeId = UNIT_N0DV_CONTROL_POINT_DEFENDER_NZOTH_TOWER;
    Nicknames = new List<string> { "twilight", "twilightshammer", "chogall", "cult" };
    // 0.89.0: a start faction (P20, TwilightStart)
    StartingGold = new StartingGold
    {
      Instant = 200,
      Income = 135,
      Turns = 10
    };
    IntroText = () => Loc.Format(
      "You are playing as {faction}.\n\nCho'gall's cult begins in Deepholm, in the Stonecore. Every army leaving the "
      + "camp passes the ritual circle before Deathwing's forge and feeds him its strongest unit; he wakes after 30 "
      + "minutes, as strong as the sacrifice made him. Fight your way along the winding lanes to Lorthuna's Gate and "
      + "perform the Ritual of the Rift to open the way to the Twilight Highlands. Retake the Southern Highlands to reclaim the Twilight Citadel, capture the Grim Batol "
      + "control point to claim its fortress and workshops, win the Dragonmaw of the port for the old pact, gather the "
      + "ascendants -- and wake Deathwing.",
      ("{faction}", $"{PrefixCol}{Loc.Get("the Twilight's Hammer")}|r"));
    ProcessObjectInfo(TwilightHammerObjectInfo.GetAllObjectLimits());
    // 0.82.0 (N10): Whispering Obelisk (at most 3) for The Hour of Madness
    ProcessObjectInfo(new List<ObjectInfo>
    {
      new(Events.Objects0820.WhisperingObelisk, HourOfMadness.ObeliskCount, UnitCategory.Tower),
    });
  }

  public override void OnRegistered()
  {
    HourOfMadness.Setup();
    SharedFactionConfigSetup.AddSharedFactionConfig(this);
    // Nether Dragons unlock as a quest reward when Deathwing arrives (QuestHourOfTwilight).
    SetObjectLimit(TwilightHammerObjects.NetherDragon, 0);
    PlayerUnitEvents.Register(UnitTypeEvent.Damaging, ThunderFists, TwilightHammerObjects.Chogall);
    AddCampaignQuests(); // 0.89.0: a start faction -- its quests from the start
    AddQuest(new QuestOldPact());
  }

  // Evaluate territorial objectives only after the old army, control points and alliances have been settled.
  internal void AddCampaignQuests()
  {
    StartingQuest = AddQuest(new QuestTwilightUnlock("Voices in the Quarry",
      "The miners of Grim Batol hear whispers beneath their picks. Study Spiritual Infusion at the War Mill so Azil can interpret them.",
      "BTNChogall", TwilightHammerObjects.Whispers, "High Priestess Azil joins the Altar of Visions",
      new ObjectiveResearch(TwilightHammerObjects.SpiritualInfusion, TwilightHammerObjects.WarMill)));

    AddQuest(new QuestRitualOfTheRift()); // 0.81.3: the way out of Deepholm
    AddQuest(new QuestReturnToHighlands()); // 0.81.2: the citadel waits in the Highlands
    var fortress = AddQuest(new QuestCursedFortress());
    var blade = AddQuest(new QuestWindseeker());
    var fire = AddQuest(new QuestTwilightUnlock("Gift of the Firelord",
      "Extinguish Ironforge's Great Forge and claim Blackrock Depths to earn Ignacious's allegiance.",
      "BTNHeroAvatarOfFlame", TwilightHammerObjects.FlameRite, "Ignacious joins the Altar of Visions",
      new ObjectiveControlLevel(UNIT_N024_BLACKROCK_DEPTHS, 1), new ForgeDestroyed()));
    var rime = AddQuest(new QuestTwilightUnlock("Rite of Rime",
      "Train the heralds at the Grim Totem to bind the waters beneath the Highlands. Feludius will rise from the depths.",
      "BTNFrostRevenant2", TwilightHammerObjects.FrostRite, "Feludius joins the Altar of Visions",
      new ObjectiveResearch(TwilightHammerObjects.HeraldTraining, TwilightHammerObjects.GrimTotem)));
    AddQuest(new QuestHourOfTwilight(fortress, blade, fire, rime));
  }

  private sealed class ForgeDestroyed : Objective
  {
    internal ForgeDestroyed()
    {
      SetDescription("The Great Forge is destroyed");
    }

    public override void OnAdd(Faction faction)
    {
      var forge = AllLegends.Ironforge.GreatForge.Unit;
      if (forge != null && forge.Alive)
      {
        var death = trigger.Create();
        death.RegisterUnitEvent(forge, unitevent.Death);
        death.AddAction(() => Progress = QuestProgress.Complete);
      }
      else
      {
        // The fallback may arrive long after Ironforge falls. Award after quest registration.
        timer.Create().Start(0, false, () =>
        {
          Progress = QuestProgress.Complete;
          DestroyTimer(GetExpiredTimer());
        });
      }
    }
  }

  private static void ThunderFists()
  {
    var caster = @event.DamageSource;
    var level = caster.GetAbilityLevel(TwilightHammerObjects.ThunderFists);
    if (@event.IsAttack && level > 0 && GetRandomReal(0f, 1f) < 0.15f)
    {
      DummyCasterManager.GetGlobalDummyCaster().CastUnit(caster, TwilightHammerObjects.ThunderFistsLightning,
        ORDER_FORKED_LIGHTNING, level, @event.Unit, DummyCastOriginType.Caster);
    }
  }
}
