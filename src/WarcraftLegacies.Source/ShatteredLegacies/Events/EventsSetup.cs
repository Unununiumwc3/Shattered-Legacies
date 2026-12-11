using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  // 0.88.0: events and additions that belong to no single fallback (agreed 2026-11-27): Theramore and Jaina, Kalecgos,
  // the creep bosses, the elite choices, the Kalimdor <-> Northrend crossing, the quilboar plague. The objects:
  // tools/shattered-legacies/content/content_088.py (Objects088.g.cs).
  internal static class EventsSetup
  {
    internal static void Setup()
    {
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
      });
    }
  }
}
