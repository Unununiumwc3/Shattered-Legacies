using MacroTools.Artifacts;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.86.1 (N56): Global hunt for the three relics of the Crown of the Triumvirate:
  ///   - Crest of Knowledge (IZa0): held by L'ura (HZa1), a Neutral Hostile boss in Eredath on Argus (22354, -26944).
  ///   - Sigil of Awakening (IZa1): given to Archimonde when the Burning Legion is summoned, or dropped at the Legion
  ///     Stronghold CP (19904, -24000) if the Legion falls unsummoned.
  ///   - Eye of Prophecy (IZa2): given to Prophet Velen when he spawns (Draenei fallback).
  /// Any hero who holds all three relics combines them into the Crown of the Triumvirate (I011, Light's Judgment AZa5).
  /// </summary>
  internal static class CrownOfTheTriumvirateEvent
  {
    internal static readonly int CrestId = FourCC("IZa0");
    internal static readonly int SigilId = FourCC("IZa1");
    internal static readonly int EyeId = FourCC("IZa2");
    internal static readonly int LuraId = FourCC("HZa1");

    // Verified map_query.py area +-128 walkable=True, 495u clear of Eredath units
    private const float LuraX = 22354f;
    private const float LuraY = -26944f;
    private const float SigilFallbackX = 19904f;
    private const float SigilFallbackY = -24000f;

    private static Artifact? _crestArt;
    private static Artifact? _sigilArt;
    private static Artifact? _eyeArt;
    private static bool _sigilPlaced;
    private static bool _eyePlaced;
    private static bool _assembled;
    private static AiRepeat? _poll;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 2f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("crown triumvirate setup", Start);
      });
    }

    private static void Start()
    {
      // 1. Spawn L'ura on Argus carrying Crest of Knowledge (IZa0)
      var lura = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), LuraId, LuraX, LuraY, 270f);
      SetHeroLevel(lura, 10, false);
      var crestItem = item.Create(CrestId, LuraX, LuraY);
      _crestArt = new Artifact(crestItem);
      ArtifactManager.Register(_crestArt);
      lura.AddItemSafe(crestItem);

      var luraDeath = CreateTrigger();
      TriggerRegisterUnitEvent(luraDeath, lura, EVENT_UNIT_DEATH);
      TriggerAddAction(luraDeath, () => AiApi.Safe("lura death", () =>
      {
        Announce("|cffffcc00L'ura has fallen in Eredath!|r The Crest of Knowledge lies ready to be claimed.");
      }));

      // 2. Pickup event across all 24 players for immediate assembly
      var pick = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(pick, Player(i), EVENT_PLAYER_UNIT_PICKUP_ITEM, null);
      }

      TriggerAddAction(pick, () => AiApi.Safe("crown assemble pickup", () => TryAssemble(GetTriggerUnit())));

      // 3. Poll every 3 s for Archimonde summon, Velen spawn, and fallback assembly
      _poll = AiApi.Every("crown triumvirate", 3f, Watch);
      AiApi.LogPin("crown triumvirate: L'ura spawned in Eredath at 22354,-26944 with IZa0");
    }

    internal static void OnVelenSpawned(unit? velen)
    {
      if (_eyePlaced || _assembled || velen == null || GetUnitTypeId(velen) == 0)
      {
        return;
      }

      _eyePlaced = true;
      var eyeItem = item.Create(EyeId, GetUnitX(velen), GetUnitY(velen));
      _eyeArt = new Artifact(eyeItem);
      ArtifactManager.Register(_eyeArt);
      velen.AddItemSafe(eyeItem);
      Announce("|cffffcc00Prophet Velen arrives bearing the Eye of Prophecy|r -- one of the three relics of the Crown of the Triumvirate.");
      AiApi.LogPin("crown triumvirate: Eye of Prophecy (IZa2) given to Velen");
      TryAssemble(velen);
    }

    internal static void OnLegionFell()
    {
      if (_sigilPlaced || _assembled)
      {
        return;
      }

      _sigilPlaced = true;
      var sigilItem = item.Create(SigilId, SigilFallbackX, SigilFallbackY);
      _sigilArt = new Artifact(sigilItem);
      ArtifactManager.Register(_sigilArt);
      Announce("|cffffcc00The Burning Legion fell before Archimonde arrived!|r The Sigil of Awakening has appeared at the Legion Stronghold on Argus.");
      PingMinimap(SigilFallbackX, SigilFallbackY, 5f);
      AiApi.LogPin("crown triumvirate: Sigil of Awakening (IZa1) dropped at fallback 19904,-24000");
    }

    private static void Watch()
    {
      if (_assembled)
      {
        _poll?.Stop();
        _poll = null;
        return;
      }

      // Give Sigil of Awakening to Archimonde once summoned
      if (!_sigilPlaced && AiApi.LegionSummoned())
      {
        var arch = AllLegends.Legion.Archimonde?.Unit;
        if (arch != null && GetUnitTypeId(arch) != 0 && GetUnitState(arch, UNIT_STATE_LIFE) > 0.405f
            && GetPlayerId(GetOwningPlayer(arch)) < 24)
        {
          _sigilPlaced = true;
          var sigilItem = item.Create(SigilId, GetUnitX(arch), GetUnitY(arch));
          _sigilArt = new Artifact(sigilItem);
          ArtifactManager.Register(_sigilArt);
          arch.AddItemSafe(sigilItem);
          Announce("|cffffcc00Archimonde enters Azeroth carrying the Sigil of Awakening|r -- one of the three relics of the Crown of the Triumvirate.");
          AiApi.LogPin("crown triumvirate: Sigil of Awakening (IZa1) given to Archimonde");
          TryAssemble(arch);
        }
      }

      // Catch Velen if spawned outside DraeneiFallback
      if (!_eyePlaced)
      {
        var velen = AllLegends.Draenei.Velen?.Unit;
        if (velen != null && GetUnitTypeId(velen) != 0 && GetUnitState(velen, UNIT_STATE_LIFE) > 0.405f
            && GetPlayerId(GetOwningPlayer(velen)) < 24)
        {
          OnVelenSpawned(velen);
        }
      }

      // Fallback if Legion is defeated without DraeneiFallback running
      if (!_sigilPlaced && FactionManager.TryGetFactionByName("Legion", out var leg)
          && leg.ScoreStatus == ScoreStatus.Defeated)
      {
        OnLegionFell();
      }
    }

    private static void TryAssemble(unit? hero)
    {
      if (_assembled || hero == null || GetUnitTypeId(hero) == 0 || !IsUnitType(hero, UNIT_TYPE_HERO))
      {
        return;
      }

      var hasCrest = false;
      var hasSigil = false;
      var hasEye = false;
      for (var slot = 0; slot < 6; slot++)
      {
        var it = UnitItemInSlot(hero, slot);
        if (it == null)
        {
          continue;
        }

        var id = GetItemTypeId(it);
        if (id == CrestId)
        {
          hasCrest = true;
        }
        else if (id == SigilId)
        {
          hasSigil = true;
        }
        else if (id == EyeId)
        {
          hasEye = true;
        }
      }

      if (!hasCrest || !hasSigil || !hasEye)
      {
        return;
      }

      _assembled = true;
      _poll?.Stop();
      _poll = null;

      if (_crestArt != null)
      {
        ArtifactManager.Destroy(_crestArt);
        _crestArt = null;
      }

      if (_sigilArt != null)
      {
        ArtifactManager.Destroy(_sigilArt);
        _sigilArt = null;
      }

      if (_eyeArt != null)
      {
        ArtifactManager.Destroy(_eyeArt);
        _eyeArt = null;
      }

      var crown = item.Create(ITEM_I011_CROWN_OF_THE_TRIUMVIRATE, GetUnitX(hero), GetUnitY(hero));
      var crownArt = new Artifact(crown);
      ArtifactManager.Register(crownArt);
      hero.AddItemSafe(crown);

      DestroyEffect(AddSpecialEffectTarget("war3mapImported\\HolyLightBeam.mdx", hero, "origin"));
      var owner = GetOwningPlayer(hero);
      var facName = owner.GetPlayerData().Faction?.Name ?? GetPlayerName(owner);
      Announce("|cffffcc00The Crown of the Triumvirate is reforged!|r " + GetHeroProperName(hero) + " (" + facName
        + ") has united the Crest, the Sigil, and the Eye to claim Light's Judgment.");
      AiApi.LogPin("crown triumvirate: reforged I011 by " + facName);
    }

    private static void Announce(string msg)
    {
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 16f, msg);
      }
    }
  }
}
