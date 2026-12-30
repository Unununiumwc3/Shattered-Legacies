using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias
{
  /// <summary>
  /// 0.81.4 (C3, maintainer): Plunder, the Brotherhood's own ability (content_0814.py: a passive with an icon on every
  /// Defias unit and hero; it replaces WC3's Pillage). Half the damage a carrier deals to an enemy BUILDING and a tenth
  /// of the damage it deals to an enemy UNIT becomes the owner's gold. "The Stonemasons' Due" counts every coin of it
  /// (Plundered). Before 0.81.4 WC3's Pillage paid for buildings only, and the quest guessed its sum from the damage.
  /// </summary>
  internal static class DefiasPlunder
  {
    private const float BuildingShare = 0.5f;
    private const float UnitShare = 0.1f;
    private static bool _started;
    private static readonly float[] Carry = new float[28];

    internal sealed class PlunderEvent
    {
      internal int PlayerId;
      internal int Gold;
    }

    /// <summary>Gold plundered (payload class avoids CSharp.lua Func&lt;int&gt; delegate prefix collision).</summary>
    internal static event System.Action<PlunderEvent> Plundered;

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      var t = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(t, Player(i), EVENT_PLAYER_UNIT_DAMAGED, null);
      }

      TriggerAddAction(t, () => AiApi.Safe("defias plunder", OnDamage));
    }

    private static void OnDamage()
    {
      var src = GetEventDamageSource();
      var target = BlzGetEventDamageTarget();
      if (src == null || target == null || GetUnitAbilityLevel(src, Objects0814.Plunder) <= 0)
      {
        return;
      }

      var p = GetOwningPlayer(src);
      var id = GetPlayerId(p);
      var dmg = GetEventDamage();
      if (id >= 24 || dmg <= 0f || !IsUnitEnemy(target, p) || IsUnitType(target, UNIT_TYPE_SUMMONED))
      {
        return;
      }

      var share = IsUnitType(target, UNIT_TYPE_STRUCTURE) ? BuildingShare : UnitShare;
      var gain = dmg * share;
      Carry[id] = Carry[id] + gain;
      var whole = R2I(Carry[id]);
      if (whole <= 0)
      {
        return;
      }

      Carry[id] -= whole;
      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + whole);
      Plundered?.Invoke(new PlunderEvent { PlayerId = id, Gold = whole });
    }
  }
}
