using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.QuestBased;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.84.0 (N59): the Trolls are the third Horde start faction on P9 (Darkspear Tribe -> Zandalari Empire -> Troll Empire).
  // Starts at Spitescale Cove (TrollStart, 0.85.3), frees the Echo Isles from Zalazane, sends an envoy to Zandalar (unlocking
  // Rastakhan, dinosaurs & golden buildings), recruits Rokhan, and unites the troll cities for The Empire Reborn.
  public sealed class ZandalariFaction : Faction
  {
    internal const string FactionName = "Darkspear Tribe";
    internal const string ZandalariName = "Zandalari Empire";
    internal const string EmpireName = "Troll Empire";

    public ZandalariFaction()
      : base(FactionName, playercolor.Aqua, @"ReplaceableTextures\CommandButtons\BTNHeadHunterBerserker.blp")
    {
      TraditionalTeam = TeamSetup.Horde;
      StartingGold = new StartingGold
      {
        Instant = 200,
        Income = 100,
        Turns = 10
      };
      ControlPointDefenderUnitTypeId = UNIT_N0B6_CONTROL_POINT_DEFENDER_FROSTWOLF;
      Nicknames = new List<string> { "trolls", "troll", "darkspear", "zandalari", "zandalar", "voljin", "zul", "rastakhan" };
      IntroText = () => Loc.Format(
        "You are playing as {faction}.\n\nVol'jin has answered the Zandalari call while keeping faith with the Horde. "
        + "Begin in exile at Spitescale Cove, free the Echo Isles and Sen'jin Village from Zalazane, then sail for Zandalar to awaken Rastakhan "
        + "and unite Zul'Aman, Zul'Drak, Zul'Farrak and Zul'Gurub.",
        ("{faction}", $"{PrefixCol}{Loc.Get("the Darkspear Tribe")}|r"));
      ProcessObjectInfo(ZandalariObjectInfo.GetAllObjectLimits());
    }

    public override void OnRegistered()
    {
      SharedFactionConfigSetup.AddSharedFactionConfig(this);
      SetObjectLimit(Objects084.Hakkar, 0); // Hakkar unlocked only on Zul's path (D20 / N68)

      var echo = AddQuest(new QuestEchoIsles());
      StartingQuest = echo;
      AddQuest(new QuestRokhan(echo));
      AddQuest(new QuestZandalariEnvoy());

      AddQuest(new QuestTrollCity("The Amani", "The Amani of Zul'Aman have fought the elves alone for "
        + "thousands of years. Show them the empire's might and they will kneel.", "BTNForestTrollShadowPriest",
        UNIT_N01V_ZUL_AMAN, 300));
      AddQuest(new QuestTrollCity("The Drakkari", "Gundrak's ice trolls bargain with their own gods. "
        + "Take Zul'Drak and the Drakkari answer the call again.", "BTNIceTrollShadowPriest", UNIT_N00H_ZUL_DRAK, 300));
      // 0.85.3 (maintainer): the Sandfury's buildings round the pyramid join the trolls too
      AddQuest(new QuestTrollCity("The Sandfury", "Zul'Farrak's sand trolls guard their pyramid "
        + "jealously. Seize the city and the Sandfury join the empire.", "BTNDarkTrollShadowPriest", UNIT_N092_ZUL_FARRAK, 300,
        Regions.Zulfarrak));
      AddQuest(new QuestTrollCity("The Soulflayer's Prison", "Hakkar's priests stir again in Zul'Gurub. "
        + "Once the Zandalari broke the Blood God's grip on the Gurubashi -- take the city before he is reborn.",
        "BTNTrollBurrow", UNIT_N00W_ZUL_GURUB, 300));
      AddQuest(new QuestEmpireReborn());
    }
  }

  // Start quest (NO ObjectiveExpire per N42; exempted from Turn-1 bot auto-complete in AiQuestAutoComplete).
  internal sealed class QuestEchoIsles : QuestData
  {
    internal QuestEchoIsles()
      : base("Free the Echo Isles",
        "The treacherous witch doctor Zalazane has seized the Echo Isles and driven the Darkspear into exile at Spitescale Cove. "
        + "Cross the fords, break his hold on the Isles and reclaim the Darkspear homeland -- Sen'jin Village and every hut, "
        + "shrine and tower of the Isles.",
        @"ReplaceableTextures\CommandButtons\BTNShadowHunter.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N02V_ECHO_ISLES));
    }

    public override string RewardFlavour =>
      "Zalazane falls and the Echo Isles belong to the Darkspear once more. Their huts and shrines are rebuilt in golden Zandalari stone.";

    protected override string RewardDescription =>
      "Sen'jin Village and the Echo Isles' buildings and towers become yours (as Zandalari buildings) and Rokhan's quest unlocks";

    protected override void OnComplete(Faction whichFaction)
    {
      if (whichFaction.Player != null)
      {
        TrollStart.OnEchoIslesRetaken(whichFaction.Player);
      }
    }
  }

  internal sealed class QuestRokhan : QuestData
  {
    internal QuestRokhan(QuestData echoQuest)
      : base("Scout of the Darkspear",
        "Rokhan, finest shadow hunter of the tribe, returns from the wilds once the Echo Isles are secure.",
        @"ReplaceableTextures\CommandButtons\BTNShadowHunter.blp")
    {
      AddObjective(new ObjectiveQuestComplete(echoQuest));
    }

    public override string RewardFlavour =>
      "Rokhan steps out of the jungle mist, glaive in hand, ready to fight beside Vol'jin.";

    protected override string RewardDescription =>
      "Rokhan joins you at the Echo Isles and can be revived at the Altar of the Loa";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p != null)
      {
        AllLegends.Tauren.Rokhan.ForceCreate(p, new Point(TrollStart.EchoX, TrollStart.EchoY), 270f);
      }
    }
  }

  internal sealed class QuestZandalariEnvoy : QuestData
  {
    internal QuestZandalariEnvoy()
      : base("The Zandalari Envoy",
        "Envoys from King Rastakhan have called the Darkspear to Zuldazar. Sail across the South Seas and claim Zuldazar to unlock the golden empire, its dinosaurs and Rastakhan himself.",
        @"ReplaceableTextures\CommandButtons\BTNHeadHunterBerserker.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N050_ZULDAZAR));
      ResearchId = Objects084.QuestZandalariEnvoy;
    }

    public override string RewardFlavour =>
      "King Rastakhan welcomes Vol'jin beneath the golden ziggurats of Zuldazar. The dinosaurs and war-hosts of Zandalar answer the Horde's call.";

    protected override string RewardDescription =>
      "Claim Zuldazar's golden buildings, unlock King Rastakhan and Raptor Riders, and become the Zandalari Empire";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p != null)
      {
        SetPlayerTechResearched(p, Objects084.QuestZandalariEnvoy, 1);
        ZandalariFallback.UnlockZandalarBase(p);
        whichFaction.Name = ZandalariFaction.ZandalariName;
        SwapFaction.NameSlot(p, whichFaction);
      }
    }
  }

  internal sealed class QuestTrollCity : QuestData
  {
    // 0.85.3: the troll buildings a city's reward hands over (Neutral Passive, kept invulnerable until then) -- not the
    // C'Thun pillars and monuments that stand near Zul'Farrak
    private static readonly int[] TrollBuildings =
    {
      FourCC("h004"), FourCC("o040"), FourCC("o041"), FourCC("o043"), FourCC("o044"), FourCC("o048"), FourCC("o04X")
    };

    private readonly int _gold;
    private readonly List<unit> _buildings = new();

    internal QuestTrollCity(string title, string text, string icon, int cpType, int gold, Rectangle? buildings = null)
      : base(title, text, @"ReplaceableTextures\CommandButtons\" + icon + ".blp")
    {
      _gold = gold;
      AddObjective(new ObjectiveControlPoint(cpType));
      if (buildings != null)
      {
        _buildings = buildings.PrepareUnitsForRescue(RescuePreparationMode.Invulnerable, IsTrollBuilding);
      }
    }

    private static bool IsTrollBuilding(unit u)
    {
      var t = GetUnitTypeId(u);
      for (var i = 0; i < TrollBuildings.Length; i++)
      {
        if (TrollBuildings[i] == t)
        {
          return true;
        }
      }

      return false;
    }

    protected override string RewardDescription => _buildings.Count > 0
      ? "The tribe joins the empire: " + I2S(_gold) + " gold and its buildings"
      : "The tribe joins the empire: " + I2S(_gold) + " gold";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p != null)
      {
        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + _gold);
        if (_buildings.Count > 0)
        {
          StartArea.Take(p, _buildings, whichFaction, ZandalariObjects.MainEquivalents);
        }
      }
    }
  }

  internal sealed class QuestEmpireReborn : QuestData
  {
    // 0.85.3 (maintainer): the four troll cities held AT THE SAME TIME (before: each city's quest done once)
    internal QuestEmpireReborn() : base("The Empire Reborn",
      "Amani, Drakkari, Sandfury and Gurubashi bow to Zuldazar once more. The Troll Empire stands united.",
      @"ReplaceableTextures\CommandButtons\BTNHeadHunterBerserker.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N01V_ZUL_AMAN));
      AddObjective(new ObjectiveControlPoint(UNIT_N00H_ZUL_DRAK));
      AddObjective(new ObjectiveControlPoint(UNIT_N092_ZUL_FARRAK));
      AddObjective(new ObjectiveControlPoint(UNIT_N00W_ZUL_GURUB));

      ResearchId = ZandalariObjects.QuestCityOfGold;
    }

    protected override string RewardDescription =>
      "Direhorns can be trained at the Dinosaur Pen and your faction becomes the Troll Empire";

    protected override void OnComplete(Faction whichFaction)
    {
      whichFaction.Name = ZandalariFaction.EmpireName;
      if (whichFaction.Player != null)
      {
        SwapFaction.NameSlot(whichFaction.Player, whichFaction);
      }
    }
  }
}
