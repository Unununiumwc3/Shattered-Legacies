using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.2: the League Office beside the Contract Board; it replaces the Field Journal window. Row 1: the two running jobs
  // (click = ping) and "give up"; row 2: where do I dig, nearest workshop, nearest travel master -- or, while a finding waits
  // for it, the choices; row 3: two gadgets, the Keeper's Map, V0-L7R-0N. A button is there only while it does something.
  internal static class LeagueOffice
  {
    private const float OfficeX = 21600f;
    private const float OfficeY = 23808f;
    private const float ConfirmSeconds = 6f;

    internal static unit Building;
    private static AiRepeat _task;
    private static int _confirmId;
    private static float _confirmUntil;

    // the ability ids in AdventurerConfig.OfficeButtonIds
    private const int Job = 0;      // 0-1
    private const int GiveUp = 2;   // 2-3
    private const int FindDig = 4;
    private const int FindWorkshop = 5;
    private const int FindTravel = 6;
    private const int Choice = 7;   // 7-9
    private const int Gadget = 10;  // 10-11
    private const int Map = 12;
    private const int Titan = 13;

    internal static void Setup()
    {
      if (Building != null)
      {
        return;
      }

      Building = CreateUnit(AdventurerState.Owner, AdventurerConfig.OfficeUnitId, OfficeX, OfficeY, 270f);
      SetUnitInvulnerable(Building, true);
      for (var i = 0; i < AdventurerConfig.OfficeButtonIds.Length; i++)
      {
        CommandButtons.OnClick(AdventurerConfig.OfficeButtonIds[i], i, c => Clicked(c.Building, c.Index));
      }

      _task = AiApi.Every("brann league office", 2f, Refresh);
    }

    internal static void Stop()
    {
      _task?.Stop();
      _task = null;
      if (Building != null)
      {
        RemoveUnit(Building);
        Building = null;
      }
    }

    private static void Button(int index, int place, bool shown, string title, string text)
    {
      var id = AdventurerConfig.OfficeButtonIds[index];
      if (shown)
      {
        CommandButtons.Text(id, place, title, text, "");
      }

      CommandButtons.Show(Building, id, shown);
    }

    internal static void Refresh()
    {
      if (Building == null || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      for (var i = 0; i < Locks.MaxActiveContracts; i++)
      {
        var c = i < ContractEngine.Active.Count ? ContractEngine.Active[i] : null;
        Button(Job + i, i, c != null, c == null ? "" : c.Def.Title, c == null ? "" : JobText(c));
        Button(GiveUp + i, 2 + i, c != null, c == null ? "" : "Give up: " + c.Def.Title, c == null ? "" : GiveUpText(c));
      }

      var choosing = EventContracts.OpenChoice();
      for (var i = 0; i < 3; i++)
      {
        var text = choosing == null ? "" : EventContracts.ChoiceText(choosing, i);
        Button(Choice + i, 4 + i, text != "", "Choice " + I2S(i + 1), choosing == null ? "" : choosing.Def.Title
          + ": what do you do with what you found?|n|n|cffffffff" + text + "|r|n|nWithout a choice the first one counts.");
      }

      var free = choosing == null;
      Button(FindDig, 4, free && (Dig.HasActive || OddJobs.HasActive), "Where do I dig?", "Pings the place on the minimap.|n|n"
        + (Dig.HasActive ? Dig.Describe() : "") + (Dig.HasActive && OddJobs.HasActive ? "|n" : "")
        + (OddJobs.HasActive ? OddJobs.Describe() : ""));
      Button(FindWorkshop, 5, free, "Nearest workshop", "Pings the nearest open League Workshop: supplies, digs, Odd Jobs, smith.|n|n"
        + "You wake up at |cffffffff" + AdventurerState.LastWorkshopName + "|r after a defeat.");
      Button(FindTravel, 6, free, "Nearest travel master",
        "Pings the nearest travel master. Ships, gryphons and zeppelins carry you across the sea for Favor.");

      for (var i = 0; i < 2; i++)
      {
        Button(Gadget + i, 8 + i, Gadgets.NameOf(i) != "", Gadgets.NameOf(i), Gadgets.StateOf(i));
      }

      // Section 2: old Office exposes Oath on Map slot when Endgame is off, and Mount toggle on Titan slot when Endgame is off
      if (Features.BrannEndGame)
      {
        Button(Map, 10, true, "Keeper's Map", ObelisksAndKey.MapText());
        var titan = TitanVoltron.ButtonTitle();
        Button(Titan, 11, titan != "", titan, "The old titan of the Keepers: get in, get out, or rebuild its wreck.");
      }
      else
      {
        var showOath = Features.BrannOath && AdventurerState.SwornTeam == null;
        var canSwear = Oath.CanSwearManual(out var why);
        var oathTitle = !canSwear ? "The Oath (" + why + ")"
          : LeagueDesk.IsConfirmingOath() ? "Sure? Swear the Oath" : "Swear the Oath (x2)";
        var preview = Oath.PreviewTeam(out _);
        Button(Map, 10, showOath, oathTitle,
          Loyalty.FormatStandingShort(4) + "|nYou would join: " + (preview != null ? preview.Name : "Ironforge"));

        var mountTitle = AdventurerState.UseGryphonMount ? "Mount: Gryphon" : "Mount: Ram";
        Button(Titan, 11, AdventurerState.GryphonUnlocked, mountTitle,
          "Click to switch what Saddle Up [F] calls between Ram and Gryphon.");
      }
    }

    internal static string JobText(ContractInstance c) =>
      "|cffffcc00Now:|r " + c.StepText + "|n|cffffcc00Client:|r " + LeagueDesk.ClientAndTeam(c.ClientSlot)
      + "|n|cffffcc00Time:|r " + (c.GoalReached ? "done, waiting for the choice" : ContractBoard.Turns(c.DeadlineTurn - GameTimeManager.Turn) + " left")
      + "|n|n|cff80ff80Click to ping the place.|r";

    private static string GiveUpText(ContractInstance c) => (ContractEngine.AbandonIsFree(c)
        ? "You have just accepted it: giving it up costs nothing now."
        : "Costs 2 Favor, and this kind of contract is not offered for 10 turns.")
      + " The client gets his gold back.|n|n" + (LeagueDesk.IsConfirmingGiveUp(c.Id) ? "|cffff4040Click again to confirm.|r" : "Click twice.");

    private static void Clicked(unit building, int index)
    {
      if (index < GiveUp)
      {
        LeagueDesk.ShowJob(index);
      }
      else if (index < FindDig)
      {
        LeagueDesk.ClickGiveUp(index - GiveUp);
      }
      else if (index == FindDig)
      {
        LeagueDesk.ShowDigOrWorkshop();
      }
      else if (index == FindWorkshop)
      {
        Workshops.PingNearest();
      }
      else if (index == FindTravel)
      {
        TravelMasters.PingNearest();
      }
      else if (index < Gadget)
      {
        LeagueDesk.PickChoice(index - Choice);
      }
      else if (index < Map)
      {
        Gadgets.Use(index - Gadget);
      }
      else if (index == Map)
      {
        if (Features.BrannEndGame)
        {
          ObelisksAndKey.DigForKeyNow();
        }
        else
        {
          LeagueDesk.ClickSwearOath();
        }
      }
      else
      {
        if (Features.BrannEndGame)
        {
          TitanVoltron.UseButton();
        }
        else
        {
          LeagueDesk.ToggleMount();
        }
      }

      Refresh();
    }
  }
}
