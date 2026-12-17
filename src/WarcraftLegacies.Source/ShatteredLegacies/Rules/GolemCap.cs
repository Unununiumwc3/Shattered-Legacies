using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  /// <summary>
  /// 0.85.3 (maintainer: "I saw more than 10 Crystal Golems for Dalaran -- somehow broke the limit"): Earth Golems and
  /// Crystal Golems share ONE cap of 6.
  /// <para>Why it broke: "Hard Crystal Constructs" (R045, QuestCrystalGolem) gives every Earth Golem the Chaos morph
  /// S00C -- a newly trained Earth Golem turns into a Crystal Golem at once, so its Earth Golem slot is free again. The
  /// quest sets the Earth limit to 0, but whenever an Earth limit comes back (a successor faction's fresh limits, an
  /// Earth Golem still in the queue when the quest completed) each slot can be trained over and over.</para>
  /// <para>The fix: for a player with R045, the Earth Golem's tech limit is the faction's own Earth limit lowered by the
  /// Crystal Golems the player already has (min with 6 minus them); and an Earth Golem that still finishes training
  /// while the player has 6 golems is refunded and removed.</para>
  /// </summary>
  internal static class GolemCap
  {
    private const int Cap = 6;
    private static readonly int Earth = FourCC("n096");
    private static readonly int Crystal = FourCC("n0AD");
    private static readonly int HardCrystal = FourCC("R045");
    private static bool _started;

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      AiApi.Every("golem cap", 1f, Tick);
      var t = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(t, Player(i), EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      }

      TriggerAddAction(t, () => AiApi.Safe("golem cap train", OnTrained));
    }

    private static bool Crystallised(player p) => GetPlayerTechCount(p, HardCrystal, true) > 0;

    private static int Golems(player p, unit except)
    {
      var n = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var type = GetUnitTypeId(u);
        if (u != except && (type == Earth || type == Crystal) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          n++;
        }
      }

      DestroyGroup(g);
      return n;
    }

    private static void Tick()
    {
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var faction = p.GetPlayerData().Faction;
        if (faction == null || !Crystallised(p))
        {
          continue;
        }

        var own = faction.GetObjectLimit(Earth);
        if (own <= 0)
        {
          continue; // the usual case after the quest: no Earth Golems to train at all
        }

        var free = Cap - Golems(p, null) + GetPlayerUnitTypeCount(p, Earth); // Earth Golems count against their own limit
        var allowed = System.Math.Max(0, System.Math.Min(own, free));
        if (GetPlayerTechMaxAllowed(p, Earth) != allowed)
        {
          SetPlayerTechMaxAllowed(p, Earth, allowed);
        }
      }
    }

    private static void OnTrained()
    {
      var u = GetTrainedUnit();
      var p = GetOwningPlayer(u);
      if (GetUnitTypeId(u) != Earth || !Crystallised(p) || Golems(p, u) < Cap)
      {
        return;
      }

      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + GetUnitGoldCost(Earth));
      SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER,
        GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) + GetUnitWoodCost(Earth));
      DisplayTextToPlayer(p, 0, 0, "|cffffcc00Golems:|r Dalaran's crystal can hold no more than 6 golems -- refunded.");
      RemoveUnit(u);
    }
  }
}
