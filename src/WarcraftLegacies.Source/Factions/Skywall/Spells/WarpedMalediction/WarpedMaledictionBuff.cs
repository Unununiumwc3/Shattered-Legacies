using MacroTools.DummyCasters;
using WCSharp.Buffs;

namespace WarcraftLegacies.Source.Factions.Skywall.Spells.WarpedMalediction;

// [SL] Inherit PassiveBuff with finite duration so one-shot dummy cast does not leak in BuffSystem's 32 Hz list forever.
public sealed class WarpedMaledictionBuff : PassiveBuff
{
  private readonly int _dummyAbilityId;
  private readonly int _dummyAbilityOrderId;

  public WarpedMaledictionBuff(unit caster, unit target, int dummyAbilityId, int dummyAbilityOrderId) : base(caster, target)
  {
    _dummyAbilityId = dummyAbilityId;
    _dummyAbilityOrderId = dummyAbilityOrderId;
    IsBeneficial = false;
    Duration = 0.1f;
  }

  public override void OnApply()
  {
    DummyCasterManager.GetGlobalDummyCaster()
      .CastUnit(Caster, _dummyAbilityId, _dummyAbilityOrderId, 1, Target, DummyCastOriginType.Caster);
    Active = false;
  }
}
