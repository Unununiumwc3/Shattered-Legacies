using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Extensions;

namespace WarcraftLegacies.Source.Ai
{
  // 0.83.1 (maintainer: "bots do not revive heroes after a while -- it is supposed to be free"; Quel'thalas never
  // brought Sylvanas back). The altar path (AiAltars) stays the normal way, but it can fail for good:
  //  - a faction without an altar (most fallbacks: Kezan, Defias, Skywall, the Centaur ...: "altars=0" in the dump);
  //  - an altar that also trains units: WC3 queues the revive behind units waiting for food, it never starts, the job
  //    expires after 210 s and the next order lands behind the same queue;
  //  - refused orders (a full queue, the wrong altar) -- hundreds per game in the 0.83.0 dump.
  // So every 5 s: a bot hero (bots with perks: the revive is free for them anyway) that has been dead longer than its
  // revive time (30 s + 8 s per level, at most 150 s) and is not being revived at an altar right now comes back for
  // free -- at an altar, else a town hall, else any building, else a CP of its owner. Heroes that are meant to stay
  // dead stay dead: WL's PermaDies (LEgo), the bot's PermaDead list (permanent legend deaths, banned new forms), a
  // limit of 0 (e.g. Sylvanas after the Scourge slew her), or the same hero (or another form of it) alive already.
  internal static class AiHeroRevive
  {
    private const float MinDelay = 30f;
    private const float PerLevel = 8f;
    private const float MaxDelay = 150f;

    private static readonly Dictionary<unit, float> DeadSince = new();
    private static readonly List<unit> Forget = new();
    private static readonly HashSet<int> AliveTypes = new();
    private static readonly List<unit> Dead = new();
    internal static readonly int[] Revived = new int[24];
    internal static string Last = "none";

    internal static void Setup()
    {
      AiScheduler.Add("hero revive", 20, 13, Tick, true); // every 5 s
    }

    internal static float Delay(unit hero)
    {
      var d = MinDelay + PerLevel * GetHeroLevel(hero);
      return d > MaxDelay ? MaxDelay : d;
    }

    private static void Tick()
    {
      Forget.Clear();
      foreach (var kv in DeadSince)
      {
        if (GetUnitTypeId(kv.Key) == 0 || GetUnitState(kv.Key, UNIT_STATE_LIFE) > 0.405f)
        {
          Forget.Add(kv.Key);
        }
      }

      for (var i = 0; i < Forget.Count; i++)
      {
        DeadSince.Remove(Forget[i]);
      }

      for (var b = 0; b < SimpleBot.Bots.Count; b++)
      {
        var p = SimpleBot.Bots[b];
        if (SimpleBot.HasPerks(p) && SimpleBot.ControlsHeroes(p))
        {
          AiAltars.Prune(p);
          Check(p);
        }
      }
    }

    private static void Check(player p)
    {
      AliveTypes.Clear();
      Dead.Clear();
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == 0 || !IsUnitType(u, UNIT_TYPE_HERO) || IsUnitIllusion(u))
        {
          continue;
        }

        if (GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          AliveTypes.Add(GetUnitTypeId(u));
        }
        else
        {
          Dead.Add(u);
        }
      }

      DestroyGroup(g);
      for (var i = 0; i < Dead.Count; i++)
      {
        var hero = Dead[i];
        if (!MayRevive(p, hero))
        {
          DeadSince.Remove(hero);
          continue;
        }

        if (!DeadSince.ContainsKey(hero))
        {
          DeadSince[hero] = SimpleBot.Clock;
          continue;
        }

        var waited = SimpleBot.Clock - DeadSince[hero];
        if (waited < Delay(hero) || AiAltars.ReviveInProgress(p, GetUnitTypeId(hero)))
        {
          continue;
        }

        float x;
        float y;
        if (!Spot(p, out x, out y))
        {
          continue;
        }

        // 0.83.3: the altar may have brought it back earlier in this tick (54:13 in the 0.83.1 game: "finished" and
        // "back for free" in the same second)
        if (GetUnitState(hero, UNIT_STATE_LIFE) > 0.405f)
        {
          DeadSince.Remove(hero);
          continue;
        }

        if (ReviveHero(hero, x, y, true))
        {
          var pid = GetPlayerId(p);
          Revived[pid]++;
          DeadSince.Remove(hero);
          Last = I2S(R2I(SimpleBot.Clock / 60f)) + "m P" + I2S(pid) + " " + GetUnitName(hero) + " after "
                 + I2S(R2I(waited)) + " s";
          SimpleBot.Log("hero revive: " + SimpleBot.FacName(p) + " " + GetUnitName(hero) + " back for free after "
                        + I2S(R2I(waited)) + " s (no altar revive) at " + I2S(R2I(x)) + "," + I2S(R2I(y)));
        }
      }
    }

    private static bool MayRevive(player p, unit hero)
    {
      var t = GetUnitTypeId(hero);
      if (IsUnitType(hero, UNIT_TYPE_SUMMONED) || GetUnitAbilityLevel(hero, SimpleBot.PermaDiesMarker) > 0
          || SimpleBot.PermaDead.Contains(t) || p.GetPlayerData().GetObjectLimit(t) <= 0)
      {
        return false;
      }

      if (AiAltars.OwnsFamily(AliveTypes, t))
      {
        return false; // the same hero (or another of its forms) is alive -- this is an old body
      }

      var later = AiConfig.HeroForms.ContainsKey(t) ? AiConfig.HeroForms[t] : 0;
      return later == 0 || !AliveTypes.Contains(later);
    }

    // where the hero comes back: an altar (Arev / a hero menu), else a town hall, else any building, else a CP
    private static bool Spot(player p, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      var best = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == 0 || !IsUnitType(u, UNIT_TYPE_STRUCTURE) || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
            || IsUnitHidden(u) || GetUnitAbilityLevel(u, FourCC("Aloc")) > 0)
        {
          continue;
        }

        var score = GetUnitAbilityLevel(u, FourCC("Arev")) > 0 || AiData.AltarHeroes.ContainsKey(GetUnitTypeId(u)) ? 4
          : IsUnitType(u, UNIT_TYPE_TOWNHALL) ? 3
          : u.IsControlPoint() ? 1 : 2;
        if (score > best)
        {
          best = score;
          x = GetUnitX(u);
          y = GetUnitY(u) - 200f;
        }
      }

      DestroyGroup(g);
      return best > 0;
    }
  }
}
