using System.Collections.Generic;

namespace WarcraftLegacies.Source.Ai
{
  // 0.83.0 (T3): Enumerate living visible Neutral Passive structures and heroes, excluding control points,
  // active waygates (Awrp), neutral shops (Asid/Apit/Aneu/Asud), and out-of-bounds dummy-instance objects.
  // Invoked by "-neutrals" (writes WLAI_neutrals.txt) and included in "-dump" at minute 30+.
  internal static class AiNeutrals
  {
    private static readonly int Awrp = FourCC("Awrp");
    private static readonly int Asid = FourCC("Asid");
    private static readonly int Apit = FourCC("Apit");
    private static readonly int Aneu = FourCC("Aneu");
    private static readonly int Asud = FourCC("Asud");
    private static readonly int Aloc = FourCC("Aloc");

    internal static void OnCommand()
    {
      var p = GetTriggerPlayer();
      var lines = new List<string>();
      lines.Add("=== WLAI NEUTRALS build=" + AiSetup.Build + " t=" + SimpleBot.TimeTag(SimpleBot.Clock) + " ===");
      Lines(lines);
      lines.Add("=== END ===");
      var file = "WLAI_neutrals.txt";
      AiDiag.Write(p, lines, file);
      DisplayTimedTextToPlayer(p, 0, 0, 10,
        "|cff88ff88neutrals written|r (" + I2S(lines.Count - 2) + " lines) -> Documents\\Warcraft III\\CustomMapData\\"
        + AiDiag.PathOf(file));
    }

    internal static void Lines(List<string> o)
    {
      o.Add("## NEUTRALS (Neutral Passive living visible buildings & heroes; excl. CPs, waygates, shops, dummy area)");
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, passive, null);
      var count = 0;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitHidden(u))
        {
          continue;
        }

        var isHero = IsUnitType(u, UNIT_TYPE_HERO);
        var isStruct = IsUnitType(u, UNIT_TYPE_STRUCTURE);
        if (!isHero && !isStruct)
        {
          continue;
        }

        if (GetUnitAbilityLevel(u, Aloc) > 0)
        {
          continue;
        }

        var typeId = GetUnitTypeId(u);
        if (SimpleBot.SafeCp(typeId) != null)
        {
          continue;
        }

        if (GetUnitAbilityLevel(u, Awrp) > 0
            || GetUnitAbilityLevel(u, Asid) > 0
            || GetUnitAbilityLevel(u, Apit) > 0
            || GetUnitAbilityLevel(u, Aneu) > 0
            || GetUnitAbilityLevel(u, Asud) > 0)
        {
          continue;
        }

        var x = GetUnitX(u);
        var y = GetUnitY(u);
        // Skip utility objects placed inside the sealed top-right dummy instance
        if (isStruct && x > 19500f && y > 23000f)
        {
          continue;
        }

        var invul = BlzIsUnitInvulnerable(u) ? " invul" : "";
        var kind = isHero ? "HERO" : "BLDG";
        o.Add("  " + kind + " " + AiDebug.RawCode(typeId) + " \"" + GetUnitName(u) + "\" @("
              + I2S(R2I(x)) + "," + I2S(R2I(y)) + ") hp=" + I2S(R2I(GetUnitState(u, UNIT_STATE_LIFE))) + invul);
        count++;
      }

      DestroyGroup(g);
      if (count == 0)
      {
        o.Add("  (none)");
      }
      else
      {
        o.Add("  total=" + I2S(count));
      }
    }
  }
}
