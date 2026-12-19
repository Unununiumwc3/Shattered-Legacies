using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.1: Gives Hive'Regal (nZvv) and Hive'Zora (nZvw) strategic purpose for Ahn'Qiraj without editing WL's AhnqirajFaction.cs.
  internal static class SouthernHivesQuest
  {
    private const float RegalX = -23040f;
    private const float RegalY = -21632f;
    private const float ZoraX = -21120f;
    private const float ZoraY = -22528f;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("southern hives quest", () =>
        {
          if (FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq))
          {
            aq.AddQuest(new QuestSouthernHives());
          }
        });
      });
    }

    private sealed class QuestSouthernHives : QuestData
    {
      internal QuestSouthernHives() : base("The Southern Hives",
        "Beyond the southern dunes of Ahn'Qiraj lie the dormant broods of Hive'Regal and Hive'Zora. Subjugate both "
        + "brood queens to rouse the southern Silithid swarms under C'Thun's will.",
        @"ReplaceableTextures\CommandButtons\BTNSilithidColossus.blp")
      {
        AddObjective(new ObjectiveControlPoint(DungeonObjects.HiveRegal));
        AddObjective(new ObjectiveControlPoint(DungeonObjects.HiveZora));
      }

      public override string RewardFlavour =>
        "The brood chambers of Hive'Regal and Hive'Zora erupt with chittering life as fresh Silithid swarms rally to C'Thun.";

      protected override string RewardDescription =>
        "Gain 300 gold and awaken Silithid brood reinforcements at both Hive'Regal and Hive'Zora";

      protected override void OnComplete(Faction completingFaction)
      {
        var p = completingFaction.Player;
        if (p == null)
        {
          return;
        }

        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 300);
        int[] brood = { FourCC("n06I"), FourCC("n06I"), FourCC("n06I"), FourCC("o00L"), FourCC("o00L"), FourCC("o02N"), FourCC("o02N") };
        Spawn.Units(p, RegalX, RegalY, brood);
        Spawn.Units(p, ZoraX, ZoraY, brood);
        AiApi.LogPin("Ahn'Qiraj completed The Southern Hives (Hive'Regal & Hive'Zora)");
      }
    }
  }
}
