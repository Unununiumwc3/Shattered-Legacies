using System.Collections.Generic;
using MacroTools.Artifacts;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;
using WCSharp.Api.Enums;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg
{
  // 0.83.0 (N18): Xavius moved to Satyrnaar (Legion / Black Empire). When the Druids fall, the Claw of Ursoc drops on
  // open ground near Nordrassil (-10200, 10800) so any hero can claim it, and the Furbolg fallback joins the conqueror
  // directly (still following whoever picks up the Claw thereafter). The Claw's holder bonus stays in FurbolgFallback.Crafts.
  internal static class FurbolgClaw
  {
    internal const float DropX = -10200f;
    internal const float DropY = 10800f;

    private static Artifact _claw;

    // 0.83.0 (N37): exposed for QuestGrizzlemaw (carrier brings the Claw to the Great Stump)
    internal static unit ClawCarrier
    {
      get
      {
        var u = _claw?.OwningUnit;
        return u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f ? u : null;
      }
    }

    internal static void Start(player p, player conqueror)
    {
      var it = CreateItem(Objects088.ClawOfUrsoc, DropX, DropY);
      _claw = new Artifact(it);
      ArtifactManager.Register(_claw);
      // Join LastConqueror.Of("Druids") directly; once anyone picks up the Claw, its carrier becomes their master
      Conquest.Register(p, _ => Holder(), conqueror);
      PingMinimap(DropX, DropY, 5f);
      AiApi.LogPin("Furbolgs: Claw of Ursoc dropped near Nordrassil (conqueror "
                   + (conqueror != null ? "P" + I2S(GetPlayerId(conqueror)) : "none") + ")");
    }

    // whoever carries the Claw (a living unit of a regular player), or null
    private static player Holder()
    {
      var u = ClawCarrier;
      if (u == null)
      {
        return null;
      }

      var owner = GetOwningPlayer(u);
      return GetPlayerId(owner) < 24 ? owner : null;
    }

    internal const int NoBonus = 0;
    internal const int Blessing = 1;
    internal const int Corruption = 2;
    internal const int Haste = 3;
    private static readonly Dictionary<unit, AttackType> _attack = new();

    internal static int Bonus(player furbolgs)
    {
      var u = ClawCarrier;
      if (u == null)
      {
        return NoBonus;
      }

      var holder = GetOwningPlayer(u);
      if (holder == furbolgs)
      {
        return Blessing;
      }

      if (GetPlayerId(holder) >= 24)
      {
        return NoBonus;
      }

      var team = holder.GetPlayerData().Team;
      if (team != null && team == TeamSetup.NightElves)
      {
        return Blessing;
      }

      if (team != null && (team == TeamSetup.Legion || team == TeamSetup.OldGods))
      {
        return Corruption;
      }

      return Haste;
    }

    internal static void Apply(unit u, int bonus)
    {
      FurbolgFallback.Have(u, Objects0813.ClawUrsocsBlessingArmor, bonus == Blessing);
      FurbolgFallback.Have(u, Objects0813.ClawUrsocsBlessingRegen, bonus == Blessing);
      FurbolgFallback.Have(u, Objects0813.ClawDeadwoodCorruption, bonus == Corruption);
      FurbolgFallback.Have(u, Objects0813.ClawTribalHaste, bonus == Haste);
      var chaos = _attack.ContainsKey(u);
      if (bonus == Corruption && !chaos)
      {
        _attack[u] = u.AttackAttackType1;
        u.AttackAttackType1 = AttackType.Chaos;
      }
      else if (bonus != Corruption && chaos)
      {
        u.AttackAttackType1 = _attack[u];
        _attack.Remove(u);
      }
    }
  }
}
