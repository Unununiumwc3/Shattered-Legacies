using System.Collections.Generic;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Dalaran;
using WarcraftLegacies.Source.Factions.ScarletCrusade;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dalaran;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.87.0 (N20): Scourge Flying Citadels -- unlocked on the Scourge Hourglass (RZas / RZat) once BOTH Dalaran and
  /// Lordaeron have used their fallbacks (or fallen). Deploys three immobile airborne necropolises (uZa0) one at a time,
  /// 8 minutes apart with a countdown dialog:
  ///   1. Naxxramas over Duskwood (11400, -16504)
  ///   2. Naxxanar over Loch Modan (15432, -6648)
  ///   3. Kolramas over Drustvar (2056, -8888)
  /// Destroyed citadels do not respawn. Registered as Scourge HQ + non-army in SlBotSetup.
  /// </summary>
  internal static class ScourgeFlyingCitadels
  {
    internal static readonly int CitadelTypeId = FourCC("uZa0");
    private static readonly int MoveAbilityId = FourCC("Amov");
    private static readonly int SummonZombiesId = FourCC("AZa6");
    private static readonly int ZombieTypeId = FourCC("nzom");
    private static readonly int TimedLifeBuff = FourCC("BTLF");

    private const float IntervalSeconds = 480f; // 8 minutes between citadels

    private static readonly string[] Names = { "Naxxramas", "Naxxanar", "Kolramas" };
    private static readonly string[] Areas = { "Duskwood", "Loch Modan", "Drustvar" };
    // All 3 verified map_query.py area +-128 walkable=True
    private static readonly float[] SpotX = { 11400f, 15432f, 2056f };
    private static readonly float[] SpotY = { -16504f, -6648f, -8888f };

    private static readonly List<unit> ActiveCitadels = new();
    private static readonly List<float> ZombieCd = new();
    private static bool _dalaranFell;
    private static bool _lordaeronFell;
    private static bool _unlocked;
    private static bool _launched;
    private static AiRepeat? _watch;
    private static AiRepeat? _zombieTick;

    internal static void Setup()
    {
      TimelineSystem.FactionFell.Add(name =>
      {
        if (name == "Dalaran")
        {
          _dalaranFell = true;
        }
        else if (name == "Lordaeron")
        {
          _lordaeronFell = true;
        }
      });
      _watch = AiApi.Every("scourge citadels unlock", 5f, WatchUnlock);

      var trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(trig, Player(i), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(trig, () =>
      {
        if (GetResearched() == HourglassData.ScourgeCitadels && !_launched)
        {
          var p = GetTriggerPlayer();
          AiApi.Safe("scourge citadels launch", () => Launch(p));
        }
      });
    }

    internal static bool DalaranUsedFallback()
    {
      if (_dalaranFell)
      {
        return true;
      }

      if (FactionManager.TryGetFactionByType<DalaranFaction>(out var dal))
      {
        if (dal.ScoreStatus == ScoreStatus.Defeated)
        {
          return true;
        }

        if (dal.Player != null && DalaranFallback.AlreadyEvacuated(dal.Player))
        {
          return true;
        }
      }

      return false;
    }

    internal static bool LordaeronUsedFallback()
    {
      if (_lordaeronFell)
      {
        return true;
      }

      if (FactionManager.TryGetFactionByType<ScarletCrusadeFaction>(out _))
      {
        return true;
      }

      if (FactionManager.TryGetFactionByName("Lordaeron", out var lord))
      {
        return lord.ScoreStatus == ScoreStatus.Defeated;
      }

      return false;
    }

    private static void WatchUnlock()
    {
      if (_launched)
      {
        _watch?.Stop();
        _watch = null;
        return;
      }

      if (!FactionManager.TryGetFactionByName("Scourge", out var scourge) || scourge.Player == null)
      {
        return;
      }

      var p = scourge.Player;
      if (!_unlocked)
      {
        if (!DalaranUsedFallback() || !LordaeronUsedFallback())
        {
          return;
        }

        _unlocked = true;
        SetPlayerTechResearched(p, HourglassData.ScourgeCitadelsCond, 1);
        DisplayTimedTextToPlayer(p, 0, 0, 15f,
          "|cffffcc00Launch the Flying Citadels|r is now available at your Hourglass of Fate.");
        AiApi.LogPin("scourge citadels: unlocked (Dalaran + Lordaeron fallbacks detected)");
      }

      if (AiApi.IsBot(p) && AiApi.ControlsHourglass(p))
      {
        var glass = Hourglass.Get(GetPlayerId(p));
        if (glass != null)
        {
          AiApi.FreeOrder(p, glass, HourglassData.ScourgeCitadels);
        }
      }
    }

    private static void Launch(player scourgePlayer)
    {
      _launched = true;
      _watch?.Stop();
      _watch = null;

      SpawnCitadel(scourgePlayer, 0);
      ScheduleNext(scourgePlayer, 1);
      _zombieTick = AiApi.Every("scourge citadel zombies", 5f, TickZombies);
    }

    private static void ScheduleNext(player scourgePlayer, int index)
    {
      if (index >= Names.Length)
      {
        return;
      }

      var t = CreateTimer();
      var dlg = CreateTimerDialog(t);
      TimerDialogSetTitle(dlg, "Next Citadel: " + Names[index]);
      TimerDialogDisplay(dlg, true);
      TimerStart(t, IntervalSeconds, false, () =>
      {
        TimerDialogDisplay(dlg, false);
        DestroyTimerDialog(dlg);
        DestroyTimer(t);
        AiApi.Safe("scourge citadel " + Names[index], () =>
        {
          if (FactionManager.TryGetFactionByName("Scourge", out var sc) && sc.Player != null
              && sc.ScoreStatus != ScoreStatus.Defeated)
          {
            SpawnCitadel(sc.Player, index);
            ScheduleNext(sc.Player, index + 1);
          }
        });
      });
    }

    private static void SpawnCitadel(player p, int index)
    {
      var x = SpotX[index];
      var y = SpotY[index];
      var u = CreateUnit(p, CitadelTypeId, x, y, 270f);
      BlzSetUnitName(u, Names[index]);
      SetUnitMoveSpeed(u, 0f);
      UnitRemoveAbility(u, MoveAbilityId);
      SetUnitX(u, x);
      SetUnitY(u, y);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\AnimateDead\\AnimateDeadTarget.mdl", x, y));

      ActiveCitadels.Add(u);
      ZombieCd.Add(0f);

      PingMinimap(x, y, 5f);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 16f,
          "|cff9966ff" + Names[index] + " descends over " + Areas[index] + "!|r The Scourge's flying necropolis looms overhead.");
      }

      AiApi.LogPin("scourge citadels: spawned " + Names[index] + " at " + I2S(R2I(x)) + "," + I2S(R2I(y)));
    }

    private static void TickZombies()
    {
      for (var i = ActiveCitadels.Count - 1; i >= 0; i--)
      {
        var c = ActiveCitadels[i];
        if (c == null || GetUnitTypeId(c) == 0 || GetUnitState(c, UNIT_STATE_LIFE) <= 0.405f)
        {
          ActiveCitadels.RemoveAt(i);
          ZombieCd.RemoveAt(i);
          continue;
        }

        if (ZombieCd[i] > 0f)
        {
          ZombieCd[i] -= 5f;
          continue;
        }

        var owner = GetOwningPlayer(c);
        var cx = GetUnitX(c);
        var cy = GetUnitY(c);
        if (!HasEnemyNear(owner, cx, cy, 900f))
        {
          continue;
        }

        // Order native Summon Zombies (AZa6) when ready, with fallback timed-life raise
        if (!IssueImmediateOrder(c, "spiritwolf"))
        {
          for (var k = 0; k < 4; k++)
          {
            var a = k * 1.5708f;
            var z = CreateUnit(owner, ZombieTypeId, cx + 140f * Cos(a), cy + 140f * Sin(a), a * 57.3f);
            UnitApplyTimedLife(z, TimedLifeBuff, 60f);
          }
        }

        ZombieCd[i] = 30f;
      }

      if (ActiveCitadels.Count == 0 && _launched)
      {
        _zombieTick?.Stop();
        _zombieTick = null;
      }
    }

    private static bool HasEnemyNear(player owner, float x, float y, float range)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, range, null);
      var found = false;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitEnemy(u, owner) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && !IsUnitHidden(u))
        {
          found = true;
          break;
        }
      }

      DestroyGroup(g);
      return found;
    }
  }
}
