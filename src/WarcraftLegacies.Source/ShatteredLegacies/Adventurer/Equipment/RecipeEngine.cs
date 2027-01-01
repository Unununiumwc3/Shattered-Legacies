using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.5: Runtime engine for Brann's 14 Direct Favor Active 3.0 Workshop items and 8-Smith Visual Recipe Crafting.
  // - Direct Active items at Workshops check Favor cost on buy; refund gold & remove item if Favor is insufficient.
  // - Basic components at Workshops cost Gold ONLY (0 Favor) and can sit in classic slots 0..5, 3.0 equipment slots 0..8,
  //   or the 30-slot Patch 3.0 Backpack (tracked via live item handles).
  // - Buying a Smith Recipe (IZr0..IZt5) pays Favor once and immediately auto-forges if all components are carried,
  //   or stays in Brann's bag and auto-forges the instant the last missing component is picked up!
  internal static class RecipeEngine
  {
    private static bool _loaded;
    private static Dictionary<int, int> _activeIndexByItemId = new();
    private static Dictionary<int, int> _recipeIndexByItemId = new();
    private static HashSet<int> _basicItemIds = new();
    private static List<item> _carriedItems = new();
    private static HashSet<item> _paidRecipeHandles = new();
    private static HashSet<item> _paidActiveHandles = new();

    internal static void EnsureLoaded()
    {
      if (_loaded)
      {
        return;
      }

      _loaded = true;
      for (var i = 0; i < RecipeData.WorkshopNames.Length; i++)
      {
        var actId = FourCC(RecipeData.WorkshopActiveId[i]);
        _activeIndexByItemId[actId] = i;
        var basics = SplitCsv(RecipeData.WorkshopBasicCsv[i]);
        for (var k = 0; k < basics.Count; k++)
        {
          _basicItemIds.Add(FourCC(basics[k]));
        }
      }

      for (var i = 0; i < RecipeData.RecipeItemId.Length; i++)
      {
        _recipeIndexByItemId[FourCC(RecipeData.RecipeItemId[i])] = i;
      }
    }

    internal static void ResetForTest()
    {
      _carriedItems.Clear();
      _paidRecipeHandles.Clear();
      _paidActiveHandles.Clear();
    }

    internal static void StockWorkshop(unit shop, string wsName)
    {
      EnsureLoaded();
      if (wsName == "Ironforge")
      {
        AddItemToStock(shop, FourCC("phea"), 1, 1);
        AddItemToStock(shop, FourCC("pman"), 1, 1);
        AddItemToStock(shop, FourCC("bspd"), 1, 1);
      }

      if (!HeroBag.IsPatch3)
      {
        return;
      }

      for (var i = 0; i < RecipeData.WorkshopNames.Length; i++)
      {
        if (RecipeData.WorkshopNames[i] != wsName)
        {
          continue;
        }

        // 1 Direct Favor Active 3.0 Item (NO recipe needed!)
        AddItemToStock(shop, FourCC(RecipeData.WorkshopActiveId[i]), 1, 1);
        // 5-8 Gold-only Basic Components
        var basics = SplitCsv(RecipeData.WorkshopBasicCsv[i]);
        for (var k = 0; k < basics.Count; k++)
        {
          AddItemToStock(shop, FourCC(basics[k]), 1, 1);
        }

        return;
      }
    }

    internal static void StockSmith(unit smith, string wsName)
    {
      EnsureLoaded();
      if (!HeroBag.IsPatch3 || smith == null)
      {
        return;
      }

      SetItemTypeSlots(smith, 11);
      for (var i = 0; i < RecipeData.RecipeSmith.Length; i++)
      {
        if (RecipeData.RecipeSmith[i] == wsName)
        {
          AddItemToStock(smith, FourCC(RecipeData.RecipeItemId[i]), 1, 1);
        }
      }
    }

    // Pure check for headless Lua simulation tests
    internal static bool CanCombinePure(List<int> ownedIds, List<int> requiredIds)
    {
      var copy = new List<int>(ownedIds);
      for (var i = 0; i < requiredIds.Count; i++)
      {
        var idx = copy.IndexOf(requiredIds[i]);
        if (idx < 0)
        {
          return false;
        }

        copy.RemoveAt(idx);
      }

      return true;
    }

    internal static void OnHeroPickup(unit hero, item it)
    {
      if (hero == null || it == null || hero != AdventurerState.Hero || !HeroBag.IsPatch3)
      {
        return;
      }

      EnsureLoaded();
      var id = GetItemTypeId(it);
      if (id == 0)
      {
        return;
      }

      // 1) Direct Favor Active 3.0 Item bought at a Workshop (costs Favor + Gold, NO recipe!)
      if (_activeIndexByItemId.TryGetValue(id, out var aIdx))
      {
        if (_paidActiveHandles.Contains(it))
        {
          return;
        }

        var fav = RecipeData.WorkshopActiveFavor[aIdx];
        var gold = RecipeData.WorkshopActiveGold[aIdx];
        if (Favor.Get() < fav)
        {
          RefundAndRemove(hero, it, gold, "Needs " + I2S(fav) + " Favor for " + GetItemName(it));
          return;
        }

        Favor.Pay(fav, "Direct Active " + GetItemName(it));
        _paidActiveHandles.Add(it);
        SetItemDroppable(it, false);
        var equippedNow = HeroBag.Equip(hero, it);
        if (equippedNow)
        {
          Gadgets.NoteGearEquipped(id);
          Gadgets.SyncCommandBar(hero);
          Tell.NoteBrann("Bought & equipped |cffffcc00" + GetItemName(it) + "|r (-" + I2S(fav) + " Favor). Ready on [D]!");
        }
        else
        {
          Tell.NoteBrann("Bought |cffffcc00" + GetItemName(it) + "|r (-" + I2S(fav) + " Favor) -- stored in your 30-slot Backpack (click Backpack to equip on [D]).");
        }

        return;
      }

      // 2) Smith Recipe scroll bought at a Smith (costs Favor + Gold once!)
      if (_recipeIndexByItemId.TryGetValue(id, out var rIdx))
      {
        if (!_paidRecipeHandles.Contains(it))
        {
          var fav = RecipeData.RecipeFavor[rIdx];
          var gold = RecipeData.RecipeGold[rIdx];
          if (Favor.Get() < fav)
          {
            RefundAndRemove(hero, it, gold, "Needs " + I2S(fav) + " Favor for " + RecipeData.RecipeOutName[rIdx] + " recipe");
            return;
          }

          Favor.Pay(fav, "Recipe " + RecipeData.RecipeOutName[rIdx]);
          _paidRecipeHandles.Add(it);
        }

        TrackHandle(it);
        if (!TryCombineRecipe(hero, it, rIdx))
        {
          Tell.NoteBrann("Recipe saved for " + RecipeData.RecipeOutName[rIdx] + "! Collect: " + RecipeData.RecipeInputsDesc[rIdx] + ".");
        }

        return;
      }

      // 3) Basic Component picked up -> track handle (works even after moving into 30-slot 3.0 bag!) & auto-check held recipes
      if (_basicItemIds.Contains(id))
      {
        var isNew = !_carriedItems.Contains(it);
        TrackHandle(it);
        TryCombineAll(hero);
        if (isNew && GetItemTypeId(it) != 0)
        {
          Tell.NoteBrann("Carried component: |cff80d8ff" + GetItemName(it) + "|r (in inventory or 30-slot Backpack).");
        }
      }
    }

    internal static void TryCombineAll(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero) || !HeroBag.IsPatch3)
      {
        return;
      }

      EnsureLoaded();
      PruneCarried();
      var snapshot = new List<item>(_carriedItems);
      for (var i = 0; i < snapshot.Count; i++)
      {
        var it = snapshot[i];
        if (it == null || GetItemTypeId(it) == 0)
        {
          continue;
        }

        var id = GetItemTypeId(it);
        if (_recipeIndexByItemId.TryGetValue(id, out var rIdx))
        {
          TryCombineRecipe(hero, it, rIdx);
        }
      }
    }

    private static bool TryCombineRecipe(unit hero, item recipeItem, int rIdx)
    {
      var reqCodes = SplitCsv(RecipeData.RecipeInputsCsv[rIdx]);
      var reqIds = new List<int>();
      for (var i = 0; i < reqCodes.Count; i++)
      {
        reqIds.Add(FourCC(reqCodes[i]));
      }

      var matchedHandles = new List<item>();
      var matchedEngSlots = new List<int>();
      for (var i = 0; i < reqIds.Count; i++)
      {
        var needId = reqIds[i];
        var found = FindOwnedComponent(hero, needId, matchedHandles, out var engSlot);
        if (found == null)
        {
          return false;
        }

        matchedHandles.Add(found);
        matchedEngSlots.Add(engSlot);
      }

      // Consume every required component (whether in classic slots 0..5, 3.0 equipment slots 0..8, or 30-slot 3.0 bag)
      for (var i = 0; i < matchedHandles.Count; i++)
      {
        var h = matchedHandles[i];
        if (matchedEngSlots[i] >= 0)
        {
          HeroBag.Unequip(hero, matchedEngSlots[i]);
        }

        _carriedItems.Remove(h);
        if (h != null && GetItemTypeId(h) != 0)
        {
          RemoveItem(h);
        }
      }

      // Consume recipe scroll
      _carriedItems.Remove(recipeItem);
      _paidRecipeHandles.Remove(recipeItem);
      var recCopy = recipeItem;
      AdventurerUtil.Defer("brann recipe rm", () =>
      {
        if (recCopy != null && GetItemTypeId(recCopy) != 0)
        {
          RemoveItem(recCopy);
        }
      });

      // Grant & equip the finished Patch 3.0 item!
      var outCode = RecipeData.RecipeOutId[rIdx];
      var outId = FourCC(outCode);
      var outName = RecipeData.RecipeOutName[rIdx];
      var customDef = EquipCatalog.Get(outId);
      if (customDef != null)
      {
        if (!Loadout.TryEquip(hero, outId, out _))
        {
          var fallback = UnitAddItemById(hero, outId);
          if (fallback != null) SetItemDroppable(fallback, false);
        }
      }
      else
      {
        var forged = UnitAddItemById(hero, outId);
        if (forged != null)
        {
          SetItemDroppable(forged, false);
          HeroBag.Equip(hero, forged);
        }
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl", hx, hy));
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\HolyBolt\\HolyBoltSpecialArt.mdl", hx, hy));
      Cue.Play(Cue.StepDone, AdventurerState.Owner);
      AdventurerUtil.FloatText(hx, hy, "Forged: " + outName + "!", 255, 220, 80, 2.6f);
      Tell.NoteBrann("Forged |cffffcc00" + outName + "|r! Equipped in your Patch 3.0 gear.");
      return true;
    }

    private static item FindOwnedComponent(unit hero, int itemId, List<item> alreadyUsed, out int equippedSlot)
    {
      equippedSlot = -1;
      // 1) Classic slots 0..5
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == itemId && !alreadyUsed.Contains(it))
        {
          return it;
        }
      }

      // 2) Patch 3.0 equipment slots 0..8
      for (var s = 0; s < HeroBag.EquipmentSlots; s++)
      {
        var eq = HeroBag.Equipped(hero, s);
        if (eq != null && GetItemTypeId(eq) == itemId && !alreadyUsed.Contains(eq))
        {
          equippedSlot = s;
          return eq;
        }
      }

      // 3) Tracked 30-slot Patch 3.0 bag items (live handles not dropped on ground)
      PruneCarried();
      for (var i = 0; i < _carriedItems.Count; i++)
      {
        var it = _carriedItems[i];
        if (it != null && GetItemTypeId(it) == itemId && !alreadyUsed.Contains(it) && !IsItemOwnedOnGround(it))
        {
          return it;
        }
      }

      return null;
    }

    private static bool IsItemOwnedOnGround(item it)
    {
      return !IsItemOwned(it);
    }

    private static void RefundAndRemove(unit hero, item it, int gold, string msg)
    {
      if (gold > 0 && AdventurerState.Owner != null)
      {
        AdventurerUtil.AddGold(AdventurerState.Owner, gold);
      }

      Cue.Play(Cue.Error, AdventurerState.Owner);
      AdventurerUtil.FloatError(hero, msg);
      var rm = it;
      AdventurerUtil.Defer("brann recipe refund rm", () =>
      {
        if (rm != null && GetItemTypeId(rm) != 0)
        {
          RemoveItem(rm);
        }
      });
    }

    private static void TrackHandle(item it)
    {
      if (it != null && !_carriedItems.Contains(it))
      {
        _carriedItems.Add(it);
      }
    }

    private static void PruneCarried()
    {
      for (var i = _carriedItems.Count - 1; i >= 0; i--)
      {
        var it = _carriedItems[i];
        if (it == null || GetItemTypeId(it) == 0)
        {
          _carriedItems.RemoveAt(i);
        }
      }
    }

    private static List<string> SplitCsv(string csv)
    {
      var list = new List<string>();
      if (string.IsNullOrEmpty(csv))
      {
        return list;
      }

      var start = 0;
      var len = csv.Length;
      for (var i = 0; i <= len; i++)
      {
        if (i == len || csv.Substring(i, 1) == ",")
        {
          if (i > start)
          {
            list.Add(csv.Substring(start, i - start));
          }

          start = i + 1;
        }
      }

      return list;
    }
  }
}
