using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Harpy
{
  // 0.85.0 (maintainer): Black Empire -> the HARPIES of Stonetalon. Trigger: N'Zoth lost (the catalog's Hq).
  // Lore: capturing the Harpy Roost means defeating the Void-Touched Matriarch and claiming her Resonance Totem. Once
  // the Old God's psychic tether is severed, the harpies enter a state of Magical Thralldom and imprint on the magic
  // and banner of whichever commander shattered their old master.
  // - map setup: WL's harpy nests at Stonetalon (Neutral Passive) stay visible and become indestructible; N'Zoth's
  //   slayer is recorded.
  // - run: the Black Empire's units are left behind; the nests become theirs -- Harpy Nests (harpies, Flight research,
  //   food) and, the one at the heart of the colony, the Harpy Roost hut (Storm-hags, the four matriarch heroes);
  //   Stonetalon Peak is theirs; Serena Bloodfeather spawns at the Harpy Roost hut with a flock.
  // - seat: the movable, conquerable Broodmother (Prison Wagon) beside the nests (CaptureSeat + Conquest).
  //   Whoever holds her controls the wagon; autonomous flying scavengers collect corpses within 1500 range and feed
  //   her (3 corpses = 1 vulnerable Harpy Egg that hatches in 15s, up to 60 food).
  internal static class HarpyFallback
  {
    internal const float RoostX = -18505f; // the heart of the colony
    internal const float RoostY = 987f;
    internal static readonly ExclusivePath Path = new("Harpies", Prepare, Run, RoostX, RoostY);
    private const float BroodX = -18300f; // 0.88.0: the Broodmother's cage, by the nests (map_query: open ground)
    private const float BroodY = 1200f;
    private const string BroodText = "|cffffcc00The Broodmother's cage is taken!|r The harpies of Stonetalon follow "
                                     + "her new keeper: {0}.";
    private static CaptureSeat _broodmother;
    private static readonly List<unit> _nests = new();
    internal static unit RoostUnit;
    internal static float RoostSpawnX = RoostX;
    internal static float RoostSpawnY = RoostY;

    private static readonly int[] Flock =
    {
      HarpyObjects.Scout, HarpyObjects.Scout, HarpyObjects.Scout, HarpyObjects.Scout, HarpyObjects.Scout,
      HarpyObjects.Scout, HarpyObjects.Rogue, HarpyObjects.Rogue, HarpyObjects.Rogue, HarpyObjects.Rogue,
      HarpyObjects.Windwitch, HarpyObjects.Windwitch, HarpyObjects.Spiritweaver
    };

    internal const string ArrivalText =
      "|cffffcc00N'Zoth has fallen.|r At Stonetalon the Void-Touched Matriarch shrieks her last and her Resonance Totem "
      + "cracks. With the Old God's tether severed the harpies fall into Magical Thralldom -- they imprint on the banner "
      + "of the one who shattered their old master.";

    private static void Prepare()
    {
      LastConqueror.Watch(UNIT_U01Z_OLD_GOD_NZOTH, "Black Empire");
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, RoostX, RoostY, 2000f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_PASSIVE) && GetUnitTypeId(u) == FourCC("nhns"))
        {
          SetUnitInvulnerable(u, true);
          _nests.Add(u);
        }
      }

      DestroyGroup(g);
    }

    private static void Run(player p, TurningPointDef def)
    {
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      var harpies = new HarpyFaction();
      SwapFaction.Run(p, harpies);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);
      TakeNests(p);
      StartCps.Force(p, UNIT_N01U_STONETALON_PEAK);
      SpawnAtHut(p, HarpyObjects.Serena, 1);
      Spawn.Units(p, RoostSpawnX + 256f, RoostSpawnY - 220f, Flock);
      var overlord = LastConqueror.Of("Black Empire");
      var keeper = overlord != null && GetPlayerId(overlord) < 24 && overlord != p ? overlord : p;
      // The seat is THE BROODMOTHER -- a movable caged hostage (Prison Wagon) controlled by whoever holds her;
      // bringing her to 0 life transfers ownership and the harpies' loyalty (CaptureSeat + Conquest).
      var brood = CreateUnit(keeper, Objects088.Broodmother, BroodX, BroodY, 270f);
      _broodmother = new CaptureSeat(brood, keeper, BroodText, true, p);
      Conquest.Register(p, _ => _broodmother.Holder, overlord != p ? overlord : null, true);
      HarpyBroodmother.Start(p, brood);
      ProtectNests(p);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20, ArrivalText);
      }

      p.RepositionCamera(new Point(RoostSpawnX, RoostSpawnY));
      AiApi.LogPin("Black Empire fallback -> Harpies" + (overlord != null ? ", conqueror P"
        + I2S(GetPlayerId(overlord)) : ", no conqueror"));
    }

    // Spawns a Harpy hero beside the central Harpy Roost hut.
    internal static unit SpawnAtHut(player p, int heroType, int level)
    {
      if (p == null)
      {
        return null;
      }

      var x = RoostUnit != null && GetUnitTypeId(RoostUnit) != 0 ? GetUnitX(RoostUnit) : RoostSpawnX;
      var y = (RoostUnit != null && GetUnitTypeId(RoostUnit) != 0 ? GetUnitY(RoostUnit) : RoostSpawnY) - 200f;
      var hero = CreateUnit(p, heroType, x, y, 270f);
      if (level > 1)
      {
        SetHeroLevel(hero, level, false);
      }

      return hero;
    }

    // WL's nests become the faction's: the one nearest the colony's heart is the Roost hut
    private static void TakeNests(player p)
    {
      unit roost = null;
      var best = float.MaxValue;
      for (var i = 0; i < _nests.Count; i++)
      {
        var n = _nests[i];
        if (GetUnitTypeId(n) == 0)
        {
          continue;
        }

        var dx = GetUnitX(n) - RoostX;
        var dy = GetUnitY(n) - RoostY;
        if (dx * dx + dy * dy < best)
        {
          best = dx * dx + dy * dy;
          roost = n;
        }
      }

      for (var i = 0; i < _nests.Count; i++)
      {
        var n = _nests[i];
        if (GetUnitTypeId(n) == 0)
        {
          continue;
        }

        float x = GetUnitX(n), y = GetUnitY(n);
        var isRoost = n == roost;
        RemoveUnit(n);
        var made = CreateUnit(p, isRoost ? HarpyObjects.Roost : HarpyObjects.Nest, x, y, 270f);
        SetUnitInvulnerable(made, true);
        if (isRoost)
        {
          RoostUnit = made;
          RoostSpawnX = x;
          RoostSpawnY = y;
        }
      }
    }

    private static void ProtectNests(player p)
    {
      var t = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_CHANGE_OWNER, null);
      TriggerAddAction(t, () =>
      {
        var u = GetTriggerUnit();
        var type = GetUnitTypeId(u);
        if (GetOwningPlayer(u) == p && (type == HarpyObjects.Nest || type == HarpyObjects.Roost))
        {
          SetUnitInvulnerable(u, true);
        }
      });
    }
  }
}
