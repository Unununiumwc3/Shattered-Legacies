using System.Collections.Generic;
using MacroTools.Utils;

namespace WarcraftLegacies.Source.Ai
{
  // 0.90.2: low-overhead freeze diagnostics. Captures hero/multi-level AoE spell casts BEFORE SPELL_EFFECT runs,
  // plus bounded counters for risky native operations (Gate pathing toggles, DeadminesArena pushes, QuilboarPlague,
  // TimelineSystem turning points). Zero file I/O unless a high-risk op fires (or -trace spells is enabled) while
  // -autodump is active.
  internal static class AiFreezeWatch
  {
    private const int CastRingSize = 16;
    private const int ArenaBurstThreshold = 10;
    private const float ArenaBurstWindow = 2f;

    internal static readonly string[] CastRing = new string[CastRingSize];
    internal static int CastRingPos;
    internal static int GatePathToggles;
    internal static int ArenaPushes;
    internal static bool PlagueActive;
    internal static string LastTurningPoint = "none";

    private static HashSet<int> _watchedSpells;
    private static float _arenaBurstStart = -999f;
    private static int _arenaBurstCount;
    private static bool _started;

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      _watchedSpells = new HashSet<int>
      {
        FourCC("AZwd"), // Deathwing W: Flame Strike (ANfs)
        FourCC("AZwf"), // Deathwing R: Searing Breath (Abof)
        FourCC("AZwe"), // Deathwing Q: Breath of Fire (ANcf)
        FourCC("A06X"), // Archimonde: Nether Strike (AHfs)
        FourCC("AHfs"), // Scarlet: Flame Strike (AHfs)
        FourCC("A0F9"), // Kael'thas dummy: Resurgent Flame Strike (AHfs)
        FourCC("ANrf"), // Cho'gall / Varimathras: Rain of Fire (ANrf)
        FourCC("A0GW"), // Lady Ashvane: Make It Rain (ANrf)
        FourCC("AZl7"), // Centaur Khan: Centaur Stampede (ANst)
        FourCC("A11B"), // Tidal Storm (ANst)
        FourCC("AZx7"), // Plague of Frogs (ANst)
        FourCC("AEtq"), // Cenarius: Tranquility (AEtq)
        FourCC("A15Q"), // Malfurion: Tranquility (AEtq)
        FourCC("AZfp"), // Putress: Acid Rain (AEtq)
        FourCC("A04J"), // Anasterian: Arcane Burst (AHbz)
        FourCC("AHbz"), // Jaina: Blizzard (AHbz)
      };

      var tr = CreateTrigger();
      for (var i = 0; i < 28; i++)
      {
        TriggerRegisterPlayerUnitEvent(tr, Player(i), EVENT_PLAYER_UNIT_SPELL_CHANNEL, null);
      }

      TriggerAddAction(tr, OnSpellChannel);
    }

    private static void OnSpellChannel()
    {
      var u = GetTriggerUnit();
      if (u == null)
      {
        return;
      }

      var abil = GetSpellAbilityId();
      var watched = _watchedSpells != null && _watchedSpells.Contains(abil);
      if (!watched && !IsUnitType(u, UNIT_TYPE_HERO))
      {
        return;
      }

      var pid = GetPlayerId(GetOwningPlayer(u));
      var casterType = GetUnitTypeId(u);
      var lvl = GetUnitAbilityLevel(u, abil);
      var tgt = GetSpellTargetUnit();
      float tx;
      float ty;
      if (tgt != null)
      {
        tx = GetUnitX(tgt);
        ty = GetUnitY(tgt);
      }
      else
      {
        tx = GetSpellTargetX();
        ty = GetSpellTargetY();
        if (tx == 0f && ty == 0f)
        {
          tx = GetUnitX(u);
          ty = GetUnitY(u);
        }
      }

      var abilCode = AiDebug.RawCode(abil);
      var casterCode = AiDebug.RawCode(casterType);
      var entry = SimpleBot.TimeTag(SimpleBot.Clock) + " P" + I2S(pid) + " " + casterCode + " " + abilCode
                  + " L" + I2S(lvl) + " (" + I2S(R2I(tx)) + "," + I2S(R2I(ty)) + ")";
      CastRing[CastRingPos] = entry;
      CastRingPos = (CastRingPos + 1) % CastRingSize;

      if ((watched && lvl >= 2) || AiDebug.TraceSpells)
      {
        var tag = "phase=pre-spell-effect abil=" + abilCode + " lvl=" + I2S(lvl)
                  + " caster=" + casterCode + " pid=P" + I2S(pid)
                  + " at=" + I2S(R2I(tx)) + "," + I2S(R2I(ty));
        RuntimeTrace.Record(tag);
        AiDebug.FlushCheckpoint(tag);
      }
    }

    internal static void RecordGatePathToggle()
    {
      GatePathToggles++;
    }

    internal static void RecordArenaPush()
    {
      ArenaPushes++;
      var now = SimpleBot.Clock;
      if (now - _arenaBurstStart > ArenaBurstWindow)
      {
        _arenaBurstStart = now;
        _arenaBurstCount = 0;
      }

      _arenaBurstCount++;
      if (_arenaBurstCount == ArenaBurstThreshold)
      {
        AiDebug.FlushCheckpoint("op=deadmines-arena-burst pushes=" + I2S(ArenaPushes)
          + " burst=" + I2S(_arenaBurstCount));
      }
    }

    internal static void AppendHeartbeat(int maxCasts)
    {
      Preload("diag recall=" + I2S(AiRecall.Calls) + "/" + I2S(AiRecall.Moved)
              + " gate-path=" + I2S(GatePathToggles)
              + " arena-push=" + I2S(ArenaPushes)
              + " plague=" + (PlagueActive ? "1" : "0")
              + " tp=" + LastTurningPoint);
      var count = maxCasts < CastRingSize ? maxCasts : CastRingSize;
      var start = (CastRingPos - count + CastRingSize) % CastRingSize;
      for (var i = 0; i < count; i++)
      {
        var e = CastRing[(start + i) % CastRingSize];
        if (e != null)
        {
          Preload("cast " + e);
        }
      }
    }
  }
}
