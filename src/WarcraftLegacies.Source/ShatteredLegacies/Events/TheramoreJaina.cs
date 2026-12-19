using MacroTools.Extensions;
using MacroTools.PreplacedWidgets;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Dalaran;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.0 (maintainer): THERAMORE IS CONQUERABLE. Once Dalaran holds Theramore (WL's "Theramore" quest), Jaina's
  // Sanctum is its seat: whoever brings the Sanctum to 0 life takes it (Core/Effects/CaptureSeat) and Theramore serves
  // that player's team (never neutral -- the snowball is wanted). And JAINA follows her master:
  // - the Sanctum held by an EVIL faction -> Jaina is a dreadlord (Objects088.JainaDreadlord: Mal'Ganis' kit) -- the
  //   evil ones: the Burning Legion's and the Old Gods' teams (the Scourge, the Legion, the Black Empire, Ahn'qiraj and
  //   whoever serves them), the Fel Horde and the Dragonmaw (their team is shared with the Illidari);
  // - held by anyone else -> Jaina again. As often as the Sanctum changes hands (WL's own unit replacement: life, mana,
  //   XP and items carry over; skill points are given back to spend again). A dead Jaina changes when she is revived.
  internal static class TheramoreJaina
  {
    private static CaptureSeat _seat;
    private static bool _dreadlord;
    internal static unit Kalecgos; // Cached Kalecgos handle (eliminates permanent 2s Dalaran full-unit scan)
    private static int _kalecScanTicks;
    private static readonly int DreadAntonidas = FourCC("HZq2");
    private static readonly int DreadMedivh = FourCC("HZq3");
    private static readonly int DreadAegwynn = FourCC("HZq4");
    private static readonly int DreadKalecgos = FourCC("HZq5");

    internal const string ConquestText =
      "|cffffcc00Jaina's Sanctum has fallen.|r Theramore lays down its arms -- Jaina Proudmoore serves its new masters.";

    internal static void Setup()
    {
      AiApi.Every("theramore", 2f, Check);
    }

    private static void Check()
    {
      if (_seat == null)
      {
        TryRegister();
        return;
      }

      var evil = IsEvil(_seat.Holder);
      if (evil != _dreadlord)
      {
        _dreadlord = evil;
        Announce(evil);
      }

      // Sync every alive Dalaran hero (including heroes who were dead during the flip and later revived)
      SyncRoster(_dreadlord);
    }

    private static void Announce(bool evil)
    {
      var text = evil
        ? "|cffff0000Theramore has a dark master now.|r Jaina Proudmoore's mask slips -- beneath it waits a dreadlord, and her court reveals its true Nathrezim forms."
        : "|cffffcc00Theramore is free of its dark master.|r The dreadlord disguises fall away: Jaina Proudmoore and her heroes are themselves again.";
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15, text);
      }

      AiApi.LogPin("Theramore roster -> " + (evil ? "dreadlords" : "regular"));
    }

    private static void SyncLegend(MacroTools.Legends.LegendaryHero hero, int normalType, int dreadType, bool evil)
    {
      var u = hero?.Unit;
      if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      var want = evil ? dreadType : normalType;
      if (GetUnitTypeId(u) == want)
      {
        return;
      }

      var p = GetOwningPlayer(u);
      var selected = IsUnitSelected(u, p);
      hero.UnitType = want;
      var replaced = hero.Unit;
      if (replaced != null && selected && GetLocalPlayer() == p)
      {
        SelectUnit(replaced, true);
      }
    }

    private static void SyncKalecgos(bool evil)
    {
      var owner = _seat?.Unit != null ? GetOwningPlayer(_seat.Unit) : null;
      if (owner == null)
      {
        return;
      }

      // Only fall back to a player scan occasionally if Kalecgos handle is unset/removed (e.g. revived under new handle).
      if (Kalecgos == null || GetUnitTypeId(Kalecgos) == 0)
      {
        _kalecScanTicks++;
        if (_kalecScanTicks < 15)
        {
          return;
        }

        _kalecScanTicks = 0;
        var g = CreateGroup();
        GroupEnumUnitsOfPlayer(g, owner, null);
        unit scan;
        while ((scan = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, scan);
          var stid = GetUnitTypeId(scan);
          if (stid == Objects088.KalecgosHuman || stid == Objects088.KalecgosDragon || stid == DreadKalecgos)
          {
            Kalecgos = scan;
            break;
          }
        }

        DestroyGroup(g);
        if (Kalecgos == null || GetUnitTypeId(Kalecgos) == 0)
        {
          return;
        }
      }

      var u = Kalecgos;
      if (GetOwningPlayer(u) != owner || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      var tid = GetUnitTypeId(u);
      var isKalecNormal = tid == Objects088.KalecgosHuman || tid == Objects088.KalecgosDragon;
      var isKalecDread = tid == DreadKalecgos;
      if ((evil && !isKalecNormal) || (!evil && !isKalecDread))
      {
        return;
      }

      var targetType = evil ? DreadKalecgos : Objects088.KalecgosHuman;
      var x = GetUnitX(u);
      var y = GetUnitY(u);
      var face = GetUnitFacing(u);
      var xp = GetHeroXP(u);
      var hpPct = GetUnitState(u, UNIT_STATE_LIFE) / GetUnitState(u, UNIT_STATE_MAX_LIFE);
      var mp = GetUnitState(u, UNIT_STATE_MANA);
      var selected = IsUnitSelected(u, owner);
      var items = new item[6];
      for (var s = 0; s < 6; s++)
      {
        items[s] = UnitItemInSlot(u, s);
        if (items[s] != null)
        {
          UnitRemoveItemFromSlot(u, s);
        }
      }

      RemoveUnit(u);
      var nu = CreateUnit(owner, targetType, x, y, face);
      Kalecgos = nu;
      SetHeroXP(nu, xp, false);
      SetUnitState(nu, UNIT_STATE_LIFE, GetUnitState(nu, UNIT_STATE_MAX_LIFE) * (hpPct > 0.05f ? hpPct : 1f));
      SetUnitState(nu, UNIT_STATE_MANA, mp);
      for (var s = 0; s < 6; s++)
      {
        if (items[s] != null)
        {
          UnitAddItem(nu, items[s]);
        }
      }

      if (selected && GetLocalPlayer() == owner)
      {
        SelectUnit(nu, true);
      }
    }

    private static void SyncRoster(bool evil)
    {
      SyncLegend(AllLegends.Dalaran.Jaina, UNIT_HJAI_ARCHMAGE_OF_DALARAN_DALARAN, Objects088.JainaDreadlord, evil);
      SyncLegend(AllLegends.Dalaran.Antonidas, UNIT_HANT_GRAND_MAGUS_OF_THE_KIRIN_TOR_DALARAN, DreadAntonidas, evil);
      SyncLegend(AllLegends.Dalaran.Medivh, UNIT_HAAH_THE_FALLEN_GUARDIAN_DALARAN, DreadMedivh, evil);
      SyncLegend(AllLegends.Dalaran.Aegwynn, UNIT_H09N_MATRIARCH_OF_TIRISFAL_DALARAN, DreadAegwynn, evil);
      SyncKalecgos(evil);
    }

    // Dalaran / Theramore: its Sanctum becomes the seat (called synchronously on fallback/quest rescue to prevent FactionSurvival race)
    internal static void RegisterNow(player owner)
    {
      if (_seat != null || owner == null || GetPlayerId(owner) >= 24)
      {
        return;
      }

      if (owner.GetPlayerData().Faction is not DalaranFaction)
      {
        return;
      }

      var sanctum = AllPreplacedWidgets.Units.Get(UNIT_H010_JAINA_S_SANCTUM_DALARAN_OTHER);
      if (sanctum == null || GetUnitTypeId(sanctum) == 0)
      {
        return;
      }

      SetUnitInvulnerable(sanctum, false);
      _seat = new CaptureSeat(sanctum, owner);
      Conquest.Register(owner, _ => _seat.Holder, null, true, ConquestText, DungeonObjects.TheramoreIsle);
      AiApi.LogPin("Theramore conquerable (Jaina's Sanctum, P" + I2S(GetPlayerId(owner)) + ")");
    }

    private static void TryRegister()
    {
      var sanctum = AllPreplacedWidgets.Units.Get(UNIT_H010_JAINA_S_SANCTUM_DALARAN_OTHER);
      if (sanctum == null || GetUnitTypeId(sanctum) == 0)
      {
        return;
      }

      var owner = GetOwningPlayer(sanctum);
      if (GetPlayerId(owner) >= 24 || owner.GetPlayerData().Faction is not DalaranFaction)
      {
        return;
      }

      RegisterNow(owner);
    }

    internal static bool IsEvil(player p) => Alignment.IsEvil(p);
  }
}
