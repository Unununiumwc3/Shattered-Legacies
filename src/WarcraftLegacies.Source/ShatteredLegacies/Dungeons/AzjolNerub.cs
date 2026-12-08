using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.FactionBased;
using WarcraftLegacies.Source.Objectives.QuestBased;
using WarcraftLegacies.Source.Objectives.TurnBased;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;

namespace WarcraftLegacies.Source.ShatteredLegacies.Dungeons
{
  // 0.81.2 (maintainer): the Spider Kingdom's seat. Azjol-Nerub lies at the bottom of the void (VoidDungeons: its door
  // to Northrend by Sapphiron's lair, open from the start); the Nerubian Tunnels lead into it from Ahn'Qiraj. The
  // Spider Throne (content_0812.py: a building that trains nerubians for its master, 10 food) stands in its throne
  // hall, Neutral Passive and invulnerable until someone wins it -- contested by two quests:
  //   - the Scourge, early: WL's "War of the Spider" also asks for the Azjol-Nerub CP (in front of the throne) and
  //     hands over the throne ([SL] edit of Factions/Scourge/Quests/QuestSpiderWar.cs);
  //   - Ahn'Qiraj, late: "The Sundered Tunnels" (turn 16) opens the tunnels (Seals), "Reclaim Azjol-Nerub" (hold the
  //     Azjol-Nerub CP) takes the throne -- also from the Scourge.
  internal static class AzjolNerubSeat
  {
    internal const float ThroneX = -20060f; // the throne hall's middle (open ground +-256)
    internal const float ThroneY = -25740f;
    private const string AhnqirajName = "Ahn'qiraj";

    private static unit _throne;
    private static Faction _master;

    internal static unit Throne => _throne;

    internal static void Setup()
    {
      _throne = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0812.SpiderThrone, ThroneX, ThroneY, 270f);
      SetUnitInvulnerable(_throne, true);
      var t = CreateTimer();
      TimerStart(t, 0.5f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("azjol-nerub quests", () =>
        {
          if (FactionManager.TryGetFactionByName(AhnqirajName, out var aq))
          {
            var tunnels = aq.AddQuest(new QuestSunderedTunnels());
            aq.AddQuest(new QuestReclaimAzjolNerub(tunnels));
          }
        });
      });
    }

    // a quest won the throne: it changes hands (with the nerubian limits), and can be fought over from now on
    internal static void Award(Faction faction)
    {
      var p = faction?.Player;
      if (p == null || _throne == null || GetUnitTypeId(_throne) == 0 || GetUnitState(_throne, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      if (_master == faction)
      {
        return;
      }

      for (var i = 0; i < Objects0812.Nerubians.Length; i++)
      {
        _master?.ModObjectLimit(Objects0812.Nerubians[i], -Objects0812.NerubianLimits[i]);
        faction.ModObjectLimit(Objects0812.Nerubians[i], Objects0812.NerubianLimits[i]);
      }

      _master = faction;
      SetUnitOwner(_throne, p, true);
      SetUnitInvulnerable(_throne, false);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cffffcc00The Spider Throne of Azjol-Nerub|r now answers to " + faction.Name + ".");
      }
    }
  }

  internal sealed class QuestSunderedTunnels : QuestData
  {
    internal QuestSunderedTunnels() : base("The Sundered Tunnels",
      "Before the Sundering the aqir's tunnels ran from Ahn'Qiraj all the way to Azjol-Nerub. The swarm digs out the "
      + "sealed passage in the temple's west wall.",
      @"ReplaceableTextures\CommandButtons\BTNNerubianQueen.blp")
    {
      AddObjective(new ObjectiveTurn(16));
      AddObjective(new ObjectiveSelfExists());
    }

    protected override string RewardDescription =>
      "The Nerubian Tunnels open, from the temple's west wall to Azjol-Nerub (for everyone)";

    protected override void OnComplete(Faction completingFaction)
    {
      Seals.Open(Seals.NerubianTunnels);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cffff6600The Nerubian Tunnels are open!|r From Ahn'Qiraj's west wall the old aqir roads run to Azjol-Nerub.");
      }

      PingMinimap(-24576f, -17920f, 5f);
    }
  }

  internal sealed class QuestReclaimAzjolNerub : QuestData
  {
    internal QuestReclaimAzjolNerub(QuestData tunnels) : base("Reclaim Azjol-Nerub",
      "The nerubians are kin of the qiraji, sundered by the old world's breaking. Take the Spider Kingdom's seat back "
      + "for the swarm -- from the nerubians or from the Lich King.",
      @"ReplaceableTextures\CommandButtons\BTNNerubianQueen.blp")
    {
      AddObjective(new ObjectiveQuestComplete(tunnels));
      AddObjective(new ObjectiveControlPoint(DungeonObjects.AzjolNerub));
      AddObjective(new ObjectiveSelfExists());
    }

    protected override string RewardDescription =>
      "The Spider Throne of Azjol-Nerub: it trains nerubians and provides 10 food";

    protected override void OnComplete(Faction completingFaction) => AzjolNerubSeat.Award(completingFaction);
  }
}
