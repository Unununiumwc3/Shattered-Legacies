using System;
using System.Collections.Generic;

namespace MacroTools.Utils;

/// <summary>Deterministic callback breadcrumbs; no wall-clock decisions or gameplay changes.</summary>
public static class RuntimeTrace
{
  public static readonly List<string> Stack = new();
  public static Action<string>? Observer;
  public static bool NativeDetails;
  public static int Sequence;
  public static int MaxDepth;
  public static int ObserverErrors;

  public static void Enter(string name)
  {
    // [BOT] Zero allocation / zero try-catch closure overhead when tracing is off.
    if (Observer == null) return;
    Stack.Add(name);
    if (Stack.Count > MaxDepth) MaxDepth = Stack.Count;
    Record("begin " + name);
  }

  public static void Exit()
  {
    if (Observer == null || Stack.Count == 0) return;
    var name = Stack[Stack.Count - 1];
    Stack.RemoveAt(Stack.Count - 1);
    Record("end " + name);
  }

  public static void Record(string message)
  {
    if (Observer == null) return;
    Sequence++;
    try { Observer("#" + Sequence + " depth=" + Stack.Count + " " + message); }
    catch (Exception) { ObserverErrors++; } // diagnostics must never abort gameplay
  }
}
