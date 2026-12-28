using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.0: Workshop Smith for Patch 3.0 equipment conversions.
  // Field: classic item + 40g at any workshop.
  // Relic: Field + relic + 120g + 2 Favor at master workshop (or Ironforge +50% gold if closed), needs 3 contracts.
  // Titan: Relic + boss core + 250g + 4 Favor at Ironforge (or Thorium Point if Ironforge closed), needs 8 contracts.
  // 0.89.2: his offers are buttons of his own stall (was a window), written when Brann selects him.
  internal static class Smith
  {
    internal const int FieldGold = 40;
    internal const int RelicSellGold = 40;
    internal const int RelicGold = 120;
    internal const int RelicFavor = 2;
    internal const int RelicContractsReq = 3;
    internal const int TitanGold = 250;
    internal const int TitanFavor = 4;
    internal const int TitanContractsReq = 8;

    private const float Reach = 450f;
    private static List<SmithOffer> _offers = new(); // what the buttons say now

    internal static void Setup()
    {
      for (var i = 0; i < AdventurerConfig.SmithButtonIds.Length; i++)
      {
        CommandButtons.OnClick(AdventurerConfig.SmithButtonIds[i], i, c => Clicked(c.Building, c.Index));
      }

      CommandButtons.OnSelected(c => Selected(c.Building));
    }

    private static void Selected(unit stall)
    {
      var place = Workshops.NameOfSmith(stall);
      if (place == "")
      {
        return;
      }

      EquipCatalog.EnsureLoaded();
      _offers = HeroBag.IsPatch3 && AdventurerUtil.IsAlive(AdventurerState.Hero)
        ? BuildOffers(AdventurerState.Hero, place, Workshops.IsWorkshopClosed("Ironforge")) : new List<SmithOffer>();
      var max = AdventurerConfig.SmithButtonIds.Length;
      while (_offers.Count > max - 1)
      {
        _offers.RemoveAt(_offers.Count - 1);
      }

      if (Relics.TotalStock() > 0)
      {
        _offers.Add(new SmithOffer
        {
          Label = "Sell a spare relic (+" + I2S(RelicSellGold) + " gold)",
          Text = "You have " + I2S(Relics.TotalStock()) + ". The collections keep what they have."
        });
      }

      if (_offers.Count == 0)
      {
        _offers.Add(new SmithOffer
        {
          Label = "Nothing to do yet",
          Text = HeroBag.IsPatch3
            ? "Bring one of these:|n- an item from the workshop (40 gold)|n- a worn Field item and a relic (120 gold, 2 Favor, after 3 contracts)|n"
              + "- a worn Relic item and a boss core, in Ironforge (250 gold, 4 Favor, after 8 contracts)"
            : "Forging needs the 3.0 map. Spare relics can be sold here."
        });
      }

      for (var i = 0; i < max; i++)
      {
        if (i < _offers.Count)
        {
          CommandButtons.Text(AdventurerConfig.SmithButtonIds[i], i, _offers[i].Label, _offers[i].Text, "");
        }

        CommandButtons.Show(stall, AdventurerConfig.SmithButtonIds[i], i < _offers.Count);
      }
    }

    private static void Clicked(unit stall, int index)
    {
      if (index < _offers.Count && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        if (!AdventurerUtil.HeroWithin(GetUnitX(stall), GetUnitY(stall), Reach))
        {
          Tell.NoteBrann("Brann has to stand beside the smith.");
        }
        else if (_offers[index].Target != null || Relics.TotalStock() > 0)
        {
          ExecuteOffer(AdventurerState.Hero, _offers[index]);
        }
      }

      Selected(stall);
    }

    private sealed class SmithOffer
    {
      internal EquipCatalog.EquipDef Target;
      internal int GoldCost;
      internal int FavorCost;
      internal int ConsumeClassicId;
      internal bool NeedsRelic;
      internal bool NeedsCore;
      internal string Label;
      internal string Text = "";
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
              Label = "Forge " + def.Name,
              Text = "From the " + GetObjectName(srcId) + " in your inventory.|n|cffffcc00Price:|r " + I2S(FieldGold) + " gold"
            });
          }
        }
        else if (def.Tier == EquipCatalog.TierRelic && !string.IsNullOrEmpty(def.UpgradeFromId))
        {
          var masterHere = def.MasterWorkshop == wsName || (wsName == "Ironforge" && Workshops.IsWorkshopClosed(def.MasterWorkshop));
          if (masterHere && Relics.TotalStock() > 0 && ContractEngine.TotalCompleted >= RelicContractsReq && Loadout.IsEquipped(def.UpgradeFromId))
          {
            var gCost = def.MasterWorkshop == wsName ? RelicGold : (RelicGold * 3) / 2;
            list.Add(new SmithOffer
            {
              Target = def,
              GoldCost = gCost,
              FavorCost = RelicFavor,
              NeedsRelic = true,
              Label = "Make " + def.Name,
              Text = "Out of the piece you wear.|n|cffffcc00Price:|r 1 relic, " + I2S(gCost) + " gold, 2 Favor"
            });
          }
        }
        else if (def.Tier == EquipCatalog.TierTitan && !string.IsNullOrEmpty(def.UpgradeFromId))
        {
          var forgeHere = wsName == "Ironforge" || (ironforgeClosed && wsName == "Thorium Point");
          if (forgeHere && Loadout.CoreCount() > 0 && ContractEngine.TotalCompleted >= TitanContractsReq && Loadout.IsEquipped(def.UpgradeFromId))
          {
            list.Add(new SmithOffer
            {
              Target = def,
              GoldCost = TitanGold,
              FavorCost = TitanFavor,
              NeedsCore = true,
              Label = "Titan forge: " + def.Name,
              Text = "Out of the piece you wear.|n|cffffcc00Price:|r 1 boss core, " + I2S(TitanGold) + " gold, 4 Favor"
            });
          }
        }
      }

      return list;
    }

    private static void ExecuteOffer(unit hero, SmithOffer offer)
    {
      var owner = AdventurerState.Owner;
      if (offer.Target == null)
      {
        if (Relics.TakeOne())
        {
          AdventurerUtil.AddGold(owner, RelicSellGold);
          Tell.NoteBrann("Sold a relic for " + I2S(RelicSellGold) + " gold. The collections keep what they have.");
        }

        return;
      }

      // the menu may have been open for a while: ask again
      if ((offer.NeedsRelic && Relics.TotalStock() <= 0) || (offer.NeedsCore && Loadout.CoreCount() <= 0)
          || (offer.ConsumeClassicId != 0 && !HasClassic(hero, offer.ConsumeClassicId)))
      {
        Tell.NoteBrann("The material for " + offer.Target.Name + " is gone.");
        return;
      }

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

      var made = offer.NeedsRelic || offer.NeedsCore
        ? Loadout.Upgrade(hero, offer.Target.UpgradeFromId, offer.Target.ItemId)
        : Loadout.TryEquip(hero, offer.Target.ItemId, out _);
      if (!made)
      {
        // Refund Favor if equip limit blocked it
        if (offer.FavorCost > 0)
        {
          Favor.Add(offer.FavorCost, "Smith refund");
        }

        return;
      }

      SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD, gold - offer.GoldCost);
      if (offer.NeedsRelic)
      {
        Relics.TakeOne();
      }

      if (offer.NeedsCore)
      {
        Loadout.TakeCore();
      }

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
        "|cffffcc00-testkit equip:|r " + I2S(EquipCatalog.All.Count) + " Brann 3.0 items ("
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
