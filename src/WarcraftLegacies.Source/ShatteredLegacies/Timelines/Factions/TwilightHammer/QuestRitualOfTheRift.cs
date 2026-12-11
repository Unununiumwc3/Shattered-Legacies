using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;

/// <summary>
/// 0.81.3 (maintainer): the way out of Deepholm is a quest, no longer a research. Hold Lorthuna's Gate at the end of
/// the snake and keep a hero inside the rune circle before the gate for 30 seconds (a bot's hero counts once the gate
/// is held -- its armies walk the lane anyway). Then the rift to the Twilight Highlands opens (DeepholmEvent.OpenRift).
/// </summary>
internal sealed class QuestRitualOfTheRift : QuestData
{
  internal const float CircleX = -27636f;
  internal const float CircleY = 9330f;

  internal QuestRitualOfTheRift() : base("Ritual of the Rift",
    "Deepholm is sealed from Azeroth. At its northern end, before Lorthuna's Gate, a rune circle remembers the way. Hold the gate and let a hero perform the ritual inside the circle.",
    @"ReplaceableTextures\CommandButtons\BTNPortal.blp")
  {
    AddObjective(new ObjectiveControlPoint(DungeonObjects.LorthunasGate));
    AddObjective(new ObjectiveRuneCircle());
  }

  protected override string RewardDescription =>
    "The rift opens: a gate leads from Deepholm to the arch south of the Twilight Citadel, both ways.";

  protected override void OnComplete(Faction faction) => DeepholmEvent.OpenRift();

  private sealed class ObjectiveRuneCircle : Objective
  {
    private const float Radius = 220f;
    private const int Needed = 30;
    private int _held;
    private effect _circle;

    internal ObjectiveRuneCircle()
    {
      SetDescription("A hero performs the ritual in the rune circle before Lorthuna's Gate (30 seconds)");
      Position = new(CircleX, CircleY);
      DisplaysPosition = true;
    }

    public override void OnAdd(Faction faction)
    {
      _circle = AddSpecialEffect("Doodads\\Cinematic\\GlowingRunes\\GlowingRunes6.mdl", CircleX, CircleY);
      AiRepeat t = null;
      t = AiApi.Every("ritual of the rift", 1f, () =>
      {
        if (Progress == QuestProgress.Complete || faction.Player == null)
        {
          t.Stop();
          return;
        }

        if (HeroInCircle(faction.Player) || BotHoldsGate(faction.Player))
        {
          _held++;
          if (_held % 5 == 0 || _held == 1)
          {
            DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\Purge\\PurgeBuffTarget.mdl", CircleX, CircleY));
          }
        }
        else
        {
          _held = 0;
        }

        SetDescription("A hero performs the ritual in the rune circle before Lorthuna's Gate ({n}/30 seconds)",
          ("{n}", I2S(_held > Needed ? Needed : _held)));
        if (_held >= Needed)
        {
          Progress = QuestProgress.Complete;
          if (_circle != null)
          {
            DestroyEffect(_circle);
            _circle = null;
          }

          t.Stop();
        }
      });
    }

    private static bool HeroInCircle(player p)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, CircleX, CircleY, Radius, null);
      var found = false;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!found && GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO)
            && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitIllusion(u))
        {
          found = true;
        }
      }

      DestroyGroup(g);
      return found;
    }

    private static bool BotHoldsGate(player p)
    {
      if (!AiApi.IsBot(p))
      {
        return false;
      }

      var cp = AiApi.SafeCp(DungeonObjects.LorthunasGate);
      return cp != null && cp.Unit != null && GetOwningPlayer(cp.Unit) == p;
    }
  }
}
