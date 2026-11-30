using System.Collections.Generic;
using MacroTools.GameTime;
using MacroTools.Utils;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0: ALL freeze / error diagnostics in one class (was spread over AiDebug, SimpleBot, AiFreezeWatch and
  // AiNativeTrace). The dump itself and the chat commands stay in AiDebug.
  // - Safe(): every periodic task, event callback and fork task runs through it; an error goes to the pinned log once
  //   ("TICK ERROR in ...") and to Errors (dump section ERRORS, heartbeat), and never stops the caller.
  // - The task ring: the newest 128 begin / end / error records (RuntimeTrace, WL's turn callbacks included).
  // - Heartbeat file every HeartbeatEvery s while -autodump is on; checkpoint file before selected operations.
  // - Cast ring: the last hero / periodic-AoE casts (before the spell's effect runs).
  // - Native order wrappers (detail records only with "-trace all").
  // Files go to CustomMapData\<LogFolder>\ (a fork sets the folder through AiApi.SetLogFolder; none = CustomMapData).
  // Every file is written ONLY on the autodump player's machine: Preload creates no handles and changes no game state.
  // Nothing here decides anything in the game.
  internal static class AiDiag
  {
    internal const int PreloadChunk = 180; // keep every Preload() line short; longer lines are wrapped with "  ~"
    private const float HeartbeatEvery = 5f; // 0.91.0: was 10 s
    private const int CastRingSize = 16;
    private const int ArenaBurstThreshold = 10;
    private const float ArenaBurstWindow = 2f;

    internal static string LogFolder = "";
    internal static player AutoDumpFor;
    internal static string[] TaskRing = new string[128];
    internal static int TaskRingPos;
    internal static List<string> Errors = new(); // first TICK ERROR per task name, in order
    internal static string[] CastRing = new string[CastRingSize];
    internal static int CastRingPos;
    internal static int ArenaPushes;
    internal static bool PlagueActive;
    internal static string LastTurningPoint = "none";

    private static string _traceMode = "boundary";
    private static HashSet<int> _watchedSpells;
    private static HashSet<string> _errorNames = new();
    private static float _arenaBurstStart = -999f;
    private static int _arenaBurstCount;
    private static int _hbMapUnits;
    private static float _hbCountedAt = -999f;
    private static int _hbLastOrders;
    private static float _hbLastOrdersAt;
    private static int _hbOrdersPerMin;

    internal static bool TraceSpells => _traceMode == "spells" || _traceMode == "all";

    internal static void Setup()
    {
      RuntimeTrace.Observer = OnTrace;
      var hb = CreateTimer();
      TimerStart(hb, HeartbeatEvery, true, OnHeartbeat); // own timer: keeps writing if the scheduler breaks
      _watchedSpells = new HashSet<int>
      {
        FourCC("AZwd"), // Deathwing W: Flame Strike (ANfs)
        FourCC("AZwf"), // Deathwing R: Searing Breath (Abof)
        FourCC("AZwe"), // Deathwing Q: Breath of Fire (ANcf)
        FourCC("A06X"), // Archimonde: Nether Strike (AHfs)
        FourCC("AHfs"), // Scarlet: Flame Strike (AHfs)
        FourCC("A0F9"), // Kael'thas dummy: Resurgent Flame Strike (AHfs)
        FourCC("ANrf"), // Cho'gall / Varimathras: Rain of Fire (ANrf)
        FourCC("A0GW"), // Lady Ashvane: Make It Rain (ANrf)
        FourCC("AZl7"), // Centaur Khan: Centaur Stampede (ANst)
        FourCC("A11B"), // Tidal Storm (ANst)
        FourCC("AZx7"), // Plague of Frogs (ANst)
        FourCC("AEtq"), // Cenarius: Tranquility (AEtq)
        FourCC("A15Q"), // Malfurion: Tranquility (AEtq)
        FourCC("AZfp"), // Putress: Acid Rain (AEtq)
        FourCC("A04J"), // Anasterian: Arcane Burst (AHbz)
        FourCC("AHbz"), // Jaina: Blizzard (AHbz)
      };
      var tr = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(tr, Player(i), EVENT_PLAYER_UNIT_SPELL_CHANNEL, null);
      }

      TriggerAddAction(tr, OnSpellChannel);
    }

    // ---- errors ------------------------------------------------------------------------------------------------

    internal static void Safe(string name, System.Action task)
    {
      RuntimeTrace.Enter(name);
      try
      {
        task();
      }
      catch (System.Exception e)
      {
        RuntimeTrace.Record("error " + name + ": " + e.Message);
        TickError(name, e);
      }
      finally
      {
        RuntimeTrace.Exit();
      }
    }

    internal static void TickError(string name, System.Exception e)
    {
      if (_errorNames.Add(name))
      {
        var line = "TICK ERROR in " + name + ": " + e.Message;
        Errors.Add(SimpleBot.TimeTag(SimpleBot.Clock) + " " + line);
        SimpleBot.LogPin(line);
      }
    }

    // ---- files -------------------------------------------------------------------------------------------------

    internal static string PathOf(string file) => LogFolder.Length > 0 ? LogFolder + "\\" + file : file;

    internal static string FileTime(float t)
    {
      var s = R2I(t);
      var m = s / 60;
      var r = s - m * 60;
      return (m < 10 ? "0" : "") + I2S(m) + "m" + (r < 10 ? "0" : "") + I2S(r) + "s";
    }

    // the lines as one Preload file, on `who`'s machine only (long lines wrapped with "  ~")
    internal static void Write(player who, List<string> lines, string file)
    {
      if (GetLocalPlayer() != who)
      {
        return;
      }

      PreloadGenClear();
      PreloadGenStart();
      for (var i = 0; i < lines.Count; i++)
      {
        var line = lines[i];
        var first = true;
        while (line.Length > PreloadChunk)
        {
          Preload((first ? "" : "  ~") + line.Substring(0, PreloadChunk));
          line = line.Substring(PreloadChunk);
          first = false;
        }

        Preload((first ? "" : "  ~") + line);
      }

      PreloadGenEnd(PathOf(file));
    }

    // ---- heartbeat ---------------------------------------------------------------------------------------------

    private static void OnHeartbeat()
    {
      if (AutoDumpFor == null)
      {
        return;
      }

      if (SimpleBot.Clock - _hbCountedAt >= 60f)
      {
        _hbCountedAt = SimpleBot.Clock;
        _hbMapUnits = CountMapUnits();
        var dt = SimpleBot.Clock - _hbLastOrdersAt;
        _hbOrdersPerMin = dt > 0f ? R2I((SimpleBot.OrdersIssued - _hbLastOrders) * 60f / dt) : 0;
        _hbLastOrders = SimpleBot.OrdersIssued;
        _hbLastOrdersAt = SimpleBot.Clock;
      }

      var o = new List<string>();
      var unitsAge = _hbCountedAt < 0f ? -1 : R2I(SimpleBot.Clock - _hbCountedAt);
      o.Add("WLAI heartbeat build=" + AiSetup.Build + " t=" + FileTime(SimpleBot.Clock) + " units-on-map="
            + I2S(_hbMapUnits) + " units-age=" + I2S(unitsAge) + "s turn=" + I2S(GameTimeManager.Turn)
            + " orders/min=" + I2S(_hbOrdersPerMin) + " trace=" + _traceMode + " max-depth=" + I2S(RuntimeTrace.MaxDepth)
            + " trace-errors=" + I2S(RuntimeTrace.ObserverErrors) + " tick-errors=" + I2S(Errors.Count)
            + " botbreak=" + (SimpleBot.BotBreak ? "1" : "0"));
      o.Add("diag recall=" + I2S(AiRecall.Calls) + "/" + I2S(AiRecall.Moved) + " arena-push=" + I2S(ArenaPushes)
            + " plague=" + (PlagueActive ? "1" : "0") + " tp=" + LastTurningPoint + " " + AiBotGates.Line());
      if (Errors.Count > 0)
      {
        o.Add("last tick error " + Errors[Errors.Count - 1]);
      }

      if (Logger.LastError is { } error)
      {
        o.Add("last system error " + error.Replace("\r", " ").Replace("\n", " "));
      }

      var count = 8;
      var start = (CastRingPos - count + CastRingSize) % CastRingSize;
      for (var i = 0; i < count; i++)
      {
        var e = CastRing[(start + i) % CastRingSize];
        if (e != null)
        {
          o.Add("cast " + e);
        }
      }

      for (var i = 0; i < TaskRing.Length; i++)
      {
        var e = TaskRing[(TaskRingPos + i) % TaskRing.Length];
        if (e != null)
        {
          o.Add("task " + e);
        }
      }

      Write(AutoDumpFor, o, "WLAI_heartbeat.txt");
    }

    private static int CountMapUnits()
    {
      var g = CreateGroup();
      var bounds = GetWorldBounds();
      GroupEnumUnitsInRect(g, bounds, null);
      var n = BlzGroupGetSize(g);
      RemoveRect(bounds);
      DestroyGroup(g);
      return n;
    }

    // ---- trace and checkpoints ---------------------------------------------------------------------------------
    // Default "boundary": checkpoints at the turn boundaries + before selected operations (watched spells at level
    // >= 2, recall arrival, turning points). "spells" also every hero cast; "turn" every turn callback; "all" every
    // traced callback (heavy file I/O -- short reproductions only).

    internal static void OnTraceCommand()
    {
      var text = GetEventPlayerChatString();
      if (text == "-trace off") _traceMode = "off";
      else if (text == "-trace all") _traceMode = "all";
      else if (text == "-trace boundary") _traceMode = "boundary";
      else if (text == "-trace turn") _traceMode = "turn";
      else if (text == "-trace spells") _traceMode = "spells";
      else
      {
        DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 12,
          "Use -trace boundary|turn|spells|all|off with -autodump. turn/spells/all add diagnostic file I/O.");
        return;
      }

      RuntimeTrace.NativeDetails = _traceMode == "all";
      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 12, "Freeze checkpoints: " + _traceMode + " (requires -autodump).");
    }

    private static void Ring(string entry)
    {
      TaskRing[TaskRingPos] = entry;
      TaskRingPos = (TaskRingPos + 1) % TaskRing.Length;
    }

    internal static void Checkpoint(string tag)
    {
      var entry = SimpleBot.TimeTag(SimpleBot.Clock) + " " + tag;
      Ring(entry);
      if (AutoDumpFor == null || _traceMode == "off")
      {
        return;
      }

      WriteCheckpoint(entry);
    }

    private static void OnTrace(string message)
    {
      var entry = SimpleBot.TimeTag(SimpleBot.Clock) + " " + message;
      Ring(entry);
      if (AutoDumpFor == null || _traceMode == "off"
          || (_traceMode != "all" && !message.Contains("turn:") && !(_traceMode == "turn" && message.Contains("callback:"))))
      {
        return;
      }

      WriteCheckpoint(entry);
    }

    private static void WriteCheckpoint(string entry)
    {
      var o = new List<string>();
      o.Add("WLAI checkpoint build=" + AiSetup.Build + " t=" + FileTime(SimpleBot.Clock) + " turn="
            + I2S(GameTimeManager.Turn) + " mode=" + _traceMode + " max-depth=" + I2S(RuntimeTrace.MaxDepth));
      o.Add(entry);
      for (var i = 0; i < RuntimeTrace.Stack.Count; i++)
      {
        o.Add("active " + I2S(i) + " " + RuntimeTrace.Stack[i]);
      }

      Write(AutoDumpFor, o, "WLAI_checkpoint.txt");
    }

    // ---- casts (before SPELL_EFFECT runs) ----------------------------------------------------------------------

    private static void OnSpellChannel()
    {
      var u = GetTriggerUnit();
      if (u == null)
      {
        return;
      }

      var abil = GetSpellAbilityId();
      var watched = _watchedSpells != null && _watchedSpells.Contains(abil);
      if (!watched && !IsUnitType(u, UNIT_TYPE_HERO))
      {
        return;
      }

      var pid = GetPlayerId(GetOwningPlayer(u));
      var lvl = GetUnitAbilityLevel(u, abil);
      var tgt = GetSpellTargetUnit();
      float tx;
      float ty;
      if (tgt != null)
      {
        tx = GetUnitX(tgt);
        ty = GetUnitY(tgt);
      }
      else
      {
        tx = GetSpellTargetX();
        ty = GetSpellTargetY();
        if (tx == 0f && ty == 0f)
        {
          tx = GetUnitX(u);
          ty = GetUnitY(u);
        }
      }

      var abilCode = AiDebug.RawCode(abil);
      var casterCode = AiDebug.RawCode(GetUnitTypeId(u));
      CastRing[CastRingPos] = SimpleBot.TimeTag(SimpleBot.Clock) + " P" + I2S(pid) + " " + casterCode + " " + abilCode
                              + " L" + I2S(lvl) + " (" + I2S(R2I(tx)) + "," + I2S(R2I(ty)) + ")";
      CastRingPos = (CastRingPos + 1) % CastRingSize;
      if ((watched && lvl >= 2) || TraceSpells)
      {
        var tag = "phase=pre-spell-effect abil=" + abilCode + " lvl=" + I2S(lvl) + " caster=" + casterCode + " pid=P"
                  + I2S(pid) + " at=" + I2S(R2I(tx)) + "," + I2S(R2I(ty));
        RuntimeTrace.Record(tag);
        Checkpoint(tag);
      }
    }

    internal static void RecordArenaPush()
    {
      ArenaPushes++;
      var now = SimpleBot.Clock;
      if (now - _arenaBurstStart > ArenaBurstWindow)
      {
        _arenaBurstStart = now;
        _arenaBurstCount = 0;
      }

      _arenaBurstCount++;
      if (_arenaBurstCount == ArenaBurstThreshold)
      {
        Checkpoint("op=deadmines-arena-burst pushes=" + I2S(ArenaPushes) + " burst=" + I2S(_arenaBurstCount));
      }
    }

    // ---- native orders (detail records only with -trace all) ---------------------------------------------------

    internal static bool Point(unit u, string order, float x, float y)
    {
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native begin point unit=" + I2S(GetHandleId(u)) + " type=" + I2S(GetUnitTypeId(u)) + " order=" + order + " x=" + R2S(x) + " y=" + R2S(y));
      var result = IssuePointOrder(u, order, x, y);
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native end point result=" + result);
      return result;
    }

    internal static bool PointId(unit u, int order, float x, float y)
    {
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native begin point unit=" + I2S(GetHandleId(u)) + " type=" + I2S(GetUnitTypeId(u)) + " order=" + I2S(order) + " x=" + R2S(x) + " y=" + R2S(y));
      var result = IssuePointOrderById(u, order, x, y);
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native end point result=" + result);
      return result;
    }

    internal static bool TargetId(unit u, int order, widget target)
    {
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native begin target unit=" + I2S(GetHandleId(u)) + " order=" + I2S(order) + " target=" + I2S(GetHandleId(target)));
      var result = IssueTargetOrderById(u, order, target);
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native end target result=" + result);
      return result;
    }

    // dump section ERRORS
    internal static void Lines(List<string> o)
    {
      if (Errors.Count == 0)
      {
        o.Add("(none)");
        return;
      }

      for (var i = 0; i < Errors.Count; i++)
      {
        o.Add(Errors[i]);
      }
    }
  }
}
