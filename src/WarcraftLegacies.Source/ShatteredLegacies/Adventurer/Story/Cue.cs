using System.Collections.Generic;
using MacroTools.Commands;
using MacroTools.GameTime;
using MacroTools.Sounds;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story
{
  // 0.89.2 (Section 3, D2): centralized stock WC3 sound cues for Brann.
  // - All sound handles created once on all clients (never inside GetLocalPlayer).
  // - Confirmed labels: Warning, Hint, QuestCompleted, QuestFailed, Rescue, QuestNew (SoundLibrary.cs),
  //   QuestUpdate, ItemReward, InterfaceError, SecretFound (Correction G).
  // - Unconfirmed paths to check in [game] (-testkit sounds): RifleImpact1.wav, ThunderClapCaster.wav, MouseClick1.wav.
  // - Anti-noise: >= 1.5 s per player (higher priority wins, lower dropped, never queued);
  //   "offer.new" half volume, max 1/turn, suppressed within 10 s of combat.
  internal static class Cue
  {
    internal const string BossWarn = "boss.warn";
    internal const string BarOpen = "bar.open";
    internal const string BarHit = "bar.hit";
    internal const string BarBreak = "bar.break";
    internal const string ContractFail = "contract.fail";
    internal const string TurnLeft = "turn.left";
    internal const string ContractDone = "contract.done";
    internal const string Oath = "oath";
    internal const string Rescue = "rescue";
    internal const string ContractAccept = "contract.accept";
    internal const string Relic = "relic";
    internal const string StepDone = "step.done";
    internal const string OfferNew = "offer.new";
    internal const string Error = "error";
    internal const string SurveyFar = "survey.far";
    internal const string SurveyWarm = "survey.warm";
    internal const string SurveyHot = "survey.hot";
    internal const string SurveyHere = "survey.here";

    private const float MinGapSec = 1.5f;
    private const float OfferCombatQuietSec = 10f;

    private static bool _ready;
    private static bool _cmdRegistered;
    private static sound _sBarHit;
    private static sound _sBarBreak;
    private static sound _sRelic;
    private static sound _sStep;
    private static sound _sError;
    private static sound _sSecret;
    private static sound _sClick;
    private static sound _sOfferHint;

    private static bool[] _muted = new bool[24];
    private static float[] _lastAt = new float[24];
    private static int[] _lastPrio = new int[24];
    private static int _lastOfferTurn = -99;

    internal static int PlayedCount;
    internal static string LastKey = "";

    internal static void Setup()
    {
      if (!_cmdRegistered)
      {
        _cmdRegistered = true;
        CommandManager.Register(new BrannSoundCommand());
      }

      if (_ready)
      {
        return;
      }

      _ready = true;
      for (var i = 0; i < 24; i++)
      {
        _lastAt[i] = -99f;
        _lastPrio[i] = 0;
      }

      // Confirmed stock WC3 labels (Correction G)
      _sRelic = CreateSoundFromLabel("ItemReward", false, false, false, 10000, 10000);
      _sStep = CreateSoundFromLabel("QuestUpdate", false, false, false, 10000, 10000);
      _sError = CreateSoundFromLabel("InterfaceError", false, false, false, 10000, 10000);
      _sSecret = CreateSoundFromLabel("SecretFound", false, false, false, 10000, 10000);
      _sOfferHint = CreateSoundFromLabel("Hint", false, false, false, 10000, 10000);
      if (_sOfferHint != null)
      {
        SetSoundVolume(_sOfferHint, 50);
      }

      // Unconfirmed stock file paths (flagged in [game] checklist for -testkit sounds)
      _sBarHit = CreateSound("Abilities\\Weapons\\Rifle\\RifleImpact1.wav", false, false, false, 10, 10, "DefaultEAXON");
      _sBarBreak = CreateSound("Abilities\\Spells\\Human\\ThunderClap\\ThunderClapCaster.wav", false, false, false, 10, 10, "DefaultEAXON");
      _sClick = CreateSound("Sound\\Interface\\MouseClick1.wav", false, false, false, 10, 10, "DefaultEAXON");
    }

    internal static int PriorityOf(string key)
    {
      if (key == Error || key == SurveyFar || key == SurveyWarm || key == SurveyHot || key == SurveyHere) return 99;
      if (key == BarBreak) return 6;
      if (key == BossWarn || key == BarOpen || key == BarHit) return 5;
      if (key == ContractFail || key == TurnLeft || key == ContractDone || key == Oath) return 4;
      if (key == Rescue || key == ContractAccept || key == Relic) return 3;
      if (key == StepDone) return 2;
      if (key == OfferNew) return 1;
      return 1;
    }

    internal static bool IsAlways(string key) => PriorityOf(key) >= 99;

    internal static void Play(string key, player target, int pitchStep = 0)
    {
      if (!Features.BrannSounds || target == null || string.IsNullOrEmpty(key))
      {
        return;
      }

      if (!_ready)
      {
        Setup();
      }

      var pid = GetPlayerId(target);
      if (pid < 0 || pid >= 24)
      {
        return;
      }

      if (key == OfferNew)
      {
        var turn = GameTimeManager.Turn;
        if (turn == _lastOfferTurn)
        {
          return;
        }

        if (AdventurerState.Clock - BrannSpells.LastHeroHit < OfferCombatQuietSec && BrannSpells.LastHeroHit > 0f)
        {
          return;
        }

        _lastOfferTurn = turn;
      }

      var prio = PriorityOf(key);
      var always = prio >= 99;
      var now = AdventurerState.Clock;
      if (!always && now - _lastAt[pid] < MinGapSec)
      {
        if (prio <= _lastPrio[pid])
        {
          return; // lower or equal priority dropped, never queued
        }
      }

      if (!always)
      {
        _lastAt[pid] = now;
        _lastPrio[pid] = prio;
      }

      PlayedCount++;
      LastKey = key;

      if (key == SurveyWarm)
      {
        PlayClickBurst(target, 2, 1.0f);
        return;
      }

      if (key == SurveyHot)
      {
        PlayClickBurst(target, 3, 1.35f);
        return;
      }

      if (key == SurveyFar)
      {
        PlayClickBurst(target, 1, 0.75f);
        return;
      }

      var s = ResolveHandle(key);
      if (s == null)
      {
        return;
      }

      if (GetLocalPlayer() == target && !_muted[pid])
      {
        if (key == BarHit)
        {
          var pitch = 1.0f + 0.15f * pitchStep;
          SetSoundPitch(s, pitch > 2.0f ? 2.0f : pitch);
        }

        StartSound(s);
      }
    }

    internal static void PlayAll(string key)
    {
      if (!Features.BrannSounds || string.IsNullOrEmpty(key))
      {
        return;
      }

      for (var i = 0; i < 24; i++)
      {
        var p = Player(i);
        if (GetPlayerSlotState(p) == PLAYER_SLOT_STATE_PLAYING && GetPlayerController(p) == MAP_CONTROL_USER)
        {
          Play(key, p);
        }
      }
    }

    internal static void PlayNear(string key, float x, float y, float radius = 1500f, int pitchStep = 0)
    {
      if (!Features.BrannSounds || string.IsNullOrEmpty(key))
      {
        return;
      }

      var seen = new bool[24];
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u))
        {
          continue;
        }

        var pid = GetPlayerId(GetOwningPlayer(u));
        if (pid >= 0 && pid < 24 && !seen[pid])
        {
          seen[pid] = true;
          Play(key, Player(pid), pitchStep);
        }
      }

      DestroyGroup(g);
    }

    internal static bool ToggleMute(player p)
    {
      var pid = GetPlayerId(p);
      if (pid < 0 || pid >= 24)
      {
        return false;
      }

      _muted[pid] = !_muted[pid];
      return _muted[pid];
    }

    internal static bool IsMuted(player p)
    {
      var pid = GetPlayerId(p);
      return pid >= 0 && pid < 24 && _muted[pid];
    }

    internal static void PlayAllTest(player p)
    {
      if (p == null)
      {
        return;
      }

      Setup();
      var list = new List<string>
      {
        BossWarn, BarOpen, BarHit, BarBreak, ContractFail, TurnLeft, ContractDone,
        Oath, Rescue, ContractAccept, Relic, StepDone, OfferNew, Error,
        SurveyFar, SurveyWarm, SurveyHot, SurveyHere
      };
      for (var i = 0; i < list.Count; i++)
      {
        var k = list[i];
        var step = i == 2 ? 2 : 0;
        AdventurerUtil.After(i * 2.0f, "testkit sound " + k, () =>
        {
          var pid = GetPlayerId(p);
          if (pid >= 0 && pid < 24)
          {
            _lastAt[pid] = -99f;
            _lastOfferTurn = -99;
          }

          DisplayTimedTextToPlayer(p, 0, 0, 4f, "|cffffcc00Sound:|r " + k);
          Play(k, p, step);
        });
      }
    }

    private static void PlayClickBurst(player target, int count, float pitch)
    {
      var pid = GetPlayerId(target);
      var gap = count == 3 ? 0.14f : 0.22f;
      for (var i = 0; i < count; i++)
      {
        var delay = i * gap;
        if (delay <= 0f)
        {
          PlayClickLocal(target, pid, pitch);
        }
        else
        {
          AdventurerUtil.After(delay, "brann survey click", () => PlayClickLocal(target, pid, pitch));
        }
      }
    }

    private static void PlayClickLocal(player target, int pid, float pitch)
    {
      if (_sClick != null && GetLocalPlayer() == target && !_muted[pid])
      {
        SetSoundPitch(_sClick, pitch);
        StartSound(_sClick);
      }
    }

    private static sound ResolveHandle(string key)
    {
      if (key == BossWarn || key == TurnLeft) return SoundLibrary.Warning;
      if (key == BarOpen) return SoundLibrary.Hint;
      if (key == BarHit) return _sBarHit;
      if (key == BarBreak) return _sBarBreak;
      if (key == ContractFail) return SoundLibrary.Failed;
      if (key == ContractDone || key == Oath) return SoundLibrary.Completed;
      if (key == Rescue) return SoundLibrary.Rescue;
      if (key == ContractAccept) return SoundLibrary.Discovered;
      if (key == Relic) return _sRelic;
      if (key == StepDone) return _sStep;
      if (key == OfferNew) return _sOfferHint;
      if (key == Error) return _sError;
      if (key == SurveyHere) return _sSecret;
      return SoundLibrary.Hint;
    }

    internal static void ResetForTest()
    {
      PlayedCount = 0;
      LastKey = "";
      _lastOfferTurn = -99;
      for (var i = 0; i < 24; i++)
      {
        _muted[i] = false;
        _lastAt[i] = -99f;
        _lastPrio[i] = 0;
      }
    }

    private sealed class BrannSoundCommand : Command
    {
      public override string CommandText => "brannsound";
      public override ExpectedParameterCount ExpectedParameterCount => new(0);
      public override CommandType Type => CommandType.Normal;
      public override string Description => "Turns Brann's Explorers' League sound cues off or on for you.";

      public override string Execute(player commandUser, params string[] parameters)
      {
        var muted = Cue.ToggleMute(commandUser);
        return muted ? "Brann sounds turned OFF." : "Brann sounds turned ON.";
      }
    }
  }
}
