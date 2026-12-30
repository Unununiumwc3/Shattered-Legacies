using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken
{
  // 0.54, BETRAYAL with a SPLIT; updated 0.82.0 (TODO C2 + N14):
  // - Trigger: Sylvanas slain by Scourge (permanently dead for Quel'thalas immediately). On Arthas's path, the split
  //   waits until Scourge's "The Culling" completes (or fails via Line of Succession); on Garithos's path, no Arthas gate.
  // - Decision: Bot Quel'thalas splits immediately. Human Quel'thalas gets a 3-minute timer bar (BetrayalDecisionSec)
  //   to choose the betrayal at the Hourglass (human becomes Forsaken, bot plays Quel'thalas). If he does not choose
  //   within 3 minutes, the split happens anyway: human stays Quel'thalas (can still take Sunfury later), while a bot
  //   plays the Forsaken on a free slot.
  // - Start & HQ (N14): Vengeance Landing (Objects0820.VengeanceLanding, unique worker-training building in Howling
  //   Fjord) replaces the old Northrend Altar start. It stays indestructible while the Forsaken do not own Undercity,
  //   and Icecrown Citadel's CP acts as their conquest seat while enslaved so if Scourge/Icecrown falls they join the
  //   conqueror and can rebuild. Taking Undercity transfers HQ invulnerability to Undercity and makes Vengeance Landing
  //   attackable.
  internal static class ForsakenBetrayal
  {
    private static unit _landing;
    private static bool _sylvanasSlainHandled;
    private static bool _splitHappened;
    private static timer _decisionTimer;
    private static timerdialog _decisionDialog;

    // 0.82.0 (N14): called when the Undercity is taken (QuestForsakenThrone) -- previous HQ becomes attackable.
    internal static void LandingVulnerable()
    {
      if (_landing != null && GetUnitTypeId(_landing) != 0)
      {
        SetUnitInvulnerable(_landing, false);
      }
    }

    // Legacy compatibility no-op (pre-0.82.0 Altar of the Queen start replaced by Vengeance Landing).
    internal static void AltarVulnerable()
    {
    }

    internal static void Prepare()
    {
      ForsakenSylvanas.Setup();
      ForsakenUndercity.Prepare();
      _landing = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), Objects0820.VengeanceLanding,
        ForsakenConfig.StartX, ForsakenConfig.StartY, 270f);
      SetUnitInvulnerable(_landing, true);
    }

    internal static void OnSylvanasSlain(player p)
    {
      if (_sylvanasSlainHandled)
      {
        return;
      }

      _sylvanasSlainHandled = true;
      var sylvanas = AllLegends.Quel.Sylvanas;
      sylvanas.PermanentlyKill();
      var fac = p.GetPlayerData().Faction;
      fac?.SetObjectLimit(ForsakenConfig.SylvanasRanger, 0);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 15, "|cffffcc00Sylvanas Windrunner has fallen to the Scourge.|r "
          + "Quel'thalas has lost its Ranger-General.");
      }
    }

    // Called by TimelineSystem when ObjectiveForsakenSplit completes (after Arthas condition if applicable).
    internal static void OnTriggerReady(player p, TurningPointDef def)
    {
      OnSylvanasSlain(p);
      if (_splitHappened || (AiApi.IsBot(p) && AiApi.ControlsHourglass(p)))
      {
        return; // bots & Hourglass autopilot split immediately via TimelineSystem
      }

      StartDecisionTimer(p, def);
    }

    private static void StartDecisionTimer(player p, TurningPointDef def)
    {
      CancelDecisionTimer();
      _decisionTimer = CreateTimer();
      TimerStart(_decisionTimer, ForsakenConfig.BetrayalDecisionSec, false, () =>
        AiApi.Safe("forsaken betrayal timeout", () => OnDecisionExpired(p, def)));
      _decisionDialog = CreateTimerDialog(_decisionTimer);
      TimerDialogSetTitle(_decisionDialog, "Forsaken Betrayal");
      TimerDialogDisplay(_decisionDialog, true);
      DisplayTimedTextToPlayer(p, 0, 0, 25,
        "|cffffcc00Betrayal: Forsaken is ready!|r You have 3 minutes to choose it at your Hourglass of Fate. "
        + "If you decline, the Forsaken will break away on their own under AI control while you remain Quel'thalas.");
      AiApi.LogPin("Forsaken betrayal timer started (180 s) for human P" + I2S(GetPlayerId(p)));
    }

    private static void CancelDecisionTimer()
    {
      if (_decisionDialog != null)
      {
        TimerDialogDisplay(_decisionDialog, false);
        DestroyTimerDialog(_decisionDialog);
        _decisionDialog = null;
      }

      if (_decisionTimer != null)
      {
        PauseTimer(_decisionTimer);
        DestroyTimer(_decisionTimer);
        _decisionTimer = null;
      }
    }

    // Human chose Forsaken (or bot split immediately): player becomes Forsaken, Quel'thalas moves to free slot as bot.
    internal static void Run(player p, TurningPointDef def)
    {
      if (_splitHappened)
      {
        return;
      }

      CancelDecisionTimer();
      var slot = SlotPool.Lease(SlotPool.RoleForsaken);
      if (slot == null)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 20, "|cffff6600No free player slot is left:|r the Forsaken cannot break away.");
        AiApi.LogPin("Forsaken betrayal for P" + I2S(GetPlayerId(p)) + " skipped: no free slot");
        return;
      }

      _splitHappened = true;
      var keep = new List<unit>();
      var hourglass = Hourglass.Get(GetPlayerId(p));
      if (hourglass != null)
      {
        keep.Add(hourglass);
      }

      var scourgeTeam = TeamOf("Scourge");
      SplitFaction.Run(p, slot, new ForsakenFaction(), keep, ForsakenConfig.StartGold, ForsakenConfig.StartLumber);
      SetupForsakenBase(p, scourgeTeam);
      p.RepositionCamera(ForsakenConfig.StartX, ForsakenConfig.StartY);
      AiApi.LogPin("Quel'thalas betrayal -> Forsaken P" + I2S(GetPlayerId(p)) + ", Quel'thalas -> P"
                   + I2S(GetPlayerId(slot)) + " (bot)");
    }

    // 3 minutes expired without human choosing: human keeps Quel'thalas, bot takes Forsaken on a free slot.
    private static void OnDecisionExpired(player quelPlayer, TurningPointDef def)
    {
      CancelDecisionTimer();
      if (_splitHappened)
      {
        return;
      }

      TimelineSystem.CloseDecision(def, quelPlayer);
      var slot = SlotPool.Lease(SlotPool.RoleForsaken);
      if (slot == null)
      {
        DisplayTimedTextToPlayer(quelPlayer, 0, 0, 20,
          "|cffff6600No free player slot is left:|r the Forsaken cannot break away.");
        AiApi.LogPin("Forsaken auto-split skipped: no free slot");
        return;
      }

      _splitHappened = true;
      var scourgeTeam = TeamOf("Scourge");
      SplitFaction.SpawnBotSuccessor(slot, new ForsakenFaction(), ForsakenConfig.StartGold, ForsakenConfig.StartLumber);
      SetupForsakenBase(slot, scourgeTeam);
      TimelineSystem.GrantArrivalIncome(slot);
      var starterTimer = CreateTimer();
      TimerStart(starterTimer, 3f, false, () =>
      {
        PauseTimer(starterTimer);
        DestroyTimer(starterTimer);
        AiApi.Safe("forsaken bot starter", () => AiApi.GiveStarterProduction(slot));
      });
      if (!string.IsNullOrEmpty(def.Announcement))
      {
        RosterSwap.Announce(def.Announcement);
      }

      PingMinimap(ForsakenConfig.StartX, ForsakenConfig.StartY, 5f);
      AiApi.LogPin("Quel'thalas declined betrayal -> human stays Quel'thalas P" + I2S(GetPlayerId(quelPlayer))
                   + ", bot Forsaken -> P" + I2S(GetPlayerId(slot)));
    }

    private static void SetupForsakenBase(player forsakenPlayer, Team scourgeTeam)
    {
      if (_landing != null && GetUnitTypeId(_landing) != 0)
      {
        SetUnitOwner(_landing, forsakenPlayer, true);
        SetUnitInvulnerable(_landing, true); // stays indestructible while Forsaken do not own Undercity (N14)
      }

      Spawn.Units(forsakenPlayer, ForsakenConfig.StartX, ForsakenConfig.StartY - 220f, ForsakenConfig.StartUnits);
      ForsakenSylvanas.Spawn(forsakenPlayer, ForsakenConfig.StartX + 140f, ForsakenConfig.StartY - 220f);
      ChangeTeam.JoinOrAlone(forsakenPlayer, scourgeTeam);
      // 0.88.2: fallback starting-CP rule -- clear neutral wolves near Howling Fjord and grant n02J to Forsaken.
      var fjCp = AiApi.SafeCp(UNIT_N02J_HOWLING_FJORDS);
      if (fjCp != null && fjCp.Unit != null)
      {
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, GetUnitX(fjCp.Unit), GetUnitY(fjCp.Unit), 900f, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (u != fjCp.Unit && GetOwningPlayer(u) == Player(PLAYER_NEUTRAL_AGGRESSIVE)
              && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
          {
            RemoveUnit(u);
          }
        }

        DestroyGroup(g);
        StartCps.Force(forsakenPlayer, UNIT_N02J_HOWLING_FJORDS);
      }

      // 0.84.0 (N69): before taking Undercity, Howling Fjord (n02J) is their conquest seat (was Icecrown Citadel).
      Conquest.Register(forsakenPlayer, UNIT_N02J_HOWLING_FJORDS, null, keepTeam: true,
        conquestText: "|cffffcc00Howling Fjord has fallen!|r Freed from the Lich King's hold, the Forsaken pledge themselves to their liberators.");
    }

    private static Team TeamOf(string factionName)
    {
      foreach (var f in FactionManager.GetAllFactions())
      {
        if (f.Name == factionName && f.Player != null)
        {
          return f.Player.GetPlayerData().Team;
        }
      }

      return null;
    }
  }
}
