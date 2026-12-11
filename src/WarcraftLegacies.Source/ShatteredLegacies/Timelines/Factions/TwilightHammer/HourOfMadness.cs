using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;
using WarcraftLegacies.Source.Shared;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.TwilightHammer
{
  // 0.82.0 (TODO N10, READY): Twilight's Hammer -- "The Hour of Madness".
  // - Condition (TODO default): Deathwing awake, Grim Batol held, and 3 Whispering Obelisks built and charged
  //   (each charged by ObeliskSacrificesPerCharge sacrifices at Deepholm's circle OR by holding a CP for
  //   ObeliskCpHoldTurns turns). Then an Hourglass decision for a human cult, at once for a bot.
  // - Effect (one-time): single range scan from Twilight Citadel out to max(dist(Citadel, Dark Portal),
  //   dist(Citadel, Dalaran)); independent 1-in-10 roll (MadnessChancePercent) per non-hero, non-building,
  //   non-summon, non-locust, non-cargo unit of every side (Twilight's Hammer's own included); converted to Neutral
  //   Hostile for good in batches of MadnessBatchSize every MadnessBatchIntervalSec s so the game never hitches.
  internal static class HourOfMadness
  {
    internal const int ObeliskCount = 3;
    internal const int ObeliskCpHoldTurns = 5;
    internal const int ObeliskSacrificesPerCharge = 3;
    internal const int MadnessChancePercent = 10;
    internal const int MadnessBatchSize = 40;
    internal const float MadnessBatchIntervalSec = 0.1f;

    private const float PollIntervalSec = 3f;
    private const float DalaranX = 8544f;
    private const float DalaranY = 5536f;
    private const float DarkPortalX = 16032f;
    private const float DarkPortalY = -20064f;
    private static readonly int LocustAbil = FourCC("Aloc");

    private sealed class ObeliskState
    {
      internal unit Unit;
      internal int HoldTurns;
      internal int Sacrifices;
      internal bool Charged;
      internal texttag Tag;
    }

    private static bool _setup;
    private static bool _triggered;
    private static int _chargedTotal;
    private static readonly List<ObeliskState> _obelisks = new();

    internal static int ChargedCount => _chargedTotal;

    internal static void Setup()
    {
      if (_setup)
      {
        return;
      }

      _setup = true;
      var built = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(built, Player(i), EVENT_PLAYER_UNIT_CONSTRUCT_FINISH, null);
      }

      TriggerAddAction(built, () => AiApi.Safe("whispering obelisk built", OnConstructFinish));
      GameTimeManager.RegisterOnTurnRepeating(GameTimeManager.Turn + 1,
        () => AiApi.Safe("whispering obelisk turn", OnTurn), 1, () => !_triggered,
        diagnosticName: "HourOfMadness");
    }

    private static void OnConstructFinish()
    {
      if (_triggered)
      {
        return;
      }

      var u = GetConstructedStructure();
      if (u == null || GetUnitTypeId(u) != Objects0820.WhisperingObelisk)
      {
        return;
      }

      var st = new ObeliskState { Unit = u };
      _obelisks.Add(st);
      UpdateTag(st);
      AiApi.LogPin("Whispering Obelisk constructed (" + I2S(_obelisks.Count) + "/" + I2S(ObeliskCount) + ")");
    }

    // Called from DeepholmEvent.TrySacrifice whenever a unit is sacrificed at Deepholm's circle.
    internal static void OnDeepholmSacrifice()
    {
      if (_triggered || _chargedTotal >= ObeliskCount)
      {
        return;
      }

      for (var i = 0; i < _obelisks.Count; i++)
      {
        var st = _obelisks[i];
        if (st.Charged || !AliveObelisk(st.Unit))
        {
          continue;
        }

        st.Sacrifices++;
        if (st.Sacrifices >= ObeliskSacrificesPerCharge)
        {
          MarkCharged(st);
        }
        else
        {
          UpdateTag(st);
        }

        return;
      }
    }

    private static void OnTurn()
    {
      if (_triggered || _chargedTotal >= ObeliskCount)
      {
        return;
      }

      Faction fac = null;
      foreach (var f in FactionManager.GetAllFactions())
      {
        if (f.Name == TwilightHammerFaction.FactionName)
        {
          fac = f;
          break;
        }
      }
      var p = fac?.Player;
      if (p == null || p.GetPlayerData().ControlPoints.Count <= 0)
      {
        return;
      }

      for (var i = 0; i < _obelisks.Count; i++)
      {
        var st = _obelisks[i];
        if (st.Charged)
        {
          continue;
        }

        if (!AliveObelisk(st.Unit))
        {
          ClearTag(st);
          continue;
        }

        if (GetOwningPlayer(st.Unit) != p)
        {
          continue;
        }

        st.HoldTurns++;
        if (st.HoldTurns >= ObeliskCpHoldTurns)
        {
          MarkCharged(st);
        }
        else
        {
          UpdateTag(st);
        }
      }
    }

    private static bool AliveObelisk(unit u)
    {
      return u != null && GetUnitTypeId(u) == Objects0820.WhisperingObelisk && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f;
    }

    private static void MarkCharged(ObeliskState st)
    {
      if (st.Charged)
      {
        return;
      }

      st.Charged = true;
      _chargedTotal++;
      UpdateTag(st);
      DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\DarkRitual\\DarkRitualTarget.mdl",
        GetUnitX(st.Unit), GetUnitY(st.Unit)));
      AiApi.LogPin("Whispering Obelisk charged (" + I2S(_chargedTotal) + "/" + I2S(ObeliskCount) + ")");
    }

    private static void ClearTag(ObeliskState st)
    {
      if (st.Tag != null)
      {
        DestroyTextTag(st.Tag);
        st.Tag = null;
      }
    }

    private static void UpdateTag(ObeliskState st)
    {
      ClearTag(st);
      if (!AliveObelisk(st.Unit))
      {
        return;
      }

      var txt = st.Charged
        ? "|cffcc66ffObelisk Charged|r"
        : "|cffaa88ccObelisk|r " + I2S(st.HoldTurns) + "/" + I2S(ObeliskCpHoldTurns) + "t  "
          + I2S(st.Sacrifices) + "/" + I2S(ObeliskSacrificesPerCharge) + "s";
      st.Tag = CreateTextTag();
      SetTextTagText(st.Tag, txt, 0.020f);
      SetTextTagPos(st.Tag, GetUnitX(st.Unit) - 60f, GetUnitY(st.Unit), 140f);
      SetTextTagPermanent(st.Tag, true);
    }

    internal static bool ReadyFor(player p)
    {
      if (_triggered || p == null)
      {
        return false;
      }

      var deathwingAwake = DeepholmEvent.Awakened || QuestHourOfTwilight.DeathwingSummoned;
      if (!deathwingAwake || _chargedTotal < ObeliskCount)
      {
        return false;
      }

      var gb = AllLegends.Neutral.GrimBatol.Unit;
      if (gb == null || !gb.Alive)
      {
        return false;
      }

      var team = p.GetPlayerData().Team;
      var gbOwner = gb.Owner;
      return gbOwner == p || (team != null && gbOwner.GetPlayerData().Team == team);
    }

    internal static void Run(player p, TurningPointDef def)
    {
      if (_triggered)
      {
        return;
      }

      _triggered = true;
      var cx = TwilightStart.CitadelX;
      var cy = TwilightStart.CitadelY;
      var dDalaran = SquareRoot((cx - DalaranX) * (cx - DalaranX) + (cy - DalaranY) * (cy - DalaranY));
      var dPortal = SquareRoot((cx - DarkPortalX) * (cx - DarkPortalX) + (cy - DarkPortalY) * (cy - DarkPortalY));
      var range = dDalaran > dPortal ? dDalaran : dPortal;

      var victims = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, cx, cy, range, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        var owner = GetOwningPlayer(u);
        var pid = GetPlayerId(owner);
        if (pid < 0 || pid >= 24 || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f
            || IsUnitType(u, UNIT_TYPE_HERO) || IsUnitType(u, UNIT_TYPE_STRUCTURE)
            || IsUnitType(u, UNIT_TYPE_SUMMONED) || IsUnitHidden(u) || IsUnitLoaded(u)
            || GetUnitAbilityLevel(u, LocustAbil) > 0 || GetUnitMoveSpeed(u) <= 1f)
        {
          continue;
        }

        if (GetRandomInt(1, 100) <= MadnessChancePercent)
        {
          victims.Add(u);
        }
      }

      DestroyGroup(g);
      var total = victims.Count;
      var hostile = Player(PLAYER_NEUTRAL_AGGRESSIVE);
      var idx = 0;

      // 0.1 s < 0.25 s scheduler minimum: short self-stopping WC3 timer converts 40 units per batch without hitching.
      var batchTimer = CreateTimer();
      TimerStart(batchTimer, MadnessBatchIntervalSec, true, () =>
      {
        AiApi.Safe("hour of madness batch", () =>
        {
          var end = idx + MadnessBatchSize;
          if (end > total)
          {
            end = total;
          }

          for (; idx < end; idx++)
          {
            var v = victims[idx];
            if (GetUnitTypeId(v) != 0 && GetUnitState(v, UNIT_STATE_LIFE) > 0.405f && !IsUnitLoaded(v))
            {
              SetUnitOwner(v, hostile, true);
              IssueImmediateOrder(v, "stop");
            }
          }

          if (idx >= total)
          {
            PauseTimer(batchTimer);
            DestroyTimer(batchTimer);
          }
        });
      });

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 22f,
          "|cffff33ccThe Hour of Madness has come!|r Whispers from the Twilight Citadel sweep across Azeroth -- "
          + I2S(total) + " warriors of every banner lose their minds and turn hostile for good!");
      }

      PingMinimapEx(cx, cy, 6f, 200, 60, 255, true);
      AiApi.LogPin("Hour of Madness triggered by P" + I2S(GetPlayerId(p)) + ": " + I2S(total)
                   + " units converted (range=" + I2S(R2I(range)) + ")");
    }

    internal sealed class ObjectiveReady : Objective
    {
      private AiRepeat _poll;

      internal ObjectiveReady()
      {
        SetDescription("Deathwing is awake, Grim Batol is held, and 3 Whispering Obelisks are charged");
        ResearchId = HourglassData.ConditionHourOfMadness;
      }

      public override void OnAdd(Faction whichFaction)
      {
        _poll = AiApi.Every("hour of madness poll", PollIntervalSec, () =>
        {
          if (Progress == QuestProgress.Complete || _triggered)
          {
            _poll?.Stop();
            return;
          }

          if (whichFaction.Player != null && ReadyFor(whichFaction.Player))
          {
            _poll?.Stop();
            Progress = QuestProgress.Complete;
          }
        });
      }
    }
  }
}
