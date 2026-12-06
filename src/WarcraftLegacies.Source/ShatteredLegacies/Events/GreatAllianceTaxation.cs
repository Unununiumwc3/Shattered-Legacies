using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// §4.5 The Great Alliance, Imperial Taxation, and Defias Convoy Raids (Arthas's path).
  /// Opens Thandol Bridge; Stormwind, Kul Tiras, and Ironforge contribute 10% CP income per turn while on their
  /// starting faction; every 4 turns a mule convoy carries the chest from Stormwind to Dalaran with a random Defias
  /// ambush at 1 of 3 fixed hero sites (dropping a fixed 250g coin if intercepted).
  /// </summary>
  internal static class GreatAllianceTaxation
  {
    private const float SwX = 9792f;
    private const float SwY = -10112f;
    private const float BridgeX = 15695f;
    private const float BridgeY = 457f;
    private const float DalaranX = 8544f;
    private const float DalaranY = 5536f;

    private static readonly int ConvoyType = FourCC("nZg0");
    private static readonly int TaxCoinItem = FourCC("IZg0");
    private static readonly int RockChunkId = FourCC("LTrc");
    private static readonly int BanditKnight = FourCC("nbld");
    private static readonly int Bandit = FourCC("nban");

    // 3 fixed ambush sites with 3 distinct Defias heroes (verified walkable in PathingMap.json)
    private static readonly float[] AmbushX = { 12200f, 15400f, 11182f };
    private static readonly float[] AmbushY = { -8200f, -1800f, 3366f };
    private static readonly int[] AmbushHero = { FourCC("OZg1"), FourCC("OZg2"), FourCC("OZg3") };
    private static readonly string[] AmbushName = { "Burning Steppes", "Thandol Approach", "Hillsbrad Foothills" };
    private const int MaxAmbushPerSite = 6;

    private static bool _active;
    private static player _lordaeron;
    private static int _taxChest;
    private static int _turnCounter;
    private static AiRepeat _convoyTask;
    private static readonly List<unit>[] _siteUnits = { new(), new(), new() };

    private sealed class ActiveConvoy
    {
      internal unit Unit;
      internal int Gold;
      internal bool PassedBridge;
      internal bool Resolved;
      internal trigger DeathTrig;
    }

    private static readonly List<ActiveConvoy> _convoys = new();

    internal static void Activate(player lordaeronPlayer)
    {
      if (_active)
      {
        return;
      }

      _active = true;
      _lordaeron = lordaeronPlayer;
      OpenThandolBridge();

      GameTimeManager.RegisterOnTurnRepeating(GameTimeManager.Turn + 1, () => AiApi.Safe("great alliance tax", OnTurn),
        1, () => _lordaeron != null && _lordaeron.GetPlayerData().Faction?.Name == "Lordaeron",
        diagnosticName: "GreatAllianceTaxation:61");

      _convoyTask = AiApi.Every("tax convoy tick", 1.5f, TickConvoys);
    }

    private static void OpenThandolBridge()
    {
      var r = Rect(15232f, -512f, 17856f, 896f);
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        if (GetDestructableTypeId(d) == RockChunkId)
        {
          SetDestructableInvulnerable(d, false);
          KillDestructable(d);
        }
      });
      RemoveRect(r);
    }

    private static void OnTurn()
    {
      if (_lordaeron == null || _lordaeron.GetPlayerData().Faction?.Name != "Lordaeron")
      {
        return;
      }

      // Eligible South Alliance payers: Stormwind, Kul'tiras, Ironforge (stop contributing upon fallback)
      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var data = p.GetPlayerData();
        var fn = data.Faction?.Name;
        if (fn != "Stormwind" && fn != "Kul'tiras" && fn != "Ironforge")
        {
          continue;
        }

        var cpIncome = 0;
        var cps = data.ControlPoints;
        for (var c = 0; c < cps.Count; c++)
        {
          cpIncome += cps[c].Value;
        }

        var tax = R2I(cpIncome * 0.10f);
        if (tax <= 0)
        {
          continue;
        }

        var curGold = GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD);
        var paid = curGold >= tax ? tax : curGold;
        if (paid > 0)
        {
          SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, curGold - paid);
          _taxChest += paid;
        }
      }

      _turnCounter++;
      if (_turnCounter % 4 == 0 && _taxChest > 0)
      {
        DispatchConvoy(_taxChest);
        _taxChest = 0;
      }
    }

    private static void DispatchConvoy(int gold)
    {
      var u = CreateUnit(_lordaeron, ConvoyType, SwX, SwY, 45f);
      IssuePointOrder(u, "move", BridgeX, BridgeY);
      var convoy = new ActiveConvoy { Unit = u, Gold = gold };
      _convoys.Add(convoy);

      // Single death trigger -> drops fixed 250g Tax Coin (cleaned up on both death and delivery)
      var death = CreateTrigger();
      convoy.DeathTrig = death;
      TriggerRegisterUnitEvent(death, u, EVENT_UNIT_DEATH);
      TriggerAddAction(death, () => AiApi.Safe("convoy destroyed", () =>
      {
        MacroTools.Extensions.UnitExtensions.SafeDestroyTrigger(death);
        convoy.DeathTrig = null;
        if (convoy.Resolved)
        {
          return;
        }

        convoy.Resolved = true;
        CreateItem(TaxCoinItem, GetUnitX(u), GetUnitY(u));
        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 12f,
            "|cffff6666The Imperial Tax Convoy has been intercepted!|r A 250-gold Tax Coin drops from the wreckage.");
        }
      }));

      // Spawn Defias ambush at 1 of 3 random sites ahead of the convoy (capped at MaxAmbushPerSite living units/site)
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

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 14f,
          "|cffffcc00Imperial Tax Convoy dispatched!|r Carrying " + I2S(gold)
          + " gold from Stormwind to Dalaran — scouts report Defias raiders gathering near " + AmbushName[site] + "!");
      }

      PingMinimap(ax, ay, 4f);
    }

    private static void TickConvoys()
    {
      if (_convoys.Count == 0 && (_lordaeron == null || _lordaeron.GetPlayerData().Faction?.Name != "Lordaeron"))
      {
        _convoyTask?.Stop();
        return;
      }

      for (var i = _convoys.Count - 1; i >= 0; i--)
      {
        var c = _convoys[i];
        var u = c.Unit;
        if (c.Resolved || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          if (c.DeathTrig != null)
          {
            DestroyTrigger(c.DeathTrig);
            c.DeathTrig = null;
          }

          _convoys.RemoveAt(i);
          continue;
        }

        var ux = GetUnitX(u);
        var uy = GetUnitY(u);

        if (!c.PassedBridge)
        {
          var dx = ux - BridgeX;
          var dy = uy - BridgeY;
          if (dx * dx + dy * dy < 500f * 500f)
          {
            c.PassedBridge = true;
            IssuePointOrder(u, "move", DalaranX, DalaranY);
          }
          else if (GetUnitCurrentOrder(u) == 0)
          {
            IssuePointOrder(u, "move", BridgeX, BridgeY);
          }
        }
        else
        {
          var dx = ux - DalaranX;
          var dy = uy - DalaranY;
          if (dx * dx + dy * dy < 500f * 500f)
          {
            c.Resolved = true;
            if (c.DeathTrig != null)
            {
              DestroyTrigger(c.DeathTrig);
              c.DeathTrig = null;
            }

            SetPlayerState(_lordaeron, PLAYER_STATE_RESOURCE_GOLD,
              GetPlayerState(_lordaeron, PLAYER_STATE_RESOURCE_GOLD) + c.Gold);
            RemoveUnit(u);
            _convoys.RemoveAt(i);
            DisplayTimedTextToPlayer(_lordaeron, 0, 0, 12f,
              "|cffffcc00Tax Convoy delivered to Dalaran!|r Lordaeron receives " + I2S(c.Gold) + " gold.");
          }
          else if (GetUnitCurrentOrder(u) == 0)
          {
            IssuePointOrder(u, "move", DalaranX, DalaranY);
          }
        }
      }
    }
  }
}
