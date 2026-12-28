using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: BRANN dump section.
  // Reports level, gold, Favor, deaths/killers, distance, digs, contracts, loyalty, bosses, equipment & escrow status.
  internal static class AdventurerDump
  {
    private static bool _registered;

    internal static void Setup()
    {
      if (_registered)
      {
        return;
      }

      _registered = true;
      AiApi.AddDumpSection("BRANN", Write);
    }

    internal static void Write(List<string> lines, int turn)
    {
      if (!AdventurerState.Active || AdventurerState.Owner == null)
      {
        lines.Add("brann=inactive (slot closed or Features.Brann=false)");
        return;
      }

      var owner = AdventurerState.Owner;
      var hero = AdventurerState.Hero;
      var lvl = hero != null && GetUnitTypeId(hero) != 0 ? GetHeroLevel(hero) : 0;
      var gold = GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD);
      var favor = Favor.Get();

      lines.Add("mode=" + (AdventurerState.IsHuman ? "human" : "support-bot")
                + " level=" + I2S(lvl)
                + " gold=" + I2S(gold)
                + " favor=" + I2S(favor)
                + " deaths=" + I2S(AdventurerState.Deaths)
                + " distance=" + I2S(R2I(AdventurerState.DistanceWalked))
                + " digs=" + I2S(AdventurerState.DigsCompleted)
                + " oddJobs=" + I2S(AdventurerState.OddJobsCompleted)
                + " collections=" + I2S(AdventurerState.CollectionsCompleted)
                + " patch3Bag=" + (HeroBag.IsPatch3 ? "1" : "0")
                + " hearth=" + AdventurerState.LastWorkshopName);

      lines.Add("contracts=done:" + I2S(ContractEngine.TotalCompleted)
                + "/fail:" + I2S(ContractEngine.TotalFailed)
                + "/abnd:" + I2S(ContractEngine.TotalAbandoned)
                + "/void:" + I2S(ContractEngine.TotalVoided)
                + " active=" + I2S(ContractEngine.Active.Count)
                + " posted=" + I2S(ContractEngine.Posted.Count)
                + " escrowBalanced=" + (Escrow.IsBalanced() ? "1" : "0")
                + " liberatedCps=" + I2S(Liberation.LiberationsCount)
                + " bosses=" + I2S(BossFrame.BossesDefeatedCount)
                + " equip=" + I2S(Loadout.EquippedCount())
                + "(titan=" + I2S(Loadout.CountTitanEquipped())
                + ",active=" + I2S(Loadout.CountActiveEquipped()) + ")");

      lines.Add("hunt=scourge:" + I2S(AdventurerState.KillsByScourge)
                + " corrupt:" + I2S(AdventurerState.Corruption)
                + " felDrains:" + I2S(FelHordeDrain.DrainsDone)
                + " illidanStolen:" + I2S(IllidanThief.ItemsStolenCount)
                + " obelisks=" + I2S(ObelisksAndKey.ObelisksRead) + "/6"
                + " key=" + (ObelisksAndKey.HasKey ? "1" : "0")
                + " voltron=" + (TitanVoltron.Titan != null ? "alive" : (TitanVoltron.Wreck != null ? "wreck" : "none"))
                + " nazjatar=" + (NazjatarAlarmBot.IsAwake ? "bot" : (NazjatarAlarmBot.LandingsActive ? "landings" : "dormant")));

      var loy = Loyalty.FormatScoreboardLine();
      if (!string.IsNullOrEmpty(loy))
      {
        lines.Add("loyalty=" + loy);
      }

      if (AdventurerState.Killers.Count > 0)
      {
        var list = "";
        for (var i = 0; i < AdventurerState.Killers.Count; i++)
        {
          list += (i > 0 ? ", " : "") + AdventurerState.Killers[i];
        }

        lines.Add("killers=" + list);
      }
    }
  }
}
