using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.86.1 (N52): Fork-attached early Argus quest for the Burning Legion. Clearing the stronger demon camp guarding
  /// the Legion Stronghold CP (nZvt at 19904, -24000) awards the 20-gold CP immediately (AiQuestCreeps-compatible,
  /// safe with ObjectiveLegionBroken which only triggers if an enemy captures nZvt before summon).
  /// </summary>
  internal static class LegionStrongholdQuest
  {
    private const float CpX = 19904f;
    private const float CpY = -24000f;
    private const float GuardHalf = 850f;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 0.5f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("legion stronghold quest", () =>
        {
          if (FactionManager.TryGetFactionByName("Legion", out var legion))
          {
            legion.AddQuest(new QuestLegionStronghold());
          }
        });
      });
    }

    internal sealed class QuestLegionStronghold : QuestData
    {
      internal QuestLegionStronghold() : base("Secure the Stronghold",
        "Rogue demons still cling to the approaches of the Legion Stronghold on Argus. Crush the renegade warband "
        + "holding the courtyard to claim the stronghold's tithe before the great summoning.",
        @"ReplaceableTextures\CommandButtons\BTNInfernal.blp")
      {
        var rect = new Rectangle(CpX - GuardHalf, CpY - GuardHalf, CpX + GuardHalf, CpY + GuardHalf);
        AddObjective(new ObjectiveHostilesInAreaAreDead(new[] { rect }, "the Legion Stronghold"));
      }

      public override string RewardFlavour =>
        "The renegade demons have been broken, and the Legion Stronghold's coffers now feed the invasion.";

      protected override string RewardDescription =>
        "Gain control of the Legion Stronghold Control Point (20 gold)";

      protected override void OnComplete(Faction completingFaction)
      {
        var p = completingFaction.Player;
        if (p == null)
        {
          return;
        }

        StartCps.Force(p, DungeonObjects.LegionStronghold);
        AiApi.LogPin("QuestLegionStronghold: awarded nZvt to P" + I2S(GetPlayerId(p)));
      }
    }
  }
}
