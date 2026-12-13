using System.Collections.Generic;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg
{
  /// <summary>
  /// 0.83.0 (N37): Northrend's Grizzlemaw stump (oZs3, upat="" so QuestAndrassil is never blocked) + the 4 stump-side
  /// Polar Furbolgs sheltered as Neutral Passive until the Furbolgs bring the Claw of Ursoc to Grizzlemaw.
  /// </summary>
  internal static class GrizzlemawEvent
  {
    internal const float StumpX = 5216f;
    internal const float StumpY = 18592f;

    private static unit _stump;
    private static readonly List<unit> _tribe = new();
    private static bool _claimed;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("grizzlemaw setup", () =>
        {
          var passive = Player(PLAYER_NEUTRAL_PASSIVE);
          _stump = CreateUnit(passive, Objects0830.Grizzlemaw, StumpX, StumpY, 278.65f);
          // 0.83.1 (maintainer): the map's own stump (the dead huge tree B00W, restored by void_layout_0831.py) is
          // what you see; the building stands exactly on it and is invisible (its model is the living tree)
          SetUnitX(_stump, StumpX);
          SetUnitY(_stump, StumpY);
          SetUnitVertexColor(_stump, 255, 255, 255, 0);
          SetUnitInvulnerable(_stump, true);

          // Protect the 4 stump-side Polar Furbolgs from early neutral clears (eastern 2 stay guarding n03U CP)
          var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
          var g = CreateGroup();
          GroupEnumUnitsOfPlayer(g, hostile, null);
          unit u;
          while ((u = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, u);
            if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
            {
              continue;
            }

            var x = GetUnitX(u);
            var y = GetUnitY(u);
            if (x >= 4200f && x <= 5450f && y >= 17950f && y <= 18400f)
            {
              var id = GetUnitTypeId(u);
              if (id == FourCC("nfpl") || id == FourCC("nfps") || id == FourCC("nfpe") || id == FourCC("nfpu"))
              {
                SetUnitOwner(u, passive, true);
                SetUnitInvulnerable(u, true);
                _tribe.Add(u);
              }
            }
          }

          DestroyGroup(g);
        });
      });
    }

    internal static void Claim(Faction furbolgs)
    {
      if (_claimed || furbolgs == null || furbolgs.Player == null)
      {
        return;
      }

      _claimed = true;
      var p = furbolgs.Player;

      if (_stump != null && GetUnitTypeId(_stump) != 0)
      {
        SetUnitOwner(_stump, p, true);
        SetUnitInvulnerable(_stump, true);
      }

      for (var i = 0; i < _tribe.Count; i++)
      {
        var u = _tribe[i];
        if (u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          SetUnitOwner(u, p, true);
          SetUnitInvulnerable(u, false);
        }
      }

      furbolgs.ModObjectLimit(Objects0830.SnowFurbolg, 6);
      CreateUnit(p, Objects0830.SnowFurbolg, StumpX - 160f, StumpY - 220f, 270f);
      CreateUnit(p, Objects0830.SnowFurbolg, StumpX + 160f, StumpY - 220f, 270f);
      DestroyEffect(AddSpecialEffect(@"Abilities\Spells\NightElf\Tranquility\TranquilityTarget.mdl", StumpX, StumpY));

      FurbolgFallback.UrsocsDenUnlocked = true;
      AiApi.AddHeadquarters(FurbolgFaction.FactionName, Objects0830.Grizzlemaw);
      AiApi.InvalidateRecallCache(p);

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cffffcc00Grizzlemaw awakens!|r The Polar Furbolgs of Northrend answer the Claw of Ursoc -- the tribes gain Ursoc's Den (+1 armor and frost resistance) and Snow Furbolgs.");
      }

      PingMinimap(StumpX, StumpY, 5f);
      AiApi.LogPin("Furbolgs: Grizzlemaw claimed (Snow Furbolgs limit 6 + Ursoc's Den)");
    }
  }

  internal sealed class QuestGrizzlemaw : QuestData
  {
    internal QuestGrizzlemaw() : base("The Grizzlemaw",
      "Far to the north, the polar furbolgs still shelter within the hollowed stump of Vordrassil. Bring the bearer "
      + "of the Claw of Ursoc to Grizzlemaw to unite the northern tribes with Timbermaw Hold.",
      @"ReplaceableTextures\CommandButtons\BTNFurbolgElder.blp")
    {
      AddObjective(new ObjectiveBringClaw());
    }

    protected override string RewardDescription =>
      "Gain Grizzlemaw (trains up to 6 Grizzlemaw Snow Furbolgs and serves as a Northrend recall anchor), the local "
      + "polar furbolgs join you, and every furbolg gains Ursoc's Den (+1 armor and Resistant Skin)";

    protected override void OnComplete(Faction completingFaction)
    {
      GrizzlemawEvent.Claim(completingFaction);
    }

    private sealed class ObjectiveBringClaw : Objective
    {
      private const float Reach = 450f;

      internal ObjectiveBringClaw()
      {
        SetDescription("Bring the carrier of the Claw of Ursoc to Grizzlemaw in the Grizzly Hills");
        Position = new(GrizzlemawEvent.StumpX, GrizzlemawEvent.StumpY);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        AiRepeat poll = null;
        poll = AiApi.Every("grizzlemaw claw", 1.5f, () =>
        {
          var p = faction.Player;
          if (Progress == QuestProgress.Complete || p == null)
          {
            poll.Stop();
            return;
          }

          var carrier = FurbolgClaw.ClawCarrier;
          if (carrier == null)
          {
            return;
          }

          var cOwner = GetOwningPlayer(carrier);
          var friendly = cOwner == p || (GetPlayerId(cOwner) < 24 && IsPlayerAlly(cOwner, p));
          if (!friendly)
          {
            return;
          }

          var dx = GetUnitX(carrier) - GrizzlemawEvent.StumpX;
          var dy = GetUnitY(carrier) - GrizzlemawEvent.StumpY;
          var botCp = false;
          if (AiApi.IsBot(p))
          {
            var cp = AiApi.SafeCp(UNIT_N03U_GRIZZLY_HILLS);
            if (cp != null && cp.Unit != null)
            {
              var cpOwner = GetOwningPlayer(cp.Unit);
              botCp = cpOwner == p || (GetPlayerId(cpOwner) < 24 && IsPlayerAlly(cpOwner, p));
            }
          }

          if (dx * dx + dy * dy <= Reach * Reach || botCp)
          {
            Progress = QuestProgress.Complete;
            poll.Stop();
          }
        });
      }
    }
  }
}
