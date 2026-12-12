using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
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
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Harpy;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.DarkIron;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Furbolg;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals;

namespace WarcraftLegacies.Source.ShatteredLegacies.Bot
{
  // Everything Shattered Legacies hands to the bot -- only through AiApi (was part of ShatteredLegaciesSetup).
  internal static class SlBotSetup
  {
    internal static void Setup()
    {
      AiApi.SetMapTitle("Shattered Legacies"); // -version (0.52; was a fixed text in the bot)
      AiApi.SetLogFolder("ShatteredLegacies"); // 0.91.0: dumps / heartbeat / checkpoint in CustomMapData\ShatteredLegacies
      // Production data of the fork's buildings (generated, tools/shattered-legacies/ai/gen_ai_data.py) and the Kezan
      // Enterprise's heroes -- Gallywix first. 0.58: the Enterprise is a faction of its own with the 24p goblin tree
      // (KezanEnterpriseObjects); Katherine comes along by the fallback.
      AiApi.AddProductionData(SlAiData.Trains, SlAiData.AltarHeroes, SlAiData.Requires, SlAiData.HeroSkills);
      AiApi.AddBuildData(SlBuildData.Menus, SlBuildData.Products, SlBuildData.Upgrades, SlBuildData.Required, SlBuildData.HalfWidth);
      AiApi.AddSpellData(SlAiSpells.Id, SlAiSpells.Kind, SlAiSpells.Who, SlAiSpells.Min, SlAiSpells.Radius, SlAiSpells.Flags,
        SlAiSpells.Order, SlAiSpells.CarrierType, SlAiSpells.CarrierRow); // 0.70.0: fork Channel spells (gen_spells.py)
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
      AiApi.RegisterHeadquarters(ZandalariFaction.FactionName, new[] { ZandalariObjects.GreatHall,
        ZandalariObjects.Stronghold, ZandalariObjects.Fortress, UNIT_O00V_DAZAR_ALOR_CREEP });
      AiApi.RegisterHeroes(ZandalariFaction.FactionName, new List<int> { ZandalariObjects.Rastakhan, ZandalariObjects.Zul });
      // 0.84.0: the naga of Nazjatar -- their temples (indestructible) and heroes
      AiApi.RegisterHeadquarters(NazjatarFaction.FactionName, new[] { NazjatarObjects.TempleOfAzshara,
        NazjatarObjects.PillarOfWaves, NazjatarObjects.MonumentOfCurrents, NazjatarObjects.TempleOfTides });
      AiApi.RegisterHeroes(NazjatarFaction.FactionName, new List<int>
        { NazjatarObjects.LadyNazjar, NazjatarObjects.Azshara, NazjatarObjects.Atoph });
      // 0.85.0: the Defias (no buildings: recruits by code), the Centaur Khans (Great Centaur Tents), the Harpies (the Roost)
      AiApi.RegisterHeroes(DefiasFaction.FactionName, new List<int> { DefiasObjects.Ratsbon, DefiasObjects.Clessington });
      AiApi.RegisterHeadquarters(CentaurFaction.FactionName, new[] { CentaurObjects.GreatTent });
      AiApi.RegisterHeroes(CentaurFaction.FactionName, new List<int> { CentaurObjects.LehPrah, CentaurObjects.Ablinh,
        CentaurObjects.Hratha, CentaurObjects.Kammah, CentaurObjects.Shodo });
      AiApi.RegisterHeadquarters(HarpyFaction.FactionName, new[] { HarpyObjects.Roost });
      AiApi.RegisterHeroes(HarpyFaction.FactionName, new List<int>
        { HarpyObjects.Serena, HarpyObjects.Hatelash, HarpyObjects.Rathtalon, HarpyObjects.Shelda });
      // 0.86.0: the Dark Iron (Ironforge's tree as copies; Dagran is WL's legend) and the Furbolgs (lodge + Nafien)
      // 0.87.0: the Throne of Thaurissan is their HQ, the Shrine of Ursoc the Furbolgs' (inside their dens)
      AiApi.RegisterHeadquarters(DarkIronFaction.FactionName, new[] { DarkIronObjects.ThroneOfThaurissan,
        UNIT_H01O_SHADOWFORGE_CITY_IRONFORGE_OTHER });
      AiApi.RegisterHeroFamily(UNIT_HLGR_GRAND_MARSHAL_SCARLET, FourCC("HZg0"), FourCC("HZg1"), FourCC("HZg2"));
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
      // 0.83.0 (N41): Legion Stronghold CP on Argus
      AiApi.AddArgusNode(DungeonObjects.LegionStronghold);
      AiApi.RegisterHeroes(DragonmawFaction.FactionName, new List<int> { DragonmawObjects.Nekrosh, DragonmawObjects.Zuluhed });
      AiApi.RegisterHeroes(KezanEnterpriseConfig.Name, new List<int>
        { KezanEnterpriseObjects.Gallywix, KezanEnterpriseObjects.Gazlowe, KezanEnterpriseObjects.Noggenfogger });
      // 0.63: the Ashtongue -- Akama, and Xi'ri once Karabor is restored (Ishanah is placed by code, never trained)
      AiApi.RegisterHeroes(AshtongueConfig.Name, new List<int> { UNIT_NAKA_ELDER_SAGE_ILLIDARI, AshtongueObjects.Xiri });
      AiApi.RegisterHeroes(AshtongueConfig.FinalName, new List<int> { UNIT_NAKA_ELDER_SAGE_ILLIDARI, AshtongueObjects.Xiri });
      // 0.57.1: the free slots (computer "NPC" in the lobby) get no bot until a split hands them a faction
      for (var i = 0; i < SplitFaction.FreeSlotOrder.Length; i++)
      {
        AiApi.ReserveSlot(SplitFaction.FreeSlotOrder[i]);
      }

      // 0.54 / 0.55: the Forsaken (Quel'thalas' betrayal) -- Sylvanas first, then the 24p tree's apothecaries
      // 0.82.0 (N14): Vengeance Landing & Undercity are their HQs
      AiApi.RegisterHeadquarters(ForsakenConfig.Name, new[] { Objects0820.VengeanceLanding, ForsakenObjects.Undercity });
      AiApi.RegisterHeroFamily(ForsakenConfig.SylvanasBanshee, ForsakenConfig.SylvanasDarkRanger, ForsakenConfig.SylvanasQueen);
      AiApi.RegisterHeroes(ForsakenConfig.Name, new List<int>
        { ForsakenConfig.SylvanasBanshee, ForsakenConfig.SylvanasDarkRanger, ForsakenConfig.SylvanasQueen,
          ForsakenObjects.MasterApothecary, ForsakenObjects.GrandApothecary });
      // 0.53: no ExcludeFromBotPicks("Sunfury") any more -- Sunfury left the Illidari pick ([SL] in
      // Setup/FactionChoiceDialogSetup.cs) and became Quel'thalas' fallback.
    }
  }
}
