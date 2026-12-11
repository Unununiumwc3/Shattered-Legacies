using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.FactionBased;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.81.3 (maintainer): the Orcish Horde's portal between Dragonmaw Port and Orgrimmar (replaces the Old Gods rift,
  /// Maw of Gor'ma &lt;-&gt; Twilight Highlands). The quest "Reunite the Horde" (hold Dragonmaw Port) grants the
  /// condition of the research "Portal to Orgrimmar" at the Hourglass of Fate (content_0813.py, gen_hourglass.py); the
  /// research wakes the preplaced portal at the port (n07E) and a second one before Orgrimmar -- both ways, for
  /// everyone. A bot orders the research at once.
  /// </summary>
  internal static class PortalToOrgrimmar
  {
    private const string Orcs = "Orcish Horde";
    private const float PortX = 22545f;
    private const float PortY = -4784f;
    private const float PortArriveX = 22533f; // north of the port's portal (walkable)
    private const float PortArriveY = -4512f;
    private const float OrgX = -7892f;        // before Orgrimmar's capital (-7904, 32), walkable +-128
    private const float OrgY = -548f;
    private const float OrgArriveX = -7900f;
    private const float OrgArriveY = -300f;

    private static bool _open;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("reunite the horde", () =>
        {
          if (FactionManager.TryGetFactionByName(Orcs, out var orcs))
          {
            orcs.AddQuest(new QuestReuniteTheHorde());
          }
        });
      });

      var done = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(done, Player(i), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(done, () =>
      {
        if (GetResearched() == Objects0813.PortalToOrgrimmar && !_open)
        {
          AiApi.Safe("portal to orgrimmar", Open);
        }
      });
    }

    // the quest's reward: the research's condition; a bot orders it at once
    internal static void Grant(player p)
    {
      if (p == null)
      {
        return;
      }

      SetPlayerTechResearched(p, Objects0813.PortalToOrgrimmarCondition, 1);
      DisplayTimedTextToPlayer(p, 0, 0, 15f,
        "|cffffcc00Dragonmaw Port is the Horde's.|r Research the Portal to Orgrimmar at the Hourglass of Fate to bind "
        + "the port to the capital.");
      var glass = Hourglass.Get(GetPlayerId(p));
      if (AiApi.IsBot(p) && glass != null)
      {
        AiApi.FreeOrder(p, glass, Objects0813.PortalToOrgrimmar);
      }
    }

    private static void Open()
    {
      _open = true;
      unit port = null;
      if (AllPreplacedWidgets.Units.TryGetAll(UNIT_N07E_PORTAL_QUELTHALAS_NAZJATAR, out var all))
      {
        var best = 1e12f;
        for (var i = 0; i < all.Count; i++)
        {
          var dx = GetUnitX(all[i]) - PortX;
          var dy = GetUnitY(all[i]) - PortY;
          if (dx * dx + dy * dy < best)
          {
            best = dx * dx + dy * dy;
            port = all[i];
          }
        }
      }

      if (port == null || GetUnitTypeId(port) == 0)
      {
        port = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), UNIT_N07E_PORTAL_QUELTHALAS_NAZJATAR, PortX, PortY, 270f);
      }

      var org = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), UNIT_N07E_PORTAL_QUELTHALAS_NAZJATAR, OrgX, OrgY, 270f);
      SetUnitInvulnerable(port, true);
      SetUnitInvulnerable(org, true);
      ShowUnit(port, true);
      WaygateSetDestination(port, OrgArriveX, OrgArriveY);
      WaygateActivate(port, true);
      WaygateSetDestination(org, PortArriveX, PortArriveY);
      WaygateActivate(org, true);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
          "|cffff3300The Portal to Orgrimmar opens!|r Dragonmaw Port and Orgrimmar are bound together, both ways.");
      }

      PingMinimap(PortX, PortY, 5f);
      PingMinimap(OrgX, OrgY, 5f);
      AiApi.LogPin("Portal to Orgrimmar opened (Dragonmaw Port <-> Orgrimmar)");
    }
  }

  internal sealed class QuestReuniteTheHorde : QuestData
  {
    internal QuestReuniteTheHorde() : base("Reunite the Horde",
      "The Dragonmaw clan's port in the Twilight Highlands is cut off from Kalimdor. Take it for the Horde, and the "
      + "shamans of Orgrimmar can bind it to the capital.",
      @"ReplaceableTextures\CommandButtons\BTNPortal.blp")
    {
      AddObjective(new ObjectiveControlPoint(UNIT_N08T_DRAGONMAW_PORT));
      AddObjective(new ObjectiveSelfExists());
    }

    protected override string RewardDescription =>
      "The research Portal to Orgrimmar at the Hourglass of Fate (100 gold): a portal between Dragonmaw Port and "
      + "Orgrimmar, both ways";

    protected override void OnComplete(Faction completingFaction) => PortalToOrgrimmar.Grant(completingFaction.Player);
  }
}
