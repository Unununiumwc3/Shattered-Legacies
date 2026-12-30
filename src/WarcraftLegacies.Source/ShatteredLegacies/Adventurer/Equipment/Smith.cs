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

      if (place == "Ironforge" && AdventurerUtil.HeroWithin(GetUnitX(stall), GetUnitY(stall), Reach))
      {
        JournalJ1.NoteIronforgeSmithVisited();
      }

      EquipCatalog.EnsureLoaded();
      var ironforgeClosed = Workshops.IsWorkshopClosed("Ironforge");
      // 0.89.5: In Patch 3.0 mode, Smiths are real Recipe Shops stocked with 9-10 scroll-badged Recipes (RecipeEngine.StockSmith).
      // Reserve command-card button slots cleanly for Reset Talents / Sell Spare Relic (+ Ironforge Boss-Core Titan Upgrades when ready),
      // never cluttering the shop card with 8 generic hammer buttons.
      var max = HeroBag.IsPatch3 ? 2 : AdventurerConfig.SmithButtonIds.Length;
      _offers = !HeroBag.IsPatch3 && AdventurerUtil.IsAlive(AdventurerState.Hero)
        ? BuildOffers(AdventurerState.Hero, place, ironforgeClosed)
        : new List<SmithOffer>();
      if (HeroBag.IsPatch3 && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        var goldNow = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
        // Only show Boss-Core Titan upgrade button on Ironforge Smith when a Relic is worn AND Brann holds a Boss Core
        if ((place == "Ironforge" || (ironforgeClosed && place == "Thorium Point")) && Loadout.CoreCount() > 0)
        {
          for (var i = 0; i < EquipCatalog.All.Count && _offers.Count < 1; i++)
          {
            var def = EquipCatalog.All[i];
            if (def.Tier == EquipCatalog.TierTitan && !string.IsNullOrEmpty(def.UpgradeFromId)
                && Loadout.IsEquipped(def.UpgradeFromId) && !Loadout.IsEquipped(def.IdStr))
            {
              var miss = "";
              if (ContractEngine.TotalCompleted < TitanContractsReq)
                miss = "Needs " + I2S(TitanContractsReq) + " contracts";
              else if (goldNow < TitanGold) miss = "Needs " + I2S(TitanGold) + "g";
              else if (Favor.Get() < TitanFavor) miss = "Needs " + I2S(TitanFavor) + " Favor";
              _offers.Add(new SmithOffer
              {
                Target = def,
                GoldCost = TitanGold,
                FavorCost = TitanFavor,
                NeedsCore = true,
                MissingReason = miss,
                Label = (miss == "" ? "Titan: " : "|cff888888Titan: ") + def.Name + (miss == "" ? "" : "|r"),
                Text = "Upgrades worn Relic using 1 Boss Core, " + I2S(TitanGold) + "g, " + I2S(TitanFavor) + " Favor."
                       + (miss == "" ? "" : "|n|cffff6060" + miss + "|r")
              });
            }
          }
        }
      }

      var canReset = (place == "Ironforge" || (place == "Thorium Point" && ironforgeClosed))
                     && BrannTalents.SpentPoints() > 0;
      var canSell = Relics.TotalStock() > 0;
      var reserved = (canReset ? 1 : 0) + (canSell ? 1 : 0);
      while (_offers.Count > max - reserved && _offers.Count > 0)
      {
        _offers.RemoveAt(_offers.Count - 1);
      }

      if (canReset && _offers.Count < max)
      {
        var goldNow = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
        var missReset = goldNow < BrannTalents.ResetGoldCost
          ? "Needs " + I2S(BrannTalents.ResetGoldCost) + "g, you have " + I2S(goldNow)
          : "";
        _offers.Add(new SmithOffer
        {
          IsTalentReset = true,
          GoldCost = BrannTalents.ResetGoldCost,
          MissingReason = missReset,
          Label = (missReset == "" ? "Reset Talents (" : "|cff888888Reset Talents (") + I2S(BrannTalents.ResetGoldCost) + "g)" + (missReset == "" ? "" : "|r"),
          Text = "Clears all chosen Explorers' League talents so you can pick again.|n|cffffcc00Price:|r "
                 + I2S(BrannTalents.ResetGoldCost) + " gold"
                 + (missReset == "" ? "" : "|n|cffff6060" + missReset + "|r")
        });
      }

      if (canSell && _offers.Count < max)
      {
        _offers.Add(new SmithOffer
        {
          Label = "Sell a spare relic (+" + I2S(RelicSellGold) + " gold)",
          Text = "You have " + I2S(Relics.TotalStock()) + ". The collections keep what they have."
        });
      }

      // In Patch 3.0 mode, map up to 2 utility buttons onto the last 2 slots (AZ66/AZ67) so Recipe shop items fill slots 0..9 cleanly!
      for (var i = 0; i < AdventurerConfig.SmithButtonIds.Length; i++)
      {
        var btnIdx = HeroBag.IsPatch3 ? i - (AdventurerConfig.SmithButtonIds.Length - max) : i;
        var show = btnIdx >= 0 && btnIdx < _offers.Count;
        if (show)
        {
          CommandButtons.Text(AdventurerConfig.SmithButtonIds[i], i, _offers[btnIdx].Label, _offers[btnIdx].Text, "");
        }

        CommandButtons.Show(stall, AdventurerConfig.SmithButtonIds[i], show);
      }
    }

    private static void Clicked(unit stall, int index)
    {
      var max = HeroBag.IsPatch3 ? 2 : AdventurerConfig.SmithButtonIds.Length;
      var offerIdx = HeroBag.IsPatch3 ? index - (AdventurerConfig.SmithButtonIds.Length - max) : index;
      if (offerIdx >= 0 && offerIdx < _offers.Count && AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        if (!AdventurerUtil.HeroWithin(GetUnitX(stall), GetUnitY(stall), Reach))
        {
          AdventurerUtil.FloatError(AdventurerState.Hero, "Stand beside the smith");
        }
        else if (!string.IsNullOrEmpty(_offers[offerIdx].MissingReason))
        {
          AdventurerUtil.FloatError(AdventurerState.Hero, _offers[offerIdx].MissingReason);
        }
        else if (_offers[offerIdx].IsTalentReset || _offers[offerIdx].Target != null || Relics.TotalStock() > 0)
        {
          ExecuteOffer(AdventurerState.Hero, _offers[offerIdx]);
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
      internal bool IsTalentReset;
      internal string MissingReason = "";
      internal string Label;
      internal string Text = "";
    }

    // User Decision #5: Everlook (IZ1t) & Howling Fjord (IZ1u) forge their specialty directly at their Workshop
    internal static string SpecialtyLabelForWorkshop(string wsName, out string tooltip, out string missing)
    {
      tooltip = "";
      missing = "";
      var idStr = wsName == "Everlook" ? "IZ1t" : wsName == "Howling Fjord" ? "IZ1u" : "";
      if (idStr == "")
      {
        return "";
      }

      EquipCatalog.EnsureLoaded();
      var def = EquipCatalog.GetByStr(idStr);
      if (def == null)
      {
        return "";
      }

      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
      missing = MissingForRelic(def, RelicGold, gold, false);
      tooltip = "Specialty forge (" + wsName + "): 1 relic, " + I2S(RelicGold) + "g, " + I2S(RelicFavor) + " Favor, "
                + I2S(RelicContractsReq) + " contracts."
                + (missing == "" ? "|n|cff80ff80Ready to forge.|r" : "|n|cffff6060" + missing + "|r");
      return "Forge " + def.Name;
    }

    internal static void ForgeWorkshopSpecialty(unit hero, string wsName)
    {
      var idStr = wsName == "Everlook" ? "IZ1t" : wsName == "Howling Fjord" ? "IZ1u" : "";
      if (idStr == "" || !AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      if (!HeroBag.IsPatch3)
      {
        AdventurerUtil.FloatError(hero, "Needs 3.0 map");
        return;
      }

      EquipCatalog.EnsureLoaded();
      var def = EquipCatalog.GetByStr(idStr);
      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);
      var missing = MissingForRelic(def, RelicGold, gold, false);
      if (missing != "")
      {
        AdventurerUtil.FloatError(hero, missing);
        return;
      }

      ExecuteOffer(hero, new SmithOffer
      {
        Target = def,
        GoldCost = RelicGold,
        FavorCost = RelicFavor,
        NeedsRelic = true,
        Label = "Forge " + def.Name
      });
    }

    private static string MissingForRelic(EquipCatalog.EquipDef def, int gCost, int gold, bool needsUpgradeFrom)
    {
      if (Loadout.IsEquipped(def.IdStr)) return "Already equipped";
      if (needsUpgradeFrom && !Loadout.IsEquipped(def.UpgradeFromId))
      {
        var prev = EquipCatalog.GetByStr(def.UpgradeFromId);
        return "Needs " + (prev != null ? prev.Name : def.UpgradeFromId) + " equipped";
      }

      if (ContractEngine.TotalCompleted < RelicContractsReq)
      {
        return "Needs " + I2S(RelicContractsReq) + " contracts, you have " + I2S(ContractEngine.TotalCompleted);
      }

      if (Relics.TotalStock() <= 0) return "Needs 1 spare relic";
      if (gold < gCost) return "Needs " + I2S(gCost) + "g, you have " + I2S(gold);
      if (Favor.Get() < RelicFavor) return "Needs " + I2S(RelicFavor) + " Favor";
      return "";
    }

    private static List<SmithOffer> BuildOffers(unit hero, string wsName, bool ironforgeClosed)
    {
      var list = new List<SmithOffer>();
      var gold = GetPlayerState(AdventurerState.Owner, PLAYER_STATE_RESOURCE_GOLD);

      // 1) Ready Field conversions for any classic item currently in Brann's bag
      for (var i = 0; i < EquipCatalog.All.Count; i++)
      {
        var def = EquipCatalog.All[i];
        if (def.Tier == EquipCatalog.TierField && !string.IsNullOrEmpty(def.SourceClassicId))
        {
          var srcId = FourCC(def.SourceClassicId);
          var hasSrc = HasClassic(hero, srcId);
          if (!hasSrc && def.IdStr == "IZ16")
          {
            srcId = FourCC("rat6"); // Boralus backup claw
            hasSrc = HasClassic(hero, srcId);
          }

          if (hasSrc && !Loadout.IsEquipped(def.IdStr))
          {
            var miss = gold < FieldGold ? "Needs " + I2S(FieldGold) + "g, you have " + I2S(gold) : "";
            list.Add(new SmithOffer
            {
              Target = def,
              GoldCost = FieldGold,
              FavorCost = 0,
              ConsumeClassicId = srcId,
              MissingReason = miss,
              Label = "Forge " + def.Name,
              Text = "From " + GetObjectName(srcId) + " in your bag.|n|cffffcc00Price:|r " + I2S(FieldGold) + " gold"
                     + (miss == "" ? "" : "|n|cffff6060" + miss + "|r")
            });
          }
        }
      }

      // 2) All Relic & Specialty lines mastered at THIS smith (always shown, with missing reason if unmet!)
      for (var i = 0; i < EquipCatalog.All.Count; i++)
      {
        var def = EquipCatalog.All[i];
        if (def.Tier != EquipCatalog.TierRelic)
        {
          continue;
        }

        var masterHere = def.MasterWorkshop == wsName || (wsName == "Ironforge" && Workshops.IsWorkshopClosed(def.MasterWorkshop));
        if (!masterHere)
        {
          continue;
        }

        var gCost = def.MasterWorkshop == wsName ? RelicGold : (RelicGold * 3) / 2;
        var needsPrev = !string.IsNullOrEmpty(def.UpgradeFromId);
        var miss = MissingForRelic(def, gCost, gold, needsPrev);
        list.Add(new SmithOffer
        {
          Target = def,
          GoldCost = gCost,
          FavorCost = RelicFavor,
          NeedsRelic = true,
          MissingReason = miss,
          Label = (miss == "" ? "Make " : "|cff888888Make ") + def.Name + (miss == "" ? "" : "|r"),
          Text = (needsPrev ? "Upgrades the worn Field piece." : "Specialty piece forged here.")
                 + "|n|cffffcc00Price:|r 1 relic, " + I2S(gCost) + " gold, 2 Favor (after 3 contracts)"
                 + (miss == "" ? "" : "|n|cffff6060" + miss + "|r")
        });
      }

      // 3) Titan forge at Ironforge (or Thorium Point if Ironforge closed): show ready + worn Relic upgrades
      if (wsName == "Ironforge" || (ironforgeClosed && wsName == "Thorium Point"))
      {
        for (var i = 0; i < EquipCatalog.All.Count; i++)
        {
          var def = EquipCatalog.All[i];
          if (def.Tier != EquipCatalog.TierTitan || string.IsNullOrEmpty(def.UpgradeFromId))
          {
            continue;
          }

          if (!Loadout.IsEquipped(def.UpgradeFromId) && list.Count >= 5)
          {
            continue;
          }

          var miss = "";
          if (Loadout.IsEquipped(def.IdStr)) miss = "Already equipped";
          else if (!Loadout.IsEquipped(def.UpgradeFromId)) miss = "Needs Relic tier worn";
          else if (ContractEngine.TotalCompleted < TitanContractsReq)
            miss = "Needs " + I2S(TitanContractsReq) + " contracts, you have " + I2S(ContractEngine.TotalCompleted);
          else if (Loadout.CoreCount() <= 0) miss = "Needs 1 boss core";
          else if (gold < TitanGold) miss = "Needs " + I2S(TitanGold) + "g, you have " + I2S(gold);
          else if (Favor.Get() < TitanFavor) miss = "Needs " + I2S(TitanFavor) + " Favor";

          list.Add(new SmithOffer
          {
            Target = def,
            GoldCost = TitanGold,
            FavorCost = TitanFavor,
            NeedsCore = true,
            MissingReason = miss,
            Label = (miss == "" ? "Titan: " : "|cff888888Titan: ") + def.Name + (miss == "" ? "" : "|r"),
            Text = "Upgrades the worn Relic piece.|n|cffffcc00Price:|r 1 boss core, " + I2S(TitanGold) + " gold, 4 Favor (after 8 contracts)"
                   + (miss == "" ? "" : "|n|cffff6060" + miss + "|r")
          });
        }
      }

      return list;
    }

    private static void ExecuteOffer(unit hero, SmithOffer offer)
    {
      var owner = AdventurerState.Owner;
      if (offer.IsTalentReset)
      {
        BrannTalents.ResetAll(hero, true);
        return;
      }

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

      var made = !string.IsNullOrEmpty(offer.Target.UpgradeFromId)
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
