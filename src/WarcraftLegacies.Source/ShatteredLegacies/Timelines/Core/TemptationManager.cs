using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.OrcishHorde.Quests;
using WarcraftLegacies.Source.Factions.ScarletCrusade;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Quelthalas;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.84.0 (N67/N68/N69): Burning Legion's single Temptation slot (directed by immovable Kil'jaeden on Argus) +
  // the Horde temptation chain (D18 Orcs -> D19 Tauren & D20 Trolls) + D21 Forsaken coup + D22 Scarlet Balnazzar.
  // - Legion pays 500g up front per offer; target has 90s to Accept or Refuse on its Hourglass (timeout = Refuse).
  // - 0.89.5: Replaced generic IsWeakened with concrete per-faction triggers (each faction can only be tempted once):
  //     * Orcs (D18): once they cut down the Ashenvale forest line (ForestLine.GapCut).
  //     * Forsaken (D21): once free (QuestFreeWill) AND controlling Undercity (Undercity open + Undercity CP owned).
  //     * Scarlet Crusade / Saidan (D22): once Tyr's Hand has fallen (citadel dead/enemy or Tyr's Hand CP enemy).
  // - If Sunfury completes "The Deceiver" (N73), immovable Argus Kil'jaeden vanishes and closes Legion's slot forever.
  // - D18 accepted: Thrall is replaced by Neeru Fireblade (OZa3) for good (ReplaceThrallWithNeeru).
  // - 0.85.0: D22 matched the faction name "Scarlet" (it is "Scarlet Crusade"), so Balnazzar's Mask never opened.
  // - Testing: "-testtempt" (Testing/TemptationTest.cs) forces the offers, choices and Kil'jaeden's departure.
  internal static class TemptationManager
  {
    // 0.85.3 (maintainer): beside the Legion Stronghold CP (19904, -24000) -- was 19208, -30842
    internal const float ArgusKilX = 20300f;
    internal const float ArgusKilY = -24000f;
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
    private static readonly float[] SwapGraceUntil = new float[24]; // brief settle window on faction swap
    private static readonly bool[] DebugUnlocked = new bool[5];
    private static bool _tyrsHandSeen;
    private static bool _tyrsHandFell;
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
        // 0.85.3: the offers live on the Hourglass -- the Legion gets one even without a turning point of its own
        Hourglass.Give(legion.Player);
      }

      // Reset peak CP history & grant a brief settle window on faction swap.
      PlayerData.FactionChange += e =>
      {
        var pid = e.Player != null ? GetPlayerId(e.Player) : -1;
        if (pid >= 0 && pid < 24)
        {
          PeakCps[pid] = 0;
          SwapGraceUntil[pid] = _clock + 15f;
        }
      };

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

    private static void UpdateTyrsHandStatus()
    {
      var leg = AllLegends.Lordaeron.TyrsHand;
      var u = leg?.Unit;
      if (u == null)
      {
        return;
      }

      var alive = GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;
      var owner = GetOwningPlayer(u);
      var oid = owner != null ? GetPlayerId(owner) : 27;
      if (alive && oid < 24 && !IsPlayerEnemy(owner, Player(9)))
      {
        _tyrsHandSeen = true;
        return;
      }

      if (_tyrsHandSeen && (!alive || (oid < 24 && IsPlayerEnemy(owner, Player(9)))))
      {
        _tyrsHandFell = true;
      }
    }

    private static bool ControlsUndercity(player p)
    {
      if (ForsakenUndercity.Square == null || !ForsakenUndercity.Square.IsOpen)
      {
        return false;
      }

      var cp = AiApi.SafeCp(DungeonObjects.Undercity);
      return cp != null && cp.Unit != null && GetOwningPlayer(cp.Unit) == p;
    }

    private static bool HasTyrsHandFallen(player scarletPlayer)
    {
      var pid = GetPlayerId(scarletPlayer);
      if (pid < 0 || pid >= 24 || _clock < SwapGraceUntil[pid])
      {
        return false;
      }

      if (_tyrsHandFell)
      {
        return true;
      }

      var u = AllLegends.Lordaeron.TyrsHand?.Unit;
      if (u != null && _tyrsHandSeen)
      {
        var alive = GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;
        if (!alive)
        {
          return true;
        }

        var owner = GetOwningPlayer(u);
        if (owner != null && GetPlayerId(owner) < 24 && IsPlayerEnemy(owner, scarletPlayer))
        {
          return true;
        }
      }

      var cp = AiApi.SafeCp(UNIT_N02W_TYR_S_HAND);
      if (cp != null && cp.Unit != null)
      {
        var cpOwn = GetOwningPlayer(cp.Unit);
        if (cpOwn != null && GetPlayerId(cpOwn) < 24 && IsPlayerEnemy(cpOwn, scarletPlayer))
        {
          return true;
        }
      }

      return false;
    }

    private static bool ConditionMet(int index, player p)
    {
      if (DebugUnlocked[index])
      {
        return true;
      }

      if (index == 0)
      {
        return ForestLine.GapCut;
      }

      if (index == 3)
      {
        return ControlsUndercity(p);
      }

      if (index == 4)
      {
        return HasTyrsHandFallen(p);
      }

      return false;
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

        if (index == 0 && fac.Name == "Orcish Horde" && !Conquest.IsVassal(p) && data.Team != TeamSetup.Legion
            && ConditionMet(0, p))
        {
          return p;
        }

        if (index == 3 && fac.Name == ForsakenConfig.Name && !Conquest.IsVassal(p) && data.Team != TeamSetup.Legion
            && GetPlayerTechCount(p, ForsakenObjects.QuestFreeWill, true) > 0 && ConditionMet(3, p))
        {
          return p;
        }

        if (index == 4 && fac is ScarletCrusadeFaction && !Conquest.IsVassal(p) && data.Team != TeamSetup.Legion
            && ConditionMet(4, p))
        {
          return p;
        }
      }

      return null;
    }

    private static void Tick()
    {
      _clock += 5f;
      UpdateTyrsHandStatus();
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

      SyncOffer(lp, HourglassData.TemptOfferOrcs, HourglassData.TemptOfferOrcsCond, free && !Opened[0], eligOrcs);
      SyncOffer(lp, HourglassData.TemptOfferForsaken, HourglassData.TemptOfferForsakenCond, free && !Opened[3], eligForsaken);
      SyncOffer(lp, HourglassData.TemptOfferScarlet, HourglassData.TemptOfferScarletCond, free && !Opened[4], eligScarlet);

      // Legion bot offers immediately when slot is free, target is eligible, and it has >= 500 gold.
      if (free && AiApi.IsBot(lp) && AiApi.ControlsHourglass(lp) && GetPlayerState(lp, PLAYER_STATE_RESOURCE_GOLD) >= OfferGoldCost)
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

    // 0.85.3 (maintainer: "I don't see the buttons"): while the slot is free the three offers stand on the Legion's
    // Hourglass all the time -- greyed out with their requirement (the condition research, "a weakened target") until
    // a target is eligible; hidden only while an offer runs or the slot is closed.
    private static void SyncOffer(player lp, int offerId, int condId, bool slotFree, bool eligible)
    {
      SetPlayerTechMaxAllowed(lp, offerId, slotFree ? 1 : 0);
      var has = GetPlayerTechCount(lp, condId, true) > 0;
      if (eligible && !has)
      {
        SetPlayerTechResearched(lp, condId, 1);
      }
      else if (!eligible && has)
      {
        BlzDecPlayerTechResearched(lp, condId, 1); // SetPlayerTechResearched never lowers a level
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

      if (AiApi.IsBot(target) && AiApi.ControlsHourglass(target))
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
          _slotRecruitFaction = target.GetPlayerData().Faction?.Name; // 0.85.0: was "Scarlet" (faction: "Scarlet Crusade")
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

    // ---------------------------------------------------------------- 0.85.0: "-testtempt" (Testing/TemptationTest.cs)
    // Debug hooks only -- they skip the waiting (weakened target, gold, the 5 s tick) but run the same Open / Resolve
    // code as a real game, so what they show is what players get.
    internal static string[] DebugNames = { "orcs", "tauren", "trolls", "forsaken", "scarlet" };

    internal static int DebugIndex(string name)
    {
      for (var i = 0; i < DebugNames.Length; i++)
      {
        if (DebugNames[i] == name)
        {
          return i;
        }
      }

      return -1;
    }

    internal static string DebugStatus()
    {
      var text = "Temptation: Kil'jaeden " + (_kiljaedenLost ? "|cffff4444departed|r" : "on Argus")
                 + ", slot " + (_kiljaedenLost ? "closed" : _slotPending ? "|cffffcc00offer pending|r"
                   : _slotRecruit != null ? "held by P" + I2S(GetPlayerId(_slotRecruit)) + " (" + _slotRecruitFaction + ")"
                   : "|cff66ff66free|r");
      for (var i = 0; i < DebugNames.Length; i++)
      {
        var target = PendingTarget[i] ?? (i == 0 || i == 3 || i == 4 ? FindTargetIgnoringWeakness(i) : null);
        text += "\n  " + DebugNames[i] + ": " + (Resolved[i] ? "resolved" : Opened[i] ? "|cffffcc00open|r" : "closed")
                + (target != null ? " -> P" + I2S(GetPlayerId(target)) + (i == 0 || i == 3 || i == 4
                  ? (ConditionMet(i, target) ? " eligible" : " locked")
                  : "") : " (no target)");
      }

      return text + "\n  flags: orcs->Legion " + (OrcsJoinedLegion ? "yes" : "no") + ", tauren->NE "
             + (TaurenJoinedNightElves ? "yes" : "no") + ", trolls->Old Gods " + (TrollsJoinedOldGods ? "yes" : "no")
             + ", Hakkar " + (TemptationChains.HakkarSummoned ? "summoned" : "no");
    }

    // the Legion offer's target without the "weakened" test (status / weaken)
    internal static player FindTargetIgnoringWeakness(int index)
    {
      for (var pid = 0; pid < 24; pid++)
      {
        var p = Player(pid);
        var fac = p.GetPlayerData().Faction;
        if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated)
        {
          continue;
        }

        if ((index == 0 && fac.Name == "Orcish Horde") || (index == 3 && fac.Name == ForsakenConfig.Name)
            || (index == 4 && fac is ScarletCrusadeFaction))
        {
          return p;
        }
      }

      return null;
    }

    // unlocks the offer condition for testing (as if forest cut / Undercity held / Tyr's Hand fallen)
    internal static player DebugWeaken(int index)
    {
      var p = FindTargetIgnoringWeakness(index);
      if (p != null && index >= 0 && index < DebugUnlocked.Length)
      {
        DebugUnlocked[index] = true;
      }

      return p;
    }

    // the Legion research completes the offer: same path as the Hourglass button (target, 90 s timer, bot roll)
    internal static string DebugOffer(int index)
    {
      if (index != 0 && index != 3 && index != 4)
      {
        return "only orcs, forsaken and scarlet are Legion offers (tauren / trolls open with \"chain\")";
      }

      if (!SlotFree())
      {
        return "the Legion's slot is not free (see status) -- \"-testtempt reset\" clears it";
      }

      if (DebugWeaken(index) == null)
      {
        return "no living " + DebugNames[index] + " faction in this game";
      }

      var target = FindEligibleTarget(index);
      if (target == null)
      {
        return DebugNames[index] + " is not eligible: conquered, already on the Legion's team, already offered"
               + (index == 3 ? " or Free Will not researched yet" : "");
      }

      if (index == 0)
      {
        StartLegionOffer(0, "Burning Blade Offer", HourglassData.TemptD18OrcsAccept,
          HourglassData.TemptD18OrcsRefuse, HourglassData.TemptD18OrcsCond);
      }
      else if (index == 3)
      {
        StartLegionOffer(3, "Varimathras' Coup", HourglassData.TemptD21ForsakenAccept,
          HourglassData.TemptD21ForsakenRefuse, HourglassData.TemptD21ForsakenCond);
      }
      else
      {
        StartLegionOffer(4, "Balnazzar's Mask", HourglassData.TemptD22ScarletAccept,
          HourglassData.TemptD22ScarletRefuse, HourglassData.TemptD22ScarletCond);
      }

      return "offer opened for P" + I2S(GetPlayerId(target)) + " (90 s, a bot target rolls after 6 s)";
    }

    // opens D19 + D20 without the orcs accepting (TriggerHordeFallout)
    internal static void DebugOpenHordeChain() => TriggerHordeFallout();

    // answers an open choice as if the target clicked Accept / Refuse on its Hourglass
    internal static string DebugResolve(int index, bool accept)
    {
      if (!Opened[index] || Resolved[index])
      {
        return DebugNames[index] + " has no open choice (offer it first, or \"chain\" for tauren / trolls)";
      }

      ResolveChoice(index, PendingTarget[index], accept);
      return DebugNames[index] + (accept ? " accepted" : " refused");
    }

    // forgets the offers' state (not their effects: teams, heroes and exiles stay) so a session can test again
    internal static void DebugReset()
    {
      for (var i = 0; i < DebugNames.Length; i++)
      {
        CloseDecisionUi(i, PendingTarget[i]);
        Opened[i] = false;
        Resolved[i] = false;
        DebugUnlocked[i] = false;
        PendingTarget[i] = null;
      }

      _slotPending = false;
      _slotRecruit = null;
      _slotRecruitFaction = null;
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
