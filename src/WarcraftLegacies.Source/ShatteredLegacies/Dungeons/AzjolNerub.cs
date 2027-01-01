using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Ahnqiraj.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.FactionBased;
using WarcraftLegacies.Source.Objectives.QuestBased;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;

namespace WarcraftLegacies.Source.ShatteredLegacies.Dungeons
{
  // 0.81.2 (maintainer): the Spider Kingdom's seat. Azjol-Nerub lies at the bottom of the void (VoidDungeons: its door
  // to Northrend by Sapphiron's lair, open from the start); the Nerubian Tunnels lead into it from Ahn'Qiraj. The
  // Spider Throne (content_0812.py: a building that trains nerubians for its master, 10 food) stands in its throne
  // hall, Neutral Passive and invulnerable until someone wins it -- contested by two quests:
  //   - the Scourge, early: WL's "War of the Spider" also asks for the Azjol-Nerub CP (in front of the throne) and
  //     hands over the throne ([SL] edit of Factions/Scourge/Quests/QuestSpiderWar.cs);
  //   - Ahn'Qiraj, late: "The Sundered Tunnels" (turn 16) opens the tunnels (Seals), "Reclaim Azjol-Nerub" (hold the
  //     Azjol-Nerub CP) takes the throne -- also from the Scourge.
  // 0.81.3 (maintainer):
  //   - the throne is twice the size; Queen Nezar'Azret guards it as a boss (Impale, Web; spiderlings below half her
  //     life; she drops the Orb of Venom);
  //   - the Scourge start with 6 crypt fiends (ScourgeObjectInfo); the throne lifts that limit while they hold it.
  //     War of the Spider has no turn limit any more;
  //   - Ahn'Qiraj trains up to 3 spider lords at the throne (the others 4);
  //   - the tunnels: "The Sundered Tunnels" needs the War of the Shifting Sands (Nordrassil) and four of the swarm
  //     digging at the sealed wall for 90 seconds; three Aqir Waystones (invulnerable) along the tunnels -- once one of
  //     the swarm reaches a waystone, Ahn'Qiraj's units move at double speed in its section;
  //   - "Reunited Azj'Aqir" (was Reclaim Azjol-Nerub): the throne, and +10% attack speed and +1 armour for all of
  //     Ahn'Qiraj's units;
  //   - a second door in the gate hall: the Icecrown wall between two spider statues (Icecrown Glacier).
  internal static class AzjolNerubSeat
  {
    internal const float ThroneX = -19968f; // 0.86.0 (I31): centered on throne hall (open ground +-256)
    internal const float ThroneY = -25740f;
    private const string AhnqirajName = "Ahn'qiraj";

    private static unit _throne;
    private static Faction _master;
    private static AiRepeat _clearPoll;

    internal static unit Throne => _throne;

    // 0.83.0 (I20): expanded gate hall east by +1280 so the two doors stand 1280 apart (Sapphiron -15620, Icecrown -14340)
    // 0.83.1 (maintainer): the second exit on the kingdom's left (west) side instead -- the ruined archway (D02F
    // "Archway Ruined Dark") by the wall at (-19923, -28970); arrivals 256 south of it (walkable)
    private const float IcecrownInnerX = -19923f;
    private const float IcecrownInnerY = -28970f;
    private const float IcecrownOuterX = -5547f;
    private const float IcecrownOuterY = 23800f;
    private const int CryptFiendExtra = 194; // 6 -> 200 (Unlimited)

    // 0.83.0 (I23): Throne Hall bounds for neutral-hostile clear check before the throne turns vulnerable
    private const float HallMinX = -21200f;
    private const float HallMaxX = -18800f;
    private const float HallMinY = -26350f;
    private const float HallMaxY = -25400f;

    internal static void Setup()
    {
      _throne = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0812.SpiderThrone, ThroneX, ThroneY, 270f);
      SetUnitInvulnerable(_throne, true);
      IcecrownDoor();
      NezarAzret.Setup();
      AqirWaystones.Setup();
      var t = CreateTimer();
      TimerStart(t, 0.5f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("azjol-nerub quests", () =>
        {
          if (FactionManager.TryGetFactionByName(AhnqirajName, out var aq))
          {
            aq.ModObjectLimit(FourCC("RZ72"), 3);
            var tunnels = aq.AddQuest(new QuestSunderedTunnels());
            aq.AddQuest(new QuestReclaimAzjolNerub(tunnels));
          }
        });
      });
    }

    // a quest won the throne: it changes hands (with the nerubian limits), and can be fought over from now on
    internal static void Award(Faction faction)
    {
      var p = faction?.Player;
      if (p == null || _throne == null || GetUnitTypeId(_throne) == 0 || GetUnitState(_throne, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      if (_master == faction)
      {
        return;
      }

      for (var i = 0; i < Objects0893.SpiderThroneUnits.Length; i++)
      {
        _master?.ModObjectLimit(Objects0893.SpiderThroneUnits[i], -Limit(_master, i));
        faction.ModObjectLimit(Objects0893.SpiderThroneUnits[i], Limit(faction, i));
      }

      // the Scourge's crypt fiends: 6 without the throne, no limit with it
      if (_master != null && IsScourge(_master))
      {
        _master.ModObjectLimit(UNIT_UCRY_CRYPT_FIEND_SCOURGE, -CryptFiendExtra);
      }

      if (IsScourge(faction))
      {
        faction.ModObjectLimit(UNIT_UCRY_CRYPT_FIEND_SCOURGE, CryptFiendExtra);
      }

      _master = faction;
      SetUnitOwner(_throne, p, true);
      // 0.83.0 (I23): keep the throne invulnerable while Neutral Hostile creeps (Queen Nezar'Azret & brood) live in the hall
      if (_clearPoll != null)
      {
        _clearPoll.Stop();
        _clearPoll = null;
      }

      if (HasHostileCreepsInHall())
      {
        SetUnitInvulnerable(_throne, true);
        _clearPoll = AiApi.Every("azjol throne clear", 2f, () =>
        {
          if (_throne == null || GetUnitTypeId(_throne) == 0 || GetUnitState(_throne, UNIT_STATE_LIFE) <= 0.405f)
          {
            _clearPoll?.Stop();
            _clearPoll = null;
            return;
          }

          if (!HasHostileCreepsInHall())
          {
            SetUnitInvulnerable(_throne, false);
            _clearPoll?.Stop();
            _clearPoll = null;
          }
        });
      }
      else
      {
        SetUnitInvulnerable(_throne, false);
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cffffcc00The Spider Throne of Azjol-Nerub|r now answers to " + faction.Name + ".");
      }
    }

    private static bool HasHostileCreepsInHall()
    {
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, hostile, null);
      var found = false;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_STRUCTURE) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var x = GetUnitX(u);
        var y = GetUnitY(u);
        if (x >= HallMinX && x <= HallMaxX && y >= HallMinY && y <= HallMaxY)
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }

    // Ahn'Qiraj: 3 Crypt Lords, Scourge/others: 4; Viziers 4, Seers 4, Warriors 12
    private static int Limit(Faction f, int i) =>
      f.Name == AhnqirajName && Objects0893.SpiderThroneUnits[i] == Objects0893.CryptLord ? 3 : Objects0893.SpiderThroneLimits[i];

    private static bool IsScourge(Faction f) => f.Name == "Scourge";

    private static void IcecrownDoor()
    {
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var inner = CreateUnit(passive, DungeonObjects.RuneDoor, IcecrownInnerX, IcecrownInnerY, 270f);
      var outer = CreateUnit(passive, DungeonObjects.RuneDoor, IcecrownOuterX, IcecrownOuterY, 270f);
      SetUnitInvulnerable(inner, true);
      SetUnitInvulnerable(outer, true);
      WaygateSetDestination(inner, IcecrownOuterX, IcecrownOuterY - 256f);
      WaygateActivate(inner, true);
      WaygateSetDestination(outer, IcecrownInnerX, IcecrownInnerY - 256f);
      WaygateActivate(outer, true);
    }
  }

  // 0.81.3 (maintainer): Queen Nezar'Azret, by the throne (void_layout_0813.py), is a boss -- twice the life, Impale and
  // Web (content_0813.py); below half her life her brood hatches; she drops the Orb of Venom.
  internal static class NezarAzret
  {
    private static readonly int[] Brood = { FourCC("nspb"), FourCC("nspb"), FourCC("nspr"), FourCC("nspr") };

    internal static void Setup()
    {
      if (!MacroTools.PreplacedWidgets.AllPreplacedWidgets.Units.TryGetAll(UNIT_N074_QUEEN_NEZAR_AZRET, out var all)
          || all.Count == 0)
      {
        return;
      }

      var queen = all[0];
      var hatched = false;
      AiRepeat t = null;
      t = AiApi.Every("nezar'azret", 1f, () =>
      {
        if (GetUnitTypeId(queen) == 0 || GetUnitState(queen, UNIT_STATE_LIFE) <= 0.405f)
        {
          t.Stop();
          return;
        }

        if (!hatched && GetUnitState(queen, UNIT_STATE_LIFE) < 0.5f * GetUnitState(queen, UNIT_STATE_MAX_LIFE))
        {
          hatched = true;
          var x = GetUnitX(queen);
          var y = GetUnitY(queen);
          for (var i = 0; i < Brood.Length; i++)
          {
            var a = i * 1.5708f;
            var s = CreateUnit(GetOwningPlayer(queen), Brood[i], x + 180f * Cos(a), y + 180f * Sin(a), a * 57.3f);
            DestroyEffect(AddSpecialEffectTarget("Objects\\Spawnmodels\\Undead\\CryptFiendEggsack\\CryptFiendEggsack.mdl", s, "origin"));
          }
        }
      });

      var death = CreateTrigger();
      TriggerRegisterUnitEvent(death, queen, EVENT_UNIT_DEATH);
      TriggerAddAction(death, () =>
      {
        CreateItem(ITEM_OVEN_ORB_OF_VENOM, GetUnitX(queen), GetUnitY(queen));
        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 12f, "|cffffcc00Queen Nezar'Azret|r has fallen before the Spider Throne.");
        }
      });
    }
  }

  // 0.81.3 (maintainer): the Aqir Waystones of the Nerubian Tunnels. Once one of Ahn'Qiraj's units reaches a waystone,
  // the swarm moves at double speed in that stretch of the tunnels (AZyg, a 300 movement bonus; the cap is 522).
  internal static class AqirWaystones
  {
    private const string AhnqirajName = "Ahn'qiraj";
    private const float Reach = 300f;

    private static readonly (float X, float Y, float X0, float Y0, float X1, float Y1)[] Stones =
    {
      (-26656f, -16416f, -28672f, -22784f, -26112f, -13440f), // the long western stretch
      (-26336f, -26656f, -28672f, -27392f, -24576f, -22784f), // the bend
      (-27040f, -29024f, -28672f, -32000f, -24576f, -27392f), // the lower stretch to the Gilded Gate
    };

    private static readonly bool[] Active = new bool[3];
    private static readonly HashSet<unit> Hasted = new();

    internal static void Setup()
    {
      for (var i = 0; i < Stones.Length; i++)
      {
        var w = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0813.AqirWaystone, Stones[i].X, Stones[i].Y, 270f);
        SetUnitInvulnerable(w, true);
      }

      AiRepeat t = null;
      t = AiApi.Every("aqir waystones", 0.5f, () =>
      {
        if (!FactionManager.TryGetFactionByName(AhnqirajName, out var aq) || aq.Player == null)
        {
          return;
        }

        var p = aq.Player;
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (IsUnitType(u, UNIT_TYPE_STRUCTURE) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
          {
            continue;
          }

          var x = GetUnitX(u);
          var y = GetUnitY(u);
          var section = -1;
          for (var i = 0; i < Stones.Length; i++)
          {
            if (x >= Stones[i].X0 && x <= Stones[i].X1 && y >= Stones[i].Y0 && y <= Stones[i].Y1)
            {
              section = i;
              if (!Active[i])
              {
                var dx = x - Stones[i].X;
                var dy = y - Stones[i].Y;
                if (dx * dx + dy * dy <= Reach * Reach)
                {
                  Active[i] = true;
                  DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Polymorph\\PolyMorphDoneGround.mdl", Stones[i].X, Stones[i].Y));
                  DisplayTimedTextToPlayer(p, 0, 0, 10f, "|cffffcc00An Aqir Waystone wakes:|r the swarm runs swiftly along this stretch of the tunnels.");
                }
              }

              break;
            }
          }

          var fast = section >= 0 && Active[section];
          if (fast && !Hasted.Contains(u))
          {
            UnitAddAbility(u, Objects0813.AqirRoads);
            Hasted.Add(u);
          }
          else if (!fast && Hasted.Contains(u))
          {
            UnitRemoveAbility(u, Objects0813.AqirRoads);
            Hasted.Remove(u);
          }
        }

        DestroyGroup(g);
        // dead or given away
        var gone = new List<unit>();
        foreach (var h in Hasted)
        {
          if (GetUnitTypeId(h) == 0 || GetOwningPlayer(h) != p)
          {
            gone.Add(h);
          }
        }

        for (var i = 0; i < gone.Count; i++)
        {
          UnitRemoveAbility(gone[i], Objects0813.AqirRoads);
          Hasted.Remove(gone[i]);
        }
      });
    }
  }

  // 0.89.5: Live Ahn'Qiraj <-> Azjol-Nerub tunnel excavation (replaces old 90 s research).
  // - Opens naturally at 50:00 (3000 s) with debris rocks & visible Qiraji ant diggers (u019) working the wall.
  // - Ahn'Qiraj can research Deploy Excavation Brood (RZ72, 1000g, up to 3x): each adds +3 visible diggers & shaves -5m (down to 35m).
  // - Brann's OP-10 sabotage delays the breach by +5m on win (up to +15m total), or shaves -3m on fail.
  internal static class AqTunnelExcavation
  {
    private const float BaseOpenSeconds = 3000f; // 50:00
    private const float BroodShaveSeconds = 300f; // -5:00 per 1000g workforce (max 3 -> 35:00)
    private const float MaxBrannDelaySeconds = 900f;
    private const float WallX = -25112f;
    private const float WallY = -25840f;

    internal static bool IsSealed = true;
    internal static int BroodsDeployed;
    internal static float TotalBrannDelta;

    private static float _elapsed;
    private static float _targetSeconds = BaseOpenSeconds;
    private static List<unit> _diggers = new();
    private static texttag _label;
    private static AiRepeat _task;
    private static QuestSunderedTunnels _quest;
    private static int[] _aqHalls =
    {
      UNIT_U020_MONUMENT_CTHUN_T1,
      UNIT_U021_RUINED_TEMPLE_CTHUN_T2,
      UNIT_U022_NEXUS_CTHUN_T3,
      UNIT_N05A_TEMPLE_OF_AHN_QIRAJ_CTHUN_OTHER,
    };

    internal static float RemainingSeconds()
    {
      if (!IsSealed) return 0f;
      var rem = _targetSeconds - _elapsed;
      return rem > 0f ? rem : 0f;
    }

    internal static string FormatRemaining()
    {
      var s = R2I(RemainingSeconds());
      var m = s / 60;
      var sec = s % 60;
      return I2S(m) + ":" + (sec < 10 ? "0" : "") + I2S(sec);
    }

    internal static void Start(QuestSunderedTunnels quest)
    {
      _quest = quest;
      if (_task != null) return;

      IsSealed = Seals.IsClosed(Seals.NerubianTunnels);
      _elapsed = 0f;
      _targetSeconds = BaseOpenSeconds;
      BroodsDeployed = 0;
      TotalBrannDelta = 0f;

      if (IsSealed)
      {
        SpawnDiggers(4);
        _label = CreateTextTag();
        SetTextTagPos(_label, WallX, WallY + 120f, 90f);
        SetTextTagColor(_label, 255, 200, 90, 255);
        SetTextTagVisibility(_label, true);
        UpdateLabel();
      }

      _task = AiApi.Every("aq tunnel dig", 3f, Tick);
    }

    internal static void ApplyBrannDelay(float deltaSec, string announcement)
    {
      if (!IsSealed) return;
      if (deltaSec > 0f)
      {
        var room = MaxBrannDelaySeconds - TotalBrannDelta;
        if (room <= 0f) deltaSec = 0f;
        else if (deltaSec > room) deltaSec = room;
      }

      TotalBrannDelta += deltaSec;
      _targetSeconds += deltaSec;
      if (_targetSeconds < _elapsed + 30f) _targetSeconds = _elapsed + 30f;
      UpdateLabel();

      if (!string.IsNullOrEmpty(announcement))
      {
        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 12f,
            announcement + " (" + FormatRemaining() + " remaining)");
        }
      }
    }

    internal static void ForceOpenNow()
    {
      if (!IsSealed) return;
      _elapsed = _targetSeconds;
      Breach();
    }

    private static void Tick()
    {
      if (!IsSealed)
      {
        _task?.Stop();
        _task = null;
        return;
      }

      _elapsed += 3f;

      // Animate visual ant diggers working the rubble wall
      for (var i = 0; i < _diggers.Count; i++)
      {
        var d = _diggers[i];
        if (d == null || GetUnitTypeId(d) == 0) continue;
        SetUnitAnimation(d, "attack");
        if (i % 2 == 0)
        {
          var fx = AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl",
            GetUnitX(d), GetUnitY(d) - 64f);
          BlzSetSpecialEffectScale(fx, 0.55f);
          DestroyEffect(fx);
        }
      }

      // Check Ahn'Qiraj RZ72 workforce level (1..3)
      if (FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq) && aq.Player != null)
      {
        var p = aq.Player;
        var upgId = FourCC("RZ72");
        var lvl = GetPlayerTechCount(p, upgId, true);
        while (BroodsDeployed < lvl && BroodsDeployed < 3)
        {
          BroodsDeployed++;
          _targetSeconds -= BroodShaveSeconds;
          SpawnDiggers(3);
          for (var i = 0; i < 24; i++)
          {
            DisplayTimedTextToPlayer(Player(i), 0, 0, 12f,
              "|cffff8833Ahn'Qiraj deployed Excavation Brood " + I2S(BroodsDeployed) + "/3!|r The Sundered Tunnels breach 5 minutes sooner (" + FormatRemaining() + " left).");
          }
        }

        // Bot AQ invests surplus gold (1000g) into extra digging workforces after minute 15
        if (AiApi.IsBot(p) && BroodsDeployed < 3 && _elapsed >= 900f
            && GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) >= 1300)
        {
          TryBotWorkforce(p, upgId);
        }
      }

      UpdateLabel();
      if (_elapsed >= _targetSeconds)
      {
        Breach();
      }
    }

    private static void TryBotWorkforce(player p, int upgId)
    {
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit hall = null;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (hall != null || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f) continue;
        var id = GetUnitTypeId(u);
        for (var i = 0; i < _aqHalls.Length; i++)
        {
          if (id == _aqHalls[i] && GetUnitCurrentOrder(u) == 0)
          {
            hall = u;
            break;
          }
        }
      }

      DestroyGroup(g);
      if (hall != null)
      {
        IssueImmediateOrderById(hall, upgId);
      }
    }

    private static void SpawnDiggers(int count)
    {
      var owner = Player(PLAYER_NEUTRAL_PASSIVE);
      if (FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq) && aq.Player != null)
      {
        owner = aq.Player;
      }

      var baseIdx = _diggers.Count;
      var workerId = FourCC("u019");
      for (var i = 0; i < count; i++)
      {
        var idx = baseIdx + i;
        var x = WallX - 240f + (idx % 7) * 80f;
        var y = WallY + (idx / 7) * 75f;
        var w = CreateUnit(owner, workerId, x, y, 270f);
        if (w == null) continue;
        SetUnitInvulnerable(w, true);
        PauseUnit(w, true);
        SetUnitAnimation(w, "attack");
        _diggers.Add(w);
      }
    }

    private static void UpdateLabel()
    {
      if (_label == null) return;
      SetTextTagText(_label, "Sundered Tunnels: " + FormatRemaining() + " (Broods " + I2S(BroodsDeployed) + "/3)", 0.023f);
    }

    private static void Breach()
    {
      if (!IsSealed) return;
      IsSealed = false;
      _task?.Stop();
      _task = null;
      if (_label != null)
      {
        DestroyTextTag(_label);
        _label = null;
      }

      for (var i = 0; i < _diggers.Count; i++)
      {
        var d = _diggers[i];
        if (d != null && GetUnitTypeId(d) != 0) RemoveUnit(d);
      }

      _diggers.Clear();
      Seals.Open(Seals.NerubianTunnels);
      _quest?.NotifyBreached();
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cffff6600The Sundered Tunnels have breached!|r Ahn'Qiraj's diggers broke through to Azjol-Nerub.");
      }

      PingMinimap(WallX, WallY, 5f);
    }
  }

  internal sealed class QuestSunderedTunnels : QuestData
  {
    internal const float DigX = -25112f;
    internal const float DigY = -25840f;

    private readonly Timelines.Core.ObjectiveCounter _breachObj;

    internal QuestSunderedTunnels() : base("The Sundered Tunnels",
      "Qiraji diggers are carving through the collapsed tunnels linking Ahn'Qiraj to Azjol-Nerub. The tunnel opens "
      + "naturally at 50:00. Deploy Excavation Broods (1000g each, up to 3x) at any Monument or Temple to add visible "
      + "diggers and cut 5 minutes each (down to 35:00). Watch out for Brann sabotaging your forward shafts (+5m delay).",
      @"ReplaceableTextures\CommandButtons\BTNNerubianQueen.blp")
    {
      _breachObj = new Timelines.Core.ObjectiveCounter("Sundered Tunnels excavation completes (50:00 base, -5m per Brood)", 1);
      AddObjective(_breachObj);
      AddObjective(new ObjectiveSelfExists());
    }

    protected override string RewardDescription =>
      "The Nerubian Tunnels open, from Ahn'Qiraj to Azjol-Nerub (for everyone)";

    protected override void OnAdd(Faction whichFaction)
    {
      base.OnAdd(whichFaction);
      AqTunnelExcavation.Start(this);
    }

    internal void NotifyBreached()
    {
      _breachObj.Add(1);
    }
  }

  internal sealed class QuestReclaimAzjolNerub : QuestData
  {
    internal QuestReclaimAzjolNerub(QuestData tunnels) : base("Reunited Azj'Aqir",
      "The nerubians are kin of the qiraji, sundered by the old world's breaking. Take the Spider Kingdom's seat back "
      + "for the swarm -- from the nerubians or from the Lich King -- and the aqir empire is one again.",
      @"ReplaceableTextures\CommandButtons\BTNNerubianQueen.blp")
    {
      AddObjective(new ObjectiveQuestComplete(tunnels));
      AddObjective(new ObjectiveControlPoint(DungeonObjects.AzjolNerub));
      AddObjective(new ObjectiveSelfExists());
    }

    protected override string RewardDescription =>
      "The Spider Throne of Azjol-Nerub (it trains nerubians and provides 10 food), and +10% attack speed and +1 armour "
      + "for all of your units";

    protected override void OnComplete(Faction completingFaction)
    {
      AzjolNerubSeat.Award(completingFaction);
      var p = completingFaction.Player;
      if (p == null)
      {
        return;
      }

      // all units, the existing and those still to come
      var done = new HashSet<unit>();
      AiApi.Every("reunited azj'aqir", 2f, () =>
      {
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (IsUnitType(u, UNIT_TYPE_STRUCTURE) || done.Contains(u) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
          {
            continue;
          }

          UnitAddAbility(u, Objects0813.ReunitedHaste);
          UnitAddAbility(u, Objects0813.ReunitedArmor);
          UnitMakeAbilityPermanent(u, true, Objects0813.ReunitedHaste);
          UnitMakeAbilityPermanent(u, true, Objects0813.ReunitedArmor);
          done.Add(u);
        }

        DestroyGroup(g);
        var gone = new List<unit>();
        foreach (var d in done)
        {
          if (GetUnitTypeId(d) == 0)
          {
            gone.Add(d);
          }
        }

        for (var i = 0; i < gone.Count; i++)
        {
          done.Remove(gone[i]);
        }
      });
    }
  }
}
