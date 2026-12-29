using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt
{
  // 0.89.0: Illidan the Thief.
  // Takes 1 non-essential item per kill (max 3/game, +40 dmg / +600 HP cap). Drinks 1/5 per turn over 5 turns.
  // Returned if Illidan dies in time OR Brann channels 10 s at Black Temple (7424, -29984).
  internal static class IllidanThief
  {
    internal const int MaxStolenPerGame = 3;
    internal const int MaxDmgCap = 40;
    internal const int MaxHpCap = 600;
    internal const float BlackTempleX = 7424f;
    internal const float BlackTempleY = -29984f;

    internal static int ItemsStolenCount;
    internal static int StolenItemId;
    internal static int DrinkStep; // 0..5
    internal static int TotalBonusDmg;
    internal static int TotalBonusHp;
    internal static int IllidanOwnerSlot = -1;

    private static int _lastDrinkTurn = -1;
    private static float _breakInSec;
    private static unit _thief;      // the hero who drinks
    private static int _itemDmg;     // what he drank from THIS item: he loses it when the item comes back
    private static int _itemHp;
    private static int _waitingItemId; // on its way back while Brann lies dead
    private static AiRepeat _tickTask;

    internal static void Setup()
    {
      if (_tickTask != null)
      {
        return;
      }

      _tickTask = AiApi.Every("brann illidan thief", 2f, Tick);
    }

    internal static void Stop()
    {
      _tickTask?.Stop();
      _tickTask = null;
    }

    internal static void OnKill(unit hero, player illidanPlayer)
    {
      if (ItemsStolenCount >= MaxStolenPerGame || StolenItemId != 0 || hero == null || illidanPlayer == null)
      {
        return;
      }

      // Pick first non-essential classic item (never key, backpack, Surveyor's Kit, Field Flask, boss core, Cloak, or claw)
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it == null || GetItemTypeId(it) == 0 || HeroBag.IsBackpackItem(it))
        {
          continue;
        }

        var id = GetItemTypeId(it);
        if (Loadout.IsEssentialItem(id) || EquipCatalog.IsBrannCore(id) || id == AdventurerConfig.TidestoneItemId
            || id == AdventurerConfig.CloakClassicItemId || id == AdventurerConfig.ClawItemId)
        {
          continue;
        }

        StolenItemId = id;
        DrinkStep = 0;
        ItemsStolenCount++;
        IllidanOwnerSlot = GetPlayerId(illidanPlayer);
        _lastDrinkTurn = GameTimeManager.Turn;
        _thief = FindIllidanHero(illidanPlayer);
        _itemDmg = 0;
        _itemHp = 0;
        RemoveItem(it);
        Tell.PlayKey(AdventurerState.Owner, "hunt.il.steal");
        Tell.NoteBrann("Illidan took an item! Kill Illidan or break into the Black Temple within 5 turns to recover it.");
        Tell.Note(illidanPlayer, "Illidan seized a trophy from Brann (absorbing 1/5 per turn over 5 turns).");
        return;
      }
    }

    private static void Tick()
    {
      if (_waitingItemId != 0 && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        UnitAddItemById(AdventurerState.Hero, _waitingItemId);
        _waitingItemId = 0;
      }

      if (StolenItemId == 0 || IllidanOwnerSlot < 0)
      {
        return;
      }

      if (_thief != null && !AdventurerUtil.IsAlive(_thief))
      {
        ReturnItem("recovered: Illidan has fallen before he could finish it!");
        return;
      }

      // Check break-in channel at Black Temple (7424, -29984)
      var hero = AdventurerState.Hero;
      if (AdventurerUtil.IsAlive(hero) && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), BlackTempleX, BlackTempleY) <= 350f * 350f)
      {
        _breakInSec += 2f;
        if (_breakInSec >= 10f)
        {
          ReturnItem("recovered from the Black Temple!");
          return;
        }
      }
      else
      {
        _breakInSec = 0f;
      }

      var turn = GameTimeManager.Turn;
      if (turn <= _lastDrinkTurn)
      {
        return;
      }

      _lastDrinkTurn = turn;
      if (_thief == null)
      {
        _thief = FindIllidanHero(Player(IllidanOwnerSlot));
      }

      var illidan = _thief;
      if (illidan == null)
      {
        return;
      }

      DrinkStep++;
      var addDmg = TotalBonusDmg + 2 <= MaxDmgCap ? 2 : MaxDmgCap - TotalBonusDmg;
      var addHp = TotalBonusHp + 30 <= MaxHpCap ? 30 : MaxHpCap - TotalBonusHp;
      if (addDmg > 0)
      {
        TotalBonusDmg += addDmg;
        _itemDmg += addDmg;
        BlzSetUnitBaseDamage(illidan, BlzGetUnitBaseDamage(illidan, 0) + addDmg, 0);
      }

      if (addHp > 0)
      {
        TotalBonusHp += addHp;
        _itemHp += addHp;
        BlzSetUnitMaxHP(illidan, BlzGetUnitMaxHP(illidan) + addHp);
      }

      Tell.Note(Player(IllidanOwnerSlot), "Absorbed " + I2S(DrinkStep) + " of 5 parts of Brann's trophy.");
      if (DrinkStep >= 5)
      {
        StolenItemId = 0;
        DrinkStep = 0;
        _thief = null;
        Tell.NoteBrann("Illidan finished draining your item. It is gone for good.");
      }
    }

    private static void ReturnItem(string reason)
    {
      var id = StolenItemId;
      StolenItemId = 0;
      DrinkStep = 0;
      _breakInSec = 0f;
      _waitingItemId = id;
      if (_thief != null && GetUnitTypeId(_thief) != 0)
      {
        BlzSetUnitBaseDamage(_thief, BlzGetUnitBaseDamage(_thief, 0) - _itemDmg, 0);
        BlzSetUnitMaxHP(_thief, BlzGetUnitMaxHP(_thief) - _itemHp);
        TotalBonusDmg -= _itemDmg;
        TotalBonusHp -= _itemHp;
      }

      _thief = null;
      _itemDmg = 0;
      _itemHp = 0;

      Tell.NoteBrann("Your stolen item was " + reason);
    }

    private static unit FindIllidanHero(player p)
    {
      unit found = null;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_HERO) && AdventurerUtil.IsAlive(u) && (found == null || GetUnitTypeId(u) == UNIT_EEVI_DEMON_HUNTER_ILLIDARI_HYBRID_ILLIDAN))
        {
          found = u; // Illidan himself, or the faction's first hero if he is not there
        }
      }

      DestroyGroup(g);
      return found;
    }

    internal static void ResetForTest()
    {
      Stop();
      ItemsStolenCount = 0;
      StolenItemId = 0;
      DrinkStep = 0;
      TotalBonusDmg = 0;
      TotalBonusHp = 0;
      IllidanOwnerSlot = -1;
    }
  }
}
