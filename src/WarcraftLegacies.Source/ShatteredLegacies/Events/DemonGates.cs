using MacroTools.Factions;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.FelHorde;
using WarcraftLegacies.Source.Factions.FelHorde.Mechanics;
using WarcraftLegacies.Source.Factions.FelHorde.Quests;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WCSharp.Buffs;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.88.3 (N93, DESIGN "Timelines" 19.7): the three Demon Gates of Outland (n081) grow by quest instead of by gold, for
  /// humans and bots the same:
  ///   - the Dark Portal opens: all three start with their first demon (two hound gates, one void gate);
  ///   - Nethergarde Keep held by the gates' owner or an ally: the first hound gate is upgraded;
  ///   - Karazhan / Deadwind Pass held: the void gate;
  ///   - "Those Who Came Before" (Stormwind Keep destroyed): the second hound gate.
  /// An upgrade once earned stays. The Hourglass research of a line moves its upgraded gates on to the next demon, every 3
  /// minutes. The building itself never changes: only its buff, tint and name do, so living demons keep counting.
  /// </summary>
  internal static class DemonGates
  {
    private const float Poll = 2f;
    private const float Cooldown = 180f;
    private const int Hounds = 0;
    private const int Void = 1;

    private sealed class Demon
    {
      internal string Gate = "";
      internal int UnitType;
      internal float Interval;
      internal int Count;
      internal int Limit;
      internal int Red;
      internal int Green;
      internal int Blue;
    }

    // per line: the first demon, then the three an upgraded gate can summon (values of WL's DemonGateSetup)
    private static readonly Demon[][] Lines =
    {
      new[]
      {
        Make("n000", UNIT_N059_FEL_HOUND_FEL_PORTAL, 30f, 1, 12, 255, 175, 175),
        Make("n05I", UNIT_N059_FEL_HOUND_FEL_PORTAL, 30f, 3, 12, 200, 125, 125),
        Make("n05R", UNIT_N05B_FELGUARD_FEL_PORTAL, 60f, 2, 12, 200, 125, 125),
        Make("n06H", UNIT_O015_PIT_FIEND_FEL_PORTAL, 60f, 1, 6, 125, 125, 200),
      },
      new[]
      {
        Make("n05F", UNIT_NVDL_VOIDWALKER_FEL_PORTAL, 30f, 1, 12, 175, 175, 255),
        Make("n07M", UNIT_N088_VOIDLORD_FEL_PORTAL, 60f, 1, 6, 100, 100, 150),
        Make("n07O", UNIT_O014_TERRORGUARD_FEL_PORTAL, 90f, 1, 6, 100, 100, 150),
        Make("n06G", UNIT_N070_NETHER_DRAKE_FEL_PORTAL, 60f, 1, 6, 125, 125, 200),
      },
    };

    // the three gates of the map (Units/*.json), their line, and what upgrades them
    private static readonly float[] GateX = { 576f, -640f, -896f };
    private static readonly float[] GateY = { -25024f, -24896f, -22336f };
    private static readonly int[] GateLine = { Hounds, Void, Hounds };

    private static readonly unit[] _gates = new unit[3];
    private static readonly DemonGateBuff[] _buffs = new DemonGateBuff[3];
    private static readonly bool[] _upgraded = new bool[3];
    private static readonly int[] _pick = { 1, 1 };         // per line: the demon of its upgraded gates
    private static readonly float[] _cooldown = { 0f, 0f }; // per line: seconds until the research is open again
    private static readonly bool[] _open = { false, false };
    private static readonly bool[] _asked = { false, false };
    private static bool _portalOpen;
    private const int SealedGate = 0;
    private static int _sealTurns; // EV-2: waits until the gate wakes
    private static int _forced; // -demongates: steps done by hand
    private static QuestData? _stormwindQuest;

    // 0.89.1 (EV-2 "Khadgar's Last Seal"): one gate stays shut for some turns. The contract is done BEFORE the Dark Portal
    // opens, so the time counts from the moment the gate wakes. (0.89.0 paused the building -- its buff went on summoning.)
    internal static void SealOneGate(int turns)
    {
      _sealTurns = turns;
      if (_buffs[SealedGate] != null)
      {
        ApplySeal();
      }
    }

    private static void ApplySeal()
    {
      var turns = _sealTurns;
      _sealTurns = 0;
      if (turns <= 0)
      {
        return;
      }

      var buff = _buffs[SealedGate];
      buff.Shut = true;
      AiApi.LogPin("demon gates: gate " + I2S(SealedGate + 1) + " sealed for " + I2S(turns) + " turns");
      var t = CreateTimer();
      TimerStart(t, turns * 60f, false, () =>
      {
        DestroyTimer(t);
        buff.Shut = false;
      });
    }

    internal static void Setup()
    {
      var trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(trig, Player(i), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(trig, () =>
      {
        // only written down here: the next poll does the work (no tech changes inside the engine's event)
        if (GetResearched() == HourglassData.DemonGateHounds)
        {
          _asked[Hounds] = true;
        }
        else if (GetResearched() == HourglassData.DemonGateVoid)
        {
          _asked[Void] = true;
        }
      });

      AiApi.RegisterDebugCommand("-demongates", () => _forced++);
      AiApi.Every("demon gates", Poll, Tick);
    }

    private static Demon Make(string gate, int unitType, float interval, int count, int limit, int red, int green, int blue)
    {
      return new Demon
      {
        Gate = gate, UnitType = unitType, Interval = interval, Count = count, Limit = limit, Red = red, Green = green,
        Blue = blue,
      };
    }

    private static void Tick()
    {
      if (_gates[0] == null)
      {
        FindGates();
      }

      if (_stormwindQuest == null)
      {
        FindQuests(); // the faction arrives with its slot's pick
      }

      if (!_portalOpen)
      {
        if (!QuestDarkPortal.Opened && _forced < 1) // 0.89.1: not the quest -- the seal may hold longer (EV-2)
        {
          return;
        }

        _portalOpen = true;
        AiApi.LogPin("demon gates: the Dark Portal is open, all gates wake");
      }

      for (var i = 0; i < _gates.Length; i++)
      {
        if (!Usable(i))
        {
          continue;
        }

        if (_buffs[i] == null)
        {
          Wake(i);
        }

        if (!_upgraded[i] && Earned(i))
        {
          Upgrade(i);
        }
      }

      for (var line = 0; line < Lines.Length; line++)
      {
        TickResearch(line);
      }
    }

    // ---- the gates --------------------------------------------------------------------------------------------------

    private static void FindGates()
    {
      var g = CreateGroup();
      for (var i = 0; i < _gates.Length; i++)
      {
        GroupEnumUnitsInRange(g, GateX[i], GateY[i], 300f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetUnitTypeId(u) == UNIT_N081_UNFOCUSED_DEMON_GATE_FEL_T0_RED)
          {
            _gates[i] = u;
          }
        }
      }

      DestroyGroup(g);
    }

    private static void FindQuests()
    {
      if (!FactionManager.TryGetFactionByType<FelHordeFaction>(out var fel))
      {
        return;
      }

      var quests = fel.GetAllQuests();
      for (var i = 0; i < quests.Count; i++)
      {
        if (quests[i] is QuestFelHordeKillStormwind)
        {
          _stormwindQuest = quests[i];
        }
      }
    }

    private static bool Done(QuestData? quest)
    {
      return quest != null && quest.Progress == QuestProgress.Complete;
    }

    // alive and in a player's hands (one gate waits invulnerable for "The Citadel")
    private static bool Usable(int i)
    {
      var u = _gates[i];
      return u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f
             && GetPlayerId(GetOwningPlayer(u)) < 24;
    }

    private static bool Earned(int i)
    {
      if (_forced >= i + 2)
      {
        return true;
      }

      if (i == 0)
      {
        return Holds(i, UNIT_N00T_NETHERGARDE_KEEP);
      }

      return i == 1 ? Holds(i, UNIT_N00Y_DEADWIND_PASS) : Done(_stormwindQuest);
    }

    private static bool Holds(int gate, int cpType)
    {
      var cp = AiApi.SafeCp(cpType);
      if (cp == null || cp.Unit == null)
      {
        return false;
      }

      var holder = GetOwningPlayer(cp.Unit);
      var owner = GetOwningPlayer(_gates[gate]);
      return GetPlayerId(holder) < 24 && (holder == owner || IsPlayerAlly(holder, owner));
    }

    private static void Wake(int i)
    {
      var d = Lines[GateLine[i]][0];
      var buff = new DemonGateBuff(_gates[i], d.UnitType, d.Interval, d.Count)
      {
        SpawnEffectPath = "Abilities\\Spells\\Demon\\DarkPortal\\DarkPortalTarget.mdl",
        SpawnLimit = d.Limit,
        Duration = float.MaxValue,
      };
      BuffSystem.Add(buff);
      _buffs[i] = buff;
      Look(i, d);
      if (i == SealedGate)
      {
        ApplySeal();
      }

      Tell(i, Loc.Get(SlText.DemonGateWakes));
    }

    private static void Upgrade(int i)
    {
      var line = GateLine[i];
      var owner = GetOwningPlayer(_gates[i]);
      if (!_open[line] && AiApi.IsBot(owner))
      {
        _pick[line] = GetRandomInt(1, HasFlight(owner) || line == Hounds ? 3 : 2); // bots keep what they draw
      }

      _upgraded[i] = true;
      Tune(i);
      Tell(i, Loc.Get(SlText.DemonGateGrows));
      AiApi.LogPin("demon gates: gate " + I2S(i + 1) + " upgraded, summons " + GetObjectName(Lines[line][_pick[line]].UnitType));
      if (!_open[line])
      {
        _open[line] = true;
        SetPlayerTechResearched(owner, Condition(line), 1);
      }
    }

    private static void Tune(int i)
    {
      var d = Lines[GateLine[i]][_pick[GateLine[i]]];
      _buffs[i].Retune(d.UnitType, d.Interval, d.Count, d.Limit);
      Look(i, d);
    }

    private static void Look(int i, Demon d)
    {
      SetUnitVertexColor(_gates[i], d.Red, d.Green, d.Blue, 255);
      BlzSetUnitName(_gates[i], GetObjectName(FourCC(d.Gate)));
    }

    private static void Tell(int i, string text)
    {
      var owner = GetOwningPlayer(_gates[i]);
      DisplayTimedTextToPlayer(owner, 0, 0, 12f, "|cff60c060" + GetUnitName(_gates[i]) + "|r: " + text);
      if (GetLocalPlayer() == owner)
      {
        PingMinimap(GetUnitX(_gates[i]), GetUnitY(_gates[i]), 4f);
      }
    }

    // ---- the Hourglass research: the next demon of a line -----------------------------------------------------------

    private static int Research(int line) => line == Hounds ? HourglassData.DemonGateHounds : HourglassData.DemonGateVoid;

    private static int Condition(int line) => line == Hounds ? HourglassData.DemonGateHoundsCond : HourglassData.DemonGateVoidCond;

    private static bool HasFlight(player p) => GetPlayerTechCount(p, UPGRADE_R09X_FLIGHT_UNIVERSAL_UPGRADE, true) > 0;

    private static void TickResearch(int line)
    {
      if (!_open[line])
      {
        return;
      }

      var owner = OwnerOf(line);
      if (owner == null)
      {
        return;
      }

      if (_asked[line])
      {
        _asked[line] = false;
        _cooldown[line] = Cooldown;
        Lower(owner, Research(line));
        Lower(owner, Condition(line));
        Next(line, owner);
        return;
      }

      if (_cooldown[line] > 0f)
      {
        _cooldown[line] -= Poll;
        return;
      }

      if (GetPlayerTechCount(owner, Condition(line), true) == 0)
      {
        SetPlayerTechResearched(owner, Condition(line), 1); // the cooldown is over, or the gates changed hands
      }
    }

    private static player? OwnerOf(int line)
    {
      for (var i = 0; i < _gates.Length; i++)
      {
        if (GateLine[i] == line && _upgraded[i] && Usable(i))
        {
          return GetOwningPlayer(_gates[i]);
        }
      }

      return null;
    }

    private static void Lower(player p, int tech)
    {
      var level = GetPlayerTechCount(p, tech, true);
      if (level > 0)
      {
        BlzDecPlayerTechResearched(p, tech, level); // SetPlayerTechResearched never lowers a level
      }
    }

    private static void Next(int line, player owner)
    {
      var last = line == Hounds || HasFlight(owner) ? 3 : 2;
      var next = _pick[line] + 1;
      _pick[line] = next > last ? 1 : next;
      for (var i = 0; i < _gates.Length; i++)
      {
        if (GateLine[i] == line && _upgraded[i] && Usable(i))
        {
          Tune(i);
          Tell(i, Loc.Get(SlText.DemonGateChanges));
        }
      }
    }
  }
}
