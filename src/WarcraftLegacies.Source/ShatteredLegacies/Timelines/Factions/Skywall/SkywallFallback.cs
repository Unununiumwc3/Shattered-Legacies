using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.PreplacedWidgets;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Skywall;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Skywall
{
  // 0.76.0 (maintainer): Skywall is CONQUERED, never defeated. It serves the team of whoever holds the Vortex Pinnacle
  // CP (Core/Conquest.cs, seat nVXP) and switches sides when someone else takes it.
  // 0.84.0 (N63): Before Ahn'Qiraj falls, both nVXP (Vortex Pinnacle) and n0BK (Lost City of the Tol'vir) are
  // conquerable and act as periodic levy seats every 3 minutes. On Ahn'Qiraj's fall, Skywall spawns serving the
  // current holder of nVXP (or C'Thun's slayer if nVXP is unheld). Sulfuron Spire left Skywall for Fireland Invasion.
  // 0.85.2 (maintainer): the Throne of the Four Winds (nTFW) is conquerable from the start too. Both it and the Vortex
  // Pinnacle are guarded by titan constructs (terrain/layout_0852.py); Ahn'Qiraj holding both breaks the Veil of Uldum
  // (Terrain/UldumVeil.cs). Ahn'Qiraj's fall breaks it as well, and Skywall gets the Throne back with the other two.
  internal static class SkywallFallback
  {
    private static readonly int[] HqTypes =
    {
      UNIT_N05Q_HOLDFAST_SKYWALL_T1, UNIT_N05W_FORTIFIED_BURG_SKYWALL_T2, UNIT_N06R_GREAT_ALCAZAR_SKYWALL_T3,
      UNIT_NELC_VORTEX_PINNACLE_SKYWALL_T3
    };

    private static readonly int[] PinnacleLevyPool =
    {
      UNIT_N08Z_WHIPPING_WIND_SKYWALL,
      UNIT_SFH5_AIR_REVENANT_SKYWALL,
      UNIT_O05E_LURKING_TEMPEST_SKYWALL
    };

    private static readonly Point Start = new(-12352f, -19520f);
    internal static readonly ExclusivePath Path = new("Skywall", Prepare, Run, Start.X, Start.Y);
    private static List<unit> _camp = new();
    private static List<unit> _vortex = new();
    private static AiRepeat _prefallLevy;
    private static bool _spawned;

    private static void Prepare()
    {
      var camp = new Rectangle(-12544f, -19712f, -11904f, -18752f);
      _camp = camp.PrepareUnitsForRescue(RescuePreparationMode.HideNonStructures,
        u => u.UnitType == UNIT_N05Q_HOLDFAST_SKYWALL_T1 || u.UnitType == UNIT_ELFA_BAYT_SKYWALL_FARM
          || u.UnitType == UNIT_LS05_SHAPER_SKYWALL_WORKER);
      _vortex = Regions.Tempest_Rain.PrepareUnitsForRescue(RescuePreparationMode.HideAll,
        u => u.UnitType != UNIT_NGME_GOBLIN_MERCHANT && u.UnitType != UNIT_NVXP_THE_VORTEX_PINNACLE);
      Regions.ThroneoftheFourWind.PrepareUnitsForRescue(RescuePreparationMode.HideAll,
        u => u.UnitType != UNIT_NGME_GOBLIN_MERCHANT && u.UnitType != UNIT_NTFW_THRONE_OF_THE_FOUR_WINDS);

      // 0.85.0: Skywall is Ahn'Qiraj's fallback -- watch C'Thun's slayer.
      LastConqueror.Watch(UNIT_U00R_OLD_GOD_CTHUN, "Ahn'qiraj");

      // 0.84.0 (N63): make The Vortex Pinnacle CP immediately conquerable before Ahn'Qiraj falls and start levy seats.
      TimelineSystem.Later(() =>
      {
        if (_spawned)
        {
          return;
        }

        foreach (var type in new[] { UNIT_NVXP_THE_VORTEX_PINNACLE, UNIT_NTFW_THRONE_OF_THE_FOUR_WINDS })
        {
          var cp = AiApi.SafeCp(type);
          if (cp == null)
          {
            continue;
          }

          if (GetPlayerId(cp.Unit.Owner) >= 24)
          {
            AiApi.GiveUnit(cp.Unit, player.NeutralAggressive);
          }

          cp.Unit.IsVisible = true;
          cp.Unit.IsInvulnerable = false;
          // 0.85.6 (N86b): do not call SetPausedEx(false) here -- CinematicMode pauses all units until 59s.
        }

        _prefallLevy = AiApi.Every("skywall prefall levy", 180f, TickPrefallLevy);
      });
    }

    private static void TickPrefallLevy()
    {
      if (_spawned)
      {
        _prefallLevy?.Stop();
        _prefallLevy = null;
        return;
      }

      var vp = AiApi.SafeCp(UNIT_NVXP_THE_VORTEX_PINNACLE);
      if (vp != null && vp.Owner != null && GetPlayerId(vp.Owner) < 24)
      {
        var x = GetUnitX(vp.Unit);
        var y = GetUnitY(vp.Unit);
        for (var i = 0; i < 2; i++)
        {
          var pick = PinnacleLevyPool[GetRandomInt(0, PinnacleLevyPool.Length - 1)];
          CreateUnit(vp.Owner, pick, x, y, 270f);
        }
      }

      var lc = AiApi.SafeCp(UNIT_N0BK_LOST_CITY_OF_THE_TOL_VIR);
      if (lc != null && lc.Owner != null && GetPlayerId(lc.Owner) < 24)
      {
        var x = GetUnitX(lc.Unit);
        var y = GetUnitY(lc.Unit);
        CreateUnit(lc.Owner, UNIT_U02P_DJINN_SKYWALL, x, y, 270f);
        CreateUnit(lc.Owner, UNIT_O01I_ANIMATED_ARMOR_SKYWALL, x, y, 270f);
      }
    }

    private static void Run(player p, TurningPointDef offer)
    {
      _spawned = true;
      _prefallLevy?.Stop();
      _prefallLevy = null;

      // Read who currently holds the Vortex Pinnacle before taking it over for Skywall.
      // 0.88.0 (Item A): master is whoever broke Ahn'Qiraj (never a player on Ahn'Qiraj's own old team).
      var oldTeam = p.GetPlayerData().Team;
      var conqueror = LastConqueror.ResolveMaster(p, "Ahn'qiraj", oldTeam, UNIT_NVXP_THE_VORTEX_PINNACLE);

      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);
      SwapFaction.Run(p, new SkywallFaction());
      // 0.88.2: clear Uldum Titan Guards (nZu9/nZua) & any hostiles around nVXP and nTFW BEFORE rescuing _vortex
      // and transferring the CPs, otherwise the 9,200 HP Titan Guards immediately aggro and recapture nVXP / nTFW.
      ClearHostilesAtCp(UNIT_NVXP_THE_VORTEX_PINNACLE, 1100f);
      ClearHostilesAtCp(UNIT_NTFW_THRONE_OF_THE_FOUR_WINDS, 1100f);

      foreach (var u in _camp)
      {
        if (u.Alive && u.Owner == player.NeutralPassive)
        {
          u.Rescue(p);
        }
      }

      foreach (var u in _vortex)
      {
        if (u.Alive && u.Owner == player.NeutralPassive)
        {
          u.Rescue(p);
        }
      }

      // Lost City, Vortex Pinnacle (the conquest seat) and -- 0.85.2 -- the Throne of the Four Winds go to Skywall.
      foreach (var type in new[]
               {
                 UNIT_N0BK_LOST_CITY_OF_THE_TOL_VIR, UNIT_NVXP_THE_VORTEX_PINNACLE, UNIT_NTFW_THRONE_OF_THE_FOUR_WINDS
               })
      {
        var cp = AiApi.SafeCp(type);
        if (cp != null)
        {
          StartCps.Force(p, type);
          cp.Unit.IsVisible = true;
          cp.Unit.IsInvulnerable = false;
          // 0.85.6 (N86b): do not call SetPausedEx(false) here -- CinematicMode pauses all units until 59s.
        }
      }

      Conquest.Register(p, UNIT_NVXP_THE_VORTEX_PINNACLE, conqueror);
      // 0.85.2: Ahn'Qiraj's fall breaks the titans' cloak over Uldum
      WarcraftLegacies.Source.ShatteredLegacies.Terrain.UldumVeil.Fail("|cffffcc00The Veil of Uldum fails.|r With Ahn'Qiraj fallen, the titans' cloak over " +
                             "Uldum breaks -- its gates to Tanaris lie open.");
      ProtectHq(p);
      RosterSwap.Announce(
        "|cff88d8ffThe elemental lords were the Old Gods' lieutenants -- when C'Thun falls, the bond passes to whoever broke the master.|r");
      p.RepositionCamera(Start);
    }

    private static void ClearHostilesAtCp(int cpType, float radius)
    {
      var cp = AiApi.SafeCp(cpType);
      if (cp == null || cp.Unit == null)
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsInRange(g, GetUnitX(cp.Unit), GetUnitY(cp.Unit), radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (u != cp.Unit && GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_AGGRESSIVE)
            && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          RemoveUnit(u);
        }
      }

      DestroyGroup(g);
    }

    private static bool IsHq(unit u)
    {
      var t = GetUnitTypeId(u);
      for (var i = 0; i < HqTypes.Length; i++)
      {
        if (HqTypes[i] == t)
        {
          return true;
        }
      }

      return false;
    }

    private static void ProtectHq(player p)
    {
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsHq(u))
        {
          SetUnitInvulnerable(u, true);
        }
      }

      DestroyGroup(g);
      var t = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_CONSTRUCT_FINISH, null);
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_UPGRADE_FINISH, null);
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_CHANGE_OWNER, null);
      TriggerAddAction(t, () =>
      {
        var unit = GetTriggerEventId() == EVENT_PLAYER_UNIT_CONSTRUCT_FINISH ? GetConstructedStructure() : GetTriggerUnit();
        if (unit != null && GetOwningPlayer(unit) == p && IsHq(unit))
        {
          SetUnitInvulnerable(unit, true);
        }
      });
    }
  }
}
