using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals.Quests
{
  /// <summary>
  /// 0.83.0 (N13) / 0.86.1 (N43): Three separate Stasis Chambers placed in Netherstorm's three CP areas
  /// (Netherstorm n02O, Area 52 n07Q, Farahlon n0CW -- all verified map_query area +-128 walkable).
  /// Each chamber is its own ObjectiveChannelChamber (20 s channel, persistent minimap marker, IObjectiveVisit
  /// so bot Ethereal heroes visit and breach each chamber cleanly).
  /// </summary>
  internal sealed class QuestStasisChambers : QuestData
  {
    internal QuestStasisChambers() : base("Stasis Chambers of Netherstorm",
      "Before K'aresh shattered, the Ethereum sealed rare specimens inside three stasis vaults scattered across "
      + "Netherstorm, Area 52, and Farahlon. Channel at each vault with a hero for 20 seconds to break its "
      + "containment and claim what sleeps within.",
      @"ReplaceableTextures\CommandButtons\BTNBlackEmpireSiphoningCrystal.blp")
    {
      AddObjective(new ObjectiveChannelChamber(
        "Netherstorm", 536f, -19840f, EtherealObjects.ShardGolem, 2, "Crystal Shard Golems"));
      AddObjective(new ObjectiveChannelChamber(
        "Area 52", 1442f, -22306f, EtherealObjects.NetherDrake, 2, "Nether Drakes"));
      AddObjective(new ObjectiveChannelChamber(
        "Farahlon", 2494f, -19573f, EtherealObjects.ObsidianSphinx, 1, "an Obsidian Sphinx"));
    }

    protected override string RewardDescription =>
      "Each Stasis Chamber frees an elite specimen (Shard Golems, Nether Drakes, Obsidian Sphinx). Breaching all "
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

    private sealed class ObjectiveChannelChamber : Objective, IObjectiveVisit
    {
      private const int ChannelSeconds = 20;
      private const float ChannelRadius = 380f;

      private readonly string _areaName;
      private readonly float _x;
      private readonly float _y;
      private readonly int _rewardType;
      private readonly int _rewardCount;
      private readonly string _rewardLabel;
      private readonly rect _visitRect;

      private unit? _chamber;
      private int _held;
      private effect? _fx;
      private lightning? _beam;
      private texttag? _tag;
      private AiRepeat? _poll;

      public rect VisitRect => _visitRect;
      public Legend? VisitLegend => null;
      public int VisitUnitType => 0;
      public int VisitMinLevel => 0;
      public bool VisitHeroOnly => true;

      internal ObjectiveChannelChamber(string areaName, float x, float y, int rewardType, int rewardCount, string rewardLabel)
      {
        _areaName = areaName;
        _x = x;
        _y = y;
        _rewardType = rewardType;
        _rewardCount = rewardCount;
        _rewardLabel = rewardLabel;
        _visitRect = Rect(x - 200f, y - 200f, x + 200f, y + 200f);
        SetDescription("Channel at the " + areaName + " Stasis Chamber for 20 seconds (0/20 s)");
        Position = new Point(x, y);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        _chamber = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), EtherealObjects.StasisChamber, _x, _y, 270f);
        SetUnitInvulnerable(_chamber, true);
        EtherealSoulTrader.ApplyTint(_chamber);

        _poll = AiApi.Every("ethereal chamber " + _areaName, 1f, () => Tick(faction));
      }

      private void ClearVisuals()
      {
        if (_fx != null)
        {
          DestroyEffect(_fx);
          _fx = null;
        }

        if (_beam != null)
        {
          DestroyLightning(_beam);
          _beam = null;
        }

        if (_tag != null)
        {
          DestroyTextTag(_tag);
          _tag = null;
        }
      }

      private void Tick(Faction faction)
      {
        var p = faction.Player;
        if (Progress == QuestProgress.Complete || p == null)
        {
          ClearVisuals();
          _poll?.Stop();
          _poll = null;
          return;
        }

        var channeller = FindChanneller(p);
        if (channeller == null)
        {
          if (_held > 0)
          {
            _held = 0;
            SetDescription("Channel at the " + _areaName + " Stasis Chamber for 20 seconds (0/20 s)");
          }

          ClearVisuals();
          return;
        }

        _held++;
        var ux = GetUnitX(channeller);
        var uy = GetUnitY(channeller);
        if (_fx == null)
        {
          _fx = AddSpecialEffectTarget("Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTarget.mdl", channeller, "origin");
          _beam = AddLightningEx("DRAM", true, ux, uy, 90f, _x, _y, 160f);
          SetUnitAnimation(channeller, "channel");
        }
        else if (_beam != null)
        {
          MoveLightningEx(_beam, true, ux, uy, 90f, _x, _y, 160f);
        }

        if (_tag == null)
        {
          _tag = CreateTextTag();
          SetTextTagPermanent(_tag, true);
        }

        var rem = ChannelSeconds - _held;
        SetTextTagText(_tag, "|cffaa88ffBreaching " + _areaName + ": " + I2S(rem > 0 ? rem : 0) + "s|r", 0.024f);
        SetTextTagPos(_tag, _x - 80f, _y, 140f);
        SetDescription("Channel at the " + _areaName + " Stasis Chamber for 20 seconds ({n}/20 s)", ("{n}", I2S(_held)));

        if (_held < ChannelSeconds)
        {
          return;
        }

        ClearVisuals();
        if (_chamber != null && GetUnitTypeId(_chamber) != 0)
        {
          SetUnitOwner(_chamber, p, true);
        }

        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\NightElf\\ManaBurn\\ManaBurnTarget.mdl", _x, _y));
        for (var k = 0; k < _rewardCount; k++)
        {
          var ox = _rewardCount == 1 ? 0f : (k == 0 ? -96f : 96f);
          var u = CreateUnit(p, _rewardType, _x + ox, _y - 96f, 270f);
          EtherealSoulTrader.ApplyTint(u);
        }

        DisplayTimedTextToPlayer(p, 0, 0, 12f,
          "|cffaa88ff" + _areaName + " Stasis Chamber breached!|r Freed " + _rewardLabel + ".");
        Progress = QuestProgress.Complete;
        _poll?.Stop();
        _poll = null;
      }

      private unit? FindChanneller(player p)
      {
        var allowAny = AiApi.IsBot(p) && !HasLivingHero(p);
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, _x, _y, ChannelRadius, null);
        unit? found = null;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetOwningPlayer(u) != p || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
              || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitIllusion(u))
          {
            continue;
          }

          if (IsUnitType(u, UNIT_TYPE_HERO))
          {
            found = u;
            break;
          }

          if (allowAny && found == null)
          {
            found = u;
          }
        }

        DestroyGroup(g);
        return found;
      }

      private static bool HasLivingHero(player p)
      {
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        var has = false;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitIllusion(u) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
          {
            has = true;
            break;
          }
        }

        DestroyGroup(g);
        return has;
      }
    }
  }
}
