using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Draenei
{
  /// <summary>
  /// 0.81.4 (C8, maintainer): the Legion's turning point. Before the summon its seat is Argus: an enemy of the Legion
  /// who takes Nath'raxas Hold (Argus' CP, attackable from the start -- the Sargeras portal leads there) breaks it.
  /// After the summon the Legion Stronghold must fall, as before. The conqueror (Conquerors "Legion") is whoever took
  /// the hold or the stronghold.
  /// </summary>
  internal sealed class ObjectiveLegionBroken : Objective
  {
    private static unit _hold;
    private bool _hadStronghold;

    internal ObjectiveLegionBroken()
    {
      SetDescription("Before the summon: an enemy takes Nath'raxas Hold on Argus. After it: the Legion Stronghold is lost");
    }

    // Prepare: the hold can be attacked from the start; its capture counts for the conqueror
    internal static void Arm()
    {
      if (!AllPreplacedWidgets.Units.TryGetAll(UNIT_N03A_NATH_RAXAS_HOLD, out var all) || all.Count == 0)
      {
        return;
      }

      _hold = all[0];
      SetUnitInvulnerable(_hold, false);
      Dragonmaw.Conquerors.Watch(_hold, "Legion");
    }

    public override void OnAdd(Faction faction)
    {
      AiRepeat t = null;
      t = AiApi.Every("legion broken", 2f, () =>
      {
        var p = faction.Player;
        if (Progress == QuestProgress.Complete || p == null)
        {
          t.Stop();
          return;
        }

        if (!AiApi.LegionSummoned())
        {
          if (_hold != null && GetUnitTypeId(_hold) != 0)
          {
            var owner = GetOwningPlayer(_hold);
            if (owner != p && GetPlayerId(owner) < 24 && !IsPlayerAlly(owner, p))
            {
              Progress = QuestProgress.Complete;
            }
          }

          return;
        }

        var held = false;
        if (AllPreplacedWidgets.Units.TryGetAll(UNIT_U00G_LEGION_STRONGHOLD_LEGION_OTHER, out var hq))
        {
          for (var i = 0; i < hq.Count; i++)
          {
            if (GetUnitTypeId(hq[i]) != 0 && GetUnitState(hq[i], UNIT_STATE_LIFE) > 0.405f
                && GetOwningPlayer(hq[i]) == p)
            {
              held = true;
            }
          }
        }

        if (held)
        {
          _hadStronghold = true;
        }
        else if (_hadStronghold)
        {
          Progress = QuestProgress.Complete;
        }
      });
    }
  }
}
