using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame
{
  // 0.89.0: Six Obelisks, One Key, Plan B Text Map Window.
  // - Draws 6 obelisks (4 of first 5 regions + 2 of Northrend/Outland/Nerubian) and 1 random key anchor.
  // - Reading an obelisk: 8 s channel, global 10 s beam, hunter alarm, +300 XP, +1 Favor, uncovers map tiles.
  // - Digging for the key via Field Journal: 8 s channel, 3-turn cooldown (G35), 300 hit radius -> grants HasKey.
  internal static class ObelisksAndKey
  {
    internal const int TotalObelisks = 6;
    internal const int KeyDigCooldownTurns = 3;
    internal const float KeyHitRadius = 300f;

    internal sealed class ObeliskSpot
    {
      internal string RegionName;
      internal float X;
      internal float Y;
      internal bool Read;
      internal Npc Scout;
      internal float ChannelSec;
    }

    internal static List<ObeliskSpot> Obelisks = new();
    internal static int ObelisksRead;
    internal static bool HasKey;
    internal static int NextKeyDigTurn;
    internal static float KeyX;
    internal static float KeyY;
    internal static string KeySiteName = "";

    private static AiRepeat _tickTask;
    private static int[] _tilesForObelisks = { 0, 3, 6, 9, 12, 14, 16 };

    // Two checked coordinates per region from docs/FEATURES.md 13.2
    private static string[] _regNames =
    {
      "North Alliance", "South Alliance", "North Kalimdor", "South Kalimdor", "The Islands",
      "Northrend", "Outland", "Nerubian Kingdom"
    };
    private static float[] _opt1X = { 17408f, 16896f, -9344f, -13248f, -2624f, -1920f, -2496f, -20736f };
    private static float[] _opt1Y = { 1600f, -15424f, 6592f, -6400f, -16064f, 16192f, -22720f, -25920f };
    private static float[] _opt2X = { 12736f, 15744f, -18240f, -14464f, 2304f, 1664f, -3392f, -22848f };
    private static float[] _opt2Y = { 10432f, -9472f, 128f, -19648f, 6592f, 22784f, -29248f, -31360f };

    internal static void Setup()
    {
      if (!Features.BrannEndGame || _tickTask != null || !AdventurerState.IsHuman)
      {
        return;
      }

      DrawObelisksAndKey();
      _tickTask = AiApi.Every("brann obelisks", 1f, Tick);
    }

    internal static void Stop()
    {
      _tickTask?.Stop();
      _tickTask = null;
      for (var i = 0; i < Obelisks.Count; i++)
      {
        if (Obelisks[i].Scout != null)
        {
          NpcManager.Remove(Obelisks[i].Scout);
          Obelisks[i].Scout = null;
        }
      }
    }

    internal static int OpenTilesCount(int obelisksRead)
    {
      var k = obelisksRead < 0 ? 0 : (obelisksRead > TotalObelisks ? TotalObelisks : obelisksRead);
      return _tilesForObelisks[k];
    }

    internal static void DrawObelisksAndKey()
    {
      Obelisks.Clear();
      ObelisksRead = 0;
      HasKey = false;
      NextKeyDigTurn = 0;

      // Pick 4 of first 5 regions + 2 of last 3 (always 2 in evil land, B 13.2)
      var skipGood = GetRandomInt(0, 4);
      var skipEvil = 5 + GetRandomInt(0, 2);
      AdventurerConfig.EnsureIds();

      for (var r = 0; r < 8; r++)
      {
        if (r == skipGood || r == skipEvil) continue;
        var useSecond = GetRandomInt(0, 1) == 1;
        var ox = useSecond ? _opt2X[r] : _opt1X[r];
        var oy = useSecond ? _opt2Y[r] : _opt1Y[r];
        var spot = new ObeliskSpot { RegionName = _regNames[r], X = ox, Y = oy };
        if (AdventurerState.IsHuman && AdventurerState.Owner != null)
        {
          spot.Scout = NpcManager.Spawn("ob_" + I2S(r), "League Scout (" + spot.RegionName + ")",
            AdventurerConfig.ScoutUnitId, ox + 160f, oy, "", true, null, null);
        }

        Obelisks.Add(spot);
      }

      // Draw 1 key anchor from Anchors.g.cs (never Uldum while Veil stands, never within 3000 of an obelisk)
      for (var attempt = 0; attempt < 40; attempt++)
      {
        var site = GetRandomInt(0, Anchors.SiteCount - 1);
        var sName = Anchors.SiteNames[site];
        if (sName == "Uldum") continue;
        var anc = GetRandomInt(0, Anchors.AnchorsPerSite - 1);
        var idx = site * Anchors.AnchorsPerSite + anc;
        var kx = Anchors.AnchorX[idx];
        var ky = Anchors.AnchorY[idx];
        var tooClose = false;
        for (var i = 0; i < Obelisks.Count; i++)
        {
          if (AdventurerUtil.DistSq(kx, ky, Obelisks[i].X, Obelisks[i].Y) < 3000f * 3000f)
          {
            tooClose = true;
            break;
          }
        }

        if (!tooClose)
        {
          KeyX = kx;
          KeyY = ky;
          KeySiteName = sName;
          break;
        }
      }
    }

    // Pure key-dig check for headless tests (G35: 3-turn cooldown, 300 hit radius, no distance hint on miss)
    internal static bool TryDigKeyPure(float hx, float hy, int currentTurn, out string message)
    {
      if (HasKey)
      {
        message = "You already carry Mimiron's Key.";
        return false;
      }

      if (ObelisksRead < 1)
      {
        message = "Read at least 1 obelisk before digging for the key.";
        return false;
      }

      if (currentTurn < NextKeyDigTurn)
      {
        message = "Key dig on cooldown until turn " + I2S(NextKeyDigTurn) + ".";
        return false;
      }

      NextKeyDigTurn = currentTurn + KeyDigCooldownTurns;
      if (AdventurerUtil.DistSq(hx, hy, KeyX, KeyY) <= KeyHitRadius * KeyHitRadius)
      {
        HasKey = true;
        message = "You uncovered Mimiron's Key! Bring it to Mimiron's Tomb in the Storm Peaks (level 14+).";
        return true;
      }

      message = "No key here. Next dig available in " + I2S(KeyDigCooldownTurns) + " turns.";
      return false;
    }

    internal const float KeyDigSeconds = 8f;
    private static bool _keyDigging;

    // 0.89.1: 8 s on the spot (B 13.4); a step away or a hit breaks it off and costs no cooldown
    internal static void DigForKeyNow()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero) || _keyDigging) return;
      if (HasKey || ObelisksRead < 1 || GameTimeManager.Turn < NextKeyDigTurn)
      {
        TryDigKeyPure(0f, 0f, GameTimeManager.Turn, out var why); // says why not
        Tell.NoteBrann(why);
        return;
      }

      _keyDigging = true;
      IssueImmediateOrder(hero, "stop");
      var x = GetUnitX(hero);
      var y = GetUnitY(hero);
      var hitBefore = BrannSpells.LastHeroHit;
      Tell.NoteBrann("Digging for the key (8 s) ...");
      AdventurerUtil.After(KeyDigSeconds, "brann key dig", () =>
      {
        _keyDigging = false;
        if (!AdventurerUtil.IsAlive(hero) || BrannSpells.LastHeroHit > hitBefore
            || AdventurerUtil.DistSq(x, y, GetUnitX(hero), GetUnitY(hero)) > 100f * 100f)
        {
          Tell.NoteBrann("The dig was broken off.");
          return;
        }

        FinishKeyDig();
      });
    }

    private static void FinishKeyDig()
    {
      var hero = AdventurerState.Hero;
      var ok = TryDigKeyPure(GetUnitX(hero), GetUnitY(hero), GameTimeManager.Turn, out var msg);
      Tell.NoteBrann(msg);
      if (ok)
      {
        AddHeroXP(hero, 1200, true);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl", GetUnitX(hero), GetUnitY(hero)));
      }
    }

    // Plan B Map Window as text dialog (T4 safe variant; frame pictures behind Features.BrannMapWindow)
    internal static void OpenMapBook()
    {
      if (AdventurerState.Owner == null) return;
      var tiles = OpenTilesCount(ObelisksRead);
      var hint = ObelisksRead >= 6
        ? "X marks the spot: " + KeySiteName + " (" + I2S(R2I(KeyX)) + ", " + I2S(R2I(KeyY)) + ")"
        : (ObelisksRead >= 3 ? "Zone contour visible: " + KeySiteName : "Landmarks faint -- read more obelisks.");

      var labels = new List<string>
      {
        "Dig for Mimiron's Key here (CD: turn " + I2S(NextKeyDigTurn) + ")"
      };
      MenuDialog.Show(AdventurerState.Owner,
        "Keeper's Map -- Obelisks: " + I2S(ObelisksRead) + "/6 | Tiles: " + I2S(tiles) + "/16\n" + hint,
        labels,
        idx =>
        {
          if (idx == 0) DigForKeyNow();
        });
    }

    private static void Tick()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerState.Active || !AdventurerState.IsHuman || !AdventurerUtil.IsAlive(hero) || IsUnitHidden(hero))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);

      for (var i = 0; i < Obelisks.Count; i++)
      {
        var ob = Obelisks[i];
        if (ob.Read) continue;
        if (AdventurerUtil.DistSq(hx, hy, ob.X, ob.Y) <= 280f * 280f)
        {
          ob.ChannelSec += 1f;
          if (ob.ChannelSec >= 8f)
          {
            CompleteObelisk(ob);
          }
        }
        else
        {
          ob.ChannelSec = 0f;
        }
      }
    }

    private static void CompleteObelisk(ObeliskSpot ob)
    {
      ob.Read = true;
      ObelisksRead++;
      if (ob.Scout != null)
      {
        NpcManager.Remove(ob.Scout);
        ob.Scout = null;
      }

      // 10 s global light beam + alarm to hunters (B 13.2, 17.10)
      var beam = AddSpecialEffect("Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl", ob.X, ob.Y);
      AdventurerUtil.After(10f, "obelisk beam end", () => DestroyEffect(beam));
      for (var i = 0; i < 24; i++)
      {
        if (Diplomacy.Hunts(Player(i)))
        {
          Tell.Alarm(Player(i), "obelisk_beam", "A pillar of titan light rises in " + ob.RegionName + "!", true, ob.X, ob.Y);
        }
      }

      Favor.Add(1, "Obelisk " + ob.RegionName);
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        AddHeroXP(AdventurerState.Hero, 300, true);
      }

      Tell.PlayKey(AdventurerState.Owner, ObelisksRead >= TotalObelisks ? "ob.mimiron.6" : "ob.mimiron.1");
      Tell.NoteBrann("Obelisk read (" + I2S(ObelisksRead) + " of 6). Open tiles: " + I2S(OpenTilesCount(ObelisksRead)) + "/16.");
    }

    internal static void ResetForTest()
    {
      Stop();
      Obelisks.Clear();
      ObelisksRead = 0;
      HasKey = false;
      NextKeyDigTurn = 0;
      KeyX = 0f;
      KeyY = 0f;
      KeySiteName = "";
    }
  }
}
