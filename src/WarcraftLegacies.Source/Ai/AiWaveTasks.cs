using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Shared;
using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Factions.Legion.Quests;
using WarcraftLegacies.Source.Objectives.TurnBased;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0: split out of SimpleBot (no change) -- the 15-s wave cycle: one scheduler task per odd slot, same order.
  internal static class AiWaveTasks
  {
    // 0.40: the old 15-s wave tick, split into scheduler tasks (one per odd slot of the 15-s cycle, same order).
    // v34.2 still holds: every subtask runs isolated (SimpleBot.Safe via the scheduler) -- gates first; a failure is
    // written once to the pinned log ("TICK ERROR in ...") and never stops the others. Skipped during -botbreak.
    internal static void RegisterWaveTasks()
    {
      var k = 0;
      AiScheduler.AddWave(k++, "wave cycle start", BeginWaveCycle);
      k += 3; // 0.91.0: gate removal / old bot gate sweep (now AiBotGates) / Tempest Reach edge (old graph) -- phases kept
      AiScheduler.AddWave(k++, "named gates", AiGates.OpenNamedGates);                // 0.36: "greymane", "tomb"
      AiScheduler.AddWave(k++, "old gods rift", AiGates.OpenOldGodsRift);             // 0.37
      AiScheduler.AddWave(k++, "sulfuron barracks", AiMissions.RunSulfuronBarracks);  // 0.37
      AiScheduler.AddWave(k++, "yogg release", AiMissions.RunYogg);                   // 0.38.1
      AiScheduler.AddWave(k++, "feathermoon", AiMissions.RunFeathermoon);             // 0.39
      AiScheduler.AddWave(k++, "continental outpost", AiMissions.RunContinentalOutpost); // 0.39.5
      AiScheduler.AddWave(k++, "emerald portals", AiGates.RunEmeraldPortals);         // 0.39.5
      AiScheduler.AddWave(k++, "one-shots", AiMissions.RunOneShots);                  // v25: runestones
      AiScheduler.AddWave(k++, "kill targets", AiMissions.AssignKillTargets);         // v31/v34.2
      AiScheduler.AddWave(k++, "cp grants", AiMissions.RunCpGrants);                  // v31
      AiScheduler.AddWave(k++, "ragnaros", AiMissions.RunRagnarosMission);
      k++; // preserve every subsequent wave task's phase
      for (var visitBot = 0; visitBot < 24; visitBot++)
      {
        var index = visitBot;
        var visit = AiScheduler.Add("hero visits " + I2S(index), 60, (31 + index * 2) % 60,
          () => AiHeroVisits.RunForBot(index), true);
        visit.Wave = true;
      }
      k++; // quest runner staggered to 2 bots every 2s below (preserves remaining wave task phases)
      AiScheduler.Add("quest runner", 8, 7, AiQuestRunner.Run, true).Wave = true;    // 0.76.0 (staggered)
      AiScheduler.AddWave(k++, "hero care", AiHeroCare.Run);                          // 0.36
      AiScheduler.AddWave(k++, "hero skills", AiHeroSkills.Run);                      // 0.38
      AiScheduler.AddWave(k++, "standings", AiStandings.Check);                       // 0.36
      AiScheduler.AddWave(k++, "palace handover", AiMissions.LegionPalaceHandover);   // v32
      AiScheduler.AddWave(k++, "banned forms", AiMissions.ScanBannedForms);           // v32
      AiScheduler.AddWave(k++, "legion check", AiLegion.CheckLegionSummoned);         // v34.1
      AiScheduler.AddWave(k++, "portal watchdog", AiLegion.PortalWatchdog);           // v34.1
      AiScheduler.AddWave(k++, "kul tiras repair", AiMissions.KulTirasRepair);        // v34.1
      k++; // 0.91.0: the invasion-wave runner is deleted (no waves since 0.37.1) -- phases kept
      AiScheduler.AddWave(k, "wave cycle end", EndWaveCycle);                         // k = 28 (max 29)
    }

    private static void BeginWaveCycle()
    {
      SimpleBot._validCpIds = null; // v27: rebuild the valid-CP set once per cycle so SafeCp sees CPs created at runtime
      AiScheduler.TakeWaveCycleOps();
    }

    // LastWaveOps / MaxWaveOps keep their meaning: the whole cycle's wave work
    private static void EndWaveCycle()
    {
      SimpleBot.LastWaveOps = AiScheduler.TakeWaveCycleOps();
      if (SimpleBot.LastWaveOps > SimpleBot.MaxWaveOps)
      {
        SimpleBot.MaxWaveOps = SimpleBot.LastWaveOps;
      }
    }
  }
}
