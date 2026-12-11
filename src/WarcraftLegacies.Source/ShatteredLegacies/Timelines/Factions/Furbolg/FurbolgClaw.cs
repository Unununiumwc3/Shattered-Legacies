using System.Collections.Generic;
using MacroTools.Artifacts;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;
using WCSharp.Api.Enums;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg
{
  // 0.88.0 (maintainer): XAVIUS, PEROTH'ARN AND THE CLAW OF URSOC. When the Druids fall, the satyrs come out of the
  // Nightmare with the furbolgs: Xavius (demi-hero, holds the Claw of Ursoc) and Peroth'arn (demi-hero), both the
  // Furbolgs' units in Timbermaw Hold.
  // - The Furbolgs are their OWN faction (a team of their own) while Xavius lives or while the Claw is theirs.
  // - The first time the Claw leaves them (picked up by another player's unit -- Xavius slain, or the Claw handed
  //   over), they serve the Claw's holder's team, and Xavius and Peroth'arn turn Neutral Hostile for good: the satyrs
  //   no longer rule the furbolgs (that also ends a hand-over trick). From then on the Claw is their seat: whoever
  //   carries it is their master; the Furbolgs carrying it themselves change nothing (they keep their team).
  // - Never defeated. No bot hook: bots fight the satyrs as any enemy once they are hostile.
  // 0.81.3 (maintainer): the Claw's bonus for every furbolg depends on who holds it (Bonus / Apply, from
  // FurbolgFallback's crafts loop): Xavius (the Nightmare) -> Deadwood Corruption (chaos attacks, +8 damage); a furbolg
  // or the Night Elves' team -> Ursoc's Blessing (+3 armour, +3 life regeneration); the Burning Legion's or the Old
  // Gods' team -> Deadwood Corruption; anyone else -> Tribal Haste (+10% attack speed); lying on the ground -> none.
  internal static class FurbolgClaw
  {
    private static unit _xavius;
    private static unit _perotharn;
    private static Artifact _claw;
    private static bool _lost;

    internal static void Start(player p, player conqueror)
    {
      p.GetPlayerData().Faction?.Unally(); // a team of its own
      SplitFaction.UnallyOutsideTeam(p);
      var x = FurbolgFallback.ShrineX;
      var y = FurbolgFallback.ShrineY;
      _xavius = CreateUnit(p, Objects088.Xavius, x - 256f, y - 256f, 270f);
      _perotharn = CreateUnit(p, Objects088.Perotharn, x + 256f, y - 256f, 270f);
      var it = CreateItem(Objects088.ClawOfUrsoc, x, y);
      _claw = new Artifact(it);
      ArtifactManager.Register(_claw);
      UnitAddItem(_xavius, it);
      AiApi.Every("claw of ursoc", 1f, () => Check(p));
      AiApi.LogPin("Furbolgs: Xavius holds the Claw of Ursoc (conqueror "
                   + (conqueror != null ? "P" + I2S(GetPlayerId(conqueror)) : "none") + ")");
    }

    // whoever carries the Claw (a living unit), or null
    private static player Holder()
    {
      var u = _claw?.OwningUnit;
      return u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f ? GetOwningPlayer(u) : null;
    }

    private static void Check(player p)
    {
      if (_lost)
      {
        return;
      }

      var holder = Holder();
      if (holder == null || holder == p || GetPlayerId(holder) >= 24)
      {
        return; // Xavius (or another furbolg) has it, or it lies on the ground
      }

      _lost = true;
      Hostile(_xavius);
      Hostile(_perotharn);
      Conquest.Register(p, _ => Holder(), holder);
      var name = holder.GetPlayerData().Faction?.Name ?? GetPlayerName(holder);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20, "|cffffcc00The Claw of Ursoc is taken!|r " + name
          + " holds the furbolgs' sacred totem now -- the tribes bow to it, and the satyrs who ruled them are cast out.");
      }

      AiApi.LogPin("Furbolgs: the Claw is lost to " + name);
    }

    internal const int NoBonus = 0;
    internal const int Blessing = 1;
    internal const int Corruption = 2;
    internal const int Haste = 3;
    private static readonly Dictionary<unit, AttackType> _attack = new();

    internal static int Bonus(player furbolgs)
    {
      var u = _claw?.OwningUnit;
      if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return NoBonus;
      }

      if (u == _xavius || u == _perotharn)
      {
        return Corruption;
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

    private static void Hostile(unit u)
    {
      if (u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
      {
        SetUnitOwner(u, Player(PLAYER_NEUTRAL_AGGRESSIVE), true);
      }
    }
  }
}
