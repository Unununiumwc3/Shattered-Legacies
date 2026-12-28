using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.2: the Contract Board, a building beside the Hourglasses. One button per faction that has work for him, always in
  // the same place: north Alliance / south Alliance / Kalimdor from top to bottom (the fifth of Kalimdor at the end of the
  // first row). A faction can have one open posting, so its button IS the contract: the tooltip says what, where, how far,
  // what it pays and how long it waits, a click accepts it. A fallback faction keeps the button of its player.
  internal static class ContractBoard
  {
    private const float BoardX = 21600f; // the free ground left of the Hourglasses (Timelines/Core/Hourglass.cs)
    private const float BoardY = 23584f;
    private const int Places = 12;

    internal static unit Building;
    private static AiRepeat _task;
    private static string[] _home =
    {
      "Lordaeron", "Dalaran", "Quel'thalas", "Darkspear Tribe",
      "Stormwind", "Ironforge", "Kul'tiras", "",
      "Orcish Horde", "Tauren Tribes", "Druids", "Sentinels"
    };
    private static int[] _placeOf = new int[24];     // player -> 1 + his place, 0 = none yet
    private static int[] _contractAt = new int[12];  // place -> number of the contract, 0 = no button

    internal static void Setup()
    {
      if (Building != null)
      {
        return;
      }

      Building = CreateUnit(AdventurerState.Owner, AdventurerConfig.BoardUnitId, BoardX, BoardY, 270f);
      SetUnitInvulnerable(Building, true);
      for (var i = 0; i < Places; i++)
      {
        CommandButtons.OnClick(AdventurerConfig.BoardButtonIds[i], i, c => Clicked(c.Building, c.Index));
      }

      AdventurerUtil.After(5f, "brann board places", GivePlaces);
      _task = AiApi.Every("brann contract board", 3f, Refresh);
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

    // by the faction a player starts with; whoever has no place of his own gets a free one with his first posting
    private static void GivePlaces()
    {
      for (var p = 0; p < 24; p++)
      {
        var name = Player(p).GetPlayerData().Faction?.Name ?? "";
        for (var i = 0; i < Places; i++)
        {
          if (name != "" && _home[i] == name)
          {
            _placeOf[p] = i + 1;
          }
        }
      }
    }

    private static int PlaceFor(int pid)
    {
      if (_placeOf[pid] > 0 && _contractAt[_placeOf[pid] - 1] == 0)
      {
        return _placeOf[pid] - 1;
      }

      for (var i = Places - 1; i >= 0; i--)
      {
        var taken = _contractAt[i] != 0;
        for (var p = 0; p < 24 && !taken; p++)
        {
          taken = _placeOf[p] == i + 1 && Diplomacy(p);
        }

        if (!taken)
        {
          return i;
        }
      }

      for (var i = 0; i < Places; i++)
      {
        if (_contractAt[i] == 0)
        {
          return i;
        }
      }

      return -1; // more than twelve postings: it gets a button as soon as one is free
    }

    private static bool Diplomacy(int pid) => Slot.Diplomacy.MayHire(Player(pid));

    private static ContractInstance Find(int id)
    {
      for (var i = 0; i < ContractEngine.Posted.Count; i++)
      {
        if (ContractEngine.Posted[i].Id == id)
        {
          return ContractEngine.Posted[i];
        }
      }

      return null;
    }

    internal static void Refresh()
    {
      if (Building == null || !AdventurerState.Active || !AdventurerState.IsHuman)
      {
        return;
      }

      for (var i = 0; i < Places; i++)
      {
        if (_contractAt[i] != 0 && Find(_contractAt[i]) == null)
        {
          _contractAt[i] = 0;
          CommandButtons.Show(Building, AdventurerConfig.BoardButtonIds[i], false);
        }
      }

      for (var i = 0; i < ContractEngine.Posted.Count; i++)
      {
        var c = ContractEngine.Posted[i];
        var place = -1;
        for (var k = 0; k < Places; k++)
        {
          if (_contractAt[k] == c.Id)
          {
            place = k;
          }
        }

        if (place < 0)
        {
          place = PlaceFor(c.ClientSlot);
          if (place < 0)
          {
            continue;
          }

          _contractAt[place] = c.Id;
        }

        Write(place, c);
        CommandButtons.Show(Building, AdventurerConfig.BoardButtonIds[place], true);
      }

      BlzSetUnitName(Building, "Contract Board (" + I2S(ContractEngine.Posted.Count) + " open)");
    }

    internal static int TurnsOpen(ContractInstance c) => c.PostedTurn + ContractEngine.ExpiryTurns - GameTimeManager.Turn;

    // the posting that disappears first
    internal static ContractInstance MostUrgent()
    {
      ContractInstance best = null;
      for (var i = 0; i < ContractEngine.Posted.Count; i++)
      {
        var c = ContractEngine.Posted[i];
        if (best == null || TurnsOpen(c) < TurnsOpen(best))
        {
          best = c;
        }
      }

      return best;
    }

    private static void Write(int place, ContractInstance c)
    {
      var left = TurnsOpen(c);
      var size = c.Def.Size;
      var faction = Player(c.ClientSlot).GetPlayerData().Faction;
      var title = (left <= 1 ? "|cffff4040" : "|cffffffff") + c.Def.Title + "|r -- " + AdventurerUtil.FactionName(c.ClientSlot);
      var text = c.Def.Summary
                 + "|n|n|cffffcc00Where:|r " + ContractSites.PlaceName(c) + AdventurerUtil.WayFromHero(c.TargetX, c.TargetY)
                 + "|n|cffffcc00Pay:|r " + I2S(c.BaseFee) + " gold, " + I2S(ContractSize.Favor(size)) + " Favor, "
                 + I2S(ContractSize.Xp(size)) + " experience"
                 + "|n|cffffcc00Time:|r on the board for " + Turns(left) + ", then " + Turns(ContractSize.Turns(size)) + " to do it"
                 + (c.Def.Tags == "" ? "" : "|n|cffffcc00Expect:|r " + c.Def.Tags.Substring(1, c.Def.Tags.Length - 2))
                 + "|n|n|cff80ff80Click to accept.|r";
      CommandButtons.Text(AdventurerConfig.BoardButtonIds[place], place, title, text, faction?.Icon ?? "");
    }

    internal static string Turns(int n) => n == 1 ? "1 turn" : I2S(n < 0 ? 0 : n) + " turns";

    private static void Clicked(unit building, int place)
    {
      var c = Find(_contractAt[place]);
      if (c == null)
      {
        Tell.NoteBrann("That contract is gone.");
      }
      else if (ContractEngine.Accept(c.Id))
      {
        c.PingBrann(c.TargetX, c.TargetY);
        Tell.NoteBrann("Accepted: " + c.Def.Title + ". The witness waits at the ping.");
      }

      Refresh();
    }
  }
}
