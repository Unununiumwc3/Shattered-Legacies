using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using MacroTools.Shared;
using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Factions.Legion.Quests;

namespace WarcraftLegacies.Source.Ai
{
  // 0.35.0: split out of SimpleBot (AiSystem.cs) -- named graph gates, Thandol bridge, Old Gods rift, Emerald Portals.
  // 0.91.0: the gate UNITS (bots keep theirs open) are AiBotGates; the old gate removal is gone.
  // Its own class because CSharp.lua turns every static member of a class into a Lua local of one function
  // (limit 200); SimpleBot had outgrown that. Shared state lives in SimpleBot / AiState as internal (not readonly).
  internal static class AiGates
  {

    // 0.36: named graph gates (Edge.Gate). "legion"/"prelegion" are set by AiLegion; these two are opened here.
    //  * "greymane" (Silverpine <-> Gilneas City): was NEVER opened since v25, so no bot could attack Gilneas City
    //    from Silverpine. The gate unit itself is removed by the sweep and a quest-locked (Neutral-Passive) Gilneas
    //    City is skipped by IsUncapturable anyway -> open the edge once a real player owns Gilneas City.
    //  * "tomb" (Val'sharah <-> Tomb of Sargeras): WL keeps everyone out of the Tomb until its shared quest
    //    "Tomb of Sargeras" (turn 15 + a level-10 hero at the entrance; AiConfig.HeroVisits sends one) is complete.
    private static bool _greymaneOpen;
    private static QuestData _tombQuest;

    internal static void OpenNamedGates()
    {
      if (!_greymaneOpen)
      {
        var cp = SimpleBot.SafeCp(AiConfig.GilneasCityCpId);
        if (cp != null && cp.Unit != null && GetPlayerId(GetOwningPlayer(cp.Unit)) < 24)
        {
          _greymaneOpen = true;
          SimpleBot._gateOpen["greymane"] = true;
          SimpleBot.LogPin("gate 'greymane' open: Gilneas City held by " + SimpleBot.FacName(GetOwningPlayer(cp.Unit)));
        }
      }

      OpenThandolIfClear();
      if (SimpleBot.GateOpen("tomb"))
      {
        return;
      }

      if (_tombQuest == null)
      {
        var all = FactionManager.GetAllFactions();
        for (var i = 0; i < all.Count && _tombQuest == null; i++)
        {
          _tombQuest = QuestAutoComplete.FindQuest(all[i], AiConfig.TombQuestTitle); // shared: one instance
        }

        if (_tombQuest == null)
        {
          return;
        }
      }

      if (_tombQuest.Progress == QuestProgress.Complete)
      {
        SimpleBot._gateOpen["tomb"] = true;
        SimpleBot.LogPin("gate 'tomb' open: the Tomb of Sargeras was opened");
      }
    }

    // 0.49: the Tomb of Sargeras <-> Argus portal (AiPortals) -- open for good once the Legion is summoned
    // (WL's "Under the Burning Sky") or the Tomb of Sargeras CP (n00J) is held by any player. 0.81.4 (C8, maintainer):
    // also once a player takes the Eye of Sargeras, and it is a VISIBLE portal for everyone now (AiPortals). Gate "tombportal" also
    // lets every faction target Argus (AiRoutes.Candidate).
    private const int TombCpId = 1848651850; // n00J Tomb of Sargeras

    internal static bool TombPortalOpen()
    {
      if (SimpleBot.GateOpen("tombportal"))
      {
        return true;
      }

      var why = "";
      var eye = Setup.Artifacts.EyeOfSargeras?.OwningUnit;
      if (AiRitual.Summoned())
      {
        why = "the Legion is summoned";
      }
      else if (eye != null && GetPlayerId(GetOwningPlayer(eye)) < 24)
      {
        why = SimpleBot.FacName(GetOwningPlayer(eye)) + " took the Eye of Sargeras"; // 0.81.4 (C8)
      }
      else
      {
        var cp = SimpleBot.SafeCp(TombCpId);
        if (cp != null && cp.Unit != null && GetPlayerId(GetOwningPlayer(cp.Unit)) < 24)
        {
          why = SimpleBot.FacName(GetOwningPlayer(cp.Unit)) + " holds the Tomb of Sargeras";
        }
      }

      if (why == "")
      {
        return false;
      }

      SimpleBot._gateOpen["tombportal"] = true;
      SimpleBot.LogPin("portal Tomb of Sargeras <-> Argus open: " + why);
      return true;
    }

    // 0.37.2: gate "thandol" (Arathi Highlands <-> Dun Modr) follows the real bridge: WL blocks Thandol Span with
    // invulnerable rocks (LTrc, "Bridge Rocks" in Regions.BridgeAmbient) and removes them at turn 30. The old fixed
    // 20:00 opening sent dwarves to the rocks for ten minutes. 0.80.4: checked every wave tick both ways -- a map may
    // put rocks back (the route graph's rock edges follow them too, AiRouteLive.CheckRocks).
    private static rect _bridgeRect;
    private static int _bridgeRocks;

    private static void OpenThandolIfClear()
    {
      if (_bridgeRect == null)
      {
        _bridgeRect = Rect(15232f, -512f, 17856f, 896f); // Regions.BridgeAmbient
      }

      _bridgeRocks = 0;
      EnumDestructablesInRect(_bridgeRect, null, CountBridgeRock);
      var open = _bridgeRocks == 0;
      if (open != SimpleBot.GateOpen("thandol"))
      {
        SimpleBot._gateOpen["thandol"] = open;
        SimpleBot.LogPin(open ? "gate 'thandol' open: the Thandol Span rocks are gone"
          : "gate 'thandol' closed: rocks on the Thandol Span again");
      }
    }

    private static void CountBridgeRock()
    {
      var d = GetEnumDestructable();
      if (GetDestructableTypeId(d) == RockChunkId && GetDestructableLife(d) > 0f)
      {
        _bridgeRocks++;
      }
    }

    private const int RockChunkId = 1280602723; // 'LTrc'

    // 0.39.5: the Emerald Portals (Shrine of Malorne <-> Feralas). WL's two preplaced waygates (n07F) had no destination.
    // 0.39 replaced them with an AI pair, but the preplaced ones were hidden at that moment (not found, not removed) and
    // showed up later as duplicates. Now the preplaced pair itself is activated, as soon as both are visible.
    private static bool _emeraldDone;

    internal static void RunEmeraldPortals()
    {
      if (_emeraldDone)
      {
        return;
      }

      // Targeted checks around the two Emerald Portal locations (eliminates every-15s full-map scan + leaked WorldBounds rect).
      var a = SimpleBot.FindUnitOfType(AiConfig.EmeraldPortalUnitType, -8352f, 9136f, 700f);
      var b = SimpleBot.FindUnitOfType(AiConfig.EmeraldPortalUnitType, -17920f, -6336f, 700f);
      if (a == null || b == null || IsUnitHidden(a) || IsUnitHidden(b))
      {
        return; // not both visible yet -- try again next wave tick
      }

      _emeraldDone = true;
      WaygateSetDestination(a, GetUnitX(b), GetUnitY(b) - 300f);
      WaygateSetDestination(b, GetUnitX(a), GetUnitY(a) - 300f);
      WaygateActivate(a, true);
      WaygateActivate(b, true);
      SimpleBot.LogPin("Emerald Portals activated (Shrine of Malorne <-> Feralas)");
    }

    // 0.37-0.81.2: the OLD GODS RIFT (Maw of Gor'ma <-> Twilight Highlands). 0.81.3 (maintainer): removed -- the Black
    // Empire no longer needs it; the preplaced portal n07E at Dragonmaw Port is the Orcish Horde's Portal to
    // Orgrimmar now (ShatteredLegacies/Timelines/Factions/OrcishHorde/QuestReuniteTheHorde.cs).

  }
}
