using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N25): The Void Well — Black Empire raises Quel'Danas (n03N) to Control Level 10 under its own control
  /// (not teammates') to twist the Sunwell into the Void Well (nZd0, training up to 12 Ren'dorei Void Rangers nZd1).
  /// Replaces (or recreates if destroyed) the 8x8 Sunwell structure cleanly without BlzSetUnitSkin.
  /// </summary>
  internal static class VoidSunwellEvent
  {
    private const float SunwellX = 18560f;
    private const float SunwellY = 21824f;

    private static bool _transformed;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("void sunwell setup", () =>
        {
          if (FactionManager.TryGetFactionByName("Black Empire", out var be))
          {
            be.AddQuest(new QuestVoidSunwell());
          }
        });
      });
    }

    internal static void TransformSunwell(Faction blackEmpire)
    {
      var p = blackEmpire?.Player;
      if (p == null || _transformed)
      {
        return;
      }

      _transformed = true;
      var sunwell = AllLegends.Quel.Sunwell;
      var old = sunwell.Unit;
      var x = SunwellX;
      var y = SunwellY;
      var facing = 270f;

      if (old != null && GetUnitTypeId(old) != 0)
      {
        x = GetUnitX(old);
        y = GetUnitY(old);
        facing = GetUnitFacing(old);
      }

      var well = unit.Create(p, Objects0840.VoidWell, x, y, facing);
      if (old != null && GetUnitTypeId(old) != 0)
      {
        old.TransferItems(well);
        old.SafeDisposeDeferred();
      }

      well.SetPosition(x, y);
      SetUnitVertexColor(well, 170, 140, 255, 135);
      sunwell.Unit = well;
      sunwell.Capturable = true;
      sunwell.Essential = false;

      blackEmpire.ModObjectLimit(Objects0840.Rendorei, 12);
      for (var i = 0; i < 3; i++)
      {
        var r = CreateUnit(p, Objects0840.Rendorei, x - 160f + 160f * i, y - 260f, 270f);
        SetUnitVertexColor(r, 170, 140, 255, 135);
      }

      // Tint every trained Ren'dorei Void Ranger
      var trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(trig, Player(i), EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      }

      TriggerAddAction(trig, () =>
      {
        var u = GetTrainedUnit();
        if (u != null && GetUnitTypeId(u) == Objects0840.Rendorei)
        {
          SetUnitVertexColor(u, 170, 140, 255, 135);
        }
      });

      AiApi.InvalidateRecallCache(p);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\ManaBurn\\ManaBurnTarget.mdl", x, y));
      PingMinimap(x, y, 6f);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
          "|cffaa55ffTHE VOID WELL AWAKENS!|r The Black Empire has twisted the Sunwell of Quel'Danas into a fount of Void energy, birthing the Ren'dorei!");
      }

      AiApi.LogPin("Void Sunwell: Black Empire twisted Sunwell into nZd0 (+12 Ren'dorei)");
    }
  }

  internal sealed class QuestVoidSunwell : QuestData
  {
    internal QuestVoidSunwell() : base("The Void Well",
      "The Sunwell of Quel'Danas resonates with cosmic power. Claim the Isle of Quel'Danas yourself and raise it to "
      + "Control Level 10 to corrupt the font into a Void Well and bind the Ren'dorei to N'Zoth.",
      @"ReplaceableTextures\CommandButtons\BTNEtherealFormOn.blp")
    {
      Global = true;
      AddObjective(new ObjectiveOwnControlLevel(UNIT_N03N_QUEL_DANAS, 10));
    }

    protected override string RewardDescription =>
      "Transforms the Sunwell into the Void Well (capturable, trains up to 12 Ren'dorei Void Rangers) and rallies 3 Ren'dorei";

    protected override void OnComplete(Faction completingFaction)
    {
      VoidSunwellEvent.TransformSunwell(completingFaction);
    }

    private sealed class ObjectiveOwnControlLevel : Objective
    {
      private readonly int _cpType;
      private readonly int _level;

      internal ObjectiveOwnControlLevel(int cpType, int level)
      {
        _cpType = cpType;
        _level = level;
        var cp = AiApi.SafeCp(cpType);
        var cpName = cp != null ? cp.Name : "Quel'Danas";
        SetDescription("Personally hold {cp} at Control Level {lvl} (0/{lvl})",
          ("{cp}", cpName), ("{lvl}", I2S(level)));
        if (cp != null && cp.Unit != null)
        {
          Position = new Point(GetUnitX(cp.Unit), GetUnitY(cp.Unit));
          DisplaysPosition = true;
        }
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat poll = null;
        poll = AiApi.Every("void sunwell cp", 2f, () =>
        {
          var p = faction.Player;
          if (Progress == QuestProgress.Complete || p == null)
          {
            poll.Stop();
            return;
          }

          var cp = AiApi.SafeCp(_cpType);
          if (cp == null || cp.Unit == null)
          {
            return;
          }

          var cur = GetOwningPlayer(cp.Unit) == p ? (int)cp.ControlLevel : 0;
          SetDescription("Personally hold {cp} at Control Level {lvl} ({cur}/{lvl})",
            ("{cp}", cp.Name), ("{lvl}", I2S(_level)), ("{cur}", I2S(cur > _level ? _level : cur)));
          if (cur >= _level)
          {
            Progress = QuestProgress.Complete;
            poll.Stop();
          }
        });
      }
    }
  }
}
