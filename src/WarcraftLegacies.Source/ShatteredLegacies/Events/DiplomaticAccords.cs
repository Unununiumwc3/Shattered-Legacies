using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.FelHorde;
using WarcraftLegacies.Source.Factions.Illidari;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Quelthalas;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N22): Late-game diplomatic accords at the Hourglass of Fate (button 2,1):
  ///   - Kaldorei Accord (RZdM / RZcM): minute 50+ while !GreatAlliance.Standing; every living SouthAlliance
  ///     (Stormwind, Ironforge, Kul'tiras) and NightElves (Druids, Sentinels) member must vote.
  ///   - The Horde (RZdN / RZcN): no 50-min timer; unlocks once free Forsaken OR Sunfury ONLY (not Quel'thalas!)
  ///     exists. Eligible: Orcish Horde, Tauren Tribes, free Forsaken, Sunfury. Forms once >= 3 voted AND all living
  ///     Orcish Horde / Tauren Tribes voted; a 4th eligible voter joins the formed team.
  ///   - 2026-12-12 decision: bots ALWAYS vote as soon as eligible. Nobody leaves an accord once joined.
  /// </summary>
  internal static class DiplomaticAccords
  {
    private const float KaldoreiUnlockSeconds = 3000f; // 50 minutes

    internal static Team KaldoreiTeam;
    internal static Team HordeTeam;
    internal static bool KaldoreiFormed;
    internal static bool HordeFormed;

    private static readonly int[] _kaldoreiLimit = new int[24];
    private static readonly int[] _hordeLimit = new int[24];
    private static readonly bool[] _kaldoreiCond = new bool[24];
    private static readonly bool[] _hordeCond = new bool[24];

    internal static void Setup()
    {
      for (var i = 0; i < 24; i++)
      {
        _kaldoreiLimit[i] = -1;
        _hordeLimit[i] = -1;
      }

      AiApi.Every("diplomatic accords", 5f, Tick);
    }

    private static bool IsSouthMember(string name) =>
      name == "Stormwind" || name == "Ironforge" || name == "Kul'tiras";

    private static bool IsNightElfMember(string name) =>
      name == "Druids" || name == "Sentinels";

    private static bool IsKaldoreiEligible(player p)
    {
      if (KaldoreiFormed || GreatAlliance.Standing || DesperationAlliance.Formed || GreatAlliance.Now < KaldoreiUnlockSeconds)
      {
        return false;
      }

      var data = p.GetPlayerData();
      var fac = data.Faction;
      if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated)
      {
        return false;
      }

      return IsSouthMember(fac.Name) || IsNightElfMember(fac.Name);
    }

    private static bool IsFreeForsaken(player p)
    {
      var data = p.GetPlayerData();
      var fac = data.Faction;
      if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated || fac.Name != "Forsaken")
      {
        return false;
      }

      // Free Forsaken: no longer on the Scourge's team, not conquered, and did not join Legion via D21
      if (TemptationManager.ForsakenJoinedLegion || Conquest.IsVassal(p))
      {
        return false;
      }

      if (FactionManager.TryGetFactionByName("Scourge", out var sc) && sc.Player != null
          && sc.Player.GetPlayerData().Team == data.Team)
      {
        return false;
      }

      return true;
    }

    private const float SunfuryHordeDelaySeconds = 600f; // 0.88.1: 10-min minimum loyalty to Outland before any Horde pivot

    private static bool OutlandAlliesStanding(player sunfuryPlayer)
    {
      var team = sunfuryPlayer.GetPlayerData().Team;
      if (team == null)
      {
        return false;
      }

      for (var i = 0; i < 24; i++)
      {
        var q = Player(i);
        if (q == sunfuryPlayer)
        {
          continue;
        }

        var qd = q.GetPlayerData();
        var qf = qd.Faction;
        if (qf == null || qf.ScoreStatus == ScoreStatus.Defeated || qd.Team != team)
        {
          continue;
        }

        if ((qf is IllidariFaction || qf is FelHordeFaction) && !Conquest.IsVassal(q))
        {
          return true;
        }
      }

      return false;
    }

    // 0.88.1: Sunfury stays loyal to Outland (Illidari / Fel Horde) instead of jumping to Horde ASAP.
    // Only eligible for The Horde if unconquered, >= 10 min after arrival, and no unconquered Illidari/Fel Horde ally remains on Outland.
    private static bool IsSunfury(player p)
    {
      var fac = p.GetPlayerData().Faction;
      if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated || fac.Name != "Sunfury")
      {
        return false;
      }

      if (Conquest.IsVassal(p))
      {
        return false;
      }

      if (QuelthalasFallback.ArrivedAt >= 0f && GreatAlliance.Now < QuelthalasFallback.ArrivedAt + SunfuryHordeDelaySeconds)
      {
        return false;
      }

      return !OutlandAlliesStanding(p);
    }

    // 0.84.0 (N59/N68): Core Horde includes Trolls and excludes any faction that defected via D18/D19/D20.
    private static bool IsCoreHorde(string name)
    {
      if (name == "Orcish Horde")
      {
        return !TemptationManager.OrcsJoinedLegion;
      }

      if (name == "Tauren Tribes")
      {
        return !TemptationManager.TaurenJoinedNightElves;
      }

      if (name == ZandalariFaction.FactionName || name == ZandalariFaction.ZandalariName
          || name == ZandalariFaction.EmpireName)
      {
        return !TemptationManager.TrollsJoinedOldGods;
      }

      return false;
    }

    private static bool HordeUnlocked()
    {
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (IsFreeForsaken(p) || IsSunfury(p))
        {
          return true;
        }
      }

      return false;
    }

    private static bool IsHordeEligible(player p)
    {
      var data = p.GetPlayerData();
      var fac = data.Faction;
      if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated)
      {
        return false;
      }

      if (HordeFormed && data.Team == HordeTeam)
      {
        return false; // already in The Horde
      }

      if (!HordeUnlocked())
      {
        return false;
      }

      return IsCoreHorde(fac.Name) || IsFreeForsaken(p) || IsSunfury(p);
    }

    private static void Tick()
    {
      TickKaldorei();
      TickHorde();
    }

    private static void TickKaldorei()
    {
      var southAlive = new List<player>();
      var neAlive = new List<player>();
      var allVoted = true;

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var elig = IsKaldoreiEligible(p);
        var voted = GetPlayerTechCount(p, HourglassData.KaldoreiAccord, true) > 0;
        var want = elig || (!KaldoreiFormed && voted) ? 1 : 0;

        if (_kaldoreiLimit[i] != want)
        {
          _kaldoreiLimit[i] = want;
          SetPlayerTechMaxAllowed(p, HourglassData.KaldoreiAccord, want);
        }

        if (elig && !_kaldoreiCond[i])
        {
          _kaldoreiCond[i] = true;
          SetPlayerTechResearched(p, HourglassData.KaldoreiAccordCond, 1);
          Hourglass.Give(p);
        }

        if (!elig)
        {
          continue;
        }

        var name = p.GetPlayerData().Faction.Name;
        if (IsSouthMember(name)) southAlive.Add(p);
        else neAlive.Add(p);

        if (!voted)
        {
          allVoted = false;
          // 2026-12-12 decision: bots ALWAYS vote for accords immediately on unlock (unless -nohourglass)
          if (AiApi.IsBot(p) && AiApi.ControlsHourglass(p))
          {
            BotVote(p, HourglassData.KaldoreiAccord);
          }
        }
      }

      if (!KaldoreiFormed && allVoted && southAlive.Count > 0 && neAlive.Count > 0)
      {
        FormKaldoreiAccord(southAlive, neAlive);
      }
    }

    private static void TickHorde()
    {
      var coreAlive = new List<player>();
      var voters = new List<player>();
      var coreAllVoted = true;

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var elig = IsHordeEligible(p);
        var voted = GetPlayerTechCount(p, HourglassData.FormTheHorde, true) > 0;
        var want = elig ? 1 : 0;

        if (_hordeLimit[i] != want)
        {
          _hordeLimit[i] = want;
          SetPlayerTechMaxAllowed(p, HourglassData.FormTheHorde, want);
        }

        if (elig && !_hordeCond[i])
        {
          _hordeCond[i] = true;
          SetPlayerTechResearched(p, HourglassData.FormTheHordeCond, 1);
          Hourglass.Give(p);
        }

        if (!elig)
        {
          continue;
        }

        if (voted)
        {
          voters.Add(p);
        }
        else if (AiApi.IsBot(p) && AiApi.ControlsHourglass(p))
        {
          // 2026-12-12 decision: bots ALWAYS vote for accords immediately on unlock (unless -nohourglass)
          BotVote(p, HourglassData.FormTheHorde);
        }

        if (IsCoreHorde(p.GetPlayerData().Faction.Name))
        {
          coreAlive.Add(p);
          if (!voted)
          {
            coreAllVoted = false;
          }
        }
      }

      if (!HordeFormed)
      {
        if (coreAllVoted && voters.Count >= 3)
        {
          FormTheHorde(voters);
        }
      }
      else
      {
        // Late 4th eligible voter (e.g. Sunfury or Forsaken voting after The Horde formed) joins existing team
        for (var i = 0; i < voters.Count; i++)
        {
          JoinHordeTeam(voters[i]);
        }
      }
    }

    private static void BotVote(player p, int researchId)
    {
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass == null)
      {
        Hourglass.Give(p);
        glass = Hourglass.Get(GetPlayerId(p));
      }

      if (glass != null && GetUnitCurrentOrder(glass) == 0)
      {
        AiApi.FreeOrder(p, glass, researchId);
      }
    }

    private static void FormKaldoreiAccord(List<player> south, List<player> ne)
    {
      KaldoreiFormed = true;
      KaldoreiTeam = new Team("Kaldorei Accord");
      FactionManager.Register(KaldoreiTeam);

      var brannFollows = Adventurer.AdventurerState.Active && Adventurer.AdventurerState.SwornTeam != null
                         && (Adventurer.AdventurerState.SwornTeam == TeamSetup.SouthAlliance
                             || Adventurer.AdventurerState.SwornTeam == TeamSetup.NightElves);

      for (var i = 0; i < south.Count; i++)
      {
        south[i].GetPlayerData().SetTeam(KaldoreiTeam);
        SplitFaction.UnallyOutsideTeam(south[i]);
      }

      for (var i = 0; i < ne.Count; i++)
      {
        ne[i].GetPlayerData().SetTeam(KaldoreiTeam);
        SplitFaction.UnallyOutsideTeam(ne[i]);
      }

      if (brannFollows && Adventurer.AdventurerState.Owner != null)
      {
        Adventurer.AdventurerState.Owner.GetPlayerData().SetTeam(KaldoreiTeam);
        Adventurer.AdventurerState.SwornTeam = KaldoreiTeam;
        Adventurer.AdventurerState.SwornTeamName = KaldoreiTeam.Name;
        SplitFaction.UnallyOutsideTeam(Adventurer.AdventurerState.Owner);
        Adventurer.Slot.Diplomacy.Refresh();
      }

      for (var i = 0; i < 24; i++)
      {
        SetPlayerTechMaxAllowed(Player(i), HourglassData.KaldoreiAccord, 0);
      }

      RosterSwap.Announce(
        "|cff55ccffThe Kaldorei Accord is forged!|r The kingdoms of the South Alliance and the Night Elves unite as one team.");

      AiApi.LogPin("DiplomaticAccords: Kaldorei Accord formed (" + I2S(south.Count + ne.Count) + " factions)");
    }

    private static void FormTheHorde(List<player> voters)
    {
      HordeFormed = true;
      HordeTeam = new Team("The Horde");
      FactionManager.Register(HordeTeam);

      var brannOldTeam = Adventurer.AdventurerState.Active ? Adventurer.AdventurerState.SwornTeam : null;
      var brannFollows = false;
      for (var i = 0; i < voters.Count; i++)
      {
        if (brannOldTeam != null && voters[i].GetPlayerData().Team == brannOldTeam)
        {
          brannFollows = true;
        }

        JoinHordeTeam(voters[i]);
      }

      if (brannFollows && Adventurer.AdventurerState.Owner != null)
      {
        Adventurer.AdventurerState.Owner.GetPlayerData().SetTeam(HordeTeam);
        Adventurer.AdventurerState.SwornTeam = HordeTeam;
        Adventurer.AdventurerState.SwornTeamName = HordeTeam.Name;
        SplitFaction.UnallyOutsideTeam(Adventurer.AdventurerState.Owner);
        Adventurer.Slot.Diplomacy.Refresh();
      }

      RosterSwap.Announce(
        "|cffff4444THE HORDE IS FORMED!|r Under one banner, the peoples of the Horde unite across Azeroth and Outland.");

      AiApi.LogPin("DiplomaticAccords: The Horde formed (" + I2S(voters.Count) + " factions)");
    }

    private static void JoinHordeTeam(player p)
    {
      // Release conquest seat on Sunfury / Forsaken if they were a vassal so Conquest does not pull them back out
      Conquest.Release(p);
      p.GetPlayerData().SetTeam(HordeTeam);
      SplitFaction.UnallyOutsideTeam(p);
      SetPlayerTechMaxAllowed(p, HourglassData.FormTheHorde, 0);
      var facName = p.GetPlayerData().Faction?.Name ?? GetPlayerName(p);
      AiApi.LogPin("DiplomaticAccords: " + facName + " joined The Horde");
    }
  }
}
