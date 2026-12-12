using MacroTools.Extensions;
using MacroTools.Legends;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N33): Utgarde Keep becomes capturable once owned by a player (strips Avul / invulnerability), and grants
  /// Vrykul unit limits (Mammoth Rider 4, Vrykul Warrior 200, Vrykul Berserker 12) to whoever captures it so
  /// RefundZeroLimitUnits does not delete trained Vrykul. Zero WL edits.
  /// </summary>
  internal static class UtgardeCaptureEvent
  {
    private static readonly int AvulId = FourCC("Avul");

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("utgarde capture setup", () =>
        {
          AllLegends.Scourge.Utgarde.Capturable = true;
          AllLegends.Scourge.Utgarde.ChangedOwner += OnUtgardeOwnerChanged;
        });
      });
    }

    private static void OnUtgardeOwnerChanged(LegendChangeOwnerEventArgs args)
    {
      var u = AllLegends.Scourge.Utgarde.Unit;
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      var owner = GetOwningPlayer(u);
      if (GetPlayerId(owner) >= 24)
      {
        return;
      }

      // Strip Avul and invulnerability so Utgarde Keep is attackable and capturable by enemies
      UnitRemoveAbility(u, AvulId);
      SetUnitInvulnerable(u, false);

      var fac = owner.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      EnsureLimit(fac, UNIT_H00P_MAMMOTH_RIDER_SCOURGE, 4);
      EnsureLimit(fac, UNIT_H02G_VRYKUL_WARRIOR_SCOURGE, 200);
      EnsureLimit(fac, UNIT_H061_VRYKUL_BERSERK_SCOURGE, 12);
      AiApi.InvalidateRecallCache(owner);
      AiApi.LogPin("Utgarde Keep: captured by " + fac.Name + " (Vrykul limits granted)");
    }

    private static void EnsureLimit(MacroTools.Factions.Faction fac, int unitType, int minLimit)
    {
      if (fac.GetObjectLimit(unitType) < minLimit)
      {
        fac.SetObjectLimit(unitType, minLimit);
      }
    }
  }
}
