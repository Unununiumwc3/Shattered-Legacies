using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Shared.ShatteredLegacies;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari;
using WarcraftLegacies.Source.Setup;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.84.0 (N68/N69): Resolution logic for the D20 Troll (Vol'jin Warchief vs Old Gods + Hakkar summoning ritual)
  // and D21 Forsaken (Varimathras coup + Sylvanas exile vs Varimathras defection to Legion) temptation chains.
  // Split from TemptationManager to stay well below CSharp.lua's local/static limits.
  internal static class TemptationChains
  {
    private const float ZulGurubX = 13568f;
    private const float ZulGurubY = -19648f;

    internal static bool HakkarSummoned;
    private static bool _hakkarBotWatch;
    private static AiRepeat _hakkarBotRepeat;

    internal static void ApplyTrollRefuse(player p)
    {
      // Vol'jin Warchief: empower Vol'jin (+8 all stats + Command Aura) and rally the Horde Accord.
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == UNIT_ORKN_CHIEFTAIN_OF_THE_DARKSPEAR_TRIBE_ORCISH_HORDE && UnitAlive(u))
        {
          SetHeroStr(u, GetHeroStr(u, false) + 8, true);
          SetHeroAgi(u, GetHeroAgi(u, false) + 8, true);
          SetHeroInt(u, GetHeroInt(u, false) + 8, true);
          UnitAddAbility(u, FourCC("AOac")); // Command Aura
          DestroyEffect(AddSpecialEffectTarget(@"Abilities\Spells\Orc\Bloodlust\BloodlustTarget.mdl", u, "origin"));
        }
      }

      DestroyGroup(g);
      RosterSwap.Announce(
        "|cff00cc66Vol'jin refuses the whispers of N'Zoth!|r Named Warchief of the free Horde, he rallies the tribes to stand unbroken.");
      AiApi.LogPin("D20 Trolls refused -> Vol'jin Warchief (P" + I2S(GetPlayerId(p)) + ")");
    }

    internal static void ApplyTrollAccept(player p)
    {
      TemptationManager.TrollsJoinedOldGods = true;
      p.GetPlayerData().SetTeam(TeamSetup.OldGods);
      SplitFaction.UnallyOutsideTeam(p);

      // Exile Vol'jin while Zul leads under the Old Gods
      Exile.Store(p, "voljin", UNIT_ORKN_CHIEFTAIN_OF_THE_DARKSPEAR_TRIBE_ORCISH_HORDE);

      var fac = p.GetPlayerData().Faction;
      if (fac != null)
      {
        // 0.88.0: Zul takes command while Vol'jin is exiled; unlock Zul at the Altar if Visions of the Dark Prophet isn't done yet
        fac.SetObjectLimit(ZandalariObjects.Zul, 1);
        SetPlayerTechResearched(p, Objects0880.QuestVisionsOfZul, 1);
        fac.AddQuest(new QuestSummonHakkar());
      }

      // If a good team later conquers Zuldazar, permanently remove Hakkar and restore Vol'jin from exile!
      if (!Conquest.Vassals.Contains(p))
      {
        Conquest.Register(p, UNIT_N050_ZULDAZAR, null, keepTeam: true,
          conquestText: "|cffffcc00Zuldazar has been liberated!|r The trolls bend the knee to their conquerors.");
      }

      Conquest.OnAlignmentChanged(p, OnTrollAlignmentChanged, fireIfEvilNow: false);

      StartHakkarBotGuide(p);
      RosterSwap.Announce(
        "|cffaa44ffZul answers N'Zoth's call!|r The Trolls join the Old Gods, Vol'jin slips into exile, and the Blood Ritual of Hakkar opens at Zul'Gurub.");
      AiApi.LogPin("D20 Trolls accepted -> Old Gods, Vol'jin exiled, Hakkar quest added (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void OnTrollAlignmentChanged(Conquest.AlignmentEvent ev)
    {
      if (ev.Evil)
      {
        return;
      }

      var p = ev.Vassal;

      // Good conqueror purges Hakkar permanently and brings Vol'jin back from exile!
      var fac = p.GetPlayerData().Faction;
      fac?.SetObjectLimit(Objects084.Hakkar, 0);
      RemoveAllOfType(p, Objects084.Hakkar);

      if (Exile.IsExiled(p, "voljin"))
      {
        var cp = AiApi.SafeCp(UNIT_N050_ZULDAZAR);
        var rx = cp?.Unit != null ? GetUnitX(cp.Unit) : -6000f;
        var ry = cp?.Unit != null ? GetUnitY(cp.Unit) : -14000f;
        Exile.Restore(p, "voljin", rx, ry);
        RosterSwap.Announce(
          "|cff00cc66Vol'jin returns from exile to reclaim the trolls!|r Hakkar's dark influence is purged forever.");
      }
    }

    internal static void SummonHakkar(Faction trollFaction)
    {
      if (HakkarSummoned)
      {
        return;
      }

      HakkarSummoned = true;
      _hakkarBotRepeat?.Stop();
      _hakkarBotRepeat = null;

      var p = trollFaction?.Player;
      if (p == null)
      {
        return;
      }

      AiApi.ClearGoal(p, "summon_hakkar");
      trollFaction.ModObjectLimit(Objects084.Hakkar, 1);
      var hakkar = CreateUnit(p, Objects084.Hakkar, ZulGurubX, ZulGurubY, 270f);
      if (hakkar != null)
      {
        SetHeroLevel(hakkar, 10, false);
        DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Demon\DarkPortal\DarkPortalTarget.mdl", ZulGurubX, ZulGurubY));
      }

      RosterSwap.Announce(
        "|cffcc2244HAKKAR THE SOULFLAYER HAS RISEN AT ZUL'GURUB!|r The Blood God spreads his wings over the Eastern Kingdoms.");
      AiApi.LogPin("Hakkar summoned at Zul'Gurub (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void StartHakkarBotGuide(player p)
    {
      if (_hakkarBotWatch)
      {
        return;
      }

      _hakkarBotWatch = true;
      _hakkarBotRepeat = AiApi.Every("hakkar bot guide", 6f, () =>
      {
        if (HakkarSummoned || !AiApi.IsBot(p))
        {
          _hakkarBotRepeat?.Stop();
          _hakkarBotRepeat = null;
          return;
        }

        // Only guide Troll bot to Zul'Gurub if it has a hero on Eastern Kingdoms (landmass 0).
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        unit u;
        var hasEkHero = false;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (IsUnitType(u, UNIT_TYPE_HERO) && UnitAlive(u) && AiApi.Landmass(GetUnitX(u), GetUnitY(u)) == 0)
          {
            hasEkHero = true;
            break;
          }
        }

        DestroyGroup(g);
        if (hasEkHero)
        {
          AiApi.SetPointGoal(p, "summon_hakkar", AiApi.GoalHoldPoint,
            ZulGurubX, ZulGurubY, AiApi.PriorityHigh, 90f, 250f, true, false);
        }
      });
    }

    internal static void ApplyForsakenAccept(player p)
    {
      TemptationManager.ForsakenJoinedLegion = true;
      p.GetPlayerData().SetTeam(TeamSetup.Legion);
      SplitFaction.UnallyOutsideTeam(p);

      // Exile Sylvanas's CURRENT phase hero (preserving exact phase, XP, and items!)
      var phase = ForsakenSylvanas.Phase;
      var heroType = phase >= 1 && phase < ForsakenConfig.PhaseHeroes.Length
        ? ForsakenConfig.PhaseHeroes[phase]
        : ForsakenConfig.SylvanasDarkRanger;
      Exile.Store(p, "sylvanas", heroType, ForsakenSylvanas.Legend);

      // Ensure Varimathras is on the field leading the coup
      EnsureVarimathras(p);

      // Hook Conquest on Forsaken's active seat (Undercity if taken, else Howling Fjord) so a good conqueror restores Sylvanas!
      if (!Conquest.Vassals.Contains(p))
      {
        var hasUndercity = GetPlayerTechCount(p, ForsakenObjects.QuestThroneOfLordaeron, true) > 0;
        var seatCp = hasUndercity ? DungeonObjects.Undercity : UNIT_N02J_HOWLING_FJORDS;
        Conquest.Register(p, seatCp, null, keepTeam: true,
          conquestText: "|cffffcc00Varimathras' stronghold has fallen!|r The Forsaken answer to their new masters.");
      }

      Conquest.OnAlignmentChanged(p, OnForsakenAlignmentChanged, fireIfEvilNow: false);

      RosterSwap.Announce(
        "|cffff4466Varimathras seizes control of the Forsaken!|r Sylvanas flees into exile as the Forsaken march under the Burning Legion.");
      AiApi.LogPin("D21 Forsaken accepted -> Legion, Sylvanas phase " + I2S(phase) + " exiled (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void OnForsakenAlignmentChanged(Conquest.AlignmentEvent ev)
    {
      if (ev.Evil)
      {
        return;
      }

      var p = ev.Vassal;

      var fac = p.GetPlayerData().Faction;
      fac?.SetObjectLimit(SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN, 0);
      RemoveAllOfType(p, SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN);

      if (Exile.IsExiled(p, "sylvanas"))
      {
        var rx = ForsakenConfig.StartX;
        var ry = ForsakenConfig.StartY;
        var uc = AiApi.SafeCp(DungeonObjects.Undercity);
        if (uc?.Unit != null && GetOwningPlayer(uc.Unit) == p)
        {
          rx = GetUnitX(uc.Unit);
          ry = GetUnitY(uc.Unit);
        }

        Exile.Restore(p, "sylvanas", rx, ry);
        RosterSwap.Announce(
          "|cffcc88ffSylvanas returns from exile to reclaim the Forsaken!|r Varimathras is cast out.");
      }
    }

    internal static void ApplyForsakenRefuse(player p)
    {
      // Remove Varimathras from Forsaken and send him to the Burning Legion!
      var fac = p.GetPlayerData().Faction;
      fac?.SetObjectLimit(SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN, 0);
      RemoveAllOfType(p, SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN);

      if (FactionManager.TryGetFactionByName("Legion", out var legion) && legion.Player != null)
      {
        legion.ModObjectLimit(SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN, 1);
        var v = CreateUnit(legion.Player, SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN,
          TemptationManager.ArgusKilX - 180f, TemptationManager.ArgusKilY, 270f);
        if (v != null)
        {
          SetHeroLevel(v, 6, false);
        }
      }

      RosterSwap.Announce(
        "|cffcc88ffSylvanas purges Varimathras from the Forsaken!|r The Dreadlord flees back to the Burning Legion.");
      AiApi.LogPin("D21 Forsaken refused -> Varimathras defected to Legion");
    }

    private static void EnsureVarimathras(player p)
    {
      var found = false;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN)
        {
          found = true;
          if (!UnitAlive(u))
          {
            ReviveHero(u, ForsakenConfig.StartX, ForsakenConfig.StartY, true);
          }

          break;
        }
      }

      DestroyGroup(g);
      if (!found)
      {
        var v = CreateUnit(p, SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN, ForsakenConfig.StartX, ForsakenConfig.StartY - 180f, 270f);
        if (v != null)
        {
          SetHeroLevel(v, 6, false);
        }
      }
    }

    private static void RemoveAllOfType(player p, int typeId)
    {
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == typeId)
        {
          RemoveUnit(u);
        }
      }

      DestroyGroup(g);
    }

    private sealed class QuestSummonHakkar : QuestData
    {
      internal QuestSummonHakkar() : base("Blood of the Soulflayer",
        "Zul's pact with the Old Gods opens the ancient blood ritual of Zul'Gurub. Have any Troll hero channel at Zul'Gurub for 180 seconds to summon Hakkar the Soulflayer.",
        @"ReplaceableTextures\CommandButtons\BTNWindSerpent.blp")
      {
        AddObjective(new ObjectiveHeroChannelAt(ZulGurubX, ZulGurubY, 320f, "Zul'Gurub", 180, 270f,
          "Summoning Hakkar"));
        Global = true;
      }

      public override string RewardFlavour =>
        "Blood rains over Stranglethorn as Hakkar the Soulflayer bursts forth from the altar of Zul'Gurub!";

      protected override string RewardDescription =>
        "Summon Hakkar the Soulflayer (once per game, lost permanently if a good power conquers Zuldazar)";

      protected override void OnComplete(Faction completingFaction) => TemptationChains.SummonHakkar(completingFaction);
    }
  }
}
