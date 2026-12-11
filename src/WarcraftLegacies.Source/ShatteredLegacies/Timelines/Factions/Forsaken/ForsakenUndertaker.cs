using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken
{
  /// <summary>
  /// 0.81.4 (N5, maintainer): the Forsaken Undertaker -- corpse looters of the Royal Apothecary Society
  /// (content_0814.py: the Zombie, tinted; 35 gold, 1 food). At most 3, trained at the Graveyard once "Plague Research"
  /// first pays (Unlock: the limit 0 -> 3, and one Undertaker for free at the Graveyard or the Forsaken's hero, so a bot
  /// has one too). "Loot the Dead": every 5 seconds each Undertaker strips the nearest corpse within 300 for 10 gold;
  /// all of a player's Undertakers together make at most 150 gold a minute, however many corpses lie about.
  /// </summary>
  internal static class ForsakenUndertaker
  {
    internal const int Limit = 3;
    private const int GoldPerCorpse = 10;
    private const int CapPerMinute = 150;
    private const float Reach = 300f;
    private static readonly int[] Earned = new int[24];
    private static readonly bool[] Unlocked = new bool[24];
    private static bool _started;

    internal static void Unlock(player p)
    {
      var id = GetPlayerId(p);
      if (id >= 24 || Unlocked[id])
      {
        return;
      }

      Unlocked[id] = true;
      p.GetPlayerData().Faction?.ModObjectLimit(Objects0814.ForsakenUndertaker, Limit);
      if (Spot(p, out var x, out var y))
      {
        CreateUnit(p, Objects0814.ForsakenUndertaker, x, y - 192f, 270f);
      }

      DisplayTimedTextToPlayer(p, 0, 0, 15f,
        "|cffffcc00Plague Research:|r the Royal Apothecary Society sends its first |cffffcc00Undertaker|r. Train up to "
        + "3 at the Graveyard: every 5 seconds each strips a corpse nearby for 10 gold (at most 150 gold a minute).");
      Start();
    }

    // a Graveyard of theirs, else one of their heroes
    private static bool Spot(player p, out float x, out float y)
    {
      x = 0f;
      y = 0f;
      var grave = false;
      var hero = false;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (grave || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        if (GetUnitTypeId(u) == ForsakenObjects.Graveyard)
        {
          grave = true;
          x = GetUnitX(u);
          y = GetUnitY(u);
        }
        else if (!hero && IsUnitType(u, UNIT_TYPE_HERO))
        {
          hero = true;
          x = GetUnitX(u);
          y = GetUnitY(u);
        }
      }

      DestroyGroup(g);
      return grave || hero;
    }

    private static void Start()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      AiApi.Every("undertaker minute", 60f, () =>
      {
        for (var i = 0; i < Earned.Length; i++)
        {
          Earned[i] = 0;
        }
      });
      AiApi.Every("undertakers", 5f, () =>
      {
        for (var i = 0; i < 24; i++)
        {
          if (Unlocked[i])
          {
            Loot(Player(i));
          }
        }
      });
    }

    private static void Loot(player p)
    {
      var id = GetPlayerId(p);
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (Earned[id] + GoldPerCorpse > CapPerMinute)
        {
          continue;
        }

        if (GetUnitTypeId(u) != Objects0814.ForsakenUndertaker || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
        {
          continue;
        }

        var corpse = Nearest(GetUnitX(u), GetUnitY(u));
        if (corpse == null)
        {
          continue;
        }

        var cx = GetUnitX(corpse);
        var cy = GetUnitY(corpse);
        RemoveUnit(corpse);
        Earned[id] += GoldPerCorpse;
        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + GoldPerCorpse);
        DestroyEffect(AddSpecialEffect(@"Objects\Spawnmodels\Undead\UndeadDissipate\UndeadDissipate.mdl", cx, cy));
        SetUnitAnimation(u, "attack");
        var tag = CreateTextTag();
        SetTextTagText(tag, "|cffffcc00+10|r", 0.023f);
        SetTextTagPos(tag, cx, cy, 60f);
        SetTextTagVelocity(tag, 0f, 0.03f);
        SetTextTagPermanent(tag, false);
        SetTextTagLifespan(tag, 2f);
        SetTextTagFadepoint(tag, 1f);
        SetTextTagVisibility(tag, GetLocalPlayer() == p);
      }

      DestroyGroup(g);
    }

    // a corpse: a dead unit that is no hero, building or summon and still lies there
    private static unit Nearest(float x, float y)
    {
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, Reach, null);
      unit best = null;
      var bestD = 1e12f;
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) == 0 || !IsUnitType(u, UNIT_TYPE_DEAD) || IsUnitType(u, UNIT_TYPE_HERO)
            || IsUnitType(u, UNIT_TYPE_STRUCTURE) || IsUnitType(u, UNIT_TYPE_SUMMONED)
            || IsUnitType(u, UNIT_TYPE_MECHANICAL))
        {
          continue;
        }

        var dx = GetUnitX(u) - x;
        var dy = GetUnitY(u) - y;
        if (dx * dx + dy * dy < bestD)
        {
          bestD = dx * dx + dy * dy;
          best = u;
        }
      }

      DestroyGroup(g);
      return best;
    }
  }
}
