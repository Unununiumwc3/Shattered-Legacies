using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.5: Stackable Bird Flesh (IZji, max 10 charges, 12g/charge when sold, 150 HP small potion)
  // + global pawn watcher for stolen Bird Hunt physical quest drops (IZjj / IZjk, fenced for 250g by rivals!).
  internal static class BirdFleshItem
  {
    internal const int MaxStack = 10;
    internal const int GoldPerCharge = 12;

    private static trigger _pawnTrig;

    internal static void Setup()
    {
      if (_pawnTrig != null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      _pawnTrig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_pawnTrig, Player(i), EVENT_PLAYER_UNIT_PAWN_ITEM, null);
      }

      TriggerAddAction(_pawnTrig, () => AiApi.Safe("brann item pawn", OnAnyPawn));
    }

    internal static int ComputeStackMergePure(int existingCharges, int addedCharges, out int remainder)
    {
      var total = existingCharges + addedCharges;
      if (total <= MaxStack)
      {
        remainder = 0;
        return total;
      }

      remainder = total - MaxStack;
      return MaxStack;
    }

    internal static int ComputeExtraSellGoldPure(int charges) =>
      charges > 1 ? (charges - 1) * GoldPerCharge : 0;

    internal static item DropAt(float x, float y)
    {
      AdventurerConfig.EnsureIds();
      var it = CreateItem(AdventurerConfig.BirdFleshItemId, x, y);
      if (it != null)
      {
        SetItemCharges(it, 1);
      }

      return it;
    }

    // Called from Loadout.OnAnyPickup for any unit picking up Bird Flesh (IZji)
    internal static bool TryStackOnPickup(unit hero, item picked)
    {
      if (hero == null || picked == null)
      {
        return false;
      }

      AdventurerConfig.EnsureIds();
      if (GetItemTypeId(picked) != AdventurerConfig.BirdFleshItemId)
      {
        return false;
      }

      var addCharges = GetItemCharges(picked);
      if (addCharges < 1) addCharges = 1;

      for (var i = 0; i < 6; i++)
      {
        var cur = UnitItemInSlot(hero, i);
        if (cur == null || cur == picked || GetItemTypeId(cur) != AdventurerConfig.BirdFleshItemId)
        {
          continue;
        }

        var curC = GetItemCharges(cur);
        if (curC < 1) curC = 1;
        if (curC >= MaxStack)
        {
          continue;
        }

        var merged = ComputeStackMergePure(curC, addCharges, out var rem);
        SetItemCharges(cur, merged);
        if (rem <= 0)
        {
          var rm = picked;
          AdventurerUtil.Defer("bird flesh stack rm", () =>
          {
            if (rm != null) RemoveItem(rm);
          });
          return true;
        }

        SetItemCharges(picked, rem);
        addCharges = rem;
      }

      return true;
    }

    private static void OnAnyPawn()
    {
      var seller = GetTriggerUnit();
      var it = GetSoldItem();
      if (seller == null || it == null)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      var id = GetItemTypeId(it);
      var owner = GetOwningPlayer(seller);
      if (id == AdventurerConfig.BirdFleshItemId)
      {
        var charges = GetItemCharges(it);
        var extra = ComputeExtraSellGoldPure(charges);
        if (extra > 0 && owner != null)
        {
          SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD,
            GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD) + extra);
          AdventurerUtil.FloatText(GetUnitX(seller), GetUnitY(seller), "+" + I2S(charges * GoldPerCharge) + "g", 255, 220, 60, 1.4f);
        }

        return;
      }

      if (id == AdventurerConfig.CodedDispatchItemId || id == AdventurerConfig.HarborSealItemId)
      {
        BirdHuntContract.OnQuestItemFenced(owner, id);
      }
    }
  }
}
