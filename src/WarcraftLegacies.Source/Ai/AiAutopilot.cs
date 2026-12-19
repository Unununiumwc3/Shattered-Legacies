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
  // 0.35.0: -autopilot -- a human player hands their faction to the AI and takes it back with the same command.
  // While on, the slot is in SimpleBot.Bots, so it is played exactly like a bot (targets, defense, production,
  // quests it can see). Bot BONUSES depend on the command switch (AiDebug.Access):
  //   Off (release build) -> FAIR: no gold subsidy, no free techs/upgrades/revives, no starter kit, no scripted
  //                          missions or waves; 60 s cooldown between toggles. Usable in real multiplayer.
  //   HostOnly/Everyone   -> TEST: full bot treatment, no cooldown -- a test game shows how real bots perform.
  // No extra vision. Always available, also when AiDebug.Access is Off.
  internal static class AiAutopilot
  {
    private const float Cooldown = 60f;

    // 0.39.2: a leaving human's slot becomes a full bot (with the bot bonuses), instead of WL defeating the faction.
    // Called from WL's PlayerLeaves. Returns false if the AI cannot take it (no faction / already defeated).
    internal static bool TakeOverLeaver(player p)
    {
      var fac = p.GetPlayerData().Faction;
      if (fac == null || fac.ScoreStatus == ScoreStatus.Defeated)
      {
        return false;
      }

      var pid = GetPlayerId(p);
      AiState.Autopilot.Remove(pid); // a real bot now, not a (fair) autopilot -> full bot bonuses
      AiState.AutopilotNoHeroes.Remove(pid);
      AiState.AutopilotNoHourglass.Remove(pid);
      AiState.TakenOver.Add(pid);
      SimpleBot.AddBot(p);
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
        // 0.85.7 (N49): loose registration + strict token parsing in OnCommand for -autopilot [full|-noheroes|off]
        TriggerRegisterPlayerChatEvent(tr, Player(i), "-autopilot", false);
      }

      TriggerAddAction(tr, OnCommand);
    }

    private static bool Fair => AiDebug.Access == AiDebug.CommandAccess.Off;

    private static void ReleaseHeroes(player p)
    {
      AiPortals.ReleasePlayerHeroes(p);
      AiHeroVisits.ReleasePlayerHeroes(p);
      AiQuestRunner.ReleasePlayerHeroes(p);
      AiMissions.ReleasePlayerHeroes(p);
      AiRitual.ReleasePlayerHeroes(p);
    }

    private static void OnCommand()
    {
      var p = GetTriggerPlayer();
      var pid = GetPlayerId(p);
      if (GetPlayerController(p) != MAP_CONTROL_USER)
      {
        return;
      }

      var raw = GetEventPlayerChatString().Trim();
      bool wantOn;
      var noHeroes = false;
      var noHourglass = false;
      if (raw == "-autopilot")
      {
        wantOn = !AiState.Autopilot.Contains(pid);
      }
      else if (raw == "-autopilot off")
      {
        wantOn = false;
      }
      else if (raw == "-autopilot full")
      {
        wantOn = true;
      }
      else if (raw.StartsWith("-autopilot "))
      {
        wantOn = true;
        var rest = raw.Substring(11).Trim();
        if (rest.Length == 0)
        {
          return;
        }
        var parts = rest.Split(' ');
        var validCount = 0;
        for (var i = 0; i < parts.Length; i++)
        {
          var tok = parts[i].Trim();
          if (tok.Length == 0)
          {
            continue;
          }
          if (tok == "-noheroes")
          {
            noHeroes = true;
            validCount++;
          }
          else if (tok == "-nohourglass")
          {
            noHourglass = true;
            validCount++;
          }
          else
          {
            return; // strict token parsing: ignore unknown arguments
          }
        }
        if (validCount == 0)
        {
          return;
        }
      }
      else
      {
        return; // strict token parsing: ignore non-matching chat strings
      }

      var wasOn = AiState.Autopilot.Contains(pid);
      var wasNoHeroes = AiState.AutopilotNoHeroes.Contains(pid);
      var wasNoHourglass = AiState.AutopilotNoHourglass.Contains(pid);
      if (wantOn == wasOn && (!wantOn || (noHeroes == wasNoHeroes && noHourglass == wasNoHourglass)))
      {
        return;
      }

      if (Fair && AiState.AutopilotToggled.ContainsKey(pid) && SimpleBot.Clock - AiState.AutopilotToggled[pid] < Cooldown)
      {
        var wait = R2I(Cooldown - (SimpleBot.Clock - AiState.AutopilotToggled[pid])) + 1;
        DisplayTimedTextToPlayer(p, 0, 0, 6, "|cffffcc00-autopilot|r: wait " + I2S(wait) + " s before switching again.");
        return;
      }

      AiState.AutopilotToggled[pid] = SimpleBot.Clock;
      if (wantOn)
      {
        AiState.Autopilot.Add(pid);
        if (noHeroes)
        {
          AiState.AutopilotNoHeroes.Add(pid);
          ReleaseHeroes(p);
        }
        else
        {
          AiState.AutopilotNoHeroes.Remove(pid);
        }

        if (noHourglass)
        {
          AiState.AutopilotNoHourglass.Add(pid);
        }
        else
        {
          AiState.AutopilotNoHourglass.Remove(pid);
        }

        SimpleBot.AddBot(p);
      }
      else
      {
        AiState.Autopilot.Remove(pid);
        AiState.AutopilotNoHeroes.Remove(pid);
        AiState.AutopilotNoHourglass.Remove(pid);
        ReleaseHeroes(p);
        SimpleBot.RemoveBot(p);
      }

      var flags = "";
      if (noHeroes)
      {
        flags += ", no heroes";
      }
      if (noHourglass)
      {
        flags += ", no hourglass";
      }
      var mode = (Fair ? "fair" : "test") + (flags.Length > 0 ? flags : ", full");
      for (var i = 0; i < 24; i++)
      {
        var msg = i == pid
          ? (wantOn
            ? "|cff00ffffAutopilot ON|r (" + mode + "). Use -autopilot off, full, -noheroes, or -nohourglass."
            : "|cff00ffffAutopilot OFF|r -- you are in control again.")
          : GetPlayerName(p) + (wantOn ? " switched autopilot on (" + mode + ")." : " switched autopilot off.");
        DisplayTimedTextToPlayer(Player(i), 0, 0, 10, msg);
      }

      SimpleBot.LogPin("P" + I2S(pid) + " " + SimpleBot.FacName(p) + ": autopilot " + (wantOn ? "ON (" + mode + ")" : "OFF"));
    }
  }
}
