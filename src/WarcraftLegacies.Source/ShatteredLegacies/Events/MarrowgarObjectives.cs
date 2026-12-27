using MacroTools.Legends;
using MacroTools.Localization;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.3: the conditions of Lord Marrowgar's quest that WL has no objective for. MarrowgarEvent asks them every 2 s
  // instead of listening to a death: a capital can also be gone because its faction used its fallback, and "The Throne of
  // Lordaeron" removes the palace without a death.

  /// <summary>Complete once the capital is destroyed or gone, or its faction has used its fallback. Stays complete.</summary>
  internal sealed class ObjectiveCapitalFallen : Objective
  {
    private readonly unit _capital;
    private readonly System.Func<bool> _fled;

    internal ObjectiveCapitalFallen(Capital capital, System.Func<bool> fled)
    {
      _capital = capital.Unit;
      _fled = fled;
      TargetWidget = _capital;
      DisplaysPosition = true;
      Position = new(_capital.X, _capital.Y);
      SetDescription(SlText.CapitalHasFallen, ("{target}", Loc.Get(_capital.Name)));
    }

    internal void Check()
    {
      if (Progress == QuestProgress.Complete)
      {
        return;
      }

      if (GetUnitTypeId(_capital) == 0 || GetUnitState(_capital, UNIT_STATE_LIFE) <= 0.405f || _fled())
      {
        Progress = QuestProgress.Complete;
      }
    }
  }

  /// <summary>Complete while Arthas lives as the Lich King, open again if he dies.</summary>
  internal sealed class ObjectiveLichKingRules : Objective
  {
    private readonly LegendaryHero _arthas;

    internal ObjectiveLichKingRules(LegendaryHero arthas)
    {
      _arthas = arthas;
      SetDescription(SlText.MarrowgarLichKing);
    }

    internal void Check()
    {
      var u = _arthas.Unit;
      var rules = u != null && GetUnitTypeId(u) == UNIT_N023_LORD_OF_THE_SCOURGE_SCOURGE
                  && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;
      Progress = rules ? QuestProgress.Complete : QuestProgress.Incomplete;
    }
  }
}
