using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs
{
  // 0.89.0: D -- Survey.
  // Red (>1400, +-70 deg), Yellow (600-1400, +-30 deg), Green (150-600, +-10 deg), Glitter (<=150: 3 s dig channel).
  internal static class Survey
  {
    internal const int BandRed = 0;
    internal const int BandYellow = 1;
    internal const int BandGreen = 2;
    internal const int BandDig = 3;

    private static bool _digging;

    internal static int ClassifyDistance(float dist)
    {
      if (dist <= 150f)
      {
        return BandDig;
      }

      if (dist <= 600f)
      {
        return BandGreen;
      }

      if (dist <= 1400f)
      {
        return BandYellow;
      }

      return BandRed;
    }

    internal static float MaxErrorDegrees(int band)
    {
      if (band == BandRed)
      {
        return 70f;
      }

      if (band == BandYellow)
      {
        return 30f;
      }

      if (band == BandGreen)
      {
        return 10f;
      }

      return 0f;
    }

    internal static void Cast(unit hero)
    {
      if (hero == null || hero != AdventurerState.Hero || _digging)
      {
        return;
      }

      var hasTarget = false;
      var tx = 0f;
      var ty = 0f;
      var isOddJob = false;

      if (Dig.HasActive && !Dig.SiteRevealed)
      {
        hasTarget = true;
        tx = Dig.AnchorX;
        ty = Dig.AnchorY;
      }
      else if (OddJobs.HasActive)
      {
        hasTarget = true;
        tx = OddJobs.TargetX;
        ty = OddJobs.TargetY;
        isOddJob = true;
      }

      if (!hasTarget)
      {
        Tell.NoteBrann("Nothing to survey nearby. Visit a League workshop to start a dig or Odd Job.");
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var dx = tx - hx;
      var dy = ty - hy;
      var dist = SquareRoot(dx * dx + dy * dy);
      var band = ClassifyDistance(dist);

      if (band == BandDig)
      {
        _digging = true;
        var serial = Dig.Serial;
        IssueImmediateOrder(hero, "stop");
        Brann.BrannAnim.StartChannel(hero, "dig");
        Tell.NoteBrann("The ground glitters here. Digging (3 s)...");
        var fx = AddSpecialEffect("Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl", tx, ty);
        AdventurerUtil.After(3f, "brann survey dig", () =>
        {
          _digging = false;
          Brann.BrannAnim.StopChannel("dig");
          DestroyEffect(fx);
          if (!AdventurerUtil.IsAlive(hero)
              || AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), tx, ty) > 300f * 300f)
          {
            return; // dead or gone
          }

          if (isOddJob)
          {
            OddJobs.OnStoneSurveyed();
          }
          else if (serial == Dig.Serial)
          {
            Dig.RevealSite();
          }
        });

        return;
      }

      if (Gadgets.CompassReady)
      {
        Gadgets.CompassReady = false;
        if (GetLocalPlayer() == AdventurerState.Owner)
        {
          PingMinimap(tx, ty, 8f);
        }

        Tell.NoteBrann("The Lucky Compass points straight at it (see the minimap).");
        return;
      }

      var exactDeg = Atan2(dy, dx) * 57.29578f;
      var err = MaxErrorDegrees(band);
      var jitter = GetRandomReal(-err, err);
      var shownDeg = exactDeg + jitter;
      var dirName = CompassName(shownDeg);

      var lightLabel = band == BandGreen ? "|cff40ff40GREEN|r (close)"
        : band == BandYellow ? "|cffffcc00YELLOW|r (medium)"
        : "|cffff4040RED|r (far)";

      // Place visual survey beam 180 units ahead in the indicated direction (visible only to Brann)
      var rad = shownDeg * 0.01745329f;
      var px = hx + 180f * Cos(rad);
      var py = hy + 180f * Sin(rad);
      var path = GetLocalPlayer() == AdventurerState.Owner
        ? "Abilities\\Spells\\Human\\Flare\\FlareTarget.mdl"
        : "";
      var marker = AddSpecialEffect(path, px, py);
      AdventurerUtil.After(4f, "brann survey fx", () => DestroyEffect(marker));

      Tell.NoteBrann("Survey: " + lightLabel + " -- tripod points " + dirName + ".");
    }

    internal static string CompassName(float deg)
    {
      var a = deg;
      while (a < 0f)
      {
        a += 360f;
      }

      while (a >= 360f)
      {
        a -= 360f;
      }

      if (a < 22.5f || a >= 337.5f) return "East";
      if (a < 67.5f) return "Northeast";
      if (a < 112.5f) return "North";
      if (a < 157.5f) return "Northwest";
      if (a < 202.5f) return "West";
      if (a < 247.5f) return "Southwest";
      if (a < 292.5f) return "South";
      return "Southeast";
    }
  }
}
