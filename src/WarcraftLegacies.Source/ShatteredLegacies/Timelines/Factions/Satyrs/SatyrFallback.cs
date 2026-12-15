using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs
{
  // 0.84.0 (N61): Sentinels -> Satyrs of Satyrnaar.
  // - Trigger: Auberdine (e00J) and Feathermoon Stronghold (e00M) lost.
  // - Seat: SatyrConfig.SeatCp (the CP in front of Satyrnaar); early claim picks their future master.
  // - Roster swap (N66): Bound (good master, muted tint) <-> Unleashed (evil master, fel-crimson tint).
  internal static class SatyrFallback
  {
    internal static readonly ExclusivePath Path = new(SatyrConfig.Name, Prepare, Run, SatyrConfig.StartX, SatyrConfig.StartY);

    private const string UnleashedText =
      "|cffff55ccThe shackles break.|r The satyrs are unleashed.";
    private const string BoundText =
      "|cffffcc00New shackles are forged.|r The satyrs bow -- for now.";

    private static readonly int[] StarterBuildings =
    {
      Objects084.SatyrTreeOfLife,
      Objects084.SatyrAncientOfWar,
      Objects084.SatyrMoonWell,
      Objects084.SatyrMoonWell
    };

    private static readonly int[] StarterUnits =
    {
      Objects084.SatyrWorker, Objects084.SatyrWorker, Objects084.SatyrWorker, Objects084.SatyrWorker,
      Objects0830.SatyrTrickster, Objects0830.SatyrTrickster, Objects0830.SatyrTrickster, Objects0830.SatyrTrickster,
      Objects0830.SatyrShadowdancer, Objects0830.SatyrShadowdancer, Objects0830.SatyrShadowdancer,
      Objects0830.SatyrSoulstealer, Objects0830.SatyrSoulstealer,
      Objects0830.SatyrHellcaller, Objects0830.SatyrShadowmancer
    };

    private static void Prepare()
    {
      LastConqueror.Watch(UNIT_E00J_AUBERDINE_SENTINELS_OTHER, "Sentinels");
      LastConqueror.Watch(UNIT_E00M_FEATHERMOON_STRONGHOLD_SENTINELS_OTHER, "Sentinels");
    }

    private static void Run(player p, TurningPointDef def)
    {
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      var satyrs = new SatyrFaction();
      SwapFaction.Run(p, satyrs);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);

      // Hand Satyrnaar (oZs0) over to the Satyrs -- it stays permanently invulnerable
      SatyrnaarEvent.HandToSatyrs(p);

      Spawn.Buildings(p, SatyrConfig.StartX, SatyrConfig.StartY - 120f, StarterBuildings);
      Spawn.Units(p, SatyrConfig.StartX + 120f, SatyrConfig.StartY - 180f, StarterUnits);
      var xavius = CreateUnit(p, SatyrConfig.XaviusHero, SatyrConfig.StartX, SatyrConfig.StartY, 270f);
      SatyrCorruption.Start(p, xavius);

      // Master is whoever currently holds Satyrnaar's controlling CP (else whoever broke the Sentinels)
      var seatCp = AiApi.SafeCp(SatyrConfig.SeatCp);
      var seatHolder = seatCp != null && seatCp.Unit != null ? GetOwningPlayer(seatCp.Unit) : null;
      var overlord = seatHolder != null && GetPlayerId(seatHolder) < 24 && seatHolder != p
        ? seatHolder
        : LastConqueror.Of("Sentinels");
      if (overlord == p)
      {
        overlord = null;
      }

      Conquest.Register(p, SatyrConfig.SeatCp, overlord);
      RosterSwap.RegisterNameSwap(p, SatyrConfig.XaviusHero, "Xavius (Bound)", "Xavius, Nightmare Lord");
      ApplyVisuals(p, Alignment.IsEvil(p));
      Conquest.OnAlignmentChanged(p, (vassal, evil, _) =>
      {
        RosterSwap.ApplyAlignment(vassal, evil);
        ApplyVisuals(vassal, evil);
        RosterSwap.Announce(evil ? UnleashedText : BoundText);
      }, fireIfEvilNow: false);

      // Keep newly trained satyr units tinted to match bound / unleashed alignment
      var train = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(train, p, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerAddAction(train, () => AiApi.Safe("satyr tint trained", () =>
      {
        var u = GetTrainedUnit();
        if (u != null && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          if (Alignment.IsEvil(p))
          {
            SetUnitVertexColor(u, 255, 135, 165, 255);
          }
          else
          {
            SetUnitVertexColor(u, 165, 175, 200, 255);
          }
        }
      }));

      if (AiApi.IsBot(p))
      {
        AiApi.SetCpGoal(p, "satyr-shaladrassil", UNIT_N053_VAL_SHARAH, AiApi.PriorityNormal);
      }

      p.RepositionCamera(new Point(SatyrConfig.StartX, SatyrConfig.StartY));
      RosterSwap.Announce("|cffff55ccThe Sentinels have fallen.|r With their wardens gone, Xavius and the "
        + "|cffff55ccSatyrs of Satyrnaar|r pour out of Ashenvale!");
      AiApi.LogPin("Sentinels fallback -> Satyrs of Satyrnaar"
        + (overlord != null ? ", master P" + I2S(GetPlayerId(overlord)) : ", no master"));
    }

    private static void ApplyVisuals(player p, bool evil)
    {
      if (evil)
      {
        RosterSwap.TintUnits(p, 255, 135, 165, 255); // Unleashed: fel-crimson tint
      }
      else
      {
        RosterSwap.TintUnits(p, 165, 175, 200, 255); // Bound: shackled muted tint
      }
    }
  }
}
