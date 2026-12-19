using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Spells;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Centaur
{
  // 0.85.0 (maintainer): Tauren Tribes -> the CENTAUR KHANS (Skywall moved to Ahn'Qiraj). Trigger: Thunder Bluff lost.
  // - map setup: all preplaced Kalimdor centaur tents (Neutral Passive, X < -5000) stay visible and become permanently
  //   invulnerable, assigned to the nearest of the five clan camp anchors; the closest tent to each anchor is enlarged
  //   as its Great Hut. Whoever razes or takes Thunder Bluff last is recorded.
  // - run: old Tauren units/CPs are cleaned up first, then the player swaps to Centaur and joins Thunder Bluff's
  //   conqueror's team; the Kolkar camp is claimed (Great Hut -> Great Centaur Tent nZl6), Khan Leh'Prah and a warband
  //   spawn there, TurnLevy (food cap 60) and per-Khan HeroRevival are registered, and finally the clan quests are added.
  // - the other four khans: a quest each (hold their land's CP) -> the khan spawns at their clan's Great Tent, its camp
  //   is claimed, and the levy grows.
  internal static class CentaurFallback
  {
    internal sealed class Clan
    {
      internal string Title, Text, Reward;
      internal int Cp, Khan;
      internal float X, Y;
      internal float HutX, HutY;
      internal unit GreatHut;
      internal int[] Levy;
      internal List<unit> Tents = new();
    }

    internal const float StartX = -14453f; // the Kolkar camp by Thunder Bluff
    internal const float StartY = -2485f;
    internal static readonly ExclusivePath Path = new("Centaur Khans", Prepare, Run, StartX, StartY);
    internal static TurnLevy Levy;
    private static readonly List<unit> _kolkar = new();
    private static unit _kolkarGreatHut;
    private static float _kolkarHutX = StartX;
    private static float _kolkarHutY = StartY;

    internal static readonly Clan[] Clans =
    {
      new()
      {
        Title = "The Galak", Cp = UNIT_N02A_SOUTHERN_BARRENS, Khan = CentaurObjects.Ablinh, X = -13200f, Y = -4736f,
        Text = "Khan Ablinh's archers hunt the southern Barrens. Take the land and he rides to the oath.",
        Reward = "Khan Ablinh and the Galak camp join, plus one extra Archer every turn",
        Levy = new[] { CentaurObjects.Archer },
      },
      new()
      {
        Title = "The Maraudine", Cp = UNIT_N03Z_DUROTAR, Khan = CentaurObjects.Hratha, X = -9536f, Y = -3296f,
        Text = "Khan Hratha's raiders prowl the coast of Durotar. Take Durotar and the sons of Theradras follow.",
        Reward = "Khan Hratha and the Maraudine camp join, plus one extra Impaler every turn",
        Levy = new[] { CentaurObjects.Impaler },
      },
      new()
      {
        Title = "The Magram", Cp = UNIT_N01Y_DESOLACE, Khan = CentaurObjects.Kammah, X = -20416f, Y = -4448f,
        Text = "The Magram bow to strength alone. Take Desolace and Khan Kammah swears the oath.",
        Reward = "Khan Kammah and the Magram camp join, plus one extra Outrunner every turn",
        Levy = new[] { CentaurObjects.Outrunner },
      },
      new()
      {
        Title = "The Gelkis", Cp = UNIT_N047_SILITHUS, Khan = CentaurObjects.Shodo, X = -18240f, Y = -11840f,
        Text = "Khan Shodo's earthcallers wait at the edge of the southern desert. Take Silithus and they join the hunt.",
        Reward = "Khan Shodo and the Gelkis camp join, plus one extra Shaman every turn",
        Levy = new[] { CentaurObjects.Shaman },
      },
    };

    private static readonly int[] Band =
    {
      CentaurObjects.Outrunner, CentaurObjects.Outrunner, CentaurObjects.Outrunner, CentaurObjects.Outrunner,
      CentaurObjects.Outrunner, CentaurObjects.Archer, CentaurObjects.Archer, CentaurObjects.Archer,
      CentaurObjects.Archer, CentaurObjects.Impaler, CentaurObjects.Impaler, CentaurObjects.Sorcerer,
      CentaurObjects.Shaman, CentaurObjects.Shaman
    };

    internal const string ArrivalText =
      "|cffffcc00Thunder Bluff has fallen.|r The one who broke the Tauren has proven himself the Apex Predator of the "
      + "plains. The centaur do not resist: Khan Leh'Prah swears the Blood-Oath of the Hunt, eager to ride beside the "
      + "warlord strong enough to break their ancient enemies.";

    private static void Prepare()
    {
      LastConqueror.Watch(UNIT_O00J_THUNDER_BLUFF_FROSTWOLF_OTHER, "Tauren Tribes");
      SpellRegistry.Register(new CentaurWindRush(CentaurObjects.GaleWinds));

      var ncnt = FourCC("ncnt");
      var nct1 = FourCC("nct1");
      var nct2 = FourCC("nct2");
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, Player(PLAYER_NEUTRAL_PASSIVE), null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var t = GetUnitTypeId(u);
        if ((t != ncnt && t != nct1 && t != nct2) || GetUnitX(u) >= -5000f)
        {
          continue;
        }

        SetUnitInvulnerable(u, true);
        var ux = GetUnitX(u);
        var uy = GetUnitY(u);
        var best = -1;
        var dx = ux - StartX;
        var dy = uy - StartY;
        var bestDist = dx * dx + dy * dy;
        for (var i = 0; i < Clans.Length; i++)
        {
          dx = ux - Clans[i].X;
          dy = uy - Clans[i].Y;
          var dist = dx * dx + dy * dy;
          if (dist < bestDist)
          {
            bestDist = dist;
            best = i;
          }
        }

        if (best < 0)
        {
          _kolkar.Add(u);
        }
        else
        {
          Clans[best].Tents.Add(u);
        }
      }

      DestroyGroup(g);

      _kolkarGreatHut = PickGreatHut(_kolkar, StartX, StartY, out _kolkarHutX, out _kolkarHutY);
      for (var i = 0; i < Clans.Length; i++)
      {
        Clans[i].GreatHut = PickGreatHut(Clans[i].Tents, Clans[i].X, Clans[i].Y, out Clans[i].HutX, out Clans[i].HutY);
      }
    }

    private static unit PickGreatHut(List<unit> tents, float anchorX, float anchorY, out float hutX, out float hutY)
    {
      unit best = null;
      var bestDist = float.MaxValue;
      for (var i = 0; i < tents.Count; i++)
      {
        var u = tents[i];
        if (GetUnitTypeId(u) == 0)
        {
          continue;
        }

        var dx = GetUnitX(u) - anchorX;
        var dy = GetUnitY(u) - anchorY;
        var dist = dx * dx + dy * dy;
        if (dist < bestDist)
        {
          bestDist = dist;
          best = u;
        }
      }

      if (best != null)
      {
        SetUnitScale(best, 1.45f, 1.45f, 1.45f);
        hutX = GetUnitX(best);
        hutY = GetUnitY(best);
        return best;
      }

      hutX = anchorX;
      hutY = anchorY;
      return null;
    }

    internal static void StyleShaman(unit u)
    {
      if (u != null && GetUnitTypeId(u) == CentaurObjects.Shaman)
      {
        SetUnitVertexColor(u, 145, 215, 255, 135);
      }
    }

    private static void Run(player p, TurningPointDef def)
    {
      var keep = new List<unit>();
      var glass = Hourglass.Get(GetPlayerId(p));
      if (glass != null)
      {
        keep.Add(glass);
      }

      var oldTeam = p.GetPlayerData().Team;
      var overlord = LastConqueror.ResolveMaster(p, "Tauren Tribes", oldTeam, UNIT_N03M_THUNDERBLUFF);
      // 1. Clean up old Tauren units/CPs before Centaur exists so auto-completed Khans and huts are never wiped.
      LeaveBehind.RemoveHeroes(p, keep);
      LeaveBehind.ToNeutralHostile(p, keep);
      // 2. Swap faction to the Centaur Khans.
      var centaur = new CentaurFaction();
      SwapFaction.Run(p, centaur);
      // 3. Switch onto the conqueror's team before evaluating clan CP quests.
      Conquest.Register(p, UNIT_N03M_THUNDERBLUFF, overlord != p ? overlord : null);
      // 4. Claim Kolkar camp, spawn Leh'Prah and starting warband, start Levy, and register per-Khan HeroRevival.
      TakeCamp(p, _kolkar, _kolkarGreatHut);
      var spawnX = _kolkarHutX;
      var spawnY = _kolkarHutY - 192f;
      CreateUnit(p, CentaurObjects.LehPrah, spawnX, spawnY, 270f);
      for (var i = 0; i < Band.Length; i++)
      {
        var u = CreateUnit(p, Band[i], _kolkarHutX + 256f + 64f * (i % 4), _kolkarHutY - 256f - 64f * (i / 4), 270f);
        StyleShaman(u);
      }

      Levy = new TurnLevy(p, centaur, _kolkarHutX + 128f, _kolkarHutY - 384f, CentaurObjects.Outrunner,
        CentaurObjects.Outrunner, CentaurObjects.Archer).WithFoodCap(60).WithOnSpawn(StyleShaman);
      var revivalByKhan = new Dictionary<int, Point>
      {
        [CentaurObjects.LehPrah] = new Point(spawnX, spawnY),
      };
      for (var i = 0; i < Clans.Length; i++)
      {
        revivalByKhan[Clans[i].Khan] = new Point(Clans[i].HutX, Clans[i].HutY - 192f);
      }

      HeroRevival.Register(p, centaur, spawnX, spawnY, revivalByKhan, 60f);
      // 5. Add clan quests last so already-held CPs auto-complete cleanly against the initialized team, camps, and Levy.
      centaur.AddClanQuests();

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 20, ArrivalText);
      }

      p.RepositionCamera(new Point(_kolkarHutX, _kolkarHutY));
      AiApi.LogPin("Tauren fallback -> Centaur" + (overlord != null ? ", conqueror P" + I2S(GetPlayerId(overlord))
        : ", no conqueror"));
    }

    // a khan's quest is done: he rides in beside his clan's Great Tent, its camp is theirs, the levy grows
    internal static void JoinClan(player p, Clan clan)
    {
      if (p == null)
      {
        return;
      }

      TakeCamp(p, clan.Tents, clan.GreatHut);
      CreateUnit(p, clan.Khan, clan.HutX, clan.HutY - 192f, 270f);
      Levy?.Add(clan.Levy);
    }

    private static void TakeCamp(player p, List<unit> tents, unit greatHut)
    {
      for (var i = 0; i < tents.Count; i++)
      {
        var u = tents[i];
        if (GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        if (u == greatHut)
        {
          var hx = GetUnitX(u);
          var hy = GetUnitY(u);
          var facing = GetUnitFacing(u);
          RemoveUnit(u);
          var made = CreateUnit(p, CentaurObjects.GreatTent, hx, hy, facing);
          SetUnitInvulnerable(made, true);
        }
        else
        {
          SetUnitOwner(u, p, true);
          SetUnitInvulnerable(u, true);
        }
      }
    }
  }
}
