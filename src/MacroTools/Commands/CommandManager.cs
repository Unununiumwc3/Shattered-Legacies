using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using MacroTools.Extensions;
using MacroTools.Localization;

namespace MacroTools.Commands;
/// <summary>
/// Responsible for managing all <see cref="Command"/>s in the game.
/// </summary>
public static class CommandManager
{
  private const string CommandColor = "cffD27575";
  private static readonly List<Command> _registeredCommands = new();

  /// <summary>
  /// All <see cref="Command"/>s must be prefixed with this when entered into the chat.
  /// </summary>
  private const string Prefix = "-";

  /// <summary>
  /// Returns all registered <see cref="Command"/>s.
  /// </summary>
  public static ReadOnlyCollection<Command> GetAllCommands() => _registeredCommands.AsReadOnly();

  /// <summary>
  /// Registers a <see cref="Command"/>, allowing it to be fired when a player executes its command in the chat.
  /// </summary>
  public static void Register(Command command)
  {
    _registeredCommands.Add(command);
    command.OnRegister();
    trigger trigger = trigger.Create();
    trigger.RegisterSharedChatEvent($"{Prefix}{command.CommandText}", command.ExpectedParameterCount.Maximum == 0);
    trigger.AddAction(() =>
    {
      try
      {
        if (command.Type == CommandType.Cheat && !TestMode.CheatCondition(@event.Player))
        {
          return;
        }

        var enteredChatString = @event.PlayerChatString;
        if (!EnteredCommandEndsWithSpaceOrNothing(command, enteredChatString))
        {
          return;
        }

        var parameters = SplitParameters(command, enteredChatString);

        if (parameters.Length < command.ExpectedParameterCount.Minimum)
        {
          var notEnoughParamsMessage = Loc.Format(
            "You must supply at least {min} parameters. If you're trying to use a parameter with multiple words, try enclosing it in quotes.",
            ("{min}", command.ExpectedParameterCount.Minimum.ToString()));
          @event.Player.DisplayTextTo($"|{CommandColor}{command.CommandText}:|r {notEnoughParamsMessage}");
          return;
        }

        var message = command.Execute(@event.Player, parameters);
        // A command states most of its replies as a plain sentence, so the reply is resolved through the table as
        // well as the command's own name. A reply the table does not carry is returned unchanged.
        message = Loc.Get(message);
        @event.Player.DisplayTextTo(command.Type == CommandType.Cheat ? $"|{CommandColor}{Loc.Get("CHEAT")}:|r {message}" : $"|{CommandColor}{command.CommandText}:|r {message}");
      }
      catch (Exception ex)
      {
        Console.WriteLine($"Failed to execute command: {ex}");
      }
    });
  }

  /// <summary>Creates a dummy quest that players can read to see the available commands.</summary>
  public static void CreateInfoQuest()
  {
    // [SL] 0.89.5: group Commands and Cheats cleanly into readable paragraphs in F9.
    var commandQuest = quest.Create();
    commandQuest.SetTitle(Loc.Get("Commands"));
    commandQuest.SetIcon(@"ReplaceableTextures\CommandButtons\BTNDizzy.blp");
    commandQuest.IsEnabled = true;
    commandQuest.IsRequired = false;

    var normalDesc = "|cffffcc00=== Player Commands ===|r\n";
    foreach (var command in _registeredCommands)
    {
      if (command.Type == CommandType.Normal)
      {
        normalDesc += $"-{command.CommandText}: {Loc.Get(command.Description)}\n";
      }
    }

    normalDesc += "\n|cffffcc00=== Bot & Match Controls ===|r\n"
      + "-autopilot on|off|full|noheroes: toggle fair autopilot helpers\n"
      + "-questtext on|off: toggle story/quest chatter\n"
      + "-heroes: compact hero roster summary\n"
      + "-version: show map build version\n";
    commandQuest.SetDescription(normalDesc);

    var cheatQuest = quest.Create();
    cheatQuest.SetTitle(Loc.Get("Cheats & Debug"));
    cheatQuest.SetIcon(@"ReplaceableTextures\CommandButtons\BTNControlMagic.blp");
    cheatQuest.IsEnabled = true;
    cheatQuest.IsRequired = false;

    var resCheats = "";
    var unitCheats = "";
    var mapCheats = "";
    foreach (var command in _registeredCommands)
    {
      if (command.Type != CommandType.Cheat)
      {
        continue;
      }

      var line = $"-{command.CommandText}: {Loc.Get(command.Description)}\n";
      var key = command.CommandText.ToLower();
      if (key == "gold" || key == "food" || key == "god" || key == "nocd" || key == "skipturns" || key == "time" || key == "vision")
      {
        resCheats += line;
      }
      else if (key == "level" || key == "hp" || key == "mp" || key == "mana" || key == "addspell"
               || key == "removeallabilities" || key == "getunitabilities" || key == "getunitcurrentorder"
               || key == "spawn" || key == "destroy" || key == "remove" || key == "permakill" || key == "pause" || key == "tele")
      {
        unitCheats += line;
      }
      else
      {
        mapCheats += line;
      }
    }

    var cheatDesc = "|cffffcc00=== Economy, Time & God Mode ===|r\n" + resCheats
      + "\n|cffffcc00=== Selected Units & Heroes ===|r\n" + unitCheats
      + "\n|cffffcc00=== Factions, Quests & Map ===|r\n" + mapCheats
      + "\n|cffffcc00=== Debug Testkit (-testkit <topic>) ===|r\n"
      + "-testkit help: list all valid subcommands (typos never spawn units)\n"
      + "-testkit kits | items | foes | flyers | dalaran | council | marrowgar\n"
      + "-testkit brann | kit30 | qline | birds | rats | mole | aqtunnel | arena curator | flesh\n"
      + "-testkit boss b1|b2|b3|b4|b11|b12 | dig <site> | mount | gryphon | sounds\n"
      + "-testkit 30 heroes|units|themes|shop|keep\n";
    cheatQuest.SetDescription(cheatDesc);
  }

  private static bool EnteredCommandEndsWithSpaceOrNothing(Command command, string enteredChatString)
  {
    var commandLength = command.CommandText.Length + Prefix.Length;
    return enteredChatString.Length == commandLength ||
           enteredChatString[commandLength] == ' ';
  }

  private static string[] SplitParameters(Command command, string inputString)
  {
    //If there is only one parameter allowed, just ignore quotation marks and assume everything after the command
    //is a single parameter.
    if (command.ExpectedParameterCount.Maximum == 1)
    {
      var commandLength = command.CommandText.Length + Prefix.Length + 1;
      if (commandLength >= inputString.Length)
      {
        return Array.Empty<string>();
      }

      return new string[]
      {
        inputString.Substring(commandLength).Replace("\"", string.Empty)
      };
    }

    //First split by quotation marks, then by spaces, then remove the first word.
    //E.g. -team "Fel Horde" Alliance should return the parameters Fel Horde and Alliance.
    return inputString
      .Split('"')
      .Select((element, index) => index % 2 == 0
        ? element.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        : new string[] { element })
      .SelectMany(element => element)
      .Skip(1)
      .ToArray();
  }
}
