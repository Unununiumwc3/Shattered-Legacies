using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari
{
  // 0.84.0 (N59): the Trolls' soft fallback to Zandalar (like Dalaran -> Theramore).
  // Lose the mainland -> keep the faction and regroup at Zuldazar. Halls & Atal'Dazar stay VULNERABLE so Zandalar
  // can be conquered as their last seat (enabling N68's "Hakkar lost / Vol'jin returns").
  internal static class ZandalariFallback
  {
    // 0.85.1: Zandalar moved 2048 east, 512 south (terrain/layout_0851.py)
    internal const float StartX = -1728f;
    internal const float StartY = -15616f;
    private static readonly Rectangle Base = new(-4352f, -18432f, -352f, -15168f);

    private static readonly int[] ArmyTypes =
    {
      ZandalariObjects.Watcher, ZandalariObjects.Scout, ZandalariObjects.HexDoctor, ZandalariObjects.Haruspex
    };

    private static readonly int[] ArmyCounts = { 8, 6, 3, 3 };
    private static List<unit> _base = new();
    private static bool _prepared;
    private static bool _zandalarUnlocked;

    internal static void PrepareZandalar()
    {
      if (_prepared)
      {
        return;
      }

      _prepared = true;
      _base = StartArea.Prepare(Base, RescuePreparationMode.HideNonStructures);
    }

    // alive, dead (revivable) or in training
    private static bool OwnsUnitOfType(player p, int type)
    {
      if (GetPlayerUnitTypeCount(p, type) > 0)
      {
        return true;
      }

      var found = false;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        found = found || GetUnitTypeId(u) == type;
      }

      DestroyGroup(g);
      return found;
    }

    internal static void UnlockZandalarBase(player p)
    {
      if (_zandalarUnlocked || p == null)
      {
        return;
      }

      _zandalarUnlocked = true;
      var fac = p.GetPlayerData().Faction;
      if (fac != null)
      {
        StartArea.Take(p, _base, fac, ZandalariObjects.MainEquivalents);
      }

      StartCps.Force(p, UNIT_N050_ZULDAZAR);
      StartCps.Give(p, UNIT_N0A8_NAZMIR);
      // 0.85.3 (maintainer: "the trolls had Zul twice"): Zul and Rastakhan can also be trained at the troll altar --
      // the envoy brings only the heroes the player does not have yet (Spawn bypasses the hero limit)
      foreach (var hero in new[] { ZandalariObjects.Rastakhan, ZandalariObjects.Zul })
      {
        if (!OwnsUnitOfType(p, hero))
        {
          Spawn.Units(p, StartX, StartY, new[] { hero });
        }
      }

      AiApi.LogPin("Trolls unlocked Zandalar base and Rastakhan");
    }

    internal static void RunSoftFallback(player p, TurningPointDef def)
    {
      SetPlayerTechResearched(p, Objects084.QuestZandalariEnvoy, 1);
      UnlockZandalarBase(p);
      var g = ZandalariObjects.Gatherer;
      Spawn.Units(p, StartX, StartY, new[] { g, g, g, g });
      var army = new List<int>();
      for (var k = 0; k < ArmyTypes.Length; k++)
      {
        for (var i = 0; i < ArmyCounts[k]; i++)
        {
          army.Add(ArmyTypes[k]);
        }
      }

      Spawn.Units(p, StartX + 200f, StartY - 200f, army.ToArray());
      var fac = p.GetPlayerData().Faction;
      if (fac != null && fac.Name == ZandalariFaction.FactionName)
      {
        fac.Name = ZandalariFaction.ZandalariName;
        SwapFaction.NameSlot(p, fac);
      }

      // Conquerable last seat (Zuldazar / Atal'Dazar) -- keeps current team until captured (N59 / N68)
      Conquest.Register(p, UNIT_N050_ZULDAZAR, null, true);
      p.RepositionCamera(new Point(StartX, StartY));
      AiApi.LogPin("Trolls soft fallback -> Zandalar (conquerable last seat)");
    }
  }
}
