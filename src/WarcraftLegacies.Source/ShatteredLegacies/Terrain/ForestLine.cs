using MacroTools.Extensions;
using MacroTools.PreplacedWidgets;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  // 0.81.0 (maintainer, the Orcs / Tauren between two fronts): a forest line in Kalimdor; 0.81.1 it runs roughly
  // north-south, from the ridge south-west of the Fountain of Blood to Mannoroth's spot
  // (tools/shattered-legacies/terrain/void_layout_0811.py places it: Doodads/Terrain_ForestLine.json).
  // Nobody harvests lumber in this map, but siege and splash kill trees -- so the trees are invulnerable. The ground
  // west of the line (Astranaar's side) and east of it (Mannoroth's side) do not meet there.
  // 0.81.2 (maintainer): no trees around Mannoroth's spot; the trees in the line's middle are "Ashenvale Tree
  // (logging)" (BZf0, void_layout_0812.py). Once Mannoroth is slain, the Orcish Horde can research "Fell the Ashenvale
  // Line" at the Hourglass of Fate (content_0812.py): CutGap() fells those trees -- a gap wide enough for an army. The
  // bot's route graph counts the logging trees as a removable group (gen_routes.py): the edge across opens with them.
  // Clear() still cuts the whole line down (not wired).
  internal static class ForestLine
  {
    // the line's centre (same as void_layout_0811.FOREST2) and its half width + a margin for the jitter
    private static readonly float[] LineX = { -14336f, -14016f, -13568f, -13120f, -12736f, -12544f };
    private static readonly float[] LineY = { -128f, 384f, 1024f, 1664f, 2240f, 2432f };
    private const float Reach = 320f + 96f;
    private static readonly int TreeWall = FourCC("ATtr");
    private static readonly int Canopy = FourCC("ATtc");
    private static readonly int LoggingTree = FourCC("BZf0");
    private const string Orcs = "Orcish Horde";

    internal static bool IsStanding { get; private set; }
    internal static bool GapCut { get; private set; }

    internal static void Setup()
    {
      var n = Each(false, false);
      IsStanding = n > 0;
      AiApi.LogPin("forest line: " + I2S(n) + " invulnerable trees");
      WatchMannoroth();
      var done = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(done, Player(i), EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      }

      TriggerAddAction(done, () =>
      {
        if (GetResearched() == Objects0812.FellTheAshenvaleLine && !GapCut)
        {
          AiApi.Safe("forest line gap", CutGap);
        }
      });
    }

    // Mannoroth dies -> the Orcish Horde may research the felling (its condition); a bot orders it at once
    private static void WatchMannoroth()
    {
      if (!AllPreplacedWidgets.Units.TryGetAll(UNIT_NMAN_MANNOROTH_THE_DESTROYER_WARSONG_BLOODPACT, out var list)
          || list.Count == 0)
      {
        return;
      }

      var death = CreateTrigger();
      TriggerRegisterUnitEvent(death, list[0], EVENT_UNIT_DEATH);
      TriggerAddAction(death, () => AiApi.Safe("mannoroth slain", () =>
      {
        for (var i = 0; i < 24; i++)
        {
          var p = Player(i);
          if (p.GetPlayerData().Faction?.Name != Orcs)
          {
            continue;
          }

          SetPlayerTechResearched(p, Objects0812.FellTheAshenvaleLineCondition, 1);
          DisplayTimedTextToPlayer(p, 0, 0, 15f,
            "|cffffcc00Mannoroth is slain.|r Fell the Ashenvale Line at the Hourglass of Fate to cut a way through "
            + "the forest line south of Astranaar.");
          var glass = Hourglass.Get(i);
          if (AiApi.IsBot(p) && glass != null)
          {
            AiApi.FreeOrder(p, glass, Objects0812.FellTheAshenvaleLine);
          }
        }
      }));
    }

    // the Orcish Horde's research: the logging trees in the line's middle fall
    internal static void CutGap()
    {
      GapCut = true;
      var n = Each(true, true);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cffff6600The Warsong fell the ancient trees!|r A gap opens in the forest line south of Astranaar.");
      }

      PingMinimap(-13464f, 1171f, 5f);
      AiApi.LogPin("forest line: gap cut (" + I2S(n) + " trees)");
    }

    // the event that opens Kalimdor's middle again: every tree of the line dies
    internal static void Clear()
    {
      Each(true, false);
      IsStanding = false;
      GapCut = true;
    }

    // every living tree of the line: invulnerable, or (kill) cut down -- only the logging trees when gapOnly
    private static int Each(bool kill, bool gapOnly)
    {
      var count = 0;
      var r = Rect(-14336f - Reach, -128f - Reach, -12544f + Reach, 2432f + Reach);
      EnumDestructablesInRect(r, null, () =>
      {
        var d = GetEnumDestructable();
        var type = GetDestructableTypeId(d);
        var ours = gapOnly ? type == LoggingTree : type == TreeWall || type == Canopy || type == LoggingTree;
        if (ours && GetDestructableLife(d) > 0f && OnLine(GetDestructableX(d), GetDestructableY(d)))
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

    private static bool OnLine(float x, float y)
    {
      for (var i = 0; i + 1 < LineX.Length; i++)
      {
        var vx = LineX[i + 1] - LineX[i];
        var vy = LineY[i + 1] - LineY[i];
        var t = ((x - LineX[i]) * vx + (y - LineY[i]) * vy) / (vx * vx + vy * vy);
        t = t < 0f ? 0f : t > 1f ? 1f : t;
        var dx = x - LineX[i] - t * vx;
        var dy = y - LineY[i] - t * vy;
        if (dx * dx + dy * dy <= Reach * Reach)
        {
          return true;
        }
      }

      return false;
    }
  }
}
