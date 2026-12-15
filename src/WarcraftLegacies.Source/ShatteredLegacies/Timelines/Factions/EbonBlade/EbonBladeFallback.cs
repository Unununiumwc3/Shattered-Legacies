using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Legends;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade
{
  // 0.80.0 (maintainer): Scourge -> the Knights of the Ebon Blade.
  // 0.84.0 (N71): If Scourge already raised Acherus (uZe0) and Thassarian (UZe1) via "The Lich King's Knights",
  // keep the existing building and hero (preserving Thassarian's XP & items) instead of spawning duplicates.
  internal static class EbonBladeFallback
  {
    internal const float AcherusX = -2081f; // open ground south-east of Icecrown Citadel (map_query: walkable, buildable)
    internal const float AcherusY = 18418f;
    private const float HeroX = -1629f;
    private const float HeroY = 18419f;
    internal const int Acherus = 1968858416;                   // uZe0
    internal static readonly int[] Heroes = { 1431987505, 1431987506, 1431987507, 1431987508 }; // UZe1..UZe4

    internal static readonly ExclusivePath Path = new("Knights of the Ebon Blade", Prepare, Run, AcherusX, AcherusY);
    private static bool _lichKingDead;
    private static player _breaker;

    // the Lich King, if he ever rose, must be dead for good
    internal static bool LichKingGone(player p)
    {
      var arthas = AllLegends.Scourge.Arthas;
      return arthas.UnitType != UNIT_N023_LORD_OF_THE_SCOURGE_SCOURGE || _lichKingDead;
    }

    private static void Prepare()
    {
      AllLegends.Scourge.Arthas.Died += e =>
      {
        if (e.Permanent && e.LegendaryHero.UnitType == UNIT_N023_LORD_OF_THE_SCOURGE_SCOURGE)
        {
          _lichKingDead = true;
        }
      };
      var throne = AllLegends.Scourge.TheFrozenThrone.Unit;
      if (throne == null)
      {
        return;
      }

      var hit = CreateTrigger();
      TriggerRegisterUnitEvent(hit, throne, EVENT_UNIT_DAMAGED);
      TriggerAddAction(hit, () =>
      {
        var src = GetEventDamageSource();
        if (src == null)
        {
          return;
        }

        var who = GetOwningPlayer(src);
        if (GetPlayerId(who) < 24 && who != GetOwningPlayer(throne) && IsPlayerEnemy(who, GetOwningPlayer(throne)))
        {
          _breaker = who;
        }
      });
    }

    internal static void Run(player p, TurningPointDef def)
    {
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      // 0.84.0 (N71): preserve Scourge's early Acherus and Thassarian across the fallback without duplicates.
      var spectralHero = Heroes[0]; // Thassarian (UZe1)
      unit existingHold = null;
      unit existingThassarian = null;
      var scan = CreateGroup();
      GroupEnumUnitsOfPlayer(scan, p, null);
      unit cur;
      while ((cur = FirstOfGroup(scan)) != null)
      {
        GroupRemoveUnit(scan, cur);
        var tid = GetUnitTypeId(cur);
        if (tid == Acherus && existingHold == null && UnitAlive(cur))
        {
          existingHold = cur;
          keep.Add(cur);
        }
        else if (tid == spectralHero && existingThassarian == null)
        {
          existingThassarian = cur;
          keep.Add(cur);
        }
      }

      DestroyGroup(scan);

      var blade = new EbonBladeFaction();
      SwapFaction.Run(p, blade);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);

      var hold = existingHold ?? CreateUnit(p, Acherus, AcherusX, AcherusY, 270f);
      SetUnitInvulnerable(hold, true);
      AcherusFlight.Start(p, hold); // 0.88.0: the four at level 10 -> "The Ebon Hold Rises", Acherus flies

      for (var i = 0; i < Heroes.Length; i++)
      {
        if (Heroes[i] == spectralHero && existingThassarian != null)
        {
          if (!UnitAlive(existingThassarian))
          {
            ReviveHero(existingThassarian, HeroX, HeroY, false);
          }

          if (GetHeroLevel(existingThassarian) < 6)
          {
            SetHeroLevel(existingThassarian, 6, false);
          }

          SetUnitVertexColor(existingThassarian, 145, 220, 255, 130);
          continue;
        }

        var h = CreateUnit(p, Heroes[i], HeroX + 128f * (i % 2), HeroY - 128f * (i / 2), 270f);
        SetHeroLevel(h, 6, false);
        if (Heroes[i] == spectralHero)
        {
          // Purely cosmetic spectral visual treatment (no Ethereal combat rules)
          SetUnitVertexColor(h, 145, 220, 255, 130);
        }
      }

      var revTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(revTrig, p, EVENT_PLAYER_HERO_REVIVE_FINISH, null);
      TriggerAddAction(revTrig, () =>
      {
        var rev = GetTriggerUnit();
        if (GetUnitTypeId(rev) == spectralHero)
        {
          SetUnitVertexColor(rev, 145, 220, 255, 130);
        }
      });

      var cp = AiApi.SafeCp(UNIT_N04R_ICECROWN_CITADEL);
      var holder = cp != null && cp.Unit != null ? GetOwningPlayer(cp.Unit) : null;
      var overlord = holder != null && GetPlayerId(holder) < 24 && holder != p ? holder : _breaker;
      Conquest.Register(p, UNIT_N04R_ICECROWN_CITADEL, overlord);
      p.RepositionCamera(new Point(AcherusX, AcherusY));
      AiApi.LogPin("Scourge fallback -> Ebon Blade, overlord "
                   + (overlord != null ? "P" + I2S(GetPlayerId(overlord)) : "none (own team)"));
    }
  }
}
