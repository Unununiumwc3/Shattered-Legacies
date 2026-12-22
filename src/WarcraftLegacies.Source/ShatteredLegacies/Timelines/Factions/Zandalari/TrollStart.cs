using System.Collections.Generic;
using MacroTools.Cinematics;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.84.0 / 0.88.0: Trolls start faction on P9 (Darkspear Tribe).
  // Starts on the Echo Isles + Sen'jin Village from minute 0 (owning Echo Isles CP n02V; Spitescale Cove stops being
  // the start). Spawns the three Cataclysm Darkspear starting-zone camps for "Rebuild the Echo Isles":
  //   1. Bloodtalon Shore (-5000, -5250): wild raptors -> unlocks Raptor Riders (hZx1).
  //   2. Spitescale Cove (-5496, -3288): naga raiders -> Spitescale Cove CP (nZvx).
  //   3. Zalazane's Fall (-7392, -6016): Zalazane boss camp -> Sen'jin huts & shrines become working buildings + unlocks Rokhan at the Altar.
  // Also attaches Tauren Tribes' N72 early ogre hero quest ("Stonemaul Champion" -> Mok'Morokk).
  internal static class TrollStart
  {
    internal const int Slot = 8; // P9
    internal const float StartX = -7424f; // 0.88.0: Echo Isles start (was Spitescale Cove)
    internal const float StartY = -5376f;
    internal const float EchoX = -7424f;
    internal const float EchoY = -5376f;
    internal const float SenjinX = -8544f;
    internal const float SenjinY = -4900f;
    internal const float BloodtalonX = -5000f;
    internal const float BloodtalonY = -5250f;
    internal const float SpitescaleX = -5496f;
    internal const float SpitescaleY = -3288f;
    internal const float ZalazaneX = -7744f; // 0.88.2: moved south of Echo Isles (>1150 from start) so camp never aggros at minute 0
    internal const float ZalazaneY = -6528f;

    private static readonly int[] EchoEquivalents =
    {
      UNIT_O02D_DARKSPEAR_HOLD_FROSTWOLF_OTHER, ZandalariObjects.Fortress,
      UNIT_OALT_ALTAR_OF_STORMS_ORCISH_HORDE_ALTAR, ZandalariObjects.AltarOfLoa,
      UNIT_OBAR_WAR_CAMP_ORCISH_HORDE_BARRACKS, ZandalariObjects.TrainingGround,
      UNIT_OFOR_WAR_MILL_ORCISH_HORDE_RESEARCH, ZandalariObjects.WarMill,
      UNIT_OSLD_SPIRIT_LODGE_ORCISH_HORDE_MAGIC, ZandalariObjects.SpiritSpire,
      UNIT_OSHY_HORDE_PIER_ORCISH_HORDE_SHIPYARD, ZandalariObjects.GoldenDock,
      UNIT_H004_TROLL_HUT_FROSTWOLF_FARM, ZandalariObjects.Dwelling,
      UNIT_OWTW_WATCH_TOWER_ORCISH_HORDE_TOWER, ZandalariObjects.WatchTower,
      FourCC("o040"), ZandalariObjects.AltarOfLoa,
      FourCC("o041"), ZandalariObjects.TrainingGround,
      FourCC("h021"), ZandalariObjects.Watcher,
      FourCC("o04D"), ZandalariObjects.Scout,
    };

    private static List<unit> _senjin = new();
    private static List<unit> _echoBuildings = new();
    internal static List<unit> BloodtalonRaptors = new();
    internal static unit ZalazaneUnit;
    private static bool _senjinRebuilt;

    internal static void Setup()
    {
      FactionManager.FactionRegistered += OnFactionRegistered;
      var t = CreateTimer();
      TimerStart(t, 1f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("troll start", Start);
      });
    }

    private static void OnFactionRegistered(Faction faction)
    {
      if (faction.Name == "Tauren Tribes")
      {
        faction.AddQuest(new QuestStonemaulChampion());
      }
    }

    private static void Start()
    {
      var p = Player(Slot);
      if (GetPlayerSlotState(p) != PLAYER_SLOT_STATE_PLAYING
          || p.GetPlayerData().Faction is not ZandalariFaction)
      {
        return;
      }

      ZandalariFallback.PrepareZandalar();
      TrollLoaPacts.SetupForPlayer(p);

      // Sen'jin Village huts/shrines wait Neutral Passive & invulnerable until Zalazane's Fall completes
      _senjin = StartArea.Prepare(Regions.Zandalari_Echo_Unlock, RescuePreparationMode.Invulnerable);

      // Start base on Echo Isles + small Sen'jin outpost from minute 0 (kills Orc-rush problem)
      Place(p, ZandalariObjects.GreatHall, StartX, StartY);
      Place(p, ZandalariObjects.Dwelling, SenjinX, SenjinY);
      for (var i = 0; i < 4; i++)
      {
        Place(p, ZandalariObjects.Gatherer, StartX + 240f + 48f * (i % 2), StartY - 120f - 48f * (i / 2));
      }

      // 0.88.2: no starting fighting units -- Vol'jin starts prebuilt at level 1
      AllLegends.Orc.Voljin.StartingXp = 0; // 0.88.0: Troll first hero starts at level 1
      SetPlayerTechResearched(p, UPGRADE_R032_QUEST_COMPLETED_THE_DARKSPEAR_TROLLS, 1);
      AllLegends.Orc.Voljin.ForceCreate(p, new Point(StartX + 180f, StartY + 120f), 270f);
      if (AllLegends.Orc.Voljin.Unit != null)
      {
        CinematicMode.AddPausedUnit(AllLegends.Orc.Voljin.Unit);
      }

      // Trolls own Echo Isles CP (n02V) from minute 0
      GiveEchoIsles(p, "start");
      KeepEchoIsles(p);

      // Preplaced EchoUnlock structures wait invulnerable until Zalazane falls; remove any leftover neutral creeps there
      var g = CreateGroup();
      GroupEnumUnitsInRect(g, Regions.EchoUnlock.Rect, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) != Player(PLAYER_NEUTRAL_PASSIVE))
        {
          continue;
        }

        if (GetUnitTypeId(u) == UNIT_N02V_ECHO_ISLES)
        {
          continue;
        }

        if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          SetUnitInvulnerable(u, true);
          _echoBuildings.Add(u);
        }
        else
        {
          RemoveUnit(u);
        }
      }

      DestroyGroup(g);

      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);

      // 1. Bloodtalon Shore (-5000, -5250): wild raptor packs to tame
      BloodtalonRaptors.Clear();
      float[] rx = { -160f, 0f, 160f, -90f, 90f };
      float[] ry = { 80f, 120f, 60f, -100f, -90f };
      for (var i = 0; i < rx.Length; i++)
      {
        var r = CreateUnit(hostile, FourCC("nlpr"), BloodtalonX + rx[i], BloodtalonY + ry[i], 180f);
        BlzSetUnitName(r, "Bloodtalon Raptor");
        CinematicMode.AddPausedUnit(r);
        BloodtalonRaptors.Add(r);
      }

      // 2. Spitescale Cove (-5496, -3288): naga raiders guarding the Cove CP (CP stays Neutral Hostile)
      int[] naga = { FourCC("nmyr"), FourCC("nsnp"), FourCC("nsnp"), FourCC("nmrl"), FourCC("nmrl") };
      for (var i = 0; i < naga.Length; i++)
      {
        var nu = CreateUnit(hostile, naga[i], SpitescaleX + 180f * Cos(i * 1.25f), SpitescaleY + 180f * Sin(i * 1.25f), 220f);
        CinematicMode.AddPausedUnit(nu);
      }

      // 3. Zalazane's Fall (-7744, -6528): Zalazane boss camp on the southern tip of Echo Isles (outside start aggro range)
      ZalazaneUnit = CreateUnit(hostile, Objects0880.Zalazane, ZalazaneX, ZalazaneY, 90f);
      CinematicMode.AddPausedUnit(ZalazaneUnit);
      for (var i = 0; i < 2; i++)
      {
        var guard = CreateUnit(hostile, UNIT_OHUN_HEADHUNTER_ORCISH_HORDE, ZalazaneX - 110f + 220f * i, ZalazaneY - 80f, 90f);
        BlzSetUnitName(guard, "Hexed Troll");
        CinematicMode.AddPausedUnit(guard);
      }

      p.RepositionCamera(new Point(StartX, StartY));
      AiApi.LogPin("Trolls start on P9 at Echo Isles + Sen'jin (Bloodtalon, Spitescale, Zalazane's Fall active)");
    }

    private const float EchoWatch = 60f;

    private static void GiveEchoIsles(player p, string why)
    {
      var cp = AiApi.SafeCp(UNIT_N02V_ECHO_ISLES);
      if (cp == null || cp.Unit == null || GetOwningPlayer(cp.Unit) == p)
      {
        return;
      }

      StartCps.Force(p, UNIT_N02V_ECHO_ISLES);
      AiApi.LogPin("trolls: Echo Isles CP given (" + why + ")");
    }

    private static void KeepEchoIsles(player p)
    {
      var elapsed = 0f;
      AiRepeat loop = null;
      loop = AiApi.Every("troll echo start", 2f, () =>
      {
        elapsed += 2f;
        if (elapsed > EchoWatch || p.GetPlayerData().Faction is not ZandalariFaction)
        {
          loop?.Stop();
          return;
        }

        GiveEchoIsles(p, "kept at " + I2S(R2I(elapsed)) + " s");
      });
    }

    internal static void OnZalazaneSlain(player p)
    {
      if (_senjinRebuilt || p == null)
      {
        return;
      }

      _senjinRebuilt = true;
      var fac = p.GetPlayerData().Faction;
      if (fac != null)
      {
        var taken = StartArea.Take(p, _senjin, fac, EchoEquivalents) + StartArea.Take(p, _echoBuildings, fac, EchoEquivalents);
        fac.SetObjectLimit(UNIT_MD25_DARKSPEAR_CHAMPION_TAUREN_TRIBES, 1);
        AiApi.Log("trolls: Zalazane slain, " + I2S(taken) + " Sen'jin & Echo Isles buildings activated");
      }

      SetPlayerTechResearched(p, UPGRADE_RT17_QUEST_COMPLETED_THE_DARKSPEAR_CHAMPION_TAUREN_TRIBES, 1);
      DisplayTimedTextToPlayer(p, 0, 0, 18f,
        "|cffffcc00Zalazane has fallen!|r Sen'jin Village's huts and shrines awaken for the Darkspear, and Rokhan can now be trained at the Altar of the Loa!");
      AiApi.LogPin("Trolls slew Zalazane -> Sen'jin buildings working + Rokhan unlocked at Altar");
    }

    private static void Place(player p, int type, float x, float y)
    {
      var u = CreateUnit(p, type, x, y, 270f);
      CinematicMode.AddPausedUnit(u);
    }

    // 0.84.0 (N72): Tauren Tribes ogre hero quest replacing Rokhan (QuestDarkspearChampion).
    private sealed class QuestStonemaulChampion : QuestData
    {
      internal QuestStonemaulChampion()
        : base("Stonemaul Champion",
          "With the Darkspear trolls rallying under Vol'jin on their own, the Tauren look to the ogres of Dustwallow Marsh. Secure Brackenwall or Mulgore to enlist Warlord Mok'Morokk of the Stonemaul.",
          @"ReplaceableTextures\CommandButtons\BTNArmoredOge.blp")
      {
        AddObjective(new ObjectiveControlPoint(UNIT_N0AF_DUSTWALLOW_MARSH));
        ResearchId = Objects084.QuestStonemaulChampion;
      }

      public override string RewardFlavour =>
        "Warlord Mok'Morokk slams his club into the dust and swears the Stonemaul's strength to the Bloodhoof.";

      protected override string RewardDescription =>
        "Mok'Morokk can be trained at the Altar of the Ancestors";

      protected override void OnComplete(Faction completingFaction)
      {
        if (completingFaction.Player != null)
        {
          SetPlayerTechResearched(completingFaction.Player, Objects084.QuestStonemaulChampion, 1);
        }
      }
    }
  }
}
