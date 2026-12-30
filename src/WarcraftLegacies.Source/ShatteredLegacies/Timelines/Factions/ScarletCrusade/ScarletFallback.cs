using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.ScarletCrusade;
using WarcraftLegacies.Source.Factions.ScarletCrusade.Quests;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.ScarletCrusade
{
  // 0.84.0 (N62): guaranteed Scarlet Crusade fallback at Scarlet Harbour (Crimson Cathedral) if Tyr's Hand, Capital
  // Palace and Stratholme Castle are all lost before WL's R0XZ is researched. Also hooks EVERY Scarlet Crusade
  // registration (both WL's Tyr's Hand path and the Harbour path) as a conquered vassal with Balnazzar (evil master).
  internal static class ScarletFallback
  {
    internal const float CathedralX = -10732f;
    internal const float CathedralY = 22334f;
    internal const float HarbourX = -10116f;
    internal const float HarbourY = 21912f;

    internal const string ConquestText =
      "|cffffcc00The Scarlet Crusade's stronghold has fallen.|r Its zealots swear obedience to their conqueror.";
    internal const string BalnazzarText =
      "|cffff5555Grand Crusader Dathrohan's mask slips.|r Balnazzar commands the Crusade.";
    internal const string CastOutText =
      "|cffffcc00The dreadlord is cast out.|r The Crusade's true zealots take back their banner.";

    private static readonly HashSet<player> HarbourFallbacks = new();
    private static readonly HashSet<player> HookedPlayers = new();
    private static bool _prepared;

    private static readonly int[] StarterBuildings =
    {
      UNIT_H0AG_HALL_OF_SWORDS_SCARLET_BARRACKS,
      UNIT_H0BQ_ALTAR_OF_CRUSADERS_SCARLET_ALTAR,
      UNIT_H0A3_BLACKSMITH_SCARLET_RESEARCH,
      UNIT_H0BP_FARMSTEAD_SCARLET_FARM,
      UNIT_H0BP_FARMSTEAD_SCARLET_FARM
    };

    private static readonly int[] StarterUnits =
    {
      UNIT_H022_FARMER_DALARAN_WORKER, UNIT_H022_FARMER_DALARAN_WORKER, UNIT_H022_FARMER_DALARAN_WORKER,
      UNIT_H08I_CRUSADER_SCARLET, UNIT_H08I_CRUSADER_SCARLET, UNIT_H08I_CRUSADER_SCARLET, UNIT_H08I_CRUSADER_SCARLET,
      UNIT_H09P_LONGBOWMAN_SCARLET, UNIT_H09P_LONGBOWMAN_SCARLET, UNIT_H09P_LONGBOWMAN_SCARLET
    };

    internal static void Prepare()
    {
      if (_prepared)
      {
        return;
      }

      _prepared = true;
      FactionManager.FactionRegistered += OnFactionRegistered;
    }

    internal static bool CanUseHarbourFallback(player p)
    {
      if (p == null)
      {
        return false;
      }

      var fac = p.GetPlayerData().Faction;
      if (fac is ScarletCrusadeFaction)
      {
        return false;
      }

      return GetPlayerTechCount(p, UPGRADE_R0XZ_THE_SCARLET_CRUSADE_LORDAERON_SCARLET, true) == 0;
    }

    internal static void Run(player p, TurningPointDef def)
    {
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      HarbourFallbacks.Add(p);
      // 0.88.1: claim Scarlet Harbour CP before SwapFaction.Run fires OnFactionRegistered so Conquest snapshots p as holder (free first fallback)
      ClearHostilesNear(HarbourX, HarbourY, 1200f);
      StartCps.Force(p, DungeonObjects.ScarletHarbour);

      var scarlet = new ScarletCrusadeFaction();
      SwapFaction.Run(p, scarlet);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);
      StartCps.Force(p, DungeonObjects.ScarletHarbour);

      var cathedral = AllLegends.Scarlet.CrimsonCathedral.Unit;
      if (cathedral != null && GetUnitTypeId(cathedral) != 0)
      {
        cathedral.Rescue(p);
      }

      var cathedralQuest = scarlet.GetQuestByType<QuestCrimsonCathedral>();
      if (cathedralQuest != null)
      {
        cathedralQuest.Progress = QuestProgress.Complete;
      }

      Spawn.Buildings(p, HarbourX, HarbourY, StarterBuildings);
      Spawn.Units(p, HarbourX + 128f, HarbourY - 128f, StarterUnits);
      AllLegends.Scarlet.Saiden.ForceCreate(p, new Point(CathedralX + 256f, CathedralY - 256f), 270f);
      p.RepositionCamera(new Point(CathedralX, CathedralY));
      AiApi.LogPin("Lordaeron fallback -> Scarlet Crusade at Scarlet Harbour (Crimson Cathedral)");
    }

    private static void OnFactionRegistered(Faction faction)
    {
      if (faction is not ScarletCrusadeFaction || faction.Player == null)
      {
        return;
      }

      var p = faction.Player;
      if (HookedPlayers.Contains(p))
      {
        return;
      }

      HookedPlayers.Add(p);
      SwapFaction.NameSlot(p, faction); // 0.88.1: ensure hover text updates to "Scarlet Crusade" on every Scarlet path
      faction.ModObjectLimit(Objects084.Balnazzar, 1);
      var seat = HarbourFallbacks.Contains(p) ? DungeonObjects.ScarletHarbour : UNIT_N02W_TYR_S_HAND;
      if (!HarbourFallbacks.Contains(p))
      {
        StartCps.Force(p, UNIT_N02W_TYR_S_HAND); // ensure first Tyr's Hand fallback owns seat before Conquest snapshots (free first fallback)
      }
      Conquest.Register(p, seat, null, true, ConquestText);
      RosterSwap.RegisterHeroSwap(p, AllLegends.Scarlet.Saiden, UNIT_H08G_GRAND_CRUSADER_SCARLET, Objects084.Balnazzar);
      Conquest.OnAlignmentChanged(p, ev =>
      {
        var fac = ev.Vassal.GetPlayerData().Faction;
        if (fac != null)
        {
          fac.Name = ev.Evil ? "Corrupted Crusade" : "Scarlet Crusade";
          SwapFaction.NameSlot(ev.Vassal, fac);
        }

        RosterSwap.ApplyAlignment(ev.Vassal, ev.Evil);
        RosterSwap.Announce(ev.Evil ? BalnazzarText : CastOutText);
      });
    }

    private static void ClearHostilesNear(float x, float y, float radius)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_AGGRESSIVE) && u.IsRemovable())
        {
          u.SafelyRemove();
        }
      }

      DestroyGroup(g);
    }
  }
}
