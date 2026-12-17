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
  // 0.84.0 (N59): Trolls start faction on P9.
  // 0.85.3 (maintainer N77): the Darkspear start in exile at Spitescale Cove (the islet of the 0.85.1 layout, CP nZvx):
  //   Great Hall + Gatherers + Vol'jin there, the Cove's CP is theirs (the P9 start location moved there too:
  //   terrain/layout_0853.py). Sen'jin Village (Regions.Zandalari_Echo_Unlock) and the Echo Isles' buildings
  //   (Regions.EchoUnlock) stay Neutral Passive and invulnerable -- the towers do not shoot anyone; only Zalazane's
  //   witch doctors and headhunters turn hostile, and the Echo Isles CP with them. "Free the Echo Isles" (its CP) gives
  //   the Darkspear all of it: Sen'jin's and the Isles' buildings become Zandalari ones (EchoEquivalents).
  // - Also attaches Tauren Tribes' N72 early ogre hero quest ("Stonemaul Champion" -> Mok'Morokk, replacing Rokhan).
  internal static class TrollStart
  {
    internal const int Slot = 8; // P9
    internal const float StartX = -5880f;  // 0.85.3: Spitescale Cove (was Sen'jin Village, -8832, -4928)
    internal const float StartY = -3430f;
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

    private static List<unit> _senjin = new();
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

      // 0.85.3: Sen'jin Village waits, neutral and invulnerable, for "Free the Echo Isles"
      _senjin = StartArea.Prepare(Regions.Zandalari_Echo_Unlock, RescuePreparationMode.Invulnerable);

      Place(p, ZandalariObjects.GreatHall, StartX, StartY);
      for (var i = 0; i < 4; i++)
      {
        Place(p, ZandalariObjects.Gatherer, StartX + 300f + 48f * (i % 2), StartY - 140f - 48f * (i / 2));
      }

      AllLegends.Orc.Voljin.ForceCreate(p, new Point(StartX + 260f, StartY + 160f), 270f);
      GiveCove(p, "start");
      KeepCove(p);
      if (AllLegends.Orc.Voljin.Unit != null)
      {
        CinematicMode.AddPausedUnit(AllLegends.Orc.Voljin.Unit);
      }

      // Zalazane's camp on the Echo Isles (Regions.EchoUnlock): his followers and the CP are hostile, the buildings stay
      // neutral and invulnerable (0.85.3 -- before, the towers shot at everyone)
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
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

        if (IsUnitType(u, UNIT_TYPE_STRUCTURE) && GetUnitTypeId(u) != UNIT_N02V_ECHO_ISLES)
        {
          SetUnitInvulnerable(u, true);
          _echoUnits.Add(u);
        }
        else
        {
          SetUnitOwner(u, hostile, true);
          SetUnitInvulnerable(u, false);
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
      AiApi.LogPin("Trolls start on P9 at Spitescale Cove (Echo Isles under Zalazane, Sen'jin waits)");
    }

    // 0.85.4 (maintainer's dump 0:14): the Cove's CP was still Neutral Hostile after the start -- the bot then thought
    // its home unsafe (an enemy within 650) and built its first War Camp on Durotar. Given here, logged (pinned) with
    // what happened, and kept for the first minute: whoever takes it back from the trolls in that time (logged with
    // the owner) loses it again.
    private const float CoveWatch = 60f;

    private static void GiveCove(player p, string why)
    {
      var cp = AiApi.SafeCp(DungeonObjects.SpitescaleCove);
      if (cp == null || cp.Unit == null)
      {
        AiApi.LogPin("trolls: Spitescale CP not found (" + why + ")");
        return;
      }

      var owner = GetOwningPlayer(cp.Unit);
      if (owner == p)
      {
        return;
      }

      AiApi.LogPin("trolls: Spitescale CP given (" + why + ", was " + GetPlayerName(owner) + " #" + I2S(GetPlayerId(owner)) + ")");
      StartCps.Force(p, DungeonObjects.SpitescaleCove);
    }

    private static void KeepCove(player p)
    {
      var t = CreateTimer();
      var elapsed = 0f;
      TimerStart(t, 2f, true, () =>
      {
        elapsed += 2f;
        if (elapsed > CoveWatch || p.GetPlayerData().Faction is not ZandalariFaction)
        {
          PauseTimer(t);
          DestroyTimer(t);
          return;
        }

        AiApi.Safe("troll cove", () => GiveCove(p, "kept at " + I2S(R2I(elapsed)) + " s"));
      });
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

      // 0.85.3: Sen'jin Village and the Isles' buildings (still Neutral Passive) become the Darkspear's -- Zandalari
      // counterparts where there are some (EchoEquivalents), WL's faction equivalents otherwise
      var taken = StartArea.Take(p, _senjin, fac, EchoEquivalents) + StartArea.Take(p, _echoUnits, fac, EchoEquivalents);
      AiApi.Log("trolls: Echo Isles freed, " + taken + " buildings and units taken");
      AiApi.LogPin("Trolls freed the Echo Isles -- Sen'jin and the Isles' buildings are theirs");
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
