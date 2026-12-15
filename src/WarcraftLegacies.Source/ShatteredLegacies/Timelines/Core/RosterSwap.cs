using System.Collections.Generic;
using MacroTools.Legends;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.84.0 (N66, DESIGN "Timelines" 16): shared conquest framing tools -- name swap, skin swap, real hero swap,
  // unit tinting, and announcements. Never calls BlzSetUnitSkin on 8x8 structures or inside synchronous damage events.
  internal static class RosterSwap
  {
    private static readonly List<player> NamePlayers = new();
    private static readonly List<int> NameHeroTypes = new();
    private static readonly List<string> NameGood = new();
    private static readonly List<string> NameEvil = new();

    private static readonly List<player> SkinPlayers = new();
    private static readonly List<int> SkinHeroTypes = new();
    private static readonly List<int> SkinGood = new();
    private static readonly List<int> SkinEvil = new();

    private static readonly List<player> LegendPlayers = new();
    private static readonly List<LegendaryHero> Legends = new();
    private static readonly List<int> LegendGoodTypes = new();
    private static readonly List<int> LegendEvilTypes = new();

    private static readonly Dictionary<player, bool> PlayerEvil = new();
    private static bool _reviveHooked;

    private static void EnsureReviveHook()
    {
      if (_reviveHooked)
      {
        return;
      }

      _reviveHooked = true;
      var t = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(t, Player(i), EVENT_PLAYER_HERO_REVIVE_FINISH, null);
        TriggerRegisterPlayerUnitEvent(t, Player(i), EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      }

      TriggerAddAction(t, () => AiApi.Safe("roster swap hero", OnHeroReady));
    }

    private static void OnHeroReady()
    {
      var u = GetTrainedUnit();
      if (u == null)
      {
        u = GetTriggerUnit();
      }
      if (u == null || !IsUnitType(u, UNIT_TYPE_HERO))
      {
        return;
      }

      var p = GetOwningPlayer(u);
      var evil = PlayerEvil.TryGetValue(p, out var e) && e;
      var tid = GetUnitTypeId(u);
      for (var i = 0; i < NamePlayers.Count; i++)
      {
        if (NamePlayers[i] == p && NameHeroTypes[i] == tid)
        {
          BlzSetHeroProperName(u, evil ? NameEvil[i] : NameGood[i]);
        }
      }

      for (var i = 0; i < SkinPlayers.Count; i++)
      {
        if (SkinPlayers[i] == p && SkinHeroTypes[i] == tid)
        {
          var skin = evil ? SkinEvil[i] : SkinGood[i];
          var target = u;
          TimelineSystem.Later(() => ApplySkinNow(target, skin));
        }
      }

      for (var i = 0; i < LegendPlayers.Count; i++)
      {
        if (LegendPlayers[i] == p && (tid == LegendGoodTypes[i] || tid == LegendEvilTypes[i]))
        {
          var hero = Legends[i];
          var goodType = LegendGoodTypes[i];
          var evilType = LegendEvilTypes[i];
          TimelineSystem.Later(() => SyncLegend(hero, goodType, evilType, evil));
        }
      }
    }

    internal static void Announce(string text)
    {
      if (string.IsNullOrEmpty(text))
      {
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18, text);
      }
    }

    internal static void RegisterNameSwap(player p, int heroType, string goodName, string evilName)
    {
      EnsureReviveHook();
      NamePlayers.Add(p);
      NameHeroTypes.Add(heroType);
      NameGood.Add(goodName);
      NameEvil.Add(evilName);
    }

    internal static void RegisterSkinSwap(player p, int heroType, int goodSkin, int evilSkin)
    {
      EnsureReviveHook();
      SkinPlayers.Add(p);
      SkinHeroTypes.Add(heroType);
      SkinGood.Add(goodSkin);
      SkinEvil.Add(evilSkin);
    }

    internal static void RegisterHeroSwap(player p, LegendaryHero hero, int goodType, int evilType)
    {
      EnsureReviveHook();
      LegendPlayers.Add(p);
      Legends.Add(hero);
      LegendGoodTypes.Add(goodType);
      LegendEvilTypes.Add(evilType);
    }

    internal static void ApplyAlignment(player p, bool evil)
    {
      PlayerEvil[p] = evil;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var tid = GetUnitTypeId(u);
        for (var i = 0; i < NamePlayers.Count; i++)
        {
          if (NamePlayers[i] == p && NameHeroTypes[i] == tid)
          {
            BlzSetHeroProperName(u, evil ? NameEvil[i] : NameGood[i]);
          }
        }

        for (var i = 0; i < SkinPlayers.Count; i++)
        {
          if (SkinPlayers[i] == p && SkinHeroTypes[i] == tid)
          {
            var skin = evil ? SkinEvil[i] : SkinGood[i];
            var target = u;
            TimelineSystem.Later(() => ApplySkinNow(target, skin));
          }
        }
      }

      DestroyGroup(g);

      for (var i = 0; i < LegendPlayers.Count; i++)
      {
        if (LegendPlayers[i] == p)
        {
          SyncLegend(Legends[i], LegendGoodTypes[i], LegendEvilTypes[i], evil);
        }
      }
    }

    internal static void ApplySkinNow(unit u, int skinId)
    {
      if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      if (IsUnitType(u, UNIT_TYPE_STRUCTURE))
      {
        return; // never skin-swap active structures (LESSONS.md)
      }

      BlzSetUnitSkin(u, skinId);
    }

    // Shared Legend swap (same pattern as TheramoreJaina.SyncLegend): preserves HP/MP/XP/items & local selection.
    internal static void SyncLegend(LegendaryHero hero, int goodType, int evilType, bool evil)
    {
      var u = hero?.Unit;
      if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      var want = evil ? evilType : goodType;
      if (GetUnitTypeId(u) == want)
      {
        return;
      }

      var p = GetOwningPlayer(u);
      var selected = IsUnitSelected(u, p);
      hero.UnitType = want;
      var replaced = hero.Unit;
      if (replaced != null && selected && GetLocalPlayer() == p)
      {
        SelectUnit(replaced, true);
      }
    }

    internal static void TintUnits(player p, int r, int g, int b, int a = 255)
    {
      var grp = CreateGroup();
      GroupEnumUnitsOfPlayer(grp, p, null);
      unit u;
      while ((u = FirstOfGroup(grp)) != null)
      {
        GroupRemoveUnit(grp, u);
        if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        SetUnitVertexColor(u, r, g, b, a);
      }

      DestroyGroup(grp);
    }
  }
}
