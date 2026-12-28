using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.1: WHERE a contract happens -- drawn when it is posted, near the client, instead of one fixed spot per contract
  // (every "Dig for Knowledge" was in Loch Modan). All picks use synced data and the synced random numbers.
  internal static class ContractSites
  {
    // The client's home: his seat control point, else his first control point.
    internal static bool HomeOf(player p, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      if (p == null)
      {
        return false;
      }

      var seat = FactionSurvival.SeatCpOf(p);
      var cp = seat != 0 ? AiApi.SafeCp(seat) : null;
      if (cp?.Unit == null)
      {
        var own = p.GetPlayerData().ControlPoints;
        cp = own.Count > 0 ? own[0] : null;
      }

      if (cp?.Unit == null)
      {
        return false;
      }

      x = GetUnitX(cp.Unit);
      y = GetUnitY(cp.Unit);
      return true;
    }

    internal static ControlPoint SeatOf(player p)
    {
      var seat = FactionSurvival.SeatCpOf(p);
      var cp = seat != 0 ? AiApi.SafeCp(seat) : null;
      return cp?.Unit == null ? null : cp;
    }

    // One of the `among` dig sites nearest to the client (never Uldum while the Veil hides it, never the same twice).
    internal static int SiteNear(player client, int among)
    {
      if (!HomeOf(client, out var hx, out var hy))
      {
        return Anchors.FindSite("Loch Modan");
      }

      var taken = new List<int>();
      for (var n = 0; n < among; n++)
      {
        var best = -1;
        var bestDist = 1e14f;
        for (var s = 0; s < Anchors.SiteCount; s++)
        {
          if (taken.Contains(s) || s == AdventurerState.LastSiteIndex
              || (Anchors.SiteNames[s] == "Uldum" && !UldumVeil.IsOpen))
          {
            continue;
          }

          var d = AdventurerUtil.DistSq(hx, hy, AnchorX(s, 0), AnchorY(s, 0));
          if (d < bestDist)
          {
            bestDist = d;
            best = s;
          }
        }

        if (best < 0)
        {
          break;
        }

        taken.Add(best);
      }

      return taken.Count == 0 ? 0 : taken[GetRandomInt(0, taken.Count - 1)];
    }

    internal static float AnchorX(int site, int anchor) => Anchors.AnchorX[site * Anchors.AnchorsPerSite + anchor];

    internal static float AnchorY(int site, int anchor) => Anchors.AnchorY[site * Anchors.AnchorsPerSite + anchor];

    // 0.89.2: "Ratchet (South Kalimdor)" -- the dig site or the control point beside the work
    internal static string PlaceName(ContractInstance c)
    {
      if (c.PlaceName != "")
      {
        return c.PlaceName;
      }

      var near = NearestCp(c.TargetX, c.TargetY, cp => true);
      var name = c.Site != "" ? c.Site : near == null ? "unknown ground" : near.Name;
      return near == null ? name : name + " (" + RegionsTable.RegionName(RegionsTable.RegionOf(near)) + ")";
    }

    // The control point nearest to (x, y) that `wanted` accepts.
    internal static ControlPoint NearestCp(float x, float y, System.Func<ControlPoint, bool> wanted)
    {
      ControlPoint best = null;
      var bestDist = 1e14f;
      var all = ControlPointManager.Instance.GetAllControlPoints();
      for (var i = 0; i < all.Count; i++)
      {
        var cp = all[i];
        if (cp?.Unit == null || RegionsTable.RegionOf(cp) == RegionsTable.OwnZone)
        {
          continue;
        }

        var d = AdventurerUtil.DistSq(x, y, GetUnitX(cp.Unit), GetUnitY(cp.Unit));
        if (d < bestDist && wanted(cp)) // the distance first: `wanted` may look at every unit of a camp
        {
          bestDist = d;
          best = cp;
        }
      }

      return best;
    }

    // OP-7, SC-2: the nearest control point of somebody the client fights
    internal static ControlPoint EnemyCpNear(player client, bool withTower)
    {
      if (!HomeOf(client, out var x, out var y))
      {
        return null;
      }

      return NearestCp(x, y, cp => IsRival(client, cp.Owner) && (!withTower || AdventurerUtil.IsAlive(cp.Defender)));
    }

    // "the other side" of a client: evil for a good one, good for the Legion team (undead Brann)
    internal static bool IsRival(player client, player other)
    {
      if (client == null || other == null || GetPlayerId(other) >= 24 || other == AdventurerState.Owner)
      {
        return false;
      }

      return other.GetPlayerData().Faction != null && Alignment.IsEvil(client) != Alignment.IsEvil(other)
             && !Diplomacy.IsIronforgeAlive(other);
    }

    // OP-4: a creep camp at a neutral control point: its leader = the strongest creep there
    internal static ControlPoint CampNear(player client, out unit leader)
    {
      leader = null;
      if (!HomeOf(client, out var x, out var y))
      {
        return null;
      }

      var cp = NearestCp(x, y, c => GetPlayerId(c.Owner) >= 24 && CampSize(c) >= 3);
      if (cp == null)
      {
        return null;
      }

      var best = 0f;
      var camp = CampOf(cp);
      for (var i = 0; i < camp.Count; i++)
      {
        var strength = GetUnitState(camp[i], UNIT_STATE_MAX_LIFE);
        if (strength > best)
        {
          best = strength;
          leader = camp[i];
        }
      }

      return leader == null ? null : cp;
    }

    private static int CampSize(ControlPoint cp) => CampOf(cp).Count;

    internal static List<unit> CampOf(ControlPoint cp)
    {
      var list = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, GetUnitX(cp.Unit), GetUnitY(cp.Unit), 1000f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (u != cp.Unit && u != cp.Defender && AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_STRUCTURE)
            && GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_AGGRESSIVE) && !BlzIsUnitInvulnerable(u))
        {
          list.Add(u);
        }
      }

      DestroyGroup(g);
      return list;
    }

    // OP-5: a good faction on the other side of the Thandol Span (null = nobody lives there)
    internal static player AcrossTheSpan(player client)
    {
      if (!HomeOf(client, out var cx, out var cy) || cx < 4000f)
      {
        return null;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (p != client && Diplomacy.MayHire(p) && HomeOf(p, out var x, out var y) && x > 4000f && y < 20000f
            && (y > 400f) != (cy > 400f))
        {
          return p;
        }
      }

      return null;
    }

    // TH-3: fighters of the client's enemies near his seat
    internal static int AttackersAt(player client, ControlPoint seat)
    {
      var n = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, GetUnitX(seat.Unit), GetUnitY(seat.Unit), 2200f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !IsUnitType(u, UNIT_TYPE_PEON)
            && GetPlayerId(GetOwningPlayer(u)) < 24 && IsUnitEnemy(u, client)
            && GetOwningPlayer(u) != AdventurerState.Owner)
        {
          n++;
        }
      }

      DestroyGroup(g);
      return n;
    }
  }
}
