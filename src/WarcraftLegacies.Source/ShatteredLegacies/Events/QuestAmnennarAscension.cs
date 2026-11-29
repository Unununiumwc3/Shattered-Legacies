using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// §7.4 Amnennar's Ascension — Corrupt the Temple of the Moon (o029 at -18816, 15360).
  /// Bringing Amnennar to the Temple of the Moon triggers a 30s corruption ritual (retryable if interrupted).
  /// Completion permanently transforms Amnennar into his Lich form (UZq2) and corrupts the Temple until cleansed.
  /// </summary>
  internal sealed class QuestAmnennarAscension : QuestData
  {
    internal const float TempleX = -18816f;
    internal const float TempleY = 15360f;
    internal static readonly int AmnennarLichId = FourCC("UZq2");

    private static effect _corruptFx;
    private static bool _templeCorrupted;

    internal QuestAmnennarAscension(unit amnennar) : base("Ascension of the Coldbringer",
      "The Temple of the Moon in Teldrassil brims with ancient lunar energy. Bring Amnennar the Coldbringer to the Temple of the Moon and corrupt it to ascend into a true Lich of the Scourge.",
      @"ReplaceableTextures\CommandButtons\BTNLichVersion2.blp")
    {
      AddObjective(new ObjectiveAmnennarRitual(amnennar, TempleX, TempleY, 650f, 30));
    }

    public override string RewardFlavour =>
      "The silver waters of the Temple of the Moon turn black with frost and blight. Amnennar sheds his mortal flesh and rises as an ascended Lich of the Scourge!";

    protected override string RewardDescription =>
      "Amnennar permanently transforms into his Lich form (retaining level, XP, and items) with upgraded frost and plague abilities, and corrupts the Temple of the Moon.";

    protected override void OnComplete(Faction whichFaction)
    {
      var p = whichFaction.Player;
      if (p == null)
      {
        return;
      }

      // Transform Amnennar (UZq1 -> UZq2) preserving level, XP, HP%, mana, and inventory
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetUnitTypeId(u) != Objects088.Amnennar)
        {
          continue;
        }

        var x = GetUnitX(u);
        var y = GetUnitY(u);
        var face = GetUnitFacing(u);
        var xp = GetHeroXP(u);
        var hpPct = GetUnitState(u, UNIT_STATE_LIFE) / GetUnitState(u, UNIT_STATE_MAX_LIFE);
        var mp = GetUnitState(u, UNIT_STATE_MANA);
        var selected = IsUnitSelected(u, p);
        var items = new item[6];
        for (var s = 0; s < 6; s++)
        {
          items[s] = UnitItemInSlot(u, s);
          if (items[s] != null) UnitRemoveItemFromSlot(u, s);
        }

        RemoveUnit(u);
        var lich = CreateUnit(p, AmnennarLichId, x, y, face);
        SetHeroXP(lich, xp, false);
        SetUnitState(lich, UNIT_STATE_LIFE, GetUnitState(lich, UNIT_STATE_MAX_LIFE) * (hpPct > 0.05f ? hpPct : 1f));
        SetUnitState(lich, UNIT_STATE_MANA, mp);
        for (var s = 0; s < 6; s++)
        {
          if (items[s] != null) UnitAddItem(lich, items[s]);
        }

        if (selected && GetLocalPlayer() == p) SelectUnit(lich, true);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Undead\\DarkRitual\\DarkRitualTarget.mdl", x, y));
        break;
      }
      DestroyGroup(g);

      CorruptTemple(p);
      AiApi.LogPin("Amnennar ascended to Lich form (P" + I2S(GetPlayerId(p)) + ")");
    }

    private static void CorruptTemple(player scourge)
    {
      _templeCorrupted = true;
      var temple = AllLegends.Druids.TempleOfTheMoon?.Unit;
      if (temple != null && GetUnitTypeId(temple) != 0)
      {
        SetUnitVertexColor(temple, 110, 60, 170, 255);
        _corruptFx = AddSpecialEffectTarget("Abilities\\Spells\\Undead\\UnholyAura\\UnholyAura.mdl", temple, "origin");
      }

      // Watch for Sentinel/Druid recapture to cleanse the Temple (Amnennar permanently keeps his Lich form)
      var watch = CreateTimer();
      TimerStart(watch, 4f, true, () => AiApi.Safe("temple cleanse watch", () =>
      {
        if (!_templeCorrupted)
        {
          DestroyTimer(watch);
          return;
        }

        var tUnit = AllLegends.Druids.TempleOfTheMoon?.Unit;
        if (tUnit == null || GetUnitTypeId(tUnit) == 0 || GetUnitState(tUnit, UNIT_STATE_LIFE) <= 0.405f)
        {
          CleanseTemple();
          DestroyTimer(watch);
          return;
        }

        var owner = GetOwningPlayer(tUnit);
        var fn = GetPlayerId(owner) < 24 ? owner.GetPlayerData().Faction?.Name : null;
        if (fn == "Sentinels" || fn == "Druids")
        {
          // If Sentinels/Druids hold the Temple and no Scourge units are within 700, cleanse it
          var g = CreateGroup();
          GroupEnumUnitsInRange(g, TempleX, TempleY, 700f, null);
          var hasScourge = false;
          unit e;
          while ((e = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, e);
            if (GetUnitState(e, UNIT_STATE_LIFE) > 0.405f && (GetOwningPlayer(e) == scourge || IsPlayerAlly(GetOwningPlayer(e), scourge)))
            {
              hasScourge = true;
            }
          }
          DestroyGroup(g);
          if (!hasScourge)
          {
            CleanseTemple();
            DestroyTimer(watch);
          }
        }
      }));
    }

    private static void CleanseTemple()
    {
      _templeCorrupted = false;
      if (_corruptFx != null)
      {
        DestroyEffect(_corruptFx);
        _corruptFx = null;
      }

      var temple = AllLegends.Druids.TempleOfTheMoon?.Unit;
      if (temple != null && GetUnitTypeId(temple) != 0)
      {
        SetUnitVertexColor(temple, 150, 150, 255, 255);
      }

      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 12f,
          "|cff66ccffThe Temple of the Moon has been cleansed!|r (Amnennar retains his Lich form.)");
      }
    }
  }

  internal sealed class ObjectiveAmnennarRitual : Objective, IObjectiveVisit
  {
    private readonly unit _amnennar;
    private readonly float _x;
    private readonly float _y;
    private readonly float _radius;
    private readonly int _seconds;
    private readonly rect _rect;
    private int _held;
    private effect _fx;
    private lightning _beam;
    private texttag _tag;

    public rect VisitRect => _rect;
    public Legend VisitLegend => null;
    public int VisitUnitType => Objects088.Amnennar;
    public int VisitMinLevel => 0;
    public bool VisitHeroOnly => true;

    internal ObjectiveAmnennarRitual(unit amnennar, float x, float y, float radius, int seconds)
    {
      _amnennar = amnennar;
      _x = x;
      _y = y;
      _radius = radius;
      _seconds = seconds;
      _rect = Rect(x - radius / 2f, y - radius / 2f, x + radius / 2f, y + radius / 2f);
      SetDescription("Bring Amnennar to the Temple of the Moon and channel corruption for " + I2S(seconds) + " seconds");
      Position = new Point(x, y);
      DisplaysPosition = true;
      var t = CreateTimer();
      TimerStart(t, 1f, true, () => AiApi.Safe("amnennar ritual", Tick));
    }

    private void ClearVisuals()
    {
      if (_fx != null) { DestroyEffect(_fx); _fx = null; }
      if (_beam != null) { DestroyLightning(_beam); _beam = null; }
      if (_tag != null) { DestroyTextTag(_tag); _tag = null; }
    }

    private void Tick()
    {
      if (Progress == QuestProgress.Complete)
      {
        ClearVisuals();
        return;
      }

      var ok = _amnennar != null && GetUnitTypeId(_amnennar) == Objects088.Amnennar
               && GetUnitState(_amnennar, UNIT_STATE_LIFE) > 0.405f
               && SquareRoot((GetUnitX(_amnennar) - _x) * (GetUnitX(_amnennar) - _x)
                             + (GetUnitY(_amnennar) - _y) * (GetUnitY(_amnennar) - _y)) <= _radius;
      if (!ok)
      {
        _held = 0;
        ClearVisuals();
        return;
      }

      _held++;
      if (_fx == null)
      {
        _fx = AddSpecialEffectTarget("Abilities\\Spells\\Undead\\DarkRitual\\DarkRitualTarget.mdl", _amnennar, "origin");
        _beam = AddLightningEx("DRAB", true, GetUnitX(_amnennar), GetUnitY(_amnennar), 90f, _x, _y, 180f);
      }
      else if (_beam != null)
      {
        MoveLightningEx(_beam, true, GetUnitX(_amnennar), GetUnitY(_amnennar), 90f, _x, _y, 180f);
      }

      if (_tag != null) DestroyTextTag(_tag);
      _tag = CreateTextTag();
      SetTextTagText(_tag, "|cff9966ffCorrupting Temple of the Moon: " + I2S(_seconds - _held) + "s|r", 0.024f);
      SetTextTagPos(_tag, GetUnitX(_amnennar) - 100f, GetUnitY(_amnennar), 120f);
      SetTextTagPermanent(_tag, true);

      if (_held >= _seconds)
      {
        ClearVisuals();
        Progress = QuestProgress.Complete;
      }
    }
  }
}
