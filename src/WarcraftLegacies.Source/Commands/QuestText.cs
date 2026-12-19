using MacroTools.Commands;
using MacroTools.Extensions;
using MacroTools.Localization;

namespace WarcraftLegacies.Source.Commands;

/// <summary>
/// A <see cref="Command"/> that turns quest text on or off.
/// </summary>
public sealed class QuestText : Command
{
  /// <inheritdoc />
  public override string CommandText => "questtext";

  /// <inheritdoc />
  public override ExpectedParameterCount ExpectedParameterCount => new(1);

  /// <inheritdoc />
  public override CommandType Type => CommandType.Normal;

  /// <inheritdoc />
  // [SL] 0.88.1: clarify that -questtext off shortens story/quest banners while F9 World Chronicle keeps full lore
  public override string Description =>
    "Turns long quest and story banners on or off ('-questtext off' shows 1-line headlines, full story stays in F9 World Chronicle).";

  /// <inheritdoc />
  public override string Execute(player commandUser, params string[] parameters)
  {
    var input = parameters[0].ToLowerInvariant();
    bool? parsed = input switch
    {
      "true" or "on" => true,
      "false" or "off" => false,
      _ => null
    };

    if (parsed is null)
    {
      return "Invalid parameter. Please use 'true', 'false', 'on', or 'off'.";
    }

    PlayerData.ByHandle(commandUser).UpdatePlayerSetting("ShowQuestText", parsed.Value);
    return Loc.Format("Setting show quest text option to {value}.", ("{value}", parsed.Value.ToString()));
  }
}
