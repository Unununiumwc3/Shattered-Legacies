using System.Collections.Generic;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment
{
  // 0.89.0: Catalog of all 33 Patch 3.0 Brann equipment items.
  // Kept in code so -dump, Smith, Loadout limits (max 3 Titan, max 2 active), and -testkit 30 shop have one source of truth.
  internal static class EquipCatalog
  {
    internal const int TierField = 1;
    internal const int TierRelic = 2;
    internal const int TierTitan = 3;

    // 9 equipment slots matching 3.0 inventory (B 10.1)
    internal const int SlotHead = 0;
    internal const int SlotChest = 1;
    internal const int SlotGloves = 2;
    internal const int SlotBoots = 3;
    internal const int SlotRing1 = 4;
    internal const int SlotRing2 = 5;
    internal const int SlotPrimary = 6;
    internal const int SlotOffhand = 7;
    internal const int SlotTrinket = 8;

    internal sealed class EquipDef
    {
      internal string IdStr;
      internal int ItemId;
      internal string Name;
      internal int Slot;
      internal int Tier;
      internal bool HasActive;
      internal string SourceClassicId; // classic shop item id to convert (Field/Trinket)
      internal string UpgradeFromId;   // Field -> Relic -> Titan
      internal string MasterWorkshop;  // workshop mastering Relic tier (B 10.5)
      internal float CooldownSec;
      internal int BonusHp;
      internal int BonusDmg;
      internal int BonusArmor;
      internal int BonusInt;
      internal int BonusAll;
      internal float BonusAtkSpd;
      internal float BonusSpeed;
      internal float BonusRange;
      internal string TagHelp;
    }

    internal static List<EquipDef> All = new();
    private static Dictionary<int, EquipDef> _byId = new();
    private static Dictionary<string, EquipDef> _byStr = new();

    internal static void EnsureLoaded()
    {
      if (All.Count > 0)
      {
        return;
      }

      // 7 Field items (IZ10..IZ16)
      Add("IZ10", "Miner's Goggles", SlotHead, TierField, false, "rwiz", "", "Dalaran", 0f, 0, 0, 0, 3, 0, 0f, 0f, 0f, "");
      Add("IZ11", "Expedition Coat", SlotChest, TierField, false, "ciri", "", "Thunder Bluff", 0f, 100, 0, 0, 0, 0, 0f, 0f, 0f, "");
      Add("IZ12", "Rune-Reader's Gloves", SlotGloves, TierField, false, "brac", "", "Gadgetzan", 0f, 0, 0, 0, 0, 0, 0.08f, 0f, 0f, "");
      Add("IZ13", "Ram-Leather Boots", SlotBoots, TierField, false, "bspd", "", "Aerie Peak", 0f, 0, 0, 0, 0, 0, 0f, 15f, 0f, "");
      Add("IZ14", "League Band", SlotRing1, TierField, false, "rde3", "", "Silvermoon", 0f, 0, 0, 0, 0, 1, 0f, 0f, 0f, "");
      Add("IZ15", "Scoped Blunderbuss", SlotPrimary, TierField, false, "I01P", "", "Thorium Point", 0f, 0, 5, 0, 0, 0, 0f, 0f, 0f, "");
      Add("IZ16", "Excavator's Claw (Field)", SlotOffhand, TierField, false, "IZj0", "", "Boralus", 0f, 0, 3, 0, 0, 0, 0f, 0f, 0f, "");

      // 7 Relic items (IZ17..IZ1d)
      Add("IZ17", "Relic Miner's Goggles", SlotHead, TierRelic, false, "", "IZ10", "Dalaran", 0f, 0, 0, 0, 6, 0, 0f, 0f, 0f, "");
      Add("IZ18", "Relic Expedition Coat", SlotChest, TierRelic, false, "", "IZ11", "Thunder Bluff", 0f, 200, 0, 1, 0, 0, 0f, 0f, 0f, "");
      Add("IZ19", "Relic Rune-Reader's Gloves", SlotGloves, TierRelic, false, "", "IZ12", "Gadgetzan", 0f, 0, 0, 0, 0, 0, 0.12f, 0f, 0f, "");
      Add("IZ1a", "Relic Ram-Leather Boots", SlotBoots, TierRelic, false, "", "IZ13", "Aerie Peak", 0f, 0, 0, 0, 0, 0, 0f, 25f, 0f, "");
      Add("IZ1b", "Relic League Band", SlotRing1, TierRelic, false, "", "IZ14", "Silvermoon", 0f, 0, 0, 0, 0, 2, 0f, 0f, 0f, "");
      Add("IZ1c", "Relic Scoped Blunderbuss", SlotPrimary, TierRelic, false, "", "IZ15", "Thorium Point", 0f, 0, 12, 0, 0, 0, 0f, 0f, 50f, "");
      Add("IZ1d", "Relic Excavator's Claw", SlotOffhand, TierRelic, false, "", "IZ16", "Boralus", 0f, 0, 6, 0, 0, 0, 0f, 0f, 0f, "");

      // 7 Titan items (IZ1e..IZ1k) -- Ironforge only (fallback Thorium Point), max 3 equipped!
      Add("IZ1e", "Eye of the Makers", SlotHead, TierTitan, false, "", "IZ17", "Ironforge", 0f, 0, 0, 0, 10, 0, 0f, 0f, 0f, "[Unseen]");
      Add("IZ1f", "Mithril Longcoat", SlotChest, TierTitan, false, "", "IZ18", "Ironforge", 0f, 350, 0, 2, 0, 0, 0f, 0f, 0f, "[Beam]");
      Add("IZ1g", "Hands of the Earthen", SlotGloves, TierTitan, false, "", "IZ19", "Ironforge", 0f, 0, 0, 0, 0, 0, 0.18f, 0f, 0f, "");
      Add("IZ1h", "Ley-Walker's Boots", SlotBoots, TierTitan, false, "", "IZ1a", "Ironforge", 0f, 0, 0, 0, 0, 0, 0f, 35f, 0f, "[Chase]");
      Add("IZ1i", "Signet of the Three Brothers", SlotRing1, TierTitan, false, "", "IZ1b", "Ironforge", 0f, 0, 0, 0, 0, 4, 0f, 0f, 0f, "");
      Add("IZ1j", "Titan-Bored Blunderbuss", SlotPrimary, TierTitan, false, "", "IZ1c", "Ironforge", 0f, 0, 22, 0, 0, 0, 0f, 0f, 100f, "[Construct]");
      Add("IZ1k", "Claw of Ironaya", SlotOffhand, TierTitan, true, "", "IZ1d", "Ironforge", 60f, 0, 10, 0, 0, 0, 0f, 0f, 0f, "[Construct]");

      // 7 Active Trinkets (IZ1m..IZ1s)
      Add("IZ1m", "Flash Powder", SlotTrinket, TierField, true, "evtl", "", "Booty Bay", 60f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Chase]");
      Add("IZ1n", "Gnomish Net", SlotTrinket, TierField, true, "dust", "", "Booty Bay", 45f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Chase]");
      Add("IZ1o", "Stoneform Charm", SlotTrinket, TierField, true, "prvt", "", "Thunder Bluff", 60f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Poison]");
      Add("IZ1p", "Titan Key", SlotTrinket, TierField, true, "spsh", "", "Theramore", 45f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Construct]");
      Add("IZ1q", "Signal Flare", SlotTrinket, TierField, true, "pomn", "", "Theramore", 60f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Unseen]");
      Add("IZ1r", "Cloak of Shadows (Gadget)", SlotTrinket, TierField, true, "clsd", "", "Gadgetzan", 90f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Chase]");
      Add("IZ1s", "Lucky Compass", SlotTrinket, TierField, true, "amrc", "", "Everlook", 180f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "");

      // 5 Forsaken Kingdom specialty items (IZ1t..IZ1x) at Relic strength
      Add("IZ1t", "Frostbite Rounds", SlotRing2, TierRelic, false, "", "", "Everlook", 0f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Chase]");
      Add("IZ1u", "Flail of the Deep", SlotOffhand, TierRelic, true, "", "", "Howling Fjord", 30f, 0, 8, 0, 0, 0, 0f, 0f, 0f, "[Swarm]");
      Add("IZ1v", "Battering Boots", SlotBoots, TierRelic, true, "", "", "Aerie Peak", 40f, 0, 0, 0, 0, 0, 0f, 25f, 0f, "[Beam]");
      Add("IZ1w", "Lantern of the Deep", SlotOffhand, TierRelic, true, "", "", "Boralus", 45f, 0, 0, 0, 0, 0, 0f, 0f, 0f, "[Dark]");
      Add("IZ1x", "Purging Torch", SlotPrimary, TierRelic, true, "", "", "Thorium Point", 35f, 0, 10, 0, 0, 0, 0f, 0f, 0f, "[Poison]");

      // 3 Patch 3.0 Direct Workshop Active Trinkets (eslo Dalaran, efoa Silvermoon, etbs Area 52)
      Add("eslo", "Lich Orb", SlotTrinket, TierRelic, true, "", "", "Dalaran", 30f, 0, 0, 0, 4, 0, 0f, 0f, 0f, "");
      Add("efoa", "Flame of Al'ar", SlotTrinket, TierRelic, true, "", "", "Silvermoon", 45f, 0, 0, 0, 0, 2, 0f, 0f, 0f, "");
      Add("etbs", "Bottled Storm", SlotTrinket, TierRelic, true, "", "", "Area 52", 40f, 0, 0, 0, 0, 0, 0.08f, 0f, 0f, "");
    }

    private static void Add(string idStr, string name, int slot, int tier, bool hasActive, string classicSrc,
      string upgradeFrom, string masterWs, float cd, int hp, int dmg, int armor, int bInt, int bAll,
      float bAtkSpd, float bSpeed, float bRange, string tagHelp)
    {
      var def = new EquipDef
      {
        IdStr = idStr,
        ItemId = FourCC(idStr),
        Name = name,
        Slot = slot,
        Tier = tier,
        HasActive = hasActive,
        SourceClassicId = classicSrc,
        UpgradeFromId = upgradeFrom,
        MasterWorkshop = masterWs,
        CooldownSec = cd,
        BonusHp = hp,
        BonusDmg = dmg,
        BonusArmor = armor,
        BonusInt = bInt,
        BonusAll = bAll,
        BonusAtkSpd = bAtkSpd,
        BonusSpeed = bSpeed,
        BonusRange = bRange,
        TagHelp = tagHelp
      };
      All.Add(def);
      _byId[def.ItemId] = def;
      _byStr[idStr] = def;
    }

    internal static EquipDef Get(int itemId)
    {
      EnsureLoaded();
      return _byId.TryGetValue(itemId, out var d) ? d : null;
    }

    internal static EquipDef GetByStr(string idStr)
    {
      EnsureLoaded();
      return !string.IsNullOrEmpty(idStr) && _byStr.TryGetValue(idStr, out var d) ? d : null;
    }

    internal static bool IsBrannCore(int itemId)
    {
      AdventurerConfig.EnsureIds();
      for (var i = 0; i < AdventurerConfig.CoreIds.Length; i++)
      {
        if (AdventurerConfig.CoreIds[i] == itemId)
        {
          return true;
        }
      }

      return false;
    }
  }
}
