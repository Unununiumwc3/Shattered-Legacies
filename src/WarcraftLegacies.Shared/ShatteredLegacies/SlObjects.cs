namespace WarcraftLegacies.Shared.ShatteredLegacies
{
  // 0.73.0: ids of fork objects that WL code refers to (fork ID rule `?Z<lowercase>?`,
  // docs/WARCRAFT_LEGACIES_UPSTREAM.md).
  // WL's generated constants (Abilities.g.cs, Upgrades.g.cs, ...) are not edited for fork ids.
  // The four below are WL 5.0.4 objects of the Orcish Horde that the 0.69 port had copied under WL 5's ids, which in
  // this map (WL 4.8.2) already belonged to Ahn'Qiraj and Skywall objects (A000 Shifting Sands, A00Y Frost Bite,
  // R003 Progenesis, RZ02 Shadow Weaver Adept Training) -- those got their 4.8.2 data back
  // (WARCRAFT_LEGACIES_UPSTREAM.md).
  public static class SlObjects
  {
    public const int ABILITY_AZO0_FRENZY_ORCISH_HORDE = 1096445744; // AZo0 (WL 5.0.4 A000)
    public const int ABILITY_AZO1_TELEPORT_SEA_WITCH = 1096445745; // AZo1 (WL 5.0.4 A00Y)
    public const int UPGRADE_RZO0_IMPROVED_FRENZY_ORCISH_HORDE = 1381658416; // RZo0 (WL 5.0.4 R003; needs ofrt)
    public const int UPGRADE_RZO1_BLADEMASTERS_ORCISH_HORDE = 1381658417; // RZo1 (WL 5.0.4 RZ02)
    // 0.74.0: WL 5.0.4's R05A ("Quest Completed: Wrath of the Wild", Siege Ancients +150 life / +10 damage); R05A here
    // is "Quest Completed: The War of the Shifting Sands" (the Druids' C'Thun quest)
    public const int UPGRADE_RZN0_QUEST_COMPLETED_WRATH_OF_THE_WILD_DRUIDS = 1381658160; // RZn0
    // 0.84.0 (N58): Orcish Horde goblin replacements for trolls
    public const int UNIT_HZO0_GOBLIN_GUNNER_ORCISH_HORDE = 1750757168; // hZo0
    public const int UNIT_HZO1_WAR_ZEPPELIN_ORCISH_HORDE = 1750757169; // hZo1
    public const int UNIT_OZKG_ALCHEMIST_KEZAN = 1868196711; // oZkg
    public const int UNIT_NZA0_GAZLOWE_ORCISH_HORDE = 1314545968; // NZa0
    public const int UNIT_OZO0_GOBLIN_MARKET_ORCISH_HORDE = 1868197680; // oZo0
    public const int UPGRADE_RZK1_ALCHEMIST_TRAINING_KEZAN = 1381657393; // RZk1
    // 0.84.0 (N72): Tauren Tribes ogre hero Mok'Morokk
    public const int UNIT_OZA0_MOK_MOROKK_TAUREN = 1331323184; // OZa0
    // 0.84.0 (N70): Fel Horde Citadel hero Warbringer O'mrogg
    public const int UNIT_OZA2_WARBRINGER_OMROGG_FEL = 1331323186; // OZa2
    // 0.84.0 (N71): Scourge early Ebon Blade (Acherus + Thassarian)
    public const int UNIT_UZE0_ACHERUS_EBON_BLADE = 1968858416; // uZe0
    public const int UNIT_UZE1_THASSARIAN_EBON_BLADE = 1431987505; // UZe1
    // 0.84.0 (N69): Varimathras (Forsaken hero / Legion defector)
    public const int UNIT_UZA8_VARIMATHRAS_FORSAKEN = 1431986488; // UZa8
    // 0.84.0 (N68): Neeru Fireblade (Orcish Horde D18 Burning Blade replacement for Thrall)
    public const int UNIT_OZA3_NEERU_FIREBLADE_ORCISH_HORDE = 1331323187; // OZa3
    // 0.88.3: Lord Marrowgar (Scourge quest hero)
    public const int UNIT_UZAA_LORD_MARROWGAR_SCOURGE = 1431986529; // UZaa
    // 0.89.5: Ragetotem Berserker (Tauren Tribes elite choice opposite Tauren Chieftains)
    public const int UNIT_OZTB_RAGETOTEM_BERSERKER_TAUREN = 1868199010; // oZtb
  }
}
