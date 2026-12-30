using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons
{
  // 0.89.0: Brann's solo visit to dormant Nazjatar.
  // - Never calls Instance.Open() (extra CPs stay sealed and invulnerable while he visits).
  // - On entry: hides Neutral Hostile creeps inside Nazjatar, spawns Brann's encounter & 3 alarm bells.
  // - On exit, death, eviction or leaver: removes Brann's encounter units and restores recorded creeps at full life.
  // - 3rd bell wakes NazjatarAlarmBot (or coastal landings if Features.NazjatarBot is off).
  internal static class BrannDungeons
  {
    internal const float EntryX = -4556f;
    internal const float EntryY = 1400f;
    internal const float ArriveX = 14144f;
    internal const float ArriveY = -30336f;
    internal const float BehemothX = 15672f;
    internal const float BehemothY = -28364f;
    internal const int EntryFavorCost = 3;

    internal static bool BrannInsideNazjatar;
    internal static bool NazjatarClosedForBrann;
    internal static bool AbyssalPearlAtIronforge;
    internal static int BellsRung;
    internal static int TideLeversClosed;

    private static List<unit> _hiddenCreeps = new();
    private static List<unit> _encounterUnits = new();
    private static float[] _bellX = { 14500f, 15000f, 15400f };
    private static float[] _bellY = { -29800f, -29200f, -28700f };
    private static bool[] _bellTriggered = new bool[3];
    private static float[] _leverX = { 14144f, 14600f, 13800f };
    private static float[] _leverY = { -29900f, -29700f, -29700f };
    private static bool[] _leverDone = new bool[3];
    private static float _exitStandSec;
    private static AiRepeat _tickTask;
    private static Npc _divingBell;

    internal static void Setup()
    {
      if (_tickTask != null)
      {
        return;
      }

      EnsureDivingBell();
      _tickTask = AiApi.Every("brann dungeons", 1f, Tick);
    }

    internal static void Stop()
    {
      if (BrannInsideNazjatar)
      {
        ExitNazjatar(false);
      }

      if (_divingBell != null)
      {
        NpcManager.Remove(_divingBell);
        _divingBell = null;
      }

      _tickTask?.Stop();
      _tickTask = null;
    }

    // A11: explicit clickable Diving Bell button at the coast instead of auto-pulling Brann in on proximity
    internal static void EnsureDivingBell()
    {
      if (_divingBell != null || !AdventurerState.IsHuman)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      _divingBell = NpcManager.Spawn("naza.bell", "Diving Bell (3 Favor)", AdventurerConfig.DockMasterUnitId,
        EntryX + 180f, EntryY, "", false, null, OnDivingBellClicked);
    }

    internal static void OnDivingBellClicked()
    {
      if (!AdventurerState.IsHuman || !AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        return;
      }

      if (BrannInsideNazjatar || NazjatarClosedForBrann || NazjatarFallback.IsPermanentFallbackActive || NazjatarAlarmBot.IsAwake)
      {
        Tell.NoteBrann("The Diving Bell cannot descend right now.");
        return;
      }

      if (!HasTidestone(AdventurerState.Hero))
      {
        Tell.NoteBrann("The Diving Bell needs the Tidestone of Golganneth (3 Favor to descend).");
        return;
      }

      TryEnterNazjatar();
    }

    // Called from VoidDungeons.Open(dungeon) BEFORE the fallback opens the gates (B 8.4)
    internal static void Evict(Instance dungeon)
    {
      if (dungeon == null || dungeon != VoidDungeons.Nazjatar)
      {
        return;
      }

      if (BrannInsideNazjatar)
      {
        Tell.NoteBrann("The gates of Nazjatar are opening. Out!");
        ExitNazjatar(true);
      }

      if (NazjatarFallback.IsPermanentFallbackActive)
      {
        NazjatarClosedForBrann = true;
        AbyssalPearlAtIronforge = true;
      }
    }

    internal static bool TryEnterNazjatar()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerState.IsHuman || !AdventurerUtil.IsAlive(hero) || BrannInsideNazjatar || NazjatarClosedForBrann)
      {
        return false;
      }

      if (NazjatarFallback.IsPermanentFallbackActive)
      {
        Tell.NoteBrann("Nazjatar's gates are already open to the world.");
        return false;
      }

      if (!HasTidestone(hero))
      {
        return false;
      }

      if (!Favor.Pay(EntryFavorCost, "Nazjatar Diving Bell"))
      {
        return false;
      }

      Brann.SaddleUp.DismountWithoutCooldown();
      BrannInsideNazjatar = true;
      AdventurerState.InArenaOrDungeon = true;
      _exitStandSec = 0f;
      HideNazjatarCreeps();
      SetUnitPosition(hero, ArriveX, ArriveY);
      if (GetLocalPlayer() == AdventurerState.Owner)
      {
        PanCameraToTimed(ArriveX, ArriveY, 0.3f);
      }

      SpawnEncounter();
      Tell.NoteBrann("Entered dormant Nazjatar via Diving Bell. Bells: " + I2S(BellsRung) + " of 3.");
      return true;
    }

    internal static void ExitNazjatar(bool withProtection)
    {
      if (!BrannInsideNazjatar)
      {
        return;
      }

      BrannInsideNazjatar = false;
      AdventurerState.InArenaOrDungeon = false;
      CleanupEncounterUnits();
      RestoreNazjatarCreeps();

      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero))
      {
        SetUnitPosition(hero, EntryX, EntryY);
        if (withProtection)
        {
          SetUnitInvulnerable(hero, true);
          AdventurerUtil.After(3f, "brann evict invul", () =>
          {
            if (AdventurerUtil.IsAlive(hero))
            {
              SetUnitInvulnerable(hero, false);
            }
          });
        }
      }
    }

    internal static void RingNextBell()
    {
      if (BellsRung >= 3 || NazjatarFallback.IsPermanentFallbackActive)
      {
        return;
      }

      BellsRung++;
      if (BellsRung == 1)
      {
        Tell.PlayKey(AdventurerState.Owner, "naza.bell.1");
        Tell.NoteBrann("Bells of the Deep: 1 of 3.");
      }
      else if (BellsRung == 2)
      {
        Tell.PlayKey(AdventurerState.Owner, "naza.bell.2");
        Tell.NoteBrann("Bells of the Deep: 2 of 3.");
      }
      else
      {
        Tell.NoteBrann("Bells of the Deep: 3 of 3! Queen Azshara awakens!");
        ExitNazjatar(true);
        NazjatarAlarmBot.WakeFromThirdBell();
      }
    }

    private static void Tick()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        if (BrannInsideNazjatar)
        {
          ExitNazjatar(false);
        }

        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);

      // A11: Diving Bell entry is now button-driven (OnDivingBellClicked); no proximity auto-pull or 1-s Favor spam.

      // If Nazjatar Alarm Bot is awake, Brann can enter to pull 3 tide-gate levers and send them home (B 8.7)
      if (NazjatarAlarmBot.IsAwake || NazjatarAlarmBot.LandingsActive)
      {
        for (var i = 0; i < 3; i++)
        {
          if (!_leverDone[i] && AdventurerUtil.DistSq(hx, hy, _leverX[i], _leverY[i]) <= 220f * 220f)
          {
            _leverDone[i] = true;
            TideLeversClosed++;
            Tell.NoteBrann("Tide gate lever pulled (" + I2S(TideLeversClosed) + " of 3).");
            if (TideLeversClosed >= 3)
            {
              NazjatarAlarmBot.GoHomeNow("Brann closed the tide gate!");
              return;
            }
          }
        }
      }

      if (!BrannInsideNazjatar)
      {
        return;
      }

      // Standing at inner exit gate for 2 s exits cleanly (B 8.2)
      if (AdventurerUtil.DistSq(hx, hy, 14144f, -30080f) <= 220f * 220f)
      {
        _exitStandSec += 1f;
        if (_exitStandSec >= 2f)
        {
          ExitNazjatar(false);
          return;
        }
      }
      else
      {
        _exitStandSec = 0f;
      }

      // Pressure-plate / patrol alarm bells along the corridor to the Lightless Cavern
      if (GameTimeManager.Turn >= 30)
      {
        for (var i = 0; i < 3; i++)
        {
          if (!_bellTriggered[i] && AdventurerUtil.DistSq(hx, hy, _bellX[i], _bellY[i]) <= 180f * 180f)
          {
            _bellTriggered[i] = true;
            RingNextBell();
            if (!BrannInsideNazjatar)
            {
              return;
            }
          }
        }
      }
    }

    private static void SpawnEncounter()
    {
      AdventurerConfig.EnsureIds();
      System.Action<BossEncounter> tick = null;
      if (Features.BrannNewBosses)
      {
        tick = BossesStop3.TickBehemoth;
      }

      var enc = BossFrame.Spawn(
        "B11b", "Blackwater Behemoth", AdventurerConfig.BossBehemothId, 3, false, false,
        BehemothX, BehemothY, 800f, AdventurerConfig.CoreBehemothId,
        "b11b.wake", "b11b.bar", "b11b.die", tick, _ =>
        {
          BossesStop3.CleanupBehemoth();
          if (NazjatarAlarmBot.IsAwake || NazjatarAlarmBot.LandingsActive)
          {
            NazjatarAlarmBot.GoHomeNow("The Blackwater Behemoth has fallen!");
          }
        });
      if (Features.BrannNewBosses && enc != null)
      {
        BossesStop3.InitBehemoth(enc);
      }
    }

    // 0.89.1: also when the naga wake -- the creeps go out of the way and come back unhurt when the gates shut
    internal static void HideNazjatarCreeps()
    {
      RestoreNazjatarCreeps();
      var g = CreateGroup();
      var r = Rect(9472f, -32000f, 17280f, -26624f);
      GroupEnumUnitsInRect(g, r, null);
      RemoveRect(r);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_AGGRESSIVE) && AdventurerUtil.IsAlive(u)
            && !IsUnitType(u, UNIT_TYPE_STRUCTURE)) // never the control points
        {
          AdventurerUtil.Hide(u);
          _hiddenCreeps.Add(u);
        }
      }

      DestroyGroup(g);
    }

    internal static void RestoreNazjatarCreeps()
    {
      for (var i = 0; i < _hiddenCreeps.Count; i++)
      {
        var u = _hiddenCreeps[i];
        if (u != null && GetUnitTypeId(u) != 0)
        {
          AdventurerUtil.Show(u);
          SetUnitState(u, UNIT_STATE_LIFE, GetUnitState(u, UNIT_STATE_MAX_LIFE));
        }
      }

      _hiddenCreeps.Clear();
    }

    private static void CleanupEncounterUnits()
    {
      BossesStop3.CleanupBehemoth();
      BossFrame.Dismiss("B11b"); // the Behemoth belongs to his visit
      for (var i = 0; i < _encounterUnits.Count; i++)
      {
        var u = _encounterUnits[i];
        if (u != null && GetUnitTypeId(u) != 0)
        {
          RemoveUnit(u);
        }
      }

      _encounterUnits.Clear();
    }

    // whoever is inside when the gates shut stands outside again (0.89.0 locked armies in for the rest of the game)
    internal static void SendEverybodyOut()
    {
      var r = Rect(9472f, -32000f, 17280f, -26624f);
      var g = CreateGroup();
      GroupEnumUnitsInRect(g, r, null);
      RemoveRect(r);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetPlayerId(GetOwningPlayer(u)) < 24 && AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          SetUnitPosition(u, EntryX, EntryY);
        }
      }

      DestroyGroup(g);
    }

    private static bool HasTidestone(unit hero)
    {
      AdventurerConfig.EnsureIds();
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == AdventurerConfig.TidestoneItemId)
        {
          return true;
        }
      }

      return false;
    }

    internal static void ResetLevers()
    {
      TideLeversClosed = 0;
      for (var i = 0; i < 3; i++)
      {
        _leverDone[i] = false;
      }
    }
  }
}
