using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;

namespace WarcraftLegacies.Source.ShatteredLegacies.Testing
{
  // 0.85.1: "-testlayout <what>" -- a debug command (AiApi.RegisterDebugCommand: only where the bot's control commands
  // work, never in a release build) for the south's seals of the new layout. It skips the waiting turn and runs the
  // same code a real game runs.
  //   status : Un'Goro open / closed, the Veil of Uldum standing / failed (default)
  //   ungoro : Un'Goro's eruption weakens now (UngoroCrater.Open: the rocks die, the hazard starts)
  //   veil   : the Veil of Uldum fails now (UldumVeil.Fail; 0.85.2: in a game when Ahn'Qiraj holds the Throne of the
  //            Four Winds and the Vortex Pinnacle, or falls)
  public static class LayoutTest
  {
    private const string Command = "-testlayout";

    public static void Setup()
    {
      AiApi.RegisterDebugCommand(Command, OnCommand);
    }

    private static void OnCommand()
    {
      var p = GetTriggerPlayer();
      var msg = GetEventPlayerChatString();
      var args = msg.Length > Command.Length ? msg.Substring(Command.Length).ToLower() : "";
      var words = args.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
      var what = words.Length > 0 ? words[0] : "status";

      string reply;
      if (what == "ungoro")
      {
        UngoroCrater.Open();
        reply = "Un'Goro's passes are open (the hazard runs)";
      }
      else if (what == "veil")
      {
        UldumVeil.Fail();
        reply = "the Veil of Uldum failed";
      }
      else if (what == "status")
      {
        reply = "Un'Goro " + (UngoroCrater.IsOpen ? "open" : "closed until turn " + I2S(UngoroCrater.OpenTurn)) +
                ", Veil of Uldum " + (UldumVeil.IsOpen
                  ? "gone"
                  : "standing (Ahn'Qiraj holds the Throne + the Pinnacle: " +
                    (UldumVeil.ConstructsBroken() ? "yes" : "no") + ")");
      }
      else
      {
        reply = "-testlayout status | ungoro | veil";
      }

      DisplayTimedTextToPlayer(p, 0, 0, 30f, "|cffff9933[testlayout]|r " + reply);
      AiApi.Log("testlayout " + args + ": " + reply);
    }
  }
}
