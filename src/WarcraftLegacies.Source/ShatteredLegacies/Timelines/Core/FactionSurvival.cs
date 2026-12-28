using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ashtongue;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Centaur;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.DarkIron;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dragonmaw;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.88.0 (Item A): Universal conquest & no-wipeout survival engine.
  // - Every faction has a seat (its capital / HQ CP, or its Conquest seat once a fallback runs).
  // - When a standing faction without an unused fallback loses its last seat to an enemy, it becomes the conqueror's
  //   vassal and joins the conqueror's team via Conquest.Register.
  // - A faction with 0 town halls and 0 CPs for 60 s (after t >= 120 s) gets its fallback early if one is unused,
  //   or spawns a small refugee camp at its seat (180 s cooldown) so no faction is ever wiped out.
  internal static class FactionSurvival
  {
    private const float PollInterval = 5f;
    private const float GraceSeconds = 120f;
    private const float ZeroThreshold = 60f;
    private const float RefugeeCooldown = 180f;

    private static float _elapsed;
    private static readonly float[] _zeroSecs = new float[24];
    private static readonly float[] _lastRefugee = new float[24];
    private static readonly Dictionary<int, player> _seatOwner = new();
    private static Dictionary<string, int> _seats;
    private static HashSet<string> _noHallFactions;
    private static HashSet<int> _extraHalls;

    internal static void Setup()
    {
      LastConqueror.EnsureDeathTrigger();
      InitTables();
      for (var i = 0; i < 24; i++)
      {
        _lastRefugee[i] = -RefugeeCooldown;
      }

      AiApi.Every("faction survival", PollInterval, Tick);
    }

    private static void InitTables()
    {
      if (_seats != null)
      {
        return;
      }

      _seats = new Dictionary<string, int>
      {
        { "Stormwind", UNIT_N010_STORMWIND_CITY },
        { "Ironforge", UNIT_N015_IRONFORGE },
        { "Kul'tiras", UNIT_N01W_BORALUS },
        { "Dalaran", UNIT_N01B_DALARAN },
        { "Theramore", DungeonObjects.TheramoreIsle },
        { "Lordaeron", UNIT_N01G_LORDAERON_CITY },
        { "Quel'thalas", UNIT_N01O_SILVERMOON },
        { "Druids", UNIT_N01P_NORDRASSIL },
        { "Sentinels", UNIT_N09D_AUBERDINE },
        { "Orcish Horde", UNIT_N07P_ORGRIMMAR },
        { "Frostwolf", UNIT_N07P_ORGRIMMAR },
        { "Warsong", UNIT_N07P_ORGRIMMAR },
        { "Tauren Tribes", UNIT_N03M_THUNDERBLUFF },
        { ZandalariFaction.FactionName, UNIT_N02V_ECHO_ISLES },
        { ZandalariFaction.ZandalariName, UNIT_N050_ZULDAZAR },
        { "Scourge", UNIT_N04R_ICECROWN_CITADEL },
        { "Legion", DungeonObjects.LegionStronghold },
        { "Fel Horde", UNIT_N09Y_KIL_SORROW_FORTRESS },
        { "Illidan", UNIT_N00I_BLACK_TEMPLE },
        { "Black Empire", FourCC("nNya") },
        { "Ahn'qiraj", FourCC("nLSE") },
        { TwilightHammerFaction.FactionName, DungeonObjects.DeepholmCore },
        { "Sunfury", UNIT_N02O_NETHERSTORM },
        { "Gilneas", UNIT_N046_GILNEAS_CITY },
        { "Scarlet Crusade", UNIT_N02W_TYR_S_HAND },
        { "Corrupted Crusade", UNIT_N02W_TYR_S_HAND },
        { ForsakenConfig.Name, DungeonObjects.Undercity },
        { KezanEnterpriseConfig.Name, UNIT_N04Z_KEZAN },
        { DarkIronFaction.FactionName, DungeonObjects.ThroneRoom },
        { DragonmawFaction.FactionName, UNIT_N08T_DRAGONMAW_PORT },
        { AshtongueConfig.Name, UNIT_N00I_BLACK_TEMPLE },
        { AshtongueConfig.FinalName, UNIT_N00I_BLACK_TEMPLE },
        { NazjatarFaction.FactionName, DungeonObjects.EternalPalace },
        { "Skywall", UNIT_NVXP_THE_VORTEX_PINNACLE },
        { "The Exodar", UNIT_N0BL_EXODAR_REGALIS },
        { SatyrConfig.Name, SatyrConfig.SeatCp },
        { EtherealFaction.FactionName, UNIT_N02O_NETHERSTORM },
      };

      // Camp/hero-only fallbacks and factions that do not rely on standard town halls
      _noHallFactions = new HashSet<string>
      {
        EbonBladeFaction.FactionName,
        DefiasFaction.FactionName,
        CentaurFaction.FactionName,
        FurbolgFaction.FactionName,
        BrannFaction.FactionName,
      };

      _extraHalls = new HashSet<int>
      {
        UNIT_H010_JAINA_S_SANCTUM_DALARAN_OTHER,
        FourCC("hZiy"), // Throne of Thaurissan
        FourCC("u000"), // Frozen Throne
        DungeonObjects.ExodarShip,
        FourCC("oZk0"), FourCC("oZk1"), FourCC("oZk2"),
        FourCC("oZx0"), FourCC("oZx1"), FourCC("oZx2"),
        FourCC("oZm0"), FourCC("oZm1"), FourCC("oZm2"),
        FourCC("nZb0"), FourCC("nZb1"), FourCC("nZb2"),
        FourCC("uZf0"), FourCC("hZf0"), FourCC("hZf1"), FourCC("hZf2"),
        FourCC("oZw0"), FourCC("oZw1"), FourCC("oZw2"),
        FourCC("oZt0"), FourCC("oZt1"),
      };
    }

    internal static int SeatCpOf(player p)
    {
      if (p == null)
      {
        return 0;
      }

      var regSeat = Conquest.SeatOf(p);
      if (regSeat != 0)
      {
        return regSeat;
      }

      var fac = p.GetPlayerData().Faction;
      if (fac != null && _seats != null && _seats.TryGetValue(fac.Name, out var cpId))
      {
        return cpId;
      }

      return 0;
    }

    private static void Tick()
    {
      _elapsed += PollInterval;
      if (_elapsed < GraceSeconds)
      {
        SnapshotSeats();
        return;
      }

      for (var pid = 0; pid < 24; pid++)
      {
        var p = Player(pid);
        var pd = p.GetPlayerData();
        var fac = pd.Faction;
        if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated || !AiApi.IsActive(p)
            || fac.Name == BrannFaction.FactionName
            || SlotPool.RoleOf(pid) == SlotPool.RoleNazjatar)
        {
          _zeroSecs[pid] = 0f;
          continue;
        }

        var seatCp = SeatCpOf(p);
        var seatHolder = GetSeatHolder(seatCp);
        if (seatCp != 0)
        {
          TrackSeatChange(p, seatCp, seatHolder);
        }

        var hasUnusedFallback = TimelineSystem.HasUnusedFallback(p);

        // Standing faction whose last seat fell and has no unused fallback -> becomes conqueror's vassal immediately
        if (seatCp != 0 && !Conquest.HasRegistration(p) && !hasUnusedFallback
            && LastConqueror.IsEnemy(seatHolder, p))
        {
          Conquest.Register(p, seatCp, seatHolder);
        }

        if (_noHallFactions.Contains(fac.Name))
        {
          _zeroSecs[pid] = 0f;
          continue;
        }

        var cpCount = pd.ControlPoints.Count;
        if (cpCount > 0 || HasLivingHall(p))
        {
          _zeroSecs[pid] = 0f;
          continue;
        }

        _zeroSecs[pid] += PollInterval;
        if (_zeroSecs[pid] < ZeroThreshold)
        {
          continue;
        }

        _zeroSecs[pid] = 0f;
        if (hasUnusedFallback && TimelineSystem.TriggerEarlyFallback(p))
        {
          continue;
        }

        if (_elapsed - _lastRefugee[pid] >= RefugeeCooldown)
        {
          _lastRefugee[pid] = _elapsed;
          SpawnRefugeeBase(p, fac, seatCp, seatHolder);
        }
      }
    }

    private static void SnapshotSeats()
    {
      for (var pid = 0; pid < 24; pid++)
      {
        var seatCp = SeatCpOf(Player(pid));
        if (seatCp != 0)
        {
          _seatOwner[seatCp] = GetSeatHolder(seatCp);
        }
      }
    }

    private static player GetSeatHolder(int seatCp)
    {
      if (seatCp == 0)
      {
        return null;
      }

      var cp = AiApi.SafeCp(seatCp);
      return cp != null && cp.Unit != null ? GetOwningPlayer(cp.Unit) : null;
    }

    private static void TrackSeatChange(player owner, int seatCp, player nowHolder)
    {
      _seatOwner.TryGetValue(seatCp, out var prev);
      if (prev != nowHolder)
      {
        _seatOwner[seatCp] = nowHolder;
        if (LastConqueror.IsEnemy(nowHolder, owner))
        {
          LastConqueror.RecordBreaker(owner, nowHolder);
        }
      }
    }

    private static bool HasLivingHall(player p)
    {
      var found = false;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        if (IsUnitType(u, UNIT_TYPE_TOWNHALL) || _extraHalls.Contains(GetUnitTypeId(u)))
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }

    private static void SpawnRefugeeBase(player p, Faction fac, int seatCp, player seatHolder)
    {
      // Ensure vassalization first if an enemy holds the seat so refugees spawn on their new master's side
      if (seatCp != 0 && !Conquest.HasRegistration(p) && LastConqueror.IsEnemy(seatHolder, p))
      {
        Conquest.Register(p, seatCp, seatHolder);
      }

      var sx = 0f;
      var sy = 0f;
      var hasSpot = false;
      var cp = seatCp != 0 ? AiApi.SafeCp(seatCp) : null;
      if (cp != null && cp.Unit != null)
      {
        sx = GetUnitX(cp.Unit);
        sy = GetUnitY(cp.Unit);
        hasSpot = true;
      }
      else
      {
        sx = GetStartLocationX(GetPlayerStartLocation(p));
        sy = GetStartLocationY(GetPlayerStartLocation(p));
        hasSpot = true;
      }

      if (!hasSpot)
      {
        return;
      }

      FindOpenSpot(sx, sy, out var bx, out var by);
      GetRefugeeKit(p, out var hallType, out var workerType, out var fighterType);
      CreateUnit(p, hallType, bx, by, 270f);
      CreateUnit(p, workerType, bx + 160f, by, 270f);
      CreateUnit(p, workerType, bx - 160f, by, 270f);
      CreateUnit(p, fighterType, bx, by - 160f, 270f);
      CreateUnit(p, fighterType, bx + 120f, by - 160f, 270f);
      CreateUnit(p, fighterType, bx - 120f, by - 160f, 270f);
      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 150);

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15,
          "|cffffcc00" + fac.Name + "|r rallies a refugee camp near its seat and fights on!");
      }

      AiApi.LogPin("refugee base spawned: P" + I2S(GetPlayerId(p)) + " " + fac.Name
                   + " at " + I2S(R2I(bx)) + "," + I2S(R2I(by)));
    }

    private static void GetRefugeeKit(player p, out int hall, out int worker, out int fighter)
    {
      var race = GetPlayerRace(p);
      if (race == RACE_ORC)
      {
        hall = FourCC("ogre");
        worker = FourCC("opeo");
        fighter = FourCC("ogru");
      }
      else if (race == RACE_UNDEAD)
      {
        hall = FourCC("unpl");
        worker = FourCC("uaco");
        fighter = FourCC("ugho");
      }
      else if (race == RACE_NIGHTELF)
      {
        hall = FourCC("etol");
        worker = FourCC("ewsp");
        fighter = FourCC("earc");
      }
      else
      {
        hall = FourCC("htow");
        worker = FourCC("hpea");
        fighter = FourCC("hfoo");
      }
    }

    internal static void FindOpenSpot(float cx, float cy, out float ox, out float oy)
    {
      for (var r = 256f; r <= 960f; r += 128f)
      {
        for (var k = 0; k < 12; k++)
        {
          var a = k * 0.5235988f;
          var x = cx + r * Cos(a);
          var y = cy + r * Sin(a);
          if (!IsTerrainPathable(x, y, PATHING_TYPE_WALKABILITY)
              && !IsTerrainPathable(x + 96f, y, PATHING_TYPE_WALKABILITY)
              && !IsTerrainPathable(x - 96f, y, PATHING_TYPE_WALKABILITY)
              && !IsTerrainPathable(x, y + 96f, PATHING_TYPE_WALKABILITY)
              && !IsTerrainPathable(x, y - 96f, PATHING_TYPE_WALKABILITY))
          {
            ox = x;
            oy = y;
            return;
          }
        }
      }

      ox = cx;
      oy = cy;
    }
  }
}
