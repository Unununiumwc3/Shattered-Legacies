using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// §4.5 The Imperial Tax of the Great Alliance (0.80.4: both of Lordaeron's paths, while the alliance stands --
  /// GreatAlliance). Stormwind, Kul Tiras and Ironforge, in the alliance on their start faction, pay 10% of their CP
  /// income per turn into a chest. Every 4 turns, once the Thandol Span is open (20:00), a convoy of three Pack Horses
  /// owned by Stormwind carries it from Stormwind to Dalaran; Lordaeron receives each surviving horse's third. A Defias
  /// ambush waits at 1 of 3 fixed sites -- pinged, announced and visible to everyone while the convoy is out; a convoy
  /// that loses all three horses drops a 250-gold Tax Coin. The tax ends when the alliance breaks (undelivered gold goes
  /// back: the chest to its payers, horses on the way to Stormwind), when Stormwind falls (the north waives the tax for
  /// the others) or when the receiver leaves the alliance -- 0.80.5: the receiver is Lordaeron's player, also as the
  /// Scarlet Crusade or Gilneas (before, the Crusade ended the tax). The chest and the next convoy are on the
  /// scoreboard; "-taxconvoy" (debug builds) sends a test convoy at once.
  /// </summary>
  internal static class GreatAllianceTaxation
  {
    private const float SwX = 9792f;
    private const float SwY = -10112f;
    private const float BridgeX = 15695f;
    private const float BridgeY = 457f;
    private const float DalaranX = 8544f;
    private const float DalaranY = 5536f;
    private const int Horses = 3;
    private const float AmbushVision = 900f;
    private const int MoveOrder = 851986; // "move"
    private const float PingEvery = 20f;  // 0.80.6: the convoy's ping while it is out

    private static readonly int ConvoyType = FourCC("nZg0");
    private static readonly int TaxCoinItem = FourCC("IZg0");
    private static readonly int BanditKnight = FourCC("nbld");
    private static readonly int Bandit = FourCC("nban");

    // 3 fixed ambush sites with 3 distinct Defias heroes (verified walkable in PathingMap.json)
    private static readonly float[] AmbushX = { 12200f, 15400f, 11182f };
    private static readonly float[] AmbushY = { -8200f, -1800f, 3366f };
    private static readonly int[] AmbushHero = { FourCC("OZg1"), FourCC("OZg2"), FourCC("OZg3") };
    private static readonly string[] AmbushName = { "Burning Steppes", "Thandol Approach", "Hillsbrad Foothills" };
    private const int MaxAmbushPerSite = 6;

    private static bool _active;
    private static bool _stopped;
    private static player _lordaeron;
    private static int _taxChest;
    private static readonly int[] _paid = new int[24]; // the chest by payer (refunds)
    private static int _turnCounter;
    private static AiRepeat _convoyTask;
    private static readonly List<unit>[] _siteUnits = { new(), new(), new() };

    private sealed class Convoy
    {
      internal readonly List<TaxHorse> Horses = new();
      internal readonly List<fogmodifier> Vision = new();
      internal int Delivered;
      internal int Returned;
      internal float NextPing;
    }

    private sealed class TaxHorse
    {
      internal Convoy Convoy;
      internal unit Unit;
      internal int Gold;
      internal bool PassedBridge;
      internal bool Done;
      internal float X;
      internal float Y;
    }

    private static readonly List<Convoy> _convoys = new();

    internal static void Activate()
    {
      if (_active)
      {
        return;
      }

      _active = true;
      for (var i = 0; i < 24 && _lordaeron == null; i++)
      {
        if (Player(i).GetPlayerData().Faction?.Name == "Lordaeron")
        {
          _lordaeron = Player(i);
        }
      }

      if (_lordaeron == null)
      {
        _stopped = true;
        return;
      }

      GameTimeManager.RegisterOnTurnRepeating(GameTimeManager.Turn + 1, () => AiApi.Safe("great alliance tax", OnTurn),
        1, () => !_stopped, diagnosticName: "GreatAllianceTaxation");
      ScoreboardLines.Add(ScoreLine);
      AiApi.RegisterDebugCommand("-taxconvoy", TestConvoy);
    }

    // 0.80.5: the tax on the scoreboard while it runs
    private static string ScoreLine()
    {
      if (_stopped || !GreatAlliance.Standing)
      {
        return "";
      }

      var next = ThandolBridge.IsOpen
        ? "next convoy in " + I2S(4 - _turnCounter % 4) + " turn(s)"
        : "first convoy when the Thandol Span opens (20:00)";
      return "|cffffcc00Imperial Tax:|r " + I2S(_taxChest) + " gold in the chest, " + next;
    }

    // 0.80.5: "-taxconvoy" -- a test convoy of 300 gold now (bridge or not: watch it leave and the ambush appear)
    private static void TestConvoy()
    {
      var sender = Sender();
      if (!GreatAlliance.Standing || sender == null || _lordaeron == null)
      {
        GreatAlliance.Tell("-taxconvoy: the Great Alliance is broken, or has no Stormwind or no receiver", 10f);
        return;
      }

      Dispatch(sender, 300);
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

      _turnCounter++;
      if (_turnCounter % 4 == 0 && ThandolBridge.IsOpen)
      {
        SendChest();
      }
    }

    private static void SendChest()
    {
      var sender = Sender();
      if (_taxChest <= 0 || sender == null)
      {
        return;
      }

      Dispatch(sender, _taxChest);
      _taxChest = 0;
      for (var i = 0; i < 24; i++)
      {
        _paid[i] = 0;
      }
    }

    // 0.80.6 (playtest: no convoy seen): the first convoy leaves the moment the Thandol Span opens (it waited for the
    // next 4-turn mark -- 24:00 if the turn came before the opening), the next one 4 turns later
    internal static void OnBridgeOpen()
    {
      if (!_active || _stopped || !GreatAlliance.Standing)
      {
        return;
      }

      _turnCounter = 0;
      SendChest();
    }

    // the chest goes back to its payers; no more tax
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
    }

    // the Great Alliance broke: the chest back to its payers; the horses on the way are called back (TickConvoys)
    internal static void OnBreak()
    {
      if (_active && !_stopped)
      {
        Stop();
      }
    }

    private static void Dispatch(player sender, int gold)
    {
      if (sender == null)
      {
        return;
      }

      var convoy = new Convoy();
      _convoys.Add(convoy);
      for (var h = 0; h < Horses; h++)
      {
        var share = h == 0 ? gold - (gold / Horses) * (Horses - 1) : gold / Horses;
        var u = CreateUnit(sender, ConvoyType, SwX - 80f + 80f * h, SwY, 45f);
        IssuePointOrder(u, "move", BridgeX, BridgeY);
        convoy.Horses.Add(new TaxHorse { Convoy = convoy, Unit = u, Gold = share, X = GetUnitX(u), Y = GetUnitY(u) });
      }

      // Defias ambush at 1 of 3 random sites ahead of the convoy (capped at MaxAmbushPerSite living units / site)
      var site = GetRandomInt(0, 2);
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var ax = AmbushX[site];
      var ay = AmbushY[site];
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

      // 0.80.4 (I10): the ambush is visible to everyone while the convoy is out
      for (var i = 0; i < 24; i++)
      {
        var fog = CreateFogModifierRadius(Player(i), FOG_OF_WAR_VISIBLE, ax, ay, AmbushVision, true, false);
        FogModifierStart(fog);
        convoy.Vision.Add(fog);
      }

      GreatAlliance.Tell("|cffffcc00Imperial Tax Convoy dispatched!|r Three pack horses carry " + I2S(gold)
                         + " gold from Stormwind to Dalaran -- scouts report Defias raiders gathering near "
                         + AmbushName[site] + "!", 14f);
      PingMinimapEx(ax, ay, 5f, 255, 64, 64, true);       // the ambush: red
      PingMinimapEx(SwX, SwY, 5f, 255, 220, 0, false);    // 0.80.6: the convoy: gold, again every PingEvery s
      convoy.NextPing = GreatAlliance.Now + PingEvery;
      if (_convoyTask == null)
      {
        _convoyTask = AiApi.Every("tax convoy tick", 1.5f, TickConvoys);
      }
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

          _convoys.RemoveAt(ci);
        }
      }
    }

    // 0.80.6: a gold ping on the first horse still on its way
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
        Lost(horse);
        return;
      }

      horse.X = GetUnitX(u);
      horse.Y = GetUnitY(u);
      if (!GreatAlliance.Standing)
      {
        // the alliance broke: the horse turns back, its gold goes back to Stormwind (the sender)
        horse.Done = true;
        horse.Convoy.Returned++;
        var owner = GetOwningPlayer(u);
        SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD) + horse.Gold);
        RemoveUnit(u);
        DisplayTimedTextToPlayer(owner, 0, 0, 12f, "|cffffcc00A tax horse turns back:|r " + I2S(horse.Gold)
                                                 + " gold return to Stormwind's treasury.");
        return;
      }

      var tx = horse.PassedBridge ? DalaranX : BridgeX;
      var ty = horse.PassedBridge ? DalaranY : BridgeY;
      var dx = horse.X - tx;
      var dy = horse.Y - ty;
      if (dx * dx + dy * dy >= 500f * 500f)
      {
        if (GetUnitCurrentOrder(u) != MoveOrder) // idle, or ordered elsewhere (Stormwind owns the horses)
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
      horse.Convoy.Delivered++;
      SetPlayerState(_lordaeron, PLAYER_STATE_RESOURCE_GOLD,
        GetPlayerState(_lordaeron, PLAYER_STATE_RESOURCE_GOLD) + horse.Gold);
      RemoveUnit(u);
      DisplayTimedTextToPlayer(_lordaeron, 0, 0, 12f, "|cffffcc00A tax horse reached Dalaran!|r "
        + (_lordaeron.GetPlayerData().Faction?.Name ?? "Lordaeron") + " receives " + I2S(horse.Gold) + " gold.");
    }

    // a horse died: its third is lost; the whole convoy lost (none delivered, none turned back) = a Tax Coin where the
    // last one fell
    private static void Lost(TaxHorse horse)
    {
      var convoy = horse.Convoy;
      var remaining = 0;
      for (var i = 0; i < convoy.Horses.Count; i++)
      {
        if (!convoy.Horses[i].Done)
        {
          remaining++;
        }
      }

      if (remaining > 0 || convoy.Delivered > 0 || convoy.Returned > 0)
      {
        GreatAlliance.Tell("|cffff6666A horse of the Imperial Tax Convoy has fallen!|r Its "
                           + I2S(horse.Gold) + " gold are lost.", 10f);
        return;
      }

      CreateItem(TaxCoinItem, horse.X, horse.Y);
      GreatAlliance.Tell("|cffff6666The Imperial Tax Convoy has been intercepted!|r A 250-gold Tax Coin drops from the "
                         + "wreckage.", 12f);
    }
  }
}
