namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.0: all ids, slots and tuning numbers for Brann Bronzebeard.
  internal static class AdventurerConfig
  {
    // 0.89.5: Brann owns P18 (index 17) as his lobby slot; Legion impostor shares P22 ("NPC Events", EventSlot)
    // instead of burning P15 (index 14), leaving P15 100% clean for a future faction. SlotPool uses hidden P11/P14/P21.
    internal const int BrannSlot = 17;
    internal const int ImpostorSlot = 21;

    internal const float IronforgeX = 11232f;
    internal const float IronforgeY = -4736f;
    internal const float MagellasX = 11072f;
    internal const float MagellasY = -4736f;

    // Resources (B 3.1, 3.2)
    internal const int StartGold = 50;
    internal const int StipendPerTurn = 10;
    internal const int StartFavor = 3;
    internal const int FavorCap = 15;
    internal const int DigFavor = 1;
    internal const int DigXp = 150;
    internal const int OddJobFavor = 1;
    internal const int OddJobGold = 15;

    // Revival (B 2.5)
    internal const float ReviveBaseSeconds = 20f;
    internal const float RevivePerLevelSeconds = 4f;
    internal const float ReviveMaxSeconds = 90f;
    internal const int ReviveGoldPerLevel = 5;

    // Damage multipliers (B 9.4)
    internal const float DmgVsPlayerUnit = 0.7f;
    internal const float DmgVsPlayerHero = 0.6f;
    internal const float DmgVsStructure = 0.25f;
    internal const float DmgVsCp = 0.5f;
    internal const float DmgVsBoss = 1.0f;
    internal const float WatcherVsPlayerUnit = 0.5f;

    // Kit numbers (B 9.2)
    internal static int[] BlunderbussDamage = { 100, 160, 220, 280 };
    internal static float[] BeaconRadius = { 500f, 550f, 600f, 650f };
    internal static float[] BeaconDuration = { 60f, 75f, 90f, 105f };
    internal static float[] BeaconHealPct = { 0.01f, 0.015f, 0.02f, 0.025f };
    internal const int BeaconMaxAllies = 8;
    internal const float BeaconRecallRange = 3000f;
    internal const float BeaconRecallChannel = 4f;

    internal static float[] RelicBonusDmg = { 0.10f, 0.14f, 0.17f, 0.20f };
    internal static float[] RelicReduceTaken = { 0.03f, 0.05f, 0.08f, 0.10f };
    internal const int MaxCollectionBonusPct = 8;

    internal static int[] WatcherHp = { 700, 1200, 2000, 2800 };
    internal static int[] WatcherDamage = { 20, 30, 45, 60 };
    internal const float WatcherDuration = 40f;
    internal static float[] BearScale = { 0.88f, 1.0f, 1.22f, 1.45f };
    internal static float[] BearArmor = { 4f, 5f, 7f, 9f };

    internal const float SaddleChannelSec = 3f;
    internal const float SaddleSpeed = 400f;
    internal const float GryphonSpeed = 440f;
    internal const float BaseSpeed = 255f;
    internal const float SaddleCooldownSec = 15f;

    // Cached FourCC ids (non-readonly for CSharp.lua)
    internal static int BrannHeroId;
    internal static int BeaconUnitId;
    internal static int WatcherUnitId;
    internal static int ClockworkUnitId;
    internal static int DevilsaurUnitId;
    internal static int GlibbUnitId;
    internal static int EarthenAllyUnitId;
    internal static int WorkshopUnitId;
    internal static int DockMasterUnitId;
    internal static int MarkerUnitId;
    internal static int MagellasUnitId;
    internal static int GuardianUnitId;
    internal static int StalkerUnitId;
    internal static int TestTransporterId;
    internal static int TestUnseenId;
    // Stop 2 units
    internal static int BossIronayaId;
    internal static int BossStitchesId;
    internal static int BossThermapluggId;
    internal static int InsurgentRaiderId;
    internal static int WalkingBombId;
    internal static int SupplyWagonId;
    internal static int MilitiaUnitId;
    internal static int MilitiaArcherId;
    internal static int SpringspindleUnitId;
    internal static int WitnessUnitId;
    internal static int WardStoneId;  // 0.89.1: TH-3
    internal static int MatriarchId;  // 0.89.1: EV-5
    // Stop 3 units
    internal static int TitanVoltronId;
    internal static int TitanWreckId;
    internal static int MountedBrannId;
    internal static int GryphonMountId;
    internal static int UndeadBrannId;
    internal static int ImpostorUnitId;
    internal static int CustodianUnitId;
    internal static int PurifierUnitId;
    internal static int KrastinovUnitId;
    internal static int ScoutUnitId;
    internal static int BossSivaraId;
    internal static int BossBehemothId;
    internal static int BossSjonnirId;
    internal static int BossImmoltharId;
    internal static int GyrocopterUnitId;
    internal static int SteelTrapUnitId;
    internal static int ArcanePylonUnitId;
    // 0.89.5: Minigame & Void Arena units
    internal static int FlockRavenId;
    internal static int FlockAlbatrossId;
    internal static int RatNestId;
    internal static int PlagueRatId;
    internal static int DuneBurrowerId;
    internal static int BossCuratorId;
    internal static int AstralFlareId;
    internal static int VaultRuneId;

    internal static int BlunderbussId;
    internal static int FlashPowderAbilId;
    internal static int SteelTrapAbilId;
    internal static int AirStrikeAbilId;
    internal static int AirStrikeStunId;
    internal static int SatchelAbilId;
    internal static int BeaconAbilId;
    internal static int RelicSavantId;
    internal static int WatcherAbilId;
    internal static int SurveyAbilId;
    internal static int DigHereAbilId;
    internal static int SaddleUpId;
    internal static int SwitchMountAbilId;
    internal static int WatcherSlamId;
    internal static int BeaconRecallId;
    internal static int BrannRecallAbilId;
    internal static int BrannSlamAbilId;
    internal static int BlunderbussStunId;
    internal static int WatcherStunId;
    internal static int TimedLifeBuffId;
    // Stop 2 abilities
    internal static int HourglassCommissionId;
    internal static int CloakActiveId;
    // Stop 3 abilities
    internal static int TitanWeaponsOnlineId;
    internal static int TitanRocketId;
    internal static int TitanLaserId;
    internal static int TitanMinesId;
    internal static int TitanOrbitalDropId;
    internal static int HourglassRumoursId;
    internal static int LandGryphonId;
    internal static int FieldFlaskAbilId;
    internal static int WatcherProvokeAbilId;
    internal static int CompanionSlowId;
    internal static int BearHealAbilId;
    internal static int BearHideAbilId;
    internal static int BearQuakeAbilId;
    internal static int DevilsaurBiteAbilId;
    internal static int GlibbCheerAbilId;
    internal static int ClockworkEmpAbilId;
    internal static int KeepersMapAbilId;
    internal static int FeignDeathAbilId;
    internal static int BannerAuraAbilId;
    internal static int StarterTrinketAbilId;
    internal static int BirdFleshAbilId;
    internal static int RatPestilenceAbilId;
    internal static int AqWorkforceUpgId;

    // 0.89.2: buildings with buttons (Brann/CommandButtons.cs)
    internal static int BoardUnitId;
    internal static int OfficeUnitId;
    internal static int SmithUnitId;
    internal static int[] BoardButtonIds;
    internal static int[] OfficeButtonIds;
    internal static int[] TravelButtonIds;
    internal static int[] SmithButtonIds;
    internal static int DigButtonId;
    internal static int OddJobButtonId;
    internal static int WorkshopForgeButtonId;
    internal static int TalkButtonId;
    internal static int TitanBoardId;

    internal static int ClawItemId;
    internal static int SurveyKitItemId;
    internal static int FieldFlaskItemId;
    internal static int StarterTrinketItemId;
    internal static int CloakClassicItemId;
    internal static int CoreIronayaId;
    internal static int CoreStitchesId;
    internal static int CoreThermapluggId;
    internal static int TidestoneItemId;
    internal static int CoreBehemothId;
    internal static int CoreImmoltharId;
    internal static int CoreCuratorId;
    internal static int BirdFleshItemId;
    internal static int CodedDispatchItemId;
    internal static int HarborSealItemId;
    internal static int[] CoreIds; // 0.89.1: every item that counts as a boss core
    internal static int[] RelicItemIds;

    internal static void EnsureIds()
    {
      if (BrannHeroId != 0)
      {
        return;
      }

      BrannHeroId = FourCC("HZj0");
      BeaconUnitId = FourCC("hZj7");
      WatcherUnitId = FourCC("hZja");
      ClockworkUnitId = FourCC("hZjm");
      DevilsaurUnitId = FourCC("hZjn");
      GlibbUnitId = FourCC("hZjo");
      EarthenAllyUnitId = FourCC("nZa8");
      WorkshopUnitId = FourCC("hZjb");
      DockMasterUnitId = FourCC("hZjg");
      MarkerUnitId = FourCC("hZjh");
      MagellasUnitId = FourCC("eZj1");
      GuardianUnitId = FourCC("nZjk");
      StalkerUnitId = FourCC("nZjm");
      TestTransporterId = FourCC("hZjt");
      TestUnseenId = FourCC("nZju");

      BossIronayaId = FourCC("nZjn");
      BossStitchesId = FourCC("nZjo");
      BossThermapluggId = FourCC("nZjp");
      InsurgentRaiderId = FourCC("nZjq");
      WalkingBombId = FourCC("nZjr");
      SupplyWagonId = FourCC("nZjs");
      MilitiaUnitId = FourCC("nZjv");
      MilitiaArcherId = FourCC("nZ50");
      SpringspindleUnitId = FourCC("eZj2");
      WitnessUnitId = FourCC("eZj3");
      WardStoneId = FourCC("hZjw");
      MatriarchId = FourCC("nZj3");

      TitanVoltronId = FourCC("hZj5");
      TitanWreckId = FourCC("hZj6");
      MountedBrannId = FourCC("HZj1");
      GryphonMountId = FourCC("hZj9");
      UndeadBrannId = FourCC("HZj3");
      ImpostorUnitId = FourCC("HZj4");
      CustodianUnitId = FourCC("eZj4");
      PurifierUnitId = FourCC("eZj5");
      KrastinovUnitId = FourCC("eZj6");
      ScoutUnitId = FourCC("eZj7");
      BossSivaraId = FourCC("nZjw");
      BossBehemothId = FourCC("nZjx");
      BossSjonnirId = FourCC("nZjy");
      BossImmoltharId = FourCC("nZjz");
      GyrocopterUnitId = FourCC("hZjp");
      SteelTrapUnitId = FourCC("hZjq");
      ArcanePylonUnitId = FourCC("hZjr");
      FlockRavenId = FourCC("nZ51");
      FlockAlbatrossId = FourCC("nZ57");
      RatNestId = FourCC("nZ52");
      PlagueRatId = FourCC("nZ53");
      DuneBurrowerId = FourCC("nZ56");
      BossCuratorId = FourCC("nZ58");
      AstralFlareId = FourCC("nZ59");
      VaultRuneId = FourCC("hZ53");

      BlunderbussId = FourCC("AZj0");
      FlashPowderAbilId = FourCC("AZj1");
      SteelTrapAbilId = FourCC("AZjt");
      AirStrikeAbilId = FourCC("AZj3");
      AirStrikeStunId = FourCC("AZju");
      SatchelAbilId = FourCC("AZsb");
      BeaconAbilId = FourCC("AZjx");
      RelicSavantId = FourCC("AZj2");
      WatcherAbilId = FourCC("AZjw");
      SurveyAbilId = FourCC("AZj4");
      DigHereAbilId = FourCC("AZjy");
      SaddleUpId = FourCC("AZj5");
      SwitchMountAbilId = FourCC("AZjz");
      WatcherSlamId = FourCC("AZj6");
      BeaconRecallId = FourCC("AZj7");
      BrannRecallAbilId = FourCC("AZjk");
      BrannSlamAbilId = FourCC("AZjl");
      BlunderbussStunId = FourCC("AZj8");
      WatcherStunId = FourCC("AZj9");
      TimedLifeBuffId = FourCC("BTLF");

      HourglassCommissionId = FourCC("AZja");
      CloakActiveId = FourCC("AZjc");

      TitanWeaponsOnlineId = FourCC("AZjd");
      TitanRocketId = FourCC("AZje");
      TitanLaserId = FourCC("AZjf");
      TitanMinesId = FourCC("AZjg");
      TitanOrbitalDropId = FourCC("AZjh");
      HourglassRumoursId = FourCC("AZji");
      LandGryphonId = FourCC("AZjj");
      FieldFlaskAbilId = FourCC("AZjm");
      WatcherProvokeAbilId = FourCC("AZjn");
      CompanionSlowId = FourCC("AZjp");
      BearHealAbilId = FourCC("AZjq");
      BearHideAbilId = FourCC("AZjr");
      BearQuakeAbilId = FourCC("AZjs");
      DevilsaurBiteAbilId = FourCC("AZ7g");
      GlibbCheerAbilId = FourCC("AZ7i");
      ClockworkEmpAbilId = FourCC("AZ7k");
      KeepersMapAbilId = FourCC("AZ7m");
      FeignDeathAbilId = FourCC("AZ7n");
      BannerAuraAbilId = FourCC("AZjo");
      StarterTrinketAbilId = FourCC("AZ7c");
      BirdFleshAbilId = FourCC("AZ7o");
      RatPestilenceAbilId = FourCC("AZ7p");
      AqWorkforceUpgId = FourCC("RZ72");

      BoardUnitId = FourCC("hZ50");
      OfficeUnitId = FourCC("hZ51");
      SmithUnitId = FourCC("hZ52");
      BoardButtonIds = Ids("AZ5", "0123456789ab");
      OfficeButtonIds = Ids("AZ5", "cdefghijklmnop");
      TravelButtonIds = Ids("AZ5", "qrs");
      SmithButtonIds = Ids("AZ6", "01234567");
      DigButtonId = FourCC("AZ5t");
      OddJobButtonId = FourCC("AZ5u");
      WorkshopForgeButtonId = FourCC("AZ5v");
      TalkButtonId = FourCC("AZ68");
      TitanBoardId = FourCC("AZ69");

      ClawItemId = FourCC("IZj0");
      SurveyKitItemId = FourCC("IZj9");
      FieldFlaskItemId = FourCC("IZjg");
      StarterTrinketItemId = FourCC("IZ1y");
      CloakClassicItemId = FourCC("IZja");
      CoreIronayaId = FourCC("IZjb");
      CoreStitchesId = FourCC("IZjc");
      CoreThermapluggId = FourCC("IZjd");
      TidestoneItemId = FourCC("IZje");
      CoreBehemothId = FourCC("IZjf");
      CoreImmoltharId = FourCC("IZjh");
      CoreCuratorId = FourCC("IZjl");
      BirdFleshItemId = FourCC("IZji");
      CodedDispatchItemId = FourCC("IZjj");
      HarborSealItemId = FourCC("IZjk");
      CoreIds = new[] { CoreIronayaId, CoreStitchesId, CoreThermapluggId, CoreBehemothId, CoreImmoltharId, CoreCuratorId };
      RelicItemIds = new[]
      {
        FourCC("IZj1"), FourCC("IZj2"), FourCC("IZj3"), FourCC("IZj4"),
        FourCC("IZj5"), FourCC("IZj6"), FourCC("IZj7"), FourCC("IZj8"),
      };
    }

    private static int[] Ids(string prefix, string last)
    {
      var ids = new int[last.Length];
      for (var i = 0; i < ids.Length; i++)
      {
        ids[i] = FourCC(prefix + last.Substring(i, 1));
      }

      return ids;
    }
  }
}
