using System.Collections.Generic;
using MacroTools.Spells;
using WCSharp.Buffs;
using WCSharp.Events;
using WCSharp.Missiles;
using WCSharp.Shared.Data;
namespace WarcraftLegacies.Source.Factions.Ironforge.Spells.GryphonOrbit;

public sealed class GryphonOrbitSpell : Spell
{
  public int GryphonTypeId { get; init; }
  public int StormRiderTypeId { get; init; }
  public LeveledAbilityField<float> Damage { get; init; } = new();
  public LeveledAbilityField<float> Duration { get; init; } = new();
  public float CollisionRadius { get; init; }
  public float OrbitRadius { get; init; }
  public float OrbitalPeriod { get; init; }
  public int BaseProjectileCount { get; init; }
  public int ArmorBonus { get; init; }
  public string ArmorBuffEffect { get; init; } = "";

  private readonly Dictionary<unit, List<GryphonOrbitMissile>> _activeMissiles = new();
  private readonly Dictionary<unit, List<BorrowedGryphon>> _borrowed = new();
  private readonly Dictionary<unit, float> _durationRemaining = new();
  // [BOT] Reused scratch buffers and cached map bounds (zero 32 Hz allocations; safe SetUnitX/Y clamping).
  private readonly List<unit> _toEndScratch = new();
  private readonly List<unit> _castersScratch = new();
  private bool _hasBounds;
  private float _minX;
  private float _maxX;
  private float _minY;
  private float _maxY;

  public GryphonOrbitSpell(int id) : base(id)
  {
    PeriodicEvents.AddPeriodicEvent(OnPeriodic);
  }

  public override void OnCast(unit caster, unit target, Point targetPoint)
  {
    // [BOT] Release any active borrowed gryphons before overwriting dictionaries on recast.
    if (_durationRemaining.ContainsKey(caster))
    {
      EndSpell(caster);
      _durationRemaining.Remove(caster);
    }

    var level = caster.GetAbilityLevel(Id);
    var duration = Duration.GetValue(level);
    var damage = Damage.GetValue(level);

    var missiles = new List<GryphonOrbitMissile>();
    var borrowed = new List<BorrowedGryphon>();

    for (var i = 0; i < BaseProjectileCount; i++)
    {
      var m = CreateMissile(caster, damage, duration, "war3mapImported\\WarGryphon_Yellow.mdl");
      m.OrbitalAngle = (360f / BaseProjectileCount) * i;
      missiles.Add(m);
      MissileSystem.Add(m);
    }

    BuffSystem.Add(new GryphonOrbitArmorBuff(caster, ArmorBuffEffect)
    {
      Active = true,
      Duration = duration,
      IsBeneficial = true,
      ArmorBonus = ArmorBonus
    });

    var group = CreateGroup();
    GroupEnumUnitsInRange(group, caster.X, caster.Y, 600, null);

    var u = FirstOfGroup(group);
    while (u != null)
    {
      string model = null;

      if (u.Owner == caster.Owner && u.Alive)
      {
        if (u.UnitType == GryphonTypeId)
        {
          model = "war3mapImported\\GryphonRider_Yellow.mdx";
        }
        else if (u.UnitType == StormRiderTypeId)
        {
          model = "war3mapImported\\WarGryphon_Yellow.mdl";
        }
      }

      if (model != null)
      {
        borrowed.Add(new BorrowedGryphon(u));

        ShowUnit(u, false);
        u.SetPausedEx(true);
        u.IsInvulnerable = true;
        // [SL] Air gryphons ignore ground pathing; avoid SetUnitPathing(false/true) Reforged deadlock vector.
        SetUnitVertexColor(u, 255, 255, 255, 0);
        SetUnitScale(u, 0.01f, 0.01f, 0.01f);

        var m = CreateMissile(caster, damage, duration, model);
        m.OrbitalAngle = GetRandomReal(0, 360);
        missiles.Add(m);
        MissileSystem.Add(m);
      }

      GroupRemoveUnit(group, u);
      u = FirstOfGroup(group);
    }

    DestroyGroup(group);

    _activeMissiles[caster] = missiles;
    _borrowed[caster] = borrowed;
    _durationRemaining[caster] = duration;

    var total = missiles.Count;
    for (var i = 0; i < total; i++)
    {
      missiles[i].OrbitalAngle = (360f / total) * i;
    }
  }

  public override void OnStop(unit caster) { }

  private GryphonOrbitMissile CreateMissile(unit caster, float damage, float duration, string model)
  {
    return new GryphonOrbitMissile(caster, caster, model)
    {
      CollisionRadius = CollisionRadius,
      Range = OrbitRadius,
      OrbitalPeriod = OrbitalPeriod,
      Damage = damage,
      Duration = duration
    };
  }

  private bool OnPeriodic()
  {
    // [BOT] Fast exit when no caster is orbiting (eliminates 64 List allocations/sec).
    if (_durationRemaining.Count == 0)
    {
      return true;
    }

    _toEndScratch.Clear();
    _castersScratch.Clear();
    foreach (var k in _durationRemaining.Keys)
    {
      _castersScratch.Add(k);
    }

    for (var i = 0; i < _castersScratch.Count; i++)
    {
      var caster = _castersScratch[i];
      _durationRemaining[caster] -= PeriodicEvents.SYSTEM_INTERVAL;

      if (!caster.Alive || _durationRemaining[caster] <= 0)
      {
        _toEndScratch.Add(caster);
      }
    }

    for (var i = 0; i < _toEndScratch.Count; i++)
    {
      var caster = _toEndScratch[i];
      EndSpell(caster);
      _durationRemaining.Remove(caster);
    }

    return true;
  }

  private void EndSpell(unit caster)
  {
    if (_activeMissiles.TryGetValue(caster, out var missiles))
    {
      foreach (var m in missiles)
      {
        m.Active = false;
      }

      _activeMissiles.Remove(caster);
    }

    if (_borrowed.TryGetValue(caster, out var borrowed))
    {
      if (borrowed.Count > 0)
      {
        if (!_hasBounds)
        {
          _hasBounds = true;
          var wb = GetWorldBounds();
          _minX = GetRectMinX(wb) + 64f;
          _maxX = GetRectMaxX(wb) - 64f;
          _minY = GetRectMinY(wb) + 64f;
          _maxY = GetRectMaxY(wb) - 64f;
          RemoveRect(wb);
        }

        var angleStep = 360f / borrowed.Count;
        float angle = 0;

        foreach (var b in borrowed)
        {
          var x = caster.X + Cos(angle * 0.0174533f) * 150f;
          var y = caster.Y + Sin(angle * 0.0174533f) * 150f;
          if (x < _minX) x = _minX;
          else if (x > _maxX) x = _maxX;
          if (y < _minY) y = _minY;
          else if (y > _maxY) y = _maxY;

          b.Unit.X = x;
          b.Unit.Y = y;
          b.Unit.Facing = angle;

          ShowUnit(b.Unit, true);
          b.Unit.SetPausedEx(false);
          b.Unit.IsInvulnerable = false;
          SetUnitVertexColor(b.Unit, 255, 255, 255, 255);
          SetUnitScale(b.Unit, 1f, 1f, 1f);
          IssueImmediateOrder(b.Unit, "stop");

          angle += angleStep;
        }
      }

      _borrowed.Remove(caster);
    }
  }
}
