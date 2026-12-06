using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Draenei
{
  /// <summary>
  /// §4.7 The Exodar dimensional ship: 9 named regional anchors, dialog-based course selection on the Dimensional
  /// Generator (AZv0), and bridge-conquest relocation (if captured mid-flight, finishes current trip then relocates once).
  /// </summary>
  internal static class ExodarShip
  {
    private const float FlightTime = 90f;
    private const float Step = 0.1f;
    private const float Height = 400f;
    private const string Model = @"war3mapImported\Unit_Exodar.mdl";
    private const float Scale = 0.32f;

    // 9 named regional anchors grouping the 16 original sites across Azeroth and Outland
    private static readonly string[] Name =
    {
      "Northern Kalimdor (Azuremyst)",
      "Central Kalimdor (Durotar)",
      "Southern Kalimdor (Tanaris)",
      "Southern Eastern Kingdoms (Westfall)",
      "Central Eastern Kingdoms (Wetlands)",
      "Northern Eastern Kingdoms (Tirisfal)",
      "Quel'Thalas (Eversong)",
      "Northrend (Borean Tundra)",
      "Outland (Hellfire Peninsula)",
    };

    private static readonly float[] X =
    {
      -21314f, -8830f, -10624f, 7585f, 14530f, 6559f, 18023f, -7455f, 2016f,
    };

    private static readonly float[] Y =
    {
      10240f, -3328f, -14910f, -15847f, -2240f, 10502f, 16225f, 15335f, -26240f,
    };

    private static int _at = -1;
    private static bool _flying;
    private static bool _listening;
    private static player _pendingBridgeOwner;
    private static dialog _dialog;
    private static trigger _dialogTrig;
    private static readonly Dictionary<button, int> _buttonTarget = new();

    internal static void LandNear(player owner)
    {
      var spot = SpotFor(owner);
      var exodar = VoidDungeons.Exodar;
      if (exodar == null)
      {
        return;
      }

      _at = spot;
      exodar.PlaceEntrance(DungeonObjects.ExodarShip, X[spot], Y[spot], X[spot], Y[spot] - 280f);
      VoidDungeons.Open(exodar);
      Listen();
      WatchBridge();
      AiApi.LogPin("The Exodar lands at " + Name[spot]);
    }

    private static int SpotFor(player p)
    {
      if (p == null || GetPlayerId(p) >= 24)
      {
        return 0;
      }

      var sx = GetStartLocationX(GetPlayerStartLocation(p));
      var sy = GetStartLocationY(GetPlayerStartLocation(p));
      return Nearest(sx, sy, -1);
    }

    private static int Nearest(float x, float y, int except)
    {
      var best = 0;
      var bestD = 1e20f;
      for (var i = 0; i < X.Length; i++)
      {
        if (i == except)
        {
          continue;
        }

        var dx = X[i] - x;
        var dy = Y[i] - y;
        var d = dx * dx + dy * dy;
        if (d < bestD)
        {
          bestD = d;
          best = i;
        }
      }

      return best;
    }

    private static void Listen()
    {
      if (_listening)
      {
        return;
      }

      _listening = true;
      var t = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(t, Player(i), EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      }

      TriggerAddAction(t, () =>
      {
        if (GetSpellAbilityId() != DungeonObjects.SetCourse)
        {
          return;
        }

        var p = GetOwningPlayer(GetTriggerUnit());
        AiApi.Safe("exodar course", () => OpenCourseDialog(p));
      });
    }

    private static void WatchBridge()
    {
      var cp = AiApi.SafeCp(UNIT_N0BL_EXODAR_REGALIS);
      if (cp == null || cp.Unit == null)
      {
        return;
      }

      var t = CreateTrigger();
      TriggerRegisterUnitEvent(t, cp.Unit, EVENT_UNIT_CHANGE_OWNER);
      TriggerAddAction(t, () => AiApi.Safe("exodar bridge", () =>
      {
        var newOwner = GetOwningPlayer(cp.Unit);
        if (newOwner == null || GetPlayerId(newOwner) >= 24)
        {
          return;
        }

        var target = SpotFor(newOwner);
        if (target == _at)
        {
          return;
        }

        if (_flying)
        {
          // Finish current trip, then relocate once to the new bridge-holder's anchor
          _pendingBridgeOwner = newOwner;
          return;
        }

        Fly(_at, target);
      }));
    }

    private static void OpenCourseDialog(player p)
    {
      if (_flying || _at < 0)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 8f, "|cffffcc00The Exodar is already under way.|r");
        return;
      }

      var cp = AiApi.SafeCp(UNIT_N0BL_EXODAR_REGALIS);
      var holder = cp != null && cp.Unit != null ? GetOwningPlayer(cp.Unit) : null;
      if (holder == null || (holder != p && !IsPlayerAlly(holder, p)))
      {
        DisplayTimedTextToPlayer(p, 0, 0, 10f,
          "|cffff5555The Exodar's bridge is held by an enemy.|r Retake it to set a course.");
        return;
      }

      if (_dialog != null)
      {
        DialogClear(_dialog);
      }
      else
      {
        _dialog = DialogCreate();
      }

      _buttonTarget.Clear();
      DialogSetMessage(_dialog, "Set Course — The Exodar (90s transit)");
      for (var i = 0; i < Name.Length; i++)
      {
        if (i == _at)
        {
          continue;
        }

        var btn = DialogAddButton(_dialog, Name[i], 0);
        _buttonTarget[btn] = i;
      }

      var cancel = DialogAddButton(_dialog, "Cancel", 0);
      _buttonTarget[cancel] = -1;

      if (_dialogTrig == null)
      {
        _dialogTrig = CreateTrigger();
        TriggerRegisterDialogEvent(_dialogTrig, _dialog);
        TriggerAddAction(_dialogTrig, () => AiApi.Safe("exodar dialog", () =>
        {
          var clicked = GetClickedButton();
          var clicker = GetTriggerPlayer();
          DialogDisplay(clicker, _dialog, false);
          if (_buttonTarget.TryGetValue(clicked, out var to) && to >= 0 && !_flying && to != _at)
          {
            Fly(_at, to);
          }
        }));
      }

      DialogDisplay(p, _dialog, true);
    }

    private static void Fly(int from, int to)
    {
      var exodar = VoidDungeons.Exodar;
      if (exodar == null)
      {
        return;
      }

      _flying = true;
      exodar.Close();
      if (exodar.Entrance != null)
      {
        ShowUnit(exodar.Entrance, false);
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f, "|cff66ccffThe Exodar lifts off from " + Name[from]
          + "!|r Course set for " + Name[to] + " (90 seconds).");
      }

      var ship = AddSpecialEffect(Model, X[from], Y[from]);
      BlzSetSpecialEffectScale(ship, Scale);
      BlzSetSpecialEffectZ(ship, Height);
      var steps = R2I(FlightTime / Step);
      var cur = 0;
      // 0.91.0: the one WC3 timer left in the fork's code -- a 0.1-s animation, finer than the scheduler's 0.25-s slots
      var t = CreateTimer();
      TimerStart(t, Step, true, () =>
      {
        cur++;
        var f = (float)cur / steps;
        if (f > 1f) f = 1f;
        BlzSetSpecialEffectX(ship, X[from] + (X[to] - X[from]) * f);
        BlzSetSpecialEffectY(ship, Y[from] + (Y[to] - Y[from]) * f);
        if (cur < steps)
        {
          return;
        }

        PauseTimer(t);
        DestroyTimer(t);
        DestroyEffect(ship);
        AiApi.Safe("exodar land", () => Land(to));
      });
    }

    private static void Land(int to)
    {
      var exodar = VoidDungeons.Exodar;
      _flying = false;
      _at = to;
      if (exodar != null)
      {
        if (exodar.Entrance != null)
        {
          ShowUnit(exodar.Entrance, true);
        }

        exodar.MoveEntrance(X[to], Y[to], X[to], Y[to] - 280f);
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
          "|cff66ccffThe Exodar has landed at " + Name[to] + "!|r Its airlocks are open.");
      }

      PingMinimap(X[to], Y[to], 5f);
      AiApi.LogPin("The Exodar landed at " + Name[to]);

      if (_pendingBridgeOwner != null)
      {
        var pending = _pendingBridgeOwner;
        _pendingBridgeOwner = null;
        var next = SpotFor(pending);
        if (next != _at)
        {
          Fly(_at, next);
        }
      }
    }
  }
}
