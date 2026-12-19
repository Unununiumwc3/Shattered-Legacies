using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg
{
  // 0.86.0 (maintainer): Druids -> the FURBOLGS. Trigger: Nordrassil and Cenarion Hold lost (the catalog's Hq).
  // Lore: the furbolg tribes follow whoever proves worthy of holding their Sacred Ancestral Totem (the Claw of Ursoc).
  // - map setup (+1 s): the Totem Lodge of Ursoc stands by Nordrassil -- Neutral Extra, visible, indestructible; whoever
  //   razes or takes Nordrassil / Cenarion Hold last is recorded.
  // - run: the Druids' units are left behind; the lodge is theirs (HQ, altar, indestructible), Nafien and a few
  //   furbolgs. Every turn at the lodge: a Furbolg plus one more per WORLD TREE their side holds (Nordrassil,
  //   Vordrassil, Shaladrassil, Seradane -- held by them or an ally); every furbolg of theirs is stronger by the same
  //   count (+3 damage, +1 armour, +60 life per tree, kept up to date each turn). A VASSAL of whoever holds the Nordrassil
  //   CP (the Totem: at the start the Druids' conqueror), never defeated.
  // 0.87.0 (maintainer): TIMBERMAW HOLD, their den (Dungeons/VoidDungeons): the lodge (moved to -11154,10970 -- the
  // maintainer's -11138,11210 is a cliff edge; this is the nearest open ground) is its entrance, shut until they come;
  // inside the Shrine of Ursoc (HQ, altar) and the Timbermaw Hold CP, theirs on arrival.
  // 0.81.3 (maintainer): the way in is a CAVE by Nordrassil (DungeonObjects.TimbermawCave, at LodgeX / LodgeY); the
  // Totem Lodge of Ursoc stands inside (LodgeInsideX / Y) -- the tribes' tech building: it trains up to 3 wisps that
  // gather lumber from the den's trees, and researches Thick Hide, Ursine Fury and Ancestral Vigor with it. The turn's
  // furbolgs gather inside, below the shrine (no more spawn-killing by Nordrassil). Every Furbolg has Maul (15% chance
  // to stun); the crafts and the Claw of Ursoc's bonus are given to the furbolgs by code (Crafts, FurbolgClaw.Bonus).
  internal static class FurbolgFallback
  {
    internal const float LodgeX = -11136f; // 0.88.1: halved cave tucked north into Mount Hyjal's northern hill slope
    internal const float LodgeY = 11220f;
    internal const float LodgeApproachX = -11136f; // verified wide-open walkable ground south of the cave mouth
    internal const float LodgeApproachY = 10944f;
    internal const float LodgeInsideX = -22804f; // void_layout_0813.py: the clearing north of the shrine
    internal const float LodgeInsideY = 14366f;
    internal const float SpawnX = -22788f; // the muster below the shrine
    internal const float SpawnY = 13412f;
    internal const float ShrineX = -22916f; // inside Timbermaw Hold (0.81.1: - 7424, - 8448)
    internal const float ShrineY = 13860f;
    internal static readonly ExclusivePath Path = new("Furbolg Tribes", Prepare, Run, LodgeX, LodgeY);
    private static readonly Dictionary<unit, int> _applied = new();

    private static readonly int[] Kinds =
    {
      FurbolgObjects.Shaman, FurbolgObjects.Tracker, FurbolgObjects.UrsaWarrior, FurbolgObjects.Champion
    };

    private static readonly int[] Band =
    {
      FurbolgObjects.Furbolg, FurbolgObjects.Furbolg, FurbolgObjects.Furbolg, FurbolgObjects.Furbolg,
      FurbolgObjects.Furbolg, FurbolgObjects.Furbolg, FurbolgObjects.Shaman, FurbolgObjects.Shaman,
      FurbolgObjects.Tracker, FurbolgObjects.Tracker, FurbolgObjects.UrsaWarrior
    };

    internal const string ArrivalText =
      "|cffffcc00Nordrassil is lost to the druids.|r From the deep woods the furbolg tribes gather in Timbermaw Hold, "
      + "and their sacred |cffffcc00Claw of Ursoc|r has fallen near Nordrassil for any champion to claim. The tribes "
      + "serve whoever conquered Nordrassil -- and whoever bears the Claw shapes their blessing.";

    // 0.83.0 (N37): flipped true when QuestGrizzlemaw completes
    internal static bool UrsocsDenUnlocked;

    private static void Prepare()
    {
      LastConqueror.Watch(UNIT_N002_NORDRASSIL_DRUIDS_OTHER, "Druids");
      LastConqueror.Watch(UNIT_N06D_CENARION_HOLD_SENTINELS_OTHER, "Druids");
      // 0.87.0: the lodge (Timbermaw Hold's entrance) and the shrine are placed by VoidDungeons
    }

    private static void Run(player p, TurningPointDef def)
    {
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      var furbolgs = new FurbolgFaction();
      SwapFaction.Run(p, furbolgs);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);
      VoidDungeons.Timbermaw?.Open(p); // the den opens, the Shrine of Ursoc and the Totem Lodge are theirs
      StartCps.Force(p, DungeonObjects.TimbermawHold);

      Spawn.Units(p, SpawnX, SpawnY, new[] { FurbolgObjects.Nafien });
      Spawn.Units(p, SpawnX + 256f, SpawnY, Band);
      var oldTeam = p.GetPlayerData().Team;
      var overlord = LastConqueror.ResolveMaster(p, "Druids", oldTeam);
      // 0.88.0 (maintainer): no Nordrassil seat any more -- the CLAW OF URSOC decides (FurbolgClaw): their own masters
      // while Xavius lives or the Claw is theirs; never defeated
      FurbolgClaw.Start(p, overlord);
      // 0.84.0 (N66): Timbermaw (good) <-> Deadwood (evil: Chieftain Bloodmaw + fel-darkened tint)
      RosterSwap.RegisterNameSwap(p, FurbolgObjects.Nafien, "Nafien", "Chieftain Bloodmaw");
      Conquest.OnAlignmentChanged(p, (_, vassal, evil) =>
      {
        RosterSwap.ApplyAlignment(vassal, evil);
        RosterSwap.Announce(evil
          ? "|cffff5555A dark rot spreads through the tribe.|r The Deadwood rise, and the Timbermaw flee into the hills."
          : "|cffffcc00The rot fades.|r The Timbermaw elders return to the fires.");
      });
      Empower(p);
      Crafts(p);
      FurbolgQuests.Add(furbolgs);
      GameTimeManager.RegisterOnTurnRepeating(GameTimeManager.Turn + 1, () => AiApi.Safe("furbolg turn", () =>
      {
        Levy(p);
        Empower(p);
      }), 1, () => p.GetPlayerData().Faction == furbolgs, diagnosticName: "FurbolgFallback:89");
      RosterSwap.Announce(ArrivalText);

      p.RepositionCamera(new Point(SpawnX, SpawnY));
      AiApi.LogPin("Druids fallback -> Furbolgs" + (overlord != null ? ", conqueror P" + I2S(GetPlayerId(overlord))
        : ", no conqueror"));
    }

    // the world trees held by the furbolgs or an ally
    internal static int Trees(player p)
    {
      var trees = new[]
      {
        AllLegends.Druids.Nordrassil.Unit, AllLegends.Druids.Vordrassil.Unit, AllLegends.Neutral.Shaladrassil.Unit,
        AllLegends.Neutral.Seradane.Unit
      };
      var count = 0;
      for (var i = 0; i < trees.Length; i++)
      {
        var u = trees[i];
        if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var owner = GetOwningPlayer(u);
        if (owner == p || (GetPlayerId(owner) < 24 && IsPlayerAlly(owner, p)))
        {
          count++;
        }
      }

      // 0.81.3: Vordrassil's sapling in Timbermaw Hold (Seeds of Vordrassil) is theirs
      if (FurbolgQuests.SaplingAlive && p.GetPlayerData().Faction is FurbolgFaction)
      {
        count++;
      }

      return count;
    }

    private const int MaxEffectiveFood = 60;

    // 4 of 5 Furbolg unit types have ufoo=0 in shared creep UnitData; count each 0-food Furbolg as 1 effective food
    // so Furbolgs stay capped at 60 food/units total without altering Neutral Hostile creep stats.
    private static int EffectiveFood(player p)
    {
      var foodUsed = GetPlayerState(p, PLAYER_STATE_RESOURCE_FOOD_USED);
      var units = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          var f = GetUnitFoodUsed(u);
          units += f > 0 ? f : 1;
        }
      }

      DestroyGroup(g);
      return units > foodUsed ? units : foodUsed;
    }

    private static void Levy(player p)
    {
      var used = EffectiveFood(p);
      if (used >= MaxEffectiveFood)
      {
        return;
      }

      var trees = Trees(p);
      CreateUnit(p, FurbolgObjects.Furbolg, SpawnX + 128f, SpawnY - 128f, 270f);
      used++;
      for (var i = 0; i < trees && used < MaxEffectiveFood; i++)
      {
        var t = Kinds[i % Kinds.Length];
        var cost = GetFoodUsed(t);
        if (cost < 1) cost = 1;
        if (used + cost > MaxEffectiveFood)
        {
          break;
        }

        CreateUnit(p, t, SpawnX + 192f + 64f * i, SpawnY - 128f, 270f);
        used += cost;
      }
    }

    // Maul on every Furbolg; the Totem Lodge's crafts on every furbolg once researched; the Claw's bonus (FurbolgClaw)
    private static readonly int[] CraftResearch =
    {
      Objects0813.ThickHide, Objects0813.UrsineFury, Objects0813.AncestralVigor
    };

    private static readonly int[] CraftAbility =
    {
      Objects0813.FurbolgThickHide, Objects0813.FurbolgUrsineFury,
      Objects0813.FurbolgAncestralVigor
    };

    private static void Crafts(player p)
    {
      AiRepeat t = null;
      t = AiApi.Every("furbolg crafts", 2f, () =>
      {
        if (p.GetPlayerData().Faction is not FurbolgFaction)
        {
          t.Stop();
          return;
        }

        var bonus = FurbolgClaw.Bonus(p);
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, p, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          var type = GetUnitTypeId(u);
          if (!IsFurbolg(type) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
          {
            continue;
          }

          if (type == FurbolgObjects.Furbolg)
          {
            Have(u, Objects0813.FurbolgMaul, true);
          }

          for (var i = 0; i < CraftResearch.Length; i++)
          {
            Have(u, CraftAbility[i], GetPlayerTechCount(p, CraftResearch[i], true) > 0);
          }

          Have(u, Objects0830.UrsocsDenArmor, UrsocsDenUnlocked);
          Have(u, Objects0830.UrsocsDenResist, UrsocsDenUnlocked);
          FurbolgClaw.Apply(u, bonus);
          if (Alignment.IsEvil(p))
          {
            SetUnitVertexColor(u, 155, 195, 130, 255); // Deadwood fel-rot tint (N66)
          }
          else
          {
            SetUnitVertexColor(u, 255, 255, 255, 255);
          }
        }

        DestroyGroup(g);
      });
    }

    internal static void Have(unit u, int ability, bool on)
    {
      var has = GetUnitAbilityLevel(u, ability) > 0;
      if (on && !has)
      {
        UnitAddAbility(u, ability);
        UnitMakeAbilityPermanent(u, true, ability);
      }
      else if (!on && has)
      {
        UnitRemoveAbility(u, ability);
      }
    }

    private static bool IsFurbolg(int type) =>
      type == FurbolgObjects.Furbolg || type == FurbolgObjects.Shaman || type == FurbolgObjects.Tracker
      || type == FurbolgObjects.Champion || type == FurbolgObjects.UrsaWarrior || type == FurbolgObjects.Nafien
      || type == Objects0830.SnowFurbolg;

    // +3 damage, +1 armour, +60 life per tree on every furbolg of theirs (the difference to what it has)
    private static void Empower(player p)
    {
      var removed = new List<unit>();
      foreach (var entry in _applied)
        if (GetUnitTypeId(entry.Key) == 0) removed.Add(entry.Key);
      foreach (var removedUnit in removed) _applied.Remove(removedUnit);
      var level = Trees(p);
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!IsFurbolg(GetUnitTypeId(u)) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var had = _applied.TryGetValue(u, out var a) ? a : 0;
        var delta = level - had;
        if (delta == 0)
        {
          continue;
        }

        BlzSetUnitBaseDamage(u, BlzGetUnitBaseDamage(u, 0) + 3 * delta, 0);
        BlzSetUnitArmor(u, BlzGetUnitArmor(u) + delta);
        var life = GetUnitState(u, UNIT_STATE_LIFE);
        BlzSetUnitMaxHP(u, BlzGetUnitMaxHP(u) + 60 * delta);
        SetUnitState(u, UNIT_STATE_LIFE, life + (delta > 0 ? 60 * delta : 0));
        _applied[u] = level;
      }

      DestroyGroup(g);
    }
  }
}
