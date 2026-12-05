using System.Collections.Generic;
using MacroTools.GameTime;
using MacroTools.Utils;

namespace WarcraftLegacies.Source.Ai
{
  // 0.91.0: ALL freeze / error diagnostics in one class (was spread over AiDebug, SimpleBot, AiFreezeWatch and
  // AiNativeTrace). The dump itself and the chat commands stay in AiDebug.
  // - Safe(): every periodic task, event callback and fork task runs through it; an error goes to the pinned log once
  //   ("TICK ERROR in ...") and to Errors (dump section ERRORS, heartbeat), and never stops the caller.
  // - Tracing is OFF by default (zero string / closure / disk-I/O overhead in normal play); enable with -trace.
  // - Cast ring: zero-allocation circular buffer of the last 32 hero / multi-level casts, formatted only on heartbeat.
  // - Heartbeat file every HeartbeatEvery s while -autodump is on; includes peak ops and top unit-count factions.
  // Files go to CustomMapData\<LogFolder>\ (a fork sets the folder through AiApi.SetLogFolder; none = CustomMapData).
  // Every file is written ONLY on the autodump player's machine: Preload creates no handles and changes no game state.
  // Nothing here decides anything in the game.
  internal static class AiDiag
  {
    internal const int PreloadChunk = 180; // keep every Preload() line short; longer lines are wrapped with "  ~"
    private const float HeartbeatEvery = 5f;
    private const int CastRingSize = 32;
    private const int ArenaBurstThreshold = 10;
    private const float ArenaBurstWindow = 2f;

    internal static string LogFolder = "";
    internal static player AutoDumpFor;
    internal static string[] TaskRing = new string[128];
    internal static int TaskRingPos;
    internal static List<string> Errors = new(); // first TICK ERROR per task name, in order
    internal static int ArenaPushes;
    internal static bool PlagueActive;
    internal static string LastTurningPoint = "none";

    // Zero-allocation circular cast ring (formatted to strings only when writing a heartbeat).
    private static readonly float[] _castT = new float[CastRingSize];
    private static readonly int[] _castPid = new int[CastRingSize];
    private static readonly int[] _castUnit = new int[CastRingSize];
    private static readonly int[] _castAbil = new int[CastRingSize];
    private static readonly int[] _castLvl = new int[CastRingSize];
    private static readonly int[] _castX = new int[CastRingSize];
    private static readonly int[] _castY = new int[CastRingSize];
    private static int _castPos;
    private static int _castCount;

    private static string _traceMode = "off";
    private static HashSet<string> _errorNames = new();
    private static float _arenaBurstStart = -999f;
    private static int _arenaBurstCount;
    private static int _hbMapUnits;
    private static string _hbTopUnits = "-";
    private static readonly int[] _hbPerPlayer = new int[24];
    private static float _hbCountedAt = -999f;
    private static int _hbLastOrders;
    private static float _hbLastOrdersAt;
    private static int _hbOrdersPerMin;

    internal static bool TraceSpells => _traceMode == "spells" || _traceMode == "all";

    internal static void Setup()
    {
      // Keep RuntimeTrace.Observer detached by default (zero GC/closure churn during normal play).
      RuntimeTrace.Observer = null;
      var hb = CreateTimer();
      TimerStart(hb, HeartbeatEvery, true, OnHeartbeat); // own timer: keeps writing if the scheduler breaks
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
      var trace = RuntimeTrace.Observer != null;
      if (trace)
      {
        RuntimeTrace.Enter(name);
      }

      try
      {
        task();
      }
      catch (System.Exception e)
      {
        if (trace)
        {
          RuntimeTrace.Record("error " + name + ": " + e.Message);
        }

        TickError(name, e);
      }
      finally
      {
        if (trace)
        {
          RuntimeTrace.Exit();
        }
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
            + " orders/min=" + I2S(_hbOrdersPerMin) + " max-ops=" + I2S(SimpleBot.MaxOpUnits)
            + " trace=" + _traceMode + " max-depth=" + I2S(RuntimeTrace.MaxDepth)
            + " trace-errors=" + I2S(RuntimeTrace.ObserverErrors) + " tick-errors=" + I2S(Errors.Count)
            + " botbreak=" + (SimpleBot.BotBreak ? "1" : "0"));
      o.Add("diag recall=" + I2S(AiRecall.Calls) + "/" + I2S(AiRecall.Moved) + " arena-push=" + I2S(ArenaPushes)
            + " plague=" + (PlagueActive ? "1" : "0") + " top-units=" + _hbTopUnits
            + " tp=" + LastTurningPoint + " " + AiBotGates.Line());
      if (Errors.Count > 0)
      {
        o.Add("last tick error " + Errors[Errors.Count - 1]);
      }

      if (Logger.LastError is { } error)
      {
        o.Add("last system error " + error.Replace("\r", " ").Replace("\n", " "));
      }

      var count = _castCount < 12 ? _castCount : 12;
      var start = (_castPos - count + CastRingSize) % CastRingSize;
      for (var i = 0; i < count; i++)
      {
        var idx = (start + i) % CastRingSize;
        o.Add("cast " + SimpleBot.TimeTag(_castT[idx]) + " P" + I2S(_castPid[idx]) + " "
              + AiDebug.RawCode(_castUnit[idx]) + " " + AiDebug.RawCode(_castAbil[idx])
              + " L" + I2S(_castLvl[idx]) + " (" + I2S(_castX[idx]) + "," + I2S(_castY[idx]) + ")");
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
      for (var i = 0; i < 24; i++)
      {
        _hbPerPlayer[i] = 0;
      }

      var g = CreateGroup();
      var bounds = GetWorldBounds();
      GroupEnumUnitsInRect(g, bounds, null);
      RemoveRect(bounds);
      var n = 0;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        n++;
        var pid = GetPlayerId(GetOwningPlayer(u));
        if (pid >= 0 && pid < 24)
        {
          _hbPerPlayer[pid]++;
        }
      }

      DestroyGroup(g);

      int b0 = -1, b1 = -1, b2 = -1;
      for (var i = 0; i < 24; i++)
      {
        var c = _hbPerPlayer[i];
        if (c <= 0)
        {
          continue;
        }

        if (b0 < 0 || c > _hbPerPlayer[b0])
        {
          b2 = b1;
          b1 = b0;
          b0 = i;
        }
        else if (b1 < 0 || c > _hbPerPlayer[b1])
        {
          b2 = b1;
          b1 = i;
        }
        else if (b2 < 0 || c > _hbPerPlayer[b2])
        {
          b2 = i;
        }
      }

      var top = "";
      if (b0 >= 0) top += "P" + I2S(b0) + ":" + SimpleBot.FacName(Player(b0)) + "(" + I2S(_hbPerPlayer[b0]) + ")";
      if (b1 >= 0) top += ",P" + I2S(b1) + ":" + SimpleBot.FacName(Player(b1)) + "(" + I2S(_hbPerPlayer[b1]) + ")";
      if (b2 >= 0) top += ",P" + I2S(b2) + ":" + SimpleBot.FacName(Player(b2)) + "(" + I2S(_hbPerPlayer[b2]) + ")";
      _hbTopUnits = top.Length > 0 ? top : "-";
      return n;
    }

    // ---- trace and checkpoints ---------------------------------------------------------------------------------
    // Default "off": zero per-tick string/closure overhead and zero mid-combat PreloadGenEnd stalls.
    // Opt-in modes (require -autodump): "boundary" (turn boundaries + checkpoints), "spells" (every hero / multi-level
    // cast), "turn" (every turn callback), "all" (every traced callback + instrumented natives).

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
          "Use -trace off|boundary|turn|spells|all with -autodump. Default is off (zero overhead).");
        return;
      }

      RuntimeTrace.Observer = _traceMode == "off" ? null : OnTrace;
      RuntimeTrace.NativeDetails = _traceMode == "all";
      AiCastLog.SetEnabled(_traceMode != "off");
      if (_traceMode == "off")
      {
        RuntimeTrace.Stack.Clear();
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 12, "Freeze checkpoints: " + _traceMode + " (requires -autodump).");
    }

    private static void Ring(string entry)
    {
      TaskRing[TaskRingPos] = entry;
      TaskRingPos = (TaskRingPos + 1) % TaskRing.Length;
    }

    internal static void Checkpoint(string tag)
    {
      if (AutoDumpFor == null || _traceMode == "off")
      {
        return;
      }

      var entry = SimpleBot.TimeTag(SimpleBot.Clock) + " " + tag;
      Ring(entry);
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
      // Skip all work when neither -autodump nor -trace is active.
      if (AutoDumpFor == null && _traceMode == "off")
      {
        return;
      }

      var u = GetTriggerUnit();
      if (u == null)
      {
        return;
      }

      var abil = GetSpellAbilityId();
      var lvl = GetUnitAbilityLevel(u, abil);
      if (!IsUnitType(u, UNIT_TYPE_HERO) && lvl < 2)
      {
        return;
      }

      var pid = GetPlayerId(GetOwningPlayer(u));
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

      var ix = R2I(tx);
      var iy = R2I(ty);
      var unitType = GetUnitTypeId(u);
      _castT[_castPos] = SimpleBot.Clock;
      _castPid[_castPos] = pid;
      _castUnit[_castPos] = unitType;
      _castAbil[_castPos] = abil;
      _castLvl[_castPos] = lvl;
      _castX[_castPos] = ix;
      _castY[_castPos] = iy;
      _castPos = (_castPos + 1) % CastRingSize;
      if (_castCount < CastRingSize)
      {
        _castCount++;
      }

      // Only flush synchronous disk checkpoint when explicitly hunting freezes with -trace spells|all.
      if (TraceSpells && AutoDumpFor != null)
      {
        var tag = "phase=pre-spell-effect abil=" + AiDebug.RawCode(abil) + " lvl=" + I2S(lvl)
                  + " caster=" + AiDebug.RawCode(unitType) + " pid=P" + I2S(pid)
                  + " at=" + I2S(ix) + "," + I2S(iy);
        RuntimeTrace.Record(tag);
        Checkpoint(tag);
      }
    }

    internal static void RecordArenaPush()
    {
      ArenaPushes++;
      if (AutoDumpFor == null || _traceMode == "off")
      {
        return;
      }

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
