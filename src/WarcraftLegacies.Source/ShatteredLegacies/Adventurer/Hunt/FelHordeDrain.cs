using System.Collections.Generic;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt
{
  // 0.89.0: Fel Horde Soul Drain.
  // Strips 1 level from Brann (never below level 5, max 4 times per game), preserves/restores skills,
  // and splits that level's XP (level * 200) equally across all living Fel Horde heroes under level 20.
  internal static class FelHordeDrain
  {
    internal const int MinBrannLevel = 5;
    internal const int MaxDrainsPerGame = 4;

    internal static int DrainsDone;

    // Pure calculation for headless tests (G31)
    internal static int ComputeDrainedXpPure(int brannLevel, int drainsDone, out bool drained)
    {
      if (brannLevel <= MinBrannLevel || drainsDone >= MaxDrainsPerGame)
      {
        drained = false;
        return 0;
      }

      drained = true;
      return brannLevel * 200;
    }

    internal static void OnKill(unit hero, player felHorde)
    {
      if (hero == null || felHorde == null)
      {
        return;
      }

      var lvl = GetHeroLevel(hero);
      var xp = ComputeDrainedXpPure(lvl, DrainsDone, out var ok);
      if (!ok)
      {
        return;
      }

      DrainsDone++;
      // T7: remember skill levels before stripping 1 level (Relic Savant is automatic, not a learned button)
      var qLvl = GetUnitAbilityLevel(hero, AdventurerConfig.BlunderbussId);
      var wLvl = GetUnitAbilityLevel(hero, AdventurerConfig.FlashPowderAbilId);
      var eLvl = GetUnitAbilityLevel(hero, AdventurerConfig.SteelTrapAbilId);
      var rLvl = GetUnitAbilityLevel(hero, AdventurerConfig.AirStrikeAbilId);

      UnitStripHeroLevel(hero, 1);

      // One level costs one skill point. The engine may take more skills than that: whatever points are free now go back into
      // the skills he had, the ultimate last.
      Relearn(hero, AdventurerConfig.BlunderbussId, qLvl);
      Relearn(hero, AdventurerConfig.FlashPowderAbilId, wLvl);
      Relearn(hero, AdventurerConfig.SteelTrapAbilId, eLvl);
      Relearn(hero, AdventurerConfig.AirStrikeAbilId, rLvl);

      var heroes = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, felHorde, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (IsUnitType(u, UNIT_TYPE_HERO) && AdventurerUtil.IsAlive(u) && GetHeroLevel(u) < 20)
        {
          heroes.Add(u);
        }
      }

      DestroyGroup(g);

      if (heroes.Count > 0)
      {
        var share = xp / heroes.Count;
        for (var i = 0; i < heroes.Count; i++)
        {
          AddHeroXP(heroes[i], share, true);
        }

        Tell.Note(felHorde, "Soul Drain: Brann lost 1 level (" + I2S(share) + " XP granted to " + I2S(heroes.Count) + " hero(es)).");
      }

      Tell.NoteBrann("Fel Horde Soul Drain! Lost 1 level (" + I2S(DrainsDone) + " of " + I2S(MaxDrainsPerGame)
                     + " at most).");
    }

    private static void Relearn(unit hero, int abil, int level)
    {
      for (var i = GetUnitAbilityLevel(hero, abil); i < level && GetHeroSkillPoints(hero) > 0; i++)
      {
        SelectHeroSkill(hero, abil);
      }
    }

    internal static void ResetForTest()
    {
      DrainsDone = 0;
    }
  }
}
