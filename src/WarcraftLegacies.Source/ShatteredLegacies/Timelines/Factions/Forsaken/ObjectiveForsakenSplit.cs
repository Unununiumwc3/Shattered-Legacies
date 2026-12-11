using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken
{
  // 0.82.0 (TODO C2): trigger for the Forsaken betrayal.
  // - Sylvanas slain by the Scourge permanently kills her for Quel'thalas immediately (OnSylvanasSlain).
  // - On Garithos's path (GarithosCampaign.IsGarithosPath): triggers immediately on her death.
  // - On Arthas's path: waits until Scourge's "The Culling" completes (Arthas joins the Scourge and leaves Lordaeron),
  //   OR fails (e.g. Lordaeron completed "Line of Succession" -- default: once The Culling has failed, no Arthas gate).
  internal sealed class ObjectiveForsakenSplit : Objective
  {
    private const float PollIntervalSec = 3f;

    private readonly string _killerFaction;
    private bool _sylvanasSlain;
    private AiRepeat _pollTask;

    public ObjectiveForsakenSplit(LegendaryHero legend, string killerFaction, string text)
    {
      _killerFaction = killerFaction;
      SetDescription(text);
      legend.Died += OnDeath;
    }

    private void OnDeath(LegendDiedEventArgs args)
    {
      if (_sylvanasSlain || Progress == QuestProgress.Complete || EligibleFactions.Count == 0
          || EligibleFactions[0].Player == null)
      {
        return;
      }

      var dying = GetDyingUnit();
      var killer = GetKillingUnit();
      var owner = EligibleFactions[0].Player;
      if (dying == null || killer == null || dying != args.LegendaryHero.Unit || GetOwningPlayer(dying) != owner)
      {
        return;
      }

      var fac = GetOwningPlayer(killer).GetPlayerData().Faction;
      if (fac == null || fac.Name != _killerFaction)
      {
        return;
      }

      _sylvanasSlain = true;
      var defer = CreateTimer();
      TimerStart(defer, 0f, false, () =>
      {
        PauseTimer(defer);
        DestroyTimer(defer);
        AiApi.Safe("forsaken sylvanas slain", () =>
        {
          ForsakenBetrayal.OnSylvanasSlain(owner);
          TryComplete();
          if (Progress != QuestProgress.Complete && _pollTask == null)
          {
            _pollTask = AiApi.Every("forsaken arthas check", PollIntervalSec, TryComplete);
          }
        });
      });
    }

    private void TryComplete()
    {
      if (!_sylvanasSlain || Progress == QuestProgress.Complete)
      {
        _pollTask?.Stop();
        return;
      }

      if (GarithosCampaign.IsGarithosPath || ArthasConditionMet())
      {
        _pollTask?.Stop();
        Progress = QuestProgress.Complete;
      }
    }

    private static Faction FindFaction(string name)
    {
      foreach (var f in FactionManager.GetAllFactions())
      {
        if (f.Name == name)
        {
          return f;
        }
      }

      return null;
    }

    private static bool ArthasConditionMet()
    {
      var scourge = FindFaction("Scourge");
      if (scourge == null || scourge.Player == null)
      {
        return true; // Scourge no longer exists; Culling cannot complete
      }

      if (GetPlayerTechCount(scourge.Player, UPGRADE_R01K_QUEST_COMPLETED_THE_CULLING, true) > 0)
      {
        return true;
      }

      foreach (var q in scourge.GetAllQuests())
      {
        if (q.Title == ForsakenConfig.CullingQuest
            && (q.Progress == QuestProgress.Complete || q.Progress == QuestProgress.Failed))
        {
          return true;
        }
      }

      var lordaeron = FindFaction("Lordaeron");
      if (lordaeron?.Player != null
          && GetPlayerTechCount(lordaeron.Player, UPGRADE_R08A_QUEST_COMPLETED_LINE_OF_SUCCESSION, true) > 0)
      {
        return true;
      }

      return false;
    }
  }
}
