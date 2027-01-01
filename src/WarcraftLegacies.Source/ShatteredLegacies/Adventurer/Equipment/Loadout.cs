using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.0: Brann's equipment loadout manager & guardrails.
  // Enforces:
  // - Max 3 Titan items equipped (4th refused)
  // - Max 2 items with an active ability equipped (3rd refused)
  // - Gear swap allowed only after 10 s out of combat and never inside a boss arena
  // - All Brann equipment and boss cores survive death and cannot be used by other heroes
  internal static class Loadout
  {
    internal const int MaxTitanEquipped = 3;
    internal const int MaxActiveEquipped = 2;
    internal const float OutOfCombatSwapSec = 10f;

    internal static int[] EquippedItemIds = new int[HeroBag.EquipmentSlots];
    internal static List<int> BagItemIds = new();
    internal static List<int> SavedClassicItemIds = new();
    internal static float LastCombatClock = -99f;
    internal static Dictionary<int, int> Cores = new(); // fallback counter for headless tests / non-item grants
    internal static List<item> CarriedCoreItems = new(); // 0.89.5: visible Boss Core items kept in classic or 3.0 bag!

    private static trigger _pickupTrig;
    private static AiRepeat _syncTask;
    private static AiRepeat _essentialTask;
    private static bool _starterTrinketGranted;

    internal static void Setup()
    {
      if (_pickupTrig != null)
      {
        return;
      }

      EquipCatalog.EnsureLoaded();
      BirdFleshItem.Setup();
      _pickupTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_pickupTrig, Player(i), EVENT_PLAYER_UNIT_PICKUP_ITEM, null);
      }

      TriggerAddAction(_pickupTrig, () => AiApi.Safe("brann pickup guard", OnAnyPickup));
      _syncTask = AiApi.Every("brann loadout sync", 1f, SyncFromEngineBag);
      _essentialTask = AiApi.Every("brann essentials", 5f, EnsureEssentialItems);
    }

    internal static void Stop()
    {
      _syncTask?.Stop();
      _syncTask = null;
      _essentialTask?.Stop();
      _essentialTask = null;
    }

    internal static bool IsEssentialItem(int itemId)
    {
      AdventurerConfig.EnsureIds();
      return itemId != 0 && (HeroBag.IsBackpackId(itemId)
                             || itemId == AdventurerConfig.FieldFlaskItemId);
    }

    // Grants Brann's unlosable starter items (3.0 Backpack + Field Flask). Survey/Dig/Mount live in Explorer's Satchel [T].
    internal static void GrantStarterKit(unit hero)
    {
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      EnsureEssentialItemsFor(hero);
      _starterTrinketGranted = true;
    }

    internal static void EnsureEssentialItems()
    {
      if (!AdventurerState.Active || !AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        return;
      }

      EnsureEssentialItemsFor(AdventurerState.Hero);
    }

    internal static void EnsureEssentialItemsFor(unit hero)
    {
      if (!AdventurerState.IsHuman || hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      if (HeroBag.IsPatch3)
      {
        HeroBag.Give(hero);
      }

      EnsureSingleItem(hero, AdventurerConfig.FieldFlaskItemId, Brann.BrannTalents.FieldFlaskMaxSips());
    }

    private static void EnsureSingleItem(unit hero, int itemId, int initialCharges)
    {
      var found = 0;
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it == null || GetItemTypeId(it) != itemId) continue;
        found++;
        if (found > 1)
        {
          RemoveItem(it);
        }
        else
        {
          SetItemDroppable(it, false);
          SetItemPawnable(it, false);
        }
      }

      if (found > 0)
      {
        return;
      }

      MakeRoomForEssential(hero);
      var added = UnitAddItemById(hero, itemId);
      if (added != null)
      {
        SetItemDroppable(added, false);
        SetItemPawnable(added, false);
        if (initialCharges > 0)
        {
          SetItemCharges(added, initialCharges);
        }
      }
    }

    private static void MakeRoomForEssential(unit hero)
    {
      var free = 0;
      for (var i = 0; i < 6; i++)
      {
        if (UnitItemInSlot(hero, i) == null) free++;
      }

      if (free > 0) return;

      for (var i = 5; i >= 0; i--)
      {
        var it = UnitItemInSlot(hero, i);
        if (it == null) continue;
        if (!IsEssentialItem(GetItemTypeId(it)))
        {
          SetItemDroppable(it, true);
          UnitRemoveItem(hero, it);
          SetItemPosition(it, GetUnitX(hero), GetUnitY(hero));
          return;
        }
      }
    }

    internal static void RefillFieldFlask(unit hero, bool announce)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      var maxSips = Brann.BrannTalents.FieldFlaskMaxSips();
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == AdventurerConfig.FieldFlaskItemId)
        {
          var cur = GetItemCharges(it);
          if (cur > maxSips)
          {
            SetItemCharges(it, maxSips);
          }
          else if (announce && cur < maxSips)
          {
            SetItemCharges(it, maxSips);
            if (AdventurerState.IsHuman)
            {
              AdventurerUtil.FloatText(GetUnitX(hero), GetUnitY(hero),
                "Field Flask refilled (" + I2S(maxSips) + ")", 120, 230, 255, 1.8f);
            }
          }

          return;
        }
      }
    }

    internal static void NoteCombat()
    {
      LastCombatClock = AdventurerState.Clock;
    }

    // Pure rule checks for headless verification (G14, B 10.4)
    internal static bool CanSwapPure(bool inBossArena, float nowClock, float lastCombatClock)
    {
      if (inBossArena)
      {
        return false;
      }

      return nowClock - lastCombatClock >= OutOfCombatSwapSec;
    }

    internal static int CountTitanEquipped()
    {
      EquipCatalog.EnsureLoaded();
      var n = 0;
      for (var i = 0; i < EquippedItemIds.Length; i++)
      {
        var d = EquipCatalog.Get(EquippedItemIds[i]);
        if (d != null && d.Tier == EquipCatalog.TierTitan)
        {
          n++;
        }
      }

      return n;
    }

    internal static int CountActiveEquipped()
    {
      EquipCatalog.EnsureLoaded();
      var n = 0;
      for (var i = 0; i < EquippedItemIds.Length; i++)
      {
        var d = EquipCatalog.Get(EquippedItemIds[i]);
        if (d != null && d.HasActive)
        {
          n++;
        }
      }

      return n;
    }

    internal static bool IsEquipped(string idStr)
    {
      var def = EquipCatalog.GetByStr(idStr);
      if (def == null)
      {
        return false;
      }

      for (var i = 0; i < EquippedItemIds.Length; i++)
      {
        if (EquippedItemIds[i] == def.ItemId)
        {
          return true;
        }
      }

      return false;
    }

    // Pure equip check + state mutation: returns false and sets reason when a limit is violated (3rd active or 4th Titan).
    internal static bool TryEquipPure(int itemId, bool inBossArena, float nowClock, out string reason)
    {
      reason = "";
      EquipCatalog.EnsureLoaded();
      var def = EquipCatalog.Get(itemId);
      if (def == null)
      {
        reason = "Unknown equipment item.";
        return false;
      }

      if (!CanSwapPure(inBossArena, nowClock, LastCombatClock))
      {
        reason = inBossArena ? "Cannot swap gear inside a boss arena." : "Wait 10 s out of combat before swapping gear.";
        return false;
      }

      var targetSlot = def.Slot;
      // Ring 1 / Ring 2 fallback
      if (targetSlot == EquipCatalog.SlotRing1 && EquippedItemIds[EquipCatalog.SlotRing1] != 0
          && EquippedItemIds[EquipCatalog.SlotRing2] == 0)
      {
        targetSlot = EquipCatalog.SlotRing2;
      }

      var replacing = EquipCatalog.Get(EquippedItemIds[targetSlot]);
      var nextTitans = CountTitanEquipped()
                       - (replacing != null && replacing.Tier == EquipCatalog.TierTitan ? 1 : 0)
                       + (def.Tier == EquipCatalog.TierTitan ? 1 : 0);
      if (nextTitans > MaxTitanEquipped)
      {
        reason = "Limit reached: at most 3 Titan items may be equipped.";
        return false;
      }

      var nextActives = CountActiveEquipped()
                        - (replacing != null && replacing.HasActive ? 1 : 0)
                        + (def.HasActive ? 1 : 0);
      if (nextActives > MaxActiveEquipped)
      {
        reason = "Limit reached: at most 2 items with an active ability may be equipped.";
        return false;
      }

      if (replacing != null)
      {
        BagItemIds.Add(replacing.ItemId);
      }

      BagItemIds.Remove(itemId);
      EquippedItemIds[targetSlot] = itemId;
      return true;
    }

    private static int FindEngineSlotByItemId(unit hero, int itemId)
    {
      if (hero == null || itemId == 0 || !HeroBag.IsPatch3)
      {
        return -1;
      }

      for (var s = 0; s < HeroBag.EquipmentSlots; s++)
      {
        var eq = HeroBag.Equipped(hero, s);
        if (eq != null && GetItemTypeId(eq) == itemId)
        {
          return s;
        }
      }

      return -1;
    }

    private static void RemoveItemIfHeld(unit hero, int itemId)
    {
      if (hero == null || itemId == 0)
      {
        return;
      }

      var engSlot = FindEngineSlotByItemId(hero, itemId);
      if (engSlot >= 0)
      {
        var worn = HeroBag.Unequip(hero, engSlot);
        if (worn != null)
        {
          RemoveItem(worn);
        }
      }

      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == itemId)
        {
          RemoveItem(it);
        }
      }
    }

    internal static bool TryEquip(unit hero, int itemId, out string reason)
    {
      EquipCatalog.EnsureLoaded();
      var def = EquipCatalog.Get(itemId);
      var prevInSlot = 0;
      if (def != null)
      {
        var slot = def.Slot;
        if (slot == EquipCatalog.SlotRing1 && EquippedItemIds[EquipCatalog.SlotRing1] != 0
            && EquippedItemIds[EquipCatalog.SlotRing2] == 0)
        {
          slot = EquipCatalog.SlotRing2;
        }

        prevInSlot = EquippedItemIds[slot];
      }

      var ok = TryEquipPure(itemId, BossFrame.IsHeroInAnyBossArena(), AdventurerState.Clock, out reason);
      if (!ok)
      {
        if (!string.IsNullOrEmpty(reason))
        {
          Tell.NoteBrann(reason);
        }

        return false;
      }

      Gadgets.NoteGearEquipped(itemId);
      if (hero != null && HeroBag.IsPatch3)
      {
        GiveAndWear(hero, itemId);
        Gadgets.SyncCommandBar(hero);
      }

      EquipEffects.Reapply(hero);
      return true;
    }

    internal static bool UnequipSlot(unit hero, int slot)
    {
      if (slot < 0 || slot >= EquippedItemIds.Length || EquippedItemIds[slot] == 0)
      {
        return false;
      }

      var oldId = EquippedItemIds[slot];
      EquippedItemIds[slot] = 0;
      BagItemIds.Add(oldId);
      if (hero != null && HeroBag.IsPatch3)
      {
        var engSlot = FindEngineSlotByItemId(hero, oldId);
        if (engSlot >= 0)
        {
          var worn = HeroBag.Unequip(hero, engSlot);
          if (worn != null)
          {
            RemoveItem(worn);
          }
        }

        Gadgets.SyncCommandBar(hero);
      }

      EquipEffects.Reapply(hero);
      return true;
    }

    // 0.89.1: the smith makes `itemId` OUT OF the piece he wears: the old one is gone, the new one sits in its slot. When a
    // limit forbids it, nothing changes.
    internal static bool Upgrade(unit hero, string oldIdStr, int itemId)
    {
      var old = EquipCatalog.GetByStr(oldIdStr);
      var slot = -1;
      for (var i = 0; i < EquippedItemIds.Length; i++)
      {
        if (old != null && EquippedItemIds[i] == old.ItemId)
        {
          slot = i;
          break;
        }
      }

      if (slot < 0)
      {
        return false;
      }

      EquippedItemIds[slot] = 0;
      if (!TryEquipPure(itemId, BossFrame.IsHeroInAnyBossArena(), AdventurerState.Clock, out var reason))
      {
        EquippedItemIds[slot] = old.ItemId;
        Tell.NoteBrann(reason);
        return false;
      }

      Gadgets.NoteGearEquipped(itemId);
      if (hero != null && HeroBag.IsPatch3)
      {
        RemoveItemIfHeld(hero, old.ItemId);
        GiveAndWear(hero, itemId);
        Gadgets.SyncCommandBar(hero);
      }

      EquipEffects.Reapply(hero);
      return true;
    }

    private static void GiveAndWear(unit hero, int itemId)
    {
      var it = UnitAddItemById(hero, itemId);
      if (it != null)
      {
        SetItemDroppable(it, false);
        HeroBag.Equip(hero, it);
      }
    }

    private static void PruneCoreItems()
    {
      for (var i = CarriedCoreItems.Count - 1; i >= 0; i--)
      {
        var it = CarriedCoreItems[i];
        if (it == null || GetItemTypeId(it) == 0)
        {
          CarriedCoreItems.RemoveAt(i);
        }
      }
    }

    internal static int CoreCount()
    {
      PruneCoreItems();
      var n = CarriedCoreItems.Count;
      for (var i = 0; i < AdventurerConfig.CoreIds.Length; i++)
      {
        n += Cores.TryGetValue(AdventurerConfig.CoreIds[i], out var c) ? c : 0;
      }

      return n;
    }

    internal static bool TakeCore()
    {
      PruneCoreItems();
      if (CarriedCoreItems.Count > 0)
      {
        var it = CarriedCoreItems[CarriedCoreItems.Count - 1];
        CarriedCoreItems.RemoveAt(CarriedCoreItems.Count - 1);
        RemoveItem(it);
        return true;
      }

      for (var i = 0; i < AdventurerConfig.CoreIds.Length; i++)
      {
        var id = AdventurerConfig.CoreIds[i];
        if (Cores.TryGetValue(id, out var c) && c > 0)
        {
          Cores[id] = c - 1;
          return true;
        }
      }

      return false;
    }

    // Called on Brann death BEFORE revive to guarantee every classic + equipped item survives death.
    internal static void SnapshotItemsOnDeath(unit hero)
    {
      SavedClassicItemIds.Clear();
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it == null) continue;
        var id = GetItemTypeId(it);
        if (id != 0 && !IsEssentialItem(id))
        {
          if (EquipCatalog.Get(id) != null || EquipCatalog.IsBrannCore(id))
          {
            SetItemDroppable(it, false);
          }

          SavedClassicItemIds.Add(id);
        }
      }
    }

    // Called right after ReviveHero to verify every item survived and re-grant anything lost.
    internal static void VerifyItemsAfterRevive(unit hero)
    {
      if (hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      EnsureEssentialItemsFor(hero);
      for (var i = 0; i < SavedClassicItemIds.Count; i++)
      {
        var id = SavedClassicItemIds[i];
        if (!HeroHasClassicItem(hero, id))
        {
          var it = UnitAddItemById(hero, id);
          if (it != null && (EquipCatalog.Get(id) != null || EquipCatalog.IsBrannCore(id)))
          {
            SetItemDroppable(it, false);
          }
        }
      }

      if (HeroBag.IsPatch3)
      {
        for (var s = 0; s < EquippedItemIds.Length; s++)
        {
          var expected = EquippedItemIds[s];
          if (expected == 0)
          {
            continue;
          }

          if (FindEngineSlotByItemId(hero, expected) < 0)
          {
            var it = UnitAddItemById(hero, expected);
            if (it != null)
            {
              SetItemDroppable(it, false);
              HeroBag.Equip(hero, it);
            }
          }
        }

        Gadgets.SyncCommandBar(hero);
      }

      Brann.BrannTalents.ReapplyStaticStats(hero);
      EquipEffects.Reapply(hero);
    }

    private static void SyncFromEngineBag()
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman || !HeroBag.IsPatch3 || !AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        return;
      }

      var hero = AdventurerState.Hero;
      var titans = 0;
      var actives = 0;
      var nextEquipped = new int[HeroBag.EquipmentSlots];

      for (var s = 0; s < HeroBag.EquipmentSlots; s++)
      {
        var eq = HeroBag.Equipped(hero, s);
        if (eq == null || GetItemTypeId(eq) == 0)
        {
          continue;
        }

        var id = GetItemTypeId(eq);
        var def = EquipCatalog.Get(id);
        if (def != null)
        {
          if (def.Tier == EquipCatalog.TierTitan)
          {
            titans++;
            if (titans > MaxTitanEquipped)
            {
              HeroBag.Unequip(hero, s);
              Tell.NoteBrann("Limit reached: at most 3 Titan items may be equipped.");
              continue;
            }
          }

          if (def.HasActive)
          {
            actives++;
            if (actives > MaxActiveEquipped)
            {
              HeroBag.Unequip(hero, s);
              Tell.NoteBrann("Limit reached: at most 2 items with an active ability may be equipped.");
              continue;
            }
          }

          var cSlot = def.Slot;
          if (cSlot == EquipCatalog.SlotRing1 && nextEquipped[EquipCatalog.SlotRing1] != 0
              && nextEquipped[EquipCatalog.SlotRing2] == 0)
          {
            cSlot = EquipCatalog.SlotRing2;
          }

          if (cSlot >= 0 && cSlot < nextEquipped.Length)
          {
            nextEquipped[cSlot] = id;
          }
        }
        else if (nextEquipped[s] == 0)
        {
          nextEquipped[s] = id;
        }
      }

      for (var s = 0; s < EquippedItemIds.Length; s++)
      {
        if (nextEquipped[s] != 0 && EquippedItemIds[s] != nextEquipped[s])
        {
          Gadgets.NoteGearEquipped(nextEquipped[s]);
        }

        EquippedItemIds[s] = nextEquipped[s];
      }

      Gadgets.SyncCommandBar(hero);
      EquipEffects.Reapply(hero);
    }

    private static void OnAnyPickup()
    {
      var u = GetTriggerUnit();
      var it = GetManipulatedItem();
      if (u == null || it == null)
      {
        return;
      }

      if (BirdFleshItem.TryStackOnPickup(u, it))
      {
        return;
      }

      if (!AdventurerState.IsHuman)
      {
        return;
      }

      var id = GetItemTypeId(it);
      var isBrannItem = EquipCatalog.Get(id) != null || EquipCatalog.IsBrannCore(id);
      if (!isBrannItem)
      {
        return;
      }

      if (u != AdventurerState.Hero)
      {
        // Only Brann can pick up his equipment and boss cores (G12, B 7.2 rule 10)
        var x = GetUnitX(u);
        var y = GetUnitY(u);
        UnitRemoveItem(u, it);
        SetItemPosition(it, x, y);
        Tell.Note(GetOwningPlayer(u), "Only Brann Bronzebeard can use Explorers' League equipment and boss cores.");
        return;
      }

      if (EquipCatalog.IsBrannCore(id))
      {
        SetItemDroppable(it, false);
        SetItemPawnable(it, false);
        if (!CarriedCoreItems.Contains(it))
        {
          CarriedCoreItems.Add(it);
        }

        Tell.NoteBrann("Picked up " + GetItemName(it) + " (kept in your inventory / 3.0 backpack). Cores: " + I2S(CoreCount()) + ".");
        return;
      }

      SetItemDroppable(it, false);
    }

    private static bool HeroHasClassicItem(unit hero, int itemId)
    {
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == itemId)
        {
          return true;
        }
      }

      return false;
    }

    internal static int EquippedCount()
    {
      var n = 0;
      for (var i = 0; i < EquippedItemIds.Length; i++)
      {
        if (EquippedItemIds[i] != 0)
        {
          n++;
        }
      }

      return n;
    }

    internal static void ResetForTest()
    {
      Stop();
      for (var i = 0; i < EquippedItemIds.Length; i++)
      {
        EquippedItemIds[i] = 0;
      }

      BagItemIds.Clear();
      Cores.Clear();
      CarriedCoreItems.Clear();
      SavedClassicItemIds.Clear();
      LastCombatClock = -99f;
      _starterTrinketGranted = false;
      Gadgets.LastEquippedGearId = 0;
    }
  }
}
