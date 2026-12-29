using System;
using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: paired Hide/Show helper and 0-s deferred callback helper (LESSONS 4).
  internal static class AdventurerUtil
  {
    private static HashSet<unit> _hidden = new();

    internal static void Hide(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      if (_hidden.Add(u))
      {
        PauseUnit(u, true);
        ShowUnit(u, false);
      }
    }

    internal static void Show(unit u)
    {
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      if (_hidden.Remove(u))
      {
        ShowUnit(u, true);
        PauseUnit(u, false);
      }
    }

    internal static bool IsHiddenByScript(unit u) => u != null && _hidden.Contains(u);

    internal static void ClearHiddenTracking() => _hidden.Clear();

    internal static void Defer(string name, Action run)
    {
      var t = CreateTimer();
      TimerStart(t, 0f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe(name, run);
      });
    }

    internal static void After(float seconds, string name, Action run)
    {
      var t = CreateTimer();
      TimerStart(t, seconds, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe(name, run);
      });
    }

    internal static float DistSq(float ax, float ay, float bx, float by)
    {
      var dx = ax - bx;
      var dy = ay - by;
      return dx * dx + dy * dy;
    }

    // 0.89.1: the nearest walkable point (script-made marks and camps never stand in a wall); false = none within 960
    internal static bool FindWalkable(ref float x, ref float y)
    {
      if (Open(x, y))
      {
        return true;
      }

      for (var ring = 1; ring <= 10; ring++)
      {
        for (var k = 0; k < 12; k++)
        {
          var a = k * 0.5235988f;
          var nx = x + ring * 96f * Cos(a);
          var ny = y + ring * 96f * Sin(a);
          if (Open(nx, ny))
          {
            x = nx;
            y = ny;
            return true;
          }
        }
      }

      return false;
    }

    internal static bool IsClearWalkable(float x, float y)
    {
      if (!Open(x, y))
      {
        return false;
      }

      var blocked = false;
      var r = Rect(x - 96f, y - 96f, x + 96f, y + 96f);
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        if (d != null && GetDestructableLife(d) > 0.405f)
        {
          blocked = true;
        }
      });
      RemoveRect(r);
      return !blocked;
    }

    internal static unit ActiveUnit()
    {
      if (AdventurerState.Mounted && IsAlive(AdventurerState.GryphonUnit))
      {
        return AdventurerState.GryphonUnit;
      }

      return AdventurerState.Hero;
    }

    private static bool Open(float x, float y)
    {
      // IsTerrainPathable is reversed: true = NOT walkable
      return !IsTerrainPathable(x, y, PATHING_TYPE_WALKABILITY)
             && !IsTerrainPathable(x + 48f, y, PATHING_TYPE_WALKABILITY)
             && !IsTerrainPathable(x - 48f, y, PATHING_TYPE_WALKABILITY)
             && !IsTerrainPathable(x, y + 48f, PATHING_TYPE_WALKABILITY)
             && !IsTerrainPathable(x, y - 48f, PATHING_TYPE_WALKABILITY);
    }

    // 0.89.1: a Neutral Hostile unit that walks where the script sends it. A plain creep has a guard position: it turns
    // round after some distance and goes home (raiders, wagons and marching bosses never arrived), and it sleeps at night.
    internal static unit SpawnRoamer(int typeId, float x, float y, float facing)
    {
      var u = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), typeId, x, y, facing);
      if (u != null)
      {
        RemoveGuardPosition(u);
        UnitAddSleep(u, false);
      }

      return u;
    }

    internal static void AddGold(player p, int amount)
    {
      if (p != null && amount != 0)
      {
        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + amount);
      }
    }

    // Knowledge = the lumber of every faction except Brann's
    internal static void AddKnowledge(player p, int amount)
    {
      if (p != null && amount > 0 && p != AdventurerState.Owner)
      {
        SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) + amount);
      }
    }

    internal static string FactionName(int pid) => Player(pid).GetPlayerData().Faction?.Name ?? "Player " + I2S(pid + 1);

    // ", about 2 min on foot" from the hero to (x, y); roads are never straight, so a third is added
    internal static string WayFromHero(float x, float y)
    {
      var hero = ActiveUnit();
      if (!IsAlive(hero))
      {
        return "";
      }

      if (AiApi.Landmass(x, y) != AiApi.Landmass(GetUnitX(hero), GetUnitY(hero)))
      {
        return ", |cffffcc00across the sea|r (travel master)";
      }

      var seconds = SquareRoot(DistSq(GetUnitX(hero), GetUnitY(hero), x, y)) * 1.33f / AdventurerConfig.BaseSpeed;
      return seconds < 45f ? ", close by" : ", about " + I2S(R2I(seconds / 60f + 0.5f)) + " min on foot";
    }

    internal static bool HeroWithin(float x, float y, float range)
    {
      var u = ActiveUnit();
      return IsAlive(u) && DistSq(GetUnitX(u), GetUnitY(u), x, y) <= range * range;
    }

    internal static void PingForBrann(float x, float y)
    {
      if (GetLocalPlayer() == AdventurerState.Owner)
      {
        PingMinimap(x, y, 6f);
      }
    }

    internal static bool IsAlive(unit u) =>
      u != null && GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;

    // 0.89.2 (D11): one rule for clearing guards/raiders when work ends:
    // living units flee away for 5 s and fade out; dead units stay as normal corpses.
    internal static void SendAway(List<unit> units)
    {
      if (units == null || units.Count == 0)
      {
        return;
      }

      var hero = ActiveUnit();
      var hx = IsAlive(hero) ? GetUnitX(hero) : AdventurerConfig.IronforgeX;
      var hy = IsAlive(hero) ? GetUnitY(hero) : AdventurerConfig.IronforgeY;
      var fleeing = new List<unit>();
      for (var i = 0; i < units.Count; i++)
      {
        var u = units[i];
        if (!IsAlive(u))
        {
          continue; // dead units stay as normal corpses
        }

        SetUnitInvulnerable(u, true);
        SetUnitVertexColor(u, 200, 200, 200, 170);
        var ux = GetUnitX(u);
        var uy = GetUnitY(u);
        var ang = Atan2(uy - hy, ux - hx);
        IssuePointOrder(u, "move", ux + 900f * Cos(ang), uy + 900f * Sin(ang));
        fleeing.Add(u);
      }

      units.Clear();
      if (fleeing.Count == 0)
      {
        return;
      }

      After(5f, "brann send away", () =>
      {
        for (var i = 0; i < fleeing.Count; i++)
        {
          var u = fleeing[i];
          if (u != null && GetUnitTypeId(u) != 0)
          {
            RemoveUnit(u);
          }
        }
      });
    }

    internal static void FloatText(float x, float y, string text, int r, int g, int b, float dur = 2.2f)
    {
      if (string.IsNullOrEmpty(text))
      {
        return;
      }

      var tt = CreateTextTag();
      SetTextTagText(tt, text, 0.023f);
      SetTextTagPos(tt, x, y, 40f);
      SetTextTagColor(tt, r, g, b, 255);
      SetTextTagVelocity(tt, 0f, 0.03f);
      SetTextTagPermanent(tt, false);
      SetTextTagLifespan(tt, dur);
      SetTextTagFadepoint(tt, dur * 0.65f);
      SetTextTagVisibility(tt, GetLocalPlayer() == AdventurerState.Owner);
    }

    internal static void FloatError(unit u, string text)
    {
      if (u != null && GetUnitTypeId(u) != 0)
      {
        FloatText(GetUnitX(u), GetUnitY(u), text, 255, 160, 80, 2.0f);
      }

      Story.Cue.Play(Story.Cue.Error, AdventurerState.Owner);
    }

    // Section 10: regional look for Travel Masters and Witnesses (human villager, tauren, goblin, night elf, blood elf)
    internal static void ApplyRegionalSkin(unit u, float x, float y)
    {
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      int skin;
      if ((x > 9500f && y < -20000f) || (x > -10000f && x < -7000f && y < -12000f) || (x > 0f && x < 3000f && y < -20000f))
      {
        skin = FourCC("ngsp"); // Goblin (Booty Bay, Gadgetzan, Area 52)
      }
      else if (x < -1000f && y < 0f)
      {
        skin = FourCC("otau"); // Tauren (South Kalimdor)
      }
      else if (x < -1000f && y >= 0f)
      {
        skin = FourCC("earc"); // Night Elf (North Kalimdor)
      }
      else if (x > 16000f && y > 10000f)
      {
        skin = FourCC("hhes"); // Blood Elf (Quel'Thalas)
      }
      else
      {
        skin = FourCC("nvil"); // Human Villager (Eastern Kingdoms / Northrend)
      }

      BlzSetUnitSkin(u, skin);
    }
  }
}
