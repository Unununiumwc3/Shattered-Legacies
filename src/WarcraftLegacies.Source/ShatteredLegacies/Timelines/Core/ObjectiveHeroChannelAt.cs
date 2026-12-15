using MacroTools.Quests;
using MacroTools.Wrappers;
using WarcraftLegacies.Source.Objectives;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.84.0 (N68/N70): reusable channeling objective for ANY living hero of an eligible faction (wraps WL's Channel
  // so players get the standard countdown timer bar, channeling animation, and interruption-on-move/damage).
  internal sealed class ObjectiveHeroChannelAt : Objective
  {
    private const string TargetEffect = "war3mapImported\\Fortitude Rune Aura.mdx";

    private readonly int _duration;
    private readonly float _facing;
    private readonly string _timerTitle;
    private readonly TriggerWrapper _enterTrig = new();
    private Channel _channel;

    internal ObjectiveHeroChannelAt(float x, float y, float halfSize, string placeName, int duration,
      float facing, string timerTitle)
    {
      _duration = duration;
      _facing = facing;
      _timerTitle = timerTitle;

      var r = new Rectangle(x - halfSize, y - halfSize, x + halfSize, y + halfSize);
      var reg = RectToRegion(r.Rect);
      Position = new Point(x, y);
      DisplaysPosition = true;
      MapEffectPath = TargetEffect;
      SetDescription("Have any hero channel at " + placeName + " for " + I2S(duration) + " seconds");

      _enterTrig.Trigger.RegisterEnterRegion(reg);
      _enterTrig.Trigger.AddAction(OnEnter);
    }

    private void OnEnter()
    {
      var u = GetTriggerUnit();
      if (u == null || !IsUnitType(u, UNIT_TYPE_HERO) || !UnitAlive(u))
      {
        return;
      }

      if (!EligibleFactions.Contains(GetOwningPlayer(u)) || _channel != null || Progress != QuestProgress.Incomplete)
      {
        return;
      }

      _channel = new Channel(u, _duration, _facing, Position, _timerTitle);
      _channel.Finished += OnChannelEnd;
    }

    private void OnChannelEnd(Channel ch)
    {
      if (ch.FinishedWithoutInterruption)
      {
        Progress = QuestProgress.Complete;
      }

      ch.Finished -= OnChannelEnd;
      ch.Dispose();
      _channel = null;
    }
  }
}
