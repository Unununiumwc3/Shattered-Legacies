using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias
{
  /// <summary>
  /// 0.85.3 (maintainer: "would fit the theme if these outliers are randomly trained -- from a pool of 10 abilities"):
  /// every Defias Conjurer (nZt0) knows Plunder and two spells drawn from a pool of ten. The data gives the Conjurer
  /// all ten (content_0814.py / fixes_0853.py, so the bot's autocast table knows them); when a Conjurer enters the map
  /// -- trained at the Smugglers' Den, levied every turn (TurnLevy) or spawned any other way -- eight random ones are
  /// removed. Two Conjurers rarely fight alike: a hedge wizard of the Brotherhood knows what he picked up.
  /// </summary>
  internal static class ConjurerSpells
  {
    private const int Keep = 2;
    private static bool _started;

    // Shackle, Fire Bolt, Faerie Fire, Bloodlust, Inner Fire, Heal, Purge, Polymorph, Rejuvenation, Frost Nova
    private static readonly int[] Pool =
    {
      FourCC("AZt6"), FourCC("AZt7"), FourCC("ACff"), FourCC("ACbl"), FourCC("ACif"),
      FourCC("Anh1"), FourCC("ACpu"), FourCC("ACpy"), FourCC("ACrj"), FourCC("ACfn")
    };

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      var world = CreateRegion();
      RegionAddRect(world, GetWorldBounds());
      var t = CreateTrigger();
      TriggerRegisterEnterRegion(t, world, null);
      TriggerAddAction(t, () => AiApi.Safe("conjurer spells", () => Roll(GetTriggerUnit())));
    }

    private static void Roll(unit u)
    {
      if (u == null || GetUnitTypeId(u) != Objects0814.DefiasConjurer)
      {
        return;
      }

      // a partial Fisher-Yates: the first two of a shuffled copy stay, the rest go
      var order = new int[Pool.Length];
      for (var i = 0; i < Pool.Length; i++)
      {
        order[i] = Pool[i];
      }

      for (var i = 0; i < Keep; i++)
      {
        var j = GetRandomInt(i, order.Length - 1);
        var swap = order[i];
        order[i] = order[j];
        order[j] = swap;
      }

      for (var i = Keep; i < order.Length; i++)
      {
        UnitRemoveAbility(u, order[i]);
      }
    }
  }
}
