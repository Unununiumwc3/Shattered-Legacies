using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.5: Brann Field Waystations anchored to 12 iconic unrescued decorative Neutral Passive buildings
  // (e.g. Thandol Span Barracks hbar & Lumber Mill hlum, Burning Steppes Forge hbla, Arathi Windmill h00I, etc.)
  // plus Yak (Otch) in Mulgore. Leaves all 17 Goblin Shops and all faction rescue buildings untouched!
  internal static class Waystations
  {
    private const int RoleCheckpoint = 0;
    private const int RoleAcademy = 1;
    private const int RoleMerc = 2;

    private sealed class WaystationDef
    {
      internal string Id;
      internal string Name;
      internal string WorldTitle;
      internal float X;
      internal float Y;
      internal int Role;
      internal string PerkId = "";
      internal string PerkName = "";
      internal string PerkDesc = "";
      internal int PerkGold;
      internal bool Discovered;
      internal bool PerkLearned;
      internal float NextFlaskSec;
      internal unit Building;
      internal effect MarkerFx;
    }

    private static List<WaystationDef> _sites = new();
    private static bool _worldSetup;
    private static AiRepeat _tickTask;
    private static trigger _selectTrig;
    private static unit _activeMerc;
    private static float _yakNextStrideSec;
    private static bool _yakStrideActive;
    private static unit _yakUnit;
    private static effect _yakFx;

    internal static int DiscoveredCount;
    internal static bool HasTrapBonus;      // Thandol Lumber Mill: +25% Steel Trap dmg
    internal static bool HasMountBonus;     // Arathi Windmill: +10% Mount speed
    internal static bool HasCooldownBonus;  // Outland Forge: -10% Bear & Air Strike CD
    internal static bool HasSurveyBonus;    // Mulgore Camp: +20% Survey & Dig tolerance

    internal static float TrapDamageFactor() => HasTrapBonus ? 1.25f : 1.0f;
    internal static float MountSpeedFactor() => HasMountBonus ? 1.10f : 1.0f;
    internal static float CooldownFactor() => HasCooldownBonus ? 0.90f : 1.0f;
    internal static float DigRadiusFactor() => HasSurveyBonus ? 1.20f : 1.0f;

    internal static void Setup()
    {
      SetupWorld();
      SetupBrann();
    }

    // 0.89.5: Always-visible world conversion -- finds and renames the 12 actual preplaced Neutral Passive buildings
    // (Kasernes hbar, Lumber Mill hlum, Forges hbla, Windmill, Merc Posts) plus Yak (Otch) in every game.
    internal static void SetupWorld()
    {
      if (_worldSetup)
      {
        return;
      }

      _worldSetup = true;
      AdventurerConfig.EnsureIds();

      // 6 Field Academies (one-time permanent upgrades on decorative neutral buildings)
      Add("ws_thandol_bar", "Thandol Span Barracks", 15200f, -608f, RoleAcademy,
        "range", "Marksman's Drills", "+50 Attack Range & +1 Armor permanently", 60);
      Add("ws_thandol_lum", "Thandol Span Lumber Mill", 16256f, -768f, RoleAcademy,
        "trap", "Serrated Mechanics", "+25% Steel Trap burst & bleed damage permanently", 60);
      Add("ws_steppes_forge", "Burning Steppes Forge", 14624f, -8608f, RoleAcademy,
        "dmg", "Dark Iron Rifling", "+4 Attack Damage permanently", 70);
      Add("ws_arathi_mill", "Arathi Windmill", 15168f, 2560f, RoleAcademy,
        "mount", "Tailwind Saddles", "+10% Ram & Gryphon mount speed permanently", 50);
      Add("ws_outland_forge", "Outland Field Smithy", 2720f, -26848f, RoleAcademy,
        "cd", "Nether-Tuned Gears", "-10% Bear & Air Strike cooldowns permanently", 80);
      Add("ws_mulgore_camp", "Mulgore Nomad Camp", -13024f, -4256f, RoleAcademy,
        "survey", "Plainsman's Compass", "+20% Dig & Survey tolerance permanently", 50);

      // 4 Utility Mercenary Posts (temporary non-army helpers: Sapper / Scout Balloon / Apothecary)
      Add("ws_hillsbrad", "Hillsbrad Outpost", 17056f, 2528f, RoleMerc, "", "", "", 0);
      Add("ws_stv_hut", "Stranglethorn Field Camp", 13824f, -20288f, RoleMerc, "", "", "", 0);
      Add("ws_ratchet_lab", "Ratchet Tinkery", -10752f, -3520f, RoleMerc, "", "", "", 0);
      Add("ws_everlook_lab", "Winterspring Tinkery", -8960f, 8128f, RoleMerc, "", "", "", 0);

      // 2 Forward Rest & Revive Checkpoints
      Add("ws_lordamere", "Lordamere Garrison", 8480f, 6816f, RoleCheckpoint, "", "", "", 0);
      Add("ws_havenshire", "Havenshire Smithy", 21216f, 8992f, RoleCheckpoint, "", "", "", 0);

      // Yak (Otch) Easter Egg in Mulgore/Barrens (-12787, -3417): convert the real preplaced Yak unit directly
      _yakUnit = FindPreplacedPassive(-12787f, -3417f, FourCC("Otch"));
      if (_yakUnit != null)
      {
        BlzSetUnitName(_yakUnit, "Yak, the Nomad Guide (Explorers' League)");
        SetUnitInvulnerable(_yakUnit, true);
        _yakFx = AddSpecialEffectTarget("Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl",
          _yakUnit, "origin");
      }
    }

    // Brann-only interactivity: clicking any converted Neutral Passive building or Yak opens its menu for human Brann.
    internal static void SetupBrann()
    {
      SetupWorld();
      if (_tickTask != null || !AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      // Add Brann-only overhead markers on the converted buildings & Yak
      for (var i = 0; i < _sites.Count; i++)
      {
        var s = _sites[i];
        if (s.Building != null && GetUnitTypeId(s.Building) != 0 && s.MarkerFx == null)
        {
          var path = GetLocalPlayer() == AdventurerState.Owner
            ? "Objects\\RandomObject\\RandomObject.mdl"
            : "";
          s.MarkerFx = AddSpecialEffectTarget(path, s.Building, "overhead");
          BlzSetSpecialEffectScale(s.MarkerFx, 1.35f);
          BlzSetSpecialEffectColor(s.MarkerFx, 110, 215, 255);
        }
      }

      if (_selectTrig == null)
      {
        _selectTrig = CreateTrigger();
        TriggerRegisterPlayerUnitEvent(_selectTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SELECTED, null);
        TriggerAddAction(_selectTrig, () => AiApi.Safe("brann waystation select", OnUnitSelected));
      }

      _tickTask = AiApi.Every("brann waystations", 1f, Tick);
    }

    private static unit FindPreplacedPassive(float x, float y, int preferredType)
    {
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, 260f, null);
      unit best = null;
      var bestDistSq = 260f * 260f + 1f;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) != passive || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var tid = GetUnitTypeId(u);
        if (preferredType != 0 && tid != preferredType)
        {
          continue;
        }

        if (preferredType == 0 && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var d2 = AdventurerUtil.DistSq(GetUnitX(u), GetUnitY(u), x, y);
        if (d2 < bestDistSq)
        {
          bestDistSq = d2;
          best = u;
        }
      }

      DestroyGroup(g);
      return best;
    }

    private static void OnUnitSelected()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      var u = GetTriggerUnit();
      if (u == null)
      {
        return;
      }

      if (_yakUnit != null && u == _yakUnit)
      {
        var hero = AdventurerState.Hero;
        if (!AdventurerUtil.IsAlive(hero))
        {
          return;
        }

        if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), GetUnitX(_yakUnit), GetUnitY(_yakUnit)) > 600f * 600f)
        {
          Tell.NoteBrann("Walk Brann closer to |cffffcc00Yak, the Nomad Guide|r in Mulgore for remote Smith Recipe forging, Field Flask refill, and Nomad's Stride (+15% MS).");
          return;
        }

        OnTalkYak();
        return;
      }

      for (var i = 0; i < _sites.Count; i++)
      {
        var s = _sites[i];
        if (s.Building == u)
        {
          OpenMenu(s);
          return;
        }
      }
    }

    internal static void ClearAll()
    {
      _tickTask?.Stop();
      _tickTask = null;
      for (var i = 0; i < _sites.Count; i++)
      {
        if (_sites[i].MarkerFx != null)
        {
          DestroyEffect(_sites[i].MarkerFx);
          _sites[i].MarkerFx = null;
        }
      }

      if (_activeMerc != null && GetUnitTypeId(_activeMerc) != 0)
      {
        RemoveUnit(_activeMerc);
      }

      _activeMerc = null;
    }

    private static void Add(string id, string name, float x, float y, int role,
      string perkId, string perkName, string perkDesc, int perkGold)
    {
      var suffix = role == RoleAcademy ? " (League Academy)"
        : role == RoleMerc ? " (League Merc Post)"
        : " (League Waystation)";
      var def = new WaystationDef
      {
        Id = id,
        Name = name,
        WorldTitle = name + suffix,
        X = x,
        Y = y,
        Role = role,
        PerkId = perkId,
        PerkName = perkName,
        PerkDesc = perkDesc,
        PerkGold = perkGold,
        Building = FindPreplacedPassive(x, y, 0)
      };

      if (def.Building != null)
      {
        BlzSetUnitName(def.Building, def.WorldTitle);
        SetUnitInvulnerable(def.Building, true);
      }

      _sites.Add(def);
    }

    private static void Tick()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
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

      for (var i = 0; i < _sites.Count; i++)
      {
        var s = _sites[i];
        if (AdventurerUtil.DistSq(hx, hy, s.X, s.Y) > 360f * 360f)
        {
          continue;
        }

        if (!s.Discovered)
        {
          s.Discovered = true;
          DiscoveredCount++;
          AddHeroXP(hero, 150, true);
          AdventurerUtil.AddGold(AdventurerState.Owner, 25);
          Cue.Play(Cue.StepDone, AdventurerState.Owner);
          AdventurerUtil.FloatText(hx, hy, "Discovered " + s.Name + "! (+150 XP, +25g)", 140, 235, 255, 2.4f);
          Tell.NoteBrann("Discovered Field Waystation: |cffffcc00" + s.Name + "|r (" + I2S(DiscoveredCount) + "/12). Click the building directly to interact!");
        }

        // Gentle field rest healing (+25 HP/s, +10 MP/s) + 2-min flask refill
        var maxHp = GetUnitState(hero, UNIT_STATE_MAX_LIFE);
        var curHp = GetUnitState(hero, UNIT_STATE_LIFE);
        if (curHp < maxHp)
        {
          var nextHp = curHp + 25f;
          SetUnitState(hero, UNIT_STATE_LIFE, nextHp < maxHp ? nextHp : maxHp);
        }

        var maxMp = GetUnitState(hero, UNIT_STATE_MAX_MANA);
        var curMp = GetUnitState(hero, UNIT_STATE_MANA);
        if (curMp < maxMp)
        {
          var nextMp = curMp + 10f;
          SetUnitState(hero, UNIT_STATE_MANA, nextMp < maxMp ? nextMp : maxMp);
        }

        var bear = AdventurerState.WatcherUnit;
        if (AdventurerUtil.IsAlive(bear) && AdventurerUtil.DistSq(GetUnitX(bear), GetUnitY(bear), s.X, s.Y) <= 500f * 500f)
        {
          var bMax = GetUnitState(bear, UNIT_STATE_MAX_LIFE);
          var bCur = GetUnitState(bear, UNIT_STATE_LIFE);
          if (bCur < bMax)
          {
            var bNext = bCur + 30f;
            SetUnitState(bear, UNIT_STATE_LIFE, bNext < bMax ? bNext : bMax);
          }
        }

        if (AdventurerState.Clock >= s.NextFlaskSec)
        {
          s.NextFlaskSec = AdventurerState.Clock + 120f;
          Loadout.RefillFieldFlask(hero, false);
        }
      }
    }

    private static void OpenMenu(WaystationDef s)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || AdventurerState.Owner == null)
      {
        return;
      }

      if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), s.X, s.Y) > 600f * 600f)
      {
        var info = s.Role == RoleAcademy
          ? "teaches " + s.PerkName + " (" + I2S(s.PerkGold) + "g: " + s.PerkDesc + ")"
          : s.Role == RoleMerc
            ? "hires Utility Mercs (Sapper / Scout Balloon / Apothecary)"
            : "sets a 10g Forward Revive Checkpoint & refills Field Flask";
        Tell.NoteBrann("Walk Brann closer to |cffffcc00" + s.WorldTitle + "|r (" + info + ").");
        return;
      }

      var d = DialogCreate();
      DialogSetMessage(d, s.Name);
      var btnHearth = DialogAddButton(d, "Set Forward Revive Checkpoint (10g)", 0);
      button btnPerk = null;
      button btnSapper = null;
      button btnScout = null;
      button btnMedic = null;

      if (s.Role == RoleAcademy && !s.PerkLearned)
      {
        btnPerk = DialogAddButton(d, "Learn " + s.PerkName + " (" + I2S(s.PerkGold) + "g) - " + s.PerkDesc, 0);
      }
      else if (s.Role == RoleMerc)
      {
        btnSapper = DialogAddButton(d, "Hire Goblin Sapper (50g, 90s - blasts rocks & boss shields)", 0);
        btnScout = DialogAddButton(d, "Hire Scout Balloon (45g, 90s - flying True Sight)", 0);
        btnMedic = DialogAddButton(d, "Hire Field Apothecary (55g, 90s - heals Brann & Bear)", 0);
      }

      DialogAddButton(d, "Close", 27);
      var trig = CreateTrigger();
      TriggerRegisterDialogEvent(trig, d);
      TriggerAddAction(trig, () =>
      {
        var clicked = GetClickedButton();
        DialogDisplay(AdventurerState.Owner, d, false);
        DialogClear(d);
        DialogDestroy(d);
        DisableTrigger(trig);
        AdventurerUtil.Defer("brann ws dlg rm", () => DestroyTrigger(trig));

        if (clicked == btnHearth)
        {
          BuyCheckpoint(s);
        }
        else if (btnPerk != null && clicked == btnPerk)
        {
          BuyAcademyPerk(s);
        }
        else if (btnSapper != null && clicked == btnSapper)
        {
          HireMerc(s, FourCC("ngsp"), "Goblin Sapper", 50, false);
        }
        else if (btnScout != null && clicked == btnScout)
        {
          HireMerc(s, FourCC("nzep"), "Scout Balloon", 45, true);
        }
        else if (btnMedic != null && clicked == btnMedic)
        {
          HireMerc(s, FourCC("hmpr"), "Field Apothecary", 55, false);
        }
      });
      DialogDisplay(AdventurerState.Owner, d, true);
    }

    private static void BuyCheckpoint(WaystationDef s)
    {
      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < 10)
      {
        AdventurerUtil.FloatError(AdventurerState.Hero, "Needs 10 gold");
        return;
      }

      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, gold - 10);
      AdventurerState.LastWorkshopX = s.X;
      AdventurerState.LastWorkshopY = s.Y;
      AdventurerState.LastWorkshopName = s.Name;
      Cue.Play(Cue.StepDone, AdventurerState.Owner);
      Tell.NoteBrann("Forward Revive Checkpoint set to |cffffcc00" + s.Name + "|r!");
    }

    private static void BuyAcademyPerk(WaystationDef s)
    {
      var hero = AdventurerState.Hero;
      if (s.PerkLearned || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < s.PerkGold)
      {
        AdventurerUtil.FloatError(hero, "Needs " + I2S(s.PerkGold) + " gold");
        return;
      }

      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, gold - s.PerkGold);
      s.PerkLearned = true;
      if (s.PerkId == "range")
      {
        BlzSetUnitWeaponRealField(hero, UNIT_WEAPON_RF_ATTACK_RANGE, 0, BlzGetUnitWeaponRealField(hero, UNIT_WEAPON_RF_ATTACK_RANGE, 0) + 50f);
        BlzSetUnitRealField(hero, UNIT_RF_DEFENSE, BlzGetUnitRealField(hero, UNIT_RF_DEFENSE) + 1f);
      }
      else if (s.PerkId == "dmg")
      {
        BlzSetUnitBaseDamage(hero, BlzGetUnitBaseDamage(hero, 0) + 4, 0);
      }
      else if (s.PerkId == "trap") HasTrapBonus = true;
      else if (s.PerkId == "mount") HasMountBonus = true;
      else if (s.PerkId == "cd") HasCooldownBonus = true;
      else if (s.PerkId == "survey") HasSurveyBonus = true;

      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl", GetUnitX(hero), GetUnitY(hero)));
      Cue.Play(Cue.StepDone, AdventurerState.Owner);
      Tell.NoteBrann("Learned |cffffcc00" + s.PerkName + "|r: " + s.PerkDesc + "!");
    }

    private static void HireMerc(WaystationDef s, int typeId, string label, int cost, bool isScout)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < cost)
      {
        AdventurerUtil.FloatError(hero, "Needs " + I2S(cost) + " gold");
        return;
      }

      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, gold - cost);
      if (_activeMerc != null && GetUnitTypeId(_activeMerc) != 0)
      {
        RemoveUnit(_activeMerc);
      }

      var mx = GetUnitX(hero) + 80f;
      var my = GetUnitY(hero);
      _activeMerc = CreateUnit(AdventurerState.Owner, typeId, mx, my, 270f);
      BlzSetUnitName(_activeMerc, label + " (Brann Utility)");
      SetUnitUseFood(_activeMerc, false);
      UnitApplyTimedLife(_activeMerc, AdventurerConfig.TimedLifeBuffId, 90f);
      if (isScout)
      {
        SetUnitScale(_activeMerc, 0.55f, 0.55f, 0.55f);
        UnitAddAbility(_activeMerc, FourCC("Adt1"));
      }

      Cue.Play(Cue.StepDone, AdventurerState.Owner);
      Tell.NoteBrann("Hired |cff80d8ff" + label + "|r for 90 s (max 1 utility helper active).");
    }

    internal static void OnTalkYak()
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      Tell.NoteBrann("|cffffcc00Yak, the Nomad Guide:|r \"Ah, a dwarf far from Ironforge! Hand over any recipes -- Yak's pack-forge works right here on the plains!\"");
      RecipeEngine.TryCombineAll(hero);
      Loadout.RefillFieldFlask(hero, true);

      if (!_yakStrideActive && AdventurerState.Clock >= _yakNextStrideSec)
      {
        _yakNextStrideSec = AdventurerState.Clock + 600f;
        _yakStrideActive = true;
        var baseSpd = GetUnitMoveSpeed(hero);
        var bonus = baseSpd * 0.15f;
        SetUnitMoveSpeed(hero, baseSpd + bonus);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", GetUnitX(hero), GetUnitY(hero)));
        Tell.NoteBrann("Yak blessed Brann with |cff80ff80Nomad's Stride|r (+15% move speed for 3 minutes)!");
        AdventurerUtil.After(180f, "brann yak stride end", () =>
        {
          _yakStrideActive = false;
          if (AdventurerUtil.IsAlive(AdventurerState.Hero))
          {
            SetUnitMoveSpeed(AdventurerState.Hero, GetUnitMoveSpeed(AdventurerState.Hero) - bonus);
          }
        });
      }
    }
  }
}
