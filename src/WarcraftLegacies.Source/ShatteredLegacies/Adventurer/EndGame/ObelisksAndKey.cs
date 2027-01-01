using System.Collections.Generic;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame
{
  // 0.89.0 / 0.89.2 (Section 10): Three Obelisks, One Key, Keeper's Map.
  // - Draws 3 obelisks (2 in good regions + 1 in Northrend/Outland/Nerubian) and 1 random key anchor.
  // - Reading an obelisk: 8 s channel, global 10 s beam, hunter alarm, +300 XP, +1 Favor.
  // - After the 3rd obelisk, the key spot is revealed via minimap ping (no raw coordinates in text).
  // - Digging for the key via the League Office: 8 s channel, 3-turn cooldown (G35), 300 hit radius -> grants HasKey.
  internal static class ObelisksAndKey
  {
    internal const int TotalObelisks = 3;
    internal const int KeyDigCooldownTurns = 3;
    internal const float KeyHitRadius = 350f;

    internal sealed class ObeliskSpot
    {
      internal string RegionName;
      internal float X;
      internal float Y;
      internal bool Read;
      internal Npc Scout;
      internal effect MarkerFx;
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
    private static int[] _tilesForObelisks = { 0, 5, 11, 16 };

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
      KeepersMapUi.Setup();
      _tickTask = AiApi.Every("brann obelisks", 1f, Tick);
    }

    internal static void Stop()
    {
      _tickTask?.Stop();
      _tickTask = null;
      KeepersMapUi.Close();
      for (var i = 0; i < Obelisks.Count; i++)
      {
        if (Obelisks[i].Scout != null)
        {
          NpcManager.Remove(Obelisks[i].Scout);
          Obelisks[i].Scout = null;
        }

        if (Obelisks[i].MarkerFx != null)
        {
          DestroyEffect(Obelisks[i].MarkerFx);
          Obelisks[i].MarkerFx = null;
        }
      }
    }

    internal static bool CanDigKeyNow()
    {
      return !HasKey && ObelisksRead >= TotalObelisks && (KeyX != 0f || KeyY != 0f);
    }

    internal static bool CanSurveyTarget(float hx, float hy, out float tx, out float ty, out bool isKeyTarget)
    {
      tx = 0f;
      ty = 0f;
      isKeyTarget = false;
      if (CanDigKeyNow())
      {
        tx = KeyX;
        ty = KeyY;
        isKeyTarget = true;
        return true;
      }

      var best = 1e14f;
      for (var i = 0; i < Obelisks.Count; i++)
      {
        var ob = Obelisks[i];
        if (ob.Read) continue;
        var d = AdventurerUtil.DistSq(hx, hy, ob.X, ob.Y);
        if (d < best)
        {
          best = d;
          tx = ob.X;
          ty = ob.Y;
        }
      }

      return best < 1e13f;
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

      // Pick 2 of first 5 good regions + 1 of last 3 evil regions (3 obelisks total, Section 10)
      var g1 = GetRandomInt(0, 4);
      var g2 = (g1 + GetRandomInt(1, 4)) % 5;
      var e1 = 5 + GetRandomInt(0, 2);
      var picks = new[] { g1, g2, e1 };
      AdventurerConfig.EnsureIds();

      for (var p = 0; p < picks.Length; p++)
      {
        var r = picks[p];
        var useSecond = GetRandomInt(0, 1) == 1;
        var ox = useSecond ? _opt2X[r] : _opt1X[r];
        var oy = useSecond ? _opt2Y[r] : _opt1Y[r];
        var spot = new ObeliskSpot { RegionName = _regNames[r], X = ox, Y = oy };
        if (AdventurerState.IsHuman && AdventurerState.Owner != null)
        {
          var isOwner = GetLocalPlayer() == AdventurerState.Owner;
          var mfx = AddSpecialEffect(isOwner ? "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl" : "", ox, oy);
          BlzSetSpecialEffectScale(mfx, 1.9f);
          spot.MarkerFx = mfx;
          var regName = spot.RegionName;
          spot.Scout = NpcManager.Spawn("ob_" + I2S(r), "League Scout (" + regName + ")",
            AdventurerConfig.ScoutUnitId, ox + 160f, oy, "", true,
            null,
            () =>
            {
              Tell.NoteBrann("League Scout (" + regName + "): Stand beside the glowing Obelisk for 8 s to copy its runes!");
              KeepersMapUi.OpenFor(AdventurerState.Owner);
            });
          if (spot.Scout != null)
          {
            spot.Scout.Hint = "Stand beside this Obelisk for 8 s to copy its titan runes onto your Keeper's Map.";
          }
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

    // 0.89.2: the Keeper's Map is the tooltip of its button in the League Office; the click digs
    internal static string MapText()
    {
      var hint = ObelisksRead >= TotalObelisks
        ? "The key lies in " + KeySiteName + " (marked on your minimap)."
        : ObelisksRead >= 2 ? "The key lies somewhere in " + KeySiteName + "." : "Too faint: read more obelisks.";
      return "Obelisks read: |cffffffff" + I2S(ObelisksRead) + " of " + I2S(TotalObelisks) + "|r.|n"
             + (HasKey ? "You carry Mimiron's Key." : hint
             + "|n|nClick: dig for the key where Brann stands (8 s, next try in turn " + I2S(NextKeyDigTurn) + ").");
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
        if (AdventurerUtil.DistSq(hx, hy, ob.X, ob.Y) <= 400f * 400f)
        {
          ob.ChannelSec += 1f;
          AdventurerUtil.FloatText(ob.X, ob.Y, "Reading Obelisk: " + I2S(R2I(ob.ChannelSec)) + " / 8 s", 120, 230, 255, 1.0f);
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

      // Golden beacon hint once all 3 Obelisks are read and Brann walks near the Key spot
      if (!HasKey && ObelisksRead >= TotalObelisks && (KeyX != 0f || KeyY != 0f)
          && AdventurerUtil.DistSq(hx, hy, KeyX, KeyY) <= 600f * 600f)
      {
        var pfx = AddSpecialEffect(GetLocalPlayer() == AdventurerState.Owner
          ? "Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl" : "", KeyX, KeyY);
        AdventurerUtil.After(1.0f, "ob key glint", () => DestroyEffect(pfx));
        AdventurerUtil.FloatText(KeyX, KeyY, "KEY SPOT! Open Keeper's Map -> Dig for Key!", 255, 220, 80, 1.0f);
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

      if (ob.MarkerFx != null)
      {
        DestroyEffect(ob.MarkerFx);
        ob.MarkerFx = null;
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
      Tell.NoteBrann("Obelisk read (" + I2S(ObelisksRead) + " of " + I2S(TotalObelisks) + ").");
      if (ObelisksRead >= TotalObelisks)
      {
        AdventurerUtil.PingForBrann(KeyX, KeyY);
        Tell.NoteBrann("All 3 stones read! Mimiron's Key lies in " + KeySiteName + " (pinged on your minimap).");
      }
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
