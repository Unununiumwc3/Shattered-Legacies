using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Ahnqiraj.Quests;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.FactionBased;
using WarcraftLegacies.Source.Objectives.QuestBased;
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
    internal const float ThroneX = -20060f; // the throne hall's middle (open ground +-256)
    internal const float ThroneY = -25740f;
    private const string AhnqirajName = "Ahn'qiraj";

    private static unit _throne;
    private static Faction _master;

    internal static unit Throne => _throne;

    // the second door: the Icecrown wall copied into the gate hall <-> the wall itself in Icecrown Glacier
    private const float IcecrownInnerX = -16180f;
    private const float IcecrownInnerY = -25200f;
    private const float IcecrownOuterX = -5547f;
    private const float IcecrownOuterY = 23800f;
    private const int CryptFiendExtra = 194; // 6 -> 200 (Unlimited)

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
            var tunnels = aq.AddQuest(new QuestSunderedTunnels(aq.GetAllQuests().Find(q => q is QuestWarOfTheShiftingSand)));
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

      for (var i = 0; i < Objects0812.Nerubians.Length; i++)
      {
        _master?.ModObjectLimit(Objects0812.Nerubians[i], -Limit(_master, i));
        faction.ModObjectLimit(Objects0812.Nerubians[i], Limit(faction, i));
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
      SetUnitInvulnerable(_throne, false);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cffffcc00The Spider Throne of Azjol-Nerub|r now answers to " + faction.Name + ".");
      }
    }

    // Ahn'Qiraj: 3 spider lords (nnws), the others the standard limits
    private static int Limit(Faction f, int i) =>
      f.Name == AhnqirajName && Objects0812.Nerubians[i] == UNIT_NNWS_NERUBIAN_SPIDER_LORD ? 3 : Objects0812.NerubianLimits[i];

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

  internal sealed class QuestSunderedTunnels : QuestData
  {
    internal QuestSunderedTunnels(QuestData shiftingSands) : base("The Sundered Tunnels",
      "Before the Sundering the aqir's tunnels ran from Ahn'Qiraj all the way to Azjol-Nerub. Once the night elves "
      + "have fallen, the swarm digs out the sealed passage in the temple's west wall.",
      @"ReplaceableTextures\CommandButtons\BTNNerubianQueen.blp")
    {
      if (shiftingSands != null)
      {
        var sands = new ObjectiveQuestComplete(shiftingSands);
        if (shiftingSands.Progress == QuestProgress.Complete)
        {
          sands.Progress = QuestProgress.Complete;
        }

        AddObjective(sands);
      }

      AddObjective(new ObjectiveDig(shiftingSands));
      AddObjective(new ObjectiveSelfExists());
    }

    protected override string RewardDescription =>
      "The Nerubian Tunnels open, from the temple's west wall to Azjol-Nerub (for everyone)";

    protected override void OnComplete(Faction completingFaction)
    {
      Seals.Open(Seals.NerubianTunnels);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cffff6600The Nerubian Tunnels are open!|r From Ahn'Qiraj's west wall the old aqir roads run to Azjol-Nerub.");
      }

      PingMinimap(DigX, DigY, 5f);
    }

    internal const float DigX = -24576f;
    internal const float DigY = -17920f;

    // four of the swarm dig at the sealed wall for 90 seconds (the progress stays when they leave); a bot digs once
    // the night elves have fallen (its armies are elsewhere)
    private sealed class ObjectiveDig : Objective
    {
      private const float Radius = 420f;
      private const int Diggers = 4;
      private const int Needed = 90;
      private int _dug;
      private texttag _tag;

      private readonly QuestData _sands;

      internal ObjectiveDig(QuestData sands)
      {
        _sands = sands;
        SetDescription("Four of the swarm dig at the sealed wall in the temple's west (0/90 seconds)");
        Position = new(DigX, DigY);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat t = null;
        t = AiApi.Every("sundered tunnels dig", 1f, () =>
        {
          if (Progress == QuestProgress.Complete || faction.Player == null)
          {
            t.Stop();
            return;
          }

          if (_sands != null && _sands.Progress != QuestProgress.Complete)
          {
            return;
          }

          var p = faction.Player;
          if (Count(p) >= Diggers || AiApi.IsBot(p))
          {
            _dug++;
            if (_dug % 3 == 0)
            {
              DestroyEffect(AddSpecialEffect("Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl",
                DigX + GetRandomReal(-160f, 160f), DigY + GetRandomReal(-160f, 160f)));
            }
          }

          SetDescription("Four of the swarm dig at the sealed wall in the temple's west ({n}/90 seconds)",
            ("{n}", I2S(_dug > Needed ? Needed : _dug)));
          Tag();
          if (_dug >= Needed)
          {
            if (_tag != null)
            {
              DestroyTextTag(_tag);
              _tag = null;
            }

            Progress = QuestProgress.Complete;
            t.Stop();
          }
        });
      }

      private static int Count(player p)
      {
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, DigX, DigY, Radius, null);
        var n = 0;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetOwningPlayer(u) == p && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && !IsUnitIllusion(u)
              && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
          {
            n++;
          }
        }

        DestroyGroup(g);
        return n;
      }

      private void Tag()
      {
        if (_tag != null)
        {
          DestroyTextTag(_tag);
        }

        var full = (_dug > Needed ? Needed : _dug) * 20 / Needed;
        var bar = "";
        for (var i = 0; i < 20; i++)
        {
          bar += i < full ? "|cffffcc00I|r" : "|cff665533I|r";
        }

        _tag = CreateTextTag();
        SetTextTagText(_tag, "|cffffcc00Dig|r  " + bar, 0.024f);
        SetTextTagPos(_tag, DigX - 140f, DigY + 120f, 120f);
        SetTextTagPermanent(_tag, true);
      }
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
