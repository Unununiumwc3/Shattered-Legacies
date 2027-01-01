using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.DarkIron;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot
{
  // 0.89.0 / 0.89.2: Brann's diplomacy table.
  // Only Diplomacy.Refresh() ever sets alliances for Brann's slot.
  // E4/E5: sworn to SwornTeam (not one player); copies relations of the team (including Great Alliance truce),
  // and hooks PlayerJoinedTeam so ALLIANCE_SHARED_XP never leaks when Brann or teammates join a team.
  internal static class Diplomacy
  {
    internal const int RelHostile = 0;
    internal const int RelPassport = 1;      // passive both ways, no vision, no shared XP
    internal const int RelAllyNoVision = 2;  // passive + help + shared spells, NO vision, NO shared XP
    internal const int RelSwornAlly = 3;     // full ally with shared vision (NO shared XP, NO shared control)

    private static bool _listening;

    internal static void Setup()
    {
      if (!_listening)
      {
        _listening = true;
        for (var i = 0; i < 24; i++)
        {
          Player(i).GetPlayerData().PlayerJoinedTeam += _ =>
          {
            if (AdventurerState.Active)
            {
              AdventurerUtil.Defer("brann team diplo", Refresh);
            }
          };
        }
      }

      Refresh();
      AiApi.Every("brann diplomacy", 5f, Refresh);
    }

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

      if (!IsSworn)
      {
        return Alignment.IsEvil(p);
      }

      if (IsOnHisSide(p))
      {
        return false;
      }

      // Allies of Brann's sworn team (e.g. truce counterpart) do not hunt him
      return !IsAlliedWithSwornTeam(p);
    }

    // the good side of the map, whatever Brann is (warnings, Oath eligibility)
    internal static bool IsGoodSide(player p) => IsPlaying(p) && !Alignment.IsEvil(p);

    internal static bool IsSworn =>
      AdventurerState.Standing != AdventurerState.StandingNeutral && AdventurerState.SwornTeam != null;

    internal static bool IsOnHisSide(player p)
    {
      if (p == null || AdventurerState.SwornTeam == null)
      {
        return false;
      }

      return p.GetPlayerData().Team == AdventurerState.SwornTeam;
    }

    private static bool IsAlliedWithSwornTeam(player other)
    {
      var rep = FindSwornRepresentative();
      return rep != null && other != null && GetPlayerAlliance(rep, other, ALLIANCE_PASSIVE);
    }

    private static player FindSwornRepresentative()
    {
      var team = AdventurerState.SwornTeam;
      if (team == null)
      {
        return null;
      }

      for (var i = 0; i < 24; i++)
      {
        if (i == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var q = Player(i);
        if (IsPlaying(q) && q.GetPlayerData().Team == team)
        {
          return q;
        }
      }

      return null;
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

    // Pure rule function so headless tests can assert every diplomacy cell directly (E5).
    internal static int ComputeRelation(int standing, bool hasSwornTeam, bool sameTeamAsSworn,
      bool alliedWithSwornTeam, bool isIronforge, bool mayHire, bool hunts, bool hostileOverride)
    {
      if (standing != AdventurerState.StandingNeutral && hasSwornTeam)
      {
        if (sameTeamAsSworn)
        {
          return RelSwornAlly;
        }

        return alliedWithSwornTeam ? RelAllyNoVision : RelHostile;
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

      var swornTeam = AdventurerState.SwornTeam;
      var rep = swornTeam != null ? FindSwornRepresentative() : null;

      for (var pid = 0; pid < 24; pid++)
      {
        if (pid == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var other = Player(pid);
        var otherTeam = other.GetPlayerData().Team;
        var sameTeam = swornTeam != null && otherTeam == swornTeam;
        var alliedWithTeam = rep != null && GetPlayerAlliance(rep, other, ALLIANCE_PASSIVE);
        var rel = ComputeRelation(
          AdventurerState.Standing,
          swornTeam != null,
          sameTeam,
          alliedWithTeam,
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
      var mutualVision = rel == RelSwornAlly;
      // 0.89.5: One-way allied vision -- Brann sees all friendly/allied factions' vision (Passport, Ironforge, Sworn)
      // so he knows what is happening on the map, while non-sworn allies do NOT see Brann's vision (no spying).
      var allyToBrannVision = rel != RelHostile;

      // Never set SharedExperience or SharedControl for Brann
      SetBoth(brann, other, ALLIANCE_PASSIVE, passive);
      SetBoth(brann, other, ALLIANCE_HELP_REQUEST, helpAndSpells);
      SetBoth(brann, other, ALLIANCE_HELP_RESPONSE, helpAndSpells);
      SetBoth(brann, other, ALLIANCE_SHARED_SPELLS, helpAndSpells);
      SetPlayerAlliance(other, brann, ALLIANCE_SHARED_VISION, allyToBrannVision);
      SetPlayerAlliance(brann, other, ALLIANCE_SHARED_VISION, mutualVision);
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
