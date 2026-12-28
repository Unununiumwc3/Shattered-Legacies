using System;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Localization;
using WCSharp.Shared;

namespace WarcraftLegacies.Source.GameLogic.GameEnd;

/// <summary>
/// When a player leaves the game, their <see cref="Faction"/> is defeated.
/// </summary>
public static class PlayerLeaves
{
  private static void PlayerLeavesGame()
  {
    try
    {
      var triggerPlayer = @event.Player;

      var playerFaction = triggerPlayer.GetPlayerData().Faction;

      var message = playerFaction != null
          ? Loc.Format("{faction} has left the game.", ("{faction}", playerFaction.ColoredName))
          : Loc.Format("{playerName} has left the game.", ("{playerName}", triggerPlayer.Name));

      foreach (var player in Util.EnumeratePlayers(playerslotstate.Playing, mapcontrol.User))
      {
        player.DisplayTextTo(message);
      }

      // [SL] (0.89.0): if a human Brann leaves, clean up his world NPCs/digs and switch him to support hero before bot takeover
      if (WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot.SupportHero.TakeOver(triggerPlayer))
      {
        WarcraftLegacies.Source.Ai.AiAutopilot.TakeOverLeaver(triggerPlayer);
        return;
      }

      // [BOT] (0.39.2): the AI takes over the slot instead of defeating the faction -- the game stays
      // alive for the remaining players (Ai/AiAutopilot.cs). Falls back to WL's defeat if the AI declines.
      if (playerFaction != null && playerFaction.ScoreStatus != ScoreStatus.Defeated
          && WarcraftLegacies.Source.Ai.AiAutopilot.TakeOverLeaver(triggerPlayer))
      {
        return;
      }

      if (playerFaction != null && playerFaction.ScoreStatus != ScoreStatus.Defeated)
      {
        playerFaction.Defeat();
      }
    }
    catch (Exception ex)
    {
      Console.WriteLine($"Failed to execute {nameof(PlayerLeaves)}: {ex}");
    }
  }

  /// <summary>
  /// Sets up <see cref="PlayerLeaves"/>.
  /// </summary>
  public static void Setup()
  {
    trigger trigger = trigger.Create();
    foreach (var player in Util.EnumeratePlayers())
    {
      trigger.RegisterPlayerEvent(player, playerevent.Leave);
    }

    trigger.AddAction(PlayerLeavesGame);
  }
}
