using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs
{
  // 0.89.2 (Section 6, C5-C8, B4): D -- Survey.
  // - Works while mounted (only digging dismounts, without the 8 s pause).
  // - Cooldown 3 s; error angles tightened to 45 / 20 / 5 deg; 4-light line ahead for 6 s.
  // - Overhead floating answer ("Far", "Warmer", "Hot", "Here!") + click sounds.
  // - Digging: 3 s (1 s with Relic Claw) with overhead bar; walking > 100 away cancels ("Stopped digging"); hits do not.
  // - With an open site, points straight to the site anchor (C8); targets nearer of Dig and Odd Job (B4).
  internal static class Survey
  {
    internal const int BandRed = 0;
    internal const int BandYellow = 1;
    internal const int BandGreen = 2;
    internal const int BandDig = 3;

    private static bool _digging;
    private static float _digElapsed;
    private static float _digDuration;
    private static float _digStartX;
    private static float _digStartY;
    private static int _digSerial;
    private static bool _digIsOddJob;
    private static effect _digFx;
    private static AiRepeat _digTask;

    internal static int ClassifyDistance(float dist)
    {
      if (dist <= 220f) return BandDig;
      if (dist <= 650f) return BandGreen;
      if (dist <= 1500f) return BandYellow;
      return BandRed;
    }

    internal static float MaxErrorDegrees(int band)
    {
      if (band == BandRed) return 45f;
      if (band == BandYellow) return 20f;
      if (band == BandGreen) return 5f;
      return 0f;
    }

    internal static void Cast(unit hero)
    {
      if (hero == null || hero != AdventurerState.Hero || _digging)
      {
        return;
      }

      // 0.89.5: During Bird Hunt contracts, Survey flashes the target bird briefly if within 1000 range
      if (Contracts.BirdHuntContract.OnSurveyPulse(hero))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var hasTarget = false;
      var tx = 0f;
      var ty = 0f;
      var isOddJob = false;
      var openSitePointer = false;

      // B4 & C8: nearer of active Dig (even if already revealed -> points to site!) and Odd Job stone
      var hasDig = Dig.HasActive;
      var hasOdd = OddJobs.HasActive;
      if (hasDig && hasOdd)
      {
        var dDig = AdventurerUtil.DistSq(hx, hy, Dig.AnchorX, Dig.AnchorY);
        var dOdd = AdventurerUtil.DistSq(hx, hy, OddJobs.TargetX, OddJobs.TargetY);
        if (dOdd < dDig)
        {
          hasTarget = true;
          tx = OddJobs.TargetX;
          ty = OddJobs.TargetY;
          isOddJob = true;
        }
        else
        {
          hasTarget = true;
          tx = Dig.AnchorX;
          ty = Dig.AnchorY;
          openSitePointer = Dig.SiteRevealed;
        }
      }
      else if (hasDig)
      {
        hasTarget = true;
        tx = Dig.AnchorX;
        ty = Dig.AnchorY;
        openSitePointer = Dig.SiteRevealed;
      }
      else if (hasOdd)
      {
        hasTarget = true;
        tx = OddJobs.TargetX;
        ty = OddJobs.TargetY;
        isOddJob = true;
      }
      else if (EndGame.ObelisksAndKey.CanSurveyTarget(hx, hy, out var obX, out var obY, out var isKeyTarget))
      {
        hasTarget = true;
        tx = obX;
        ty = obY;
        openSitePointer = !isKeyTarget;
      }

      if (!hasTarget)
      {
        Cue.Play(Cue.Error, AdventurerState.Owner);
        AdventurerUtil.FloatText(hx, hy, "No dig active", 255, 180, 80);
        return;
      }

      // Section 8: Relic/Titan Goggles & Master Archaeologist reduce Survey cooldown (defer past SPELL_EFFECT!)
      var cd = EquipEffects.SurveyCooldownSec();
      if (cd < 3.0f)
      {
        AdventurerUtil.Defer("brann survey cd", () =>
        {
          if (AdventurerUtil.IsAlive(hero))
          {
            BlzStartUnitAbilityCooldown(hero, AdventurerConfig.SurveyAbilId, cd);
          }
        });
      }

      var dx = tx - hx;
      var dy = ty - hy;
      var dist = SquareRoot(dx * dx + dy * dy);
      var band = openSitePointer ? BandGreen : ClassifyDistance(dist);

      if (!openSitePointer && band == BandDig)
      {
        StartDigChannel(hero, tx, ty, isOddJob);
        return;
      }

      if (Gadgets.CompassReady)
      {
        Gadgets.CompassReady = false;
        if (GetLocalPlayer() == AdventurerState.Owner)
        {
          PingMinimap(tx, ty, 8f);
        }

        AdventurerUtil.FloatText(hx, hy, "Compass: exact spot!", 120, 255, 160);
        return;
      }

      var exactDeg = Atan2(dy, dx) * 57.29578f;
      var err = openSitePointer ? 0f : MaxErrorDegrees(band);
      var shownDeg = exactDeg + (err > 0f ? GetRandomReal(-err, err) : 0f);
      var rad = shownDeg * 0.01745329f;

      // Section 6: line of 4 golden compass lights in the indicated direction for 6 s (local to Brann, no Flare beams)
      var path = GetLocalPlayer() == AdventurerState.Owner
        ? "Abilities\\Spells\\Items\\AIma\\AImaTarget.mdl"
        : "";
      for (var k = 1; k <= 4; k++)
      {
        var fx = AddSpecialEffect(path, hx + (k * 120f) * Cos(rad), hy + (k * 120f) * Sin(rad));
        AdventurerUtil.After(6f, "brann survey line", () => DestroyEffect(fx));
      }

      if (openSitePointer)
      {
        Cue.Play(Cue.SurveyHot, AdventurerState.Owner);
        AdventurerUtil.FloatText(hx, hy, "Site -> " + CompassName(shownDeg), 80, 240, 80);
        return;
      }

      var dirText = CompassName(shownDeg);
      var approx = I2S(R2I((dist + 25f) / 50f) * 50);
      if (band == BandGreen)
      {
        Cue.Play(Cue.SurveyHot, AdventurerState.Owner);
        AdventurerUtil.FloatText(hx, hy, "Hot - " + dirText + " (~" + approx + ")", 80, 240, 80, 2.2f);
      }
      else if (band == BandYellow)
      {
        Cue.Play(Cue.SurveyWarm, AdventurerState.Owner);
        AdventurerUtil.FloatText(hx, hy, "Warmer - " + dirText + " (~" + approx + ")", 255, 220, 60, 2.2f);
      }
      else
      {
        Cue.Play(Cue.SurveyFar, AdventurerState.Owner);
        AdventurerUtil.FloatText(hx, hy, "Far - " + dirText + " (~" + approx + ")", 255, 110, 80, 2.2f);
      }
    }

    internal static void TryDigHere(unit hero)
    {
      if (hero == null || hero != AdventurerState.Hero || _digging)
      {
        return;
      }

      // 0.89.5: During Bird Hunt contracts, Survey flashes the target bird briefly if within 1000 range
      if (Contracts.BirdHuntContract.OnSurveyPulse(hero))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var hasTarget = false;
      var tx = 0f;
      var ty = 0f;
      var isOddJob = false;

      var hasDig = Dig.HasActive && !Dig.SiteRevealed;
      var hasOdd = OddJobs.HasActive;
      if (hasDig && hasOdd)
      {
        if (AdventurerUtil.DistSq(hx, hy, OddJobs.TargetX, OddJobs.TargetY)
            < AdventurerUtil.DistSq(hx, hy, Dig.AnchorX, Dig.AnchorY))
        {
          hasTarget = true; tx = OddJobs.TargetX; ty = OddJobs.TargetY; isOddJob = true;
        }
        else
        {
          hasTarget = true; tx = Dig.AnchorX; ty = Dig.AnchorY;
        }
      }
      else if (hasDig)
      {
        hasTarget = true; tx = Dig.AnchorX; ty = Dig.AnchorY;
      }
      else if (hasOdd)
      {
        hasTarget = true; tx = OddJobs.TargetX; ty = OddJobs.TargetY; isOddJob = true;
      }

      if (!hasTarget)
      {
        if (EndGame.ObelisksAndKey.CanDigKeyNow())
        {
          EndGame.ObelisksAndKey.DigForKeyNow();
          return;
        }

        Cue.Play(Cue.Error, AdventurerState.Owner);
        AdventurerUtil.FloatText(hx, hy, Dig.HasActive && Dig.SiteRevealed ? "Site already uncovered" : "No dig active", 255, 180, 80);
        return;
      }

      // If Mimiron's Key is ready to dig AND Brann is standing right on the Key spot, prioritize Key dig!
      if (EndGame.ObelisksAndKey.CanDigKeyNow()
          && AdventurerUtil.DistSq(hx, hy, EndGame.ObelisksAndKey.KeyX, EndGame.ObelisksAndKey.KeyY) <= 350f * 350f)
      {
        EndGame.ObelisksAndKey.DigForKeyNow();
        return;
      }

      var dist = SquareRoot(AdventurerUtil.DistSq(hx, hy, tx, ty));
      if (dist <= 220f * Waystations.DigRadiusFactor())
      {
        StartDigChannel(hero, tx, ty, isOddJob);
        return;
      }

      var dirHint = CompassName(Atan2(ty - hy, tx - hx) * 57.29578f);
      Cue.Play(Cue.Error, AdventurerState.Owner);
      AdventurerUtil.FloatText(hx, hy, "Move " + dirHint + " (~" + I2S(R2I(dist)) + " away) -- use Satchel [T] -> Survey [E]", 255, 200, 80, 2.2f);
    }

    private static void StartDigChannel(unit hero, float tx, float ty, bool isOddJob)
    {
      // C6: only the digging itself dismounts, without the 8 s pause
      SaddleUp.DismountWithoutCooldown();
      Cue.Play(Cue.SurveyHere, AdventurerState.Owner);
      AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Here!", 255, 255, 255);

      _digging = true;
      _digElapsed = 0f;
      _digDuration = EquipEffects.DigDurationSec(); // 3 s base, 1 s with Relic/Titan Excavator's Claw
      _digStartX = GetUnitX(hero);
      _digStartY = GetUnitY(hero);
      _digSerial = Dig.Serial;
      _digIsOddJob = isOddJob;
      IssueImmediateOrder(hero, "stop");
      BrannAnim.StartChannel(hero, "dig");
      _digFx = AddSpecialEffect("Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl", tx, ty);

      _digTask?.Stop();
      _digTask = AiApi.Every("brann dig channel", 0.5f, TickDigChannel);
    }

    private static void TickDigChannel()
    {
      var hero = AdventurerState.Hero;
      if (!_digging || !AdventurerUtil.IsAlive(hero))
      {
        StopDigChannel(false);
        return;
      }

      // C7: walking > 100 away stops digging with "Stopped digging"; being hit does NOT stop it
      if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), _digStartX, _digStartY) > 100f * 100f)
      {
        AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Stopped digging", 255, 140, 80);
        StopDigChannel(false);
        return;
      }

      _digElapsed += 0.5f;
      var rem = _digDuration - _digElapsed;
      if (rem > 0.05f)
      {
        AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero), "Digging " + I2S(R2I(rem + 0.5f)) + " s", 255, 230, 120, 0.7f);
        return;
      }

      StopDigChannel(true);
    }

    private static void StopDigChannel(bool completed)
    {
      _digging = false;
      _digTask?.Stop();
      _digTask = null;
      BrannAnim.StopChannel("dig");
      if (_digFx != null)
      {
        DestroyEffect(_digFx);
        _digFx = null;
      }

      if (!completed)
      {
        return;
      }

      if (_digIsOddJob)
      {
        OddJobs.OnStoneSurveyed();
      }
      else if (_digSerial == Dig.Serial)
      {
        Dig.RevealSite();
      }
    }

    internal static string CompassName(float deg)
    {
      var a = deg;
      while (a < 0f) a += 360f;
      while (a >= 360f) a -= 360f;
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
