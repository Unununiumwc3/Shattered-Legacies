using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.84.0 (N70) / 0.89.2: Magtheridon starts chained at Hellfire Citadel (o008, Fel Horde) where Illidan imprisoned
  // him in lore. Fel Horde gets Warbringer O'mrogg (OZa2) instead.
  // Burning Legion receives "Unchain the Pit Lord": channel any Legion hero beside chained Magtheridon for 60s to
  // shatter his chains, gain Magtheridon (Nmag, limit 1, revivable at Altar of Destruction), and spawn him immediately.
  // He is pinned between four dark pillars (Doodads/Terrain_Layout_0855.json) by Aerial Shackles lightning (LEAS).
  internal static class ChainedMagtheridonEvent
  {
    // 0.89.2: clear 512x512 courtyard spot NW of Hellfire Citadel o008 (960, -26688); pillars moved by content_0893.py
    internal const float SpotX = 240f;
    internal const float SpotY = -26152f;
    private const float PillarOffset = 200f;    // terrain/layout_0855.py: the pillars stand at the spot +-200, +-200
    private const float PillarTopZ = 250f;      // above the ground: the shackle leaves the pillar's upper half
    private const float BodyZ = 140f;           // above the ground: the Pit Lord's chest
    private static readonly System.Collections.Generic.List<lightning> Shackles = new();

    private static unit _chained;
    private static bool _freed;
    private static AiRepeat _botGuide;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("chained magtheridon setup", Init);
      });
    }

    private static void Init()
    {
      _chained = CreateUnit(player.NeutralPassive, Objects084.ChainedMagtheridon, SpotX, SpotY, 315f);
      SetUnitInvulnerable(_chained, true);
      PauseUnit(_chained, true);
      Shackle();

      if (FactionManager.TryGetFactionByName("Legion", out var legion))
      {
        legion.ModObjectLimit(UNIT_NMAG_LORD_OF_OUTLAND_FEL, 0);
        legion.AddQuest(new QuestUnchainMagtheridon());
      }

      _botGuide = AiApi.Every("magtheridon bot guide", 6f, TickBotGuide);
    }

    private static float GroundZ(float x, float y)
    {
      var loc = Location(x, y);
      var z = GetLocationZ(loc);
      RemoveLocation(loc);
      return z;
    }

    private static void Shackle()
    {
      var body = GroundZ(SpotX, SpotY) + BodyZ;
      for (var i = 0; i < 4; i++)
      {
        var px = SpotX + (i % 2 == 0 ? -PillarOffset : PillarOffset);
        var py = SpotY + (i < 2 ? -PillarOffset : PillarOffset);
        Shackles.Add(AddLightningEx("LEAS", true, px, py, GroundZ(px, py) + PillarTopZ, SpotX, SpotY, body));
      }
    }

    private static void TickBotGuide()
    {
      if (_freed)
      {
        _botGuide?.Stop();
        _botGuide = null;
        return;
      }

      if (!FactionManager.TryGetFactionByName("Legion", out var legion) || legion.Player == null || !AiApi.IsBot(legion.Player))
      {
        return;
      }

      // Only nudge a Legion bot to channel when it already has a living hero in Outland (landmass 2).
      var hasOutlandHero = false;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, legion.Player, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_HERO) && UnitAlive(u) && AiApi.Landmass(GetUnitX(u), GetUnitY(u)) == 2)
        {
          hasOutlandHero = true;
          break;
        }
      }

      DestroyGroup(g);
      if (hasOutlandHero)
      {
        AiApi.SetPointGoal(legion.Player, "unchain_magtheridon", AiApi.GoalHoldPoint,
          SpotX, SpotY, AiApi.PriorityHigh, 90f, 250f, true, false);
      }
    }

    internal static void FreeMagtheridon(Faction legion)
    {
      if (_freed)
      {
        return;
      }

      _freed = true;
      _botGuide?.Stop();
      _botGuide = null;

      var p = legion?.Player;
      if (p != null)
      {
        AiApi.ClearGoal(p, "unchain_magtheridon");
      }

      if (_chained != null && GetUnitTypeId(_chained) != 0)
      {
        RemoveUnit(_chained);
        _chained = null;
      }

      foreach (var bolt in Shackles)
      {
        DestroyLightning(bolt);
      }

      Shackles.Clear();

      if (legion == null || p == null)
      {
        return;
      }

      legion.ModObjectLimit(UNIT_NMAG_LORD_OF_OUTLAND_FEL, 1);
      AllLegends.FelHorde.Magtheridon.ForceCreate(p, new Point(SpotX, SpotY), 315f);
      DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Demon\DarkPortal\DarkPortalTarget.mdl", SpotX, SpotY));

      RosterSwap.Announce(
        "|cffff4422The Burning Legion has shattered Magtheridon's chains beneath Hellfire Citadel!|r The Pit Lord rides to war for his true masters once more.");
      AiApi.LogPin("Legion unchained Magtheridon at Hellfire Citadel");
    }

    private sealed class QuestUnchainMagtheridon : QuestData
    {
      internal QuestUnchainMagtheridon() : base("Unchain the Pit Lord",
        "The Fel Horde holds Magtheridon bound in fel chains beneath Hellfire Citadel in Outland, draining his blood to fuel their armies. Bring any Legion hero to his prison and channel for 60 seconds to shatter his bonds and reclaim the Lord of Outland.",
        @"ReplaceableTextures\CommandButtons\BTNPitLord.blp")
      {
        AddObjective(new ObjectiveHeroChannelAt(SpotX, SpotY, 300f, "Hellfire Citadel", 60, 45f,
          "Unchaining Magtheridon"));
        Global = true;
      }

      public override string RewardFlavour =>
        "The fel shackles burst apart in a storm of green flame. Magtheridon rises to serve the Burning Legion!";

      protected override string RewardDescription =>
        "Free Magtheridon beneath Hellfire Citadel and unlock him at the Altar of Destruction";

      protected override void OnComplete(Faction completingFaction) => ChainedMagtheridonEvent.FreeMagtheridon(completingFaction);
    }
  }
}
