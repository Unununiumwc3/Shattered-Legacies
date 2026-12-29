#pragma warning disable CS0626 // Patch 3.0 Blz* natives are CSharp.lua templates, not DLL imports
namespace WarcraftLegacies.Source.ShatteredLegacies.Rules
{
  // 0.89.0: single owner of the Patch 3.0 equipment inventory & backpack item (Forsaken Kingdom campaign style).
  // Nobody outside this class references AInv, AIni, AEqu, ASde or ebua.
  // All 3.0 natives use their Blz names through CSharp.lua extern templates and are called ONLY behind IsPatch3.
  internal static class HeroBag
  {
    internal const int EquipmentSlots = 9;
    private const int ClassicSlots = 6;

    // The only place these ids live in C#:
    private static int _invId;
    private static int _bagAbilId;
    private static int _equipAbilId;
    private static int _statsAbilId;
    private static int _backpackItemId;
    private static int _brannBackpackItemId;
    private static int _talentTomeItemId;
    private static int _probeUnitId;

    private static bool _checked;
    private static bool _isPatch3;

    // Patch 3.0.1+ Blz natives -- only invoked when IsPatch3 is true.
    /// @CSharpLua.Template = "BlzUnitItemInEquipmentSlot({0}, {1})"
    private static extern item BlzUnitItemInEquipmentSlot(unit whichUnit, int slot);

    /// @CSharpLua.Template = "BlzUnitEquipItem({0}, {1})"
    private static extern bool BlzUnitEquipItem(unit whichUnit, item whichItem);

    /// @CSharpLua.Template = "BlzUnitUnequipItemFromSlot({0}, {1})"
    private static extern item BlzUnitUnequipItemFromSlot(unit whichUnit, int slot);

    /// @CSharpLua.Template = "BlzGetItemEquipmentType({0})"
    private static extern int BlzGetItemEquipmentType(item whichItem);

    private static void EnsureIds()
    {
      if (_invId != 0)
      {
        return;
      }

      _invId = FourCC("AInv");
      _bagAbilId = FourCC("AIni");
      _equipAbilId = FourCC("AEqu");
      _statsAbilId = FourCC("ASde");
      _backpackItemId = FourCC("ebua");
      _brannBackpackItemId = FourCC("IZ1z");
      _talentTomeItemId = FourCC("ttal");
      _probeUnitId = FourCC("Ugrk");
    }

    // Looks once for a 3.0-only object + the backpack item; deterministic and identical on every client.
    internal static bool IsPatch3
    {
      get
      {
        if (!_checked)
        {
          _checked = true;
          EnsureIds();
          var u = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), _probeUnitId, 0f, 0f, 0f);
          var hasUnit = u != null && GetUnitTypeId(u) != 0;
          if (hasUnit)
          {
            RemoveUnit(u);
          }

          var it = CreateItem(_backpackItemId, 0f, 0f);
          var hasItem = it != null && GetItemTypeId(it) != 0;
          if (hasItem)
          {
            RemoveItem(it);
          }

          _isPatch3 = hasUnit && hasItem;
        }

        return _isPatch3;
      }
    }

    // Allows headless tests to set or reset the cached detection state.
    internal static void ResetForTest(bool? forcePatch3 = null)
    {
      if (forcePatch3.HasValue)
      {
        _checked = true;
        _isPatch3 = forcePatch3.Value;
      }
      else
      {
        _checked = false;
        _isPatch3 = false;
      }
    }

    // Checks whether the hero already holds a backpack item (ebua or IZ1z) in its classic inventory.
    internal static bool HasBackpack(unit hero)
    {
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return false;
      }

      EnsureIds();
      for (var i = 0; i < ClassicSlots; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && IsBackpackId(GetItemTypeId(it)))
        {
          return true;
        }
      }

      return false;
    }

    internal static bool IsBackpackId(int itemId)
    {
      EnsureIds();
      return itemId != 0 && (itemId == _backpackItemId || itemId == _brannBackpackItemId);
    }

    // Gives an undroppable backpack item (default ebua; pass IZ1z for Brann's own pack + talent tree) in the 3.0 map.
    // In the normal map, does nothing and returns false. Never attaches AIni/AEqu/ASde directly to the hero unit.
    internal static bool Give(unit hero, int backpackId = 0)
    {
      if (hero == null || GetUnitTypeId(hero) == 0 || !IsPatch3)
      {
        return false;
      }

      EnsureIds();
      if (HasBackpack(hero))
      {
        return true;
      }

      // Ensure classic inventory exists; never attach AIni/AEqu/ASde as hero abilities directly.
      if (GetUnitAbilityLevel(hero, _invId) <= 0)
      {
        UnitAddAbility(hero, _invId);
      }

      var targetId = backpackId != 0 ? backpackId : _backpackItemId;
      var it = UnitAddItemById(hero, targetId);
      if (it == null || GetItemTypeId(it) == 0)
      {
        // Fallback to stock ebua if a custom pack id does not exist in this build
        if (targetId != _backpackItemId)
        {
          it = UnitAddItemById(hero, _backpackItemId);
        }

        if (it == null || GetItemTypeId(it) == 0)
        {
          return false;
        }
      }

      SetItemDroppable(it, false);
      SetItemPawnable(it, false);
      return true;
    }

    // Grants 1 native Patch 3.0 talent point via Tome of Talent (ttal powerup -> ATap).
    internal static bool GrantTalentPoint(unit hero)
    {
      if (hero == null || GetUnitTypeId(hero) == 0 || !IsPatch3)
      {
        return false;
      }

      EnsureIds();
      var tome = CreateItem(_talentTomeItemId, GetUnitX(hero), GetUnitY(hero));
      if (tome == null || GetItemTypeId(tome) == 0)
      {
        return false;
      }

      return UnitAddItem(hero, tome);
    }

    // Returns the item equipped in equipment slot (0..8) in the 3.0 map, or null otherwise.
    internal static item Equipped(unit hero, int slot)
    {
      if (hero == null || GetUnitTypeId(hero) == 0 || !IsPatch3 || slot < 0 || slot >= EquipmentSlots)
      {
        return null;
      }

      return BlzUnitItemInEquipmentSlot(hero, slot);
    }

    // Equips an equipment item on the hero (3.0 map only).
    internal static bool Equip(unit hero, item it)
    {
      if (hero == null || it == null || GetUnitTypeId(hero) == 0 || GetItemTypeId(it) == 0 || !IsPatch3)
      {
        return false;
      }

      return BlzUnitEquipItem(hero, it);
    }

    // Unequips and returns the item in the given equipment slot (3.0 map only).
    internal static item Unequip(unit hero, int slot)
    {
      if (hero == null || GetUnitTypeId(hero) == 0 || !IsPatch3 || slot < 0 || slot >= EquipmentSlots)
      {
        return null;
      }

      return BlzUnitUnequipItemFromSlot(hero, slot);
    }

    // Returns the 3.0 equipment type id of an item (0 if not equipment or not 3.0 map).
    internal static int EquipmentType(item it)
    {
      if (it == null || GetItemTypeId(it) == 0 || !IsPatch3)
      {
        return 0;
      }

      return BlzGetItemEquipmentType(it);
    }

    // Moves all classic items and (in 3.0) equipped items from one hero body to another (e.g. undead body swap).
    internal static void Move(unit from, unit to)
    {
      if (from == null || to == null || from == to || GetUnitTypeId(from) == 0 || GetUnitTypeId(to) == 0)
      {
        return;
      }

      EnsureIds();
      if (IsPatch3)
      {
        var packId = 0;
        for (var i = 0; i < ClassicSlots; i++)
        {
          var it = UnitItemInSlot(from, i);
          if (it != null && IsBackpackId(GetItemTypeId(it)))
          {
            packId = GetItemTypeId(it);
            break;
          }
        }

        Give(to, packId);
        for (var s = 0; s < EquipmentSlots; s++)
        {
          var eq = BlzUnitItemInEquipmentSlot(from, s);
          if (eq != null && GetItemTypeId(eq) != 0)
          {
            BlzUnitUnequipItemFromSlot(from, s);
            UnitAddItem(to, eq);
            BlzUnitEquipItem(to, eq);
          }
        }
      }

      for (var i = 0; i < ClassicSlots; i++)
      {
        var it = UnitItemInSlot(from, i);
        if (it == null || GetItemTypeId(it) == 0)
        {
          continue;
        }

        if (IsBackpackId(GetItemTypeId(it)))
        {
          continue;
        }

        var wasDroppable = BlzGetItemBooleanField(it, ITEM_BF_CAN_BE_DROPPED);
        SetItemDroppable(it, true);
        UnitRemoveItem(from, it);
        UnitAddItem(to, it);
        SetItemDroppable(it, wasDroppable);
      }
    }

    // True if the item is the internal backpack carrier itself (never steal, drop or count as player loot).
    internal static bool IsBackpackItem(item it)
    {
      if (it == null || GetItemTypeId(it) == 0)
      {
        return false;
      }

      return IsBackpackId(GetItemTypeId(it));
    }

    // Exposes the internal capability ids only for diagnostic inspection, never to be attached directly.
    internal static bool HasDirectBagAbility(unit hero)
    {
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return false;
      }

      EnsureIds();
      return GetUnitAbilityLevel(hero, _bagAbilId) > 0
             || GetUnitAbilityLevel(hero, _equipAbilId) > 0
             || GetUnitAbilityLevel(hero, _statsAbilId) > 0;
    }
  }
}
