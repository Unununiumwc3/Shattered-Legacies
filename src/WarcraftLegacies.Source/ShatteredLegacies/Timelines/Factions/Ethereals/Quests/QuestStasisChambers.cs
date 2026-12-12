using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals.Quests
{
  /// <summary>
  /// 0.83.0 (N13): 3 Stasis Chambers in open Netherstorm pockets clear of Sunfury buildings; breaching each frees
  /// an elite specimen, and all 3 raise Arcane Annihilator limit from 6 to 8.
  /// </summary>
  internal sealed class QuestStasisChambers : QuestData
  {
    internal QuestStasisChambers() : base("Stasis Chambers of Netherstorm",
      "Before K'aresh shattered, the Ethereum sealed rare specimens inside three stasis vaults scattered across "
      + "Netherstorm. Reach each vault with a hero to break its containment and claim what sleeps within.",
      @"ReplaceableTextures\CommandButtons\BTNBlackEmpireSiphoningCrystal.blp")
    {
      AddObjective(new ObjectiveChambers());
    }

    protected override string RewardDescription =>
      "Each Stasis Chamber frees an elite specimen (Shard Golems, Nether Drakes, Obsidian Sphinx); breaching all "
      + "three increases your Arcane Annihilator limit from 6 to 8";

    protected override void OnComplete(Faction completingFaction)
    {
      completingFaction.ModObjectLimit(EtherealObjects.ArcaneAnnihilator, 2);
      var p = completingFaction.Player;
      if (p != null)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 15f,
          "|cffaa88ffAll Stasis Chambers breached!|r Your Arcane Annihilator limit increases to 8.");
      }
    }

    private sealed class ObjectiveChambers : Objective
    {
      private static float[] ChamberX = { -500f, 1500f, 2300f };
      private static float[] ChamberY = { -20000f, -22400f, -21600f };
      private static int[] RewardType = { EtherealObjects.ShardGolem, EtherealObjects.NetherDrake, EtherealObjects.ObsidianSphinx };
      private static int[] RewardCount = { 2, 2, 1 };
      private static string[] RewardLabel = { "Crystal Shard Golems", "Nether Drakes", "an Obsidian Sphinx" };

      private readonly unit[] _chambers = new unit[3];
      private readonly bool[] _opened = new bool[3];
      private int _count;

      internal ObjectiveChambers()
      {
        SetDescription("Breach the 3 Ethereum Stasis Chambers in Netherstorm with a hero (0/3)");
        Position = new(ChamberX[0], ChamberY[0]);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        var passive = Player(PLAYER_NEUTRAL_PASSIVE);
        for (var i = 0; i < 3; i++)
        {
          var c = CreateUnit(passive, EtherealObjects.StasisChamber, ChamberX[i], ChamberY[i], 270f);
          SetUnitInvulnerable(c, true);
          EtherealSoulTrader.ApplyTint(c);
          _chambers[i] = c;
        }

        AiRepeat poll = null;
        poll = AiApi.Every("ethereal stasis", 1f, () =>
        {
          if (Progress == QuestProgress.Complete || faction.Player == null)
          {
            poll.Stop();
            return;
          }

          var p = faction.Player;
          var bot = AiApi.IsBot(p);
          for (var i = 0; i < 3; i++)
          {
            if (_opened[i])
            {
              continue;
            }

            if (HasClaimerNear(p, ChamberX[i], ChamberY[i], bot))
            {
              _opened[i] = true;
              _count++;
              if (_chambers[i] != null && GetUnitTypeId(_chambers[i]) != 0)
              {
                SetUnitOwner(_chambers[i], p, true);
              }

              DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\ManaBurn\\ManaBurnTarget.mdl",
                ChamberX[i], ChamberY[i]));
              for (var k = 0; k < RewardCount[i]; k++)
              {
                var u = CreateUnit(p, RewardType[i], ChamberX[i] + 90f * (k == 0 ? -1f : 1f), ChamberY[i] - 90f, 270f);
                EtherealSoulTrader.ApplyTint(u);
              }

              DisplayTimedTextToPlayer(p, 0, 0, 12f,
                "|cffaa88ffStasis Chamber breached!|r Freed " + RewardLabel[i] + " (" + I2S(_count) + "/3).");
              SetDescription("Breach the 3 Ethereum Stasis Chambers in Netherstorm with a hero ({n}/3)",
                ("{n}", I2S(_count)));

              // Ping next unopened chamber for the player
              for (var j = 0; j < 3; j++)
              {
                if (!_opened[j])
                {
                  PingMinimap(ChamberX[j], ChamberY[j], 4f);
                  break;
                }
              }

              if (_count >= 3)
              {
                Progress = QuestProgress.Complete;
                poll.Stop();
                return;
              }
            }
          }
        });
      }

      private static bool HasClaimerNear(player p, float x, float y, bool allowNonHero)
      {
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, x, y, 360f, null);
        var ok = false;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetOwningPlayer(u) != p || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
              || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitIllusion(u))
          {
            continue;
          }

          if (allowNonHero || IsUnitType(u, UNIT_TYPE_HERO))
          {
            ok = true;
            break;
          }
        }

        DestroyGroup(g);
        return ok;
      }
    }
  }
}
