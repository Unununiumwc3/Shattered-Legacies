using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons
{
  // 0.89.5: Brann's dedicated reusable Void Quest Arena in SouthVoidA (-8064, -30080).
  // - Hosts 1 event at a time (boss fights like The Curator, themed minigames, future challenges).
  // - Dynamically repaints terrain tiles (SetTerrainType), blight, destructable trees/rocks, weather, and prop FX per theme.
  // - Supports wall-mirroring / ricochet projectiles via TryReflect() against the exact rectangular arena bounds.
  // - Always provides an Exit/Abort Rune at the south wall (and safe cleanup on Brann death or player leave).
  internal static class BrannArena
  {
    internal const float CenterX = -8064f;
    internal const float CenterY = -30080f;
    internal const float MinX = -8960f;
    internal const float MaxX = -7168f;
    internal const float MinY = -30976f;
    internal const float MaxY = -29184f;
    internal const float SpawnX = -8064f;
    internal const float SpawnY = -30656f;
    internal const float ExitX = -8064f;
    internal const float ExitY = -30880f;

    internal const int ThemeArcane = 0;
    internal const int ThemeFire = 1;
    internal const int ThemeNature = 2;
    internal const int ThemeSewer = 3;
    internal const int ThemeDesert = 4;

    // Karazhan / Deadwind Pass world rift entrance to The Curator encounter
    internal const float CuratorRiftX = 14336f;
    internal const float CuratorRiftY = -17344f;

    internal static string ActiveEvent = "";
    internal static int ActiveTheme = ThemeArcane;
    internal static float ReturnX = AdventurerConfig.IronforgeX;
    internal static float ReturnY = AdventurerConfig.IronforgeY;
    internal static bool IsBusy => ActiveEvent != "";

    private static unit _exitRune;
    private static unit _curatorRiftUnit;
    private static effect _curatorRiftFx;
    private static trigger _riftSelectTrig;
    private static bool _worldBuilt;
    private static List<destructable> _rimProps = new();
    private static List<destructable> _props = new();
    private static List<effect> _fx = new();
    private static weathereffect _weather;
    private static rect _weatherRect;
    private static float _exitStandSec;
    private static AiRepeat _tickTask;

    internal static bool IsInside(float x, float y) =>
      x >= MinX - 160f && x <= MaxX + 160f && y >= MinY - 160f && y <= MaxY + 160f;

    // Wall-mirroring helper for BlunderbussLine & boss projectiles inside the Void Vault
    internal static bool TryReflect(float x0, float y0, ref float nx, ref float ny, ref float ang)
    {
      if (!IsInside(x0, y0))
      {
        return false;
      }

      var bounced = false;
      if (nx <= MinX)
      {
        nx = MinX + (MinX - nx);
        ang = 3.1415926f - ang;
        bounced = true;
      }
      else if (nx >= MaxX)
      {
        nx = MaxX - (nx - MaxX);
        ang = 3.1415926f - ang;
        bounced = true;
      }

      if (ny <= MinY)
      {
        ny = MinY + (MinY - ny);
        ang = -ang;
        bounced = true;
      }
      else if (ny >= MaxY)
      {
        ny = MaxY - (ny - MaxY);
        ang = -ang;
        bounced = true;
      }

      return bounced;
    }

    // Always-visible world fixture: builds the Void Vault stone rim, permanent Exit Rune, and Karazhan Vault Rift
    // in every game (even when Brann is not human).
    internal static void SetupWorld()
    {
      if (_worldBuilt)
      {
        return;
      }

      _worldBuilt = true;
      AdventurerConfig.EnsureIds();
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);

      // Visible stone wall perimeter markers around the 18x18 Void Quest Arena
      var rockId = FourCC("LTrc");
      for (var i = 0; i < 4; i++)
      {
        var cx = (i == 0 || i == 2) ? MinX - 48f : MaxX + 48f;
        var cy = (i == 0 || i == 1) ? MinY - 48f : MaxY + 48f;
        var d = CreateDestructable(rockId, cx, cy, 270f, 1.25f, 0);
        if (d != null)
        {
          SetDestructableInvulnerable(d, true);
          _rimProps.Add(d);
        }
      }

      _exitRune = CreateUnit(passive, AdventurerConfig.VaultRuneId, ExitX, ExitY, 270f);
      if (_exitRune != null)
      {
        SetUnitInvulnerable(_exitRune, true);
        BlzSetUnitName(_exitRune, "Exit / Abort Vault (stand 2 s)");
      }

      _curatorRiftUnit = CreateUnit(passive, AdventurerConfig.VaultRuneId, CuratorRiftX, CuratorRiftY, 270f);
      if (_curatorRiftUnit != null)
      {
        SetUnitInvulnerable(_curatorRiftUnit, true);
        BlzSetUnitName(_curatorRiftUnit, "Karazhan Vault Rift (Brann: The Curator)");
        _curatorRiftFx = AddSpecialEffect("Abilities\\Spells\\Undead\\DarkSummoning\\DarkSummonTarget.mdl",
          CuratorRiftX, CuratorRiftY);
      }
    }

    internal static void SetupBrann()
    {
      SetupWorld();
      if (_tickTask != null || !AdventurerState.IsHuman || AdventurerState.Owner == null)
      {
        return;
      }

      if (_riftSelectTrig == null)
      {
        _riftSelectTrig = CreateTrigger();
        TriggerRegisterPlayerUnitEvent(_riftSelectTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SELECTED, null);
        TriggerAddAction(_riftSelectTrig, () => AiApi.Safe("brann curator rift select", OnRiftSelected));
      }

      _tickTask = AiApi.Every("brann void arena", 0.5f, Tick);
    }

    private static void OnRiftSelected()
    {
      if (!AdventurerState.IsHuman || GetTriggerUnit() != _curatorRiftUnit)
      {
        return;
      }

      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), CuratorRiftX, CuratorRiftY) > 650f * 650f)
      {
        Tell.NoteBrann("Walk Brann near the |cffaa77ffKarazhan Vault Rift|r in Deadwind Pass and click it to challenge |cffffcc00The Curator|r!");
        return;
      }

      if (BossCurator.Defeated)
      {
        Tell.NoteBrann("The Curator has already been defeated in this game.");
        return;
      }

      Enter("curator", ThemeArcane, CuratorRiftX + 160f, CuratorRiftY);
    }

    internal static void Stop()
    {
      if (IsBusy)
      {
        Abort(false);
      }

      _tickTask?.Stop();
      _tickTask = null;
    }

    internal static bool Enter(string eventId, int theme, float retX, float retY)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerState.IsHuman || !AdventurerUtil.IsAlive(hero))
      {
        return false;
      }

      if (IsBusy)
      {
        Tell.NoteBrann("A Void Vault event (" + ActiveEvent + ") is already active. Finish or abort it first.");
        return false;
      }

      AdventurerConfig.EnsureIds();
      SaddleUp.DismountWithoutCooldown();
      ActiveEvent = eventId;
      ActiveTheme = theme;
      ReturnX = retX;
      ReturnY = retY;
      _exitStandSec = 0f;
      AdventurerState.InArenaOrDungeon = true;

      ApplyTheme(theme);
      if (_exitRune == null || GetUnitTypeId(_exitRune) == 0)
      {
        _exitRune = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), AdventurerConfig.VaultRuneId, ExitX, ExitY, 270f);
        if (_exitRune != null)
        {
          SetUnitInvulnerable(_exitRune, true);
          BlzSetUnitName(_exitRune, "Exit / Abort Vault (stand 2 s)");
        }
      }

      SetUnitPosition(hero, SpawnX, SpawnY);
      MoveCompanionNear(SpawnX + 120f, SpawnY);
      if (GetLocalPlayer() == AdventurerState.Owner)
      {
        PanCameraToTimed(CenterX, CenterY, 0.35f);
      }

      if (eventId == "curator")
      {
        BossCurator.StartEncounter();
      }
      else
      {
        Tell.NoteBrann("Entered the Void Vault (" + ThemeName(theme) + " theme). Stand on the south Exit Rune for 2 s to leave.");
      }

      return true;
    }

    internal static void Abort(bool announce = true)
    {
      if (!IsBusy)
      {
        return;
      }

      var was = ActiveEvent;
      ActiveEvent = "";
      AdventurerState.InArenaOrDungeon = false;

      if (was == "curator")
      {
        BossCurator.StopEncounter();
      }

      ClearEnvironment();

      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero) && IsInside(GetUnitX(hero), GetUnitY(hero)))
      {
        SetUnitPosition(hero, ReturnX, ReturnY);
        MoveCompanionNear(ReturnX + 120f, ReturnY);
        if (GetLocalPlayer() == AdventurerState.Owner)
        {
          PanCameraToTimed(ReturnX, ReturnY, 0.35f);
        }
      }

      if (announce)
      {
        Tell.NoteBrann("Left the Void Vault (" + was + " ended).");
      }
    }

    private static void Tick()
    {
      if (!IsBusy) return;
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero))
      {
        Abort(false);
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      if (!IsInside(hx, hy))
      {
        Abort(false);
        return;
      }

      if (AdventurerUtil.DistSq(hx, hy, ExitX, ExitY) <= 170f * 170f)
      {
        _exitStandSec += 0.5f;
        if (_exitStandSec >= 2.0f)
        {
          Abort(true);
        }
        else
        {
          AdventurerUtil.FloatText(ExitX, ExitY, "Exiting Vault...", 140, 220, 255, 0.8f);
        }
      }
      else
      {
        _exitStandSec = 0f;
      }
    }

    internal static void ApplyTheme(int theme)
    {
      ClearEnvironment();

      // Loaded TerrainTypes from Environment.json: Gsqd (Arcane), Olgb (Fire), Vgrt (Nature), Adrd (Sewer), Zsan (Desert)
      var tile = theme == ThemeFire ? FourCC("Olgb")
        : theme == ThemeNature ? FourCC("Vgrt")
        : theme == ThemeSewer ? FourCC("Adrd")
        : theme == ThemeDesert ? FourCC("Zsan")
        : FourCC("Gsqd");

      for (var y = MinY; y <= MaxY; y += 256f)
      {
        for (var x = MinX; x <= MaxX; x += 256f)
        {
          SetTerrainType(x, y, tile, -1, 2, 1);
        }
      }

      if (theme == ThemeSewer)
      {
        SetBlight(AdventurerState.Owner, CenterX, CenterY, 950f, true);
      }

      // Perimeter visual props + mirror wall markers
      var treeId = FourCC("LTlt");
      var rockId = FourCC("LTrc");
      for (var i = 0; i < 12; i++)
      {
        var a = i * (6.283185f / 12f);
        var px = CenterX + 820f * Cos(a);
        var py = CenterY + 820f * Sin(a);
        if (AdventurerUtil.DistSq(px, py, ExitX, ExitY) < 280f * 280f)
        {
          continue;
        }

        if (theme == ThemeNature)
        {
          var d = CreateDestructable(treeId, px, py, GetRandomReal(0f, 360f), 1.0f, 0);
          SetDestructableInvulnerable(d, true);
          _props.Add(d);
        }
        else if (theme == ThemeFire || theme == ThemeDesert)
        {
          var d = CreateDestructable(rockId, px, py, GetRandomReal(0f, 360f), 0.9f, 0);
          SetDestructableInvulnerable(d, true);
          _props.Add(d);
          if (theme == ThemeFire)
          {
            _fx.Add(AddSpecialEffect("Doodads\\Cinematic\\FirePillarMedium\\FirePillarMedium.mdl", px, py));
          }
        }
        else if (theme == ThemeArcane)
        {
          _fx.Add(AddSpecialEffect("Abilities\\Spells\\Other\\GeneralAuraTarget\\GeneralAuraTarget.mdl", px, py));
        }
        else if (theme == ThemeSewer)
        {
          _fx.Add(AddSpecialEffect("Abilities\\Spells\\Undead\\PlagueCloud\\PlagueCloudCaster.mdl", px, py));
        }
      }

      var weatherId = theme == ThemeFire ? FourCC("FDrl")
        : theme == ThemeNature ? FourCC("LRaa")
        : theme == ThemeSewer ? FourCC("FDrh")
        : theme == ThemeDesert ? FourCC("WOcw")
        : FourCC("MEds");
      _weatherRect = Rect(MinX, MinY, MaxX, MaxY);
      _weather = AddWeatherEffect(_weatherRect, weatherId);
      EnableWeatherEffect(_weather, true);
    }

    private static void ClearEnvironment()
    {
      for (var i = 0; i < _props.Count; i++)
      {
        if (_props[i] != null) RemoveDestructable(_props[i]);
      }

      _props.Clear();
      for (var i = 0; i < _fx.Count; i++)
      {
        if (_fx[i] != null) DestroyEffect(_fx[i]);
      }

      _fx.Clear();
      if (_weather != null)
      {
        EnableWeatherEffect(_weather, false);
        RemoveWeatherEffect(_weather);
        _weather = null;
      }

      if (_weatherRect != null)
      {
        RemoveRect(_weatherRect);
        _weatherRect = null;
      }

      if (AdventurerState.Owner != null)
      {
        SetBlight(AdventurerState.Owner, CenterX, CenterY, 1050f, false);
      }
    }

    private static void MoveCompanionNear(float x, float y)
    {
      if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit))
      {
        SetUnitPosition(AdventurerState.WatcherUnit, x, y);
      }

      if (AdventurerUtil.IsAlive(AdventurerState.WatcherUnit2))
      {
        SetUnitPosition(AdventurerState.WatcherUnit2, x - 240f, y);
      }
    }

    private static string ThemeName(int theme) =>
      theme == ThemeFire ? "Fire"
      : theme == ThemeNature ? "Nature"
      : theme == ThemeSewer ? "Sewer"
      : theme == ThemeDesert ? "Desert"
      : "Arcane";
  }
}
