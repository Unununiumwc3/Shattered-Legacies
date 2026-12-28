using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.Shared.UnitTraits;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt
{
  // 0.89.0: Old Gods Whisper & Vessel.
  // - Corruption stages 1..3 (G32). Contracts completed while corrupted feed C'Thun & N'Zoth via Plan B (X9):
  //   Awakened rank I..X in hero name + HP/damage script scaling (MaxHeroLevel stays 20!).
  // - Vessel window (20/40/60 s, 90 s at rank 10): adds Brann to InfiniteInfluence.ExtraVessels + shares vision with Old Gods.
  // - Purification at Sunwell, Moonglade, or Stormwind (4 + 2*count Favor, 15 s channel).
  internal static class OldGodsWhisper
  {
    internal const int MaxStage = 3;
    internal const int MaxAwakenRank = 10;

    internal static int PurificationsDone;
    internal static int CthunProgressThirds; // 3 thirds = +1 Awakened rank (max 10)
    internal static int NzothProgressThirds;
    internal static bool VesselActive;
    private static float _vesselEndsAt;
    private static List<Npc> _purifiers = new();
    private static AiRepeat _tickTask;

    private static string[] _roman = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };

    internal static void Setup()
    {
      if (_tickTask != null || !AdventurerState.IsHuman)
      {
        return;
      }

      AdventurerConfig.EnsureIds();
      SpawnPurifier("n4", "Caelwyn Dawnsong", 18496f, 21648f);
      SpawnPurifier("n5", "Keeper Remulos", -13792f, 11808f);
      SpawnPurifier("n6", "High Priestess Laurena", 10048f, -9984f);
      _tickTask = AiApi.Every("brann whispers", 1f, Tick);
    }

    internal static void Stop()
    {
      EndVessel();
      for (var i = 0; i < _purifiers.Count; i++)
      {
        NpcManager.Remove(_purifiers[i]);
      }

      _purifiers.Clear();
      _tickTask?.Stop();
      _tickTask = null;
    }

    // Pure awakening factor formula (B 16.5): 1 + 0.06*n + 0.0065*n*n
    internal static float PowerFactorPure(int rank)
    {
      var n = rank < 0 ? 0 : (rank > MaxAwakenRank ? MaxAwakenRank : rank);
      return 1f + 0.06f * n + 0.0065f * n * n;
    }

    internal static int VesselDurationPure(int stage, int maxRank)
    {
      if (maxRank >= MaxAwakenRank) return 90;
      if (stage >= 3) return 60;
      if (stage == 2) return 40;
      return stage == 1 ? 20 : 0;
    }

    internal static void OnKill(player oldGodPlayer)
    {
      if (AdventurerState.Standing == AdventurerState.StandingUndead)
      {
        return;
      }

      if (AdventurerState.Corruption < MaxStage)
      {
        AdventurerState.Corruption++;
      }

      var s = AdventurerState.Corruption;
      Tell.PlayKey(AdventurerState.Owner, "hunt.og." + I2S(s));
      Tell.NoteBrann("Black Water corruption: Stage " + I2S(s) + " of 3. Seek purification at the Sunwell, Moonglade, or Stormwind.");
      Tell.Note(oldGodPlayer, "Brann Bronzebeard carries the Whisper (Stage " + I2S(s) + " of 3).");
    }

    // Called from ContractEngine on contract completion
    internal static void OnContractCompleted(string clientName)
    {
      var stage = AdventurerState.Corruption;
      if (stage <= 0)
      {
        return;
      }

      // Stage 1/2/3 -> 1/3, 2/3, 3/3 rank for C'Thun and N'Zoth
      CthunProgressThirds += stage;
      NzothProgressThirds += stage;
      var cRank = CthunProgressThirds / 3;
      if (cRank > MaxAwakenRank) cRank = MaxAwakenRank;
      var nRank = NzothProgressThirds / 3;
      if (nRank > MaxAwakenRank) nRank = MaxAwakenRank;

      ApplyGodRank(UNIT_U00R_OLD_GOD_CTHUN, "C'Thun", cRank, 125);
      ApplyGodRank(UNIT_U01Z_OLD_GOD_NZOTH, "N'Zoth", nRank, 75);

      var dur = VesselDurationPure(stage, cRank > nRank ? cRank : nRank);
      StartVessel(dur, clientName);
      Tell.NoteBrann("The work is done. Behind your eyes, something is pleased.");
    }

    private static void ApplyGodRank(int unitTypeId, string baseName, int rank, int hpPerRank)
    {
      if (rank <= 0)
      {
        return;
      }

      // only what this rank adds to the one before (0.89.0 paid the whole step again with every contract)
      var before = _givenRank.TryGetValue(unitTypeId, out var r0) ? r0 : 0;
      if (rank <= before)
      {
        return;
      }

      var factor = PowerFactorPure(rank);
      var step = factor / PowerFactorPure(before);
      var found = false;
      var g = CreateGroup();
      for (var i = 0; i < 24; i++)
      {
        GroupEnumUnitsOfPlayer(g, Player(i), null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetUnitTypeId(u) == unitTypeId && AdventurerUtil.IsAlive(u))
          {
            BlzSetHeroProperName(u, baseName + ", Awakened " + _roman[rank]);
            found = true;
            BlzSetUnitMaxHP(u, BlzGetUnitMaxHP(u) + hpPerRank * (rank - before));
            var dmg = R2I(BlzGetUnitBaseDamage(u, 0) * step);
            BlzSetUnitBaseDamage(u, dmg, 0);
            Tell.Note(GetOwningPlayer(u), baseName + " Awakened " + _roman[rank] + " (power x" + R2S(factor) + ").");
          }
        }
      }

      DestroyGroup(g);
      if (found)
      {
        _givenRank[unitTypeId] = rank; // not in the game yet, or dead now: he gets it at the next contract
      }
    }

    private static Dictionary<int, int> _givenRank = new();

    private static void StartVessel(int seconds, string clientName)
    {
      var hero = AdventurerState.Hero;
      if (!AdventurerUtil.IsAlive(hero) || seconds <= 0)
      {
        return;
      }

      VesselActive = true;
      _vesselEndsAt = AdventurerState.Clock + seconds;
      if (!InfiniteInfluence.ExtraVessels.Contains(hero))
      {
        InfiniteInfluence.ExtraVessels.Add(hero);
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        var fac = p.GetPlayerData().Faction?.Name ?? "";
        if (HuntDirector.ClassifyFaction(fac) == HuntDirector.HunterOldGods)
        {
          UnitShareVision(hero, p, true);
          Tell.Note(p, "The dwarf finished work for " + clientName + ". You see through his eyes for " + I2S(seconds) + " seconds.");
        }
      }
    }

    private static void EndVessel()
    {
      if (!VesselActive)
      {
        return;
      }

      VesselActive = false;
      var hero = AdventurerState.Hero;
      if (hero != null)
      {
        InfiniteInfluence.ExtraVessels.Remove(hero);
        for (var i = 0; i < 24; i++)
        {
          UnitShareVision(hero, Player(i), false);
        }
      }
    }

    private static void Tick()
    {
      if (VesselActive && AdventurerState.Clock >= _vesselEndsAt)
      {
        EndVessel();
      }
    }

    private static void SpawnPurifier(string id, string name, float x, float y)
    {
      var npc = NpcManager.Spawn(id, name, AdventurerConfig.PurifierUnitId, x, y, "", false, null, () => TryPurify(name));
      if (npc != null)
      {
        npc.Hint = "Washes the whispers of the Black Water off Brann (4 Favor, 2 more each time).";
        _purifiers.Add(npc);
      }
    }

    internal static bool TryPurify(string npcName)
    {
      if (AdventurerState.Corruption <= 0 || AdventurerState.Standing == AdventurerState.StandingUndead)
      {
        return false;
      }

      var cost = 4 + PurificationsDone * 2;
      if (!Favor.Pay(cost, "Purification (" + npcName + ")"))
      {
        return false;
      }

      PurificationsDone++;
      AdventurerState.Corruption = 0;
      EndVessel();
      Tell.PlayKey(AdventurerState.Owner, "hunt.og.clean");
      Tell.NoteBrann("Purification complete! The Black Water whispers are gone.");
      return true;
    }

    internal static void ResetForTest()
    {
      Stop();
      PurificationsDone = 0;
      _givenRank.Clear();
      CthunProgressThirds = 0;
      NzothProgressThirds = 0;
      AdventurerState.Corruption = 0;
    }
  }
}
