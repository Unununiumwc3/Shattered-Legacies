using MacroTools.Utils;

namespace WarcraftLegacies.Source.Ai;

// Instrument the actual native call, not just the surrounding AI decision.
internal static class AiNativeTrace
{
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
}
