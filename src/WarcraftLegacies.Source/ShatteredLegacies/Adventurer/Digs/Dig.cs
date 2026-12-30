using System.Collections.Generic;
using MacroTools.ControlPoints;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs
{
  // 0.89.2 (Section 6, C1-C16, B1-B3): complete Dig site system.
  // - Walkable same-land search point + 12-light search ring (radius 800) + passive glitter within 300 (600 Kaldorei).
  // - 80% same land / 20% overseas (3 Favor), skips sites within 2500 of hunter CPs, skips last 3 sites & last type.
  // - Dual-theme sites count for the theme with fewer relics; contract digs pause & restore personal digs.
  // - 6 reworked site types: Broken Statue (always 1st dig), Sleeping Guardian (asleep 400 away, 1 pip), Haunted Camp
  //   (0/120/240 deg, 15 s / 10 s Beacon inside 300), Two Crystals (1400 apart, never drawn without W), Rune Path
  //   (<=80 offset, faint/bright/Beacon numbers), Trapped Corridor (1 s pre-glow, hits mounted too).
  internal static class Dig
  {
    internal const int TypeRunePath = 0;
    internal const int TypeSleepingGuardian = 1;
    internal const int TypeBrokenStatue = 2;
    internal const int TypeTwoCrystals = 3;
    internal const int TypeTrappedCorridor = 4;
    internal const int TypeHauntedCamp = 5;
    private const int SiteTypeCount = 6;

    private const string LightFx = "Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl";
    private const string BrightFx = "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl";
    private const string GlowFx = "Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl";
    private const string FlameFx = "Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl";
    private static bool _enteredRingHinted;

    internal static bool HasActive;
    internal static bool SiteRevealed;
    internal static bool IsContractDig;
    internal static bool IsOverseas;
    internal static int ThemeIndex;
    internal static int SiteIndex;
    internal static int AnchorIndex;
    internal static int SiteType;
    internal static float AnchorX;
    internal static float AnchorY;
    internal static int Serial;
    internal static float SearchX;
    internal static float SearchY;

    // Paused personal dig while a contract dig preempts it (B1)
    private static bool _hasSavedPersonal;
    private static int _savedSiteIndex;
    private static int _savedThemeIndex;
    private static int _savedSiteType;
    private static int _savedAnchorIndex;
    private static bool _savedOverseas;
    private static bool _savedRevealed;
    private static List<int> _recentSites = new();
    private static bool _firstDigUsed;

    // Active site puzzle state
    private static int _stepProgress;
    private static float _campSeconds;
    private static float _guardianWakeAt;
    private static float _crystalLitUntil;
    private static int _litCrystal = -1;
    private static float _glitterCooldown;
    private static float[] _nodeX = new float[5];
    private static float[] _nodeY = new float[5];
    private static bool[] _nodeDone = new bool[5];
    private static effect[] _nodeFx = new effect[5];
    private static List<effect> _ringFx = new();
    private static List<unit> _spawns = new();
    private static unit _guardian;
    private static bool _guardianBarActive;
    private static bool _flameWarning;
    private static float _flameTimer;
    private static int _flameParity;
    private static AiRepeat _tickTask;

    internal static int FavorReward => IsOverseas ? 3 : AdventurerConfig.DigFavor;

    internal static void Setup()
    {
      if (_tickTask != null)
      {
        return;
      }

      _tickTask = AiApi.Every("brann dig tick", 0.5f, Tick);
    }

    internal static void StopTask()
    {
      CancelActive();
      _hasSavedPersonal = false;
      _tickTask?.Stop();
      _tickTask = null;
    }

    internal static int ChooseAnchorIndex(int siteIndex, bool[] anchorValid, int roll)
    {
      var validCount = 0;
      for (var i = 0; i < Anchors.AnchorsPerSite; i++)
      {
        if (anchorValid == null || anchorValid[i])
        {
          validCount++;
        }
      }

      if (validCount == 0)
      {
        return -1;
      }

      var pick = (roll < 0 ? -roll : roll) % validCount;
      var seen = 0;
      for (var i = 0; i < Anchors.AnchorsPerSite; i++)
      {
        if (anchorValid == null || anchorValid[i])
        {
          if (seen == pick) return i;
          seen++;
        }
      }

      return 0;
    }

    internal static int ChooseNextSiteType(int lastType, int roll)
    {
      // Section 6: Broken Statue is always the first dig of a game
      if (!_firstDigUsed && AdventurerState.DigsCompleted == 0)
      {
        return TypeBrokenStatue;
      }

      var hasBeacon = AdventurerState.Hero != null
                      && (GetUnitAbilityLevel(AdventurerState.Hero, AdventurerConfig.BeaconAbilId) > 0
                          || GetUnitAbilityLevel(AdventurerState.Hero, AdventurerConfig.SatchelAbilId) > 0);
      var t = (roll < 0 ? -roll : roll) % SiteTypeCount;
      for (var tries = 0; tries < SiteTypeCount; tries++)
      {
        var cand = (t + tries) % SiteTypeCount;
        if (cand == lastType) continue;
        if (cand == TypeTwoCrystals && !hasBeacon) continue; // B3: never draw Two Crystals without W
        return cand;
      }

      return TypeBrokenStatue;
    }

    // C15: for dual-theme sites, pick the theme of which Brann has fewer relics
    internal static int ThemeForSite(int siteIndex)
    {
      var bestTheme = 0;
      var bestCount = 999999;
      var found = false;
      for (var t = 0; t < Anchors.ThemeCount; t++)
      {
        for (var k = 0; k < 5; k++)
        {
          if (Anchors.ThemeSites[t * 5 + k] == siteIndex)
          {
            var cnt = Relics.Counts[t];
            if (!found || cnt < bestCount)
            {
              found = true;
              bestCount = cnt;
              bestTheme = t;
            }

            break;
          }
        }
      }

      return bestTheme;
    }

    internal static bool StartNextDig()
    {
      if (JournalJ1.WantsLochModan)
      {
        return StartDigBySiteName("Loch Modan");
      }

      if (JournalStop2.WantsKalimdorDig && AdventurerUtil.IsAlive(AdventurerState.Hero)
          && GetUnitX(AdventurerState.Hero) < -5000f)
      {
        return StartKalimdorDig();
      }

      var hero = AdventurerUtil.ActiveUnit();
      var heroLand = AdventurerUtil.IsAlive(hero) ? AiApi.Landmass(GetUnitX(hero), GetUnitY(hero)) : -99;
      var wantSameLand = GetRandomInt(1, 100) <= 80; // B2: 80% same land, 20% overseas

      var sameLand = new List<int>();
      var overseas = new List<int>();
      for (var s = 0; s < Anchors.SiteCount; s++)
      {
        if (!IsSiteEligible(s))
        {
          continue;
        }

        var sx = Anchors.AnchorX[s * Anchors.AnchorsPerSite];
        var sy = Anchors.AnchorY[s * Anchors.AnchorsPerSite];
        if (heroLand != -99 && AiApi.Landmass(sx, sy) == heroLand)
        {
          sameLand.Add(s);
        }
        else
        {
          overseas.Add(s);
        }
      }

      var pool = wantSameLand && sameLand.Count > 0 ? sameLand
        : (!wantSameLand && overseas.Count > 0 ? overseas
        : (sameLand.Count > 0 ? sameLand : overseas));
      if (pool.Count == 0)
      {
        // Relax recent-3 filter if every site is filtered out
        var fallback = GetRandomInt(0, Anchors.SiteCount - 1);
        return StartDigAt(ThemeForSite(fallback), fallback, false);
      }

      var site = pool[GetRandomInt(0, pool.Count - 1)];
      return StartDigAt(ThemeForSite(site), site, false);
    }

    // B1: Contract dig always goes first; personal dig pauses and resumes at the same place afterward
    internal static bool StartContractDig(string siteName)
    {
      var site = Anchors.FindSite(siteName);
      if (site < 0)
      {
        return false;
      }

      if (HasActive && !IsContractDig)
      {
        _hasSavedPersonal = true;
        _savedSiteIndex = SiteIndex;
        _savedThemeIndex = ThemeIndex;
        _savedSiteType = SiteType;
        _savedAnchorIndex = AnchorIndex;
        _savedOverseas = IsOverseas;
        _savedRevealed = SiteRevealed;
      }

      return StartDigAt(ThemeForSite(site), site, true);
    }

    private static bool StartKalimdorDig()
    {
      var from = GetRandomInt(0, Anchors.SiteCount - 1);
      for (var i = 0; i < Anchors.SiteCount; i++)
      {
        var site = (from + i) % Anchors.SiteCount;
        if (IsSiteEligible(site) && JournalStop2.IsKalimdorSite(Anchors.SiteNames[site]))
        {
          return StartDigAt(ThemeForSite(site), site, false);
        }
      }

      return false;
    }

    internal static bool StartDigBySiteName(string siteName)
    {
      var site = Anchors.FindSite(siteName);
      if (site < 0)
      {
        return false;
      }

      return StartDigAt(ThemeForSite(site), site, false);
    }

    internal static bool StartDigAt(int themeIndex, int siteIndex, bool isContract = false, int forcedType = -1)
    {
      CancelActive();
      if (siteIndex < 0 || siteIndex >= Anchors.SiteCount)
      {
        return false;
      }

      var valid = new bool[Anchors.AnchorsPerSite];
      for (var a = 0; a < Anchors.AnchorsPerSite; a++)
      {
        var idx = siteIndex * Anchors.AnchorsPerSite + a;
        valid[a] = IsAnchorUsable(Anchors.AnchorX[idx], Anchors.AnchorY[idx]);
      }

      var anchor = ChooseAnchorIndex(siteIndex, valid, GetRandomInt(0, 999));
      if (anchor < 0) anchor = 0;

      var flat = siteIndex * Anchors.AnchorsPerSite + anchor;
      ThemeIndex = themeIndex;
      SiteIndex = siteIndex;
      AnchorIndex = anchor;
      AnchorX = Anchors.AnchorX[flat];
      AnchorY = Anchors.AnchorY[flat];
      SiteType = forcedType >= 0 ? forcedType : ChooseNextSiteType(AdventurerState.LastSiteType, GetRandomInt(0, 999));
      _firstDigUsed = true;
      IsContractDig = isContract;

      var hero = AdventurerUtil.ActiveUnit();
      IsOverseas = AdventurerUtil.IsAlive(hero)
                   && AiApi.Landmass(AnchorX, AnchorY) != AiApi.Landmass(GetUnitX(hero), GetUnitY(hero));

      AdventurerState.LastSiteIndex = siteIndex;
      AdventurerState.LastSiteType = SiteType;
      _recentSites.Add(siteIndex);
      if (_recentSites.Count > 3) _recentSites.RemoveAt(0);

      HasActive = true;
      SiteRevealed = false;
      _stepProgress = 0;
      _campSeconds = 0f;
      _litCrystal = -1;
      _crystalLitUntil = 0f;
      _enteredRingHinted = false;
      Serial++;

      // C3: walkable search point on the same landmass (up to 12 tries, else anchor itself)
      PickWalkableSearchPoint();
      SpawnSearchRing();

      var clueVariant = GetRandomInt(1, 2);
      Tell.PlayKey(AdventurerState.Owner, "clue." + Anchors.ThemeKeys[themeIndex] + "." + I2S(clueVariant));
      ReportStatus();
      PingSearchCircle();
      MapIcons.Refresh();
      LeaguePanel.Refresh();
      return true;
    }

    private static void PickWalkableSearchPoint()
    {
      var anchorLand = AiApi.Landmass(AnchorX, AnchorY);
      for (var tries = 0; tries < 12; tries++)
      {
        var angle = GetRandomReal(0f, 6.283f);
        var off = GetRandomReal(150f, 400f);
        var sx = AnchorX + off * Cos(angle);
        var sy = AnchorY + off * Sin(angle);
        if (!IsTerrainPathable(sx, sy, PATHING_TYPE_WALKABILITY) && AiApi.Landmass(sx, sy) == anchorLand)
        {
          SearchX = sx;
          SearchY = sy;
          return;
        }
      }

      SearchX = AnchorX;
      SearchY = AnchorY;
    }

    private static void SpawnSearchRing()
    {
      ClearSearchRing();
      var path = GetLocalPlayer() == AdventurerState.Owner ? LightFx : "";
      for (var i = 0; i < 12; i++)
      {
        var a = i * 0.5235988f;
        var fx = AddSpecialEffect(path, SearchX + 500f * Cos(a), SearchY + 500f * Sin(a));
        BlzSetSpecialEffectScale(fx, 1.4f);
        _ringFx.Add(fx);
      }
    }

    private static void ClearSearchRing()
    {
      for (var i = 0; i < _ringFx.Count; i++)
      {
        DestroyEffect(_ringFx[i]);
      }

      _ringFx.Clear();
    }

    internal static void PingSearchCircle()
    {
      if (HasActive && GetLocalPlayer() == AdventurerState.Owner)
      {
        PingMinimap(SiteRevealed ? AnchorX : SearchX, SiteRevealed ? AnchorY : SearchY, 6f);
      }
    }

    internal static string TypeName(int type) => type == TypeRunePath ? "Rune Path"
      : type == TypeSleepingGuardian ? "Sleeping Guardian"
      : type == TypeTwoCrystals ? "Two Crystals"
      : type == TypeTrappedCorridor ? "Trapped Corridor"
      : type == TypeHauntedCamp ? "Haunted Camp"
      : "Broken Statue";

    internal static string Describe() => Anchors.SiteNames[SiteIndex]
      + (IsOverseas ? " (overseas, 3F)" : "")
      + ": " + (SiteRevealed ? TypeName(SiteType) : "Satchel [T] -> Survey [E], then Dig [R]");

    internal static void ReportStatus()
    {
      if (!HasActive)
      {
        Tell.NoteBrann("No active dig site. Visit any League workshop to start one.");
        return;
      }

      var stage = SiteRevealed ? "active (" + TypeName(SiteType) + ")" : "use Explorer's Satchel [T] -> Survey [E], then Dig [R]";
      var ov = IsOverseas ? " [overseas: 3 Favor]" : "";
      Tell.NoteBrann("Dig Site: " + Anchors.SiteNames[SiteIndex] + " [" + Anchors.ThemeNames[ThemeIndex] + "]" + ov + " -- " + stage + ".");
    }

    internal static void RevealSite()
    {
      if (!HasActive || SiteRevealed)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      ClearSearchRing();
      SiteRevealed = true;
      _stepProgress = 0;
      _campSeconds = 0f;
      _litCrystal = -1;
      _crystalLitUntil = 0f;
      _flameWarning = false;
      _flameTimer = 0f;
      _flameParity = 0;

      var localBright = GetLocalPlayer() == AdventurerState.Owner ? BrightFx : "";
      var localFaint = GetLocalPlayer() == AdventurerState.Owner ? LightFx : "";

      if (SiteType == TypeRunePath)
      {
        // C13: 5 runes on 260 circle, each walkable within <= 80 offset (else retry angle)
        for (var i = 0; i < 5; i++)
        {
          var placed = false;
          var baseAng = i * 1.256637f;
          for (var retry = 0; retry < 8 && !placed; retry++)
          {
            var ang = baseAng + retry * 0.25f;
            var rx = AnchorX + 260f * Cos(ang);
            var ry = AnchorY + 260f * Sin(ang);
            var ox = rx;
            var oy = ry;
            if (AdventurerUtil.FindWalkable(ref rx, ref ry) && AdventurerUtil.DistSq(rx, ry, ox, oy) <= 80f * 80f)
            {
              _nodeX[i] = rx;
              _nodeY[i] = ry;
              placed = true;
            }
          }

          if (!placed)
          {
            _nodeX[i] = AnchorX + 260f * Cos(baseAng);
            _nodeY[i] = AnchorY + 260f * Sin(baseAng);
            AdventurerUtil.FindWalkable(ref _nodeX[i], ref _nodeY[i]);
          }

          _nodeDone[i] = false;
          _nodeFx[i] = AddSpecialEffect(i == 0 ? localBright : localFaint, _nodeX[i], _nodeY[i]);
        }

        Tell.NoteBrann("Rune Path uncovered! Step on the bright rune in order (1 to 5). Beacon reveals all numbers.");
      }
      else if (SiteType == TypeSleepingGuardian)
      {
        // C9: spawns 400 away, asleep, visible, scaled to Brann's level; wakes on attack or after 5 s
        var gx = AnchorX + 400f;
        var gy = AnchorY;
        AdventurerUtil.FindWalkable(ref gx, ref gy);
        _guardian = Foes.SpawnDigGuardian(gx, gy);
        if (_guardian != null) _spawns.Add(_guardian);
        _guardianBarActive = true;
        _guardianWakeAt = AdventurerState.Clock + 5f;
        Tell.NoteBrann("Sleeping Guardian spotted nearby! Break its pip with [Q] (-25% HP, 3 s stun) and defeat it.");
      }
      else if (SiteType == TypeTwoCrystals)
      {
        // C12: 1,400 apart so one Beacon never covers both
        var placed = false;
        for (var tries = 0; tries < 8 && !placed; tries++)
        {
          var a = tries * 0.785398f;
          var x0 = AnchorX + 700f * Cos(a);
          var y0 = AnchorY + 700f * Sin(a);
          var x1 = AnchorX - 700f * Cos(a);
          var y1 = AnchorY - 700f * Sin(a);
          if (AdventurerUtil.FindWalkable(ref x0, ref y0) && AdventurerUtil.FindWalkable(ref x1, ref y1)
              && AdventurerUtil.DistSq(x0, y0, x1, y1) >= 1200f * 1200f)
          {
            _nodeX[0] = x0; _nodeY[0] = y0;
            _nodeX[1] = x1; _nodeY[1] = y1;
            placed = true;
          }
        }

        if (!placed)
        {
          _nodeX[0] = AnchorX - 700f; _nodeY[0] = AnchorY;
          _nodeX[1] = AnchorX + 700f; _nodeY[1] = AnchorY;
          AdventurerUtil.FindWalkable(ref _nodeX[0], ref _nodeY[0]);
          AdventurerUtil.FindWalkable(ref _nodeX[1], ref _nodeY[1]);
        }

        _nodeDone[0] = false;
        _nodeDone[1] = false;
        _nodeFx[0] = AddSpecialEffect(localBright, _nodeX[0], _nodeY[0]);
        _nodeFx[1] = AddSpecialEffect(localBright, _nodeX[1], _nodeY[1]);
        Tell.NoteBrann("Two Crystals uncovered 1,400 apart! Light one with your Beacon [W], then touch the other while it burns.");
      }
      else if (SiteType == TypeTrappedCorridor)
      {
        _nodeX[0] = AnchorX;
        _nodeY[0] = AnchorY;
        _nodeDone[0] = false;
        if (AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          var away = Atan2(AnchorY - GetUnitY(AdventurerState.Hero), AnchorX - GetUnitX(AdventurerState.Hero));
          _nodeX[0] = AnchorX + 420f * Cos(away);
          _nodeY[0] = AnchorY + 420f * Sin(away);
        }

        AdventurerUtil.FindWalkable(ref _nodeX[0], ref _nodeY[0]);
        _nodeFx[0] = AddSpecialEffect(localBright, _nodeX[0], _nodeY[0]);
        Tell.NoteBrann("Trapped Corridor uncovered! Watch for the 1 s flame glow and touch the chest.");
      }
      else if (SiteType == TypeHauntedCamp)
      {
        // C11: 3 guards at 0, 120, 240 degrees; hold 15 s (10 s with Beacon) inside 300 circle
        for (var i = 0; i < 3; i++)
        {
          var ang = i * 2.094395f;
          var g = Foes.SpawnGuard(AnchorX + 260f * Cos(ang), AnchorY + 260f * Sin(ang), false, false, 0);
          if (g != null) _spawns.Add(g);
        }

        Tell.NoteBrann("Haunted Camp uncovered! Stay inside the camp (300) for 15 s (10 s with Beacon).");
      }
      else
      {
        // Broken Statue: 3 pieces at 400 radius, 1 weak guard (half HP) each
        for (var i = 0; i < 3; i++)
        {
          var ang = i * 2.094395f;
          _nodeX[i] = AnchorX + 400f * Cos(ang);
          _nodeY[i] = AnchorY + 400f * Sin(ang);
          AdventurerUtil.FindWalkable(ref _nodeX[i], ref _nodeY[i]);
          _nodeDone[i] = false;
          _nodeFx[i] = AddSpecialEffect(localBright, _nodeX[i], _nodeY[i]);
          var g = Foes.SpawnGuard(_nodeX[i], _nodeY[i], true, false, 0);
          if (g != null) _spawns.Add(g);
        }

        Tell.NoteBrann("Broken Statue found! Touch all 3 statue pieces around the clearing.");
      }

      MapIcons.Refresh();
      LeaguePanel.Refresh();
    }

    internal static void OnBreakPip(unit target)
    {
      if (!HasActive || !SiteRevealed || SiteType != TypeSleepingGuardian || target == null || target != _guardian)
      {
        return;
      }

      if (!_guardianBarActive)
      {
        return;
      }

      _guardianBarActive = false;
      var maxHp = GetUnitState(target, UNIT_STATE_MAX_LIFE);
      var hp = GetUnitState(target, UNIT_STATE_LIFE) - maxHp * 0.25f;
      SetUnitState(target, UNIT_STATE_LIFE, hp > 1f ? hp : 1f);
      // 3 s stun on Sleeping Guardian break
      PauseUnit(target, true);
      AdventurerUtil.After(3f, "dig guardian stun", () =>
      {
        if (AdventurerUtil.IsAlive(target)) PauseUnit(target, false);
      });
      Cue.PlayNear(Cue.BarBreak, GetUnitX(target), GetUnitY(target));
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Thunderclap\\ThunderClapCaster.mdl",
        GetUnitX(target), GetUnitY(target)));
      Tell.NoteBrann("Break Bar shattered! The Sleeping Guardian loses 25% HP and is stunned for 3 s.");
    }

    internal static void CancelActive()
    {
      HasActive = false;
      SiteRevealed = false;
      IsContractDig = false;
      _guardian = null;
      _guardianBarActive = false;
      ClearSearchRing();
      for (var i = 0; i < 5; i++)
      {
        if (_nodeFx[i] != null)
        {
          DestroyEffect(_nodeFx[i]);
          _nodeFx[i] = null;
        }

        _nodeDone[i] = false;
      }

      AdventurerUtil.SendAway(_spawns);
      MapIcons.Refresh();
    }

    private static void Tick()
    {
      if (!HasActive || !AdventurerState.IsHuman)
      {
        return;
      }

      var hero = AdventurerUtil.ActiveUnit();
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);

      // 0.89.5: Explicit campaign prompt on entering the golden dig circle + bright "DIG HERE! (T -> R)" pillar within 350 (600 with Kaldorei)
      if (!SiteRevealed)
      {
        if (!_enteredRingHinted && AdventurerUtil.DistSq(hx, hy, SearchX, SearchY) <= 550f * 550f)
        {
          _enteredRingHinted = true;
          AdventurerUtil.FloatText(hx, hy, "Inside Dig Zone! Press [T] Satchel -> [E] Survey", 255, 220, 80, 2.8f);
        }

        var gr = Relics.GlitterRange();
        if (gr < 350f) gr = 350f;
        if (AdventurerUtil.DistSq(hx, hy, AnchorX, AnchorY) <= gr * gr && AdventurerState.Clock >= _glitterCooldown)
        {
          _glitterCooldown = AdventurerState.Clock + 2.5f;
          var path = GetLocalPlayer() == AdventurerState.Owner ? BrightFx : "";
          var fx = AddSpecialEffect(path, AnchorX, AnchorY);
          BlzSetSpecialEffectScale(fx, 1.9f);
          AdventurerUtil.After(2.0f, "dig glitter", () => DestroyEffect(fx));
          AdventurerUtil.FloatText(AnchorX, AnchorY, "DIG HERE! (Satchel T -> R)", 255, 230, 80, 2.0f);
        }

        return;
      }

      if (SiteType == TypeRunePath)
      {
        TickRunePath(hx, hy);
      }
      else if (SiteType == TypeSleepingGuardian)
      {
        if (_guardian != null && AdventurerUtil.IsAlive(_guardian) && AdventurerState.Clock >= _guardianWakeAt)
        {
          UnitWakeUp(_guardian);
        }

        if (_guardian == null || !AdventurerUtil.IsAlive(_guardian))
        {
          CompleteDig();
        }
      }
      else if (SiteType == TypeTwoCrystals)
      {
        TickTwoCrystals(hx, hy);
      }
      else if (SiteType == TypeTrappedCorridor)
      {
        TickFlames(hero, hx, hy);
        if (AdventurerUtil.DistSq(hx, hy, _nodeX[0], _nodeY[0]) <= 120f * 120f)
        {
          CompleteDig();
        }
      }
      else if (SiteType == TypeHauntedCamp)
      {
        TickHauntedCamp(hero, hx, hy);
      }
      else
      {
        // Broken Statue: touch all 3 pieces
        var doneCount = 0;
        for (var i = 0; i < 3; i++)
        {
          if (!_nodeDone[i] && AdventurerUtil.DistSq(hx, hy, _nodeX[i], _nodeY[i]) <= 150f * 150f)
          {
            _nodeDone[i] = true;
            if (_nodeFx[i] != null)
            {
              DestroyEffect(_nodeFx[i]);
              _nodeFx[i] = null;
            }

            Cue.Play(Cue.StepDone, AdventurerState.Owner);
          }

          if (_nodeDone[i]) doneCount++;
        }

        if (doneCount >= 3)
        {
          CompleteDig();
        }
      }
    }

    private static void TickRunePath(float hx, float hy)
    {
      // Beacon reveals numbers on all remaining runes
      if (_stepProgress < 5 && BrannSpells.IsInBeaconLight(AnchorX, AnchorY) && R2I(AdventurerState.Clock * 2f) % 6 == 0)
      {
        for (var i = _stepProgress; i < 5; i++)
        {
          AdventurerUtil.FloatText(_nodeX[i], _nodeY[i], I2S(i + 1), 120, 220, 255, 2.5f);
        }
      }

      if (_stepProgress < 5 && AdventurerUtil.DistSq(hx, hy, _nodeX[_stepProgress], _nodeY[_stepProgress]) <= 150f * 150f)
      {
        if (_nodeFx[_stepProgress] != null)
        {
          DestroyEffect(_nodeFx[_stepProgress]);
          _nodeFx[_stepProgress] = null;
        }

        _nodeDone[_stepProgress] = true;
        _stepProgress++;
        Cue.Play(Cue.StepDone, AdventurerState.Owner);
        if (_stepProgress >= 5)
        {
          CompleteDig();
        }
        else
        {
          // Brighten the next rune
          if (_nodeFx[_stepProgress] != null) DestroyEffect(_nodeFx[_stepProgress]);
          var localBright = GetLocalPlayer() == AdventurerState.Owner ? BrightFx : "";
          _nodeFx[_stepProgress] = AddSpecialEffect(localBright, _nodeX[_stepProgress], _nodeY[_stepProgress]);
          AdventurerUtil.FloatText(_nodeX[_stepProgress], _nodeY[_stepProgress],
            I2S(_stepProgress + 1) + " of 5", 255, 230, 80);
        }
      }
    }

    private static void TickTwoCrystals(float hx, float hy)
    {
      for (var i = 0; i < 2; i++)
      {
        if (BrannSpells.IsInBeaconLight(_nodeX[i], _nodeY[i]))
        {
          _litCrystal = i;
          _crystalLitUntil = AdventurerState.Clock + 60f;
        }
      }

      if (_litCrystal >= 0 && AdventurerState.Clock <= _crystalLitUntil)
      {
        var other = 1 - _litCrystal;
        if (AdventurerUtil.DistSq(hx, hy, _nodeX[other], _nodeY[other]) <= 150f * 150f)
        {
          CompleteDig();
        }
      }
    }

    private static void TickHauntedCamp(unit hero, float hx, float hy)
    {
      if (AdventurerUtil.DistSq(hx, hy, AnchorX, AnchorY) <= 300f * 300f)
      {
        var needed = BrannSpells.IsInBeaconLight(hx, hy) ? 10f : 15f;
        _campSeconds += 0.5f;
        if (R2I(_campSeconds * 2f) % 2 == 0)
        {
          var left = R2I(needed - _campSeconds + 0.5f);
          if (left > 0)
          {
            AdventurerUtil.FloatText(hx, hy, "Hold: " + I2S(left) + " s", 255, 210, 80, 1.0f);
          }
        }

        if (_campSeconds >= needed)
        {
          CompleteDig();
        }
      }
    }

    private static void TickFlames(unit hero, float hx, float hy)
    {
      // C14: 1 s warning glow BEFORE each flame burst; hits mounted Brann too (ActiveUnit)
      _flameTimer += 0.5f;
      if (!_flameWarning && _flameTimer >= 1.0f)
      {
        _flameWarning = true;
        _flameTimer = 0f;
        for (var i = _flameParity; i < 6; i += 2)
        {
          var a = i * 1.047197f;
          var fx = AddSpecialEffect(GlowFx, AnchorX + 240f * Cos(a), AnchorY + 240f * Sin(a));
          AdventurerUtil.After(1.0f, "dig flame warn", () => DestroyEffect(fx));
        }

        return;
      }

      if (_flameWarning && _flameTimer >= 1.0f)
      {
        _flameWarning = false;
        _flameTimer = 0f;
        var hit = false;
        for (var i = _flameParity; i < 6; i += 2)
        {
          var a = i * 1.047197f;
          var fxX = AnchorX + 240f * Cos(a);
          var fxY = AnchorY + 240f * Sin(a);
          DestroyEffect(AddSpecialEffect(FlameFx, fxX, fxY));
          if (!hit && AdventurerUtil.DistSq(hx, hy, fxX, fxY) <= 120f * 120f)
          {
            hit = true;
            var dmg = GetUnitState(hero, UNIT_STATE_MAX_LIFE) * 0.12f * Relics.TrapAndBossFactor() * BrannTalents.BossTelegraphTakenFactor();
            var life = GetUnitState(hero, UNIT_STATE_LIFE) - dmg;
            SetUnitState(hero, UNIT_STATE_LIFE, life > 1f ? life : 1f);
            SaddleUp.OnHeroDamaged(dmg);
          }
        }

        _flameParity = 1 - _flameParity;
      }
    }

    private static void CompleteDig()
    {
      var siteName = Anchors.SiteNames[SiteIndex];
      var theme = ThemeIndex;
      var favor = FavorReward;
      var wasContract = IsContractDig;
      var rx = AnchorX;
      var ry = AnchorY;

      // C10: rewards & relic sound happen immediately FIRST, then 3 s floating relic + SendAway living guards
      AdventurerState.DigsCompleted++;
      Cue.Play(Cue.Relic, AdventurerState.Owner);
      Favor.Add(favor, "Dig at " + siteName);
      var hero = AdventurerState.Hero;
      var digXp = R2I(AdventurerConfig.DigXp * BrannTalents.DigXpMult());
      if (AdventurerUtil.IsAlive(hero))
      {
        AddHeroXP(hero, digXp, true);
      }

      Relics.Award(theme);
      var bonusChance = BrannTalents.DigBonusRelicChancePct();
      var gotExtra = bonusChance > 0 && GetRandomInt(1, 100) <= bonusChance;
      if (gotExtra)
      {
        Relics.Award(theme);
      }

      var countInTheme = Relics.Counts[theme];
      var label = Anchors.ThemeNames[theme] + " Relic (" + I2S(countInTheme) + " of " + I2S(Relics.PiecesPerCollection) + ")"
                  + (gotExtra ? " +Bonus Relic!" : "");
      AdventurerUtil.FloatText(rx, ry, label, 255, 220, 90, 3.0f);
      var relicFx = AddSpecialEffect(BrightFx, rx, ry);
      AdventurerUtil.After(3.0f, "dig relic visual", () => DestroyEffect(relicFx));

      CancelActive(); // sends living guards fleeing for 5 s; dead stay as corpses
      JournalJ1.NoteDigCompleted(siteName);
      JournalStop2.NoteKalimdorDig(siteName);
      ContractEngine.NotifyDigCompleted(siteName);
      Tell.NoteBrann("Dig complete at " + siteName + "! +" + I2S(digXp) + " XP, +"
                     + I2S(favor) + " Favor, " + label + ".");

      // B1: restore paused personal dig if a contract dig preempted it
      if (wasContract && _hasSavedPersonal && !HasActive)
      {
        _hasSavedPersonal = false;
        RestoreSavedPersonalDig();
      }

      MapIcons.Refresh();
      LeaguePanel.Refresh();
    }

    internal static void CancelContractDig()
    {
      if (HasActive && IsContractDig)
      {
        CancelActive();
      }

      if (_hasSavedPersonal && !HasActive)
      {
        _hasSavedPersonal = false;
        RestoreSavedPersonalDig();
      }
    }

    private static void RestoreSavedPersonalDig()
    {
      SiteIndex = _savedSiteIndex;
      ThemeIndex = _savedThemeIndex;
      SiteType = _savedSiteType;
      AnchorIndex = _savedAnchorIndex;
      var flat = SiteIndex * Anchors.AnchorsPerSite + AnchorIndex;
      AnchorX = Anchors.AnchorX[flat];
      AnchorY = Anchors.AnchorY[flat];
      IsOverseas = _savedOverseas;
      IsContractDig = false;
      HasActive = true;
      SiteRevealed = false;
      Serial++;
      PickWalkableSearchPoint();
      SpawnSearchRing();
      if (_savedRevealed)
      {
        RevealSite();
      }

      Tell.NoteBrann("Resumed your paused dig at " + Anchors.SiteNames[SiteIndex] + ".");
    }

    private static bool IsSiteEligible(int siteIndex)
    {
      if (_recentSites.Contains(siteIndex))
      {
        return false;
      }

      var name = Anchors.SiteNames[siteIndex];
      if (name == "Uldum" && !UldumVeil.IsOpen)
      {
        return false;
      }

      var sx = Anchors.AnchorX[siteIndex * Anchors.AnchorsPerSite];
      var sy = Anchors.AnchorY[siteIndex * Anchors.AnchorsPerSite];

      // B2: never pick a site within 2,500 of a CP held by somebody who hunts Brann
      var cps = ControlPointManager.Instance.GetAllControlPoints();
      for (var i = 0; i < cps.Count; i++)
      {
        var cp = cps[i];
        if (cp?.Unit == null) continue;
        if (Diplomacy.Hunts(cp.Owner)
            && AdventurerUtil.DistSq(sx, sy, GetUnitX(cp.Unit), GetUnitY(cp.Unit)) <= 2500f * 2500f)
        {
          return false;
        }
      }

      return true;
    }

    private static bool IsAnchorUsable(float x, float y)
    {
      if (IsTerrainPathable(x, y, PATHING_TYPE_WALKABILITY))
      {
        return false;
      }

      var blocked = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, 300f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (AdventurerUtil.IsAlive(u) && IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          blocked = true;
        }
      }

      DestroyGroup(g);
      return !blocked;
    }

    // Read-only coordinate helpers for brann_sim walkability checks
    internal static float NodeX(int i) => _nodeX[i];
    internal static float NodeY(int i) => _nodeY[i];
    internal static void ResetForTest()
    {
      CancelActive();
      _hasSavedPersonal = false;
      _recentSites.Clear();
      _firstDigUsed = false;
    }
  }
}
