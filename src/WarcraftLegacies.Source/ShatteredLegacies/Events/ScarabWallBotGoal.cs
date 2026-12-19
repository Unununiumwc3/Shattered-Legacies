using MacroTools.Factions;
using MacroTools.GameTime;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.86.0 (N80): The Gates of Ahn'Qiraj (h02U) belong to Neutral Hostile from game start.
  /// gen_routes ignores gates and AiBotGates ignores Neutral Hostile, so give Ahn'Qiraj's bot a high-priority
  /// KillUnit goal on h02U until the gate dies so the swarm breaks out cleanly.
  /// </summary>
  internal static class ScarabWallBotGoal
  {
    private const string GoalKey = "aq_scarab_wall";
    private const string AhnqirajName = "Ahn'qiraj";

    private static AiRepeat? _poll;

    internal static void Setup()
    {
      if (!AllPreplacedWidgets.Units.TryGetAll(UNIT_H02U_GATES_OF_AHN_QIRAJ_GATE_CLOSED, out var gates)
          || gates.Count == 0)
      {
        return;
      }

      var gate = gates[0];
      _poll = AiApi.Every("aq scarab wall goal", 5f, () =>
      {
        if (gate == null || GetUnitTypeId(gate) == 0 || GetUnitState(gate, UNIT_STATE_LIFE) <= 0.405f)
        {
          if (FactionManager.TryGetFactionByName(AhnqirajName, out var aqDone) && aqDone.Player != null)
          {
            AiApi.ClearGoal(aqDone.Player, GoalKey);
          }

          _poll?.Stop();
          _poll = null;
          return;
        }

        if (!FactionManager.TryGetFactionByName(AhnqirajName, out var aq) || aq.Player == null)
        {
          return;
        }

        if (!AiApi.IsBot(aq.Player))
        {
          return;
        }

        // 0.88.0: gate matches comment -- only push against the Neutral Hostile gate once Titan Jailors are cleared or turn >= 2
        if ((GameTimeManager.Turn >= 2 || TitanJailorsComplete(aq))
            && GetUnitTypeId(gate) == UNIT_H02U_GATES_OF_AHN_QIRAJ_GATE_CLOSED
            && GetOwningPlayer(gate) == Player(PLAYER_NEUTRAL_AGGRESSIVE))
        {
          AiApi.SetUnitGoal(aq.Player, GoalKey, AiApi.GoalKillUnit, gate, AiApi.PriorityHigh, 15f, true);
        }
      });
    }

    private static bool TitanJailorsComplete(Faction aq)
    {
      foreach (var q in aq.GetAllQuests())
      {
        if (q.Title == "Titan Jailors" && q.Progress == QuestProgress.Complete)
        {
          return true;
        }
      }

      return false;
    }
  }
}
