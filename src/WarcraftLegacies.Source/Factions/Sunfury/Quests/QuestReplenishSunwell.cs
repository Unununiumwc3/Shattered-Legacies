using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.Factions.Sunfury.Quests;

/// <summary>
/// §4.9 Sunfury — Replenish the Sunwell: Sunfury secures the Sunwell and completes a visible restoration ritual.
/// The Sunwell remains restored for the rest of the match, granting a local mana-regeneration aura to its current owner.
/// </summary>
public sealed class QuestReplenishSunwell : QuestData
{
  private const float SunwellX = 18560f;
  private const float SunwellY = 21824f;
  private static readonly int RestoredAuraId = FourCC("AZs0");
  private readonly Capital _sunwell;

  public QuestReplenishSunwell(Capital sunwell) : base(
    "Replenish the Sunwell",
    "The Sunwell of Quel'Thalas lies dim or defiled. Secure the Sunwell and complete a restoration ritual to rekindle its eternal font of arcane power.",
    @"ReplaceableTextures\CommandButtons\BTNFountainOfLife.blp")
  {
    _sunwell = sunwell;
    AddObjective(new ObjectiveSunwellRestore(SunwellX, SunwellY, 650f, 30));
    Global = true;
  }

  public override string RewardFlavour =>
    "Blinding golden light erupts from the Isle of Quel'Danas! The Sunwell is replenished, bathing its guardians in boundless arcane energy.";

  protected override string RewardDescription =>
    "Permanently restores the Sunwell with a local +3.5 mana/sec regeneration aura that follows whoever controls the Sunwell.";

  protected override void OnComplete(Faction completingFaction)
  {
    var p = completingFaction.Player;
    if (p == null)
    {
      return;
    }

    var u = _sunwell.Unit;
    if (u == null || GetUnitTypeId(u) == 0 || GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f)
    {
      u = CreateUnit(p, UNIT_N001_THE_SUNWELL_QUELTHALAS_OTHER, SunwellX, SunwellY, 270f);
      _sunwell.Unit = u;
    }
    else
    {
      SetUnitOwner(u, p, true);
      BlzSetUnitSkin(u, UNIT_N001_THE_SUNWELL_QUELTHALAS_OTHER);
      UnitRemoveAbility(u, ABILITY_A00D_DESTROY_THE_CORRUPTED_SUNWELL_QUEL_THALAS_SUNWELL);
      BlzSetUnitMaxMana(u, 1000);
      SetUnitState(u, UNIT_STATE_LIFE, GetUnitState(u, UNIT_STATE_MAX_LIFE));
      SetUnitState(u, UNIT_STATE_MANA, 1000f);
    }

    BlzSetUnitName(u, "The Restored Sunwell");
    UnitAddAbility(u, RestoredAuraId);
    _sunwell.Capturable = true;
    AddSpecialEffectTarget(@"Abilities\Spells\Human\Resurrect\ResurrectTarget.mdl", u, "origin");
    DestroyEffect(AddSpecialEffect(@"Abilities\Spells\Human\ReviveHuman\ReviveHuman.mdl", SunwellX, SunwellY));
    PingMinimap(SunwellX, SunwellY, 6f);
    AiApi.LogPin("Sunfury: The Sunwell has been replenished (P" + I2S(GetPlayerId(p)) + ")");
  }

  private sealed class ObjectiveSunwellRestore : Objective, IObjectiveVisit
  {
    private readonly float _x;
    private readonly float _y;
    private readonly float _radius;
    private readonly int _seconds;
    private readonly rect _rect;
    private int _held;
    private effect _fx;
    private texttag _tag;

    public rect VisitRect => _rect;
    public Legend VisitLegend => null;
    public int VisitUnitType => 0;
    public int VisitMinLevel => 0;
    public bool VisitHeroOnly => false;

    internal ObjectiveSunwellRestore(float x, float y, float radius, int seconds)
    {
      _x = x;
      _y = y;
      _radius = radius;
      _seconds = seconds;
      _rect = Rect(x - radius / 2f, y - radius / 2f, x + radius / 2f, y + radius / 2f);
      SetDescription("Hold the Sunwell uncontested for " + I2S(seconds) + " seconds to complete the restoration ritual");
      Position = new Point(x, y);
      DisplaysPosition = true;
      var t = CreateTimer();
      TimerStart(t, 1f, true, () => AiApi.Safe("sunwell restore", Tick));
    }

    private void ClearVisuals()
    {
      if (_fx != null) { DestroyEffect(_fx); _fx = null; }
      if (_tag != null) { DestroyTextTag(_tag); _tag = null; }
    }

    private void Tick()
    {
      if (Progress == QuestProgress.Complete)
      {
        ClearVisuals();
        return;
      }

      player owner = null;
      foreach (var f in EligibleFactions)
      {
        if (f.Player != null) { owner = f.Player; break; }
      }

      if (owner == null)
      {
        return;
      }

      var hasFriendly = false;
      var hasEnemy = false;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, _x, _y, _radius, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitState(u, UNIT_STATE_LIFE) <= 0.405f || IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          continue;
        }

        var up = GetOwningPlayer(u);
        if (up == owner)
        {
          hasFriendly = true;
        }
        else if (GetPlayerId(up) < 24 && IsPlayerEnemy(up, owner))
        {
          hasEnemy = true;
        }
      }
      DestroyGroup(g);

      if (!hasFriendly || hasEnemy)
      {
        _held = 0;
        ClearVisuals();
        return;
      }

      _held++;
      if (_fx == null)
      {
        _fx = AddSpecialEffect(@"Abilities\Spells\Human\MassTeleport\MassTeleportTarget.mdl", _x, _y);
      }

      if (_tag != null) DestroyTextTag(_tag);
      _tag = CreateTextTag();
      SetTextTagText(_tag, "|cffffdd44Replenishing Sunwell: " + I2S(_seconds - _held) + "s|r", 0.025f);
      SetTextTagPos(_tag, _x - 100f, _y, 160f);
      SetTextTagPermanent(_tag, true);

      if (_held >= _seconds)
      {
        ClearVisuals();
        Progress = QuestProgress.Complete;
      }
    }
  }
}
