using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ashtongue;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals.Quests;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals
{
  /// <summary>
  /// 0.83.0 (N13): Fel Horde -> Ethereals fallback at Aeris Landing near Oshu'gun.
  /// Indestructible Aeris Nexus (oZc0: HQ, Altar, Barracks), fresh 5-unit Netherstorm roster, automated crystal trade
  /// caravans to Halaa and Shattrath (upgraded by The Consortium's Ledger), and 3 Ethereal quests.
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
    private const int UpgradedBasePayout = 140;
    private const int UpgradedPurifiedPayout = 200;
    private const int MaxPerRoute = 2;
    private const int MaxTotal = 4;

    private static readonly int HarvesterType = FourCC("hpea");

    private sealed class Trader
    {
      internal unit Unit;
      internal int Route; // 0 = Halaa, 1 = Shattrath
      internal bool Returning;
    }

    internal static bool LedgerUpgraded;
    private static readonly List<Trader> _traders = new();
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

      // Indestructible Aeris Nexus (HQ + Altar + Barracks)
      var nexus = CreateUnit(p, EtherealObjects.AerisNexus, CampX, CampY, 270f);
      SetUnitInvulnerable(nexus, true);
      EtherealSoulTrader.ApplyTint(nexus);

      // Heroes with permanent cosmetic Ethereal translucency (revivable natively at Aeris Nexus)
      var h1 = CreateUnit(p, EtherealObjects.Haramad, CampX - 180f, CampY - 220f, 270f);
      var h2 = CreateUnit(p, EtherealObjects.Ameer, CampX + 180f, CampY - 220f, 270f);
      SetHeroLevel(h1, 6, false);
      SetHeroLevel(h2, 6, false);
      EtherealSoulTrader.ApplyTint(h1);
      EtherealSoulTrader.ApplyTint(h2);

      // Starting army from the fresh Netherstorm roster
      int[] startArmy =
      {
        EtherealObjects.Shocktrooper, EtherealObjects.Shocktrooper, EtherealObjects.Shocktrooper, EtherealObjects.Shocktrooper,
        EtherealObjects.NexusStalker, EtherealObjects.NexusStalker, EtherealObjects.NexusStalker,
        EtherealObjects.SoulTrader, EtherealObjects.SoulTrader,
        EtherealObjects.ArcaneAnnihilator, EtherealObjects.ArcaneAnnihilator,
      };
      for (var i = 0; i < startArmy.Length; i++)
      {
        var u = CreateUnit(p, startArmy[i], CampX - 220f + 76f * (i % 6), CampY - 340f - 76f * (i / 6), 90f);
        EtherealSoulTrader.ApplyTint(u);
      }

      EtherealSoulTrader.Start(p);
      AiApi.InvalidateRecallCache(p);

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
          "|cffaa88ffThe Ethereals raise the Aeris Nexus!|r Consortium forces muster beside Oshu'gun and open crystal routes to Halaa and Shattrath.");
      }

      AiApi.LogPin("Fel Horde fallback -> Ethereals (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void StartHarvestVisuals(player p)
    {
      var w1 = CreateUnit(p, HarvesterType, CampX - 280f, CampY + 140f, 315f);
      var w2 = CreateUnit(p, HarvesterType, CampX + 280f, CampY + 140f, 225f);
      SetUnitInvulnerable(w1, true);
      SetUnitInvulnerable(w2, true);
      EtherealSoulTrader.ApplyTint(w1);
      EtherealSoulTrader.ApplyTint(w2);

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
            CampX - 330f, CampY + 190f));
        }

        if (alive2)
        {
          DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\ManaBurn\\ManaBurnTarget.mdl",
            CampX + 330f, CampY + 190f));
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
          var u = CreateUnit(p, EtherealObjects.CrystalTrader, CampX, CampY - 240f, 90f);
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
      var gold = LedgerUpgraded
        ? (purified ? UpgradedPurifiedPayout : UpgradedBasePayout)
        : (purified ? PurifiedPayout : BasePayout);
      SetPlayerState(ethereals, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(ethereals, PLAYER_STATE_RESOURCE_GOLD) + gold);
      if (destOwner != ethereals)
      {
        SetPlayerState(destOwner, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(destOwner, PLAYER_STATE_RESOURCE_GOLD) + gold);
      }

      QuestConsortiumLedger.RecordDelivery();
    }
  }
}
