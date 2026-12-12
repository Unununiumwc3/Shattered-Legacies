using MacroTools.Factions;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Draenei
{
  /// <summary>
  /// 0.83.0 (N41): Before the summon, the Legion's early fallback watches the Legion Stronghold Control Point
  /// (nZvt at 19904, -24000, Neutral Hostile with guards until summon). If an enemy player captures nZvt before the
  /// summon, the Legion breaks (Draenei fallback). Once the summon completes, nZvt (if still Neutral Hostile) and its
  /// garrison are handed over to the Legion, and afterwards losing the Legion Stronghold building (u00G) triggers it.
  /// </summary>
  internal sealed class ObjectiveLegionBroken : Objective
  {
    private const float CpX = 19904f;
    private const float CpY = -24000f;

    private static unit _strongholdCp;
    private static bool _cpHandedOver;
    private bool _hadStronghold;

    internal ObjectiveLegionBroken()
    {
      SetDescription("Before the summon: an enemy takes the Legion Stronghold Control Point on Argus. After it: the Legion Stronghold is lost");
    }

    // Prepare: watch the Legion Stronghold CP (nZvt) for conquest before summon
    internal static void Arm()
    {
      if (!AllPreplacedWidgets.Units.TryGetAll(DungeonObjects.LegionStronghold, out var all) || all.Count == 0)
      {
        return;
      }

      _strongholdCp = all[0];
      SetUnitInvulnerable(_strongholdCp, false);
      Dragonmaw.Conquerors.Watch(_strongholdCp, "Legion");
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
          if (_strongholdCp != null && GetUnitTypeId(_strongholdCp) != 0)
          {
            var owner = GetOwningPlayer(_strongholdCp);
            if (owner != p && GetPlayerId(owner) < 24 && !IsPlayerAlly(owner, p))
            {
              Progress = QuestProgress.Complete;
            }
          }

          return;
        }

        // Once the Burning Legion is summoned, hand nZvt over if still Neutral Hostile and clear its guards
        if (!_cpHandedOver)
        {
          _cpHandedOver = true;
          if (_strongholdCp != null && GetUnitTypeId(_strongholdCp) != 0
              && GetPlayerId(GetOwningPlayer(_strongholdCp)) >= 24)
          {
            StartCps.Force(p, DungeonObjects.LegionStronghold);
            HandOverGuards(p);
          }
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

    private static void HandOverGuards(player legion)
    {
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, CpX, CpY, 750f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == hostile && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          AiApi.GiveUnit(u, legion);
        }
      }

      DestroyGroup(g);
    }
  }
}
