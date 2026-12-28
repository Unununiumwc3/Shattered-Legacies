using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// §4.5 The Imperial Tax of the Great Alliance (0.82.0, TODO C12).
  /// - Stormwind, Kul Tiras and Ironforge, while in the Great Alliance on their start faction, pay 10% of their CP
  ///   income per turn into a chest.
  /// - Starting at minute 5 (300 s), a convoy of 5 Pack Horses (mules) departs Stormwind every 5 minutes toward
  ///   Dalaran across the open Thandol Span.
  /// - Every 10-minute delivery window (minutes 5-15, 15-25, ...; closes just before the next window's first convoy),
  ///   at least 6 mules must reach Dalaran or the Great Alliance breaks.
  /// - Stormwind Keep (h00X) and Stormwind Castle (h06N) can train Replacement Tax Mules (nZu0, 100 gold) strictly up
  ///   to the mules still missing for the current window; a bot Stormwind uses them only to replace mules that died.
  /// - No 250-gold Tax Coin: killing a mule awards its carried gold directly to an ENEMY killer only (nothing to allies
  ///   or payers).
  /// - On break, undelivered chest gold returns to its payers and surviving mules turn back to refund their carried gold.
  /// </summary>
  internal static class GreatAllianceTaxation
  {
    private const float SwX = 9792f;
    private const float SwY = -10112f;
    private const float BridgeX = 15695f;
    private const float BridgeY = 457f;
    private const float DalaranX = 8544f;
    private const float DalaranY = 5536f;

    internal const int MulesPerConvoy = 5;
    internal const float FirstConvoySec = 300f;
    internal const float ConvoyIntervalSec = 300f;
    internal const float WindowDurationSec = 600f;
    internal const int WindowRequiredArrivals = 6;
    internal const int ReplacementMuleCost = 100;
    private const float ScheduleTickSec = 1f;
    private const float ConvoyTickSec = 1.5f;
    private const float AmbushVision = 900f;
    private const int MoveOrder = 851986; // "move"
    private const float PingEvery = 20f;
    private const int MaxAmbushPerSite = 6;

    private static readonly int ConvoyType = FourCC("nZg0");
    private static readonly int ReplacementMuleType = Objects0820.ReplacementTaxMule;
    private static readonly int StormwindKeepType = UNIT_H00X_STORMWIND_KEEP_STORMWIND_OTHER;
    private static readonly int StormwindCastleType = UNIT_H06N_CASTLE_STORMWIND_T3;
    private static readonly int BanditKnight = FourCC("nbld");
    private static readonly int Bandit = FourCC("nban");

    // 3 fixed ambush sites with 3 distinct Defias heroes (verified walkable in PathingMap.json)
    private static readonly float[] AmbushX = { 12200f, 15400f, 11182f };
    private static readonly float[] AmbushY = { -8200f, -1800f, 3366f };
    private static readonly int[] AmbushHero = { FourCC("OZg1"), FourCC("OZg2"), FourCC("OZg3") };
    private static readonly string[] AmbushName = { "Burning Steppes", "Thandol Approach", "Hillsbrad Foothills" };

    private static bool _active;
    private static bool _stopped;
    private static player _lordaeron;
    private static int _taxChest;
    private static readonly int[] _paid = new int[24];
    private static readonly int[] _lastRepCap = new int[24];

    private static float _nextConvoyAt;
    private static float _windowEndAt;
    private static bool _windowStarted;
    private static int _windowArrived;
    private static int _windowMulesLost;
    private static int _windowBotReplaced;
    private static int _replacementInQueue;

    private static AiRepeat _scheduleTask;
    private static AiRepeat _convoyTask;
    private static readonly List<unit>[] _siteUnits = { new(), new(), new() };

    private sealed class Convoy
    {
      internal readonly List<TaxHorse> Horses = new();
      internal readonly List<fogmodifier> Vision = new();
      internal float NextPing;
      internal int Arrived;
      internal int Total;
    }

    private sealed class TaxHorse
    {
      internal Convoy Convoy;
      internal unit Unit;
      internal int Gold;
      internal bool IsReplacement;
      internal bool PassedBridge;
      internal bool Done;
      internal float X;
      internal float Y;
    }

    private static readonly List<Convoy> _convoys = new();
    private static readonly Dictionary<unit, TaxHorse> _byUnit = new();

    // 0.89.0 (EV-4 The King's Coin): optional hooks for Brann's convoy contract (no effect when unset)
    internal static bool IsActiveAndStanding => _active && !_stopped && GreatAlliance.Standing;
    internal static int LastWindowArrived => _windowArrived;
    internal static int LastWindowLost => _windowMulesLost;
    internal static bool SuppressNextAmbush;
    internal static System.Action<float, float, int> OnConvoyDispatched;
    internal static System.Action<float, int, int> OnConvoyEnded;

    internal static void Activate()
    {
      if (_active)
      {
        return;
      }

      _active = true;
      for (var i = 0; i < 24; i++)
      {
        _lastRepCap[i] = -1;
        SetPlayerTechMaxAllowed(Player(i), ReplacementMuleType, 0);
        if (_lordaeron == null && Player(i).GetPlayerData().Faction?.Name == "Lordaeron")
        {
          _lordaeron = Player(i);
        }
      }

      if (_lordaeron == null)
      {
        _stopped = true;
        return;
      }

      _nextConvoyAt = FirstConvoySec;
      _windowEndAt = FirstConvoySec + WindowDurationSec;

      RegisterEvents();
      GameTimeManager.RegisterOnTurnRepeating(GameTimeManager.Turn + 1, () => AiApi.Safe("great alliance tax", OnTurn),
        1, () => !_stopped, diagnosticName: "GreatAllianceTaxation");
      _scheduleTask = AiApi.Every("tax schedule", ScheduleTickSec, TickSchedule);
      ScoreboardLines.Add(ScoreLine);
      AiApi.RegisterDebugCommand("-taxconvoy", TestConvoy);
    }

    private static void RegisterEvents()
    {
      var deathTrig = CreateTrigger();
      var trainStart = CreateTrigger();
      var trainCancel = CreateTrigger();
      var trainFinish = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        TriggerRegisterPlayerUnitEvent(deathTrig, p, EVENT_PLAYER_UNIT_DEATH, null);
        TriggerRegisterPlayerUnitEvent(trainStart, p, EVENT_PLAYER_UNIT_TRAIN_START, null);
        TriggerRegisterPlayerUnitEvent(trainCancel, p, EVENT_PLAYER_UNIT_TRAIN_CANCEL, null);
        TriggerRegisterPlayerUnitEvent(trainFinish, p, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      }

      TriggerAddAction(deathTrig, () => AiApi.Safe("tax mule death", OnUnitDeath));
      TriggerAddAction(trainStart, () => AiApi.Safe("tax rep start", OnReplacementTrainStart));
      TriggerAddAction(trainCancel, () => AiApi.Safe("tax rep cancel", OnReplacementTrainCancel));
      TriggerAddAction(trainFinish, () => AiApi.Safe("tax rep finish", OnReplacementTrainFinish));
    }

    private static string FmtClock(float sec)
    {
      var s = R2I(sec);
      if (s < 0)
      {
        s = 0;
      }

      var m = s / 60;
      var r = s - m * 60;
      return I2S(m) + ":" + (r < 10 ? "0" : "") + I2S(r);
    }

    // 0.89.2: only North and South Alliance pay it, only they read about it
    private static void ScoreLine(player reader, TrackerLines lines)
    {
      if (_stopped || !GreatAlliance.Standing || !InAlliance(reader))
      {
        return;
      }

      var now = GreatAlliance.Now;
      lines.Head("Imperial Tax");
      lines.Pair("Tax chest", I2S(_taxChest) + " gold");
      if (_windowStarted)
      {
        lines.Pair("Mules in Dalaran", I2S(_windowArrived) + " / " + I2S(WindowRequiredArrivals));
        lines.Pair("Time left for them", FmtClock(_windowEndAt - now));
      }

      lines.Pair(_windowStarted ? "Next convoy" : "First convoy", "in " + FmtClock(_nextConvoyAt - now));
    }

    private static void TestConvoy()
    {
      var sender = Sender();
      if (!GreatAlliance.Standing || sender == null || _lordaeron == null)
      {
        GreatAlliance.Tell("-taxconvoy: the Great Alliance is broken, or has no Stormwind or no receiver", 10f);
        return;
      }

      _windowStarted = true;
      Dispatch(sender, 500);
      RefreshReplacementLimits();
    }

    private static bool InAlliance(player p) => p.GetPlayerData().Team == GreatAlliance.Alliance;

    private static player Sender()
    {
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (p.GetPlayerData().Faction?.Name == "Stormwind" && InAlliance(p))
        {
          return p;
        }
      }

      return null;
    }

    private static void OnTurn()
    {
      if (_stopped || !GreatAlliance.Standing)
      {
        return;
      }

      if (!InAlliance(_lordaeron) || _lordaeron.GetPlayerData().Faction == null)
      {
        Stop();
        AiApi.LogPin("great alliance tax: ended -- the receiver (Lordaeron's player) left the Great Alliance");
        return;
      }

      if (Sender() == null)
      {
        Stop();
        GreatAlliance.Tell("|cffffcc00Stormwind has fallen -- the Imperial Tax ends.|r The northern kingdoms cut Ironforge "
                           + "and Kul Tiras some slack: they stay in the Great Alliance without paying.", 20f);
        AiApi.LogPin("great alliance tax: ended -- Stormwind fell");
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (!InAlliance(p) || !GreatAlliance.IsSouth(p.GetPlayerData().Faction?.Name))
        {
          continue;
        }

        var cpIncome = 0;
        var cps = p.GetPlayerData().ControlPoints;
        for (var c = 0; c < cps.Count; c++)
        {
          cpIncome += cps[c].Value;
        }

        var tax = R2I(cpIncome * 0.10f);
        var curGold = GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD);
        var paid = curGold >= tax ? tax : curGold;
        if (paid > 0)
        {
          SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, curGold - paid);
          _taxChest += paid;
          _paid[i] = _paid[i] + paid;
        }
      }
    }

    private static void TickSchedule()
    {
      if (_stopped || !GreatAlliance.Standing)
      {
        RefreshReplacementLimits();
        _scheduleTask?.Stop();
        return;
      }

      var now = GreatAlliance.Now;

      // Close the 10-minute delivery window strictly BEFORE the next window's first convoy leaves.
      if (_windowStarted && now >= _windowEndAt)
      {
        if (_windowArrived < WindowRequiredArrivals)
        {
          GreatAlliance.BreakByTaxFailure(_windowArrived, WindowRequiredArrivals);
          return;
        }

        GreatAlliance.Tell("|cffffcc00Imperial Tax quota met:|r " + I2S(_windowArrived) + " of "
                           + I2S(WindowRequiredArrivals) + " mules reached Dalaran. A new 10-minute delivery window begins.",
          12f);
        AiApi.LogPin("great alliance tax: window met (" + I2S(_windowArrived) + "/" + I2S(WindowRequiredArrivals) + ")");
        _windowArrived = 0;
        _windowMulesLost = 0;
        _windowBotReplaced = 0;
        _windowEndAt += WindowDurationSec;
      }

      if (now >= _nextConvoyAt)
      {
        _nextConvoyAt += ConvoyIntervalSec;
        _windowStarted = true;
        SendChest();
      }

      RefreshReplacementLimits();
      TryBotReplacement();
    }

    private static void SendChest()
    {
      var sender = Sender();
      if (sender == null)
      {
        return;
      }

      var gold = _taxChest;
      _taxChest = 0;
      for (var i = 0; i < 24; i++)
      {
        _paid[i] = 0;
      }

      Dispatch(sender, gold);
    }

    private static void Stop()
    {
      _stopped = true;
      for (var i = 0; i < 24; i++)
      {
        if (_paid[i] > 0)
        {
          var p = Player(i);
          SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + _paid[i]);
          _paid[i] = 0;
        }
      }

      _taxChest = 0;
      RefreshReplacementLimits();
    }

    internal static void OnBreak()
    {
      if (_active && !_stopped)
      {
        Stop();
      }
    }

    private static int CountInTransit(out int livingReplacements)
    {
      var inTransit = 0;
      livingReplacements = 0;
      for (var ci = 0; ci < _convoys.Count; ci++)
      {
        var horses = _convoys[ci].Horses;
        for (var hi = 0; hi < horses.Count; hi++)
        {
          var h = horses[hi];
          if (!h.Done)
          {
            inTransit++;
            if (h.IsReplacement)
            {
              livingReplacements++;
            }
          }
        }
      }

      return inTransit;
    }

    private static int MissingForWindow(out int livingReplacements)
    {
      var inTransit = CountInTransit(out livingReplacements);
      if (_stopped || !GreatAlliance.Standing || !_windowStarted)
      {
        return 0;
      }

      var missing = WindowRequiredArrivals - (_windowArrived + inTransit + _replacementInQueue);
      return missing > 0 ? missing : 0;
    }

    private static void RefreshReplacementLimits()
    {
      var sender = !_stopped && GreatAlliance.Standing ? Sender() : null;
      var missing = MissingForWindow(out var livingRep);
      for (var i = 0; i < 24; i++)
      {
        var want = sender != null && Player(i) == sender ? livingRep + _replacementInQueue + missing : 0;
        if (_lastRepCap[i] != want)
        {
          _lastRepCap[i] = want;
          SetPlayerTechMaxAllowed(Player(i), ReplacementMuleType, want);
        }
      }
    }

    private static void TryBotReplacement()
    {
      var sender = Sender();
      if (sender == null || !AiApi.IsBot(sender) || !_windowStarted)
      {
        return;
      }

      // A bot Stormwind orders replacement mules ONLY to replace mules that actually died in this window.
      if (_windowMulesLost <= _windowBotReplaced)
      {
        return;
      }

      var missing = MissingForWindow(out _);
      if (missing <= 0 || GetPlayerState(sender, PLAYER_STATE_RESOURCE_GOLD) < ReplacementMuleCost)
      {
        return;
      }

      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, sender, null);
      unit hall = null;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var tid = GetUnitTypeId(u);
        if ((tid == StormwindKeepType || tid == StormwindCastleType)
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && GetUnitCurrentOrder(u) == 0)
        {
          hall = u;
          break;
        }
      }

      DestroyGroup(g);
      if (hall != null && IssueImmediateOrderById(hall, ReplacementMuleType))
      {
        _windowBotReplaced++;
      }
    }

    private static void OnReplacementTrainStart()
    {
      if (GetTrainedUnitType() != ReplacementMuleType)
      {
        return;
      }

      _replacementInQueue++;
      RefreshReplacementLimits();
    }

    private static void OnReplacementTrainCancel()
    {
      if (GetTrainedUnitType() != ReplacementMuleType)
      {
        return;
      }

      if (_replacementInQueue > 0)
      {
        _replacementInQueue--;
      }

      RefreshReplacementLimits();
    }

    private static void OnReplacementTrainFinish()
    {
      var u = GetTrainedUnit();
      if (u == null || GetUnitTypeId(u) != ReplacementMuleType)
      {
        return;
      }

      if (_replacementInQueue > 0)
      {
        _replacementInQueue--;
      }

      if (_stopped || !GreatAlliance.Standing)
      {
        var owner = GetOwningPlayer(u);
        SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD,
          GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD) + ReplacementMuleCost);
        var rm = CreateTimer();
        TimerStart(rm, 0f, false, () =>
        {
          PauseTimer(rm);
          DestroyTimer(rm);
          if (GetUnitTypeId(u) != 0)
          {
            RemoveUnit(u);
          }
        });
        RefreshReplacementLimits();
        return;
      }

      var convoy = new Convoy { NextPing = GreatAlliance.Now + PingEvery };
      _convoys.Add(convoy);
      var horse = new TaxHorse
      {
        Convoy = convoy,
        Unit = u,
        Gold = ReplacementMuleCost,
        IsReplacement = true,
        X = GetUnitX(u),
        Y = GetUnitY(u),
      };
      convoy.Horses.Add(horse);
      _byUnit[u] = horse;
      IssuePointOrder(u, "move", BridgeX, BridgeY);
      PingMinimapEx(horse.X, horse.Y, 4f, 255, 220, 0, false);
      EnsureConvoyTick();
      RefreshReplacementLimits();
    }

    private static void Dispatch(player sender, int gold)
    {
      if (sender == null)
      {
        return;
      }

      var convoy = new Convoy { Total = MulesPerConvoy };
      _convoys.Add(convoy);
      for (var h = 0; h < MulesPerConvoy; h++)
      {
        var share = h == 0 ? gold - (gold / MulesPerConvoy) * (MulesPerConvoy - 1) : gold / MulesPerConvoy;
        var u = CreateUnit(sender, ConvoyType, SwX - 120f + 60f * h, SwY, 45f);
        IssuePointOrder(u, "move", BridgeX, BridgeY);
        var horse = new TaxHorse { Convoy = convoy, Unit = u, Gold = share, X = GetUnitX(u), Y = GetUnitY(u) };
        convoy.Horses.Add(horse);
        _byUnit[u] = horse;
      }

      // Defias ambush at 1 of 3 random sites ahead of the convoy (capped at MaxAmbushPerSite living units / site)
      var site = GetRandomInt(0, 2);
      var ax = AmbushX[site];
      var ay = AmbushY[site];
      var skipAmbush = SuppressNextAmbush;
      SuppressNextAmbush = false;
      if (!skipAmbush)
      {
        var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
        var siteList = _siteUnits[site];
        for (var i = siteList.Count - 1; i >= 0; i--)
        {
          if (GetUnitTypeId(siteList[i]) == 0 || GetUnitState(siteList[i], UNIT_STATE_LIFE) <= 0.405f)
          {
            siteList.RemoveAt(i);
          }
        }

        if (siteList.Count < MaxAmbushPerSite)
        {
          var hero = CreateUnit(hostile, AmbushHero[site], ax, ay, 225f);
          SetHeroLevel(hero, 5, false);
          siteList.Add(hero);
          for (var k = 0; k < 2 && siteList.Count < MaxAmbushPerSite; k++)
          {
            siteList.Add(CreateUnit(hostile, BanditKnight, ax - 80f + 160f * k, ay - 60f, 225f));
          }

          for (var k = 0; k < 3 && siteList.Count < MaxAmbushPerSite; k++)
          {
            siteList.Add(CreateUnit(hostile, Bandit, ax - 100f + 100f * k, ay + 80f, 225f));
          }
        }
      }

      OnConvoyDispatched?.Invoke(ax, ay, site);

      for (var i = 0; i < 24; i++)
      {
        var fog = CreateFogModifierRadius(Player(i), FOG_OF_WAR_VISIBLE, ax, ay, AmbushVision, true, false);
        FogModifierStart(fog);
        convoy.Vision.Add(fog);
      }

      GreatAlliance.Tell("|cffffcc00Imperial Tax Convoy dispatched!|r " + I2S(MulesPerConvoy) + " mules carry "
                         + I2S(gold) + " gold from Stormwind to Dalaran -- scouts report Defias raiders gathering near "
                         + AmbushName[site] + "!", 14f);
      PingMinimapEx(ax, ay, 5f, 255, 64, 64, true);
      PingMinimapEx(SwX, SwY, 5f, 255, 220, 0, false);
      convoy.NextPing = GreatAlliance.Now + PingEvery;
      EnsureConvoyTick();
    }

    private static void EnsureConvoyTick()
    {
      if (_convoyTask == null)
      {
        _convoyTask = AiApi.Every("tax convoy tick", ConvoyTickSec, TickConvoys);
      }
    }

    private static void OnUnitDeath()
    {
      var dead = GetTriggerUnit();
      if (dead == null)
      {
        return;
      }

      // 0.83.1: no `out var` inside a || chain -- CSharp.lua declared it in an inner scope and the next test read a
      // global 'horse' (TICK ERROR "attempt to index a nil value (global 'horse')", 0.82.0 heartbeat at 6:24)
      TaxHorse horse = null;
      var known = _byUnit.TryGetValue(dead, out horse);
      if (!known || horse == null || horse.Done)
      {
        return;
      }

      horse.Done = true;
      _byUnit.Remove(dead);
      _windowMulesLost++;
      AwardEnemyKiller(horse, dead, GetKillingUnit());
      RefreshReplacementLimits();
    }

    private static void AwardEnemyKiller(TaxHorse horse, unit dead, unit killer)
    {
      var owner = GetOwningPlayer(dead);
      var killerPlayer = killer != null ? GetOwningPlayer(killer) : null;
      var killerId = killerPlayer != null ? GetPlayerId(killerPlayer) : 28;
      var enemyKill = killerPlayer != null && killerId >= 0 && killerId < 24
                      && IsPlayerEnemy(killerPlayer, owner) && !InAlliance(killerPlayer);
      if (enemyKill && horse.Gold > 0)
      {
        SetPlayerState(killerPlayer, PLAYER_STATE_RESOURCE_GOLD,
          GetPlayerState(killerPlayer, PLAYER_STATE_RESOURCE_GOLD) + horse.Gold);
        var tag = CreateTextTag();
        SetTextTagText(tag, "+" + I2S(horse.Gold) + "g", 0.024f);
        SetTextTagPos(tag, GetUnitX(dead), GetUnitY(dead), 32f);
        SetTextTagColor(tag, 255, 220, 0, 255);
        SetTextTagVelocity(tag, 0f, 0.03f);
        SetTextTagPermanent(tag, false);
        SetTextTagLifespan(tag, 2.5f);
        SetTextTagFadepoint(tag, 1.5f);
        GreatAlliance.TellInvolved(killerPlayer, "|cffff6666An Imperial Tax mule has been raided!|r "
                           + (killerPlayer.GetPlayerData().Faction?.ColoredName ?? GetPlayerName(killerPlayer))
                           + "|r plunders " + I2S(horse.Gold) + " gold.", 8f);
        return;
      }

      GreatAlliance.TellInvolved(null, "|cffff6666A mule of the Imperial Tax Convoy has fallen!|r Its "
                         + I2S(horse.Gold) + " gold are lost.", 8f);
    }

    private static void TickConvoys()
    {
      for (var ci = _convoys.Count - 1; ci >= 0; ci--)
      {
        var convoy = _convoys[ci];
        var open = 0;
        for (var hi = 0; hi < convoy.Horses.Count; hi++)
        {
          var horse = convoy.Horses[hi];
          if (!horse.Done)
          {
            TickHorse(horse);
          }

          if (!horse.Done)
          {
            open++;
          }
        }

        if (open > 0 && GreatAlliance.Now >= convoy.NextPing)
        {
          convoy.NextPing = GreatAlliance.Now + PingEvery;
          PingConvoy(convoy);
        }

        if (open == 0)
        {
          for (var f = 0; f < convoy.Vision.Count; f++)
          {
            FogModifierStop(convoy.Vision[f]);
            DestroyFogModifier(convoy.Vision[f]);
          }

          if (convoy.Total > 0)
          {
            OnConvoyEnded?.Invoke(convoy.Total > 0 ? convoy.Arrived / (float)convoy.Total : 0f, convoy.Arrived, convoy.Total);
          }

          _convoys.RemoveAt(ci);
        }
      }
    }

    private static void PingConvoy(Convoy convoy)
    {
      for (var i = 0; i < convoy.Horses.Count; i++)
      {
        var horse = convoy.Horses[i];
        if (!horse.Done)
        {
          PingMinimapEx(horse.X, horse.Y, 3f, 255, 220, 0, false);
          return;
        }
      }
    }

    private static void TickHorse(TaxHorse horse)
    {
      var u = horse.Unit;
      if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        horse.Done = true;
        _byUnit.Remove(u);
        _windowMulesLost++;
        GreatAlliance.Tell("|cffff6666A mule of the Imperial Tax Convoy has fallen!|r Its "
                           + I2S(horse.Gold) + " gold are lost.", 10f);
        RefreshReplacementLimits();
        return;
      }

      horse.X = GetUnitX(u);
      horse.Y = GetUnitY(u);
      if (!GreatAlliance.Standing)
      {
        horse.Done = true;
        _byUnit.Remove(u);
        var owner = GetOwningPlayer(u);
        SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD) + horse.Gold);
        RemoveUnit(u);
        DisplayTimedTextToPlayer(owner, 0, 0, 12f, "|cffffcc00A tax mule turns back:|r " + I2S(horse.Gold)
                                                 + " gold return to Stormwind's treasury.");
        RefreshReplacementLimits();
        return;
      }

      var tx = horse.PassedBridge ? DalaranX : BridgeX;
      var ty = horse.PassedBridge ? DalaranY : BridgeY;
      var dx = horse.X - tx;
      var dy = horse.Y - ty;
      if (dx * dx + dy * dy >= 500f * 500f)
      {
        if (GetUnitCurrentOrder(u) != MoveOrder)
        {
          IssuePointOrder(u, "move", tx, ty);
        }

        return;
      }

      if (!horse.PassedBridge)
      {
        horse.PassedBridge = true;
        IssuePointOrder(u, "move", DalaranX, DalaranY);
        return;
      }

      horse.Done = true;
      _byUnit.Remove(u);
      _windowArrived++;
      if (horse.Convoy != null)
      {
        horse.Convoy.Arrived++;
      }
      SetPlayerState(_lordaeron, PLAYER_STATE_RESOURCE_GOLD,
        GetPlayerState(_lordaeron, PLAYER_STATE_RESOURCE_GOLD) + horse.Gold);
      RemoveUnit(u);
      DisplayTimedTextToPlayer(_lordaeron, 0, 0, 12f, "|cffffcc00A tax mule reached Dalaran!|r "
        + (_lordaeron.GetPlayerData().Faction?.Name ?? "Lordaeron") + " receives " + I2S(horse.Gold) + " gold ("
        + I2S(_windowArrived) + "/" + I2S(WindowRequiredArrivals) + " in window).");
      RefreshReplacementLimits();
    }
  }
}
