using System.Collections.Generic;
using MacroTools.Cinematics;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer
{
  // Place the camp once faction assignment has finished. The fortress and
  // its workshops are awarded by The Cursed Fortress when the team captures its CP.
  // 0.81.2 (maintainer): the cult starts IN DEEPHOLM -- its camp in the Stonecore, the Deepholm Core its start CP. It
  // has to walk out (the rift opens with Lorthuna's Gate and the Ritual of the Rift: DeepholmEvent) -- that slows it
  // down, Ironforge is not rushed any more. The Twilight Citadel stays in the Southern Highlands, Neutral Passive and
  // invulnerable, until "Return to the Highlands" (hold the Southern Highlands CP) hands it back with the pass's gate.
  internal static class TwilightStart
  {
    internal const int Slot = 19; // P20
    internal const float CitadelX = 19015f;
    internal const float CitadelY = -6411f;
    private const float GateX = 18048f; // the wooden gate of the pass (h00L)
    private const float GateY = -2176f;
    private static readonly int Watchtower = FourCC("B01W"); // the 24p's big watchtowers (scale 1.94 there)

    // the camp in the Stonecore (tools/shattered-legacies/terrain/void_layout_0812.py: open, buildable ground)
    internal const float BaseX = -27008f;
    internal const float BaseY = -448f;
    private static readonly (int Type, float X, float Y)[] Camp =
    {
      (TwilightHammerObjects.GreatHall, BaseX, BaseY),
      (TwilightHammerObjects.AltarOfVisions, -27712f, 256f),
      (TwilightHammerObjects.Burrow, -26304f, -1152f),
      (TwilightHammerObjects.Burrow, -26304f, -768f),
      (TwilightHammerObjects.Burrow, -26688f, -1344f),
      (TwilightHammerObjects.Burrow, -27200f, -1280f),
      (TwilightHammerObjects.Lookout, -27008f, 448f),
      (TwilightHammerObjects.Lookout, -27968f, -448f),
      (TwilightHammerObjects.Lookout, -26048f, -384f),
    };

    private static unit _citadel;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("twilight start", Start);
      });
    }

    private static void Start()
    {
      var p = Player(Slot);
      if (GetPlayerSlotState(p) != PLAYER_SLOT_STATE_PLAYING
          || p.GetPlayerData().Faction is not TwilightHammerFaction)
      {
        return;
      }

      TwilightHammerFallback.Prepare(); // the port and the Highlands buildings (also the turning point's preparation)
      StartCps.Give(p, DungeonObjects.DeepholmCore);
      for (var i = 0; i < Camp.Length; i++)
      {
        Place(p, Camp[i].Type, Camp[i].X, Camp[i].Y);
      }

      for (var i = 0; i < 5; i++)
      {
        Place(p, TwilightHammerObjects.Cultist, -26624f + 64f * (i % 2), -448f - 64f * (i / 2));
      }

      // the citadel waits in the Highlands for "Return to the Highlands"
      _citadel = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), TwilightHammerObjects.TwilightCitadel, CitadelX, CitadelY,
        270f);
      SetUnitInvulnerable(_citadel, true);
      if (GetLocalPlayer() == p)
      {
        SetCameraPosition(BaseX, BaseY);
      }

      DeepholmEvent.Setup(p);
      MawOfMadness.Setup(p);
      AiApi.LogPin("Twilight's Hammer starts (P20)");
    }

    // "Return to the Highlands": the citadel and the pass's gate go to the cult
    internal static void ReturnToHighlands(player p)
    {
      if (_citadel != null && GetUnitTypeId(_citadel) != 0 && GetUnitState(_citadel, UNIT_STATE_LIFE) > 0.405f)
      {
        ClearCreeps(CitadelX, CitadelY, 900f);
        SetUnitOwner(_citadel, p, true);
        SetUnitInvulnerable(_citadel, false);
      }

      Gate(p);
    }

    private static void Place(player p, int type, float x, float y)
    {
      CinematicMode.AddPausedUnit(CreateUnit(p, type, x, y, 270f));
    }

    // the neutral creeps on the camp's ground (the ogres of the Southern Highlands) make room
    private static void ClearCreeps(float x, float y, float radius)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      var gone = new List<unit>();
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_AGGRESSIVE) && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          gone.Add(u);
        }
      }

      DestroyGroup(g);
      for (var i = 0; i < gone.Count; i++)
      {
        RemoveUnit(gone[i]);
      }
    }

    // the wooden gate of the pass -> the big Elven Gate (open), Twilight's; two watchtowers beside it
    private static void Gate(player p)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, GateX, GateY, 160f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var t = GetUnitTypeId(u);
        if (t == UNIT_H00L_HORIZONTAL_WOODEN_GATE_GATE_OPEN || t == UNIT_H00K_HORIZONTAL_WOODEN_GATE_GATE_CLOSED)
        {
          RemoveUnit(u);
        }
      }

      DestroyGroup(g);
      Place(p, UNIT_H01X_ELVEN_GATE_GATE_OPEN, GateX, GateY);
      // on the cliffs either side of the pass (map_query: the pass is open from about 17756 to 18332 here)
      CreateDestructable(Watchtower, GateX - 440f, GateY + 20f, 270f, 1.9f, 0);
      CreateDestructable(Watchtower, GateX + 390f, GateY + 20f, 270f, 1.9f, 0);
    }
  }
}
