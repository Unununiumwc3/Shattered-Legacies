using System.Collections.Generic;
using MacroTools.Legends;
using MacroTools.PreplacedWidgets;
using WCSharp.Shared.Data;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Testing
{
  // 0.72.0: "-testkit [kits|items|foes|dalaran|council]" -- a debug command (AiApi.RegisterDebugCommand: only where
  // the bot's control commands work, never in a release build). Spawns, beside the typing player's camera, what a
  // content port changed, so one short session checks it all instead of a full game:
  //   kits  : the heroes / units whose abilities were ported from WL 5.0.4 (level 10, full mana) -- default
  //   items : the new / changed artifacts
  //   foes  : 8 Neutral Hostile footmen to cast on
  //   dalaran (0.73.0, bundle 2): the Power Generator is handed to the typing player with Antonidas beside it
  //           (Dalaran Shield), two Farmers + 1500 gold / 600 lumber to build the two Way Gates, Teleportation
  //           researched and three Geomancers (caster teleport)
  //   council (0.91.4): The Dark Prophet (OZxj) and Lady Vashj (Hvsh) at level 10 with their skill points free
  //           (-autopilot off, or the bot spends them). Learn Wise Council by hand, level 1, then level 2. The 0.91.3
  //           freeze was the engine stuck in an endless tech check on Wise Council of The Dark Prophet
  //           (tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md); bots no longer learn it (AiHeroSkills.NeverLearn).
  //           If learning it by hand freezes the game too, the ability data has to change for human players as well.
  //           One hero per session: a freeze ends the session.
  // Update the lists with every port bundle (docs/WARCRAFT_LEGACIES_UPSTREAM.md names the bundle).
  public static class TestKit
  {
    private const int HeroLevel = 10;

    public static void Setup()
    {
      AiApi.RegisterDebugCommand("-testkit", OnCommand);
    }

    // bundle 1 (0.72.0): hero kits whose buttons did nothing in 0.69-0.71, plus Malfurion's WL 5.0.4 kit
    private static List<LegendaryHero> Heroes()
    {
      return new List<LegendaryHero>
      {
        AllLegends.Sentinels.Tyrande,   // Lunar Sanctuary; Bow of Elune's Grace
        AllLegends.Sentinels.Naisha,    // Glaive Trap, Watcher's Focus
        AllLegends.Quel.Anasterian,     // Sunfire Barrage
        AllLegends.Scourge.Rivendare,   // Corruption Mine
        AllLegends.Scourge.Kelthuzad,   // Soulseeker
        AllLegends.Druids.Cenarius,     // Tree of Renewal, Lord of the Forest, Master of Nature progression
        AllLegends.Druids.Malfurion,    // Emerald Dream, Seed of Rebirth
        AllLegends.Dalaran.Antonidas,   // Arcane Cataclysm
        AllLegends.FelHorde.Teron       // Gorefiend's Truncheon
      };
    }

    private static readonly int[] Units =
    {
      UNIT_H04L_PRIESTESS_OF_THE_MOON_SENTINELS_ELITE, // Light of the Goddess, Mass Wind Walk, Elune's Protection, Moonlit Arrows
      UNIT_H045_WARDEN_SENTINELS_ELITE,                // Spirit of Vengeance
      UNIT_E03H_HEARTWOOD_ANCIENT_DRUIDS_ELITE,        // Undying Grove, Spirits of the Forest, Root Tap
      UNIT_E00N_KEEPER_OF_THE_GROVE_DRUIDS_ELITE       // Living Wall
    };

    private static readonly int[] Items =
    {
      ITEM_I026_SOULSEEKER, ITEM_I027_GOREFIEND_S_TRUNCHEON, ITEM_I028_BOW_OF_ELUNE_S_GRACE, Timelines.Factions.TwilightHammer.QuestWindseeker.HammerOfTwilight
    };

    private static void OnCommand()
    {
      var p = GetTriggerPlayer();
      var msg = GetEventPlayerChatString();
      var what = msg.Length > 9 ? msg.Substring(9) : "kits";
      var x = GetCameraTargetPositionX();
      var y = GetCameraTargetPositionY();
      if (what == "flyers")
      {
        Flyers(p, x, y);
      }
      else if (what == "dalaran")
      {
        Dalaran(p, x, y);
      }
      else if (what == "council")
      {
        var heroes = new[] { FourCC("OZxj"), FourCC("Hvsh") };
        for (var i = 0; i < heroes.Length; i++)
        {
          var u = CreateUnit(p, heroes[i], x + 200f * i, y, 270f);
          SetHeroLevel(u, HeroLevel, false);
          SetUnitState(u, UNIT_STATE_MANA, GetUnitState(u, UNIT_STATE_MAX_MANA));
        }
      }
      else if (what == "garek")
      {
        Garek(p, x, y);
      }
      else if (what == "marrowgar")
      {
        Marrowgar(p, x, y);
      }
      else if (what == "items")
      {
        for (var i = 0; i < Items.Length; i++)
        {
          CreateItem(Items[i], x + 120f * i, y - 200f);
        }
      }
      else if (what == "foes")
      {
        for (var i = 0; i < 8; i++)
        {
          CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), x + 600f + 80f * (i % 4), y + 80f * (i / 4), 180f);
        }
      }
      else
      {
        var heroes = Heroes();
        for (var i = 0; i < heroes.Count; i++)
        {
          var type = heroes[i]?.UnitType ?? 0;
          if (type == 0)
          {
            continue;
          }

          var u = CreateUnit(p, type, x + 150f * (i % 5), y + 150f * (i / 5), 270f);
          if (IsUnitType(u, UNIT_TYPE_HERO))
          {
            SetHeroLevel(u, HeroLevel, false);
          }

          SetUnitState(u, UNIT_STATE_MANA, GetUnitState(u, UNIT_STATE_MAX_MANA));
        }

        for (var i = 0; i < Units.Length; i++)
        {
          var u = CreateUnit(p, Units[i], x + 150f * i, y - 300f, 270f);
          SetUnitState(u, UNIT_STATE_MANA, GetUnitState(u, UNIT_STATE_MAX_MANA));
        }
      }

      DisplayTimedTextToPlayer(p, 0, 0, 10, "-testkit " + what + ": spawned (kits = WL 5.0.4 hero kits, items = "
        + "artifacts, foes = 8 hostile footmen, flyers = unflyable-terrain test [hgry + zeppelin + Footman/Rifleman/Ensnare/Web], "
        + "dalaran = shield, Way Gates, caster teleport, council = Wise Council heroes: learn it to level 2 by hand, garek = Garek Bandarion [3.0 map only], "
        + "marrowgar = level 10 Lord Marrowgar + 8 hostile footmen)");
    }

    // 0.88.3: Garek Bandarion (UZgk) exists only in the map built with "--variant patch3". Skill points are free: learn
    // every skill to level 2 by hand. Behind him the unchanged 3.0 units that could be him, with their ids, and foes.
    private static void Garek(player p, float x, float y)
    {
      var garek = CreateUnit(p, FourCC("UZgk"), x, y, 270f);
      if (garek == null || GetUnitTypeId(garek) == 0)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 20, "Garek (UZgk) does not exist here: build the map with --variant patch3.");
      }
      else
      {
        SetHeroLevel(garek, HeroLevel, false);
        SetUnitState(garek, UNIT_STATE_MANA, GetUnitState(garek, UNIT_STATE_MAX_MANA));
      }

      var forms = new[] { "Ugrk", "Ugr2", "Ugr3", "Hctl", "Hct1", "Hctr", "Uctl", "Npal" };
      for (var i = 0; i < forms.Length; i++)
      {
        var u = CreateUnit(p, FourCC(forms[i]), x - 600f + 170f * i, y + 350f, 270f);
        var found = u != null && GetUnitTypeId(u) != 0;
        DisplayTimedTextToPlayer(p, 0, 0, 60, I2S(i + 1) + ". " + forms[i] + ": "
          + (found ? GetHeroProperName(u) + " (" + GetUnitName(u) + ")" : "missing"));
      }

      for (var i = 0; i < 6; i++)
      {
        CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), x - 200f + 80f * i, y - 700f, 90f);
      }
    }

    // 0.88.3: Lord Marrowgar (UZaa) at level 10 with full mana and free skill points (learn every skill to level 2+
    // by hand, test Q Bone Spike, W Cold Flame, E Bone Splice, innate Bone Armor, and R Bone Storm) + 8 hostile footmen.
    private static void Marrowgar(player p, float x, float y)
    {
      var hero = CreateUnit(p, MarrowgarEvent.MarrowgarId, x, y, 270f);
      if (hero != null && GetUnitTypeId(hero) != 0)
      {
        SetHeroLevel(hero, HeroLevel, false);
        SetUnitState(hero, UNIT_STATE_MANA, GetUnitState(hero, UNIT_STATE_MAX_MANA));
      }

      for (var i = 0; i < 8; i++)
      {
        CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), x + 360f + 70f * (i % 4), y - 70f + 70f * (i / 4), 180f);
      }
    }

    // 0.82.0 (TODO C6): one-unit walking-flyer test -- Gryphon Rider (hgry: umvt=foot, utar=air) vs ground melee
    // (Footman), anti-air (Rifleman), Ensnare (Raider), and Web (Crypt Fiend).
    // 0.83.2: the unflyable-terrain version -- a stock Gryphon Rider (a real flyer) that may not cross water or cliffs,
    // and a Goblin Zeppelin that flies its sky lane over them (Terrain/SkyLanes.cs).
    private static void Flyers(player p, float x, float y)
    {
      var gryphon = CreateUnit(p, FourCC("hgry"), x, y, 0f);
      CreateUnit(p, FourCC("n065"), x, y - 160f, 0f);   // Green Dragon (ucar=5)
      CreateUnit(p, Objects088.KalecgosDragon, x, y + 160f, 0f); // Kalecgos Dragon Form (ucar=5, utar=air)
      CreateUnit(p, FourCC("UZwx"), x + 160f, y + 160f, 0f); // Deathwing (ucar=5, ACmi Spell Immune)
      CreateUnit(p, FourCC("hbot"), x - 200f, y - 160f, 0f); // Transport Ship (native + AirTransport check)
      CreateUnit(p, FourCC("nzep"), x - 200f, y, 0f);
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      SetPlayerTechResearched(hostile, FourCC("Rens"), 1);
      SetPlayerTechResearched(hostile, FourCC("Ruwb"), 1);
      CreateUnit(hostile, FourCC("hfoo"), x + 450f, y + 120f, 180f); // Footman (melee)
      CreateUnit(hostile, FourCC("hrif"), x + 450f, y + 40f, 180f);  // Rifleman (anti-air)
      CreateUnit(hostile, FourCC("orai"), x + 450f, y - 40f, 180f);  // Raider (Ensnare)
      CreateUnit(hostile, FourCC("ucry"), x + 450f, y - 120f, 180f); // Crypt Fiend (Web)
      DisplayTimedTextToPlayer(p, 0, 0, 18,
        "|cffffcc00C6 Flyer Test:|r hgry, Green Dragon (n065), Kalecgos Dragon (EZn1), Deathwing (UZwx), Transport Ship (hbot) and Zeppelin spawned (UNIT_TYPE_FLYING="
        + (IsUnitType(gryphon, UNIT_TYPE_FLYING) ? "1" : "0") + ", MoveType=" + I2S((int)gryphon.MoveType)
        + "). Test coastal hbot boarding + Unload Flyers [E] across water, ground pathing, Footman/Rifleman/Ensnare/Web, and zeppelin sky lanes.");
    }

    private static void Dalaran(player p, float x, float y)
    {
      if (AllPreplacedWidgets.Units.TryGetAll(UNIT_N0DS_POWER_GENERATOR, out var gens) && gens.Count > 0)
      {
        var gen = gens[0];
        ShowUnit(gen, true);
        SetUnitOwner(gen, p, true);
        AllLegends.Dalaran.Antonidas.ForceCreate(p, new Point(GetUnitX(gen) + 120f, GetUnitY(gen) - 120f), 90f);
        SetUnitState(AllLegends.Dalaran.Antonidas.Unit, UNIT_STATE_MANA, GetUnitState(AllLegends.Dalaran.Antonidas.Unit, UNIT_STATE_MAX_MANA));
      }

      for (var i = 0; i < 2; i++)
      {
        CreateUnit(p, UNIT_H022_FARMER_DALARAN_WORKER, x + 150f * i, y, 270f);
      }

      SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + 1500);
      SetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(p, PLAYER_STATE_RESOURCE_LUMBER) + 600);
      SetPlayerTechResearched(p, UPGRADE_RDTP_TELEPORTATION_DALARAN, 1);
      for (var i = 0; i < 3; i++)
      {
        var u = CreateUnit(p, UNIT_H02D_GEOMANCER_DALARAN, x + 150f * i, y - 300f, 270f);
        SetUnitState(u, UNIT_STATE_MANA, GetUnitState(u, UNIT_STATE_MAX_MANA));
      }
    }
  }
}
