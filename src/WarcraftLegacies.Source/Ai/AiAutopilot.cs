using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Shared;

namespace WarcraftLegacies.Source.Ai
{
  // 0.35.0 / 0.89.5: Autopilot -- a human player can toggle AI control per subsystem (Units, Spells, Hourglass,
  // Heroes, Production) either via the Hourglass of Fate Spellbook submenu or via -autopilot chat commands.
  // Fair-resource guarantee: autopilot humans NEVER receive bot perks (no CP income top-up, no free heroes/revives,
  // no free buildings/upgrades/tech, no construction subsidies) -- they always pay their own gold, lumber and food.
  // Only dev builds with explicit '-autopilot perks' opt into bot bonuses for testing.
  internal static class AiAutopilot
  {
    private static List<AiAutopilotChangedHandler> _listeners = new();

    internal static void AddListener(AiAutopilotChangedHandler listener)
    {
      if (listener != null && !_listeners.Contains(listener))
      {
        _listeners.Add(listener);
      }
    }

    internal static void Notify(player p, int flags)
    {
      if (_listeners.Count == 0)
      {
        return;
      }

      var ev = new AiAutopilotChange { Player = p, Flags = flags };
      for (var i = 0; i < _listeners.Count; i++)
      {
        _listeners[i](ev);
      }
    }

    internal static int GetFlags(player p)
    {
      if (p == null)
      {
        return 0;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24)
      {
        return 0;
      }

      if (AiState.Autopilot.Contains(pid))
      {
        return AiState.AutopilotFlags[pid];
      }

      return SimpleBot.IsBot(p) ? AiState.AutoAll : 0;
    }

    // 0.39.2: a leaving human's slot becomes a full bot (with bot bonuses), instead of WL defeating the faction.
    internal static bool TakeOverLeaver(player p)
    {
      var fac = p.GetPlayerData().Faction;
      if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated)
      {
        return false;
      }

      var pid = GetPlayerId(p);
      AiState.Autopilot.Remove(pid); // a real bot now, not autopilot -> full bot bonuses
      AiState.AutopilotFlags[pid] = 0;
      AiState.AutopilotPerks.Remove(pid);
      AiState.TakenOver.Add(pid);
      SimpleBot.AddBot(p);
      Notify(p, -1); // -1 signals real-bot takeover so UI removes human-only autopilot spellbook
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15, "|cff00ffff" + fac.Name + " is now played by the AI.|r");
      }

      SimpleBot.LogPin("P" + I2S(pid) + " " + fac.Name + ": human left -> taken over by the AI");
      return true;
    }

    public static void Setup()
    {
      var tr = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerChatEvent(tr, Player(i), "-autopilot", false);
      }

      TriggerAddAction(tr, OnCommand);
    }

    private static void ReleaseHeroes(player p)
    {
      AiPortals.ReleasePlayerHeroes(p);
      AiHeroVisits.ReleasePlayerHeroes(p);
      AiQuestRunner.ReleasePlayerHeroes(p);
      AiMissions.ReleasePlayerHeroes(p);
      AiRitual.ReleasePlayerHeroes(p);
    }

    private static bool CanUseAutopilot(player p)
    {
      if (p == null || GetPlayerController(p) != MAP_CONTROL_USER)
      {
        return false;
      }

      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24 || AiState.TakenOver.Contains(pid))
      {
        return false;
      }

      var fac = p.GetPlayerData().Faction;
      return fac == null || fac.ScoreStatus != ScoreStatus.Defeated;
    }

    internal static int SetFlags(player p, int mask, bool broadcastAll = false)
    {
      if (!CanUseAutopilot(p))
      {
        return 0;
      }

      var pid = GetPlayerId(p);
      var clean = mask & AiState.AutoAll;
      var prev = AiState.Autopilot.Contains(pid) ? AiState.AutopilotFlags[pid] : 0;
      if (clean == prev && (clean == 0) == !AiState.Autopilot.Contains(pid))
      {
        return clean;
      }

      AiState.AutopilotToggled[pid] = SimpleBot.Clock;
      AiState.AutopilotFlags[pid] = clean;
      if (clean != 0)
      {
        AiState.Autopilot.Add(pid);
        if ((clean & AiState.AutoHeroes) == 0)
        {
          ReleaseHeroes(p);
        }

        if ((clean & AiState.AutoProduction) == 0)
        {
          AiBuilder.Release(p);
        }

        SimpleBot.AddBot(p);
      }
      else
      {
        AiState.Autopilot.Remove(pid);
        AiState.AutopilotPerks.Remove(pid);
        ReleaseHeroes(p);
        SimpleBot.RemoveBot(p);
      }

      Notify(p, clean);
      var desc = DescribeFlags(clean, AiState.AutopilotPerks.Contains(pid));
      if (broadcastAll)
      {
        for (var i = 0; i < 24; i++)
        {
          var msg = i == pid
            ? (clean != 0
              ? "|cff00ffffAutopilot ON|r (" + desc + "). Toggle per system in your Hourglass of Fate."
              : "|cff00ffffAutopilot OFF|r -- you are in control again.")
            : GetPlayerName(p) + (clean != 0 ? " switched autopilot on (" + desc + ")." : " switched autopilot off.");
          DisplayTimedTextToPlayer(Player(i), 0, 0, 8, msg);
        }
      }
      else
      {
        var msg = clean != 0
          ? "|cff00ffffAutopilot:|r " + desc
          : "|cff00ffffAutopilot:|r All OFF (full manual control).";
        DisplayTimedTextToPlayer(p, 0, 0, 6, msg);
      }

      SimpleBot.LogPin("P" + I2S(pid) + " " + SimpleBot.FacName(p) + ": autopilot " + (clean != 0 ? "ON (" + desc + ")" : "OFF"));
      return clean;
    }

    internal static int ToggleFlag(player p, int bit)
    {
      if (!CanUseAutopilot(p))
      {
        return 0;
      }

      var cur = GetFlags(p);
      return SetFlags(p, cur ^ (bit & AiState.AutoAll), false);
    }

    internal static int ToggleAll(player p)
    {
      if (!CanUseAutopilot(p))
      {
        return 0;
      }

      var cur = GetFlags(p);
      return SetFlags(p, cur == AiState.AutoAll ? 0 : AiState.AutoAll, true);
    }

    internal static string DescribeFlags(int mask, bool perks)
    {
      if (mask == 0)
      {
        return "OFF";
      }

      var mode = perks ? "test perks" : "fair";
      if (mask == AiState.AutoAll)
      {
        return mode + ", all 5";
      }

      var parts = "";
      if ((mask & AiState.AutoUnits) != 0) parts += (parts.Length > 0 ? ", " : "") + "Units";
      if ((mask & AiState.AutoSpells) != 0) parts += (parts.Length > 0 ? ", " : "") + "Spells";
      if ((mask & AiState.AutoHourglass) != 0) parts += (parts.Length > 0 ? ", " : "") + "Hourglass";
      if ((mask & AiState.AutoHeroes) != 0) parts += (parts.Length > 0 ? ", " : "") + "Heroes";
      if ((mask & AiState.AutoProduction) != 0) parts += (parts.Length > 0 ? ", " : "") + "Production";
      return mode + ": " + parts;
    }

    private static void OnCommand()
    {
      var p = GetTriggerPlayer();
      if (!CanUseAutopilot(p))
      {
        return;
      }

      var pid = GetPlayerId(p);
      var raw = GetEventPlayerChatString().Trim();
      if (raw == "-autopilot")
      {
        ToggleAll(p);
        return;
      }

      if (raw == "-autopilot off")
      {
        SetFlags(p, 0, true);
        return;
      }

      if (raw == "-autopilot full")
      {
        AiState.AutopilotPerks.Remove(pid);
        SetFlags(p, AiState.AutoAll, true);
        return;
      }

      if (raw == "-autopilot perks" && AiDebug.Access != AiDebug.CommandAccess.Off)
      {
        AiState.AutopilotPerks.Add(pid);
        SetFlags(p, AiState.AutoAll, true);
        return;
      }

      if (!raw.StartsWith("-autopilot "))
      {
        return;
      }

      var rest = raw.Substring(11).Trim();
      if (rest.Length == 0)
      {
        return;
      }

      var parts = rest.Split(' ');
      var mask = AiState.AutoAll;
      var explicitMode = false;
      var explicitMask = 0;
      var validCount = 0;
      for (var i = 0; i < parts.Length; i++)
      {
        var tok = parts[i].Trim();
        if (tok.Length == 0) continue;
        if (tok == "-noheroes") { mask &= ~AiState.AutoHeroes; validCount++; }
        else if (tok == "-nohourglass") { mask &= ~AiState.AutoHourglass; validCount++; }
        else if (tok == "units") { explicitMode = true; explicitMask |= AiState.AutoUnits; validCount++; }
        else if (tok == "spells") { explicitMode = true; explicitMask |= AiState.AutoSpells; validCount++; }
        else if (tok == "hourglass") { explicitMode = true; explicitMask |= AiState.AutoHourglass; validCount++; }
        else if (tok == "heroes") { explicitMode = true; explicitMask |= AiState.AutoHeroes; validCount++; }
        else if (tok == "production") { explicitMode = true; explicitMask |= AiState.AutoProduction; validCount++; }
        else
        {
          return;
        }
      }

      if (validCount == 0)
      {
        return;
      }

      AiState.AutopilotPerks.Remove(pid);
      SetFlags(p, explicitMode ? explicitMask : mask, true);
    }
  }
}
