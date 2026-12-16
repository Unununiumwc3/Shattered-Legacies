using System.Collections.Generic;
using MacroTools.Cinematics;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.84.0 (N59): Trolls start faction on P9 (Sen'jin Village, Regions.Zandalari_Echo_Unlock).
  // - Converts Sen'jin Village's 8 preplaced passive troll units/buildings to P9 and spawns Great Hall + Gatherers + Vol'jin.
  // - Turns Echo Isles (Regions.EchoUnlock) into Zalazane's hostile camp; retaking Echo Isles replaces its Orc buildings
  //   with Zandalari counterparts.
  // - Also attaches Tauren Tribes' N72 early ogre hero quest ("Stonemaul Champion" -> Mok'Morokk, replacing Rokhan).
  internal static class TrollStart
  {
    internal const int Slot = 8; // P9
    internal const float StartX = -8832f;
    internal const float StartY = -4928f;
    internal const float EchoX = -7424f;
    internal const float EchoY = -5376f;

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

    private static int TryEquivalent(int tid)
    {
      for (var i = 0; i + 1 < EchoEquivalents.Length; i += 2)
      {
        if (EchoEquivalents[i] == tid)
        {
          return EchoEquivalents[i + 1];
        }
      }

      return 0;
    }

    private static List<unit> _echoUnits = new();
    private static bool _echoConverted;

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

      // Convert preplaced Sen'jin Village units in Regions.Zandalari_Echo_Unlock to P9 with Zandalari counterparts
      var senjin = StartArea.Prepare(Regions.Zandalari_Echo_Unlock, RescuePreparationMode.Invulnerable);
      StartArea.Take(p, senjin, p.GetPlayerData().Faction, EchoEquivalents);

      Place(p, ZandalariObjects.GreatHall, StartX, StartY);
      for (var i = 0; i < 4; i++)
      {
        Place(p, ZandalariObjects.Gatherer, StartX + 140f + 48f * (i % 2), StartY - 120f - 48f * (i / 2));
      }

      AllLegends.Orc.Voljin.ForceCreate(p, new Point(StartX + 180f, StartY + 60f), 270f);
      if (AllLegends.Orc.Voljin.Unit != null)
      {
        CinematicMode.AddPausedUnit(AllLegends.Orc.Voljin.Unit);
      }

      // Turn Echo Isles (Regions.EchoUnlock) into Zalazane's hostile camp
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var g = CreateGroup();
      GroupEnumUnitsInRect(g, Regions.EchoUnlock.Rect, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_PASSIVE))
        {
          SetUnitOwner(u, hostile, true);
          SetUnitInvulnerable(u, false);
          _echoUnits.Add(u);
        }
      }

      DestroyGroup(g);
      var zalazane = CreateUnit(hostile, UNIT_ODOC_WITCH_DOCTOR_ORCISH_HORDE, EchoX, EchoY + 180f, 270f);
      BlzSetUnitName(zalazane, "Zalazane");
      BlzSetUnitMaxHP(zalazane, 1400);
      SetUnitState(zalazane, UNIT_STATE_LIFE, 1400f);
      SetUnitScale(zalazane, 1.45f, 1.45f, 1.45f);
      CinematicMode.AddPausedUnit(zalazane); // 0.85.0: created at 1 s, so paused with the rest until the cinematic ends

      p.RepositionCamera(new Point(StartX, StartY));
      AiApi.LogPin("Trolls start on P9 at Sen'jin Village (Echo Isles hostile under Zalazane)");
    }

    internal static void OnEchoIslesRetaken(player p)
    {
      if (_echoConverted || p == null)
      {
        return;
      }

      _echoConverted = true;
      var fac = p.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      // Replace surviving Echo Isles buildings with Zandalari counterparts owned by P9
      for (var i = 0; i < _echoUnits.Count; i++)
      {
        var u = _echoUnits[i];
        if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var tid = GetUnitTypeId(u);
        if (tid == UNIT_N02V_ECHO_ISLES)
        {
          continue;
        }

        var rep = TryEquivalent(tid);
        if (rep != 0)
        {
          var x = GetUnitX(u);
          var y = GetUnitY(u);
          var face = GetUnitFacing(u);
          RemoveUnit(u);
          CreateUnit(p, rep, x, y, face);
        }
        else if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          SetUnitOwner(u, p, true);
        }
      }

      AiApi.LogPin("Trolls retook Echo Isles -- buildings converted to Zandalari counterparts");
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
