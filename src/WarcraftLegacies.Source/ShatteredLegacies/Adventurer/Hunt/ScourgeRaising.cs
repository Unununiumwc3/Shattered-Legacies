using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt
{
  // 0.89.0: Scourge Raising & Undead Brann.
  // - 3 Scourge kills (with 4-turn protection between them) -> Doctor Krastinov's Butcher table in Scholomance (90 s rescue).
  // - If rescued (Krastinov killed in time): Brann revives normally and count resets to 1.
  // - If unrescued: BlzSetUnitSkin to HZj3 (keeps hero, backpack & ALL items!), Standing = StandingUndead,
  //   SideSlot = Scourge, voids good contracts, clears loyalty points, switches to Legion team contracts + SC-1..SC-4.
  internal static class ScourgeRaising
  {
    internal const float TableX = 14880f;
    internal const float TableY = 7328f;
    internal const float ButcherSeconds = 90f;

    internal static bool ButcherActive;
    private static unit _krastinov;
    private static List<unit> _guards = new();
    private static int _scourgeSlot = -1;
    private static float _butcherEndsAt;
    private static AiRepeat _watchTask;

    // Returns true if the Butcher table holds Brann instead of normal revival
    internal static bool OnKill(unit hero, player scourge)
    {
      if (AdventurerState.Standing == AdventurerState.StandingUndead || ButcherActive)
      {
        return false;
      }

      AdventurerState.KillsByScourge++;
      var k = AdventurerState.KillsByScourge;
      if (k < 3)
      {
        Tell.NoteBrann("Scourge kill " + I2S(k) + " of 3. A third Scourge kill puts you on Doctor Krastinov's table!");
        Tell.Note(scourge, "Scourge claimed a piece of Brann (" + I2S(k) + " of 3).");
        return false;
      }

      // 3rd Scourge kill -> Butcher table in Scholomance for 90 s
      StartButcherTable(hero, scourge);
      return true;
    }

    internal static void Stop()
    {
      _watchTask?.Stop();
      _watchTask = null;
      CleanupButcherUnits();
      ButcherActive = false;
    }

    private static void StartButcherTable(unit hero, player scourge)
    {
      AdventurerConfig.EnsureIds();
      ButcherActive = true;
      _scourgeSlot = GetPlayerId(scourge);
      _butcherEndsAt = AdventurerState.Clock + ButcherSeconds;

      _krastinov = CreateUnit(scourge, AdventurerConfig.KrastinovUnitId, TableX, TableY, 270f);
      for (var i = 0; i < 6; i++)
      {
        var g = CreateUnit(scourge, FourCC("ugho"), TableX + (i - 3) * 80f, TableY - 120f, 270f);
        _guards.Add(g);
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (Diplomacy.MayHire(p) || i == AdventurerConfig.BrannSlot)
        {
          Tell.Alarm(p, "scourge_butcher",
            "Doctor Krastinov has Brann Bronzebeard on the table in Scholomance! 90 seconds to rescue him!", true, TableX, TableY);
          if (AiApi.IsBot(p))
          {
            AiApi.SetPointGoal(p, "brann_rescue", AiApi.GoalAttackPoint, TableX, TableY, AiApi.PriorityHigh, 90f, 600f, false, false);
          }
        }
      }

      _watchTask?.Stop();
      _watchTask = AiApi.Every("brann butcher", 1f, () => TickButcher(hero));
    }

    private static void TickButcher(unit hero)
    {
      if (!ButcherActive)
      {
        _watchTask?.Stop();
        _watchTask = null;
        return;
      }

      if (_krastinov == null || !AdventurerUtil.IsAlive(_krastinov))
      {
        // Rescued in time!
        Stop();
        AdventurerState.KillsByScourge = 1;
        Brann.SaddleUp.CancelChannel();
      AdventurerState.Mounted = false;
      Revival.CompleteRevive(hero);
        for (var i = 0; i < 24; i++)
        {
          if (Diplomacy.MayHire(Player(i)) || i == AdventurerConfig.BrannSlot)
          {
            Tell.Alarm(Player(i), "scourge_saved", "Doctor Krastinov is down! Brann Bronzebeard escaped the table.", false);
          }
        }

        return;
      }

      if (AdventurerState.Clock >= _butcherEndsAt)
      {
        Stop();
        RaiseUndeadBrann(hero, _scourgeSlot);
      }
    }

    // Raises Brann as Undead using BlzSetUnitSkin so hero, level, backpack & ALL items stay intact!
    internal static void RaiseUndeadBrann(unit hero, int scourgeSlot)
    {
      AdventurerConfig.EnsureIds();
      var scourgeTeam = scourgeSlot >= 0 && scourgeSlot < 24 ? Player(scourgeSlot).GetPlayerData().Team : null;
      AdventurerState.Standing = AdventurerState.StandingUndead;
      AdventurerState.SwornTeam = scourgeTeam;
      AdventurerState.SwornTeamName = scourgeTeam != null ? scourgeTeam.Name : "Scourge";
      AdventurerState.LastWorkshopX = TableX;
      AdventurerState.LastWorkshopY = TableY;
      AdventurerState.LastWorkshopName = "Scholomance";
      Loyalty.Clear();
      for (var i = 0; i < 24; i++)
      {
        AdventurerState.HostileTo[i] = false;
      }

      if (scourgeTeam != null && AdventurerState.Owner != null)
      {
        AdventurerState.Owner.GetPlayerData().SetTeam(scourgeTeam);
      }

      // Void all open/active good contracts with full refund
      for (var i = ContractEngine.Posted.Count - 1; i >= 0; i--)
      {
        ContractEngine.EndContract(ContractEngine.Posted[i], ContractStatus.Void);
      }

      for (var i = ContractEngine.Active.Count - 1; i >= 0; i--)
      {
        ContractEngine.EndContract(ContractEngine.Active[i], ContractStatus.Void);
      }

      Brann.SaddleUp.Stop();
      Revival.CompleteRevive(hero);
      if (hero != null && GetUnitTypeId(hero) != 0)
      {
        BlzSetUnitSkin(hero, AdventurerConfig.UndeadBrannId);
        Brann.BrannAnim.ApplyDefaultStance(hero);
        BlzSetHeroProperName(hero, "Brann Bronzebeard, Risen");
        HeroBag.Give(hero);
      }

      Diplomacy.Refresh();
      Tell.Story("The Butcher's Work", "Brann Bronzebeard did not return from Scholomance. Something wearing his coat now answers the Scourge.");
      AiApi.LogPin("Brann raised as Undead -> sworn to P" + I2S(scourgeSlot + 1));
    }

    private static void CleanupButcherUnits()
    {
      if (_krastinov != null && GetUnitTypeId(_krastinov) != 0)
      {
        RemoveUnit(_krastinov);
      }

      _krastinov = null;
      for (var i = 0; i < _guards.Count; i++)
      {
        if (_guards[i] != null && GetUnitTypeId(_guards[i]) != 0)
        {
          RemoveUnit(_guards[i]);
        }
      }

      _guards.Clear();
    }
  }
}
