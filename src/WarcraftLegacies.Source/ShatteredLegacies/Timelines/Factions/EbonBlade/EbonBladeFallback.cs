using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade
{
  // 0.80.0 / 0.88.0: Scourge -> the Knights of the Ebon Blade.
  // - Arthas's permanent death does NOT end the Scourge: Kel'Thuzad takes command of the remaining Scourge, and if
  //   Arthas held the Helm of Domination it spawns beside the Frozen Throne (-3136, 20480).
  // - Ebon Blade fallback triggers strictly when Icecrown Citadel CP (n04R) is conquered by an enemy player, joining
  //   that conqueror's team. Any Scourge Acherus (uZa1) and DK demi-heroes (uZa2..uZa5) cleanly give way to the real
  //   Ebon Blade Acherus (uZe0) and full heroes (UZe1..UZe4).
  internal static class EbonBladeFallback
  {
    internal const float AcherusX = -2081f; // open ground south-east of Icecrown Citadel (map_query: walkable, buildable)
    internal const float AcherusY = 18418f;
    private const float HeroX = -1629f;
    private const float HeroY = 18419f;
    private const float HelmDropX = -3136f; // verified walkable foot of the Frozen Throne
    private const float HelmDropY = 20480f;

    internal const int Acherus = 1968858416; // uZe0
    internal static readonly int[] Heroes = { 1431987505, 1431987506, 1431987507, 1431987508 }; // UZe1..UZe4

    internal static readonly ExclusivePath Path = new("Knights of the Ebon Blade", Prepare, Run, AcherusX, AcherusY);
    internal static bool ArthasPermanentlyDead;
    internal static player Conqueror;

    private static void Prepare()
    {
      AllLegends.Scourge.Arthas.Died += e =>
      {
        if (!e.Permanent)
        {
          return;
        }

        ArthasPermanentlyDead = true;
        var wasLichKing = e.LegendaryHero.UnitType == UNIT_N023_LORD_OF_THE_SCOURGE_SCOURGE;
        var helm = Artifacts.HelmOfDomination;
        var deadUnit = e.LegendaryHero.Unit;
        var hadHelm = helm != null && deadUnit != null && helm.OwningUnit == deadUnit;

        if (wasLichKing)
        {
          for (var i = 0; i < 24; i++)
          {
            DisplayTimedTextToPlayer(Player(i), 0, 0, 20f,
              "|cff88ccffThe Lich King has fallen!|r Yet the Scourge endures -- |cffffcc00Kel'Thuzad|r seizes command of the remaining legions from Icecrown!");
          }

          AiApi.LogPin("Lich King Arthas permanently slain -> Kel'Thuzad takes command of the Scourge");
        }

        if (wasLichKing || hadHelm)
        {
          TimelineSystem.Later(() =>
          {
            if (helm == null || helm.Item == null)
            {
              return;
            }

            if (hadHelm || helm.OwningUnit == null || helm.OwningUnit == deadUnit)
            {
              if (helm.OwningUnit != null)
              {
                UnitRemoveItem(helm.OwningUnit, helm.Item);
              }

              SetItemPosition(helm.Item, HelmDropX, HelmDropY);
              SetItemVisible(helm.Item, true);
              PingMinimap(HelmDropX, HelmDropY, 6f);
              for (var i = 0; i < 24; i++)
              {
                DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
                  "|cffffcc00The Helm of Domination|r lies at the foot of the Frozen Throne!");
              }

              AiApi.LogPin("Helm of Domination relocated to Frozen Throne (-3136, 20480)");
            }
          });
        }
      };
    }

    internal static void Run(player p, TurningPointDef def)
    {
      var oldTeam = p.GetPlayerData().Team;
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      // Cleanly remove Scourge Acherus (uZa1) and DK demi-heroes (uZa2..uZa5) so the real Ebon Blade heroes replace them
      var scan = CreateGroup();
      GroupEnumUnitsOfPlayer(scan, p, null);
      unit cur;
      while ((cur = FirstOfGroup(scan)) != null)
      {
        GroupRemoveUnit(scan, cur);
        var tid = GetUnitTypeId(cur);
        if (tid == Objects0880.ScourgeAcherus
            || tid == Objects0880.DkThassarian
            || tid == Objects0880.DkKoltira
            || tid == Objects0880.DkThoras
            || tid == Objects0880.DkNazgrim)
        {
          RemoveUnit(cur);
        }
      }

      DestroyGroup(scan);

      var blade = new EbonBladeFaction();
      SwapFaction.Run(p, blade);
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);

      var hold = CreateUnit(p, Acherus, AcherusX, AcherusY, 270f);
      SetUnitInvulnerable(hold, true);
      AcherusFlight.Start(p, hold); // the four at level 10 -> "The Ebon Hold Rises", Acherus flies

      var spectralHero = Heroes[0]; // Thassarian (UZe1)
      for (var i = 0; i < Heroes.Length; i++)
      {
        var h = CreateUnit(p, Heroes[i], HeroX + 128f * (i % 2), HeroY - 128f * (i / 2), 270f);
        SetHeroLevel(h, 6, false);
        if (Heroes[i] == spectralHero)
        {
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

      var overlord = LastConqueror.ValidMaster(Conqueror, p, oldTeam)
        ? Conqueror
        : LastConqueror.ResolveMaster(p, "Scourge", oldTeam, UNIT_N04R_ICECROWN_CITADEL);
      Conquest.Register(p, UNIT_N04R_ICECROWN_CITADEL, overlord);
      p.RepositionCamera(new Point(AcherusX, AcherusY));
      AiApi.LogPin("Scourge fallback -> Ebon Blade (Icecrown conquered), overlord "
                   + (overlord != null ? "P" + I2S(GetPlayerId(overlord)) : "none (own team)"));
    }
  }

  // 0.88.0: Ebon Blade triggers strictly when Icecrown Citadel CP (n04R) is conquered by an enemy player.
  internal sealed class ObjectiveIcecrownConquered : Objective
  {
    private bool _hadSeat;

    internal ObjectiveIcecrownConquered()
    {
      SetDescription("Icecrown Citadel is conquered by an enemy");
      AiApi.Every("icecrown conquered", 2f, Poll);
    }

    private void Poll()
    {
      if (ProgressLocked || Progress == QuestProgress.Complete || EligibleFactions.Count == 0)
      {
        return;
      }

      var p = EligibleFactions[0].Player;
      if (p == null)
      {
        return;
      }

      var cp = AiApi.SafeCp(UNIT_N04R_ICECROWN_CITADEL);
      if (cp == null || cp.Unit == null)
      {
        return;
      }

      var holder = GetOwningPlayer(cp.Unit);
      if (holder == p)
      {
        _hadSeat = true;
        return;
      }

      if (_hadSeat && LastConqueror.IsEnemy(holder, p))
      {
        EbonBladeFallback.Conqueror = holder;
        LastConqueror.RecordBreaker(p, holder);
        Progress = QuestProgress.Complete;
      }
    }
  }
}
