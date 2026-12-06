using MacroTools.Artifacts;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Localization;
using MacroTools.Quests;
using WarcraftLegacies.Source.Factions.Quelthalas.Powers;
using WarcraftLegacies.Source.Factions.Quelthalas.Quests;
using WarcraftLegacies.Source.Objectives.LegendBased;

namespace WarcraftLegacies.Source.Factions.Scourge.Quests;

public sealed class QuestKelthuzadLich : QuestData
{
  private readonly Capital _sunwell;
  private readonly LegendaryHero _kelthuzad;
  private readonly Faction _quelthalas;
  private readonly Artifact _sunwellVial;
  private const int UnittypeKelthuzadLich = UNIT_UKTL_ARCHLICH_OF_THE_SCOURGE_SCOURGE_LICH;

  public QuestKelthuzadLich(Capital sunwell, LegendaryHero kelthuzad, Faction quelthalas, Artifact sunwellVial) : base(
    "Into the Realm Eternal",
    "Kel'thuzad is the leader of the Cult of the Damned and an extraordinarily powerful necromancer. If he were to be brought to the Sunwell and submerged in its waters, he would be reanimated as an immortal Lich.",
    @"ReplaceableTextures\CommandButtons\BTNLichVersion2.blp")
  {
    _sunwell = sunwell;
    _kelthuzad = kelthuzad;
    _quelthalas = quelthalas;
    _sunwellVial = sunwellVial;
    AddObjective(new ObjectiveControlCapital(sunwell, false));
    AddObjective(new ObjectiveLegendInRect(kelthuzad, Regions.Sunwell, "The Sunwell"));
    ResearchId = UPGRADE_R065_QUEST_COMPLETED_INTO_THE_REALM_ETERNAL;
    Global = true;
  }

  /// <inheritdoc />
  public override string RewardFlavour =>
    "The Necromancer Kel'thuzad has been immersed in the Sunwell and reborn as a Lich. The well, formerly a beacon of eternal light and power, has been twisted into a font of dark magic, spreading malevolence across the land.";

  /// <inheritdoc />
  protected override string RewardDescription =>
    "Permanently corrupt the Sunwell and turn Kel'thuzad into a Lich, causing his Dark Ritual ability to also summon a Revenant";

  /// <inheritdoc />
  protected override void OnComplete(Faction completingFaction)
  {
    _kelthuzad.UnitType = UnittypeKelthuzadLich;
    _kelthuzad.PermaDies = false;
    _kelthuzad.Unit.Life = _kelthuzad.Unit.MaxLife;
    _kelthuzad.Unit.Mana = _kelthuzad.Unit.MaxMana;
    effect.Create("war3mapImported\\Soul Beam Blue.mdx", _kelthuzad.Unit.X, _kelthuzad.Unit.Y).Dispose();
    effect.Create(@"Abilities\Spells\Undead\FrostNova\FrostNovaTarget.mdl", _kelthuzad.Unit.X, _kelthuzad.Unit.Y).Dispose();

    CorruptSunwell();
  }

  private void CorruptSunwell()
  {
    if (_sunwellVial.OwningUnit == _sunwell.Unit)
    {
      ArtifactManager.Destroy(_sunwellVial);
    }

    // [SL] Replace the 8x8 structure instead of calling BlzSetUnitSkin (WC3 Reforged deadlock/crash vector).
    if (_sunwell.Unit != null && GetUnitTypeId(_sunwell.Unit) != 0)
    {
      var old = _sunwell.Unit;
      var owner = old.Owner;
      var x = old.X;
      var y = old.Y;
      var facing = old.Facing;
      var life = old.Life;
      var invul = old.IsInvulnerable;
      var replacement = unit.Create(owner, UNIT_N079_THE_SUNWELL_CORRUPTED_QUELTHALAS_OTHER, x, y, facing);
      old.TransferItems(replacement);
      old.Dispose();
      replacement.SetPosition(x, y);
      replacement.Life = life;
      replacement.IsInvulnerable = invul;
      _sunwell.Unit = replacement;

      replacement.RemoveAbility(ABILITY_A0OC_EXTRACT_VIAL_ALL);
      replacement.RemoveAbility(ABILITY_A0EP_SUMMON_GRANITE_GOLEMS_QUEL_THALAS_SUNWELL);
      replacement.AddAbility(ABILITY_A00D_DESTROY_THE_CORRUPTED_SUNWELL_QUEL_THALAS_SUNWELL);
      replacement.MaxMana = 0;
      replacement.Name = Loc.Get("Corrupted Sunwell");
    }

    _sunwell.Essential = false;

    var corruptedSunwellPower = new CorruptedSunwell(0.2f);
    _quelthalas.AddPower(corruptedSunwellPower);

    var destroySunwellQuest = new QuestDestroyCorruptedSunwell(_sunwell, corruptedSunwellPower, _quelthalas.GetPowerByType<FontOfPower>()!);
    _quelthalas.AddQuest(destroySunwellQuest);
    _quelthalas.DisplayDiscovered(destroySunwellQuest, false);
  }
}
