using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Ahnqiraj;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.85.1 (maintainer, the new layout, docs/TODO.md N79): the Veil of Uldum -- the titans' cloak that hides Uldum from
  /// the outside world. A line of 26 "Veil of Uldum" blockers (BZv0, based on LTrc, a golden shield;
  /// terrain/layout_0851.py places them) from Un'Goro's wall to the sea between Uldum and Tanaris. With Un'Goro's wall
  /// and the hill west of Uldum, Uldum is closed: in only through the veil once it fails, through Un'Goro's south pass
  /// once Un'Goro opens (<see cref="UngoroCrater.OpenTurn"/>) and through the aqir tunnel (<see cref="AqirTunnel"/>,
  /// open from the start). The bot's routes treat the veil as a rock group (gen_routes.py). Flyers are not stopped (no
  /// blocker stops air units -- as at every seal).
  /// 0.85.2 (maintainer): no turn any more. The titan constructs at the Throne of the Four Winds and the Vortex Pinnacle
  /// keep the cloak (Neutral Hostile guards, terrain/layout_0852.py): the veil fails when Ahn'Qiraj holds BOTH CPs --
  /// lore spin: the Old Gods' servants broke the constructs -- or when Ahn'Qiraj falls (Skywall's fallback calls
  /// <see cref="Fail"/>; Skywall then gets both CPs).
  /// </summary>
  internal static class UldumVeil
  {
    // the blockers' bounding box (Doodads/Terrain_Layout_0851_Seals.json) + a margin
    private const float MinX = -13094.8f;
    private const float MinY = -17786.6f;
    private const float MaxX = -11464.3f;
    private const float MaxY = -15156.3f;
    private const float Margin = 96f;
    private const float CheckEvery = 5f;
    private static readonly int Veil = FourCC("BZv0");
    private static readonly int TitanGuard = FourCC("nZua");
    private static bool _strengthened;
    private static AiRepeat? _watch;

    internal static bool IsOpen { get; private set; }

    internal static void Setup()
    {
      var n = Each(false);
      AiApi.LogPin("veil of uldum: " + I2S(n) + " blockers until the Old Gods hold the Throne and the Pinnacle");
      _watch = AiApi.Every("veil of uldum", CheckEvery, Watch);
    }

    /// <summary>0.88.1: Any Old Gods team faction holds both CPs of the titan constructs (not only Ahn'Qiraj)</summary>
    internal static bool ConstructsBroken()
    {
      var throne = AiApi.SafeCp(UNIT_NTFW_THRONE_OF_THE_FOUR_WINDS);
      var pinnacle = AiApi.SafeCp(UNIT_NVXP_THE_VORTEX_PINNACLE);
      return throne != null && pinnacle != null && IsOldGods(throne.Owner) && IsOldGods(pinnacle.Owner);
    }

    private static bool IsOldGods(player? p) =>
      p != null && GetPlayerId(p) < 24
      && (Alignment.IsOldGods(p) || p.GetPlayerData().Faction is AhnqirajFaction);

    private static void Watch()
    {
      if (IsOpen)
      {
        _watch?.Stop();
        _watch = null;
        return;
      }

      if (FactionManager.TryGetFactionByName("Ahn'qiraj", out var aq) && aq != null &&
          aq.ScoreStatus == ScoreStatus.Defeated)
      {
        Fail("|cffffcc00The Veil of Uldum fails.|r With Ahn'Qiraj fallen, the titans' cloak over Uldum breaks -- its " +
             "gates to Tanaris lie open.");
        return;
      }

      if (ConstructsBroken())
      {
        Fail("|cffffcc00The Veil of Uldum fails.|r The Old Gods have broken the titan constructs of the Throne of the " +
             "Four Winds and the Vortex Pinnacle -- the titans' cloak no longer hides Uldum, its gates to Tanaris " +
             "lie open.");
      }
    }

    /// <summary>the titans' cloak fails: the veil's blockers die (Ahn'Qiraj's fall, the test command)</summary>
    internal static void Fail(string? message = null)
    {
      if (IsOpen)
      {
        return;
      }

      IsOpen = true;
      Each(true);
      RosterSwap.Announce(message ?? "|cffffcc00The Veil of Uldum fails.|r The titans' cloak no longer hides Uldum " +
        "-- its gates to Tanaris lie open.");
      AiApi.LogPin("veil of uldum: open");
    }

    /// <summary>0.89.1 (EV-6 "The Titans Must Stand"): the constructs that keep the cloak get +50% life and +30% damage; with
    /// `reawaken` one fallen Colossus rises again. Once per game.</summary>
    internal static void StrengthenConstructs(bool reawaken)
    {
      if (_strengthened)
      {
        return;
      }

      _strengthened = true;
      if (reawaken)
      {
        CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), Objects0881.TitanColossus, -16611f, -21236f, 270f);
      }

      var n = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, Player(PLAYER_NEUTRAL_AGGRESSIVE), null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var type = GetUnitTypeId(u);
        if ((type != Objects0881.TitanColossus && type != TitanGuard) || !UnitAlive(u))
        {
          continue;
        }

        BlzSetUnitMaxHP(u, R2I(BlzGetUnitMaxHP(u) * 1.5f));
        SetUnitState(u, UNIT_STATE_LIFE, GetUnitState(u, UNIT_STATE_MAX_LIFE));
        BlzSetUnitBaseDamage(u, R2I(BlzGetUnitBaseDamage(u, 0) * 1.3f), 0);
        n++;
      }

      DestroyGroup(g);
      AiApi.LogPin("veil of uldum: " + I2S(n) + " constructs strengthened (EV-6)");
    }

    private static int Each(bool kill)
    {
      var count = 0;
      var r = Rect(MinX - Margin, MinY - Margin, MaxX + Margin, MaxY + Margin);
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        if (GetDestructableTypeId(d) == Veil && GetDestructableLife(d) > 0f)
        {
          SetDestructableInvulnerable(d, !kill);
          if (kill)
          {
            KillDestructable(d);
          }

          count++;
        }
      });
      RemoveRect(r);
      return count;
    }
  }
}
