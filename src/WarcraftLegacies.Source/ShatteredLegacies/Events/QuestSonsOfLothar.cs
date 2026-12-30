using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N26): Sons of Lothar — Lordaeron personally captures Hellfire Peninsula (n00S, excludes Stormwind/allies)
  /// to summon High Exarch Turalyon (hZd0 demi-hero, re-trainable at Lordaeron's Altar of Kings halt).
  /// </summary>
  internal static class SonsOfLotharEvent
  {
    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("sons of lothar setup", () =>
        {
          if (FactionManager.TryGetFactionByName("Lordaeron", out var lordaeron))
          {
            // 0.89.5: lock Turalyon to 0/0 until Sons of Lothar completes so the Altar hides him and never cancels/spams clicks
            lordaeron.SetObjectLimit(Objects0840.Turalyon, 0);
            lordaeron.AddQuest(new QuestSonsOfLothar());
          }
        });
      });
    }
  }

  internal sealed class QuestSonsOfLothar : QuestData
  {
    internal QuestSonsOfLothar() : base("The Sons of Lothar",
      "Beyond the Dark Portal, High Exarch Turalyon and the expeditionary paladins still hold out in the wastes of "
      + "Hellfire Peninsula. Claim Hellfire Peninsula under Lordaeron's own banner to bring Turalyon home to the Silver Hand.",
      @"ReplaceableTextures\CommandButtons\BTNHeroPaladin.blp")
    {
      Global = true;
      AddObjective(new ObjectiveOwnControlPoint(UNIT_N00S_HELLFIRE_PENINSULA));
    }

    protected override string RewardDescription =>
      "High Exarch Turalyon joins Lordaeron as a Light-forged demi-hero (re-summonable at the Altar of Kings)";

    protected override void OnComplete(Faction completingFaction)
    {
      var p = completingFaction.Player;
      if (p == null)
      {
        return;
      }

      completingFaction.SetObjectLimit(Objects0840.Turalyon, 1);
      var cp = AiApi.SafeCp(UNIT_N00S_HELLFIRE_PENINSULA);
      var x = cp != null && cp.Unit != null ? GetUnitX(cp.Unit) : -600f;
      var y = cp != null && cp.Unit != null ? GetUnitY(cp.Unit) - 220f : -27000f;

      var tur = CreateUnit(p, Objects0840.Turalyon, x, y, 270f);
      DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl", tur, "origin"));

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cffffdd55High Exarch Turalyon returns!|r Lordaeron has reclaimed Hellfire Peninsula and rallied the Supreme Commander of the Sons of Lothar.");
      }

      AiApi.LogPin("Sons of Lothar: Lordaeron captured Hellfire Peninsula -> Turalyon spawned");
    }

    private sealed class ObjectiveOwnControlPoint : Objective
    {
      private readonly int _cpType;

      internal ObjectiveOwnControlPoint(int cpType)
      {
        _cpType = cpType;
        var cp = AiApi.SafeCp(cpType);
        SetDescription("Personally capture {cp} under Lordaeron's own banner",
          ("{cp}", cp != null ? cp.Name : "Hellfire Peninsula"));
        if (cp != null && cp.Unit != null)
        {
          Position = new Point(GetUnitX(cp.Unit), GetUnitY(cp.Unit));
          DisplaysPosition = true;
        }
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat poll = null;
        poll = AiApi.Every("sons of lothar cp", 2f, () =>
        {
          var p = faction.Player;
          if (Progress == QuestProgress.Complete || p == null)
          {
            poll.Stop();
            return;
          }

          var cp = AiApi.SafeCp(_cpType);
          if (cp != null && cp.Unit != null && GetOwningPlayer(cp.Unit) == p)
          {
            Progress = QuestProgress.Complete;
            poll.Stop();
          }
        });
      }
    }
  }
}
