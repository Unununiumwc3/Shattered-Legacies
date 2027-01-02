using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: Debug test commands for Brann.
  // Dispatched from Testing/TestKit.cs under "-testkit ...".
  internal static class BrannTests
  {
    private static List<unit> _spawned = new();
    private static unit _mountTestHero;
    private static bool _mountTestOn;

    internal static bool TryHandle(player p, string what, float x, float y)
    {
      AdventurerConfig.EnsureIds();

      if (what == "brann")
      {
        SpawnBrannTest(p, x, y);
        return true;
      }

      if (what == "routes")
      {
        TestRoutes(p);
        return true;
      }

      if (what == "dig" || (what.Length > 4 && what.Substring(0, 4) == "dig "))
      {
        var site = what.Length > 4 ? what.Substring(4) : "Loch Modan";
        TestDig(p, site);
        return true;
      }

      if (what == "story" || (what.Length > 6 && what.Substring(0, 6) == "story "))
      {
        var arg = what.Length > 6 ? what.Substring(6) : "all";
        TestStory(p, arg);
        return true;
      }

      if (what.Length > 5 && what.Substring(0, 5) == "post ")
      {
        TestPost(p, what.Substring(5));
        return true;
      }

      if (what == "distress" || (what.Length > 9 && what.Substring(0, 9) == "distress "))
      {
        var pid = what.Length > 9 ? S2I(what.Substring(9)) - 1 : GetPlayerId(p);
        if (pid < 0 || pid >= 24) pid = GetPlayerId(p);
        Distress.ForceForTest(pid, 50);
        Say(p, "|cffffcc00-testkit distress:|r forced Distress=50 for P" + I2S(pid + 1) + ".");
        return true;
      }

      if (what.Length > 5 && what.Substring(0, 5) == "boss ")
      {
        TestBoss(p, what.Substring(5));
        return true;
      }

      if (what == "army 40")
      {
        for (var i = 0; i < 40; i++)
        {
          _spawned.Add(CreateUnit(p, FourCC("hfoo"), x - 280f + 70f * (i % 8), y - 160f + 70f * (i / 8), 270f));
        }

        Say(p, "|cffffcc00-testkit army 40:|r spawned 40 footmen at camera.");
        return true;
      }

      if (what == "equip")
      {
        Smith.PrintShopList(p);
        return true;
      }

      if (what.Length > 6 && what.Substring(0, 6) == "equip ")
      {
        TestEquipIndex(p, S2I(what.Substring(6)));
        return true;
      }

      if (what == "kit30")
      {
        TestKit30Probe(p, x, y);
        return true;
      }

      if (what == "talent reset")
      {
        var okReset = Brann.BrannTalents.ResetAll(AdventurerState.Hero, false);
        Say(p, okReset ? "|cffffcc00-testkit talent reset:|r cleared all talents." : "|cffff6600-testkit talent reset:|r no talents picked.");
        return true;
      }

      if (what.Length > 7 && what.Substring(0, 7) == "talent ")
      {
        TestPickTalent(p, what.Substring(7));
        return true;
      }

      if (what.Length > 8 && what.Substring(0, 8) == "feature ")
      {
        SwitchOn(p, what.Substring(8));
        return true;
      }

      if (what.Length > 11 && what.Substring(0, 11) == "insurgency ")
      {
        var code = what.Substring(11).ToUpper();
        var started = (code == "IN-3" || code == "IN-6" || code == "IN-7") && InsurgencyDirector.Start(code) != null;
        Say(p, started ? "|cffffcc00-testkit insurgency:|r " + code + " starts with its Omen."
          : "|cffff6600-testkit insurgency:|r use IN-3, IN-6 or IN-7 (at most 2 at a time, none twice).");
        return true;
      }

      if (BrannTests0895.TryHandle(p, what, x, y))
      {
        return true;
      }

      if (what == "titan")
      {
        TitanVoltron.Spawn(x, y, false);
        Say(p, "|cffffcc00-testkit titan:|r V0-L7R-0N for Brann's player. Board with Load, or with its button within 400.");
        return true;
      }

      if (what == "mount" || (what.Length > 6 && what.Substring(0, 6) == "mount "))
      {
        var arg = what.Length > 6 ? what.Substring(6).Trim().ToLower() : "";
        TestMount(p, arg, x, y);
        return true;
      }

      if (what == "gryphon")
      {
        TestGryphon(p, x, y);
        return true;
      }

      if (what == "channel")
      {
        TestChannel(p, x, y);
        return true;
      }

      if (what == "long")
      {
        Features.BrannLongContracts = !Features.BrannLongContracts;
        Say(p, "|cffffcc00-testkit long:|r long contracts are now "
               + (Features.BrannLongContracts ? "ON (new contracts keep cut stages)." : "OFF (simple contracts)."));
        return true;
      }

      if (what == "sounds")
      {
        Cue.PlayAllTest(p);
        return true;
      }

      if (what == "oath")
      {
        var standing = Loyalty.FormatStandingShort(6);
        var can = Oath.CanSwearManual(out var why);
        var sworn = AdventurerState.SwornTeam != null ? " (Sworn to " + AdventurerState.SwornTeam.Name + ")" : "";
        Say(p, "|cffffcc00-testkit oath:|r " + standing + sworn + (can ? " [ready]" : " [" + why + "]"));
        return true;
      }

      if (what == "oath now")
      {
        var ok = Oath.Swear();
        Say(p, ok ? "|cffffcc00-testkit oath now:|r Brann swore to " + AdventurerState.SwornTeamName + "."
          : "|cffff6600-testkit oath now:|r could not swear (already sworn or no eligible team).");
        return true;
      }

      if (what == "brannall")
      {
        StartBrannAll(p);
        return true;
      }

      if (what == "bt1") { RunBt1(p, x, y); return true; }
      if (what == "bt2") { RunBt2(p, x, y); return true; }
      if (what == "bt3") { RunBt3(p, x, y); return true; }
      if (what == "bt4" || (what.Length > 4 && what.Substring(0, 4) == "bt4 "))
      {
        RunBt4(p, what.Length > 4 ? what.Substring(4) : "");
        return true;
      }
      if (what == "bt5") { RunBt5(p, x, y); return true; }
      if (what == "bt6") { RunBt6(p, x, y); return true; }
      if (what == "bt7") { RunBt7(p, x, y); return true; }
      if (what == "bt8") { RunBt8(p); return true; }
      if (what == "bt9") { RunBt9(p, x, y); return true; }
      if (what == "bt10") { RunBt10(p, x, y); return true; }

      return false;
    }

    // 0.89.1: the parts of stop 3, one at a time in a running game (Rules/Features.cs switches them on for good). There is
    // no "off": the parts are not made to disappear again.
    private static void SwitchOn(player p, string part)
    {
      if (part == "hunt")
      {
        Features.BrannHunt = true;
        HuntDirector.Setup();
        Board.EnsureGoodHourglasses();
      }
      else if (part == "endgame")
      {
        Features.BrannEndGame = true;
        ObelisksAndKey.Setup();
        TombAndSide.Setup();
      }
      else if (part == "naga")
      {
        Features.NazjatarBot = true;
      }
      else
      {
        Say(p, "|cffff6600-testkit feature:|r hunt, endgame or naga.");
        return;
      }

      Say(p, "|cffffcc00-testkit feature:|r " + part + " is on for this game"
             + (AdventurerState.IsHuman ? "." : " (hunt and endgame need a human Brann)."));
    }

    private static void Say(player p, string msg) => DisplayTimedTextToPlayer(p, 0, 0, 18, msg);

    private static void SpawnBrannTest(player p, float x, float y)
    {
      var h = CreateUnit(p, AdventurerConfig.BrannHeroId, x, y, 270f);
      SetHeroLevel(h, 10, false);
      SetUnitState(h, UNIT_STATE_MANA, GetUnitState(h, UNIT_STATE_MAX_MANA));
      HeroBag.Give(h);
      _spawned.Add(h);
      for (var i = 0; i < 6; i++)
      {
        _spawned.Add(CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), x + 350f + 70f * (i % 3), y + 70f * (i / 3), 180f));
      }

      if (AdventurerState.Hero == null)
      {
        AdventurerState.Owner = p;
        AdventurerState.Hero = h;
        AdventurerState.Active = true;
        AdventurerState.IsHuman = true;
      }

      Say(p, "|cffffcc00-testkit brann:|r level 10 Brann spawned (patch3Bag=" + (HeroBag.IsPatch3 ? "1" : "0")
             + ") + 6 foes. Learn Q, W, E, R to level 2+ by hand.");
    }

    private static void TestDig(player p, string siteName)
    {
      var ok = Dig.StartDigBySiteName(siteName);
      if (!ok)
      {
        Say(p, "|cffff6600-testkit dig:|r unknown site '" + siteName + "'. Example: -testkit dig Loch Modan");
        return;
      }

      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        SetUnitPosition(AdventurerState.Hero, Dig.AnchorX, Dig.AnchorY);
        if (GetLocalPlayer() == p)
        {
          PanCameraToTimed(Dig.AnchorX, Dig.AnchorY, 0.2f);
        }
      }

      Say(p, "|cffffcc00-testkit dig:|r started dig at " + siteName + " (" + I2S(R2I(Dig.AnchorX)) + ", " + I2S(R2I(Dig.AnchorY)) + ").");
    }

    private static void TestMount(player p, string arg, float x, float y)
    {
      var hero = AdventurerState.Hero;
      var isRealBrann = AdventurerUtil.IsAlive(hero);
      if (!isRealBrann)
      {
        if (!AdventurerUtil.IsAlive(_mountTestHero))
        {
          _mountTestHero = CreateUnit(p, AdventurerConfig.BrannHeroId, x, y, 270f);
          HeroBag.Give(_mountTestHero);
          _mountTestOn = false;
          _spawned.Add(_mountTestHero);
        }

        hero = _mountTestHero;
      }

      if (arg == "undead")
      {
        AdventurerState.Standing = AdventurerState.Standing == AdventurerState.StandingUndead
          ? AdventurerState.StandingNeutral
          : AdventurerState.StandingUndead;
        _mountTestOn = false;
        Brann.SaddleUp.SetMountedForTest(hero, false, false);
        Say(p, "|cffffcc00-testkit mount undead:|r Standing="
               + (AdventurerState.Standing == AdventurerState.StandingUndead ? "Undead (HZj3)" : "Normal (HZj0)")
               + ". Dismounted to show foot look. Run -testkit mount again to ride.");
        return;
      }

      if (arg == "hit")
      {
        _mountTestOn = true;
        Brann.SaddleUp.SetMountedForTest(hero, true, false);
        var foe = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), GetUnitX(hero) + 140f, GetUnitY(hero), 180f);
        _spawned.Add(foe);
        IssueTargetOrder(foe, "attack", hero);
        Say(p, "|cffffcc00-testkit mount hit:|r mounted Brann + hostile footman attacking him (verifies deferred dismount skin swap).");
        return;
      }

      var cur = isRealBrann ? AdventurerState.Mounted : _mountTestOn;
      var next = arg == "on" ? true : arg == "off" ? false : !cur;
      _mountTestOn = next;
      Brann.SaddleUp.SetMountedForTest(hero, next, false);
      Say(p, "|cffffcc00-testkit mount:|r " + (next ? "mounted (HZj1 BrannRam, speed 400)" : "dismounted (foot look)")
             + ". Also: -testkit mount on|off|undead|hit, -testkit gryphon, -testkit channel.");
    }

    private static void TestEquipIndex(player p, int oneBased)
    {
      EquipCatalog.EnsureLoaded();
      if (oneBased < 1 || oneBased > EquipCatalog.All.Count)
      {
        Say(p, "|cffff6600-testkit equip:|r use 1.." + I2S(EquipCatalog.All.Count) + ".");
        return;
      }

      var hero = AdventurerUtil.IsAlive(AdventurerState.Hero) ? AdventurerState.Hero : _mountTestHero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        Say(p, "|cffff6600-testkit equip:|r Brann is not alive (run -testkit kit30 or play P18).");
        return;
      }

      var def = EquipCatalog.All[oneBased - 1];
      Loadout.LastCombatClock = -99f;
      var ok = Loadout.TryEquip(hero, def.ItemId, out var why);
      Say(p, ok
        ? "|cffffcc00-testkit equip " + I2S(oneBased) + ":|r equipped " + def.Name + " [" + def.IdStr + "]."
        : "|cffff6600-testkit equip " + I2S(oneBased) + ":|r failed (" + why + ").");
    }

    private static void TestPickTalent(player p, string arg)
    {
      var sp = arg.IndexOf(' ');
      if (sp <= 0)
      {
        Say(p, "|cffff6600-testkit talent:|r use '-testkit talent <row 1..6> <col 1..3>' or '-testkit talent reset'.");
        return;
      }

      var row = S2I(arg.Substring(0, sp)) - 1;
      var col = S2I(arg.Substring(sp + 1)) - 1;
      if (Brann.BrannTalents.UnspentPoints() <= 0)
      {
        Brann.BrannTalents.EarnedPoints++;
      }

      var ok = Brann.BrannTalents.Pick(AdventurerState.Hero, row, col, true);
      Say(p, ok
        ? "|cffffcc00-testkit talent:|r learned row " + I2S(row + 1) + " col " + I2S(col + 1) + "."
        : "|cffff6600-testkit talent:|r could not pick (row already taken or out of range).");
    }

    private static void TestKit30Probe(player p, float x, float y)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        SpawnBrannTest(p, x, y);
        hero = AdventurerState.Hero;
      }

      if (!AdventurerUtil.IsAlive(hero))
      {
        Say(p, "|cffff6600-testkit kit30:|r Brann hero could not be created.");
        return;
      }

      SetUnitPosition(hero, x, y);
      if (GetHeroLevel(hero) < 16)
      {
        SetHeroLevel(hero, 16, false);
        Brann.BrannTalents.SyncForLevel(hero, 16);
      }

      Loadout.EnsureEssentialItemsFor(hero);
      Loadout.LastCombatClock = -99f;
      Loadout.TryEquip(hero, FourCC("IZ1p"), out _); // Titan Key -> E
      Loadout.TryEquip(hero, FourCC("IZ1u"), out _); // Flail of the Deep -> D
      Brann.SaddleUp.UnlockGryphon();
      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 1000);
      Say(p, "|cffffcc00-testkit kit30 ready:|r Lv16, Savant=" + I2S(AdventurerState.RelicSavantRank)
             + ", TalentPts=" + I2S(Brann.BrannTalents.UnspentPoints())
             + ", 3.0=" + (HeroBag.IsPatch3 ? "1" : "0")
             + ". Check: (1) Backpack & Talents tab, (2) Q/W/E/R + D active gear + Explorer's Satchel [T], (3) Field Flask, (4) -testkit mount / -testkit gryphon.");
    }

    private static void TestGryphon(player p, float x, float y)
    {
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        var want = AdventurerState.GryphonUnit == null;
        Brann.SaddleUp.SetMountedForTest(AdventurerState.Hero, want, true);
        Say(p, "|cffffcc00-testkit gryphon:|r "
               + (want ? "unlocked and mounted hZj9 Gryphon (Land [F] on walkable ground, survives if killed)." : "landed Gryphon."));
        return;
      }

      var g = CreateUnit(p, AdventurerConfig.GryphonMountId, x, y, 270f);
      BlzSetUnitName(g, "Brann Bronzebeard");
      _spawned.Add(g);
      Say(p, "|cffffcc00-testkit gryphon:|r spawned hZj9 Gryphon at camera (play as Brann P18 to test full carry/land cycle).");
    }

    private static void TestChannel(player p, float x, float y)
    {
      var hero = AdventurerUtil.IsAlive(AdventurerState.Hero) ? AdventurerState.Hero : _mountTestHero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        _mountTestHero = CreateUnit(p, AdventurerConfig.BrannHeroId, x, y, 270f);
        Brann.BrannAnim.ApplyDefaultStance(_mountTestHero);
        _spawned.Add(_mountTestHero);
        hero = _mountTestHero;
      }

      Brann.BrannAnim.StartChannel(hero, "test");
      AdventurerUtil.After(5f, "testkit channel end", () => Brann.BrannAnim.StopChannel("test"));
      Say(p, "|cffffcc00-testkit channel:|r playing Brann's channeling movement for 5 s.");
    }

    private static void TestRoutes(player p)
    {
      var count = Routes.RouteCount;
      Say(p, "|cffffcc00-testkit routes:|r " + I2S(count) + " routes loaded (R1, R2, R5, R6, R7). Starting R6 test flight...");
      var r6 = Routes.GetRoute(3);
      if (r6 != null)
      {
        Routes.StartTravel(r6, true, true);
      }
    }

    private static void TestStory(player p, string arg)
    {
      LinesCore.EnsureLoaded();
      if (arg == "all")
      {
        var shown = 0;
        foreach (var kv in LinesCore.All)
        {
          if (shown < 6)
          {
            Tell.PlayKey(p, kv.Key);
            shown++;
          }
        }

        Say(p, "|cffffcc00-testkit story:|r total " + I2S(LinesCore.All.Count) + " lines registered (played first 6).");
        return;
      }

      if (!Tell.PlayKey(p, arg))
      {
        Say(p, "|cffff6600-testkit story:|r key '" + arg + "' not found.");
      }
    }

    // T1: transporter whose weapons work only with a hero aboard (hZjt + AZe2 + UNIT_WEAPON_BF_ATTACKS_ENABLED)
    private static void RunBt1(player p, float x, float y)
    {
      var tank = CreateUnit(p, AdventurerConfig.TestTransporterId, x, y, 270f);
      var hero = CreateUnit(p, AdventurerConfig.BrannHeroId, x + 140f, y, 270f);
      BlzSetUnitWeaponBooleanField(tank, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
      BlzSetUnitName(tank, "Test Titan (empty)");
      _spawned.Add(tank);
      _spawned.Add(hero);
      _spawned.Add(CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), x + 420f, y, 180f));

      var wasLoaded = false;
      AiRepeat poll = null;
      poll = AiApi.Every("bt1 transporter", 0.25f, () =>
      {
        if (!AdventurerUtil.IsAlive(tank))
        {
          poll?.Stop();
          return;
        }

        var loaded = IsUnitLoaded(hero);
        if (loaded != wasLoaded)
        {
          wasLoaded = loaded;
          BlzSetUnitWeaponBooleanField(tank, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, loaded);
          BlzSetUnitName(tank, loaded ? "Test Titan (Brann inside - Weapons Online)" : "Test Titan (empty)");
        }
      });

      Say(p, "|cffffcc00bt1 (T1 transporter):|r load Brann into Test Titan to toggle weapons on/off.");
    }

    // T2: delayed warning circle (radius 350, 2.0 s) against 40 footmen
    private static void RunBt2(player p, float x, float y)
    {
      var group = new List<unit>();
      for (var i = 0; i < 40; i++)
      {
        var u = CreateUnit(p, FourCC("hfoo"), x - 240f + 60f * (i % 8), y - 150f + 60f * (i / 8), 270f);
        group.Add(u);
        _spawned.Add(u);
      }

      var fx = AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrikeTarget.mdl", x, y);
      Say(p, "|cffffcc00bt2 (T2 telegraph):|r 350-radius warning circle detonates in 2.0 s!");
      AdventurerUtil.After(2.0f, "bt2 detonate", () =>
      {
        DestroyEffect(fx);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\FlameStrike\\FlameStrike1.mdl", x, y));
        var hits = 0;
        for (var i = 0; i < group.Count; i++)
        {
          var u = group[i];
          if (AdventurerUtil.IsAlive(u) && AdventurerUtil.DistSq(GetUnitX(u), GetUnitY(u), x, y) <= 350f * 350f)
          {
            hits++;
            SetUnitState(u, UNIT_STATE_LIFE, GetUnitState(u, UNIT_STATE_LIFE) * 0.25f);
          }
        }

        Say(p, "|cffffcc00bt2 result:|r " + I2S(hits) + " of 40 footmen hit inside radius 350.");
      });
    }

    // T3: Unseen attacker (Agho + Apiv)
    private static void RunBt3(player p, float x, float y)
    {
      var unseen = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.TestUnseenId, x + 200f, y, 180f);
      var target = CreateUnit(p, FourCC("hfoo"), x, y, 0f);
      _spawned.Add(unseen);
      _spawned.Add(target);
      IssueTargetOrder(unseen, "attack", target);
      Say(p, "|cffffcc00bt3 (T3 Unseen):|r Unseen Stalker (Agho+Apiv) attacking footman. Check if it remains hidden until Beacon True Sight.");
    }

    // T4: Real visual Heroes III-style 4x4 Keeper's Map puzzle window (-testkit bt4 [0..3])
    private static void RunBt4(player p, string arg)
    {
      var stage = 2;
      if (arg == "0") stage = 0;
      else if (arg == "1") stage = 1;
      else if (arg == "2") stage = 2;
      else if (arg == "3") stage = 3;
      if (ObelisksAndKey.Obelisks.Count == 0 && ObelisksAndKey.KeyX == 0f && ObelisksAndKey.KeyY == 0f)
      {
        ObelisksAndKey.DrawObelisksAndKey();
      }

      if (stage >= 3)
      {
        ObelisksAndKey.ObelisksRead = ObelisksAndKey.TotalObelisks;
        ObelisksAndKey.NextKeyDigTurn = 0;
      }

      KeepersMapUi.OpenFor(p, stage);
      Say(p, "|cffffcc00bt4 (Keeper's Map visual UI):|r opened 4x4 puzzle preview at " + I2S(stage) + "/3 Obelisks ("
             + I2S(ObelisksAndKey.OpenTilesCount(stage)) + "/16 tiles uncovered). Key site: " + ObelisksAndKey.KeySiteName
             + ". Use Satchel [T] -> Dig Here [R] or the Dig for Key button.");
    }

    // T5: Divine vs Hero armor test target
    private static void RunBt5(player p, float x, float y)
    {
      _spawned.Add(CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("U00R"), x + 300f, y, 180f));
      _spawned.Add(CreateUnit(p, AdventurerConfig.BrannHeroId, x, y, 0f));
      for (var i = 0; i < 4; i++)
      {
        _spawned.Add(CreateUnit(p, FourCC("hfoo"), x, y - 120f + 60f * i, 0f));
      }

      Say(p, "|cffffcc00bt5 (T5 boss armor):|r spawned C'Thun (Divine) vs Brann (Hero dmg) and 4 footmen (Normal dmg).");
    }

    // T6: Plan B rank/stat boost on level-20 hero
    private static void RunBt6(player p, float x, float y)
    {
      var u = CreateUnit(p, FourCC("U00R"), x, y, 270f);
      SetHeroLevel(u, 20, false);
      BlzSetHeroProperName(u, "C'Thun, Awakened III");
      BlzSetUnitMaxHP(u, BlzGetUnitMaxHP(u) + 375);
      SetUnitState(u, UNIT_STATE_LIFE, GetUnitState(u, UNIT_STATE_MAX_LIFE));
      _spawned.Add(u);
      Say(p, "|cffffcc00bt6 (T6 Plan B):|r C'Thun stays max level 20 with Awakened III rank and +375 HP bonus.");
    }

    // T7: UnitStripHeroLevel + skill preserve/restore on Brann
    private static void RunBt7(player p, float x, float y)
    {
      var h = CreateUnit(p, AdventurerConfig.BrannHeroId, x, y, 270f);
      SetHeroLevel(h, 10, false);
      SelectHeroSkill(h, AdventurerConfig.BlunderbussId);
      SelectHeroSkill(h, AdventurerConfig.FlashPowderAbilId);
      var beforeLvl = GetHeroLevel(h);
      var beforeQ = GetUnitAbilityLevel(h, AdventurerConfig.BlunderbussId);
      UnitStripHeroLevel(h, 1);
      var afterStripLvl = GetHeroLevel(h);
      SetHeroLevel(h, beforeLvl, false);
      if (GetUnitAbilityLevel(h, AdventurerConfig.BlunderbussId) < beforeQ)
      {
        SelectHeroSkill(h, AdventurerConfig.BlunderbussId);
      }

      _spawned.Add(h);
      Say(p, "|cffffcc00bt7 (T7 level loss):|r " + I2S(beforeLvl) + " -> " + I2S(afterStripLvl)
             + " -> " + I2S(GetHeroLevel(h)) + ", Q level " + I2S(beforeQ) + " -> "
             + I2S(GetUnitAbilityLevel(h, AdventurerConfig.BlunderbussId)));
    }

    // T8: CP capture redirect diagnostic (wired to ControlPointManager in Stop 2)
    private static void RunBt8(player p)
    {
      Say(p, "|cffffcc00bt8 (T8 capture hook):|r ControlPointManager.ResolveCaptureOwner & CaptureDamageFactor active (liberated="
             + I2S(Slot.Liberation.LiberationsCount) + ").");
    }

    private static void TestPost(player p, string args)
    {
      var sp = args.IndexOf(' ');
      var code = sp > 0 ? args.Substring(0, sp) : args;
      var slot = sp > 0 ? S2I(args.Substring(sp + 1)) - 1 : GetPlayerId(p);
      if (slot < 0 || slot >= 24) slot = GetPlayerId(p);
      var inst = ContractEngine.Post(Player(slot), code, "open_doors", true);
      Say(p, inst != null
        ? "|cffffcc00-testkit post:|r posted No. " + I2S(inst.Id) + " (" + code + ") for P" + I2S(slot + 1) + "."
        : "|cffff6600-testkit post:|r failed for '" + code + "' (check Brann human active & contract code).");
    }

    private static void TestBoss(player p, string args)
    {
      var sp = args.IndexOf(' ');
      var id = (sp > 0 ? args.Substring(0, sp) : args).ToLower();
      var tier = sp > 0 ? S2I(args.Substring(sp + 1)) - 1 : 0;
      if (tier < 0) tier = 0;
      if (tier > 3) tier = 3;

      BossEncounter enc = null;
      if (id == "b1" || id == "ironaya") enc = BossesStop2.WakeIronaya(tier);
      else if (id == "b2" || id == "stitches") enc = BossesStop2.WakeStitches(0, tier);
      else if (id == "b3" || id == "thermaplugg") enc = BossesStop2.WakeThermaplugg(tier);
      else if (id == "b4" || id == "immolthar") enc = BossImmolthar.Wake(sp > 0 ? tier : 1);
      else if (id == "b11" || id == "b11a" || id == "sivara") enc = BossesStop2.WakeSivara();
      else if (id == "b11b" || id == "behemoth")
      {
        var tickB = Features.BrannNewBosses ? (System.Action<BossEncounter>)BossesStop3.TickBehemoth : null;
        enc = BossFrame.Spawn("B11b", "Blackwater Behemoth", AdventurerConfig.BossBehemothId, 3, false, false,
          Dungeons.BrannDungeons.BehemothX, Dungeons.BrannDungeons.BehemothY, 800f, AdventurerConfig.CoreBehemothId,
          "b11b.wake", "b11b.bar", "b11b.die", tickB, _ => BossesStop3.CleanupBehemoth());
        if (Features.BrannNewBosses && enc != null) BossesStop3.InitBehemoth(enc);
      }
      else if (id == "b12" || id == "sjonnir")
      {
        var tickS = Features.BrannNewBosses ? (System.Action<BossEncounter>)BossesStop3.TickSjonnir : null;
        enc = BossFrame.Spawn("B12", "Sjonnir the Ironshaper", AdventurerConfig.BossSjonnirId, 3, false, false,
          TombAndSide.TombX, TombAndSide.TombY, 380f, 0, "b12.wake", "b12.bar", "b12.die", tickS,
          _ => BossesStop3.CleanupSjonnir());
        if (Features.BrannNewBosses && enc != null) BossesStop3.InitSjonnir(enc);
      }

      if (enc != null && GetLocalPlayer() == p)
      {
        PanCameraToTimed(enc.HomeX, enc.HomeY, 0.2f);
        PingMinimap(enc.HomeX, enc.HomeY, 6f);
      }

      Say(p, enc != null
        ? "|cffffcc00-testkit boss:|r spawned " + enc.Name + " (Tier " + I2S(enc.Tier + 1)
          + ") at (" + I2S(R2I(enc.HomeX)) + ", " + I2S(R2I(enc.HomeY)) + ")."
        : "|cffff6600-testkit boss:|r use b1/ironaya, b2/stitches, b3/thermaplugg, b4/immolthar, b11/sivara, b11b/behemoth, or b12/sjonnir [tier 1..4].");
    }

    // T9: Impostor on P22 ("NPC Events", index 21), passive to good players
    private static void RunBt9(player p, float x, float y)
    {
      var slot = Player(AdventurerConfig.ImpostorSlot);
      SetPlayerAlliance(slot, p, ALLIANCE_PASSIVE, true);
      SetPlayerAlliance(p, slot, ALLIANCE_PASSIVE, true);
      var imp = CreateUnit(slot, AdventurerConfig.BrannHeroId, x + 220f, y, 270f);
      BlzSetHeroProperName(imp, "Brann Bronzebeard");
      _spawned.Add(imp);
      Say(p, "|cffffcc00bt9 (T9 impostor):|r spawned P22 Brann copy (passive to you). Check that your units ignore him.");
    }

    private static AiRepeat _brannAllRepeat;
    private static int _brannAllStep;
    private static int _brannAllPass;
    private static int _brannAllFail;

    // 0.89.2: unattended in-game sweep of digs, contracts, and bosses logged to dump (Section 12).
    private static void StartBrannAll(player p)
    {
      if (!AdventurerState.IsHuman || !AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        Say(p, "|cffff6600-testkit brannall:|r requires a living human Brann.");
        return;
      }

      _brannAllRepeat?.Stop();
      _brannAllStep = 0;
      _brannAllPass = 0;
      _brannAllFail = 0;
      AiApi.LogPin("brannall start");
      Say(p, "|cffffcc00-testkit brannall:|r starting unattended sweep (results go to dump).");

      _brannAllRepeat = AiApi.Every("testkit brannall", 1.5f, () => StepBrannAll(p));
    }

    private static void StepBrannAll(player p)
    {
      if (!AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        _brannAllRepeat?.Stop();
        _brannAllRepeat = null;
        AiApi.LogPin("brannall aborted: hero dead");
        return;
      }

      ContractCatalogue.EnsureLoaded();
      var totalContracts = ContractCatalogue.All.Count;
      var totalDigs = Anchors.SiteCount;
      var step = _brannAllStep++;

      if (step < totalDigs)
      {
        var name = Anchors.SiteNames[step];
        var ok = Dig.StartDigBySiteName(name);
        if (ok)
        {
          Dig.CancelActive();
          _brannAllPass++;
        }
        else
        {
          _brannAllFail++;
          AiApi.LogPin("brannall FAIL dig=" + name);
        }

        return;
      }

      var cIdx = step - totalDigs;
      if (cIdx < totalContracts)
      {
        var def = ContractCatalogue.All[cIdx];
        var client = FindFirstGoodPlayer();
        if (client != null)
        {
          var inst = ContractEngine.Post(client, def.Code, "", true);
          if (inst != null)
          {
            var accepted = ContractEngine.Accept(inst.Id);
            if (accepted)
            {
              ContractEngine.EndContract(inst, ContractStatus.Void);
              _brannAllPass++;
            }
            else
            {
              ContractEngine.EndContract(inst, ContractStatus.Void);
              _brannAllFail++;
              AiApi.LogPin("brannall FAIL accept=" + def.Code);
            }
          }
          else
          {
            AiApi.LogPin("brannall SKIP post=" + def.Code);
          }
        }

        return;
      }

      var bIdx = cIdx - totalContracts;
      if (bIdx < 5)
      {
        BossEncounter enc = null;
        if (bIdx == 0) enc = BossesStop2.WakeIronaya(0);
        else if (bIdx == 1) enc = BossesStop2.WakeStitches(0, 0);
        else if (bIdx == 2) enc = BossesStop2.WakeThermaplugg(0);
        else if (bIdx == 3) enc = BossImmolthar.Wake(1);
        else if (bIdx == 4) enc = BossesStop2.WakeSivara();
        if (enc != null)
        {
          _brannAllPass++;
          BossFrame.ResetForTest();
        }
        else
        {
          _brannAllFail++;
          AiApi.LogPin("brannall FAIL boss=" + I2S(bIdx));
        }

        return;
      }

      _brannAllRepeat?.Stop();
      _brannAllRepeat = null;
      var msg = "brannall done: pass=" + I2S(_brannAllPass) + " fail=" + I2S(_brannAllFail);
      AiApi.LogPin(msg);
      Say(p, "|cffffcc00-testkit brannall:|r " + msg);
    }

    private static player FindFirstGoodPlayer()
    {
      for (var i = 0; i < 24; i++)
      {
        var q = Player(i);
        if (Slot.Diplomacy.MayHire(q))
        {
          return q;
        }
      }

      return null;
    }

    // T10: BlzSetAbility...LevelField readback test
    private static void RunBt10(player p, float x, float y)
    {
      var h = CreateUnit(p, AdventurerConfig.BrannHeroId, x, y, 270f);
      SetHeroLevel(h, 5, false);
      SelectHeroSkill(h, AdventurerConfig.BlunderbussId);
      var abil = BlzGetUnitAbility(h, AdventurerConfig.BlunderbussId);
      var before = BlzGetAbilityRealLevelField(abil, ABILITY_RLF_CAST_RANGE, 0);
      BlzSetAbilityRealLevelField(abil, ABILITY_RLF_CAST_RANGE, 0, before + 150f);
      var after = BlzGetAbilityRealLevelField(abil, ABILITY_RLF_CAST_RANGE, 0);
      _spawned.Add(h);
      Say(p, "|cffffcc00bt10 (T10 ability field):|r Blunderbuss range before=" + R2S(before) + " after=" + R2S(after));
    }
  }
}
