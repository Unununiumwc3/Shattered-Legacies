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
    private const float HeartbeatEvery = 2f; // 0.91.2: 2s heartbeat shrinks the pre-freeze blind window from 5s to <=2s
    private const int CastRingSize = 32;
    private const int UnitCastRingSize = 6;
    private const int SafeRingSize = 16;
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

    // Compact deduplicated ring for non-hero L2+ casts (visible in heartbeat without drowning out hero casts).
    private static readonly string[] _unitCastLine = new string[UnitCastRingSize];
    private static readonly int[] _unitCastKey = new int[UnitCastRingSize];
    private static readonly float[] _unitCastT = new float[UnitCastRingSize];
    private static int _unitCastPos;
    private static int _unitCastCount;

    // Zero-allocation in-memory task ring (formatted only on heartbeat when -trace is off/freeze).
    private static readonly float[] _safeT = new float[SafeRingSize];
    private static readonly string[] _safeName = new string[SafeRingSize];
    private static readonly bool[] _safeEnd = new bool[SafeRingSize];
    private static int _safePos;
    private static int _safeCount;

    internal static Dictionary<string, int> HeroCastCounts = new(); // 0.83.0 (T1): "HERO:ABIL" -> cast count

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

    internal static bool TraceSpells => _traceMode == "freeze" || _traceMode == "spells" || _traceMode == "all";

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
      var dtr = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(dtr, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
      }

      TriggerAddAction(dtr, OnImportantDeath);
      GameTimeManager.RegisterOnTurnRepeating(1, () => FreezeCheckpoint("op=turn-begin turn=" + I2S(GameTimeManager.Turn)), 1, null, "AiDiag:turn-checkpoint");
    }

    // ---- errors ------------------------------------------------------------------------------------------------

    internal static void Safe(string name, System.Action task)
    {
      _safeT[_safePos] = SimpleBot.Clock;
      _safeName[_safePos] = name;
      _safeEnd[_safePos] = false;
      _safePos = (_safePos + 1) % SafeRingSize;
      if (_safeCount < SafeRingSize) _safeCount++;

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
        _safeT[_safePos] = SimpleBot.Clock;
        _safeName[_safePos] = name;
        _safeEnd[_safePos] = true;
        _safePos = (_safePos + 1) % SafeRingSize;
        if (_safeCount < SafeRingSize) _safeCount++;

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

      if (_unitCastCount > 0)
      {
        var uStart = (_unitCastPos - _unitCastCount + UnitCastRingSize) % UnitCastRingSize;
        for (var i = 0; i < _unitCastCount; i++)
        {
          var line = _unitCastLine[(uStart + i) % UnitCastRingSize];
          if (line != null)
          {
            o.Add(line);
          }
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

      // 0.91.2: Always emit the 16-slot recent Safe() task ring when RuntimeTrace.Observer is detached (independent of TaskRing checkpoints).
      if (RuntimeTrace.Observer == null && _safeCount > 0)
      {
        var sStart = (_safePos - _safeCount + SafeRingSize) % SafeRingSize;
        for (var i = 0; i < _safeCount; i++)
        {
          var idx = (sStart + i) % SafeRingSize;
          o.Add("safe " + SimpleBot.TimeTag(_safeT[idx]) + (_safeEnd[idx] ? " end " : " begin ") + _safeName[idx]);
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
      else if (text == "-trace freeze") _traceMode = "freeze";
      else if (text == "-trace all") _traceMode = "all";
      else if (text == "-trace boundary") _traceMode = "boundary";
      else if (text == "-trace turn") _traceMode = "turn";
      else if (text == "-trace spells") _traceMode = "spells";
      else
      {
        DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 12,
          "Use -trace off|freeze|boundary|turn|spells|all with -autodump. freeze = low-overhead spell/turn/gate checkpoints.");
        return;
      }

      // -trace freeze keeps RuntimeTrace.Observer detached (zero per-tick overhead) and checkpoints only hero/L2+ spells & rare engine ops.
      var useRuntimeTrace = _traceMode != "off" && _traceMode != "freeze";
      RuntimeTrace.Observer = useRuntimeTrace ? OnTrace : null;
      RuntimeTrace.NativeDetails = _traceMode == "all";
      AiCastLog.SetEnabled(useRuntimeTrace);
      if (!useRuntimeTrace)
      {
        RuntimeTrace.Stack.Clear();
      }

      DisplayTimedTextToPlayer(GetTriggerPlayer(), 0, 0, 12, "Freeze checkpoints: " + _traceMode + " (requires -autodump).");
    }

    internal static void EnableFreezeTraceIfOff()
    {
      if (_traceMode == "off")
      {
        _traceMode = "freeze";
      }
    }

    private static void Ring(string entry)
    {
      TaskRing[TaskRingPos] = entry;
      TaskRingPos = (TaskRingPos + 1) % TaskRing.Length;
    }

    // Rare boundary checkpoints (turning points, recall arrival, arena bursts) write whenever -autodump is active (~15-20/game, 0% FPS impact).
    internal static void Checkpoint(string tag)
    {
      if (AutoDumpFor == null)
      {
        return;
      }

      var entry = SimpleBot.TimeTag(SimpleBot.Clock) + " " + tag;
      Ring(entry);
      WriteCheckpoint(entry);
    }

    // Lightweight freeze-hunt checkpoints (active under -trace freeze|all + -autodump; zero overhead when trace=off).
    internal static void FreezeCheckpoint(string tag)
    {
      if (AutoDumpFor == null || (_traceMode != "freeze" && _traceMode != "all"))
      {
        return;
      }

      WriteCheckpoint(SimpleBot.TimeTag(SimpleBot.Clock) + " " + tag);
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
      var isHero = IsUnitType(u, UNIT_TYPE_HERO);
      if (!isHero && lvl < 2)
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
      if (!isHero)
      {
        // Deduplicate non-hero L2+ casts by (unitType, abil, lvl) over a 10s window so autocasts never drown out logs or disk I/O.
        var key = unitType ^ (abil * 31) ^ (lvl * 131);
        var now = SimpleBot.Clock;
        for (var i = 0; i < _unitCastCount; i++)
        {
          if (_unitCastKey[i] == key && now - _unitCastT[i] < 10f)
          {
            return;
          }
        }

        _unitCastKey[_unitCastPos] = key;
        _unitCastT[_unitCastPos] = now;
        _unitCastLine[_unitCastPos] = "unit-cast " + SimpleBot.TimeTag(now) + " P" + I2S(pid) + " "
          + AiDebug.RawCode(unitType) + " " + AiDebug.RawCode(abil)
          + " L" + I2S(lvl) + " (" + I2S(ix) + "," + I2S(iy) + ")";
        _unitCastPos = (_unitCastPos + 1) % UnitCastRingSize;
        if (_unitCastCount < UnitCastRingSize) _unitCastCount++;

        if (TraceSpells && AutoDumpFor != null)
        {
          var tag = "phase=pre-unit-spell abil=" + AiDebug.RawCode(abil) + " lvl=" + I2S(lvl)
                    + " caster=" + AiDebug.RawCode(unitType) + " pid=P" + I2S(pid)
                    + " at=" + I2S(ix) + "," + I2S(iy);
          WriteCheckpoint(SimpleBot.TimeTag(now) + " " + tag);
        }

        return;
      }

      var keyH = AiDebug.RawCode(unitType) + ":" + AiDebug.RawCode(abil);
      HeroCastCounts[keyH] = HeroCastCounts.TryGetValue(keyH, out var hc) ? hc + 1 : 1;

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

      // Only flush synchronous disk checkpoint when explicitly hunting freezes with -trace freeze|spells|all.
      if (TraceSpells && AutoDumpFor != null)
      {
        var tag = "phase=pre-spell-effect abil=" + AiDebug.RawCode(abil) + " lvl=" + I2S(lvl)
                  + " caster=" + AiDebug.RawCode(unitType) + " pid=P" + I2S(pid)
                  + " at=" + I2S(ix) + "," + I2S(iy);
        if (RuntimeTrace.Observer != null)
        {
          RuntimeTrace.Record(tag);
        }

        WriteCheckpoint(SimpleBot.TimeTag(SimpleBot.Clock) + " " + tag);
      }
    }

    private static void OnImportantDeath()
    {
      if (AutoDumpFor == null || (_traceMode != "freeze" && _traceMode != "all"))
      {
        return;
      }

      var u = GetTriggerUnit();
      if (u == null || (!IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitType(u, UNIT_TYPE_STRUCTURE)))
      {
        return;
      }

      var k = GetKillingUnit();
      var kCode = k != null ? AiDebug.RawCode(GetUnitTypeId(k)) : "-";
      FreezeCheckpoint("op=death unit=" + AiDebug.RawCode(GetUnitTypeId(u))
                       + " pid=P" + I2S(GetPlayerId(GetOwningPlayer(u)))
                       + " killer=" + kCode
                       + " at=" + I2S(R2I(GetUnitX(u))) + "," + I2S(R2I(GetUnitY(u))));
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
      SimpleBot.AuditOrder(u);
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native begin point unit=" + I2S(GetHandleId(u)) + " type=" + I2S(GetUnitTypeId(u)) + " order=" + order + " x=" + R2S(x) + " y=" + R2S(y));
      var result = IssuePointOrder(u, order, x, y);
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native end point result=" + result);
      return result;
    }

    internal static bool PointId(unit u, int order, float x, float y)
    {
      SimpleBot.AuditOrder(u);
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native begin point unit=" + I2S(GetHandleId(u)) + " type=" + I2S(GetUnitTypeId(u)) + " order=" + I2S(order) + " x=" + R2S(x) + " y=" + R2S(y));
      var result = IssuePointOrderById(u, order, x, y);
      if (RuntimeTrace.NativeDetails) RuntimeTrace.Record("native end point result=" + result);
      return result;
    }

    internal static bool TargetId(unit u, int order, widget target)
    {
      SimpleBot.AuditOrder(u);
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
