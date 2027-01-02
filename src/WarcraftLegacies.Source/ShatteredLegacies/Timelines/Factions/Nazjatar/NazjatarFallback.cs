using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.PreplacedWidgets;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar
{
  // 0.84.0 (maintainer): Sentinels -> the NAGA OF AZSHARA in the Nazjatar dungeon (Dungeons/VoidDungeons). Trigger:
  // Auberdine and Feathermoon Stronghold lost (the catalog's Hq). Replaces Maiev's "Chase Illidan to Outland" as the
  // Sentinels' fallback (Maiev's return becomes a sub-path later, TODO.md).
  // - map setup (+1 s): the naga's base stands in Nazjatar where the 24p map preplaced it -- Neutral Extra, visible and
  //   invulnerable; the dungeon's gates stay shut. Whoever destroys or takes a Sentinels HQ last is recorded.
  // - run: the Sentinels' units are left behind, the base is theirs, the gates open, the Eternal Palace is theirs
  //   (0.87.0: the other three CPs are guarded by creeps)
  //   (the Eternal Palace whoever holds it), Lady Naz'jar, 5 Mur'gul Slaves and an army; a VASSAL of whoever holds the
  //   Eternal Palace (at the start: the Sentinels' conqueror), never defeated, its temples indestructible.
  internal static class NazjatarFallback
  {
    internal const float StartX = 11140f; // 0.81.1: + 32640, - 1024 (between Outland and Argus)
    internal const float StartY = -30224f;
    internal static readonly ExclusivePath Path = new("Naga of Azshara", Prepare, Run, StartX, StartY);

    private static readonly int[] HallTypes =
    {
      NazjatarObjects.TempleOfAzshara, NazjatarObjects.PillarOfWaves, NazjatarObjects.MonumentOfCurrents,
      NazjatarObjects.TempleOfTides
    };

    // the 24p map's naga base in Nazjatar (its spots moved with the dungeon: x - 31104, y + 512)
    private static readonly int[] BaseTypes =
    {
      NazjatarObjects.TempleOfAzshara, NazjatarObjects.PillarOfWaves, NazjatarObjects.AltarOfTheDepths,
      NazjatarObjects.ShrineOfAzshara, NazjatarObjects.RoyalPyramid, NazjatarObjects.DepthVoidPortal,
      NazjatarObjects.DeepSeaVault, NazjatarObjects.FirstGuardian,
      NazjatarObjects.SpawningGrounds, NazjatarObjects.SpawningGrounds,
      NazjatarObjects.CoralBed, NazjatarObjects.CoralBed, NazjatarObjects.CoralBed, NazjatarObjects.CoralBed,
      NazjatarObjects.CoralBed, NazjatarObjects.CoralBed, NazjatarObjects.CoralBed, NazjatarObjects.CoralBed,
      NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian,
      NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian,
      NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian,
      NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian, NazjatarObjects.TidalGuardian,
    };

    private static readonly float[] BaseX =
    {
      10112f, 13632f, 12320f, 11552f, 9888f, 10784f, 10752f, 10828f,
      9952f, 11296f,
      9728f, 9920f, 10048f, 10304f, 10560f, 11520f, 11584f, 12352f,
      9792f, 9984f, 10432f, 10560f, 10944f, 10944f,
      11200f, 11200f, 11648f, 11904f, 11968f, 9856f,
    };

    private static readonly float[] BaseY =
    {
      -31296f, -31552f, -30624f, -30624f, -29088f, -29088f, -29952f, -30561f,
      -28064f, -28192f,
      -29824f, -28608f, -28800f, -28480f, -28032f, -31744f, -28224f, -31744f,
      -31104f, -30528f, -31552f, -30528f, -31488f, -30912f,
      -31616f, -28608f, -29568f, -29824f, -28736f, -30208f,
    };

    private static readonly int[] ArmyTypes =
    {
      NazjatarObjects.NagaIncursor, NazjatarObjects.Deepseer, NazjatarObjects.Bloodkin, NazjatarObjects.NagaSeaWitch
    };

    private static readonly int[] ArmyCounts = { 12, 4, 4, 2 };
    private static readonly List<unit> _base = new();
    internal static bool IsPermanentFallbackActive;

    internal const string ArrivalText =
      "|cffffcc00N'Zoth has fallen.|r Queen Azshara was the Old God's chosen consort -- with her master broken, she "
      + "looks for new ways and new allies. The gates of Nazjatar open, and the naga swear themselves to N'Zoth's "
      + "slayer -- then to whoever holds the Eternal Palace.";

    private static readonly List<unit> _beachhead = new();
    private static readonly List<unit> _towers = new();
    private static readonly Dictionary<int, List<unit>> _districts = new();
    private static readonly HashSet<int> _claimedDistricts = new();
    private static readonly List<trigger> _wakeTriggers = new();
    private static readonly int ExploitSeaFloor = FourCC("RZb3");
    private static readonly int BuildEmpire = FourCC("RZb4");
    private static readonly int[] SeaFloorItems =
    {
      FourCC("rat9"), // Claws of Attack +9
      FourCC("ratc"), // Claws of Attack +12
      FourCC("rde3"), // Ring of Protection +4
      FourCC("rde4"), // Ring of Protection +5
      FourCC("rin1"), // Mantle of Intelligence +3
      FourCC("rst1"), // Gauntlets of Ogre Strength +3
      FourCC("rag1"), // Slippers of Agility +3
      FourCC("rwiz"), // Sobi Mask
      FourCC("rhth"), // Khadgar's Gem of Health
      FourCC("pmna"), // Pendant of Mana
      FourCC("belv"), // Boots of Quel'Thalas +6
      FourCC("bgst"), // Belt of Giant Strength +6
      FourCC("ciri"), // Robe of the Magi +6
      FourCC("wolg"), // Wirt's Other Leg
    };

    private static int DistrictOf(int idx)
    {
      // Beachhead (Eternal Palace): Temple of Azshara [0], Altar [2], Shrine [3], DeepSeaVault [6],
      // FirstGuardian [7], SpawningGrounds [9], 2 CoralBeds [10,15].
      // Heart of Azeroth district: PillarOfWaves [1], RoyalPyramid [4], CoralBed [17].
      // Gishan Cavern district: DepthVoidPortal [5], SpawningGrounds [8], CoralBeds [11,12,13,14,16].
      // Note: all TidalGuardian towers (nZba) are held back for "Build the Empire" (RZb4).
      if (idx == 1 || idx == 4 || idx == 17)
      {
        return DungeonObjects.HeartOfAzeroth;
      }

      if (idx == 5 || idx == 8 || idx == 11 || idx == 12 || idx == 13 || idx == 14 || idx == 16)
      {
        return DungeonObjects.GishanCavern;
      }

      return DungeonObjects.EternalPalace;
    }

    private static void Prepare()
    {
      var t = CreateTimer();
      TimerStart(t, 1f, false, () =>
      {
        DestroyTimer(t);
        BuildDormantBaseUnits();
      });
      LastConqueror.Watch(UNIT_U01Z_OLD_GOD_NZOTH, "Black Empire");
    }

    // 0.89.0 (7.4): builds or rebuilds the Neutral Extra invulnerable dormant base from BaseTypes/BaseX/BaseY.
    internal static void RebuildDormantBase()
    {
      for (var i = 0; i < _wakeTriggers.Count; i++)
      {
        if (_wakeTriggers[i] != null)
        {
          DestroyTrigger(_wakeTriggers[i]);
        }
      }

      _wakeTriggers.Clear();
      for (var i = 0; i < _base.Count; i++)
      {
        var u = _base[i];
        if (u != null && GetUnitTypeId(u) != 0)
        {
          RemoveUnit(u);
        }
      }

      _base.Clear();
      _beachhead.Clear();
      _towers.Clear();
      _districts.Clear();
      _claimedDistricts.Clear();
      BuildDormantBaseUnits();
    }

    private static void BuildDormantBaseUnits()
    {
      var waiting = Player(26); // Neutral Extra: WL cleans up Neutral Passive units in its regions (README)
      for (var i = 0; i < BaseTypes.Length; i++)
      {
        var u = CreateUnit(waiting, BaseTypes[i], BaseX[i], BaseY[i], 270f);
        SetUnitInvulnerable(u, true);
        _base.Add(u);
        if (BaseTypes[i] == NazjatarObjects.TidalGuardian)
        {
          _towers.Add(u);
          continue;
        }

        var district = DistrictOf(i);
        if (district == DungeonObjects.EternalPalace)
        {
          _beachhead.Add(u);
        }
        else
        {
          if (!_districts.TryGetValue(district, out var list))
          {
            list = new List<unit>();
            _districts[district] = list;
          }
          list.Add(u);
        }
      }
    }

    // 0.89.0 (7.4): shared setup for both Black Empire's permanent fallback and Awakened Nazjatar's temporary bot wake.
    internal static void GrantBaseAndArmy(player p)
    {
      for (var i = 0; i < _beachhead.Count; i++)
      {
        var u = _beachhead[i];
        if (u != null && GetUnitTypeId(u) != 0)
        {
          SetUnitOwner(u, p, true);
          SetUnitInvulnerable(u, IsHall(u));
        }
      }

      WatchDistrictCp(p, DungeonObjects.HeartOfAzeroth, "Heart of Azeroth");
      WatchDistrictCp(p, DungeonObjects.GishanCavern, "Gishan Cavern");
      WatchTempleResearches(p);

      VoidDungeons.Open(VoidDungeons.Nazjatar);
      StartCps.Force(p, DungeonObjects.EternalPalace); // 0.87.0: the seat only -- the other three are guarded by creeps
      var s = NazjatarObjects.MurgulSlave;
      Spawn.Units(p, 10840f, -30624f, new[] { s, s, s, s, s, NazjatarObjects.LadyNazjar });
      var army = new List<int>();
      for (var k = 0; k < ArmyTypes.Length; k++)
      {
        for (var i = 0; i < ArmyCounts[k]; i++)
        {
          army.Add(ArmyTypes[k]);
        }
      }

      Spawn.Units(p, 11040f, -30824f, army.ToArray());
      ProtectHalls(p);
    }

    private static void Run(player p, TurningPointDef def)
    {
      // 0.89.0 (7.4): if N'Zoth falls while temporary Awakened Nazjatar is awake, send them home first so Black Empire gets a fresh base
      if (NazjatarAlarmBot.IsAwake)
      {
        NazjatarAlarmBot.GoHomeNow("N'Zoth has fallen -- temporary alarm host recalled.");
      }

      IsPermanentFallbackActive = true;
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      var naga = new NazjatarFaction();
      SwapFaction.Run(p, naga);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);
      GrantBaseAndArmy(p);

      var oldTeam = p.GetPlayerData().Team;
      var overlord = LastConqueror.ResolveMaster(p, "Black Empire", oldTeam, DungeonObjects.EternalPalace);
      Conquest.Register(p, DungeonObjects.EternalPalace, overlord);
      RosterSwap.Announce(ArrivalText);

      p.RepositionCamera(new Point(10840f, -30624f));
      AiApi.LogPin("Black Empire fallback -> Nazjatar" + (overlord != null ? ", slayer P" + I2S(GetPlayerId(overlord))
        : ", no slayer"));
    }

    private static void WatchDistrictCp(player p, int cpType, string districtName)
    {
      var cp = AiApi.SafeCp(cpType);
      if (cp == null || cp.Unit == null)
      {
        return;
      }

      var t = CreateTrigger();
      _wakeTriggers.Add(t);
      TriggerRegisterUnitEvent(t, cp.Unit, EVENT_UNIT_CHANGE_OWNER);
      TriggerAddAction(t, () =>
      {
        if (GetOwningPlayer(cp.Unit) != p || !_claimedDistricts.Add(cpType))
        {
          return;
        }

        if (_districts.TryGetValue(cpType, out var list))
        {
          var count = 0;
          for (var i = 0; i < list.Count; i++)
          {
            var u = list[i];
            if (GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
            {
              SetUnitOwner(u, p, true);
              SetUnitInvulnerable(u, IsHall(u));
              count++;
            }
          }

          DisplayTimedTextToPlayer(p, 0, 0, 12f,
            "|cff33ccff" + districtName + " reclaimed!|r " + I2S(count) + " Naga structures join your command.");
          AiApi.LogPin("Nazjatar reclaimed " + districtName + ": " + I2S(count) + " structures -> P" + I2S(GetPlayerId(p)));
        }
      });
    }

    private static void WatchTempleResearches(player p)
    {
      var t = CreateTrigger();
      _wakeTriggers.Add(t);
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      TriggerAddAction(t, () => AiApi.Safe("nazjatar temple research", () =>
      {
        var res = GetResearched();
        if (res == ExploitSeaFloor)
        {
          var count = GetRandomInt(5, 7);
          var spawned = 0;
          for (var attempt = 0; attempt < 40 && spawned < count; attempt++)
          {
            var ix = GetRandomReal(10240f, 13840f);
            var iy = GetRandomReal(-31424f, -27824f);
            if (IsTerrainPathable(ix, iy, PATHING_TYPE_WALKABILITY))
            {
              continue;
            }

            var itemId = SeaFloorItems[GetRandomInt(0, SeaFloorItems.Length - 1)];
            CreateItem(itemId, ix, iy);
            spawned++;
          }

          DisplayTimedTextToPlayer(p, 0, 0, 12f,
            "|cff33ccffExploit the Sea Floor:|r " + I2S(spawned) + " sunken treasures have surfaced across Nazjatar!");
          AiApi.LogPin("Nazjatar Exploit the Sea Floor: spawned " + I2S(spawned) + " items");
        }
        else if (res == BuildEmpire)
        {
          var granted = 0;
          for (var i = 0; i < _towers.Count; i++)
          {
            var u = _towers[i];
            if (GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
            {
              SetUnitOwner(u, p, true);
              SetUnitInvulnerable(u, false);
              granted++;
            }
          }

          DisplayTimedTextToPlayer(p, 0, 0, 12f,
            "|cff33ccffBuild the Empire:|r " + I2S(granted) + " Tidal Guardian towers awaken across Nazjatar!");
          AiApi.LogPin("Nazjatar Build the Empire: granted " + I2S(granted) + " towers");
        }
      }));
    }

    private static bool IsHall(unit u)
    {
      var t = GetUnitTypeId(u);
      for (var i = 0; i < HallTypes.Length; i++)
      {
        if (HallTypes[i] == t)
        {
          return true;
        }
      }

      return false;
    }

    private static void ProtectHalls(player p)
    {
      var grp = CreateGroup();
      GroupEnumUnitsOfPlayer(grp, p, null);
      unit u;
      while ((u = FirstOfGroup(grp)) != null)
      {
        GroupRemoveUnit(grp, u);
        if (IsHall(u))
        {
          SetUnitInvulnerable(u, true);
        }
      }

      DestroyGroup(grp);
      var t = CreateTrigger();
      _wakeTriggers.Add(t);
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_CONSTRUCT_FINISH, null);
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_UPGRADE_FINISH, null);
      TriggerRegisterPlayerUnitEvent(t, p, EVENT_PLAYER_UNIT_CHANGE_OWNER, null);
      TriggerAddAction(t, () =>
      {
        var trgUnit = GetTriggerEventId() == EVENT_PLAYER_UNIT_CONSTRUCT_FINISH ? GetConstructedStructure() : GetTriggerUnit();
        if (trgUnit != null && GetOwningPlayer(trgUnit) == p && IsHall(trgUnit))
        {
          SetUnitInvulnerable(trgUnit, true);
        }
      });
    }
  }
}
