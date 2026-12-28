using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.DarkIron;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot
{
  // 0.89.0: Brann's diplomacy table.
  // Only Diplomacy.Refresh() ever sets alliances for Brann's slot.
  // All Brann code asks MayHire(p) and Hunts(p) instead of querying Alignment.IsEvil directly (X5).
  internal static class Diplomacy
  {
    internal const int RelHostile = 0;
    internal const int RelPassport = 1;      // passive both ways, no vision, no shared XP
    internal const int RelAllyNoVision = 2;  // passive + help + shared spells, NO vision, NO shared XP
    internal const int RelSwornAlly = 3;     // full ally with shared vision (after PickASide / Undead)

    internal static void Setup()
    {
      Refresh();
      AiApi.Every("brann diplomacy", 5f, Refresh);
    }

    // X5: factions that may hire Brann (neutral-rework ready). 0.89.1: neutral Brann works for the good side; once he is
    // sworn to somebody (undead, or his choice at the end) he works for that player's team and is hunted by all others.
    internal static bool MayHire(player p)
    {
      if (!IsPlaying(p))
      {
        return false;
      }

      return IsSworn ? IsOnHisSide(p) : !Alignment.IsEvil(p);
    }

    internal static bool Hunts(player p)
    {
      if (!IsPlaying(p))
      {
        return false;
      }

      return IsSworn ? !IsOnHisSide(p) : Alignment.IsEvil(p);
    }

    // the good side of the map, whatever Brann is (warnings about bosses and insurgencies)
    internal static bool IsGoodSide(player p) => IsPlaying(p) && !Alignment.IsEvil(p);

    private static bool IsSworn => AdventurerState.Standing != AdventurerState.StandingNeutral && AdventurerState.SideSlot >= 0;

    private static bool IsOnHisSide(player p)
    {
      if (GetPlayerId(p) == AdventurerState.SideSlot)
      {
        return true;
      }

      var team = Player(AdventurerState.SideSlot).GetPlayerData().Team;
      return team != null && p.GetPlayerData().Team == team;
    }

    private static bool IsPlaying(player p)
    {
      if (p == null)
      {
        return false;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24 || pid == AdventurerConfig.BrannSlot)
      {
        return false;
      }

      var fac = p.GetPlayerData().Faction;
      return fac != null && fac.ScoreStatus != ScoreStatus.Defeated;
    }

    internal static bool IsIronforgeAlive(player p)
    {
      var fac = p?.GetPlayerData().Faction;
      return fac != null && fac.Name == "Ironforge" && fac.Name != DarkIronFaction.FactionName
             && fac.ScoreStatus != ScoreStatus.Defeated;
    }

    // Pure rule function so headless tests can assert every diplomacy cell directly.
    internal static int ComputeRelation(int standing, int sideSlot, int targetPid, bool sameTeamAsSide,
      bool isIronforge, bool mayHire, bool hunts, bool hostileOverride)
    {
      if (standing != AdventurerState.StandingNeutral && sideSlot >= 0)
      {
        return targetPid == sideSlot || sameTeamAsSide ? RelSwornAlly : RelHostile;
      }

      if (hostileOverride || hunts)
      {
        return RelHostile;
      }

      if (isIronforge)
      {
        return RelAllyNoVision;
      }

      return mayHire ? RelPassport : RelHostile;
    }

    internal static void Refresh()
    {
      var brann = AdventurerState.Owner;
      if (!AdventurerState.Active || brann == null)
      {
        return;
      }

      var sideTeam = AdventurerState.SideSlot >= 0
        ? Player(AdventurerState.SideSlot).GetPlayerData().Team
        : null;

      for (var pid = 0; pid < 24; pid++)
      {
        if (pid == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var other = Player(pid);
        var otherTeam = other.GetPlayerData().Team;
        var sameTeamAsSide = sideTeam != null && otherTeam == sideTeam;
        var rel = ComputeRelation(
          AdventurerState.Standing,
          AdventurerState.SideSlot,
          pid,
          sameTeamAsSide,
          IsIronforgeAlive(other),
          MayHire(other),
          Hunts(other),
          AdventurerState.HostileTo[pid]);

        ApplyRelation(brann, other, rel);
      }

      // Always hostile to Neutral Hostile
      ApplyRelation(brann, Player(PLAYER_NEUTRAL_AGGRESSIVE), RelHostile);
    }

    private static void ApplyRelation(player brann, player other, int rel)
    {
      var passive = rel != RelHostile;
      var helpAndSpells = rel == RelAllyNoVision || rel == RelSwornAlly;
      var vision = rel == RelSwornAlly;

      // Never set SharedExperience for Brann
      SetBoth(brann, other, ALLIANCE_PASSIVE, passive);
      SetBoth(brann, other, ALLIANCE_HELP_REQUEST, helpAndSpells);
      SetBoth(brann, other, ALLIANCE_HELP_RESPONSE, helpAndSpells);
      SetBoth(brann, other, ALLIANCE_SHARED_SPELLS, helpAndSpells);
      SetBoth(brann, other, ALLIANCE_SHARED_VISION, vision);
      SetBoth(brann, other, ALLIANCE_SHARED_XP, false);
      SetBoth(brann, other, ALLIANCE_SHARED_CONTROL, false);
      SetBoth(brann, other, ALLIANCE_SHARED_ADVANCED_CONTROL, false);
    }

    private static void SetBoth(player a, player b, alliancetype flag, bool on)
    {
      SetPlayerAlliance(a, b, flag, on);
      SetPlayerAlliance(b, a, flag, on);
    }
  }
}
