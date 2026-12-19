using System;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade
{
  // 0.84.0 / 0.88.0: Scourge Acherus (uZa1) and 4 Death Knight demi-heroes (uZa2..uZa5, limit 1 each).
  // - "The Lich King's Knights" requires "The Ascension" completed, OR (fallback if Arthas is permanently dead)
  //   Black Citadel (unp2) + Icecrown Citadel CP (n04R) + Turn >= 20. Grants Acherus + Thassarian (limit 1).
  // - Three war-deed quests unlock Koltira (Tyr's Hand), Thoras (Stromgarde), and Nazgrim (Orgrimmar / Warchief),
  //   each strictly capped at limit 1. If Scourge later falls into Ebon Blade, uZa1 + demi-heroes give way to the
  //   full Ebon Blade heroes (UZe1..UZe4).
  internal static class ScourgeEbonBladeQuest
  {
    private const float SpawnX = -1629f;
    private const float SpawnY = 18419f;
    private static bool _attached;
    private static bool _acherusRaised;
    private static bool _koltiraEarned;
    private static bool _thorasEarned;
    private static bool _nazgrimEarned;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("scourge ebon blade setup", Init);
      });
    }

    private static void Init()
    {
      if (_attached)
      {
        return;
      }

      if (!FactionManager.TryGetFactionByName("Scourge", out var scourge))
      {
        return;
      }

      _attached = true;
      // Lock all Scourge Acherus units at 0 until earned (fixes unlimited DK spam bug)
      scourge.SetObjectLimit(Objects0880.ScourgeAcherus, 0);
      scourge.SetObjectLimit(Objects0880.DkThassarian, 0);
      scourge.SetObjectLimit(Objects0880.DkKoltira, 0);
      scourge.SetObjectLimit(Objects0880.DkThoras, 0);
      scourge.SetObjectLimit(Objects0880.DkNazgrim, 0);

      scourge.AddQuest(new QuestLichKingsKnights());
      scourge.AddQuest(new QuestKoltira());
      scourge.AddQuest(new QuestThoras());
      scourge.AddQuest(new QuestNazgrim());
    }

    internal static void GrantScourgeAcherus(Faction scourge)
    {
      var p = scourge?.Player;
      if (p == null || _acherusRaised)
      {
        return;
      }

      _acherusRaised = true;
      scourge.SetObjectLimit(Objects0880.ScourgeAcherus, 1);
      scourge.SetObjectLimit(Objects0880.DkThassarian, 1);

      var hold = CreateUnit(p, Objects0880.ScourgeAcherus, EbonBladeFallback.AcherusX, EbonBladeFallback.AcherusY, 270f);
      SetUnitInvulnerable(hold, true);

      var thass = CreateUnit(p, Objects0880.DkThassarian, SpawnX, SpawnY, 270f);
      SetUnitVertexColor(thass, 155, 220, 255, 190);

      // Unlock any war-deed knights already earned before Acherus rose
      if (_koltiraEarned)
      {
        UnlockKnight(scourge, Objects0880.DkKoltira, "Koltira Deathweaver", SpawnX + 96f, SpawnY);
      }
      if (_thorasEarned)
      {
        UnlockKnight(scourge, Objects0880.DkThoras, "Thoras Trollbane", SpawnX - 96f, SpawnY);
      }
      if (_nazgrimEarned)
      {
        UnlockKnight(scourge, Objects0880.DkNazgrim, "Nazgrim", SpawnX, SpawnY - 96f);
      }

      RosterSwap.Announce(
        "|cff66ccffAcherus: The Ebon Hold rises above Icecrown!|r Thassarian leads the Lich King's death knights into battle.");
      AiApi.LogPin("Scourge completed The Lich King's Knights -> Scourge Acherus (uZa1) + Thassarian (uZa2)");
    }

    internal static void EarnKnight(Faction scourge, int unitType, string name, int slot)
    {
      if (slot == 1)
      {
        _koltiraEarned = true;
      }
      else if (slot == 2)
      {
        _thorasEarned = true;
      }
      else if (slot == 3)
      {
        _nazgrimEarned = true;
      }

      if (_acherusRaised)
      {
        UnlockKnight(scourge, unitType, name, SpawnX + 80f * slot, SpawnY - 64f);
      }
      else if (scourge?.Player != null)
      {
        DisplayTimedTextToPlayer(scourge.Player, 0, 0, 15f,
          "|cff66ccff" + name + "|r awaits the raising of Acherus and will join as soon as The Lich King's Knights completes.");
      }
    }

    private static void UnlockKnight(Faction scourge, int unitType, string name, float x, float y)
    {
      var p = scourge?.Player;
      if (p == null)
      {
        return;
      }

      scourge.SetObjectLimit(unitType, 1);
      CreateUnit(p, unitType, x, y, 270f);
      RosterSwap.Announce("|cff66ccff" + name + "|r has been raised into the service of Acherus!");
      AiApi.LogPin("Scourge unlocked DK demi-hero: " + name);
    }

    private static bool HoldsCp(player p, int cpType)
    {
      var cp = AiApi.SafeCp(cpType);
      return cp != null && cp.Unit != null && GetOwningPlayer(cp.Unit) == p;
    }

    private static bool StructureDestroyed(int unitType)
    {
      if (!AllPreplacedWidgets.Units.TryGetAll(unitType, out var list) || list.Count == 0)
      {
        return false;
      }

      for (var i = 0; i < list.Count; i++)
      {
        var u = list[i];
        if (GetUnitTypeId(u) != 0 && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
        {
          return false;
        }
      }

      return true;
    }

    private static bool QuestComplete(Faction fac, string title)
    {
      foreach (var q in fac.GetAllQuests())
      {
        if (q.Title == title && q.Progress == QuestProgress.Complete)
        {
          return true;
        }
      }

      return false;
    }

    private sealed class ObjectiveConditionPoll : Objective
    {
      private readonly Func<Faction, bool> _check;

      internal ObjectiveConditionPoll(string desc, Func<Faction, bool> check)
      {
        _check = check;
        SetDescription(desc);
        AiApi.Every("scourge dk quest", 3f, Tick);
      }

      private void Tick()
      {
        if (ProgressLocked || Progress == QuestProgress.Complete || EligibleFactions.Count == 0)
        {
          return;
        }

        if (_check(EligibleFactions[0]))
        {
          Progress = QuestProgress.Complete;
        }
      }
    }

    private sealed class QuestLichKingsKnights : QuestData
    {
      internal QuestLichKingsKnights() : base("The Lich King's Knights",
        "Once Arthas ascends the Frozen Throne -- or if Arthas falls for good and Icecrown reaches its full might -- "
        + "raise Acherus above Icecrown and summon Thassarian to lead the death knights.",
        @"ReplaceableTextures\CommandButtons\BTNBlackCitadel.blp")
      {
        AddObjective(new ObjectiveConditionPoll(
          "Complete The Ascension, or (if Arthas is permanently dead) hold Icecrown Citadel with a Black Citadel at Turn 20",
          fac =>
          {
            if (QuestComplete(fac, "The Ascension"))
            {
              return true;
            }

            var p = fac.Player;
            if (p == null)
            {
              return false;
            }

            var arthasGone = EbonBladeFallback.ArthasPermanentlyDead || AllLegends.Scourge.Arthas.Unit == null;
            return arthasGone
                   && GameTimeManager.Turn >= 20
                   && HoldsCp(p, UNIT_N04R_ICECROWN_CITADEL)
                   && GetPlayerTechCount(p, UNIT_UNP2_BLACK_CITADEL_SCOURGE_T3, true) > 0;
          }));
      }

      protected override string RewardDescription =>
        "Raise Acherus: The Ebon Hold beside Icecrown Citadel and awaken Thassarian (limit 1, trainable at Acherus)";

      protected override void OnComplete(Faction completingFaction) => GrantScourgeAcherus(completingFaction);
    }

    private sealed class QuestKoltira : QuestData
    {
      internal QuestKoltira() : base("The Scarlet Enclave",
        "Break the Scarlet bastion at Tyr's Hand to raise the blood elf ranger Koltira Deathweaver as an Unholy Death Knight.",
        @"ReplaceableTextures\CommandButtons\BTNHeroDeathKnight.blp")
      {
        AddObjective(new ObjectiveConditionPoll(
          "Destroy Tyr's Hand Citadel or control the Tyr's Hand Control Point",
          fac => fac.Player != null && (StructureDestroyed(UNIT_H030_TYR_S_HAND_CITADEL_LORDAERON_OTHER)
                                        || HoldsCp(fac.Player, UNIT_N02W_TYR_S_HAND))));
      }

      protected override string RewardDescription =>
        "Unlock and summon Koltira Deathweaver (Unholy Death Knight, limit 1) at Acherus";

      protected override void OnComplete(Faction completingFaction) =>
        EarnKnight(completingFaction, Objects0880.DkKoltira, "Koltira Deathweaver", 1);
    }

    private sealed class QuestThoras : QuestData
    {
      internal QuestThoras() : base("Fall of Stromgarde",
        "Raze Stromgarde Keep and claim its ruins to raise King Thoras Trollbane as a Plate Death Knight.",
        @"ReplaceableTextures\CommandButtons\BTNHeroDeathKnight.blp")
      {
        AddObjective(new ObjectiveConditionPoll(
          "Destroy Stromgarde Keep or control the Stromgarde Control Point",
          fac => fac.Player != null && (StructureDestroyed(UNIT_H02V_STROMGARDE_KEEP_STORMWIND_OTHER)
                                        || HoldsCp(fac.Player, UNIT_N01K_STROMGARDE))));
      }

      protected override string RewardDescription =>
        "Unlock and summon Thoras Trollbane (Plate Death Knight, limit 1) at Acherus";

      protected override void OnComplete(Faction completingFaction) =>
        EarnKnight(completingFaction, Objects0880.DkThoras, "Thoras Trollbane", 2);
    }

    private sealed class QuestNazgrim : QuestData
    {
      private bool _warchiefSlain;

      internal QuestNazgrim() : base("General of the Horde",
        "Bring down Orgrimmar or strike down the Warchief of the Horde to raise General Nazgrim as a Blood Death Knight.",
        @"ReplaceableTextures\CommandButtons\BTNHeroDeathKnight.blp")
      {
        var trig = CreateTrigger();
        for (var i = 0; i < 24; i++)
        {
          TriggerRegisterPlayerUnitEvent(trig, Player(i), EVENT_PLAYER_UNIT_DEATH, null);
        }

        TriggerAddAction(trig, () =>
        {
          var dead = GetTriggerUnit();
          var killer = GetKillingUnit();
          if (dead == null || killer == null)
          {
            return;
          }

          var tid = GetUnitTypeId(dead);
          var isWarchief = dead == AllLegends.Orc.Thrall.Unit
                           || tid == UNIT_OTHR_WARCHIEF_OF_THE_HORDE_FROSTWOLF
                           || tid == Objects084.NeeruFireblade;
          if (!isWarchief)
          {
            return;
          }

          var killerFac = GetOwningPlayer(killer).GetPlayerData().Faction;
          if (killerFac != null && killerFac.Name == "Scourge")
          {
            _warchiefSlain = true;
          }
        });

        AddObjective(new ObjectiveConditionPoll(
          "Orgrimmar falls or the Scourge slays the Warchief (Thrall or Neeru Fireblade)",
          fac => _warchiefSlain || StructureDestroyed(UNIT_O01B_ORGRIMMAR_WARSONG)));
      }

      protected override string RewardDescription =>
        "Unlock and summon Nazgrim (Blood Death Knight, limit 1) at Acherus";

      protected override void OnComplete(Faction completingFaction) =>
        EarnKnight(completingFaction, Objects0880.DkNazgrim, "Nazgrim", 3);
    }
  }
}
