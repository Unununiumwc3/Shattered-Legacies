using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Testing
{
  // 0.85.6: -dump / -autodump regression lines for Stage 1 fixes:
  //   1. nVXP / nTFW owner, invulnerable and paused snapshot at 65 s (after 59 s cinematic) + live state
  //   2. count of rescued-but-still-paused units (UnitExtensions.RescuedStillPausedCount + live scan)
  //   3. Orc-only Hourglass techs (RZx8 / RZy6) per player
  internal static class RegressionDump
  {
    private static string _skywall65 = "(pending <65s)";

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 65f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("regression 65s snapshot", () =>
        {
          _skywall65 = FormatSkywallCps();
        });
      });

      AiApi.AddDumpSection("regressions", WriteLines);
    }

    private static string FormatCpState(string tag, int typeId)
    {
      var cp = AiApi.SafeCp(typeId);
      if (cp == null || cp.Unit == null)
      {
        return tag + "=missing";
      }

      var u = cp.Unit;
      var pid = GetPlayerId(GetOwningPlayer(u));
      var inv = BlzIsUnitInvulnerable(u) ? "1" : "0";
      var psd = (IsUnitPaused(u) || MacroTools.Extensions.RectangleExtensions.IsRescuePaused(u)) ? "1" : "0";
      return tag + "(own=P" + I2S(pid) + ",inv=" + inv + ",paused=" + psd + ")";
    }

    private static string FormatSkywallCps()
    {
      return FormatCpState("nVXP", UNIT_NVXP_THE_VORTEX_PINNACLE) + " "
           + FormatCpState("nTFW", UNIT_NTFW_THRONE_OF_THE_FOUR_WINDS);
    }

    private static int CountPausedPlayerUnits()
    {
      var paused = 0;
      for (var i = 0; i < 24; i++)
      {
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, Player(i), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
              && (IsUnitPaused(u) || MacroTools.Extensions.RectangleExtensions.IsRescuePaused(u)))
          {
            paused++;
          }
        }

        DestroyGroup(g);
      }

      return paused;
    }

    private static void WriteLines(List<string> o, int _)
    {
      o.Add("## REGRESSIONS (0.85.6)");
      o.Add("  skywall@65s: " + _skywall65);
      o.Add("  skywall@now: " + FormatSkywallCps());
      o.Add("  rescue: rescued_still_paused=" + I2S(MacroTools.Extensions.UnitExtensions.RescuedStillPausedCount)
            + " double_prepare_blocked=" + I2S(MacroTools.Extensions.RectangleExtensions.DoublePrepareBlockedCount)
            + " total_rescued=" + I2S(MacroTools.Extensions.UnitExtensions.RescuedTotalCount)
            + " live_paused_p0_23=" + I2S(CountPausedPlayerUnits()));

      var orcLine = "  orc_hourglass(RZx8/RZy6):";
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var fac = p.GetPlayerData().Faction;
        if (fac == null)
        {
          continue;
        }

        var a = GetPlayerTechMaxAllowed(p, Objects0812.FellTheAshenvaleLine);
        var b = GetPlayerTechMaxAllowed(p, Objects0813.PortalToOrgrimmar);
        if (a != 0 || b != 0 || fac.Name == "Orcish Horde")
        {
          orcLine = orcLine + " P" + I2S(i) + "(" + fac.Name + ")=" + I2S(a) + "/" + I2S(b);
        }
      }

      o.Add(orcLine);
    }
  }
}
