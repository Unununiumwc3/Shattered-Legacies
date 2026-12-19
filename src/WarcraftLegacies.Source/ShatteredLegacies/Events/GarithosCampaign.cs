using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Factions.Legion.Quests;
using WarcraftLegacies.Source.Setup;
using WarcraftLegacies.Source.Shared;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.EbonBlade;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// §4.4 Garithos and the Empire of Mankind — alternate Lordaeron campaign for human Lordaeron players.
  /// Bots always choose Arthas. 0.80.4: the Great Alliance and its tax run on both paths (GreatAlliance). Includes 4-stage progression, World Tree race vs Archimonde (fails if Archimonde
  /// finishes first), Empire proclamation (Dalaran rejoins, Stormwind/Defias, Kul Tiras, Ironforge join), Treason!,
  /// Arthas at court, and Frozen Throne Hourglass choices (Destroy vs Become Lich King).
  /// </summary>
  internal static class GarithosCampaign
  {
    private const int LordaeronSlot = 9;
    private const float ThroneX = -3136f;
    private const float ThroneY = 20160f;

    private static readonly int GarithosBaseId = FourCC("HZg0");
    private static readonly int GarithosEmpoweredId = FourCC("HZg1");
    private static readonly int GarithosLichKingId = FourCC("HZg2");
    private static readonly int AdvisorId = FourCC("UZg1");
    private static readonly int CaptainId = FourCC("HZg3");
    private static readonly int ChoiceDestroy = FourCC("RZgX");
    private static readonly int ChoiceLichKing = FourCC("RZgY");
    private static readonly int ChoiceCond = FourCC("RZgZ");

    internal static bool IsGarithosPath { get; private set; }
    private static bool _choiceMade;
    private static player _lordaeron;
    private static unit _garithos;
    private static bool _empowered;
    private static bool _emperorProclaimed;
    private static bool _treasonFired;
    private static bool _throneUnlocked;
    private static bool _throneResolved;
    private static bool _capitalLostOnce;
    private static bool _arthasCrowned;
    private static int _startCps;

    internal static void Setup()
    {
      // Hide Garithos Frozen Throne choices on all Hourglasses by default
      var init = CreateTimer();
      TimerStart(init, 2f, false, () =>
      {
        DestroyTimer(init);
        AiApi.Safe("garithos init", () =>
        {
          for (var i = 0; i < 24; i++)
          {
            SetPlayerTechMaxAllowed(Player(i), ChoiceDestroy, 0);
            SetPlayerTechMaxAllowed(Player(i), ChoiceLichKing, 0);
          }

          var p = Player(LordaeronSlot);
          if (GetPlayerSlotState(p) != PLAYER_SLOT_STATE_PLAYING || p.GetPlayerData().Faction?.Name != "Lordaeron")
          {
            return;
          }

          _lordaeron = p;
          if (AiApi.IsBot(p) && AiApi.ControlsHourglass(p))
          {
            _choiceMade = true; // bots always choose Arthas
            return;
          }

          ShowChoiceDialog(p);
        });
      });
    }

    private static void ShowChoiceDialog(player p)
    {
      var dlg = DialogCreate();
      DialogSetMessage(dlg, "Lordaeron Campaign — Choose Your Leader (Permanent)");
      var btnArthas = DialogAddButton(dlg, "Prince Arthas Menethil (Standard)", 0);
      var btnGarithos = DialogAddButton(dlg, "Grand Marshal Garithos (Empire of Mankind — No Fallback)", 0);

      var trig = CreateTrigger();
      TriggerRegisterDialogEvent(trig, dlg);
      TriggerAddAction(trig, () => AiApi.Safe("garithos pick", () =>
      {
        if (_choiceMade)
        {
          return;
        }

        _choiceMade = true;
        var clicked = GetClickedButton();
        DialogDisplay(p, dlg, false);
        DestroyTrigger(trig);

        if (clicked == btnGarithos)
        {
          StartGarithosPath(p);
        }
      }));

      DialogDisplay(p, dlg, true);
    }

    private static void StartGarithosPath(player p)
    {
      IsGarithosPath = true;
      _startCps = p.GetPlayerData().ControlPoints.Count;

      // No fallback for Garithos; the Scarlet Crusade remains exclusive to Arthas's timeline
      SetPlayerTechMaxAllowed(p, HourglassData.DecisionLordaeronScarletHarbour, 0);
      SetPlayerTechMaxAllowed(p, FourCC("R0XZ"), 0);

      var fac = p.GetPlayerData().Faction;
      if (fac != null)
      {
        // 0.83.0 (I14): disable WL's standard Hlgr Garithos (prevents duplicate after QuestTyrHand) and grant
        // object limits for HZg0 / Lady Sorrow / Marwyn so RefundZeroLimitUnits does not delete them on revive.
        fac.ModObjectLimit(UNIT_HLGR_GRAND_MARSHAL_SCARLET, -1);
        fac.ModObjectLimit(GarithosBaseId, 1);
        fac.ModObjectLimit(AdvisorId, 1);
        fac.ModObjectLimit(CaptainId, 1);
      }

      // Spawn Garithos and supporting court heroes at Capital Palace
      _garithos = CreateUnit(p, GarithosBaseId, 9088f, 7600f, 270f);
      SetHeroLevel(_garithos, 4, false);
      var advisor = CreateUnit(p, AdvisorId, 8920f, 7600f, 270f);
      var captain = CreateUnit(p, CaptainId, 9256f, 7600f, 270f);
      SetHeroLevel(advisor, 3, false);
      SetHeroLevel(captain, 3, false);

      if (fac != null)
      {
        var q1 = fac.AddQuest(new QuestGarithosMalganis());
        var q2 = fac.AddQuest(new QuestGarithosWorldTree(q1));
        fac.AddQuest(new QuestGarithosEmperor(q2));
      }

      StartMonitors(p);

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cffffcc00Grand Marshal Garithos seizes command of Lordaeron!|r Arthas stays at court while the Grand Marshal prepares his absurdly glorious crusade.");
      }

      AiApi.LogPin("Lordaeron chose Garithos campaign (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void StartMonitors(player p)
    {
      // Poll Treason! (net >2 CP loss), Arthas at court (capital lost & retaken), and Frozen Throne shatter
      AiRepeat t = null;
      t = AiApi.Every("garithos monitor", 4f, () =>
      {
        if (p.GetPlayerData().Faction?.Name != "Lordaeron")
        {
          t.Stop();
          return;
        }

        // Treason! net CP loss > 2 against starting holdings
        if (!_treasonFired && _startCps - p.GetPlayerData().ControlPoints.Count > 2)
        {
          FireTreason(p);
        }

        // Arthas at court: if Capital Palace lost and later retaken while still active
        var cap = AllLegends.Lordaeron.CapitalPalace?.Unit;
        if (cap != null && GetUnitTypeId(cap) != 0 && GetUnitState(cap, UNIT_STATE_LIFE) > 0.405f)
        {
          var capOwner = GetOwningPlayer(cap);
          if (capOwner != p)
          {
            _capitalLostOnce = true;
          }
          else if (_capitalLostOnce && !_arthasCrowned)
          {
            _arthasCrowned = true;
            for (var i = 0; i < 24; i++)
            {
              DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
                "|cffffcc00King Arthas Crowned at Court!|r With the capital retaken, Garithos ceremonially crowns Arthas and assigns him the eternal sacred duty of fighting murlocs forever.");
            }
          }
        }

        // Stage 4: Frozen Throne shattered -> unlock Destroy vs Become Lich King on Garithos's Hourglass
        if (!_throneUnlocked)
        {
          var ft = AllLegends.Scourge.TheFrozenThrone?.Unit;
          if (ft == null || GetUnitTypeId(ft) == 0 || GetUnitState(ft, UNIT_STATE_LIFE) <= 0.405f
              || GetOwningPlayer(ft) == Player(PLAYER_NEUTRAL_PASSIVE))
          {
            UnlockFrozenThroneChoices(p);
          }
        }
      });

      // Listen for Frozen Throne Hourglass decision (RZgX Destroy vs RZgY Become Lich King)
      var resTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(resTrig, p, EVENT_PLAYER_UNIT_RESEARCH_FINISH, null);
      TriggerAddAction(resTrig, () => AiApi.Safe("garithos throne choice", () =>
      {
        if (_throneResolved)
        {
          return;
        }

        var res = GetResearched();
        if (res != ChoiceDestroy && res != ChoiceLichKing)
        {
          return;
        }

        _throneResolved = true;
        SetPlayerTechMaxAllowed(p, ChoiceDestroy, 0);
        SetPlayerTechMaxAllowed(p, ChoiceLichKing, 0);
        ResolveFrozenThrone(p, res == ChoiceLichKing);
      }));
    }

    internal static void EmpowerGarithos(player p)
    {
      if (_empowered)
      {
        return;
      }

      _empowered = true;
      TransformGarithos(p, GarithosEmpoweredId);
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
          "|cffffcc00Garithos is Empowered by the World Tree!|r March to Northrend to proclaim the Empire of Mankind!");
      }
    }

    internal static void ProclaimEmpire(player p)
    {
      if (_emperorProclaimed)
      {
        return;
      }

      _emperorProclaimed = true;
      if (!_treasonFired)
      {
        FireTreason(p);
      }

      var garithosTeam = p.GetPlayerData().Team;
      var defiasJoined = false;
      for (var i = 0; i < 24; i++)
      {
        var q = Player(i);
        var qFac = q.GetPlayerData().Faction;
        if (q == p || qFac == null)
        {
          continue;
        }

        // Confirmed human & dwarven factions: Dalaran/Theramore (rejoins if left), Stormwind, Defias, Kul Tiras, Ironforge (elves excluded)
        var fn = qFac.Name;
        if (fn == "Dalaran" || fn == "Theramore" || fn == "Stormwind" || fn == "Kul'tiras" || fn == "Ironforge" || fn == "Defias")
        {
          if (garithosTeam != null)
          {
            ChangeTeam.JoinOrAlone(q, garithosTeam);
          }

          if (fn == "Defias")
          {
            defiasJoined = true;
          }
        }
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 22f,
          "|cffffcc00THE FIRST EMPEROR OF MANKIND!|r Garithos proclaims the Empire of Mankind — Dalaran, Stormwind, Kul Tiras, and Ironforge immediately swear allegiance to his banner!");
        if (defiasJoined)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 22f,
            "|cffffdd88The Defias paymaster opened the war chest to fund the resistance. By then the last recruit had taken the imperial oath. \"Close it up, lads. What good is all the gold in Stormwind if we miss our chance to march with Garithos, the great saviour of humanity?\"|r");
        }
      }

      AiApi.LogPin("Empire of Mankind proclaimed by Garithos (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void FireTreason(player p)
    {
      _treasonFired = true;
      for (var i = 0; i < 24; i++)
      {
        var q = Player(i);
        if (q.GetPlayerData().Faction?.Name == "Quel'thalas")
        {
          q.GetPlayerData().Faction.Unally();
          DisplayTimedTextToPlayer(q, 0, 0, 18f,
            "|cffff5555Treason!|r Garithos blames Quel'thalas for Lordaeron's setbacks and casts the elves out of the Alliance!");
          if (!AiApi.IsBot(q) || !AiApi.ControlsHourglass(q))
          {
            var dlg = DialogCreate();
            DialogSetMessage(dlg, "Garithos Betrayed Quel'thalas — Choose Your Path");
            var btnKal = DialogAddButton(dlg, "Join Kalimdor Immediately", 0);
            var btnInd = DialogAddButton(dlg, "Remain Independent", 0);
            var trig = CreateTrigger();
            TriggerRegisterDialogEvent(trig, dlg);
            TriggerAddAction(trig, () => AiApi.Safe("treason choice", () =>
            {
              var c = GetClickedButton();
              DialogDisplay(q, dlg, false);
              DestroyTrigger(trig);
              if (c == btnKal)
              {
                ChangeTeam.JoinOrAlone(q, TeamSetup.Kalimdor);
              }
            }));
            DialogDisplay(q, dlg, true);
          }
        }
      }
    }

    private static void UnlockFrozenThroneChoices(player p)
    {
      _throneUnlocked = true;
      SetPlayerTechMaxAllowed(p, ChoiceDestroy, 1);
      SetPlayerTechMaxAllowed(p, ChoiceLichKing, 1);
      SetPlayerTechResearched(p, ChoiceCond, 1);
      DisplayTimedTextToPlayer(p, 0, 0, 20f,
        "|cffffcc00The Frozen Throne lies shattered!|r Open your Hourglass of Fate to choose: Destroy the Helm or Become the Lich King!");
    }

    private static void ResolveFrozenThrone(player garithosPlayer, bool becomeLichKing)
    {
      // Special destruction animation at the Frozen Throne's saved location in both outcomes
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\FrostNova\\FrostNovaTarget.mdl", ThroneX, ThroneY));
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Doom\\DoomDeath.mdl", ThroneX, ThroneY));
      PingMinimap(ThroneX, ThroneY, 6f);

      player scourgePlayer = null;
      for (var i = 0; i < 24; i++)
      {
        if (Player(i).GetPlayerData().Faction?.Name == "Scourge")
        {
          scourgePlayer = Player(i);
          break;
        }
      }

      if (becomeLichKing)
      {
        TransformGarithos(garithosPlayer, GarithosLichKingId);
        // Transfer all remaining Scourge units & buildings to Garithos before Ebon Blade fallback
        if (scourgePlayer != null)
        {
          var glass = Hourglass.Get(GetPlayerId(scourgePlayer));
          var g = CreateGroup();
          GroupEnumUnitsOfPlayer(g, scourgePlayer, null);
          unit u;
          while ((u = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, u);
            if (u == glass || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
            {
              continue;
            }

            SetUnitOwner(u, garithosPlayer, true);
          }
          DestroyGroup(g);
          TriggerEbonBlade(scourgePlayer);
        }

        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 22f,
            "|cff66ccffALL HAIL LICH KING GARITHOS!|r The Emperor of Mankind dons the Helm of Domination and claims the Scourge, while the free Deathlords rise as the Ebon Blade!");
        }
      }
      else
      {
        // Destroy the Helm: destroy all outgoing Scourge units (free Forsaken spared) and trigger Ebon Blade fallback
        if (scourgePlayer != null)
        {
          var glass = Hourglass.Get(GetPlayerId(scourgePlayer));
          var g = CreateGroup();
          GroupEnumUnitsOfPlayer(g, scourgePlayer, null);
          unit u;
          while ((u = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, u);
            if (u == glass || GetUnitTypeId(u) == 0 || !u.IsRemovable())
            {
              continue;
            }

            KillUnit(u);
          }
          DestroyGroup(g);
          TriggerEbonBlade(scourgePlayer);
        }

        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 22f,
            "|cffffcc00The Helm of Domination is shattered!|r The Scourge collapses into dust, and the liberated Deathlords rise as the Ebon Blade!");
        }
      }
    }

    private static void TriggerEbonBlade(player scourgePlayer)
    {
      var def = TimelineCatalog.FindAll("Scourge").Find(d => d.Name == "Ebon Blade");
      if (def != null)
      {
        EbonBladeFallback.Run(scourgePlayer, def);
      }
    }

    private static void TransformGarithos(player p, int newType)
    {
      if (_garithos == null || GetUnitTypeId(_garithos) == 0)
      {
        return;
      }

      var x = GetUnitX(_garithos);
      var y = GetUnitY(_garithos);
      var face = GetUnitFacing(_garithos);
      var xp = GetHeroXP(_garithos);
      var hpPct = GetUnitState(_garithos, UNIT_STATE_LIFE) / GetUnitState(_garithos, UNIT_STATE_MAX_LIFE);
      var mp = GetUnitState(_garithos, UNIT_STATE_MANA);
      var selected = IsUnitSelected(_garithos, p);
      var items = new item[6];
      for (var s = 0; s < 6; s++)
      {
        items[s] = UnitItemInSlot(_garithos, s);
        if (items[s] != null) UnitRemoveItemFromSlot(_garithos, s);
      }

      var oldType = GetUnitTypeId(_garithos);
      var fac = p.GetPlayerData().Faction;
      if (fac != null && oldType != newType)
      {
        // 0.83.0 (I14): keep object limit 1 on the active Garithos phase so altar revives are never refunded/deleted
        fac.ModObjectLimit(oldType, -1);
        fac.ModObjectLimit(newType, 1);
      }

      RemoveUnit(_garithos);
      _garithos = CreateUnit(p, newType, x, y, face);
      SetHeroXP(_garithos, xp, false);
      SetUnitState(_garithos, UNIT_STATE_LIFE, GetUnitState(_garithos, UNIT_STATE_MAX_LIFE) * (hpPct > 0.05f ? hpPct : 1f));
      SetUnitState(_garithos, UNIT_STATE_MANA, mp);
      for (var s = 0; s < 6; s++)
      {
        if (items[s] != null) UnitAddItem(_garithos, items[s]);
      }

      if (selected && GetLocalPlayer() == p) SelectUnit(_garithos, true);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Human\\Resurrect\\ResurrectTarget.mdl", x, y));
    }

    internal static unit CurrentGarithos => _garithos;

    private sealed class QuestGarithosMalganis : QuestData
    {
      internal QuestGarithosMalganis() : base("Grand Marshal's Reckoning",
        "Slay the dreadlord Mal'Ganis and refuse the cursed blade Frostmourne.",
        @"ReplaceableTextures\CommandButtons\BTNGarithos.blp")
      {
        AddObjective(new WarcraftLegacies.Source.Objectives.LegendBased.ObjectiveLegendDead(AllLegends.Legion.Malganis));
      }

      protected override string RewardDescription => "Unlocks Garithos's race to the World Tree.";
    }

    private sealed class QuestGarithosWorldTree : QuestData
    {
      internal QuestGarithosWorldTree(QuestData prereq) : base("The Well of Eternity (Garithos)",
        "Race Archimonde to Nordrassil and channel at the World Tree for 60 seconds to empower Garithos. Fails if Archimonde consumes the World Tree first!",
        @"ReplaceableTextures\CommandButtons\BTNTreeOfEternity.blp")
      {
        AddObjective(new WarcraftLegacies.Source.Objectives.QuestBased.ObjectiveQuestComplete(prereq));
        AddObjective(new ObjectiveGarithosWorldTree());
      }

      protected override string RewardDescription => "Transforms Garithos into Empowered Garithos with massive stats and Rally Aura.";

      protected override void OnComplete(Faction whichFaction)
      {
        if (whichFaction.Player != null) GarithosCampaign.EmpowerGarithos(whichFaction.Player);
      }
    }

    private sealed class ObjectiveGarithosWorldTree : Objective
    {
      private int _held;
      private effect _fx;
      private QuestData _archQuest;
      private bool _archLookedUp;
      private AiRepeat _repeat;

      internal ObjectiveGarithosWorldTree()
      {
        SetDescription("Channel Garithos at the World Tree for 60 seconds before Archimonde wins");
        Position = Regions.ArchimondeChannel.Center;
        DisplaysPosition = true;
        _repeat = AiApi.Every("garithos tree race", 1f, () =>
        {
          if (Progress == QuestProgress.Complete || Progress == QuestProgress.Failed)
          {
            if (_fx != null) { DestroyEffect(_fx); _fx = null; }
            _repeat?.Stop();
            return;
          }

          // User-confirmed rule: Garithos FAILS if Archimonde wins the World Tree race (safe lookup without throwing)
          if (!_archLookedUp && FactionManager.TryGetFactionByName("Legion", out var legion))
          {
            var quests = legion.GetAllQuests();
            for (var i = 0; i < quests.Count; i++)
            {
              if (quests[i] is QuestConsumeTree)
              {
                _archQuest = quests[i];
                _archLookedUp = true;
                break;
              }
            }
          }

          if (_archQuest != null && _archQuest.Progress == QuestProgress.Complete)
          {
            if (_fx != null) { DestroyEffect(_fx); _fx = null; }
            Progress = QuestProgress.Failed;
            _repeat?.Stop();
            return;
          }

          var g = CurrentGarithos;
          var c = Regions.ArchimondeChannel.Center;
          var ok = g != null && GetUnitTypeId(g) != 0 && GetUnitState(g, UNIT_STATE_LIFE) > 0.405f
                   && SquareRoot((GetUnitX(g) - c.X) * (GetUnitX(g) - c.X) + (GetUnitY(g) - c.Y) * (GetUnitY(g) - c.Y)) <= 500f;
          if (!ok)
          {
            _held = 0;
            if (_fx != null) { DestroyEffect(_fx); _fx = null; }
            return;
          }

          _held++;
          if (_fx == null)
          {
            _fx = AddSpecialEffectTarget("Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTarget.mdl", g, "origin");
          }

          if (_held >= 60)
          {
            if (_fx != null) { DestroyEffect(_fx); _fx = null; }
            Progress = QuestProgress.Complete;
            _repeat?.Stop();
          }
        });
      }
    }

    private sealed class QuestGarithosEmperor : QuestData
    {
      internal QuestGarithosEmperor(QuestData prereq) : base("Emperor of Mankind",
        "Bring Empowered Garithos to Northrend to proclaim the First Emperor of Mankind.",
        @"ReplaceableTextures\CommandButtons\BTNGarithos.blp")
      {
        AddObjective(new WarcraftLegacies.Source.Objectives.QuestBased.ObjectiveQuestComplete(prereq));
        AddObjective(new ObjectiveGarithosNorthrend());
      }

      protected override string RewardDescription => "Proclaims the Empire of Mankind: Dalaran, Stormwind (or Defias), Kul Tiras, and Ironforge immediately join your team.";

      protected override void OnComplete(Faction whichFaction)
      {
        if (whichFaction.Player != null) GarithosCampaign.ProclaimEmpire(whichFaction.Player);
      }
    }

    private sealed class ObjectiveGarithosNorthrend : Objective
    {
      private AiRepeat _repeat;

      internal ObjectiveGarithosNorthrend()
      {
        SetDescription("Bring Empowered Garithos to Northrend");
        _repeat = AiApi.Every("garithos northrend", 2f, () =>
        {
          if (Progress == QuestProgress.Complete)
          {
            _repeat?.Stop();
            return;
          }

          var g = CurrentGarithos;
          if (g != null && GetUnitTypeId(g) == GarithosEmpoweredId && GetUnitState(g, UNIT_STATE_LIFE) > 0.405f
              && GetUnitY(g) > 13000f)
          {
            Progress = QuestProgress.Complete;
            _repeat?.Stop();
          }
        });
      }
    }
  }
}
