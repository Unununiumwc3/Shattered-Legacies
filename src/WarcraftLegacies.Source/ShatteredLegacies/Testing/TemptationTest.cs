using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari;

namespace WarcraftLegacies.Source.ShatteredLegacies.Testing
{
  // 0.85.0: "-testtempt <what> [who]" -- a debug command (AiApi.RegisterDebugCommand: only where the bot's control
  // commands work, never in a release build) for the Legion's temptation slot and the Horde chain (DESIGN
  // "Timelines" 17). It skips the waiting -- a weakened target, 500 gold, the 5 s tick -- and then runs the same
  // Open / Resolve code a real game runs. who = orcs | tauren | trolls | forsaken | scarlet.
  //   status          : Kil'jaeden, the slot, every choice (closed / open / resolved), targets, CPs, chain flags (default)
  //   weaken <who>    : the target counts as weakened (capital attacked) -- within 5 s the Legion's Hourglass shows the
  //                     offer button (human Legion) or the Legion bot buys it (checks the real unlock path)
  //   offer <who>     : opens the Legion offer at once (orcs, forsaken, scarlet): 90 s timer, Accept / Refuse on the
  //                     target's Hourglass, a bot target rolls after 6 s
  //   chain           : opens D19 Cenarius' Call (Tauren) and D20 N'Zoth's Call (trolls) without the orcs accepting
  //   accept <who>    : answers an open choice with Accept, as if the target clicked it
  //   refuse <who>    : the same with Refuse
  //   hakkar          : gives the trolls the ritual's reward without the ritual (Hakkar at Zul'Gurub, level 10)
  //   kj              : Kil'jaeden leaves Argus (as if Sunfury finished "The Deceiver") -- the slot closes for good
  //   reset           : forgets the choices' state (NOT their effects: teams, heroes, exiles stay) to test again
  // Typical run: "-testtempt offer orcs", "-testtempt accept orcs" (Neeru replaces Thrall, the chain opens),
  // "-testtempt accept trolls" (Old Gods, Vol'jin exiled), "-testtempt hakkar", "-testtempt status".
  public static class TemptationTest
  {
    private const string Command = "-testtempt";

    public static void Setup()
    {
      AiApi.RegisterDebugCommand(Command, OnCommand);
    }

    private static void OnCommand()
    {
      var p = GetTriggerPlayer();
      var msg = GetEventPlayerChatString();
      var args = msg.Length > Command.Length ? msg.Substring(Command.Length).ToLower() : "";
      // the same splitting WL's CommandManager uses (proven under CSharp.lua)
      var words = args.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
      var what = words.Length > 0 ? words[0] : "status";
      var who = words.Length > 1 ? words[1] : "";
      var index = TemptationManager.DebugIndex(who);

      string reply;
      if (what == "" || what == "status")
      {
        reply = TemptationManager.DebugStatus();
      }
      else if (what == "weaken" || what == "offer" || what == "accept" || what == "refuse")
      {
        if (index < 0)
        {
          reply = "who: orcs, tauren, trolls, forsaken or scarlet";
        }
        else if (what == "weaken")
        {
          var target = TemptationManager.DebugWeaken(index);
          reply = target == null
            ? "no living " + who + " faction"
            : who + " (P" + I2S(GetPlayerId(target)) + ") counts as weakened for 10 minutes -- the offer unlocks within 5 s";
        }
        else if (what == "offer")
        {
          reply = TemptationManager.DebugOffer(index);
        }
        else
        {
          reply = TemptationManager.DebugResolve(index, what == "accept");
        }
      }
      else if (what == "chain")
      {
        TemptationManager.DebugOpenHordeChain();
        reply = "D19 (Tauren) and D20 (trolls) opened where those factions are alive";
      }
      else if (what == "hakkar")
      {
        reply = SummonHakkar();
      }
      else if (what == "kj")
      {
        TemptationManager.OnKiljaedenLost();
        reply = "Kil'jaeden left Argus -- the Legion's temptation slot is closed for good";
      }
      else if (what == "reset")
      {
        TemptationManager.DebugReset();
        reply = "choices forgotten (teams, heroes and exiles stay as they are)";
      }
      else
      {
        reply = "-testtempt status | weaken <who> | offer <who> | chain | accept <who> | refuse <who> | hakkar | kj | reset";
      }

      DisplayTimedTextToPlayer(p, 0, 0, 30f, "|cffff9933[testtempt]|r " + reply);
      AiApi.Log("testtempt " + args + ": " + reply);
    }

    private static string SummonHakkar()
    {
      if (TemptationChains.HakkarSummoned)
      {
        return "Hakkar is already summoned";
      }

      for (var pid = 0; pid < 24; pid++)
      {
        var fac = Player(pid).GetPlayerData().Faction;
        if (fac != null && (fac.Name == ZandalariFaction.FactionName || fac.Name == ZandalariFaction.ZandalariName
                            || fac.Name == ZandalariFaction.EmpireName))
        {
          TemptationChains.SummonHakkar(fac);
          return "Hakkar summoned for P" + I2S(pid);
        }
      }

      return "no troll faction in this game";
    }
  }
}
