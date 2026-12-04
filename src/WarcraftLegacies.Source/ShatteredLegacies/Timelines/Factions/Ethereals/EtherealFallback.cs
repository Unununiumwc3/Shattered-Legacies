using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ashtongue;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals
{
  /// <summary>
  /// §4.3 Fel Horde -> Ethereals fallback at Aeris Landing near Oshu'gun, with automated crystal trade caravans
  /// to Halaa and Shattrath (max 2 per destination, 4 total; higher payout after Oshu'gun is purified).
  /// </summary>
  internal static class EtherealFallback
  {
    internal const float CampX = -5456f;
    internal const float CampY = -29800f;
    private const float HalaaX = -4352f;
    private const float HalaaY = -29312f;
    private const float ShattrathX = -1344f;
    private const float ShattrathY = -28672f;
    private const int BasePayout = 80;
    private const int PurifiedPayout = 140;
    private const int MaxPerRoute = 2;
    private const int MaxTotal = 4;

    private static readonly int TraderType = FourCC("nZe0");
    private static readonly int HaramadType = FourCC("HZe0");
    private static readonly int AmeerType = FourCC("UZe5");
    private static readonly int FateweaverType = FourCC("nZe1");
    private static readonly int ShardGolemType = FourCC("nZe2");
    private static readonly int ArcaneGolemType = FourCC("nZe3");
    private static readonly int NetherDrakeType = FourCC("nZe4");
    private static readonly int HeraldType = FourCC("bHN1");
    private static readonly int HarvesterType = FourCC("hpea");

    private sealed class Trader
    {
      internal unit Unit;
      internal int Route; // 0 = Halaa, 1 = Shattrath
      internal bool Returning;
    }

    private static readonly List<Trader> _traders = new();
    private static TurnLevy _levy;
    private static float _dispatchCd;

    internal static void Run(player p, TurningPointDef def)
    {
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      var eth = new EtherealFaction();
      SwapFaction.Run(p, eth);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);

      // Heroes with permanent cosmetic ethereal translucency (no WC3 Ethereal combat rules)
      var h1 = CreateUnit(p, HaramadType, CampX, CampY, 270f);
      var h2 = CreateUnit(p, AmeerType, CampX + 128f, CampY, 270f);
      SetHeroLevel(h1, 6, false);
      SetHeroLevel(h2, 6, false);
      ApplyCosmeticEthereal(h1);
      ApplyCosmeticEthereal(h2);

      // Starting army: Shard Golems, Arcane Golems, Fateweavers, Nether Drakes, Black Empire Heralds
      int[] startArmy =
      {
        ShardGolemType, ShardGolemType, ShardGolemType,
        ArcaneGolemType, ArcaneGolemType, ArcaneGolemType,
        FateweaverType, FateweaverType, FateweaverType,
        NetherDrakeType, NetherDrakeType,
        HeraldType, HeraldType
      };
      for (var i = 0; i < startArmy.Length; i++)
      {
        var u = CreateUnit(p, startArmy[i], CampX - 200f + 72f * (i % 6), CampY - 220f - 72f * (i / 6), 90f);
        if (startArmy[i] == FateweaverType)
        {
          ApplyCosmeticEthereal(u);
        }
      }

      // Per-turn reinforcements at Aeris Landing (capped at 60 food total)
      _levy = new TurnLevy(p, eth, CampX, CampY - 320f, ShardGolemType, ArcaneGolemType, FateweaverType, NetherDrakeType)
        .WithFoodCap(60)
        .WithOnSpawn(u =>
        {
          if (GetUnitTypeId(u) == FateweaverType)
          {
            ApplyCosmeticEthereal(u);
          }
        });

      HeroRevival.Register(p, eth, CampX, CampY, 60f);

      // Crystal harvesters visually using Mana Burn FX at Aeris Landing
      StartHarvestVisuals(p);

      // Oshu'gun seat allegiance
      var oshugun = AllLegends.Neutral.Oshugun?.Unit;
      var overlord = oshugun != null && GetPlayerId(GetOwningPlayer(oshugun)) < 24 ? GetOwningPlayer(oshugun) : null;
      if (oshugun != null)
      {
        var seat = new CaptureSeat(oshugun, overlord ?? p);
        Conquest.Register(p, _ => seat.Holder, overlord != p ? overlord : null, true);
      }

      // Automated crystal trade loop (Aeris Landing <-> Halaa & Shattrath)
      StartTradeLoop(p);

      p.RepositionCamera(new Point(CampX, CampY));
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
          "|cffaa88ffThe Ethereals arrive at Aeris Landing!|r Rogue crystal traders open routes to Halaa and Shattrath, sworn to whoever holds Oshu'gun.");
      }

      AiApi.LogPin("Fel Horde fallback -> Ethereals (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void ApplyCosmeticEthereal(unit u)
    {
      SetUnitVertexColor(u, 170, 140, 255, 135);
    }

    private static void StartHarvestVisuals(player p)
    {
      var w1 = CreateUnit(p, HarvesterType, CampX - 260f, CampY + 140f, 315f);
      var w2 = CreateUnit(p, HarvesterType, CampX + 260f, CampY + 140f, 225f);
      SetUnitInvulnerable(w1, true);
      SetUnitInvulnerable(w2, true);
      ApplyCosmeticEthereal(w1);
      ApplyCosmeticEthereal(w2);

      AiRepeat fxTask = null;
      fxTask = AiApi.Every("ethereal harvest fx", 4f, () =>
      {
        if (p.GetPlayerData().Faction?.Name != EtherealFaction.FactionName)
        {
          fxTask?.Stop();
          return;
        }

        var alive1 = GetUnitTypeId(w1) != 0;
        var alive2 = GetUnitTypeId(w2) != 0;
        if (!alive1 && !alive2)
        {
          fxTask?.Stop();
          return;
        }

        if (alive1)
        {
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\ManaBurn\\ManaBurnTarget.mdl",
            CampX - 310f, CampY + 190f));
        }

        if (alive2)
        {
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\ManaBurn\\ManaBurnTarget.mdl",
            CampX + 310f, CampY + 190f));
        }
      });
    }

    private static void StartTradeLoop(player p)
    {
      AiRepeat t = null;
      t = AiApi.Every("ethereal trade", 2f, () =>
      {
        if (p.GetPlayerData().Faction?.Name != EtherealFaction.FactionName)
        {
          t.Stop();
          return;
        }

        var count0 = 0;
        var count1 = 0;
        for (var i = _traders.Count - 1; i >= 0; i--)
        {
          var tr = _traders[i];
          var u = tr.Unit;
          if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
          {
            _traders.RemoveAt(i);
            continue;
          }

          if (tr.Route == 0) count0++; else count1++;

          var destX = tr.Returning ? CampX : (tr.Route == 0 ? HalaaX : ShattrathX);
          var destY = tr.Returning ? CampY : (tr.Route == 0 ? HalaaY : ShattrathY);
          var dx = GetUnitX(u) - destX;
          var dy = GetUnitY(u) - destY;
          if (dx * dx + dy * dy < 380f * 380f)
          {
            if (!tr.Returning)
            {
              PayDelivery(p, tr.Route);
              tr.Returning = true;
              IssuePointOrder(u, "move", CampX, CampY);
            }
            else
            {
              tr.Returning = false;
              var nextX = tr.Route == 0 ? HalaaX : ShattrathX;
              var nextY = tr.Route == 0 ? HalaaY : ShattrathY;
              IssuePointOrder(u, "move", nextX, nextY);
            }
          }
          else if (GetUnitCurrentOrder(u) == 0)
          {
            IssuePointOrder(u, "move", destX, destY);
          }
        }

        if (_dispatchCd > 0f)
        {
          _dispatchCd -= 2f;
          return;
        }

        if (_traders.Count >= MaxTotal)
        {
          return;
        }

        // Dispatch a new trader on whichever eligible route has fewer active traders (max 2 per route)
        var route = -1;
        if (count0 < MaxPerRoute && EligibleDestination(0) != null)
        {
          route = 0;
        }
        else if (count1 < MaxPerRoute && EligibleDestination(1) != null)
        {
          route = 1;
        }

        if (route >= 0)
        {
          var u = CreateUnit(p, TraderType, CampX, CampY, 90f);
          var tx = route == 0 ? HalaaX : ShattrathX;
          var ty = route == 0 ? HalaaY : ShattrathY;
          IssuePointOrder(u, "move", tx, ty);
          _traders.Add(new Trader { Unit = u, Route = route, Returning = false });
          _dispatchCd = 24f;
        }
      });
    }

    private static player EligibleDestination(int route)
    {
      var cpType = route == 0 ? UNIT_N0CV_HALAAR : UNIT_N09X_SHATTRATH_CITY;
      var cp = AiApi.SafeCp(cpType);
      if (cp == null || cp.Unit == null)
      {
        return null;
      }

      var owner = GetOwningPlayer(cp.Unit);
      return GetPlayerId(owner) < 24 ? owner : null;
    }

    private static void PayDelivery(player ethereals, int route)
    {
      var destOwner = EligibleDestination(route);
      if (destOwner == null)
      {
        return;
      }

      var purified = AshtonguePurification.Step > 3 || AshtonguePurification.Done;
      var gold = purified ? PurifiedPayout : BasePayout;
      SetPlayerState(ethereals, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(ethereals, PLAYER_STATE_RESOURCE_GOLD) + gold);
      if (destOwner != ethereals)
      {
        SetPlayerState(destOwner, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(destOwner, PLAYER_STATE_RESOURCE_GOLD) + gold);
      }
    }
  }
}
