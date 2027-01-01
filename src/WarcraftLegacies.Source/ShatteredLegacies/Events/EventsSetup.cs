using MacroTools.Factions;
using MacroTools.Spells;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.Shared.Spells;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.0: events and additions that belong to no single fallback (agreed 2026-11-27): Theramore and Jaina, Kalecgos,
  // the creep bosses, the elite choices, the Kalimdor <-> Northrend crossing, the quilboar plague. The objects:
  // tools/shattered-legacies/content/content_088.py (Objects088.g.cs).
  internal static class EventsSetup
  {
    internal static void Setup()
    {
      // 0.89.5: h0CO Mammoth Wrangler (Tauren Tribes) uses TP07 Crippling Shout (was only registered in unused FrostwolfSpells)
      if (!SpellRegistry.TryGetSpellByAbilityId(ABILITY_TP07_CRIPPLING_SHOUT_FROSTWOLF, out _))
      {
        SpellRegistry.Register(new MassAnySpell(ABILITY_TP07_CRIPPLING_SHOUT_FROSTWOLF)
        {
          Radius = 700,
          DummyAbilityId = ABILITY_TP08_CRIPPLE_DUMMY,
          DummyAbilityOrderId = ORDER_CRIPPLE,
          SpecialEffect = @"abilities\spells\nightelf\battleroar\roarcaster.mdx",
          CastFilter = CastFilters.IsTargetEnemyAndAliveUnits,
          TargetType = SpellTargetType.None
        });
      }

      EliteChoices.Setup();
      TheramoreJaina.Setup();
      BossDrops.Setup();
      KalimdorCrossing.Setup();
      QuilboarPlague.Setup();
      GarithosCampaign.Setup();
      GreatAlliance.Setup(); // 0.80.4 (TODO C1): the Great Alliance from the start, on both of Lordaeron's paths
      Timelines.Factions.Furbolg.NafienSpells.Setup();
      PortalToOrgrimmar.Setup(); // 0.81.3: Dragonmaw Port <-> Orgrimmar (replaces the Old Gods rift)
      TeamVictory.Setup(); // 0.81.4 (C10): the first team with 11 members wins, softly
      SatyrnaarEvent.Setup(); // 0.83.0 (N18/N27): Satyrnaar stronghold in Ashenvale (Legion / Black Empire after Legion fallback)
      RecallCapitalsEvent.Setup(); // 0.83.0 (N36): Atal'Dazar (Zuldazar) & Kaja'mite Works (Kezan) recall capitals
      Timelines.Factions.Furbolg.GrizzlemawEvent.Setup(); // 0.83.0 (N37): Northrend Great Stump & Snow Furbolgs
      BloodOfMannorothEvent.Setup(); // 0.83.0 (N21): Fel Horde Fountain of Blood (+4 dmg & 3m Mannoroth revival)
      DiplomaticAccords.Setup(); // 0.83.0 (N22): Kaldorei Accord & The Horde (Sunfury-only; bots always vote)
      BlackrockEncampmentEvent.Setup(); // 0.83.0 (N23): Alterac Blackrock Encampment capturable after Legion holds it
      UlduarRaceEvent.Setup(); // 0.83.0 (N24): Halls of Ulduar race (Ironforge vs Ahn'Qiraj)
      VoidSunwellEvent.Setup(); // 0.83.0 (N25): Black Empire Void Well & Ren'dorei
      SonsOfLotharEvent.Setup(); // 0.83.0 (N26): Lordaeron Hellfire Peninsula -> Turalyon
      GrimBatolDragonsEvent.Setup(); // 0.83.0 (N29): Grim Batol Red Dragons (capturable after Twilight holds it once)
      UtgardeCaptureEvent.Setup(); // 0.83.0 (N33): Utgarde Keep capturable + Vrykul limits for capturer
      BroodmotherQuest.Setup(); // 0.84.0 (N60): neutral Stonetalon quest awarding the Broodmother wagon
      FirelandInvasionEvent.Setup(); // 0.84.0 (N64): Old Gods Fireland Invasion + uncontrollable marching Ragnaros
      ConsortiumContractEvent.Setup(); // 0.84.0 (N65): Aeris Trading Post, Void Rift Dimensius boss & Consortium's Contract
      ChainedMagtheridonEvent.Setup(); // 0.84.0 (N70) / 0.89.2: Chained Magtheridon at Hellfire Citadel (Legion unchain quest)
      ChainedIllidanEvent.Setup();     // 0.85.5: chained Illidan south of the Black Temple's CP when the temple falls
      ScarabWallBotGoal.Setup();       // 0.86.0 (N80): AQ bot attacks Neutral Hostile Scarab Wall h02U until it dies
      LegionStrongholdQuest.Setup();   // 0.86.1 (N52): early Argus quest awarding 20g Legion Stronghold CP nZvt
      DesperationAlliance.Setup();     // 0.86.1 (N55): "The Grand Alliance" merge when 2+ initial North/South fall
      CrownOfTheTriumvirateEvent.Setup(); // 0.86.1 (N56): global 3-relic Crown of the Triumvirate hunt (L'ura, Archimonde, Velen)
      ScourgeFlyingCitadels.Setup();      // 0.87.0 (N20): Naxxramas / Naxxanar / Kolramas after Dalaran + Lordaeron fallbacks
      AvatarOfSargerasEvent.Setup();      // 0.87.0 (N30): 4-boss tracker, 50-min Deathwing fallback, Avatar of Sargeras quest
      ArchaedasEvent.Setup();             // 0.87.0 (N48): Ironforge Discs of Norgannon shrine & Archaedas hero unlock
      ArchaedasSpells.Setup();            // 0.87.0 (N48): Archaedas Q/W/R/Z spell handlers
      MarrowgarEvent.Setup();             // 0.88.3: Scourge quest unlocking Lord Marrowgar (UZaa)
      MarrowgarSpells.Setup();            // 0.88.3: Lord Marrowgar Q/W/E spell handlers
      DemonGates.Setup();                 // 0.88.3 (N93): the Fel Horde's three gates wake and grow by quest, for free
      WailingCavernsEvent.Setup();        // 0.88.0 / 0.88.1: Wailing Caverns cave seal, Mutanus, Naralex & Orc quests
      SouthernHivesQuest.Setup();         // 0.88.1: Ahn'Qiraj quest for Hive'Regal & Hive'Zora
      ArchimondeRecallEvent.Setup();      // 0.89.2 (N89): Archimonde emergency recall (human & bot) + Legion Stronghold recall
      FalricMarwynEvent.Setup();          // 0.89.2: Call the Captains (Falric & Marwyn) + Lich King Lords of Reflection
      Timelines.Factions.EbonBlade.ScourgeEbonBladeQuest.Setup(); // 0.84.0 (N71): Early Acherus + Thassarian for Scourge
      Timelines.Factions.Quelthalas.SunfuryKiljaedenGuard.Setup(); // 0.84.0 (N73): Sunfury Kil'jaeden only while unconquered
      Timelines.Core.TemptationManager.Setup(); // 0.84.0 (N67/N68/N69): Legion temptation slot, Horde chain & Forsaken coup
      AiApi.RegisterHeroFamily(Objects088.KalecgosHuman, Objects088.KalecgosDragon); // one hero in two forms
      AiApi.RegisterHeroFamily(Objects088.KalecgosHuman, FourCC("HZq5"));
      AiApi.RegisterHeroFamily(UNIT_HANT_GRAND_MAGUS_OF_THE_KIRIN_TOR_DALARAN, FourCC("HZq2"));
      AiApi.RegisterHeroFamily(UNIT_HAAH_THE_FALLEN_GUARDIAN_DALARAN, FourCC("HZq3"));
      AiApi.RegisterHeroFamily(UNIT_H09N_MATRIARCH_OF_TIRISFAL_DALARAN, FourCC("HZq4"));
      var t = CreateTimer();
      TimerStart(t, 1f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("the nexus", () =>
        {
          if (FactionManager.TryGetFactionByName("Dalaran", out var dalaran))
          {
            dalaran.AddQuest(new QuestTheNexus(AllLegends.Dalaran.Jaina));
          }
        });
        AiApi.Safe("archimonde level 12", () =>
        {
          var archi = AllLegends.Legion?.Archimonde;
          if (archi == null)
          {
            return;
          }

          archi.StartingXp = 15400; // 0.88.0: level 12 under war3mapMisc.txt (400 + 200*L table)
          archi.ChangedOwner += args =>
          {
            var u = args.Legend.Unit;
            if (u != null && GetPlayerId(GetOwningPlayer(u)) < 24 && GetHeroLevel(u) < 12)
            {
              SetHeroLevel(u, 12, false);
              AiApi.LogPin("Archimonde summoned at level 12");
            }
          };
        });
      });
    }
  }
}
