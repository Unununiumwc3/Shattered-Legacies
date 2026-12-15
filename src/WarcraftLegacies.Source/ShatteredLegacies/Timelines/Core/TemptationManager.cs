using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.OrcishHorde.Quests;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Quelthalas;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.84.0 (N67/N68/N69): Burning Legion's single Temptation slot (directed by immovable Kil'jaeden on Argus) +
  // the Horde temptation chain (D18 Orcs -> D19 Tauren & D20 Trolls) + D21 Forsaken coup + D22 Scarlet Balnazzar.
  // - Legion pays 500g up front per offer; target has 90s to Accept or Refuse on its Hourglass (timeout = Refuse).
  // - Targets become eligible when alive, free (Forsaken after Free Will, Scarlet unconquered), and weakened
  //   (lost >= 1 CP from peak or capital/major structure attacked recently).
  // - If Sunfury completes "The Deceiver" (N73), immovable Argus Kil'jaeden vanishes and closes Legion's slot forever.
  // - Note (D18): Thrall's fate (leaves for Tauren vs removed) is intentionally left out per user instruction (TODO.md).
  internal static class TemptationManager
  {
    internal const float ArgusKilX = 19208f;
    internal const float ArgusKilY = -30842f;
    private const float DecisionSeconds = 90f;
    private const int OfferGoldCost = 500;

    internal static bool OrcsJoinedLegion;
    internal static bool TaurenJoinedNightElves;
    internal static bool TrollsJoinedOldGods;
    internal static bool ForsakenJoinedLegion;

    private static unit _argusKil;
    private static bool _kiljaedenLost;
    private static bool _slotPending;
    private static player _slotRecruit;
    private static string _slotRecruitFaction;

    private static readonly int[] PeakCps = new int[24];
    private static readonly float[] CapitalAttackedUntil = new float[24];
    private static float _clock;

    // 0 = D18 Orcs, 1 = D19 Tauren, 2 = D20 Trolls, 3 = D21 Forsaken, 4 = D22 Scarlet
    private static readonly bool[] Opened = new bool[5];
    private static readonly bool[] Resolved = new bool[5];
    private static readonly player[] PendingTarget = new player[5];
    private static readonly timer[] DecisionTimers = new timer[5];
    private static readonly timerdialog[] DecisionDialogs = new timerdialog[5];

    internal static void Setup()
    {
      SunfuryKiljaedenGuard.OnKiljaedenSummoned(OnKiljaedenLost);

      var t = CreateTimer();
      TimerStart(t, 2f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("temptation setup", Init);
      });
    }

    private static void Init()
    {
      // Hide all temptation offers and Accept/Refuse buttons until explicitly unlocked.
      for (var pid = 0; pid < 24; pid++)
      {
        var p = Player(pid);
        for (var i = 0; i < HourglassData.TemptResearches.Length; i++)
        {
          SetPlayerTechMaxAllowed(p, HourglassData.TemptResearches[i], 0);
        }
      }

      if (FactionManager.TryGetFactionByName("Legion", out var legion) && legion.Player != null)
      {
        _argusKil = CreateUnit(legion.Player, Objects084.ArgusKiljaeden, ArgusKilX, ArgusKilY, 270f);
        SetUnitInvulnerable(_argusKil, true);
      }

      // Listen for capital / stronghold attacks to detect weakened targets.
      var atk = CreateTrigger();
      for (var pid = 0; pid < 24; pid++)
      {
        TriggerRegisterPlayerUnitEvent(atk, Player(pid), EVENT_PLAYER_UNIT_ATTACKED, null);
      }

      TriggerAddAction(atk, () =>
      {
        var victim = GetTriggerUnit();
        if (victim == null || !IsUnitType(victim, UNIT_TYPE_STRUCTURE))
        {
          return;
        }

        if (GetUnitState(victim, UNIT_STATE_MAX_LIFE) < 2000f)
        {
          return;
        }

        var pid = GetPlayerId(GetOwningPlayer(victim));
        if (pid >= 0 && pid < 24)
        {
          CapitalAttackedUntil[pid] = _clock + 120f;
        }
      });

      // Listen for Hourglass temptation research completions.
      var res = CreateTrigger();
      for (var pid = 0; pid < 24; pid++)
      {
        TriggerRegisterPlayerUnitEvent(res, Player(pid), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(res, () => AiApi.Safe("temptation research", OnResearchFinished));

      AiApi.Every("temptation tick", 5f, Tick);
    }

    internal static void OnKiljaedenLost()
    {
      if (_kiljaedenLost)
      {
        return;
      }

      _kiljaedenLost = true;
      if (_argusKil != null && GetUnitTypeId(_argusKil) != 0)
      {
        DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Demon\DarkPortal\DarkPortalTarget.mdl",
          GetUnitX(_argusKil), GetUnitY(_argusKil)));
        RemoveUnit(_argusKil);
        _argusKil = null;
      }

      if (FactionManager.TryGetFactionByName("Legion", out var legion) && legion.Player != null)
      {
        SetPlayerTechMaxAllowed(legion.Player, HourglassData.TemptOfferOrcs, 0);
        SetPlayerTechMaxAllowed(legion.Player, HourglassData.TemptOfferForsaken, 0);
        SetPlayerTechMaxAllowed(legion.Player, HourglassData.TemptOfferScarlet, 0);
      }

      RosterSwap.Announce(
        "|cffff6633Kil'jaeden answers Kael'thas' call and departs Argus!|r The Burning Legion can no longer extend temptations from afar.");
      AiApi.LogPin("Kil'jaeden departed Argus -> Legion temptation slot permanently closed");
    }

    private static bool SlotFree()
    {
      if (_kiljaedenLost || _slotPending)
      {
        return false;
      }

      if (_slotRecruit == null)
      {
        return true;
      }

      var data = _slotRecruit.GetPlayerData();
      var fac = data.Faction;
      if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated || fac.Name != _slotRecruitFaction
          || data.Team != TeamSetup.Legion)
      {
        _slotRecruit = null;
        _slotRecruitFaction = null;
        return true;
      }

      return false;
    }

    private static bool IsWeakened(player p)
    {
      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24)
      {
        return false;
      }

      var cps = p.GetPlayerData().ControlPoints.Count;
      return (PeakCps[pid] >= 2 && cps <= PeakCps[pid] - 1) || CapitalAttackedUntil[pid] > _clock;
    }

    private static player FindEligibleTarget(int index)
    {
      if (Opened[index])
      {
        return null;
      }

      for (var pid = 0; pid < 24; pid++)
      {
        var p = Player(pid);
        var data = p.GetPlayerData();
        var fac = data.Faction;
        if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated)
        {
          continue;
        }

        if (index == 0 && fac.Name == "Orcish Horde" && !Conquest.IsVassal(p) && data.Team != TeamSetup.Legion && IsWeakened(p))
        {
          return p;
        }

        if (index == 3 && fac.Name == ForsakenConfig.Name && !Conquest.IsVassal(p) && data.Team != TeamSetup.Legion
            && GetPlayerTechCount(p, ForsakenObjects.QuestFreeWill, true) > 0 && IsWeakened(p))
        {
          return p;
        }

        if (index == 4 && fac.Name == "Scarlet" && !Conquest.IsVassal(p) && data.Team != TeamSetup.Legion && IsWeakened(p))
        {
          return p;
        }
      }

      return null;
    }

    private static void Tick()
    {
      _clock += 5f;
      for (var pid = 0; pid < 24; pid++)
      {
        var p = Player(pid);
        var cps = p.GetPlayerData().ControlPoints.Count;
        if (cps > PeakCps[pid])
        {
          PeakCps[pid] = cps;
        }
      }

      if (!FactionManager.TryGetFactionByName("Legion", out var legion) || legion.Player == null
          || legion.ScoreStatus == ScoreStatus.Defeated)
      {
        return;
      }

      var lp = legion.Player;
      var free = SlotFree();
      var eligOrcs = free && FindEligibleTarget(0) != null;
      var eligForsaken = free && FindEligibleTarget(3) != null;
      var eligScarlet = free && FindEligibleTarget(4) != null;

      SyncOffer(lp, HourglassData.TemptOfferOrcs, HourglassData.TemptOfferOrcsCond, eligOrcs);
      SyncOffer(lp, HourglassData.TemptOfferForsaken, HourglassData.TemptOfferForsakenCond, eligForsaken);
      SyncOffer(lp, HourglassData.TemptOfferScarlet, HourglassData.TemptOfferScarletCond, eligScarlet);

      // Legion bot offers immediately when slot is free, target is eligible, and it has >= 500 gold.
      if (free && AiApi.IsBot(lp) && GetPlayerState(lp, PLAYER_STATE_RESOURCE_GOLD) >= OfferGoldCost)
      {
        var offerId = eligOrcs ? HourglassData.TemptOfferOrcs
          : eligForsaken ? HourglassData.TemptOfferForsaken
          : eligScarlet ? HourglassData.TemptOfferScarlet : 0;
        if (offerId != 0)
        {
          var glass = Hourglass.Get(GetPlayerId(lp));
          if (glass == null)
          {
            Hourglass.Give(lp);
            glass = Hourglass.Get(GetPlayerId(lp));
          }

          if (glass != null && GetUnitCurrentOrder(glass) == 0)
          {
            IssueImmediateOrderById(glass, offerId);
          }
        }
      }
    }

    private static void SyncOffer(player lp, int offerId, int condId, bool eligible)
    {
      SetPlayerTechMaxAllowed(lp, offerId, eligible ? 1 : 0);
      if (eligible && GetPlayerTechCount(lp, condId, true) == 0)
      {
        SetPlayerTechResearched(lp, condId, 1);
      }
    }

    private static void OnResearchFinished()
    {
      var p = GetTriggerPlayer();
      var r = GetResearched();

      if (r == HourglassData.TemptOfferOrcs)
      {
        StartLegionOffer(0, "Burning Blade Offer", HourglassData.TemptD18OrcsAccept,
          HourglassData.TemptD18OrcsRefuse, HourglassData.TemptD18OrcsCond);
      }
      else if (r == HourglassData.TemptOfferForsaken)
      {
        StartLegionOffer(3, "Varimathras' Coup", HourglassData.TemptD21ForsakenAccept,
          HourglassData.TemptD21ForsakenRefuse, HourglassData.TemptD21ForsakenCond);
      }
      else if (r == HourglassData.TemptOfferScarlet)
      {
        StartLegionOffer(4, "Balnazzar's Mask", HourglassData.TemptD22ScarletAccept,
          HourglassData.TemptD22ScarletRefuse, HourglassData.TemptD22ScarletCond);
      }
      else if (r == HourglassData.TemptD18OrcsAccept) ResolveChoice(0, p, true);
      else if (r == HourglassData.TemptD18OrcsRefuse) ResolveChoice(0, p, false);
      else if (r == HourglassData.TemptD19TaurenAccept) ResolveChoice(1, p, true);
      else if (r == HourglassData.TemptD19TaurenRefuse) ResolveChoice(1, p, false);
      else if (r == HourglassData.TemptD20TrollsAccept) ResolveChoice(2, p, true);
      else if (r == HourglassData.TemptD20TrollsRefuse) ResolveChoice(2, p, false);
      else if (r == HourglassData.TemptD21ForsakenAccept) ResolveChoice(3, p, true);
      else if (r == HourglassData.TemptD21ForsakenRefuse) ResolveChoice(3, p, false);
      else if (r == HourglassData.TemptD22ScarletAccept) ResolveChoice(4, p, true);
      else if (r == HourglassData.TemptD22ScarletRefuse) ResolveChoice(4, p, false);
    }

    private static void StartLegionOffer(int index, string title, int accId, int refId, int condId)
    {
      var target = FindEligibleTarget(index);
      if (target == null)
      {
        return;
      }

      _slotPending = true;
      OpenChoice(index, target, title, accId, refId, condId);
    }

    private static void OpenChoice(int index, player target, string title, int accId, int refId, int condId)
    {
      if (Opened[index] || target == null)
      {
        return;
      }

      Opened[index] = true;
      PendingTarget[index] = target;
      Hourglass.Give(target);
      SetPlayerTechResearched(target, condId, 1);
      SetPlayerTechMaxAllowed(target, accId, 1);
      SetPlayerTechMaxAllowed(target, refId, 1);

      var timer = CreateTimer();
      DecisionTimers[index] = timer;
      TimerStart(timer, DecisionSeconds, false, () =>
        AiApi.Safe("temptation timeout", () => ResolveChoice(index, target, false)));
      var dlg = CreateTimerDialog(timer);
      DecisionDialogs[index] = dlg;
      TimerDialogSetTitle(dlg, title);
      TimerDialogDisplay(dlg, true);

      DisplayTimedTextToPlayer(target, 0, 0, 25f,
        "|cffff6633" + title + ":|r Check your Hourglass of Fate within 90 seconds to Accept or Refuse (timeout = Refuse).");
      AiApi.LogPin("Temptation opened: " + title + " -> P" + I2S(GetPlayerId(target)));

      if (AiApi.IsBot(target))
      {
        var bt = CreateTimer();
        TimerStart(bt, 6f, false, () =>
        {
          PauseTimer(bt);
          DestroyTimer(bt);
          AiApi.Safe("temptation bot choice", () => BotDecide(index, target, accId, refId));
        });
      }
    }

    private static void BotDecide(int index, player target, int accId, int refId)
    {
      if (Resolved[index])
      {
        return;
      }

      var pid = GetPlayerId(target);
      var losing = target.GetPlayerData().ControlPoints.Count < PeakCps[pid];
      var acceptChance = losing ? 65 : 35;
      var chosen = GetRandomInt(1, 100) <= acceptChance ? accId : refId;
      var glass = Hourglass.Get(pid);
      if (glass != null)
      {
        AiApi.FreeOrder(target, glass, chosen);
      }
    }

    private static void CloseDecisionUi(int index, player p)
    {
      if (DecisionDialogs[index] != null)
      {
        TimerDialogDisplay(DecisionDialogs[index], false);
        DestroyTimerDialog(DecisionDialogs[index]);
        DecisionDialogs[index] = null;
      }

      if (DecisionTimers[index] != null)
      {
        PauseTimer(DecisionTimers[index]);
        DestroyTimer(DecisionTimers[index]);
        DecisionTimers[index] = null;
      }

      if (p == null)
      {
        return;
      }

      if (index == 0) { SetPlayerTechMaxAllowed(p, HourglassData.TemptD18OrcsAccept, 0); SetPlayerTechMaxAllowed(p, HourglassData.TemptD18OrcsRefuse, 0); }
      else if (index == 1) { SetPlayerTechMaxAllowed(p, HourglassData.TemptD19TaurenAccept, 0); SetPlayerTechMaxAllowed(p, HourglassData.TemptD19TaurenRefuse, 0); }
      else if (index == 2) { SetPlayerTechMaxAllowed(p, HourglassData.TemptD20TrollsAccept, 0); SetPlayerTechMaxAllowed(p, HourglassData.TemptD20TrollsRefuse, 0); }
      else if (index == 3) { SetPlayerTechMaxAllowed(p, HourglassData.TemptD21ForsakenAccept, 0); SetPlayerTechMaxAllowed(p, HourglassData.TemptD21ForsakenRefuse, 0); }
      else if (index == 4) { SetPlayerTechMaxAllowed(p, HourglassData.TemptD22ScarletAccept, 0); SetPlayerTechMaxAllowed(p, HourglassData.TemptD22ScarletRefuse, 0); }
    }

    private static void ResolveChoice(int index, player p, bool accepted)
    {
      if (Resolved[index])
      {
        return;
      }

      Resolved[index] = true;
      var target = p ?? PendingTarget[index];
      CloseDecisionUi(index, target);
      if (target == null)
      {
        if (index == 0 || index == 3 || index == 4) _slotPending = false;
        return;
      }

      if (index == 0)
      {
        _slotPending = false;
        if (accepted)
        {
          OrcsJoinedLegion = true;
          _slotRecruit = target;
          _slotRecruitFaction = "Orcish Horde";
          target.GetPlayerData().SetTeam(TeamSetup.Legion);
          SplitFaction.UnallyOutsideTeam(target);
          ReplaceThrallWithNeeru(target);
          RosterSwap.Announce(
            "|cffff4422The Orcish Horde drinks the fel once more!|r Thrall abandons the corrupted Horde as Neeru Fireblade claims the Burning Blade for the Legion.");
          AiApi.LogPin("D18 Orcs accepted -> Legion, Thrall replaced by Neeru Fireblade (P" + I2S(GetPlayerId(target)) + ")");
          TriggerHordeFallout();
        }
        else
        {
          RosterSwap.Announce("|cffffcc00The Orcish Horde defies Kil'jaeden's whispers!|r The Legion's temptation slot opens anew.");
          AiApi.LogPin("D18 Orcs refused -> Legion slot freed");
        }
      }
      else if (index == 1)
      {
        if (accepted)
        {
          TaurenJoinedNightElves = true;
          target.GetPlayerData().SetTeam(TeamSetup.NightElves);
          SplitFaction.UnallyOutsideTeam(target);
          RosterSwap.Announce(
            "|cff66ddaaThe Tauren Tribes heed Cenarius' call!|r Bloodhoof joins the Night Elves against the demonic Horde.");
          AiApi.LogPin("D19 Tauren accepted -> Night Elves");
        }
        else
        {
          RosterSwap.Announce("|cffffcc00The Tauren Tribes choose to stand on their own banner.|r");
        }
      }
      else if (index == 2)
      {
        if (accepted) TemptationChains.ApplyTrollAccept(target);
        else TemptationChains.ApplyTrollRefuse(target);
      }
      else if (index == 3)
      {
        _slotPending = false;
        if (accepted)
        {
          _slotRecruit = target;
          _slotRecruitFaction = ForsakenConfig.Name;
          TemptationChains.ApplyForsakenAccept(target);
        }
        else
        {
          TemptationChains.ApplyForsakenRefuse(target);
        }
      }
      else if (index == 4)
      {
        _slotPending = false;
        if (accepted)
        {
          _slotRecruit = target;
          _slotRecruitFaction = "Scarlet";
          RosterSwap.ApplyAlignment(target, true);
          RosterSwap.SyncLegend(AllLegends.Scarlet.Saiden, UNIT_H08G_GRAND_CRUSADER_SCARLET, Objects084.Balnazzar, true);
          target.GetPlayerData().SetTeam(TeamSetup.Legion);
          SplitFaction.UnallyOutsideTeam(target);
          RosterSwap.Announce(
            "|cffff4422Grand Crusader Dathrohan sheds his disguise -- Balnazzar claims the Scarlet Crusade for the Burning Legion!|r");
          AiApi.LogPin("D22 Scarlet accepted -> Balnazzar + Legion");
        }
        else
        {
          AllLegends.Scarlet.Saiden.PermanentlyKill();
          target.GetPlayerData().Faction?.SetObjectLimit(UNIT_H08G_GRAND_CRUSADER_SCARLET, 0);
          RosterSwap.Announce(
            "|cffffcc00The Scarlet Crusade unmasks and purges Saiden Dathrohan!|r The Crusade fights on free of the Legion.");
          AiApi.LogPin("D22 Scarlet refused -> Saiden permanently killed, Legion slot freed");
        }
      }
    }

    private static void ReplaceThrallWithNeeru(player target)
    {
      var fac = target.GetPlayerData().Faction;
      if (fac != null)
      {
        fac.SetObjectLimit(UNIT_OTHR_WARCHIEF_OF_THE_HORDE_ORCISH_HORDE, 0);
        fac.SetObjectLimit(Objects084.NeeruFireblade, 1);

        var worldShaman = fac.GetAllQuests().Find(q => q is QuestThrallMaelstrom);
        if (worldShaman != null && worldShaman.Progress == QuestProgress.Incomplete)
        {
          worldShaman.Progress = QuestProgress.Failed;
        }
      }

      RosterSwap.RegisterHeroSwap(target, AllLegends.Orc.Thrall,
        UNIT_OTHR_WARCHIEF_OF_THE_HORDE_ORCISH_HORDE, Objects084.NeeruFireblade);
      RosterSwap.ApplyAlignment(target, true);

      var u = AllLegends.Orc.Thrall.Unit;
      if (u != null && UnitAlive(u))
      {
        var tx = GetUnitX(u);
        var ty = GetUnitY(u);
        RosterSwap.SyncLegend(AllLegends.Orc.Thrall,
          UNIT_OTHR_WARCHIEF_OF_THE_HORDE_ORCISH_HORDE, Objects084.NeeruFireblade, true);
        DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Demon\DarkPortal\DarkPortalTarget.mdl", tx, ty));
      }
      else
      {
        AllLegends.Orc.Thrall.UnitType = Objects084.NeeruFireblade;
      }
    }

    private static void TriggerHordeFallout()
    {
      // D19: Tauren Tribes get Cenarius' Call to join the Night Elves
      if (FactionManager.TryGetFactionByName("Tauren Tribes", out var tauren) && tauren.Player != null
          && tauren.ScoreStatus != ScoreStatus.Defeated)
      {
        OpenChoice(1, tauren.Player, "Cenarius' Call",
          HourglassData.TemptD19TaurenAccept, HourglassData.TemptD19TaurenRefuse, HourglassData.TemptD19TaurenCond);
      }

      // D20: Trolls get N'Zoth's Call (Zul + Old Gods + Hakkar vs Vol'jin Warchief)
      for (var pid = 0; pid < 24; pid++)
      {
        var p = Player(pid);
        var fac = p.GetPlayerData().Faction;
        if (fac != null && fac.ScoreStatus != ScoreStatus.Defeated
            && (fac.Name == ZandalariFaction.FactionName || fac.Name == ZandalariFaction.ZandalariName
                || fac.Name == ZandalariFaction.EmpireName))
        {
          OpenChoice(2, p, "N'Zoth's Call",
            HourglassData.TemptD20TrollsAccept, HourglassData.TemptD20TrollsRefuse, HourglassData.TemptD20TrollsCond);
          break;
        }
      }
    }
  }
}
