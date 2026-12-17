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

// 0.91.0: moved out of AiSystem.cs -- the bot build number and the setup order.
namespace WarcraftLegacies.Source.Ai
{
  public static class AiSetup
  {
    // Bump on every code drop. Shown by the -version command and in every -dump header, so we can always
    // tell which AI build a map actually contains (a stale build looked exactly like "the new commands are broken").
    public const string Build = "0.85.3";

    public static void Setup()
    {
      AiDebug.Setup();
      AiDiag.Setup();      // 0.91.0: heartbeat, checkpoints, cast ring, task ring (was AiFreezeWatch + AiDebug parts)
      QuestAutoComplete.Setup();
      SimpleBot.Setup();
      AiAutopilot.Setup(); // 0.35
      AiDifficulty.Setup(); // 0.35.1 strength vote; 0.80.5 difficulty
      AiChoices.Setup();   // 0.37: bots pick in WL's click menus (before FactionChoiceDialogSetup runs)
      AiStats.Setup();     // 0.38: count what bots train (dump section TRAINED)
      AiRitual.Setup();    // 0.49: the Book of Medivh ritual (bot casters, invulnerable while channelling)
      AiFerries.Setup();   // 0.50: bot ferries (replace the AI ship waygates)
      AiBotGates.Setup();  // 0.91.0: bot-owned gates are open (events + a 60-s sweep)
      AiRecall.Setup();    // 0.79.0: emergency HQ teleport (own troops + allied bots)
      AiHeroSkills.Setup(); // 0.38: bot heroes learn skills on level-up
      AiGameStats.Setup(); // 0.83.0 (T2): rolling 60s game stats snapshots (-autodump / -stats)
      // 0.39.10: a fork's own content is set up from GameSetup.cs itself, never from here.
    }
  }
}
