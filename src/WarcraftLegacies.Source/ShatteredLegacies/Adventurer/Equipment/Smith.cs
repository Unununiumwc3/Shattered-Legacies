using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.0: Workshop Smith for Patch 3.0 equipment conversions (BRANN_PLAN.md 10.2, 10.5, PLAN_0.89 6.3).
  // Field: classic item + 40g at any workshop.
  // Relic: Field + relic + 120g + 2 Favor at master workshop (or Ironforge +50% gold if closed), needs 3 contracts.
  // Titan: Relic + boss core + 250g + 4 Favor at Ironforge (or Thorium Point if Ironforge closed), needs 8 contracts.
  internal static class Smith
  {
    internal const int FieldGold = 40;
    internal const int RelicGold = 120;
    internal const int RelicFavor = 2;
    internal const int RelicContractsReq = 3;
    internal const int TitanGold = 250;
    internal const int TitanFavor = 4;
    internal const int TitanContractsReq = 8;

    internal static void OpenMenu(string workshopName, bool ironforgeClosed)
    {
      var owner = AdventurerState.Owner;
      var hero = AdventurerState.Hero;
      if (owner == null || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (!HeroBag.IsPatch3)
      {
        Tell.NoteBrann("Equipment smithing requires the Patch 3.0 variant map (using classic 6-slot items here).");
        return;
      }

      EquipCatalog.EnsureLoaded();
      var offers = BuildOffers(hero, workshopName, ironforgeClosed);
      if (offers.Count == 0)
      {
        Tell.NoteBrann(workshopName + " Smith: bring a classic shop item (40g), a Field item + relic (120g, 2 Favor), or a Relic + boss core at Ironforge.");
        return;
      }

      var labels = new List<string>();
      for (var i = 0; i < offers.Count && i < 5; i++)
      {
        labels.Add(offers[i].Label);
      }

      MenuDialog.Show(owner, workshopName + " Smith (3.0 Equipment)", labels, idx =>
      {
        if (idx >= 0 && idx < offers.Count)
        {
          ExecuteOffer(hero, offers[idx]);
        }
      });
    }

    private sealed class SmithOffer
    {
      internal EquipCatalog.EquipDef Target;
      internal int GoldCost;
      internal int FavorCost;
      internal int ConsumeClassicId;
      internal string Label;
    }

    private static List<SmithOffer> BuildOffers(unit hero, string wsName, bool ironforgeClosed)
    {
      var list = new List<SmithOffer>();
      for (var i = 0; i < EquipCatalog.All.Count; i++)
      {
        var def = EquipCatalog.All[i];
        if (def.Tier == EquipCatalog.TierField && !string.IsNullOrEmpty(def.SourceClassicId))
        {
          var srcId = FourCC(def.SourceClassicId);
          if (HasClassic(hero, srcId))
          {
            list.Add(new SmithOffer
            {
              Target = def,
              GoldCost = FieldGold,
              FavorCost = 0,
              ConsumeClassicId = srcId,
              Label = "Forge " + def.Name + " (" + I2S(FieldGold) + "g)"
            });
          }
        }
        else if (def.Tier == EquipCatalog.TierRelic && !string.IsNullOrEmpty(def.UpgradeFromId))
        {
          var masterHere = def.MasterWorkshop == wsName || (wsName == "Ironforge" && Workshops.IsWorkshopClosed(def.MasterWorkshop));
          if (masterHere && ContractEngine.TotalCompleted >= RelicContractsReq && Loadout.IsEquipped(def.UpgradeFromId))
          {
            var gCost = def.MasterWorkshop == wsName ? RelicGold : (RelicGold * 3) / 2;
            list.Add(new SmithOffer
            {
              Target = def,
              GoldCost = gCost,
              FavorCost = RelicFavor,
              Label = "Upgrade -> " + def.Name + " (" + I2S(gCost) + "g, 2 Favor)"
            });
          }
        }
        else if (def.Tier == EquipCatalog.TierTitan && !string.IsNullOrEmpty(def.UpgradeFromId))
        {
          var forgeHere = wsName == "Ironforge" || (ironforgeClosed && wsName == "Thorium Point");
          if (forgeHere && ContractEngine.TotalCompleted >= TitanContractsReq && Loadout.IsEquipped(def.UpgradeFromId))
          {
            list.Add(new SmithOffer
            {
              Target = def,
              GoldCost = TitanGold,
              FavorCost = TitanFavor,
              Label = "Titan Forge -> " + def.Name + " (" + I2S(TitanGold) + "g, 4 Favor)"
            });
          }
        }
      }

      return list;
    }

    private static void ExecuteOffer(unit hero, SmithOffer offer)
    {
      var owner = AdventurerState.Owner;
      var gold = GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD);
      if (gold < offer.GoldCost)
      {
        Tell.NoteBrann("Not enough gold (" + I2S(offer.GoldCost) + "g required).");
        return;
      }

      if (offer.FavorCost > 0 && !Favor.Pay(offer.FavorCost, "Smith " + offer.Target.Name))
      {
        return;
      }

      if (!Loadout.TryEquip(hero, offer.Target.ItemId, out _))
      {
        // Refund Favor if equip limit blocked it
        if (offer.FavorCost > 0)
        {
          Favor.Add(offer.FavorCost, "Smith refund");
        }

        return;
      }

      SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD, gold - offer.GoldCost);
      if (offer.ConsumeClassicId != 0)
      {
        RemoveClassic(hero, offer.ConsumeClassicId);
      }

      Tell.NoteBrann("Forged and equipped " + offer.Target.Name + ".");
    }

    internal static void PrintShopList(player p)
    {
      EquipCatalog.EnsureLoaded();
      var field = 0;
      var relic = 0;
      var titan = 0;
      var active = 0;
      for (var i = 0; i < EquipCatalog.All.Count; i++)
      {
        var d = EquipCatalog.All[i];
        if (d.Tier == EquipCatalog.TierField) field++;
        else if (d.Tier == EquipCatalog.TierRelic) relic++;
        else if (d.Tier == EquipCatalog.TierTitan) titan++;
        if (d.HasActive) active++;
      }

      DisplayTimedTextToPlayer(p, 0, 0, 18,
        "|cffffcc00-testkit 30 shop:|r " + I2S(EquipCatalog.All.Count) + " Brann 3.0 items ("
        + I2S(field) + " Field/Trinket, " + I2S(relic) + " Relic/Specialty, " + I2S(titan)
        + " Titan, " + I2S(active) + " active). Limits: max 3 Titan, max 2 active.");
    }

    private static bool HasClassic(unit hero, int itemId)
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

    private static void RemoveClassic(unit hero, int itemId)
    {
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == itemId)
        {
          RemoveItem(it);
          return;
        }
      }
    }
  }
}
