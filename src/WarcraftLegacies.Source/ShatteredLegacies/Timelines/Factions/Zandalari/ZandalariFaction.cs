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
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.84.0 / 0.88.0: Trolls start faction on P9.
  // Starts as "Darkspear Tribe" on the Echo Isles + Sen'jin Village (TrollStart), rebuilds the Echo Isles across
  // Bloodtalon Shore / Spitescale Cove / Zalazane's Fall, conquers the four troll tribes (each unlocking a regional
  // barracks, 2 exclusive tribe units, 1 tribe demi-hero, and its Loa Pact(s)), and unites all four tribes for
  // "Council of the Loa" (2 simultaneous Loa Pacts + Direhorns + rename to "Zandalari Empire").
  public sealed class ZandalariFaction : Faction
  {
    internal const string FactionName = "Darkspear Tribe";
    internal const string ZandalariName = "Zandalari Empire";
    internal const string EmpireName = "Zandalari Empire";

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
        "You are playing as {faction}.\n\nVol'jin leads the Darkspear from the Echo Isles and Sen'jin Village. "
        + "Rebuild the Echo Isles by taming Bloodtalon Shore, clearing Spitescale Cove, and slaying Zalazane, then "
        + "unite the Amani, Drakkari, Sandfury, and Gurubashi tribes beneath the Council of the Loa.",
        ("{faction}", $"{PrefixCol}{Loc.Get("the Darkspear Tribe")}|r"));
      ProcessObjectInfo(ZandalariObjectInfo.GetAllObjectLimits());
    }

    public override void OnRegistered()
    {
      SharedFactionConfigSetup.AddSharedFactionConfig(this);
      // 0.88.0: Vol'jin starts at level 1 on Echo Isles; every other Troll hero is unlocked strictly by quest
      SetObjectLimit(UNIT_MD25_DARKSPEAR_CHAMPION_TAUREN_TRIBES, 0); // Rokhan: Zalazane's Fall in Rebuild the Echo Isles
      SetObjectLimit(ZandalariObjects.Rastakhan, 0); // King Rastakhan: The Zandalari Envoy
      SetObjectLimit(ZandalariObjects.Zul, 0); // Zul: Visions of the Dark Prophet
      SetObjectLimit(Objects084.Hakkar, 0); // Hakkar: unlocked only on Zul's path (D20 / N68)
      SetObjectLimit(ZandalariObjects.RaptorRider, 0); // Unlocked by Bloodtalon Shore in Rebuild the Echo Isles
      TrollTribes.LockAll(this);

      var rebuild = AddQuest(new QuestRebuildEchoIsles());
      StartingQuest = rebuild;
      var envoy = AddQuest(new QuestZandalariEnvoy());

      var amani = AddQuest(new QuestTrollCity("The Amani", "The Amani of Zul'Aman have fought the elves alone for "
        + "thousands of years. Claim Zul'Aman to enlist Zul'jin, Amani warriors, and the Bear, Eagle, and Lynx Loa.",
        "BTNForestTrollShadowPriest", UNIT_N01V_ZUL_AMAN, 250, Objects0882.QuestAmani, null, TrollTribes.UnlockAmani));
      var drakkari = AddQuest(new QuestTrollCity("The Drakkari", "Gundrak's ice trolls bargain with cold ancient gods. "
        + "Take Zul'Drak to enlist Drakuru, Ice Troll warriors, and the Drakkari Frost Loa.",
        "BTNIceTrollShadowPriest", UNIT_N00H_ZUL_DRAK, 250, Objects0882.QuestDrakkari, null, TrollTribes.UnlockDrakkari));
      var sandfury = AddQuest(new QuestTrollCity("The Sandfury", "Zul'Farrak's sand trolls guard their pyramid jealously. "
        + "Seize the city to claim its buildings, Ukorz Sandscalp, Sandfury warriors, and the Sandfury Earth Loa.",
        "BTNDarkTrollShadowPriest", UNIT_N092_ZUL_FARRAK, 250, Objects0882.QuestSandfury, Regions.Zulfarrak, TrollTribes.UnlockSandfury));
      var gurubashi = AddQuest(new QuestTrollCity("The Gurubashi", "The Gurubashi hold fast within the jungles of "
        + "Zul'Gurub. Claim the city to enlist Jin'do the Hexxer, Gurubashi warriors, and the Pact of Hakkar.",
        "BTNForestTrollShadowPriest", UNIT_N00W_ZUL_GURUB, 250, Objects0882.QuestGurubashi, null, TrollTribes.UnlockGurubashi));
      AddQuest(new QuestVisionsOfZul(envoy, new[] { amani, drakkari, sandfury, gurubashi }));
      AddQuest(new QuestCouncilOfTheLoa());
    }
  }

  // 0.88.0: Three-part starting quest on the Cataclysm Darkspear islands with immediate per-part rewards.
  internal sealed class QuestRebuildEchoIsles : QuestData
  {
    private bool _raptorsDone;
    private bool _coveDone;
    private bool _zalazaneDone;

    internal QuestRebuildEchoIsles()
      : base("Rebuild the Echo Isles",
        "The Darkspear hold Sen'jin Village and the Echo Isles, but dangers surround the archipelago. "
        + "Tame the raptors on Bloodtalon Shore, drive the naga from Spitescale Cove, and strike down Zalazane south of the Isles.",
        @"ReplaceableTextures\CommandButtons\BTNShadowHunter.blp")
    {
      var bloodtalon = new ObjectiveBloodtalonShore();
      var spitescale = new ObjectiveControlPoint(DungeonObjects.SpitescaleCove);
      var zalazane = new ObjectiveZalazaneDead();

      AddObjective(bloodtalon);
      AddObjective(spitescale);
      AddObjective(zalazane);

      bloodtalon.ProgressChanged += _ =>
      {
        if (_raptorsDone || bloodtalon.Progress != QuestProgress.Complete || bloodtalon.EligibleFactions.Count == 0)
        {
          return;
        }

        _raptorsDone = true;
        var fac = bloodtalon.EligibleFactions[0];
        fac.SetObjectLimit(ZandalariObjects.RaptorRider, 200);
        if (fac.Player != null)
        {
          DisplayTimedTextToPlayer(fac.Player, 0, 0, 15f,
            "|cffffcc00Bloodtalon Shore tamed!|r Raptor Riders can now be trained at the Dinosaur Pen.");
        }
      };

      spitescale.ProgressChanged += _ =>
      {
        if (_coveDone || spitescale.Progress != QuestProgress.Complete || spitescale.EligibleFactions.Count == 0)
        {
          return;
        }

        _coveDone = true;
        var p = spitescale.EligibleFactions[0].Player;
        if (p != null)
        {
          SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 150);
          DisplayTimedTextToPlayer(p, 0, 0, 15f,
            "|cffffcc00Spitescale Cove secured!|r The naga are driven out (+150 gold).");
        }
      };

      zalazane.ProgressChanged += _ =>
      {
        if (_zalazaneDone || zalazane.Progress != QuestProgress.Complete || zalazane.EligibleFactions.Count == 0)
        {
          return;
        }

        _zalazaneDone = true;
        TrollStart.OnZalazaneSlain(zalazane.EligibleFactions[0].Player);
      };
    }

    public override string RewardFlavour =>
      "With Bloodtalon Shore tamed, Spitescale Cove cleared, and Zalazane dead, the Darkspear stand strong across the Echo Isles.";

    protected override string RewardDescription =>
      "Bloodtalon unlocks Raptor Riders, Spitescale grants its CP (+150g), Zalazane awakens Sen'jin's buildings and unlocks Rokhan at the Altar of the Loa (+200g completion bonus)";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p != null)
      {
        if (!_raptorsDone)
        {
          whichFaction.SetObjectLimit(ZandalariObjects.RaptorRider, 200);
        }
        if (!_zalazaneDone)
        {
          TrollStart.OnZalazaneSlain(p);
        }

        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 200);
      }
    }
  }

  internal sealed class ObjectiveBloodtalonShore : Objective
  {
    internal ObjectiveBloodtalonShore()
    {
      SetDescription("Clear the wild raptor pack on Bloodtalon Shore");
      AiApi.Every("troll bloodtalon", 2f, Poll);
    }

    private void Poll()
    {
      if (ProgressLocked || Progress == QuestProgress.Complete || TrollStart.BloodtalonRaptors.Count == 0)
      {
        return;
      }

      for (var i = 0; i < TrollStart.BloodtalonRaptors.Count; i++)
      {
        var u = TrollStart.BloodtalonRaptors[i];
        if (u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          return;
        }
      }

      Progress = QuestProgress.Complete;
    }
  }

  internal sealed class ObjectiveZalazaneDead : Objective
  {
    internal ObjectiveZalazaneDead()
    {
      SetDescription("Slay Zalazane at Zalazane's Fall south of the Echo Isles");
      AiApi.Every("troll zalazane", 2f, Poll);
    }

    private void Poll()
    {
      if (ProgressLocked || Progress == QuestProgress.Complete || TrollStart.ZalazaneUnit == null)
      {
        return;
      }

      var u = TrollStart.ZalazaneUnit;
      if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        Progress = QuestProgress.Complete;
      }
    }
  }

  internal sealed class QuestZandalariEnvoy : QuestData
  {
    internal QuestZandalariEnvoy()
      : base("The Zandalari Envoy",
        "Envoys from King Rastakhan call the Darkspear to Zuldazar. Sail across the South Seas and claim Zuldazar to win Rastakhan's allegiance, claim Zandalar's buildings, and unlock the Pact of Bwonsamdi.",
        @"ReplaceableTextures\CommandButtons\BTNHeadHunterBerserker.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N050_ZULDAZAR));
      ResearchId = Objects084.QuestZandalariEnvoy;
    }

    public override string RewardFlavour =>
      "King Rastakhan welcomes Vol'jin beneath the golden ziggurats of Zuldazar, granting Bwonsamdi's favour to the Darkspear.";

    protected override string RewardDescription =>
      "Claim Zuldazar's buildings, unlock King Rastakhan at the Altar of the Loa, and unlock the Pact of Bwonsamdi at the Hourglass of Fate";

    protected override void OnComplete(Faction whichFaction)
    {
      whichFaction.SetObjectLimit(ZandalariObjects.Rastakhan, 1);
      var p = whichFaction.Player;
      if (p != null)
      {
        SetPlayerTechResearched(p, Objects084.QuestZandalariEnvoy, 1);
        ZandalariFallback.UnlockZandalarBase(p);
        TrollLoaPacts.UnlockZandalari(p);
        DisplayTimedTextToPlayer(p, 0, 0, 15f,
          "|cffffcc00King Rastakhan answers the call!|r He can now be trained at the Altar of the Loa.");
      }
    }
  }

  // 0.88.0: Lore-fitting quest unlocking Zul (The Dark Prophet) at the Altar of the Loa.
  internal sealed class QuestVisionsOfZul : QuestData
  {
    internal QuestVisionsOfZul(QuestData envoy, QuestData[] cities)
      : base("Visions of the Dark Prophet",
        "The prophet Zul foresaw the Cataclysm and sent emissaries across Azeroth to unite the fallen troll empires. Answer Zandalar's call and bring at least two ancient troll cities under your banner to win Zul to your side.",
        @"ReplaceableTextures\CommandButtons\BTNWitchDoctor.blp")
    {
      AddObjective(new ObjectiveQuestComplete(envoy));
      AddObjective(new ObjectiveCitiesConquered(cities, 2));
      ResearchId = Objects0880.QuestVisionsOfZul;
    }

    public override string RewardFlavour =>
      "Hearing of the great troll cities rallying once more, Zul steps out from the shadows of Zuldazar to guide the empire's destiny.";

    protected override string RewardDescription =>
      "Zul, The Dark Prophet, can now be trained at the Altar of the Loa";

    protected override void OnComplete(Faction whichFaction)
    {
      whichFaction.SetObjectLimit(ZandalariObjects.Zul, 1);
      var p = whichFaction.Player;
      if (p != null)
      {
        SetPlayerTechResearched(p, Objects0880.QuestVisionsOfZul, 1);
        DisplayTimedTextToPlayer(p, 0, 0, 15f,
          "|cffffcc00Zul, The Dark Prophet, joins your cause!|r He can now be trained at the Altar of the Loa.");
      }
    }
  }

  internal sealed class ObjectiveCitiesConquered : Objective
  {
    private readonly QuestData[] _cities;
    private readonly int _required;

    internal ObjectiveCitiesConquered(QuestData[] cities, int required)
    {
      _cities = cities;
      _required = required;
      Description = "Conquer at least " + I2S(_required) + " ancient troll cities (0/" + I2S(_required) + ")";
    }

    public override void OnAdd(Faction faction)
    {
      faction.QuestProgressChanged += OnQuestProgressChanged;
      Refresh();
    }

    private void OnQuestProgressChanged(FactionQuestProgressChangedEventArgs args)
    {
      for (var i = 0; i < _cities.Length; i++)
      {
        if (args.Quest == _cities[i])
        {
          Refresh();
          return;
        }
      }
    }

    private void Refresh()
    {
      if (ProgressLocked || Progress == QuestProgress.Complete)
      {
        return;
      }

      var done = 0;
      for (var i = 0; i < _cities.Length; i++)
      {
        if (_cities[i].Progress == QuestProgress.Complete)
        {
          done++;
        }
      }

      var shown = done > _required ? _required : done;
      Description = "Conquer at least " + I2S(_required) + " ancient troll cities (" + I2S(shown) + "/" + I2S(_required) + ")";
      if (done >= _required)
      {
        Progress = QuestProgress.Complete;
      }
    }
  }

  internal sealed class QuestTrollCity : QuestData
  {
    private static readonly int[] TrollBuildings =
    {
      FourCC("h004"), FourCC("o040"), FourCC("o041"), FourCC("o043"), FourCC("o044"), FourCC("o048"), FourCC("o04X")
    };

    private static readonly int[] CityEquivalents =
    {
      1865429842, ZandalariObjects.GreatHall,
      1865429849, ZandalariObjects.Stronghold,
      1865429850, ZandalariObjects.Fortress,
      1865430064, ZandalariObjects.AltarOfLoa,
      1865430065, ZandalariObjects.TrainingGround,
      1865430066, ZandalariObjects.WarMill,
      1865430067, ZandalariObjects.SpiritSpire,
      1865430068, ZandalariObjects.DinosaurPen,
      1865430069, ZandalariObjects.Dwelling,
      1865430070, ZandalariObjects.WatchTower,
      1865430072, ZandalariObjects.ImprovedWatchTower,
      1865430071, ZandalariObjects.Bazaar,
      1865430073, ZandalariObjects.GoldenDock,
      FourCC("o04X"), Objects0882.LoaShrine,
    };

    private readonly int _gold;
    private readonly List<unit> _buildings = new();
    private readonly System.Action<Faction> _onUnlock;

    internal QuestTrollCity(string title, string text, string icon, int cpType, int gold, int researchId,
      Rectangle? buildings = null, System.Action<Faction> onUnlock = null)
      : base(title, text, @"ReplaceableTextures\CommandButtons\" + icon + ".blp")
    {
      _gold = gold;
      _onUnlock = onUnlock;
      ResearchId = researchId;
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
      ? "Exclusive tribe units (at the regional monument & Loa Shrine), tribe champion, Loa Pact, " + I2S(_gold) + " gold, and pyramid buildings"
      : "Exclusive tribe units (at the regional monument & Loa Shrine), tribe champion, Loa Pact, and " + I2S(_gold) + " gold";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p != null)
      {
        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + _gold);
        if (_buildings.Count > 0)
        {
          StartArea.Take(p, _buildings, whichFaction, CityEquivalents);
        }
      }

      _onUnlock?.Invoke(whichFaction);
    }
  }

  // 0.88.0 / 0.88.1: "Council of the Loa": 2 active Loa Pacts + +2 chosen elite cap + "Zandalari Empire"
  internal sealed class QuestCouncilOfTheLoa : QuestData
  {
    internal QuestCouncilOfTheLoa() : base("Council of the Loa",
      "Amani, Drakkari, Sandfury, and Gurubashi stand united under one banner at last. Call the Council of the Loa to bind two Loa Pacts at once and proclaim the Zandalari Empire.",
      @"ReplaceableTextures\CommandButtons\BTNHeadHunterBerserker.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N01V_ZUL_AMAN));
      AddObjective(new ObjectiveControlPoint(UNIT_N00H_ZUL_DRAK));
      AddObjective(new ObjectiveControlPoint(UNIT_N092_ZUL_FARRAK));
      AddObjective(new ObjectiveControlPoint(UNIT_N00W_ZUL_GURUB));

      ResearchId = ZandalariObjects.QuestCityOfGold;
    }

    protected override string RewardDescription =>
      "Invoke 2 Loa Pacts simultaneously at the Hourglass of Fate, gain +2 cap to your chosen elite unit, and become the Zandalari Empire";

    protected override void OnComplete(Faction whichFaction)
    {
      whichFaction.Name = ZandalariFaction.ZandalariName;
      var p = whichFaction.Player;
      if (p != null)
      {
        // 0.88.2: both elites stay trainable at 6 (chosen goes to 10); check the elite research rather than > 0 limit.
        if (GetPlayerTechCount(p, HourglassData.EliteZandalariA, true) > 0)
        {
          whichFaction.ModObjectLimit(ZandalariObjects.Boneseer, 2);
        }
        else if (GetPlayerTechCount(p, HourglassData.EliteZandalariB, true) > 0)
        {
          whichFaction.ModObjectLimit(ZandalariObjects.Direhorn, 2);
        }

        SwapFaction.NameSlot(p, whichFaction);
        TrollLoaPacts.EnableCouncilOfTheLoa(p);
        RosterSwap.Announce(
          "|cffffcc00The Council of the Loa convenes!|r All four tribes stand united as the |cffffcc00Zandalari Empire|r!");
      }
    }
  }
}
