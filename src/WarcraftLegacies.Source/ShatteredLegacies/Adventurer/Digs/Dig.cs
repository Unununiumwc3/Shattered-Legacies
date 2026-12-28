using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs
{
  // 0.89.0: Dig sites & 3 Stop 1 site types:
  //   0 = Rune path (5 hidden runes revealed in Beacon light, step in order 1..5)
  //   1 = Sleeping guardian (nZjk with 1-pip Break Bar)
  //   2 = Broken statue (3 guarded pieces around the anchor)
  // Selection follows the 5 rules of B 12.2: walkable & clear of structures within 300, never same site or type twice.
  internal static class Dig
  {
    internal const int TypeRunePath = 0;
    internal const int TypeSleepingGuardian = 1;
    internal const int TypeBrokenStatue = 2;
    internal const int TypeTwoCrystals = 3;
    internal const int TypeTrappedCorridor = 4;
    internal const int TypeHauntedCamp = 5;
    private const int SiteTypeCount = 6;

    internal static bool HasActive;
    internal static bool SiteRevealed;
    internal static int ThemeIndex;
    internal static int SiteIndex;
    internal static int AnchorIndex;
    internal static int SiteType;
    internal static float AnchorX;
    internal static float AnchorY;

    // Active site puzzle state
    private static int _stepProgress;
    private static float[] _nodeX = new float[5];
    private static float[] _nodeY = new float[5];
    private static bool[] _nodeDone = new bool[5];
    private static effect[] _nodeFx = new effect[5];
    private static List<unit> _spawns = new();
    private static unit _guardian;
    private static bool _guardianBarActive;
    private static AiRepeat _tickTask;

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
      _tickTask?.Stop();
      _tickTask = null;
    }

    // Pure anchor selector helper for headless verification (checks 5 rules without repeating site or type).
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
          if (seen == pick)
          {
            return i;
          }

          seen++;
        }
      }

      return 0;
    }

    internal static int ChooseNextSiteType(int lastType, int roll)
    {
      var t = (roll < 0 ? -roll : roll) % SiteTypeCount;
      if (t == lastType)
      {
        t = (t + 1) % SiteTypeCount;
      }

      return t;
    }

    internal static bool StartNextDig()
    {
      // 0.89.1: the Journal comes first (a chapter could wait for ever for a random dig), then the map
      if (JournalJ1.WantsLochModan)
      {
        return StartDigBySiteName("Loch Modan");
      }

      if (JournalStop2.WantsKalimdorDig && AdventurerUtil.IsAlive(AdventurerState.Hero) && GetUnitX(AdventurerState.Hero) < -5000f)
      {
        return StartKalimdorDig();
      }

      // Pick a theme and one of its 5 sites (never same site twice in a row)
      var theme = GetRandomInt(0, Anchors.ThemeCount - 1);
      var pick = GetRandomInt(0, 4);
      var site = Anchors.ThemeSites[theme * 5 + pick];
      if (site == AdventurerState.LastSiteIndex)
      {
        site = Anchors.ThemeSites[theme * 5 + ((pick + 1) % 5)];
      }

      return StartDigAt(theme, site);
    }

    private static bool StartKalimdorDig()
    {
      var from = GetRandomInt(0, Anchors.SiteCount - 1);
      for (var i = 0; i < Anchors.SiteCount; i++)
      {
        var site = (from + i) % Anchors.SiteCount;
        if (site != AdventurerState.LastSiteIndex && JournalStop2.IsKalimdorSite(Anchors.SiteNames[site]))
        {
          return StartDigBySiteName(Anchors.SiteNames[site]);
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

      // Find matching theme
      var theme = 0;
      for (var t = 0; t < Anchors.ThemeCount; t++)
      {
        for (var k = 0; k < 5; k++)
        {
          if (Anchors.ThemeSites[t * 5 + k] == site)
          {
            theme = t;
            break;
          }
        }
      }

      return StartDigAt(theme, site);
    }

    internal static bool StartDigAt(int themeIndex, int siteIndex)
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
      if (anchor < 0)
      {
        anchor = 0; // fallback to first pre-checked anchor if all currently blocked
      }

      var flat = siteIndex * Anchors.AnchorsPerSite + anchor;
      ThemeIndex = themeIndex;
      SiteIndex = siteIndex;
      AnchorIndex = anchor;
      AnchorX = Anchors.AnchorX[flat];
      AnchorY = Anchors.AnchorY[flat];
      SiteType = ChooseNextSiteType(AdventurerState.LastSiteType, GetRandomInt(0, 999));
      AdventurerState.LastSiteIndex = siteIndex;
      AdventurerState.LastSiteType = SiteType;
      HasActive = true;
      SiteRevealed = false;
      _stepProgress = 0;

      // Show clue and search circle ping (~800 radius) for Brann
      var clueVariant = GetRandomInt(1, 2);
      var clueKey = "clue." + Anchors.ThemeKeys[themeIndex] + "." + I2S(clueVariant);
      Tell.PlayKey(AdventurerState.Owner, clueKey);
      ReportStatus();

      // the middle of the search circle, not the place itself: finding it is what Survey is for
      Serial++;
      var angle = GetRandomReal(0f, 6.283f);
      var off = GetRandomReal(250f, 800f);
      SearchX = AnchorX + off * Cos(angle);
      SearchY = AnchorY + off * Sin(angle);
      PingSearchCircle();
      return true;
    }

    internal static int Serial; // the number of this dig: a channel of the one before must not open it
    internal static float SearchX;
    internal static float SearchY;

    internal static void PingSearchCircle()
    {
      if (HasActive && GetLocalPlayer() == AdventurerState.Owner)
      {
        PingMinimap(SearchX, SearchY, 6f);
      }
    }

    internal static string TypeName(int type) => type == TypeRunePath ? "Rune Path"
      : type == TypeSleepingGuardian ? "Sleeping Guardian"
      : type == TypeTwoCrystals ? "Two Crystals"
      : type == TypeTrappedCorridor ? "Trapped Corridor"
      : type == TypeHauntedCamp ? "Haunted Camp"
      : "Broken Statue";

    internal static string Describe() => "|cffffcc00Dig:|r " + Anchors.SiteNames[SiteIndex] + " -- " + (SiteRevealed
      ? TypeName(SiteType) + ", the place is open"
      : "go into the circle and use Survey [D] until it is green") + ".";

    internal static void ReportStatus()
    {
      if (!HasActive)
      {
        Tell.NoteBrann("No active dig site. Visit any League workshop to start one.");
        return;
      }

      var stage = SiteRevealed ? "active (" + TypeName(SiteType) + ")" : "search with Survey [D]";
      Tell.NoteBrann("Dig Site: " + Anchors.SiteNames[SiteIndex] + " [" + Anchors.ThemeNames[ThemeIndex] + "] -- " + stage + ".");
    }

    internal static void RevealSite()
    {
      if (!HasActive || SiteRevealed)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      SiteRevealed = true;
      _stepProgress = 0;

      if (SiteType == TypeRunePath)
      {
        for (var i = 0; i < 5; i++)
        {
          var ang = i * 1.256637f;
          _nodeX[i] = AnchorX + 260f * Cos(ang);
          _nodeY[i] = AnchorY + 260f * Sin(ang);
          AdventurerUtil.FindWalkable(ref _nodeX[i], ref _nodeY[i]); // no rune in a rock
          _nodeDone[i] = false;
          _nodeFx[i] = null;
        }

        SpawnGuards(2);
        Tell.NoteBrann("Rune Path uncovered! Light an Expedition Beacon [W] to reveal the 5 runes and step on them in order.");
      }
      else if (SiteType == TypeSleepingGuardian)
      {
        _guardian = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.GuardianUnitId, AnchorX, AnchorY, 270f);
        _spawns.Add(_guardian);
        _guardianBarActive = true;
        Tell.NoteBrann("A Sleeping Guardian awakens! Use Concussive Blunderbuss [Q] to break its 1-pip Break Bar and defeat it.");
      }
      else if (SiteType == TypeTwoCrystals)
      {
        _nodeX[0] = AnchorX - 240f; _nodeY[0] = AnchorY; _nodeDone[0] = false;
        _nodeX[1] = AnchorX + 240f; _nodeY[1] = AnchorY; _nodeDone[1] = false;
        _nodeFx[0] = AddSpecialEffect("Abilities\\Spells\\NightElf\\Starfall\\StarfallTarget.mdl", _nodeX[0], _nodeY[0]);
        _nodeFx[1] = AddSpecialEffect("Abilities\\Spells\\NightElf\\Starfall\\StarfallTarget.mdl", _nodeX[1], _nodeY[1]);
        Tell.NoteBrann("Two Crystals uncovered! Place one Expedition Beacon so its light covers both crystals.");
      }
      else if (SiteType == TypeTrappedCorridor)
      {
        _nodeX[0] = AnchorX; _nodeY[0] = AnchorY; _nodeDone[0] = false;
        if (AdventurerUtil.IsAlive(AdventurerState.Hero)) // the cache lies on the other side of the flames, wherever he stands
        {
          var away = Atan2(AnchorY - GetUnitY(AdventurerState.Hero), AnchorX - GetUnitX(AdventurerState.Hero));
          _nodeX[0] = AnchorX + 420f * Cos(away);
          _nodeY[0] = AnchorY + 420f * Sin(away);
        }

        AdventurerUtil.FindWalkable(ref _nodeX[0], ref _nodeY[0]);
        _nodeFx[0] = AddSpecialEffect("Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl", _nodeX[0], _nodeY[0]);
        Tell.NoteBrann("Trapped Corridor uncovered! A ring of flames guards the relic cache: every second flame burns, then the others. Walk through where it is dark.");
      }
      else if (SiteType == TypeHauntedCamp)
      {
        SpawnGuards(3);
        Tell.NoteBrann("Haunted Camp uncovered! Hold inside your Expedition Beacon light for 20 seconds.");
      }
      else
      {
        for (var i = 0; i < 3; i++)
        {
          var ang = i * 2.094395f;
          _nodeX[i] = AnchorX + 400f * Cos(ang);
          _nodeY[i] = AnchorY + 400f * Sin(ang);
          AdventurerUtil.FindWalkable(ref _nodeX[i], ref _nodeY[i]);
          _nodeDone[i] = false;
          var path = GetLocalPlayer() == AdventurerState.Owner
            ? "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl"
            : "";
          _nodeFx[i] = AddSpecialEffect(path, _nodeX[i], _nodeY[i]);
          var g = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.StalkerUnitId, _nodeX[i], _nodeY[i], 270f);
          _spawns.Add(g);
        }

        Tell.NoteBrann("Broken Statue found! Gather all 3 glowing statue fragments around the clearing.");
      }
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
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Thunderclap\\ThunderClapCaster.mdl",
        GetUnitX(target), GetUnitY(target)));
      Tell.NoteBrann("Break Bar shattered! The Sleeping Guardian staggers.");
    }

    internal static void CancelActive()
    {
      HasActive = false;
      SiteRevealed = false;
      _guardian = null;
      _guardianBarActive = false;
      for (var i = 0; i < 5; i++)
      {
        if (_nodeFx[i] != null)
        {
          DestroyEffect(_nodeFx[i]);
          _nodeFx[i] = null;
        }

        _nodeDone[i] = false;
      }

      for (var i = 0; i < _spawns.Count; i++)
      {
        if (_spawns[i] != null && GetUnitTypeId(_spawns[i]) != 0)
        {
          RemoveUnit(_spawns[i]);
        }
      }

      _spawns.Clear();
    }

    private static void Tick()
    {
      if (!HasActive || !SiteRevealed || !AdventurerState.IsHuman)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);

      if (SiteType == TypeRunePath)
      {
        // Show the next uncompleted rune only when lit by Expedition Beacon (or when Brann stands within 160)
        var next = _stepProgress;
        if (next < 5)
        {
          var lit = BrannSpells.IsInBeaconLight(_nodeX[next], _nodeY[next]);
          if (lit && _nodeFx[next] == null)
          {
            var path = GetLocalPlayer() == AdventurerState.Owner
              ? "Abilities\\Spells\\Human\\Flare\\FlareTarget.mdl"
              : "";
            _nodeFx[next] = AddSpecialEffect(path, _nodeX[next], _nodeY[next]);
          }
          else if (!lit && _nodeFx[next] != null)
          {
            DestroyEffect(_nodeFx[next]);
            _nodeFx[next] = null;
          }

          if (lit && AdventurerUtil.DistSq(hx, hy, _nodeX[next], _nodeY[next]) <= 140f * 140f)
          {
            _nodeDone[next] = true;
            if (_nodeFx[next] != null)
            {
              DestroyEffect(_nodeFx[next]);
              _nodeFx[next] = null;
            }

            _stepProgress++;
            Tell.NoteBrann("Rune " + I2S(_stepProgress) + " of 5 activated.");
            if (_stepProgress >= 5)
            {
              CompleteDig();
            }
          }
        }
      }
      else if (SiteType == TypeSleepingGuardian)
      {
        if (_guardian == null || !AdventurerUtil.IsAlive(_guardian))
        {
          CompleteDig();
        }
      }
      else if (SiteType == TypeTwoCrystals)
      {
        if (BrannSpells.IsInBeaconLight(_nodeX[0], _nodeY[0]) && BrannSpells.IsInBeaconLight(_nodeX[1], _nodeY[1]))
        {
          CompleteDig();
        }
      }
      else if (SiteType == TypeTrappedCorridor)
      {
        TickFlames(hero, hx, hy);
        if (AdventurerUtil.DistSq(hx, hy, _nodeX[0], _nodeY[0]) <= 90f * 90f)
        {
          CompleteDig();
        }
      }
      else if (SiteType == TypeHauntedCamp)
      {
        if (BrannSpells.IsInBeaconLight(hx, hy))
        {
          _stepProgress++;
          if (_stepProgress >= 40)
          {
            CompleteDig();
          }
        }
      }
      else
      {
        for (var i = 0; i < 3; i++)
        {
          if (_nodeDone[i])
          {
            continue;
          }

          if (AdventurerUtil.DistSq(hx, hy, _nodeX[i], _nodeY[i]) <= 150f * 150f)
          {
            _nodeDone[i] = true;
            if (_nodeFx[i] != null)
            {
              DestroyEffect(_nodeFx[i]);
              _nodeFx[i] = null;
            }

            _stepProgress++;
            Tell.NoteBrann("Statue piece " + I2S(_stepProgress) + " of 3 recovered.");
            if (_stepProgress >= 3)
            {
              CompleteDig();
              return;
            }
          }
        }
      }
    }

    // six flames in a ring (240) round the cache; every 1.5 s the even or the odd ones burn (12% of his life, never the last)
    private static void TickFlames(unit hero, float hx, float hy)
    {
      _stepProgress++;
      if (_stepProgress % 3 != 0)
      {
        return;
      }

      var odd = _stepProgress / 3 % 2;
      for (var i = odd; i < 6; i += 2)
      {
        var a = i * 1.0472f;
        var fx = _nodeX[0] + 240f * Cos(a);
        var fy = _nodeY[0] + 240f * Sin(a);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl", fx, fy));
        if (AdventurerUtil.DistSq(hx, hy, fx, fy) <= 120f * 120f)
        {
          var life = GetUnitState(hero, UNIT_STATE_LIFE) - GetUnitState(hero, UNIT_STATE_MAX_LIFE) * 0.12f;
          SetUnitState(hero, UNIT_STATE_LIFE, life > 1f ? life : 1f);
          SaddleUp.OnHeroDamaged();
        }
      }
    }

    private static void CompleteDig()
    {
      var siteName = Anchors.SiteNames[SiteIndex];
      var theme = ThemeIndex;
      CancelActive();

      AdventurerState.DigsCompleted++;
      Favor.Add(AdventurerConfig.DigFavor, "Dig at " + siteName);
      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero))
      {
        AddHeroXP(hero, AdventurerConfig.DigXp, true);
      }

      Relics.Award(theme);
      JournalJ1.NoteDigCompleted(siteName);
      JournalStop2.NoteKalimdorDig(siteName);
      ContractEngine.NotifyDigCompleted(siteName);
      Tell.NoteBrann("Dig complete at " + siteName + "! +" + I2S(AdventurerConfig.DigXp) + " XP, +"
                     + I2S(AdventurerConfig.DigFavor) + " Favor, " + Anchors.ThemeNames[theme] + " Relic.");
    }

    private static void SpawnGuards(int count)
    {
      for (var i = 0; i < count; i++)
      {
        var ang = i * 3.14159f;
        var g = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.StalkerUnitId,
          AnchorX + 200f * Cos(ang), AnchorY + 200f * Sin(ang), 270f);
        _spawns.Add(g);
      }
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
          break;
        }
      }

      DestroyGroup(g);
      return !blocked;
    }
  }
}
