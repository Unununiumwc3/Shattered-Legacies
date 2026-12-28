using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World
{
  // 0.89.0: Favor = lumber of Brann's player, capped at 15, plus 10 g/turn League stipend (3.1).
  // One method Favor.Pay(cost, reason) is used by every Brann system.
  internal static class Favor
  {
    private static int _lastStipendTurn;

    internal static void Setup()
    {
      if (!AdventurerState.Active || AdventurerState.Owner == null)
      {
        return;
      }

      Set(AdventurerConfig.StartFavor);
      _lastStipendTurn = GameTimeManager.Turn;
      AiApi.Every("brann favor", 5f, Tick);
    }

    internal static int ClampValue(int value)
    {
      if (value < 0)
      {
        return 0;
      }

      return value > AdventurerConfig.FavorCap ? AdventurerConfig.FavorCap : value;
    }

    internal static int Get()
    {
      if (AdventurerState.Owner == null)
      {
        return 0;
      }

      return GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_LUMBER);
    }

    internal static void Set(int amount)
    {
      if (AdventurerState.Owner == null)
      {
        return;
      }

      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_LUMBER, ClampValue(amount));
    }

    internal static void Add(int amount, string reason)
    {
      if (AdventurerState.Owner == null || amount <= 0)
      {
        return;
      }

      var cur = Get();
      var next = ClampValue(cur + amount);
      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_LUMBER, next);
      if (AdventurerState.IsHuman && next > cur)
      {
        Float("+" + I2S(next - cur) + " Favor");
      }

      AiApi.Log("brann favor +" + I2S(next - cur) + " (" + reason + ")");
    }

    // 0.89.2: over his head instead of a line of chat (the note of the contract or the dig says it, too)
    private static void Float(string text)
    {
      var hero = AdventurerState.Hero;
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      var tag = CreateTextTag();
      SetTextTagText(tag, text, 0.024f);
      SetTextTagPos(tag, GetUnitX(hero), GetUnitY(hero), 60f);
      SetTextTagColor(tag, 64, 255, 144, 255);
      SetTextTagVelocity(tag, 0f, 0.03f);
      SetTextTagVisibility(tag, GetLocalPlayer() == AdventurerState.Owner);
      SetTextTagPermanent(tag, false);
      SetTextTagLifespan(tag, 3f);
      SetTextTagFadepoint(tag, 2f);
    }

    internal static bool Pay(int cost, string reason)
    {
      if (cost <= 0)
      {
        return true;
      }

      if (AdventurerState.Owner == null)
      {
        return false;
      }

      var cur = Get();
      if (cur < cost)
      {
        if (AdventurerState.IsHuman)
        {
          DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 6,
            "|cffff6600Not enough Favor|r (" + I2S(cost) + " needed for " + reason + ", have " + I2S(cur) + ").");
        }

        return false;
      }

      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_LUMBER, cur - cost);
      AiApi.Log("brann favor -" + I2S(cost) + " (" + reason + ")");
      return true;
    }

    internal static void SpendUpTo(int amount)
    {
      if (amount <= 0 || AdventurerState.Owner == null)
      {
        return;
      }

      var cur = Get();
      var next = cur > amount ? cur - amount : 0;
      SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_LUMBER, next);
    }

    private static void Tick()
    {
      if (!AdventurerState.Active || AdventurerState.Owner == null)
      {
        return;
      }

      // Always enforce the cap in case a shared quest awards Knowledge (lumber)
      var cur = Get();
      if (cur > AdventurerConfig.FavorCap)
      {
        SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_LUMBER, AdventurerConfig.FavorCap);
      }

      // League stipend: 10 gold per turn (B 3.1)
      var turn = GameTimeManager.Turn;
      if (turn > _lastStipendTurn)
      {
        var diff = turn - _lastStipendTurn;
        _lastStipendTurn = turn;
        var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
        SetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD, gold + diff * AdventurerConfig.StipendPerTurn);
      }
    }
  }
}
