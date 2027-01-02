using System.Collections.Generic;
using WarcraftLegacies.Shared.ShatteredLegacies;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ashtongue;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Dragonmaw;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Zandalari;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Nazjatar;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Defias;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Centaur;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.DarkIron;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs;

namespace WarcraftLegacies.Source.ShatteredLegacies.Bot
{
  // Everything Shattered Legacies hands to the bot -- only through AiApi (was part of ShatteredLegaciesSetup).
  internal static class SlBotSetup
  {
    internal static void Setup()
    {
      AiApi.SetMapTitle("Azeroth Coop: Shattered Legacies"); // -version (0.52; 0.89.0 N109 rebrand)
      AiApi.SetLogFolder("ShatteredLegacies"); // 0.91.0: dumps / heartbeat / checkpoint in CustomMapData\ShatteredLegacies
      // Production data of the fork's buildings (generated, tools/shattered-legacies/ai/gen_ai_data.py) and the Kezan
      // Enterprise's heroes -- Gallywix first. 0.58: the Enterprise is a faction of its own with the 24p goblin tree
      // (KezanEnterpriseObjects); Katherine comes along by the fallback.
      AiApi.AddProductionData(SlAiData.Trains, SlAiData.AltarHeroes, SlAiData.Requires, SlAiData.HeroSkills);
      AiApi.AddBuildData(SlBuildData.Menus, SlBuildData.Products, SlBuildData.Upgrades, SlBuildData.Required, SlBuildData.HalfWidth,
        SlBuildData.NeedsBuildable);
      AiApi.AddSpellData(SlAiSpells.Id, SlAiSpells.Kind, SlAiSpells.Who, SlAiSpells.Min, SlAiSpells.Radius, SlAiSpells.Flags,
        SlAiSpells.Order, SlAiSpells.CarrierType, SlAiSpells.CarrierRow,
        SlAiSpells.ReqId, SlAiSpells.ReqLvl); // 0.70.0: fork Channel spells (gen_spells.py)
      foreach (var def in TimelineCatalog.All)
      {
        if (def.Hq.Length > 0)
        {
          AiApi.RegisterHeadquarters(def.Faction, def.Hq);
        }
      }
      // 0.79.0: Twilight's HQ (the emergency teleport's anchor, AiRecall): Grim Batol once it is theirs, until then the
      // Great Hall they arrive with (maintainer: they die before they reach Grim Batol)
      AiApi.RegisterHeadquarters(TwilightHammerFaction.FactionName,
        new[] { UNIT_H01Z_GRIM_BATOL_CREEP_TWILIGHT, TwilightHammerObjects.GreatHall });
      // 0.82.0 (I3): register Twilight's altar heroes only (not Deathwing, who comes from the sacrifice ritual / quest)
      AiApi.RegisterHeroes(TwilightHammerFaction.FactionName, new List<int>
        { TwilightHammerObjects.Chogall, TwilightHammerObjects.Azil, TwilightHammerObjects.Ignacious, TwilightHammerObjects.Feludius });
      // 0.80.0: the Dragonmaw Clan's halls (indestructible; the HQ teleport's anchor) and its heroes
      AiApi.RegisterHeadquarters(DragonmawFaction.FactionName,
        new[] { DragonmawObjects.GreatHall, DragonmawObjects.Stronghold, DragonmawObjects.Fortress });
      var trollHqs = new[] { ZandalariObjects.GreatHall, ZandalariObjects.Stronghold, ZandalariObjects.Fortress, UNIT_O00V_DAZAR_ALOR_CREEP };
      var trollHeroes = new List<int> { UNIT_ORKN_CHIEFTAIN_OF_THE_DARKSPEAR_TRIBE_ORCISH_HORDE, UNIT_MD25_DARKSPEAR_CHAMPION_TAUREN_TRIBES, ZandalariObjects.Rastakhan, ZandalariObjects.Zul, Objects084.Hakkar };
      AiApi.RegisterHeadquarters(ZandalariFaction.FactionName, trollHqs);
      AiApi.RegisterHeadquarters(ZandalariFaction.ZandalariName, trollHqs);
      AiApi.RegisterHeadquarters(ZandalariFaction.EmpireName, trollHqs);
      AiApi.RegisterHeroes(ZandalariFaction.FactionName, trollHeroes);
      AiApi.RegisterHeroes(ZandalariFaction.ZandalariName, trollHeroes);
      AiApi.RegisterHeroes(ZandalariFaction.EmpireName, trollHeroes);
      AiApi.RegisterHeroes("Tauren Tribes", new List<int>
        { UNIT_OCBH_CHIEFTAIN_OF_THE_BLOODHOOF_TAUREN_TRIBES, UNIT_OREX_BEASTMASTER_TAUREN_TRIBES,
          Objects084.MokMorokk, UNIT_TP83_GRIMTOTEM_MATRIARCH_TAUREN_TRIBES });
      // 0.84.0: the naga of Nazjatar -- their temples (indestructible) and heroes
      AiApi.RegisterHeadquarters(NazjatarFaction.FactionName, new[] { NazjatarObjects.TempleOfAzshara,
        NazjatarObjects.PillarOfWaves, NazjatarObjects.MonumentOfCurrents, NazjatarObjects.TempleOfTides });
      AiApi.RegisterHeroes(NazjatarFaction.FactionName, new List<int>
        { NazjatarObjects.LadyNazjar, NazjatarObjects.Azshara, NazjatarObjects.Atoph });
      // 0.85.0: the Defias (no buildings: recruits by code), the Centaur Khans (Great Centaur Tents)
      AiApi.RegisterHeroes(DefiasFaction.FactionName, new List<int> { DefiasObjects.Ratsbon, DefiasObjects.Clessington });
      AiApi.RegisterHeadquarters(CentaurFaction.FactionName, new[] { CentaurObjects.GreatTent });
      AiApi.RegisterHeroes(CentaurFaction.FactionName, new List<int> { CentaurObjects.LehPrah, CentaurObjects.Ablinh,
        CentaurObjects.Hratha, CentaurObjects.Kammah, CentaurObjects.Shodo });
      // 0.86.0: the Dark Iron (Ironforge's tree as copies; Dagran is WL's legend) and the Furbolgs (lodge + Nafien)
      // 0.87.0: the Throne of Thaurissan is their HQ, the Shrine of Ursoc the Furbolgs' (inside their dens)
      AiApi.RegisterHeadquarters(DarkIronFaction.FactionName, new[] { DarkIronObjects.ThroneOfThaurissan,
        UNIT_H01O_SHADOWFORGE_CITY_IRONFORGE_OTHER });
      AiApi.RegisterHeroFamily(UNIT_HLGR_GRAND_MARSHAL_SCARLET, FourCC("HZg0"), FourCC("HZg1"), FourCC("HZg2"));
      AiApi.RegisterHeroFamily(UNIT_H09M_THE_NAARU_DRAENEI, Objects084.DarkenedNaaru); // 0.84.0 (N66)
      AiApi.RegisterHeroFamily(UNIT_H08G_GRAND_CRUSADER_SCARLET, Objects084.Balnazzar); // 0.84.0 (N62)
      AiApi.RegisterHeroes(DarkIronFaction.FactionName, new List<int> { UNIT_H03G_EMPEROR_OF_BLACKROCK_IRONFORGE,
        DarkIronObjects.Argelmach, DarkIronObjects.Darkvire });
      AiApi.RegisterHeadquarters(FurbolgFaction.FactionName, new[] { FurbolgObjects.Shrine });
      AiApi.RegisterHeroes(FurbolgFaction.FactionName, new List<int> { FurbolgObjects.Nafien });
      AiApi.RegisterHeadquarters(EbonBladeFaction.FactionName, new[] { EbonBladeFallback.Acherus });
      AiApi.RegisterHeroes(EbonBladeFaction.FactionName, new List<int>(EbonBladeFallback.Heroes));
      AiApi.RegisterHeroOnlyFaction(EbonBladeFaction.FactionName);
      AiApi.RegisterNonArmyUnitType(Objects088.AcherusFlying);
      // 0.83.0 (N13): Ethereals HQ (Aeris Nexus), heroes, and non-army Crystal Trader caravans
      AiApi.RegisterHeadquarters(EtherealFaction.FactionName, new[] { EtherealObjects.AerisNexus });
      AiApi.RegisterHeroes(EtherealFaction.FactionName, new List<int> { EtherealObjects.Haramad, EtherealObjects.Ameer });
      AiApi.RegisterNonArmyUnitType(EtherealObjects.CrystalTrader);
      // 0.83.0 (N18/N27): Satyrnaar recall anchor for Legion & Black Empire
      AiApi.AddHeadquarters("Legion", Objects0830.Satyrnaar);
      AiApi.AddHeadquarters("Black Empire", Objects0830.Satyrnaar);
      // 0.84.0 (N61): Satyrs of Satyrnaar HQ & heroes (Xavius HZn0 + Dire Maul lords Alzzin & Zevrim)
      AiApi.RegisterHeadquarters(SatyrConfig.Name, new[]
        { Objects0830.Satyrnaar, Objects084.SatyrTreeOfLife, Objects084.SatyrTreeOfAges, Objects084.SatyrTreeOfEternity });
      AiApi.RegisterHeroes(SatyrConfig.Name, new List<int>
        { SatyrConfig.XaviusHero, Objects084.Alzzin, Objects084.Zevrim });
      // 0.84.0 (N63/N64): Skywall without Ragnaros (U02K); marching Fireland Ragnaros (N00D) stays out of bot army
      AiApi.RegisterHeroes("Skywall", new List<int>
        { UNIT_E023_GRAND_VIZIER_SKYWALL, UNIT_U01S_WINDLORD_SKYWALL, UNIT_UELN_THE_TIDEHUNTER_SKYWALL });
      AiApi.RegisterNonArmyUnitType(UNIT_N00D_PRIMARY_FIRELORD_CREEP);
      // 0.84.0 (N70/N71): Fel Horde gets Warbringer O'mrogg (OZa2), Legion gains Magtheridon (Nmag), Scourge gets early Thassarian (UZe1)
      AiApi.RegisterHeroes("Fel Horde", new List<int>
        { UNIT_N03D_WARCHIEF_OF_THE_FEL_HORDE_FEL, UNIT_NBBC_WARCHIEF_OF_THE_BLACKROCK_CLAN_FEL,
          Objects084.WarbringerOmrogg, UNIT_U02D_DEATH_KNIGHT_LORD_FEL_HORDE });
      AiApi.RegisterHeroes("Legion", new List<int>
        { UNIT_U00L_ENVOY_OF_ARCHIMONDE_LEGION, UNIT_UMAL_THE_CUNNING_LEGION, UNIT_UTIC_THE_DARKENER_LEGION,
          UNIT_NMAG_LORD_OF_OUTLAND_FEL, SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN });
      AiApi.RegisterNonArmyUnitType(Objects084.ArgusKiljaeden);
      AiApi.RegisterHeroes("Scourge", new List<int>
        { UNIT_UEAR_CHAMPION_OF_THE_SCOURGE_SCOURGE, UNIT_UKTL_ARCHLICH_OF_THE_SCOURGE_SCOURGE_LICH,
          UNIT_UANB_KING_OF_AZJOL_NERUB_SCOURGE, UNIT_U00A_SCOURGE_COMMANDER_SCOURGE, MarrowgarEvent.MarrowgarId });
      // 0.88.0 / 0.88.1: renamed display names mirror their base faction's bot tables cleanly without fork strings in Ai/
      AiApi.AliasFaction("Corrupted Crusade", "Scarlet Crusade");
      AiApi.AliasFaction("Theramore", "Dalaran");
      AiApi.AliasFaction(ZandalariFaction.ZandalariName, ZandalariFaction.FactionName);
      // 0.83.0 (N41): Legion Stronghold CP on Argus
      AiApi.AddArgusNode(DungeonObjects.LegionStronghold);
      // 0.86.0 (N86a): The Nexus CP (Northrend)
      AiApi.AddNorthernNode(DungeonObjects.TheNexus);
      // 0.87.0 (N19/N20/N48/N8): Half-Demon Maiev family, Scourge Flying Citadels HQ+non-army, Archaedas Ironforge hero, Iso'rath non-army
      AiApi.RegisterHeroFamily(UNIT_EWRD_LEADER_OF_THE_WATCHERS_SENTINELS, ChainedIllidanEvent.HalfDemonMaievId);
      AiApi.AddHeadquarters("Scourge", ScourgeFlyingCitadels.CitadelTypeId);
      AiApi.RegisterNonArmyUnitType(ScourgeFlyingCitadels.CitadelTypeId);
      AiApi.RegisterNonArmyUnitType(MawOfMadness.IsorathId);
      AiApi.RegisterHeroes("Ironforge", new List<int>
      {
        UNIT_HMBR_HIGH_THANE_OF_THE_BRONZEBEARDS_IRONFORGE,
        UNIT_H00S_KING_OF_KHAZ_MODAN_IRONFORGE,
        UNIT_H028_THANE_OF_AERIE_PEAK_IRONFORGE,
        UNIT_H03G_EMPEROR_OF_BLACKROCK_IRONFORGE,
        ArchaedasEvent.ArchaedasId
      });
      AiApi.RegisterHeroes(DragonmawFaction.FactionName, new List<int> { DragonmawObjects.Nekrosh, DragonmawObjects.Zuluhed });
      AiApi.RegisterHeroes(KezanEnterpriseConfig.Name, new List<int>
        { KezanEnterpriseObjects.Gallywix, KezanEnterpriseObjects.Gazlowe, KezanEnterpriseObjects.Noggenfogger });
      AiApi.RegisterHeadquarters(KezanEnterpriseConfig.Name, new[]
        { KezanEnterpriseObjects.GreatHall, KezanEnterpriseObjects.Stronghold, KezanEnterpriseObjects.Fortress });
      AiApi.RegisterHeroFamily(UNIT_OTHR_WARCHIEF_OF_THE_HORDE_ORCISH_HORDE, Objects084.NeeruFireblade);
      AiApi.RegisterHeroes("Orcish Horde", new List<int>
        { UNIT_OTHR_WARCHIEF_OF_THE_HORDE_ORCISH_HORDE, Objects084.NeeruFireblade,
          UNIT_OGRH_CHIEFTAIN_OF_THE_WARSONG_CLAN_ORCISH_HORDE,
          Objects084.OrcGazlowe, UNIT_O06L_WARLORD_OF_THE_WARSONG_CLAN_ORCISH_HORDE });
      AiApi.RegisterNonArmyUnitType(Objects084.RatchetTradeZeppelin);
      // 0.63: the Ashtongue -- Akama, and Xi'ri once Karabor is restored (Ishanah is placed by code, never trained)
      AiApi.RegisterHeroes(AshtongueConfig.Name, new List<int> { UNIT_NAKA_ELDER_SAGE_ILLIDARI, AshtongueObjects.Xiri });
      AiApi.RegisterHeroes(AshtongueConfig.FinalName, new List<int> { UNIT_NAKA_ELDER_SAGE_ILLIDARI, AshtongueObjects.Xiri });
      // 0.89.5: reserve all hidden SlotPool slots + the lobby "NPC Events" slot (P22) so no bot runs on them uninvited
      for (var i = 0; i < SplitFaction.FreeSlotOrder.Length; i++)
      {
        AiApi.ReserveSlot(SplitFaction.FreeSlotOrder[i]);
      }

      AiApi.ReserveSlot(EventSlot.SlotPid);

      // 0.54 / 0.55: the Forsaken (Quel'thalas' betrayal) -- Sylvanas first, then the 24p tree's apothecaries
      // 0.82.0 (N14): Vengeance Landing & Undercity are their HQs
      AiApi.RegisterHeadquarters(ForsakenConfig.Name, new[] { Objects0820.VengeanceLanding, ForsakenObjects.Undercity });
      AiApi.RegisterHeroFamily(ForsakenConfig.SylvanasBanshee, ForsakenConfig.SylvanasDarkRanger, ForsakenConfig.SylvanasQueen);
      AiApi.RegisterHeroes(ForsakenConfig.Name, new List<int>
        { ForsakenConfig.SylvanasBanshee, ForsakenConfig.SylvanasDarkRanger, ForsakenConfig.SylvanasQueen,
          SlObjects.UNIT_UZA8_VARIMATHRAS_FORSAKEN, ForsakenObjects.MasterApothecary, ForsakenObjects.GrandApothecary });
      // 0.53: no ExcludeFromBotPicks("Sunfury") any more -- Sunfury left the Illidari pick ([SL] in
      // Setup/FactionChoiceDialogSetup.cs) and became Quel'thalas' fallback.
    }
  }
}
