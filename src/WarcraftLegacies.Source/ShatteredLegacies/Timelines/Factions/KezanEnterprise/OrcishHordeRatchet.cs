using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives.ControlPointBased;
using WarcraftLegacies.Source.Objectives.UnitBased;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise
{
  // 0.84.0 (N58): Orcish Horde pre-fall goblin hooks replacing "The Darkspear Trolls":
  // 1) "Ratchet Outpost": reach Regions.Ratchet_Unlock_1 -> rescues Ratchet outpost and unlocks Gazlowe (NZa0).
  // 2) "Trade with Kezan": launches a shootable-down Trade Zeppelin (nZa0) flying Ratchet <-> Kezan via SkyLanes;
  //    every finished round trip pays gold while the Orcs hold Kezan (n04Z).
  internal static class OrcishHordeRatchet
  {
    internal const float RatchetX = -10400f;
    internal const float RatchetY = -3616f;
    private const float KezanX = -960f;
    private const float KezanY = -7168f;
    private const int RoundTripGold = 65;
    private const float RespawnCooldown = 45f;

    private static List<unit> _ratchetUnits = new();
    private static bool _prepared;
    private static player _orcPlayer;
    private static unit _zeppelin;
    private static bool _headingToKezan;
    private static bool _tradeActive;
    private static float _clock;
    private static float _respawnAt;
    private static float _legStart;
    internal static int Earned;

    internal static void Setup()
    {
      if (_prepared)
      {
        return;
      }

      _prepared = true;
      _ratchetUnits = Regions.Ratchet_Unlock_1.PrepareUnitsForRescue(RescuePreparationMode.HideNonStructures);
      SkyLanes.Register(Objects084.RatchetTradeZeppelin);
      FactionManager.FactionRegistered += OnFactionRegistered;
    }

    private static void OnFactionRegistered(Faction faction)
    {
      if (faction.Name != "Orcish Horde")
      {
        return;
      }

      var ratchetQuest = new QuestRatchetOutpost();
      faction.AddQuest(ratchetQuest);
      faction.AddQuest(new QuestTradeWithKezan(ratchetQuest));
    }

    internal static void OnRatchetRescued(player p)
    {
      _orcPlayer = p;
      p.RescueGroup(_ratchetUnits);
      StartCps.Give(p, UNIT_N0A6_RATCHET);
      SetPlayerTechResearched(p, Objects084.QuestRatchetOutpost, 1);
      CreateUnit(p, Objects084.OrcGazlowe, RatchetX, RatchetY - 220f, 270f);
      AiApi.LogPin("Orcish Horde: Ratchet Outpost rescued, Gazlowe joined");
    }

    internal static void StartTrade(player p)
    {
      if (_tradeActive)
      {
        return;
      }

      _orcPlayer = p;
      _tradeActive = true;
      _respawnAt = 0f;
      AiApi.Every("orc kezan trade", 2f, TickTrade);
      SpawnZeppelin();
    }

    internal static void StopTrade()
    {
      _tradeActive = false;
      if (_zeppelin != null && GetUnitTypeId(_zeppelin) != 0)
      {
        RemoveUnit(_zeppelin);
        _zeppelin = null;
      }
    }

    private static bool HoldsCp(player p, int cpType)
    {
      var cp = AiApi.SafeCp(cpType);
      return cp != null && cp.Unit != null && GetOwningPlayer(cp.Unit) == p;
    }

    private static void SpawnZeppelin()
    {
      if (_orcPlayer == null || !HoldsCp(_orcPlayer, UNIT_N0A6_RATCHET) || !HoldsCp(_orcPlayer, UNIT_N04Z_KEZAN))
      {
        return;
      }

      _zeppelin = CreateUnit(_orcPlayer, Objects084.RatchetTradeZeppelin, RatchetX, RatchetY, 0f);
      _headingToKezan = true;
      _legStart = _clock;
      IssuePointOrderById(_zeppelin, ORDER_MOVE, KezanX, KezanY);
    }

    private static void TickTrade()
    {
      if (!_tradeActive || _orcPlayer == null)
      {
        return;
      }

      if (_orcPlayer.GetPlayerData().Faction?.Name != "Orcish Horde")
      {
        StopTrade();
        return;
      }

      _clock += 2f;
      if (_zeppelin == null || GetUnitTypeId(_zeppelin) == 0 || GetUnitState(_zeppelin, UNIT_STATE_LIFE) <= 0.405f)
      {
        if (_zeppelin != null)
        {
          _zeppelin = null;
          _respawnAt = _clock + RespawnCooldown;
        }

        if (_clock >= _respawnAt)
        {
          SpawnZeppelin();
        }

        return;
      }

      if (SkyLanes.IsFlying(_zeppelin))
      {
        return;
      }

      var tx = _headingToKezan ? KezanX : RatchetX;
      var ty = _headingToKezan ? KezanY : RatchetY;
      var dx = GetUnitX(_zeppelin) - tx;
      var dy = GetUnitY(_zeppelin) - ty;
      var arrived = dx * dx + dy * dy < 600f * 600f || _clock - _legStart > 200f;
      if (!arrived)
      {
        if (GetUnitCurrentOrder(_zeppelin) == 0)
        {
          IssuePointOrderById(_zeppelin, ORDER_MOVE, tx, ty);
        }

        return;
      }

      if (_headingToKezan)
      {
        _headingToKezan = false;
        _legStart = _clock;
        IssuePointOrderById(_zeppelin, ORDER_MOVE, RatchetX, RatchetY);
      }
      else
      {
        if (HoldsCp(_orcPlayer, UNIT_N04Z_KEZAN))
        {
          SetPlayerState(_orcPlayer, PLAYER_STATE_RESOURCE_GOLD,
            GetPlayerState(_orcPlayer, PLAYER_STATE_RESOURCE_GOLD) + RoundTripGold);
          Earned += RoundTripGold;
          var tt = CreateTextTag();
          SetTextTagText(tt, "+" + I2S(RoundTripGold) + "g", 0.023f);
          SetTextTagPos(tt, RatchetX, RatchetY, 64f);
          SetTextTagColor(tt, 255, 220, 0, 255);
          SetTextTagVelocity(tt, 0f, 0.03f);
          SetTextTagPermanent(tt, false);
          SetTextTagLifespan(tt, 2.5f);
          SetTextTagFadepoint(tt, 1.5f);
        }

        _headingToKezan = true;
        _legStart = _clock;
        IssuePointOrderById(_zeppelin, ORDER_MOVE, KezanX, KezanY);
      }
    }

    internal sealed class QuestRatchetOutpost : QuestData
    {
      internal QuestRatchetOutpost()
        : base("Ratchet Outpost",
          "Gazlowe and the goblins of Ratchet are ready to cut a deal with the Horde. Reach the harbour to secure their workshops and enlist Gazlowe.",
          @"ReplaceableTextures\CommandButtons\BTNHeroTinker.blp")
      {
        AddObjective(new ObjectiveAnyUnitInRect(Regions.Ratchet_Unlock_1, "Ratchet", true));
        ResearchId = Objects084.QuestRatchetOutpost;
      }

      public override string RewardFlavour =>
        "Gazlowe tips his goggles and signs the charter. Ratchet's workshops and goblin engineers now back the Horde.";

      protected override string RewardDescription =>
        "Gain control of the Ratchet outpost and unlock Gazlowe at the Altar of Storms";

      protected override void OnComplete(Faction completingFaction)
      {
        if (completingFaction.Player != null)
        {
          OrcishHordeRatchet.OnRatchetRescued(completingFaction.Player);
        }
      }
    }

    internal sealed class QuestTradeWithKezan : QuestData
    {
      internal QuestTradeWithKezan(QuestData ratchetQuest)
        : base("Trade with Kezan",
          "With Ratchet secured, claim Kezan across the South Seas to open a sky-lane trade route. A trade zeppelin flies between Ratchet and Kezan, paying gold each round trip while you hold Kezan -- enemies may shoot it down.",
          @"ReplaceableTextures\CommandButtons\BTNGoblinZeppelin.blp")
      {
        AddObjective(new Objectives.QuestBased.ObjectiveQuestComplete(ratchetQuest));
        AddObjective(new ObjectiveControlPoint(UNIT_N04Z_KEZAN));
      }

      public override string RewardFlavour =>
        "The sky lane between Ratchet and Kezan is open. Goblin zeppelins haul cargo back and forth as long as Kezan stays in Horde hands.";

      protected override string RewardDescription =>
        "Launches a vulnerable Trade Zeppelin flying Ratchet <-> Kezan, paying 65 gold per completed round trip while you hold Kezan";

      protected override void OnComplete(Faction completingFaction)
      {
        if (completingFaction.Player != null)
        {
          OrcishHordeRatchet.StartTrade(completingFaction.Player);
        }
      }
    }
  }
}
