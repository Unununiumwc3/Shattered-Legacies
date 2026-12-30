using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Rules;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Satyrs
{
  // 0.84.0 (N61): Xavius's "Corrupt the Forest" loop + Teldrassil channel burst.
  // - Most forest trees in WL are DOODADS (SatyrTrees.g.cs), not destructables.
  // - Corrupting Presence (AZa1) is a code-driven toggle (immolation / unimmolation; always ON for bots).
  // - Paints ground tiles (Odtr / Olgb -- Odrt is not in Environment.json) + short burst effect ONLY (no permanent
  //   effects per tree). Also swaps living destructable trees (skipping ForestLine invulnerable trees).
  // - Every 100 corrupted trees grant +10 lumber.
  internal static class SatyrCorruption
  {
    private const float RadiusSq = 750f * 750f;
    private const int BatchPerTick = 6;
    private const int TreesPerPayout = 100;
    private const int LumberPerPayout = 10;
    private const int TeldrassilBurstLumber = 20;
    private const string BurstFx = @"Abilities\Spells\Undead\AnimateDead\AnimateDeadTarget.mdl";

    private static readonly int TileDirt = FourCC("Odtr");
    private static readonly int TileStone = FourCC("Olgb");
    private static readonly int CorruptTreeDest = FourCC("CTtr");
    private static readonly int OrderOn = OrderId("immolation");
    private static readonly int OrderOff = OrderId("unimmolation");

    private static player _owner;
    private static unit _xavius;
    private static bool _active;
    private static bool _teldrassilDone;
    private static bool[] _corrupted;
    private static readonly HashSet<destructable> CorruptedDest = new();
    internal static int CorruptedCount;
    private static int _paidHundreds;

    internal static void Start(player p, unit xavius)
    {
      _owner = p;
      _xavius = xavius;
      _active = AiApi.IsBot(p);
      _corrupted = new bool[SatyrTrees.X.Length];
      CorruptedCount = 0;
      _paidHundreds = 0;
      _teldrassilDone = false;

      if (_active && _xavius != null)
      {
        IssueImmediateOrder(_xavius, "immolation");
      }

      var ord = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(ord, p, EVENT_PLAYER_UNIT_ISSUED_ORDER, null);
      TriggerAddAction(ord, () => AiApi.Safe("satyr toggle", OnOrder));

      var cast = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(cast, p, EVENT_PLAYER_UNIT_SPELL_FINISH, null);
      TriggerAddAction(cast, () => AiApi.Safe("satyr teldrassil", OnSpellFinish));

      var rev = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(rev, p, EVENT_PLAYER_HERO_REVIVE_FINISH, null);
      TriggerRegisterPlayerUnitEvent(rev, p, EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      TriggerAddAction(rev, () => AiApi.Safe("satyr xavius track", () =>
      {
        var u = GetTrainedUnit();
        if (u == null) u = GetRevivingUnit();
        if (u != null && GetUnitTypeId(u) == SatyrConfig.XaviusHero)
        {
          _xavius = u;
          if (AiApi.IsBot(_owner))
          {
            _active = true;
            IssueImmediateOrder(_xavius, "immolation");
          }
        }
      }));

      ScoreboardLines.Add(ScoreLine);
      AiApi.Every("satyr corrupt", 2f, Tick);
    }

    private static void ScoreLine(player reader, TrackerLines lines)
    {
      if (_owner == null || reader != _owner || _owner.GetPlayerData().Faction is not SatyrFaction)
      {
        return;
      }

      lines.Head("Satyr Corruption");
      lines.Pair("Corrupted trees", I2S(CorruptedCount));
      lines.Pair("Lumber from them", I2S(_paidHundreds * LumberPerPayout));
    }

    private static void OnOrder()
    {
      var u = GetTriggerUnit();
      if (u == null || GetUnitTypeId(u) != SatyrConfig.XaviusHero)
      {
        return;
      }

      _xavius = u;
      var oid = GetIssuedOrderId();
      if (oid == OrderOn)
      {
        _active = true;
      }
      else if (oid == OrderOff && !AiApi.IsBot(_owner))
      {
        _active = false;
      }
    }

    private static void OnSpellFinish()
    {
      if (GetSpellAbilityId() != Objects084.CorruptTeldrassil || _teldrassilDone)
      {
        return;
      }

      var u = GetTriggerUnit();
      if (u == null || !Regions.TeldrassilAmbient.Contains(GetUnitX(u), GetUnitY(u)))
      {
        DisplayTimedTextToPlayer(_owner, 0, 0, 8f, "|cffff66ccCorrupt Teldrassil|r must be channelled on Teldrassil.");
        return;
      }

      _teldrassilDone = true;
      for (var i = 0; i < SatyrTrees.TeldrassilCount; i++)
      {
        if (_corrupted[i])
        {
          continue;
        }

        _corrupted[i] = true;
        var tx = (float)SatyrTrees.X[i];
        var ty = (float)SatyrTrees.Y[i];
        PaintTile(tx, ty, i);
        if (i % 4 == 0)
        {
          DestroyEffect(AddSpecialEffect(BurstFx, tx, ty));
        }

        CorruptedCount++;
      }

      SetPlayerState(_owner, PLAYER_STATE_RESOURCE_LUMBER,
        GetPlayerState(_owner, PLAYER_STATE_RESOURCE_LUMBER) + TeldrassilBurstLumber);
      CheckPayouts();
      RosterSwap.Announce("|cffff55ccXavius has blighted the woods of Teldrassil!|r The Satyrs draw a dark surge of power.");
      AiApi.LogPin("Satyrs: Teldrassil corrupted (+" + I2S(TeldrassilBurstLumber) + " lumber)");
    }

    private static void Tick()
    {
      if (!_active || _owner == null || _xavius == null || GetUnitTypeId(_xavius) == 0
          || GetUnitState(_xavius, UNIT_STATE_LIFE) <= 0.405f)
      {
        return;
      }

      var ux = GetUnitX(_xavius);
      var uy = GetUnitY(_xavius);
      var done = 0;
      var xs = SatyrTrees.X;
      var ys = SatyrTrees.Y;
      for (var i = 0; i < xs.Length && done < BatchPerTick; i++)
      {
        if (_corrupted[i])
        {
          continue;
        }

        var dx = xs[i] - ux;
        var dy = ys[i] - uy;
        if (dx * dx + dy * dy <= RadiusSq)
        {
          _corrupted[i] = true;
          PaintTile(xs[i], ys[i], i);
          DestroyEffect(AddSpecialEffect(BurstFx, xs[i], ys[i]));
          CorruptedCount++;
          done++;
        }
      }

      if (done < BatchPerTick)
      {
        done += CorruptDestructablesNear(ux, uy, BatchPerTick - done);
      }

      if (done > 0)
      {
        BlzStartUnitAbilityCooldown(_xavius, Objects084.CorruptingPresence, 4f);
        CheckPayouts();
      }
    }

    private static int CorruptDestructablesNear(float ux, float uy, int max)
    {
      var count = 0;
      var r = Rect(ux - 750f, uy - 750f, ux + 750f, uy + 750f);
      EnumDestructablesInRect(r, null, () =>
      {
        if (count >= max)
        {
          return;
        }

        var d = GetEnumDestructable();
        if (d == null || CorruptedDest.Contains(d) || GetDestructableLife(d) <= 0.405f)
        {
          return;
        }

        var tid = GetDestructableTypeId(d);
        if (tid != FourCC("ATtr") && tid != FourCC("LTlt") && tid != FourCC("VTlt") && tid != FourCC("FTtw")
            && tid != FourCC("ZTtw") && tid != FourCC("NTtw"))
        {
          return; // skip ForestLine BZf0, rocks, bridges, dead/already corrupted trees
        }

        var x = GetDestructableX(d);
        var y = GetDestructableY(d);
        if (x >= -14800f && x <= -12100f && y >= -600f && y <= 2900f)
        {
          return; // skip ForestLine invulnerable Ashenvale barrier
        }

        CorruptedDest.Add(d);
        RemoveDestructable(d);
        var rep = CreateDestructable(CorruptTreeDest, x, y, GetRandomReal(0f, 360f), 1f, 0);
        CorruptedDest.Add(rep);
        PaintTile(x, y, count);
        DestroyEffect(AddSpecialEffect(BurstFx, x, y));
        CorruptedCount++;
        count++;
      });
      RemoveRect(r);
      return count;
    }

    private static void PaintTile(float x, float y, int seed)
    {
      var tile = (seed % 5 == 0) ? TileStone : TileDirt;
      SetTerrainType(x, y, tile, -1, 1, 0);
    }

    private static void CheckPayouts()
    {
      var hundreds = CorruptedCount / TreesPerPayout;
      if (hundreds <= _paidHundreds)
      {
        return;
      }

      var delta = (hundreds - _paidHundreds) * LumberPerPayout;
      _paidHundreds = hundreds;
      SetPlayerState(_owner, PLAYER_STATE_RESOURCE_LUMBER,
        GetPlayerState(_owner, PLAYER_STATE_RESOURCE_LUMBER) + delta);
      DisplayTimedTextToPlayer(_owner, 0, 0, 8f,
        "|cffcc66ffCorrupt the Forest:|r " + I2S(CorruptedCount) + " trees corrupted (+" + I2S(delta) + " lumber).");
    }
  }
}
